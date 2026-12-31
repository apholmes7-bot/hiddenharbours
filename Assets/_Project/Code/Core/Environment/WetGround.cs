using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>How the ground takes the rain and gives it back.</summary>
    [Serializable]
    public struct WetGroundSettings
    {
        [Tooltip("Visibility at/above which it does not rain (the rain picture's own gate).")]
        [Range(0f, 1f)] public float RainVisibilityFrom;
        [Tooltip("Visibility at/below which the rain is full.")]
        [Range(0f, 1f)] public float RainVisibilityFull;
        [Tooltip("Sea state at/below which it does not rain.")]
        [Range(0f, 1f)] public float RainSeaFrom;
        [Tooltip("In-game hours of full rain that soak dry ground.")]
        [Min(0.01f)] public float SoakHours;
        [Tooltip("In-game hours without rain that dry soaked ground.")]
        [Min(0.01f)] public float DryHours;
        [Tooltip("How far back the weather is read, in-game hours. Longer than soaking and drying together.")]
        [Min(0.1f)] public float LookBackHours;
        [Tooltip("How finely it is read, in-game hours.")]
        [Min(0.02f)] public float StepHours;
    }

    /// <summary>How wet the open ground is, 0 dry to 1 soaked, worked out from the weather of the hours before.
    /// A pure function of the world's seed and the clock, so nothing is remembered and nothing is saved.</summary>
    public static class WetGround
    {
        public static float At(IEnvironmentService sky, double totalSeconds, double secondsPerHour, in WetGroundSettings s)
        {
            if (sky == null || secondsPerHour <= 0d || s.StepHours <= 0f) return 0f;
            double step = s.StepHours * secondsPerHour;
            long now = (long)Math.Floor(totalSeconds / step);
            float here = AtStep(sky, now, step, s);
            float next = Take(here, RainAt(sky, now * step, s), s);
            return Mathf.Lerp(here, next, (float)(totalSeconds / step - now));
        }

        private static float AtStep(IEnvironmentService sky, long step, double seconds, in WetGroundSettings s)
        {
            float wet = 0f;
            for (long k = Math.Max(0L, step - Mathf.CeilToInt(s.LookBackHours / s.StepHours)); k < step; k++)
                wet = Take(wet, RainAt(sky, k * seconds, s), s);
            return wet;
        }

        /// <summary>One step on: rain soaks in, and what the rain leaves free dries.</summary>
        public static float Take(float wet, float rain01, in WetGroundSettings s) =>
            Mathf.Clamp01(wet + s.StepHours * (rain01 / Mathf.Max(0.01f, s.SoakHours) - (1f - rain01) / Mathf.Max(0.01f, s.DryHours)));

        public static float RainAt(IEnvironmentService sky, double totalSeconds, in WetGroundSettings s)
        {
            float clear = sky is IVisibilitySource air ? air.VisibilityAt(totalSeconds) : sky.Sample().Visibility;
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(s.RainVisibilityFrom, s.RainVisibilityFull, clear))
                 * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(s.RainSeaFrom, 1f, sky.SeaState01At(totalSeconds)));
        }
    }
}
