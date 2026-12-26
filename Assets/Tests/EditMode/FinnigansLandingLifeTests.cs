#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Vehicles;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Json = HiddenHarbours.App.Editor.KeySceneImport.Json;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>Parked vehicles keep to the carriageway's right-hand side and out of everything solid; the passers-by walk clear and are nobody we know.</summary>
    public sealed class FinnigansLandingLifeTests
    {
        const float Shoulder = 0.25f, DefaultStreet = 5.8f, Gutter = 0.3f;
        Scene _scene;
        GameObject _life;

        [OneTimeSetUp]
        public void Open()
        {
            _scene = EditorSceneManager.OpenPreviewScene(FinnigansLandingBuilder.LoadPlan().ScenePath);
            _life = _scene.GetRootGameObjects().Single(g => g.name == FinnigansLandingLife.Root);
        }

        [OneTimeTearDown]
        public void Close() { if (_scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene); }

        /// <summary>The boxes of everything solid that stands in the streets, by name. The buildings' and pieces' footprints lie square to the map.</summary>
        List<(string name, Rect box)> Solids()
        {
            var all = new List<(string, Rect)>();
            foreach (var root in _scene.GetRootGameObjects().Where(g => g.name == FinnigansLandingBuildings.Root || g.name == FinnigansLandingBuildings.StreetRoot))
                foreach (var solid in root.GetComponentsInChildren<PolygonCollider2D>(true))
                    for (int i = 0; i < solid.pathCount; i++)
                    {
                        var points = solid.GetPath(i).Select(p => (Vector2)solid.transform.TransformPoint(p + solid.offset)).ToArray();
                        all.Add((solid.name, Rect.MinMaxRect(points.Min(p => p.x), points.Min(p => p.y), points.Max(p => p.x), points.Max(p => p.y))));
                    }
            Assert.That(all.Count, Is.GreaterThan(100), "the city's solids were found");
            return all;
        }

        static Rect Box(ParkedVehicle vehicle)
        {
            var corners = vehicle.GetComponent<PolygonCollider2D>().GetPath(0).Select(p => (Vector2)vehicle.transform.TransformPoint(p)).ToArray();
            return Rect.MinMaxRect(corners.Min(p => p.x), corners.Min(p => p.y), corners.Max(p => p.x), corners.Max(p => p.y));
        }

        [Test]
        public void ParkedVehicles_StandClearOfEverythingAndOfEachOther_AndCannotBeDriven()
        {
            var parked = _life.GetComponentsInChildren<ParkedVehicle>(true);
            Assert.That(parked.Length, Is.EqualTo(3));
            var solids = Solids();
            foreach (var vehicle in parked)
            {
                Rect box = Box(vehicle);
                Assert.That(solids.Where(s => s.box.Overlaps(box)).Select(s => s.name), Is.Empty, vehicle.name);
                Assert.That(parked.Where(o => o != vehicle && Box(o).Overlaps(box)).Select(o => o.name), Is.Empty, vehicle.name);
                Assert.That(vehicle.PlayerMayDrive, Is.False, vehicle.name);
            }
        }

        [Test]
        public void ParkedVehicles_KeepToTheRight_AndNeverStandOnAWalk()
        {
            const string path = "Assets/_Project/Data/Terrain/FinnigansLandingRoads/FinnigansLandingRoadNetwork.json";
            var routes = Json.Parse(File.ReadAllText(path), path).Get("routes").Items.Where(r => r.Get("cls").Text is "town" or "lane").ToArray();
            foreach (var vehicle in _life.GetComponentsInChildren<ParkedVehicle>(true))
            {
                Rect box = Box(vehicle);
                Vector2 at = vehicle.transform.position, nose = vehicle.transform.up;
                bool low = false, high = false, right = false;   // a straight street may be drawn in two lengths
                foreach (var route in routes)
                {
                    bool town = route.Get("cls").Text == "town";
                    float half = (route.Has("w") ? route.Get("w").Float("a street") : DefaultStreet) / 2f + (town ? Gutter : 0f);
                    var points = route.Get("pts").Items.Select(p => new Vector2(p.Items[0].Float("x"), p.Items[1].Float("y"))).ToArray();
                    for (int i = 0; i + 1 < points.Length; i++)
                    {
                        Vector2 along = (points[i + 1] - points[i]).normalized, across = new(along.y, -along.x);
                        if (Mathf.Abs(Vector2.Dot(along, nose)) < 0.99f && town) continue;
                        float reach = Vector2.Distance(points[i], points[i + 1]);
                        bool Inside(Vector2 p) { Vector2 d = p - points[i]; float a = Vector2.Dot(d, along); return a >= 0f && a <= reach && Mathf.Abs(Vector2.Dot(d, across)) <= half; }
                        bool a0 = Inside(box.min), a1 = Inside(box.max);
                        if (!a0 && !a1) continue;
                        low |= a0; high |= a1;
                        Vector2 hand = new(nose.y, -nose.x);
                        right |= !town || Vector2.Dot(at - points[i], hand) > 0f;
                    }
                }
                Assert.That(low && high, Is.True, vehicle.name + " stands wholly on one street or lane: " + box);
                Assert.That(right, Is.True, vehicle.name + " is parked on the right for the way she faces");
            }
        }

        [Test]
        public void NoSolidPieceAndNoTree_StandsInARoadway()
        {
            const string path = "Assets/_Project/Data/Terrain/FinnigansLandingRoads/FinnigansLandingRoadNetwork.json";
            string[] yards = { "lane.finnigans_apron", "lane.finnigans_apron_gate", "lane.finnigans_works_yard" };   // cargo stands about on these
            const float Trunk = 0.3f;
            var street = _scene.GetRootGameObjects().Single(g => g.name == FinnigansLandingBuildings.StreetRoot);
            var trees = street.GetComponentsInChildren<HiddenHarbours.Art.TreeStateRenderer>(true).Select(t => (Vector2)t.transform.position).ToArray();
            Assert.That(trees.Length, Is.EqualTo(37));
            var all = Solids().Where(s => s.name.StartsWith("street.")).ToList();
            all.AddRange(trees.Select(t => ("a tree at " + t, new Rect(t.x - Trunk, t.y - Trunk / 2f, Trunk * 2f, Trunk))));
            var hit = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var route in Json.Parse(File.ReadAllText(path), path).Get("routes").Items.Where(r => r.Get("cls").Text is "town" or "lane" && !yards.Contains(r.Get("id").Text)))
            {
                float half = (route.Has("w") ? route.Get("w").Float("a street") : DefaultStreet) / 2f;
                var points = route.Get("pts").Items.Select(p => new Vector2(p.Items[0].Float("x"), p.Items[1].Float("y"))).ToArray();
                for (int i = 0; i + 1 < points.Length; i++)
                    for (float d = 0f, long_ = Vector2.Distance(points[i], points[i + 1]); d <= long_; d += 0.1f)
                    {
                        Vector2 at = Vector2.MoveTowards(points[i], points[i + 1], d), side = (points[i + 1] - points[i]).normalized;
                        side = new Vector2(side.y, -side.x) * (half - 0.02f);
                        for (int k = -8; k <= 8; k++)
                            foreach (var (name, box) in all) if (box.Contains(at + side * (k / 8f))) hit.Add(name + " in " + route.Get("id").Text);
                    }
            }
            Assert.That(hit, Is.Empty);
        }

        /// <summary>Every straight piece of ground a passer-by walks: along the lanes, and from a lane's node to each station and door.</summary>
        List<(Vector2 from, Vector2 to, string what)> Legs()
        {
            var lanes = _life.GetComponentInChildren<RoutineLanes>(true);
            var legs = new List<(Vector2, Vector2, string)>();
            for (int n = 0; n < lanes.NodeCount; n++)
            {
                int parent = lanes.NodeParents[n];
                if (parent < 0) continue;
                Vector2 at = lanes.NodePositions[n];
                for (int v = 0; v < lanes.ViaCount[n]; v++) { Vector2 next = lanes.Via[lanes.ViaStart[n] + v]; legs.Add((at, next, lanes.NodeNames[n])); at = next; }
                legs.Add((at, lanes.NodePositions[parent], lanes.NodeNames[n]));
            }
            foreach (var station in _life.GetComponentInChildren<RoutineStations>(true).Stations)
                legs.Add((lanes.NodePositions[lanes.IndexOfNode(station.LaneNodeName)], station.Position, station.Id));
            return legs;
        }

        [Test]
        public void PassersBy_WalkClearOfEverythingSolid()
        {
            var solids = Solids();
            solids.AddRange(_life.GetComponentsInChildren<ParkedVehicle>(true).Select(v => (v.name, Box(v))));
            var hit = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var (a, b, what) in Legs())
            {
                int steps = Mathf.CeilToInt(Vector2.Distance(a, b) / 0.1f);
                for (int i = 0; i <= steps; i++)
                {
                    Vector2 p = Vector2.Lerp(a, b, steps == 0 ? 0f : i / (float)steps);
                    foreach (var (name, box) in solids)
                        if (p.x > box.xMin - Shoulder && p.x < box.xMax + Shoulder && p.y > box.yMin - Shoulder * 0.5f && p.y < box.yMax + Shoulder * 0.5f) hit.Add(what + " meets " + name);
                }
            }
            Assert.That(hit, Is.Empty);
        }

        /// <summary>
        /// A street's roadway is crossed where stripes are painted and nowhere else; a lane's where a street's pavement runs on over it.
        /// The stripes are the ones the road floor was baked with (RoadFloorManifestTests holds the bake to this network).
        /// </summary>
        [Test]
        public void PassersBy_AreOnARoadwayOnlyAtACrossing_AndNeverOverWater()
        {
            const float Pavement = 5.5f;   // from the middle of a street to the back of its walk
            const string path = "Assets/_Project/Data/Terrain/FinnigansLandingRoads/FinnigansLandingRoadNetwork.json";
            var network = Json.Parse(File.ReadAllText(path), path);
            var crossings = network.Get("crossings").Items.Select(c => (route: c.Get("route").Text, box: c.Get("box").Items.Select(v => v.Float("a crossing")).ToArray())).ToArray();
            var ways = network.Get("routes").Items.Where(r => r.Get("cls").Text is "town" or "lane").Select(r => (id: r.Get("id").Text, town: r.Get("cls").Text == "town",
                half: (r.Has("w") ? r.Get("w").Float("a street") : DefaultStreet) / 2f, points: r.Get("pts").Items.Select(p => new Vector2(p.Items[0].Float("x"), p.Items[1].Float("y"))).ToArray())).ToArray();
            static float Away(Vector2 p, Vector2[] line) => Enumerable.Range(0, line.Length - 1).Min(i => HandleUtility.DistancePointLine(p, line[i], line[i + 1]));
            var plan = FinnigansLandingBuilder.LoadPlan();
            float highest = plan.Region.TideMeanLevel + plan.Region.TideAmplitude;
            var used = new HashSet<int>();
            var wrong = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var (from, to, what) in Legs())
                for (int i = 0, steps = Mathf.CeilToInt(Vector2.Distance(from, to) / 0.1f); i <= steps; i++)
                {
                    Vector2 p = Vector2.Lerp(from, to, steps == 0 ? 0f : i / (float)steps);
                    if (plan.Ground.Field.ElevationAt(p) <= highest) wrong.Add(what + " walks over water");
                    foreach (var way in ways)
                    {
                        if (Away(p, way.points) >= way.half) continue;
                        if (!way.town && ways.Any(w => w.town && Away(p, w.points) < Pavement)) continue;
                        int at = Array.FindIndex(crossings, c => c.route == way.id && p.x >= c.box[0] - 0.1f && p.x <= c.box[2] + 0.1f && p.y >= c.box[1] - 0.1f && p.y <= c.box[3] + 0.1f);
                        if (at < 0) wrong.Add(what + " is on " + way.id + " with no crossing"); else used.Add(at);
                    }
                }
            Assert.That(wrong, Is.Empty);
            Assert.That(used.Count, Is.EqualTo(6), "the crossings they use");
        }

        /// <summary>Every person, on an ordinary day and on their weekly one, with a gale come on at any hour of it: nobody is out in it, at the rail or on the way home.</summary>
        [Test]
        public void WhateverHourAGaleComesOn_NobodyIsOutInIt()
        {
            const float Lead = 0.5f, Blows = 4f;
            var config = AssetDatabase.LoadAssetAtPath<HiddenHarbours.Core.GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
            float perHour = config.SecondsPerDay / RoutineSchedule.HoursPerDay;
            var lanes = _life.GetComponentInChildren<RoutineLanes>(true);
            var stations = _life.GetComponentInChildren<RoutineStations>(true);
            var caught = new SortedSet<string>(StringComparer.Ordinal);
            int atTheRail = 0;
            float earliest = 0f, roundTrip = 0f;
            foreach (var routine in _life.GetComponentsInChildren<VillagerRoutine>(true).Select(w => w.Routine))
                foreach (int day in new[] { 0, config.MarketDayIndex })
                {
                    var entries = RoutineLegs.EntriesFor(routine, day, config.DaysPerWeek, out int weekly);
                    var hours = new float[entries.Length];
                    RoutineLegs.DepartureHours(routine, entries, weekly, day, 1234, hours);
                    var stops = RoutinePlanner.OwnRegionStops(routine, entries, hours, stations, out string problem);
                    Assert.That(stops, Is.Not.Null, problem);
                    var walks = PassersByDays.WalksOf(routine, lanes, perHour);
                    for (float from = 0f; from < 24f; from += 0.5f)
                    {
                        if (stops[RoutineSchedule.BlockIndexAt(from, hours)].Station.Id.Contains("rail")) atTheRail++;
                        var kept = PassersByDays.HomeInAGale(stops, stops[^1], h => h >= from && h < from + Blows, Lead, walks);
                        var plan = RoutinePlanner.BuildFromStops(routine.Id, kept, lanes, routine.WalkSpeedMetresPerSecond, routine.CatchUpSpeedMetresPerSecond, out _, out problem, perHour);
                        Assert.That(plan, Is.Not.Null, problem);
                        for (int b = 1; b < plan.BlockCount; b++)
                            if (kept[b].ArriveBy) { earliest = Mathf.Max(earliest, from - plan.DepartureHours[b]); roundTrip = Mathf.Max(roundTrip, plan.TravelHours(b, perHour) + plan.TravelHours(b - 1, perHour)); }
                        for (float h = from; h < Mathf.Min(24f, from + Blows); h += 0.1f)
                            if (plan.SampleAt(h, perHour).Shelter != RoutineShelter.OutOfSight) caught.Add(routine.Id + ", day " + day + ", a gale at " + from + ": out at " + h.ToString("0.0"));
                    }
                }
            Debug.Log("[finnigans] the first to go in leaves " + earliest.ToString("0.00") + " h before the gale; the longest walk out and home is " + roundTrip.ToString("0.00") + " h");
            Assert.That(earliest, Is.LessThan(2.5f), "nobody runs home from a wind that is hours off");
            Assert.That(atTheRail, Is.GreaterThan(20), "the rail was tried");
            Assert.That(caught, Is.Empty);
        }

        /// <summary>
        /// A walk longer than its block ends in a jump to the next walk's start. So every one fits, with a quarter of an hour to stand, however the
        /// shifts fall: the longest delay of its own hour together with the earliest the next can come.
        /// </summary>
        [Test]
        public void EveryWalk_FitsItsBlock_WhateverTheShift()
        {
            const float Stay = 0.25f;
            var config = AssetDatabase.LoadAssetAtPath<HiddenHarbours.Core.GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
            float perHour = config.SecondsPerDay / RoutineSchedule.HoursPerDay;
            var lanes = _life.GetComponentInChildren<RoutineLanes>(true);
            var stations = _life.GetComponentInChildren<RoutineStations>(true);
            var late = new SortedSet<string>(StringComparer.Ordinal);
            int walks = 0;
            foreach (var routine in _life.GetComponentsInChildren<VillagerRoutine>(true).Select(w => w.Routine))
                foreach (int day in new[] { 0, config.MarketDayIndex })
                {
                    var entries = RoutineLegs.EntriesFor(routine, day, config.DaysPerWeek, out int weekly);
                    var hours = entries.Select(e => e.StartHour).ToArray();
                    int n = hours.Length;
                    float Shift(int i)
                    {
                        float room = Mathf.Max(0f, Mathf.Min(RoutineSchedule.GapHours(hours, (i - 1 + n) % n), RoutineSchedule.GapHours(hours, i)) * 0.5f - RoutineSchedule.MinBlockMarginHours);
                        float own = Mathf.Min(routine.ScheduleJitterMinutes / 60f, room);
                        return weekly < 0 ? own : own + Mathf.Min(routine.WeeklyDays[weekly].DayJitterMinutes / 60f, RoutineLegs.DayShiftRoomHours(hours, i, routine.ScheduleJitterMinutes));
                    }
                    var stops = RoutinePlanner.OwnRegionStops(routine, entries, hours, stations, out string problem);
                    Assert.That(stops, Is.Not.Null, problem);
                    var plan = RoutinePlanner.BuildFromStops(routine.Id, stops, lanes, routine.WalkSpeedMetresPerSecond, routine.CatchUpSpeedMetresPerSecond, out _, out problem, perHour);
                    Assert.That(plan, Is.Not.Null, problem);
                    for (int i = 0; i < n; i++, walks++)
                    {
                        float has = RoutineSchedule.GapHours(hours, i) - Shift(i) - Shift((i + 1) % n), needs = plan.TravelHours(i, perHour);
                        if (needs + Stay > has) late.Add(routine.Id + ", day " + day + ", " + hours[i] + " to " + entries[i].StationId + ": " + needs.ToString("0.00") + " h of walking in " + has.ToString("0.00"));
                    }
                }
            Assert.That(walks, Is.GreaterThan(200));
            Assert.That(late, Is.Empty);
        }

        /// <summary>Two who stand at the same thing stand beside one another. Every minute of ordinary days, market days and either with a gale, the daily shift counted in.</summary>
        [Test]
        public void NobodyStandsInsideAnybodyElse()
        {
            const float Apart = 0.6f, Lead = 0.5f, Blows = 6f;
            var config = AssetDatabase.LoadAssetAtPath<HiddenHarbours.Core.GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
            float perHour = config.SecondsPerDay / RoutineSchedule.HoursPerDay;
            var lanes = _life.GetComponentInChildren<RoutineLanes>(true);
            var stations = _life.GetComponentInChildren<RoutineStations>(true);
            var routines = _life.GetComponentsInChildren<VillagerRoutine>(true).Select(w => w.Routine).ToArray();
            var outside = stations.Stations.Where(s => !s.OutOfSight).ToArray();
            for (int i = 0; i < outside.Length; i++)
                for (int k = i + 1; k < outside.Length; k++)
                    Assert.That(Vector2.Distance(outside[i].Position, outside[k].Position), Is.GreaterThanOrEqualTo(Apart), outside[i].Id + " and " + outside[k].Id);
            var together = new SortedSet<string>(StringComparer.Ordinal);
            int stood = 0;
            foreach (int seed in new[] { 1, 1234, 98765 })
                foreach (int day in new[] { 0, 1, config.MarketDayIndex, config.MarketDayIndex + config.DaysPerWeek })
                    foreach (float gale in new[] { -1f, 11f, 16f })
                    {
                        var plans = routines.Select(routine =>
                        {
                            var entries = RoutineLegs.EntriesFor(routine, day, config.DaysPerWeek, out int weekly);
                            var hours = new float[entries.Length];
                            RoutineLegs.DepartureHours(routine, entries, weekly, day, seed, hours);
                            var stops = RoutinePlanner.OwnRegionStops(routine, entries, hours, stations, out string problem);
                            Assert.That(stops, Is.Not.Null, problem);
                            if (gale >= 0f) stops = PassersByDays.HomeInAGale(stops, stops[^1], h => h >= gale && h < gale + Blows, Lead, PassersByDays.WalksOf(routine, lanes, perHour));
                            var plan = RoutinePlanner.BuildFromStops(routine.Id, stops, lanes, routine.WalkSpeedMetresPerSecond, routine.CatchUpSpeedMetresPerSecond, out _, out problem, perHour);
                            Assert.That(plan, Is.Not.Null, problem);
                            return plan;
                        }).ToArray();
                        for (int minute = 0; minute < 24 * 60; minute++)
                        {
                            var here = plans.Select((p, i) => (pose: p.SampleAt(minute / 60f, perHour), who: routines[i].Id)).Where(p => !p.pose.Walking && p.pose.Shelter != RoutineShelter.OutOfSight).ToArray();
                            stood += here.Length;
                            for (int i = 0; i < here.Length; i++)
                                for (int k = i + 1; k < here.Length; k++)
                                    if (Vector2.Distance(here[i].pose.Position, here[k].pose.Position) < Apart)
                                        together.Add(here[i].who + " and " + here[k].who + ", day " + day + (gale >= 0f ? " with a gale at " + gale : "") + ", " + minute / 60 + " o'clock");
                        }
                    }
            Assert.That(stood, Is.GreaterThan(100000), "they were out");
            Assert.That(together, Is.Empty);
        }

        [Test]
        public void PassersBy_AreNobodyWeKnow_HaveNothingToSay_AndGoHome()
        {
            var walkers = _life.GetComponentsInChildren<VillagerRoutine>(true);
            Assert.That(walkers.Length, Is.EqualTo(16));
            Assert.That(_life.GetComponentsInChildren<Interactable>(true), Is.Empty, "nobody here can be spoken to");
            var ours = walkers.Select(w => w.Routine.Npc).ToArray();
            var others = AssetDatabase.FindAssets("t:NpcDef", new[] { "Assets/_Project/Data" }).Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<NpcDef>).Where(n => n.Build != null && !ours.Contains(n)).ToArray();
            var stations = _life.GetComponentInChildren<RoutineStations>(true).Stations;
            foreach (var npc in ours)
            {
                Assert.That(others.Where(o => o.Build.Visual == npc.Build.Visual).Select(o => o.Id), Is.Empty, npc.Id + " wears a named neighbour's body");
                Assert.That(npc.HasDialogue, Is.False, npc.Id);
                Assert.That(HiddenHarbours.Art.HeronViewGolferColours.TryLook(npc.Build, out _, out string problem), Is.True, npc.Id + ": " + problem);
            }
            Assert.That(ours.Select(n => string.Join("|", n.Build.Preset, n.Build.Skin, n.Build.Hair, n.Build.Outfit, n.Build.Shirt, n.Build.HatCol)).Distinct().Count(), Is.EqualTo(ours.Length));
            foreach (var walker in walkers)
                foreach (var day in new[] { walker.Routine.Entries }.Concat(walker.Routine.WeeklyDays.Select(w => w.Entries)))
                {
                    Assert.That(day[^1].Activity, Is.EqualTo(RoutineActivity.Home), walker.name);
                    Assert.That(day[^1].StationId, Is.EqualTo(walker.Routine.Entries[^1].StationId), walker.name + " has one home");
                    Assert.That(stations.Single(s => s.Id == day[^1].StationId).OutOfSight, Is.True, walker.name + " goes in at a door");
                }
            Assert.That(FinnigansLandingLife.Check(_scene), Is.EqualTo("3 parked vehicles, 16 passers-by"));
        }

        /// <summary>The streets out, hour by hour, by the days as they are written; the walks between are left out of the count.</summary>
        [Test]
        public void TheStreets_AreFullestByDay_ThinnestAtNight_AndTheMarketHasItsDay()
        {
            var config = AssetDatabase.LoadAssetAtPath<HiddenHarbours.Core.GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
            var days = _life.GetComponentsInChildren<VillagerRoutine>(true).Select(w => w.Routine).ToArray();
            var hidden = new HashSet<string>(_life.GetComponentInChildren<RoutineStations>(true).Stations.Where(s => s.OutOfSight).Select(s => s.Id));
            string[] stalls = { "bread_stall", "produce_stall", "fish_stall", "wares_stall", "market_rail" };
            string[] Out(int day, float hour) => days.Select(r => RoutineLegs.EntriesFor(r, day, config.DaysPerWeek, out _))
                .Select(e => e[RoutineSchedule.BlockIndexAt(hour, e.Select(x => x.StartHour).ToArray())].StationId).Where(s => !hidden.Contains(s)).ToArray();
            for (float hour = 10f; hour < 18f; hour += 0.5f) Assert.That(Out(0, hour).Length, Is.InRange(11, 16), "by day, " + hour);
            for (float hour = 0f; hour < 6f; hour += 0.5f) Assert.That(Out(0, hour).Length, Is.LessThanOrEqualTo(1), "at night, " + hour);
            int AtStalls(int day) => Enumerable.Range(20, 16).Sum(h => Out(day, h / 2f).Count(s => stalls.Any(s.Contains)));
            Assert.That(AtStalls(config.MarketDayIndex), Is.GreaterThan(AtStalls(0) * 2), "the market on its day");
            Assert.That(Out(0, 20.75f).Count(s => s.Contains("hotel") || s.Contains("rail_") || s.EndsWith("bus_stop")), Is.GreaterThanOrEqualTo(3), "the hotel and the harbour rail in the evening");
        }

        /// <summary>The game draws only so many pools of light at once, those nearest the middle of the view first: past that a lamp in sight would have none.</summary>
        [Test]
        public void NoViewOfTheStreets_HoldsTwentyPoolsOfLight()
        {
            const float High = HiddenHarbours.App.CameraFollow.OnFootWorldHeightMeters, Wide = High * 16f / 9f;
            var lamps = _scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HiddenHarbours.Art.SceneLight>(true)).Where(l => l.ReachMetres > 0f && l.LampHeightMeters > 0f && l.GetComponentInParent<ParkedVehicle>() == null)
                .Select(l => ((Vector2)l.transform.position, l.ReachMetres, l.name)).ToArray();
            Assert.That(lamps.Length, Is.GreaterThan(100));
            var most = (count: 0, at: Vector2.zero);
            for (float x = -155f; x <= -8f; x += 1f)
                for (float y = 33f; y <= 86f; y += 1f)
                {
                    int n = lamps.Count(l => { float dx = Mathf.Max(0f, Mathf.Abs(l.Item1.x - x) - Wide / 2f), dy = Mathf.Max(0f, Mathf.Abs(l.Item1.y - y) - High / 2f); return dx * dx + dy * dy < l.ReachMetres * l.ReachMetres; });
                    if (n > most.count) most = (n, new Vector2(x, y));
                }
            Debug.Log("[finnigans] most pools in a view: " + most.count + " at " + most.at);
            Assert.That(most.count, Is.LessThan(20), "about " + most.at);
        }

        [Test]
        public void ABuildingsUpperPart_IsLeftAloneByTheLamps_AndItsFrontAndTheStreetAreNot()
        {
            bool Unlit(SpriteRenderer r) => AssetDatabase.GetAssetPath(r.sharedMaterial) == FinnigansLandingBuildings.UnlitMaterial;
            var root = _scene.GetRootGameObjects().Single(g => g.name == FinnigansLandingBuildings.Root);
            var buildings = root.GetComponentsInChildren<PolygonCollider2D>(true).Select(c => c.GetComponent<SpriteRenderer>()).ToArray();
            Assert.That(buildings.Length, Is.EqualTo(31));
            int parted = 0;
            foreach (var front in buildings)
            {
                Assert.That(Unlit(front), Is.False, front.name);
                var upper = front.transform.Find("Upper");
                if (front.name.Contains("crane")) Assert.That(upper, Is.Not.Null, "her legs stand among the lamps, her top does not");
                if (upper == null) continue;
                parted++;
                var above = upper.GetComponent<SpriteRenderer>();
                Assert.That(Unlit(above), Is.True, front.name);
                Assert.That(above.sortingOrder, Is.EqualTo(front.sortingOrder), front.name);
                Assert.That(above.sprite.bounds.min.y, Is.EqualTo(front.sprite.bounds.max.y).Within(0.001f), front.name + ": the parts meet");
                Assert.That(above.sprite.bounds.min.x, Is.EqualTo(front.sprite.bounds.min.x).Within(0.001f), front.name);
            }
            Assert.That(parted, Is.GreaterThan(3), "the roofs a street behind would light");
            var street = _scene.GetRootGameObjects().Single(g => g.name == FinnigansLandingBuildings.StreetRoot);
            Assert.That(street.GetComponentsInChildren<SpriteRenderer>(true).Any(Unlit), Is.False);
        }
    }
}
#endif
