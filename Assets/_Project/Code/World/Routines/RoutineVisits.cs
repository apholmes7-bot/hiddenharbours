using System.Collections.Generic;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>A person's day, as lived in ONE region</b>, when that day goes somewhere else over an off-stage
    /// <see cref="RegionPassageDef"/>: the stops a region's <see cref="RoutinePlan"/> is built from, read off the
    /// resolved window (<see cref="RoutineLegs.BuildWindow"/>) so the plan and the resolver can never disagree about
    /// when anybody sets out. Pure and allocation-light (once per person per game day).
    ///
    /// <para><b>The rule, both ends alike.</b> Every in-region block of the day is a stop at its station, leaving at
    /// the resolver's hour. Every passage OUT of the region is a stop at the region's landing, arrive-by the
    /// passage's departure (so they walk out and are standing at the landing when the trip begins, and are not
    /// drawn while it runs). The block that follows a passage IN starts at its landing hour, and because the stop
    /// before it in the day (cyclically) is that same landing, its walk begins there: they walk in from the arrival
    /// point and never appear at the station in view. A region whose landing is empty has no landing stops, and
    /// the person comes and goes from wherever the day already had them, which content keeps out of sight.</para>
    ///
    /// <para>Nothing here is saved or ticked (rule 5); a crossing day (<see cref="RegionCrossingDef"/>) is left to
    /// the code that has always planned it.</para>
    /// </summary>
    public static class RoutineVisits
    {
        /// <summary>True when one of <paramref name="entries"/> changes region over a passage rather than a
        /// crossing.</summary>
        public static bool DayUsesPassage(RoutineDef routine, RoutineEntry[] entries)
        {
            if (routine == null || entries == null || entries.Length == 0) return false;
            string region = routine.RegionOf(entries[entries.Length - 1]);
            for (int i = 0; i < entries.Length; i++)
            {
                string target = routine.RegionOf(entries[i]);
                if (target != region
                    && RoutineLegs.FindCrossing(routine, region, target, out _) == null
                    && RoutineLegs.FindPassage(routine, region, target, out _) != null)
                    return true;
                region = target;
            }
            return false;
        }

        /// <summary>Every region other than its own that any day of <paramref name="routine"/> names, in first-seen
        /// order, into <paramref name="into"/> (cleared first).</summary>
        public static void VisitedRegions(RoutineDef routine, List<string> into)
        {
            into.Clear();
            if (routine == null) return;
            AddVisited(routine, routine.Entries, into);
            if (routine.WeeklyDays == null) return;
            for (int d = 0; d < routine.WeeklyDays.Length; d++) AddVisited(routine, routine.WeeklyDays[d].Entries, into);
        }

        static void AddVisited(RoutineDef routine, RoutineEntry[] entries, List<string> into)
        {
            if (entries == null) return;
            for (int i = 0; i < entries.Length; i++)
            {
                string r = routine.RegionOf(entries[i]);
                if (r != routine.RegionId && !string.IsNullOrEmpty(r) && !into.Contains(r)) into.Add(r);
            }
        }

        /// <summary>Every station <paramref name="routine"/> needs in <paramref name="regionId"/>'s table: the
        /// stations of its blocks there, and the landing there of each of its passages (when named), into
        /// <paramref name="into"/> (cleared first).</summary>
        public static void StationsIn(RoutineDef routine, string regionId, List<string> into)
        {
            into.Clear();
            if (routine == null || string.IsNullOrEmpty(regionId)) return;
            AddStations(routine, routine.Entries, regionId, into);
            if (routine.WeeklyDays != null)
                for (int d = 0; d < routine.WeeklyDays.Length; d++)
                    AddStations(routine, routine.WeeklyDays[d].Entries, regionId, into);
            if (routine.Passages == null) return;
            for (int i = 0; i < routine.Passages.Length; i++)
            {
                RegionPassageDef p = routine.Passages[i];
                if (p == null || !p.Touches(regionId)) continue;
                string landing = p.LandingIn(regionId);
                if (!string.IsNullOrEmpty(landing) && !into.Contains(landing)) into.Add(landing);
            }
        }

        static void AddStations(RoutineDef routine, RoutineEntry[] entries, string regionId, List<string> into)
        {
            if (entries == null) return;
            for (int i = 0; i < entries.Length; i++)
                if (routine.RegionOf(entries[i]) == regionId && !string.IsNullOrEmpty(entries[i].StationId) &&
                    !into.Contains(entries[i].StationId))
                    into.Add(entries[i].StationId);
        }

        /// <summary>
        /// The stops of <paramref name="dayIndex"/> lived in <paramref name="regionId"/>, from
        /// <paramref name="window"/> (built by <see cref="RoutineLegs.BuildWindow"/> for that day). Returns an empty
        /// array when the person is not in the region at all that day, and null with a sentence in
        /// <paramref name="problem"/> when a station does not resolve or the day there cannot be walked.
        /// </summary>
        public static RoutineStop[] StopsIn(RoutineDef routine, string regionId, int dayIndex, int daysPerWeek,
                                            List<RoutineSegment> window, RoutineStations stations, out string problem)
        {
            problem = null;
            if (routine == null || window == null) return System.Array.Empty<RoutineStop>();
            if (stations == null) { problem = "the region has no station table"; return null; }

            RoutineEntry[] entries = RoutineLegs.EntriesFor(routine, dayIndex, daysPerWeek, out _);
            double dayStart = dayIndex * (double)RoutineSchedule.HoursPerDay;
            var stops = new List<RoutineStop>(entries.Length + 2);
            for (int i = 0; i < window.Count; i++)
            {
                RoutineSegment s = window[i];
                if (s.Day != dayIndex) continue;

                if (s.Kind == RoutineLegKind.InRegion && s.RegionId == regionId)
                {
                    if (!stations.TryFind(s.StationId, out RoutineStationEntry station))
                    {
                        problem = $"'{routine.Id}' block {s.Block} names station '{s.StationId}', which " +
                                  $"{regionId}'s table does not declare";
                        return null;
                    }
                    RoutineEntry e = s.Block >= 0 && s.Block < entries.Length ? entries[s.Block] : default;
                    var stop = new RoutineStop
                    {
                        DepartureHour = Hour(s.Start, dayStart),
                        Station = station,
                        Activity = s.Activity,
                        Interruptible = e.Interruptible,
                        Doing = e.Doing,
                        // An arrival over a passage sets out from the landing the moment it lands.
                        ArriveBy = e.ArriveByStartHour && s.Passage == null,
                    };
                    RoutinePlanner.PlaceDoing(ref stop);
                    stops.Add(stop);
                    continue;
                }

                if (s.Kind == RoutineLegKind.Passage && s.FromRegionId == regionId && s.Passage != null)
                {
                    string landing = s.Passage.LandingIn(regionId);
                    if (string.IsNullOrEmpty(landing)) continue;   // they go from where they are, out of sight
                    if (!stations.TryFind(landing, out RoutineStationEntry station))
                    {
                        problem = $"'{s.Passage.Id}' lands at '{landing}', which {regionId}'s table does not declare";
                        return null;
                    }
                    // A day whose last block here already takes them to the landing (down to the bar head when the
                    // music stops) leaves from there: they wait where they stand.
                    if (stops.Count > 0 && stops[stops.Count - 1].Station.Id == landing) continue;
                    stops.Add(new RoutineStop
                    {
                        DepartureHour = Hour(s.Start, dayStart),
                        Station = station,
                        Activity = s.Activity,
                        Interruptible = true,
                        ArriveBy = true,   // at the landing when the trip leaves
                    });
                }
            }

            if (stops.Count == 1)
            {
                problem = $"'{routine.Id}' has one stop in {regionId} on day {dayIndex}; a visit needs the passage's " +
                          "landing there as well";
                return null;
            }
            return stops.ToArray();
        }

        /// <summary>An absolute game hour as an hour of the day it falls in, wrapped to [0, 24).</summary>
        static float Hour(double absolute, double dayStart) => RoutineSchedule.Wrap24((float)(absolute - dayStart));
    }
}
