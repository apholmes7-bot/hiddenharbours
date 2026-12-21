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
    /// Evidence plates for Junior's clam bucket: the clock runs at game speed and a frame is taken every half real
    /// second as he fetches the bucket and starts digging, and as he packs up at his hour; at the game's zoom and
    /// closer; and stills of three people who could dig beside him. GPU and explicit request only
    /// (<c>-clamBucketPlates &lt;folder&gt;</c>); ignored otherwise.
    /// </summary>
    public class ClamBucketPlatePlayTests
    {
        const string Region = "StPeters";
        const string KeeperId = "routine.junior_poirier";
        const string DigStation = "station.st_peters.flats_dig";
        const float GameLensHalfHeight = 7.03125f;
        const float Interval = 0.5f;
        static readonly Vector2 Look = new Vector2(0.6f, -1.6f);

        WharfNightStage _stage;
        ISaveService _previousSave;
        IMusicClock _previousMusic;
        bool _loaded;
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

        static HiddenHarbours.Environment.GameClock Clock()
        {
            var clock = GameServices.Clock as HiddenHarbours.Environment.GameClock;
            if (clock == null) clock = Object.FindAnyObjectByType<HiddenHarbours.Environment.GameClock>();
            Assert.IsNotNull(clock, "no game clock in the region");
            return clock;
        }

        static VillagerRoutine Keeper()
        {
            foreach (VillagerRoutine v in Object.FindObjectsByType<VillagerRoutine>(FindObjectsInactive.Include))
                if (v.Routine != null && v.Routine.Id == KeeperId && !v.IsVisitor) return v;
            return null;
        }

        static bool TryStation(string stationId, out RoutineStationEntry station)
        {
            foreach (RoutineStations t in Object.FindObjectsByType<RoutineStations>(FindObjectsInactive.Include))
                if (t.TryFind(stationId, out station)) return true;
            station = default;
            return false;
        }

        static VillagerRoutine Someone(string routineId)
        {
            foreach (VillagerRoutine v in Object.FindObjectsByType<VillagerRoutine>(FindObjectsInactive.Include))
                if (v.Routine != null && v.Routine.Id == routineId && !v.IsVisitor) return v;
            return null;
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator Plates_JuniorsBucket_AtGameSpeed_AndThreeCompanions()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string output = Arg("-clamBucketPlates");
            if (output == null) Assert.Ignore("The clam bucket plates are an explicitly requested GPU evidence run.");
            Directory.CreateDirectory(output);

            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must not touch the player's save");
            _loaded = true;
            _previousSave = GameServices.Save;
            GameServices.Save = new PlateSave();
            _stage = new WharfNightStage(Region, "ClamBucketPlates");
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
            Vector2 at = dig.Position + Look;
            Transform player = GameServices.PlayerTransform;
            if (player != null)
            {
                var body = player.GetComponent<Rigidbody2D>();
                Vector2 stand = at + new Vector2(5f, 3f);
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

            VillagerRoutine junior = Keeper();
            Assert.IsNotNull(junior, "Junior has no figure in St Peters");
            var report = new StringBuilder();
            yield return Seek(0, 12f);   // a Monday: Wednesday (day 2) is his creek morning
            RoutinePlan plan = junior.Today;
            float perHour = clock.Config.SecondsPerDay / 24f;
            int am = -1, pm = -1;
            for (int b = 0; b < plan.BlockCount; b++)
                if (plan.DoingAt(b) is NpcChoreographyActivityDef) { if (am < 0) am = b; else pm = b; }
            Assert.That(am, Is.GreaterThanOrEqualTo(0));
            Assert.That(pm, Is.GreaterThan(am));
            float amArrive = plan.ArrivalHour(am, perHour);
            float pmLeave = plan.DepartureHours[pm + 1];
            report.AppendFormat(CultureInfo.InvariantCulture, "morning block {0} arrives {1:F3}; afternoon block {2} leaves {3:F3}\n",
                                am, amArrive, pm, pmLeave);

            float mFrom = amArrive - 6f / perHour, mUntil = amArrive + 34f / perHour;
            float eFrom = pmLeave - 26f / perHour, eUntil = pmLeave + 6f / perHour;
            yield return Lens(1f);
            yield return Run(output, "morning-game", 0, mFrom, mUntil, at, junior, report);
            yield return Lens(0.5f);
            yield return Run(output, "morning-near", 1, mFrom, mUntil, at, junior, report);
            yield return Lens(1f);
            yield return Run(output, "evening-game", 3, eFrom, eUntil, at, junior, report);
            yield return Lens(0.5f);
            yield return Run(output, "evening-near", 4, eFrom, eUntil, at, junior, report);
            // The bucket through the day: a frame at 9:00, 11:30, 16:00 (it fills).
            yield return Lens(0.5f);
            yield return Run(output, "fill-0900", 5, 9f, 9f + 1f / perHour, at, junior, report);
            yield return Run(output, "fill-1130", 5, 11.5f, 11.5f + 1f / perHour, at, junior, report);
            yield return Run(output, "fill-1600", 5, 16f, 16f + 1f / perHour, at, junior, report);

            // Companions: Eileen is at the flats lookout in her own day (17:30); Raymond and Gisele are stood beside
            // him for the picture only (their routine paused, nothing saved).
            yield return Lens(0.5f);
            yield return Run(output, "companion-eileen-own-day", 5, 17.5f, 17.5f + 1f / perHour, at, junior, report);
            foreach (string who in new[] { "routine.raymond_poirier", "routine.gisele_poirier", "routine.eileen_doiron" })
            {
                VillagerRoutine c = Someone(who);
                if (c == null) { report.Append(who).Append(": no figure\n"); continue; }
                yield return Seek(5, 16f);
                c.enabled = false;
                Vector2 beside = dig.Position + new Vector2(1.6f, 0.4f);
                c.transform.position = new Vector3(beside.x, beside.y, c.transform.position.z);
                yield return Run(output, "companion-" + who.Substring(8), 5, 16f, 16f + 1f / perHour, at, junior, report);
                c.enabled = true;
            }
            File.WriteAllText(Path.Combine(output, "clam-bucket-frames.txt"), report.ToString());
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

        IEnumerator Run(string output, string name, int day, float from, float until, Vector2 at, VillagerRoutine junior,
                        StringBuilder report)
        {
            _stage.Camera.transform.position = new Vector3(at.x, at.y, _stage.Camera.transform.position.z);
            string folder = Path.Combine(output, name);
            Directory.CreateDirectory(folder);
            var clock = Clock();
            if (Math.Abs(clock.TotalSeconds - (day + from / 24.0) * clock.Config.SecondsPerDay) > 0.5d) yield return Seek(day, from);
            double start = (day + from / 24.0) * clock.Config.SecondsPerDay;
            double end = (day + until / 24.0) * clock.Config.SecondsPerDay;
            clock.IsPaused = false;
            NpcChoreographyProps props = junior.GetComponent<NpcChoreographyProps>();
            int frame = 0;
            report.Append("== ").Append(name).Append('\n');
            for (double t = start; t <= end; t += Interval)
            {
                while (clock.TotalSeconds < t) yield return null;
                TickLight();
                yield return null;
                var texture = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
                texture.LoadRawTextureData(_stage.Capture());
                texture.Apply();
                File.WriteAllBytes(Path.Combine(folder, $"{frame:000}.png"), texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                report.AppendFormat(CultureInfo.InvariantCulture, "{0} {1:000} {2:F4} pos ({3:F2},{4:F2}) walk {5} block {6}",
                                    name, frame, clock.HourOfDay, junior.transform.position.x, junior.transform.position.y,
                                    junior.Pose.Walking, junior.Pose.BlockIndex);
                if (props != null)
                    foreach (SpriteRenderer p in props.Pictures)
                        if (p != null)
                            report.AppendFormat(CultureInfo.InvariantCulture, " bucket {0} {1} @({2:F2},{3:F2})",
                                                p.gameObject.activeSelf ? "on" : "off", p.sprite != null ? p.sprite.name : "-",
                                                p.transform.position.x, p.transform.position.y);
                report.Append('\n');
                frame++;
            }
            clock.IsPaused = true;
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
