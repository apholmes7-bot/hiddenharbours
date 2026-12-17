using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// Headless twin of the night star glints in <c>HiddenHarboursWater.shader</c> (the star sparkle under
    /// <c>_StarGlint</c>). Change one, change both; <c>StarGlintTests</c> ties them.
    ///
    /// <para>The open-sea audit, second pass: the night lights on the water were 12 to 15 px square blocks, a
    /// whole star cell lit at once. Under the glint each cell lights one art pixel (sometimes a pair) at its own
    /// spot, and it twinkles with the surface tilt: lit only while the facet faces the sky.</para>
    /// </summary>
    public static class StarGlintMath
    {
        /// <summary>A lone glint's own share; the right-hand neighbour of a pair lights at this.</summary>
        public const float PairShare = 0.6f;

        /// <summary>How many art pixels a star cell spans along each axis, at <paramref name="artPxPerMetre"/>
        /// (<c>_StarGlint.y</c>) and <paramref name="density"/> cells a metre (<c>_StarDensity</c>).</summary>
        public static float PixelsPerCell(float artPxPerMetre, float density)
            => Mathf.Max(Mathf.Floor(artPxPerMetre / Mathf.Max(density, 1e-3f)), 1f);

        /// <summary>How lit an art pixel is, <paramref name="dx"/>, <paramref name="dy"/> art pixels from its
        /// cell's glint spot; <paramref name="pair"/> lights the pixel to the spot's right too.</summary>
        public static float Lit(float dx, float dy, bool pair)
        {
            if (Mathf.Abs(dx) + Mathf.Abs(dy) < 0.5f) return 1f;
            return pair && Mathf.Abs(dy) < 0.5f && dx == 1f ? PairShare : 0f;
        }

        /// <summary>The facet: 1 while the surface's tilt <paramref name="surf"/> turns the pixel's facet to
        /// the sky, 0 between, sharper with <paramref name="sharpness"/> (<c>_StarGlint.z</c>).</summary>
        public static float Facet(float surf, float sharpness, float hash01)
        {
            float f = surf * sharpness + hash01;
            return Mathf.Clamp01(1f - Mathf.Abs(f - Mathf.Floor(f) - 0.5f) * 4f);
        }

        /// <summary>The star sparkle after the glint: <paramref name="star"/> as it was, kept only on the lit
        /// facet at <c>_StarGlint.w</c>; share <c>_StarGlint.x</c> 0 returns it unchanged.</summary>
        public static float Glint(float star, float lit, float facet, Vector4 glint)
            => star * Mathf.Lerp(1f, lit * facet * glint.w, Mathf.Clamp01(glint.x));
    }
}
