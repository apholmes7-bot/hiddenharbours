using System;
using System.Collections.Generic;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;
using HiddenHarbours.Tests.Support;
using NUnit.Framework;

namespace HiddenHarbours.Tests.Economy
{
    /// <summary>What a person's buttons do on the floor, frame by frame, without a screen.</summary>
    public sealed class FactoryWalkerTests
    {
        private const float Frame = 1f / 60f;
        private static readonly FloorCell Nail = new FloorCell(0, 0);
        private static readonly FactoryFeel Feel = new FactoryFeel
            { WalkSpeed = 3f, RunSpeed = 5.5f, LoadedWalk = 0.8f, PushSeconds = 0.3f, PushDelay = 0.1f, BodyHalf = 0.28f };

        private static FactoryWalker Person(FactoryFloor floor, int col, int row, string who = FactoryBench.Ann)
            => new FactoryWalker(floor, who, FactoryBench.At(col, row), Nail, Feel, 0.2f);

        private static void Hold(FactoryFloor floor, FactoryWalker me, FactoryButtons b, float seconds)
        {
            for (int i = 0; i < (int)Math.Round(seconds / Frame); i++) { me.Step(b, Frame); floor.AdvanceTo(floor.NowMs + 17); }
        }

        private static void TakeClipboard(FactoryFloor floor, FactoryWalker me)
        {
            me.Step(default, Frame);
            Hold(floor, me, new FactoryButtons { Act = true }, 0.05f);
            Hold(floor, me, default, 0.05f);
            Assert.That(floor.ClipboardHolder, Is.EqualTo(me.Who));
        }

        private static void WalkTo(FactoryFloor floor, FactoryWalker me, float across, float down)
        {
            var hand = new FactoryRoutine(floor, me);
            foreach (FactoryButtons b in hand.WalkTo(across, down)) me.Step(b, Frame);
            me.Step(new FactoryButtons { Down = -0.2f }, Frame);
        }

        [Test]
        public void ThePressThatTakesTheClipboardDoesNothingElse()
        {
            var floor = FactoryBench.Line();
            var me = Person(floor, 0, 1);
            me.Step(default, Frame);
            Hold(floor, me, new FactoryButtons { Act = true }, 1f);
            Hold(floor, me, default, 0.1f);
            Assert.That(floor.ClipboardHolder, Is.EqualTo(FactoryBench.Ann));
            Assert.That(me.Orders, Is.EqualTo(1));
            Assert.That(floor.PieceAt(0).Facing, Is.EqualTo(Facing.Right));
        }

        [Test]
        public void ATapTurnsAndAHoldPushes()
        {
            var floor = FactoryBench.Line();
            var me = Person(floor, 0, 1);
            TakeClipboard(floor, me);
            WalkTo(floor, me, 0.5f, 2.5f);
            WalkTo(floor, me, 5.5f, 2.5f);
            FactoryPiece belt = floor.On(FactoryBench.At(5, 1));
            Assert.That(me.Target, Is.EqualTo(belt.Id));
            Hold(floor, me, new FactoryButtons { Act = true }, 0.1f);
            Hold(floor, me, default, 0.1f);
            Assert.That(belt.Facing, Is.EqualTo(Facing.Down));
            Hold(floor, me, new FactoryButtons { Act = true }, 0.3f);
            Assert.That(me.Holding, Is.SameAs(belt));
            Hold(floor, me, new FactoryButtons { Act = true, Down = 1f }, 0.75f);
            Hold(floor, me, new FactoryButtons { Act = true }, 0.5f);
            Hold(floor, me, default, 0.1f);
            Assert.That(me.Holding, Is.Null);
            Assert.That(belt.At, Is.EqualTo(FactoryBench.At(5, 4)));
            Assert.That(belt.Facing, Is.EqualTo(Facing.Down), "a hold never turns");
            Assert.That(me.Down, Is.EqualTo(5.5f).Within(0.1f), "the feet went with it");
            Hold(floor, me, new FactoryButtons { Undo = true }, 0.1f);
            Assert.That(belt.At, Is.EqualTo(FactoryBench.At(5, 1)));
        }

        [Test]
        public void ATapWhileWalkingPastStillOnlyTurns()
        {
            var floor = FactoryBench.Line();
            var me = Person(floor, 0, 1);
            TakeClipboard(floor, me);
            WalkTo(floor, me, 0.5f, 2.4f);
            WalkTo(floor, me, 4.6f, 2.4f);
            FactoryPiece belt = floor.On(FactoryBench.At(4, 1));
            Hold(floor, me, new FactoryButtons { Act = true, Across = 1f }, 0.05f);
            Hold(floor, me, new FactoryButtons { Across = 1f }, 0.05f);
            Assert.That(belt.At, Is.EqualTo(FactoryBench.At(4, 1)));
            Assert.That(belt.Facing, Is.EqualTo(Facing.Down));
        }

