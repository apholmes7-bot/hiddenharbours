using System.Collections.Generic;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;
using NUnit.Framework;

namespace HiddenHarbours.Tests.Economy
{
    /// <summary>Things may be set down badly. Then somebody cannot come, shakes their head, and it is put right by moving one thing.</summary>
    public sealed class FactoryCareTests
    {
        private static FloorCell At(int col, int row) => new FloorCell(col, row);
        private static readonly PlaceNeeds BothSides = new PlaceNeeds
        {
            MendAlongLine = true,
            Free = new List<FreeSquare> { new FreeSquare(FreeUse.Mend, 0, 1, 1), new FreeSquare(FreeUse.Mend, 0, -1, 1, Facing.Down) }
        };

        private static readonly FactoryPieceSpec
            Trough = new FactoryPieceSpec("t.trough", FactoryPieceKind.WashTrough, 2, 1, false, 2000, MouthSides.None, true, true, 0, 1, 0, 0),
            Belt = new FactoryPieceSpec("t.belt", FactoryPieceKind.Belt, 1, 1, false, 1000, MouthSides.Back | MouthSides.Left | MouthSides.Right,
                true, false, 0, 0, 0, 0, BothSides, 9, 3000),
            Table = new FactoryPieceSpec("t.table", FactoryPieceKind.PackingTable, 2, 1, false, 3000, MouthSides.Back, true, true, 0, 1, 0, 0, null, 40, 4000),
            Stand = new FactoryPieceSpec("t.crate", FactoryPieceKind.CrateStand, 1, 1, false, 0, MouthSides.All, false, false, 0, 0, 4, 0),
            Crank = new FactoryPieceSpec("t.crank", FactoryPieceKind.Crank, 1, 1, true, 4000, MouthSides.None, false, true, 0, 1, 0, 60000),
            Tote = new FactoryPieceSpec("t.tote", FactoryPieceKind.Tote, 1, 1, false, 0, MouthSides.None, false, false, 0, 0, 40, 0),
            Plain = new FactoryPieceSpec("t.plain", FactoryPieceKind.Fixture, 2, 1, false, 0, MouthSides.None, false, false, 0, 0, 0, 0);

        private const string Ann = "ann", Washer = "washer", Packer = "packer", Mender = "mender";

        private static FactoryFloor Line(out FactoryPiece spare, bool wears = true)
        {
            var floor = new FactoryFloor(new FactoryFloorSpec("t.floor", 12, 5, 50, 1, 1500, 100000, Tote, 600, 1500, wears), 100000);
            floor.Place(Trough, At(1, 1), Facing.Right);
            for (int col = 3; col < 8; col++) floor.Place(Belt, At(col, 1), Facing.Right);
            floor.Place(Table, At(8, 1), Facing.Right);
            floor.Place(Stand, At(10, 1), Facing.Right);
            floor.Place(Crank, At(11, 0), Facing.Right);
            spare = floor.Place(Plain, At(8, 3), Facing.Right);
            floor.StartWound(60000);
            floor.AddWorker(Washer, At(1, 5)); floor.AddWorker(Packer, At(8, 5)); floor.AddMender(Mender, At(0, 5));
            return floor;
        }

        private static int Count(FactoryFloor floor, FloorEventKind kind, ref long from)
        {
            int found = 0;
            for (; from < floor.EventCount; from++) if (floor.TryReadEvent(from, out FloorEvent it) && it.Kind == kind) found++;
            return found;
        }

        private static void Must(FactoryFloor floor, FloorOrderKind kind, int piece = 0, Facing way = Facing.Right)
            => Assert.That(floor.Do(new FloorOrder(kind, Ann, piece, way)), Is.EqualTo(FloorAnswer.Done), kind.ToString());

        private static void Shove(FactoryFloor floor, FactoryPiece piece, Facing way, int squares = 1)
        {
            Must(floor, FloorOrderKind.TakeClipboard); Must(floor, FloorOrderKind.Grab, piece.Id);
            for (int i = 0; i < squares; i++) Must(floor, FloorOrderKind.Push, 0, way);
            Must(floor, FloorOrderKind.LetGo); Must(floor, FloorOrderKind.HangClipboard);
        }

        [Test]
        public void AWornBeltStopsUntilTheMenderHasWalkedThereAndMendedIt()
        {
            FactoryFloor floor = Line(out _);
            FactoryPiece belt = floor.On(At(3, 1));
            while (!belt.Worn) floor.AdvanceTo(floor.NowMs + 50);
            long stopped = floor.NowMs;
            Assert.That(floor.TroubleAt(belt), Is.EqualTo(FactoryTrouble.WornOut));
            FactoryFloor.Person mender = floor.FindPerson(Mender);
            Assert.That(mender.Errand, Is.EqualTo(FloorErrand.Mend));
            while (belt.Worn) floor.AdvanceTo(floor.NowMs + 50);
            Assert.That(floor.NowMs - stopped, Is.InRange(3000 + 1500, 3000 + 600 * 9), "the walk and the work");
            floor.AdvanceTo(floor.NowMs + 600000);
            Assert.That(floor.CratesShipped, Is.GreaterThan(20), "it goes on by itself");
        }

