using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// The contact shade's arithmetic, pure and allocation-free, so the sizing, the pixel grid, the tones and
    /// the light fade are tested headless. <see cref="ShadeAlphaAt"/> is the C# transcription of the
    /// fragment stage of <c>HiddenHarbours/ContactShade</c>; the two must change together.
    ///
    /// <para><b>Spaces.</b> A footprint here is in DRAWN world units (what the camera sees: a metre north on
    /// the ground is <see cref="SpriteLightMath.GroundDepthScale"/> units up the screen), relative to the
    /// prop's pivot. That is the space a prop's <see cref="Collider2D"/> already lives in, which is why a
    /// prop with a walk-blocking collider needs no other data.</para>
    /// </summary>
    public static class ContactShadeMath
    {
        /// <summary>
        /// A footprint from a polygon on the GROUND, in metres relative to the pivot (+y north): its bounding
        /// box, with the depth squashed to the screen by <paramref name="groundDepthScale"/>. Fewer than one
        /// point gives an empty footprint.
        /// </summary>
        public static void FootprintFromGroundPolygon(IReadOnlyList<Vector2> metres, float groundDepthScale,
                                                      out Vector2 centre, out Vector2 size)
        {
            centre = Vector2.zero; size = Vector2.zero;
            if (metres == null || metres.Count == 0) return;
            Vector2 min = metres[0], max = metres[0];
            for (int i = 1; i < metres.Count; i++) { min = Vector2.Min(min, metres[i]); max = Vector2.Max(max, metres[i]); }
            centre = new Vector2((min.x + max.x) * 0.5f, (min.y + max.y) * 0.5f * groundDepthScale);
            size = new Vector2(max.x - min.x, (max.y - min.y) * groundDepthScale);
        }

        /// <summary>A footprint from a world-space box already in drawn units (a collider's or a renderer's
        /// bounds), relative to <paramref name="pivot"/>.</summary>
        public static void FootprintFromBounds(Bounds world, Vector3 pivot, out Vector2 centre, out Vector2 size)
        {
            centre = new Vector2(world.center.x - pivot.x, world.center.y - pivot.y);
            size = new Vector2(world.size.x, world.size.y);
        }

        /// <summary>
        /// The fallback footprint for a prop with nothing better: its drawn width, a depth of
        /// <paramref name="depthRatio"/> of that width, centred on the pivot (where it meets the ground).
        /// </summary>
        public static Vector2 FallbackSize(float drawnWidth, float depthRatio)
            => drawnWidth > 0f ? new Vector2(drawnWidth, drawnWidth * Mathf.Max(0f, depthRatio)) : Vector2.zero;

        /// <summary>
        /// The footprint snapped to the art grid: half-extents in WHOLE pixels (at least one) and a centre
        /// on a pixel CORNER, so the shape is symmetric about the grid and every cell it covers is a whole
        /// art pixel. <paramref name="halfPx"/> is the footprint's, without the margin.
        /// </summary>
        public static void SnapToGrid(Vector2 worldCentre, Vector2 size, float ppu, out Vector2 snappedCentre,
                                      out Vector2Int halfPx)
        {
            if (!(ppu > 0f)) ppu = 1f;
            snappedCentre = new Vector2(Mathf.Round(worldCentre.x * ppu) / ppu, Mathf.Round(worldCentre.y * ppu) / ppu);
            halfPx = new Vector2Int(Mathf.Max(1, Mathf.RoundToInt(size.x * 0.5f * ppu)),
                                    Mathf.Max(1, Mathf.RoundToInt(size.y * 0.5f * ppu)));
        }

        /// <summary>The quad's world size: the snapped footprint plus <paramref name="marginPx"/> on every
        /// side (the shader recovers the footprint by taking the same margin back off).</summary>
        public static Vector2 QuadSize(Vector2Int halfPx, int marginPx, float ppu)
            => new Vector2(2f * (halfPx.x + marginPx), 2f * (halfPx.y + marginPx)) / (ppu > 0f ? ppu : 1f);

        /// <summary>
        /// How much of the shade is left in this light: <c>lerp(floor, 1, strength)</c>, where strength is
        /// the published <c>_ShadowStrength</c> (the sun being up folded with the live weather). With no
        /// day cycle running (a bare art scene) the shade is drawn at full strength.
        /// </summary>
        public static float LightFactor(float shadowStrength, float ambientFloor, bool cycleRunning)
            => cycleRunning ? Mathf.Lerp(Mathf.Clamp01(ambientFloor), 1f, Mathf.Clamp01(shadowStrength)) : 1f;

        /// <summary>The day cycle is publishing when either sun global is non-zero (SpriteShadow's test).</summary>
        public static bool CycleRunning(Vector2 sunDir, float sunElevation)
            => sunDir.sqrMagnitude > 1e-6f || Mathf.Abs(sunElevation) > 1e-6f;

        /// <summary>
        /// The whole-pixel shift away from the sun: along the shadow direction (opposite the sun), scaled by
        /// how low the sun is (0 at an elevation of 1, <paramref name="maxPx"/> at the horizon), rounded to
        /// whole pixels on each axis. No sun direction, no shift.
        /// </summary>
        public static Vector2Int SunOffsetPx(Vector2 sunDir, float sunElevation, int maxPx)
        {
            if (maxPx <= 0 || sunDir.sqrMagnitude < 1e-6f) return Vector2Int.zero;
            Vector2 shadowDir = -sunDir.normalized;
            float low = 1f - Mathf.Clamp01(sunElevation);
            Vector2 px = shadowDir * (maxPx * low);
            return new Vector2Int(Mathf.RoundToInt(px.x), Mathf.RoundToInt(px.y));
        }

        /// <summary>
        /// Signed distance, in pixels, from a point to a rounded rectangle centred on the origin with
        /// half-extents <paramref name="halfPx"/> and corner radius <paramref name="radiusPx"/> (clamped to
        /// the smaller half-extent). Negative inside.
        /// </summary>
        public static float RoundedRectDistancePx(Vector2 pointPx, Vector2 halfPx, float radiusPx)
        {
            float r = Mathf.Clamp(radiusPx, 0f, Mathf.Min(halfPx.x, halfPx.y));
            float qx = Mathf.Abs(pointPx.x) - (halfPx.x - r);
            float qy = Mathf.Abs(pointPx.y) - (halfPx.y - r);
            float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
            return outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        /// <summary>
        /// The tone a cell at signed distance <paramref name="dPx"/> from the footprint falls in, as a
        /// fraction of the core's alpha: 1 inside the footprint, then <paramref name="tones"/>−1 flat bands
        /// across the <paramref name="spreadPx"/>-pixel rim, each a step lighter, and 0 beyond it. Only ever
        /// one of <paramref name="tones"/> values (plus 0): a flat stepped ramp, never a gradient.
        /// </summary>
        public static float ToneFraction(float dPx, int spreadPx, int tones)
        {
            tones = Mathf.Max(1, tones);
            if (dPx <= 0f) return 1f;
            if (tones == 1 || spreadPx <= 0 || dPx > spreadPx) return 0f;
            int band = 1 + Mathf.Min(tones - 2, Mathf.FloorToInt((dPx - 1e-4f) / spreadPx * (tones - 1)));
            return 1f - band / (float)tones;
        }

        /// <summary>
        /// THE FRAGMENT STAGE, in C#. The alpha the shade draws at the art pixel whose world-grid index is
        /// <paramref name="cell"/> (the cell spans <c>[cell, cell+1) / ppu</c>), for a footprint centred on
        /// <paramref name="centre"/> (a pixel corner) with half-extents <paramref name="halfPx"/>.
        /// Evaluated at the cell's CENTRE, so the answer is one value per whole art pixel.
        /// </summary>
        public static float ShadeAlphaAt(Vector2Int cell, Vector2 centre, Vector2Int halfPx, float roundness,
                                         Vector2Int sunOffsetPx, float ppu, int spreadPx, int tones,
                                         float maxAlpha, float weight, float lightFactor)
        {
            Vector2 cellCentrePx = new Vector2(cell.x + 0.5f, cell.y + 0.5f);
            Vector2 shapeCentrePx = centre * ppu + (Vector2)sunOffsetPx;
            Vector2 half = halfPx;
            float radius = Mathf.Clamp01(roundness) * Mathf.Min(half.x, half.y);
            float d = RoundedRectDistancePx(cellCentrePx - shapeCentrePx, half, radius);
            return maxAlpha * Mathf.Clamp01(weight) * lightFactor * ToneFraction(d, spreadPx, tones);
        }
    }
}
