using System;
using HiddenHarbours.Core;
using NUnit.Framework;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>Executable design only, compiled into the test assembly. Integration and its default-off
    /// GameConfig field are parked. The caller would supply WaterLevelAt(clock.TotalSeconds), measured
    /// bed/draught and the authored waterline datum; this proposal never discovers or guesses them.</summary>
    internal static class BuoyTideProposal
    {
        internal static float Offset(bool enabled, float waveOffset, float waterLevel,
            float bedElevation, float draught, float bakedWaterline)
        {
            // Preserve even the sign of zero; do not evaluate missing geometry while disabled.
            if (!enabled) return waveOffset;
            return waveOffset + TidalRide.ScreenRise(
                TidalRide.Waterline(waterLevel, bedElevation, draught), bakedWaterline);
        }
    }

    public sealed class BuoyTideProposalTests
    {
        const float DeepBed = -50f;

        [Test]
        public void Disabled_ReturnsEveryWaveOffsetBitForBit_EvenWithoutGeometry()
        {
            float negativeZero = BitConverter.ToSingle(new byte[] { 0, 0, 0, 128 }, 0);
            foreach (float wave in new[] { negativeZero, 0f, -0.6f, 0.6f, float.NaN,
                float.NegativeInfinity, float.PositiveInfinity })
                CollectionAssert.AreEqual(BitConverter.GetBytes(wave), BitConverter.GetBytes(
                    BuoyTideProposal.Offset(false, wave, float.NaN, float.NaN, float.NaN, float.NaN)));
        }

        [Test]
        public void Flood_AddsHeightProjectionToTheUnchangedWaveOffset()
        {
            float low = BuoyTideProposal.Offset(true, 0.2f, -1f, DeepBed, 0.3f, -1f);
            float high = BuoyTideProposal.Offset(true, 0.2f, 3f, DeepBed, 0.3f, -1f);
            Assert.That(low, Is.EqualTo(0.2f).Within(1e-6f));
            Assert.That(high - low, Is.EqualTo(3.0641778f).Within(1e-6f));
        }

        [Test]
        public void TideIsNotClampedByTheWaveBobLimit()
        {
            float offset = BuoyTideProposal.Offset(true, 0.6f, 4f, DeepBed, 0.3f, 0f);
            Assert.That(offset, Is.EqualTo(3.6641778f).Within(1e-6f));
        }

        [Test]
        public void BakedWaterline_IsAnAuthoredDatum_NotTheFirstSample()
        {
            Assert.That(BuoyTideProposal.Offset(true, 0f, 3f, DeepBed, 0f, 1f),
                Is.EqualTo(1.5320889f).Within(1e-6f));
        }

        [Test]
        public void GroundedWaterline_StopsAtBedPlusDraught()
        {
            float shallow = BuoyTideProposal.Offset(true, 0f, 0f, 0.5f, 0.3f, 0f);
            float lower = BuoyTideProposal.Offset(true, 0f, -2f, 0.5f, 0.3f, 0f);
            Assert.That(shallow, Is.EqualTo(0.6128356f).Within(1e-6f));
            Assert.That(lower, Is.EqualTo(shallow));
        }

        [Test]
        public void UnknownBed_MatchesTheExistingAfloatContract()
        {
            Assert.That(BuoyTideProposal.Offset(true, -0.2f, 2f, float.NegativeInfinity, 0.3f, 0f),
                Is.EqualTo(1.3320889f).Within(1e-6f));
        }

        [Test]
        public void SeekBackAndReload_ReconstructTheSameOffsetWithoutHistory()
        {
            float first = BuoyTideProposal.Offset(true, -0.2f, -1f, DeepBed, 0.3f, 0f);
            for (int i = 0; i < 100; i++)
                BuoyTideProposal.Offset(true, 0.6f, 4f, DeepBed, 0.3f, 0f);
            float restored = BuoyTideProposal.Offset(true, -0.2f, -1f, DeepBed, 0.3f, 0f);
            CollectionAssert.AreEqual(BitConverter.GetBytes(first), BitConverter.GetBytes(restored));
        }

        [Test]
        public void TwoAfloatBodies_WithDifferentDraughtsRiseTogether()
        {
            float small = BuoyTideProposal.Offset(true, 0.1f, 2f, DeepBed, 0.1f, 0f);
            float large = BuoyTideProposal.Offset(true, 0.1f, 2f, DeepBed, 1.4f, 0f);
            Assert.That(small, Is.EqualTo(1.6320889f).Within(1e-6f));
            Assert.That(large, Is.EqualTo(small).Within(1e-6f));
        }

        [Test]
        public void DisabledAfterEnabled_ReturnsTheOriginalWavePose()
        {
            BuoyTideProposal.Offset(true, 0.2f, 3f, DeepBed, 0.3f, 0f);
            Assert.That(BuoyTideProposal.Offset(false, 0.2f, 3f, DeepBed, 0.3f, 0f), Is.EqualTo(0.2f));
        }
    }
}
