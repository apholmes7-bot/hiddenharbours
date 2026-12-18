using System.IO;
using HiddenHarbours.Art;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// The open-sea audit's fourth pass: the swell's relief in ordinary weather, caps that age inside and leave
    /// remnants between them in a storm, and storm lanes that age on the water instead of sliding along whole.
    /// Arithmetic and source text only; how each LOOKS is a plate and an eyeball.
    /// </summary>
    public class OpenSeaFourthPassTests
    {
        const string WaterShaderPath = "Assets/_Project/Art/Shaders/HiddenHarboursWater.shader";
        const string WaterMatPath = "Assets/_Project/Art/Materials/Water.mat";

        static string Shader() => File.ReadAllText(WaterShaderPath);
        static string Mat() => File.ReadAllText(WaterMatPath);

        // [faces] ---- the swell's relief in ordinary weather -------------------------------------------------------

        static readonly Vector4 Low = new Vector4(4f, 0.1f, 0.3f, 2f);

        [Test]
        public void TheLift_AtOneOne_IsTheThirdPassAdd()
        {
            var one = new Vector4(1f, 1f, 0f, 0f);
            foreach (float face in new[] { -0.4f, -0.05f, 0.02f, 0.3f })
                foreach (float rough in new[] { 0.05f, 0.2f, 0.5f })
                    foreach (float sun in new[] { 0f, 0.6f, 1f })
                        Assert.AreEqual(WaveFaceReadMath.LowAdd(face, 1f, rough, Low, 0.9f, sun),
                                        WaveFaceReadMath.LowAddLifted(face, 1f, rough, Low, 0.9f, sun, one), 1e-6f);
        }

        [Test]
        public void TheLift_RaisesTheCeiling_AndHoldsTheLowSunBack()
        {
            var lift = new Vector4(3.5f, 0.4f, 0f, 0f);
            float noon = WaveFaceReadMath.LowAdd(0.3f, 1f, 0.2f, Low, 0.9f, 0f);
            Assert.AreEqual(noon * 3.5f, WaveFaceReadMath.LowAddLifted(0.3f, 1f, 0.2f, Low, 0.9f, 0f, lift), 1e-6f,
                "at noon the relief is the face shade's own times x");
            float gold = WaveFaceReadMath.LowAddLifted(0.3f, 1f, 0.2f, Low, 0.9f, 1f, lift);
            float goldAll = WaveFaceReadMath.LowAdd(0.3f, 1f, 0.2f, Low, 0.9f, 1f) * 3.5f;
            Assert.Less(gold, goldAll, "the low sun keeps only y of its own gain, so golden hour is not doubled");
            Assert.Greater(gold, noon * 3.5f, "but still more than noon");
            Assert.AreEqual(0f, WaveFaceReadMath.LowAddLifted(0.3f, 1f, 0.05f, Low, 0.9f, 1f, lift), 1e-7f,
                "calm stays exactly calm");
        }

        [Test]
        public void TheShader_CarriesTheLift_AndTheMaterialShipsIt()
        {
            string src = Shader();
            StringAssert.Contains("_FaceReadLift (\"Face read lift", src);
            StringAssert.Contains("max(_FaceReadLift.x, 1.0)", src);
            StringAssert.Contains("SunGlitterGate(_SunElevation) * saturate(_FaceReadLift.y)", src);
            StringAssert.Contains("- _FaceReadLift: {r: 3.5, g: 0.4, b: 0, a: 0}", Mat());
        }

        // [caps] ---- caps that age inside, and remnants between them ---------------------------------------------

        static readonly Vector4 Crest = new Vector4(1f, 0.7f, 0.38f, 1f);
        static readonly Vector4 Tear = new Vector4(0.8f, 0.7f, 0.5f, 0.35f);
        const float StormOnset = 0.4f, Span = 0.25f, Soft = 0.05f;
        static readonly Vector4 Lip = new Vector4(1f, 3f, 0.8f, 0.06f);
        static readonly Vector4 LipShape = new Vector4(2.5f, 0.2f, 0.15f, 0.2f);
        static readonly Vector4 Age = new Vector4(0.35f, 0.08f, 0.6f, 0.5f);

        [Test]
        public void NoAgeing_IsTheThirdPassLip()
        {
            var off = new Vector4(0f, 0f, 0f, 0.5f);
            foreach (float hn in new[] { 0.2f, 0.45f, 0.6f, 0.9f })
                foreach (float pc in new[] { 0f, 0.5f, 1f })
                    foreach (float fine in new[] { 0.3f, 0.75f, 1f })
                        foreach (float rough in new[] { 0.5f, 0.99f })
                        {
                            WhitecapCrestMath.Lip(hn, pc, 0.9f, fine, Soft, rough, Crest, StormOnset, Tear, Span, Lip, LipShape,
                                                  out float c0, out float a0);
                            WhitecapCrestMath.LipAged(hn, pc, 0.9f, fine, Soft, rough, Crest, StormOnset, Tear, Span, Lip,
                                                      LipShape, off, out float c1, out float a1);
                            Assert.AreEqual(c0, c1, 1e-6f);
                            Assert.AreEqual(a0, a1, 1e-6f);
                        }
        }

        [Test]
        public void ALipsInside_WalksIntoTheMidTones_AndItsCoreIsOffPureWhite()
        {
            WhitecapCrestMath.LipAged(1f, 0f, 1f, 1f, Soft, 0.99f, Crest, StormOnset, Tear, Span, Lip, LipShape, Age,
                                      out float coreCover, out float coreAge);
            WhitecapCrestMath.LipAged(1f, 0f, 1f, 0.5f, Soft, 0.99f, Crest, StormOnset, Tear, Span, Lip, LipShape, Age,
                                      out float inCover, out float inAge);
            Assert.Greater(coreCover, 0.9f, "the core is still whole");
            Assert.GreaterOrEqual(coreAge, Age.y - 1e-6f, "never under the floor: off pure white");
            Assert.Greater(inAge, coreAge + 0.05f, "where the wind field is lower the inside is older");
        }

        [Test]
        public void AStorm_LeavesRemnantsBetweenItsCaps_ABuildingSeaDoesNot()
        {
            // between the caps: under the onset, where no lip stands
            float hn = StormOnset * 0.45f;
            WhitecapCrestMath.LipAged(hn, 0f, 0.2f, 1f, Soft, 0.99f, Crest, StormOnset, Tear, Span, Lip, LipShape, Age,
                                      out float storm, out float stormAge);
            WhitecapCrestMath.Lip(hn, 0f, 0.2f, 1f, Soft, 0.99f, Crest, StormOnset, Tear, Span, Lip, LipShape,
                                  out float before, out _);
            Assert.Greater(storm, before + 0.2f, "old foam lies between the storm's caps");
            Assert.AreEqual(Mathf.Clamp01(Tear.w * 2f), stormAge, 1e-6f, "aged to twice the caps' reach");
            WhitecapCrestMath.LipAged(hn, 0f, 0.2f, 1f, Soft, Crest.z, Crest, StormOnset, Tear, Span, Lip, LipShape, Age,
                                      out float building, out _);
            Assert.AreEqual(0f, building, 1e-6f, "none at the caps' first roughness");
        }

        [Test]
        public void TheShader_CarriesTheAgeing_AndTheMaterialShipsIt()
        {
            string src = Shader();
            StringAssert.Contains("_CapLipAge             (\"Cap lip ageing", src);
            StringAssert.Contains("lipAge = max(lipAge + _CapLipAge.x * (1.0 - fine), _CapLipAge.y);", src);
            StringAssert.Contains("twin: WhitecapCrestMath.LipAged", src);
            StringAssert.Contains("- _CapLipAge: {r: 0.35, g: 0.08, b: 0.6, a: 0.5}", Mat());
        }

        // [lanes] ---- storm lanes age on the water -----------------------------------------------------------------

        [Test]
        public void TheLanesAgeing_IsOffAtZero_AndAddsItsReach()
        {
            var off = new Vector4(0f, 3f, 2f, 0f);
            var on = new Vector4(0.6f, 3f, 2f, 0f);
            Assert.AreEqual(0.27f, StormFoamLaneMath.Aged(0.27f, 0.9f, off), 1e-7f);
            Assert.AreEqual(0.27f + 0.6f * 0.5f, StormFoamLaneMath.Aged(0.27f, 0.5f, on), 1e-6f);
            Assert.AreEqual(1f, StormFoamLaneMath.Aged(0.7f, 1f, on), 1e-7f);
            // a heart (the trimmed age's youngest) can now reach the sheet's full age tear, at half its age
            Assert.GreaterOrEqual(StormFoamLaneMath.Aged(StormFoamLaneMath.TrimmedAge(0.4f, 1f, 0.3f), 0.6f, on), 0.5f);
        }

        [Test]
        public void TheShader_CarriesTheLanesAgeing_AndTheMaterialShipsIt()
        {
            string src = Shader();
            StringAssert.Contains("_StormLaneAge          (\"Storm lanes age on the water", src);
            StringAssert.Contains("twin: StormFoamLaneMath.Aged", src);
            StringAssert.Contains("stormAge01 = saturate(stormAge01 + _StormLaneAge.x * EvolvingField(", src);
            StringAssert.Contains("- _StormLaneAge: {r: 0.6, g: 3, b: 2, a: 0}", Mat());
        }

        // [end]
    }
}
