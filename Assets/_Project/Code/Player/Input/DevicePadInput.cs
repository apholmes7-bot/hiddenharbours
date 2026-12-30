using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using HiddenHarbours.Core;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// The gamepad behind Core's <see cref="PadInput"/>: one action of the bindings asset per
    /// <see cref="PadAct"/>, polled. The keyboard and mouse never answer here, so every reader's own key stands
    /// beside it unchanged.
    ///
    /// <para><b>A press belongs to what was open when it went down.</b> South chooses in a menu and also
    /// interacts; east closes a book and, held, throws out spoiled catch. What was open is noted at the start
    /// of the frame, before any reader runs, and a press that began under it is spent until the button is let
    /// go: closing a thing never also does something in the world.</para>
    ///
    /// <para>It is also what tells Core which device was touched last (<see cref="ActiveControlDevice"/>), on
    /// presses and real movement only, so holding both, or a desk bump, never flickers the prompts. No
    /// allocation per frame.</para>
    /// </summary>
    public sealed class DevicePadInput : IPadInput
    {
        public const string PadMap = "Pad";
        public const string RowAction = "Row";
        public const string AimAction = "Aim";

        /// <summary>The map and the action behind an act: the one table, which the guard test walks.</summary>
        public static (string map, string action) BindingOf(PadAct act)
        {
            switch (act)
            {
                case PadAct.FoldTasks: return (InputBindings.HudMap, DeviceHudIntentSource.ToggleTasksAction);
                case PadAct.HideReadouts: return (InputBindings.HudMap, DeviceHudIntentSource.HideAllAction);
                case PadAct.Advance: return (PadMap, nameof(PadAct.Interact));
                default: return (PadMap, act.ToString());
            }
        }

        private static readonly int Count = Enum.GetValues(typeof(PadAct)).Length;
        private static DevicePadInput _installed;

        private readonly InputAction[] _actions = new InputAction[Count];
        private readonly bool[] _spent = new bool[Count];
        private InputAction _row, _aim, _menu;
        private bool _resolved;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Install()
        {
            InputSystem.onAfterUpdate -= AfterUpdate;
            _installed = new DevicePadInput();
            _installed.Resolve();
            PadInput.InstallDevice(_installed);
            InputSystem.onAfterUpdate += AfterUpdate;
        }

        /// <summary>Take the pad out again (tests).</summary>
        public static void Uninstall()
        {
            InputSystem.onAfterUpdate -= AfterUpdate;
            _installed = null;
            PadInput.InstallDevice(null);
        }

        public bool Pressed(PadAct act)
        {
            InputAction action = Live(act);
            return action != null && action.WasPerformedThisFrame() && OnThePad(action);
        }

        public bool Held(PadAct act)
        {
            InputAction action = Live(act);
            return action != null && action.IsPressed() && OnThePad(action);
        }

        public bool Released(PadAct act)
        {
            InputAction action = Live(act);
            return action != null && action.WasReleasedThisFrame();
        }

        public Vector2 Row => Read(_row);
        public Vector2 Aim => Read(_aim);
        public Vector2 Menu => Read(_menu);

        private static Vector2 Read(InputAction action) => action != null ? action.ReadValue<Vector2>() : Vector2.zero;

        private InputAction Live(PadAct act)
        {
            Resolve();
            return _spent[(int)act] ? null : _actions[(int)act];
        }

        // Only an action a key shares needs the question; a tap is performed as the button comes up, when its
        // control may already be idle, and a pad-only action has no key to be confused with.
        private static bool OnThePad(InputAction action)
            => action.actionMap.name != InputBindings.HudMap
               || InputBindings.DeviceOf(action.activeControl) == ControlDevice.Gamepad;

        private void Resolve()
        {
            if (_resolved) return;
            _resolved = true;
            for (int i = 0; i < Count; i++)
            {
                (string map, string action) = BindingOf((PadAct)i);
                _actions[i] = InputBindings.Action(InputBindings.Map(map), action);
            }
            InputActionMap pad = InputBindings.Map(PadMap);
            _row = InputBindings.Action(pad, RowAction);
            _aim = InputBindings.Action(pad, AimAction);
            _menu = InputBindings.Action(InputBindings.Map(InputBindings.ChooserMap),
                                         DeviceChooserIntentSource.PadNavigateAction);
        }

        // ---- the start of the frame ------------------------------------------------------------------

        private static void AfterUpdate()
        {
            InputUpdateType type = InputState.currentUpdateType;
            if (_installed == null || (type != InputUpdateType.Dynamic && type != InputUpdateType.Manual)) return;
            _installed.NoteWhatIsOpen(ControlIntentGates.WorldStopped, AnythingOpen);
            NoteTheDevice();
        }

        /// <summary>Is a menu, a talk, a list, a book or a raised camera taking the controls?</summary>
        private static bool AnythingOpen
            => ControlIntentGates.WorldStopped || InteractionGate.IsBlocked || InteractChooser.IsOpen
               || ControlIntentGates.MoveClaimed;

        private void NoteWhatIsOpen(bool stopped, bool anythingOpen)
        {
            for (int i = 0; i < Count; i++)
            {
                InputAction action = _actions[i];
                if (action == null) continue;
                if (action.WasPressedThisFrame()) _spent[i] = SpentBy((PadAct)i, stopped, anythingOpen);
                else if (!action.IsPressed() && !action.WasReleasedThisFrame() && !action.WasPerformedThisFrame())
                    _spent[i] = false;
            }
        }

        /// <summary>Is a press that begins now taken by what is open? The talk's own press and the working hold
        /// stop only for a stopped world, as their keys do; everything else waits for nothing to be open.</summary>
        public static bool SpentBy(PadAct act, bool worldStopped, bool anythingOpen)
            => act == PadAct.Advance || act == PadAct.Work ? worldStopped : worldStopped || anythingOpen;

        private static bool _stickOut;

        private static void NoteTheDevice()
        {
            Gamepad pad = Gamepad.current;
            if (pad != null && pad.wasUpdatedThisFrame && PadTouched(pad))
            {
                ActiveControlDevice.Report(ControlDevice.Gamepad);
                return;
            }
            Keyboard keys = Keyboard.current;
            Mouse mouse = Mouse.current;
            float wake = GameServices.Config != null ? GameServices.Config.MouseWakePixels
                                                     : GameConfig.DefaultMouseWakePixels;
            bool touched = (keys != null && keys.anyKey.wasPressedThisFrame)
                           || (mouse != null && (mouse.leftButton.wasPressedThisFrame
                                                 || mouse.rightButton.wasPressedThisFrame
                                                 || mouse.delta.ReadValue().sqrMagnitude >= wake * wake));
            if (touched) ActiveControlDevice.Report(ControlDevice.KeyboardMouse);
        }

        private static bool PadTouched(Gamepad pad)
        {
            bool stick = pad.leftStick.magnitude >= InputSystem.settings.defaultButtonPressPoint
                         || pad.rightStick.magnitude >= InputSystem.settings.defaultButtonPressPoint;
            bool pushed = stick && !_stickOut;
            _stickOut = stick;
            return pushed
                   || Went(pad.buttonSouth) || Went(pad.buttonEast) || Went(pad.buttonWest) || Went(pad.buttonNorth)
                   || Went(pad.dpad.up) || Went(pad.dpad.down) || Went(pad.dpad.left) || Went(pad.dpad.right)
                   || Went(pad.leftShoulder) || Went(pad.rightShoulder)
                   || Went(pad.leftTrigger) || Went(pad.rightTrigger)
                   || Went(pad.startButton) || Went(pad.selectButton);
        }

        private static bool Went(ButtonControl button) => button.wasPressedThisFrame;
    }
}