        [Test]
        public void ABlockedPushIsRefusedOnceAndMovesNothing()
        {
            var floor = FactoryBench.Line();
            var me = Person(floor, 0, 1);
            TakeClipboard(floor, me);
            WalkTo(floor, me, 0.5f, 2.5f);
            WalkTo(floor, me, 5.5f, 2.5f);
            Hold(floor, me, new FactoryButtons { Act = true, Across = 1f }, 0.6f);
            Assert.That(me.ShoveAnswer, Is.EqualTo(FloorAnswer.PieceInTheWay));
            Assert.That(me.Orders, Is.EqualTo(3), "clipboard, hold, one refusal");
            Assert.That(floor.On(FactoryBench.At(5, 1)).Id, Is.EqualTo(me.Holding.Id));
        }

        [Test]
        public void TheMouseTurnsWithAClickAndMovesWithADrag()
        {
            var floor = FactoryBench.Line();
            var me = Person(floor, 0, 1);
            TakeClipboard(floor, me);
            WalkTo(floor, me, 0.5f, 2.5f);
            WalkTo(floor, me, 5.5f, 2.5f);
            FactoryPiece belt = floor.On(FactoryBench.At(6, 1));
            Hold(floor, me, new FactoryButtons { Pointer = true, PointerAcross = 6.5f, PointerDown = 1.5f }, 0.08f);
            Hold(floor, me, default, 0.05f);
            Assert.That(belt.Facing, Is.EqualTo(Facing.Down));
            for (float y = 1.5f; y < 3.5f; y += 0.05f)
                Hold(floor, me, new FactoryButtons { Pointer = true, PointerAcross = 6.5f, PointerDown = y }, Frame);
            Hold(floor, me, new FactoryButtons { Pointer = true, PointerAcross = 6.5f, PointerDown = 3.5f }, 1f);
            Hold(floor, me, default, 0.05f);
            Assert.That(belt.At, Is.EqualTo(FactoryBench.At(6, 3)));
            Assert.That(me.Holding, Is.Null);
        }

        [TestCase(0f, 0)] [TestCase(0.35f, 1)]
        public void ABeltThatCameHomeWaitsForASlowHand(float homePause, int row)
        {
            var floor = new FactoryFloor(FactoryBench.Floor(), 20);
            floor.Place(FactoryBench.Belt, FactoryBench.At(6, 1), Facing.Right);
            FactoryPiece belt = floor.Place(FactoryBench.Belt, FactoryBench.At(7, 3), Facing.Right);
            FactoryFeel feel = Feel;
            feel.HomePause = homePause;
            var me = new FactoryWalker(floor, FactoryBench.Ann, FactoryBench.At(0, 1), Nail, feel, 0.2f);
            TakeClipboard(floor, me);
            WalkTo(floor, me, 0.5f, 4.5f);
            WalkTo(floor, me, 7.5f, 4.5f);
            var push = new FactoryButtons { Act = true, Down = -1f };
            for (int guard = 0; belt.At.Row != 1; guard++)
            {
                Assert.That(guard, Is.LessThan(300));
                Hold(floor, me, push, Frame);
            }
            Hold(floor, me, push, feel.PushSeconds);
            // A quarter of a second between seeing it home and letting go.
            Hold(floor, me, push, 0.25f);
            Hold(floor, me, default, 0.1f);
            Assert.That(belt.At.Row, Is.EqualTo(row));
        }

        [TestCase(0f, 4)] [TestCase(0.12f, 3)]
        public void OnOpenFloorALittleLateIsStillInTime(float squarePause, int row)
        {
            var floor = new FactoryFloor(FactoryBench.Floor(), 20);
            FactoryPiece belt = floor.Place(FactoryBench.Belt, FactoryBench.At(6, 1), Facing.Right);
            FactoryFeel feel = Feel;
            feel.SquarePause = squarePause;
            var me = new FactoryWalker(floor, FactoryBench.Ann, FactoryBench.At(0, 1), Nail, feel, 0.2f);
            TakeClipboard(floor, me);
            WalkTo(floor, me, 0.5f, 2.5f);
            WalkTo(floor, me, 6.5f, 2.5f);
            var pull = new FactoryButtons { Act = true, Down = 1f };
            for (int guard = 0; belt.At.Row != 3; guard++)
            {
                Assert.That(guard, Is.LessThan(300));
                Hold(floor, me, pull, Frame);
            }
            // It lands, and the hand comes off a tenth of a second after that.
            Hold(floor, me, pull, feel.PushSeconds + 0.1f);
            Hold(floor, me, default, 0.1f);
            Assert.That(belt.At.Row, Is.EqualTo(row));
        }

