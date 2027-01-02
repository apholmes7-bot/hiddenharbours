using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>What he carries, and what he set down on a deck, survive a save and a load</b> (save v30). Each test
    /// builds a small world (a region with placed things, his hands, a boat), plays it to a state, writes the
    /// save the way the hands and the deck write it, runs it through the file format, then throws the whole
    /// world away and builds it again from scratch, as a load does: placed things back at their scene spots,
    /// empty hands, a bare deck. The restore must then put every thing back where it was, once.
    /// </summary>
    public class CarriedItemsSaveTests
    {
        const string ClamId = "fish.soft_shell_clam";
        const string ShovelId = "tool.test_save.shovel";
        const string PailId = "container.test_save.pail";
        const string ToteId = "container.test_save.tote";
        const string CanId = "fuelstore.test_save.can";
        const string DeckKey = "boat.test_save";

        static readonly Vector2 ShovelSpot = new Vector2(2f, 1f);
        static readonly Vector2 PailSpot = new Vector2(3f, 1f);
        static readonly Vector2 ToteSpot = new Vector2(4f, 1f);
        static readonly Vector2 CanSpot = new Vector2(5f, 1f);

        private readonly List<Object> _assets = new();   // defs, kept across a "load"
        private readonly List<Object> _world = new();    // everything a load throws away
        private ToolDef _shovelDef;
        private FuelContainerDef _canDef;
        private BoatDeckDef _deckDef;

        private sealed class ClamFactory : ICatchItemFactory
        {
            public bool TryCreate(string speciesId, out CatchItem item)
            {
                item = speciesId == ClamId ? Clam(default) : default;
                return speciesId == ClamId;
            }
        }

        static CatchItem Clam(FreshnessState f) =>
            new CatchItem(ClamId, "Soft-shell clam", FishCategory.InshoreGroundfish, 0.05f, 1, 0.3f, 1f, f);

        static FreshnessState Fresh(float spoil, double at) => new FreshnessState(spoil, at, (StorageMode)0);

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            Interactables.Clear();
            SavedCarriables.Reset();
            GameServices.CatchFactory = new ClamFactory();

            _shovelDef = ScriptableObject.CreateInstance<ToolDef>();
            _shovelDef.Id = "tool.shovel";
            _shovelDef.DisplayName = "shovel";
            _assets.Add(_shovelDef);

            _canDef = ScriptableObject.CreateInstance<FuelContainerDef>();
            _canDef.Id = "fuelstore.gas_jerry_s20";
            _canDef.DisplayName = "20 L Gas Can";
            _canDef.Carriable = true;
            _canDef.Facings = 8;
            _canDef.CapacityLitres = 20f;
            _canDef.FillFractions = new[] { 0f, 0.25f, 0.5f, 0.75f, 1f };
            _assets.Add(_canDef);

            _deckDef = ScriptableObject.CreateInstance<BoatDeckDef>();
            _deckDef.Areas = new[]
            {
                DeckArea.From("sole", DeckAreaKind.Deck, new[]
                {
                    new Vector3(-1f, -2f, 0.5f), new Vector3(1f, -2f, 0.5f),
                    new Vector3(1f, 2f, 0.5f), new Vector3(-1f, 2f, 0.5f),
                }),
            };
            _assets.Add(_deckDef);
        }

        [TearDown]
        public void TearDown()
        {
            ThrowTheWorldAway();
            for (int i = _assets.Count - 1; i >= 0; i--) if (_assets[i] != null) Object.DestroyImmediate(_assets[i]);
            _assets.Clear();
            Interactables.Clear();
            SavedCarriables.Reset();
            GameServices.Reset();
        }

        // ---- the world -------------------------------------------------------------------------------

        private sealed class World
        {
            public Transform Region;
            public CarryHands Hands;
            public CarriableTool Shovel;
            public CarriableBucket Pail;
            public CarriableBucket Tote;
            public CarriableFuelContainer Can;
            public GameObject Boat;
            public DeckSetDownHost Deck;
        }

        /// <summary>Build the world as a load finds it: every placed thing at its scene spot, empty hands, a
        /// bare deck. <paramref name="withCan"/> false leaves the can's region "not loaded yet".</summary>
        private World Build(bool withCan = true)
        {
            var w = new World();
            var region = new GameObject("Region"); _world.Add(region);
            w.Region = region.transform;

            w.Hands = ToolInHand.Empty(_world);
            w.Hands.transform.position = Vector2.zero;

            w.Shovel = MakeShovel(w.Region);
            w.Pail = MakeBucket(PailId, PailSpot, 1, w.Region);
            w.Tote = MakeBucket(ToteId, ToteSpot, 2, w.Region);
            if (withCan) w.Can = MakeCan(w.Region);

            w.Boat = new GameObject("Boat"); _world.Add(w.Boat);
            w.Boat.transform.position = new Vector3(10f, -4f, 0f);
            w.Deck = w.Boat.AddComponent<DeckSetDownHost>();
            w.Deck.Configure(null, _deckDef);
            w.Deck.ConfigureDeckKey(DeckKey);
            return w;
        }

        private CarriableTool MakeShovel(Transform region)
        {
            var go = new GameObject("Shovel"); _world.Add(go);
            go.transform.SetParent(region, false);
            go.transform.position = ShovelSpot;
            var tool = go.AddComponent<CarriableTool>();
            tool.Configure(_shovelDef, go.AddComponent<SpriteRenderer>(), ShovelId);
            tool.RefreshRegistration();
            return tool;
        }

        private CarriableBucket MakeBucket(string id, Vector2 at, int hands, Transform region)
        {
            var go = new GameObject(id); _world.Add(go);
            go.transform.SetParent(region, false);
            go.transform.position = at;
            var bucket = go.AddComponent<CarriableBucket>();
            bucket.Configure(20, go.AddComponent<SpriteRenderer>(), id, null, hands);
            Interactables.Register(bucket);
            return bucket;
        }

        private CarriableFuelContainer MakeCan(Transform region)
        {
            var go = new GameObject("Can"); _world.Add(go);
            go.transform.SetParent(region, false);
            go.transform.position = CanSpot;
            var presenter = go.AddComponent<FuelLevelPresenter>();
            presenter.Container = _canDef;
            presenter.Fill = 1f;
            var can = go.AddComponent<CarriableFuelContainer>();
            can.Configure(CanId);
            can.RefreshRegistration();
            return can;
        }

        private void ThrowTheWorldAway()
        {
            for (int i = _world.Count - 1; i >= 0; i--) if (_world[i] != null) Object.DestroyImmediate(_world[i]);
            _world.Clear();
            Interactables.Clear();
        }

        /// <summary>Write the save the way the game does (hands and decks on the snapshot edge) and run it
        /// through the file format, as a write and a later read do.</summary>
        private static SaveData Save(World w, SaveData into = null)
        {
            SaveData save = into ?? SaveMigration.NewGame();
            w.Hands.WriteHeld(save);
            w.Deck.WriteRows(save);
            return SaveSerialization.FromJson(SaveSerialization.ToJson(save));
        }

        /// <summary>The load: the old world is gone, a new one is built at its scene spots, then restored.</summary>
        private World Load(SaveData save, bool withCan = true)
        {
            ThrowTheWorldAway();
            World w = Build(withCan);
            w.Hands.RestoreHeld(save);
            w.Deck.RestoreFromSave(save);
            return w;
        }

        private static float Litres(CarriableFuelContainer can) => can.GetComponent<FuelLevelPresenter>().Litres;

        // ---- each kind, each hand --------------------------------------------------------------------

        public enum Kind { Shovel, Pail, Can, Catch }

        private static void Take(World w, Kind kind)
        {
            switch (kind)
            {
                case Kind.Shovel: Assert.AreEqual(CarryRefusal.None, w.Hands.TryPickUp(w.Shovel)); break;
                case Kind.Pail: Assert.AreEqual(CarryRefusal.None, w.Hands.TryPickUp(w.Pail)); break;
                case Kind.Can: Assert.AreEqual(CarryRefusal.None, w.Hands.TryPickUp(w.Can)); break;
                case Kind.Catch: Assert.IsTrue(w.Hands.TryPutInHand(Clam(Fresh(0.1f, 50d)))); break;
            }
        }

        private static string KindIdOf(Kind kind) => kind switch
        {
            Kind.Shovel => "tool.shovel",
            Kind.Pail => "container.bucket",
            Kind.Can => "fuelstore.gas_jerry_s20",
            _ => ClamId,
        };

        [TestCase(Kind.Shovel, Kind.Pail)]
        [TestCase(Kind.Pail, Kind.Shovel)]
        [TestCase(Kind.Can, Kind.Catch)]
        [TestCase(Kind.Catch, Kind.Can)]
        [TestCase(Kind.Shovel, Kind.Catch)]
        [TestCase(Kind.Catch, Kind.Pail)]
        [TestCase(Kind.Can, Kind.Pail)]
        [TestCase(Kind.Pail, Kind.Can)]
        public void Each_kind_comes_back_in_the_hand_it_was_in(Kind right, Kind left)
        {
            World w = Build();
            Take(w, right);   // empty hands: the first thing goes to the right (no rig, no preference)
            Take(w, left);    // the free hand takes the second
            Assert.AreEqual(KindIdOf(right), w.Hands.Slots.Right.DefId);
            Assert.AreEqual(KindIdOf(left), w.Hands.Slots.Left.DefId);

            World back = Load(Save(w));

            Assert.IsNotNull(back.Hands.Slots.Right, "the right hand holds something again");
            Assert.IsNotNull(back.Hands.Slots.Left, "the left hand holds something again");
            Assert.AreEqual(KindIdOf(right), back.Hands.Slots.Right.DefId);
            Assert.AreEqual(KindIdOf(left), back.Hands.Slots.Left.DefId);
            Assert.AreEqual(0, back.Hands.WaitingRestores);
            foreach (ICarriable held in new[] { back.Hands.Slots.Right, back.Hands.Slots.Left })
                Assert.AreSame(back.Hands.transform, held.Transform.parent, "in his hand, not at a scene spot");
        }

        [Test]
        public void A_placed_thing_comes_back_as_THAT_thing_lifted_from_its_scene_spot()
        {
            World w = Build();
            w.Hands.TryPickUp(w.Shovel);

            World back = Load(Save(w));

            Assert.AreSame(back.Shovel, back.Hands.Slots.Right, "the region's own shovel, not a second one");
            Assert.IsTrue(back.Shovel.IsCarried);
            Assert.AreNotSame(back.Region, back.Shovel.transform.parent, "no longer standing at its scene spot");

            // Set down ashore again, it goes home to its region (the remembered parent survived the load).
            Assert.AreEqual(CarryRefusal.None, back.Hands.TryPlace(back.Shovel));
            Assert.AreSame(back.Region, back.Shovel.transform.parent);
        }

        [Test]
        public void Things_from_a_bigger_deck_come_aboard_the_small_one_apart_and_with_their_contents()
        {
            World w = Build();
            Assert.IsTrue(w.Pail.TryAdd(Clam(Fresh(0.1f, 100d))));
            Assert.AreEqual(DeckSetDownRefusal.None, w.Deck.TryPlace(w.Pail, new Vector3(0f, 0f, 0.5f), 0f, w.Region));
            Assert.AreEqual(DeckSetDownRefusal.None, w.Deck.TryPlace(w.Shovel, new Vector3(0f, 1.5f, 0.5f), 0f, w.Region));
            SaveData save = Save(w);
            foreach (DeckItemDto row in save.DeckItems) { row.X = 0.3f; row.Y = -6f; row.Z = 1.2f; }

            World back = Load(save);

            Assert.IsTrue(back.Deck.TryGetSpot(back.Pail, out Vector3 pail));
            Assert.IsTrue(back.Deck.TryGetSpot(back.Shovel, out Vector3 shovel));
            foreach (Vector3 at in new[] { pail, shovel })
            {
                Assert.That(at.x, Is.InRange(-1.001f, 1.001f));
                Assert.That(at.y, Is.InRange(-2.001f, 2.001f), "aboard, not over the side");
                Assert.AreEqual(0.5f, at.z, 1e-4f, "on her own floor");
            }
            Assert.Greater(Vector2.Distance(pail, shovel), 0.1f, "not one inside the other");
            Assert.AreEqual(1, back.Pail.UsedUnits);
        }

        // ---- contents ----------------------------------------------------------------------------------

        [Test]
        public void A_pail_of_clams_comes_back_with_every_clam_and_its_freshness()
        {
            World w = Build();
            Assert.IsTrue(w.Pail.TryAdd(Clam(Fresh(0.10f, 100d))));
            Assert.IsTrue(w.Pail.TryAdd(Clam(Fresh(0.10f, 100d))));
            Assert.IsTrue(w.Pail.TryAdd(Clam(Fresh(0.35f, 2500.5d))));
            w.Hands.TryPickUp(w.Shovel);
            w.Hands.TryPickUp(w.Pail);

            World back = Load(Save(w));

            Assert.AreSame(back.Pail, back.Hands.Slots.Left);
            Assert.AreEqual(3, back.Pail.UsedUnits);
            Assert.AreEqual(0.10f, back.Pail.Items[0].Freshness.SpoilAccrued, 1e-6f);
            Assert.AreEqual(100d, back.Pail.Items[1].Freshness.LastSettleGameSeconds);
            Assert.AreEqual(0.35f, back.Pail.Items[2].Freshness.SpoilAccrued, 1e-6f);
            Assert.AreEqual(2500.5d, back.Pail.Items[2].Freshness.LastSettleGameSeconds);
        }

        [Test]
        public void A_fuel_can_comes_back_with_its_litres()
        {
            World w = Build();
            w.Can.GetComponent<FuelLevelPresenter>().Fill = 0.375f;   // 7.5 L of 20
            w.Hands.TryPickUp(w.Can);

            World back = Load(Save(w));

            Assert.AreSame(back.Can, back.Hands.Slots.Right);
            Assert.AreEqual(7.5f, Litres(back.Can), 1e-4f);
        }

        [Test]
        public void A_held_catch_comes_back_without_being_landed_again()
        {
            World w = Build();
            Assert.IsTrue(w.Hands.TryPutInHand(Clam(Fresh(0.2f, 777.25d))));
            SaveData save = Save(w);

            int landed = 0, caught = 0;
            void OnLanded(CatchLanded _) => landed++;
            void OnCaught(FishCaught _) => caught++;
            EventBus.Subscribe<CatchLanded>(OnLanded);
            EventBus.Subscribe<FishCaught>(OnCaught);
            try
            {
                World back = Load(save);
                Assert.IsTrue(back.Hands.TryPeekHand(out CatchItem item));
                Assert.AreEqual(ClamId, item.SpeciesId);
                Assert.AreEqual(0.2f, item.Freshness.SpoilAccrued, 1e-6f);
                Assert.AreEqual(777.25d, item.Freshness.LastSettleGameSeconds);
            }
            finally
            {
                EventBus.Unsubscribe<CatchLanded>(OnLanded);
                EventBus.Unsubscribe<FishCaught>(OnCaught);
            }
            Assert.AreEqual(0, landed, "not landed a second time");
            Assert.AreEqual(0, caught, "not counted into a hold a second time");
        }

        [Test]
        public void A_two_handed_tote_comes_back_across_both_hands()
        {
            World w = Build();
            Assert.IsTrue(w.Tote.TryAdd(Clam(Fresh(0f, 10d))));
            Assert.AreEqual(CarryRefusal.None, w.Hands.TryPickUp(w.Tote));
            Assert.IsTrue(w.Hands.Slots.SpansBoth);

            SaveData save = Save(w);
            Assert.AreEqual(1, save.HeldItems.Count, "one row for both hands");
            Assert.AreEqual((int)CarryHandSide.Both, save.HeldItems[0].Hand);

            World back = Load(save);

            Assert.IsTrue(back.Hands.Slots.SpansBoth);
            Assert.AreSame(back.Tote, back.Hands.Slots.Left);
            Assert.AreEqual(1, back.Tote.UsedUnits);
        }

        // ---- the deck ----------------------------------------------------------------------------------

        [Test]
        public void Things_on_a_deck_come_back_at_their_spot_and_bearing_with_their_contents()
        {
            World w = Build();
            w.Pail.TryAdd(Clam(Fresh(0.05f, 60d)));
            w.Pail.TryAdd(Clam(Fresh(0.05f, 60d)));
            w.Can.GetComponent<FuelLevelPresenter>().Fill = 0.5f;
            var pailSpot = new Vector3(0.3f, 0.6f, 0.5f);
            var canSpot = new Vector3(-0.4f, 1.2f, 0.5f);

            w.Hands.TryPickUp(w.Pail);
            Assert.AreEqual(CarryRefusal.None, w.Hands.TryPlaceOnDeck(w.Pail, w.Deck, pailSpot, 40f));
            w.Hands.TryPickUp(w.Can);
            Assert.AreEqual(CarryRefusal.None, w.Hands.TryPlaceOnDeck(w.Can, w.Deck, canSpot, -90f));
            Assert.AreEqual(2, w.Deck.Count);

            SaveData save = Save(w);
            Assert.AreEqual(0, save.HeldItems.Count);
            Assert.AreEqual(2, save.DeckItems.Count);

            World back = Load(save);

            Assert.AreEqual(2, back.Deck.Count);
            Assert.IsTrue(back.Deck.Holds(back.Pail) && back.Deck.Holds(back.Can));
            Assert.IsTrue(back.Deck.TryGetSpot(back.Pail, out Vector3 p));
            Assert.AreEqual(pailSpot, p);
            Assert.IsTrue(back.Deck.TryGetBearing(back.Pail, out float pb));
            Assert.AreEqual(40f, pb);
            Assert.IsTrue(back.Deck.TryGetSpot(back.Can, out Vector3 c));
            Assert.AreEqual(canSpot, c);
            Assert.IsTrue(back.Deck.TryGetBearing(back.Can, out float cb));
            Assert.AreEqual(-90f, cb);
            Assert.IsTrue(back.Pail.OnDeck && back.Can.OnDeck);
            Assert.AreSame(back.Boat.transform, back.Pail.transform.parent, "riding the boat, not at a scene spot");
            Assert.AreEqual(2, back.Pail.UsedUnits);
            Assert.AreEqual(10f, Litres(back.Can), 1e-4f);

            // Lifted off the deck after the load, it goes home to its region when set down ashore.
            Assert.AreEqual(CarryRefusal.None, back.Hands.TryPickUp(back.Pail));
            Assert.IsFalse(back.Deck.Holds(back.Pail));
            Assert.AreEqual(CarryRefusal.None, back.Hands.TryPlace(back.Pail));
            Assert.AreSame(back.Region, back.Pail.transform.parent);
        }

        [Test]
        public void Lifting_a_thing_off_the_deck_takes_it_off_the_decks_rows_at_once()
        {
            World w = Build();
            SaveData live = SaveMigration.NewGame();
            GameServices.Save = new FakeSave(live);

            w.Hands.TryPickUp(w.Pail);
            w.Hands.TryPlaceOnDeck(w.Pail, w.Deck, new Vector3(0f, 1f, 0.5f), 0f);
            Assert.AreEqual(1, CarriedItemRows.OnDeck(live, DeckKey).Count, "written when set down");

            w.Hands.TryPickUp(w.Pail);
            Assert.AreEqual(0, CarriedItemRows.OnDeck(live, DeckKey).Count, "gone from the deck when lifted");
        }

        /// <summary>The ice box has a new place in her. What an older save has in it is still in it, and a bucket the
        /// save has standing there comes out beside it, with its catch; whichever of the two is there first.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void An_older_save_keeps_what_is_in_the_ice_box_and_what_stood_where_it_now_stands(bool boxFirst)
        {
            World old = Build();
            Assert.IsTrue(old.Pail.TryAdd(Clam(Fresh(0.05f, 60d))));
            old.Hands.TryPickUp(old.Pail);
            Assert.AreEqual(CarryRefusal.None, old.Hands.TryPlaceOnDeck(old.Pail, old.Deck, new Vector3(0.1f, -0.2f, 0.5f), 0f));
            SaveData save = SaveMigration.NewGame();
            HoldCatchCodec.Capture(new List<CatchItem> { Clam(Fresh(0.10f, 100d)), Clam(Fresh(0.35f, 200d)) },
                                   save.BoatHoldCatch ??= new List<HeldCatchDto>());
            save = Save(old, save);

            ThrowTheWorldAway();
            World w = Build();
            GameServices.Save = new FakeSave(save);
            var dory = UnityEditor.AssetDatabase.LoadAssetAtPath<BoatHullDef>("Assets/_Project/Data/Boats/Dory.asset");
            var hold = w.Boat.AddComponent<ShipHold>();
            if (!boxFirst) w.Deck.RestoreFromSave(save);
            Call(hold, "OnGameLoaded", new GameLoaded());
            hold.SetHull(dory);
            var presenter = w.Boat.AddComponent<DeckContainerPresenter>();
            Call(presenter, "Awake");
            presenter.Refresh();
            if (boxFirst) w.Deck.RestoreFromSave(save);

            Assert.AreEqual(2, hold.UsedUnits, "what lay in the box lies in it");
            Assert.AreEqual(0.35f, hold.Items[1].Freshness.SpoilAccrued, 1e-4f, "as fresh as it was");
            Assert.IsTrue(w.Deck.Holds(w.Pail));
            Assert.AreEqual(1, w.Pail.UsedUnits, "with its catch");
            Assert.IsTrue(w.Deck.TryGetSpot(w.Pail, out Vector3 at));
            Assert.AreEqual(0.1f, at.x, 1e-4f);
            Assert.GreaterOrEqual(Mathf.Abs(at.y - dory.DeckContainerOffset.y), dory.DeckContainer.AboardHalfSizeMeters.y + 0.1f, "beside the box, not in it");
        }

        private static void Call(object on, string method, params object[] with)
            => on.GetType().GetMethod(method, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(on, with);

        // ---- one thing, one place ----------------------------------------------------------------------

        [Test]
        public void A_thing_held_or_on_deck_is_not_also_at_its_scene_spot_and_a_second_copy_is_refused()
        {
            World w = Build();
            w.Hands.TryPickUp(w.Shovel);
            w.Hands.TryPickUp(w.Pail);
            w.Hands.TryPlaceOnDeck(w.Pail, w.Deck, new Vector3(0f, 1f, 0.5f), 0f);

            World back = Load(Save(w));

            Assert.IsTrue(back.Shovel.AwayFromItsSpot);
            Assert.IsTrue(back.Pail.AwayFromItsSpot);
            Assert.IsTrue(SavedCarriables.TryGet(ShovelId, out ISavedCarriable s) && ReferenceEquals(s, back.Shovel));
            Assert.IsTrue(SavedCarriables.TryGet(PailId, out ISavedCarriable p) && ReferenceEquals(p, back.Pail));

            // The region is loaded again while they are away: its copies are second copies.
            CarriableTool shovelCopy = MakeShovel(back.Region);
            CarriableBucket pailCopy = MakeBucket(PailId, PailSpot, 1, back.Region);
            Assert.IsFalse(SavedCarriables.Register(shovelCopy), "the region's copy of a held shovel must go");
            Assert.IsFalse(SavedCarriables.Register(pailCopy), "the region's copy of a pail on deck must go");
            Assert.IsTrue(SavedCarriables.TryGet(ShovelId, out s) && ReferenceEquals(s, back.Shovel), "the held one keeps the id");
        }

        [Test]
        public void A_thing_neither_held_nor_on_deck_stays_at_its_scene_spot()
        {
            World w = Build();
            w.Hands.TryPickUp(w.Shovel);

            World back = Load(Save(w));

            Assert.IsFalse(back.Pail.AwayFromItsSpot);
            Assert.AreSame(back.Region, back.Pail.transform.parent);
            Assert.AreEqual((Vector3)PailSpot, back.Pail.transform.position);
            Assert.AreSame(back.Region, back.Can.transform.parent);
            Assert.AreEqual((Vector3)CanSpot, back.Can.transform.position);
            Assert.AreEqual(0, back.Deck.Count);
        }

        [Test]
        public void Two_round_trips_are_stable_nothing_lost_nothing_doubled()
        {
            World w = Build();
            w.Pail.TryAdd(Clam(Fresh(0.1f, 5d)));
            w.Hands.TryPickUp(w.Shovel);
            w.Hands.TryPickUp(w.Pail);
            w.Can.GetComponent<FuelLevelPresenter>().Fill = 0.25f;
            w.Hands.TryPlace(w.Shovel);                                         // put the shovel down ashore,
            w.Hands.TryPickUp(w.Can);                                           // take the can,
            w.Hands.TryPlaceOnDeck(w.Can, w.Deck, new Vector3(0.2f, 0.8f, 0.5f), 15f);   // stand it on deck
            w.Hands.TryPickUp(w.Shovel);                                        // and the shovel again

            SaveData first = Save(w);
            string firstJson = SaveSerialization.ToJson(first);

            World once = Load(first);
            SaveData second = Save(once);
            string secondJson = SaveSerialization.ToJson(second);
            Assert.AreEqual(firstJson, secondJson, "save -> load -> save writes the same file");

            World twice = Load(second);
            Assert.AreEqual(secondJson, SaveSerialization.ToJson(Save(twice)), "and again");
            Assert.AreEqual(2, CountHeld(twice), "two things in his hands, no more");
            Assert.AreEqual(1, twice.Deck.Count, "one thing on deck, no more");
            Assert.AreEqual(1, twice.Pail.UsedUnits);
            Assert.AreEqual(5f, Litres(twice.Can), 1e-4f);
        }

        private static int CountHeld(World w)
        {
            CarriedItem.Both(w.Hands, out ICarriable a, out ICarriable b);
            return (a != null ? 1 : 0) + (b != null ? 1 : 0);
        }

        // ---- a region that is not loaded yet -----------------------------------------------------------

        [Test]
        public void A_held_thing_whose_region_is_not_loaded_waits_is_still_saved_and_comes_when_it_loads()
        {
            World w = Build();
            w.Can.GetComponent<FuelLevelPresenter>().Fill = 0.5f;
            w.Hands.TryPickUp(w.Can);
            SaveData save = Save(w);

            World back = Load(save, withCan: false);
            Assert.IsNull(back.Hands.Slots.Right);
            Assert.AreEqual(1, back.Hands.WaitingRestores, "waiting for its region");

            SaveData meanwhile = Save(back);
            Assert.AreEqual(1, meanwhile.HeldItems.Count, "a save before the region loads keeps the row");
            Assert.AreEqual(CanId, meanwhile.HeldItems[0].InstanceId);
            Assert.AreEqual(10f, meanwhile.HeldItems[0].Litres, 1e-4f);

            back.Can = MakeCan(back.Region);   // the region loads
            back.Hands.KeepWaitingHeld();
            Assert.AreSame(back.Can, back.Hands.Slots.Right);
            Assert.AreEqual(10f, Litres(back.Can), 1e-4f);
            Assert.AreEqual(0, back.Hands.WaitingRestores);
        }

        [Test]
        public void A_waiting_hand_row_is_let_go_when_he_fills_that_hand()
        {
            World w = Build();
            w.Hands.TryPickUp(w.Can);
            World back = Load(Save(w), withCan: false);
            Assert.AreEqual(1, back.Hands.WaitingRestores);

            back.Hands.TryPickUp(back.Shovel);   // the right hand is his again
            back.Hands.KeepWaitingHeld();
            Assert.AreEqual(0, back.Hands.WaitingRestores);

            back.Can = MakeCan(back.Region);
            back.Hands.KeepWaitingHeld();
            Assert.AreSame(back.Region, back.Can.transform.parent, "it stays at its scene spot");
            Assert.AreEqual(1, Save(back).HeldItems.Count, "only the shovel is written");
        }

        [Test]
        public void A_deck_thing_whose_region_is_not_loaded_waits_is_still_saved_and_comes_when_it_loads()
        {
            World w = Build();
            w.Hands.TryPickUp(w.Can);
            w.Hands.TryPlaceOnDeck(w.Can, w.Deck, new Vector3(0.1f, 0.5f, 0.5f), 30f);
            SaveData save = Save(w);

            World back = Load(save, withCan: false);
            Assert.AreEqual(0, back.Deck.Count);
            Assert.AreEqual(1, back.Deck.WaitingRestores);
            Assert.AreEqual(1, Save(back).DeckItems.Count, "a save before the region loads keeps the row");

            back.Can = MakeCan(back.Region);
            back.Deck.KeepWaiting();
            Assert.IsTrue(back.Deck.Holds(back.Can));
            Assert.IsTrue(back.Deck.TryGetBearing(back.Can, out float bearing));
            Assert.AreEqual(30f, bearing);
        }

        [Test]
        public void An_older_save_with_no_rows_leaves_hands_empty_and_everything_at_its_spot()
        {
            SaveData v29 = SaveSerialization.FromJson("{\"SchemaVersion\":29,\"WorldSeed\":5}");
            World back = Load(v29);
            Assert.IsTrue(back.Hands.Slots.IsEmpty);
            Assert.AreEqual(0, back.Deck.Count);
            Assert.AreSame(back.Region, back.Shovel.transform.parent);
        }

        private sealed class FakeSave : ISaveService
        {
            public FakeSave(SaveData data) { Current = data; }
            public SaveData Current { get; }
            public bool GetFlag(string key) => false;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }
    }
}
