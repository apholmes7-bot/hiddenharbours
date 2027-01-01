using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>How the player wants the flashes: as they are, softer, or none. The thunder stays.</summary>
    public enum StormFlashes { Full = 0, Soft = 1, Off = 2 }

    /// <summary>One strike the sky could make: when, how far off, which way, and whether a bolt is drawn.</summary>
    public readonly struct LightningStrike
    {
        public readonly double AtSeconds;
        public readonly float DistanceMetres;
        /// <summary>To the left (-1) or right (1) of the weather's own direction.</summary>
        public readonly float Aside;
        /// <summary>0 .. 1: the strike comes when the storm's chance is over this.</summary>
        public readonly float Roll;
        public readonly bool Bolt;
        public readonly int Seed;

        public LightningStrike(double atSeconds, float distanceMetres, float aside, float roll, bool bolt, int seed)
        {
            AtSeconds = atSeconds; DistanceMetres = distanceMetres; Aside = aside; Roll = roll; Bolt = bolt; Seed = seed;
        }
    }

    /// <summary>Lightning has just been drawn (or would have been, with the flashes turned off): the thunder follows
    /// by the distance. Presentation only.</summary>
    public readonly struct LightningSeen
    {
        public readonly LightningStrike Strike;
        /// <summary>Unit direction from the player toward it.</summary>
        public readonly Vector2 Toward;
        /// <summary>Seconds until it is heard.</summary>
        public readonly float ThunderAfterSeconds;

        public LightningSeen(LightningStrike strike, Vector2 toward, float thunderAfterSeconds)
        {
            Strike = strike; Toward = toward; ThunderAfterSeconds = thunderAfterSeconds;
        }
    }

    /// <summary>
    /// When lightning comes, as pure functions of (world seed, game time) and the weather then: no state, no chance,
    /// nothing saved. The game's seconds are cut in slots; a slot may hold one strike, and whether it is seen is the
    /// storm's own strength against that strike's roll.
    /// </summary>
    public static class LightningMath
    {
        /// <summary>No setting brings two flashes closer together than this, in real seconds.</summary>
        public const float GapFloorSeconds = 1f;

        /// <summary>How much of the worst of a storm it is: 0 unless it both rains hard and blows hard.</summary>
        public static float Storm01(float rain01, float windMs, StormLightningDef d)
            => Over(rain01, d.RainFrom, d.RainFull) * Over(windMs, d.WindFrom, d.WindFull);

        private static float Over(float x, float from, float full)
        {
            if (full <= from) return x >= full ? 1f : 0f;
            float t = Mathf.Clamp01((x - from) / (full - from));
            return t * t * (3f - 2f * t);
        }

        public static long SlotOf(double seconds, StormLightningDef d) => (long)Math.Floor(seconds / Math.Max(4.0, d.SlotSeconds));

        /// <summary>The one strike a slot could hold.</summary>
        public static LightningStrike InSlot(long slot, int worldSeed, StormLightningDef d)
        {
            double length = Math.Max(4.0, d.SlotSeconds);
            // It keeps clear of the slot's end by the gap, so two slots side by side never crowd each other.
            double room = Math.Max(0.0, length - Math.Max(GapFloorSeconds, d.LeastGapSeconds));
            double at = slot * length + room * Unit(slot, worldSeed, 1);
            float near = Mathf.Min(d.NearestMetres, d.FarthestMetres), far = Mathf.Max(d.NearestMetres, d.FarthestMetres);
            float distance = Mathf.Lerp(near, far, Mathf.Pow(Unit(slot, worldSeed, 2), Mathf.Max(0.05f, d.FarBias)));
            bool bolt = distance <= d.BoltWithinMetres && Unit(slot, worldSeed, 5) < d.BoltShare;
            return new LightningStrike(at, distance, Unit(slot, worldSeed, 3) * 2f - 1f, Unit(slot, worldSeed, 4), bolt,
                                       (int)(Hash(slot, worldSeed, 6) & 0x7fffffff));
        }

        /// <summary>Is this strike seen, with the storm this strong here and this much of a front in view? A flicker
        /// behind a front is always far off and never a drawn bolt.</summary>
        public static bool Seen(in LightningStrike strike, float storm01, float front01, StormLightningDef d, out LightningStrike seen)
        {
            seen = strike;
            if (strike.Roll < d.StormChance * Mathf.Clamp01(storm01)) return true;
            if (front01 < d.FrontFrom || strike.Roll >= d.FrontChance) return false;
            seen = new LightningStrike(strike.AtSeconds, Mathf.Max(strike.DistanceMetres, d.FrontNearestMetres), strike.Aside,
                                       strike.Roll, false, strike.Seed);
            return true;
        }

        /// <summary>The light of one strike over its age: up once, down once.</summary>
        public static float Light01(float age, StormLightningDef d)
        {
            if (age < 0f) return 0f;
            float rise = Mathf.Max(0.05f, d.RiseSeconds), fall = Mathf.Max(0.1f, d.FallSeconds);
            if (age < rise) return age / rise;
            float t = (age - rise) / fall;
            return t >= 1f ? 0f : (1f - t) * (1f - t);
        }

        /// <summary>What a strike's distance leaves of its light: 1 at the nearest, <see cref="StormLightningDef.FarShare"/>
        /// at the farthest.</summary>
        public static float DistanceShare(float metres, StormLightningDef d)
            => Mathf.Lerp(1f, d.FarShare, Mathf.InverseLerp(d.NearestMetres, d.FarthestMetres, metres));

        public static float ThunderAfterSeconds(float metres, StormLightningDef d)
            => metres / Mathf.Max(50f, d.SoundMetresPerSecond);

        /// <summary>What the player's setting leaves of the light.</summary>
        public static float SettingShare(StormFlashes flashes, StormLightningDef d)
            => flashes == StormFlashes.Off ? 0f : flashes == StormFlashes.Soft ? Mathf.Clamp01(d.SoftShare) : 1f;

        private static float Unit(long slot, int seed, int part) => (Hash(slot, seed, part) >> 8) / 16777216f;

        private static uint Hash(long slot, int seed, int part)
        {
            unchecked
            {
                uint h = (uint)slot * 0x27D4EB2Fu ^ (uint)(slot >> 32) * 0x9E3779B1u ^ (uint)seed * 0x165667B1u ^ (uint)part * 0xD6E8FEB9u;
                h ^= h >> 15; h *= 0x85EBCA77u; h ^= h >> 13; h *= 0xC2B2AE3Du; h ^= h >> 16;
                return h;
            }
        }
    }
}
