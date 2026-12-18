using System.IO;
using HiddenHarbours.Art;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// The open-sea audit's sixth pass, one section per fix: crisp sun glints and small faces that catch the light,
    /// cap ends that thin and break, the art grid where the sea is shown, softer rain specks, eased trough edges,
    /// sparkles that ride the waves, a wandering envelope band, and shorter cloud bands. Arithmetic and source
    /// text only; how each LOOKS is a plate and an eyeball.
    /// </summary>
    public class OpenSeaSixthPassTests
    {
        const string WaterShaderPath = "Assets/_Project/Art/Shaders/HiddenHarboursWater.shader";
        const string WaterMatPath = "Assets/_Project/Art/Materials/Water.mat";

        static string Shader() => File.ReadAllText(WaterShaderPath).Replace("\r\n", "\n");
        static string Mat() => File.ReadAllText(WaterMatPath).Replace("\r\n", "\n");

        // [glints] ---- crisp sun glints, and small faces that catch the light -------------------------------------

        static readonly Vector4 Crisp = new Vector4(2f, 0.75f, 1f, 2f);

        [Test]
        public void CrispGlints_Off_AddNothing_AndOn_ShineOnlyWhereTheyFaceTheSun()
        {
            var off = new Vector4(0f, 0.75f, 1f, 2f);
            Assert.AreEqual(0f, WaterReflection.CrispGlint(1f, 1f, 1f, off), 1e-7f);
            Assert.AreEqual(2f, WaterReflection.CrispGlint(1f, 0.9f, 1f, Crisp), 1e-6f, "a kept piece facing the sun");
            Assert.AreEqual(0f, WaterReflection.CrispGlint(1f, 0.5f, 1f, Crisp), 1e-7f, "turned away, none");
            Assert.AreEqual(0f, WaterReflection.CrispGlint(0f, 0.9f, 1f, Crisp), 1e-7f, "a dropped piece, none");
        }

        [Test]
        public void CrispGlints_KeepTheSun_AtGoldenHour_InItsWarmColour()
        {
            Assert.AreEqual(2f, WaterReflection.CrispGlint(1f, 0.9f, 0.02f, Crisp), 1e-6f,
                            "a low sun keeps z of the sun: golden hour is not empty");
            Assert.AreEqual(0f, WaterReflection.GlintSkyShare(0f), 1e-7f, "at the horizon the glitter's colour");
            Assert.AreEqual(1f, WaterReflection.GlintSkyShare(WaterReflection.SunGlintWarmEnd), 1e-6f);
        }

        [Test]
        public void FaceLight_LeavesTheCalmMirror_AndLightsAndDarkensTheTiltedFaces()
        {
            Assert.AreEqual(1f, WaterReflection.FaceLight(0.9f, 0f, Crisp), 1e-7f, "a dead calm's mirror is untouched");
            Assert.Greater(WaterReflection.FaceLight(0.7f, 1f, Crisp), 1.2f, "a face that catches the light");
            Assert.Less(WaterReflection.FaceLight(0.3f, 1f, Crisp), 0.8f, "a face turned from it");
            Assert.AreEqual(1f, WaterReflection.FaceLight(0.9f, 1f, new Vector4(2f, 0.75f, 1f, 0f)), 1e-7f, "w 0");
        }

        [Test]
        public void TheGlints_NeedASea_SoACalmKeepsItsMirror_AndAFogItsGrey()
        {
            var sea = new Vector4(0.3f, 0.36f, 0f, 0f);
            Assert.AreEqual(1f, WaterReflection.GlintSeaGate(0.15f, Vector4.zero), 1e-7f, "y 0: no gate");
            Assert.AreEqual(0f, WaterReflection.GlintSeaGate(0.15f, sea), 1e-7f, "a calm (sea state 0.15)");
            Assert.AreEqual(0f, WaterReflection.GlintSeaGate(0.276f, sea), 1e-7f, "the fog view's sea (0.276)");
            Assert.AreEqual(1f, WaterReflection.GlintSeaGate(0.36f, sea), 1e-6f, "a breeze (0.36): whole");
            Assert.AreEqual(0.5f, WaterReflection.GlintSeaGate(0.33f, sea), 1e-5f, "half way, a smoothstep");
        }

        [Test]
        public void TheShader_CarriesTheCrispGlints_AndTheMaterialShipsThem()
        {
            string src = Shader();
            StringAssert.Contains("glintSea = smoothstep(_SunGlintSea.x, _SunGlintSea.y, _Chop);", src);
            StringAssert.Contains("* _SunGlintCrisp.x * max(sunUp, saturate(_SunGlintCrisp.z)) * glintSea;", src);
            StringAssert.Contains("- _SunGlintSea: {r: 0.3, g: 0.36, b: 0, a: 0}", Mat());
            StringAssert.Contains("_SunGlintCrisp        (\"Sun glints, crisp", src);
            StringAssert.Contains("reflectionRGB *= 1.0 + clamp((surf - 0.5) * 2.0 * _SunGlintCrisp.w, -0.5, 0.5) * tiltShare * glintSea;", src);
            StringAssert.Contains("#define SUN_GLINT_WARM_END 0.25", src);
            StringAssert.Contains("- _SunGlintCrisp: {r: 2, g: 0.75, b: 1, a: 2}", Mat());
        }

        // [end] ------------------------------------------------------------------------------------------------------
    }
}
