using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>Junior Poirier's days at Nine Mile Creek, and the band that needs him back.</b> Junior lives at St Peters and
    /// plays the guitar in the tavern band. His Wednesday is his run to the creek on the quad, over the bar crossing
    /// (<c>crossing.st_peters_nine_mile_creek_bar</c>), never an off-stage passage. These tests hold that every night of
    /// the week, for 40 world seeds, the band keeps its guitarist: the resolver has him in St Peters on the stage from
    /// the band's hour until he goes home with it, and the plan his St Peters figure walks on a creek day puts him on
    /// his own guitar spot, timed to be there when the band strikes up, exactly as on any other night.
    /// </summary>
    public class JuniorCreekDaysTests
    {
        const string JuniorId = "routine.junior_poirier";
        const string BandPath = "Assets/_Project/Data/Regions/StPetersVillage/tavern_band.st_peters.asset";
        const string ScenePath = "Assets/_Project/Scenes/StPeters.unity";
        const string StPeters = "region.st_peters";
        const string Nmc = "region.nine_mile_creek";
        const int DaysPerWeek = 7;
        const int Seeds = 40;
        const int SeedStride = 7919;   // the visitor tests' own seeds
        const double SampleHours = 1d / 60d;
        const float Tolerance = 1e-3f;

        static float PerHour => GameConfig.DefaultSecondsPerDay / RoutineSchedule.HoursPerDay;

        static RoutineLegContext Ctx(int seed) => new RoutineLegContext
        {
            WorldSeed = seed, SecondsPerGameHour = PerHour, DaysPerWeek = DaysPerWeek,
        };

        static RoutineDef Junior()
        {
            RoutineDef r = StPetersRoutines.LoadRoutines().SingleOrDefault(x => x.Id == JuniorId);
            Assert.That(r, Is.Not.Null, JuniorId);
            return r;
        }

        static TavernBandDef Band()
        {
            var band = AssetDatabase.LoadAssetAtPath<TavernBandDef>(BandPath);
            Assert.That(band, Is.Not.Null, BandPath);
            return band;
        }

        /// <summary>Junior's band part: the guitar.</summary>
        static NpcBandActivityDef Guitar(TavernBandDef band)
        {
            NpcBandActivityDef part = band.Players.SingleOrDefault(p => p != null && p.Instrument == BandInstrument.Guitar);
            Assert.That(part, Is.Not.Null, "the band has no guitar part");
            return part;
        }

        /// <summary>How far the person's departures may move off the authored hour that day: their own jitter, and on a
        /// weekly day its per-day shift as well.</summary>
        static float JitterHours(RoutineDef r, int weeklyIndex) =>
            (r.ScheduleJitterMinutes + (weeklyIndex >= 0 ? r.WeeklyDays[weeklyIndex].DayJitterMinutes : 0f)) / 60f;

        // ---- his creek days ------------------------------------------------------------------------------------

        /// <summary>The creek is named only on Wednesday, every change of region there is over the bar crossing (so the
        /// visitor path, which is for off-stage passages, is not his), and for every seed he does reach the creek that
        /// day and never on another.</summary>
        [Test]
        public void HisCreekDays_AreWednesdays_OverTheBarCrossing_ForEverySeed()
        {
            RoutineDef r = Junior();
            Assert.That(r.RegionId, Is.EqualTo(StPeters));
            Assert.That(r.SpansRegionsIn(r.Entries), Is.False, "his ordinary day names another region");
            int creekDays = 0;
            foreach (RoutineWeeklyDay d in r.WeeklyDays ?? new RoutineWeeklyDay[0])
            {
                if (!r.SpansRegionsIn(d.Entries)) continue;
                creekDays++;
                Assert.That(d.Weekday, Is.EqualTo(Weekday.Wednesday), "a creek day on " + d.Weekday);
                Assert.That(RoutineVisits.DayUsesPassage(r, d.Entries), Is.False, d.Weekday + " goes over a passage");
                string region = r.RegionOf(d.Entries[d.Entries.Length - 1]);
                foreach (RoutineEntry e in d.Entries)
                {
                    string to = r.RegionOf(e);
                    if (to != region)
                        Assert.That(RoutineLegs.FindCrossing(r, region, to, out _), Is.Not.Null,
                                    $"{d.Weekday}: nothing walkable joins {region} to {to}");
                    region = to;
                }
            }
            Assert.That(creekDays, Is.EqualTo(1), "one creek day a week");

            for (int s = 0; s < Seeds; s++)
            for (int day = 0; day < DaysPerWeek; day++)
            {
                var window = new List<RoutineSegment>();
                RoutineLegs.BuildWindow(r, day, Ctx(s * SeedStride), window);
                double inCreek = 0d;
                for (double t = day * 24d; t < (day + 1) * 24d; t += SampleHours)
                    if (RoutineLegs.Sample(r, window, t, Ctx(s * SeedStride)).RegionId == Nmc) inCreek += SampleHours;
                if (day == (int)Weekday.Wednesday)
                    Assert.That(inCreek, Is.GreaterThan(0.5d), $"seed {s}: the Wednesday run never reaches the creek");
                else
                    Assert.That(inCreek, Is.EqualTo(0d), $"seed {s} day {day}: at the creek on a day with no run");
            }
        }

        // ---- the band keeps its guitarist ----------------------------------------------------------------------

        /// <summary>
        /// Every night, 40 seeds by 7 days, as the resolver has it: on the stage at St Peters from the band's hour
        /// (within his own departure jitter) until he leaves with the band, sampled every game minute; never in the
        /// creek, on the bar, or between regions while it plays; and back over the bar well before it starts.
        /// </summary>
        [Test]
        public void TheBandNeverLosesItsGuitarist_EveryNight_ForFortySeeds()
        {
            RoutineDef r = Junior();
            TavernBandDef band = Band();
            NpcBandActivityDef guitar = Guitar(band);
            var misses = new List<string>();
            double latestHomeFromCreek = 0d;
            var latestOnStage = new double[2];
            var earliestLeave = new[] { 24d, 24d };
            for (int s = 0; s < Seeds; s++)
            for (int day = 0; day < DaysPerWeek; day++)
            {
                int seed = s * SeedStride;
                RoutineEntry[] entries = RoutineLegs.EntriesFor(r, day, DaysPerWeek, out int weekly);
                var window = new List<RoutineSegment>();
                RoutineLegs.BuildWindow(r, day, Ctx(seed), window);
                string who = $"seed {s} day {day} ({(Weekday)day})";
                double dayStart = day * 24d;
                int at = window.FindIndex(x => x.Day == day && x.Kind == RoutineLegKind.InRegion &&
                                               x.Block >= 0 && x.Block < entries.Length &&
                                               ReferenceEquals(entries[x.Block].Doing, guitar));
                if (at < 0) { misses.Add(who + ": no guitar block"); continue; }
                RoutineSegment stage = window[at];
                double leave = at + 1 < window.Count ? window[at + 1].Start : (day + 1) * 24d;
                float jitter = JitterHours(r, weekly);
                Assert.That(stage.RegionId, Is.EqualTo(StPeters), who);
                Assert.That(stage.StationId, Is.EqualTo(band.AnchorStationId), who);
                if (stage.Start - dayStart > RoutineDefsBuilder.BandHour + jitter + Tolerance)
                    misses.Add($"{who}: on the stage from {stage.Start - dayStart:0.000} h");
                if (leave - dayStart < RoutineDefsBuilder.BandStopsHour - jitter - Tolerance)
                    misses.Add($"{who}: leaves the stage at {leave - dayStart:0.000} h");
                int kind = r.SpansRegionsIn(entries) ? 1 : 0;   // 0 an ordinary night, 1 a creek night
                latestOnStage[kind] = System.Math.Max(latestOnStage[kind], stage.Start - dayStart);
                earliestLeave[kind] = System.Math.Min(earliestLeave[kind], leave - dayStart);

                foreach (RoutineSegment x in window.Where(x => x.Day == day && x.Kind != RoutineLegKind.InRegion))
                {
                    double end = double.IsNaN(x.End) ? x.Start : x.End;
                    if (end > stage.Start) misses.Add($"{who}: {x.Kind} until {end - dayStart:0.000} h, into the band");
                    latestHomeFromCreek = System.Math.Max(latestHomeFromCreek, end - dayStart);
                }

                for (double t = stage.Start; t < leave; t += SampleHours)
                {
                    RoutineWhereabouts w = RoutineLegs.Sample(r, window, t, Ctx(seed));
                    if (w.RegionId != StPeters || w.InTransit || w.Kind != RoutineLegKind.InRegion ||
                        w.StationId != band.AnchorStationId)
                    {
                        misses.Add($"{who}: at {t - dayStart:0.000} h {w.Kind} in {w.RegionId} at {w.StationId}");
                        break;
                    }
                }
            }
            string report = $"ordinary nights: on the stage by {latestOnStage[0]:0.000} h, leaves at {earliestLeave[0]:0.000} h at the " +
                            $"earliest; creek nights: on the stage by {latestOnStage[1]:0.000} h, leaves at {earliestLeave[1]:0.000} h at the " +
                            $"earliest, back over the bar by {latestHomeFromCreek:0.000} h at the latest";
            Debug.Log("[JuniorCreekDaysTests] " + report);
            Assert.That(misses, Is.Empty, report + "\n" + string.Join("\n", misses.Take(8)) + $"\n({misses.Count} misses)");
        }

        /// <summary>
        /// The plan his St Peters figure walks, on St Peters' own station table and lanes, every night for 40 seeds:
        /// the band block is placed on his guitar spot (the band's station plus the part's offset) and is arrive-by, set
        /// off for as early before his own hour as on an ordinary night. A creek day is planned by the crossing-day
        /// branch (<see cref="RoutinePlanner.OwnRegionStops"/>), an ordinary one by <see cref="RoutinePlanner.ResolveStops"/>;
        /// the band must not be able to tell them apart.
        /// </summary>
        [Test]
        public void OnACreekDay_HeTakesHisOwnGuitarSpot_InTime_AsOnAnyNight()
        {
            byte[] before = System.IO.File.ReadAllBytes(ScenePath);
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool openedHere = !scene.isLoaded;
            if (openedHere) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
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

                RoutineDef r = Junior();
                TavernBandDef band = Band();
                NpcBandActivityDef guitar = Guitar(band);
                Assert.That(stations.TryFind(band.AnchorStationId, out RoutineStationEntry anchor), Is.True,
                            band.AnchorStationId);
                Assert.That(guitar.TryPlaceAt(in anchor, out Vector2 spot, out _), Is.True);

                var misses = new List<string>();
                int creekNights = 0;
                for (int s = 0; s < Seeds; s++)
                {
                    int seed = s * SeedStride;
                    float ordinaryLead = float.NaN;
                    for (int day = 0; day < DaysPerWeek; day++)
                    {
                        string who = $"seed {s} day {day} ({(Weekday)day})";
                        RoutineEntry[] entries = RoutineLegs.EntriesFor(r, day, DaysPerWeek, out int weekly);
                        RoutineStop[] stops;
                        string problem;
                        bool creekDay = r.SpansRegionsIn(entries);
                        if (!creekDay)
                            stops = RoutinePlanner.ResolveStops(r, stations, lanes, seed, out problem);
                        else
                        {
                            creekNights++;
                            var deps = new float[entries.Length];
                            RoutineLegs.DepartureHours(r, entries, weekly, day, seed, deps);
                            stops = RoutinePlanner.OwnRegionStops(r, entries, deps, stations, out problem);
                        }
                        Assert.That(stops, Is.Not.Null, who + ": " + problem);
                        RoutinePlan plan = RoutinePlanner.BuildFromStops(r.Id, stops, lanes, r.WalkSpeedMetresPerSecond,
                                                                         r.CatchUpSpeedMetresPerSecond, out _, out problem,
                                                                         PerHour);
                        Assert.That(plan, Is.Not.Null, who + ": " + problem);

                        int i = System.Array.FindIndex(stops, x => ReferenceEquals(x.Doing, guitar));
                        if (i < 0) { misses.Add(who + ": no guitar stop"); continue; }
                        float off = Vector2.Distance(stops[i].Station.Position, spot);
                        if (off > Tolerance)
                            misses.Add($"{who}: plays {off:0.00} m off his guitar spot, at ({stops[i].Station.Position.x:0.00}, " +
                                       $"{stops[i].Station.Position.y:0.00})");
                        if (!stops[i].ArriveBy) misses.Add($"{who}: the band block is not arrive-by");

                        // Arrive-by sets him off early by the walk to the stage; the walk is the same every night.
                        float lead = stops[i].DepartureHour - plan.DepartureHours[i];
                        if (!creekDay && float.IsNaN(ordinaryLead)) ordinaryLead = lead;
                        else if (creekDay && !float.IsNaN(ordinaryLead) && Mathf.Abs(lead - ordinaryLead) > Tolerance)
                            misses.Add($"{who}: sets off {lead * 60f:0.0} min before his hour, against {ordinaryLead * 60f:0.0} " +
                                       "on an ordinary night");
                        if (i + 1 < stops.Length &&
                            plan.DepartureHours[i + 1] < RoutineDefsBuilder.BandStopsHour - JitterHours(r, weekly) - Tolerance)
                            misses.Add($"{who}: leaves the stage at {plan.DepartureHours[i + 1]:0.000} h");
                    }
                }
                Assert.That(creekNights, Is.EqualTo(Seeds), "one creek night a week for every seed");
                Assert.That(misses, Is.Empty, string.Join("\n", misses.Take(8)) + $"\n({misses.Count} misses)");
            }
            finally
            {
                if (openedHere && scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
                CollectionAssert.AreEqual(before, System.IO.File.ReadAllBytes(ScenePath), "reading the village must never write the scene");
            }
        }
    }
}
