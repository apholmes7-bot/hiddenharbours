using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>What a hard wind looks like</b>, apart from the sea: how far plants lie over and shake, how a boat
    /// jerks at her line, how passing spray darkens a lamp by the water, how much blown wet flies. One wind scale
    /// for all of it, so everything gets up together: nothing under <see cref="StartsAtWind"/>, all of it from
    /// <see cref="FullAtWind"/>.
    ///
    /// <para>Pictures only. Nothing here moves a body, a tide or a wave, and nothing is saved.</para>
    /// </summary>
    [Serializable]
    public struct GaleLookSettings
    {
        [Tooltip("Under this wind (metres per second) nothing here shows: the picture is the ordinary one.")]
        [Min(0f)] public float StartsAtWind;
        [Tooltip("From this wind all of it shows at full strength.")]
        [Min(0f)] public float FullAtWind;

        [Header("Plants and smoke")]
        [Tooltip("How much further the tip of a grass tuft or a flower lies over in a full gale, metres.")]
        [Min(0f)] public float PlantLeanMetres;
        [Tooltip("How far that tip shakes back and forth, metres.")]
        [Min(0f)] public float PlantShakeMetres;
        [Tooltip("How much further a tree's crown lies over in a full gale, metres.")]
        [Min(0f)] public float TreeLeanMetres;
        [Tooltip("How far a tree's crown shakes, metres.")]
        [Min(0f)] public float TreeShakeMetres;
        [Tooltip("How much harder chimney smoke is torn sideways in a full gale (1 = twice the ordinary bend).")]
        [Min(0f)] public float SmokeBend;

        [Header("Boats at their lines")]
        [Tooltip("How far a small boat lying at her line is thrown back before the line checks her, metres. The " +
                 "picture only: where she counts as lying never moves.")]
        [Min(0f)] public float BoatSurgeMetres;
        [Tooltip("How far her head is thrown to either side, degrees.")]
        [Range(0f, 20f)] public float BoatYawDegrees;
        [Tooltip("Seconds from one jerk at the line to the next, about: each has its own length inside it.")]
        [Min(0.2f)] public float BoatBeatSeconds;
        [Tooltip("How fast she takes up a new wind: shares of the whole a second.")]
        [Min(0.01f)] public float BoatEasePerSecond;
        [Tooltip("How fast she comes to rest when he steps aboard: 4 is a quarter of a second.")]
        [Min(0.1f)] public float BoatSettlePerSecond;

        [Header("Lamps and spray by the water")]
        [Tooltip("How much of a waterside lamp's light a sheet of passing spray takes at most (0 to 1).")]
        [Range(0f, 1f)] public float LampSprayDim;
        [Tooltip("A lamp with water within this many metres gets spray across it.")]
        [Min(0f)] public float LampWatersideMetres;
        [Tooltip("Most streaks of blown wet alive at once.")]
        [Range(0, 512)] public int StreakCount;
        [Tooltip("Streaks a second while a puff strikes, in a full gale, over all the places it strikes at.")]
        [Min(0f)] public float StreaksPerSecond;
        [Tooltip("Longest streak, game pixels.")]
        [Range(2, 32)] public int StreakPixels;
        [Tooltip("How solid a streak is inside a lamp's light.")]
        [Range(0f, 1f)] public float StreakAlphaLit;
        [Tooltip("How solid a streak is outside it.")]
        [Range(0f, 1f)] public float StreakAlphaUnlit;

        [Tooltip("How much sooner chimney smoke is torn off and gone in the full gale.")]
        [Min(0f)] public float SmokeHurry;
        [Tooltip("How many times thicker chimney smoke shows in the full gale.")]
        [Min(0f)] public float SmokeThickness;
        [Tooltip("The wet's colour by day; the hour's light is laid over it.")]
        public Color WetByDay;
        [Tooltip("What a lamp's light adds to it. Keep it cool and dim, or it reads as sparks.")]
        public Color WetByLamp;
        [Tooltip("What it shows with no light on it at all; the hour's light comes on top.")]
        public Color WetInTheDark;
        [Tooltip("How much of the lamp's own colour it takes.")]
        [Range(0f, 1f)] public float WetLampTint;
        [Tooltip("Heavier drops that jump at each place a hard puff strikes.")]
        [Range(0, 16)] public int DropsPerSlap;
        [Tooltip("Seconds between one gust and the next, about.")]
        [Min(0.1f)] public float GustSeconds;
        [Tooltip("How hard a gust must be (0 to 1) before spray is struck off the pier and the shore.")]
        [Range(0f, 1f)] public float SlapGust;
        [Tooltip("At least this long between one sea along the edge and the next, so the air settles in between.")]
        [Min(0f)] public float SlapEverySeconds;
        [Tooltip("How long a sea takes to run along the edge in view, from the first stretch it strikes to the last.")]
        [Min(0f)] public float SlapSweepSeconds;
        [Tooltip("How long one strike throws spray up.")]
        [Min(0.05f)] public float SlapSeconds;
        [Tooltip("How many places along the pier's weather side and the shore line one sea strikes.")]
        [Range(1, 16)] public int SlapPlaces;
        [Tooltip("How fast spray falls again, metres per second each second.")]
        [Min(0f)] public float DropGravity;
        [Tooltip("How much closer chimney puffs follow each other in the full gale, so the torn plume stays joined.")]
        [Min(0f)] public float SmokeCrowd;

        public static GaleLookSettings Default => new GaleLookSettings
        {
            StartsAtWind = 6f, FullAtWind = 12f,
            PlantLeanMetres = 0.32f, PlantShakeMetres = 0.12f,
            TreeLeanMetres = 0.5f, TreeShakeMetres = 0.15f,
            SmokeBend = 3.5f,
            BoatSurgeMetres = 0.35f, BoatYawDegrees = 6f, BoatBeatSeconds = 3.1f, BoatEasePerSecond = 0.5f, BoatSettlePerSecond = 4f,
            LampSprayDim = 0.45f, LampWatersideMetres = 7f,
            StreakCount = 320, StreaksPerSecond = 320f, SmokeHurry = 1f, SmokeThickness = 1.5f, SmokeCrowd = 4f, StreakPixels = 12,
            StreakAlphaLit = 0.95f, StreakAlphaUnlit = 0.85f,
            WetByDay = new Color(0.72f, 0.78f, 0.8f, 1f), WetByLamp = new Color(0.14f, 0.13f, 0.11f, 1f),
            WetInTheDark = new Color(0.14f, 0.18f, 0.2f, 1f), WetLampTint = 0.15f, DropsPerSlap = 7,
            GustSeconds = 0.9f, SlapGust = 0.22f, SlapEverySeconds = 1.2f, SlapSweepSeconds = 1f, SlapSeconds = 0.45f, SlapPlaces = 8, DropGravity = 7f,
        };

        /// <summary>How much of it shows at a wind: 0 up to the start, climbing evenly to 1.</summary>
        public float Strength01(float windMs)
            => FullAtWind <= StartsAtWind ? (windMs > StartsAtWind ? 1f : 0f)
                                          : Mathf.Clamp01((windMs - StartsAtWind) / (FullAtWind - StartsAtWind));
    }

    /// <summary>The uneven beat of a hard wind. Pure functions of a time and a seed: no state, no allocation.</summary>
    public static class GaleBeat
    {
        /// <summary>0..1, a gust going by: mostly low, now and then a hard one, never on a regular beat.
        /// <paramref name="every"/>: seconds from one to the next (<see cref="GaleLookSettings.GustSeconds"/>).</summary>
        public static float Gust01(double seconds, int seed, float every)
        {
            double t = seconds / Math.Max(0.1, every);
            int k = (int)Math.Floor(t);
            float f = Mathf.SmoothStep(0f, 1f, (float)(t - k));
            float v = Mathf.Lerp(Unit(k, seed), Unit(k + 1, seed), f);
            return v * v;
        }

        /// <summary>
        /// A boat at her line: 0 at rest, thrown back to 1, checked hard by the line, a small rebound, still.
        /// Each jerk has its own length and weight. <paramref name="side"/> is which way her head is thrown,
        /// -1..1, over the same jerk. <paramref name="every"/>: seconds from one to the next
        /// (<see cref="GaleLookSettings.BoatBeatSeconds"/>).
        /// </summary>
        public static float Jerk01(double seconds, int seed, float every, out float side)
        {
            double t = seconds / Math.Max(0.2, every) + Unit(seed, 17);
            int k = (int)Math.Floor(t);
            float u = (float)(t - k);
            float weight = 0.35f + 0.65f * Unit(k, seed);
            float start = 0.3f * Unit(k, seed + 1);           // she does not start on the beat
            float p = Mathf.Clamp01((u - start) / (1f - start));
            float back;
            if (p < 0.55f) back = Mathf.SmoothStep(0f, 1f, p / 0.55f);                 // the wind takes her
            else if (p < 0.68f) back = Mathf.Lerp(1f, 0.12f, (p - 0.55f) / 0.13f);     // the line checks her
            else if (p < 0.82f) back = Mathf.Lerp(0.12f, 0.3f, Mathf.Sin((p - 0.68f) / 0.14f * Mathf.PI * 0.5f));
            else back = Mathf.SmoothStep(0.3f, 0f, (p - 0.82f) / 0.18f);
            side = (Unit(k, seed + 2) * 2f - 1f) * back * weight;
            return back * weight;
        }

        private static float Unit(int a, int b)
        {
            unchecked
            {
                uint h = (uint)a * 0x27D4EB2Fu ^ (uint)b * 0x165667B1u;
                h ^= h >> 15; h *= 0x85EBCA77u; h ^= h >> 13; h *= 0xC2B2AE3Du; h ^= h >> 16;
                return (h >> 8) / 16777216f;
            }
        }
    }
}