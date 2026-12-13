using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>A fisher stood up in a dory at a wharf ladder climbs it when she looks at it.</b> (Recording
    /// fault, 2026-12-13: "E toward the pier -> moving False, ladder False", the press went to the rail
    /// or sat her back at the oars.)
    ///
    /// <para>Two causes, one test group each. (1) Her FACING could not turn abeam: a dory is narrow, so a
    /// key held toward the ladder clamps her at the side within a step and the bearing, read off motion
    /// alone, stayed on the stern where the oars left it (<see cref="DeckRiderVisual.DeckBearingAfterStep"/>).
    /// (2) Standing at the thwart she is inside the helm radius, and the helm outranked the step ashore
    /// whatever she was looking at (<see cref="ControlSwitcher.LooksAtALadderAshore"/>).</para>
    /// </summary>
    public class LadderFromTheThwartTests
    {
        private const float MinSpeed = 0.05f;

        private static readonly Vector3 BoatPos = new Vector3(0f, -12f, 0f);
        private static readonly Vector3 DisembarkPos = new Vector3(0f, -10.5f, 0f);   // the landing, due NORTH

        private readonly List<Object> _spawned = new List<Object>();
        private GameConfig _previousConfig;
        private Transform _boat;
        private FakeLadder _ladder;

        [SetUp]
        public void SetUp()
        {
            _previousConfig = GameServices.Config;
            GameServices.Reset();
            BoardingLadders.Clear();
            Interactables.Clear();
            InteractVerb.Reset();
            InteractionGate.Reset();
            InteractActionClaim.Reset();
            InteractOffer.Reset();
            InteractActorProbe.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            if (_ladder != null) BoardingLadders.Unregister(_ladder);
            _ladder = null;
            BoardingLadders.Clear();
            Interactables.Clear();
            InteractVerb.Reset();
            InteractionGate.Reset();
            InteractActionClaim.Reset();
            InteractOffer.Reset();
            InteractActorProbe.Reset();
            GameServices.Reset();
            GameServices.Config = _previousConfig;
            foreach (var o in _spawned) if (o != null) Object.DestroyImmediate(o);
            _spawned.Clear();
        }

        // ---- (1) the facing turns to a key held against the side -------------------------------------

        [Test]
        public void AKeyHeldAgainstTheSide_TurnsHerToIt()
        {
            // Stood up from the oars she faces the stern (180). She holds her key to starboard and the
            // clamp lets her move nowhere.
            float bearing = DeckRiderVisual.DeckBearingAfterStep(Vector2.zero, new Vector2(1f, 0f), MinSpeed, 180f);
            Assert.AreEqual(90f, bearing, 1e-3f, "she turns to the side she is pushing toward");
        }

        [Test]
        public void RealMovement_StillWinsOverTheKey()
        {
            // Sliding forward along the rail with the key held diagonally: she faces where she goes.
            float bearing = DeckRiderVisual.DeckBearingAfterStep(new Vector2(0f, 1f), new Vector2(1f, 1f), MinSpeed, 180f);
            Assert.AreEqual(0f, bearing, 1e-3f, "a real step decides the bearing, exactly as before");
        }

        [Test]
        public void NoKeyAndNoStep_KeepsTheBearing()
        {
            float bearing = DeckRiderVisual.DeckBearingAfterStep(Vector2.zero, Vector2.zero, MinSpeed, 180f);
            Assert.AreEqual(180f, bearing, 1e-3f, "standing still she keeps looking where she was");
        }

        // ---- (2) at the thwart, looking at a ladder, the press is the climb ---------------------------

        [Test]
        public void AtTheThwart_LookingAtTheLadder_ThePressIsTheClimbNotTheHelm()
        {
            var sw = AtTheThwartBesideALadder();
            FaceCompass(sw, 0f);    // the ladder is due north

            Assert.IsTrue(sw.WithinHelmReach(), "harness: she is standing at the thwart");
            Assert.IsTrue(sw.LooksAtALadderAshore(), "she is looking at the ladder");
            Assert.IsFalse(sw.TakesTheHelmOnThisPress(), "so E does not sit her back at the oars");
            Assert.IsTrue(sw.BeginInteract(), "the press starts a move");
            Assert.IsTrue(sw.IsLadderBoarding, "and the move is the ladder climb");
            HiddenHarbours.Tests.Support.TimedBoarding.Complete(sw);
            Assert.AreNotEqual(ControlMode.Aboard, sw.Mode, "she never went back to the oars");
        }

        [Test]
        public void AtTheThwart_LookingAft_ThePressStillTakesTheHelm()
        {
            var sw = AtTheThwartBesideALadder();
            FaceCompass(sw, 180f);

            Assert.IsFalse(sw.LooksAtALadderAshore());
            Assert.IsTrue(sw.TakesTheHelmOnThisPress(), "back to the ladder, the thwart is still the helm");
        }

        [Test]
        public void AtTheThwart_WithNoReadableFacing_TheHelmRankingIsUnchanged()
        {
            var sw = AtTheThwartBesideALadder();
            sw.ConfigureDeckFacing(() => float.NaN);

            Assert.IsFalse(sw.LooksAtALadderAshore(), "an unknown facing is not looking at a ladder");
            Assert.IsTrue(sw.TakesTheHelmOnThisPress());
        }

        [Test]
        public void AtTheThwart_LookingAtALandingWithNoLadder_TheHelmStillWins()
        {
            var sw = AtTheThwartBesideALadder();
            BoardingLadders.Unregister(_ladder);
            _ladder = null;
            FaceCompass(sw, 0f);

            Assert.IsFalse(sw.LooksAtALadderAshore(), "only a ladder carves the helm radius");
            Assert.IsTrue(sw.TakesTheHelmOnThisPress());
        }

        [Test]
        public void ADeckFixtureInReach_DoesNotTakeThePressFromALookedAtLadder()
        {
            // The recorded dory: her ice box sits 0.75 m from the thwart, inside its reach, and deck
            // fixtures answer by proximity alone. Looking at the ladder, the press is still the climb.
            var sw = AtTheThwartBesideALadder();
            var box = new FakeFixture { WorldPosition = sw.HelmWorldPosition };
            Interactables.Register(box);
            FaceCompass(sw, 0f);

            Assert.IsTrue(sw.BeginInteract(), "the press starts a move");
            Assert.IsTrue(sw.IsLadderBoarding, "the climb, not the ice box");
            Assert.AreEqual(0, box.Presses, "the fixture was not pressed");
            HiddenHarbours.Tests.Support.TimedBoarding.Complete(sw);
        }

        [Test]
        public void ADeckFixtureInReach_StillAnswersWhenSheLooksAway()
        {
            var sw = AtTheThwartBesideALadder();
            // A pace off the thwart, so the helm is out of it, with the box at her feet.
            Transform player = Object.FindAnyObjectByType<PlayerWalkController>().transform;
            player.position = sw.HelmWorldPosition + new Vector3(0.8f, 0f, 0f);
            var box = new FakeFixture { WorldPosition = player.position };
            Interactables.Register(box);
            FaceCompass(sw, 180f);   // her back to the ladder

            Assert.IsFalse(sw.WithinHelmReach(), "harness: off the thwart");
            Assert.IsFalse(sw.LooksAtALadderAshore());
            Assert.IsTrue(sw.BeginInteract(), "the press is answered");
            Assert.AreEqual(1, box.Presses, "by the fixture, as it always was");
        }

        // ---- the rig ---------------------------------------------------------------------------------

        private sealed class FakeFixture : IInteractable
        {
            public int Presses;
            public string Id => "fixture.test_ice_box";
            public string VerbLabel => "Close the ice box";
            public Vector2 WorldPosition { get; set; }
            public float ReachMeters => 1.2f;
            public int Priority => 0;
            public InteractContext Contexts => InteractContext.OnDeck;
            public bool RequiresFacing => false;
            public bool IsAvailable => true;
            public void Interact(in InteractActor actor) => Presses++;
        }

        private sealed class FakeLadder : IBoardingLadder
        {
            public string Id => "wharf.test.ladder_0";
            public Vector2 WorldPosition { get; set; }
            public float TopElevationMeters { get; set; }
            public float FaceHeadingDegrees => 180f;
            public float RungMetres => 0.3f;
            public float StandoffMetres => 0.2f;
        }

        private void FaceCompass(ControlSwitcher sw, float compassDegrees)
        {
            float hull = DeckWalkController.DrawnHeadingDegreesOf(_boat);
            float deck = DeckRiderFacingMath.DeckBearingFor(compassDegrees, hull);
            sw.ConfigureDeckFacing(() => deck);
        }

        private ControlSwitcher AtTheThwartBesideALadder()
        {
            var playerGo = NewGo("Player", BoatPos + new Vector3(0f, 1f, 0f));
            var walk = playerGo.AddComponent<PlayerWalkController>();
            playerGo.AddComponent<DeckWalkController>().enabled = false;

            var boatGo = NewGo("Boat", BoatPos);
            var boat = boatGo.AddComponent<BoatController>();
            _boat = boatGo.transform;
            var hull = ScriptableObject.CreateInstance<BoatHullDef>();
            _spawned.Add(hull);
            hull.Id = "boat.dory"; hull.LengthMeters = 4.5f; hull.CameraWorldHeightMeters = 14f;
            boat.SetHull(hull);
            boat.enabled = false;

            var dock = NewGo("DockZone", BoatPos);
            var disembark = NewGo("Disembark", DisembarkPos);
            var swGo = NewGo("Switcher", Vector3.zero);
            var sw = swGo.AddComponent<ControlSwitcher>();
            sw.Configure(walk, boat, null, dock.transform, 3f, disembark.transform);

            Assert.IsTrue(HiddenHarbours.Tests.Support.TimedBoarding.Interact(sw), "harness: she boards");
            Assert.AreEqual(ControlMode.OnDeck, sw.Mode, "harness: boarding lands on the deck");

            _ladder = new FakeLadder { WorldPosition = DisembarkPos, TopElevationMeters = 2f };
            BoardingLadders.Register(_ladder);

            playerGo.transform.position = sw.HelmWorldPosition;   // stood up at the thwart
            return sw;
        }

        private GameObject NewGo(string name, Vector3 pos)
        {
            var g = new GameObject(name);
            g.transform.position = pos;
            _spawned.Add(g);
            return g;
        }
    }
}
