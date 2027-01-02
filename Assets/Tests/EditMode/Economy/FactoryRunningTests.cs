using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;
using NUnit.Framework;

namespace HiddenHarbours.Tests.Economy
{
    /// <summary>Belts, stations, full stops, crews and the hourly rate.</summary>
    public sealed class FactoryRunningTests
    {
        [Test]
        public void AStandingBeltTakesNothingFromTheTrough()
        {
            FactoryFloor floor = FactoryBench.Line();
            FactoryPiece trough = FactoryBench.First(floor, FactoryPieceKind.WashTrough);
            floor.Enter(FactoryBench.Ann, trough.StandingSquare);
            FactoryBench.Must(floor, FloorOrderKind.StepUp, FactoryBench.Ann, trough);
            FactoryBench.Must(floor, FloorOrderKind.StartWork, FactoryBench.Ann);
            FactoryBench.Pass(floor, trough.Spec.WorkMs + 500);
            Assert.That(floor.WeightMs, Is.Zero);
            Assert.That(trough.Finished, Is.EqualTo(FactoryGoods.RinsedTray), "it waits to be picked up");
            Assert.That(trough.Next.Goods, Is.EqualTo(FactoryGoods.None));
        }

        private const long Hour = 3600L * FactoryBench.Second;

        private static FactoryFloor Crewed(FactoryFloor floor)
        {
            for (int i = 0, n = 0; i < floor.PieceCount; i++)
            {
                FactoryPieceKind kind = floor.PieceAt(i).Kind;
                if (kind == FactoryPieceKind.WashTrough || kind == FactoryPieceKind.PackingTable)
                    floor.AddWorker("worker." + n++, FactoryBench.At(0, floor.Spec.Rows));
            }
            return floor;
        }

        [Test]
        public void ABeltHoldsOneTrayAndAFullOneStopsTheOneBehind()
        {
            var floor = FactoryBench.Line();
            floor.AddWorker(FactoryBench.Worker, FactoryBench.At(0, 5));   // washes; nobody packs
            FactoryFloorTests.Wind(floor, 60);
            FactoryBench.Pass(floor, 60 * FactoryBench.Second);
            for (int col = 3; col <= 7; col++)
                Assert.That(floor.On(FactoryBench.At(col, 1)).Goods, Is.EqualTo(FactoryGoods.RinsedTray), "belt " + col);
            var trough = FactoryBench.First(floor, FactoryPieceKind.WashTrough);
            var table = FactoryBench.First(floor, FactoryPieceKind.PackingTable);
            Assert.That(trough.Finished, Is.EqualTo(FactoryGoods.RinsedTray));
            Assert.That(table.Goods, Is.EqualTo(FactoryGoods.RinsedTray));
            Assert.That(trough.Goods, Is.EqualTo(FactoryGoods.MuddyTray), "washed, but it cannot leave the water yet");
            Assert.That(floor.Waiting, Is.EqualTo(100 - 8), "eight trays wait and the washing stops");
            Assert.That(floor.TroubleAt(table), Is.EqualTo(FactoryTrouble.NoHands));
            Assert.That(floor.TraysEverywhere(), Is.EqualTo(100));
        }

        [Test]
        public void GoodsEnterFromBehindAndEitherSideButNeverTheFront()
        {
            foreach (Facing from in new[] { Facing.Right, Facing.Down, Facing.Up, Facing.Left })
            {
                var floor = new FactoryFloor(FactoryBench.Floor(), 0);
                var into = floor.Place(FactoryBench.Belt, FactoryBench.At(5, 2), Facing.Right);
                var feeder = floor.Place(FactoryBench.Belt, FactoryBench.At(5, 2).Step(from, -1), from);
                bool open = from != Facing.Left;
                Assert.That(feeder.Next == into, Is.EqualTo(open), from.ToString());
                Assert.That(floor.TroubleAt(feeder), Is.EqualTo(open ? FactoryTrouble.None : FactoryTrouble.PointsWrongWay));
            }
        }

