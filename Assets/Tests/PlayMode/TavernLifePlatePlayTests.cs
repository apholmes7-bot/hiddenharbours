using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The tavern's evening, in motion.</b> An evidence run only, asked for on the command line with
    /// <c>-tavernLifePlates &lt;dir&gt;</c> and skipped everywhere else (CI has no graphics device; the sheets are for
    /// a person to look at). The player stands in the taproom at 21:00 with the lamps lit, and the game's own
    /// camera, at half the game's lens, takes short frame sequences at each clip's own timing: a seated villager
    /// through a sip, the keeper through a pick-up, his work and the put-down, and a customer leaning on the bar.
    /// Each sequence is cropped round its villager and laid out as one contact sheet, with a sidecar naming the
    /// game time, the clip and the frame of every cell.
    /// </summary>
    public class TavernLifePlatePlayTests
    {
        const string Region = "StPeters";
        const string BuildingName = "tavern";
        const float GameLensHalfHeight = 7.03125f;
        const float CloseLens = 0.5f;
        const float EveningHour = 21f;
        /// <summary>The crop round a villager, screen pixels at the capture's size, and the cells across a sheet.</summary>
        const int CropW = 220, CropH = 260, SheetColumns = 6, SheetGap = 4;
        /// <summary>How far a schedule is searched for the moment a clip starts, and the step it is searched at.</summary>
        const double SearchSeconds = 900d, SearchStep = 0.05d;

        WharfNightStage _stage;
        ISaveService _previousSave;
        bool _capturing;
        Behaviour _lens;
        int _refX, _refY;
        bool _lensEnabled;

        sealed class PlateSave : ISaveService
        {
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => key == ArrivalOpening.ArrivedFlagKey;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        static string Arg(string name)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, name);
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator TheTavernAt21_SeatedKeeperAndBar()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string output = Arg("-tavernLifePlates");
            if (output == null) Assert.Ignore("Tavern-life plates are an explicitly requested GPU evidence run.");
            yield return Open(output);
            HiddenHarbours.Environment.GameClock clock = _clock;
            Vector2 ground = _ground;
            double evening = (1.0 + EveningHour / 24.0) * clock.Config.SecondsPerDay;
            clock.SeekTo(evening);
            Time.timeScale = 1f;
            for (int i = 0; i < 20; i++) yield return null;
            // The lamps look at the clock once a real second: two seconds after the jump, they are lit.
            yield return new WaitForSecondsRealtime(2f);

            var report = new StringBuilder();
            yield return Lens(1f);
            yield return Still(clock, output, "taproom-2100-game-lens", ground, evening, report);
            yield return Lens(CloseLens);
            // The counter's sort, beside which the keeper's set-down pieces are read in the sidecar.
            GameObject counter = GameObject.Find("bar counter");
            var counterSr = counter != null ? counter.GetComponent<SpriteRenderer>() : null;
            report.Append("bar counter sort ").Append(counterSr != null ? counterSr.sortingOrder.ToString(CultureInfo.InvariantCulture) : "-").Append('\n');

            // (a) a seated villager through a sip; (b) the keeper through a pick-up, his work, the put-down;
            // (c) a customer leaning on the bar.
            yield return SeatedSip(clock, output, evening, report);
            yield return KeeperRound(clock, output, evening, report);
            yield return Leaner(clock, output, evening, report);
            File.WriteAllText(Path.Combine(output, "tavern-life.txt"), report.ToString());
        }

        /// <summary>The station the keeper tends the kitchen stove from (the scene's routine table).</summary>
        const string StoveStationId = "station.st_peters.tavern_stove";
        /// <summary>The keeper's post behind the bar.</summary>
        const string BarStationId = "station.st_peters.tavern_keeper";
        /// <summary>His first turn at the stove is authored at 13:00; the search starts a little before, for the
        /// day's jitter, and runs past its end.</summary>
        const double StoveFromHour = 12.9, StoveToHour = 13.9;
        /// <summary>The fiddler on her way in to the stage (from the green, due at 21:30: she sets off early by her
        /// walk, so she is on the aisle a little before), and the window her walk across the room is looked for in.
        /// The customer who changed seats at 22:36 plays the guitar on the stage from 21:30 now, so nobody changes
        /// seats; the walk across the room is hers.</summary>
        const string SeatChanger = "RoseMacIsaac";
        const string SeatChangerTo = "station.st_peters.tavern_stage";
        const double SeatChangeFromHour = 21.1, SeatChangeToHour = 21.6;
        /// <summary>Half a metre inside the street door, from the room's ground centre (the front wall stands at
        /// -2.84; the editor-side StPetersTavern is out of this assembly's reach): south of it she is still in the
        /// doorway.</summary>
        const float InsideTheDoorY = -2.3f;
        /// <summary>The step the stove and the bar are looked for at, seconds of game flow (each step is played one
        /// frame, so the routine's pose is the clock's), and how close to a station counts as there.</summary>
        const double ArrivalStep = 0.5d;
        const float AtStationMetres = 0.05f;

        /// <summary>
        /// <b>The keeper at the kitchen stove, at the game lens.</b> An evidence run only, asked for with
        /// <c>-tavernStovePlates &lt;dir&gt;</c>. In his first turn at the stove after noon: the frame centred on
        /// him while he works the cloth, the whole taproom at the same moment, a sheet of his work at the stove (each
        /// cell cut from a whole game-lens frame after it is taken), the taproom again once he is back behind the
        /// bar; then, in the evening, the fiddler half way across the room on her way to the stage. The lens is the
        /// game's own, uncropped.
        /// </summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator TheKeeperTendsTheStove_AndComesBackToTheBar()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string output = Arg("-tavernStovePlates");
            if (output == null) Assert.Ignore("Tavern stove plates are an explicitly requested GPU evidence run.");
            yield return Open(output);
            HiddenHarbours.Environment.GameClock clock = _clock;
            Vector2 ground = _ground;
            double perDay = clock.Config.SecondsPerDay;
            var report = new StringBuilder();

            NpcFigureStand keeper = StandOf("HubertGaudet");
            Assert.IsNotNull(keeper, "the keeper is not in the scene");
            var routine = keeper.GetComponent<VillagerRoutine>();
            Assert.IsNotNull(routine, "the keeper has no routine");
            Vector2 stove = StationAt(StoveStationId), bar = StationAt(BarStationId);
            report.Append("stove station ").Append(stove.ToString("F3")).Append(", bar station ").Append(bar.ToString("F3")).Append('\n');

            clock.SeekTo((1.0 + StoveFromHour / 24.0) * perDay);
            Time.timeScale = 1f;
            for (int i = 0; i < 20; i++) yield return null;
            yield return new WaitForSecondsRealtime(2f);
            yield return Lens(1f);

            // Arrival at the stove, read off his routine's pose one frame per step.
            double arrive = double.NaN;
            double end = (1.0 + StoveToHour / 24.0) * perDay;
            for (double t = (1.0 + StoveFromHour / 24.0) * perDay; t < end; t += ArrivalStep)
            {
                clock.SeekTo(t);
                yield return null;
                RoutinePose pose = routine.Pose;
                if (!pose.Walking && Vector2.Distance(pose.Position, stove) < AtStationMetres) { arrive = t; break; }
            }
            report.Append("at the stove from flow ").Append(arrive.ToString("R", CultureInfo.InvariantCulture))
                  .Append(" hour ").Append(clock.HourOfDay.ToString("F3", CultureInfo.InvariantCulture)).Append('\n');
            Assert.IsFalse(double.IsNaN(arrive), "the keeper never stood at the stove between " + StoveFromHour + " and " + StoveToHour);

            double wipe = FindStart(clock, keeper, arrive, "barWipe");
            report.Append("barWipe at the stove starts at flow ").Append(wipe.ToString("R", CultureInfo.InvariantCulture)).Append('\n');
            Assert.IsFalse(double.IsNaN(wipe), "no wipe at the stove");
            double working = wipe + 0.5;

            // (a) him at the stove, the frame centred on him; (b) the whole taproom at the same moment.
            clock.SeekTo(working);
            for (int i = 0; i < 3; i++) yield return null;
            Assert.Less(Vector2.Distance(routine.Pose.Position, stove), AtStationMetres, "still at the stove while he wipes");
            var figure = keeper.GetComponentInChildren<IsoCharacterFigureRenderer>();
            Vector2 drawn = figure != null && figure.FacetTransform != null ? (Vector2)figure.FacetTransform.position : (Vector2)keeper.transform.position;
            yield return Still(clock, output, "stove-a-keeper-at-the-stove-game-lens", drawn + new Vector2(0f, 0.5f), working, report);
            Beat(keeper, figure, report, "stove-a");
            yield return Still(clock, output, "stove-b-taproom-keeper-at-the-stove-game-lens", ground, working, report);
            Beat(keeper, figure, report, "stove-b");

            // (c) his work at the stove: the pick-up is behind him by now, so the wipe's cycles, every second frame.
            yield return Sequence(clock, output, "stove-c-wipe-at-the-stove-sheet", keeper, wipe, 0.110 * 2, 12, report);

            // (d) back behind the bar after his turn, the same frame as (b).
            double back = double.NaN;
            for (double t = arrive; t < end; t += ArrivalStep)
            {
                clock.SeekTo(t);
                yield return null;
                RoutinePose pose = routine.Pose;
                if (!pose.Walking && Vector2.Distance(pose.Position, bar) < AtStationMetres) { back = t; break; }
            }
            report.Append("back behind the bar from flow ").Append(back.ToString("R", CultureInfo.InvariantCulture))
                  .Append(" hour ").Append(clock.HourOfDay.ToString("F3", CultureInfo.InvariantCulture)).Append('\n');
            Assert.IsFalse(double.IsNaN(back), "the keeper never came back to the bar");
            yield return Still(clock, output, "stove-d-taproom-keeper-back-at-the-bar-game-lens", ground, back + 3.0, report);
            Beat(keeper, figure, report, "stove-d");

            // (e) the fiddler on her way to the stage: the first moment she is walking on the aisle, part way across the room.
            NpcFigureStand changer = StandOf(SeatChanger);
            Assert.IsNotNull(changer, SeatChanger + " is not in the scene");
            var changerRoutine = changer.GetComponent<VillagerRoutine>();
            Vector2 to = StationAt(SeatChangerTo);
            double across = double.NaN, crossEnd = (1.0 + SeatChangeToHour / 24.0) * perDay;
            Vector2 crossAt = default;
            for (double t = (1.0 + SeatChangeFromHour / 24.0) * perDay; t < crossEnd; t += ArrivalStep * 0.5)
            {
                clock.SeekTo(t);
                yield return null;
                RoutinePose pose = changerRoutine.Pose;
                // On the aisle, inside the street door (not yet on the dooryard), near the middle of the room.
                if (pose.Walking && pose.Position.y < ground.y + 0.3f && pose.Position.y > ground.y + InsideTheDoorY &&
                    Mathf.Abs(pose.Position.x - ground.x) < 1.2f)
                {
                    across = t;
                    crossAt = pose.Position;
                    break;
                }
            }
            report.Append(SeatChanger).Append(" crossing the room at flow ").Append(across.ToString("R", CultureInfo.InvariantCulture))
                  .Append(" hour ").Append(clock.HourOfDay.ToString("F3", CultureInfo.InvariantCulture)).Append(" at ")
                  .Append(crossAt.ToString("F3")).Append(", to ").Append(to.ToString("F3")).Append('\n');
            Assert.IsFalse(double.IsNaN(across), SeatChanger + " was never seen crossing the room between " + SeatChangeFromHour +
                           " and " + SeatChangeToHour);
            yield return Still(clock, output, "stove-e-taproom-fiddler-on-her-way-to-the-stage-game-lens", ground, across, report);
            Beat(changer, changer.GetComponentInChildren<IsoCharacterFigureRenderer>(), report, "stove-e");
            File.WriteAllText(Path.Combine(output, "tavern-stove.txt"), report.ToString());
        }

        static Vector2 StationAt(string id)
        {
            var table = Object.FindFirstObjectByType<RoutineStations>();
            Assert.IsNotNull(table, "no routine stations in the scene");
            foreach (RoutineStationEntry s in table.Stations)
                if (s.Id == id) return s.Position;
            Assert.Fail("the scene's routine table has no " + id);
            return default;
        }

        static void Beat(NpcFigureStand stand, IsoCharacterFigureRenderer figure, StringBuilder report, string what)
        {
            bool beat = stand.TryGetFigureBeat(out string key, out _, out float scrub, out _);
            stand.TryGetClipPropSurface(out ClipPropSurface surface);
            report.Append(string.Format(CultureInfo.InvariantCulture,
                "  {0}: stand {1} {2} scrub {3:F3} drawn {4} f{5} step {6:F2} surface {7} at {8}\n",
                what, beat ? "beat" : "none", key, scrub, figure != null ? figure.DrawnStateKey : "-",
                figure != null ? figure.DrawnFrame : -1, figure != null ? figure.AshoreStepMetres : 0f, surface.SetDown,
                ((Vector2)stand.transform.position).ToString("F3")));
        }

        HiddenHarbours.Environment.GameClock _clock;
        Vector2 _ground;

        /// <summary>The stage both evidence runs share: the region loaded, the opening skipped, the clock paused, the
        /// camera's follow off and its lens read, the player stood inside the taproom.</summary>
        IEnumerator Open(string output)
        {
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must not touch the player's save");
            Directory.CreateDirectory(output);
            _capturing = true;
            _previousSave = GameServices.Save;
            GameServices.Save = new PlateSave();

            _stage = new WharfNightStage(Region, "TavernLifePlates");
            yield return _stage.Load();
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None))
                opening.enabled = false;
            var clock = GameServices.Clock as HiddenHarbours.Environment.GameClock;
            if (clock == null) clock = Object.FindFirstObjectByType<HiddenHarbours.Environment.GameClock>();
            Assert.IsNotNull(clock);
            GameServices.Clock = clock;
            GameServices.Config = clock.Config;
            clock.IsPaused = true;
            clock.IsHeld = false;

            GameObject tavern = GameObject.Find(BuildingName);
            Assert.IsNotNull(tavern, "the tavern is not standing in the scene");
            Vector2 ground = tavern.transform.position;
            Time.timeScale = 1f;
            yield return _stage.FrameOn(ground);
            var follow = Object.FindAnyObjectByType<CameraFollow>();
            Assert.IsNotNull(follow);
            follow.enabled = false;
            _lens = _stage.Camera.GetComponent("PixelPerfectCamera") as Behaviour;
            Assert.IsNotNull(_lens);
            _refX = Read<int>("refResolutionX");
            _refY = Read<int>("refResolutionY");
            _lensEnabled = _lens.enabled;

            // Inside: the player stands in the taproom, so the shell comes away as in play.
            Transform player = GameServices.PlayerTransform;
            Assert.IsNotNull(player, "no player to stand inside");
            var body = player.GetComponent<Rigidbody2D>();
            Vector2 inside = ground + new Vector2(0f, 0.6f);
            if (body != null) body.position = inside;
            player.transform.position = inside;
            _clock = clock;
            _ground = ground;
        }

        IEnumerator SeatedSip(HiddenHarbours.Environment.GameClock clock, string output, double from, StringBuilder report)
        {
            foreach (string who in new[] { "EileenDoiron", "MargueriteLeBlanc" })
            {
                NpcFigureStand stand = StandOf(who);
                if (stand == null) { report.Append(who).Append(": not in the scene\n"); continue; }
                double start = FindStart(clock, stand, from, "drinkSeated");
                report.Append(who).Append(" drinkSeated starts at flow ").Append(start.ToString("R", CultureInfo.InvariantCulture)).Append('\n');
                if (double.IsNaN(start)) continue;
                // 24 frames x 110 ms: every second frame, twelve cells.
                yield return Sequence(clock, output, "a-seated-sip-" + who, stand, start, 0.110 * 2, 12, report);
            }
        }

        IEnumerator KeeperRound(HiddenHarbours.Environment.GameClock clock, string output, double from, StringBuilder report)
        {
            NpcFigureStand keeper = StandOf("HubertGaudet");
            Assert.IsNotNull(keeper, "the keeper is not in the scene");
            double pick = FindStart(clock, keeper, from, "barPickUpCloth");
            report.Append("keeper barPickUpCloth starts at flow ").Append(pick.ToString("R", CultureInfo.InvariantCulture)).Append('\n');
            if (double.IsNaN(pick)) yield break;
            // The pick-up (10 x 100 ms), the wipe's first cycle (16 x 110 ms), and the put-down after its cycles.
            yield return Sequence(clock, output, "b-keeper-1-pickup-cloth", keeper, pick, 0.100, 10, report);
            yield return Sequence(clock, output, "b-keeper-2-wipe", keeper, pick + 1.0, 0.110 * 2, 8, report);
            double put = FindStart(clock, keeper, pick + 1.0, "barPutDownCloth");
            if (!double.IsNaN(put)) yield return Sequence(clock, output, "b-keeper-3-putdown-cloth", keeper, put, 0.100, 10, report);
            double jug = FindStart(clock, keeper, pick, "barPickUpJug");
            if (!double.IsNaN(jug)) yield return Sequence(clock, output, "b-keeper-4-pickup-jug-pour", keeper, jug, 0.200, 12, report);
        }

        IEnumerator Leaner(HiddenHarbours.Environment.GameClock clock, string output, double from, StringBuilder report)
        {
            foreach (string who in new[] { "BasilSamson", "JuniorPoirier" })
            {
                NpcFigureStand stand = StandOf(who);
                if (stand == null) { report.Append(who).Append(": not in the scene\n"); continue; }
                // Only a lean begun once he is at the bar. The search seeks without frames, and his walk is only
                // settled by a frame, so each found start is played once and kept only if he is leaning there
                // (a lean found while he was still walking in showed the walk).
                double start = double.NaN, look = from;
                for (int tries = 0; tries < 12; tries++)
                {
                    double found = FindStart(clock, stand, look, "leanOnBar");
                    if (double.IsNaN(found)) break;
                    clock.SeekTo(found + SearchStep * 0.5);
                    for (int i = 0; i < 3; i++) yield return null;
                    if (stand.TryGetFigureBeat(out string key, out _, out _, out _) && key == "leanOnBar")
                    {
                        start = found;
                        break;
                    }
                    report.Append(who).Append(" leanOnBar at flow ").Append(found.ToString("R", CultureInfo.InvariantCulture))
                          .Append(" was found mid-walk; searching on\n");
                    look = found + 1.0;
                }
                report.Append(who).Append(" leanOnBar starts at flow ").Append(start.ToString("R", CultureInfo.InvariantCulture)).Append('\n');
                if (double.IsNaN(start)) continue;
                // 16 frames x 160 ms: every second frame, eight cells.
                yield return Sequence(clock, output, "c-leaning-" + who, stand, start, 0.160 * 2, 8, report);
            }
        }

        static NpcFigureStand StandOf(string name)
        {
            GameObject go = GameObject.Find(name);
            return go != null ? go.GetComponent<NpcFigureStand>() : null;
        }

        /// <summary>The first flow time from <paramref name="from"/> at which the stand says it is in
        /// <paramref name="clip"/>, read by seeking the clock (the stand's answer is a pure function of it).</summary>
        static double FindStart(HiddenHarbours.Environment.GameClock clock, NpcFigureStand stand, double from, string clip)
        {
            bool before = false;
            for (double t = from; t < from + SearchSeconds; t += SearchStep)
            {
                clock.SeekTo(t);
                bool now = stand.TryGetFigureBeat(out string key, out _, out _, out _) && key == clip;
                if (now && before) return t;
                before = !now;
            }
            return double.NaN;
        }

        IEnumerator Sequence(HiddenHarbours.Environment.GameClock clock, string output, string name, NpcFigureStand stand,
                             double start, double step, int cells, StringBuilder report)
        {
            var crops = new List<Texture2D>();
            report.Append(name).Append(":\n");
            for (int k = 0; k < cells; k++)
            {
                double t = start + k * step + SearchStep * 0.5;
                clock.SeekTo(t);
                Time.timeScale = 0f;
                for (int i = 0; i < 3; i++) yield return null;
                Vector2 at = (Vector2)stand.transform.position;
                _stage.Camera.transform.position = new Vector3(at.x, at.y + 0.5f, _stage.Camera.transform.position.z);
                TickLight();
                for (int i = 0; i < 2; i++) yield return null;
                bool beat = stand.TryGetFigureBeat(out string key, out _, out float scrub, out _);
                var figure = stand.GetComponentInChildren<IsoCharacterFigureRenderer>();
                // Cropped round where she is drawn (her step to the counter moves her off her stand's point).
                if (figure != null && figure.FacetTransform != null) at = figure.FacetTransform.position;
                var presenter = stand.GetComponentInChildren<CharacterFigurePresenter>();
                int props = presenter != null && presenter.ClipProps != null ? presenter.ClipProps.DrawnCount : 0;
                MeshRenderer setDown = presenter != null && presenter.ClipProps != null ? presenter.ClipProps.SetDownOverlay : null;
                MeshRenderer hers = figure != null ? figure.AshoreOverlay : null;
                stand.TryGetClipPropSurface(out ClipPropSurface surface);
                report.Append(string.Format(CultureInfo.InvariantCulture, "  cell {0}: flow {1:F3} hour {2:F3} stand {3} {4} scrub {5:F3} drawn {6} f{7} lift {8} step {9:F2} props {10} surface {11} rungs {12} sort her {13} set-down {14}\n",
                    k, t, clock.HourOfDay, beat ? "beat" : "none", key, scrub,
                    figure != null ? figure.DrawnStateKey : "-", figure != null ? figure.DrawnFrame : -1, stand.FigureLiftPx,
                    figure != null ? figure.AshoreStepMetres : 0f, props, surface.SetDown, surface.SortRungs,
                    hers != null ? hers.sortingOrder.ToString(CultureInfo.InvariantCulture) : "-",
                    setDown != null ? setDown.sortingOrder.ToString(CultureInfo.InvariantCulture) : "-"));
                byte[] frame = _stage.Capture();
                AssertFigurePixelTargetApplied(name + " cell " + k.ToString(CultureInfo.InvariantCulture));
                crops.Add(CropAround(frame, at));
            }
            WriteSheet(Path.Combine(output, name + ".png"), crops);
            foreach (Texture2D c in crops) Object.DestroyImmediate(c);
        }

        IEnumerator Still(HiddenHarbours.Environment.GameClock clock, string output, string name, Vector2 at, double flow,
                          StringBuilder report)
        {
            clock.SeekTo(flow);
            Time.timeScale = 1f;
            _stage.Camera.transform.position = new Vector3(at.x, at.y, _stage.Camera.transform.position.z);
            yield return new WaitForSecondsRealtime(2f);
            Time.timeScale = 0f;
            TickLight();
            for (int i = 0; i < 4; i++) yield return null;
            var texture = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
            texture.LoadRawTextureData(_stage.Capture());
            AssertFigurePixelTargetApplied(name);
            texture.Apply();
            File.WriteAllBytes(Path.Combine(output, name + ".png"), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            report.Append(name).Append(": hour ").Append(clock.HourOfDay.ToString("F3", CultureInfo.InvariantCulture)).Append('\n');
        }

        static void TickLight()
        {
            foreach (var cycle in Object.FindObjectsByType<DayNightController>(FindObjectsSortMode.None))
                typeof(DayNightController).GetMethod("Tick", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(cycle, null);
            if (MoodGradeDirector.Instance != null) MoodGradeDirector.Instance.Tick();
        }

        Texture2D CropAround(byte[] frame, Vector2 world)
        {
            var full = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
            full.LoadRawTextureData(frame);
            full.Apply();
            Vector3 s = _stage.Camera.WorldToScreenPoint(new Vector3(world.x, world.y, 0f));
            float scaleX = _stage.Width / (float)_stage.Camera.pixelWidth, scaleY = _stage.Height / (float)_stage.Camera.pixelHeight;
            int cx = Mathf.RoundToInt(s.x * scaleX), cy = Mathf.RoundToInt(s.y * scaleY);
            int x0 = Mathf.Clamp(cx - CropW / 2, 0, Mathf.Max(0, _stage.Width - CropW));
            int y0 = Mathf.Clamp(cy - CropH / 4, 0, Mathf.Max(0, _stage.Height - CropH));
            int w = Mathf.Min(CropW, _stage.Width), h = Mathf.Min(CropH, _stage.Height);
            var crop = new Texture2D(w, h, TextureFormat.RGBA32, false);
            crop.SetPixels(full.GetPixels(x0, y0, w, h));
            crop.Apply();
            Object.DestroyImmediate(full);
            return crop;
        }

        static void WriteSheet(string path, List<Texture2D> cells)
        {
            if (cells.Count == 0) return;
            int w = cells[0].width, h = cells[0].height;
            int cols = Mathf.Min(SheetColumns, cells.Count), rows = (cells.Count + cols - 1) / cols;
            var sheet = new Texture2D(cols * w + (cols + 1) * SheetGap, rows * h + (rows + 1) * SheetGap, TextureFormat.RGBA32, false);
            var fill = new Color32[sheet.width * sheet.height];
            for (int i = 0; i < fill.Length; i++) fill[i] = new Color32(24, 24, 24, 255);
            sheet.SetPixels32(fill);
            for (int i = 0; i < cells.Count; i++)
            {
                int col = i % cols, row = rows - 1 - i / cols;
                sheet.SetPixels(SheetGap + col * (w + SheetGap), SheetGap + row * (h + SheetGap), w, h, cells[i].GetPixels());
            }
            sheet.Apply();
            File.WriteAllBytes(path, sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
        }

        /// <summary>The figures must be drawn on the art-pixel grid, as in play. The figure pixel target
        /// publishes its map only for a camera it recorded for (it refuses a pixel perfect camera with any
        /// crop), so a zero map after a render with figures live means they fell back to screen resolution.</summary>
        static void AssertFigurePixelTargetApplied(string what)
        {
            if (!GameServices.FigurePixelTarget || !IsoFacetFigureTarget.FiguresLive) return;
            Assert.AreNotEqual(Vector4.zero, Shader.GetGlobalVector(IsoFacetFigureTarget.PixelMapId),
                what + ": figures are live but the figure pixel target did not apply to this render, so they " +
                "are drawn at screen resolution instead of on the art-pixel grid");
        }

        IEnumerator Lens(float widen)
        {
            // Only the reference resolution: the crop stays None, as the game camera ships. Any other crop makes
            // the figure pixel target refuse the camera and the figures draw at screen resolution.
            int referenceHeight = Mathf.RoundToInt(GameLensHalfHeight * 2f * widen * Read<int>("assetsPPU"));
            Write("refResolutionY", referenceHeight);
            Write("refResolutionX", Mathf.RoundToInt(referenceHeight * _stage.Camera.aspect));
            _lens.enabled = true;
            Time.timeScale = 1f;
            yield return null;
            yield return null;
        }

        T Read<T>(string property) => (T)_lens.GetType().GetProperty(property).GetValue(_lens);
        void Write(string property, object value) => _lens.GetType().GetProperty(property).SetValue(_lens, value);

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (!_capturing) yield break;
            if (_lens != null)
            {
                Write("refResolutionX", _refX);
                Write("refResolutionY", _refY);
                _lens.enabled = _lensEnabled;
                _lens = null;
            }
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
            Time.timeScale = 1f;
            LogAssert.ignoreFailingMessages = false;
            ShellRestart.DestroyPersistentCore();
            ShellFlow.Reset();
            GameServices.Save = _previousSave;
            _capturing = false;
            yield return null;
        }
    }
}
