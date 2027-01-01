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
            int zoneLook = IndexOf(src, "washZone = max(washZone, surfLook * saturate(_SurfShoreLook) * (drainRim ? 1.0 : surfBreaking));");
            int call = IndexOf(src, "float wakeFoam = WakeFoamCoverage(worldXY, washZone > 0.001 ? 0.5 : sheetBay, hullCrestFoam,\n                                                  washZone > 0.001 || surfBreaking > 0.002 ? 0.0 : 1.0, wakeFresh);");
            int shoulder = IndexOf(src, "washZone = max(washZone, surfLook * saturate(_SurfShoreLook) * (surfBreaking > 0.002 ? saturate(_SurfShoreResidue.w) : 0.0));");
            Assert.That(zone < zoneLook && zoneLook < shoulder && shoulder < call, "the bore's residue reads the same one look, and a boat's foam crumbles into flecks only off the beach");
        }

        /// <summary>
        /// On a flat shore or a bar the shore share is small, so where the breaker's gate falls away the old foam is read
        /// partly as open-water lace. Inside the break it also gets headroom (_SurfJoin.z). If the two together lift a full
        /// strand over the top tone's cut, the lace turns full white under one depth contour: a ruled line with bright teeth.
        /// </summary>
        [Test]
        public void OldFoam_AtTheBreakersOuterShoulder_NeverReachesTheTopTone_OnAFlatShore()
        {
            string mat = Mat();
            float look = MatValue(mat, "_SurfShoreLook"), thin = MatValue(mat, "_WashSheetOpacity"), cut = MatValue(mat, "_ShoreFoamCut");
            float headroom = MatValue(mat, "_SurfJoin", "b"), least = MatValue(mat, "_SurfShoreResidue", "a");
            for (float breaking = 0.01f; breaking <= 1f; breaking += 0.01f)
            {
                float share = look * Mathf.Max(breaking, least);   // no shore share at all: the flattest shore
                float strand = (1f - share * (1f - thin)) * (1f + headroom * look * breaking);
                Assert.Less(strand, cut, $"breaking {breaking:F2}: a full strand of old foam reads as fresh white");
            }
            Assert.LessOrEqual(least, 0.9f, "a whole share only moves the ruled line to the deposit's own outer edge");
        }

        static float MatValue(string mat, string name, string channel = null)
        {
            string pattern = channel == null ? $@"\n    - {name}: ([-0-9.eE]+)\n" : $@"\n    - {name}: \{{[^}}\n]*\b{channel}: ([-0-9.eE]+)";
            var m = System.Text.RegularExpressions.Regex.Match(mat, pattern);
            Assert.IsTrue(m.Success, "missing in the material: " + name);
            return float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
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
            Assert.AreEqual(1.2f, WaterSurface.ShoreSurfLipWidth(1.2f, 1f, 1f, 0f), 1e-6f);
            Assert.AreEqual(0.6f, WaterSurface.ShoreSurfLipWidth(1.2f, 0.5f, 1f, 0f), 1e-6f, "a bar wearing the look: narrowed");
            Assert.AreEqual(1.2f, WaterSurface.ShoreSurfLipWidth(1.2f, 0.5f, 1f, 1f), 1e-6f,
                "beside a beach the lip keeps its whole width: the arrival's weight (the blind verdict of 12-17)");
            Assert.AreEqual(1.2f, WaterSurface.ShoreSurfLipWidth(1.2f, 0.5f, 0f, 0f), 1e-6f, "no look, no change");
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
            StringAssert.Contains("float lipWidth = max(_SurfLipWidth, 0.05) * lerp(1.0, max(_SurfShoreLip.x, 0.05), saturate(surfLook - surfShore));", src);
            // The travelling lip measures both its cover and openings from the same position within the step.
            StringAssert.Contains("* (1.0 - smoothstep(0.0, lipWidth, abs(lipAgeM - throwM)));", src);
            int tear = IndexOf(src, "surfLipTear = smoothstep(thr - soft, thr + soft,");
            int evening = IndexOf(src, "churnShore = lerp(churnShore, 0.5, saturate(_WashSurfEven));");
            Assert.Less(tear, evening, "the tear reads the churn before it is evened");
            StringAssert.Contains("if (_SurfShoreLip.y > 0.0) lip *= lerp(1.0, surfLipTear, shoreSurf);", src);
            StringAssert.Contains("_SurfShoreLip      (\"Shore surf lip: x width share, y tear (0 = the evened break alone), z bank share below which a tear is one thin tone (0 off), w leading bites spare the older foam (0 off)\", Vector) = (1, 0, 0, 0)", src);
        }

        [Test]
        public void LipTravel_ResolvesShorewardMotionWithinOneCrestTime()
        {
            // On a 1 in 4 slope these points share ageM = 0. Local speed scales with sqrt(depth).
            // After one metre of travel at the outer speed, the second point takes the first's tone.
            var travel = new Vector4(1f, 0.5f, 1f, 1f);
            float Lip(float d, float ahead) => WaterSurface.ShoreSurfLipAgeM(ahead * Mathf.Sqrt(d), 0.25f,
                d, d, 1f, 0.25f, 0f, 2f, 1f, 1f, travel);
            Assert.AreEqual(0.25f, Lip(0.875f, 0.75f), 1e-6f);
            Assert.AreEqual(1.25f, Lip(0.625f, 0.75f), 1e-6f, "shoreward point still ahead of the lip");
            Assert.AreEqual(0.25f, Lip(0.625f, -0.25f), 1e-6f);
            Assert.AreEqual(-0.75f, Lip(0.875f, -0.25f), 1e-6f, "the outer point is now in the tail");
            Assert.AreEqual(0f, WaterSurface.ShoreSurfLipBehind01(Lip(0.625f, 0.75f), 0.25f, 1f), 1e-6f);
            Assert.AreEqual(0.5f, WaterSurface.ShoreSurfLipBehind01(Lip(0.625f, -0.25f), 0.25f, 1f), 1e-6f);
            string src = Src();
            StringAssert.Contains("_SurfLipTravel     (\"Breaker lip travel: x share (0 = off), y lead in steps, z distance scale, w inner share\", Vector) = (0, 0, 1, 0)", src);
            StringAssert.Contains("float lipAgeM = anatomyAge;", src);
            StringAssert.Contains("if (_SurfLipTravel.x > 0.0 && depth > 0.0 && boreBeat > 0.001 && surfLook > 0.0)", src);
            StringAssert.Contains("float withinM = (outerM - surfGateDepth) / slopeM - ageM;", src);
            StringAssert.Contains("float distanceM = anatomyAge * speedRatio + offsetM - throwM;", src);
            StringAssert.Contains("lipAgeM = lerp(anatomyAge, throwM + distanceM * max(_SurfLipTravel.z, 0.05), lipTravel);", src);
        }

        [Test]
        public void LipTravel_LeavesDryGroundAndSteadySurfAlone_AndBoundsTheProjection()
        {
            float Read(float share, float depth, float beat, float slope, float age) =>
                WaterSurface.ShoreSurfLipAgeM(0.25f, 0.5f, depth, 0.25f, 1f, slope, age, 2f,
                                               beat, 1f, new Vector4(share, 0.5f, 0.5f, 0.5f));
            Assert.AreEqual(0.25f, Read(0f, 0.25f, 1f, 0.25f, 0f));
            Assert.AreEqual(0.25f, Read(1f, 0f, 1f, 0.25f, 0f));
            Assert.AreEqual(0.25f, Read(1f, 0.25f, 0f, 0.25f, 0f));
            Assert.AreEqual(0.25f, Read(1f, 0.25f, 1f, 0.125f, 0f), "projection misses the march by more than one step");
            Assert.AreEqual(0.625f, Read(1f, 0.25f, 1f, 0.25f, 0f), 1e-6f, "half agreement at a metre beyond the step");
            Assert.AreEqual(0.375f, Read(1f, 0.25f, 1f, 0.25f, 2f), 1e-6f, "half share after one step");
        }

        [Test]
        public void LipTravel_CarriesOnlyAcrossTheReset_AtTheOrdinaryCap()
        {
            Assert.AreEqual(0f, WaterSurface.ShoreSurfLipCarry01(0f, -1f, 0f, 0.3f));
            Assert.AreEqual(0.8f, WaterSurface.ShoreSurfLipCarry01(0.8f, -1f, 0f, 0.3f));
            Assert.AreEqual(0.4f, WaterSurface.ShoreSurfLipCarry01(0.8f, -1f, 0.15f, 0.3f), 1e-6f);
            Assert.AreEqual(0f, WaterSurface.ShoreSurfLipCarry01(1f, -1f, 0.3f, 0.3f));
            Assert.AreEqual(0f, WaterSurface.ShoreSurfLipCarry01(1f, 0f, 0.1f, 0.3f));
            Assert.AreEqual(0f, WaterSurface.ShoreSurfLipCarry01(1f, -1f, 0f, 0f));
            string src = Src();
            int carry = IndexOf(src, "bool lipOnly = lipTravel > 0.0 && surfCover <= 0.001 && surfBarrel <= 0.001");
            int limit = IndexOf(src, "&& surfFrontAgeS < 0.0 && leftFoamAgeS < _SurfSheetBuildSeconds;");
            int fade = IndexOf(src, "surfLip *= lipTravel * (1.0 - smoothstep(0.0, _SurfSheetBuildSeconds, leftFoamAgeS));");
            int cap = IndexOf(src, "surfFresh = 0.0;");
            int draw = IndexOf(src, "|| (lipOnly && surfLip > 0.001))");
            Assert.That(carry < limit && limit < fade && fade < cap && cap < draw);
        }

        [Test]
        public void LipTrail_AdvancesWithTheCrest_AndKeepsTheShorewardEdge()
        {
            // A two metre step on a 1 in 4 slope, with the outer contour four metres offshore.
            Assert.AreEqual(0f, WaterSurface.ShoreSurfLipTrail01(2f, 0.5f, 1f, 0.25f, 0f, 2f, 1f));
            Assert.AreEqual(0.25f, WaterSurface.ShoreSurfLipTrail01(3f, 0.75f, 1f, 0.25f, 0f, 2f, 0.25f));
            Assert.AreEqual(0.5f, WaterSurface.ShoreSurfLipTrail01(3f, 0.75f, 1f, 0.25f, 0f, 2f, 0.5f));
            Assert.AreEqual(1f, WaterSurface.ShoreSurfLipTrail01(3f, 0.75f, 1f, 0.25f, 0f, 2f, 1f));
            Assert.AreEqual(1f, WaterSurface.ShoreSurfLipTrail01(4f, 1f, 1f, 0.25f, 0f, 2f, 1f));
            Assert.AreEqual(0.5f, WaterSurface.ShoreSurfLipTrail01(1f, 0.25f, 1f, 0.25f, 2f, 2f, 0.5f));
            Assert.AreEqual(0f, WaterSurface.ShoreSurfLipTrail01(2f, 0.5f, 1f, 0.25f, 1f, 2f, 0.5f),
                "the narrow rim crossing between full march steps keeps its front tone");
            Assert.AreEqual(0f, WaterSurface.ShoreSurfLipTrail01(0f, 0.1f, 1f, 0.25f, 4f, 2f, 0.5f));
        }

        [Test]
        public void LipTones_StepDownWithoutErasingTheBody_AndZeroIsOff()
        {
            var tones = new Vector4(0.25f, 0.75f, 0.125f, 0.25f);
            Assert.AreEqual(1f, WaterSurface.ShoreSurfLipTone01(0f, 1f, 0.5f, Vector4.zero));
            Assert.AreEqual(1f, WaterSurface.ShoreSurfLipTone01(0f, 0f, 0.5f, new Vector4(0.27f, 0f, 0.14f, 0.27f)),
                "a zero back cut alone bypasses the limit even when the front cut would thin the lip");
            Assert.AreEqual(1f, WaterSurface.ShoreSurfLipTone01(0.5f, 0.5f, 0.5f, tones));
            Assert.AreEqual(0.5f, WaterSurface.ShoreSurfLipTone01(0.499f, 0.5f, 0.5f, tones));
            Assert.AreEqual(0.5f, WaterSurface.ShoreSurfLipTone01(0.375f, 0.5f, 0.5f, tones));
            Assert.AreEqual(0.25f, WaterSurface.ShoreSurfLipTone01(0.374f, 0.5f, 0.5f, tones));
            Assert.AreEqual(0.25f, WaterSurface.ShoreSurfLipTone01(0.5f, 1f, 0.5f, tones));
            string src = Src();
            StringAssert.Contains("_SurfLipTones      (\"Breaker lip: x front cut, y back cut (0 = off), z edge interval, w thin cover\", Vector) = (0, 0, 0, 0)", src);
            StringAssert.Contains("surfLipTrail = saturate(stepBack * (2.0 * surfLipBehind));", src);
            int tone = IndexOf(src, "lip = WashSurfTone(lip, strength, strength);");
            int enabled = IndexOf(src, "if (_SurfLipTones.y > 0.0 && _SurfShoreOpen.y > 0.0 && shoreSurf > 0.0 && depth > 0.0)");
            int limit = IndexOf(src, "lip = min(lip, strength * lerp(1.0, lipTone, shoreSurf));");
            int draw = IndexOf(src, "col.rgb = lerp(col.rgb, lipFoam, lip * _SurfLipColor.a);");
            Assert.That(tone < enabled && enabled < limit && limit < draw, "only the existing toned lip can lose white");
        }

        // ---- the openings (the blind verdict: round soft holes, an even veil, dots) --------------------------

        [Test]
        public void TheOpenings_AreSmallAtTheFront_LargerBehind_AndLargestInTheOldestSheet()
        {
            const float Front = 0.15f, Back = 0.5f, Oldest = 0.8f;
            float front = WaterSurface.ShoreSurfOpenThreshold(true, Front, Back, Oldest, 0f, 1f);
            float back = WaterSurface.ShoreSurfOpenThreshold(true, Front, Back, Oldest, 1f, 1f);
            float freshSheet = WaterSurface.ShoreSurfOpenThreshold(false, Front, Back, Oldest, 0f, 1f);
            float oldSheet = WaterSurface.ShoreSurfOpenThreshold(false, Front, Back, Oldest, 0f, 0f);
            Assert.AreEqual(Front, front, 1e-6f);
            Assert.AreEqual(Back, back, 1e-6f);
            Assert.AreEqual(front, freshSheet, 1e-6f, "the fresh sheet the arrival is read on is as whole as the lip's front");
            Assert.AreEqual(Oldest, oldSheet, 1e-6f);
            Assert.AreEqual(Front, WaterSurface.ShoreSurfOpenThreshold(false, Front, Back, 0.1f, 0f, 0f), 1e-6f,
                "an oldest share under the front never closes the sheet again");
            // where the lip stands: 0 at its leading (shoreward) edge, 1 at its back
            Assert.AreEqual(0f, WaterSurface.ShoreSurfLipBehind01(3.2f, 2f, 1.2f), 1e-6f);
            Assert.AreEqual(0.5f, WaterSurface.ShoreSurfLipBehind01(2f, 2f, 1.2f), 1e-6f);
            Assert.AreEqual(1f, WaterSurface.ShoreSurfLipBehind01(0.8f, 2f, 1.2f), 1e-6f);
            Assert.AreEqual(0.7f, WaterSurface.ShoreSurfOpenField(0.6f, 0.8f, 0.5f), 1e-6f);
            // the residue: from the front share while fresh to its own when oldest; flat colour tones
            Assert.AreEqual(Front, WaterSurface.ShoreResidueOpenThreshold(Front, 0.65f, 1f), 1e-6f);
            Assert.AreEqual(0.65f, WaterSurface.ShoreResidueOpenThreshold(Front, 0.65f, 0f), 1e-6f);
            Assert.AreEqual(2f / 3f, WaterSurface.ShoreResidueFreshTone(0.6f, 3f), 1e-6f);
            Assert.AreEqual(0.6f, WaterSurface.ShoreResidueFreshTone(0.6f, 0f), 1e-6f, "0 tones = the smooth walk");
        }

        [Test]
        public void TheShader_OpensWithAHardStep_OnTheChurnBeforeItsEvening()
        {
            string src = Src();
            StringAssert.Contains("_SurfShoreOpen     (\"Shore surf openings: x open at the front, y at the lip's back, z in the oldest sheet, w rag\", Vector) = (0, 0, 0, 0)", src);
            StringAssert.Contains("_SurfShoreResidue  (\"Shore surf older foam: x open when oldest, y colour tones, z freshness read metres, w least share where a wave breaks (0 off)\", Vector) = (0, 0, 0, 0)", src);
            StringAssert.Contains("surfLipBehind = saturate((throwM + lipWidth - lipAgeM) / (2.0 * lipWidth));", src,
                "the openings follow the travelling lip through the step");
            int open = IndexOf(src, "surfLipOpen = step(lipThr, openField);");
            int evening = IndexOf(src, "churnShore = lerp(churnShore, 0.5, saturate(_WashSurfEven));");
            Assert.Less(open, evening, "the openings read the churn before it is evened");
            StringAssert.Contains("surfSheetOpen = step(sheetThr, openField);", src);
            StringAssert.Contains("if (_SurfShoreOpen.y > 0.0) lip *= lerp(1.0, surfLipOpen, shoreSurf);", src);
            int sheet = IndexOf(src, "if (_SurfShoreOpen.y > 0.0) cover *= lerp(1.0, surfSheetOpen, shoreSurf * (1.0 - washBeach));");
            int tone = IndexOf(src, "cover = WashSurfTone(cover, strength * lerp(1.0, saturate(_WashSheetOpacity), saturate(washOnSand)),");
            Assert.Less(sheet, tone, "opened before the tone ladder");
            int residue = IndexOf(src, "wakeFoam *= lerp(1.0, step(residueThr, surfOpenField), residueLook);");
            int residueTone = IndexOf(src, "wakeFoam = ShoreToneHard(wakeFoam / washCeil) * washCeil;");
            Assert.Less(residue, residueTone, "the residue is opened before its own tone ladder");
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

        [Test]
        public void DrainPatches_SandCanClearCompletely_AndGainsOnlyUseRemainingHeadroom()
        {
            var patches = new Vector4(1f, 1f, 1f, 0f);
            Assert.AreEqual(1.1f, WaterSurface.LeftFoamPatchChurn01(1.1f, 0f, Vector4.zero));
            Assert.AreEqual(0f, WaterSurface.LeftFoamPatchChurn01(0.4f, 0f, patches));
            Assert.AreEqual(0.5f, WaterSurface.LeftFoamPatchChurn01(0.5f, 0.5f, patches));
            Assert.AreEqual(0.75f, WaterSurface.LeftFoamPatchChurn01(0.5f, 1f, patches));
            patches.z = 0f;
            Assert.AreEqual(0.4f, WaterSurface.LeftFoamPatchChurn01(0.4f, 0f, patches));
        }

        [Test]
        public void DrainPatches_KeepTheFreshSheet_AndGroupTheOldDepositAcrossTheBreak()
        {
            var patches = new Vector4(1f, 1f, 1f, 0f);
            Assert.AreEqual(0f, WaterSurface.ShoreDrainShare01(0f, Vector4.zero));
            Assert.AreEqual(0f, WaterSurface.ShoreDrainShare01(1f, patches));
            Assert.AreEqual(0.75f, WaterSurface.ShoreDrainShare01(0.25f, patches));
            Assert.AreEqual(0.2f, WaterSurface.ShoreDrainField01(0.2f, 0f, 1f, 1f, 1f, 3f, 1f, Vector4.zero));
            Assert.AreEqual(0.25f, WaterSurface.ShoreDrainField01(0.2f, 0f, 1f, 1f, 0.5f, 3f, 1f, patches));
            Assert.AreEqual(0f, WaterSurface.ShoreDrainField01(0.2f, 0f, 1f, 1f, 0f, 3f, 1f, patches));
            Assert.AreEqual(0.5f, WaterSurface.ShoreDrainField01(0.2f, 0f, 0f, 1f, 1f, 3f, 1f, patches),
                "the newest deposit keeps its weight when the front clock resets");
            Assert.AreEqual(0f, WaterSurface.ShoreDrainField01(0.2f, 0f, 0f, 1f, 0.5f, 3f, 1f, patches));
            Assert.AreEqual(0.1f, WaterSurface.ShoreDrainCut(0.1f, 0.5f, 0f, Vector4.zero));
            Assert.AreEqual(0.1f, WaterSurface.ShoreDrainCut(0.1f, 0.5f, 1f, patches));
            Assert.AreEqual(0.5f, WaterSurface.ShoreDrainCut(0.1f, 0.5f, 0f, patches));
            Assert.AreEqual(0.75f, WaterSurface.ShoreDrainRimDepth(1f, 0f, 0.25f, 1f));
            Assert.AreEqual(1e-3f, WaterSurface.ShoreDrainRimDepth(0.25f, 0.5f, 0f, 1f));
        }

        [Test]
        public void DrainDetail_SplitsTheLattices_AndKeepsThePatchRimAndSuppliedClock()
        {
            string src = Src();
            StringAssert.Contains("_WashDrainDetail   (\"Wash drain: x medium, y fine, z bend (metres), w fine warp (x 0 = original)\", Vector) = (0, 0, 0, 0)", src);
            StringAssert.Contains("float4 _WashDrainDetail;", src);
            string body = src.Substring(IndexOf(src, "float WashDrainField(float2 worldXY, float seconds)"));
            body = body.Substring(0, body.IndexOf("\n            }\n", System.StringComparison.Ordinal));
            StringAssert.Contains("bool split = all(_WashDrainDetail.xyz > 0.0);", body);
            StringAssert.Contains("if (split) detail = worldXY / max(_WashDrainDetail.z, 1e-3);", body);
            StringAssert.Contains("float2 p = worldXY / max(_WashDrainPatches.z, 1e-3)", body);
            StringAssert.Contains("float2 q = float2(p.x + p.y, p.y - p.x);", body);
            StringAssert.Contains("p = worldXY / max(_WashDrainDetail.x, 1e-3)", body);
            StringAssert.Contains("q = turned / max(_WashDrainDetail.y, 1e-3)", body);
            StringAssert.Contains("float clockS = seconds * max(_SurfEvolveSpeed, 0.0);", body);
            Assert.AreEqual(0, Regex.Matches(body, @"_Time|\bt\b").Count, "the sand supplies a frozen crest time");
            StringAssert.Contains("float rimDepth = surfGateDepth - max(groundFrame.z, saturate(_ShoreSlopeFloor)) * _WashDrainPatches.z;", src);
        }

        [Test]
        public void DrainPatches_KeepTheLipLaceAndJoinReach_AndReadTheRimDirectly()
        {
            string src = Src();
            StringAssert.Contains("_WashDrainPatches  (\"Wash drain: x sand contrast, y water share, z patch metres, w warp\", Vector) = (0, 0, 0, 0)", src);
            StringAssert.Contains("float4 _WashDrainPatches;", src);
            StringAssert.Contains("float shift = (WashDrainField(worldXY, crestT) - 0.5) * _WashDrainPatches.x;", src);
            StringAssert.Contains("churn = saturate(churn + shift - max(shift, 0.0) * churn);", src);
            int lip = IndexOf(src, "surfLipOpen = step(lipThr, openField);");
            int mix = IndexOf(src, "openField = lerp(openField, drainField, drainShare);");
            int sheet = IndexOf(src, "surfSheetOpen = step(sheetThr, openField);");
            Assert.That(lip < mix && mix < sheet);
            int saved = IndexOf(src, "float lipLace = washTorn;");
            int aged = IndexOf(src, "washAge01, washTorn, surfSheetBay, _FoamSheetWash.x);");
            int restored = IndexOf(src, "washTorn = lipLace;");
            int crest = IndexOf(src, "0.0, washTorn, surfSheetBay, _FoamSheetWash.x);");
            Assert.That(saved < aged && aged < restored && restored < crest);
            int reach = IndexOf(src, "residueXY -= groundDir * (reach * saturate(_SurfShoreLook));");
            int rim = IndexOf(src, "wakeFoam = WashResidueCoverage(worldXY, washFresh);");
            int grouped = IndexOf(src, "surfOpenField = lerp(surfOpenField, residueField, saturate(_WashDrainPatches.y));");
            int cut = IndexOf(src, "wakeFoam *= lerp(1.0, step(residueThr, surfOpenField), residueLook);");
            Assert.That(reach < rim && rim < grouped && grouped < cut);
        }

        // ---- the travelling lip and older wash ---------------------------------------------------------------

        [Test]
        public void SurfJoin_OnlyPullsTheApproachingLipTowardItsSandPosition()
        {
            Assert.AreEqual(1.5f, WaterSurface.ShoreSurfLipJoinM(1.5f, 0.5f, 0.25f, 0f, 1f, 0f));
            Assert.AreEqual(1.5f, WaterSurface.ShoreSurfLipJoinM(1.5f, 0.5f, 0.25f, 1f, 1f, 1f));
            Assert.AreEqual(1f, WaterSurface.ShoreSurfLipJoinM(1.5f, 0.5f, 0.25f, 0.5f, 1f, 1f), 1e-6f);
            Assert.AreEqual(0.5f, WaterSurface.ShoreSurfLipJoinM(1.5f, 0.5f, 0.25f, 0f, 1f, 1f));
            Assert.AreEqual(0.25f, WaterSurface.ShoreSurfLipJoinM(1.5f, 0f, 0.25f, 0f, 1f, 1f));
            Assert.AreEqual(0.125f, WaterSurface.ShoreSurfLipJoinM(0.125f, 1f, 0.25f, 0f, 1f, 1f));
        }

        [Test]
        public void SurfJoin_PeaksOneStepInsideTheBreak_AndPreservesTheOuterCrest()
        {
            Assert.AreEqual(0f, WaterSurface.ShoreSurfJoinStep01(1f, 1f, 0.25f, 2f, 1f));
            Assert.AreEqual(1f, WaterSurface.ShoreSurfJoinStep01(1f, 0.5f, 0.25f, 2f, 1f));
            Assert.AreEqual(0f, WaterSurface.ShoreSurfJoinStep01(1f, 0f, 0.25f, 2f, 1f));
            Assert.AreEqual(0f, WaterSurface.ShoreSurfJoinStep01(1f, 0.5f, 0.25f, 2f, 0f));
            Assert.AreEqual(0f, WaterSurface.ShoreSurfJoinBack01(1f, 1f, 0f, 1f, 2f, 1f));
            Assert.AreEqual(0f, WaterSurface.ShoreSurfJoinBack01(1f, 1f, 2f, 0f, 2f, 0.5f));
            Assert.AreEqual(0.5f, WaterSurface.ShoreSurfJoinBack01(1f, 1f, 2f, 0f, 2f, 0.625f));
            Assert.AreEqual(1f, WaterSurface.ShoreSurfJoinBack01(1f, 1f, 2f, 0f, 2f, 0.75f));
            float back = WaterSurface.ShoreSurfJoinBack01(0.75f, 1f, 2f, 1f, 2f, 0.5f);
            Assert.AreEqual(0.75f, WaterSurface.ShoreSurfJoinTrail01(0.25f, back));
            Assert.AreEqual(1f, WaterSurface.ShoreSurfJoinTrail01(1f, back));
        }

        [Test]
        public void SurfJoin_VariesFreshnessBeforeToning_AndNeedsADeposit()
        {
            var join = new Vector4(0f, 0.5f, 0.5f, 0f);
            Assert.AreEqual(0.25f, WaterSurface.ShoreResidueJoin01(0.25f, 0.75f, 1f, 1f, Vector4.zero));
            Assert.AreEqual(0.25f, WaterSurface.ShoreResidueJoin01(0.25f, 0.75f, 1f, 0f, join));
            Assert.AreEqual(0.5f, WaterSurface.ShoreResidueJoin01(0.25f, 0.75f, 0.5f, 1f, join));
            Assert.AreEqual(0.75f, WaterSurface.ShoreResidueJoin01(0.25f, 0.75f, 1f, 1f, join));
            Assert.AreEqual(0.5f, WaterSurface.ShoreResidueJoin01(0.75f, 0.25f, 0f, 1f, join));
            Assert.AreEqual(0f, WaterSurface.ShoreResidueJoinCover(0f, 1f, 1f, 1f));
            Assert.AreEqual(0.25f, WaterSurface.ShoreResidueJoinCover(0.2f, 0.5f, 1f, 0.5f), 1e-6f);
            Assert.AreEqual(0f, WaterSurface.ShoreResidueReachM(1f, 0f, 1f, 1f, 1f));
            Assert.AreEqual(0.25f, WaterSurface.ShoreResidueReachM(1f, 0.5f, 1f, 0.5f, 1f));
        }

        [Test]
        public void Overlap_ProtectsTheFrontStillLineAndQuietWater()
        {
            var overlap = new Vector4(1f, 0.25f, 0.75f, 0.5f);
            float Cut(float behind, float x, float step, float bore) =>
                WaterSurface.ShoreOverlapCut01(behind, x, 2f, step, bore, overlap);
            Assert.AreEqual(0f, WaterSurface.ShoreOverlapCut01(1f, 2f, 2f, 1f, 1f, Vector4.zero));
            Assert.AreEqual(0f, Cut(0.25f, 2f, 1f, 1f));
            Assert.AreEqual(0f, Cut(1f, 0f, 1f, 1f));
            Assert.AreEqual(0f, Cut(1f, 2f, 0f, 1f));
            Assert.AreEqual(0f, Cut(1f, 2f, 1f, 0f));
            Assert.AreEqual(0.0625f, Cut(0.5f, 1f, 0.5f, 0.5f), 1e-6f);
            Assert.AreEqual(1f, Cut(0.75f, 2f, 1f, 1f));
        }

        [Test]
        public void Overlap_LetsOnlyVisibleDepositsReplaceLipPatches()
        {
            float Lip(float cover, float field, float deposited) =>
                WaterSurface.ShoreOverlapLip(0.8f, 1f, 0.27f, field, 0.5f, cover, 1f, 0.2f, deposited);
            Assert.AreEqual(0.8f, Lip(0.19f, 0f, 1f));
            Assert.AreEqual(0.8f, Lip(0.2f, 0f, 0f));
            Assert.AreEqual(0.8f, Lip(0.2f, 0.25f, 0.5f), "a tie keeps the lip");
            Assert.AreEqual(0.27f, Lip(0.2f, 0.1f, 0.25f));
            Assert.AreEqual(0f, Lip(0.2f, 0.1f, 0.5f));
            Assert.AreEqual(0f, WaterSurface.ShoreOverlapLip(0f, 1f, 0.27f, 0f, 1f, 1f, 1f, 0.2f, 0.25f));
        }

        [Test]
        public void Overlap_RecoversOnlyLocalFreshnessLostByTheBroadRead()
        {
            float Recover(float broad, float local, float gain, float step) =>
                WaterSurface.ShoreOverlapFreshness(0.5f, broad, local, gain, step, 3f);
            Assert.AreEqual(0.5f, Recover(0f, 1f, 0f, 1f));
            Assert.AreEqual(0.5f, Recover(0f, 1f, 1f, 0f));
            Assert.AreEqual(0.5f, Recover(0f, 0.5f, 1f, 1f), "the older wash keeps its openings");
            Assert.AreEqual(0.5f, Recover(1f, 0.75f, 1f, 1f));
            Assert.AreEqual(0.25f, WaterSurface.ShoreDepositShare01(0.75f, 3f));
            Assert.AreEqual(0.53125f, Recover(0.25f, 0.75f, 0.5f, 0.5f));
            var join = new Vector4(0f, 1f, 0.5f, 0f);
            Assert.AreEqual(0.625f, WaterSurface.ShoreResidueJoin01(0.25f, 1f, 0.5f, 0.5f, join, 1f, 1f, 3f),
                "saturate the recovered freshness before the breaking share");
        }

        [Test]
        public void Overlap_DefaultOff_ReusesTheTentAndKeepsTheHardColourCut()
        {
            string src = Src();
            StringAssert.Contains("_SurfOverlap       (\"Surf overlap: x trailing cut (0 off), y start behind lip, z full cut behind lip, w freshness recovery\", Vector) = (0, 0, 0, 0)", src);
            StringAssert.Contains("float4 _SurfOverlap;", src);
            int gate = IndexOf(src, "if (_SurfOverlap.x > 0.0 && surfJoinStep > 0.0 && lip > 0.0 && lipTravel > 0.0");
            int tap = IndexOf(src, "overlapCover = WashResidueCoverage(depositXY, overlapFresh);");
            int cut = IndexOf(src, "drainField < cut * deposited");
            int draw = IndexOf(src, "col.rgb = lerp(col.rgb, lipFoam, lip * _SurfLipColor.a);");
            int reuse = IndexOf(src, "wakeFoam = lerp(wakeFoam, overlapCover, washZone);");
            int recover = IndexOf(src, "if (_SurfOverlap.w > 0.0 && surfJoinStep > 0.0)");
            int tone = IndexOf(src, "floor(saturate(wakeFresh) * _SurfShoreResidue.y + 0.5)");
            Assert.That(gate < tap && tap < cut && cut < draw && draw < reuse && reuse < recover && recover < tone);
        }

        [Test]
        public void SurfContrast_ThinFoamOnlyInsideTheCrest_AndLiftOnlyTheWhiteTone()
        {
            float Floor(float lip, float sheet, float relief) =>
                WaterSurface.ShoreCrestUnderlay(lip, sheet, 0.5f, 0.5f, relief, 0.25f);
            Assert.AreEqual(0f, Floor(0f, 1f, 0f));
            Assert.AreEqual(0f, Floor(0f, 0.49f, 1f));
            Assert.AreEqual(0.125f, Floor(0f, 0.5f, 1f));
            Assert.AreEqual(0.5f, Floor(0.5f, 1f, 1f));
            float Scale(float lip, float alpha, float cap, float field, float shoreX) =>
                WaterSurface.ShoreCrestCapScale(0.75f, lip, 1f, alpha, 1f, cap, field, 0.5f, shoreX, 1f);
            Assert.AreEqual(0.75f, Scale(1f, 1f, 0f, 1f, 0f));
            Assert.AreEqual(0.75f, Scale(1f, 1f, 0.6f, 1f, 0f));
            Assert.AreEqual(0.75f, Scale(1f, 0f, 1f, 1f, 0f));
            Assert.AreEqual(0.75f, Scale(0.5f, 1f, 1f, 1f, 0f));
            Assert.AreEqual(0.75f, Scale(1f, 1f, 1f, 0.25f, 0f));
            Assert.AreEqual(1f, Scale(1f, 1f, 1f, 0.25f, 0.25f));
        }

        [Test]
        public void SurfArrival_LiftsOnlyTheMovingBodyAndKeepsTheWhiteLip()
        {
            float Lip(float tone, float cover, float travel, float shoreX) =>
                WaterSurface.ShoreArrivalLip(tone, 0.75f, cover, travel, shoreX, 1f, 0.5f, 0.25f, 0.625f);
            Assert.AreEqual(0.25f, Lip(0.25f, 0f, 1f, 1f));
            Assert.AreEqual(0.25f, Lip(0.25f, 0.5f, 0f, 1f));
            Assert.AreEqual(0.25f, Lip(0.25f, 0.5f, 1f, 0.99f));
            Assert.AreEqual(0.375f, Lip(0.25f, 0.5f, 1f, 1f));
            Assert.AreEqual(0.46875f, Lip(0.375f, 0.5f, 1f, 1f));
            Assert.AreEqual(0.75f, Lip(0.75f, 0.5f, 1f, 1f));
            string src = Src();
            StringAssert.Contains("_SurfArrivalCover  (\"Incoming beach foam: minimum tone in the crest and new wash (0 off)\", Range(0,1)) = 0", src);
            StringAssert.Contains("float  _SurfArrivalCover;", src);
            int body = IndexOf(src, "if (_SurfArrivalCover > 0.0 && lipTravel > 0.0 && surfShoreX >= _SurfJoin.x)");
            Assert.That(body, Is.GreaterThan(IndexOf(src, "if (_SurfContrast.w > 0.0 && surfShore > 0.0 && surfBank <= 0.0")));
            Assert.That(body, Is.LessThan(IndexOf(src, "if (_SurfOverlap.x > 0.0 && surfJoinStep > 0.0")));
        }

        [Test]
        public void SurfArrival_NewWashReleasesInPatchesAndNeverFillsAnOpening()
        {
            float Wash(float foam, float share, float field, float shoreX = 1f, float breaking = 1f, float cover = 0.5f) =>
                WaterSurface.ShoreArrivalWash(foam, 1f, cover, 0.625f, shoreX, 1f, breaking, field, share);
            Assert.AreEqual(0.25f, Wash(0.25f, 1f, 1f, cover: 0f));
            Assert.AreEqual(0f, Wash(0f, 1f, 1f));
            Assert.AreEqual(0.5f, Wash(0.25f, 0.75f, 0.5f));
            Assert.AreEqual(0.25f, Wash(0.25f, 0.75f, 0.49f));
            Assert.AreEqual(0.25f, Wash(0.25f, 0.49f, 1f));
            Assert.AreEqual(0.25f, Wash(0.25f, 1f, 0.5f, shoreX: 0.74f));
            Assert.AreEqual(0.25f, Wash(0.25f, 1f, 0.5f, breaking: 0.74f));
            Assert.AreEqual(0.625f, Wash(0.25f, 1f, 0f, cover: 1f));
            string src = Src();
            int wash = IndexOf(src, "if (_SurfArrivalCover > 0.0 && wakeFoam > 0.0 && surfBank <= 0.0 && _SurfBeatStrength > 0.001");
            Assert.That(IndexOf(src, "&& _SurfDepositStrength > 0.0)"), Is.GreaterThan(wash));
            int release = IndexOf(src, "if (hold >= 1.0 - 0.5 * drainField)");
            Assert.That(wash, Is.GreaterThan(IndexOf(src, "if (drainField < cut) wakeFoam *= saturate(_SurfContrast.y);")));
            Assert.That(release, Is.GreaterThan(wash));
            Assert.That(release, Is.LessThan(IndexOf(src, "float topUp = saturate((wakeFoam - surfJoinLip)")));
        }

        [Test]
        public void SurfContrast_DepositStepsDownBeforeTheLipTopUp()
        {
            var contrast = new Vector4(0.5f, 0.75f, 0f, 0f);
            Assert.AreEqual(0.5f, WaterSurface.ShoreDepositTone(0.5f, 0f, 1f, 1f, Vector4.zero));
            Assert.AreEqual(0.5f, WaterSurface.ShoreDepositTone(0.5f, 0.5f, 1f, 1f, contrast));
            Assert.AreEqual(0.375f, WaterSurface.ShoreDepositTone(0.5f, 0.49f, 1f, 1f, contrast));
            Assert.AreEqual(0.5f, WaterSurface.ShoreDepositTone(0.5f, 0.25f, 0.5f, 1f, contrast));
            Assert.AreEqual(0.5f, WaterSurface.ShoreDepositTone(0.5f, 0.25f, 1f, 0.5f, contrast));
            Assert.AreEqual(0f, WaterSurface.ShoreDepositTone(0f, 0.49f, 1f, 1f, contrast));
            string src = Src();
            StringAssert.Contains("_SurfContrast      (\"Beach surf: x deposit cut (0 off), y thin share, z crest cap, w front tear relief\", Vector) = (0, 0, 0, 0)", src);
            StringAssert.Contains("float4 _SurfContrast;", src);
            int floor = IndexOf(src, "if (_SurfContrast.w > 0.0 && surfShore > 0.0 && surfBank <= 0.0");
            int overlap = IndexOf(src, "if (_SurfOverlap.x > 0.0 && surfJoinStep > 0.0");
            int cap = IndexOf(src, "if (_SurfContrast.z > 0.0 && lipTravel > 0.0 && surfShore > 0.0 && surfBank <= 0.0");
            int tone = IndexOf(src, "wakeFoam = ShoreToneHard(wakeFoam / washCeil) * washCeil;");
            int gate = IndexOf(src, "if (_SurfContrast.x > 0.0 && joinResidue && surfShore > 0.0 && residueLook > 0.0");
            int thin = IndexOf(src, "if (drainField < cut) wakeFoam *= saturate(_SurfContrast.y);");
            int topUp = IndexOf(src, "float topUp = saturate((wakeFoam - surfJoinLip)");
            Assert.That(floor < overlap && overlap < cap && cap < tone && tone < gate && gate < thin && thin < topUp);
        }

        [Test]
        public void SurfJoin_FullOverlapKeepsTheGreaterCoverage()
        {
            float capped = WaterSurface.ShoreSurfJoinLip01(1f, 0.5f, 0.5f, 0f, 1f);
            Assert.AreEqual(0.25f, capped);
            Assert.AreEqual(0.5f, WaterSurface.ShoreResidueOverLip(0.625f, capped, 1f, 1f),
                "the residue fills the difference left by the shore cover cap");
            Assert.AreEqual(0.625f, WaterSurface.ShoreResidueOverLip(0.625f, capped, 0f, 1f));
            foreach (float lip in new[] { 0f, 0.25f, 0.625f, 0.75f, 1f })
            {
                float extra = WaterSurface.ShoreResidueOverLip(0.625f, lip, 1f, 1f);
                Assert.AreEqual(Mathf.Max(lip, 0.625f), lip + (1f - lip) * extra, 1e-6f);
            }
        }

        [Test]
        public void SurfJoin_ShiftsBothWashReadsTogether_AndKeepsTheHardCuts()
        {
            string src = Src();
            StringAssert.Contains("_SurfJoin          (\"Surf joins: x shore reach m, y freshness variation, z deposit share, w lip overlap\", Vector) = (0, 0, 0, 0)", src);
            StringAssert.Contains("float4 _SurfJoin;", src);
            StringAssert.Contains("if (_SurfJoin.x > 0.0 && lipAgeM > throwM)", src);
            StringAssert.Contains("if (_SurfJoin.z > 0.0 && depth > 0.0 && boreBeat > 0.001)", src);
            StringAssert.Contains("if (_SurfJoin.w > 0.0 && surfJoinStep > 0.0)", src);
            StringAssert.Contains("bool joinResidue = (_SurfJoin.y > 0.0 || _SurfJoin.z > 0.0) && depth > 0.0", src);
            int capped = IndexOf(src, "surfJoinLip = lip * _SurfLipColor.a * lerp(1.0, washCapScale, max(washBeach, shoreSurf));");
            int shifted = IndexOf(src, "residueXY -= groundDir * (reach * saturate(_SurfShoreLook));");
            Assert.Less(capped, shifted, "the wash needs the lip weight after the shore cover cap");
            int local = IndexOf(src, "WashResidueCoverage(residueXY, washFresh)");
            int broad = IndexOf(src, "WashResidueFreshBroad(residueXY, _SurfShoreResidue.z)");
            int varied = IndexOf(src, "wakeFresh = lerp(wakeFresh, saturate(varied), residueLook * surfBreaking);");
            int tone = IndexOf(src, "floor(saturate(wakeFresh) * _SurfShoreResidue.y + 0.5)");
            int cover = IndexOf(src, "wakeFoam = ShoreToneHard(wakeFoam / washCeil) * washCeil;");
            int overlap = IndexOf(src, "wakeFoam = lerp(wakeFoam, topUp, saturate(_SurfJoin.w) * residueLook);");
            Assert.That(shifted < local && local < broad && broad < varied && varied < tone && tone < cover && cover < overlap);
        }

        [Test]
        public void Bank_UsesTheHigherSide_AndReleasesTheLipAsTheTideRises()
        {
            var bank = new Vector4(4f, 0.5f, 0.38f, 0.36f);
            float Share(float level, float left, float right) =>
                WaterSurface.ShoreSurfBank01(level, left, right, Vector2.up, 1f, bank);
            Assert.AreEqual(1f, Share(0.25f, 0f, -2f));
            Assert.AreEqual(1f, Share(0.25f, -2f, 0f));
            Assert.AreEqual(0.5f, Share(0.375f, -2f, 0f), 1e-6f);
            Assert.AreEqual(0f, Share(0.5f, 0f, -2f));
            Assert.AreEqual(0f, WaterSurface.ShoreSurfBank01(0f, 1f, 1f, Vector2.zero, 1f, bank));
            Assert.AreEqual(0f, WaterSurface.ShoreSurfBank01(0f, 1f, 1f, Vector2.up, 0f, bank));
            Assert.AreEqual(0f, WaterSurface.ShoreSurfBank01(0f, 1f, 1f, Vector2.up, 1f, Vector4.zero));
            Assert.AreEqual(1.2f, WaterSurface.ShoreSurfBankWidth(1.2f, 1.2f, 0f, bank.z));
            Assert.AreEqual(0.456f, WaterSurface.ShoreSurfBankWidth(1.2f, 1.2f, 1f, bank.z), 1e-6f);
            Assert.AreEqual(0.3f, WaterSurface.ShoreSurfBankWidth(0.3f, 1.2f, 1f, bank.z), 1e-6f,
                "the bank cannot widen an already narrow lip");
        }

        [Test]
        public void Bank_OpensBothMarginsFirst_AndKeepsDenseFoamOnTheSand()
        {
            float Cut(float behind, float share, out float white) =>
                WaterSurface.ShoreSurfBankCut(0.2f, behind, share, 0.36f, 0.14f, out white);
            Assert.AreEqual(0.2f, Cut(0f, 0f, out float off));
            Assert.AreEqual(0f, off);
            Assert.AreEqual(0.36f, Cut(0.5f, 1f, out float core), 1e-6f);
            Assert.AreEqual(0.5f, core, 1e-6f);
            Assert.AreEqual(0.72f, Cut(0f, 1f, out float front), 1e-6f);
            Assert.AreEqual(0.72f, Cut(1f, 1f, out float back), 1e-6f);
            Assert.AreEqual(0.86f, front, 1e-6f);
            Assert.AreEqual(front, back);
            var tones = new Vector4(0.27f, 1f, 0.14f, 0.27f);
            Assert.AreEqual(1f, WaterSurface.ShoreSurfLipTone01(0.8f, 0f, 0.5f, tones, off));
            Assert.AreEqual(0.5f, WaterSurface.ShoreSurfLipTone01(0.8f, 0f, 0.5f, tones, front),
                "the opening leaves an interval of edge tone before the bank turns white");
            Assert.AreEqual(1f, WaterSurface.ShoreSurfLipTone01(front, 0f, 0.5f, tones, front));
            Assert.AreEqual(0.27f, WaterSurface.ShoreSurfLipTone01(0.8f, 1f, 0.5f, tones, front),
                "a bank cannot lower the back cut and brighten the trailing foam");
            Assert.AreEqual(1f, WaterSurface.ShoreSurfLipTone01(0.8f, 0f, 0.5f, Vector4.zero, front));
            Assert.AreEqual(0.28f, Cut(0.5f, 0.5f, out float partialWhite), 1e-6f);
            Assert.AreEqual(0.25f, partialWhite, 1e-6f);
            Assert.AreEqual(0.8f, WaterSurface.ShoreSurfBankCut(0.8f, 0.5f, 1f, 0.36f, 0.14f, out _), 1e-6f);
            Assert.AreEqual(0.4f, WaterSurface.LeftFoamBankChurn01(0.4f, 0f, 0.36f));
            Assert.AreEqual(0f, WaterSurface.LeftFoamBankChurn01(0.3f, 1f, 0.36f));
            Assert.AreEqual(0.5f, WaterSurface.LeftFoamBankChurn01(0.68f, 1f, 0.36f), 1e-6f);
            Assert.AreEqual(1f, WaterSurface.LeftFoamBankChurn01(1f, 1f, 0.36f));
            Assert.AreEqual(0f, WaterSurface.LeftFoamBankChurn01(1f, 1f, 1f));
        }

        [Test]
        public void WashBend_CapsTheStrokeAtTurns_AndPreservesStraightStretches()
        {
            var bend = new Vector4(0.5f, 0.18f, 0.38f, 0.16f);
            float Cap(float left, float right, float slope) =>
                WaterSurface.WashBendCap01(0f, left, right, slope, 0.15f, bend);
            Assert.AreEqual(1f, Cap(0f, 0f, 1f));
            Assert.AreEqual(1f, Cap(0.01f, 0f, 0f), "the slope floor protects a flat");
            Assert.AreEqual(bend.w, Cap(0.09f, 0f, 1f));
            Assert.AreEqual(bend.w, Cap(0f, -0.125f, 1f));
            Assert.AreEqual(0f, Cap(-0.19f, 0f, 1f));
            Assert.AreEqual(0f, Cap(0f, 0.125f, 0.5f));
            Assert.AreEqual(1f, WaterSurface.WashBendCap01(0f, 1f, -1f, 0f, 0f, Vector4.zero));
        }

        [Test]
        public void BankTaper_OpensOnlyTheWetBankLip_AndDelaysWhite()
        {
            float Cut(float bank, float floor, float depth, float distance, float field, out float white) =>
                WaterSurface.ShoreSurfBankCut(0.125f, 0.5f, bank, 0.25f, 0.125f, out white, floor, depth, distance, field);
            Assert.AreEqual(0.125f, Cut(0f, 0.5f, 1f, 1f, 0f, out float offshore));
            Assert.AreEqual(0f, offshore);
            Assert.AreEqual(0.25f, Cut(1f, 0f, 1f, 1f, 0f, out float disabled));
            Assert.AreEqual(0.375f, disabled);
            Assert.AreEqual(0.25f, Cut(1f, 0.5f, 0f, 1f, 0f, out float dry));
            Assert.AreEqual(disabled, dry);
            Assert.AreEqual(0.5f, Cut(1f, 0.5f, 1f, 0f, 0.5f, out float aligned));
            Assert.AreEqual(0.75f, aligned);
            Assert.AreEqual(0.75f, Cut(1f, 0.5f, 1f, 0.25f, 0.375f, out float turned));
            Assert.AreEqual(1f, turned);
            Assert.AreEqual(0.25f, Cut(1f, 0.5f, 1f, 0f, 1f, out _), "a high drain sample cannot fill an existing opening");
        }

        [Test]
        public void BankTaper_RecoversLeftFoamOnlyWithWaterBeyondTheRidge()
        {
            var taper = new Vector4(0f, 1f, 2f, 0f);
            float Churn(float backDepth) => WaterSurface.LeftFoamBankChurn01(0.625f, 1f, 0.5f, taper, backDepth, 1f);
            Assert.AreEqual(0.25f, Churn(-1f));
            Assert.AreEqual(0.25f, Churn(0f));
            Assert.AreEqual(0.5f, Churn(0.25f), 1e-6f);
            Assert.AreEqual(0.625f, Churn(0.5f), "full recovery stops at the original crest churn");
            taper.y = 0f;
            Assert.AreEqual(0.25f, Churn(1f));
            taper.y = 1f;
            taper.z = 0f;
            Assert.AreEqual(0.25f, Churn(1f));
        }

        [Test]
        public void BankTaper_NarrowsTheSeawardSideInHardStepsBeforeABend()
        {
            var bend = new Vector4(0.5f, 0.25f, 0.375f, 0.16f);
            float Cap(float across, float farRise) => WaterSurface.WashBendCap01(0f, 0f, 0f, 1f, 0f, bend, 0.125f, across, 0.5f, farRise);
            Assert.AreEqual(0f, WaterSurface.WashLineAcross01(0f, 0.125f, 0.5f, 0f));
            Assert.AreEqual(0.25f, WaterSurface.WashLineAcross01(0.25f, 0.125f, 0.375f, -0.125f));
            Assert.AreEqual(1f, WaterSurface.WashLineAcross01(1f, 0.125f, 0f, 0f));
            Assert.AreEqual(1f, Cap(1f, 0f), "a straight stroke keeps its outermost cell");
            Assert.AreEqual(1f, Cap(0.125f, 0.25f));
            Assert.AreEqual(0.5f, Cap(0.25f, 0.25f));
            Assert.AreEqual(0f, Cap(0.5f, 0.25f));
            Assert.AreEqual(bend.w, WaterSurface.WashBendCap01(0f, 0.125f, 0f, 1f, 0f, bend, 0.125f, 0.25f, 0.5f, 0f),
                "the edge tone cannot brighten the original bend cap");
            Assert.AreEqual(1f, WaterSurface.WashBendCap01(0f, 0f, 0f, 1f, 0f, bend, 0f, 1f, 0.5f, 1f));
        }

        [Test]
        public void BankTaper_DefaultsOff_AndUsesTheExistingDrainAndCrestCuts()
        {
            string src = Src();
            StringAssert.Contains("_SurfBankTaper     (\"Bank tips: x lip cut floor, y left foam recovery, z back probe m, w turn to start narrowing (0 off)\", Vector) = (0, 0, 0, 0)", src);
            StringAssert.Contains("float4 _SurfBankTaper;", src);
            int sample = IndexOf(src, "if (readDrain) drainField = WashDrainField(worldXY, t);");
            int wet = IndexOf(src, "if (_SurfBankTaper.x > 0.0 && depth > 0.0)");
            int turn = IndexOf(src, "float turnAway = length(surfDir - groundDir);");
            int tear = IndexOf(src, "bankCut = max(bankCut, tornCut + (0.5 - drainField));");
            int thin = IndexOf(src, "surfBankWhite += surfBank * saturate(_SurfLipTones.z);");
            int lip = IndexOf(src, "surfLipOpen = step(lipThr, openField);");
            Assert.That(sample < wet && wet < turn && turn < tear && tear < thin && thin < lip);
            int probe = IndexOf(src, "float backDepth = _WaterLevel - SeabedElevation(worldXY + groundDir * _SurfBankTaper.z);");
            int recover = IndexOf(src, "cut *= 1.0 - saturate(_SurfBankTaper.y) * smoothstep(");
            Assert.Less(probe, recover);
            Assert.Less(recover, IndexOf(src, "leftChurn = saturate((leftChurn - cut) / span);"));
            Assert.Less(recover, IndexOf(src, "leftChurnCarry = saturate((leftChurnCarry - cut) / span);"));
            int across = IndexOf(src, "washAcross = saturate((washEdgeQ - washLipInset) / max(depth - washLandDepth, 1e-4));");
            int narrow = IndexOf(src, "float remaining = saturate((_WashBend.z - max(turn, farTurn)) / (_WashBend.z - _SurfBankTaper.w));");
            int clear = IndexOf(src, "if (washAcross >= remaining) washBendCap = 0.0;");
            int edge = IndexOf(src, "else if (washAcross >= remaining * remaining) washBendCap = min(washBendCap, saturate(_ShoreFoamEdgeTone));");
            Assert.That(across < narrow && narrow < clear && clear < edge && edge < IndexOf(src, "washLine = min(washLine, washBendCap);"));
        }

        [Test]
        public void BankAndBend_DefaultOff_AndActBeforeTheFoamIsDrawn()
        {
            string src = Src();
            StringAssert.Contains("_SurfBank          (\"Bank foam: x seaward reach m (0 = off), y clear depth m, z lip width share, w lip and left foam cut\", Vector) = (0, 0, 0, 0)", src);
            StringAssert.Contains("_WashBend          (\"Wash line bends: x alongshore reach m (0 = off), y thin turn, z cut turn, w thin cap\", Vector) = (0, 0, 0, 0)", src);
            StringAssert.Contains("max(SeabedElevation(offshore + across), SeabedElevation(offshore - across))", src);
            StringAssert.Contains("float4 _SurfBank;", src);
            StringAssert.Contains("float4 _WashBend;", src);
            int sample = IndexOf(src, "surfBank = ShoreSurfBank01(depth > 0.0 ? worldXY + warp : surfEvalXY, groundDir, surfLook);");
            int width = IndexOf(src, "lipWidth = lerp(lipWidth, min(lipWidth,");
            int position = IndexOf(src, "surfLipBehind = saturate((throwM + lipWidth - lipAgeM)");
            int cut = IndexOf(src, "lipThr = lerp(lipThr, max(lipThr, bankCut), surfBank);");
            int open = IndexOf(src, "surfLipOpen = step(lipThr, openField);");
            Assert.That(sample < width && width < position && position < cut && cut < open);
            Assert.Less(IndexOf(src, "whiteCut = max(whiteCut, surfBankWhite);"), IndexOf(src, "float lipTone = surfOpenField >= whiteCut"));
            int fixedCell = IndexOf(src, "ShoreSurfBank01(worldXY, groundDir, surfLook)");
            int last = IndexOf(src, "leftChurn = saturate((leftChurn - cut) / span);");
            int carry = IndexOf(src, "leftChurnCarry = saturate((leftChurnCarry - cut) / span);");
            int drain = IndexOf(src, "leftFoamA = LeftFoamToned(leftFoamSweptS,");
            Assert.That(fixedCell < last && last < drain && fixedCell < carry && carry < drain);
            int cap = IndexOf(src, "washLine = min(washLine, washBendCap);");
            int sheet = IndexOf(src, "if (washLine > 0.0 && washLipSheet)");
            int recap = IndexOf(src, "if (washBendCap < 1.0) washLine = min(washLine, washBendCap);");
            int draw = IndexOf(src, "col.rgb = lerp(col.rgb, washLineColor, washLine);");
            Assert.That(cap < sheet && sheet < recap && recap < draw, "the sheet must respect the same cap as the plain line");
        }

        [Test]
        public void SandLip_OnlyReleasesTheLastCarryOnTheWaterSide()
        {
            Assert.AreEqual(1f, WaterSurface.ShoreSurfLipRelease01(0f, false, 0f, 0f, 0f, 0f));
            Assert.AreEqual(0f, WaterSurface.ShoreSurfLipRelease01(0.01f, false, 0.1f, 0.75f, 0.2f, 0.3f),
                "with no stand-off the incoming breaker over water keeps its full lip");
            Assert.AreEqual(0f, WaterSurface.ShoreSurfLipRelease01(0.1f, true, 0.75f, 0.75f, 0.2f, 0.3f));
            Assert.AreEqual(0f, WaterSurface.ShoreSurfLipRelease01(0.1f, true, 0.2f, 0.75f, 0f, 0.3f));
            Assert.AreEqual(0.25f, WaterSurface.ShoreSurfLipRelease01(0.1f, true, 0.375f, 0.75f, 0.15f, 0.3f), 1e-6f);
        }

        [Test]
        public void SandLip_DrainsByHardStepsWithoutRestoringWhiteOrFillingTears()
        {
            var drain = new Vector4(0.07f, 0.76f, 0.18f, 0.52f);
            var tones = new Vector4(0.27f, 1f, 0.14f, 0.27f);
            Assert.AreEqual(0.93f, WaterSurface.ShoreSurfSandLip01(0.93f, 1f, 0f, 1f, 1f, Vector4.zero, tones, 1f));
            Assert.AreEqual(0.93f, WaterSurface.ShoreSurfSandLip01(0.93f, 1f, 0f, 1f, 1f, drain, tones, 0f));
            Assert.AreEqual(0.52f, WaterSurface.ShoreSurfSandLip01(1f, 1f, 0.5f, 0.25f, 0f, drain, tones, 1f));
            Assert.AreEqual(0.27f, WaterSurface.ShoreSurfSandLip01(1f, 1f, 0.5f, 0.5f, 0f, drain, tones, 1f));
            Assert.AreEqual(0f, WaterSurface.ShoreSurfSandLip01(1f, 1f, 0.5f, 0.75f, 0f, drain, tones, 1f));
            Assert.AreEqual(0f, WaterSurface.ShoreSurfSandLip01(1f, 1f, 0.5f, 0.5f, 0.5f, drain, tones, 1f));
            Assert.AreEqual(0.52f, WaterSurface.ShoreSurfSandLip01(1f, 1f, 1f, 0.5f, 0f, drain, tones, 1f));
            Assert.AreEqual(0.1f, WaterSurface.ShoreSurfSandLip01(0.1f, 1f, 1f, 0.5f, 0f, drain, tones, 1f));
            Assert.AreEqual(0f, WaterSurface.ShoreSurfSandLip01(0f, 1f, 1f, 0f, 0f, drain, tones, 1f));
        }

        [Test]
        public void SandLip_UsesTheDrainFieldAfterTheLipTonesAndBeforeColour()
        {
            string src = Src();
            StringAssert.Contains("_SurfLipDrain      (\"Flooded sand lip: x opening cut (0 = off), y age gain, z inland gain, w edge cover\", Vector) = (0, 0, 0, 0)", src);
            StringAssert.Contains("float4 _SurfLipDrain;", src);
            int tone = IndexOf(src, "lip = min(lip, strength * lerp(1.0, lipTone, shoreSurf));");
            int gate = IndexOf(src, "if (_SurfLipDrain.x > 0.0 && lip > 0.0 && shoreSurf > 0.0 && _SurfBeatStrength > 0.001");
            int carry = IndexOf(src, "depth <= 0.0 || (lipOnly && surfShoreX < _SurfJoin.x");
            int field = IndexOf(src, "float drainSample = depth <= 0.0 ? WashDrainField(worldXY, t) : drainField;");
            int cap = IndexOf(src, "lip = min(lip, strength * sandTone);");
            int draw = IndexOf(src, "col.rgb = lerp(col.rgb, lipFoam, lip * _SurfLipColor.a);");
            Assert.That(tone < gate && gate < carry && carry < field && field < cap && cap < draw);
        }

        // ---- high-water fringe -------------------------------------------------------------------------------

        [Test]
        public void HighWash_RequiresRunUpAndTheUpperHalfOfTheTideRange()
        {
            var high = new Vector4(1f, 0.5f, 1f, 0.5f);
            Assert.AreEqual(0f, WaterSurface.HighWashShare01(1f, 1f, Vector4.zero));
            Assert.AreEqual(0f, WaterSurface.HighWashShare01(1f, 0f, high));
            Assert.AreEqual(0f, WaterSurface.HighWashShare01(-1f, 1f, high));
            Assert.AreEqual(0f, WaterSurface.HighWashShare01(0.5f, 1f, high));
            Assert.AreEqual(0.5f, WaterSurface.HighWashShare01(0.75f, 1f, high), 1e-6f);
            Assert.AreEqual(1f, WaterSurface.HighWashShare01(1f, 1f, high));
            high.y = 0f;
            Assert.AreEqual(0f, WaterSurface.HighWashShare01(1f, 1f, high));
        }

        [Test]
        public void HighWash_LosesMoreAtEachCrestsOuterMarkAndKeepsDensePatches()
        {
            var high = new Vector4(1f, 0.5f, 1f, 0.5f);
            Assert.AreEqual(0.75f, WaterSurface.HighWashChurn01(0.75f, -0.25f, 0f, 0f, 0f, high));
            Assert.AreEqual(0.75f, WaterSurface.HighWashChurn01(0.75f, 0f, 0f, 0f, 1f, high));
            Assert.AreEqual(0.75f, WaterSurface.HighWashChurn01(0.75f, -0.25f, 0f, 1f, 1f, high));
            Assert.AreEqual(0.5f, WaterSurface.HighWashChurn01(0.75f, -0.25f, 0f, 0.5f, 1f, high), 1e-6f, "at the outer mark");
            Assert.AreEqual(0.625f, WaterSurface.HighWashChurn01(0.75f, -0.25f, 0.25f, 0.5f, 1f, high), 1e-6f, "same sand halfway up a longer run-up");
            Assert.AreEqual(0f, WaterSurface.HighWashChurn01(0.75f, -0.25f, 0f, 0f, 1f, high));
            high.z = 0f;
            Assert.AreEqual(0.75f, WaterSurface.HighWashChurn01(0.75f, -0.25f, 0f, 0f, 1f, high));
        }

        [Test]
        public void HighWash_WhiteCoreTapersAcrossTheStrokeAndNeverAgesFreshFoam()
        {
            var high = new Vector4(1f, 0.5f, 1f, 0.5f);
            Assert.AreEqual(0.125f, WaterSurface.HighWashLipAge01(0.75f, 0.5f, 0.75f, 0.5f, 0.25f, 0.125f, 1f, high), "on the cut");
            Assert.AreEqual(0.75f, WaterSurface.HighWashLipAge01(0.75f, 0.5f, 0.75f, 0.75f, 0.25f, 0.125f, 1f, high), "past the cut");
            Assert.AreEqual(0.75f, WaterSurface.HighWashLipAge01(0.75f, 0.5f, 0.75f, 0f, 0.25f, 0.125f, 0.5f, high), "lower tide");
            Assert.AreEqual(0.75f, WaterSurface.HighWashLipAge01(0.75f, 1f, 1f, 0f, 0.25f, 0.125f, 0f, high));
            Assert.AreEqual(0.0625f, WaterSurface.HighWashLipAge01(0.0625f, 1f, 1f, 0f, 0.25f, 0.125f, 1f, high));
            high.w = 0f;
            Assert.AreEqual(0.75f, WaterSurface.HighWashLipAge01(0.75f, 1f, 1f, 0f, 0.25f, 0.125f, 1f, high));
        }

        [Test]
        public void HighWash_UsesFixedSandBeforeDrainAndLiveContactBeforeTheSharedTear()
        {
            string src = Src();
            StringAssert.Contains("_WashHighWater     (\"High wash: x full tide above datum m (0 off), y patch m, z outer sand loss, w white cut\", Vector) = (0, 0, 0, 0)", src);
            StringAssert.Contains("float4 _WashHighWater;", src);
            int tide = IndexOf(src, "highWash = smoothstep(0.5 * _WashHighWater.x, _WashHighWater.x, _WaterLevel);");
            int patch = IndexOf(src, "if (highWash > 0.0) sandPatch = FoamValueNoise(worldXY / _WashHighWater.y);");
            int loss = IndexOf(src, "float loss = highWash * _WashHighWater.z * gap * gap;");
            int crest = IndexOf(src, "leftChurn = max(0.0, leftChurn - loss * saturate(-depth / max(leftFoamQ - depth, 1e-4)));");
            int carry = IndexOf(src, "leftChurnCarry = max(0.0, leftChurnCarry - loss * saturate(-depth / max(leftFoamQ2 - depth, 1e-4)));");
            Assert.That(tide < patch && patch < loss && loss < crest && loss < carry);
            Assert.Less(crest, IndexOf(src, "leftFoamA = LeftFoamToned(leftFoamSweptS,"));
            Assert.Less(carry, IndexOf(src, "leftCarryA = saturate(_WashLeftFoamCarry)"));
            int bend = IndexOf(src, "washLine = min(washLine, washBendCap);");
            int gate = IndexOf(src, "if (highWash > 0.0 && washLine > 0.0 && washLipSheet && _WashHighWater.w > 0.0)");
            int contact = IndexOf(src, "float contact = 0.5 * (sandPatch + WashDrainField(worldXY, t));");
            int cut = IndexOf(src, "highWhite = contact >= lerp(1.0, _WashHighWater.w, highWash) + washAcross * _ShoreFoamEdgeCut;");
            int age = IndexOf(src, "if (highWhite) washLipAge01 = min(washLipAge01, saturate(_WakeFoamWhiteHold));");
            int tear = IndexOf(src, "* FoamSheetCover(FoamSheetTear(washOnSand, washLipLace, washLipAge01, 0.0), sheetBay);");
            int colour = IndexOf(src, "washLineColor = FoamAgedColor(washLipAge01,");
            Assert.That(bend < gate && gate < contact && contact < cut && cut < age && age < tear && tear < colour);
        }

        // ---- what the base sea ships -------------------------------------------------------------------------

        // ---- the breaker's edges bend -------------------------------------------------------------------------

        static float Fr(float v) => v - Mathf.Floor(v);
        static float EdgeHash(float x, float y)
        {
            float a = Fr(x * 0.1031f), b = Fr(y * 0.1031f), c = a;
            float d = a * (b + 33.33f) + b * (c + 33.33f) + c * (a + 33.33f);
            return Fr((a + d + b + d) * (c + d));
        }
        static float EdgeNoise(float x, float y)
        {
            float ix = Mathf.Floor(x), iy = Mathf.Floor(y), fx = x - ix, fy = y - iy;
            fx *= fx * (3f - 2f * fx); fy *= fy * (3f - 2f * fy);
            return Mathf.Lerp(Mathf.Lerp(EdgeHash(ix, iy), EdgeHash(ix + 1f, iy), fx),
                              Mathf.Lerp(EdgeHash(ix, iy + 1f), EdgeHash(ix + 1f, iy + 1f), fx), fy);
        }

        /// <summary>The twin of ShoreSurfEdgeBendM on a straight shore along x whose waterline is y = 0.</summary>
        static float EdgeBendM(Vector4 dial, float joinDial, float along, float shoreX, float t)
        {
            float join = Mathf.Max(joinDial, 1.6f * dial.x);
            if (dial.x <= 0f || Mathf.Abs(shoreX) <= join) return 0f;
            float s = Mathf.Clamp01((Mathf.Abs(shoreX) - join) / join); s *= s * (3f - 2f * s);
            float rx = Mathf.Floor(along * 32f) / 32f + 0.6f * dial.w * t, ry = 0.8f * dial.w * t;
            float wide = Mathf.Clamp01(0.5f + 3f * (EdgeNoise(rx / dial.y, ry / dial.y) - 0.5f));
            float little = Mathf.Clamp01(0.5f + 1.5f * (EdgeNoise(rx / dial.z + 17.3f, ry / dial.z + 17.3f) - 0.5f));
            return Mathf.Floor(dial.x * s * (0.75f * wide + 0.25f * little) * 32f + 0.5f) / 32f;
        }

        [Test]
        public void TheBreakersEdge_NeverStandsOnOneStraightLine_AndZeroIsOff()
        {
            var dial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(MatPath).GetVector("_SurfEdgeBend");
            Assert.That(dial.x, Is.InRange(0.2f, 0.45f), "metres: enough to break the line, never outside the drawn surf");
            const float join = 0.75f, cell = 1f / 32f;
            // 120 m of dead straight shore, read 3.6 m out: how far does the edge run inside one art pixel?
            float lo = float.MaxValue, hi = float.MinValue, run = 0f, longest = 0f, most = 0f;
            for (float x = 0.01f; x < 120f; x += cell)
            {
                float b = EdgeBendM(dial, join, x, 3.6f, 100f);
                Assert.AreEqual(0f, EdgeBendM(Vector4.zero, join, x, 3.6f, 100f), "off is exactly off");
                Assert.AreEqual(0f, EdgeBendM(dial, join, x, 0.5f, 100f), "the join at the waterline never moves");
                Assert.That(b, Is.InRange(0f, dial.x + cell), "only ever further out");
                Assert.LessOrEqual(Mathf.Abs(b - EdgeBendM(dial, join, x, 3.6f, 100f + 1f / 60f)), cell + 1e-4f, "it never jumps");
                lo = Mathf.Min(lo, b); hi = Mathf.Max(hi, b); most = Mathf.Max(most, b);
                if (hi - lo > cell + 1e-4f) { lo = hi = b; run = 0f; }
                run += cell; longest = Mathf.Max(longest, run);
            }
            Assert.Less(longest, 8f, "no piece of the breaker is cut along one straight line for metres (it was 120 of 120)");
            Assert.Greater(most, 0.6f * dial.x, "the bend is seen");

            string src = Src();
            StringAssert.Contains("surfBreaking = max(surfBreaking, SurfBreaking01(max(surfGateDepth - surfEdgeFall, 0.5 * surfGateDepth), surfBoreEnv));", src);
            StringAssert.Contains("surfEvalDepth = max(surfEvalDepth - surfEdgeFall, 0.02);", src);
            Assert.Less(IndexOf(src, "float surfEdgeFall = 0.0;"), IndexOf(src, "float lipAgeM = anatomyAge;"), "the lip reads the bent ground");
            StringAssert.Contains("surfEdgeFall = groundFrame.z * ShoreSurfEdgeBendM(worldXY + warp, groundFrame, depth, surfShoreX, edgeKeep, t);", src);
            StringAssert.Contains("float wide = saturate(0.5 + 3.0 * (FoamValueNoise(root / max(_SurfEdgeBend.y, 0.1)) - 0.5));", src);
            StringAssert.Contains("float little = saturate(0.5 + 1.5 * (FoamValueNoise(root / max(_SurfEdgeBend.z, 0.1) + 17.3) - 0.5));", src);
            StringAssert.Contains("return floor(_SurfEdgeBend.x * share * (0.75 * wide + 0.25 * little) * ppu + 0.5) / ppu;", src);
            StringAssert.Contains("float rimFall = rimFrame.z * ShoreSurfEdgeBendM(worldXY + warp, rimFrame, depth, surfShoreX, surfShore, t);", src);
            StringAssert.Contains("sheetDelay += min(groundFrame.z * surfStepBendM / (max(max(groundFrame.z, saturate(_ShoreSlopeFloor)), 1e-3) * max(_SurfSheetSweepMps, 0.1)), sheetDelay);", src);
            StringAssert.Contains("SurfMarch(surfEvalXY + surfDir * surfStepBendM, surfDir, surfBoreEnv, ageM, travelS);", src);
        }

        /// <summary>
        /// The twin of the bent lip's clock on a beach whose slope changes <paramref name="breakAt"/> metres out: the
        /// seconds the crest needs to reach each art pixel. Marches as SurfMarch does; the bend is at its fullest.
        /// </summary>
        static float WorstSeawardRun(float near, float far, float breakAt, float full, float bend, bool movesTheMarch)
        {
            const float step = 2f, g = 9.81f, reach = 1.139f;
            float Depth(float x) => x < breakAt ? near * x : near * breakAt + far * (x - breakAt);
            float Gate(float d) { float s = Mathf.Clamp01((d - full) / (full * reach - full)); return d <= 0f ? 0f : 1f - s * s * (3f - 2f * s); }
            float worst = 0f, latest = float.MinValue;
            for (int i = 959; i >= 48; i--)     // from the outside in: every pixel further in must be reached later
            {
                float x = (i + 0.5f) / 32f, d = Depth(x), slope = (Depth(x + 1.5f) - Depth(Mathf.Max(x - 1.5f, 0f))) / (x < 1.5f ? x + 1.5f : 3f);
                float fall = slope * bend;
                if (Mathf.Max(Gate(d), Gate(Mathf.Max(d - fall, 0.5f * d))) <= 0.002f) continue;
                float age = 0f, seconds = 0f, whole = 1f, from = movesTheMarch ? x - bend : x;
                for (int k = 1; k <= 16; k++) { float sd = Depth(from + step * k); whole *= Gate(sd); age += whole; seconds += whole * step / Mathf.Sqrt(g * Mathf.Max(sd, 0.02f)); }
                if (!movesTheMarch)     // the way not taken: the next step's share guessed from the slope here
                {
                    float n = Mathf.Floor(age + 1e-3f), tap = d + slope * step * (n + 1f);
                    float share = Mathf.Max(Gate(Mathf.Max(tap - fall, 1e-3f)) - Gate(tap), 0f);
                    seconds += share * step / Mathf.Sqrt(g * Mathf.Max(tap, 0.02f));
                }
                worst = Mathf.Max(worst, latest - seconds); latest = Mathf.Max(latest, seconds);
            }
            return worst;
        }

        [Test]
        public void TheBentLip_StillRunsAshore_WhereTheBedChangesSlope()
        {
            float bend = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(MatPath).GetVector("_SurfEdgeBend").x;
            Assert.Greater(WorstSeawardRun(0.12f, 0.18f, 4f, 0.9f, bend, false), 0.2f, "guessed from the slope, the outer strip is reached late");
            foreach (var bed in new[] { new Vector2(0.12f, 0.12f), new Vector2(0.12f, 0.18f), new Vector2(0.12f, 0.24f), new Vector2(0.1f, 0.2f), new Vector2(0.2f, 0.12f) })
                foreach (float full in new[] { 0.6f, 0.9f, 1.3f })
                    Assert.LessOrEqual(WorstSeawardRun(bed.x, bed.y, 4f, full, bend, true), 0.06f, "bed " + bed + ", breaks at " + full + " m");
        }

        /// <summary>
        /// The march counts whole steps, so the sheet's front stood about a second on the depth contour where it gains the
        /// next one: one ruled line along the whole beach, whatever its slope. The march reads the bent ground now.
        /// </summary>
        [Test]
        public void TheSheetsFront_NeverStandsOnTheMarchsStep()
        {
            var m = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            Vector4 dial = m.GetVector("_SurfEdgeBend");
            float from = m.GetFloat("_SurfSheetSweepFromMetres"), speed = m.GetFloat("_SurfSheetSweepMps"), floor = m.GetFloat("_ShoreSlopeFloor");
            const float step = 2f, g = 9.81f, reach = 1.139f, cell = 1f / 32f;
            foreach (float slope in new[] { 0.05f, 0.13f, 0.235f })
            foreach (float full in new[] { 0.33f, 0.43f, 0.7f })
            {
                float Gate(float d) { float s = Mathf.Clamp01((d - full) / (full * reach - full)); return d <= 0f ? 0f : 1f - s * s * (3f - 2f * s); }
                float March(float x)
                {
                    float seconds = 0f, whole = 1f;
                    for (int k = 1; k <= 16; k++) { float sd = slope * (x + step * k); whole *= Gate(sd); seconds += whole * step / Mathf.Sqrt(g * Mathf.Max(sd, 0.02f)); }
                    return seconds;
                }
                // The outermost contour the march steps on, and the front's stand there with and without the bend.
                float contour = full * reach / slope - step, ratio = slope / Mathf.Max(slope, floor);
                if (contour * ratio < 0.75f) continue;       // inside the lip's join the bend fades to the still line
                float Bend(float along, float x) => EdgeBendM(dial, 0.75f, along, 0.75f + x * ratio, 100f);
                float Longest(bool bent)
                {
                    float half = 0.5f * March(contour - (full * reach - full) / slope - cell), lo = float.MaxValue, hi = float.MinValue, run = 0f, longest = 0f;
                    for (float along = 0.01f; along < 60f; along += cell)
                    {
                        float x = contour + dial.x + cell;
                        while (x > 0f && March(x - (bent ? Bend(along, x) : 0f)) < half) x -= cell;
                        lo = Mathf.Min(lo, x); hi = Mathf.Max(hi, x);
                        if (hi - lo > cell + 1e-4f) { lo = hi = x; run = 0f; }
                        run += cell; longest = Mathf.Max(longest, run);
                    }
                    return longest;
                }
                string at = "slope " + slope + ", breaks at " + full + " m";
                Assert.Greater(Longest(false), 59f, at + ": unbent, the front stands on one line from end to end");
                Assert.Less(Longest(true), 4f, at + ": no piece of the stand is one straight line for metres");
                for (float along = 0.01f; along < 60f; along += 0.5f)
                {
                    float before = -1f;
                    for (float x = contour + 1f; x > 0f; x -= cell)     // from the sea to the waterline
                    {
                        float b = Bend(along, x), arrives = March(x - b) + Mathf.Max(from - x * ratio, 0f) / speed + b * ratio / speed;
                        Assert.GreaterOrEqual(arrives, before - 1f / 60f, at + ", along " + along + ", " + x + " m out: the front only ever runs in");
                        before = Mathf.Max(before, arrives);
                    }
                }
            }
            string src = Src();
            int bend = IndexOf(src, "surfStepBendM = ShoreSurfEdgeBendM(worldXY + warp,");
            int march = IndexOf(src, "SurfMarch(surfEvalXY + surfDir * surfStepBendM, surfDir, surfBoreEnv, ageM, travelS);");
            int clock = IndexOf(src, "float sheetSince = SurfSecondsSinceCrest(borePhase, periodS);");
            Assert.That(bend < march && march < clock, "the bend is known before the march, and the sheet's clock follows it");
            StringAssert.Contains("max(_SurfJoin.x, 1.6 * _SurfEdgeBend.x) + surfShoreX, edgeKeep, t);", src);
        }

        [Test]
        public void TheWavesFront_BendsWithTheEdge_AndNeverRunsBackOut()
        {
            var m = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            Vector4 dial = m.GetVector("_SurfEdgeBend");
            float from = m.GetFloat("_SurfSheetSweepFromMetres"), speed = m.GetFloat("_SurfSheetSweepMps");
            float Delay(float along, float x, bool bent)
            {
                float d = Mathf.Max(from - x, 0f) / speed;
                return bent ? d + Mathf.Min(EdgeBendM(dial, 0.75f, along, 0.75f + x, 100f) / speed, d) : d;
            }
            float straight = 0f, most = 0f, least = float.MaxValue;
            for (float along = 0.01f; along < 60f; along += 0.25f)
            {
                float before = -1f;
                for (float x = from + 1f; x >= 0f; x -= 1f / 32f)       // from the sea to the waterline
                {
                    float d = Delay(along, x, true);
                    Assert.GreaterOrEqual(d, before - 1f / 32f / speed, "along " + along + ", " + x + " m out: the front only ever runs in");
                    before = d;
                }
                Assert.AreEqual(Delay(along, 0f, false), before, 0.01f, "it meets the waterline when it always did");
                float at = Delay(along, 3f, true) - Delay(along, 3f, false);
                most = Mathf.Max(most, at); least = Mathf.Min(least, at); straight = Mathf.Max(straight, at);
            }
            Assert.Greater((most - least) * speed, 0.5f * dial.x, "three metres out the front is not one line");
            Assert.Less(straight, 0.1f, "and the rhythm does not change: under a tenth of a second");
        }

        // ---- the openings in the beach's foam -------------------------------------------------------------------

        static Vector4 MatVector(string name)
        {
            var m = Regex.Match(Mat(), "\n    - " + name + ": \\{r: ([^,]+), g: ([^,]+), b: ([^,]+), a: ([^}]+)\\}\n");
            Assert.IsTrue(m.Success, name + " is not on the water material");
            float Part(int i) => float.Parse(m.Groups[i].Value, System.Globalization.CultureInfo.InvariantCulture);
            return new Vector4(Part(1), Part(2), Part(3), Part(4));
        }

        /// <summary>The twin of WashDrainField with its two scales; <paramref name="z"/> is its boil clock.</summary>
        static float DrainNoise(Vector4 patches, Vector4 detail, float x, float y, float z)
        {
            float bendX = EdgeNoise(x / detail.z, y / detail.z) - 0.5f, bendY = EdgeNoise(-y / detail.z, x / detail.z) - 0.5f;
            float c = 1f + Mathf.Sqrt(2f), n = Mathf.Sqrt(c * c + 1f);
            float Pair(float u, float v, float at, double row)
            {
                float zi = Mathf.Floor(at), f = at - zi;
                f *= f * (3f - 2f * f);
                Vector2 a = LobeShift(zi, row), b = LobeShift(zi + 1.0, row);
                return Mathf.Lerp(EdgeNoise(u + a.x, v + a.y), EdgeNoise(u + b.x, v + b.y), f);
            }
            return 0.5f * (Pair(x / detail.x + bendX * patches.w, y / detail.x + bendY * patches.w, z, 37.2)
                         + Pair((x * c + y) / n / detail.y - bendY * detail.w, (y * c - x) / n / detail.y + bendX * detail.w, z + 0.5f, 91.7));
        }

        /// <summary>The twin of raftKeep's openings away from a bank: 1 = open water, 0.5 = its rim, 0 = foam, at a place
        /// <paramref name="shoreX"/> metres out from the still line. <paramref name="shut"/> 0 = clamped at 0, as it was.</summary>
        static float RaftOpening(Vector4 rafts, float feather, float join, float shut, float x, float y, float shoreX, float drain)
        {
            if (shoreX <= join) return 0f;
            float qx = x / rafts.x, qy = y / rafts.x, r2 = Mathf.Sqrt(2f), r3 = Mathf.Sqrt(3f);
            float p = 0.4f * EdgeNoise(qx, qy) + 0.25f * EdgeNoise(0.5f * (qx + r2 * qy) / r3, 0.5f * (qy - r2 * qx) / r3) + 0.35f * drain;
            float afloat = Mathf.Clamp01((shoreX - join) / join), opened = rafts.z * afloat;
            p = Mathf.Clamp(0.5f + 3f * (p - 0.5f), -shut, 1f) + Mathf.Max(shut - afloat, 0f);
            return p < opened ? 1f : p < opened * (1f + 3f * feather / Mathf.Max(rafts.z, 1e-4f)) ? 0.5f : 0f;
        }

        /// <summary>
        /// The big hole at the left of the beach kept a ruler-straight top with square corners in every wave. The openings'
        /// pattern was clamped at 0, so its whole deep middle opened together where the openings begin, on one depth contour.
        /// </summary>
        [Test]
        public void AnOpeningInTheFoam_NeverEndsOnOneStraightLineAlongTheShore()
        {
            string src = Src();
            Vector4 rafts = MatVector("_SurfRafts"), patches = MatVector("_WashDrainPatches"), detail = MatVector("_WashDrainDetail");
            float join = MatVector("_SurfJoin").x, feather = MatVector("_SurfUndertone").z, bend = MatVector("_SurfEdgeBend").x;
            // The shader in hand: a pattern still clamped at 0 closes nothing toward the shore.
            bool cured = src.Contains("patches = clamp(0.5 + 3.0 * (patches - 0.5), -shut, 1.0) + max(shut - afloat, 0.0);");
            float shut = cured ? Mathf.Clamp01(bend / Mathf.Max(join, 1e-3f)) : 0f;
            const float cell = 1f / 32f;
            float ruled = 0f, longest = 0f, level = 0f;
            int onLine = 0, stillNear = 0;
            foreach (float line in new[] { -82.6f, -82.2f, -81.8f, -81.4f, -81f, -80.6f, 3.3f, 40.1f })   // the still line as the tide moves it
            foreach (float z in new[] { 0f, 133.2f, 137.4f })
            {
                float was = 0f, now = 0f;
                int from = -9, run = 0;                                       // the first open cell out from the join, column by column
                for (int c = 0; c < 1280; c++)                               // 40 m of dead straight shore
                {
                    float x = (c + 0.5f) * cell, first = join + 0.5f * cell;
                    float drain = DrainNoise(patches, detail, x, line - first, z);
                    bool open = RaftOpening(rafts, feather, join, 0f, x, line - first, first, drain) >= 1f;
                    was = open ? was + cell : 0f; ruled = Mathf.Max(ruled, was);
                    now = RaftOpening(rafts, feather, join, shut, x, line - first, first, drain) >= 1f ? now + cell : 0f;
                    longest = Mathf.Max(longest, now);
                    if (z == 0f)                                             // nor may the line only be moved further out
                    {
                        int k = 0, reach = Mathf.CeilToInt(bend / cell) + 1;
                        while (k < reach && RaftOpening(rafts, feather, join, shut, x, line - first - k * cell, first + k * cell, DrainNoise(patches, detail, x, line - first - k * cell, z)) < 1f) k++;
                        if (k < reach && Mathf.Abs(k - from) <= 1) run++;
                        else { from = k < reach ? k : -9; run = k < reach ? 1 : 0; }
                        level = Mathf.Max(level, run * cell);
                    }
                    if (open && c % 4 == 0)                                  // and the opening is moved in places, not taken away
                    {
                        onLine++;
                        for (float sx = first; sx < join + bend + cell; sx += cell)
                            if (RaftOpening(rafts, feather, join, shut, x, line - sx, sx, DrainNoise(patches, detail, x, line - sx, z)) >= 1f) { stillNear++; break; }
                    }
                    if (c % 8 == 0)
                        for (float sx = join + bend + 0.5f * cell; sx < 4f * join; sx += 5f * cell)
                        {
                            float d = DrainNoise(patches, detail, x, line - sx, z);
                            Assert.AreEqual(RaftOpening(rafts, feather, join, 0f, x, line - sx, sx, d), RaftOpening(rafts, feather, join, shut, x, line - sx, sx, d),
                                "past the edge bend's reach from the join every opening is what it was");
                        }
                }
            }
            Assert.Greater(ruled, 1.4f, "clamped at 0, a wide opening ends on one straight line");
            Assert.Less(longest, 0.4f, "no opening ends on the join's line for more than a dozen art pixels");
            Assert.Less(level, 0.5f * ruled, "and the straight line is broken, not moved further out");
            Assert.Greater(stillNear, onLine / 2, "most of those openings still begin within the edge bend's reach");

            StringAssert.Contains("float shut = saturate(_SurfEdgeBend.x / max(_SurfJoin.x, 1e-3));", src);
            int pattern = IndexOf(src, "+ 0.35 * drainField;"), closed = IndexOf(src, "+ max(shut - afloat, 0.0);");
            Assert.That(pattern < closed && closed < IndexOf(src, "float gaps = patches < opened ? 1.0"), "the pattern closes before it is cut");
        }

        // ---- the next crest's leading edge spares the old foam ----------------------------------------------------

        /// <summary>The twin of the raft block's end: x = the share kept of the foam already on the water, y = the crest's own
        /// share. <paramref name="gaps"/> is the opening there (<see cref="RaftOpening"/>), <paramref name="spare"/> the dial
        /// _SurfShoreLip.w: 0 = the crest's leading bites cut everything, 1 = the crest alone.</summary>
        static Vector2 LeadingBite(Vector4 rafts, float gaps, float lip, float behind, float drain, float afloat, float spare)
        {
            float crest = 1f;
            if (lip > 0f && behind < 0.5f * rafts.z && drain >= 1f - 0.5f * afloat)
            {
                spare = Mathf.Clamp01(spare);
                crest = 1f - spare * Mathf.Clamp01(rafts.w);
                gaps = Mathf.Max(gaps, 1f - spare);
            }
            return new Vector2(1f - gaps * Mathf.Clamp01(rafts.w), crest);
        }

        /// <summary>
        /// Once a beat, about a second before each breaker, the heart of the last wave's foam went out for a tenth of a second
        /// in a band one march step wide, ending on a ruled line, and came back under the new crest. The crest's leading edge
        /// takes small bites, and it took them from all the foam, before any of its own white was drawn.
        /// </summary>
        [Test]
        public void TheNextCrestsLeadingEdge_NeverPutsOutTheOldFoam_AndKeepsItsOwnBites()
        {
            string src = Src(), mat = Mat();
            Vector4 rafts = MatVector("_SurfRafts"), travel = MatVector("_SurfLipTravel");
            float width = MatValue(mat, "_SurfLipWidth"), thrown = MatValue(mat, "_SurfLipThrow"), floor = MatValue(mat, "_ShoreSlopeFloor");
            // The shader in hand: without the crest's own cut a bite is taken from everything, whatever the dial says.
            bool cured = src.Contains("lip *= crestKeep;") && src.Contains("gaps = max(gaps, 1.0 - spare);");
            float spare = cured ? MatVector("_SurfShoreLip").w : 0f, bite = Mathf.Clamp01(rafts.w);
            Assert.Greater(bite, 0.5f, "the bites are worth seeing");
            // The flat shore of the films: a five second beat, breaking inside 0.375 m of water, one march step across.
            const float beat = 5.06f, gravity = 9.81f, step = 2f, outer = 0.375f, breaking = 0.78f;
            float Smooth(float to, float v) { float s = Mathf.Clamp01(v / to); return s * s * (3f - 2f * s); }
            int bites = 0;
            foreach (float depth in new[] { 0.28f, 0.30f, 0.32f, 0.34f })
            for (float t = -1.6f; t < -0.6f; t += 1f / 60f)                  // seconds to the crest, at sixty frames a second
            {
                float pulse = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(2f * Mathf.PI * t / beat), 2.6f), throwM = breaking * depth * pulse * thrown;
                float age = WaterSurface.ShoreSurfLipAgeM(-t * Mathf.Sqrt(gravity * depth), throwM, depth, depth, outer, floor, 0f, step, 1f, 1f, travel);
                float behind = WaterSurface.ShoreSurfLipBehind01(age, throwM, width), lip = pulse * (1f - Smooth(width, Mathf.Abs(age - throwM)));
                for (float drain = 0f; drain <= 1.0001f; drain += 0.05f)
                    foreach (float gaps in new[] { 0f, 0.5f, 1f })           // whole foam, an opening's rim, an opening
                    {
                        Vector2 keep = LeadingBite(rafts, gaps, lip, behind, drain, 1f, spare), old = LeadingBite(rafts, gaps, lip, behind, drain, 1f, 0f);
                        Assert.AreEqual(1f - gaps * bite, keep.x, 1e-6f, $"the old foam (drain field {drain:F2}) goes out in {depth:F2} m of water "
                            + $"{-t:F2} s before the crest, under a crest of only {lip:F4}");
                        Assert.AreEqual(1f, old.y, "the dial at 0 leaves the crest to the shared cut");
                        if (gaps > 0f || old.x > 0.999f) continue;
                        bites++;
                        Assert.AreEqual(1f - bite, old.x, 1e-6f, "the dial at 0 is the shared cut as it was");
                        Assert.AreEqual(old.x * old.y, keep.x * keep.y, 1e-6f, "and the crest's own bite is as deep as it was");
                    }
            }
            Assert.Greater(bites, 50, "the leading edge does pass over the old foam here");

            int opening = IndexOf(src, "float gaps = patches < opened ? 1.0");
            int rule = IndexOf(src, "if (surfLip > 0.0 && surfShore > 0.0 && surfLipBehind < 0.5 * _SurfRafts.z && drainField >= 1.0 - 0.5 * afloat)");
            int dial = IndexOf(src, "float spare = saturate(_SurfShoreLip.w);");
            int own = IndexOf(src, "crestKeep = 1.0 - spare * saturate(_SurfRafts.w);");
            int shared = IndexOf(src, "gaps = max(gaps, 1.0 - spare);");
            int all = IndexOf(src, "raftKeep -= gaps * saturate(_SurfRafts.w);");
            int broken = IndexOf(src, "lip *= brokenCover;");
            int cut = IndexOf(src, "lip *= crestKeep;");
            int laid = IndexOf(src, "float3 lipFoam = FoamAgedColor(0.0, _SurfLipColor.rgb, _SurfAgeStrength, col.rgb);");
            int joined = IndexOf(src, "surfJoinLip = lip * _SurfLipColor.a");
            int deposit = IndexOf(src, "if (joinResidue || drainRim) wakeFoam *= raftKeep;");
            Assert.That(opening < rule && rule < dial && dial < own && own < shared && shared < all, "the bite is split before the openings are taken");
            Assert.That(all < broken && broken < cut && cut < laid && laid < joined && joined < deposit,
                "the crest is cut before it is laid, so the old foam fills its bites");
            Assert.AreEqual(1, Regex.Matches(src, @"\*= crestKeep;").Count, "nothing but the crest takes the bite");
        }

        // ---- the wash's edge and its lip stand in lobes ---------------------------------------------------------

        static Vector2 LobeShift(double x, double y)
        {
            double a = System.Math.Sin(x * 127.1 + y * 311.7) * 43758.5453, b = System.Math.Sin(x * 269.5 + y * 183.3) * 43758.5453;
            return new Vector2((float)(a - System.Math.Floor(a)), (float)(b - System.Math.Floor(b))) * 8f;
        }

        /// <summary>The twin of EvolvingField without a drift; <paramref name="z"/> is its boil clock.</summary>
        static float LobeField(float x, float y, float scale, float z)
        {
            float px = Mathf.Floor(x * scale * 32f) / 32f, py = Mathf.Floor(y * scale * 32f) / 32f;
            float Pair(float at, double row)
            {
                float zi = Mathf.Floor(at), f = at - zi;
                f *= f * (3f - 2f * f);
                Vector2 a = LobeShift(zi, row), b = LobeShift(zi + 1.0, row);
                return Mathf.Lerp(EdgeNoise(px + a.x, py + a.y), EdgeNoise(px + b.x, py + b.y), f);
            }
            return 0.5f * (Pair(z, 37.2) + Pair(z + 0.5f, 91.7));
        }

        /// <summary>The twin of WashLipLobes on a straight shore: x = metres of level the edge stands up, y = the lip's
        /// width over the line's.</summary>
        static Vector2 WashLobe(Vector4 dial, float along, float slope, float z)
        {
            float root = Mathf.Floor(along * 32f) / 32f;
            float body = Mathf.Clamp01(0.5f + 1.5f * (LobeField(root, 0f, 1f / Mathf.Max(dial.z, 0.1f), z)
                                                      + LobeField(root + 17.3f, 17.3f, 1f / Mathf.Max(dial.w, 0.1f), z) - 1f));
            return new Vector2(body * Mathf.Max(dial.y, 0f) * Mathf.Min(slope, 1f), Mathf.Clamp(1.5f * body - 0.3f, -0.05f, 1f) * dial.x);
        }

        [Test]
        public void TheWashLip_StandsInUnevenLobes_NeverOneRuledStripe()
        {
            var m = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            Vector4 dial = m.GetVector("_WashLipLobes");
            Assert.Greater(dial.x, 0f, "the base sea ships the lobes");
            float line = m.GetFloat("_WashLineWidth");
            const float slope = 0.135f;                                      // the beach in the picture that showed the stripes
            foreach (float z in new[] { 0f, 0.5f, 1f, 3.3f })
            {
                int gaps = 0, widest = 0, run = 0, longest = 0, edgeRun = 0, longestEdge = 0, lastWidth = -1, lastEdge = -1;
                float sum = 0f;
                const int columns = 3840;                                   // 120 m of dead straight shore
                for (int c = 0; c < columns; c++)
                {
                    Vector2 lobe = WashLobe(dial, c / 32f, slope, z);
                    int width = Mathf.FloorToInt(Mathf.Max(lobe.y, 0f) * line * 32f + 0.5f), edge = Mathf.FloorToInt(lobe.x / slope * 32f);
                    if (width == 0) gaps++;
                    widest = Mathf.Max(widest, width); sum += width;
                    run = width == lastWidth ? run + 1 : 1; longest = Mathf.Max(longest, run); lastWidth = width;
                    edgeRun = edge == lastEdge ? edgeRun + 1 : 1; longestEdge = Mathf.Max(longestEdge, edgeRun); lastEdge = edge;
                }
                float share = gaps / (float)columns;
                Assert.That(share, Is.InRange(0.05f, 0.35f), "the lip opens in places, at clock " + z);
                Assert.GreaterOrEqual(sum / columns, 2.5f, "and is not taken away");
                Assert.GreaterOrEqual(widest, 7, "a lobe's heart is broad");
                Assert.Less(longest, 128, "no four metres of one width");
                Assert.Less(longestEdge, 192, "the drawn edge never rests on one row for six metres");
            }
            Assert.AreEqual(0f, WashLobe(Vector4.zero, 3f, slope, 0f).x, "0 moves nothing");
        }

        [Test]
        public void TheWashLip_StartsWhereTheFilmShows_AndTheFoamInsideTheEdgeKeepsTheSandsClock()
        {
            var m = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            float cut = m.GetFloat("_ShoreWetFilmCut");
            float inset = 0.5f - Mathf.Sin(Mathf.Asin(1f - 2f * Mathf.Clamp01(cut)) / 3f);   // in film widths
            Assert.AreEqual(cut, inset * inset * (3f - 2f * inset), 1e-4f, "the lip starts on the film's own cut: no bare strip between");
            Assert.Less(inset, 0.5f, "which is nearer the sand than the old start");
            string src = Src();
            StringAssert.Contains("_WashLipLobes (\"Wash lip in lobes: x widest lobe over the line width (0 off), y edge stands up m, z broad lobe m, w small lobe m\", Vector) = (0,0,0,0)", src);
            StringAssert.Contains("* (0.5 - sin(asin(1.0 - 2.0 * saturate(_ShoreWetFilmCut)) / 3.0)));", src);
            StringAssert.Contains("if (_WashLipLobes.x > 0.0 && surfShoreX > 0.0) leftFoamSweptS = leftFoamAgeS;", src);
            StringAssert.Contains("if (_WashLipLobes.x > 0.0) washLipWidth *= washLobe.y;", src);
            int lerped = IndexOf(src, "edgeSwash = lerp(edgeSwash, boreEdgeShift, boreEdgeBlend);");
            Assert.Greater(IndexOf(src, "edgeSwash += min(washLobe.x, max(saturate(_SwashMaxEdgeShift) - edgeSwash, 0.0)) * seaReach;"), lerped,
                "the lobe is added to the finished edge and stays under the swash's own cap");
        }

        /// <summary>The metres over which the sand's cut reaches out from the still line at a place along a straight shore:
        /// the wash's own lobe there (WashLobe, the twin of WashLipLobes) through WaterSurface.ShoreSurfLipStandM.</summary>
        static float LipStandM(Vector4 bend, Vector4 lobes, float slopeFloor, float along, float slope, float behind, float z)
            => lobes.x <= 0f ? 0f
             : WaterSurface.ShoreSurfLipStandM(bend.x, WashLobe(lobes, along, slope, z).y / lobes.x, slope, slopeFloor, behind);

        [Test]
        public void TheIncomingBreakersWhite_NeverEndsOnTheStillLineAsOneRuledLine_AndTheJoinStaysWhole()
        {
            var m = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            Vector4 bend = m.GetVector("_SurfEdgeBend"), lobes = m.GetVector("_WashLipLobes"), drain = m.GetVector("_SurfLipDrain"),
                    tones = m.GetVector("_SurfLipTones");
            float floor = m.GetFloat("_ShoreSlopeFloor");
            string src = Src();
            // The arithmetic below is the shader's only where the shader has it. Without it the reach is 0, the cut starts on the
            // still line, and the first check fails with every column of the shore on one line, as the picture showed.
            bool reaches = src.Contains("lipStandM = 2.0 * _SurfEdgeBend.x * lipStand01 * (1.5 - surfLipBehind);")
                        && src.Contains("release = max(lipOnly ? release : 0.0, stand);");
            const float slope = 0.135f, cell = 1f / 32f;                     // the beach in the picture
            const int columns = 3840;                                        // 120 m of dead straight shore
            foreach (float behind in new[] { 0.25f, 0.35f, 0.5f })           // the front on the line, and running up over it
                foreach (float z in new[] { 0f, 0.5f, 3.3f })
                {
                    int onLine = 0, run = 0, longest = 0, level = -9;
                    float sum = 0f;
                    for (int c = 0; c < columns; c++)
                    {
                        float along = c * cell, stand = reaches ? LipStandM(bend, lobes, floor, along, slope, behind, z) : 0f;
                        Assert.That(stand, Is.InRange(0f, 3f * bend.x), "metres of reach");
                        Assert.LessOrEqual(Mathf.Abs(stand - (reaches ? LipStandM(bend, lobes, floor, along, slope, behind, z + 0.1f / 60f) : 0f)), cell,
                            "a sixtieth of a second moves it less than one art pixel");
                        // Walk out from the sand to the first cell of solid white.
                        int white = 0;
                        for (; white < 64; white++)
                        {
                            float x = (white + 0.5f) * cell;
                            float field = 0.5f * (EdgeNoise(along / 0.36f, x / 0.36f) + EdgeNoise(along / 0.17f + 9f, x / 0.17f + 9f));
                            float release = WaterSurface.ShoreSurfLipRelease01(x * slope, false, x, 0.75f, 0f, 0.3f, stand);
                            if (release <= 0f || WaterSurface.ShoreSurfSandLip01(1f, 1f, field, behind, 0f, drain, tones, release, release * release) >= 1f) break;
                        }
                        if (white <= 1) onLine++;                            // within two art pixels of the still line
                        run = Mathf.Abs(white - level) <= 1 ? run + 1 : 1; if (run == 1) level = white;
                        longest = Mathf.Max(longest, run); sum += white * cell;
                    }
                    Assert.Less(onLine / (float)columns, 0.3f, "the white ends on the still line itself over most of the shore: a ruled line");
                    Assert.Less(longest * cell, 2.5f, "and it never keeps one level for two and a half metres, there or further out");
                    Assert.That(sum / columns, Is.InRange(0.05f, 0.4f), "metres: it hangs back a little, it does not leave the beach");
                }
            Assert.AreEqual(1f, WaterSurface.ShoreSurfLipRelease01(0f, false, 0f, 0.75f, 0f, 0.3f, 0.6f), "the sand's cut is whole at the still line");
            Assert.AreEqual(1f, WaterSurface.ShoreSurfLipRelease01(1e-4f, false, 0.001f, 0.75f, 0f, 0.3f, 0.6f), 1e-4f,
                "and the same just seaward of it: no gap and no step");
            Assert.AreEqual(0f, WaterSurface.ShoreSurfLipRelease01(0.08f, false, 0.6f, 0.75f, 0f, 0.3f, 0.6f),
                "beyond its reach the incoming breaker keeps its full lip");
            Assert.AreEqual(0.25f, WaterSurface.ShoreSurfLipRelease01(0.1f, true, 0.375f, 0.75f, 0.15f, 0.3f, 0.2f), 1e-6f,
                "the last carry goes on past the reach as it did: the larger of the two");
            // Where the reach is half spent the bare cut is already a quarter: patches of thin tone, no dark spots behind the edge.
            Assert.AreEqual(0.27f, WaterSurface.ShoreSurfSandLip01(1f, 1f, 0.2f, 0.5f, 0f, drain, tones, 0.5f, 0.25f), 1e-6f);
            Assert.AreEqual(0f, WaterSurface.ShoreSurfSandLip01(1f, 1f, 0.2f, 0.5f, 0f, drain, tones, 0.5f), "the last carry still drains to bare sand");
            Assert.AreEqual(0f, LipStandM(Vector4.zero, lobes, floor, 3f, slope, 0.3f, 0f), "either dial at 0 is off");
            Assert.AreEqual(0f, LipStandM(bend, Vector4.zero, floor, 3f, slope, 0.3f, 0f), "either dial at 0 is off");
            float beach = WaterSurface.ShoreSurfLipStandM(bend.x, 0f, floor, floor, 0.3f);
            Assert.Less(WaterSurface.ShoreSurfLipStandM(bend.x, 0f, floor / 3f, floor, 0.3f), 0.34f * beach, "a flat shore's metres are short");
            Assert.Less(WaterSurface.ShoreSurfLipStandM(bend.x, 0f, floor * 3f, floor, 0.3f), 0.34f * beach, "a steep shore's break is narrow and keeps its white");

            int none = IndexOf(src, "float lipStand01 = 0.0;");
            int lobe = IndexOf(src, "washLobe = WashLipLobes(worldXY + warp, groundFrame, depth, t);");
            int dial = IndexOf(src, "if (_SurfEdgeBend.x > 0.0)\n                        {\n                            float steep = groundFrame.z / max(saturate(_ShoreSlopeFloor), 1e-3);");
            int share = IndexOf(src, "lipStand01 = (1.0 - saturate(washLobe.y / _WashLipLobes.x)) * min(steep, 1.0 / max(steep, 1e-3));");
            int strip = IndexOf(src, "if (lipStand01 > 0.0) surfLip *= saturate(1.0 - 1.5 * lipStand01 * washBeach);");
            int off = IndexOf(src, "float lipStandM = 0.0;\n                    if (lipStand01 > 0.0 && depth > 0.0 ");
            int reach = IndexOf(src, "lipStandM = 2.0 * _SurfEdgeBend.x * lipStand01 * (1.5 - surfLipBehind);");
            int gate = IndexOf(src, "|| surfShoreX < lipStandM))");
            int only = IndexOf(src, "if (lipStandM > 0.0 && surfShoreX < lipStandM)");
            int larger = IndexOf(src, "release = max(lipOnly ? release : 0.0, stand);");
            int bare = IndexOf(src, "bareShare = max(lipOnly ? bareShare : 0.0, stand * stand);");
            int tone = IndexOf(src, "float sandTone = release < 1.0 && drainSample >= release ? 1.0");
            int notch = IndexOf(src, ": drainSample < bareShare * cut ? 0.0");
            Assert.That(none < lobe && lobe < dial && dial < share && share < strip && strip < off && off < reach && reach < gate && gate < only
                && only < larger && larger < bare && bare < tone && tone < notch);
            Assert.AreEqual(1, Regex.Matches(src, @"\bWashLipLobes\(worldXY").Count, "the lobes are read once: no new noise");
        }

        [Test]
        public void ASmallCrestOnASteepShore_LaysNoLooseLumps_AndGentleShoresKeepTheirs()
        {
            Vector4 dial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(MatPath).GetVector("_SurfWeakCrest");
            const float spilling = 0.5f, plunging = 3.3f;                    // Battjes' limits, as the breaker's own
            float Step(float a, float b, float v) { float s = Mathf.Clamp01((v - a) / (b - a)); return s * s * (3f - 2f * s); }
            float Plunge(float xi)
            {
                float half = (plunging - spilling) * 0.05f;
                return Mathf.Clamp01(Step(spilling - half, spilling + half, xi) * (1f - Step(plunging - half, plunging + half, xi)));
            }
            float Kept(Vector4 d, float crest, float xi) => d.y > 0f && xi > 0.5f * (spilling + plunging)
                ? Mathf.Lerp(1f, Step(Mathf.Min(d.x, d.y - 1e-3f), d.y, crest), 1f - Plunge(xi)) : 1f;
            for (float crest = 0.3f; crest <= 1.001f; crest += 0.01f)
            {
                float steep = Kept(dial, crest, 4.1f);                       // the winter beach
                if (crest <= 0.5f) Assert.AreEqual(0f, steep, "a crest of " + crest + " could only draw loose pieces there");
                if (crest >= dial.y) Assert.AreEqual(1f, steep, 1e-6f, "a whole crest lays its whole sheet");
                foreach (float xi in new[] { 0.1f, 0.3f, 0.45f, 1f, 1.8f })
                    Assert.AreEqual(1f, Kept(dial, crest, xi), "a gentle or a lip-throwing beach keeps every crest, xi " + xi);
                Assert.AreEqual(1f, Kept(Vector4.zero, crest, 4.1f), "0 is off");
            }
            string src = Src();
            int cut = IndexOf(src, "surfCoverShore = smoothstep(thr - soft, thr + soft,");
            int kept = IndexOf(src, "if (_SurfWeakCrest.y > 0.0 && depth > 0.0 && surfXi > 0.5 * (max(_BreakerAnatomy.z, 0.0) + _BreakerAnatomy.w))");
            Assert.Greater(kept, cut, "after the cut: the sheet goes as one, never in pieces");
            StringAssert.Contains("surfCrest = sheetBirth;", src);
            StringAssert.Contains("surfShore * boreBeat * (1.0 - SurfPlunging01(surfXi)));", src);
        }

        // ---- a tear in a whole crest is one thin tone ------------------------------------------------------------

        /// <summary>The lip's tone where its crest is whole, as the shader draws it: the churn's two tears, the shore's tone
        /// ladder, the one thin tone (_SurfShoreLip.z, here <paramref name="belowBank"/>), then the crest's floor off a bank.</summary>
        static float TornLip(Material m, float belowBank, float churn, float bank)
        {
            float even = m.GetFloat("_WashSurfEven"), thr = m.GetFloat("_SurfThreshold"), soft = m.GetFloat("_SurfThresholdSoft");
            float cut = m.GetFloat("_ShoreFoamCut"), edge = m.GetFloat("_ShoreFoamEdgeTone"), thin = m.GetVector("_SurfLipTones").w;
            float lip = WaterSurface.ShoreSurfLipTear01(churn, even, 0f, thr, soft)
                      * WaterSurface.ShoreSurfLipTear01(churn, even, m.GetVector("_SurfShoreLip").y, thr, soft);
            lip = WaterSurface.ShoreToneDrain01(lip, m.GetFloat("_ShoreFoamTones"), cut, m.GetFloat("_ShoreFoamEdgeCut"), edge,
                m.GetFloat("_WashLeftFoamDrainTones"), m.GetVector("_WashLeftFoamDrainCuts"), m.GetVector("_WashLeftFoamDrainLevels"));
            if (belowBank > 0f && bank < belowBank && lip < edge) lip = Mathf.Min(edge, thin);
            return bank <= 0f ? WaterSurface.ShoreCrestUnderlay(lip, 1f, cut, 1f, m.GetVector("_SurfContrast").w, thin) : lip;
        }

        [Test]
        public void ATornCrestOnAPlainBeach_HasNoDarkSpots_AndItsTearsAreOneFlatTone()
        {
            var m = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            Vector4 bankDial = m.GetVector("_SurfBank");
            float below = m.GetVector("_SurfShoreLip").z, edge = m.GetFloat("_ShoreFoamEdgeTone"), thin = m.GetVector("_SurfLipTones").w;
            int traces = 0, spots = 0;
            // the water four metres out from the beach's last metre, in the pictures that showed the spots
            for (float out4 = 0.38f; out4 <= 0.4801f; out4 += 0.01f)
            {
                float bank = WaterSurface.ShoreSurfBank01(0f, -out4, -out4, Vector2.up, 1f, bankDial);
                Assert.Less(bank, 0.3f, "a plain beach is no bank");
                if (bank > 0f) traces++;
                for (float churn = 0f; churn <= 1.0001f; churn += 0.005f)
                {
                    float was = TornLip(m, 0f, churn, bank), now = TornLip(m, below, churn, bank);
                    if (was < 0.01f) spots++;
                    Assert.That(now == 1f || now == edge || now == thin, "the front is white, edge or thin, never a ring of tones round bare water: "
                        + now + " at churn " + churn + ", bank " + bank);
                    if (was >= edge) Assert.AreEqual(was, now, "the white and its edge keep their shape");
                }
            }
            Assert.Greater(traces, 5, "the last metre of water reads a trace of a bank, and that takes the crest's own floor away");
            Assert.Greater(spots, 0, "without the rule its tears go to bare water");
            Assert.LessOrEqual(below, 0.5f, "a real bank keeps its tears, as it does for the crest's other cuts");
            for (float churn = 0f; churn <= 1.0001f; churn += 0.05f)
                Assert.AreEqual(TornLip(m, 0f, churn, 0.5f), TornLip(m, below, churn, 0.5f), "a real bank");
            // On the sand the lip's drain still opens the tear's tone, in one hard step: the thin tone or bare sand.
            int opened = 0;
            for (float field = 0f; field <= 1.0001f; field += 0.02f)
            {
                float sand = WaterSurface.ShoreSurfSandLip01(TornLip(m, below, 0f, 0.14f), 1f, field, 0.5f, 0f,
                    m.GetVector("_SurfLipDrain"), m.GetVector("_SurfLipTones"), 1f);
                Assert.That(sand == 0f || sand == thin, "a torn place on the sand is the thin tone or bare sand: " + sand + " at field " + field);
                if (sand == 0f) opened++;
            }
            Assert.That(opened, Is.InRange(5, 45), "the sand's own openings stay");

            string src = Src();
            int ladder = IndexOf(src, "if (washThin > 0.001) lip = WashSurfTone(lip, strength, strength);");
            int rule = IndexOf(src, "if (_SurfShoreLip.z > 0.0 && surfShore > 0.0 && surfBank < _SurfShoreLip.z && _SurfLipTones.y > 0.0");
            int white = IndexOf(src, "float whiteCut = lerp(saturate(_SurfLipTones.x), saturate(_SurfLipTones.y), surfLipTrail);");
            int drain = IndexOf(src, "if (_SurfLipDrain.x > 0.0 && lip > 0.0 && shoreSurf > 0.0");
            int broken = IndexOf(src, "lip *= brokenCover;");
            Assert.That(ladder < rule && rule < white && white < drain && drain < broken, "after the ladder, before every cut that opens the crest");
            StringAssert.Contains("&& washLip > 0.0 && washLip >= _ShoreFoamCut && lip < strength * saturate(_ShoreFoamEdgeTone))\n"
                + "                        lip = strength * min(saturate(_ShoreFoamEdgeTone), saturate(_SurfLipTones.w));", src);
        }

        [Test]
        public void TheBaseSea_ShipsTheBeachSurf()
        {
            string mat = Mat();
            StringAssert.Contains("\n    - _SurfShoreLook: 1\n", mat);
            StringAssert.Contains("\n    - _WashHighWater: {r: 0.8, g: 0.34, b: 0.98, a: 0.48}\n", mat,
                "vary the retained high-water foam and keep short white sections of the wash line");
            StringAssert.Contains("\n    - _SurfBankTaper: {r: 0.41, g: 0.85, b: 2.6, a: 0.08}\n", mat,
                "break the bank lip, keep a remnant over the ridge and narrow the wash at turns");
            StringAssert.Contains("\n    - _SurfBank: {r: 4, g: 0.46, b: 0.38, a: 0.36}\n", mat,
                "open the lip and retained foam over shallow bars and restore the full crest as the tide rises");
            StringAssert.Contains("\n    - _WashBend: {r: 0.5, g: 0.18, b: 0.38, a: 0.16}\n", mat,
                "trim the wash at sharp bends while keeping straight stretches at full strength");
            StringAssert.Contains("\n    - _SurfJoin: {r: 0.75, g: 0.83, b: 0.6, a: 0.78}\n", mat,
                "meet the sand lip at the still line and break up the seam with older foam while keeping the crest bright");
            StringAssert.Contains("\n    - _SurfOverlap: {r: 1.58, g: 0.24, b: 0.6, a: 0.57}\n", mat,
                "interrupt the lip's straight back and close the dark channel over fresh deposits");
            StringAssert.Contains("\n    - _SurfArrivalCover: 0.1\n", mat,
                "a faint floor under the incoming sheet: the 12-20 look found 0.47 laid a solid mid-tide band");
            StringAssert.Contains("\n    - _SurfUndertone: {r: 0.37, g: 0.16, b: 0.075, a: 0.32}\n", mat);
            StringAssert.Contains("\n    - _SurfContrast: {r: 0.46, g: 0.79, b: 0.73, a: 1}\n", mat,
                "separate the bright crest from the older wash without opening holes in the deposit");
            StringAssert.Contains("\n    - _SurfShoreAge: {r: 1, g: 0.3, b: 0.9, a: 1.5}\n", mat,
                "give the fresh sheet a one-second window to keep the spring-low breaker visible before it drains");
            StringAssert.Contains("\n    - _WashLeftFoamForm: {r: 1, g: 2, b: 8, a: 0.5}\n", mat);
            StringAssert.Contains("\n    - _WashDrainPatches: {r: 1.48, g: 1, b: 0.74, a: 0.88}\n", mat,
                "drain through connected gaps on water and freeze separate remnants per crest on sand");
            StringAssert.Contains("\n    - _WashDrainDetail: {r: 0.36, g: 0.165, b: 0.14, a: 0.85}\n", mat,
                "split large rounded openings into smaller irregular gaps on sand and water");
            StringAssert.Contains("\n    - _SurfShoreLip: {r: 0.12, g: 0.6, b: 0.5, a: 1}\n", mat,
                "a narrower, torn lip: the 12-20 look asked for roughly half the solid mid-tide foam and a rough seaward edge");
            StringAssert.Contains("\n    - _SurfShoreOpen: {r: 0.06, g: 0.3, b: 0.5, a: 0.5}\n", mat,
                "wider openings (12-20 sweep) stopped the swept front tracking the bore at site 2; these stay");
            StringAssert.Contains("\n    - _SurfLipDrain: {r: 0.07, g: 0.76, b: 0.18, a: 0.52}\n", mat,
                "break the projected sand lip into fading patches below the brightness of the incoming crest");
            StringAssert.Contains("\n    - _SurfLipTones: {r: 0.27, g: 1, b: 0.14, a: 0.27}\n", mat,
                "keep the incoming lip full width and let the water show through its back");
            StringAssert.Contains("\n    - _SurfLipTravel: {r: 1, g: 0.36, b: 0.68, a: 0.85}\n", mat,
                "start whitening offshore and keep the lip full as it crosses the shallows");
            StringAssert.Contains("\n    - _SurfShoreResidue: {r: 0.65, g: 3, b: 1, a: 0.85}\n", mat);
        }
    }
}
