using System;
using System.Collections.Generic;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;
using NUnit.Framework;

namespace HiddenHarbours.Tests.Economy
{
    /// <summary>The plan's first line, in small. Squares count from 0 at the back wall's left corner.</summary>
    internal static class FactoryBench
    {
        public const int Second = 1000;
        public const string Ann = "ann", Bea = "bea", Worker = "worker.one", Helper = "worker.two";

        public static readonly FactoryPieceSpec Tote = Piece(FactoryPieceKind.Tote, 1, 0, MouthSides.None, false, false, 0, 6);
        public static readonly FactoryPieceSpec Belt = Piece(FactoryPieceKind.Belt, 1, Second,
            MouthSides.Back | MouthSides.Left | MouthSides.Right, true, false);
        public static readonly FactoryPieceSpec Stand = Piece(FactoryPieceKind.CrateStand, 1, 0, MouthSides.All, false, false, 0, 4);
        public static readonly FactoryPieceSpec Crank = new FactoryPieceSpec("factorypiece.crank", FactoryPieceKind.Crank,
            1, 1, true, 4 * Second, MouthSides.None, false, true, 0, 1, 0, 60 * Second);
        public static readonly FactoryPieceSpec Trough = TroughOf(3 * Second);
        public static readonly FactoryPieceSpec Table = TableOf(4 * Second);

        public static FactoryPieceSpec TroughOf(int workMs)
            => Piece(FactoryPieceKind.WashTrough, 2, workMs, MouthSides.None, true, true, 1);
        public static FactoryPieceSpec TableOf(int workMs)
            => Piece(FactoryPieceKind.PackingTable, 2, workMs, MouthSides.Back, true, true, 0);

        private static FactoryPieceSpec Piece(FactoryPieceKind kind, int length, int workMs, MouthSides mouth, bool chute,
            bool stand, int standAlong = 0, int holds = 0)
            => new FactoryPieceSpec("factorypiece." + kind.ToString().ToLowerInvariant(), kind, length, 1, false, workMs,
                mouth, chute, stand, standAlong, stand ? 1 : 0, holds, 0);

        public static FactoryFloorSpec Floor(int cols = 12, int rows = 5, int room = 1000, int changeJobMs = 0)
            => new FactoryFloorSpec("factoryfloor.test", cols, rows, 50, 1, changeJobMs, room, Tote);

        public static FloorCell At(int col, int row) => new FloorCell(col, row);

        /// <summary>Trough, five belts, table, crate stand and crank, all in their places.</summary>
        public static FactoryFloor Line(int waiting = 100, int room = 1000, IEnumerable<FloorCell> doors = null, int changeJobMs = 0)
        {
            var floor = new FactoryFloor(Floor(room: room, changeJobMs: changeJobMs), waiting, doors);
            floor.Place(Trough, At(1, 1), Facing.Right);
            for (int col = 3; col <= 7; col++) floor.Place(Belt, At(col, 1), Facing.Right);
            floor.Place(Table, At(8, 1), Facing.Right);
            floor.Place(Stand, At(10, 1), Facing.Right);
            floor.Place(Crank, At(11, 0), Facing.Right);
            return floor;
        }

        public static FactoryPiece First(FactoryFloor floor, FactoryPieceKind kind)
        {
            for (int i = 0; i < floor.PieceCount; i++) if (floor.PieceAt(i).Kind == kind) return floor.PieceAt(i);
            return null;
        }

        public static FloorAnswer Ask(FactoryFloor floor, FloorOrderKind kind, string who, FactoryPiece piece = null,
            Facing way = Facing.Right) => floor.Do(new FloorOrder(kind, who, piece?.Id ?? 0, way));

        public static void Must(FactoryFloor floor, FloorOrderKind kind, string who, FactoryPiece piece = null,
            Facing way = Facing.Right)
            => Assert.That(Ask(floor, kind, who, piece, way), Is.EqualTo(FloorAnswer.Done), kind + " by " + who);

        public static void Pass(FactoryFloor floor, long ms) => floor.AdvanceTo(floor.NowMs + ms);

        /// <summary>Layers that have reached a crate, shipped or not.</summary>
        public static long Packed(FactoryFloor floor)
        {
            long total = (long)floor.CratesShipped * floor.LayersPerCrate;
            for (int i = 0; i < floor.PieceCount; i++)
                if (floor.PieceAt(i).Kind == FactoryPieceKind.CrateStand) total += floor.PieceAt(i).LayersHeld;
            return total;
        }

