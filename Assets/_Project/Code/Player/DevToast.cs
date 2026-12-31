using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using HiddenHarbours.Core;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// DELIBERATELY-UGLY greybox on-screen feedback ("toasts") for the trap loop — so the owner never
    /// needs the Unity Console to see placement refusals ("Too shallow here"), bait grants ("+5 herring
    /// bait"), sets ("Pot set") and haul results ("Caught: rock crab!"). It listens for the Core
    /// <see cref="DevNotice"/> signal (and <see cref="FishCaught"/>, to name the landed catch), so the
    /// systems that RAISE the messages (Fishing etc.) never reference this — or any — UI class (rule 4:
    /// cross-module talk through Core). Scaffolding only: the diegetic-UI direction replaces it wholesale.
    ///
    /// One reusable label shows notices in arrival order. Only the visible message ages,
    /// and it gives way sooner when others wait, so the line on screen is about what he just did.
    /// A new boat selection supersedes the previous one, even if it was still waiting.
    /// A dialogue or chooser may cover its position, so leave its time intact until control returns.
    /// </summary>
    public sealed class DevToast : MonoBehaviour
    {
        [Header("Toast feel (greybox tunables, rule 6)")]
        [Tooltip("How long (s) a toast stays fully readable before it starts to fade.")]
        [SerializeField] private float _visibleSeconds = 2.2f;
        [Tooltip("How long (s) the fade-out takes after the visible time.")]
        [SerializeField] private float _fadeSeconds = 0.8f;
        [Tooltip("How long (s) a toast stays while another is WAITING behind it. Work with the hands tells him " +
                 "two or three things a second apart; at the full time each, the line he read was about " +
                 "the clam before last.")]
        [SerializeField] private float _hurriedSeconds = 0.9f;
        [Tooltip("Initial queue capacity. Longer bursts grow on arrival without losing messages.")]
        [Min(1)][SerializeField] private int _maxMessages = 4;
        [Tooltip("Toast font size (greybox).")]
        [SerializeField] private int _fontSize = 30;
        [Tooltip("Anchored Y (px at the 1280×720 reference) of the lowest toast line — above the E-hint.")]
        [SerializeField] private float _baseY = 230f;

        private Queue<DevNotice> _pending;
        private Text _label;
        private float _age;
        private bool _showing;
        private bool _showingBoat;

        private float _lift;
        private HelmFootprintArea _liftFor;
        private int _liftW = -1, _liftH = -1;

        /// <summary>The label's current lift, reference units (test seam).</summary>
        public float Lift => _lift;

        // The canvas this draws on, and each toast line's box — reference units.
        private const float RefW = 1280f, RefH = 720f, MatchWidthOrHeight = 0.5f;
        private const float EntryWidth = 640f, EntryHeight = 44f;

        private void Awake() => BuildLabel();

        private void OnEnable()
        {
            EventBus.Subscribe<DevNotice>(OnNotice);
            EventBus.Subscribe<ControlModeChanged>(OnControl);
            EventBus.Subscribe<ActiveBoatChanged>(OnHull);
            EventBus.Subscribe<FishCaught>(OnFishCaught);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<DevNotice>(OnNotice);
            EventBus.Unsubscribe<ControlModeChanged>(OnControl);
            EventBus.Unsubscribe<ActiveBoatChanged>(OnHull);
            EventBus.Unsubscribe<FishCaught>(OnFishCaught);
            _pending?.Clear();
            _showing = _showingBoat = false;
            if (_label != null) _label.enabled = false;
        }

        /// <summary>Queue an ordinary message without going through the bus.</summary>
        public void Show(string message) => OnNotice(new DevNotice(message));

        private void OnNotice(DevNotice notice)
        {
            if (_pending == null || string.IsNullOrEmpty(notice.Text)) return;
            if (notice.ReplacesBoatNotice) ClearBoatNotice();
            _pending.Enqueue(notice);
            if (!_showing) Next();
        }

        private void Next()
        {
            _showing = _pending.Count > 0;
            _showingBoat = false;
            _label.enabled = _showing && !InteractionGate.IsBlocked;
            if (!_showing) return;

            _age = 0f;
            DevNotice notice = _pending.Dequeue();
            _showingBoat = notice.ReplacesBoatNotice;
            _label.text = notice.Text;
            PlaceLabel();
            var ink = _label.color;
            ink.a = 1f;
            _label.color = ink;
        }

        private void OnHull(ActiveBoatChanged _) => ClearBoatNotice();

        private void OnControl(ControlModeChanged e)
        {
            if (e.Mode != ControlMode.Aboard) ClearBoatNotice();
        }

        private void ClearBoatNotice()
        {
            // Rotate the queue once, keeping ordinary notices in their original order.
            for (int i = _pending.Count; i > 0; --i)
            {
                DevNotice waiting = _pending.Dequeue();
                if (!waiting.ReplacesBoatNotice) _pending.Enqueue(waiting);
            }
            if (_showingBoat) Next();
        }

        // Name the landed catch (the haul/rod land path both raise FishCaught through Core) — event-time
        // string build only, never per frame.
        private void OnFishCaught(FishCaught e) { if (e.Fresh) Show("Caught: " + e.Item.DisplayName + "!"); }

        private void LateUpdate()
        {
            RefreshLift();
            if (!_showing) return;
            bool visible = !InteractionGate.IsBlocked;
            if (_label.enabled != visible) _label.enabled = visible;
            if (!visible) return;

            _age += Time.unscaledDeltaTime;
            bool hurried = _pending.Count > 0 && _age >= Mathf.Min(_hurriedSeconds, _visibleSeconds);
            if (hurried || _age >= _visibleSeconds + _fadeSeconds)
            {
                Next();
                return;
            }

            if (_age <= _visibleSeconds || _fadeSeconds <= 0f) return;
            var ink = _label.color;
            ink.a = 1f - (_age - _visibleSeconds) / _fadeSeconds;
            _label.color = ink;
        }

        private void RefreshLift()
        {
            HelmFootprintArea covered = HelmFootprint.Current;
            int w = HudScreen.Width, h = HudScreen.Height;
            if (covered == _liftFor && w == _liftW && h == _liftH) return;
            _liftFor = covered;
            _liftW = w;
            _liftH = h;
            _lift = LiftRef(in covered, w, h, _baseY, 0f, 1);
            PlaceLabel();
        }

        private void PlaceLabel()
        {
            float bottom = _baseY + _lift;
            // A northbound stern can occupy the ordinary row. Mirror the boat caption above it.
            if (_showingBoat)
            {
                float view = HudScreen.Height / CanvasScale(HudScreen.Width, HudScreen.Height);
                bottom = Mathf.Max(bottom, view - _baseY);
            }
            _label.rectTransform.anchoredPosition = new Vector2(0f, bottom);
        }

        /// <summary>A toast line's anchored y (reference units): its slot above the stack's base, the
        /// whole stack raised by <paramref name="lift"/>. With no lift, the authored place exactly.</summary>
        public static float SlotY(float baseY, float lift, int slotFromBottom, float lineSpacing)
            => lift > 0f ? baseY + lift + slotFromBottom * lineSpacing
                         : baseY + slotFromBottom * lineSpacing;

        /// <summary>
        /// How far (reference units) the stack rises to keep out of what the helm's UI covers: above a
        /// full-width band (the band becomes the edge the stack stood on), above a card that reaches any
        /// of its <paramref name="slots"/> lines. Exactly 0 with nothing covered.
        /// </summary>
        public static float LiftRef(in HelmFootprintArea covered, float screenW, float screenH,
                                    float baseY, float lineSpacing, int slots)
        {
            if (covered.IsNone) return 0f;
            float px = covered.LiftToClear(StackScreenRect(screenW, screenH, baseY, lineSpacing, slots), 0f);
            return px > 0f ? px / CanvasScale(screenW, screenH) : 0f;
        }

        /// <summary>The column every toast line can occupy, in SCREEN pixels (bottom-left origin):
        /// centred, from the lowest line's foot to the top of the highest of
        /// <paramref name="slots"/>.</summary>
        public static Rect StackScreenRect(float screenW, float screenH, float baseY, float lineSpacing,
                                           int slots)
        {
            float s = CanvasScale(screenW, screenH);
            float bottom = baseY * s;
            float top = (baseY + Mathf.Max(0, slots - 1) * lineSpacing + EntryHeight) * s;
            float w = EntryWidth * s;
            return new Rect(screenW * 0.5f - w * 0.5f, bottom, w, top - bottom);
        }

        // The canvas scaler's own factor for this canvas (ScaleWithScreenSize, 1280×720, match 0.5).
        private static float CanvasScale(float screenW, float screenH)
        {
            if (!(screenW > 0f) || !(screenH > 0f)) return 1f;
            return Mathf.Pow(screenW / RefW, 1f - MatchWidthOrHeight)
                 * Mathf.Pow(screenH / RefH, MatchWidthOrHeight);
        }

        // ---- one reusable label ---------------------------------------------------------------

        private void BuildLabel()
        {
            var canvasGo = new GameObject("DevToast_Canvas", typeof(Canvas), typeof(PixelSnappedCanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            ReadingSurface.Configure(canvas, ReadingSurface.Notice);
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(RefW, RefH);
            scaler.matchWidthOrHeight = MatchWidthOrHeight;

            _pending = new Queue<DevNotice>(Mathf.Max(1, _maxMessages));
            var go = new GameObject("Toast_0", typeof(RectTransform), typeof(Text), typeof(Outline));
            go.transform.SetParent(canvasGo.transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, _baseY);
            rt.sizeDelta = new Vector2(EntryWidth, EntryHeight);

            var text = go.GetComponent<Text>();
            text.font = HarbourType.Load();
            if (text.font == null) text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = text.font.name == HarbourType.FontName ? HarbourType.SizeNearest(_fontSize) : _fontSize;
            text.alignment = TextAnchor.LowerCenter;
            text.color = new Color(1f, 0.95f, 0.75f, 1f);   // parchment-ish so it reads as dev, not HUD
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.enabled = false;

            var outline = go.GetComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(2f, -2f);

            _label = text;
        }
    }
}