        [Test]
        public void TwoFeedersTakeTurns()
        {
            var floor = new FactoryFloor(FactoryBench.Floor(), 600);
            floor.Place(FactoryBench.TroughOf(1000), FactoryBench.At(1, 1), Facing.Right);
            floor.Place(FactoryBench.TroughOf(1000), FactoryBench.At(3, 4), Facing.Up);
            floor.Place(FactoryBench.Belt, FactoryBench.At(3, 1), Facing.Right);
            // the second trough's chute is at (3,3) and feeds (3,2), a belt running up into the side of the first
            var side = floor.Place(FactoryBench.Belt, FactoryBench.At(3, 2), Facing.Up);
            floor.Place(FactoryBench.Belt, FactoryBench.At(4, 1), Facing.Right);
            floor.Place(FactoryBench.TableOf(2000), FactoryBench.At(5, 1), Facing.Right);
            floor.Place(FactoryBench.Stand, FactoryBench.At(7, 1), Facing.Right);
            floor.Place(FactoryBench.Crank, FactoryBench.At(11, 0), Facing.Right);
            Assert.That(side.Next, Is.SameAs(floor.On(FactoryBench.At(3, 1))));
            Crewed(floor);
            FactoryBench.Pass(floor, 60 * FactoryBench.Second);
            int fromSide = 0, fromBehind = 0;
            for (int i = 0; i < 1200; i++)
            {
                long heard = floor.EventCount;
                floor.AdvanceTo(floor.NowMs + 50);
                for (long e = heard; floor.TryReadEvent(e, out FloorEvent happened); e++)
                {
                    if (happened.Kind != FloorEventKind.TrayMoved || !happened.At.Equals(FactoryBench.At(3, 1))) continue;
                    if (floor.On(FactoryBench.At(3, 1)).EnteredWay == Facing.Up) fromSide++; else fromBehind++;
                }
            }
            Assert.That(fromSide + fromBehind, Is.GreaterThan(10));
            Assert.That(Math.Abs(fromSide - fromBehind), Is.LessThanOrEqualTo(1), fromSide + " and " + fromBehind);
        }

        [Test]
        public void MistakesShowThemselves()
        {
            var floor = FactoryBench.Line();
            floor.Enter(FactoryBench.Ann, FactoryBench.At(5, 2));
            FactoryPiece turned = floor.On(FactoryBench.At(5, 1)), behind = floor.On(FactoryBench.At(4, 1));
            FactoryBench.Must(floor, FloorOrderKind.TakeClipboard, FactoryBench.Ann);
            FactoryBench.Must(floor, FloorOrderKind.Turn, FactoryBench.Ann, turned);
            FactoryBench.Must(floor, FloorOrderKind.HangClipboard, FactoryBench.Ann);
            floor.AddWorker(FactoryBench.Worker, FactoryBench.At(0, 5));
            FactoryFloorTests.Wind(floor, 60);
            FactoryBench.Pass(floor, 30 * FactoryBench.Second);
            Assert.That(floor.TroubleAt(turned), Is.EqualTo(FactoryTrouble.Gap), "a tray waits at the edge of nothing");
            Assert.That(behind.Goods, Is.Not.EqualTo(FactoryGoods.None), "and the rest pile up behind it");
            Assert.That(floor.On(FactoryBench.At(6, 1)).Goods, Is.EqualTo(FactoryGoods.None));

            var wrong = FactoryBench.Line();
            var last = wrong.On(FactoryBench.At(7, 1));
            wrong.StartWith(last, FactoryGoods.PackedLayer);
            FactoryFloorTests.Wind(wrong, 60);
            FactoryBench.Pass(wrong, 5 * FactoryBench.Second);
            Assert.That(last.Goods, Is.EqualTo(FactoryGoods.PackedLayer), "the packer shakes her head");
            Assert.That(wrong.TroubleAt(last), Is.EqualTo(FactoryTrouble.WrongGoods));
        }

