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

        // [face] ---- flat colour steps at the edge of a dark swell ------------------------------------------------

        static readonly Vector4 FaceEdge = new Vector4(1f, 0.01f, 6f, 1f);

        [Test]
        public void SwellFaceEdge_Off_KeepsThePassSevenGrade()
        {
            var off = new Vector4(0f, 0.01f, 6f, 1f);
            var p = new WaterPaletteGradeParams { Strength = 0.35f, ValueFloor = 0.08f, ValueCeil = 1f,
                SatCap = 0.78f, PullStrength = 0.35f, Deep = Vector3.one * 0.1f, Mid = Vector3.one * 0.3f,
                Shallow = Vector3.one * 0.5f, Foam = Vector3.one };
            foreach (float ripple in new[] { -0.004f, 0.004f })
            {
                Vector3 raw = new Vector3(-0.0114f, 0f, 0.0299f) + Vector3.one * ripple;
                Vector3 old = WaterPaletteGrade.Grade(raw, p, 1f);
                Assert.AreEqual(old, old + WaterRipple.FaceEdgeDelta(raw, ripple, p.ValueFloor, p.SatCap,
                    p.Strength, p.PullStrength, off));
            }
        }

        [Test]
        public void SwellFaceEdge_HoldsOneToneAcrossTheCut_AndKeepsRippleLuma()
        {
            Vector3 blue = new Vector3(-0.0114f, 0f, 0.0299f); // zero Rec.601 luma
            Vector3 Delta(float ripple) => WaterRipple.FaceEdgeDelta(blue + Vector3.one * ripple, ripple,
                0.08f, 0.78f, 1f, 0f, FaceEdge);
            Vector3 hue = WaterPaletteGrade.CapSaturation((blue + Vector3.one * 0.004f) * 20f, 0.78f)
                        - Vector3.one * 0.08f;
            Assert.Greater(hue.magnitude, 0f);
            Assert.Less((Delta(-0.004f) - hue * 0.5f).magnitude, 1e-6f, "grey side gains half the capped colour");
            Assert.Less((Delta(0.004f) + hue * 0.5f).magnitude, 1e-6f, "blue side gives up half");
            Assert.AreEqual(0f, WaterPaletteGrade.Luminance(Delta(0.004f)), 1e-7f);
        }

        [Test]
        public void SwellFaceEdge_DefaultOff_AndShipOnWater()
        {
            string src = Shader();
            StringAssert.Contains("_SwellFaceEdge         (\"Swell face edge (x strength, y luma half-width, z steps, w ripple share excluded)\", Vector) = (0, 0.01, 6, 1)", src);
            StringAssert.Contains("float4 _SwellFaceEdge;", src);
            StringAssert.Contains("[branch] if (_SwellFaceEdge.x > 0.0)", src);
            StringAssert.Contains("[branch] if (_SwellFaceEdge.x > 0.0 && lowSun < 1.0", src);
            StringAssert.Contains("float broad = faceLuma - 1e-4 - faceRipple * saturate(_SwellFaceEdge.w);", src);
            StringAssert.Contains("floor(share * faceSteps + 0.5) / faceSteps", src);
            StringAssert.Contains("- _SwellFaceEdge: {r: 1, g: 0.01, b: 6, a: 1}", Mat());
        }
    }
}
