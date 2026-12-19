using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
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
    /// <b>The general store opening and closing, in play.</b> An evidence run only, asked for on the command line
    /// with <c>-storeClosingPlates &lt;dir&gt;</c> and skipped everywhere else (CI has no graphics device). St Peters
    /// with the player away down the lane: the store front at the game lens through the morning opening, the working
    /// day and the evening closing, with the storekeeper's place, block, drawn clip and the front's state written
    /// down for every picture. Nothing on disk changes but the pictures and the report.
    /// </summary>
    public class ZzStoreClosingPlates
    {
        const string Region = "StPeters";
        const string StoreName = "generalStore";
        const string KeeperId = "routine.marguerite_leblanc";
        const float GameLensHalfHeight = 7.03125f;
        const int Day = 1;
        static readonly Vector2 StoreLook = new Vector2(0f, -3.4f);
        static readonly Vector2 PlayerAway = new Vector2(0f, -17f);

        // Game hours to picture. The closing and opening runs are a minute apart so the walk to the board, the
        // reach and the board turning are all on a picture.
        static readonly float[] Hours =
        {
            10f,
            6.95f, 7f + 1f / 60f, 7f + 2f / 60f, 7f + 3f / 60f, 7f + 4f / 60f, 7f + 5f / 60f, 7f + 7f / 60f,
            7f + 10f / 60f, 7f + 13f / 60f, 7f + 16f / 60f,
            17f + 28f / 60f, 17f + 30.5f / 60f, 17f + 31.5f / 60f, 17f + 32.5f / 60f, 17f + 33.5f / 60f,
            17f + 34.5f / 60f, 17f + 36f / 60f, 17f + 38f / 60f, 17f + 41f / 60f, 17f + 44f / 60f, 17f + 48f / 60f,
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

        [UnityTest, Timeout(3600000)]
        public IEnumerator TheStore_OpensAndCloses()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string output = Arg("-storeClosingPlates");
            if (output == null) Assert.Ignore("Store closing plates are an explicitly requested GPU evidence run.");
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must not touch the player's save");
            Directory.CreateDirectory(output);
            _capturing = true;
            _previousSave = GameServices.Save;
            GameServices.Save = new PlateSave();

            _stage = new WharfNightStage(Region, "StoreClosingPlates");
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

            GameObject store = GameObject.Find(StoreName);
            Assert.IsNotNull(store, "the store is not standing in the scene");
            Vector2 ground = store.transform.position;
            Time.timeScale = 1f;
            yield return _stage.FrameOn(ground + StoreLook);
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
            Assert.IsNotNull(player, "no player");
            Put(player, ground + PlayerAway);

            double perDay = clock.Config.SecondsPerDay;
            IEnvironmentService env = GameServices.Environment;
            var report = new StringBuilder();
            report.Append("store ground point ").Append(Fmt(ground)).Append(", day ").Append(Day)
                  .Append(", world seed ").Append(env != null ? env.WorldSeed.ToString(CultureInfo.InvariantCulture) : "-")
                  .Append(", plate ").Append(_stage.Width).Append('x').Append(_stage.Height)
                  .Append(", seconds per day ").Append(perDay.ToString("F1", CultureInfo.InvariantCulture)).Append('\n');

            StoreFront front = store.GetComponentInChildren<StoreFront>(true);
            Assert.IsNotNull(front, "the store has no front");
            report.Append($"front opens {front.Def.OpensHour:F3} closes {front.Def.ClosesHour:F3}\n");
            VillagerRoutine keeper = Find(KeeperId);
            Plan(report, keeper);

            var hours = new List<float>(Hours);
            hours.AddRange(ExtraHours(front));
            hours.Sort();
            foreach (float hour in hours)
            {
                string stamp = Stamp(hour);
                yield return Still(clock, output, $"store-{stamp}", ground + StoreLook, (Day + hour / 24.0) * perDay, report);
                PropertyInfo board = typeof(StoreFront).GetProperty("BoardShowsClosed");
                report.Append($"  displays out {front.DisplaysOut}, shows closed {front.ShowsClosed}, board closed " +
                              $"{(board != null ? board.GetValue(front) : "-")}, pieces showing " +
                              string.Join(" ", front.transform.Cast<Transform>().Where(t => t.gameObject.activeSelf)
                                                    .Select(t => t.name.Replace("front.", ""))) + "\n");
                Where(report, stamp, keeper, ground);
                if (hour == 10f) Pieces(report, front, keeper);
            }
            File.WriteAllText(Path.Combine(output, "store-closing.txt"), report.ToString());
        }

        /// <summary>The moments the front says its board turns, when it can say (read by name, so this harness also
        /// runs on a tree whose front only reads the clock): a still just before, at and after each.</summary>
        static IEnumerable<float> ExtraHours(StoreFront front)
        {
            MethodInfo flips = typeof(StoreFront).GetMethod("FlipHoursToday", BindingFlags.Public | BindingFlags.Instance);
            if (flips == null) yield break;
            if (!(flips.Invoke(front, null) is float[] at)) yield break;
            foreach (float h in at)
            {
                if (float.IsNaN(h)) continue;
                // Walking up, her hand going out (board not yet turned), her hand at it just after the turn, after.
                yield return h - 1.5f / 60f;
                yield return h - 0.15f / 60f;
                yield return h + 0.1f / 60f;
                yield return h + 1.0f / 60f;
            }
        }

        void Pieces(StringBuilder report, StoreFront front, VillagerRoutine keeper)
        {
            foreach (Transform piece in front.transform)
                Point(report, "piece " + piece.name, piece.position);
            Transform building = front.transform.parent;
            Point(report, "store ground", building.position);
            GameObject counter = GameObject.Find("GeneralStoreCounter");
            if (counter != null)
            {
                var sr = counter.GetComponent<SpriteRenderer>();
                Point(report, $"GeneralStoreCounter (renderer {(sr != null && sr.enabled && sr.sprite != null ? "drawn" : "not drawn")})",
                      counter.transform.position);
            }
            if (keeper != null) Point(report, "keeper", keeper.transform.position);
            for (int dx = -3; dx <= 3; dx++)
                Point(report, "grid", building.position + new Vector3(dx, -4f, 0f));
        }

        void Point(StringBuilder report, string what, Vector3 world)
        {
            Vector3 s = _stage.Camera.WorldToScreenPoint(world);
            report.Append(string.Format(CultureInfo.InvariantCulture, "    {0} at {1} on the plate ({2:F1}, {3:F1})\n",
                what, Fmt(world), s.x, _stage.Height - s.y));
        }

        static void Plan(StringBuilder report, VillagerRoutine keeper)
        {
            if (keeper == null) { report.Append("keeper: not in the scene\n"); return; }
            RoutinePlan plan = keeper.Today;
            if (plan == null) { report.Append("keeper: no plan today\n"); return; }
            float secondsPerGameHour = GameServices.SecondsPerDay / RoutineSchedule.HoursPerDay;
            for (int i = 0; i < plan.BlockCount; i++)
            {
                NpcActivityDef doing = plan.DoingAt(i);
                float arrive = plan.DepartureHours[i] + plan.TravelHours(i, secondsPerGameHour);
                report.Append(string.Format(CultureInfo.InvariantCulture,
                    "  block {0}: leaves {1} arrives {2} walk {3:F1} m heading {4:F0} doing {5}\n", i,
                    Stamp(plan.DepartureHours[i], true), Stamp(arrive, true), plan.RouteLengthMetres[i],
                    plan.StandHeadingDegrees[i], doing != null ? doing.Id : "-"));
            }
        }

        static string Stamp(float hour, bool seconds = false)
        {
            int total = Mathf.RoundToInt(hour * 3600f);
            return seconds ? $"{total / 3600:00}:{total / 60 % 60:00}:{total % 60:00}" : $"{total / 3600:00}{total / 60 % 60:00}{total % 60:00}";
        }

        static void Put(Transform player, Vector2 at)
        {
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null) body.position = at;
            player.position = at;
        }

        static string Fmt(Vector2 v) => string.Format(CultureInfo.InvariantCulture, "({0:F2}, {1:F2})", v.x, v.y);

        static void Where(StringBuilder report, string stamp, VillagerRoutine v, Vector2 from)
        {
            if (v == null) return;
            var figure = v.GetComponentInChildren<IsoCharacterFigureRenderer>();
            var sprite = v.GetComponent<SpriteRenderer>();
            RoutinePlan plan = v.Today;
            NpcActivityDef doing = plan != null ? plan.DoingAt(v.Pose.BlockIndex) : null;
            report.Append(string.Format(CultureInfo.InvariantCulture,
                "  {0} keeper: at {1} (from the store {2}), block {3} {4} walking {5}, heading {6:F0}, doing {7}, drawn {8} f{9}, renderer {10}\n",
                stamp, Fmt(v.transform.position), Fmt((Vector2)v.transform.position - from),
                v.Pose.BlockIndex, v.Pose.Activity, v.Pose.Walking, v.Pose.HeadingDegrees, doing != null ? doing.Id : "-",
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
            report.Append(name).Append(": hour ").Append(clock.HourOfDay.ToString("F4", CultureInfo.InvariantCulture))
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