        [Test]
        public void BeltsStandStillWhileTheClipboardIsOutButHandsKeepWorking()
        {
            var floor = Crewed(FactoryBench.Line());
            FactoryBench.Pass(floor, 60 * FactoryBench.Second);
            floor.Enter(FactoryBench.Ann, FactoryBench.At(5, 3));
            FactoryBench.Must(floor, FloorOrderKind.TakeClipboard, FactoryBench.Ann);
            int weight = floor.WeightMs;
            var belts = new List<int>();
            for (int col = 3; col <= 7; col++) belts.Add(floor.On(FactoryBench.At(col, 1)).ProgressMs);
            FactoryBench.Pass(floor, 60 * FactoryBench.Second);
            for (int col = 3; col <= 7; col++) Assert.That(floor.On(FactoryBench.At(col, 1)).ProgressMs, Is.EqualTo(belts[col - 3]));
            Assert.That(floor.WeightMs, Is.EqualTo(weight), "the weight waits too");
            Assert.That(FactoryBench.First(floor, FactoryPieceKind.WashTrough).Finished, Is.EqualTo(FactoryGoods.RinsedTray));
            Assert.That(FactoryBench.First(floor, FactoryPieceKind.PackingTable).Finished, Is.EqualTo(FactoryGoods.PackedLayer));
        }

        [Test]
        public void WindingLastsAMinuteAndHalfAWindLastsHalf()
        {
            var floor = FactoryBench.Line();
            var crank = FactoryBench.First(floor, FactoryPieceKind.Crank);
            floor.Enter(FactoryBench.Ann, FactoryBench.At(11, 1));
            FactoryBench.Must(floor, FloorOrderKind.StepUp, FactoryBench.Ann, crank);
            FactoryBench.Must(floor, FloorOrderKind.StartWork, FactoryBench.Ann);
            FactoryBench.Pass(floor, 2 * FactoryBench.Second);
            FactoryBench.Must(floor, FloorOrderKind.StopWork, FactoryBench.Ann);
            Assert.That(floor.WeightMs, Is.InRange(28000, 30000));
            FactoryBench.Must(floor, FloorOrderKind.StartWork, FactoryBench.Ann);
            FactoryBench.Pass(floor, 4 * FactoryBench.Second);
            FactoryBench.Must(floor, FloorOrderKind.StopWork, FactoryBench.Ann);
            Assert.That(floor.WeightMs, Is.InRange(59900, 60000));
            FactoryBench.Pass(floor, 59 * FactoryBench.Second);
            Assert.That(floor.BeltsRun, Is.True);
            FactoryBench.Pass(floor, FactoryBench.Second);
            Assert.That(floor.BeltsRun, Is.False);
        }

        [Test]
        public void StepUpAndTheWorkerTakesTheOtherJob()
        {
            var floor = FactoryBench.Line();
            FactoryPiece trough = FactoryBench.First(floor, FactoryPieceKind.WashTrough), table = FactoryBench.First(floor, FactoryPieceKind.PackingTable);
            floor.AddWorker(FactoryBench.Worker, FactoryBench.At(0, 5), table.Id);
            Assert.That(table.Post, Is.EqualTo(FactoryBench.Worker));
            floor.Enter(FactoryBench.Ann, FactoryBench.At(8, 3));
            FactoryBench.Must(floor, FloorOrderKind.StepUp, FactoryBench.Ann, table);
            Assert.That(table.Post, Is.EqualTo(FactoryBench.Ann));
            Assert.That(trough.Post, Is.EqualTo(FactoryBench.Worker));
            floor.Walked(FactoryBench.Ann, FactoryBench.At(7, 4));
            Assert.That(table.Post, Is.Null, "walking off leaves the job");
            floor.Enter(FactoryBench.Bea, FactoryBench.At(7, 3));
            FactoryBench.Must(floor, FloorOrderKind.StepUp, FactoryBench.Bea, table);
            floor.Walked(FactoryBench.Ann, FactoryBench.At(9, 2));
            Assert.That(FactoryBench.Ask(floor, FloorOrderKind.StepUp, FactoryBench.Ann, table), Is.EqualTo(FloorAnswer.PostTaken));
        }

