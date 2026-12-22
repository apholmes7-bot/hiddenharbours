using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// How much snow sits in the trees on a given day: 0 (bare) .. 1 (every branch that can hold snow
    /// holds it). The base curve is shared by branches, ground and roofs.
    ///
    /// <para><b>A pure function of the calendar.</b> <c>(Season, DayOfSeason)</c> plus the owner's
    /// tunables in, one float out — no clock read, no RNG, no state. The world is
    /// <c>(worldSeed, gameTime)</c> (CLAUDE.md rule 5), so the snow is RECOMPUTED from the day the clock
    /// is on and never saved: a load lands on the day it was saved and the trees wear that day's snow.</para>
    ///
    /// <para><b>The shape</b> is one year on one line. Bare through High Summer; the first snow settles
    /// on <see cref="FoliageSnowSettings.FirstSnowDayOfTheTurn"/> and the cover climbs a step a day for
    /// <see cref="FoliageSnowSettings.SnowfallDays"/> days; full through Hard Winter; the melt starts on
    /// <see cref="FoliageSnowSettings.MeltStartDayOfEarlySpring"/> and takes
    /// <see cref="FoliageSnowSettings.MeltDays"/> days to bare the branches. A step a day, because the
    /// consumer is published once a day (<c>FoliageSnowBridge</c>) — the curve never needs the hour.</para>
    ///
    /// <para><b>Continuous for any tuning.</b> The melt starts from whatever cover the winter actually
    /// reached (a late first snow can leave Hard Winter short of full), and it can never run past the
    /// next first snow, so the value never jumps at a season boundary or at the turn of the year.</para>
    /// </summary>
    public static class FoliageSnowMath
    {
        private const int SeasonsPerYear = 4;

        /// <summary>
        /// The tree snow cover for a calendar day, 0..1.
        /// </summary>
        /// <param name="season">The clock's season.</param>
        /// <param name="dayOfSeason">The clock's 1-based day of the season. Clamped into 1..<paramref name="daysPerSeason"/>.</param>
        /// <param name="daysPerSeason">The calendar's season length (<c>GameConfig.DaysPerSeason</c>, 28 in canon).</param>
        /// <param name="settings">The owner's curve.</param>
        public static float Coverage(Season season, int dayOfSeason, int daysPerSeason,
                                     in FoliageSnowSettings settings)
        {
            int dps = Math.Max(1, daysPerSeason);
            int s = Mathf.Clamp((int)season, 0, SeasonsPerYear - 1);
            int d = Mathf.Clamp(dayOfSeason, 1, dps);
            int t = s * dps + (d - 1);                       // 0-based day of the year

            int snowfall = Math.Max(1, settings.SnowfallDays);
            int firstSnow = (int)Season.TheTurn * dps + (Mathf.Clamp(settings.FirstSnowDayOfTheTurn, 1, dps) - 1);

            if (t >= firstSnow)
                return Rise(t, firstSnow, snowfall);

            // Before the first snow of the year is the tail of LAST winter: start the melt from the cover
            // that winter reached on its final day, not from an assumed 1.
            float peak = Rise(SeasonsPerYear * dps - 1, firstSnow, snowfall);
            int meltStart = (int)Season.EarlySpring * dps + (Mathf.Clamp(settings.MeltStartDayOfEarlySpring, 1, dps) - 1);
            if (t < meltStart) return peak;

            // The melt is done by the day before the first snow at the latest, so the curve cannot jump
            // back up from a half-melted value when the autumn begins.
            int melt = Math.Min(Math.Max(1, settings.MeltDays), firstSnow - meltStart);
            float left = 1f - (t - meltStart + 1) / (float)melt;
            return peak * Mathf.Clamp01(left);
        }

        /// <summary>The same curve read off a clock, for the publishers. A null clock is bare (0).</summary>
        public static float Coverage(IGameClock clock, int daysPerSeason, in FoliageSnowSettings settings)
            => clock == null ? 0f : Coverage(clock.Season, clock.DayOfSeason, daysPerSeason, settings);

        // One mild day inside each interval, leaving a cold day at either end. Hash the
        // interval, not the day: every winter gets a few thaws without long random runs.
        public static DailySnow ForDay(int seed, int year, Season season, int day, int days,
                                       in FoliageSnowSettings settings)
        {
            float cover = Coverage(season, day, days, settings);
            if (season != Season.HardWinter || settings.ThawInterval < 3 || cover <= 0f)
                return new DailySnow(cover, false);

            int interval = (day - 1) / settings.ThawInterval;
            uint hash = unchecked((uint)seed ^ (uint)year * 0x9e3779b9u ^ (uint)interval * 0x85ebca6bu);
            hash = unchecked((hash ^ (hash >> 16)) * 0x7feb352du);
            hash ^= hash >> 15;
            int mildDay = 2 + (int)(hash % (uint)(settings.ThawInterval - 2));
            bool thaw = (day - 1) % settings.ThawInterval + 1 == mildDay;
            return new DailySnow(thaw ? cover * Mathf.Clamp01(settings.ThawCover) : cover, thaw);
        }

        private static float Rise(int t, int firstSnow, int snowfall)
            => Mathf.Clamp01((t - firstSnow + 1) / (float)snowfall);
    }

    [Serializable]
    public struct SnowfallSettings
    {
        [Min(1)] public int DesktopFlakes, MobileFlakes;
        [Range(0, 1)] public float SteadyRain, BlizzardRain, LooseCover, ThawRain, VeilOpacity;
        [Min(0)] public float BlowingWind, BlizzardWind, FallSpeed, WindResponse, BlowingResponse;
        [Min(1)] public float StreakPixels;
        [Range(0, 1)] public float FlurryDensity, SteadyDensity, LampMix;
        public Color NightFlake, DayFlake;
        public static SnowfallSettings Default => new SnowfallSettings
        {
            DesktopFlakes = 480, MobileFlakes = 180,
            FlurryDensity = 0.56f, SteadyDensity = 0.8f, LampMix = 0.55f,
            NightFlake = new Color(0.66f, 0.76f, 0.86f), DayFlake = new Color(0.94f, 0.98f, 1f),
            SteadyRain = 0.09f, BlizzardRain = 0.35f, LooseCover = 0.6f, ThawRain = 0.22f,
            VeilOpacity = 0.34f, BlowingWind = 8, BlizzardWind = 13, FallSpeed = 1.25f,
            WindResponse = 0.22f, BlowingResponse = 0.7f, StreakPixels = 6
        };
    }

    public readonly struct DailySnow
    {
        public readonly float Cover;
        public readonly bool Thaw;

        public DailySnow(float cover, bool thaw) { Cover = cover; Thaw = thaw; }
    }

    /// <summary>
    /// The owner's tree-snow calendar (<see cref="FoliageSnowMath"/>). Days, not fractions, because the
    /// owner reads the calendar in days — "the first snow is the 19th of The Turn".
    /// </summary>
    [Serializable]
    public struct FoliageSnowSettings
    {
        [Tooltip("The day of The Turn on which the first snow settles in the trees. The cover climbs a " +
                 "step a day from here. 19 puts the first snow in the last third of the autumn.")]
        [Min(1)] public int FirstSnowDayOfTheTurn;

        [Tooltip("How many days the cover takes to build, counting the first-snow day. 11 from the 19th " +
                 "of The Turn reaches full cover on the first day of Hard Winter. Conifers load up at 60% " +
                 "cover (a ruled jump, not a fade), which this default lands on the 25th of The Turn.")]
        [Min(1)] public int SnowfallDays;

        [Tooltip("The day of Early Spring on which the melt begins. Every day before it keeps the winter's " +
                 "full cover.")]
        [Min(1)] public int MeltStartDayOfEarlySpring;

        [Tooltip("How many days the melt takes to bare the branches, counting its first day. 28 from the " +
                 "1st of Early Spring leaves the trees bare on the last day of spring.")]
        [Min(1)] public int MeltDays;

        [Tooltip("Days per mild spell in Hard Winter. Below 3 disables thaws.")]
        [Min(0)] public int ThawInterval;
        [Range(0, 1)] public float ThawCover;

        [Header("Snow on the coast")]
        public float SpringHighWater;
        [Min(0)] public float TideMargin;
        [Min(0.1f)] public float DriftMetres;
        [Min(0f)] public float BuriedPlantMetres;
        [Range(0, 1)] public float SandCover, StoneCover, TrackWeight;
        public Color SnowShade, SnowMiddle, SnowLight;
        [Range(0, 1)] public float RoofOpacity, DeckOpacity, ClearedFraction, MinFacetUp;
        public Color DuskSnow;

        /// <summary>
        /// The proposed default (the owner rules the shape): bare through High Summer, first snow on the
        /// 19th of The Turn, full cover from the 1st of Hard Winter and through it, then a slow melt that
        /// bares the trees by the end of Early Spring.
        /// </summary>
        public static FoliageSnowSettings Default => new FoliageSnowSettings
        {
            FirstSnowDayOfTheTurn = 19,
            SnowfallDays = 11,
            MeltStartDayOfEarlySpring = 1,
            MeltDays = 28,
            ThawInterval = 14,
            ThawCover = 0.38f,
            SpringHighWater = 2.2f,
            TideMargin = 0.16f,
            DriftMetres = 4.5f,
            BuriedPlantMetres = 0.32f,
            SandCover = 0.94f, StoneCover = 0.48f, TrackWeight = 0.28f,
            RoofOpacity = 0.73f, DeckOpacity = 0.65f, ClearedFraction = 0.31f, MinFacetUp = 0.45f,
            DuskSnow = new Color32(149, 198, 255, 255),
            SnowShade = new Color32(195, 213, 224, 255),
            SnowMiddle = new Color32(211, 226, 232, 255),
            SnowLight = new Color32(247, 251, 255, 255),
        };
    }
}
