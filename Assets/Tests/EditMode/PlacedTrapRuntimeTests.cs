using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;
using HiddenHarbours.Fishing;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The placed-trap RUNTIME end-to-end (trap-fishing arc Build 3): the deterministic catch survives a
    /// save→load (the headline guarantee — "reload = identical catch"), the soak gate blocks a haul until
    /// the trap has soaked, the runtime id→def registry resolves the catch pool, and the service mirrors
    /// placements into the save + restores them off the load edge. Drives the service/trap directly with
    /// fake clock/env/save/hold — no scene, no play lifecycle.
    /// </summary>
    public class PlacedTrapRuntimeTests
    {
        private sealed class FakeHold : IHold
        {
            private readonly List<CatchItem> _items = new();
            public int Capacity = 6;
            public int CapacityUnits => Capacity;
            public int UsedUnits => _items.Count;
            public IReadOnlyList<CatchItem> Items => _items;
            public bool TryAdd(CatchItem item) { if (_items.Count >= Capacity) return false; _items.Add(item); return true; }
            public void Clear() => _items.Clear();
        }

        private sealed class FakeClock : IGameClock
        {
            public double Seconds;
            public double TotalSeconds => Seconds;
            public GameTime Now => default;
            public Season Season => Season.HighSummer;
            public int Year => 1;
            public int DayIndex => 0;
            public int DayOfSeason => 1;
            public Weekday Weekday => default;
            public bool IsMarketDay => false;
            public float HourOfDay => 12f;
            public float DayFraction => 0.5f;
            public bool IsPaused { get; set; }
            public float TimeScale { get; set; } = 1f;
            public void SeekTo(double totalSeconds) => Seconds = totalSeconds;
        }

        private sealed class FakeEnv : IEnvironmentService
        {
            public int Seed = 4242;
            public int WorldSeed => Seed;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => default;
            public float TideHeightAt(double totalSeconds) => 2f;
            public float WaterLevelAt(double totalSeconds) => 2f;
        }

        private sealed class FakeSaveService : ISaveService
        {
            public FakeSaveService(SaveData data) { Current = data; }
            public SaveData Current { get; }
            public bool GetFlag(string key) => false;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        private readonly List<Object> _spawned = new();
        private FakeClock _clock;
        private FakeEnv _env;
        private SaveData _save;

        // Cached Def instances so the service registry and each placement share the SAME objects (restore
        // resolves by id from the registry — with one instance per id there's no ambiguity).
        private TrapDef _lobsterTrap;
        private BaitDef _herring;

        private const double PlaceTime = 5000.0;
        private static readonly double LobsterSoakSpan = 12.0 * 75.0;   // TrapDef.SoakHours = 12

        [SetUp]
        public void SetUp()
        {
            EventBus.Clear<FishCaught>();
            EventBus.Clear<TrapPlaced>();
            EventBus.Clear<TrapRemoved>();
            GameServices.Reset();
            FishSpeciesRegistry.Reset();

            _clock = new FakeClock { Seconds = PlaceTime };
            _env = new FakeEnv { Seed = 4242 };
            _save = SaveMigration.NewGame();

            GameServices.Clock = _clock;
            GameServices.Environment = _env;
            GameServices.Save = new FakeSaveService(_save);

            _lobsterTrap = MakeLobsterTrap();
            _herring = MakeHerring();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Clear<FishCaught>();
            EventBus.Clear<TrapPlaced>();
            EventBus.Clear<TrapRemoved>();
            GameServices.Reset();
            FishSpeciesRegistry.Reset();
            foreach (var o in _spawned) if (o != null) Object.DestroyImmediate(o);
            _spawned.Clear();
        }

        // ---- fixtures --------------------------------------------------------------------------

        private FishSpeciesDef MakeSpecies(string id, string name, int baseValue)
        {
            var f = ScriptableObject.CreateInstance<FishSpeciesDef>();
            f.Id = id; f.DisplayName = name; f.Category = FishCategory.Shellfish;
            f.RegionIds = new[] { "region.coddle_cove" };
            f.AllowedGear = Gear.Trap; f.Seasons = SeasonMask.AllYear;
            f.MinTide = -10f; f.MaxTide = 10f; f.StartHour = 0f; f.EndHour = 24f;
            f.MinWeightKg = 0.5f; f.MaxWeightKg = 1.5f; f.BaseValue = baseValue; f.SupplyElasticity = 0.2f;
            f.SpawnWeight = 1f;
            _spawned.Add(f);
            return f;
        }

        private TrapDef MakeLobsterTrap()
        {
            var t = ScriptableObject.CreateInstance<TrapDef>();
            t.Id = "trap.lobster"; t.DisplayName = "Lobster Pot";
            t.AllowedCatchFishIds = new[] { "fish.lobster", "fish.rock_crab" };
            t.RequiredBaitId = "bait.herring";
            t.SoakHours = 12f; t.CapacityUnits = 4; t.HoursToFullPot = 36f;
            t.MinSoakDepthMeters = 3f; t.MaxSoakDepthMeters = 40f;
            _spawned.Add(t);
            return t;
        }

        private BaitDef MakeHerring()
        {
            var b = ScriptableObject.CreateInstance<BaitDef>();
            b.Id = "bait.herring"; b.DisplayName = "Herring";
            b.FavorsSpeciesIds = new[] { "fish.lobster" };
            _spawned.Add(b);
            return b;
        }

        private void RegisterCatchSpecies()
        {
            FishSpeciesRegistry.Register(MakeSpecies("fish.lobster", "Lobster", 40));
            FishSpeciesRegistry.Register(MakeSpecies("fish.rock_crab", "Crab", 12));
        }

        private PlacedTrapService MakeService()
        {
            var go = new GameObject("PlacedTrapService");
            _spawned.Add(go);
            var svc = go.AddComponent<PlacedTrapService>();
            svc.Configure(new[] { _lobsterTrap }, new[] { _herring }, go.transform);
            return svc;
        }

        private PlacedTrap MakeTrapObject(string instanceId, double placeTime)
        {
            var go = new GameObject("PlacedTrap");
            _spawned.Add(go);
            var trap = go.AddComponent<PlacedTrap>();
            trap.Configure(_lobsterTrap, _herring, instanceId, "region.coddle_cove", placeTime, _env.WorldSeed);
            return trap;
        }

        private static CatchContext TrapContext()
            => new CatchContext("region.coddle_cove", 2f, 12f, Season.HighSummer, Gear.Trap);

        // ---- tests -----------------------------------------------------------------------------

        [TestCase(null)]
        [TestCase("")]
        public void SavedBait_EmptyId_IsExplicitlyUnbaited_EvenWithoutCatalog(string id)
        {
            var svc = MakeService();
            svc.Configure(new[] { _lobsterTrap }, null, svc.transform);
            Assert.AreEqual(PlacedTrapService.SavedBaitResolution.Unbaited,
                svc.ResolveSavedBait(id, out var bait));
            Assert.IsNull(bait);
        }

        [Test]
        public void SavedBait_MissingCatalog_AndUnknownId_AreDifferentFailures()
        {
            var svc = MakeService();
            Assert.AreEqual(PlacedTrapService.SavedBaitResolution.UnknownId,
                svc.ResolveSavedBait("bait.absent", out var unknown));
            Assert.IsNull(unknown);
            svc.Configure(new[] { _lobsterTrap }, null, svc.transform);
            Assert.AreEqual(PlacedTrapService.SavedBaitResolution.MissingCatalog,
                svc.ResolveSavedBait(_herring.Id, out var missing));
            Assert.IsNull(missing);
        }

        [Test]
        public void SavedBait_Preflight_PreservesProfileLiveTrapSaveAndStock()
        {
            var svc = MakeService();
            _save.BaitStock.Add(new BaitStock(_herring.Id, 2));
            var live = svc.PlaceTrap(_lobsterTrap, _herring, new Vector2(3f, -4f), "region.coddle_cove");
            var dto = _save.PlacedTraps[0];
            for (int i = 0; i < 2; i++)
            {
                Assert.AreEqual(PlacedTrapService.SavedBaitResolution.Resolved,
                    svc.ResolveSavedBait(dto.BaitId, out var bait));
                Assert.AreSame(_herring, bait);
                CollectionAssert.AreEqual(new[] { "fish.lobster" }, bait.FavorsSpeciesIds);
                Assert.AreEqual(PlacedTrapService.SavedBaitResolution.UnknownId,
                    svc.ResolveSavedBait("BAIT.HERRING", out var wrongCase));
                Assert.IsNull(wrongCase, "saved ids are exact; do not rewrite or normalize them");
            }
            Assert.AreEqual(1, svc.Live.Count);
            Assert.AreSame(live, svc.Live[0]);
            Assert.AreEqual(1, _save.PlacedTraps.Count);
            // PlacedTrapDto is a value type; preserve every saved field, not boxed identity.
            var savedDto = _save.PlacedTraps[0];
            Assert.AreEqual(dto.InstanceId, savedDto.InstanceId);
            Assert.AreEqual(dto.TrapDefId, savedDto.TrapDefId);
            Assert.AreEqual(dto.PosX, savedDto.PosX);
            Assert.AreEqual(dto.PosY, savedDto.PosY);
            Assert.AreEqual(dto.BaitId, savedDto.BaitId);
            Assert.AreEqual(dto.PlacementGameTimeSeconds, savedDto.PlacementGameTimeSeconds);
            Assert.AreEqual(dto.Region, savedDto.Region);
            Assert.AreEqual("bait.herring", dto.BaitId);
            Assert.AreEqual(1, _save.BaitStock.Count);
            Assert.AreEqual(1, _save.BaitStock[0].Count);
        }

        [Test]
        public void Registry_ResolvesFishIdsToDefs()
        {
            RegisterCatchSpecies();
            var pool = FishSpeciesRegistry.Resolve(new[] { "fish.lobster", "fish.rock_crab", "fish.unknown" });
            Assert.AreEqual(2, pool.Count, "known ids resolve; the unknown id is skipped");
            Assert.AreEqual("fish.lobster", pool[0].Id);
        }

        [Test]
        public void Trap_NotReady_ResolvesNothing_ThenReadyResolvesACatch()
        {
            RegisterCatchSpecies();
            var trap = MakeTrapObject("trap.lobster#1", PlaceTime);
            var ctx = TrapContext();
            var results = new List<CatchItem>();

            double midSoak = PlaceTime + LobsterSoakSpan * 0.5;   // mid-soak → not ready
            Assert.IsFalse(trap.IsReady(midSoak));
            Assert.AreEqual(0, trap.ResolveCatches(midSoak, in ctx, results), "a not-ready trap resolves no catch");

            double soaked = PlaceTime + LobsterSoakSpan;          // fully soaked → ready
            Assert.IsTrue(trap.IsReady(soaked));
            Assert.AreEqual(1, trap.ResolveCatches(soaked, in ctx, results),
                "a just-ready pot holds exactly her first animal (the ready floor — never empty, not yet filling)");
        }

        [Test]
        public void SaveLoad_YieldsIdenticalCatchList()
        {
            // THE headline guarantee, at N. Place a trap, resolve its catch LIST mid-fill (pre-save), then
            // reconstruct it from the saved DTO (as a load would) and resolve again — the whole list must be
            // identical: same count, same species, same sizes, same ORDER.
            RegisterCatchSpecies();
            var svc = MakeService();

            PlacedTrap live = svc.PlaceTrap(_lobsterTrap, _herring, new Vector2(3f, -4f), "region.coddle_cove");
            Assert.IsNotNull(live);
            Assert.AreEqual(1, _save.PlacedTraps.Count, "the placement was mirrored into the save");

            // Half-way up the fill curve (12h ready → 36h full ⇒ 24h is fill 0.5): the count itself is a
            // seed-varied roll here, which is exactly what must reproduce across the reload.
            double midFill = live.PlacementGameTimeSeconds + 24.0 * 75.0;
            var ctx = TrapContext();
            var before = new List<CatchItem>();
            int beforeCount = live.ResolveCatches(midFill, in ctx, before);
            Assert.GreaterOrEqual(beforeCount, 1, "a soaked pot never comes up empty");
            Assert.LessOrEqual(beforeCount, _lobsterTrap.CapacityUnits, "never over capacity");

            // "Reload": rebuild the live traps purely from the saved DTOs (+ the saved world seed).
            svc.RestoreFromSave(_save);
            Assert.AreEqual(1, svc.Live.Count, "one trap restored from the save");
            PlacedTrap restored = svc.Live[0];

            var after = new List<CatchItem>();
            int afterCount = restored.ResolveCatches(midFill, in ctx, after);
            Assert.AreEqual(beforeCount, afterCount, "same COUNT across save→load");
            for (int i = 0; i < beforeCount; i++)
            {
                Assert.AreEqual(before[i].SpeciesId, after[i].SpeciesId, $"animal {i}: same species across save→load");
                Assert.AreEqual(before[i].WeightKg, after[i].WeightKg, 1e-6f, $"animal {i}: same size across save→load");
                Assert.AreEqual(before[i].BaseValue, after[i].BaseValue, $"animal {i}: same value across save→load");
            }
        }

        /// <summary>A pot set while no world answers (none up, or one with no seed) leaves the game its own seed, and
        /// its catch is the same before and after a load.</summary>
        [Test]
        public void Place_WithNoWorldToAsk_LeavesTheGameItsSeed([Values(true, false)] bool noWorldAtAll, [Values(777, 0)] int held)
        {
            RegisterCatchSpecies();
            _env.Seed = 0;
            if (noWorldAtAll) GameServices.Environment = null;
            _save.WorldSeed = held;
            var svc = MakeService();
            PlacedTrap live = svc.PlaceTrap(_lobsterTrap, _herring, new Vector2(3f, -4f), "region.coddle_cove");
            Assert.AreEqual(held != 0 ? held : WorldSeeds.Authored, _save.WorldSeed);

            double midFill = live.PlacementGameTimeSeconds + 24.0 * 75.0;
            var ctx = TrapContext();
            List<CatchItem> before = new List<CatchItem>(), after = new List<CatchItem>();
            live.ResolveCatches(midFill, in ctx, before);
            svc.RestoreFromSave(_save);
            svc.Live[0].ResolveCatches(midFill, in ctx, after);
            Assert.IsNotEmpty(before);
            CollectionAssert.AreEqual(before.ConvertAll(c => $"{c.SpeciesId} {c.WeightKg:R}"), after.ConvertAll(c => $"{c.SpeciesId} {c.WeightKg:R}"));
        }

        [Test]
        public void Place_ConsumesOneBaitFromStock()
        {
            RegisterCatchSpecies();
            _save.BaitStock.Add(new BaitStock("bait.herring", 2));
            var svc = MakeService();

            svc.PlaceTrap(_lobsterTrap, _herring, new Vector2(0, 0), "region.coddle_cove");
            Assert.AreEqual(1, _save.BaitStock[0].Count, "one bait consumed on placement (2 → 1)");

            svc.PlaceTrap(_lobsterTrap, _herring, new Vector2(1, 1), "region.coddle_cove");
            Assert.AreEqual(0, _save.BaitStock.Count, "the last bait spent → the stock record is dropped");
        }

        [Test]
        public void Haul_LandsCatch_RemovesTrapAndDto()
        {
            RegisterCatchSpecies();
            var svc = MakeService();
            PlacedTrap live = svc.PlaceTrap(_lobsterTrap, _herring, new Vector2(2f, 2f), "region.coddle_cove");

            _clock.Seconds = live.PlacementGameTimeSeconds + LobsterSoakSpan;   // advance past the soak

            int caught = 0;
            void OnCaught(FishCaught _) => caught++;
            EventBus.Subscribe<FishCaught>(OnCaught);

            var hold = new FakeHold();
            bool landed = svc.HaulTrap(live, hold, TrapContext());
            EventBus.Unsubscribe<FishCaught>(OnCaught);

            Assert.IsTrue(landed, "a soaked trap hauls a catch");
            Assert.AreEqual(1, hold.UsedUnits, "the catch landed in the hold");
            Assert.AreEqual(1, caught, "FishCaught fired (same land path as the rod)");
            Assert.AreEqual(0, svc.Live.Count, "the trap left the world after the haul");
            Assert.AreEqual(0, _save.PlacedTraps.Count, "the DTO was dropped from the save");
        }

        [Test]
        public void Haul_FullSoak_LandsTheFullPot()
        {
            // The owner's ask, end to end at the service: leave her down to HoursToFullPot and the pot
            // comes up with CapacityUnits animals — every one through the FishCaught land path.
            RegisterCatchSpecies();
            var svc = MakeService();
            PlacedTrap live = svc.PlaceTrap(_lobsterTrap, _herring, new Vector2(2f, 2f), "region.coddle_cove");

            _clock.Seconds = live.PlacementGameTimeSeconds + _lobsterTrap.HoursToFullPot * 75.0;

            int caught = 0;
            void OnCaught(FishCaught _) => caught++;
            EventBus.Subscribe<FishCaught>(OnCaught);

            var hold = new FakeHold { Capacity = 6 };
            bool landed = svc.HaulTrap(live, hold, TrapContext());
            EventBus.Unsubscribe<FishCaught>(OnCaught);

            Assert.IsTrue(landed, "a fully soaked pot hauls her whole catch");
            Assert.AreEqual(_lobsterTrap.CapacityUnits, hold.UsedUnits, "a full soak fills the pot to capacity");
            Assert.AreEqual(_lobsterTrap.CapacityUnits, caught, "one FishCaught per animal (the rod's land path)");
            Assert.AreEqual(0, svc.Live.Count, "the trap left the world after the haul");
        }

        [Test]
        public void Haul_NoRoomForTheWholeCatch_IsRefused_AndTheTrapStays()
        {
            // The N-animal "full hold" rule: the whole catch lands or none of it does. Contents are
            // recomputed, not stored — a partial take would dupe on the next haul, so the haul is refused
            // honestly and the trap stays down to try again with room. Nothing is silently lost.
            RegisterCatchSpecies();
            var svc = MakeService();
            PlacedTrap live = svc.PlaceTrap(_lobsterTrap, _herring, new Vector2(2f, 2f), "region.coddle_cove");

            _clock.Seconds = live.PlacementGameTimeSeconds + _lobsterTrap.HoursToFullPot * 75.0;   // full pot: 4

            var hold = new FakeHold { Capacity = 2 };   // room for 2 of the 4
            Assert.IsFalse(svc.HaulTrap(live, hold, TrapContext()), "not enough room for the whole catch → refused");
            Assert.AreEqual(0, hold.UsedUnits, "all-or-nothing: nothing landed");
            Assert.AreEqual(1, svc.Live.Count, "the trap stays down");
            Assert.AreEqual(1, _save.PlacedTraps.Count, "its DTO stays in the save");
        }

        [Test]
        public void Haul_BeforeSoak_YieldsNothing_AndLeavesTrapDown()
        {
            RegisterCatchSpecies();
            var svc = MakeService();
            PlacedTrap live = svc.PlaceTrap(_lobsterTrap, _herring, new Vector2(0, 0), "region.coddle_cove");

            _clock.Seconds = live.PlacementGameTimeSeconds + LobsterSoakSpan * 0.25;   // still soaking

            var hold = new FakeHold();
            Assert.IsFalse(svc.HaulTrap(live, hold, TrapContext()), "you can't haul a trap that hasn't soaked");
            Assert.AreEqual(0, hold.UsedUnits);
            Assert.AreEqual(1, svc.Live.Count, "the trap stays down to keep soaking");
            Assert.AreEqual(1, _save.PlacedTraps.Count, "its DTO stays in the save");
        }

        [Test]
        public void EmptyRegistry_SoakedTrap_HaulsEmpty()
        {
            // No species registered → the pool is empty → a soaked trap hauls nothing (graceful, no throw).
            var svc = MakeService();
            PlacedTrap live = svc.PlaceTrap(_lobsterTrap, _herring, new Vector2(0, 0), "region.coddle_cove");
            _clock.Seconds = live.PlacementGameTimeSeconds + LobsterSoakSpan;

            var hold = new FakeHold();
            Assert.IsFalse(svc.HaulTrap(live, hold, TrapContext()), "empty pool → empty haul");
            Assert.AreEqual(0, hold.UsedUnits);
        }

        [Test]
        public void Restore_RepublishesTrapPlaced_ForTheBuoy()
        {
            RegisterCatchSpecies();
            var svc = MakeService();
            svc.PlaceTrap(_lobsterTrap, _herring, new Vector2(7f, 8f), "region.coddle_cove");

            int placedSignals = 0;
            void OnPlaced(TrapPlaced _) => placedSignals++;
            EventBus.Subscribe<TrapPlaced>(OnPlaced);
            svc.RestoreFromSave(_save);   // a load rebuilds the world
            EventBus.Unsubscribe<TrapPlaced>(OnPlaced);

            Assert.AreEqual(1, placedSignals, "each restored trap re-publishes TrapPlaced so the buoy reappears");
        }

        [Test]
        public void RestartInTheSameClockSecond_NeverReusesARestoredId()
        {
            var firstService = MakeService();
            _clock.Seconds = PlaceTime + 0.125d;
            var original = firstService.PlaceTrap(_lobsterTrap, _herring, Vector2.zero, "region.st_peters");
            string originalId = original.InstanceId;
            Object.DestroyImmediate(firstService.gameObject);

            var restarted = MakeService();
            restarted.RestoreFromSave(_save);
            _clock.Seconds = PlaceTime + 0.875d;
            var next = restarted.PlaceTrap(_lobsterTrap, _herring, Vector2.one, "region.st_peters");
            Assert.AreEqual("trap.lobster#5000.1", originalId);
            Assert.AreEqual("trap.lobster#5000.2", next.InstanceId);
            Assert.AreEqual(2, _save.PlacedTraps.Count);
            restarted.RemoveTrap(next);
            Assert.AreEqual(1, restarted.Live.Count);
            Assert.AreEqual(originalId, restarted.Live[0].InstanceId);
            Assert.AreEqual(1, _save.PlacedTraps.Count);
            Assert.AreEqual(originalId, _save.PlacedTraps[0].InstanceId);
        }

        [Test]
        public void NewId_SkipsSavedRowsEvenWhenTheirKindCannotBeRestored()
        {
            _save.PlacedTraps.Add(new PlacedTrapDto
            {
                InstanceId = "trap.lobster#5000.1", TrapDefId = "trap.missing",
                PlacementGameTimeSeconds = PlaceTime
            });
            var svc = MakeService();
            var next = svc.PlaceTrap(_lobsterTrap, _herring, Vector2.zero, "region.st_peters");
            Assert.AreEqual("trap.lobster#5000.2", next.InstanceId);
            Assert.AreEqual(2, _save.PlacedTraps.Count);
            Assert.AreEqual("trap.missing", _save.PlacedTraps[0].TrapDefId);
        }

        [Test]
        public void NewId_SkipsRestoredLiveIdsWithoutASaveService()
        {
            _save.PlacedTraps.Add(new PlacedTrapDto
            {
                InstanceId = "trap.lobster#5000.1", TrapDefId = _lobsterTrap.Id,
                PlacementGameTimeSeconds = PlaceTime, Region = "region.st_peters"
            });
            GameServices.Save = null;
            var svc = MakeService();
            svc.RestoreFromSave(_save);
            var next = svc.PlaceTrap(_lobsterTrap, null, Vector2.one, "region.st_peters");
            Assert.AreEqual("trap.lobster#5000.2", next.InstanceId);
            Assert.AreEqual(2, svc.Live.Count);
            Assert.AreEqual(1, _save.PlacedTraps.Count);
        }

        [Test]
        public void Restore_ReplaysAllPlacementFieldsAndSavedSeedWithoutSpendingBait()
        {
            _clock.Seconds = PlaceTime + 0.125d;
            _save.BaitStock.Add(new BaitStock(_herring.Id, 2));
            var svc = MakeService();
            svc.PlaceTrap(_lobsterTrap, _herring, new Vector2(-3.25f, 4.5f), "region.st_peters");
            var before = _save.PlacedTraps[0];
            int seed = _save.WorldSeed;
            _env.Seed++;
            _clock.Seconds += 100d;
            svc.RestoreFromSave(_save);
            Assert.AreEqual(1, svc.Live.Count);
            var restored = svc.Live[0];
            Assert.AreEqual(before.InstanceId, restored.InstanceId);
            Assert.AreEqual(before.TrapDefId, restored.Trap.Id);
            Assert.AreEqual(before.BaitId, restored.BaitId);
            Assert.AreEqual(before.Region, restored.RegionId);
            Assert.AreEqual(before.PlacementGameTimeSeconds, restored.PlacementGameTimeSeconds);
            Assert.AreEqual(before.PosX, restored.transform.position.x);
            Assert.AreEqual(before.PosY, restored.transform.position.y);
            Assert.AreEqual(seed, restored.WorldSeed);
            Assert.AreEqual(before, _save.PlacedTraps[0]);
            Assert.AreEqual(1, _save.BaitStock[0].Count);
        }

        [Test]
        public void RestoreNull_ClearsOnlyLiveTrapsAndPublishesRemoval()
        {
            var svc = MakeService();
            var live = svc.PlaceTrap(_lobsterTrap, _herring, Vector2.zero, "region.st_peters");
            string id = live.InstanceId;
            var removed = new List<string>();
            void OnRemoved(TrapRemoved e) => removed.Add(e.InstanceId);
            EventBus.Subscribe<TrapRemoved>(OnRemoved);
            svc.RestoreFromSave(null);
            Assert.AreEqual(0, svc.Live.Count);
            CollectionAssert.AreEqual(new[] { id }, removed);
            Assert.AreEqual(1, _save.PlacedTraps.Count);
            Assert.AreEqual(id, _save.PlacedTraps[0].InstanceId);
        }

        [Test]
        public void Haul_StampsLandingTimeAndCannotLandTheSameTrapTwice()
        {
            RegisterCatchSpecies();
            var trap = MakeTrapObject("trap.fixture", PlaceTime);
            _clock.Seconds = PlaceTime + LobsterSoakSpan;
            var hold = new FakeHold();
            var caught = new List<CatchItem>();
            void OnCaught(FishCaught e) => caught.Add(e.Item);
            EventBus.Subscribe<FishCaught>(OnCaught);
            var ctx = TrapContext();
            Assert.IsTrue(trap.TryHaul(hold, in ctx));
            Assert.AreEqual(PlacedTrapState.Hauled, trap.StateAt(_clock.Seconds));
            Assert.AreEqual(1, hold.UsedUnits);
            Assert.AreEqual(1, caught.Count);
            Assert.AreEqual(_clock.Seconds, hold.Items[0].Freshness.LastSettleGameSeconds);
            Assert.AreEqual(hold.Items[0], caught[0]);
            Assert.IsTrue(trap.TryGetLastCatch(out var last));
            Assert.AreEqual(hold.Items[0], last);
            Assert.IsFalse(trap.TryHaul(hold, in ctx));
            Assert.AreEqual(1, hold.UsedUnits);
            Assert.AreEqual(1, caught.Count);
        }
    }
}
