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

        [TestCase(0f, 0f)]
        [TestCase(0.56f, 0.56f)]
        [TestCase(1f, 1f)]
        public void BrookAboveEbbKeepsItsOwnToneThroughSpringHigh(float relief, float reduction)
        {
            float Final(float level) => 0.6f * ShadowOnWater.PondChannel(0.5f, 0.2f, relief, reduction,
                0.4f, 0.4f, 0.64f, 0.64f, level, 2.2f, 0.62f, 1f, 1f, 1f, 0.4f);
            Assert.AreEqual(0.376f, Final(1f), 1e-6f);
            Assert.AreEqual(0.376f, Final(2.2f), 1e-6f);
            Assert.AreEqual(0.3f, Final(3f), 1e-6f);
        }

        [Test]
        public void RainKeepsOneLocalCrownAndReleasesTheLongProjection()
        {
            float Final(float local, float rain, float reach, float art, float screen) =>
                (1f - screen) * ShadowOnWater.PondChannel(0.5f, 0.2f, 0.56f, 1f, 0.4f, 0.4f,
                    art, screen, 3f, 2.2f, 0.62f, rain, 0.52f, reach, local);
            Assert.AreEqual(0.396f, Final(0.4f, 1f, 0.16f, 0f, 0f), 1e-6f);
            Assert.AreEqual(0.396f, Final(0.64f, 1f, 0.16f, 0.4f, 0.4f), 1e-6f);
            Assert.AreEqual(0.48f, Final(0.4f, 0.01f, 0.16f, 0f, 0f), 1e-6f);
            Assert.AreEqual(0.5f, Final(0f, 1f, 0.16f, 0.4f, 0.4f), 1e-6f);
            Assert.AreEqual(0.5f, Final(0.4f, 0f, 0.16f, 0.4f, 0.4f), 1e-6f);
            Assert.AreEqual(0.5f, Final(0.4f, 1f, 0f, 0.4f, 0.4f), 1e-6f);
        }

        [Test]
        public void LightRainCannotWeakenOrStackOnAnExistingCrown()
        {
            // At 1% rain the local crown keeps 10%. The longer cast still keeps half.
            float result = ShadowOnWater.PondChannel(0.5f, 0.2f, 0.5f, 0.5f, 0.4f, 0.4f,
                0.4f, 0f, 3f, 2.2f, 0.62f, 0.01f, 0.52f, 0.1f, 0.4f);
            Assert.AreEqual(0.42f, result, 1e-6f);
        }

        [Test]
        public void ZeroKeepsPreserveThePreviousPondResultEvenWithCoverage()
        {
            float original = ShadowOnWater.PondChannel(0.5f, 0.2f, 0.5f, 0.5f, 0.4f, 0.4f, 0.4f, 0.4f);
            Assert.AreEqual(original, ShadowOnWater.PondChannel(0.5f, 0.2f, 0.5f, 0.5f,
                0.4f, 0.4f, 0.4f, 0.4f, 1f, 2.2f, 0f, 1f, 0f, 0.16f, 0.4f));
            Assert.AreEqual(0.5f, ShadowOnWater.PondChannel(0.5f, 0.2f, 0f, 0f,
                0.4f, 0.4f, 0.4f, 0.4f, 3f, 2.2f, 0.62f, 1f, 0.52f, 0.16f, 0.4f));
        }

        [Test]
        public void ShortCrownStaysOnTheTrunkAndPreservesDepth()
        {
            var foot = new UnityEngine.Vector3(-12f, 24f, -1f);
            var tip = foot + new UnityEngine.Vector3(4f, 8f, 1f);
            var projection = ShadowOnWater.CanopyProjection(foot, 0.25f);
            Assert.AreEqual(foot, projection.MultiplyPoint3x4(foot));
            Assert.AreEqual(foot + new UnityEngine.Vector3(2f, 2f, 1f), projection.MultiplyPoint3x4(tip));
            Assert.AreEqual(tip, ShadowOnWater.CanopyProjection(foot, 1f).MultiplyPoint3x4(tip));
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
