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

        // [glints] ---- short grouped strokes and warm ripple tips -------------------------------------------------

        static readonly Vector4 Groups = new Vector4(1f, 17f, 3.8f, 2.5f);
        static readonly Vector4 StreakBreak = new Vector4(1f, 0.2f, 0.7f, 0.4f);
        static readonly Vector4 Tame = new Vector4(1f, 2f, 0.2f, 0.16f);

        [Test]
        public void SunGlintGroups_Off_KeepThePassSevenCutLightAndRipple()
        {
            Vector4 off = new Vector4(0f, 18f, 1f, 0f);
            float share = Glints.GlintGroupShare(1f, 1f, 0.1f, off);
            Assert.AreEqual(0f, share);
            foreach (float cut in new[] { 0f, 1f })
            {
                float light = Glints.GlintGroupLight(cut, 1f - cut, share, 0.3f, off, out float mask);
                Assert.AreEqual(cut, mask);
                Assert.AreEqual(Glints.GlintTamed(1f, cut * 2f, Tame), light * Glints.GlintTamed(1f, 2f, Tame));
            }
            off = Groups;
            off.x = 0f;
            Assert.AreEqual(0f, Glints.GlintRippleTip(1f, 0.1f, 1f, 1f, 0f, 1f, off, StreakBreak));
            Assert.AreEqual(0f, Glints.GlintGroupShare(0f, 1f, 0.1f, Groups), "calm sea gate");
            Assert.AreEqual(0f, Glints.GlintGroupShare(1f, 0.1f, 0.1f, Groups), "twilight");
            float half = Glints.GlintGroupShare(1f, 0.15f, 0.1f, Groups);
            Assert.AreEqual(0.5f, half, 1e-6f);
            Assert.AreEqual(0.88f, Glints.GlintGroupLight(1f, 0.2f, half, 1f, Groups, out float blend), 1e-6f);
            Assert.AreEqual(0.6f, blend, 1e-6f);
        }

        [Test]
        public void SunGlintGroups_DriftAndFollowTheSlopeWithOneBrightCentreAndADimmerEcho()
        {
            Vector2 local = Glints.GlintGroupCell(Vector2.zero, 1f, 16f, Groups, StreakBreak, out Vector2 id);
            Assert.AreEqual(new Vector2(0f, -1f), id);
            Assert.AreEqual(new Vector2(1f, 16f), local);
            float Tone(int x, int y, Vector2 slope, float flash = 0.99f, float warm = 0f)
                => Glints.GlintGroup(new Vector2(x, y), slope, new Vector2(0.5f, 0.5f),
                                     flash, 0f, warm, Groups, StreakBreak, Tame);
            Assert.AreEqual(0f, Tone(8, 8, Vector2.zero, 0.69f));
            Assert.AreEqual(0.2f, Tone(8, 8, Vector2.zero, 0.8f));
            Assert.AreEqual(1f, Tone(8, 8, Vector2.zero));
            Assert.AreEqual(0.2f, Tone(11, 8, Vector2.zero));
            Assert.AreEqual(0f, Tone(12, 8, Vector2.zero));
            Assert.AreEqual(0f, Tone(8, 7, Vector2.zero), "clear row between strokes");
            Assert.AreEqual(0.2f, Tone(8, 6, Vector2.zero));
            Assert.AreEqual(0.5f, Tone(8, 6, Vector2.zero, warm: 1f), 1e-6f);
            Assert.AreEqual(0f, Tone(10, 9, Vector2.one));
            Assert.AreEqual(0.2f, Tone(10, 9, new Vector2(1f, -1f)));
        }

        [Test]
        public void SunGlintGroups_WarmTipsKeepTheRippleCeiling()
        {
            float Tip(float band, float amp = 0.1f, float warm = 1f, float strength = 0.4f)
                => Glints.GlintRippleTip(band, amp, 1f, 0f, warm, strength, Groups, StreakBreak);
            Assert.AreEqual(0f, Tip(1f, warm: 0f));
            Assert.AreEqual(0f, Tip(1f, strength: 0f));
            Assert.AreEqual(0f, Tip(0.5f));
            Assert.AreEqual(0.01f, Tip(0.8f), 1e-6f);
            Assert.AreEqual(-0.01f, Tip(0.2f), 1e-6f);
            Assert.AreEqual(WaterRipple.AddCeiling, WaterRipple.SignedAdd(1f, 0.9f) + Tip(1f, 0.9f, strength: 1f), 1e-6f);
        }

        [Test]
        public void SunGlintGroups_DefaultOff_AndShipOnWater()
        {
            string src = Shader();
            StringAssert.Contains("_SunGlintGroups       (\"Sun glint groups (x share, y spacing, z light gain, w low sun ripple gain)\", Vector) = (0, 18, 1, 0)", src);
            StringAssert.Contains("float4 _SunGlintGroups;", src);
            StringAssert.Contains("[branch] if (_SunGlintGroups.x > 0.0)", src);
            StringAssert.Contains("groupTone = GlintGroup(pp, waveSlopeXY, t);", src);
            StringAssert.Contains("lit = lerp(lit, groupTone, groupShare);", src);
            StringAssert.Contains("glintAdd *= lerp(oldCut, groupTone * gain * lerp(gain, 1.0, sunUp), groupShare);", src);
            StringAssert.Contains("[branch] if (_SunGlintGroups.x > 0.0 && _SunElevation > _NightSunCutoff)", src);
            StringAssert.Contains("tip * min(lift, 1.0 - rAmp) * RIPPLE_ADD_CEIL", src);
            StringAssert.Contains("- _SunGlintGroups: {r: 1, g: 17, b: 3.8, a: 2.5}", Mat());
        }
    }
}
