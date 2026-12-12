using System.Collections.Generic;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The tavern at seven means AT seven, by the aisle</b> (promo clip 2). Two opt-in planner rules: an
    /// arrive-by block (<see cref="RoutineEntry.ArriveByStartHour"/>) sets off early by the walk it lays, never
    /// before the block before has been reached; and a ground-floor indoor station with an
    /// <see cref="RoutineStationEntry.InsideWay"/> is walked to by it from the door, and back out by it. A day
    /// with neither plans exactly as before.
    /// </summary>
    public class RoutineArriveByAndAisleTests
    {
        const float Walk = 1f, CatchUp = 2f;
        static float SecondsPerGameHour => GameConfig.DefaultSecondsPerDay / RoutineSchedule.HoursPerDay;
        static readonly Vector2 HouseCentre = new Vector2(0f, 14f);

        readonly List<Object> _spawned = new List<Object>();
        T Keep<T>(T o) where T : Object { _spawned.Add(o); return o; }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _spawned) if (o != null) Object.DestroyImmediate(o);
            _spawned.Clear();
        }

        // green(0) ── house(1), and far(2) a long walk west of the green
        RoutineLanes MakeLanes()
        {
            var lanes = Keep(new GameObject("lanes")).AddComponent<RoutineLanes>();
            lanes.Configure(new[] { new Vector2(0f, 0f), new Vector2(0f, 10f), new Vector2(-200f, 0f) },
                            new[] { RoutineLaneTree.NoParent, 0, 0 }, new[] { "green", "house", "far" },
                            new int[3], new int[3], System.Array.Empty<Vector2>());
            Assert.That(lanes.Validate(), Is.Empty);
            return lanes;
        }

        BuildingInterior MakeHouse()
        {
            var go = Keep(new GameObject("house"));
            go.transform.position = HouseCentre;
            var interior = go.AddComponent<BuildingInterior>();
            interior.Configure(shell: null, room: null, props: null, widthMetres: 6.4f, lengthMetres: 7.6f,
                               facing: 0, facings: 8, groundDepthScale: 0.6427876f,
                               wallThicknessMetres: 0.3f, doorwayWidthMetres: 1.4f);
            return interior;
        }

        static RoutineStop Stop(float hour, RoutineStationEntry station, bool arriveBy = false) =>
            new RoutineStop
            {
                DepartureHour = hour, Station = station, Activity = RoutineActivity.Recreation, Interruptible = true,
                ArriveBy = arriveBy,
            };

        static RoutineStationEntry Outdoor(string id, Vector2 at, string node) =>
            new RoutineStationEntry { Id = id, Position = at, LaneNodeName = node };

        RoutinePlan Plan(RoutineLanes lanes, params RoutineStop[] stops)
        {
            RoutinePlan plan = RoutinePlanner.BuildFromStops("routine.arrive_by_test", stops, lanes, Walk, CatchUp,
                                                             out _, out string problem, SecondsPerGameHour);
            Assert.That(plan, Is.Not.Null, problem);
            return plan;
        }

        // ---- arrive by ------------------------------------------------------------------------------

        [Test]
        public void ArriveByDeparture_IsTheHourLessTheWalk_ClampedToTheBlockBefore()
        {
            float perHour = SecondsPerGameHour;
            float walkHours = RoutineSchedule.TravelHours(150f, Walk, perHour);
            Assert.That(RoutinePlanner.ArriveByDeparture(19f, 150f, Walk, perHour, 10f),
                        Is.EqualTo(19f - walkHours).Within(1e-4f));
            Assert.That(RoutinePlanner.ArriveByDeparture(19f, 150f, Walk, perHour, 18.9f), Is.EqualTo(18.9f).Within(1e-5f),
                        "never before the block before has been reached");
            Assert.That(RoutinePlanner.ArriveByDeparture(19f, 0f, Walk, perHour, 10f), Is.EqualTo(19f).Within(1e-5f));
            Assert.That(RoutinePlanner.ArriveByDeparture(19f, 150f, Walk, perHour, 20f), Is.EqualTo(19f).Within(1e-5f),
                        "and never later than the hour itself");
        }

        [Test]
        public void AnArriveByBlock_ReachesItsStationOnItsHour_FromAFarPlace()
        {
            RoutineLanes lanes = MakeLanes();
            RoutineStationEntry far = Outdoor("s.far", new Vector2(-200f, 0f), "far");
            RoutineStationEntry green = Outdoor("s.green", Vector2.zero, "green");
            RoutinePlan plan = Plan(lanes, Stop(6f, far), Stop(19f, green, arriveBy: true), Stop(23f, far));

            float walk = RoutineSchedule.TravelHours(plan.RouteLengthMetres[1], Walk, SecondsPerGameHour);
            Assert.That(plan.DepartureHours[1] + walk, Is.EqualTo(19f).Within(1e-3f), "arrives on the hour");
            RoutinePose at = plan.SampleAt(19.001f, SecondsPerGameHour);
            Assert.That(at.Walking, Is.False, "standing there at the hour, not still on the road");
            Assert.That(Vector2.Distance(at.Position, Vector2.zero), Is.LessThan(0.05f));
            RoutinePose before = plan.SampleAt(19f - walk * 0.5f, SecondsPerGameHour);
            Assert.That(before.Walking, Is.True, "on the road half the walk before");
        }

        [Test]
        public void AnArriveByBlock_ToADoor_IsAtTheDoorOnTheHour()
        {
            RoutineLanes lanes = MakeLanes();
            BuildingInterior house = MakeHouse();
            RoutineStationEntry far = Outdoor("s.far", new Vector2(-200f, 0f), "far");
            var seat = new RoutineStationEntry
            {
                Id = "s.seat", Position = HouseCentre + new Vector2(1.5f, 1.5f), Interior = house, LaneNodeName = "house",
            };
            RoutinePlan plan = Plan(lanes, Stop(6f, far), Stop(19f, seat, arriveBy: true), Stop(23f, far));
            float toDoor = RoutineSchedule.TravelHours(plan.EnterAtMetres[1], Walk, SecondsPerGameHour);
            Assert.That(plan.DepartureHours[1] + toDoor, Is.EqualTo(19f).Within(1e-3f), "through the door on the hour");
        }

        [Test]
        public void WithoutTheFlag_TheHourIsStillTheDeparture()
        {
            RoutineLanes lanes = MakeLanes();
            RoutineStationEntry far = Outdoor("s.far", new Vector2(-200f, 0f), "far");
            RoutineStationEntry green = Outdoor("s.green", Vector2.zero, "green");
            RoutinePlan plan = Plan(lanes, Stop(6f, far), Stop(19f, green), Stop(23f, far));
            Assert.That(plan.DepartureHours[1], Is.EqualTo(19f).Within(1e-6f));
        }

        [Test]
        public void AnArriveByBlock_NeverLeavesBeforeTheBlockBeforeHasArrived()
        {
            RoutineLanes lanes = MakeLanes();
            RoutineStationEntry far = Outdoor("s.far", new Vector2(-200f, 0f), "far");
            RoutineStationEntry green = Outdoor("s.green", Vector2.zero, "green");
            // 19:00 at the far end, 19:30 on the green: the walk is longer than the half hour.
            RoutinePlan plan = Plan(lanes, Stop(6f, green), Stop(19f, far), Stop(19.5f, green, arriveBy: true));
            float reachedFar = plan.DepartureHours[1] + RoutineSchedule.TravelHours(plan.RouteLengthMetres[1], Walk, SecondsPerGameHour);
            Assert.That(plan.DepartureHours[2], Is.EqualTo(Mathf.Min(reachedFar, 19.5f)).Within(1e-4f));
            Assert.That(plan.DepartureHours[2], Is.GreaterThanOrEqualTo(plan.DepartureHours[1]));
        }

        // ---- the aisle ----------------------------------------------------------------------------

        [Test]
        public void AnIndoorSeat_IsWalkedToByItsInsideWay_AndLeftByItBackwards()
        {
            RoutineLanes lanes = MakeLanes();
            BuildingInterior house = MakeHouse();
            Vector2 door = house.DoorWorld;
            Vector2 seatAt = HouseCentre + new Vector2(2f, 2f);
            Vector2[] way = { HouseCentre + new Vector2(0f, 0.5f), HouseCentre + new Vector2(2f, 0.5f) };
            var seat = new RoutineStationEntry
            {
                Id = "s.seat", Position = seatAt, Interior = house, LaneNodeName = "house", InsideWay = way,
            };
            RoutineStationEntry green = Outdoor("s.green", Vector2.zero, "green");
            RoutinePlan plan = Plan(lanes, Stop(8f, green), Stop(19f, seat), Stop(22f, green));

            var into = Slice(plan, 1);
            int d = into.IndexOf(door);
            Assert.That(d, Is.GreaterThanOrEqualTo(0), "the way in goes through the door");
            Assert.That(into.GetRange(d + 1, 3), Is.EqualTo(new List<Vector2> { way[0], way[1], seatAt }),
                        "door, then the aisle in order, then the seat");
            Assert.That(plan.EnterAtMetres[1], Is.EqualTo(PathLength(into, d)).Within(1e-3f),
                        "inside from the door, measured along the laid way");

            var outOf = Slice(plan, 2);
            Assert.That(outOf.GetRange(0, 4), Is.EqualTo(new List<Vector2> { seatAt, way[1], way[0], door }),
                        "out by the same aisle, backwards, to the door");
            Assert.That(plan.ExitAtMetres[2], Is.EqualTo(PathLength(outOf, 3)).Within(1e-3f));
        }

        [Test]
        public void AnIndoorSeatWithNoInsideWay_IsWalkedStraightFromTheDoor_AsBefore()
        {
            RoutineLanes lanes = MakeLanes();
            BuildingInterior house = MakeHouse();
            Vector2 seatAt = HouseCentre + new Vector2(2f, 2f);
            var seat = new RoutineStationEntry { Id = "s.seat", Position = seatAt, Interior = house, LaneNodeName = "house" };
            RoutinePlan plan = Plan(lanes, Stop(8f, Outdoor("s.green", Vector2.zero, "green")), Stop(19f, seat),
                                    Stop(22f, Outdoor("s.green", Vector2.zero, "green")));
            var into = Slice(plan, 1);
            Assert.That(into[into.Count - 2], Is.EqualTo(house.DoorWorld));
            Assert.That(plan.EnterAtMetres[1],
                        Is.EqualTo(plan.RouteLengthMetres[1] - Vector2.Distance(house.DoorWorld, seatAt)).Within(1e-3f));
        }

        static List<Vector2> Slice(RoutinePlan plan, int block)
        {
            var list = new List<Vector2>();
            for (int k = 0; k < plan.RouteCount[block]; k++) list.Add(plan.Waypoints[plan.RouteStart[block] + k]);
            return list;
        }

        static float PathLength(List<Vector2> points, int upTo)
        {
            float sum = 0f;
            for (int k = 1; k <= upTo; k++) sum += Vector2.Distance(points[k - 1], points[k]);
            return sum;
        }
    }
}
