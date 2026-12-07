using System;
using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The picking beds survive a save and a load</b> (save v30, <see cref="SaveData.PickingBeds"/>). A bed
    /// picked partly empty comes back with the same picks; its regrowth after the load is exactly what an
    /// unbroken session gives (same stock at every later time, same shellfish on the next pick); a row for a bed
    /// that no longer exists is dropped; a bed with no row is full; the refill rules still win; and the load
    /// repair keeps one finite row per bed. Uses the shipped bed Defs and fake clock, tide, hands and licences.
    /// </summary>
    public class PickingBedSaveTests
    {
        private const string BedRoot = "Assets/_Project/Data/PickingBeds/";
        private const int Seed = 4242;

        private readonly List<Object> _made = new();
        private Clock _clock;
        private Tide _tide;
        private Hands _hands;

        private sealed class Clock : IGameClock
        {
            public double Seconds;
            public double TotalSeconds => Seconds;
            public GameTime Now => new GameTime(Seconds);
            public Season Season => default;
            public int Year => 1;
            public int DayIndex => 0;
            public int DayOfSeason => 1;
            public Weekday Weekday => default;
            public bool IsMarketDay => false;
            public float HourOfDay => 0f;
            public float DayFraction => 0f;
            public bool IsPaused { get; set; } = true;
            public float TimeScale { get; set; } = 1f;
        }

        private sealed class Tide : IEnvironmentService
        {
            public int WorldSeed { get; set; } = Seed;
            public TideProfile ActiveTideProfile { get; set; }
            public float Level;
            public EnvironmentSample Sample() => default;
            public float TideHeightAt(double totalSeconds) => Level;
        }

        private sealed class Hands : ICatchHands
        {
            public readonly List<CatchItem> Held = new();
            public bool TryPutInHand(in CatchItem item) { Held.Add(item); return true; }
            public bool TryTakeFromHand(out CatchItem item) { item = default; return false; }
            public bool TryPeekHand(out CatchItem item) { item = default; return false; }
        }

        private sealed class Licences : ILicenseService
        {
            public bool IsLicensed(string licenseId) => true;
            public void Grant(string licenseId) { }
            public int Count => 1;
        }

        private sealed class FakeSave : ISaveService
        {
            public FakeSave(SaveData data) { Current = data; }
            public SaveData Current { get; }
            public bool GetFlag(string key) => false;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            PickingBedRegistry.Reset();
            UnlicensedCatch.ResetCatalog();
            EventBus.Clear<CatchLanded>();
            EventBus.Clear<FishCaught>();
            EventBus.Clear<DevNotice>();
            _clock = new Clock { Seconds = 10000d };
            _tide = new Tide();
            _hands = new Hands();
            GameServices.Clock = _clock;
            GameServices.Environment = _tide;
            GameServices.CatchHands = _hands;
            GameServices.Licenses = new Licences();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
            PickingBedRegistry.Reset();
            GameServices.Reset();
            UnlicensedCatch.ResetCatalog();
            EventBus.Clear<CatchLanded>();
            EventBus.Clear<FishCaught>();
            EventBus.Clear<DevNotice>();
        }

        private static PickingBedDef Load(string file)
        {
            var bed = AssetDatabase.LoadAssetAtPath<PickingBedDef>(BedRoot + file + ".asset");
            Assert.IsNotNull(bed, file);
            return bed;
        }

        private static PickingBedDef[] AllBeds() => new[]
        {
            Load("StPetersLedgeBenchMussels"), Load("StPetersWestLedgeMussels"),
            Load("StPetersWestTrailMussels"), Load("StPetersWestTrailOysters"),
        };

        private PickingBedHost NewHost(params PickingBedDef[] beds)
        {
            var go = new GameObject("PickingBedSaveTest");
            _made.Add(go);
            var host = go.AddComponent<PickingBedHost>();
            host.Configure(beds);
            return host;
        }

        private static PickingBedSite SiteOf(PickingBedHost host, PickingBedDef bed) =>
            host.Sites.First(s => s.Bed == bed);

        private void Bare(PickingBedDef bed) => _tide.Level = bed.UncoveredBelowMetres - 0.5f;

        private void PickAt(PickingBedSite site, double t)
        {
            _clock.Seconds = t;
            Assert.AreEqual(PickingBedStatus.Picked, site.TryPick(site.transform.position).Status, "picked at " + t);
        }

        /// <summary>A new game's blob in play, for the bed picks to be written into.</summary>
        private static SaveData LiveSave()
        {
            SaveData save = SaveMigration.NewGame();
            save.WorldSeed = Seed;
            GameServices.Save = new FakeSave(save);
            return save;
        }

        /// <summary>The load, as a fresh launch does it: the file read back, nothing left in memory, the shore
        /// built again, and the load signal given.</summary>
        private PickingBedHost Reload(SaveData written, PickingBedDef[] shore, out SaveData loaded)
        {
            loaded = SaveSerialization.FromJson(SaveSerialization.ToJson(written));
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
            PickingBedRegistry.Reset();
            GameServices.Save = new FakeSave(loaded);
            PickingBedHost back = NewHost(shore);
            back.OnGameLoaded(default);
            return back;
        }

        // ---- the round trip -----------------------------------------------------------------------------

        [Test]
        public void APartlyPickedBed_ComesBackWithTheSamePicks()
        {
            PickingBedDef bed = Load("StPetersWestTrailMussels");
            SaveData live = LiveSave();
            PickingBedHost host = NewHost(bed);
            Bare(bed);
            PickAt(SiteOf(host, bed), 10000d);
            PickAt(SiteOf(host, bed), 10050d);
            PickAt(SiteOf(host, bed), 10400d);

            // Each kept pick already wrote the row: the blob is right even before the snapshot edge.
            Assert.AreEqual(1, live.PickingBeds.Count);
            PickingBedRow row = live.PickingBeds[0];
            Assert.AreEqual(bed.Id, row.BedId);
            Assert.AreEqual(bed.RegionId, row.RegionId);
            CollectionAssert.AreEqual(new[] { 10000d, 10050d, 10400d }, row.TakenAtSeconds);
            Assert.AreEqual(10400d, row.LastPickSeconds);

            _clock.Seconds = 10500d;
            PickingBedSnapshot before = SiteOf(host, bed).Session.SnapshotAt(10500d);

            PickingBedHost back = Reload(live, new[] { bed }, out _);

            PickingBedSnapshot after = SiteOf(back, bed).Session.SnapshotAt(10500d);
            Assert.AreEqual(bed.Capacity - 3, after.Remaining);
            Assert.AreEqual(before.Remaining, after.Remaining);
            CollectionAssert.AreEqual(before.TakenAtSeconds, after.TakenAtSeconds);
            Assert.AreEqual(before.LastPickSeconds, after.LastPickSeconds);
            Assert.AreEqual(0, PickingBedRegistry.HeldRows, "the bed took its row back");
        }

        [Test]
        public void Regrowth_AcrossAReload_IsExactlyAnUnbrokenSession()
        {
            PickingBedDef bed = Load("StPetersLedgeBenchMussels");
            double regrow = bed.RegrowDays * GameServices.SecondsPerDay;
            double[] probes = { 10500d, 10000d + regrow - 1d, 10000d + regrow, 10050d + regrow, 10400d + regrow + 5d };

            // Unbroken: three picks, then a fourth after the first has regrown.
            LiveSave();
            PickingBedHost a = NewHost(bed);
            Bare(bed);
            PickAt(SiteOf(a, bed), 10000d);
            PickAt(SiteOf(a, bed), 10050d);
            PickAt(SiteOf(a, bed), 10400d);
            int[] unbrokenBefore = probes.Where(p => p < 10000d + regrow + 10d)
                .Select(p => SiteOf(a, bed).Session.RemainingAt(p)).ToArray();
            PickAt(SiteOf(a, bed), 10000d + regrow + 10d);
            int[] unbroken = probes.Where(p => p >= 10000d + regrow + 10d)
                .Select(p => SiteOf(a, bed).Session.RemainingAt(p)).ToArray();
            float[] unbrokenWeights = _hands.Held.Select(h => h.WeightKg).ToArray();

            // Broken: the same three picks, a save and a load in between, then the same fourth pick.
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
            PickingBedRegistry.Reset();
            _hands.Held.Clear();
            SaveData live = LiveSave();
            PickingBedHost b = NewHost(bed);
            Bare(bed);
            PickAt(SiteOf(b, bed), 10000d);
            PickAt(SiteOf(b, bed), 10050d);
            PickAt(SiteOf(b, bed), 10400d);
            _clock.Seconds = 10450d;

            PickingBedHost back = Reload(live, new[] { bed }, out _);
            int[] afterTheLoad = probes.Where(p => p < 10000d + regrow + 10d)
                .Select(p => SiteOf(back, bed).Session.RemainingAt(p)).ToArray();
            CollectionAssert.AreEqual(unbrokenBefore, afterTheLoad, "the stock at every later time is unchanged by the load");
            Assert.AreEqual(bed.Capacity - 2, SiteOf(back, bed).Session.RemainingAt(10000d + regrow),
                "the first pick has regrown exactly RegrowDays after it was made");

            PickAt(SiteOf(back, bed), 10000d + regrow + 10d);
            int[] broken = probes.Where(p => p >= 10000d + regrow + 10d)
                .Select(p => SiteOf(back, bed).Session.RemainingAt(p)).ToArray();
            CollectionAssert.AreEqual(unbroken, broken);
            CollectionAssert.AreEqual(unbrokenWeights, _hands.Held.Select(h => h.WeightKg).ToArray(),
                "the next shellfish is the one the unbroken session gives (the roll reads the restored stock)");
        }

        [Test]
        public void TwoRoundTrips_WriteTheSameBytes()
        {
            PickingBedDef[] shore = AllBeds();
            SaveData live = LiveSave();
            PickingBedHost host = NewHost(shore);
            Bare(shore[1]);
            PickAt(SiteOf(host, shore[1]), 10000d);
            Bare(shore[3]);
            PickAt(SiteOf(host, shore[3]), 10100d);
            _clock.Seconds = 10200d;
            PickingBedSite.WriteBedsToSave();
            string first = SaveSerialization.ToJson(live);

            // One bed is asked for after the load (it takes its row back), the other is not (its row is held).
            PickingBedHost back = Reload(live, shore, out SaveData once);
            Assert.IsNotNull(SiteOf(back, shore[1]).Session);
            Assert.AreEqual(1, PickingBedRegistry.HeldRows);
            PickingBedSite.WriteBedsToSave();
            string second = SaveSerialization.ToJson(once);
            Reload(once, shore, out SaveData twice);
            PickingBedSite.WriteBedsToSave();
            string third = SaveSerialization.ToJson(twice);

            Assert.AreEqual(first, second);
            Assert.AreEqual(second, third);
            Assert.AreEqual(2, twice.PickingBeds.Count, "nothing lost, nothing doubled");
        }

        // ---- what a row means, and what it no longer means ---------------------------------------------

        [Test]
        public void ARowForABedThatNoLongerExists_IsDropped_AndAnUnloadedShoresRowIsKept()
        {
            PickingBedDef bed = Load("StPetersWestLedgeMussels");
            SaveData written = LiveSave();
            written.PickingBeds = new List<PickingBedRow>
            {
                new PickingBedRow { BedId = bed.Id, RegionId = bed.RegionId, TakenAtSeconds = new List<double> { 9000d }, LastPickSeconds = 9000d },
                new PickingBedRow { BedId = "pickingbed.st_peters_removed_bed", RegionId = bed.RegionId, TakenAtSeconds = new List<double> { 9100d }, LastPickSeconds = 9100d },
                new PickingBedRow { BedId = "pickingbed.creek_mouth_oysters", RegionId = "region.nine_mile_creek", TakenAtSeconds = new List<double> { 9200d }, LastPickSeconds = 9200d },
            };

            Reload(written, AllBeds(), out SaveData loaded);
            Assert.AreEqual(2, PickingBedRegistry.HeldRows, "the removed bed's row is gone at the load");

            _clock.Seconds = 9500d;
            PickingBedSite.WriteBedsToSave();
            CollectionAssert.AreEquivalent(new[] { bed.Id, "pickingbed.creek_mouth_oysters" },
                loaded.PickingBeds.Select(r => r.BedId).ToArray());
            PickingBedRow creek = loaded.PickingBeds.First(r => r.RegionId == "region.nine_mile_creek");
            CollectionAssert.AreEqual(new[] { 9200d }, creek.TakenAtSeconds, "a shore not loaded yet keeps its row as it was");
        }

        [Test]
        public void ABedWithNoRow_IsFull()
        {
            PickingBedDef bed = Load("StPetersWestTrailOysters");
            PickingBedHost back = Reload(LiveSave(), new[] { bed }, out _);
            Assert.AreEqual(bed.Capacity, SiteOf(back, bed).Session.RemainingAt(_clock.Seconds));
        }

        [Test]
        public void TheRefillRules_StillWin_OverASavedRow()
        {
            PickingBedDef bed = Load("StPetersWestTrailMussels");
            SaveData written = LiveSave();
            written.PickingBeds = new List<PickingBedRow>
            {
                new PickingBedRow { BedId = bed.Id, RegionId = bed.RegionId, TakenAtSeconds = new List<double> { 9000d, 9500d }, LastPickSeconds = 9500d },
            };

            // A different world seed: every bed full.
            _tide.WorldSeed = Seed + 1;
            PickingBedHost back = Reload(written, new[] { bed }, out _);
            Assert.AreEqual(bed.Capacity, SiteOf(back, bed).Session.RemainingAt(_clock.Seconds), "another world's picks");
            _tide.WorldSeed = Seed;

            // A clock earlier than the last pick (the row is from later than now): that bed full.
            _clock.Seconds = 9400d;
            back = Reload(written, new[] { bed }, out _);
            Assert.AreEqual(bed.Capacity, SiteOf(back, bed).Session.RemainingAt(_clock.Seconds), "a clock gone backwards");

            // The same world at a later time: the row holds.
            _clock.Seconds = 9600d;
            back = Reload(written, new[] { bed }, out _);
            Assert.AreEqual(bed.Capacity - 2, SiteOf(back, bed).Session.RemainingAt(_clock.Seconds));
        }

        [Test]
        public void ARowWithMorePicksThanTheBedHolds_LeavesItEmpty_NeverNegative()
        {
            PickingBedDef bed = Load("StPetersWestTrailOysters");
            SaveData written = LiveSave();
            List<double> many = Enumerable.Range(0, bed.Capacity + 5).Select(i => 9000d + i).ToList();
            written.PickingBeds = new List<PickingBedRow>
            {
                new PickingBedRow { BedId = bed.Id, RegionId = bed.RegionId, TakenAtSeconds = many, LastPickSeconds = many[many.Count - 1] },
            };
            PickingBedHost back = Reload(written, new[] { bed }, out _);
            Assert.AreEqual(0, SiteOf(back, bed).Session.RemainingAt(_clock.Seconds));
            Assert.AreEqual(bed.Capacity, SiteOf(back, bed).Session.SnapshotAt(_clock.Seconds).TakenAtSeconds.Count);
        }

        [Test]
        public void ARestoredSession_RefusesASecondRestore()
        {
            PickingBedDef bed = Load("StPetersWestTrailMussels");
            var s = new PickingBedSession(bed, _tide, GameServices.SecondsPerDay);
            Assert.IsTrue(s.Restore(new[] { 100d }, 100d));
            Assert.IsFalse(s.Restore(new[] { 200d, 300d }, 300d));
            Assert.AreEqual(bed.Capacity - 1, s.RemainingAt(150d));
        }

        // ---- the migration and the load repair ----------------------------------------------------------

        [Test]
        public void AV29File_LoadsWithEveryBedFull()
        {
            SaveData save = SaveSerialization.FromJson("{\"SchemaVersion\":29,\"WorldSeed\":77,\"GameTimeSeconds\":10.0}");
            Assert.AreEqual(SaveMigration.CurrentVersion, save.SchemaVersion);
            Assert.IsNotNull(save.PickingBeds);
            Assert.AreEqual(0, save.PickingBeds.Count);
        }

        [Test]
        public void TheRepair_KeepsOneFiniteRowPerBed_AndIsIdempotent()
        {
            string json = "{\"SchemaVersion\":30,\"PickingBeds\":[" +
                "{\"BedId\":\"pickingbed.a\",\"RegionId\":\"region.st_peters\",\"TakenAtSeconds\":[10.0,20.0],\"LastPickSeconds\":20.0}," +
                "{\"BedId\":\"pickingbed.a\",\"RegionId\":\"region.st_peters\",\"TakenAtSeconds\":[30.0],\"LastPickSeconds\":30.0}," +
                "{\"BedId\":\"\",\"TakenAtSeconds\":[1.0],\"LastPickSeconds\":1.0}," +
                "{\"BedId\":\"pickingbed.b\",\"TakenAtSeconds\":[5.0,50.0],\"LastPickSeconds\":40.0}," +
                "{\"BedId\":\"pickingbed.c\",\"TakenAtSeconds\":[],\"LastPickSeconds\":40.0}]}";
            SaveData once = SaveSerialization.FromJson(json);

            Assert.AreEqual(2, once.PickingBeds.Count);
            Assert.AreEqual("pickingbed.a", once.PickingBeds[0].BedId);
            CollectionAssert.AreEqual(new[] { 10d, 20d }, once.PickingBeds[0].TakenAtSeconds, "the first of a repeat wins");
            Assert.AreEqual("pickingbed.b", once.PickingBeds[1].BedId);
            CollectionAssert.AreEqual(new[] { 5d, 50d }, once.PickingBeds[1].TakenAtSeconds, "finite values are never changed (the bed ignores 50 on restore)");
            Assert.AreEqual("", once.PickingBeds[1].RegionId);

            string a = SaveSerialization.ToJson(once);
            string b = SaveSerialization.ToJson(SaveSerialization.FromJson(a));
            Assert.AreEqual(a, b);
        }

        [Test]
        public void TheRepair_IsNullSafe()
        {
            var save = new SaveData { SchemaVersion = SaveMigration.CurrentVersion, PickingBeds = null };
            PickingBedRows.Heal(save);
            Assert.IsNotNull(save.PickingBeds);
            PickingBedRows.Heal(null);
            Assert.IsNull(PickingBedRows.Find(null, "pickingbed.a"));
        }
    }
}
