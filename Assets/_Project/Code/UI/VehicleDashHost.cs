using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HiddenHarbours.UI
{
    // After RoadLamps has switched its lenses. The card never changes the camera framing.
    [DefaultExecutionOrder(210)]
    public sealed class VehicleDashHost : MonoBehaviour
    {
        [SerializeField] int _sortingOrder = 60;
        IDriveSeat _seat;
        bool _driving;
        VehicleDashDef _dash;
        RectTransform _card;
        HelmFootprintArea _owned;
        readonly List<Picture> _pictures = new List<Picture>();
        int _used;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            var root = new GameObject(nameof(VehicleDashHost));
            root.AddComponent<VehicleDashHost>();
            DontDestroyOnLoad(root);
        }

        void OnEnable()
        {
            EventBus.Subscribe<ActiveVehicleChanged>(OnVehicle);
            EventBus.Subscribe<ControlModeChanged>(OnMode);
            SceneManager.activeSceneChanged += OnScene;
        }

        void OnDisable()
        {
            EventBus.Unsubscribe<ActiveVehicleChanged>(OnVehicle);
            EventBus.Unsubscribe<ControlModeChanged>(OnMode);
            SceneManager.activeSceneChanged -= OnScene;
            Release();
        }

        void OnVehicle(ActiveVehicleChanged e) => _seat = e.Seat;

        void OnMode(ControlModeChanged e)
        {
            if (e.Mode == ControlMode.Driving) _driving = true;
            else Release();
        }

        void OnScene(Scene from, Scene to) => Release();

        void Release()
        {
            _driving = false;
            _seat = null;
            Hide();
            for (int i = 0; i < _used; i++) _pictures[i].Clear();
            _used = 0;
            _dash = null;
        }

        void Hide()
        {
            if (_card != null && _card.gameObject.activeSelf) _card.gameObject.SetActive(false);
            if (!_owned.IsNone && HelmFootprint.Current == _owned) HelmFootprint.Clear();
            _owned = default;
        }

        void LateUpdate()
        {
            if (!_driving) return;
            if (_seat == null || !_seat.IsAlive || !(_seat is IDriveReadout source))
            {
                Release();
                return;
            }
            var data = source.Reading;
            Draw(in data, HudScreen.SafeArea, HelmBandLayout.K(HudScreen.Height), HelmPanelLight.IsNight());
        }

        public void Draw(in DriveReading data, Rect safe, int scale, bool night)
        {
            var dash = data.Dash;
            if (dash == null || BoatUiWindows.AllHidden)
            {
                Hide();
                return;
            }
            if (_dash != dash) Bind(dash);
            scale = Mathf.Min(scale, Mathf.Min(Mathf.FloorToInt(safe.width / dash.Size.x),
                Mathf.FloorToInt(safe.height / dash.Size.y)));
            if (scale < 1 || _used == 0)
            {
                Hide();
                return;
            }
            var size = dash.Size * scale;
            var rect = new Rect(Mathf.Round(safe.center.x - size.x * 0.5f),
                Mathf.Ceil(safe.yMin), size.x, size.y);
            if (_owned.IsNone || _owned.Rect != rect)
            {
                _card.anchoredPosition = rect.position;
                _card.sizeDelta = dash.Size;
                _card.localScale = new Vector3(scale, scale, 1);
                _owned = HelmFootprintArea.OfCard(rect);
                HelmFootprint.Publish(_owned);
            }
            if (!_card.gameObject.activeSelf) _card.gameObject.SetActive(true);
            for (int i = 0; i < _used; i++)
                _pictures[i].Show(in data, dash.FullScaleMetersPerSecond, night);
        }

        void Bind(VehicleDashDef dash)
        {
            if (_card == null)
            {
                var canvas = new GameObject("VehicleDashCanvas", typeof(Canvas)).GetComponent<Canvas>();
                canvas.transform.SetParent(transform, false);
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = _sortingOrder;
                _card = new GameObject("VehicleDash", typeof(RectTransform)).GetComponent<RectTransform>();
                _card.SetParent(canvas.transform, false);
                _card.anchorMin = _card.anchorMax = _card.pivot = Vector2.zero;
            }
            _dash = dash;
            int previous = _used;
            _used = 0;
            foreach (var layer in dash.Stack)
            {
                var piece = layer.Piece;
                if (piece == null) continue;
                if (piece.Body != null)
                {
                    var body = new HelmPiecePart { Sheet = piece.Body, Cell = piece.Size,
                        Columns = HelmPieceDef.StateCells, Frames = 2, LinesPerState = 1, StateRows = 1 };
                    Next().Bind(layer, new DashPart { Strip = body }, true);
                }
                foreach (var part in piece.Parts)
                    if (part.Strip.Sheet != null) Next().Bind(layer, part, false);
            }
            for (int i = _used; i < previous; i++) _pictures[i].Clear();
        }

        Picture Next()
        {
            if (_used == _pictures.Count) _pictures.Add(new Picture(_card));
            return _pictures[_used++];
        }

        sealed class Picture
        {
            readonly RawImage _image;
            readonly RectTransform _rect;
            DashPart _part;
            DashLayer _layer;
            bool _body;
            int _frame, _row, _position;

            public Picture(Transform parent)
            {
                _image = new GameObject("Picture", typeof(RawImage)).GetComponent<RawImage>();
                _image.raycastTarget = false;
                _rect = _image.rectTransform;
                _rect.SetParent(parent, false);
                _rect.anchorMin = _rect.anchorMax = _rect.pivot = Vector2.up;
            }

            public void Clear()
            {
                _image.enabled = false;
                _image.texture = null;
                _layer = default;
                _part = default;
            }

            public void Bind(DashLayer layer, DashPart part, bool body)
            {
                _layer = layer;
                _part = part;
                _body = body;
                _image.texture = part.Strip.Sheet;
                _rect.sizeDelta = part.Strip.Cell;
                _frame = _row = _position = -1;
            }

            static int Step(float fraction, int count) =>
                Mathf.RoundToInt(Mathf.Clamp01(fraction) * (count - 1));

            int Frame(in DriveReading v, float full)
            {
                ref var strip = ref _part.Strip;
                switch (_part.Drive)
                {
                    case DashDrive.Paint: return Mathf.Max(0, strip.FrameNamed(v.PaintId));
                    case DashDrive.Speed: return Step(Mathf.Abs(v.SpeedMetersPerSecond) / full, strip.Frames);
                    case DashDrive.Steer: return Step((1f - v.Steer) * 0.5f, strip.Frames);
                    case DashDrive.Throttle: return Step(Mathf.Abs(v.Throttle), strip.Frames);
                    case DashDrive.Brake: return v.Brake ? _part.LampFrame : -1;
                    case DashDrive.Headlamps: return v.HeadlampsLit ? _part.LampFrame : -1;
                    case DashDrive.Reverse: return v.SpeedMetersPerSecond < 0 ? _part.LampFrame : -1;
                    default: return -1;
                }
            }

            public void Show(in DriveReading v, float full, bool night)
            {
                ref var strip = ref _part.Strip;
                int frame = _body ? (night ? 1 : 0) : Frame(in v, full);
                if (frame < 0)
                {
                    if (_image.enabled) _image.enabled = false;
                    return;
                }
                if (!_image.enabled) _image.enabled = true;
                var places = _layer.AtSteer;
                bool moving = places != null && places.Length > 0;
                int index = moving ? Step((1f - v.Steer) * 0.5f, places.Length) : 0;
                if (_position != index)
                {
                    var at = (moving ? places[index] : _layer.At) + strip.At;
                    _rect.anchoredPosition = new Vector2(at.x, -at.y);
                    _position = index;
                }
                int row = night && strip.StateRows > 1 ? 1 : 0;
                if (_frame == frame && _row == row) return;
                strip.CellOrigin(frame, row, out int x, out int y);
                float w = strip.Sheet.width, h = strip.Sheet.height;
                _image.uvRect = new Rect(x / w, 1f - (y + strip.Cell.y) / h,
                    strip.Cell.x / w, strip.Cell.y / h);
                _frame = frame;
                _row = row;
            }
        }
    }
}
