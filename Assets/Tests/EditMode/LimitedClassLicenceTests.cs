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
    /// counter ever offers or sells one. Each gates its one species (owner ruling 2026-12-04): without the licence lobster and rock crab go
    /// back, green crab stays free, and the licence stays a real one a later holder keeps his catch with.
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

        [TestCase(LobsterLicence, "LobsterLicense.asset", Lobster)]
        [TestCase(RockCrabLicence, "RockCrabLicense.asset", RockCrab)]
        public void TheLicence_IsShippedData_LimitedClass_Unlisted_AndGatesItsOneSpecies(string id, string file, string species)
        {
            var asset = AssetDatabase.LoadAssetAtPath<LicenseDef>(LicenceFolder + "/" + file);
            Assert.IsNotNull(asset, file + " is one asset under the catalog licences folder");
            Assert.AreEqual(id, asset.Id, "a stable id");
            Assert.AreSame(asset, Shipped(id), "the runtime catalog finds it");
            Assert.IsTrue(asset.NotSoldOverCounter, "limited class: never sold over a counter");
            Assert.IsFalse(asset.SoldOverCounter);
            Assert.IsFalse(asset.Catalog.Listed, "no wares book lists it");
            CollectionAssert.AreEqual(new[] { species }, asset.PermittedSpeciesIds,
                                      "owner ruling 2026-12-04: the limited class gates its species");
            Assert.IsFalse(string.IsNullOrWhiteSpace(asset.DisplayName));
        }

        [Test]
        public void EveryOtherShippedLicence_IsStillSoldOverACounter()
        {
            foreach (LicenseDef l in CatalogSource.Licenses())
                if (l.Id != LobsterLicence && l.Id != RockCrabLicence)
                    Assert.IsTrue(l.SoldOverCounter, l.Id + " is an ordinary counter licence");
        }

        // ---- the catch gate ------------------------------------------------------------------------

        [TestCase(Lobster, LobsterLicence)]
        [TestCase(RockCrab, RockCrabLicence)]
        public void LobsterAndRockCrab_NeedTheirLimitedLicence_AndGoBackWithoutIt(string species, string licence)
        {
            IReadOnlyList<LicenseDef> live = CatalogSource.Licenses();
            Assert.AreEqual(licence, CatchLicensePolicy.RequiredLicenseFor(species, live));
            Assert.IsTrue(UnlicensedCatch.MustRelease(species, null, live, new Licences()),
                          species + " goes back with an empty licence wallet");
            Assert.IsTrue(UnlicensedCatch.MustRelease(species, null, live, null), "and with no wallet at all");

            var held = new Licences();
            held.Grant(licence);
            Assert.IsFalse(UnlicensedCatch.MustRelease(species, null, live, held),
                           "the licence stays real: whoever holds it keeps the catch");
        }

        [Test]
        public void GreenCrab_StaysFree()
        {
            IReadOnlyList<LicenseDef> live = CatalogSource.Licenses();
            Assert.IsNull(CatchLicensePolicy.RequiredLicenseFor(GreenCrab, live));
            Assert.IsFalse(UnlicensedCatch.MustRelease(GreenCrab, null, live, new Licences()));
        }

        [Test]
        public void TheStarterPots_AreTheCrabPotAlone_WhichKeepsGreenCrab_AndReturnsRockCrab()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            Assert.IsNotNull(config, "the shipped GameConfig");
            var kit = config.StarterPotKit.Where(e => e.Count > 0).Select(e => e.TrapDefId).ToList();
            CollectionAssert.AreEqual(new[] { "trap.crab" }, kit,
                                      "lobster pots come from the old fisher once the dory is mended");

            TrapDef crabPot = Traps().SingleOrDefault(t => t.Id == "trap.crab");
            Assert.IsNotNull(crabPot, "an authored trap");
            CollectionAssert.AreEquivalent(new[] { RockCrab, GreenCrab }, crabPot.AllowedCatchFishIds);

            UnlicensedCatch.UseCatalog(CatalogSource.Licenses());   // the live catalog, exactly as the haul reads it
            var wallet = new Licences();                            // a new game holds no limited licence
            IReadOnlyList<LicenseDef> live = UnlicensedCatch.LiveCatalog(wallet);
            Assert.IsTrue(UnlicensedCatch.MustRelease(RockCrab, null, live, wallet), "rock crab goes back");
            Assert.IsFalse(UnlicensedCatch.MustRelease(GreenCrab, null, live, wallet), "green crab is kept");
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
