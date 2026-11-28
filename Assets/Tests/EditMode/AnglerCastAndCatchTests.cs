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
    /// never going back, and down on the very spot the wait fishes from. The landing lifts her into his hand
    /// and the show-catch beat turns him round to show her and back again inside the landing, all off the
    /// timeline's clock. His splash sheet sits on the water's pixel grid and has no dark outline.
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
            ShowCatchTurnDegrees = -180f, ShowCatchTurnSeconds = 0.6f,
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
        public void TheShowCatchTurn_WaitsForTheLift_TurnsRound_Holds_AndIsHomeAsTheLandingEnds()
        {
            AnglerScript script = Script();
            Assert.IsTrue(script.IsValid(out string why), why);
            Assert.AreEqual(0f, AnglerTimeline.ShowCatchTurn01(in script, 0f));
            Assert.AreEqual(0f, AnglerTimeline.ShowCatchTurn01(in script, script.LandLiftSeconds), "he turned during the lift");
            Assert.AreEqual(1f, AnglerTimeline.ShowCatchTurn01(in script, script.LandLiftSeconds + script.ShowCatchTurnSeconds), 1e-6f);
            Assert.AreEqual(1f, AnglerTimeline.ShowCatchTurn01(in script, 0.5f * (script.LandLiftSeconds + script.LandSeconds)), 1e-6f,
                            "he is not turned round through the hold");
            Assert.AreEqual(0f, AnglerTimeline.ShowCatchTurn01(in script, script.LandSeconds), 1e-6f, "he is not home as the landing ends");

            AnglerScript none = script;
            none.ShowCatchTurnSeconds = 0f;
            Assert.AreEqual(0f, AnglerTimeline.ShowCatchTurn01(in none, 2f), "a zero turn time turned him");

            AnglerScript tooLong = script;
            tooLong.ShowCatchTurnSeconds = 2f;
            Assert.IsFalse(tooLong.IsValid(out _), "a turn that does not fit in the landing was accepted");
        }

        [Test]
        public void TheTimeline_FacesHimRound_OnlyThroughTheLanding()
        {
            AnglerScript script = Script();
            double start = AnglerTimeline.SlotStartSeconds(in script, Seed, KeyHash, 7);
            bool sawLanding = false, sawTurned = false;
            for (double t = start; t < start + script.SlotSeconds; t += 0.05d)
            {
                AnglerBeat b = At(in script, t);
                if (b.Phase != FishingPhase.Landed)
                {
                    Assert.AreEqual(0f, b.ShowCatchTurn01, $"turned in {b.Phase}");
                    Assert.AreEqual(Heading, b.FacingDegrees, $"not facing his station in {b.Phase}");
                    continue;
                }
                sawLanding = true;
                Assert.AreEqual(AnglerTimeline.ShowCatchTurn01(in script, b.SecondsInPhase), b.ShowCatchTurn01, 1e-6f);
                Assert.AreEqual(Heading + script.ShowCatchTurnDegrees * b.ShowCatchTurn01, b.FacingDegrees, 1e-4f);
                if (b.ShowCatchTurn01 >= 1f) sawTurned = true;
            }
            Assert.IsTrue(sawLanding, "harness: the slot had no landing");
            Assert.IsTrue(sawTurned, "he never turned the whole way to show the catch");
        }

        [Test]
        public void TheWharfScript_StillHoldsItsLongestSession_AndTheTurnFits()
        {
            var def = AssetDatabase.LoadAssetAtPath<ScriptableObject>(ActivityPath);
            var so = new SerializedObject(def);
            float land = so.FindProperty("Script.LandSeconds").floatValue;
            float lift = so.FindProperty("Script.LandLiftSeconds").floatValue;
            float turn = so.FindProperty("Script.ShowCatchTurnSeconds").floatValue;
            Assert.That(turn, Is.GreaterThan(0f), "the wharf angler never turns to show his catch");
            Assert.That(lift + 2f * turn, Is.LessThan(land), "no time is left to hold the catch up turned round");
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
    }
}