        /// <summary>Every square knows exactly the piece that covers it, and no two pieces share one.</summary>
        public static void AssertFloorIsSound(FactoryFloor floor)
        {
            var seen = new Dictionary<FloorCell, int>();
            for (int i = 0; i < floor.PieceCount; i++)
            {
                FactoryPiece piece = floor.PieceAt(i);
                for (int along = 0; along < piece.Spec.Length; along++)
                    for (int side = 0; side < piece.Spec.Depth; side++)
                    {
                        FloorCell cell = piece.Square(along, side);
                        Assert.That(floor.OnFloor(cell), Is.True, piece.Spec.Id + " hangs over the edge");
                        Assert.That(seen.ContainsKey(cell), Is.False, "two pieces on " + cell);
                        seen.Add(cell, piece.Id);
                    }
                Assert.That(piece.Kind != FactoryPieceKind.Tote || piece.TraysHere > 0, Is.True, "an empty tote was left");
            }
            for (int row = 0; row < floor.Spec.Rows; row++)
                for (int col = 0; col < floor.Spec.Cols; col++)
                {
                    int expected = seen.TryGetValue(At(col, row), out int id) ? id : 0;
                    Assert.That(floor.On(At(col, row))?.Id ?? 0, Is.EqualTo(expected), "square " + At(col, row));
                }
        }
    }

    /// <summary>Pushing, turning, landing, spilling and undoing.</summary>
    public sealed class FactoryFloorTests
    {
        private static FactoryFloor Open(params FloorCell[] doors)
        {
            var floor = new FactoryFloor(FactoryBench.Floor(), 0, doors);
            return floor;
        }

        private static void Take(FactoryFloor floor, string who) => FactoryBench.Must(floor, FloorOrderKind.TakeClipboard, who);

        [Test]
        public void PushedBeltComesHomeAndSaysSo()
        {
            var floor = FactoryBench.Line();
            var last = floor.On(FactoryBench.At(7, 1));
            floor.Enter(FactoryBench.Ann, FactoryBench.At(7, 3));
            Take(floor, FactoryBench.Ann);
            floor.Walked(FactoryBench.Ann, FactoryBench.At(7, 2));
            FactoryBench.Must(floor, FloorOrderKind.Grab, FactoryBench.Ann, last);
            FactoryBench.Must(floor, FloorOrderKind.Push, FactoryBench.Ann, null, Facing.Down);
            Assert.That(last.At, Is.EqualTo(FactoryBench.At(7, 2)));
            Assert.That(floor.FindPerson(FactoryBench.Ann).Cell, Is.EqualTo(FactoryBench.At(7, 3)), "a pull walks backwards");
            Assert.That(floor.On(FactoryBench.At(6, 1)).Next, Is.Null);

            long heard = floor.EventCount;
            FactoryBench.Must(floor, FloorOrderKind.Push, FactoryBench.Ann, null, Facing.Up);
            FactoryBench.Must(floor, FloorOrderKind.LetGo, FactoryBench.Ann);
            bool clunk = false;
            for (long i = heard; floor.TryReadEvent(i, out FloorEvent e); i++) clunk |= e.Kind == FloorEventKind.Joined && e.Piece == last.Id;
            Assert.That(clunk, Is.True);
            Assert.That(floor.On(FactoryBench.At(6, 1)).Next, Is.SameAs(last));
            Assert.That(last.Next, Is.SameAs(FactoryBench.First(floor, FactoryPieceKind.PackingTable)));
        }

        [Test]
        public void FourTurnsBringEveryPieceHome()
        {
            foreach (FactoryPieceSpec spec in new[] { FactoryBench.Belt, FactoryBench.Table, FactoryBench.Trough })
            {
                var floor = Open();
                var piece = floor.Place(spec, FactoryBench.At(5, 2), Facing.Right);
                floor.Enter(FactoryBench.Ann, FactoryBench.At(4, 1));
                Take(floor, FactoryBench.Ann);
                for (int i = 1; i <= 4; i++)
                {
                    FactoryBench.Must(floor, FloorOrderKind.Turn, FactoryBench.Ann, piece);
                    Assert.That(piece.Facing, Is.EqualTo((Facing)(i & 3)));
                    Assert.That(piece.At, Is.EqualTo(FactoryBench.At(5, 2)));
                    FactoryBench.AssertFloorIsSound(floor);
                }
            }
        }

