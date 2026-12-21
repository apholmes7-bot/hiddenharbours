using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>The holes the villagers dig on the flats</b> (owner ask 2026-11-22: "a dark hole left for the
    /// remainder of that day, even by working npcs"). The director already knows each villager's outing for
    /// today; a digging outing's places and the hours they stand at them are a function of the clock, so the
    /// holes they have dug by now are too. Answered through Core (<see cref="IDugHoleSource"/>); nothing is
    /// remembered and nothing is saved (rule 5). Who draws the holes, and how long the tide lets them last,
    /// is not this module's business.
    /// </summary>
    public sealed partial class BeachLifeDirector : IDugHoleSource
    {
        /// <inheritdoc/>
        public void CollectDugHoles(double nowSeconds, List<DugHole> into)
        {
            if (into == null) return;
            IGameClock clock = GameServices.Clock;
            IEnvironmentService env = GameServices.Environment;
            if (clock == null) return;

            float secondsPerDay = GameServices.SecondsPerDay;
            float secondsPerGameHour = secondsPerDay / RoutineSchedule.HoursPerDay;
            double dayStart = DugHoleMath.DayStartSeconds(nowSeconds, secondsPerDay);
            int dayIndex = secondsPerDay > 0f ? (int)System.Math.Floor(nowSeconds / secondsPerDay) : 0;
            int worldSeed = env != null ? env.WorldSeed : 0;
            DugHoleSettings settings = DugHoleSettings.Current;

            // Regular shifts can dig even on days with no beach outings.
            for (int i = 0, n = WalkerRoster.Count; i < n; i++)
            {
                VillagerRoutine villager = WalkerRoster.Get(i);
                if (villager == null || villager.Routine == null || villager.Today == null) continue;
                RoutinePlan plan = villager.Today;
                BeachOuting outing = _outings.TryGetValue(villager, out DayOuting day)
                    && ReferenceEquals(plan, day.Plan) ? day.Outing : default;
                uint person = RoutineSchedule.Fold(RoutineSchedule.RoutineSeed(worldSeed, villager.Routine.Id), dayIndex);
                AppendDigHoles(plan, outing, person, dayStart, secondsPerGameHour, nowSeconds,
                               settings, secondsPerDay, into);
            }
        }

        /// <summary>
        /// The holes one villager has made by <paramref name="nowSeconds"/> on an outing or
        /// an authored digging shift. From arrival to departure, the holes
        /// <see cref="DugHoleMath.AppendPlaceHoles"/> schedules in front of where they stand, seeded by
        /// <paramref name="personSeed"/> and the place. A block qualifying both ways counts once.
        /// Pure; returns how many it appended.
        /// </summary>
        public static int AppendDigHoles(RoutinePlan plan, in BeachOuting outing, uint personSeed,
                                         double dayStartSeconds, float secondsPerGameHour, double nowSeconds,
                                         in DugHoleSettings settings, double secondsPerDay, List<DugHole> into)
        {
            if (plan == null || into == null) return 0;
            bool digs = outing.Activity != null && outing.Activity.Kind == BeachActivityKind.Dig;

            int added = 0;
            for (int b = 0; b < plan.BlockCount; b++)
            {
                bool atDig = digs && b >= outing.FirstStop && b < outing.FirstStop + outing.StopCount;
                bool stationary = plan.DoingAt(b) is NpcStandingActivityDef shift && shift.DigsClams;
                if (!atDig && !stationary) continue;
                float arriveHour = plan.DepartureHours[b] + plan.TravelHours(b, secondsPerGameHour);
                float leaveHour = b + 1 < plan.BlockCount && plan.DepartureHours[b + 1] > plan.DepartureHours[b]
                    ? plan.DepartureHours[b + 1]
                    : RoutineSchedule.HoursPerDay;
                if (leaveHour <= arriveHour) continue;

                int start = plan.RouteStart[b], count = plan.RouteCount[b];
                if (count <= 0) continue;
                Vector2 standAt = RoutineLaneTree.PointAlong(plan.Waypoints, start, count, plan.RouteLengthMetres[b]);
                float heading = plan.StandHeadingDegrees.Length > b ? plan.StandHeadingDegrees[b] : 180f;

                uint seed = RoutineSchedule.Finalize(RoutineSchedule.Fold(personSeed, b));
                // At a fixed station the blade returns to the same hole every stroke.
                // Only a roaming digger scatters multiple holes around a stop.
                DugHoleSettings place = settings;
                if (stationary)
                {
                    place.NpcMaxHolesPerPlace = Mathf.Min(1, place.NpcMaxHolesPerPlace);
                    place.NpcHoleScatterMetres = 0f;
                }
                added += DugHoleMath.AppendPlaceHoles(dayStartSeconds + (double)arriveHour * secondsPerGameHour,
                                                      dayStartSeconds + (double)leaveHour * secondsPerGameHour,
                                                      nowSeconds, standAt, heading, seed, place,
                                                      secondsPerDay, into);
            }
            return added;
        }
    }
}
