using System.IO;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using HiddenHarbours.Player;
using SwimPose = HiddenHarbours.Environment.SwimPose;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.PlayMode
{
    public class PorpoiseHostPlayTests
    {
        sealed class Clock : IGameClock
        {
            public double TotalSeconds { get; set; }
            public double FlowSeconds { get; set; }
            public GameTime Now => new GameTime(TotalSeconds);
            public Season Season { get; set; } = Season.HighSummer;
            public int Year => 1;
            public int DayIndex => (int)(TotalSeconds / 1800);
            public int DayOfSeason => DayIndex + 1;
            public Weekday Weekday => (Weekday)(DayIndex % 7);
            public bool IsMarketDay => false;
            public float HourOfDay => DayFraction * 24;
            public float DayFraction => (float)(TotalSeconds / 1800 - DayIndex);
            public bool IsPaused { get; set; }
            public float TimeScale { get; set; }
            public void SeekTo(double t) => TotalSeconds = FlowSeconds = t;
        }

        sealed class Calm : IEnvironmentService
        {
            public int WorldSeed { get; set; } = 12345;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => default;
            public float TideHeightAt(double t) => 1;
        }

        sealed class Flags : ISaveService
        {
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => key == "st_peters.first_week";
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        sealed class MovingHull : IHullPresence
        {
            public Vector2 Centre;
            public HullFootprint Footprint => HullFootprint.FromBowDirection(Centre, Vector2.right, 4.5f, .8f);
        }

        Clock _clock;
        Camera _camera;
        SeaMammalHost _host;
        GameConfig _config;
        const string Region = "region.st_peters";
        readonly WildlifeSighting[] _rows = new WildlifeSighting[6];

        [SetUp]
        public void Start()
        {
            GameServices.Reset();
            var hosts = Resources.FindObjectsOfTypeAll<SeaMammalHost>();
            Assert.AreEqual(1, hosts.Length);
            _host = hosts[0];
            Assert.IsNotNull(_host);
            _camera = new GameObject("Swimmer test view").AddComponent<Camera>();
            _camera.orthographic = true;
            _camera.orthographicSize = 150;
            _camera.transform.position = new Vector3(245, -66, -10);
            _clock = new Clock();
            _clock.SeekTo(750);
            GameServices.Clock = _clock;
            GameServices.Environment = new Calm();
            GameServices.Config = _config = ScriptableObject.CreateInstance<GameConfig>();
            WildlifePresences.OpenRegion(_camera, Region);
        }

        [TearDown]
        public void Stop()
        {
            GameServices.Reset();
            if (_host != null) _host.Refresh(null);
            if (_camera != null) Object.DestroyImmediate(_camera.gameObject);
            Object.DestroyImmediate(_config);
        }

        int Read()
        {
            _host.Refresh(_camera);
            return _host.CopySightings(_rows);
        }

        [Test]
        public void RegionSleepAndRestoreRebuildTheSameGroupWithoutSavingIt()
        {
            Assert.AreEqual(6, _host.Capacity);
            int n = Read();
            Assert.Positive(n);
            var snapshot = (WildlifeSighting[])_rows.Clone();
            WildlifePresences.CloseRegion(_camera);
            WildlifePresences.OpenRegion(_camera, "region.nine_mile_creek");
            Assert.Zero(Read());
            WildlifePresences.OpenRegion(_camera, Region);
            Assert.AreEqual(n, Read());
            CollectionAssert.AreEqual(snapshot, _rows);
            string path = Path.Combine("Temp", "PorpoiseHost-" + System.Guid.NewGuid() + ".json");
            try
            {
                var save = new SaveData { WorldSeed = 12345, GameTimeSeconds = _clock.TotalSeconds,
                    SchemaVersion = SaveMigration.CurrentVersion };
                SaveStore.Write(save, path);
                _clock.SeekTo(_clock.TotalSeconds + 1800);
                Assert.Positive(Read());
                var loaded = SaveStore.Read(path);
                Assert.AreEqual(33, loaded.SchemaVersion);
                GameServices.Environment = new Calm { WorldSeed = loaded.WorldSeed };
                _clock.SeekTo(loaded.GameTimeSeconds);
                Assert.AreEqual(n, Read());
                for (int i = 0; i < n; i++) Assert.AreEqual(snapshot[i], _rows[i]);
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [Test]
        public void ASubmergedAnimalInTheFrameDoesNotSpendFilm()
        {
            var camera = new PhotoCameraModel(PhotoCameraDef.Load());
            var save = SaveMigration.NewGame();
            camera.Raise();
            int n = Read();
            for (int i = 0; i < n; i++)
            {
                if (_rows[i].Visible) continue;
                var submerged = new[] { _rows[i] };
                Assert.AreEqual(PhotoShotOutcome.NothingInFrame, camera.Shoot(save, SavePlayerKeys.Local,
                    submerged[0].WorldPosition - camera.Aim, _clock.TotalSeconds, Region, 1, submerged, 1));
                Assert.IsNull(camera.LastKept);
                return;
            }
            Assert.Fail("Expected a submerged porpoise");
        }

        [Test]
        public void FlowMovesDuringHoldAndOffscreenAnimalsReadNoWaves()
        {
            Assert.Positive(Read());
            Vector2 old = _rows[0].WorldPosition;
            _clock.FlowSeconds += 1;
            Assert.Positive(Read());
            Assert.AreNotEqual(old, _rows[0].WorldPosition);
            _camera.transform.position = new Vector3(-500, 0, -10);
            Assert.Zero(Read());
            Assert.Zero(_host.WaveReads);
            _camera.transform.position = new Vector3(245, -66, -10);
            _clock.Season = Season.HardWinter;
            Assert.Zero(Read());
            _clock.Season = Season.HighSummer;
            GameServices.Environment = null;
            Assert.Zero(Read());
            GameServices.Environment = new Calm();
            GameServices.Clock = null;
            Assert.Zero(Read());
        }

        [TestCase(.7)]
        [TestCase(3)]
        public void ASlowFrameDoesNotPutAFrightenedAnimalBackOnItsWay(double stall)
        {
            var hull = new MovingHull();
            Vector2 Watch(bool rowing, double skip)
            {
                HullPresences.Unregister(hull);
                _clock.SeekTo(700);
                Read();
                _clock.SeekTo(750);
                Assert.Positive(Read());
                int animal = _rows[0].Key;
                Vector2 from = _rows[0].WorldPosition - new Vector2(14, 0);
                if (rowing) HullPresences.Register(hull);
                for (double t = 750; t < 757; t += 1d / 60)
                {
                    if (skip > 0 && t > 753) { t += skip; skip = 0; }
                    hull.Centre = from + Vector2.right * (float)(2 * (t - 750));
                    _clock.SeekTo(t);
                    Read();
                }
                hull.Centre = from + Vector2.right * 14;
                _clock.SeekTo(757);
                int n = Read();
                for (int i = 0; i < n; i++) if (_rows[i].Key == animal) return _rows[i].WorldPosition;
                Assert.Fail("The animal is out of sight");
                return default;
            }
            try
            {
                Vector2 undisturbed = Watch(false, 0), fled = Watch(true, 0);
                Assert.Greater(Vector2.Distance(undisturbed, fled), 2, "the dory must frighten it first");
                Assert.Less(Vector2.Distance(fled, Watch(true, stall)), .1f);
            }
            finally { HullPresences.Unregister(hull); }
        }

        [Test]
        public void OnlyExposedBackFramesCountAndWallHidesEasternMarks()
        {
            var species = Resources.Load<SeaMammalDef>("SeaMammals/HarbourPorpoise");
            for (int f = 0; f < 8; f++)
            {
                var pose = new SwimPose { Stroke = SwimStroke.Roll, Frame = f, Moment = f >= 2 && f <= 5 };
                var sight = SeaMammalHost.Sighting(species, 0, pose, Vector2.zero);
                Assert.AreEqual(pose.Moment, sight.Visible);
                if (pose.Moment)
                    Assert.AreEqual(species.Roll.Ahead[f] + TidalRide.ScreenRise((float)species.Roll.Up[f], 0),
                        sight.WorldPosition.y, .0001);
            }
            GameServices.Save = new Flags();
            int moments = 0;
            for (double t = 750; t < 900; t += .15)
            {
                _clock.SeekTo(t);
                int n = Read();
                for (int i = 0; i < n; i++)
                    if (_rows[i].Visible)
                    {
                        moments++;
                        Assert.Less(_rows[i].WorldPosition.x, 262);
                    }
            }
            Assert.Positive(moments);
        }
    }
}