        [Test]
        public void AWorkerStillWalkingToTheJobIsNotForgottenInAnEmptyHour()
        {
            var floor = FactoryBench.Line(changeJobMs: 1500);
            FactoryPiece trough = FactoryBench.First(floor, FactoryPieceKind.WashTrough);
            floor.AddWorker(FactoryBench.Worker, FactoryBench.At(0, 5), FactoryBench.First(floor, FactoryPieceKind.PackingTable).Id);
            floor.Enter(FactoryBench.Ann, FactoryBench.At(8, 3));
            FactoryBench.Must(floor, FloorOrderKind.StepUp, FactoryBench.Ann, FactoryBench.First(floor, FactoryPieceKind.PackingTable));
            FactoryBench.Pass(floor, 1450);
            Assert.That(trough.ProgressMs, Is.Zero, "not there yet");
            FactoryBench.Pass(floor, Hour);
            Assert.That(floor.Waiting, Is.LessThan(100), "washing once there, however long nobody looked");
        }

        [Test]
        public void AFullShippingCornerStopsTheLineAndNothingFalls()
        {
            var floor = Crewed(FactoryBench.Line(100, 2));
            FactoryBench.Pass(floor, Hour);
            Assert.That(floor.CratesShipped, Is.EqualTo(2));
            var stand = FactoryBench.First(floor, FactoryPieceKind.CrateStand);
            Assert.That(stand.LayersHeld, Is.EqualTo(4));
            Assert.That(floor.TroubleAt(stand), Is.EqualTo(FactoryTrouble.WaitingForRoom));
            Assert.That(floor.TraysEverywhere(), Is.EqualTo(100));
            Assert.That(floor.CollectCrates(5), Is.EqualTo(2));
            FactoryBench.Pass(floor, FactoryBench.Second);
            Assert.That(floor.CratesShipped, Is.EqualTo(1), "and starts again as soon as there is room");
        }

        [Test]
        public void ARingOfFullBeltsWaitsAndLosesNothing()
        {
            var floor = new FactoryFloor(FactoryBench.Floor(), 0);
            var ring = new[]
            {
                floor.Place(FactoryBench.Belt, FactoryBench.At(3, 1), Facing.Right), floor.Place(FactoryBench.Belt, FactoryBench.At(4, 1), Facing.Down),
                floor.Place(FactoryBench.Belt, FactoryBench.At(4, 2), Facing.Left), floor.Place(FactoryBench.Belt, FactoryBench.At(3, 2), Facing.Up),
            };
            floor.Place(FactoryBench.Crank, FactoryBench.At(11, 0), Facing.Right);
            foreach (FactoryPiece belt in ring) { Assert.That(belt.Next, Is.Not.Null); floor.StartWith(belt, FactoryGoods.RinsedTray); }
            FactoryFloorTests.Wind(floor, 60);
            FactoryBench.Pass(floor, 60 * FactoryBench.Second);
            Assert.That(floor.TraysEverywhere(), Is.EqualTo(4));
        }