        [Test]
        public void AWatchedAndAnUnwatchedFloorWearAlike([Range(1, 12)] int minutes)
        {
            FactoryFloor watched = Line(out _), alone = Line(out _);
            long until = minutes * 47350L * 7;
            for (long t = 0; t < until; t += 350) watched.AdvanceTo(t);
            watched.AdvanceTo(until);
            alone.AdvanceTo(until);
            Assert.That(alone.Fingerprint(), Is.EqualTo(watched.Fingerprint()));
            Assert.That(alone.CratesShipped, Is.EqualTo(watched.CratesShipped));
        }

        [Test]
        public void ATablePushedBeforeThePackerIsAllowedAndPutRightByMovingIt()
        {
            FactoryFloor floor = Line(out FactoryPiece spare);
            floor.AdvanceTo(20000);
            floor.Enter(Ann, At(8, 4));
            FactoryPiece table = floor.On(At(8, 1));
            Assert.That(floor.PeopleCanCome(table), Is.True);
            Shove(floor, spare, Facing.Up);
            Assert.That(spare.At, Is.EqualTo(At(8, 2)), "a poor place is allowed, though somebody stood there");
            Assert.That(floor.PeopleCanCome(table), Is.False);
            FactoryFloor.Person packer = floor.FindPerson(Packer);
            Assert.That(floor.CanWalk(packer.Cell), Is.True, "stepped off");
            Assert.That(packer.Post, Is.Null);
            long seen = floor.EventCount;
            int crates = floor.CratesShipped;
            floor.AdvanceTo(floor.NowMs + 60000);
            Assert.That(Count(floor, FloorEventKind.ShookHead, ref seen), Is.EqualTo(1), "once, not over and over");
            Assert.That(floor.CratesShipped - crates, Is.LessThanOrEqualTo(1));
            Assert.That(floor.CrewedTraysIn(3600000), Is.Zero, "the hourly count knows it too");
            floor.Walked(Ann, At(8, 3));
            Shove(floor, spare, Facing.Down);
            floor.AdvanceTo(floor.NowMs + 10000);
            Assert.That(packer.Post, Is.EqualTo(table));
            Assert.That(packer.Working, Is.True);
            floor.AdvanceTo(floor.NowMs + 120000);
            Assert.That(floor.CratesShipped - crates, Is.GreaterThan(3));
        }

        [Test]
        public void AMenderWithNoWayShakesTheHeadAndGoesToOtherWork()
        {
            FactoryFloor floor = Line(out FactoryPiece spare);
            floor.Enter(Ann, At(8, 4));
            FactoryPiece table = floor.On(At(8, 1));
            while (!table.Worn) floor.AdvanceTo(floor.NowMs + 50);
            Shove(floor, spare, Facing.Up);
            long seen = floor.EventCount;
            floor.AdvanceTo(floor.NowMs + 20000);
            Assert.That(Count(floor, FloorEventKind.ShookHead, ref seen), Is.EqualTo(2), "the packer and the mender, once each");
            floor.AdvanceTo(floor.NowMs + 380000);
            Assert.That(table.Worn, Is.True, "it stays stopped");
            Assert.That(floor.FindPerson(Mender).Errand, Is.EqualTo(FloorErrand.None));
            floor.Walked(Ann, At(8, 3));
            Shove(floor, spare, Facing.Down);
            floor.AdvanceTo(floor.NowMs + 30000);
            Assert.That(table.Worn, Is.False, "one table moved, and it is mended");
        }

        [Test]
        public void NobodyIsEverShutIn()
        {
            var floor = new FactoryFloor(new FactoryFloorSpec("t.floor", 3, 4, 50, 1, 1500, 10, Tote));
            floor.Place(Plain, At(0, 1), Facing.Right);
            FactoryPiece box = floor.Place(Belt, At(2, 3), Facing.Right);
            floor.Enter("bea", At(0, 0));
            floor.Enter(Ann, At(2, 4));
            Must(floor, FloorOrderKind.TakeClipboard); Must(floor, FloorOrderKind.Grab, box.Id);
            Assert.That(floor.PushWouldBe(Ann, Facing.Up), Is.EqualTo(FloorAnswer.ShutsSomeoneIn));
            Assert.That(floor.Do(new FloorOrder(FloorOrderKind.Push, Ann, 0, Facing.Up)), Is.EqualTo(FloorAnswer.ShutsSomeoneIn));
            Assert.That(box.At, Is.EqualTo(At(2, 3)));
            floor.Do(new FloorOrder(FloorOrderKind.Leave, "bea"));
            Assert.That(floor.PushWouldBe(Ann, Facing.Up), Is.EqualTo(FloorAnswer.Done), "with nobody inside it may stand there");
        }
    }
}
