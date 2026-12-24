#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>A motor boat with a dry tank crawls home.</b> The shipped hulls, driven through their real
    /// <see cref="BoatController"/> force pass by hand-stepped physics: how fast each goes dry, that the
    /// change is smooth both ways, that she beats the strongest tide in the game with a fresh wind against
    /// her, that she still steers, and that sails, oars and hulls with no tank are untouched. The last two
    /// tests run the live tick and count what the player is told.
    ///
    /// <para>No pixel is read and no renderer is needed, so this runs without a graphics device. The
    /// numbers are logged under <c>[dry-tank]</c>.</para>
    /// </summary>
    public class DryTankCrawlPlayTests
    {
        const string BoatsFolder = "Assets/_Project/Data/Boats";
        const string ConfigPath = "Assets/_Project/Data/Config/GameConfig.asset";
        // The crawl the design asks for, 1.5 knots, and how near she must come to it.
        const float CrawlMps = 1.5f * 0.5144444f, Near = 0.04f;
        const float FreshWind = 8f, Gale = 15.5f;
        // The scenes' own current factor (EnvironmentService._currentFactor, 25 in all five) and the
        // drawn sea's exaggeration (DisplacedWaterSurface._exaggeration, 1.5 in all four that have it).
        const float SceneCurrentFactor = 25f, SceneSeaExaggeration = 1.5f;

        sealed class Clock : IGameClock
        {
            public double TotalSeconds { get; set; } = 900;
            public GameTime Now => new GameTime(TotalSeconds);
            public Season Season => Season.EarlySpring;
            public int Year => 1;
            public int DayIndex => 0;
            public int DayOfSeason => 1;
            public Weekday Weekday => Weekday.Monday;
            public bool IsMarketDay => false;
            public float HourOfDay => 12;
            public float DayFraction => .5f;
            public bool IsPaused { get; set; }
            public float TimeScale { get; set; } = 1;
        }

        sealed class Weather : IEnvironmentService, IWaveWindSource
        {
            public Vector2 Wind, Current;
            public int WorldSeed => 4242;
            public TideProfile ActiveTideProfile { get; set; }
            public float TideHeightAt(double t) => 0f;
            public float WaterLevelAt(double t) => 0f;
            public WaveWindSample WaveWindAt(double t) =>
                new WaveWindSample(Wind, WeatherModel.SeaState01(Wind.magnitude));
            public EnvironmentSample Sample() => new EnvironmentSample(Wind, Current, 0f,
                WeatherModel.SeaFromWind(Wind.magnitude), 1, WeatherModel.SeaState01(Wind.magnitude));
        }

        readonly List<Object> _made = new List<Object>();
        readonly List<string> _notices = new List<string>();
        SimulationMode2D _mode;
        Clock _clock;
        Weather _weather;
        GameConfig _config;

        T Keep<T>(T item) where T : Object { _made.Add(item); return item; }
        void OnNotice(DevNotice n) => _notices.Add(n.Text);

        [SetUp]
        public void SetUp()
        {
            _mode = Physics2D.simulationMode;
            GameServices.Reset();
            _config = Keep(Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath)));
            GameServices.Config = _config;
            GameServices.Clock = _clock = new Clock();
            GameServices.Environment = _weather = new Weather();
            _notices.Clear();
            EventBus.Subscribe<DevNotice>(OnNotice);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<DevNotice>(OnNotice);
            DisplacedSea.Clear(this);
            Physics2D.simulationMode = _mode;
            for (int i = _made.Count - 1; i >= 0; i--)
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            _made.Clear();
            GameServices.Reset();
        }

        // ---- how fast she goes ---------------------------------------------------------------------

        [Test]
        public void TheOutboardDory_EasesDownToTheCrawl_AndBackUpWhenFuelGoesIn()
        {
            Boat b = Build("boat.dory_outboard");
            b.Control.SetControl(1f, 0f);
            Run(b, 30f);
            float full = b.Speed;
            Assert.Greater(full, 2f, "the outboard dory with fuel");

            b.Tank.SetLitres(0f);
            float dt = Time.fixedDeltaTime, before = b.Speed, lastStep = 0f, worstJerk = 0f, atOneSecond = 0f;
            for (float t = 0f; t < 20f; t += dt)
            {
                Step(b);
                float change = b.Speed - before;
                worstJerk = Mathf.Max(worstJerk, Mathf.Abs(change - lastStep));
                lastStep = change;
                before = b.Speed;
                if (t < 1f) atOneSecond = b.Speed;
            }
            Log($"dory: {full:0.000} m/s full, {atOneSecond:0.000} after 1 s dry, {b.Speed:0.000} settled, " +
                $"largest step-to-step change of deceleration {worstJerk / dt / dt:0.00} m/s3");
            Assert.AreEqual(CrawlMps, b.Speed, Near, "dry, at full throttle in still water");
            Assert.Greater(atOneSecond, full * 0.75f, "she eases off, she does not stop short");
            // The engine cut dead would step the deceleration by (thrust lost / mass) in one tick.
            float cut = (1f - CrawlMps / full) * b.Hull.EnginePower * BoatController.ForceFeelScale / b.Body.mass;
            Assert.Less(worstJerk, cut * dt * 0.1f, "no jerk: the push fades over many steps");

            b.Tank.Deliver(5f);
            Run(b, 30f);
            Assert.AreEqual(full, b.Speed, 0.01f, "fuel in, and she runs as before");
        }

        [Test]
        public void Astern_FallsOffInTheSameShare_AndHalfThrottleIsHalf()
        {
            Boat b = Build("boat.dory_outboard");
            b.Control.SetControl(-1f, 0f);
            Run(b, 30f);
            float full = b.Speed;
            Assert.Less(full, 0f);
            b.Tank.SetLitres(0f);
            Run(b, 30f);
            float top = FuelSpeedMeter.StillWaterTopSpeedMps(b.Hull.EnginePower, b.Hull.ForwardDrag, b.Hull.MassKg);
            Assert.AreEqual(full * CrawlMps / top, b.Speed, Near, "astern");
            b.Control.SetControl(0.5f, 0f);
            Run(b, 30f);
            Assert.AreEqual(CrawlMps * 0.5f, b.Speed, Near, "half throttle");
        }

        [Test]
        public void EveryMotorHull_CrawlsWithADryTank_LightOrLaden()
        {
            var bad = new List<string>();
            foreach (BoatHullDef hull in MotorHulls())
            {
                Boat b = Build(hull);
                b.Control.SetControl(1f, 0f);
                Run(b, 90f);
                float full = b.Speed;
                b.Tank.SetLitres(0f);
                Run(b, 90f);
                float dry = b.Speed;
                // Her own weight again on deck: past anything she should carry.
                b.Go.AddComponent<DeckLoadWeight>().Set(1, hull.MassKg);
                Run(b, 90f);
                Log($"| {hull.Id} | {full:0.00} | {full * 1.943844f:0.0} | {dry:0.00} | {dry * 1.943844f:0.0} | {b.Speed:0.00} |");
                if (Mathf.Abs(dry - CrawlMps) > Near || Mathf.Abs(b.Speed - CrawlMps) > Near)
                    bad.Add($"{hull.Id}: dry {dry:0.00}, laden {b.Speed:0.00} m/s");
                b.Go.SetActive(false);
            }
            Assert.IsEmpty(bad, "not at the crawl:\n" + string.Join("\n", bad));
        }

        // ---- always home ---------------------------------------------------------------------------

        [Test]
        public void ADryBoat_MakesWayAgainstTheStrongestTideAndAFreshWind_InEveryRegion()
        {
            DisplacedSea.Publish(this, new DisplacedSeaState(SceneSeaExaggeration, 1f));
            float strongest = 0f;
            foreach (RegionDef region in Load<RegionDef>("Assets/_Project/Data/Regions"))
            {
                float current = StrongestCurrent(region);
                Log($"region {region.Id}: strongest tidal current {current:0.000} m/s ({current * 1.943844f:0.00} kn)");
                strongest = Mathf.Max(strongest, current);
            }
            Assert.Greater(strongest, 0.1f, "the tides are being read");

            var stuck = new List<string>();
            foreach (BoatHullDef hull in MotorHulls())
            {
                float still = MadeGood(hull, 0f, strongest, false), fresh = MadeGood(hull, FreshWind, strongest, false);
                float gale = MadeGood(hull, Gale, strongest, false), laden = MadeGood(hull, FreshWind, strongest, true);
                float ladenGale = MadeGood(hull, Gale, strongest, true);
                Log($"home {hull.Id}: made good against {strongest:0.00} m/s of tide: calm {still:0.00}, wind 8 {fresh:0.00} " +
                    $"(laden {laden:0.00}), gale 15.5 {gale:0.00} (laden {ladenGale:0.00}) m/s");
                if (Mathf.Min(still, Mathf.Min(fresh, laden)) < 0.1f) stuck.Add($"{hull.Id}: {fresh:0.00} / laden {laden:0.00}");
            }
            Assert.IsEmpty(stuck, "cannot get home against a spring tide and 8 m/s of wind:\n" + string.Join("\n", stuck));
        }

        [Test]
        public void ADryBoat_StillComesAbout()
        {
            DisplacedSea.Publish(this, new DisplacedSeaState(SceneSeaExaggeration, 1f));
            var stuck = new List<string>();
            foreach (BoatHullDef hull in MotorHulls())
            {
                float calm = SecondsToComeAbout(hull, 0f), fresh = SecondsToComeAbout(hull, FreshWind),
                      gale = SecondsToComeAbout(hull, Gale);
                Log($"turn {hull.Id}: half circle up into the wind, calm {calm:0} s, wind 8 {fresh:0} s, gale {gale:0} s");
                if (float.IsInfinity(calm) || float.IsInfinity(fresh)) stuck.Add(hull.Id);
            }
            Assert.IsEmpty(stuck, "will not come up into 8 m/s of wind dry: " + string.Join(", ", stuck));
        }

        // ---- what must not change ------------------------------------------------------------------

        [Test]
        public void Sails_AndHullsWithNoTank_TakeNoNoticeOfADryOne()
        {
            _weather.Wind = new Vector2(0f, 4f);          // on her beam, heading east
            Boat sloop = Build("boat.sloop_30");
            sloop.Manned = true;                           // left alone she rounds up and stops
            Assert.IsTrue(sloop.Tank.HasTank, "a sloop carries a tank for her auxiliary");
            HoldEast(sloop, 60f);
            float before = sloop.Speed;
            Assert.Greater(before, 0.5f, "she is sailing");
            sloop.Tank.SetLitres(0f);
            HoldEast(sloop, 60f);
            Assert.AreEqual(before, sloop.Speed, 0.05f, "her sails do not burn gas");

            _weather.Wind = Vector2.zero;
            var bare = Keep(Object.Instantiate(Hull("boat.dory_outboard")));
            bare.FuelCapacityLitres = 0f;
            Boat b = Build(bare);
            b.Control.SetControl(1f, 0f);
            Run(b, 30f);
            Assert.Greater(b.Speed, 2f, "no tank means nothing to run dry");

            Boat rowed = Build("boat.dory");
            rowed.Control.SetOarInput(1f, 1f, false);
            Run(rowed, 30f);
            Assert.Greater(rowed.Speed, 1.2f, "the oars");
        }

        // ---- what the player is told ---------------------------------------------------------------

        [UnityTest]
        public IEnumerator RunningLowThenDry_IsSaidOnceEach()
        {
            BoatFuelTank tank = Live(out BoatController boat);
            yield return null;
            tank.SetLitres(1.6f);            // just above the 15 % mark of her 10 litres
            _notices.Clear();
            yield return Fixed(4f);          // a litre a second: through low, through dry, and on

            Assert.AreEqual(BoatFuelState.Dry, tank.State);
            Assert.AreEqual(2, Fuel().Count, "one word when low, one when dry, no more: " + string.Join(" / ", _notices));
            StringAssert.Contains("low", Fuel()[0]);
            StringAssert.Contains("crawl", Fuel()[1]);
            Log("told: " + string.Join(" / ", Fuel()));

            tank.Deliver(0.5f);
            boat.SetControl(0f, 0f);
            yield return Fixed(0.3f);
            Assert.AreEqual(2, Fuel().Count, "a splash in a dry tank is no moment for a low warning");
            boat.SetControl(1f, 0f);
            yield return Fixed(2f);
            Assert.AreEqual(3, Fuel().Count, "dry a second time is said a second time");
        }

        [UnityTest]
        public IEnumerator ABoatFoundDry_SaysSoAtTheHelm_NotWhileNobodyDrivesHer()
        {
            BoatFuelTank tank = Live(out BoatController boat);
            boat.enabled = false;
            yield return null;
            tank.SetLitres(0f);              // the state a save made dry loads in: no transition
            _notices.Clear();
            yield return Fixed(1f);
            Assert.IsEmpty(Fuel(), "nobody is at her helm");
            boat.enabled = true;
            yield return Fixed(1f);
            boat.enabled = false;
            yield return Fixed(0.2f);
            boat.enabled = true;
            yield return Fixed(1f);
            Assert.AreEqual(1, Fuel().Count, "once, however often the helm is taken: " + string.Join(" / ", _notices));
        }

        // ---- the rig -------------------------------------------------------------------------------

        sealed class Boat
        {
            public GameObject Go;
            public BoatController Control;
            public BoatFuelTank Tank;
            public BoatHullDef Hull;
            public Rigidbody2D Body;
            public bool Manned;
            public float Speed => Vector2.Dot(Body.linearVelocity, Go.transform.up);
        }

        static List<T> Load<T>(string folder) where T : Object => AssetDatabase.FindAssets("t:" + typeof(T).Name,
                new[] { folder }).Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(d => d != null).OrderBy(d => AssetDatabase.GetAssetPath(d), System.StringComparer.Ordinal).ToList();

        static BoatHullDef Hull(string id) => Load<BoatHullDef>(BoatsFolder).Single(h => h.Id == id);

        static List<BoatHullDef> MotorHulls()
        {
            var hulls = Load<BoatHullDef>(BoatsFolder)
                .Where(h => h.Propulsion == PropulsionType.Engine && h.FuelCapacityLitres > 0f).ToList();
            Assert.Greater(hulls.Count, 40, "the fleet is being read");
            return hulls;
        }

        Boat Build(string id) => Build(Hull(id));

        /// <summary>One hull heading east, stepped by hand (<see cref="Step"/>), brim-full.</summary>
        Boat Build(BoatHullDef hull)
        {
            Physics2D.simulationMode = SimulationMode2D.Script;
            var go = Keep(new GameObject("Dry_" + hull.Id));
            go.transform.position = new Vector3(-5000f - _made.Count * 300f, -5000f, 0f);
            var control = go.AddComponent<BoatController>();
            control.enabled = false;
            var capsule = go.GetComponent<CapsuleCollider2D>();
            capsule.direction = CapsuleDirection2D.Vertical;
            capsule.size = new Vector2(1.7f, 4f);        // the player's hull collider, whatever she drives
            capsule.offset = Vector2.zero;
            control.SetLocalSeabedDepth(50f);
            control.SetHull(hull);
            var body = go.GetComponent<Rigidbody2D>();
            body.rotation = -90f;
            go.transform.rotation = Quaternion.Euler(0f, 0f, -90f);
            var tank = go.GetComponent<BoatFuelTank>();
            tank.SetLitres(hull.FuelCapacityLitres);
            return new Boat { Go = go, Control = control, Tank = tank, Hull = hull, Body = body };
        }

        static readonly MethodInfo MannedStep = typeof(BoatController).GetMethod("StepPhysicsForHelm",
            BindingFlags.Instance | BindingFlags.NonPublic);

        void Step(Boat b)
        {
            if (b.Manned) MannedStep.Invoke(b.Control, new object[] { false });
            else b.Control.TickUnmannedDrift();
            Physics2D.Simulate(Time.fixedDeltaTime);
            _clock.TotalSeconds += Time.fixedDeltaTime;
        }

        void Run(Boat b, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.fixedDeltaTime) Step(b);
        }

        /// <summary>Metres a second over the ground, east, straight into the tide and the wind.</summary>
        float MadeGood(BoatHullDef hull, float wind, float current, bool laden)
        {
            _weather.Wind = Vector2.left * wind;
            _weather.Current = Vector2.left * current;
            Boat b = Build(hull);
            if (laden) b.Go.AddComponent<DeckLoadWeight>().Set(1, hull.MassKg);
            b.Tank.SetLitres(0f);
            HoldEast(b, 60f);
            float from = b.Body.position.x;
            const float Watch = 120f;
            HoldEast(b, Watch);
            b.Go.SetActive(false);
            return (b.Body.position.x - from) / Watch;
        }

        void HoldEast(Boat b, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.fixedDeltaTime)
            {
                // Bow east is -90 degrees; positive helm swings her clockwise.
                float off = Mathf.DeltaAngle(-90f, b.Body.rotation);
                b.Control.SetControl(1f, Mathf.Clamp(off / 10f, -1f, 1f));
                Step(b);
            }
        }

        /// <summary>Seconds of full helm from running off before the wind to within 20 degrees of
        /// facing it, or infinity if five minutes will not do it.</summary>
        float SecondsToComeAbout(BoatHullDef hull, float wind)
        {
            _weather.Wind = Vector2.right * wind;
            _weather.Current = Vector2.zero;
            Boat b = Build(hull);
            b.Tank.SetLitres(0f);
            HoldEast(b, 60f);
            float t = 0f;
            for (; t < 300f && Mathf.Abs(Mathf.DeltaAngle(90f, b.Body.rotation)) > 20f; t += Time.fixedDeltaTime)
            {
                b.Control.SetControl(1f, 1f);
                Step(b);
            }
            b.Go.SetActive(false);
            return t < 300f ? t : float.PositiveInfinity;
        }

        /// <summary>The fastest the tide runs in a region over a lunar month, off the shipped models.</summary>
        float StrongestCurrent(RegionDef region)
        {
            var tide = new TideProfile { MeanLevel = region.TideMeanLevel, Amplitude = region.TideAmplitude,
                                         PhaseHours = region.TidePhaseHours };
            float most = 0f;
            double hour = _config.SecondsPerDay / 24.0;
            for (double h = 0; h < _config.LunarMonthDays * 24.0; h += 0.1)
                most = Mathf.Max(most, Mathf.Abs(TideModel.Rate(h * hour, tide, _config)) * SceneCurrentFactor);
            return most;
        }

        List<string> Fuel() => _notices.Where(n => n.Contains("gas")).ToList();

        /// <summary>A live boat under full throttle, burning a litre a second out of ten.</summary>
        BoatFuelTank Live(out BoatController boat)
        {
            var hull = Keep(ScriptableObject.CreateInstance<BoatHullDef>());
            hull.Id = "boat.test_dry_notice";
            hull.Propulsion = PropulsionType.Engine;
            hull.FuelCapacityLitres = 10f;
            hull.FuelGrade = FuelGrades.Gas;
            hull.FullThrottleLitresPerHour = 3600f;
            hull.WindExposure = 0f;
            var go = Keep(new GameObject("LiveDry"));
            boat = go.AddComponent<BoatController>();
            boat.SetHull(hull);
            boat.SetControl(1f, 0f);
            return go.GetComponent<BoatFuelTank>();
        }

        static IEnumerator Fixed(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until) yield return new WaitForFixedUpdate();
        }

        static void Log(string line) => Debug.Log("[dry-tank] " + line);
    }
}
#endif