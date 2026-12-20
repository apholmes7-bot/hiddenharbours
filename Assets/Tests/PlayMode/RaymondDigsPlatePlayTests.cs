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
    /// Evidence plates for Raymond digging beside Junior on the flats: the clock is stepped one real second at a time
    /// (three frames settled after each step before the grab) as Raymond arrives with his bucket, as the two dig, and as
    /// he lifts his bucket and walks home; at the game's zoom and closer; a game-speed run for a clip; and stills of
    /// Raymond in his yard hour and at the dig. Also checks, in play, that the two figures are never within a body width
    /// of each other while both are there. GPU and explicit request only (<c>-raymondDigsPlates &lt;folder&gt;</c>).
    /// Add <c>-rig12SkinPairs</c> in the editor for matched rig 10/12 stills and the stepped distance log.
    /// </summary>
    public partial class RaymondDigsPlatePlayTests
    {
        const string Region = "StPeters";
        const string JuniorId = "routine.junior_poirier";
        const string RaymondId = "routine.raymond_poirier";
        const string DigStation = "station.st_peters.flats_dig";
        const string BesideStation = "station.st_peters.flats_dig_b";
        const string YardStation = "station.st_peters.farmhouse_dooryard_c";
        const float GameLensHalfHeight = 7.03125f;
        const float StepSeconds = 1f;
        const int SettleFrames = 3;
        const float ClipInterval = 0.25f;
        const float BodyWidth = 0.7f;   // GameConfig.OverTheSideBodyWidthMetres' default

        WharfNightStage _stage;
        ISaveService _previousSave;
        IMusicClock _previousMusic;
        bool _loaded;
        bool _skinPairs;
        Behaviour _lens;
        int _refX, _refY;
        bool _lensEnabled;
        float _closest = float.MaxValue;
        Vector2 _flats;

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

        static HiddenHarbours.Environment.GameClock Clock()
        {
            var clock = GameServices.Clock as HiddenHarbours.Environment.GameClock;
            if (clock == null) clock = Object.FindAnyObjectByType<HiddenHarbours.Environment.GameClock>();
            Assert.IsNotNull(clock, "no game clock in the region");
            return clock;
        }

        static VillagerRoutine Someone(string routineId)
        {
            foreach (VillagerRoutine v in Object.FindObjectsByType<VillagerRoutine>(FindObjectsInactive.Include))
                if (v.Routine != null && v.Routine.Id == routineId && !v.IsVisitor) return v;
            return null;
        }

        static bool TryStation(string stationId, out RoutineStationEntry station)
        {
            foreach (RoutineStations t in Object.FindObjectsByType<RoutineStations>(FindObjectsInactive.Include))
                if (t.TryFind(stationId, out station)) return true;
            station = default;
            return false;
        }

        [UnityTest, Timeout(3600000)]
        public IEnumerator Plates_RaymondDigsBesideJunior()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string output = Arg("-raymondDigsPlates");
            if (output == null) Assert.Ignore("The Raymond dig plates are an explicitly requested GPU evidence run.");
            Directory.CreateDirectory(output);

            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must not touch the player's save");
            _loaded = true;
            _previousSave = GameServices.Save;
            GameServices.Save = new PlateSave();
            _stage = new WharfNightStage(Region, "RaymondDigsPlates");
            yield return _stage.Load();
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>()) opening.enabled = false;
            var clock = Clock();
            GameServices.Clock = clock;
            GameServices.Config = clock.Config;
            clock.IsPaused = true;
            clock.IsHeld = false;
            _previousMusic = MusicClocks.Current;

            Assert.That(TryStation(DigStation, out RoutineStationEntry dig), Is.True, DigStation);
            Assert.That(TryStation(BesideStation, out RoutineStationEntry beside), Is.True, BesideStation);
            Assert.That(TryStation(YardStation, out RoutineStationEntry yard), Is.True, YardStation);
            Vector2 at = (dig.Position + beside.Position) * 0.5f + new Vector2(0f, -0.4f);
            _flats = at;
            Transform player = GameServices.PlayerTransform;
            if (player != null)
            {
                var body = player.GetComponent<Rigidbody2D>();
                Vector2 stand = at + new Vector2(6f, 4f);
                if (body != null) body.position = stand;
                player.position = stand;
            }
            Time.timeScale = 1f;
            yield return _stage.FrameOn(at);
            var follow = Object.FindAnyObjectByType<CameraFollow>();
            if (follow != null) follow.enabled = false;
            _lens = _stage.Camera.GetComponent("PixelPerfectCamera") as Behaviour;
            Assert.IsNotNull(_lens);
            _refX = Read<int>("refResolutionX");
            _refY = Read<int>("refResolutionY");
            _lensEnabled = _lens.enabled;

            VillagerRoutine junior = Someone(JuniorId), raymond = Someone(RaymondId);
            Assert.IsNotNull(junior, "Junior has no figure in St Peters");
            Assert.IsNotNull(raymond, "Raymond has no figure in St Peters");
            var report = new StringBuilder();
            yield return Seek(0, 12f);   // a Monday
            RoutinePlan plan = raymond.Today;
            float perHour = clock.Config.SecondsPerDay / 24f;
            int block = -1;
            for (int b = 0; b < plan.BlockCount; b++)
                if (plan.DoingAt(b) is NpcChoreographyActivityDef) block = b;
            Assert.That(block, Is.GreaterThanOrEqualTo(0), "Raymond has no acted work today");
            float arrive = plan.ArrivalHour(block, perHour);
            float leave = plan.DepartureHours[(block + 1) % plan.BlockCount];
            report.AppendFormat(CultureInfo.InvariantCulture, "Raymond's flats block {0}: arrives {1:F3} h, leaves {2:F3} h\n",
                                block, arrive, leave);

            float aFrom = arrive - 12f / perHour, aUntil = arrive + 28f / perHour;
            float dFrom = (arrive + leave) * 0.5f, dUntil = dFrom + 30f / perHour;
            float lFrom = leave - 24f / perHour, lUntil = leave + 14f / perHour;
