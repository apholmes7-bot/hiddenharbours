using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>A save that wrote a skipper's boat down as his is mended when it is read, and no other save is touched.</summary>
    public class SkippersBoatRepairTests
    {
        const string Cape = "boat.cape_islander", Hers = "boat.lobster_inshore_hardtop_northumberland";
        const string Dory = "boat.dory", Punt = "boat.punt", Cod = "fish.atlantic_cod", Glass = "instrument.sounder";

        static SaveData Save(string active, string[] owned, params string[] repaired)
        {
            SaveData s = SaveMigration.NewGame();
            s.OwnedBoats = owned.ToList();
            s.RepairedBoats = repaired.ToList();
            s.ActiveHullId = active;
            return s;
        }

        static string Json(SaveData s) => SaveSerialization.ToJson(s);

        static void Mended(SaveData s, string active, params string[] owned)
        {
            Assert.IsTrue(SkippersBoatRepair.Apply(s));
            CollectionAssert.AreEqual(owned, s.OwnedBoats);
            Assert.AreEqual(active, s.ActiveHullId);
            string once = Json(s);
            Assert.IsFalse(SkippersBoatRepair.Apply(s), "a second run changes nothing");
            Assert.AreEqual(once, Json(s));
        }

        [Test] public void JustArrived_HeHasNoBoat() => Mended(Save(Cape, new[] { Cape }), "");

        [Test] public void TheDoryBoughtSince_StaysHis_MendedOrNot([Values(true, false)] bool mended) =>
            Mended(Save(Dory, new[] { Cape, Dory }, mended ? new[] { Dory } : new string[0]), Dory, Dory);

        [Test] public void AfterADayOnMoniquesBoat_TheBoatHeUses_IsHisDoryAgain() =>
            Mended(Save(Hers, new[] { Cape, Dory, Hers }, Dory), Dory, Dory);

        [Test] public void WithAnotherBoatAndNoDory_ItIsThatOne() => Mended(Save(Hers, new[] { Punt, Hers }, Punt), Punt, Punt);

        // Written by the game itself before this was mended: the crossing, the sale with the dory still on the slip,
        // and a day on Monique's boat.
        [TestCase("JustArrived", "")]
        [TestCase("AfterTheSale", Dory, Dory)]
        [TestCase("AfterMoniquesDay", Dory, Dory)]
        public void ASaveTheGameWrote_IsMended_AndNothingElseInItChanges(string file, string active, params string[] owned)
        {
            SaveData s = SaveSerialization.FromJson(File.ReadAllText($"Assets/Tests/EditMode/Fixtures/SkippersBoat/{file}.json"));
            SaveData asRead = SaveSerialization.FromJson(Json(s));
            Mended(s, active, owned);
            asRead.OwnedBoats = s.OwnedBoats;
            asRead.ActiveHullId = s.ActiveHullId;
            Assert.AreEqual(Json(asRead), Json(s), "the list and the boat in use are all that was wrong");
        }

        static SaveData WithEverythingUnder(SaveData s, string hull)
        {
            s.BoatHoldCatch.Add(new HeldCatchDto { SpeciesId = Cod, Quantity = 9 });
            s.DeckItems.Add(new DeckItemDto { DeckKey = hull, KindId = "container.bucket", InstanceId = "container.test.pail",
                X = 1f, Y = -4f, Z = 0.9f, Catch = new List<HeldCatchDto> { new HeldCatchDto { SpeciesId = Cod, Quantity = 2 } } });
            s.PotStock.Add(new PotStock { TrapDefId = "trap.lobster_wood", Count = 5 });
            s.PotStacks.Add(new PotStackRecord(PlayerPotStacks.DeckSpotOf(hull), "trap.lobster_wood", 3));
            s.HullInstruments.Add(new HullInstrument(hull, Glass));
            s.HullFuel.Add(new HullFuelDto(hull, 40f));
            s.HullLoranWaypoints.Add(new LoranWaypointDto { HullId = hull, Number = 1, ChainId = "chain", TdA = 1, TdB = 2 });
            return s;
        }

        [Test]
        public void HisCatchAndThings_GoOverToHisDory()
        {
            SaveData s = WithEverythingUnder(Save(Cape, new[] { Cape, Dory }, Dory), Cape);
            Mended(s, Dory, Dory);
            Assert.AreEqual(9, s.BoatHoldCatch.Single().Quantity, "the catch is in the hold of the boat he uses");
            DeckItemDto pail = CarriedItemRows.OnDeck(s, Dory).Single();
            Assert.AreEqual(2, pail.Catch.Single().Quantity, "the pail is on his deck with its fish");
            Assert.IsEmpty(s.PotStacks, "the pots are off her deck");
            Assert.AreEqual(5, s.PotStock.Single().Count, "and still his, in the locker");
            Assert.IsTrue(InstrumentLocker.Owns(s, Dory, Glass));
            Assert.IsFalse(InstrumentLocker.Owns(s, Cape, Glass));
            Assert.AreEqual(Dory, s.HullLoranWaypoints.Single().HullId);
            Assert.AreEqual(40f, s.HullFuel.Single(f => f.HullId == Cape).Litres, "his dory has no tank: the fuel is kept where it was");
        }

        [Test]
        public void WithNoBoatOfHisOwn_HisThingsWait_AndGoOverOnceHeHasOne()
        {
            SaveData s = WithEverythingUnder(Save(Cape, new[] { Cape }), Cape);
            Mended(s, "");
            Assert.AreEqual(9, s.BoatHoldCatch.Single().Quantity);
            Assert.AreEqual(1, CarriedItemRows.OnDeck(s, Cape).Count, "no place for it yet");
            Assert.AreEqual(3, s.PotStacks.Single().Count);
            s.OwnedBoats.Add(Dory);
            s.ActiveHullId = Dory;
            Assert.IsTrue(SkippersBoatRepair.Apply(s));
            Assert.AreEqual(1, CarriedItemRows.OnDeck(s, Dory).Count);
            Assert.IsTrue(InstrumentLocker.Owns(s, Dory, Glass));
        }

        [Test]
        public void HisOwnRows_AreNotOverwritten()
        {
            SaveData s = WithEverythingUnder(WithEverythingUnder(Save(Dory, new[] { Dory, Cape }, Dory), Cape), Dory);
            s.DeckItems[1].InstanceId = "container.test.tote";
            Mended(s, Dory, Dory);
            Assert.AreEqual(2, CarriedItemRows.OnDeck(s, Dory).Count, "both things on one deck");
            Assert.AreEqual(2, s.HullInstruments.Count, "the second glass is not thrown away");
            Assert.AreEqual(2, s.HullLoranWaypoints.Count);
            Assert.AreEqual(3, s.PotStacks.Single().Count, "his own stack stands");
        }

        static IEnumerable<SaveData> Healthy()
        {
            yield return SaveMigration.NewGame();
            yield return WithEverythingUnder(Save(Dory, new[] { Dory }), Dory);
            yield return WithEverythingUnder(Save(Punt, new[] { Dory, Punt }, Dory, Punt), Punt);
            yield return WithEverythingUnder(Save(Cape, new[] { Dory, Cape }, Dory, Cape), Cape);      // bought
            yield return WithEverythingUnder(Save(Hers, new[] { Dory, Hers }, Dory, Hers), Hers);      // bought
        }

        [Test]
        public void AHealthySave_AndABoughtBoat_AreLeftAlone()
        {
            foreach (SaveData s in Healthy())
            {
                string before = Json(s);
                Assert.IsFalse(SkippersBoatRepair.Apply(s));
                Assert.AreEqual(before, Json(s));
            }
        }

        [Test]
        public void ASaveFromBeforeVersionTwo_IsLeftAlone()
        {
            SaveData s = SaveSerialization.FromJson("{\"SchemaVersion\":1,\"OwnedBoats\":[\"boat.cape_islander\"],\"ActiveHullId\":\"boat.cape_islander\"}");
            Assert.IsFalse(SkippersBoatRepair.Apply(s), "every boat on so old a list was marked repaired, so she may be his");
            CollectionAssert.AreEqual(new[] { Cape }, s.OwnedBoats);
        }

        [Test]
        public void TheGamesOwnSaveService_MendsWhatItReads()
        {
            string dir = Path.Combine(Path.GetTempPath(), "hh_skipper_repair_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, "fixture.json"), previous = System.Environment.GetEnvironmentVariable(SaveStore.TestRunSaveVariable);
            System.Environment.SetEnvironmentVariable(SaveStore.TestRunSaveVariable, path);
            var host = new GameObject("SaveHost");
            host.SetActive(false);      // never bootstraps
            try
            {
                File.WriteAllText(path, Json(Save(Hers, new[] { Cape, Dory, Hers }, Dory)));
                var service = host.AddComponent<SaveService>();
                service.Open(path);
                Assert.AreEqual(Dory, service.Current.ActiveHullId);
                CollectionAssert.AreEqual(new[] { Dory }, service.Current.OwnedBoats);
                Assert.AreEqual(SaveMigration.CurrentVersion, service.Current.SchemaVersion);
            }
            finally
            {
                Object.DestroyImmediate(host);
                System.Environment.SetEnvironmentVariable(SaveStore.TestRunSaveVariable, previous);
                Directory.Delete(dir, true);
            }
        }
    }
}