        [Test]
        public void ForbiddenSquaresRefuseAndChangeNothing()
        {
            var floor = Open(FactoryBench.At(5, 1));
            var belt = floor.Place(FactoryBench.Belt, FactoryBench.At(5, 0), Facing.Right);
            floor.Place(FactoryBench.Belt, FactoryBench.At(6, 0), Facing.Right);
            floor.Enter(FactoryBench.Ann, FactoryBench.At(4, 1));
            floor.Enter(FactoryBench.Bea, FactoryBench.At(4, 0));
            Take(floor, FactoryBench.Ann);
            FactoryBench.Must(floor, FloorOrderKind.Grab, FactoryBench.Ann, belt);
            ulong before = floor.Fingerprint();
            Assert.That(FactoryBench.Ask(floor, FloorOrderKind.Push, FactoryBench.Ann, null, Facing.Up), Is.EqualTo(FloorAnswer.Wall));
            Assert.That(FactoryBench.Ask(floor, FloorOrderKind.Push, FactoryBench.Ann, null, Facing.Right), Is.EqualTo(FloorAnswer.PieceInTheWay));
            Assert.That(FactoryBench.Ask(floor, FloorOrderKind.Push, FactoryBench.Ann, null, Facing.Down), Is.EqualTo(FloorAnswer.DoorMark));
            Assert.That(FactoryBench.Ask(floor, FloorOrderKind.Push, FactoryBench.Ann, null, Facing.Left), Is.EqualTo(FloorAnswer.PersonInTheWay));
            Assert.That(floor.Fingerprint(), Is.EqualTo(before));
            floor.Walked(FactoryBench.Bea, FactoryBench.At(9, 3));
            Assert.That(floor.PushWouldBe(FactoryBench.Ann, Facing.Left), Is.EqualTo(FloorAnswer.Done), "the outline is whole again");
        }

        [Test]
        public void TheOutlineAlwaysTellsTheTruth()
        {
            var floor = FactoryBench.Line(doors: new[] { FactoryBench.At(6, 3), FactoryBench.At(0, 4) });
            floor.Enter(FactoryBench.Ann, FactoryBench.At(8, 2));
            Take(floor, FactoryBench.Ann);
            FactoryBench.Must(floor, FloorOrderKind.Grab, FactoryBench.Ann, FactoryBench.First(floor, FactoryPieceKind.PackingTable));
            var dice = new Random(4);
            for (int i = 0; i < 500; i++)
            {
                var way = (Facing)dice.Next(4);
                FloorAnswer shown = floor.PushWouldBe(FactoryBench.Ann, way);
                Assert.That(FactoryBench.Ask(floor, FloorOrderKind.Push, FactoryBench.Ann, null, way), Is.EqualTo(shown));
                FactoryBench.AssertFloorIsSound(floor);
            }
        }

        [Test]
        public void PullingNeedsRoomBehindYou()
        {
            var floor = Open();
            var belt = floor.Place(FactoryBench.Belt, FactoryBench.At(5, 1), Facing.Right);
            floor.Place(FactoryBench.Belt, FactoryBench.At(5, 3), Facing.Right);
            floor.Enter(FactoryBench.Ann, FactoryBench.At(5, 2));
            Take(floor, FactoryBench.Ann);
            FactoryBench.Must(floor, FloorOrderKind.Grab, FactoryBench.Ann, belt);
            Assert.That(FactoryBench.Ask(floor, FloorOrderKind.Push, FactoryBench.Ann, null, Facing.Down), Is.EqualTo(FloorAnswer.NoRoomToWalk));
        }

        [Test]
        public void TheCrankStaysWhereItIs()
        {
            var floor = FactoryBench.Line();
            var crank = FactoryBench.First(floor, FactoryPieceKind.Crank);
            floor.Enter(FactoryBench.Ann, FactoryBench.At(11, 1));
            Take(floor, FactoryBench.Ann);
            Assert.That(FactoryBench.Ask(floor, FloorOrderKind.Grab, FactoryBench.Ann, crank), Is.EqualTo(FloorAnswer.FixedInPlace));
            Assert.That(FactoryBench.Ask(floor, FloorOrderKind.Turn, FactoryBench.Ann, crank), Is.EqualTo(FloorAnswer.FixedInPlace));
        }

