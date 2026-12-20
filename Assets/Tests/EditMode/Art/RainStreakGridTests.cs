using HiddenHarbours.Art;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.Art.EditMode
{
    public sealed class RainStreakGridTests
    {
        [TestCase(1, 7)]
        [TestCase(2, 7)]
        [TestCase(1, 8)]
        [TestCase(2, 8)]
        [TestCase(5, 19)]
        public void WholeSpriteEdgesStayOnTheWaterGrid(int columns, int rows)
        {
            Assert.AreEqual(32, AmbientParticleMath.RainPpu);
            Vector2 half = new Vector2(columns, rows) * 0.5f;
            for (int i = -8; i <= 8; i++)
            {
                Vector2 p = new Vector2(-84f, 22f) + new Vector2(i, -i) / 256f;
                Vector2 centre = AmbientParticleMath.RainSpriteCentre(p, columns, rows) * 32f;
                Vector2 corner = centre - half;
                Assert.AreEqual(Mathf.Floor(corner.x), corner.x);
                Assert.AreEqual(Mathf.Floor(corner.y), corner.y);
                Assert.LessOrEqual(Mathf.Abs(centre.x - p.x * 32f), 0.5f);
                Assert.LessOrEqual(Mathf.Abs(centre.y - p.y * 32f), 0.5f);
            }
        }

        [Test]
        public void OneCellUsesTheSameFloorAsTheWaterAcrossZero()
        {
            Vector2 p = new Vector2(-0.001f, 0f);
            Assert.AreEqual(new Vector2(-0.5f, 0.5f) / 32f, AmbientParticleMath.RainSpriteCentre(p, 1, 1));
        }

        [Test]
        public void ZeroContrastKeepsTheOriginalStrokeOpacity()
        {
            float width = RainConfig.Default.Size * AmbientParticleMath.RainPpu;
            Assert.AreEqual(width / (1f + width), AmbientParticleMath.RainStreakInk(width, 0f));
        }

        [Test]
        public void ContrastRecoversOnlyTheMissingOpacity()
        {
            Assert.AreEqual(0f, AmbientParticleMath.RainStreakInk(0f, 1f));
            Assert.AreEqual(0.75f, AmbientParticleMath.RainStreakInk(1f, 0.5f));
            Assert.AreEqual(0.875f, AmbientParticleMath.RainStreakInk(3f, 0.5f));
            Assert.AreEqual(1f, AmbientParticleMath.RainStreakInk(3f, 1f));
        }

        [TestCase(0f, 8, 0)]
        [TestCase(2f, 8, 1)]
        [TestCase(-2f, 8, -1)]
        [TestCase(4f, 8, 2)]
        [TestCase(4f, 15, 4)]
        [TestCase(28f, 8, 7)]
        [TestCase(-28f, 8, -7)]
        [TestCase(2f, 1, 0)]
        public void HeadStepsDownwindWithinTheConnectedStroke(float sideways, int rows, int expected)
        {
            Assert.AreEqual(expected, AmbientParticleMath.RainRun(new Vector2(sideways, -14f), rows));
        }
    }
}
