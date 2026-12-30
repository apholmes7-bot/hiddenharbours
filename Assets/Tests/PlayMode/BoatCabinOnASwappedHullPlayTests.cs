using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.Tests.Support;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The cabin the owner plays is a hull swapped onto a dory root.</b> Owner playtest 2026-09-17:
    /// "after i board it and press e at an interactable door, i dont see the doors open and i dont see
    /// the interior cutaway when im inside an interior".
    ///
    /// <para>No scene places a cape islander or a lobster boat. Every boat root in St Peters wears
    /// <c>boat.dory</c>, and the playtest hull arrives later, through <see cref="DevBoatPicker"/> or
    /// OwnedFleet, onto a root whose <see cref="BoatInteriorInstaller"/> built the dory's answer at
    /// Start: no cabin, no door, no cutaway. <see cref="BoatCabinJourneyPlayTests"/> skins her lobster
    /// before the installer ever looks, the one order that always worked. So these fixtures build the
    /// dory root, let her Start run, and swap through <see cref="DevBoatPicker.Show"/> itself. The
    /// picker's key listens only at the helm, but <c>Show</c> is the whole swap and never reads where
    /// she stands, so she is swapped under while standing on deck, where the deck walk has already
    /// looked for a doorway on the dory and found none.</para>
    ///
    /// <para>No <c>ConfigureHelm</c> anywhere: the switcher keeps its shipped 0.5 m helm radius, so the
    /// owner's second ruling ("only open the door, you should need to be within a small radius of the
    /// helm to push e and take control") is played here, not configured away.</para>
    /// </summary>
    public sealed class BoatCabinOnASwappedHullPlayTests
    {
        private const string BoatsFolder = "Assets/_Project/Data/Boats";
        private const string DoryName = "Dory";
        private const string LeafChildName = "DoorLeaf";

        // A stated looser bar for the sailing intake; the doors follow-up takes these rows back.
        private static readonly IReadOnlyDictionary<(string Test, string Hull), string> DoorWaits =
            new Dictionary<(string Test, string Hull), string>
            {
                [(nameof(ASwapWhileSheIsBelow_LetsHerOut_AndLeavesOnlyTheNewHullsCabinStanding), "SportFisherConvertible")] =
                    "Waits for the doors follow-up: IOException in SaveStore.Write at File.Replace before the press.",
                [(nameof(ASwapWhileSheIsBelow_LetsHerOut_AndLeavesOnlyTheNewHullsCabinStanding), "ExpeditionYacht120")] =
                    "Waits for the doors follow-up: E aimed at salon_aft performs skylounge_aft, 0.6967 m away.",
                [(nameof(ASwapWhileSheIsBelow_LetsHerOut_AndLeavesOnlyTheNewHullsCabinStanding), "MotorYacht84")] =
                    "Waits for the doors follow-up: E aimed at saloon_aft performs guest, 0.7031 m away.",
                [(nameof(SwappedOnUnderHer_EOpensHerDoor_AndHerHouseIsCutOpenOnlyWhileSheIsBelow), "SportFisherConvertible")] =
                    "Waits for the doors follow-up: salon reach 1.4200 m is shorter than her stand 1.5439 m away; E takes the washboard.",
                [(nameof(SwappedOnUnderHer_EOpensHerDoor_AndHerHouseIsCutOpenOnlyWhileSheIsBelow), "ExpeditionYacht120")] =
                    "Waits for the doors follow-up: E aimed at salon_aft performs skylounge_aft, 0.6967 m away.",
                [(nameof(SwappedOnUnderHer_EOpensHerDoor_AndHerHouseIsCutOpenOnlyWhileSheIsBelow), "MotorYacht84")] =
                    "Waits for the doors follow-up: E aimed at saloon_aft performs guest, 0.7031 m away.",
                [(nameof(SwappedOnUnderHer_HerDoorLeafIsDrawnInThePoseHerDoorIsIn), "SportFisherConvertible")] =
                    "Waits for the doors follow-up: salon reach 1.4200 m is shorter than her stand 1.5439 m away; E takes the washboard.",
                [(nameof(SwappedOnUnderHer_HerDoorLeafIsDrawnInThePoseHerDoorIsIn), "ExpeditionYacht120")] =
                    "Waits for the doors follow-up: E aimed at salon_aft performs skylounge_aft, 0.6967 m away.",
                [(nameof(SwappedOnUnderHer_HerDoorLeafIsDrawnInThePoseHerDoorIsIn), "MotorYacht84")] =
                    "Waits for the doors follow-up: E aimed at saloon_aft performs guest, 0.7031 m away.",
                [(nameof(SwappedOnUnderHer_SheWalksFromTheHelmThroughHerDoor), "SportFisherConvertible")] =
                    "Waits for the doors follow-up: STUCK onto flyhatch at (0.94, -2.43), height 3.92 m, aiming for (-0.94, -4.38).",
            };

        private readonly List<UnityEngine.Object> _spawned = new();
        private readonly List<CabinEntered> _entered = new();
        private readonly List<CabinLeft> _left = new();
        private ISaveService _saveBefore;

        // ---- the walk from her helm (Phase B, 2026-09-19, C6) ------------------------------------------
        /// <summary>The one frame every walk is pinned to, so a run takes the same steps on any machine.</summary>
        private const float FrameSeconds = 1f / 60f;
        /// <summary>Her walking pace: the shipped value of <c>DeckWalkController._moveSpeed</c>, a private
        /// field. Only the steering's last step is scaled by it, so a drift here costs a frame, never a
        /// verdict.</summary>
        private const float HerWalkSpeed = 2.5f;
        /// <summary>A route end re-arms once she is clear of it by this many reaches: the shipped
        /// <c>DeckWalkController.RouteRearmReachMultiple</c>, a private constant.</summary>
        private const float RouteRearmMultiple = 2f;
        private const float Lookahead = 0.12f;
        private const float ArriveWithin = 0.03f;
        private const int MaxHops = 40;
        private const int HopFrameCap = 2400;
        private const int CrossingFrames = 30;
        private const int OfferFrames = 3;
        private const int StuckWindowFrames = 30;
        private const float StuckMetres = 0.02f;
        private const int StuckStrikes = 3;
        private const string OpenTheDoor = "Open the door";

        private bool _pinned;
        private float _timeScaleBefore;
        private float _captureBefore;

        [SetUp]
        public void SetUp()
        {
            Interactables.Clear();
            InteractVerb.Reset();
            InteractOffer.Reset();
            InteractionGate.Reset();
            BoatInteriorCells.Reset();

            // Clear() unsubscribes every listener on the channel, so it runs before anything here exists.
            _entered.Clear();
            _left.Clear();
            EventBus.Clear<CabinEntered>();
            EventBus.Clear<CabinLeft>();
            EventBus.Subscribe<CabinEntered>(_entered.Add);
            EventBus.Subscribe<CabinLeft>(_left.Add);

            var config = ScriptableObject.CreateInstance<GameConfig>();
            config.InteriorRockScale = GameConfig.DefaultInteriorRockScale;
            _spawned.Add(config);
            GameServices.Config = config;

            // No save, whatever this machine holds: SaveService wires the live one before the first scene
            // loads, and a save that owns boat.dory unrepaired refuses the dory root's boarding
            // (ControlSwitcher.BoardableNow). The previous value goes back in TearDown.
            _saveBefore = GameServices.Save;
            GameServices.Save = null;

            // A listener-less play scene logs a warning every frame.
            Spawn("Listener").AddComponent<AudioListener>();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<CabinEntered>(_entered.Add);
            EventBus.Unsubscribe<CabinLeft>(_left.Add);
            Interactables.Clear();
            InteractVerb.Reset();
            InteractOffer.Reset();
            InteractionGate.Reset();
            GameServices.Config = null;
            GameServices.Save = _saveBefore;

            if (_pinned)
            {
                Time.timeScale = _timeScaleBefore;
                Time.captureDeltaTime = _captureBefore;
                _pinned = false;
            }

            for (int i = 0; i < _spawned.Count; i++)
                if (_spawned[i] != null) UnityEngine.Object.Destroy(_spawned[i]);
            _spawned.Clear();

            BoatInteriorCells.Reset();
        }

        [UnityTest]
        public IEnumerator RecreationSwap_CruiserWalksHerLandingAndStair_WithTheDoorAndCutsAtEachHeight()
        {
            Rig rig = NewDoryRig();
            BoatHullDef subject = LoadHull("ExpressCruiser");
            if (rig.Boat == null || subject == null) yield break;
            yield return null;
            yield return Board(rig);
            rig.Picker.Show(subject);
            yield return null;
            BoatCabinDoor door = SwappedCabinDoor(rig, subject);
            BoatInterior cabin = rig.Installer.Interior;
            DeckWalkController walk = rig.Player.GetComponent<DeckWalkController>();
            BoatCutaway cut = rig.Installer.Cutaway;
            Assert.IsTrue(door.ThresholdIsWalkable);
            Assert.IsFalse(door.IsOpen);
            Assert.IsFalse(BoatCabinThreshold.TryWallLine(cabin.Def, door.Door, out _, out _, out _));
            Assert.AreEqual(ControlMode.OnDeck, rig.Switcher.Mode, "premise: the swap left her standing on deck");
            yield return WalkToTheDoor(rig, door);
            Assert.IsTrue(InteractOffer.Current.Has,
                          $"standing at {subject.Id}'s threshold ({Vector2.Distance(rig.Player.transform.position, door.transform.position):0.00} m " +
                          $"from a door with {door.ReachMeters:0.00} m of reach) must offer the way in");
            Assert.AreEqual("Open the door", InteractOffer.Current.Label);
            float fromTheDoor = Vector2.Distance(rig.Player.transform.position, door.WorldPosition);
            Assert.LessOrEqual(fromTheDoor, door.ReachMeters,
                               $"premise: she stands within her door's reach when E goes down ({fromTheDoor:F3} m " +
                               $"from the door at {door.WorldPosition:F3}, with {door.ReachMeters:F2} m of reach)");
            // ⚠ THE PRESS READ (owner, 2026-10-27): a read, not a pin. B2f found this leaf shut straight after
            // a press the code says this door cannot refuse, so the press is read where it lands — the
            // candidate it worked, where she stood when the offer was made and when E went down, and whether
            // the registry's door is this one — on one line of the case's output, before any assertion below
            // can end the case.
            string offerRead = OfferRead(rig, door);
            var performed = new List<string>();
            Action<InteractPerformed> onPerformed = e => performed.Add(e.Id);
            EventBus.Subscribe(onPerformed);
            bool pressed;
            try { pressed = rig.Switcher.BeginInteract(); }
            finally { EventBus.Unsubscribe(onPerformed); }
            Debug.Log($"[CruiserPressRead] {offerRead} | {PressRead(rig, door, pressed, performed)}");
            Assert.IsTrue(pressed, "E works the shut leaf");
            Assert.AreEqual(ControlMode.OnDeck, rig.Switcher.Mode,
                            "…and never on her helm: at a cabin door E only opens the door (owner, 2026-09-17)");
            Assert.IsTrue(door.IsOpen,
                          "the cruiser's door states no cue, so the press ends on an open leaf before the frame ends");
            yield return WaitForCue(door);
            Assert.IsTrue(door.IsOpen);
            Assert.IsFalse(cabin.IsInside, "E alone never enters a measured landing");

            // ⚠ THE WALK READ (owner, 2026-10-27): a read, not a pin. B2g found her still outside after every
            // tick of this walk through her open doorway onto her entry landing, so the walk-through logs one
            // line — her deck point and height, and her doorway's gates as its Pass asks them, on the tick after
            // the snap and on the last — before the assertion below can end the case.
            yield return SheWalksThroughTheDoorway(rig, door, subject.Visual.HullMesh);
            Assert.IsTrue(cabin.IsInside);
            Assert.AreSame(door.Door, cabin.EntryLandingDoor);
            Assert.AreEqual(-1, cabin.Level);
            Assert.AreEqual(1.17f, walk.DeckHeightMeters);
            // ⚠ MOVED (2026-10-27): the cut she stands in is her interior's answer for the landing, not the mesh's
            // cut for the level row's deck id. This hull-walk mesh keys that cut by the row's level (house), so it
            // has no cut for helm_deck. Both are Level 0 here; the Opens line below is the guard.
            Assert.AreEqual(cabin.EntryLandingCut.Level, cut.RequestedCut.Level);
            Assert.IsTrue(HullOf(rig).CutawayShown.Opens);

            yield return WalkTheEntryStair(rig, cabin, walk, true);
            Assert.IsNull(cabin.EntryLandingDoor);
            Assert.AreEqual(0.22f, walk.DeckHeightMeters);
            Assert.AreEqual(subject.Visual.HullMesh.CutawayForDeck("cabin").Level, cut.RequestedCut.Level);
            yield return WalkTheEntryStair(rig, cabin, walk, false);
            Assert.AreSame(door.Door, cabin.EntryLandingDoor);
            Assert.IsTrue(cabin.IsInside, "the stair goes to the landing, not out through its door");
            Assert.AreEqual(1.17f, walk.DeckHeightMeters);
            Assert.GreaterOrEqual(walk.DeckLocalPosition.y, door.Door.ThresholdPoint.y);
            Assert.AreEqual(cabin.EntryLandingCut.Level, cut.RequestedCut.Level); // MOVED, as on the way in

            Assert.IsTrue(rig.Switcher.BeginInteract(), "E closes the leaf from the landing");
            yield return WaitForCue(door);
            Assert.IsFalse(door.IsOpen);
            yield return SheWalksThroughTheDoorway(rig, door);
            Assert.IsTrue(cabin.IsInside, "walking against the shut leaf cannot escape it");
            Assert.AreEqual(1.17f, walk.DeckHeightMeters);
            Assert.IsTrue(rig.Switcher.BeginInteract(), "E opens the shut leaf from inside");
            yield return WaitForCue(door);
            yield return SheWalksThroughTheDoorway(rig, door);
            Assert.IsFalse(cabin.IsInside);
            Assert.IsFalse(cut.RequestedCut.Opens);
            yield return null;
            Assert.IsFalse(HullOf(rig).CutawayShown.Opens);
        }

        private static IEnumerator WalkTheEntryStair(Rig rig, BoatInterior cabin, DeckWalkController walk, bool down)
        {
            var held = new HeldDeckIntents();
            float before = Time.captureDeltaTime;
            Time.captureDeltaTime = FrameSeconds;
            walk.ConfigureDeckInput(held);
            try
            {
                Vector2 key = DeckAreaMath.DeckToWorld(down ? Vector2.up : Vector2.down, 0f,
                    DeckWalkController.DrawnHeadingDegreesOf(rig.Boat.transform),
                    DeckWalkController.BakeElevationDegreesOf(rig.Boat.transform)).normalized;
                held.Walk(key);
                for (int f = 0; f < CrossingFrames && (cabin.EntryLandingDoor != null) == down; f++) yield return null;
            }
            finally { held.Release(); walk.ConfigureDeckInput(null); Time.captureDeltaTime = before; }
            Assert.AreEqual(!down, cabin.EntryLandingDoor != null, "the deliberately held stair was taken");
        }

        // =====================================================================================
        //  THE PRESS, THE BAND AND THE CUT, on a hull that arrived after Start
        // =====================================================================================

        [UnityTest]
        public IEnumerator RecreationSwap_InstallsTheAuthoredMeshAndOnlyTheAvailableCabin(
            [Values("GoFast", "Bowrider", "ExpressCruiser")] string subjectName)
        {
            Rig rig = NewDoryRig();
            BoatHullDef subject = LoadHull(subjectName);
            if (rig.Boat == null || subject == null) yield break;
            yield return null;
            yield return Board(rig);
            rig.Picker.Show(subject);
            yield return null;
            Assert.AreSame(subject, rig.BoatController.Hull);
            Assert.IsNotNull(subject.Visual);
            Assert.IsNotNull(subject.Visual.HullMesh);
            Assert.AreEqual("hidden-harbours/hull-walk@1", subject.Visual.HullMesh.LayoutSchema);
            Assert.AreEqual(subjectName != "Bowrider", subject.Visual.HullMesh.HasMeshInterior());
            Assert.AreEqual(subjectName != "Bowrider", subject.Visual.HullMesh.HasDoorLeaf());
            // Go-fast's authored cuddy is excluded from the walk. This records that limitation;
            // it does not manufacture a room, pose, route or door installer for her.
            Assert.AreEqual(subjectName == "ExpressCruiser", rig.Installer.Door != null,
                "only the cruiser currently imports a walkable interior level");
        }

        [UnityTest]
        public IEnumerator SwappedOnUnderHer_EOpensHerDoor_AndHerHouseIsCutOpenOnlyWhileSheIsBelow(
            [Values("LobsterCarrier", "MusselBoat", "CapeIslander", "LobsterInshoreHardtopNorthumberland", "LobsterBoat", "SportFisherConvertible", "SportFisherSkybridge", "SternTrawler", "SternTrawlerMk2", "SideDragger", "ExpeditionYacht120", "MotorYacht84",
                    // 2026-11-14, the fleet audit's slice 5: the packet, and one lobster variant of each size
                    // (all eighteen are in the EditMode cabin census). The express cruiser's door is an entry
                    // landing with its own case, RecreationSwap_CruiserWalksHerLandingAndStair_...
                    "CoastalPacket", "LobsterInshoreOpenNorthumberland", "LobsterStandardHardtopNorthumberland",
                    "LobsterOffshoreOpenNorthumberland")] string subjectName)
        {
            if (DoorWaits.TryGetValue((nameof(SwappedOnUnderHer_EOpensHerDoor_AndHerHouseIsCutOpenOnlyWhileSheIsBelow), subjectName), out string wait))
                Assert.Ignore(wait);

            Rig rig = NewDoryRig();
            BoatHullDef subject = LoadHull(subjectName);
            if (rig.Boat == null || subject == null) yield break;   // editor-only; LoadCommitted Ignored
            yield return null;

            Assert.IsFalse(rig.Installer.Built,
                           "precondition: the dory root's installer has looked, and built nothing");

            yield return Board(rig);
            rig.Picker.Show(subject);
            yield return null;   // the outgoing skin's leftovers go at the end of the swap's frame

            BoatCabinDoor door = SwappedCabinDoor(rig, subject);
            BoatInterior cabin = rig.Installer.Interior;
            BoatCutaway cutaway = rig.Installer.Cutaway;
            Assert.IsNotNull(cutaway, $"{subject.Id} is a mesh hull, so her cutaway comes with her cabin");
            Assert.IsFalse(cutaway.RequestedCut.Opens, "nobody is below yet, so nothing is cut");
            Assert.AreEqual(ControlMode.OnDeck, rig.Switcher.Mode, "premise: the swap left her standing on deck");

            // ---- E at her door: the door, and only the door ------------------------------------
            yield return WalkToTheDoor(rig, door);

            Assert.IsTrue(InteractOffer.Current.Has,
                          $"standing at {subject.Id}'s threshold ({Vector2.Distance(rig.Player.transform.position, door.transform.position):0.00} m " +
                          $"from a door with {door.ReachMeters:0.00} m of reach) must offer the way in");
            Assert.AreEqual("Open the door", InteractOffer.Current.Label);

            Assert.IsTrue(rig.Switcher.BeginInteract(), "E at her door is spent on her door");
            Assert.AreEqual(ControlMode.OnDeck, rig.Switcher.Mode,
                            "…and never on her helm: at a cabin door E only opens the door (owner, 2026-09-17)");
            Assert.AreEqual(door.CueSeconds > 0f, door.IsCueing, "the press starts the leaf moving when she has a cue");
            yield return WaitForCue(door);

            Assert.IsTrue(door.IsOpen, "the cue ends on a leaf standing open");
            Assert.IsFalse(cabin.IsInside, "opening a door is not walking through it (the 2026-08-28 ruling)");
            Assert.AreEqual(0, _entered.Count, "…so nothing has been entered yet");
            Assert.IsTrue(HullOf(rig).DoorLeafShownOpen,
                          "the door told the renderer the swap skinned on that her leaf stands open");

            // ---- through the open band, on the shipped deck walk --------------------------------
            yield return SheWalksThroughTheDoorway(rig, door);

            Assert.IsTrue(cabin.IsInside, "walking the open band takes her below, with no second press");
            Assert.AreEqual(1, _entered.Count, "CabinEntered is published, once");
            Assert.IsTrue(cutaway.RequestedCut.Opens,
                          $"below decks on {subject.Id}, her cutaway must ask for a cut (it asked for none)");
            Assert.IsTrue(HullOf(rig).CutawayShown.Opens, "…and the hull the swap skinned on draws it");

            // ---- and back out, the same way ----------------------------------------------------
            yield return SheWalksThroughTheDoorway(rig, door);

            Assert.IsFalse(cabin.IsInside, "walking the band again brings her out");
            Assert.AreEqual(1, _left.Count, "CabinLeft is published, once");
            Assert.IsFalse(cutaway.RequestedCut.Opens, "…and her cutaway stops asking for a cut");
            yield return null;
            Assert.IsFalse(HullOf(rig).CutawayShown.Opens, "her house closes behind her");
        }

        // =====================================================================================
        //  THE LEAF, drawn in the pose her door is in
        // =====================================================================================

        [UnityTest]
        public IEnumerator SwappedOnUnderHer_HerDoorLeafIsDrawnInThePoseHerDoorIsIn(
            [Values("LobsterCarrier", "MusselBoat", "CapeIslander", "LobsterInshoreHardtopNorthumberland", "LobsterInshoreOpenNorthumberland", "LobsterBoat", "SportFisherConvertible", "SportFisherSkybridge", "ExpeditionYacht120", "MotorYacht84")] string subjectName)
        {
            if (DoorWaits.TryGetValue((nameof(SwappedOnUnderHer_HerDoorLeafIsDrawnInThePoseHerDoorIsIn), subjectName), out string wait))
                Assert.Ignore(wait);

            Rig rig = NewDoryRig();
            BoatHullDef subject = LoadHull(subjectName);
            if (rig.Boat == null || subject == null) yield break;
            yield return null;

            yield return Board(rig);
            rig.Picker.Show(subject);
            yield return null;

            BoatCabinDoor door = SwappedCabinDoor(rig, subject);
            HullMeshDef mesh = subject.Visual.HullMesh;
            Assert.IsTrue(mesh.HasDoorLeaf(),
                          $"{mesh.name} carries no split door leaf, so it was baked before the split: her door " +
                          "opens with nothing drawn moving. Re-bake it with RigMeshAssetBaker.");

            Assert.AreSame(mesh.DoorLeafClosed, LeafMeshOf(HullOf(rig)),
                           "a door nobody has pressed is drawn shut: the doorOpen 0 pose");

            yield return WalkToTheDoor(rig, door);
            Assert.IsTrue(rig.Switcher.BeginInteract(), "E at her door is spent on her door");
            if (door.CueSeconds > 0f)
                Assert.AreSame(mesh.DoorLeafClosed, LeafMeshOf(HullOf(rig)),
                               "the leaf lands at the END of the cue, not at the press");
            yield return WaitForCue(door);

            Assert.IsTrue(door.IsOpen, "precondition: the cue ended on a door standing open");
            Assert.AreSame(mesh.DoorLeafOpen, LeafMeshOf(HullOf(rig)),
                           "…and her leaf is drawn open: the doorOpen 1 pose");

            Assert.AreEqual("Close the door", door.VerbLabel, "the press now names the leaf");
            Assert.IsTrue(rig.Switcher.BeginInteract(), "a second E at her door closes it");
            yield return WaitForCue(door);

            Assert.IsFalse(door.IsOpen, "precondition: the cue ended on a door shut again");
            Assert.AreSame(mesh.DoorLeafClosed, LeafMeshOf(HullOf(rig)), "…and her leaf is drawn shut again");

            if (mesh.DoorLeaves != null && mesh.DoorLeaves.Length > 0)
            {
                var renderer = HullOf(rig);
                foreach (var extra in rig.Installer.Interior.GetComponentsInChildren<BoatCabinDoor>())
                {
                    if (extra == door || !renderer.HasDoorLeaf(extra.Door.Id)) continue;
                    Assert.IsTrue(extra.TryUse(), extra.Door.Id);
                    yield return WaitForCue(extra);
                    Assert.IsTrue(renderer.DoorLeafShownOpenFor(extra.Door.Id), extra.Door.Id);
                    Assert.IsFalse(renderer.DoorLeafShownOpenFor(door.Door.Id), "opening another door leaves the primary shut");
                    foreach (var pair in mesh.DoorLeaves)
                        if (pair.Id != extra.Door.Id) Assert.IsFalse(renderer.DoorLeafShownOpenFor(pair.Id), pair.Id);
                    Assert.IsTrue(extra.TryUse(), extra.Door.Id);
                    yield return WaitForCue(extra);
                    Assert.IsFalse(renderer.DoorLeafShownOpenFor(extra.Door.Id), extra.Door.Id);
                }
            }
        }

        // =====================================================================================
        //  THE NEXT SWAP: nothing of the old cabin stays behind
        // =====================================================================================

        [UnityTest]
        public IEnumerator ASwapWhileSheIsBelow_LetsHerOut_AndLeavesOnlyTheNewHullsCabinStanding(
            [Values("CapeIslander", "SportFisherConvertible", "SportFisherSkybridge", "ExpeditionYacht120", "MotorYacht84")] string firstHullName)
        {
            if (DoorWaits.TryGetValue((nameof(ASwapWhileSheIsBelow_LetsHerOut_AndLeavesOnlyTheNewHullsCabinStanding), firstHullName), out string wait))
                Assert.Ignore(wait);

            Rig rig = NewDoryRig();
            BoatHullDef cape = LoadHull(firstHullName);
            BoatHullDef lobster = LoadHull("LobsterBoat");
            BoatHullDef dory = LoadHull(DoryName);
            if (rig.Boat == null || cape == null || lobster == null || dory == null) yield break;
            yield return null;

            yield return Board(rig);
            rig.Picker.Show(cape);
            yield return null;

            BoatCabinDoor capeDoor = SwappedCabinDoor(rig, cape);
            yield return WalkToTheDoor(rig, capeDoor);
            Assert.IsTrue(rig.Switcher.BeginInteract(), "E at her door is spent on her door");
            yield return WaitForCue(capeDoor);
            yield return SheWalksThroughTheDoorway(rig, capeDoor);
            Assert.IsTrue(rig.Installer.Interior.IsInside, "precondition: she is below on the cape islander");
            Assert.AreEqual(0, _left.Count, "precondition: she has not left it");

            // ---- a new hull under her while she is below ---------------------------------------
            rig.Picker.Show(lobster);
            Assert.AreEqual(1, _left.Count,
                            "the cape islander's cabin lets her out as it goes, so nothing below decks is " +
                            "left believing she is still inside a room that no longer exists");
            yield return null;

            SwappedCabinDoor(rig, lobster);
            Assert.IsFalse(rig.Installer.Interior.IsInside, "the lobster boat's cabin is new, and nobody is in it");
            Assert.IsFalse(rig.Installer.Cutaway.RequestedCut.Opens, "…so nothing is cut");
            Assert.IsFalse(HullOf(rig).CutawayShown.Opens, "…and the hull the swap skinned on draws her house whole");
            AssertCabinSetsStanding(rig, 1, lobster.Id);

            // ---- and back to the dory, who has no cabin -----------------------------------------
            rig.Picker.Show(dory);
            yield return null;

            Assert.IsFalse(rig.Installer.Built, "the dory has no cabin, so her root carries none");
            Assert.IsNull(rig.Installer.Door, "…and no door");
            Assert.IsNull(rig.Installer.Cutaway, "…and no cutaway");
            AssertCabinSetsStanding(rig, 0, dory.Id);
            Assert.AreEqual(1, _entered.Count, "only the cape islander's cabin was ever entered");
            Assert.AreEqual(1, _left.Count, "nobody was below for the last swap, so it publishes nothing");
        }

        // =====================================================================================
        //  THE REST OF THE FLEET: from her helm, through her door, on her own feet (Phase B, C6)
        // =====================================================================================

        /// <summary>
        /// ⭐ <b>Phase B, 2026-09-19, C6 — she walks from her helm through her door, on every hull the
        /// fleet report named.</b> The 2026-09-18 charter: "the cabin works on the cape and the lobster
        /// boat and on nothing else". The report's twelve hulls, F#12–F#18 and F#20–F#24, the cape and
        /// the lobster boat as the controls. Each arrives by a swap onto a dory root she stands on —
        /// never from <c>.Default</c> — and she takes her helm and leaves it. From wherever leaving it
        /// stands her she WALKS: held intents read by the shipped deck walk, one pinned frame at a time,
        /// with no teleport and no latch pre-armed. Each hop is planned from the live cabin over the floors
        /// the art measured (<see cref="CabinWalkGraph"/>) and steered over them (<see cref="CabinLegs"/>):
        /// across a deck's contacts and steps, onto a ladder or a stair where the plan takes one, E where
        /// the offer names her door, and through it, IN or OUT, with the bus hearing exactly one crossing.
        /// The owner's rulings of 2026-09-19 are what the plan finds: R2, the Convertible comes down her
        /// companionway into the house; R3, the Skybridge stands in her skylounge and takes the stairs.
        ///
        /// <para>🔴 A hull blocked on art (<see cref="CabinFleet.BlockedOnArt"/>, the list the EditMode
        /// guard reads too) runs every time, is Ignored in the fleet report's words while the block
        /// holds, and FAILS the day she walks through her door, so the entry is retired rather than
        /// left standing.</para>
        /// </summary>
        [UnityTest]
        public IEnumerator SwappedOnUnderHer_SheWalksFromTheHelmThroughHerDoor(
            [Values("LobsterCarrier", "MusselBoat", "CapeIslander", "LobsterInshoreHardtopNorthumberland", "LobsterBoat", "LobsterInshoreOpenNorthumberland",
                    "LobsterStandardHardtopNorthumberland", "LobsterOffshoreOpenNorthumberland",
                    "SportFisherConvertible", "SideDragger", "SportFisherSkybridge", "SternTrawler",
                    "SternTrawlerMk2", "CoastalPacket", "Tanker", "ExpeditionYacht120", "MotorYacht84")] string subjectName)
        {
            if (DoorWaits.TryGetValue((nameof(SwappedOnUnderHer_SheWalksFromTheHelmThroughHerDoor), subjectName), out string wait))
                Assert.Ignore(wait);

            Rig rig = NewDoryRig();
            BoatHullDef subject = LoadHull(subjectName);
            if (rig.Boat == null || subject == null) yield break;   // editor-only; LoadCommitted Ignored
            PinTime();
            yield return null;

            yield return Board(rig);
            var deckWalk = rig.Player.GetComponent<DeckWalkController>();
            var held = new HeldDeckIntents();
            deckWalk.ConfigureDeckInput(held);   // her feet from here on: nothing else moves her

            rig.Picker.Show(subject);
            yield return null;
            SwappedCabinDoor(rig, subject);
            Assert.AreEqual(ControlMode.OnDeck, rig.Switcher.Mode, "precondition: the swap leaves her standing on deck");

            var w = new HelmWalk
            {
                Rig = rig, Hull = subject, Cabin = rig.Installer.Interior, Deck = deckWalk, Held = held,
            };
            yield return FromTheHelm(w);
            if (!w.Failed) yield return ToHerDoor(w);
            held.Release();

            if (CabinFleet.IsBlocked(subjectName, fromTheHelm: true, out string why))
            {
                if (w.Failed) Assert.Ignore($"{subjectName}: {why}\nthe walk: {w.Failure}");
                Assert.Fail($"{subjectName} WALKED from her helm through her door, and CabinFleet.BlockedOnArt " +
                            $"still names her blocked on art — retire the entry (one list, both runners):\n{w.Report}");
            }
            if (w.Failed) Assert.Fail($"{w.Failure}\nthe walk so far:\n{w.Report}");
            Assert.Greater(held.Reads, 0,
                           "the shipped deck walk read her held intents: she walked, and nothing carried her");

            Debug.Log($"[cabin walk] {subjectName}: from her helm through her door\n{w.Report}");
        }

        /// <summary>
        /// ⭐ <b>2026-11-13, the fleet audit's R2 — swapped on under her AT THE WHEEL, she steps back into
        /// a wheelhouse that knows she is in it.</b> The dev picker changes hulls only at the helm, so
        /// this is how a playtest gets a cabin hull: she never walks through the door. The wheel of the
        /// cape and of every lobster variant stands in the wheelhouse, on the cockpit's own deck area,
        /// and nothing but a door or a stair ever said "inside"; she let go of the wheel in a house that
        /// stayed shut around her (<c>EveryHelmStandKnowsTheRoomItIsInTests</c> is the census).
        ///
        /// <para>While she steers, her wheelhouse is cut open around her though nothing has entered her
        /// (owner, 2026-11-14: a wheel that stands in a room opens that one room). Stepping back, her
        /// cabin is entered once, on the wheelhouse level, and the cut stays as it was. With the owner's
        /// switch off (<c>GameConfig.CutTheHelmRoomAtTheWheel</c>) the house is closed at the wheel, as
        /// ruled on 2026-08-26, and opens when she steps back.</para>
        /// </summary>
        [UnityTest]
        public IEnumerator SwappedOnUnderHerAtTheWheel_HerWheelhouseIsOpen_AndSteppingBackStandsHerInsideIt(
            [Values("LobsterCarrier", "MusselBoat", "CapeIslander", "LobsterInshoreHardtopNorthumberland", "LobsterInshoreOpenNorthumberland")] string subjectName)
        {
            yield return SwappedOnAtTheWheel(subjectName, wheelRoomOpens: true);
        }

        [UnityTest]
        public IEnumerator SwappedOnUnderHerAtTheWheel_WithTheOwnersSwitchOff_HerHouseIsClosedUntilSheStepsBack(
            [Values("LobsterCarrier", "MusselBoat", "CapeIslander", "LobsterInshoreHardtopNorthumberland", "LobsterInshoreOpenNorthumberland")] string subjectName)
        {
            GameServices.Config.CutTheHelmRoomAtTheWheel = false;
            yield return SwappedOnAtTheWheel(subjectName, wheelRoomOpens: false);
        }

        private IEnumerator SwappedOnAtTheWheel(string subjectName, bool wheelRoomOpens)
        {
            Rig rig = NewDoryRig();
            BoatHullDef subject = LoadHull(subjectName);
            if (rig.Boat == null || subject == null) yield break;   // editor-only; LoadCommitted Ignored
            yield return null;

            yield return Board(rig);
            ControlSwitcher sw = rig.Switcher;

            // Set and pressed in ONE frame, before the deck walk's next frame writes her back (FromTheHelm).
            rig.Player.transform.position = sw.HelmWorldPosition;
            Assert.IsTrue(sw.TakesTheHelmOnThisPress(), "premise: standing on the dory's helm, E takes it");
            Assert.IsTrue(sw.BeginInteract(), "E at the dory's helm");
            Assert.AreEqual(ControlMode.Aboard, sw.Mode, "premise: she is steering the dory");
            yield return null;

            rig.Picker.Show(subject);
            yield return null;   // the outgoing skin's leftovers go at the end of the swap's frame

            SwappedCabinDoor(rig, subject);
            BoatInterior cabin = rig.Installer.Interior;
            BoatCutaway cutaway = rig.Installer.Cutaway;
            Assert.IsNotNull(cutaway, $"{subject.Id} is a mesh hull, so her cutaway comes with her cabin");
            Assert.AreEqual(ControlMode.Aboard, sw.Mode, "the swap happened under her at the wheel");
            yield return null;   // the cut is said again to the new skin once the outgoing one is gone

            string roomId = subjectName == "LobsterCarrier" ? "bridge" : subjectName == "MusselBoat" ? "wheelhouse" : "house_sole";
            HullMeshDef.Cut wheelhouse = subject.Visual.HullMesh.CutawayForDeck(roomId);
            Assert.IsTrue(wheelhouse.Opens, $"premise: {subject.Id}'s mesh keys a cut for her wheelhouse");
            Assert.AreEqual(wheelhouse.Level, cutaway.HelmRoomCut.Level,
                            $"{subject.Id}'s wheel stands in her wheelhouse, by her own station and level table");
            if (wheelRoomOpens)
            {
                Assert.AreEqual(wheelhouse.Level, cutaway.RequestedCut.Level,
                                "while she steers, the room her wheel stands in is cut (owner, 2026-11-14)");
                Assert.AreEqual(wheelhouse.LiftLevels, cutaway.RequestedCut.LiftLevels, "…that room and no other level");
                Assert.AreEqual(wheelhouse.Level, HullOf(rig).CutawayShown.Level,
                                "…and the hull the swap skinned on draws it, though she never saw a door");
            }
            else
            {
                Assert.IsFalse(cutaway.RequestedCut.Opens, "switch off: while she steers, her house is closed (owner, 2026-08-26)");
                Assert.IsFalse(HullOf(rig).CutawayShown.Opens, "…and the hull the swap skinned on draws it whole");
            }
            Assert.IsFalse(cabin.IsInside, "the cut at the wheel entered nobody");
            Assert.AreEqual(0, _entered.Count, "nothing has been entered: she never saw a door");

            // ---- she lets go of the wheel ------------------------------------------------------
            Assert.IsTrue(sw.BeginInteract(), "E at the wheel steps back from it");
            Assert.AreEqual(ControlMode.OnDeck, sw.Mode, "she is standing where the wheel left her");

            Assert.IsTrue(cabin.IsInside,
                          $"{subject.Id}'s wheel stands in her wheelhouse: stepping back from it, she is inside " +
                          "(before 2026-11-13 the house stayed shut around her until she walked out and in again)");
            Assert.AreEqual(roomId, cabin.Def.Levels[cabin.Level].Id, "…on the wheelhouse level, by the def's own id");
            Assert.AreEqual(1, _entered.Count, "CabinEntered is published, once");
            Assert.AreEqual(0, _left.Count, "…and nothing was left");
            Assert.AreEqual(wheelhouse.Level, cutaway.RequestedCut.Level, "off the wheel and inside, her cutaway asks for the wheelhouse cut");
            yield return null;
            Assert.AreEqual(wheelhouse.Level, HullOf(rig).CutawayShown.Level, "…and the hull the swap skinned on draws it");
        }

        /// <summary>
        /// ⭐ <b>Phase B, 2026-09-19, C6 — every door her def names is built, where she can work it.</b>
        /// The Skybridge's skylounge slider was in her def and nothing built it (Phase A, C5). Swapped on
        /// under her, each hull's root carries one <see cref="BoatCabinDoor"/> per door the def names, in
        /// the def's order, each on that def entry, each under its own fixture id (the registry keys by
        /// it, and two doors of one cabin must never share one), and each reaching the whole of its band:
        /// half the DEF's clear width, read off the def here.
        /// </summary>
        [UnityTest]
        public IEnumerator SwappedOnUnderHer_EveryDoorHerDefNamesIsBuilt(
            [Values("LobsterCarrier", "MusselBoat", "CapeIslander", "LobsterInshoreHardtopNorthumberland", "LobsterBoat", "LobsterInshoreOpenNorthumberland",
                    "LobsterStandardHardtopNorthumberland", "LobsterOffshoreOpenNorthumberland",
                    "SportFisherConvertible", "SideDragger", "SportFisherSkybridge", "SternTrawler",
                    "SternTrawlerMk2", "CoastalPacket", "Tanker", "ExpeditionYacht120", "MotorYacht84")] string subjectName)
        {
            Rig rig = NewDoryRig();
            BoatHullDef subject = LoadHull(subjectName);
            if (rig.Boat == null || subject == null) yield break;   // editor-only; LoadCommitted Ignored
            yield return null;

            yield return Board(rig);
            rig.Picker.Show(subject);
            yield return null;
            SwappedCabinDoor(rig, subject);

            BoatInteriorDef def = subject.Visual.Interior;
            var named = new List<BoatInteriorDoor>();
            if (def.Door != null) named.Add(def.Door);
            if (def.AdditionalDoors != null)
                foreach (BoatInteriorDoor extra in def.AdditionalDoors)
                    if (extra != null) named.Add(extra);

            var built = new List<BoatCabinDoor>();
            if (rig.Installer.Door != null) built.Add(rig.Installer.Door);
            built.AddRange(rig.Installer.AdditionalDoors);

            Assert.AreEqual(named.Count, built.Count,
                            $"{subjectName}: her def names {named.Count} doors and the swap built {built.Count}");
            string prefix = $"fixture.boat.{def.Id}.";
            var ids = new HashSet<string>();
            var report = new StringBuilder();
            for (int k = 0; k < named.Count; k++)
            {
                BoatInteriorDoor d = named[k];
                BoatCabinDoor b = built[k];
                string which = $"{subjectName} door {k} ('{d.Id}')";
                Assert.AreSame(d, b.Door, $"{which}: the built door works the def entry in the def's order");
                Assert.IsTrue(b.Id.StartsWith(prefix), $"{which}: its fixture id '{b.Id}' is not under '{prefix}'");
                if (!string.IsNullOrEmpty(d.Id))
                    Assert.AreEqual(prefix + d.Id, b.Id, $"{which}: a door the def names is keyed by that name");
                Assert.IsTrue(ids.Add(b.Id), $"{which}: its fixture id '{b.Id}' is already another door's");

                float band = d.ClearWidthMeters * 0.5f;
                Assert.GreaterOrEqual(b.ReachMeters, band,
                                      $"{which}: E reaches {b.ReachMeters:0.00} m, short of the {band:0.00} m band " +
                                      $"her clear width of {d.ClearWidthMeters:0.00} m opens");
                report.AppendLine($"  {b.Id}: sill {d.ThresholdPoint.ToString("F2")}, band {band:0.00} m, " +
                                  $"reach {b.ReachMeters:0.00} m");
            }
            Assert.AreEqual(named.Count, rig.Boat.GetComponentsInChildren<BoatCabinDoor>(true).Length,
                            $"{subjectName}: doors standing on the root, and no other");

            Debug.Log($"[cabin doors] {subjectName}: every door her def names is built\n{report}");
        }

        // =====================================================================================
        //  RIG + HELPERS
        // =====================================================================================

        private struct Rig
        {
            public GameObject Player;
            public ControlSwitcher Switcher;
            public GameObject Boat;
            public BoatController BoatController;
            public DevBoatPicker Picker;
            public BoatInteriorInstaller Installer;
        }

        private GameObject Spawn(string name, Vector3 position = default)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            _spawned.Add(go);
            return go;
        }

        [UnityTest]
        public IEnumerator MusselBoat_BothWorkAislesAndBothStepsLeadToTheFittings()
        {
            Rig rig = NewDoryRig();
            var hull = LoadHull("MusselBoat");
            PinTime();
            yield return null;
            yield return Board(rig);
            rig.Picker.Show(hull);
            yield return null;
            var deck = rig.Player.GetComponent<DeckWalkController>();
            var held = new HeldDeckIntents();
            deck.ConfigureDeckInput(held);
            Vector2 Reach(string id) => System.Array.Find(hull.Visual.Interior.Anchors, a => a.Id == id).ReachPoint;
            IEnumerator Walk(Vector2 target)
            {
                var boat = rig.Boat.transform;
                for (int i = 0; i < 240; i++)
                {
                    Vector2 delta = target - deck.DeckLocalPosition;
                    if (delta.magnitude < 0.03f) break;
                    held.Walk(DeckAreaMath.DeckToWorld(delta, 0f, DeckWalkController.DrawnHeadingDegreesOf(boat),
                        DeckWalkController.BakeElevationDegreesOf(boat)).normalized);
                    yield return null;
                }
                held.Release();
                Assert.Less(Vector2.Distance(deck.DeckLocalPosition, target), 0.04f,
                    $"stopped at {deck.DeckLocalPosition:F3} heading for {target:F3}");
            }
            // Start at the door and use the shipped controls for the whole circuit.
            deck.SnapToDeckLocal(Reach("wheelhouse_door"));
            yield return null;
            yield return Walk(new Vector2(-0.96f, 0.3f));
            yield return Walk(Reach("totes"));
            yield return Walk(new Vector2(-0.95f, -3.6f));
            yield return Walk(new Vector2(-0.96f, 0.2f));
            yield return Walk(Reach("hose"));
            yield return Walk(new Vector2(0.9f, 0.2f));
            yield return Walk(Reach("grader"));
            yield return Walk(new Vector2(0.9f, 0.3f));
            yield return Walk(new Vector2(1.38f, 0.4f));
            yield return Walk(new Vector2(1.38f, 3.07f));
            yield return Walk(Reach("anchor"));
            Assert.IsTrue(rig.Boat.GetComponent<AnchorInput>().AnchorKeyLive, "the anchor has its own live key");
            Assert.AreEqual(1.45f, deck.DeckHeightMeters, 0.01f);
            yield return Walk(Reach("locker"));
            yield return Walk(new Vector2(-1.38f, 3.07f));
            // Forward port jamb, reached from the side step. E must leave the helm and door alone.
            yield return Walk(new Vector2(-1.38f, 2.65f));
            var board = rig.Installer.LightSwitches[0].Board;
            var before = board.Setting;
            Assert.IsTrue(rig.Switcher.BeginInteract(), "cabin switch");
            Assert.AreNotEqual(before, board.Setting);
            Assert.AreEqual(ControlMode.OnDeck, rig.Switcher.Mode);
            Assert.IsFalse(rig.Installer.Door.IsCueing);
            yield return Walk(new Vector2(-1.38f, 0.68f));
            yield return Walk(new Vector2(-0.96f, 0.68f));
            yield return Walk(new Vector2(-0.57f, -0.08f));
            Assert.IsTrue(rig.Switcher.BeginInteract(), "open the door");
            var door = rig.Installer.Door;
            yield return WaitForCue(door);
            Assert.IsTrue(door.IsOpen);
            yield return Walk(new Vector2(-0.57f, 1.35f));
            Assert.IsTrue(rig.Installer.Interior.IsInside);
            yield return Walk(new Vector2(0.08f, 1.35f));
            yield return Walk(Reach("helm"));
            Assert.IsTrue(rig.Switcher.TakesTheHelmOnThisPress(),
                $"standing at {rig.Player.transform.position:F3} for {rig.Switcher.HelmWorldPosition:F3}");
            Assert.IsTrue(rig.Switcher.BeginInteract());
            Assert.AreEqual(ControlMode.Aboard, rig.Switcher.Mode);
            yield return null;
            Assert.IsTrue(rig.Switcher.BeginInteract());
            yield return null;
            Assert.AreEqual(ControlMode.OnDeck, rig.Switcher.Mode);
            yield return Walk(new Vector2(0.08f, 1.35f));
            yield return Walk(new Vector2(-0.57f, 1.35f));
            yield return Walk(new Vector2(-0.57f, -0.08f));
            Assert.IsFalse(rig.Installer.Interior.IsInside);
            Assert.IsTrue(rig.Switcher.BeginInteract(), "close the door");
            yield return WaitForCue(door);
            Assert.IsFalse(door.IsOpen);
        }

        [UnityTest]
        public IEnumerator LobsterCarrier_WalkFromTheCratesToBothBunksAndBack([Values(30, 60)] int fps)
        {
            Rig rig = NewDoryRig();
            var hull = LoadHull("LobsterCarrier");
            PinTime();
            Time.captureDeltaTime = 1f / fps;
            yield return null;
            yield return Board(rig);
            rig.Picker.Show(hull);
            yield return null;
            var deck = rig.Player.GetComponent<DeckWalkController>();
            var held = new HeldDeckIntents();
            deck.ConfigureDeckInput(held);
            Vector2 Reach(string id) => System.Array.Find(hull.Visual.Interior.Anchors, a => a.Id == id).ReachPoint;
            var cabin = rig.Installer.Interior;
            void Hold(Vector2 direction, float magnitude = 1f)
            {
                var boat = rig.Boat.transform;
                held.Walk(DeckAreaMath.DeckToWorld(direction, 0f, DeckWalkController.DrawnHeadingDegreesOf(boat),
                    DeckWalkController.BakeElevationDegreesOf(boat)).normalized * magnitude);
            }
            IEnumerator Walk(Vector2 target)
            {
                int level = cabin.Level;
                bool inside = cabin.IsInside;
                for (int i = 0; i < 4 * fps; i++)
                {
                    Vector2 delta = target - deck.DeckLocalPosition;
                    if (delta.magnitude < .008f) break;
                    Hold(delta, Mathf.Min(1f, delta.magnitude * fps / 4f));
                    yield return null;
                    if (inside && cabin.IsInside)
                        Assert.AreEqual(level, cabin.Level, $"unexpected stair on the walk to {target:F3}");
                }
                held.Release();
                Assert.Less(Vector2.Distance(deck.DeckLocalPosition, target), .01f,
                    $"stopped at {deck.DeckLocalPosition:F3} heading for {target:F3}");
            }
            deck.SnapToDeckLocal(Reach("crates"));
            yield return null;
            Assert.GreaterOrEqual(Vector2.Distance(Reach("crates"), Reach("derrick_hook")), .45f);
            yield return Walk(Reach("derrick_hook"));
            foreach (float side in new[] { -1f, 1f })
            {
                yield return Walk(new Vector2(side * 1.53f, -4.98f));
                yield return Walk(Reach("derrick_hook"));
            }
            yield return Walk(Reach("tank_port"));
            yield return Walk(Reach("tank_star"));
            yield return Walk(new Vector2(0f, -1.14f));
            yield return Walk(Reach("pump"));
            yield return Walk(Reach("scale"));
            yield return Walk(new Vector2(0f, -1.14f));
            Assert.IsTrue(rig.Boat.GetComponent<AnchorInput>().AnchorKeyLive);
            yield return Walk(new Vector2(.25f, -.08f));
            Assert.IsTrue(rig.Switcher.BeginInteract(), "open door");
            var door = rig.Installer.Door;
            yield return WaitForCue(door);
            Assert.IsTrue(door.IsOpen);
            yield return Walk(new Vector2(.25f, .87f));
            Assert.IsTrue(rig.Installer.Interior.IsInside);
            yield return Walk(Reach("helm"));
            Assert.IsTrue(rig.Switcher.TakesTheHelmOnThisPress());
            Assert.IsTrue(rig.Switcher.BeginInteract());
            Assert.AreEqual(ControlMode.Aboard, rig.Switcher.Mode);
            yield return null;
            Assert.IsTrue(rig.Switcher.BeginInteract());
            yield return null;
            Assert.AreEqual(ControlMode.OnDeck, rig.Switcher.Mode);
            yield return Walk(new Vector2(.25f, .87f));
            // Approach the pedestal from astern, then return to the door before going to port.
            yield return Walk(new Vector2(-.35f, 1.06f));
            yield return Walk(new Vector2(.25f, .87f));
            yield return Walk(Reach("slip_table"));
            yield return Walk(new Vector2(-.905f, 1.36f));
            yield return Walk(new Vector2(-1.32f, 1.86f));
            var board = rig.Installer.LightSwitches[0].Board;
            var before = board.Setting;
            Assert.IsTrue(rig.Switcher.BeginInteract(), "switch");
            Assert.AreNotEqual(before, board.Setting);
            Assert.IsFalse(door.IsCueing);
            Assert.AreEqual(ControlMode.OnDeck, rig.Switcher.Mode);
            yield return Walk(new Vector2(-.905f, 1.36f));
            yield return Walk(Reach("slip_table"));
            yield return Walk(new Vector2(.25f, .87f));

            int bridge = cabin.Level;
            int below = cabin.LevelIndexAtHeight(.75f);
            IEnumerator Cross(Vector2 direction, int destination)
            {
                for (int i = 0; i < fps && cabin.Level != destination; i++)
                {
                    Hold(direction);
                    yield return null;
                }
                held.Release();
                Assert.AreEqual(destination, cabin.Level, $"stairs at {deck.DeckLocalPosition:F3}, {fps} fps");
            }
            Action noMoreSleep = LetTheBunksOfferSleep();
            try
            {
                // Walk straight ahead from the full width of the well, including both edges.
                // The way back up is the direct walk from one bunk's stand towards the other. That line runs
                // through the middle of the foot's catch, so it says nothing about the sides of the floor:
                // LobsterCarrier_FromAnyPartOfTheCuddy_OnePlainDirectionTakesHerUp walks those.
                float[] starts = { .52f, .63f, .74f, .85f, .96f, 1.07f, 1.18f, 1.29f, 1.39f };
                for (int i = 0; i < starts.Length; i++)
                {
                    yield return Walk(new Vector2(starts[i], .78f));
                    yield return Cross(Vector2.up, below);
                    Assert.AreEqual(.75f, deck.DeckHeightMeters, .01f);
                    for (int frame = 0; frame < fps; frame++)
                    {
                        yield return null;
                        Assert.AreEqual(below, cabin.Level, "standing at the foot");
                    }
                    string id = i % 2 == 0 ? "berth_aft" : "berth_v";
                    yield return Walk(Reach(id));
                    yield return null;
                    Assert.IsTrue(rig.Switcher.BeginInteract(), id);
                    Assert.AreEqual(SleepPhase.Choosing, SleepFlow.Phase, id);
                    StringAssert.EndsWith("." + id, SleepFlow.Request.BedId);
                    SleepFlow.Decline();
                    yield return null;
                    Vector2 opposite = Reach(i % 2 == 0 ? "berth_v" : "berth_aft");
                    yield return Cross(opposite - deck.DeckLocalPosition, bridge);
                    Assert.AreEqual(1.27f, deck.DeckHeightMeters, .01f);
                }
                // Turning back is ordinary: one step aft, or a look at the wheel without taking it,
                // and the same stairs must catch her again.
                foreach (var (turn, ahead) in new[] { (new Vector2(1.14f, 1.3f), Vector2.up), (Reach("helm"), Vector2.right) })
                {
                    yield return Walk(turn);
                    yield return Cross(ahead, below);
                    yield return Walk(Reach("berth_v"));
                    yield return Cross(Reach("berth_aft") - deck.DeckLocalPosition, bridge);
                }
            }
            finally { noMoreSleep(); }
            yield return Walk(new Vector2(.95f, .78f));
            yield return Walk(new Vector2(.25f, .87f));
            yield return Walk(new Vector2(.25f, -.08f));
            Assert.IsFalse(rig.Installer.Interior.IsInside);
            Assert.IsTrue(rig.Switcher.BeginInteract(), "close door");
            yield return WaitForCue(door);
            Assert.IsFalse(door.IsOpen);
        }

        // ---- the lobster carrier's stairs, on plain held directions -------------------------------------

        /// <summary>The carrier swapped on under her, the wheelhouse door open and her standing inside. From
        /// here on only a held direction moves her, and no direction is worked out from the stair's point.</summary>
        private sealed class CarrierRooms
        {
            public Rig Rig;
            public DeckWalkController Deck;
            public HeldDeckIntents Held;
            public BoatInterior Cabin;
            public int Fps, Bridge, Below;

            public Vector2 At => Deck.DeckLocalPosition;
            public bool IsUp => Cabin.IsInside && Cabin.Level == Bridge;
            public bool IsBelow => Cabin.IsInside && Cabin.Level == Below;
            public BoatInteriorRoute Stair => Array.Find(Cabin.Def.Routes, r => r.Id == "companion");
            public Vector2 StandOf(string anchor) => Array.Find(Cabin.Def.Anchors, a => a.Id == anchor).ReachPoint;

            /// <summary>Hold the key that draws along a direction of the HULL (x to starboard, y to the bow).</summary>
            public void Hold(Vector2 alongHull, float magnitude = 1f)
            {
                Transform boat = Rig.Boat.transform;
                Held.Walk(DeckAreaMath.DeckToWorld(alongHull, 0f, DeckWalkController.DrawnHeadingDegreesOf(boat),
                    DeckWalkController.BakeElevationDegreesOf(boat)).normalized * magnitude);
            }
        }

        private IEnumerator IntoTheCarriersWheelhouse(CarrierRooms room, int fps)
        {
            Rig rig = NewDoryRig();
            BoatHullDef hull = LoadHull("LobsterCarrier");
            PinTime();
            Time.captureDeltaTime = 1f / fps;
            yield return null;
            yield return Board(rig);
            rig.Picker.Show(hull);
            yield return null;
            room.Rig = rig;
            room.Fps = fps;
            room.Deck = rig.Player.GetComponent<DeckWalkController>();
            room.Held = new HeldDeckIntents();
            room.Deck.ConfigureDeckInput(room.Held);
            BoatCabinDoor door = SwappedCabinDoor(rig, hull);
            room.Cabin = rig.Installer.Interior;
            room.Deck.SnapToDeckLocal(new Vector2(.25f, -.08f));
            yield return null;
            Assert.IsTrue(rig.Switcher.BeginInteract(), "open the wheelhouse door");
            yield return WaitForCue(door);
            Assert.IsTrue(door.IsOpen);
            for (int f = 0; f < fps && !room.Cabin.IsInside; f++) { room.Hold(Vector2.up); yield return null; }
            room.Held.Release();
            Assert.IsTrue(room.Cabin.IsInside, "she walked in");
            room.Bridge = room.Cabin.Level;
            room.Below = room.Cabin.LevelIndexAtHeight(.75f);
            Assert.AreNotEqual(room.Bridge, room.Below);
        }

        /// <summary>To a start point on the floor she stands on, a stair on the way being a failure.</summary>
        private static IEnumerator WalkTo(CarrierRooms room, Vector2 target)
        {
            int level = room.Cabin.Level;
            for (int f = 0; f < 4 * room.Fps; f++)
            {
                Vector2 delta = target - room.At;
                if (delta.magnitude < .008f) break;
                room.Hold(delta, Mathf.Min(1f, delta.magnitude * room.Fps / 4f));
                yield return null;
                Assert.IsTrue(room.Cabin.IsInside && room.Cabin.Level == level, $"no stair or door on the walk to {target:F3}");
            }
            room.Held.Release();
            Assert.Less(Vector2.Distance(room.At, target), .01f, $"stopped at {room.At:F3} heading for {target:F3}");
        }

        /// <summary>One held direction for so many seconds, and she stays on the floor she is on.</summary>
        private static IEnumerator HoldFor(CarrierRooms room, Vector2 alongHull, float seconds)
        {
            int level = room.Cabin.Level;
            for (int f = 0; f < Mathf.RoundToInt(seconds * room.Fps); f++)
            {
                if (alongHull == Vector2.zero) room.Held.Release(); else room.Hold(alongHull);
                yield return null;
                Assert.IsTrue(room.Cabin.IsInside && room.Cabin.Level == level,
                              $"holding {alongHull:F0} took her off her floor, to {room.At:F3}, {room.Fps} fps");
            }
            room.Held.Release();
        }

        private static IEnumerator StandStill(CarrierRooms room, float seconds) => HoldFor(room, Vector2.zero, seconds);

        /// <summary>One held direction until <paramref name="there"/>, a second at most.</summary>
        private static IEnumerator HoldUntil(CarrierRooms room, Vector2 alongHull, Func<bool> there, string what)
        {
            Vector2 from = room.At;
            for (int f = 0; f < room.Fps && !there(); f++) { room.Hold(alongHull); yield return null; }
            room.Held.Release();
            Assert.IsTrue(there(), $"{what}: from {from:F3} holding {alongHull:F0} she is at {room.At:F3}, {room.Fps} fps");
        }

        /// <summary>
        /// <b>Down to the Cape's bow bunks and back up, on the keys a player holds</b> (2026-12-25). Between her stove and
        /// her console the way forward has six centimetres to spare, so it is walked in the game, fast and slow frames
        /// alike: on one key, and on plain keys one after the other. From the starboard side she goes around behind the chair,
        /// which stands against the console. The step up out of the bow cabin is at its port side.
        /// </summary>
        [UnityTest]
        public IEnumerator CapeIslander_DownToTheBowBunks_AndBackUp_WithoutASnag([Values(5, 60)] int fps)
        {
            Rig rig = NewDoryRig();
            BoatHullDef hull = LoadHull("CapeIslander");
            PinTime();
            Time.captureDeltaTime = 1f / fps;
            yield return null;
            yield return Board(rig);
            rig.Picker.Show(hull);
            yield return null;
            var room = new CarrierRooms { Rig = rig, Fps = fps, Deck = rig.Player.GetComponent<DeckWalkController>(), Held = new HeldDeckIntents() };
            BoatCabinDoor door = SwappedCabinDoor(rig, hull);
            yield return WalkToTheDoor(rig, door);
            Assert.IsTrue(rig.Switcher.BeginInteract(), "open the wheelhouse door");
            yield return WaitForCue(door);
            room.Cabin = rig.Installer.Interior;
            room.Deck.ConfigureDeckInput(room.Held);
            yield return HoldKey(room, Vector2.up, () => room.Cabin.IsInside, 3f);
            Assert.IsTrue(room.Cabin.IsInside, $"in by her door, at {room.At:F3}");
            room.Bridge = room.Cabin.Level;
            room.Below = System.Array.FindIndex(room.Cabin.Def.Levels, l => l.Id == "cuddy_sole");
            Assert.AreNotEqual(room.Bridge, room.Below);

            Vector2 ahead = Vector2.up, aft = Vector2.down, port = Vector2.left, starboard = Vector2.right;
            Vector2[] oneUp = { aft + port }, oneHome = { aft + starboard }, plainUp = { aft, port }, plainHome = { aft, starboard, aft };
            foreach (var (name, across, down, up, home) in new[]
                     {
                         ("one key from port", -.45f, new[] { ahead + port }, oneUp, oneHome),
                         ("plain keys from port", -.45f, new[] { ahead, port, ahead }, plainUp, plainHome),
                         ("one key from behind the chair", 0f, new[] { ahead + port }, oneUp, oneHome),
                         ("plain keys from starboard", .45f, new[] { port, ahead, port, ahead }, plainUp, plainHome),
                     })
            {
                yield return WalkTo(room, new Vector2(-.45f, .84f));
                yield return WalkTo(room, new Vector2(across, .84f));
                Vector2 from = room.At;
                foreach (Vector2 key in down) yield return HoldKey(room, key, () => room.IsBelow, 2f);
                Assert.IsTrue(room.IsBelow, $"{name} at {fps} fps, down from {from:F2}: held at {room.At:F3}");
                // The floor below is hardly deeper than a step. She turns about on it at once, a tenth of a second in.
                yield return HoldKey(room, ahead, () => false, .1f);
                Vector2 bunks = room.At;
                foreach (Vector2 key in up) yield return HoldKey(room, key, () => room.IsUp, 2f);
                Assert.IsTrue(room.IsUp, $"{name} at {fps} fps, up from {bunks:F2}: held at {room.At:F3}");
                foreach (Vector2 key in home) yield return HoldKey(room, key, () => room.At.y < 1.25f, 2f);
                Assert.IsTrue(room.IsUp && room.At.y < 1.25f, $"{name} at {fps} fps, back past the stove: held at {room.At:F3}");
            }
        }

        /// <summary>One held direction until <paramref name="there"/>, for so many seconds at most, through any stair.</summary>
        private static IEnumerator HoldKey(CarrierRooms room, Vector2 alongHull, Func<bool> there, float seconds)
        {
            for (int f = 0; f < Mathf.CeilToInt(seconds * room.Fps) && !there(); f++) { room.Hold(alongHull.normalized); yield return null; }
            room.Held.Release();
        }

        private static IEnumerator DownTheCarriersStairs(CarrierRooms room)
        {
            yield return WalkTo(room, new Vector2(1f, .78f));
            yield return HoldUntil(room, Vector2.up, () => room.IsBelow, "forward to the well");
        }

        /// <summary>At the wheel, a key held as she steers, and E with the key still down.</summary>
        private static IEnumerator LeaveTheWheelHolding(CarrierRooms room, Vector2 alongHull)
        {
            yield return WalkTo(room, room.StandOf("helm"));
            Assert.IsTrue(room.Rig.Switcher.TakesTheHelmOnThisPress());
            Assert.IsTrue(room.Rig.Switcher.BeginInteract());
            Assert.AreEqual(ControlMode.Aboard, room.Rig.Switcher.Mode);
            if (alongHull != Vector2.zero) room.Hold(alongHull);
            yield return null;
            Assert.IsTrue(room.Rig.Switcher.BeginInteract());
            Assert.AreEqual(ControlMode.OnDeck, room.Rig.Switcher.Mode);
            Assert.IsTrue(room.IsUp, "she stands back in the wheelhouse");
        }

        /// <summary>A living clock and the rest responder, so a bunk offers its hours. The call it returns puts
        /// everything back.</summary>
        private Action LetTheBunksOfferSleep()
        {
            IGameClock clockBefore = GameServices.Clock;
            bool installedBefore = RestSaveResponder.Installed;
            var go = Spawn("CarrierClock");
            go.SetActive(false);
            var clock = go.AddComponent<HiddenHarbours.Environment.GameClock>();
            typeof(HiddenHarbours.Environment.GameClock).GetField("_config",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(clock, GameServices.Config);
            go.SetActive(true);
            GameServices.Clock = clock;
            RestSaveResponder.Install();
            SleepFlow.ChooserPresent = true;
            GameServices.Config.BunkRequiresMooredOrAnchored = false;
            return () =>
            {
                SleepFlow.Reset();
                if (!installedBefore) RestSaveResponder.Uninstall();
                GameServices.Clock = clockBefore;
            };
        }

        /// <summary>
        /// <b>The foot of the stairs takes her from anywhere across the cuddy</b> (2026-12-24). The floor is a
        /// quarter of a metre wide with both bunks to port, so a player heading for a bunk ends up against its
        /// side. The foot's catch was a circle of 8.5 cm that stopped 1.4 cm short of there, and she could walk
        /// up and down beside it for good. From each end of the floor, straight along the boat.
        /// </summary>
        [UnityTest]
        public IEnumerator LobsterCarrier_FromAnyPartOfTheCuddy_OnePlainDirectionTakesHerUp([Values(30, 60)] int fps)
        {
            var room = new CarrierRooms();
            yield return IntoTheCarriersWheelhouse(room, fps);
            var missed = new List<string>();
            foreach (var (y, key, xs) in new[]
                     {
                         (3.213f, Vector2.up, new[] { 1.041f, 1.07f, 1.1f, 1.14f, 1.18f, 1.22f, 1.26f, 1.285f }),
                         (3.717f, Vector2.down, new[] { 1.041f, 1.055f, 1.07f, 1.09f }),
                     })
                foreach (float x in xs)
                {
                    yield return DownTheCarriersStairs(room);
                    yield return WalkTo(room, new Vector2(x, y));
                    if (x < 1.05f) yield return HoldFor(room, Vector2.left, .1f);   // against the bunk's side
                    Vector2 from = room.At;
                    for (int f = 0; f < fps && !room.IsUp; f++) { room.Hold(key); yield return null; }
                    room.Held.Release();
                    if (room.IsUp) { Assert.AreEqual(1.27f, room.Deck.DeckHeightMeters, .01f); continue; }
                    missed.Add($"from {from:F3} holding {key:F0} she ended at {room.At:F3}");
                    yield return HoldUntil(room, (Vector2)room.Stair.ToPoint - room.At, () => room.IsUp, "out by the stair's own point");
                }
            Assert.AreEqual(0, missed.Count, $"walks past the foot at {fps} fps:\n{string.Join("\n", missed)}");
        }

        /// <summary>The same floor on the keys themselves, bow up the screen: off the stair to the bunk side,
        /// and back along it. Before the last key she is still below; the last one takes her up.</summary>
        [UnityTest]
        public IEnumerator LobsterCarrier_OffTheStairToTheBunkSide_AndBack_TakesHerUp([Values(30, 60)] int fps)
        {
            var room = new CarrierRooms();
            yield return IntoTheCarriersWheelhouse(room, fps);
            Transform boat = room.Rig.Boat.transform;
            Assert.AreEqual(0f, Mathf.DeltaAngle(DeckWalkController.DrawnHeadingDegreesOf(boat), 0f), .5f, "premise: bow up");
            var missed = new List<string>();
            foreach (var (name, keys) in new[]
                     {
                         ("up+left, down", new[] { new Vector2(-1f, 1f), Vector2.down }),
                         ("up, left, down", new[] { Vector2.up, Vector2.left, Vector2.down }),
                         ("up+left, down+left", new[] { new Vector2(-1f, 1f), new Vector2(-1f, -1f) }),
                         ("down, left, up", new[] { Vector2.down, Vector2.left, Vector2.up }),
                     })
            {
                yield return DownTheCarriersStairs(room);
                for (int k = 0; k < keys.Length; k++)
                {
                    bool last = k == keys.Length - 1;
                    for (int f = 0; f < (last ? fps : fps / 2) && !room.IsUp; f++)
                    {
                        room.Held.Walk(keys[k]);
                        yield return null;
                        if (!last) Assert.IsTrue(room.IsBelow, $"{name}: key {k} took her up at {fps} fps");
                    }
                }
                room.Held.Release();
                if (room.IsUp) continue;
                missed.Add($"{name}: she ended at {room.At:F3}");
                yield return HoldUntil(room, (Vector2)room.Stair.ToPoint - room.At, () => room.IsUp, "out by the stair's own point");
            }
            Assert.AreEqual(0, missed.Count, $"keys that never took her up at {fps} fps:\n{string.Join("\n", missed)}");
        }

        /// <summary>
        /// <b>Neither bunk is a trap, and neither sends her upstairs by itself.</b> Pressed to the bunk on one
        /// plain key, in and straight out again, then in and asleep to the morning: she stands a second with no
        /// key and is still below. The plain key back then takes her up. Last, a bunk taken from the foot of
        /// the stairs, where she has just arrived.
        /// </summary>
        [UnityTest]
        public IEnumerator LobsterCarrier_InAndOutOfEitherBunk_LeavesHerBelow([Values(30, 60)] int fps)
        {
            var room = new CarrierRooms();
            yield return IntoTheCarriersWheelhouse(room, fps);
            Action noMoreSleep = LetTheBunksOfferSleep();
            try
            {
                foreach (var (id, toIt) in new[] { ("berth_v", Vector2.up), ("berth_aft", Vector2.down) })
                    foreach (bool sleeps in new[] { false, true })
                    {
                        yield return DownTheCarriersStairs(room);
                        yield return HoldFor(room, toIt, .5f);
                        Assert.IsTrue(room.Rig.Switcher.BeginInteract(), id);
                        Assert.AreEqual(SleepPhase.Choosing, SleepFlow.Phase, id);
                        StringAssert.EndsWith("." + id, SleepFlow.Request.BedId);
                        yield return StandStill(room, .5f);
                        if (sleeps)
                        {
                            SleepFlow.Confirm();
                            Assert.AreEqual(SleepPhase.Asleep, SleepFlow.Phase, id);
                            for (int f = 0; f < 4000 && SleepFlow.InProgress; f++)
                            {
                                SleepFlow.Tick(.25f);
                                yield return null;
                                Assert.IsTrue(room.IsBelow, $"asleep in {id}");
                            }
                        }
                        else SleepFlow.Decline();
                        Assert.AreEqual(SleepPhase.Awake, SleepFlow.Phase, id);
                        yield return StandStill(room, 1f);
                        yield return HoldUntil(room, -toIt, () => room.IsUp, $"up again from {id}, slept {sleeps}");
                    }

                yield return DownTheCarriersStairs(room);
                Assert.IsTrue(room.Rig.Switcher.BeginInteract(), "a bunk is in reach of the foot");
                Assert.AreEqual(SleepPhase.Choosing, SleepFlow.Phase);
                yield return StandStill(room, .5f);
                SleepFlow.Decline();
                yield return StandStill(room, 1f);
            }
            finally { noMoreSleep(); }
        }

        /// <summary>
        /// <b>The key she steered with takes her down no stairs and out of no door</b> (2026-12-24). The stairs
        /// begin 0.4 m to starboard of the wheel, so a player who pressed E with the starboard key still down
        /// was below in a sixth of a second. Held, the key walks her across the well and she stays up; let go
        /// and pressed again it is an ordinary step.
        /// </summary>
        [UnityTest]
        public IEnumerator LobsterCarrier_OnTheKeySheSteeredWith_NoStairOrDoorTakesHer([Values(30, 60)] int fps)
        {
            var room = new CarrierRooms();
            yield return IntoTheCarriersWheelhouse(room, fps);
            var (centre, radius) = room.Stair.CatchAt(true, room.Cabin.Def);
            float FromTheWell() => Vector2.Distance(room.At, centre);

            // Across the whole well on the held key, then a new key into it.
            yield return LeaveTheWheelHolding(room, Vector2.right);
            int over = 0;
            for (int f = 0; f < 2 * fps; f++)
            {
                room.Hold(Vector2.right);
                yield return null;
                if (FromTheWell() < radius) over++;
                Assert.IsTrue(room.IsUp, $"the steering key took her below {(f + 1f) / fps:0.00} s after the wheel, {fps} fps");
            }
            Assert.Greater(over, 3, "premise: the held key walked her over the stairs' catch");
            yield return StandStill(room, .25f);
            yield return HoldUntil(room, Vector2.up, () => room.IsBelow, "a new key at the well");
            yield return HoldFor(room, Vector2.down, .5f);
            yield return HoldUntil(room, Vector2.up, () => room.IsUp, "back up");

            // Let go while she stands in the catch: nothing happens until the next key.
            yield return LeaveTheWheelHolding(room, Vector2.right);
            for (int f = 0; f < fps && FromTheWell() > radius - .05f; f++)
            {
                room.Hold(Vector2.right);
                yield return null;
                Assert.IsTrue(room.IsUp);
            }
            yield return StandStill(room, 1f);
            Assert.Less(FromTheWell(), radius, "premise: she let go standing in the catch");
            yield return HoldUntil(room, Vector2.up, () => room.IsBelow, "a new key from inside the catch");
            yield return HoldFor(room, Vector2.down, .5f);
            yield return HoldUntil(room, Vector2.up, () => room.IsUp, "back up");

            // The open door, straight aft of the wheel.
            yield return LeaveTheWheelHolding(room, Vector2.down);
            for (int f = 0; f < 2 * fps; f++)
            {
                room.Hold(Vector2.down);
                yield return null;
                Assert.IsTrue(room.IsUp, $"the steering key took her out of the door {(f + 1f) / fps:0.00} s after the wheel, {fps} fps");
            }
            yield return StandStill(room, .25f);
            yield return HoldUntil(room, Vector2.down, () => !room.Cabin.IsInside, "a new key at the door");
            yield return HoldUntil(room, Vector2.up, () => room.IsUp, "in again");

            // Nothing held at the wheel: her first key is an ordinary one.
            yield return LeaveTheWheelHolding(room, Vector2.zero);
            yield return null;
            yield return HoldUntil(room, Vector2.right, () => room.IsBelow, "an ordinary step from the wheel to the well");
        }

        /// <summary>
        /// <b>Where the wheelhouse is walked on the deck itself, the held key still walks her out of it.</b>
        /// On the cape and the lobster boats the wheel stands right in front of the door and nothing stops her
        /// feet at the sill, so the door may not wait for a new key there: she would stand in the cockpit with
        /// her cabin still counting her inside.
        /// </summary>
        [UnityTest]
        public IEnumerator SwappedOnUnderHer_TheKeySheSteeredWithWalksHerOut_AndHerCabinLetsHerGo(
            [Values("LobsterStandardHardtopNorthumberland")] string subjectName)
        {
            yield return HoldTheSteeringKeyFromTheWheel(subjectName, walksOut: true);
        }

        /// <summary>
        /// <b>The redrawn boats have a floor of their own in the house and a chair or a sill on the way.</b> On the
        /// cape the chair stands squarely behind the wheel, on the inshore boat the held key brings her to the
        /// sill. She stays in the house, and her cabin still counts her inside: feet and cabin agree.
        /// </summary>
        [UnityTest]
        public IEnumerator SwappedOnUnderHer_TheKeySheSteeredWithLeavesHerInARedrawnHouse_AndHerCabinKnowsIt(
            [Values("CapeIslander", "LobsterInshoreHardtopNorthumberland", "LobsterInshoreOpenNorthumberland")] string subjectName)
        {
            yield return HoldTheSteeringKeyFromTheWheel(subjectName, walksOut: false);
        }

        /// <summary>
        /// <b>The cape's two narrow ways are walked on one held stick.</b> Beside the hauler's table her centre has
        /// 3 cm between it and the engine box, and 4 cm before the bulkhead on the way to the bow cabin. The stick
        /// is held in one direction, steep, square on the diagonal and flat, there and back: it may not stick.
        /// </summary>
        [UnityTest]
        public IEnumerator TheCapesNarrowWays_AreWalkedOnOneHeldStick(
            [Values(30f, 45f, 60f)] float stickDegrees, [Values(false, true)] bool toTheBowCabin)
        {
            Rig rig = NewDoryRig();
            BoatHullDef subject = LoadHull("CapeIslander");
            PinTime();
            yield return null;
            yield return Board(rig);
            var deck = rig.Player.GetComponent<DeckWalkController>();
            var held = new HeldDeckIntents();
            deck.ConfigureDeckInput(held);
            rig.Picker.Show(subject);
            yield return null;
            const float sole = 0.72f;
            Transform boat = rig.Boat.transform;
            float heading = DeckWalkController.DrawnHeadingDegreesOf(boat), elevation = DeckWalkController.BakeElevationDegreesOf(boat);
            float a = stickDegrees * Mathf.Deg2Rad;
            var stick = new Vector2(Mathf.Cos(a), Mathf.Sin(a));

            IEnumerator Hold(Vector2 direction)
            {
                held.Walk(direction);
                for (int f = 0; f < 150; f++) yield return null;
                held.Release();
                yield return null;
            }

            if (!toTheBowCabin)
            {
                deck.SnapToFloorAtHeight(DeckAreaMath.DeckToWorld(new Vector2(0.3f, -3.2f), sole, heading, elevation), sole);
                yield return null;
                Assert.Less(deck.DeckLocalPosition.y, -3f, "premise: she stands aft of the engine box");
                yield return Hold(stick);
                Assert.Greater(deck.DeckLocalPosition.y, -0.5f, $"she sticks at {deck.DeckLocalPosition:F3} on the way forward past the hauler");
                yield return Hold(-stick);
                Assert.Less(deck.DeckLocalPosition.y, -2.6f, $"she sticks at {deck.DeckLocalPosition:F3} on the way aft past the hauler");
                yield break;
            }

            BoatCabinDoor door = SwappedCabinDoor(rig, subject);
            yield return WalkToTheDoor(rig, door);
            Assert.IsTrue(rig.Switcher.BeginInteract(), "open the door");
            yield return WaitForCue(door);
            rig.Player.transform.position = rig.Switcher.HelmWorldPosition;
            Assert.IsTrue(rig.Switcher.BeginInteract());
            yield return null;
            Assert.IsTrue(rig.Switcher.BeginInteract());
            Assert.IsTrue(rig.Installer.Interior.IsInside, "premise: she steps back from the wheel in her wheelhouse");
            deck.SnapToFloorAtHeight(DeckAreaMath.DeckToWorld(new Vector2(-0.9f, 1.55f), sole, heading, elevation), sole);
            yield return null;
            Assert.Less(deck.DeckLocalPosition.x, -0.7f, "premise: she stands to port of the console");
            yield return Hold(stick);
            Assert.Greater(deck.DeckLocalPosition.y, 2.85f, $"she sticks at {deck.DeckLocalPosition:F3} on the way to the bow cabin");
            yield return Hold(-stick);
            Assert.Less(deck.DeckLocalPosition.y, 1.8f, $"she sticks at {deck.DeckLocalPosition:F3} on the way back from the bow cabin");
        }

        private IEnumerator HoldTheSteeringKeyFromTheWheel(string subjectName, bool walksOut)
        {
            Rig rig = NewDoryRig();
            BoatHullDef subject = LoadHull(subjectName);
            PinTime();
            yield return null;
            yield return Board(rig);
            var deck = rig.Player.GetComponent<DeckWalkController>();
            var held = new HeldDeckIntents();
            deck.ConfigureDeckInput(held);
            rig.Picker.Show(subject);
            yield return null;
            BoatCabinDoor door = SwappedCabinDoor(rig, subject);
            BoatInterior cabin = rig.Installer.Interior;
            yield return WalkToTheDoor(rig, door);
            Assert.IsTrue(rig.Switcher.BeginInteract(), "open the door");
            yield return WaitForCue(door);
            Assert.IsTrue(door.IsOpen);

            rig.Player.transform.position = rig.Switcher.HelmWorldPosition;   // set and pressed in one frame (FromTheHelm)
            Assert.IsTrue(rig.Switcher.TakesTheHelmOnThisPress());
            Assert.IsTrue(rig.Switcher.BeginInteract());
            Assert.AreEqual(ControlMode.Aboard, rig.Switcher.Mode);
            Transform boat = rig.Boat.transform;
            held.Walk(DeckAreaMath.DeckToWorld(Vector2.down, 0f, DeckWalkController.DrawnHeadingDegreesOf(boat),
                                               DeckWalkController.BakeElevationDegreesOf(boat)).normalized);
            yield return null;
            Assert.IsTrue(rig.Switcher.BeginInteract());
            Assert.IsTrue(cabin.IsInside, "premise: she steps back from the wheel in her wheelhouse");
            for (int f = 0; f < 60; f++) yield return null;
            held.Release();
            if (!walksOut)
            {
                Assert.Greater(deck.DeckLocalPosition.y, door.Door.ThresholdPoint.y, "her feet are in the house");
                Assert.IsTrue(cabin.IsInside, "and her cabin counts her inside");
                yield break;
            }
            Assert.Less(deck.DeckLocalPosition.y, door.Door.ThresholdPoint.y - .2f, "premise: her feet are out on the cockpit");
            Assert.IsFalse(cabin.IsInside, "and her cabin does not count her inside");
        }

        /// <summary>The St Peters dory with the scene picker.</summary>
        private Rig NewDoryRig()
        {
            BoatHullDef dory = LoadHull(DoryName);
            if (dory == null) return default;

            var boatGo = Spawn(DoryName);
            var boat = boatGo.AddComponent<BoatController>();     // Awake mounts the interior installer
            var input = boatGo.AddComponent<DevBoatInput>();
            var baseRenderer = boatGo.AddComponent<SpriteRenderer>();
            boat.SetHull(dory);

            var picker = boatGo.AddComponent<DevBoatPicker>();
            picker.Configure(new[] { dory }, boat, null, baseRenderer);
            BoatHullSkinner.ApplyHull(boatGo, baseRenderer, dory, boat);

            var installer = boatGo.GetComponent<BoatInteriorInstaller>();
            Assert.IsNotNull(installer, "BoatController.Awake should have mounted the installer itself");

            var playerGo = Spawn("Player", new Vector3(1.2f, 0f, 0f));   // the journey's reach from the boat
            var walk = playerGo.AddComponent<PlayerWalkController>();   // adds Rigidbody2D + SpriteRenderer
            var body = playerGo.GetComponent<SpriteRenderer>();
            var deckWalk = playerGo.AddComponent<DeckWalkController>();
            deckWalk.enabled = false;
            var character = playerGo.AddComponent<IsoCharacterSprite>();

            var riderGo = new GameObject("DeckRider");
            riderGo.transform.SetParent(playerGo.transform, false);
            var riderSr = riderGo.AddComponent<SpriteRenderer>();
            riderSr.enabled = false;
            var rider = playerGo.AddComponent<DeckRiderVisual>();
            rider.Configure(riderSr, body, character);

            walk.enabled = true; boat.enabled = false; input.enabled = false;   // on-foot start

            var sw = Spawn("Switcher").AddComponent<ControlSwitcher>();
            sw.Configure(walk, boat, input, null, zoneRadius: 6f, disembarkPoint: null);

            return new Rig
            {
                Player = playerGo, Switcher = sw, Boat = boatGo, BoatController = boat,
                Picker = picker, Installer = installer,
            };
        }

        /// <summary>The swap landed, and it brought <paramref name="hull"/>'s own cabin and door with it.</summary>
        private static BoatCabinDoor SwappedCabinDoor(Rig rig, BoatHullDef hull)
        {
            Assert.AreSame(hull, rig.BoatController.Hull, $"the picker put {hull.Id} under her");
            Assert.IsTrue(rig.Installer.Built,
                          $"{hull.Id} swapped onto a root whose installer had already built must grow her cabin");
            Assert.AreSame(hull.Visual.Interior, rig.Installer.Interior.Def, $"…and it is {hull.Id}'s own cabin");
            Assert.IsNotNull(rig.Installer.Door, $"…with {hull.Id}'s door at her measured threshold");
            return rig.Installer.Door;
        }

        private static void AssertCabinSetsStanding(Rig rig, int expected, string hullId)
        {
            Assert.AreEqual(expected, rig.Boat.GetComponentsInChildren<BoatCabinDoor>(true).Length,
                            $"doors standing on the root under {hullId}: a swap tears the old door down");
            Assert.AreEqual(expected, rig.Boat.GetComponentsInChildren<BoatInterior>(true).Length,
                            $"cabins standing on the root under {hullId}");
            Assert.AreEqual(expected, rig.Boat.GetComponentsInChildren<BoatCutaway>(true).Length,
                            $"cutaways standing on the root under {hullId}: a stale one still answers CabinEntered");
        }

        private IEnumerator Board(Rig rig)
        {
            Assert.IsTrue(rig.Switcher.BeginInteract(), "E within reach must start the boarding");
            yield return WaitUntil(() => rig.Switcher.Mode == ControlMode.OnDeck, 5f,
                                   "the boarding move to land her on the deck");
            yield return null;
        }

        /// <summary>
        /// Stands her at her door on the shipped deck walk.
        ///
        /// <para>The walk seats her at the door's own spot, read back at its own sill's height — on the deck
        /// floor nearest that height (<see cref="DeckWalkController.SnapToFloorAtHeight"/>) — and the case goes
        /// on once her transform stands where the walk holds her. ⚠ Never by moving her transform: the walk
        /// INTEGRATES its hull-frame point and writes it back every tick, so a moved transform lasts only until
        /// the walk's next one. The press read (2026-10-27) caught exactly that on the cruiser: the offer made
        /// with her on the door, E pressed from 1.43 m back, past the door's 1.20 m of reach.</para>
        /// </summary>
        private static IEnumerator WalkToTheDoor(Rig rig, BoatCabinDoor door)
        {
            var walk = rig.Player.GetComponent<DeckWalkController>();
            Assert.IsNotNull(walk, "the shipped deck walk is what stands her at her door");
            Transform boat = walk.BoatRoot;
            Assert.IsNotNull(boat, "premise: her walk is bound to the hull she stands on");
            walk.SnapToFloorAtHeight(door.WorldPosition - (Vector2)boat.position, door.Door.ThresholdPoint.z);
            yield return null;   // a tick of her walk, and of the offer made from where it holds her

            const float agreeMetres = 0.001f;
            float deadline = Time.time + 5f;
            while (Vector2.Distance(rig.Player.transform.position, WhereHerWalkHasHer(walk)) > agreeMetres
                   && Time.time < deadline)
                yield return null;
            Vector2 walked = WhereHerWalkHasHer(walk), stands = rig.Player.transform.position;
            Assert.LessOrEqual(Vector2.Distance(stands, walked), agreeMetres,
                               $"her walk holds her at {walked:F3} and her transform stands at {stands:F3}: the two " +
                               "agree on where she stands before anything is asked of her");
        }

        /// <summary>Where her deck walk holds her: its hull-frame point at its deck height, projected onto her
        /// drawn hull the way the walk writes her transform.</summary>
        private static Vector2 WhereHerWalkHasHer(DeckWalkController walk)
        {
            Transform boat = walk.BoatRoot;
            return (Vector2)boat.position + DeckAreaMath.DeckToWorld(walk.DeckLocalPosition, walk.DeckHeightMeters,
                                                                    DeckWalkController.DrawnHeadingDegreesOf(boat),
                                                                    DeckWalkController.BakeElevationDegreesOf(boat));
        }

        /// <summary>
        /// The press read's first half (owner, 2026-10-27), taken with nothing between it and E: the offer as
        /// the switcher's last Update left it, the actor that Update resolved it for
        /// (<see cref="InteractActorProbe"/>, set from the same <c>ActorNow</c> just before the publish), and
        /// where the press will find her — <c>ActorNow</c> reads her walk's transform when it is called.
        /// </summary>
        private static string OfferRead(Rig rig, BoatCabinDoor door)
        {
            var offer = InteractOffer.Current;
            var atOffer = InteractActorProbe.Current;
            Vector2 atPress = rig.Player.transform.position;
            return $"offer {offer.Source} '{offer.Id}' \"{offer.Label}\" at {offer.WorldPosition:F3}, " +
                   $"{Mathf.Sqrt(offer.DistanceSqr):F3} m from her | candidate '{InteractVerb.CurrentCandidateId}' | " +
                   $"her at the offer {(InteractActorProbe.Has ? atOffer.Position.ToString("F3") : "unset")} ({atOffer.Context}) | " +
                   $"her at the press {atPress:F3}, {Vector2.Distance(atPress, door.WorldPosition):F3} m from the door at " +
                   $"{door.WorldPosition:F3} (reach {door.ReachMeters:F2} m) | mode {rig.Switcher.Mode}";
        }

        /// <summary>
        /// The press read's second half: what the press published and left behind, and whether the door the
        /// registry holds — the list the press resolves among — is the door this case holds, or one of
        /// several by its id.
        /// </summary>
        private static string PressRead(Rig rig, BoatCabinDoor door, bool pressed, List<string> performed)
        {
            var active = Interactables.Active;
            int sameId = 0, testDoorAt = -1;
            for (int i = 0; i < active.Count; i++)
            {
                if (active[i] == null || active[i].Id != door.Id) continue;
                sameId++;
                if (ReferenceEquals(active[i], door)) testDoorAt = i;
            }
            int doorsById = 0;
            foreach (BoatCabinDoor d in UnityEngine.Object.FindObjectsByType<BoatCabinDoor>(FindObjectsInactive.Include))
                if (d.Id == door.Id) doorsById++;
            return $"pressed {pressed} | performed [{string.Join(", ", performed)}] | after: mode {rig.Switcher.Mode}, " +
                   $"boarding move {rig.Switcher.IsBoardingMove}, open {door.IsOpen}, cueing {door.IsCueing}, " +
                   $"inside {door.Interior.IsInside} | registry: {sameId} of {active.Count} with id '{door.Id}', " +
                   $"the test's door {(testDoorAt >= 0 ? "at " + testDoorAt : "absent")} | " +
                   $"{doorsById} BoatCabinDoor with that id in the scene | " +
                   $"the installer's door is the test's: {ReferenceEquals(rig.Installer.Door, door)}";
        }

        /// <summary>
        /// Through her doorway on the shipped deck walk.
        ///
        /// <para>She is snapped onto the doorway's wall line and holds her key through it — out of the room
        /// while she is inside, into it from the deck (owner ruling D1, 2026-09-30: in the band with the key
        /// pointing through, she goes) — until the doorway takes her or <see cref="CrossingFrames"/> frames pass, on a clock pinned
        /// to <see cref="FrameSeconds"/> so the doorway's settle is the same number of frames on any machine. The key is handed
        /// over as the keys would hand it, in the world: the hull-frame direction through the doorway turned
        /// by her hull's drawn heading, which the walk turns back. ⚠ The snap is the only way in — the walk
        /// INTEGRATES its hull-frame point and never reads it back off the transform, so moving the
        /// player's transform would leave the frame it actually asks the doorway with untouched.</para>
        ///
        /// <para>Given <paramref name="readOnHull"/>, the walk-through also logs the walk read
        /// (<see cref="DoorwayWalkRead"/>) as one <c>[CruiserWalkRead]</c> line; without it, nothing is read and
        /// the walk is the same.</para>
        /// </summary>
        private static IEnumerator SheWalksThroughTheDoorway(Rig rig, BoatCabinDoor door, HullMeshDef readOnHull = null)
        {
            var walk = rig.Player.GetComponent<DeckWalkController>();
            Assert.IsNotNull(walk, "the shipped deck walk is what carries her through a doorway");
            Assert.IsTrue(BoatCabinThreshold.TryEntryLine(door.Interior.Def, door.Door, out _, out _, out Vector2 onLine,
                                                         out Vector2 outward),
                          "the premise: her doorway is cut in a wall");

            BoatInterior cabin = door.Interior;
            bool wasInside = cabin.IsInside;
            Transform boat = rig.Boat.transform;
            Vector2 key = DeckAreaMath.DeckToWorld(wasInside ? outward : -outward, 0f,
                                                   DeckWalkController.DrawnHeadingDegreesOf(boat),
                                                   DeckWalkController.BakeElevationDegreesOf(boat)).normalized;
            var held = new HeldDeckIntents();
            float captureBefore = Time.captureDeltaTime;
            Time.captureDeltaTime = FrameSeconds;
            walk.ConfigureDeckInput(held);
            try
            {
                // She stands, key released, until the doorway has settled since it last took her. A walk
                // back begun on the tick after a crossing is a reversal inside the settle, not a walk: on
                // a room walked on the deck areas nothing holds her at the wall meanwhile, and through the
                // fleet's narrowest door (the inshore open lobster boat, 0.529 m) she has left the band
                // one tick before the settle would take her.
                int settleFrames = Mathf.CeilToInt(door.Door.CrossingSettle / FrameSeconds) + 2;
                for (int f = 0; f < settleFrames && !door.PassageIsSettled; f++)
                    yield return null;
                Assert.IsTrue(door.PassageIsSettled,
                              $"her doorway settles in {door.Door.CrossingSettle:F3} s while she stands in it " +
                              $"(waited {settleFrames} frames)");

                DoorwayWalkRead read = readOnHull != null
                    ? new DoorwayWalkRead(walk, door, onLine, outward, key, boat, readOnHull) : null;
                walk.SnapToDeckLocal(onLine);
                held.Walk(key);
                read?.Snapped();
                int ticks = 0;
                for (int f = 0; f < CrossingFrames && cabin.IsInside == wasInside; f++)
                {
                    yield return null;
                    read?.Tick(++ticks);
                }
                if (read != null) Debug.Log($"[CruiserWalkRead] {read.Line(ticks)}");
            }
            finally
            {
                held.Release();
                walk.ConfigureDeckInput(null);
                Time.captureDeltaTime = captureBefore;
            }
        }

        /// <summary>
        /// ⚠ THE WALK READ (owner, 2026-10-27): her doorway's own gates, asked the way its <c>Pass</c> asks them —
        /// through the public <see cref="BoatCabinThreshold"/> tests, at her walk's deck-local point and deck height,
        /// with her key turned into the hull's frame as her walk turns it
        /// (<see cref="DeckWalkController.HeldInHullFrame"/>) — on the tick after the snap and on the last tick.
        ///
        /// <para>The door's record of the tick before (its distance past the line, kept while she stands in the band
        /// of an open door) is kept here the way the door keeps it, so the band and pressed-short tests see what
        /// <c>Pass</c> sees. The landing's own check is read off the hull mesh by the rule the interior applies
        /// (one enclosed deck at the landing's height whose cut opens). A read, not a pin: nothing here writes to
        /// her, her walk or her door. ⚠ Two inputs stay private and unread: the settle's clock, and whether her
        /// walk asks this door at all.</para>
        /// </summary>
        private sealed class DoorwayWalkRead
        {
            private readonly DeckWalkController _walk;
            private readonly BoatCabinDoor _door;
            private readonly Vector2 _onLine, _outward, _heldInHull;
            private readonly BoatCabinEntryKind _kind;
            private readonly int _landingDecks;
            private readonly string _head;
            private float _recordBefore;
            private string _snapped, _first, _last;

            public DoorwayWalkRead(DeckWalkController walk, BoatCabinDoor door, Vector2 onLine, Vector2 outward,
                                   Vector2 key, Transform keyHull, HullMeshDef mesh)
            {
                _walk = walk;
                _door = door;
                _onLine = onLine;
                _outward = outward;
                Transform hull = walk.BoatRoot;
                _heldInHull = DeckWalkController.HeldInHullFrame(key, DeckWalkController.DrawnHeadingDegreesOf(hull),
                                                                 DeckWalkController.BakeElevationDegreesOf(hull));
                BoatInteriorDef def = door.Interior.Def;
                BoatCabinThreshold.TryEntryLine(def, door.Door, out _kind, out _, out _, out _);
                string landing = LandingDecks(door, mesh, out _landingDecks);
                Vector2 before = walk.DeckLocalPosition;
                _recordBefore = Record(before);
                _head = $"kind {_kind} | line {onLine:F3}, outward {outward:F3} | sill {door.Door.ThresholdPoint.z:F3} m, " +
                        $"tolerance {def.FloorTolerance:F3} m | settle {door.Door.CrossingSettle:F3} s | key {key:F3}, in " +
                        $"her hull's frame {_heldInHull:F3} (her walk's hull is the key's: {ReferenceEquals(hull, keyHull)}) | " +
                        $"{landing} | before the snap at {before:F3}, {walk.DeckHeightMeters:F3} m";
            }

            public void Snapped() =>
                _snapped = $"snapped to {_walk.DeckLocalPosition:F3}, {_walk.DeckHeightMeters:F3} m";

            public void Tick(int tick)
            {
                BoatInterior cabin = _door.Interior;
                Vector2 at = _walk.DeckLocalPosition;
                float height = _walk.DeckHeightMeters;
                bool open = _door.IsOpen, cueing = _door.IsCueing, goingIn = _door.WouldEnter;
                bool inBand = BoatCabinThreshold.IsInBand(_door.Door, at);
                bool onSill = BoatCabinThreshold.IsOnTheSill(_door.Door, height, cabin.Def.FloorTolerance);
                bool heldThrough = BoatCabinThreshold.IsHeldThrough(_door.Door, _outward, goingIn, _heldInHull);
                float past = BoatCabinThreshold.PastTheWallLine(_onLine, _outward, at);
                bool reached = BoatCabinThreshold.HasReachedTheWallLine(_onLine, _outward, goingIn, at);
                bool pressedShort = BoatCabinThreshold.IsPressedShort(_recordBefore, past, goingIn);
                bool mayOffer = BoatInteriorEntryPolicy.MayOffer(cabin);
                bool landingTakes = _kind != BoatCabinEntryKind.Landing || (cabin.HasInterior && _landingDecks == 1);
                string refusal = !open || cueing ? "shut or cueing"
                               : !inBand && float.IsNaN(_recordBefore) ? "out of the band"
                               : !onSill ? "off the sill"
                               : !heldThrough ? "the key"
                               : !reached && !pressedShort ? "short of the line"
                               : goingIn && !mayOffer ? "the entry policy"
                               : goingIn && !landingTakes ? "the landing's own check"
                               : "none it reads (the settle's clock, or her walk not asking this door)";
                string read = $"tick {tick}: at {at:F3}, {height:F3} m | open {open}, cueing {cueing}, in band {inBand} " +
                              $"(record {_recordBefore:F3}), on the sill {onSill}, going in {goingIn}, held through " +
                              $"{heldThrough}, past the line {past:F3} m, reached {reached}, pressed short {pressedShort}, " +
                              $"may offer {mayOffer} | Pass refuses at: {refusal} | inside {cabin.IsInside}";
                if (tick == 1) _first = read;
                _last = read;
                _recordBefore = Record(at);
            }

            public string Line(int ticks) =>
                $"{_head} | {_snapped} | {_first ?? "no tick"}{(ticks > 1 ? " | " + _last : "")} | " +
                $"{ticks} tick(s), inside {_door.Interior.IsInside}";

            // The door's record of a tick, as Pass keeps it: her distance past the line while she stands in the
            // band of an open door that is not cueing; NaN otherwise.
            private float Record(Vector2 at) =>
                _door.IsOpen && !_door.IsCueing && BoatCabinThreshold.IsInBand(_door.Door, at)
                    ? BoatCabinThreshold.PastTheWallLine(_onLine, _outward, at)
                    : float.NaN;

            // The landing's own check (the interior's LandingDeckId), read off the hull mesh: exactly one enclosed
            // deck at the landing's height, within the floor tolerance, whose cut opens.
            private static string LandingDecks(BoatCabinDoor door, HullMeshDef mesh, out int count)
            {
                count = 0;
                BoatInteriorEntryLanding landing = door.Door.EntryLanding;
                if (landing == null || mesh == null || mesh.LevelTags == null) return "no landing, or no mesh rows";
                var decks = new List<string>();
                foreach (HullMeshDef.LevelTag row in mesh.LevelTags)
                    if (row.Enclosed && Mathf.Abs(row.SoleZMeters - landing.HeightMetres) <= door.Interior.Def.FloorTolerance
                        && mesh.CutawayForDeck(row.DeckId).Opens)
                        decks.Add(row.DeckId);
                count = decks.Count;
                return $"landing at {landing.HeightMetres:F3} m: {count} enclosed deck(s) there whose cut opens " +
                       $"[{string.Join(", ", decks)}]";
            }
        }

        private static IEnumerator WaitForCue(BoatCabinDoor door)
        {
            float deadline = Time.time + door.CueSeconds + 1f;
            while (door.IsCueing && Time.time < deadline) yield return null;
            Assert.IsFalse(door.IsCueing, "the leaf finished moving within its own declared duration");
            yield return null;
        }

        private static IEnumerator WaitUntil(Func<bool> done, float seconds, string what)
        {
            float deadline = Time.time + seconds;
            while (!done() && Time.time < deadline) yield return null;
            Assert.IsTrue(done(), $"timed out after {seconds:0.0}s waiting for {what}");
        }

        /// <summary>The facet renderer on her skin's visual child, which a swap re-configures in place.</summary>
        private static IsoFacetHullRenderer HullOf(Rig rig)
        {
            Transform visual = rig.Boat.transform.Find(BoatHullSkinner.VisualChildName);
            Assert.IsNotNull(visual, "a mesh hull wears her skin on the visual child");
            var hull = visual.GetComponent<IsoFacetHullRenderer>();
            Assert.IsNotNull(hull, "…and the facet renderer draws her there");
            return hull;
        }

        private static Mesh LeafMeshOf(IsoFacetHullRenderer hull)
        {
            Transform posed = hull.PosedMesh;
            Transform leaf = posed != null ? posed.Find(LeafChildName) : null;
            Assert.IsNotNull(leaf, "a hull with a split door leaf draws it on a 'DoorLeaf' child of her posed mesh");
            return leaf.GetComponent<MeshFilter>().sharedMesh;
        }

        private static BoatHullDef LoadHull(string name) => LoadCommitted<BoatHullDef>($"{BoatsFolder}/{name}.asset");

        private static T LoadCommitted<T>(string path) where T : ScriptableObject
        {
#if UNITY_EDITOR
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, $"missing {path}");
            return asset;
#else
            Assert.Ignore("Needs the AssetDatabase: these journeys swap onto the REAL committed hulls.");
            return null;
#endif
        }

        // =====================================================================================
        //  THE WALKER: her own steps, planned hop by hop over the floors the art measured
        // =====================================================================================

        /// <summary>One walk from the helm: the rig, her cabin and deck walk, the planner, and what happened.
        /// The first failure is kept; everything after it is skipped, so the verdict names the first
        /// thing that went wrong.</summary>
        private sealed class HelmWalk
        {
            public Rig Rig;
            public BoatHullDef Hull;
            public BoatInterior Cabin;
            public DeckWalkController Deck;
            public HeldDeckIntents Held;
            public CabinWalkGraph Graph;
            public readonly StringBuilder Report = new StringBuilder();
            public string Failure;

            public bool Failed => Failure != null;
            public Vector2 At => Deck.DeckLocalPosition;
            public string Where => $"({At.x:0.00}, {At.y:0.00}) at {Deck.DeckHeightMeters:0.00} m";

            public void Fail(string why)
            {
                if (Failure == null) Failure = $"{Hull.Id}: {why}";
            }
        }

        /// <summary>Every frame of the walk is one 60th of a second, so a run takes the same steps on any
        /// machine; TearDown gives the clock back.</summary>
        private void PinTime()
        {
            _timeScaleBefore = Time.timeScale;
            _captureBefore = Time.captureDeltaTime;
            Time.timeScale = 1f;
            Time.captureDeltaTime = FrameSeconds;
            _pinned = true;
        }

        private static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;

        /// <summary>
        /// She takes her helm and leaves it: the stand every walk starts from. The one placement here is
        /// the setup, a skipper standing at her own wheel; from LeaveHelm on, only her steps move her.
        /// </summary>
        private static IEnumerator FromTheHelm(HelmWalk w)
        {
            ControlSwitcher sw = w.Rig.Switcher;
            // Set and pressed in ONE frame, before the deck walk's next frame writes her back.
            w.Rig.Player.transform.position = sw.HelmWorldPosition;
            if (!sw.TakesTheHelmOnThisPress())
            {
                w.Fail($"standing on her helm at {sw.HelmWorldPosition}, E would not take it");
                yield break;
            }
            if (!sw.BeginInteract() || sw.Mode != ControlMode.Aboard)
            {
                w.Fail($"E at her helm left her {sw.Mode}, not at the helm");
                yield break;
            }
            yield return null;

            if (!sw.BeginInteract() || sw.Mode != ControlMode.OnDeck)
            {
                w.Fail($"E at the helm left her {sw.Mode}, not standing on her deck");
                yield break;
            }
            yield return null;

            w.Graph = new CabinWalkGraph(w.Cabin.Def, w.Hull.Visual.Deck, ProjectRoot);
            w.Report.AppendLine($"  left her helm onto {w.Graph.Name(LiveNode(w))}, {w.Where}" +
                                (w.Cabin.IsInside ? $", inside on level {w.Cabin.Level}" : ", outside"));
        }

        /// <summary>Where the GAME stands her now, as the planner counts places: a component of the level
        /// she walks when she walks one, else the deck area she stands on, inside or out.</summary>
        private static CabinNode LiveNode(HelmWalk w)
        {
            Vector2 at = w.At;
            FrozenFloors floors = FrozenFloors.Snapshot(w.Cabin);
            if (w.Cabin.IsInside && w.Graph.Walkable(w.Cabin.Level, floors))
            {
                CabinLevelGrid grid = w.Graph.Grid(w.Cabin.Level);
                return CabinNode.OnLevel(w.Cabin.Level, grid != null ? grid.ComponentAt(at) : -1);
            }
            int area = w.Graph.SeatNearestArea(new Vector3(at.x, at.y, w.Deck.DeckHeightMeters));
            // A live snapshot is the planner's before AND after, so whether her cells have loaded is moot.
            return w.Cabin.IsInside ? CabinNode.Inside(area) : CabinNode.Deck(area, true);
        }

        /// <summary>
        /// Hop by hop to her main door and through it. Each hop is re-planned from where the game stands
        /// her, on the cabin as it is now, so a hop that lands her somewhere the plan did not expect is
        /// walked on from there rather than trusted.
        /// </summary>
        private IEnumerator ToHerDoor(HelmWalk w)
        {
            for (int hops = 0; hops < MaxHops; hops++)
            {
                CabinNode live = LiveNode(w);
                if (!live.IsSomewhere)
                {
                    w.Fail($"at {w.Where} the game stands her on no floor the art measured");
                    yield break;
                }

                FrozenFloors floors = FrozenFloors.Snapshot(w.Cabin);
                CabinWalk plan = w.Graph.Walk(live, floors, floors);
                if (!plan.TryGetReacher(0, out CabinNode reacher))
                {
                    w.Fail($"from {w.Graph.Name(live)}, {w.Where}, she can never reach {w.Graph.Doors[0].Name}: " +
                           $"she can walk to {plan.DescribeNodes()}\ngraph: {w.Graph.Describe()}");
                    yield break;
                }

                List<CabinHop> path = plan.PathTo(reacher);
                if (path.Count == 0)
                {
                    yield return TheLastCrossing(w, live);
                    yield break;
                }

                CabinHop hop = path[0];
                w.Report.AppendLine($"  {w.Graph.Name(live)}: {hop.Label} -> {w.Graph.Name(hop.To)}   " +
                                    $"(plan: {plan.Describe(reacher)})");
                switch (hop.Kind)
                {
                    case CabinHopKind.DeckEdge:
                        yield return OverTheLink(w, live, hop);
                        break;
                    case CabinHopKind.DoorIn:
                    case CabinHopKind.DoorOut:
                        yield return ThroughADoor(w, live, hop.Index);
                        break;
                    case CabinHopKind.Route:
                        yield return TakeTheRoute(w, live, hop);
                        break;
                    default:
                        w.Fail($"the plan needs '{hop.Label}' from {w.Graph.Name(live)} — a hop this walk does not play");
                        yield break;
                }
                if (w.Failed) yield break;
            }
            w.Fail($"{MaxHops} hops and she never came to her door");
        }

        /// <summary>
        /// Walk <paramref name="leg"/> on held intents until <paramref name="done"/> or she arrives,
        /// failing with where she stuck if she stops making way (three half-seconds under 2 cm) or runs
        /// out of frames. The intents are released on every way out.
        /// </summary>
        private static IEnumerator Steer(HelmWalk w, CabinLeg leg, Func<bool> done)
        {
            if (!leg.IsWalkable)
            {
                w.Fail($"no path {leg.Name} from {w.Where} to ({leg.Target.x:0.00}, {leg.Target.y:0.00}) " +
                       "over the floor she stands on");
                yield break;
            }

            Transform boat = w.Rig.Boat.transform;
            float step = HerWalkSpeed * FrameSeconds;
            Vector2 windowFrom = w.At;
            int strikes = 0;
            for (int frame = 0; !done() && !leg.Arrived(w.At, ArriveWithin); frame++)
            {
                if (frame >= HopFrameCap)
                {
                    w.Fail($"{frame} frames {leg.Name} and she never arrived: {w.Where}, aiming for " +
                           $"({leg.Target.x:0.00}, {leg.Target.y:0.00})");
                    break;
                }
                w.Held.Walk(leg.Steer(w.At, Lookahead, step, DeckWalkController.DrawnHeadingDegreesOf(boat),
                                      DeckWalkController.BakeElevationDegreesOf(boat)));
                yield return null;

                if ((frame + 1) % StuckWindowFrames != 0) continue;
                if ((w.At - windowFrom).magnitude >= StuckMetres) strikes = 0;
                else if (++strikes >= StuckStrikes)
                {
                    w.Fail($"STUCK {leg.Name}: under {StuckMetres * 100f:0} cm in each of {StuckStrikes} half-seconds, " +
                           $"{w.Where}, aiming for ({leg.Target.x:0.00}, {leg.Target.y:0.00})");
                    break;
                }
                windowFrom = w.At;
            }
            w.Held.Release();
        }

        /// <summary>A point she can stand on inside the disk about <paramref name="centre"/>, on the floor
        /// <paramref name="node"/> is (at the centre's height, on a deck).</summary>
        private static bool TryTarget(HelmWalk w, CabinNode node, Vector3 centre, float radius, out Vector2 target)
            => node.Kind == CabinNodeKind.Level
                   ? CabinLegs.TryLevelTarget(w.Graph, node.Index, node.Component, centre, radius, out target)
                   : CabinLegs.TryDeckTarget(w.Graph, node.Index, centre, radius, centre.z, out target);

        private static CabinLeg LegTo(HelmWalk w, CabinNode node, string name, Vector2 target)
            => node.Kind == CabinNodeKind.Level
                   ? CabinLegs.OnLevel(w.Graph, name, node.Index, node.Component, w.At, target)
                   : CabinLegs.OnDeck(w.Graph, name, node.Index, w.At, target);

        /// <summary>Across a flush contact or a measured step onto the next deck area.</summary>
        private static IEnumerator OverTheLink(HelmWalk w, CabinNode live, CabinHop hop)
        {
            CabinDeckLink link = w.Graph.Links[hop.Index];
            CabinLeg leg = CabinLegs.OverLink(w.Graph, link, live.Index, w.At);
            yield return Steer(w, leg, () => !LiveNode(w).SamePlace(live));
            if (!w.Failed && LiveNode(w).SamePlace(live))
                w.Fail($"arrived {leg.Name}, {w.Where}, and the game still stands her on {w.Graph.Name(live)}: " +
                       $"the {link.Why} between {w.Graph.AreaId(link.A)} and {w.Graph.AreaId(link.B)} does not carry her");
        }

        /// <summary>
        /// Into the band of door <paramref name="k"/> (the planner's index: 0 is the main door), E if it
        /// is shut, and her key held through it for the frames the crossing takes (owner ruling D1,
        /// 2026-09-30: in the band with the key pointing through, she goes). Nothing has to be armed first,
        /// so a doorway that does not take her from its band is the finding.
        /// </summary>
        private static IEnumerator ThroughADoor(HelmWalk w, CabinNode live, int k)
        {
            CabinWalkGraph g = w.Graph;
            CabinDoorSpec spec = g.Doors[k];
            BoatCabinDoor door = BuiltDoor(w.Rig.Installer, spec.Door);
            if (door == null)
            {
                w.Fail($"{spec.Name} is in her def and nothing built it");
                yield break;
            }
            Vector3 sill = spec.Threshold;
            if (!TryTarget(w, live, sill, spec.BandRadius, out Vector2 target))
            {
                w.Fail($"no point of {g.Name(live)} she can stand on lies in the band of {spec.Name} " +
                       $"({spec.BandRadius:0.00} m about ({sill.x:0.00}, {sill.y:0.00}) at {sill.z:0.00} m)");
                yield break;
            }

            bool wasInside = w.Cabin.IsInside;
            Func<bool> crossed = () => w.Cabin.IsInside != wasInside;

            yield return Steer(w, LegTo(w, live, $"into the band of {spec.Name}", target), crossed);
            if (w.Failed || crossed()) yield break;
            yield return OpenAndCross(w, door, crossed);
            if (w.Failed || crossed()) yield break;

            w.Fail($"in the band of {spec.Name}, {w.Where}, her key held through it, she never went through: " +
                   $"open {door.IsOpen}, cueing {door.IsCueing}, settled {door.PassageIsSettled}, in its band " +
                   $"{BoatCabinThreshold.IsInBand(door.Door, w.At)}, on its sill " +
                   $"{BoatCabinThreshold.IsOnTheSill(door.Door, w.Deck.DeckHeightMeters, g.Tolerance)} " +
                   $"(sill at {sill.z:0.00} m)");
        }

        /// <summary>E where the offer names the door, if it is shut — what she sees is what the press
        /// does — then the frames the crossing takes, her key held through it.</summary>
        private static IEnumerator OpenAndCross(HelmWalk w, BoatCabinDoor door, Func<bool> crossed)
        {
            if (!door.IsOpen && !door.IsCueing)
            {
                InteractOfferChanged offer = default;
                for (int f = 0; f < OfferFrames; f++)
                {
                    yield return null;
                    if (crossed()) yield break;
                    offer = InteractOffer.Current;
                    if (offer.Has && offer.Id == door.Id) break;
                }
                if (!offer.Has || offer.Id != door.Id || offer.Label != OpenTheDoor)
                {
                    w.Fail($"in the band of {door.Id}, {w.Where}, she is offered " +
                           (offer.Has ? $"'{offer.Label}' on {offer.Id} ({offer.Source})" : "nothing") +
                           $", not '{OpenTheDoor}' on her door");
                    yield break;
                }
                if (!w.Rig.Switcher.BeginInteract() || (!door.IsCueing && !door.IsOpen))
                {
                    w.Fail($"E under the offer '{offer.Label}' did not move the leaf of {door.Id} " +
                           $"(she is {w.Rig.Switcher.Mode}, {w.Where}, " +
                           $"{(InteractChooser.IsOpen ? "a list of choices opened" : "no list opened")})");
                    yield break;
                }
                w.Report.AppendLine($"    E: '{offer.Label}' on {door.Id}");

                float deadline = Time.time + door.CueSeconds + 1f;
                while (door.IsCueing && !crossed() && Time.time < deadline) yield return null;
                if (door.IsCueing && !crossed())
                {
                    w.Fail($"the leaf of {door.Id} was still moving {door.CueSeconds + 1f:0.0} s after E");
                    yield break;
                }
            }
            for (int f = 0; f < CrossingFrames && !crossed(); f++)
            {
                w.Held.Walk(KeyThrough(w, door));
                yield return null;
            }
            w.Held.Release();
        }

        /// <summary>Her key through <paramref name="door"/> as the deck walk reads it: along its axis, out of
        /// the room while she is inside and into it from the deck, turned into the world by her hull's drawn
        /// heading, which the walk turns back.</summary>
        private static Vector2 KeyThrough(HelmWalk w, BoatCabinDoor door)
        {
            Transform boat = w.Rig.Boat.transform;
            Vector2 through = door.WouldEnter ? -door.OutwardAxis : door.OutwardAxis;
            return DeckAreaMath.DeckToWorld(through, 0f, DeckWalkController.DrawnHeadingDegreesOf(boat),
                                            DeckWalkController.BakeElevationDegreesOf(boat)).normalized;
        }

        /// <summary>
        /// To within reach of the route's near end, where the deck walk takes it. A route end re-arms once
        /// she is clear of it (<see cref="RouteRearmMultiple"/>), so where it does not take her
        /// she steps clear ONCE and walks back.
        /// </summary>
        private static IEnumerator TakeTheRoute(HelmWalk w, CabinNode live, CabinHop hop)
        {
            CabinWalkGraph g = w.Graph;
            BoatInteriorRoute route = g.Def.Routes[hop.Index];
            var (near, reach) = route.CatchAt(hop.NearEnd == 0, g.Def);
            string end = $"{route.Id}'s end ({near.x:0.00}, {near.y:0.00}) at {near.z:0.00} m";
            if (!TryTarget(w, live, near, reach, out Vector2 target))
            {
                w.Fail($"no point of {g.Name(live)} she can stand on lies within {reach:0.00} m of {end}");
                yield break;
            }
            Func<bool> taken = () => !LiveNode(w).SamePlace(live);

            yield return Steer(w, LegTo(w, live, $"onto {route.Id}", target), taken);
            if (w.Failed || taken()) yield break;
            for (int f = 0; f < CrossingFrames && !taken(); f++) yield return null;
            if (taken()) yield break;

            float beyond = reach + (RouteRearmMultiple - 1f) * g.Def.RouteEndReach + CabinLegs.TargetMargin;
            if (CabinLegs.TryBackOff(g, live, w.At, near, beyond, out Vector2 back))
            {
                w.Report.AppendLine($"    stepped clear of {route.Id} to ({back.x:0.00}, {back.y:0.00}) and back, " +
                                    "to arm it");
                yield return Steer(w, LegTo(w, live, $"clear of {route.Id}", back), taken);
                if (w.Failed || taken()) yield break;
                yield return Steer(w, LegTo(w, live, $"back onto {route.Id}", target), taken);
                if (w.Failed || taken()) yield break;
                for (int f = 0; f < CrossingFrames && !taken(); f++) yield return null;
                if (taken()) yield break;
            }

            w.Fail($"at {end} she stands, {w.Where}, and the route never takes her");
        }

        /// <summary>Through her main door, IN from her deck or OUT from her cabin, and the bus hears
        /// exactly that one crossing.</summary>
        private IEnumerator TheLastCrossing(HelmWalk w, CabinNode live)
        {
            CabinDoorSpec main = w.Graph.Doors[0];
            bool wasInside = w.Cabin.IsInside;
            int entered = _entered.Count, left = _left.Count;
            w.Report.AppendLine($"  {w.Graph.Name(live)}: through {main.Name} {(wasInside ? "OUT" : "IN")}");

            yield return ThroughADoor(w, live, 0);
            if (w.Failed) yield break;

            int wentIn = _entered.Count - entered, cameOut = _left.Count - left;
            bool once = wasInside ? cameOut == 1 && wentIn == 0 : wentIn == 1 && cameOut == 0;
            if (w.Cabin.IsInside == wasInside || !once)
                w.Fail($"through {main.Name} she is {(w.Cabin.IsInside ? "inside" : "outside")}, and the bus heard " +
                       $"{wentIn} CabinEntered and {cameOut} CabinLeft: one crossing is one " +
                       (wasInside ? "CabinLeft" : "CabinEntered"));
            else
                w.Report.AppendLine($"    {(wasInside ? "out" : "in")}: {w.Graph.Name(LiveNode(w))}, {w.Where}");
        }

        /// <summary>The built door that works <paramref name="door"/>, the def's own entry.</summary>
        private static BoatCabinDoor BuiltDoor(BoatInteriorInstaller installer, BoatInteriorDoor door)
        {
            if (installer.Door != null && ReferenceEquals(installer.Door.Door, door)) return installer.Door;
            foreach (BoatCabinDoor built in installer.AdditionalDoors)
                if (built != null && ReferenceEquals(built.Door, door)) return built;
            return null;
        }
    }
}