        [Test]
        public void GoodsOnAPushedPieceWaitInOneTote()
        {
            var floor = FactoryBench.Line();
            var table = FactoryBench.First(floor, FactoryPieceKind.PackingTable);
            floor.Enter(FactoryBench.Ann, FactoryBench.At(8, 3));
            floor.AddWorker(FactoryBench.Worker, FactoryBench.At(2, 3), FactoryBench.First(floor, FactoryPieceKind.WashTrough).Id);
            Wind(floor, 60);
            FactoryBench.Pass(floor, 40 * FactoryBench.Second);
            Assert.That(table.TraysHere, Is.EqualTo(1));
            long all = floor.TraysEverywhere();
            Take(floor, FactoryBench.Ann);
            floor.Walked(FactoryBench.Ann, FactoryBench.At(8, 2));
            FactoryBench.Must(floor, FloorOrderKind.Grab, FactoryBench.Ann, table);
            FactoryBench.Must(floor, FloorOrderKind.Push, FactoryBench.Ann, null, Facing.Down);
            var tote = FactoryBench.First(floor, FactoryPieceKind.Tote);
            Assert.That(tote, Is.Not.Null);
            Assert.That(tote.RinsedHeld, Is.EqualTo(1));
            Assert.That(table.TraysHere, Is.Zero);
            Assert.That(floor.TraysEverywhere(), Is.EqualTo(all));
            FactoryBench.Must(floor, FloorOrderKind.Push, FactoryBench.Ann, null, Facing.Up);
            Assert.That(table.At, Is.EqualTo(FactoryBench.At(8, 1)), "the tote keeps clear of the way back");
        }

        [Test]
        public void ATurnedBeltKeepsItsTray()
        {
            var floor = FactoryBench.Line();
            var belt = floor.On(FactoryBench.At(4, 1));
            floor.Enter(FactoryBench.Ann, FactoryBench.At(4, 2));
            floor.AddWorker(FactoryBench.Worker, FactoryBench.At(2, 3), FactoryBench.First(floor, FactoryPieceKind.WashTrough).Id);
            Wind(floor, 60);
            while (belt.Goods == FactoryGoods.None) FactoryBench.Pass(floor, 50);
            Take(floor, FactoryBench.Ann);
            FactoryBench.Must(floor, FloorOrderKind.Turn, FactoryBench.Ann, belt);
            Assert.That(belt.Goods, Is.EqualTo(FactoryGoods.RinsedTray));
            Assert.That(FactoryBench.First(floor, FactoryPieceKind.Tote), Is.Null);
        }

        [Test]
        public void TheSquareItLeavesIsTheLastResort()
        {
            var tight = new FactoryFloor(FactoryBench.Floor(3, 1), 0);
            var belt = tight.Place(FactoryBench.Belt, FactoryBench.At(0, 0), Facing.Right);
            tight.Enter(FactoryBench.Ann, FactoryBench.At(0, 1));
            tight.Enter(FactoryBench.Bea, FactoryBench.At(2, 0));
            GiveTray(tight, belt);
            Take(tight, FactoryBench.Ann);
            FactoryBench.Must(tight, FloorOrderKind.Grab, FactoryBench.Ann, belt);
            // The square it leaves is the only one free, and it is used rather than losing the tray.
            FactoryBench.Must(tight, FloorOrderKind.Push, FactoryBench.Ann, null, Facing.Right);
            Assert.That(tight.On(FactoryBench.At(0, 0)).Kind, Is.EqualTo(FactoryPieceKind.Tote));
            Assert.That(tight.TraysEverywhere(), Is.EqualTo(1));

        }

