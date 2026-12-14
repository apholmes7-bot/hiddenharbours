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
    /// <b>The tavern keeper tends the barroom's hearth.</b> While the bar is open he goes across the room now and
    /// then to the fire on its west wall, works at it with his cloth, and comes back behind the bar. When he goes is
    /// his routine's data, where he is at an hour is a function of the clock (the same hour gives the same answer),
    /// the walk there crosses the room by its aisle and never leaves the house, and what he does there is the bar's
    /// own cloth round, drawn by his skin, with nothing set down where the hearth's stone stands.
    /// </summary>
    public class TavernHearthTests
    {
        const string ActivityFolder = "Assets/_Project/Data/NPCs/Activities";
        const string HearthActivityPath = ActivityFolder + "/HearthKeeperActivity.asset";
        const string KeeperSkinPath = "Assets/_Project/Data/Characters/SkinNext/hubert_rig12.asset";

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
        public void HeGoesToTheHearth_OnlyWhileTheBarIsOpen_AndComesBackToTheBarEachTime()
        {
            RoutineDef r = Hubert();
            TavernDef def = Def();
            float jitter = r.ScheduleJitterMinutes / 60f;
            var turns = Enumerable.Range(0, r.Entries.Length)
                                  .Where(i => r.Entries[i].StationId == StPetersRoutines.StationTavernHearth).ToList();
            Assert.That(turns, Is.Not.Empty, "he tends the hearth some time in the day");
            foreach (int i in turns)
            {
                RoutineEntry e = r.Entries[i];
                Assert.That(e.StartHour - jitter, Is.GreaterThanOrEqualTo(def.OpensHour), $"{e.StartHour}: not before it opens");
                RoutineEntry next = r.Entries[(i + 1) % r.Entries.Length];
                Assert.That(next.StationId, Is.EqualTo(StPetersRoutines.StationTavernKeeper), $"{e.StartHour}: back to the bar after");
                Assert.That(next.StartHour + jitter, Is.LessThan(def.ClosesHour), $"{e.StartHour}: back before it shuts");
                Assert.That(e.Activity, Is.EqualTo(RoutineActivity.Work));
                Assert.That(e.Doing, Is.InstanceOf<NpcBarKeeperActivityDef>(), "his work at the fire is a keeper's round");
                Assert.That(e.Doing.Id, Is.EqualTo("npc_activity.tavern_keeper_hearth"));
            }
        }

        [TestCase(13.2f, StPetersRoutines.StationTavernHearth)]
        [TestCase(13.6f, StPetersRoutines.StationTavernKeeper)]
        [TestCase(18.45f, StPetersRoutines.StationTavernHearth)]
        [TestCase(21f, StPetersRoutines.StationTavernKeeper)]
        [TestCase(22.7f, StPetersRoutines.StationTavernHearth)]
        [TestCase(23.5f, StPetersRoutines.StationTavernKeeper)]
        public void WhereTheKeeperIs_ByTheHour(float hour, string station) =>
            Assert.That(HubertAt(hour), Is.EqualTo(station));

        // ---- the station ---------------------------------------------------------------------------

        [Test]
        public void TheHearthStation_StandsBeforeTheFireOnTheWestWall_FacingIt()
        {
            StPetersTavern.Seat hearth = StPetersTavern.Posts.Single(p => p.Id == StPetersRoutines.StationTavernHearth);
            Assert.That(hearth.Level, Is.EqualTo(0), "the barroom's own hearth, on the ground floor");
            Assert.That(hearth.Heading, Is.EqualTo(270f), "facing the fire, west");
            (float x0, float x1) = StPetersTavern.Rooms.Span(StPetersTavern.TavernRoom.Public);
            Assert.That(hearth.Offset.x, Is.InRange(x0, x1), "in the barroom");
            float clear = hearth.Offset.x - StPetersTavern.HearthFaceX;
            Assert.That(clear, Is.EqualTo(StPetersTavernKit.WalkerPassMetres * 0.5f).Within(1e-5f),
                        "his feet clear the stone by half a walker's pass, and no more");
            float halfAlongWall = StPetersTavern.HearthBreastWidthMetres * 0.5f * SpriteLightMath.GroundDepthScale;
            Assert.That(Mathf.Abs(hearth.Offset.y), Is.LessThan(halfAlongWall), "in front of the breast, not beside it");
            Assert.That(StPetersRoutines.TavernStationIds, Contains.Item(hearth.Id));
            Assert.That(StPetersRoutines.AllStationIds, Contains.Item(hearth.Id));
            Assert.That(StPetersRoutines.TavernSeatIds, Has.No.Member(hearth.Id), "it is the keeper's, not a customer's seat");
        }

        [Test]
        public void TheWayFromBehindTheBar_PassesTheCounterAtItsWestEnd()
        {
            StPetersTavern.Seat post = StPetersTavern.Posts.Single(p => p.Id == StPetersRoutines.StationTavernKeeper);
            Vector2[] way = StPetersTavern.InsideWayOffsets(post);
            Assert.That(way, Is.Not.Null.And.Length.EqualTo(2));
            StPetersTavern.Piece counter = StPetersTavern.Furniture.Single(p => p.Name == "bar counter");
            float counterWest = counter.Offset.x - counter.Sheet.FootW * 0.5f;
            Assert.That(counterWest - way[0].x, Is.GreaterThanOrEqualTo(StPetersTavernKit.WalkerPassMetres * 0.5f - 1e-5f),
                        "the way clears the counter's west end");
            Assert.That(way[0].x, Is.EqualTo(way[1].x), "straight north past it");
            Assert.That(way[0].y, Is.EqualTo(StPetersTavern.AisleY), "from the aisle");
            Assert.That(way[1].y, Is.EqualTo(post.Offset.y), "to the line he stands on behind the bar");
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
        public void TheWalkToTheHearthAndBack_CrossesTheRoom_AndNeverLeavesTheHouse()
        {
            var spawned = new List<Object>();
            try
            {
                RoutinePlan plan = PlanHisHouseDay(spawned, out List<TavernStationRow> rows, out BuildingInterior bi, 0f, 7);
                Vector2 hearth = rows.Single(r => r.Id == StPetersRoutines.StationTavernHearth).Position;
                Vector2 bar = rows.Single(r => r.Id == StPetersRoutines.StationTavernKeeper).Position;
                InteriorFootprint floor = bi.FootprintFor(0);
                int legs = 0;
                for (int b = 0; b < plan.BlockCount; b++)
                {
                    int last = plan.RouteStart[b] + plan.RouteCount[b] - 1;
                    Vector2 end = plan.Waypoints[last], start = plan.Waypoints[plan.RouteStart[b]];
                    bool toHearth = Vector2.Distance(end, hearth) < 1e-3f && Vector2.Distance(start, bar) < 1e-3f;
                    bool fromHearth = Vector2.Distance(end, bar) < 1e-3f && Vector2.Distance(start, hearth) < 1e-3f;
                    if (!toHearth && !fromHearth) continue;
                    legs++;
                    for (int k = plan.RouteStart[b]; k <= last; k++)
                    {
                        Assert.That(floor.Contains(plan.Waypoints[k], 0f), Is.True, $"block {b} point {k} {plan.Waypoints[k]} is on the floor");
                        Assert.That(Vector2.Distance(plan.Waypoints[k], bi.DoorWorld), Is.GreaterThan(1f),
                                    $"block {b}: never by the street door");
                    }
                    // Its length is the room's width, not a trip out of the door and back.
                    Assert.That(plan.RouteLengthMetres[b], Is.LessThan(2f * StPetersTavern.Rooms.OuterHalfWidth + 2f), $"block {b}");
                    Assert.That(plan.TravelHours(b, SecondsPerGameHour), Is.LessThan(0.2f), $"block {b}: a short walk");
                }
                int turns = Hubert().Entries.Count(e => e.StationId == StPetersRoutines.StationTavernHearth);
                Assert.That(legs, Is.EqualTo(2 * turns), "every turn walked there and back across the room");

                RoutinePose atFire = plan.SampleAt(13.3f, SecondsPerGameHour);
                Assert.That(atFire.Walking, Is.False, "there by twenty past one");
                Assert.That(Vector2.Distance(atFire.Position, hearth), Is.LessThan(1e-3f));
                Assert.That(atFire.Storey, Is.EqualTo(0));
                Assert.That(RoutinePlan.IsVisible(atFire.Shelter, true, atFire.Storey, 0), Is.True, "seen from the barroom");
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

        // ---- what he does there ----------------------------------------------------------------------

        [Test]
        public void AtTheHearth_HeWorksTheBarsClothRound_DrawnByHisSkin_WithNothingSetDownOnTheStone()
        {
            var hearth = AssetDatabase.LoadAssetAtPath<NpcBarKeeperActivityDef>(HearthActivityPath);
            Assert.That(hearth, Is.Not.Null, HearthActivityPath);
            Assert.That(hearth.Id, Is.EqualTo("npc_activity.tavern_keeper_hearth"));
            Assert.That(hearth.Tasks, Is.Not.Empty);
            Assert.That(hearth.Surface.SetDown, Is.EqualTo(ClipPropSetDown.NoSurfaceInReach),
                        "no counter in front of him: nothing is left resting against the stone");
            var bar = AssetDatabase.LoadAssetAtPath<NpcBarKeeperActivityDef>(ActivityFolder + "/BarKeeperActivity.asset");
            Assert.That(bar.Surface.SetDown, Is.EqualTo(ClipPropSetDown.ClipsOwn), "behind the bar, the counter is where the clips put it");

            var skin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(KeeperSkinPath);
            Assert.That(skin, Is.Not.Null, KeeperSkinPath);
            var lengths = new TavernClipSchedule.SkinClipLengths(skin);
            foreach (NpcBarTask task in hearth.Tasks)
                Assert.That(TavernClipSchedule.TaskSeconds(in task, in lengths, out _), Is.True, $"{task.Loop}: his skin draws it");

            var clips = new HashSet<string>(hearth.Tasks.SelectMany(t => new[] { t.PickUp, t.Loop, t.PutDown })
                                                         .Where(k => !string.IsNullOrEmpty(k)));
            const uint key = 0x5EEDu;
            int working = 0;
            for (double flow = 50000d; flow < 50120d; flow += 0.25d)
            {
                bool once = TavernClipSchedule.TryKeeperStep(hearth.Tasks, hearth.RestSeconds, flow, key, in lengths,
                                                             out string k1, out float s1);
                bool twice = TavernClipSchedule.TryKeeperStep(hearth.Tasks, hearth.RestSeconds, flow, key, in lengths,
                                                              out string k2, out float s2);
                Assert.That(twice, Is.EqualTo(once), $"flow {flow}");
                Assert.That(k2, Is.EqualTo(k1), $"flow {flow}");
                Assert.That(s2, Is.EqualTo(s1), $"flow {flow}");
                if (!once) continue;
                working++;
                Assert.That(clips, Contains.Item(k1), $"flow {flow}: only the hearth's own clips");
            }
            Assert.That(working, Is.GreaterThan(0), "he works at it, and does not only stand");
        }
    }
}
