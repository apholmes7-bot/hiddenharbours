using HiddenHarbours.Art;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class FenceStripTests
    {
        [TestCase("picketPanel")]
        [TestCase("picketGate")]
        [TestCase("postRail")]
        [TestCase("splitRail")]
        [TestCase("hedgeRun")]
        [TestCase("stoneWall")]
        [TestCase("wireFence")]
        public void OnlyDiagonalRunsCrossRows(string key)
        {
            for (int d = 0; d < 8; d++)
            {
                float slope = FenceStrip.GroundSlope($"Yard_{key}_d{d}");
                float sign = d % 2 == 0 ? 0f : d % 4 == 1 ? -1f : 1f;
                Assert.AreEqual(sign * IsoGround.GroundDepthScale, slope);
            }
        }

        [Test]
        public void LightStationAnglesArePlanDegrees()
        {
            Assert.AreEqual(0f, FenceStrip.GroundSlope("PicketPanel_fresh_a90"));
            Assert.AreEqual(0f, FenceStrip.GroundSlope("PicketPanel_fresh_a00"));
            Assert.AreEqual(0f, FenceStrip.GroundSlope("Yard_fenceCorner_d1"));
            Assert.AreEqual(Mathf.Tan(30 * Mathf.Deg2Rad) * IsoGround.GroundDepthScale,
                FenceStrip.GroundSlope("PicketPanel_weathered_a30"), 0.0001f);
        }

        [Test]
        public void OppositeEndsOfOneFarmPanelStraddleTheSameWalker()
        {
            const float centre = 21.966f;
            int walker = YSortSprite.OrderFor(21.99f, SortingBands.DecorBase, SortingBands.OrdersPerMetre,
                SortingBands.DecorFloor, SortingBands.DecorCeiling);
            float slope = FenceStrip.GroundSlope("Yard_picketPanel_d1");
            Assert.Less(FenceStrip.ColumnOrder(centre, -0.45f, slope), walker);
            Assert.Greater(FenceStrip.ColumnOrder(centre, 0.65f, slope), walker);
        }
    }
}
