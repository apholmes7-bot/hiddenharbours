using System.Linq;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using Field = HiddenHarbours.Tests.EditMode.FirstWeekTextGuard.TextField;

namespace HiddenHarbours.Tests.EditMode
{
    public class DayHooksTests
    {
        sealed class Slot : ISaveService, IFlagStore
        {
            public SaveData Current { get; private set; } = SaveMigration.NewGame();
            public bool Get(string key) => GetFlag(key);
            public void Set(string key, bool value) => SetFlag(key, value);
            public bool GetFlag(string key) => Current.OnboardingFlags.Any(f => f.Key == key && f.Value);
            public void SetFlag(string key, bool value)
            {
                Current.OnboardingFlags.RemoveAll(f => f.Key == key);
                Current.OnboardingFlags.Add(new SaveFlag(key, value));
            }
            public void Save() => Current = SaveSerialization.FromJson(SaveSerialization.ToJson(Current));
        }

        sealed class FullHands : IShoppingBagHands
        {
            public ShoppingBagRefusal Reason;
            public bool HoldsBag => Reason == ShoppingBagRefusal.BagFull;
            public bool BagIsSetDown => Reason == ShoppingBagRefusal.BagElsewhere;
            public ShoppingBagRefusal CanBag(ShoppingBagDef bag) => Reason;
            public ShoppingBagRefusal TryBag(ShoppingBagDef bag, string item) => Reason;
            public bool TryPutAway(string storageId) => false;
        }

        [TestCase(ShoppingBagRefusal.BagElsewhere)]
        [TestCase(ShoppingBagRefusal.HandsFull)]
        [TestCase(ShoppingBagRefusal.BagFull)]
        public void TheLoafCanWaitForRoom(ShoppingBagRefusal reason)
        {
            var slot = new Slot();
            var job = Supper;
            slot.Set(IslandWeekStart.FirstWeekKey, true);
            slot.Set(job.AcceptedFlag, true);
            var previous = GameServices.BagHands;
            try
            {
                GameServices.BagHands = new FullHands { Reason = reason };
                var reply = IslandErrands.Pick(job, true, slot, null, true);
                Assert.AreEqual(reason == ShoppingBagRefusal.BagElsewhere ? job.NeedBag : job.NeedRoom, reply.Single());
                Assert.IsFalse(slot.Get(job.DoneFlag));
                Assert.IsTrue(job.Accepted(slot));
                Assert.Zero(SupplyLocker.Owned(slot.Current, job.RewardFood.ItemId));
            }
            finally { GameServices.BagHands = previous; }
        }

        static IslandOpening Opening => Resources.Load<StoryGateDef>("StoryGates/StPetersWeather").Opening;
        static IslandErrandDef Supper => Resources.Load<IslandErrandDef>("IslandErrands/ReneSupper");

        [Test]
        public void EarlierLandingCannotBringSupperForward_LeavingItAloneCannotBlockTheWord()
        {
            var slot = new Slot();
            var job = Supper;
            slot.Set(IslandWeekStart.FirstWeekKey, true);
            slot.Set(IslandWeekFactRecorder.FishFromDoryKey, true);
            slot.Set(IslandWeekFactRecorder.ShellfishSoldKey, true);
            slot.Current.OwnedLicenses.Add("license.cod");
            slot.Current.RepairedBoats.Add(Opening.Sale.BoatId);
            Assert.IsFalse(job.Available(slot, 1));
            Assert.IsTrue(job.Available(slot, 2));
            Assert.IsNull(IslandErrands.Pick(job, true, slot, null, true));
            Assert.That(GameServices.IslandWeek.Read(slot.Current, 6).AllHold, Is.True);
            Assert.IsFalse(slot.Get(job.AcceptedFlag));
            Assert.Zero(SupplyLocker.Owned(slot.Current, job.RewardFood.ItemId));
            slot.Set(job.AcceptedFlag, true);
            slot.Save();
            Assert.IsTrue(job.Accepted(slot));
            Assert.IsTrue(job.Available(slot, 8));
            Assert.IsNull(IslandErrands.Pick(job, true, slot, null, false));
            Assert.That(GameServices.IslandWeek.Read(slot.Current, 6).AllHold, Is.True);
            Assert.IsFalse(slot.Get(job.DoneFlag));
        }

