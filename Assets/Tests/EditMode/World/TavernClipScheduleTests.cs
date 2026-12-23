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
                // The beat-locked listener clips: 24 frames over the band's six beats at 66 bpm.
                { "footTap", (6 * 60f / 66f, true) },
                { "clapAlongSeated", (6 * 60f / 66f, true) },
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

            public bool TryFrames(string stateKey, out int frames)
            {
                frames = 0;
                if (stateKey == null || !Clips.ContainsKey(stateKey)) return false;
                frames = stateKey == "footTap" || stateKey == "clapAlongSeated" ? 24 : 16;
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

        // ---- listeners keep the beat --------------------------------------------------------------------------

        static NpcClipChoice Beat(string key, float weight) =>
            new NpcClipChoice { StateKey = key, Weight = weight, BeatLocked = true };

        static TavernBandDef TestBand()
        {
            var band = UnityEngine.ScriptableObject.CreateInstance<TavernBandDef>();
            band.Id = "tavern_band.test";
            band.BeatsPerLoop = 6;
            band.FallbackBpm = 66f;
            band.PlaysFromHour = 21.5f;
            band.PlaysUntilHour = 23f;
            return band;
        }

        /// <summary>With the band silent a beat-locked choice is out of the draw entirely: every turn picks exactly what
        /// it picked before the choice was added.</summary>
        [Test]
        public void ABeatLockedChoice_IsNeverPicked_WhileTheBandIsSilent_AndLeavesEveryOtherPickAsItWas()
        {
            var lengths = new KitLengths();
            var before = new[] { Choice("drinkSeated", 3f), Choice("toast", 1f), Choice("talkSeated", 2f), Choice("", 2f) };
            var after = new[] { Choice("drinkSeated", 3f), Choice("toast", 1f), Choice("talkSeated", 2f), Choice("", 2f),
                                Beat("footTap", 3f), Beat("clapAlongSeated", 1f) };
            bool pickedBeat = false;
            for (int turn = 0; turn < 600; turn++)
            {
                double t = turn * 8d + 0.5d;
                Assert.AreEqual(TavernClipSchedule.PickTurn(before, 8f, t, 0xBEEFu, in lengths, out _),
                                TavernClipSchedule.PickTurn(after, 8f, t, 0xBEEFu, in lengths, false, out _), "turn " + turn);
                int playing = TavernClipSchedule.PickTurn(after, 8f, t, 0xBEEFu, in lengths, true, out _);
                pickedBeat |= playing >= 4;
            }
            Assert.IsTrue(pickedBeat, "with the band playing, the beat-locked choices are picked");
        }

        /// <summary>The beat lock reads the clock, not the wall: a beat-locked clip's frame is the band's frame for the
        /// phase it is handed (the same seam the players read), whatever the turn's own clock says, and a pure function
        /// of it.</summary>
        [Test]
        public void ABeatLockedClip_IsOnTheBandsFrame_ForThePhase_NotTheTurnsClock()
        {
            const int frames = 24;
            const double loop = 6 * 60d / 66d;
            for (int k = 0; k < 4 * frames; k++)
            {
                double phase = (k + 0.5) / (4d * frames);
                // The cycle began phase x loop ago; put the turn's start a second before that.
                double into = 1d + phase * loop;
                Assert.IsTrue(TavernClipSchedule.TryBeatCycleScrub(into, 8f, phase, loop, frames, out float scrub), "k " + k);
                Assert.AreEqual(TavernClipSchedule.FrameFromLoopPhase(phase, frames), (int)System.Math.Floor(scrub * frames),
                                "the band's frame at phase " + phase);
                Assert.IsTrue(TavernClipSchedule.TryBeatCycleScrub(into, 8f, phase, loop, frames, out float again));
                Assert.AreEqual(scrub, again, "pure");
            }

            // Through the rotation with a band: the phase handed in is what is drawn; the figure clock is the turn's only.
            TavernBandDef band = TestBand();
            try
            {
                var rotation = new NpcClipRotation { TurnSeconds = 8f, Band = band, Clips = new[] { Beat("footTap", 1f) } };
                var lengths = new KitLengths();
                int shown = 0;
                for (double flow = 50000d; flow < 50400d; flow += 0.13d)
                {
                    double phase = band.LoopPhase(null, flow);
                    if (!rotation.TryAt(flow, 7u, in lengths, true, phase, out string key, out float scrub, out _)) continue;
                    shown++;
                    Assert.AreEqual("footTap", key);
                    Assert.AreEqual(TavernClipSchedule.FrameFromLoopPhase(phase, 24), (int)System.Math.Floor(scrub * 24),
                                    "flow " + flow);
                }
                Assert.Greater(shown, 0, "the tap is seen while the band plays");
                for (double flow = 50000d; flow < 50100d; flow += 0.13d)
                    Assert.IsFalse(rotation.TryAt(flow, 7u, in lengths, false, 0d, out _, out _, out _), "silent band: no tap");
            }
            finally { UnityEngine.Object.DestroyImmediate(band); }
        }

        /// <summary>A beat-locked clip plays only the band's whole cycles that fall inside its turn, so it starts and
        /// stops on its first frame on a downbeat, and a turn with no whole cycle after its start rests.</summary>
        [Test]
        public void ABeatLockedClip_PlaysOnlyTheBandsWholeCyclesInsideItsTurn()
        {
            const double loop = 6 * 60d / 66d;   // 5.4545 s
            // A cycle starting 1 s into an 8 s turn ends at 6.45 s: inside. On its downbeat the frame is 0.
            Assert.IsTrue(TavernClipSchedule.TryBeatCycleScrub(1d, 8f, 0d, loop, 24, out float s0));
            Assert.AreEqual(0, (int)System.Math.Floor(s0 * 24));
            // A cycle starting 3 s in would end at 8.45 s: past the turn, so it rests.
            Assert.IsFalse(TavernClipSchedule.TryBeatCycleScrub(3d, 8f, 0d, loop, 24, out _));
            // A cycle already half over when the turn began: not started inside the turn, so it rests.
            Assert.IsFalse(TavernClipSchedule.TryBeatCycleScrub(1d, 8f, 0.5d, loop, 24, out _));
            // Exactly the turn's first instant is in.
            Assert.IsTrue(TavernClipSchedule.TryBeatCycleScrub(0d, 8f, 0d, loop, 24, out _));
            Assert.IsFalse(TavernClipSchedule.TryBeatCycleScrub(1d, 8f, double.NaN, loop, 24, out _));
            Assert.IsFalse(TavernClipSchedule.TryBeatCycleScrub(1d, 8f, 0d, 0d, 24, out _));
        }

        [Test]
        public void TheBandsHours_WrapPastMidnight_AndAreHalfOpen()
        {
            Assert.IsTrue(TavernClipSchedule.InHours(21.5f, 21.5f, 23f));
            Assert.IsFalse(TavernClipSchedule.InHours(23f, 21.5f, 23f));
            Assert.IsFalse(TavernClipSchedule.InHours(12f, 21.5f, 23f));
            Assert.IsTrue(TavernClipSchedule.InHours(0.5f, 22f, 1f), "wraps past midnight");
            Assert.IsTrue(TavernClipSchedule.InHours(23.5f, 22f, 1f));
            Assert.IsFalse(TavernClipSchedule.InHours(1f, 22f, 1f));
            Assert.IsFalse(TavernClipSchedule.InHours(5f, 5f, 5f), "an empty evening");
            Assert.IsFalse(TavernClipSchedule.InHours(float.NaN, 21.5f, 23f));
        }

        // ---- sitting down and standing up ---------------------------------------------------------------------

        /// <summary>At a seat: the sit-down as she arrives, the seat's own life between, the stand-up just before she
        /// leaves, in that order, each scrubbed 0..1 by the clock.</summary>
        [Test]
        public void AtASeat_SheSitsDown_ThenSits_ThenStandsUp_InThatOrder()
        {
            const float sit = 1.2f, stand = 1.2f;
            const double window = 60d;   // arrival to departure, seconds
            var order = new List<TavernClipSchedule.SeatStep>();
            float lastScrub = -1f;
            TavernClipSchedule.SeatStep last = (TavernClipSchedule.SeatStep)(-1);
            for (double since = 0d; since < window; since += 0.01d)
            {
                TavernClipSchedule.SeatStep step = TavernClipSchedule.SeatStepAt(since, window - since, true, true, sit, stand,
                                                                                 out float scrub);
                if (step != last) { order.Add(step); lastScrub = -1f; }
                if (step != TavernClipSchedule.SeatStep.Seated)
                {
                    Assert.That(scrub, Is.InRange(0f, 1f));
                    Assert.That(scrub, Is.GreaterThanOrEqualTo(lastScrub), "the clip runs forward");
                    lastScrub = scrub;
                }
                last = step;
            }
            CollectionAssert.AreEqual(new[] { TavernClipSchedule.SeatStep.SittingDown, TavernClipSchedule.SeatStep.Seated,
                                              TavernClipSchedule.SeatStep.StandingUp }, order);
            Assert.AreEqual(TavernClipSchedule.SeatStep.SittingDown, TavernClipSchedule.SeatStepAt(0d, window, true, true, sit, stand, out float first));
            Assert.AreEqual(0f, first, "the sit-down starts on its first frame the instant she arrives");
        }

        /// <summary>No clip (a skin without it: length 0), or no walk in or out (she stays in the seat through a change of
        /// block), is no step: today's snap into and out of the seated pose.</summary>
        [Test]
        public void WithoutTheClips_OrWithoutAWalk_SheSnapsAsBefore()
        {
            for (double since = 0d; since < 10d; since += 0.05d)
            {
                Assert.AreEqual(TavernClipSchedule.SeatStep.Seated, TavernClipSchedule.SeatStepAt(since, 10d - since, true, true, 0f, 0f, out _));
                Assert.AreEqual(TavernClipSchedule.SeatStep.Seated, TavernClipSchedule.SeatStepAt(since, 10d - since, false, false, 1.2f, 1.2f, out _));
            }
            Assert.AreEqual(TavernClipSchedule.SeatStep.StandingUp, TavernClipSchedule.SeatStepAt(0.1d, 0.5d, false, true, 1.2f, 1.2f, out _),
                            "she stayed put into this block but walks off out of it");
            Assert.AreEqual(TavernClipSchedule.SeatStep.Seated, TavernClipSchedule.SeatStepAt(-0.1d, 30d, true, true, 1.2f, 1.2f, out _),
                            "still walking: not yet");
        }
    }
}
