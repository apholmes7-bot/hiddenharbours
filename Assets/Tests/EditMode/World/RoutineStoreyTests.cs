using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.World.EditMode
{
    /// <summary>
    /// <b>People are drawn on their own storey</b> (tavern round 8, owner 2026-12-04: the keeper's flat can be
    /// visited, so the bar must not show through its floor). An occupant indoors is drawn only while the player
    /// is in the same building on the same storey; one on the stair is drawn on neither. Every station before
    /// storeys is on the ground floor, and a day made only of those plans exactly as it always has.
    /// </summary>
    public class RoutineStoreyTests
    {
        const float SecondsPerGameHour = 1800f / 24f;
        readonly List<Object> _spawned = new();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _spawned) if (o != null) Object.DestroyImmediate(o);
            _spawned.Clear();
        }

        // ---- the visibility rule ------------------------------------------------------------------

        [Test]
        public void AGroundFloorOccupant_IsDrawnWithThePlayerDownstairs_AndNotThroughTheFloorAbove()
        {
            Assert.That(RoutinePlan.IsVisible(RoutineShelter.InsideDestination, true, 0, 0), Is.True,
                        "a house's people, with the player in the same room: drawn, as before storeys");
            Assert.That(RoutinePlan.IsVisible(RoutineShelter.InsideDestination, true, 0, 1), Is.False,
                        "the bar's people are not drawn in the flat above them");
            Assert.That(RoutinePlan.IsVisible(RoutineShelter.InsideOrigin, true, 0, 1), Is.False);
            Assert.That(RoutinePlan.IsVisible(RoutineShelter.InsideDestination, false, 0, 0), Is.False,
                        "and nobody indoors is drawn with the player outside, as the cutaway already shows");
        }

        [Test]
        public void AnUpstairsOccupant_IsDrawnOnlyWithThePlayerUpstairs()
        {
            Assert.That(RoutinePlan.IsVisible(RoutineShelter.InsideDestination, true, 1, 1), Is.True);
            Assert.That(RoutinePlan.IsVisible(RoutineShelter.InsideDestination, true, 1, 0), Is.False,
                        "the keeper upstairs is not drawn in the bar");
            Assert.That(RoutinePlan.IsVisible(RoutineShelter.InsideDestination, false, 1, 1), Is.False);
        }

        [Test]
        public void SomeoneOnTheStair_IsDrawnOnNeitherStorey_AndOutdoorsTheStoreySaysNothing()
        {
            Assert.That(RoutinePlan.IsVisible(RoutineShelter.InsideDestination, true, RoutinePlan.OnTheStair, 0), Is.False);
            Assert.That(RoutinePlan.IsVisible(RoutineShelter.InsideDestination, true, RoutinePlan.OnTheStair, 1), Is.False);
            Assert.That(RoutinePlan.IsVisible(RoutineShelter.Outdoors, false, 0, 1), Is.True,
                        "people outside any interior are untouched");
            Assert.That(RoutinePlan.IsVisible(RoutineShelter.OutOfSight, true, 0, 0), Is.False);
        }

        // ---- the rig --------------------------------------------------------------------------------

        // green(0) ── house(1)
        RoutineLanes MakeLanes()
        {
            var lanes = Keep(new GameObject("lanes")).AddComponent<RoutineLanes>();
            lanes.Configure(new[] { new Vector2(0f, 0f), new Vector2(0f, 10f) },
                            new[] { RoutineLaneTree.NoParent, 0 }, new[] { "green", "house" },
                            new int[2], new int[2], System.Array.Empty<Vector2>());
            Assert.That(lanes.Validate(), Is.Empty);
            return lanes;
        }

        BuildingInterior MakeHouse(Vector2 centre)
        {
            var go = Keep(new GameObject("house"));
            go.transform.position = centre;
            var interior = go.AddComponent<BuildingInterior>();
            interior.Configure(shell: null, room: null, props: null, widthMetres: 6.4f, lengthMetres: 7.6f,
                               facing: 0, facings: 8, groundDepthScale: 0.6427876f,
                               wallThicknessMetres: 0.3f, doorwayWidthMetres: 1.4f);
            return interior;
        }

        static readonly Vector2 HouseCentre = new Vector2(0f, 14f);
        static readonly Vector2 Foot = HouseCentre + new Vector2(2f, -0.5f);
        static readonly Vector2 Head = HouseCentre + new Vector2(2f, 3.0f);   // the storey drawn 2.4 up, plus the run
        static readonly Vector2 Bed = HouseCentre + new Vector2(-1.5f, 2.6f);

        RoutineStations MakeStations(BuildingInterior house)
        {
            var stations = Keep(new GameObject("stations")).AddComponent<RoutineStations>();
            stations.Configure(new[]
            {
                new RoutineStationEntry { Id = "s.green", Position = Vector2.zero, LaneNodeName = "green" },
                new RoutineStationEntry
                {
                    Id = "s.kitchen", Position = HouseCentre + new Vector2(-1f, 0.5f), Interior = house,
                    LaneNodeName = "house",
                },
                new RoutineStationEntry
                {
                    Id = "s.bed", Position = Bed, Interior = house, LaneNodeName = "house", Storey = 1,
                    StairApproach = new[] { HouseCentre + new Vector2(1f, 0f), Foot }, StairHead = Head,
                },
            });
            return stations;
        }

        RoutinePlan Plan(params (float hour, string station)[] blocks)
        {
            BuildingInterior house = MakeHouse(HouseCentre);
            var routine = Keep(ScriptableObject.CreateInstance<RoutineDef>());
            routine.Id = "routine.storey_test";
            routine.WalkSpeedMetresPerSecond = 1f;
            routine.ScheduleJitterMinutes = 0f;
            var entries = new RoutineEntry[blocks.Length];
            for (int i = 0; i < blocks.Length; i++)
                entries[i] = new RoutineEntry { StartHour = blocks[i].hour, StationId = blocks[i].station };
            routine.Entries = entries;
            RoutinePlan plan = RoutinePlanner.Build(routine, MakeStations(house), MakeLanes(), 7, out _, out string problem);
            Assert.That(plan, Is.Not.Null, problem);
            return plan;
        }

        RoutinePose At(RoutinePlan plan, int block, float metres) =>
            plan.SampleAt(plan.DepartureHours[block] +
                          RoutineSchedule.TravelHours(metres, plan.WalkSpeedMetresPerSecond, SecondsPerGameHour),
                          SecondsPerGameHour);

        // ---- the defaults: every house keeps working ----------------------------------------------------

        [Test]
        public void EveryStationIsOnTheGroundFloorByDefault_AndADayOfThemHasNoStoreys()
        {
            var unset = new RoutineStationEntry();
            Assert.That(unset.Storey, Is.EqualTo(0));
            Assert.That(unset.Upstairs, Is.False);

            RoutinePlan plan = Plan((8f, "s.green"), (10f, "s.kitchen"));
            Assert.That(plan.HasStoreys, Is.False, "a ground-floor day plans as it always has");
            for (int minute = 0; minute < 1440; minute += 3)
                Assert.That(plan.SampleAt(minute / 60f, SecondsPerGameHour).Storey, Is.EqualTo(0));
        }

        // ---- going up ---------------------------------------------------------------------------------

        [Test]
        public void WalkingHomeToBedUpstairs_IsOutdoorsThenTheGroundFloorThenTheStairThenUpstairs()
        {
            RoutinePlan plan = Plan((8f, "s.green"), (22f, "s.bed"));
            Assert.That(plan.HasStoreys, Is.True);
            const int up = 1;
            float door = plan.EnterAtMetres[up], length = plan.RouteLengthMetres[up];
            float toFoot = Vector2.Distance(HouseCentre + new Vector2(1f, 0f), Foot);
            float stair = Vector2.Distance(Foot, Head), toBed = Vector2.Distance(Head, Bed);
            float footAt = length - toBed - stair, headAt = length - toBed;
            Assert.That(door, Is.LessThan(footAt - toFoot + 0.01f), "the door comes before the way to the stair");

            Assert.That(At(plan, up, door - 0.2f).Shelter, Is.EqualTo(RoutineShelter.Outdoors));
            RoutinePose inside = At(plan, up, door + 0.2f);
            Assert.That(inside.Shelter, Is.EqualTo(RoutineShelter.InsideDestination));
            Assert.That(inside.Storey, Is.EqualTo(0), "in at the door on the ground floor");
            Assert.That(At(plan, up, footAt + stair * 0.5f).Storey, Is.EqualTo(RoutinePlan.OnTheStair),
                        "on the stair: drawn on neither floor");
            Assert.That(At(plan, up, headAt + 0.2f).Storey, Is.EqualTo(1), "past the head: upstairs");

            RoutinePose inBed = plan.SampleAt(23.5f, SecondsPerGameHour);
            Assert.That(inBed.Walking, Is.False);
            Assert.That(inBed.Storey, Is.EqualTo(1));
            Assert.That(Vector2.Distance(inBed.Position, Bed), Is.LessThan(1e-3f));
        }

        [Test]
        public void ComingDownInTheMorning_IsUpstairsThenTheStairThenTheGroundFloorThenOut()
        {
            RoutinePlan plan = Plan((8f, "s.green"), (22f, "s.bed"));
            const int down = 0;   // the block that sets out from the bed
            float toHead = Vector2.Distance(Bed, Head), stair = Vector2.Distance(Head, Foot);
            Assert.That(At(plan, down, toHead * 0.5f).Storey, Is.EqualTo(1));
            Assert.That(At(plan, down, toHead + stair * 0.5f).Storey, Is.EqualTo(RoutinePlan.OnTheStair));
            RoutinePose below = At(plan, down, toHead + stair + 0.2f);
            Assert.That(below.Shelter, Is.EqualTo(RoutineShelter.InsideOrigin));
            Assert.That(below.Storey, Is.EqualTo(0));
            Assert.That(At(plan, down, plan.ExitAtMetres[down] + 0.2f).Shelter, Is.EqualTo(RoutineShelter.Outdoors));
        }

        [Test]
        public void UpFromTheKitchen_TheWalkStaysInTheHouse_AndTakesTheStair()
        {
            RoutinePlan plan = Plan((8f, "s.kitchen"), (22f, "s.bed"));
            const int up = 1;
            Assert.That(plan.EnterAtMetres[up], Is.EqualTo(0f), "inside the house the whole way");
            int start = plan.RouteStart[up], count = plan.RouteCount[up];
            for (int k = start; k < start + count; k++)
                Assert.That(plan.Waypoints[k].y, Is.GreaterThan(10.5f), "never out to the lane in front of the house");
            Assert.That(At(plan, up, 0.1f).Storey, Is.EqualTo(0));
            Assert.That(plan.SampleAt(23f, SecondsPerGameHour).Storey, Is.EqualTo(1));
            Assert.That(plan.SampleAt(9f, SecondsPerGameHour).Storey, Is.EqualTo(0), "and back down to the kitchen");
        }

        [Test]
        public void TheStoreyIsAPureFunctionOfTheClock()
        {
            RoutinePlan a = Plan((8f, "s.green"), (22f, "s.bed"));
            RoutinePlan b = Plan((8f, "s.green"), (22f, "s.bed"));
            for (int minute = 0; minute < 1440; minute += 2)
                Assert.That(a.SampleAt(minute / 60f, SecondsPerGameHour),
                            Is.EqualTo(b.SampleAt(minute / 60f, SecondsPerGameHour)));
        }

        T Keep<T>(T o) where T : Object { _spawned.Add(o); return o; }
    }
}
