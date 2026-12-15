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
    /// <b>The tavern's placement pass, in play.</b> An evidence run only, asked for on the command line with
    /// <c>-tavernPlacementPlates &lt;dir&gt;</c> and skipped everywhere else (CI has no graphics device). St Peters with
    /// the player inside the tavern by the street door. Every picture is a fixed framing (an offset from the tavern's
    /// ground point) at a fixed game time, so a run before the pass and one after it give pairs: the whole room at
    /// 21:10 and at 22:00, the stage's west end at 22:00, the backroom and the stair's top at 21:10, the east table
    /// (Bernadette) and the door table (Eileen and Marguerite) at 21:10, each at the game lens and a 3x close. Then
    /// the dance: both couples over one whole loop of the band's cycle at 22:00, twelve frames at a 2x close, cut
    /// into one strip per couple, with every dancer's place, drawn clip and frame against the band's beat clock
    /// written down. Nothing on disk changes but the pictures and the report.
    /// </summary>
    public class TavernPlacementPlatePlayTests
    {
        const string Region = "StPeters";
        const string BuildingName = "tavern";
        const float GameLensHalfHeight = 7.03125f;
        const float CloseLens = 1f / 3f;
        const float StripLens = 0.5f;
        const float SeatedHour = 21f + 10f / 60f, MusicEveningHour = 22f;
        const int StripFrames = 12;
        /// <summary>The kit's beat-locked clips: 24 frames over the band's cycle.</summary>
        const int LoopFrames = 24;
        /// <summary>A couple's cut out of the strip frame, metres across and up (the figures stand about 1.8 m
        /// drawn), around the pair's middle.</summary>
        const float StripCutWide = 1.9f, StripCutHigh = 2.5f, StripCutBelow = 0.45f;

        static readonly Vector2 PlayerStands = new Vector2(2.2f, -2.3f);
        static readonly Vector2 TaproomLook = new Vector2(-1.4f, 0.1f);
        static readonly Vector2 StageWestLook = new Vector2(-4.3f, 2.6f);
        static readonly Vector2 StairTopLook = new Vector2(4.6f, 2.2f);
        static readonly Vector2 BackroomLook = new Vector2(4.4f, 0.2f);
        static readonly Vector2 EastTableLook = new Vector2(1.2f, -0.85f);
        static readonly Vector2 DoorTableLook = new Vector2(-3.0f, -1.25f);

        static readonly string[] Sitters =
            { "routine.bernadette_pitre", "routine.eileen_doiron", "routine.marguerite_leblanc" };
        static readonly string[] StoolNames =
        {
            "door table stool west", "door table stool east", "east table stool west", "east table stool east",
            "stage stool west", "stage stool middle", "stage stool east",
        };

        WharfNightStage _stage;
        ISaveService _previousSave;
        IMusicClock _previousMusic;
        bool _capturing;
        Behaviour _lens;
        int _refX, _refY;
        bool _lensEnabled;

        static readonly IMusicClock Elsewhere = new ElsewhereClock();

        sealed class ElsewhereClock : IMusicClock
        {
            public string MusicId => "music.plate_elsewhere";
            public string VenueId => "venue.plate_elsewhere";
            public bool Playing => true;
            public float Bpm => 0f;
            public int BeatsPerBar => 0;
            public int LoopBeats => 0;
            public double Beat => 0d;
            public double BeatsSinceStart => 0d;
            public int BeatInBar => 0;
            public int Bar => 0;
            public long Passes => 0;
            public bool Captured => false;
            public double PhaseOver(double cycleBeats) => 0d;
        }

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

        [UnityTest, Timeout(1200000)]
        public IEnumerator TheRoom_TheStage_TheStair_TheSeats_AndTheDanceOverOneLoop()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string output = Arg("-tavernPlacementPlates");
            if (output == null) Assert.Ignore("Tavern placement plates are an explicitly requested GPU evidence run.");
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must not touch the player's save");
            Directory.CreateDirectory(output);
            _capturing = true;
            _previousSave = GameServices.Save;
            GameServices.Save = new PlateSave();

            _stage = new WharfNightStage(Region, "TavernPlacementPlates");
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
            _previousMusic = MusicClocks.Current;
            MusicClocks.Current = Elsewhere;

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

            Transform player = GameServices.PlayerTransform;
            Assert.IsNotNull(player, "no player to stand inside");
            var body = player.GetComponent<Rigidbody2D>();
            Vector2 inside = ground + PlayerStands;
            if (body != null) body.position = inside;
            player.transform.position = inside;

            TavernBandDef band = null;
            foreach (VillagerRoutine v in Object.FindObjectsByType<VillagerRoutine>(FindObjectsSortMode.None))
                if (v.Routine?.Entries != null)
                    foreach (RoutineEntry e in v.Routine.Entries)
                        if (e.Doing is NpcBandActivityDef part) band = part.Band;
            Assert.IsNotNull(band, "the band's def, from a player's routine");
            double perDay = clock.Config.SecondsPerDay;
            double secondsPerBeat = 60d / band.FallbackBpm;
            double cycle = band.BeatsPerLoop * secondsPerBeat;
            double evening = (1.0 + MusicEveningHour / 24.0) * perDay;
            double downbeat = Math.Ceiling(evening / cycle) * cycle + secondsPerBeat * 0.125;
            double seated = (1.0 + SeatedHour / 24.0) * perDay;

            var report = new StringBuilder();
            Transform props = FindProps(tavern.transform);
            report.Append("stools (offset from the tavern's ground point):\n");
            foreach (string name in StoolNames)
            {
                Transform t = props != null ? props.Find(name) : null;
                report.Append(string.Format(CultureInfo.InvariantCulture, "  {0}: {1}\n", name,
                    t != null ? Fmt((Vector2)t.position - ground) : "not stood"));
            }
            Transform shelf = props != null ? props.Find("tool shelf") : null;
            report.Append("tool shelf: ").Append(shelf != null
                ? Fmt((Vector2)shelf.position - ground) + " sprite " + (shelf.GetComponent<SpriteRenderer>()?.sprite?.name ?? "-")
                : "not stood").Append('\n');

            // 21:10: the room, the backroom and stair, and the two tables' sitters.
            yield return Settle(clock, seated);
            yield return Lens(1f);
            yield return Still(clock, output, "room-2110-game-lens", ground + TaproomLook, seated, report);
            yield return Still(clock, output, "stair-top-2110-game-lens", ground + StairTopLook, seated, report);
            yield return Still(clock, output, "east-table-2110-game-lens", ground + EastTableLook, seated, report);
            yield return Lens(CloseLens);
            yield return Still(clock, output, "stair-top-2110-close3x", ground + StairTopLook, seated, report);
            yield return Still(clock, output, "backroom-2110-close3x", ground + BackroomLook, seated, report);
            yield return Still(clock, output, "east-table-2110-close3x", ground + EastTableLook, seated, report);
            yield return Still(clock, output, "door-table-2110-close3x", ground + DoorTableLook, seated, report);
            foreach (string id in Sitters) Seated(report, "21:10", Find(id), props, ground);

            // 22:00: the room and the stage's west end.
            yield return Settle(clock, downbeat);
            yield return Lens(1f);
            yield return Still(clock, output, "room-2200-game-lens", ground + TaproomLook, downbeat, report);
            yield return Still(clock, output, "stage-west-2200-game-lens", ground + StageWestLook, downbeat, report);
            yield return Lens(CloseLens);
            yield return Still(clock, output, "stage-west-2200-close3x", ground + StageWestLook, downbeat, report);
            VillagerRoutine ginny = Find("routine.aunt_ginny");
            if (ginny != null) Seated(report, "22:00 (bodhran)", ginny, props, ground);

            // The dance over one loop: every couple's figures, twelve frames across the band's cycle.
            var couples = new Dictionary<string, List<(VillagerRoutine v, NpcDanceActivityDef spot)>>();
            foreach (VillagerRoutine v in Object.FindObjectsByType<VillagerRoutine>(FindObjectsSortMode.None))
            {
                if (v.Routine?.Entries == null) continue;
                float[] hours = new float[v.Routine.Entries.Length];
                for (int i = 0; i < hours.Length; i++) hours[i] = v.Routine.Entries[i].StartHour;
                int at = RoutineSchedule.BlockIndexAt(MusicEveningHour, hours);
                if (at < 0 || !(v.Routine.Entries[at].Doing is NpcDanceActivityDef spot)) continue;
                if (!couples.TryGetValue(spot.CoupleId, out var pair)) couples[spot.CoupleId] = pair = new List<(VillagerRoutine, NpcDanceActivityDef)>();
                pair.Add((v, spot));
            }
            report.Append(couples.Count).Append(" couple(s) whose routine dances at 22:00\n");
            (Vector2 floorMin, Vector2 floorMax) = (ground + StPetersTavernStage + band.DanceFloor.min,
                                                    ground + StPetersTavernStage + band.DanceFloor.max);
            yield return Lens(StripLens);
            Vector2 floorMid = (floorMin + floorMax) * 0.5f;
            var cuts = new Dictionary<string, List<Texture2D>>();
            foreach (string c in couples.Keys) cuts[c] = new List<Texture2D>();
            for (int f = 0; f < StripFrames; f++)
            {
                double flow = downbeat + cycle * f / StripFrames;
                Texture2D frame = null;
                yield return Frame(clock, floorMid, flow, t => frame = t);
                double phase = band.LoopPhase(null, clock.FlowSeconds);
                int want = TavernClipSchedule.FrameFromLoopPhase(phase, LoopFrames);
                report.Append(string.Format(CultureInfo.InvariantCulture, "dance frame {0}: phase {1:F4} beat {2:F2} band frame {3}\n",
                                            f, phase, phase * band.BeatsPerLoop, want));
                foreach (KeyValuePair<string, List<(VillagerRoutine v, NpcDanceActivityDef spot)>> couple in couples)
                {
                    Vector2 mid = Vector2.zero;
                    foreach ((VillagerRoutine v, _) in couple.Value) mid += (Vector2)v.transform.position;
                    mid /= Mathf.Max(1, couple.Value.Count);
                    cuts[couple.Key].Add(Cut(frame, mid));
                    foreach ((VillagerRoutine v, NpcDanceActivityDef spot) in couple.Value)
                    {
                        var figure = v.GetComponentInChildren<IsoCharacterFigureRenderer>();
                        var stand = v.GetComponent<NpcFigureStand>();
                        Vector2 p = v.transform.position;
                        bool onFloor = p.x >= floorMin.x && p.x <= floorMax.x && p.y >= floorMin.y && p.y <= floorMax.y;
                        Vector2 spotAt = ground + StPetersTavernStage + spot.OffsetFromStation;
                        string key = null;
                        bool beat = stand != null && stand.TryGetFigureBeat(out key, out _, out _, out _);
                        report.Append(string.Format(CultureInfo.InvariantCulture,
                            "  {0} {1} {2}: at {3} (spot {4}, off {5:F3} m) on floor {6} drawn {7} f{8} beat-locked {9} on the band's frame {10}\n",
                            couple.Key, spot.Role, v.Routine.Id, Fmt(p - ground), Fmt(spotAt - ground), Vector2.Distance(p, spotAt),
                            onFloor, figure != null ? figure.DrawnStateKey : "-", figure != null ? figure.DrawnFrame : -1,
                            beat && figure != null && figure.DrawnStateKey == key, figure != null && figure.DrawnFrame == want));
                    }
                }
                Object.DestroyImmediate(frame);
            }
            foreach (KeyValuePair<string, List<Texture2D>> couple in cuts)
            {
                if (couple.Value.Count == 0) continue;
                int w = couple.Value[0].width, h = couple.Value[0].height;
                var strip = new Texture2D(w * couple.Value.Count, h, TextureFormat.RGBA32, false);
                for (int i = 0; i < couple.Value.Count; i++)
                {
                    strip.SetPixels(i * w, 0, w, h, couple.Value[i].GetPixels());
                    Object.DestroyImmediate(couple.Value[i]);
                }
                strip.Apply();
                File.WriteAllBytes(Path.Combine(output, $"dance-strip-{couple.Key.Replace('.', '_')}-2200-2x-{StripFrames}f.png"), strip.EncodeToPNG());
                Object.DestroyImmediate(strip);
            }

            File.WriteAllText(Path.Combine(output, "tavern-placement.txt"), report.ToString());
        }

        /// <summary>The stage's station, an offset from the tavern's ground point (the band's rectangles and spots are
        /// measured from it). Read here from the scene's own station row so the plate depends on nothing editor-side.</summary>
        static Vector2 StPetersTavernStage => _stageStation;
        static Vector2 _stageStation;

        static Transform FindProps(Transform tavern)
        {
            Transform props = null;
            foreach (Transform t in tavern.GetComponentsInChildren<Transform>(true))
                if (t.name == "tool shelf") { props = t.parent; break; }
            foreach (RoutineStations s in Object.FindObjectsByType<RoutineStations>(FindObjectsSortMode.None))
                if (s.TryFind(StPetersRoutinesStage, out RoutineStationEntry e))
                    _stageStation = e.Position - (Vector2)tavern.position;
            return props;
        }

        const string StPetersRoutinesStage = "station.st_peters.tavern_stage";

        static string Fmt(Vector2 v) => string.Format(CultureInfo.InvariantCulture, "({0:F3}, {1:F3})", v.x, v.y);

        static void Seated(StringBuilder report, string when, VillagerRoutine v, Transform props, Vector2 ground)
        {
            if (v == null || !v.isActiveAndEnabled) { report.Append("  ").Append(when).Append(": not drawn\n"); return; }
            var figure = v.GetComponentInChildren<IsoCharacterFigureRenderer>();
            Vector2 p = v.transform.position;
            string nearest = "-";
            float best = float.MaxValue;
            Vector2 stool = Vector2.zero;
            if (props != null)
                foreach (string name in StoolNames)
                {
                    Transform t = props.Find(name);
                    if (t == null) continue;
                    float d = Vector2.Distance(t.position, p);
                    if (d < best) { best = d; nearest = name; stool = t.position; }
                }
            report.Append(string.Format(CultureInfo.InvariantCulture,
                "  {0} {1}: ground point {2}, nearest stool {3} at {4}, ground point minus stool {5}, drawn {6} f{7}\n",
                when, v.Routine.Id, Fmt(p - ground), nearest, Fmt(stool - ground), Fmt(p - stool),
                figure != null ? figure.DrawnStateKey : "-", figure != null ? figure.DrawnFrame : -1));
        }

        static VillagerRoutine Find(string routineId) =>
            Array.Find(Object.FindObjectsByType<VillagerRoutine>(FindObjectsInactive.Include, FindObjectsSortMode.None),
                       x => x.Routine != null && x.Routine.Id == routineId);

        Texture2D Cut(Texture2D frame, Vector2 mid)
        {
            float pxPerMetre = _stage.Height / (GameLensHalfHeight * 2f * StripLens);
            int w = Mathf.RoundToInt(StripCutWide * pxPerMetre), h = Mathf.RoundToInt(StripCutHigh * pxPerMetre);
            Vector3 vp = _stage.Camera.WorldToViewportPoint(new Vector3(mid.x, mid.y, 0f));
            int cx = Mathf.RoundToInt(vp.x * frame.width), y0 = Mathf.RoundToInt(vp.y * frame.height - StripCutBelow * pxPerMetre);
            int x0 = Mathf.Clamp(cx - w / 2, 0, frame.width - w);
            y0 = Mathf.Clamp(y0, 0, frame.height - h);
            var cut = new Texture2D(w, h, TextureFormat.RGBA32, false);
            cut.SetPixels(frame.GetPixels(x0, y0, w, h));
            cut.Apply();
            return cut;
        }

        IEnumerator Settle(HiddenHarbours.Environment.GameClock clock, double flow)
        {
            clock.SeekTo(flow);
            Time.timeScale = 1f;
            for (int i = 0; i < 20; i++) yield return null;
            yield return new WaitForSecondsRealtime(2f); // the lamps look at the clock once a real second
            MusicClocks.Current = Elsewhere;
        }

        IEnumerator Frame(HiddenHarbours.Environment.GameClock clock, Vector2 at, double flow, Action<Texture2D> got)
        {
            clock.SeekTo(flow);
            Time.timeScale = 1f;
            _stage.Camera.transform.position = new Vector3(at.x, at.y, _stage.Camera.transform.position.z);
            yield return new WaitForSecondsRealtime(2f);
            MusicClocks.Current = Elsewhere;
            Time.timeScale = 0f;
            TickLight();
            for (int i = 0; i < 4; i++) yield return null;
            var texture = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
            texture.LoadRawTextureData(_stage.Capture());
            texture.Apply();
            got(texture);
        }

        IEnumerator Still(HiddenHarbours.Environment.GameClock clock, string output, string name, Vector2 at, double flow,
                          StringBuilder report)
        {
            Texture2D texture = null;
            yield return Frame(clock, at, flow, t => texture = t);
            File.WriteAllBytes(Path.Combine(output, name + ".png"), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            report.Append(name).Append(": hour ").Append(clock.HourOfDay.ToString("F3", CultureInfo.InvariantCulture))
                  .Append(" camera ").Append(Fmt(at)).Append('\n');
        }

        static void TickLight()
        {
            foreach (var cycle in Object.FindObjectsByType<DayNightController>(FindObjectsSortMode.None))
                typeof(DayNightController).GetMethod("Tick", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(cycle, null);
            if (MoodGradeDirector.Instance != null) MoodGradeDirector.Instance.Tick();
        }

        IEnumerator Lens(float widen)
        {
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
            MusicClocks.Current = _previousMusic;
            _previousMusic = null;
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
