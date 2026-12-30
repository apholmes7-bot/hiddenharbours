using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.Economy
{
    /// <summary>Counterexamples that any v28 purchase-history compaction must preserve.</summary>
    public class StorePurchaseHistoryContractTests
    {
        private const string Shop = "shop.history_test", Line = "line.history_test";
        private const double SecondsPerDay = 1800.0;
        private readonly List<UnityEngine.Object> _objects = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in _objects) UnityEngine.Object.DestroyImmediate(obj);
            _objects.Clear();
        }

        private IslandGoodDef Good(string id)
        {
            var good = ScriptableObject.CreateInstance<IslandGoodDef>();
            _objects.Add(good);
            good.Id = id;
            good.Source = GoodSource.MainlandOverBar;
            good.DailyUnits = good.DailyMassKg = good.DailyVolumeLitres = 1f;
            good.WinterMultiplier = 1f;
            return good;
        }

        private IslandStoreShelves Shelves(Func<int, bool> possible = null)
        {
            var good = Good("islandgood.history_test");
            var ledger = new IslandStoreLedger(new[] { good }, new MassVolume(100, 100),
                1, 4, 4, possible ?? (_ => false));
            return new IslandStoreShelves(Shop, ledger,
                new[] { new IslandShelfLine { Id = Line, Good = good, UnitsPerItem = 1f, MaxOnShelf = 4 } },
                SecondsPerDay, 7, 19);
        }

        private static double At(int day, double hour) => (day + hour / 24.0) * SecondsPerDay;

        private static StorePurchaseRowDto Row(int day, double hour, double units = 1,
                                               string line = Line) => new StorePurchaseRowDto
        {
            ShopId = Shop, ShelfLineId = line, Day = day, Seconds = At(day, hour), Units = units,
        };

        [TestCase(20, 1)]
        [TestCase(22, 3)]
        public void MovingDistinctSalesToOneInstantChangesAnIntermediateReverseRead(int foldedHour, int wrongCount)
        {
            var original = Shelves();
            Assert.That(original.ImportPurchases(new[] { Row(0, 20), Row(0, 22) }), Is.EqualTo(2));
            var lossy = Shelves();
            Assert.That(lossy.ImportPurchases(new[] { Row(0, foldedHour, 2) }), Is.EqualTo(1));

            // Both histories end the day alike, but neither timestamp can represent the middle state.
            Assert.That(original.CountAt(Line, At(0, 23)), Is.EqualTo(1));
            Assert.That(lossy.CountAt(Line, At(0, 23)), Is.EqualTo(1));
            Assert.That(original.CountAt(Line, At(0, 21)), Is.EqualTo(2));
            Assert.That(lossy.CountAt(Line, At(0, 21)), Is.EqualTo(wrongCount));
        }

        [Test]
        public void CoincidentWholeItemSalesAlreadyFold_AndKeepExactReverseCountsAfterImport()
        {
            var original = Shelves();
            Assert.That(original.ImportPurchases(new[] { Row(0, 20), Row(0, 20) }), Is.EqualTo(2));
            var saved = new List<StorePurchaseRowDto>();
            Assert.That(StorePurchaseRows.ReplaceShop(saved, Shop,
                new List<StorePurchaseRowDto> { Row(0, 20), Row(0, 20) }), Is.EqualTo(1));
            Assert.That(saved[0].Units, Is.EqualTo(2));
            Assert.That(saved[0].Seconds, Is.EqualTo(At(0, 20)));
            Assert.That(saved[0].Day, Is.EqualTo(0));
            Assert.That(saved[0].ShopId, Is.EqualTo(Shop));
            Assert.That(saved[0].ShelfLineId, Is.EqualTo(Line));
            var reloaded = Shelves();
            Assert.That(reloaded.ImportPurchases(saved), Is.EqualTo(1));
            double[] hours = { 23, 19.5, 20, 21, 19.5 };
            int[] expected = { 1, 3, 1, 1, 3 };
            for (int i = 0; i < hours.Length; i++)
            {
                Assert.That(original.CountAt(Line, At(0, hours[i])), Is.EqualTo(expected[i]));
                Assert.That(reloaded.CountAt(Line, At(0, hours[i])), Is.EqualTo(expected[i]));
            }
        }

        [Test]
        public void AFullDeliveryErasesTheForwardDifference_ButNotTheHistoricalSale()
        {
            var original = Shelves(day => day == 2);
            Assert.That(original.ImportPurchases(new[] { Row(0, 20) }), Is.EqualTo(1));
            var discarded = Shelves(day => day == 2);
            Assert.That(discarded.ImportPurchases(Array.Empty<StorePurchaseRowDto>()), Is.EqualTo(0));
            Assert.That(original.CountAt(Line, At(2, 7)), Is.EqualTo(4));
            Assert.That(discarded.CountAt(Line, At(2, 7)), Is.EqualTo(4));
            Assert.That(original.CountAt(Line, At(0, 21)), Is.EqualTo(2));
            Assert.That(discarded.CountAt(Line, At(0, 21)), Is.EqualTo(3));
        }

        [Test]
        public void DistinctInstantsRemainDistinctInTheV28Writer()
        {
            var input = new List<StorePurchaseRowDto>();
            for (int day = 0; day < 128; day++) input.Add(Row(day, 20));
            var saved = new List<StorePurchaseRowDto>();
            Assert.That(StorePurchaseRows.ReplaceShop(saved, Shop, input), Is.EqualTo(128));
            Assert.That(saved.Count, Is.EqualTo(128));
            for (int i = 0; i < saved.Count; i++)
            {
                Assert.That(saved[i].ShopId, Is.EqualTo(Shop));
                Assert.That(saved[i].ShelfLineId, Is.EqualTo(Line));
                Assert.That(saved[i].Day, Is.EqualTo(i));
                Assert.That(saved[i].Seconds, Is.EqualTo(At(i, 20)));
                Assert.That(saved[i].Units, Is.EqualTo(1));
            }
        }

        [Test]
        public void RemovingAnotherLinesSaleChangesTheSharedCapacityDelivery()
        {
            const string otherLine = "line.other_history_test";
            var good = Good("islandgood.history_test");
            var other = Good("islandgood.other_history_test");
            IslandStoreShelves Make()
            {
                var ledger = new IslandStoreLedger(new[] { good, other }, new MassVolume(4, 4),
                    1, 4, 4, day => day == 1);
                return new IslandStoreShelves(Shop, ledger, new[]
                {
                    new IslandShelfLine { Id = Line, Good = good, UnitsPerItem = 1f, MaxOnShelf = 4 },
                    new IslandShelfLine { Id = otherLine, Good = other, UnitsPerItem = 1f, MaxOnShelf = 4 },
                }, SecondsPerDay, 7, 19);
            }
            var original = Make();
            Assert.That(original.ImportPurchases(new[] { Row(0, 7, 4), Row(0, 20, 3, otherLine) }), Is.EqualTo(2));
            var discarded = Make();
            Assert.That(discarded.ImportPurchases(new[] { Row(0, 7, 4) }), Is.EqualTo(1));
            Assert.That(original.CountAt(Line, At(1, 7)), Is.EqualTo(2));
            Assert.That(discarded.CountAt(Line, At(1, 7)), Is.EqualTo(3));
            Assert.That(original.Ledger.Delivered(0), Is.EqualTo(2.0));
            Assert.That(discarded.Ledger.Delivered(0), Is.EqualTo(3.2));
        }
    }
}
