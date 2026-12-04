using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;
using HiddenHarbours.Fishing;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The lobster and rock crab licences exist as data, and they are limited class: no store or licence
    /// counter ever offers or sells one. They gate NO species yet: the player's catch behaves exactly as it
    /// did before they existed, so the starter pots still keep lobster and rock crab. Whether and when the
    /// gate bites is a later ruling, made by listing species on these assets.
    /// </summary>
    public class LimitedClassLicenceTests
    {
        private const string LobsterLicence = "license.lobster";
        private const string RockCrabLicence = "license.rock_crab";
        private const string Lobster = "fish.lobster";
        private const string RockCrab = "fish.rock_crab";
        private const string GreenCrab = "fish.green_crab";
        private const string LicenceFolder = "Assets/_Project/Data/Resources/Catalog/Licenses";
        private const string ConfigPath = "Assets/_Project/Data/Config/GameConfig.asset";

        private readonly List<Object> _spawned = new();

        private sealed class Licences : ILicenseService
        {
            private readonly HashSet<string> _held = new();
            public bool IsLicensed(string licenseId) => string.IsNullOrEmpty(licenseId) || _held.Contains(licenseId);
            public void Grant(string licenseId) { if (!string.IsNullOrEmpty(licenseId)) _held.Add(licenseId); }
            public int Count => _held.Count;
        }

        private sealed class Wallet : IWallet
        {
            public int Money { get; private set; }
            public Wallet(int money) { Money = money; }
            public void Add(int amount) => Money += amount;
            public bool TrySpend(int amount)
            {
                if (amount < 0 || amount > Money) return false;
                Money -= amount;
                return true;
            }
        }

        [TearDown]
        public void TearDown()
        {
            UnlicensedCatch.ResetCatalog();
            foreach (var o in _spawned)
                if (o != null) Object.DestroyImmediate(o);
            _spawned.Clear();
        }

        private static LicenseDef Shipped(string id)
            => CatalogSource.Licenses().SingleOrDefault(l => l.Id == id);

        private static List<TrapDef> Traps()
        {
            var list = new List<TrapDef>();
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(TrapDef), new[] { "Assets/_Project/Data" }))
            {
                var t = AssetDatabase.LoadAssetAtPath<TrapDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (t != null) list.Add(t);
            }
            return list;
        }

        // ---- the data ----------------------------------------------------------------------------

        [TestCase(LobsterLicence, "LobsterLicense.asset")]
        [TestCase(RockCrabLicence, "RockCrabLicense.asset")]
        public void TheLicence_IsShippedData_LimitedClass_Unlisted_AndGatesNothingYet(string id, string file)
        {
            var asset = AssetDatabase.LoadAssetAtPath<LicenseDef>(LicenceFolder + "/" + file);
            Assert.IsNotNull(asset, file + " is one asset under the catalog licences folder");
            Assert.AreEqual(id, asset.Id, "a stable id");
            Assert.AreSame(asset, Shipped(id), "the runtime catalog finds it");
            Assert.IsTrue(asset.NotSoldOverCounter, "limited class: never sold over a counter");
            Assert.IsFalse(asset.SoldOverCounter);
            Assert.IsFalse(asset.Catalog.Listed, "no wares book lists it");
            Assert.IsEmpty(asset.PermittedSpeciesIds ?? new string[0], "it gates no species yet");
            Assert.IsFalse(string.IsNullOrWhiteSpace(asset.DisplayName));
        }

        [Test]
        public void EveryOtherShippedLicence_IsStillSoldOverACounter()
        {
            foreach (LicenseDef l in CatalogSource.Licenses())
                if (l.Id != LobsterLicence && l.Id != RockCrabLicence)
                    Assert.IsTrue(l.SoldOverCounter, l.Id + " is an ordinary counter licence");
        }

        // ---- the catch behaves exactly as before ------------------------------------------------

        [TestCase(Lobster)]
        [TestCase(RockCrab)]
        [TestCase(GreenCrab)]
        public void NoShippedLicence_GatesLobsterOrCrab_SoNothingIsReleased(string species)
        {
            IReadOnlyList<LicenseDef> live = CatalogSource.Licenses();
            Assert.IsNull(CatchLicensePolicy.RequiredLicenseFor(species, live), species + " needs no licence yet");
            Assert.IsTrue(CatchLicensePolicy.MayLand(species, live, new Licences()));
            Assert.IsFalse(UnlicensedCatch.MustRelease(species, null, live, new Licences()),
                           species + " is kept with an empty licence wallet");
            Assert.IsFalse(UnlicensedCatch.MustRelease(species, null, live, null), "and with no wallet at all");
        }

        [Test]
        public void TheStarterPots_StillKeepLobsterAndRockCrab()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            Assert.IsNotNull(config, "the shipped GameConfig");
            var kit = config.StarterPotKit.Where(e => e.Count > 0).Select(e => e.TrapDefId).ToList();
            CollectionAssert.Contains(kit, "trap.lobster", "the starter kit still hands lobster pots");
            CollectionAssert.Contains(kit, "trap.crab", "and a crab pot");

            List<TrapDef> traps = Traps();
            var caught = new HashSet<string>();
            foreach (string trapId in kit)
            {
                TrapDef trap = traps.SingleOrDefault(t => t.Id == trapId);
                Assert.IsNotNull(trap, trapId + " is an authored trap");
                foreach (string fish in trap.AllowedCatchFishIds) caught.Add(fish);
            }
            CollectionAssert.IsSupersetOf(caught, new[] { Lobster, RockCrab }, "the starter pots catch both");

            UnlicensedCatch.UseCatalog(CatalogSource.Licenses());   // the live catalog, exactly as the haul reads it
            var wallet = new Licences();                            // a new game holds no lobster or crab licence
            foreach (string fish in caught)
                if (fish == Lobster || fish == RockCrab || fish == GreenCrab)
                    Assert.IsFalse(UnlicensedCatch.MustRelease(fish, null, UnlicensedCatch.LiveCatalog(wallet), wallet),
                                   fish + " from a starter pot is kept, as on main");
        }

        // ---- no counter sells it ----------------------------------------------------------------

        private LicenseVendor Vendor(string sellerId)
        {
            var go = new GameObject("LicenceCounter");
            _spawned.Add(go);
            var vendor = go.AddComponent<LicenseVendor>();
            var so = new SerializedObject(vendor);
            so.FindProperty("_sellerId").stringValue = sellerId;
            so.ApplyModifiedPropertiesWithoutUndo();
            return vendor;
        }

        private LicenseDef ListedLimited(string sellerId)
        {
            var def = ScriptableObject.CreateInstance<LicenseDef>();
            _spawned.Add(def);
            def.Id = "license.test_limited";
            def.Price = 10;
            def.NotSoldOverCounter = true;
            def.PermittedSpeciesIds = new string[0];
            def.Catalog = new CatalogListing { Listed = true, Sellers = new[] { sellerId } };
            return def;
        }

        [Test]
        public void TheLicenceCounter_NeverQuotesOrSellsALimitedLicence_AndChargesNothing()
        {
            const string seller = "seller.test_counter";
            LicenseVendor vendor = Vendor(seller);
            LicenseDef limited = ListedLimited(seller);
            var licences = new Licences();
            var wallet = new Wallet(1000);

            Assert.IsFalse(vendor.Quote(limited, wallet.Money, null, licences).CanBuy, "no quote to buy");
            Assert.IsFalse(vendor.TryBuy(limited, wallet, licences, null), "the counter refuses");
            Assert.AreEqual(1000, wallet.Money, "nothing is charged");
            Assert.IsFalse(licences.IsLicensed(limited.Id), "nothing is granted");

            foreach (string id in new[] { LobsterLicence, RockCrabLicence })
            {
                Assert.IsFalse(vendor.TryBuy(Shipped(id), wallet, licences, null), id);
                Assert.IsFalse(licences.IsLicensed(id), id);
            }
            Assert.AreEqual(1000, wallet.Money);
        }

        [Test]
        public void TheWaresBook_SkipsALimitedLicence_EvenWhenItsListingNamesTheSeller()
        {
            const string seller = "seller.test_counter";
            LicenseVendor vendor = Vendor(seller);
            LicenseDef limited = ListedLimited(seller);
            var ordinary = ScriptableObject.CreateInstance<LicenseDef>();
            _spawned.Add(ordinary);
            ordinary.Id = "license.test_ordinary";
            ordinary.Price = 10;
            ordinary.PermittedSpeciesIds = new string[0];
            ordinary.Catalog = new CatalogListing { Listed = true, Sellers = new[] { seller } };

            var arms = new BuyCatalog.SellerArms(null, null, null, null, null, null, vendor);
            var stock = new BuyCatalog.CatalogStock(null, null, null, null, null, null,
                                                    new List<LicenseDef> { limited, ordinary });
            var rows = new List<BuyRow>();
            BuyCatalog.BuildFrom(arms, stock, 1000, SaveMigration.NewGame(), new Licences(), rows);

            var ids = rows.Select(r => r.Id).ToList();
            CollectionAssert.Contains(ids, ordinary.Id, "an ordinary licence is still on the counter");
            CollectionAssert.DoesNotContain(ids, limited.Id, "a limited-class licence never is");
        }
    }
}
