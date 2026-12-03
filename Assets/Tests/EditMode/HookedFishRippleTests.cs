using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The rings a hooked fish leaves on the water.</b> Each ring is born at a world point, stays on that point
    /// while she moves on, steps through its frames and ends. Nothing follows her or turns with her (owner,
    /// 2026-12-03: "an ellipse shaped ripple which follows the fish and only rotates").
    /// </summary>
    public class HookedFishRippleTests
    {
        private const float FrameSeconds = 0.125f;
        private const int Frames = 4;

        [Test]
        public void ARing_IsBornAtItsPoint_AndStaysThere_ThroughEveryFrame_ThenEnds()
        {
            var trail = new SurfaceRippleTrail(4);
            var born = new Vector2(2.5f, -1.25f);
            trail.Birth(born, 10f);

            for (int f = 0; f < Frames; f++)
            {
                float now = 10f + (f + 0.5f) * FrameSeconds;
                Assert.IsTrue(trail.TryGet(0, now, FrameSeconds, Frames, out Vector2 at, out int frame), $"frame {f}");
                Assert.AreEqual(born, at, "the ring moved off the point it was born at");
                Assert.AreEqual(f, frame, "the ring steps one whole frame at a time");
            }
            Assert.IsFalse(trail.TryGet(0, 10f + Frames * FrameSeconds, FrameSeconds, Frames, out _, out _),
                           "the ring outlived its last frame");
            Assert.IsFalse(trail.TryGet(0, 10f, FrameSeconds, Frames, out _, out _), "an ended ring came back");
            Assert.IsFalse(trail.AnyLive(10f + Frames * FrameSeconds, FrameSeconds, Frames));
        }

        [Test]
        public void AMovingFish_LeavesATrailOfRings_EachOnItsOwnPoint_NoneFollowingHer()
        {
            var trail = new SurfaceRippleTrail(8);
            const float interval = 0.19f;   // just under the 10 steps between births, clear of float noise
            var births = new System.Collections.Generic.List<Vector2>();
            for (int step = 0; step <= 30; step++)
            {
                float now = step * 0.02f;
                Vector2 fish = new Vector2(1f + 0.1f * step, -0.5f + 0.03f * step);
                if (trail.TryBirth(fish, now, interval)) births.Add(fish);
            }
            Assert.That(births.Count, Is.EqualTo(4), "a ring every interval (0, 0.2, 0.4, 0.6 s), not every frame");

            // At 0.62 s she is far on; every ring still on the water is where she WAS when it was born.
            int live = 0;
            for (int slot = 0; slot < trail.Capacity; slot++)
            {
                if (!trail.TryGet(slot, 0.62f, FrameSeconds, Frames, out Vector2 at, out _)) continue;
                live++;
                Assert.That(births.Contains(at), $"slot {slot} is at {at}, a point she was never born a ring at");
            }
            Assert.That(live, Is.EqualTo(3), "the 0 s ring has played out (0.5 s life); the other three remain");
        }

        [Test]
        public void TryBirth_WaitsOutTheInterval_AndANonPositiveIntervalBearsNone()
        {
            var trail = new SurfaceRippleTrail(2);
            Assert.IsTrue(trail.TryBirth(Vector2.zero, 0f, 0.5f), "the first ring is born at once");
            Assert.IsFalse(trail.TryBirth(Vector2.one, 0.49f, 0.5f));
            Assert.IsTrue(trail.TryBirth(Vector2.one, 0.5f, 0.5f));
            Assert.IsFalse(new SurfaceRippleTrail(2).TryBirth(Vector2.one, 0f, 0f));
        }

        [Test]
        public void PastItsCapacity_ANewRingTakesTheOldestsSlot_AndClearEndsThemAll()
        {
            var trail = new SurfaceRippleTrail(2);
            trail.Birth(new Vector2(1f, 0f), 0f);
            trail.Birth(new Vector2(2f, 0f), 0.01f);
            trail.Birth(new Vector2(3f, 0f), 0.02f);
            Assert.IsTrue(trail.TryGet(0, 0.03f, FrameSeconds, Frames, out Vector2 a, out _));
            Assert.AreEqual(new Vector2(3f, 0f), a, "the newest took the oldest's slot");
            Assert.IsTrue(trail.TryGet(1, 0.03f, FrameSeconds, Frames, out Vector2 b, out _));
            Assert.AreEqual(new Vector2(2f, 0f), b);
            trail.Clear();
            Assert.IsFalse(trail.AnyLive(0.03f, FrameSeconds, Frames));
            Assert.IsTrue(trail.TryBirth(Vector2.zero, 0.03f, 10f), "a clear forgets the last birth");
        }

        [Test]
        public void FrameAt_IsWholeSteppedFrames_ClampedToTheEnd()
        {
            Assert.AreEqual(0, SurfaceRippleTrail.FrameAt(-1f, FrameSeconds, Frames));
            Assert.AreEqual(0, SurfaceRippleTrail.FrameAt(0.124f, FrameSeconds, Frames));
            Assert.AreEqual(1, SurfaceRippleTrail.FrameAt(0.125f, FrameSeconds, Frames));
            Assert.AreEqual(3, SurfaceRippleTrail.FrameAt(0.49f, FrameSeconds, Frames));
            Assert.AreEqual(Frames, SurfaceRippleTrail.FrameAt(9f, FrameSeconds, Frames));
        }

        [Test]
        public void TheShippedLook_DrawsTheRings_FromTheCurrentWatersOpenRingFrames()
        {
            PlayerRodLookDef look = Resources.Load<PlayerRodLookDef>(PlayerRodLookDef.ResourcesPath);
            Assert.IsNotNull(look, PlayerRodLookDef.ResourcesPath);
            Assert.IsTrue(look.IsValid(out string why), why);
            Assert.IsTrue(look.DrawsRipples, "the shipped look still draws the old swirl");
            Assert.That(look.RippleFirstFrame, Is.GreaterThan(0), "the rings must skip the splash's column and crown");
            Assert.That(look.SplashFrames.Length - look.RippleFirstFrame, Is.GreaterThanOrEqualTo(2),
                        "a ring needs at least two stepped frames to spread and fade");
            for (int i = look.RippleFirstFrame; i < look.SplashFrames.Length; i++)
                Assert.IsNotNull(look.SplashFrames[i], $"ring frame {i} is empty");
            Assert.That(look.RippleWorkingSeconds, Is.LessThanOrEqualTo(look.RippleCalmSeconds),
                        "she should ring the water faster when she pulls than when she holds");
        }

        [Test]
        public void ALookWhoseRingsStartPastTheSplash_IsRefused()
        {
            var look = ScriptableObject.CreateInstance<PlayerRodLookDef>();
            try
            {
                look.LandLiftSeconds = 1f;
                look.SplashFrames = new Sprite[2];
                look.SplashFps = 10f;
                look.RippleFps = 8f;
                look.RippleCount = 2;
                look.RippleFirstFrame = 2;
                Assert.IsFalse(look.DrawsRipples);
                Assert.IsFalse(look.IsValid(out string why));
                StringAssert.Contains("ripples", why);
            }
            finally { Object.DestroyImmediate(look); }
        }
    }
}