#if UNITY_EDITOR
            _skinPairs = Array.IndexOf(System.Environment.GetCommandLineArgs(), "-rig12SkinPairs") >= 0;
            if (_skinPairs) yield return CompareSkins(output, dFrom + 3f / perHour, raymond);
#endif
            foreach ((string name, float from, float until) in new[] { ("arrive", aFrom, aUntil), ("dig", dFrom, dUntil), ("leave", lFrom, lUntil) })
            {
                yield return Lens(1f);
                yield return Stepped(output, name + "-game", 0, from, until, at, junior, raymond, report);
                yield return Lens(0.5f);
                yield return Stepped(output, name + "-near", 0, from, until, at, junior, raymond, report);
            }
            if (!_skinPairs)
            {
                // A game-speed run for the clip: the last of the digging, the lift and the walk away.
                yield return Lens(0.5f);
                yield return Running(output, "clip-near", 0, leave - 30f / perHour, leave + 10f / perHour, at, junior, raymond, report);

                // Stills of Raymond: his yard hour (what his afternoon was all through before), and at the dig.
                yield return Lens(0.35f);
                Vector2 yardLook = yard.Position + new Vector2(0f, 0.6f);
                yield return Stepped(output, "still-yard", 0, 13.5f, 13.5f, yardLook, junior, raymond, report);
                Vector2 raymondLook = beside.Position + new Vector2(0.4f, 0.6f);
                yield return Stepped(output, "still-dig", 0, dFrom + 3f / perHour, dFrom + 9f / perHour, raymondLook, junior, raymond, report);
            }

            report.AppendFormat(CultureInfo.InvariantCulture, "closest the two came while both were on the flats: {0:F2} m\n", _closest);
            File.WriteAllText(Path.Combine(output, "raymond-digs-frames.txt"), report.ToString());
            Assert.That(_closest, Is.GreaterThan(BodyWidth), "the two figures came within a body width");
        }

        IEnumerator Seek(int day, float hour)
        {
            var clock = Clock();
            clock.IsPaused = true;
            clock.SeekTo((day + hour / 24.0) * clock.Config.SecondsPerDay);
            Time.timeScale = 1f;
            for (int i = 0; i < 12; i++) yield return null;
            yield return new WaitForSecondsRealtime(0.6f);
        }

        /// <summary>The clock stepped a real second at a time, paused, three frames settled after each step.</summary>
        IEnumerator Stepped(string output, string name, int day, float from, float until, Vector2 at, VillagerRoutine junior,
                            VillagerRoutine raymond, StringBuilder report)
        {
            _stage.Camera.transform.position = new Vector3(at.x, at.y, _stage.Camera.transform.position.z);
            string folder = Path.Combine(output, name);
            if (!_skinPairs) Directory.CreateDirectory(folder);
            var clock = Clock();
            yield return Seek(day, from);
            double start = (day + from / 24.0) * clock.Config.SecondsPerDay;
            double end = (day + until / 24.0) * clock.Config.SecondsPerDay;
            report.Append("== ").Append(name).Append('\n');
            int frame = 0;
            for (double t = start; t <= end + 1e-6; t += StepSeconds)
            {
                clock.IsPaused = true;
                clock.SeekTo(t);
                for (int i = 0; i < SettleFrames; i++) yield return null;
                TickLight();
                Grab(folder, frame, name, junior, raymond, report);
                frame++;
            }
        }

        /// <summary>The clock running at game speed, a frame taken every <see cref="ClipInterval"/> real seconds.</summary>
        IEnumerator Running(string output, string name, int day, float from, float until, Vector2 at, VillagerRoutine junior,
                            VillagerRoutine raymond, StringBuilder report)
        {
            _stage.Camera.transform.position = new Vector3(at.x, at.y, _stage.Camera.transform.position.z);
            string folder = Path.Combine(output, name);
            Directory.CreateDirectory(folder);
            var clock = Clock();
            yield return Seek(day, from);
            double start = (day + from / 24.0) * clock.Config.SecondsPerDay;
            double end = (day + until / 24.0) * clock.Config.SecondsPerDay;
            report.Append("== ").Append(name).Append('\n');
            clock.IsPaused = false;
            int frame = 0;
            for (double t = start; t <= end; t += ClipInterval)
            {
                while (clock.TotalSeconds < t) yield return null;
                TickLight();
                yield return null;
                Grab(folder, frame, name, junior, raymond, report);
                frame++;
            }
            clock.IsPaused = true;
        }

        void Grab(string folder, int frame, string name, VillagerRoutine junior, VillagerRoutine raymond, StringBuilder report)
        {
            if (!_skinPairs)
            {
                var texture = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
                texture.LoadRawTextureData(_stage.Capture());
                texture.Apply();
                File.WriteAllBytes(Path.Combine(folder, $"{frame:000}.png"), texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
            }
            var clock = Clock();
            report.AppendFormat(CultureInfo.InvariantCulture, "{0} {1:000} {2:F4}", name, frame, clock.HourOfDay);
            foreach ((string who, VillagerRoutine v) in new[] { ("J", junior), ("R", raymond) })
            {
                report.AppendFormat(CultureInfo.InvariantCulture, " {0} ({1:F2},{2:F2}) walk {3} block {4} face {5:F0}",
                                    who, v.transform.position.x, v.transform.position.y, v.Pose.Walking, v.Pose.BlockIndex,
                                    v.Pose.HeadingDegrees);
                NpcChoreographyProps props = v.GetComponent<NpcChoreographyProps>();
                if (props != null)
                    foreach (SpriteRenderer p in props.Pictures)
                        if (p != null)
                            report.AppendFormat(CultureInfo.InvariantCulture, " bucket {0} {1} @({2:F2},{3:F2})",
                                                p.gameObject.activeSelf ? "on" : "off", p.sprite != null ? p.sprite.name : "-",
                                                p.transform.position.x, p.transform.position.y);
            }
            bool jThere = Vector2.Distance(junior.transform.position, _flats) < 6f;
            bool rThere = Vector2.Distance(raymond.transform.position, _flats) < 6f;
            if (jThere && rThere)
            {
                float d = Vector2.Distance(raymond.transform.position, junior.transform.position);
                _closest = Mathf.Min(_closest, d);
                report.AppendFormat(CultureInfo.InvariantCulture, " apart {0:F2}", d);
            }
            report.Append('\n');
        }

        static void TickLight()
        {
            foreach (var cycle in Object.FindObjectsByType<DayNightController>())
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
            if (!_loaded) yield break;
            MusicClocks.Current = _previousMusic;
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
            _loaded = false;
            yield return null;
        }
    }
}
