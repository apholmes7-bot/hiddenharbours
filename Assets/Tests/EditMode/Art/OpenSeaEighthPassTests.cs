using System.IO;
using HiddenHarbours.Art;
using NUnit.Framework;
using UnityEngine;
using Glints = HiddenHarbours.Art.WaterReflection;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// The open-sea audit's eighth pass, one section per fix: cap ends, the edge of a dark wave face, and short
    /// grouped glints in a light breeze. Arithmetic and source text only; how each LOOKS is a plate and an eyeball
    /// (the white-pixel order breeze &lt; Moderate &lt; storm is measured on the motion frames, not here).
    /// </summary>
    public class OpenSeaEighthPassTests
    {
        const string WaterShaderPath = "Assets/_Project/Art/Shaders/HiddenHarboursWater.shader";
        const string WaterMatPath = "Assets/_Project/Art/Materials/Water.mat";

        static string Shader() => File.ReadAllText(WaterShaderPath).Replace("\r\n", "\n");
        static string Mat() => File.ReadAllText(WaterMatPath).Replace("\r\n", "\n");

        [Test]
        public void TheSourcesAreRead()
        {
            StringAssert.Contains("Shader \"HiddenHarbours/Water\"", Shader());
            StringAssert.Contains("m_Name: Water", Mat());
            Assert.AreEqual(1f, Glints.GlintCutKept(0.99f, new Vector4(0f, 2f, 1f, 0f)), 1e-7f, "the glint twin is reachable as Glints");
        }

        // [tips] ---- strands along the crest -----------------------------------------------------------------------

        static readonly Vector4 Tips = new Vector4(0.23f, 6f, 2f, -0.02f);

        [Test]
        public void CapTipStrands_Off_KeepThePassSevenLipField()
        {
            Vector4 off = new Vector4(0f, 6f, 2f, 0f);
            foreach (float lip in new[] { 0f, 0.66f, 1f })
                Assert.AreEqual(lip, WhitecapCrestMath.StrandField(lip, 0.8f, 0.1f, off));
        }

        [Test]
        public void CapTipStrands_BendAcrossTheCrest_AndTradeWindForStrands()
        {
            Vector2 wp = new Vector2(3f, 1f) / 32f;
            Vector2 uv = WhitecapCrestMath.TipStrandUV(wp, Vector2.right, Vector2.up, 32f, 0.25f, Tips);
            Assert.AreEqual(0.5f, uv.x, 1e-6f, "three cells along the crest span half a strand");
            Assert.AreEqual(0.75f, uv.y, 1e-6f, "one cell across plus the wind bend");
            Assert.AreEqual(0.6554f, WhitecapCrestMath.StrandField(0.66f, 0.5f, 0.5f, Tips), 1e-6f,
                            "equal samples leave only the field bias");
            Assert.AreEqual(0.5634f, WhitecapCrestMath.StrandField(0.66f, 0.5f, 0.1f, Tips), 1e-6f);
            Assert.AreEqual(0.7474f, WhitecapCrestMath.StrandField(0.66f, 0.5f, 0.9f, Tips), 1e-6f);
        }

        [Test]
        public void CapTipStrands_DefaultOff_AndShipOnWater()
        {
            string src = Shader();
            StringAssert.Contains("_CapTipStrands         (\"Cap tip strands (x strength, y length cells, z width cells, w field bias)\", Vector) = (0, 6, 2, 0)", src);
            StringAssert.Contains("float4 _CapTipStrands;", src);
            StringAssert.Contains("[branch] if (_CapTipStrands.x > 0.0)", src);
            StringAssert.Contains("float2 strandUV = float2(dot(wp, lipAlong), dot(wp, lipAcross))", src);
            StringAssert.Contains("* max(_PixelsPerUnit, 1.0) / max(_CapTipStrands.yz, 1.0);", src);
            StringAssert.Contains("strandUV.y += capField;", src);
            StringAssert.Contains("float strand = FoamValueNoise(strandUV);", src);
            StringAssert.Contains("lipField += _CapTipStrands.x * (strand - capField + _CapTipStrands.w);", src);
            StringAssert.Contains("- _CapTipStrands: {r: 0.23, g: 6, b: 2, a: -0.02}", Mat());
        }
    }
}
