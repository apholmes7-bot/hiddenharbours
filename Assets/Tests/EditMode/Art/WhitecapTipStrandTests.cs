using HiddenHarbours.Art;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.Art.EditMode
{
    public class WhitecapTipStrandTests
    {
        static readonly Vector4 Strands = new Vector4(0.23f, 6f, 2f, -0.02f);

        [Test]
        public void ZeroStrength_PassesThroughTheExactLipField()
        {
            Vector4 off = Strands;
            off.x = 0f;
            Assert.AreEqual(0.67f, WhitecapCrestMath.StrandField(0.67f, 0.8f, float.NaN, off));
        }

        [Test]
        public void SixCellsAlongAndTwoAcross_MoveOneNoiseCellEach()
        {
            Vector2 wp = (6f * Vector2.up + 2f * Vector2.left) / 32f;
            Vector2 uv = WhitecapCrestMath.TipStrandUV(wp, Vector2.up, Vector2.left, 32f, 0.25f, Strands);
            Assert.AreEqual(1f, uv.x);
            Assert.AreEqual(1.25f, uv.y);
        }

        [Test]
        public void AStrandCrossesTheTearAtTheTip_WhileTheMiddleStaysWhole()
        {
            Assert.AreEqual(0.7474f, WhitecapCrestMath.StrandField(0.66f, 0.5f, 0.9f, Strands), 1e-6f);
            Assert.AreEqual(0f, Cover(0.66f, 0.1f));
            Assert.Greater(Cover(0.66f, 0.9f), 0f);
            Assert.AreEqual(1f, Cover(1f, 0.1f));
            Assert.AreEqual(1f, Cover(1f, 0.9f));
        }

        static float Cover(float field, float sample)
        {
            float lipField = WhitecapCrestMath.StrandField(field, 0.5f, sample, Strands);
            WhitecapCrestMath.LipFrayed(1f, 0f, lipField, 0.5f, 0.18f, 0.55f,
                new Vector4(1f, 0.7f, 0.38f, 1f), 0.4f, new Vector4(0.8f, 0.7f, 0.5f, 0.35f), 0.25f,
                new Vector4(1f, 3f, 0.8f, 0.06f), new Vector4(2.5f, 0.2f, 0.15f, 0.2f),
                Vector4.zero, new Vector4(0.3f, 0.03f, 0f, 0f), Vector4.zero,
                new Vector4(0.15f, 0.05f, 0.065f, 0.012f), 0.5f,
                new Vector4(0.05f, 2f, 0.5f, 0.03f), 0.5f, out float cover, out _);
            return cover;
        }
    }
}
