using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The tavern keeper tends the kitchen stove.</b> While the bar is open he goes now and then through the
    /// staff door behind the bar to the stove (the room kit's own Stove, stood on the backroom's back wall), works
    /// at it with his cloth, and comes back behind the bar. When he goes is his routine's data; where he is at an
    /// hour is a function of the clock (the same hour gives the same answer); the walk there runs along behind the
    /// counter and through the doorway, never out into the room or out of the house; and the stove stands in nobody's
    /// way: every place on the ground floor a person could reach without it, they still reach with it.
    /// </summary>
    public class TavernStoveTests
    {
        const string ActivityFolder = "Assets/_Project/Data/NPCs/Activities";
        const string StoveActivityPath = ActivityFolder + "/StoveKeeperActivity.asset";
        const string KeeperSkinPath = "Assets/_Project/Data/Characters/SkinNext/hubert_rig13.asset";

        static RoutineDef Hubert() => StPetersRoutines.LoadRoutines().Single(r => r.Id == "routine.hubert_gaudet");

        static TavernDef Def()
        {
            var def = AssetDatabase.LoadAssetAtPath<TavernDef>(StPetersTavern.DefPath);
            Assert.That(def, Is.Not.Null, StPetersTavern.DefPath);
            return def;
        }

        static string HubertAt(float hour)
        {
            RoutineDef r = Hubert();
            return r.Entries[RoutineSchedule.BlockIndexAt(hour, r.Entries.Select(e => e.StartHour).ToArray())].StationId;
        }

        // ---- when he goes --------------------------------------------------------------------------

        [Test]
        public void HeGoesToTheStove_OnlyWhileTheBarIsOpen_AndComesBackToTheBarEachTime()
        {
            RoutineDef r = Hubert();
            TavernDef def = Def();
            float jitter = r.ScheduleJitterMinutes / 60f;
            var turns = Enumerable.Range(0, r.Entries.Length)
                                  .Where(i => r.Entries[i].StationId == StPetersRoutines.StationTavernStove).ToList();
            Assert.That(turns, Is.Not.Empty, "he tends the stove some time in the day");
            foreach (int i in turns)
            {
                RoutineEntry e = r.Entries[i];
                Assert.That(e.StartHour - jitter, Is.GreaterThanOrEqualTo(def.OpensHour), $"{e.StartHour}: not before it opens");
                RoutineEntry next = r.Entries[(i + 1) % r.Entries.Length];
                Assert.That(next.StationId, Is.EqualTo(StPetersRoutines.StationTavernKeeper), $"{e.StartHour}: back to the bar after");
                Assert.That(next.StartHour + jitter, Is.LessThan(def.ClosesHour), $"{e.StartHour}: back before it shuts");
                Assert.That(e.Activity, Is.EqualTo(RoutineActivity.Work));
                Assert.That(e.Doing, Is.InstanceOf<NpcBarKeeperActivityDef>(), "his work at the stove is a keeper's round");
                Assert.That(e.Doing.Id, Is.EqualTo("npc_activity.tavern_keeper_stove"));
            }
            Assert.That(r.Entries.Any(e => e.StationId == "station.st_peters.tavern_hearth"), Is.False, "the hearth is retired");
        }

        [TestCase(13.2f, StPetersRoutines.StationTavernStove)]
        [TestCase(13.6f, StPetersRoutines.StationTavernKeeper)]
        [TestCase(18.45f, StPetersRoutines.StationTavernStove)]
        [TestCase(21f, StPetersRoutines.StationTavernKeeper)]
        [TestCase(22.7f, StPetersRoutines.StationTavernStove)]
        [TestCase(23.5f, StPetersRoutines.StationTavernKeeper)]
        public void WhereTheKeeperIs_ByTheHour(float hour, string station) =>
            Assert.That(HubertAt(hour), Is.EqualTo(station));

        // ---- the stove and its station ---------------------------------------------------------------

        [Test]
        public void TheStove_StandsOnTheBackroomsBackWall_ThroughTheStaffDoor_InNobodysWay()
        {
            Assert.That(StPetersTavern.CheckTheStove(), Does.StartWith("the stove at"));
            (Vector2 min, Vector2 max) = StPetersTavern.StoveBox;
            Assert.That(max.y, Is.EqualTo(StPetersTavernKit.BackWallFootY).Within(1e-4f), "its back on the back wall's foot");
            Assert.That(min.x, Is.GreaterThan(StPetersTavern.Rooms.PartitionX1), "through the staff door, in the backroom");
            float doorway = StPetersTavernKit.GapToBox(StPetersTavern.PartitionDoorwayOffset, min, max);
            Assert.That(doorway, Is.GreaterThanOrEqualTo(StPetersTavernKit.WalkerPassMetres * 0.5f), "the doorway stays open");
            Assert.That(StPetersTavern.BarStove.Kind, Is.EqualTo(RoomFixturePlan.Kind.Stove), "the room kit's own stove");
            Assert.That(StPetersTavern.BarStove.Id, Is.Not.EqualTo(StPetersTavern.FlatFixtures
                .Single(r => r.Kind == RoomFixturePlan.Kind.Stove).Id), "its interact id is not the flat stove's");
        }

        [Test]
        public void TheStoveStandsInThePrefab_WhereTheStepPutsIt()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavern.PrefabPath);
            Assert.That(prefab, Is.Not.Null);
            Transform ground = prefab.transform.Find(BuildingInteriorStander.PropsChildName);
            Transform stove = ground.Cast<Transform>().Single(t => t.name == StPetersTavern.StoveName);
            Assert.That(Vector2.Distance(stove.localPosition, StPetersTavern.StoveOffset), Is.LessThan(1e-3f));
            Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(stove.gameObject),
                        Is.EqualTo(InteriorFixturePlacement.PrefabFor(RoomFixturePlan.Kind.Stove)), "the stove retains its interaction prefab");
            foreach (string name in new[] { "kitchen range", "kettle", "chowder pot", "kitchen stores", "prep counter" })
            {
                var piece = ground.Find(name);
                Assert.IsNotNull(piece, name);
                Assert.IsNotNull(piece.GetComponent<SpriteRenderer>().sprite, name);
            }
            Assert.IsTrue(ground.Find("kitchen range/oven glow").GetComponent<SceneLight>().Indoor);
            Assert.IsNotNull(ground.Find("chowder pot").GetComponent<ChimneySmoke>());
            Assert.IsFalse(ground.Find("workbench").GetComponent<SpriteRenderer>().enabled);
            Assert.IsFalse(ground.Find("tool shelf").GetComponent<SpriteRenderer>().enabled);
            Transform shelf = ground.Cast<Transform>().Single(t => t.name == "tool shelf");
            Assert.That(Vector2.Distance(shelf.localPosition, StPetersTavern.ToolShelfOffset), Is.LessThan(1e-4f),
                        "the tool shelf stands where the placement pass put it, in the south-east corner clear of the stove");
            Assert.DoesNotThrow(() => StPetersTavern.CheckTheShelf());
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                var bi = go.GetComponent<BuildingInterior>();
                Assert.That(StPetersTavern.StandTheStove(go.transform.Find(BuildingInteriorStander.PropsChildName), bi, apply: false),
                            Is.EqualTo(StPetersTavern.StoveChange.Unchanged), "a second stand finds nothing to do");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheStoveStation_StandsBeforeTheStove_FacingIt()
        {
            StPetersTavern.Seat stove = StPetersTavern.Posts.Single(p => p.Id == StPetersRoutines.StationTavernStove);
            Assert.That(stove.Level, Is.EqualTo(0), "the ground floor's stove");
            Assert.That(stove.Heading, Is.EqualTo(0f), "facing the stove on the north wall");
            (Vector2 min, Vector2 max) = StPetersTavern.StoveBox;
            Assert.That(stove.Offset.x, Is.InRange(min.x, max.x), "in front of it, not beside it");
            Assert.That(min.y - stove.Offset.y, Is.EqualTo(StPetersTavernKit.WalkerPassMetres * 0.5f).Within(1e-5f),
                        "his feet clear it by half a walker's pass, and no more");
            Assert.That(StPetersRoutines.TavernStationIds, Contains.Item(stove.Id));
            Assert.That(StPetersRoutines.AllStationIds, Contains.Item(stove.Id));
            Assert.That(StPetersRoutines.TavernSeatIds, Has.No.Member(stove.Id), "it is the keeper's, not a customer's seat");
        }

        [Test]
        public void TheStovesWay_GoesThroughHisPlaceBehindTheBar()
        {
            StPetersTavern.Seat post = StPetersTavern.Posts.Single(p => p.Id == StPetersRoutines.StationTavernKeeper);
            StPetersTavern.Seat stove = StPetersTavern.Posts.Single(p => p.Id == StPetersRoutines.StationTavernStove);
            Vector2[] his = StPetersTavern.InsideWayOffsets(post), to = StPetersTavern.InsideWayOffsets(stove);
            Assert.That(RoutinePlanner.SharedStart(his, to), Is.EqualTo(his.Length), "the stove's way begins as his does");
            Assert.That(to[his.Length], Is.EqualTo(post.Offset), "and runs on through the place he stands");
            StPetersTavern.Piece counter = StPetersTavern.Furniture.Single(p => p.Name == "bar counter");
            float counterWest = counter.Offset.x - counter.Sheet.FootW * 0.5f;
            Assert.That(counterWest - his[0].x, Is.GreaterThanOrEqualTo(StPetersTavernKit.WalkerPassMetres * 0.5f - 1e-5f),
                        "his way clears the counter's west end");
        }

        // ---- the walk grid ----------------------------------------------------------------------------

        const float Cell = 0.05f;

        /// <summary>The ground floor's solid boxes as the furniture lists stand them (offsets from the ground
        /// centre): the tavern's own solid pieces, the kit's, the stair's run, the hearth's breast, the partition
        /// less its doorway; and, when asked, the stove.</summary>
        static List<(Vector2 min, Vector2 max)> Solids(bool withStove)
        {
            float k = SpriteLightMath.GroundDepthScale;
            var boxes = new List<(Vector2, Vector2)>();
            foreach (StPetersTavern.Piece own in StPetersTavern.Furniture)
            {
                if (!own.Solid || own.Level != 0) continue;
                bool across = own.Facing % 4 == 0;
                Vector2 half = new Vector2(across ? own.Sheet.FootW : own.Sheet.FootD, (across ? own.Sheet.FootD : own.Sheet.FootW) * k) * 0.5f;
                boxes.Add((own.Offset - half, own.Offset + half));
            }
            foreach (StPetersTavernKit.Stood kit in StPetersTavernKit.Plan(new StPetersTavernKit.EditorKitAssets(), Vector2.zero))
                if (kit.Piece.Level == 0 && kit.Walls.Count > 0) boxes.Add((kit.FootMin, kit.FootMax));
            boxes.Add((new Vector2(StPetersTavern.Rooms.StairX0, StPetersTavern.Rooms.StairY0),
                       new Vector2(StPetersTavern.Rooms.StairX1, StPetersTavern.Rooms.StairY1)));
            float inside = StPetersTavern.Rooms.OuterHalfWidth - StPetersTavern.Rooms.WallThickness;
            boxes.Add((new Vector2(-inside, -0.85f * k), new Vector2(-inside + 0.7f, 0.85f * k)));   // the hearth's breast
            boxes.Add((new Vector2(StPetersTavern.Rooms.PartitionX0, -StPetersTavern.Rooms.OuterHalfDepth),
                       new Vector2(StPetersTavern.Rooms.PartitionX1, StPetersTavern.Rooms.PartitionDoorY0)));
            if (withStove) boxes.Add(StPetersTavern.StoveBox);
            return boxes;
        }

        /// <summary>Every cell a walker's feet (the player's foot circle) can stand on, reached from inside the street
        /// door without passing through anything.</summary>
        static HashSet<Vector2Int> Reach(bool withStove)
        {
            float rad = StPetersTavernKit.WalkerFootRadiusMetres;
            float inside = StPetersTavern.Rooms.OuterHalfWidth - StPetersTavern.Rooms.WallThickness;
            float y0 = -StPetersTavern.Rooms.OuterHalfDepth, y1 = StPetersTavernKit.BackWallFootY;
            List<(Vector2 min, Vector2 max)> solids = Solids(withStove);
            bool Free(Vector2Int c)
            {
                Vector2 p = new Vector2(c.x * Cell, c.y * Cell);
                if (p.x < -inside + rad || p.x > inside - rad || p.y < y0 + rad || p.y > y1 - rad) return false;
                foreach ((Vector2 min, Vector2 max) in solids)
                    if (StPetersTavernKit.GapToBox(p, min, max) < rad) return false;
                return true;
            }
            var start = new Vector2Int(0, Mathf.RoundToInt((y0 + rad + Cell) / Cell));
            Assert.That(Free(start), Is.True, "the street door is open");
            var seen = new HashSet<Vector2Int> { start };
            var todo = new Queue<Vector2Int>();
            todo.Enqueue(start);
            var steps = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            while (todo.Count > 0)
            {
                Vector2Int c = todo.Dequeue();
                foreach (Vector2Int s in steps)
                {
                    Vector2Int n = c + s;
                    if (seen.Contains(n) || !Free(n)) continue;
                    seen.Add(n);
                    todo.Enqueue(n);
                }
            }
            return seen;
        }

        static bool Reaches(HashSet<Vector2Int> reach, Vector2 at, float within)
        {
            int r = Mathf.CeilToInt(within / Cell);
            var c = new Vector2Int(Mathf.RoundToInt(at.x / Cell), Mathf.RoundToInt(at.y / Cell));
            for (int dx = -r; dx <= r; dx++)
                for (int dy = -r; dy <= r; dy++)
                    if (dx * dx + dy * dy <= r * r && reach.Contains(c + new Vector2Int(dx, dy))) return true;
            return false;
        }

        [Test]
        public void TheWalkGrid_EveryPlaceReachedWithoutTheStove_IsStillReachedWithIt()
        {
            HashSet<Vector2Int> without = Reach(false), with = Reach(true);
            const float Near = 0.15f;
            var lost = new List<string>();
            foreach (var (what, at, level) in StPetersTavernKit.StandingPoints())
            {
                if (level != 0) continue;
                if (Reaches(without, at, Near) && !Reaches(with, at, Near)) lost.Add(what);
            }
            Assert.That(lost, Is.Empty, "the stove cuts these off");
            foreach (string id in new[] { StPetersRoutines.StationTavernStove, StPetersRoutines.StationTavernKeeper, StPetersRoutines.StationHomeTavern })
            {
                Vector2 at = StPetersTavern.AllStations.Single(s => s.Id == id).Offset;
                Assert.That(Reaches(with, at, Near), Is.True, id + " is reached on foot");
            }
            Assert.That(Reaches(with, StPetersTavern.PartitionDoorwayOffset, Near), Is.True, "the staff doorway");
        }

        // ---- the walk and the clock ------------------------------------------------------------------

        /// <summary>His day's blocks in his own house, planned over the tavern stood at its site, its rows as the
        /// scene step writes them (with the ways across the room).</summary>
        static RoutinePlan PlanHisHouseDay(List<Object> spawned, out List<TavernStationRow> rows, out BuildingInterior bi,
                                          float jitterMinutes, int dayIndex)
        {
            var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavern.PrefabPath));
            spawned.Add(go);
            go.transform.position = StPetersTavern.Site;
            bi = go.GetComponent<BuildingInterior>();
            BuildingInterior interior = bi;
            rows = StPetersTavern.Rows(StPetersTavern.Site, StPetersTavern.StairFactsOf(bi, StPetersTavern.Site));

            var stationsGo = new GameObject("stations");
            spawned.Add(stationsGo);
            var stations = stationsGo.AddComponent<RoutineStations>();
            stations.Configure(rows.Select(r => new RoutineStationEntry
            {
                Id = r.Id, Position = r.Position, StandHeadingDegrees = r.Heading, Interior = interior, LaneNodeName = "tavern",
                Storey = r.Storey, StairApproach = r.StairApproach, StairHead = r.StairHead, InsideWay = r.InsideWay,
            }).ToArray());
            var lanesGo = new GameObject("lanes");
            spawned.Add(lanesGo);
            var lanes = lanesGo.AddComponent<RoutineLanes>();
            lanes.Configure(new[] { StPetersTavern.Dooryard + Vector2.down * 6f, StPetersTavern.Dooryard },
                            new[] { RoutineLaneTree.NoParent, 0 }, new[] { "green", "tavern" },
                            new int[2], new int[2], System.Array.Empty<Vector2>());

            RoutineDef real = Hubert();
            var day = ScriptableObject.CreateInstance<RoutineDef>();
            spawned.Add(day);
            day.Id = real.Id;
            day.WalkSpeedMetresPerSecond = real.WalkSpeedMetresPerSecond;
            day.ScheduleJitterMinutes = jitterMinutes;
            day.Entries = real.Entries.Where(e => System.Array.IndexOf(StPetersRoutines.TavernStationIds, e.StationId) >= 0).ToArray();
            RoutinePlan plan = RoutinePlanner.Build(day, stations, lanes, dayIndex, out _, out string problem);
            Assert.That(plan, Is.Not.Null, problem);
            return plan;
        }

        static float SecondsPerGameHour => GameConfig.DefaultSecondsPerDay / RoutineSchedule.HoursPerDay;

        [Test]
        public void TheWalkToTheStoveAndBack_RunsBehindTheCounterAndThroughTheStaffDoor()
        {
            var spawned = new List<Object>();
            try
            {
                RoutinePlan plan = PlanHisHouseDay(spawned, out List<TavernStationRow> rows, out BuildingInterior bi, 0f, 7);
                Vector2 stove = rows.Single(r => r.Id == StPetersRoutines.StationTavernStove).Position;
                Vector2 bar = rows.Single(r => r.Id == StPetersRoutines.StationTavernKeeper).Position;
                float behindTheCounter = StPetersTavern.Site.y + StPetersTavern.BarCounterY +
                                         StPetersTavern.BarCounter.FootD * SpriteLightMath.GroundDepthScale * 0.5f;
                int legs = 0;
                for (int b = 0; b < plan.BlockCount; b++)
                {
                    int last = plan.RouteStart[b] + plan.RouteCount[b] - 1;
                    Vector2 end = plan.Waypoints[last], start = plan.Waypoints[plan.RouteStart[b]];
                    bool toStove = Vector2.Distance(end, stove) < 1e-3f && Vector2.Distance(start, bar) < 1e-3f;
                    bool fromStove = Vector2.Distance(end, bar) < 1e-3f && Vector2.Distance(start, stove) < 1e-3f;
                    if (!toStove && !fromStove) continue;
                    legs++;
                    Assert.That(plan.RouteCount[b], Is.EqualTo(2), $"block {b}: straight along behind the bar, no detour");
                    for (int k = plan.RouteStart[b]; k <= last; k++)
                        Assert.That(plan.Waypoints[k].y, Is.GreaterThan(behindTheCounter), $"block {b}: behind the counter, never out in the room");
                    Assert.That(plan.TravelHours(b, SecondsPerGameHour), Is.LessThan(0.1f), $"block {b}: a short walk");
                }
                int turns = Hubert().Entries.Count(e => e.StationId == StPetersRoutines.StationTavernStove);
                Assert.That(legs, Is.EqualTo(2 * turns), "every turn walked there and back");

                RoutinePose atStove = plan.SampleAt(13.3f, SecondsPerGameHour);
                Assert.That(atStove.Walking, Is.False, "there by twenty past one");
                Assert.That(Vector2.Distance(atStove.Position, stove), Is.LessThan(1e-3f));
                Assert.That(atStove.Storey, Is.EqualTo(0));
                Assert.That(RoutinePlan.IsVisible(atStove.Shelter, true, atStove.Storey, 0), Is.True, "seen from the barroom");
                Assert.That(bi.FootprintFor(0).Contains(stove, 0f), Is.True, "inside the house");
            }
            finally
            {
                foreach (Object o in spawned) if (o != null) Object.DestroyImmediate(o);
            }
        }

        [Test]
        public void TheSameClock_GivesTheSamePlace_DayAfterDay()
        {
            var spawned = new List<Object>();
            try
            {
                float jitter = Hubert().ScheduleJitterMinutes;
                RoutinePlan a = PlanHisHouseDay(spawned, out _, out _, jitter, 11);
                RoutinePlan b = PlanHisHouseDay(spawned, out _, out _, jitter, 11);
                Assert.That(b.DepartureHours, Is.EqualTo(a.DepartureHours), "the same day departs at the same hours");
                Assert.That(b.Waypoints, Is.EqualTo(a.Waypoints));
                for (float h = 12f; h < 24f; h += 0.05f)
                {
                    RoutinePose pa = a.SampleAt(h, SecondsPerGameHour), pb = b.SampleAt(h, SecondsPerGameHour);
                    Assert.That(pb.Position, Is.EqualTo(pa.Position), $"hour {h}");
                    Assert.That(pb.BlockIndex, Is.EqualTo(pa.BlockIndex), $"hour {h}");
                    Assert.That(pb.Walking, Is.EqualTo(pa.Walking), $"hour {h}");
                }
            }
            finally
            {
                foreach (Object o in spawned) if (o != null) Object.DestroyImmediate(o);
            }
        }

        // ---- two ways across one room -------------------------------------------------------------

        [Test]
        public void TwoSeatsOffTheOneAisle_AreWalkedAlongIt_NotBackToItsMiddle()
        {
            StPetersTavern.Seat a = StPetersTavern.Seats.Single(s => s.Id == StPetersRoutines.StationTavernBarB);
            StPetersTavern.Seat c = StPetersTavern.Seats.Single(s => s.Id == StPetersRoutines.StationTavernBarC);
            Vector2[] wa = StPetersTavern.InsideWayOffsets(a), wc = StPetersTavern.InsideWayOffsets(c);
            Assert.That(RoutinePlanner.SharedStart(wa, wc), Is.EqualTo(1), "both begin at the aisle's middle");
            var spawned = new List<Object>();
            try
            {
                var stationsGo = new GameObject("stations");
                spawned.Add(stationsGo);
                var interiorGo = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavern.PrefabPath));
                spawned.Add(interiorGo);
                var bi = interiorGo.GetComponent<BuildingInterior>();
                var stations = stationsGo.AddComponent<RoutineStations>();
                stations.Configure(new[] { a, c }.Select(s => new RoutineStationEntry
                {
                    Id = s.Id, Position = s.Offset, StandHeadingDegrees = s.Heading, Interior = bi, LaneNodeName = "tavern",
                    InsideWay = StPetersTavern.InsideWayOffsets(s),
                }).ToArray());
                var lanesGo = new GameObject("lanes");
                spawned.Add(lanesGo);
                var lanes = lanesGo.AddComponent<RoutineLanes>();
                lanes.Configure(new[] { Vector2.down * 6f, Vector2.down * 3f }, new[] { RoutineLaneTree.NoParent, 0 },
                                new[] { "green", "tavern" }, new int[2], new int[2], System.Array.Empty<Vector2>());
                var day = ScriptableObject.CreateInstance<RoutineDef>();
                spawned.Add(day);
                day.Id = "routine.test_two_seats";
                day.WalkSpeedMetresPerSecond = 1f;
                day.Entries = new[]
                {
                    new RoutineEntry { StartHour = 0f, StationId = a.Id, Activity = RoutineActivity.Recreation },
                    new RoutineEntry { StartHour = 12f, StationId = c.Id, Activity = RoutineActivity.Recreation },
                };
                RoutinePlan plan = RoutinePlanner.Build(day, stations, lanes, 0, out _, out string problem);
                Assert.That(plan, Is.Not.Null, problem);
                int b = 1;
                var route = Enumerable.Range(plan.RouteStart[b], plan.RouteCount[b]).Select(i => plan.Waypoints[i]).ToList();
                Assert.That(route.Any(p => Vector2.Distance(p, wa[0]) < 1e-3f), Is.False, "not back to the aisle's middle");
                Assert.That(route.First(), Is.EqualTo(a.Offset));
                Assert.That(route.Last(), Is.EqualTo(c.Offset));
                Assert.That(route.All(p => p.y <= a.Offset.y + 1e-4f), Is.True, "down to the aisle and along it");
            }
            finally
            {
                foreach (Object o in spawned) if (o != null) Object.DestroyImmediate(o);
            }
        }

        // ---- what he does there ----------------------------------------------------------------------

        [Test]
        public void AtTheStove_HeWorksTheBarsClothRound_DrawnByHisSkin()
        {
            var stove = AssetDatabase.LoadAssetAtPath<NpcBarKeeperActivityDef>(StoveActivityPath);
            Assert.That(stove, Is.Not.Null, StoveActivityPath);
            Assert.That(stove.Id, Is.EqualTo("npc_activity.tavern_keeper_stove"));
            Assert.That(stove.Tasks, Is.Not.Empty);
            Assert.That(stove.Surface.SetDown, Is.EqualTo(ClipPropSetDown.NoSurfaceInReach),
                        "no counter in front of him: nothing is left hanging in the air by the stove");
            var bar = AssetDatabase.LoadAssetAtPath<NpcBarKeeperActivityDef>(ActivityFolder + "/BarKeeperActivity.asset");
            Assert.That(bar.Surface.SetDown, Is.EqualTo(ClipPropSetDown.ClipsOwn), "behind the bar, the counter is where the clips put it");

            var skin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(KeeperSkinPath);
            Assert.That(skin, Is.Not.Null, KeeperSkinPath);
            foreach (var keyName in new[] { "stirPot", "tasteSpoon" })
            {
                Assert.IsTrue(skin.DrawsAsMesh(keyName), keyName);
                Assert.IsTrue(skin.TryGetClipProps(keyName, out var track));
                Assert.AreEqual(keyName == "stirPot" ? 24 : 22, track.FrameCount);
                for (int frame = 0; frame < track.FrameCount; ++frame)
                    Assert.AreEqual(1, FigureClipPropMeshes.PiecesOn(track, frame), keyName + " spoon " + frame);
            }
            var lengths = new TavernClipSchedule.SkinClipLengths(skin);
            foreach (NpcBarTask task in stove.Tasks)
                Assert.That(TavernClipSchedule.TaskSeconds(in task, in lengths, out _), Is.True, $"{task.Loop}: his skin draws it");

            var clips = new HashSet<string>(stove.Tasks.SelectMany(t => new[] { t.PickUp, t.Loop, t.PutDown })
                                                       .Where(k => !string.IsNullOrEmpty(k)));
            const uint key = 0x5EEDu;
            int working = 0;
            for (double flow = 50000d; flow < 50120d; flow += 0.25d)
            {
                bool once = TavernClipSchedule.TryKeeperStep(stove.Tasks, stove.RestSeconds, flow, key, in lengths,
                                                             out string k1, out float s1);
                bool twice = TavernClipSchedule.TryKeeperStep(stove.Tasks, stove.RestSeconds, flow, key, in lengths,
                                                              out string k2, out float s2);
                Assert.That(twice, Is.EqualTo(once), $"flow {flow}");
                Assert.That(k2, Is.EqualTo(k1), $"flow {flow}");
                Assert.That(s2, Is.EqualTo(s1), $"flow {flow}");
                if (!once) continue;
                working++;
                Assert.That(clips, Contains.Item(k1), $"flow {flow}: only the stove's own clips");
            }
            Assert.That(working, Is.GreaterThan(0), "he works at it, and does not only stand");
        }
    }
}
