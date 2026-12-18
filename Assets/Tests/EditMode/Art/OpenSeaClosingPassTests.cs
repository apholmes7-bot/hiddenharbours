using System.IO;
using HiddenHarbours.Art;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// The open-sea audit's closing pass: caps whose ends taper instead of standing as blunt teeth, torn foam
    /// lingering behind a storm's crests, and the breeze's sun streak cut into short crisp glints instead of
    /// looping hairlines. Arithmetic and source text only; how each LOOKS is a plate and an eyeball.
    /// </summary>
    public class OpenSeaClosingPassTests
    {
        const string WaterShaderPath = "Assets/_Project/Art/Shaders/HiddenHarboursWater.shader";
        const string WaterMatPath = "Assets/_Project/Art/Materials/Water.mat";

        static string Shader() => File.ReadAllText(WaterShaderPath);
        static string Mat() => File.ReadAllText(WaterMatPath);

        // [caps] ---- tapered lips, and the trail behind a storm's crests ------------------------------------------

        static readonly Vector4 Crest = new Vector4(1f, 0.7f, 0.38f, 1f);
        static readonly Vector4 Tear = new Vector4(0.8f, 0.7f, 0.5f, 0.35f);
        const float StormOnset = 0.4f, Span = 0.25f, Soft = 0.05f, Storm = 0.99f;
        static readonly Vector4 Lip = new Vector4(1f, 3f, 0.8f, 0.06f);
        static readonly Vector4 LipShape = new Vector4(2.5f, 0.2f, 0.15f, 0.2f);
        static readonly Vector4 NoAge = new Vector4(0f, 0f, 0f, 0.5f);
        static readonly Vector4 Taper = new Vector4(0.3f, 0.03f, 0f, 0f);
        static readonly Vector4 Trail = new Vector4(1f, 0.5f, 0.15f, 0f);
        static readonly Vector4 TaperOff = new Vector4(0f, 0.03f, 0f, 0f);
        static readonly Vector4 TrailOff = new Vector4(0f, 0.5f, 0.15f, 0f);

        static float CoverOf(float hn, float primCos, float lipField, float fine, float rough, Vector4 taper,
                             Vector4 trail, out float age01)
        {
            WhitecapCrestMath.LipShaped(hn, primCos, lipField, fine, Soft, rough, Crest, StormOnset, Tear, Span, Lip,
                                        LipShape, NoAge, taper, trail, out float cover, out age01);
            return cover;
        }

        [Test]
        public void NoTaperAndNoTrail_IsTheThirdPassLip()
        {
            foreach (float hn in new[] { 0.2f, 0.45f, 0.6f, 0.9f })
                foreach (float pc in new[] { -1f, 0f, 0.5f, 1f })
                    foreach (float field in new[] { 0.3f, 0.72f, 0.9f })
                        foreach (float fine in new[] { 0.3f, 0.75f, 1f })
                            foreach (float rough in new[] { 0.5f, Storm })
                            {
                                WhitecapCrestMath.Lip(hn, pc, field, fine, Soft, rough, Crest, StormOnset, Tear, Span,
                                                      Lip, LipShape, out float c0, out float a0);
                                float c1 = CoverOf(hn, pc, field, fine, rough, TaperOff, TrailOff, out float a1);
                                Assert.AreEqual(c0, c1, 1e-6f);
                                Assert.AreEqual(a0, a1, 1e-6f);
                            }
        }

        [Test]
        public void TheTaper_ThinsAFlakesEnds_AndLeavesItsMiddle()
        {
            // a storm: the onset is StormOnset and the tear Tear.y; a tenth of the way up the band
            float hn = StormOnset + Span * LipShape.x * 0.1f;
            float end = Tear.y + 0.01f, middle = Tear.y + 0.1f;
            float endWhole = CoverOf(hn, 0f, end, end, Storm, TaperOff, TrailOff, out _);
            float endTapered = CoverOf(hn, 0f, end, end, Storm, Taper, TrailOff, out _);
            Assert.Greater(endWhole, 0.1f, "a flake's end stands there untapered");
            Assert.Less(endTapered, endWhole - 0.05f, "and is thinner tapered");
            Assert.AreEqual(CoverOf(hn, 0f, middle, middle, Storm, TaperOff, TrailOff, out _),
                            CoverOf(hn, 0f, middle, middle, Storm, Taper, TrailOff, out _), 1e-6f,
                            "a flake's middle, y over the tear, keeps its whole band");
        }

        [Test]
        public void TheTrail_LiesBehindAStormsCrests_NotAheadNorInABuildingSea()
        {
            // under the onset, where no lip stands; the wind field under the tear but within the trail's drop
            float hn = StormOnset * 0.8f, fine = Tear.y - 0.1f;
            float behind = CoverOf(hn, 1f, 0.2f, fine, Storm, Taper, Trail, out float age);
            float ahead = CoverOf(hn, -1f, 0.2f, fine, Storm, Taper, Trail, out _);
            float none = CoverOf(hn, 1f, 0.2f, fine, Storm, Taper, TrailOff, out _);
            Assert.Greater(behind, 0.5f, "torn foam lingers down a storm crest's back");
            Assert.AreEqual(0f, ahead, 1e-6f, "none ahead of the crest");
            Assert.AreEqual(0f, none, 1e-6f, "none with the trail off");
            Assert.Greater(age, LipShape.z + LipShape.w, "older than the lip's passed foot");
            Assert.Less(age, Tear.w * 2f, "younger than the residual's walk, so it reads before the sheet tears it");
            Assert.AreEqual(0f, CoverOf(hn, 1f, 0.2f, fine, Crest.z, Taper, Trail, out _), 1e-6f,
                            "none at the caps' first roughness");
        }

        [Test]
        public void TheShader_CarriesTheTaperAndTrail_AndTheMaterialShipsThem()
        {
            string src = Shader();
            StringAssert.Contains("_CapLipTaper           (\"Cap lip taper", src);
            StringAssert.Contains("_CapTrail             (\"Cap trail", src);
            StringAssert.Contains("up *= 1.0 - saturate(_CapLipTaper.x) * (1.0 - saturate((f - thr) / max(_CapLipTaper.y, 1e-3)));", src);
            StringAssert.Contains("float trailThr = thr - _CapTrail.z;", src);
            StringAssert.Contains("(_CapLipTaper; twin: WhitecapCrestMath.LipShaped)", src);
            StringAssert.Contains("(_CapTrail; twin: WhitecapCrestMath.LipShaped)", src);
            string mat = Mat();
            StringAssert.Contains("- _CapLipTaper: {r: 0.3, g: 0.03, b: 0, a: 0}", mat);
            StringAssert.Contains("- _CapTrail: {r: 1, g: 0.5, b: 0.15, a: 0}", mat);
        }

        // [glints] ---- the breeze's sun streak in short crisp pieces ----------------------------------------------

        static readonly Vector4 Glints = new Vector4(1f, 0.2f, 0.7f, 0.4f);

        [Test]
        public void NoPieces_IsTheRidgeUnchanged()
        {
            var off = new Vector4(0f, 0.2f, 0.7f, 0.4f);
            foreach (float s in new[] { 0f, 0.2f, 0.41f, 0.9f, 1f })
                foreach (float p in new[] { 0f, 0.5f, 0.71f, 1f })
                    Assert.AreEqual(s, WaterReflection.StreakPiece(s, p, off), 1e-7f);
        }

        [Test]
        public void ThePieces_AreFlat_AndADroppedPieceIsDark()
        {
            Assert.AreEqual(1f, WaterReflection.StreakPiece(0.45f, 0.8f, Glints), 1e-7f, "a kept piece over the level is lit flat");
            Assert.AreEqual(1f, WaterReflection.StreakPiece(0.95f, 0.8f, Glints), 1e-7f, "the same light, not graded");
            Assert.AreEqual(0f, WaterReflection.StreakPiece(0.35f, 0.8f, Glints), 1e-7f, "under the level: dark, so the ridge is a short dash");
            Assert.AreEqual(0f, WaterReflection.StreakPiece(0.95f, 0.5f, Glints), 1e-7f, "a dropped piece cuts the hairline");
        }

        [Test]
        public void TheShader_CarriesTheGlints_AndTheMaterialShipsThem()
        {
            string src = Shader();
            StringAssert.Contains("_SunStreakBreak        (\"Sun streak pieces", src);
            StringAssert.Contains("twin: WaterReflection.StreakPiece", src);
            StringAssert.Contains("float lit = step(saturate(_SunStreakBreak.w), streak) * step(saturate(_SunStreakBreak.z), piece);", src);
            StringAssert.Contains("- _SunStreakBreak: {r: 1, g: 0.2, b: 0.7, a: 0.4}", Mat());
        }

        // [end]
    }
}
