using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The wharf angler's cast flies and his catch ends in his hand.</b> The cast's flight is a pure
    /// function of the release: held at the rod tip while the rod sweeps forward, then out along a lob,
    /// never going back, and down on the very spot the wait fishes from. The landing brings her up on the line
    /// and into his hand at the take, held up by the jaw, and the shared show-catch beat steps him round to
    /// show her and back again inside the landing, all off the timeline's clock. His splash sheet sits on the
    /// water's pixel grid and has no dark outline.
    /// </summary>
    public sealed class AnglerCastAndCatchTests
    {
        private const int Seed = 1234;
        private const string Key = "npc.test_angler";
        private const float Heading = 0f;
        private const double Step = 1d / 60d;
        private const string ActivityPath = "Assets/_Project/Data/NPCs/Activities/WharfRodActivity.asset";
        private const string SplashPath = "Assets/_Project/Art/Fishing/AnglerSplash.png";

        private static AnglerScript Script() => new AnglerScript
        {
            SlotSeconds = 120f,
            CastBackSeconds = 1f, CastSeconds = 1.2f, WaitMinSeconds = 3f, WaitMaxSeconds = 8f,
            BiteSeconds = 1f, StrikeSeconds = 0.6f,
            DeepMinSeconds = 3f, DeepMaxSeconds = 6f, SurfaceMinSeconds = 3f, SurfaceMaxSeconds = 5f,
            LandSeconds = 4f, EmptyRetrieveSeconds = 3f, LandLiftSeconds = 1f,
            CastReachM = 7f, CastBearingDegrees = 0f, CastBearingJitterDegrees = 25f,
            RunSwingM = 1.2f, TensionMin01 = 0.35f, TensionMax01 = 0.8f, FightWaveHz = 0.45f,
            ShowCatch = Show(),
        };

        private static ShowCatchScript Show() => new ShowCatchScript
        {
            Enabled = true,
            TurnDegrees = -180f, TurnSteps = 4, TurnSeconds = 0.8f, StepPivot01 = 0.45f, WalkStepsPerCycle = 2,
            ClipKey = "showCatch", RaiseSeconds = 0.3f, RaiseFromScrub01 = 0f, RaiseScrub01 = 0.654f, ShowSeconds = 0.5f,
            LiftScrub01 = 0.99f, LiftSeconds = 0.2f, StowClipKey = "stowCatch", StowSeconds = 0.2f, StowScrub01 = 0.99f,
        };

        private static readonly ShoreCatch Mackerel = new ShoreCatch("fish.atlantic_mackerel", 1.3f, 0.5f);
        private static uint KeyHash => FigureKeyHash.Of(Key);

        private static AnglerBeat At(in AnglerScript script, double now)
        {
            AnglerTimeline.Evaluate(in script, in Mackerel, true, Seed, KeyHash, Heading, now, out AnglerBeat beat);
            return beat;
        }

        private static AnglerLook WharfLook()
        {
            var def = AssetDatabase.LoadAssetAtPath<ScriptableObject>(ActivityPath);
            Assert.IsNotNull(def, $"no activity at {ActivityPath}");
            var so = new SerializedObject(def);
            var look = new AnglerLook
            {
                CastLeaveAt01 = so.FindProperty("Look.CastLeaveAt01").floatValue,
                CastArcHeightM = so.FindProperty("Look.CastArcHeightM").floatValue,
                CastSettleSeconds = so.FindProperty("Look.CastSettleSeconds").floatValue,
            };
            return look;
        }

        // ---- the cast ------------------------------------------------------------------------------------

        [Test]
        public void TheFlight_IsHeldAtTheTip_UntilTheRodSweepsForward_ThenNeverGoesBack_AndLandsAtTheEnd()
        {
            const float leave = 0.3f;
            Assert.AreEqual(0f, RodPresenterMath.CastFlight01(0f, leave));
            Assert.AreEqual(0f, RodPresenterMath.CastFlight01(leave, leave), "the line left before the rod swept");
            Assert.AreEqual(1f, RodPresenterMath.CastFlight01(1f, leave), 1e-6f, "the line did not land as the release ended");
            float last = -1f;
            for (int i = 0; i <= 200; i++)
            {
                float f = RodPresenterMath.CastFlight01(i / 200f, leave);
                Assert.That(f, Is.GreaterThanOrEqualTo(last), $"the flight went back at {i / 200f}");
                last = f;
            }
        }

        [Test]
        public void TheFlight_GoesFromTheRodTip_ToTheLandingSpot_Monotonically_AtTheWharfsLook()
        {
            AnglerLook look = WharfLook();
            Assert.That(look.CastLeaveAt01, Is.InRange(0f, 0.95f), "the line must leave the tip inside the release");
            Assert.That(look.CastArcHeightM, Is.GreaterThan(0f), "a cast with no lob reads as a line snapped out");
            Assert.That(look.CastSettleSeconds, Is.GreaterThanOrEqualTo(0f));

            var tip = new Vector2(207.4f, 7.6f);       // over his shoulder, his feet at (207, 5.6)
            var landing = new Vector2(208.1f, 12.4f);  // a 7 m cast out over the water (three-quarter squashed)
            Assert.AreEqual(tip, RodPresenterMath.CastFlightPoint(tip, landing, 0f, look.CastArcHeightM));
            Assert.AreEqual(landing, RodPresenterMath.CastFlightPoint(tip, landing, 1f, look.CastArcHeightM),
                            "the line does not come down on the landing spot");

            Vector2 axis = (landing - tip).normalized;
            float lastAlong = float.NegativeInfinity, peakLift = 0f;
            for (int i = 0; i <= 120; i++)
            {
                Vector2 p = RodPresenterMath.CastFlightPoint(tip, landing, i / 120f, look.CastArcHeightM);
                float along = Vector2.Dot(p - tip, axis);
                Assert.That(along, Is.GreaterThan(lastAlong), $"the flight went back toward him at {i / 120f}");
                lastAlong = along;
                Vector2 straight = Vector2.Lerp(tip, landing, i / 120f);
                Assert.That(p.y, Is.GreaterThanOrEqualTo(straight.y - 1e-5f), "the lob dipped under the straight path");
                peakLift = Mathf.Max(peakLift, p.y - straight.y);
            }
            Assert.AreEqual(look.CastArcHeightM, peakLift, 0.01f, "the lob does not reach its tuned height");
        }

        [Test]
        public void TheTimeline_PublishesTheReleaseThroughTheCast_AndKeepsTheAim_TheSpotTheWaitFishesFrom()
        {
            AnglerScript script = Script();
            double start = AnglerTimeline.SlotStartSeconds(in script, Seed, KeyHash, 7);
            double castStart = start + script.CastBackSeconds;
            float last = -1f;
            Vector2? aim = null;
            int frames = 0;
            for (double t = castStart + Step * 0.5d; t < castStart + script.CastSeconds; t += Step)
            {
                AnglerBeat b = At(in script, t);
                Assert.AreEqual(FishingPhase.Cast, b.Phase, $"not in the cast at {t - castStart:0.000}s");
                FishingState s = b.State;
                Assert.That(s.CastCharge01, Is.GreaterThanOrEqualTo(last), "the release went back");
                Assert.That(s.CastCharge01, Is.InRange(0f, 1f));
                last = s.CastCharge01;
                var here = new Vector2(s.CastAimX, s.CastAimY);
                if (aim == null) aim = here;
                Assert.AreEqual(aim.Value, here, "the landing spot moved during the cast");
                frames++;
            }
            Assert.That(frames, Is.GreaterThanOrEqualTo(30), "the cast is too short to be seen at 60 fps");
            Assert.That(last, Is.GreaterThan(0.98f), "the release did not run to its end");

            AnglerBeat wait = At(in script, castStart + script.CastSeconds + 0.05d);
            Assert.AreEqual(FishingPhase.Waiting, wait.Phase, "harness: not waiting after the cast");
            Assert.AreEqual(aim.Value, new Vector2(wait.State.CastAimX, wait.State.CastAimY),
                            "the cast lands somewhere other than where he waits");
            Assert.AreEqual(0f, wait.State.CastCharge01, "the wait carries a cast read");
        }

        // ---- the landing -----------------------------------------------------------------------------------

        [Test]
        public void TheLift_EndsInTheHand()
        {
            var water = new Vector2(208.2f, 7.4f);
            var hand = new Vector2(206.7f, 6.6f);
            const float travel = 1f;
            Assert.AreEqual(water, RodPresenterMath.LiftGrip(water, hand, 0f, travel));
            Assert.AreEqual(hand, RodPresenterMath.LiftGrip(water, hand, travel, travel), "the lift stops short of his hand");
            float lastDistance = float.PositiveInfinity;
            for (int i = 0; i <= 60; i++)
            {
                float d = Vector2.Distance(RodPresenterMath.LiftGrip(water, hand, i / 60f * travel, travel), hand);
                Assert.That(d, Is.LessThanOrEqualTo(lastDistance + 1e-6f), "the lift moved away from his hand");
                lastDistance = d;
            }
        }

        [Test]
        public void OnTheLine_SheRisesUnderTheTip_ThenSwingsIn_AndIsInTheHandExactlyAtTheTake()
        {
            var water = new Vector2(208.2f, 7.4f);
            var underTip = new Vector2(207.9f, 8.6f);
            var hand = new Vector2(206.8f, 6.7f);
            const float take = 0.6f, under = 0.5f;
            Assert.AreEqual(water, RodPresenterMath.LandOnLinePoint(water, underTip, hand, 0f, take, under));
            Vector2 mid = RodPresenterMath.LandOnLinePoint(water, underTip, hand, under * take, take, under);
            Assert.AreEqual(0f, Vector2.Distance(underTip, mid), 1e-5f, "she does not hang under the tip");
            Assert.AreEqual(hand, RodPresenterMath.LandOnLinePoint(water, underTip, hand, take, take, under),
                            "the line does not bring her to his hand at the take");
            Assert.AreEqual(hand, RodPresenterMath.LandOnLinePoint(water, underTip, hand, take + 1f, take, under));
            // Never a jump: a 60 fps step moves her no more than the path's fastest smoothstep allows.
            Vector2 last = water;
            for (int i = 1; i <= 120; i++)
            {
                Vector2 p = RodPresenterMath.LandOnLinePoint(water, underTip, hand, i / 120f * take, take, under);
                Assert.That(Vector2.Distance(p, last), Is.LessThan(0.08f), $"she jumped at {i / 120f * take:0.000}s");
                last = p;
            }

            Assert.AreEqual(0f, RodPresenterMath.LandSwingDegrees(take, take, 10f, 1.5f), "she still swings as the hand takes her");
            Assert.AreEqual(0f, RodPresenterMath.LandSwingDegrees(take + 0.3f, take, 10f, 1.5f), "she swings in his hand");
            Assert.That(Mathf.Abs(RodPresenterMath.LandSwingDegrees(0.15f, take, 10f, 1.5f)), Is.GreaterThan(1f),
                        "she hangs dead still on the line");
            float near = RodPresenterMath.LandSwingDegrees(take - 1f / 60f, take, 10f, 1.5f);
            Assert.That(Mathf.Abs(near), Is.LessThan(0.5f), "the swing pops to rest at the take");
        }

        [Test]
        public void HeldUp_TheTailHungFish_IsStoodOnItsHead_InItsOwnPlane()
        {
            // A fish baked hanging by its tail: length down (-y), its flank facing the camera (thin in z).
            var bounds = new Vector3(0.12f, 0.45f, 0.03f);
            var length = new Vector3(0.01f, -0.44f, 0f);
            Quaternion q = HeldCatchMesh.HeadUpFlip(bounds, length);
            Assert.AreEqual(0f, Vector3.Distance(-length, q * length), 1e-5f, "the head is not stood up");
            Vector3 flank = q * Vector3.forward;
            Assert.That(Vector3.Dot(flank, Vector3.forward), Is.GreaterThan(0.999f), "a different side faces the camera");
            Assert.AreEqual(Quaternion.identity, HeldCatchMesh.HeadUpFlip(bounds, Vector3.zero));
        }

        [Test]
        public void TheOffsetOnTheLine_LandsWhereTheLineEnds_InAMirroredSquashedFigureFrame()
        {
            Matrix4x4 m = Matrix4x4.TRS(new Vector3(3f, 2f, 1f), Quaternion.Euler(30f, 0f, 20f), new Vector3(-1f, 0.8f, 0.6f));
            var delta = new Vector2(0.7f, -1.3f);
            Vector3 local = HeldCatchMesh.LocalOffsetFor(m, delta);
            Vector3 world = m.MultiplyVector(local);
            Assert.AreEqual(delta.x, world.x, 1e-4f);
            Assert.AreEqual(delta.y, world.y, 1e-4f);
            Assert.AreEqual(Vector3.zero, HeldCatchMesh.LocalOffsetFor(Matrix4x4.zero, delta));
        }

        // ---- the show-catch beat (a shared fisher's beat) ---------------------------------------------------

        [Test]
        public void TheShowCatchBeat_StepsRound_Raises_Shows_Lowers_AndStepsBack_InOrder()
        {
            ShowCatchScript show = Show();
            Assert.IsTrue(show.IsValid(out string why), why);
            Assert.IsFalse(ShowCatchBeat.Evaluate(in show, -0.01f, out _), "the beat began before the take");
            int lastStage = (int)ShowCatchStage.TurnOut;
            float lastTurn = 0f;
            bool sawShow = false, sawStow = false;
            float lastShow = 0f;
            float lastRaise = 0f, lastLower = float.NaN;
            int frames = 0;
            for (float t = 0f; t < show.SecondsNeeded; t += (float)Step)
            {
                Assert.IsTrue(ShowCatchBeat.Evaluate(in show, t, out ShowCatchPose p), $"no pose at {t:0.000}s");
                Assert.That((int)p.Stage, Is.GreaterThanOrEqualTo(lastStage), $"the beat went back a stage at {t:0.000}s");
                Assert.That(p.Turn01, Is.InRange(0f, 1f));
                Assert.AreEqual(show.TurnDegrees * p.Turn01, p.FacingOffsetDegrees, 1e-4f);
                Assert.That(p.Scrub01, Is.InRange(0f, 1f));
                if (p.Stage == ShowCatchStage.TurnOut)
                {
                    Assert.AreEqual(CharacterSkinStateMap.Walk, p.StateKey, "he does not step round on his feet");
                    Assert.That(p.Turn01, Is.GreaterThanOrEqualTo(lastTurn - 1e-6f), "he turned back on the way out");
                }
                else if (p.Stage == ShowCatchStage.TurnBack)
                {
                    Assert.AreEqual(CharacterSkinStateMap.Walk, p.StateKey);
                    Assert.That(p.Turn01, Is.LessThanOrEqualTo(lastTurn + 1e-6f), "he turned away again on the way back");
                }
                else
                {
                    if (p.Stage == ShowCatchStage.Stow)
                    {
                        Assert.AreEqual(show.StowClipKey, p.StateKey, "he does not stow it on the stow clip");
                        Assert.AreEqual(0f, p.Turn01, 1e-6f, "he stows it before he is home");
                        Assert.That(p.Scrub01, Is.InRange(0f, show.StowScrub01 + 1e-5f));
                        sawStow = true;
                        lastStage = (int)p.Stage;
                        lastTurn = p.Turn01;
                        frames++;
                        continue;
                    }
                    Assert.AreEqual(show.ClipKey, p.StateKey, "he does not show it on the show clip");
                    Assert.AreEqual(1f, p.Turn01, 1e-6f, "he is not turned round while he shows it");
                    Assert.That(p.Scrub01, Is.InRange(show.RaiseFromScrub01 - 1e-5f, show.LiftScrub01 + 1e-5f),
                                "the raise left its stretch of the clip");
                    if (p.Stage == ShowCatchStage.Raise)
                    {
                        // Up the clip from the low hand to the top, never back.
                        Assert.That(Mathf.Abs(p.Scrub01 - show.RaiseFromScrub01),
                                    Is.GreaterThanOrEqualTo(lastRaise - 1e-5f), "the raise went back down");
                        lastRaise = Mathf.Abs(p.Scrub01 - show.RaiseFromScrub01);
                    }
                    if (p.Stage == ShowCatchStage.Show)
                    {
                        sawShow = true;
                        Assert.That(p.Scrub01, Is.InRange(show.RaiseScrub01 - 1e-5f, show.LiftScrub01 + 1e-5f),
                                    "the hold left the top");
                        Assert.That(p.Scrub01, Is.GreaterThanOrEqualTo(lastShow - 1e-5f), "the lift went back down");
                        lastShow = p.Scrub01;
                    }
                    if (p.Stage == ShowCatchStage.Lower) lastLower = p.Scrub01;
                }
                // A turn, not a spin: no 60 fps frame turns him more than one facing step.
                Assert.That(Mathf.Abs(p.Turn01 - lastTurn) * Mathf.Abs(show.TurnDegrees), Is.LessThan(45f));
                lastStage = (int)p.Stage;
                lastTurn = p.Turn01;
                frames++;
            }
            Assert.IsTrue(sawShow, "he never held it up");
            Assert.IsTrue(sawStow, "he never stowed it");
            Assert.AreEqual(show.LiftScrub01, lastShow, 1e-3f, "the hold does not reach the lifted hand");
            Assert.AreEqual(show.RaiseFromScrub01, lastLower, 0.03f, "the lowering does not bring the hand back down");
            Assert.That(lastTurn, Is.LessThan(0.02f), "he is not home at the end");
            // Past the beat he holds the stowed pose, home, for as long as the landing runs: never a cut.
            Assert.IsTrue(ShowCatchBeat.Evaluate(in show, show.SecondsNeeded + 0.5f, out ShowCatchPose done));
            Assert.AreEqual(ShowCatchStage.Done, done.Stage);
            Assert.AreEqual(show.StowClipKey, done.StateKey);
            Assert.AreEqual(show.StowScrub01, done.Scrub01, 1e-5f);
            Assert.AreEqual(0f, done.Turn01);
            Assert.That(frames, Is.GreaterThan(100));
        }

        [Test]
        public void TheTurn_IsStepped_OneFacingAFootfall_WithTheBodyLeadingEarlyInEachStep()
        {
            const int steps = 4;
            const float pivot = 0.45f;
            Assert.AreEqual(0f, ShowCatchBeat.StepTurn01(steps, pivot, 0f));
            Assert.AreEqual(1f, ShowCatchBeat.StepTurn01(steps, pivot, 1f), 1e-6f);
            for (int k = 0; k < steps; k++)
            {
                float start = (float)k / steps, pivoted = (k + pivot) / steps, end = (k + 1f) / steps;
                Assert.AreEqual((float)k / steps, ShowCatchBeat.StepTurn01(steps, pivot, start), 1e-5f, $"step {k} did not start on its facing");
                Assert.AreEqual((k + 1f) / steps, ShowCatchBeat.StepTurn01(steps, pivot, pivoted), 1e-5f, $"step {k} did not reach the next facing");
                Assert.AreEqual((k + 1f) / steps, ShowCatchBeat.StepTurn01(steps, pivot, Mathf.Lerp(pivoted, end, 0.9f)), 1e-5f,
                                $"he does not stand on facing {k + 1}");
            }
            float last = 0f;
            for (int i = 0; i <= 400; i++)
            {
                float v = ShowCatchBeat.StepTurn01(steps, pivot, i / 400f);
                Assert.That(v, Is.GreaterThanOrEqualTo(last - 1e-6f), "the turn went backwards");
                last = v;
            }

            // His feet: the walk clip is half a cycle on (one footfall) at the start of each step.
            ShowCatchScript show = Show();
            for (int k = 0; k < show.TurnSteps; k++)
            {
                float t = (float)k / show.TurnSteps * show.TurnSeconds + 1e-5f;
                Assert.IsTrue(ShowCatchBeat.Evaluate(in show, t, out ShowCatchPose p));
                float expected = (k % show.WalkStepsPerCycle) / (float)show.WalkStepsPerCycle;
                Assert.AreEqual(expected, p.Scrub01, 1e-3f, $"footfall {k} is not on its half of the walk cycle");
            }
        }

        [Test]
        public void TheTimeline_PlaysTheBeat_OnlyAfterTheLift_AndOff_HeJustHoldsIt()
        {
            AnglerScript script = Script();
            Assert.IsTrue(script.IsValid(out string why), why);
            double start = AnglerTimeline.SlotStartSeconds(in script, Seed, KeyHash, 7);
            bool sawLanding = false, sawTurned = false, sawWalk = false;
            for (double t = start; t < start + script.SlotSeconds; t += 0.02d)
            {
                AnglerBeat b = At(in script, t);
                Assert.AreEqual(b.FacingDegrees, At(in script, t).FacingDegrees, "the beat is not a function of the clock");
                if (b.Phase != FishingPhase.Landed || b.SecondsInPhase < script.LandLiftSeconds)
                {
                    Assert.AreEqual(0f, b.ShowCatchTurn01, $"turned in {b.Phase} at {b.SecondsInPhase:0.00}s");
                    Assert.AreEqual(Heading, b.FacingDegrees, $"not facing his station in {b.Phase}");
                    continue;
                }
                sawLanding = true;
                bool posed = ShowCatchBeat.Evaluate(in script.ShowCatch, b.SecondsInPhase - script.LandLiftSeconds,
                                                    out ShowCatchPose p);
                if (!posed) { Assert.AreEqual(0f, b.ShowCatchTurn01); continue; }
                Assert.AreEqual(p.StateKey, b.StateKey);
                Assert.AreEqual(p.Scrub01, b.Scrub01, 1e-6f);
                Assert.AreEqual(Heading + p.FacingOffsetDegrees, b.FacingDegrees, 1e-4f);
                if (b.ShowCatchTurn01 >= 1f) sawTurned = true;
                if (b.StateKey == CharacterSkinStateMap.Walk) sawWalk = true;
            }
            Assert.IsTrue(sawLanding, "harness: the slot had no landing");
            Assert.IsTrue(sawTurned, "he never turned the whole way to show the catch");
            Assert.IsTrue(sawWalk, "he never stepped round");

            AnglerScript off = script;
            off.ShowCatch.Enabled = false;
            Assert.IsTrue(off.IsValid(out why), why);
            for (double t = start; t < start + off.SlotSeconds; t += 0.05d)
            {
                AnglerBeat b = At(in off, t);
                Assert.AreEqual(0f, b.ShowCatchTurn01, "the beat played with its flag off");
                Assert.AreEqual(Heading, b.FacingDegrees);
                if (b.Phase == FishingPhase.Landed)
                    Assert.AreEqual(FishingBeatMath.StateKeyFor(FishingPose.Land), b.StateKey, "off, he does not just hold it");
            }

            AnglerScript tooLong = script;
            tooLong.ShowCatch.ShowSeconds = script.LandSeconds;
            Assert.IsFalse(tooLong.IsValid(out _), "a beat that does not fit in the landing was accepted");
        }

        [Test]
        public void TheWharfScript_StillHoldsItsLongestSession_TheBeatIsOn_AndFits_AndTheTakeIsInTheLift()
        {
            var def = AssetDatabase.LoadAssetAtPath<ScriptableObject>(ActivityPath);
            var so = new SerializedObject(def);
            float land = so.FindProperty("Script.LandSeconds").floatValue;
            float lift = so.FindProperty("Script.LandLiftSeconds").floatValue;
            var show = new ShowCatchScript
            {
                Enabled = so.FindProperty("Script.ShowCatch.Enabled").boolValue,
                TurnDegrees = so.FindProperty("Script.ShowCatch.TurnDegrees").floatValue,
                TurnSteps = so.FindProperty("Script.ShowCatch.TurnSteps").intValue,
                TurnSeconds = so.FindProperty("Script.ShowCatch.TurnSeconds").floatValue,
                StepPivot01 = so.FindProperty("Script.ShowCatch.StepPivot01").floatValue,
                WalkStepsPerCycle = so.FindProperty("Script.ShowCatch.WalkStepsPerCycle").intValue,
                RaiseSeconds = so.FindProperty("Script.ShowCatch.RaiseSeconds").floatValue,
                RaiseFromScrub01 = so.FindProperty("Script.ShowCatch.RaiseFromScrub01").floatValue,
                RaiseScrub01 = so.FindProperty("Script.ShowCatch.RaiseScrub01").floatValue,
                ShowSeconds = so.FindProperty("Script.ShowCatch.ShowSeconds").floatValue,
                ClipKey = so.FindProperty("Script.ShowCatch.ClipKey").stringValue,
                LiftScrub01 = so.FindProperty("Script.ShowCatch.LiftScrub01").floatValue,
                LiftSeconds = so.FindProperty("Script.ShowCatch.LiftSeconds").floatValue,
                StowClipKey = so.FindProperty("Script.ShowCatch.StowClipKey").stringValue,
                StowSeconds = so.FindProperty("Script.ShowCatch.StowSeconds").floatValue,
                StowScrub01 = so.FindProperty("Script.ShowCatch.StowScrub01").floatValue,
            };
            Assert.IsTrue(show.Enabled, "the wharf angler's showcase beat is off");
            Assert.IsTrue(show.IsValid(out string why), why);
            Assert.That(lift + show.SecondsNeeded, Is.LessThanOrEqualTo(land), "the beat does not fit in the landing");
            Assert.That(show.TurnSteps * 45f, Is.GreaterThanOrEqualTo(Mathf.Abs(show.TurnDegrees) - 1e-3f),
                        "a step turns him more than one facing: a spin");
            float take = so.FindProperty("Look.LandTakeSeconds").floatValue;
            Assert.That(take, Is.GreaterThan(0f).And.LessThanOrEqualTo(lift), "the hand does not take her inside the lift");
            float under = so.FindProperty("Look.LandUnderTipAt01").floatValue;
            Assert.That(under, Is.GreaterThan(0f).And.LessThan(1f));
        }

        [Test]
        public void AtTheWall_SheComesInBesideHim_TowardHisRodHand_NotBehindHisHead()
        {
            var straight = Script();
            var aside = Script();
            aside.LandAsideM = 0.7f;
            Assert.IsTrue(aside.IsValid(out string why), why);
            Vector2 firstStraight = default, firstAside = default, lastStraight = default, lastAside = default;
            bool seenFight = false, landed = false;
            for (double now = 0d; now < straight.SlotSeconds && !landed; now += Step)
            {
                AnglerBeat s = At(in straight, now), a = At(in aside, now);
                Assert.AreEqual(s.Phase, a.Phase, "the aside changed the session's phases");
                bool fighting = s.Phase == FishingPhase.FightDeep || s.Phase == FishingPhase.FightSurface;
                if (fighting)
                {
                    var so = new Vector2(s.State.FishOffsetX, s.State.FishOffsetY);
                    var ao = new Vector2(a.State.FishOffsetX, a.State.FishOffsetY);
                    if (!seenFight) { firstStraight = so; firstAside = ao; seenFight = true; }
                    lastStraight = so; lastAside = ao;
                    AnglerBeat again = At(in aside, now);
                    Assert.AreEqual(ao.x, again.State.FishOffsetX, 0f, "the same instant gave two offsets");
                    Assert.AreEqual(ao.y, again.State.FishOffsetY, 0f, "the same instant gave two offsets");
                }
                landed = seenFight && s.Phase == FishingPhase.Landed;
            }
            Assert.IsTrue(seenFight && landed, "no fight and landing in the slot");
            Assert.That((firstAside - firstStraight).magnitude, Is.LessThan(0.01f), "she starts aside: the hook went in elsewhere");
            // Facing north (heading 0), his rod hand is to the east.
            Vector2 d = lastAside - lastStraight;
            Assert.AreEqual(aside.LandAsideM, d.x, 0.02f, $"at the wall she is not beside him: {d}");
            Assert.AreEqual(0f, d.y, 0.02f, $"the aside moved her nearer or further: {d}");
            Assert.That(lastAside.x, Is.GreaterThan(0.5f), "at the wall she is still behind him on screen");

            var def = AssetDatabase.LoadAssetAtPath<ScriptableObject>(ActivityPath);
            float wharf = new SerializedObject(def).FindProperty("Script.LandAsideM").floatValue;
            Assert.That(wharf, Is.GreaterThan(0.5f), "the wharf angler still lands her straight in, behind his head");
        }
        // ---- the splash ----------------------------------------------------------------------------------

        [Test]
        public void TheSplash_IsPlacedOnTheArtGrid()
        {
            Vector2 p = RodPresenterMath.SnapToArtGrid(new Vector2(206.1234f, 12.3456f), 32f);
            Assert.AreEqual(0f, Mathf.Abs(p.x * 32f - Mathf.Round(p.x * 32f)), 1e-3f);
            Assert.AreEqual(0f, Mathf.Abs(p.y * 32f - Mathf.Round(p.y * 32f)), 1e-3f);
            Assert.That(Vector2.Distance(p, new Vector2(206.1234f, 12.3456f)), Is.LessThanOrEqualTo(0.5f / 32f * 1.415f));
            Assert.AreEqual(new Vector2(1.23f, 4.56f), RodPresenterMath.SnapToArtGrid(new Vector2(1.23f, 4.56f), 0f));
        }

        [Test]
        public void TheAnglerSplash_IsOnTheWatersGrid_WithNoDarkOutline_AndItsRingsFadeOut()
        {
            Object[] all = AssetDatabase.LoadAllAssetsAtPath(SplashPath);
            int sprites = 0;
            foreach (Object o in all)
                if (o is Sprite s)
                {
                    sprites++;
                    Assert.AreEqual(32f, s.pixelsPerUnit, $"{s.name}: not on the water's 32 px per metre grid");
                    Assert.AreEqual(48f, s.rect.width);
                }
            Assert.AreEqual(8, sprites, "the splash is not eight frames");
            var importer = (TextureImporter)AssetImporter.GetAtPath(SplashPath);
            Assert.AreEqual(FilterMode.Point, importer.filterMode, "the splash is smoothed");

            var tex = new Texture2D(2, 2);
            Assert.IsTrue(tex.LoadImage(File.ReadAllBytes(SplashPath)));
            try
            {
                Assert.AreEqual(8 * 48, tex.width);
                float[] alphaSum = new float[8];
                for (int y = 0; y < tex.height; y++)
                for (int x = 0; x < tex.width; x++)
                {
                    Color c = tex.GetPixel(x, y);
                    if (c.a <= 0f) continue;
                    float lum = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
                    Assert.That(lum, Is.GreaterThan(0.45f), $"a dark outline pixel at ({x},{y})");
                    alphaSum[x / 48] += c.a;
                }
                for (int f = 5; f < 8; f++)
                    Assert.That(alphaSum[f], Is.LessThan(alphaSum[f - 1]), $"ring frame {f} is not fainter than the one before");
            }
            finally { Object.DestroyImmediate(tex); }
        }

        [Test]
        public void TheFaceCameraTurn_EasesInOverTheRaise_IsWholeThroughTheShow_AndEasesOutOverTheLower()
        {
            ShowCatchScript show = Show();
            float raiseAt = show.TurnSeconds, showAt = raiseAt + show.RaiseSeconds, lowerAt = showAt + show.ShowSeconds;
            float backAt = lowerAt + show.RaiseSeconds;
            float prev = 0f;
            for (double t = 0d; t < show.SecondsNeeded + 1d; t += Step)
            {
                Assert.IsTrue(ShowCatchBeat.Evaluate(in show, (float)t, out ShowCatchPose a));
                Assert.IsTrue(ShowCatchBeat.Evaluate(in show, (float)t, out ShowCatchPose b));
                Assert.AreEqual(a.FaceCamera01, b.FaceCamera01, "equal inputs, a different turn");
                float w = a.FaceCamera01;
                Assert.That(w, Is.InRange(0f, 1f));
                Assert.That(Mathf.Abs(w - prev), Is.LessThanOrEqualTo(0.1f), $"the fish flips at {t:F3}s ({prev} to {w})");
                if (t < raiseAt || t >= backAt) Assert.AreEqual(0f, w, $"turned to the camera outside the show at {t:F3}s");
                else if (t >= showAt && t < lowerAt) Assert.AreEqual(1f, w, $"not broadside through the show at {t:F3}s");
                else if (t < showAt) Assert.GreaterOrEqual(w, prev, $"the raise turns it back at {t:F3}s");
                else Assert.LessOrEqual(w, prev, $"the lower turns it on at {t:F3}s");
                prev = w;
            }
        }

        [Test]
        public void TheFaceCameraTurn_ShowsTheFlatSide_WithTheMouthStraightUp_InAMirroredSquashedFrame()
        {
            Matrix4x4[] frames =
            {
                Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(-30f, 25f, 0f), new Vector3(1f, 0.8f, 1f)),
                Matrix4x4.Scale(new Vector3(-1f, 0.6f, 1f)) * Matrix4x4.Rotate(Quaternion.Euler(-35f, -140f, 0f)),
                Matrix4x4.Rotate(Quaternion.Euler(-30f, 180f, 0f)),
            };
            Vector3[] normals = { Vector3.right, Vector3.up, Vector3.forward, new Vector3(0.3f, -0.8f, 0.5f) };
            foreach (Matrix4x4 m in frames)
            foreach (Vector3 n0 in normals)
            {
                Vector3 n = n0.normalized;
                Vector3 l = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized * 0.5f;
                Quaternion q = HeldCatchMesh.FaceCameraTurn(m, n, l);
                Assert.That(HeldCatchMesh.FlankToView(m, q * n), Is.LessThan(1f), $"not broadside ({m}, {n})");
                Vector3 picture = m.MultiplyVector(q * l);
                Assert.That(Mathf.Abs(picture.x), Is.LessThan(1e-3f), $"the mouth is not straight above the tail ({picture})");
                Assert.That(picture.y, Is.GreaterThan(0f), $"the fish is upside down ({picture})");
                Assert.AreEqual(1f, Mathf.Abs(Quaternion.Dot(q, HeldCatchMesh.FaceCameraTurn(m, n, l))), 1e-6f,
                                "equal inputs, a different turn");
            }
        }

        [Test]
        public void TheLandClipKey_PlaysTheLiftOnTheVillagersOwnClip_AndEmptyKeepsTheSharedLanding()
        {
            foreach (string key in new[] { null, "landBeside" })
            {
                AnglerScript script = Script();
                script.LandClipKey = key;
                int lifts = 0;
                for (long slot = 0; slot < 4; slot++)
                {
                    double start = AnglerTimeline.SlotStartSeconds(in script, Seed, KeyHash, slot);
                    for (double t = start; t < start + script.SlotSeconds; t += Step)
                    {
                        AnglerBeat b = At(in script, t);
                        if (b.Phase != FishingPhase.Landed || b.SecondsInPhase >= script.LandLiftSeconds) continue;
                        lifts++;
                        Assert.AreEqual(key ?? FishingBeatMath.StateKeyFor(FishingPose.Land), b.StateKey);
                    }
                }
                Assert.Greater(lifts, 0, "harness: no landing was sampled");
            }
            var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>(ActivityPath));
            Assert.AreEqual("landBeside", so.FindProperty("Script.LandClipKey").stringValue,
                            "the wharf angler does not land beside him");
            Assert.That(so.FindProperty("Script.ShowCatch.StowSeconds").floatValue, Is.GreaterThanOrEqualTo(0.9f),
                        "the stow hides the fish in a blink, not over 8 to 10 frames");
        }

        [Test]
        public void TheTurnClipKey_StepsHimRoundCarryingTheFish_AndEmptyKeepsThePlainWalk()
        {
            foreach (string key in new[] { null, "walkCarry" })
            {
                ShowCatchScript show = Show();
                show.TurnClipKey = key;
                int turning = 0;
                for (float t = 0f; t < show.SecondsNeeded; t += 0.01f)
                {
                    Assert.IsTrue(ShowCatchBeat.Evaluate(in show, t, out ShowCatchPose p));
                    if (p.Stage != ShowCatchStage.TurnOut && p.Stage != ShowCatchStage.TurnBack)
                    {
                        Assert.AreNotEqual("walkCarry", p.StateKey, $"the carry clip plays outside the turn ({p.Stage})");
                        continue;
                    }
                    turning++;
                    Assert.AreEqual(key ?? CharacterSkinStateMap.Walk, p.StateKey, $"he does not step round on the turn clip ({p.Stage})");
                }
                Assert.Greater(turning, 0, "harness: no turn was sampled");
            }
            var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>(ActivityPath));
            Assert.AreEqual("walkCarry", so.FindProperty("Script.ShowCatch.TurnClipKey").stringValue,
                            "the wharf angler does not carry the fish as he steps round");
        }

        [Test]
        public void TheWharfLook_GripsTheShowUnderTheJaw_AndNamesTheClearancesItsClipsKeep()
        {
            var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>(ActivityPath));
            float grip = so.FindProperty("Look.ShowGripFromMouthM").floatValue;
            Assert.That(grip, Is.InRange(0.05f, 0.2f), "his fist is not under her jaw at the show: her head is hidden or he holds her by the belly");
            Assert.Greater(so.FindProperty("Look.LiftHeadClearanceM").floatValue, 0f, "no clearance to his head is named for the lift");
            Assert.Greater(so.FindProperty("Look.CarryDeckClearanceM").floatValue, 0f, "no clearance to the deck is named for the carry");
        }
    }
}
