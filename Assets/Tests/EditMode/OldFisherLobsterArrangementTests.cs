using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;
using HiddenHarbours.Fishing;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The old St Peters fisher's lobster arrangement (owner ruling 2026-12-04): no lobster pots in a new game;
    /// once the dory is mended Basil Samson hands over two, once; lobster hauled from them in St Peters water is
    /// kept as HIS catch, under his licence: no counter, buyer or market takes it and it cannot be given; he
    /// takes it back and pays the player a share. Before that, or anywhere else, lobster goes back with the
    /// no-licence line. Nothing new is saved: the dory in RepairedBoats plus his one-time flag.
    /// </summary>
    public class OldFisherLobsterArrangementTests
    {
        private const string ArrangementPath = "Assets/_Project/Data/Resources/Arrangements/BasilLobsterArrangement.asset";
        private const string IslandWeekPath = "Assets/_Project/Data/Resources/IslandWeek.asset";
        private const string LobsterSeasonPath = "Assets/_Project/Data/FishingSeasons/LobsterStPeters.asset";
        private const string Lobster = "fish.lobster";
        private const string RockCrab = "fish.rock_crab";
        private const string GreenCrab = "fish.green_crab";
        private const string Cod = "fish.atlantic_cod";
        private const string LobsterLicence = "license.lobster";
        private const string StPeters = "region.st_peters";
        private const string NineMileCreek = "region.nine_mile_creek";
        private const string Basil = "npc.basil_samson";

        // ---- fakes ---------------------------------------------------------------------------------

        private sealed class Hold : IHold
        {
            private readonly List<CatchItem> _items = new();
            public int Capacity = 20;
            public int CapacityUnits => Capacity;
            public int UsedUnits => _items.Count;
            public IReadOnlyList<CatchItem> Items => _items;
            public bool TryAdd(CatchItem item) { if (_items.Count >= Capacity) return false; _items.Add(item); return true; }
            public void Clear() => _items.Clear();
            public int Count(string id) => _items.Count(i => i.SpeciesId == id);
        }

        private sealed class Licences : ILicenseService
        {
            private readonly HashSet<string> _held = new();
            public bool IsLicensed(string licenseId) => string.IsNullOrEmpty(licenseId) || _held.Contains(licenseId);
            public void Grant(string licenseId) { if (!string.IsNullOrEmpty(licenseId)) _held.Add(licenseId); }
            public int Count => _held.Count;
        }

        private sealed class Purse : IWallet
        {
            public int Money { get; private set; }
            public void Add(int amount) => Money += amount;
            public bool TrySpend(int amount) { if (amount < 0 || amount > Money) return false; Money -= amount; return true; }
        }

        /// <summary>A save whose flags live in the blob, as the real one's do.</summary>
        private sealed class FlagSave : ISaveService
        {
            public FlagSave(SaveData data) { Current = data; }
            public SaveData Current { get; }
            public int Writes;
            public bool GetFlag(string key) => Current.OnboardingFlags.Any(f => f.Key == key && f.Value);
            public void SetFlag(string key, bool value)
            {
                Current.OnboardingFlags.RemoveAll(f => f.Key == key);
                Current.OnboardingFlags.Add(new SaveFlag(key, value));
                Writes++;
            }
            public void Save() => Writes++;
        }

        private sealed class Env : IEnvironmentService
        {
            public int WorldSeed => 4242;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => default;
            public float TideHeightAt(double totalSeconds) => 2f;
            public float WaterLevelAt(double totalSeconds) => 2f;
        }

        private sealed class Clock : IGameClock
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
        }

        // ---- fixture -------------------------------------------------------------------------------

        private readonly List<Object> _spawned = new();
        private readonly List<UnlicensedCatchReleased> _unlicensed = new();
        private readonly List<InnerVoiceCue> _cues = new();
        private int _catchSold;
        private UnderLicenceArrangementDef _basil;

        private void OnUnlicensed(UnlicensedCatchReleased e) => _unlicensed.Add(e);
        private void OnCue(InnerVoiceCue e) => _cues.Add(e);
        private void OnSold(CatchSold e) => _catchSold++;

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            FishSpeciesRegistry.Reset();
            UnlicensedCatch.ResetCatalog();
            UnderLicenceHandOver.Uninstall();
            _unlicensed.Clear(); _cues.Clear(); _catchSold = 0;
            EventBus.Subscribe<UnlicensedCatchReleased>(OnUnlicensed);
            EventBus.Subscribe<InnerVoiceCue>(OnCue);
            EventBus.Subscribe<CatchSold>(OnSold);
            _basil = AssetDatabase.LoadAssetAtPath<UnderLicenceArrangementDef>(ArrangementPath);
            Assert.IsNotNull(_basil, "the shipped arrangement");
            UnderLicence.Source = () => new[] { _basil };
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<UnlicensedCatchReleased>(OnUnlicensed);
            EventBus.Unsubscribe<InnerVoiceCue>(OnCue);
            EventBus.Unsubscribe<CatchSold>(OnSold);
            UnderLicenceHandOver.Uninstall();
            UnderLicence.Source = null;
            UnlicensedCatch.ResetCatalog();
            FishSpeciesRegistry.Reset();
            GameServices.Reset();
            foreach (var o in _spawned) if (o != null) Object.DestroyImmediate(o);
            _spawned.Clear();
        }

        private static SaveData NewGame() => SaveMigration.NewGame();

        private static SaveData Mended()
        {
            SaveData s = NewGame();
            s.OwnedBoats.Add("boat.dory");
            s.RepairedBoats.Add("boat.dory");
            return s;
        }

        private SaveData Standing()
        {
            SaveData s = Mended();
            s.OnboardingFlags.Add(new SaveFlag(_basil.PotsGivenFlag, true));
            return s;
        }

        private static CatchItem Animal(string id, int baseValue = 28)
            => new CatchItem(id, id, FishCategory.Shellfish, 1f, baseValue, 0.2f);

        private static IReadOnlyList<LicenseDef> Shipped() => CatalogSource.Licenses();

        // ---- 1. who and what: the data ---------------------------------------------------------------

        [Test]
        public void TheArrangement_IsBasilSamsons_LobsterLicence_InStPetersWater_OpenedByTheMendedDory()
        {
            Assert.IsNull(_basil.ValidationError(), _basil.ValidationError());
            Assert.AreEqual("arrangement.basil_lobster", _basil.Id);
            Assert.AreEqual(Basil, _basil.HolderNpcId);
            Assert.AreEqual(LobsterLicence, _basil.LicenceId);
            CollectionAssert.AreEqual(new[] { Lobster }, _basil.SpeciesIds, "lobster only: rock crab waits for Nine Mile Creek");
            Assert.AreEqual(StPeters, _basil.RegionId);

            var week = AssetDatabase.LoadAssetAtPath<IslandWeekRulesDef>(IslandWeekPath);
            Assert.AreEqual(week.DoryId, _basil.MendedBoatId, "the dory whose mending the first week already records");
            var season = AssetDatabase.LoadAssetAtPath<FishingSeasonDef>(LobsterSeasonPath);
            Assert.AreEqual(season.RegionId, _basil.RegionId, "the same water the St Peters lobster season names");

            var npc = AssetDatabase.FindAssets("t:NpcDef", new[] { "Assets/_Project/Data" })
                .Select(g => AssetDatabase.LoadAssetAtPath<NpcDef>(AssetDatabase.GUIDToAssetPath(g)))
                .SingleOrDefault(n => n != null && n.Id == Basil);
            Assert.IsNotNull(npc, "an existing person, not a new one");

            CollectionAssert.AreEqual(new[] { "trap.lobster" }, _basil.Pots.Select(p => p.TrapDefId).ToArray());
            Assert.AreEqual(2, _basil.Pots[0].Count, "the two pots the starter kit used to hand out");
            var trapIds = AssetDatabase.FindAssets("t:TrapDef", new[] { "Assets/_Project/Data" })
                .Select(g => AssetDatabase.LoadAssetAtPath<TrapDef>(AssetDatabase.GUIDToAssetPath(g)).Id).ToList();
            CollectionAssert.Contains(trapIds, "trap.lobster");
            Assert.AreEqual(0.6f, _basil.PlayerShareOfPrice, 1e-6f, "placeholder: the proposal's 40% to the holder");
        }

        [Test]
        public void TheArrangementsLicence_IsLimitedClass_AndGatesItsSpecies()
        {
            LicenseDef licence = Shipped().Single(l => l.Id == _basil.LicenceId);
            Assert.IsFalse(licence.SoldOverCounter, "no counter sells it");
            foreach (string species in _basil.SpeciesIds)
                Assert.AreEqual(_basil.LicenceId, CatchLicensePolicy.RequiredLicenseFor(species, Shipped()), species);
        }

        [Test]
        public void TheShippedArrangements_LoadFromResources_AndAreUnique()
        {
            UnderLicence.Source = null;
            var all = UnderLicence.All();
            Assert.AreEqual(1, all.Count, "one arrangement ships: St Peters has one retired licence holder");
            Assert.AreSame(_basil, all[0]);
            Assert.AreNotEqual(_basil.PotsOptionId, _basil.HandOverOptionId);
        }

        [Test]
        public void ANewGame_HandsOutNoLobsterPot_AndKeepsTheCrabPot()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
            var kit = config.StarterPotKit.Where(e => e.Count > 0).ToList();
            Assert.IsFalse(kit.Any(e => e.TrapDefId == "trap.lobster"), "lobster pots come from Basil, not the kit");
            Assert.AreEqual(1, kit.Single(e => e.TrapDefId == "trap.crab").Count, "the crab pot stays");
            Assert.IsFalse(new GameConfig().StarterPotKit.Any(e => e.TrapDefId == "trap.lobster"),
                           "and the code default agrees with the asset");

            SaveData save = NewGame();
            StartingPots.Grant(save, config.StarterPotKit);
            Assert.AreEqual(0, PotLocker.OwnedCount(save, "trap.lobster"));
            Assert.AreEqual(1, PotLocker.OwnedCount(save, "trap.crab"));
        }

        // ---- 2. when it stands (derived, never saved) -------------------------------------------------

        [Test]
        public void ItStands_OnlyWithTheDoryMended_AndThePotsReceived()
        {
            Assert.IsFalse(UnderLicence.PotsDue(_basil, NewGame()), "nothing before the dory is mended");
            Assert.IsFalse(UnderLicence.Stands(_basil, NewGame()));

            Assert.IsTrue(UnderLicence.PotsDue(_basil, Mended()), "the mended dory opens the offer");
            Assert.IsFalse(UnderLicence.Stands(_basil, Mended()), "but it stands only once he hands the pots over");

            SaveData flagOnly = NewGame();
            flagOnly.OnboardingFlags.Add(new SaveFlag(_basil.PotsGivenFlag, true));
            Assert.IsFalse(UnderLicence.Stands(_basil, flagOnly), "a flag without the mended dory is not enough");

            Assert.IsTrue(UnderLicence.Stands(_basil, Standing()));
            Assert.IsFalse(UnderLicence.PotsDue(_basil, Standing()), "the pots are given once");
            Assert.IsFalse(UnderLicence.Stands(_basil, null));
        }

        [Test]
        public void ItSurvivesASaveRoundTrip_WithNoNewField()
        {
            SaveData back = SaveSerialization.FromJson(SaveSerialization.ToJson(Standing()));
            Assert.IsTrue(UnderLicence.Stands(_basil, back), "RepairedBoats and the flag list already persist");
        }

        // ---- 3. the pots, once -----------------------------------------------------------------------

        [Test]
        public void HeHandsOverThePots_Once_OnlyAfterTheDoryIsMended_AndOnlyOnTheHost()
        {
            var early = new FlagSave(NewGame());
            Assert.AreEqual(0, UnderLicence.GivePots(_basil, early, host: true), "not before the dory is mended");
            Assert.AreEqual(0, PotLocker.OwnedCount(early.Current, "trap.lobster"));

            var save = new FlagSave(Mended());
            Assert.AreEqual(0, UnderLicence.GivePots(_basil, save, host: false), "a guest's machine does not grant");
            Assert.AreEqual(1, UnderLicence.GivePots(_basil, save, host: true));
            Assert.AreEqual(2, PotLocker.OwnedCount(save.Current, "trap.lobster"));
            Assert.IsTrue(save.GetFlag(_basil.PotsGivenFlag), "the one-time flag, which persists the save");
            Assert.IsTrue(UnderLicence.Stands(_basil, save.Current));

            Assert.AreEqual(0, UnderLicence.GivePots(_basil, save, host: true), "never twice");
            Assert.AreEqual(2, PotLocker.OwnedCount(save.Current, "trap.lobster"));
        }

        // ---- 4/5. the haul ----------------------------------------------------------------------------

        private bool Released(string species, string region, SaveData save, ILicenseService wallet)
            => UnlicensedCatch.MustRelease(species, region, null, Shipped(), wallet, save, new[] { _basil });

        [Test]
        public void Lobster_GoesBack_BeforeTheArrangement()
        {
            Assert.IsTrue(Released(Lobster, StPeters, NewGame(), new Licences()), "a new game");
            Assert.IsTrue(Released(Lobster, StPeters, Mended(), new Licences()), "dory mended, pots not yet taken");
            Assert.IsTrue(UnlicensedCatch.MustRelease(Lobster, null, Shipped(), null), "and with no wallet at all");
        }

        [Test]
        public void Lobster_IsKept_InStPetersWater_WhileTheArrangementStands()
            => Assert.IsFalse(Released(Lobster, StPeters, Standing(), new Licences()));

        [Test]
        public void Lobster_GoesBack_OutsideStPetersWater_EvenUnderTheArrangement()
        {
            Assert.IsTrue(Released(Lobster, NineMileCreek, Standing(), new Licences()));
            Assert.IsTrue(Released(Lobster, null, Standing(), new Licences()), "an unknown water is not his");
        }

        [Test]
        public void RockCrab_IsGated_AndGoesBack_AtStPeters_EvenUnderTheArrangement_GreenCrabIsKept()
        {
            Assert.AreEqual("license.rock_crab", CatchLicensePolicy.RequiredLicenseFor(RockCrab, Shipped()));
            Assert.IsTrue(Released(RockCrab, StPeters, Standing(), new Licences()), "rock crab comes later, at Nine Mile Creek");
            Assert.IsFalse(Released(GreenCrab, StPeters, NewGame(), new Licences()), "green crab stays free");
        }

        [Test]
        public void HisOwnLobsterLicence_LaterKeepsLobsterAnywhere()
        {
            var wallet = new Licences();
            wallet.Grant(LobsterLicence);
            Assert.IsFalse(Released(Lobster, NineMileCreek, NewGame(), wallet), "license.lobster stays a real licence");
            Assert.IsNull(UnderLicence.HolderOf(Lobster, wallet), "and the lobster is then his own");
        }

        private FishSpeciesDef LobsterSpecies()
        {
            var f = ScriptableObject.CreateInstance<FishSpeciesDef>();
            f.Id = Lobster; f.DisplayName = "American Lobster"; f.Category = FishCategory.Shellfish;
            f.RegionIds = new[] { StPeters, NineMileCreek };
            f.AllowedGear = Gear.Trap; f.Seasons = SeasonMask.AllYear;
            f.MinTide = -10f; f.MaxTide = 10f; f.StartHour = 0f; f.EndHour = 24f;
            f.MinWeightKg = 0.5f; f.MaxWeightKg = 1.5f; f.BaseValue = 28; f.SupplyElasticity = 0.2f;
            f.SpawnWeight = 1f; f.Giftable = true;
            _spawned.Add(f);
            return f;
        }

        private PlacedTrap SoakedLobsterPot(string region)
        {
            const double placeTime = 5000.0;
            FishSpeciesRegistry.Register(LobsterSpecies());
            var t = ScriptableObject.CreateInstance<TrapDef>();
            t.Id = "trap.lobster"; t.DisplayName = "Lobster Pot";
            t.AllowedCatchFishIds = new[] { Lobster };
            t.SoakHours = 12f; t.CapacityUnits = 4; t.HoursToFullPot = 36f;
            t.MinSoakDepthMeters = 3f; t.MaxSoakDepthMeters = 40f;
            _spawned.Add(t);
            var clock = new Clock { Seconds = placeTime };
            GameServices.Clock = clock;
            GameServices.Environment = new Env();
            var go = new GameObject("PlacedTrap");
            _spawned.Add(go);
            var trap = go.AddComponent<PlacedTrap>();
            trap.Configure(t, null, "trap.lobster#1", region, placeTime, 4242);
            clock.Seconds = placeTime + 36.0 * 75.0 * 4.0;
            return trap;
        }

        private void LiveGame(SaveData save, ILicenseService wallet)
        {
            GameServices.Save = new FlagSave(save);
            GameServices.Licenses = wallet;
            UnlicensedCatch.UseCatalog(Shipped());
        }

        [Test]
        public void TheTrapHaul_KeepsHisLobster_InStPeters_AndSaysNothing()
        {
            LiveGame(Standing(), new Licences());
            PlacedTrap trap = SoakedLobsterPot(StPeters);
            var hold = new Hold();
            Assert.IsTrue(trap.TryHaul(hold, new CatchContext(StPeters, 2f, 12f, Season.HighSummer, Gear.Trap)));
            Assert.Greater(hold.Count(Lobster), 0, "kept, as his catch");
            Assert.AreEqual(0, _unlicensed.Count);
            Assert.AreEqual(0, _cues.Count, "no no-licence line");
        }

        [Test]
        public void TheTrapHaul_LetsLobsterGo_AtNineMileCreek_WithTheLine()
        {
            LiveGame(Standing(), new Licences());
            PlacedTrap trap = SoakedLobsterPot(NineMileCreek);
            var hold = new Hold();
            Assert.IsTrue(trap.TryHaul(hold, new CatchContext(NineMileCreek, 2f, 12f, Season.HighSummer, Gear.Trap)));
            Assert.AreEqual(0, hold.UsedUnits);
            Assert.Greater(_unlicensed.Count, 0);
            Assert.AreEqual(LobsterLicence, _unlicensed[0].RequiredLicenceId);
            Assert.AreEqual(1, _cues.Count, "his one line for the haul");
        }

        [Test]
        public void TheTrapHaul_LetsLobsterGo_BeforeThePotsAreHis()
        {
            LiveGame(Mended(), new Licences());
            PlacedTrap trap = SoakedLobsterPot(StPeters);
            var hold = new Hold();
            Assert.IsTrue(trap.TryHaul(hold, new CatchContext(StPeters, 2f, 12f, Season.HighSummer, Gear.Trap)));
            Assert.AreEqual(0, hold.UsedUnits);
            Assert.AreEqual(1, _cues.Count);
        }

        [Test]
        public void TheDeckPot_KeepsHisLobster_InStPeters_AndReturnsItElsewhere()
        {
            LiveGame(Standing(), new Licences());
            var items = new[] { Animal(Lobster) };
            var home = new DeckPot(null, null, "pot#home", 0d, 7, items, StPeters, default);
            Assert.IsFalse(home.Animals[0].Unlicensed);
            Assert.IsTrue(home.Animals[0].Keeper);

            var away = new DeckPot(null, null, "pot#away", 0d, 7, items, NineMileCreek, default);
            Assert.IsTrue(away.Animals[0].Unlicensed);
            Assert.AreEqual(DeckAnimalFate.Returned, away.Animals[0].Fate);
        }

        // ---- 4. his catch is not the player's to sell or give ----------------------------------------

        [Test]
        public void NoCounterTakesHisLobster_ButTheRestOfTheCatchStillSells()
        {
            GameServices.Licenses = new Licences();
            var hold = new Hold();
            hold.TryAdd(Animal(Lobster)); hold.TryAdd(Animal(Lobster)); hold.TryAdd(Animal(Cod, 10));
            var purse = new Purse();
            SpoilContext spoil = SpoilContext.Capture();

            Assert.AreEqual(0, SellService.CountSellableOf(hold, Lobster, in spoil));
            Assert.AreEqual(0, SellService.Quote(hold, null, Lobster, 2, in spoil));
            Assert.AreEqual(0, SellService.SellSpecies(hold, purse, null, Lobster, 2, in spoil));
            Assert.AreEqual(2, hold.Count(Lobster), "it stays in the bucket");

            int paid = SellService.SellAll(hold, purse, null, in spoil);
            Assert.Greater(paid, 0, "the cod sells");
            Assert.AreEqual(2, hold.Count(Lobster), "the lobster does not");
            Assert.AreEqual(0, hold.Count(Cod));
            Assert.IsFalse(SellService.MaySell(Animal(Lobster), in spoil));
        }

        [Test]
        public void WithHisOwnLicence_HeSellsLobsterLikeAnyCatch()
        {
            var wallet = new Licences();
            wallet.Grant(LobsterLicence);
            GameServices.Licenses = wallet;
            var hold = new Hold();
            hold.TryAdd(Animal(Lobster));
            Assert.Greater(SellService.SellAll(hold, new Purse(), null, SpoilContext.Capture()), 0);
            Assert.AreEqual(0, hold.UsedUnits);
        }

        [Test]
        public void HisLobster_CannotBeGiven()
        {
            FishSpeciesRegistry.Register(LobsterSpecies());
            var wallet = new Licences();
            GameServices.Licenses = wallet;
            Assert.IsTrue(FishSpeciesRegistry.GiftFacts.TryIsGiftable(Lobster, out bool giftable));
            Assert.IsFalse(giftable, "his catch is not the player's to give");
            Assert.IsFalse(GiftItem.IsGiftable(Animal(Lobster), FishSpeciesRegistry.GiftFacts));

            wallet.Grant(LobsterLicence);
            Assert.IsTrue(FishSpeciesRegistry.GiftFacts.TryIsGiftable(Lobster, out giftable));
            Assert.IsTrue(giftable, "his own lobster, later, may be given");
        }

        [Test]
        public void HisLobster_CannotBeEatenOrCooked_NoShippedFoodOrRecipeTakesLobster()
        {
            // If a food or recipe ever takes lobster, it must ask UnderLicence.IsHoldersCatch first.
            Assert.IsNull(FoodBook.FromResources().FindByItem(Lobster), "no food is a raw lobster");
            RecipeBook recipes = RecipeBook.FromResources();
            CatchItem lobster = Animal(Lobster);
            foreach (string station in new[] { RecipeStations.Prep, RecipeStations.Cooktop, RecipeStations.Microwave })
                Assert.IsFalse(recipes.TryFind(station, in lobster, out _), station + " has no lobster recipe");
        }

        // ---- 4. he takes it back and pays ------------------------------------------------------------

        [Test]
        public void HeTakesOnlyHisLobster_AndPaysTheShareOfTheGoingPrice()
        {
            var hold = new Hold();
            hold.TryAdd(Animal(Lobster)); hold.TryAdd(Animal(GreenCrab, 1)); hold.TryAdd(Animal(Lobster));
            var purse = new Purse();
            int paid = UnderLicenceHandOver.Settle(_basil, hold, purse, new Licences(), SpoilContext.Capture(), out int units);

            int each = Mathf.Max(1, Mathf.RoundToInt(28 * _basil.PlayerShareOfPrice));
            Assert.AreEqual(2, units);
            Assert.AreEqual(2 * each, paid, "60% of 28 is 17 a lobster");
            Assert.AreEqual(17, each);
            Assert.AreEqual(paid, purse.Money);
            Assert.AreEqual(1, hold.UsedUnits);
            Assert.AreEqual(GreenCrab, hold.Items[0].SpeciesId, "the player's own catch stays with him");
            Assert.AreEqual(0, _catchSold, "a hand-over is not a sale: no shellfish-sold fact, no market");
        }

        [Test]
        public void NothingOfHis_PaysNothing_AndChangesNothing()
        {
            var hold = new Hold();
            hold.TryAdd(Animal(GreenCrab, 1));
            var purse = new Purse();
            Assert.AreEqual(0, UnderLicenceHandOver.Settle(_basil, hold, purse, new Licences(), SpoilContext.Capture(), out int units));
            Assert.AreEqual(0, units);
            Assert.AreEqual(0, purse.Money);
            Assert.AreEqual(1, hold.UsedUnits);
            Assert.AreEqual(0, UnderLicenceHandOver.Settle(_basil, null, purse, new Licences(), SpoilContext.Capture(), out _));
        }

        [Test]
        public void ALobsterHeLicensedHimself_IsNotTakenByBasil()
        {
            var wallet = new Licences();
            wallet.Grant(LobsterLicence);
            var hold = new Hold();
            hold.TryAdd(Animal(Lobster));
            Assert.AreEqual(0, UnderLicenceHandOver.Settle(_basil, hold, new Purse(), wallet, SpoilContext.Capture(), out _));
            Assert.AreEqual(1, hold.UsedUnits);
        }

        // ---- the conversation rows -------------------------------------------------------------------

        private static List<DialogueOption> Rows(string npcId, ISaveService save, IHold carried, UnderLicenceArrangementDef def)
            => UnderLicenceTalk.WithRows(npcId, null, save, () => carried, () => true, new[] { def });

        [Test]
        public void BasilsTalk_GainsNothing_BeforeTheDoryIsMended_AndNobodyElseEver()
        {
            Assert.IsNull(Rows(Basil, new FlagSave(NewGame()), null, _basil));
            Assert.IsNull(Rows("npc.monique_landry", new FlagSave(Standing()), null, _basil));
            Assert.IsNull(Rows("npc.aunt_ginny", new FlagSave(Mended()), null, _basil));
        }

        [Test]
        public void BasilsTalk_OffersThePots_ThenTheHandOver()
        {
            var save = new FlagSave(Mended());
            List<DialogueOption> rows = Rows(Basil, save, null, _basil);
            Assert.AreEqual(2, rows.Count);
            Assert.AreEqual(_basil.PotsOptionId, rows[0].Id);
            Assert.AreEqual(DialogueOption.CloseId, rows[1].Id, "the close row stays last");

            string[] said = rows[0].ReplyAtPick();
            CollectionAssert.AreEqual(_basil.PotsGivenLines, said);
            Assert.AreEqual(2, PotLocker.OwnedCount(save.Current, "trap.lobster"));

            rows = Rows(Basil, save, null, _basil);
            Assert.AreEqual(_basil.HandOverOptionId, rows[0].Id, "the pots row is gone; the hand-over row is there");
            Assert.AreEqual(2, rows.Count);
        }

        [Test]
        public void TheHandOverRow_PaysThroughTheEconomy_AndFillsHisWords()
        {
            var purse = new Purse();
            GameServices.Wallet = purse;
            GameServices.Licenses = new Licences();
            UnderLicenceHandOver.Install();
            var bucket = new Hold();
            bucket.TryAdd(Animal(Lobster)); bucket.TryAdd(Animal(Lobster)); bucket.TryAdd(Animal(Lobster));

            List<DialogueOption> rows = Rows(Basil, new FlagSave(Standing()), bucket, _basil);
            string[] said = rows[0].ReplyAtPick();

            Assert.AreEqual(51, purse.Money, "three lobsters at 17");
            Assert.AreEqual(0, bucket.UsedUnits);
            Assert.AreEqual(_basil.PaidLines.Length, said.Length);
            StringAssert.Contains("51", said[0]);
            StringAssert.Contains("3", said[0]);
            StringAssert.DoesNotContain(UnderLicenceArrangementDef.PayoutToken, said[0]);

            said = rows[0].ReplyAtPick();
            CollectionAssert.AreEqual(_basil.NothingToHandLines, said, "an empty bucket gets his other line");
            Assert.AreEqual(51, purse.Money);
        }

        // ---- the whole loop ---------------------------------------------------------------------------

        [Test]
        public void TheLoop_MendTheDory_TakeThePots_Haul_CannotSell_HandToBasil_Paid()
        {
            SaveData data = NewGame();
            var save = new FlagSave(data);
            var wallet = new Licences();
            var purse = new Purse();
            GameServices.Wallet = purse;
            LiveGame(data, wallet);
            GameServices.Save = save;
            UnderLicenceHandOver.Install();

            data.OwnedBoats.Add("boat.dory");
            data.RepairedBoats.Add("boat.dory");                       // the dory is mended
            Rows(Basil, save, null, _basil)[0].ReplyAtPick();          // he hands over the pots
            Assert.AreEqual(2, PotLocker.OwnedCount(data, "trap.lobster"));

            PlacedTrap trap = SoakedLobsterPot(StPeters);              // set and soaked in island water
            var bucket = new Hold();
            Assert.IsTrue(trap.TryHaul(bucket, new CatchContext(StPeters, 2f, 12f, Season.HighSummer, Gear.Trap)));
            int hauled = bucket.Count(Lobster);
            Assert.Greater(hauled, 0, "the lobster is kept");

            Assert.AreEqual(0, SellService.SellAll(bucket, purse, null, SpoilContext.Capture()), "no counter takes it");
            Assert.AreEqual(hauled, bucket.Count(Lobster));

            Rows(Basil, save, bucket, _basil)[0].ReplyAtPick();        // hand it to him
            Assert.AreEqual(0, bucket.Count(Lobster));
            Assert.Greater(purse.Money, 0, "and he pays");
            Assert.AreEqual(1, save.Current.OnboardingFlags.Count(f => f.Key == _basil.PotsGivenFlag),
                            "the only thing written is his one-time flag");
        }
    }
}
