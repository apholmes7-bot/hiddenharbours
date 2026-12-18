using NUnit.Framework;
using HiddenHarbours.Art;

namespace HiddenHarbours.Tests.Art.EditMode
{
    public class PondShadowTests
    {
        [Test]
        public void DisabledAndNightLeaveTheMultiplyAlone()
        {
            Assert.AreEqual(0f, ShadowOnWater.PondReduction(0f, 0f, 1f, 0.4f, 1f));
            Assert.AreEqual(0f, ShadowOnWater.PondReduction(0.56f, 3f, 0f, 0f, 1f));
            Assert.AreEqual(0f, ShadowOnWater.PondReduction(0.56f, 3f, 1f, 0f, 0f));
        }

        [TestCase(0f, 0f)]
        [TestCase(0.4f, 0.4f)]
        [TestCase(0.64f, 0.4f)]
        public void OnlyTheArtCellDefinesTheEdgeAfterTheSingleStencilMultiply(float measured, float visible)
        {
            // All three screen samples must end at the same tone, even on a subpixel boundary.
            float Final(float art, float column) => (1f - visible) *
                ShadowOnWater.PondChannel(0.5f, column, 0.5f, 0.5f, 0.4f, 0.4f, art, measured);
            Assert.AreEqual(0.5f, Final(0f, 0.2f), 1e-6f);
            Assert.AreEqual(0.4f, Final(0.4f, 0f), 1e-6f);
            Assert.AreEqual(0.42f, Final(0.4f, 0.2f), 1e-6f);
            Assert.AreEqual(0.42f, Final(0.64f, 0.2f), 1e-6f);
            Assert.AreEqual(0.45f, Final(0.4f, 1f), 1e-6f);
        }

        [Test]
        public void LowSunAloneIsNotOvercast()
        {
            Assert.AreEqual(0.56f, ShadowOnWater.PondReduction(0.56f, 3f, 1f, 1f, 0f), 1e-6f);
            Assert.AreEqual(0.56f, ShadowOnWater.PondReduction(0.56f, 3f, 0.2f, 0.2f, 0f), 1e-6f);
        }

        [Test]
        public void StrongerOfCloudAndLocalRainGovernsTheRemainingShade()
        {
            const float halfClear = 1f - 0.44f / 8f;
            Assert.AreEqual(halfClear, ShadowOnWater.PondReduction(0.56f, 3f, 0.6f, 0.3f, 0.1f), 1e-6f);
            Assert.AreEqual(halfClear, ShadowOnWater.PondReduction(0.56f, 3f, 1f, 0.9f, 0.5f), 1e-6f);
            Assert.AreEqual(0.56f, ShadowOnWater.PondReduction(0.56f, 0f, 1f, 0.5f, 1f), 1e-6f);
        }
    }
}
