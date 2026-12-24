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

        // What the tide and the swell do to the picture is tested on the host, in PorpoiseHostPlayTests.
        [Test]
        public void FrontBehindAndBesideDory()
        {
            const float y = -66;
            int dory = YSortSprite.OrderFor(y, SortingBands.DecorBase, SortingBands.OrdersPerMetre,
                SortingBands.DecorFloor, SortingBands.DecorCeiling);
            foreach (float along in new[] { -1f, 0, 1f })
            {
                int back = SwimmerPicture.Order(y + along);
                Assert.AreEqual(dory - 4 * along, back);
            }
            Assert.AreEqual(-3, SortingBands.Sea + 2);
        }

        [Test]
        public void EveryRollFrameSitsAtItsDepthAndFourOfThemShowABack()
        {
            var clip = PorpoiseScheduleTests.Place.Species.Roll;
            for (int f = 0; f < clip.Depth.Length; f++)
            {
                float depth = (float)clip.Depth[f];
                Assert.Zero(SwimmerPicture.Shift(depth, depth));
                Assert.AreEqual(-Mathf.RoundToInt(.2f * 32 * IsoGround.HeightScale),
                    32 * SwimmerPicture.Shift(depth + .2f, depth));
                Assert.AreEqual(f >= 2 && f <= 5, clip.Up[f] >= .10f);
            }
        }
    }
}
