using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// v28 -> v29: RELATIONSHIPS (ADR 0067; one bump for one list, data only). Pins the obligations of a schema
    /// bump: a real v28 file loads as v29 with no relationship rows and nothing else in it moves; such a file
    /// restores everyone as seeded; a v29 file round-trips byte for byte; the rows come back exactly; the load
    /// repair is asset-free, idempotent and never changes a strength; both save files read and write the same
    /// format.
    /// </summary>
    public class SaveMigrationV29Tests
    {
        const string Player = RelationshipGraph.PlayerId;
        const string Ginny = "npc.aunt_ginny";
        const string Basil = "npc.basil_samson";
        const string Keeper = "npc.keeper";

        /// <summary>A v28 file as the v28 build writes it: the v27 rows and one picture. No v29 key appears in
        /// it.</summary>
        const string V28File =
            "{\"SchemaVersion\":28,\"WorldSeed\":77,\"GameTimeSeconds\":4321.5,\"Money\":250,\"DayIndex\":3," +
            "\"OwnedBoats\":[\"boat.dory\"],\"ActiveHullId\":\"boat.dory\"," +
            "\"OnboardingFlags\":[{\"Key\":\"met_ginny\",\"Value\":true}]," +
            "\"OwnedGear\":[\"tool.rod\"],\"WornOutfitId\":\"outfit.oilskin_yellow\"," +
            "\"SupplyStock\":[{\"SupplyId\":\"supply.ice\",\"Count\":4}]," +
            "\"PlayerSkills\":[{\"PlayerKey\":\"player.local\",\"SkillId\":\"skill.rod_fishing\",\"Experience\":57}]," +
            "\"Photos\":[{\"PlayerKey\":\"player.local\",\"Number\":1,\"GameTimeSeconds\":1.0," +
                "\"RegionId\":\"region.st_peters\",\"Score\":50,\"Subjects\":[{\"SubjectId\":\"wildlife.grey_seal\"," +
                "\"Count\":1,\"Pose\":0,\"Score\":50}]}]}";

        private readonly List<UnityEngine.Object> _made = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (UnityEngine.Object o in _made) UnityEngine.Object.DestroyImmediate(o);
            _made.Clear();
        }

        // ---- 1. an older save ---------------------------------------------------------------------------

        [Test]
        public void TheSchemaIsAtLeast29()
        {
            Assert.GreaterOrEqual(SaveMigration.CurrentVersion, 29,
                "relationships took v29; a later change that bumps the save takes the next number");
        }

        [Test]
        public void ARealV28File_LoadsAsV29_WithNoRelationshipRows()
        {
            SaveData save = SaveSerialization.FromJson(V28File);

            Assert.AreEqual(SaveMigration.CurrentVersion, save.SchemaVersion);
            Assert.IsNotNull(save.RelationshipPairs);
            Assert.AreEqual(0, save.RelationshipPairs.Count, "no standing is invented");
            Assert.AreEqual(0, RelationshipSaveRows.Read(save).Count);
        }

        [Test]
        public void ARealV28File_KeepsEverythingItHeld()
        {
            SaveData save = SaveSerialization.FromJson(V28File);

            Assert.AreEqual(77, save.WorldSeed);
            Assert.AreEqual(4321.5d, save.GameTimeSeconds);
            Assert.AreEqual(250, save.Money);
            Assert.AreEqual(3, save.DayIndex);
            Assert.AreEqual(57, PlayerSkillRows.Experience(save, SavePlayerKeys.Local, "skill.rod_fishing"));
            Assert.AreEqual(1, save.Photos.Count, "the album is kept");
            Assert.AreEqual("wildlife.grey_seal", save.Photos[0].Subjects[0].SubjectId);
        }

        [Test]
        public void TheStep_MovesNothingElseInTheWholeFile()
        {
            SaveData save = SaveSerialization.FromJson(V28File);
            string asItStands = SaveSerialization.ToJson(save);

            save.SchemaVersion = 28;
            SaveMigration.Migrate(save);

            Assert.AreEqual(SaveMigration.CurrentVersion, save.SchemaVersion);
            Assert.AreEqual(asItStands, SaveSerialization.ToJson(save));
        }

        [Test]
        public void ARealV28File_RestoresEveryoneAsSeeded()
        {
            SaveData save = SaveSerialization.FromJson(V28File);
            var service = new RelationshipService(() => new[] { Tie("tie.aunt_ginny__basil_samson", Ginny, Basil, 40) },
                                                  () => null);
            service.Record(new RelationshipEvent(RelationshipEventKind.Talked, Player, Keeper));

            RelationshipDays.Restore(service, save);

            Assert.AreEqual(40, service.Graph.Strength(Ginny, Basil));
            Assert.AreEqual(RelationshipStage.Friend, service.Stage(Basil, Ginny));
            Assert.AreEqual(RelationshipStage.Stranger, service.Stage(Player, Keeper));
            Assert.AreEqual(0, service.Graph.PendingCount);
        }

        [Test]
        public void AVersionlessSave_WalksTheWholeChain()
        {
            SaveData save = SaveSerialization.FromJson("{\"SchemaVersion\":0,\"WorldSeed\":42,\"Money\":15}");
            Assert.AreEqual(SaveMigration.CurrentVersion, save.SchemaVersion);
            Assert.AreEqual(42, save.WorldSeed);
            Assert.IsNotNull(save.Photos, "the v28 step still ran");
            Assert.AreEqual(0, save.RelationshipPairs.Count);
        }

        [Test]
        public void ANullList_IsRepairedAtCurrentVersion()
        {
            SaveData save = SaveMigration.Migrate(new SaveData
            {
                SchemaVersion = SaveMigration.CurrentVersion,
                RelationshipPairs = null,
            });
            Assert.IsNotNull(save.RelationshipPairs);
        }

        [Test]
        public void ANewGame_IsCurrent_WithNoRows()
        {
            SaveData save = SaveMigration.NewGame();
            Assert.AreEqual(SaveMigration.CurrentVersion, save.SchemaVersion);
            Assert.AreEqual(0, save.RelationshipPairs.Count);
        }

        // ---- 2. a v29 save ------------------------------------------------------------------------------

        [Test]
        public void AV29Save_RoundTripsByteStable()
        {
            string first = SaveSerialization.ToJson(WithStanding());
            string second = SaveSerialization.ToJson(SaveSerialization.FromJson(first));
            string third = SaveSerialization.ToJson(SaveSerialization.FromJson(second));
            Assert.AreEqual(first, second);
            Assert.AreEqual(second, third);
        }

        [Test]
        public void TheRows_ComeBackExactly()
        {
            SaveData loaded = SaveSerialization.FromJson(SaveSerialization.ToJson(WithStanding()));

            List<RelationshipPairState> rows = RelationshipSaveRows.Read(loaded);
            Assert.AreEqual(3, rows.Count);
            Assert.AreEqual(Ginny, rows[0].A);
            Assert.AreEqual(Basil, rows[0].B);
            Assert.AreEqual(40, rows[0].Strength);
            Assert.AreEqual(Basil, rows[1].A);
            Assert.AreEqual(Keeper, rows[1].B);
            Assert.AreEqual(-20, rows[1].Strength);
            Assert.AreEqual(Keeper, rows[2].A);
            Assert.AreEqual(Player, rows[2].B);
            Assert.AreEqual(12, rows[2].Strength);
        }

        [Test]
        public void TheStep_ClearsNothingAV29FileAlreadyHolds()
        {
            SaveData save = WithStanding();
            string json = SaveSerialization.ToJson(save);
            SaveData loaded = SaveSerialization.FromJson(json);
            Assert.AreEqual(3, loaded.RelationshipPairs.Count, "a v29 file is not stepped again");
            Assert.AreEqual(json, SaveSerialization.ToJson(loaded));
        }

        [Test]
        public void TheNewKeys_AreInTheFile_AndNoStageNorTideWindOrWeather()
        {
            string json = SaveSerialization.ToJson(WithStanding());
            foreach (string key in new[] { "\"RelationshipPairs\"", "\"A\"", "\"B\"", "\"Strength\"" })
                StringAssert.Contains(key, json);
            foreach (string forbidden in new[] { "tide", "wind", "weather", "acquaintance" })
                Assert.AreEqual(-1, json.IndexOf(forbidden, StringComparison.OrdinalIgnoreCase), forbidden);
            Assert.AreEqual(-1, json.IndexOf("\"Stage\"", StringComparison.Ordinal), "the stage is worked out, never saved");
        }

        // ---- 3. the load repair -------------------------------------------------------------------------

        [Test]
        public void Repair_DropsBadRows_OrdersEachPair_KeepsTheFirstOfARepeat_AndNeverChangesAStrength()
        {
            SaveData save = Migrated(
                "\"RelationshipPairs\":[" +
                "null," +
                "{\"A\":\"\",\"B\":\"npc.keeper\",\"Strength\":5}," +
                "{\"A\":\"npc.keeper\",\"B\":\"npc.keeper\",\"Strength\":5}," +
                "{\"A\":\"player\",\"B\":\"npc.keeper\",\"Strength\":250}," +
                "{\"A\":\"npc.keeper\",\"B\":\"player\",\"Strength\":3}," +
                "{\"A\":\"npc.basil_samson\",\"B\":\"npc.aunt_ginny\",\"Strength\":-7}" +
                "]");

            Assert.AreEqual(2, save.RelationshipPairs.Count, "null, empty-id, self and repeated rows are dropped");
            Assert.AreEqual(Ginny, save.RelationshipPairs[0].A, "ids put in ordinal order, rows in pair order");
            Assert.AreEqual(Basil, save.RelationshipPairs[0].B);
            Assert.AreEqual(-7, save.RelationshipPairs[0].Strength);
            Assert.AreEqual(Keeper, save.RelationshipPairs[1].A);
            Assert.AreEqual(Player, save.RelationshipPairs[1].B);
            Assert.AreEqual(250, save.RelationshipPairs[1].Strength, "the first row wins and is not clamped here");
        }

        [Test]
        public void Repair_IsIdempotent_OnADamagedFile()
        {
            string damaged = "{\"SchemaVersion\":29,\"RelationshipPairs\":[" +
                             "{\"A\":\"player\",\"B\":\"npc.keeper\",\"Strength\":4}," +
                             "{\"A\":\"npc.keeper\",\"B\":\"player\",\"Strength\":9},null," +
                             "{\"A\":\"npc.b\",\"B\":\"npc.a\",\"Strength\":-1}]}";
            SaveData once = SaveSerialization.FromJson(damaged);
            string first = SaveSerialization.ToJson(once);
            SaveMigration.Migrate(once);
            Assert.AreEqual(first, SaveSerialization.ToJson(once));
            Assert.AreEqual(first, SaveSerialization.ToJson(SaveSerialization.FromJson(first)));
        }

        [Test]
        public void Repair_LeavesWrittenRowsUntouched()
        {
            SaveData save = WithStanding();
            string written = SaveSerialization.ToJson(save);
            SaveMigration.Migrate(save);
            Assert.AreEqual(written, SaveSerialization.ToJson(save));
        }

        [Test]
        public void TheRowHelpers_AreNullSafe()
        {
            Assert.AreEqual(0, RelationshipSaveRows.Read(null).Count);
            Assert.DoesNotThrow(() => RelationshipSaveRows.Write(null, new[] { new RelationshipPairState(Ginny, Basil, 1) }));
            SaveData save = SaveMigration.NewGame();
            save.RelationshipPairs = null;
            RelationshipSaveRows.Write(save, null);
            Assert.IsNotNull(save.RelationshipPairs);
            Assert.AreEqual(0, save.RelationshipPairs.Count);
        }

        // ---- 4. both save files -------------------------------------------------------------------------

        [Test]
        public void TheFullGameFile_AndTheDemoFile_ReadAndWriteTheSameFormat()
        {
            string dir = Path.Combine(Path.GetTempPath(), "save-v29-" + Guid.NewGuid().ToString("N"));
            string full = Path.Combine(dir, SaveStore.DefaultFileName);
            string demo = Path.Combine(dir, "demo", SaveStore.DefaultFileName);
            try
            {
                SaveData save = WithStanding();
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
        public void AV28DemoFile_OnDisk_LoadsAsV29()
        {
            string dir = Path.Combine(Path.GetTempPath(), "save-v29-" + Guid.NewGuid().ToString("N"));
            string demo = Path.Combine(dir, "demo", SaveStore.DefaultFileName);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(demo));
                File.WriteAllText(demo, V28File);
                SaveData loaded = SaveStore.Read(demo);
                Assert.IsNotNull(loaded);
                Assert.AreEqual(SaveMigration.CurrentVersion, loaded.SchemaVersion);
                Assert.AreEqual(0, loaded.RelationshipPairs.Count);
                Assert.AreEqual(250, loaded.Money);
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }

        // ---- helpers ------------------------------------------------------------------------------------

        /// <summary>A v29 game with three pairs, written the way the day tick writes them (the graph's ordinal
        /// order).</summary>
        static SaveData WithStanding()
        {
            SaveData save = SaveSerialization.FromJson(V28File);
            RelationshipSaveRows.Write(save, new[]
            {
                new RelationshipPairState(Ginny, Basil, 40),
                new RelationshipPairState(Basil, Keeper, -20),
                new RelationshipPairState(Keeper, Player, 12),
            });
            return save;
        }

        /// <summary>A v29 file holding <paramref name="fields"/>, through the load repair.</summary>
        static SaveData Migrated(string fields) =>
            SaveSerialization.FromJson("{\"SchemaVersion\":29," + fields + "}");

        private RelationshipTieDef Tie(string id, string a, string b, int strength)
        {
            var tie = ScriptableObject.CreateInstance<RelationshipTieDef>();
            tie.Id = id;
            tie.NpcA = a;
            tie.NpcB = b;
            tie.StartingStrength = strength;
            _made.Add(tie);
            return tie;
        }
    }
}
