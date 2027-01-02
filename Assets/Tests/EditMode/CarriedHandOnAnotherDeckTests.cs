using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// A hand carried on somebody else's boat (a skipper's pot boat, the arrival's passage): his figure is
    /// drawn over the hull he stands on, and his own boat's deck systems do not wake for a deck that is not
    /// theirs, although the bus says <see cref="ControlMode.OnDeck"/> while he rides.
    /// </summary>
    public class CarriedHandOnAnotherDeckTests
    {
        private const int HullOrder = 5200;
        private const int LowBodyOrder = 10;      // the stand-in rig's fixed order, far under any hull
        private const int HighBodyOrder = 9000;   // a Y-sort that already draws him over her

        private readonly List<Object> _spawned = new();

        private sealed class Cleat : IMooringCleat
        {
            public string Id => "test.cleat";
            public CleatSide Side { get; set; }
            public Vector2 WorldPosition { get; set; }
            public float ElevationMeters => 1f;
        }

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            InteractionGate.Reset();
            MooringCleats.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _spawned) if (o != null) Object.DestroyImmediate(o);
            _spawned.Clear();
            MooringCleats.Clear();
            InteractionGate.Reset();
            CastActionClaim.Reset();
            GameServices.Reset();
        }

        private GameObject NewGo(string name)
        {
            var go = new GameObject(name);
            _spawned.Add(go);
            return go;
        }

        private GameObject Hull(int order)
        {
            GameObject hull = NewGo("NpcHull");
            hull.AddComponent<SortingGroup>().sortingOrder = order;
            return hull;
        }

        private DeckRiderVisual StandInRig(int bodyOrder, out SpriteRenderer body)
        {
            GameObject player = NewGo("Player");
            body = player.AddComponent<SpriteRenderer>();
            body.sortingOrder = bodyOrder;
            player.AddComponent<IsoCharacterSprite>();
            return DeckRiderVisual.EnsureOn(player);
        }

        private static SpriteRenderer RiderRenderer(DeckRiderVisual rider)
            => rider.RiderTransform.GetComponent<SpriteRenderer>();

        // ---- his figure ------------------------------------------------------------------------

        [Test]
        public void CarriedOrder_IsNeverUnderTheHullHeStandsOn_AndNeverBelowHisOwnSort()
        {
            Assert.AreEqual(HullOrder + SortingBands.HullYieldRungs,
                            DeckRiderVisual.CarriedSortingOrder(LowBodyOrder, HullOrder), "lifted over her group");
            Assert.AreEqual(HighBodyOrder, DeckRiderVisual.CarriedSortingOrder(HighBodyOrder, HullOrder),
                            "a sort already over her is kept");
        }

        [Test]
        public void EnsureOn_GivesAStandInRigTheRealRidersChild_Once()
        {
            DeckRiderVisual rider = StandInRig(LowBodyOrder, out SpriteRenderer body);
            Assert.IsNotNull(rider);
            Assert.IsTrue(rider.HasRider, "a rider child is wired");
            Assert.AreEqual(DeckRiderVisual.RiderChildName, rider.RiderTransform.name);
            Assert.IsFalse(RiderRenderer(rider).enabled, "built dark: ashore the body draws as before");
            Assert.AreSame(rider, DeckRiderVisual.EnsureOn(body.gameObject), "idempotent");
            Assert.AreEqual(1, body.GetComponentsInChildren<DeckRiderVisual>().Length);
            Assert.AreEqual(2, body.GetComponentsInChildren<SpriteRenderer>(true).Length, "no second child");
        }

        [Test]
        public void Carried_HisFigureDrawsOverHerGroup_AndHisBodyStandsDown()
        {
            GameObject hull = Hull(HullOrder);
            DeckRiderVisual rider = StandInRig(LowBodyOrder, out SpriteRenderer body);

            rider.Carry(hull.transform, new Vector3(-0.6f, -3.5f, 0.5f), CharacterStance.Balance, 0f, 0f);

            SpriteRenderer drawn = RiderRenderer(rider);
            Assert.IsTrue(rider.IsDrawing && drawn.enabled, "a renderer draws him while he rides");
            Assert.IsFalse(body.enabled, "one figure, not two");
            Assert.AreEqual(hull.GetComponent<SortingGroup>().sortingLayerID, drawn.sortingLayerID);
            Assert.Greater(drawn.sortingOrder, HullOrder, "over her deck: her whole group is under him");
            Assert.AreEqual(HullOrder + SortingBands.HullYieldRungs, drawn.sortingOrder,
                            "and only by her own yield rung: what hides him is her geometry, per pixel");

            rider.Release();
            Assert.IsFalse(drawn.enabled, "set down: the rider goes dark");
            Assert.IsTrue(body.enabled, "and his body draws again");
        }

        [Test]
        public void Carried_ASortAlreadyOverHer_IsLeftAsItWas()
        {
            GameObject hull = Hull(HullOrder);
            DeckRiderVisual rider = StandInRig(HighBodyOrder, out _);
            rider.Carry(hull.transform, Vector3.zero, CharacterStance.Balance, 0f, 0f);
            Assert.AreEqual(HighBodyOrder, RiderRenderer(rider).sortingOrder);
        }

        [Test]
        public void OnHisOwnDeck_ParentedInsideHerGroup_TheMirrorIsUntouched()
        {
            GameObject hull = Hull(HullOrder);
            DeckRiderVisual rider = StandInRig(LowBodyOrder, out SpriteRenderer body);
            body.transform.SetParent(hull.transform, true);   // the switcher's own-boat parenting

            rider.SetMode(ControlMode.OnDeck, hull.transform);
            Assert.AreEqual(LowBodyOrder, RiderRenderer(rider).sortingOrder,
                            "inside her group he already sorts with her; nothing is rewritten");
        }

        // ---- his own boat's deck systems while he rides hers ------------------------------------

        private static readonly ControlModeChanged OnDeck = new ControlModeChanged(ControlMode.OnDeck);
        private static readonly CarriedAboardChanged Carried = new CarriedAboardChanged(true);
        private static readonly CarriedAboardChanged SetDown = new CarriedAboardChanged(false);

        [Test]
        public void TrapHaul_KeysStayDeadOnADeckThatIsNotHis()
        {
            var haul = NewGo("TrapHaul").AddComponent<TrapHaulController>();
            haul.OnCarriedAboardChanged(Carried);
            haul.OnControlModeChanged(OnDeck);
            Assert.IsFalse(haul.GearKeysLive, "carried: his boat's haul keys are dead");
            haul.OnCarriedAboardChanged(SetDown);
            Assert.IsTrue(haul.GearKeysLive, "on his own deck they live again");
        }

        [Test]
        public void PotDeckWork_KeysStayDeadOnADeckThatIsNotHis()
        {
            var work = NewGo("PotDeck").AddComponent<PotDeckWorkController>();
            work.OnCarriedAboardChanged(Carried);
            work.OnControlModeChanged(OnDeck);
            Assert.IsFalse(work.GearKeysLive, "carried: a pot aboard his own boat is not under his hands");
            work.OnCarriedAboardChanged(SetDown);
            Assert.IsTrue(work.GearKeysLive);
        }

        [Test]
        public void DevTrap_KeysStayDeadOnADeckThatIsNotHis()
        {
            var dev = NewGo("DevTrap").AddComponent<DevTrapInput>();
            dev.OnControlModeChanged(OnDeck);
            dev.OnCarriedAboardChanged(Carried);
            Assert.IsFalse(dev.GearKeysLive, "carried: nothing goes over his own boat's side from hers");
            dev.OnCarriedAboardChanged(SetDown);
            Assert.IsTrue(dev.GearKeysLive);
        }

        [Test]
        public void TheRod_CastsFromADeckThatIsNotHis_ButNotOverTheOpeningsLesson()
        {
            GameObject go = NewGo("Rod");
            go.AddComponent<FishingController>();
            var rod = go.AddComponent<DevFishingInput>();
            rod.ConfigureRodGate(requireInHand: false, "tool.rod");
            rod.OnControlModeChanged(OnDeck);
            Assert.IsTrue(rod.FishingLive, "control: on his own deck he may cast");
            rod.OnCarriedAboardChanged(Carried);
            Assert.IsTrue(rod.FishingLive, "carried: one may cast from any deck one stands on");
            GameServices.OpeningCinematicRunning = true;
            Assert.IsFalse(rod.FishingLive, "the opening's lesson has a line of its own on the same key");
            GameServices.OpeningCinematicRunning = false;
            rod.OnCarriedAboardChanged(SetDown);
            Assert.IsTrue(rod.FishingLive);
        }

        [Test]
        public void Mooring_NoCleatIsToHandOnADeckThatIsNotHis()
        {
            var mooring = NewGo("Mooring").AddComponent<MooringController>();
            MooringCleats.Register(new Cleat { Side = CleatSide.Boat, WorldPosition = Vector2.zero });
            mooring.OnControlModeChanged(OnDeck);

            mooring.Tick(0.02f, false, Vector2.zero, false, false, false);
            Assert.IsNotNull(mooring.NearCleat, "control: on his own deck the cleat at his hand is found");

            mooring.OnCarriedAboardChanged(Carried);
            mooring.Tick(0.02f, false, Vector2.zero, false, false, false);
            Assert.IsNull(mooring.NearCleat, "carried: her cleats are not his to work");
            Assert.IsFalse(CastActionClaim.IsClaimed, "and the rope does not hold his cast");
        }
    }
}
