using System.Collections.Generic;
using HiddenHarbours.World;
using NUnit.Framework;

namespace HiddenHarbours.Tests.World.EditMode
{
    /// <summary>
    /// The arithmetic behind the tavern's clips (<see cref="TavernClipSchedule"/>): a turn of seated or standing
    /// clips, the keeper's round behind the bar, and the band's frame from the music's phase. Pure functions of the
    /// clock and a key, so each is checked here without a scene or a skin.
    /// </summary>
    public class TavernClipScheduleTests
    {
        /// <summary>Clip lengths as the tavern kit's index gives them (frames x ms).</summary>
        readonly struct KitLengths : TavernClipSchedule.IClipLengths
        {
            static readonly Dictionary<string, (float seconds, bool loop)> Clips = new Dictionary<string, (float, bool)>
            {
                { "sitIdle", (6 * 0.25f, true) },
                { "drinkSeated", (24 * 0.110f, false) },
                { "toast", (26 * 0.100f, false) },
                { "talkSeated", (16 * 0.140f, true) },
                { "barWipe", (16 * 0.110f, true) },
                { "barPickUpCloth", (10 * 0.100f, false) },
                { "barPutDownCloth", (10 * 0.100f, false) },
                { "barPour", (16 * 0.120f, true) },
                { "barPickUpJug", (14 * 0.100f, false) },
                { "barPutDownJug", (14 * 0.100f, false) },
                { "barServe", (16 * 0.100f, false) },
            };

            public bool TryClip(string stateKey, out float seconds, out bool loop)
            {
                seconds = 0f;
                loop = false;
                if (stateKey == null || !Clips.TryGetValue(stateKey, out var c)) return false;
                seconds = c.seconds;
                loop = c.loop;
                return true;
            }
        }

        static NpcClipChoice Choice(string key, float weight) => new NpcClipChoice { StateKey = key, Weight = weight };

        [Test]
        public void ATurn_IsAPureFunctionOfTheClockAndTheKey()
        {
            var rotation = new NpcClipRotation
            {
                TurnSeconds = 8f,
                Clips = new[] { Choice("drinkSeated", 2f), Choice("toast", 1f), Choice("talkSeated", 1f), Choice("", 1f) },
            };
            var lengths = new KitLengths();
            for (double t = 1000d; t < 1200d; t += 0.37d)
            {
                bool a = rotation.TryAt(t, 0xC0FFEEu, in lengths, out string ka, out float sa, out _);
                bool b = rotation.TryAt(t, 0xC0FFEEu, in lengths, out string kb, out float sb, out _);
                Assert.AreEqual(a, b);
                Assert.AreEqual(ka, kb);
                Assert.AreEqual(sa, sb);
            }
        }

        [Test]
        public void EveryWeightedChoice_IsPicked_AndANeverDrawnClipNeverIs()
        {
            var clips = new[] { Choice("drinkSeated", 1f), Choice("toast", 1f), Choice("talkSeated", 1f), Choice("cardsSeated", 5f) };
            var lengths = new KitLengths();
            var seen = new HashSet<int>();
            for (int turn = 0; turn < 400; turn++)
            {
                int pick = TavernClipSchedule.PickTurn(clips, 8f, turn * 8d + 1d, 77u, in lengths, out _);
                Assert.AreNotEqual(3, pick, "cardsSeated is not drawn by this figure and was picked");
                seen.Add(pick);
            }
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, seen);
        }

        [Test]
        public void AOneShot_PlaysOnceFromTheTurnsStart_ThenTheRestingPose()
        {
            Assert.IsTrue(TavernClipSchedule.TryTurnScrub(0d, 8f, 2.64f, false, out float s0));
            Assert.AreEqual(0f, s0);
            Assert.IsTrue(TavernClipSchedule.TryTurnScrub(1.32d, 8f, 2.64f, false, out float half));
            Assert.AreEqual(0.5f, half, 1e-6f);
            // The clip's own float length, widened: 2.64f is a hair over 2.64.
            Assert.IsTrue(TavernClipSchedule.TryTurnScrub((double)2.64f - 0.01d, 8f, 2.64f, false, out _));
            Assert.IsFalse(TavernClipSchedule.TryTurnScrub((double)2.64f, 8f, 2.64f, false, out _));
            Assert.IsFalse(TavernClipSchedule.TryTurnScrub(7.9d, 8f, 2.64f, false, out _));
        }

        [Test]
        public void ALoop_PlaysWholeCyclesFromFrameZero_AndStopsOnFrameZero()
        {
            // talkSeated: 2.24 s a cycle, three whole cycles fit an 8 s turn.
            Assert.IsTrue(TavernClipSchedule.TryTurnScrub(0d, 8f, 2.24f, true, out float s0));
            Assert.AreEqual(0f, s0);
            Assert.IsTrue(TavernClipSchedule.TryTurnScrub(2.24d + 0.56d, 8f, 2.24f, true, out float q));
            Assert.AreEqual(0.25f, q, 1e-5f);
            Assert.IsTrue(TavernClipSchedule.TryTurnScrub(3 * (double)2.24f - 0.01d, 8f, 2.24f, true, out _));
            Assert.IsFalse(TavernClipSchedule.TryTurnScrub(3 * (double)2.24f, 8f, 2.24f, true, out _));
            // A loop longer than the turn still plays one cycle.
            Assert.IsTrue(TavernClipSchedule.TryTurnScrub(9d, 8f, 10f, true, out _));
            Assert.IsFalse(TavernClipSchedule.TryTurnScrub(10d, 8f, 10f, true, out _));
        }