        /// <summary>
        /// An hour watched frame by frame, in uneven frames, against the same hour asked for once. Sixty
        /// layouts: different lengths, corners, second troughs, times, goods and room.
        /// </summary>
        [Test]
        public void AnHourWatchedIsAnHourAway()
        {
            int limitedByGoods = 0, limitedByRoom = 0, atFullRate = 0, unfinished = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                var watched = SomeLayout(seed, out bool complete);
                var away = SomeLayout(seed, out _);
                var frames = new Random(seed + 1000);
                long promised = away.CrewedTraysIn(Hour);
                long start = FactoryBench.Packed(away), all = away.TraysEverywhere(), now = 0;
                away.AdvanceTo(Hour);
                while (now < Hour) { now = Math.Min(Hour, now + 5 + frames.Next(120)); watched.AdvanceTo(now); }
                Assert.That(watched.Fingerprint(), Is.EqualTo(away.Fingerprint()), "layout " + seed);
                Assert.That(FactoryBench.Packed(watched), Is.EqualTo(FactoryBench.Packed(away)));
                Assert.That(away.TraysEverywhere(), Is.EqualTo(all));
                long made = FactoryBench.Packed(away) - start;
                if (!complete) { unfinished++; Assert.That(promised, Is.Zero); Assert.That(made, Is.Zero); continue; }
                long rate = TableRate(away), lines = Count(away, FactoryPieceKind.PackingTable);   // each line may be mid-tray
                if (promised == CrewedLineRate.TraysIn(rate, Hour))
                {
                    atFullRate++;
                    long filling = CrewedLineRate.TraysIn(rate, 40L * FactoryBench.Second) + 2;
                    Assert.That(made, Is.InRange(promised - filling, promised + lines), "layout " + seed);
                    long before = FactoryBench.Packed(away);
                    if (away.Waiting < 2 * promised) continue;
                    away.AdvanceTo(2 * Hour);
                    Assert.That(FactoryBench.Packed(away) - before, Is.InRange(promised - lines, promised + lines), "a line already full keeps its rate");
                }
                else
                {
                    if (away.CratesShipped == away.CratesRoom) limitedByRoom++; else limitedByGoods++;
                    Assert.That(made, Is.EqualTo(promised), "layout " + seed);
                }
            }
            Assert.That(Math.Min(Math.Min(limitedByGoods, limitedByRoom), Math.Min(atFullRate, unfinished)), Is.GreaterThan(3),
                limitedByGoods + " by goods, " + limitedByRoom + " by room, " + atFullRate + " at rate, " + unfinished + " unfinished");
        }

        /// <summary>A week in one leap against the same week in short stretches, which never skip a round.</summary>
        [TestCase(3000, 4000, 100000, 100000)] [TestCase(2650, 4350, 100000, 100000)] [TestCase(5000, 1500, 100000, 100000)]
        [TestCase(3000, 4000, 1777, 100000)] [TestCase(3000, 4000, 100000, 333)]
        public void AWeekInOneLeapIsStillTheSameWeek(int washMs, int packMs, int goods, int room)
        {
            const long Week = 7L * 24 * 75 * FactoryBench.Second, Stretch = 59L * FactoryBench.Second;
            FactoryFloor leap = null, walked = null;
            for (int i = 0; i < 2; i++)
            {
                var floor = new FactoryFloor(FactoryBench.Floor(room: room), goods);
                floor.Place(FactoryBench.TroughOf(washMs), FactoryBench.At(1, 1), Facing.Right);
                for (int col = 3; col <= 7; col++) floor.Place(FactoryBench.Belt, FactoryBench.At(col, 1), Facing.Right);
                floor.Place(FactoryBench.TroughOf(washMs + 700), FactoryBench.At(6, 3), Facing.Up);
                floor.Place(FactoryBench.TableOf(packMs), FactoryBench.At(8, 1), Facing.Right);
                floor.Place(FactoryBench.Stand, FactoryBench.At(10, 1), Facing.Right);
                floor.Place(FactoryBench.Crank, FactoryBench.At(11, 0), Facing.Right);
                Crewed(floor);
                if (i == 0) leap = floor; else walked = floor;
            }
            // One leaps in small helpings, as it would over many frames; the other never sees a whole round.
            int helpings = 1;
            while (!leap.AdvanceTowards(Week, 50)) helpings++;
            Assert.That(helpings, Is.LessThan(2000), "what it has seen is kept from helping to helping");
            while (walked.NowMs < Week) walked.AdvanceTo(Math.Min(Week, walked.NowMs + Stretch));
            Assert.That(leap.Fingerprint(), Is.EqualTo(walked.Fingerprint()));
            leap.AdvanceTo(Week + 30 * FactoryBench.Second); walked.AdvanceTo(Week + 30 * FactoryBench.Second);
            Assert.That(leap.Fingerprint(), Is.EqualTo(walked.Fingerprint()), "and it goes on the same way");
            Assert.That(leap.TraysEverywhere(), Is.EqualTo(goods));
        }

