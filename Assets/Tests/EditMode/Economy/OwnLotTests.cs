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
    /// <summary>The camper's lot: its data, its nights, and three days worked through its buttons without a screen.</summary>
    public sealed class OwnLotTests
    {
        private const string Path = "Assets/_Project/Data/OwnLot/CamperTestLot.asset";
        private const int Wake = 6;
        private static readonly LotFeel Hands = new LotFeel { ReachSeconds = 0.18f, BackSeconds = 0.17f, StrokeLands = 0.6f, DoorSeconds = 0.6f, NoSeconds = 1f };
        private static readonly FactoryFeel Feel = new FactoryFeel
            { WalkSpeed = 3f, RunSpeed = 5.5f, LoadedWalk = 1f, PushSeconds = 0.26f, PushDelay = 0.1f, HomePause = 0.35f, SquarePause = 0.12f, BodyHalf = 0.28f };

        private static OwnLotDef Def() => AssetDatabase.LoadAssetAtPath<OwnLotDef>(Path);
        private static IEnumerable<LotPieceDef> Pieces() => AssetDatabase.FindAssets("t:LotPieceDef")
            .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<LotPieceDef>);

        // ---- the data ----

        [Test]
        public void EveryPieceIsWhole()
        {
            LotPieceDef[] all = Pieces().ToArray();
            Assert.That(all.Select(it => it.Id), Is.Unique);
            Assert.That(all.Select(it => it.Kind).Distinct().Count(), Is.EqualTo(Enum.GetValues(typeof(LotKind)).Length));
            foreach (LotPieceDef it in all)
            {
                Assert.That(it.Id, Does.Match(@"^lotpiece\.[a-z][a-z0-9_]*$"));
                Assert.That(it.Name, Is.Not.Empty);
                Assert.That(it.Spec.Length, Is.EqualTo(it.Length));
            }
        }

        [Test]
        public void TheLotStandsAsDrawnAndCannotBeClearedInADay()
        {
            OwnLotDef def = Def();
            var lot = new Lot(def);
            Assert.That(lot.Floor.PieceCount, Is.EqualTo(def.Start.Count));
            LotPieceDef[] heaps = def.Start.Select(it => it.Piece).Where(it => it.IsHeap).ToArray();
            Assert.That(heaps.Length, Is.EqualTo(10));
            Assert.That(heaps.Select(it => it.Strokes).Distinct().Count(), Is.EqualTo(3), "three sizes");
            Assert.That(heaps.Sum(it => it.Strokes), Is.GreaterThan(2 * def.StrokesADay));
            Assert.That(def.ToSetDown.Count, Is.EqualTo(6));
            int boards = def.FirstBoards + heaps.Sum(it => it.GivesBoards), coins = def.FirstCoins + heaps.Sum(it => it.GivesCoins);
            Assert.That(def.ToSetDown.Sum(it => it.CostBoards), Is.LessThanOrEqualTo(boards), "the ground itself holds enough for one of each");
            Assert.That(def.ToSetDown.Sum(it => it.CostCoins), Is.LessThanOrEqualTo(coins));
        }

        // ---- nights ----

        [Test]
        public void AFishDriesInOneClearNightAndTwoOfFog()
        {
            long evening = 20 * LotNight.Hour, morning = LotNight.Day + 7 * LotNight.Hour;
            Assert.That(LotNight.Dryness(evening, evening + 3600, Wake, _ => false, 2, 1), Is.Zero);
            Assert.That(LotNight.Dryness(evening, morning, Wake, _ => false, 2, 1), Is.EqualTo(2));
            Assert.That(LotNight.Dryness(evening, morning, Wake, _ => true, 2, 1), Is.EqualTo(1));
            Assert.That(LotNight.Dryness(evening, morning + LotNight.Day, Wake, _ => true, 2, 1), Is.EqualTo(2));
        }

        [Test]
        public void ABedGrowsOnlyAfterWaterOrFog()
        {
            long sown = 10 * LotNight.Hour, after = 3 * LotNight.Day + 7 * LotNight.Hour;
            Assert.That(LotNight.Grown(sown, 0UL, after, Wake, _ => false, 5), Is.Zero);
            Assert.That(LotNight.Grown(sown, 0b101UL, after, Wake, _ => false, 5), Is.EqualTo(2));
            Assert.That(LotNight.Grown(sown, 0b101UL, after, Wake, night => night == 1, 5), Is.EqualTo(3));
        }

        [Test]
        public void OneEggAMorningUntilTheNestIsFull()
        {
            long built = 15 * LotNight.Hour;
            Assert.That(LotNight.Eggs(built, built + 1000, Wake, 3), Is.Zero);
            Assert.That(LotNight.Eggs(built, LotNight.Day + 5 * LotNight.Hour, Wake, 3), Is.Zero, "not before waking");
            Assert.That(LotNight.Eggs(built, LotNight.Day + 6 * LotNight.Hour, Wake, 3), Is.EqualTo(1));
            Assert.That(LotNight.Eggs(built, 9 * LotNight.Day, Wake, 3), Is.EqualTo(3));
        }

        // ---- rules ----

        [Test]
        public void ArmsGiveOutAndSleepBringsThemBack()
        {
            var lot = new Lot(Def());
            while (lot.StrokesLeft > 0)
            {
                Assert.That(lot.Do(AnyHeap(lot)), Is.EqualTo(LotAct.Clear));
                if (lot.Carrying != LotGoods.None) Assert.That(lot.Do(lot.First(LotKind.StoreBox)), Is.EqualTo(LotAct.PutIn));
            }
            int pieces = lot.Floor.PieceCount;
            Assert.That(lot.Do(AnyHeap(lot)), Is.EqualTo(LotAct.ArmsDone));
            Assert.That(lot.Floor.PieceCount, Is.EqualTo(pieces));
            lot.Sleep();
            Assert.That(lot.StrokesLeft, Is.EqualTo(lot.Def.StrokesADay));
            Assert.That(lot.Day, Is.EqualTo(1));
        }

        private static LotThing AnyHeap(Lot lot)
        {
            for (int i = 0; i < lot.Floor.PieceCount; i++)
            {
                LotThing thing = lot.Find(lot.Floor.PieceAt(i).Id);
                if (thing.Def.IsHeap) return thing;
            }
            throw new InvalidOperationException("no heap left");
        }

        [Test]
        public void AFootprintThatDoesNotFitCostsNothing()
        {
            var lot = new Lot(Def());
            LotPieceDef garden = lot.Def.ToSetDown.First(it => it.Kind == LotKind.GardenBed);
            Assert.That(lot.SetDown(garden, new FloorCell(5, 3), Facing.Right, out _), Is.EqualTo(LotAct.DoesNotFit), "the camper's door stays free");
            Assert.That(lot.SetDown(garden, new FloorCell(8, 5), Facing.Right, out _), Is.EqualTo(LotAct.DoesNotFit), "a heap lies there");
            Assert.That(lot.Boards, Is.EqualTo(lot.Def.FirstBoards));
            Assert.That(lot.Coins, Is.EqualTo(lot.Def.FirstCoins));
        }

        [Test]
        public void ThePriceDecidesWhoBuys()
        {
            var sold = new List<int>();
            for (int step = 0; step < 3; step++)
            {
                var lot = new Lot(Def());
                LotThing table = lot.First(LotKind.SellTable);
                while (lot.PriceStep != step) lot.Do(table);
                lot.Do(lot.First(LotKind.FishTub));
                Assert.That(lot.Do(table), Is.EqualTo(LotAct.PutIn));
                lot.Sleep();
                Assert.That(lot.Visits.Count, Is.EqualTo(3), "whoever was still to come has been");
                sold.Add(lot.Visits.Count(it => it.Answer == VisitAnswer.Bought));
                Assert.That(lot.Tin, Is.EqualTo(lot.Visits.Sum(it => it.Coins)));
            }
            Assert.That(sold[0], Is.EqualTo(1), "cheap fresh fish goes to the one who wants it");
            Assert.That(sold[2], Is.Zero);
        }

        // ---- three days through the buttons ----

        private static Lot ThreeDays(int heading, float step, out float seconds)
        {
            OwnLotDef def = Def();
            var lot = new Lot(def);
            var me = new FactoryWalker(lot.Floor, "ann", new FloorCell(def.Doorstep.x, def.Doorstep.y), new FloorCell(def.Nail.x, def.Nail.y), Feel, def.HoldSeconds,
                LotGrey.FrameOf(def, heading));
            var hands = new LotHands(lot, Hands);
            me.Hands = hands;
            var hand = new LotRoutine(lot, me, hands);
            using IEnumerator<FactoryButtons> round = hand.ThreeDays().GetEnumerator();
            bool night = false;
            for (bool more = true; more;)
            {
                me.Step(hand.Next(round, step, out more), step);
                if (night) { lot.Sleep(); hands.WakeUp(); }
                night = hands.Asleep;
            }
            seconds = hand.Seconds;
            return lot;
        }

        [Test]
        public void TheSameThreeDaysAtEveryHeading()
        {
            Lot first = null;
            for (int heading = 0; heading < FloorFrame.Headings; heading++)
            {
                Lot lot = ThreeDays(heading, 1f / 60f, out float seconds);
                TestContext.WriteLine("heading " + heading + ": " + seconds + " s of hands, " + lot.Cleared + " heaps, " + lot.Built + " built, " + lot.CoinsTaken + " coins");
                Assert.That(lot.Day, Is.EqualTo(3));
                Assert.That(lot.Built, Is.EqualTo(4));
                Assert.That(lot.CoinsTaken, Is.GreaterThan(0));
                first ??= lot;
                Assert.That(lot.Fingerprint(), Is.EqualTo(first.Fingerprint()), "heading " + heading);
            }
        }

        [Test]
        public void NothingMovesBeforeTheHandIsOnIt()
        {
            OwnLotDef def = Def();
            var lot = new Lot(def);
            var me = new FactoryWalker(lot.Floor, "ann", new FloorCell(def.Doorstep.x, def.Doorstep.y), new FloorCell(def.Nail.x, def.Nail.y), Feel, def.HoldSeconds, LotGrey.FrameOf(def, 1));
            var hands = new LotHands(lot, Hands);
            me.Hands = hands;
            var hand = new LotRoutine(lot, me, hands);
            using IEnumerator<FactoryButtons> round = hand.FirstDay().GetEnumerator();
            int changes = 0;
            for (bool more = true; more;)
            {
                ulong before = lot.Fingerprint();
                bool busy = hands.Busy, reaches = busy && !hands.Touched && hands.Gone > 0.8f * hands.TouchAt;
                float gone = hands.Gone;
                int orders = me.Orders;
                me.Step(hand.Next(round, 1f / 60f, out more), 1f / 60f);
                if (lot.Fingerprint() == before) continue;
                changes++;
                // The clipboard and the walker's own square are the floor's; everything of the lot's waits for the touch.
                bool floorOnly = me.Orders != orders || !busy;
                Assert.That(floorOnly || reaches, "changed with the hand " + gone + " of the way");
            }
            Assert.That(changes, Is.GreaterThan(20));
        }

        [Test]
        public void ANightIsTheSameHoweverOftenTheClockIsRead()
        {
            Lot a = new Lot(Def()), b = new Lot(Def());
            foreach (Lot lot in new[] { a, b }) { lot.Do(lot.First(LotKind.FishTub)); lot.Do(lot.First(LotKind.SellTable)); }
            for (long now = a.Now; now < 20 * LotNight.Hour; now += 77) a.AdvanceTo(now);
            a.Sleep(); b.Sleep();
            Assert.That(a.Fingerprint(), Is.EqualTo(b.Fingerprint()));
        }
    }
}
