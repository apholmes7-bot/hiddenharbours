using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using HiddenHarbours.Core;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// v29 -> v30: WHAT HE CARRIES, AND WHAT HE SET DOWN ON A DECK (one bump for two lists, data only). Pins the
    /// obligations of a schema bump: a real v29 file loads as v30 with empty hands and decks and nothing else in
    /// it moves; a v30 file round-trips byte for byte; the rows come back exactly; the load repair is asset-free,
    /// idempotent and keeps one placed thing in one place; both save files read and write the same format.
    /// </summary>
    public class SaveMigrationV30Tests
    {
        const string Clam = "fish.soft_shell_clam";

        /// <summary>A v29 file as the v29 build writes it: the earlier rows and one relationship pair. No v30
        /// key appears in it.</summary>
        const string V29File =
            "{\"SchemaVersion\":29,\"WorldSeed\":77,\"GameTimeSeconds\":4321.5,\"Money\":250,\"DayIndex\":3," +
            "\"OwnedBoats\":[\"boat.dory\"],\"ActiveHullId\":\"boat.dory\"," +
            "\"OnboardingFlags\":[{\"Key\":\"met_ginny\",\"Value\":true}]," +
            "\"OwnedGear\":[\"tool.rod\"],\"BucketCatch\":[{\"SpeciesId\":\"fish.soft_shell_clam\",\"Quantity\":2," +
                "\"SpoilAccrued\":0.1,\"LastSettleGameSeconds\":4000.0,\"Mode\":0}]," +
            "\"PlayerSkills\":[{\"PlayerKey\":\"player.local\",\"SkillId\":\"skill.rod_fishing\",\"Experience\":57}]," +
            "\"RelationshipPairs\":[{\"A\":\"npc.aunt_ginny\",\"B\":\"player\",\"Strength\":12}]}";

        // ---- 1. an older save ---------------------------------------------------------------------------

        [Test]
        public void TheSchemaIsAtLeast30()
        {
            Assert.GreaterOrEqual(SaveMigration.CurrentVersion, 30,
                "carried things took v30; a later change that bumps the save takes the next number");
        }

        [Test]
        public void ARealV29File_LoadsAsV30_WithEmptyHandsAndDecks()
        {
            SaveData save = SaveSerialization.FromJson(V29File);

            Assert.AreEqual(SaveMigration.CurrentVersion, save.SchemaVersion);
            Assert.IsNotNull(save.HeldItems);
            Assert.IsNotNull(save.DeckItems);
            Assert.AreEqual(0, save.HeldItems.Count, "nothing is invented in his hands");
            Assert.AreEqual(0, save.DeckItems.Count, "nothing is invented on a deck");
            Assert.IsNotNull(save.PickingBeds);
            Assert.AreEqual(0, save.PickingBeds.Count, "every picking bed is full");
            Assert.AreEqual(0, CarriedItemRows.Held(save, SavePlayerKeys.Local).Count);
        }

        [Test]
        public void ARealV29File_KeepsEverythingItHeld()
        {
            SaveData save = SaveSerialization.FromJson(V29File);

            Assert.AreEqual(77, save.WorldSeed);
            Assert.AreEqual(4321.5d, save.GameTimeSeconds);
            Assert.AreEqual(250, save.Money);
            Assert.AreEqual(3, save.DayIndex);
            Assert.AreEqual(57, PlayerSkillRows.Experience(save, SavePlayerKeys.Local, "skill.rod_fishing"));
            Assert.AreEqual(1, save.RelationshipPairs.Count, "the standing is kept");
            Assert.AreEqual(2, save.BucketCatch[0].Quantity, "the belt pail is kept");
        }

        [Test]
        public void TheStep_MovesNothingElseInTheWholeFile()
        {
            SaveData save = SaveSerialization.FromJson(V29File);
            string asItStands = SaveSerialization.ToJson(save);

            save.SchemaVersion = 29;
            SaveMigration.Migrate(save);

            Assert.AreEqual(SaveMigration.CurrentVersion, save.SchemaVersion);
            Assert.AreEqual(asItStands, SaveSerialization.ToJson(save));
        }

        [Test]
        public void AVersionlessSave_WalksTheWholeChain()
        {
            SaveData save = SaveSerialization.FromJson("{\"SchemaVersion\":0,\"WorldSeed\":42,\"Money\":15}");
            Assert.AreEqual(SaveMigration.CurrentVersion, save.SchemaVersion);
            Assert.AreEqual(42, save.WorldSeed);
            Assert.IsNotNull(save.RelationshipPairs, "the v29 step still ran");
            Assert.AreEqual(0, save.HeldItems.Count);
            Assert.AreEqual(0, save.DeckItems.Count);
            Assert.AreEqual(0, save.PickingBeds.Count);
        }

        [Test]
        public void NullLists_AreRepairedAtCurrentVersion()
        {
            SaveData save = SaveMigration.Migrate(new SaveData
            {
                SchemaVersion = SaveMigration.CurrentVersion,
                HeldItems = null,
                DeckItems = null,
                PickingBeds = null,
            });
            Assert.IsNotNull(save.HeldItems);
            Assert.IsNotNull(save.DeckItems);
            Assert.IsNotNull(save.PickingBeds);
        }

        [Test]
        public void ANewGame_IsCurrent_WithNoV30Rows()
        {
            SaveData save = SaveMigration.NewGame();
            Assert.AreEqual(SaveMigration.CurrentVersion, save.SchemaVersion);
            Assert.AreEqual(0, save.HeldItems.Count);
            Assert.AreEqual(0, save.DeckItems.Count);
            Assert.AreEqual(0, save.PickingBeds.Count);
        }

        // ---- 2. a v30 save ------------------------------------------------------------------------------

        [Test]
        public void AV30Save_RoundTripsByteStable()
        {
            string first = SaveSerialization.ToJson(WithCarried());
            string second = SaveSerialization.ToJson(SaveSerialization.FromJson(first));
            string third = SaveSerialization.ToJson(SaveSerialization.FromJson(second));
            Assert.AreEqual(first, second);
            Assert.AreEqual(second, third);
        }

        // ---- a tool on his back: a row with no hand ------------------------------------------------------

        static HeldItemDto OnBack(string kind, string instance) => new HeldItemDto { Hand = 0, KindId = kind, InstanceId = instance };

        [Test]
        public void ARowWithNoHand_ThatNamesAPlacedTool_IsKept_OnePerPlayer()
        {
            SaveData save = WithCarried();
            int before = save.HeldItems.Count;
            save.HeldItems.Add(OnBack("tool.rod", "tool.st_peters.rod"));
            save.HeldItems.Add(OnBack("tool.rod_deep", "tool.st_peters.rod_deep"));
            string first = SaveSerialization.ToJson(save);
            SaveData loaded = SaveSerialization.FromJson(first);
            Assert.AreEqual(before + 1, loaded.HeldItems.Count, "one on his back; the other lies at its own spot");
            Assert.AreEqual("tool.st_peters.rod", loaded.HeldItems[before].InstanceId);
            Assert.IsTrue(CarriedItemRows.IsHeld(loaded, "tool.st_peters.rod"));
            Assert.IsFalse(CarriedItemRows.IsHeld(loaded, "tool.st_peters.rod_deep"));
            string second = SaveSerialization.ToJson(loaded);
            Assert.AreEqual(second, SaveSerialization.ToJson(SaveSerialization.FromJson(second)));
            // The first files with such a row are of version 35.
            SaveData older = UnityEngine.JsonUtility.FromJson<SaveData>(second);
            older.SchemaVersion = 35;
            Assert.AreEqual(second, SaveSerialization.ToJson(SaveMigration.Migrate(older)), "a version 35 file keeps the tool on his back");
        }

        [TestCase("", "tool.st_peters.rod")]
        [TestCase("tool.rod", "")]
        [TestCase("container.bucket", "container.st_peters.bucket")]
        [TestCase("fish.soft_shell_clam", "")]
        public void ARowWithNoHand_ThatNamesNoTool_IsThrownAway(string kind, string instance)
        {
            SaveData save = WithCarried();
            int before = save.HeldItems.Count;
            save.HeldItems.Add(OnBack(kind, instance));
            Assert.AreEqual(before, SaveSerialization.FromJson(SaveSerialization.ToJson(save)).HeldItems.Count);
        }

        [Test]
        public void TheRows_ComeBackExactly()
        {
            SaveData loaded = SaveSerialization.FromJson(SaveSerialization.ToJson(WithCarried()));

            List<HeldItemDto> held = CarriedItemRows.Held(loaded, SavePlayerKeys.Local);
            Assert.AreEqual(2, held.Count);
            Assert.AreEqual((int)CarryHandSide.Right, held[0].Hand);
            Assert.AreEqual("tool.shovel", held[0].KindId);
            Assert.AreEqual("tool.st_peters.shovel", held[0].InstanceId);
            Assert.AreEqual((int)CarryHandSide.Left, held[1].Hand);
            Assert.AreEqual("container.bucket", held[1].KindId);
            Assert.AreEqual(1, held[1].Catch.Count);
            Assert.AreEqual(Clam, held[1].Catch[0].SpeciesId);
            Assert.AreEqual(3, held[1].Catch[0].Quantity);
            Assert.AreEqual(4100.25d, held[1].Catch[0].LastSettleGameSeconds);

            List<DeckItemDto> deck = CarriedItemRows.OnDeck(loaded, "boat.dory");
            Assert.AreEqual(1, deck.Count);
            Assert.AreEqual("fuelstore.gas_jerry_s20", deck[0].KindId);
            Assert.AreEqual(0.25f, deck[0].X);
            Assert.AreEqual(0.6f, deck[0].Y);
            Assert.AreEqual(0.09f, deck[0].Z);
            Assert.AreEqual(-35f, deck[0].Bearing);
            Assert.AreEqual(7.5f, deck[0].Litres);
        }

        [Test]
        public void TheNewKeys_AreInTheFile_AndNoTideWindOrWeather()
        {
            string json = SaveSerialization.ToJson(WithCarried());
            foreach (string key in new[] { "\"HeldItems\"", "\"DeckItems\"", "\"Hand\"", "\"InstanceId\"",
                                           "\"DeckKey\"", "\"Bearing\"", "\"Litres\"" })
                StringAssert.Contains(key, json);
            foreach (string forbidden in new[] { "tide", "wind", "weather" })
                Assert.AreEqual(-1, json.IndexOf(forbidden, StringComparison.OrdinalIgnoreCase), forbidden);
        }

        // ---- 3. the load repair -------------------------------------------------------------------------

        [Test]
        public void Repair_DropsBadRows_AndKeepsOneThingInOnePlace()
        {
            SaveData save = Migrated(
                "\"HeldItems\":[" +
                "null," +
                "{\"PlayerKey\":\"\",\"Hand\":1,\"KindId\":\"tool.shovel\",\"InstanceId\":\"a\"}," +       // kept (key filled)
                "{\"PlayerKey\":\"player.local\",\"Hand\":1,\"KindId\":\"tool.rod\",\"InstanceId\":\"b\"}," + // right taken
                "{\"PlayerKey\":\"player.local\",\"Hand\":0,\"KindId\":\"container.hod\",\"InstanceId\":\"c\"}," + // no hand, no tool
                "{\"PlayerKey\":\"player.local\",\"Hand\":2,\"KindId\":\"\",\"InstanceId\":\"d\"}," +        // no kind
                "{\"PlayerKey\":\"player.local\",\"Hand\":2,\"KindId\":\"container.bucket\",\"InstanceId\":\"e\"," +
                    "\"Catch\":[{\"SpeciesId\":\"\",\"Quantity\":1},{\"SpeciesId\":\"fish.soft_shell_clam\",\"Quantity\":0}," +
                    "{\"SpeciesId\":\"fish.soft_shell_clam\",\"Quantity\":2}]}," +
                "{\"PlayerKey\":\"player.guest\",\"Hand\":3,\"KindId\":\"tool.rod\",\"InstanceId\":\"a\"}" +    // a is held already
                "]," +
                "\"DeckItems\":[" +
                "{\"DeckKey\":\"boat.dory\",\"KindId\":\"container.bucket\",\"InstanceId\":\"e\"}," +          // in a hand
                "{\"DeckKey\":\"boat.dory\",\"KindId\":\"tool.rod\",\"InstanceId\":\"\"}," +                    // no id
                "{\"DeckKey\":\"\",\"KindId\":\"tool.rod\",\"InstanceId\":\"f\"}," +                            // no deck
                "{\"DeckKey\":\"boat.dory\",\"KindId\":\"tool.rod\",\"InstanceId\":\"g\",\"X\":0.5}," +         // kept
                "{\"DeckKey\":\"boat.punt\",\"KindId\":\"tool.rod\",\"InstanceId\":\"g\"}" +                    // repeat
                "]");

            Assert.AreEqual(2, save.HeldItems.Count);
            Assert.AreEqual("a", save.HeldItems[0].InstanceId);
            Assert.AreEqual(SavePlayerKeys.Local, save.HeldItems[0].PlayerKey, "an empty key is the local player");
            Assert.AreEqual("e", save.HeldItems[1].InstanceId);
            Assert.AreEqual(1, save.HeldItems[1].Catch.Count, "empty catch rows dropped");
            Assert.AreEqual(2, save.HeldItems[1].Catch[0].Quantity);

            Assert.AreEqual(1, save.DeckItems.Count);
            Assert.AreEqual("g", save.DeckItems[0].InstanceId);
            Assert.AreEqual("boat.dory", save.DeckItems[0].DeckKey, "the first of a repeat wins");
            Assert.AreEqual(0.5f, save.DeckItems[0].X);
        }

        [Test]
        public void Repair_ABothHandsRow_TakesBothHands()
        {
            SaveData save = Migrated(
                "\"HeldItems\":[" +
                "{\"Hand\":3,\"KindId\":\"container.tote\",\"InstanceId\":\"tote\"}," +
                "{\"Hand\":2,\"KindId\":\"tool.rod\",\"InstanceId\":\"rod\"}]");
            Assert.AreEqual(1, save.HeldItems.Count);
            Assert.AreEqual("tote", save.HeldItems[0].InstanceId);
        }

        [Test]
        public void Repair_IsIdempotent_OnADamagedFile()
        {
            string damaged = "{\"SchemaVersion\":30,\"HeldItems\":[null," +
                             "{\"Hand\":1,\"KindId\":\"tool.shovel\",\"InstanceId\":\"a\"}," +
                             "{\"Hand\":1,\"KindId\":\"tool.rod\",\"InstanceId\":\"b\"}]," +
                             "\"DeckItems\":[{\"DeckKey\":\"boat.dory\",\"KindId\":\"tool.shovel\",\"InstanceId\":\"a\"}]}";
            SaveData once = SaveSerialization.FromJson(damaged);
            string first = SaveSerialization.ToJson(once);
            SaveMigration.Migrate(once);
            Assert.AreEqual(first, SaveSerialization.ToJson(once));
            Assert.AreEqual(first, SaveSerialization.ToJson(SaveSerialization.FromJson(first)));
            Assert.AreEqual(1, once.HeldItems.Count);
            Assert.AreEqual(0, once.DeckItems.Count, "the hand wins over the deck");
        }

        [Test]
        public void Repair_LeavesWrittenRowsUntouched()
        {
            SaveData save = WithCarried();
            string written = SaveSerialization.ToJson(save);
            SaveMigration.Migrate(save);
            Assert.AreEqual(written, SaveSerialization.ToJson(save));
        }

        [Test]
        public void TheRowHelpers_AreNullSafe_AndKeepOtherPlayersAndDecks()
        {
            Assert.AreEqual(0, CarriedItemRows.Held(null, null).Count);
            Assert.AreEqual(0, CarriedItemRows.OnDeck(null, "boat.dory").Count);
            Assert.DoesNotThrow(() => CarriedItemRows.WriteHeld(null, null, null));
            Assert.DoesNotThrow(() => CarriedItemRows.WriteDeck(null, "boat.dory", null));

            SaveData save = SaveMigration.NewGame();
            save.HeldItems = null;
            save.DeckItems = null;
            CarriedItemRows.WriteHeld(save, "player.guest", new[] { new HeldItemDto { Hand = 1, KindId = "tool.rod", InstanceId = "rod" } });
            CarriedItemRows.WriteHeld(save, null, new[] { new HeldItemDto { Hand = 1, KindId = "tool.shovel", InstanceId = "sh" } });
            CarriedItemRows.WriteDeck(save, "boat.punt", new[] { new DeckItemDto { KindId = "container.bucket", InstanceId = "b" } });
            CarriedItemRows.WriteDeck(save, "boat.dory", new[] { new DeckItemDto { KindId = "tool.rod", InstanceId = "x" } });

            Assert.AreEqual(1, CarriedItemRows.Held(save, "player.guest").Count, "another player's hands are kept");
            Assert.AreEqual("sh", CarriedItemRows.Held(save, SavePlayerKeys.Local)[0].InstanceId);
            Assert.AreEqual(1, CarriedItemRows.OnDeck(save, "boat.punt").Count, "another deck's rows are kept");

            // The bucket moves from the punt to the dory: it leaves the punt's rows.
            CarriedItemRows.WriteDeck(save, "boat.dory", new[] { new DeckItemDto { KindId = "container.bucket", InstanceId = "b" } });
            Assert.AreEqual(0, CarriedItemRows.OnDeck(save, "boat.punt").Count);
            Assert.AreEqual("b", CarriedItemRows.OnDeck(save, "boat.dory")[0].InstanceId);

            // He takes it into his hand: it leaves the deck.
            CarriedItemRows.WriteHeld(save, null, new[] { new HeldItemDto { Hand = 2, KindId = "container.bucket", InstanceId = "b" } });
            Assert.AreEqual(0, CarriedItemRows.OnDeck(save, "boat.dory").Count);
        }

        // ---- 4. both save files -------------------------------------------------------------------------

        [Test]
        public void TheFullGameFile_AndTheDemoFile_ReadAndWriteTheSameFormat()
        {
            string dir = Path.Combine(Path.GetTempPath(), "save-v30-" + Guid.NewGuid().ToString("N"));
            string full = Path.Combine(dir, SaveStore.DefaultFileName);
            string demo = Path.Combine(dir, "demo", SaveStore.DefaultFileName);
            try
            {
                SaveData save = WithCarried();
                string expected = SaveSerialization.ToJson(save);
                foreach (string path in new[] { full, demo })
                {
                    SaveStore.Write(save, path);
                    SaveStore.Write(save, path);
                    SaveData loaded = SaveStore.Read(path);
                    Assert.IsNotNull(loaded, path);
                    Assert.AreEqual(expected, SaveSerialization.ToJson(loaded), path);
                }
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }

        [Test]
        public void AV29DemoFile_OnDisk_LoadsAsV30()
        {
            string dir = Path.Combine(Path.GetTempPath(), "save-v30-" + Guid.NewGuid().ToString("N"));
            string demo = Path.Combine(dir, "demo", SaveStore.DefaultFileName);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(demo));
                File.WriteAllText(demo, V29File);
                SaveData loaded = SaveStore.Read(demo);
                Assert.IsNotNull(loaded);
                Assert.AreEqual(SaveMigration.CurrentVersion, loaded.SchemaVersion);
                Assert.AreEqual(0, loaded.HeldItems.Count);
                Assert.AreEqual(0, loaded.DeckItems.Count);
                Assert.AreEqual(250, loaded.Money);
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }

        // ---- helpers ------------------------------------------------------------------------------------

        /// <summary>A v30 game: a shovel in his right hand, a pail of three clams in his left, a can on the dory's
        /// deck, written the way the hands and the deck write them.</summary>
        static SaveData WithCarried()
        {
            SaveData save = SaveSerialization.FromJson(V29File);
            var pail = new HeldItemDto { Hand = (int)CarryHandSide.Left, KindId = "container.bucket", InstanceId = "container.st_peters.pail" };
            pail.Catch.Add(new HeldCatchDto(Clam, 3, 0.2f, 4100.25d, 0));
            CarriedItemRows.WriteHeld(save, SavePlayerKeys.Local, new[]
            {
                new HeldItemDto { Hand = (int)CarryHandSide.Right, KindId = "tool.shovel", InstanceId = "tool.st_peters.shovel" },
                pail,
            });
            CarriedItemRows.WriteDeck(save, "boat.dory", new[]
            {
                new DeckItemDto { KindId = "fuelstore.gas_jerry_s20", InstanceId = "fuelstore.gas_jerry_s20.wharf_1",
                                  X = 0.25f, Y = 0.6f, Z = 0.09f, Bearing = -35f, Litres = 7.5f },
            });
            return save;
        }

        /// <summary>A v30 file holding <paramref name="fields"/>, through the load repair.</summary>
        static SaveData Migrated(string fields) =>
            SaveSerialization.FromJson("{\"SchemaVersion\":30," + fields + "}");
    }
}
