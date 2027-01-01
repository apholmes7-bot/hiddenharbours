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

        // ---- the moon's facets (_MoonFacet; the shader's MOON_FACET_* defines) -------------------------------

        /// <summary>The facet value (see <see cref="Facet"/>) above which a moon facet is lit.</summary>
        public const float MoonFacetLit = 0.5f;

        /// <summary>The disc's solid core and the ring its facets fill, as shares of the disc's radius.</summary>
        public const float MoonFacetCore = 0.45f, MoonFacetEdge = 1.15f;

        /// <summary>The core's jagged rim: each run's core reaches between this share of the core radius and all.</summary>
        public const float MoonFacetJag = 0.6f;

        /// <summary>Whether a run with hash <paramref name="hash01"/> at <paramref name="distance"/> from the
        /// disc's centre (radius <paramref name="discRadius"/>) is inside the solid core.</summary>
        public static bool InMoonCore(float distance, float discRadius, float hash01)
            => distance < discRadius * MoonFacetCore * Mathf.Lerp(MoonFacetJag, 1f, Mathf.Clamp01(hash01));

        /// <summary>The share of time a moon facet is lit: <see cref="Facet"/> is above <see cref="MoonFacetLit"/>
        /// over (1 - lit) / 2 of each turn.</summary>
        public static float MoonFacetOnShare => (1f - MoonFacetLit) * 0.5f;

        /// <summary>The factor the old smooth envelope is scaled by before a facet's hash is tested against it, so
        /// that lit share × factor = 1 and the path keeps its old darkness overall.</summary>
        public static float MoonFacetKeep => 2f / Mathf.Max(1f - MoonFacetLit, 1e-3f);

        /// <summary>A moon facet at one art pixel: lit (1) when its tilt has turned it to the moon and its hash
        /// falls under the old envelope × <see cref="MoonFacetKeep"/>; flat, nothing between.</summary>
        public static float MoonFacet(float envelope, float facet, float hash01)
            => (facet >= MoonFacetLit ? 1f : 0f) * (hash01 <= envelope * MoonFacetKeep ? 1f : 0f);
    }
}
