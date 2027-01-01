using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>One while of fog, inside one day.</summary>
    [Serializable]
    public struct FogSpell
    {
        [Tooltip("The day of the game it lies on, counting the day he lands as 1.")]
        [Min(1)] public int Day;
        [Tooltip("The hour its first thin air comes, and the hour the last of it has gone.")]
        [Range(0f, 24f)] public float FromHour, ToHour;
        [Tooltip("How thick it is at its thickest: 0 = none, 1 = nothing can be seen.")]
        [Range(0f, 1f)] public float Thickest;

        public FogSpell(int day, float fromHour, float toHour, float thickest)
        {
            Day = day;
            FromHour = fromHour;
            ToHour = toHour;
            Thickest = thickest;
        }
    }

    /// <summary>
    /// The foggy days: the first week's as written, and after it so many in each season, spread over it, one to each
    /// equal share of its days. Apart from the thick air that rain, cloud and thunder are made of
    /// (<see cref="EnvironmentSample.AirClarity"/>): changing these moves none of that, nor the wind.
    /// Worked out from (seed, day) alone, never saved.
    /// </summary>
    [Serializable]
    public class FogDaySettings
    {
        private const float HoursPerDay = 24f;
        private const int Seasons = 4;

        [Tooltip("The first week's fog, hour by hour. The same in every game.")]
        public FogSpell[] FirstWeek = { new FogSpell(5, 1.5f, 9.15f, 0.6f) };

        [Header("After the first week: foggy days in each season")]
        [Min(0)] public int EarlySpring = 5;
        [Min(0)] public int HighSummer = 4;
        [Min(0)] public int TheTurn = 4;
        [Min(0)] public int HardWinter = 3;

        [Header("What such a day's fog is like")]
        [Tooltip("It comes in between these hours.")]
        [Range(0f, 24f)] public float ComesFrom = 1f;
        [Range(0f, 24f)] public float ComesTo = 11f;
        [Tooltip("It lies this many hours at least, and at most. It never runs past midnight.")]
        [Range(0.5f, 24f)] public float HoursAtLeast = 6f;
        [Range(0.5f, 24f)] public float HoursAtMost = 11f;
        [Tooltip("The thinnest and the thickest a day's fog can be at its thickest.")]
        [Range(0f, 1f)] public float ThinnestDay = 0.5f;
        [Range(0f, 1f)] public float ThickestDay = 0.7f;
        [Tooltip("Hours it takes to close in, and to lift.")]
        [Min(0.05f)] public float EaseHours = 1.5f;

        [Header("Haze: what thick air alone does to the view, as in rain")]
        [Tooltip("How much of the thick air is seen as haze.")]
        [Range(0f, 1f)] public float HazeShare = 0.5f;
        [Tooltip("The least view haze leaves. Above what anybody calls fog.")]
        [Range(0f, 1f)] public float HazeViewAtLeast = 0.7f;

        public int DaysIn(Season season)
        {
            switch (season)
            {
                case Season.EarlySpring: return EarlySpring;
                case Season.HighSummer: return HighSummer;
                case Season.TheTurn: return TheTurn;
                default: return HardWinter;
            }
        }

        /// <summary>The fog of a day (0 = the first). False = none.</summary>
        public bool TrySpell(int day, in WeatherSeeds seeds, int daysPerSeason, int startDayOfYear, out FogSpell spell)
        {
            spell = default;
            if (day < 0) return false;
            if (day * (double)HoursPerDay < seeds.AuthoredHours)
            {
                for (int i = 0; FirstWeek != null && i < FirstWeek.Length; i++)
                    if (FirstWeek[i].Day == day + 1) { spell = FirstWeek[i]; return true; }
                return false;
            }

            int length = Math.Max(1, daysPerSeason), ofYear = Math.Max(0, startDayOfYear) + day;
            int season = ofYear / length, at = ofYear % length;
            int days = Mathf.Clamp(DaysIn((Season)(season % Seasons)), 0, length);
            if (days == 0) return false;
            // The season's days in as many shares as it has foggy ones, and one day drawn from each.
            int share = at * days / length;
            int from = (share * length + days - 1) / days, to = ((share + 1) * length + days - 1) / days;
            int draw = season * length + share;
            if (at != from + (int)(Drawn(seeds.Own, draw, 1) * (to - from))) return false;

            float hours = Mathf.Lerp(HoursAtLeast, HoursAtMost, Drawn(seeds.Own, draw, 2));
            float comes = Mathf.Min(Mathf.Lerp(ComesFrom, ComesTo, Drawn(seeds.Own, draw, 3)), HoursPerDay - hours);
            comes = Mathf.Max(0f, comes);
            spell = new FogSpell(day + 1, comes, Mathf.Min(HoursPerDay, comes + hours),
                                 Mathf.Lerp(ThinnestDay, ThickestDay, Drawn(seeds.Own, draw, 4)));
            return true;
        }

        /// <summary>How thick the fog is at an in-game hour, 0 none .. 1.</summary>
        public float Fog01(double hours, in WeatherSeeds seeds, int daysPerSeason, int startDayOfYear)
        {
            int day = (int)Math.Floor(hours / HoursPerDay);
            if (!TrySpell(day, in seeds, daysPerSeason, startDayOfYear, out FogSpell spell)) return 0f;
            float hour = (float)(hours - day * (double)HoursPerDay);
            float t = Mathf.Clamp01(Mathf.Min(hour - spell.FromHour, spell.ToHour - hour) / Mathf.Max(0.05f, EaseHours));
            return Mathf.Clamp01(spell.Thickest) * t * t * (3f - 2f * t);
        }

        /// <summary>How far he can see, 0..1: the fog, or the haze of the thick air, whichever is less.</summary>
        public float View01(float fog01, float airClarity) =>
            Mathf.Min(1f - Mathf.Clamp01(fog01), Mathf.Max(HazeViewAtLeast, 1f - HazeShare * (1f - Mathf.Clamp01(airClarity))));

        /// <summary>0 up to but never 1, from (seed, which day, which question).</summary>
        private static float Drawn(int seed, int n, int asked)
        {
            unchecked
            {
                uint h = (uint)seed * 2654435761u ^ (uint)n * 2246822519u ^ (uint)asked * 3266489917u;
                h = (h ^ (h >> 15)) * 2246822519u;
                h = (h ^ (h >> 13)) * 3266489917u;
                h ^= h >> 16;
                return (h & 0xffffff) / 16777216f;
            }
        }
    }
}
