using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using HiddenHarbours.Core;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>The live read of a held button, through a virtual pad and the installed device: a held B that
    /// began with a talk up throws nothing out, however long it is held; a fresh one does. A tap beside a hold
    /// answers as the button comes up.</summary>
    public sealed class GamepadHeldPressPlayTests
    {
        private Gamepad _pad;
        private InputSettings _was, _test;

        [SetUp]
        public void SetUp()
        {
            _was = InputSystem.settings;
            _test = Object.Instantiate(_was);
            _test.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            _test.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = _test;
            _pad = InputSystem.AddDevice<Gamepad>();
            _pad.MakeCurrent();
            ShellFlow.Reset(); SleepFlow.Reset(); InteractionGate.Reset(); MoveActionClaim.Reset();
            DevicePadInput.Install();
        }

        [TearDown]
        public void TearDown()
        {
            InteractionGate.Reset();
            InputSystem.RemoveDevice(_pad);
            InputSystem.settings = _was;
            Object.Destroy(_test);
            ActiveControlDevice.Reset();
        }

        private void Send(params GamepadButton[] down) => InputSystem.QueueStateEvent(_pad, new GamepadState(down));

        private int _times;

        private IEnumerator Watch(PadAct act, float seconds)
        {
            _times = 0;
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until)
            {
                yield return null;
                if (PadInput.Pressed(act)) _times++;
            }
        }

        [UnityTest]
        public IEnumerator AHeldB_ThatBeganUnderATalk_IsSpentUntilLetGo()
        {
            yield return null;
            Send(GamepadButton.East);
            yield return Watch(PadAct.ThrowOutSpoiled, 0.9f);
            Assert.AreEqual(1, _times, "a B held with nothing open throws out what has spoiled, once");
            Send();
            yield return Watch(PadAct.ThrowOutSpoiled, 0.1f);

            InteractionGate.IsBlocked = true;
            Send(GamepadButton.East);
            yield return null;
            yield return null;
            InteractionGate.IsBlocked = false;
            yield return Watch(PadAct.ThrowOutSpoiled, 0.9f);
            Assert.AreEqual(0, _times, "the B that closed the talk is not a throw");
            Send();
            yield return Watch(PadAct.ThrowOutSpoiled, 0.1f);

            Send(GamepadButton.East);
            yield return Watch(PadAct.ThrowOutSpoiled, 0.9f);
            Assert.AreEqual(1, _times, "let go and held afresh, it is one again");
        }

        [UnityTest]
        public IEnumerator ATapBesideAHold_AnswersAsTheButtonComesUp()
        {
            yield return null;
            Send(GamepadButton.DpadLeft);
            yield return null;
            yield return null;
            Send();
            int frames = 0;
            while (!PadInput.Pressed(PadAct.TideTable) && frames < 10) { yield return null; frames++; }
            Assert.LessOrEqual(frames, 2, "the tap waits out nothing");
        }
    }
}
