using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Tools.RigBaking;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The visitor rules, as content</b>: who may visit another region over an off-stage passage, and how the data
    /// that lets them is kept whole. A visit takes nobody off a job and no child out at night, sends them home the
    /// same day, lands them at a named landing in the region they visit, and is listed in the catalog the visitor
    /// director reads. Bernadette Pitre and Lionel Cormier of Nine Mile Creek are the two such visitors today: at the
    /// St Peters tavern through the music, as audience (on rig 10, so neither can draw the dance clips).
    /// </summary>
    public class RegionVisitContentTests
    {
        const string Data = "Assets/_Project/Data";
        const string StPeters = "region.st_peters";
        const string Nmc = "region.nine_mile_creek";
        const int DaysPerWeek = 7;
        static readonly Regex PassageId = new Regex(@"^passage\.[a-z0-9]+(_[a-z0-9]+)*$");

        static T[] Load<T>() where T : Object =>
            AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { Data })
                .Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(a => a != null).ToArray();

        static IEnumerable<(RoutineDef r, string day, RoutineEntry[] e)> Days(RoutineDef r)
        {
            yield return (r, "ordinary", r.Entries ?? new RoutineEntry[0]);
            foreach (RoutineWeeklyDay d in r.WeeklyDays ?? new RoutineWeeklyDay[0])
                yield return (r, d.Weekday.ToString(), d.Entries ?? new RoutineEntry[0]);
        }

        /// <summary>Routines with a day that changes region over a passage.</summary>
        static RoutineDef[] PassageVisitors() =>
            Load<RoutineDef>().Where(r => Days(r).Any(d => RoutineVisits.DayUsesPassage(r, d.e))).ToArray();

        static bool IsGrown(RoutineDef r)
        {
            string id = r.Npc != null ? r.Npc.Id : "";
            if (!id.StartsWith("npc.")) return false;
            string key = id.Substring("npc.".Length);
            CharacterOutfits.Outfit outfit = CharacterOutfits.Find(CharacterRigKit.Rig10, key)
                                             ?? CharacterOutfits.Find(CharacterRigKit.Rig10, key.Split('_')[0]);
            return outfit != null && outfit.BasePreset != "boy" && outfit.BasePreset != "girl";
        }

        [Test]
        public void Passages_HaveStableIds_RealRegions_AndTakeTime()
        {
            RegionPassageDef[] all = Load<RegionPassageDef>();
            Assert.That(all, Is.Not.Empty, "no passage assets under Data");
            var regions = new HashSet<string>(Load<RegionDef>().Select(r => r.Id));
            var ids = new HashSet<string>();
            foreach (RegionPassageDef p in all)
            {
                Assert.That(PassageId.IsMatch(p.Id ?? ""), Is.True, $"'{p.name}': id '{p.Id}' is not passage.snake_case");
                Assert.That(ids.Add(p.Id), Is.True, "duplicate passage id " + p.Id);
                Assert.That(regions, Does.Contain(p.RegionA), p.Id);
                Assert.That(regions, Does.Contain(p.RegionB), p.Id);
                Assert.That(p.RegionA, Is.Not.EqualTo(p.RegionB), p.Id);
                Assert.That(p.TravelMinutes, Is.GreaterThan(0f), p.Id + " takes no time: they would pop between regions");
                foreach (string landing in new[] { p.StationA, p.StationB })
                    if (!string.IsNullOrEmpty(landing) && (landing == p.StationB ? p.RegionB : p.RegionA) == StPeters)
                        Assert.That(StPetersRoutines.AllStationIds, Contains.Item(landing), p.Id);
            }
        }

        [Test]
        public void EveryRegionChange_IsJoinedByACrossingOrAPassage_AndAVisitedRegionNamesItsLanding()
        {
            int changes = 0;
            foreach (RoutineDef r in Load<RoutineDef>())
            foreach ((_, string day, RoutineEntry[] e) in Days(r))
            {
                if (e.Length == 0) continue;
                string region = r.RegionOf(e[e.Length - 1]);
                for (int i = 0; i < e.Length; i++)
                {
                    string to = r.RegionOf(e[i]);
                    string who = $"'{r.Id}' {day} block {i}";
                    if (to != region)
                    {
                        changes++;
                        RegionCrossingDef c = RoutineLegs.FindCrossing(r, region, to, out _);
                        RegionPassageDef p = c == null ? RoutineLegs.FindPassage(r, region, to, out _) : null;
                        Assert.That(c != null || p != null, Is.True, $"{who}: nothing joins {region} to {to}");
                        if (p != null && to != r.RegionId)
                            Assert.That(p.LandingIn(to), Is.Not.Empty,
                                        $"{who}: '{p.Id}' names no landing in {to}, so they would appear at the station in view");
                    }
                    region = to;
                }
            }
            Assert.That(changes, Is.GreaterThan(0));
        }

        [Test]
        public void EveryVisitor_IsGrown_FreeAtThatHour_AndHomeBeforeMidnight_ForAnySeed()
        {
            RoutineDef[] visitors = PassageVisitors();
            Assert.That(visitors, Is.Not.Empty, "no routine visits another region over a passage");
            float secondsPerGameHour = GameConfig.DefaultSecondsPerDay / RoutineSchedule.HoursPerDay;
            foreach (RoutineDef r in visitors)
            {
                Assert.That(IsGrown(r), Is.True, r.Id + " is a child out at night");
                foreach ((_, string day, RoutineEntry[] e) in Days(r))
                {
                    if (!RoutineVisits.DayUsesPassage(r, e)) continue;
                    string who = $"'{r.Id}' {day}";
                    Assert.That(r.RegionOf(e[0]), Is.EqualTo(r.RegionId), who + " starts away from home");
                    Assert.That(r.RegionOf(e[e.Length - 1]), Is.EqualTo(r.RegionId), who + " ends away from home");
                    Assert.That(e[e.Length - 1].Activity, Is.EqualTo(RoutineActivity.Home), who + " does not go home");
                    for (int i = 1; i < e.Length; i++)
                    {
                        bool away = r.RegionOf(e[i]) != r.RegionId, wasHome = r.RegionOf(e[i - 1]) == r.RegionId;
                        if (!away || !wasHome) continue;
                        // Free at that hour: the block they leave is not a job, and they are not mid-task.
                        Assert.That(e[i - 1].Activity, Is.Not.EqualTo(RoutineActivity.Work), $"{who} block {i}: taken off a job");
                        Assert.That(e[i - 1].Uninterruptible, Is.False, $"{who} block {i}");
                        Assert.That(e[i].Activity, Is.EqualTo(RoutineActivity.Recreation).Or.EqualTo(RoutineActivity.Errand),
                                    $"{who} block {i}");
                    }
                }

                // Home before midnight, whatever the world and the week: the last passage of a day lands that day.
                for (int seed = 0; seed < 40; seed++)
                for (int d = 0; d < DaysPerWeek; d++)
                {
                    var window = new List<RoutineSegment>();
                    RoutineLegs.BuildWindow(r, d, new RoutineLegContext
                    {
                        WorldSeed = seed * 7919, SecondsPerGameHour = secondsPerGameHour, DaysPerWeek = DaysPerWeek,
                    }, window);
                    foreach (RoutineSegment s in window.Where(x => x.Day == d && x.Kind == RoutineLegKind.Passage))
                        Assert.That(s.End, Is.LessThan((d + 1) * 24d),
                                    $"'{r.Id}' seed {seed} day {d}: lands at {s.End - d * 24d:0.00} h, after midnight");
                }
            }
        }

        [Test]
        public void TheCatalog_ListsExactlyTheRoutinesThatVisitOverAPassage()
        {
            var catalog = Resources.Load<RegionVisitorCatalog>(RegionVisitorCatalog.ResourcePath);
            Assert.That(catalog, Is.Not.Null, "Resources/" + RegionVisitorCatalog.ResourcePath);
            Assert.That(catalog.Routines.All(r => r != null), Is.True, "a missing routine in the catalog");
            CollectionAssert.AreEquivalent(PassageVisitors().Select(r => r.Id), catalog.Routines.Select(r => r.Id));
            foreach (RoutineDef r in catalog.Routines)
                Assert.That(r.Npc, Is.Not.Null, r.Id + ": nobody to draw");
        }

        /// <summary>Bernadette and Lionel come over before the band (she sits at the east table, he stands at the bar),
        /// dance the floor's first couple (Lionel leads) from the band's hour, in place when it strikes up (arrive-by),
        /// on skins that draw the dance clips, and leave the floor at the band's stopping hour for the landing the
        /// passage home leaves from.</summary>
        [Test]
        public void BernadetteAndLionel_AreTheCreeksVisitors_InBeforeTheBand_AndDanceThroughIt()
        {
            string[] tavern = StPetersRoutines.TavernStationIds;
            var expected = new Dictionary<string, (System.Type before, DanceRole role)>
            {
                { "routine.bernadette_pitre", (typeof(NpcSeatedActivityDef), DanceRole.Follow) },
                { "routine.lionel_cormier", (typeof(NpcStandingActivityDef), DanceRole.Lead) },
            };
            // The creek's only routines are theirs.
            CollectionAssert.AreEquivalent(expected.Keys, Load<RoutineDef>().Where(r => r.RegionId == Nmc).Select(r => r.Id));
            var couples = new HashSet<string>();
            foreach (RoutineDef r in Load<RoutineDef>().Where(r => expected.ContainsKey(r.Id)))
            {
                RoutineEntry[] visit = r.Entries.Where(e => r.RegionOf(e) == StPeters && tavern.Contains(e.StationId)).ToArray();
                Assert.That(visit.Length, Is.EqualTo(2), r.Id + ": in before the band, then on the floor");
                Assert.That(visit[0].Doing, Is.Not.Null.And.Not.InstanceOf<NpcDanceActivityDef>(), r.Id);
                Assert.That(expected[r.Id].before.IsInstanceOfType(visit[0].Doing), Is.True,
                            $"{r.Id} uses {visit[0].Doing.GetType().Name}");
                Assert.That(visit[0].StartHour, Is.LessThan(RoutineDefsBuilder.BandHour), r.Id);
                // The floor: from the band's hour, in place as it strikes up, a dance spot at the stage's station.
                Assert.That(visit[1].StartHour, Is.EqualTo(RoutineDefsBuilder.BandHour), r.Id + " is on the floor at another hour than the band");
                Assert.That(visit[1].ArriveByStartHour, Is.True, r.Id + " is on the floor when the band strikes up");
                Assert.That(visit[1].StationId, Is.EqualTo(StPetersRoutines.StationTavernStage), r.Id);
                Assert.That(visit[1].Doing, Is.InstanceOf<NpcDanceActivityDef>(), r.Id + " dances");
                var spot = (NpcDanceActivityDef)visit[1].Doing;
                Assert.That(spot.Role, Is.EqualTo(expected[r.Id].role), r.Id);
                couples.Add(spot.CoupleId);
                CharacterSkinDef skin = r.Npc?.Build?.Visual?.Skin;
                Assert.That(skin, Is.Not.Null, r.Id);
                Assert.That(spot.DrawsOn(skin), Is.True, $"{r.Id} cannot draw {spot.StateKey}");
                // Away with the audience when the band stops: the dance block is the one running when the band starts,
                // and the next block leaves the room at the band's own stopping hour, down to the landing the passage
                // home leaves from.
                int at = System.Array.IndexOf(r.Entries, visit[1]);
                float[] hours = r.Entries.Select(e => e.StartHour).ToArray();
                Assert.That(RoutineSchedule.BlockIndexAt(RoutineDefsBuilder.BandHour, hours), Is.EqualTo(at), r.Id);
                Assert.That(at + 1, Is.LessThan(r.Entries.Length), r.Id);
                RoutineEntry leave = r.Entries[at + 1];
                Assert.That(leave.StartHour, Is.EqualTo(RoutineDefsBuilder.BandStopsHour), r.Id + " leaves at another hour than the band");
                Assert.That(r.RegionOf(leave), Is.EqualTo(StPeters), r.Id);
                RegionPassageDef passage = RoutineLegs.FindPassage(r, StPeters, r.RegionId, out _);
                Assert.That(passage, Is.Not.Null, r.Id);
                Assert.That(leave.StationId, Is.EqualTo(passage.LandingIn(StPeters)), r.Id + " does not go down to the boat");
            }
            Assert.That(couples.Count, Is.EqualTo(1), "Bernadette and Lionel dance together, one couple");
        }

        /// <summary>
        /// The evening as walked, on St Peters' own station table and lanes: up from the bar head and seated before
        /// the band starts; out of the room when it stops and at the bar head before the boat goes; home before
        /// midnight. Every seed of 40 and every day of the week, at the routine's own walking pace.
        /// </summary>
        [Test]
        public void TheVisitorsEvening_AsWalkedOnStPetersLanes_FitsTheMusicAndTheBoat()
        {
            const string ScenePath = "Assets/_Project/Scenes/StPeters.unity";
            byte[] before = System.IO.File.ReadAllBytes(ScenePath);
            UnityEngine.SceneManagement.Scene scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(ScenePath);
            bool openedHere = !scene.isLoaded;
            if (openedHere)
                scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                    ScenePath, UnityEditor.SceneManagement.OpenSceneMode.Additive);
            try
            {
                RoutineStations stations = null;
                RoutineLanes lanes = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    if (stations == null) stations = root.GetComponentInChildren<RoutineStations>(true);
                    if (lanes == null) lanes = root.GetComponentInChildren<RoutineLanes>(true);
                }
                Assert.That(stations, Is.Not.Null);
                Assert.That(lanes, Is.Not.Null);

                float perHour = GameConfig.DefaultSecondsPerDay / RoutineSchedule.HoursPerDay;
                RoutineDef[] visitors = PassageVisitors();
                Assert.That(visitors, Is.Not.Empty);
                var report = new System.Text.StringBuilder();
                var misses = new List<string>();
                foreach (RoutineDef r in visitors)
                {
                    float latestSeated = 0f, latestAtLanding = 0f, earliestBoat = 24f, latestHome = 0f, walkOut = 0f;
                    for (int seed = 0; seed < 40; seed++)
                    for (int day = 0; day < DaysPerWeek; day++)
                    {
                        var ctx = new RoutineLegContext
                        {
                            WorldSeed = seed * 7919, SecondsPerGameHour = perHour, DaysPerWeek = DaysPerWeek,
                        };
                        var window = new List<RoutineSegment>();
                        RoutineLegs.BuildWindow(r, day, ctx, window);
                        RoutineStop[] stops = RoutineVisits.StopsIn(r, StPeters, day, DaysPerWeek, window, stations,
                                                                    out string problem);
                        Assert.That(problem, Is.Null, r.Id);
                        if (stops.Length == 0) continue;
                        RoutinePlan plan = RoutinePlanner.BuildFromStops(r.Id, stops, lanes, r.WalkSpeedMetresPerSecond,
                                                                         r.CatchUpSpeedMetresPerSecond, out _, out problem);
                        Assert.That(plan, Is.Not.Null, problem);
                        float Walk(int i) => plan.RouteLengthMetres[i] / r.WalkSpeedMetresPerSecond / perHour;
                        int last = stops.Length - 1;
                        float seated = plan.DepartureHours[0] + Walk(0);
                        float atLanding = plan.DepartureHours[last] + Walk(last);
                        walkOut = Mathf.Max(walkOut, Walk(last));
                        double dayStart = day * (double)RoutineSchedule.HoursPerDay;
                        RoutineSegment home = window.First(s => s.Day == day && s.Kind == RoutineLegKind.Passage
                                                                && s.FromRegionId == StPeters);
                        float boat = (float)(home.Start - dayStart), landed = (float)(home.End - dayStart);
                        latestSeated = Mathf.Max(latestSeated, seated);
                        latestAtLanding = Mathf.Max(latestAtLanding, atLanding);
                        earliestBoat = Mathf.Min(earliestBoat, boat);
                        latestHome = Mathf.Max(latestHome, landed);
                        string who = $"'{r.Id}' seed {seed} day {day}";
                        if (seated > RoutineDefsBuilder.BandHour) misses.Add($"{who}: seated at {seated:0.000} h");
                        // Off the seat for the floor (the stop after it) when the band strikes up, within the routine's
                        // own schedule jitter (an arrive-by inside one room has no door to walk to first), and on it
                        // well before the band stops.
                        if (stops.Length > 2)
                        {
                            float setsOff = plan.DepartureHours[1], onFloor = setsOff + Walk(1);
                            if (setsOff > RoutineDefsBuilder.BandHour + r.ScheduleJitterMinutes / 60f + 1e-3f)
                                misses.Add($"{who}: sets off for the floor at {setsOff:0.000} h");
                            if (onFloor > (RoutineDefsBuilder.BandHour + RoutineDefsBuilder.BandStopsHour) * 0.5f)
                                misses.Add($"{who}: on the floor at {onFloor:0.000} h");
                        }
                        if (atLanding > boat)
                            misses.Add($"{who}: reaches the bar head at {atLanding:0.000} h, after the boat left at {boat:0.000} h");
                        if (landed >= RoutineSchedule.HoursPerDay) misses.Add($"{who}: home at {landed:0.000} h");
                    }
                    report.Append($"{r.Id}: seated by {latestSeated:0.000} h, walk out {walkOut:0.000} h, at the bar head by " +
                                  $"{latestAtLanding:0.000} h, earliest boat {earliestBoat:0.000} h, home by {latestHome:0.000} h\n");
                }
                Debug.Log("[RegionVisitContentTests] the visitors' evening as walked:\n" + report);
                Assert.That(misses, Is.Empty, report + string.Join("\n", misses.Take(8)) + $"\n({misses.Count} misses)");
            }
            finally
            {
                if (openedHere && scene.IsValid())
                    UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
                CollectionAssert.AreEqual(before, System.IO.File.ReadAllBytes(ScenePath), "reading the village must never write the scene");
            }
        }
    }
}
