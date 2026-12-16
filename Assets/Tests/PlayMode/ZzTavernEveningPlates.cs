using System;
using System.Collections;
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
    /// <b>The tavern's evening people, in play.</b> An evidence run only, asked for on the command line with
    /// <c>-tavernEveningPlates &lt;dir&gt;</c> and skipped everywhere else (CI has no graphics device). St Peters on day
    /// 1 with the player inside the tavern by the street door; the store at 17:35; the room and the front at 20:30, 21:00 and 21:10, each at
    /// a fixed framing (an offset from the tavern's ground point) at the game lens, so a run before a change and one
    /// after it give pairs. Every evening person's place, block and drawn clip is written down at each hour. Nothing
    /// on disk changes but the pictures and the report.
    /// </summary>
    public class ZzTavernEveningPlates
    {
        const string Region = "StPeters";
        const string BuildingName = "tavern";
        const float GameLensHalfHeight = 7.03125f;

        static readonly float[] Hours = { 20.5f, 21f, 21f + 10f / 60f };
        const float StoreHour = 17f + 35f / 60f;
        static readonly Vector2 PlayerStands = new Vector2(2.2f, -2.3f);
        static readonly Vector2 RoomLook = new Vector2(-1.4f, 0.1f);
        static readonly Vector2 FrontLook = new Vector2(-5.0f, -5.5f);

        static readonly string[] People =
        {
            "routine.marguerite_leblanc", "routine.eileen_doiron", "routine.junior_poirier", "routine.basil_samson",
            "routine.aunt_ginny", "routine.rose_macisaac", "routine.bernadette_pitre", "routine.lionel_cormier",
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

        [UnityTest, Timeout(900000)]
        public IEnumerator TheStore_TheRoomAndTheFront_AndAFireEvening()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string output = Arg("-tavernEveningPlates");
            if (output == null) Assert.Ignore("Tavern evening plates are an explicitly requested GPU evidence run.");
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must not touch the player's save");
            Directory.CreateDirectory(output);
            _capturing = true;
            _previousSave = GameServices.Save;
            GameServices.Save = new PlateSave();

            _stage = new WharfNightStage(Region, "TavernEveningPlates");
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
            yield return Lens(1f);

            Transform player = GameServices.PlayerTransform;
            Assert.IsNotNull(player, "no player to stand inside");
            var body = player.GetComponent<Rigidbody2D>();
            Vector2 inside = ground + PlayerStands;
            if (body != null) body.position = inside;
            player.transform.position = inside;

            double perDay = clock.Config.SecondsPerDay;
            var report = new StringBuilder();
            report.Append("tavern ground point ").Append(Fmt(ground)).Append(", day 1, world seed ")
                  .Append(GameServices.Environment != null ? GameServices.Environment.WorldSeed.ToString(CultureInfo.InvariantCulture) : "-")
                  .Append('\n');

            // The store at 17:35: shut, nobody behind the counter. The player stands inside it so the room shows.
            GameObject store = GameObject.Find(StoreName);
            Assert.IsNotNull(store, "the store is not standing in the scene");
            var storeRoom = store.GetComponentInChildren<BuildingInterior>(true);
            Assert.IsNotNull(storeRoom, "the store has no interior");
            Vector2 storeCentre = storeRoom.Footprint.Centre;
            Vector2 storeInside = Vector2.Lerp(storeCentre, storeRoom.DoorWorld, 0.45f);
            Put(player, storeInside);
            yield return Still(clock, output, "store-1735-game-lens", storeCentre, (1.0 + StoreHour / 24.0) * perDay, report);
            foreach (string id in People) Where(report, "1735", Find(id), storeCentre);
            Put(player, inside);

            foreach (float hour in Hours)
            {
                double flow = (1.0 + hour / 24.0) * perDay;
                string stamp = Mathf.RoundToInt(hour * 60f) / 60 + "" + (Mathf.RoundToInt(hour * 60f) % 60).ToString("00");
                yield return Still(clock, output, $"room-{stamp}-game-lens", ground + RoomLook, flow, report);
                yield return Still(clock, output, $"front-{stamp}-game-lens", ground + FrontLook, flow, report);
                foreach (string id in People) Where(report, stamp, Find(id), ground);
            }

            // A fire evening (-tavernEveningFire seed:day:hour): the world seed is set for the run (the villagers
            // re-plan on a changed seed), the clock goes to that day, and the camera stands over the people on the
            // sand at the bar head; then the tavern room at 21:00 the same evening.
            string fire = Arg("-tavernEveningFire");
            if (fire != null)
            {
                string[] parts = fire.Split(':');
                int seed = int.Parse(parts[0], CultureInfo.InvariantCulture);
                int day = int.Parse(parts[1], CultureInfo.InvariantCulture);
                float fireHour = float.Parse(parts[2], CultureInfo.InvariantCulture);
                var env = Object.FindFirstObjectByType<HiddenHarbours.Environment.EnvironmentService>();
                Assert.IsNotNull(env);
                typeof(HiddenHarbours.Environment.EnvironmentService)
                    .GetField("_worldSeed", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(env, seed);
                report.Append($"fire evening: world seed {seed}, day {day}\n");
                Vector2 sand; int onSand;
                clock.SeekTo((day + fireHour / 24.0) * perDay);
                Time.timeScale = 1f;
                yield return new WaitForSecondsRealtime(2f);
                sand = PeopleOnTheSand(out onSand);
                report.Append($"  people on the sand at {fireHour:F3}: {onSand}, middle {Fmt(sand)}\n");
                var director = BeachLifeDirector.Instance;
                GameObject fireMiddle = director != null ? director.FirstMiddle : null;
                report.Append($"  beach director {(director != null ? "found" : "missing")}, middles shown " +
                              $"{(director != null ? director.MiddlesShown : 0)}, first middle " +
                              $"{(fireMiddle != null ? Fmt(fireMiddle.transform.position) + " renderers " + fireMiddle.GetComponentsInChildren<Renderer>(true).Length : "-")}\n");
                Put(player, sand + new Vector2(0f, 6f));
                int minutes = Mathf.RoundToInt(fireHour * 60f);
                string stamp = $"{minutes / 60}{minutes % 60:00}";
                yield return Still(clock, output, $"fire-seed{seed}-day{day}-{stamp}-game-lens", sand,
                                   (day + fireHour / 24.0) * perDay, report);
                foreach (string id in People) Where(report, "fire " + stamp, Find(id), sand);
                Put(player, inside);
                yield return Still(clock, output, $"room-seed{seed}-day{day}-2100-game-lens", ground + RoomLook,
                                   (day + 21.0 / 24.0) * perDay, report);
                foreach (string id in People) Where(report, "fire-evening 2100", Find(id), ground);
            }
            File.WriteAllText(Path.Combine(output, "tavern-evening.txt"), report.ToString());
        }

        const string StoreName = "generalStore";

        static void Put(Transform player, Vector2 at)
        {
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null) body.position = at;
            player.position = at;
        }

        /// <summary>The middle of the biggest knot of villagers (each within <see cref="KnotMetres"/> of one of them)
        /// within 15 m of the middle of the beach's gathering lines, and how many are in it: the people at the fire.</summary>
        static Vector2 PeopleOnTheSand(out int count)
        {
            count = 0;
            var lanes = Object.FindFirstObjectByType<RoutineLanes>();
            var library = Resources.Load<BeachLifeLibrary>("BeachLifeLibrary");
            if (lanes == null || library == null) return Vector2.zero;
            BeachActivityDef any = null;
            foreach (BeachActivityDef a in library.Activities) if (any == null && a != null && a.Beach != null) any = a;
            int node = any != null ? lanes.IndexOfNode(any.Beach.LaneNodeName) : -1;
            if (node < 0) return Vector2.zero;
            Vector2 head = lanes.NodePositions[node];
            BeachTransect[] rings = any.Beach.Gatherings;
            if (rings != null && rings.Length > 0)
            {
                head = Vector2.zero;
                foreach (BeachTransect t in rings) head += (t.Top + t.Toe) * 0.5f;
                head /= rings.Length;
            }
            var near = new System.Collections.Generic.List<Vector2>();
            foreach (var v in Object.FindObjectsByType<VillagerRoutine>(FindObjectsSortMode.None))
            {
                Vector2 p = v.transform.position;
                if (Vector2.Distance(p, head) <= RingMetres) near.Add(p);
            }
            Vector2 best = head;
            foreach (Vector2 p in near)
            {
                Vector2 sum = Vector2.zero;
                int n = 0;
                foreach (Vector2 q in near)
                    if (Vector2.Distance(p, q) <= KnotMetres) { sum += q; n++; }
                if (n > count) { count = n; best = sum / n; }
            }
            return best;
        }

        const float KnotMetres = 5f;
        const float RingMetres = 15f;

        static string Fmt(Vector2 v) => string.Format(CultureInfo.InvariantCulture, "({0:F2}, {1:F2})", v.x, v.y);

        static void Where(StringBuilder report, string stamp, VillagerRoutine v, Vector2 ground)
        {
            if (v == null) return;
            var figure = v.GetComponentInChildren<IsoCharacterFigureRenderer>();
            var sprite = v.GetComponent<SpriteRenderer>();
            report.Append(string.Format(CultureInfo.InvariantCulture,
                "  {0} {1}: at {2} (from the tavern {3}), drawn {4} f{5}, renderer {6}\n",
                stamp, v.Routine.Id, Fmt(v.transform.position), Fmt((Vector2)v.transform.position - ground),
                figure != null ? figure.DrawnStateKey : "-", figure != null ? figure.DrawnFrame : -1,
                sprite != null && sprite.enabled ? "on" : "off"));
        }

        static VillagerRoutine Find(string routineId) =>
            Array.Find(Object.FindObjectsByType<VillagerRoutine>(FindObjectsInactive.Include, FindObjectsSortMode.None),
                       x => x.Routine != null && x.Routine.Id == routineId);

        IEnumerator Still(HiddenHarbours.Environment.GameClock clock, string output, string name, Vector2 at, double flow,
                          StringBuilder report)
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
