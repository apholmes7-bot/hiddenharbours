using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The player's rod look</b> (<see cref="PlayerRodLookDef"/>): the shipped look is the wharf angler's (the
    /// current splash, the cast's flight, the landing on the line, the show-catch beat), the landing is a pure
    /// function of its seconds, the turn to show is the way round to the camera, and the beat yields at once when
    /// he walks or casts again. Presentation only: none of this reads or changes the fishing state.
    /// </summary>
    public class PlayerRodLookTests
    {
        const string AnglerActivityPath = "Assets/_Project/Data/NPCs/Activities/WharfRodActivity.asset";
        const string AnglerSplashPath = "Assets/_Project/Art/Fishing/AnglerSplash.png";

        readonly List<Object> _made = new List<Object>();
        GameConfig _configWas;

        [SetUp] public void SetUp() => _configWas = GameServices.Config;

        [TearDown]
        public void TearDown()
        {
            GameServices.Config = _configWas;
            foreach (var o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        static PlayerRodLookDef Shipped()
        {
            var look = Resources.Load<PlayerRodLookDef>(PlayerRodLookDef.ResourcesPath);
            Assert.IsNotNull(look, "no player rod look under Resources/" + PlayerRodLookDef.ResourcesPath);
            return look;
        }

        // ---- the shipped look --------------------------------------------------------------------------

        [Test]
        public void TheShippedLook_IsValid_AndThrowsTheCurrentWatersSplash_NotTheOldBurst()
        {
            PlayerRodLookDef look = Shipped();
            Assert.IsTrue(look.IsValid(out string why), why);
            Assert.AreSame(look, PlayerRodLookDef.Shipped, "the cached lookup is the same asset");

            var splash = new List<Sprite>();
            foreach (Object o in AssetDatabase.LoadAllAssetRepresentationsAtPath(AnglerSplashPath))
                if (o is Sprite s) splash.Add(s);
            Assert.AreEqual(8, splash.Count, "harness: the angler's splash sheet is 8 frames");
            Assert.AreEqual(splash.Count, look.SplashFrames.Length, "the look's splash is not the whole sheet");
            foreach (Sprite frame in look.SplashFrames)
            {
                Assert.IsNotNull(frame, "a splash frame resolved null");
                Assert.AreEqual(AnglerSplashPath, AssetDatabase.GetAssetPath(frame),
                                $"splash frame {frame.name} is not from the current water's sheet");
            }
            Assert.Greater(look.SplashFps, 0f);
        }

        [Test]
        public void TheShippedLook_CarriesTheWharfAnglersDials_ValueForValue()
        {
            // The same look as the wharf angler, read off his asset by property path (no reference to the World
            // module's type): his landing and show-catch are the player's.
            var angler = AssetDatabase.LoadAssetAtPath<ScriptableObject>(AnglerActivityPath);
            Assert.IsNotNull(angler, "harness: the wharf angler's activity asset");
            var a = new SerializedObject(angler);
            var p = new SerializedObject(Shipped());

            void Same(string anglerPath, string playerPath)
            {
                SerializedProperty x = a.FindProperty(anglerPath), y = p.FindProperty(playerPath);
                Assert.IsNotNull(x, "harness: angler property " + anglerPath);
                Assert.IsNotNull(y, "player property " + playerPath);
                Assert.IsTrue(SerializedProperty.DataEquals(x, y), $"{playerPath} differs from the angler's {anglerPath}");
            }

            Same("Look.SplashFrames", "SplashFrames");
            Same("Look.SplashFps", "SplashFps");
            foreach (string f in new[] { "CastLeaveAt01", "CastArcHeightM", "CastSettleSeconds", "LandTakeSeconds",
                                         "LandHookDropM", "LandBreakOutM", "LandUnderTipAt01", "LandSwingDegrees", "LandSwingHz",
                                         "LandUnhookSeconds", "LandUnhookTailM", "ShowGripFromMouthM" })
                Same("Look." + f, f);
            Same("Script.LandLiftSeconds", "LandLiftSeconds");
            Same("Script.LandClipKey", "LandClipKey");
            // The show-catch is the angler's, field for field, but for the stow: the angler puts his fish away, the
            // player carries his on at his side, so his beat ends as he steps back round (no stow, which would hide
            // the fish behind his body and then show it again in the carry).
            foreach (string f in new[] { "Enabled", "TurnDegrees", "TurnSteps", "TurnSeconds", "StepPivot01",
                                         "WalkStepsPerCycle", "TurnClipKey", "ClipKey", "RaiseSeconds",
                                         "RaiseFromScrub01", "RaiseScrub01", "ShowSeconds", "LiftScrub01",
                                         "LiftSeconds", "StowClipKey", "StowScrub01" })
                Same("Script.ShowCatch." + f, "ShowCatch." + f);
            Assert.AreEqual(0f, Shipped().ShowCatch.StowSeconds, "he keeps the fish in sight: no stow behind his body");
        }

        // ---- the landing beat --------------------------------------------------------------------------

        [Test]
        public void TheLanding_LiftsOnItsClip_ThenTurnsShowsLowersTurnsBackAndStows_InOrder_ThenIsDone()
        {
            PlayerRodLookDef look = Shipped();
            ShowCatchScript sc = look.ShowCatch;

            PlayerLandingPose start = PlayerLandingBeat.Evaluate(look, 0f);
            Assert.IsTrue(start.Running && start.Lifting);
            Assert.AreEqual(look.LandClipKey, start.StateKey);
            Assert.AreEqual(0f, start.Scrub01, 1e-6f);
            PlayerLandingPose half = PlayerLandingBeat.Evaluate(look, look.LandLiftSeconds * 0.5f);
            Assert.AreEqual(0.5f, half.Scrub01, 1e-5f, "the lift is scrubbed once over its seconds");
            Assert.AreEqual(0f, half.FaceCamera01, "the fish is not turned to the camera on the line");

            var order = new[] { ShowCatchStage.TurnOut, ShowCatchStage.Raise, ShowCatchStage.Show, ShowCatchStage.Lower,
                                ShowCatchStage.TurnBack, ShowCatchStage.Stow, ShowCatchStage.Done };
            int at = 0;
            const float step = 1f / 60f;
            float end = look.LandingSecondsNeeded + 0.5f;
            for (float t = look.LandLiftSeconds; t < end; t += step)
            {
                PlayerLandingPose pose = PlayerLandingBeat.Evaluate(look, t);
                Assert.IsFalse(pose.Lifting, $"still lifting at {t:F3}s");
                while (at < order.Length && order[at] != pose.Stage) at++;
                Assert.Less(at, order.Length, $"stage {pose.Stage} at {t:F3}s is out of order");
                if (pose.Stage == ShowCatchStage.Show)
                {
                    Assert.AreEqual(sc.ClipKey, pose.StateKey);
                    Assert.AreEqual(1f, pose.FaceCamera01, 1e-6f, "the show holds the fish broadside");
                    Assert.AreEqual(1f, pose.Turn01, 1e-6f, "he shows it turned all the way round");
                }
                Assert.AreEqual(pose.Stage != ShowCatchStage.Done, pose.Running, $"running at {t:F3}s");
            }
            Assert.AreEqual(order.Length - 1, at, "the beat never reached its end");

            PlayerLandingPose done = PlayerLandingBeat.Evaluate(look, end);
            Assert.IsFalse(done.Running, "past the beat the carry has him");
            Assert.AreEqual(0f, done.Turn01, 1e-6f, "home again: no turn left on him");
        }

        [Test]
        public void TheLanding_IsAPureFunctionOfItsSeconds()
        {
            PlayerRodLookDef look = Shipped();
            for (float t = 0f; t < look.LandingSecondsNeeded; t += 0.137f)
            {
                PlayerLandingPose x = PlayerLandingBeat.Evaluate(look, t), y = PlayerLandingBeat.Evaluate(look, t);
                Assert.AreEqual(x.Stage, y.Stage);
                Assert.AreEqual(x.StateKey, y.StateKey);
                Assert.AreEqual(x.Scrub01, y.Scrub01);
                Assert.AreEqual(x.Turn01, y.Turn01);
                Assert.AreEqual(x.FaceCamera01, y.FaceCamera01);
            }
            Assert.IsFalse(PlayerLandingBeat.Evaluate(null, 1f).Running, "no look, no landing");
            Assert.IsFalse(PlayerLandingBeat.Evaluate(look, -1f).Running, "before the landing, nothing");
        }

        [Test]
        public void TheShowBeat_TakesAboutTheAnglersLength()
        {
            // The beat runs on in the picture after the Landed result: the angler's own length less his stow.
            PlayerRodLookDef look = Shipped();
            Assert.AreEqual(5f, look.ShowCatch.SecondsNeeded, 1e-4f);
            Assert.AreEqual(look.LandLiftSeconds + 5f, look.LandingSecondsNeeded, 1e-4f);
        }

        [TestCase(0f, 1f, 180f)]     // facing out to sea: the whole way round, the script's way
        [TestCase(0f, 0.5f, 90f)]
        [TestCase(90f, 1f, 90f)]     // facing east: a quarter turn, clockwise to South
        [TestCase(270f, 1f, -90f)]   // facing west: a quarter turn the other way
        [TestCase(180f, 1f, 0f)]     // already facing the camera: no turn at all
        [TestCase(45f, 1f, 135f)]
        public void TheTurnToShow_IsTheWayRoundToTheCamera(float heading, float turn01, float expected)
        {
            Assert.AreEqual(expected, PlayerLandingBeat.TurnToCameraOffset(heading, turn01, 180f), 1e-4f);
        }

        [Test]
        public void StraightAwayFromTheCamera_HeTurnsTheWayTheScriptNames()
        {
            Assert.AreEqual(180f, PlayerLandingBeat.TurnToCameraOffset(0f, 1f, 180f), 1e-4f);
            Assert.AreEqual(-180f, PlayerLandingBeat.TurnToCameraOffset(0f, 1f, -180f), 1e-4f);
        }

        [Test]
        public void TheBeat_RunsOnPastTheResult_OnlyWhileHeStands_OnTheMeshFigure()
        {
            Assert.IsTrue(PlayerLandingBeat.RunsOn(FishingPhase.Landed, false, false, true), "the result is always drawn");
            Assert.IsTrue(PlayerLandingBeat.RunsOn(FishingPhase.Idle, true, true, false));
            Assert.IsFalse(PlayerLandingBeat.RunsOn(FishingPhase.Idle, true, true, true), "he walked off: the carry takes over");
            Assert.IsFalse(PlayerLandingBeat.RunsOn(FishingPhase.Idle, true, false, false), "the sprite sheets have no show");
            Assert.IsFalse(PlayerLandingBeat.RunsOn(FishingPhase.Idle, false, true, false), "the beat is over");
            Assert.IsFalse(PlayerLandingBeat.RunsOn(FishingPhase.WindBack, true, true, false), "a new cast ends it");
        }

        // ---- the animator keeps the landing on past the result ----------------------------------------

        PlayerFishingAnimator Fisher(bool meshOn)
        {
            var config = ScriptableObject.CreateInstance<GameConfig>();
            config.MeshFishingAndDig = meshOn;
            _made.Add(config);
            GameServices.Config = config;
            var go = new GameObject("Fisher");
            _made.Add(go);
            var anim = go.AddComponent<PlayerFishingAnimator>();
            var land = new Sprite[8 * 4];
            for (int i = 0; i < land.Length; i++)
            {
                var tex = new Texture2D(4, 4);
                _made.Add(tex);
                land[i] = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
                _made.Add(land[i]);
            }
            anim.Configure(null, null, null, land);
            return anim;
        }

        static FishingStateChanged Publish(FishingPhase phase)
            => new FishingStateChanged(new FishingState(phase, 0f, 0f, null, null, FishCategory.InshoreGroundfish, 0f,
                depth01: 0f, slackWindowOpen: false, rodBend01: 0f, fishOffsetX: 0f, fishOffsetY: 1f,
                castCharge01: 0f, castAimX: 0f, castAimY: 0f, rigDepthM: 0f));

        [Test]
        public void TheAnimator_DrawsTheLandingFromTheResultsFirstInstant_AndANewCastEndsIt()
        {
            // The beat past the result needs a mesh skin carrying its clips: FishingMeshPlayTests covers that.
            PlayerFishingAnimator anim = Fisher(meshOn: true);
            anim.ConfigureRodLook(Shipped());
            anim.OnFishingStateChanged(Publish(FishingPhase.Landed));
            Assert.AreEqual(FishingPose.Land, anim.Pose);
            Assert.IsTrue(anim.LandingRunning);
            Assert.AreEqual(0f, anim.LandingSeconds, 1e-6f);

            anim.OnFishingStateChanged(Publish(FishingPhase.WindBack));
            Assert.IsFalse(anim.LandingRunning, "a new cast takes the rod back");
        }

        [Test]
        public void TheAnimator_WithNoLookOrNoMeshFigure_HandsBackAtTheResultsEnd_AsBefore()
        {
            PlayerFishingAnimator noLook = Fisher(meshOn: true);
            noLook.ConfigureRodLook(null);
            noLook.OnFishingStateChanged(Publish(FishingPhase.Landed));
            noLook.OnFishingStateChanged(Publish(FishingPhase.Idle));
            Assert.AreEqual(FishingPose.None, noLook.Pose, "no look: the old hand-back");
            Assert.IsFalse(noLook.LandingRunning);

            PlayerFishingAnimator sprite = Fisher(meshOn: false);
            sprite.ConfigureRodLook(Shipped());
            sprite.OnFishingStateChanged(Publish(FishingPhase.Landed));
            sprite.OnFishingStateChanged(Publish(FishingPhase.Idle));
            Assert.AreEqual(FishingPose.None, sprite.Pose, "the sprite body has no show-catch: the old hand-back");

            PlayerFishingAnimator noSkin = Fisher(meshOn: true);
            noSkin.ConfigureRodLook(Shipped());
            noSkin.OnFishingStateChanged(Publish(FishingPhase.Landed));
            noSkin.OnFishingStateChanged(Publish(FishingPhase.Idle));
            Assert.AreEqual(FishingPose.None, noSkin.Pose, "no skin carrying the beat's clips: the old hand-back");
        }

        // ---- the water-exit splash sits on the water ---------------------------------------------------

        static FishingState Surfaced(FishingPhase phase)
            => new FishingState(phase, 0f, 0f, null, null, FishCategory.InshoreGroundfish, 0f,
                depth01: 0f, slackWindowOpen: false, rodBend01: 0f, fishOffsetX: 0.2f, fishOffsetY: 1.8f,
                castCharge01: 0f, castAimX: 0f, castAimY: 0f, rigDepthM: 0f);

        [Test]
        public void TheWaterExitSplash_GoesWhereSheWasLastDrawnOnTheWater_NotUnderTheTipWhereSheHangs()
        {
            Vector2 feet = new Vector2(10f, 5f), drawnExit = new Vector2(10.6f, 5.9f), mouthUp = new Vector2(10.4f, 6.8f);
            FishingState surface = Surfaced(FishingPhase.FightSurface), deep = Surfaced(FishingPhase.FightDeep);
            Assert.AreEqual(drawnExit, RodPresenterMath.ResultSplashAt(in surface, feet, mouthUp, drawnExit, true),
                            "out of the surface fight: where the picture showed her leave the water");
            Assert.AreEqual(feet + new Vector2(0.2f, 1.8f),
                            RodPresenterMath.ResultSplashAt(in surface, feet, mouthUp, drawnExit, false),
                            "never drawn on the surface: her logical point, as before");
            Assert.AreEqual(mouthUp, RodPresenterMath.ResultSplashAt(in deep, feet, mouthUp, drawnExit, true),
                            "from any other beat the line's last end, as before");
        }

        [Test]
        public void SheBreaksTheSurface_OutOnTheWater_HeldAtTheLooksDistanceAlongHerBearing_AndTheSplashGoesThere()
        {
            float outM = Shipped().LandBreakOutM;
            Assert.Greater(outM, 0f, "the shipped look holds her out from his feet");
            Vector2 close = new Vector2(0.6f, 0.8f);   // 1 m out, closer than the look's distance
            Vector2 held = RodPresenterMath.HeldOut(close, outM);
            Assert.AreEqual(outM, held.magnitude, 1e-5f, "reeled in close, she is drawn at the look's distance");
            Assert.AreEqual(0f, Vector2.Angle(close, held), 1e-3f, "on her own bearing from him");
            Vector2 far = close * (outM * 2f);
            Assert.AreEqual(far, RodPresenterMath.HeldOut(far, outM), "already further out: where she is");
            Assert.AreEqual(close, RodPresenterMath.HeldOut(close, 0f), "no distance: her published point, as before");
            Assert.AreEqual(Vector2.zero, RodPresenterMath.HeldOut(Vector2.zero, outM), "no bearing: left alone");

            var drawer = new SurfacedFishDrawer(null) { MinOutM = outM };
            Vector2 feet = new Vector2(10f, 5f);
            FishingState s = Surfaced(FishingPhase.FightSurface);
            Vector2 water = drawer.WaterPoint(feet, in s);
            Assert.AreEqual(outM, (water - feet).magnitude, 1e-4f, "the drawer draws her on the water out there");
            Assert.AreEqual(water, RodPresenterMath.ResultSplashAt(in s, feet, water + Vector2.up, water, true),
                            "and the exit splash goes on that water point, not at her mouth above it");
        }

        // ---- the presenter throws the look's splash --------------------------------------------------

        [Test]
        public void ThePresenter_ThrowsTheLooksSplash_AndTheWiredOneOnlyWithNoLook()
        {
            var go = new GameObject("Rod");
            _made.Add(go);
            var rod = go.AddComponent<RodFightPresenter>();
            var wired = new[] { Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.zero) };
            _made.Add(wired[0]);
            rod.Configure(null, null, null, null, null, null, 0, wired, null);

            Assert.AreSame(Shipped(), rod.RodLook, "an unwired presenter reads the shipped look");
            Assert.AreSame(Shipped().SplashFrames, rod.SplashFrames, "the current water's splash, not the old burst");
            rod.ConfigureRodLook(null);
            Assert.AreSame(wired, rod.SplashFrames, "with no look, the wired sheet");
        }
    }
}
