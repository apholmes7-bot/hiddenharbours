using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.OwnLot;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>Save v37 (ADR 0073): a ground the player lays out, and everything on it, counted before and after.</summary>
    public class LotSaveTests
    {
        private const string Ground = "lotplace.st_peters_camper";

        private sealed class Purse : ILotPurse
        {
            public int Coins { get; set; } = 500;
            public void Earn(int coins) => Coins += coins;
            public void Spend(int coins) => Coins -= coins;
        }

        private static OwnLotDef Camper => Resources.LoadAll<LotPlaceDef>(LotPlaceDef.ResourcesFolder).First(p => p.Id == Ground).Lot;
        private static bool EveryThirdNight(int night) => night % 3 == 0;
        private static long At(int day, float hour) => day * LotNight.Day + (long)(hour * LotNight.Hour);

        private static SaveData ThroughTheFile(SaveData save) => SaveSerialization.FromJson(SaveSerialization.ToJson(save));

        private static SaveData Saved(Lot lot, IEnumerable<LotLoad> lying = null, SaveData into = null)
        {
            into ??= SaveMigration.NewGame();
            var things = new List<PlacedThingDto>();
            PlacedGroundRows.Put(into, lot.Write(Ground, things, lying), things);
            return into;
        }

        private static Lot Loaded(SaveData save, ILotPurse purse = null)
            => Lot.Read(Camper, PlacedGroundRows.Find(save, Ground), PlacedGroundRows.Things(save, Ground), purse ?? new Purse(), EveryThirdNight);

        private static string Text(SaveData save)
            => string.Join("\n", save.PlacedGrounds.Select(JsonUtility.ToJson).Concat(save.PlacedThings.Select(JsonUtility.ToJson)));

        // Every kind of goods, wherever it is: in things, on racks, in his arms, lying about.
        private static Dictionary<LotGoods, int> Count(Lot lot, IEnumerable<LotLoad> lying)
        {
            var all = Enum.GetValues(typeof(LotGoods)).Cast<LotGoods>().ToDictionary(g => g, g => 0);
            for (int i = 0; i < lot.ThingCount; i++)
            {
                LotThing thing = lot.ThingAt(i);
                foreach (LotGoods goods in all.Keys.ToArray()) if (goods != LotGoods.None) all[goods] += thing.Count(goods);
                all[LotGoods.SaltedFish] += thing.HungCount;
            }
            foreach (LotLoad it in lying) all[it.Goods] += it.Count;
            all[lot.Carrying] += lot.CarryCount;
            all[LotGoods.None] = 0;
            return all;
        }

        // On the first square where it may stand.
        private static LotThing SetDown(Lot lot, string id)
        {
            LotPieceDef def = lot.Def.ToSetDown.First(d => d.Id == id);
            LotThing thing = null;
            LotAct no = LotAct.None;
            for (int i = lot.Def.Cols * lot.Def.Rows - 1; i >= 0 && thing == null; i--)
                no = lot.SetDown(def, new FloorCell(i % lot.Def.Cols, i / lot.Def.Cols), Facing.Right, out thing);
            Assert.IsNotNull(thing, id + ": " + no);
            return thing;
        }

        // At a wild thing until it is as it should be, with fresh arms whenever they are done.
        private static void WorkAt(Lot lot, LotThing thing, Func<bool> until)
        {
            for (int i = 0; i < 100 && !until(); i++)
            {
                if (lot.StrokesLeft == 0) typeof(Lot).GetProperty(nameof(Lot.StrokesLeft)).SetValue(lot, lot.Def.StrokesADay);
                lot.Do(thing, false);
            }
            Assert.IsTrue(until(), thing.Def.Id);
        }

        // Some days of work, with something of everything left about.
        private static Lot Busy(ILotPurse purse, out List<LotLoad> lying)
        {
            var lot = new Lot(Camper, purse, EveryThirdNight);
            lying = new List<LotLoad>();
            lot.RunTo(At(3, 9f));
            for (int row = 3; row < lot.Def.Rows; row++)
                for (int col = 4; col < 10; col++) lot.Grass.Mow(new FloorCell(col, row), lot.Day);
            // The stump and the stones come out, half of the alder too.
            LotThing stump = Wild(lot, "lotpiece.stump");
            WorkAt(lot, stump, () => lot.Carrying != LotGoods.None);
            lying.Add(new LotLoad(lot.Carrying, lot.CarryCount, lot.CarriedDef, 5.5f, 8.25f));
            lot.LayDown();
            LotThing alder = Wild(lot, "lotpiece.alder");
            WorkAt(lot, alder, () => alder.Step != LotStep.Whole);
            for (int row = 3; row < lot.Def.Rows; row++)
                for (int col = 4; col < 10; col++) if (col != 4 || row != 8) lot.Grass.Gather(new FloorCell(col, row));
            lying.Add(new LotLoad(LotGoods.Hay, 5, null, 4.4f, 7.75f));

            LotGive(lot, 40);
            LotThing salt = SetDown(lot, "lotpiece.salt_barrel"), rack = SetDown(lot, "lotpiece.drying_rack"), bed = SetDown(lot, "lotpiece.raised_bed");
            LotThing block = SetDown(lot, "lotpiece.chop_block");
            for (int i = 0; i < 5; i++) Assert.IsTrue(lot.PutOne(salt, LotGoods.RawFish));
            for (int i = 0; i < 3; i++) lot.Do(salt, false);
            lot.TakeUp(LotGoods.SaltedFish, 3, null);
            salt.Held[(int)LotGoods.SaltedFish] -= 3;
            for (int i = 0; i < 3 && lot.Carrying != LotGoods.None; i++) lot.Do(rack, false);
            Assert.AreEqual(3, rack.HungCount);
            lot.Do(bed, false);
            lot.Do(bed, false);
            block.Held[(int)LotGoods.Brushwood] = 2;
            lot.Do(block, false);
            lot.RunTo(At(4, 11f));
            LotGive(lot, 40);
            SetDown(lot, "lotpiece.hen_house");
            LotThing gate = SetDown(lot, "lotpiece.gate");
            lot.Do(gate, false);
            lot.Do(salt, false);
            lot.RunTo(At(6, 15f));
            lot.TakeUp(LotGoods.Firewood, 2, null);
            return lot;
        }

        private static LotThing Wild(Lot lot, string id) => Enumerable.Range(0, lot.ThingCount).Select(lot.ThingAt).First(t => t.Def.Id == id);

        private static void LotGive(Lot lot, int boards) => typeof(Lot).GetProperty(nameof(Lot.Boards)).SetValue(lot, boards);

        [Test]
        public void WrittenReadAndWrittenAgain_ItIsTheSameText()
        {
            Lot lot = Busy(new Purse(), out List<LotLoad> lying);
            string first = Text(ThroughTheFile(Saved(lot, lying)));
            Lot read = Loaded(ThroughTheFile(Saved(lot, lying)));
            Assert.AreEqual(first, Text(ThroughTheFile(Saved(read, read.ReadLoads))));
            StringAssert.Contains("\"open\"", first);
            StringAssert.Contains("lotpiece.stump", first);
            Assert.Less(first.Length, 16000, "the whole lot stays small: " + first.Length);
            Debug.Log("[lot save] a busy lot takes " + first.Length + " letters");
        }

        [Test]
        public void EveryKindOfGoods_IsThereAsOftenAsBefore()
        {
            Lot lot = Busy(new Purse(), out List<LotLoad> lying);
            LotThing heap = Wild(lot, "lotpiece.heap_corner");
            foreach (LotGoods goods in Enum.GetValues(typeof(LotGoods))) if (goods != LotGoods.None) heap.Held[(int)goods] += (int)goods;
            Dictionary<LotGoods, int> before = Count(lot, lying);
            Assert.IsTrue(before.Where(b => b.Key != LotGoods.None).All(b => b.Value > 0), "something of everything");
            Lot read = Loaded(ThroughTheFile(Saved(lot, lying)));
            CollectionAssert.AreEquivalent(before, Count(read, read.ReadLoads));
            Assert.AreEqual(lot.Boards, read.Boards);
            Assert.AreEqual(lot.StrokesLeft, read.StrokesLeft);
            Assert.AreEqual(LotGoods.Firewood, read.Carrying, "the load in his arms");
            Assert.AreEqual(2, read.CarryCount);
            // And once more on top of the first: nothing is left behind and read twice.
            SaveData twice = ThroughTheFile(Saved(read, read.ReadLoads, Saved(lot, lying)));
            Lot again = Loaded(twice);
            CollectionAssert.AreEquivalent(before, Count(again, again.ReadLoads));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(30)]
        public void DaysAway_GoTheSameWayWithALoadAndWithout(int days)
        {
            Lot lot = Busy(new Purse(), out List<LotLoad> lying);
            Lot read = Loaded(ThroughTheFile(Saved(lot, lying)));
            long then = At(6 + days, 16f);
            lot.RunTo(then);
            read.RunTo(then);
            Assert.AreEqual(lot.Now, read.Now);
            LotThing a = lot.First(LotKind.DryRack), b = read.First(LotKind.DryRack);
            Assert.AreEqual(a.HungCount, b.HungCount);
            for (int i = 0; i < a.HungCount; i++) Assert.AreEqual(lot.DrynessAt(a, i), read.DrynessAt(b, i), "how dry");
            Assert.AreEqual(lot.GrownNights(lot.First(LotKind.GardenBed)), read.GrownNights(read.First(LotKind.GardenBed)), "how far grown");
            Assert.AreEqual(lot.Eggs(lot.First(LotKind.HenPen)), read.Eggs(read.First(LotKind.HenPen)), "how many eggs");
            Assert.AreEqual(Text(ThroughTheFile(Saved(lot, lying))), Text(ThroughTheFile(Saved(read, read.ReadLoads))));
            for (int i = 0; i < lot.Def.Cols * lot.Def.Rows; i++)
            {
                var cell = new FloorCell(i % lot.Def.Cols, i / lot.Def.Cols);
                Assert.AreEqual(lot.Grass.Number(cell, lot.Day), read.Grass.Number(cell, read.Day), "the grass at " + cell);
                Assert.AreEqual(lot.Floor.On(cell)?.Spec.Id, read.Floor.On(cell)?.Spec.Id, "what stands at " + cell);
            }
        }

        [Test]
        public void EveryPiece_StandsAsItStood()
        {
            OwnLotDef def = Camper;
            foreach (LotPieceDef piece in def.ToSetDown.Concat(def.NotOnTheList))
                foreach (Facing facing in Enum.GetValues(typeof(Facing)))
                {
                    var lot = new Lot(def, new Purse(), EveryThirdNight);
                    LotGive(lot, 40);
                    lot.RunTo(At(0, 8f));
                    for (int i = 0; i < def.Cols * def.Rows; i++) { var cell = new FloorCell(i % def.Cols, i / def.Cols); lot.Grass.Mow(cell, lot.Day); lot.Grass.Gather(cell); }
                    LotThing thing = null;
                    for (int i = 0; i < def.Cols * def.Rows && thing == null; i++) lot.SetDown(piece, new FloorCell(i % def.Cols, i / def.Cols), facing, out thing);
                    Assert.IsNotNull(thing, piece.Id + " " + facing);
                    Lot read = Loaded(ThroughTheFile(Saved(lot)));
                    LotThing same = Enumerable.Range(0, read.ThingCount).Select(read.ThingAt).Single(t => t.Def == piece);
                    Assert.AreEqual(thing.Piece.At, same.Piece.At, piece.Id);
                    Assert.AreEqual(facing, same.Piece.Facing, piece.Id);
                    Assert.AreEqual(lot.Boards, read.Boards, piece.Id);
                    Assert.AreEqual(lot.ThingCount, read.ThingCount, piece.Id);
                }
        }

        [Test]
        public void WhatThisBuildDoesNotKnow_IsWrittenBackAsItCame()
        {
            SaveData save = Saved(Busy(new Purse(), out List<LotLoad> lying), lying);
            save.PlacedGrounds[0].Numbers.Add(new NamedCountDto("bees", 7));
            save.PlacedGrounds[0].Words.Add(new NamedWordDto("sign", "Honey"));
            save.PlacedGrounds[0].Loads.Add(new PlacedLoadDto { Goods = "honey", Count = 3, Across = 2f, Down = 7f });
            save.PlacedGrounds[0].Patches.Add(new PlacedPatchDto { Kind = "lotpiece.hive", Col = 2, Row = 7 });
            save.PlacedThings.Add(new PlacedThingDto { Ground = Ground, Kind = "lotpiece.hive", Col = 7, Row = 7, Goods = { new NamedCountDto("honey", 2) } });
            PlacedThingDto salt = save.PlacedThings.First(t => t.Kind == "lotpiece.salt_barrel");
            salt.Goods.Add(new NamedCountDto("honey", 4));
            salt.Numbers.Add(new NamedCountDto("wax", 5));
            salt.Words.Add(new NamedWordDto("label", "old"));
            PlacedGroundRows.Put(save, new PlacedGroundDto { Ground = "room.somewhere_else" }, new[] { new PlacedThingDto { Kind = "table.round", Col = 1, Level = 2 } });
            string before = Text(ThroughTheFile(save));
            save = ThroughTheFile(save);
            Lot read = Loaded(save);
            SaveData back = ThroughTheFile(Saved(read, read.ReadLoads, save));
            foreach (string once in new[] { "\"bees\",\"Value\":7", "\"sign\"", "lotpiece.hive", "\"honey\",\"Value\":4", "\"wax\"", "\"label\"", "room.somewhere_else", "table.round" })
                Assert.AreEqual(Times(before, once), Times(Text(back), once), once);
            Assert.AreEqual(Times(before, "honey"), Times(Text(back), "honey"));
        }

        private static int Times(string text, string what) => text.Split(new[] { what }, StringSplitOptions.None).Length - 1;

        [Test]
        public void AThingWithNoRoomAnyMore_GivesBackWhatItCostAndHeld()
        {
            var purse = new Purse();
            Lot lot = Busy(purse, out List<LotLoad> lying);
            SaveData save = Saved(lot, lying);
            PlacedThingDto bed = save.PlacedThings.First(t => t.Kind == "lotpiece.raised_bed"), rack = save.PlacedThings.First(t => t.Kind == "lotpiece.drying_rack");
            bed.Col = rack.Col = 3; bed.Row = rack.Row = 0;   // under the camper
            int coins = purse.Coins;
            Dictionary<LotGoods, int> before = Count(lot, lying);
            Lot read = Loaded(ThroughTheFile(save), purse);
            Assert.AreEqual(2, read.HadNoRoom.Count);
            Assert.AreEqual(lot.Boards + read.HadNoRoom.Sum(d => d.CostBoards), read.Boards);
            Assert.AreEqual(coins + read.HadNoRoom.Sum(d => d.CostCoins), purse.Coins);
            Dictionary<LotGoods, int> after = Count(read, read.ReadLoads);
            Assert.AreEqual(3, after[LotGoods.DriedFish], "hung on the third morning, they are dry by the sixth");
            after[LotGoods.SaltedFish] += 3; after[LotGoods.DriedFish] -= 3;
            CollectionAssert.AreEquivalent(before, after, "and no fish is lost");
        }

        [Test]
        public void WhatGrewOrWasLaidInIt_ComesBackToo_AndWhatIsNotKnownStays_AndNothingTwice()
        {
            var purse = new Purse();
            Lot lot = Busy(purse, out List<LotLoad> lying);
            LotThing bed = lot.First(LotKind.GardenBed), nest = lot.First(LotKind.HenPen);
            SaveData save = Saved(lot, lying);
            PlacedThingDto Row(string kind) => save.PlacedThings.First(t => t.Kind == kind);
            foreach (string kind in new[] { "lotpiece.raised_bed", "lotpiece.hen_house", "lotpiece.alder" }) { Row(kind).Col = 3; Row(kind).Row = 0; }
            Row("lotpiece.alder").Goods.Add(new NamedCountDto("eggs", 2));
            Row("lotpiece.raised_bed").Goods.Add(new NamedCountDto("honey", 4));
            Row("lotpiece.raised_bed").Numbers.Add(new NamedCountDto("bees", 9));
            Row("lotpiece.raised_bed").Words.Add(new NamedWordDto("colour", "blue"));
            save = ThroughTheFile(save);
            long later = At(20, 9f);
            Lot Load(SaveData from) => Lot.Read(Camper, PlacedGroundRows.Find(from, Ground), PlacedGroundRows.Things(from, Ground), purse, EveryThirdNight, later);

            lot.RunTo(later);
            Assert.IsTrue(lot.IsRipe(bed));
            int eggs = lot.Eggs(nest);
            Assert.Greater(eggs, 0);
            int coins = purse.Coins;
            Lot read = Load(save);
            Assert.AreEqual(3, read.HadNoRoom.Count);
            Assert.AreEqual(lot.Def.BunchesABed, read.ReadLoads.Where(l => l.Goods == bed.Crop).Sum(l => l.Count), "the ripe bed");
            Assert.AreEqual(eggs + 2, read.ReadLoads.Where(l => l.Goods == LotGoods.Egg).Sum(l => l.Count), "the eggs of the nest, and the two in the alder");
            LotPieceDef alder = Camper.FindPiece("lotpiece.alder");
            Assert.AreEqual(alder.CarriedCount, read.ReadLoads.Where(l => l.From == alder).Sum(l => l.Count), "the alder itself");
            int boards = read.Boards, paid = purse.Coins;
            Assert.AreEqual(coins + bed.Def.CostCoins + nest.Def.CostCoins, paid);

            SaveData next = ThroughTheFile(Saved(read, read.ReadLoads, save));
            string text = Text(next);
            StringAssert.Contains("\"honey\",\"Value\":4", text);
            StringAssert.Contains("\"bees\",\"Value\":9", text);
            StringAssert.Contains("\"blue\"", text);
            Lot again = Load(next);
            Assert.IsEmpty(again.HadNoRoom, "given back once");
            Assert.AreEqual(boards, again.Boards);
            Assert.AreEqual(paid, purse.Coins);
            Assert.AreEqual(text, Text(ThroughTheFile(Saved(again, again.ReadLoads, next))));
        }

        [Test]
        public void ALoadKeepsItsColourAndWhatIsInIt_LyingOrInHisArms()
        {
            SaveData save = Saved(new Lot(Camper, new Purse(), EveryThirdNight));
            PlacedLoadDto Chest(bool held, string id) => new PlacedLoadDto { Goods = "barrel", Count = 1, Held = held, Id = id, Level = held ? 0 : 1, Across = held ? 0f : 5.5f, Down = held ? 0f : 7.5f,
                Inside = { new NamedCountDto("eggs", 3), new NamedCountDto("honey", 1) }, Numbers = { new NamedCountDto("open", 1) }, Words = { new NamedWordDto("colour", "blue") } };
            save.PlacedGrounds[0].Loads.Add(Chest(true, "4"));
            save.PlacedGrounds[0].Loads.Add(Chest(false, "7"));
            save = ThroughTheFile(save);
            string before = Text(save);
            Lot read = Loaded(save);
            Assert.AreEqual(LotGoods.Barrel, read.Carrying);
            Assert.AreEqual(before, Text(ThroughTheFile(Saved(read, read.ReadLoads))));
            Assert.AreEqual(7, PlacedGroundRows.Find(save, Ground).LastId, "a number in use is not given again");

            // Set down and another taken up: each keeps its own.
            LotLoad lay = read.ReadLoads.Single(), held = new LotLoad(read.Carrying, read.CarryCount, read.CarriedDef, 3f, 8f, Loads(read).Single(l => l.Held));
            read.LayDown();
            read.TakeUp(lay.Goods, lay.Count, lay.From, lay.Row);
            SaveData swapped = ThroughTheFile(Saved(read, new[] { held }));
            Assert.AreEqual("7", swapped.PlacedGrounds[0].Loads.Single(l => l.Held).Id);
            Assert.AreEqual("4", swapped.PlacedGrounds[0].Loads.Single(l => !l.Held).Id);
            read.LayDown();
            read.TakeUp(LotGoods.Hay, 2, null);
            Assert.IsEmpty(Loads(read).Single().Words, "the next load has nothing of the one before");
        }

        private static List<PlacedLoadDto> Loads(Lot lot) => lot.Write(Ground, new List<PlacedThingDto>()).Loads;

        [Test]
        public void TwoPicturesOnTwoWallsOfOneSquare_BothStay_AndNoNumberIsGivenTwice()
        {
            SaveData save = SaveMigration.NewGame();
            var room = new PlacedGroundDto { Ground = "room.test", LaidOut = true };
            PlacedThingDto Picture(int facing, string id) => new PlacedThingDto { Kind = "picture.sea", Col = 1, Row = 1, Facing = facing, Id = id };
            string a = PlacedGroundRows.NewId(room), b = PlacedGroundRows.NewId(room);
            PlacedGroundRows.Put(save, room, new[] { Picture(0, ""), Picture(1, ""), Picture(2, a), Picture(2, b), Picture(2, b) });
            save = ThroughTheFile(save);
            Assert.AreEqual(4, PlacedGroundRows.Things(save, "room.test").Count, "only the one written twice goes");
            room = PlacedGroundRows.Find(save, "room.test");
            PlacedGroundRows.Put(save, room, new PlacedThingDto[0]);   // both taken away
            room = PlacedGroundRows.Find(ThroughTheFile(save), "room.test");
            CollectionAssert.DoesNotContain(new[] { a, b }, PlacedGroundRows.NewId(room));
        }

        [Test]
        public void AGroundThatIsOnlyBought_IsStillAsItWasFound()
        {
            SaveData save = SaveMigration.NewGame();
            PlacedGroundRows.Put(save, new PlacedGroundDto { Ground = Ground, Numbers = { new NamedCountDto("bought", 1), new NamedCountDto("price_paid", 2400) } }, null);
            Lot read = Loaded(ThroughTheFile(save)), fresh = new Lot(Camper, new Purse(), EveryThirdNight);
            Assert.AreEqual(fresh.Fingerprint(), read.Fingerprint());
            Assert.AreEqual(fresh.ThingCount, read.ThingCount);
            Assert.AreEqual(fresh.Boards, read.Boards);
            SaveData later = ThroughTheFile(Saved(read, null, save));
            PlacedGroundDto line = PlacedGroundRows.Find(later, Ground);
            Assert.IsTrue(line.LaidOut);
            Assert.AreEqual(2400, line.Numbers.Single(n => n.Name == "price_paid").Value);
            Assert.AreEqual(1, line.Numbers.Count(n => n.Name == "bought"));
            Assert.AreEqual(fresh.ThingCount, Loaded(later).ThingCount);
        }

        // They are in players' files. A new one may come; none of these may change or go.
        [Test]
        public void TheIdsOfThePiecesAtStPeters_AreNeverChanged()
        {
            string[] ids =
            {
                "lotpiece.st_peters_camper", "lotpiece.st_peters_camper_lamp", "lotpiece.heap_corner", "lotpiece.stone_heap",
                "lotpiece.alder", "lotpiece.bramble", "lotpiece.stump", "lotpiece.stones_small", "lotpiece.rotten_fence", "lotpiece.rusted_barrel",
                "lotpiece.drying_rack", "lotpiece.salt_barrel", "lotpiece.raised_bed", "lotpiece.chop_block", "lotpiece.wood_pile", "lotpiece.rain_barrel",
                "lotpiece.hen_house", "lotpiece.fence", "lotpiece.gate",
            };
            foreach (string id in ids) Assert.IsNotNull(Camper.FindPiece(id), id);
            CollectionAssert.AreEquivalent(ids, Camper.Start.Select(s => s.Piece.Id).Concat(Camper.ToSetDown.Concat(Camper.NotOnTheList).Select(d => d.Id)).Distinct(), "a new piece is added here too");
            Assert.AreEqual("lotplace.st_peters_camper", Ground);
        }

        [Test]
        public void NoOlderSaveHasALine_AndNothingElseOfItChanges()
        {
            for (int version = 0; version < 37; version++)
            {
                SaveData save = SaveSerialization.FromJson("{\"SchemaVersion\":" + version + ",\"Money\":77}");
                Assert.AreEqual(SaveMigration.CurrentVersion, save.SchemaVersion, "from " + version);
                Assert.AreEqual(77, save.Money, "from " + version);
                Assert.IsEmpty(save.PlacedGrounds, "from " + version);
                Assert.IsEmpty(save.PlacedThings, "from " + version);
                Assert.IsNull(PlacedGroundRows.Find(save, Ground));
            }
        }

        // A save of version 35, in one load, over the boats' step and this one; then everything the three keep, saved and read again.
        [Test]
        public void FromThirtyFiveInOneLoad_BoatsSmallNumbersAndTheLot_EachOnce()
        {
            const string Old = "{\"SchemaVersion\":35,\"Money\":77,\"ActiveHullId\":\"boat.punt\",\"OwnedBoats\":[\"boat.dory\",\"boat.punt\"]," +
                "\"RepairedBoats\":[\"boat.dory\",\"boat.punt\"],\"GroundItems\":[{\"RegionId\":\"region.st_peters\",\"KindId\":\"gear.bucket\",\"InstanceId\":\"b1\",\"X\":4.0,\"Y\":5.0}]," +
                "\"RestRegion\":\"region.st_peters\",\"RestPosX\":1.5,\"RestPosY\":2.5,\"RestLevel\":1,\"RestBedId\":\"bunk\"," +
                "\"RestWokeAtSeconds\":900.0,\"RestAboard\":true,\"RestBoatHullId\":\"boat.punt\"," +
                "\"RestBoatRegion\":\"region.st_peters\",\"RestBoatPosX\":240.0,\"RestBoatPosY\":-30.0,\"RestBoatRotation\":-90.0}";
            SaveData save = SaveSerialization.FromJson(Old);
            Assert.AreEqual(37, save.SchemaVersion);
            Assert.AreEqual("boat.punt", save.BoatPlaces.Single().BoatId, "the boats' step was not passed over");
            Assert.IsEmpty(save.Numbers);
            Assert.IsEmpty(save.PlacedGrounds);
            Assert.AreEqual("b1", save.GroundItems.Single().InstanceId, "what version 35 kept is still there");

            BoatPlaceRows.Put(save, new BoatPlaceDto { BoatId = "boat.dory", RegionId = "region.st_peters", X = 7f, Y = 8f, Heading = 90f });
            string key = SaveNumberKeys.MarketSettledDay("st_peters");
            Assert.IsTrue(SaveNumbers.Set(save, key, 6));
            Lot lot = Busy(new Purse(), out List<LotLoad> lying);
            Saved(lot, lying, save);
            Dictionary<LotGoods, int> goods = Count(lot, lying);

            string first = SaveSerialization.ToJson(ThroughTheFile(save));
            SaveData again = ThroughTheFile(SaveSerialization.FromJson(first));
            Assert.AreEqual(first, SaveSerialization.ToJson(again), "nothing doubled and nothing lost");
            CollectionAssert.AreEquivalent(new[] { "boat.dory", "boat.punt" }, again.BoatPlaces.Select(b => b.BoatId));
            Assert.AreEqual(1, again.Numbers.Count(k => k.Key == key));
            Assert.AreEqual(6, SaveNumbers.Get(again, key, -1));
            Assert.AreEqual(1, again.PlacedGrounds.Count);
            Lot read = Loaded(again);
            CollectionAssert.AreEquivalent(goods, Count(read, read.ReadLoads));

            // The same game as the build between the two wrote it: the boats and the numbers stay, the lot is as it was found.
            SaveData between = JsonUtility.FromJson<SaveData>(first);
            between.PlacedGrounds = null;
            between.PlacedThings = null;
            between.SchemaVersion = 36;
            between = SaveMigration.Migrate(between);
            Assert.AreEqual(37, between.SchemaVersion);
            Assert.AreEqual(2, between.BoatPlaces.Count);
            Assert.AreEqual(6, SaveNumbers.Get(between, key, -1));
            Assert.IsEmpty(between.PlacedGrounds);
            Assert.IsEmpty(between.PlacedThings);
            Assert.AreEqual(77, between.Money);
        }

        [Test]
        public void BrokenRowsAreMended_AndGoodOnesStay()
        {
            SaveData save = SaveMigration.NewGame();
            save.PlacedGrounds = new List<PlacedGroundDto>
            {
                null, new PlacedGroundDto(),
                new PlacedGroundDto { Ground = Ground, LaidOut = true, LastTime = 5, Numbers = null, Words = null, Patches = null, Grass = null,
                    Loads = new List<PlacedLoadDto> { null, new PlacedLoadDto { Goods = "hay", Count = 0 }, new PlacedLoadDto { Goods = "hay", Count = 2, Across = float.NaN, From = null } } },
                new PlacedGroundDto { Ground = Ground, LastTime = 9 },
            };
            save.PlacedThings = new List<PlacedThingDto>
            {
                null, new PlacedThingDto { Ground = Ground }, new PlacedThingDto { Kind = "x" },
                new PlacedThingDto { Ground = Ground, Kind = "lotpiece.fence", Col = 3, Row = 4, Goods = null, Numbers = null, Words = null },
                new PlacedThingDto { Ground = Ground, Kind = "lotpiece.fence", Col = 3, Row = 4 },
                new PlacedThingDto { Ground = Ground, Kind = "lotpiece.fence", Col = 4, Row = 4 },
            };
            PlacedGroundRows.Heal(save);
            string once = Text(save);
            PlacedGroundRows.Heal(save);
            Assert.AreEqual(once, Text(save), "mending twice changes nothing");
            Assert.AreEqual(5, save.PlacedGrounds.Single().LastTime);
            Assert.AreEqual(0f, save.PlacedGrounds[0].Loads.Single().Across);
            CollectionAssert.AreEqual(new[] { 3, 4 }, save.PlacedThings.Select(t => t.Col).ToArray());
            Assert.DoesNotThrow(() => Loaded(save).RunTo(At(40, 9f)));
        }

        [Test]
        public void TheNamesOfTheGoods_AreNeverChanged()
        {
            string[] names = { "", "raw_fish", "salted_fish", "dried_fish", "eggs", "radishes", "broken_pot", "mended_pot", "brushwood", "stump", "stones", "planks",
                "net", "barrel", "hay", "potatoes", "carrots", "cabbages", "firewood", "mended_net" };
            foreach (LotGoods goods in Enum.GetValues(typeof(LotGoods)))
            {
                Assert.AreEqual(names[(int)goods], LotNames.Of(goods));
                if (goods == LotGoods.None) continue;
                Assert.IsTrue(LotNames.TryRead(names[(int)goods], out LotGoods read));
                Assert.AreEqual(goods, read);
            }
            Assert.IsFalse(LotNames.TryRead("honey", out _));
            Assert.AreEqual(LotThing.Kinds, names.Length);
        }

        // The real service and a real file; the same file after a write that is cut off half way.
        [Test]
        public void TheFileItself_HoldsIt_AndAWriteCutShortLeavesTheOldOne()
        {
            string path = Path.Combine(Path.GetTempPath(), "hh_lot_" + Guid.NewGuid().ToString("N"), "fixture.json");
            GameServices.Reset();
            ShellFlow.Reset();
            var host = new GameObject("save");
            host.SetActive(false);
            try
            {
                SaveService service = host.AddComponent<SaveService>();
                service.Open(path);
                GameServices.Save = service;
                Lot lot = Busy(new Purse(), out List<LotLoad> lying);
                Saved(lot, lying, service.Current);
                service.Save();
                string before = Text(SaveStore.Read(path));
                Dictionary<LotGoods, int> goods = Count(lot, lying);

                service.Open(path);
                Lot read = Loaded(service.Current);
                CollectionAssert.AreEquivalent(goods, Count(read, read.ReadLoads));

                lot.RunTo(At(9, 9f));
                Saved(lot, lying, service.Current);
                SaveStore.BeforeReplaceForTests = p => { if (p == path) throw new IOException("the lights went out"); };
                Assert.Throws<IOException>(() => service.Save());
                SaveStore.BeforeReplaceForTests = null;
                Assert.AreEqual(before, Text(SaveStore.Read(path)), "the old file is whole");

                service.BeginNewGame();
                Assert.IsEmpty(service.Current.PlacedGrounds);
                Assert.IsEmpty(SaveStore.Read(path).PlacedThings, "nothing of the other game");
            }
            finally
            {
                SaveStore.BeforeReplaceForTests = null;
                Object.DestroyImmediate(host);
                GameServices.Reset();
                ShellFlow.Reset();
                if (Directory.Exists(Path.GetDirectoryName(path))) Directory.Delete(Path.GetDirectoryName(path), true);
            }
        }
    }
}