        [Test]
        public void GoodsWithNowhereToGoAreRememberedUntilThereIs()
        {
            var tight = new FactoryFloor(FactoryBench.Floor(3, 1), 0);
            var belt = tight.Place(FactoryBench.Belt, FactoryBench.At(0, 0), Facing.Right);
            tight.Place(FactoryBench.Belt, FactoryBench.At(1, 0), Facing.Right);
            GiveTray(tight, belt);
            tight.Enter(FactoryBench.Ann, FactoryBench.At(0, 1));
            tight.Enter(FactoryBench.Bea, FactoryBench.At(2, 0));
            FactoryBench.Must(tight, FloorOrderKind.PickUp, FactoryBench.Ann, belt);
            Assert.That(FactoryBench.Ask(tight, FloorOrderKind.SetDown, FactoryBench.Ann), Is.EqualTo(FloorAnswer.NoRoomForGoods));
            FactoryBench.Must(tight, FloorOrderKind.Leave, FactoryBench.Ann);
            Assert.That(tight.TraysEverywhere(), Is.EqualTo(1));
            tight.Walked(FactoryBench.Bea, FactoryBench.At(2, 1));
            Take(tight, FactoryBench.Bea);
            Assert.That(tight.On(FactoryBench.At(2, 0)).RinsedHeld, Is.EqualTo(1));
            Assert.That(tight.TraysEverywhere(), Is.EqualTo(1));
        }

        [Test]
        public void NoPieceStartsOnADoorMark()
        {
            var floor = Open(FactoryBench.At(0, 0));
            Assert.Throws<ArgumentException>(() => floor.Place(FactoryBench.Belt, FactoryBench.At(0, 0), Facing.Right));
        }

        [Test]
        public void UndoWalksBackThroughYourOwnMoves()
        {
            var floor = FactoryBench.Line();
            var belt = floor.On(FactoryBench.At(5, 1));
            floor.Enter(FactoryBench.Ann, FactoryBench.At(5, 2));
            Take(floor, FactoryBench.Ann);
            ulong start = Shape(floor);
            FactoryBench.Must(floor, FloorOrderKind.Turn, FactoryBench.Ann, belt);
            FactoryBench.Must(floor, FloorOrderKind.Grab, FactoryBench.Ann, belt);
            FactoryBench.Must(floor, FloorOrderKind.Push, FactoryBench.Ann, null, Facing.Down);
            FactoryBench.Must(floor, FloorOrderKind.Push, FactoryBench.Ann, null, Facing.Down);
            FactoryBench.Must(floor, FloorOrderKind.LetGo, FactoryBench.Ann);
            Assert.That(floor.MovesToUndo, Is.EqualTo(2), "one push is one move, however far");
            FactoryBench.Must(floor, FloorOrderKind.Undo, FactoryBench.Ann);
            Assert.That(belt.At, Is.EqualTo(FactoryBench.At(5, 1)));
            Assert.That(belt.Facing, Is.EqualTo(Facing.Down));
            FactoryBench.Must(floor, FloorOrderKind.Undo, FactoryBench.Ann);
            Assert.That(Shape(floor), Is.EqualTo(start));
            Assert.That(FactoryBench.Ask(floor, FloorOrderKind.Undo, FactoryBench.Ann), Is.EqualTo(FloorAnswer.NothingToUndo));
        }

        [Test]
        public void UndoMovesYouOutOfTheWay()
        {
            var floor = Open();
            var belt = floor.Place(FactoryBench.Belt, FactoryBench.At(5, 2), Facing.Right);
            floor.Enter(FactoryBench.Ann, FactoryBench.At(4, 2));
            Take(floor, FactoryBench.Ann);
            FactoryBench.Must(floor, FloorOrderKind.Grab, FactoryBench.Ann, belt);
            FactoryBench.Must(floor, FloorOrderKind.Push, FactoryBench.Ann, null, Facing.Right);
            Assert.That(floor.FindPerson(FactoryBench.Ann).Cell, Is.EqualTo(FactoryBench.At(5, 2)));
            FactoryBench.Must(floor, FloorOrderKind.Undo, FactoryBench.Ann);
            Assert.That(belt.At, Is.EqualTo(FactoryBench.At(5, 2)));
            Assert.That(floor.CanWalk(floor.FindPerson(FactoryBench.Ann).Cell), Is.True);
        }

        [Test]
        public void HangingUpTheClipboardForgetsTheMoves()
        {
            var floor = FactoryBench.Line();
            floor.Enter(FactoryBench.Ann, FactoryBench.At(5, 2));
            Take(floor, FactoryBench.Ann);
            FactoryBench.Must(floor, FloorOrderKind.Turn, FactoryBench.Ann, floor.On(FactoryBench.At(5, 1)));
            FactoryBench.Must(floor, FloorOrderKind.HangClipboard, FactoryBench.Ann);
            Take(floor, FactoryBench.Ann);
            Assert.That(FactoryBench.Ask(floor, FloorOrderKind.Undo, FactoryBench.Ann), Is.EqualTo(FloorAnswer.NothingToUndo));
        }

