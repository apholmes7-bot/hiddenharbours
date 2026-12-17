using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Art;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// Headless guards for the beach surf of the 12-17 audit: the band in the water is one look on every breaker
    /// (no straight cut where the shore zone ends, no opaque slab on a bar), it draws its top tone only at its fresh
    /// front and steps down and drains behind it, and the foam a wave leaves on the sand reads its own churn, frozen
    /// at its crest's time, so each wave leaves its own remnant and it never moves while it fades. CI has no GPU: these
    /// pin the twins' arithmetic, the shader's wiring and the shipped dials; the look itself is in the hand-back's
    /// before and after pictures.
    /// </summary>
    public class BeachSurfLookTests
    {
        const string ShaderPath = "Assets/_Project/Art/Shaders/HiddenHarboursWater.shader";
        const string MatPath = "Assets/_Project/Art/Materials/Water.mat";

        static string Src() => File.ReadAllText(ShaderPath, Encoding.UTF8).Replace("\r\n", "\n");
        static string Mat() => File.ReadAllText(MatPath, Encoding.UTF8).Replace("\r\n", "\n");

        static int IndexOf(string src, string needle)
        {
            int at = src.IndexOf(needle, System.StringComparison.Ordinal);
            Assert.GreaterOrEqual(at, 0, "missing: " + needle);
            return at;
        }

        // ---- the one surf look ------------------------------------------------------------------------------

        [Test]
        public void TheLook_IsTheShoreShare_FlooredByTheDial()
        {
            Assert.AreEqual(0.3f, WaterSurface.ShoreSurfLook01(0.3f, 0f), 1e-6f, "floor 0 = the shore share");
            Assert.AreEqual(1f, WaterSurface.ShoreSurfLook01(0f, 1f), 1e-6f, "floor 1 = the shore look on a bar too");
            Assert.AreEqual(0.8f, WaterSurface.ShoreSurfLook01(0.8f, 0.5f), 1e-6f, "never below the share");
            // across the old switch (share 0 -> 1 over one ramp) the look at floor 1 does not move: no seam
            for (float share = 0f; share <= 1f; share += 0.125f)
                Assert.AreEqual(1f, WaterSurface.ShoreSurfLook01(share, 1f), 1e-6f);
        }

        [Test]
        public void TheShader_WearsTheLook_WhereTheShoreShareWasRead()
        {
            string src = Src();
            int share = IndexOf(src, "surfShore = saturate(-shoreTapDepth / max(surfBeachReach, 1e-3));");
            int look = IndexOf(src, "surfLook = max(surfShore, saturate(_SurfShoreLook));");
            int box = IndexOf(src, "surfGateDepth = max(lerp(surfEvalDepth, boxDepth, surfShore), 1e-3);");
            Assert.That(share < look && look < box, "the look is read after the share; the gate's box keeps the share");
            StringAssert.Contains("bool surfEnvRead = surfGateCanOpen || surfShore > 0.0", src, "the envelope reads keep the zone (their cost)");
            StringAssert.Contains("if (surfLook > 0.0)\n                        {\n                            float churnShore = EvolvingField(", src,
                "the shore surf's cover is drawn wherever the look is worn");
            StringAssert.Contains("shoreSurf = max(shoreSurf, surfLook * saturate(_SurfShoreLook));", src);
            int zone = IndexOf(src, "float washZone = max(saturate(washOnSand), surfShore * saturate(washPresence));");
            int zoneLook = IndexOf(src, "washZone = max(washZone, surfLook * saturate(_SurfShoreLook));");
            int call = IndexOf(src, "float wakeFoam = WakeFoamCoverage(worldXY, washZone > 0.001 ? 0.5 : sheetBay, hullCrestFoam, wakeFresh);");
            Assert.That(zone < zoneLook && zoneLook < call, "the bore's residue reads the same one look");
        }

        // ---- the shore surf by age ----------------------------------------------------------------------------

        [Test]
        public void ByAge_TheTopToneIsTheFreshFront_ThenItStepsDownAndDrains()
        {
            const float Fresh = 0.6f, Older = 0.45f, Drain = 1.5f;
            Assert.AreEqual(1f, WaterSurface.ShoreSurfAgedShare01(0f, Fresh, Older, Drain), 1e-6f, "the front is whole");
            Assert.AreEqual(Older, WaterSurface.ShoreSurfAgedShare01(Fresh, Fresh, Older, Drain), 1e-6f, "older: its share");
            float prev = 2f;
            for (float a = 0f; a < 8f; a += 0.05f)
            {
                float s = WaterSurface.ShoreSurfAgedShare01(a, Fresh, Older, Drain);
                Assert.LessOrEqual(s, prev + 1e-6f, "it never brightens again behind its front (nothing rewinds)");
                prev = s;
            }
            // through the shore's tone ladder (cut 0.5, edge cut 0.2): top tone only while fresh, the edge tone after,
            // then under the drain's cuts: water shows through
            float top = WaterSurface.ShoreToneHard01(1f * WaterSurface.ShoreSurfAgedShare01(0.1f, Fresh, Older, Drain), 2f, 0.5f, 0.2f, 0.5f);
            float edge = WaterSurface.ShoreToneHard01(0.84f * WaterSurface.ShoreSurfAgedShare01(1f, Fresh, Older, Drain), 2f, 0.5f, 0.2f, 0.5f);
            float old = WaterSurface.ShoreToneHard01(0.84f * WaterSurface.ShoreSurfAgedShare01(4f, Fresh, Older, Drain), 2f, 0.5f, 0.2f, 0.5f);
            Assert.AreEqual(1f, top);
            Assert.AreEqual(0.5f, edge);
            Assert.AreEqual(0f, old);
        }

        [Test]
        public void ByAge_TheChurnTearsTheClock_AndZeroSecondsIsOff()
        {
            Assert.Greater(WaterSurface.ShoreSurfAgeRead(0.3f, 0.2f, 0.6f), WaterSurface.ShoreSurfAgeRead(0.3f, 0.8f, 0.6f),
                "low churn reads older: holes open there first");
            Assert.AreEqual(0.3f, WaterSurface.ShoreSurfAgeRead(0.3f, 0.5f, 0.6f), 1e-6f, "the field's middle reads the front's own age");
            Assert.AreEqual(0f, WaterSurface.ShoreSurfFresh01(0f, 0f), "0 seconds: never fresh");
            Assert.AreEqual(1f, WaterSurface.ShoreSurfFresh01(-0.2f, 0.6f), 1e-6f, "ahead of the front reads whole");
        }

        [Test]
        public void ByAge_TheFreshCapLiftsOnlyTheLip_NeverBelowTheCap()
        {
            Assert.AreEqual(0.6f, WaterSurface.ShoreSurfFreshCap(0.6f, 0.9f, 0f), 1e-6f);
            Assert.AreEqual(0.9f, WaterSurface.ShoreSurfFreshCap(0.6f, 0.9f, 1f), 1e-6f);
            Assert.AreEqual(0.6f, WaterSurface.ShoreSurfFreshCap(0.6f, 0.3f, 1f), 1e-6f, "a lower fresh cap never darkens");
        }

        [Test]
        public void ByAge_TheShaderReadsItInTheWaterOnly_AndXZeroIsBitExact()
        {
            string src = Src();
            StringAssert.Contains("_SurfShoreAge      (\"Shore surf by age: x fresh seconds, y older share, z fresh cap, w drain seconds\", Vector) = (0, 1, 0, 1)", src);
            StringAssert.Contains("surfFrontAgeS = sheetSince - sheetDelay;", src, "the sheet's own clock");
            StringAssert.Contains("if (_SurfShoreAge.x > 0.0 && surfFrontAgeS < 1e3)", src,
                "with the beat off there is no front: the steady sheet must not drain (BreakerBoreLookTests' passthrough)");
            StringAssert.Contains("float ageRead = surfFrontAgeS + (0.5 - churnShore) * _SurfShoreAge.x;", src);
            StringAssert.Contains("if (_SurfShoreAge.x > 0.0) cover *= lerp(1.0, surfAgedShare, shoreSurf * (1.0 - washBeach));", src,
                "the run-up on the sand keeps its own wash");
            int aged = IndexOf(src, "if (_SurfShoreAge.x > 0.0) cover *= lerp(1.0, surfAgedShare,");
            int tone = IndexOf(src, "cover = WashSurfTone(cover, strength * lerp(1.0, saturate(_WashSheetOpacity), saturate(washOnSand)),");
            Assert.Less(aged, tone, "the share is taken before the tone ladder: flat tones, never a ramp");
            int cap = IndexOf(src, "float washCapScale = washHeaviest > saturate(_WashMaxCover)");
            int fresh = IndexOf(src, "if (_SurfShoreAge.z > 0.0 && surfFresh * shoreSurf > 0.0)");
            Assert.Less(cap, fresh);
        }

        // ---- the shore lip (the layer captures: the solid band was the lip) -----------------------------------

        [Test]
        public void TheLip_NarrowsUnderTheLook_AndAShareOfOneIsAsWide()
        {
            Assert.AreEqual(1.2f, WaterSurface.ShoreSurfLipWidth(1.2f, 1f, 1f), 1e-6f);
            Assert.AreEqual(0.6f, WaterSurface.ShoreSurfLipWidth(1.2f, 0.5f, 1f), 1e-6f);
            Assert.AreEqual(1.2f, WaterSurface.ShoreSurfLipWidth(1.2f, 0.5f, 0f), 1e-6f, "no look, no change");
        }

        [Test]
        public void TheLip_TearsOnTheChurnBeforeItsEvening_AndZeroKeepsTheEvenedBreak()
        {
            const float Even = 0.7f, Thr = 0.42f, Soft = 0.16f;
            // a low churn read: evened it still draws part of the lip, torn it is water
            float evened = WaterSurface.ShoreSurfLipTear01(0.1f, Even, 0f, Thr, Soft);
            float torn = WaterSurface.ShoreSurfLipTear01(0.1f, Even, 1f, Thr, Soft);
            Assert.Greater(evened, 0.25f);   // lerp(0.1, 0.5, 0.7) = 0.38 against 0.26..0.58: ~0.32
            Assert.AreEqual(0f, torn, 1e-6f);
            Assert.AreEqual(1f, WaterSurface.ShoreSurfLipTear01(0.9f, Even, 1f, Thr, Soft), 1e-6f, "a high churn stays white");

            string src = Src();
            StringAssert.Contains("float lipWidth = max(_SurfLipWidth, 0.05) * lerp(1.0, max(_SurfShoreLip.x, 0.05), surfLook);", src);
            StringAssert.Contains("* (1.0 - smoothstep(0.0, lipWidth, abs(anatomyAge - throwM)));", src);
            int tear = IndexOf(src, "surfLipTear = smoothstep(thr - soft, thr + soft,");
            int evening = IndexOf(src, "churnShore = lerp(churnShore, 0.5, saturate(_WashSurfEven));");
            Assert.Less(tear, evening, "the tear reads the churn before it is evened");
            StringAssert.Contains("if (_SurfShoreLip.y > 0.0) lip *= lerp(1.0, surfLipTear, shoreSurf);", src);
            StringAssert.Contains("_SurfShoreLip      (\"Shore surf lip: x width share, y tear (0 = the evened break alone), z w unused\", Vector) = (1, 0, 0, 0)", src);
        }

        // ---- the left foam's own churn ------------------------------------------------------------------------

        [Test]
        public void TheLeftFoam_IsFrozenAtItsCrest_AndANewWaveReadsANewTime()
        {
            const float Period = 5.06f;
            // the same crest seen a second later: its foam is a second older, its crest time the same
            Assert.AreEqual(WaterSurface.LeftFoamCrestSeconds(100f, 1f, 0f, Period),
                            WaterSurface.LeftFoamCrestSeconds(101f, 2f, 0f, Period), 1e-4f);
            // as the next crest passes, the carry reads the time the last crest read: one pattern, no jump
            float lastBefore = WaterSurface.LeftFoamCrestSeconds(104.9f, Period - 0.1f, 0f, Period);
            float carryAfter = WaterSurface.LeftFoamCrestSeconds(105.1f, 0.1f, 1f, Period);
            Assert.AreEqual(lastBefore, carryAfter, 1e-3f);
            Assert.AreNotEqual(WaterSurface.LeftFoamCrestSeconds(105.1f, 0.1f, 0f, Period), carryAfter, "a new wave, a new time");
        }

        [Test]
        public void TheLeftFoamChurn_EvensTheFine_AndAddsTheBroadSurvival()
        {
            Assert.AreEqual(0.5f, WaterSurface.LeftFoamChurnMix01(0.9f, 0.5f, 1f, 0.5f), 1e-6f);
            Assert.AreEqual(0.75f, WaterSurface.LeftFoamChurnMix01(0.5f, 1f, 0.7f, 0.5f), 1e-6f, "a stretch that holds");
            Assert.AreEqual(0.25f, WaterSurface.LeftFoamChurnMix01(0.5f, 0f, 0.7f, 0.5f), 1e-6f, "a stretch that drains");
        }

        [Test]
        public void TheShader_ReadsTheLeftFoamsOwnChurn_ForTheLastCrestAndTheCarry()
        {
            string src = Src();
            StringAssert.Contains("float LeftFoamCrestChurn(float2 worldXY, float crestT)", src);
            StringAssert.Contains("float leftCrestT = t - leftFoamAgeS;", src);
            StringAssert.Contains("leftChurnCarry = lerp(leftChurn, LeftFoamCrestChurn(worldXY, leftCrestT - leftFoamPeriodS), leftShare);", src);
            StringAssert.Contains("* LeftFoamToned(leftFoamAgeS + leftFoamPeriodS, leftChurnCarry, washPresence, boreEdgeLeeFade, leftCeil, leftTopA);", src);
            StringAssert.Contains("_WashLeftFoamForm  (\"Run-up wash: left foam churn (x share, y detail, z survival metres, w survival)\", Vector) = (0, 2, 8, 0.5)", src,
                "share 0 = the surf's churn, bit-exact");
            // no drift: the left foam stays where it was left
            string body = src.Substring(IndexOf(src, "float LeftFoamCrestChurn(float2 worldXY, float crestT)"));
            body = body.Substring(0, body.IndexOf("\n            }\n", System.StringComparison.Ordinal));
            Assert.AreEqual(0, Regex.Matches(body, @"_Time|\bt\b").Count, "read only at its crest's time");
            StringAssert.Contains("EvolvingField(turned, float2(0.0, 0.0),", body);
        }

        // ---- what the base sea ships -------------------------------------------------------------------------

        [Test]
        public void TheBaseSea_ShipsTheBeachSurf()
        {
            string mat = Mat();
            StringAssert.Contains("\n    - _SurfShoreLook: 1\n", mat);
            StringAssert.Contains("\n    - _SurfShoreAge: {r: 0.6, g: 0.45, b: 0.9, a: 1.5}\n", mat);
            StringAssert.Contains("\n    - _WashLeftFoamForm: {r: 1, g: 2, b: 8, a: 0.5}\n", mat);
            StringAssert.Contains("\n    - _SurfShoreLip: {r: 0.25, g: 1, b: 0, a: 0}\n", mat);
        }
    }
}
