using System.Collections.Generic;
using System.IO;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>Quit and Continue, through a save file, for what is one number: a price he pushed down, a line a
    /// neighbour has said, the minutes worked on the dory. Only what a player can see is asked, never the keys.</summary>
    public sealed class SmallNumbersKeptTests
    {
        const float Recovery = 0.5f;
        readonly List<Object> _made = new List<Object>();
        NeighbourTalkFakes.Clock _clock;
        NeighbourTalkFakes.Save _save;
        GameConfig _config;
        string _path;

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            ShellFlow.Reset();
            _path = Path.Combine(Path.GetTempPath(), "hh-small-numbers-" + System.Guid.NewGuid().ToString("N") + ".json");
            _config = Make<GameConfig>();
            _config.MarketDailyRecovery = Recovery;
            _clock = new NeighbourTalkFakes.Clock { Day = 4, Hour = 10f };
            _save = new NeighbourTalkFakes.Save { Data = SaveMigration.NewGame() };
            GameServices.Clock = _clock;
            GameServices.Save = _save;
        }

        [TearDown]
        public void TearDown()
        {
            GameServices.Reset();
            ShellFlow.Reset();
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
            foreach (string f in new[] { _path, _path + ".tmp", _path + ".bak" }) if (File.Exists(f)) File.Delete(f);
        }

        T Make<T>() where T : ScriptableObject { var o = ScriptableObject.CreateInstance<T>(); _made.Add(o); return o; }

        Market NewMarket(MarketId id)
        {
            var go = new GameObject(id.ToString());
            _made.Add(go);
            var market = go.AddComponent<Market>();
            market.Configure(_config, id);
            return market;
        }

        /// <summary>Saved, quit, and begun again: the world is built anew and the file read back.</summary>
        void QuitAndContinue()
        {
            SaveStore.Write(_save.Data, _path);
            _save.Data = SaveStore.Read(_path);
        }

        static int Price(Market m, FishCategory kind = FishCategory.Shellfish) => m.NextUnitPrice(kind, 1000, 0.1f);

        [Test]
        public void APricePushedDown_IsStillDownAfterQuitAndContinue()
        {
            Market store = NewMarket(MarketId.StPetersStore);
            int full = Price(store);
            store.RegisterSale(FishCategory.Shellfish, 8);
            int pushed = Price(store);
            Assert.Less(pushed, full);

            QuitAndContinue();
            Market again = NewMarket(MarketId.StPetersStore);
            Assert.AreEqual(pushed, Price(again), "quit and Continue is no way to a fresh price");
            Assert.AreEqual(full, Price(again, FishCategory.Pelagic), "other fish are as they were");
            Assert.AreEqual(Price(NewMarket(MarketId.NineMileCreek), FishCategory.Pelagic), Price(NewMarket(MarketId.NineMileCreek)),
                            "nor is another market touched");
        }

        [Test]
        public void AMarketHeIsAwayFrom_RecoversByTheClock_TheSameAsOneHeStaysAt()
        {
            Market away = NewMarket(MarketId.NineMileCreek), home = NewMarket(MarketId.StPetersStore);
            away.RegisterSale(FishCategory.Shellfish, 8);
            home.RegisterSale(FishCategory.Shellfish, 8);
            for (int i = 0; i < 3; i++)
            {
                _clock.Day++;
                home.OnDayStarted(new DayStarted(_clock.DayOfSeason, Season.EarlySpring, 1));   // the other is switched off
            }
            Assert.AreEqual(1f, home.SupplyOf(FishCategory.Shellfish), 1e-6f, "8 halved three times");
            Assert.AreEqual(1f, away.SupplyOf(FishCategory.Shellfish), 1e-6f);
            QuitAndContinue();
            Market later = NewMarket(MarketId.NineMileCreek);
            Assert.AreEqual(1f, later.SupplyOf(FishCategory.Shellfish), 1e-6f, "loaded on the same day");
            _clock.Day++;
            Assert.AreEqual(0.5f, later.SupplyOf(FishCategory.Shellfish), 1e-6f, "and it goes on recovering");
            later.OnDayStarted(new DayStarted(_clock.DayOfSeason, Season.EarlySpring, 1));
            Assert.AreEqual(0.5f, later.SupplyOf(FishCategory.Shellfish), 1e-6f, "one morning settles once");
        }

        [Test]
        public void ANewGame_StartsAtFullPrice_AndTheTitleSettlesNothing()
        {
            Market store = NewMarket(MarketId.StPetersStore);
            store.RegisterSale(FishCategory.Shellfish, 8);
            SaveData mine = _save.Data;
            _save.Data = SaveMigration.NewGame();
            Assert.AreEqual(0f, store.SupplyOf(FishCategory.Shellfish), "another game's fish");
            _save.Data = mine;
            ShellFlow.EnterTitle();
            _clock.Day += 9;   // the clock behind the title is not this game's
            Assert.AreEqual(8f, store.SupplyOf(FishCategory.Shellfish), 1e-6f);
            _clock.Day -= 9;
            ShellFlow.Reset();
            Assert.AreEqual(8f, store.SupplyOf(FishCategory.Shellfish), 1e-6f);
        }

        /// <summary>No builder sets these keys: a scene made again without them would forget where he left the trailers.</summary>
        [TestCase("Wharf_bunk_dory", "trailer.nmc_bunk_dory")]
        [TestCase("Wharf_utility_short", "trailer.nmc_utility_short")]
        [TestCase("WharfLoanPickup", "vehicle.nmc_tow_loan")]
        public void TheTrailersAndTheirTruck_HaveTheirKeysInTheScene(string name, string key)
        {
            string[] things = System.IO.File.ReadAllText("Assets/_Project/Scenes/NineMileCreek.unity").Replace("\r", "")
                                    .Split(new[] { "\n--- !u!" }, System.StringSplitOptions.None);
            string thing = System.Array.Find(things, t => t.StartsWith("1 &") && t.Contains("\n  m_Name: " + name + "\n"));
            Assert.IsNotNull(thing, name + " is not in the scene");
            string id = thing.Substring(3, thing.IndexOf('\n') - 3).Trim();
            string kept = System.Array.Find(things, t => t.Contains("\n  m_GameObject: {fileID: " + id + "}\n") && t.Contains("\n  _instanceId: "));
            Assert.IsNotNull(kept, name + " has no key");
            StringAssert.Contains("\n  _instanceId: " + key + "\n", kept);
            StringAssert.Contains("\n  _region: region.nine_mile_creek", kept);
        }

        [Test]
        public void ALineHeard_IsNotSaidAgainAfterALoad()
        {
            var weekly = new NeighbourLine { Id = "ann.weekly", Text = "weekly", AgainAfterDays = 7 };
            var once = new NeighbourLine { Id = "ann.once", Text = "once" };
            var memory = new NeighbourMemory();
            memory.BindTo(_save.Data);
            memory.Say("player.local", weekly.Id, 4);
            memory.Say("player.local", once.Id, 4);

            QuitAndContinue();
            memory = new NeighbourMemory();
            memory.BindTo(_save.Data);
            Assert.IsFalse(memory.MaySay("player.local", weekly, 5, 14));
            Assert.IsFalse(memory.MaySay("player.local", once, 300, 14));
            Assert.IsTrue(memory.MaySay("player.local", weekly, 11, 14), "a week has passed");
            Assert.IsTrue(memory.MaySay("player.peer_2", once, 5, 14), "another player has not heard it");
            memory.BindTo(SaveMigration.NewGame());
            Assert.IsTrue(memory.MaySay("player.local", once, 5, 14), "nor has another game");
        }
    }
}
