using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using HiddenHarbours.Core.Placing;
using NUnit.Framework;

namespace HiddenHarbours.Tests.EditMode.Placing
{
    /// <summary>Can people get to it? The rooms here are the ones the art is drawn with. Row 0 is the back wall.</summary>
    public sealed class PlacingRoomTests
    {
        private static FreeSquare Work(int along, int side, int anyOf = 0) => new FreeSquare(FreeUse.Work, along, side, anyOf);

        private static readonly PlaceShape
            Scale = new PlaceShape("scale", 3, 3, free: new[] { Work(1, 2) }),
            Belt = new PlaceShape("belt", 1, 1, PassRule.Blocks, true, new[]
                { new FreeSquare(FreeUse.Mend, 0, 1, 1), new FreeSquare(FreeUse.Mend, 0, -1, 1, Facing.Down) }),
            Step = new PlaceShape("step", 1, 1, PassRule.StepOver),
            Fillet = new PlaceShape("fillet", 3, 2, free: new[] { Work(0, 2), Work(2, 2) }),
            Pack = new PlaceShape("pack", 4, 2, free: new[] { Work(2, 2), Work(3, 2) }),
            Crank = new PlaceShape("crank", 1, 1, free: new[] { Work(0, 1) }),
            Ice = new PlaceShape("ice", 2, 1, free: new[] { Work(0, 1, 1), Work(1, 1, 1) }),
            Filler = new PlaceShape("filler", 2, 2, free: new[] { Work(1, 2) }),
            Closer = new PlaceShape("closer", 2, 1, free: new[] { Work(1, 1) }),
            Cooker = new PlaceShape("cooker", 3, 2, free: new[] { Work(1, 2) }),
            Table = new PlaceShape("table", 2, 1, free: new[] { Work(0, 1) }),
            Box = new PlaceShape("box", 1, 1),
            Mat = new PlaceShape("mat", 1, 1, PassRule.Open),
            TableForTwo = new PlaceShape("two", 2, 1, PassRule.Squeeze, false, new[] { Seat(0, 0), Seat(1, 0) }),
            BigTable = new PlaceShape("four", 2, 2, PassRule.Squeeze, false, new[] { Seat(0, 0), Seat(0, 1), Seat(1, 0), Seat(1, 1) }),
            Pot = new PlaceShape("pot", 1, 1, PassRule.KeeperOnly, false, new[] { new FreeSquare(FreeUse.Keeper, 0, -1) }),
            SolidPot = new PlaceShape("pot", 1, 1, PassRule.Blocks, false, new[] { new FreeSquare(FreeUse.Keeper, 0, -1) }),
            Till = new PlaceShape("till", 2, 1, free: new[] { new FreeSquare(FreeUse.Customer, 0, 1), new FreeSquare(FreeUse.Keeper, 1, -1) }),
            Range = new PlaceShape("range", 2, 1, free: new[] { new FreeSquare(FreeUse.Keeper, 1, 1) });

        private static FreeSquare Seat(int along, int side) => new FreeSquare(FreeUse.Seat, along, side);
        private static FloorCell At(int col, int row) => new FloorCell(col, row);

        private static void Put(PlacingRoom room, PlaceShape shape, int col, int row, Facing facing = Facing.Right)
            => Assert.That(room.Put(room.ThingCount + 1, shape, At(col, row), facing), Is.EqualTo(MayStand.Yes), shape.Id + " at " + At(col, row));

        /// <summary>The shelter: 12 x 5 squares, open along the front, where one may walk but not build.</summary>
        private static PlacingRoom Shelter()
        {
            var room = new PlacingRoom(12, 6);
            for (int col = 0; col < 12; col++) { room.SetGround(At(col, 5), Ground.KeptFree); room.AddWayIn(At(col, 5)); }
            return room;
        }

        private static void FishLine(PlacingRoom room, int col, int row)
        {
            Put(room, Scale, col, row); Put(room, Belt, col + 3, row + 1); Put(room, Fillet, col + 4, row + 1);
            Put(room, Belt, col + 7, row + 1); Put(room, Pack, col + 8, row + 1); Put(room, Crank, col + 3, row + 2);
            Put(room, Ice, col + 8, row + 3, Facing.Down);
        }