        [Test]
        public void TheBookCountsOnlyAWitnessedDayAndUsesTheSlipPrice()
        {
            var slot = new Slot();
            var book = new BedtimeBook();
            var opening = Opening;
            int price = opening.Sale.Price;
            string Read(int balance) => book.Read(opening, slot, slot, balance, 1, "Keep a fish.");
            book.Record(new MoneyChanged(54, 54));
            StringAssert.DoesNotContain("Today", Read(54));
            StringAssert.Contains(MoneyFormat.Balance(price - 54), Read(54));
            StringAssert.Contains("Enough", Read(price));
            StringAssert.Contains("Enough", Read(price + 1));
            book.BeginDay(1);
            book.Record(new MoneyChanged(60, 8));
            book.Record(new MoneyChanged(54, -6));
            string entry = Read(54);
            StringAssert.Contains("₲54 put by", entry);
            StringAssert.Contains("₲8 in and ₲6 out", entry);
            Assert.AreEqual(entry, Read(54));
            book.BeginDay(-1);
            StringAssert.DoesNotContain("Today", Read(54));
            slot.Current.OwnedBoats.Add(opening.Sale.BoatId);
            foreach (var job in opening.Jobs)
            {
                StringAssert.Contains(job.NextJob, Read(4));
                StringAssert.Contains("₲4", Read(4));
                StringAssert.DoesNotContain("put by", Read(4));
                slot.Set(job.Gift.ReceivedFlags.First(), true);
            }
            slot.Current.RepairedBoats.Add(opening.Sale.BoatId);
            slot.Set(SlipDoryStory.OnTheSlipFlag, true);
            StringAssert.Contains(opening.Launch, Read(4));
            slot.Set(SlipDoryStory.OnTheSlipFlag, false);
            StringAssert.Contains("Keep a fish.", Read(4));
        }

        [Test]
        public void OnlyClockTimeChangesTheSoak_AfterContinueAndWithStaggeredSets()
        {
            var slot = new Slot();
            var job = Resources.Load<IslandErrandDef>("IslandErrands/BasilPots");
            var timing = (IPotTiming)job.Pot;
            var deal = job.Arrangement;
            var note = new PotNote();
            const double day = 1800;
            double Friday(int hour) => day * (4 + hour / 24d);
            Assert.IsNull(note.Read(slot, Friday(16), day));
            slot.Set(deal.PotsGivenFlag, true);
            PotLocker.AddOwned(slot.Current, timing.PotId, 2);
            StringAssert.Contains("2 pots", note.Read(slot, Friday(16), day));
            foreach (int hour in new[] { 21, 16 })
                slot.Current.PlacedTraps.Add(new PlacedTrapDto { TrapDefId = timing.PotId, InstanceId = "pot" + hour,
                    Region = deal.RegionId, PlacementGameTimeSeconds = Friday(hour) });
            slot.Current.GameTimeSeconds = Friday(22);
            var before = note.Read(slot, Friday(22), day);
            slot.Save();
            Assert.AreEqual(before, new PotNote().Read(slot, slot.Current.GameTimeSeconds, day));
            StringAssert.Contains("Sat 04:00", before);
            Assert.AreSame(before, note.Read(slot, Friday(23), day));
            StringAssert.Contains("Check now", note.Read(slot, Friday(30), day));
            StringAssert.Contains("Sat 09:00", note.Read(slot, Friday(30), day, true));
            StringAssert.DoesNotContain("Sat 09:00", note.Read(slot, Friday(33), day, true));
        }

        [Test]
        public void DirectionsStayOnTheIsland()
        {
            var gate = Opening;
            var job = Supper;
            var voice = Resources.Load<InnerVoiceLibrary>(InnerVoiceLibrary.ResourcesPath).Lines
                .Single(d => d.FloodedErrand == job);
            var pots = Resources.Load<IslandErrandDef>("IslandErrands/BasilPots");
            Assert.AreEqual(gate.Sale.RegionId, voice.RegionId);
            Assert.AreEqual(voice.RegionId, pots.Arrangement.RegionId);
            Assert.That(job.Offer.StationId, Does.StartWith("station.st_peters."));
            Assert.That(job.Delivery.StationId, Does.StartWith("station.st_peters."));
            var fields = new[] { job.Invitation, job.Offer.Label, job.Offer.Reply, job.Delivery.Label,
                job.Delivery.Reply, job.OfferNote, job.DeliveryNote, job.NeedRoom, job.NeedBag, voice.Line,
                voice.Elsewhere, pots.ToSet, pots.LastToSet, pots.CheckAt, pots.CheckNow, gate.BookTitle,
                gate.Saving, gate.Enough, gate.Launch, gate.InOut, gate.LowWater, gate.Breakfast }
                .Concat(gate.Jobs.Select(j => j.NextJob)).Select((s, i) => new Field("island", i.ToString(), s));
            var guard = new FirstWeekTextGuard(FirstWeekTextCorpus.Read().Outside);
            Assert.IsEmpty(guard.Scan(fields));
        }
    }
}
