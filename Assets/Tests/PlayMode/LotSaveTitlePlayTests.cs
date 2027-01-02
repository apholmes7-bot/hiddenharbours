#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.Core;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.OwnLot;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;
using HiddenHarbours.Vehicles;
using Facing = HiddenHarbours.Core.Placing.Facing;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// The lot over the way every game is opened: the island behind the title with his save already read, and only Continue
    /// or New Game begins it. A file of the test's own; every goods counted before and after.
    /// </summary>
    public class LotSaveTitlePlayTests
    {
        const string Ground = "lotplace.st_peters_camper";
        GameConfig _config;
        bool _was;

        string _path, _previousPath;
        SaveService _saveService;

        [SetUp]
        public void SetUp()
        {
            _config = UnityEditor.AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
            _was = _config.CamperLotInGame;
            _config.CamperLotInGame = true;
            _path = Path.Combine(Path.GetTempPath(), "hh_lot_title_" + Guid.NewGuid().ToString("N"), "fixture.json");
            Directory.CreateDirectory(Path.GetDirectoryName(_path));
            _previousPath = System.Environment.GetEnvironmentVariable(SaveStore.TestRunSaveVariable);
            Assert.IsNotEmpty(_previousPath, "the test runner must redirect saves before the fixture starts");
            System.Environment.SetEnvironmentVariable(SaveStore.TestRunSaveVariable, _path);
            GameServices.CatchFactory ??= new SpeciesCatchItemFactory();     // an earlier fixture's reset clears it
            _saveService = Object.FindAnyObjectByType<SaveService>();
            Assert.IsNotNull(_saveService, "the running game's save service must be available");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            _config.CamperLotInGame = _was;
            LogAssert.ignoreFailingMessages = false;
            ShellPause.Resume();
            ShellRestart.DestroyPersistentCore();
            yield return null;
            Scene empty = SceneManager.CreateScene("AfterLotTitle" + Time.frameCount);
            SceneManager.SetActiveScene(empty);
            foreach (string name in new[] { "EastWater", "StPeters" })
            {
                Scene scene = SceneManager.GetSceneByName(name);
                if (scene.IsValid() && scene.isLoaded) yield return HiddenHarbours.Tests.Support.SceneSettle.Unload(scene);
            }
            GameServices.Reset();
            ShellFlow.Reset();
            System.Environment.SetEnvironmentVariable(SaveStore.TestRunSaveVariable, _previousPath);
            if (_saveService != null && !string.IsNullOrEmpty(_previousPath))
            {
                _saveService.Open(_previousPath);
                GameServices.Save = _saveService;
            }
        }

        void Write(SaveData save) => File.WriteAllText(_path, SaveSerialization.ToJson(save));

        /// <summary>The game as it is started: the island behind the title, with the file read.</summary>
        IEnumerator StartAtTheTitle()
        {
            ShellRestart.DestroyPersistentCore();
            yield return null;
            _saveService.Open(_path);
            GameServices.Save = _saveService;
            LogAssert.ignoreFailingMessages = true;
            yield return HiddenHarbours.Tests.Support.SceneSettle.Load("StPeters", LoadSceneMode.Single);
            for (int i = 0; i < 40; i++) yield return null;
            Assert.IsTrue(ShellFlow.AtTitle, "the title is up");
            Assert.AreEqual(Rows(SaveStore.Read(_path)), Rows(GameServices.Save.Current), "nothing of the lot has changed while the title is up");
        }

        static IEnumerator Continue()
        {
            ShellFlow.ContinueGame();
            for (int i = 0; i < 6; i++) yield return null;
            LogAssert.ignoreFailingMessages = false;
        }

        static LotHere Here => Object.FindFirstObjectByType<LotInGame>().At(Ground);

        static int Loads => Object.FindObjectsByType<CarriableLoad>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;

        static SaveData HisGround()
        {
            SaveData save = SaveMigration.NewGame();
            save.OnboardingFlags.Add(new SaveFlag(ArrivalOpening.ArrivedFlagKey, true));
            save.OnboardingFlags.Add(new SaveFlag(HomeDeeds.KeyFor("home.st_peters_small_camper"), true));
            save.Money = 300;
            return save;
        }

        static void TheClockIs(int day, float hour) => GameServices.Clock.SeekTo((day + hour / 24.0) * GameServices.SecondsPerDay);

        static IEnumerator Frames(int count) { for (int i = 0; i < count; i++) yield return null; }

        // By name, in the file: what is in things, on the racks, lying about and in his arms.
        static string Goods(SaveData save)
        {
            var all = new SortedDictionary<string, long>(StringComparer.Ordinal);
            void Add(string name, long count) { all.TryGetValue(name, out long had); all[name] = had + count; }
            foreach (PlacedThingDto thing in PlacedGroundRows.Things(save, Ground))
            {
                foreach (NamedCountDto it in thing.Goods) Add(it.Name, it.Value);
                Add("salted_fish", thing.Numbers.Count(n => n.Name == "hung"));
            }
            foreach (PlacedLoadDto it in PlacedGroundRows.Find(save, Ground).Loads) Add(it.Goods, it.Count);
            return string.Join(", ", all.Where(a => a.Value != 0).Select(a => a.Key + " " + a.Value));
        }

        static string Rows(SaveData save) => string.Join("\n",
            save.PlacedGrounds.Select(JsonUtility.ToJson).Concat(save.PlacedThings.Select(JsonUtility.ToJson)));

        // On the first square where it may stand.
        static LotThing SetDown(Lot lot, string id)
        {
            LotPieceDef def = lot.Def.ToSetDown.First(d => d.Id == id);
            LotThing thing = null;
            for (int i = lot.Def.Cols * lot.Def.Rows - 1; i >= 0 && thing == null; i--)
                lot.SetDown(def, new FloorCell(i % lot.Def.Cols, i / lot.Def.Cols), Facing.Right, out thing);
            Assert.IsNotNull(thing, id);
            return thing;
        }

        /// <summary>A day on the lot: a salt barrel, three fish on the rack, a sown bed, firewood in his arms, and a save. Then
        /// two dozen loads more are put into the file, as if he had set them down all about.</summary>
        IEnumerator ADayOnTheLot()
        {
            Write(HisGround());
            yield return StartAtTheTitle();
            yield return Continue();
            Assert.IsNotNull(Here, "the lot is open");
            TheClockIs(3, 9f);
            yield return Frames(30);
            Lot lot = Here.Lot;
            for (int row = 3; row < lot.Def.Rows; row++)
                for (int col = 4; col < 10; col++) { var cell = new FloorCell(col, row); lot.Grass.Mow(cell, lot.Day); lot.Grass.Gather(cell); }
            typeof(Lot).GetProperty(nameof(Lot.Boards)).SetValue(lot, 40);
            LotThing salt = SetDown(lot, "lotpiece.salt_barrel"), rack = SetDown(lot, "lotpiece.drying_rack"), bed = SetDown(lot, "lotpiece.raised_bed");
            salt.Held[(int)LotGoods.RawFish] = 2;
            lot.TakeUp(LotGoods.SaltedFish, 3, null);
            for (int i = 0; i < 3 && rack.HungCount < 3; i++) lot.Do(rack, false);
            Assert.AreEqual(3, rack.HungCount);
            lot.Do(bed, false);
            lot.Do(bed, false);
            if (lot.Carrying != LotGoods.None) lot.LayDown();
            yield return Frames(30);
            lot.TakeUp(LotGoods.Firewood, 2, null);
            yield return Frames(30);
            Assert.AreEqual(1, Loads, "the firewood is in his arms");
            GameServices.Save.Save();

            SaveData file = SaveStore.Read(_path);
            Assert.IsTrue(PlacedGroundRows.Find(file, Ground).Loads.Single().Held);
            for (int i = 0; i < 24; i++)
                PlacedGroundRows.Find(file, Ground).Loads.Add(new PlacedLoadDto { Goods = i % 2 == 0 ? "hay" : "stones", Count = 1 + i % 3, Across = 4.5f + i % 6, Down = 3.5f + i / 6 });
            Write(file);
        }

        static void SameRows(string before, string after)
        {
            string[] a = before.Split('\n'), b = after.Split('\n');
            Assert.AreEqual(a.Length, b.Length, "rows");
            for (int i = 1; i < a.Length; i++) Assert.AreEqual(a[i], b[i]);   // the first is the lot's own line, with the hour and where things lie
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Continue_HasEverythingWhereItWas_AgainAndAgain()
        {
            yield return ADayOnTheLot();
            SaveData file = SaveStore.Read(_path);
            string goods = Goods(file), rows = Rows(file);
            int money = file.Money;
            Debug.Log("[lot save] goods: " + goods + "; the file is " + new FileInfo(_path).Length + " bytes, the lot's part " + rows.Length);
            StringAssert.Contains("salted_fish 3", goods);
            for (int session = 0; session < 3; session++)
            {
                yield return StartAtTheTitle();
                Assert.AreEqual(0, Loads, "nothing lies about behind the title");
                yield return Continue();
                yield return Frames(30);
                Assert.AreEqual(LotGoods.Firewood, Here.Lot.Carrying, "what was in his arms is in them");
                Assert.AreEqual(2, Here.Lot.CarryCount);
                Assert.AreEqual(25, Loads, "each load once");
                Assert.AreEqual(1, Object.FindObjectsByType<CarriableLoad>(FindObjectsSortMode.None).Count(l => l.IsCarried));
                GameServices.Save.Save();
                file = SaveStore.Read(_path);
                Assert.AreEqual(goods, Goods(file), "session " + session);
                SameRows(rows, Rows(file));
                Assert.AreEqual(money, file.Money, "and no coin more or less");
            }
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator ASaveBeforeHeStands_KeepsTheLoadsToo()
        {
            yield return ADayOnTheLot();
            string goods = Goods(SaveStore.Read(_path));
            yield return StartAtTheTitle();
            ShellFlow.ContinueGame();
            GameServices.Save.Save();     // at once, before a frame has gone by
            Assert.AreEqual(goods, Goods(SaveStore.Read(_path)));
            for (int i = 0; i < 20; i++)
            {
                yield return null;
                GameServices.Save.Save();
                Assert.AreEqual(goods, Goods(SaveStore.Read(_path)), "frame " + i);
            }
            LogAssert.ignoreFailingMessages = false;
        }

        /// <summary>A bucket in one hand when the game is opened: the armful his hands will not have waits at the door.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator AnArmfulHisHandsRefuse_WaitsAtTheDoor()
        {
            yield return ADayOnTheLot();
            ISavedCarriable bucket = Object.FindObjectsByType<CarriableBucket>(FindObjectsSortMode.None).First(b => !string.IsNullOrEmpty(((ISavedCarriable)b).SaveInstanceId));
            SaveData file = SaveStore.Read(_path);
            string goods = Goods(file);
            CarriedItemRows.WriteHeld(file, null, new[] { new HeldItemDto { Hand = 1, KindId = ((ICarriable)bucket).DefId, InstanceId = bucket.SaveInstanceId } });
            Write(file);
            yield return StartAtTheTitle();
            yield return Continue();
            yield return Frames(30);
            CarriableLoad[] loads = Object.FindObjectsByType<CarriableLoad>(FindObjectsSortMode.None);
            Assert.AreEqual(25, loads.Length);
            Assert.AreEqual(0, loads.Count(l => l.IsCarried), "premise: the bucket is in his hand and the wood is not");
            CarriableLoad wood = loads.Single(l => l.Look.Id == "firewood");
            Here.Frame.ToWorld(Here.Lot.Def.Doorstep.x + 0.5f, Here.Lot.Def.Doorstep.y + 0.5f, out float x, out float y);
            Assert.Less(Vector2.Distance(wood.transform.position, new Vector2(x, y)), 0.1f);
            GameServices.Save.Save();
            Assert.AreEqual(goods, Goods(SaveStore.Read(_path)));
        }

        /// <summary>The hen house has no room any more. Whatever file is on the disk, now or later, has both the money and the rows, or neither.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator WhatHasNoRoom_IsPaidBackOnce_InOneFileWithTheRows()
        {
            yield return ADayOnTheLot();
            SaveData file = SaveStore.Read(_path);
            file.PlacedThings.Add(new PlacedThingDto { Ground = Ground, Kind = "lotpiece.hen_house", Col = 3, Row = 0 });   // under the camper
            Write(file);
            LotPieceDef house = Here.Lot.Def.FindPiece("lotpiece.hen_house");
            Assert.Greater(house.CostCoins, 0, "premise");
            long boards = Boards(file);
            int money = file.Money;
            yield return StartAtTheTitle();
            int writes = 0;
            void Look(SaveSnapshotting _) => writes++;
            EventBus.Subscribe<SaveSnapshotting>(Look);
            try { yield return Continue(); yield return Frames(30); }
            finally { EventBus.Unsubscribe<SaveSnapshotting>(Look); }
            SaveData after = SaveStore.Read(_path);
            bool paid = after.Money != money;
            TestContext.WriteLine($"{writes} saves while it opened; the file on the disk is {(paid ? "paid back" : "as it was")}");
            Assert.AreEqual(paid ? money + house.CostCoins : money, after.Money);
            Assert.AreEqual(paid ? boards + house.CostBoards : boards, Boards(after));
            Assert.AreEqual(paid ? 0 : 1, after.PlacedThings.Count(t => t.Kind == house.Id));

            GameServices.Save.Save();
            for (int i = 0; i < 2; i++)
            {
                after = SaveStore.Read(_path);
                Assert.AreEqual(money + house.CostCoins, after.Money, "once");
                Assert.AreEqual(boards + house.CostBoards, Boards(after), "once");
                Assert.AreEqual(0, after.PlacedThings.Count(t => t.Kind == house.Id));
                if (i > 0) break;
                yield return StartAtTheTitle();
                yield return Continue();
                yield return Frames(30);
                GameServices.Save.Save();
            }
        }

        /// <summary>One load with both kinds of putting right in it: a hen house without room is paid back, and a quad left out at
        /// sea stands at home again. Each once, whatever is saved in between; and a trike left on the lot is left alone.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator APayBackAndAMachineSentHome_InOneLoad_EachOnce()
        {
            yield return ADayOnTheLot();
            const string quad = "vehicle.st_peters_quad", trike = "vehicle.st_peters_trike";
            Vector2 OnLot(float across, float down) { Here.Frame.ToWorld(across, down, out float x, out float y); return new Vector2(x, y); }
            Vector2 At(string name) => Object.FindObjectsByType<ParkedVehicle>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(v => v.name == name).transform.position;
            Vector2 home = At("UtilityQuadAtTheStore"), onTheLot = OnLot(8f, 5.5f);   // between the stump and the alder, clear of both
            SaveData file = SaveStore.Read(_path);
            file.PlacedThings.Add(new PlacedThingDto { Ground = Ground, Kind = "lotpiece.hen_house", Col = 3, Row = 0 });   // under the camper
            RoadVehicleRows.Write(file, quad, "region.st_peters", 214f, -30f, 0f);
            RoadVehicleRows.Write(file, trike, "region.st_peters", onTheLot.x, onTheLot.y, 90f);
            Write(file);
            LotPieceDef house = Here.Lot.Def.FindPiece("lotpiece.hen_house");
            long boards = Boards(file);
            int money = file.Money;
            string goods = Goods(file);
            for (int session = 0; session < 2; session++)
            {
                yield return StartAtTheTitle();
                yield return Continue();
                GameServices.Save.Save();       // before anything has settled
                yield return Frames(60);
                GameServices.Save.Save();
                SaveData after = SaveStore.Read(_path);
                Assert.AreEqual(money + house.CostCoins, after.Money, "paid back once, load " + session);
                Assert.AreEqual(boards + house.CostBoards, Boards(after), "load " + session);
                Assert.AreEqual(goods, Goods(after), "load " + session);
                Assert.Less(Vector2.Distance(home, At("UtilityQuadAtTheStore")), 0.05f, "the quad is at home, load " + session);
                RoadVehicleRowDto row = after.RoadVehicles.Single(r => r.VehicleInstanceId == quad);
                Assert.Less(Vector2.Distance(home, new Vector2(row.X, row.Y)), 0.05f, "and in the file");
                TestContext.WriteLine($"load {session}: the trike left on the lot at {onTheLot} is at {At("Trike200AtTheStore")}");
                Assert.Less(Vector2.Distance(onTheLot, At("Trike200AtTheStore")), 0.3f, "the trike is where it was left");
            }
        }

        static long Boards(SaveData save) => PlacedGroundRows.Find(save, Ground).Numbers.Single(n => n.Name == "boards").Value;

        [UnityTest, Timeout(600000)]
        public IEnumerator AMonthAway_TheFishAreDryAndNoneIsGone()
        {
            yield return ADayOnTheLot();
            yield return StartAtTheTitle();
            yield return Continue();
            string goods = Goods(SaveStore.Read(_path));
            Lot lot = Here.Lot;
            TheClockIs(33, 9f);
            yield return Frames(60);
            GameServices.Save.Save();
            SaveData file = SaveStore.Read(_path);
            Assert.AreEqual(goods, Goods(file));
            LotThing rack = lot.First(LotKind.DryRack);
            Assert.AreEqual(3, rack.HungCount);
            float dry = lot.DrynessAt(rack, 0);
            int grown = lot.GrownNights(lot.First(LotKind.GardenBed));
            yield return StartAtTheTitle();
            yield return Continue();
            yield return Frames(30);
            Assert.AreNotSame(lot, Here.Lot);
            Assert.AreEqual(33, Here.Lot.Day);
            Assert.AreEqual(dry, Here.Lot.DrynessAt(Here.Lot.First(LotKind.DryRack), 0));
            Assert.AreEqual(grown, Here.Lot.GrownNights(Here.Lot.First(LotKind.GardenBed)));
            Assert.AreEqual(goods, Goods(SaveStore.Read(_path)));
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator NewGame_AfterALoadedOne_FindsTheLotAsGinnyLeftIt()
        {
            yield return ADayOnTheLot();
            SaveData kept = SaveStore.Read(_path);
            yield return StartAtTheTitle();
            yield return Continue();
            yield return Frames(30);
            Assert.AreEqual(25, Loads);
            yield return StartAtTheTitle();
            ShellFlow.StartNewGame();
            yield return Frames(40);
            GameServices.Save.Save();
            SaveData file = SaveStore.Read(_path);
            Assert.IsEmpty(file.PlacedGrounds, "nothing of the other game");
            Assert.IsEmpty(file.PlacedThings);
            Assert.AreEqual(0, Loads);
            if (Here != null)
            {
                Assert.AreEqual(LotGoods.None, Here.Lot.Carrying);
                Assert.IsNull(Here.Lot.First(LotKind.DryRack));
            }
            LogAssert.ignoreFailingMessages = false;

            // His old game, put back, is as it was.
            Write(kept);
            yield return StartAtTheTitle();
            yield return Continue();
            yield return Frames(30);
            GameServices.Save.Save();
            Assert.AreEqual(Goods(kept), Goods(SaveStore.Read(_path)));
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator SwitchedOff_TheRowsStayAsTheyAre()
        {
            yield return ADayOnTheLot();
            string rows = Rows(SaveStore.Read(_path));
            _config.CamperLotInGame = false;
            yield return StartAtTheTitle();
            yield return Continue();
            yield return Frames(30);
            Assert.IsNull(Here);
            GameServices.Save.Save();
            Assert.AreEqual(rows, Rows(SaveStore.Read(_path)));
            _config.CamperLotInGame = true;
            yield return Frames(30);
            Assert.AreEqual(25, Loads, "and it is all there when the lot is");
        }
    }
}
#endif
