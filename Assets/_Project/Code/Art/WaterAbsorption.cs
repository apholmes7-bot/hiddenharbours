using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// Pure, headless-testable twin of the water shader's ADR 0027 #7 law — <b>per-channel
    /// Beer-Lambert absorption applied to the TRANSMITTED SEABED, never to the water's own
    /// colour</b> (mirrored in <c>HiddenHarboursWater.shader</c>: <c>AbsorptionSigma</c> /
    /// <c>AbsorptionTransmission</c> / <c>AbsorptionBand</c> / the composite lerp — change one,
    /// change BOTH in the same PR).
    ///
    /// <para><b>Why absorption does NOT drive the water body.</b> The painted <c>_DepthRamp</c> LUT
    /// stays the colour authority for the column (ADR 0027 finding 1: a hand-painted 1D LUT is
    /// strictly more general than any closed-form <c>e^(−σd)</c>, and <c>_DeepBlueStrength: 0.45</c>
    /// is standing evidence the owner already overrode the physical answer). What the LUT cannot
    /// express is the <b>bottom seen through the column</b> (finding 3): §17.1 showed the seabed by
    /// LOWERING <c>col.a</c> so an ungraded sprite bled through the alpha blend, and a <b>scalar</b>
    /// alpha cannot carry <b>per-channel</b> transmission at all. With <c>_SeabedTex</c> the shader
    /// composites the bottom itself, so <c>col.a</c> stays opaque and §17.3's caustic/see-through
    /// cancellation dissolves BY CONSTRUCTION rather than being tuned around.</para>
    ///
    /// <para><b>The law.</b> <c>T = exp(−σ_rgb · 2d)</c>. The path is <b>2d</b> — light descends the
    /// column, reflects off the bottom and returns (<see cref="DownAndBack"/>); a one-way path would
    /// make the water read half as turbid as it is. σ is per-channel extinction in 1/m, factored as
    /// ONE mood-eased turbidity scalar times a fixed per-channel ratio (<see cref="Sigma"/>): red
    /// extinguishes first, so the characteristic shift with depth comes free and <b>no second depth
    /// constant is tuned independently</b> (σ replaces both <c>_ShallowSeeThroughDepth</c> = 0.6 m
    /// and the ramp's own 0.15/4.0 m axis, which stays the water body's).</para>
    ///
    /// <para><b>Passthrough.</b> <c>turbidity = 0</c> ⇒ σ = 0 ⇒ <see cref="IsActive"/> false ⇒ the
    /// shader's whole block is skipped and the render is byte-identical to today. That is the rule-6
    /// contract every ADR 0010 addendum keeps. Note the deliberate discontinuity this implies:
    /// σ = 0 means "no absorption model", NOT "perfectly clear water" (which would show the bottom
    /// at full strength everywhere). Perfectly clear water is not a sea state; useful σ starts
    /// around 0.05 and the shipped mood presets carry real values. See the design doc §17.7.</para>
    ///
    /// <para><b>Pixel-art faithfulness.</b> <see cref="BandTransmission"/> posterizes transmission
    /// into discrete steps (<c>_AbsorptionBands</c>, <b>default ON</b>) — the concrete form of the
    /// ADR's "every layer carries its own quantization control", since <c>_DepthBands: 0</c> means
    /// the base ramp contributes no pixel character of its own. The seabed SAMPLE itself is snapped
    /// on the world PPU grid in the shader (the crawl law, §3), which has no C# twin because it is
    /// the existing <c>Pixelize</c> helper.</para>
    ///
    /// <para><b>Amended (ADR 0027 #7, gains 2).</b> A region's water type adds its own per-channel σ
    /// (<see cref="Sigma(float, Vector3, Vector3)"/>), and its stain and silt now tint the water's own
    /// colour as well: an in-scatter toward the type's colour, under the palette grade
    /// (<see cref="WaterType.ApplyBody"/>). The ramp stays the authority for today's water; a type with no
    /// stain or silt adds nothing, and this class still shapes only the bottom seen through the column.</para>
    ///
    /// <para>Everything here drives <c>col.rgb</c> only — never <c>depth</c>/<c>clip()</c>/
    /// <c>_WaterLevel</c>/the height read/<c>_WaveFieldParams</c>/anything the hulls ride
    /// (P1 integrity, CLAUDE.md rule 5). Nothing is saved (rule 5 / ADR 0008).</para>
    /// </summary>
    public static class WaterAbsorption
    {
        /// <summary>
        /// The optical path multiplier: light travels DOWN to the bottom and BACK to the eye, so a
        /// column of depth <c>d</c> attenuates over <c>2d</c>. Mirrored as
        /// <c>ABSORPTION_PATH</c> in the shader. Not a tunable — turbidity is the dial (rule 6).
        /// </summary>
        public const float DownAndBack = 2f;

        /// <summary>
        /// Below this total σ the shader skips the whole absorption block (the exact-passthrough
        /// gate; mirrors <c>ABSORPTION_EPS</c>). Compared against the SUM of the three channels so a
        /// ratio that zeroes one channel can never switch the feature off on its own.
        /// </summary>
        public const float MinSigmaSum = 1e-4f;

        /// <summary>
        /// The default per-channel extinction ratio (relative to red = 1), mirroring the shader
        /// property <c>_AbsorptionRatio</c>'s default. Roughly coastal seawater: red dies fastest,
        /// blue survives longest — which is what produces the depth-colour shift for free.
        /// </summary>
        public static readonly Vector3 DefaultRatio = new Vector3(1f, 0.18f, 0.08f);

        /// <summary>
        /// σ (1/m, per channel) = <b>one</b> mood-eased turbidity scalar × a fixed per-channel
        /// ratio. Factoring it this way is what lets ADR 0017 ease turbidity per weather through
        /// <c>WaterSurface.MoodFloatNames</c> (a float) while the per-channel character stays
        /// authored art (rule 6) — and it is why <c>Water_StirredBrown</c> becomes a DERIVED state
        /// rather than a hand-picked colour. Negatives are clamped away (σ &lt; 0 would AMPLIFY the
        /// bottom with depth).
        /// </summary>
        public static Vector3 Sigma(float turbidity, Vector3 ratio)
        {
            float k = Mathf.Max(turbidity, 0f);
            return new Vector3(k * Mathf.Max(ratio.x, 0f),
                               k * Mathf.Max(ratio.y, 0f),
                               k * Mathf.Max(ratio.z, 0f));
        }

        /// <summary>
        /// σ with a water type's own extinction added (ADR 0027 #7, gains 2): the mood's
        /// <see cref="Sigma(float, Vector3)"/> plus the type's per-channel σ
        /// (<see cref="WaterType.TypeSigma"/>), negatives clamped away. The twin of the shader's
        /// <c>AbsorptionSigma</c> with its <c>hhWaterTypeSigma</c> term. A zero type σ adds exactly +0, so
        /// the default type is today's σ bit for bit.
        /// </summary>
        public static Vector3 Sigma(float turbidity, Vector3 ratio, Vector3 typeSigma)
        {
            Vector3 mood = Sigma(turbidity, ratio);
            return new Vector3(mood.x + Mathf.Max(typeSigma.x, 0f),
                               mood.y + Mathf.Max(typeSigma.y, 0f),
                               mood.z + Mathf.Max(typeSigma.z, 0f));
        }

        /// <summary>
        /// The passthrough gate: true only when σ has any extinction at all. False ⇒ the shader's
        /// block never runs ⇒ today's look, byte-identical.
        /// </summary>
        public static bool IsActive(Vector3 sigma)
        {
            return Mathf.Max(sigma.x, 0f) + Mathf.Max(sigma.y, 0f) + Mathf.Max(sigma.z, 0f)
                   > MinSigmaSum;
        }

        /// <summary>
        /// THE #7 twin — per-channel Beer-Lambert transmission <c>T = exp(−σ · 2d)</c> over the
        /// down-and-back path. Monotone DECREASING in depth on every channel; 1 at the waterline
        /// (zero water ⇒ you see the ground, which is exactly what §17.1 was faking); → 0 with
        /// depth in the per-channel order σ dictates (red first for the default ratio).
        /// </summary>
        /// <param name="sigma">Per-channel extinction (1/m) — see <see cref="Sigma"/>.</param>
        /// <param name="depth">Still-water depth (m; clamped ≥ 0 — the same read-only depth every
        /// other layer consumes, never written).</param>
        public static Vector3 Transmission(Vector3 sigma, float depth)
        {
            float path = DownAndBack * Mathf.Max(depth, 0f);
            return new Vector3(Mathf.Exp(-Mathf.Max(sigma.x, 0f) * path),
                               Mathf.Exp(-Mathf.Max(sigma.y, 0f) * path),
                               Mathf.Exp(-Mathf.Max(sigma.z, 0f) * path));
        }

        /// <summary>
        /// Posterize transmission into <paramref name="bands"/> discrete steps (round-to-nearest,
        /// the shader's existing <c>_DepthBands</c>/<c>_SpecBands</c> idiom). <c>bands &lt; 1</c> is
        /// smooth (the un-quantized value, returned unchanged). Quantizing T rather than depth is
        /// deliberate: the visible step spacing then follows the exponential, so the bands crowd
        /// where the bottom is actually fading instead of where the metre axis happens to sit.
        /// </summary>
        public static Vector3 BandTransmission(Vector3 transmission, float bands)
        {
            if (bands < 1f) return transmission;
            return new Vector3(Band(transmission.x, bands),
                               Band(transmission.y, bands),
                               Band(transmission.z, bands));
        }

        private static float Band(float v, float bands)
        {
            return Mathf.Floor(Mathf.Clamp01(v) * bands + 0.5f) / bands;
        }

        /// <summary>Two opposite pairs on a regular hexagon must stand above spring high water.
        /// Mirrors CreekBanks. A missing height map or a probe ring beyond the map cannot qualify.</summary>
        public static bool CreekBanks(Vector2 p, Rect map, float reach, float bankLevel,
                                      System.Func<Vector2, float> elevation)
        {
            if (elevation == null || reach <= 0f || bankLevel <= 0f) return false;
            Vector2 local = p - map.min;
            Vector2 margin = Vector2.Min(local, map.size - local);
            if (margin.x < reach || margin.y < reach) return false;
            var a = new Vector2(reach, 0f);
            var b = new Vector2(0.5f, Mathf.Sqrt(3f) * 0.5f) * reach;
            var c = new Vector2(-b.x, b.y);
            bool x = Mathf.Min(elevation(p + a), elevation(p - a)) > bankLevel;
            bool y = Mathf.Min(elevation(p + b), elevation(p - b)) > bankLevel;
            bool z = Mathf.Min(elevation(p + c), elevation(p - c)) > bankLevel;
            return (x && y) || (x && z) || (y && z);
        }

        // Pond-only callers leave the tidal branch off.
        public static Vector2 PondDepthNeighbour(float depth01, float chosen, float bands, float window,
                                                float seaReach, float strength)
            => DepthBandNeighbour(depth01, chosen, bands, window, seaReach, strength, 0f);

        /// <summary>
        /// The adjacent depth ramp stop (x) and its RGB weight (y) before the seabed composite.
        /// The chosen stop comes from WhitecapSalienceMath.BandValue01. Count the 4x4 Bayer
        /// thresholds strictly below its edge fraction so both colours approach the same mean.
        /// Twin of DepthBandNeighbour. For positive sea reach the caller must discard the weight
        /// unless CreekBanks passes. Transmission and the depth key stay untouched.
        /// </summary>
        public static Vector2 DepthBandNeighbour(float depth01, float chosen, float bands, float window,
                                                float seaReach, float pondStrength, float creekStrength)
        {
            float strength = seaReach > 0f ? creekStrength : pondStrength;
            if (strength <= 0f || bands < 1f || window <= 0f) return new Vector2(chosen, 0f);
            float x = Mathf.Clamp01(depth01) * bands;
            float lo = Mathf.Floor(x);
            float win = Mathf.Clamp(window, 1e-3f, 1f);
            float e = Mathf.Clamp01(((x - lo) - (0.5f - 0.5f * win)) / win);
            float upper = Mathf.Ceil(e * 16f - 0.5f) / 16f;
            if (upper <= 0f || upper >= 1f) return new Vector2(chosen, 0f);
            bool high = chosen * bands > lo + 0.5f;
            return new Vector2((lo + (high ? 0f : 1f)) / bands, (high ? 1f - upper : upper) * Mathf.Clamp01(strength));
        }

        /// <summary>
        /// The twin of the water shader's <c>UnderWaterPropTransmission</c>, the column's ONE named exception
        /// (2026-11-17, the kelp beds): where a prop under the water (the weed) covers the bed, the column's own
        /// BANDED transmission is raised to <c>1 − clarity</c>, so the weed is read through less water than the
        /// floor it grows from (its fronds stand up toward the light) while keeping the column's per-channel
        /// order and bands. No second exponential, no second depth. Clarity is
        /// <c>GameConfig.UnderWaterWeedClarity</c>, clamped to <c>0..GameConfig.MaxUnderWaterWeedClarity</c>;
        /// at 0, or where no prop is drawn (<paramref name="cover"/> 0), this is the floor's transmission.
        /// Change one, change BOTH in the same PR.
        /// </summary>
        public static Vector3 WeedTransmission(Vector3 bandedTransmission, float clarity, float cover)
        {
            float power = 1f - Core.GameConfig.ClampUnderWaterWeedClarity(clarity);
            float c = Mathf.Clamp01(cover);
            return new Vector3(Weed(bandedTransmission.x, power, c),
                               Weed(bandedTransmission.y, power, c),
                               Weed(bandedTransmission.z, power, c));
        }

        private static float Weed(float t, float power, float cover)
        {
            return Mathf.Lerp(t, Mathf.Pow(Mathf.Max(t, 0f), power), cover);
        }

        /// <summary>
        /// The composite: the bottom is admitted in proportion to its own transmission, and what it
        /// does not fill in is the water body's own (painted-LUT) colour — <b>which absorption never
        /// touches</b>. <paramref name="coverage"/> is <c>_SeabedTex</c>'s alpha (0 where the bake
        /// found no bottom, so open water with no baked bed is unchanged by construction).
        /// </summary>
        public static Vector3 Composite(Vector3 waterRgb, Vector3 seabedRgb, Vector3 transmission,
                                        float coverage)
        {
            float w = Mathf.Clamp01(coverage);
            return new Vector3(
                Mathf.Lerp(waterRgb.x, seabedRgb.x, Mathf.Clamp01(transmission.x) * w),
                Mathf.Lerp(waterRgb.y, seabedRgb.y, Mathf.Clamp01(transmission.y) * w),
                Mathf.Lerp(waterRgb.z, seabedRgb.z, Mathf.Clamp01(transmission.z) * w));
        }

        /// <summary>
        /// The twin of the water shader's <c>FloorFadeWeight</c>: the bed's weight in the composite. With
        /// <paramref name="oneTone"/> below 0.5 it is each channel's own banded transmission, clamped, exactly as
        /// <see cref="Composite"/> reads it. Otherwise it is the least of the three for every channel: already one
        /// of the column's flat steps, never more of the bed in any channel, and one value for all three so the
        /// bed dims toward the water's colour without a hue split. <paramref name="tint"/> keeps that share of the
        /// per-channel weights. Change one, change BOTH in the same PR.
        /// </summary>
        public static Vector3 FloorFadeWeight(Vector3 bandedTransmission, float oneTone, float tint)
        {
            var t = new Vector3(Mathf.Clamp01(bandedTransmission.x), Mathf.Clamp01(bandedTransmission.y),
                                Mathf.Clamp01(bandedTransmission.z));
            if (oneTone < 0.5f) return t;
            float one = Mathf.Min(t.x, Mathf.Min(t.y, t.z));
            return Vector3.Lerp(new Vector3(one, one, one), t, Mathf.Clamp01(tint));
        }
    }
}
