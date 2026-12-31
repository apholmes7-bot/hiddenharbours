using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class FirstShoreRodTests
    {
        private static T Data<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>("Assets/_Project/Data/" + path + ".asset");

        private static ShoreSpotDef Spot => Data<ShoreSpotDef>("Fish/ShoreSpots/StPetersWharfHead");
        private static GameConfig Config => Data<GameConfig>("Config/GameConfig");
        private static ToolDef Cane => Data<ToolDef>("Tools/Rod");

        private static CatchContext Water(float hour, float tideRate) =>
            new CatchContext(Spot.RegionId, 0f, hour, Season.HighSummer, Spot.Gear,
                CatchContext.NoDepth, 0f, LureTag.None, null, SchoolInfluence.None,
                tideRate, Config.FishSchools.MovingWaterMetresPerHour);

        [Test]
        public void MovingDaylightWaterIsBestButSlackNightAndWeatherDoNotCloseTheWharf()
        {
            var spot = Spot;
            Assert.IsTrue(spot.PlayerShore);
            float best = spot.PlayerBiteChance(Water(10f, 1f), 0f);
            Assert.Less(spot.PlayerBiteChance(Water(10f, 0f), 0f), best);
            Assert.Less(spot.PlayerBiteChance(Water(23f, 1f), 0f), best);
            Assert.Less(spot.PlayerBiteChance(Water(10f, 1f), 1f), best);
            Assert.Greater(spot.PlayerBiteChance(Water(23f, 0f), 1f), 0f);
            Assert.Greater(spot.WaitMultiplier, 1f);
            Assert.Less(spot.ReachFraction, 1f);
        }

        [Test]
        public void TheShopSetupExtendsTheCastAndStrengthensTheLine()
        {
            var starter = Cane;
            var coast = starter.PurchasedSetup;
            Assert.AreEqual(starter.GearId, Data<GearOffer>("Resources/Catalog/Gear/Rod").Id);
            var old = RodFit.Compose(starter.RodBlank, starter.DefaultLine, starter.DefaultReel);
            var paid = RodFit.Compose(coast.RodBlank, coast.DefaultLine, coast.DefaultReel);
            Assert.AreEqual(6f, old.CastMetres * Spot.ReachFraction);
            Assert.AreEqual(8f, paid.CastMetres * Spot.ReachFraction);
            Assert.Greater(paid.LineStrengthMultiplier, old.LineStrengthMultiplier);
            Assert.Less(paid.CastMetres * Spot.ReachFraction, old.CastMetres);
        }

        // Three two-hour fishing windows, fresh sales between trips, no previous supply.
        // Same ten seconds for casting, playing and stowing per attempt. No misses at strike,
        // no bait cost, no skill or school bonus. The dory returns as soon as the hold fills.
        private static (int count, int coins, string log) Day(int seed, bool shore)
        {
            var config = Config;
            var spot = Spot;
            var rod = Cane.RodBlank;
            var pool = (shore ? new[] { "Mackerel", "Cunner", "AtlanticTomcod", "WinterFlounder", "RainbowSmelt" }
                              : new[] { "AtlanticCod", "AtlanticHerring", "Haddock", "Mackerel", "Pollock",
                                        "SoftShellClam", "StripedBass", "WinterFlounder" })
                .Select(name => Data<FishSpeciesDef>("Fish/" + name)).ToArray();
            if (shore) CollectionAssert.AreEquivalent(spot.SpeciesIds, pool.Select(f => f.Id));
            int capacity = shore ? 20 : Data<BoatHullDef>("Boats/Dory").HoldUnits;
            int count = 0, coins = 0;
            var supply = new Dictionary<string, int>();
            var trace = new List<string>();
            float hour = config.SecondsPerDay / 24f;
            foreach (int start in new[] { 8, 12, 16 })
            {
                double now = start * hour;
                int loaded = 0;
                while (loaded < capacity)
                {
                    var random = new System.Random(StableHash.CatchSeed(seed, "rod:" + spot.RegionId, now));
                    float delay = Mathf.Lerp(rod.MinBiteDelaySeconds, rod.MaxBiteDelaySeconds, (float)random.NextDouble());
                    now += 10f + delay * (shore ? spot.WaitMultiplier : 1f);
                    if (now > (start + 2) * hour) break;
                    var context = Water((float)(now / hour), 1f);
                    if (shore && random.NextDouble() >= spot.PlayerBiteChance(context, 0f)) continue;
                    var fish = CatchResolver.Resolve(pool, in context, random);
                    if (fish == null) continue;
                    supply.TryGetValue(fish.Id, out int sold);
                    coins += SellPricing.RunningTotal(fish.BaseValue, fish.SupplyElasticity, sold, 1,
                        config.MarketDemandStPetersStore, config.MarketPriceLevelStPetersStore);
                    supply[fish.Id] = sold + 1;
                    trace.Add(fish.Id + "@" + CatchResolver.RollWeight(fish, random).ToString("R"));
                    count++;
                    loaded++;
                }
            }
            return (count, coins, string.Join(",", trace));
        }

        [Test]
        public void SameSeedAndClockReplayTheDayAndTheDoryOutearnsShore()
        {
            var shore = Day(12345, true);
            var dory = Day(12345, false);
            Assert.AreEqual(shore, Day(12345, true));
            Assert.AreNotEqual(shore.log, Day(54321, true).log);
            Assert.Greater(shore.coins, 0);
            Assert.Less(shore.coins, dory.coins);
            Debug.Log($"SHORE: day {shore.count} fish {shore.coins} coins, dory {dory.count} fish {dory.coins} coins");
        }
    }
}
