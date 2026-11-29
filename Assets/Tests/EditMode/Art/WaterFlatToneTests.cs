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
    }
}
