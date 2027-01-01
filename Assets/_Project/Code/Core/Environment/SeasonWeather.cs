using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>What a season makes of the weather: how strongly the same wind and the same storms come through,
    /// and how readily the same damp turns to fog. 1, 1 and 0 leave it as it is.</summary>
    [Serializable]
    public struct SeasonWeather
    {
        [Tooltip("Multiplies the everyday wind and its gusts. 1 = as the region's wind profile has it.")]
        [Range(0f, 3f)] public float Wind;
        [Tooltip("Multiplies the storms that pass over. 1 = as the region's wind profile has them.")]
        [Range(0f, 3f)] public float Storm;
        [Tooltip("Added to the thick air. Above 0 = cloudier and wetter: rain needs thick air and wind. Foggy days are counted in Fog Days.")]
        [Range(-0.5f, 0.5f)] public float Fog;
        [Tooltip("A new game must hold at least one gale in this season; else another seed is drawn.")]
        public bool MustBlow;

        public SeasonWeather(float wind, float storm, float fog, bool mustBlow)
        {
            Wind = wind;
            Storm = storm;
            Fog = fog;
            MustBlow = mustBlow;
        }

        public static SeasonWeather None => new SeasonWeather(1f, 1f, 0f, true);
    }

    /// <summary>The weather's seasons, on <see cref="GameConfig"/>, to be tuned there.</summary>
    [Serializable]
    public class SeasonWeatherSettings
    {
        [Tooltip("Each season's numbers hold at its middle, and pass smoothly to the next one's by the middle of that.")]
        public SeasonWeather EarlySpring = new SeasonWeather(0.95f, 0.70f, 0.12f, false);
        public SeasonWeather HighSummer = new SeasonWeather(0.85f, 0.45f, 0.02f, false);
        public SeasonWeather TheTurn = new SeasonWeather(1.00f, 0.95f, -0.06f, true);
        public SeasonWeather HardWinter = new SeasonWeather(1.10f, 1.40f, -0.08f, true);
        [Tooltip("Hours over which the seasons come in, once the first week's written weather ends.")]
        [Min(0f)] public float ComeInOverHours = 24f;

        [Header("The first month of a game")]
        [Tooltip("Added to the storms from this day of the first year ...")]
        [Range(0f, 2f)] public float FirstMonthStorm = 0.10f;
        [Min(1)] public int FirstMonthStormFromDay = 10;
        [Tooltip("... to the end of this one. The first month's rule on gales ends with it too.")]
        [Min(1)] public int FirstMonthToDay = 28;
        [Tooltip("Hours over which that comes and goes.")]
        [Min(0f)] public float FirstMonthEaseHours = 24f;
        [Tooltip("Days from the end of one gale to the next in the first month, at the least.")]
        [Min(0f)] public float FirstMonthDaysBetweenGales = 7f;
        [Tooltip("Hours below the gale's wind after which the next is another gale.")]
        [Min(0f)] public float GaleIsOverAfterHours = 12f;

        public SeasonWeather Of(Season season)
        {
            switch (season)
            {
                case Season.EarlySpring: return EarlySpring;
                case Season.HighSummer: return HighSummer;
                case Season.TheTurn: return TheTurn;
                default: return HardWinter;
            }
        }
    }

    /// <summary>
    /// The year a game's weather runs through: the seasons' numbers and the calendar they stand on. Pure in the
    /// hour, like everything else of the weather, so nothing of it is saved. The default one has no seasons.
    /// </summary>
    public readonly struct WeatherYear
    {
        private const int Seasons = 4;

        public readonly SeasonWeatherSettings Settings;
        /// <summary>Day of the year (0 = the first of spring) on which a game starts.</summary>
        public readonly int StartDayOfYear;
        public readonly int DaysPerSeason;

        public WeatherYear(SeasonWeatherSettings settings, int startDayOfYear, int daysPerSeason)
        {
            Settings = settings;
            StartDayOfYear = startDayOfYear;
            DaysPerSeason = Math.Max(1, daysPerSeason);
        }

        public bool HasSeasons => Settings != null;

        /// <summary>The numbers in force at an in-game hour of a game whose written weather ends at
        /// <paramref name="writtenHours"/>.</summary>
        public SeasonWeather At(double hours, double writtenHours)
        {
            if (Settings == null || hours <= writtenHours) return SeasonWeather.None;
            double middles = (hours / 24.0 + StartDayOfYear) / DaysPerSeason - 0.5;
            double whole = Math.Floor(middles);
            int from = (int)(((long)whole % Seasons + Seasons) % Seasons);
            SeasonWeather a = Settings.Of((Season)from), b = Settings.Of((Season)((from + 1) % Seasons));
            float way = Smooth((float)(middles - whole));
            float come = Settings.ComeInOverHours > 0f ? Smooth((float)((hours - writtenHours) / Settings.ComeInOverHours)) : 1f;
            return new SeasonWeather(
                1f + (a.Wind + (b.Wind - a.Wind) * way - 1f) * come,
                1f + (a.Storm + (b.Storm - a.Storm) * way - 1f) * come + Settings.FirstMonthStorm * FirstMonth(hours),
                (a.Fog + (b.Fog - a.Fog) * way) * come, true);
        }

        /// <summary>Must the season this day lies in (0 = the first of the game) hold a gale?</summary>
        public bool MustBlow(int day) =>
            Settings == null || Settings.Of(GameCalendar.AtDay(day, DaysPerSeason, StartDayOfYear).Season).MustBlow;

        private float FirstMonth(double hours)
        {
            double from = (Settings.FirstMonthStormFromDay - 1) * 24.0, to = Settings.FirstMonthToDay * 24.0;
            if (hours <= from || hours >= to) return 0f;
            return Settings.FirstMonthEaseHours > 0f
                ? Smooth((float)(Math.Min(hours - from, to - hours) / Settings.FirstMonthEaseHours)) : 1f;
        }

        private static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}