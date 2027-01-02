using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Boats;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The THREE-STATE control machine (trap arc Build 5 — the owner's on-deck control state):
    /// OnFoot ⇄ OnDeck ⇄ Aboard(at the helm). Covers: boarding lands ON THE DECK (walkable, boat
    /// un-driven, player riding the physics root); the helm is a STATION (walk to the spot + E to pilot,
    /// E again to step back); disembark happens from the deck under the standable-step-off rules; and the
    /// camera handoff signals fire per transition (ControlModeChanged each hop; the boat's
    /// ActiveBoatChanged only when the helm is taken). Driven through the public API + EventBus — no
    /// play-mode lifecycle needed.
    /// </summary>
    public class ControlSwitcherTests
    {
        // A flat tidal terrain + environment so OnLand()'s exposed-terrain depth read is deterministic.
        private sealed class FlatTerrain : ITidalTerrain
        {
            public float Elevation;
            public float ElevationAt(Vector2 worldPos) => Elevation;
        }

        private sealed class FlatEnv : IEnvironmentService
        {
            public float Level;
            public int WorldSeed => 0;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => default;
            public float TideHeightAt(double totalSeconds) => Level;
            public float WaterLevelAt(double totalSeconds) => Level;
        }

        private readonly List<Object> _spawned = new();
        private readonly List<ControlModeChanged> _modeEvents = new();
        private readonly List<ActiveBoatChanged> _boatEvents = new();
        private void OnMode(ControlModeChanged e) => _modeEvents.Add(e);
        private void OnBoat(ActiveBoatChanged e) => _boatEvents.Add(e);

        // Wire exposed terrain (ground at/above the water line → standable land) so disembark is allowed.
        private void WireExposedLand() =>
            (GameServices.TidalTerrain, GameServices.Environment) =
            (new FlatTerrain { Elevation = 0.2f }, new FlatEnv { Level = 0f });   // depth -0.2 m ≤ 0 = land

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            ResetTheInteractSeam();
            _modeEvents.Clear(); _boatEvents.Clear();
            EventBus.Clear<ControlModeChanged>();
            EventBus.Clear<ActiveBoatChanged>();
            EventBus.Subscribe<ControlModeChanged>(OnMode);
            EventBus.Subscribe<ActiveBoatChanged>(OnBoat);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<ControlModeChanged>(OnMode);
            EventBus.Unsubscribe<ActiveBoatChanged>(OnBoat);
            EventBus.Clear<ControlModeChanged>();
            EventBus.Clear<ActiveBoatChanged>();
            ResetTheInteractSeam();
            GameServices.Reset();
            foreach (var o in _spawned)
                if (o != null) Object.DestroyImmediate(o);
            _spawned.Clear();
        }

        /// <summary>Put every static the interact seam holds back to empty. Both ends, because these are
        /// process-wide registers: a candidate left registered would follow this fixture into the next
        /// suite, and a <c>InteractionGate</c> left raised by a boarding move that is still in flight at
        /// the end of a case would silence the verb in the one after it.</summary>
        private static void ResetTheInteractSeam()
        {
            Interactables.Clear();
            InteractVerb.Reset();
            InteractionGate.Reset();
            InteractActionClaim.Reset();
            InteractOffer.Reset();
            InteractActorProbe.Reset();
        }

        private GameObject NewGo(string name, Vector3 pos)
        {
            var g = new GameObject(name);
            g.transform.position = pos;
            _spawned.Add(g);
            return g;
        }

        // A fully-wired switcher, started on foot (boat controller/input disabled), dock zone at (0,-12) r=3.
        private (ControlSwitcher sw, PlayerWalkController walk, BoatController boat, DevBoatInput input, GameObject playerGo, GameObject boatGo)
            Build(Vector3 playerPos, Vector3 boatPos)
        {
            var playerGo = NewGo("Player", playerPos);
            var walk = playerGo.AddComponent<PlayerWalkController>(); // auto-adds Rigidbody2D + SpriteRenderer
            playerGo.AddComponent<DeckWalkController>().enabled = false; // the deck walk (Build 5)
            var boatGo = NewGo("Boat", boatPos);
            var boat = boatGo.AddComponent<BoatController>();          // auto-adds Rigidbody2D
            var input = boatGo.AddComponent<DevBoatInput>();          // requires BoatController

            var hull = ScriptableObject.CreateInstance<BoatHullDef>();
            hull.Id = "boat.dory"; hull.CameraWorldHeightMeters = 14f;
            _spawned.Add(hull);
            boat.SetHull(hull);

            walk.enabled = true; boat.enabled = false; input.enabled = false; // on-foot start

            var dock = NewGo("DockZone", new Vector3(0f, -12f, 0f));
            var disembark = NewGo("Disembark", new Vector3(0f, -10.5f, 0f));
            var swGo = NewGo("Switcher", Vector3.zero);
            var sw = swGo.AddComponent<ControlSwitcher>();
            sw.Configure(walk, boat, input, dock.transform, 3f, disembark.transform);
            return (sw, walk, boat, input, playerGo, boatGo);
        }

        // ---- somebody else's boat is never his to steer ---------------------------------------

        /// <summary>Every boat with an owner, each driven every way a boat here can be driven (oars, wheel,
        /// tiller, sheets): standing on her, at her helm, the key never puts him at it.</summary>
        [Test]
        public void SomebodyElsesBoat_IsNeverHisToSteer()
        {
            var owners = new List<HiddenHarbours.Boats.BoatOwnerDef>();
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:BoatOwnerDef"))
                owners.Add(UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenHarbours.Boats.BoatOwnerDef>(
                    UnityEditor.AssetDatabase.GUIDToAssetPath(guid)));
            owners.RemoveAll(o => o == null || o.Boat == null);
            Assert.Greater(owners.Count, 5, "the register is read");
            var driven = new HashSet<string>();
            foreach (var owner in owners)
            foreach (PropulsionType how in System.Enum.GetValues(typeof(PropulsionType)))
            {
                var hull = Object.Instantiate(owner.Boat); _spawned.Add(hull);
                hull.Propulsion = how;
                var copy = Object.Instantiate(owner); _spawned.Add(copy);
                copy.Boat = hull;
                var (sw, _, own, input, playerGo, _) = Build(Vector3.zero, new Vector3(400f, 0f, 0f));
                GameObject hers = NewGo("Hers", Vector3.zero);
                hers.AddComponent<HiddenHarbours.Boats.MooredBoat>().Configure(copy, 0f);
                Vector2 helm = hull.Visual != null && hull.Visual.Deck != null ? (Vector2)hull.Visual.Deck.HelmStationLocalMeters : Vector2.zero;
                foreach (Vector2 at in new[] { Vector2.zero, helm })
                {
                    playerGo.transform.position = at;
                    sw.TryInteract();
                    sw.TryInteract();
                    string who = $"{owner.Id} by {how}";
                    Assert.AreEqual(ControlMode.OnFoot, sw.Mode, who);
                    Assert.IsNull(GameServices.Helm.PilotedHull, who);
                    Assert.IsFalse(own.enabled || input.enabled, who + ": and no keys wake");
                }
                Assert.IsNull(hers.GetComponentInChildren<BoatController>(true), "there is nothing on her for his keys to drive");
                driven.Add(owner.Id);
            }
            Assert.AreEqual(owners.Count, driven.Count);
            TestContext.WriteLine($"{driven.Count} owners: {string.Join(", ", driven)}");
        }

        // ---- board → ON DECK (not the helm) --------------------------------------------------

        [Test]
        public void Board_InReach_LandsOnDeck_NotTheHelm()
        {
            var (sw, walk, boat, input, playerGo, boatGo) = Build(new Vector3(0f, -11.5f, 0f), new Vector3(0f, -13.8f, 0f));
            Assert.AreEqual(ControlMode.OnFoot, sw.Mode);

            bool ok = HiddenHarbours.Tests.Support.TimedBoarding.Interact(sw);

            Assert.IsTrue(ok, "boarding in reach should succeed");
            Assert.AreEqual(ControlMode.OnDeck, sw.Mode, "boarding lands ON THE DECK (Build 5), not the helm");
            Assert.IsFalse(walk.enabled, "the on-foot walk is off on deck (the deck controller drives)");
            Assert.IsFalse(boat.enabled, "the boat is NOT driven from the deck — the helm is a station");
            Assert.IsFalse(input.enabled, "steering input is dead unless at the helm");
            Assert.IsTrue(playerGo.GetComponent<SpriteRenderer>().enabled, "the deckhand is visible on deck");
            Assert.IsFalse(playerGo.GetComponent<Rigidbody2D>().simulated,
                "the player's physics is off on deck (transform-driven; the hull collider must not fight it)");
            Assert.AreSame(boatGo.transform, playerGo.transform.parent,
                "the deck-walking player rides the boat's PHYSICS ROOT (its drift carries them)");
            Assert.IsTrue(playerGo.GetComponent<DeckWalkController>().enabled, "the deck walk drives on deck");

            Assert.AreEqual(0, _boatEvents.Count, "no boat framing on boarding — that arrives when the helm is taken");
            Assert.AreEqual(1, _modeEvents.Count, "boarding retargets the camera (ControlModeChanged)");
            Assert.AreEqual(ControlMode.OnDeck, _modeEvents[0].Mode);
        }

        [Test]
        public void Board_OutOfReach_DoesNothing()
        {
            var (sw, walk, boat, _, _, _) = Build(new Vector3(-4.5f, 2.5f, 0f), new Vector3(0f, -13.8f, 0f)); // up by the cottage

            bool ok = HiddenHarbours.Tests.Support.TimedBoarding.Interact(sw);

            Assert.IsFalse(ok, "can't board from far away — boarding needs you within reach of the boat");
            Assert.AreEqual(ControlMode.OnFoot, sw.Mode);
            Assert.IsTrue(walk.enabled);
            Assert.IsFalse(boat.enabled);
            Assert.AreEqual(0, _modeEvents.Count);
            Assert.AreEqual(0, _boatEvents.Count);
        }

        // ---- the helm is a station: walk to it + E to pilot, E again to step back ------------

        [Test]
        public void TakeHelm_AtTheHelmSpot_EnablesSteering_AndHandsCameraToBoat()
        {
            var (sw, walk, boat, input, playerGo, _) = Build(new Vector3(0f, -11.5f, 0f), new Vector3(0f, -13.8f, 0f));
            HiddenHarbours.Tests.Support.TimedBoarding.Interact(sw); // board → deck
            _modeEvents.Clear(); _boatEvents.Clear();

            playerGo.transform.position = sw.HelmWorldPosition;   // walk to the tiller
            Assert.IsTrue(sw.WithinHelmReach(), "standing at the helm spot");
            bool ok = HiddenHarbours.Tests.Support.TimedBoarding.Interact(sw);

            Assert.IsTrue(ok, "taking the helm at the spot should succeed");
            Assert.AreEqual(ControlMode.Aboard, sw.Mode, "Aboard now means AT THE HELM");
            Assert.IsTrue(boat.enabled, "the boat controller drives at the helm");
            Assert.IsTrue(input.enabled, "steering input is live at the helm");
            Assert.IsFalse(walk.enabled, "walking is off at the helm");
            Assert.IsFalse(playerGo.GetComponent<DeckWalkController>().enabled, "deck walking is off at the helm");
            Assert.IsFalse(playerGo.GetComponent<SpriteRenderer>().enabled, "the figure hands over to the boat picture");

            Assert.AreEqual(1, _boatEvents.Count, "taking the helm zooms the camera to the boat (ActiveBoatChanged)");
            Assert.AreEqual("boat.dory", _boatEvents[0].BoatId);
            Assert.AreEqual(14f, _boatEvents[0].CameraWorldHeightMeters, 1e-4f);
            Assert.AreEqual(1, _modeEvents.Count);
            Assert.AreEqual(ControlMode.Aboard, _modeEvents[0].Mode);
        }

        [Test]
        public void TakeHelm_AwayFromTheHelmSpot_Refused()
        {
            // Boat far from the dock over open water (no terrain wired → not land), so the only deck action
            // in reach would be the helm — and the player isn't at it.
            var (sw, _, boat, _, _, _) = Build(new Vector3(50f, 50f, 0f), new Vector3(51f, 50f, 0f));
            HiddenHarbours.Tests.Support.TimedBoarding.Interact(sw); // board → deck (lands amidships, a step away from the helm)
            _modeEvents.Clear();

            Assert.IsFalse(sw.WithinHelmReach(), "the board spot is NOT within helm reach — you must walk to it");
            bool ok = HiddenHarbours.Tests.Support.TimedBoarding.Interact(sw);

            Assert.IsFalse(ok, "E away from the helm (and with no step-off) does nothing");
            Assert.AreEqual(ControlMode.OnDeck, sw.Mode, "still on deck");
            Assert.IsFalse(boat.enabled, "the boat stays un-driven");
            Assert.AreEqual(0, _modeEvents.Count);
        }

        [Test]
        public void LeaveHelm_StepsBackOntoTheDeck()
        {
            var (sw, walk, boat, input, playerGo, boatGo) = Build(new Vector3(0f, -11.5f, 0f), new Vector3(0f, -13.8f, 0f));
            HiddenHarbours.Tests.Support.TimedBoarding.Interact(sw);                                       // board → deck
            playerGo.transform.position = sw.HelmWorldPosition;
            HiddenHarbours.Tests.Support.TimedBoarding.Interact(sw);                                       // take the helm
            Assert.AreEqual(ControlMode.Aboard, sw.Mode);
            _modeEvents.Clear(); _boatEvents.Clear();

            bool ok = HiddenHarbours.Tests.Support.TimedBoarding.Interact(sw);                             // step back from the tiller

            Assert.IsTrue(ok, "stepping back from the helm is always allowed");
            Assert.AreEqual(ControlMode.OnDeck, sw.Mode);
            Assert.IsFalse(boat.enabled, "steering is dropped");
            Assert.IsFalse(input.enabled);
            Assert.IsFalse(walk.enabled, "still not the on-foot walk — the deck controller drives");
            Assert.IsTrue(playerGo.GetComponent<SpriteRenderer>().enabled, "the deckhand reappears");
            Assert.IsTrue(playerGo.GetComponent<DeckWalkController>().enabled);
            Assert.AreSame(boatGo.transform, playerGo.transform.parent, "still riding the physics root");
            Assert.AreEqual(1, _modeEvents.Count);
            Assert.AreEqual(ControlMode.OnDeck, _modeEvents[0].Mode);
        }

        [Test]
        public void LeaveHelm_UnderWay_ParksHer_ButLetsHerDrawnTrimEaseLevel()
        {
            // Her drawn bow is MeshHullDriver's; it snaps level only when her rest serial moves
            // (boats-and-navigation.md §2.7.3). Letting go of the tiller must park her without moving it.
            var (sw, _, boat, _, playerGo, boatGo) = Build(new Vector3(0f, -11.5f, 0f), new Vector3(0f, -13.8f, 0f));
            HiddenHarbours.Tests.Support.TimedBoarding.Interact(sw);                                       // board → deck
            playerGo.transform.position = sw.HelmWorldPosition;
            HiddenHarbours.Tests.Support.TimedBoarding.Interact(sw);                                       // take the helm
            Assert.AreEqual(ControlMode.Aboard, sw.Mode);
            var rb = boatGo.GetComponent<Rigidbody2D>();
            boat.SetControl(1f, 0.5f);
            rb.linearVelocity = new Vector2(0f, 3f);                // full ahead, with way on
            Assert.AreEqual(new Vector2(0f, 3f), rb.linearVelocity, "precondition: she has way on");
            int serial = boat.TrimRestSerial;

            bool ok = HiddenHarbours.Tests.Support.TimedBoarding.Interact(sw);                             // step back from the tiller

            Assert.IsTrue(ok);
            Assert.AreEqual(ControlMode.OnDeck, sw.Mode);
            Assert.AreEqual(Vector2.zero, rb.linearVelocity, "nobody at the tiller: she is brought to rest");
            Assert.AreEqual(0f, boat.Throttle, "…the throttle dropped");
            Assert.AreEqual(0f, boat.Steer, "…and the helm let go");
            Assert.AreEqual(0f, boat.TrimTargetDegrees, "she asks for level");
            Assert.AreEqual(serial, boat.TrimRestSerial,
                "…but her drawn bow is not put there at once: it settles on her lag");

            boat.Stop();   // a stop that moves her or starts her fresh does move it, in this same rig
            Assert.AreEqual(serial + 1, boat.TrimRestSerial, "harness: her rest serial is live here");
        }

        // ---- disembark happens FROM THE DECK, under the standable-step-off rules --------------

        [Test]
        public void Disembark_FromDeck_AtTheDock_LandsOnThePlanks()
        {
            WireExposedLand();   // the dock sits on standable land so stepping off is allowed
            var (sw, walk, boat, input, playerGo, _) = Build(new Vector3(0f, -11.5f, 0f), new Vector3(0f, -13.8f, 0f));
            HiddenHarbours.Tests.Support.TimedBoarding.Interact(sw); // board → deck (lands amidships, away from the helm spot)
            _modeEvents.Clear(); _boatEvents.Clear();

            Assert.IsFalse(sw.WithinHelmReach(), "not at the helm, so E means 'step ashore' here");
            bool ok = HiddenHarbours.Tests.Support.TimedBoarding.Interact(sw); // boat is at (0,-13.8), within r=3 of the dock (0,-12) and over land

            Assert.IsTrue(ok, "disembarking from the deck with the boat in the dock zone should succeed");
            Assert.AreEqual(ControlMode.OnFoot, sw.Mode);
            Assert.IsTrue(walk.enabled, "walking is re-enabled on foot");
            Assert.IsFalse(boat.enabled, "the boat controller is disabled on foot");
            Assert.IsFalse(input.enabled);
            Assert.IsNull(playerGo.transform.parent, "ashore the player stands free of the boat");
            Assert.IsTrue(playerGo.GetComponent<Rigidbody2D>().simulated, "physics is restored ashore");
            Assert.AreEqual(-10.5f, playerGo.transform.position.y, 1e-4f, "player is placed at the disembark point");
            Assert.AreEqual(0f, playerGo.transform.position.x, 1e-4f);
            Assert.AreEqual(1, _modeEvents.Count);
            Assert.AreEqual(ControlMode.OnFoot, _modeEvents[0].Mode);
        }

        [Test]
        public void Disembark_OverOpenWater_Refused_StaysOnDeck()
        {
            var (sw, _, boat, _, _, boatGo) = Build(new Vector3(0f, -11.5f, 0f), new Vector3(0f, -13.8f, 0f));
            HiddenHarbours.Tests.Support.TimedBoarding.Interact(sw); // board → deck
            _modeEvents.Clear(); _boatEvents.Clear();

            boatGo.transform.position = new Vector3(0f, -30f, 0f); // drifted far out (open water, no land wired)
            bool ok = HiddenHarbours.Tests.Support.TimedBoarding.Interact(sw);

            Assert.IsFalse(ok, "can't step off over open water");
            Assert.AreEqual(ControlMode.OnDeck, sw.Mode, "still on deck");
            Assert.AreEqual(0, _modeEvents.Count);
        }

        // ---- the full loop: walk → board → helm → sail → deck → step ashore -------------------

        [Test]
        public void FullLoop_SignalsFirePerTransition()
        {
            WireExposedLand();
            var (sw, _, _, _, playerGo, boatGo) = Build(new Vector3(0f, -11.5f, 0f), new Vector3(0f, -13.8f, 0f));

            HiddenHarbours.Tests.Support.TimedBoarding.Interact(sw);                                       // board → OnDeck
            playerGo.transform.position = sw.HelmWorldPosition;
            HiddenHarbours.Tests.Support.TimedBoarding.Interact(sw);                                       // deck → helm
            HiddenHarbours.Tests.Support.TimedBoarding.Interact(sw);                                       // helm → deck
            playerGo.transform.position = boatGo.transform.position + new Vector3(0f, 1.2f, 0f); // walk clear
            HiddenHarbours.Tests.Support.TimedBoarding.Interact(sw);                                       // deck → ashore

            Assert.AreEqual(ControlMode.OnFoot, sw.Mode, "the loop lands back on foot");
            Assert.AreEqual(4, _modeEvents.Count, "one ControlModeChanged per hop");
            Assert.AreEqual(ControlMode.OnDeck, _modeEvents[0].Mode);
            Assert.AreEqual(ControlMode.Aboard, _modeEvents[1].Mode);
            Assert.AreEqual(ControlMode.OnDeck, _modeEvents[2].Mode);
            Assert.AreEqual(ControlMode.OnFoot, _modeEvents[3].Mode);
            Assert.AreEqual(1, _boatEvents.Count, "the boat framing arrives exactly once — when the helm is taken");
        }

        // =====================================================================================
        //  ON DECK, THE REGISTRY IS ASKED BEFORE THE STEP ASHORE (lead-architect, 2026-08-25)
        //
        //  The amended invariant: BOARDING AND THE HELM WIN OVER THE REGISTRY; STEP-ASHORE YIELDS TO A
        //  RESOLVING FIXTURE. Before it, CanStepAshore() is true from the WHOLE deck of a boat that is
        //  tied up or lying over bared ground, so BeginInteract answered every such press with the step
        //  off and no OnDeck fixture on a docked boat — a cabin door, a pail, a hauler — could ever be
        //  pressed. These pin the new rung and, just as hard, the three rungs that did NOT move.
        // =====================================================================================

        /// <summary>
        /// A candidate as a plain object rather than a test MonoBehaviour: Unity mints a MonoScript per
        /// .cs file by filename, so a second MonoBehaviour declared in this one has none and
        /// <c>AddComponent</c> is unreliable for it (<c>InteractVerbPlayTests</c>' note). Nothing is lost
        /// — the seam is an interface, so a plain object registers exactly as a component does.
        ///
        /// <para><see cref="IsAvailable"/> COUNTS its reads on purpose. <see cref="InteractResolver"/>
        /// asks each in-context candidate for it exactly once per resolve, which makes this a resolve
        /// counter — and that is how "one press, one resolve" is pinned below without reaching inside
        /// the switcher.</para>
        /// </summary>
        private sealed class Fake : IInteractable
        {
            public string Id { get; set; } = "test.deck_fixture";
            public Vector2 WorldPosition { get; set; }
            public float ReachMeters { get; set; } = 2f;
            public int Priority { get; set; } = InteractPriority.Fixture;
            public InteractContext Contexts { get; set; } = InteractContext.OnDeck;
            public bool RequiresFacing { get; set; }
            public string VerbLabel { get; set; } = "Work the thing";

            /// <summary>How many times the press has actually reached this candidate.</summary>
            public int Calls;

            /// <summary>How many times the resolver has considered it (see the class remarks).</summary>
            public int Resolves;

            public bool IsAvailable { get { Resolves++; return true; } }

            public void Interact(in InteractActor actor) => Calls++;
        }

        /// <summary>Register a candidate at a world position. Relinquished wholesale in TearDown, which is
        /// what keeps this fixture's doubles out of the next suite's registry.</summary>
        private static Fake Candidate(Vector3 at, float reach = 2f,
                                      InteractContext where = InteractContext.OnDeck)
        {
            var c = new Fake { WorldPosition = at, ReachMeters = reach, Contexts = where };
            Interactables.Register(c);
            return c;
        }

        /// <summary>Get her aboard the instant way and hand back where the fisher ends up standing —
        /// away from the tiller, which is the only place on the deck where this ladder is decided.</summary>
        private static Vector3 BoardAndStandAwayFromTheHelm(ControlSwitcher sw, GameObject playerGo)
        {
            Assert.IsTrue(HiddenHarbours.Tests.Support.TimedBoarding.Interact(sw), "harness: she has to actually get aboard");
            Assert.AreEqual(ControlMode.OnDeck, sw.Mode);
            Assert.IsFalse(sw.WithinHelmReach(), "harness: the board spot is away from the tiller");
            return playerGo.transform.position;
        }

        /// <summary>The instant path — this section is about which verb a press IS, never about how long
        /// the fisher takes to climb. The MOVE route is pinned separately, below.</summary>
        private static void NoBoardingMove(ControlSwitcher sw)
            => sw.ConfigureBoardingMove(false, 3f, 0.8f, 0.55f, 0.35f);

        [Test]
        public void OnDeck_AtAWharf_ACandidateInReachTakesThePress_AndSheStaysAboard()
        {
            WireExposedLand();
            var (sw, _, _, _, playerGo, _) = Build(new Vector3(0f, -11.5f, 0f), new Vector3(0f, -13.8f, 0f));
            NoBoardingMove(sw);
            Vector3 onDeck = BoardAndStandAwayFromTheHelm(sw, playerGo);
            _modeEvents.Clear(); _boatEvents.Clear();

            Fake fixture = Candidate(onDeck);
            Assert.IsTrue(sw.CanStepAshore(), "harness: she is tied up, so the OLD ladder would step her off");

            Assert.IsTrue(sw.BeginInteract(), "the press was spent");

            Assert.AreEqual(1, fixture.Calls, "…on the fixture: on deck the registry is asked BEFORE the step off");
            Assert.AreEqual(ControlMode.OnDeck, sw.Mode, "and she is still aboard");
            Assert.AreEqual(0, _modeEvents.Count, "nothing transitioned — one press, one action");
        }

        [Test]
        public void OnDeck_AtAWharf_WithNothingRegistered_SheStepsAshoreExactlyAsBefore()
        {
            // The non-regression, and the whole reason the insertion is safe: an empty registry resolves
            // nothing, so the two branches below it run exactly as they always did.
            WireExposedLand();
            var (sw, walk, _, _, playerGo, _) = Build(new Vector3(0f, -11.5f, 0f), new Vector3(0f, -13.8f, 0f));
            NoBoardingMove(sw);
            BoardAndStandAwayFromTheHelm(sw, playerGo);
            _modeEvents.Clear();

            Assert.AreEqual(0, Interactables.Count, "nothing registered, as a region with no fixtures has");
            Assert.IsTrue(HiddenHarbours.Tests.Support.TimedBoarding.BeginInteract(sw), "E steps her ashore");

            Assert.AreEqual(ControlMode.OnFoot, sw.Mode);
            Assert.IsTrue(walk.enabled, "walking is re-enabled on foot");
            Assert.IsNull(playerGo.transform.parent, "ashore she stands free of the boat");
            Assert.AreEqual(1, _modeEvents.Count);
            Assert.AreEqual(ControlMode.OnFoot, _modeEvents[0].Mode);
        }

        [Test]
        public void OnDeck_AtTheHelm_TheHelmStillWins_OverACandidateStandingAtIt()
        {
            // The rung ABOVE the new one, pinned: taking the helm is unconditional and the registry never
            // sees the press at the tiller.
            WireExposedLand();
            var (sw, _, boat, input, playerGo, _) = Build(new Vector3(0f, -11.5f, 0f), new Vector3(0f, -13.8f, 0f));
            NoBoardingMove(sw);
            HiddenHarbours.Tests.Support.TimedBoarding.Interact(sw);                                      // board → deck
            playerGo.transform.position = sw.HelmWorldPosition;    // walk to the tiller
            Assert.IsTrue(sw.WithinHelmReach());
            Fake fixture = Candidate(sw.HelmWorldPosition);
            _modeEvents.Clear(); _boatEvents.Clear();

            Assert.IsTrue(sw.BeginInteract());

            Assert.AreEqual(ControlMode.Aboard, sw.Mode, "the helm is a station and it keeps the press");
            Assert.IsTrue(boat.enabled, "…she is being steered");
            Assert.IsTrue(input.enabled);
            Assert.AreEqual(0, fixture.Calls, "the candidate never got asked");
            Assert.AreEqual(0, fixture.Resolves, "…and was not even resolved: the helm answers first");
        }

        [Test]
        public void OnFoot_BoardingStillWins_OverACandidateAtHerFeet()
        {
            // The SHORE ladder is unchanged by this ruling, and that is a policy call worth a pin of its
            // own: the end state (boarding registers as a candidate and the resolver arbitrates it) stays
            // deferred, so this test should go red only when THAT is built.
            WireExposedLand();
            var (sw, _, _, _, playerGo, _) = Build(new Vector3(0f, -11.5f, 0f), new Vector3(0f, -13.8f, 0f));
            NoBoardingMove(sw);
            Fake fixture = Candidate(playerGo.transform.position, where: InteractContext.OnFoot);

            Assert.IsTrue(HiddenHarbours.Tests.Support.TimedBoarding.BeginInteract(sw));

            Assert.AreEqual(ControlMode.OnDeck, sw.Mode, "boarding took the press, exactly as it always has");
            Assert.AreEqual(0, fixture.Calls, "…and the candidate did not also fire");
        }

        [Test]
        public void WithTheVerbSwitchedOff_TheDockedDeckPressStepsAshore_ExactlyAsItDidBefore()
        {
            // The A/B and the escape hatch. The early consult goes through the same TryInteractCandidate
            // the tail one does, so one flag still restores the whole pre-seam ladder.
            WireExposedLand();
            var (sw, _, _, _, playerGo, _) = Build(new Vector3(0f, -11.5f, 0f), new Vector3(0f, -13.8f, 0f));
            NoBoardingMove(sw);
            Vector3 onDeck = BoardAndStandAwayFromTheHelm(sw, playerGo);
            sw.ConfigureInteractVerb(false, InteractResolver.DefaultFacingArcDegrees);
            Fake fixture = Candidate(onDeck);

            Assert.IsTrue(HiddenHarbours.Tests.Support.TimedBoarding.BeginInteract(sw));

            Assert.AreEqual(ControlMode.OnFoot, sw.Mode, "she stepped ashore, as she did before the seam existed");
            Assert.AreEqual(0, fixture.Calls);
            Assert.AreEqual(0, fixture.Resolves, "with the verb off the registry is not consulted at all");
        }

        // ---- the MOVE route, which is the other way off a deck --------------------------------

        [Test]
        public void OnDeck_AtAWharf_ACandidateInReach_StopsTheDisembarkMOVE_NotJustTheInstantPath()
        {
            // The boarding MOVE is left ON here (the shipped default): the consult sits above BOTH ways
            // off the deck, so the move must not set off either.
            WireExposedLand();
            var (sw, _, _, _, playerGo, _) = Build(new Vector3(0f, -11.5f, 0f), new Vector3(0f, -13.8f, 0f));
            Vector3 onDeck = BoardAndStandAwayFromTheHelm(sw, playerGo);
            Fake fixture = Candidate(onDeck);

            Assert.IsTrue(sw.BeginInteract());

            Assert.AreEqual(1, fixture.Calls, "the fixture took it");
            Assert.IsFalse(sw.IsBoardingMove, "…so the walk to the rail never set off");
            Assert.AreEqual(ControlMode.OnDeck, sw.Mode);
            Assert.IsFalse(InteractionGate.IsBlocked, "and no move is holding the interact key");
        }

        [Test]
        public void OnDeck_AtAWharf_WithNothingRegistered_TheDisembarkMoveStillSetsOff()
        {
            WireExposedLand();
            var (sw, _, _, _, playerGo, _) = Build(new Vector3(0f, -11.5f, 0f), new Vector3(0f, -13.8f, 0f));
            BoardAndStandAwayFromTheHelm(sw, playerGo);

            Assert.IsTrue(sw.BeginInteract(), "E off the helm spot starts the step ashore");
            Assert.IsTrue(sw.IsBoardingMove, "the fisher is walking to the rail");
            Assert.AreEqual(ControlMode.OnDeck, sw.Mode, "…and has not landed yet");
        }

        // ---- one press, one resolve ------------------------------------------------------------

        /// <summary>
        /// ⭐ <b>One press, ONE resolve</b> — the claim this case exists for, and it is unchanged.
        ///
        /// <para><b>⚠ WHAT IT USED TO ASSERT, and the two rulings that moved it (2026-09-08).</b> It used
        /// to say the press did <i>nothing at all</i> over open water, and that was true — but only by
        /// accident. The rail rung WAS reached and refused, because from amidships port and starboard tie
        /// and <c>OverTheSideMath.OutwardNormalOnBox</c> cancels to zero; and the fisher was only ever
        /// amidships-adjacent here because the boarding seat was a world-axis offset. #789 made E answer
        /// the way you are facing and #794 seated her where the seat is authored and broke that tie to
        /// starboard, so a deck press away from the helm over open water now has somewhere to go: the
        /// RAIL, which is the owner's 2026-09-02 verb reaching the case it always described.</para>
        ///
        /// <para>So the outcome is restated and the claim is kept: the registry is consulted exactly ONCE
        /// however the press is spent, or every deck press would cost two scans instead of one (rule 7).</para>
        /// </summary>
        [Test]
        public void ADeckPress_ResolvesTheRegistryExactlyOnce_EvenWhenNothingIsRegistered()
        {
            // Away from the helm over open water — the ONE path that reaches both consult sites.
            var (sw, _, _, _, playerGo, boatGo) = Build(new Vector3(0f, -11.5f, 0f), new Vector3(0f, -13.8f, 0f));
            NoBoardingMove(sw);
            BoardAndStandAwayFromTheHelm(sw, playerGo);

            boatGo.transform.position = new Vector3(0f, -30f, 0f);   // drifted out: no dock, no land
            Assert.IsFalse(sw.CanStepAshore(), "harness: nothing standable to step onto");
            Assert.IsFalse(sw.WithinHelmReach(), "harness: still away from the tiller");
            Fake outOfReach = Candidate(playerGo.transform.position + new Vector3(50f, 0f, 0f));

            Assert.IsTrue(sw.BeginInteract(),
                          "with nothing registered and nowhere to step, the press is the RAIL's");

            Assert.AreEqual(0, outOfReach.Calls);
            Assert.AreEqual(1, outOfReach.Resolves,
                            "asked ONCE — the deck's early consult, not that one and the tail as well");
            Assert.IsTrue(sw.OnWashboard, "…and she is standing on the gunwale");
            Assert.AreEqual(ControlMode.OnDeck, sw.Mode, "which is a place on her deck, not a mode");
        }

        // =====================================================================================
        //  AT A CABIN DOOR, E ONLY OPENS THE DOOR (owner playtest, 2026-09-17)
        //
        //  "only open the door, you should need to be within a small radius of the helm to push e and
        //  take control". Two halves, pinned apart: the helm radius is SMALL, and inside it a cabin door
        //  she stands NEARER than the helm keeps the press. Every other fixture keeps the 08-25 ranking
        //  (the helm is a station and beats a pail at your feet), and that is pinned again here too.
        // =====================================================================================

        /// <summary>The owner's "small radius", in metres. A literal on purpose: a guard that asked the
        /// switcher for its own radius would pass whatever the radius became.</summary>
        private const float OwnersHelmRadius = 0.5f;

        /// <summary>
        /// A cabin door as the switcher sees one — a candidate that is also an <see cref="ICabinThreshold"/>.
        /// A plain object for the reason <see cref="Fake"/> is one, and a resolve counter the same way.
        /// </summary>
        private sealed class FakeDoor : IInteractable, ICabinThreshold
        {
            public string Id { get; set; } = "test.cabin_door";
            public Vector2 WorldPosition { get; set; }
            public float ReachMeters { get; set; } = 1.2f;
            public int Priority { get; set; } = InteractPriority.Fixture;
            public InteractContext Contexts { get; set; } = InteractContext.OnDeck;
            public bool RequiresFacing { get; set; }
            public string VerbLabel { get; set; } = "Open the door";

            /// <summary>False is a door playing its cue: a moving leaf answers unavailable.</summary>
            public bool Available = true;

            public int Calls;
            public int Resolves;

            public bool IsAvailable { get { Resolves++; return Available; } }

            public void Interact(in InteractActor actor) => Calls++;

            public bool TryWalkThrough(Vector2 hullLocalMetres, Vector2 heldHullLocal, float deltaSeconds) => false;
        }

        private static FakeDoor DoorAt(Vector3 at)
        {
            var door = new FakeDoor { WorldPosition = at };
            Interactables.Register(door);
            return door;
        }

        /// <summary>Aboard over open water — no dock, no land, so no step ashore can take the press — and
        /// standing <paramref name="fromTheHelm"/> off the helm spot, which is handed back.</summary>
        private (ControlSwitcher sw, BoatController boat, GameObject playerGo, Vector3 helm)
            AboardInOpenWaterAt(Vector2 fromTheHelm)
        {
            var (sw, _, boat, _, playerGo, _) = Build(new Vector3(50f, 50f, 0f), new Vector3(51f, 50f, 0f));
            NoBoardingMove(sw);
            Assert.IsTrue(HiddenHarbours.Tests.Support.TimedBoarding.Interact(sw), "harness: she has to actually get aboard");
            Assert.AreEqual(ControlMode.OnDeck, sw.Mode);
            Assert.IsFalse(sw.CanStepAshore(), "harness: open water, nothing to step onto");

            Vector3 helm = sw.HelmWorldPosition;
            playerGo.transform.position = helm + (Vector3)fromTheHelm;
            _modeEvents.Clear(); _boatEvents.Clear();
            return (sw, boat, playerGo, helm);
        }

        [Test]
        public void TheHelmRadius_IsTheOwnersSmallRadius()
        {
            var (sw, _, playerGo, helm) = AboardInOpenWaterAt(new Vector2(OwnersHelmRadius - 0.01f, 0f));
            Assert.IsTrue(sw.WithinHelmReach(), "just inside half a metre, the helm is in reach");

            playerGo.transform.position = helm + new Vector3(0f, -(OwnersHelmRadius - 0.01f), 0f);
            Assert.IsTrue(sw.WithinHelmReach(), "…in every direction: it is a radius");

            playerGo.transform.position = helm + new Vector3(OwnersHelmRadius + 0.01f, 0f, 0f);
            Assert.IsFalse(sw.WithinHelmReach(), "just outside it, it is not");
            Assert.IsFalse(HiddenHarbours.Tests.Support.TimedBoarding.Interact(sw), "and E there takes nothing");
            Assert.AreEqual(ControlMode.OnDeck, sw.Mode);
            Assert.AreEqual(0, _boatEvents.Count, "the camera never went to the boat");
        }

        [Test]
        public void InsideTheHelmRadius_NearerACabinDoor_EOpensTheDoor_AndNeverTakesTheHelm()
        {
            // The owner's playtest: a wheelhouse door a pace from the wheel, the fisher at the door and
            // inside the helm radius. Before 2026-09-17 this press took the helm and the door never moved.
            var (sw, boat, _, helm) = AboardInOpenWaterAt(new Vector2(0.3f, 0f));
            FakeDoor door = DoorAt(helm + new Vector3(0.5f, 0f, 0f));

            Assert.IsTrue(sw.WithinHelmReach(), "harness: she IS inside the helm radius");
            Assert.IsFalse(sw.TakesTheHelmOnThisPress(), "…but she is standing at the door");
            Assert.IsFalse(sw.CanInteract(), "so the switcher has nothing of its own to offer there");

            Assert.IsTrue(sw.BeginInteract(), "the press was spent");

            Assert.AreEqual(1, door.Calls, "…on the door");
            Assert.AreEqual(1, door.Resolves, "one press, one resolve, as everywhere else on the deck");
            Assert.AreEqual(ControlMode.OnDeck, sw.Mode, "she is still on deck, not at the helm");
            Assert.IsFalse(boat.enabled, "nobody is steering");
            Assert.AreEqual(0, _boatEvents.Count, "and the camera never went to the boat");
            Assert.AreEqual(0, _modeEvents.Count);
        }

        [Test]
        public void OnTheHelmSpot_TheHelmStillWins_OverACabinDoorBesideIt()
        {
            var (sw, boat, _, helm) = AboardInOpenWaterAt(Vector2.zero);
            FakeDoor door = DoorAt(helm + new Vector3(0.4f, 0f, 0f));

            Assert.IsTrue(sw.TakesTheHelmOnThisPress(), "on the spot, the helm is nearer than any door");
            Assert.IsTrue(sw.BeginInteract());

            Assert.AreEqual(ControlMode.Aboard, sw.Mode, "E took the helm");
            Assert.IsTrue(boat.enabled);
            Assert.AreEqual(1, _boatEvents.Count);
            Assert.AreEqual(0, door.Calls, "the door never heard the press");
            Assert.AreEqual(0, door.Resolves, "…and was not even resolved: the helm answers first");
        }

        [Test]
        public void ADoorMidSwing_StillKeepsTheHelmFromThePress()
        {
            // A door playing its cue answers unavailable, so the resolver skips it. A second press during
            // the swing must not fall through to the helm: she is still standing at the door.
            var (sw, boat, _, helm) = AboardInOpenWaterAt(new Vector2(0.3f, 0f));
            FakeDoor door = DoorAt(helm + new Vector3(0.5f, 0f, 0f));
            door.Available = false;

            Assert.IsFalse(sw.TakesTheHelmOnThisPress(), "where she stands, not what the door is doing, decides");

            sw.BeginInteract();   // where else the press goes (the rail, over open water) is not this case's

            Assert.AreNotEqual(ControlMode.Aboard, sw.Mode, "E mid-swing never takes the helm");
            Assert.IsFalse(boat.enabled);
            Assert.AreEqual(0, _boatEvents.Count);
            Assert.AreEqual(0, door.Calls, "an unavailable door is not worked");
        }

        [Test]
        public void ADoorThatDoesNotReachHer_LeavesTheHelmItsPress()
        {
            var (sw, _, _, helm) = AboardInOpenWaterAt(new Vector2(0.3f, 0f));
            FakeDoor door = DoorAt(helm + new Vector3(0.5f, 0f, 0f));
            door.ReachMeters = 0.1f;   // nearer than the helm, but she is outside the door's own reach

            Assert.IsTrue(sw.TakesTheHelmOnThisPress(), "a door she cannot work is not a door she is at");
            Assert.IsTrue(sw.BeginInteract());

            Assert.AreEqual(ControlMode.Aboard, sw.Mode);
            Assert.AreEqual(0, door.Calls);
        }

        [Test]
        public void OnlyADoorYields_APailNearerThanTheHelmStillLosesToIt()
        {
            var (sw, _, _, helm) = AboardInOpenWaterAt(new Vector2(0.3f, 0f));
            Fake pail = Candidate(helm + new Vector3(0.5f, 0f, 0f));

            Assert.IsTrue(sw.TakesTheHelmOnThisPress(), "not a door: the helm is still a station");
            Assert.IsTrue(sw.BeginInteract());

            Assert.AreEqual(ControlMode.Aboard, sw.Mode);
            Assert.AreEqual(0, pail.Calls);
            Assert.AreEqual(0, pail.Resolves, "the helm answered first, exactly as it did before the ruling");
        }

        [Test]
        public void WithTheVerbSwitchedOff_TheHelmTakesThePressAtTheDoor()
        {
            // The escape hatch: with the verb off E cannot open a door at all, so there is nothing to yield
            // to and the helm radius alone decides.
            var (sw, boat, _, helm) = AboardInOpenWaterAt(new Vector2(0.3f, 0f));
            FakeDoor door = DoorAt(helm + new Vector3(0.5f, 0f, 0f));
            sw.ConfigureInteractVerb(false, InteractResolver.DefaultFacingArcDegrees);

            Assert.IsTrue(sw.TakesTheHelmOnThisPress());
            Assert.IsTrue(sw.BeginInteract());

            Assert.AreEqual(ControlMode.Aboard, sw.Mode);
            Assert.IsTrue(boat.enabled);
            Assert.AreEqual(0, door.Calls);
            Assert.AreEqual(0, door.Resolves);
        }

        [Test]
        public void TowedDeck_AtTheFallbackTiller_NeitherOffersNorTakesTheHelm()
        {
            var (sw, boat, _, _) = AboardInOpenWaterAt(Vector2.zero);
            Assert.IsTrue(sw.TakesTheHelmOnThisPress());
            boat.Hull.Propulsion = PropulsionType.Towed;
            Assert.IsTrue(sw.WithinHelmReach());
            Assert.IsFalse(sw.TakesTheHelmOnThisPress());
            var refresh = typeof(ControlSwitcher).GetMethod("UpdateOffer",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(refresh);
            refresh.Invoke(sw, null);
            Assert.AreNotEqual(ControlStrings.IdTakeHelm, InteractOffer.Current.Id);
            // BeginInteract can still handle other deck verbs. Test the steering transition itself.
            Assert.IsFalse(sw.TryInteract());
            Assert.AreEqual(ControlMode.OnDeck, sw.Mode);
            Assert.IsFalse(boat.enabled);
        }

        [Test]
        public void ThePopupAgrees_AtTheDoorItOffersTheDoor_OnTheHelmSpotTheHelm()
        {
            var (sw, _, playerGo, helm) = AboardInOpenWaterAt(new Vector2(0.3f, 0f));
            FakeDoor door = DoorAt(helm + new Vector3(0.5f, 0f, 0f));
            // Update() would also read the keyboard and the shell; the popup is these two calls of it.
            System.Reflection.MethodInfo updateOffer = typeof(ControlSwitcher).GetMethod(
                "UpdateOffer", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(updateOffer, "harness: the switcher's popup refresh");

            void Refresh()
            {
                InteractVerb.PublishCandidate(
                    InteractActor.For(playerGo.transform.position, Vector2.zero, ControlMode.OnDeck),
                    InteractResolver.DefaultFacingArcDegrees);
                updateOffer.Invoke(sw, null);
            }

            Refresh();
            Assert.IsTrue(InteractOffer.Current.Has, "something is offered at the door");
            Assert.AreEqual(door.Id, InteractOffer.Current.Id, "…and it is the door, not the helm");
            Assert.AreEqual("Open the door", InteractOffer.Current.Label);

            playerGo.transform.position = helm;
            Refresh();
            Assert.AreEqual(ControlStrings.IdTakeHelm, InteractOffer.Current.Id, "on the spot the popup says the helm");
        }

        // ---- the deck clamp maths (pure) ------------------------------------------------------

        [Test]
        public void DeckWalk_ClampToDeck_KeepsThePlayerOnTheDeck()
        {
            Vector2 center = new Vector2(0f, 0.2f);
            Vector2 half = new Vector2(0.7f, 1.6f);

            Assert.AreEqual(new Vector2(0f, 0.2f), DeckWalkController.ClampToDeck(new Vector2(0f, 0.2f), center, half),
                "inside the deck stays put");
            Assert.AreEqual(new Vector2(0.7f, 0.2f), DeckWalkController.ClampToDeck(new Vector2(5f, 0.2f), center, half),
                "east of the rail clamps to the rail");
            Assert.AreEqual(new Vector2(-0.7f, -1.4f), DeckWalkController.ClampToDeck(new Vector2(-9f, -9f), center, half),
                "a far corner clamps to the deck corner");
        }

        [Test]
        public void DeckWalk_Step_MovesAndClamps_DiagonalNotFaster()
        {
            Vector2 center = Vector2.zero;
            Vector2 half = new Vector2(1f, 2f);

            // A straight step moves speed*dt.
            Vector2 s1 = DeckWalkController.Step(Vector2.zero, Vector2.up, 2f, 0.5f, center, half);
            Assert.AreEqual(new Vector2(0f, 1f), s1);

            // A diagonal input is magnitude-clamped (not √2 faster).
            Vector2 s2 = DeckWalkController.Step(Vector2.zero, new Vector2(1f, 1f), 2f, 0.5f, center, half);
            Assert.AreEqual(1f, s2.magnitude, 1e-4f, "diagonals aren't faster");

            // Walking off the bow clamps at the deck edge.
            Vector2 s3 = DeckWalkController.Step(new Vector2(0f, 1.9f), Vector2.up, 10f, 1f, center, half);
            Assert.AreEqual(2f, s3.y, 1e-4f, "clamped at the bow rail");
        }
    }
}
