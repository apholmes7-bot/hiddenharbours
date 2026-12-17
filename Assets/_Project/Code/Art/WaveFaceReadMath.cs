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
    }
}
