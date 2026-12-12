using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The hooked fish's read while she fights deep, headless: her shape's head sits under the line's water
    /// point (lowered only by her depth), it is drawn along her heading and never turned, the rings are thrown
    /// on a fixed beat of the fight's own clock, and the wall-time frame a recording steps at is the capture's.
    /// </summary>
    public class HookedFishReadTests
    {
        private const float Squash = 0.6427876f;   // sin 40°, IsoGround.GroundDepthScale

        [Test]
        public void HeadPoint_IsStraightUnderTheLineEntry_LoweredByDepthSeenInThreeQuarterView()
        {
            var entry = new Vector2(208.8f, 5.6f);
            Vector2 head = HookedFishShade.HeadPoint(entry, 0.25f, IsoGround.HeightScale);
            Assert.AreEqual(entry.x, head.x, 1e-5f, "never beside the line: straight under it");
            Assert.AreEqual(entry.y - 0.25f * IsoGround.HeightScale, head.y, 1e-5f);
            Assert.AreEqual(entry, HookedFishShade.HeadPoint(entry, 0f, IsoGround.HeightScale),
                "at no depth her mouth is at the water point");
            Assert.AreEqual(entry, HookedFishShade.HeadPoint(entry, -1f, IsoGround.HeightScale),
                "a negative depth is no depth");
        }

        [Test]
        public void HeadPoint_DoesNotDependOnTime_NothingOrbits()
        {
            var entry = new Vector2(3f, -2f);
            Vector2 a = HookedFishShade.HeadPoint(entry, 0.3f, IsoGround.HeightScale);
            Vector2 b = HookedFishShade.HeadPoint(entry, 0.3f, IsoGround.HeightScale);
            Assert.AreEqual(a, b);
        }

        [Test]
        public void HeadingCell_ReadsTheGroundDirection_AndAZeroDirectionIsEast()
        {
            Assert.AreEqual(0, HookedFishShade.HeadingCell(Vector2.right, Squash));
            Assert.AreEqual(HookedFishShade.HeadingCells / 4, HookedFishShade.HeadingCell(Vector2.up, Squash));
            Assert.AreEqual(HookedFishShade.HeadingCells / 2, HookedFishShade.HeadingCell(Vector2.left, Squash));
            Assert.AreEqual(3 * HookedFishShade.HeadingCells / 4, HookedFishShade.HeadingCell(Vector2.down, Squash));
            Assert.AreEqual(0, HookedFishShade.HeadingCell(Vector2.zero, Squash));
            // A screen diagonal squashed by the view is the ground's 45°: (1, sin40) on screen.
            Assert.AreEqual(2, HookedFishShade.HeadingCell(new Vector2(1f, Squash), Squash));
        }

        [Test]
        public void Inside_TheShapeRunsBackFromTheHead_AtItsLengthAndWidth()
        {
            const float L = 16f, W = 5f;
            // Facing east: the body lies west of the head.
            Assert.IsTrue(HookedFishShade.Inside(-8f, 0f, L, W, 0, Squash), "mid-body");
            Assert.IsFalse(HookedFishShade.Inside(2f, 0f, L, W, 0, Squash), "nothing ahead of her mouth");
            Assert.IsFalse(HookedFishShade.Inside(-17f, 0f, L, W, 0, Squash), "nothing past her tail");
            Assert.IsFalse(HookedFishShade.Inside(-8f, 4f, L, W, 0, Squash), "no wider than she is");
            // Count her length along the axis: the shape is as long as asked, to a pixel.
            int run = 0;
            for (int x = -30; x < 30; x++) if (HookedFishShade.Inside(x + 0.5f, 0f, L, W, 0, Squash)) run++;
            Assert.That(run, Is.InRange((int)L - 2, (int)L), "her length in pixels");
        }

        [Test]
        public void Inside_FacingNorth_IsForeshortenedByTheView()
        {
            const float L = 20f, W = 6f;
            int north = HookedFishShade.HeadingCells / 4;
            int rows = 0;
            for (int y = -40; y < 40; y++) if (HookedFishShade.Inside(0.5f, y + 0.5f, L, W, north, Squash)) rows++;
            Assert.That(rows, Is.InRange(Mathf.FloorToInt(L * Squash) - 2, Mathf.CeilToInt(L * Squash) + 1),
                "a fish lying on the water pointing away is drawn sin 40° as long");
        }

        [Test]
        public void HookedRings_AreThrownOnAFixedBeatOfTheFightClock()
        {
            const float period = 1.1f;
            Assert.AreEqual(0, RodPresenterMath.ChurnBeat(0.5, period));
            Assert.AreEqual(1, RodPresenterMath.ChurnBeat(1.15, period));
            Assert.AreEqual(2, RodPresenterMath.ChurnBeat(2.3, period));
            Assert.AreEqual(0, RodPresenterMath.ChurnBeat(5.0, 0f), "a zero period throws none");
        }

        [Test]
        public void ShippedFeel_HasHookedReadTunables()
        {
            FishFeelSettings d = FishFeelSettings.Default;
            Assert.Greater(d.HookedRingPeriodSeconds, 0f);
            Assert.GreaterOrEqual(d.HookedShadeDepthM, 0f);
            Assert.That(d.HookedShadeWidthOfLength, Is.InRange(0.05f, 1f));
            Assert.Greater(d.HookedShadeFallbackLengthM, 0f);
            Assert.Greater(d.HookedShadeColor.a, 0f);
        }

        [Test]
        public void WallFrame_UnderACapture_IsTheCaptureStep_ElseTheUnscaledDelta()
        {
            Assert.AreEqual(1f / 60f, WallFrame.Pick(1f / 60f, 0.275f), 1e-7f,
                "a capture that renders at 4 frames a second still moves 1/60 s a frame");
            Assert.AreEqual(0.013f, WallFrame.Pick(0f, 0.013f), 1e-7f, "live: the real frame");
        }
    }
}
