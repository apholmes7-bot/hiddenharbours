using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// v31 -> v32: THE PLAYER'S POT STACKS (one bump for one list). Pins the obligations of a schema bump: a real v31
    /// file loads as v32 with no stack rows and nothing else in it moves; a v32 file round-trips byte for byte; the rows
    /// come back exactly; the load repair is asset-free and idempotent and never lets the rows hold more pots than he
    /// owns and has not set. Then the one tally: an older save and a purchase leave every pot in the locker, settable as
    /// before; a pot reaches a stack only by his own act ("Bring a pot out", capped by the licence); a pot in his arms at a
    /// save is written back on its stack; a set pot comes off his deck stack and a lobster pot brought back for good goes
    /// onto it, never counted twice, never into another save, and never a crab pot; a deck row is trimmed to its room once
    /// the deck is known.
    /// </summary>
    public class SaveMigrationV32Tests
    {
        const string Lobster = "trap.lobster";
        const string Crab = "trap.crab";
        const string Wharf = "spot.stp_wharf_player";
        const string Hull = "boat.cape_islander";
        const string Me = "player.local";
        const string Friend = "player.guest";

        /// <summary>A v31 file as the v31 build writes it: 12 lobster pots and the starter crab pot owned, two lobster
        /// pots set, a pallet moved and a shovel in his hand. No v32 key appears in it.</summary>
        const string V31File =
            "{\"SchemaVersion\":31,\"WorldSeed\":77,\"GameTimeSeconds\":4321.5,\"Money\":250,\"DayIndex\":3," +
            "\"OwnedBoats\":[\"boat.dory\"],\"ActiveHullId\":\"boat.dory\"," +
            "\"PotStock\":[{\"TrapDefId\":\"trap.lobster\",\"Count\":12},{\"TrapDefId\":\"trap.crab\",\"Count\":1}]," +
            "\"PlacedTraps\":[" +
                "{\"InstanceId\":\"trap.1\",\"TrapDefId\":\"trap.lobster\",\"PosX\":210.5,\"PosY\":-12.25,\"BaitId\":\"\",\"PlacementGameTimeSeconds\":4000.0,\"Region\":\"region.st_peters\"}," +
                "{\"InstanceId\":\"trap.2\",\"TrapDefId\":\"trap.lobster\",\"PosX\":214.0,\"PosY\":-13.5,\"BaitId\":\"\",\"PlacementGameTimeSeconds\":4010.0,\"Region\":\"region.st_peters\"}]," +
            "\"HeldItems\":[{\"PlayerKey\":\"player.local\",\"Hand\":1,\"KindId\":\"tool.shovel\"," +
                "\"InstanceId\":\"tool.st_peters.shovel\",\"Catch\":[],\"Litres\":0.0}]," +
            "\"Pallets\":[{\"PalletId\":\"pallet.st_peters.wharf_2\",\"KindId\":\"pallet.gma\",\"X\":3.0,\"Y\":6.5,\"Bearing\":0.0,\"Goods\":[]}]}";

        private ISaveService _previousSave;
        private PlayerPotStacksDef _def;
        private readonly List<IPotStackSpot> _spots = new List<IPotStackSpot>();

        [SetUp]
        public void SetUp() => _previousSave = GameServices.Save;

        [TearDown]
        public void TearDown()
        {
            PlayerPotStacks.End();
            foreach (IPotStackSpot s in _spots) PotStackSpots.Unregister(s);
            _spots.Clear();
            GameServices.Save = _previousSave;
            if (_def != null) UnityEngine.Object.DestroyImmediate(_def);
        }

        // ---- 1. an older save ---------------------------------------------------------------------------

        [Test]
        public void TheSchemaIncludesPotStacks()
        {
            Assert.GreaterOrEqual(SaveMigration.CurrentVersion, 32);
        }

        [Test]
        public void ARealV31File_LoadsAsV32_WithNoStackRows()
        {
            SaveData save = SaveSerialization.FromJson(V31File);
            Assert.AreEqual(SaveMigration.CurrentVersion, save.SchemaVersion);
            Assert.IsNotNull(save.PotStacks);
            Assert.AreEqual(0, save.PotStacks.Count, "the save step invents no stack: placing them is the stacks' job");
        }

        [Test]
        public void ARealV31File_KeepsEverythingItHeld()
        {
            SaveData save = SaveSerialization.FromJson(V31File);
            Assert.AreEqual(77, save.WorldSeed);
            Assert.AreEqual(250, save.Money);
            Assert.AreEqual(12, PotLocker.OwnedCount(save, Lobster), "the pots he owns are untouched");
            Assert.AreEqual(1, PotLocker.OwnedCount(save, Crab));
            Assert.AreEqual(2, PotLocker.DeployedCount(save, Lobster), "his set pots stay on the bottom");
            Assert.AreEqual(1, save.HeldItems.Count, "the shovel is still in his hand");
            Assert.AreEqual(1, save.Pallets.Count, "the pallet is still where he put it");
        }

        [Test]
        public void TheStep_MovesNothingElseInTheWholeFile()
        {
            SaveData save = SaveSerialization.FromJson(V31File);
            string asItStands = SaveSerialization.ToJson(save);
            save.SchemaVersion = 31;
            SaveMigration.Migrate(save);
            Assert.AreEqual(SaveMigration.CurrentVersion, save.SchemaVersion);
            Assert.AreEqual(asItStands, SaveSerialization.ToJson(save));
        }

        [Test]
        public void AVersionlessSave_WalksTheWholeChain()
        {
            SaveData save = SaveSerialization.FromJson("{\"SchemaVersion\":0,\"WorldSeed\":42,\"Money\":15}");
            Assert.AreEqual(SaveMigration.CurrentVersion, save.SchemaVersion);
            Assert.IsNotNull(save.Pallets, "the v31 step still ran");
            Assert.AreEqual(0, save.PotStacks.Count);
        }

        [Test]
        public void ANullList_IsRepairedAtCurrentVersion()
        {
            SaveData save = SaveMigration.Migrate(new SaveData { SchemaVersion = SaveMigration.CurrentVersion, PotStacks = null });
            Assert.IsNotNull(save.PotStacks);
        }

        [Test]
        public void ANewGame_IsCurrent_WithNoStackRows()
        {
            SaveData save = SaveMigration.NewGame();
            Assert.AreEqual(SaveMigration.CurrentVersion, save.SchemaVersion);
            Assert.AreEqual(0, save.PotStacks.Count);
        }

        [Test]
        public void AV31File_OnDisk_LoadsAsV32()
        {
            string dir = Path.Combine(Path.GetTempPath(), "save-v32-" + Guid.NewGuid().ToString("N"));
            string path = Path.Combine(dir, SaveStore.DefaultFileName);
            try
            {
                Directory.CreateDirectory(dir);
                File.WriteAllText(path, V31File);
                SaveData loaded = SaveStore.Read(path);
                Assert.IsNotNull(loaded);
                Assert.AreEqual(SaveMigration.CurrentVersion, loaded.SchemaVersion);
                Assert.AreEqual(0, loaded.PotStacks.Count);
                Assert.AreEqual(12, PotLocker.OwnedCount(loaded, Lobster));
                Assert.AreEqual(2, loaded.PlacedTraps.Count);
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }

        // ---- 2. a v32 save ------------------------------------------------------------------------------

        [Test]
        public void AV32Save_RoundTripsByteStable_AndTheRowsComeBackExactly()
        {
            string first = SaveSerialization.ToJson(WithStacks());
            string second = SaveSerialization.ToJson(SaveSerialization.FromJson(first));
            Assert.AreEqual(first, second);
            Assert.AreEqual(second, SaveSerialization.ToJson(SaveSerialization.FromJson(second)));
            SaveData loaded = SaveSerialization.FromJson(first);
            Assert.AreEqual(2, loaded.PotStacks.Count);
            Assert.AreEqual(Wharf, loaded.PotStacks[0].SpotId);
            Assert.AreEqual(Lobster, loaded.PotStacks[0].TrapDefId);
            Assert.AreEqual(7, loaded.PotStacks[0].Count);
            Assert.AreEqual(PlayerPotStacks.DeckSpotOf(null, Hull), loaded.PotStacks[1].SpotId);
            Assert.AreEqual(3, loaded.PotStacks[1].Count);
        }

        [Test]
        public void TheFullGameFile_AndTheDemoFile_ReadAndWriteTheSameFormat()
        {
            string dir = Path.Combine(Path.GetTempPath(), "save-v32-" + Guid.NewGuid().ToString("N"));
            try
            {
                SaveData save = WithStacks();
                string expected = SaveSerialization.ToJson(save);
                foreach (string path in new[] { Path.Combine(dir, SaveStore.DefaultFileName), Path.Combine(dir, "demo", SaveStore.DefaultFileName) })
                {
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

        // ---- 3. the load repair -------------------------------------------------------------------------

        [Test]
        public void Repair_DropsBadRows_MergesASpotsRepeat_AndNeverHoldsMoreThanHeOwnsUnset()
        {
            SaveData save = SaveSerialization.FromJson(V31File.Replace("\"SchemaVersion\":31", "\"SchemaVersion\":32").TrimEnd('}') +
                ",\"PotStacks\":[null,{\"SpotId\":\"\",\"TrapDefId\":\"trap.lobster\",\"Count\":2}," +
                "{\"SpotId\":\"a\",\"TrapDefId\":\"trap.lobster\",\"Count\":0}," +
                "{\"SpotId\":\"a\",\"TrapDefId\":\"trap.lobster\",\"Count\":4}," +
                "{\"SpotId\":\"a\",\"TrapDefId\":\"trap.crab\",\"Count\":1}," +
                "{\"SpotId\":\"a\",\"TrapDefId\":\"trap.lobster\",\"Count\":2}," +
                "{\"SpotId\":\"b\",\"TrapDefId\":\"trap.lobster\",\"Count\":9}]}");
            Assert.AreEqual(2, save.PotStacks.Count, "one row per spot");
            Assert.AreEqual("a", save.PotStacks[0].SpotId);
            Assert.AreEqual(6, save.PotStacks[0].Count, "the same trap's repeat merged, another trap's dropped");
            Assert.AreEqual("b", save.PotStacks[1].SpotId);
            Assert.AreEqual(4, save.PotStacks[1].Count, "12 owned less 2 set = 10 may stand on stacks: the last row gives way");
            string first = SaveSerialization.ToJson(save);
            SaveMigration.Migrate(save);
            Assert.AreEqual(first, SaveSerialization.ToJson(save), "idempotent");
        }

        [Test]
        public void Repair_LeavesWrittenRowsUntouched()
        {
            SaveData save = WithStacks();
            string written = SaveSerialization.ToJson(save);
            SaveMigration.Migrate(save);
            Assert.AreEqual(written, SaveSerialization.ToJson(save));
        }

        // ---- 4. one tally -------------------------------------------------------------------------------

        [Test]
        public void AnOlderSave_FirstLoad_KeepsEveryUnsetPotInTheLocker_SettableAsBefore()
        {
            SaveData save = Play(SaveSerialization.FromJson(V31File));
            Spot(Wharf, false, PlayerPotStacks.WharfCapacity(_def.WharfSpots[0]), new Vector2(205f, 4f));
            Assert.AreEqual(0, PlayerPotStacks.State.CountAt(Wharf), "nothing is stowed at a load");
            Assert.AreEqual(10, PlayerPotStacks.Unplaced(save, Lobster), "12 owned less 2 set, all in the locker");
            Assert.AreEqual(1, PlayerPotStacks.Unplaced(save, Crab));
            Assert.AreEqual(PotSetSource.Locker, PlayerPotStacks.SetSourceFor(save, Lobster, null, Me), "set from the locker, from any boat");
            PlayerPotStacks.WriteTo(save);
            Assert.AreEqual(0, save.PotStacks.Count, "the next save writes no stack he did not build");
            Play(SaveSerialization.FromJson(SaveSerialization.ToJson(save)));
            Assert.AreEqual(0, PlayerPotStacks.State.CountAt(Wharf), "nor does a reload stow anything");
        }

        [Test]
        public void ABoughtPot_StaysInTheLocker_AsBefore()
        {
            SaveData save = Play(SaveMigration.NewGame());
            Spot(Wharf, false, PlayerPotStacks.WharfCapacity(_def.WharfSpots[0]), new Vector2(205f, 4f));
            PotLocker.AddOwned(save, Lobster, 3);
            Assert.AreEqual(0, PlayerPotStacks.State.CountAt(Wharf), "a purchase stows nothing");
            Assert.AreEqual(3, PlayerPotStacks.Unplaced(save, Lobster));
            Assert.AreEqual(PotSetSource.Locker, PlayerPotStacks.SetSourceFor(save, Lobster, null, Me));
        }

        [Test]
        public void BringAPotOut_TakesOneLockerPotOntoHisWharfSpot_UntilTheLockerIsEmpty()
        {
            SaveData save = Play(SaveSerialization.FromJson(V31File));
            IPotStackSpot wharf = Spot(Wharf, false, PlayerPotStacks.WharfCapacity(_def.WharfSpots[0]), new Vector2(205f, 4f));
            BringOut(wharf, 10);
            Assert.AreEqual(10, PlayerPotStacks.State.CountAt(Wharf));
            Assert.AreEqual(0, PlayerPotStacks.Unplaced(save, Lobster));
            Assert.AreEqual(12, PotLocker.OwnedCount(save, Lobster), "owned is unchanged: one tally");
            Assert.AreEqual(PotStackRefusal.NoneInLocker, PlayerPotStacks.TryBringOut(save, wharf), "the locker is empty");
            Assert.AreEqual(10, PlayerPotStacks.State.CountAt(Wharf));
            PlayerPotStacks.WriteTo(save);
            Assert.AreEqual(10, save.PotStacks[0].Count, "and the next save keeps them there");
        }

        [Test]
        public void BringAPotOut_IsRefusedOnADeck_AndOnAnotherSave()
        {
            SaveData save = SaveSerialization.FromJson(V31File);
            save.ActiveHullId = Hull;
            Play(save);
            IPotStackSpot deck = Spot(PlayerPotStacks.DeckSpotOf(Hull), true, 8, new Vector2(212f, 1f));
            IPotStackSpot wharf = Spot(Wharf, false, 40, new Vector2(205f, 4f));
            Assert.AreEqual(PotStackRefusal.NoSpot, PlayerPotStacks.TryBringOut(save, deck), "only at his wharf spot");
            Assert.AreEqual(PotStackRefusal.NoSpot, PlayerPotStacks.TryBringOut(SaveMigration.NewGame(), wharf), "not the save he plays");
            Assert.AreEqual(0, PlayerPotStacks.State.StackedPots);
        }

        [Test]
        public void BringAPotOut_StopsAtTheLicenceCap_CountedOverEveryPotOutOfTheLocker()
        {
            SaveData save = SaveSerialization.FromJson(V31File);
            save.PotStock[0] = new PotStock(Lobster, 45);
            Play(save);
            Assert.AreEqual(40, PlayerPotStacks.LicenceCap, "tier 0");
            IPotStackSpot wharf = Spot(Wharf, false, 100, new Vector2(205f, 4f));
            BringOut(wharf, 38);   // 2 set + 38 stacked = 40 out of the locker
            Assert.AreEqual(PotStackRefusal.LicenceCap, PlayerPotStacks.TryBringOut(save, wharf));
            Assert.AreEqual(38, PlayerPotStacks.State.CountAt(Wharf));
            Assert.AreEqual(5, PlayerPotStacks.Unplaced(save, Lobster), "the rest stay his, in the locker");
        }

        /// <summary>A game saved with 64 pots on the Cape's deck, which holds 45 now: none is lost. The 19 over are in
        /// his locker, come out again at his wharf, or go over the side from there.</summary>
        [Test]
        public void AGameWithMorePotsAboardThanHerDeckHolds_KeepsThemAll_TheRestInTheLocker()
        {
            const int had = 64, holds = 45;
            string deckId = PlayerPotStacks.DeckSpotOf(Hull);
            SaveData save = SaveSerialization.FromJson(V31File);
            save.ActiveHullId = Hull;
            save.PlacedTraps.Clear();
            save.PotStock[0] = new PotStock(Lobster, had);
            save.PotStacks = new List<PotStackRecord> { new PotStackRecord(deckId, Lobster, had) };
            Play(save);
            _def.LicenceTier = 1;
            var told = new List<string>();
            void Hear(DevNotice n) => told.Add(n.Text);
            EventBus.Subscribe<DevNotice>(Hear);
            IPotStackSpot deck;
            try
            {
                deck = Spot(deckId, true, holds, new Vector2(212f, 1f));
                PotStackSpots.Register(deck);
                PlayerPotStacks.CapToLiveSpots();
            }
            finally { EventBus.Unsubscribe<DevNotice>(Hear); }
            CollectionAssert.AreEqual(new[] { "19 pots would not fit aboard. They are in your pot locker." }, told, "told once");
            Assert.AreEqual("1 pot would not fit aboard. It is in your pot locker.", PlayerPotStacks.NotAboardNotice(1));
            Assert.AreEqual(holds, PlayerPotStacks.State.CountAt(deckId), "as many as she holds");
            Assert.AreEqual(had - holds, PlayerPotStacks.Unplaced(save, Lobster), "the rest are in the locker");
            Assert.AreEqual(had, PotLocker.OwnedCount(save, Lobster), "and every one is still his");
            PlayerPotStacks.WriteTo(save);
            Assert.AreEqual(holds, save.PotStacks[0].Count, "the next save says the same");

            IPotStackSpot wharf = Spot(Wharf, false, 40, new Vector2(205f, 4f));
            BringOut(wharf, had - holds);
            Assert.AreEqual(0, PlayerPotStacks.Unplaced(save, Lobster), "all brought out at his wharf");
            Assert.AreEqual(had, PlayerPotStacks.State.StackedPots);
            for (int i = 0; i < holds; i++)
                Assert.IsTrue(PlayerPotStacks.State.RemoveDirect(deckId, Lobster), $"pot {i + 1} of her deck can always be taken");
            Assert.IsNotNull(deck);
        }

        [Test]
        public void APotInHisArms_AtASave_IsWrittenBackOnItsStack_AndStaysInHisArms()
        {
            SaveData save = Play(SaveSerialization.FromJson(V31File));
            IPotStackSpot wharf = Spot(Wharf, false, PlayerPotStacks.WharfCapacity(_def.WharfSpots[0]), new Vector2(205f, 4f));
            BringOut(wharf, 10);
            Assert.AreEqual(PotStackRefusal.None, PlayerPotStacks.TryTake(wharf, Me, out _));
            PlayerPotStacks.WriteTo(save);
            Assert.AreEqual(10, save.PotStacks[0].Count, "written back where it came from");
            Assert.AreEqual(1, PlayerPotStacks.State.Carried, "the live game still has it in his arms");
            Assert.AreEqual(9, PlayerPotStacks.State.CountAt(Wharf));
            SaveData loaded = Play(SaveSerialization.FromJson(SaveSerialization.ToJson(save)));
            Assert.AreEqual(10, PlayerPotStacks.State.CountAt(Wharf), "a load finds it on the stack");
            Assert.AreEqual(0, PlayerPotStacks.State.Carried);
            Assert.AreEqual(0, PlayerPotStacks.Unplaced(loaded, Lobster));
        }

        [Test]
        public void APotInHisArms_WhoseStackFilledUp_GoesOnTheNearestStackWithRoom_ElseIsLeftForTheLocker()
        {
            var s = new PotStacksState();
            s.Seed(new[] { new PotStackRecord("a", Lobster, 3), new PotStackRecord("far", Lobster, 1), new PotStackRecord("near", Lobster, 1) });
            Assert.AreEqual(PotStackRefusal.None, s.TryTake("a", Me, out _));
            s.AddDirect("a", Lobster, 1, 3);   // something else filled his source while he held the pot
            var dist = new Dictionary<string, float> { { "a", 0f }, { "far", 9f }, { "near", 2f } };
            List<PotStackRecord> rows = s.SaveRows(id => 3, (from, id) => dist[id]);
            Assert.AreEqual(3, rows[0].Count);
            Assert.AreEqual(1, rows[1].Count, "not the far one");
            Assert.AreEqual(2, rows[2].Count, "the nearest with room");
            List<PotStackRecord> none = s.SaveRows(id => id == "a" ? 3 : 1, (from, id) => dist[id]);
            int total = 0;
            foreach (PotStackRecord r in none) total += r.Count;
            Assert.AreEqual(5, total, "nowhere fits: left out of the rows, still owned, in the locker after a load");
        }

        [Test]
        public void ASetPot_ComesOffHisDeckStack_AndOneBroughtBackForGood_GoesOnIt_OneCountThroughout()
        {
            SaveData save = SaveSerialization.FromJson(V31File);
            save.ActiveHullId = Hull;
            Play(save);
            string deckId = PlayerPotStacks.DeckSpotOf(Hull);
            IPotStackSpot deck = Spot(deckId, true, 8, new Vector2(212f, 1f));
            IPotStackSpot wharf = Spot(Wharf, false, PlayerPotStacks.WharfCapacity(_def.WharfSpots[0]), new Vector2(205f, 4f));
            BringOut(wharf, 10);
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(PotStackRefusal.None, PlayerPotStacks.TryTake(wharf, Me, out _));
                Assert.AreEqual(PotStackRefusal.None, PlayerPotStacks.TryStack(deck, Me));
            }
            Assert.AreSame(deck, PlayerPotStacks.ActiveDeck(save));
            int aboard = 0;
            Func<string, int> counter = id => id == Lobster ? aboard : 0;
            PlayerPotStacks.AddAboardCounter(counter);

            PotSetSource from = PlayerPotStacks.SetSourceFor(save, Lobster, deck, Me);
            Assert.AreEqual(PotSetSource.DeckStack, from);
            save.PlacedTraps.Add(new PlacedTrapDto { InstanceId = "trap.3", TrapDefId = Lobster, Region = "region.st_peters" });
            PlayerPotStacks.TakeForSet(save, Lobster, deck, from, Me);
            Assert.AreEqual(2, PlayerPotStacks.State.CountAt(deckId), "off the deck stack");
            Assert.AreEqual(0, PlayerPotStacks.Unplaced(save, Lobster), "no pot made or lost");

            // Hauled: off the bottom and onto the deck as the worked pot (it weighs as that, not in the stack).
            save.PlacedTraps.RemoveAll(t => t.InstanceId == "trap.3");
            aboard = 1;
            Assert.AreEqual(0, PlayerPotStacks.Unplaced(save, Lobster));
            Assert.IsFalse(PlayerPotStacks.ReturnFromWork(save, Lobster, deck), "still the worked pot: nothing to put on the stack");
            Assert.AreEqual(2, PlayerPotStacks.State.CountAt(deckId), "the worked pot is not in the stack");
            // Brought back for good: it stops being the worked pot and goes onto the stack in the same breath.
            aboard = 0;
            Assert.IsTrue(PlayerPotStacks.ReturnFromWork(save, Lobster, deck));
            Assert.AreEqual(3, PlayerPotStacks.State.CountAt(deckId));
            Assert.AreEqual(0, PlayerPotStacks.Unplaced(save, Lobster), "one pot, one place");
            Assert.IsFalse(PlayerPotStacks.ReturnFromWork(save, Lobster, deck), "a second return would make a pot: refused");
            Assert.AreEqual(3, PlayerPotStacks.State.CountAt(deckId));
        }

        [Test]
        public void ACrabPotHauledForGood_GoesToTheLocker_NeverOntoTheLobsterDeckStack()
        {
            SaveData save = SaveSerialization.FromJson(V31File);
            save.ActiveHullId = Hull;
            Play(save);
            IPotStackSpot deck = Spot(PlayerPotStacks.DeckSpotOf(Hull), true, 8, new Vector2(212f, 1f));
            Assert.AreEqual(1, PlayerPotStacks.Unplaced(save, Crab), "the crab pot, just hauled, is in the locker");
            Assert.IsFalse(PlayerPotStacks.ReturnFromWork(save, Crab, deck), "only the stack's own trap goes onto it");
            Assert.AreEqual(0, PlayerPotStacks.State.CountAt(deck.SpotId));
            Assert.AreEqual(1, PlayerPotStacks.Unplaced(save, Crab), "still his, in the locker");
        }

        [Test]
        public void AReturnIntoAnotherSave_IsRefused()
        {
            SaveData save = SaveSerialization.FromJson(V31File);
            save.ActiveHullId = Hull;
            Play(save);
            IPotStackSpot deck = Spot(PlayerPotStacks.DeckSpotOf(Hull), true, 8, new Vector2(212f, 1f));
            SaveData earlier = SaveSerialization.FromJson(V31File);
            Assert.IsFalse(PlayerPotStacks.ReturnFromWork(earlier, Lobster, deck), "a previous session's pot is not this save's");
            Assert.AreEqual(0, PlayerPotStacks.State.CountAt(deck.SpotId));
        }

        [Test]
        public void APotOnHisWharfStack_CannotBeSetFromTheBoat()
        {
            SaveData save = Play(SaveSerialization.FromJson(V31File));
            IPotStackSpot wharf = Spot(Wharf, false, 40, new Vector2(205f, 4f));
            BringOut(wharf, 10);
            Assert.AreEqual(PotSetSource.None, PlayerPotStacks.SetSourceFor(save, Lobster, null, Me),
                "all ten stand ashore: he must carry one aboard or stack them on his deck first");
            PlayerPotStacks.TryTake(wharf, Me, out _);
            Assert.AreEqual(PotSetSource.Carried, PlayerPotStacks.SetSourceFor(save, Lobster, null, Me), "one carried aboard can go over");
            PlayerPotStacks.TakeForSet(save, Lobster, null, PotSetSource.Carried, Me);
            Assert.AreEqual(0, PlayerPotStacks.State.Carried, "out of his arms");
        }

        [Test]
        public void TwoCarriers_EachSetOnlyFromTheirOwnArms()
        {
            SaveData save = Play(SaveSerialization.FromJson(V31File));
            IPotStackSpot wharf = Spot(Wharf, false, 40, new Vector2(205f, 4f));
            BringOut(wharf, 10);
            Assert.AreEqual(PotStackRefusal.None, PlayerPotStacks.TryTake(wharf, Me, out _));
            Assert.AreEqual(PotSetSource.Carried, PlayerPotStacks.SetSourceFor(save, Lobster, null, Me));
            Assert.AreEqual(PotSetSource.None, PlayerPotStacks.SetSourceFor(save, Lobster, null, Friend),
                "his pot is not hers to set, and none is left in the locker");
            Assert.AreEqual(PotSetSource.None, PlayerPotStacks.SetSourceFor(save, Lobster, null, ""),
                "an empty key is nobody's arms");
            Assert.AreEqual(PotStackRefusal.None, PlayerPotStacks.TryTake(wharf, Friend, out _));
            PlayerPotStacks.TakeForSet(save, Lobster, null, PotSetSource.Carried, Friend);
            Assert.AreEqual(1, PlayerPotStacks.State.CarriedBy(Me).Count, "her set leaves his arms alone");
            Assert.AreEqual(0, PlayerPotStacks.State.CarriedBy(Friend).Count);
        }

        [Test]
        public void TwoPlayers_EachCarryTheirOwnPot_AndASaveWritesBothBack()
        {
            SaveData save = Play(SaveSerialization.FromJson(V31File));
            IPotStackSpot wharf = Spot(Wharf, false, 40, new Vector2(205f, 4f));
            BringOut(wharf, 10);
            Assert.AreEqual(PotStackRefusal.None, PlayerPotStacks.TryTake(wharf, Me, out _));
            Assert.AreEqual(PotStackRefusal.None, PlayerPotStacks.TryTake(wharf, Friend, out _));
            Assert.AreEqual(1, PlayerPotStacks.State.CarriedBy(Me).Count, "his pot is his");
            Assert.AreEqual(1, PlayerPotStacks.State.CarriedBy(Friend).Count, "and hers is hers");
            Assert.AreEqual(0, PlayerPotStacks.Unplaced(save, Lobster), "both are counted: no pot made or lost");
            PlayerPotStacks.WriteTo(save);
            Assert.AreEqual(10, save.PotStacks[0].Count, "both written back on the stack");
            Assert.AreEqual(PotStackRefusal.None, PlayerPotStacks.TryStack(wharf, Friend));
            Assert.AreEqual(1, PlayerPotStacks.State.CarriedBy(Me).Count, "her stacking leaves his arms alone");
            Assert.AreEqual(PotStackRefusal.NothingCarried, PlayerPotStacks.TryStack(wharf, Friend), "she has nothing left to stack");
        }

        [Test]
        public void TwoDecksWorkedAtOnce_BothCount()
        {
            SaveData save = Play(SaveSerialization.FromJson(V31File));
            Func<string, int> one = id => id == Lobster ? 1 : 0, other = id => id == Lobster ? 1 : 0;
            PlayerPotStacks.AddAboardCounter(one);
            PlayerPotStacks.AddAboardCounter(other);
            PlayerPotStacks.AddAboardCounter(one);
            Assert.AreEqual(2, PlayerPotStacks.AboardOf(Lobster), "summed, not the last one registered; one source counted once");
            Assert.AreEqual(8, PlayerPotStacks.Unplaced(save, Lobster));
            PlayerPotStacks.RemoveAboardCounter(one);
            Assert.AreEqual(1, PlayerPotStacks.AboardOf(Lobster));
        }

        // ---- 5. a deck's room ---------------------------------------------------------------------------

        [Test]
        public void ADeckRow_IsTrimmedToTheDeckOnceKnown_TheRestStaysInTheLocker()
        {
            SaveData save = SaveSerialization.FromJson(V31File);
            save.PotStacks.Add(new PotStackRecord(PlayerPotStacks.DeckSpotOf(Hull), Lobster, 10));
            Play(save);
            Assert.AreEqual(10, PlayerPotStacks.State.CountAt(PlayerPotStacks.DeckSpotOf(Hull)), "a deck not live keeps its row");
            Assert.AreEqual(10, PlayerPotStacks.CapacityOf(PlayerPotStacks.DeckSpotOf(Hull)), "and is never written above what was read");
            Spot(PlayerPotStacks.DeckSpotOf(Hull), true, 8, new Vector2(212f, 1f));
            Assert.AreEqual(8, PlayerPotStacks.State.CountAt(PlayerPotStacks.DeckSpotOf(Hull)), "the deck holds 8");
            Assert.AreEqual(2, PlayerPotStacks.Unplaced(save, Lobster), "the overflow is in the locker, not lost");
            PlayerPotStacks.WriteTo(save);
            Assert.AreEqual(8, save.PotStacks[0].Count);
        }

        [Test]
        public void Repair_TrimsARowToAKnownRoom_AndLeavesAnUnknownSpotAlone()
        {
            SaveData save = SaveSerialization.FromJson(V31File);
            save.PotStacks.Add(new PotStackRecord("deck.known", Lobster, 6));
            save.PotStacks.Add(new PotStackRecord("deck.unknown", Lobster, 4));
            PotStackRows.Heal(save, id => id == "deck.known" ? 5 : -1);
            Assert.AreEqual(5, save.PotStacks[0].Count);
            Assert.AreEqual(4, save.PotStacks[1].Count);
        }

        [Test]
        public void ABindCapsAtLiveSpots_WithoutStowing()
        {
            SaveData save = SaveSerialization.FromJson(V31File);
            save.PotStacks.Add(new PotStackRecord(Wharf, Lobster, 6));
            Spot(Wharf, false, 4, new Vector2(205f, 4f));
            Play(save);
            Assert.AreEqual(4, PlayerPotStacks.State.CountAt(Wharf), "a live spot's room is known at the bind");
            Assert.AreEqual(4, PlayerPotStacks.State.StackedPots, "and nothing else was stowed");
        }
        // ---- helpers ------------------------------------------------------------------------------------

        /// <summary>A v32 game: seven pots on his wharf spot and three on his boat's deck, as the stacks write them.</summary>
        static SaveData WithStacks()
        {
            SaveData save = SaveSerialization.FromJson(V31File);
            save.PotStacks.Add(new PotStackRecord(Wharf, Lobster, 7));
            save.PotStacks.Add(new PotStackRecord(PlayerPotStacks.DeckSpotOf(null, Hull), Lobster, 3));
            return save;
        }

        /// <summary>Play <paramref name="save"/>: it becomes the current game and the stacks bind to it.</summary>
        private SaveData Play(SaveData save)
        {
            if (_def == null)
            {
                _def = ScriptableObject.CreateInstance<PlayerPotStacksDef>();
                _def.TrapDefId = Lobster;
                _def.WharfSpots = new[]
                {
                    new WharfPotStackSpotEntry
                    {
                        SpotId = Wharf, SceneName = "StPeters", Corner = new Vector2(200f, 4f), RowRunsToward = Vector2.left,
                        RowsStepToward = Vector2.up, StacksPerRow = 8, Rows = 1, ReachMeters = 2.5f,
                    },
                };
            }
            GameServices.Save = new FakeSave(save);
            PlayerPotStacks.ShoreTiers = 5;   // the shore pot's tiers, as the runtime sets them from the pot data
            PlayerPotStacks.Begin(_def);
            return save;
        }

        private void BringOut(IPotStackSpot spot, int count)
        {
            for (int i = 0; i < count; i++)
                Assert.AreEqual(PotStackRefusal.None, PlayerPotStacks.TryBringOut(GameServices.Save.Current, spot), $"pot {i + 1}");
        }

        private IPotStackSpot Spot(string id, bool deck, int capacity, Vector2 at)
        {
            var s = new FakeSpot(id, deck, capacity, at);
            PotStackSpots.Register(s);
            _spots.Add(s);
            return s;
        }

        private sealed class FakeSave : ISaveService
        {
            public FakeSave(SaveData data) { Current = data; }
            public SaveData Current { get; }
            public bool GetFlag(string key) => false;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        private sealed class FakeSpot : IPotStackSpot
        {
            public FakeSpot(string id, bool deck, int capacity, Vector2 at) { SpotId = id; IsDeck = deck; Capacity = capacity; WorldPosition = at; }
            public string SpotId { get; }
            public bool IsDeck { get; }
            public int Capacity { get; }
            public Vector2 WorldPosition { get; }
            public float ReachMeters => 3f;
            public bool IsLive => true;
        }
    }
}
