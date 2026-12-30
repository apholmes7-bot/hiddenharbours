using System.IO;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using HiddenHarbours.Player;
using HiddenHarbours.Tests.Support;
using HiddenHarbours.Vehicles;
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
            public float Level = 1;
            public float TideHeightAt(double t) => Level;
        }

        sealed class FlatBed : ITidalTerrain
        {
            public float Bed = -6;
            public float ElevationAt(Vector2 at) => Bed;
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
            public Vector2 Centre, Bow = Vector2.right;
            public HullFootprint Footprint => HullFootprint.FromBowDirection(Centre, Bow, 4.5f, .8f);
        }

        Clock _clock;
        Camera _camera;
        SeaMammalHost _host, _live;
        GameConfig _config;
        const string Region = "region.st_peters";
        readonly WildlifeSighting[] _rows = new WildlifeSighting[6];

        [SetUp]
        public void Start()
        {
            GameServices.Reset();
            var hosts = Resources.FindObjectsOfTypeAll<SeaMammalHost>();
            Assert.AreEqual(1, hosts.Length);
            _live = hosts[0];
            Assert.IsNotNull(_live);
            Assert.AreEqual(3, _live.Capacity, "the game brings one group");
            // These tests need animals in view at set times, so two groups come on every lap.
            _live.enabled = false;
            _host = CrowdedSwim.Host(CrowdedSwim.Place);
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
            SharedWaveField.Clear(this);
            DisplacedSea.Clear(this);
            if (_host != null)
            {
                _host.Refresh(null);
                Object.DestroyImmediate(_host.gameObject);
            }
            if (_live != null) _live.enabled = true;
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
                Assert.AreEqual(SaveMigration.CurrentVersion, loaded.SchemaVersion);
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
            Publish(.5f, 1);
            Assert.Positive(Read());
            Assert.Positive(_host.WaveReads, "in view they ride the drawn swell");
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

        // She lies seven metres off a rise, then rows at it, up to 1.5 m/s. Nobody in view loses its
        // picture, and nobody shows a back beside her.
        [Test]
        public void ADorySettingOffAtARollLosesNobodyFromView()
        {
            const float reach = 3 + 1.6f / 2;
            const double frame = 1d / 60;
            var place = CrowdedSwim.Place;
            var route = new SwimRoute(place, _config);
            var poses = new SwimPose[place.Species.Slots.Length];
            GameServices.TidalTerrain = new FlatBed();
            SpriteRenderer[] under = Pictures("under"), back = Pictures("back");
            var drawn = new bool[under.Length];
            var hull = new MovingHull();
            int tries = 0, beside = 0;
            HullPresences.Register(hull);
            try
            {
                foreach (var group in place.Groups)
                {
                    int last = -1;
                    for (double at = 510; at < 1500; at += frame)
                    {
                        route.Sample(12345, group, at, at, 1, _ => 0, _ => 1, poses);
                        int mark = poses[0].Surface ? poses[0].Mark : -1;
                        bool rises = mark >= 0 && mark != last;
                        last = mark;
                        if (!rises) continue;
                        for (int wait = 0; wait < 4; wait++)
                        {
                            float turn = 2.4f * tries++, speed = 0;
                            hull.Bow = new Vector2(Mathf.Sin(turn), Mathf.Cos(turn));
                            hull.Centre = poses[0].Position.World - hull.Bow * 9.25f;
                            _clock.SeekTo(at - 100);
                            Read();
                            System.Array.Clear(drawn, 0, drawn.Length);
                            for (double t = at - 1; t < at + 5; t += frame)
                            {
                                if (t > at + .3 * wait) speed = Mathf.Min(1.5f, speed + .8f * (float)frame);
                                hull.Centre += hull.Bow * (speed * (float)frame);
                                _clock.SeekTo(t);
                                int n = Read();
                                for (int key = 0; key < under.Length; key++)
                                {
                                    Assert.IsTrue(under[key].enabled || !drawn[key], $"animal {key} gone from view at {t:F2}, dory at {speed:F1} m/s");
                                    drawn[key] = under[key].enabled;
                                }
                                for (int i = 0; i < n; i++)
                                {
                                    // Below water it is reported where it swims.
                                    Vector2 plan = _rows[i].WorldPosition - Vector2.up * TidalRide.ScreenRise(1, 0);
                                    if (_rows[i].Visible || HullPresences.DistanceToNearestOutlineNow(plan) >= reach) continue;
                                    Assert.IsFalse(back[_rows[i].Key].enabled, $"animal {_rows[i].Key} shows a back beside her at {t:F2}");
                                    beside++;
                                }
                            }
                        }
                    }
                }
            }
            finally { HullPresences.Unregister(hull); }
            Assert.Greater(tries, 100);
            Assert.Greater(beside, 500, "she must come close to some");
        }

        static readonly string[] Parts = { "0", "1", "2", "3", "4", "5" };
        SpriteRenderer[] Pictures(string part) => System.Array.ConvertAll(Parts,
            key => _host.transform.Find($"Swimmer {part} {key}").GetComponent<SpriteRenderer>());

        void Publish(float amplitude, float phase)
        {
            var train = new WaveTrain(new Vector2(.6f, .8f), 22, amplitude, phase, 9.81f);
            SharedWaveField.Publish(this, WaveTrains.From(new[] { train }, 1, 1, 0));
            DisplacedSea.Publish(this, new DisplacedSeaState(Exaggeration, Band, 2.8f));
        }

        const float Exaggeration = 1.6f, Band = .6f;

        // From the published sea to the drawn sprite. The tide lifts a picture by the camera's 0.766 for
        // each metre. The swell lifts it by exactly what a floating vehicle on the same water gets.
        [TestCase(-2f, 6f)]
        [TestCase(0f, 6f)]
        [TestCase(2f, 6f)]
        [TestCase(0f, .3f)]
        public void TheDrawnAnimalRidesTheTideAndTheDrawnSwell(float tide, float depth)
        {
            var sea = new Calm { Level = tide };
            var bed = new FlatBed { Bed = tide - depth };
            GameServices.Environment = sea;
            GameServices.TidalTerrain = bed;
            var place = CrowdedSwim.Place;
            // The same animals, worked out beside the host. Only where they are drawn is under test.
            var track = new SwimTracker(place, _config, _ => tide, _ => 0, _ => bed.Bed, _ => false);
            SpriteRenderer[] under = Pictures("under"), back = Pictures("back");
            int backs = 0;
            foreach (float amplitude in new[] { 0, .24f, .5f })
            {
                float high = 0, low = 0;
                for (double t = 750; t < 750 + place.Seconds; t += 3.1)
                {
                    _clock.SeekTo(t);
                    Publish(amplitude, (float)t);
                    if (!track.Continues(t, t)) track.Reset();
                    track.Advance(12345, t, t, null, 0);
                    int n = Read(), drawn = 0;
                    for (int key = 0; key < track.Count; key++)
                    {
                        if (!track.TryGet(key, out SwimPose p)) continue;
                        string who = $"animal {key} at {t:F1}, swell {amplitude}";
                        Vector2 plan = p.Position.World;
                        float swell = VehicleGrounding.SharedSeaRideMeters(bed, sea, t, plan);
                        Vector2 pivot = plan + Vector2.up * (tide * IsoGround.HeightScale + swell);
                        float y = pivot.y + SwimmerPicture.Shift((float)p.Depth,
                            place.Species.Clip(p.Stroke).Picture(p.Heading, p.Frame).AxisDepth);
                        Assert.IsTrue(under[key].enabled, who);
                        Assert.AreEqual(plan.x, under[key].transform.position.x, .002f, who);
                        Assert.AreEqual(y, under[key].transform.position.y, .002f, who);
                        if (back[key].enabled)
                        {
                            backs++;
                            Assert.AreEqual(y, back[key].transform.position.y, .002f, who);
                            Assert.AreEqual(SwimmerPicture.Order(plan.y), back[key].sortingOrder, who);
                        }
                        var expected = SeaMammalHost.Sighting(place.Species, key, p, pivot);
                        Assert.AreEqual(key, _rows[drawn].Key, who);
                        Assert.AreEqual(expected.WorldPosition.y, _rows[drawn].WorldPosition.y, .002f, who);
                        Assert.AreEqual(expected.Visible, _rows[drawn].Visible, who);
                        drawn++;
                        high = Mathf.Max(high, swell);
                        low = Mathf.Min(low, swell);
                    }
                    Assert.AreEqual(n, drawn);
                }
                float full = amplitude * Exaggeration * ShoreFadeMath.Fade01(depth, Band);
                Assert.GreaterOrEqual(high, .9f * full, "crests met");
                Assert.LessOrEqual(low, -.9f * full, "troughs met");
            }
            Assert.Greater(backs, 5, "some of them rolling");
        }

        [Test]
        public void TheRingLeftBehindRidesTheSwellWhereItLies()
        {
            var sea = new Calm { Level = 0 };
            var bed = new FlatBed();
            GameServices.Environment = sea;
            GameServices.TidalTerrain = bed;
            var ring = Pictures("ring");
            int rings = 0;
            float most = 0;
            for (double t = 750; t < 900; t += .15)
            {
                _clock.SeekTo(t);
                Publish(0, 0);
                Read();
                var flat = System.Array.ConvertAll(ring, r => (Vector2)r.transform.position);
                Publish(.5f, (float)t);
                Read();
                for (int key = 0; key < ring.Length; key++)
                {
                    if (!ring[key].enabled) continue;
                    float swell = VehicleGrounding.SharedSeaRideMeters(bed, sea, t, flat[key]);
                    Assert.AreEqual(flat[key].y + swell, ring[key].transform.position.y, .002f, $"ring {key} at {t:F2}");
                    most = Mathf.Max(most, Mathf.Abs(swell));
                    rings++;
                }
            }
            Assert.Greater(rings, 20);
            Assert.Greater(most, .7f);
        }

        [Test]
        public void AFlatSeaLiftsNobody()
        {
            GameServices.Environment = new Calm { Level = 0 };
            Publish(.5f, 1);
            DisplacedSea.Clear(this);
            Assert.IsFalse(DisplacedSea.IsActive, "no sea is drawn in this fixture");
            var place = CrowdedSwim.Place;
            var poses = new SwimPose[3];
            new SwimRoute(place, _config).Sample(12345, place.Groups[0], 750, 750, 0, _ => 0, _ => 0, poses);
            Assert.Positive(Read());
            Assert.AreEqual(0, _rows[0].Key);
            Assert.IsFalse(_rows[0].Visible);
            Assert.AreEqual(poses[0].Position.Y, _rows[0].WorldPosition.y, .001);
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
