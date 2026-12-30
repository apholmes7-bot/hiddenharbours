using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using System.Linq;
using System.IO;
using System.Text.RegularExpressions;
using Trips = HiddenHarbours.App.Editor.NineMileCreekTrips;
using Ground = HiddenHarbours.App.Editor.NineMileCreekGroundPlan;
using Roads = HiddenHarbours.App.Editor.NineMileCreekRoads;
using UnityEditor;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// ⭐ <b>THE FISH BUYER'S RUN — is the road she is put on a road, and is it dry?</b>
    ///
    /// <para>The claims that matter about a scheduled trip are about the WORLD, not about the plan: every
    /// metre she covers is on paved ground, every metre of it is dry at every tide, both bays are ground
    /// the region actually authored, and her driver's walk at each end is a walk rather than a hike. The
    /// plan's own arithmetic is <c>VehicleTripPlanTests</c>'s business; this file asks whether the answer
    /// it gives lands somewhere a truck can be.</para>
    ///
    /// <para><b>Sampled off the CLOCK, not off the waypoints.</b> A route whose nodes are all on the road
    /// can still cut a corner across the marsh between two of them — the bar road shipped exactly that
    /// defect once (dry NODES over a wet middle). So the machine is walked at metre resolution through
    /// the plan itself, which is also the only thing that proves the plan and the geometry agree.</para>
    ///
    /// <para>The ground is the scene's: G3, through <see cref="NineMileCreekLiveGround"/> (NMC H2). The
    /// paving is step 06's, <see cref="NineMileCreekGroundPlan.Pave"/> over that ground: a pure function of
    /// the third issue's roads plus G3. No scene, no bake.</para>
    /// </summary>
    public class NineMileCreekTripsTests
    {
        private const float SecondsPerGameHour = 1800f / 24f;
        private const float Cruise = 7f;
        private const float Walk = 1.4f;
        private const float OutboundHour = 4.75f;
        private const float ReturnHour = 20.5f;

        // The Dually's own door, off her mesh: the sidecar's 'drive' reach point. Stated here rather than
        // loaded so this file stays an arithmetic test with no asset dependency — the SHIPPED value is
        // the component's business, and NineMileCreekTripsPlayTests drives the real one.
        private static readonly Vector2 DoorLocal = new(-1.75f, 0.10f);

        /// <summary>The retained limit on unpaved court. H6 PR 2 lays the yard road to the west lot,
        /// so the current run has no unpaved court; the original bound stays.</summary>
        private const float CourtGapMetres = 6.5f;

        private ITidalTerrain _terrain;
        private NineMileCreekRoads.Paving _paving;

        [SetUp]
        public void SetUp()
        {
            _terrain = NineMileCreekLiveGround.Plan;
            _paving = NineMileCreekGroundPlan.Pave(_terrain);
        }

        [TearDown]
        public void TearDown()
        {
            GameServices.Reset();
        }

        private static VehicleTripPlan Plan()
        {
            var spec = new VehicleTripSpec(
                NineMileCreekTrips.OutboundRoute(), NineMileCreekTrips.ReturnRoute(),
                NineMileCreekTrips.ParkPost(), NineMileCreekTrips.ParkPostFacing(),
                NineMileCreekTrips.WharfPost(), NineMileCreekTrips.WharfPostFacing(),
                DoorLocal, OutboundHour, ReturnHour, Cruise, Walk);

            VehicleTripPlan plan = VehicleTripPlan.Build(spec, SecondsPerGameHour, out string problem);
            Assert.That(plan, Is.Not.Null, $"the creek's own geometry did not make a trip: {problem}");
            return plan;
        }

        // =============================================================================================
        //  1. THE TWO BAYS ARE GROUND THE REGION AUTHORED
        // =============================================================================================

        [Test]
        public void SheRestsOnTheTruckPark()
        {
            Vector2 bay = NineMileCreekTrips.HomeBay();
            Assert.That(NineMileCreekRoads.TruckParkArea().Contains(bay), Is.True,
                $"her home bay {bay} is not inside the truck park {NineMileCreekRoads.TruckParkArea()}.");
        }

        [Test]
        public void SheStandsOnTheBuyersGravelAtTheWharfAndNotOnTheWinchApron()
        {
            Vector2 bay = NineMileCreekTrips.WharfBay();
            Assert.That(NineMileCreekRoads.ParkingArea().Contains(bay), Is.True,
                $"her wharf bay {bay} is not on the parking pad {NineMileCreekRoads.ParkingArea()}.");
            Assert.That(NineMileCreekRoads.WinchApronArea().Contains(bay), Is.False,
                "the winch apron is a working surface, not a car park — the region says so itself.");
        }

        [Test]
        public void BothBaysArePaved()
        {
            AssertPaved(NineMileCreekTrips.HomeBay(), "her home bay");
            AssertPaved(NineMileCreekTrips.WharfBay(), "her wharf bay");
        }

        // =============================================================================================
        //  2. EVERY METRE SHE COVERS — sampled off the clock, not off the nodes
        // =============================================================================================

        /// <summary>⭐ The load-bearing one. Walked through the PLAN minute by minute, and along her road at a
        /// quarter metre, so a route whose nodes are all on the road but whose middle cuts the marsh fails
        /// here.
        ///
        /// <para>H6 PR 2 closes the former court gap with the key scene's yard road to the west lot.
        /// The original court allowance and its bound remain; the current run needs neither.</para></summary>
        [Test]
        public void EveryMetreOfHerDayIsOnPavedGroundButTheCourtBeforeHerGravel()
        {
            VehicleTripPlan plan = Plan();
            int offPaving = 0;
            Vector2 firstOff = Vector2.zero;
            float firstOffHour = 0f;

            foreach (float hour in EveryMinute())
            {
                Vector2 at = plan.SampleAt(hour).MachinePosition;
                if (_paving.Paved.Contains(NineMileCreekRoads.CellOf(at)) || InTheCourt(at)) continue;
                if (offPaving++ == 0) { firstOff = at; firstOffHour = hour; }
            }

            Assert.That(offPaving, Is.Zero,
                $"{offPaving} sampled minutes stand her off the paving, the first at {firstOff} " +
                $"({firstOffHour:00.00}). Her route leaves the road, the spur, the park or the buyers' " +
                "gravel somewhere between two of its nodes.");

            float unpaved = 0f;
            Vector2[] route = NineMileCreekTrips.OutboundRoute();
            for (int i = 0; i + 1 < route.Length; i++)
            {
                float length = Vector2.Distance(route[i], route[i + 1]);
                int steps = Mathf.Max(1, Mathf.CeilToInt(length / 0.25f));
                for (int s = 0; s < steps; s++)
                {
                    Vector2 at = Vector2.Lerp(route[i], route[i + 1], (s + 0.5f) / steps);
                    if (_paving.Paved.Contains(NineMileCreekRoads.CellOf(at))) continue;
                    Assert.That(InTheCourt(at), Is.True,
                        $"her road leaves the paving at {at}, outside the court before her gravel.");
                    unpaved += length / steps;
                }
            }
            Assert.That(unpaved, Is.LessThan(CourtGapMetres),
                $"{unpaved:0.##} m of her road is unpaved court between the turning pad and her gravel.");
        }

        [Test]
        public void EveryMetreOfHerDayIsDryAtEveryTide()
        {
            VehicleTripPlan plan = Plan();
            int wet = 0;
            Vector2 firstWet = Vector2.zero;

            foreach (float hour in EveryMinute())
            {
                Vector2 at = plan.SampleAt(hour).MachinePosition;
                // Spring HIGH water, not the tide of the moment: a road a truck fords twice a month is
                // not a road, and the paving's own dry-ground rule uses the same bar.
                if (_terrain.ElevationAt(at) > NineMileCreekMainland.SpringHighWater) continue;
                if (wet++ == 0) firstWet = at;
            }

            Assert.That(wet, Is.Zero,
                $"{wet} sampled minutes stand her on ground the spring tide covers, the first at {firstWet}.");
        }

        /// <summary>
        /// ⭐ <b>"Dry ground under every wheel"</b> — the charter's own words, and a stronger claim than
        /// the origin test above makes. A truck is 6.7 × 2.8 m (the region's own published envelope), so
        /// a centre-line that is on the road can still hang a corner over the verge; her four corners are
        /// swung through her live heading at every sampled minute.
        ///
        /// <para>DRY rather than PAVED, deliberately. Paving is claimed to a way's own half-width, and a
        /// 2.8 m machine on a 2.5 m half-width carriageway has corners within it but a bay's margins are
        /// not promised to anybody — so a paved-corner claim would be asserting something the region
        /// never offered. What she must never do is put a wheel in the water.</para>
        /// </summary>
        [Test]
        public void EveryCornerOfHerIsOverDryGroundAllDay()
        {
            VehicleTripPlan plan = Plan();
            float halfLength = NineMileCreekRoads.ParkedVehicleLengthMetres * 0.5f;
            float halfWidth = NineMileCreekRoads.ParkedVehicleWidthMetres * 0.5f;

            int wet = 0;
            Vector2 firstWet = Vector2.zero;
            float firstWetHour = 0f;

            foreach (float hour in EveryMinute())
            {
                VehicleTripPose pose = plan.SampleAt(hour);
                Vector2 up = pose.MachineDirection == Vector2.zero
                    ? Vector2.up : pose.MachineDirection.normalized;
                Vector2 right = new(up.y, -up.x);

                for (int corner = 0; corner < 4; corner++)
                {
                    float x = (corner & 1) == 0 ? -halfWidth : halfWidth;
                    float y = (corner & 2) == 0 ? -halfLength : halfLength;
                    Vector2 at = pose.MachinePosition + right * x + up * y;
                    if (_terrain.ElevationAt(at) > NineMileCreekMainland.SpringHighWater) continue;
                    if (wet++ == 0) { firstWet = at; firstWetHour = hour; }
                }
            }

            Assert.That(wet, Is.Zero,
                $"{wet} corner samples put a wheel on ground the spring tide covers, the first at " +
                $"{firstWet} ({firstWetHour:00.00}). Her CENTRE is on the road there; her flank is not.");
        }

        [Test]
        public void OnTheRoadSheIsOnTheCarriageway()
        {
            VehicleTripPlan plan = Plan();
            Vector2[] road = NineMileCreekTrips.WharfRoad;

            // Only the stretch of the drive that is BETWEEN the spur join and the pull-off is a claim
            // about Wharf Road; the spur, the park, the turning pad and the gravel are their own surfaces
            // and the paving test above is what covers them.
            float alongJoin = NineMileCreekTrips.DistanceAlong(road, NineMileCreekTrips.SpurJoin());
            float alongPull = NineMileCreekTrips.DistanceAlong(road, NineMileCreekTrips.PullOff());
            float lo = Mathf.Min(alongJoin, alongPull) + 1f, hi = Mathf.Max(alongJoin, alongPull) - 1f;

            int sampled = 0, off = 0;
            float worst = 0f;
            foreach (float hour in EveryMinute())
            {
                VehicleTripPose pose = plan.SampleAt(hour);
                if (pose.Stage != VehicleTripStage.Driving) continue;

                float along = NineMileCreekTrips.DistanceAlong(road, pose.MachinePosition);
                if (along <= lo || along >= hi) continue;

                sampled++;
                float offLine = RouteFollowMath.OffCentreLineMetres(road, 0, road.Length,
                                                                    pose.MachinePosition);
                if (offLine > worst) worst = offLine;
                if (offLine > NineMileCreekRoads.CarriagewayHalfWidthMetres) off++;
            }

            Assert.That(sampled, Is.GreaterThan(0),
                "no sampled minute put her on Wharf Road between the spur and the pull-in — this test "
                + "would pass vacuously, which is worse than failing.");
            Assert.That(off, Is.Zero,
                $"{off} of {sampled} sampled minutes on Wharf Road stand her outside the carriageway "
                + $"(worst {worst:0.##} m of {NineMileCreekRoads.CarriagewayHalfWidthMetres} m).");
        }

        // =============================================================================================
        //  3. HER DRIVER
        // =============================================================================================

        [Test]
        public void HisWharfPostIsTheSpotTheCastAlreadyStandsHimOn()
        {
            Assert.That(NineMileCreekTrips.WharfPost(),
                        Is.EqualTo(NineMileCreekPeople.Named("WendellArsenault").Position),
                        "the trip must READ the buyer's spot, never recompute it — a second copy of a "
                        + "villager's position is #345 waiting to happen.");
        }

        [Test]
        public void EveryMetreHeWalksIsDryGround()
        {
            VehicleTripPlan plan = Plan();
            int wet = 0;
            Vector2 firstWet = Vector2.zero;

            foreach (float hour in EveryMinute())
            {
                VehicleTripPose pose = plan.SampleAt(hour);
                if (pose.DriverAboard) continue;              // he is in the cab; his position is hers
                if (_terrain.ElevationAt(pose.DriverPosition) > NineMileCreekMainland.SpringHighWater) continue;
                if (wet++ == 0) firstWet = pose.DriverPosition;
            }

            Assert.That(wet, Is.Zero,
                $"{wet} sampled minutes stand the buyer in water, the first at {firstWet}.");
        }

        [Test]
        public void BothOfHisWalksAreAWalkAndNotAHike()
        {
            VehicleTripPlan plan = Plan();
            float toTheDoor = plan.DriverLegs.LengthMetres[VehicleTripPlan.LegBoardAtOrigin];
            float toHisStall = plan.DriverLegs.LengthMetres[VehicleTripPlan.LegAlightAtDestination];

            Assert.That(toTheDoor, Is.GreaterThan(0.5f).And.LessThan(15f),
                $"{toTheDoor:0.#} m from his park post to her door — he is either standing in the truck "
                + "or across the yard from it.");
            Assert.That(toHisStall, Is.GreaterThan(0.5f).And.LessThan(30f),
                $"{toHisStall:0.#} m from her door to his stall — the parking pad and the stall are "
                + "supposed to be one place you walk between, not two ends of the wharf.");
        }

        [Test]
        public void HeIsNotStandingInsideHisOwnTruck()
        {
            float apart = Vector2.Distance(NineMileCreekTrips.ParkPost(), NineMileCreekTrips.HomeBay());
            Assert.That(apart, Is.GreaterThan(NineMileCreekRoads.ParkedVehicleWidthMetres * 0.5f),
                $"his park post is {apart:0.##} m from her centre — inside her own body.");
        }

        [Test]
        public void HisParkPostIsOnTheParkNotOnTheVerge()
        {
            Vector2 post = NineMileCreekTrips.ParkPost();
            Assert.That(NineMileCreekRoads.TruckParkArea().Contains(post), Is.True,
                $"his park post {post} is outside the park {NineMileCreekRoads.TruckParkArea()}.");
            AssertPaved(post, "his park post");
        }

        // =============================================================================================
        //  4. THE ROADS THEMSELVES
        // =============================================================================================

        [Test]
        public void ThePullInRunsOnTheYardRoadAndKeepsClearOfTheMarket()
        {
            Vector2[] route = { NineMileCreekTrips.PullOff(), NineMileCreekTrips.YardRoadTurn(),
                NineMileCreekTrips.LotLineUp(), NineMileCreekTrips.WharfBay() };
            for (int i = 1; i < route.Length - 1; i++)
            {
                float turn = Vector2.Angle(route[i] - route[i - 1], route[i + 1] - route[i]);
                Assert.That(turn, Is.LessThanOrEqualTo(45f + 0.001f), "the line-up corner stays within 45 degrees, allowing float round-off");
            }
            const float halfWidth = 1.24f; // the Dually's published solid box, not the park's envelope
            var def = AssetDatabase.LoadAssetAtPath<SetPieceDef>("Assets/_Project/Data/SetPieces/SetPiece_fishMarket.asset");
            var scene = AssetDatabase.LoadAssetAtPath<KeySceneDef>("Assets/_Project/Data/KeyScenes/KeyScene_nmc_wharf.asset");
            Assert.NotNull(def); Assert.NotNull(scene);
            KeyScenePiece market = scene.Pieces.Single(p => p.Id == "structure.nmc_fish_market");
            var paths = Enumerable.Range(0, def.Colliders.Length)
                .Select(c => def.ColliderAt(c, SetPieceDef.FrameForRigDir(market.Dir)).Select(p => market.At + p).ToArray()).ToArray();
            Assert.That(paths, Is.Not.Empty);
            bool Inside(Vector2 p, Vector2[] path)
            {
                bool hit = false;
                for (int i = 0, j = path.Length - 1; i < path.Length; j = i++)
                    if ((path[i].y > p.y) != (path[j].y > p.y) &&
                        p.x < (path[j].x - path[i].x) * (p.y - path[i].y) / (path[j].y - path[i].y) + path[i].x) hit = !hit;
                return hit;
            }
            float minimum = float.PositiveInfinity;
            for (int leg = 1; leg < route.Length; leg++)
            {
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(route[leg - 1], route[leg]) / 0.25f));
                for (int s = 0; s <= steps; s++)
                {
                    Vector2 at = Vector2.Lerp(route[leg - 1], route[leg], s / (float)steps);
                    AssertPaved(at, "her pull-in");
                    foreach (Vector2[] path in paths)
                    {
                        Assert.That(Inside(at, path), Is.False, $"her centre at {at} enters the market");
                        for (int i = 0; i < path.Length; i++)
                            minimum = Mathf.Min(minimum, NineMileCreekDory.DistancePointToSegment(at, path[i], path[(i + 1) % path.Length]));
                    }
                }
            }
            TestContext.WriteLine($"pull-in: minimum market clearance {minimum:0.######} m; body half width {halfWidth} m");
            Assert.That(minimum, Is.GreaterThanOrEqualTo(halfWidth), "her published body stays out of every market collider path");
        }

        [Test]
        public void EveryScheduledTripKeepsRightWithTheWholeTruckOnVehicleGround()
        {
            // Census the saved scenes, including trips added outside this region. A new run
            // must publish its road and yard geometry here before it can pass the sweep.
            int runs = 0;
            foreach (string file in Directory.EnumerateFiles("Assets/_Project/Scenes", "*.unity", SearchOption.AllDirectories))
            {
                string yaml = File.ReadAllText(file);
                const string component = "HiddenHarbours.Vehicles.ScheduledTrip";
                foreach (Match hit in Regex.Matches(yaml, Regex.Escape(component)))
                {
                    Assert.AreEqual("NineMileCreek.unity", Path.GetFileName(file), "Register the new trip's ground and bays");
                    int end = yaml.IndexOf("\n---", hit.Index, System.StringComparison.Ordinal);
                    string block = yaml.Substring(hit.Index, end < 0 ? yaml.Length - hit.Index : end - hit.Index);
                    Check("_outbound", Trips.OutboundRoute(), 1);
                    Check("_return", Trips.ReturnRoute(), -1);
                    runs++;

                    void Check(string field, Vector2[] expected, int direction)
                    {
                        var rows = Regex.Match(block, field + @":((?:\r?\n  - \{[^}]+\})+)").Groups[1].Value;
                        var line = Regex.Matches(rows, @"\{x: ([-.\d]+), y: ([-.\d]+)\}").Cast<Match>()
                            .Select(m => new Vector2(Read(m.Groups[1]), Read(m.Groups[2]))).ToArray();
                        float Read(Group g) => float.Parse(g.Value, System.Globalization.CultureInfo.InvariantCulture);
                        Assert.AreEqual(expected.Length, line.Length, field);
                        for (int i = 0; i < line.Length; i++)
                            Assert.That(line[i], Is.EqualTo(expected[i]).Using(Near), field + " " + i);
                        Sweep(line, direction);
                    }
                }
            }
            Assert.AreEqual(1, runs);
        }

        void Sweep(Vector2[] line, int direction)
        {
            var routes = NineMileCreekRoadNetwork.Load().Routes;
            var wharf = routes.Single(r => r.Id == "road.nmc_wharf_road");
            var spur = routes.Single(r => r.Id == "drive.nmc_truck_park_spur");
            var stub = new[] { Ground.WharfStubStart, Ground.WharfRoad.Last() };
            var yard = new[] { Ground.YardRoadStart, Ground.YardRoadEnd };
            float halfWidth = Roads.ParkedVehicleWidthMetres / 2, halfLength = Roads.ParkedVehicleLengthMetres / 2;
            var poles = NineMileCreekDressing.Poles();
            float Distance(Vector2 p, Vector2[] road) => RouteFollowMath.OffCentreLineMetres(road, 0, road.Length, p);
            bool OnGround(Vector2 p) =>
                Distance(p, wharf.TravelLine) <= wharf.HalfWidth ||
                Distance(p, spur.Points) <= spur.HalfWidth || Roads.TruckParkArea().Contains(p) ||
                Distance(p, stub) <= Roads.CarriagewayHalfWidthMetres ||
                Vector2.Distance(p, Ground.TurningPadCentre) <= Ground.TurningPadRadius ||
                Distance(p, yard) <= Ground.YardRoadHalfWidth || Roads.ParkingArea().Contains(p) ||
                // The short gravel apron between the yard road and the parking row.
                (p.y >= Ground.YardRoadY && p.y <= Roads.ParkingArea().yMin &&
                 p.x >= Roads.ParkingArea().xMin && p.x <= Roads.ParkingArea().xMax &&
                 _paving.Paved.Contains(Roads.CellOf(p)));

            int checkedMetres = 0;
            for (int i = 1; i < line.Length; i++)
            {
                Vector2 a = line[i - 1], b = line[i], forward = (b - a).normalized;
                Vector2 right = new Vector2(forward.y, -forward.x);
                int steps = Mathf.CeilToInt(Vector2.Distance(a, b));
                for (int k = 0; k <= steps; k++)
                {
                    var p = Vector2.Lerp(a, b, (float)k / steps);
                    if (p.x > Trips.HomeBay().x + spur.HalfWidth && p.x < Ground.WharfStubStart.x)
                    {
                        var middle = Roads.NearestPointOnRoute(wharf.TravelLine, p);
                        var along = Trips.DirectionOn(wharf.TravelLine, middle) * direction;
                        Assert.Greater(Vector2.Dot(p - middle, new Vector2(along.y, -along.x)), 0, p.ToString());
                        checkedMetres++;
                    }
                    else if (p.x >= Ground.WharfStubStart.x && p.x <= stub[1].x)
                        Assert.Greater(direction * (stub[1].y - p.y), 0, p.ToString());
                    else if (p.x >= Ground.YardRoadStart.x && p.x < Trips.YardRoadTurn().x)
                        Assert.Greater(direction * (Ground.YardRoadY - p.y), 0, p.ToString());

                    foreach (var pole in poles)
                    {
                        Vector2 d = pole.Position - p;
                        if (Mathf.Abs(Vector2.Dot(d, forward)) <= halfLength)
                            Assert.Greater(Mathf.Abs(Vector2.Dot(d, right)), halfWidth, p.ToString());
                    }
                    foreach (int side in new[] { -1, 1 })
                    for (int j = 0; j <= 14; j++)
                    {
                        float t = j / 7f - 1;
                        Body(p + right * (side * halfWidth) + forward * (t * halfLength));
                        Body(p + forward * (side * halfLength) + right * (t * halfWidth));
                    }
                    void Body(Vector2 q)
                    {
                        if (!OnGround(q)) Assert.Fail($"Body off road at {q:F3}, centre {p:F3}, heading {forward:F3}");
                        if (_terrain.ElevationAt(q) <= NineMileCreekMainland.SpringHighWater)
                            Assert.Fail($"Wet corner {q:F3} at {p:F3}");
                    }
                }
            }
            Assert.Greater(checkedMetres, 150);
        }

        [Test]
        public void RightIsRelativeToTravelAndNarrowRoadsRemainSingleTrack()
        {
            foreach (var heading in new[] { Vector2.up, Vector2.right, Vector2.down, Vector2.left })
            {
                var line = new[] { Vector2.zero, 5 * heading, 20 * heading, 40 * heading };
                var result = RoadTravel.KeepRight(line, 5.4f, 6, 2);
                var straight = RoadTravel.KeepRight(new[] { line[0], line[3] }, 5.4f, 6, 2);
                Assert.That(straight[1], Is.EqualTo(12 * heading + 1.35f * new Vector2(heading.y, -heading.x)).Using(Near));
                Assert.AreEqual(line[0], result[0]);
                Assert.AreEqual(line[3], result[3]);
                Assert.That(Vector2.Distance(line[1], result[1]), Is.InRange(.01f, 1.34f));
                Assert.That(result[2], Is.EqualTo(line[2] + 1.35f * new Vector2(heading.y, -heading.x)).Using(Near));
                CollectionAssert.AreEqual(line, RoadTravel.KeepRight(line, 4.2f, 6, 2));
            }
        }

        [Test]
        public void TheRunIsAsLongAsTheVillageIsWideRatherThanAHopOrAJourney()
        {
            float metres = NineMileCreekTrips.Length(NineMileCreekTrips.OutboundRoute());
            Assert.That(metres, Is.GreaterThan(100f).And.LessThan(400f),
                $"{metres:0.#} m from the park to the wharf. The village is ~245 m of Wharf Road, town to "
                + "turning pad; a run much shorter than that is not going anywhere and one much longer has "
                + "left the region.");
        }

        [Test]
        public void ThePullInGivesHerRoomToLineUpRatherThanTurningOffAtRightAngles()
        {
            Vector2[] road = NineMileCreekTrips.WharfRoad;
            Vector2 pullOff = NineMileCreekTrips.PullOff();
            Vector2 bay = NineMileCreekTrips.WharfBay();

            Vector2 alongRoad = NineMileCreekTrips.DirectionOn(road, pullOff);
            Vector2 intoTheBay = (bay - pullOff).normalized;
            float turn = Vector2.Angle(alongRoad, intoTheBay);

            Assert.That(turn, Is.LessThan(45f),
                $"she leaves the turning pad through a {turn:0.#}° turn. A pull-in sharper than 45° is a "
                + "truck pivoting off a road, not driving off one — see "
                + "NineMileCreekGroundPlan.TurningPadExit.");
        }

        [Test]
        public void TheRouteKeepsClearOfTheBuyersOwnStall()
        {
            var stall = new Vector2(NineMileCreekMainland.FishBuyerPos.x,
                                    NineMileCreekMainland.FishBuyerPos.y);
            VehicleTripPlan plan = Plan();

            float nearest = float.MaxValue;
            Vector2 nearestAt = Vector2.zero;
            foreach (float hour in EveryMinute())
            {
                Vector2 at = plan.SampleAt(hour).MachinePosition;
                float d = Vector2.Distance(at, stall);
                if (d < nearest) { nearest = d; nearestAt = at; }
            }

            Assert.That(nearest, Is.GreaterThan(NineMileCreekRoads.ParkedVehicleWidthMetres),
                $"she passes {nearest:0.##} m from the fish stall at {nearestAt} — closer than her own "
                + "width, so she is driving through it.");
        }

        [Test]
        public void MovingTheParkMovesTheWholeRun()
        {
            // Not by moving the constant (it is readonly and shared): by asserting that every published
            // point of the town end is DERIVED from it, which is the property that survives the walk.
            Vector2 park = NineMileCreekTrips.HomeBay();
            Assert.That(park, Is.EqualTo(new Vector2(NineMileCreekMainland.TruckParkPos.x,
                                                     NineMileCreekMainland.TruckParkPos.y)));
            Assert.That(NineMileCreekTrips.OutboundRoute()[0], Is.EqualTo(park).Using(Near));
            Assert.That(NineMileCreekTrips.ReturnRoute()[^1], Is.EqualTo(park).Using(Near));
            Assert.That(NineMileCreekTrips.SpurJoin(),
                        Is.EqualTo(NineMileCreekRoads.ParkSpurRoute()[0]).Using(Near),
                        "the trip must leave the park by the spur the region already published, not by "
                        + "a second join of its own.");
        }

        // =============================================================================================
        //  HELPERS
        // =============================================================================================

        /// <summary>Every minute of the game day, as an hour value. 1440 samples of a pure function.</summary>
        private static System.Collections.Generic.IEnumerable<float> EveryMinute()
        {
            for (int m = 0; m < 24 * 60; m++) yield return m / 60f;
        }

        /// <summary>On the yard road's line between the turning pad's exit and her gravel's west edge.</summary>
        private static bool InTheCourt(Vector2 at)
        {
            Vector2 exit = NineMileCreekGroundPlan.TurningPadExit;
            Rect gravel = NineMileCreekRoads.ParkingArea();
            return at.x >= exit.x - 0.5f && at.x <= gravel.xMin + 0.5f
                   && Mathf.Abs(at.y - NineMileCreekGroundPlan.YardRoadY) <= NineMileCreekRoads.CarriagewayHalfWidthMetres;
        }

        private void AssertPaved(Vector2 at, string what)
        {
            Assert.That(_paving.Paved.Contains(NineMileCreekRoads.CellOf(at)), Is.True,
                $"{what} at {at} is not paved — the dry-ground rule trimmed it, or nothing claims it.");
        }

        /// <summary>Vector2 equality to the millimetre — float arithmetic over a 300 m route does not
        /// come back bit-identical and a test that demanded it would be measuring the FPU.</summary>
        private static readonly System.Collections.IComparer Near = new NearComparer();

        private sealed class NearComparer : System.Collections.IComparer
        {
            public int Compare(object x, object y)
            {
                if (x is Vector2 a && y is Vector2 b) return Vector2.Distance(a, b) <= 1e-3f ? 0 : 1;
                return 1;
            }
        }
    }
}
