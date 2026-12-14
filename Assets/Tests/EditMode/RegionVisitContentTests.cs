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

        [Test]
        public void BernadetteAndLionel_AreTheCreeksVisitors_AudienceAtTheTavern_AndNeitherCanDance()
        {
            string[] tavern = StPetersRoutines.TavernStationIds;
            var expected = new Dictionary<string, System.Type>
            {
                { "routine.bernadette_pitre", typeof(NpcSeatedActivityDef) },
                { "routine.lionel_cormier", typeof(NpcStandingActivityDef) },
            };
            // The creek's only routines are theirs.
            CollectionAssert.AreEquivalent(expected.Keys, Load<RoutineDef>().Where(r => r.RegionId == Nmc).Select(r => r.Id));
            NpcDanceActivityDef[] spots = Load<NpcDanceActivityDef>();
            Assert.That(spots, Is.Not.Empty);
            foreach (RoutineDef r in Load<RoutineDef>().Where(r => expected.ContainsKey(r.Id)))
            {
                RoutineEntry[] visit = r.Entries.Where(e => r.RegionOf(e) == StPeters).ToArray();
                Assert.That(visit.Length, Is.EqualTo(1), r.Id);
                Assert.That(tavern, Contains.Item(visit[0].StationId), r.Id);
                Assert.That(visit[0].Doing, Is.Not.Null.And.Not.InstanceOf<NpcDanceActivityDef>(), r.Id);
                Assert.That(expected[r.Id].IsInstanceOfType(visit[0].Doing), Is.True,
                            $"{r.Id} uses {visit[0].Doing.GetType().Name}");
                CharacterSkinDef skin = r.Npc?.Build?.Visual?.Skin;
                Assert.That(skin, Is.Not.Null, r.Id);
                Assert.That(spots.Any(s => s.DrawsOn(skin)), Is.False,
                            $"{r.Id} can draw the dance clips now: give the couple a block on the floor");
                // Through the music: in the room by 21:30 on the authored day, and not away before 23:15.
                float[] hours = r.Entries.Select(e => e.StartHour).ToArray();
                Assert.That(RoutineSchedule.BlockIndexAt(21.5f, hours), Is.EqualTo(System.Array.IndexOf(r.Entries, visit[0])), r.Id);
                Assert.That(RoutineSchedule.BlockIndexAt(23.25f, hours), Is.EqualTo(System.Array.IndexOf(r.Entries, visit[0])), r.Id);
            }
        }
    }
}
