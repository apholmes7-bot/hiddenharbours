using System;
using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;
using HiddenHarbours.Economy.OwnLot;
using HiddenHarbours.Tests.Support;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.Economy
{
    /// <summary>The rough lot: grass, things cleared in four steps, the camper's outside, gate and firewood.</summary>
    public sealed class RundownLotTests
    {
        private const string Folder = "Assets/_Project/Data/OwnLot/";
        private static readonly LotFeel Hands = new LotFeel { ReachSeconds = 0.34f, BackSeconds = 0.36f, StrokeLands = 0.6f, DoorSeconds = 0.6f, NoSeconds = 1f };
        private static readonly FactoryFeel Feel = new FactoryFeel
            { WalkSpeed = 3f, RunSpeed = 5.5f, LoadedWalk = 1f, PushSeconds = 0.26f, PushDelay = 0.1f, HomePause = 0.35f, SquarePause = 0.12f, BodyHalf = 0.28f };

        private static OwnLotDef Def() => AssetDatabase.LoadAssetAtPath<OwnLotDef>(Folder + "RundownLot.asset");
        private static LotPieceDef Piece(string file) => AssetDatabase.LoadAssetAtPath<LotPieceDef>(Folder + file + ".asset");
        private static List<LotThing> Things(Lot lot) => Enumerable.Range(0, lot.ThingCount).Select(lot.ThingAt).ToList();
        private static LotThing At(Lot lot, int col, int row) => lot.Find(lot.Floor.On(new FloorCell(col, row)).Id);

        private static LotThing Loosen(Lot lot, LotThing thing)
        {
            while (!thing.IsLoose) Assert.That(lot.Do(thing), Is.EqualTo(LotAct.Clear));
            return thing;
        }

        /// <summary>Cut these squares and carry all their hay to the heap.</summary>
        private static void Bare(Lot lot, params FloorCell[] cells)
        {
            foreach (FloorCell cell in cells)
            {
                if (lot.Grass.At(cell, lot.Day) >= GrassStage.Low) lot.DoGround(cell, Facing.Up);
                while (lot.Grass.HayAt(cell))
                {
                    Assert.That(lot.DoGround(cell, Facing.Up), Is.EqualTo(LotAct.Gather));
                    if (lot.Carrying != LotGoods.None) lot.Do(lot.First(LotKind.HeapCorner));
                }
            }
        }

        // ---- the data ----

        [Test]
        public void EverythingStandsAndEverythingIsDrawn()
        {
            OwnLotDef def = Def();
            var lot = new Lot(def);
            Assert.That(lot.Floor.PieceCount, Is.EqualTo(def.Start.Count));
            foreach (LotPieceDef it in def.Start.Select(it => it.Piece).Concat(def.ToSetDown).Distinct())
            {
                Assert.That(it.Picture.IsDrawn, Is.True, it.Id);
                foreach (LotPicture.State state in it.Picture.States)
                    Assert.That(state.Cells.Length == 1 || state.Cells.Length == 8 ? state.Cells : null, Is.Not.Null.And.No.Member(null), it.Id + " " + state.Name);
                if (!it.IsHeap) continue;
                foreach (string step in new[] { "whole", "half", "loose", "gone", "carried" }) Assert.That(it.Picture.Has(step), Is.True, it.Id + " " + step);
            }
        }

        /// <summary>One square a use needs has to be free on the first morning, or grass or something to clear lies there.</summary>
        [Test]
        public void EverythingUsedHasASquareToStandOn()
        {
            var lot = new Lot(Def());
            foreach (LotThing thing in Things(lot))
            {
                List<FreeSquare> free = thing.Def.Needs.Free;
                if (thing.Kind == LotKind.StoneHeap) { Assert.That(free, Is.Empty); continue; }
                Assert.That(free, Is.Not.Empty, thing.Def.Id);
                bool Stands(FreeSquare it)
                {
                    FloorCell cell = thing.Piece.Square(it.Along, it.Side);
                    FactoryPiece on = lot.Floor.On(cell);
                    return cell.Row == lot.Def.Rows || lot.Floor.OnFloor(cell) && (on == null || lot.Find(on.Id).Def.IsHeap);
                }
                Assert.That(free.Any(Stands), Is.True, thing.Def.Id);
                foreach (FreeSquare it in free)
                    Assert.That(it.Along >= 0 && it.Along < thing.Def.Length && it.Side >= 0 && it.Side < thing.Def.Depth, Is.False, thing.Def.Id + " is stood on");
            }
        }

        // ---- clearing ----

        [Test]
        public void AStumpBlocksUntilItLiesLooseAndLeavesOnlyByHand()
        {
            var lot = new Lot(Def());
            LotThing stump = At(lot, 6, 5);
            var cell = new FloorCell(6, 5);
            Assert.That(stump.Step, Is.EqualTo(LotStep.Whole));
            for (int i = 0; i < stump.Def.Strokes / 2; i++) lot.Do(stump);
            Assert.That(stump.Step, Is.EqualTo(LotStep.Half));
            Assert.That(lot.Floor.CanWalk(cell), Is.False);
            Loosen(lot, stump);
            Assert.That(lot.Floor.CanWalk(cell), Is.True);
            Assert.That(lot.Find(stump.Id), Is.SameAs(stump), "it lies there until somebody lifts it");
            Assert.That(lot.Do(stump), Is.EqualTo(LotAct.Take));
            Assert.That(lot.Carrying, Is.EqualTo(LotGoods.Stump));
            Assert.That(lot.Floor.On(cell), Is.Null);
            Assert.That(lot.Patches.Count, Is.EqualTo(1));
            Assert.That(lot.WouldDo(lot.First(LotKind.StoreBox)), Is.EqualTo(LotAct.NotHere), "not among the food");
            Assert.That(lot.Do(lot.First(LotKind.HeapCorner)), Is.EqualTo(LotAct.PutIn));
            Assert.That(lot.Carrying, Is.EqualTo(LotGoods.None));
        }

        [Test]
        public void WhatBlocksIsWhatWasDecided()
        {
            var walkable = new Dictionary<string, bool[]>
            {
                ["Stump"] = new[] { false, false, true }, ["StoneLarge"] = new[] { false, false, true }, ["RustedBarrel"] = new[] { false, false, true },
                ["RottenFence"] = new[] { false, false, true }, ["Alder"] = new[] { false, false, false }, ["Bramble"] = new[] { false, false, false },
                ["StonesSmall"] = new[] { true, true, true }, ["OldNet"] = new[] { true, true, true }
            };
            var lot = new Lot(Def());
            foreach (KeyValuePair<string, bool[]> it in walkable)
            {
                LotThing thing = Things(lot).First(other => other.Def == Piece(it.Key));
                for (int step = 0; step < 3; step++)
                {
                    while ((int)thing.Step < step) { if (lot.StrokesLeft == 0) lot.Sleep(); lot.Do(thing); }
                    Assert.That(lot.Floor.CanWalk(thing.Piece.At), Is.EqualTo(it.Value[step]), it.Key + " " + thing.Step);
                }
            }
        }

        [Test]
        public void OldBoardsCountOnlyOnceTheyAreOnTheHeap()
        {
            var lot = new Lot(Def());
            int had = lot.Boards;
            lot.Do(Loosen(lot, At(lot, 7, 9)));
            Assert.That(lot.Boards, Is.EqualTo(had));
            lot.Do(lot.First(LotKind.HeapCorner));
            Assert.That(lot.Boards, Is.EqualTo(had + Piece("RottenFence").CarriedCount));
        }

        [Test]
        public void ABushBecomesFirewoodOnTheChoppingBlock()
        {
            var lot = new Lot(Def());
            lot.Do(Loosen(lot, At(lot, 10, 4)));
            LotThing heap = lot.First(LotKind.HeapCorner);
            lot.Do(heap);
            Bare(lot, new FloorCell(5, 3));
            Assert.That(lot.SetDown(Piece("ChopBlock"), new FloorCell(5, 3), Facing.Right, out LotThing block), Is.EqualTo(LotAct.None));
            Assert.That(lot.Do(heap), Is.EqualTo(LotAct.Take), "hay stays where it is; brushwood comes back");
            Assert.That(lot.Carrying, Is.EqualTo(LotGoods.Brushwood));
            Assert.That(lot.Do(block), Is.EqualTo(LotAct.PutIn));
            Assert.That(lot.Do(block), Is.EqualTo(LotAct.Chop));
            Assert.That(block.Count(LotGoods.Firewood), Is.GreaterThan(0));
        }

        // ---- grass ----

        [Test]
        public void GrassIsCutThreeSquaresAtATimeAndComesBack()
        {
            OwnLotDef def = Def();
            var lot = new Lot(def);
            var cell = new FloorCell(6, 6);
            Assert.That(lot.Grass.At(cell, 0), Is.GreaterThanOrEqualTo(GrassStage.Low));
            Assert.That(lot.WouldDoGround(cell), Is.EqualTo(LotAct.Mow));
            int arms = lot.StrokesLeft;
            lot.DoGround(cell, Facing.Up);
            Assert.That(lot.StrokesLeft, Is.EqualTo(arms - 1));
            for (int col = 5; col <= 7; col++) Assert.That(lot.Grass.At(new FloorCell(col, 6), 0), Is.EqualTo(GrassStage.Bare));
            var seen = new List<GrassStage>();
            for (int day = 0; day <= def.GrassNights[^1]; day++) { GrassStage now = lot.Grass.At(cell, day); if (seen.Count == 0 || seen[^1] != now) seen.Add(now); }
            Assert.That(seen, Is.EqualTo((GrassStage[])Enum.GetValues(typeof(GrassStage))));
        }

        [Test]
        public void NothingIsSetDownInTallGrassAndNothingGrowsUnderAThing()
        {
            var lot = new Lot(Def());
            var at = new FloorCell(7, 6);
            Assert.That(lot.Grass.At(at, 0), Is.GreaterThanOrEqualTo(GrassStage.Middle), "this square is rough on the first morning");
            Assert.That(lot.CanSetDown(Piece("Fence"), at, Facing.Right), Is.EqualTo(LotAct.GrassInTheWay));
            lot.DoGround(at, Facing.Up);
            Assert.That(lot.CanSetDown(Piece("Fence"), at, Facing.Right), Is.EqualTo(LotAct.GrassInTheWay), "the hay lies there");
            while (lot.Grass.HayAt(at)) lot.DoGround(at, Facing.Up);
            Assert.That(lot.SetDown(Piece("Fence"), at, Facing.Right, out _), Is.EqualTo(LotAct.None));
            for (int night = 0; night < 15; night++) lot.Sleep();
            Assert.That(lot.Grass.At(at, lot.Day), Is.EqualTo(GrassStage.Bare));
            Assert.That(lot.Grass.At(new FloorCell(6, 6), lot.Day), Is.EqualTo(GrassStage.Tall));
        }

        // ---- camper and gate ----

        [Test]
        public void TheCamperIsScrubbedThenPaintedForCoins()
        {
            var lot = new Lot(Def());
            LotThing camper = lot.First(LotKind.Camper);
            Assert.That(lot.WouldDo(camper), Is.EqualTo(LotAct.Sleep));
            while (camper.Tended == 0) Assert.That(lot.Do(camper, false), Is.EqualTo(LotAct.Wash));
            int coins = lot.Coins;
            while (camper.Tended == 1) Assert.That(lot.Do(camper, false), Is.EqualTo(LotAct.Paint));
            Assert.That(coins - lot.Coins, Is.EqualTo(camper.Def.PaintCoins), "one tin, bought once");
            Assert.That(lot.WouldDo(camper, false), Is.EqualTo(LotAct.None));
        }

        [Test]
        public void AGateIsWalkedThroughOnlyWhileOpen()
        {
            var lot = new Lot(Def());
            var at = new FloorCell(5, 3);
            Bare(lot, at, new FloorCell(5, 4));
            Assert.That(lot.SetDown(Piece("Gate"), at, Facing.Down, out LotThing gate), Is.EqualTo(LotAct.None));
            Assert.That(lot.Floor.CanWalk(at), Is.False);
            // It swings over the squares behind it; the lamp post stands on one of them.
            Assert.That(lot.Floor.On(gate.Piece.Square(0, -1)), Is.Not.Null);
            Assert.That(lot.Do(gate), Is.EqualTo(LotAct.NoRoom));
        }

        // ---- through the buttons ----

        private static Lot TwoDays(int heading, float step, out float seconds)
        {
            OwnLotDef def = Def();
            var lot = new Lot(def);
            var walker = new FactoryWalker(lot.Floor, "tester", new FloorCell(def.Doorstep.x, def.Doorstep.y), new FloorCell(def.Nail.x, def.Nail.y), Feel, def.HoldSeconds, LotGrey.FrameOf(def, heading));
            var hands = new LotHands(lot, Hands);
            walker.Hands = hands;
            var routine = new LotRoutine(lot, walker, hands);
            double time = lot.Now;
            using IEnumerator<FactoryButtons> round = routine.TwoRoughDays().GetEnumerator();
            for (bool more = true; more;)
            {
                FactoryButtons b = routine.Next(round, step, out more);
                if (hands.Asleep) { lot.Sleep(); time = lot.Now; hands.WakeUp(); continue; }
                walker.Step(b, step);
                time += step * LotNight.Hour / def.SecondsAnHour;
                lot.AdvanceTo((long)time);
            }
            seconds = routine.Seconds;
            return lot;
        }

        [Test]
        public void TwoRoughDaysAreTheSameWorkAtEveryHeading()
        {
            Lot straight = TwoDays(0, 1f / 60f, out float seconds);
            TestContext.WriteLine("two days in " + seconds.ToString("0") + " s");
            Assert.That(straight.First(LotKind.Camper).Tended, Is.EqualTo(2));
            Assert.That(straight.Built, Is.EqualTo(5));
            for (int heading = 1; heading < FloorFrame.Headings; heading++)
            {
                Lot other = TwoDays(heading, 1f / 60f, out _);
                Assert.That(Things(other).Select(it => it.Def.Id + it.Piece.At.Col + "," + it.Piece.At.Row), Is.EqualTo(Things(straight).Select(it => it.Def.Id + it.Piece.At.Col + "," + it.Piece.At.Row)), "heading " + heading);
                Assert.That(other.Boards, Is.EqualTo(straight.Boards));
                Assert.That(other.First(LotKind.Gate).Open, Is.True);
            }
        }

        // ---- everything stays within reach ----

        private const string Me = "tester";

        private static readonly List<OwnLotDef> Copies = new List<OwnLotDef>();

        [TearDown]
        public void Tidy()
        {
            foreach (OwnLotDef copy in Copies) UnityEngine.Object.DestroyImmediate(copy);
            Copies.Clear();
        }

        private static Lot Rich(string file)
        {
            OwnLotDef def = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<OwnLotDef>(Folder + file + ".asset"));
            Copies.Add(def);
            def.FirstBoards = def.FirstCoins = 9999;
            def.GrassNights = new int[0];
            var lot = new Lot(def);
            lot.Floor.Enter(Me, new FloorCell(def.Doorstep.x, def.Doorstep.y));
            Assert.That(lot.Floor.Do(new FloorOrder(FloorOrderKind.TakeClipboard, Me)), Is.EqualTo(FloorAnswer.Done));
            return lot;
        }

        /// <summary>The bed's door, the clipboard's nail and everything that stands here.</summary>
        private static List<int> InReach(Lot lot)
        {
            var all = Things(lot).Select(it => it.Id).Where(lot.Floor.Room.Reached).ToList();
            for (int spot = -2; spot >= -3; spot--) if (lot.Floor.Room.SpotReached(spot)) all.Add(spot);
            return all;
        }

        [TestCase("CamperTestLot"), TestCase("RundownLot")]
        public void EverythingIsWithinReachOnTheFirstMorning(string file)
        {
            Lot lot = Rich(file);
            Assert.That(Things(lot).Where(it => !lot.Floor.Room.Reached(it.Id)).Select(it => it.Def.Id), Is.Empty);
            Assert.That(lot.Floor.Room.SpotReached(-2) && lot.Floor.Room.SpotReached(-3), Is.True, "bed and clipboard");
        }

        [Test]
        public void NothingIsSetDownWhereItCutsSomethingOff()
        {
            Lot lot = Rich("RundownLot");
            LotPieceDef rack = Piece("DryingRack"), barrel = Piece("RainBarrel");
            // The table at the gate is worked from the square behind it.
            Assert.That(lot.SetDown(barrel, new FloorCell(10, 8), Facing.Right, out _), Is.EqualTo(LotAct.BlocksTheWay));
            Assert.That(lot.Coins + lot.Boards, Is.EqualTo(2 * 9999), "a no costs nothing");
            Assert.That(lot.SetDown(rack, new FloorCell(5, 8), Facing.Right, out _), Is.EqualTo(LotAct.BlocksTheWay), "the old fence lies where its own front would be");
            Assert.That(lot.SetDown(rack, new FloorCell(7, 6), Facing.Right, out LotThing stands), Is.EqualTo(LotAct.None));
            Assert.That(lot.SetDown(barrel, new FloorCell(8, 7), Facing.Right, out _), Is.EqualTo(LotAct.BlocksTheWay), "that is the front of the rack");
            Assert.That(lot.Floor.Room.Reached(stands.Id), Is.True);
        }

        [Test]
        public void APushAndATurnAreRefusedForTheSameReason()
        {
            Lot lot = Rich("RundownLot");
            Assert.That(lot.SetDown(Piece("RainBarrel"), new FloorCell(9, 6), Facing.Right, out LotThing barrel), Is.EqualTo(LotAct.None));
            FloorAnswer Ask(FloorOrderKind kind, Facing way = Facing.Right) => lot.Floor.Do(new FloorOrder(kind, Me, barrel.Id, way));
            lot.Floor.Walked(Me, new FloorCell(8, 6));
            Assert.That(Ask(FloorOrderKind.Grab), Is.EqualTo(FloorAnswer.Done));
            Assert.That(Ask(FloorOrderKind.Push, Facing.Down), Is.EqualTo(FloorAnswer.Done));
            Assert.That(Ask(FloorOrderKind.Push, Facing.Down), Is.EqualTo(FloorAnswer.BlocksTheWay), "its own front would be the table");
            Assert.That(barrel.Piece.At, Is.EqualTo(new FloorCell(9, 7)));
            Ask(FloorOrderKind.LetGo);
            Assert.That(Ask(FloorOrderKind.Turn), Is.EqualTo(FloorAnswer.Done));
            Assert.That(Ask(FloorOrderKind.Turn), Is.EqualTo(FloorAnswer.Done));
            Assert.That(Ask(FloorOrderKind.Turn), Is.EqualTo(FloorAnswer.BlocksTheWay), "its front would be the stone");
            Assert.That(Lot.WhyNot(FloorAnswer.BlocksTheWay), Is.EqualTo(LotAct.BlocksTheWay));
        }

        [Test]
        public void NothingStandsUnderTheLeafOfAnOpenGate()
        {
            Lot lot = Rich("RundownLot");
            Assert.That(lot.SetDown(Piece("Gate"), new FloorCell(4, 6), Facing.Right, out LotThing gate), Is.EqualTo(LotAct.None));
            FloorCell behind = gate.Piece.Square(0, -1);
            Assert.That(lot.Floor.On(behind), Is.Null);
            Assert.That(lot.Do(gate), Is.EqualTo(LotAct.OpenGate));
            Assert.That(lot.CanSetDown(Piece("Fence"), behind, Facing.Right), Is.EqualTo(LotAct.DoesNotFit));
            Assert.That(lot.Do(gate), Is.EqualTo(LotAct.ShutGate));
            Assert.That(lot.CanSetDown(Piece("Fence"), behind, Facing.Right), Is.EqualTo(LotAct.None), "there is a way round it here");
        }

        /// <summary>Hundreds of things set down, pushed, turned and undone by chance: whatever was reached before is reached after.</summary>
        [TestCase("CamperTestLot"), TestCase("RundownLot")]
        public void NoActOfTheHandsEverCutsAnythingOff(string file)
        {
            var chance = new System.Random(7);
            int refused = 0, pushed = 0;
            for (int round = 0; round < 12; round++)
            {
                Lot lot = Rich(file);
                FactoryFloor floor = lot.Floor;
                for (int act = 0; act < 80; act++)
                {
                    List<int> before = InReach(lot);
                    if (chance.Next(3) > 0)
                    {
                        LotPieceDef it = lot.Def.ToSetDown[chance.Next(lot.Def.ToSetDown.Count)];
                        LotAct answer = lot.SetDown(it, new FloorCell(chance.Next(lot.Def.Cols), chance.Next(lot.Def.Rows)), (Facing)chance.Next(4), out LotThing made);
                        if (made != null) Assert.That(floor.Room.Reached(made.Id), Is.True, it.Id);
                        if (answer == LotAct.BlocksTheWay || answer == LotAct.ShutsYouIn) refused++;
                    }
                    else
                    {
                        List<LotThing> loose = Things(lot).Where(it => !it.Def.Fixed).ToList();
                        LotThing thing = loose[chance.Next(loose.Count)];
                        if (thing.Kind == LotKind.Gate) lot.Do(thing);
                        var beside = (Facing)chance.Next(4);
                        FloorCell stand = thing.Piece.At.Step(beside);
                        if (!floor.CanWalk(stand) || !floor.Room.CanReach(stand)) continue;
                        floor.Walked(Me, stand);
                        if (floor.Do(new FloorOrder(FloorOrderKind.Grab, Me, thing.Id)) != FloorAnswer.Done) continue;
                        for (int i = 0; i < 3; i++) if (floor.Do(new FloorOrder(FloorOrderKind.Push, Me, 0, (Facing)chance.Next(4))) == FloorAnswer.Done) pushed++;
                        floor.Do(new FloorOrder(FloorOrderKind.LetGo, Me));
                        floor.Do(new FloorOrder(chance.Next(3) == 0 ? FloorOrderKind.Undo : FloorOrderKind.Turn, Me, thing.Id));
                    }
                    Assert.That(before.Except(InReach(lot)), Is.Empty, file + " round " + round + " act " + act);
                    FloorCell feet = floor.FindPerson(Me).Cell;
                    Assert.That(floor.Room.CanReach(feet) || floor.On(feet) != null && floor.On(feet).WalkedOver, Is.True, "shut in");
                }
            }
            Assert.That(refused, Is.GreaterThan(10));
            Assert.That(pushed, Is.GreaterThan(100));
        }
    }
}
