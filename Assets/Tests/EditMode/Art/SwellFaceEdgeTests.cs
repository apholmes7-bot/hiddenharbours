using HiddenHarbours.Art;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.Art.EditMode
{
    public class SwellFaceEdgeTests
    {
        static readonly Vector4 Edge = new Vector4(1f, 0.01f, 6f, 1f);
        static readonly Vector3 Blue = new Vector3(-0.0114f, 0f, 0.0299f); // zero Rec.601 luma

        static Vector3 Delta(Vector3 rgb, float ripple, Vector4 edge) =>
            WaterRipple.FaceEdgeDelta(rgb, ripple, 0.08f, 0.78f, 0.35f, 0.35f, edge);

        [Test]
        public void Off_DeepCentre_AndBrightWater_AreExact()
        {
            Assert.AreEqual(Vector3.zero, Delta(Blue, 0f, new Vector4(0f, Edge.y, Edge.z, Edge.w)));
            Assert.AreEqual(Vector3.zero, Delta(Blue - Vector3.one * 0.03f, 0f, Edge));
            Assert.AreEqual(Vector3.zero, Delta(Blue + Vector3.one * 0.03f, 0f, Edge));
            Assert.AreEqual(Vector3.zero, Delta(Vector3.zero, 0f, Edge));
        }

        [Test]
        public void RipplesCrossingBlack_KeepOneFaceTone_AndTheirValue()
        {
            Vector3 full = WaterPaletteGrade.CapSaturation((Blue + Vector3.one * 0.004f) * 20f, 0.78f)
                         - Vector3.one * 0.08f;
            for (int i = 0; i <= 6; i++)
            foreach (float ripple in new[] { -0.004f, 0.004f })
            {
                float broad = (i - 3) * Edge.y / 3f;
                Vector3 rgb = Blue + Vector3.one * (broad + ripple + 1e-4f);
                Vector3 old = WaterPaletteGrade.ScaleToLuminance(rgb, WaterPaletteGrade.Luminance(rgb), 0.08f);
                Vector3 oldHue = WaterPaletteGrade.CapSaturation(old, 0.78f) - Vector3.one * 0.08f;
                Vector3 delta = Delta(rgb, ripple, Edge);
                Assert.AreEqual(0f, WaterPaletteGrade.Luminance(delta), 1e-7f);
                Assert.Less((oldHue * (0.35f * 0.65f) + delta - full * (i / 6f * 0.35f * 0.65f)).magnitude, 1e-6f);
            }
        }
    }
}
