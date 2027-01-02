using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>What a finished lap leaves behind, and what the neighbours make of it.</summary>
    public class LoopBookTests
    {
        private const string Quad = "vehicle.utility_quad", Bike = "vehicle.enduro_250";
        private DirtLoopDef _loop;
        private SessionLoopNumbers _numbers;
        private LoopBook _book;
        private LoopPostedTime[] _posted;
        private Purse _purse;

        private sealed class Purse : IWallet
        {
            public int Money { get; private set; }
            public int Balance => Money;
            public void Add(int amount) => Money += amount;
            public bool TrySpend(int amount) { if (amount > Money) return false; Money -= amount; return true; }
        }

        private sealed class KeptInMemory : ISaveService
        {
            public SaveData Current { get; } = SaveMigration.NewGame();
            public bool GetFlag(string key) => false;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        private sealed class Notes : IFlagStore
        {
            public readonly HashSet<string> Set_ = new HashSet<string>();
            public bool Get(string flag) => Set_.Contains(flag);
            public void Set(string flag, bool value) { if (value) Set_.Add(flag); else Set_.Remove(flag); }
        }

        [SetUp]
        public void SetUp()
        {
            _loop = AssetDatabase.LoadAssetAtPath<DirtLoopDef>("Assets/_Project/Data/Racing/StPetersHeath.asset");
            _numbers = new SessionLoopNumbers();
            _book = new LoopBook(_loop, _numbers);
            _posted = _loop.TimesFor(Quad);
            _purse = new Purse();
        }

        private LoopBook.Entry Lap(float seconds, int day = 3, string on = Quad)
            => _book.Finish(on, seconds, _posted, null, _purse, day);

        [Test]
        public void TheFirstLapIsKeptButIsNoNewBest()
        {
            LoopBook.Entry first = Lap(70.24f);
            Assert.That(first.NewBest, Is.False);
            Assert.That(_purse.Balance, Is.Zero);
            Assert.That(_book.Best(Quad), Is.EqualTo(70.2f).Within(1e-4f));
            Assert.That(_book.Best(Bike), Is.Zero, "each machine has her own");
        }

        [Test]
        public void ANewBestPaysOnceADayInAll()
        {
            Lap(70f); Lap(50f, on: Bike);
            Assert.That(Lap(69f).Coins, Is.EqualTo(_loop.DailyCoins));
            LoopBook.Entry again = Lap(68f);
            Assert.That(again.NewBest, Is.True);
            Assert.That(again.Coins, Is.Zero);
            Assert.That(Lap(49f, on: Bike).Coins, Is.Zero, "the day is paid, whatever is ridden");
            Assert.That(Lap(67f, day: 4).Coins, Is.EqualTo(_loop.DailyCoins));
            Assert.That(_purse.Balance, Is.EqualTo(2 * _loop.DailyCoins));
        }

        /// <summary>The game is closed and opened again: the same best, and the same day stays paid.</summary>
        [Test]
        public void ARestartNeitherForgetsTheBestNorPaysTheSameDayTwice()
        {
            ISaveService was = GameServices.Save;
            try
            {
                GameServices.Save = new KeptInMemory();
                var before = new LoopBook(_loop, LoopBook.KeptNumbers());
                before.Finish(Quad, 70f, _posted, GameServices.Save, _purse, 3);
                before.Finish(Quad, 69f, _posted, GameServices.Save, _purse, 3);
                Assert.That(_purse.Balance, Is.EqualTo(_loop.DailyCoins));

                var after = new LoopBook(_loop, LoopBook.KeptNumbers());
                Assert.That(after.Best(Quad), Is.EqualTo(69f).Within(1e-4f), "the best time");
                after.Finish(Quad, 68f, _posted, GameServices.Save, _purse, 3);
                after.Finish(Quad, 67f, _posted, GameServices.Save, _purse, 3);
                Assert.That(_purse.Balance, Is.EqualTo(_loop.DailyCoins), "the day was paid already");
            }
            finally { GameServices.Save = was; }
        }

        [Test]
        public void TheFirstDayOfAllCanBePaidToo()
        {
            Lap(70f, day: 0);
            Assert.That(Lap(69f, day: 0).Coins, Is.EqualTo(_loop.DailyCoins));
            Assert.That(Lap(68f, day: 0).Coins, Is.Zero);
        }

        [Test]
        public void ALapThatShowsTheSameTenthBeatsNothing()
        {
            Lap(70.04f);
            Assert.That(Lap(69.96f).NewBest, Is.False);
            float fair = _posted[1].Seconds;
            Assert.That(LoopPostedTime.Beaten(_posted, fair - 0.02f), Is.EqualTo(1));
            Assert.That(LoopPostedTime.Beaten(_posted, fair - 0.1f), Is.EqualTo(2));
        }

        // ---- what the neighbours say ---------------------------------------------------------------------

        private const string Loop = "dirtloop.st_peters_heath", Junior = "npc.junior_poirier", Raymond = "npc.raymond_poirier", Gisele = "npc.gisele_poirier";

        private static string Due(string who, Notes notes, int day) => SayOnceTalk.DueFrom(who, notes, day)?.Id;

        [Test]
        public void JuniorTellsOfItFromTheSecondDayOnceShellfishWereSold()
        {
            var notes = new Notes();
            Assert.That(Due(Junior, notes, 1), Is.Null);
            notes.Set("st_peters.fact.shellfish_sold", true);
            Assert.That(Due(Junior, notes, 0), Is.Null);
            Assert.That(Due(Junior, notes, 1), Is.EqualTo("say_once.heath_told"));
            SayOnceTalk.Settle(SayOnceTalk.DueFrom(Junior, notes, 1), notes, null);
            Assert.That(notes.Get(LoopNotes.Told(Loop)), Is.True);
            Assert.That(Due(Junior, notes, 1), Is.Null);
            Assert.That(Due(Raymond, notes, 5), Is.Null, "his hay is no news once Junior has told");
        }

        [Test]
        public void RaymondGivesTheHenOnceWithItsCoins()
        {
            var notes = new Notes();
            var purse = new Purse();
            notes.Set(LoopNotes.Won(Loop), true);
            SayOnceDef prize = SayOnceTalk.DueFrom(Raymond, notes, 0);
            Assert.That(prize.Id, Is.EqualTo("say_once.heath_tin_hen"));
            SayOnceTalk.Settle(prize, notes, purse);
            SayOnceTalk.Settle(prize, notes, purse);
            Assert.That(purse.Balance, Is.EqualTo(20));
            Assert.That(notes.Get(LoopNotes.TinHen(Loop)), Is.True);
            Assert.That(Due(Gisele, notes, 0), Is.EqualTo("say_once.heath_gisele_won"));
        }

        [Test]
        public void EveryLineIsReachableAndNamesNoteTheLoopWrites()
        {
            var written = new HashSet<string>(_loop.Boards.Select(b => LoopNotes.Rode(Loop, b.VehicleId)))
                { LoopNotes.Told(Loop), LoopNotes.Won(Loop), LoopNotes.Slow(Loop), LoopNotes.TinHen(Loop), "st_peters.fact.shellfish_sold" };
            SayOnceDef[] heath = SayOnceTalk.All.Where(d => d.Id.StartsWith("say_once.heath_")).ToArray();
            Assert.That(heath, Has.Length.EqualTo(9));
            foreach (SayOnceDef one in heath)
            {
                Assert.That(one.NeedsFlags.Concat(one.UnlessFlags), Is.SubsetOf(written), one.Id);
                Assert.That(one.Lines, Is.Not.Empty, one.Id);
                Assert.That(heath.Count(o => o.HeardFlag == one.HeardFlag), Is.EqualTo(1), one.Id);
            }
        }

        [Test]
        public void ALineAfterALapWaitsForIt()
        {
            var notes = new Notes();
            notes.Set(LoopNotes.Rode(Loop, Bike), true);
            Assert.That(Due(Junior, notes, 0), Is.EqualTo("say_once.heath_junior_bike"));
            notes.Set(LoopNotes.Slow(Loop), true);
            Assert.That(Due(Junior, notes, 0), Is.EqualTo("say_once.heath_junior_slow"));
            notes.Set(LoopNotes.Won(Loop), true);
            Assert.That(Due(Junior, notes, 0), Is.EqualTo("say_once.heath_junior_won"));
        }
    }
}