        [Test]
        public void ThePushedCrateStandKeepsItsCrate()
        {
            var floor = Crewed(FactoryBench.Line());
            var stand = FactoryBench.First(floor, FactoryPieceKind.CrateStand);
            while (stand.LayersHeld < 3) FactoryBench.Pass(floor, 50);
            floor.Enter(FactoryBench.Ann, FactoryBench.At(10, 2));
            FactoryBench.Must(floor, FloorOrderKind.TakeClipboard, FactoryBench.Ann);
            FactoryBench.Must(floor, FloorOrderKind.Grab, FactoryBench.Ann, stand);
            FactoryBench.Must(floor, FloorOrderKind.Push, FactoryBench.Ann, null, Facing.Down);
            Assert.That(stand.LayersHeld, Is.EqualTo(3));
            Assert.That(FactoryBench.First(floor, FactoryPieceKind.Tote), Is.Null);
        }

        [Test]
        public void HandWorkIsAddedOnTopOfTheCrew()
        {
            FactoryFloor alone = Crewed(FactoryBench.Line(5000)), helped = Crewed(FactoryBench.Line(5000));
            foreach (FactoryFloor floor in new[] { alone, helped })
                floor.Place(FactoryBench.Trough, FactoryBench.At(1, 4), Facing.Right);
            var spare = helped.On(FactoryBench.At(1, 4));
            var last = helped.On(FactoryBench.At(7, 1));
            helped.Enter(FactoryBench.Ann, FactoryBench.At(2, 5));
            Assert.That(spare.StandingSquare, Is.EqualTo(FactoryBench.At(2, 5)));
            FactoryBench.Must(helped, FloorOrderKind.StepUp, FactoryBench.Ann, spare);
            FactoryBench.Must(helped, FloorOrderKind.StartWork, FactoryBench.Ann);
            long hour = 75L * FactoryBench.Second;
            alone.AdvanceTo(hour); helped.AdvanceTo(hour);
            Assert.That(FactoryBench.Packed(helped), Is.EqualTo(FactoryBench.Packed(alone)), "the crew's own count does not suffer");
            Assert.That(spare.Finished, Is.EqualTo(FactoryGoods.RinsedTray), "and her tray is there besides");
            Assert.That(last.Goods, Is.Not.EqualTo(FactoryGoods.None));
        }

        /// <summary>The plan's own question. She walks at the game's walking pace and wastes no time.</summary>
        [Test]
        public void TheBeltReallyHelps()
        {
            double hand = ByHand(12), belt = WithTheBelt(28), pair = WithAWorker(28);
            TestContext.WriteLine("seconds per tray: by hand " + hand.ToString("0.0") + ", with the belt " + belt.ToString("0.0") +
                                  ", with a second worker " + pair.ToString("0.0"));
            Assert.That(belt, Is.LessThan(hand * 0.8));
            Assert.That(pair, Is.LessThan(belt * 0.7));
        }

        /// <summary>The floor may not go looking for somebody, or know a clock, a scene or a save.</summary>
        [Test]
        public void TheRulesKnowNoSceneAndNoOnePlayer()
        {
            const string Folder = "Assets/_Project/Code/Economy/Factory";
            var forbidden = new Regex(@"LocalPlayerKey|PlayerTransform|GameServices|Find(?:First|Any)?Objects?(?:ByType|OfType)|FindWithTag|Camera\s*\.\s*main|" +
                                      @"\bstatic\s+(?!readonly|class|bool|int|long|void|ulong|FactoryGoods|FloorCell|Facing|partial)\w+|SaveData|Time\s*\.\s*\w+|DateTime|Random");
            var lookups = new Regex(@"LocalPlayerKey|PlayerTransform|PlayerStrength|FindWithTag|Camera\s*\.\s*main|SaveData|SaveStore");
            int read = 0;
            foreach (string path in Directory.GetFiles(Folder, "*.cs", SearchOption.AllDirectories))
            {
                string source = File.ReadAllText(path);
                read++;
                if (path.Replace('\\', '/').Contains("/Grey/"))
                {
                    // The place around the rules may draw and listen, but it is handed its person too.
                    Assert.That(lookups.Match(source).Value, Is.Empty, path);
                    continue;
                }
                Assert.That(forbidden.Match(source).Value, Is.Empty, path);
                if (!path.EndsWith("Def.cs", StringComparison.Ordinal))
                    Assert.That(source.Contains("UnityEngine"), Is.False, path + " should stay plain code");
            }
            Assert.That(read, Is.GreaterThan(5));
        }

