using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy;
using HiddenHarbours.Economy.Factory;
using HiddenHarbours.Economy.OwnLot;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The lot as the game has it: its data, its purse, its clock, and the movements its work is done with.</summary>
    public class LotInGameTests
    {
        private static LotPlaceDef Place => Resources.LoadAll<LotPlaceDef>(LotPlaceDef.ResourcesFolder).Single();

        private sealed class Purse : ILotPurse
        {
            public int Coins { get; set; } = 20;
            public void Earn(int coins) => Coins += coins;
            public void Spend(int coins) => Coins -= coins;
        }

        [Test]
        public void TheSwitchIsOffAsShipped()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:GameConfig"))
                Assert.IsFalse(AssetDatabase.LoadAssetAtPath<GameConfig>(AssetDatabase.GUIDToAssetPath(guid)).CamperLotInGame, AssetDatabase.GUIDToAssetPath(guid));
            Assert.IsFalse(GameConfig.DefaultCamperLotInGame);
        }

        [Test]
        public void ItsPlaceIsWhole()
        {
            LotPlaceDef place = Place;
            Assert.AreEqual("region.st_peters", place.Region);
            Assert.IsNotNull(place.Lot); Assert.IsNotNull(place.Art);
            string[] homes = AssetDatabase.FindAssets("t:HomeDef").Select(g => AssetDatabase.LoadAssetAtPath<HomeDef>(AssetDatabase.GUIDToAssetPath(g)).Id).ToArray();
            Assert.IsTrue(place.GivenAfterFirstNight);
            CollectionAssert.DoesNotContain(homes, place.Home, "the small camper is given and never for sale; the long one has its own door");
            foreach (WorkMoveDef move in place.Moves) Assert.IsNotNull(move);
        }

        /// <summary>A bake of the bodies that forgot the work would leave him standing still: every body he can have knows every movement, and the tool of each.</summary>
        [Test]
        public void EveryBodyOfThePlayerKnowsTheWork()
        {
            LotPlaceDef place = Place;
            CharacterSkinDef[] skins = AssetDatabase.FindAssets("t:CharacterSkinDef")
                .Select(g => AssetDatabase.LoadAssetAtPath<CharacterSkinDef>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(s => s.TryGetClip("scytheMow", out _) || s.TryGetClip("pickGround_R", out _)).ToArray();
            string[] presets = CharacterBuilderDef.LoadShipped().Builds.Select(b => b.Preset).ToArray();
            var players = skins.Where(s => presets.Any(p => s.name.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0)).ToArray();
            Assert.GreaterOrEqual(players.Length, presets.Length, "one body at least for each build");
            foreach (CharacterSkinDef skin in players)
                foreach (WorkMoveDef move in place.Moves)
                    foreach ((string clip, float seconds) in new[] { (move.ReadyClip, move.ReadySeconds), (move.LoopClip, move.LoopSeconds) })
                    {
                        Assert.IsTrue(skin.DrawsAsMesh(clip) && skin.TryGetClip(clip, out _), skin.name + " " + clip);
                        bool holds = (skin.ClipProps ?? Array.Empty<ClipPropTrack>()).Any(t => t.StateKey == clip);
                        Assert.AreEqual(move != place.Push, holds, skin.name + " " + clip + " holds its tool");
                        Assert.Greater(seconds, 0f);
                    }
        }

        [Test]
        public void TheGroundIsLaidOutSoThatHeCanWorkIt()
        {
            OwnLotDef def = Place.Lot;
            var lot = new Lot(def, new Purse(), _ => false);
            Assert.IsNull(lot.Floor.On(new FloorCell(def.Doorstep.x, def.Doorstep.y)), "the doorstep is free");
            for (int i = 0; i < lot.ThingCount; i++)
            {
                LotThing thing = lot.ThingAt(i);
                for (int along = 0; along < thing.Def.Length; along++)
                    for (int side = 0; side < thing.Def.Depth; side++)
                        Assert.AreSame(thing.Piece, lot.Floor.On(thing.Piece.Square(along, side)), thing.Def.Id + " stands on squares of its own");
            }
            // The camper as it stands at St Peters lies within its squares.
            Assert.That(def.Cols, Is.EqualTo(12)); Assert.That(def.Rows, Is.EqualTo(10));
            Vector2 far = Place.Corner + new Vector2(def.Cols, -def.Rows * IsoGround.GroundDepthScale);
            Assert.Less(Place.Corner.x, 80.42f); Assert.Greater(far.x, 89f);
            Assert.Greater(far.y, 35.72f, "clear of the rail fence");
            Assert.AreEqual(84f, Place.Corner.x + def.Doorstep.x + 0.5f, 0.51f, "the doorstep is before the door");
        }

        [Test]
        public void ItSpendsAndEarnsInHisOwnPurse()
        {
            var purse = new Purse();
            var lot = new Lot(Place.Lot, purse, _ => false);
            Assert.AreEqual(20, lot.Coins);
            LotPieceDef bed = Place.Lot.ToSetDown.Single(d => d.Id == "lotpiece.raised_bed");
            FloorCell at = FreeFor(lot, bed);
            Assert.AreEqual(LotAct.None, lot.SetDown(bed, at, Facing.Right, out _));
            Assert.AreEqual(20 - bed.CostCoins, purse.Coins);
            purse.Coins = 0;
            Assert.AreEqual(LotAct.NeedsPay, lot.CanSetDown(bed, at, Facing.Right));
        }

        private static FloorCell FreeFor(Lot lot, LotPieceDef def, Func<FloorCell, bool> also = null)
        {
            for (int row = 0; row < lot.Def.Rows; row++)
                for (int col = 0; col < lot.Def.Cols; col++) { lot.Grass.Mow(new FloorCell(col, row), lot.Day); lot.Grass.Gather(new FloorCell(col, row)); }
            for (int row = 3; row < lot.Def.Rows; row++)
                for (int col = 0; col < lot.Def.Cols; col++)
                    if (lot.CanSetDown(def, new FloorCell(col, row), Facing.Right) == LotAct.None && (also == null || also(new FloorCell(col, row)))) return new FloorCell(col, row);
            Assert.Fail("no room for " + def.Id);
            return default;
        }

        [Test]
        public void EverythingOnTheListHasRoomSomewhere()
        {
            foreach (LotPieceDef def in Place.Lot.ToSetDown)
            {
                Assert.IsTrue(def.Picture.IsDrawn, def.Id);
                FreeFor(new Lot(Place.Lot, new Purse(), _ => false), def);
            }
        }

        [Test]
        public void LateInTheYearABedStillGrowsByTheNight()
        {
            var lot = new Lot(Place.Lot, new Purse(), _ => false);
            long day = LotNight.Day, morning = 10 * LotNight.Hour;
            lot.RunTo(200 * day + morning);
            Assert.AreEqual(200, lot.Day);
            LotPieceDef def = Place.Lot.ToSetDown.Single(d => d.Id == "lotpiece.raised_bed");
            Assert.AreEqual(LotAct.None, lot.SetDown(def, FreeFor(lot, def), Facing.Right, out LotThing bed));
            lot.Do(bed, false);
            for (int night = 0; night < Place.Lot.NightsToGrow; night++)
            {
                Assert.AreEqual(LotAct.Water, lot.WouldDo(bed, false));
                lot.Do(bed, false);
                Assert.IsTrue(lot.IsWatered(bed));
                lot.RunTo((201 + night) * day + morning);
            }
            Assert.IsTrue(lot.IsRipe(bed));
        }

        [Test]
        public void HisArmsRestOverAWholeNightWatchedThrough()
        {
            var lot = new Lot(Place.Lot, new Purse(), _ => false);
            lot.RunTo(9 * LotNight.Hour);
            lot.DoGround(new FloorCell(5, 6), Facing.Right);
            Assert.Less(lot.StrokesLeft, Place.Lot.StrokesADay);
            lot.RunTo(LotNight.Day + 5 * LotNight.Hour);
            Assert.Less(lot.StrokesLeft, Place.Lot.StrokesADay, "not before the morning");
            lot.RunTo(LotNight.Day + 6 * LotNight.Hour);
            Assert.AreEqual(Place.Lot.StrokesADay, lot.StrokesLeft);
        }

        [Test]
        public void ALoadSetDownAndTakenUpIsTheSameLoad()
        {
            var lot = new Lot(Place.Lot, new Purse(), _ => false);
            LotThing stones = Enumerable.Range(0, lot.ThingCount).Select(lot.ThingAt).First(t => t.Def.Id == "lotpiece.stones_small");
            while (!stones.IsLoose) lot.Do(stones, false);
            lot.Do(stones, false);
            LotGoods goods = lot.Carrying; int count = lot.CarryCount; LotPieceDef from = lot.CarriedDef;
            Assert.AreEqual(LotGoods.Stone, goods);
            lot.LayDown();
            Assert.AreEqual(LotGoods.None, lot.Carrying);
            lot.TakeUp(goods, count, from);
            Assert.AreEqual(LotAct.PutIn, lot.WouldDo(lot.First(LotKind.StoneHeap), false));
        }

        [Test]
        public void NothingIsSetDownPushedOrShutOnWhoStandsThere()
        {
            var lot = new Lot(Place.Lot, new Purse(), _ => false);
            LotPieceDef gate = Place.Lot.FindPiece("lotpiece.gate"), block = Place.Lot.FindPiece("lotpiece.chop_block");
            lot.AddBoards(40);
            FloorCell at = FreeFor(lot, gate, c => lot.Floor.On(new FloorCell(c.Col, c.Row - 1)) == null && lot.Floor.On(new FloorCell(c.Col + 1, c.Row - 1)) == null);
            Assert.AreEqual(LotAct.None, lot.SetDown(gate, at, Facing.Right, out LotThing set));
            FloorCell free = FreeFor(lot, block);
            FloorCell machine = free;
            lot.Floor.Taken = cell => cell.Equals(machine);
            Assert.AreEqual(LotAct.DoesNotFit, lot.CanSetDown(block, free, Facing.Right));
            Assert.AreEqual("It does not fit there.", LotPictures.Why(LotAct.DoesNotFit));
            int boards = lot.Boards;
            Assert.AreNotEqual(LotAct.None, lot.SetDown(block, free, Facing.Right, out LotThing none));
            Assert.IsNull(none);
            Assert.AreEqual(boards, lot.Boards, "and nothing is paid");

            Assert.AreEqual(LotAct.None, NoOf(lot.Do(set, false)));
            Assert.IsTrue(set.Open);
            machine = at;
            lot.Do(set, false);
            Assert.IsTrue(set.Open, "a gate does not shut on a quad");
            lot.Floor.Taken = null;
            lot.Do(set, false);
            Assert.IsFalse(set.Open);
        }

        private static LotAct NoOf(LotAct act) => act.IsNo() ? act : LotAct.None;

        [Test]
        public void FromUnderAHeapHeComesToTheNearestSquareWithAWayToTheDoor()
        {
            var lot = new Lot(Place.Lot, null, null);
            for (int row = 0; row < lot.Def.Rows; row++)
                for (int col = 0; col < lot.Def.Cols; col++)
                {
                    var from = new FloorCell(col, row);
                    Assert.IsTrue(lot.NearestWithAWay(from, out FloorCell to));
                    FactoryPiece under = lot.Floor.On(to);
                    Assert.IsTrue(under == null || under.WalkedOver, $"{col},{row}");
                    Assert.IsTrue(lot.NearestWithAWay(to, out FloorCell again));
                    Assert.AreEqual(to, again, "a square with a way is itself the nearest");
                }
        }

        [Test]
        public void ARectangleAndATurnedShapeShareGroundOrNot()
        {
            var ground = new Rect(0f, 0f, 2f, 1f);
            Vector2[] Turned(float x, float y) => new[] { new Vector2(x + 1f, y), new Vector2(x, y + 1f), new Vector2(x - 1f, y), new Vector2(x, y - 1f) };
            Assert.IsTrue(GroundStanders.Meets(ground, Turned(1f, 0.5f)));
            Assert.IsTrue(GroundStanders.Meets(ground, Turned(2.9f, 0.5f)), "its point reaches in");
            Assert.IsFalse(GroundStanders.Meets(ground, Turned(3f, 0.5f)), "its point touches the side");
            Assert.IsFalse(GroundStanders.Meets(ground, Turned(2.7f, 1.7f)), "its box would share ground, it does not");
            Assert.IsFalse(GroundStanders.Meets(ground, new Vector2[0]));
        }

        [Test]
        public void TheCamperIsGivenAfterTheFirstNightAndNotBefore()
        {
            var save = new KeptInMemory();
            Assert.IsFalse(LotInGame.Give(Place, save), "he has not slept yet");
            save.Current.RestRegion = "region.st_peters"; save.Current.RestPosX = 3f; save.Current.RestPosY = 4f;
            Assert.IsTrue(LotInGame.Give(Place, save));
            Assert.IsTrue(HomeDeeds.IsOwned(save, Place.Home));
            Assert.IsFalse(HomeDeeds.IsOwned(save, "home.ginny_lot_camper"), "the long one is still for sale");
            Assert.IsFalse(LotInGame.Give(Place, save), "once");
        }

        private sealed class KeptInMemory : ISaveService
        {
            private readonly HashSet<string> _flags = new HashSet<string>();
            public SaveData Current { get; } = SaveMigration.NewGame();
            public bool GetFlag(string key) => _flags.Contains(key);
            public void SetFlag(string key, bool value) { if (value) _flags.Add(key); else _flags.Remove(key); }
            public void Save() { }
        }

        [Test]
        public void TheBoardsAreTwoNumbersInTheData_AndLeBlancsSellsThem()
        {
            Assert.AreEqual(12, Place.Lot.FirstBoards);
            SupplyDef board = Resources.LoadAll<SupplyDef>("Catalog/Supplies").Single(s => s.Id == Place.BoardSupply);
            Assert.AreEqual(3, board.Price);
            Assert.AreEqual("Board", board.DisplayName);
            Assert.IsTrue(board.Catalog.IsStockedBy("seller.leblancs"));
            Assert.AreEqual(1, board.Catalog.Sellers.Count());
        }

        [Test]
        public void ANewThingStandsBeforeHimAndNeverOnHim([Values] Facing facing, [Values] Facing way)
        {
            var feet = new FloorCell(6, 6);
            foreach (LotPieceDef def in Place.Lot.ToSetDown)
            {
                FloorCell at = LotHere.Before(def, facing, feet, way);
                var squares = new List<FloorCell>();
                for (int along = 0; along < def.Length; along++)
                    for (int side = 0; side < def.Depth; side++) squares.Add(FactoryPiece.SquareFrom(at, facing, along, side));
                CollectionAssert.DoesNotContain(squares, feet, def.Id);
                CollectionAssert.Contains(squares, feet.Step(way), def.Id + " begins on the square before him");
            }
        }

        [Test]
        public void OnePressIsOneTurnOfTheWork_AndHeldItGoesOn()
        {
            WorkMoveDef axe = Place.Axe;
            var run = new WorkActRun();
            int Blows(bool held, int most)
            {
                int blows = 0;
                run.Begin(axe);
                for (int i = 0; i < 4000 && run.Active; i++) if (run.Step(1f / 60f, true, held)) run.Struck(++blows < most);
                return blows;
            }
            Assert.AreEqual(1, Blows(false, 5));
            Assert.AreEqual(5, Blows(true, 5));
            Assert.IsFalse(run.Active);
        }

        [Test]
        public void TheMeadowLeavesTheGroundWhileItIsHeld()
        {
            var owner = new object();
            GroundClearings.Set(owner, new Rect(0f, 0f, 4f, 2f));
            Assert.IsTrue(GroundClearings.Covers(new Vector2(1f, 1f)));
            Assert.IsFalse(GroundClearings.Covers(new Vector2(5f, 1f)));
            GroundClearings.Clear(owner);
            Assert.IsFalse(GroundClearings.Any);
        }

        [Test]
        public void AClearingSaysWhichGroundItIsAbout()
        {
            var said = new List<Rect>();
            void Hear(Rect ground) => said.Add(ground);
            var owner = new object();
            Rect a = new Rect(0f, 0f, 4f, 2f), b = new Rect(9f, 0f, 1f, 1f);
            GroundClearings.Changed += Hear;
            try
            {
                GroundClearings.Set(owner, a);
                GroundClearings.Set(owner, a);
                GroundClearings.Set(owner, b);
                GroundClearings.Clear(owner);
                GroundClearings.Clear(owner);
            }
            finally { GroundClearings.Changed -= Hear; GroundClearings.Clear(owner); }
            CollectionAssert.AreEqual(new[] { a, a, b, b }, said, "come, moved from and to, gone; and nothing said twice");
        }

        // Every line the lot can say, in the box it is said in: nothing is cut off with dots.
        [Test]
        public void EveryLineFitsItsBox()
        {
            LotPlaceDef[] places = Resources.LoadAll<LotPlaceDef>(LotPlaceDef.ResourcesFolder);
            Assert.IsNotEmpty(places);
            var lines = new List<string> { LotHere.TakeBoardWords, LotHere.HangBoardWords, LotHere.SetDownWords, LotHere.TurnWords, LotHere.NewWords, LotHere.PushWords, LotHere.NextWords };
            foreach (LotAct act in Enum.GetValues(typeof(LotAct))) lines.Add(act.IsNo() ? LotPictures.InTheBox(act) : LotHere.PlainWords(act));
            foreach (LotGoods goods in Enum.GetValues(typeof(LotGoods)))
                foreach (string begins in new[] { LotHere.TakeWords, LotHere.PutWords, LotHere.HangWords, LotHere.SowWords, LotHere.PullWords })
                    lines.Add(LotPictures.Joined(begins, LotPictures.NameOf(goods)));
            var rows = new List<string>();
            foreach (LotPlaceDef place in places)
            {
                foreach (LotPieceDef def in place.Lot.Start.Select(s => s.Piece).Concat(place.Lot.ToSetDown)) lines.Add(LotPictures.Joined(LotHere.ClearWords, def.Name));
                rows.AddRange(place.Lot.ToSetDown.Select(LotHere.RowWords));
            }
            rows.Add(LotHere.HeadWords(9999, 99999));
            CollectionAssert.IsEmpty(lines.Where(l => l.Length > HiddenHarbours.UI.InteractPopupLayout.MaxCharacters).Distinct(), "too long for the box beside him");
            CollectionAssert.IsEmpty(rows.Where(l => l.Length > HiddenHarbours.UI.InteractChooserLayout.MaxRowCharacters), "too long for the list");
        }

        [Test]
        public void TheMownGroundIsDrawnInManyWays()
        {
            foreach (LotPlaceDef place in Resources.LoadAll<LotPlaceDef>(LotPlaceDef.ResourcesFolder))
            {
                Assert.GreaterOrEqual(place.Art.Lawn.Distinct().Count(s => s != null), 4);
                Assert.GreaterOrEqual(place.Art.Spots.Distinct().Count(s => s != null), 3);
                CollectionAssert.AllItemsAreNotNull(place.Art.Lawn);
                CollectionAssert.AllItemsAreNotNull(place.Art.Spots);
            }
        }
    }
}
