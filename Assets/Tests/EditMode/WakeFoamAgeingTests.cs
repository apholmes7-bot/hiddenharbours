using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The AGE RAMP's laws (owner ask 2026-08-27: churned water is white only at the churn, then walks
    /// through the sea's blues and fades into the ambient ocean).
    ///
    /// <para>All of this is pure maths, so it is pinned by DERIVED bounds rather than by eyeballed
    /// numbers: since W4-1 (design 3A) the ramp is a convex combination of the sea's foam and the water
    /// the element rides on, so "it never leaves the span from its water to the foam" is a provable
    /// containment; Rec.601 luma is linear, so "it never brightens as it ages" is a provable monotonicity
    /// over any water darker than the foam. The render side is the owner's eyeball — no pixel is claimed
    /// here.</para>
    /// </summary>
    public class WakeFoamAgeingTests
    {
        /// <summary>The SHIPPED Water.mat anchors and wake dials (_WakeBodyLift 2, _WakeBodyWhiten 0.05,
        /// _WakeBodyLiftChroma 0.5, published as a grey share of 0.5), verbatim — so these tests measure the
        /// ramp against the palette the game actually draws with rather than against a convenient invention.</summary>
        static SeaPaletteState ShippedPalette() => new SeaPaletteState(
            deep:    new Color(0.02f, 0.08f, 0.26f, 1f),
            mid:     new Color(0.08f, 0.26f, 0.50f, 1f),
            shallow: new Color(0.16f, 0.50f, 0.72f, 1f),
            foam:    new Color(0.92f, 0.97f, 1.00f, 1f),
            bodyLift: 2f, bodyWhiten: 0.05f, bodyLiftGrey: 0.5f, water: default);

        // ==== the lift's chroma (fix/shore-wash-colour) ================================================

        static float Luma(Color c) => c.r * WakeFoamAgeing.LumaR + c.g * WakeFoamAgeing.LumaG + c.b * WakeFoamAgeing.LumaB;
        static float Chroma(Color c) => Mathf.Max(c.r, Mathf.Max(c.g, c.b)) - Mathf.Min(c.r, Mathf.Min(c.g, c.b));

        [Test]
        public void LiftChromaOne_IsTheFullColourLift_BitExact()
        {
            Color foam = new Color(0.92f, 0.97f, 1f, 1f);
            foreach (Color water in Waters)
            {
                Color full = WakeFoamAgeing.BodyLift(water, foam, 2f, 0.05f);
                Color one = WakeFoamAgeing.BodyLift(water, foam, 2f, 0.05f, 1f);
                for (int ch = 0; ch < 4; ch++)
                    Assert.AreEqual(full[ch], one[ch], 0f, "chroma 1 must be the older lift, bit-exact (ch " + ch + ")");
            }
            Assert.AreEqual(0f, default(SeaPaletteState).BodyLiftGrey,
                "an unpublished palette must keep the full colour (grey share 0)");
        }

        [Test]
        public void LiftChromaHalf_KeepsTheLiftsBrightness_AndHalvesItsColour()
        {
            // A warm evening sea, the colour the backwash aged into an orange band at 18:26 (linear).
            Color dusk = SeaPalette.ToLinear(new Color32(0x5d, 0x4e, 0x38, 0xff));
            Color foam = SeaPalette.ToLinear(new Color(0.92f, 0.97f, 1f, 1f));

            Color full = WakeFoamAgeing.BodyLift(dusk, foam, 2f, 0f, 1f);
            Color half = WakeFoamAgeing.BodyLift(dusk, foam, 2f, 0f, 0.5f);

            Assert.AreEqual(Luma(full), Luma(half), 1e-5f,
                "greying the lifted water toward its own grey must keep its brightness (below the foam cap)");
            Assert.AreEqual(Chroma(full) * 0.5f, Chroma(half), 1e-5f,
                "chroma 0.5 keeps half the lifted water's colour");
            Assert.Less(Chroma(WakeFoamAgeing.LiftOf(new Color32(0x5d, 0x4e, 0x38, 0xff), ShippedPalette())),
                        Chroma(WakeFoamAgeing.LiftOf(new Color32(0x5d, 0x4e, 0x38, 0xff), new SeaPaletteState(
                            Color.black, Color.black, Color.black, new Color(0.92f, 0.97f, 1f, 1f), 2f, 0.05f, default))),
                "the shipped palette's mid stop over a warm evening sea is paler than the full-colour lift");
        }

        /// <summary>
        /// Water the shipped sea actually draws, as the bodies an element can ride on (W4-1). Three are
        /// <c>DepthRamp.png</c> texels byte for byte: 0 (the shallowest water), 56 (Water.mat at 1 m,
        /// u = 0.85 / 3.85) and 255 (the deepest, where a mood has no deep-blue pull). The fourth is
        /// Water.mat at 4 m and beyond: texel 255 pulled 45% toward its _DeepBlueColor in linear, rounded
        /// to bytes. Any water darker than the foam would do; these are the ones the owner sees.
        /// </summary>
        static readonly Color[] Waters =
        {
            new Color32(0x8e, 0xa5, 0x9c, 0xff),     // DepthRamp texel 0: the shallowest water
            new Color32(0x5e, 0x7e, 0x78, 0xff),     // texel 56: Water.mat at 1 m
            new Color32(0x0b, 0x1e, 0x3b, 0xff),     // Water.mat at 4 m and open water
            new Color32(0x0f, 0x22, 0x27, 0xff),     // texel 255: the deepest, no navy pull
        };

        /// <summary>The legacy serialized foam tint on <c>BoatWakeEmitter</c> — the thing strength 0 must
        /// return untouched.</summary>
        static readonly Color LegacyFoam = new Color(0.92f, 0.96f, 1f, 0.7f);

        // ==== the A/B contract ========================================================================

        [Test]
        public void StrengthZero_ReturnsTheLegacyColour_BitExact()
        {
            var ramp = WakeAgeRamp.Off;
            var palette = ShippedPalette();

            for (int i = 0; i <= 20; i++)
            for (int s = 0; s < 8; s++)
            {
                float life = i / 20f;
                float seed = s / 8f;
                Color water = Waters[s % Waters.Length];
                Color got = WakeFoamAgeing.Shade(LegacyFoam, life, seed, in ramp, in palette, water);
                Assert.AreEqual(LegacyFoam.r, got.r,
                    $"Strength 0 must be a BIT-EXACT passthrough (life {life}, seed {seed}). It is the one " +
                    "knob that reverts the whole lane, and 'close' is not a revert.");
                Assert.AreEqual(LegacyFoam.g, got.g);
                Assert.AreEqual(LegacyFoam.b, got.b);
                Assert.AreEqual(LegacyFoam.a, got.a);
            }
        }

        [Test]
        public void ShadeFresh_IsBitExactAtStrengthZero_AndTheFoamAnchorAtFull()
        {
            var palette = ShippedPalette();

            Color off = WakeFoamAgeing.ShadeFresh(LegacyFoam, WakeAgeRamp.Off, in palette);
            Assert.AreEqual(LegacyFoam.r, off.r);
            Assert.AreEqual(LegacyFoam.g, off.g);
            Assert.AreEqual(LegacyFoam.b, off.b);

            var full = WakeAgeRamp.Default;
            full.Strength = 1f;
            Color on = WakeFoamAgeing.ShadeFresh(LegacyFoam, in full, in palette);
            Assert.AreEqual(palette.Foam.r, on.r, 1e-6f,
                "The boat-attached churn sprites are the moment of contact, continuously — they must draw " +
                "at the sea's OWN white, so a preset swap carries them instead of leaving a hard-coded " +
                "near-white sitting in a re-graded sea.");
            Assert.AreEqual(palette.Foam.g, on.g, 1e-6f);
            Assert.AreEqual(palette.Foam.b, on.b, 1e-6f);
            Assert.AreEqual(LegacyFoam.a, on.a, 1e-6f,
                "Alpha is the caller's life fade. Colour must never quietly restate it.");
        }

        // ==== born white, at the SEA's white ==========================================================

        [Test]
        public void BornAtTheChurn_IsTheSeasOwnFoamAnchor()
        {
            var ramp = WakeAgeRamp.Default;
            ramp.AgeScatter = 0f;
            ramp.ShadeJitter = 0f;
            var palette = ShippedPalette();

            foreach (Color water in Waters)
            {
                Color got = WakeFoamAgeing.Shade(LegacyFoam, 0f, 0.5f, in ramp, in palette, water);
                Assert.AreEqual(palette.Foam.r, got.r, 1e-6f,
                    "Foam is born WHITE at the churn — and the white it is born at is the sea's, never a " +
                    "hex invented on a particle component (ADR 0015), whatever water it is churned from.");
                Assert.AreEqual(palette.Foam.g, got.g, 1e-6f);
                Assert.AreEqual(palette.Foam.b, got.b, 1e-6f);
            }
        }

        [Test]
        public void ItWalksAllTheWayDown_IntoItsOwnWater()
        {
            var ramp = WakeAgeRamp.Default;
            ramp.AgeScatter = 0f;
            ramp.ShadeJitter = 0f;
            var palette = ShippedPalette();

            foreach (Color water in Waters)
            {
                Color old = WakeFoamAgeing.Shade(LegacyFoam, 1f, 0.5f, in ramp, in palette, water);
                Assert.AreEqual(water.r, old.r, 1e-6f,
                    "The end of the ramp is THE WATER THE ELEMENT RIDES ON (W4-1, design 3A). It used to be " +
                    "the sea's mid anchor, a light marine blue that sat on darker water as a pale stripe " +
                    "(the owner's 2026-10-09 finding 3).");
                Assert.AreEqual(water.g, old.g, 1e-6f);
                Assert.AreEqual(water.b, old.b, 1e-6f);
            }
        }

        // ==== the defect this lane retires ============================================================

        [Test]
        public void TheDefect_IsGone_FoamIsNotOneColourForItsWholeLife()
        {
            var ramp = WakeAgeRamp.Default;
            ramp.AgeScatter = 0f;
            ramp.ShadeJitter = 0f;
            var palette = ShippedPalette();

            foreach (Color water in Waters)
            {
                Color young = WakeFoamAgeing.Shade(LegacyFoam, 0f, 0.5f, in ramp, in palette, water);
                Color old = WakeFoamAgeing.Shade(LegacyFoam, 1f, 0.5f, in ramp, in palette, water);

                // The whole complaint was "a solid white foam" — one RGB from birth to death, with only
                // alpha moving. A ramp that did not actually move the colour would pass every other test.
                float travelled = Mathf.Abs(young.r - old.r) + Mathf.Abs(young.g - old.g)
                                  + Mathf.Abs(young.b - old.b);
                float span = Mathf.Abs(palette.Foam.r - water.r)
                             + Mathf.Abs(palette.Foam.g - water.g)
                             + Mathf.Abs(palette.Foam.b - water.b);
                Assert.AreEqual(span, travelled, 1e-5f,
                    "Fresh churn and dead churn must be the full width from the sea's foam to the water " +
                    "apart. If this collapses, the wake is back to being one white that only fades — the " +
                    "exact defect the owner reported on 2026-08-27.");
            }
        }

        [Test]
        public void Luminance_NeverRises_AsFoamAges()
        {
            var ramp = WakeAgeRamp.Default;
            ramp.ShadeJitter = 0f;          // jitter is per-particle, not per-age; it cannot be monotone
            ramp.AgeScatter = 0f;           // scatter shifts the curve, it does not shape it
            var palette = ShippedPalette();

            foreach (Color water in Waters)
            {
                // The claim is provable, not empirical: the ramp is a convex combination walking
                // foam -> lift(water) -> water, and Rec.601 luma is linear, so luma is piecewise-linear in
                // age and non-increasing exactly when the three stops descend in luma. Assert the premise
                // first (W4-1: the stops were foam -> shallow -> mid, three fixed anchors).
                Color lift = WakeFoamAgeing.LiftOf(water, in palette);
                Assert.Greater(WakeFoamAgeing.Luminance(palette.Foam), WakeFoamAgeing.Luminance(lift),
                    "The foam, the lifted water and the water must descend in luma for the monotonicity " +
                    "below to hold.");
                Assert.Greater(WakeFoamAgeing.Luminance(lift), WakeFoamAgeing.Luminance(water));

                float prev = float.MaxValue;
                for (int i = 0; i <= 200; i++)
                {
                    float life = i / 200f;
                    float luma = WakeFoamAgeing.Luminance(
                        WakeFoamAgeing.Shade(LegacyFoam, life, 0.5f, in ramp, in palette, water));
                    Assert.LessOrEqual(luma, prev + 1e-6f,
                        $"Foam brightened as it aged at life {life}. Water that has been churned does not " +
                        "get whiter again — a non-monotone ramp reads as the wake flickering.");
                    prev = luma;
                }
            }
        }

        // ==== ADR 0015: the blues come from the water's own bounded ramp ==============================

        [Test]
        public void EveryShade_StaysInsideTheSeasOwnPalette()
        {
            var ramp = WakeAgeRamp.Default;
            var palette = ShippedPalette();

            // The DERIVED bound, not a tuned tolerance: every returned colour is a convex combination of
            // the foam, the lifted water and the water, and the lift itself lies between the water and the
            // foam per channel (it is the water brightened, capped at the foam, then whitened toward it).
            // So per channel it lies between the water and the foam, scaled by at most (1 +/- ShadeJitter),
            // then lerped toward the legacy colour. Include the legacy colour in the interval because
            // Strength < 1 blends toward it. (W4-1: the interval was the three fixed anchors'.)
            float j = ramp.ShadeJitter;
            foreach (Color water in Waters)
            for (int c = 0; c < 3; c++)
            {
                float lo = Mathf.Min(Ch(palette.Foam, c), Ch(water, c));
                float hi = Mathf.Max(Ch(palette.Foam, c), Ch(water, c));
                lo = Mathf.Min(lo * (1f - j), Ch(LegacyFoam, c));
                hi = Mathf.Max(hi * (1f + j), Ch(LegacyFoam, c));

                for (int i = 0; i <= 40; i++)
                for (int s = 0; s < 32; s++)
                {
                    Color got = WakeFoamAgeing.Shade(LegacyFoam, i / 40f, s / 32f, in ramp, in palette, water);
                    float v = Ch(got, c);
                    Assert.GreaterOrEqual(v, lo - 1e-5f,
                        "The wake left the span from its water to the sea's foam. ADR 0015's whole point is " +
                        "that the sea's output stays inside an art-directed palette — a wake that invents its " +
                        "own colour breaks the guard-rail from outside the shader, where nothing would catch it.");
                    Assert.LessOrEqual(v, hi + 1e-5f);
                }
            }
        }

        static float Ch(Color c, int i) => i == 0 ? c.r : i == 1 ? c.g : c.b;

        // ==== the cure for "organized and shader-like" ================================================

        [Test]
        public void TheScatter_PutsNeighbouringPuffsAtDifferentAges()
        {
            var ramp = WakeAgeRamp.Default;
            var palette = ShippedPalette();

            // One churn, one instant: 64 puffs all at the same life. If they all draw the same colour the
            // churn is a sheet, which is the "very organized and shader-like" the owner reported.
            const int n = 64;
            float lo = float.MaxValue, hi = float.MinValue;
            for (int s = 0; s < n; s++)
            {
                float age = WakeFoamAgeing.Age01(0.5f, s / (float)n, in ramp);
                lo = Mathf.Min(lo, age);
                hi = Mathf.Max(hi, age);
            }

            // DERIVED expectation: the offset is uniform on [-scatter, +scatter] in LIFE, and at life 0.5
            // the knot curve is locally linear with slope 0.5/(BlueReach - WhiteHold) at worst and
            // 0.5/(DeepReach - BlueReach) at best. Take the shallower of the two as the floor, and ask for
            // half the theoretical spread so the test measures "visibly many ages" rather than the exact
            // draw of 64 hashes.
            float slope = 0.5f / Mathf.Max(ramp.BlueReach - ramp.WhiteHold, ramp.DeepReach - ramp.BlueReach);
            float expected = 2f * ramp.AgeScatter * slope;
            Assert.Greater(hi - lo, expected * 0.5f,
                "A churn must hold many ages at once. With every puff at the same point on the ramp the " +
                "wake is one blue sheet instead of many things — the ramp alone does not cure " +
                "'organized', the scatter does.");
        }

        [Test]
        public void ScatterZero_IsTheControl_EveryPuffTheSameAge()
        {
            var ramp = WakeAgeRamp.Default;
            ramp.AgeScatter = 0f;

            float first = WakeFoamAgeing.Age01(0.5f, 0f, in ramp);
            for (int s = 1; s < 32; s++)
                Assert.AreEqual(first, WakeFoamAgeing.Age01(0.5f, s / 32f, in ramp), 1e-7f,
                    "Scatter 0 must restore the exact shared curve — the control the test above measures " +
                    "the spread against.");
        }

        // ==== the knot curve (the half the shader transcribes) ========================================

        // ==== ShadeMultiply — the operator a self-shaded sprite needs (round 2) ======================

        [Test]
        public void ShadeMultiply_IsBitExactAtStrengthZero()
        {
            // The A/B, and it is exact rather than close because multiplying by 1 is exact in IEEE.
            var legacy = new Color(0.83f, 0.91f, 0.97f, 0.44f);
            Color got = WakeFoamAgeing.ShadeMultiply(legacy, 0.7f, 0.31f, 0f,
                                                     WakeAgeRamp.Default, ShippedPalette(), Waters[1]);
            Assert.AreEqual(legacy.r, got.r, 0f);
            Assert.AreEqual(legacy.g, got.g, 0f);
            Assert.AreEqual(legacy.b, got.b, 0f);
            Assert.AreEqual(legacy.a, got.a, 0f, "alpha belongs to the caller's life fade, always");
        }

        [Test]
        public void ShadeMultiply_PRESERVES_TheSpritesOwnContrast_WhereShadeFlattensIt()
        {
            // THE reason this operator exists. A wake-wave crest sprite carries its own lit crest and
            // dark hollow in its RGB. Shade() lerps every texel toward ONE aged colour, so a bright
            // texel and a dark one converge and the profile flattens into the painted line the wave
            // replaced — which is why #665 excluded the crests from the ramp and left them the one
            // stream that never aged. A multiply SCALES both together, so the ratio survives.
            var ramp = WakeAgeRamp.Default;
            SeaPaletteState palette = ShippedPalette();
            var bright = new Color(1f, 1f, 1f, 1f);
            var dark = new Color(0.45f, 0.45f, 0.45f, 1f);
            const float life = 0.9f;   // well down the ramp, where the flattening would show

            float beforeRatio = dark.r / bright.r;

            Color water = Waters[1];

            Color mulBright = WakeFoamAgeing.ShadeMultiply(bright, life, 0.5f, 1f, in ramp, in palette, water);
            Color mulDark = WakeFoamAgeing.ShadeMultiply(dark, life, 0.5f, 1f, in ramp, in palette, water);
            Assert.AreEqual(beforeRatio, mulDark.r / mulBright.r, 1e-5f,
                "the multiply must preserve the sprite's internal contrast exactly");

            Color lerpBright = WakeFoamAgeing.Shade(bright, life, 0.5f, in ramp, in palette, water);
            Color lerpDark = WakeFoamAgeing.Shade(dark, life, 0.5f, in ramp, in palette, water);
            Assert.Greater(lerpDark.r / lerpBright.r, beforeRatio + 0.05f,
                "…and the lerp must visibly NOT, or there would be no reason for two operators. If " +
                "this ever stops being true, the crests can go back to Shade().");
        }

        [Test]
        public void ShadeMultiply_WalksDownTheRamp_AndNeverBrightens()
        {
            var ramp = WakeAgeRamp.Default;
            SeaPaletteState palette = ShippedPalette();
            var tint = new Color(1f, 1f, 1f, 1f);

            foreach (Color water in Waters)
            {
                float previous = 2f;
                for (float life = 0f; life <= 1.0001f; life += 0.05f)
                {
                    Color c = WakeFoamAgeing.ShadeMultiply(tint, life, 0f, 1f, in ramp, in palette, water);
                    float lum = WakeFoamAgeing.Luminance(c);
                    Assert.LessOrEqual(lum, previous + 1e-4f, "churned water never brightens as it ages");
                    Assert.LessOrEqual(c.r, 1f + 1e-5f,
                        "a multiply by a colour between the water and the foam cannot exceed the tint");
                    previous = lum;
                }
                Assert.Less(previous, WakeFoamAgeing.Luminance(tint) * 0.9f,
                    "…and it must actually END somewhere darker, or the crest still never changes colour");
            }
        }

        [Test]
        public void ShadeMultiply_RespectsTheMasterStrength_Too()
        {
            // Two dials multiply rather than fight: the wave's own AgeStrength and the ramp master.
            var off = WakeAgeRamp.Off;
            var tint = new Color(0.9f, 0.95f, 1f, 1f);
            Color got = WakeFoamAgeing.ShadeMultiply(tint, 0.8f, 0.2f, 1f, in off, ShippedPalette(), Waters[1]);
            Assert.AreEqual(tint.r, got.r, 0f, "the ramp master at 0 must silence this path too");
        }

        [Test]
        public void Knots_HitTheThreeStops_AndAreMonotone()
        {
            var r = WakeAgeRamp.Default;

            Assert.AreEqual(0f, WakeFoamAgeing.Knots(0f, r.WhiteHold, r.BlueReach, r.DeepReach), 1e-6f);
            Assert.AreEqual(0f, WakeFoamAgeing.Knots(r.WhiteHold, r.WhiteHold, r.BlueReach, r.DeepReach), 1e-6f,
                "White must be held all the way to the WhiteHold knot — that hold IS 'white only at the " +
                "moment of churn'.");
            Assert.AreEqual(0.5f, WakeFoamAgeing.Knots(r.BlueReach, r.WhiteHold, r.BlueReach, r.DeepReach), 1e-5f,
                "The BlueReach knot is where the foam has become the lifted water (W4-1; it was the sea's " +
                "shallow blue).");
            Assert.AreEqual(1f, WakeFoamAgeing.Knots(r.DeepReach, r.WhiteHold, r.BlueReach, r.DeepReach), 1e-5f);
            Assert.AreEqual(1f, WakeFoamAgeing.Knots(1f, r.WhiteHold, r.BlueReach, r.DeepReach), 1e-6f);

            float prev = -1f;
            for (int i = 0; i <= 500; i++)
            {
                float v = WakeFoamAgeing.Knots(i / 500f, r.WhiteHold, r.BlueReach, r.DeepReach);
                Assert.GreaterOrEqual(v, prev - 1e-6f, "The age curve must never run backwards.");
                prev = v;
            }
        }

        [Test]
        public void Knots_SurviveAMisTunedConfig()
        {
            // Inverted knots, out-of-range knots, all-equal knots: a config the owner can produce by
            // dragging sliders. None of them may invert the ramp, divide by zero, or return NaN.
            float[][] bad =
            {
                new[] { 0.9f, 0.2f, 0.1f },     // fully inverted
                new[] { -1f, 2f, -5f },         // out of range
                new[] { 0.5f, 0.5f, 0.5f },     // degenerate
                new[] { 1f, 1f, 1f },           // all at the top
            };

            foreach (float[] k in bad)
            {
                float prev = -1f;
                for (int i = 0; i <= 100; i++)
                {
                    float v = WakeFoamAgeing.Knots(i / 100f, k[0], k[1], k[2]);
                    Assert.IsFalse(float.IsNaN(v) || float.IsInfinity(v),
                        $"Knots({i / 100f}, {k[0]}, {k[1]}, {k[2]}) was not a number.");
                    Assert.GreaterOrEqual(v, 0f);
                    Assert.LessOrEqual(v, 1f);
                    Assert.GreaterOrEqual(v, prev - 1e-6f,
                        "A mis-tuned config must degrade the look, never invert the ramp.");
                    prev = v;
                }
            }
        }

        // ==== determinism (rule 5) ====================================================================

        [Test]
        public void Decorrelate_IsStable_AndItsSaltsDoNotCorrelate()
        {
            for (int s = 0; s < 16; s++)
            {
                float seed = s / 16f;
                Assert.AreEqual(WakeFoamAgeing.Decorrelate(seed, 0x51u),
                                WakeFoamAgeing.Decorrelate(seed, 0x51u),
                    "The same seed must always give the same variation — the wake is deterministic " +
                    "(rule 5), not System.Random.");
            }

            // The two salts the ramp uses must not walk together, or a puff's shade jitter would just
            // restate its age offset and the variance would be half what it looks like.
            int agree = 0;
            const int n = 256;
            for (int s = 0; s < n; s++)
            {
                float a = WakeFoamAgeing.Decorrelate(s / (float)n, 0x51u);
                float b = WakeFoamAgeing.Decorrelate(s / (float)n, 0xA7u);
                if (Mathf.Abs(a - b) < 0.02f) agree++;
            }
            // Two independent uniforms land within 0.02 of each other about 4% of the time; 15% is a
            // generous ceiling that still fails hard if the salts collapse onto one stream.
            Assert.Less(agree, n * 0.15f,
                "The ramp offset and the shade jitter came out correlated, so a puff's two 'independent' " +
                "variations are one variation wearing two names.");
        }

        [Test]
        public void Decorrelate_SpansItsRange()
        {
            float lo = float.MaxValue, hi = float.MinValue;
            for (int s = 0; s < 512; s++)
            {
                float v = WakeFoamAgeing.Decorrelate(s / 512f, 0x51u);
                lo = Mathf.Min(lo, v);
                hi = Mathf.Max(hi, v);
                Assert.GreaterOrEqual(v, 0f);
                Assert.Less(v, 1f);
            }
            Assert.Less(lo, 0.05f, "The hash must reach the bottom of its range or the scatter is one-sided.");
            Assert.Greater(hi, 0.95f, "The hash must reach the top of its range.");
        }
    }
}
