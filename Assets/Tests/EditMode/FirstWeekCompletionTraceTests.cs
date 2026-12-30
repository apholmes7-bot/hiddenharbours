using System;
using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;
using HiddenHarbours.Environment;
using HiddenHarbours.Fishing;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Ordered DATA reachability, not a played week. Each checkpoint starts with an in-memory new game;
    /// downstream checkpoints exercise their declared prerequisites independently of earlier missing
    /// content. The complete audit stops at the first failed checkpoint. See the companion design page
    /// for runtime wiring, physical-play limits, existing tests reused and the exact missing steps.
    /// </summary>
    public class FirstWeekCompletionTraceTests
    {
        const string Root = "Assets/_Project/Data/";
        const string Island = "region.st_peters";
        const string Seller = "seller.leblancs";
        const string MissingWords = "FW-01: GinnyOpening still directs the first week to the closed mainland; island opening copy is missing.";
        const string MissingNotes = "FW-02: onboarding still asks for mainland purchases and paid repair; TheLetter still promises an inherited dory.";
        const string MissingRod = "FW-03: gear.rod has a counter listing but no sold-at-shelf line or slot in the island store.";
        const string MissingCarry = "FW-04: ShoppingBagMendingCarry counts put-away supplies at the slip without a carried bag.";

        public enum Step
        {
            NewGame, MeetGinny, IslandOpeningWords, LetterAndOnboardingWords,
            ShellfishLicence, DigClams, ShellfishSaleFact, CodLicence, FirstRodFromShelf, FirstBaitFromShelf,
            BuyBrokenDory, FindSuppliesByClues, GivenOakum, GivenPaint, GivenPlankAndNails,
            CarrySuppliesToSlip, MendThreeJobs, LaunchDory, SealPhotoRequest, FishFromDory, EveningWord
        }

        static string Missing(Step step)
        {
            switch (step)
            {
                case Step.IslandOpeningWords: return MissingWords;
                case Step.LetterAndOnboardingWords: return MissingNotes;
                case Step.FirstRodFromShelf: return MissingRod;
                case Step.CarrySuppliesToSlip: return MissingCarry;
                default: return null;
            }
        }

        public static IEnumerable<TestCaseData> Checkpoints()
        {
            foreach (Step step in Enum.GetValues(typeof(Step)))
            {
                var row = new TestCaseData(step).SetName("FirstWeekData_" + ((int)step).ToString("D2") + "_" + step);
                string missing = Missing(step);
                if (missing != null) row.Ignore(missing);
                yield return row;
            }
        }

        [TestCaseSource(nameof(Checkpoints))]
        public void CheckpointHasItsDataAndCompletionSource(Step step) => Check(step);

        [Test, Ignore(MissingWords + " " + MissingNotes + " " + MissingRod + " " + MissingCarry)]
        public void CompletePromisedWeek_ReportsFirstUnreachableStep()
        {
            foreach (Step step in Enum.GetValues(typeof(Step))) Check(step);
        }

        void Check(Step step)
        {
            // Reset the local scenario at every checkpoint. No missing step is silently manufactured.
            _save = NewGame();
            _hands = new BagHands(_save);
            GameServices.Save = _save;
            try { Visit(step); }
            catch (Exception ex)
            { Assert.Fail("First unreachable step: " + step + "\n" + ex.Message); }
        }

        MemorySave _save;
        BagHands _hands;

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            ShoppingBagContents.Clear();
            SupplyRunTalk.RunsSource = null;
            SupplyRunTalk.BagLookup = null;
            PhotoRequestTalk.RequestsSource = null;
            SlipDoryStory.IsHost = null;
            IslandWeekStart.IsHost = null;
            StoryGates.Load(null);
        }

        [TearDown]
        public void TearDown()
        {
            StoryGates.Load(null);
            DemoBuild.Override = null;
            DemoWeek.IsHost = null;
            SupplyRunTalk.RunsSource = null;
            SupplyRunTalk.BagLookup = null;
            PhotoRequestTalk.RequestsSource = null;
            SlipDoryStory.IsHost = null;
            IslandWeekStart.IsHost = null;
            ShoppingBagContents.Clear();
            GameServices.Reset();
        }

        static T Load<T>(string relative) where T : UnityEngine.Object
        {
            var value = AssetDatabase.LoadAssetAtPath<T>(Root + relative);
            Assert.That(value, Is.Not.Null, Root + relative);
            return value;
        }

        static IEnumerable<T> All<T>() where T : UnityEngine.Object
            => AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { Root.TrimEnd('/') })
                .OrderBy(g => g, StringComparer.Ordinal)
                .Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g)));

        static IslandWeekRulesDef Rules() => Load<IslandWeekRulesDef>("Resources/IslandWeek.asset");
        static SupplyRunDef Run() => Load<SupplyRunDef>("Resources/NpcSupplies/SupplyRunStPetersDory.asset");
        static DoryMendingDef Mending() => Load<DoryMendingDef>("Resources/DoryMending/StPetersDory.asset");
        static StoryGateDef Gate() => Load<StoryGateDef>("Resources/StoryGates/StPetersWeather.asset");

        static MemorySave NewGame()
        {
            var save = new MemorySave();
            // The same two initialisers called by ShellFlow.StartNewGame. No SaveService or disk I/O.
            SlipDoryStory.BeginForNewGame(save);
            IslandWeekStart.BeginForNewGame(save);
            return save;
        }

        static NpcDef Islander(string id)
        {
            var npc = All<NpcDef>().Single(n => n.Id == id);
            Assert.That(npc.Dialogue, Is.Not.Null, id + " has no dialogue");
            var routine = All<RoutineDef>().Single(r => r.Npc == npc);
            Assert.That(routine.Entries.Any(e => routine.RegionOf(e) == Island && e.Interruptible), Is.True,
                id + " has no interruptible island appointment (not a navmesh proof)");
            return npc;
        }

        void Visit(Step step)
        {
            switch (step)
            {
                case Step.NewGame:
                    Assert.That(_save.GetFlag(IslandWeekStart.FirstWeekKey), Is.True);
                    Assert.That(SlipDoryStory.WithholdsPlayersBoat(_save), Is.True);
                    Assert.That(_save.Current.OwnedBoats, Is.Empty);
                    Assert.That(_save.Current.RepairedBoats, Is.Empty);
                    Assert.That(new IslandWeekProgress(Rules()).Read(_save.Current, 0).Held, Is.EqualTo(IslandWeekFact.None));
                    break;
                case Step.MeetGinny:
                    var ginny = Islander(Gate().NpcId);
                    Assert.That(ginny.Dialogue.FirstLines, Is.Not.Empty);
                    Assert.That(OnboardingProgress.StepFor(OnboardingProgress.Read(_save.Current, new OnboardingFlags(_save))),
                        Is.EqualTo(OnboardingStep.TalkGinny));
                    break;
                case Step.IslandOpeningWords:
                    var opening = Islander(Gate().NpcId).Dialogue;
                    AssertIslandDirections(opening.FirstLines.Concat(opening.RepeatLines), AssetDatabase.GetAssetPath(opening));
                    break;
                case Step.LetterAndOnboardingWords:
                    AssertIslandDirections(new[] { WorldStrings.OnboardBuyLicence, WorldStrings.OnboardBuyDory,
                        WorldStrings.OnboardRepairDory, WorldStrings.OnboardSailHome }, "WorldStrings onboarding");
                    var letter = Load<QuestDef>("Resources/Quests/TheLetter.asset");
                    Assert.That(letter.Title.ToLowerInvariant(), Does.Not.Contain("dory he left"), "the boat is bought, not inherited");
                    break;
                case Step.ShellfishLicence:
                    var clam = Licence("Resources/Catalog/Licenses/ClamLicense.asset");
                    var config = Load<GameConfig>("Config/GameConfig.asset");
                    Assert.That(config.FrontedLicenceFee, Is.GreaterThanOrEqualTo(clam.Price));
                    Assert.That(clam.PermittedSpeciesIds, Does.Contain("fish.soft_shell_clam"));
                    break;
                case Step.DigClams:
                    var shellfish = Load<FishSpeciesDef>("Fish/SoftShellClam.asset");
                    Assert.That(shellfish.RegionAllowed(Island), Is.True);
                    Assert.That(shellfish.Category, Is.EqualTo(FishCategory.Shellfish));
                    Assert.That((int)shellfish.AllowedGear, Is.Not.Zero);
                    Assert.That(shellfish.BaseValue, Is.GreaterThan(0));
                    foreach (string id in new[] { "gear.shovel", "gear.bucket" })
                        Assert.That(All<GearOffer>().Count(g => g.Id == id), Is.EqualTo(1), id);
                    break;
                case Step.ShellfishSaleFact:
                    var recorder = new IslandWeekFactRecorder(Rules());
                    recorder.RecordSale(_save, new CatchSold(0, 0));
                    Assert.That(_save.GetFlag(IslandWeekFactRecorder.ShellfishSoldKey), Is.False);
                    recorder.RecordSale(_save, new CatchSold(1, 1, default, 1));
                    Assert.That(new IslandWeekProgress(Rules()).Read(_save.Current, 0).Held, Is.EqualTo(IslandWeekFact.ShellfishSold));
                    break;
                case Step.CodLicence:
                    var cod = Licence("Resources/Catalog/Licenses/CodLicense.asset");
                    Assert.That(cod.Id, Is.EqualTo(Rules().LicenceId));
                    Assert.That(cod.PermittedSpeciesIds, Does.Contain("fish.atlantic_cod"));
                    break;
                case Step.FirstRodFromShelf: ShelfListing(OnboardingProgress.RodGearId); break;
                case Step.FirstBaitFromShelf: ShelfListing("bait.capelin"); break;
                case Step.BuyBrokenDory: BuyDory(); break;
                case Step.FindSuppliesByClues: FindSupplies(); break;
                case Step.GivenOakum: Give("supply.oakum"); break;
                case Step.GivenPaint: Give("supply.linseed_paint"); break;
                case Step.GivenPlankAndNails: Give("supply.patch_plank"); break;
                case Step.CarrySuppliesToSlip:
                    FindSupplies();
                    GiveAll();
                    Assert.That(ShoppingBagContents.Release(_save.Current), Is.EqualTo(Run().Gifts.Sum(g => g.ItemIds.Length)));
                    _hands.Holding = false; // put away at home; player now at the slip, empty-handed
                    var carry = new ShoppingBagMendingCarry(_save, _hands);
                    foreach (var material in Mending().Jobs.SelectMany(j => j.Materials))
                        Assert.That(carry.Count(material.ItemId), Is.Zero, material.ItemId + " still at home cannot reach the slip");
                    break;
                case Step.MendThreeJobs: Mend(); break;
                case Step.LaunchDory:
                    Mend();
                    Assert.That(SlipDoryStory.TryLaunch(_save, Mending().BoatId, true), Is.EqualTo(SlipDoryLaunchResult.Launched));
                    Assert.That(SlipDoryStory.WithholdsPlayersBoat(_save), Is.False);
                    Assert.That(SlipDoryStory.TryLaunch(_save, Mending().BoatId, true), Is.EqualTo(SlipDoryLaunchResult.NotOnTheSlip));
                    break;
                case Step.SealPhotoRequest: PhotoRequest(); break;
                case Step.FishFromDory:
                    var fish = All<FishSpeciesDef>().Single(f => f.Id == "fish.atlantic_cod");
                    Assert.That(fish.RegionAllowed(Island), Is.True);
                    Assert.That(Rules().FinfishCategories, Does.Contain(fish.Category));
                    var catchRecorder = new IslandWeekFactRecorder(Rules());
                    var item = new CatchItem(fish.Id, fish.DisplayName, fish.Category, 1f, 1, 0f);
                    catchRecorder.RecordKeptCatch(_save, new FreshCatchKept(item, "", true));
                    Assert.That(_save.GetFlag(IslandWeekFactRecorder.FishFromDoryKey), Is.False, "shore catch is insufficient");
                    catchRecorder.RecordKeptCatch(_save, new FreshCatchKept(item, Rules().DoryId, true));
                    Assert.That(_save.GetFlag(IslandWeekFactRecorder.FishFromDoryKey), Is.True);
                    break;
                case Step.EveningWord: EveningWord(); break;
                default: throw new ArgumentOutOfRangeException(nameof(step));
            }
        }

        static void AssertIslandDirections(IEnumerable<string> lines, string source)
        {
            // Reuse the existing outside-place scanner without its known-copy exceptions.
            var outside = All<RegionDef>().Where(r => r.Id != Island)
                .Select(r => new FirstWeekTextGuard.Place(r.Id, r.DisplayName));
            var fields = lines.Select((line, i) => new FirstWeekTextGuard.TextField(source, "direction[" + i + "]", line));
            var mentions = new FirstWeekTextGuard(outside).Scan(fields);
            Assert.That(mentions, Is.Empty, string.Join("\n", mentions.Select(m => m.ToString())));
        }

        static LicenseDef Licence(string path)
        {
            var licence = Load<LicenseDef>(path);
            Assert.That(licence.Catalog.Listed && licence.Catalog.IsStockedBy(Seller), Is.True, path + " is not sold on the island");
            return licence;
        }

        static void ShelfListing(string id)
        {
            var shelves = Load<IslandStoreShelvesDef>("Resources/IslandSupply/Shelves/StPetersStoreShelves.asset");
            var slots = Load<ShopShelfSlotsDef>("Resources/ShopShelfSlots/StPetersGeneralShelfSlots.asset");
            var lines = shelves.Lines.Where(l => l.SoldAtShelf && l.CounterListingIds.Contains(id)).ToArray();
            Assert.That(lines.Length, Is.EqualTo(1), id + " needs one sold-at-shelf line");
            Assert.That(slots.Slots.Count(s => s.ListingId == id && s.LineId == lines[0].Id), Is.EqualTo(1), id + " needs one buying slot");
            Assert.That(shelves.SellerId, Is.EqualTo(Seller));
        }

        void BuyDory()
        {
            var sale = Load<SlipBoatSaleDef>("Regions/StPetersVillage/slipsale.basils_dory.asset");
            Islander(sale.SellerNpcId);
            Assert.That(sale.RegionId, Is.EqualTo(Island));
            Assert.That(sale.BoatId, Is.EqualTo(Run().BoatId));
            // An affordability precondition, not a claim this purse was earned in a playthrough.
            var purse = new Purse(sale.Price);
            Assert.That(SlipBoatSale.TryBuy(sale, _save, purse), Is.EqualTo(SlipBoatSaleResult.Bought));
            Assert.That(purse.Money, Is.Zero);
            Assert.That(_save.Current.RepairedBoats, Is.Empty);
        }

        void FindSupplies()
        {
            BuyDory();
            var run = Run();
            SupplyRunTalk.WithTellerLines(run.TellerNpcId, null, _save, _save, out string heardFlag);
            Assert.That(heardFlag, Is.EqualTo(run.NamedFlag));
            _save.Set(heardFlag, true); // model hearing Basil's whole conversation
            // Ginny's story-gate hint intercepts her clue rows today. Junior supplies the last paint
            // clue instead. Do not manufacture a Ginny conversation by calling the helper directly.
            foreach (string npc in new[] { "npc.marguerite_leblanc", "npc.junior_poirier", "npc.eileen_doiron",
                                          "npc.rose_macisaac", "npc.junior_poirier" })
            {
                Islander(npc);
                var rows = SupplyRunTalk.WithRows(npc, null, _save, _save, () => _hands);
                Assert.That(rows, Is.Not.Null, npc + " has no clue rows");
                var asks = rows.Where(r => r.Id == run.Topic.OptionId).ToArray();
                Assert.That(asks.Length, Is.EqualTo(1));
                Assert.That(asks[0].ReplyAtPick(), Is.Not.Empty);
            }
            foreach (var ladder in run.Topic.Ladders)
                foreach (var rung in ladder.Rungs) Assert.That(_save.Get(rung.Flag), Is.True, ladder.Id + " / " + rung.Flag);
        }

        void Give(string item)
        {
            FindSupplies();
            var gift = Run().Gifts.Single(g => g.ItemIds.Contains(item));
            GiveGift(gift);
            if (item == "supply.patch_plank")
                Assert.That(gift.ItemIds, Is.EquivalentTo(new[] { "supply.patch_plank", "supply.copper_nails" }));
        }

        void GiveAll()
        {
            Assert.That(Run().Gifts.SelectMany(g => g.ItemIds), Is.EquivalentTo(Mending().Jobs.SelectMany(j => j.Materials).Select(m => m.ItemId)));
            foreach (var gift in Run().Gifts) GiveGift(gift);
        }

        void GiveGift(SupplyGiftDef gift)
        {
            Islander(gift.GiverNpcId);
            var rows = SupplyRunTalk.WithRows(gift.GiverNpcId, null, _save, _save, () => _hands);
            Assert.That(rows, Is.Not.Null);
            Assert.That(rows.Single(r => r.Id == gift.OptionId).ReplyAtPick(), Is.EqualTo(gift.ReplyLines));
            foreach (string id in gift.ItemIds)
            {
                Assert.That(ShoppingBagContents.InBag(_save.Current, id), Is.EqualTo(1), id + " was not carried into the bag");
                var supply = All<SupplyDef>().Single(s => s.Id == id);
                Assert.That(supply.Catalog.Listed, Is.False, id + " must be given, never sold");
            }
        }

        void Mend()
        {
            FindSupplies();
            GiveAll();
            var plan = Mending();
            var config = Load<GameConfig>("Config/GameConfig.asset");
            var region = Load<RegionDef>("Regions/StPeters.asset");
            var clock = new TraceClock(config);
            var tide = new TraceTide(config, region);
            using (var session = new DoryMendingSession(plan, _save, clock, tide, new ShoppingBagMendingCarry(_save, _hands), config))
            {
                Assert.That(plan.Jobs.Length, Is.EqualTo(3));
                foreach (var job in plan.Jobs.OrderBy(j => j.Order))
                {
                    Assert.That(session.TryStart(job.Id, plan.PlaceId, out var start), Is.True, job.Id + ": " + start);
                    Assert.That(session.WorkFor(job.WorkGameMinutes, plan.PlaceId, out var worked), Is.True, job.Id + ": " + worked);
                    Assert.That(_save.GetFlag(job.CompletedFlag), Is.True, job.Id);
                }
            }
            Assert.That(_save.Current.RepairedBoats, Does.Contain(plan.BoatId));
            foreach (string id in Run().Gifts.SelectMany(g => g.ItemIds)) Assert.That(SupplyLocker.Owned(_save.Current, id), Is.Zero);
        }

        void PhotoRequest()
        {
            var request = Load<PhotoRequestDef>("Resources/PhotoRequests/OdileGreySeals.asset");
            Islander(request.GiverNpcId);
            var camera = Load<PhotoCameraDef>("Resources/Photography/PhotoCamera.asset");
            var haulout = Load<SealHauloutDef>("Wildlife/SealHaulout_st_peters_whelps.asset");
            Assert.That(haulout.RegionId, Is.EqualTo(Island));
            Assert.That(haulout.Species.Id, Is.EqualTo(request.SubjectId));
            Assert.That(haulout.Spots.Count, Is.GreaterThanOrEqualTo(request.MinCount));
            Assert.That(HiddenHarbours.Player.PlayerPhotoCamera.Owned(camera, _save), Is.True);
            Assert.That(PhotoRequestTalk.StageOf(request, _save.Current, _save), Is.EqualTo(PhotoRequestStage.Ask));
            PhotoRequestTalk.WithLines(request.GiverNpcId, null, _save, _save, out Action heard);
            Assert.That(heard, Is.Not.Null);
            heard();
            Assert.That(PhotoRequestTalk.StageOf(request, _save.Current, _save), Is.EqualTo(PhotoRequestStage.Waiting));
            // A qualifying recipe at the authored thresholds, not a screenshot or visibility proof.
            var subjects = new[] { new PhotoSubjectResult { SubjectId = request.SubjectId, Count = request.MinCount,
                Pose = request.WorstPose, Score = request.MinScore } };
            Assert.That(PhotoAlbumRows.Add(_save.Current, SavePlayerKeys.Local, 0, Island, subjects, 1, camera.AlbumCapacity), Is.Not.Null);
            Assert.That(PhotoRequestTalk.MarkPictured(_save.Current, _save), Is.EqualTo(1));
            var purse = new Purse(0);
            GameServices.Wallet = purse;
            PhotoRequestTalk.WithLines(request.GiverNpcId, null, _save, _save, out heard);
            Assert.That(heard, Is.Not.Null);
            heard();
            Assert.That(PhotoRequestTalk.StageOf(request, _save.Current, _save), Is.EqualTo(PhotoRequestStage.Done));
            Assert.That(purse.Money, Is.EqualTo(request.RewardMoney));
            var quest = Load<QuestDef>("Resources/Quests/APictureOfTheSeals.asset");
            Assert.That(quest.OpensWithFlag, Is.EqualTo(request.AskedFlag));
            Assert.That(quest.Steps.Select(s => s.Flag), Is.EqualTo(new[] { request.PicturedFlag, request.DoneFlag }));
            Assert.That(new IslandWeekProgress(Rules()).Read(_save.Current, 0).Held, Is.EqualTo(IslandWeekFact.None), "photo is optional, not a sixth gate fact");
        }

        void EveningWord()
        {
            Mend(); // actual gifts and hand jobs, not a prefilled RepairedBoats row
            var rules = Rules();
            // Counter purchase and successful licensed catch/sale are explicit boundary inputs here.
            // Their full adapters already have CodLicenceAtTheIslandStoreTests and OnboardingProgressTests.
            _save.Current.OwnedLicenses.Add(Licence("Resources/Catalog/Licenses/CodLicense.asset").Id);
            var recorder = new IslandWeekFactRecorder(rules);
            var fish = All<FishSpeciesDef>().Single(f => f.Id == "fish.atlantic_cod");
            recorder.RecordKeptCatch(_save, new FreshCatchKept(new CatchItem(fish.Id, fish.DisplayName, fish.Category, 1f, 1, 0f),
                rules.DoryId, _save.Current.RepairedBoats.Contains(rules.DoryId)));
            recorder.RecordSale(_save, new CatchSold(1, 1, default, 1));
            var progress = new IslandWeekProgress(rules);
            var early = progress.Read(_save.Current, rules.EarliestDay - 2);
            Assert.That(early.Held,
                Is.EqualTo(IslandWeekFact.All & ~IslandWeekFact.DayReached));
            var gate = Gate();
            Assert.That(StoryGate.Talk(gate, _save, early, gate.FromHour, true).Kind, Is.EqualTo(StoryGateTalkKind.Hint));
            var ready = progress.Read(_save.Current, rules.EarliestDay - 1);
            Assert.That(StoryGate.Talk(gate, _save, ready, gate.ToHour, true).Kind, Is.EqualTo(StoryGateTalkKind.Hint), "the evening window has ended");
            var clock = new TraceClock(Load<GameConfig>("Config/GameConfig.asset"));
            clock.At(rules.EarliestDay - 1, gate.FromHour);
            GameServices.Clock = clock;
            GameServices.IslandWeek = progress;
            DemoBuild.Override = true;
            DemoWeek.IsHost = null;
            DemoWeek.Listen();
            Assert.That(StoryGates.TalkWith(gate.NpcId, _save).Kind, Is.EqualTo(StoryGateTalkKind.Word));
            Assert.That(StoryGates.Give(gate, _save), Is.True);
            Assert.That(DemoWeek.Ended, Is.True);
            Assert.That(_save.GetFlag(gate.MorningSetsFlag), Is.False, "the demo ends without opening passage");
            Assert.That(StoryGates.Give(gate, _save), Is.False, "one word, one ending");
        }

        sealed class MemorySave : ISaveService, IFlagStore
        {
            public SaveData Current { get; } = SaveMigration.NewGame();
            public bool Get(string key) => Current.OnboardingFlags.Any(f => f.Key == key && f.Value);
            public void Set(string key, bool value)
            {
                Current.OnboardingFlags.RemoveAll(f => f.Key == key);
                Current.OnboardingFlags.Add(new SaveFlag(key, value));
            }
            public bool GetFlag(string key) => Get(key);
            public void SetFlag(string key, bool value) => Set(key, value);
            public void Save() { } // never writes a savegame
        }

        sealed class Purse : IWallet
        {
            public Purse(int amount) { Money = amount; }
            public int Money { get; private set; }
            public void Add(int amount) => Money += amount;
            public bool TrySpend(int amount)
            { if (amount < 0 || amount > Money) return false; Money -= amount; return true; }
        }

        sealed class BagHands : IShoppingBagHands
        {
            readonly MemorySave _save;
            public bool Holding = true;
            public BagHands(MemorySave save) { _save = save; }
            public bool HoldsBag => Holding;
            public bool BagIsSetDown => false;
            public ShoppingBagRefusal CanBag(ShoppingBagDef bag) => ShoppingBagRefusal.None;
            public ShoppingBagRefusal TryBag(ShoppingBagDef bag, string supplyId)
                => ShoppingBagContents.TryPut(_save.Current, supplyId, bag.Capacity)
                    ? ShoppingBagRefusal.None : ShoppingBagRefusal.BagFull;
            public bool TryPutAway(string storageId) => false;
        }

        sealed class TraceClock : IGameClock
        {
            readonly GameConfig _config;
            public TraceClock(GameConfig config) { _config = config; }
            public double TotalSeconds { get; private set; }
            public void At(int day, float hour) => TotalSeconds = (day + hour / 24d) * _config.SecondsPerDay;
            public int DayIndex => (int)(TotalSeconds / _config.SecondsPerDay);
            public float HourOfDay => (float)(TotalSeconds / _config.SecondsPerDay % 1d * 24d);
            public GameTime Now => default;
            public Season Season => default;
            public int Year => 1;
            public int DayOfSeason => DayIndex + 1;
            public Weekday Weekday => default;
            public bool IsMarketDay => false;
            public float DayFraction => HourOfDay / 24f;
            public bool IsPaused { get; set; }
            public bool IsHeld => false;
            public float TimeScale { get; set; } = 1;
            public bool FastForwardTo(double target)
            { if (target <= TotalSeconds) return false; TotalSeconds = target; return true; }
        }

        sealed class TraceTide : IEnvironmentService
        {
            readonly GameConfig _config;
            public TraceTide(GameConfig config, RegionDef region)
            {
                _config = config;
                ActiveTideProfile = new TideProfile { MeanLevel = region.TideMeanLevel,
                    Amplitude = region.TideAmplitude, PhaseHours = region.TidePhaseHours };
            }
            public int WorldSeed { get; set; }
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => default;
            public float TideHeightAt(double seconds) => TideModel.Height(seconds, ActiveTideProfile, _config);
        }
    }
}