        private static int[] NotReached(PlacingRoom room)
            => Enumerable.Range(1, room.ThingCount).Where(id => !room.Reached(id)).ToArray();

        [Test]
        public void TheDrawnFishLineStandsInTheShelter()
        {
            PlacingRoom room = Shelter();
            FishLine(room, 0, 0);
            Assert.That(NotReached(room), Is.Empty);
            Assert.That(room.CanReach(At(6, 0)), Is.False, "the strip behind the line is cut off, and that is allowed");
            Assert.That(room.CanReach(At(1, 2)), Is.True, "the weigher stands in the scale's notch");
            Assert.That(room.TryPlaceFor(2, FreeUse.Mend, out FloorCell cell, out _), Is.True, "crank before it, cut off behind it");
            Assert.That(cell, Is.EqualTo(At(1, 2)), "so it is mended from the piece beside it");
        }

        [Test]
        public void TheDrawnCanLineStandsInTheShelter()
        {
            PlacingRoom room = Shelter();
            Put(room, Filler, 1, 1); Put(room, Belt, 3, 1); Put(room, Closer, 4, 1); Put(room, Belt, 6, 1);
            Put(room, Cooker, 7, 1); Put(room, Belt, 10, 1); Put(room, Crank, 6, 2);
            Assert.That(NotReached(room), Is.Empty);
            Assert.That(room.CanReach(At(6, 0)), Is.True);
        }

        [Test]
        public void AMachineShutInMayStandAndSaysWhoCannotCome()
        {
            PlacingRoom room = Shelter();
            FishLine(room, 0, 0);
            Put(room, Table, 4, 3); Put(room, Table, 5, 4);
            var cut = new List<int>();
            room.WouldCutOff(Box, At(7, 4), Facing.Right, -1, cut, out bool itself);
            Assert.That(cut, Is.EqualTo(new[] { 7 }), "the ghost names what it would cut off");
            Assert.That(itself, Is.False);
            Assert.That(NotReached(room), Is.EqualTo(new[] { 3 }), "asking changed nothing");
            Put(room, Box, 7, 4);
            Assert.That(NotReached(room), Is.EqualTo(new[] { 3, 7 }));
            Assert.That(room.FreeReached(3, 0), Is.False);
            Assert.That(room.NearestTo(At(4, 3), At(0, 5)), Is.EqualTo(At(3, 3)), "this is where they stand and shake their head");
            Assert.That(room.Move(10, At(11, 4), Facing.Right), Is.EqualTo(MayStand.Yes));
            Assert.That(room.Reached(7), Is.True);
        }

        [Test]
        public void AStepOverOpensTheOtherSideOfALongLine()
        {
            var room = new PlacingRoom(20, 14);
            room.AddWayIn(At(6, 13));
            for (int col = 0; col < 20; col++) Put(room, Belt, col, 2);
            Put(room, Crank, 17, 0);
            Assert.That(NotReached(room), Is.EqualTo(new[] { 21 }));
            room.Remove(19);
            Assert.That(room.Put(19, Step, At(18, 2), Facing.Right), Is.EqualTo(MayStand.Yes));
            Assert.That(room.Reached(21), Is.True);
            Assert.That(room.CanReach(At(18, 2)), Is.False, "nobody stops on the steps");
            var way = new List<FloorCell>();
            Assert.That(room.TryWay(At(6, 13), At(17, 1), Goer.Staff, way), Is.True);
            Assert.That(way, Has.Member(At(18, 2)));
        }

        private static PlacingRoom BigPot(PlaceShape pot, int tableCol, int tableRow)
        {
            var room = new PlacingRoom(5, 7);
            room.SetGround(At(4, 6), Ground.KeptFree);
            room.AddWayIn(At(4, 6), true);
            Put(room, TableForTwo, 0, 6); Put(room, TableForTwo, tableCol, tableRow); Put(room, BigTable, 1, 3);
            Put(room, pot, 0, 3); Put(room, Box, 1, 2); Put(room, Box, 2, 2); Put(room, Till, 3, 2);
            Put(room, Box, 0, 0); Put(room, Box, 1, 0); Put(room, Box, 2, 0); Put(room, Range, 3, 0);
            return room;
        }

