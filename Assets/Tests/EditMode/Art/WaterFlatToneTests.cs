using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Art;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// The flat-toned sea: three layers that used to ramp smoothly now read in flat tones on the art grid.
    /// (1) the bed under the water fades as ONE banded value (<c>FloorFadeWeight</c>, twin
    /// <see cref="WaterAbsorption.FloorFadeWeight"/>), so a rock under shallow water dims in the depth bands it
    /// already has, with no cold fringe where the red channel goes first; the per-channel fade is kept only as a
    /// faint tint. (2) the cloud reflection's cover is cut to a few flat tones above clear
    /// (<c>CloudToneFlat</c>, twin <see cref="WaterReflection.CloudToneFlat"/>). (3) the drift lanes go to a
    /// core and one softer edge (<c>DriftLaneTone</c>, twin <see cref="WaterDriftLines.LaneTone"/>).
    /// Every dial defaults to the older look in the shader, bit for bit. The sea materials ship the bed fade ON;
    /// the cloud and drift tones ship at 0 (the older look) until their look is approved.
    /// </summary>
    public class WaterFlatToneTests
    {
        const string WaterPath = "Assets/_Project/Art/Shaders/HiddenHarboursWater.shader";

        static string Read(string path) => File.ReadAllText(path, Encoding.UTF8).Replace("\r\n", "\n");
        static string Squash(string text) => Regex.Replace(Regex.Replace(text, @"/\*[\s\S]*?\*/|//[^\n]*", ""), @"\s+", "");

        static string[] SeaMaterials() => new[] { "Assets/_Project/Art/Materials/Water.mat" }.Concat(
            Directory.GetFiles("Assets/_Project/Art/Materials/WaterPresets", "*.mat").OrderBy(p => p, StringComparer.Ordinal)).ToArray();

        static readonly float[] Samples = Enumerable.Range(0, 1001).Select(i => i / 1000f)
            .Concat(new[] { -0.25f, -1e-6f, 1.0000001f, 1.5f }).ToArray();

        // ---- the shader carries exactly the twinned formulas, the old path, and the property defaults ----

        [Test]
        public void Shader_CarriesTheTwinnedFormulas()
        {
            string s = Squash(Read(WaterPath));
            StringAssert.Contains(
                "float3FloorFadeWeight(float3bandedT){float3t=saturate(bandedT);if(_FloorFadeOneTone<0.5)returnt;" +
                "floatone=min(t.r,min(t.g,t.b));returnlerp(float3(one,one,one),t,saturate(_FloorFadeTint));}", s);
            StringAssert.Contains(
                "floatCloudToneFlat(floatv01){floatn=floor(_CloudTones+0.5);if(n<1.0)returnv01;" +
                "returnfloor(saturate(v01)*n+0.5)/n;}", s);
            StringAssert.Contains(
                "floatDriftLaneTone(floatv01){if(_DriftLineTones<0.5)returnv01;if(v01>=_DriftLineCut)return1.0;" +
                "return(_DriftLineTones>=1.5&&v01>=_DriftLineEdgeCut)?saturate(_DriftLineEdgeTone):0.0;}", s);
        }

        [Test]
        public void Shader_CallSitesKeepTheOlderPathBehindTheDials()
        {
            string s = Squash(Read(WaterPath));
            Assert.AreEqual(1, Regex.Matches(s, Regex.Escape("col.rgb=lerp(col.rgb,bed.rgb,FloorFadeWeight(bedT)*saturate(bed.a)*bedIn);")).Count,
                "the one composite reads the bed's weight through FloorFadeWeight");
            Assert.AreEqual(1, Regex.Matches(s, Regex.Escape(
                "cloudMask*=lerp(0.85,1.15,surf)*lerp(0.9,1.1,swellCrest);if(_CloudTones>=0.5)cloudMask=CloudToneFlat(cloudMask);")).Count,
                "the cover ripples exactly as before, then the flat tones cut it; off, nothing more");
            Assert.AreEqual(1, Regex.Matches(s, Regex.Escape("lanes=DriftLaneTone(lanes);")).Count, "the lanes are toned once");
            Assert.AreEqual(1, Regex.Matches(s, @"\bFloorFadeWeight\(bedT\)").Count);
            Assert.AreEqual(1, Regex.Matches(s, @"=CloudToneFlat\(").Count);
        }

        [Test]
        public void Shader_PropertiesDefaultToTheOlderLook()
        {
            string s = Squash(Read(WaterPath));
            foreach (string prop in new[] { "_FloorFadeOneTone(", "_FloorFadeTint(", "_CloudTones(", "_DriftLineTones(" })
            {
                var m = Regex.Match(s, Regex.Escape(prop) + @"""[^""]*"",(?:Range\([^)]*\)|Float)\)=([-0-9.]+)");
                Assert.IsTrue(m.Success, prop);
                Assert.AreEqual("0", m.Groups[1].Value, prop + " must default to the older look");
            }
        }

        // ---- the off values are bit-exact ----

        [Test]
        public void Off_IsBitExact()
        {
            foreach (float a in Samples)
            {
                var t = new Vector3(a, a * 0.5f, 1f - a);
                var clamped = new Vector3(Mathf.Clamp01(t.x), Mathf.Clamp01(t.y), Mathf.Clamp01(t.z));
                Vector3 off = WaterAbsorption.FloorFadeWeight(t, 0f, 0.15f);
                for (int c = 0; c < 3; c++)
                    Assert.AreEqual(BitConverter.SingleToInt32Bits(clamped[c]), BitConverter.SingleToInt32Bits(off[c]),
                        "one-tone 0 is the per-channel saturate, bit for bit");
                Assert.AreEqual(a, WaterReflection.CloudToneFlat(a, 0f), "cloud tones 0 return the cover");
                Assert.AreEqual(a, WaterReflection.CloudToneFlat(a, 0.49f), "below one tone returns the cover");
                Assert.AreEqual(a, WaterDriftLines.LaneTone(a, 0f, 0.5f, 0.25f, 0.5f), "lane tones 0 return the lane");
            }
            // Tint 1 with one-tone on is the per-channel fade too.
            var tt = new Vector3(0.9f, 0.3f, 0.1f);
            Vector3 full = WaterAbsorption.FloorFadeWeight(tt, 1f, 1f);
            for (int c = 0; c < 3; c++) Assert.AreEqual(tt[c], full[c], 1e-6f);
        }

        // ---- toned paths take only a finite set of values: no smooth ramps ----

        [Test]
        public void Toned_TakeOnlyFlatLevels()
        {
            var cloud = new HashSet<float>(Samples.Select(v => WaterReflection.CloudToneFlat(v, 2f)));
            CollectionAssert.IsSubsetOf(cloud, new[] { 0f, 0.5f, 1f }, "two tones above clear");
            var lane = new HashSet<float>(Samples.Select(v => WaterDriftLines.LaneTone(v, 2f, 0.5f, 0.25f, 0.5f)));
            CollectionAssert.AreEquivalent(new[] { 0f, 0.5f, 1f }, lane, "a core, one edge and clear");
            var one = new HashSet<float>(Samples.Select(v => WaterDriftLines.LaneTone(v, 1f, 0.5f, 0.25f, 0.5f)));
            CollectionAssert.AreEquivalent(new[] { 0f, 1f }, one, "one tone is the core alone");
        }

        [Test]
        public void FloorFade_OneValueOnBandedInputs_NoColdFringe()
        {
            // The banded transmission takes few values; with the tint at 0 the weight is grey, so the bed dims
            // by value and never shifts hue toward blue. With the shipped tint the spread is a share of the old one.
            var t = new Vector3(0.2f, 0.7f, 0.85f);
            Vector3 grey = WaterAbsorption.FloorFadeWeight(t, 1f, 0f);
            Assert.AreEqual(grey.x, grey.y); Assert.AreEqual(grey.y, grey.z);
            Assert.AreEqual(0.2f, grey.x, "the one value is the least channel: no channel shows more bed than before");
            Vector3 tint = WaterAbsorption.FloorFadeWeight(t, 1f, 0.15f);
            Assert.AreEqual(0.15f * (0.85f - 0.2f), tint.z - tint.x, 1e-6f, "the per-channel spread kept as a faint tint");
            for (int c = 0; c < 3; c++) Assert.LessOrEqual(tint[c], t[c] + 1e-6f, "the bed only dims");
        }

        // ---- every sea material ships the bed fade ON; the cloud and drift tones stay at the older look ----

        [Test]
        public void EverySeaMaterial_ShipsTheBedFadeOn_CloudAndDriftTonesOff()
        {
            string[] files = SeaMaterials();
            Assert.AreEqual(9, files.Length);
            var ship = new Dictionary<string, string> {
                { "_FloorFadeOneTone", "1" }, { "_FloorFadeTint", "0.15" }, { "_CloudTones", "0" }, { "_DriftLineTones", "0" },
                { "_DriftLineCut", "0.5" }, { "_DriftLineEdgeCut", "0.25" }, { "_DriftLineEdgeTone", "0.5" } };
            foreach (string f in files)
            {
                string yaml = Read(f);
                foreach (var kv in ship)
                    Assert.AreEqual(1, Regex.Matches(yaml, "(?m)^    - " + Regex.Escape(kv.Key) + ": " + Regex.Escape(kv.Value) + "$").Count,
                        f + ": " + kv.Key + " " + kv.Value);
            }
        }

        // ---- the drain (the owner's look of 11-28: the foam "vanishes then just appears quickly, its like theres two
        // foam bands"): the left foam steps down through flat tones, carries under the next crest, the sheet builds ----

        static readonly Vector3 Cuts = new Vector3(0.5f, 0.3f, 0.15f);
        static readonly Vector3 Levels = new Vector3(1f, 0.66f, 0.36f);
        const float Period = 5.06f;                           // the clip's wave

        // The left foam's drawn alpha at an age, with every other input at the shipped shore look and a given churn.
        static float Left(float age, float churn, float secs, float drainTones, float breakup, float join)
        {
            const float ceil = 0.6f;
            float top = WaterSurface.LeftFoamTopAlpha(0.5f, 0.5f, ceil, join);
            return WaterSurface.LeftFoamToned01(age, churn, 1f, 1f, secs, 0.6f, 0.6f, 0.42f, 0.16f, 2f, 0.2f, 0.5f, top,
                                                drainTones, breakup, Cuts, Levels);
        }

        [Test]
        public void Drain_PropertiesDefaultToTodaysLook_AndShipOnEverySeaMaterial()
        {
            string s = Squash(Read(WaterPath));
            foreach (string prop in new[] { "_WashLeftFoamDrainTones(", "_WashLeftFoamBreakup(", "_WashLeftFoamCarry(",
                                            "_WashLeftFoamJoin(", "_SurfSheetBuildSeconds(" })
            {
                var m = Regex.Match(s, Regex.Escape(prop) + @"""[^""]*"",(?:Range\([^)]*\)|Float)\)=([-0-9.]+)");
                Assert.IsTrue(m.Success, prop);
                Assert.AreEqual("0", m.Groups[1].Value, prop + " must default to today's look");
            }
            StringAssert.Contains("_WashLeftFoamSeconds(\"Run-upwash:secondsthefoamleftonthesandtakestofade(0=none)\",Range(0,10))=2", s);
            var ship = new Dictionary<string, string> {
                { "_WashLeftFoamDrainTones", "3" }, { "_WashLeftFoamBreakup", "1" }, { "_WashLeftFoamCarry", "1" },
                { "_WashLeftFoamJoin", "1" }, { "_SurfSheetBuildSeconds", "0.3" }, { "_WashLeftFoamSeconds", "3" } };
            foreach (string f in SeaMaterials())
            {
                string yaml = Read(f);
                foreach (var kv in ship)
                    Assert.AreEqual(1, Regex.Matches(yaml, "(?m)^    - " + Regex.Escape(kv.Key) + ": " + Regex.Escape(kv.Value) + "$").Count,
                        f + ": " + kv.Key + " " + kv.Value);
            }
        }

        [Test]
        public void Drain_Off_IsTodaysOneTone_BitForBit()
        {
            // The drain off: the one wet-film tone of the ceiling (0.5 x 0.6) or bare, exactly as the single-tone path.
            foreach (float age in Enumerable.Range(0, 400).Select(i => i / 40f))
                foreach (float churn in new[] { 0.3f, 0.5f, 0.7f })
                {
                    float v = Left(age, churn, 2f, 0f, 1f, 1f);         // breakup and join have no say while the drain is off
                    float fade = Mathf.Exp(-age / 2f);
                    float x = Mathf.Clamp01(churn + fade * 0.75f);
                    float lo = 0.42f - 0.16f, hi = 0.42f + 0.16f;
                    float u = Mathf.Clamp01((x - lo) / (hi - lo));
                    float a = u * u * (3f - 2f * u) * fade * 1f * 0.6f;
                    float today = (a / 0.6f >= 0.2f ? 0.5f : 0f) * 0.6f;
                    Assert.AreEqual(BitConverter.SingleToInt32Bits(today), BitConverter.SingleToInt32Bits(v), "age " + age);
                }
            // The tail and the sheet build off.
            foreach (float v in Samples)
                Assert.AreEqual(WaterSurface.ShoreToneHard01(v, 2f, 0.5f, 0.2f, 0.5f),
                                WaterSurface.ShoreToneDrain01(v, 2f, 0.5f, 0.2f, 0.5f, 0f, Cuts, Levels));
            for (int d = 0; d < 360; d += 5)
                Assert.AreEqual(BitConverter.SingleToInt32Bits(HiddenHarbours.Core.BreakerMath.BoreSheet01(d, Period, 1.2f)),
                                BitConverter.SingleToInt32Bits(HiddenHarbours.Core.BreakerMath.BoreSheetBuilt01(d, Period, 1.2f, 0f)));
        }

        [Test]
        public void Drain_On_StepsDownThroughFlatTones_NeverUp_NeverMoreThanOneStep()
        {
            const float top = 0.5f;                               // join 1: the sheet's edge tone, capped at the ceiling
            var allowed = new[] { 0f, top * 0.36f, top * 0.66f, top * 1f };
            foreach (float churn in new[] { 0.35f, 0.5f, 0.65f })
            {
                float prev = float.MaxValue; int prevIdx = 3;
                var seen = new HashSet<float>();
                for (int f = 0; f <= 60 * 9; f++)
                {
                    float v = Left(f / 60f, churn, 3f, 3f, 1f, 1f);
                    int idx = Array.FindIndex(allowed, a => Mathf.Abs(a - v) < 1e-6f);
                    Assert.GreaterOrEqual(idx, 0, "only flat tones: " + v);
                    Assert.LessOrEqual(v, prev + 1e-7f, "the left foam only ever thins (churn " + churn + ")");
                    if (f > 0) Assert.LessOrEqual(prevIdx - idx, 1, "never more than one step in a frame");
                    prev = v; prevIdx = idx; seen.Add(allowed[idx]);
                }
                Assert.GreaterOrEqual(seen.Count, 3, "the drain shows its tones (churn " + churn + ")");
            }
            // The life at the even churn: the last tone outlives the period, so the shore is never bare at the wrap.
            float life = 0f;
            for (int f = 0; f <= 60 * 9; f++) if (Left(f / 60f, 0.5f, 3f, 3f, 1f, 1f) > 0f) life = f / 60f;
            Assert.That(life, Is.InRange(5.5f, 6.5f), "the foam lives 5.5 to 6 s at this wave");
            Assert.Greater(life, Period);
        }

        [Test]
        public void Drain_Breakup_SpreadsEachStepOverTime()
        {
            // At one age, cells with different churn sit on different tones: a step is never band-wide at once.
            float lo = 0.3f, hi = 0.7f;
            int differs = 0;
            for (int f = 60; f <= 60 * 6; f++)
                if (Left(f / 60f, lo, 3f, 3f, 1f, 1f) != Left(f / 60f, hi, 3f, 3f, 1f, 1f)) differs++;
            Assert.Greater(differs, 60, "the churn moves each cell's step by its own share");
            // Breakup 0 keeps the cuts at one age for every churn wherever the threshold is clear.
            Assert.AreEqual(Left(1f, lo, 3f, 3f, 0f, 1f), Left(1f, hi, 3f, 3f, 0f, 1f));
        }

        [Test]
        public void Drain_Carry_HoldsTheOldFoamOverTheWrap()
        {
            Func<float, float> toned = a => Left(a, 0.5f, 3f, 3f, 1f, 1f);
            // Just after the next crest the last crest's foam is one period older: with the carry it is still drawn.
            float noCarry = WaterSurface.LeftFoamCarried01(0.05f, Period, 0f, toned);
            float carried = WaterSurface.LeftFoamCarried01(0.05f, Period, 1f, toned);
            Assert.AreEqual(toned(0.05f), noCarry);
            Assert.AreEqual(Mathf.Max(toned(0.05f), toned(0.05f + Period)), carried);
            // Over two periods the drawn alpha never falls to bare: the carry and the drain together cover the wrap.
            for (int f = 0; f < (int)(60 * Period); f++)
            {
                float age = f / 60f;
                float before = toned(age + Period);                 // the older crest, as the new one starts
                Assert.Greater(Mathf.Max(toned(age), before), 0f, "never bare at age " + age);
            }
        }

        [Test]
        public void Drain_Tail_TonesTheBrightSheetDown_InsteadOfCuttingIt()
        {
            // Under the edge cut the drain continues: 1, the edge tone, then the edge tone x 0.66 and x 0.36, then bare.
            Assert.AreEqual(1f, WaterSurface.ShoreToneDrain01(0.6f, 2f, 0.5f, 0.2f, 0.5f, 3f, Cuts, Levels));
            Assert.AreEqual(0.5f, WaterSurface.ShoreToneDrain01(0.3f, 2f, 0.5f, 0.2f, 0.5f, 3f, Cuts, Levels));
            Assert.AreEqual(0.5f * 0.66f, WaterSurface.ShoreToneDrain01(0.15f, 2f, 0.5f, 0.2f, 0.5f, 3f, Cuts, Levels), 1e-6f);
            Assert.AreEqual(0.5f * 0.36f, WaterSurface.ShoreToneDrain01(0.07f, 2f, 0.5f, 0.2f, 0.5f, 3f, Cuts, Levels), 1e-6f);
            Assert.AreEqual(0f, WaterSurface.ShoreToneDrain01(0.05f, 2f, 0.5f, 0.2f, 0.5f, 3f, Cuts, Levels));
            Assert.AreEqual(0f, WaterSurface.ShoreToneDrain01(0f, 2f, 0.5f, 0.2f, 0.5f, 3f, Cuts, Levels));
            var levels = new HashSet<float>(Samples.Select(v => WaterSurface.ShoreToneDrain01(v, 2f, 0.5f, 0.2f, 0.5f, 3f, Cuts, Levels)));
            Assert.AreEqual(5, levels.Count, "four flat tones and bare: no ramp");
            float prev = 2f;
            foreach (float v in Enumerable.Range(0, 1001).Select(i => 1f - i / 1000f))
            {
                float t = WaterSurface.ShoreToneDrain01(v, 2f, 0.5f, 0.2f, 0.5f, 3f, Cuts, Levels);
                Assert.LessOrEqual(t, prev); prev = t;
            }
        }

        [Test]
        public void SheetBuild_RisesOverItsSeconds_FromTheFront()
        {
            const float decay = 1.2f, build = 0.3f;
            // Phase 90 is the front (0 s since the crest); the phase falls with time at 360 / T degrees a second.
            float Deg(float s) => 90f - s / Period * 360f;
            Assert.AreEqual(0f, HiddenHarbours.Core.BreakerMath.BoreSheetBuilt01(Deg(0f), Period, decay, build), 1e-6f);
            float prev = -1f;
            for (int f = 0; f <= 16; f++)             // up to where the sheet's own decay overtakes the build's rise
            {
                float v = HiddenHarbours.Core.BreakerMath.BoreSheetBuilt01(Deg(f / 60f), Period, decay, build);
                Assert.Greater(v, prev - 1e-6f, "it builds"); prev = v;
                Assert.Less(v - (f > 0 ? HiddenHarbours.Core.BreakerMath.BoreSheetBuilt01(Deg((f - 1) / 60f), Period, decay, build) : 0f),
                            0.25f, "no frame takes the whole build");
            }
            float after = HiddenHarbours.Core.BreakerMath.BoreSheetBuilt01(Deg(0.5f), Period, decay, build);
            Assert.AreEqual(HiddenHarbours.Core.BreakerMath.BoreSheet01(Deg(0.5f), Period, decay), after, 1e-6f,
                "past the build the sheet is the sheet as born");
            StringAssert.Contains("surfSheet*=smoothstep(0.0,_SurfSheetBuildSeconds,sheetSince-sheetDelay);",
                Squash(Read(WaterPath)));
        }

        // ---- the sheet ARRIVES (owner, 11-29: "then just appears quickly"): born where a front has got to -------------

        // The shipped sweep (every sea material).
        const float SweepMps = 5f, SweepFromMetres = 10f, SweepUpMps = 1f;
        // The deposit's own start (the foam pass): the sheet's speed from 2 m, so the residue is laid under the sheet.
        const float DepositSweepFromMetres = 2f;

        [Test]
        public void SheetSweep_DefaultsOff_AndShipsOnEverySeaMaterial()
        {
            string s = Squash(Read(WaterPath));
            var m = Regex.Match(s, Regex.Escape("_SurfDepositSweepFromMetres(") + @"""[^""]*"",(?:Range\([^)]*\)|Float)\)=([-0-9.]+)");
            Assert.IsTrue(m.Success, "_SurfDepositSweepFromMetres");
            Assert.AreEqual("0", m.Groups[1].Value, "the deposit's sweep must default to today's look");
            var ship = new Dictionary<string, string> {
                { "_SurfSheetSweepMps", SweepMps.ToString(System.Globalization.CultureInfo.InvariantCulture) },
                { "_SurfSheetSweepFromMetres", SweepFromMetres.ToString(System.Globalization.CultureInfo.InvariantCulture) },
                { "_SurfSheetSweepUpMps", SweepUpMps.ToString(System.Globalization.CultureInfo.InvariantCulture) },
                { "_SurfDepositSweepFromMetres", DepositSweepFromMetres.ToString(System.Globalization.CultureInfo.InvariantCulture) } };
            foreach (string f in SeaMaterials())
            {
                string yaml = Read(f);
                foreach (var kv in ship)
                    Assert.AreEqual(1, Regex.Matches(yaml, "(?m)^    - " + Regex.Escape(kv.Key) + ": " + Regex.Escape(kv.Value) + "$").Count,
                        f + ": " + kv.Key + " " + kv.Value);
            }
        }

        [Test]
        public void TheLeftFoamAndTheDeposit_ArriveByTheSameSweep()
        {
            // The foam a crest leaves on the sand is laid where its front has got to and ages from there.
            string water = Squash(Read(WaterPath));
            StringAssert.Contains("floatleftFoamSweptS=leftFoamAgeS-SurfSheetSweepDelay(surfShoreX);", water);
            StringAssert.Contains("if(leftFoamOnly&&leftFoamQ>=0.0&&leftFoamSweptS>=0.0)", water);
            StringAssert.Contains("leftFoamA=LeftFoamToned(leftFoamSweptS,", water);
            // The foam pass reads the bore's front that many seconds later where it has further to come; off = as before.
            string advect = Squash(Read("Assets/_Project/Art/Shaders/HiddenHarboursFoamBufferAdvect.shader"));
            StringAssert.Contains("if(_HHSurfDepositSweep.x>0.001&&periodS>1e-4)", advect);
            StringAssert.Contains("floatsweepDelay=max(_HHSurfDepositSweep.y-sweepX,0.0)/_HHSurfDepositSweep.x;", advect);
            StringAssert.Contains("floatbore=SurfBorePulse01(pulsePhase,_BreakerBore.x)*birth;", advect);
            // Its dials come from the live sea material, published each push and bound on the pass.
            string surface = Squash(Read("Assets/_Project/Code/Art/WaterSurface.cs"));
            StringAssert.Contains("Shader.PropertyToID(\"_SurfDepositSweepFromMetres\")", surface);
            StringAssert.Contains("FoamInjectionRegistry.PublishSurfDepositSweep(", surface);
            string feature = Squash(Read("Assets/_Project/Code/Art/IsoFacetHullFeature.cs"));
            StringAssert.Contains("properties.SetVector(FoamShaderIds.SurfDepositSweep,data.SurfDepositSweep);", feature);
            // The delay is the sheet's own law: the front reaches the line From / v seconds after the crest.
            Assert.AreEqual(DepositSweepFromMetres / SweepMps,
                HiddenHarbours.Core.BreakerMath.SheetSweepDelaySeconds(0f, SweepMps, DepositSweepFromMetres, SweepUpMps), 1e-5f);
        }

        [Test]
        public void SheetSweep_Off_IsTheSheetAsBorn_BitForBit()
        {
            foreach (float x in new[] { -1f, -0.2f, 0f, 0.3f, 2f })
                Assert.AreEqual(0f, HiddenHarbours.Core.BreakerMath.SheetSweepDelaySeconds(x, 0f, 1f, 1f));
            for (int d = 0; d < 360; d += 5)
                Assert.AreEqual(BitConverter.SingleToInt32Bits(HiddenHarbours.Core.BreakerMath.BoreSheetBuilt01(d, Period, 1.2f, 0.3f)),
                                BitConverter.SingleToInt32Bits(HiddenHarbours.Core.BreakerMath.BoreSheetSwept01(d, Period, 1.2f, 0.3f, 0f)));
            string s = Squash(Read(WaterPath));
            foreach (string prop in new[] { "_SurfSheetSweepMps(", "_SurfSheetSweepFromMetres(", "_SurfSheetSweepUpMps(" })
            {
                var m = Regex.Match(s, Regex.Escape(prop) + @"""[^""]*"",(?:Range\([^)]*\)|Float)\)=([-0-9.]+)");
                Assert.IsTrue(m.Success, prop);
                Assert.AreEqual("0", m.Groups[1].Value, prop + " must default to today's look");
            }
            StringAssert.Contains("if(_SurfSheetSweepMps<=0.001)return0.0;", s);
        }

        [Test]
        public void SheetSweep_On_ArrivesInFromTheSea_ThenUpTheSand_NeverEverywhereAtOnce()
        {
            float v = SweepMps, from = SweepFromMetres, up = SweepUpMps;
            // The arrival never comes earlier further in: a front, not a switch.
            float prev = -1f;
            for (int i = 0; i <= 400; i++)
            {
                float x = from + 0.5f - i * 0.01f;                   // from past the sweep's start up onto the sand
                float delay = HiddenHarbours.Core.BreakerMath.SheetSweepDelaySeconds(x, v, from, up);
                Assert.GreaterOrEqual(delay, prev - 1e-6f, "x " + x); prev = delay;
            }
            Assert.AreEqual(from / v, HiddenHarbours.Core.BreakerMath.SheetSweepDelaySeconds(0f, v, from, up), 1e-5f);
            Assert.AreEqual(0.5f / up, HiddenHarbours.Core.BreakerMath.SheetSweepDelaySeconds(-0.5f, v, from, up), 1e-5f);
            // In one frame the front moves only v/60 m: of a band from the sweep's start to the line, at most a
            // frame's share of it turns on.
            float Deg(float sec) => 90f - sec / Period * 360f;
            const int N = 200;
            for (int f = 1; f <= 90; f++)
            {
                int on = 0, onBefore = 0;
                for (int i = 0; i < N; i++)
                {
                    float x = from * i / (N - 1f);
                    float d = HiddenHarbours.Core.BreakerMath.SheetSweepDelaySeconds(x, v, from, up);
                    if (HiddenHarbours.Core.BreakerMath.BoreSheetSwept01(Deg(f / 60f), Period, 1.2f, 0.3f, d) > 0f) on++;
                    if (HiddenHarbours.Core.BreakerMath.BoreSheetSwept01(Deg((f - 1) / 60f), Period, 1.2f, 0.3f, d) > 0f) onBefore++;
                }
                Assert.LessOrEqual(on - onBefore, Mathf.CeilToInt(N * (v / 60f) / from) + 1, "frame " + f);
            }
            // Behind the front the sheet ages from its own arrival: just reached is just born.
            Assert.AreEqual(0f, HiddenHarbours.Core.BreakerMath.BoreSheetSwept01(Deg(0.4f), Period, 1.2f, 0.3f, 0.4f), 1e-6f);
            Assert.AreEqual(HiddenHarbours.Core.BreakerMath.BoreSheetBuilt01(Deg(0.5f), Period, 1.2f, 0.3f),
                            HiddenHarbours.Core.BreakerMath.BoreSheetSwept01(Deg(0.9f), Period, 1.2f, 0.3f, 0.4f), 1e-5f);
        }
    }
}
