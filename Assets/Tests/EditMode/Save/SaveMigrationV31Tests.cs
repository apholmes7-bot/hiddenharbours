using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using HiddenHarbours.Core;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// v30 -> v31: MOVED PALLETS (one bump for one list, data only). Pins the obligations of a schema bump: a real
    /// v30 file loads as v31 with no pallet rows and nothing else in it moves; a v31 file round-trips byte for
    /// byte; the rows come back exactly; the load repair is asset-free and idempotent; both save files read and
    /// write the same format.
    /// </summary>
    public class SaveMigrationV31Tests
    {
        const string Groceries = "islandgood.groceries";
        const string Propane = "islandgood.propane";

        /// <summary>A v30 file as the v30 build writes it: earlier rows, a shovel in his hand, a can on the
        /// dory's deck and a picked bed. No v31 key appears in it.</summary>
        const string V30File =
            "{\"SchemaVersion\":30,\"WorldSeed\":77,\"GameTimeSeconds\":4321.5,\"Money\":250,\"DayIndex\":3," +
            "\"OwnedBoats\":[\"boat.dory\"],\"ActiveHullId\":\"boat.dory\"," +
            "\"OnboardingFlags\":[{\"Key\":\"met_ginny\",\"Value\":true}]," +
            "\"RelationshipPairs\":[{\"A\":\"npc.aunt_ginny\",\"B\":\"player\",\"Strength\":12}]," +
            "\"HeldItems\":[{\"PlayerKey\":\"player.local\",\"Hand\":1,\"KindId\":\"tool.shovel\"," +
                "\"InstanceId\":\"tool.st_peters.shovel\",\"Catch\":[],\"Litres\":0.0}]," +
            "\"DeckItems\":[{\"DeckKey\":\"boat.dory\",\"KindId\":\"fuelstore.gas_jerry_s20\"," +
                "\"InstanceId\":\"fuelstore.gas_jerry_s20.wharf_1\",\"X\":0.25,\"Y\":0.6,\"Z\":0.09,\"Bearing\":-35.0," +
                "\"Catch\":[],\"Litres\":7.5}]," +
            "\"PickingBeds\":[{\"BedId\":\"pickingbed.st_peters_mussels\",\"RegionId\":\"region.st_peters\"," +
                "\"TakenAtSeconds\":[4000.0],\"LastPickSeconds\":4000.0}]}";

        // ---- 1. an older save ---------------------------------------------------------------------------

        [Test]
        public void TheSchemaIsAtLeast31()
        {
            Assert.GreaterOrEqual(SaveMigration.CurrentVersion, 31,
                "moved pallets took v31; a later change that bumps the save takes the next number");
        }

        [Test]
        public void ARealV30File_LoadsAsV31_WithNoPalletRows()
        {
            SaveData save = SaveSerialization.FromJson(V30File);

            Assert.AreEqual(SaveMigration.CurrentVersion, save.SchemaVersion);
            Assert.IsNotNull(save.Pallets);
            Assert.AreEqual(0, save.Pallets.Count, "no pallet is invented: every pallet stands where its scene puts it");
        }

        [Test]
        public void ARealV30File_KeepsEverythingItHeld()
        {
            SaveData save = SaveSerialization.FromJson(V30File);

            Assert.AreEqual(77, save.WorldSeed);
            Assert.AreEqual(4321.5d, save.GameTimeSeconds);
            Assert.AreEqual(250, save.Money);
            Assert.AreEqual(1, save.RelationshipPairs.Count);
            Assert.AreEqual(1, save.HeldItems.Count, "the shovel is still in his hand");
            Assert.AreEqual("tool.st_peters.shovel", save.HeldItems[0].InstanceId);
            Assert.AreEqual(1, save.DeckItems.Count, "the can is still on deck");
            Assert.AreEqual(7.5f, save.DeckItems[0].Litres);
            Assert.AreEqual(1, save.PickingBeds.Count, "the bed is still picked");
        }

        [Test]
        public void TheStep_MovesNothingElseInTheWholeFile()
        {
            SaveData save = SaveSerialization.FromJson(V30File);
            string asItStands = SaveSerialization.ToJson(save);

            save.SchemaVersion = 30;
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
            Assert.IsNotNull(save.HeldItems, "the v30 step still ran");
            Assert.AreEqual(0, save.Pallets.Count);
        }

        [Test]
        public void ANullList_IsRepairedAtCurrentVersion()
        {
            SaveData save = SaveMigration.Migrate(new SaveData
            {
                SchemaVersion = SaveMigration.CurrentVersion,
                Pallets = null,
            });
            Assert.IsNotNull(save.Pallets);
        }

        [Test]
        public void ANewGame_IsCurrent_WithNoPalletRows()
        {
            SaveData save = SaveMigration.NewGame();
            Assert.AreEqual(SaveMigration.CurrentVersion, save.SchemaVersion);
            Assert.AreEqual(0, save.Pallets.Count);
        }

        // ---- 2. a v31 save ------------------------------------------------------------------------------

        [Test]
        public void AV31Save_RoundTripsByteStable()
        {
            string first = SaveSerialization.ToJson(WithPallets());
            string second = SaveSerialization.ToJson(SaveSerialization.FromJson(first));
            string third = SaveSerialization.ToJson(SaveSerialization.FromJson(second));
            Assert.AreEqual(first, second);
            Assert.AreEqual(second, third);
        }

        [Test]
        public void TheRows_ComeBackExactly()
        {
            SaveData loaded = SaveSerialization.FromJson(SaveSerialization.ToJson(WithPallets()));

            Assert.AreEqual(2, loaded.Pallets.Count);
            PalletRowDto dock = PalletRows.Find(loaded, "pallet.st_peters.store_door_1");
            Assert.IsNotNull(dock);
            Assert.AreEqual("pallet.gma", dock.KindId);
            Assert.AreEqual(15.375f, dock.X);
            Assert.AreEqual(-22.125f, dock.Y);
            Assert.AreEqual(-37.5f, dock.Bearing);
            Assert.AreEqual(2, dock.Goods.Count);
            Assert.AreEqual(Groceries, dock.Goods[0].GoodId);
            Assert.AreEqual(120f, dock.Goods[0].Units);
            Assert.AreEqual(Propane, dock.Goods[1].GoodId);
            Assert.AreEqual(40f, dock.Goods[1].Units);

            PalletRowDto empty = PalletRows.Find(loaded, "pallet.st_peters.wharf_2");
            Assert.IsNotNull(empty);
            Assert.AreEqual(0, empty.Goods.Count, "a bare pallet is saved bare");
        }

        [Test]
        public void TheNewKeys_AreInTheFile_AndNoLiftTideWindOrWeather()
        {
            string json = SaveSerialization.ToJson(WithPallets());
            foreach (string key in new[] { "\"Pallets\"", "\"PalletId\"", "\"KindId\"", "\"Bearing\"", "\"GoodId\"", "\"Units\"" })
                StringAssert.Contains(key, json);
            foreach (string forbidden in new[] { "tide", "wind", "weather" })
                Assert.AreEqual(-1, json.IndexOf(forbidden, StringComparison.OrdinalIgnoreCase), forbidden);
            string row = UnityEngine.JsonUtility.ToJson(WithPallets().Pallets[0]);
            StringAssert.Contains("\"SupportKind\":0", row, "v33 defaults to ground");
            foreach (string forbidden in new[] { "lift", "height" })
                Assert.AreEqual(-1, row.IndexOf(forbidden, StringComparison.OrdinalIgnoreCase), "a pallet row keeps no " + forbidden);
        }

        [Test]
        public void Write_ReplacesARowInPlace_AndKeepsTheOthers()
        {
            SaveData save = WithPallets();
            PalletRows.Write(save, new PalletRowDto { PalletId = "pallet.st_peters.store_door_1", KindId = "pallet.gma", X = 1f, Y = 2f });

            Assert.AreEqual(2, save.Pallets.Count, "one row per pallet");
            Assert.AreEqual("pallet.st_peters.store_door_1", save.Pallets[0].PalletId, "the order is kept");
            Assert.AreEqual(1f, save.Pallets[0].X);
            Assert.AreEqual("pallet.st_peters.wharf_2", save.Pallets[1].PalletId);
        }

        [Test]
        public void TheRowHelpers_AreNullSafe()
        {
            Assert.IsNull(PalletRows.Find(null, "pallet.a"));
            Assert.DoesNotThrow(() => PalletRows.Write(null, new PalletRowDto { PalletId = "pallet.a", KindId = "pallet.gma" }));
            SaveData save = SaveMigration.NewGame();
            save.Pallets = null;
            Assert.IsNull(PalletRows.Find(save, "pallet.a"));
            PalletRows.Write(save, null);
            PalletRows.Write(save, new PalletRowDto { PalletId = "", KindId = "pallet.gma" });
            Assert.IsTrue(save.Pallets == null || save.Pallets.Count == 0, "a row with no id is never written");
            PalletRows.Write(save, new PalletRowDto { PalletId = "pallet.a", KindId = "pallet.gma" });
            Assert.AreEqual(1, save.Pallets.Count);
        }

        // ---- 3. the load repair -------------------------------------------------------------------------

        [Test]
        public void Repair_DropsBadRowsAndLines_FirstOfARepeatWins()
        {
            SaveData save = Migrated(
                "\"Pallets\":[" +
                "null," +
                "{\"PalletId\":\"\",\"KindId\":\"pallet.gma\"}," +                                    // no id
                "{\"PalletId\":\"a\",\"KindId\":\"\"}," +                                             // no kind
                "{\"PalletId\":\"b\",\"KindId\":\"pallet.gma\",\"X\":1.5,\"Y\":-2.0,\"Bearing\":90.0," +
                    "\"Goods\":[{\"GoodId\":\"\",\"Units\":3}," +                                     // no good
                    "{\"GoodId\":\"islandgood.propane\",\"Units\":0}," +                              // none of it
                    "{\"GoodId\":\"islandgood.propane\",\"Units\":-4}," +                             // less than none
                    "{\"GoodId\":\"islandgood.groceries\",\"Units\":12.5}]}," +                       // kept
                "{\"PalletId\":\"b\",\"KindId\":\"pallet.gma\",\"X\":9.0}," +                         // repeat
                "{\"PalletId\":\"c\",\"KindId\":\"pallet.gma\"}" +                                   // kept, no goods key
                "]");

            Assert.AreEqual(2, save.Pallets.Count);
            Assert.AreEqual("b", save.Pallets[0].PalletId);
            Assert.AreEqual(1.5f, save.Pallets[0].X, "the first of a repeat wins");
            Assert.AreEqual(90f, save.Pallets[0].Bearing);
            Assert.AreEqual(1, save.Pallets[0].Goods.Count);
            Assert.AreEqual(Groceries, save.Pallets[0].Goods[0].GoodId);
            Assert.AreEqual(12.5f, save.Pallets[0].Goods[0].Units);
            Assert.AreEqual("c", save.Pallets[1].PalletId);
            Assert.IsNotNull(save.Pallets[1].Goods);
        }

        [Test]
        public void Repair_DropsANonFiniteSpot()
        {
            SaveData save = SaveMigration.NewGame();
            save.Pallets.Add(new PalletRowDto { PalletId = "nan", KindId = "pallet.gma", X = float.NaN });
            save.Pallets.Add(new PalletRowDto { PalletId = "inf", KindId = "pallet.gma", Bearing = float.PositiveInfinity });
            save.Pallets.Add(new PalletRowDto { PalletId = "ok", KindId = "pallet.gma", X = 3f });
            save.Pallets[2].Goods.Add(new PalletGoodsDto(Propane, float.NaN));
            SaveMigration.Migrate(save);
            Assert.AreEqual(1, save.Pallets.Count);
            Assert.AreEqual("ok", save.Pallets[0].PalletId);
            Assert.AreEqual(0, save.Pallets[0].Goods.Count);
        }

        [Test]
        public void Repair_IsIdempotent_OnADamagedFile()
        {
            string damaged = "{\"SchemaVersion\":31,\"Pallets\":[null," +
                             "{\"PalletId\":\"a\",\"KindId\":\"pallet.gma\",\"Goods\":[null,{\"GoodId\":\"islandgood.propane\",\"Units\":2}]}," +
                             "{\"PalletId\":\"a\",\"KindId\":\"pallet.gma\"}]}";
            SaveData once = SaveSerialization.FromJson(damaged);
            string first = SaveSerialization.ToJson(once);
            SaveMigration.Migrate(once);
            Assert.AreEqual(first, SaveSerialization.ToJson(once));
            Assert.AreEqual(first, SaveSerialization.ToJson(SaveSerialization.FromJson(first)));
            Assert.AreEqual(1, once.Pallets.Count);
            Assert.AreEqual(1, once.Pallets[0].Goods.Count);
        }

        [Test]
        public void Repair_LeavesWrittenRowsUntouched()
        {
            SaveData save = WithPallets();
            string written = SaveSerialization.ToJson(save);
            SaveMigration.Migrate(save);
            Assert.AreEqual(written, SaveSerialization.ToJson(save));
        }

        // ---- 4. both save files -------------------------------------------------------------------------

        [Test]
        public void TheFullGameFile_AndTheDemoFile_ReadAndWriteTheSameFormat()
        {
            string dir = Path.Combine(Path.GetTempPath(), "save-v31-" + Guid.NewGuid().ToString("N"));
            string full = Path.Combine(dir, SaveStore.DefaultFileName);
            string demo = Path.Combine(dir, "demo", SaveStore.DefaultFileName);
            try
            {
                SaveData save = WithPallets();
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
        public void AV30File_OnDisk_LoadsAsV31()
        {
            string dir = Path.Combine(Path.GetTempPath(), "save-v31-" + Guid.NewGuid().ToString("N"));
            string path = Path.Combine(dir, SaveStore.DefaultFileName);
            try
            {
                Directory.CreateDirectory(dir);
                File.WriteAllText(path, V30File);
                SaveData loaded = SaveStore.Read(path);
                Assert.IsNotNull(loaded);
                Assert.AreEqual(SaveMigration.CurrentVersion, loaded.SchemaVersion);
                Assert.AreEqual(0, loaded.Pallets.Count);
                Assert.AreEqual(1, loaded.HeldItems.Count);
                Assert.AreEqual(250, loaded.Money);
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }

        // ---- helpers ------------------------------------------------------------------------------------

        /// <summary>A v31 game: a loaded pallet set down at the store door and a bare one on the wharf, written
        /// the way the pallets write them.</summary>
        static SaveData WithPallets()
        {
            SaveData save = SaveSerialization.FromJson(V30File);
            var dock = new PalletRowDto
            {
                PalletId = "pallet.st_peters.store_door_1", KindId = "pallet.gma", X = 15.375f, Y = -22.125f, Bearing = -37.5f,
            };
            dock.Goods.Add(new PalletGoodsDto(Groceries, 120f));
            dock.Goods.Add(new PalletGoodsDto(Propane, 40f));
            PalletRows.Write(save, dock);
            PalletRows.Write(save, new PalletRowDto { PalletId = "pallet.st_peters.wharf_2", KindId = "pallet.gma", X = 3f, Y = 6.5f });
            return save;
        }

        /// <summary>A v31 file holding <paramref name="fields"/>, through the load repair.</summary>
        static SaveData Migrated(string fields) =>
            SaveSerialization.FromJson("{\"SchemaVersion\":31," + fields + "}");
    }
}
