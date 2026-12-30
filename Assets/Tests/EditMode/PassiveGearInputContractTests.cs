using System.Collections.Generic;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using NUnit.Framework;

namespace HiddenHarbours.Tests.EditMode
{
    // Characterize existing arithmetic, including unsafe edges. See the input contract before
    // changing an assertion: overflow and nonfinite acceptance are observations, not desired policy.
    public class PassiveGearInputContractTests
    {
        private const string TrapId = "trap.fixture";
        private const string BaitId = "bait.fixture";

        [TestCase(-1f, 1f, false)]
        [TestCase(0f, 0f, false)]
        [TestCase(0f, -1f, false)]
        [TestCase(0.5f, 1f, false)]
        [TestCase(1f, 1f, true)]
        [TestCase(2f, 1f, true)]
        [TestCase(float.Epsilon, 0f, true)]
        [TestCase(float.Epsilon, -1f, true)]
        [TestCase(float.MaxValue, float.MaxValue, true)]
        public void FiniteDepth_UsesInclusivePositiveMinimum_OrStrictSubmergence(
            float depth, float minimum, bool expected)
            => Assert.AreEqual(expected, TrapPlacement.IsDeepEnough(depth, minimum));

        [TestCase(float.NaN, 1f, false)]
        [TestCase(float.PositiveInfinity, 1f, true)]
        [TestCase(float.NegativeInfinity, 1f, false)]
        [TestCase(1f, float.NaN, true)]
        [TestCase(1f, float.NegativeInfinity, true)]
        [TestCase(1f, float.PositiveInfinity, false)]
        [TestCase(float.PositiveInfinity, float.PositiveInfinity, true)]
        public void LegacyNonfiniteDepth_IsAComparison_NotAValidityCheck(
            float depth, float minimum, bool expected)
            => Assert.AreEqual(expected, TrapPlacement.IsDeepEnough(depth, minimum));

        [Test]
        public void FiniteSamples_CanOverflowDuringDepthSubtraction()
        {
            float depth = TidalExposure.WaterDepth(float.MaxValue, -float.MaxValue);
            Assert.AreEqual(float.PositiveInfinity, depth);
            Assert.IsTrue(TrapPlacement.IsDeepEnough(depth, 1f));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PotAddition_AcceptsTheExactRepresentableMaximum(bool existing)
        {
            var save = new SaveData { PotStock = new List<PotStock>() };
            if (existing) save.PotStock.Add(new PotStock(TrapId, int.MaxValue - 1));
            var stock = save.PotStock;
            Assert.AreEqual(int.MaxValue, PotLocker.AddOwned(save, TrapId, existing ? 1 : int.MaxValue));
            Assert.AreSame(stock, save.PotStock);
            Assert.AreEqual(1, stock.Count);
            Assert.AreEqual(int.MaxValue, stock[0].Count);
            Assert.AreEqual(int.MaxValue, PotLocker.AvailableCount(save, TrapId, 0));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void PotAddition_NonpositiveGrantLeavesTheMaximumIntact(int grant)
        {
            var save = new SaveData { PotStock = new List<PotStock> { new PotStock(TrapId, int.MaxValue) } };
            Assert.AreEqual(0, PotLocker.AddOwned(save, TrapId, grant));
            Assert.AreEqual(1, save.PotStock.Count);
            Assert.AreEqual(int.MaxValue, save.PotStock[0].Count);
        }

        [Test]
        public void LegacyPotOverflow_WrapsAndMutatesTheExistingRow()
        {
            var save = new SaveData { PotStock = new List<PotStock> { new PotStock(TrapId, int.MaxValue) } };
            Assert.AreEqual(int.MinValue, PotLocker.AddOwned(save, TrapId, 1));
            Assert.AreEqual(1, save.PotStock.Count);
            Assert.AreEqual(int.MinValue, save.PotStock[0].Count);
            Assert.AreEqual(int.MinValue, PotLocker.AvailableCount(save, TrapId, 0));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BaitAddition_AcceptsTheExactRepresentableMaximum(bool existing)
        {
            var save = new SaveData { BaitStock = new List<BaitStock>() };
            if (existing) save.BaitStock.Add(new BaitStock(BaitId, int.MaxValue - 1));
            var stock = save.BaitStock;
            Assert.AreEqual(1, StartingBait.Grant(save, new[] { Grant(existing ? 1 : int.MaxValue) }));
            Assert.AreSame(stock, save.BaitStock);
            Assert.AreEqual(1, stock.Count);
            Assert.AreEqual(int.MaxValue, stock[0].Count);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LegacyBaitOverflow_WrapsAcrossExistingOrRepeatedGrantRows(bool existing)
        {
            var save = new SaveData { BaitStock = new List<BaitStock>() };
            if (existing) save.BaitStock.Add(new BaitStock(BaitId, int.MaxValue));
            var grants = existing ? new[] { Grant(1) } : new[] { Grant(int.MaxValue), Grant(1) };
            Assert.AreEqual(existing ? 1 : 2, StartingBait.Grant(save, grants));
            Assert.AreEqual(1, save.BaitStock.Count);
            Assert.AreEqual(int.MinValue, save.BaitStock[0].Count);
        }

        [TestCase(1, int.MinValue)]
        [TestCase(2, int.MaxValue)]
        public void Availability_AtAndBeyondTheRepresentableDebtBoundary(int deployed, int expected)
        {
            var save = new SaveData { PotStock = new List<PotStock>(), PlacedTraps = new List<PlacedTrapDto>() };
            for (int i = 0; i < deployed; i++)
                save.PlacedTraps.Add(new PlacedTrapDto { InstanceId = "wet." + i, TrapDefId = TrapId });
            Assert.AreEqual(expected, PotLocker.AvailableCount(save, TrapId, int.MaxValue));
            Assert.AreEqual(0, save.PotStock.Count);
            Assert.AreEqual(deployed, save.PlacedTraps.Count);
        }

        [TestCase(0u, 60f)]
        [TestCase(0x80000000u, 100f)]
        [TestCase(0xc0000000u, 120f)]
        public void SizeWindow_ReversedEndpointsAreSorted_BeforeInterpolation(uint hash, float expected)
        {
            Assert.AreEqual(expected, DeckWork.SizeMm(hash, 140f, 60f));
            Assert.AreEqual(expected, DeckWork.SizeMm(hash, 60f, 140f));
            Assert.AreEqual(60f, DeckWork.SizeMm(hash, 60f, 60f));
        }

        private static StartingBait.BaitGrant Grant(int count)
            => new StartingBait.BaitGrant { BaitId = BaitId, Count = count };
    }
}
