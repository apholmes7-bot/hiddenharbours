using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.Core;
using HiddenHarbours.UI;
using HiddenHarbours.Tests.Support;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// The way into the game with a gamepad and nothing else: the title page, the character and her name, the
    /// captain's talk, the lesson's rod, a fish, the ice, and home to the wharf. No mouse exists for these cases to
    /// touch, and a key only in the one that says so: every other press is the virtual pad's.
    /// </summary>
    public class GamepadOpeningPlayTests
    {
        private Gamepad _pad;
        private Keyboard _keys;
        private GamepadState _now;
        private InputSettings _was, _test;
        private string _path, _previousPath, _hint;
        private bool _intoHisBucket;
        private SaveService _save;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _previousPath = System.Environment.GetEnvironmentVariable(SaveStore.TestRunSaveVariable);
            Assert.IsNotEmpty(_previousPath, "the test runner must redirect saves before the fixture starts");
            _path = Path.Combine(Path.GetTempPath(), "hh_pad_opening_" + System.Guid.NewGuid().ToString("N"), "fixture.json");
            System.Environment.SetEnvironmentVariable(SaveStore.TestRunSaveVariable, _path);
            _save = Object.FindAnyObjectByType<SaveService>();
            Assert.IsNotNull(_save);
            _save.Open(_path);
            GameServices.Save = _save;
            _was = InputSystem.settings;
            _test = Object.Instantiate(_was);
            _test.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            _test.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = _test;
            _pad = InputSystem.AddDevice<Gamepad>();
            _pad.MakeCurrent();
            _now = default;
            _hint = null;
            _intoHisBucket = false;
            EventBus.Subscribe<ArrivalLessonHint>(OnHint);
            EventBus.Subscribe<DevNotice>(OnNotice);
            _said.Clear();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = 0f;
            EventBus.Unsubscribe<ArrivalLessonHint>(OnHint);
            EventBus.Unsubscribe<DevNotice>(OnNotice);
            InputSystem.RemoveDevice(_pad);
            if (_keys != null) InputSystem.RemoveDevice(_keys);
            _keys = null;
            InputSystem.settings = _was;
            Object.Destroy(_test);
            ActiveControlDevice.Reset();
            ShellPause.Resume();
            ShellRestart.DestroyPersistentCore();
            yield return null;
            var empty = SceneManager.CreateScene("AfterPadOpening" + Time.frameCount);
            SceneManager.SetActiveScene(empty);
            foreach (string name in new[] { "EastWater", "StPeters" })
            {
                Scene scene = SceneManager.GetSceneByName(name);
                if (scene.IsValid() && scene.isLoaded) yield return SceneSettle.Unload(scene);
            }
            GameServices.Reset();
            ShellFlow.Reset();
            InteractionGate.Reset();
            System.Environment.SetEnvironmentVariable(SaveStore.TestRunSaveVariable, _previousPath);
            if (_save != null) { _save.Open(_previousPath); GameServices.Save = _save; }
        }

        private void OnHint(ArrivalLessonHint h) => _hint = h.Text;
        private readonly System.Collections.Generic.List<string> _said = new();
        private void OnNotice(DevNotice n) => _said.Add(n.Text);

        private void Send() => InputSystem.QueueStateEvent(_pad, _now);

        private static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

        private IEnumerator Press(GamepadButton button)
        {
            _now = _now.WithButton(button);
            Send();
            yield return Frames(2);
            _now = _now.WithButton(button, false);
            Send();
            yield return Frames(3);
        }

        private IEnumerator TitleToCreator()
        {
            ShellRestart.DestroyPersistentCore();
            yield return null;
            yield return SceneSettle.Load("StPeters", LoadSceneMode.Single);
            yield return Frames(5);
            Assert.IsTrue(ShellFlow.AtTitle);
            Send();
            yield return Frames(2);
            yield return Press(GamepadButton.South);
            double end = Time.realtimeSinceStartupAsDouble + 60d;
            while (CharacterCreatorOpener.Model == null || !CharacterCreatorOpener.Model.IsOpen)
            {
                Assert.Less(Time.realtimeSinceStartupAsDouble, end, "A on the title page did not begin a new game");
                yield return null;
            }
            yield return Frames(20);
        }

        private IEnumerator FocusOn(int row)
        {
            CharacterCreatorModel model = CharacterCreatorOpener.Model;
            for (int i = 0; i < 40 && model.FocusRow != row; i++) yield return Press(GamepadButton.DpadDown);
            Assert.AreEqual(row, model.FocusRow, "the d-pad reaches the row");
        }

        private IEnumerator NameHerAndGoOn()
        {
            CharacterCreatorModel model = CharacterCreatorOpener.Model;
            yield return FocusOn(model.NameRow);
            yield return Press(GamepadButton.South);
            Assert.IsTrue(model.NameEditing, "A opens the letters");
            string before = model.Name;
            yield return Press(GamepadButton.South);
            yield return Press(GamepadButton.DpadRight);
            yield return Press(GamepadButton.South);
            Assert.AreNotEqual(before, model.Name, "A writes a letter");
            yield return Press(GamepadButton.Start);
            Assert.IsFalse(model.NameEditing, "Start finishes the name");
            for (int i = 0; i < model.TraitPicks.Required; i++)
            {
                yield return FocusOn(model.TraitRow + i);
                yield return Press(GamepadButton.South);
            }
            yield return FocusOn(model.ConfirmRow);
            yield return Press(GamepadButton.South);
            yield return Frames(5);
            Assert.IsFalse(model.IsOpen, "A on the last row is done: " + model.Refusal);
        }

        [UnityTest, Timeout(300_000)]
        public IEnumerator TitleCharacterAndName()
        {
            yield return TitleToCreator();
            yield return NameHerAndGoOn();
            Assert.AreEqual(ControlDevice.Gamepad, ActiveControlDevice.Current);
        }

        /// <summary>Whoever goes on pressing E while the fish is in hand still sees it go on the ice.</summary>
        [UnityTest, Timeout(300_000)]
        public IEnumerator TheLessonsFish_WithTheKeyPressedOverAndOver()
        {
            yield return LessonToTheIce(byKey: true);
        }

        /// <summary>However the fish came into the player's own bucket, the lesson has it out again and onto the ice.</summary>
        [UnityTest, Timeout(300_000)]
        public IEnumerator TheLessonsFish_OutOfHisOwnBucketAgain()
        {
            _intoHisBucket = true;
            yield return LessonToTheIce(byKey: false);
            Assert.IsFalse(_intoHisBucket, "the fish was put in his bucket on the way");
        }

        private IEnumerator PressE()
        {
            _keys ??= InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(_keys, new KeyboardState(Key.E));
            yield return Frames(2);
            InputSystem.QueueStateEvent(_keys, new KeyboardState());
            yield return Frames(3);
        }

        [UnityTest, Timeout(600_000)]
        public IEnumerator TheLessonsFish_AndHomeToTheWharf()
        {
            yield return LessonToTheIce(byKey: false);

            float until = Time.time + 900f;
            var switcher = Object.FindFirstObjectByType<HiddenHarbours.Player.ControlSwitcher>();
            while (Time.time < until && !(SceneManager.GetActiveScene().name == "StPeters" && !GameServices.OpeningCinematicRunning
                   && !(ArrivalOpening.SeaJourney != null && ArrivalOpening.SeaJourney.IsAtSea)
                   && switcher != null && switcher.isActiveAndEnabled && switcher.Mode == ControlMode.OnFoot))
            {
                if (SceneManager.GetActiveScene().name == "StPeters") yield return Press(GamepadButton.South);
                yield return Frames(10);
                if (switcher == null) switcher = Object.FindFirstObjectByType<HiddenHarbours.Player.ControlSwitcher>();
            }
            Assert.AreEqual("StPeters", SceneManager.GetActiveScene().name, "home to St Peters");
            Assert.IsTrue(switcher != null && switcher.Mode == ControlMode.OnFoot, "and ashore on his own feet");
            Vector2 at = GameServices.PlayerTransform.position;
            _now.leftStick = Vector2.down;
            Send();
            yield return Frames(45);
            _now.leftStick = Vector2.zero;
            Send();
            Debug.Log($"[pad opening] ashore at {at}, walked to {(Vector2)GameServices.PlayerTransform.position}");
            Assert.AreEqual(ControlDevice.Gamepad, ActiveControlDevice.Current);
        }

        private IEnumerator LessonToTheIce(bool byKey)
        {
            yield return TitleToCreator();
            CharacterCreatorOpener.Model.Cancel();   // the character has a case of its own
            Time.captureDeltaTime = 1f / 30f;
            yield return Frames(10);
            ArrivalOpening sea = ArrivalOpening.SeaJourney;
            Assert.IsNotNull(sea);
            float reach = GameServices.Config.PadRodReachMetres;
            Assert.Greater(reach, 0f);

            float until = Time.time + 400f;
            bool held = false, sawRod = false, sawCast = false, sawStow = false;
            int frame = 0;
            while (Time.time < until && sea != null && sea.Lesson != ArrivalOpening.LessonStep.Depart
                   && sea.Lesson != ArrivalOpening.LessonStep.None)
            {
                frame++;
                if (_intoHisBucket && GameServices.CatchHands is HiddenHarbours.Player.CarryHands hands && hands.TryPeekHand(out _))
                {
                    _intoHisBucket = false;
                    Assert.IsTrue(hands.TryGiveCatchTo(hands.GetComponent<HiddenHarbours.Player.ClamBucket>()), "into his own bucket");
                }
                sawRod |= _hint != null && _hint.Contains("Press A to take");
                sawCast |= _hint != null && _hint.Contains("Hold RT");
                sawStow |= _hint != null && _hint.Contains("Press A to put");
                if (sea.Instructor != null && sea.Instructor.IsShowing)
                {
                    _now.rightTrigger = 0f;
                    _now.rightStick = Vector2.zero;
                    yield return Press(GamepadButton.South);   // his lines, and "Head in", the first of his two rows
                    yield return Frames(6);
                    continue;
                }
                FishingState line = sea.Line;
                int lines = 0;
                foreach (var f in Object.FindObjectsByType<HiddenHarbours.Fishing.FishingController>(FindObjectsSortMode.None))
                    if (f.Phase != FishingPhase.Idle) lines++;
                Assert.LessOrEqual(lines, 1, "the lesson's line is the only one in the water");
                if (sea.Lesson == ArrivalOpening.LessonStep.Fishing)
                {
                    switch (line.Phase)
                    {
                        case FishingPhase.Idle: held = true; _now.rightStick = Vector2.zero; break;
                        case FishingPhase.WindBack:
                            // drawn west for a while, then only the button let go
                            _now.rightStick = Vector2.left;
                            held = frame % 40 < 30;
                            break;
                        case FishingPhase.Bite: held = !held; _now.rightStick = Vector2.zero; break;
                        case FishingPhase.FightDeep:
                        case FishingPhase.FightSurface:
                        case FishingPhase.Fighting: held = line.Tension01 < (held ? 0.5f : 0.2f); break;
                        default: held = false; _now.rightStick = Vector2.zero; break;
                    }
                    _now.rightTrigger = held ? 1f : 0f;
                    Send();
                    yield return null;
                }
                else
                {
                    _now.rightTrigger = 0f;
                    if (byKey && sea.Lesson == ArrivalOpening.LessonStep.Bucket) yield return PressE();
                    else yield return Press(GamepadButton.South);
                }
            }
            Assert.IsTrue(sawRod && sawCast && sawStow, $"the lesson names the pad's buttons (rod {sawRod}, cast {sawCast}, ice {sawStow}); last: {_hint}");
            Assert.AreEqual(1, sea.OnIce, "one fish on ice");
            Debug.Log($"[LessonWords] notices said during the lesson: {_said.Count}: {string.Join(" | ", _said)}");
            Assert.IsFalse(_said.Exists(s => s.Contains("asting") || s.Contains("rod first")), "nobody tells him off for the cast he is being taught: " + string.Join(" | ", _said));
        }
    }
}
