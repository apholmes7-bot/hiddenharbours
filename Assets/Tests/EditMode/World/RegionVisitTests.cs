using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.World.EditMode
{
    /// <summary>
    /// <b>Who is in which region, across an off-stage passage</b> (<see cref="RegionPassageDef"/>): the resolver's
    /// presence answer for the two Nine Mile Creek visitors to the St Peters tavern, and the per-region plan stops it
    /// hands each region (<see cref="RoutineVisits"/>). Headless: the shipped routine and passage assets and a clock
    /// that is just a number.
    ///
    /// <para>What is held: the answer is a pure function of (seed, time); at every game minute of a week a person is
    /// in exactly one region and drawn in at most one (none while in transit); the home region is without them from
    /// the visit's departure to the return's landing; the visited region's plan starts at the landing and leaves
    /// arrive-by the landing; a day that does not visit gives the visited region nothing.</para>
    /// </summary>
    public class RegionVisitTests
    {
        const string BernadettePath = "Assets/_Project/Data/Routines/BernadettePitreRoutine.asset";
        const string LionelPath = "Assets/_Project/Data/Routines/LionelCormierRoutine.asset";
        const string PassagePath = "Assets/_Project/Data/Regions/Passages/NineMileCreekStPetersEvening.asset";
        const string BarPath = "Assets/_Project/Data/Regions/Crossings/StPetersNineMileCreekBar.asset";
        const string StPeters = "region.st_peters";
        const string Nmc = "region.nine_mile_creek";
        const string BarHead = "station.st_peters.flats_head";
        const int Seed = 20261213;
        const int DaysPerWeek = 7;
        /// <summary>Half a game minute, in hours: "just before" and "just after" an instant.</summary>
        const double Eps = 0.5 / 60d;

        static float SecondsPerGameHour => GameConfig.DefaultSecondsPerDay / RoutineSchedule.HoursPerDay;

        static RoutineLegContext Ctx(int seed = Seed) => new RoutineLegContext
        {
            WorldSeed = seed, SecondsPerGameHour = SecondsPerGameHour, DaysPerWeek = DaysPerWeek,
        };

        static T Load<T>(string path) where T : Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.That(a, Is.Not.Null, path);
            return a;
        }

        static IEnumerable<RoutineDef> Visitors() => new[] { Load<RoutineDef>(BernadettePath), Load<RoutineDef>(LionelPath) };

        /// <summary>The visit block (the first block in another region) and the return block (the first one after it
        /// back in their own region: the passage home leaves at its departure).</summary>
        static (int visit, int back) VisitBlocks(RoutineDef r)
        {
            int visit = System.Array.FindIndex(r.Entries, e => r.RegionOf(e) != r.RegionId);
            Assert.That(visit, Is.GreaterThan(0), r.Id + " has no visit block");
            int back = System.Array.FindIndex(r.Entries, visit + 1, e => r.RegionOf(e) == r.RegionId);
            Assert.That(back, Is.GreaterThan(visit), r.Id + " never comes back");
            return (visit, back);
        }

        /// <summary>How many of the day's blocks are in <paramref name="region"/>.</summary>
        static int BlocksIn(RoutineDef r, string region) => r.Entries.Count(e => r.RegionOf(e) == region);

        /// <summary>A St Peters station table for <paramref name="r"/>'s visit: the landing and every St Peters station its
        /// day names (the seat, and the stage when they dance), each at its own place.</summary>
        static string[] StPetersStationsOf(RoutineDef r) =>
            new[] { BarHead }.Concat(r.Entries.Where(e => r.RegionOf(e) == StPeters).Select(e => e.StationId))
                             .Distinct().ToArray();

        static float[] Departures(RoutineDef r, int day, int seed)
        {
            RoutineEntry[] e = RoutineLegs.EntriesFor(r, day, DaysPerWeek, out int weekly);
            var deps = new float[e.Length];
            RoutineLegs.DepartureHours(r, e, weekly, day, seed, deps);
            return deps;
        }

        // ---- the presence function -----------------------------------------------------------------------

        [Test]
        public void Presence_IsAPureFunctionOfSeedAndTime()
        {
            foreach (RoutineDef r in Visitors())
            {
                var it = new RoutineItinerary(r);
                for (int seed = 0; seed < 5; seed++)
                for (double h = 0d; h < 3 * 24d; h += 0.37d)
                {
                    RoutineWhereabouts a = RoutineLegs.Resolve(r, h, Ctx(seed * 7919));
                    RoutineWhereabouts b = it.Resolve(h, Ctx(seed * 7919));
                    RoutineWhereabouts c = RoutineLegs.Resolve(r, h, Ctx(seed * 7919));
                    string at = $"{r.Id} seed {seed} hour {h:0.00}";
                    foreach (RoutineWhereabouts x in new[] { b, c })
                    {
                        Assert.That(x.RegionId, Is.EqualTo(a.RegionId), at);
                        Assert.That(x.Kind, Is.EqualTo(a.Kind), at);
                        Assert.That(x.Block, Is.EqualTo(a.Block), at);
                        Assert.That(x.StationId, Is.EqualTo(a.StationId), at);
                    }
                }
            }
        }

        [Test]
        public void EveryGameMinuteOfAWeek_InExactlyOneRegion_DrawnInAtMostOne_NoneInTransit()
        {
            string[] regions = { StPeters, Nmc };
            int travel = Mathf.RoundToInt(Load<RegionPassageDef>(PassagePath).TravelMinutes);
            foreach (RoutineDef r in Visitors())
            {
                var it = new RoutineItinerary(r);
                int transit = 0, away = 0;
                for (int minute = 0; minute < DaysPerWeek * 24 * 60; minute++)
                {
                    double h = (minute + 0.5) / 60d;
                    RoutineWhereabouts w = it.Resolve(h, Ctx());
                    string at = $"{r.Id} minute {minute}";
                    Assert.That(regions, Does.Contain(w.RegionId), at);
                    int drawn = regions.Count(region => VillagerRoutine.IsPresentIn(w, region));
                    if (w.InTransit)
                    {
                        transit++;
                        Assert.That(drawn, Is.EqualTo(0), at + " is drawn while in transit");
                        Assert.That(w.Passage, Is.Not.Null, at);
                        Assert.That(w.FromRegionId, Is.Not.EqualTo(w.RegionId), at);
                    }
                    else
                    {
                        Assert.That(drawn, Is.EqualTo(1), at);
                        if (w.RegionId == StPeters) away++;
                    }
                }
                // Two passages a day (out and back), the passage's minutes each.
                Assert.That(transit, Is.EqualTo(DaysPerWeek * 2 * travel).Within(DaysPerWeek * 2), r.Id + " transit minutes");
                Assert.That(away, Is.GreaterThan(DaysPerWeek * 2 * 60), r.Id + " is hardly ever at the tavern");
            }
        }

        [Test]
        public void TravelWindow_LeavesAtTheDeparture_LandsAfterThePassage_ComesHomeTheSameWay()
        {
            var passage = Load<RegionPassageDef>(PassagePath);
            double n = passage.TravelHours;
            Assert.That(n, Is.GreaterThan(0d));
            foreach (RoutineDef r in Visitors())
            {
                (int visit, int back) = VisitBlocks(r);
                for (int seed = 0; seed < 12; seed++)
                for (int day = 0; day < DaysPerWeek; day++)
                {
                    float[] deps = Departures(r, day, seed * 104729);
                    double leave = day * 24d + deps[visit], ret = day * 24d + deps[back];
                    var ctx = Ctx(seed * 104729);
                    string who = $"{r.Id} seed {seed} day {day}";

                    void Expect(double h, string region, bool drawn, string what)
                    {
                        RoutineWhereabouts w = RoutineLegs.Resolve(r, h, ctx);
                        Assert.That(w.RegionId, Is.EqualTo(region), $"{who} {what} ({h - day * 24d:0.000} h)");
                        Assert.That(VillagerRoutine.IsPresentIn(w, region), Is.EqualTo(drawn), $"{who} {what}");
                    }

                    Expect(leave - Eps, Nmc, true, "just before setting out");
                    Expect(leave + Eps, StPeters, false, "just after setting out (in transit)");
                    Expect(leave + n - Eps, StPeters, false, "just before landing");
                    Expect(leave + n + Eps, StPeters, true, "just after landing");
                    Expect(ret - Eps, StPeters, true, "just before the boat home");
                    Expect(ret + Eps, Nmc, false, "on the way home (in transit)");
                    Expect(ret + n + Eps, Nmc, true, "home");

                    RoutineWhereabouts landed = RoutineLegs.Resolve(r, leave + n + Eps, ctx);
                    Assert.That(landed.StationId, Is.EqualTo(r.Entries[visit].StationId), who);
                    Assert.That(landed.Kind, Is.EqualTo(RoutineLegKind.InRegion), who);
                }
            }
        }

        [Test]
        public void HomeRegion_IsWithoutThem_FromTheVisitsDeparture_ToTheReturnsLanding()
        {
            var passage = Load<RegionPassageDef>(PassagePath);
            foreach (RoutineDef r in Visitors())
            {
                (int visit, int back) = VisitBlocks(r);
                var it = new RoutineItinerary(r);
                for (int day = 0; day < DaysPerWeek; day++)
                {
                    float[] deps = Departures(r, day, Seed);
                    double from = day * 24d + deps[visit], to = day * 24d + deps[back] + passage.TravelHours;
                    for (double h = from + Eps; h < to; h += 1d / 60d)
                        Assert.That(VillagerRoutine.IsPresentIn(it.Resolve(h, Ctx()), r.RegionId), Is.False,
                                    $"{r.Id} is drawn at home at {h - day * 24d:0.000} h on day {day}");
                    Assert.That(VillagerRoutine.IsPresentIn(it.Resolve(to + Eps, Ctx()), r.RegionId), Is.True, r.Id);
                }
            }
        }

        [Test]
        public void ACrossing_IsPreferredToAPassage_WhenBothJoinTheRegions()
        {
            var routine = ScriptableObject.CreateInstance<RoutineDef>();
            try
            {
                routine.Id = "routine.test_visitor";
                routine.RegionId = StPeters;
                routine.ScheduleJitterMinutes = 0;   // so the sample below falls inside the passage exactly
                routine.Crossings = new[] { Load<RegionCrossingDef>(BarPath) };
                routine.Passages = new[] { Load<RegionPassageDef>(PassagePath) };
                Assert.That(RoutineLegs.FindCrossing(routine, StPeters, Nmc, out _), Is.Not.Null);
                Assert.That(RoutineLegs.FindPassage(routine, StPeters, Nmc, out bool reversed), Is.Not.Null);
                Assert.That(reversed, Is.True, "the passage is authored Nine Mile Creek to St Peters");
                routine.Entries = new[]
                {
                    new RoutineEntry { StartHour = 6f, StationId = BarHead, Activity = RoutineActivity.Errand },
                    new RoutineEntry { StartHour = 8f, StationId = "station.nine_mile_creek.bar_landing",
                                       RegionId = Nmc, Activity = RoutineActivity.Errand, Uninterruptible = true },
                    new RoutineEntry { StartHour = 18f, StationId = BarHead, Activity = RoutineActivity.Home,
                                       Uninterruptible = true },
                };
                Assert.That(RoutineVisits.DayUsesPassage(routine, routine.Entries), Is.False);
                RoutineWhereabouts w = RoutineLegs.Resolve(routine, 8.1d, Ctx());
                Assert.That(w.Kind, Is.Not.EqualTo(RoutineLegKind.Passage));

                routine.Crossings = new RegionCrossingDef[0];
                Assert.That(RoutineVisits.DayUsesPassage(routine, routine.Entries), Is.True);
                w = RoutineLegs.Resolve(routine, 8d + routine.Passages[0].TravelHours * 0.5d, Ctx());
                Assert.That(w.Kind, Is.EqualTo(RoutineLegKind.Passage));
                Assert.That(w.RegionId, Is.EqualTo(Nmc));
                Assert.That(w.FromRegionId, Is.EqualTo(StPeters));
            }
            finally { Object.DestroyImmediate(routine); }
        }

        // ---- the region plans ------------------------------------------------------------------------------

        static RoutineStations Table(GameObject host, params string[] ids)
        {
            var table = host.AddComponent<RoutineStations>();
            table.Configure(ids.Select((id, i) => new RoutineStationEntry
            {
                Id = id, Position = new Vector2(i * 10f, 0f), LaneNodeName = "n" + i,
            }).ToArray());
            return table;
        }

        [Test]
        public void TheVisitedRegionsDay_StartsAtTheLandingWhenTheyLand_AndLeavesArriveByTheLanding()
        {
            var passage = Load<RegionPassageDef>(PassagePath);
            var go = new GameObject("RegionVisitTests");
            try
            {
                foreach (RoutineDef r in Visitors())
                {
                    (int visit, int back) = VisitBlocks(r);
                    RoutineStations stPeters = Table(go, StPetersStationsOf(r));
                    for (int day = 0; day < DaysPerWeek; day++)
                    {
                        var window = new List<RoutineSegment>();
                        RoutineLegs.BuildWindow(r, day, Ctx(), window);
                        RoutineStop[] stops = RoutineVisits.StopsIn(r, StPeters, day, DaysPerWeek, window, stPeters,
                                                                    out string problem);
                        Assert.That(problem, Is.Null, r.Id);
                        Assert.That(stops.Length, Is.EqualTo(BlocksIn(r, StPeters)),
                                    r.Id + ": the tavern, then down to the landing (no second landing stop)");
                        float[] deps = Departures(r, day, Seed);
                        Assert.That(stops[0].Station.Id, Is.EqualTo(r.Entries[visit].StationId));
                        Assert.That(stops[0].DepartureHour, Is.EqualTo(deps[visit] + passage.TravelHours).Within(1e-3),
                                    r.Id + ": sets out from the landing the moment they land");
                        Assert.That(stops[0].ArriveBy, Is.False);
                        Assert.That(stops[0].Doing, Is.SameAs(r.Entries[visit].Doing));
                        RoutineStop last = stops[stops.Length - 1];
                        Assert.That(last.Station.Id, Is.EqualTo(BarHead), r.Id + ": the day here ends at the landing");
                        Assert.That(last.DepartureHour, Is.EqualTo(deps[back - 1]).Within(1e-3),
                                    r.Id + ": leaves the tavern at its own block's hour, not pulled earlier");
                        Assert.That(last.DepartureHour, Is.LessThan(deps[back]), r.Id + ": before the boat goes");
                    }
                    Object.DestroyImmediate(stPeters);
                }
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheHomeRegionsDay_IsItsOwnBlocks_WithTheReturnHomeAfterThePassage()
        {
            var passage = Load<RegionPassageDef>(PassagePath);
            var go = new GameObject("RegionVisitTests");
            try
            {
                foreach (RoutineDef r in Visitors())
                {
                    (int visit, int back) = VisitBlocks(r);
                    string[] home = r.Entries.Where(e => r.RegionOf(e) == r.RegionId).Select(e => e.StationId).Distinct().ToArray();
                    RoutineStations nmc = Table(go, home);
                    var window = new List<RoutineSegment>();
                    RoutineLegs.BuildWindow(r, 2, Ctx(), window);
                    RoutineStop[] stops = RoutineVisits.StopsIn(r, Nmc, 2, DaysPerWeek, window, nmc, out string problem);
                    Assert.That(problem, Is.Null, r.Id);
                    Assert.That(stops.Length, Is.EqualTo(BlocksIn(r, Nmc)), r.Id + ": every block at home, none of the visit");
                    Assert.That(stops.Any(s => s.Station.Id == r.Entries[visit].StationId), Is.False);
                    float[] deps = Departures(r, 2, Seed);
                    Assert.That(stops[stops.Length - 1].DepartureHour,
                                Is.EqualTo(deps[back] + passage.TravelHours).Within(1e-3), r.Id + ": home when the boat lands");
                    Object.DestroyImmediate(nmc);

                    // And the ordinary home plan simply leaves the visit out (it is the other region's to resolve).
                    RoutineStations table = Table(go, home);
                    RoutineLanes lanes = go.GetComponent<RoutineLanes>();
                    if (lanes == null) lanes = go.AddComponent<RoutineLanes>();
                    lanes.Configure(home.Select((_, i) => new Vector2(i * 10f, 0f)).ToArray(),
                                    home.Select((_, i) => i == 0 ? RoutineLaneTree.NoParent : 0).ToArray(),
                                    home.Select((_, i) => "n" + i).ToArray(), new int[home.Length], new int[home.Length],
                                    new Vector2[0]);
                    RoutineStop[] resolved = RoutinePlanner.ResolveStops(r, table, lanes, Seed, out string why);
                    Assert.That(resolved, Is.Not.Null, why);
                    Assert.That(why, Is.Null.Or.Empty);
                    Assert.That(resolved.Length, Is.EqualTo(BlocksIn(r, Nmc)), r.Id);
                    Object.DestroyImmediate(table);
                }
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void ADayThatDoesNotVisit_GivesTheVisitedRegionNothing()
        {
            RoutineDef bern = Load<RoutineDef>(BernadettePath);
            var routine = Object.Instantiate(bern);
            var go = new GameObject("RegionVisitTests");
            try
            {
                // Monday is the visit; every other day is the old day at home.
                (int visit, int back) = VisitBlocks(bern);
                routine.WeeklyDays = new[] { new RoutineWeeklyDay { Weekday = Weekday.Monday, Entries = bern.Entries } };
                routine.Entries = bern.Entries.Where((e, i) => bern.RegionOf(e) == bern.RegionId && i != back).ToArray();
                RoutineStations stPeters = Table(go, StPetersStationsOf(bern));
                for (int day = 0; day < DaysPerWeek; day++)
                {
                    var window = new List<RoutineSegment>();
                    RoutineLegs.BuildWindow(routine, day, Ctx(), window);
                    RoutineStop[] stops = RoutineVisits.StopsIn(routine, StPeters, day, DaysPerWeek, window, stPeters,
                                                                out string problem);
                    Assert.That(problem, Is.Null);
                    bool monday = RoutineLegs.WeekdayIndex(day, DaysPerWeek) == (int)Weekday.Monday;
                    Assert.That(stops.Length, Is.EqualTo(monday ? BlocksIn(bern, StPeters) : 0), $"day {day}");
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(routine);
            }
        }
    }
}