        private static double Walk(FloorCell from, FloorCell to)
        {
            const double MetresPerSecond = 3.0;
            int dx = from.Col - to.Col, dy = from.Row - to.Row;
            return Math.Sqrt(dx * dx + dy * dy) / MetresPerSecond * FactoryBench.Second;
        }

        private static void Go(FactoryFloor floor, FloorCell to)
        {
            var person = floor.FindPerson(FactoryBench.Ann);
            FactoryBench.Pass(floor, (long)Math.Ceiling(Walk(person.Cell, to) / 50) * 50);
            floor.Walked(FactoryBench.Ann, to);
        }

        private static void WorkUntil(FactoryFloor floor, FactoryPiece at, Func<bool> done)
        {
            Go(floor, at.StandingSquare);
            FactoryBench.Must(floor, FloorOrderKind.StepUp, FactoryBench.Ann, at);
            FactoryBench.Must(floor, FloorOrderKind.StartWork, FactoryBench.Ann);
            for (int i = 0; i < 4000 && !done(); i++) FactoryBench.Pass(floor, 50);
            Assert.That(done(), Is.True);
            FactoryBench.Must(floor, FloorOrderKind.StopWork, FactoryBench.Ann);
        }

        private static double ByHand(int trays)
        {
            var floor = new FactoryFloor(FactoryBench.Floor(), 1000);
            var trough = floor.Place(FactoryBench.Trough, FactoryBench.At(1, 1), Facing.Right);
            var table = floor.Place(FactoryBench.Table, FactoryBench.At(8, 1), Facing.Right);
            floor.Place(FactoryBench.Stand, FactoryBench.At(10, 1), Facing.Right);
            floor.Enter(FactoryBench.Ann, trough.StandingSquare);
            for (int i = 0; i < trays; i++)
            {
                WorkUntil(floor, trough, () => trough.Finished != FactoryGoods.None);
                FactoryBench.Must(floor, FloorOrderKind.PickUp, FactoryBench.Ann, trough);
                Go(floor, table.StandingSquare);
                FactoryBench.Must(floor, FloorOrderKind.PutIn, FactoryBench.Ann, table);
                long made = FactoryBench.Packed(floor);
                WorkUntil(floor, table, () => FactoryBench.Packed(floor) > made);
            }
            Go(floor, trough.StandingSquare);
            return floor.NowMs / (double)FactoryBench.Second / trays;
        }

        private static double WithTheBelt(int trays)
        {
            var floor = FactoryBench.Line(1000);
            FactoryPiece trough = FactoryBench.First(floor, FactoryPieceKind.WashTrough), table = FactoryBench.First(floor, FactoryPieceKind.PackingTable),
                crank = FactoryBench.First(floor, FactoryPieceKind.Crank);
            floor.Enter(FactoryBench.Ann, crank.StandingSquare);
            while (FactoryBench.Packed(floor) < trays)
            {
                WorkUntil(floor, crank, () => floor.WeightMs >= crank.Spec.RunMs - 200);
                long made = FactoryBench.Packed(floor);
                int queued = floor.Waiting - 8;   // five belts, the table and two at the trough
                WorkUntil(floor, trough, () => floor.Waiting <= queued && trough.Finished != FactoryGoods.None && trough.ProgressMs >= trough.Spec.WorkMs);
                WorkUntil(floor, table, () => FactoryBench.Packed(floor) >= made + 8);
            }
            return floor.NowMs / (double)FactoryBench.Second / FactoryBench.Packed(floor);
        }

