using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// Headless twin of the face read in a building sea in <c>HiddenHarboursWater.shader</c> (the gain on the
    /// swell face shading under <c>_FaceRead</c>). Change one, change both; <c>WaveFaceReadTests</c> ties them.
    ///
    /// <para>The open-sea audit, second pass: from Moderate up the travelling 8 to 30 m waves could not be
    /// followed, because the face shading (light on the faces turned to the sun, shade on the others) is drawn at
    /// one strength for every sea. The gain lifts it as the wind rises, so a building sea reads its waves; a calm
    /// and a light breeze sit below the onset and keep the shading exactly as it was.</para>
    /// </summary>
    public static class WaveFaceReadMath
    {
        /// <summary>
        /// The gain on the face shading at <paramref name="roughness"/> (the sim's <c>_Roughness</c>) under
        /// <paramref name="read"/> (<c>_FaceRead</c>: x gain, y onset roughness, z full roughness). x &lt;= 0 is
        /// exactly 1: the shading as shipped.
        /// </summary>
        public static float Gain(float roughness, Vector4 read)
        {
            if (read.x <= 0f) return 1f;
            float lo = read.y, hi = Mathf.Max(read.z, read.y + 1e-3f);
            float t = Mathf.Clamp01((Mathf.Clamp01(roughness) - lo) / (hi - lo));
            return 1f + read.x * t * t * (3f - 2f * t);
        }

        static float Smooth(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        /// <summary>
        /// The ordinary-weather face read's weight (the shader's WaveFaceLowRamp, under <c>_FaceReadLow</c>: x the
        /// facing's sharpening, y..z the roughness it eases in over, w the low sun's lift): in from y to z, back out
        /// by <paramref name="fullRough"/> (<c>_FaceRead.z</c>, so a storm keeps its own read), times 1 + w ×
        /// <paramref name="sunLow"/> (SunGlitterGate, 0..1). Calm, below y, is exactly 0.
        /// </summary>
        public static float LowRamp(float roughness, Vector4 low, float fullRough, float sunLow)
        {
            float zIn = Mathf.Max(low.z, low.y + 1e-3f);
            return Smooth(low.y, zIn, roughness) * (1f - Smooth(zIn, Mathf.Max(fullRough, zIn + 1e-3f), roughness))
                   * (1f + Mathf.Max(low.w, 0f) * sunLow);
        }

        /// <summary>The ordinary-weather add at one point: the facing sharpened by <c>_FaceReadLow.x</c>, clamped to
        /// -1..1, at the face shading's ceiling (shade × 0.15), times <see cref="LowRamp"/>. x &lt;= 0 adds 0.</summary>
        public static float LowAdd(float faceSigned, float shade, float roughness, Vector4 low, float fullRough, float sunLow)
            => low.x <= 0f ? 0f
             : Mathf.Clamp(faceSigned * low.x, -1f, 1f) * Mathf.Clamp01(shade) * 0.15f * LowRamp(roughness, low, fullRough, sunLow);

        /// <summary>
        /// <see cref="LowAdd"/> under <c>_FaceReadLift</c> (the shader's ordinary-weather add): the ceiling raised
        /// by <paramref name="lift"/>.x (never below 1, so 1 is the face shade's own) and the low sun's share kept
        /// at <paramref name="lift"/>.y (clamped 0..1) of <paramref name="sunLow"/>. (1, 1) is <see cref="LowAdd"/>.
        /// </summary>
        public static float LowAddLifted(float faceSigned, float shade, float roughness, Vector4 low, float fullRough,
                                         float sunLow, Vector4 lift)
            => LowAdd(faceSigned, shade, roughness, low, fullRough, sunLow * Mathf.Clamp01(lift.y)) * Mathf.Max(lift.x, 1f);
    }
}