        [Test]
        public void TheBigPotWorksWithItsTableRightAndOnlyPoorlyWithItInTheWay()
        {
            PlacingRoom right = BigPot(Pot, 2, 6), wrong = BigPot(Pot, 3, 4);
            Assert.That(NotReached(right), Is.Empty);
            Assert.That(NotReached(wrong), Is.Empty, "a poor room must stay possible");
            Assert.That(right.StepsBetween(At(4, 6), At(3, 3), Goer.Guest), Is.LessThan(wrong.StepsBetween(At(4, 6), At(3, 3), Goer.Guest)));
            Assert.That(right.CanReach(At(1, 1), Goer.Staff), Is.True);
            Assert.That(right.CanReach(At(1, 1), Goer.Guest), Is.False, "guests stay before the counter");
            Assert.That(BigPot(SolidPot, 2, 6).CanReach(At(1, 1)), Is.False, "why the pot needs its gap");
        }

        [Test]
        public void ATrolleyNeedsTwoSquares()
        {
            var room = new PlacingRoom(8, 6);
            room.AddWayIn(At(4, 5), true); room.AddWayIn(At(5, 5), true); room.AddWayIn(At(1, 5));
            Assert.That(room.TrolleyReaches(At(0, 0)), Is.True);
            for (int col = 0; col < 8; col++) if (col != 3) Put(room, Box, col, 3);
            Assert.That(room.TrolleyReaches(At(3, 0)), Is.False, "one square lets a person through");
            Assert.That(room.CanReach(At(3, 0)), Is.True);
            room.Remove(3);
            Assert.That(room.TrolleyReaches(At(3, 0)), Is.True);
        }

        [Test]
        public void OnlyWhatCannotBeIsRefused()
        {
            var room = new PlacingRoom(5, 4);
            room.AddWayIn(At(2, 3)); room.SetGround(At(2, 3), Ground.KeptFree); room.SetGround(At(4, 0), Ground.Wall);
            Put(room, Box, 0, 0);
            var people = new List<FloorCell> { At(3, 0) };
            Assert.That(room.May(Box, At(5, 0), Facing.Right), Is.EqualTo(MayStand.NoFloor));
            Assert.That(room.May(Box, At(4, 0), Facing.Right), Is.EqualTo(MayStand.NoFloor), "the building ends here");
            Assert.That(room.May(Table, At(0, 0), Facing.Down), Is.EqualTo(MayStand.OnAnother));
            Assert.That(room.May(Box, At(2, 3), Facing.Right), Is.EqualTo(MayStand.KeptFree));
            Assert.That(room.May(Box, At(3, 0), Facing.Right, -1, people), Is.EqualTo(MayStand.OnPerson));
            Assert.That(room.May(Mat, At(3, 0), Facing.Right, -1, people), Is.EqualTo(MayStand.Yes), "a mat goes under the feet");
            Put(room, Box, 2, 0);
            Assert.That(room.May(Box, At(3, 1), Facing.Right, -1, people), Is.EqualTo(MayStand.ShutsPersonIn));
            Assert.That(room.May(Box, At(3, 1), Facing.Right), Is.EqualTo(MayStand.Yes), "with nobody there it may stand");
            Assert.That(room.May(Box, At(1, 0), Facing.Right, 1, people), Is.EqualTo(MayStand.Yes), "a thing does not stand in its own way");
            Assert.That(room.CanReach(At(3, 0)), Is.True, "asking changed nothing");
        }

        [Test]
        public void EverythingTurnsWithTheThing()
        {
            foreach (Facing facing in Enum.GetValues(typeof(Facing)))
            {
                var room = new PlacingRoom(9, 9);
                room.AddWayIn(At(0, 0));
                Put(room, Fillet, 4, 4, facing);
                Assert.That(room.TryPlaceFor(1, FreeUse.Mend, out FloorCell cell, out Facing looks), Is.True, "mended where it is worked");
                Assert.That(cell, Is.EqualTo(PlaceShape.Square(At(4, 4), facing, 0, 2)));
                FloorCell seen = cell.Step(looks);
                Assert.That(room.On(seen), Is.EqualTo(1), facing + ": they look at the thing");
            }
        }

