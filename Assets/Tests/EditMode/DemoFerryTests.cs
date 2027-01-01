using System;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The demo goes on until the player goes aboard.</b> Where the ferry stands, the islander's word ends
    /// nothing; she is mended by the date alone; she is boarded in her hours, "no" first; and going aboard
    /// writes the game once and nothing after it, so it opens again on that morning and can be ended again.
    /// While the switch is off none of it is there and the demo ends at the word.
    /// </summary>
    public class DemoFerryTests
    {
        private const string FerryPath = "Assets/_Project/Data/Resources/DemoFerry.asset";
        private const string GatePath = "Assets/_Project/Data/Resources/StoryGates/StPetersWeather.asset";
        private const string RulesPath = "Assets/_Project/Data/Resources/IslandWeek.asset";

        private DemoFerryDef _shipped, _ferry;
        private StoryGateDef _gate;
        private IslandWeekRulesDef _rules;
        private StoryGateTests.FlagSave _save;
        private StoryGateTests.FixedClock _clock;
        private SaveFlagStore _flags;
        private GameObject _host;
        private FerryBoarding _place;
        private int _ended, _sailed;
        private string _told;

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            ShellFlow.Reset();
            InteractionGate.Reset();
            InteractActorProbe.Reset();
            InteractChooser.Reset();
            _shipped = AssetDatabase.LoadAssetAtPath<DemoFerryDef>(FerryPath);
            _ferry = Object.Instantiate(_shipped);
            _ferry.Stands = true;
            DemoFerry.Load(_ferry);
            DemoBuild.Override = true;
            DemoWeek.IsHost = null;
            DemoWeek.Listen();

            _gate = AssetDatabase.LoadAssetAtPath<StoryGateDef>(GatePath);
            _rules = AssetDatabase.LoadAssetAtPath<IslandWeekRulesDef>(RulesPath);
            _save = new StoryGateTests.FlagSave { Current = StoryGateTests.WeekSave(_gate, _rules, IslandWeekFact.All) };
            GameServices.Save = _save;
            GameServices.IslandWeek = new IslandWeekProgress(_rules);
            _clock = new StoryGateTests.FixedClock { Day = 6 };
            GameServices.Clock = _clock;
            _flags = new SaveFlagStore();
            StoryGates.Load(_gate);
            StoryGates.ListenForMorning();
            EventBus.Publish(new GameLoaded());

            _host = new GameObject("Boarding");
            _place = _host.AddComponent<FerryBoarding>();
            _place.OnRegion(new RegionReported(_ferry.RegionId));
            _ended = _sailed = 0;
            _told = null;
            EventBus.Subscribe<DemoEnded>(OnEnded);
            EventBus.Subscribe<DevNotice>(OnTold);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<DemoEnded>(OnEnded);
            EventBus.Unsubscribe<DevNotice>(OnTold);
            InteractChooser.Reset();
            InteractionGate.Reset();
            Object.DestroyImmediate(_host);
            DemoFerry.Load(null);
            Object.DestroyImmediate(_ferry);
            StoryGates.Load(null);
            DemoBuild.Override = null;
            DemoWeek.IsHost = null;
            GameServices.Reset();
            ShellFlow.Reset();
        }

        private void OnEnded(DemoEnded e) { _ended++; if (e.Sailed) _sailed++; }
        private void OnTold(DevNotice n) => _told = n.Text;

        private InteractActor AtTheLanding => new InteractActor(_ferry.BoardAt, Vector2.up, InteractContext.OnFoot);
        private void Morning(int day, float hour = 7f) { _clock.Day = day - 1; _clock.Hour = hour; }

        // ---- the data -----------------------------------------------------------------------

        [Test]
        public void TheShippedFerry_IsWhole_AndSwitchedOff_UntilHerLandingIsBuilt()
        {
            Assert.IsNull(_shipped.ValidationError(), _shipped.ValidationError());
            Assert.IsFalse(_shipped.Stands, "nothing stands at the landing yet: turn it on with the landing");
            Assert.AreSame(_shipped, Resources.Load<DemoFerryDef>(DemoFerry.ResourceName), "where the game looks");
            Assert.LessOrEqual(QuestPanelLayout.Rows(_shipped.WaitsLine).Count, 1, "one row of the Tasks note");
            foreach (string line in _shipped.SceneLines.Concat(new[] { _shipped.CardTitle, _shipped.CardFirstLine,
                                                                       _shipped.CardSecondLine, _shipped.CardSavedLine }))
                Assert.LessOrEqual(line.Length, 80, line);
        }

        [Test]
        public void SwitchedOff_NothingIsThere_AndTheDemoEndsAtTheWord()
        {
            _ferry.Stands = false;
            _clock.Hour = 19f;
            Assert.IsFalse(DemoFerry.Stands);
            CollectionAssert.AreEqual(_gate.DemoWord.FirstLines, StoryGates.TalkWith(_gate.NpcId, _flags).Lines, "her word, as it was");
            Assert.IsTrue(StoryGates.Give(_gate, _flags));
            Assert.AreEqual(1, _ended);
            Assert.AreEqual(0, _sailed);
            Assert.IsTrue(DemoWeek.Ended);
            Assert.IsNull(StoryGates.FirstGiven(_flags), "and the note stays quiet after it");
            CollectionAssert.AreEqual(new[] { _gate.DemoAfterLine }, StoryGates.TalkWith(_gate.NpcId, _flags).Lines);

            Morning(8);
            Assert.IsFalse(_place.IsAvailable);
            Assert.IsFalse(DemoWeek.Board());
            Assert.AreEqual(1, _ended);
            Assert.IsFalse(DemoWeek.Sailing);
        }

        [Test]
        public void TheFullGame_HasNoFerryToBoard()
        {
            DemoBuild.Override = false;
            Morning(8);
            Assert.IsFalse(DemoFerry.Stands);
            Assert.IsFalse(_place.IsAvailable);
            Assert.IsFalse(DemoWeek.Board());
        }

        // ---- the word ends nothing ------------------------------------------------------------

        [Test]
        public void HerWord_TellsOfTheFerry_AndEndsNothing()
        {
            _clock.Hour = 19f;
            StoryGateTalk talk = StoryGates.TalkWith(_gate.NpcId, _flags);
            Assert.AreEqual(StoryGateTalkKind.Word, talk.Kind);
            CollectionAssert.AreEqual(_gate.DemoWord.FirstLines.Append(_ferry.WordLine), talk.Lines);
            Assert.IsTrue(StoryGates.Give(_gate, _flags));
            Assert.AreEqual(0, _ended);
            Assert.IsFalse(DemoWeek.Ended);
            Assert.IsFalse(_save.Writes.ContainsKey(DemoWeek.EndedKey));
            Assert.AreSame(_gate, StoryGates.FirstGiven(_flags));
        }

        [Test]
        public void AfterTheWord_HerLineComesOnceADay_AndTheMorningOpensNoPassage()
        {
            _save.Current.OnboardingFlags.Add(new SaveFlag(_gate.SetsFlag, true));
            for (int day = 8; day <= 14; day++)
            {
                Morning(day);
                StoryGateTalk talk = StoryGates.TalkWith(_gate.NpcId, _flags);
                CollectionAssert.AreEqual(new[] { _ferry.AfterWordLine }, talk.Lines, "day " + day);
                Assert.AreEqual(StoryGateTalkKind.Hint, StoryGates.TalkWith(_gate.NpcId, _flags).Kind, "not spent until heard");
                StoryGates.Heard(in talk);
                Assert.AreEqual(StoryGateTalkKind.Normal, StoryGates.TalkWith(_gate.NpcId, _flags).Kind, "once a day");
                EventBus.Publish(new SleepReachedMorning());
                Assert.IsFalse(_save.GetFlag(_gate.MorningSetsFlag), "the sea edges stay shut");
            }
            foreach (CampaignBarrierDef wall in Resources.LoadAll<CampaignBarrierDef>(CampaignBarrierDirector.ResourcesFolder))
                Assert.IsTrue(CampaignBarrierDirector.Stands(wall), wall.Id);
        }

        // ---- when she can be boarded -----------------------------------------------------------

        [TestCase(true)]
        [TestCase(false)]
        public void SheIsMendedByTheDateAlone_OnDaySeven_AndStillWaitsOnDayTwenty(bool doryMended)
        {
            _save.Current = doryMended ? StoryGateTests.WeekSave(_gate, _rules, IslandWeekFact.All) : SaveMigration.NewGame();
            Assert.AreEqual(doryMended, _save.Current.RepairedBoats.Contains(_rules.DoryId));
            Morning(6);
            Assert.IsFalse(_place.IsAvailable, "not before her day");
            Assert.IsFalse(DemoWeek.Board());
            foreach (int day in new[] { 7, 8, 13, 20 })
            {
                Morning(day);
                Assert.IsTrue(_place.IsAvailable, "day " + day);
                Assert.IsTrue(DemoFerry.BoardingNow, "day " + day);
            }
            Assert.IsTrue(DemoWeek.Board(), "day 20");
            Assert.AreEqual(1, _sailed);
            Assert.IsTrue(DemoWeek.Ended);
        }

        [TestCase(5.99f, false)]
        [TestCase(6f, true)]
        [TestCase(9.99f, true)]
        [TestCase(10f, false)]
        [TestCase(22f, false)]
        public void SheGoesOutOfAMorning_AndSaysSoAtOtherHours(float hour, bool asks)
        {
            Morning(9, hour);
            Assert.IsTrue(_place.IsAvailable, "the place is there all day");
            _place.Interact(AtTheLanding);
            Assert.AreEqual(asks, InteractChooser.IsOpen);
            Assert.AreEqual(asks ? _ferry.QuestionText : "", InteractChooser.Heading, "asked in the list itself");
            Assert.AreEqual(asks ? null : _ferry.OutsideHoursLine, _told, "a note only when no list is up to hide it");
            if (!asks) Assert.IsFalse(DemoWeek.Board(), "nor by any other way");
            Assert.AreEqual(0, _ended);
        }

        [Test]
        public void InAnotherRegion_ThePlaceIsNotThere()
        {
            Morning(8);
            _place.OnRegion(new RegionReported("region.somewhere_else"));
            Assert.IsFalse(_place.IsAvailable);
            _place.Interact(AtTheLanding);
            Assert.IsFalse(InteractChooser.IsOpen);
        }

        // ---- the question ----------------------------------------------------------------------

        [Test]
        public void TheQuestion_StartsOnNo_AndNoOrClosingItDoNothing()
        {
            Morning(8);
            _place.Interact(AtTheLanding);
            Assert.AreEqual(2, InteractChooser.Rows.Count);
            Assert.AreEqual(0, InteractChooser.Rows.Selected);
            Assert.AreEqual(_ferry.NoLabel, InteractChooser.Rows[0].Label);
            Assert.AreEqual(_ferry.YesLabel, InteractChooser.Rows[1].Label);
            Assert.IsTrue(InteractChooser.Confirm());
            Assert.IsFalse(InteractChooser.IsOpen);
            _place.Interact(AtTheLanding);
            InteractChooser.Cancel();
            Assert.AreEqual(0, _ended);
            Assert.AreEqual(0, _save.Saves);
            Assert.IsEmpty(_save.Writes);
            Assert.IsFalse(DemoWeek.Sailing);
        }

        [Test]
        public void Yes_EndsTheDemoOnce_AndSavesOnce()
        {
            Morning(8);
            _place.Interact(AtTheLanding);
            Assert.IsTrue(InteractChooser.Pick(1));
            Assert.AreEqual(1, _ended);
            Assert.AreEqual(1, _sailed);
            Assert.IsTrue(DemoWeek.Ended);
            Assert.AreEqual(1, _save.Saves);
            Assert.AreEqual(1, _save.Writes[DemoWeek.EndedKey]);
            Assert.IsFalse(_place.IsAvailable, "she has sailed");
            Assert.IsFalse(DemoWeek.Board(), "never twice in one sailing");
            Assert.AreEqual(1, _ended);
        }

        [Test]
        public void HerHoursRunningOutWhileTheQuestionIsOpen_LeaveThePlayerAshore()
        {
            Morning(8, 9.95f);
            _place.Interact(AtTheLanding);
            _clock.Hour = 10.01f;
            InteractChooser.Pick(1);
            Assert.AreEqual(0, _ended);
            Assert.AreEqual(0, _save.Saves);
        }

        // ---- the save --------------------------------------------------------------------------

        [Test]
        public void ARealSave_IsWrittenOnceAtYes_NeverInTheSceneNorOnQuitting_AndOpensThatMorningToSailAgain()
        {
            string path = Path.Combine(Path.GetTempPath(), "hh_ferry_" + Guid.NewGuid().ToString("N"), "fixture.json");
            Action<string> hook = SaveStore.BeforeReplaceForTests;
            var host = new GameObject("Save");
            host.SetActive(false);  // so Awake cannot open the player's own file
            try
            {
                var service = host.AddComponent<SaveService>();
                service.Open(path);
                GameServices.Save = service;
                Morning(9, 5f);
                service.Save();
                int version = service.Current.SchemaVersion, flags = service.Current.OnboardingFlags.Count;
                int writes = 0;
                SaveStore.BeforeReplaceForTests = p => { if (p == path) writes++; };

                Morning(9, 7f);
                double thatMorning = _clock.TotalSeconds;
                Assert.IsTrue(DemoWeek.Board());
                Assert.AreEqual(1, writes, "once, at yes");
                byte[] atYes = File.ReadAllBytes(path);

                Morning(9, 8f);
                service.Save();
                service.SetFlag("fixture.in_the_scene", true);
                using (service.DeferWrites()) service.Save();
                Call(service, "OnApplicationPause", true);
                Call(service, "OnApplicationQuit");
                Assert.AreEqual(1, writes, "nothing in the scene, nor on quitting");
                ShellFlow.QuitToTitle();
                Assert.AreEqual(1, writes, "nor on the way to the title");
                CollectionAssert.AreEqual(atYes, File.ReadAllBytes(path));
                ShellFlow.EnterTitle();
                Assert.IsFalse(DemoWeek.Sailing, "the title lets go of it");

                // The game is opened again.
                ShellFlow.Reset();
                service.Open(path);
                Assert.IsTrue(service.LoadedExistingSave);
                Assert.AreEqual(thatMorning, service.Current.GameTimeSeconds, 0.001, "the morning she was boarded");
                Assert.AreEqual(version, service.Current.SchemaVersion, "no new save format");
                Assert.AreEqual(flags + 1, service.Current.OnboardingFlags.Count, "one yes/no entry more");
                Assert.IsTrue(DemoWeek.Ended);
                Morning(9, 7.5f);
                Assert.IsTrue(_place.IsAvailable, "and she waits there again");
                Assert.IsTrue(DemoWeek.Board(), "to end it again");
                Assert.AreEqual(2, _sailed);
                Assert.AreEqual(2, writes);

                ShellFlow.Reset();
                Morning(9, 11f);
                service.Save();
                Assert.AreEqual(3, writes, "and after it a game played on is kept as ever");
            }
            finally
            {
                SaveStore.BeforeReplaceForTests = hook;
                Object.DestroyImmediate(host);
                string dir = Path.GetDirectoryName(path);
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
        }

        private static void Call(SaveService service, string method, params object[] args)
            => typeof(SaveService).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(service, args);

        [Test]
        public void AnOldSaveThatEndedAtTheWord_Opens_LivesOn_AndCanBoard()
        {
            _save.Current.OnboardingFlags.Add(new SaveFlag(_gate.SetsFlag, true));
            _save.Current.OnboardingFlags.Add(new SaveFlag(DemoWeek.EndedKey, true));
            _save.Current = SaveMigration.Migrate(SaveSerialization.FromJson(SaveSerialization.ToJson(_save.Current)));
            Morning(8);
            Assert.IsTrue(DemoWeek.Ended);
            Assert.AreSame(_gate, StoryGates.FirstGiven(_flags), "its note and book live on");
            Assert.IsTrue(DemoWeek.Board());
            Assert.AreEqual(1, _sailed);
            Assert.AreEqual(1, _save.Saves, "this morning is saved though the mark was there already");
        }

        // ---- more than one player (a rule only: there is no second player in the game yet) -------

        [Test]
        public void AGuestSeesTheEnding_AndWritesNothing()
        {
            DemoWeek.IsHost = () => false;
            Morning(8);
            Assert.IsTrue(DemoWeek.Board());
            Assert.AreEqual(1, _sailed);
            Assert.AreEqual(0, _save.Saves);
            Assert.IsEmpty(_save.Writes);
        }

        [TestCase(FerryAnswer.Yes, FerryAnswer.Yes, 0f, FerryDecision.Sail)]
        [TestCase(FerryAnswer.Yes, FerryAnswer.No, 0f, FerryDecision.Stay)]
        [TestCase(FerryAnswer.Yes, FerryAnswer.None, 29f, FerryDecision.Wait)]
        [TestCase(FerryAnswer.Yes, FerryAnswer.None, 30f, FerryDecision.Stay)]
        [TestCase(FerryAnswer.Yes, FerryAnswer.Yes, 31f, FerryDecision.Sail)]
        public void TwoPlayers_BothMustSayYes_AndSilenceIsNo(FerryAnswer one, FerryAnswer other, float waited, FerryDecision then)
        {
            Assert.AreEqual(then, DemoFerry.Decide(new[] { one, other }, waited, _shipped.AnswerSeconds));
            Assert.AreEqual(then, DemoFerry.Decide(new[] { other, one }, waited, _shipped.AnswerSeconds), "whoever asks");
        }

        [Test]
        public void OnePlayerAlone_NeedsNobodyElse_AndNobodyIsNobody()
        {
            Assert.AreEqual(FerryDecision.Sail, DemoFerry.Decide(new[] { FerryAnswer.Yes }, 0f, 30f));
            Assert.AreEqual(FerryDecision.Stay, DemoFerry.Decide(new FerryAnswer[0], 0f, 30f));
        }
    }
}
