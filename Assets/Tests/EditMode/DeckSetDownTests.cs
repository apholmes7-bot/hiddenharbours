using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>Carried things set down on a boat's deck</b>: the Core seam (<see cref="IDeckSetDown"/> /
    /// <see cref="IDeckSetDownItem"/>), the Boats host that keeps them in the hull's frame and hides them
    /// behind her wheelhouse, and the Player hands that put them there and take them back.
    /// </summary>
    public class DeckSetDownTests
    {
        private readonly List<Object> _spawned = new();

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            Interactables.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            Interactables.Clear();
            GameServices.Reset();
            for (int i = _spawned.Count - 1; i >= 0; i--) if (_spawned[i] != null) Object.DestroyImmediate(_spawned[i]);
            _spawned.Clear();
        }

        // ---- fakes -----------------------------------------------------------------------------------

        /// <summary>A fixed pool with the documented protocol: idempotent claim per owner, refuse past capacity.</summary>
        private sealed class FixedSlots : IDeckOccupantSlots
        {
            private readonly object[] _owners;
            private readonly bool[] _active;
            public FixedSlots(int capacity) { _owners = new object[capacity]; _active = new bool[capacity]; }
            public int Capacity => _owners.Length;
            public int ActiveCount { get { int n = 0; foreach (bool a in _active) if (a) n++; return n; } }
            public int Refused;
            public int Claim(object owner)
            {
                for (int i = 0; i < _owners.Length; i++) if (ReferenceEquals(_owners[i], owner)) return i;
                for (int i = 0; i < _owners.Length; i++) if (_owners[i] == null) { _owners[i] = owner; return i; }
                Refused++;
                return -1;
            }
            public void Release(int slot, object owner)
            {
                if (slot < 0 || slot >= _owners.Length || !ReferenceEquals(_owners[slot], owner)) return;
                _owners[slot] = null;
                _active[slot] = false;
            }
            public void Set(int slot, object owner, Vector3 rigLocalMeters, bool active)
            {
                if (slot < 0 || slot >= _owners.Length || !ReferenceEquals(_owners[slot], owner)) return;
                _active[slot] = active;
            }
            public float OccluderId(int slot) => slot >= 0 && slot < _active.Length && _active[slot] ? (10 + slot) / 255f : 0f;
            public float OccluderIdTop => 30 / 255f;
        }

        /// <summary>A mesh hull as the deck reads it: a continuous heading, an applied attitude, a picture origin.</summary>
        private sealed class Hull : IBoatHullPresenter
        {
            public float Heading;
            public float Elevation = 40f;
            public float Roll, Pitch, Heave;
            public Transform Picture;
            public IDeckOccupantSlots Slots = NoDeckOccupantSlots.Instance;

            public BoatHullVariant Variant => BoatHullVariant.Mesh;
            public float DrawnHeadingDegrees() => Heading;
            public int FacingCellIndex => 0;
            public int FacingCount => 0;
            public bool FacingsAreCounterClockwise => false;
            public float BakeElevationDegrees => Elevation;
            public float WakeSternOffsetMeters => 0f;
            public float WatertightHalfBeamMeters => 0f;
            public float DesignWaterlineMeters => 0f;
            public bool HasRockGrid => false;
            public int RockFrame { get; set; }
            public bool SupportsContinuousRock => true;
            public void SetRockPhaseDegrees(float phaseDegrees) { }
            public float VisualTiltDegrees { get; set; }
            public void SetDisplacedHeaveMeters(float heaveMeters) { }
            public float DrawnRideMeters => 0f;
            public float AppliedRollDegrees => Roll;
            public float AppliedPitchDegrees => Pitch;
            public float AppliedHeaveMeters => Heave;
            public void SetDrawnRideMeters(float rideMeters) { }
            public void SetStormRock(float amplitudeScale, float extraRollDegrees, float extraPitchDegrees) { }
            public void SetDeckOccupant(Vector3 rigLocalMeters, bool active) { }
            public float DeckOccluderId => 0f;
            public IDeckOccupantSlots DeckOccupants => Slots;
            public Transform Visual => Picture;
            public IBoatHullAnchors Anchors => null;
        }

        /// <summary>A thing that can be carried but not set down on a deck (a fish, the bag).</summary>
        private sealed class HandOnly : ICarriable
        {
            public HandOnly(Transform t) { Transform = t; }
            public string DefId => "test.hand_only";
            public bool IsCarriable => true;
            public Transform Transform { get; }
            public int BakedFacings => 0;
            public void ShowFacing(int facingIndex) { }
            public void RideSortingBand(int sortingLayerId, int sortingOrder) { }
            public void OnLifted(ICarrier carrier) { }
            public void OnPlaced() { }
        }

        // ---- fixtures --------------------------------------------------------------------------------

        private sealed class Boat
        {
            public GameObject Root;
            public DeckSetDownHost Deck;
            public Hull Hull;
            public FixedSlots Slots;
            public BoatDeckDef Def;
        }

        /// <summary>A 2 x 4 m flat deck (z 0.5) with a helm station at (0, -1.5).</summary>
        private Boat NewBoat(int slotCapacity)
        {
            var def = ScriptableObject.CreateInstance<BoatDeckDef>();
            _spawned.Add(def);
            def.Areas = new[]
            {
                DeckArea.From("sole", DeckAreaKind.Deck, new[]
                {
                    new Vector3(-1f, -2f, 0.5f), new Vector3(1f, -2f, 0.5f),
                    new Vector3(1f, 2f, 0.5f), new Vector3(-1f, 2f, 0.5f),
                }),
            };
            def.HasHelmStation = true;
            def.HelmStationLocalMeters = new Vector3(0f, -1.5f, 0.5f);

            var root = new GameObject("Boat");
            _spawned.Add(root);
            var picture = new GameObject("Visual");
            picture.transform.SetParent(root.transform, false);
            var slots = new FixedSlots(slotCapacity);
            var hull = new Hull { Picture = picture.transform, Slots = slotCapacity > 0 ? slots : (IDeckOccupantSlots)NoDeckOccupantSlots.Instance };
            var deck = root.AddComponent<DeckSetDownHost>();
            deck.Configure(hull, def);
            return new Boat { Root = root, Deck = deck, Hull = hull, Slots = slots, Def = def };
        }

        private CarryHands Hands()
        {
            CarryHands hands = ToolInHand.Empty(_spawned);
            hands.transform.position = Vector2.zero;
            return hands;
        }

        private CarriableBucket Bucket(Vector2 at, Transform parent = null)
        {
            var go = new GameObject("Bucket");
            _spawned.Add(go);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = at;
            var bucket = go.AddComponent<CarriableBucket>();
            bucket.Configure(20, go.AddComponent<SpriteRenderer>(), "container.bucket#deck-test");
            Interactables.Register(bucket);
            return bucket;
        }

        private CarriableTool Shovel(Vector2 at)
        {
            var def = ScriptableObject.CreateInstance<ToolDef>();
            def.Id = "tool.shovel";
            def.DisplayName = "shovel";
            _spawned.Add(def);
            var go = new GameObject("Shovel");
            _spawned.Add(go);
            go.transform.position = at;
            var tool = go.AddComponent<CarriableTool>();
            tool.Configure(def, go.AddComponent<SpriteRenderer>(), "tool.shovel#deck-test");
            tool.RefreshRegistration();
            return tool;
        }

        private static readonly DeckSetDownTuning Tune = new DeckSetDownTuning(0.35f, 0.3f, 0.55f, 0.3f, 2, 6);

        // ---- the pure rule ---------------------------------------------------------------------------

        [Test]
        public void Rule_refuses_in_the_order_the_player_can_act_on()
        {
            var none = new List<Vector3>();
            Vector3 feet = new Vector3(0.2f, 0.5f, 0.5f);
            Vector2 helm = new Vector2(0f, -1.5f);

            Assert.AreEqual(DeckSetDownRefusal.NoDeck,
                DeckSetDownRule.Check(false, feet, feet, 0.5f, true, helm, none, 12, 1, Tune));
            Assert.AreEqual(DeckSetDownRefusal.OffTheDeck,
                DeckSetDownRule.Check(true, feet, new Vector2(0.2f, 1.0f), 0.5f, true, helm, none, 12, 1, Tune),
                "the nearest deck is half a metre away: he is not standing on it");
            Assert.AreEqual(DeckSetDownRefusal.OffTheDeck,
                DeckSetDownRule.Check(true, feet, feet, 2.5f, true, helm, none, 12, 1, Tune),
                "the deck under him in plan is on another floor (he is in a cabin)");
            Vector3 atHelm = new Vector3(0.1f, -1.3f, 0.5f);
            Assert.AreEqual(DeckSetDownRefusal.AtTheHelm,
                DeckSetDownRule.Check(true, atHelm, atHelm, 0.5f, true, helm, none, 12, 1, Tune));
            var taken = new List<Vector3> { new Vector3(0.25f, 0.45f, 0.5f) };
            Assert.AreEqual(DeckSetDownRefusal.SpotTaken,
                DeckSetDownRule.Check(true, feet, feet, 0.5f, true, helm, taken, 12, 1, Tune));
            Assert.AreEqual(DeckSetDownRefusal.DeckFull,
                DeckSetDownRule.Check(true, feet, feet, 0.5f, true, helm, none, 12, 10, Tune),
                "two positions left, both kept for people");
            Assert.AreEqual(DeckSetDownRefusal.None,
                DeckSetDownRule.Check(true, feet, feet, 0.5f, true, helm, none, 12, 9, Tune));
        }

        [Test]
        public void Rule_a_hull_that_hides_nothing_caps_by_count()
        {
            Assert.IsTrue(DeckSetDownRule.HasRoom(0, 0, 5, Tune));
            Assert.IsFalse(DeckSetDownRule.HasRoom(0, 0, 6, Tune));
        }

        // ---- the host --------------------------------------------------------------------------------

        [Test]
        public void SetDown_lands_at_his_feet_in_the_hull_frame_claims_a_position_and_rides_the_boat()
        {
            Boat boat = NewBoat(12);
            CarryHands hands = Hands();
            var region = new GameObject("Region"); _spawned.Add(region);
            CarriableBucket bucket = Bucket(new Vector2(0.3f, 0f), region.transform);
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(bucket));

            Vector3 feet = new Vector3(0.3f, 0.6f, 0.5f);
            Assert.AreEqual(CarryRefusal.None, hands.TryPlaceOnDeck(bucket, boat.Deck, feet, 0f));

            Assert.IsFalse(hands.IsCarrying, "it left his hand");
            Assert.IsTrue(boat.Deck.Holds(bucket));
            Assert.IsTrue(bucket.OnDeck);
            Assert.AreSame(boat.Root.transform, bucket.transform.parent, "parented to the boat: it crosses regions with her");
            Assert.IsTrue(boat.Deck.TryGetSpot(bucket, out Vector3 spot));
            Assert.AreEqual(feet, spot, "at his feet, which are on the deck");
            Assert.GreaterOrEqual(boat.Deck.SlotOf(bucket), 0, "one occupant position held for it");
            Assert.AreEqual(1, boat.Slots.ActiveCount, "the bucket is standing in it (no rider in this fixture)");
            Assert.AreNotEqual(InteractContext.None, bucket.Contexts & InteractContext.OnDeck,
                               "the deck is offered for the press");
        }

        [Test]
        public void Out_of_occupant_positions_the_set_down_is_refused_and_nothing_moves()
        {
            Boat boat = NewBoat(3);   // 3 positions, 2 kept for people: one bucket fits
            CarryHands hands = Hands();
            CarriableBucket a = Bucket(new Vector2(0.3f, 0f));
            CarriableTool b = Shovel(new Vector2(0.2f, 0f));
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(a));
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(b));

            Assert.AreEqual(CarryRefusal.None, hands.TryPlaceOnDeck(a, boat.Deck, new Vector3(0.5f, 1f, 0.5f), 0f));
            Transform before = b.transform.parent;
            Assert.AreEqual(CarryRefusal.DeckFull, hands.TryPlaceOnDeck(b, boat.Deck, new Vector3(-0.5f, 1f, 0.5f), 0f));
            Assert.IsTrue(CarriedItem.IsHeld(hands, b), "refused: still in his hand");
            Assert.AreSame(before, b.transform.parent, "and not moved");
            Assert.IsFalse(boat.Deck.Holds(b));
            Assert.AreEqual(1, boat.Deck.Count);
            Assert.IsNotNull(CarryMath.Message(CarryRefusal.DeckFull), "the refusal has a plain line");
        }

        [Test]
        public void Hull_with_no_room_at_all_refuses_even_if_a_claim_would_have_been_free_later()
        {
            Boat boat = NewBoat(2);   // fewer than the two kept free
            CarryHands hands = Hands();
            CarriableBucket a = Bucket(new Vector2(0.3f, 0f));
            hands.TryPickUp(a);
            Assert.AreEqual(CarryRefusal.DeckFull, hands.TryPlaceOnDeck(a, boat.Deck, new Vector3(0f, 1f, 0.5f), 0f));
            Assert.AreEqual(0, boat.Slots.Refused, "refused by the rule before any claim is attempted");
        }

        [Test]
        public void Under_way_it_stays_at_its_deck_spot_where_the_hull_is_drawn()
        {
            Boat boat = NewBoat(12);
            CarryHands hands = Hands();
            CarriableBucket bucket = Bucket(new Vector2(0.3f, 0f));
            hands.TryPickUp(bucket);
            Vector3 feet = new Vector3(-0.4f, 1.2f, 0.5f);
            Assert.AreEqual(CarryRefusal.None, hands.TryPlaceOnDeck(bucket, boat.Deck, feet, 0f));

            // Sail 30 m, turn to 120 degrees, roll 9 degrees, pitch 3, heave 0.2 m: the picture moves with her.
            boat.Root.transform.position = new Vector3(30f, -12f, 0f);
            boat.Hull.Picture.position = new Vector3(30f, -11.8f, 0f);
            boat.Hull.Heading = 120f;
            boat.Hull.Roll = 9f;
            boat.Hull.Pitch = 3f;
            boat.Hull.Heave = 0.2f;
            boat.Deck.Draw();

            Assert.IsTrue(boat.Deck.TryGetSpot(bucket, out Vector3 spot));
            Assert.AreEqual(feet, spot, "the deck spot never changes under way");
            Assert.IsTrue(MountedRockPoseMath.TryDrawnPoint(boat.Hull.Picture.position, feet, 120f, 9f, 3f, 0.2f, 40f,
                                                            out Vector2 expected));
            Assert.Less(Vector2.Distance(expected, bucket.transform.position), 1e-4f,
                        "drawn at the hull's drawn point for that spot");

            Assert.IsTrue(boat.Deck.TryGetLevelPoint(bucket, out Vector2 level));
            Vector2 levelExpected = (Vector2)boat.Root.transform.position
                                    + DeckAreaMath.DeckToWorld(new Vector2(feet.x, feet.y), feet.z, 120f, 40f);
            Assert.Less(Vector2.Distance(levelExpected, level), 1e-4f);
            Assert.Less(Vector2.Distance(levelExpected, bucket.WorldPosition), 1e-4f,
                        "interact reach reads the level point, the frame the player's root stands in");
            Assert.Greater(boat.Slots.ActiveCount, 0);
        }

        [Test]
        public void Lifted_off_the_deck_it_goes_back_to_his_right_hand_and_home_to_its_region()
        {
            Boat boat = NewBoat(12);
            CarryHands hands = Hands();
            var region = new GameObject("Region"); _spawned.Add(region);
            CarriableBucket bucket = Bucket(new Vector2(0.3f, 0f), region.transform);
            Material own = bucket.DeckRenderer.sharedMaterial;

            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(bucket));
            CarryHandSide first = hands.Slots.SideOf(bucket);
            Assert.AreEqual(CarryRefusal.None, hands.TryPlaceOnDeck(bucket, boat.Deck, new Vector3(0f, 1f, 0.5f), 0f));
            int slot = boat.Deck.SlotOf(bucket);
            Assert.GreaterOrEqual(slot, 0);

            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(bucket));
            Assert.AreEqual(first, hands.Slots.SideOf(bucket), "back in the hand it was set down from");
            Assert.AreEqual(CarryHandSide.Right, hands.Slots.SideOf(bucket));
            Assert.IsFalse(boat.Deck.Holds(bucket), "the deck gave it up");
            Assert.IsFalse(bucket.OnDeck);
            Assert.AreEqual(0, boat.Slots.ActiveCount, "its occupant position was released");
            Assert.AreSame(own, bucket.DeckRenderer.sharedMaterial, "its own material is back");

            // Set down ashore again: home to the region it came from, not under the boat.
            Assert.AreEqual(CarryRefusal.None, hands.TryPlace(bucket));
            Assert.AreSame(region.transform, bucket.transform.parent);
        }

        [Test]
        public void Aboard_the_free_hand_takes_a_loose_thing_off_the_deck()
        {
            Boat boat = NewBoat(12);
            CarryHands hands = Hands();
            CarriableBucket bucket = Bucket(new Vector2(0.3f, 0f));
            CarriableTool shovel = Shovel(new Vector2(0.2f, 0f));
            hands.TryPickUp(bucket);
            Assert.AreEqual(CarryRefusal.None, hands.TryPlaceOnDeck(bucket, boat.Deck, new Vector3(0f, 1f, 0.5f), 0f));
            hands.TryPickUp(shovel);

            Assert.AreEqual(InteractPriority.Takeable, bucket.Priority,
                            "with the shovel in one hand the bucket on deck outranks setting the shovel down");
            Assert.AreEqual(InteractPriority.Held, shovel.Priority);
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(bucket));
            Assert.IsTrue(CarriedItem.IsHeld(hands, bucket) && CarriedItem.IsHeld(hands, shovel), "one in each hand");
        }

        [Test]
        public void A_thing_that_does_not_go_on_a_deck_stays_in_hand_and_says_so()
        {
            Boat boat = NewBoat(12);
            CarryHands hands = Hands();
            var go = new GameObject("HandOnly"); _spawned.Add(go);
            var thing = new HandOnly(go.transform);
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(thing));
            Assert.AreEqual(CarryRefusal.StaysInHandAboard,
                            hands.TryPlaceOnDeck(thing, boat.Deck, new Vector3(0f, 1f, 0.5f), 0f));
            Assert.IsTrue(CarriedItem.IsHeld(hands, thing));
            Assert.AreEqual(CarryRefusal.NoDeck, CarryMath.From(DeckSetDownRefusal.NoDeck));
        }

        [Test]
        public void Every_deck_refusal_has_a_line()
        {
            foreach (DeckSetDownRefusal r in System.Enum.GetValues(typeof(DeckSetDownRefusal)))
            {
                if (r == DeckSetDownRefusal.None) continue;
                Assert.IsFalse(string.IsNullOrEmpty(CarryMath.Message(CarryMath.From(r))), r.ToString());
            }
            Assert.IsFalse(string.IsNullOrEmpty(CarryMath.Message(CarryRefusal.StaysInHandAboard)));
        }

        [Test]
        public void EnsureOn_is_idempotent_and_found_through_the_core_interface()
        {
            var root = new GameObject("Skinned"); _spawned.Add(root);
            Assert.IsNull(root.GetComponent<IDeckSetDown>());
            DeckSetDownHost a = DeckSetDownHost.EnsureOn(root);
            Assert.AreSame(a, DeckSetDownHost.EnsureOn(root), "idempotent across re-skins");
            Assert.AreSame(a, root.GetComponent<IDeckSetDown>(), "found by the Core interface");
        }
    }
}
