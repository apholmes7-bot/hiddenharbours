using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// The days of a street's passers-by, who walk under this object: the ordinary one, the one a routine sets for a weekday, and either of
    /// them with everybody gone home for as long as a gale blows. All of it follows from the seed and the clock, and nothing is saved.
    /// Whoever walks elsewhere is left to the day source that was there before.
    /// </summary>
    [DisallowMultipleComponent, RequireComponent(typeof(RoutineStations))]
    public sealed class PassersByDays : MonoBehaviour, IRoutineDaySource
    {
        /// <summary>How finely a day is asked for its wind.</summary>
        public const float StepHours = 0.25f;

        /// <summary>An outing is worth making for this many game hours at the place; with less than that before the walk home from a gale, it is not made.</summary>
        public const float StayHours = 0.5f;

        [Tooltip("They are off the street this many game hours before a gale comes on, and stay in as long after it.")]
        [SerializeField, Min(0f)] float _leadHours = 0.5f;

        IRoutineDaySource _before;
        IEnvironmentService _environment;
        int _version = 1, _beforeVersion;

        public int Version
        {
            get
            {
                int before = _before != null ? _before.Version : 0;
                if (before != _beforeVersion || !ReferenceEquals(_environment, GameServices.Environment))
                {
                    _beforeVersion = before;
                    _environment = GameServices.Environment;
                    _version++;
                }
                return _version;
            }
        }

        void OnEnable()
        {
            _before = VillagerRoutine.DaySource;
            VillagerRoutine.DaySource = this;
        }

        void OnDisable()
        {
            if (ReferenceEquals(VillagerRoutine.DaySource, this)) VillagerRoutine.DaySource = _before is Object gone && gone == null ? null : _before;
            _before = null;
        }

        public RoutinePlan PlanDay(VillagerRoutine villager, int dayIndex, float secondsPerGameHour, out BuildingInterior[] blockInteriors)
        {
            blockInteriors = null;
            if (villager == null || !villager.transform.IsChildOf(transform))
                return _before != null ? _before.PlanDay(villager, dayIndex, secondsPerGameHour, out blockInteriors) : null;

            IEnvironmentService environment = GameServices.Environment;
            RoutineDef routine = villager.Routine;
            RoutineStop[] stops = villager.AuthoredStops;
            if (environment == null || routine == null || stops == null || stops.Length < 2) return null;

            RoutineStop home = stops[stops.Length - 1];
            RoutineEntry[] entries = RoutineLegs.EntriesFor(routine, dayIndex, GameServices.Config != null ? GameServices.Config.DaysPerWeek : (int)Weekday.Sunday + 1, out int weekly);
            bool changed = weekly >= 0;
            if (changed)
            {
                var hours = new float[entries.Length];
                RoutineLegs.DepartureHours(routine, entries, weekly, dayIndex, environment.WorldSeed, hours);
                stops = RoutinePlanner.OwnRegionStops(routine, entries, hours, GetComponent<RoutineStations>(), out string problem);
                if (stops == null || stops.Length < 2) { Debug.LogWarning("[PassersByDays] " + routine.Id + ": " + problem, this); return null; }
            }
            if (environment is IWaveWindSource wind)
            {
                RoutineStop[] kept = HomeInAGale(stops, home, GaleOn(wind, dayIndex, secondsPerGameHour), _leadHours, WalksOf(routine, villager.Lanes, secondsPerGameHour));
                changed |= !ReferenceEquals(kept, stops);
                stops = kept;
            }
            if (!changed) return null;
            return RoutinePlanner.BuildFromStops(routine.Id, stops, villager.Lanes, routine.WalkSpeedMetresPerSecond, routine.CatchUpSpeedMetresPerSecond,
                                                 out blockInteriors, out string _, secondsPerGameHour);
        }

        /// <summary>How many game hours <paramref name="routine"/>'s person walks from one place to another.</summary>
        public static System.Func<RoutineStop, RoutineStop, float> WalksOf(RoutineDef routine, RoutineLanes lanes, float secondsPerGameHour) => (from, to) =>
        {
            if (from.Station.Id == to.Station.Id) return 0f;
            from.DepartureHour = 0f; to.DepartureHour = RoutineSchedule.HoursPerDay / 2f; to.ArriveBy = false;
            RoutinePlan walk = RoutinePlanner.BuildFromStops(routine.Id, new[] { from, to }, lanes, routine.WalkSpeedMetresPerSecond, routine.CatchUpSpeedMetresPerSecond, out _, out _, secondsPerGameHour);
            return walk != null ? walk.TravelHours(1, secondsPerGameHour) : 0f;
        };

        /// <summary>Whether a gale blows at an hour of this day (past 24 is the next one). Asked of the wind's own law, so it follows from the seed and the clock; anything short of a gale is no reason to go in.</summary>
        public static System.Func<float, bool> GaleOn(IWaveWindSource wind, int dayIndex, float secondsPerGameHour)
        {
            double start = (double)dayIndex * secondsPerGameHour * RoutineSchedule.HoursPerDay;
            return hour => wind.WaveWindAt(start + (double)hour * secondsPerGameHour).SeaState01 >= (int)SeaState.Gale / (float)(int)SeaState.Storm;
        }

        /// <summary>
        /// The day with everybody at <paramref name="home"/> while <paramref name="gale"/> blows; the very same stops on a day without one.
        /// They are through the door by then, however far they walk: an outing they could not be back from, by <paramref name="walkHours"/> there
        /// and home, is not made. Everything that fits is.
        /// </summary>
        public static RoutineStop[] HomeInAGale(RoutineStop[] stops, RoutineStop home, System.Func<float, bool> gale, float leadHours, System.Func<RoutineStop, RoutineStop, float> walkHours)
        {
            int steps = Mathf.RoundToInt(RoutineSchedule.HoursPerDay / StepHours), lead = Mathf.CeilToInt(leadHours / StepHours);
            var blows = new bool[steps];
            bool any = false;
            for (int i = 0; i < steps + lead; i++)
            {
                if (!gale(i * StepHours)) continue;
                any = true;
                for (int k = Mathf.Max(0, i - lead); k <= Mathf.Min(steps - 1, i + lead); k++) blows[k] = true;
            }
            if (!any) return stops;

            var hours = new float[stops.Length];
            for (int i = 0; i < stops.Length; i++) hours[i] = stops[i].DepartureHour;
            var day = new List<RoutineStop>();
            string last = null;
            void Go(RoutineStop to, float hour)
            {
                if (to.Station.Id == last) return;
                last = to.Station.Id;
                to.DepartureHour = hour;
                day.Add(to);
            }
            for (int i = 0; i < steps; i++)
            {
                float hour = i * StepHours;
                if (blows[i])
                {
                    if (i > 0 && !blows[i - 1])
                    {
                        // already for home at their own hour, but not to be there in time: they set off sooner
                        if (day.Count > 1 && day[^1].Station.Id == home.Station.Id && day[^1].DepartureHour + walkHours(day[^2], home) > hour) day.RemoveAt(day.Count - 1);
                        while (day.Count > 1 && day[^1].Station.Id != home.Station.Id && day[^1].DepartureHour + walkHours(day[^2], day[^1]) + StayHours + walkHours(day[^1], home) > hour)
                            day.RemoveAt(day.Count - 1);
                    }
                    last = day.Count > 0 ? day[^1].Station.Id : null;
                    RoutineStop indoors = home;
                    indoors.ArriveBy = i > 0;
                    Go(indoors, hour);
                    continue;
                }
                if (i == 0 || blows[i - 1]) Go(stops[RoutineSchedule.BlockIndexAt(hour, hours)], hour);
                for (int s = 0; s < stops.Length; s++) if (hours[s] >= hour && hours[s] < hour + StepHours) Go(stops[s], hours[s]);
            }
            // a day needs two places to be: one spent wholly indoors has the same one twice
            if (day.Count == 1) { RoutineStop again = day[0]; again.DepartureHour = RoutineSchedule.HoursPerDay / 2f; day.Add(again); }
            return day.ToArray();
        }
    }
}
