using System;
using HiddenHarbours.Core;
using HiddenHarbours.Core.Placing;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HiddenHarbours.Economy.Factory
{
    /// <summary>
    /// The test place: a working floor in plain grey boxes, to find out whether pushing machines about is
    /// fun before anything is drawn. It stands in a scene of its own that no build lists. It only passes
    /// buttons and time to the rules and shows what they answer.
    ///
    /// <para>Keys here only: F1 shows the card with all keys, Escape closes the program, Tab shows the ways to everything, 1 starts with the line
    /// apart, 2 with the line whole, 3 whole with a second worker, 4 with a crew on a floor where things wear.</para>
    /// </summary>
    public sealed class FactoryGreyFloor : MonoBehaviour
    {
        public const string Me = "person.one", Helper = "worker.one", Washer = "worker.two", Mender = "mender.one";
        private const float LongestFrame = 0.1f;

        [SerializeField] private FactoryFloorDef _apart, _whole, _wears;
        [Tooltip("Muddy trays waiting at the trough when the floor opens.")]
        [SerializeField, Min(0)] private int _waiting = 60;
        [Tooltip("The square under the nail where the clipboard hangs.")]
        [SerializeField] private Vector2Int _nail;
        [SerializeField] private Vector2Int _enterAt = new Vector2Int(4, 4);
        [SerializeField] private FactoryFeel _feel;
        [SerializeField] private FactoryGreyPictures _pictures = new FactoryGreyPictures();
        [SerializeField] private FactoryGreySounds _sounds = new FactoryGreySounds();

        private double _ms;
        private bool _started, _actStaysUp;

        public FactoryFloor Floor { get; private set; }
        public FactoryWalker Walker { get; private set; }
        public FactoryGreyPictures Pictures => _pictures;
        public FactoryGreySounds Sounds => _sounds;
        public FactoryFloorDef Apart => _apart;
        public FactoryFloorDef Whole => _whole;
        public FactoryFloorDef Wears => _wears;

        /// <summary>Hand in another pair of hands; null reads the keyboard, the mouse and the pad.</summary>
        public Func<FactoryButtons> Buttons { get; set; }

        private void Start()
        {
            if (_started) return;
            Begin(_wears, true);
            _pictures.ShowCard(true);
        }

        public void Begin(FactoryFloorDef def, bool withHelper = false)
        {
            FactoryFloor floor = def.BuildFloor(_waiting);
            Begin(floor, new FloorCell(_nail.x, _nail.y), new FloorCell(_enterAt.x, _enterAt.y), def.HoldSeconds, def.TrayKg);
            if (!withHelper) return;
            if (def.Wears) { Crew(floor, def); return; }
            for (int i = 0; i < floor.PieceCount; i++)
                if (floor.PieceAt(i).Kind == FactoryPieceKind.PackingTable)
                    floor.AddWorker(Helper, floor.PieceAt(i).StandingSquare, floor.PieceAt(i).Id);
        }

        /// <summary>One washes, one packs, one goes round mending. The weight is wound for them.</summary>
        private void Crew(FactoryFloor floor, FactoryFloorDef def)
        {
            for (int i = 0; i < floor.PieceCount; i++)
            {
                FactoryPiece piece = floor.PieceAt(i);
                if (piece.Kind == FactoryPieceKind.WashTrough) floor.AddWorker(Washer, piece.StandingSquare, piece.Id);
                else if (piece.Kind == FactoryPieceKind.PackingTable) floor.AddWorker(Helper, piece.StandingSquare, piece.Id);
                else if (piece.Kind == FactoryPieceKind.Crank) floor.StartWound(piece.Spec.RunMs);
            }
            floor.AddMender(Mender, new FloorCell(def.Cols / 4, def.Rows - 1));
        }

        public void Begin(FactoryFloor floor, FloorCell nail, FloorCell enterAt, float holdSeconds, float trayKg)
        {
            _started = true;
            Floor = floor;
            _ms = floor.NowMs;
            // The walk under a load is the game's own rule, asked with the reference body's strength.
            StrengthSettings strength = GameServices.StrengthSettings;
            FactoryFeel feel = _feel;
            feel.LoadedWalk = StrengthMath.CarryWalkFactor(trayKg, strength.ReferenceCarryCapacityKg, strength);
            Walker = new FactoryWalker(floor, Me, enterAt, nail, feel, holdSeconds);
            _pictures.Open(transform, floor, nail);
            _sounds.Open(gameObject, floor);
            _pictures.Draw(floor, Walker, 0f, 0f);
        }

        private void Update()
        {
            if (Floor == null) return;
            if (Buttons == null && (ChoseAnotherStart() || ReadsTheCard())) return;
            Advance(Mathf.Min(Time.deltaTime, LongestFrame));
        }

        /// <summary>One frame of the place: buttons, then time, then what is seen and heard.</summary>
        public void Advance(float seconds)
        {
            Walker.Step(Buttons != null ? Buttons() : ReadDevices(), seconds);
            _ms += seconds * 1000.0;
            Floor.AdvanceTo((long)_ms);
            _pictures.Draw(Floor, Walker, (float)(_ms - Floor.NowMs), seconds);
            _sounds.Hear(Floor, Walker, seconds);
        }

        private bool ChoseAnotherStart()
        {
            Keyboard keys = Keyboard.current;
            Gamepad pad = Gamepad.current;
            if ((keys != null && keys.tabKey.wasPressedThisFrame) || (pad != null && pad.buttonNorth.wasPressedThisFrame))
                _pictures.WaysShown = !_pictures.WaysShown;
            if (keys == null) return false;
            if (keys.digit1Key.wasPressedThisFrame) { Begin(_apart); return true; }
            if (keys.digit2Key.wasPressedThisFrame) { Begin(_whole); return true; }
            if (keys.digit3Key.wasPressedThisFrame) { Begin(_whole, true); return true; }
            if (keys.digit4Key.wasPressedThisFrame) { Begin(_wears, true); return true; }
            return false;
        }

        /// <summary>The floor waits while the card is up. The press that puts it away does nothing else.</summary>
        private bool ReadsTheCard()
        {
            Keyboard keys = Keyboard.current;
            Gamepad pad = Gamepad.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame) { Application.Quit(); return true; }
            bool help = (keys != null && keys.f1Key.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame);
            if (!_pictures.CardShown)
            {
                if (help) _pictures.ShowCard(true);
                return help;
            }
            bool away = help || (keys != null && (keys.eKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame ||
                                                  keys.spaceKey.wasPressedThisFrame)) ||
                        (pad != null && pad.buttonSouth.wasPressedThisFrame) ||
                        (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
            if (!away) return true;
            _pictures.ShowCard(false);
            _actStaysUp = true;
            return true;
        }

        private FactoryButtons ReadDevices()
        {
            FactoryButtons b = ReadButtons();
            if (!_actStaysUp) return b;
            _actStaysUp = b.Act || b.Pointer;
            b.Act = b.Pointer = false;
            return b;
        }

        private FactoryButtons ReadButtons()
        {
            var b = new FactoryButtons();
            Keyboard keys = Keyboard.current;
            if (keys != null)
            {
                if (keys.dKey.isPressed || keys.rightArrowKey.isPressed) b.Across += 1f;
                if (keys.aKey.isPressed || keys.leftArrowKey.isPressed) b.Across -= 1f;
                if (keys.sKey.isPressed || keys.downArrowKey.isPressed) b.Down += 1f;
                if (keys.wKey.isPressed || keys.upArrowKey.isPressed) b.Down -= 1f;
                b.Act = keys.eKey.isPressed;
                b.Undo = keys.backspaceKey.isPressed;
                b.Run = keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed;
            }
            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue() + pad.dpad.ReadValue();
                b.Across += stick.x; b.Down -= stick.y;
                b.Act |= pad.buttonSouth.isPressed;
                b.Undo |= pad.buttonEast.isPressed;
                b.Run |= pad.leftTrigger.isPressed;
            }
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.isPressed)
            {
                Vector2 at = _pictures.FloorPoint(mouse.position.ReadValue());
                b.Pointer = true; b.PointerAcross = at.x; b.PointerDown = at.y;
            }
            return b;
        }
    }
}
