using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>How far and how strongly a boat's own lamps light her</b> (owner, 2026-12-15: "should boat lights
    /// iluminate the hull/mesh objects around them? ambient glow"). Read by <see cref="BoatLampGlowSystem"/>,
    /// which hands a small fixed set of lit lamps to the hull overlay shader. One asset in Resources, like
    /// <see cref="BoatLampLook"/>: fleet-wide data with no Def id, tuned by the owner with no code change
    /// (rule 6). A missing asset means the built-in defaults below.
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Boats/Boat Lamp Glow", fileName = "BoatLampGlowLook")]
    public sealed class BoatLampGlowLook : ScriptableObject
    {
        public const string ResourcePath = "BoatLampGlowLook";

        /// <summary>One lamp kind's glow on the surfaces near it.</summary>
        [System.Serializable]
        public struct Glow
        {
            [Tooltip("How far the glow reaches from the lens, metres. Short: it is the light ON her, not a pool.")]
            [Min(0f)] public float ReachMetres;

            [Tooltip("How strong the glow is at the lens (before the night gate). 0 = this kind lights nothing.")]
            [Min(0f)] public float Strength;

            public Glow(float reach, float strength) { ReachMetres = reach; Strength = strength; }
        }

        [Tooltip("OFF = no lamp lights her surfaces (the look before this existed).")]
        [SerializeField] private bool _enabled = true;

        [Header("Each kind of lamp")]
        [Tooltip("Port and starboard sidelights: red and green on the hull skin, rail or house side around them.")]
        [SerializeField] private Glow _sidelight = new Glow(1.4f, 1f);
        [Tooltip("The stern light: the transom and the after deck.")]
        [SerializeField] private Glow _sternLight = new Glow(1.4f, 0.55f);
        [Tooltip("The masthead (and the range light, which is the same lamp): the roof and mast round it.")]
        [SerializeField] private Glow _masthead = new Glow(0.75f, 0.6f);
        [Tooltip("The anchor light: dimmer than the masthead.")]
        [SerializeField] private Glow _anchorLight = new Glow(0.75f, 0.4f);
        [Tooltip("The searchlight's drum: the roof around it (its beam is drawn by the beam, not here).")]
        [SerializeField] private Glow _searchlight = new Glow(1.0f, 0.6f);
        [Tooltip("The deck light under the roof's after edge: a warm pool on the working deck, its crew and gear.")]
        [SerializeField] private Glow _deckLight = new Glow(3.2f, 2f);
        [Tooltip("The deck light's colour (a warm work flood).")]
        [SerializeField] private Color _deckLightColor = new Color(1f, 0.86f, 0.62f, 1f);

        [Tooltip("A dory's lantern: a small warm glow over her forward thwart and whoever sits by it.")]
        [SerializeField] private Glow _lantern = new Glow(1.6f, 0.6f);
        [Tooltip("The lantern's colour (a wick's warm flame).")]
        [SerializeField] private Color _lanternColor = new Color(1f, 0.78f, 0.48f, 1f);

        [Tooltip("The colour the white lamps (stern, masthead, anchor, searchlight) throw on her: the cabin windows' " +
                 "warm family, so their spill reads as lamplight and not as a cold grey disc. The sidelights keep red and green.")]
        [SerializeField] private Color _spillColor = new Color(1f, 0.80f, 0.46f, 1f);

        [Header("The light's shape")]
        [Tooltip("The deck light's pool is drawn out aft along her length by this much (1 = round).")]
        [Min(1f)] [SerializeField] private float _deckLightAftStretch = 3f;
        [Tooltip("The searchlight lights only ahead of its lens, inside this full cone angle, degrees (no ring behind it).")]
        [Range(1f, 180f)] [SerializeField] private float _searchlightConeDegrees = 70f;

        [Header("Work lights' darkness rule (the lamps' own)")]
        [Tooltip("Tint luminance under which a work light is fully on.")]
        [Range(0f, 1f)] [SerializeField] private float _workGateThreshold = 0.12f;
        [Tooltip("How far above the threshold it fades out.")]
        [Range(0f, 1f)] [SerializeField] private float _workGateSoftness = 0.35f;

        [Header("The look")]
        [Tooltip("How many flat bands the glow is cut into (no gradient, no dither).")]
        [Range(1, 6)] [SerializeField] private int _bands = 4;

        [Tooltip("How the bands step down: each band's brightness is (its share)^this, so the outermost is " +
                 "(1/bands)^this, barely above the dark. 1 = even steps.")]
        [Range(0.5f, 4f)] [SerializeField] private float _bandCurve = 3f;

        [Tooltip("How the light falls off with distance before it is cut into bands: the share is " +
                 "(1 - distance/reach)^this. Under 1 holds the light up near the lamp and drops it late.")]
        [Range(0.2f, 2f)] [SerializeField] private float _falloffPower = 0.5f;

        [Tooltip("How far the light wraps past side-on: 0 = a face takes light only as it turns toward the lamp; " +
                 "higher lets a face side-on to it (a figure standing under the deck light, a coaming) take some.")]
        [Range(0f, 1f)] [SerializeField] private float _facingWrap = 0.4f;

        [Tooltip("How much of the surface's own hue the lamp's light ignores (0 = lit paint keeps its hue, so warm " +
                 "light on a blue-grey deck goes olive; 1 = only its brightness counts, so the deck takes the lamp's colour).")]
        [Range(0f, 1f)] [SerializeField] private float _surfaceHueTakenOut = 1f;

        [Tooltip("A floor added to every surface's answer, so a wash still shows on near-black planking.")]
        [Range(0f, 1f)] [SerializeField] private float _surfaceFloor = 0.06f;

        [Tooltip("How much of the night tint's hue is divided out of the lamp colour (1 = the light comes out of the " +
                 "night in the lamp's own colour; 0 = graded by the night like everything else).")]
        [Range(0f, 1f)] [SerializeField] private float _tintHueCompensation = 1f;

        [Tooltip("The lens radius, metres: inside it the fitting is self-lit, whichever way its face turns.")]
        [Min(0f)] [SerializeField] private float _lensRadiusMetres = 0.06f;

        [Tooltip("How much brighter the self-lit lens is than the strongest band of its glow.")]
        [Min(0f)] [SerializeField] private float _lensGainMultiple = 2.5f;

        [Tooltip("The most any lamp's glow may multiply a surface by, over the night's ambient (a ceiling, as the pools have).")]
        [Min(1f)] [SerializeField] private float _maxGain = 80f;

        [Tooltip("A sidelight is shown only to its own side: its glow fades out over this much of the camera-facing " +
                 "share of its lens normal (0 = edge-on) and is gone once the lens faces away from the camera.")]
        [Range(0.01f, 1f)] [SerializeField] private float _hiddenSideFade = 0.15f;

        /// <summary>The master switch (a fixture's A/B, the owner's way back).</summary>
        public bool Enabled { get => _enabled; set => _enabled = value; }
        public int Bands => Mathf.Clamp(_bands, 1, 6);
        public float LensRadiusMetres => Mathf.Max(0f, _lensRadiusMetres);
        public float LensGainMultiple => Mathf.Max(0f, _lensGainMultiple);
        public float MaxGain => Mathf.Max(1f, _maxGain);
        public float BandCurve => Mathf.Clamp(_bandCurve, 0.5f, 4f);
        public float FalloffPower => Mathf.Clamp(_falloffPower, 0.2f, 2f);
        public float FacingWrap => Mathf.Clamp01(_facingWrap);
        public float SurfaceHueTakenOut => Mathf.Clamp01(_surfaceHueTakenOut);
        public float SurfaceFloor => Mathf.Clamp01(_surfaceFloor);
        public float TintHueCompensation => Mathf.Clamp01(_tintHueCompensation);
        public Color SpillColor => _spillColor;
        public float DeckLightAftStretch => Mathf.Max(1f, _deckLightAftStretch);
        public float SearchlightConeDegrees => Mathf.Clamp(_searchlightConeDegrees, 1f, 180f);

        /// <summary>The colour a lamp of this kind throws on her: the sidelights their own, the rest the spill colour.</summary>
        public Color SpillFor(HullLampKind kind, Color lampColor) =>
            kind == HullLampKind.PortSidelight || kind == HullLampKind.StarboardSidelight ? lampColor : _spillColor;
        public float WorkGateThreshold => _workGateThreshold;
        public float WorkGateSoftness => _workGateSoftness;

        /// <summary>The glow and colour of one kind of work light.</summary>
        public Glow ForWork(BoatLampFittingSet.WorkLightKind kind, out Color color)
        {
            if (kind == BoatLampFittingSet.WorkLightKind.Lantern) { color = _lanternColor; return _lantern; }
            color = _deckLightColor;
            return _deckLight;
        }

        public float HiddenSideFade => Mathf.Clamp(_hiddenSideFade, 0.01f, 1f);

        /// <summary>How much of a flush lamp's glow shows, from the camera-facing share of its lens normal
        /// (positive toward the camera): 1 facing the camera, 0 once it faces away.</summary>
        public float SideShown(float cameraFacing) => Mathf.Clamp01(cameraFacing / HiddenSideFade);

        /// <summary>The glow of one lamp kind (zero for the cabin, whose windows are its own glow).</summary>
        public Glow For(HullLampKind kind)
        {
            switch (kind)
            {
                case HullLampKind.PortSidelight:
                case HullLampKind.StarboardSidelight: return _sidelight;
                case HullLampKind.SternLight:         return _sternLight;
                case HullLampKind.Masthead:
                case HullLampKind.RangeLight:         return _masthead;
                case HullLampKind.AnchorLight:        return _anchorLight;
                case HullLampKind.Spotlight:          return _searchlight;
                default:                              return default;
            }
        }

        private static BoatLampGlowLook s_Current;

        /// <summary>The shipped <c>Resources/BoatLampGlowLook.asset</c>, else the built-in defaults. Set to
        /// override (a test, a fixture); null goes back to the shipped asset.</summary>
        public static BoatLampGlowLook Current
        {
            get
            {
                if (s_Current != null) return s_Current;
                s_Current = Resources.Load<BoatLampGlowLook>(ResourcePath);
                if (s_Current == null)
                {
                    s_Current = CreateInstance<BoatLampGlowLook>();
                    s_Current.name = "BoatLampGlowLook (built-in default)";
                    s_Current.hideFlags = HideFlags.HideAndDontSave;
                }
                return s_Current;
            }
            set => s_Current = value;
        }
    }
}
