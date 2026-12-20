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

        // [crestlift] ---- short breaking sections in a moderate sea's lulls ---------------------------------------

        static readonly Vector4 Crest = new Vector4(1f, 0.7f, 0.38f, 1f);
        static readonly Vector4 Lift = new Vector4(0.6f, 3f, 0.3f, 4f);

        [Test]
        public void CrestLift_Off_ChangesNothing()
        {
            WhitecapCrestMath.CrestLifted(0.4f, 0.01f, 0.45f, Crest, new Vector4(0f, 4f, 0.7f, 0f), 1f, 0.5f,
                                          out float c, out float a);
            Assert.AreEqual(0.4f, c, 1e-7f);
            Assert.AreEqual(0.01f, a, 1e-7f);
        }

        [Test]
        public void CrestLift_RaisesALullInItsPatches_AndLeavesAStormItsOwnCount()
        {
            WhitecapCrestMath.CrestLifted(0.4f, 0.01f, 0.45f, Crest, Lift, 0.1f, 0.5f, out float cOut, out float aOut);
            Assert.AreEqual(0.4f, cOut, 1e-7f, "outside a patch (noise under z) nothing is raised");
            Assert.AreEqual(0.01f, aOut, 1e-7f);
            WhitecapCrestMath.CrestLifted(0.4f, 0.01f, 0.45f, Crest, Lift, 1f, 0.5f, out float cIn, out float aIn);
            Assert.Greater(cIn, 0.4f + 0.3f, "a moderate sea's patch: the crest is raised");
            Assert.Greater(aIn, 0.5f, "and its lull counts as high enough to break");
            WhitecapCrestMath.CrestLifted(0.4f, 0.01f, 1f, Crest, Lift, 1f, 0.5f, out float cStorm, out float aStorm);
            Assert.AreEqual(0.4f, cStorm, 1e-6f, "a full storm keeps its own count");
            Assert.AreEqual(0.01f, aStorm, 1e-6f);
        }

        [Test]
        public void TheShader_CarriesTheCrestLift_AndTheMaterialShipsIt()
        {
            string src = Shader();
            StringAssert.Contains("ccCrest += _CapCrestLift.x * ccLiftPatch;", src);
            StringAssert.Contains("ccLocalAmp += _CapCrestLift.w * _WhitecapOnsetAmp * ccLiftPatch;", src);
            StringAssert.Contains("- _CapCrestLift: {r: 0.6, g: 3, b: 0.3, a: 4}", Mat());
        }

        // [fray] ---- frayed cap ends -------------------------------------------------------------------------------

        static readonly Vector4 Tear = new Vector4(0.5f, 0.35f, 0.4f, 0.25f);
        static readonly Vector4 LipV = new Vector4(1f, 3f, 1f, 0f);
        static readonly Vector4 Shape = new Vector4(2f, 0.3f, 0.1f, 0.3f);
        static readonly Vector4 Ends = new Vector4(0.15f, 0.05f, 0.065f, 0.012f);
        static readonly Vector4 Fray = new Vector4(0.05f, 2f, 0.5f, 0.03f);

        static float Body(float field, Vector4 fray, float frayHash, float hn = 0.95f)
        {
            WhitecapCrestMath.LipFrayed(hn, 0f, field, field, 0.01f, 0.6f, Crest, 0.45f, Tear, 0.2f, LipV, Shape,
                                        Vector4.zero, Vector4.zero, Vector4.zero, Ends, 0f, fray, frayHash,
                                        out float cover, out _);
            return cover;
        }

        [Test]
        public void Fray_Off_IsTheLipEnded()
        {
            foreach (float field in new[] { 0.3f, 0.45f, 0.5f, 0.6f })
            {
                WhitecapCrestMath.LipEnded(0.95f, 0f, field, field, 0.01f, 0.6f, Crest, 0.45f, Tear, 0.2f, LipV, Shape,
                                           Vector4.zero, Vector4.zero, Vector4.zero, Ends, 0f, out float want, out _);
                Assert.AreEqual(want, Body(field, WhitecapCrestMath.FrayOff, 0.99f), 1e-6f, "field " + field);
            }
        }

        [Test]
        public void Fray_BreaksTheLastCells_AndKeepsTheMiddle()
        {
            float middle = 0.8f;
            Assert.Greater(Body(middle, WhitecapCrestMath.FrayOff, 0f), 0f, "a lip's middle stands");
            Assert.AreEqual(Body(middle, WhitecapCrestMath.FrayOff, 0f), Body(middle, Fray, 0.99f), 1e-6f,
                            "well inside a lip: kept whatever its hash");
            int broken = 0;
            for (float field = 0.3f; field < 0.6f; field += 0.002f)
            {
                if (Body(field, WhitecapCrestMath.FrayOff, 0.99f) <= 0f) continue;
                if (Body(field, Fray, 0.99f) <= 0f && Body(field, Fray, 0f) > 0f) broken++;
            }
            Assert.Greater(broken, 0, "near a lip's end a high hash drops the cell and a low one keeps it: fragments");
        }

        [Test]
        public void TheShader_CarriesTheFray_AndTheMaterialShipsIt()
        {
            string src = Shader();
            StringAssert.Contains("frayShare = saturate((f - thr) / _CapEndsFray.x);", src);
            StringAssert.Contains("up *= 1.0 - saturate(_CapEndsFray.z) * (1.0 - frayShare);", src);
            StringAssert.Contains("pow(frayShare, max(_CapEndsFray.y, 1e-3)));", src);
            StringAssert.Contains("- _CapEndsFray: {r: 0.05, g: 2, b: 0.5, a: 0.03}", Mat());
        }

        // [rim] ---- a dark face's rim and the next band's foot ----------------------------------------------------

        static readonly Vector4 Rim = new Vector4(0.35f, 0.35f, 3f, 0f);
        static readonly Vector4 Ease = new Vector4(0.75f, 0.35f, 0f, 0f);
        const float Bands = 7f;

        [Test]
        public void Rim_Off_IsTheEase()
        {
            for (float vN = 0f; vN <= 1f; vN += 0.01f)
            {
                float q = WaterRipple.Band01(vN, Bands, 0.2f, 0.5f);
                Assert.AreEqual(WaterRipple.TroughEased(q, vN, Bands, Ease),
                                WaterRipple.TroughRimmed(q, vN, Bands, new Vector4(0f, 0f, 3f, 0f), Ease), 1e-7f, "vN " + vN);
            }
        }

        [Test]
        public void Rim_CrossesTheDarkStep_InPartTones_AndKeepsTheHearts()
        {
            const float span = Bands - 1f;
            float step = 1f / span;
            // the darkest band's heart, top rim, the next band's foot and its heart
            Assert.AreEqual(0f, WaterRipple.TroughRimmed(0f, 0.0f, Bands, Rim, Ease), 1e-6f, "the dark heart stays");
            Assert.AreEqual(step / 3f, WaterRipple.TroughRimmed(0f, 0.4f / span, Bands, Rim, Ease), 1e-6f, "its top: a third up");
            Assert.AreEqual(step - step / 3f, WaterRipple.TroughRimmed(step, 0.6f / span, Bands, Rim, Ease), 1e-6f,
                            "the next band's foot: a third down");
            Assert.AreEqual(step, WaterRipple.TroughRimmed(step, 1f / span, Bands, Rim, Ease), 1e-6f, "its heart stays");
            Assert.AreEqual(4f * step, WaterRipple.TroughRimmed(4f * step, 3.6f / span, Bands, Rim, Ease), 1e-6f,
                            "above the mean nothing moves");
        }

        [Test]
        public void TheShader_CarriesTheRim_AndTheMaterialShipsIt()
        {
            string src = Shader();
            StringAssert.Contains("bool troughRimOn = _EnvelopeTroughRim.x > 0.0 || _EnvelopeTroughRim.y > 0.0;", src);
            StringAssert.Contains("q += (rimUp - footDown) / (max(_EnvelopeTroughRim.z, 1.0) * rimSpan);", src);
            StringAssert.Contains("[branch] if (!troughRimOn && _EnvelopeTroughEase.x > 0.0 && q < 0.5)", src);
            StringAssert.Contains("- _EnvelopeTroughRim: {r: 0.35, g: 0.35, b: 3, a: 0}", Mat());
        }

        // [ground] ---- whole ground cells --------------------------------------------------------------------------

        [Test]
        public void GroundCells_Off_ChangeNothing_AndOn_ReadOneCellCentre()
        {
            Assert.AreEqual(1.2345f, WaterArtCell.NearestGroundCellY(1.2345f, 32f, false), 1e-7f);
            float a = WaterArtCell.NearestGroundCellY(1.001f, 32f, true);
            float b = WaterArtCell.NearestGroundCellY(1.030f, 32f, true);
            Assert.AreEqual(a, b, 1e-6f, "two ground points in one art cell read the same centre");
            Assert.AreEqual((32f + 0.5f) / 32f, a, 1e-6f);
        }

        [Test]
        public void TheShader_CarriesTheGroundCells_AndTheMaterialShipsThem()
        {
            string src = Shader();
            StringAssert.Contains("[branch] if (_ArtGridSnap > 0.5 && _ArtCellSnap.x > 0.5 && _ArtCellGround.x > 0.5)", src);
            StringAssert.Contains("worldXY.y = (floor(worldXY.y * artPpu) + 0.5) / artPpu;", src);
            StringAssert.Contains("- _ArtCellGround: {r: 1, g: 0, b: 0, a: 0}", Mat());
        }

        // [fogswell] ---- a little swell kept in fog and rain -----------------------------------------------------

        [Test]
        public void TheFogPreset_KeepsALittleSwell_StillUnderTheClearSea()
        {
            string fog = File.ReadAllText(FogMatPath).Replace("\r\n", "\n");
            StringAssert.Contains("    - _SwellFaceShade: 0.2\n", fog);
            StringAssert.Contains("    - _OceanSwellStrength: 0.1\n", fog);
            StringAssert.Contains("    - _SwellFaceShade: 0.22\n", Mat(), "fog stays muted: under the clear sea's face shade");
            StringAssert.Contains("    - _OceanSwellStrength: 0.12\n", Mat());
        }
    }
}