        private static PlacingRoom Random(int seed, out Random dice, int cols = 0, int rows = 0, int things = 0)
        {
            dice = new Random(seed);
            var room = new PlacingRoom(cols > 0 ? cols : dice.Next(3, 12), rows > 0 ? rows : dice.Next(3, 10));
            room.AddWayIn(At(dice.Next(room.Cols), room.Rows - 1), true);
            PlaceShape[] all = { Belt, Belt, Box, Table, Ice, TableForTwo, Pot, Step, Mat, Fillet };
            int most = things > 0 ? things : dice.Next(2, 16);
            for (int i = 0; i < most * 40 && room.ThingCount < most; i++)
                room.Put(room.ThingCount + 1, all[dice.Next(all.Length)], At(dice.Next(room.Cols), dice.Next(room.Rows)), (Facing)dice.Next(4));
            return room;
        }

        [Test]
        public void WaysAreRealShortestAndAlwaysTheSame([Range(1, 40)] int seed)
        {
            PlacingRoom room = Random(seed, out Random dice), twin = Random(seed, out _);
            var way = new List<FloorCell>(); var again = new List<FloorCell>();
            for (int i = 0; i < 60; i++)
            {
                FloorCell from = At(dice.Next(room.Cols), dice.Next(room.Rows)), to = At(dice.Next(room.Cols), dice.Next(room.Rows));
                var who = (Goer)dice.Next(2);
                bool found = room.TryWay(from, to, who, way);
                Assert.That(twin.TryWay(from, to, who, again), Is.EqualTo(found));
                Assert.That(again, Is.EqualTo(way));
                Assert.That(room.StepsBetween(from, to, who), found ? Is.GreaterThanOrEqualTo(way.Count - 1) : (NUnit.Framework.Constraints.IResolveConstraint)Is.EqualTo(-1));
                Assert.That(room.StepsBetween(to, from, who) >= 0, Is.EqualTo(found), "there and back");
                if (!found) { Assert.That(way, Is.Empty); continue; }
                Assert.That(way[0], Is.EqualTo(from)); Assert.That(way[way.Count - 1], Is.EqualTo(to));
                Assert.That(way, Is.Unique);
                for (int j = 1; j < way.Count; j++)
                {
                    int side = Math.Abs(way[j].Col - way[j - 1].Col) + Math.Abs(way[j].Row - way[j - 1].Row);
                    Assert.That(side, Is.EqualTo(1), "never aslant");
                    if (j < way.Count - 1 && !room.CanStand(way[j])) Assert.That(room.On(way[j]), Is.GreaterThan(0));
                }
                // The cheapest way can be no dearer than going by any one square in between.
                FloorCell by = At(dice.Next(room.Cols), dice.Next(room.Rows));
                int first = room.StepsBetween(from, by, who), second = room.StepsBetween(by, to, who);
                if (first >= 0 && second >= 0) Assert.That(room.StepsBetween(from, to, who), Is.LessThanOrEqualTo(first + second));
            }
        }

        [Test]
        public void MovingAndMovingBackChangesNothing([Range(1, 20)] int seed)
        {
            PlacingRoom room = Random(seed, out Random dice);
            bool[] before = Enumerable.Range(1, room.ThingCount).Select(id => room.Reached(id)).ToArray();
            var fresh = Random(seed, out _);
            for (int i = 0; i < 40; i++)
            {
                int id = dice.Next(room.ThingCount) + 1;
                FloorCell home = default; Facing facing = default;
                var into = new List<int>();
                bool stood = false;
                // find where it stands by asking the untouched twin
                for (int row = 0; row < room.Rows && !stood; row++)
                    for (int col = 0; col < room.Cols && !stood; col++)
                        if (fresh.On(At(col, row)) == id && fresh.TryStanding(id, out home, out facing)) stood = true;
                room.WouldCutOff(Box, At(dice.Next(room.Cols), dice.Next(room.Rows)), Facing.Right, id, into, out _);
                if (room.Move(id, At(dice.Next(room.Cols), dice.Next(room.Rows)), (Facing)dice.Next(4)) == MayStand.Yes)
                    Assert.That(room.Move(id, home, facing), Is.EqualTo(MayStand.Yes));
                Assert.That(Enumerable.Range(1, room.ThingCount).Select(n => room.Reached(n)).ToArray(), Is.EqualTo(before));
            }
        }

