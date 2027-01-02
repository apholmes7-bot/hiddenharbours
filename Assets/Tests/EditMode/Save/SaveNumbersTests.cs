using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The save's list of small numbers and its register of keys (save v36, ADR 0072).</summary>
    public sealed class SaveNumbersTests
    {
        const string Register = "docs/architecture/save-number-keys.md";

        /// <summary>One key of every family, made by the code that makes them in the game, in the register's order.</summary>
        static readonly string[] OneOfEach =
        {
            SaveNumberKeys.MarketSupply("cove", "shellfish"),
            SaveNumberKeys.MarketSettledDay("cove"),
            SaveNumberKeys.Said("player.local", "ann.weekly"),
            SaveNumberKeys.HeadlampWorn("player.local"),
            SaveNumberKeys.HeadlampLit("player.local"),
            SaveNumberKeys.MendingMinutes("mendjob.paint"),
            SaveNumberKeys.Coupled("vehicle.nmc_tow_loan", "trailer.nmc_bunk_dory"),
            SaveNumberKeys.DirtLoopBest("dirtloop.st_peters_heath", "vehicle.utility_quad"),
            SaveNumberKeys.DirtLoopPaidDay("dirtloop.st_peters_heath"),
            SaveNumberKeys.CafePrice("cafe.the_big_pot", "chowder"),
            SaveNumberKeys.CafeJar("cafe.the_big_pot"),
            SaveNumberKeys.CafeSoup("cafe.the_big_pot"),
            SaveNumberKeys.CafeSoupDay("cafe.the_big_pot"),
            SaveNumberKeys.CafeLesson("cafe.the_big_pot"),
            SaveNumberKeys.CafeMealDay("cafe.the_big_pot"),
        };

        [Test]
        public void EveryKeyBelongsToOneFamilyOnly_AndNoKeyIsMadeTwice()
        {
            Assert.AreEqual(SaveNumberKeys.Families.Count, OneOfEach.Length, "a family with no key here, or the other way");
            CollectionAssert.AllItemsAreUnique(OneOfEach);
            CollectionAssert.AllItemsAreUnique(SaveNumberKeys.Families.Select(f => f.Form));
            for (int i = 0; i < OneOfEach.Length; i++)
            {
                int[] at = Enumerable.Range(0, OneOfEach.Length).Where(f => SaveNumberKeys.Families[f].Shape.IsMatch(OneOfEach[i])).ToArray();
                CollectionAssert.AreEqual(new[] { i }, at, OneOfEach[i]);
            }
        }

        /// <summary>The keys as files already hold them. Never edit a line here: a changed key loses what was kept.</summary>
        [Test]
        public void TheKeysAreAsPublished()
        {
            CollectionAssert.AreEqual(new[]
            {
                "market.cove.supply.shellfish", "market.cove.settled_day", "said.player.local.line.ann.weekly",
                "headlamp.player.local.worn", "headlamp.player.local.lit", "mending.mendjob.paint.minutes",
                "coupled.vehicle.nmc_tow_loan.to.trailer.nmc_bunk_dory",
                "dirtloop.st_peters_heath.best.vehicle.utility_quad", "dirtloop.st_peters_heath.paid_day",
                "cafe.the_big_pot.price.chowder", "cafe.the_big_pot.jar", "cafe.the_big_pot.soup", "cafe.the_big_pot.soup_day",
                "cafe.the_big_pot.lesson", "cafe.the_big_pot.meal_day",
            }, OneOfEach);
            CollectionAssert.AreEqual(new[] { "cove", "nine_mile_creek", "st_peters_store" },
                System.Enum.GetValues(typeof(MarketId)).Cast<MarketId>().Select(Market.KeyOf));
            CollectionAssert.AreEqual(new[] { "inshore_groundfish", "shellfish", "pelagic", "tidepool", "deepwater", "storm", "estuary", "legendary" },
                System.Enum.GetValues(typeof(FishCategory)).Cast<FishCategory>().Select(Market.KeyOf));
        }

        [Test]
        public void TheWrittenRegisterNamesTheSameFamilies()
        {
            string[] written = File.ReadAllLines(Register).Where(l => l.StartsWith("| `")).Select(l => l.Split('`')[1]).ToArray();
            CollectionAssert.AreEqual(SaveNumberKeys.Families.Select(f => f.Form), written);
        }

        /// <summary>Every line a neighbour can say has a key that fits, and no two lines share one.</summary>
        [Test]
        public void EveryShippedLineCanBeRemembered()
        {
            var keys = new HashSet<string>();
            foreach (NeighbourTalkDef who in NeighbourTalk.People)
                foreach (NeighbourLine line in who.Lines)
                {
                    string key = SaveNumberKeys.Said(SavePlayerKeys.Local, line.Id);
                    Assert.IsTrue(SaveNumberKeys.IsRegistered(key), key);
                    Assert.IsTrue(keys.Add(key), key + " is two lines");
                }
            Assert.Greater(keys.Count, 100);
        }

        [Test]
        public void AMissingKeyIsNotZero_AndOnlyARegisteredKeyIsTaken()
        {
            var save = new SaveData();
            string key = OneOfEach[0];
            Assert.IsFalse(SaveNumbers.TryGet(save, key, out _));
            Assert.AreEqual(7d, SaveNumbers.Get(save, key, 7d));
            Assert.IsTrue(SaveNumbers.Set(save, key, 0d));
            Assert.AreEqual(0d, SaveNumbers.Get(save, key, 7d));
            Assert.IsTrue(SaveNumbers.Set(save, key, 2.5d));
            Assert.AreEqual(1, save.Numbers.Count);
            Assert.IsTrue(SaveNumbers.Remove(save, key));
            Assert.IsFalse(SaveNumbers.TryGet(save, key, out _));
            Assert.IsFalse(SaveNumbers.Set(save, "junk.drawer", 1d));
            Assert.IsFalse(SaveNumbers.Set(save, null, 1d));
            Assert.IsFalse(SaveNumbers.Set(null, key, 1d));
            Assert.IsFalse(SaveNumbers.Set(save, key, double.NaN));
            Assert.IsEmpty(save.Numbers);
        }

        [Test]
        public void AnUnknownKeyIsKept_AndBadRowsGo()
        {
            SaveData save = SaveMigration.NewGame();
            save.Numbers.Add(new SaveNumberDto { Key = "from.a.newer_build", Value = 3.25 });
            save.Numbers.Add(new SaveNumberDto { Key = OneOfEach[0], Value = 1 });
            save.Numbers.Add(new SaveNumberDto { Key = OneOfEach[0], Value = 2 });
            save.Numbers.Add(new SaveNumberDto { Key = "", Value = 2 });
            save.Numbers.Add(null);
            SaveData loaded = SaveSerialization.FromJson(SaveSerialization.ToJson(save));
            loaded = SaveSerialization.FromJson(SaveSerialization.ToJson(loaded));
            CollectionAssert.AreEqual(new[] { "from.a.newer_build", OneOfEach[0] }, loaded.Numbers.Select(n => n.Key));
            Assert.AreEqual(3.25, loaded.Numbers[0].Value);
            Assert.AreEqual(1, loaded.Numbers[1].Value);
        }

        [Test]
        public void ASaveOfEveryOlderVersion_LoadsWithNoNumbers([NUnit.Framework.Range(1, 35)] int version)
        {
            SaveData save = SaveSerialization.FromJson("{\"SchemaVersion\":" + version + ",\"Money\":77,\"WorldSeed\":56}");
            Assert.AreEqual(SaveMigration.CurrentVersion, save.SchemaVersion);
            Assert.AreEqual(77, save.Money);
            Assert.IsNotNull(save.Numbers);
            Assert.IsEmpty(save.Numbers);
        }
    }
}
