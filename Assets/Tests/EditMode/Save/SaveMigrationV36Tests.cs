using System.Collections.Generic;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>Save v36: where each of the player's boats lay when he last slept (ADR 0072).</summary>
    public class SaveMigrationV36Tests
    {
        const string SleptAboard = "{\"SchemaVersion\":35,\"Money\":77,\"WorldSeed\":56,\"ActiveHullId\":\"boat.punt\"," +
            "\"OwnedBoats\":[\"boat.dory\",\"boat.punt\"],\"RepairedBoats\":[\"boat.dory\",\"boat.punt\"]," +
            "\"RestRegion\":\"region.st_peters\",\"RestPosX\":1.5,\"RestPosY\":2.5,\"RestLevel\":1,\"RestBedId\":\"bunk\"," +
            "\"RestWokeAtSeconds\":900.0,\"RestAboard\":true,\"RestBoatHullId\":\"boat.punt\"," +
            "\"RestBoatRegion\":\"region.st_peters\",\"RestBoatPosX\":240.0,\"RestBoatPosY\":-30.0,\"RestBoatRotation\":-90.0}";

        static BoatPlaceDto Row(string boat, float x = 1f) => new BoatPlaceDto
        {
            BoatId = boat, RegionId = "region.st_peters", X = x, Y = 2f, Heading = 45f, Lies = (int)BoatLie.MadeFast,
            BoatCleatId = "bow", TiedToId = "wharf.1", HeldX = 3f, HeldY = 4f, LineMetres = 5f,
        };

        [Test]
        public void EveryOlderVersion_Loads_WithNoBoatLost()
        {
            for (int version = 0; version < 36; version++)
            {
                SaveData save = SaveSerialization.FromJson("{\"SchemaVersion\":" + version +
                    ",\"Money\":77,\"ActiveHullId\":\"boat.punt\",\"OwnedBoats\":[\"boat.dory\",\"boat.punt\"]}");
                Assert.AreEqual(SaveMigration.CurrentVersion, save.SchemaVersion, "from " + version);
                Assert.AreEqual(77, save.Money, "from " + version);
                CollectionAssert.AreEqual(new[] { "boat.dory", "boat.punt" }, save.OwnedBoats, "from " + version);
                Assert.AreEqual("boat.punt", save.ActiveHullId, "from " + version);
                Assert.IsNotNull(save.BoatPlaces, "from " + version);
                Assert.IsEmpty(save.BoatPlaces, "no place is invented, from " + version);
            }
        }

        // Everything a boat of his can have in, on or beside her, written once in the save's own form.
        static SaveData Laden()
        {
            SaveData save = SaveMigration.NewGame();
            save.ActiveHullId = "boat.punt";
            save.OwnedBoats = new List<string> { "boat.dory", "boat.punt" };
            save.RepairedBoats = new List<string> { "boat.dory", "boat.punt" };
            save.OwnedGear = new List<string> { "gear.rod", "gear.bucket" };
            save.PlacedTraps = new List<PlacedTrapDto> { new PlacedTrapDto { InstanceId = "t1", TrapDefId = "trap.lobster",
                Region = "region.st_peters", PosX = 4f, PosY = 5f } };
            save.PotStock = new List<PotStock> { new PotStock { TrapDefId = "trap.lobster", Count = 7 } };
            save.BoatHoldCatch = new List<HeldCatchDto> { new HeldCatchDto { SpeciesId = "fish.atlantic_cod", Quantity = 3 } };
            save.BucketCatch = new List<HeldCatchDto> { new HeldCatchDto { SpeciesId = "fish.atlantic_cod", Quantity = 1 } };
            save.HullFuel = new List<HullFuelDto> { new HullFuelDto { HullId = "boat.punt", Litres = 6f } };
            save.StoredContainers = new List<StoredContainerDto> { new StoredContainerDto { Key = "store.box", ContainerDefId = "box",
                Catch = new List<HeldCatchDto> { new HeldCatchDto { SpeciesId = "fish.atlantic_cod", Quantity = 2 } } } };
            save.DeckItems = new List<DeckItemDto> { new DeckItemDto { DeckKey = "boat.punt", KindId = "gear.bucket", InstanceId = "b1", X = 1f } };
            save.PotStacks = new List<PotStackRecord> { new PotStackRecord("deck.boat.punt", "trap.lobster", 2) };
            return save;
        }

        // The first version that wrote each list; before it there was nothing to lose.
        static readonly (string Field, int Since)[] Kept =
        {
            ("OwnedBoats", 1), ("RepairedBoats", 2), ("OwnedGear", 2), ("PlacedTraps", 5), ("PotStock", 4),
            ("BoatHoldCatch", 6), ("BucketCatch", 6), ("HullFuel", 14), ("StoredContainers", 25), ("DeckItems", 30), ("PotStacks", 32),
        };

        [Test]
        public void EveryOlderVersion_KeepsCatchGearAndPots()
        {
            string whole = SaveSerialization.ToJson(Laden());
            SaveData same = SaveSerialization.FromJson(whole);      // what the healing of this version leaves of it
            for (int version = 1; version < SaveMigration.CurrentVersion; version++)
            {
                SaveData save = JsonUtility.FromJson<SaveData>(whole);
                save.SchemaVersion = version;
                save = SaveMigration.Migrate(save);
                foreach ((string field, int since) in Kept)
                    if (version >= since)
                        Assert.AreEqual(Written(same, field), Written(save, field), field + ", from version " + version);
            }
        }

        static string Written(SaveData save, string field)
        {
            object rows = typeof(SaveData).GetField(field).GetValue(save);
            var text = new System.Text.StringBuilder();
            foreach (object row in (System.Collections.IEnumerable)rows)
                text.Append(row is string s ? s : JsonUtility.ToJson(row)).Append('\n');
            Assert.Greater(text.Length, 0, field + " is empty, so nothing would be compared");
            return text.ToString();
        }

        [Test]
        public void TheOneKnownPlace_GoesToTheBoatHeSleptAboard()
        {
            SaveData save = SaveSerialization.FromJson(SleptAboard);
            Assert.AreEqual(1, save.BoatPlaces.Count);
            BoatPlaceDto row = BoatPlaceRows.Find(save, "boat.punt");
            Assert.AreEqual("region.st_peters", row.RegionId);
            Assert.AreEqual(240f, row.X);
            Assert.AreEqual(-30f, row.Y);
            Assert.AreEqual(90f, row.Heading);
            Assert.AreEqual(BoatLie.Loose, row.Lie);
            Assert.IsNull(BoatPlaceRows.Find(save, "boat.dory"), "the other starts at her home place");
            SleepPlace slept = RestLocker.Place(save);
            Assert.IsTrue(slept.Aboard, "the rest itself is untouched");
            Assert.AreEqual(77, save.Money);
            Assert.AreEqual(56, save.WorldSeed);
        }

        [Test]
        public void SleptAshore_GivesNoBoatAPlace()
        {
            SaveData save = SaveSerialization.FromJson(SleptAboard.Replace("\"RestAboard\":true", "\"RestAboard\":false"));
            Assert.IsEmpty(save.BoatPlaces);
        }

        [Test]
        public void ARow_ComesBackWhole()
        {
            SaveData save = SaveMigration.NewGame();
            Assert.IsTrue(BoatPlaceRows.Put(save, Row("boat.dory")));
            Assert.IsTrue(BoatPlaceRows.Put(save, Row("boat.punt", 9f)));
            Assert.IsTrue(BoatPlaceRows.Put(save, Row("boat.dory", 7f)), "her earlier row is replaced");
            string json = SaveSerialization.ToJson(save);
            SaveData back = SaveSerialization.FromJson(json);
            Assert.AreEqual(json, SaveSerialization.ToJson(back));
            Assert.AreEqual(2, back.BoatPlaces.Count);
            BoatPlaceDto dory = BoatPlaceRows.Find(back, "boat.dory");
            Assert.AreEqual((7f, 2f, 45f, BoatLie.MadeFast, "bow", "wharf.1", 3f, 4f, 5f),
                (dory.X, dory.Y, dory.Heading, dory.Lie, dory.BoatCleatId, dory.TiedToId, dory.HeldX, dory.HeldY, dory.LineMetres));
        }

        [Test]
        public void BrokenRows_AreDropped_AndTheBoatsStay()
        {
            SaveData save = SaveMigration.NewGame();
            save.OwnedBoats = new List<string> { "boat.dory", "boat.punt", "boat.skiff" };
            BoatPlaceDto nowhere = Row("boat.dory"); nowhere.RegionId = "";
            BoatPlaceDto nan = Row("boat.punt"); nan.X = float.NaN;
            BoatPlaceDto line = Row("boat.skiff"); line.HeldX = float.PositiveInfinity; line.TiedToId = null;
            save.BoatPlaces = new List<BoatPlaceDto> { null, nowhere, nan, Row(""), line, Row("boat.skiff", 50f) };
            SaveMigration.Migrate(save);
            Assert.AreEqual(1, save.BoatPlaces.Count, "one row a boat, the first that is whole");
            Assert.AreEqual(1f, save.BoatPlaces[0].X);
            Assert.AreEqual(BoatLie.Loose, save.BoatPlaces[0].Lie, "a line to nowhere holds nothing");
            CollectionAssert.AreEqual(new[] { "boat.dory", "boat.punt", "boat.skiff" }, save.OwnedBoats);
            string once = SaveSerialization.ToJson(save);
            Assert.AreEqual(once, SaveSerialization.ToJson(SaveMigration.Migrate(save)));

            save.BoatPlaces[0].Lies = 99;
            Assert.AreEqual(BoatLie.Loose, save.BoatPlaces[0].Lie, "a number of a later build reads as nothing");
        }
    }
}
