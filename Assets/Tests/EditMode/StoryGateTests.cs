using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The islander's word at the end of the first week on St Peters, as a rule and as shipped
    /// data.</b> When the five facts hold and it is evening, an ordinary Talk with the gate's islander
    /// is the word; heard out, the word is given once: one saved flag, one signal. With the facts but
    /// not the hour she asks him back; before the facts hold she adds one line about the first thing
    /// still to do, and the Tasks note says the same thing. A save that never started the island week
    /// meets none of it.
    ///
    /// <para>Everything here runs on the shipped assets (the gate, the rules, the walls) and a real
    /// <see cref="SaveData"/> behind a small flag service, so a change to the data is a change to what
    /// these tests read.</para>
    /// </summary>
    public class StoryGateTests
    {
        private const string GatePath = "Assets/_Project/Data/Resources/StoryGates/StPetersWeather.asset";
        private const string RulesPath = "Assets/_Project/Data/Resources/IslandWeek.asset";
        private const string DataRoot = "Assets/_Project/Data";
        private const float Evening = 19f;
        private const float Noon = 12f;

        /// <summary>The flag service a save file is behind: flags live in the save's own list and nowhere else.</summary>
        internal sealed class FlagSave : ISaveService
        {
            public readonly Dictionary<string, int> Writes = new Dictionary<string, int>();
            public SaveData Current { get; set; } = new SaveData();
            public int Saves;
            public bool LoadedExistingSave { get; private set; }

            public bool GetFlag(string key)
            {
                if (Current?.OnboardingFlags == null) return false;
                foreach (SaveFlag flag in Current.OnboardingFlags)
                    if (flag.Key == key) return flag.Value;
                return false;
            }

            public void SetFlag(string key, bool value)
            {
                Current.OnboardingFlags ??= new List<SaveFlag>();
                Writes.TryGetValue(key, out int n);
                Writes[key] = n + 1;
                for (int i = 0; i < Current.OnboardingFlags.Count; i++)
                    if (Current.OnboardingFlags[i].Key == key)
                    {
                        Current.OnboardingFlags[i] = new SaveFlag(key, value);
                        return;
                    }
                Current.OnboardingFlags.Add(new SaveFlag(key, value));
            }

            public void Save()
            {
                Saves++;
                LoadedExistingSave = true;
                if (GameServices.Clock != null)
                    Current.GameTimeSeconds = GameServices.Clock.TotalSeconds;
            }
        }

        /// <summary>A clock that is whatever day and hour the case says.</summary>
        internal sealed class FixedClock : IGameClock
        {
            public int Day;
            public float Hour = Evening;
            public double TotalSeconds => (Day + Hour / 24.0) * GameConfig.DefaultSecondsPerDay;
            public GameTime Now => new GameTime(TotalSeconds);
            public Season Season => Season.EarlySpring;
            public int Year => 1;
            public int DayIndex => Day;
            public int DayOfSeason => Day + 1;
            public Weekday Weekday => Weekday.Monday;
            public bool IsMarketDay => false;
            public float HourOfDay => Hour;
            public float DayFraction => Hour / 24f;
            public bool IsPaused { get; set; }
            public float TimeScale { get; set; } = 1f;
            public bool FastForwardTo(double target)
            {
                if (target <= TotalSeconds) return false;
                Day = (int)System.Math.Floor(target / GameConfig.DefaultSecondsPerDay);
                Hour = (float)((target / GameConfig.DefaultSecondsPerDay - Day) * 24d);
                return true;
            }
        }

        private StoryGateDef _gate;
        private IslandWeekRulesDef _rules;
        private IslandWeekProgress _progress;
        private FlagSave _save;
        private SaveFlagStore _flags;
        private FixedClock _clock;
        private int _wordsGiven;
        private System.Func<bool> _previousHost;

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            SleepFlow.Reset();
            _previousHost = DemoWeek.IsHost;
            DemoWeek.IsHost = null;
            StoryGates.ListenForMorning();
            DemoBuild.Override = false;
            _gate = AssetDatabase.LoadAssetAtPath<StoryGateDef>(GatePath);
            _rules = AssetDatabase.LoadAssetAtPath<IslandWeekRulesDef>(RulesPath);
            Assert.IsNotNull(_gate, "the shipped gate asset");
            Assert.IsNotNull(_rules, "the shipped island-week rules");
            _progress = new IslandWeekProgress(_rules);
            _save = new FlagSave();
            GameServices.Save = _save;
            GameServices.IslandWeek = _progress;
            _clock = new FixedClock { Day = _rules.EarliestDay - 1 };
            GameServices.Clock = _clock;
            _flags = new SaveFlagStore();
            StoryGates.Load(_gate);
            _wordsGiven = 0;
            EventBus.Subscribe<StoryWordGiven>(CountWord);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<StoryWordGiven>(CountWord);
            StoryGates.Load(null);
            DemoBuild.Override = null;
            DemoWeek.IsHost = _previousHost;
            SleepFlow.Reset();
            GameServices.Reset();
        }

        [Test]
        public void IslandDirections_TrackUnfinishedWorkAcrossReloadAndOutOfOrderGifts()
        {
            var opening = _gate.Opening;
            _save.Current = SaveMigration.NewGame();
            var flags = new OnboardingFlags(_flags);
            _flags.Set(_gate.LiveWhileFlag, true);
            var ginny = AssetDatabase.LoadAssetAtPath<DialogueDef>(DataRoot + "/NPCs/Dialogue/GinnyOpening.asset");
            _flags.Set(ginny.ConditionalFlag, true);
            bool carryingShellfish = false;
            void Check(string expected, params string[] finished)
            {
                _save.Current = SaveSerialization.FromJson(SaveSerialization.ToJson(_save.Current));
                var facts = OnboardingProgress.Read(_save.Current, flags);
                string line = opening.Next(in facts, _save.Current, _flags, carryingShellfish) ??
                              StoryGates.TaskNote(_flags);
                StringAssert.Contains(expected, line);
                Assert.LessOrEqual(NotebookLayout.Wrap(line, QuestPanelLayout.Cols).Count,
                                   QuestPanelLayout.MaxLines, line);
                string repeat = string.Join(" ", ginny.Lines(true, _flags));
                var hint = StoryGates.TalkWith(_gate.NpcId, _flags);
                string all = line + " " + repeat + " " + string.Join(" ", hint.Lines);
                AssertLocal(all);
                foreach (string stale in finished) StringAssert.DoesNotContain(stale, all);
            }

            _clock.Day = 0;
            Check("Ginny");
            flags.MetGinny = true;
            Check("Shellfish Licence");
            Assert.IsTrue(ginny.ConditionMet(_flags));
            _save.Current.OwnedLicenses.Add(opening.ShellfishLicenceId);
            Assert.IsFalse(ginny.ConditionMet(_flags));
            Check("shovel", "Sign for");
            flags.LandedCatch = true; // The lesson fish is not a clam.
            Check("shovel", "Sell your");
            carryingShellfish = true;
            Check("Sell", "shovel", "Sign for");
            _flags.Set(IslandWeekFactRecorder.ShellfishSoldKey, true);
            Check("cod licence", "Sell your");
            _save.Current.OwnedLicenses.Add(_rules.LicenceId);
            Check("upgrade", "cod licence");
            _save.Current.OwnedGear.Add(OnboardingProgress.RodGearId);
            Check("Buy her", "upgrade");
            flags.BoughtDory = true;
            _save.Current.OwnedBoats.Add(_rules.DoryId);
            Check("Ask Basil", "Buy her");
            _flags.Set(opening.Run.NamedFlag, true);
            CollectionAssert.AreEquivalent(opening.Run.Gifts, opening.Jobs.Select(j => j.Gift));
            CollectionAssert.AreEqual(new[] { "npc.odile_marchand", "npc.rose_macisaac", "npc.alban_doucet" },
                                      opening.Jobs.Select(j => j.Gift.GiverNpcId));
            var jobs = opening.Jobs;
            void Receive(int i)
            {
                foreach (string item in jobs[i].Gift.ItemIds) SupplyLocker.Add(_save.Current, item, 1);
            }
            void Finish(int i)
            {
                foreach (string item in jobs[i].Gift.ItemIds) Assert.IsTrue(SupplyLocker.TrySpend(_save.Current, item));
                _flags.Set(jobs[i].Gift.ReceivedFlags.Single(), true);
            }
            Receive(2);
            Check("Odile", "Ask Basil", "Buy her");
            Receive(0);
            Check("Hold", "Odile");
            Finish(0);
            Check("Rose", "Odile", "plank");
            Receive(1);
            Check("caulk", "Rose", "plank");
            Finish(1);
            Check("paint", "Alban", "oakum");
            Finish(2);
            Check("launch", "Hold", "paint");
            _save.Current.RepairedBoats.Add(_rules.DoryId);
            _flags.Set(SlipDoryStory.OnTheSlipFlag, true);
            Check("launch", "Keep a fish");
            _flags.Set(SlipDoryStory.OnTheSlipFlag, false);
            Check("Keep a fish", "launch", "Buy her", "Hold {act}");
            _flags.Set(IslandWeekFactRecorder.FishFromDoryKey, true);
            _clock.Day = 4;
            Check("day seven", "Keep a fish");
            flags.MetGinny = false;
            flags.Onboarded = true;
            Check("day seven", "Find Aunt Ginny");
            flags.MetGinny = true;
            _flags.Set(opening.PotsGivenFlag, true);
            Check("band", "forecast");
            _clock.Day = 5;
            Check("band", "forecast");
            _clock.Day = 6;
            _clock.Hour = Noon;
            Check("Ginny", "band", "Sign for", "Buy her");
        }

        [Test]
        public void Sam_AsksOnlyOnReturnWhileTheOwnedDoryStillNeedsWork()
        {
            var sam = AssetDatabase.LoadAssetAtPath<DialogueDef>(DataRoot + "/NPCs/Dialogue/SamFirst.asset");
            _save.Current = SaveMigration.NewGame();
            SlipDoryStory.BeginForNewGame(_save);
            const string crab = "Seen any crabs bigger than mine?";
            const string boat = "Is your boat fixed yet?";
            void Revisit(string expected)
            {
                _save.Current = SaveSerialization.FromJson(SaveSerialization.ToJson(_save.Current));
                CollectionAssert.AreEqual(new[] { expected }, sam.Lines(true, _flags));
            }

            Revisit(crab);
            _save.Current.OwnedBoats.Add(_rules.DoryId);
            CollectionAssert.AreEqual(sam.FirstLines, sam.Lines(false, _flags));
            CollectionAssert.AreEqual(new[] { crab }, sam.Lines(true));
            Revisit(boat);
            _save.Current.RepairedBoats.Add(_rules.DoryId);
            Revisit(crab);
            _save.Current.RepairedBoats.Remove(_rules.DoryId);
            var jobs = _gate.Opening.Jobs;
            for (int i = 0; i < jobs.Length; i++)
            {
                _flags.Set(jobs[i].Gift.ReceivedFlags.Single(), true);
                Revisit(i == jobs.Length - 1 ? crab : boat);
            }
            _save.Current.RepairedBoats.Add(_rules.DoryId);
            _flags.Set(SlipDoryStory.OnTheSlipFlag, false);
            Revisit(crab);
        }

        [Test]
        public void Ginny_KeepsTheBookWithTheFeeOnlyUntilTheLicenceIsSigned()
        {
            var ginny = AssetDatabase.LoadAssetAtPath<DialogueDef>(DataRoot + "/NPCs/Dialogue/GinnyOpening.asset");
            _save.Current = SaveMigration.NewGame();
            _flags.Set(ginny.ConditionalFlag, true);
            foreach (bool repeat in new[] { false, true })
            {
                var words = ginny.Lines(repeat, _flags);
                StringAssert.Contains("Sign for your shellfish licence", words[words.Length - 2]);
                StringAssert.Contains("that book keeps better than I do", words.Last());
            }
            _save.Current.OwnedLicenses.Add(_gate.Opening.ShellfishLicenceId);
            CollectionAssert.AreEqual(ginny.FirstLines, ginny.Lines(false, _flags));
            CollectionAssert.AreEqual(ginny.RepeatLines, ginny.Lines(true, _flags));
        }

        [Test]
        public void Marguerite_ExplainsHerPriceAndHerOrderBookBeforeOfferingBait()
        {
            var shop = AssetDatabase.LoadAssetAtPath<DialogueDef>(DataRoot + "/NPCs/Dialogue/MargueriteFirst.asset");
            StringAssert.Contains("not price my neighbours", shop.FirstLines[2]);
            var sale = shop.Options.Single(o => o.Id == "option.sell_catch").ReplyLines;
            StringAssert.Contains("a buyer in a bigger place", sale[1]);
            StringAssert.Contains("you're standing here and he isn't", sale[2]);
            var orders = shop.Options.Single(o => o.Id == "option.ask_about_store").ReplyLines;
            StringAssert.Contains("The boat comes Thursdays.", orders[1]);
            StringAssert.Contains("it has never once failed me.", orders[1]);
            StringAssert.Contains("bait", orders[2]);
        }

        static void AssertLocal(string words)
        {
            foreach (string forbidden in new[] { "nine mile", "coddle", "the bar", "sandbar", "shipwright",
                                                 "sail her home", "the creek", "pay to put" })
                StringAssert.DoesNotContain(forbidden, words.ToLowerInvariant());
        }

        [Test]
        public void IslandDirections_FirstAndRepeatSpeechAndEveryRepairNoteStayLocal()
        {
            foreach (string name in new[] { "GinnyOpening", "NedLetter", "MargueriteFirst", "BasilFirst",
                                            "JuniorFirst", "EileenFirst", "LucieFirst", "SamFirst" })
            {
                var d = AssetDatabase.LoadAssetAtPath<DialogueDef>(DataRoot + "/NPCs/Dialogue/" + name + ".asset");
                AssertLocal(string.Join(" ", d.FirstLines.Concat(d.RepeatLines).Concat(d.ConditionalLines)));
                foreach (var option in d.Options)
                    AssertLocal(option.Label + " " + string.Join(" ", option.ReplyLines ?? System.Array.Empty<string>()));
            }
            var green = AssetDatabase.LoadAssetAtPath<ConversationDef>(DataRoot + "/NPCs/Conversations/GreenDory.asset");
            foreach (var line in green.Lines) AssertLocal(line.Text);
            var bucket = AssetDatabase.LoadAssetAtPath<InnerVoiceLineDef>(DataRoot + "/NPCs/InnerVoice/ClamBucket.asset");
            AssertLocal(bucket.Line);
            StringAssert.Contains("Clams don't walk", bucket.Line);
            foreach (var job in _gate.Opening.Jobs)
                foreach (string line in new[] { job.AskLine, job.WorkLine })
                {
                    AssertLocal(line);
                    StringAssert.Contains("Hold {act}", line);
                    StringAssert.Contains("slip", line);
                    Assert.LessOrEqual(NotebookLayout.Wrap(line, QuestPanelLayout.Cols).Count,
                                       QuestPanelLayout.MaxLines, line);
                }
        }

        private void CountWord(StoryWordGiven e) => _wordsGiven++;

        private void SleepToMorning(bool chosen)
        {
            _clock.Hour = 22f;
            var request = new RestSaveRequested("fixture bed");
            if (!chosen) Assert.IsTrue(RestSaveResponder.Fulfil(request).Ok);
            else
            {
                Assert.IsTrue(SleepFlow.Begin(request));
                SleepFlow.Confirm();
                SleepFlow.Tick(SleepPlan.RulingMaxHours / SleepPlan.GameHoursPerRealSecond(GameServices.Config));
                Assert.AreEqual(SleepPhase.Awake, SleepFlow.Phase);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void WordThenKeptSleep_OpensEveryPassage_AndClearsTheReminder(bool chosen)
        {
            _save.Current = WeekSave(IslandWeekFact.All);
            Assert.IsTrue(StoryGates.Give(_gate, _flags));
            Assert.IsFalse(_flags.Get(_gate.MorningSetsFlag));
            Assert.AreEqual(StoryGateTalkKind.Hint, StoryGates.TalkWith(_gate.NpcId, _flags).Kind);
            StoryGates.ListenForMorning();
            StoryGates.ListenForMorning();

            SleepToMorning(chosen);

            Assert.AreEqual(1, _save.Saves, "the sleep was kept");
            Assert.IsTrue(_flags.Get(_gate.MorningSetsFlag));
            Assert.AreEqual(1, _save.Writes[_gate.MorningSetsFlag]);
            Assert.AreEqual(StoryGateTalkKind.Normal, StoryGates.TalkWith(_gate.NpcId, _flags).Kind);
            foreach (CampaignBarrierDef wall in StPetersWalls())
                Assert.IsTrue(_flags.Get(wall.LiftedByFlag), wall.Id);

            string json = SaveSerialization.ToJson(_save.Current);
            _save.Current = SaveSerialization.FromJson(json);
            EventBus.Publish(new GameLoaded());
            EventBus.Publish(new PlayerWokeAt(RestAnchor.None));
            Assert.IsTrue(_flags.Get(_gate.MorningSetsFlag));
            Assert.AreEqual(StoryGateTalkKind.Normal, StoryGates.TalkWith(_gate.NpcId, _flags).Kind);
            SleepToMorning(chosen);
            Assert.AreEqual(1, _save.Writes[_gate.MorningSetsFlag], "later mornings never rewrite passage");
            Assert.AreEqual(1, _save.Writes[_gate.SetsFlag]);
            Assert.AreEqual(1, _wordsGiven);
            Assert.IsFalse(_flags.Get(DemoWeek.EndedKey));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void KeptSleepWithoutTheWord_OpensNothing(bool chosen)
        {
            _save.Current = WeekSave(IslandWeekFact.All);
            SleepToMorning(chosen);
            Assert.AreEqual(1, _save.Saves);
            Assert.IsEmpty(_save.Writes);
            Assert.IsFalse(_flags.Get(_gate.MorningSetsFlag));
            Assert.AreEqual(0, _wordsGiven);
        }

        [Test]
        public void AnEveningSleepEndingBeforeMorning_LeavesTheReminderUntilTheNextKeptSleep()
        {
            _save.Current = WeekSave(IslandWeekFact.All);
            Assert.IsTrue(StoryGates.Give(_gate, _flags));
            var request = new RestSaveRequested("fixture bed");
            Assert.IsTrue(RestSaveResponder.Fulfil(request).Ok);
            Assert.AreEqual(1, _save.Saves);
            Assert.IsFalse(_flags.Get(_gate.MorningSetsFlag), "the eight-hour cap woke him before morning");
            Assert.AreEqual(StoryGateTalkKind.Hint, StoryGates.TalkWith(_gate.NpcId, _flags).Kind);
            Assert.IsTrue(RestSaveResponder.Fulfil(request).Ok);
            Assert.AreEqual(2, _save.Saves);
            Assert.AreEqual(1, _save.Writes[_gate.MorningSetsFlag]);
            Assert.AreEqual(StoryGateTalkKind.Normal, StoryGates.TalkWith(_gate.NpcId, _flags).Kind);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void OnlyTheExistingHostAuthority_CanOpenTheSharedPassage(bool chosen)
        {
            _save.Current = WeekSave(IslandWeekFact.All);
            Assert.IsTrue(StoryGates.Give(_gate, _flags));
            string hostJson = SaveSerialization.ToJson(_save.Current);
            DemoWeek.IsHost = () => false;
            SleepToMorning(chosen);
            Assert.IsFalse(_flags.Get(_gate.MorningSetsFlag));
            Assert.IsFalse(_save.Writes.ContainsKey(_gate.MorningSetsFlag));
            Assert.AreEqual(StoryGateTalkKind.Hint, StoryGates.TalkWith(_gate.NpcId, _flags).Kind);

            _save.Current = SaveSerialization.FromJson(hostJson);
            _clock.Day = EarliestDayIndex;
            DemoWeek.IsHost = () => true;
            SleepToMorning(chosen);
            Assert.IsTrue(_flags.Get(_gate.MorningSetsFlag));
            Assert.AreEqual(1, _save.Writes[_gate.MorningSetsFlag]);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void WithNoFerry_TheDemoEndsAtTheWord_AndSleepDoesNotOpenPassage(bool chosen)
        {
            DemoBuild.Override = true;
            DemoWeek.Listen();
            _save.Current = WeekSave(IslandWeekFact.All);
            int endings = 0;
            void Ended(DemoEnded e) => endings++;
            EventBus.Subscribe<DemoEnded>(Ended);
            try
            {
                Assert.IsTrue(StoryGates.Give(_gate, _flags));
                Assert.AreEqual(1, endings);
                Assert.IsTrue(_flags.Get(DemoWeek.EndedKey));
                SleepToMorning(chosen);
                Assert.AreEqual(1, endings);
                Assert.IsFalse(_flags.Get(_gate.MorningSetsFlag));
                Assert.IsFalse(_save.Writes.ContainsKey(_gate.MorningSetsFlag));
                Assert.AreEqual(1, _save.Writes[DemoWeek.EndedKey]);
                CollectionAssert.AreEqual(new[] { _gate.DemoAfterLine },
                    StoryGates.TalkWith(_gate.NpcId, _flags).Lines);
            }
            finally { EventBus.Unsubscribe<DemoEnded>(Ended); }
        }

        [Test]
        public void LoadOrdinarySaveAndAbandon_LeaveTheWordWaitingForAKeptMorning()
        {
            _save.Current = WeekSave(IslandWeekFact.All);
            Assert.IsTrue(StoryGates.Give(_gate, _flags));
            string json = SaveSerialization.ToJson(_save.Current);
            _save.Current = SaveSerialization.FromJson(json);
            EventBus.Publish(new GameLoaded());
            EventBus.Publish(new PlayerWokeAt(RestAnchor.None));
            _save.Save();
            EventBus.Publish(new GameSaved(true, "fixture ordinary save"));
            _clock.Hour = 22f;
            Assert.IsTrue(SleepFlow.Begin(new RestSaveRequested("fixture bed")));
            SleepFlow.Confirm();
            _clock.FastForwardTo(RestMorning.WakeSeconds(_clock.TotalSeconds, GameServices.Config));
            SleepFlow.Abandon();
            Assert.IsFalse(_flags.Get(_gate.MorningSetsFlag));
            Assert.AreEqual(1, _save.Writes.Count);
            Assert.AreEqual(1, _save.Saves);
            Assert.AreEqual(StoryGateTalkKind.Hint, StoryGates.TalkWith(_gate.NpcId, _flags).Kind);
        }

        [Test]
        public void AGateWithoutAMorningAction_AndAnAbsentSave_ChangeNothing()
        {
            var gate = Object.Instantiate(_gate);
            try
            {
                gate.MorningSetsFlag = "";
                StoryGates.Load(gate);
                _save.Current = WeekSave(IslandWeekFact.All);
                Assert.IsTrue(StoryGates.Give(gate, _flags));
                SleepToMorning(false);
                Assert.AreEqual(1, _save.Writes.Count);
                GameServices.Save = null;
                EventBus.Publish(new SleepReachedMorning(_clock.TotalSeconds));
                Assert.AreEqual(1, _save.Writes.Count);
            }
            finally { Object.DestroyImmediate(gate); }
        }

        [Test]
        public void TheMorningAction_CannotSetTheWordOrItsActivation()
        {
            var gate = Object.Instantiate(_gate);
            try
            {
                foreach (string flag in new[] { gate.SetsFlag, gate.LiveWhileFlag })
                {
                    gate.MorningSetsFlag = flag;
                    Assert.AreEqual("The morning must set a different flag from the word or its activation.",
                        gate.ValidationError());
                }
                gate.MorningSetsFlag = "";
                Assert.IsNull(gate.ValidationError());
                gate.MorningSetsFlag = _gate.MorningSetsFlag;
                Assert.IsNull(gate.ValidationError());
            }
            finally { Object.DestroyImmediate(gate); }
        }

        // ---- fixtures ---------------------------------------------------------------------------

        private int EarliestDayIndex => _rules.EarliestDay - 1;

        /// <summary>A save in its island week holding exactly the saved facts of <paramref name="held"/>.</summary>
        internal static SaveData WeekSave(StoryGateDef gate, IslandWeekRulesDef rules, IslandWeekFact held, bool firstWeek = true)
        {
            var save = new SaveData { SchemaVersion = SaveMigration.CurrentVersion };
            save.RepairedBoats = new List<string>();
            save.OwnedLicenses = new List<string>();
            save.OnboardingFlags = new List<SaveFlag>();
            if (firstWeek) save.OnboardingFlags.Add(new SaveFlag(gate.LiveWhileFlag, true));
            if ((held & IslandWeekFact.DoryMended) != 0) save.RepairedBoats.Add(rules.DoryId);
            if ((held & IslandWeekFact.CodLicence) != 0) save.OwnedLicenses.Add(rules.LicenceId);
            if ((held & IslandWeekFact.FishFromDory) != 0)
                save.OnboardingFlags.Add(new SaveFlag(IslandWeekFactRecorder.FishFromDoryKey, true));
            if ((held & IslandWeekFact.ShellfishSold) != 0)
                save.OnboardingFlags.Add(new SaveFlag(IslandWeekFactRecorder.ShellfishSoldKey, true));
            return save;
        }

        private SaveData WeekSave(IslandWeekFact held, bool firstWeek = true) => WeekSave(_gate, _rules, held, firstWeek);

        private int DayFor(IslandWeekFact held)
            => (held & IslandWeekFact.DayReached) != 0 ? EarliestDayIndex : EarliestDayIndex - 1;

        private StoryGateTalk TalkOn(SaveData save, int dayIndex, float hour = Evening, bool demo = false)
        {
            _save.Current = save;
            IslandWeekSnapshot facts = _progress.Read(save, dayIndex);
            return StoryGate.Talk(_gate, _flags, in facts, hour, demo);
        }

        private static List<CampaignBarrierDef> StPetersWalls()
        {
            var walls = Resources.LoadAll<CampaignBarrierDef>(CampaignBarrierDirector.ResourcesFolder)
                .Where(w => w != null && w.RegionId == "region.st_peters").ToList();
            Assert.AreEqual(4, walls.Count, "one weather wall per sea edge of the island");
            return walls;
        }

        // ---- the rule ---------------------------------------------------------------------------

        [Test]
        public void OfAllThirtyTwoWeeks_OnlyTheOneWhereEveryFactHolds_IsTheWord()
        {
            int words = 0;
            for (int mask = 0; mask < 32; mask++)
            {
                var held = (IslandWeekFact)mask;
                StoryGateTalk talk = TalkOn(WeekSave(held), DayFor(held));
                if (held == IslandWeekFact.All)
                {
                    words++;
                    Assert.AreEqual(StoryGateTalkKind.Word, talk.Kind, "every fact holds, in the evening");
                    CollectionAssert.AreEqual(_gate.Word.FirstLines, talk.Lines, "the word is the gate's own lines");
                    Assert.AreSame(_gate, talk.Gate);
                }
                else
                {
                    Assert.AreNotEqual(StoryGateTalkKind.Word, talk.Kind, $"mask {mask} ({held}) is not the whole week");
                }
            }
            Assert.AreEqual(1, words);
        }

        [Test]
        public void BeforeTheFactsHold_SheSpeaksOfTheFirstMissingOne_AndTheNoteSaysTheSame()
        {
            IslandWeekFact[] order =
            {
                IslandWeekFact.DoryMended, IslandWeekFact.CodLicence, IslandWeekFact.FishFromDory,
                IslandWeekFact.ShellfishSold, IslandWeekFact.DayReached,
            };
            string[] keys =
            {
                _rules.DoryMendedTextKey, _rules.CodLicenceTextKey, _rules.FishFromDoryTextKey,
                _rules.ShellfishSoldTextKey, _rules.DayReachedTextKey,
            };

            for (int mask = 0; mask < 31; mask++)
            {
                var held = (IslandWeekFact)mask;
                int first = System.Array.FindIndex(order, f => (held & f) == 0);
                Assert.IsTrue(_gate.TryNote(keys[first], out StoryGateNote note), keys[first]);

                SaveData save = WeekSave(held);
                foreach (float hour in new[] { Noon, Evening })
                {
                    StoryGateTalk talk = TalkOn(save, DayFor(held), hour);
                    Assert.AreEqual(StoryGateTalkKind.Hint, talk.Kind, $"mask {mask} at {hour}");
                    CollectionAssert.AreEqual(new[] { note.SpokenHint }, talk.Lines, $"mask {mask} at {hour}");
                }

                IslandWeekSnapshot facts = _progress.Read(save, DayFor(held));
                Assert.AreEqual(note.TaskNote, StoryGate.TaskNote(_gate, _flags, in facts), $"mask {mask}");
            }
        }

        [Test]
        public void WithEveryFactButNotTheHour_SheAsksHimBack_AndTheWordWaitsForTheEvening()
        {
            SaveData save = WeekSave(IslandWeekFact.All);
            foreach (float hour in new[] { _gate.ToHour, 6f, Noon, _gate.FromHour - 0.01f })
            {
                StoryGateTalk talk = TalkOn(save, EarliestDayIndex, hour);
                Assert.AreEqual(StoryGateTalkKind.Hint, talk.Kind, $"hour {hour}");
                CollectionAssert.AreEqual(new[] { _gate.OutsideHoursLine }, talk.Lines, $"hour {hour}");
            }
            foreach (float hour in new[] { _gate.FromHour, 21f, 23.99f, 0f, _gate.ToHour - 0.01f })
                Assert.AreEqual(StoryGateTalkKind.Word, TalkOn(save, EarliestDayIndex, hour).Kind, $"hour {hour}");

            IslandWeekSnapshot facts = _progress.Read(save, EarliestDayIndex);
            Assert.AreEqual(_gate.AllHoldNote, StoryGate.TaskNote(_gate, _flags, in facts),
                "with nothing left to do the note sends him to her");
            Assert.IsEmpty(_save.Writes, "asking writes nothing");
        }

        [Test]
        public void TheHours_RunPastMidnight_AndAGateWithNoHoursIsAnyHour()
        {
            var gate = Object.Instantiate(_gate);
            try
            {
                gate.FromHour = 17f; gate.ToHour = 4.5f;
                Assert.IsTrue(gate.InHours(17f)); Assert.IsTrue(gate.InHours(2f)); Assert.IsTrue(gate.InHours(23.5f));
                Assert.IsFalse(gate.InHours(4.5f)); Assert.IsFalse(gate.InHours(16.9f));
                gate.FromHour = 9f; gate.ToHour = 12f;
                Assert.IsTrue(gate.InHours(9f)); Assert.IsFalse(gate.InHours(12f)); Assert.IsFalse(gate.InHours(8f));
                gate.FromHour = 0f; gate.ToHour = 0f;
                Assert.IsTrue(gate.InHours(0f)); Assert.IsTrue(gate.InHours(13f));
            }
            finally { Object.DestroyImmediate(gate); }
        }

        [Test]
        public void TheDayIsTheStartOfTheSeventhDay_NotOneDayEarlier()
        {
            IslandWeekFact four = IslandWeekFact.All & ~IslandWeekFact.DayReached;
            Assert.AreEqual(StoryGateTalkKind.Hint, TalkOn(WeekSave(four), EarliestDayIndex - 1).Kind);
            Assert.AreEqual(StoryGateTalkKind.Word, TalkOn(WeekSave(four), EarliestDayIndex).Kind);
            Assert.AreEqual(StoryGateTalkKind.Word, TalkOn(WeekSave(four), EarliestDayIndex + 30).Kind,
                "an evening he missed on the day is still there later");
        }

        // ---- giving the word --------------------------------------------------------------------

        [Test]
        public void WhileAFactIsMissing_OrItIsNotEvening_NoWordIsGiven()
        {
            for (int mask = 0; mask < 31; mask++)
            {
                var held = (IslandWeekFact)mask;
                _save.Current = WeekSave(held);
                _clock.Day = DayFor(held);
                Assert.IsFalse(StoryGates.Give(_gate, _flags), $"mask {mask}");
            }

            _save.Current = WeekSave(IslandWeekFact.All);
            _clock.Day = EarliestDayIndex;
            _clock.Hour = Noon;
            Assert.IsFalse(StoryGates.Give(_gate, _flags), "every fact, but at noon");

            Assert.AreEqual(0, _wordsGiven);
            Assert.IsEmpty(_save.Writes, "nothing was written");
        }

        [Test]
        public void MetInTheEvening_TheWordIsGivenOnce_NeverTwice_AndStaysGivenThroughTheFile()
        {
            SaveData save = WeekSave(IslandWeekFact.All);
            _save.Current = save;
            Assert.AreEqual(StoryGateTalkKind.Word, StoryGates.TalkWith(_gate.NpcId, _flags).Kind);

            Assert.IsTrue(StoryGates.Give(_gate, _flags), "heard out, it is given");
            Assert.AreEqual(1, _wordsGiven, "one signal");
            Assert.AreEqual(1, _save.Writes[_gate.SetsFlag], "one write");

            // Every later talk, any hour, any day: no second word.
            for (int i = 0; i < 3; i++)
            {
                _clock.Day = EarliestDayIndex + i;
                StoryGateTalk talk = StoryGates.TalkWith(_gate.NpcId, _flags);
                Assert.AreEqual(StoryGateTalkKind.Hint, talk.Kind, "passage still waits for sleep");
                CollectionAssert.AreEqual(_gate.PendingDialogue.FirstLines, talk.Lines);
                Assert.IsFalse(StoryGates.Give(_gate, _flags));
            }
            Assert.AreEqual(1, _wordsGiven, "never twice");
            Assert.AreEqual(1, _save.Writes[_gate.SetsFlag], "set once");
            Assert.IsNull(StoryGates.TaskNote(_flags), "nothing left on the note");

            // Through the file and back: the flag is in the list the save already had, and still set.
            string json = JsonUtility.ToJson(save);
            SaveData back = SaveMigration.Migrate(JsonUtility.FromJson<SaveData>(json));
            Assert.AreEqual(SaveMigration.CurrentVersion, back.SchemaVersion);
            _save.Current = back;
            Assert.IsTrue(_save.GetFlag(_gate.SetsFlag), "the flag came back from the file");
            Assert.AreEqual(save.OnboardingFlags.Count, back.OnboardingFlags.Count, "no flag gained or lost");
            StoryGateTalk restored = StoryGates.TalkWith(_gate.NpcId, _flags);
            Assert.AreEqual(StoryGateTalkKind.Hint, restored.Kind, "the reminder survives through the same flags");
            CollectionAssert.AreEqual(_gate.PendingDialogue.FirstLines, restored.Lines);
            Assert.IsFalse(StoryGates.Give(_gate, _flags));
            Assert.AreEqual(1, _wordsGiven, "loading a save that holds the word raises nothing");
        }

        [TestCase(false, false, false, StoryGateTalkKind.Word)]
        [TestCase(false, true, false, StoryGateTalkKind.Word)]
        [TestCase(false, false, true, StoryGateTalkKind.Word)]
        [TestCase(false, true, true, StoryGateTalkKind.Word)]
        [TestCase(true, false, false, StoryGateTalkKind.Hint)]
        [TestCase(true, true, false, StoryGateTalkKind.Normal)]
        [TestCase(true, false, true, StoryGateTalkKind.Hint)]
        [TestCase(true, true, true, StoryGateTalkKind.Hint)]
        public void PendingTalk_ReadsTheWordAndPassageFlags_AndKeepsTheDemoSeparate(
            bool given, bool passageOpen, bool demo, StoryGateTalkKind expected)
        {
            _save.Current = WeekSave(IslandWeekFact.All);
            _save.Current.OnboardingFlags.Add(new SaveFlag(_gate.SetsFlag, given));
            _save.Current.OnboardingFlags.Add(new SaveFlag(_gate.PendingUntilFlag, passageOpen));
            DemoBuild.Override = demo;
            string before = JsonUtility.ToJson(_save.Current);

            StoryGateTalk talk = StoryGates.TalkWith(_gate.NpcId, _flags);
            Assert.AreEqual(expected, talk.Kind);
            if (!given)
                CollectionAssert.AreEqual(_gate.WordLines(demo), talk.Lines);
            else if (demo)
                CollectionAssert.AreEqual(new[] { _gate.DemoAfterLine }, talk.Lines);
            else if (!passageOpen)
                CollectionAssert.AreEqual(_gate.PendingDialogue.FirstLines, talk.Lines);
            else
                Assert.IsNull(talk.Lines, "ordinary talk once passage is open");

            Assert.AreEqual(before, JsonUtility.ToJson(_save.Current), "selecting a line changes no saved fact");
            Assert.IsEmpty(_save.Writes);
            Assert.AreEqual(0, _wordsGiven, "a reminder never gives the word again");
        }

        [Test]
        public void PendingTalk_WaitsThroughLaterDays_WithoutRequiringTheFactsOrEveningAgain()
        {
            _save.Current = WeekSave(IslandWeekFact.All);
            Assert.IsTrue(StoryGates.Give(_gate, _flags));
            GameServices.IslandWeek = NullIslandWeekProgress.Instance;
            string before = JsonUtility.ToJson(_save.Current);

            foreach (int daysLater in new[] { 0, 1, 10 })
                foreach (float hour in new[] { 0f, Noon, Evening })
                {
                    _clock.Day = EarliestDayIndex + daysLater;
                    _clock.Hour = hour;
                    StoryGateTalk talk = StoryGates.TalkWith(_gate.NpcId, _flags);
                    Assert.AreEqual(StoryGateTalkKind.Hint, talk.Kind, $"day +{daysLater}, hour {hour}");
                    CollectionAssert.AreEqual(_gate.PendingDialogue.FirstLines, talk.Lines);
                    Assert.IsFalse(StoryGates.Give(_gate, _flags));
                }

            Assert.AreEqual(before, JsonUtility.ToJson(_save.Current));
            Assert.AreEqual(1, _save.Writes.Count);
            Assert.AreEqual(1, _save.Writes[_gate.SetsFlag]);
            Assert.AreEqual(1, _wordsGiven);
            Assert.IsNull(StoryGates.TaskNote(_flags));
        }

        [Test]
        public void AGateWithoutPendingDialogue_KeepsItsOrdinaryTalkAfterTheWord()
        {
            var gate = Object.Instantiate(_gate);
            try
            {
                gate.PendingUntilFlag = "";
                gate.PendingDialogue = null;
                Assert.IsNull(gate.ValidationError());
                _save.Current = WeekSave(IslandWeekFact.All);
                _save.Current.OnboardingFlags.Add(new SaveFlag(gate.SetsFlag, true));
                IslandWeekSnapshot facts = _progress.Read(_save.Current, EarliestDayIndex);
                Assert.AreEqual(StoryGateTalkKind.Normal, StoryGate.Talk(gate, _flags, in facts, Evening, false).Kind);
                Assert.IsEmpty(_save.Writes);
            }
            finally { Object.DestroyImmediate(gate); }
        }

        [Test]
        public void TheSignal_NamesTheGateAndTheFlag_AndNoPlayer()
        {
            StoryWordGiven? heard = null;
            void Listen(StoryWordGiven e) => heard = e;
            EventBus.Subscribe<StoryWordGiven>(Listen);
            try
            {
                _save.Current = WeekSave(IslandWeekFact.All);
                Assert.IsTrue(StoryGates.Give(_gate, _flags));
            }
            finally { EventBus.Unsubscribe<StoryWordGiven>(Listen); }

            Assert.IsTrue(heard.HasValue);
            Assert.AreEqual(_gate.Id, heard.Value.GateId);
            Assert.AreEqual(_gate.SetsFlag, heard.Value.Flag);
            Assert.AreEqual(_gate.EndsDemo, heard.Value.EndsDemo);
            CollectionAssert.AreEquivalent(new[] { "GateId", "Flag", "EndsDemo" },
                typeof(StoryWordGiven).GetFields().Select(f => f.Name).ToArray(),
                "the word is the household's: the signal carries nobody's name");
        }

        [Test]
        public void TheWordItself_OpensNoSeaEdge()
        {
            _save.Current = WeekSave(IslandWeekFact.All);
            List<CampaignBarrierDef> walls = StPetersWalls();
            foreach (CampaignBarrierDef wall in walls)
            {
                Assert.AreNotEqual(_gate.SetsFlag, wall.LiftedByFlag, wall.Id + " does not wait on the word");
                Assert.AreEqual(_gate.LiveWhileFlag, wall.StandsWhileFlag, wall.Id + " stands in the gate's week");
            }

            Assert.IsTrue(StoryGates.Give(_gate, _flags));
            foreach (CampaignBarrierDef wall in walls)
                Assert.IsTrue(CampaignBarrierDirector.Stands(wall), wall.Id + " still stands the evening she speaks");
        }

        [Test]
        public void AnOlderSave_ThatNeverStartedTheWeek_HasNoWallsNoWordAndNoNote_AndLosesNothing()
        {
            // Every fact a long-played save could hold, and no first-week key: the save any player had
            // before the island week existed.
            SaveData old = WeekSave(IslandWeekFact.All, firstWeek: false);
            old.Money = 1234;
            string before = JsonUtility.ToJson(old);
            _save.Current = old;

            foreach (CampaignBarrierDef wall in StPetersWalls())
                Assert.IsFalse(CampaignBarrierDirector.Stands(wall), wall.Id + " never stands for this save");

            for (int mask = 0; mask < 32; mask++)
            {
                var held = (IslandWeekFact)mask;
                SaveData save = WeekSave(held, firstWeek: false);
                foreach (bool demo in new[] { false, true })
                    Assert.AreEqual(StoryGateTalkKind.Normal, TalkOn(save, DayFor(held), Evening, demo).Kind, $"mask {mask}");
                Assert.IsNull(StoryGates.TaskNote(_flags), $"mask {mask}");
                Assert.IsNull(StoryGates.FirstLive(_flags), $"mask {mask}");
            }

            _save.Current = old;
            Assert.AreEqual(StoryGateTalkKind.Normal, StoryGates.TalkWith(_gate.NpcId, _flags).Kind);
            Assert.IsFalse(StoryGates.Give(_gate, _flags));
            Assert.AreEqual(before, JsonUtility.ToJson(old), "the gate wrote nothing to the save");
            Assert.IsEmpty(_save.Writes, "and set no flag");
            Assert.AreEqual(0, _wordsGiven);
        }

        [Test]
        public void OnlyTheGatesOwnIslander_CarriesIt()
        {
            _save.Current = WeekSave(IslandWeekFact.All);
            Assert.AreEqual(StoryGateTalkKind.Normal, StoryGates.TalkWith("npc.basil_samson", _flags).Kind);
            Assert.AreEqual(StoryGateTalkKind.Normal, StoryGates.TalkWith(null, _flags).Kind);
            Assert.AreEqual(StoryGateTalkKind.Word, StoryGates.TalkWith(_gate.NpcId, _flags).Kind);

            GameServices.Clock = null;      // no clock: day 0, so the live reading is short of the day
            Assert.AreEqual(StoryGateTalkKind.Hint, StoryGates.TalkWith(_gate.NpcId, _flags).Kind,
                "her own talk reads the live facts: four held, the day not yet reached");
        }

        [Test]
        public void WithNoRulesLoaded_NoFactHolds_AndNothingIsSaidOrShown()
        {
            GameServices.IslandWeek = NullIslandWeekProgress.Instance;
            _save.Current = WeekSave(IslandWeekFact.All);
            IslandWeekSnapshot none = GameServices.IslandWeek.Read(_save.Current, EarliestDayIndex + 100);
            Assert.IsFalse(none.AllHold);
            Assert.AreEqual(IslandWeekFact.None, none.Held);
            Assert.IsEmpty(none.MissingTextKeys);
            Assert.AreEqual(StoryGateTalkKind.Normal, StoryGates.TalkWith(_gate.NpcId, _flags).Kind);
            Assert.IsFalse(StoryGates.Give(_gate, _flags));
            Assert.IsNull(StoryGates.TaskNote(_flags));
        }

        [Test]
        public void TheCoreSeam_IsNeverNull_AndReadsTheShippedRules()
        {
            GameServices.Reset();
            IIslandWeekProgress seam = GameServices.IslandWeek;
            Assert.IsNotNull(seam);
            Assert.IsInstanceOf<IslandWeekProgress>(seam, "built from the shipped rules asset on first read");
            Assert.IsTrue(seam.Read(WeekSave(IslandWeekFact.All), EarliestDayIndex).AllHold);

            GameServices.IslandWeek = NullIslandWeekProgress.Instance;
            Assert.AreSame(NullIslandWeekProgress.Instance, GameServices.IslandWeek, "a caller may assign its own");
            GameServices.Reset();
            Assert.IsInstanceOf<IslandWeekProgress>(GameServices.IslandWeek, "Reset puts the shipped one back");
        }

        [Test]
        public void AGateWithNoWord_StaysShut()
        {
            var mute = Object.Instantiate(_gate);
            try
            {
                mute.Word = null;
                mute.DemoWord = null;
                _save.Current = WeekSave(IslandWeekFact.All);
                IslandWeekSnapshot facts = _progress.Read(_save.Current, EarliestDayIndex);
                Assert.AreEqual(StoryGateTalkKind.Normal, StoryGate.Talk(mute, _flags, in facts, Evening, false).Kind);
                Assert.IsFalse(StoryGates.Give(mute, _flags));
                Assert.IsNotNull(mute.ValidationError());
            }
            finally { Object.DestroyImmediate(mute); }
        }

        // ---- the shipped data -------------------------------------------------------------------

        [Test]
        public void TheShippedGate_IsWhole_AndNamesARealIslanderAndTheShippedRules()
        {
            Assert.IsNull(_gate.ValidationError(), _gate.ValidationError());
            Assert.AreEqual("story_gate.st_peters_weather", _gate.Id);
            Assert.AreEqual(_rules.Id, _gate.ProgressId, "the gate reads the rules that ship");

            var loaded = Resources.LoadAll<StoryGateDef>(StoryGates.ResourcesFolder);
            CollectionAssert.Contains(loaded, _gate, "the game finds the gate where it looks for gates");
            Assert.AreEqual(loaded.Length, loaded.Select(g => g.Id).Distinct().Count(), "gate ids are unique");

            NpcDef islander = AssetDatabase.FindAssets("t:NpcDef", new[] { DataRoot })
                .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<NpcDef>)
                .SingleOrDefault(n => n != null && n.Id == _gate.NpcId);
            Assert.IsNotNull(islander, _gate.NpcId + " is a shipped islander");
            Assert.AreEqual(InteractKind.Talk, islander.Kind, "somebody he talks to");
            Assert.IsTrue(islander.HasDialogue, "with an ordinary talk for the gate to ride on");
        }

        [Test]
        public void TheShippedGate_HasAnEvening_ADemoWord_AndEveryLineItCanSay()
        {
            Assert.IsFalse(Mathf.Approximately(_gate.FromHour, _gate.ToHour), "the word has hours");
            Assert.IsTrue(_gate.InHours(Evening));
            Assert.IsFalse(_gate.InHours(Noon));
            Assert.IsTrue(_gate.EndsDemo, "a demo with no ferry ends at this word");
            Assert.IsNotNull(_gate.DemoWord, "and has its own word for it");
            CollectionAssert.AreNotEqual(_gate.WordLines(false), _gate.WordLines(true),
                "the demo's word promises no crossing");
            foreach (string line in new[] { _gate.OutsideHoursLine, _gate.AllHoldNote, _gate.DemoAfterLine })
                Assert.IsFalse(string.IsNullOrWhiteSpace(line));
            Assert.LessOrEqual(QuestPanelLayout.Rows(_gate.AllHoldNote).Count, QuestPanelLayout.MaxLines,
                "the last note fits the Tasks note");
        }

        [Test]
        public void ThePendingReminder_IsOneAuthoredDialogue_AndStopsAtTheSeaEdgesPassageFlag()
        {
            Assert.IsNotNull(_gate.PendingDialogue);
            Assert.AreEqual("dialogue.ginny_pending_morning", _gate.PendingDialogue.Id);
            CollectionAssert.AreEqual(new[] { "Get some sleep. Mind the tide when you go." },
                _gate.PendingDialogue.FirstLines);
            Assert.IsEmpty(_gate.PendingDialogue.RepeatLines);
            Assert.IsEmpty(_gate.PendingDialogue.ConditionalFlag);
            Assert.IsEmpty(_gate.PendingDialogue.ConditionalLines);
            Assert.IsEmpty(_gate.PendingDialogue.Options);
            Assert.AreEqual("st_peters.weather_turned", _gate.PendingUntilFlag);
            foreach (CampaignBarrierDef wall in StPetersWalls())
                Assert.AreEqual(wall.LiftedByFlag, _gate.PendingUntilFlag, wall.Id);
        }

        [Test]
        public void APendingReminder_NeedsItsOwnEndFlagAndNonemptyDialogue()
        {
            var gate = Object.Instantiate(_gate);
            var dialogue = Object.Instantiate(_gate.PendingDialogue);
            try
            {
                gate.PendingDialogue = null;
                const string pairError = "A pending reminder needs both a dialogue and the flag that ends it.";
                Assert.AreEqual(pairError, gate.ValidationError());
                gate.PendingDialogue = dialogue;
                gate.PendingUntilFlag = " ";
                Assert.AreEqual(pairError, gate.ValidationError());
                foreach (string flag in new[] { gate.SetsFlag, gate.LiveWhileFlag })
                {
                    gate.PendingUntilFlag = flag;
                    Assert.AreEqual("The pending reminder must end on a different flag from the word or its activation.",
                        gate.ValidationError());
                }
                gate.PendingUntilFlag = _gate.PendingUntilFlag;
                dialogue.FirstLines = null;
                Assert.AreEqual("The pending reminder has no lines.", gate.ValidationError());
                dialogue.FirstLines = new string[0];
                Assert.AreEqual("The pending reminder has no lines.", gate.ValidationError());
                dialogue.FirstLines = new[] { " " };
                Assert.AreEqual("A line of the word is empty.", gate.ValidationError());
                dialogue.FirstLines = new[] { "A reminder from its own data." };
                Assert.IsNull(gate.ValidationError());
            }
            finally
            {
                Object.DestroyImmediate(dialogue);
                Object.DestroyImmediate(gate);
            }
        }

        [Test]
        public void EveryFactOfTheRules_HasItsTasksNoteAndItsSpokenLine_AndEachNoteFitsTheNote()
        {
            string[] keys =
            {
                _rules.DoryMendedTextKey, _rules.CodLicenceTextKey, _rules.FishFromDoryTextKey,
                _rules.ShellfishSoldTextKey, _rules.DayReachedTextKey,
            };
            foreach (string key in keys)
            {
                Assert.IsTrue(_gate.TryNote(key, out StoryGateNote note), key + " has a row on the gate");
                Assert.IsFalse(string.IsNullOrWhiteSpace(note.TaskNote), key + ": a Tasks note");
                Assert.IsFalse(string.IsNullOrWhiteSpace(note.SpokenHint), key + ": a spoken line");
                Assert.LessOrEqual(QuestPanelLayout.Rows(note.TaskNote).Count, QuestPanelLayout.MaxLines,
                    key + ": the note fits the Tasks note");
            }
            Assert.AreEqual(keys.Length, _gate.Notes.Length, "no row for a fact the rules do not have");
        }

        [Test]
        public void TheFlagTheGateSets_IsOneTheFlagRegistryKnows()
        {
            CollectionAssert.Contains(QuestContentValidationTests.SettableFlags().ToList(), _gate.SetsFlag);
        }
    }
}
