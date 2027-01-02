using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using HiddenHarbours.Economy;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Boats;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// VS-16 boat grant — the gameplay-systems half of the buy-the-Punt loop. The Economy Shipwright
    /// raises <see cref="BoatPurchased"/> by stable id; <see cref="OwnedFleet"/> listens and swaps the
    /// active boat. Covers: a known id swaps the BoatController + ShipHold to that hull via a
    /// data-driven registry lookup (hold grows 6→14) and swaps the sprite; an unknown id is a graceful
    /// no-op (no swap, no throw); the lookup is by Id, not DisplayName (no name special-casing). Defs
    /// are built in-code except for the St Peters mooring cases. Drives the real handler through the
    /// real EventBus so the publish→swap path is what's under test.
    /// </summary>
    public class OwnedFleetTests
    {
        private readonly List<Object> _spawned = new();

        [Test]
        public void EveryListedBoatResolvesInTheCommittedStartingFleet()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/_Project/Scenes/StPeters.unity");
            try
            {
                var fleets = new List<OwnedFleet>();
                foreach (var root in scene.GetRootGameObjects())
                    fleets.AddRange(root.GetComponentsInChildren<OwnedFleet>(true));
                Assert.AreEqual(1, fleets.Count);
                using var fleet = new SerializedObject(fleets[0]);
                var registry = fleet.FindProperty("_registry");
                var ids = new Dictionary<string, BoatHullDef>();
                foreach (SerializedProperty entry in registry)
                {
                    var hull = (BoatHullDef)entry.objectReferenceValue;
                    ids[hull.Id] = hull;
                    if (hull.PurchaseVariants == null) continue;
                    foreach (var variant in hull.PurchaseVariants)
                        ids[variant.Id] = variant;
                }

                var offers = Resources.LoadAll<ShipwrightOffer>("Catalog");
                Assert.IsNotEmpty(offers);
                foreach (var sale in All<HiddenHarbours.World.BoatForSaleDef>())
                    Assert.IsTrue(ids.ContainsKey(sale.BoatId), $"{sale.Id}: paying for {sale.BoatId} grants no hull");
                foreach (var sale in All<HiddenHarbours.World.SlipBoatSaleDef>())
                    Assert.IsTrue(ids.ContainsKey(sale.BoatId), $"{sale.Id}: paying for {sale.BoatId} grants no hull");

                var berths = new List<PlayerBerth>(Resources.LoadAll<PlayerBerth>("PlayerBerths"));
                var home = Resources.Load<PlayerBerth>("PlayerBerths/StPetersHead");
                foreach (var offer in offers)
                {
                    if (!offer.Catalog.Listed) continue;
                    Assert.IsTrue(ids.TryGetValue(offer.BoatId, out var hull), $"Paying for {offer.BoatId} grants no hull");
                    if (string.IsNullOrEmpty(offer.DeliveryBerthId))
                    {
                        Assert.IsTrue(home.Fits(hull),
                            $"{offer.BoatId} is too big for the berth a load puts her at, and her offer names no other");
                        continue;
                    }
                    var berth = berths.Find(b => b.Id == offer.DeliveryBerthId);
                    Assert.IsNotNull(berth, $"{offer.BoatId} is delivered to {offer.DeliveryBerthId}, which is no berth");
                    Assert.IsTrue(berth.Fits(hull), $"{offer.BoatId} does not fit {offer.DeliveryBerthId}");
                }
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        // Every asset of the kind, wherever it lies. There is at least one of each, or the look was in the wrong place.
        private static List<T> All<T>() where T : ScriptableObject
        {
            var all = new List<T>();
            foreach (string guid in AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { "Assets/_Project" }))
                all.Add(AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid)));
            Assert.IsNotEmpty(all, typeof(T).Name);
            return all;
        }

        [TestCase("bought")]
        [TestCase("delivered")]
        [TestCase("loaded")]
        public void ABoatTheFleetDoesNotKnow_IsSaidInTheLog_Once(string how)
        {
            var dory = MakeHull("boat.dory", 6);
            var (fleet, boat, _, _) = MakeFleet(new[] { dory }, dory);
            var said = new List<string>();
            void Heard(string text, string stack, LogType type) { if (type == LogType.Warning && text.Contains("boat.not_listed")) said.Add(text); }
            Application.logMessageReceived += Heard;
            try
            {
                for (int i = 0; i < 2; i++)
                    switch (how)
                    {
                        case "bought": fleet.ApplyPurchase("boat.not_listed"); break;
                        case "delivered": fleet.ApplyDeliveredPurchase("boat.not_listed"); break;
                        default: fleet.RestoreFromSave(new SaveData { ActiveHullId = "boat.not_listed" }); break;
                    }
                Assert.AreEqual(1, said.Count, "said once, and not each time");
                Assert.AreSame(dory, boat.Hull, "he keeps the boat he has");
                fleet.RestoreFromSave(new SaveData { ActiveHullId = "" });
                fleet.ApplyPurchase("boat.dory");
                Assert.AreEqual(1, said.Count, "no boat, or one of hers, is nothing to warn of");
            }
            finally { Application.logMessageReceived -= Heard; }
        }

        [SetUp]
        public void SetUp()
        {
            EventBus.Clear<BoatPurchased>();
            EventBus.Clear<ActiveBoatChanged>();
            EventBus.Clear<ControlModeChanged>();
            EventBus.Clear<GameLoaded>();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Clear<BoatPurchased>();
            EventBus.Clear<ActiveBoatChanged>();
            EventBus.Clear<ControlModeChanged>();
            EventBus.Clear<GameLoaded>();
            foreach (var o in _spawned)
                if (o != null) Object.DestroyImmediate(o);
            _spawned.Clear();
        }

        // ---- helpers ------------------------------------------------------------------------
        private BoatHullDef MakeHull(string id, int holdUnits, string displayName = null)
        {
            var h = ScriptableObject.CreateInstance<BoatHullDef>();
            h.Id = id;
            h.DisplayName = displayName ?? id;
            h.HoldUnits = holdUnits;
            _spawned.Add(h);
            return h;
        }

        private Sprite MakeSprite()
        {
            var tex = new Texture2D(4, 4);
            _spawned.Add(tex);
            var spr = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            _spawned.Add(spr);
            return spr;
        }

        // Build a boat GO wired to a fleet, starting in the given hull, and subscribe the fleet to the
        // bus exactly once (EditMode doesn't run Awake, so we mirror its one-line subscription here).
        private (OwnedFleet fleet, BoatController boat, ShipHold hold, SpriteRenderer sr) MakeFleet(
            BoatHullDef[] registry, BoatHullDef startHull)
        {
            var go = new GameObject("Boat");
            _spawned.Add(go);
            go.AddComponent<Rigidbody2D>();
            var boat = go.AddComponent<BoatController>();
            var hold = go.AddComponent<ShipHold>();
            var sr = go.AddComponent<SpriteRenderer>();
            var fleet = go.AddComponent<OwnedFleet>();

            boat.SetHull(startHull);
            hold.SetHull(startHull);
            fleet.Configure(registry, boat, hold, sr);

            EventBus.Clear<BoatPurchased>();
            EventBus.Subscribe<BoatPurchased>(fleet.OnBoatPurchased);
            return (fleet, boat, hold, sr);
        }

        // ---- tests --------------------------------------------------------------------------

        [Test]
        public void MusselSale_RefusesOneCoinShort_ThenRestoresOwnedAndPaid()
        {
            var offer = Resources.Load<ShipwrightOffer>("Catalog/Shipwright/MusselBoatOffer");
            Assert.AreEqual(15800, offer.Price);
            var dory = AssetDatabase.LoadAssetAtPath<BoatHullDef>("Assets/_Project/Data/Boats/Dory.asset");
            var punt = AssetDatabase.LoadAssetAtPath<BoatHullDef>("Assets/_Project/Data/Boats/Punt.asset");
            var (fleet, boat, hold, _) = MakeFleet(new[] { dory, punt }, dory);
            var tank = boat.gameObject.AddComponent<BoatFuelTank>();
            tank.Configure(dory);
            var shop = new GameObject("Yard");
            _spawned.Add(shop);
            var wallet = shop.AddComponent<HiddenHarbours.Player.PlayerWallet>();
            var seller = shop.AddComponent<Shipwright>();
            var travel = shop.AddComponent<RegionTravelCoordinator>();
            travel.Configure(null, boat.transform, null, null);
            var service = shop.AddComponent<SaveService>();
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic;
            string path = System.IO.Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid() + ".json");
            var previousSave = GameServices.Save;
            var previousWallet = GameServices.Wallet;
            try
            {
                typeof(SaveService).GetMethod("Open", flags).Invoke(service, new object[] { path });
                GameServices.Save = service;
                GameServices.Wallet = wallet;
                EventBus.Subscribe<BoatPurchased>(travel.OnBoatPurchased);
                EventBus.Subscribe((System.Action<BoatPurchased>)typeof(SaveService).GetMethod("OnBoatPurchased", flags)
                    .CreateDelegate(typeof(System.Action<BoatPurchased>), service));
                service.Current.OwnedBoats = new List<string> { dory.Id };
                service.Current.ActiveHullId = dory.Id;
                InstrumentLocker.Add(service.Current, dory.Id, BoatEquipment.FishFinderId);
                Assert.IsTrue(hold.TryAdd(new CatchItem("fish.atlantic_cod", "Atlantic cod", FishCategory.InshoreGroundfish, 1f, 10, .5f)));
                wallet.Add(15799);
                Assert.IsFalse(seller.TryBuy(offer, wallet));
                Assert.AreEqual(15799, wallet.Money);
                Assert.AreSame(dory, boat.Hull);
                Assert.AreEqual(dory.Id, service.Current.ActiveHullId);
                CollectionAssert.AreEqual(new[] { dory.Id }, service.Current.OwnedBoats);

                wallet.Add(38);
                Assert.IsTrue(seller.TryBuy(offer, wallet));
                Assert.AreEqual(37, wallet.Money);
                Assert.AreEqual(50, hold.CapacityUnits);
                Assert.AreEqual(1, hold.UsedUnits);
                Assert.AreEqual("diesel", tank.Grade);
                Assert.AreEqual(65, tank.Litres);
                service.Save();
                var loaded = SaveStore.Read(path);
                Assert.AreEqual(37, loaded.Money);
                Assert.AreEqual(offer.BoatId, loaded.ActiveHullId);
                CollectionAssert.AreEquivalent(new[] { dory.Id, offer.BoatId }, loaded.OwnedBoats);
                Assert.IsTrue(InstrumentLocker.Owns(loaded, dory.Id, BoatEquipment.FishFinderId));
                Assert.IsFalse(InstrumentLocker.Owns(loaded, offer.BoatId, BoatEquipment.FishFinderId));

                boat.SetHull(dory);
                fleet.RestoreFromSave(loaded);
                Assert.AreEqual(offer.BoatId, boat.Hull.Id);
                var rows = new List<BuyRow>();
                var arms = new BuyCatalog.SellerArms(seller, null, null, null, null, null, null);
                var stock = new BuyCatalog.CatalogStock(new[] { offer }, null, null, null, null, null, null);
                BuyCatalog.BuildFrom(arms, stock, offer.Price, loaded, null, rows);
                Assert.IsTrue(rows[0].Quote.Owned);
                Assert.IsFalse(BuyCatalog.Confirm(rows[0]));
                Assert.AreEqual(37, wallet.Money);

                var legacy = MakeFleet(new[] { dory }, dory);
                legacy.fleet.RestoreFromSave(loaded);
                Assert.AreSame(dory, legacy.boat.Hull);
            }
            finally
            {
                GameServices.Save = previousSave;
                GameServices.Wallet = previousWallet;
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            }
        }

        [Test]
        public void MusselWheel_HasDepthAndAcceptsGpsAndFinderButNotLoran()
        {
            var hull = AssetDatabase.LoadAssetAtPath<BoatHullDef>("Assets/_Project/Data/Boats/MusselBoat.asset");
            Assert.AreEqual(SounderKind.Depth, BoatEquipment.EffectiveFit(hull, null).Sounder);
            var fit = BoatEquipment.EffectiveFit(hull, new[] { BoatEquipment.GpsId, BoatEquipment.FishFinderId,
                BoatEquipment.LoranId, BoatEquipment.DepthSounderId });
            Assert.IsTrue(fit.Gps);
            Assert.AreEqual(SounderKind.Fish, fit.Sounder);
            Assert.IsFalse(fit.Loran);
        }

        [TestCase("wharf", false)]
        [TestCase("wharf", true)]
        [TestCase("island", false)]
        [TestCase("island", true)]
        [TestCase("aground", false)]
        [TestCase("aground", true)]
        public void DeliveryUsesTheNewHullAtTheCreek(string start, bool travelFirst)
        {
            var offer = Resources.Load<ShipwrightOffer>("Catalog/Shipwright/MusselBoatOffer");
            var dory = AssetDatabase.LoadAssetAtPath<BoatHullDef>("Assets/_Project/Data/Boats/Dory.asset");
            var punt = AssetDatabase.LoadAssetAtPath<BoatHullDef>("Assets/_Project/Data/Boats/Punt.asset");
            var (fleet, boat, hold, _) = MakeFleet(new[] { dory, punt }, dory);
            var slot = Resources.Load<PlayerBerth>("PlayerBerths/NineMileCreekApron");
            var root = new GameObject("Travel");
            _spawned.Add(root);
            var travel = root.AddComponent<RegionTravelCoordinator>();
            travel.Configure(null, boat.transform, null, null);
            var creek = root.AddComponent<HiddenHarbours.World.PaintedTidalTerrain>();
            creek.Map = NineMileCreekBuilder.LoadGround();
            var originalRegion = GameServices.CurrentRegionId;
            int count = Object.FindObjectsByType<OwnedFleet>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            var notices = new List<string>();
            void Notice(DevNotice n) => notices.Add(n.Text);
            EventBus.Subscribe<DevNotice>(Notice);
            try
            {
                GameServices.CurrentRegionId = slot.RegionId;
                Vector2 mark = slot.Centre(dory);
                if (start == "island") mark = StPetersBuilder.DoryMooredPos;
                if (start == "aground")
                {
                    mark = new Vector2(198, 124);
                    Assert.Greater(creek.ElevationAt(mark), NineMileCreekMainland.SpringLowWater);
                }
                travel.RestoreBoat(new Whereabouts(start == "island" ? "region.st_peters" : slot.RegionId, mark, -90));
                Assert.AreEqual(start != "island", boat.gameObject.activeSelf);
                EventBus.Clear<BoatPurchased>();
                if (!travelFirst && boat.gameObject.activeSelf) EventBus.Subscribe<BoatPurchased>(fleet.OnBoatPurchased);
                EventBus.Subscribe<BoatPurchased>(travel.OnBoatPurchased);
                if (travelFirst && boat.gameObject.activeSelf) EventBus.Subscribe<BoatPurchased>(fleet.OnBoatPurchased);
                var wallet = root.AddComponent<HiddenHarbours.Player.PlayerWallet>();
                wallet.Add(offer.Price);
                Assert.IsTrue(root.AddComponent<Shipwright>().TryBuy(offer, wallet));
                Assert.IsTrue(boat.gameObject.activeSelf);
                Assert.AreEqual(slot.RegionId, travel.BoatRegionId);
                Assert.AreEqual("boat.mussel_boat", boat.Hull.Id);
                Assert.AreSame(boat.Hull, hold.Hull);
                Assert.AreEqual(slot.Centre(boat.Hull), (Vector2)boat.transform.position);
                Assert.AreEqual(0, Mathf.DeltaAngle(-slot.Heading, boat.transform.eulerAngles.z), .001f);
                Assert.Greater(NineMileCreekMainland.SpringLowWater - creek.ElevationAt(boat.transform.position),
                    boat.Hull.DraughtMeters);
                Assert.AreEqual(count, Object.FindObjectsByType<OwnedFleet>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
                Assert.IsFalse(notices.Contains(PlayerBerth.NoticeTooBig) || notices.Contains(PlayerBerth.NoticeAtTheRoads));
            }
            finally
            {
                GameServices.CurrentRegionId = originalRegion;
                EventBus.Unsubscribe<DevNotice>(Notice);
            }
        }

        // The save holds which boat is in use and not where she lies. Both listeners hear the load, in either
        // order, and the berth at the head of the St Peters pier is where every boat starts.
        [TestCase("MusselBoat", false)]
        [TestCase("MusselBoat", true)]
        [TestCase("Dory", false)]
        [TestCase("Dory", true)]
        [TestCase("Punt", false)]
        [TestCase("Punt", true)]
        public void Load_LaysABoatWhereSheCanBeReached(string asset, bool travelFirst)
        {
            var dory = AssetDatabase.LoadAssetAtPath<BoatHullDef>("Assets/_Project/Data/Boats/Dory.asset");
            var punt = AssetDatabase.LoadAssetAtPath<BoatHullDef>("Assets/_Project/Data/Boats/Punt.asset");
            var saved = AssetDatabase.LoadAssetAtPath<BoatHullDef>($"Assets/_Project/Data/Boats/{asset}.asset");
            bool delivered = asset == "MusselBoat";
            var (fleet, boat, hold, _) = MakeFleet(new[] { dory, punt }, dory);
            var creek = Resources.Load<PlayerBerth>("PlayerBerths/NineMileCreekApron");
            var home = new Whereabouts("region.st_peters", StPetersBuilder.DoryMooredPos, -StPetersBuilder.DoryMooredHeadingDegrees);
            var root = new GameObject("Travel");
            _spawned.Add(root);
            var travel = root.AddComponent<RegionTravelCoordinator>();
            travel.Configure(null, boat.transform, null, null);
            var hears = (System.Action<GameLoaded>)typeof(RegionTravelCoordinator).GetMethod("OnGameLoaded",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .CreateDelegate(typeof(System.Action<GameLoaded>), travel);
            var (region, save, where, lookup) = (GameServices.CurrentRegionId, GameServices.Save,
                GameServices.Whereabouts, BoatDeliveries.Lookup);
            var notices = new List<string>();
            void Notice(DevNotice n) => notices.Add(n.Text);
            EventBus.Subscribe<DevNotice>(Notice);
            try
            {
                GameServices.CurrentRegionId = home.RegionId;
                GameServices.Whereabouts = travel;
                GameServices.Save = new RestoreSaveStub(new SaveData { ActiveHullId = saved.Id });
                // Where she lies with no berth named for her: a boat that fits must still lie exactly there.
                BoatDeliveries.Lookup = null;
                travel.RestoreBoat(home);
                fleet.RestoreFromSave(GameServices.Save.Current);
                Vector3 mark = boat.transform.position;
                float heading = boat.transform.eulerAngles.z;
                Assert.AreEqual(delivered, notices.Contains(PlayerBerth.NoticeAtTheRoads));
                notices.Clear();
                boat.SetHull(dory);
                hold.SetHull(dory);

                BoatDeliveryOffers.Register();
                travel.RestoreBoat(home);
                Assert.IsTrue(boat.gameObject.activeSelf);
                Assert.AreEqual((Vector3)home.LocalPosition, boat.transform.position);
                if (travelFirst) EventBus.Subscribe(hears);
                EventBus.Subscribe<GameLoaded>(fleet.OnGameLoaded);
                if (!travelFirst) EventBus.Subscribe(hears);

                EventBus.Publish(new GameLoaded());

                Assert.AreEqual(saved.Id, boat.Hull.Id);
                Assert.AreSame(boat.Hull, hold.Hull);
                Assert.AreEqual(!delivered, boat.gameObject.activeSelf, "she shows only in the region she lies in");
                Assert.AreEqual(delivered ? creek.RegionId : home.RegionId, travel.BoatRegionId);
                Assert.AreEqual(delivered ? (Vector3)creek.Centre(saved) : mark, boat.transform.position);
                Assert.AreEqual(0, Mathf.DeltaAngle(delivered ? -creek.Heading : heading, boat.transform.eulerAngles.z), .001f);
                Assert.IsFalse(notices.Contains(PlayerBerth.NoticeTooBig) || notices.Contains(PlayerBerth.NoticeAtTheRoads));
                Assert.AreEqual(delivered ? 1 : 0, notices.Count, string.Join(" | ", notices));
                if (delivered) StringAssert.StartsWith("The Mussel Boat is at the ", notices[0]);
            }
            finally
            {
                (GameServices.CurrentRegionId, GameServices.Save, GameServices.Whereabouts, BoatDeliveries.Lookup) =
                    (region, save, where, lookup);
                EventBus.Unsubscribe<DevNotice>(Notice);
            }
        }

        /// <summary>
        /// Most offers name no berth: the hull goes where the player's boat already lies. Left in the other
        /// region she is hidden and off the bus, so the sale must reach her another way. She has to end up
        /// exactly as if he had been standing beside her, and still be his after he takes her wheel, saves
        /// and continues.
        /// </summary>
        [TestCase("PuntOffer")]
        [TestCase("PuntUpgradedOffer")]
        [TestCase("DoryOutboardOffer")]
        public void AHullWithNoNamedBerth_BoughtOutOfSight_LiesWhereTheBoatWasLeft(string asset)
        {
            var offer = Resources.Load<ShipwrightOffer>("Catalog/Shipwright/" + asset);
            Assert.IsTrue(string.IsNullOrEmpty(offer.DeliveryBerthId), "fixture: this offer names no berth");
            var hulls = System.Array.ConvertAll(new[] { "Dory", "DoryOutboard", "Punt" }, n =>
                AssetDatabase.LoadAssetAtPath<BoatHullDef>($"Assets/_Project/Data/Boats/{n}.asset"));
            var dory = hulls[0];
            var mooring = new Whereabouts("region.st_peters", StPetersBuilder.DoryMooredPos, -StPetersBuilder.DoryMooredHeadingDegrees);
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic;
            System.Action<T> Hears<T>(SaveService save, string method) => (System.Action<T>)typeof(SaveService)
                .GetMethod(method, flags).CreateDelegate(typeof(System.Action<T>), save);
            string path = System.IO.Path.Combine(Application.temporaryCachePath, System.Guid.NewGuid() + ".json");
            var (region, previousSave) = (GameServices.CurrentRegionId, GameServices.Save);
            var lay = new List<(Vector3 at, float heading)>();
            try
            {
                foreach (bool inSight in new[] { true, false })
                {
                    if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
                    EventBus.Clear<ActiveBoatChanged>();
                    var (fleet, boat, hold, _) = MakeFleet(hulls, dory);
                    var root = new GameObject("Travel");
                    _spawned.Add(root);
                    var travel = root.AddComponent<RegionTravelCoordinator>();
                    travel.Configure(null, boat.transform, null, null);
                    GameServices.CurrentRegionId = inSight ? mooring.RegionId : "region.nine_mile_creek";
                    travel.RestoreBoat(mooring);
                    Assert.AreEqual(inSight, boat.gameObject.activeSelf);
                    if (!inSight) EventBus.Unsubscribe<BoatPurchased>(fleet.OnBoatPurchased);   // as her OnDisable does
                    EventBus.Subscribe<BoatPurchased>(travel.OnBoatPurchased);

                    var service = root.AddComponent<SaveService>();
                    typeof(SaveService).GetMethod("Open", flags).Invoke(service, new object[] { path });
                    GameServices.Save = service;
                    service.Current.OwnedBoats = new List<string> { dory.Id };
                    service.Current.ActiveHullId = dory.Id;
                    EventBus.Subscribe(Hears<BoatPurchased>(service, "OnBoatPurchased"));
                    EventBus.Subscribe(Hears<ActiveBoatChanged>(service, "OnActiveBoatChanged"));

                    var wallet = root.AddComponent<HiddenHarbours.Player.PlayerWallet>();
                    wallet.Add(offer.Price);
                    Assert.IsTrue(root.AddComponent<Shipwright>().TryBuy(offer, wallet));
                    Assert.AreEqual(0, wallet.Money);
                    // He comes back to her and takes the wheel, which names the hull she wears.
                    EventBus.Publish(new ActiveBoatChanged(boat.Hull.Id, boat.Hull.CameraWorldHeightMeters, boat.Hull.LengthMeters));
                    Assert.AreEqual(offer.BoatId, service.Current.ActiveHullId,
                        $"paid {offer.Price}, {(inSight ? "in sight of" : "out of sight of")} the boat, and it is not the boat he sails");
                    Assert.AreEqual(offer.BoatId, boat.Hull.Id);
                    Assert.AreSame(boat.Hull, hold.Hull);
                    Assert.AreEqual(mooring.RegionId, travel.BoatRegionId);
                    Assert.AreEqual(inSight, boat.gameObject.activeSelf, "she shows only in the region she lies in");
                    lay.Add((boat.transform.position, boat.transform.eulerAngles.z));

                    service.Save();
                    var loaded = SaveStore.Read(path);
                    Assert.AreEqual(0, loaded.Money);
                    CollectionAssert.AreEquivalent(new[] { dory.Id, offer.BoatId }, loaded.OwnedBoats);
                    var again = MakeFleet(hulls, dory);
                    again.boat.BerthRegionId = mooring.RegionId;
                    again.boat.transform.SetPositionAndRotation(mooring.LocalPosition, Quaternion.Euler(0, 0, mooring.HeadingDegrees));
                    again.fleet.RestoreFromSave(loaded);
                    Assert.AreEqual(offer.BoatId, again.boat.Hull.Id, "and a Continue puts him back in her");
                    Assert.IsFalse(again.boat.Berths.IntersectsDeck(mooring.RegionId, again.boat.transform, again.boat.Hull));
                }
                Assert.AreEqual(lay[0], lay[1], "the same place, whether he saw her change or not");
            }
            finally
            {
                (GameServices.CurrentRegionId, GameServices.Save) = (region, previousSave);
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            }
        }

        [TestCase("boat.nobody", "", "no hull with that id")]
        [TestCase("boat.mussel_boat", "player_berth.nowhere", "no berth has that id")]
        [TestCase("boat.nobody", "player_berth.nine_mile_creek_apron", "no hull with that id")]
        [TestCase("", "player_berth.nine_mile_creek_apron", "no boat")]
        public void ADeliveryThatFails_SaysSoInTheLog(string id, string berth, string reason)
        {
            var dory = AssetDatabase.LoadAssetAtPath<BoatHullDef>("Assets/_Project/Data/Boats/Dory.asset");
            var (_, boat, _, _) = MakeFleet(new[] { dory }, dory);
            var root = new GameObject("Travel");
            _spawned.Add(root);
            var travel = root.AddComponent<RegionTravelCoordinator>();
            if (id != "") travel.Configure(null, boat.transform, null, null);
            if (berth == "") boat.gameObject.SetActive(false);   // left in another region
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex(reason));
            travel.OnBoatPurchased(new BoatPurchased(id, 15800, default, berth));
            Assert.AreSame(dory, boat.Hull);
        }

        [TestCase(false, TestName = "Restore_PreservesClearMooringInsideApproach")]
        [TestCase(true, TestName = "Restore_MovesHullCuttingDeckToBerth")]
        public void Restore_ChecksTheRotatedHullAtTheSameMark(bool acrossPier)
        {
            var dory = AssetDatabase.LoadAssetAtPath<BoatHullDef>("Assets/_Project/Data/Boats/Dory.asset");
            var (fleet, boat, _, _) = MakeFleet(new[] { dory }, dory);
            boat.BerthRegionId = "region.st_peters";
            Vector3 mark = StPetersBuilder.DoryMooredPos;
            var slot = boat.Berths.At(boat.BerthRegionId, mark);
            Assert.IsNotNull(slot);
            Assert.IsTrue(slot.Fits(dory));
            // Bow east leaves her side on the fender line. Bow north puts her stern under the deck.
            Quaternion rotation = Quaternion.Euler(0, 0, acrossPier ? 0f : -90f);
            boat.transform.SetPositionAndRotation(mark, rotation);
            Assert.AreEqual(acrossPier, boat.Berths.IntersectsDeck(boat.BerthRegionId, boat.transform, dory));

            fleet.RestoreFromSave(new SaveData { ActiveHullId = dory.Id });

            Assert.AreEqual(acrossPier ? (Vector3)slot.Centre(dory) : mark, boat.transform.position);
            var expected = acrossPier ? Quaternion.Euler(0, 0, -slot.Heading) : rotation;
            Assert.That(Vector3.Distance(expected * Vector3.up, boat.transform.up), Is.LessThan(1e-5f));
            Assert.IsFalse(boat.Berths.IntersectsDeck(boat.BerthRegionId, boat.transform, dory));
        }

        [Test]
        public void DirectVariant_IsGrantedAndRestored_ButItsChildrenAreNotRegistered()
        {
            var basic = MakeHull("boat.basic", 6);
            var option = MakeHull("boat.option", 14);
            var other = MakeHull("boat.other", 30);
            basic.PurchaseVariants = new[] { null, option };
            option.PurchaseVariants = new[] { basic, other };
            var (fleet, boat, hold, _) = MakeFleet(new[] { basic }, basic);
            EventBus.Publish(new BoatPurchased(option.Id, 1));
            Assert.AreSame(option, boat.Hull);
            Assert.AreSame(option, hold.Hull);
            fleet.RestoreFromSave(new SaveData { ActiveHullId = basic.Id });
            fleet.RestoreFromSave(new SaveData { ActiveHullId = other.Id });
            Assert.AreSame(basic, boat.Hull);
            fleet.RestoreFromSave(new SaveData { ActiveHullId = option.Id });
            Assert.AreSame(option, boat.Hull);
        }

        [Test]
        public void UpgradedPunt_HasAListedGrantAndFittedMotor()
        {
            var basic = UnityEditor.AssetDatabase.LoadAssetAtPath<BoatHullDef>("Assets/_Project/Data/Boats/Punt.asset");
            var offer = UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenHarbours.Economy.ShipwrightOffer>(
                "Assets/_Project/Data/Resources/Catalog/Shipwright/PuntUpgradedOffer.asset");
            Assert.True(offer.Catalog.IsListed);
            CollectionAssert.Contains(offer.Catalog.Sellers, "seller.nmc_yard");
            Assert.IsFalse(offer.StartsDamaged);
            var hull = System.Array.Find(basic.PurchaseVariants, h => h != null && h.Id == offer.BoatId);
            Assert.NotNull(hull);
            Assert.Greater(hull.EnginePower, basic.EnginePower);
            Assert.Greater(hull.RudderAuthority, 0f);
            Assert.AreSame(basic.Visual.Deck, hull.Visual.Deck);
            Assert.True(hull.Visual.Deck.HasHelmStation);
            Assert.NotNull(hull.Visual.MotorMesh);
            Assert.AreNotSame(basic.Visual.MotorMesh, hull.Visual.MotorMesh);
            Assert.IsNotEmpty(hull.Visual.HullMesh.Lamps);
        }

        [Test]
        public void Purchase_KnownId_SwapsHull_AndGrowsHold()
        {
            var dory = MakeHull("boat.dory", 6);
            var punt = MakeHull("boat.punt", 14);
            var (_, boat, hold, _) = MakeFleet(new[] { dory, punt }, dory);

            Assert.AreSame(dory, boat.Hull, "starts in the dory");
            Assert.AreEqual(6, hold.CapacityUnits, "dory hold is 6 HU");

            EventBus.Publish(new BoatPurchased("boat.punt", 1800));

            Assert.AreSame(punt, boat.Hull, "BoatController should be swapped to the Punt hull");
            Assert.AreEqual(14, hold.CapacityUnits, "hold should grow 6→14 with the Punt");
        }

        [Test]
        public void Purchase_UnknownId_IsGracefulNoOp()
        {
            var dory = MakeHull("boat.dory", 6);
            var punt = MakeHull("boat.punt", 14);
            var (_, boat, hold, _) = MakeFleet(new[] { dory, punt }, dory);

            Assert.DoesNotThrow(() => EventBus.Publish(new BoatPurchased("boat.galleon", 99999)),
                "an unknown boat id must not throw");

            Assert.AreSame(dory, boat.Hull, "unknown id must not swap the boat");
            Assert.AreEqual(6, hold.CapacityUnits, "hold unchanged on an unknown id");
        }

        [Test]
        public void Purchase_LooksUpById_NotByDisplayName()
        {
            // A hull whose DISPLAY NAME is "The Punt" but whose Id differs must NOT match "boat.punt".
            var dory = MakeHull("boat.dory", 6);
            var impostor = MakeHull("boat.impostor", 14, displayName: "The Punt");
            var (_, boat, hold, _) = MakeFleet(new[] { dory, impostor }, dory);

            EventBus.Publish(new BoatPurchased("boat.punt", 1800));

            Assert.AreSame(dory, boat.Hull, "matching must be by stable Id, never DisplayName");
            Assert.AreEqual(6, hold.CapacityUnits, "no swap → hold unchanged");
        }

        [Test]
        public void Purchase_SwapsSprite_WhenHullHasOne()
        {
            var dory = MakeHull("boat.dory", 6);
            var punt = MakeHull("boat.punt", 14);
            punt.Sprite = MakeSprite();
            var (_, _, _, sr) = MakeFleet(new[] { dory, punt }, dory);

            EventBus.Publish(new BoatPurchased("boat.punt", 1800));

            Assert.AreSame(punt.Sprite, sr.sprite, "the boat's sprite should swap to the Punt's");
        }

        [Test]
        public void Purchase_NoSpriteOnHull_LeavesRendererUntouched()
        {
            var dory = MakeHull("boat.dory", 6);
            var punt = MakeHull("boat.punt", 14);   // no sprite assigned
            var (_, _, _, sr) = MakeFleet(new[] { dory, punt }, dory);
            var startSprite = MakeSprite();
            sr.sprite = startSprite;

            EventBus.Publish(new BoatPurchased("boat.punt", 1800));

            Assert.AreSame(startSprite, sr.sprite, "no hull sprite → renderer left as-is (no null-swap)");
        }

        [Test]
        public void Purchase_OnFoot_DoesNotRepointCamera()
        {
            // The camera zoom keys off PILOTING, not OWNERSHIP. A buy at the wharf is the on-foot player
            // (default mode), so the grant must NOT zoom the on-foot view — the bug the owner hit was the
            // camera snapping to the Punt's framing the instant they bought it. The boat's framing instead
            // arrives via ControlSwitcher.Board() when they next step aboard.
            var dory = MakeHull("boat.dory", 6);
            var punt = MakeHull("boat.punt", 14);
            punt.CameraWorldHeightMeters = 17f;
            MakeFleet(new[] { dory, punt }, dory);   // fleet starts on foot (no ControlModeChanged seen yet)

            var events = new List<ActiveBoatChanged>();
            void Capture(ActiveBoatChanged e) => events.Add(e);
            EventBus.Subscribe<ActiveBoatChanged>(Capture);
            try
            {
                EventBus.Publish(new BoatPurchased("boat.punt", 1800));
                Assert.AreEqual(0, events.Count,
                    "buying a boat while on foot must NOT reframe the camera (zoom keys off piloting, not ownership)");
            }
            finally { EventBus.Unsubscribe<ActiveBoatChanged>(Capture); }
        }

        [Test]
        public void Purchase_WhileAboard_RepointsCamera_FromTheNewHull()
        {
            // The upgrade-at-sea case: if you take the grant WHILE already piloting, the view should reframe
            // to the new hull (bigger boat → more water). The fleet learns the mode off the Core seam.
            var dory = MakeHull("boat.dory", 6);
            var punt = MakeHull("boat.punt", 14);
            punt.CameraWorldHeightMeters = 17f;     // bigger boat → the camera should frame more water
            var (fleet, _, _, _) = MakeFleet(new[] { dory, punt }, dory);

            // Tell the fleet we're aboard, the way the ControlSwitcher would on boarding.
            fleet.OnControlModeChanged(new ControlModeChanged(ControlMode.Aboard));

            var events = new List<ActiveBoatChanged>();
            void Capture(ActiveBoatChanged e) => events.Add(e);
            EventBus.Subscribe<ActiveBoatChanged>(Capture);
            try
            {
                EventBus.Publish(new BoatPurchased("boat.punt", 1800));

                Assert.AreEqual(1, events.Count, "an upgrade taken while aboard reframes the camera exactly once");
                Assert.AreEqual("boat.punt", events[0].BoatId);
                Assert.AreEqual(17f, events[0].CameraWorldHeightMeters, 1e-4f,
                    "camera framing is data-driven from the new hull");
            }
            finally { EventBus.Unsubscribe<ActiveBoatChanged>(Capture); }
        }

        [Test]
        public void Purchase_BackOnFootAfterDisembark_DoesNotRepointCamera()
        {
            // Boarding then disembarking returns to on-foot; a later purchase must again not reframe.
            var dory = MakeHull("boat.dory", 6);
            var punt = MakeHull("boat.punt", 14);
            var (fleet, _, _, _) = MakeFleet(new[] { dory, punt }, dory);

            fleet.OnControlModeChanged(new ControlModeChanged(ControlMode.Aboard));
            fleet.OnControlModeChanged(new ControlModeChanged(ControlMode.OnFoot));

            var events = new List<ActiveBoatChanged>();
            void Capture(ActiveBoatChanged e) => events.Add(e);
            EventBus.Subscribe<ActiveBoatChanged>(Capture);
            try
            {
                EventBus.Publish(new BoatPurchased("boat.punt", 1800));
                Assert.AreEqual(0, events.Count, "after disembarking, a purchase on foot must not reframe");
            }
            finally { EventBus.Unsubscribe<ActiveBoatChanged>(Capture); }
        }

        [Test]
        public void Purchase_UnknownId_DoesNotRepointCamera()
        {
            var dory = MakeHull("boat.dory", 6);
            var punt = MakeHull("boat.punt", 14);
            var (fleet, _, _, _) = MakeFleet(new[] { dory, punt }, dory);
            fleet.OnControlModeChanged(new ControlModeChanged(ControlMode.Aboard));   // even while aboard…

            int count = 0;
            void Capture(ActiveBoatChanged e) => count++;
            EventBus.Subscribe<ActiveBoatChanged>(Capture);
            try
            {
                EventBus.Publish(new BoatPurchased("boat.galleon", 1));
                Assert.AreEqual(0, count, "an unknown id must not re-point the camera (no swap happened)");
            }
            finally { EventBus.Unsubscribe<ActiveBoatChanged>(Capture); }
        }

        // ---- VS-08 load-restore: the fleet re-grants the saved active hull -------------------

        [Test]
        public void RestoreFromSave_RestoresTheSavedActiveHull()
        {
            // A save where the player bought up to the Punt: restoring must put them back in the Punt
            // (hull + grown hold), through the same swap a live purchase uses — so reloading resumes you
            // aboard the boat you saved in, not back in the scene-default Dory.
            var dory = MakeHull("boat.dory", 6);
            var punt = MakeHull("boat.punt", 14);
            var (fleet, boat, hold, _) = MakeFleet(new[] { dory, punt }, dory);

            Assert.AreSame(dory, boat.Hull, "starts in the scene-default dory");

            fleet.RestoreFromSave(new SaveData
            {
                OwnedBoats   = new List<string> { "boat.dory", "boat.punt" },
                ActiveHullId = "boat.punt",
            });

            Assert.AreSame(punt, boat.Hull, "restore swaps to the saved active hull (the Punt)");
            Assert.AreEqual(14, hold.CapacityUnits, "the restored hull's hold capacity is applied (6→14)");
        }

        [Test]
        public void RestoreFromSave_EmptyOrUnknownActiveId_IsGracefulNoOp()
        {
            var dory = MakeHull("boat.dory", 6);
            var punt = MakeHull("boat.punt", 14);
            var (fleet, boat, hold, _) = MakeFleet(new[] { dory, punt }, dory);

            Assert.DoesNotThrow(() => fleet.RestoreFromSave(new SaveData { ActiveHullId = "" }),
                "an empty active id (fresh save) must not throw");
            Assert.AreSame(dory, boat.Hull, "empty active id → no swap, the scene-default hull stands");

            Assert.DoesNotThrow(() => fleet.RestoreFromSave(new SaveData { ActiveHullId = "boat.galleon" }),
                "an unknown active id must not throw");
            Assert.AreSame(dory, boat.Hull, "unknown active id → no swap (graceful, never null-swaps the player)");
            Assert.AreEqual(6, hold.CapacityUnits, "hold unchanged on a no-op restore");
        }

        [Test]
        public void RestoreFromSave_NullData_IsGracefulNoOp()
        {
            var dory = MakeHull("boat.dory", 6);
            var punt = MakeHull("boat.punt", 14);
            var (fleet, boat, _, _) = MakeFleet(new[] { dory, punt }, dory);

            Assert.DoesNotThrow(() => fleet.RestoreFromSave(null), "a null save must not throw");
            Assert.AreSame(dory, boat.Hull, "null save → no swap");
        }

        [Test]
        public void GameLoaded_Signal_DrivesTheFleetRestore_OffTheLiveSave()
        {
            // The runtime path: GameRoot publishes GameLoaded after restoring scalars; the fleet handles it
            // by reading GameServices.Save.Current and re-granting the active hull. Here we inject a fake
            // save into the Core seam and fire the signal through the real bus (EditMode doesn't run Awake,
            // so we subscribe the fleet's GameLoaded handler by hand — the way Awake does at runtime).
            var dory = MakeHull("boat.dory", 6);
            var punt = MakeHull("boat.punt", 14);
            var (fleet, boat, hold, _) = MakeFleet(new[] { dory, punt }, dory);
            EventBus.Subscribe<GameLoaded>(fleet.OnGameLoaded);

            var prevSave = GameServices.Save;
            GameServices.Save = new RestoreSaveStub(new SaveData { ActiveHullId = "boat.punt" });
            try
            {
                EventBus.Publish(new GameLoaded());
                Assert.AreSame(punt, boat.Hull, "GameLoaded → fleet reads the live save and restores the active hull");
                Assert.AreEqual(14, hold.CapacityUnits, "the restored hull's hold capacity is applied");
            }
            finally
            {
                EventBus.Unsubscribe<GameLoaded>(fleet.OnGameLoaded);
                GameServices.Save = prevSave;
            }
        }

        /// <summary>A bare ISaveService that just hands back a fixed blob — enough to drive the fleet's
        /// GameLoaded restore off the Core save seam in EditMode.</summary>
        private sealed class RestoreSaveStub : ISaveService
        {
            private readonly SaveData _data;
            public RestoreSaveStub(SaveData data) { _data = data; }
            public SaveData Current => _data;
            public bool GetFlag(string key) => false;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }
    }
}
