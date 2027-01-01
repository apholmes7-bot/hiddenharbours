#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using HiddenHarbours.Core;
using HiddenHarbours.UI;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>The same evening where the ferry stands: the word ends nothing, the note and the bedtime book go
    /// on every day after it, and the demo ends when the player goes aboard, on whatever morning that is.</summary>
    public partial class StoryGatePlayTests
    {
        sealed class Tide : IEnvironmentService
        {
            const double Cycle = GameConfig.DefaultSecondsPerDay * 12.4 / 24.0;
            public int WorldSeed => 7;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => default;
            public float TideHeightAt(double t) => Mathf.Sin((float)(t / Cycle * 2.0 * System.Math.PI));
        }

        sealed class Purse : IWallet
        {
            public int Money { get; set; }
            public void Add(int amount) => Money += amount;
            public bool TrySpend(int amount) => false;
        }

        DemoFerryDef TheFerryStands()
        {
            var ferry = Object.Instantiate(Resources.Load<DemoFerryDef>(DemoFerry.ResourceName));
            _spawned.Add(ferry);
            ferry.Stands = true;
            DemoFerry.Load(ferry);
            return ferry;
        }

        string Words(GameObject under) => string.Join(" ", under.GetComponentsInChildren<Text>().Select(t => Flat(t.text)));

        [UnityTest]
        public IEnumerator WhereTheFerryStands_HerWordEndsNothing_AndTheNoteAndTheBookGoOnEveryDay()
        {
            DemoFerryDef ferry = TheFerryStands();
            var config = ScriptableObject.CreateInstance<GameConfig>();
            _spawned.Add(config);
            GameServices.Config = config;
            GameServices.Environment = new Tide();
            GameServices.Wallet = new Purse { Money = 137 };
            var note = Spawn("Tasks").AddComponent<OnboardingDirector>().GetComponent<QuestPanelPresenter>();
            yield return null;
            StringAssert.Contains(Flat(_gate.AllHoldNote), Flat(note.Text));
            StringAssert.Contains(ferry.WaitsLine, note.Text, "on her day, whoever has or has not heard the word");

            Assert.IsTrue(_interactor.BeginInteract());
            yield return null;
            var heard = new List<string>();
            yield return HearItOut(heard);
            StringAssert.Contains(Flat(ferry.WordLine), string.Join(" ", heard));
            yield return null;
            Assert.IsTrue(_save.GetFlag(_gate.SetsFlag), "the word is given");
            Assert.AreEqual(0, _ended, "and the demo goes on");
            Assert.IsFalse(DemoClosingCard.IsOpen);
            Assert.IsFalse(ShellPause.IsPaused);

            for (int day = 7; day <= 14; day++)
            {
                _clock.Day = day - 1;
                foreach (float hour in new[] { 7f, 15f, 21f })
                {
                    if (day == 7 && hour < 19f) continue;
                    _clock.Hour = hour;
                    yield return null;
                    string when = $"day {day}, {hour} h: {note.Text}";
                    StringAssert.Contains("low water", note.Text, when);
                    Assert.AreEqual(day == 7, note.Text.Contains(ferry.WaitsLine), when);
                    Assert.LessOrEqual(QuestPanelLayout.Rows(note.Text).Count, QuestPanelLayout.MaxLines, when);
                }

                string everyday = note.Text;
                EventBus.Publish(new SleepFlowChanged(SleepPhase.Choosing, 8f, 1f, 12f, 0d, _clock.TotalSeconds + 100d));
                StringAssert.Contains("137", note.Text, "the money, day " + day);
                StringAssert.Contains("low water", note.Text, "the tide, day " + day);
                StringAssert.EndsWith(ferry.WaitsLine, note.Text, "the last line, day " + day);
                StringAssert.DoesNotContain("Ginny at her cottage", Flat(note.Text), "nothing asks for the word again");
                EventBus.Publish(new SleepFlowChanged(SleepPhase.Awake, 0f, 0f, 0f, 0d, 0d));
                Assert.AreEqual(everyday, note.Text, "the note comes back");
            }
            AssertTheWallsStand();
            Assert.AreEqual(0, _ended);
        }

        [UnityTest]
        public IEnumerator OnDayTwenty_GoingAboard_ShowsOneStillScene_ThenHerCard_ThenTheTitle([Values(true, false)] bool doryMended)
        {
            DemoFerryDef ferry = TheFerryStands();
            if (!doryMended) _save.Current.RepairedBoats.Clear();
            _clock.Day = 19;
            _clock.Hour = 8f;
            var place = Spawn("Boarding").AddComponent<FerryBoarding>();
            place.OnRegion(new RegionReported(Region));
            _player.position = ferry.BoardAt;
            var actor = new InteractActor(ferry.BoardAt, Vector2.up, InteractContext.OnFoot);
            CollectionAssert.Contains(Interactables.Active.ToArray(), place, "the interact button finds it like any other thing");
            yield return null;

            place.Interact(actor);
            Assert.IsTrue(InteractChooser.IsOpen);
            Assert.IsTrue(InteractChooser.Pick(1));
            Assert.AreEqual(1, _ended);
            Assert.AreEqual(1, _save.Saves, "saved once, at yes");
            Assert.IsTrue(DemoClosingCard.SceneShowing, "the scene first");
            Assert.IsTrue(ShellPause.IsPaused);
            GameObject card = GameObject.Find("DemoClosingCard");
            foreach (string line in ferry.SceneLines) StringAssert.Contains(Flat(line), Words(card));
            StringAssert.DoesNotContain(ferry.CardTitle, Words(card));

            // The press that said yes does not skip it; a later one does.
            ExecuteEvents.Execute(EventSystem.current.currentSelectedGameObject, new BaseEventData(EventSystem.current),
                                  ExecuteEvents.submitHandler);
            Assert.IsTrue(DemoClosingCard.SceneShowing, "not in the same moment");
            yield return new WaitForSecondsRealtime(ferry.SkipAfterSeconds + 0.2f);
            Assert.IsTrue(DemoClosingCard.SceneShowing);
            ExecuteEvents.Execute(EventSystem.current.currentSelectedGameObject, new BaseEventData(EventSystem.current),
                                  ExecuteEvents.submitHandler);
            yield return null;
            Assert.IsFalse(DemoClosingCard.SceneShowing);
            Assert.IsTrue(DemoClosingCard.IsOpen);
            string words = Words(card);
            foreach (string line in new[] { ferry.CardTitle, ferry.CardFirstLine, ferry.CardSecondLine, ferry.CardSavedLine })
                StringAssert.Contains(Flat(line), words);
            StringAssert.DoesNotContain(ShellStrings.DemoEndTitle, words, "it no longer speaks of a first week");
            StringAssert.DoesNotContain(ShellStrings.DemoEndLine1, words);

            var leave = card.GetComponentsInChildren<Button>().Single();
            leave.onClick.Invoke();
            for (int i = 0; i < 10 && _toTitle == 0; i++) yield return null;
            Assert.AreEqual(1, _toTitle);
            Assert.IsFalse(DemoClosingCard.IsOpen);
            Assert.IsFalse(ShellPause.IsPaused);
            Assert.AreEqual(1, _save.Saves, "and nothing written since");
        }

        [UnityTest]
        public IEnumerator TheScenePassesByItself()
        {
            DemoFerryDef ferry = TheFerryStands();
            ferry.StillSeconds = 0.5f;
            _clock.Hour = 8f;
            Assert.IsTrue(DemoWeek.Board());
            Assert.IsTrue(DemoClosingCard.SceneShowing);
            yield return new WaitForSecondsRealtime(0.8f);
            yield return null;
            Assert.IsFalse(DemoClosingCard.SceneShowing);
            Assert.IsTrue(DemoClosingCard.IsOpen, "the card waits for the player");
        }
    }
}
#endif
