using System;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Core;
using HiddenHarbours.Economy.Factory;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HiddenHarbours.Economy.OwnLot
{
    /// <summary>
    /// The test place: a camper and its lot in plain boxes, to find out whether one wants to see it again next
    /// morning before anything is drawn. It stands in a scene of its own that no build lists, and keeps
    /// nothing between runs. It passes buttons and time to the rules and shows what they answer.
    ///
    /// <para>Keys here only: F1 shows the card, Escape closes the program, 1 and 2 start again, straight or slanted.</para>
    /// </summary>
    public sealed class LotGrey : MonoBehaviour
    {
        public const string Me = "person.one";
        private const float LongestFrame = 0.1f;

        [SerializeField] private OwnLotDef _lot;
        [Tooltip("The heading of the second start, in eighths of a turn.")]
        [SerializeField, Range(0, FloorFrame.Headings - 1)] private int _slanted = 1;
        [SerializeField] private FactoryFeel _walks;
        [SerializeField] private LotFeel _hands;
        [Tooltip("Seconds to go dark, to stay dark, and to grow light again.")]
        [SerializeField, Min(0.01f)] private float _toDark = 0.9f, _night = 1.1f, _toLight = 0.7f;
        [SerializeField] private LotPictures _pictures = new LotPictures();
        [SerializeField] private LotSounds _sounds = new LotSounds();

        private double _time, _floorMs;
        private float _nightGone = -1f;
        private bool _started, _slept, _actStaysUp, _albumSeen;

        public Lot Lot { get; private set; }
        public FactoryWalker Walker { get; private set; }
        public LotHands Hands { get; private set; }
        public LotPictures Pictures => _pictures;
        public LotSounds Sounds => _sounds;
        public OwnLotDef Def => _lot;
        public int Slanted => _slanted;
        public bool IsNight => _nightGone >= 0f;

        /// <summary>Hand in another pair of hands; null reads the keyboard, the mouse and the pad.</summary>
        public Func<FactoryButtons> Buttons { get; set; }

        private void Start()
        {
            if (_started) return;
            Begin(_lot, 0);
            _pictures.ShowCard(true);
        }

        public static FloorFrame FrameOf(OwnLotDef def, int heading)
            => new FloorFrame(heading, IsoGround.GroundDepthScale, 0f, 0f, def.Cols * 0.5f, def.Rows * 0.5f);

        public void Begin(OwnLotDef def, int heading)
        {
            _started = true; _albumSeen = false; _nightGone = -1f;
            Lot = new Lot(def);
            _time = Lot.Now;
            _floorMs = Lot.Floor.NowMs;
            FactoryFeel feel = _walks;
            feel.LoadedWalk = 1f;
            Walker = new FactoryWalker(Lot.Floor, Me, new FloorCell(def.Doorstep.x, def.Doorstep.y), new FloorCell(def.Nail.x, def.Nail.y), feel, def.HoldSeconds, FrameOf(def, heading));
            Walker.LookAt(Walker.Across, Walker.Down + 1f);
            Hands = new LotHands(Lot, _hands);
            Walker.Hands = Hands;
            _pictures.Open(transform, Lot, Walker.Frame);
            _pictures.NewsShown = _ => _sounds.News();
            _sounds.Open(gameObject, Lot);
            _pictures.Draw(Lot, Walker, Hands, Lot.HourOfDay, 0f, 0f);
            _pictures.Photograph(true);
        }

        private void Update()
        {
            if (Lot == null) return;
            if (Buttons == null && (ChoseAnotherStart() || ReadsTheCard())) return;
            Advance(Mathf.Min(Time.deltaTime, LongestFrame));
        }

        /// <summary>One frame of the place: buttons, then time, then what is seen and heard.</summary>
        public void Advance(float seconds)
        {
            FactoryButtons b = Buttons != null ? Buttons() : ReadDevices();
            float dark = 0f;
            if (Hands.Asleep) dark = PassTheNight(seconds);
            else
            {
                Walker.Step(b, seconds);
                _time += seconds * LotNight.Hour / Lot.Def.SecondsAnHour;
                Lot.AdvanceTo((long)_time);
                _time = Math.Min(_time, Lot.Now + 1.0);
                _floorMs += seconds * 1000.0;
                Lot.Floor.AdvanceTo((long)_floorMs);
            }
            _pictures.Draw(Lot, Walker, Hands, Hour, dark, seconds);
            _sounds.Hear(Lot, Walker, seconds);
            if (_albumSeen || IsNight || Lot.Day < Lot.Def.DaysShown || _sinceWaking < 4f) { _sinceWaking += seconds; return; }
            _albumSeen = true;
            _pictures.Photograph(false);
            _pictures.ShowAlbum(true);
        }

        private float _sinceWaking;

        private float Hour => (float)(Math.Max(_time, Lot.Now) % LotNight.Day / LotNight.Hour);

        /// <summary>Dark, then the rules' one step over the night, then light with the door in the middle of the picture.</summary>
        private float PassTheNight(float seconds)
        {
            if (_nightGone < 0f) { _nightGone = 0f; _slept = false; _sounds.Door(); }
            _nightGone += seconds;
            if (_nightGone < _toDark) return _nightGone / _toDark;
            if (!_slept)
            {
                _slept = true;
                Lot.Sleep();
                _time = Lot.Now;
                Walker.LookAt(Walker.Across, Walker.Down + 1f);
                _sinceWaking = 0f;
            }
            float light = _nightGone - _toDark - _night;
            _pictures.Wake();
            if (light < 0f) { _pictures.Say("Day " + (Lot.Day + 1)); return 1f; }
            _pictures.Say("");
            if (light < _toLight) return 1f - light / _toLight;
            _nightGone = -1f;
            Hands.WakeUp();
            _sounds.Door();
            return 0f;
        }

        private bool ChoseAnotherStart()
        {
            Keyboard keys = Keyboard.current;
            if (keys == null) return false;
            if (keys.digit1Key.wasPressedThisFrame) { Begin(_lot, 0); return true; }
            if (keys.digit2Key.wasPressedThisFrame) { Begin(_lot, _slanted); return true; }
            return false;
        }

        /// <summary>The place waits while a card is up. The press that puts it away does nothing else.</summary>
        private bool ReadsTheCard()
        {
            Keyboard keys = Keyboard.current;
            Gamepad pad = Gamepad.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame) { Application.Quit(); return true; }
            bool help = (keys != null && keys.f1Key.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame);
            if (!_pictures.CardShown && !_pictures.AlbumShown)
            {
                if (help) _pictures.ShowCard(true);
                return help;
            }
            bool away = help || (keys != null && (keys.eKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame || keys.spaceKey.wasPressedThisFrame)) ||
                        (pad != null && pad.buttonSouth.wasPressedThisFrame) || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
            if (!away) return true;
            _pictures.ShowCard(false);
            _pictures.ShowAlbum(false);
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
                b.Next = keys.qKey.isPressed;
                b.Turn = keys.rKey.isPressed;
                b.Undo = keys.backspaceKey.isPressed;
                b.Run = keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed;
            }
            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue() + pad.dpad.ReadValue();
                b.Across += stick.x; b.Down -= stick.y;
                b.Act |= pad.buttonSouth.isPressed;
                b.Next |= pad.buttonWest.isPressed;
                b.Turn |= pad.buttonNorth.isPressed;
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
