using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>Save v36: the ice in each of his boats' holds, and her lid, come back as they were (ADR 0072).
    /// The save is held in memory; nothing is read from or written to a disk.</summary>
    public class BoatIceSaveTests
    {
        // Every boat he can own that has a box for ice. The sailing dinghy has none.
        static readonly string[] WithABox = { "Dory", "DoryOutboard", "Punt", "PuntUpgraded" };
        const string Cod = "fish.atlantic_cod";
        const double Noon = 900d;

        sealed class Clock : IGameClock
        {
            public double TotalSeconds { get; set; }
            public GameTime Now => new GameTime(TotalSeconds);
            public Season Season => Season.EarlySpring;
            public int Year => 1;
            public int DayIndex => 0;
            public int DayOfSeason => 1;
            public Weekday Weekday => Weekday.Monday;
            public bool IsMarketDay => false;
            public float HourOfDay => 0f;
            public float DayFraction => 0f;
            public bool IsPaused { get; set; }
            public float TimeScale { get; set; } = 1f;
        }

        sealed class MemorySave : ISaveService
        {
            public MemorySave(SaveData data) { Current = data; }
            public SaveData Current { get; private set; }
            public bool GetFlag(string key) => false;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
            public void BeginNewGame() { }
        }

        sealed class Factory : ICatchItemFactory
        {
            public bool TryCreate(string speciesId, out CatchItem item) { item = Fish(); return speciesId == Cod; }
        }

        static CatchItem Fish() => new CatchItem(Cod, "Cod", FishCategory.InshoreGroundfish, 4f, 20, 0.3f, 1f,
                                                 Freshness.Landed(Noon));

        readonly List<GameObject> _made = new List<GameObject>();
        Clock _clock;

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            GameServices.Clock = _clock = new Clock { TotalSeconds = Noon };
            GameServices.CatchFactory = new Factory();
        }

        [TearDown]
        public void TearDown()
        {
            GameServices.Reset();
            foreach (GameObject go in _made) if (go != null) Object.DestroyImmediate(go);
            _made.Clear();
        }

        static BoatHullDef Hull(string asset)
        {
            var hull = AssetDatabase.LoadAssetAtPath<BoatHullDef>("Assets/_Project/Data/Boats/" + asset + ".asset");
            Assert.IsNotNull(hull, asset);
            return hull;
        }

        static SaveData Owning(params string[] assets)
        {
            SaveData save = SaveMigration.NewGame();
            save.OwnedBoats = new List<string>();
            foreach (string a in assets) save.OwnedBoats.Add(Hull(a).Id);
            save.ActiveHullId = save.OwnedBoats[0];
            GameServices.Save = new MemorySave(save);
            return save;
        }

        // The one he can board wears his fleet's hulls; any other lies where he left her.
        (ShipHold hold, DeckIceBox ice) Boat(string asset, bool inUse)
        {
            BoatHullDef hull = Hull(asset);
            var go = new GameObject(asset);
            _made.Add(go);
            var hold = go.AddComponent<ShipHold>();
            if (inUse) { go.AddComponent<OwnedFleet>(); hold.SetHull(hull); }
            else hold.LayUp(LaidUpBoat.HoldKeyOf(hull.Id), hull);
            var ice = go.AddComponent<DeckIceBox>();
            ice.Configure(hold);
            return (hold, ice);
        }

        SaveData CloseAndOpen()
        {
            SaveData back = SaveSerialization.FromJson(SaveSerialization.ToJson(GameServices.Save.Current));
            GameServices.Save = new MemorySave(back);
            return back;
        }

        static float Spoil(ShipHold hold) => SpoilContext.Capture().SpoilOf(hold.Items[0]);

        [Test]
        public void TheDataHasNoOtherBoatWithABox()
        {
            var found = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:BoatHullDef", new[] { "Assets/_Project/Data/Boats" }))
            {
                var hull = AssetDatabase.LoadAssetAtPath<BoatHullDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (hull.DeckContainer != null && hull.DeckContainer.MaxIceUnits > 0) found.Add(hull.name);
            }
            CollectionAssert.AreEquivalent(WithABox, found, "a boat with a new box needs its case here");
        }

        [Test]
        public void EachBoat_HasHerIceAndHerLid_AfterALoad(
            [ValueSource(nameof(WithABox))] string asset, [Values(true, false)] bool inUse, [Values(true, false)] bool lid)
        {
            Owning(asset);
            var (hold, ice) = Boat(asset, inUse);
            Assert.IsTrue(hold.TryAdd(Fish()));
            Assert.IsTrue(ice.TryAddIce(2));
            ice.SetLid(lid);
            double ends = ice.ProtectionEndsAtGameSeconds;
            _clock.TotalSeconds = Noon + (ends - Noon) / 3d;      // a third of it has melted by the save

            SaveData back = CloseAndOpen();
            var (hold2, ice2) = Boat(asset, inUse);
            if (inUse)
            {
                hold2.ReplaceAll(new List<CatchItem>(hold.Items));
                ice2.RestoreFromSave(back, Hull(asset).Id);
            }
            else hold2.RestoreLaidUp(back);
            Assert.AreEqual(ends, ice2.ProtectionEndsAtGameSeconds);
            Assert.AreEqual(lid, ice2.LidOn);
            Assert.IsTrue(ice2.ProtectionActive);
            if (!inUse)
            {
                Assert.AreEqual(1, hold2.UsedUnits, "her catch is on it");
                Assert.AreEqual(StorageMode.Iced, hold2.Items[0].Freshness.Mode);
            }

            // And it gives out when it would have: the two holds agree long after.
            _clock.TotalSeconds = ends + 500d;
            ice.TickProtection();
            ice2.TickProtection();
            Assert.IsFalse(ice2.ProtectionActive);
            Assert.Greater(Spoil(hold2), 0f);
            Assert.AreEqual(Spoil(hold), Spoil(hold2), 1e-6f);
            Assert.AreEqual(lid ? 1 : 0, back.BoatIce.Count, "melted ice leaves no row, a lid does");
        }

        [Test]
        public void IceThatGaveOutWhileSheWasAway_IsSettledAtTheMomentItDid()
        {
            Owning("Punt", "Dory");
            var (hold, ice) = Boat("Dory", inUse: false);
            hold.TryAdd(Fish());
            ice.TryAddIce(1);
            double ends = ice.ProtectionEndsAtGameSeconds;
            SaveData back = CloseAndOpen();
            _clock.TotalSeconds = ends + 600d;
            var (hold2, ice2) = Boat("Dory", inUse: false);
            hold2.RestoreLaidUp(back);
            ice.TickProtection();
            Assert.AreEqual(StorageMode.Ambient, hold2.Items[0].Freshness.Mode);
            Assert.AreEqual(Spoil(hold), Spoil(hold2), 1e-6f);
            Assert.IsEmpty(back.BoatIce);
        }

        [Test]
        public void TwoBoats_KeepDifferentIce_AndChangingBoatsMovesNeitherRow()
        {
            SaveData save = Owning("Dory", "Punt");
            string dory = Hull("Dory").Id, punt = Hull("Punt").Id;
            var (hold, use) = Boat("Dory", inUse: true);
            var (_, laid) = Boat("Punt", inUse: false);
            use.TryAddIce(1);
            laid.TryAddIce(3);
            laid.SetLid(true);
            double doryEnds = use.ProtectionEndsAtGameSeconds, puntEnds = laid.ProtectionEndsAtGameSeconds;
            Assert.AreNotEqual(doryEnds, puntEnds);

            // As the two change places: the dory's things to her drawing, then the punt's to the hull he can board.
            var (_, left) = Boat("Dory", inUse: false);
            left.TakeOver(use);
            hold.SetHull(Hull("Punt"));
            use.TakeOver(laid);
            for (int i = 0; i < 2; i++)
            {
                Assert.AreEqual(2, save.BoatIce.Count);
                Assert.AreEqual((doryEnds, false), (BoatIceRows.Find(save, dory).EndsAtGameSeconds, BoatIceRows.Find(save, dory).LidOn));
                Assert.AreEqual((puntEnds, true), (BoatIceRows.Find(save, punt).EndsAtGameSeconds, BoatIceRows.Find(save, punt).LidOn));
                save = CloseAndOpen();
            }
        }

        [Test]
        public void AnotherBoatBoughtInHerPlace_TakesTheIceWithTheCatch_AndItIsNotThereTwice()
        {
            SaveData save = Owning("Dory", "Punt");
            var (hold, ice) = Boat("Dory", inUse: true);
            ice.TryAddIce(2);
            hold.SetHull(Hull("Punt"));
            Assert.AreEqual(1, save.BoatIce.Count);
            Assert.IsNotNull(BoatIceRows.Find(save, Hull("Punt").Id));
        }

        [Test]
        public void ASoldBoat_TakesHerIceWithHer_AndTheOthersStays()
        {
            SaveData save = Owning("Dory", "Punt");
            var (_, dory) = Boat("Dory", inUse: true);
            var (_, punt) = Boat("Punt", inUse: false);
            dory.TryAddIce(1);
            punt.TryAddIce(2);
            save.OwnedBoats.Remove(Hull("Punt").Id);
            SaveData back = CloseAndOpen();
            Assert.IsNull(BoatIceRows.Find(back, Hull("Punt").Id));
            Assert.AreEqual(dory.ProtectionEndsAtGameSeconds, BoatIceRows.Find(back, Hull("Dory").Id).EndsAtGameSeconds);

            back.OwnedBoats.Add(Hull("Punt").Id);
            var (hold, again) = Boat("Punt", inUse: false);
            hold.RestoreLaidUp(back);
            Assert.IsFalse(again.ProtectionActive, "bought again, she comes empty");
        }

        [Test]
        public void EveryOlderSave_HasNoIce_AndFishSavedOnItStartsToTurn()
        {
            string id = Hull("Dory").Id;
            for (int version = 0; version < 36; version++)
            {
                SaveData old = SaveSerialization.FromJson("{\"SchemaVersion\":" + version + ",\"Money\":77,\"ActiveHullId\":\"" + id +
                    "\",\"OwnedBoats\":[\"" + id + "\"]}");
                Assert.IsNotNull(old.BoatIce, "from " + version);
                Assert.IsEmpty(old.BoatIce, "from " + version);
                GameServices.Save = new MemorySave(old);
                _clock.TotalSeconds = Noon;
                var (hold, ice) = Boat("Dory", inUse: true);
                hold.TryAdd(Fish().WithFreshness(new FreshnessState(0.25f, Noon, StorageMode.Iced)));
                _clock.TotalSeconds = Noon + 100d;
                ice.RestoreFromSave(old, id);
                Assert.IsFalse(ice.ProtectionActive);
                Assert.IsFalse(ice.LidOn);
                Assert.AreEqual(0.25f, Spoil(hold), 1e-6f, "as fresh as it was saved");
                Assert.AreEqual(StorageMode.Ambient, hold.Items[0].Freshness.Mode, "and no longer on ice that is not there");
            }
        }

        [Test]
        public void ALoad_NeverCarriesIceIntoAnotherGame()
        {
            Owning("Dory");
            var (hold, ice) = Boat("Dory", inUse: true);
            ice.TryAddIce(2);
            SaveData other = Owning("Dory");
            hold.SetHull(Hull("Dory"));                 // the fleet puts the hull on before the hold hears of the load
            Assert.IsEmpty(other.BoatIce);
            ice.RestoreFromSave(other, Hull("Dory").Id);
            Assert.IsFalse(ice.ProtectionActive);
        }

        [Test]
        public void BrokenRows_AreDropped()
        {
            SaveData save = Owning("Dory", "Punt");
            string dory = Hull("Dory").Id, punt = Hull("Punt").Id;
            BoatIceDto Row(string boat, double ends, bool lid = false) => new BoatIceDto { BoatId = boat, EndsAtGameSeconds = ends, LidOn = lid };
            save.BoatIce = new List<BoatIceDto> { null, Row("", 5d), Row(dory, double.NaN), Row(dory, 0d), Row(dory, 50d),
                Row(dory, 60d), Row("boat.not_his", 70d), Row(punt, 0d, lid: true) };
            SaveMigration.Migrate(save);
            Assert.AreEqual(2, save.BoatIce.Count);
            Assert.AreEqual(50d, BoatIceRows.Find(save, dory).EndsAtGameSeconds);
            Assert.IsTrue(BoatIceRows.Find(save, punt).LidOn);
        }
    }
}
