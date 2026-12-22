using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.Economy;
using HiddenHarbours.Fishing;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>What he carries and what he set down on a deck come back after a real save and a real reload</b>
    /// (save v30), through the live lifecycle: the components wake, enable and subscribe as they do in play,
    /// a real <see cref="SaveService"/> writes the file on the snapshot edge, the whole world is thrown away,
    /// a second service reads the file from disk, the world is built again at its scene spots and the load
    /// signal puts everything back. A test fixture (a region object, hands, a bare boat), not a region scene.
    ///
    /// <para>The save file lives in this run's own folder under the runner's redirect
    /// (<see cref="TestRunSave"/>); the test fails closed before any write if that redirect is missing.</para>
    /// </summary>
    public class CarriedItemsSavePlayTests
    {
        const string ClamId = "fish.soft_shell_clam";
        const string ShovelId = "tool.play_save.shovel";
        const string PailId = "container.play_save.pail";
        const string CanId = "fuelstore.play_save.can";
        const string DeckKey = "boat.play_save";

        static readonly Vector3 CanDeckSpot = new Vector3(0.3f, 0.9f, 0.5f);
        const float CanBearing = 35f;

        private readonly List<Object> _assets = new();
        private readonly List<Object> _world = new();
        private ISaveService _previousSave;
        private string _path;
        private ToolDef _shovelDef;
        private FuelContainerDef _canDef;
        private BoatDeckDef _deckDef;

        private sealed class ClamFactory : ICatchItemFactory
        {
            public bool TryCreate(string speciesId, out CatchItem item)
            {
                item = speciesId == ClamId ? Clam(0f, 0d) : default;
                return speciesId == ClamId;
            }
        }

        static CatchItem Clam(float spoil, double at) =>
            new CatchItem(ClamId, "Soft-shell clam", FishCategory.InshoreGroundfish, 0.05f, 1, 0.3f, 1f,
                          new FreshnessState(spoil, at, (StorageMode)0));

        private sealed class World
        {
            public Transform Region;
            public CarryHands Hands;
            public CarriableTool Shovel;
            public CarriableBucket Pail;
            public CarriableFuelContainer Can;
            public GameObject Boat;
            public DeckSetDownHost Deck;
        }

        [SetUp]
        public void SetUp()
        {
            _previousSave = GameServices.Save;
            Interactables.Clear();
            InteractionGate.Reset();
            SavedCarriables.Reset();
            ShellFlow.Reset();
            GameServices.CatchFactory = new ClamFactory();

            // Fail closed: the run's redirect must be in place, and this case's file goes beside it.
            string runPath = System.Environment.GetEnvironmentVariable(SaveStore.TestRunSaveVariable);
            Assert.That(runPath, Is.Not.Null.And.Not.Empty, "the runner's save redirect is armed");
            string runDir = Path.GetDirectoryName(Path.GetFullPath(runPath));
            Assert.That(Path.GetDirectoryName(runDir), Is.EqualTo(TestRunSave.RunsRoot));
            _path = Path.Combine(runDir, "carried-items-" + Guid.NewGuid().ToString("N") + ".json");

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
            GameServices.Save = _previousSave;
            GameServices.CatchFactory = null;
            SavedCarriables.Reset();
            Interactables.Clear();
            InteractionGate.Reset();
            ShellFlow.Reset();
            if (!string.IsNullOrEmpty(_path))
                foreach (string f in new[] { _path, _path + ".tmp", _path + ".bak" })
                    if (File.Exists(f)) File.Delete(f);
        }

        /// <summary>A real save service on this case's file; its host is never enabled, so it never claims
        /// the bootstrap's place, and it reads the file now (the load on launch).</summary>
        private SaveService OpenService()
        {
            var host = new GameObject("SaveService(" + nameof(CarriedItemsSavePlayTests) + ")");
            host.SetActive(false);
            _world.Add(host);
            var service = host.AddComponent<SaveService>();
            service.Open(_path);
            Assert.That(service.SavePath, Is.EqualTo(_path), "writes go to this case's file only");
            GameServices.Save = service;
            return service;
        }

        /// <summary>The world as a load finds it: every placed thing at its scene spot, empty hands, a bare deck.</summary>
        private World Build()
        {
            var w = new World();
            var region = new GameObject("Region"); _world.Add(region);
            w.Region = region.transform;

            var handsGo = new GameObject("Player(hands)"); _world.Add(handsGo);
            handsGo.AddComponent<SpriteRenderer>();
            w.Hands = handsGo.AddComponent<CarryHands>();

            var shovelGo = new GameObject("Shovel"); _world.Add(shovelGo);
            shovelGo.transform.SetParent(w.Region, false);
            shovelGo.transform.position = new Vector3(2f, 1f, 0f);
            w.Shovel = shovelGo.AddComponent<CarriableTool>();
            w.Shovel.Configure(_shovelDef, shovelGo.AddComponent<SpriteRenderer>(), ShovelId);
            w.Shovel.RefreshRegistration();

            var pailGo = new GameObject("Pail"); _world.Add(pailGo);
            pailGo.transform.SetParent(w.Region, false);
            pailGo.transform.position = new Vector3(3f, 1f, 0f);
            w.Pail = pailGo.AddComponent<CarriableBucket>();
            w.Pail.Configure(20, pailGo.AddComponent<SpriteRenderer>(), PailId, null, 1);
            Interactables.Register(w.Pail);

            var canGo = new GameObject("Can"); _world.Add(canGo);
            canGo.transform.SetParent(w.Region, false);
            canGo.transform.position = new Vector3(4f, 1f, 0f);
            var presenter = canGo.AddComponent<FuelLevelPresenter>();
            presenter.Container = _canDef;
            presenter.Fill = 1f;
            w.Can = canGo.AddComponent<CarriableFuelContainer>();
            w.Can.Configure(CanId);
            w.Can.RefreshRegistration();

            w.Boat = new GameObject("Boat"); _world.Add(w.Boat);
            w.Boat.transform.position = new Vector3(10f, -4f, 0f);
            w.Deck = w.Boat.AddComponent<DeckSetDownHost>();
            w.Deck.Configure(null, _deckDef);
            w.Deck.ConfigureDeckKey(DeckKey);
            return w;
        }

        private void ThrowTheWorldAway()
        {
            // Immediate, so every OnDestroy (the id registry, the bus subscriptions) has run before the rebuild.
            for (int i = _world.Count - 1; i >= 0; i--) if (_world[i] != null) Object.DestroyImmediate(_world[i]);
            _world.Clear();
            Interactables.Clear();
        }

#if UNITY_EDITOR
        sealed class LowWater : ITidalTerrain, IEnvironmentService
        {
            public int WorldSeed => 1;
            public TideProfile ActiveTideProfile { get; set; }
            public float ElevationAt(Vector2 pos) => 1f;
            public float TideHeightAt(double seconds) => 0f;
            public float WaterLevelAt(double seconds) => 0f;
            public EnvironmentSample Sample() => default;
        }

        static T Data<T>(string path) where T : Object =>
            UnityEditor.AssetDatabase.LoadAssetAtPath<T>("Assets/_Project/Data/" + path + ".asset");

        sealed class SaleSpecies : ICatchItemFactory
        {
            public readonly FishSpeciesDef Clams = Data<FishSpeciesDef>("Fish/SoftShellClam");
            public readonly FishSpeciesDef Cod = Data<FishSpeciesDef>("Fish/AtlanticCod");

            public bool TryCreate(string id, out CatchItem item)
            {
                var def = id == Cod.Id ? Cod : Clams;
                item = new CatchItem(def.Id, def.DisplayName, def.Category, def.MinWeightKg, def.BaseValue,
                    def.SupplyElasticity, def.SpoilPerDay, Freshness.Landed(0));
                return def.Id == id;
            }
        }

        static void Wire(Component component, string field, object value) =>
            component.GetType().GetField(field, System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance).SetValue(component, value);

        private WharfSellPoint Store(World w)
        {
            var counter = new GameObject("Store");
            _world.Add(counter);
            counter.SetActive(false);
            var market = counter.AddComponent<Market>();
            market.Configure(Data<GameConfig>("Config/GameConfig"), MarketId.StPetersStore);
            var buyer = counter.AddComponent<FishBuyer>();
            Wire(buyer, "_market", market);
            var point = counter.AddComponent<WharfSellPoint>();
            Wire(point, "_buyer", buyer);
            Wire(point, "_holdProvider", w.Hands.gameObject);
            Wire(point, "_walletProvider", w.Hands.gameObject);
            counter.SetActive(true);
            return point;
        }

        private World BuildSaleWorld(SaveService service)
        {
            World w = Build();
            GameServices.PlayerTransform = w.Hands.transform;
            GameServices.Wallet = w.Hands.gameObject.AddComponent<PlayerWallet>();
            w.Hands.gameObject.AddComponent<LicenseService>();
            var belt = w.Hands.gameObject.AddComponent<ClamBucket>();
            belt.Configure(w.Pail.CapacityUnits, false);
            var hold = w.Boat.AddComponent<ShipHold>();
            hold.SetHull(Data<BoatHullDef>("Boats/Dory"));
            SaveRestore.ApplyToLiveServices(service.Current, null, GameServices.Wallet, GameServices.Licenses);
            return w;
        }

        private World ReloadSaleWorld(out SaveService service)
        {
            GameServices.Save.Save();
            ThrowTheWorldAway();
            SavedCarriables.Reset();
            service = OpenService();
            Assert.IsTrue(service.LoadedExistingSave);
            return BuildSaleWorld(service);
        }

        [Test]
        public void NewGame_DoesNotInheritTheLastSlotsGroundCatch()
        {
            var service = OpenService();
            var w = Build();
            Assert.IsTrue(w.Pail.TryAdd(Clam(0f, 0d)));
            service.Save();
            Assert.AreEqual(1, StoredContainers.CatchIn(service.Current, PailId).Count);
            service.BeginNewGame();
            EventBus.Publish(new GameLoaded());
            Assert.AreEqual(0, w.Pail.UsedUnits);
            service.Save();
            Assert.IsNull(StoredContainers.CatchIn(SaveStore.Read(_path), PailId));
        }

        [TestCase("dug", 1)]
        [TestCase("fish", 1)]
        [TestCase("beach", 0)]
        [TestCase("full", 20)]
        [TestCase("mixed", 3)]
        public void StoreSale_PreservesCustodyAndPaysOnceAcrossReloads(string delivery, int expected)
        {
            var terrain = GameServices.TidalTerrain;
            var environment = GameServices.Environment;
            var wallet = GameServices.Wallet;
            var player = GameServices.PlayerTransform;
            var licenses = GameServices.Licenses;
            var belt = GameServices.PlayerHold;
            try
            {
                var water = new LowWater();
                GameServices.Environment = water;
                GameServices.TidalTerrain = water;
                var species = new SaleSpecies();
                GameServices.CatchFactory = species;
                SaveService service = OpenService();
                service.BeginNewGame();
                service.Current.OwnedGear.Add("gear.shovel");
                service.Current.OwnedLicenses.Add("license.clam");
                service.Current.OwnedLicenses.Add("license.cod");
                World w = BuildSaleWorld(service);
                int initial = GameServices.Wallet.Money;
                if (delivery == "fish")
                {
                    var hold = w.Boat.GetComponent<ShipHold>();
                    Assert.IsTrue(species.TryCreate(species.Cod.Id, out CatchItem fish));
                    Assert.IsTrue(hold.TryAdd(fish));
                    Assert.IsTrue(hold.TryAdd(fish));
                    Assert.AreEqual(0, Store(w).SellOverTheCounter(), "the store cannot reach the boat");
                    w.Hands.transform.SetParent(w.Boat.transform);
                    var tray = w.Boat.GetComponent<DeckIceBox>();
                    tray.SetLid(false);
                    var actor = new InteractActor(tray.WorldPosition, Vector2.zero, InteractContext.OnDeck);
                    Assert.AreEqual(2, tray.ActionCount);
                    tray.Interact(actor, 1);
                    Assert.IsTrue(w.Hands.TryPeekHand(out _));
                    tray.Interact(actor, 1); // occupied hands must leave the second fish aboard
                    Assert.AreEqual(1, hold.UsedUnits);
                    w.Hands.transform.SetParent(null);
                }
                else
                {
                    Assert.AreEqual(CarryRefusal.None, w.Hands.TryPickUp(w.Shovel));
                    Assert.AreEqual(CarryRefusal.None, w.Hands.TryPickUp(w.Pail));
                    var hole = w.Region.gameObject.AddComponent<ClamDig>();
                    hole.Configure(species.Clams, GameServices.PlayerHold, w.Region, "gear.shovel", water.WorldSeed);
                    hole.ConfigureInteract("fixture.store_sale", ToolDef.ShovelId);
                    Assert.IsTrue(hole.TryDig());
                    Assert.IsTrue(w.Hands.TryPeekHand(out CatchItem clam));
                    w.Pail.Interact(default);
                    Assert.AreEqual(1, w.Pail.UsedUnits);
                    if (delivery == "beach") Assert.AreEqual(CarryRefusal.None, w.Hands.TryPlace(w.Pail));
                    if (delivery == "full")
                        while (w.Pail.UsedUnits < w.Pail.CapacityUnits) Assert.IsTrue(w.Pail.TryAdd(clam));
                    if (delivery == "mixed")
                    {
                        Assert.IsTrue(w.Pail.TryAdd(clam.WithFreshness(new FreshnessState(1f, 0d, StorageMode.Ambient))));
                        Assert.IsTrue(GameServices.PlayerHold.TryAdd(clam));
                        Assert.AreEqual(CarryRefusal.None, w.Hands.TryPlace(w.Shovel));
                        Assert.IsTrue(w.Hands.TryPutInHand(clam));
                    }
                }

                int price = Store(w).QuoteOverTheCounter(out int count);
                Assert.AreEqual(expected, count);
                Assert.AreEqual(initial, GameServices.Wallet.Money);
                if (delivery == "dug") Assert.AreEqual(7, price);
                if (delivery == "full") Assert.AreEqual(52, price);
                if (expected > 0) Assert.Greater(price, 0);
                w = ReloadSaleWorld(out service);
                var till = Store(w);
                Assert.AreEqual(price, till.QuoteOverTheCounter(out count));
                Assert.AreEqual(expected, count);
                Assert.AreEqual(price, till.SellOverTheCounter());
                Assert.AreEqual(expected, till.LastUnitsSold);
                Assert.AreEqual(initial + price, GameServices.Wallet.Money);
                Assert.AreEqual(0, till.SellOverTheCounter());
                Assert.AreEqual(0, till.LastPayout);

                w = ReloadSaleWorld(out service);
                Assert.AreEqual(initial + price, GameServices.Wallet.Money);
                Assert.AreEqual(0, Store(w).SellOverTheCounter());
                Assert.AreEqual(delivery == "fish" ? 1 : 0, w.Boat.GetComponent<ShipHold>().UsedUnits);
                Assert.IsFalse(w.Hands.TryPeekHand(out _));
                Assert.AreEqual(0, GameServices.PlayerHold.UsedUnits);
                Assert.AreEqual(delivery != "beach" && delivery != "fish", w.Pail.IsCarried);
                Assert.AreEqual(delivery == "beach" || delivery == "mixed" ? 1 : 0, w.Pail.UsedUnits);
                if (delivery == "mixed") Assert.AreEqual(1f, w.Pail.Items[0].Freshness.SpoilAccrued);
                if (delivery == "beach")
                {
                    Assert.AreEqual(CarryRefusal.None, w.Hands.TryPickUp(w.Pail));
                    Assert.Greater(Store(w).SellOverTheCounter(), 0);
                    w = ReloadSaleWorld(out service);
                    Assert.AreEqual(0, w.Pail.UsedUnits);
                    Assert.IsNull(StoredContainers.CatchIn(service.Current, PailId));
                }
            }
            finally
            {
                GameServices.Environment = environment;
                GameServices.TidalTerrain = terrain;
                GameServices.Wallet = wallet;
                GameServices.PlayerTransform = player;
                GameServices.Licenses = licenses;
                GameServices.PlayerHold = belt;
            }
        }
#endif

        [UnityTest]
        public IEnumerator A_shovel_a_pail_of_clams_and_a_can_on_deck_survive_a_save_and_a_reload()
        {
            SaveService first = OpenService();
            World w = Build();
            yield return null;   // the live lifecycle: enabled, subscribed, one frame drawn

            Assert.IsTrue(w.Pail.TryAdd(Clam(0.10f, 120d)));
            Assert.IsTrue(w.Pail.TryAdd(Clam(0.10f, 120d)));
            Assert.IsTrue(w.Pail.TryAdd(Clam(0.25f, 900.5d)));
            w.Can.GetComponent<FuelLevelPresenter>().Fill = 0.5f;   // 10 L of 20

            // The can first (it and the shovel are both tool loads, one at a time), stood on the deck; then
            // the shovel in the right hand and the pail in the left.
            Assert.AreEqual(CarryRefusal.None, w.Hands.TryPickUp(w.Can));
            Assert.AreEqual(CarryRefusal.None, w.Hands.TryPlaceOnDeck(w.Can, w.Deck, CanDeckSpot, CanBearing));
            Assert.AreEqual(CarryRefusal.None, w.Hands.TryPickUp(w.Shovel));
            Assert.AreEqual(CarryRefusal.None, w.Hands.TryPickUp(w.Pail));
            Assert.AreSame(w.Shovel, w.Hands.Slots.Right);
            Assert.AreSame(w.Pail, w.Hands.Slots.Left);
            yield return null;

            first.Save();   // the real write: the snapshot edge asks the hands and the deck for their rows

            Assert.IsTrue(File.Exists(_path), "the save was written to this case's file");
            SaveData onDisk = SaveStore.Read(_path);
            Assert.IsNotNull(onDisk);
            Assert.AreEqual(SaveMigration.CurrentVersion, onDisk.SchemaVersion);
            Assert.AreEqual(2, onDisk.HeldItems.Count, "a row for each hand");
            Assert.AreEqual(1, onDisk.DeckItems.Count, "a row for the can on deck");

            // ---- the reload: everything gone, a new service reads the file, the world is built again ----
            ThrowTheWorldAway();
            SavedCarriables.Reset();
            yield return null;

            SaveService second = OpenService();
            Assert.IsTrue(second.LoadedExistingSave, "the second service read the file from disk");
            World back = Build();
            EventBus.Publish(new GameLoaded());
            yield return null;
            yield return null;

            // The shovel: the region's own, in the right hand, no longer at its scene spot.
            Assert.AreSame(back.Shovel, back.Hands.Slots.Right, "the shovel is back in the right hand");
            Assert.IsTrue(back.Shovel.IsCarried);
            Assert.AreNotSame(back.Region, back.Shovel.transform.parent);

            // The pail: in the left hand, with every clam and its freshness.
            Assert.AreSame(back.Pail, back.Hands.Slots.Left, "the pail is back in the left hand");
            Assert.AreEqual(3, back.Pail.UsedUnits);
            Assert.AreEqual(0.25f, back.Pail.Items[2].Freshness.SpoilAccrued, 1e-6f);
            Assert.AreEqual(900.5d, back.Pail.Items[2].Freshness.LastSettleGameSeconds);

            // The can: on the deck at its spot and bearing, riding the boat, with its litres.
            Assert.AreEqual(1, back.Deck.Count);
            Assert.IsTrue(back.Deck.Holds(back.Can));
            Assert.IsTrue(back.Can.OnDeck);
            Assert.IsTrue(back.Deck.TryGetSpot(back.Can, out Vector3 spot));
            Assert.AreEqual(CanDeckSpot, spot);
            Assert.IsTrue(back.Deck.TryGetBearing(back.Can, out float bearing));
            Assert.AreEqual(CanBearing, bearing);
            Assert.AreSame(back.Boat.transform, back.Can.transform.parent, "riding the boat, not at a scene spot");
            Assert.AreEqual(10f, back.Can.GetComponent<FuelLevelPresenter>().Litres, 1e-4f);

            Assert.AreEqual(0, back.Hands.WaitingRestores);
            Assert.AreEqual(0, back.Deck.WaitingRestores);

            // And a second save of the restored world writes the same rows (nothing lost, nothing doubled).
            second.Save();
            SaveData again = SaveStore.Read(_path);
            Assert.AreEqual(2, again.HeldItems.Count);
            Assert.AreEqual(1, again.DeckItems.Count);
            Assert.AreEqual(CanId, again.DeckItems[0].InstanceId);
        }
    }
}
