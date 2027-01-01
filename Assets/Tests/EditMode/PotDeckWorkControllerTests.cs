using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;   // ToolDef — the rod a live cast now needs IN HAND

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The Build-7 deck-work SEAMS, driven end-to-end at the controller level with fakes (the
    /// TrapHaulControllerTests harness style — glass sea, no scene, no input, no Time):
    ///
    ///   (1) a surfacing haul on a deck-working trap lands the POT, not the catch — nothing in the hold,
    ///       the trap out of the world AND the save (a reload can never re-haul it: no dupes);
    ///   (2) the deck cycle over the live controller — pick → band (the unchanged FishCaught land path)
    ///       → bait (consumes stock) → T sets HER pre-baited (no second bait charge);
    ///   (3) the haul refuses to start while a pot is aboard (one pot at a time, cozy toast);
    ///   (4) THE HOLD-RELEASE LATCH (the #181/#184 trap, third verse): a pot being worked owns Space —
    ///       the cast stands down, and when the pot clears a still-held key must NOT flip into a cast;
    ///   (5) the cozy auto-resolve lands keepers per the deterministic sort — no dupes, one land path.
    /// </summary>
    public class PotDeckWorkControllerTests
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
            public EnvironmentSample Sample() => default;      // glass sea → the deterministic calm wind-in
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

        private sealed class DeepTerrain : ITidalTerrain
        {
            public float ElevationAt(Vector2 worldPos) => -10f;   // deep everywhere → the set gate opens
        }

        private readonly List<Object> _spawned = new();
        private FakeClock _clock;
        private SaveData _save;
        private TrapDef _trap;
        private BaitDef _bait;
        private DeckWorkDef _deckDef;

        private const double PlaceTime = 5000.0;
        private static readonly double SoakSpan = 12.0 * 75.0;

        [SetUp]
        public void SetUp()
        {
            EventBus.Clear<FishCaught>();
            EventBus.Clear<TrapPlaced>();
            EventBus.Clear<TrapRemoved>();
            EventBus.Clear<TrapHaulStateChanged>();
            EventBus.Clear<DevNotice>();
            EventBus.Clear<ControlModeChanged>();
            GameServices.Reset();
            InteractionGate.Reset();
            FishSpeciesRegistry.Reset();

            _clock = new FakeClock { Seconds = PlaceTime };
            _save = SaveMigration.NewGame();
            GameServices.Clock = _clock;
            GameServices.Environment = new FakeEnv();
            GameServices.Save = new FakeSaveService(_save);

            FishSpeciesRegistry.Register(MakeSpecies("fish.lobster", "American Lobster"));

            // A deck ruleset with FORCED outcomes so the cycle is fully deterministic in the seam test:
            // every animal a keeper (min keep 0), never berried, never nipped.
            _deckDef = ScriptableObject.CreateInstance<DeckWorkDef>();
            _deckDef.Id = "deckwork.test"; _deckDef.DisplayName = "Test deck work";
            _deckDef.NipChanceRushed01 = 0f; _deckDef.NipChanceCareful01 = 0f;
            _deckDef.SpeciesRules = new[]
            {
                new SpeciesDeckRule
                {
                    SpeciesId = "fish.lobster", MinKeepSizeMm = 0f, SizeMinMm = 62f, SizeMaxMm = 140f,
                    CanBeBerried = false, BerriedChance01 = 0f, Shape = DeckAnimalShape.Lobster,
                },
            };
            _spawned.Add(_deckDef);

            _trap = ScriptableObject.CreateInstance<TrapDef>();
            _trap.Id = "trap.lobster"; _trap.DisplayName = "Lobster Pot";
            _trap.AllowedCatchFishIds = new[] { "fish.lobster" };
            _trap.RequiredBaitId = "bait.herring";
            _trap.SoakHours = 12f; _trap.MinSoakDepthMeters = 3f; _trap.MaxSoakDepthMeters = 40f;
            _trap.DeckWork = _deckDef;                                  // ← the Build-7 opt-in
            _spawned.Add(_trap);

            _bait = ScriptableObject.CreateInstance<BaitDef>();
            _bait.Id = "bait.herring"; _bait.DisplayName = "Herring";
            _bait.FavorsSpeciesIds = new[] { "fish.lobster" };
            _spawned.Add(_bait);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Clear<FishCaught>();
            EventBus.Clear<TrapPlaced>();
            EventBus.Clear<TrapRemoved>();
            EventBus.Clear<TrapHaulStateChanged>();
            EventBus.Clear<DevNotice>();
            EventBus.Clear<ControlModeChanged>();
            InteractionGate.Reset();
            GameServices.Reset();
            FishSpeciesRegistry.Reset();
            foreach (var o in _spawned) if (o != null) Object.DestroyImmediate(o);
            _spawned.Clear();
        }

        private FishSpeciesDef MakeSpecies(string id, string name)
        {
            var f = ScriptableObject.CreateInstance<FishSpeciesDef>();
            f.Id = id; f.DisplayName = name; f.Category = FishCategory.Shellfish;
            f.RegionIds = new[] { "region.coddle_cove" };
            f.AllowedGear = Gear.Trap; f.Seasons = SeasonMask.AllYear;
            f.MinTide = -10f; f.MaxTide = 10f; f.StartHour = 0f; f.EndHour = 24f;
            f.MinWeightKg = 0.5f; f.MaxWeightKg = 1.5f; f.BaseValue = 28; f.SupplyElasticity = 0.35f;
            f.SpawnWeight = 1f;
            _spawned.Add(f);
            return f;
        }

        private PlacedTrapService MakeService()
        {
            var go = new GameObject("PlacedTrapService");
            _spawned.Add(go);
            var svc = go.AddComponent<PlacedTrapService>();
            svc.Configure(new[] { _trap }, new[] { _bait }, go.transform);
            return svc;
        }

        /// <summary>The boat rig at the trap (in reach), glass-calm fast wind-in — two 1s holds surface.</summary>
        private TrapHaulController MakeHaul(PlacedTrapService svc, FakeHold hold, Vector2 railPos)
        {
            var railGo = new GameObject("Rail");
            railGo.transform.position = railPos;
            _spawned.Add(railGo);

            var go = new GameObject("Dory");
            _spawned.Add(go);
            var ctrl = go.AddComponent<TrapHaulController>();
            ctrl.Configure(svc, railGo.transform, hold, "region.coddle_cove", calmHaulRate: 0.6f);
            ctrl.OnControlModeChanged(new ControlModeChanged(ControlMode.OnDeck));
            return ctrl;
        }

        /// <summary>Haul the placed pot up: start + two 1-second holds (glass sea) → Surface.</summary>
        private static void HaulToSurface(TrapHaulController haul)
        {
            Assert.IsTrue(haul.TryStartHaul(), "a pot alongside starts a haul");
            haul.TickHaul(1f, holding: true);
            haul.TickHaul(1f, holding: true);
            Assert.IsFalse(haul.IsHauling, "two calm holds surface the pot");
        }

        /// <summary>The deck controller the haul spawned on its own GameObject at pot-aboard.</summary>
        private static PotDeckWorkController DeckOf(TrapHaulController haul)
        {
            var deck = haul.GetComponent<PotDeckWorkController>();
            Assert.IsNotNull(deck, "the haul spawns its deck-work sibling when a deck-working pot surfaces");
            return deck;
        }

        /// <summary>One release-then-hold-then-release verb on the deck: clears any pending release
        /// latch, holds for <paramref name="seconds"/>, releases. The grab resolves on the release; a
        /// band/bait completes mid-hold. Mirrors real hands on the key.</summary>
        private static void Work(PotDeckWorkController deck, float seconds)
        {
            deck.TickWork(0.02f, holding: false);   // clear any require-release from the last action
            deck.TickWork(seconds, holding: true);
            deck.TickWork(0.02f, holding: false);
        }

        private void GrantBait(int count)
        {
            _save.BaitStock ??= new List<BaitStock>();
            _save.BaitStock.Add(new BaitStock(_bait.Id, count));
        }

        private static int BaitCount(SaveData save, string baitId)
        {
            if (save?.BaitStock == null) return 0;
            for (int i = 0; i < save.BaitStock.Count; i++)
                if (save.BaitStock[i].BaitId == baitId) return save.BaitStock[i].Count;
            return 0;
        }

        // ---- (1) the pot lands ABOARD, not in the hold --------------------------------------------

        [Test]
        public void SurfacingADeckWorkingTrap_LandsThePot_NotTheCatch()
        {
            var svc = MakeService();
            svc.PlaceTrap(_trap, _bait, new Vector2(1f, 1f), "region.st_peters");
            _clock.Seconds = PlaceTime + SoakSpan;

            var hold = new FakeHold();
            var haul = MakeHaul(svc, hold, new Vector2(1f, 1f));

            int caught = 0;
            void OnCaught(FishCaught _) => caught++;
            EventBus.Subscribe<FishCaught>(OnCaught);
            HaulToSurface(haul);
            EventBus.Unsubscribe<FishCaught>(OnCaught);

            var deck = DeckOf(haul);
            Assert.IsTrue(deck.HasPotAboard, "the pot is on the deck, catch still inside");
            Assert.AreEqual(0, hold.UsedUnits, "NOTHING landed yet — landing now happens through the deck work");
            Assert.AreEqual(0, caught, "no FishCaught until a keeper is banded");
            Assert.AreEqual(0, svc.Live.Count, "the trap left the world");
            Assert.AreEqual(0, _save.PlacedTraps.Count,
                "…and the save (a reload can never re-haul it — the no-dupes half of the compromise)");
            Assert.AreEqual(1, deck.Pot.Animals.Count, "the resolved catch rides in the pot");
        }

        [Test]
        public void AnUnsoakedDeckWorkingTrap_StillComesUpEmpty_AndStaysDown()
        {
            var svc = MakeService();
            svc.PlaceTrap(_trap, _bait, new Vector2(1f, 1f), "region.st_peters");
            _clock.Seconds = PlaceTime + SoakSpan * 0.25;      // NOT ready

            var haul = MakeHaul(svc, new FakeHold(), new Vector2(1f, 1f));
            HaulToSurface(haul);

            var deck = haul.GetComponent<PotDeckWorkController>();
            Assert.IsTrue(deck == null || !deck.HasPotAboard, "an empty pot never lands on the deck");
            Assert.AreEqual(1, svc.Live.Count, "the unready trap stays down to keep soaking (the old cozy beat)");
        }

        [Test]
        public void ALegacyTrap_WithoutADeckWorkDef_StillLandsInstantly()
        {
            _trap.DeckWork = null;                              // the pre-Build-7 shape
            var svc = MakeService();
            svc.PlaceTrap(_trap, _bait, new Vector2(1f, 1f), "region.st_peters");
            _clock.Seconds = PlaceTime + SoakSpan;

            var hold = new FakeHold();
            var haul = MakeHaul(svc, hold, new Vector2(1f, 1f));
            HaulToSurface(haul);

            Assert.AreEqual(1, hold.UsedUnits, "no DeckWorkDef → the legacy instant land (older content unchanged)");
            var deck = haul.GetComponent<PotDeckWorkController>();
            Assert.IsTrue(deck == null || !deck.HasPotAboard);
        }

        // ---- (2) the full deck cycle over the live controller --------------------------------------

        [Test]
        public void TheDeckCycle_PickBandBaitSet_EndToEnd()
        {
            GrantBait(2);
            var svc = MakeService();
            svc.PlaceTrap(_trap, _bait, new Vector2(1f, 1f), "region.st_peters");   // consumes 1 → 1 left
            Assert.AreEqual(1, BaitCount(_save, _bait.Id));
            _clock.Seconds = PlaceTime + SoakSpan;

            var hold = new FakeHold();
            var haul = MakeHaul(svc, hold, new Vector2(1f, 1f));
            HaulToSurface(haul);
            var deck = DeckOf(haul);
            deck.OnControlModeChanged(new ControlModeChanged(ControlMode.OnDeck));

            int caught = 0;
            void OnCaught(FishCaught _) => caught++;
            EventBus.Subscribe<FishCaught>(OnCaught);

            // PICK: a full careful hold, released — forced-keeper facts → the keeper waits on deck.
            Work(deck, 1.0f);
            Assert.AreEqual(0, deck.Pot.InPotCount, "picked out");
            Assert.AreEqual(1, deck.Pot.OnDeckCount, "the keeper waits for its bands");
            Assert.AreEqual(0, hold.UsedUnits, "an unbanded keeper does NOT count yet");

            // BAND: a hold over the keeper completes at BandSeconds → it lands, sellable.
            Work(deck, 1.0f);
            Assert.AreEqual(1, hold.UsedUnits, "banded → stowed through the unchanged IHold path");
            Assert.AreEqual(1, caught, "FishCaught fired — the same land path the rod uses");
            Assert.AreEqual("fish.lobster", hold.Items[0].SpeciesId);

            // BAIT: the emptied pot takes one herring from the locker.
            Assert.IsTrue(deck.Pot.NeedsBait);
            Work(deck, 1.2f);
            Assert.IsTrue(deck.Pot.ReadyToSet, "baited → ready to set");
            Assert.AreEqual(0, BaitCount(_save, _bait.Id), "the re-bait consumed the one bait in stock");

            EventBus.Unsubscribe<FishCaught>(OnCaught);

            // SET (T): pre-baited — the set consumes NO second bait and the deck clears.
            GameServices.TidalTerrain = new DeepTerrain();
            // The dev input must live on the BOAT GameObject to see the deck sibling — mirror the rig.
            var dev = haul.gameObject.AddComponent<DevTrapInput>();
            dev.Configure(svc, haul.transform, _trap, _bait, "region.st_peters");
            dev.OnControlModeChanged(new ControlModeChanged(ControlMode.OnDeck));

            var result = dev.DropTrap();
            Assert.AreEqual(PlacedTrapService.PlaceResult.Placed, result, "a READY pot sets");
            Assert.IsFalse(deck.HasPotAboard, "the deck is clear — she's back in the water");
            Assert.AreEqual(1, svc.Live.Count, "the pot soaks again");
            Assert.AreEqual(1, _save.PlacedTraps.Count, "…and is mirrored back into the save");
            Assert.AreEqual(0, BaitCount(_save, _bait.Id), "the set charged NO second bait (pre-baited)");
        }

        [Test]
        public void T_RefusesAnUnworkedPot_WithTheCozyReason()
        {
            GrantBait(1);
            var svc = MakeService();
            svc.PlaceTrap(_trap, _bait, new Vector2(1f, 1f), "region.st_peters");
            _clock.Seconds = PlaceTime + SoakSpan;
            var haul = MakeHaul(svc, new FakeHold(), new Vector2(1f, 1f));
            HaulToSurface(haul);
            var deck = DeckOf(haul);

            GameServices.TidalTerrain = new DeepTerrain();
            var dev = haul.gameObject.AddComponent<DevTrapInput>();
            dev.Configure(svc, haul.transform, _trap, _bait, "region.st_peters");
            dev.OnControlModeChanged(new ControlModeChanged(ControlMode.OnDeck));

            Assert.AreEqual(PotDeckWorkController.DeckSetState.StillFull, deck.SetState);
            Assert.AreEqual(PlacedTrapService.PlaceResult.PotNotReady, dev.DropTrap(),
                "a pot still full refuses the set — work her first");
            Assert.IsTrue(deck.HasPotAboard, "nothing lost on the refusal");
            Assert.AreEqual(0, svc.Live.Count, "and nothing placed");
        }

        [Test]
        public void WithNoneOfHerBaitAboard_TheEmptyPotIsPutAway_AndHeIsToldWhichBait()
        {
            _save.PotStock?.Clear();
            PotLocker.AddOwned(_save, _trap.Id, 1);
            var svc = MakeService();
            svc.PlaceTrap(_trap, _bait, new Vector2(1f, 1f), "region.st_peters");   // greybox drop: no stock, still places
            _clock.Seconds = PlaceTime + SoakSpan;
            var hold = new FakeHold();
            var haul = MakeHaul(svc, hold, new Vector2(1f, 1f));
            HaulToSurface(haul);
            var deck = DeckOf(haul);
            deck.OnControlModeChanged(new ControlModeChanged(ControlMode.OnDeck));
            string told = "";
            void OnNotice(DevNotice n) => told = n.Text;
            EventBus.Subscribe<DevNotice>(OnNotice);

            Work(deck, 1.0f);   // pick
            Work(deck, 1.0f);   // band
            Assert.IsTrue(deck.Pot.NeedsBait);
            StringAssert.Contains("herring", told, "as she is emptied he is told which bait is missing");
            Assert.AreEqual(PotDeckWorkController.DeckVerb.PutAway, deck.ResolveVerb());
            Assert.AreEqual(0, PotLocker.AvailableCount(_save, _trap.Id, svc.AboardPotCount(_trap.Id)), "on the deck, so not spare");
            Work(deck, 1.2f);
            EventBus.Unsubscribe<DevNotice>(OnNotice);
            Assert.IsFalse(deck.HasPotAboard, "she never stands in the way for want of bait");
            Assert.AreEqual(1, PotLocker.AvailableCount(_save, _trap.Id, svc.AboardPotCount(_trap.Id)), "one pot, spare again");
            Assert.AreEqual(1, hold.UsedUnits, "and the catch is kept");
        }

        [Test]
        public void ASoakedPotWithNothingInHer_ComesAboard_ToBeBaitedOrPutAway()
        {
            GrantBait(2);
            var svc = MakeService();
            svc.PlaceTrap(_trap, _bait, new Vector2(1f, 1f), "region.st_peters");
            _clock.Seconds = PlaceTime + SoakSpan;
            FishSpeciesRegistry.Reset();   // nothing here goes into a pot
            var haul = MakeHaul(svc, new FakeHold(), new Vector2(1f, 1f));
            HaulToSurface(haul);
            var deck = DeckOf(haul);
            Assert.IsTrue(deck.HasPotAboard, "left on the bottom she could never be got back");
            Assert.AreEqual(0, deck.Pot.Animals.Count);
            deck.OnControlModeChanged(new ControlModeChanged(ControlMode.OnDeck));
            Work(deck, 1.2f);
            Assert.IsTrue(deck.Pot.ReadyToSet);
        }

        [Test]
        public void ABaitedPotSquaredAway_GivesTheBaitBack()
        {
            GrantBait(2);
            var svc = MakeService();
            svc.PlaceTrap(_trap, _bait, new Vector2(1f, 1f), "region.st_peters");
            _clock.Seconds = PlaceTime + SoakSpan;
            var haul = MakeHaul(svc, new FakeHold(), new Vector2(1f, 1f));
            HaulToSurface(haul);
            var deck = DeckOf(haul);
            deck.OnControlModeChanged(new ControlModeChanged(ControlMode.OnDeck));
            Work(deck, 1.0f); Work(deck, 1.0f); Work(deck, 1.2f);
            Assert.AreEqual(0, BaitCount(_save, _bait.Id));
            deck.AutoResolvePot();
            Assert.AreEqual(1, BaitCount(_save, _bait.Id), "baited and never set: the bait is his");
        }

        // ---- a full hold -----------------------------------------------------------------------------

        /// <summary>The pot aboard, her one keeper on the deck, and a hold with no room in it.</summary>
        private PotDeckWorkController KeeperOnDeckAndNoRoom(out FakeHold hold)
        {
            GrantBait(3);
            var svc = MakeService();
            svc.PlaceTrap(_trap, _bait, new Vector2(1f, 1f), "region.st_peters");
            _clock.Seconds = PlaceTime + SoakSpan;
            hold = new FakeHold { Capacity = 0 };
            var haul = MakeHaul(svc, hold, new Vector2(1f, 1f));
            HaulToSurface(haul);
            var deck = DeckOf(haul);
            deck.OnControlModeChanged(new ControlModeChanged(ControlMode.OnDeck));
            Work(deck, 1.0f);
            Assert.AreEqual(1, deck.Pot.OnDeckCount);
            return deck;
        }

        [Test]
        public void AFullHold_ASecondLongerHoldLetsTheKeeperGo_AndTheWorkGoesOn()
        {
            PotDeckWorkController deck = KeeperOnDeckAndNoRoom(out _);
            Work(deck, 0.75f);
            Assert.AreEqual(1, deck.Pot.OnDeckCount, "the first hold only tells him: nothing is lost by accident");
            deck.TickWork(0.02f, false);
            deck.TickWork(0.75f, true);
            Assert.AreEqual(1, deck.Pot.OnDeckCount, "nor by a hold no longer than banding");
            deck.TickWork(0.5f, true);
            Assert.AreEqual(0, deck.Pot.OnDeckCount, "held on: over the side");
            Assert.AreEqual(1, deck.Pot.ReturnedCount);
            Assert.IsTrue(deck.Pot.NeedsBait, "and the pot can be baited: nobody is stuck");
        }

        [Test]
        public void AFullHold_TheKeeperGoesIntoABucketWithinReach_NotIntoOneFarOff()
        {
            PotDeckWorkController deck = KeeperOnDeckAndNoRoom(out FakeHold hold);
            var go = new GameObject("Bucket"); _spawned.Add(go);
            var bucket = go.AddComponent<CarriableBucket>();
            bucket.Configure(4, go.AddComponent<SpriteRenderer>(), "container.test.bucket");
            SavedCarriables.Register(bucket);
            try
            {
                go.transform.position = new Vector3(40f, 1f, 0f);
                Work(deck, 0.75f);
                Assert.AreEqual(0, bucket.UsedUnits, "forty metres off is not close by");
                go.transform.position = new Vector3(1.4f, 1f, 0f);
                Work(deck, 0.75f);
                Assert.AreEqual(1, bucket.UsedUnits, "a bucket set beside him takes it on the next hold");
                Assert.AreEqual(1, deck.Pot.BandedCount);
                Assert.AreEqual(0, hold.UsedUnits);
            }
            finally { SavedCarriables.Unregister(bucket); }
        }

        // ---- the water she lies in ---------------------------------------------------------------------

        [Test]
        public void APotInAnotherRegion_IsNotAlongside_ThoughTheSpotIsTheSame()
        {
            var svc = MakeService();
            GameServices.CurrentRegionId = "region.nine_mile_creek";
            svc.PlaceTrap(_trap, _bait, new Vector2(1f, 1f), "region.nine_mile_creek");
            _clock.Seconds = PlaceTime + SoakSpan;
            var haul = MakeHaul(svc, new FakeHold(), new Vector2(1f, 1f));
            GameServices.CurrentRegionId = "region.st_peters";
            Assert.IsFalse(haul.TryStartHaul(), "she lies at the creek, not here");
            GameServices.CurrentRegionId = "region.nine_mile_creek";
            Assert.IsTrue(haul.TryStartHaul());
        }

        [Test]
        public void APot_FishesTheCatchListOfTheWaterSheLiesIn()
        {
            FishSpeciesDef crab = MakeSpecies("fish.green_crab", "Green Crab");
            crab.RegionIds = new[] { "region.nine_mile_creek" };
            FishSpeciesRegistry.Register(crab);
            _trap.AllowedCatchFishIds = new[] { "fish.lobster", "fish.green_crab" };
            var svc = MakeService();
            GameServices.CurrentRegionId = "region.nine_mile_creek";
            svc.PlaceTrap(_trap, _bait, new Vector2(1f, 1f), "region.nine_mile_creek");
            _clock.Seconds = PlaceTime + SoakSpan;
            var haul = MakeHaul(svc, new FakeHold(), new Vector2(1f, 1f));   // authored for coddle cove, the lobster's
            HaulToSurface(haul);
            Assert.AreEqual("fish.green_crab", DeckOf(haul).Pot.Animals[0].Item.SpeciesId);
        }

        // ---- (3) one pot at a time -----------------------------------------------------------------

        [Test]
        public void AFreshHaul_RefusesToStart_WhileAPotIsAboard()
        {
            var svc = MakeService();
            svc.PlaceTrap(_trap, _bait, new Vector2(1f, 1f), "region.st_peters");
            svc.PlaceTrap(_trap, _bait, new Vector2(1.5f, 1f), "region.st_peters");
            _clock.Seconds = PlaceTime + SoakSpan;

            var haul = MakeHaul(svc, new FakeHold(), new Vector2(1f, 1f));
            HaulToSurface(haul);
            Assert.IsTrue(DeckOf(haul).HasPotAboard);

            Assert.IsFalse(haul.TryStartHaul(), "the deck works ONE pot at a time — square her away first");
            Assert.AreEqual(1, svc.Live.Count, "the second pot stays down, untouched");
        }

        // ---- (4) the hold-release latch (the #181/#184 trap, deck-work verse) -----------------------

        [Test]
        public void DeckWork_OwnsSpace_AndTheLatchCatchesTheCarriedHold_WhenThePotClears()
        {
            var svc = MakeService();
            svc.PlaceTrap(_trap, _bait, new Vector2(1f, 1f), "region.st_peters");
            _clock.Seconds = PlaceTime + SoakSpan;

            var hold = new FakeHold();
            var haul = MakeHaul(svc, hold, new Vector2(1f, 1f));

            // The full Dory rig: the handline + its dev input share the boat GameObject.
            var fishing = haul.gameObject.AddComponent<FishingController>();
            fishing.Configure(hold, new[] { MakeSpecies("fish.cod2", "Cod") }, "region.coddle_cove", Gear.Handline, seed: 7);
            var dev = haul.gameObject.AddComponent<DevFishingInput>();
            dev.OnControlModeChanged(new ControlModeChanged(ControlMode.OnDeck));

            // …with the rod in her hands. Since the tools-in-hand ruling a cast is not live without it, and
            // this test is about the DECK-WORK stand-down and the release latch — so the rod gate has to be
            // satisfied honestly, or step (b) ("pot cleared → the handline gate is open again") would be
            // asserting the wrong closed gate. She carried it aboard, which is exactly what carrying does.
            ToolInHand.Holding(ToolDef.RodId, _spawned);

            HaulToSurface(haul);
            var deck = DeckOf(haul);
            deck.OnControlModeChanged(new ControlModeChanged(ControlMode.OnDeck));
            Assert.IsTrue(deck.HasPotAboard);

            // (a) the stand-down: while the pot is being worked, Space belongs to the DECK — no cast.
            Assert.IsFalse(dev.FishingLive, "a pot aboard owns Space — the handline stands down");
            dev.TickFishing(0.05f, rawHeld: true);
            Assert.AreEqual(FishingPhase.Idle, fishing.Phase, "holding Space over the pot must never cast");

            // (b) the latch: clear the pot WITH the key still held (the auto-resolve path ends the work
            // exactly like a set would) — the reopened gate must swallow the carried-over hold.
            deck.AutoResolvePot();
            Assert.IsFalse(deck.HasPotAboard);
            Assert.IsTrue(dev.FishingLive, "pot cleared → the handline gate is open again");
            dev.TickFishing(0.05f, rawHeld: true);
            Assert.AreEqual(FishingPhase.Idle, fishing.Phase,
                "a key still held from the deck work must NOT auto-cast (the resurrected #184 bug, third verse)");

            // (c) a genuine release-then-flick casts (the press-to-cast is retired — the flick gesture
            // is the one cast path now).
            dev.TickFishing(0.05f, rawHeld: false);
            FlickGestures.CastLine(dev, fishing);
            Assert.AreEqual(FishingPhase.Waiting, fishing.Phase, "release-then-flick casts a fresh line");
        }

        // ---- (5) the cozy auto-resolve over the live controller -------------------------------------

        [Test]
        public void AutoResolve_LandsTheKeepers_OneToast_NoDupes()
        {
            var svc = MakeService();
            svc.PlaceTrap(_trap, _bait, new Vector2(1f, 1f), "region.st_peters");
            _clock.Seconds = PlaceTime + SoakSpan;
            var hold = new FakeHold();
            var haul = MakeHaul(svc, hold, new Vector2(1f, 1f));
            HaulToSurface(haul);
            var deck = DeckOf(haul);

            int caught = 0, toasts = 0;
            void OnCaught(FishCaught _) => caught++;
            void OnNotice(DevNotice _) => toasts++;
            EventBus.Subscribe<FishCaught>(OnCaught);
            EventBus.Subscribe<DevNotice>(OnNotice);
            deck.AutoResolvePot();
            deck.AutoResolvePot();   // idempotent — a second call is a no-op
            EventBus.Unsubscribe<FishCaught>(OnCaught);
            EventBus.Unsubscribe<DevNotice>(OnNotice);

            Assert.AreEqual(1, hold.UsedUnits, "the keeper landed as if picked + banded (forced-keeper facts)");
            Assert.AreEqual(1, caught, "…through the unchanged FishCaught path");
            Assert.AreEqual(1, toasts, "ONE summary toast, and none for the idempotent second call");
            Assert.IsFalse(deck.HasPotAboard, "the deck is squared away");
        }

        [Test]
        public void OffDeck_IsACozyPause_ThePotStays_AndWorkResumes()
        {
            var svc = MakeService();
            svc.PlaceTrap(_trap, _bait, new Vector2(1f, 1f), "region.st_peters");
            _clock.Seconds = PlaceTime + SoakSpan;
            var hold = new FakeHold();
            var haul = MakeHaul(svc, hold, new Vector2(1f, 1f));
            HaulToSurface(haul);
            var deck = DeckOf(haul);

            // Step to the helm mid-work: the pot STAYS (unlike the live haul's drop) — resume on return.
            deck.OnControlModeChanged(new ControlModeChanged(ControlMode.Aboard));
            Assert.IsTrue(deck.HasPotAboard, "leaving the deck pauses the work, never dumps the pot");
            Assert.IsFalse(deck.GearKeysLive, "…but the keys are dead off the deck");

            deck.OnControlModeChanged(new ControlModeChanged(ControlMode.OnDeck));
            Assert.IsTrue(deck.GearKeysLive);
            Work(deck, 1.0f);
            Assert.AreEqual(1, deck.Pot.OnDeckCount, "back on deck, the pick works exactly as before");
        }

        // ---- (6) CONSERVATION: the pot is counted once, and the bait is spent once ------------------

        /// <summary>The pot aboard must be counted EXACTLY once — in the hands or on the stack, never
        /// both (the deck would draw her twice) and never neither (she would vanish from the picture
        /// while still aboard).</summary>
        private static void AssertPotCountedExactlyOnce(PotDeckWorkController deck, string when)
        {
            DeckLoopState beat = deck.CurrentBeat();
            Assert.IsFalse(beat.PotInPlay && beat.StackedPots > 0,
                $"{when}: in the hands AND on the stack — the deck would draw the same pot twice");
            Assert.AreEqual(1, beat.StackedPots + (beat.PotInPlay ? 1 : 0),
                $"{when}: a pot is aboard, so the beat must account for her exactly once");
        }

        /// <summary>
        /// <b>CONSERVATION: one pot aboard is one pot in the beat, at every step of the cycle.</b>
        ///
        /// <para>The in-play pot and the stacked pot are exclusive by design — <c>CurrentBeat</c> says so
        /// in as many words — and the cycle crosses between them at the moment she is squared away, then
        /// drops her entirely at the toss. Those two crossings are where a count can go missing (drawn
        /// twice) or go unconsumed (drawn after she is over the side), and neither shows up in a
        /// single-step test. This walks the whole cycle and checks the ledger after each verb.</para>
        ///
        /// <para>It also pins the SHAPE of the count that reaches the drawer: the only producer of
        /// <see cref="DeckLoopStateChanged"/> works one pot at a time, so <c>StackedPots</c> is 0 or 1
        /// here and nothing else. Widening that is what would first exercise the multi-tier stack path,
        /// and this test is where the assumption is written down.</para>
        /// </summary>
        [Test]
        public void TheBeat_CountsThePotExactlyOnce_AtEveryStepOfTheCycle()
        {
            GrantBait(2);
            var svc = MakeService();
            svc.PlaceTrap(_trap, _bait, new Vector2(1f, 1f), "region.st_peters");   // consumes 1 → 1 left
            _clock.Seconds = PlaceTime + SoakSpan;

            var haul = MakeHaul(svc, new FakeHold(), new Vector2(1f, 1f));
            HaulToSurface(haul);
            var deck = DeckOf(haul);
            deck.OnControlModeChanged(new ControlModeChanged(ControlMode.OnDeck));

            AssertPotCountedExactlyOnce(deck, "aboard, still full");
            Assert.IsTrue(deck.CurrentBeat().PotInPlay, "a full pot is in the hands, not on the stack");

            Work(deck, 1.0f);                                  // PICK
            AssertPotCountedExactlyOnce(deck, "picked, the keeper waiting");

            Work(deck, 1.0f);                                  // BAND
            AssertPotCountedExactlyOnce(deck, "banded, the pot empty and unbaited");
            Assert.AreEqual(SternDeckStage.Baiting, deck.CurrentBeat().Stage);

            Work(deck, 1.2f);                                  // BAIT → squared away
            AssertPotCountedExactlyOnce(deck, "baited and squared away");

            DeckLoopState squared = deck.CurrentBeat();
            Assert.AreEqual(SternDeckStage.Stacking, squared.Stage,
                "squared away IS stacked — off the hands, waiting to go over the side");
            Assert.AreEqual(1, squared.StackedPots, "and she is the one pot on the stack");
            Assert.IsFalse(squared.PotInPlay, "…so she is no longer in play: the two are exclusive");

            deck.ClearPot();                                   // THE TOSS — she goes over the rail

            DeckLoopState gone = deck.CurrentBeat();
            Assert.AreEqual(0, gone.StackedPots + (gone.PotInPlay ? 1 : 0),
                "over the side is counted NOWHERE — a stack that keeps her is the unconsumed count");
            Assert.AreEqual(SternDeckStage.None, gone.Stage, "and the deck falls honestly idle");
            Assert.IsFalse(deck.HasPotAboard);
        }

        /// <summary>
        /// <b>CONSERVATION: the re-bait spends exactly one bait, and only once.</b>
        ///
        /// <para>Baiting is the one verb in the cycle that consumes a durable, saved resource, so it is
        /// the one that can go wrong in both directions: a hold that charged twice would quietly drain
        /// the locker, and a squared-away pot that could be baited again would let one pot eat the whole
        /// stock. Both are the same question — does the verb consume once and then stop being available
        /// — so the test holds over her repeatedly after she is already baited.</para>
        /// </summary>
        [Test]
        public void TheRebait_SpendsExactlyOneBait_AndABaitedPotCannotSpendAnother()
        {
            GrantBait(3);
            var svc = MakeService();
            svc.PlaceTrap(_trap, _bait, new Vector2(1f, 1f), "region.st_peters");   // consumes 1 → 2 left
            Assert.AreEqual(2, BaitCount(_save, _bait.Id), "the placement charged exactly one");
            _clock.Seconds = PlaceTime + SoakSpan;

            var haul = MakeHaul(svc, new FakeHold(), new Vector2(1f, 1f));
            HaulToSurface(haul);
            var deck = DeckOf(haul);
            deck.OnControlModeChanged(new ControlModeChanged(ControlMode.OnDeck));

            Work(deck, 1.0f);                                  // PICK
            Work(deck, 1.0f);                                  // BAND
            Assert.AreEqual(2, BaitCount(_save, _bait.Id),
                "picking and banding are not consumables — nothing spent before the bait verb");

            Work(deck, 1.2f);                                  // BAIT
            Assert.IsTrue(deck.Pot.Baited, "she is baited");
            Assert.AreEqual(1, BaitCount(_save, _bait.Id), "and it cost exactly one from the locker");

            // Hold over her again, twice. There is no verb left to perform on a squared-away pot, and a
            // second charge here is the defect this test exists to catch.
            Work(deck, 1.2f);
            Work(deck, 1.2f);
            Assert.AreEqual(1, BaitCount(_save, _bait.Id),
                "a baited pot cannot be baited again — the locker is untouched by the extra holds");
            Assert.AreEqual(PotDeckWorkController.DeckSetState.Ready, deck.SetState,
                "…and she is still simply ready to set");

            // And the toss spends nothing either: the bait rode into the water with her.
            deck.ClearPot();
            Assert.AreEqual(1, BaitCount(_save, _bait.Id), "setting her charges no further bait");
        }

        // ---- the save (v36, ADR 0072) ------------------------------------------------------------

        private const string Dory = "boat.dory", Punt = "boat.punt";

        /// <summary>A full pot of four, with shorts and hens among them, on the dory's deck.</summary>
        private (PotDeckWorkController deck, FakeHold hold) AFullPotAboard()
        {
            _save.OwnedBoats = new List<string> { Dory, Punt };
            _save.ActiveHullId = Dory;
            PotLocker.AddOwned(_save, _trap.Id, 3);
            _trap.CapacityUnits = 4;
            _deckDef.SpeciesRules[0].MinKeepSizeMm = 90f;
            _deckDef.SpeciesRules[0].CanBeBerried = true;
            _deckDef.SpeciesRules[0].BerriedChance01 = 0.3f;
            GrantBait(2);
            var svc = MakeService();
            svc.PlaceTrap(_trap, _bait, new Vector2(1f, 1f), "region.st_peters");
            _clock.Seconds = PlaceTime + SoakSpan * 6;
            var hold = new FakeHold { Capacity = 20 };
            var haul = MakeHaul(svc, hold, new Vector2(1f, 1f));
            HaulToSurface(haul);
            var deck = DeckOf(haul);
            deck.OnControlModeChanged(new ControlModeChanged(ControlMode.OnDeck));
            Assert.AreEqual(4, deck.Pot.Animals.Count);
            return (deck, hold);
        }

        /// <summary>The game is saved and closed, and loaded into a boat and a hold that know nothing of it.</summary>
        private (TrapHaulController haul, FakeHold hold) CloseAndOpen(PotDeckWorkController deck)
        {
            deck.KeepInSave();   // what the edge before every save does
            _save = SaveSerialization.FromJson(SaveSerialization.ToJson(_save));
            GameServices.Save = new FakeSaveService(_save);
            var hold = new FakeHold { Capacity = 20 };
            var haul = MakeHaul(MakeService(), hold, new Vector2(1f, 1f));
            haul.OnGameLoaded(new GameLoaded());
            return (haul, hold);
        }

        private static void SameAnimals(DeckPot was, DeckPot now)
        {
            Assert.AreNotSame(was, now);
            Assert.AreEqual(was.InstanceId, now.InstanceId);
            Assert.AreEqual(was.RegionId, now.RegionId);
            Assert.AreEqual(was.HaulDate, now.HaulDate, "what is in season is read from the day she was hauled");
            Assert.AreEqual(was.Baited, now.Baited);
            Assert.AreSame(was.LoadedBait, now.LoadedBait);
            Assert.AreEqual(was.Animals.Count, now.Animals.Count);
            for (int i = 0; i < was.Animals.Count; i++)
            {
                DeckPot.Animal a = was.Animals[i], b = now.Animals[i];
                Assert.AreEqual((a.Item.SpeciesId, a.Item.WeightKg, a.Item.BaseValue, a.SizeMm, a.Berried, a.Keeper),
                                (b.Item.SpeciesId, b.Item.WeightKg, b.Item.BaseValue, b.SizeMm, b.Berried, b.Keeper), "animal " + i);
                Assert.AreEqual((a.Fate, a.GrabAttempts, a.DeckSlot), (b.Fate, b.GrabAttempts, b.DeckSlot), "how far he got with " + i);
            }
        }

        private static void WorkToTheEnd(PotDeckWorkController deck)
        {
            for (int i = 0; i < 40 && (deck.Pot.InPotCount > 0 || deck.Pot.OnDeckCount > 0); i++) Work(deck, 3f);
            Assert.AreEqual(0, deck.Pot.InPotCount + deck.Pot.OnDeckCount, "she is worked out");
        }

        [Test]
        public void ThePotOnDeck_ComesBackAsItWas_FromEveryPointOfTheWork([Values(0, 1, 2, 3, 4, 5, 6)] int holds)
        {
            var (deck, hold) = AFullPotAboard();
            for (int i = 0; i < holds && (deck.Pot.InPotCount > 0 || deck.Pot.OnDeckCount > 0); i++) Work(deck, 3f);
            int stowed = hold.UsedUnits;
            var (haul, after) = CloseAndOpen(deck);
            var back = DeckOf(haul);
            Assert.IsTrue(back.HasPotAboard);
            SameAnimals(deck.Pot, back.Pot);
            Assert.AreEqual(0, after.UsedUnits, "nothing of hers is stowed by the load");
            Assert.AreEqual(0, _save.PlacedTraps.Count, "and she is not in the water too");
            Assert.AreEqual(1, back.CountAboardOf(_trap.Id));

            // Worked to the end, both give him the same: nothing lost, nothing twice.
            WorkToTheEnd(deck);
            WorkToTheEnd(back);
            Assert.AreEqual(hold.UsedUnits, stowed + after.UsedUnits);
            for (int i = 0; i < after.UsedUnits; i++)
                Assert.AreEqual(hold.Items[stowed + i].WeightKg, after.Items[i].WeightKg);
        }

        [Test]
        public void ABaitedPot_IsStillBaitedAfterALoad_AndTheLoadDoesNotBringHerBackOnceSheIsGone()
        {
            var (deck, _) = AFullPotAboard();
            WorkToTheEnd(deck);
            Work(deck, 1.2f);
            Assert.IsTrue(deck.Pot.ReadyToSet);
            int bait = BaitCount(_save, _bait.Id);
            var (haul, _) = CloseAndOpen(deck);
            var back = DeckOf(haul);
            Assert.IsTrue(back.Pot.ReadyToSet);
            Assert.AreSame(_bait, back.Pot.LoadedBait);
            Assert.AreEqual(bait, BaitCount(_save, _bait.Id));

            back.AutoResolvePot();                  // squared away: the bait is his again, the deck clear
            Assert.AreEqual(bait + 1, BaitCount(_save, _bait.Id));
            Assert.IsEmpty(_save.DeckPots);
            var (again, _) = CloseAndOpen(back);
            Assert.IsFalse(again.TryGetComponent(out PotDeckWorkController _), "a clear deck needs no deck work");
        }

        [Test]
        public void EachBoat_KeepsThePotOnHerOwnDeck_AndBothCountAmongHis()
        {
            var (deck, _) = AFullPotAboard();
            Work(deck, 3f);
            deck.KeepInSave();
            DeckPotDto hers = SaveSerialization.FromJson(SaveSerialization.ToJson(_save)).DeckPots[0];
            hers.BoatId = Punt;
            hers.InstanceId = "the punt's";
            DeckPotRows.Write(_save, hers);
            var haul = deck.GetComponent<TrapHaulController>();
            for (int i = 0; i < 2; i++)
            {
                Assert.AreEqual(2, haul.GetComponent<PotDeckWorkController>().CountAboardOf(_trap.Id));
                haul.ChangeBoats(Punt);
                Assert.AreEqual("the punt's", DeckOf(haul).Pot.InstanceId);
                Assert.AreEqual(2, DeckOf(haul).CountAboardOf(_trap.Id));
                haul.ChangeBoats(Dory);
                Assert.AreEqual(1, DeckOf(haul).Pot.OnDeckCount + DeckOf(haul).Pot.ReturnedCount, "as far as he had got with hers");
                Assert.AreNotEqual("the punt's", DeckOf(haul).Pot.InstanceId);
                haul = CloseAndOpen(DeckOf(haul)).haul;
            }
        }

        [Test]
        public void AnotherBoatGivenToHim_TakesThePotAlong_AndNoDeckHoldsTwo()
        {
            var (deck, hold) = AFullPotAboard();
            var haul = deck.GetComponent<TrapHaulController>();
            DeckPot pot = deck.Pot;
            haul.ComeWith(Punt);
            Assert.AreSame(pot, deck.Pot);
            Assert.AreEqual(1, _save.DeckPots.Count);
            Assert.IsNotNull(DeckPotRows.Find(_save, Punt));

            DeckPotDto dorys = SaveSerialization.FromJson(SaveSerialization.ToJson(_save)).DeckPots[0];
            dorys.BoatId = Dory;
            dorys.InstanceId = "the dory's";
            DeckPotRows.Write(_save, dorys);
            int keepers = 0;
            foreach (DeckPot.Animal a in pot.Animals) if (a.Keeper) keepers++;
            haul.ComeWith(Dory);
            Assert.AreEqual("the dory's", deck.Pot.InstanceId);
            Assert.AreEqual(keepers, hold.UsedUnits, "the one he brought is squared away, her keepers stowed");
            Assert.AreEqual(1, _save.DeckPots.Count);
        }

        [Test]
        public void ALoad_NeverCarriesThePotIntoAnotherGame()
        {
            var (deck, hold) = AFullPotAboard();
            var other = SaveMigration.NewGame();
            other.OwnedBoats = new List<string> { Dory };
            other.ActiveHullId = Dory;
            SaveData mine = _save;
            GameServices.Save = new FakeSaveService(other);
            deck.KeepInSave();
            Assert.IsEmpty(other.DeckPots);
            deck.GetComponent<TrapHaulController>().OnGameLoaded(new GameLoaded());
            Assert.IsFalse(deck.HasPotAboard);
            Assert.AreEqual(0, hold.UsedUnits, "nor her catch");
            Assert.IsEmpty(other.DeckPots);
            Assert.AreEqual(1, mine.DeckPots.Count, "and she is still in her own");
        }

        [Test]
        public void EveryOlderSave_HasNoPotOnDeck_AndBrokenRowsAreDropped()
        {
            for (int version = 0; version < 36; version++)
            {
                SaveData old = SaveSerialization.FromJson("{\"SchemaVersion\":" + version + ",\"ActiveHullId\":\"" + Dory + "\"}");
                Assert.IsNotNull(old.DeckPots, "from " + version);
                Assert.IsEmpty(old.DeckPots, "from " + version);
            }
            SaveData save = SaveMigration.NewGame();
            save.OwnedBoats = new List<string> { Dory, Punt };
            save.PlacedTraps.Add(new PlacedTrapDto { InstanceId = "set", TrapDefId = _trap.Id });
            DeckPotDto Row(string boat, string id, string trap = "trap.lobster") => new DeckPotDto { BoatId = boat, InstanceId = id, TrapDefId = trap };
            save.DeckPots = new List<DeckPotDto> { null, Row("", "a"), Row(Dory, ""), Row(Dory, "a", ""), Row("boat.not_his", "a"),
                Row(Dory, "set"), Row(Dory, "one"), Row(Dory, "two"), Row(Punt, "three") };
            save.DeckPots[8].Animals = null;
            SaveMigration.Migrate(save);
            Assert.AreEqual(2, save.DeckPots.Count);
            Assert.AreEqual("one", DeckPotRows.Find(save, Dory).InstanceId);
            Assert.IsNotNull(DeckPotRows.Find(save, Punt).Animals);
        }
    }
}
