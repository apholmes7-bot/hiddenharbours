#if HH_DEVICE_TEST || UNITY_EDITOR
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace HiddenHarbours.App
{
    // Test-only binding adapter. Walk, Deck and Chooser consume the project actions.
    // Oars and conversation still consume keyboard controls. Feed both via ONE virtual
    // device so a tap goes through normal ownership, facing and press arbitration.
    public sealed class DeviceThumbs : MonoBehaviour
    {
        const float DesignHeight = 390, PadRadius = 63, AxisThreshold = 0.32f;
        const float WarningOn = 8, WarningOff = 6.5f; // match the live audio tell
        static readonly Color Ink = new Color32(16, 38, 47, 225);
        static readonly Color Paper = new Color32(255, 233, 179, 255);
        static readonly Color Amber = new Color32(245, 178, 88, 245);
        static readonly string[] Bearings = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        ControlSwitcher _controls;
        DialoguePresenter _talk;
        Keyboard _keys;
        InputActionMap _touch;
        TouchControl _stick, _brake;
        bool _tap, _aux, _warning, _street;
        Image _visit;
        Rect _route;
        public Vector2 RouteCentre => _route.center;
        public System.Action VisitStreet;
        int _lastKeys, _speed = -1, _bearing = -1;
        Rect _safe, _pad, _action, _second;
        float _scale;
        RectTransform _canvas;
        Text _verb, _other, _weather, _padLabel;
        Image _knob, _flag, _base, _primary, _secondary;
        Font _font;
        ControlMode _mode;

        public Vector2 StickCentre => _pad.center;
        public Vector2 ActionCentre => _action.center;
        public Vector2 SecondCentre => _second.center;
        public float Radius => PadRadius * _scale;

        Rigidbody2D _berthed;
        Transform _boat;
        CameraFollow _camera;
        bool _widenDeck;
        float _deckBearing = float.NaN;
        RigidbodyConstraints2D _originalConstraints;
        internal DialoguePresenter Talk => _talk;

        public void Bind(ControlSwitcher controls, Rigidbody2D berth, CameraFollow cameraRig, DialoguePresenter speaker)
        {
            _controls = controls;
            _berthed = berth;
            _boat = berth.transform;
            // On a narrow thwart the rail can absorb all motion. A held direction
            // must still let the fisher look at the ladder, even without a sprite.
            controls.ConfigureDeckFacing(() => _deckBearing);
            _camera = cameraRig;
            _camera?.NudgePlayerZoom(-2);
            if (berth != null)
            {
                // Take the slack out of the trial line while the player reads the controls.
                // Release once, on taking the oars. Never constrain the return trip.
                _originalConstraints = berth.constraints;
                berth.constraints = RigidbodyConstraints2D.FreezeAll;
            }
            _talk = speaker;
            _keys = InputSystem.AddDevice<Keyboard>("ThumbKeys");
            InputSystem.EnableDevice(_keys);
            _keys.MakeCurrent();
            _touch = new InputActionMap("Two thumbs");
            _touch.AddAction("Contact", InputActionType.PassThrough, "<Touchscreen>/touch*/press")
                  .performed += Contact;
            _touch.Enable();
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var go = new GameObject("Two thumbs", typeof(Canvas));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            _canvas = (RectTransform)go.transform;
            _base = Panel("Movement", Ink, out _padLabel);
            _primary = Panel("Action", Amber, out _verb);
            _verb.color = Ink;
            _secondary = Panel("Brake or line", Ink, out _other);
            _flag = Panel("Conditions", Ink, out _weather);
            _knob = Panel("Grip", Amber, out _);
            _visit = Panel("Test stop", Ink, out var destination);
            destination.text = "Tavern walk";
            Layout();
        }

        Image Panel(string label, Color colour, out Text text)
        {
            var image = new GameObject(label, typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(_canvas, false);
            image.color = colour;
            image.raycastTarget = false;
            text = new GameObject("Label", typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(image.transform, false);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.sizeDelta = Vector2.zero;
            text.font = _font;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Paper;
            text.raycastTarget = false;
            return image;
        }

        void Place(Image image, Rect rect, int size)
        {
            RectTransform r = image.rectTransform;
            r.anchorMin = r.anchorMax = Vector2.zero;
            r.anchoredPosition = rect.center;
            r.sizeDelta = rect.size;
            var t = image.GetComponentInChildren<Text>(true);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Max(1, Mathf.RoundToInt(12 * _scale));
            t.resizeTextMaxSize = Mathf.Max(1, Mathf.RoundToInt(size * _scale));
        }

        void Layout()
        {
            Release();
            _safe = Screen.safeArea;
            _scale = Mathf.Min(_safe.height / DesignHeight, _safe.width / 600);
            float s = _scale;
            float x = _safe.xMax - 164*s, y = _safe.yMin + 12*s;
            _pad = new Rect(_safe.xMin + 16*s, y, Radius*2, Radius*2);
            _action = new Rect(x, y, 152*s, 62*s);
            _second = new Rect(x + 26*s, y + 72*s, 126*s, 54*s);
            _route = new Rect(_safe.xMax - 136*s, _safe.yMax - 58*s, 124*s, 48*s);
            Place(_visit, _route, 15);
            Place(_base, _pad, 17);
            Place(_primary, _action, 18);
            Place(_secondary, _second, 17);
            Place(_flag, new Rect(_safe.center.x - 145*s, _safe.yMax - 36*s, 290*s, 33*s), 17);
            Place(_knob, new Rect(_pad.center, Vector2.one * 25*s), 12);
        }

        void Contact(InputAction.CallbackContext ctx)
        {
            if (!(ctx.control.parent is TouchControl finger)) return;
            if (!finger.press.isPressed)
            {
                if (finger == _stick) _stick = null;
                if (finger == _brake) _brake = null;
                return;
            }
            Vector2 at = finger.position.ReadValue();
#if UNITY_EDITOR
            Debug.Log($"[Contact] {at} safe={_safe} action={_action}");
#endif
            if (_pad.Contains(at) && _stick == null) _stick = finger;
            else if (_action.Contains(at)) _tap = true;
            else if (_visit.gameObject.activeSelf && _route.Contains(at))
            {
                Release();
                VisitStreet?.Invoke();
                _street = true;
            }
            else if (_second.Contains(at))
            {
                if (_controls.Mode == ControlMode.Aboard) _brake = finger;
                else _aux = true;
            }
        }

        void Update()
        {
            if (_controls == null) return;
            if (_safe != Screen.safeArea) Layout();
            if (_mode != _controls.Mode)
            {
                Release();
                _mode = _controls.Mode;
                _widenDeck = _mode == ControlMode.OnDeck;
                _deckBearing = float.NaN;
            }
            if (_widenDeck && _camera != null && _camera.Framing == CameraFraming.Deck)
            {
                _camera.NudgePlayerZoom(-1);
                _widenDeck = false;
            }
            bool rowing = _mode == ControlMode.Aboard;
            if (rowing && _berthed != null)
            {
                _berthed.constraints = _originalConstraints;
                _berthed = null;
            }
            bool dialog = _talk != null && _talk.IsShowing;
            bool menu = dialog || InteractChooser.IsOpen;
            _visit.gameObject.SetActive(!_street && !menu && _mode == ControlMode.OnFoot && !_controls.IsBoardingMove);
            Vector2 v = _stick == null ? Vector2.zero :
                Vector2.ClampMagnitude((_stick.position.ReadValue() - StickCentre) / Radius, 1);
            _knob.enabled = _stick != null;
            _knob.rectTransform.anchoredPosition = StickCentre + v * (Radius * 0.78f);
            bool brace = rowing && _brake != null;
            if (brace || _controls.IsBoardingMove) v = Vector2.zero;
            if (_mode == ControlMode.OnDeck && !menu && v.sqrMagnitude > AxisThreshold * AxisThreshold)
                _deckBearing = DeckRiderFacingMath.DeckBearingFor(Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg,
                    DeckWalkController.DrawnHeadingDegreesOf(_boat));
            bool line = !menu && _berthed == null && _controls.CanToggleMooring();
            int keys = (v.y > AxisThreshold ? 1 : 0) | (v.y < -AxisThreshold ? 2 : 0)
                | (v.x < -AxisThreshold ? 4 : 0) | (v.x > AxisThreshold ? 8 : 0)
                | (_tap && !_controls.IsBoardingMove ? 16 : 0) | (brace ? 32 : 0)
                | (_aux && line ? 64 : 0) | (_aux && menu ? 128 : 0);
            Send(keys);
            _tap = _aux = false;
            _padLabel.text = menu ? "Choose" : rowing ? "Row / steer" : "Walk";
            _verb.text = _controls.IsBoardingMove ? "Climbing" : menu ? "Continue" :
                rowing ? "Leave oars" : _controls.LooksAtALadderAshore() ? "Climb ashore" :
                InteractOffer.Current.Label ?? "Look around";
            _secondary.gameObject.SetActive(rowing || line || menu);
            _other.text = rowing ? "Brake" : line ? "Tie / untie" : "Back";
            _secondary.color = brace ? Amber : Ink;
            _other.color = brace ? Ink : Paper;
            Weather();
        }

        void Weather()
        {
            if (GameServices.Environment == null) return;
            Vector2 wind = GameServices.Environment.Sample().WindVector;
            int speed = Mathf.RoundToInt(wind.magnitude * 1.943844f);
            int bearing = Mathf.RoundToInt(Mathf.Atan2(wind.x, wind.y) / (Mathf.PI / 4)) & 7;
            bool warn = _warning ? wind.magnitude > WarningOff : wind.magnitude >= WarningOn;
            if (_speed == speed && _bearing == bearing && _warning == warn) return;
            _speed = speed;
            _bearing = bearing;
            _warning = warn;
            _flag.color = warn ? new Color32(143, 43, 20, 255) : Ink;
            _weather.text = (warn ? "WIND RISING   " : "Wind   ") + Bearings[bearing] + "   " + speed + " kn";
        }

        void Send(int bits)
        {
            if (_lastKeys == bits || _keys == null || !_keys.added) return;
            _lastKeys = bits;
            var state = new KeyboardState();
            state.Set(Key.W, (bits & 1) != 0);
            state.Set(Key.S, (bits & 2) != 0);
            state.Set(Key.A, (bits & 4) != 0);
            state.Set(Key.D, (bits & 8) != 0);
            state.Set(Key.E, (bits & 16) != 0);
            state.Set(Key.Space, (bits & 32) != 0);
            state.Set(Key.Q, (bits & 64) != 0);
            state.Set(Key.Escape, (bits & 128) != 0);
            InputSystem.QueueStateEvent(_keys, state);
        }

        void Release()
        {
            _stick = _brake = null;
            _tap = _aux = false;
            Send(0);
        }

        void OnApplicationFocus(bool focus) { if (!focus) Release(); }
        void OnApplicationPause(bool paused) { if (paused) Release(); }
        void OnDestroy()
        {
            if (_berthed != null) _berthed.constraints = _originalConstraints;
            if (_controls != null) _controls.ConfigureDeckFacing(null);
            _touch?.Dispose();
            if (_keys != null && _keys.added) InputSystem.RemoveDevice(_keys);
        }
    }
}
#endif
