using System;
using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Fishing
{
    /// <summary>
    /// <b>The NPC pot boats' landings, as the market reads them</b> (plan slice S7). For a day it builds each
    /// boat's <see cref="NpcPotDay"/> (today and yesterday) and <see cref="NpcPotDayCatch"/>, the very same
    /// pure functions the presenter draws from, and sums the keepers by species at the boat's port. What the
    /// skipper carries up the ladder in the afternoon (<see cref="NpcPotLanding"/>) is exactly those keepers,
    /// so the market and the picture agree.
    ///
    /// <para>Pure in <c>(worldSeed, dayIndex)</c> plus the tide and season, which are themselves functions of
    /// seed and time: nothing is saved and nothing random is drawn here (rule 5). The last day asked is
    /// cached, the inputs it was built from included.</para>
    ///
    /// <para><b>Not yet counted:</b> the Rice Point trawler. Its day (<c>NpcTrawlDay</c>) is a track with no
    /// catch model until plan slice S9; when it gets one, it adds rows here.</para>
    /// </summary>
    public sealed class NpcFleetLandingSource : INpcFleetLandings
    {
        private readonly IReadOnlyList<NpcPotDayDef> _defs;
        private readonly Func<WeatherSeeds> _worldSeed;
        private readonly Func<double, float> _tideAt;
        private readonly Func<double> _secondsPerDay;
        private readonly Func<int, double, Season> _seasonOf;
        private readonly Func<bool> _ready;
        private readonly Func<NpcPotDayDef, Func<double, float>> _windOver;   // her own region's wind; null = never looked at

        /// <summary>Days kept built at once: the market reads a few days back for every category.</summary>
        private const int CachedDays = 16;

        private readonly Dictionary<int, List<NpcFleetLanding>> _cached = new();
        private int _cachedSeed;
        private double _cachedSecondsPerDay = double.NaN;

        /// <param name="defs">The pot days to count (null entries skipped).</param>
        /// <param name="worldSeed">The world seed, read when a day is built.</param>
        /// <param name="tideAt">Water level at a clock second (the environment's own function).</param>
        /// <param name="secondsPerDay">Clock seconds per game day.</param>
        /// <param name="seasonOf">The season of a day, given its index and its seconds per day.</param>
        /// <param name="ready">False while the inputs are not there yet: the day then adds nothing and is not cached.</param>
        public NpcFleetLandingSource(IReadOnlyList<NpcPotDayDef> defs, Func<WeatherSeeds> worldSeed, Func<double, float> tideAt,
                                     Func<double> secondsPerDay, Func<int, double, Season> seasonOf, Func<bool> ready = null,
                                     Func<NpcPotDayDef, Func<double, float>> windOver = null)
        {
            _windOver = windOver;
            _defs = defs ?? Array.Empty<NpcPotDayDef>();
            _worldSeed = worldSeed;
            _tideAt = tideAt;
            _secondsPerDay = secondsPerDay;
            _seasonOf = seasonOf;
            _ready = ready;
        }

        public void LandingsOn(int dayIndex, List<NpcFleetLanding> into)
        {
            if (into == null || dayIndex < 0) return;
            if (_ready != null && !_ready()) return;
            WeatherSeeds seed = _worldSeed != null ? _worldSeed() : 0;
            double secondsPerDay = _secondsPerDay != null ? _secondsPerDay() : GameConfig.DefaultSecondsPerDay;
            if (secondsPerDay <= 0.0) return;

            if (seed.Own != _cachedSeed || secondsPerDay != _cachedSecondsPerDay)
            {
                _cached.Clear();   // a new world or a new day length: every built day is stale
                _cachedSeed = seed.Own;
                _cachedSecondsPerDay = secondsPerDay;
            }
            if (!_cached.TryGetValue(dayIndex, out List<NpcFleetLanding> rows))
            {
                if (_cached.Count >= CachedDays) _cached.Clear();
                rows = new List<NpcFleetLanding>();
                Build(dayIndex, seed, secondsPerDay, rows);
                _cached[dayIndex] = rows;
            }
            into.AddRange(rows);
        }

        /// <summary>Every boat's keepers on <paramref name="dayIndex"/>, summed by port and species, in Def
        /// order then first-landed order (stable, so equal inputs give equal rows).</summary>
        private void Build(int dayIndex, WeatherSeeds seed, double secondsPerDay, List<NpcFleetLanding> rows)
        {
            Season season = _seasonOf != null ? _seasonOf(dayIndex, secondsPerDay) : default;
            for (int d = 0; d < _defs.Count; d++)
            {
                NpcPotDayDef def = _defs[d];
                if (def == null || NpcPotDay.Problem(def) != null) continue;
                Func<double, float> wind = _windOver?.Invoke(def);
                NpcPotDay today = NpcPotDay.Build(def, seed, dayIndex, secondsPerDay, wind);
                NpcPotDay yesterday = NpcPotDay.Build(def, seed, dayIndex - 1, secondsPerDay, wind);
                NpcPotDayCatch caught = NpcPotDayCatch.Build(def, seed, today, yesterday, season, _tideAt, secondsPerDay);
                if (caught.KeptCount == 0) continue;

                for (int pot = 0; pot < caught.PotCount; pot++)
                {
                    IReadOnlyList<NpcPotAnimal> animals = caught.Animals(pot);
                    if (animals == null) continue;
                    for (int a = 0; a < animals.Count; a++)
                    {
                        NpcPotAnimal animal = animals[a];
                        if (!animal.Keeper) continue;
                        Add(rows, def.RegionSceneName, animal.Item);
                    }
                }
            }
        }

        private static void Add(List<NpcFleetLanding> rows, string port, in CatchItem item)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                NpcFleetLanding r = rows[i];
                if (r.SpeciesId == item.SpeciesId && string.Equals(r.Port, port))
                {
                    rows[i] = new NpcFleetLanding(port, r.SpeciesId, r.Category, r.Count + 1, r.Kg + item.WeightKg);
                    return;
                }
            }
            rows.Add(new NpcFleetLanding(port, item.SpeciesId, item.Category, 1, item.WeightKg));
        }

        /// <summary>The season of a day, through the one calendar conversion (<see cref="GameCalendar"/>).</summary>
        public static Season SeasonOfDay(int dayIndex, double secondsPerDay, GameConfig config)
            => GameCalendar.AtSeconds(Math.Max(0, dayIndex) * Math.Max(0.0, secondsPerDay), config).Season;
    }

    /// <summary>
    /// <b>The fleet's landings, published at boot</b> as <see cref="GameServices.NpcFleetLandings"/>, the
    /// <see cref="ShoreCatchRegistrar"/> pattern. Reads the NPC pot day library from Resources; the seed, tide
    /// and day length are read from the live services when a day is asked, so the boot order does not matter.
    /// With no library the seam stays at its empty answer.
    /// </summary>
    public static class NpcFleetLandingRegistrar
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            var lib = Resources.Load<NpcPotDayLibrary>(NpcPotDayLibrary.ResourcesPath);
            if (lib == null || lib.Days == null || lib.Days.Length == 0) return;
            GameServices.NpcFleetLandings = new NpcFleetLandingSource(
                lib.Days,
                () => GameServices.Environment != null ? GameServices.Environment.WeatherSeeds : 0,
                t => GameServices.Environment != null ? GameServices.Environment.WaterLevelAt(t) : 0f,
                () => GameServices.SecondsPerDay,
                (day, secondsPerDay) => NpcFleetLandingSource.SeasonOfDay(day, secondsPerDay, GameServices.Config),
                () => GameServices.Environment != null,
                def => NpcPotDay.WindOver(def, GameServices.Environment));
        }
    }
}
