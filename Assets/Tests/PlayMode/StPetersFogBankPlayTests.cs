#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// The fog bank round St Peters in place of the storms (the switch on, as it is committed): real hulls driven into it, and
    /// each brought about and given back heading for land, with no jump, no trap and nothing hurt. Real time, open
    /// water, the committed numbers.
    /// </summary>
    public class StPetersFogBankPlayTests
    {
        const string GateFlag = "st_peters.weather_turned";
        const string FirstWeekFlag = "st_peters.first_week";
        const string Region = StPetersLayerRefresh.StPetersRegionId;
        const float MostSecondsWithoutHerHelm = 8f;

        sealed class FlagSave : ISaveService
        {
            readonly HashSet<string> _flags = new HashSet<string> { FirstWeekFlag };
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => _flags.Contains(key);
            public void SetFlag(string key, bool value) { if (value) _flags.Add(key); else _flags.Remove(key); }
            public void Save() { }
        }

        sealed class Weather : IEnvironmentService
        {
            public Vector2 Wind = new Vector2(1.5f, 0.5f), Current;
            public float Sea = 0.05f, Level;
            public int WorldSeed => 4242;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => new EnvironmentSample(Wind, Current, Level, SeaState.Calm, 1f, Sea);
            public float TideHeightAt(double totalSeconds) => Level;
            public float WaterLevelAt(double totalSeconds) => Level;
        }

        readonly List<Object> _made = new List<Object>();
        readonly List<string> _lines = new List<string>();
        CampaignBarrierDirector _director;
        FogBankDef _fog;
        FlagSave _save;
        Weather _weather;
        float _timeScale;

        static CampaignBarrierDef Wall(string edge) =>
            Resources.LoadAll<CampaignBarrierDef>(CampaignBarrierDirector.ResourcesFolder)
                .Single(w => w.Id == "campaign_barrier.st_peters_storm_" + edge);

        static FogBankDef Committed() => Resources.LoadAll<FogBankDef>(CampaignBarrierDirector.ResourcesFolder).Single();

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            _timeScale = Time.timeScale;
            Time.timeScale = 6f;
            _director = CampaignBarrierDirector.Instance;
            _director.LoadWalls(Resources.LoadAll<CampaignBarrierDef>(CampaignBarrierDirector.ResourcesFolder));
            _fog = Object.Instantiate(Committed());
            _fog.StandsInsteadOfStorm = true;
            _director.LoadFog(_fog);
            GameServices.Save = _save = new FlagSave();
            GameServices.Environment = _weather = new Weather();
            GameServices.CurrentRegionId = Region;
            EventBus.Subscribe<AmbientSpeechRequested>(OnSpeech);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<AmbientSpeechRequested>(OnSpeech);
            Time.timeScale = _timeScale;
            _director.LoadFog(Resources.LoadAll<FogBankDef>(CampaignBarrierDirector.ResourcesFolder));
            _director.LoadClearings(Resources.LoadAll<WeatherClearingDef>(CampaignBarrierDirector.ResourcesFolder));
            Object.Destroy(_fog);
            foreach (var o in _made) if (o != null) Object.Destroy(o);
            _made.Clear();
            _lines.Clear();
            GameServices.Reset();
            LocalWeather.Clear();
        }

        void OnSpeech(AmbientSpeechRequested e) { if (e.Kind == AmbientSpeechKind.InnerVoice) _lines.Add(e.Line); }

        BoatController Boat(string hullName, Vector2 at, Vector2 heading)
        {
            var hull = AssetDatabase.LoadAssetAtPath<BoatHullDef>($"Assets/_Project/Data/Boats/{hullName}.asset");
            Assert.IsNotNull(hull, hullName);
            var go = new GameObject("FogBoat_" + hullName);
            _made.Add(go);
            go.transform.position = at;
            go.transform.rotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.up, heading));
            var boat = go.AddComponent<BoatController>();
            boat.SetHull(hull);
            GameServices.Helm.SetPilotedHull(boat);
            GameServices.Helm.SetPlayersBoat(boat);
            return boat;
        }

        sealed class Passage
        {
            public int Turns;
            public float Blind, Without, Deepest = 999f, LongestStep, WidestTurn, BowOnReturn = 180f, OpenOnReturn = 1f,
                LeastWater = float.PositiveInfinity;
            public bool Aground;
            public override string ToString() =>
                $"turns {Turns} without helm {Without:0.0} s, blind {Blind:0.0} s, deepest {Deepest:0} m, step {LongestStep:0.000} m, " +
                $"turn {WidestTurn:0.00} deg, bow {BowOnReturn:0} deg off inshore, closed {OpenOnReturn:0.00} on return";
        }

        /// <summary>Drive her (oars, throttle) as he would, never letting go, until she has been turned once and ten
        /// more seconds have gone by with his hands off, or the time is up.</summary>
        IEnumerator Go(BoatController boat, float drive, float seconds, Passage p, bool lettingGo = false, Vector2 steering = default)
        {
            var wait = new WaitForFixedUpdate();
            Vector2 last = boat.transform.position;
            float lastAngle = boat.transform.eulerAngles.z, after = 0f, dt = Time.fixedDeltaTime;
            bool was = false;
            for (float t = 0f; t < seconds && after < 10f; t += dt)
            {
                bool hands = p.Turns == 0 && !lettingGo || _director.TurningHome;
                float d = hands ? drive : 0f;
                // Hands on a sailing boat's helm hold her where he will go; hers do nothing once he lets go.
                float helm = hands && steering != default && !_director.TurningHome
                    ? Mathf.Clamp(-Vector2.SignedAngle(boat.transform.up, steering) / 30f, -1f, 1f) : 0f;
                if (hands || drive >= 0f && p.Turns == 0) boat.SetControl(d, helm);
                boat.SetOarInput(d, d, false);
                yield return wait;
                Vector2 now = boat.transform.position;
                float angle = boat.transform.eulerAngles.z;
                p.LongestStep = Mathf.Max(p.LongestStep, Vector2.Distance(last, now));
                p.WidestTurn = Mathf.Max(p.WidestTurn, Mathf.Abs(Mathf.DeltaAngle(lastAngle, angle)));
                p.Deepest = Mathf.Min(p.Deepest, LocalWeather.Fog.Inside(now));
                p.LeastWater = Mathf.Min(p.LeastWater, BoatCrossing.DepthAt(GameServices.TidalTerrain, _weather, 0, now));
                p.Aground |= boat.IsAground;
                last = now; lastAngle = angle;
                if (LocalWeather.Fog.Blind01 >= 1f) p.Blind += dt;
                if (_director.TurningHome) { p.Without = Mathf.Max(p.Without, _director.TurningHomeSeconds); was = true; }
                else if (was)
                {
                    was = false;
                    p.Turns++;
                    p.BowOnReturn = Vector2.Angle(boat.transform.up, LocalWeather.Fog.Inshore(now));
                    p.OpenOnReturn = _director.Close01;
                }
                if (p.Turns > 0) after += dt;
            }
        }

        [Test]
        public void TheFogStandsInsteadOfTheStorm()
        {
            Assert.IsTrue(Committed().StandsInsteadOfStorm);
            Assert.AreEqual("Can't see my own bow. No sense in it. Home, if I can find it.", Committed().Line);
        }

        // ---- the island's own ground, every side, by day and by night -----------------------------------------------

        sealed class HourClock : IGameClock
        {
            public float Hour;
            public double TotalSeconds => 1000;
            public double FlowSeconds => Time.timeAsDouble;
            public GameTime Now => new GameTime(TotalSeconds);
            public bool IsPaused { get; set; }
            public bool IsHeld { get; set; }
            public float TimeScale { get; set; } = 1f;
            public int DayIndex => 0;
            public Season Season => Season.HighSummer;
            public int Year => 1;
            public int DayOfSeason => 1;
            public Weekday Weekday => Weekday.Monday;
            public bool IsMarketDay => false;
            public float DayFraction => Hour / 24f;
            public float HourOfDay => Hour;
        }

        /// <summary>The shoal place on each side (the bar, the north shoals, the point, the south shelf): met by day at
        /// high water.</summary>
        static readonly Dictionary<string, float> Shoal = new Dictionary<string, float>
            { { "west", 0f }, { "north", 132f }, { "east", 88f }, { "south", 80f } };

        /// <summary>Open water on each side: met by night at low water.</summary>
        static readonly Dictionary<string, float> Open = new Dictionary<string, float>
            { { "west", -80f }, { "north", -200f }, { "east", -60f }, { "south", -150f } };

        void TheIslandsGround()
        {
            ITidalTerrain ground = StPetersTerrainPlan.LoadSeabed();
            GameServices.TidalTerrain = ground;
            Assert.Greater(ground.ElevationAt(new Vector2(-268f, 0f)), 0f, "the bar is there");
            Assert.Less(ground.ElevationAt(new Vector2(270f, -66f)), -6f, "and the deep");
        }

        [UnityTest]
        public IEnumerator OnEverySide_ByDayAndByNight_SheComesHome_NeverAgroundAndNeverOnLand(
            [Values("west", "north", "east", "south")] string side, [Values("Dory", "SailingDinghy", "Punt")] string hull,
            [Values(true, false)] bool night)
        {
            TheIslandsGround();
            GameServices.Clock = new HourClock { Hour = night ? 23f : 12f };
            var wall = Wall(side);
            Vector2 inshore = wall.PushDirection;
            _weather.Level = night ? -2f : 2f;
            // By day across her, by night off the land: the wind she must then come home against.
            _weather.Wind = (night ? -inshore : new Vector2(-inshore.y, inshore.x)) * 4f;
            float along = (night ? Open : Shoal)[side];
            Vector2 at = wall.EdgePoint + inshore * 68f + (Mathf.Abs(inshore.x) > 0.5f ? new Vector2(0f, along) : new Vector2(along, 0f));
            var boat = Boat(hull, at, -inshore);
            bool sails = boat.Hull.HasSailPlan;
            Assert.AreEqual(hull == "SailingDinghy", sails, "oars, sail and motor");
            var p = new Passage();
            yield return Go(boat, sails ? 0f : 1f, 80f, p, steering: sails ? -inshore : default);
            Vector2 end = boat.transform.position;
            Debug.Log($"[FogBank] {hull} {side} {(night ? "night" : "day")}: {p}, now {LocalWeather.Fog.Inside(end):0} m in");
            Assert.GreaterOrEqual(p.Turns, 1, "brought about and given back");
            Assert.LessOrEqual(p.Without, MostSecondsWithoutHerHelm);
            Assert.Greater(p.Deepest, _fog.NeverPastMetres - 0.5f, "well short of the way out");
            Assert.Less(p.BowOnReturn, sails ? 65f : 15f, "heading for land, or as near it as she sails");
            Assert.IsFalse(p.Aground, "never aground, turning or after");
            Assert.Greater(p.LeastWater, boat.Hull.DraughtMeters, "never over ground that would not float her");
            Assert.GreaterOrEqual(LocalWeather.Fog.Inside(end), _fog.GivenBackMetres - 3f, "and out of it, hands off");
            Assert.IsFalse(_director.TurningHome, "never stuck");
        }

        /// <summary>However fast she is driven, at whatever slant, over a side or a corner, with wind and tide behind her,
        /// for as long as he likes: never past the bank.</summary>
        [UnityTest]
        public IEnumerator AtAnySpeed_OnAnyHeading_NobodyGetsPastTheBank(
            [Values("Dory", "SailingDinghy", "LobsterBoat")] string hull, [Values(5f, 12f, 25f)] float speed,
            [Values("west", "north", "east", "south", "corner")] string where, [Values(-50f, 0f, 50f)] float slant)
        {
            bool corner = where == "corner";
            var wall = Wall(corner ? "east" : where);
            Vector2 at = corner ? new Vector2(290f, -170f) : wall.EdgePoint + wall.PushDirection * 90f;
            Vector2 way = corner ? new Vector2(1f, -1f).normalized : -wall.PushDirection;
            way = Quaternion.Euler(0f, 0f, slant) * way;
            _weather.Wind = way * 12f;
            _weather.Current = way * 1.5f;
            var boat = Boat(hull, at, way);
            var body = boat.GetComponent<Rigidbody2D>();
            var wait = new WaitForFixedUpdate();
            yield return wait;
            float deepest = 999f, longest = 0f;
            int turns = 0;
            bool was = false;
            for (float t = 0f; t < 30f; t += Time.fixedDeltaTime)
            {
                if (!_director.TurningHome) body.linearVelocity = way * speed;
                yield return wait;
                deepest = Mathf.Min(deepest, LocalWeather.Fog.Inside(boat.transform.position));
                if (_director.TurningHome) longest = Mathf.Max(longest, _director.TurningHomeSeconds);
                if (was && !_director.TurningHome) turns++;
                was = _director.TurningHome;
            }
            Debug.Log($"[FogBank] {hull} at {speed} m/s, {where}, {slant}: {turns} turns, deepest {deepest:0.0} m in, longest {longest:0.0} s");
            Assert.GreaterOrEqual(turns, 1);
            Assert.Greater(deepest, _fog.NeverPastMetres - 0.5f);
            Assert.LessOrEqual(longest, MostSecondsWithoutHerHelm);
        }

        static readonly Vector2[] Inside =
        {
            new Vector2(20f, 0f), new Vector2(215f, 60f), new Vector2(230f, -30f), new Vector2(264f, -115f), new Vector2(238f, -107f),
            new Vector2(-232f, -61f), new Vector2(-172f, -117f), new Vector2(-268f, 0f), new Vector2(0f, 120f), new Vector2(0f, -120f), new Vector2(310f, 0f),
        };

        /// <summary>On the island, off its shores, at the pots, on the race courses: no veil, no damp ear, no weather.</summary>
        [UnityTest]
        public IEnumerator InsideTheBank_NothingIsTaken([Values(true, false)] bool afloat)
        {
            _weather.Wind = new Vector2(9f, 3f);
            var feet = new GameObject("Walker");
            _made.Add(feet);
            BoatController boat = afloat ? Boat("Dory", Inside[0], Vector2.up) : null;
            GameServices.PlayerTransform = feet.transform;
            foreach (Vector2 at in Inside)
            {
                feet.transform.position = at;
                if (afloat) { boat.transform.position = at; boat.GetComponent<Rigidbody2D>().position = at; }
                for (int i = 0; i < 100; i++) yield return new WaitForFixedUpdate();
                LocalFog fog = LocalWeather.Fog;
                Assert.IsTrue(fog.Showing);
                Assert.AreEqual(0f, _director.Close01, $"{at}");
                Assert.AreEqual(0f, fog.Close01, $"{at}: the ear");
                Assert.AreEqual(0f, fog.Blind01, $"{at}");
                Assert.AreEqual(_fog.SeeFromMetres, fog.SeeMetres, $"{at}: the view");
                Assert.IsFalse(LocalWeather.Active, $"{at}: the weather");
                Assert.IsFalse(LocalWeather.SquallActive, $"{at}");
            }
            Assert.IsEmpty(_lines);
        }

        [UnityTest]
        public IEnumerator HeWillNotBeTold_HeadingStraightOutAgain_SheIsBroughtHomeEveryTime()
        {
            TheIslandsGround();
            var wall = Wall("south");
            Vector2 inshore = wall.PushDirection;
            var boat = Boat("Punt", wall.EdgePoint + inshore * 68f + new Vector2(-150f, 0f), -inshore);
            var wait = new WaitForFixedUpdate();
            int turns = 0;
            bool was = false;
            float deepest = 999f, longest = 0f;
            for (float t = 0f; t < 240f && turns < 4; t += Time.fixedDeltaTime)
            {
                float off = Vector2.SignedAngle(boat.transform.up, -inshore);
                boat.SetControl(1f, Mathf.Clamp(-off / 30f, -1f, 1f));
                yield return wait;
                Assert.IsFalse(boat.IsAground);
                deepest = Mathf.Min(deepest, LocalWeather.Fog.Inside(boat.transform.position));
                if (_director.TurningHome) longest = Mathf.Max(longest, _director.TurningHomeSeconds);
                else if (was) turns++;
                was = _director.TurningHome;
            }
            Debug.Log($"[FogBank] four times running: {turns} turns, deepest {deepest:0} m, longest without {longest:0.0} s, lines {_lines.Count}");
            Assert.AreEqual(4, turns);
            Assert.Greater(deepest, _fog.NeverPastMetres - 0.5f);
            Assert.LessOrEqual(longest, MostSecondsWithoutHerHelm);
            Assert.AreEqual(1, _lines.Count, "he thinks it once");
        }

        static readonly object[] Ways =
        {
            new object[] { "Dory", "west", 1f, 40f }, new object[] { "Dory", "north", -1f, 60f },
            new object[] { "Punt", "east", 1f, 40f }, new object[] { "Punt", "south", -1f, 90f },
            new object[] { "LobsterBoat", "west", 1f, 40f }, new object[] { "LobsterBoat", "south", 1f, 40f },
        };

        [UnityTest]
        public IEnumerator SheComesAboutByHerself_AndIsGivenBackHeadingForLand([ValueSource(nameof(Ways))] object[] way)
        {
            var wall = Wall((string)way[1]);
            float drive = (float)way[2];
            var boat = Boat((string)way[0], wall.EdgePoint + wall.PushDirection * 70f, -wall.PushDirection * drive);
            var p = new Passage();
            yield return Go(boat, drive, (float)way[3], p);
            Debug.Log($"[FogBank] {way[0]} {way[1]} drive {drive}: {p}");
            Assert.GreaterOrEqual(p.Turns, 1, "she was brought about and given back");
            Assert.LessOrEqual(p.Without, MostSecondsWithoutHerHelm);
            Assert.Greater(p.Deepest, _fog.NeverPastMetres - 0.5f, "well short of the way out");
            Assert.Less(p.BowOnReturn, 15f, "heading for land");
            Assert.Less(p.OpenOnReturn, 0.75f, "with the view opening");
            Assert.Less(p.LongestStep, 0.4f, "no jump");
            Assert.Less(p.WidestTurn, 3f, "no snap round");
            Assert.GreaterOrEqual(boat.Throttle, 0f, "an engine left astern is out of gear");
            Assert.IsFalse(_director.TurningHome, "never a trap: hands off, she stays his");
        }

        [UnityTest]
        public IEnumerator UnderSail_SheIsLaidWhereSheCanSail([Values(0f, 180f)] float windTowardLandDegrees)
        {
            var wall = Wall("west");
            Vector2 inshore = wall.PushDirection;
            float a = windTowardLandDegrees * Mathf.Deg2Rad;
            _weather.Wind = new Vector2(inshore.x * Mathf.Cos(a) - inshore.y * Mathf.Sin(a), inshore.x * Mathf.Sin(a) + inshore.y * Mathf.Cos(a)) * 6f;
            var boat = Boat("Sloop30", wall.EdgePoint + inshore * 60f, -inshore);
            var p = new Passage();
            yield return Go(boat, 0f, 30f, p);
            Debug.Log($"[FogBank] Sloop30 wind {windTowardLandDegrees}: {p}");
            Assert.GreaterOrEqual(p.Turns, 1);
            Assert.LessOrEqual(p.Without, MostSecondsWithoutHerHelm);
            Assert.Less(p.BowOnReturn, 60f, "inshore, or as near it as she sails");
            if (windTowardLandDegrees == 180f)
                Assert.Greater(p.BowOnReturn, boat.Hull.NoGoTrueWindDeg - 5f, "not laid dead into the wind");
        }

        [UnityTest]
        public IEnumerator LettingGo_InAGaleAndATideSettingOut_SheIsStillBroughtBack([Values(-2f, 2f)] float level)
        {
            var wall = Wall("east");
            _weather.Wind = -wall.PushDirection * 15f;
            _weather.Current = -wall.PushDirection * 0.6f;
            _weather.Sea = 0.9f;
            _weather.Level = level;
            var boat = Boat("Dory", wall.EdgePoint + wall.PushDirection * 64f, new Vector2(0f, 1f));
            var p = new Passage();
            yield return Go(boat, 0f, 90f, p, lettingGo: true);
            Debug.Log($"[FogBank] adrift in a gale, level {level}: {p}");
            Assert.GreaterOrEqual(p.Turns, 1);
            Assert.LessOrEqual(p.Without, MostSecondsWithoutHerHelm);
            Assert.Greater(p.Deepest, _fog.NeverPastMetres - 0.5f);
        }

        [UnityTest]
        public IEnumerator FoundInsideIt_AfterALoad_ItIsClosedAtOnce_AndSheComesOut()
        {
            var wall = Wall("north");
            var boat = Boat("Dory", wall.EdgePoint + wall.PushDirection * 40f, -wall.PushDirection);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(1f, LocalWeather.Fog.Blind01, "nothing of the way in is shown twice");
            var p = new Passage();
            yield return Go(boat, 0f, 30f, p);
            Assert.GreaterOrEqual(p.Turns, 1);
            Assert.LessOrEqual(p.Without, MostSecondsWithoutHerHelm);
        }

        [UnityTest]
        public IEnumerator SheThinksOneLine_AndTheStormIsNowhere()
        {
            var wall = Wall("west");
            var boat = Boat("Punt", wall.EdgePoint + wall.PushDirection * 74f, -wall.PushDirection);
            yield return Go(boat, 1f, 60f, new Passage());
            CollectionAssert.AreEqual(new[] { _fog.Line }, _lines);
            var canvas = AmbientSpeechPresenter.Instance.GetComponentInChildren<Canvas>(true);
            Assert.AreEqual(RenderMode.ScreenSpaceOverlay, canvas.renderMode, "over the screen, out of the water's mirror");
            Assert.IsFalse(LocalWeather.Active, "the weather is the island's own");
            Assert.IsFalse(LocalWeather.SquallActive);
        }

        [UnityTest]
        public IEnumerator TheGateOpens_AndTheWayIsClear()
        {
            _director.LoadClearings();   // how it lifts is StPetersClearingPlayTests'; here only that the way is open after
            var wall = Wall("west");
            var boat = Boat("Punt", wall.EdgePoint + wall.PushDirection * 74f, -wall.PushDirection);
            _save.SetFlag(GateFlag, true);
            for (int i = 0; i < 2500; i++) { boat.SetControl(1f, 0f); yield return new WaitForFixedUpdate(); }
            Assert.Less(wall.DistanceInside(boat.transform.position), 40f, "she sails on out");
            Assert.IsFalse(LocalWeather.Fog.Showing);
        }

        [UnityTest]
        public IEnumerator OnTheBarOnFoot_HeIsNeitherBlindNorTurned()
        {
            var feet = new GameObject("Walker");
            _made.Add(feet);
            feet.transform.position = new Vector3(-350f, 0f, 0f);
            GameServices.PlayerTransform = feet.transform;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(LocalWeather.Fog.Showing);
            Assert.AreEqual(0f, LocalWeather.Fog.Blind01);
            Assert.AreEqual(_fog.SeeFromMetres, LocalWeather.Fog.SeeMetres, "nothing closes on a walker");
            Assert.AreEqual(0f, _director.Close01);
            Assert.IsFalse(_director.TurningHome);
        }
    }
}
#endif
