using System.IO;
using HiddenHarbours.Art;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// The open-sea audit's seventh pass, one section per fix: tamed sun glints, short breaking sections in a
    /// moderate sea's lulls, frayed cap ends, a dark face's rim and the next band's foot, whole ground cells, and a
    /// little swell kept in fog and rain. Arithmetic and source text only; how each LOOKS is a plate and an eyeball
    /// (the white-pixel order breeze &lt; Moderate &lt; storm is measured on the motion frames, not here).
    /// </summary>
    public class OpenSeaSeventhPassTests
    {
        const string WaterShaderPath = "Assets/_Project/Art/Shaders/HiddenHarboursWater.shader";
        const string WaterMatPath = "Assets/_Project/Art/Materials/Water.mat";
        const string FogMatPath = "Assets/_Project/Art/Materials/WaterPresets/Water_FoggySmother.mat";

        static string Shader() => File.ReadAllText(WaterShaderPath).Replace("\r\n", "\n");
        static string Mat() => File.ReadAllText(WaterMatPath).Replace("\r\n", "\n");

        // [tame] ---- tamed sun glints ------------------------------------------------------------------------------

        static readonly Vector4 Tame = new Vector4(1f, 2f, 0.2f, 0.16f);
        static readonly Vector4 TameOff = new Vector4(0f, 2f, 1f, 0f);

        [Test]
        public void TamedGlints_Off_AreThePassSixGlints()
        {
            Assert.AreEqual(1f, WaterReflection.GlintCutKept(0.99f, TameOff), 1e-7f, "z 1 keeps every cell");
            Assert.AreEqual(0f, WaterReflection.GlintTamed(0f, 2f, TameOff), 1e-7f, "facing away: none, as before");
            Assert.AreEqual(2f, WaterReflection.GlintTamed(1f, 2f, TameOff), 1e-6f, "facing: the whole add, uncapped");
        }

        [Test]
        public void TamedGlints_CutTheStreak_SteadyTheSwing_AndCapTheChips()
        {
            Assert.AreEqual(1f, WaterReflection.GlintCutKept(0.1f, Tame), 1e-7f, "a cell under z is kept");
            Assert.AreEqual(0f, WaterReflection.GlintCutKept(0.5f, Tame), 1e-7f, "a cell over z is dropped");
            Assert.AreEqual(WaterReflection.GlintTamed(0f, 2f, Tame), WaterReflection.GlintTamed(1f, 2f, Tame), 1e-7f,
                            "x 1: a glint no longer comes and goes with the swell's facing");
            Assert.AreEqual(0.16f, WaterReflection.GlintTamed(1f, 2f, Tame), 1e-6f, "capped at w: no solid white chip");
            Assert.AreEqual(0.1f, WaterReflection.GlintTamed(1f, 0.1f, Tame), 1e-6f, "under the cap, unchanged");
        }

        [Test]
        public void TheShader_CarriesTheTamedGlints_AndTheMaterialShipsThem()
        {
            string src = Shader();
            StringAssert.Contains("[branch] if (_SunGlintTame.z < 1.0)", src);
            StringAssert.Contains("lit *= step(FoamHash21(glintCut + float2(57.3, 11.9)), saturate(_SunGlintTame.z));", src);
            StringAssert.Contains("float glintFacing = lerp(step(_SunGlintCrisp.y, glintCos), 1.0, saturate(_SunGlintTame.x));", src);
            StringAssert.Contains("glintAdd = min(glintAdd, _SunGlintTame.w);", src);
            StringAssert.Contains("= (0, 2, 1, 0)", src);
            StringAssert.Contains("- _SunGlintTame: {r: 1, g: 2, b: 0.2, a: 0.16}", Mat());
        }

