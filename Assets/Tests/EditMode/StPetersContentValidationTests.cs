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
    /// St Peters opening — content validation for the NEW economy data (licences, gear offers, the clam,
    /// the damaged-dory offer). Mirrors <see cref="ContentValidationTests"/>'s rules over the real assets
    /// in Data/: unique non-empty ids, resolvable cross-references, sane prices. Catches a copy-pasted id,
    /// a licence that permits a species that doesn't exist, or a damaged offer with no repair cost — as
    /// the St Peters content grows.
    /// </summary>
    public class StPetersContentValidationTests
    {
        private const string DataRoot = "Assets/_Project/Data";

        [Test]
        public void FirstWeekWords_MentionOutsidePlacesOnlyOnTheShrinkingExceptionList()
        {
            var corpus = FirstWeekTextCorpus.Read();
            var guard = new FirstWeekTextGuard(corpus.Outside);
            var mentions = guard.Scan(corpus.Fields);
            var exceptions = JsonUtility.FromJson<FirstWeekTextGuard.ExceptionAsset>(
                System.IO.File.ReadAllText(FirstWeekTextCorpus.ExceptionsPath));
            Assert.That(exceptions.Lines, Is.Not.Null, "The exception asset must contain its explicit list.");
            foreach (var category in corpus.Counts)
                TestContext.WriteLine(category.Key + ": " + category.Value + " text fields");
            foreach (var mention in mentions) TestContext.WriteLine(mention.ToString());
            Assert.That(guard.Problems(mentions, exceptions.Lines), Is.Empty,
                "First-week words must stay on the island. Remove an exception as soon as its line is corrected.");
        }

        private static List<T> LoadAll<T>() where T : Object
        {
            var list = new List<T>();
            foreach (string guid in AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { DataRoot }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<T>(path);
                if (asset != null) list.Add(asset);
            }
            return list;
        }

        // ---- licences -------------------------------------------------------------------------

        // Region declarations are included even when a producer has not been wired yet.
        // Each exception is a missing mapping, never permission to name a broken licence.
        private static readonly Dictionary<string, string> KnownStPetersCatchLicenceGaps =
            new Dictionary<string, string>
            {
                { "fish.lobster", "The lobster pot has no authored licence mapping." },
                { "fish.atlantic_herring", "Net-only region content has no licence mapping." },
                { "fish.atlantic_surf_clam", "The shellfish licence does not list surf clams." },
                { "fish.green_crab", "The crab pot has no authored licence mapping." },
                { "fish.mackerel", "The summer rod catch has no licence mapping." },
                { "fish.northern_quahog", "The shellfish licence does not list quahogs." },
                { "fish.rainbow_smelt", "The seasonal rod species has no licence mapping." },
                { "fish.rock_crab", "The crab pot has no authored licence mapping." },
                { "fish.striped_bass", "The moving-water rod species has no licence mapping." },
                { "fish.winter_flounder", "The seasonal rod species has no licence mapping." },
            };

        [Test]
        public void StPetersCatchCensus_EveryDeclaredSpeciesHasAResolvableLicence_ExceptNamedKnownGaps()
        {
            var fish = LoadAll<FishSpeciesDef>().Where(f => f.RegionAllowed("region.st_peters"))
                .OrderBy(f => f.Id, System.StringComparer.Ordinal).ToArray();
            var licences = LoadAll<LicenseDef>();
            var licenceIds = new HashSet<string>(licences.Select(l => l.Id));
            var traps = LoadAll<TrapDef>();
            var library = AssetDatabase.LoadAssetAtPath<FishSpeciesLibrary>(
                "Assets/_Project/Resources/FishSpeciesLibrary.asset");
            Assert.IsNotNull(library, "St Peters census: runtime species library is missing");
            Assert.IsNotEmpty(fish, "St Peters census: no region species were loaded");
            var gaps = new HashSet<string>();
            var errors = new List<string>();
            foreach (var f in fish)
            {
                bool registered = library.Species != null && library.Species.Contains(f);
                if (!registered)
                    errors.Add($"{f.Id}: declared St Peters species is missing from the runtime species library");
                var mappings = licences.Where(l => l.PermittedSpeciesIds != null
                    && l.PermittedSpeciesIds.Contains(f.Id)).ToArray();
                string required = CatchLicensePolicy.RequiredLicenseFor(f.Id, licences);
                if (string.IsNullOrWhiteSpace(required))
                {
                    gaps.Add(f.Id);
                    if (!KnownStPetersCatchLicenceGaps.ContainsKey(f.Id))
                        errors.Add($"{f.Id}: catchable St Peters species has no licence id");
                }
                else if (!licenceIds.Contains(required))
                    errors.Add($"{f.Id}: licence '{required}' does not exist");

                foreach (var mapping in mappings)
                    if (string.IsNullOrWhiteSpace(mapping.Id))
                        errors.Add($"{f.Id}: {AssetDatabase.GetAssetPath(mapping)} has a blank licence id");

                string sellers = string.Join(", ", mappings.Where(l => l.Catalog.Listed)
                    .SelectMany(l => l.Catalog.Sellers ?? new string[0]).Distinct().OrderBy(s => s));
                string pots = string.Join(", ", traps.Where(t => t.AllowedCatchFishIds != null
                    && t.AllowedCatchFishIds.Contains(f.Id)).Select(t => t.Id).OrderBy(s => s));
                TestContext.WriteLine($"{f.Id} | gear={f.AllowedGear} | seasons={f.Seasons} | " +
                    $"tide=[{f.MinTide}, {f.MaxTide}] | hours=[{f.StartHour}, {f.EndHour}); " +
                    $"second=[{f.SecondStartHour}, {f.SecondEndHour}) | moving={f.MovingWaterOnly} | " +
                    $"licence={required ?? "MISSING"} | sellers={sellers} | traps={pots} | " +
                    $"registered={registered}");
            }
            foreach (var known in KnownStPetersCatchLicenceGaps)
            {
                Assert.IsNotEmpty(known.Value, $"{known.Key}: known gap needs a reason");
                if (!gaps.Contains(known.Key))
                    errors.Add($"{known.Key}: known licence gap is stale; remove it after fixing the mapping");
            }
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        [Test]
        public void Licenses_Exist_AndHaveNonEmptyUniqueIds()
        {
            var licenses = LoadAll<LicenseDef>();
            Assert.IsNotEmpty(licenses, "the St Peters opening must ship at least the cod licence");

            var seen = new Dictionary<string, string>();
            foreach (var l in licenses)
            {
                string path = AssetDatabase.GetAssetPath(l);
                Assert.IsFalse(string.IsNullOrWhiteSpace(l.Id), $"{path}: LicenseDef has an empty id");
                Assert.IsFalse(seen.ContainsKey(l.Id), $"duplicate LicenseDef id '{l.Id}' in '{path}' and '{(seen.TryGetValue(l.Id, out var o) ? o : "?")}'");
                seen[l.Id] = path;
                Assert.GreaterOrEqual(l.Price, 0, $"{path}: licence fee must be non-negative");
            }
        }

        [Test]
        public void CodLicense_Exists_AndPermitsCod()
        {
            LicenseDef cod = null;
            foreach (var l in LoadAll<LicenseDef>())
                if (l.Id == "license.cod") cod = l;

            Assert.IsNotNull(cod, "the cod licence (license.cod) must exist for the St Peters opening");
            CollectionAssert.Contains(cod.PermittedSpeciesIds, "fish.atlantic_cod",
                "the cod licence must permit Atlantic cod (the rod-fishes-cod gate)");
        }

        [Test]
        public void LicensePermittedSpecies_ResolveToRealFish()
        {
            var fishIds = new HashSet<string>();
            foreach (var f in LoadAll<FishSpeciesDef>())
                if (!string.IsNullOrWhiteSpace(f.Id)) fishIds.Add(f.Id);

            foreach (var l in LoadAll<LicenseDef>())
            {
                string path = AssetDatabase.GetAssetPath(l);
                if (l.PermittedSpeciesIds == null) continue;
                foreach (var sid in l.PermittedSpeciesIds)
                {
                    Assert.IsFalse(string.IsNullOrWhiteSpace(sid), $"{path}: a blank permitted-species id");
                    Assert.IsTrue(fishIds.Contains(sid),
                        $"{path}: permitted species '{sid}' resolves to no FishSpeciesDef");
                }
            }
        }

        [Test]
        public void ClamLicense_Exists_AndPermitsTheClam_WithoutDisturbingTheCodLicense()
        {
            LicenseDef clam = null, cod = null;
            foreach (var l in LoadAll<LicenseDef>())
            {
                if (l.Id == "license.clam") clam = l;
                if (l.Id == "license.cod") cod = l;
            }

            Assert.IsNotNull(clam, "the clam licence (license.clam) must exist — the first licence the " +
                                   "player buys, at the island general store (plan-to-m1 §7.5)");
            CollectionAssert.Contains(clam.PermittedSpeciesIds, "fish.soft_shell_clam",
                "the clam licence must permit the soft-shell clam (the flats gate)");

            Assert.IsNotNull(cod, "license.cod remains separate from the first shellfish licence; " +
                                  "the first-week canon requires an island seller for it");
            CollectionAssert.DoesNotContain(clam.PermittedSpeciesIds, "fish.atlantic_cod",
                "the clam licence must not quietly unlock cod as well — licence two is the earned one");
        }

        /// <summary>
        /// ⭐ THE DEADLOCK GUARD, and the reason this is a test rather than a comment.
        /// <c>CatchLicensePolicy.MayLand</c> FAILS CLOSED, so once the clam dig consults the gate, a player
        /// who cannot afford the clam licence has no income at all — clams are day one's only earner. §7.5's
        /// ruled fix is that Aunt Ginny FRONTS the fee. If someone reprices the licence above what she
        /// fronts, the opening soft-locks and nothing else in the suite would notice.
        /// </summary>
        [Test]
        public void TheFrontedFee_AlwaysCoversTheClamLicence()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(
                "Assets/_Project/Data/Config/GameConfig.asset");
            Assert.IsNotNull(config, "the shared GameConfig asset exists");

            LicenseDef clam = null;
            foreach (var l in LoadAll<LicenseDef>())
                if (l.Id == "license.clam") clam = l;
            Assert.IsNotNull(clam, "the clam licence must exist");

            Assert.GreaterOrEqual(config.FrontedLicenceFee, clam.Price,
                $"Ginny fronts ₲{config.FrontedLicenceFee} but the clam licence costs ₲{clam.Price} — the " +
                "player could not buy it, and with the catch gate failing closed that is a soft-locked " +
                "opening. Raise GameConfig.FrontedLicenceFee or lower the licence fee (§7.5).");
        }

        // ---- supplies (the consumable cold chain) ----------------------------------------------

        [Test]
        public void Supplies_Exist_AndHaveNonEmptyUniqueIds_AndSanePrices()
        {
            var supplies = LoadAll<SupplyDef>();
            Assert.IsNotEmpty(supplies, "the island store stocks at least ice (supply.ice)");

            var seen = new Dictionary<string, string>();
            foreach (var s in supplies)
            {
                string path = AssetDatabase.GetAssetPath(s);
                Assert.IsFalse(string.IsNullOrWhiteSpace(s.Id), $"{path}: SupplyDef has an empty id");
                Assert.IsFalse(seen.ContainsKey(s.Id),
                    $"duplicate SupplyDef id '{s.Id}' in '{path}' and '{(seen.TryGetValue(s.Id, out var o) ? o : "?")}'");
                seen[s.Id] = path;
                Assert.Greater(s.Price, 0, $"{path}: a consumable must cost something, or it is not a sink");
                Assert.IsFalse(string.IsNullOrWhiteSpace(s.DisplayName), $"{path}: needs a player-facing name");
            }

            Assert.IsTrue(seen.ContainsKey("supply.ice"),
                "ice must exist — it is what makes cold carriable away from Ginny's freezer (§7.3)");
        }

        // ---- bait (prices, lot sizes and seasonal preferences) ---------------------------------

        [Test]
        public void Baits_SellInSaneLots_AndCapelinCarriesTheRepricedValue()
        {
            BaitDef capelin = null;
            foreach (var b in LoadAll<BaitDef>())
            {
                string path = AssetDatabase.GetAssetPath(b);
                Assert.IsFalse(string.IsNullOrWhiteSpace(b.Id), $"{path}: BaitDef has an empty id");
                Assert.Greater(b.Price, 0, $"{path}: bait that costs nothing is not a running cost");
                Assert.GreaterOrEqual(b.LotSize, 1,
                    $"{path}: a lot must be at least one bait, or a purchase charges for nothing");
                if (b.Id == "bait.capelin") capelin = b;
            }

            Assert.IsNotNull(capelin, "bait.capelin must exist");
            Assert.AreEqual(2, capelin.Price,
                "capelin is repriced to 2₲ (m1-progression-pacing §7.4's own recommendation, landed with " +
                "the §7.5 store pass): at 5₲ it was half a 10₲ mackerel, which put two shipped species " +
                "over the bait-share ceiling before a single miss");
        }

        private static readonly string[] IslandHookBaitIds =
        {
            "bait.capelin", "bait.sea_worm", "bait.squid_strip", "bait.shucked_clam"
        };

        private static List<BaitDef> IslandHookBaits()
        {
            var baits = LoadAll<BaitDef>().Where(b => IslandHookBaitIds.Contains(b.Id)).ToList();
            var missing = IslandHookBaitIds.Except(baits.Select(b => b.Id)).ToArray();
            if (missing.Length != 0)
                Assert.Ignore("Waiting for the four hook baits used by #1573; absent bait ids: " +
                              string.Join(", ", missing));
            Assert.That(baits.Select(b => b.Id), Is.Unique, "hook bait ids must resolve exactly once");
            return baits;
        }

        private static List<FishSpeciesDef> IslandRodFishIn(Season season)
        {
            var fish = LoadAll<FishSpeciesDef>().Where(f => f.RegionIds != null &&
                f.RegionIds.Contains("region.st_peters") && f.GearAllowed(Gear.Handline)).ToList();
            CollectionAssert.IsSubsetOf(new[]
            {
                "fish.atlantic_cod", "fish.mackerel", "fish.rainbow_smelt",
                "fish.striped_bass", "fish.winter_flounder"
            }, fish.Select(f => f.Id).ToArray(), "the first-week rod species must remain in island data");
            foreach (var f in fish)
                Assert.That(f.Seasons, Is.Not.EqualTo((SeasonMask)0), f.Id + " has no catchable season");
            var inSeason = fish.Where(f => f.SeasonAllowed(season)).ToList();
            Assert.IsNotEmpty(inSeason, season + ": the bait check must cover real island fish");
            return inSeason;
        }

        [TestCase(Season.EarlySpring)]
        [TestCase(Season.HighSummer)]
        [TestCase(Season.TheTurn)]
        [TestCase(Season.HardWinter)]
        public void IslandRodFish_EachSeasonHasAPreferredHookBait(Season season)
        {
            var baits = IslandHookBaits();
            foreach (var fish in IslandRodFishIn(season))
                Assert.That(baits.Where(b => b.FavorsSpeciesIds != null && b.FavorsSpeciesIds.Contains(fish.Id)),
                    Is.Not.Empty, fish.Id + " in " + season + " has no preference among the four hook baits");
        }

        [TestCase(Season.EarlySpring)]
        [TestCase(Season.HighSummer)]
        [TestCase(Season.TheTurn)]
        [TestCase(Season.HardWinter)]
        public void IslandRodFish_EachSeasonHasAStockedPreferredHookBait(Season season)
        {
            var baits = IslandHookBaits();
            var shelves = LoadAll<IslandStoreShelvesDef>().Single(s => s.ShopId == "shop.st_peters_general");
            var additions = baits.Where(b => b.Id != "bait.capelin").ToList();
            bool hasAddedShelfIds = shelves.Lines.Any(l => l.CounterListingIds != null &&
                additions.Any(b => l.CounterListingIds.Contains(b.Id)));
            if (!hasAddedShelfIds && additions.All(b => !b.Catalog.Listed))
                Assert.Ignore("Waiting for #1573: bait.sea_worm, bait.squid_strip and bait.shucked_clam " +
                              "are unlisted and absent from the St Peters shelf lines. Preferences are " +
                              "checked separately; stocked coverage has not run.");

            // Once any addition is listed or shelved, incomplete integration must fail, not skip.
            var stocked = new List<BaitDef>();
            var lineIds = new HashSet<string>();
            Assert.IsNotNull(shelves.Ledger, "the island bait shelf needs a back room");
            foreach (var bait in baits)
            {
                Assert.IsTrue(bait.Catalog.Listed, bait.Id + " is not listed for sale");
                CollectionAssert.Contains(bait.Catalog.Sellers, shelves.SellerId, bait.Id + " has no island seller");
                var lines = shelves.Lines.Where(l => l.CounterListingIds != null &&
                    l.CounterListingIds.Contains(bait.Id)).ToList();
                Assert.That(lines.Count, Is.EqualTo(1), bait.Id + " needs exactly one stock line");
                var line = lines[0];
                Assert.IsTrue(lineIds.Add(line.Id), bait.Id + " shares another hook bait's stock line");
                Assert.IsTrue(line.SoldAtShelf, bait.Id + " cannot be bought at the shelf");
                Assert.That(line.MaxOnShelf, Is.GreaterThan(0), bait.Id + " has no shelf capacity");
                Assert.That(line.UnitsPerItem, Is.GreaterThan(0), bait.Id + " has no stock units");
                Assert.IsNotNull(line.Good, bait.Id + " has no supply good");
                CollectionAssert.Contains(shelves.Ledger.Goods, line.Good, bait.Id + " has no back-room supply");
                Assert.That(line.Good.DailyUnits, Is.GreaterThan(0), bait.Id + " has no replenishment");
                if (season == Season.HardWinter)
                    Assert.That(line.Good.WinterMultiplier, Is.GreaterThan(0), bait.Id + " has no winter supply");
                stocked.Add(bait);
            }

            foreach (var fish in IslandRodFishIn(season))
                Assert.That(stocked.Where(b => b.FavorsSpeciesIds != null && b.FavorsSpeciesIds.Contains(fish.Id)),
                    Is.Not.Empty, fish.Id + " in " + season + " has no stocked preferred hook bait");
        }

        // ---- gear offers ----------------------------------------------------------------------

        [Test]
        public void GearOffers_Exist_AndHaveNonEmptyUniqueIds_AndSanePrices()
        {
            var gear = LoadAll<GearOffer>();
            Assert.IsNotEmpty(gear, "the St Peters opening ships the rod/shovel/bucket gear offers");

            var seen = new Dictionary<string, string>();
            foreach (var g in gear)
            {
                string path = AssetDatabase.GetAssetPath(g);
                Assert.IsFalse(string.IsNullOrWhiteSpace(g.Id), $"{path}: GearOffer has an empty id");
                Assert.IsFalse(seen.ContainsKey(g.Id), $"duplicate GearOffer id '{g.Id}' in '{path}' and '{(seen.TryGetValue(g.Id, out var o) ? o : "?")}'");
                seen[g.Id] = path;
                Assert.GreaterOrEqual(g.Price, 0, $"{path}: gear price must be non-negative");
            }
        }

        [Test]
        public void RodShovelBucket_Exist()
        {
            var ids = new HashSet<string>();
            foreach (var g in LoadAll<GearOffer>()) if (!string.IsNullOrWhiteSpace(g.Id)) ids.Add(g.Id);

            Assert.IsTrue(ids.Contains("gear.rod"), "the rod (gear.rod) must exist");
            Assert.IsTrue(ids.Contains("gear.shovel"), "the shovel (gear.shovel) must exist");
            Assert.IsTrue(ids.Contains("gear.bucket"), "the clam bucket (gear.bucket) must exist");
        }

        // ---- the clam -------------------------------------------------------------------------

        [Test]
        public void SoftShellClam_Exists_AsShellfish_PricedSanely()
        {
            FishSpeciesDef clam = null;
            foreach (var f in LoadAll<FishSpeciesDef>())
                if (f.Id == "fish.soft_shell_clam") clam = f;

            Assert.IsNotNull(clam, "the soft-shell clam (fish.soft_shell_clam) must exist for the dig-and-sell loop");
            Assert.AreEqual(HiddenHarbours.Core.FishCategory.Shellfish, clam.Category,
                "the clam is a Shellfish (drives its market category)");
            Assert.AreNotEqual(0, (int)clam.AllowedGear, "the clam must be catchable by some gear (hand-dig)");
            Assert.Greater(clam.BaseValue, 0, "the clam must have a positive base value to sell");
            Assert.LessOrEqual(clam.MinWeightKg, clam.MaxWeightKg, "clam weight range must be valid");
        }

        // ---- the damaged dory offer -----------------------------------------------------------

        [Test]
        public void DamagedDoryOffer_Exists_IsDamaged_WithPositiveRepairCost()
        {
            ShipwrightOffer damaged = null;
            foreach (var o in LoadAll<ShipwrightOffer>())
                if (o.StartsDamaged) damaged = o;

            Assert.IsNotNull(damaged, "the St Peters opening ships a damaged boat offer to buy + repair");
            Assert.AreEqual("boat.dory", damaged.BoatId, "the damaged St Peters boat is the dory");
            Assert.Greater(damaged.RepairCost, 0, "a damaged offer must cost something to repair");
            Assert.GreaterOrEqual(damaged.Price, 0, "the buy price must be non-negative");
        }

        // ---- the St Peters CATCH REGION (this PR: pots draw local shellfish, not Coddle Cove's) ------

        /// <summary>Map every real FishSpeciesDef in Data/ by its stable id (the EditMode stand-in for the
        /// runtime <see cref="FishSpeciesRegistry"/>, which isn't populated outside Play).</summary>
        private static Dictionary<string, FishSpeciesDef> FishById()
        {
            var map = new Dictionary<string, FishSpeciesDef>();
            foreach (var f in LoadAll<FishSpeciesDef>())
                if (!string.IsNullOrWhiteSpace(f.Id) && !map.ContainsKey(f.Id)) map[f.Id] = f;
            return map;
        }

        [Test]
        public void LobsterAndCrab_AreCatchable_AtStPeters_AndStillAtCoddleCove()
        {
            // The trap species must be region-tagged for St Peters (the catch gate the CatchResolver filters
            // on) so a St-Peters pot draws them — WITHOUT dropping Coddle Cove (region ids are append-only).
            var byId = FishById();
            foreach (var id in new[] { "fish.lobster", "fish.rock_crab" })
            {
                Assert.IsTrue(byId.TryGetValue(id, out var f), $"{id} must exist in Data/Fish");
                Assert.IsTrue(f.RegionAllowed("region.st_peters"),
                    $"{id}: must be catchable at St Peters (RegionIds must include region.st_peters)");
                Assert.IsTrue(f.RegionAllowed("region.coddle_cove"),
                    $"{id}: must STILL be catchable at Coddle Cove — region tagging is additive, no regression");
            }
        }

        [Test]
        public void StPetersPot_YieldsLocalSpecies_AndTheRegionGateIsWhatMakesItFish()
        {
            // Prove end-to-end at the resolver: a pot SET at St Peters (region.st_peters — where DevTrapInput
            // tags this scene's pots) lands a St Peters local, and the SAME pool at a region the species don't
            // belong to comes up empty — so it's genuinely the region membership doing the work, not an
            // unfiltered pool. Determinism is untouched: this only exercises the pool the resolver reads.
            var byId = FishById();
            var trapsById = new Dictionary<string, TrapDef>();
            foreach (var t in LoadAll<TrapDef>())
                if (!string.IsNullOrWhiteSpace(t.Id)) trapsById[t.Id] = t;

            foreach (var trapId in new[] { "trap.lobster", "trap.crab" })
            {
                Assert.IsTrue(trapsById.TryGetValue(trapId, out var trap), $"{trapId} must exist in Data/Traps");

                // The pool the trap runtime feeds the resolver (AllowedCatchFishIds → real FishSpeciesDefs).
                var pool = new List<FishSpeciesDef>();
                foreach (var fid in trap.AllowedCatchFishIds)
                    if (byId.TryGetValue(fid, out var f)) pool.Add(f);
                Assert.IsNotEmpty(pool, $"{trapId}: its AllowedCatchFishIds must resolve to real fish");

                // All-year / all-day / mid-tide so only the REGION gate is in question here.
                var atStPeters = new CatchContext("region.st_peters", tideHeight: 1f, hourOfDay: 12f,
                                                  Season.HighSummer, Gear.Trap);
                var landed = PlacedTrapCatch.Resolve(pool, in atStPeters, baitFavours: null,
                                                     favourMultiplier: 1, new System.Random(12345));
                Assert.IsTrue(landed.HasValue,
                    $"{trapId}: a St-Peters-set pot must land a local catch, not come up empty");
                Assert.IsTrue(byId.TryGetValue(landed.Value.SpeciesId, out var caught)
                              && caught.RegionAllowed("region.st_peters"),
                    $"{trapId}: the landed species '{landed.Value.SpeciesId}' must be a St Peters local");

                var elsewhere = new CatchContext("region.nowhere", 1f, 12f, Season.HighSummer, Gear.Trap);
                Assert.IsNull(PlacedTrapCatch.Resolve(pool, in elsewhere, baitFavours: null,
                                                      favourMultiplier: 1, new System.Random(12345)),
                    $"{trapId}: the pot must catch NOTHING where its species aren't region-tagged (gate proof)");
            }
        }
    }
}
