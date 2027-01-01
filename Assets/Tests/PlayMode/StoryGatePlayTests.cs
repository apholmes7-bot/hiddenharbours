#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.Core;
using HiddenHarbours.UI;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The evening of day seven on St Peters, played.</b> A save in its island week with the dory
    /// mended, the cod licence held, a fish kept from the dory and shellfish sold; the clock on the
    /// evening of the seventh day; the gate's own islander (the shipped asset) within reach. He talks
    /// to her: her bubble carries the word, and when he has heard it out the word is in the save. In
    /// a demo with no ferry that ends the week: the ending is in the save, the closing card is up over a stopped
    /// world, and its one button takes the card down and goes on to the title. In the full game the same word
    /// ends nothing. Walking away from the word leaves it to be heard.
    ///
    /// <para>The save is a fixture in memory. No save file is read or written.</para>
    /// </summary>
    public partial class StoryGatePlayTests
    {
        const string GatePath = "Assets/_Project/Data/Resources/StoryGates/StPetersWeather.asset";
        const string RulesPath = "Assets/_Project/Data/Resources/IslandWeek.asset";
        const string DataRoot = "Assets/_Project/Data";
        const string Region = "region.st_peters";
        const float Reach = 1.8f;

        sealed class FlagSave : ISaveService
        {
            public readonly Dictionary<string, int> Writes = new Dictionary<string, int>();
            public SaveData Current { get; } = new SaveData();

            public bool GetFlag(string key)
            {
                foreach (SaveFlag flag in Current.OnboardingFlags)
                    if (flag.Key == key) return flag.Value;
                return false;
            }

            public void SetFlag(string key, bool value)
            {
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

            public int Saves;
            public bool LoadedExistingSave => Saves > 0;
            public void Save() => Saves++;
        }

        sealed class DayClock : IGameClock
        {
            public int Day;
            public double TotalSeconds => (Day + Hour / 24d) * GameConfig.DefaultSecondsPerDay;
            public GameTime Now => new GameTime(TotalSeconds);
            public Season Season => Season.EarlySpring;
            public int Year => 1;
            public int DayIndex => Day;
            public int DayOfSeason => Day + 1;
            public Weekday Weekday => Weekday.Monday;
            public bool IsMarketDay => false;
            public float Hour = 19f;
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

        readonly List<Object> _spawned = new List<Object>();
        StoryGateDef _gate;
        IslandWeekRulesDef _rules;
        NpcDef _islander;
        FlagSave _save;
        DayClock _clock;
        Transform _player;
        DialoguePresenter _presenter;
        WorldInteractor _interactor;
        CampaignBarrierDirector _weather;
        int _ended;
        int _toTitle;

        void CountEnded(DemoEnded e) => _ended++;

        [SetUp]
        public void SetUp()
        {
            Spawn("AudioListener").AddComponent<AudioListener>();

            GameServices.Reset();
            InteractionGate.Reset();
            InteractActorProbe.Reset();
            InteractOffer.Reset();
            LocalWeather.Clear();
            ShellPause.Reset();
            DemoBuild.Override = true;      // the demo, unless a case says otherwise
            DemoWeek.IsHost = null;
            DemoWeek.EndSailing();
            DemoFerry.Load(ScriptableObject.CreateInstance<DemoFerryDef>());    // no ferry, unless a case says she stands
            DemoWeek.Listen();
            StoryGates.ListenForMorning();
            DemoClosingCard.Listen();
            _ended = 0;
            _toTitle = 0;
            EventBus.Subscribe<DemoEnded>(CountEnded);
            // The card's way on is the shell's quit to the title, which rebuilds the world and would
            // take every later fixture with it. Here it is counted, not taken.
            DemoClosingCard.Leave = () => _toTitle++;

            _gate = AssetDatabase.LoadAssetAtPath<StoryGateDef>(GatePath);
            _rules = AssetDatabase.LoadAssetAtPath<IslandWeekRulesDef>(RulesPath);
            _islander = AssetDatabase.FindAssets("t:NpcDef", new[] { DataRoot })
                .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<NpcDef>)
                .Single(n => n != null && n.Id == _gate.NpcId);
            StoryGates.Load(null);      // the shipped gates, as the game loads them

            // The day-7 save: in its island week, has met her, and holds the four saved facts.
            _save = new FlagSave();
            _save.Current.OnboardingFlags.Add(new SaveFlag(_gate.LiveWhileFlag, true));
            _save.Current.OnboardingFlags.Add(new SaveFlag(_islander.CompletionFlag, true));
            _save.Current.OnboardingFlags.Add(new SaveFlag(IslandWeekFactRecorder.FishFromDoryKey, true));
            _save.Current.OnboardingFlags.Add(new SaveFlag(IslandWeekFactRecorder.ShellfishSoldKey, true));
            _save.Current.RepairedBoats.Add(_rules.DoryId);
            _save.Current.OwnedLicenses.Add(_rules.LicenceId);
            GameServices.Save = _save;
            _clock = new DayClock { Day = _rules.EarliestDay - 1 };
            GameServices.Clock = _clock;
            GameServices.CurrentRegionId = Region;

            // He stands inside the east wall's weather, and she is beside him.
            CampaignBarrierDef east = Walls().Single(w => w.Id == "campaign_barrier.st_peters_storm_east");
            Vector2 inTheWeather = east.EdgePoint + east.InwardNormal
                                   * (0.5f * (east.FullDistanceMetres + east.LimitDistanceMetres));
            _player = Spawn("Player").transform;
            _player.position = inTheWeather;
            GameServices.PlayerTransform = _player;

            var her = Spawn("Islander");
            her.transform.position = inTheWeather + new Vector2(0.8f, 0f);
            var talkPoint = her.AddComponent<Interactable>();
            talkPoint.Configure(_islander);

            _presenter = Spawn("DialoguePresenter").AddComponent<DialoguePresenter>();
            _interactor = Spawn("WorldInteractor").AddComponent<WorldInteractor>();
            _interactor.Configure(_player, _presenter, new[] { talkPoint }, Reach);

            _weather = CampaignBarrierDirector.Instance;
            Assert.IsNotNull(_weather, "the weather walls install themselves");
            _weather.LoadWalls(Walls());
        }

        [TearDown]
        public void TearDown()
        {
            if (_presenter != null && _presenter.IsShowing) _presenter.Close();
            DemoClosingCard.CloseIfOpen();
            EventBus.Unsubscribe<DemoEnded>(CountEnded);
            DemoClosingCard.Leave = null;
            DemoFerry.Load(null);
            DemoWeek.EndSailing();
            InteractChooser.Reset();
            DemoBuild.Override = null;
            ShellPause.Reset();
            foreach (Object o in _spawned) if (o != null) Object.Destroy(o);
            _spawned.Clear();
            if (_weather != null)
                _weather.LoadWalls(Resources.LoadAll<CampaignBarrierDef>(CampaignBarrierDirector.ResourcesFolder));
            LocalWeather.Clear();
            GameServices.Reset();
            InteractionGate.Reset();
        }

        GameObject Spawn(string name)
        {
            var go = new GameObject(name);
            _spawned.Add(go);
            return go;
        }

        static CampaignBarrierDef[] Walls() =>
            Resources.LoadAll<CampaignBarrierDef>(CampaignBarrierDirector.ResourcesFolder);

        static string Flat(string text) => Regex.Replace(text ?? "", @"\s+", " ").Trim();

        /// <summary>Hear the open conversation to its end, as presses of Interact; returns what was shown.</summary>
        IEnumerator HearItOut(List<string> heard)
        {
            for (int guard = 0; guard < 64 && _presenter.IsShowing; guard++)
            {
                if (_presenter.IsFilling) _presenter.Advance();      // the press that fills the line
                heard.Add(Flat(_presenter.VisibleText));
                _presenter.Advance();                                // the press that moves on
                yield return null;
            }
            Assert.IsFalse(_presenter.IsShowing, "the conversation ended");
        }

        [UnityTest]
        public IEnumerator IslandTask_FollowsLaunchWithoutTheSailingTimerAndDropsAcceptedWork()
        {
            _clock.Day = 4;
            _save.SetFlag(IslandWeekFactRecorder.FishFromDoryKey, false);
            _save.SetFlag(OnboardingFlags.BoughtDoryKey, true);
            _save.Current.RepairedBoats.Clear();
            var director = Spawn("Week note").AddComponent<OnboardingDirector>();
            var note = director.GetComponent<QuestPanelPresenter>();
            yield return null;
            StringAssert.Contains("Ask Basil", note.Text);
            StringAssert.Contains("Hold " + KeyNames.Interact, note.Text);
            _save.SetFlag(_gate.Opening.Run.NamedFlag, true);
            yield return null;
            StringAssert.Contains("Odile", note.Text);
            foreach (var job in _gate.Opening.Jobs) _save.SetFlag(job.Gift.ReceivedFlags.Single(), true);
            yield return null;
            StringAssert.Contains("launch", note.Text);
            _save.Current.RepairedBoats.Add(_rules.DoryId);
            _save.SetFlag(SlipDoryStory.OnTheSlipFlag, true);
            director.OnBoatRepaired(new BoatRepaired(_rules.DoryId, 0));
            yield return null;
            StringAssert.Contains("launch", note.Text);
            _save.SetFlag(SlipDoryStory.OnTheSlipFlag, false);
            yield return null;
            StringAssert.Contains("Keep a fish", note.Text);
            StringAssert.Contains(KeyNames.Space, note.Text);
            _save.SetFlag(IslandWeekFactRecorder.FishFromDoryKey, true);
            director.OnCatchLanded(default);
            yield return null;
            StringAssert.Contains("Basil's pots", note.Text);
            _save.SetFlag(_gate.Opening.PotsGivenFlag, true);
            yield return null;
            StringAssert.Contains("band", note.Text);
            StringAssert.DoesNotContain("Basil", note.Text);
            _clock.Day = _rules.EarliestDay - 1;
            yield return null;
            Assert.AreEqual(_gate.AllHoldNote, note.Text);
            _save.SetFlag(_gate.SetsFlag, true);
            yield return null;
            Assert.IsFalse(note.IsShowing);
        }

        void AssertTheWallsStand()
        {
            _weather.Step();
            Assert.IsNotNull(_weather.Standing, "a wall stands where he is");
            Assert.Greater(_weather.Look01, 0f, "and its weather is over him");
            Assert.IsTrue(LocalWeather.Active, "laid over the look");
            foreach (CampaignBarrierDef wall in Walls().Where(w => w.RegionId == Region))
                Assert.IsTrue(CampaignBarrierDirector.Stands(wall), wall.Id);
        }

        [UnityTest]
        public IEnumerator DayFiveBeforeLanding_ShowsTheTwoInvitationsAndKeepsTheFishingTask()
        {
            _clock.Day = 4;
            _save.Current.OnboardingFlags.RemoveAll(f => f.Key == IslandWeekFactRecorder.FishFromDoryKey);
            var director = Spawn("Tasks").AddComponent<OnboardingDirector>();
            string note = director.GateNote();
            var rows = QuestPanelLayout.Rows(note);
            foreach (var job in Resources.LoadAll<IslandErrandDef>("IslandErrands"))
                Assert.AreEqual(!job.NeedsLanding && !job.HighWaterOnly, rows.Contains(job.OfferNote),
                    job.Id + " at 19:00, after the slip shift");
            Assert.IsTrue(_gate.TryNote(_rules.FishFromDoryTextKey, out var fish));
            StringAssert.Contains(fish.TaskNote, string.Join(" ", rows));
            yield return null;
        }

        [UnityTest]
        public IEnumerator IgnoreAllFourOffers_AndStillHearHerWordOnDaySeven()
        {
            var director = Spawn("Tasks").AddComponent<OnboardingDirector>();
            var jobs = Resources.LoadAll<IslandErrandDef>("IslandErrands");
            Assert.AreEqual(4, jobs.Length);
            foreach (int day in new[] { 5, 6 })
            {
                _clock.Day = day - 1;
                string note = director.GateNote();
                foreach (var job in jobs)
                {
                    if (job.HighWaterOnly) StringAssert.DoesNotContain(job.OfferNote, note);
                    else StringAssert.Contains(job.OfferNote, note);
                }
                Assert.IsFalse(DemoWeek.Ended);
                yield return null;
            }

            _clock.Day = _rules.EarliestDay - 1;
            Assert.AreEqual(_gate.AllHoldNote, director.GateNote());
            Assert.IsTrue(_interactor.BeginInteract());
            yield return null;
            yield return HearItOut(new List<string>());
            yield return null;
            Assert.IsTrue(_save.GetFlag(DemoWeek.EndedKey));
            Assert.IsTrue(DemoClosingCard.IsOpen);
            Assert.AreEqual(1, _ended);
            foreach (var job in jobs)
            {
                Assert.IsFalse(job.Accepted(_save));
                Assert.IsFalse(_save.GetFlag(job.Arrangement != null ? job.Arrangement.PotsGivenFlag : job.DoneFlag));
            }
        }

        [UnityTest]
        public IEnumerator InTheDemo_WithNoFerry_HerEveningWordEndsTheWeek_TheCardComesUp_AndGoesBackToTheTitle()
        {
            Assert.AreSame(_save, GameServices.Save, "the fixture save, never a file");
            AssertTheWallsStand();

            Assert.IsTrue(_interactor.BeginInteract(), "she is in reach and has something to say");
            yield return null;
            Assert.IsTrue(_presenter.IsShowing, "her ordinary speech bubble");
            Assert.IsFalse(_save.GetFlag(_gate.SetsFlag), "not while she is still speaking");
            Assert.IsFalse(DemoClosingCard.IsOpen);

            var heard = new List<string>();
            yield return HearItOut(heard);
            string all = string.Join(" ", heard);
            foreach (string line in _gate.DemoWord.FirstLines)
                StringAssert.Contains(Flat(line), all, "the demo's word, the gate's own lines");

            Assert.IsTrue(_save.GetFlag(_gate.SetsFlag), "heard out, the word is in the save");
            Assert.AreEqual(1, _save.Writes[_gate.SetsFlag]);
            Assert.IsTrue(_save.GetFlag(DemoWeek.EndedKey), "and so is the ending");
            Assert.AreEqual(1, _ended, "raised once");
            Assert.IsTrue(DemoWeek.Ended);

            yield return null;
            Assert.IsTrue(DemoClosingCard.IsOpen, "the closing card is up");
            Assert.IsTrue(ShellPause.IsPaused, "over a stopped world");
            Assert.IsTrue(InteractionGate.IsBlocked, "that takes no other input");
            var card = Object.FindFirstObjectByType<DemoClosingCard>();
            var labels = card.GetComponentsInChildren<UnityEngine.UI.Text>(true);
            string[] shown = labels.Select(t => t.text).ToArray();
            CollectionAssert.Contains(shown, ShellStrings.DemoEndTitle);
            CollectionAssert.Contains(shown, ShellStrings.DemoEndLine1);
            CollectionAssert.Contains(shown, ShellStrings.DemoEndLine2);
            var firstLine = labels.Single(t => t.text == ShellStrings.DemoEndLine1);
            var nextLine = labels.Single(t => t.text == ShellStrings.DemoEndLine2);
            Assert.LessOrEqual(nextLine.rectTransform.anchoredPosition.y,
                               firstLine.rectTransform.anchoredPosition.y - firstLine.preferredHeight,
                               "The second sentence must clear the whole first sentence.");
            foreach (var paragraph in card.GetComponentsInChildren<UnityEngine.UI.Text>())
            {
                if (paragraph.text != ShellStrings.DemoEndLine1 && paragraph.text != ShellStrings.DemoEndLine2)
                    continue;
                Assert.LessOrEqual(paragraph.preferredHeight, paragraph.rectTransform.rect.height,
                    "The closing copy must fit above the next paragraph or button: " + paragraph.text);
            }

            // The weather stays: in the demo no way off the island ever opens.
            foreach (CampaignBarrierDef wall in Walls().Where(w => w.RegionId == Region))
                Assert.IsTrue(CampaignBarrierDirector.Stands(wall), wall.Id);

            // Its one button: the card comes down and the way on is taken, once.
            var leave = card.GetComponentsInChildren<UnityEngine.UI.Button>(true).Single();
            leave.onClick.Invoke();
            Assert.IsFalse(leave.gameObject.activeSelf);
            Assert.IsTrue(card.GetComponentsInChildren<UnityEngine.UI.Text>()
                .Any(t => t.enabled && t.text == ShellStrings.DemoReturning));
            Assert.IsTrue(ShellPause.IsPaused);
            Assert.IsTrue(InteractionGate.IsBlocked);
            leave.onClick.Invoke(); // two submit events in one frame must still mean one return
            yield return null;
            Assert.IsTrue(DemoClosingCard.IsOpen, "allow the render queue to present the feedback");
            for (int frame = 0; frame < 4 && DemoClosingCard.IsOpen; frame++) yield return null;
            Assert.IsFalse(DemoClosingCard.IsOpen, "the card is down");
            Assert.IsFalse(ShellPause.IsPaused, "the clock is handed back");
            Assert.IsFalse(InteractionGate.IsBlocked);
            Assert.AreEqual(1, _toTitle, "and back to the title");

            // Talking to her again: one line more, no second word, no second ending.
            Assert.IsTrue(_interactor.BeginInteract());
            yield return null;
            heard.Clear();
            yield return HearItOut(heard);
            all = string.Join(" ", heard);
            StringAssert.DoesNotContain(Flat(_gate.DemoWord.FirstLines[1]), all, "the word is said once");
            StringAssert.Contains(Flat(_islander.Dialogue.Lines(true)[0]), all, "her ordinary talk");
            StringAssert.Contains(Flat(_gate.DemoAfterLine), all);
            yield return null;
            Assert.AreEqual(1, _save.Writes[_gate.SetsFlag], "set once");
            Assert.AreEqual(1, _ended, "ended once");
            Assert.IsFalse(DemoClosingCard.IsOpen, "the card is not replayed");
        }

        [UnityTest]
        public IEnumerator InTheFullGame_HerEveningWordIsGiven_AndNothingEnds()
        {
            DemoBuild.Override = false;

            Assert.IsTrue(_interactor.BeginInteract());
            yield return null;
            var heard = new List<string>();
            yield return HearItOut(heard);
            string all = string.Join(" ", heard);
            foreach (string line in _gate.Word.FirstLines)
                StringAssert.Contains(Flat(line), all, "the full game's word");

            yield return null;
            Assert.IsTrue(_save.GetFlag(_gate.SetsFlag), "the word is given");
            Assert.AreEqual(0, _ended, "nothing ends");
            Assert.IsFalse(DemoClosingCard.IsOpen, "no card");
            Assert.IsFalse(ShellPause.IsPaused, "the world runs on");
            Assert.IsFalse(_save.Writes.ContainsKey(DemoWeek.EndedKey));
            Assert.AreEqual(0, _toTitle);

            Assert.IsTrue(_interactor.BeginInteract(), "asking again while passage is pending");
            yield return null;
            Assert.IsTrue(_presenter.IsShowing);
            Assert.IsTrue(_presenter.BubbleIsVisible, "the reminder uses the ordinary bubble");
            Assert.IsNotNull(_presenter.SpeakerAnchor, "anchored to the islander");
            heard.Clear();
            yield return HearItOut(heard);
            all = string.Join(" ", heard);
            StringAssert.Contains(Flat(_islander.Dialogue.Lines(true)[0]), all, "her ordinary talk comes first");
            string reminder = Flat(_gate.PendingDialogue.FirstLines.Single());
            Assert.AreEqual(1, heard.Count(line => line == reminder), "one added line");
            Assert.AreEqual(1, _save.Writes[_gate.SetsFlag], "no second word");
            Assert.IsFalse(_save.GetFlag(_gate.PendingUntilFlag), "talk never opens passage");

            _clock.Hour = 22f;
            Assert.IsTrue(RestSaveResponder.Fulfil(new RestSaveRequested("fixture bed")).Ok);
            Assert.AreEqual(1, _save.Saves, "the sleep was kept before passage opened");
            foreach (CampaignBarrierDef wall in Walls().Where(w => w.RegionId == Region))
                Assert.IsFalse(CampaignBarrierDirector.Stands(wall), wall.Id);
            Assert.IsTrue(_interactor.BeginInteract());
            yield return null;
            heard.Clear();
            yield return HearItOut(heard);
            all = string.Join(" ", heard);
            StringAssert.DoesNotContain(reminder, all);
            StringAssert.Contains(Flat(_islander.Dialogue.Lines(true)[0]), all);
            Assert.AreEqual(1, _save.Writes[_gate.SetsFlag]);
            Assert.AreEqual(1, _save.Writes[_gate.PendingUntilFlag]);
            Assert.AreEqual(0, _ended);
            Assert.IsFalse(DemoClosingCard.IsOpen);
        }

        [UnityTest]
        public IEnumerator WalkingAwayFromTheWord_LeavesItToBeHeard()
        {
            Assert.IsTrue(_interactor.BeginInteract());
            yield return null;
            Assert.IsTrue(_presenter.IsShowing);

            _presenter.Close();                 // he walked off mid-word
            yield return null;
            Assert.IsFalse(_save.GetFlag(_gate.SetsFlag), "a word he did not hear out is not given");
            Assert.AreEqual(0, _ended);
            Assert.IsFalse(DemoClosingCard.IsOpen);

            Assert.IsTrue(_interactor.BeginInteract(), "and she will say it again");
            yield return null;
            var heard = new List<string>();
            yield return HearItOut(heard);
            StringAssert.Contains(Flat(_gate.DemoWord.FirstLines[0]), string.Join(" ", heard));
            Assert.IsTrue(_save.GetFlag(_gate.SetsFlag));
            Assert.AreEqual(1, _ended);
        }

        [UnityTest]
        public IEnumerator BeforeEvening_SheAsksHimBack_AndNothingEnds()
        {
            _clock.Hour = 11f;
            _save.SetFlag(_islander.Dialogue.ConditionalFlag, true);
            _save.Current.OwnedLicenses.Add(_gate.Opening.ShellfishLicenceId);

            Assert.IsTrue(_interactor.BeginInteract());
            yield return null;
            var heard = new List<string>();
            yield return HearItOut(heard);
            string all = string.Join(" ", heard);

            StringAssert.Contains("put that dory right", all);
            Assert.IsFalse(Regex.IsMatch(all, "sign for|buy|cross|shipwright|sail|nine mile|coddle", RegexOptions.IgnoreCase), all);
            StringAssert.Contains(Flat(_gate.OutsideHoursLine), all, "come back this evening");
            StringAssert.Contains(Flat(_islander.Dialogue.Lines(true)[0]), all, "after her ordinary talk");
            Assert.IsFalse(_save.Writes.ContainsKey(_gate.SetsFlag));
            Assert.AreEqual(0, _ended);
            Assert.IsFalse(DemoClosingCard.IsOpen);
        }

        [UnityTest]
        public IEnumerator ADayEarly_SheSaysWhatIsStillToDo_AndTheWallsStand()
        {
            _clock.Day = _rules.EarliestDay - 2;

            Assert.IsTrue(_interactor.BeginInteract());
            yield return null;
            var heard = new List<string>();
            yield return HearItOut(heard);
            string all = string.Join(" ", heard);

            Assert.IsTrue(_gate.TryNote(_rules.DayReachedTextKey, out StoryGateNote note));
            StringAssert.Contains(Flat(note.SpokenHint), all, "one line about the first thing missing");
            StringAssert.Contains(Flat(_islander.Dialogue.Lines(true)[0]), all, "after her ordinary talk");
            Assert.IsFalse(_save.GetFlag(_gate.SetsFlag));
            Assert.IsFalse(_save.Writes.ContainsKey(_gate.SetsFlag));
            Assert.AreEqual(0, _ended);
            AssertTheWallsStand();
        }

        [UnityTest]
        public IEnumerator AnOlderSave_HearsOnlyHerOrdinaryTalk_AndMeetsNoWeather()
        {
            // The same progressed save without the first-week key: the save a player had before. Older
            // saves belong to the full game; the demo has its own save slot and holds every wall for good.
            DemoBuild.Override = false;
            _save.Current.OnboardingFlags.RemoveAll(f => f.Key == _gate.LiveWhileFlag);

            _weather.Step();
            Assert.IsNull(_weather.Standing, "no wall for a save that never started the week");
            Assert.IsFalse(LocalWeather.Active);

            Assert.IsTrue(_interactor.BeginInteract());
            yield return null;
            var heard = new List<string>();
            yield return HearItOut(heard);
            string all = string.Join(" ", heard);
            StringAssert.DoesNotContain(Flat(_gate.DemoWord.FirstLines[1]), all);
            StringAssert.DoesNotContain(Flat(_gate.OutsideHoursLine), all);
            foreach (StoryGateNote note in _gate.Notes)
                StringAssert.DoesNotContain(Flat(note.SpokenHint), all);
            Assert.IsFalse(_save.Writes.ContainsKey(_gate.SetsFlag), "and nothing is written for the gate");
            Assert.AreEqual(0, _ended);

            DemoBuild.Override = true;
            AssertTheWallsStand(); // the demo keeps its exits closed whatever the save holds
        }
    }
}
#endif
