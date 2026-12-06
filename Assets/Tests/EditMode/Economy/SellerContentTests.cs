using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.Economy
{
    public class SellerContentTests
    {
        const string IslandSeller = "seller.leblancs";
        const string BoatGearSeller = "seller.nmc_boat_gear_wholesaler";
        const string SounderId = "instrument.depth_sounder";
        const string OutboardId = "boat.dory_outboard";

        // Ruling 2026-11-25: these four mending supplies are given by villagers, not sold.
        // Remove an id from this exemption when its sourcing rule changes.
        static readonly string[] VillagerGivenMendingSupplyIds =
        {
            "supply.copper_nails",
            "supply.linseed_paint",
            "supply.oakum",
            "supply.patch_plank",
        };

        static ICatalogListing[] Offers() => AssetDatabase.FindAssets("t:ScriptableObject",
                new[] { "Assets/_Project/Data" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadMainAssetAtPath).OfType<ICatalogListing>().ToArray();

        [Test]
        public void EveryOffer_NamesRealSellers_AndEachSellerOffersAnItemOnce()
        {
            var sellers = Resources.LoadAll<SellerDef>(SellerDirectory.ResourceFolder).ToDictionary(s => s.Id);
            var pairs = new HashSet<string>();
            var offers = Offers();
            Assert.That(offers, Is.Not.Empty);
            foreach (var offer in offers)
            {
                // This unlisted, free identity supplies the starting kit's label, not a sale.
                if (offer.ListingId == "gear.headlamp")
                {
                    Assert.That(offer.Catalog.Listed, Is.False);
                    Assert.That(((GearOffer)offer).Price, Is.Zero);
                    Assert.That(offer.Catalog.Sellers, Is.Empty);
                    continue;
                }
                if (VillagerGivenMendingSupplyIds.Contains(offer.ListingId))
                {
                    AssertVillagerGivenMendingSupply(offer);
                    continue;
                }
                // A limited-class licence is issued and passed between fishers; no counter sells it.
                if (offer is LicenseDef limited && limited.NotSoldOverCounter)
                {
                    Assert.That(offer.Catalog.Listed, Is.False, offer.ListingId + " is limited class");
                    Assert.That(offer.Catalog.Sellers ?? new string[0], Is.Empty,
                        offer.ListingId + " is limited class and names no seller");
                    continue;
                }
                Assert.That(offer.Catalog.Sellers, Is.Not.Null.And.Not.Empty, offer.ListingId + " names no seller");
                string item = offer is VehicleOffer vehicle ? vehicle.VehicleId :
                    offer is PotOffer pot ? pot.TrapDefId : offer.ListingId;
                Assert.That(item, Is.Not.Null.And.Not.Empty, offer.ListingId + " names no item");
                foreach (string seller in offer.Catalog.Sellers)
                {
                    Assert.That(seller, Is.Not.Null.And.Not.Empty, offer.ListingId);
                    Assert.That(sellers.ContainsKey(seller), Is.True, offer.ListingId + " names missing seller " + seller);
                    Assert.That(pairs.Add(seller + "|" + item), Is.True,
                        "Duplicate offer for item " + item + " at " + seller);
                }
                if (offer is VehicleOffer v)
                    Assert.That(offer.Catalog.Sellers, Does.Contain(v.SellerId), v.Id + " purchase seller differs from catalog");
            }
        }

        static void AssertVillagerGivenMendingSupply(ICatalogListing offer)
        {
            Assert.That(offer, Is.InstanceOf<SupplyDef>(), offer.ListingId);
            Assert.That(offer.Catalog.Listed, Is.False, offer.ListingId + " is given by villagers");
            Assert.That(offer.Catalog.Sellers, Is.Not.Null.And.Empty,
                offer.ListingId + " gained a seller; update the named villager-given exemption");
        }

        [TestCaseSource(nameof(VillagerGivenMendingSupplyIds))]
        public void VillagerGivenMendingSupply_ExistsExactlyOnceAndRemainsUnsold(string id)
        {
            var matches = Offers().Where(offer => offer.ListingId == id).ToArray();
            Assert.That(matches, Has.Length.EqualTo(1), id);
            AssertVillagerGivenMendingSupply(matches[0]);
        }

        [TestCaseSource(nameof(VillagerGivenMendingSupplyIds))]
        public void VillagerGivenMendingSupply_RejectsASellerUntilTheExemptionIsUpdated(string id)
        {
            var original = (SupplyDef)Offers().Single(offer => offer.ListingId == id);
            var copy = Object.Instantiate(original);
            try
            {
                copy.Catalog.Sellers = new[] { IslandSeller };
                Assert.Throws<AssertionException>(() => AssertVillagerGivenMendingSupply(copy));
            }
            finally { Object.DestroyImmediate(copy); }
        }

        [Test]
        public void OffersBySeller_MatchTheShippedCensus()
        {
            var sellers = Resources.LoadAll<SellerDef>(SellerDirectory.ResourceFolder).ToDictionary(s => s.Id);
            var offers = Offers();
            Assert.That(offers.Length, Is.EqualTo(77),
                "including the four unlisted mending supplies, the starting headlamp and the two limited-class licences");
            var expected = new Dictionary<string, int>
            {
                { "seller.hectors_barrel", 1 },
                { "seller.leblancs", 21 },
                { "seller.nmc_boat_gear_wholesaler", 10 },
                { "seller.nmc_chandlery", 1 },
                { "seller.nmc_fishing_gear_wholesaler", 13 },
                { "seller.nmc_harbourmaster", 1 },
                { "seller.nmc_industrial_yard", 4 },
                { "seller.nmc_vehicle_dealer", 13 },
                { "seller.nmc_wharf_market", 0 },
                { "seller.nmc_yard", 20 },
            };
            Assert.That(sellers.Keys, Is.EquivalentTo(expected.Keys));
            foreach (var row in expected)
                Assert.That(offers.Sum(o => (o.Catalog.Sellers ?? new string[0]).Count(id => id == row.Key)),
                    Is.EqualTo(row.Value), row.Key);
            Assert.That(offers.Sum(o => (o.Catalog.Sellers ?? new string[0]).Length), Is.EqualTo(84));
        }

        // Main carries no classification or seller-region fields. Derive the same hardware rule from
        // its existing offer types and fitted-outboard identity, without changing serialized data.
        static bool IsBoatHardware(ICatalogListing offer) =>
            offer is InstrumentOffer || (offer is ShipwrightOffer && offer.ListingId == OutboardId);

        [Test]
        public void IslandStore_OffersNoBoatHardware_AfterSounderRelocation()
        {
            var sellers = Resources.LoadAll<SellerDef>(SellerDirectory.ResourceFolder).ToDictionary(s => s.Id);
            Assert.That(sellers.ContainsKey(IslandSeller), Is.True);
            Assert.That(sellers.ContainsKey(BoatGearSeller), Is.True);
            AssertHardwareSellers(Offers(), sellers);
        }

        static void AssertHardwareSellers(ICatalogListing[] offers, Dictionary<string, SellerDef> sellers)
        {
            var sounder = offers.Single(o => o.ListingId == SounderId);
            Assert.That(sounder.Catalog.Sellers, Is.EquivalentTo(new[] { BoatGearSeller }),
                "The sounder now has exactly its shipped mainland seller");
            var hardware = offers.Where(IsBoatHardware).ToArray();
            Assert.That(hardware.Select(o => o.ListingId), Is.EquivalentTo(new[]
            {
                "boat.dory_outboard",
                "instrument.autopilot",
                "instrument.compass_dome",
                "instrument.compass_flush",
                "instrument.depth_sounder",
                "instrument.fish_finder",
                "instrument.gps",
                "instrument.loran",
                "instrument.radar",
                "instrument.wind_dial",
                "instrument.wind_display",
            }), "Every helm instrument and the fitted outboard stays in the hardware census");
            foreach (var offer in hardware)
            {
                Assert.That(offer.Catalog.Sellers, Is.Not.Null.And.Not.Empty, offer.ListingId);
                foreach (string seller in offer.Catalog.Sellers)
                {
                    Assert.That(sellers.ContainsKey(seller), Is.True, offer.ListingId + " names missing seller " + seller);
                    Assert.That(seller, Is.Not.EqualTo(IslandSeller), offer.ListingId + " boat hardware belongs off the island");
                }
            }
        }

        [Test]
        public void SounderRelocation_AcceptsExactlyTheShippedMainlandSeller()
        {
            WithSounderSellers(new[] { BoatGearSeller }, (offers, sellers) => AssertHardwareSellers(offers, sellers));
        }

        static IEnumerable<TestCaseData> InvalidSounderSellers()
        {
            yield return new TestCaseData((object)new string[0]);
            yield return new TestCaseData((object)new[] { IslandSeller });
            yield return new TestCaseData((object)new[] { IslandSeller, BoatGearSeller });
            yield return new TestCaseData((object)new[] { BoatGearSeller, BoatGearSeller });
            yield return new TestCaseData((object)new[] { "seller.nmc_chandlery" });
        }

        [TestCaseSource(nameof(InvalidSounderSellers))]
        public void SounderRelocation_RejectsMissingDuplicateIslandOrUnrelatedSellers(string[] sellerIds)
        {
            WithSounderSellers(sellerIds, (offers, sellers) =>
                Assert.Throws<AssertionException>(() => AssertHardwareSellers(offers, sellers)));
        }

        static void WithSounderSellers(string[] sellerIds,
            System.Action<ICatalogListing[], Dictionary<string, SellerDef>> check)
        {
            var offers = Offers();
            int index = System.Array.FindIndex(offers, o => o.ListingId == SounderId);
            var copy = Object.Instantiate((InstrumentOffer)offers[index]);
            try
            {
                copy.Catalog.Sellers = sellerIds;
                offers[index] = copy;
                check(offers, Resources.LoadAll<SellerDef>(SellerDirectory.ResourceFolder).ToDictionary(s => s.Id));
            }
            finally { Object.DestroyImmediate(copy); }
        }

        [TestCase(IslandSeller)]
        [TestCase("seller.missing")]
        public void OutboardFitting_CannotEscapeHardwareChecks_WithAnIslandOrUnknownSeller(string seller)
        {
            var offers = Offers();
            int index = System.Array.FindIndex(offers, o => o.ListingId == OutboardId);
            var copy = Object.Instantiate((ShipwrightOffer)offers[index]);
            try
            {
                Assert.That(IsBoatHardware(copy), Is.True, "The fitted outboard's type and id always classify it");
                copy.Catalog.Sellers = new[] { seller };
                offers[index] = copy;
                var sellers = Resources.LoadAll<SellerDef>(SellerDirectory.ResourceFolder).ToDictionary(s => s.Id);
                Assert.Throws<AssertionException>(() => AssertHardwareSellers(offers, sellers));
            }
            finally { Object.DestroyImmediate(copy); }
        }

        [Test]
        public void EveryCatalogAndConversationSeller_HasUniqueDataAndValidKeeper()
        {
            var sellers = Resources.LoadAll<SellerDef>(SellerDirectory.ResourceFolder);
            Assert.AreEqual(10, sellers.Length,
                "six existing counters, two authored vehicle sellers and the two NMC wholesalers receive identities");
            var byId = new Dictionary<string, SellerDef>();
            foreach (var seller in sellers)
            {
                Assert.IsFalse(byId.ContainsKey(seller.Id), "duplicate seller " + seller.Id);
                byId.Add(seller.Id, seller);
                StringAssert.StartsWith("seller.", seller.Id);
                StringAssert.StartsWith("trade.", seller.TradeId);
                Assert.IsTrue(AssetDatabase.GetAssetPath(seller).StartsWith(SellerDirectory.AssetFolder + "/"));
            }

            var npcIds = new HashSet<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:NpcDef", new[] { "Assets/_Project/Data" }))
            {
                var npc = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(guid)));
                string npcId = npc.FindProperty("Id").stringValue;
                npcIds.Add(npcId);
                Object dialogue = npc.FindProperty("Dialogue").objectReferenceValue;
                if (dialogue == null) continue;
                var options = new SerializedObject(dialogue).FindProperty("Options");
                for (int i = 0; i < options.arraySize; i++)
                    foreach (string field in new[] { "CatalogSellerId", "SellAtSellerId" })
                    {
                        string sellerId = options.GetArrayElementAtIndex(i).FindPropertyRelative(field).stringValue;
                        if (string.IsNullOrEmpty(sellerId)) continue;
                        Assert.IsTrue(byId.ContainsKey(sellerId), "conversation seller missing: " + sellerId);
                        Assert.AreEqual(npcId, byId[sellerId].KeeperNpcId, "keeper comes from the existing speaker data");
                    }
            }
            foreach (var seller in sellers)
                if (!string.IsNullOrEmpty(seller.KeeperNpcId))
                    Assert.IsTrue(npcIds.Contains(seller.KeeperNpcId), "keeper must resolve: " + seller.Id);

            foreach (string sellerId in new[] { "seller.nmc_vehicle_dealer", "seller.nmc_industrial_yard" })
            {
                Assert.IsTrue(byId.ContainsKey(sellerId), "authored vehicle seller missing: " + sellerId);
                Assert.AreEqual("", byId[sellerId].KeeperNpcId, "vehicle keepers have not been authored");
                Assert.AreEqual("trade.vehicles", byId[sellerId].TradeId);
            }

            // The two wholesalers (ruling 11-16): their buildings, identities and offers, and now their keepers.
            foreach (var (sellerId, tradeId, keeperId) in new[]
                     {
                         ("seller.nmc_boat_gear_wholesaler", "trade.boat_gear_wholesale", "npc.lionel_cormier"),
                         ("seller.nmc_fishing_gear_wholesaler", "trade.fishing_gear_wholesale", "npc.bernadette_pitre"),
                     })
            {
                Assert.IsTrue(byId.ContainsKey(sellerId), "wholesaler seller missing: " + sellerId);
                Assert.AreEqual(keeperId, byId[sellerId].KeeperNpcId, "the wholesaler's keeper");
                Assert.AreEqual(tradeId, byId[sellerId].TradeId);
            }

            foreach (string guid in AssetDatabase.FindAssets("t:ScriptableObject", new[] { CatalogSource.CatalogFolderPath }))
            {
                var listing = AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as ICatalogListing;
                if (listing == null) continue;
                if (listing is LicenseDef licence && licence.Catalog.Listed)
                {
                    Assert.IsNotEmpty(licence.Catalog.Sellers, licence.Id + " is for sale without a seller");
                    Assert.GreaterOrEqual(licence.Price, 0, licence.Id + " has a negative fee");
                    foreach (string sellerId in licence.Catalog.Sellers)
                        CollectionAssert.Contains(CatalogSource.For<LicenseDef>(sellerId), licence,
                            licence.Id + " must resolve through the seller's runtime catalog");
                }
                if (listing.Catalog.Sellers == null) continue;
                foreach (string sellerId in listing.Catalog.Sellers)
                    Assert.IsTrue(byId.ContainsKey(sellerId), "catalog seller missing: " + sellerId);
            }
        }

        [Test]
        public void ExistingFuelAndHomeTills_KeepUnassignedKeepersAndAuthoredTrades()
        {
            foreach (string type in new[] { "FuelStationDef", "HomeDef" })
            {
                var assets = AssetDatabase.FindAssets("t:" + type, new[] { "Assets/_Project/Data" });
                Assert.AreEqual(type == "FuelStationDef" ? 2 : 10, assets.Length);
                foreach (string guid in assets)
                {
                    var asset = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(guid)));
                    Assert.AreEqual("", asset.FindProperty("KeeperNpcId").stringValue, "do not guess a keeper");
                    Assert.AreEqual(type == "FuelStationDef" ? "trade.fuel" : "trade.housing", asset.FindProperty("TradeId").stringValue);
                }
            }
        }

        [Test]
        public void MissingAndDuplicateSellerDefinitions_FailToUnknown()
        {
            Assert.AreEqual("unknown", SellerDirectory.Resolve("seller.missing", null).MerchantId);
            var one = ScriptableObject.CreateInstance<SellerDef>();
            var two = ScriptableObject.CreateInstance<SellerDef>();
            try
            {
                one.Id = two.Id = "seller.test";
                one.KeeperNpcId = "npc.one";
                two.KeeperNpcId = "npc.two";
                var resolved = SellerDirectory.Resolve("seller.test", new[] { one, two });
                Assert.AreEqual(TradeCounterparty.UnknownId, resolved.MerchantId);
                Assert.AreEqual("seller.test", resolved.VendorId);
                Assert.AreEqual(TradeCounterparty.UnknownId, resolved.TradeId);
            }
            finally
            {
                Object.DestroyImmediate(one);
                Object.DestroyImmediate(two);
            }
        }
    }
}
