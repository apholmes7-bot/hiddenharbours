using System.IO;
using HiddenHarbours.Art;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// The open-sea audit's third pass: crest lips, the storm lanes the caps leave, faces in ordinary weather,
    /// rain and spray on the art grid, no dust motes over water, and the moon's facets. Arithmetic and source text
    /// only; how each LOOKS is a plate and an eyeball.
    /// </summary>
    public class OpenSeaThirdPassTests
    {
        const string WaterShaderPath = "Assets/_Project/Art/Shaders/HiddenHarboursWater.shader";
        const string WaterMatPath = "Assets/_Project/Art/Materials/Water.mat";

        static string Shader() => File.ReadAllText(WaterShaderPath);
        static string Mat() => File.ReadAllText(WaterMatPath);

        // St Peters' shipped crest knobs (WhitecapCrestTests pins them in the material)
        static readonly Vector4 Crest = new Vector4(1f, 0.7f, 0.38f, 1f);
        static readonly Vector4 Tear = new Vector4(0.8f, 0.7f, 0.5f, 0.35f);
        const float StormOnset = 0.4f, Span = 0.25f, Soft = 0.05f;
        static readonly Vector4 Lip = new Vector4(1f, 3f, 0.8f, 0.06f);
        static readonly Vector4 LipShape = new Vector4(2.5f, 0.2f, 0.15f, 0.2f);

        // [lips] ---- crest lips ---------------------------------------------------------------------------------

        [Test]
        public void ALip_IsFreshAtItsCore_AndOlderAtItsFoot()
        {
            WhitecapCrestMath.Lip(1f, 0f, 1f, 1f, Soft, 0.99f, Crest, StormOnset, Tear, Span, Lip, LipShape,
                                  out float coreCover, out float coreAge);
            float footHn = StormOnset + Span * LipShape.x * WhitecapCrestMath.LipFoot * 0.5f;
            WhitecapCrestMath.Lip(footHn, 0f, 1f, 1f, Soft, 0.99f, Crest, StormOnset, Tear, Span, Lip, LipShape,
                                  out float footCover, out float footAge);
            Assert.Greater(coreCover, 0.9f, "the lip's core is whole");
            Assert.Greater(footCover, 0.3f, "its foot is still on: a lip is the band's whole, not its top");
            Assert.Less(coreAge, 0.12f, "fresh white inside the foam walk's white hold");
            Assert.Greater(footAge, coreAge + 0.1f, "the foot is older: the white walks into the mid tones");
        }

        [Test]
        public void ALip_JoinsWhatTheCapLeftAsFlakes()
        {
            // a point low on the band, where the cap's top-of-crest flake is thin, is whole in a lip
            float hn = StormOnset + Span * 0.2f;
            WhitecapCrestMath.Cap(hn, 0f, 1f, Soft, 0.99f, Crest, StormOnset, Tear, Span, out float cap, out _);
            WhitecapCrestMath.Lip(hn, 0f, 1f, 1f, Soft, 0.99f, Crest, StormOnset, Tear, Span, Lip, LipShape,
                                  out float lip, out _);
            Assert.Greater(lip, cap * 2f);
        }

        [Test]
        public void TheResidual_WalksPastTheCapsReach_IntoTheSheetsHoles()
        {
            float hn = StormOnset * 0.8f;   // under the onset, half way down the back
            WhitecapCrestMath.Lip(hn, 1f, 1f, 1f, Soft, 0.99f, Crest, StormOnset, Tear, Span, Lip, LipShape,
                                  out float cover, out float age);
            Assert.Greater(cover, 0f, "the residual is on behind the crest");
            Assert.Greater(age, Tear.w, "older than any cap: the sheet's age tear opens it");
        }

        [Test]
        public void TheThresholdDrop_HelpsABuildingSea_NotAStorm()
        {
            var noDrop = new Vector4(Lip.x, Lip.y, Lip.z, 0f);
            float field = 0.78f;   // just under the Moderate threshold
            float hn = 0.95f;
            WhitecapCrestMath.Lip(hn, 0f, field, field, Soft, 0.475f, Crest, StormOnset, Tear, Span, Lip, LipShape, out float with, out _);
            WhitecapCrestMath.Lip(hn, 0f, field, field, Soft, 0.475f, Crest, StormOnset, Tear, Span, noDrop, LipShape, out float without, out _);
            Assert.Greater(with, without, "Moderate gets a few more lips");
            WhitecapCrestMath.Lip(hn, 0f, field, field, Soft, 1f, Crest, StormOnset, Tear, Span, Lip, LipShape, out float sWith, out _);
            WhitecapCrestMath.Lip(hn, 0f, field, field, Soft, 1f, Crest, StormOnset, Tear, Span, noDrop, LipShape, out float sWithout, out _);
            Assert.AreEqual(sWithout, sWith, 0f, "a full storm keeps its own count");
        }

        [Test]
        public void TheShader_MirrorsTheLipTwin()
        {
            string src = Shader();
            StringAssert.Contains("#define CAP_LIP_FOOT 0.15", src);
            StringAssert.Contains("float thr = lerp(_CapTear.x, _CapTear.y, sea) - _CapLip.w * (1.0 - sea);", src);
            StringAssert.Contains("float up = saturate((hn - onset) / max(_CapCrestSpan * _CapLipShape.x, 1e-3));", src);
            StringAssert.Contains("float body = torn * smoothstep(0.0, CAP_LIP_FOOT, up) * on;", src);
            StringAssert.Contains("float lipAge = (1.0 - up) * _CapLipShape.z + behind * _CapLipShape.w;", src);
            StringAssert.Contains("float oldAge = lerp(saturate(_CapTear.w * 2.0), _CapLipShape.z + _CapLipShape.w, down);", src);
            StringAssert.Contains("[branch] if (_CapLip.x > 0.0)", src, "share 0 skips the lips: bit-exact");
            StringAssert.Contains("ccCover = lerp(ccCover, lipCover, saturate(_CapLip.x));", src);
            StringAssert.Contains("crestDir = trains[j].xy;", src, "the lip lies along the winning train's crest");
            StringAssert.Contains("- _CapLip: {r: 1, g: 3, b: 0.8, a: 0.06}", Mat());
            StringAssert.Contains("- _CapLipShape: {r: 2.5, g: 0.2, b: 0.15, a: 0.2}", Mat());
            Assert.AreEqual(WhitecapCrestMath.LipFoot, 0.15f, 0f);
        }

        // [lanes] ---- the storm lanes the caps leave ---------------------------------------------------------------

        [Test]
        public void ATrimmedLane_SwellsAndPinches_AndSomeAreDropped()
        {
            var vary = new Vector4(1f, 0.6f, 0.3f, 0.6f);
            float d = StormFoamLaneMath.HalfWidth * 0.6f;
            float pinched = StormFoamLaneMath.Trimmed(d, 1f, 1f, 0f, 1f, vary);
            float swelled = StormFoamLaneMath.Trimmed(d, 1f, 1f, 1f, 1f, vary);
            Assert.AreEqual(0f, pinched, 0f, "a pinch is narrower than the old even width");
            Assert.Greater(swelled, StormFoamLaneMath.Lane01(d, 1f, 1f), "a swell is wider");
            Assert.AreEqual(0f, StormFoamLaneMath.Trimmed(0f, 1f, 1f, 0.5f, 0.3f, vary), 0f, "a dropped lane");
        }

        [Test]
        public void ATrimmedLane_IsOlderAtItsThinEnds()
        {
            Assert.Greater(StormFoamLaneMath.TrimmedAge(0.5f, 0.1f, 0.3f), StormFoamLaneMath.TrimmedAge(0.5f, 0.9f, 0.3f));
            Assert.AreEqual(0.5f, StormFoamLaneMath.TrimmedAge(0.5f, 0.9f, 0f), 0f, "spread 0 is the old one age");
        }

        [Test]
        public void TheShader_MirrorsTheTrimmedLanes()
        {
            string src = Shader();
            StringAssert.Contains("#define STORM_LANE_SWELL_FREQ 2.0", src);
            StringAssert.Contains("[branch] if (_StormLaneVary.x > 0.0)", src);
            StringAssert.Contains("float halfW = STORM_LANE_HALF * pieceT * lerp(1.0 - _StormLaneVary.y, 1.0 + _StormLaneVary.y, swell);", src);
            StringAssert.Contains("float kept = step(saturate(_StormLaneVary.w), FoamHash21(float2(idx, 23.9)));", src);
            StringAssert.Contains("* (0.5 - saturate(stormAmount * _FoamSheetStorm.y))), saturate(_StormLaneVary.x));", src);
            StringAssert.Contains("- _StormLaneVary: {r: 1, g: 0.6, b: 0.3, a: 0.6}", Mat());
            StringAssert.Contains("- _StormLaneTrim: {r: 1.8, g: 0.1, b: 0, a: 0}", Mat());
            Assert.AreEqual(StormFoamLaneMath.SwellFrequency, 2f, 0f);
        }

        // [faces] ---- faces in ordinary weather ---------------------------------------------------------------------

        static readonly Vector4 Low = new Vector4(4f, 0.1f, 0.3f, 2f);
        const float FullRough = 0.9f;

        [Test]
        public void Calm_KeepsItsFaces_ExactlyAsTheyWere()
        {
            Assert.AreEqual(0f, WaveFaceReadMath.LowAdd(0.5f, 0.22f, 0.05f, Low, FullRough, 1f), 0f, "calm, even at a low sun");
            Assert.AreEqual(0f, WaveFaceReadMath.LowAdd(0.5f, 0.22f, 0.4f, new Vector4(0f, 0.1f, 0.3f, 2f), FullRough, 1f), 0f, "share 0");
        }

        [Test]
        public void ABreezeAndAModerateSea_ReadTheirFaces_AStormKeepsItsOwn()
        {
            float breeze = WaveFaceReadMath.LowAdd(0.1f, 0.22f, 0.253f, Low, FullRough, 0f);
            float moderate = WaveFaceReadMath.LowAdd(0.1f, 0.22f, 0.475f, Low, FullRough, 0f);
            float storm = WaveFaceReadMath.LowAdd(0.1f, 0.22f, 0.99f, Low, FullRough, 0f);
            Assert.Greater(breeze, 0.005f);
            Assert.Greater(moderate, 0.005f);
            Assert.AreEqual(0f, storm, 1e-6f, "the dark storm water is left as approved");
            Assert.LessOrEqual(moderate, 0.22f * 0.15f + 1e-6f, "never past the face shading's own ceiling");
            Assert.Greater(WaveFaceReadMath.LowAdd(0.1f, 0.22f, 0.253f, Low, FullRough, 1f), breeze * 2f,
                "a low sun reads them more: golden hour was the flattest");
        }

        [Test]
        public void TheShader_MirrorsTheOrdinaryFaces()
        {
            string src = Shader();
            StringAssert.Contains("[branch] if (_FaceReadLow.x > 0.0)", src);
            StringAssert.Contains("col.rgb += clamp(faceSigned * _FaceReadLow.x, -1.0, 1.0) * saturate(_SwellFaceShade) * 0.15", src);
            StringAssert.Contains("return smoothstep(low.y, zIn, roughness) * (1.0 - smoothstep(zIn, max(fullRough, zIn + 1e-3), roughness))", src);
            StringAssert.Contains("- _FaceReadLow: {r: 4, g: 0.1, b: 0.3, a: 2}", Mat());
        }

        // [moon] ---- the moon's facets -------------------------------------------------------------------------------

        [Test]
        public void TheMoonFacets_KeepThePathsDarknessOverall()
        {
            Assert.AreEqual(1f, StarGlintMath.MoonFacetOnShare * StarGlintMath.MoonFacetKeep, 1e-6f);
            // over many hashes and tilts, a facet's mean light is the envelope's (while envelope × keep <= 1)
            const int n = 200;
            float env = 0.1f, sum = 0f;
            for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
                sum += StarGlintMath.MoonFacet(env, StarGlintMath.Facet(i / (float)n, 1f, 0f), (j + 0.5f) / n);
            Assert.AreEqual(env, sum / (n * n), 0.01f);
        }

        [Test]
        public void AMoonFacet_IsFlat_OnOrOff()
        {
            for (float e = 0f; e <= 1f; e += 0.1f)
            for (float f = 0f; f <= 1f; f += 0.1f)
            {
                float v = StarGlintMath.MoonFacet(e, f, 0.37f);
                Assert.IsTrue(v == 0f || v == 1f);
            }
        }

        [Test]
        public void TheShader_MirrorsTheMoonFacets()
        {
            string src = Shader();
            StringAssert.Contains("#define MOON_FACET_LIT  0.5", src);
            StringAssert.Contains("#define MOON_FACET_CORE 0.45", src);
            StringAssert.Contains("#define MOON_FACET_EDGE 1.15", src);
            StringAssert.Contains("#define MOON_FACET_JAG  0.6", src);
            StringAssert.Contains("float core = 1.0 - step(discR * MOON_FACET_CORE * lerp(MOON_FACET_JAG, 1.0, fh), dMoon);", src);
            Assert.AreEqual(StarGlintMath.MoonFacetJag, 0.6f, 0f);
            Assert.IsTrue(StarGlintMath.InMoonCore(0.25f, 1f, 0f), "every run reaches the inner rim");
            Assert.IsFalse(StarGlintMath.InMoonCore(0.3f, 1f, 0f), "a short run stops there");
            Assert.IsTrue(StarGlintMath.InMoonCore(0.4f, 1f, 1f), "a long one reaches the outer rim");
            StringAssert.Contains("float keep = 2.0 / max(1.0 - MOON_FACET_LIT, 1e-3);", src);
            StringAssert.Contains("float pathF = facetLit * step(fh2, pathMask * keep);", src);
            StringAssert.Contains("[branch] if (_MoonFacet.x > 0.0)", src);
            StringAssert.Contains("- _MoonFacet: {r: 1, g: 32, b: 3, a: 3}", Mat());
            Assert.AreEqual(StarGlintMath.MoonFacetLit, 0.5f, 0f);
            Assert.AreEqual(StarGlintMath.MoonFacetCore, 0.45f, 0f);
            Assert.AreEqual(StarGlintMath.MoonFacetEdge, 1.15f, 0f);
        }

        // [particles] ---- rain and spray on the art grid --------------------------------------------------------

        [Test]
        public void ARainStreak_IsOneArtPixelPerRow_InTwoFlatTones()
        {
            for (int slope = 0; slope < RainEmitter.SlantSteps.Length; slope++)
            for (int len = RainEmitter.MinStreakPixels; len <= RainEmitter.MaxStreakPixels; len++)
            {
                int prev = RainEmitter.StreakColumn(slope, len, 0);
                for (int row = 0; row < len; row++)
                {
                    int col = RainEmitter.StreakColumn(slope, len, row);
                    Assert.GreaterOrEqual(col, 0);
                    Assert.LessOrEqual(Mathf.Abs(col - prev), 1, "a stepped line: no gaps between rows");
                    prev = col;
                    byte a = RainEmitter.StreakTone(len, row);
                    Assert.IsTrue(a == RainEmitter.HeadTone || a == RainEmitter.TailTone, "two flat tones, no ramp");
                }
            }
            Assert.AreEqual(RainEmitter.MinStreakPixels, RainEmitter.StreakPixels(0f));
            Assert.AreEqual(0, RainEmitter.SlopeStep(new Vector2(0f, -10f)), "still air falls straight");
            Assert.AreEqual(RainEmitter.SlantSteps.Length - 1, RainEmitter.SlopeStep(new Vector2(-12f, -6f)), "a gale slants it fully");
        }

        [Test]
        public void ASprayPuff_IsWholeArtPixels_InTwoFlatTones()
        {
            for (int n = SprayEmitter.MinPuffPixels; n <= SprayEmitter.MaxPuffPixels; n++)
            {
                int core = 0;
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    byte a = SprayEmitter.PuffTexel(x, y, n);
                    Assert.IsTrue(a == 0 || a == SprayEmitter.PuffCoreTone || a == SprayEmitter.PuffRingTone, "flat tones only");
                    if (a == SprayEmitter.PuffCoreTone) core++;
                }
                Assert.Greater(core, 0, "every puff has a body");
            }
            Assert.AreEqual(SprayEmitter.MinPuffPixels, SprayEmitter.PuffPixels(0f));
            Assert.AreEqual(SprayEmitter.MaxPuffPixels, SprayEmitter.PuffPixels(100f));
        }

        // [motes] ---- dust motes stay over land -------------------------------------------------------------------

        [Test]
        public void DustMotes_ShowOverDryGround_NotOverWater()
        {
            Assert.IsTrue(DustMotes.ShowsOver(0f), "the waterline is dry");
            Assert.IsTrue(DustMotes.ShowsOver(-2f), "land");
            Assert.IsFalse(DustMotes.ShowsOver(0.01f), "the sea");
            Assert.IsFalse(DustMotes.ShowsOver(float.PositiveInfinity), "no terrain is open water");
        }

        // [end]
    }
}