        static readonly NpcBarTask[] Tasks =
        {
            new NpcBarTask { PickUp = "barPickUpCloth", Loop = "barWipe", LoopCycles = 3, PutDown = "barPutDownCloth" },
            new NpcBarTask { PickUp = "barPickUpJug", Loop = "barPour", LoopCycles = 2, PutDown = "barPutDownJug" },
            new NpcBarTask { PickUp = "", Loop = "barServe", LoopCycles = 1, PutDown = "" },
            new NpcBarTask { PickUp = "barPickUpGlass", Loop = "barPullPint", LoopCycles = 2, PutDown = "barPutDownGlass" },
        };

        /// <summary>The keeper's round, sampled at a fine step from a key whose offset is zero: rest, pick-up, the
        /// loop for its cycles, put-down, in that order for each task; a task his skin does not draw is left out.</summary>
        [Test]
        public void TheKeeper_PicksUp_Works_PutsDown_InOrder_AndSkipsWhatHeCannotDraw()
        {
            var lengths = new KitLengths();
            const float rest = 4f;
            var order = new List<string>();
            string last = "rest";
            double cycle = 0d;
            foreach (NpcBarTask t in Tasks)
                if (TavernClipSchedule.TaskSeconds(in t, in lengths, out double s)) cycle += rest + s;
            Assert.AreEqual(3 * rest + (1.0 + 3 * 1.76 + 1.0) + (1.4 + 2 * 1.92 + 1.4) + 1.6, cycle, 1e-4,
                            "the pint task (not drawn) is in the round");

            for (double t = 0d; t < cycle; t += 0.01d)
            {
                string now = TavernClipSchedule.TryKeeperStep(Tasks, rest, t, 0u, in lengths, out string key, out float scrub)
                    ? key : "rest";
                if (now != "rest") Assert.That(scrub, Is.InRange(0f, 1f));
                if (now != last) order.Add(now);
                last = now;
            }
            CollectionAssert.AreEqual(new[]
            {
                "barPickUpCloth", "barWipe", "barPutDownCloth", "rest",
                "barPickUpJug", "barPour", "barPutDownJug", "rest",
                "barServe",
            }, order);
        }

        [Test]
        public void TheKeepersLoop_StartsOnFrameZeroAfterThePickUp()
        {
            var lengths = new KitLengths();
            // Key 0: no offset. 4 s rest, 1.0 s pick-up, then the wipe from its frame 0.
            Assert.IsTrue(TavernClipSchedule.TryKeeperStep(Tasks, 4f, 5.0005d, 0u, in lengths, out string k, out float s));
            Assert.AreEqual("barWipe", k);
            Assert.Less(s, 0.01f);
            Assert.IsFalse(TavernClipSchedule.TryKeeperStep(Tasks, 4f, 3.9d, 0u, in lengths, out _, out _), "he rests first");
        }

        [Test]
        public void NoTasksOrNoClock_MeansHeStands()
        {
            var lengths = new KitLengths();
            Assert.IsFalse(TavernClipSchedule.TryKeeperStep(null, 4f, 10d, 1u, in lengths, out _, out _));
            Assert.IsFalse(TavernClipSchedule.TryKeeperStep(Tasks, 4f, double.NaN, 1u, in lengths, out _, out _));
            var none = new[] { new NpcBarTask { Loop = "barPolishGlass", LoopCycles = 2 } };
            Assert.IsFalse(TavernClipSchedule.TryKeeperStep(none, 4f, 10d, 1u, in lengths, out _, out _));
        }

        /// <summary>The kit's rule, frame = floor((beats mod 6) x 4), and the phase seam agree on every beat and
        /// every quarter beat, over many loops.</summary>
        [Test]
        public void TheBandFrame_FromTheLoopPhase_IsTheKitsBeatRule()
        {
            const int beatsPerLoop = 6, framesPerBeat = 4, loopFrames = beatsPerLoop * framesPerBeat;
            for (int q = 0; q < 40 * loopFrames; q++)
            {
                double beats = q / (double)framesPerBeat;
                int kit = (int)System.Math.Floor((beats % beatsPerLoop) * framesPerBeat);
                double phase = TavernClipSchedule.LoopPhaseFromBeats(beats, beatsPerLoop);
                Assert.AreEqual(kit, TavernClipSchedule.FrameFromLoopPhase(phase, loopFrames), $"beat {beats}");
                // just before the next quarter beat stays on this frame
                double justBefore = TavernClipSchedule.LoopPhaseFromBeats(beats + 0.2, beatsPerLoop);
                Assert.AreEqual(kit, TavernClipSchedule.FrameFromLoopPhase(justBefore, loopFrames), $"beat {beats}+0.2");
            }
            Assert.AreEqual(0, TavernClipSchedule.FrameFromLoopPhase(1.0, loopFrames));
            Assert.AreEqual(23, TavernClipSchedule.FrameFromLoopPhase(-0.01, loopFrames));
            Assert.AreEqual(0, TavernClipSchedule.FrameFromLoopPhase(double.NaN, loopFrames));
        }

        [Test]
        public void ABandFrame_ShownThroughAScrub_IsThatFrame()
        {
            const int loopFrames = 24;
            for (int f = 0; f < loopFrames; f++)
            {
                float scrub = TavernClipSchedule.ScrubForFrame(f, loopFrames);
                Assert.AreEqual(f, (int)System.Math.Floor(scrub * loopFrames));
            }
        }
    }
}
