using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class PorpoiseWaterlineTests
    {
        [Test]
        public void HeightShaderCompiles()
        {
            var shader = Resources.Load<Shader>("SwimmerWaterline");
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));
        }

        [TestCase(-2)]
        [TestCase(0)]
        [TestCase(2)]
        public void FrontBehindAndBesideDory(float tide)
        {
            const float y = -66;
            int dory = YSortSprite.OrderFor(y, SortingBands.DecorBase, SortingBands.OrdersPerMetre,
                SortingBands.DecorFloor, SortingBands.DecorCeiling);
            foreach (float along in new[] { -1f, 0, 1f })
            {
                int back = SwimmerPicture.Order(y + along);
                Assert.AreEqual(dory - 4 * along, back);
                float doryY = y + TidalRide.ScreenRise(tide, 0);
                float animalY = y + along + TidalRide.ScreenRise(tide, 0);
                Assert.AreEqual(along, animalY - doryY, .00001);
            }
            Assert.AreEqual(-3, SortingBands.Sea + 2);
        }

        [TestCase(0f)]
        [TestCase(.3f)]
        [TestCase(.6f)]
        public void EveryRollFrameRidesSwellWithoutLosingItsBack(float wave)
        {
            var clip = PorpoiseScheduleTests.Place.Species.Roll;
            for (int f = 0; f < clip.Depth.Length; f++)
            {
                float depth = (float)clip.Depth[f];
                Assert.Zero(SwimmerPicture.Shift(depth, depth));
                Assert.AreEqual(-Mathf.RoundToInt(.2f * 32 * IsoGround.HeightScale),
                    32 * SwimmerPicture.Shift(depth + .2f, depth));
                float pivot = TidalRide.ScreenRise(wave, 0);
                float top = pivot + TidalRide.ScreenRise((float)clip.Up[f], 0);
                Assert.AreEqual(f >= 2 && f <= 5, top - pivot >= .10f * IsoGround.HeightScale);
            }
        }
    }
}
