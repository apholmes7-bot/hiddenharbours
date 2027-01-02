using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// Turns a <see cref="RoutineDef"/> plus a region's <see cref="RoutineStations"/> and
    /// <see cref="RoutineLanes"/> into the flat, sample-ready <see cref="RoutinePlan"/> — the geometry half
    /// of the routine engine, and the sibling of <c>AmbientFleetPlan</c> (which plans the fleet's grounds
    /// while <c>AmbientFleetSchedule</c> reads the clock). Everything time-shaped is in
    /// <see cref="RoutineSchedule"/>; everything shaped like a path is here.
    ///
    /// <para><b>It runs ONCE, at spawn.</b> Resolving a station id, walking a lane tree and measuring a
    /// polyline are all cheap, but none of them is free, and none of them changes: a day's routes are the
    /// same routes all day. So this allocates the plan's arrays and is never called again — the per-frame
    /// path is <see cref="RoutinePlan.SampleAt"/>, which allocates nothing (rule 7).</para>
    ///
    /// <para><b>Every failure is REPORTED and SURVIVABLE.</b> A station id that does not exist, a lane node
    /// that does not exist, a routine with one block — each returns no plan and a sentence naming the
    /// offender, and the villager keeps standing exactly where the builder put them. That is the
    /// null-safe-greybox rule applied to content: a half-authored routine must never be able to put
    /// somebody in the sea or throw halfway through a region load.</para>
    /// </summary>
    public static class RoutinePlanner
    {
        /// <summary>
        /// Build the plan. Returns null and fills <paramref name="problem"/> when the content cannot be
        /// walked; on success <paramref name="blockInteriors"/> carries the <see cref="BuildingInterior"/>
        /// of each block's destination (null for an outdoor one), which is what the runtime asks
        /// "is the player in here with me?".
        /// </summary>
        public static RoutinePlan Build(RoutineDef routine, RoutineStations stations, RoutineLanes lanes,
                                        int worldSeed, out BuildingInterior[] blockInteriors,
                                        out string problem, float secondsPerGameHour = 0f)
        {
            blockInteriors = System.Array.Empty<BuildingInterior>();
            RoutineStop[] stops = ResolveStops(routine, stations, lanes, worldSeed, out problem);
            if (stops == null) return null;
            return BuildFromStops(routine.Id, stops, lanes, routine.WalkSpeedMetresPerSecond,
                                  routine.CatchUpSpeedMetresPerSecond, out blockInteriors, out problem,
                                  secondsPerGameHour);
        }

        /// <summary>The game hour's length in real seconds that an arrive-by block is timed with: the caller's,
        /// or the pinned day's (<see cref="GameConfig.DefaultSecondsPerDay"/>) when it passes none.</summary>
        public static float SecondsPerGameHourOrDefault(float secondsPerGameHour) =>
            secondsPerGameHour > 0f ? secondsPerGameHour : GameConfig.DefaultSecondsPerDay / RoutineSchedule.HoursPerDay;

        /// <summary>
        /// The departure an arrive-by block needs: <paramref name="arriveHour"/> less the walk to its door
        /// (<paramref name="toDoorMetres"/>), but never before the block before has got where it was going
        /// (<paramref name="previousArrivalHour"/>) and never later than the hour itself. Pure.
        /// </summary>
        public static float ArriveByDeparture(float arriveHour, float toDoorMetres, float walkSpeedMetresPerSecond,
                                              float secondsPerGameHour, float previousArrivalHour)
        {
            float leave = arriveHour - RoutineSchedule.TravelHours(toDoorMetres, walkSpeedMetresPerSecond,
                                                                   SecondsPerGameHourOrDefault(secondsPerGameHour));
            return Mathf.Min(arriveHour, Mathf.Max(leave, previousArrivalHour));
        }

        /// <summary>
        /// The first half of <see cref="Build"/>: every block of the authored day resolved to a
        /// <see cref="RoutineStop"/> (its station found in the region's table, its departure hour
        /// jittered by this person's own seed). Returns null and a sentence naming the offender when the
        /// content cannot be walked.
        ///
        /// <para>Split out so a day can be VARIED without re-deriving it: a conditional day (the beach on
        /// a fine evening) is these same stops with one block replaced, handed to
        /// <see cref="BuildFromStops"/>. The untouched blocks keep the very hours they have on an
        /// ordinary day, because their jitter was computed here, once, from the authored table.</para>
        /// </summary>
        public static RoutineStop[] ResolveStops(RoutineDef routine, RoutineStations stations,
                                                 RoutineLanes lanes, int worldSeed, out string problem) =>
            ResolveStops(routine, null, stations, lanes, worldSeed, out problem);

        /// <summary>The same for the blocks of one of the routine's days, <paramref name="day"/> (a weekday's own,
        /// <see cref="RoutineLegs.EntriesFor"/>); null is its ordinary day.</summary>
        public static RoutineStop[] ResolveStops(RoutineDef routine, RoutineEntry[] day, RoutineStations stations,
                                                 RoutineLanes lanes, int worldSeed, out string problem)
        {
            problem = string.Empty;

            if (routine == null) { problem = "no routine asset"; return null; }
            if (day == null) day = routine.Entries;
            if (day == null || day.Length < 2)
            {
                problem = $"'{routine.Id}' has " +
                          $"{(day == null ? 0 : day.Length)} block(s); a day needs " +
                          "at least two, or it is a person standing still";
                return null;
            }
            if (stations == null) { problem = $"'{routine.Id}': the region has no station table"; return null; }
            if (lanes == null) { problem = $"'{routine.Id}': the region has no lane network"; return null; }

            string laneFault = lanes.Validate();
            if (!string.IsNullOrEmpty(laneFault))
            {
                problem = $"'{routine.Id}': the region's lane network is unwalkable — {laneFault}";
                return null;
            }

            // ---- the blocks lived HERE. A block in another region (a visit over a passage) is that region's
            //      to resolve; this region's plan is the day without it. A routine that never leaves its
            //      region keeps every block, exactly as before.
            RoutineEntry[] entries = day;
            if (routine.SpansRegionsIn(entries))
            {
                var here = new System.Collections.Generic.List<RoutineEntry>(entries.Length);
                for (int i = 0; i < entries.Length; i++)
                    if (routine.RegionOf(entries[i]) == routine.RegionId) here.Add(entries[i]);
                entries = here.ToArray();
                if (entries.Length < 2)
                {
                    problem = $"'{routine.Id}' has {entries.Length} block(s) in its own region; a day there needs " +
                              "at least two";
                    return null;
                }
            }
            int n = entries.Length;

            // ---- resolve every block's station and lane node up front, so a bad id fails before any
            //      geometry is built and the message names the block that is wrong.
            var stops = new RoutineStop[n];
            for (int i = 0; i < n; i++)
            {
                string id = entries[i].StationId;
                if (!stations.TryFind(id, out stops[i].Station))
                {
                    problem = $"'{routine.Id}' block {i} sends them to station '{id}', which this region " +
                              $"does not declare ({stations.Count} station(s) available)";
                    return null;
                }
                if (lanes.IndexOfNode(stops[i].Station.LaneNodeName) < 0)
                {
                    problem = $"'{routine.Id}' block {i}: station '{id}' hangs off lane node " +
                              $"'{stops[i].Station.LaneNodeName}', which the lane network does not have";
                    return null;
                }
                stops[i].Activity = entries[i].Activity;
                stops[i].Interruptible = entries[i].Interruptible;
                stops[i].Doing = entries[i].Doing;
                stops[i].ArriveBy = entries[i].ArriveByStartHour;
                PlaceDoing(ref stops[i]);
            }

            // ---- the day's departure hours (authored, then jittered by this person's own seed).
            var authored = new float[n];
            for (int i = 0; i < n; i++) authored[i] = RoutineSchedule.Wrap24(entries[i].StartHour);

            uint seed = RoutineSchedule.RoutineSeed(worldSeed, routine.Id);
            for (int i = 0; i < n; i++)
                stops[i].DepartureHour = RoutineSchedule.DepartureHour(authored, i, seed,
                                                                       routine.ScheduleJitterMinutes);
            for (int i = 1; i < n; i++)
                stops[i].DepartureHour = EarlyHour(stops[i].DepartureHour, stops[i - 1].DepartureHour, entries[i]);
            return stops;
        }

        /// <summary>An arrive-by block's (jittered) hour, brought forward by its <see cref="RoutineEntry.EarlyMinutes"/>
        /// but never to or before the block before's hour (<paramref name="previousHour"/>), and never across midnight.
        /// Any other block keeps its hour. Pure.</summary>
        public static float EarlyHour(float hour, float previousHour, in RoutineEntry entry)
        {
            if (!entry.ArriveByStartHour || entry.EarlyMinutes <= 0f || previousHour >= hour) return hour;
            float early = hour - entry.EarlyMinutes / 60f;
            return early > previousHour ? early : hour;
        }

        /// <summary>
        /// Where a stop's doing puts the person, when it has a place of its own: an angler's stand (his plank at
        /// the deck edge, facing out), or a place measured from the station the block names (a band stool, a spot
        /// on the floor, a stool at a table), so the place moves with the room. A stop whose doing has neither keeps
        /// its station's own position. The station still names the lane node they walk in from.
        /// </summary>
        public static void PlaceDoing(ref RoutineStop stop)
        {
            if (stop.Doing == null) return;
            if (stop.Doing.TryGetStand(out ShoreStand stand))
            {
                stop.Station.Position = stand.Position;
                stop.Station.StandHeadingDegrees = stand.HeadingDegrees;
            }
            else if (stop.Doing.TryPlaceAt(in stop.Station, out Vector2 placed, out float placedHeading))
            {
                stop.Station.Position = placed;
                stop.Station.StandHeadingDegrees = placedHeading;
            }
        }

        /// <summary>
        /// The stops of a day that leaves the routine's own region over a <see cref="RegionCrossingDef"/>, as lived in
        /// that region: every block of <paramref name="entries"/> whose region is the routine's own, leaving at its hour
        /// in <paramref name="departures"/> (<see cref="RoutineLegs.DepartureHours"/>, the very hours the cross-region
        /// resolver uses, so the two agree on when every walk here begins). Blocks elsewhere are left out: there the
        /// person is in another region, and on the crossing the resolver places them. Each stop is made as
        /// <see cref="ResolveStops"/> makes it (its doing placed, its arrive-by kept), so a block lived on a crossing
        /// day stands where and when it does on any other. Returns null and a sentence when a block names a station
        /// this region does not declare. Pure.
        /// </summary>
        public static RoutineStop[] OwnRegionStops(RoutineDef routine, RoutineEntry[] entries, float[] departures,
                                                   RoutineStations stations, out string problem)
        {
            problem = null;
            if (routine == null || entries == null) return System.Array.Empty<RoutineStop>();
            if (stations == null) { problem = "the region has no station table"; return null; }
            var stops = new System.Collections.Generic.List<RoutineStop>(entries.Length);
            for (int k = 0; k < entries.Length; k++)
            {
                if (routine.RegionOf(entries[k]) != routine.RegionId) continue;
                if (!stations.TryFind(entries[k].StationId, out RoutineStationEntry station))
                {
                    problem = $"block {k} names station '{entries[k].StationId}', which this region does not declare";
                    return null;
                }
                var stop = new RoutineStop
                {
                    DepartureHour = RoutineSchedule.Wrap24(departures[k]),
                    Station = station,
                    Activity = entries[k].Activity,
                    Interruptible = entries[k].Interruptible,
                    Doing = entries[k].Doing,
                    ArriveBy = entries[k].ArriveByStartHour,
                };
                // As on an ordinary day (ResolveStops): a doing with a place of its own (a band part's spot, a stool)
                // puts them there, and an arrive-by block is reached by its hour.
                PlaceDoing(ref stop);
                stops.Add(stop);
            }
            return stops.ToArray();
        }

        /// <summary>
        /// The second half of <see cref="Build"/>: the geometry. Stop <c>i</c>'s route runs from stop
        /// <c>i − 1</c>'s station to its own, so the day closes on itself.
        ///
        /// <para>A stop may carry an <see cref="RoutineStop.Approach"/> (the ground between its lane node
        /// and the station, for a place the lanes do not reach) and a <see cref="RoutineStop.Strand"/>
        /// (two consecutive stops on one strand are walked straight between, never back through the
        /// lanes). A stop with neither is exactly a block of the authored day, and a day made only of
        /// those comes out exactly as it always has.</para>
        /// </summary>
        public static RoutinePlan BuildFromStops(string routineId, RoutineStop[] stops, RoutineLanes lanes,
                                                 float walkSpeedMetresPerSecond,
                                                 float catchUpSpeedMetresPerSecond,
                                                 out BuildingInterior[] blockInteriors, out string problem,
                                                 float secondsPerGameHour = 0f)
        {
            blockInteriors = System.Array.Empty<BuildingInterior>();
            problem = string.Empty;

            if (stops == null || stops.Length < 2)
            {
                problem = $"'{routineId}' has {(stops == null ? 0 : stops.Length)} stop(s); a day needs at " +
                          "least two";
                return null;
            }
            if (lanes == null) { problem = $"'{routineId}': the region has no lane network"; return null; }

            int n = stops.Length;
            var station = new RoutineStationEntry[n];
            var node = new int[n];
            var departures = new float[n];
            for (int i = 0; i < n; i++)
            {
                station[i] = stops[i].Station;
                departures[i] = stops[i].DepartureHour;
                node[i] = lanes.IndexOfNode(station[i].LaneNodeName);
                if (node[i] < 0)
                {
                    problem = $"'{routineId}' block {i}: station '{station[i].Id}' hangs off lane node " +
                              $"'{station[i].LaneNodeName}', which the lane network does not have";
                    return null;
                }
            }

            // ---- the routes. Block i runs from block (i−1)'s station to block i's, so the day closes:
            //      the last block's destination is where the first block sets off from.
            int nodeCount = lanes.NodeCount;
            var nodePathBuffer = new int[nodeCount * 2 + 2];
            var polylineBuffer = new Vector2[nodeCount + lanes.Via.Length + lanes.Footpath.Length + 8];

            var waypoints = new List<Vector2>(n * 8);
            var routeStart = new int[n];
            var routeCount = new int[n];
            var routeLength = new float[n];
            var activities = new RoutineActivity[n];
            var interruptible = new bool[n];
            var doings = new NpcActivityDef[n];
            var stationIds = new string[n];
            var standHeading = new float[n];
            var exitAt = new float[n];
            var enterAt = new float[n];
            var interiors = new BuildingInterior[n];
            var hidden = new bool[n];

            // ---- storeys (round 8 of the tavern: per-storey visibility). Every station before storeys is
            //      on the ground floor, and for a day made only of those these stay all-ground: no stair is
            //      ever walked and the pose's storey is always 0.
            var leaveStorey = new int[n];
            var arriveStorey = new int[n];
            var leaveStairFrom = new float[n];
            var leaveStairTo = new float[n];
            var arriveStairFrom = new float[n];
            var arriveStairTo = new float[n];
            var enterOverride = new float[n];
            bool anyStorey = false;

            for (int i = 0; i < n; i++)
            {
                int from = (i - 1 + n) % n;
                hidden[i] = station[i].OutOfSight;
                activities[i] = stops[i].Activity;
                interruptible[i] = stops[i].Interruptible;
                doings[i] = stops[i].Doing;
                stationIds[i] = stops[i].Station.Id;
                standHeading[i] = station[i].StandHeadingDegrees;
                interiors[i] = station[i].Interior;
                arriveStairFrom[i] = arriveStairTo[i] = float.PositiveInfinity;
                enterOverride[i] = float.NaN;

                if (station[from].OutOfSight && station[i].OutOfSight)
                {
                    routeStart[i] = waypoints.Count;
                    waypoints.Add(station[i].Position);
                    routeCount[i] = 1;
                    continue;
                }

                bool fromUp = station[from].Upstairs && !station[from].OutOfSight;
                bool toUp = station[i].Upstairs && !station[i].OutOfSight;
                if (fromUp || toUp) anyStorey = true;

                // INSIDE ONE HOUSE, ONE END UPSTAIRS: walked indoors by the stair, never out of the front door
                // and back in. (Two ground-floor places in one house keep the walk they always had.)
                if ((fromUp || toUp) && station[from].Indoors && station[i].Indoors &&
                    !station[from].OutOfSight && !station[i].OutOfSight &&
                    ReferenceEquals(station[from].Interior, station[i].Interior))
                {
                    int houseSlice = waypoints.Count;
                    routeStart[i] = houseSlice;
                    Append(waypoints, houseSlice, station[from].Position);
                    leaveStorey[i] = fromUp ? station[from].Storey : 0;
                    arriveStorey[i] = toUp ? station[i].Storey : 0;
                    if (fromUp && toUp && station[from].Storey == station[i].Storey)
                    {
                        // Across the one storey: no stair at all.
                        leaveStairFrom[i] = leaveStairTo[i] = float.PositiveInfinity;
                    }
                    else
                    {
                        if (fromUp) WalkDown(waypoints, houseSlice, station[from], out leaveStairFrom[i], out leaveStairTo[i]);
                        if (toUp) WalkUp(waypoints, houseSlice, station[i], out arriveStairFrom[i], out arriveStairTo[i]);
                    }
                    Append(waypoints, houseSlice, station[i].Position);
                    routeCount[i] = waypoints.Count - houseSlice;
                    enterOverride[i] = 0f;   // inside the house the whole way
                    continue;
                }

                // INSIDE ONE HOUSE, BOTH ON THE GROUND FLOOR, AND A WAY ACROSS THE ROOM IS GIVEN: walked across
                // the room by that way, never out of the front door and back in (a customer moving seats, the tavern
                // keeper from behind the bar to his stove and back). Out of the first place by its own way,
                // backwards, then in to the second by its way. Where the two ways begin alike they are walked only
                // as far back as they part: back to the last point they share and on, or, where one way is the
                // whole start of the other (a place reached THROUGH the first one), straight on from it without
                // turning back at all. Two places in one house with no way given keep the walk they always had.
                if (!fromUp && !toUp && station[from].Indoors && station[i].Indoors &&
                    !station[from].OutOfSight && !station[i].OutOfSight &&
                    ReferenceEquals(station[from].Interior, station[i].Interior) &&
                    (HasInsideWay(station[from]) || HasInsideWay(station[i])))
                {
                    int roomSlice = waypoints.Count;
                    routeStart[i] = roomSlice;
                    Append(waypoints, roomSlice, station[from].Position);
                    Vector2[] outOf = station[from].InsideWay ?? System.Array.Empty<Vector2>();
                    Vector2[] into = station[i].InsideWay ?? System.Array.Empty<Vector2>();
                    int shared = SharedStart(outOf, into);
                    for (int k = outOf.Length - 1; k >= shared; k--) Append(waypoints, roomSlice, outOf[k]);
                    // The point they part at is walked through, unless it lies on the line between the two ways'
                    // next points (two seats off the one aisle: along the aisle, not back to its middle and out again).
                    if (shared > 0 && shared < outOf.Length && shared < into.Length &&
                        !OnOneLine(outOf[shared], into[shared - 1], into[shared]))
                        Append(waypoints, roomSlice, into[shared - 1]);
                    for (int k = shared; k < into.Length; k++) Append(waypoints, roomSlice, into[k]);
                    Append(waypoints, roomSlice, station[i].Position);
                    routeCount[i] = waypoints.Count - roomSlice;
                    enterOverride[i] = 0f;   // inside the house the whole way
                    continue;
                }

                // ALONG ONE STRAND: two places on the same stretch of beach are walked straight between.
                // Going back up to the lane and down again to move ten metres along the sand would be the
                // lane tree answering a question nobody asked it.
                if (!string.IsNullOrEmpty(stops[i].Strand) &&
                    string.Equals(stops[from].Strand, stops[i].Strand, System.StringComparison.Ordinal))
                {
                    int strandSlice = waypoints.Count;
                    routeStart[i] = strandSlice;
                    Append(waypoints, strandSlice, station[from].Position);
                    Append(waypoints, strandSlice, station[i].Position);
                    routeCount[i] = waypoints.Count - strandSlice;
                    continue;
                }

                int polyCount = lanes.WriteWalk(node[from], node[i], nodePathBuffer, polylineBuffer);
                if (polyCount == -1)
                {
                    problem = $"'{routineId}' block {i}: no lane path from '{station[from].LaneNodeName}' " +
                              $"to '{station[i].LaneNodeName}'";
                    return null;
                }

                if (polyCount < 0)
                {
                    problem = $"'{routineId}' block {i}: the lane polyline from " +
                              $"'{station[from].LaneNodeName}' to '{station[i].LaneNodeName}' overran its " +
                              "buffer — the lane table's via slices are inconsistent";
                    return null;
                }

                int slice = waypoints.Count;
                routeStart[i] = slice;

                // OUT of wherever they were: an indoor station is left through its own drawn door.
                float exitDistance = 0f;
                if (station[from].OutOfSight)
                {
                    Append(waypoints, slice, station[from].Position);
                    exitDistance = Vector2.Distance(station[from].Position, lanes.NodePositions[node[from]]);
                }
                else if (station[from].Indoors)
                {
                    Append(waypoints, slice, station[from].Position);
                    Vector2[] outWay = fromUp ? null : station[from].InsideWay;
                    if (fromUp)
                    {
                        leaveStorey[i] = station[from].Storey;
                        WalkDown(waypoints, slice, station[from], out leaveStairFrom[i], out leaveStairTo[i]);
                    }
                    else if (outWay != null)
                        for (int k = outWay.Length - 1; k >= 0; k--) Append(waypoints, slice, outWay[k]);
                    Vector2 door = station[from].Interior.DoorWorld;
                    Append(waypoints, slice, door);
                    exitDistance = fromUp || (outWay != null && outWay.Length > 0)
                        ? SliceLength(waypoints, slice)
                        : Vector2.Distance(station[from].Position, door);
                }
                else
                {
                    Append(waypoints, slice, station[from].Position);
                }

                // BACK UP an approach, station end first (it is authored lane node → station).
                Vector2[] leave = stops[from].Approach;
                if (leave != null)
                    for (int k = leave.Length - 1; k >= 0; k--) Append(waypoints, slice, leave[k]);

                // ALONG the lanes.
                for (int k = 0; k < polyCount; k++) Append(waypoints, slice, polylineBuffer[k]);

                // DOWN an approach, lane end first.
                Vector2[] arrive = stops[i].Approach;
                if (arrive != null)
                    for (int k = 0; k < arrive.Length; k++) Append(waypoints, slice, arrive[k]);

                // IN to wherever they are going — through the real drawn door, never the wall centre.
                if (station[i].Indoors && !station[i].OutOfSight)
                {
                    Append(waypoints, slice, station[i].Interior.DoorWorld);
                    Vector2[] inWay = station[i].InsideWay;
                    if (toUp)
                    {
                        enterOverride[i] = SliceLength(waypoints, slice);   // the door
                        arriveStorey[i] = station[i].Storey;
                        WalkUp(waypoints, slice, station[i], out arriveStairFrom[i], out arriveStairTo[i]);
                    }
                    else if (inWay != null && inWay.Length > 0)
                    {
                        // Across the room by its aisle, not straight through the tables.
                        enterOverride[i] = SliceLength(waypoints, slice);   // the door
                        for (int k = 0; k < inWay.Length; k++) Append(waypoints, slice, inWay[k]);
                    }
                    Append(waypoints, slice, station[i].Position);
                }
                else
                {
                    Append(waypoints, slice, station[i].Position);
                }

                routeCount[i] = waypoints.Count - routeStart[i];
                exitAt[i] = exitDistance;
            }

            // ---- lengths and thresholds, measured off the finished array (never off the pieces, so the
            //      duplicate-collapsing above cannot make the two disagree).
            Vector2[] flat = waypoints.ToArray();
            for (int i = 0; i < n; i++)
            {
                routeLength[i] = RoutineLaneTree.PolylineLength(flat, routeStart[i], routeCount[i]);

                if (!float.IsNaN(enterOverride[i]))
                {
                    // Measured off this route as it was laid (the door, or 0 for a walk that never leaves the
                    // house), because an upstairs station's way in is a stair, not a straight line.
                    enterAt[i] = Mathf.Clamp(enterOverride[i], 0f, routeLength[i]);
                }
                else if (station[i].OutOfSight)
                {
                    float nodeToStation = Vector2.Distance(lanes.NodePositions[node[i]], station[i].Position);
                    enterAt[i] = Mathf.Clamp(routeLength[i] - nodeToStation, 0f, routeLength[i]);
                }
                else if (station[i].Indoors)
                {
                    // The threshold is the door, which is the last-but-one point of the route: they are
                    // inside from there to the end. Measured from the STATION geometry rather than by
                    // indexing the array, so a door that collapsed onto the room point (a mis-measured
                    // anchor) narrows the crossing rather than reading the wrong pair of points.
                    float doorToInside =
                        Vector2.Distance(station[i].Interior.DoorWorld, station[i].Position);
                    enterAt[i] = Mathf.Clamp(routeLength[i] - doorToInside, 0f, routeLength[i]);
                }
                else
                {
                    enterAt[i] = float.PositiveInfinity;   // never crosses in — there is nothing to cross
                }

                // A door that collapsed onto the room point (a mis-measured anchor) would make the exit
                // threshold zero-width; clamp it inside the route so it can never exceed the walk.
                exitAt[i] = Mathf.Clamp(exitAt[i], 0f, routeLength[i]);
            }

            // ---- arrive-by blocks: the authored hour is when they reach the door (or the station, outdoors), so
            //      they set off early by the walk just laid — never before the block before has been reached.
            //      In day order, so a run of them each waits on the one before as it now stands. A block whose
            //      hour wraps past midnight from the one before keeps its hour (no tavern does that).
            for (int i = 1; i < n; i++)
            {
                if (!stops[i].ArriveBy || departures[i - 1] > departures[i]) continue;
                float toDoor = float.IsInfinity(enterAt[i]) ? routeLength[i] : enterAt[i];
                float perHour = SecondsPerGameHourOrDefault(secondsPerGameHour);
                float previousArrival = departures[i - 1] + RoutineSchedule.TravelHours(
                    routeLength[i - 1], walkSpeedMetresPerSecond, perHour);
                departures[i] = ArriveByDeparture(departures[i], toDoor, walkSpeedMetresPerSecond, perHour,
                                                  Mathf.Min(previousArrival, departures[i]));
            }

            blockInteriors = interiors;
            var plan = new RoutinePlan(departures, flat, routeStart, routeCount, routeLength, activities,
                                       standHeading, exitAt, enterAt, walkSpeedMetresPerSecond,
                                       interruptible, catchUpSpeedMetresPerSecond, hidden, doings) { StationIds = stationIds };
            if (anyStorey)
                plan.SetStoreys(leaveStorey, leaveStairFrom, leaveStairTo, arriveStorey, arriveStairFrom, arriveStairTo);
            return plan;
        }

        /// <summary>From an upstairs station down to the ground floor: its stair head, then its way back along
        /// the ground floor, foot first. Out: where along this route the stair begins (the head) and ends (the
        /// foot).</summary>
        static void WalkDown(List<Vector2> waypoints, int slice, in RoutineStationEntry s, out float stairFrom,
                             out float stairTo)
        {
            Append(waypoints, slice, s.StairHead);
            stairFrom = SliceLength(waypoints, slice);
            Vector2[] way = s.StairApproach ?? System.Array.Empty<Vector2>();
            stairTo = stairFrom;
            for (int k = way.Length - 1; k >= 0; k--)
            {
                Append(waypoints, slice, way[k]);
                if (k == way.Length - 1) stairTo = SliceLength(waypoints, slice);
            }
        }

        /// <summary>From the ground floor up to an upstairs station's storey: its way across the ground floor,
        /// ending at the stair's foot, then the stair's head (the station itself is appended by the caller).
        /// Out: where along this route the stair begins (the foot) and ends (the head).</summary>
        static void WalkUp(List<Vector2> waypoints, int slice, in RoutineStationEntry s, out float stairFrom,
                           out float stairTo)
        {
            Vector2[] way = s.StairApproach ?? System.Array.Empty<Vector2>();
            for (int k = 0; k < way.Length; k++) Append(waypoints, slice, way[k]);
            stairFrom = SliceLength(waypoints, slice);
            Append(waypoints, slice, s.StairHead);
            stairTo = SliceLength(waypoints, slice);
        }

        /// <summary>True when a ground-floor station names a way across its room.</summary>
        static bool HasInsideWay(in RoutineStationEntry s) => s.InsideWay != null && s.InsideWay.Length > 0;

        /// <summary>How many points two ways across a room begin with alike (to a millimetre).</summary>
        public static int SharedStart(Vector2[] a, Vector2[] b)
        {
            const float SameSq = 1e-6f;
            int n = 0;
            while (n < a.Length && n < b.Length && (a[n] - b[n]).sqrMagnitude <= SameSq) n++;
            return n;
        }

        /// <summary>True when three points lie on one straight line (to a millimetre off it).</summary>
        static bool OnOneLine(Vector2 a, Vector2 b, Vector2 c)
        {
            Vector2 ab = b - a, ac = c - a;
            float len = Mathf.Max(ab.magnitude, ac.magnitude);
            if (len < 1e-6f) return true;
            return Mathf.Abs(ab.x * ac.y - ab.y * ac.x) / len <= 1e-3f;
        }

        /// <summary>The walked length of this route so far (from <paramref name="slice"/> to the last point
        /// appended). Build time only.</summary>
        static float SliceLength(List<Vector2> waypoints, int slice)
        {
            float length = 0f;
            for (int k = slice + 1; k < waypoints.Count; k++) length += Vector2.Distance(waypoints[k - 1], waypoints[k]);
            return length;
        }

        /// <summary>
        /// Append unless it repeats the previous point of <b>this route</b> — the same 1 mm rule
        /// <see cref="RoutineLaneTree"/> uses, for the same reason: a dooryard that IS its lane node would
        /// otherwise leave a zero-length hop in the middle of a walk.
        ///
        /// <para><b>⭐ <paramref name="sliceStart"/> is load-bearing, and leaving it out was a real bug.</b>
        /// The routes are flattened into one array, so "the previous point" without a slice bound is the last
        /// point of the PREVIOUS block's route — and a block almost always sets off from exactly where the
        /// last one arrived. So the collapse fired across the boundary and silently dropped each route's
        /// FIRST waypoint: the slice started one point late, and at the departure hour the villager
        /// teleported from where she was standing to the second point of her walk. Measured on the test rig
        /// as a 20 m jump. Caught by <c>WhileWalking_TheFacingFollowsTheRoute</c> (the first segment's
        /// bearing came back 90° out) and pinned since by
        /// <c>EveryBlockSetsOffFromWhereTheLastOneArrived</c>.</para>
        /// </summary>
        static void Append(List<Vector2> into, int sliceStart, Vector2 p)
        {
            const float SameSq = 1e-6f;
            if (into.Count > sliceStart && (into[into.Count - 1] - p).sqrMagnitude <= SameSq) return;
            into.Add(p);
        }
    }
}
