using System.IO;
using HiddenHarbours.Art;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// The open-sea audit's second pass: the sea mist's fog gate, broken ripples, broken drift lines and the sun
    /// glint's ceiling. Arithmetic and source text only; how each LOOKS is a plate and an eyeball.
    /// </summary>
    public class OpenSeaSecondPassTests
    {
        const string WaterShaderPath = "Assets/_Project/Art/Shaders/HiddenHarboursWater.shader";
        const string WaterMatPath = "Assets/_Project/Art/Materials/Water.mat";

        static string Shader() => File.ReadAllText(WaterShaderPath);
        static string Mat() => File.ReadAllText(WaterMatPath);

        // [mist] ---- the sea mist's fog gate -------------------------------------------------------------------

        [Test]
        public void SeaMist_IsGoneInClearWeather_AndWholeInFog()
        {
            SeaMistConfig c = SeaMistConfig.Default;
            Assert.AreEqual(0f, AmbientParticleMath.MistFogGate(0.86f, c.FogVisibility, c.ClearVisibility), 0f,
                "a clear day's 0.86 visibility carries no wisps: they read as pale lozenges and orange darts");
            Assert.AreEqual(1f, AmbientParticleMath.MistFogGate(0.38f, c.FogVisibility, c.ClearVisibility), 0f, "fog");
            Assert.AreEqual(1f, AmbientParticleMath.MistFogGate(0.42f, c.FogVisibility, c.ClearVisibility), 0f, "a storm");
            float prev = 1f;
            for (float v = 0.3f; v <= 1f; v += 0.05f)
            {
                float g = AmbientParticleMath.MistFogGate(v, c.FogVisibility, c.ClearVisibility);
                Assert.LessOrEqual(g, prev + 1e-6f, "thins as the air clears");
                prev = g;
            }
        }

        [Test]
        public void SeaMist_IsASoftWideHaze_NotALozenge()
        {
            SeaMistConfig c = SeaMistConfig.Default;
            Assert.GreaterOrEqual(c.Size, 6f, "many metres across");
            Assert.LessOrEqual(c.Stretch, 2f, "drawn out a little, not into a lozenge");
        }

        // [ripples] ---- broken ripples -------------------------------------------------------------------------

        [Test]
        public void BrokenRipples_ShareZero_IsTheSingleTrain()
        {
            foreach (float s in new[] { -1f, -0.3f, 0.4f, 1f })
                Assert.AreEqual(s, WaterRipple.BrokenSine(s, 0.9f, -0.9f, 0.8f, 0.2f, 0.1f, 0f), 0f);
        }

        [Test]
        public void BrokenRipples_SpacingChangesFromPlaceToPlace()
        {
            WaterRipple.BreakWaveNumbers(10f, 0.3f, out float kA, out float kB);
            Assert.Less(kA, 10f * 0.9f, "one side train is clearly longer");
            Assert.Greater(kB, 10f * 1.1f, "the other clearly shorter");
        }

        [Test]
        public void BrokenRipples_AreStaggered_NeverFlattenedToAPatch()
        {
            // where the wind's train is alone it is drawn whole, and the stagger turns it half a wave over
            Assert.AreEqual(0.7f, WaterRipple.BrokenSine(0.7f, 0.2f, -0.4f, 0f, 0f, 0f, 1f), 1e-6f);
            Assert.AreEqual(-0.7f, WaterRipple.BrokenSine(0.7f, 0.2f, -0.4f, 0f, 0f, 1f, 1f), 1e-6f);
            Assert.AreEqual(0f, WaterRipple.BrokenSine(0.7f, 0.2f, -0.4f, 0f, 0f, 0.5f, 1f), 1e-6f, "the seam");
            Assert.AreEqual(1f, WaterRipple.BrokenSine(1f, 1f, 0f, 1f, 0f, 0f, 1f), 1e-6f,
                "trains that agree keep a whole crest: constant power, not an average");
        }

        [Test]
        public void BrokenRipples_NeverLoseTheWind()
        {
            // where both side trains take over, the wind's train keeps its floor
            float w0 = WaterRipple.BreakFloor;
            float onlyWind = WaterRipple.BrokenSine(1f, 0f, 0f, 1f, 1f, 0f, 1f);
            Assert.AreEqual(w0 / Mathf.Sqrt(w0 * w0 + 2f), onlyWind, 1e-5f);
        }

        [Test]
        public void BrokenRipples_TheShaderAndMaterialMirrorTheTwin()
        {
            string src = Shader();
            StringAssert.Contains("#define RIPPLE_BREAK_PHASE_A 2.1", src);
            StringAssert.Contains("#define RIPPLE_BREAK_PHASE_B 4.4", src);
            StringAssert.Contains("#define RIPPLE_BREAK_LO      0.35", src);
            StringAssert.Contains("#define RIPPLE_BREAK_HI      0.65", src);
            StringAssert.Contains("#define RIPPLE_BREAK_FLOOR   0.25", src);
            StringAssert.Contains("#define RIPPLE_BREAK_DASH    12.0", src);
            StringAssert.Contains("float kA = k / (1.0 + _RippleBreak.w);", src);
            StringAssert.Contains("float kB = k / max(1.0 - _RippleBreak.w, 0.2);", src);
            StringAssert.Contains("#define RIPPLE_BREAK_FLIP_LO 0.47", src);
            StringAssert.Contains("#define RIPPLE_BREAK_FLIP_HI 0.53", src);
            StringAssert.Contains("float w0 = max(1.0 - max(wA, wB), RIPPLE_BREAK_FLOOR);", src);
            StringAssert.Contains(
                "float mixS = clamp((w0 * s0 + wA * sA + wB * sB) * rsqrt(w0 * w0 + wA * wA + wB * wB), -1.0, 1.0);", src);
            StringAssert.Contains("float flip = 1.0 - 2.0 * smoothstep(RIPPLE_BREAK_FLIP_LO, RIPPLE_BREAK_FLIP_HI,", src);
            StringAssert.Contains("s0 = lerp(s0, mixS * flip, saturate(_RippleBreak.x));", src);
            StringAssert.Contains("- _RippleBreak: {r: 1, g: 0.45, b: 0.25, a: 0.24}", Mat());
        }

        // [drift] ---- broken drift lines -----------------------------------------------------------------------

        [Test]
        public void DriftLinePieces_ShareZero_IsTheWholeLane()
        {
            Assert.AreEqual(1f, WaterDriftLines.Piece01(0f, 0.5f, 0f), 0f);
        }

        [Test]
        public void DriftLinePieces_AreCutAndTaper()
        {
            Assert.AreEqual(0f, WaterDriftLines.Piece01(0.45f, 0.5f, 1f), 1e-6f, "under the cut: gone");
            Assert.AreEqual(1f, WaterDriftLines.Piece01(0.5f + WaterDriftLines.BreakTaper, 0.5f, 1f), 1e-6f);
            float mid = WaterDriftLines.Piece01(0.5f + WaterDriftLines.BreakTaper * 0.5f, 0.5f, 1f);
            Assert.That(mid, Is.GreaterThan(0.2f).And.LessThan(0.8f), "a tapering end, not a hard block");
        }

        [Test]
        public void DriftLinePieces_TheShaderAndMaterialMirrorTheTwin()
        {
            string src = Shader();
            StringAssert.Contains("#define DRIFT_BREAK_TAPER 0.25", src);
            StringAssert.Contains("#define DRIFT_BREAK_ACROSS 2.0", src);
            StringAssert.Contains("lanes *= lerp(1.0, piece, saturate(_DriftLineBreak.x));", src);
            StringAssert.Contains("- _DriftLineBreak: {r: 1, g: 1, b: 0.6, a: 0}", Mat());
            // dimmed with the pieces: a whole lit piece at 0.35 still read as a tube light (k25/k26 A/B)
            StringAssert.Contains("- _DriftLineStrength: 0.2\n", Mat());
        }

        // [glint] ---- the sun glint's ceiling ------------------------------------------------------------------

        [Test]
        public void AGlint_AddsAtMostTheCeiling()
        {
            // Water.mat: strength 0.25, sparkle gain 10 -> a lit glint's mask is 10
            float mask = WaterLowSun.GlintCeiling(10f, 0.25f, 1f, 1f, 0.6f);
            Assert.LessOrEqual(mask * 0.25f, 0.6f + 1e-5f);
            Assert.AreEqual(0.3f, WaterLowSun.GlintCeiling(0.3f, 0.25f, 1f, 1f, 0.6f), 1e-6f, "a faint glint is untouched");
            Assert.AreEqual(10f, WaterLowSun.GlintCeiling(10f, 0.25f, 1f, 0f, 0.6f), 0f, "share 0: exact");
        }

        [Test]
        public void TheGlintCeiling_TheShaderAndMaterialMirrorTheTwin()
        {
            StringAssert.Contains(
                "min(sunPathMask, max(_SunGlitterCeil.y, 0.0) / max(_SunGlitterStrength * sunGate, 1e-4)),", Shader());
            StringAssert.Contains("- _SunGlitterCeil: {r: 1, g: 0.6, b: 0, a: 0}", Mat());
        }

        [Test]
        public void ADustMote_IsWholeArtPixels_OnTheArtGrid()
        {
            // the speck near 1278,348 in the Moderate closest view was a dust mote: a sub-pixel dot with a half-alpha
            // ring placed anywhere, so it read soft and off the grid
            Assert.AreEqual(1, DustMotes.MotePixels(DustMoteConfig.Default.Size), "the default mote is one art pixel");
            Assert.AreEqual(1, DustMotes.MotePixels(0.001f), "never under one");
            Assert.AreEqual(3, DustMotes.MotePixels(0.4f));
            const float px = 1f / DustMotes.ArtPixelsPerUnit;
            Vector2 one = DustMotes.OnArtGrid(new Vector2(1.013f, -2.271f), 1);
            Assert.AreEqual(0.5f, Mathf.Repeat(one.x / px, 1f), 1e-4f, "an odd square sits on a pixel's centre");
            Assert.AreEqual(0.5f, Mathf.Repeat(one.y / px, 1f), 1e-4f);
            Assert.LessOrEqual(Mathf.Abs(one.x - 1.013f), px * 0.5f + 1e-6f);
            Vector2 two = DustMotes.OnArtGrid(new Vector2(1.013f, -2.271f), 2);
            Assert.AreEqual(0f, Mathf.Abs(two.x / px - Mathf.Round(two.x / px)), 1e-4f, "an even square on a grid line");
        }
        // [end]
    }
}