        [Test]
        public void OneClipboardOneHolderOnePusher()
        {
            var floor = FactoryBench.Line();
            var belt = floor.On(FactoryBench.At(5, 1));
            floor.Enter(FactoryBench.Ann, FactoryBench.At(5, 2));
            floor.Enter(FactoryBench.Bea, FactoryBench.At(6, 2));
            Assert.That(FactoryBench.Ask(floor, FloorOrderKind.Turn, FactoryBench.Bea, belt), Is.EqualTo(FloorAnswer.NeedsClipboard));
            Take(floor, FactoryBench.Ann);
            Assert.That(FactoryBench.Ask(floor, FloorOrderKind.TakeClipboard, FactoryBench.Bea), Is.EqualTo(FloorAnswer.SomeoneHasClipboard));
            Assert.That(FactoryBench.Ask(floor, FloorOrderKind.Grab, FactoryBench.Bea, belt), Is.EqualTo(FloorAnswer.NeedsClipboard));
            FactoryBench.Must(floor, FloorOrderKind.Grab, FactoryBench.Ann, belt);
            Assert.That(FactoryBench.Ask(floor, FloorOrderKind.PickUp, FactoryBench.Bea, belt), Is.EqualTo(FloorAnswer.HeldBySomeone));
            FactoryBench.Must(floor, FloorOrderKind.Leave, FactoryBench.Ann);
            Assert.That(floor.ClipboardHolder, Is.Null, "it goes back to its nail");
            Assert.That(belt.Pusher, Is.Null);
            Take(floor, FactoryBench.Bea);
        }

        [Test]
        public void WhatALeaverCarriedStays()
        {
            var floor = FactoryBench.Line();
            floor.Enter(FactoryBench.Ann, FactoryBench.At(4, 2));
            GiveTray(floor, floor.On(FactoryBench.At(4, 1)));
            FactoryBench.Must(floor, FloorOrderKind.PickUp, FactoryBench.Ann, floor.On(FactoryBench.At(4, 1)));
            long all = floor.TraysEverywhere();
            FactoryBench.Must(floor, FloorOrderKind.Leave, FactoryBench.Ann);
            Assert.That(floor.TraysEverywhere(), Is.EqualTo(all));
            Assert.That(FactoryBench.First(floor, FactoryPieceKind.Tote).RinsedHeld, Is.EqualTo(1));
        }

        /// <summary>
        /// Two people and two workers do ten thousand things at random. Nothing is lost or doubled, no two
        /// pieces ever share a square, refusals change nothing, and the same orders give the same floor.
        /// </summary>
        [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)] [TestCase(6)] [TestCase(7)] [TestCase(8)]
        public void NothingIsEverLostOrDoubled(int seed)
        {
            FactoryFloor often = Busy(), once = Busy();
            var dice = new Random(seed);
            var kinds = (FloorOrderKind[])Enum.GetValues(typeof(FloorOrderKind));
            int done = 0, totes = 0;
            for (int i = 0; i < 10000; i++)
            {
                string who = dice.Next(2) == 0 ? FactoryBench.Ann : FactoryBench.Bea;
                if (often.FindPerson(who) == null)
                {
                    often.Enter(who, FactoryBench.At(0, 5)); once.Enter(who, FactoryBench.At(0, 5));
                }
                long until = often.NowMs + dice.Next(40) * 50;
                while (often.NowMs < until) often.AdvanceTo(Math.Min(until, often.NowMs + 50));
                once.AdvanceTo(until);
                var cell = FactoryBench.At(dice.Next(12), dice.Next(6));
                if (dice.Next(3) == 0 && often.CanWalk(cell)) { often.Walked(who, cell); once.Walked(who, cell); }
                var kind = kinds[dice.Next(kinds.Length)];
                if (kind == FloorOrderKind.Leave && dice.Next(20) != 0) kind = FloorOrderKind.Push;
                if (kind == FloorOrderKind.HangClipboard && dice.Next(3) != 0) kind = FloorOrderKind.Push;
                FactoryPiece near = Nearest(often, often.FindPerson(who).Cell, dice);
                var order = new FloorOrder(kind, who, near.Id, (Facing)dice.Next(4));
                long all = often.TraysEverywhere();
                ulong before = often.Fingerprint();
                FloorAnswer answer = often.Do(order);
                Assert.That(once.Do(order), Is.EqualTo(answer));
                if (answer == FloorAnswer.Done) done++;
                else if (kind != FloorOrderKind.Undo) Assert.That(often.Fingerprint(), Is.EqualTo(before), kind + " refused with " + answer);
                Assert.That(often.TraysEverywhere(), Is.EqualTo(all), kind + " at order " + i);
                Assert.That(once.Fingerprint(), Is.EqualTo(often.Fingerprint()), "order " + i);
                FactoryBench.AssertFloorIsSound(often);
                if (FactoryBench.First(often, FactoryPieceKind.Tote) != null) totes++;
            }
            Assert.That(often.TraysEverywhere(), Is.EqualTo(5000));
            Assert.That(done, Is.GreaterThan(1000), "the trial must really do things");
            Assert.That(totes, Is.GreaterThan(100), "and really spill some");
        }