        [Test]
        public void AFullWorksIsJudgedInUnderAMillisecondWithoutGarbage()
        {
            PlacingRoom room = Random(7, out _, 28, 14, 80);
            Assert.That(room.ThingCount, Is.EqualTo(80));
            var way = new List<FloorCell>(400); var cut = new List<int>(80);
            Assert.That(room.TryStanding(1, out FloorCell at, out Facing facing), Is.True);
            void Once()
            {
                room.Move(1, at, facing);
                room.Reached(1);
                room.TryWay(At(0, 13), At(27, 0), Goer.Staff, way);
                room.WouldCutOff(Box, At(13, 7), Facing.Right, -1, cut, out _);
            }
            for (int i = 0; i < 300; i++) Once();
            double best = double.MaxValue;
            for (int i = 0; i < 50; i++)
            {
                var clock = Stopwatch.StartNew();
                room.Move(1, at, facing);
                room.Reached(1);
                best = Math.Min(best, clock.Elapsed.TotalMilliseconds);
            }
            TestContext.WriteLine("worked out again in " + best.ToString("0.000") + " ms");
            Assert.That(best, Is.LessThan(1.0));
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 20; i++) Once();
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.LessThan(64));
        }

        // ---- gates, loose things and spots of the room itself ----

        private static PlacingRoom Fenced(out PlaceShape post)
        {
            // Five by four, the way in along the last row and a fence across the third with a gap in the middle.
            var room = new PlacingRoom(5, 4);
            for (int col = 0; col < 5; col++) room.AddWayIn(new FloorCell(col, 3));
            post = new PlaceShape("post", 1, 1);
            int id = 1;
            foreach (int col in new[] { 0, 1, 3, 4 }) Assert.That(room.Put(id++, post, new FloorCell(col, 2), Facing.Right), Is.EqualTo(MayStand.Yes));
            return room;
        }

        [Test]
        public void AGateIsAWayInUntilItsLeafCannotSwing()
        {
            PlacingRoom room = Fenced(out PlaceShape post);
            var gate = new PlaceShape("gate", 1, 1, PassRule.Gate);
            Assert.That(room.Put(9, gate, new FloorCell(2, 2), Facing.Right), Is.EqualTo(MayStand.Yes));
            Assert.That(room.CanReach(new FloorCell(0, 0)), Is.True, "anybody opens a gate");
            Assert.That(room.CanStand(new FloorCell(2, 2)), Is.False, "nobody stops in it");
            Assert.That(room.May(post, new FloorCell(2, 1), Facing.Right, -1, new[] { new FloorCell(0, 0) }), Is.EqualTo(MayStand.ShutsPersonIn));
            Assert.That(room.Put(10, post, new FloorCell(2, 1), Facing.Right), Is.EqualTo(MayStand.Yes));
            Assert.That(room.CanReach(new FloorCell(0, 0)), Is.False);
            Assert.That(room.Filled(new FloorCell(2, 2)), Is.True);
        }

        [Test]
        public void WhatHasBeenDugLooseIsWalkedOver()
        {
            PlacingRoom room = Fenced(out PlaceShape post);
            room.Put(9, post, new FloorCell(2, 2), Facing.Right);
            Assert.That(room.CanReach(new FloorCell(2, 1)), Is.False);
            room.SetPass(9, PassRule.Open);
            Assert.That(room.CanReach(new FloorCell(2, 1)), Is.True);
            room.SetPass(9, PassRule.Blocks);
            Assert.That(room.CanReach(new FloorCell(2, 1)), Is.False);
        }

        [Test]
        public void ASpotOfTheRoomIsNamedWhenItWouldBeCutOff()
        {
            PlacingRoom room = Fenced(out PlaceShape post);
            int bed = room.AddSpot(new FloorCell(0, 0)), hook = room.AddSpot(new FloorCell(0, 1), new FloorCell(2, 3));
            var lost = new List<int>();
            room.WouldCutOff(post, new FloorCell(2, 2), Facing.Right, -1, lost, out bool itself);
            Assert.That(lost, Is.EquivalentTo(new[] { bed }), "the hook is still reached from outside");
            Assert.That(itself, Is.False);
            Assert.That(room.SpotReached(bed) && room.SpotReached(hook), Is.True, "asking changes nothing");
        }
    }
}
