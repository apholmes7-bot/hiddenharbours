using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Art;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The joined water's second look pass, pinned where it was judged.</b> Two picture judges held the
    /// joined beach, harbour and open-sea water back for: cast shadows too faint on still water and on the
    /// harbour, a rough sea that did not read rough, an empty breeze, a solid mid-tide breaker and lifeless
    /// sheltered water. Each answer is a tunable on the shipped water material or the shadow profile; these
    /// checks keep a later edit from quietly walking one back. They pin the direction of the judgment, not
    /// the owner's exact numbers: he may still tune inside these bounds.
    /// </summary>
    public class WaterJoinedLookTests
    {
        const string WaterMat = "Assets/_Project/Art/Materials/Water.mat";
        const string ShadowProfile = "Assets/_Project/Resources/SpriteShadowProfile.asset";

        static Material Water()
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(WaterMat);
            Assert.IsNotNull(m, WaterMat + " is missing");
            return m;
        }

        [Test]
        public void StillWater_KeepsMostOfItsCastShade()
        {
            var m = Water();
            // 0.56 / 3 took the tree shadows on the ponds nearly away under a breeze sky.
            Assert.LessOrEqual(m.GetFloat("_PondShadowRelief"), 0.2f, "still water lifts no more than a fifth of a cast shade");
            Assert.LessOrEqual(m.GetFloat("_PondShadowWeather"), 1.5f, "a clear breeze sky does not thin the pond shade");
        }

        [Test]
        public void AShadowOnWater_KeepsItsStrengthOnTheBrighterHarbour()
        {
            var p = AssetDatabase.LoadAssetAtPath<SpriteShadowProfile>(ShadowProfile);
            Assert.IsNotNull(p, ShadowProfile + " is missing");
            // 0.7 left the pilings' shade at ~9% on the lighter sheltered water (main's darker water read ~12%).
            Assert.GreaterOrEqual(p.WaterAlpha, 0.8f, "the harbour's cast shade stays as readable as it was");
            Assert.Less(p.WaterAlpha, 1f, "a shadow on water is still fainter than one on ground");
        }

        [Test]
        public void ARoughSea_BreaksIntoManyCapsAndShortLanes()
        {
            var m = Water();
            Vector4 cap = m.GetVector("_CapCrest");
            // (1, 0.7, 0.38, 1) left a rough sea with a few long ribbons and broad empty water between.
            Assert.AreEqual(1f, cap.x, 1e-4f, "the crest caps keep their full share");
            Assert.LessOrEqual(cap.y, 0.5f, "caps start on lower crests, so more of them break across the frame");
            Vector4 lane = m.GetVector("_StormLaneVary");
            Assert.LessOrEqual(lane.w, 0.3f, "most storm lanes are kept: broken groups everywhere, not a few strips");
            Vector4 form = m.GetVector("_StormFoamLaneForm");
            Assert.LessOrEqual(form.z, 0.5f, "the lanes break into more separate pieces");
            Assert.LessOrEqual(form.w, 2.5f, "the lanes rise with roughness sooner than its cube");
        }

        [Test]
        public void ABreeze_ShowsWindTextureWithoutTheDotGridOrBroadBands()
        {
            var m = Water();
            // 0.12 in patches above 0.5 left the harbour mouth and the open sea empty in a breeze.
            Assert.GreaterOrEqual(m.GetFloat("_RippleStrength"), 0.35f, "small directional ripples read in a breeze");
            Assert.Zero(m.GetFloat("_RippleDitherWin"));
            Vector4 breakup = m.GetVector("_SurfaceBreak");
            Assert.AreEqual(1f, breakup.x, "blend the last Bayer dots at depth transitions");
            Assert.Greater(breakup.y * breakup.z, 1f, "warp the overlapping ripple trains");
            Assert.AreEqual(1f, breakup.w, "carry moon facets through the solid centre");
            Vector4 patch = m.GetVector("_RipplePatch");
            Assert.LessOrEqual(patch.z, 0.4f, "the ripples gather in more, irregular groups");
            Assert.AreEqual(0f, m.GetFloat("_EnvelopeBandDitherWin"), 1e-6f, "the band edges carry no regular dot grid");
            Assert.LessOrEqual(m.GetFloat("_CloudStrength"), 0.2f, "the broad diagonal cloud shading stays faint");
            Assert.GreaterOrEqual(m.GetVector("_SunGlintSea").x, 0.5f, "sun glints wait for a real chop, so a breeze is not glitter");
        }

        [Test]
        public void TheMidTideBreaker_IsTornNotASolidBand()
        {
            var m = Water();
            // A 0.47 arrival floor, a wide untorn lip and a long older share laid a near-solid white band. The
            // openings (_SurfShoreOpen) stay as they were: opened at the front, behind the lip or in the oldest
            // sheet, the swept front stops tracking the bore (SurfSequence_FrontTracksBorePhase, site 2).
            Assert.LessOrEqual(m.GetFloat("_SurfArrivalCover"), 0.2f, "incoming foam is not floored to a solid tone");
            Vector4 fade = m.GetVector("_WashSandFade");
            Assert.That(fade.y, Is.InRange(0.5f, 1f), "fade excess sand light without overshooting the sea");
            Assert.Greater(fade.z, 0f);
            Assert.Greater(fade.w, 0f);
            Assert.Greater(fade.x - fade.w * 0.5f, 0f, "leave the very shallow rim intact");
            Assert.Less(fade.x + fade.w * 0.5f, 1f, "all patches fade before the depth limit");
            Vector4 rafts = m.GetVector("_SurfRafts");
            Assert.That(rafts.x, Is.InRange(1f, 2f), "break the broad foam within a couple of metres");
            Assert.That(rafts.z, Is.InRange(0.1f, 0.25f));
            Assert.That(rafts.w, Is.InRange(0.7f, 0.9f), "leave a trace of the travelling front through the gaps");
            Vector4 lip = m.GetVector("_SurfShoreLip");
            Assert.LessOrEqual(lip.x, 0.15f, "a narrower lip");
            Assert.GreaterOrEqual(lip.y, 0.4f, "the lip is torn, so the seaward edge reads rough");
            Assert.LessOrEqual(m.GetVector("_SurfShoreAge").y, 0.35f, "the older sheet keeps less of the fresh tone");
        }

        static float Fr(float v) => v - Mathf.Floor(v);
        static float LapHash(float x, float y)
        {
            float a = Fr(x * 0.1031f), b = Fr(y * 0.1031f), c = a;
            float d = a * (b + 33.33f) + b * (c + 33.33f) + c * (a + 33.33f);
            return Fr((a + d + b + d) * (c + d));
        }
        static float LapNoise(float x, float y)
        {
            float ix = Mathf.Floor(x), iy = Mathf.Floor(y), fx = x - ix, fy = y - iy;
            fx *= fx * (3f - 2f * fx); fy *= fy * (3f - 2f * fy);
            return Mathf.Lerp(Mathf.Lerp(LapHash(ix, iy), LapHash(ix + 1f, iy), fx),
                              Mathf.Lerp(LapHash(ix, iy + 1f), LapHash(ix + 1f, iy + 1f), fx), fy);
        }

        /// <summary>The twin of the envelope tones' lap (_EnvelopeEdgeLap), in value.</summary>
        static float EdgeLap(Vector4 dial, float x, float y) => dial.x <= 0f ? 0f : dial.x * (Mathf.Lerp(
            LapNoise(x / dial.y + 41.3f, y / dial.z + 7.7f),
            LapNoise(x / (dial.y * 0.37f) + 11.9f, y / (dial.z * 0.45f) + 23.1f), Mathf.Clamp01(dial.w)) - 0.5f);

        [Test]
        public void ACalmSeasTones_LapIntoEachOther_NeverOneCleanCurve()
        {
            Vector4 lap = Water().GetVector("_EnvelopeEdgeLap");
            float bands = Water().GetFloat("_EnvelopeBands") - 1f;
            // The slope measured in the calm view that showed the fault: one tone in about nine metres.
            int Jumps(Vector4 dial)
            {
                int jumps = 0; float before = -1f;
                for (int row = 0; row < 360; row++)
                {
                    float edge = -1f;
                    for (int c = 0; c < 640 && edge < 0f; c++)
                    {
                        float x = c / 32f, y = row / 32f, v = 0.5f + 0.0185f * (0.75f * x + 0.66f * y - 9f) + EdgeLap(dial, x, y);
                        if (Mathf.Floor(v * bands + 0.5f) > 0.5f * bands) edge = c;
                    }
                    if (before >= 0f && edge >= 0f && Mathf.Abs(edge - before) >= 4f) jumps++;
                    before = edge;
                }
                return jumps;
            }
            Assert.AreEqual(0, Jumps(Vector4.zero), "without the lap the edge is one clean line");
            Assert.Greater(Jumps(lap), 36, "the edge steps by ripple-wide pieces");
            Assert.LessOrEqual(lap.x, 1f / bands, "a lap never reaches past the next tone's heart");
            string shader = System.IO.File.ReadAllText("Assets/_Project/Art/Shaders/HiddenHarboursWater.shader");
            StringAssert.Contains("float lapBroad = FoamValueNoise(lapAt / lapCell + float2(41.3, 7.7));", shader);
            StringAssert.Contains("float lapFine  = FoamValueNoise(lapAt / (lapCell * float2(0.37, 0.45)) + float2(11.9, 23.1));", shader);
            StringAssert.Contains("vN = saturate(vN + _EnvelopeEdgeLap.x * swellKeep * seaReach", shader);
            StringAssert.Contains("* (lerp(lapBroad, lapFine, saturate(_EnvelopeEdgeLap.w)) - 0.5));", shader);
        }

        // The owner, 01-01: the dory's bow wake stood "way wider than its hull". It was a blunt curve ahead of her stem.
        [Test]
        public void SlowBow_StartsAtTheStemAndKeepsToHerSide()
        {
            Vector4 bow = Water().GetVector("_SlowBow"), broad = Water().GetVector("_SlowBowBreak");
            foreach (string hull in new[] { "Dory", "Punt", "OysterSkiff", "Console", "CapeIslander" })
            {
                Vector2 halves = Halves(hull);
                float halfBeam = halves.x, halfLength = halves.y;
                float Side(float aft)   // her own half-width there
                {
                    float fore = Mathf.Clamp01(aft / halfLength);
                    return halfBeam * fore * (2f - fore);
                }
                float Crest(float aft)   // the middle of the crest, across from her centreline
                {
                    float fore = Mathf.Clamp01(aft / halfLength), slope = 2f * halfBeam * (1f - fore) / halfLength + bow.x;
                    return Side(aft) + bow.x * aft + Mathf.Max(broad.x * Size(hull), bow.z) * Mathf.Sqrt(1f + slope * slope);
                }
                Assert.Less(Crest(0f), 0.5f * halfBeam, hull + ": at the stem the crest is at the stem");
                for (float aft = 0f; aft <= halfLength; aft += 0.1f)
                {
                    Assert.Greater(Crest(aft), Side(aft), hull + ": outside her side, " + aft + " m aft");
                    Assert.Less(Crest(aft) - Side(aft), 0.65f * halfBeam, hull + ": never far from her side, " + aft + " m aft");
                }
            }
            string shader = System.IO.File.ReadAllText("Assets/_Project/Art/Shaders/HiddenHarboursWater.shader");
            StringAssert.Contains("float sideAt = halfBeam * fore * (2.0 - fore) + bow.x * max(aft, 0.0);", shader);
            StringAssert.Contains("float arm = (span - sideAt) * rsqrt(1.0 + sideSlope * sideSlope);", shader);
            StringAssert.Contains("* saturate(1.0 + aft / width);", shader, "nothing ahead of the stem");
            // Two shoulders, never an arc drawn across her path.
            StringAssert.Contains("float shoulder = smoothstep(0.0, width, span);", shader);
            StringAssert.Contains("ripple = max(ripple, hull.y * trail * ridge * shoulder);", shader);
        }

        // Her half-beam and half-length on the water, metres.
        static Vector2 Halves(string hull)
        {
            var o = new SerializedObject(AssetDatabase.LoadMainAssetAtPath("Assets/_Project/Data/Boats/HullMeshes/" + hull + "IsoHullMesh.asset"));
            return new Vector2(o.FindProperty("WatertightHalfBeamMeters").floatValue, o.FindProperty("WakeSternOffsetMeters").floatValue);
        }

        // Her size as the shader takes it: the root of half-beam x half-length on the drawn plane.
        static float Size(string hull)
        {
            var o = new SerializedObject(AssetDatabase.LoadMainAssetAtPath("Assets/_Project/Data/Boats/HullMeshes/" + hull + "IsoHullMesh.asset"));
            Vector2 halves = Halves(hull);
            return Mathf.Sqrt(halves.x * halves.y * Mathf.Sin(o.FindProperty("ElevationDeg").floatValue * Mathf.Deg2Rad));
        }

        [Test]
        public void SlowBow_IsBroadEnoughToBreak_OnEveryHull()
        {
            Vector4 bow = Water().GetVector("_SlowBow"), broad = Water().GetVector("_SlowBowBreak");
            Assert.Greater(broad.x, 0f);
            float Thin(float across) => 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Abs(across) / bow.z));
            float Ridge(float across, float size)
            {
                float off = across / Mathf.Max(broad.x * size, bow.z);
                float full = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(broad.y, broad.z, size));
                return Mathf.Lerp(Thin(across), broad.w * Mathf.Clamp01(1f - off * off), full);
            }
            // How broad the crest is, in art pixels, where strong lace can still light it.
            float Breadth(float size)
            {
                int lit = 0;
                for (int i = -1000; i <= 1000; i++) if (Ridge(i * 0.001f, size) * 0.75f >= 0.46f) lit++;
                return lit * 0.001f * 32f;
            }
            foreach (string hull in new[] { "Dory", "Punt", "OysterSkiff", "Console", "CapeIslander" })
                Assert.GreaterOrEqual(Breadth(Size(hull)), 6f, hull + ": broader than one piece of the lace, so it breaks both ways and is no pencil line");
            string shader = System.IO.File.ReadAllText("Assets/_Project/Art/Shaders/HiddenHarboursWater.shader");
            StringAssert.Contains("float off = (arm - broad) / broad;", shader);
            StringAssert.Contains("ridge = lerp(ridge, hhSlowBowBreak.w * saturate(1.0 - off * off),", shader);
            StringAssert.Contains("hhSlowBowBreak = _SlowBowBreak;", shader);
            StringAssert.Contains("w crest height\", Vector) = (0,0,0,0)", shader);
        }

        [Test]
        public void TheNightLampPatch_IsBrokenAndALittleDimmer()
        {
            var m = Water();
            // 1.6 lit with relief 1 at gain 2.5 left a solid amber centre beside the wharf.
            Assert.LessOrEqual(m.GetFloat("_BeamLitStrength"), 1.3f, "the lamp's patch on the water is a little dimmer");
            Assert.Greater(m.GetFloat("_BeamLitStrength"), 0f, "the lamp still lights the water");
            Assert.GreaterOrEqual(m.GetFloat("_BeamReliefStrength"), 1.2f, "the waves break the patch up more");
            Assert.LessOrEqual(m.GetFloat("_BeamReliefMaxGain"), 2.2f, "no single facet flares into a solid block");
        }
    }
}
