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
            StringAssert.Contains("- _SunGlintSea: {r: 0.6, g: 0.36, b: 0, a: 0}", Mat());
            StringAssert.Contains("_SunGlintCrisp        (\"Sun glints, crisp", src);
            StringAssert.Contains("reflectionRGB *= 1.0 + clamp((surf - 0.5) * 2.0 * _SunGlintCrisp.w, -0.5, 0.5) * tiltShare * glintSea;", src);
            StringAssert.Contains("#define SUN_GLINT_WARM_END 0.25", src);
            StringAssert.Contains("- _SunGlintCrisp: {r: 2, g: 0.75, b: 1, a: 2}", Mat());
        }

        // [ends] ---- cap ends that thin and break ------------------------------------------------------------------

        static readonly Vector4 Crest = new Vector4(1f, 0.7f, 0.38f, 1f);
        static readonly Vector4 Tear = new Vector4(0.8f, 0.7f, 0.5f, 0.35f);
        const float StormOnset = 0.4f, Span = 0.25f, Soft = 0.05f, Storm = 0.99f;
        static readonly Vector4 Lip = new Vector4(1f, 3f, 0.8f, 0.06f);
        static readonly Vector4 LipShape = new Vector4(2.5f, 0.2f, 0.15f, 0.2f);
        static readonly Vector4 NoAge = new Vector4(0f, 0f, 0f, 0.5f);
        static readonly Vector4 Taper = new Vector4(0.3f, 0.03f, 0f, 0f);
        static readonly Vector4 Trail = new Vector4(1f, 0.5f, 0.15f, 0f);
        static readonly Vector4 Ends = new Vector4(0.15f, 0.05f, 0.065f, 0.012f);

        static float Shaped(float hn, float pc, float field, float rough)
        {
            WhitecapCrestMath.LipShaped(hn, pc, field, field, Soft, rough, Crest, StormOnset, Tear, Span, Lip,
                                        LipShape, NoAge, Taper, Trail, out float cover, out _);
            return cover;
        }

        static float Ended(float hn, float pc, float field, float rough, Vector4 ends, float hash01)
        {
            WhitecapCrestMath.LipEnded(hn, pc, field, field, Soft, rough, Crest, StormOnset, Tear, Span, Lip,
                                       LipShape, NoAge, Taper, Trail, ends, hash01, out float cover, out _);
            return cover;
        }

        [Test]
        public void NoEnds_IsTheClosingPassLip()
        {
            foreach (float hn in new[] { 0.2f, 0.45f, 0.6f, 0.9f })
                foreach (float pc in new[] { -1f, 0f, 1f })
                    foreach (float field in new[] { 0.3f, 0.66f, 0.71f, 0.9f })
                        foreach (float rough in new[] { 0.5f, Storm })
                            Assert.AreEqual(Shaped(hn, pc, field, rough),
                                            Ended(hn, pc, field, rough, WhitecapCrestMath.EndsOff, 0.99f), 1e-6f);
        }

        [Test]
        public void TheEnds_BreakTheirLastCells_AndKeepTheMiddle_AndGrowBackWhatTheyCost()
        {
            float hn = StormOnset + Span * LipShape.x * 0.9f;     // high on the band, a storm: the tear is Tear.y
            // the field as it stands after the lip grows by Ends.z: just over the tear is the very end
            float end = Tear.y - Ends.z + Ends.w * 0.3f, middle = Tear.y + 0.2f, under = Tear.y - Soft - 0.02f;
            Assert.AreEqual(0f, Ended(hn, 0f, end, Storm, Ends, 0.9f), 1e-6f, "the very end's cell, its hash high: broken");
            Assert.Greater(Ended(hn, 0f, end, Storm, Ends, 0.1f), 0.2f, "its hash low: kept, so the end frays");
            Assert.AreEqual(Shaped(hn, 0f, middle, Storm), Ended(hn, 0f, middle, Storm, Ends, 0.99f), 1e-6f,
                            "the middle keeps its whole band, whatever its hash");
            Assert.AreEqual(0f, Shaped(hn, 0f, under, Storm), 1e-6f, "under the torn fringe: no lip before");
            Assert.Greater(Ended(hn, 0f, under, Storm, Ends, 0f), 0.1f, "the grown lip reaches it");
        }

        [Test]
        public void TheShader_CarriesTheEnds_AndTheMaterialShipsThem()
        {
            string src = Shader();
            StringAssert.Contains("_CapLipEnds            (\"Cap lip ends", src);
            StringAssert.Contains("up *= 1.0 - saturate(_CapLipEnds.x) * endNear * endNear;", src);
            StringAssert.Contains("saturate((f - thr) / max(_CapLipEnds.w, 1e-3)));", src);
            StringAssert.Contains("- _CapLipEnds: {r: 0.15, g: 0.05, b: 0.065, a: 0.012}", Mat());
        }

        // [cells] ---- the art grid where the sea is shown ---------------------------------------------------------

        const float Ppu = 32f;

        [Test]
        public void NoLift_IsTheGroundArtGrid_BitForBit()
        {
            foreach (float g in new[] { -3.17f, 0f, 0.01f, 12.345f })
                Assert.AreEqual(WaterArtCell.ShownCellGroundY(g, 0f, Ppu, false),
                                WaterArtCell.ShownCellGroundY(g, 0f, Ppu, true), 1e-6f);
        }

        [Test]
        public void TwoPointsShownInOneScreenCell_AreShadedAlike()
        {
            float lift = 0.4f / Ppu;                                    // the wave lifts the sea 0.4 of a cell
            float a = 100.2f / Ppu - lift, b = 100.9f / Ppu - lift;   // both shown in screen cell 100
            Assert.AreNotEqual(WaterArtCell.ShownCellGroundY(a, lift, Ppu, false),
                               WaterArtCell.ShownCellGroundY(b, lift, Ppu, false), "the ground grid splits them");
            Assert.AreEqual(WaterArtCell.ShownCellGroundY(a, lift, Ppu, true),
                            WaterArtCell.ShownCellGroundY(b, lift, Ppu, true), 1e-6f, "the shown grid does not");
        }

        [Test]
        public void TheShader_CarriesTheShownGrid_AndTheMaterialShipsIt()
        {
            string src = Shader();
            StringAssert.Contains("float  cellLift   : TEXCOORD2;", src);
            StringAssert.Contains("OUT.cellLift = lift;", src);
            StringAssert.Contains("OUT.cellLift = 0.0;", src);
            StringAssert.Contains("worldXY.y = cellY - (IN.cellLift + hhLiftD.x * pxX + hhLiftD.y * pxY);", src);
            StringAssert.Contains("- _ArtCellSnap: {r: 1, g: 0, b: 0, a: 0}", Mat());
        }

        // [rain] ---- softer rain specks ----------------------------------------------------------------------------

        [Test]
        public void RainSpecks_KeepTheirShare()
        {
            Assert.AreEqual(1f, WaterReflection.RainSpeckKept(Vector4.zero), 1e-7f);
            Assert.AreEqual(0.25f, WaterReflection.RainSpeckKept(new Vector4(0.75f, 0f, 0f, 0f)), 1e-6f);
        }

        [Test]
        public void TheShader_SoftensTheRingsOnItsOwnDial_AndTheMaterialShipsIt()
        {
            string src = Shader();
            StringAssert.Contains("objReflPost + RainSpecks(worldXY, dt, t, seaReach);", src);
            StringAssert.Contains("float3 rings = RainRings(worldXY, dt, t, seaReach);", src);
            StringAssert.Contains("rings *= 1.0 - saturate(_RainSpeckSoft.x);", src);
            StringAssert.Contains("- _RainSpeckSoft: {r: 0.45, g: 0, b: 0, a: 0}", Mat());
        }

        // [trough] ---- eased trough edges --------------------------------------------------------------------------

        static readonly Vector4 Ease = new Vector4(0.75f, 0.35f, 0f, 0f);

        [Test]
        public void TheTroughRim_IsLifted_AndItsHeartAndTheCrestsAreNot()
        {
            const float bands = 7f;   // six steps
            Assert.AreEqual(0.75f / 6f, WaterRipple.TroughEased(0f, 0.3f / 6f, bands, Ease), 1e-6f, "the deepest band's rim");
            Assert.AreEqual(0f, WaterRipple.TroughEased(0f, 0.06f / 6f, bands, Ease), 1e-7f, "its heart keeps the dark");
            Assert.AreEqual(0.5f, WaterRipple.TroughEased(0.5f, 3.4f / 6f, bands, Ease), 1e-7f, "the mean and up: untouched");
            Assert.AreEqual(0f, WaterRipple.TroughEased(0f, 0.3f / 6f, bands, Vector4.zero), 1e-7f, "x 0");
        }

        [Test]
        public void TheShader_CarriesTheEase_AndTheMaterialShipsIt()
        {
            StringAssert.Contains("q += step(q * troughSpan + 0.5 - _EnvelopeTroughEase.y, saturate(vN) * troughSpan)", Shader());
            StringAssert.Contains("- _EnvelopeTroughEase: {r: 0.75, g: 0.35, b: 0, a: 0}", Mat());
        }

        // [ride] ---- sparkles that ride the waves -----------------------------------------------------------------

        [Test]
        public void TheSparkles_RunDownwind_AndOffStandStill()
        {
            var p = new Vector2(3f, -2f);
            Assert.AreEqual(p, WaterReflection.SpecRidePoint(p, Vector2.right, 10f, Vector4.zero));
            Vector2 moved = WaterReflection.SpecRidePoint(p, Vector2.right, 2f, new Vector4(1.5f, 0f, 0f, 0f));
            Assert.AreEqual(p.x - 3f, moved.x, 1e-3f, "read 3 m upwind after 2 s at 1.5 m/s: the field ran 3 m downwind");
            Assert.AreEqual(p.y, moved.y, 1e-3f);
        }

        [Test]
        public void TheShader_CarriesTheRide_AndTheMaterialShipsIt()
        {
            StringAssert.Contains("gp = Pixelize((worldXY - normalize(_WindDir.xy + float2(1e-4, 0)) * (_SpecRide.x * t))", Shader());
            StringAssert.Contains("- _SpecRide: {r: 1.5, g: 0, b: 0, a: 0}", Mat());
        }

        // [stripes] ---- the envelope bands wander further ---------------------------------------------------------

        [Test]
        public void TheEnvelopeBands_WanderFurther()
        {
            // 0.18 -> 0.27: the dither's regular diagonal rows thin out; still under two band widths
            // (WaterBandRegularityTests), so it wanders the boundaries and re-shades no crest.
            StringAssert.Contains("    - _EnvelopeBandWarp: 0.27\n", Mat());
        }

        // [clouds] ---- shorter cloud bands -------------------------------------------------------------------------

        [Test]
        public void TheCloudSqueeze_OffIsTheOlder2Point5()
        {
            Assert.AreEqual(2.5f, WaterReflection.CloudSqueeze(Vector4.zero), 1e-7f);
            Assert.AreEqual(1.2f, WaterReflection.CloudSqueeze(new Vector4(1.2f, 0f, 0f, 0f)), 1e-7f);
        }

        [Test]
        public void TheShader_CarriesTheSqueeze_AndTheMaterialShipsIt()
        {
            StringAssert.Contains("capr.y *= _CloudForm.x / 2.5;", Shader());
            StringAssert.Contains("- _CloudForm: {r: 1.2, g: 0, b: 0, a: 0}", Mat());
        }

        // [end] ------------------------------------------------------------------------------------------------------
    }
}