        private static double WithAWorker(int trays)
        {
            var floor = FactoryBench.Line(1000);
            FactoryPiece trough = FactoryBench.First(floor, FactoryPieceKind.WashTrough), crank = FactoryBench.First(floor, FactoryPieceKind.Crank);
            floor.AddWorker(FactoryBench.Worker, FactoryBench.At(0, 5), FactoryBench.First(floor, FactoryPieceKind.PackingTable).Id);
            floor.Enter(FactoryBench.Ann, crank.StandingSquare);
            while (FactoryBench.Packed(floor) < trays)
            {
                WorkUntil(floor, crank, () => floor.WeightMs >= crank.Spec.RunMs - 200);
                WorkUntil(floor, trough, () => floor.WeightMs < 3000);
            }
            return floor.NowMs / (double)FactoryBench.Second / FactoryBench.Packed(floor);
        }

        private static int Count(FactoryFloor floor, FactoryPieceKind kind)
        {
            int count = 0;
            for (int i = 0; i < floor.PieceCount; i++) if (floor.PieceAt(i).Kind == kind) count++;
            return count;
        }

        private static long TableRate(FactoryFloor floor)
        {
            long rate = 0;
            for (int i = 0; i < floor.PieceCount; i++) rate += floor.PieceAt(i).CrewedRate;
            return rate;
        }

        /// <summary>One or two lines on a wide floor, some with a corner, a second trough or a gap.</summary>
        private static FactoryFloor SomeLayout(int seed, out bool complete)
        {
            var dice = new Random(seed);
            int waiting = dice.Next(3) == 0 ? dice.Next(5, 300) : 100000, room = dice.Next(3) == 0 ? dice.Next(1, 60) : 100000;
            var floor = new FactoryFloor(FactoryBench.Floor(24, 14, room, dice.Next(4) * 500), waiting);
            complete = true;
            int lines = dice.Next(1, 3);
            bool anyBelt = false, gap = dice.Next(4) == 0;
            if (gap) lines = 1;
            for (int line = 0; line < lines; line++)
            {
                int top = 1 + line * 7, belts = dice.Next(0, 9), at = 3;
                floor.Place(FactoryBench.TroughOf(dice.Next(20, 160) * 50), FactoryBench.At(1, top), Facing.Right);
                int missing = gap && belts > 0 ? dice.Next(belts) : -1;
                bool corner = belts > 2 && dice.Next(2) == 0;
                int row = top;
                for (int i = 0; i < belts; i++)
                {
                    anyBelt = true;
                    if (i == missing) { complete = false; at++; continue; }
                    if (corner && i == 1 && missing < 0)
                    {
                        floor.Place(FactoryBench.Belt, FactoryBench.At(at, row), Facing.Down);
                        row++;
                        floor.Place(FactoryBench.Belt, FactoryBench.At(at++, row), Facing.Right);
                        continue;
                    }
                    floor.Place(FactoryBench.Belt, FactoryBench.At(at++, row), Facing.Right);
                }
                if (missing < 0 && belts > 4 && dice.Next(2) == 0)   // a second trough, coming in from below
                    floor.Place(FactoryBench.TroughOf(dice.Next(20, 160) * 50), FactoryBench.At(at - 2, row + 2), Facing.Up);
                floor.Place(FactoryBench.TableOf(dice.Next(20, 160) * 50), FactoryBench.At(at, row), Facing.Right);
                floor.Place(FactoryBench.Stand, FactoryBench.At(at + 2, row), Facing.Right);
            }
            if (anyBelt) floor.Place(FactoryBench.Crank, FactoryBench.At(23, 0), Facing.Right);
            return Crewed(floor);
        }
    }
}
