using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The Big Pot, slice 3: Ginny's day behind its counter, the five who stop by, and the Monday it is shut. Read off
    /// the committed scene's own places and lanes, as the game plans them.
    /// </summary>
    public class StPetersBigPotDayTests
    {
        const string ScenePath = "Assets/_Project/Scenes/StPeters.unity";
        const float PerHour = GameConfig.DefaultSecondsPerDay / 24f;
        static readonly int[] Seeds = { 1, 4242, 90210, 777, 31337 };
        static readonly string[] Guests = { "PaulLandry", "ReneChiasson", "DougieMacNeil", "TheresaGillis", "AngusGillis" };

        Scene _scene;
        bool _opened;
        RoutineStations _stations;
        RoutineLanes _lanes;

        [OneTimeSetUp]
        public void Open()
        {
            _scene = SceneManager.GetSceneByPath(ScenePath);
            _opened = !_scene.isLoaded;
            if (_opened) _scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            foreach (GameObject root in _scene.GetRootGameObjects())
            {
                if (_stations == null) _stations = root.GetComponentInChildren<RoutineStations>(true);
                if (_lanes == null) _lanes = root.GetComponentInChildren<RoutineLanes>(true);
            }
        }

        [OneTimeTearDown]
        public void Close() { if (_opened && _scene.IsValid()) EditorSceneManager.CloseScene(_scene, true); }

        static RoutineDef Routine(string who) => AssetDatabase.LoadAssetAtPath<RoutineDef>($"Assets/_Project/Data/Routines/{who}Routine.asset");

        RoutinePlan Plan(string who, int day, int seed, out RoutineEntry[] entries)
        {
            RoutineDef r = Routine(who);
            entries = RoutineLegs.EntriesFor(r, day, 7, out _);
            RoutineStop[] stops = RoutinePlanner.ResolveStops(r, entries, _stations, _lanes, seed, out string problem);
            Assert.IsNotNull(stops, who + ": " + problem);
            RoutinePlan plan = RoutinePlanner.BuildFromStops(r.Id, stops, _lanes, r.WalkSpeedMetresPerSecond, r.CatchUpSpeedMetresPerSecond, out _, out problem, PerHour);
            Assert.IsNotNull(plan, who + ": " + problem);
            return plan;
        }

        static string Standing(RoutinePlan plan, RoutineEntry[] entries, float hour)
        {
            RoutinePose pose = plan.SampleAt(hour, PerHour);
            return pose.Walking ? null : entries[pose.BlockIndex].StationId;
        }

        [Test]
        public void Ginny_IsInByHalfPastFive_BehindTheCounterWhenItOpens_AndHomeByFive()
        {
            foreach (int seed in Seeds)
                for (int day = 1; day < 7; day++)
                {
                    RoutinePlan plan = Plan("AuntGinny", day, seed, out RoutineEntry[] e);
                    Assert.That(Standing(plan, e, 5.6f), Is.EqualTo(StPetersBigPot.StationRange), $"day {day}, seed {seed}");
                    Assert.That(Standing(plan, e, 7.1f), Is.EqualTo(StPetersBigPot.StationCounter), $"day {day}, seed {seed}");
                    for (float h = 7.1f; h < 15f; h += 0.1f)
                    {
                        RoutinePose pose = plan.SampleAt(h, PerHour);
                        Assert.That(pose.Shelter, Is.Not.EqualTo(RoutineShelter.Outdoors), $"she is out at {h:0.0}, day {day}, seed {seed}");
                    }
                    Assert.That(Standing(plan, e, 15.2f), Is.EqualTo(StPetersBigPot.StationSink));
                    Assert.That(plan.SampleAt(17.05f, PerHour).Shelter, Is.EqualTo(RoutineShelter.Outdoors));
                    Assert.That(Vector2.Distance(plan.SampleAt(17.05f, PerHour).Position, StPetersGinnyPlot.Dooryard), Is.LessThan(20f), "she is not on her own ground at five");
                }
        }

        [Test]
        public void Monday_IsTheDayTheyHadBefore_ToTheMetre()
        {
            // Nobody but a caller at The Big Pot walks a new way: every other lane is as long as it was.
            RoutinePlan monday = Plan("AuntGinny", 0, 4242, out RoutineEntry[] e);
            Assert.That(Standing(monday, e, 6f), Is.EqualTo(StPetersRoutines.StationGinnyVillageMark));
            Assert.That(e.Any(x => StPetersBigPot.StationIds.Contains(x.StationId)), Is.False);
            foreach (string who in Guests)
            {
                Plan(who, 0, 4242, out RoutineEntry[] m);
                Assert.That(m.Any(x => StPetersBigPot.StationIds.Contains(x.StationId)), Is.False, who + " calls at a shut door");
            }
        }

        [Test]
        public void TheFootpath_ServesTheCafesDoorAlone_AndIsTheShorterWay()
        {
            int door = _lanes.IndexOfNode(StPetersRoutines.LaneBigPot), gate = _lanes.IndexOfNode(StPetersRoutines.LaneGinnyPlot);
            var nodes = new int[_lanes.NodePositions.Length + 1];
            var walk = new Vector2[_lanes.NodePositions.Length + _lanes.Via.Length + _lanes.Footpath.Length + 8];
            var tree = new Vector2[walk.Length];
            float Tree(int a, int b) => RoutineLaneTree.PolylineLength(tree, 0, RoutineLaneTree.WritePolyline(_lanes.NodeParents, _lanes.NodePositions,
                _lanes.ViaStart, _lanes.ViaCount, _lanes.Via, nodes, RoutineLaneTree.WriteNodePath(_lanes.NodeParents, a, b, nodes), tree));
            int shorter = 0;
            for (int a = 0; a < _lanes.NodePositions.Length; a++)
                for (int b = 0; b < _lanes.NodePositions.Length; b++)
                {
                    if (a == b) continue;
                    int n = _lanes.WriteWalk(a, b, nodes, walk);
                    Assert.That(n, Is.GreaterThan(1));
                    Assert.That(walk[0], Is.EqualTo(_lanes.NodePositions[a]));
                    Assert.That(walk[n - 1], Is.EqualTo(_lanes.NodePositions[b]));
                    float length = RoutineLaneTree.PolylineLength(walk, 0, n), by = Tree(a, b);
                    if (a != door && b != door) Assert.That(length, Is.EqualTo(by), $"{_lanes.NodeNames[a]} to {_lanes.NodeNames[b]} goes a new way");
                    else { Assert.That(length, Is.LessThanOrEqualTo(by)); if (length < by - 0.01f) shorter++; }
                }
            Assert.That(shorter, Is.GreaterThanOrEqualTo(2), "nobody gains by the footpath");
            int home = _lanes.WriteWalk(gate, door, nodes, walk);
            Assert.That(RoutineLaneTree.PolylineLength(walk, 0, home), Is.LessThan(40f));
        }

        [Test]
        public void EveryGuest_SitsAWhile_WhileItIsOpen_NoTwoInOneChair_AndGinnyIsThere()
        {
            foreach (string who in Guests.Append("AuntGinny"))
            {
                RoutinePlan plan = Plan(who, 2, 1, out RoutineEntry[] e);
                string At(float h) { h = (h + 24f) % 24f; return $"{(int)h:00}:{(int)(h % 1f * 60f):00}"; }
                Debug.Log($"[big pot day] {who}: " + string.Join("; ", e.Select((x, i) =>
                    $"{x.StationId.Replace("station.st_peters.", "")} sets off {At(plan.DepartureHours[i])} there {At(plan.ArrivalHour(i, PerHour))}")));
            }
            foreach (int seed in Seeds)
            {
                var sat = new List<(string who, string chair, float from, float to)>();
                foreach (string who in Guests)
                {
                    RoutinePlan plan = Plan(who, 2, seed, out RoutineEntry[] e);
                    int block = System.Array.FindIndex(e, x => StPetersBigPot.SeatStations.Contains(x.StationId));
                    Assert.That(block, Is.GreaterThan(0), who + " never comes");
                    Assert.That(e[block].Doing, Is.InstanceOf<NpcSeatedActivityDef>(), who);
                    float from = plan.ArrivalHour(block, PerHour), to = plan.DepartureHours[block + 1];
                    Assert.That(from, Is.GreaterThan(7f), who + " comes before it opens");
                    Assert.That(to, Is.LessThan(15f), who + " is there after it shuts");
                    Assert.That((to - from) * 60f, Is.InRange(8f, 75f), $"{who} sits {(to - from) * 60f:0} game minutes (seed {seed})");
                    sat.Add((who, e[block].StationId, from, to));
                }
                foreach (var a in sat)
                    foreach (var b in sat)
                        Assert.That(a.who == b.who || a.chair != b.chair || a.to <= b.from || b.to <= a.from, $"{a.who} and {b.who} share a chair");
                // Nobody waits for another in the doorway yet, so no two leave as one.
                foreach (var a in sat)
                    foreach (var b in sat)
                        Assert.That(a.who == b.who || Mathf.Abs(a.to - b.to) * 60f > 4f, $"{a.who} and {b.who} walk out through each other (seed {seed})");
            }
        }

        [Test]
        public void EveryPlace_IsInTheRoom_OnAFreeSquareOrAChair_AndSoIsTheWayToIt()
        {
            CafeHouse house = _scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<CafeHouse>(true)).Single();
            var inside = house.GetComponent<BuildingInterior>();
            foreach (StPetersBigPot.Place p in StPetersBigPot.Places())
            {
                Assert.IsTrue(_stations.TryFind(p.Id, out RoutineStationEntry s), p.Id);
                Assert.That(s.Interior, Is.SameAs(inside), p.Id);
                Assert.That(Vector2.Distance(s.Position, p.Position), Is.LessThan(1e-3f), p.Id + " is not where the furniture has it");
                Assert.IsTrue(inside.Covers(s.Position), p.Id + " stands outside the walls");
                foreach (Vector2 w in s.InsideWay) Assert.IsTrue(inside.Covers(w), p.Id + ": a way point outside the walls");
            }
            // A guest walks to the chair, never into the table: the feet go under it only as they sit.
            var seat = AssetDatabase.LoadAssetAtPath<NpcSeatedActivityDef>("Assets/_Project/Data/NPCs/Activities/BigPotSeatActivity.asset");
            Assert.That(seat.FeetAheadMetres, Is.EqualTo(SeatSorting.SeatBehindFeetMetres));
            CafeDef def = AssetDatabase.LoadAssetAtPath<CafeDef>(StPetersBigPot.DefPath);
            int chair = 0;
            for (int t = 0; t < def.Tables.Length; t++)
                for (int c = 0; c < def.Tables[t].Seats.Length; c++, chair++)
                {
                    _stations.TryFind(StPetersBigPot.SeatStations[chair], out RoutineStationEntry s);
                    Assert.That(Vector2.Distance(s.Position, house.SeatWorld(t, c)), Is.LessThan(1e-3f), s.Id + " is not its chair");
                }
        }

        [Test]
        public void EverybodyComesToTheirPlace_FromTheDoor_OverFreeSquares_SideToSide()
        {
            CafeDef def = AssetDatabase.LoadAssetAtPath<CafeDef>(StPetersBigPot.DefPath);
            CafeHouse house = _scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<CafeHouse>(true)).Single();
            Vector2 first = house.SquareWorld(0, 0), across = house.SquareWorld(1, 1) - first;
            Vector2Int Square(Vector2 world) => Vector2Int.RoundToInt((world - first) / across);
            bool Free(Vector2Int s) => s.x >= 0 && s.y >= 0 && s.x < def.Columns && s.y < def.Rows
                                       && def.SquareAt(s.x, s.y) is CafeSquare.Free or CafeSquare.Door;
            var door = new Vector2Int(4, 0);
            Assert.That(def.SquareAt(door.x, door.y), Is.EqualTo(CafeSquare.Door));
            Assert.IsTrue(Free(door + Vector2Int.up), "something stands before the door");
            var seen = new HashSet<Vector2Int> { door };
            var next = new Queue<Vector2Int>(seen);
            while (next.Count > 0)
            {
                Vector2Int s = next.Dequeue();
                foreach (Vector2Int d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    if (Free(s + d) && seen.Add(s + d)) next.Enqueue(s + d);
            }
            // Before the till and the next in line; the gap at the counter's end; the bread, the sink, the counter and the range.
            foreach (Vector2Int s in new[] { new Vector2Int(3, 3), new Vector2Int(4, 3), new Vector2Int(0, 3), new Vector2Int(0, 4),
                                             new Vector2Int(0, 5), new Vector2Int(2, 5), new Vector2Int(3, 5), new Vector2Int(4, 5) })
                Assert.IsTrue(seen.Contains(s), "nobody gets to the square " + s);

            foreach (StPetersBigPot.Place p in StPetersBigPot.Places())
            {
                bool chair = StPetersBigPot.SeatStations.Contains(p.Id);
                Vector2Int stands = Square(p.Position);
                if (chair)
                    Assert.IsTrue(new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right }.Any(d => seen.Contains(stands + d)), p.Id + ": no free square beside it");
                else Assert.IsTrue(seen.Contains(stands), p.Id + " is not on a free square");
                // The walk itself: every step on a free square, but for the chair's own table at the end.
                var way = new List<Vector2> { house.SquareWorld(door.x, door.y) };
                way.AddRange(p.Way);
                way.Add(p.Position);
                for (int i = 1; i < way.Count; i++)
                    for (float t = 0f; t <= 1f; t += 0.02f)
                    {
                        Vector2Int s = Square(Vector2.Lerp(way[i - 1], way[i], t));
                        if (chair && i == way.Count - 1) Assert.IsTrue(Free(s) || Mathf.Abs(s.x - stands.x) + Mathf.Abs(s.y - stands.y) <= 1, p.Id + ": into the chair over " + s);
                        else Assert.IsTrue(Free(s), $"{p.Id}: the way crosses the taken square {s}");
                    }
            }
        }

        [Test]
        public void TheFootpath_IsPaintedWhereTheyWalk_AndTheFrontIsClear()
        {
            var drawn = AssetDatabase.LoadAssetAtPath<PathDef>(StPetersBigPot.FootpathPath);
            // Each step of the walk, from Ginny's path to the stone walk, is on the painted tread.
            Vector2[] walk = _lanes.Footpath;
            for (int i = 0; i + 2 < walk.Length; i++)
                Assert.That(drawn.Points, Does.Contain(walk[i]), "the walk leaves the painted line at " + walk[i]);
            // No corner on it is square, or near it.
            for (int i = 1; i + 1 < drawn.Points.Length; i++)
                Assert.That(Vector2.Angle(drawn.Points[i] - drawn.Points[i - 1], drawn.Points[i + 1] - drawn.Points[i]), Is.LessThan(40f), "a sharp corner at " + drawn.Points[i]);
            Transform[] all = _scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
            Assert.That(all.Any(t => t.name == StPetersLayerRefresh.BigPotOakName && Vector2.Distance(t.position, StPetersLayerRefresh.BigPotOakStands) < 0.01f), "the oak is back before the shop");
            Transform post = all.Single(t => t.name == "light.st_peters_lantern_post_barrel");
            Assert.That(post.position.x, Is.GreaterThan(StPetersBigPot.Walk.Line[0].x + StPetersBigPot.Walk.WidthMetres * 0.5f), "the lamp post stands before the window");
        }
    }
}
