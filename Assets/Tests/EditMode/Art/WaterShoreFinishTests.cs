using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using HiddenHarbours.Art;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// The shore finish: two terms that misread inside the run-up wash, each switched off there only.
    /// (1) The floor in the shallows (the ground's kit read through the water) is not read inside the wash band under
    /// <c>_WashFloorPainted</c>: the bed there stays the painted bake, one flat tone of the wet sand. At the rock foot
    /// the kit's dark wet rock came out of the grade as a saturated, pixel-noisy teal strip each backwash
    /// (twin <see cref="ShallowsFloorMath.ReadsFloor"/>). (2) The depth bands' Bayer edge window is muted inside the
    /// wash band under <c>_DepthDitherWashMute</c>, so the thin backwash sheet steps by hard band edges instead of a
    /// checker (twin <see cref="WhitecapSalienceMath.WashDitherWindow"/>). Both dials default to 0 in the shader (the
    /// older arithmetic, bit for bit) and ship at 1 in the nine sea materials.
    /// </summary>
    public class WaterShoreFinishTests
    {
        const string WaterPath = "Assets/_Project/Art/Shaders/HiddenHarboursWater.shader";

        static string Read(string path) => File.ReadAllText(path, Encoding.UTF8).Replace("\r\n", "\n");
        static string Squash(string text) => Regex.Replace(Regex.Replace(text, @"/\*[\s\S]*?\*/|//[^\n]*", ""), @"\s+", "");

        static string[] SeaMaterials() => new[] { "Assets/_Project/Art/Materials/Water.mat" }.Concat(
            Directory.GetFiles("Assets/_Project/Art/Materials/WaterPresets", "*.mat").OrderBy(p => p, StringComparer.Ordinal)).ToArray();

        [Test]
        public void Shader_TheWashBandIsOneHardTest()
        {
            string s = Squash(Read(WaterPath));
            Assert.AreEqual(1, Regex.Matches(s, Regex.Escape(
                "floatwashBand=step(0.5,washPresence)*step(depth,_WashSeawardDepth);")).Count, "one hard band, no ramp");
        }

        [Test]
        public void Shader_TheFloorGateAndTheDitherWindowCarryTheTwinnedTerms()
        {
            string s = Squash(Read(WaterPath));
            StringAssert.Contains("&&max(bedT.r,max(bedT.g,bedT.b))>0.0&&washBand*_WashFloorPainted<0.5)", s);
            StringAssert.Contains(
                "floatdepthDitherWin=(_DepthDitherWashMute>0.001)?_DepthBandDitherWin*(1.0-saturate(_DepthDitherWashMute)*washBand)" +
                ":_DepthBandDitherWin;", s);
            StringAssert.Contains(
                "dt=(depthDitherWin>0.0)?BandValue01(dt,_DepthBands+1.0,depthDitherWin,BayerWorld(worldXY))" +
                ":floor(dt*_DepthBands+0.5)/_DepthBands;", s);
        }

        [Test]
        public void Shader_PropertiesDefaultToTheOlderLook()
        {
            string s = Squash(Read(WaterPath));
            foreach (string prop in new[] { "_WashFloorPainted(", "_DepthDitherWashMute(" })
            {
                var m = Regex.Match(s, Regex.Escape(prop) + @"""[^""]*"",Range\([^)]*\)\)=([-0-9.]+)");
                Assert.IsTrue(m.Success, prop);
                Assert.AreEqual("0", m.Groups[1].Value, prop + " must default to the older look");
            }
        }

        [Test]
        public void Twins_OffIsTheOlderArithmeticAndOnActsOnlyInsideTheBand()
        {
            foreach (float band in new[] { 0f, 1f })
            {
                Assert.IsTrue(ShallowsFloorMath.ReadsFloor(0f, band), "dial 0 reads the floor everywhere");
                foreach (float win in new[] { 0f, 0.25f, 0.5f, 1f })
                    Assert.AreEqual(win, WhitecapSalienceMath.WashDitherWindow(win, 0f, band), "mute 0 keeps the window, bit for bit");
            }
            Assert.IsTrue(ShallowsFloorMath.ReadsFloor(1f, 0f), "outside the band the floor reads");
            Assert.IsFalse(ShallowsFloorMath.ReadsFloor(1f, 1f), "inside the band the bed stays the painted bake");
            Assert.AreEqual(0.5f, WhitecapSalienceMath.WashDitherWindow(0.5f, 1f, 0f), "outside the band the window stays");
            Assert.AreEqual(0f, WhitecapSalienceMath.WashDitherWindow(0.5f, 1f, 1f), "inside the band: hard band edges");
        }

        [Test]
        public void SeaMaterials_ShipBothDialsOn()
        {
            string[] files = SeaMaterials();
            Assert.AreEqual(9, files.Length, "the nine sea materials");
            foreach (string f in files)
            {
                string yaml = Read(f);
                Assert.AreEqual(1, Regex.Matches(yaml, @"(?m)^    - _WashFloorPainted: 1$").Count, f + ": _WashFloorPainted");
                Assert.AreEqual(1, Regex.Matches(yaml, @"(?m)^    - _DepthDitherWashMute: 1$").Count, f + ": _DepthDitherWashMute");
            }
        }
    }
}