        [Test]
        public void NobodyWalksThroughAMachineOrGetsStuckOnOne()
        {
            var floor = FactoryBench.Line();
            var me = Person(floor, 0, 3);
            var random = new Random(4);
            float across = 0f, down = 0f;
            for (int i = 0; i < 40000; i++)
            {
                if (i % 40 == 0) { across = random.Next(3) - 1; down = random.Next(3) - 1; }
                me.Step(new FactoryButtons { Across = across, Down = down, Run = true }, Frame);
                var cell = new FloorCell((int)Math.Floor(me.Across), (int)Math.Floor(me.Down));
                Assert.That(floor.CanWalk(cell), Is.True);
                Assert.That(floor.FindPerson(me.Who).Cell, Is.EqualTo(cell));
            }
            WalkTo(floor, me, 0.5f, me.Down);
        }

        [Test]
        public void ALineApartIsPutRightWithTwoPushesAndATurn()
        {
            var floor = new FactoryFloor(FactoryBench.Floor(), 20);
            floor.Place(FactoryBench.Trough, FactoryBench.At(1, 1), Facing.Right);
            foreach (int col in new[] { 3, 4, 5, 6 })
                floor.Place(FactoryBench.Belt, FactoryBench.At(col, 1), col == 5 ? Facing.Up : Facing.Right);
            floor.Place(FactoryBench.Belt, FactoryBench.At(7, 3), Facing.Right);
            floor.Place(FactoryBench.Table, FactoryBench.At(8, 3), Facing.Right);
            floor.Place(FactoryBench.Stand, FactoryBench.At(10, 1), Facing.Right);
            floor.Place(FactoryBench.Crank, FactoryBench.At(11, 0), Facing.Right);
            var me = Person(floor, 5, 4);
            var hand = new FactoryRoutine(floor, me);
            double ms = 0;
            foreach (IEnumerable<FactoryButtons> part in new[] { hand.ByHand(1), hand.PutTheLineRight(), hand.WithTheBelt(3) })
            {
                float began = hand.Seconds;
                using IEnumerator<FactoryButtons> steps = part.GetEnumerator();
                for (bool more = true; more;)
                {
                    me.Step(hand.Next(steps, Frame, out more), Frame);
                    ms += Frame * 1000.0;
                    floor.AdvanceTo((long)ms);
                }
                TestContext.WriteLine("this part took " + (hand.Seconds - began).ToString("0.0") + " s");
            }
            Assert.That(hand.Packed, Is.GreaterThanOrEqualTo(4));
            Assert.That(floor.TraysEverywhere(), Is.EqualTo(20));
        }

        [TestCase(1.0f, 2000, 3000)] [TestCase(0.8f, 3000, 4000)] [TestCase(0.8f, 2000, 3000)]
        public void TheBeltAndASecondPairOfHandsAreEachPlainlyFaster(float loadedWalk, int washMs, int packMs)
        {
            var seconds = new float[3];
            for (int way = 0; way < 3; way++)
            {
                var floor = new FactoryFloor(FactoryBench.Floor(), 100);
                floor.Place(FactoryBench.TroughOf(washMs), FactoryBench.At(1, 1), Facing.Right);
                for (int col = 3; col <= 7; col++) floor.Place(FactoryBench.Belt, FactoryBench.At(col, 1), Facing.Right);
                FactoryPiece table = floor.Place(FactoryBench.TableOf(packMs), FactoryBench.At(8, 1), Facing.Right);
                floor.Place(FactoryBench.Stand, FactoryBench.At(10, 1), Facing.Right);
                floor.Place(FactoryBench.Crank, FactoryBench.At(11, 0), Facing.Right);
                if (way == 2) floor.AddWorker(FactoryBench.Worker, FactoryBench.At(8, 3), table.Id);
                FactoryFeel feel = Feel;
                feel.LoadedWalk = loadedWalk;
                var me = new FactoryWalker(floor, FactoryBench.Ann, FactoryBench.At(way == 0 ? 2 : 11, 2), Nail, feel, 0.2f);
                var hand = new FactoryRoutine(floor, me);
                const int Trays = 24;
                IEnumerable<FactoryButtons> round = way == 0 ? hand.ByHand(Trays)
                    : way == 1 ? hand.WithTheBelt(Trays) : hand.WithASecondWorker(Trays);
                double ms = 0;
                using (IEnumerator<FactoryButtons> steps = round.GetEnumerator())
                    while (hand.Packed < Trays)
                    {
                        me.Step(hand.Next(steps, Frame), Frame);
                        ms += Frame * 1000.0;
                        floor.AdvanceTo((long)ms);
                        Assert.That(ms, Is.LessThan(2000000), "the round never ends");
                    }
                seconds[way] = hand.Seconds / Trays;
            }
            TestContext.WriteLine("wash " + washMs + " pack " + packMs + " loaded walk " + loadedWalk + ": by hand " +
                seconds[0].ToString("0.0") + " s a tray, with the belt " + seconds[1].ToString("0.0") +
                ", with a second worker " + seconds[2].ToString("0.0"));
            Assert.That(seconds[1], Is.LessThan(seconds[0] * 0.8f));
            Assert.That(seconds[2], Is.LessThan(seconds[1] * 0.7f));
        }
    }
}