        [Test]
        public void TapsHoldsAndTheFirstPress()
        {
            var button = new TapOrHold(0.2f);
            Assert.That(button.Read(true, false, 0.02f), Is.EqualTo(PressRead.None));
            Assert.That(button.Read(false, false, 0.02f), Is.EqualTo(PressRead.Tap));
            Assert.That(button.Read(false, false, 0.02f), Is.EqualTo(PressRead.None));

            button.Read(true, false, 0.02f);
            Assert.That(button.Read(true, false, 0.1f), Is.EqualTo(PressRead.None));
            Assert.That(button.Read(true, false, 0.1f), Is.EqualTo(PressRead.HoldBegan));
            Assert.That(button.Read(true, false, 5f), Is.EqualTo(PressRead.None));
            Assert.That(button.Read(false, false, 0.02f), Is.EqualTo(PressRead.HoldEnded));

            Assert.That(button.Read(true, true, 0.02f), Is.EqualTo(PressRead.HoldBegan), "walking with it down pushes at once");
            button.Read(false, false, 0.02f);

            button.Reset(true);   // this very press took the clipboard
            Assert.That(button.Read(true, true, 1f), Is.EqualTo(PressRead.None));
            Assert.That(button.Read(false, false, 0.02f), Is.EqualTo(PressRead.None));
            button.Read(true, false, 0.02f);
            Assert.That(button.Read(false, false, 0.02f), Is.EqualTo(PressRead.Tap));
        }

        private static FactoryFloor Busy()
        {
            var floor = FactoryBench.Line(5000, 3, new[] { FactoryBench.At(6, 3) }, 1500);
            floor.AddWorker(FactoryBench.Worker, FactoryBench.At(0, 3));
            floor.AddWorker(FactoryBench.Helper, FactoryBench.At(0, 4));
            floor.Enter(FactoryBench.Ann, FactoryBench.At(4, 3));
            floor.Enter(FactoryBench.Bea, FactoryBench.At(9, 3));
            return floor;
        }

        private static FactoryPiece Nearest(FactoryFloor floor, FloorCell cell, Random dice)
        {
            FactoryPiece best = floor.PieceAt(dice.Next(floor.PieceCount));
            for (int i = 0; i < floor.PieceCount; i++)
            {
                FactoryPiece piece = floor.PieceAt(i);
                if (Math.Abs(piece.At.Col - cell.Col) <= 1 && Math.Abs(piece.At.Row - cell.Row) <= 1 && dice.Next(2) == 0) best = piece;
            }
            return best;
        }

        private static ulong Shape(FactoryFloor floor)
        {
            ulong hash = 17;
            for (int i = 0; i < floor.PieceCount; i++)
            {
                FactoryPiece p = floor.PieceAt(i);
                hash = unchecked(hash * 31 + (ulong)(p.Id * 1000 + p.At.Col * 100 + p.At.Row * 10 + (int)p.Facing));
            }
            return hash;
        }

        private static void GiveTray(FactoryFloor floor, FactoryPiece belt) => floor.StartWith(belt, FactoryGoods.RinsedTray);

        internal static void Wind(FactoryFloor floor, int seconds) => floor.StartWound(seconds * FactoryBench.Second);
    }
}
