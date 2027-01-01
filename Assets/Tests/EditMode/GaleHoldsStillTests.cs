using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    // When the gale's pictures must hold still or keep away: in a pause, at a wall, on the bottom, over an open room.
    public class GaleHoldsStillTests
    {
        private sealed class HeldClock : IGameClock
        {
            public double TotalSeconds { get; set; } = 1000.0;
            public GameTime Now => default;
            public Season Season => Season.HighSummer;
            public int Year => 1;
            public int DayIndex => 0;
            public int DayOfSeason => 1;
            public Weekday Weekday => default;
            public bool IsMarketDay => false;
            public float HourOfDay => 23f;
            public float DayFraction => 0.95f;
            public bool IsPaused { get; set; }
            public float TimeScale { get; set; } = 1f;
        }

        private sealed class Blow : IEnvironmentService
        {
            public Vector2 Wind = new Vector2(15f, 0f);
            public float Level;
            public int WorldSeed => 1;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => new EnvironmentSample(Wind, Vector2.zero, Level, SeaState.Gale, 1f);
            public float TideHeightAt(double totalSeconds) => Level;
            public float WaterLevelAt(double totalSeconds) => Level;
        }

        /// <summary>Deep water, and a quay standing three metres out of it wherever the test says.</summary>
        private sealed class Quay : ITidalTerrain
        {
            public System.Func<Vector2, bool> Stone = _ => false;
            public float Bed = -5f;
            public float ElevationAt(Vector2 p) => Stone(p) ? 3f : Bed;
        }

        private sealed class OpenRoom : IRoofedRoom
        {
            public Rect Floor;
            public bool Covers(Vector2 world) => Floor.Contains(world);
            public SpriteRenderer ShownRoomSheet => null;
        }

        private readonly List<Object> _made = new List<Object>();
        private HeldClock _clock;
        private Blow _blow;
        private Quay _quay;

        [SetUp]
        public void Wire()
        {
            GameServices.Reset();
            GameServices.Clock = _clock = new HeldClock();
            GameServices.Environment = _blow = new Blow();
            GameServices.TidalTerrain = _quay = new Quay();
            ShownRoofedRooms.Clear();
            HullPresences.Clear();   // out of play a destroyed hull does not take herself off
        }

        [TearDown]
        public void Unwire()
        {
            foreach (var o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
            HullPresences.Clear();
            ShownRoofedRooms.Clear();
            GameServices.Reset();
        }

        private GameObject Make(string name)
        {
            var go = new GameObject(name);
            _made.Add(go);
            return go;
        }

        // ---- boats -------------------------------------------------------------------------------------

        /// <summary>A boat of his as she lies with nobody at her wheel: her controller, which is what the game names when
        /// he goes aboard, and the helm that play puts on every such boat.</summary>
        private static void HisOwn(GameObject root)
        {
            var boat = root.AddComponent<BoatController>();   // brings her line with it
            boat.enabled = false;
            root.AddComponent<HelmControlRelay>().Configure(boat);
        }

        private MooredTug Lay(float length, float halfBeam, Vector2 at, float heading, bool neighbours = true)
        {
            GameObject root = Make("boat"), picture = Make("picture");
            root.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, -heading));
            picture.transform.SetParent(root.transform, false);
            root.AddComponent<HullPresence>().Configure(length, halfBeam);
            if (neighbours) root.AddComponent<MooredBoat>(); else HisOwn(root);
            return MooredTug.Ensure(root, picture.transform);
        }

        /// <summary>Her drawn outline now: the shift and the swing on her true place.</summary>
        private static HullFootprint Drawn(MooredTug tug)
        {
            var hull = tug.GetComponent<HullPresence>();
            Vector2 bow = tug.transform.up;
            float heading = Mathf.Atan2(bow.x, bow.y) * Mathf.Rad2Deg + tug.YawDegrees;
            return HullFootprint.FromHeading((Vector2)tug.transform.position + tug.Offset, heading,
                                             hull.LengthMetres, hull.HalfBeamMetres);
        }

        private static void Blowing(MooredTug tug, float seconds, System.Action each)
        {
            for (float t = 0f; t < seconds; t += 1f / 30f) { tug.Tick(1f / 30f); each(); }
        }

        /// <summary>At the one level where the sea lifts her by nothing, nobody puts her picture back between two steps:
        /// moving and turning on her line, she must not leave it behind.</summary>
        [Test]
        public void MovingOnHerLine_WithNobodyPuttingHerPictureBack_ItStaysOnHer([Values(true, false)] bool neighbours)
        {
            MooredTug tug = Lay(4.5f, 0.8f, Vector2.zero, 30f, neighbours);
            Transform root = tug.transform, picture = root.GetChild(0);
            float worst = 0f, most = 0f, turn = 0f;
            Blowing(tug, 30f, () =>
            {
                worst = Mathf.Max(worst, ((Vector2)(picture.position - root.position) - tug.Offset).magnitude);
                most = Mathf.Max(most, tug.Offset.magnitude);
                turn += 0.7f;
                root.SetPositionAndRotation(root.position + new Vector3(0.02f, 0.013f, 0f), Quaternion.Euler(0f, 0f, turn));
            });
            Assert.Greater(most, 0.02f, "she never stirred");
            Assert.Less(worst, 1e-3f, "her picture ran away from her");
        }

        [Test]
        public void InAPause_ABoatHoldsWhereSheWas_AndGoesOnFromThere()
        {
            MooredTug tug = Lay(5f, 0.8f, Vector2.zero, 90f);
            float most = 0f;
            Blowing(tug, 10f, () => most = Mathf.Max(most, tug.Offset.magnitude));
            Assert.Greater(most, 0.1f, "control: she is thrown while the game runs");
            while (tug.Offset.magnitude < 0.1f) tug.Tick(1f / 30f);
            Vector2 held = tug.Offset; float head = tug.YawDegrees;
            _clock.IsPaused = true;
            Blowing(tug, 8f, () =>
            {
                Assert.AreEqual(held.x, tug.Offset.x, 1e-5f, "she jerks in a pause");
                Assert.AreEqual(head, tug.YawDegrees, 1e-4f, "her head swings in a pause");
            });
            _clock.IsPaused = false;
            tug.Tick(1f / 60f);
            Assert.Less(Vector2.Distance(held, tug.Offset), 0.06f, "she jumps when the game goes on");
        }

        [Test]
        public void AlongsideAWall_NoEndOfHerGoesIn([Values(4.5f, 9f, 12.9f, 24f)] float length,
                                                    [Values(0f, 45f, 90f, 135f, 180f, 225f, 270f, 315f)] float toward,
                                                    [Values(true, false)] bool neighbours)
        {
            // The wall's face runs east along y = 0, the quay north of it; she lies close under it, bow east.
            float halfBeam = length * 0.16f;
            _quay.Stone = p => p.y > 0f;
            _blow.Wind = Bearing(toward) * 15f;
            MooredTug tug = Lay(length, halfBeam, new Vector2(0f, -halfBeam - 0.2f), 90f, neighbours);
            HullFootprint rest = Drawn(tug);
            float top = Highest(rest), worst = float.MinValue;
            Blowing(tug, 60f, () => worst = Mathf.Max(worst, Highest(Drawn(tug)) - top));
            Assert.LessOrEqual(worst, 0.01f, $"{length} m, wind toward {toward}: an end goes {worst:0.00} m nearer the wall");
        }

        [Test]
        public void AlongsideInAWindOffTheWall_SheStillStirs()
        {
            _quay.Stone = p => p.y > 0f;
            _blow.Wind = new Vector2(9f, -12f);
            MooredTug tug = Lay(12f, 1.9f, new Vector2(0f, -2.1f), 90f);
            float shift = 0f, swing = 0f;
            Blowing(tug, 60f, () => { shift = Mathf.Max(shift, tug.Offset.magnitude); swing = Mathf.Max(swing, Mathf.Abs(tug.YawDegrees)); });
            Assert.Greater(shift, 0.1f, "she lies dead");
            Assert.That(swing, Is.InRange(0.2f, 3.5f), "a long boat's head goes a little way, not far");
        }

        [Test]
        public void BowIn_SheIsNotThrownOrSwungIntoThePier([Values(4.5f, 9f, 12.9f)] float length,
                                                           [Values(90f, 200f, 250f, 270f, 300f)] float toward)
        {
            // The pier's end is at x = 0 and stands west of her; she lies bow west.
            _quay.Stone = p => p.x < 0f;
            _blow.Wind = Bearing(toward) * 15f;
            MooredTug tug = Lay(length, length * 0.16f, new Vector2(length * 0.5f + 0.15f, 0f), 270f, false);
            float west = Leftmost(Drawn(tug)), worst = float.MinValue;
            Blowing(tug, 60f, () => worst = Mathf.Max(worst, west - Leftmost(Drawn(tug))));
            Assert.LessOrEqual(worst, 0.01f, $"{length} m, wind toward {toward}: {worst:0.00} m into the pier");
        }

        [Test]
        public void TwoBoatsClose_NeverComeCloser([Values(0f, 60f, 90f, 135f, 180f, 270f)] float toward)
        {
            _blow.Wind = Bearing(toward) * 15f;
            MooredTug one = Lay(12f, 1.9f, new Vector2(0f, 0f), 90f), two = Lay(9f, 1.5f, new Vector2(11f, 0f), 90f),
                      three = Lay(10f, 1.6f, new Vector2(0f, -3.9f), 90f);
            var boats = new[] { one, two, three };
            foreach (var b in boats) HullPresences.Register(b.GetComponent<HullPresence>());
            try
            {
                float gap12 = Drawn(one).SignedGapTo(Drawn(two)), gap13 = Drawn(one).SignedGapTo(Drawn(three));
                for (float t = 0f; t < 60f; t += 1f / 30f)
                {
                    foreach (var b in boats) b.Tick(1f / 30f);
                    Assert.GreaterOrEqual(Drawn(one).SignedGapTo(Drawn(two)), gap12 - 0.02f, $"{t:0.0} s: ahead");
                    Assert.GreaterOrEqual(Drawn(one).SignedGapTo(Drawn(three)), gap13 - 0.02f, $"{t:0.0} s: outside");
                }
            }
            finally { foreach (var b in boats) HullPresences.Unregister(b.GetComponent<HullPresence>()); }
        }

        [Test]
        public void OnTheBottom_SheDoesNotStir()
        {
            MooredTug tug = Lay(9f, 1.5f, Vector2.zero, 90f);
            tug.gameObject.AddComponent<HullTideRide>().Configure(0f, 0.8f);
            float most = 0f;
            Blowing(tug, 20f, () => most = Mathf.Max(most, tug.Offset.magnitude));
            Assert.Greater(most, 0.1f, "control: afloat she is thrown");
            _quay.Bed = -0.3f;
            tug.transform.position += Vector3.right * 3f;   // her bed is read again where she lies now
            Blowing(tug, 3f, () => { });
            most = 0f;
            Blowing(tug, 20f, () => most = Mathf.Max(most, tug.Offset.magnitude + Mathf.Abs(tug.YawDegrees)));
            Assert.AreEqual(0f, most, 1e-5f, "she jerks where she sits on the ground");
        }

        [Test]
        public void APostOffHerQuarter_IsNeverTouched([Values(0, 1, 2, 3)] int corner, [Values(4.5f, 12.9f)] float length)
        {
            // Out past one corner on the slant, where neither her side nor her end looks straight at it.
            MooredTug tug = Lay(length, length * 0.16f, Vector2.zero, 90f);
            HullFootprint rest = Drawn(tug);
            Vector2 c = rest.Corner(corner), post = c + new Vector2(Mathf.Sign(c.x), Mathf.Sign(c.y)) * 0.12f;
            _quay.Stone = p => Vector2.Distance(p, post) < 0.08f;
            _blow.Wind = (post - Vector2.zero).normalized * 15f;
            float near = rest.DistanceTo(post), nearest = float.MaxValue, most = 0f;
            Blowing(tug, 60f, () => { nearest = Mathf.Min(nearest, Drawn(tug).DistanceTo(post)); most = Mathf.Max(most, tug.Offset.magnitude); });
            Assert.GreaterOrEqual(nearest, near - 0.02f, $"she is thrown onto the post: {nearest:0.00} m from it");
        }

        [Test]
        public void WhenHeStepsAboard_SheComesToRestQuickly_WithoutAJump()
        {
            MooredTug tug = Lay(5f, 0.8f, Vector2.zero, 90f, false);
            tug.transform.rotation = Quaternion.Euler(0f, 0f, 90f);   // bow west: the west wind throws her astern
            _blow.Wind = new Vector2(15f, 0f);
            Blowing(tug, 4f, () => { });
            while (tug.Offset.magnitude < 0.2f) tug.Tick(1f / 60f);
            GameServices.Helm.SetPlayersBoat(tug.GetComponent<BoatController>());
            Vector2 last = tug.Offset;
            for (int i = 0; i < 60; i++)
            {
                tug.Tick(1f / 60f);
                Assert.Less(Vector2.Distance(last, tug.Offset), 0.04f, $"frame {i}: the picture jumps under him");
                last = tug.Offset;
            }
            Assert.AreEqual(0f, tug.Offset.magnitude, 1e-5f, "a second later she still moves under his feet");
        }

        /// <summary>Bow west in a west wind, on her own line: the gale throws her astern unless he is on her.</summary>
        private MooredTug OnHerLine(Vector2 at)
        {
            MooredTug tug = Lay(5f, 0.8f, at, 90f, false);
            tug.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            return tug;
        }

        private static float MostThrown(MooredTug tug, float seconds)
        {
            float most = 0f;
            Blowing(tug, seconds, () => most = Mathf.Max(most, tug.Offset.magnitude));
            return most;
        }

        /// <summary>What the game says when he goes from one boat onto another: his own boat by the helm slot, and the
        /// word on the bus, which names no boat.</summary>
        [Test]
        public void FromHisBoatOntoANeighboursAndBack_OnlyTheOneHeStandsOnLiesStill()
        {
            MooredTug his = OnHerLine(Vector2.zero), hers = Lay(12f, 1.9f, new Vector2(60f, 0f), 90f);
            var boat = his.GetComponent<BoatController>();
            var neighbour = hers.GetComponent<MooredBoat>();
            for (int round = 0; round < 2; round++)
            {
                GameServices.Helm.SetPlayersBoat(boat);
                EventBus.Publish(new ControlModeChanged(ControlMode.OnDeck));
                MostThrown(his, 2f);     // she comes to rest under him
                Assert.AreEqual(0f, MostThrown(his, 10f), 1e-5f, $"round {round}: he is on his own");
                Assert.Greater(MostThrown(hers, 10f), 0.1f, $"round {round}: nobody is on hers");

                GameServices.Helm.SetPlayersBoat(null);
                EventBus.Publish(new ControlModeChanged(ControlMode.OnFoot));
                neighbour.PlayerAboard = true;
                EventBus.Publish(new ControlModeChanged(ControlMode.OnDeck));
                MostThrown(hers, 2f);
                Assert.AreEqual(0f, MostThrown(hers, 10f), 1e-5f, $"round {round}: he is on hers");
                Assert.Greater(MostThrown(his, 10f), 0.1f, $"round {round}: his own lies at her line with nobody aboard");
                neighbour.PlayerAboard = false;
                EventBus.Publish(new ControlModeChanged(ControlMode.OnFoot));
            }
        }

        /// <summary>A game loaded over one he left on his deck: the old boat goes with her scene, and he starts ashore
        /// with no word said.</summary>
        [Test]
        public void AGameLoadedWhileHeWasAboard_LeavesTheNewBoatToTheGale()
        {
            MooredTug old = OnHerLine(Vector2.zero);
            GameServices.Helm.SetPlayersBoat(old.GetComponent<BoatController>());
            EventBus.Publish(new ControlModeChanged(ControlMode.OnDeck));
            Object.DestroyImmediate(old.gameObject);
            HullPresences.Clear();   // out of play a destroyed hull does not take herself off
            Assert.Greater(MostThrown(OnHerLine(Vector2.zero), 10f), 0.1f, "he is ashore, and the gale leaves her still");
        }

        /// <summary>Put aboard by a load, with no word on the bus: not one step of hers moves under him.</summary>
        [Test]
        public void AGameLoadedWithHimAboard_FindsHerStillFromTheFirstStep()
        {
            MooredTug tug = OnHerLine(Vector2.zero);
            GameServices.Helm.SetPlayersBoat(tug.GetComponent<BoatController>());
            Assert.AreEqual(0f, MostThrown(tug, 10f), 1e-5f, "she jerks under his feet");
        }

        // ---- spray -------------------------------------------------------------------------------------

        private const float Edge = -2f;   // the wind blows east: the sea is driven against stone from here on

        private GaleSpray Spray()
        {
            GameObject eye = Make("eye");
            eye.tag = "MainCamera";
            var cam = eye.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 8f;
            eye.transform.position = new Vector3(0f, 0f, -10f);
            _quay.Stone = p => p.x > Edge;
            return Make("spray").AddComponent<GaleSpray>();
        }

        private static SpriteRenderer[] Flying(GaleSpray s) => s.GetComponentsInChildren<SpriteRenderer>(true).Where(r => r.enabled).ToArray();

        [Test]
        public void InAPause_TheSprayHangsStill_AndNoneIsAdded()
        {
            GaleSpray spray = Spray();
            for (int i = 0; i < 3000 && spray.Alive < 20; i++) spray.Tick(1f / 30f);
            Assert.Greater(spray.Alive, 5, "control: it flies while the game runs");
            Vector3[] was = Flying(spray).Select(r => r.transform.position).ToArray();
            _clock.IsPaused = true;
            for (int i = 0; i < 90; i++) spray.Tick(1f / 30f);
            CollectionAssert.AreEqual(was, Flying(spray).Select(r => r.transform.position).ToArray(), "it flies on in a pause");
        }

        [Test]
        public void SprayIsStruckOffTheWeatherEdge_ThickThereAndThinDownwind_AndSettlesBetween()
        {
            GaleSpray spray = Spray();
            int near = 0, middle = 0, far = 0, before = 0, empty = 0, bursts = 0, steps = 60 * 60;
            bool was = false;
            for (int i = 0; i < steps; i++)
            {
                spray.Tick(1f / 60f);
                if (spray.Alive == 0) { empty++; was = false; }
                else if (spray.Alive > 25 && !was) { bursts++; was = true; }
                foreach (var r in Flying(spray))
                {
                    float off = r.bounds.center.x - Edge;
                    if (off < -1f) before++; else if (off < 1f) near++; else if (off < 3f) middle++; else far++;
                }
            }
            TestContext.WriteLine($"a minute: {bursts} strikes, still for {empty / 60f:0} s; near {near}, middle {middle}, far {far}, out over the sea {before}");
            Assert.AreEqual(0, before, "it starts over open water");
            Assert.Greater(near, middle * 1.5f, "it is not thickest at the edge");
            Assert.Greater(middle, far * 1.5f, "it does not thin down the wind");
            Assert.That(bursts, Is.InRange(8, 40), "it does not come in strikes");
            Assert.Greater(empty, steps / 5, "the air never settles");
        }

        /// <summary>The wall at Nine Mile Creek is drawn over a metre off its plan, where no look at the ground finds it
        /// from a boat: the berths have to say it themselves, to him and to the local boats beside him.</summary>
        [Test]
        public void TheCreeksWall_IsKnownFromTheBerth_ToEveryBoatAlongIt()
        {
            var berths = new BerthChart();
            HullFootprint At(float x, float y) => HullFootprint.FromHeading(new Vector2(x, y), 90f, 11f, 1.9f);
            float drawn = berths.ById("player_berth.nine_mile_creek_apron").Centre(11f, 1.9f).y;
            PlayerBerth his = berths.WallBeside("region.nine_mile_creek", At(86.2f, drawn), 0.85f);
            Assert.IsNotNull(his);
            Assert.AreEqual(0f, his.WallClearance(At(86.2f, drawn)), 1e-3f, "measured from the wall as it is drawn");
            Assert.Less((his.AwayFromWall - Vector2.down).magnitude, 1e-5f);
            Assert.IsNotNull(berths.WallBeside("region.nine_mile_creek", At(120f, drawn), 0.85f), "a neighbour at the wall");
            Assert.IsNotNull(berths.WallBeside("region.nine_mile_creek", At(120f, drawn - 0.5f), 0.85f), "a neighbour half a metre off it");
            Assert.IsNull(berths.WallBeside("region.nine_mile_creek", At(120f, 60f), 0.85f), "out in the creek");
            Assert.IsNull(berths.WallBeside("region.st_peters", At(120f, drawn), 0.85f), "another harbour");
        }

        /// <summary>Rice Point's wall runs on a slant and is drawn below its lip: every hull that lies there keeps every
        /// end of her out of it as it is drawn, in a hard wind from any side, and is still thrown along it.</summary>
        [Test]
        public void AtRicePointsSlantedWall_SheIsThrownAlongIt_AndNoEndOfHerGoesIn()
        {
            var berths = new BerthChart();
            PlayerBerth berth = berths.ById("player_berth.rice_point_face");
            Assert.IsTrue(berth.HasDrawnWall && berth.WallBearing != 90f, "her wall is the slanted one");
            float most = 0f;
            foreach (BoatHullDef hull in UnityEditor.AssetDatabase.FindAssets("t:BoatHullDef", new[] { "Assets/_Project/Data/Boats" })
                         .Select(id => UnityEditor.AssetDatabase.LoadAssetAtPath<BoatHullDef>(UnityEditor.AssetDatabase.GUIDToAssetPath(id))))
            {
                if (!berth.Fits(hull)) continue;
                for (float toward = 0f; toward < 360f; toward += 30f)
                {
                    HullPresences.Clear();
                    _blow.Wind = 15f * new Vector2(Mathf.Sin(toward * Mathf.Deg2Rad), Mathf.Cos(toward * Mathf.Deg2Rad));
                    MooredTug tug = Lay(hull.LengthMeters, HullPresence.HalfBeamOf(hull), berth.Centre(hull), berth.Heading);
                    tug.GetComponent<MooredBoat>().RegionId = berth.RegionId;
                    float nearest = float.PositiveInfinity;
                    Blowing(tug, 20f, () =>
                    {
                        nearest = Mathf.Min(nearest, berth.DrawnClearance(Drawn(tug)));
                        most = Mathf.Max(most, tug.Offset.magnitude);
                    });
                    Assert.Greater(nearest, -0.01f, $"{hull.Id}, wind toward {toward}: she is drawn in the wall");
                    Object.DestroyImmediate(tug.gameObject);
                }
            }
            Assert.Greater(most, 0.1f, "she never stirred");
        }

        /// <summary>A sea does not strike a whole pier in one moment: it takes about a second to run along it, one stretch
        /// after another, and the gaps between are never even.</summary>
        [Test]
        public void ASeaRunsAlongTheEdge_AStretchAtATime_WithUnevenGaps()
        {
            GaleSpray spray = Spray();
            var takes = new List<float>(); var gaps = new List<float>();
            int ways = 0, up = 0, most = 0, quiet = 0, seas = 0;
            var first = new Dictionary<int, float>();
            for (int i = 0; i < 60 * 90; i++)
            {
                spray.Tick(1f / 60f);
                most = Mathf.Max(most, spray.Alive);
                foreach (var r in Flying(spray))
                {
                    if (Mathf.Abs(r.bounds.center.x - Edge) > 0.35f) continue;
                    int stretch = Mathf.FloorToInt(r.bounds.center.y / 2f);
                    if (!first.ContainsKey(stretch)) first[stretch] = i / 60f;
                }
                quiet = spray.Alive == 0 ? quiet + 1 : 0;
                if (quiet != 6 || first.Count == 0) continue;
                seas++;
                float start = first.Values.Min(), took = first.Values.Max() - start;
                takes.Add(took);
                float[] times = first.Values.OrderBy(t => t).ToArray();
                for (int k = 1; k < times.Length; k++) if (times[k] - times[k - 1] > 0.05f) gaps.Add(times[k] - times[k - 1]);
                double y = first.Keys.Average(), at = first.Values.Average(t => (double)t);
                double both = first.Sum(p => (p.Key - y) * (p.Value - at)), yy = first.Sum(p => (p.Key - y) * (p.Key - y)), tt = first.Sum(p => (p.Value - at) * (p.Value - at));
                double along = both / System.Math.Sqrt(System.Math.Max(1e-9, yy * tt));
                if (System.Math.Abs(along) > 0.75) ways++;
                if (along > 0) up++;
                first.Clear();
            }
            TestContext.WriteLine($"{seas} seas, {ways} plainly from one end to the other, {up} of them up the picture; first to last " +
                $"{takes.Min():0.00} to {takes.Max():0.00} s; gaps {gaps.Min():0.00} to {gaps.Max():0.00} s; most in the air {most}");
            Assert.Greater(seas, 8);
            Assert.Greater(ways, seas * 0.8f, "it does not run along the edge");
            Assert.That(up, Is.InRange(1, seas - 1), "square to the wind it always comes from the same end");
            Assert.That(takes.Average(), Is.InRange(0.7f, 1.4f));
            Assert.Greater(gaps.Max(), 2.5f * gaps.Min(), "the stretches come on an even beat");
            Assert.LessOrEqual(most, GameServices.GaleLook.StreakCount);
        }

        /// <summary>The wind veers across a pier: nothing more is struck off the side that is now in the lee.</summary>
        [Test]
        public void WhenTheWindVeers_TheSideNowInTheLee_IsStruckNoMore()
        {
            GaleSpray spray = Spray();
            const float Side = 5f;   // wider than any streak flies: what is seen at one side was thrown up there
            _quay.Stone = p => Mathf.Abs(p.y) < Side;
            int At(float y) => Flying(spray).Count(r => Mathf.Abs(r.bounds.center.y - y) < 0.4f);
            _blow.Wind = Bearing(70f) * 15f;
            int before = 0;
            for (int i = 0; i < 60 * 20; i++) { spray.Tick(1f / 60f); before += At(-Side); }
            Assert.Greater(before, 100, "control: this side is struck before the wind veers");
            _blow.Wind = Bearing(115f) * 15f;
            int still = 0;
            for (int i = 0; i < 240; i++) spray.Tick(1f / 60f);   // the sea already running at it when the wind veered
            for (int i = 0; i < 60 * 60 && still < 10; i++) { spray.Tick(1f / 60f); still = spray.Alive == 0 ? still + 1 : 0; }
            int lee = 0, weather = 0;
            for (int i = 0; i < 60 * 20; i++)
            {
                spray.Tick(1f / 60f);
                lee += At(-Side);
                weather += At(Side);
            }
            Assert.Greater(weather, 100, "control: the other side is struck");
            Assert.AreEqual(0, lee);
        }

        [Test]
        public void ItHitsHardest_SquareOn_AndAtACornerThatStandsOut()
        {
            Vector2 east = Vector2.right;
            float Force(System.Func<Vector2, bool> stone, Vector2 at, Vector2 dir)
            {
                _quay.Stone = stone;
                GaleSpray.WayOfTheEdge(_quay, 0f, at, dir, out float force);
                return force;
            }
            bool Wall(Vector2 p) => p.x > Edge;
            bool Pier(Vector2 p) => p.x > Edge && Mathf.Abs(p.y) < 2f;
            float square = Force(Wall, new Vector2(Edge + 0.01f, 0f), east), glancing = Force(Wall, new Vector2(Edge + 0.01f, 0f), Bearing(20f)),
                  end = Force(Pier, new Vector2(Edge + 0.01f, 0f), east), corner = Force(Pier, new Vector2(Edge + 0.01f, 1.95f), east);
            TestContext.WriteLine($"glancing {glancing:0.00}, square on {square:0.00}, a pier's end {end:0.00}, its corner {corner:0.00}");
            Assert.Greater(square, 1.3f * glancing);
            Assert.AreEqual(square, end, 1e-3f);
            Assert.Greater(corner, 1.1f * square);
        }

        [Test]
        public void NoSpray_WhereNothingStandsInTheSea()
        {
            GaleSpray spray = Spray();
            _quay.Stone = _ => false;
            for (int i = 0; i < 1800; i++) { spray.Tick(1f / 60f); Assert.AreEqual(0, spray.Alive, "it scratches the open water"); }
        }

        [Test]
        public void NothingFlyingIsTakenOutOfTheAir_ForSomethingNew()
        {
            GaleSpray spray = Spray();
            var renderers = new SpriteRenderer[0];
            var age = new Dictionary<SpriteRenderer, float>();
            int flown = 0; float shortest = float.MaxValue;
            for (int i = 0; i < 60 * 40; i++)
            {
                var last = age.Keys.ToDictionary(r => r, r => r.transform.position);
                spray.Tick(1f / 60f);
                if (renderers.Length == 0) renderers = spray.GetComponentsInChildren<SpriteRenderer>(true);
                foreach (SpriteRenderer r in renderers)
                {
                    bool had = age.TryGetValue(r, out float a);
                    // A step longer than the fastest can go is a new one in its place.
                    bool swapped = had && r.enabled && Vector3.Distance(last[r], r.transform.position) > 0.6f;
                    if (had && (!r.enabled || swapped)) { flown++; shortest = Mathf.Min(shortest, a); age.Remove(r); had = false; }
                    if (r.enabled) age[r] = had ? a + 1f / 60f : 0f;
                }
            }
            Assert.Greater(flown, 300, "control: plenty has flown");
            Assert.Greater(shortest, 0.18f, "something was gone before its time");
        }

        [Test]
        public void NoSprayFliesOverAnOpenRoom()
        {
            GaleSpray spray = Spray();
            var room = new OpenRoom { Floor = new Rect(-4f, -3f, 8f, 6f) };
            int over = 0;
            for (int i = 0; i < 300; i++) { spray.Tick(1f / 30f); over += Flying(spray).Count(r => room.Covers(r.bounds.center)); }
            Assert.Greater(over, 0, "control: it crosses that floor");
            ShownRoofedRooms.Set(room, true);
            for (int i = 0; i < 300; i++)
            {
                spray.Tick(1f / 30f);
                foreach (var r in Flying(spray))
                    Assert.IsFalse(room.Covers(r.bounds.center) || room.Covers(r.bounds.min) || room.Covers(r.bounds.max),
                        "a streak is drawn over the open room");
            }
        }

        [Test]
        public void TheSprayIsWater_WholePixelsOnTheGrid_AndNeverBright()
        {
            GaleSpray spray = Spray();
            var widths = new HashSet<int>();
            for (int i = 0; i < 200; i++)
            {
                spray.Tick(1f / 30f);
                foreach (var r in Flying(spray))
                {
                    Assert.AreEqual(0f, Quaternion.Angle(Quaternion.identity, r.transform.rotation), 1e-3f, "turned off the pixel grid");
                    Vector3 low = r.bounds.min * 32f;
                    Assert.AreEqual(Mathf.Round(low.x), low.x, 0.01f, "its left edge is off the grid");
                    Assert.AreEqual(Mathf.Round(low.y), low.y, 0.01f, "its lower edge is off the grid");
                    Assert.LessOrEqual(r.color.maxColorComponent, 0.8f, "it is bright enough to glow");
                    Assert.GreaterOrEqual(r.color.b, r.color.r, "it is warmer than water");
                    widths.Add(Mathf.RoundToInt(r.bounds.size.x * 32f));
                }
            }
            Assert.GreaterOrEqual(widths.Count, 4, "every streak is the same length");
        }

        private static Vector2 Bearing(float degrees) =>
            new Vector2(Mathf.Sin(degrees * Mathf.Deg2Rad), Mathf.Cos(degrees * Mathf.Deg2Rad));

        private static float Highest(in HullFootprint h) =>
            Mathf.Max(Mathf.Max(h.Corner(0).y, h.Corner(1).y), Mathf.Max(h.Corner(2).y, h.Corner(3).y));

        private static float Leftmost(in HullFootprint h) =>
            Mathf.Min(Mathf.Min(h.Corner(0).x, h.Corner(1).x), Mathf.Min(h.Corner(2).x, h.Corner(3).x));
    }
}