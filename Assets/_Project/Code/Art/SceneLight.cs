using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// A reusable, drop-on ADDITIVE 2D LIGHT (ADR 0016): the first concrete payoff of the day/night system —
    /// a stylized glow that CUTS THROUGH the dark night frame. Attach it to any object (a boat bow, a lamp
    /// post, a window) and it draws a soft CONE or RADIAL glow as an ADDITIVE quad ABOVE the day/night
    /// MULTIPLY overlay (ADR 0013), so it brightens the darkened frame — a lantern punching a hole in the
    /// dark. It AUTO-GATES to night: the <c>HiddenHarbours/AdditiveLight</c> shader reads the published
    /// <c>_DayNightTint</c> and scales the glow by the frame darkness, so a light is ~invisible at noon and
    /// full at night with ZERO per-light coupling to the cycle (this component just positions/orients/colours
    /// the quad and pushes the tunables; the gate is in the shader, mirrored + unit-tested in
    /// <see cref="LightMath"/>).
    ///
    /// <para><b>Why an additive quad, not a URP Light2D (ADR 0016).</b> The project's sprites are
    /// Sprite-UNLIT and night is a full-screen multiply overlay — a Light2D would do nothing. An additive
    /// quad drawn above the overlay (<c>sortingOrder</c> &gt; the overlay's ~32760) is the renderer-agnostic
    /// way to add brightness back. Visual-only: drives no sim, saves nothing (rule 5).</para>
    ///
    /// <para><b>Pooled, no per-frame alloc (rule 7).</b> ONE child quad (a <see cref="MeshRenderer"/> over a
    /// shared 1×1 mesh) is created ONCE and reused; the shape runs entirely in the shader; every light shares
    /// the one <c>Resources/AdditiveLight.mat</c> material via a <see cref="MaterialPropertyBlock"/>
    /// (GPU-batch friendly). The recompute (flicker) is on a throttled tick; the pose follows every frame.</para>
    ///
    /// <para><b>Mirrors the project's drop-on pattern</b> (<see cref="SpriteShadow"/> / <see cref="CottageDayNight"/>):
    /// no scene wiring beyond attaching it (or via the "Hidden Harbours ▸ Lighting ▸ Add Light to Selection"
    /// menu / the "Build Light Test" demo). <b>Determinism (rule 5):</b> the flicker is a deterministic hash
    /// of <c>(seed, time)</c> — never <see cref="System.Random"/>.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SceneLight : MonoBehaviour
    {
        /// <summary>The glow shape: a directional <see cref="Cone"/> beam or a round <see cref="Radial"/> halo.</summary>
        public enum LightShape { Cone, Radial }

        private const string LightMaterialPath = "AdditiveLight";          // Resources/AdditiveLight.mat
        private const string LightShaderName   = "HiddenHarbours/AdditiveLight";

        private static readonly int IdLightColor     = Shader.PropertyToID("_LightColor");
        private static readonly int IdIntensity      = Shader.PropertyToID("_Intensity");
        private static readonly int IdConeHalfAngle  = Shader.PropertyToID("_ConeHalfAngle");
        private static readonly int IdAngularSoft    = Shader.PropertyToID("_AngularSoftness");
        private static readonly int IdEdgeSoftness   = Shader.PropertyToID("_EdgeSoftness");
        private static readonly int IdCoreBoost      = Shader.PropertyToID("_CoreBoost");
        private static readonly int IdGateThreshold  = Shader.PropertyToID("_GateThreshold");
        private static readonly int IdGateSoftness   = Shader.PropertyToID("_GateSoftness");
        private static readonly int IdGateFallback   = Shader.PropertyToID("_GateFallback");
        private static readonly int IdGateStagger    = Shader.PropertyToID("_GateStagger");
        private static readonly int IdLampPos        = Shader.PropertyToID("_LampPos");
        private static readonly int IdThrow          = Shader.PropertyToID("_Throw");
        private static readonly int IdCoreRadius     = Shader.PropertyToID("_CoreRadius");
        private static readonly int IdHaloStrength   = Shader.PropertyToID("_HaloStrength");
        private static readonly int IdBandSteps      = Shader.PropertyToID("_BandSteps");
        private static readonly int IdCoreWhiten     = Shader.PropertyToID("_CoreWhiten");
        private static readonly int IdPixelGrid      = Shader.PropertyToID("_PixelGrid");
        private static readonly int IdGlassCore      = Shader.PropertyToID("_GlassCore");
        private static readonly int IdGlassRim       = Shader.PropertyToID("_GlassRim");
        private static readonly int IdGlassWhiten    = Shader.PropertyToID("_GlassWhiten");
        private static readonly int IdGlassRimLevel  = Shader.PropertyToID("_GlassRimLevel");
        private static readonly int IdGlassTail      = Shader.PropertyToID("_GlassTail");
        private static readonly int IdGlassTailScale = Shader.PropertyToID("_GlassTailScale");
        private static readonly int IdGlassBands     = Shader.PropertyToID("_GlassBands");
        private static readonly int IdGlassHot       = Shader.PropertyToID("_GlassHot");
        private static readonly int IdGlassBody      = Shader.PropertyToID("_GlassBody");
        private static readonly int IdGlassBodyWhiten = Shader.PropertyToID("_GlassBodyWhiten");
        private static readonly int IdGlassRimFade   = Shader.PropertyToID("_GlassRimFade");
        private static readonly int IdStreakMode     = Shader.PropertyToID("_StreakMode");
        private static readonly int IdStreakLook     = Shader.PropertyToID("_StreakLook");
        private static readonly int IdStreakTime     = Shader.PropertyToID("_StreakTime");
        internal static readonly int IdInWorld       = Shader.PropertyToID("_InWorld");

        // ONE shared fallback material for the missing-Resources path, minted at most once across ALL lights
        // (the normal path loads Resources/AdditiveLight.mat). A per-instance material would leak + break the
        // shared-material batching this component relies on.
        private static Material _sharedFallbackMaterial;

        [Header("Shape")]
        [Tooltip("Cone = a directional BEAM (boat spotlight, torch). Radial = a round HALO (lantern, " +
                 "worklight, window glow). A cone with a 180 deg half-angle is effectively radial.")]
        [SerializeField] private LightShape _shape = LightShape.Cone;

        [Tooltip("Cone HALF-ANGLE in degrees: small = a tight beam, 180 = a full round glow. Ignored when " +
                 "Shape is Radial (treated as 180).")]
        [Range(0f, 180f)] [SerializeField] private float _coneHalfAngle = 30f;

        [Tooltip("How far the light throws (world units / metres) from its origin to the dark edge of the glow.")]
        [Min(0.01f)] [SerializeField] private float _range = 6f;

        [Header("Colour and strength")]
        [Tooltip("The light colour. A warm low-amber reads as a lantern/spotlight over the cold North-Atlantic " +
                 "night; a cool white reads as a worklight/LED. HDR allowed for a hot core.")]
        [ColorUsage(true, true)] [SerializeField] private Color _color = new Color(1f, 0.86f, 0.6f, 1f);

        [Tooltip("Master intensity multiplier. Higher = a brighter, further-reaching glow. The night-gate and " +
                 "flicker scale this down; daytime gates it to ~0.")]
        [Min(0f)] [SerializeField] private float _intensity = 1.2f;

        [Header("Softness")]
        [Tooltip("Radial edge softness: 0 = a fairly hard disc, 1 = a very soft halo that fades gently to the edge.")]
        [Range(0f, 1f)] [SerializeField] private float _edgeSoftness = 0.6f;

        [Tooltip("Angular edge softness of the cone (fraction of the half-angle the beam edge feathers over). " +
                 "0 = a hard-edged cone, 1 = a very soft-edged beam. Ignored for a radial.")]
        [Range(0f, 1f)] [SerializeField] private float _angularSoftness = 0.4f;

        [Tooltip("Bright core boost near the lamp so the source reads as a hot point. 0 = no extra core.")]
        [Range(0f, 4f)] [SerializeField] private float _coreBoost = 1f;

        [Header("Lamp look (a hard core and a banded halo; all zero = the smooth glow)")]
        [Tooltip("Radius of the HARD hot core, metres. Above 0 the light is drawn as a LAMP: a flat hot " +
                 "disc this big with a faint halo out to Range, instead of one smooth gradient. 0 = the " +
                 "smooth glow every placed light has always been.")]
        [Min(0f)] [SerializeField] private float _coreRadiusMetres;

        [Tooltip("How bright the halo is next to the core (core = 1). Only read when the core radius is " +
                 "above 0. Small = a lamp with a whisper of glow round it.")]
        [Range(0f, 1f)] [SerializeField] private float _haloStrength;

        [Tooltip("How many flat BANDS the falloff is cut into. 0 = a smooth gradient. 2 or 3 reads as " +
                 "pixel art; a smooth disc in a pixel frame reads as a floating ball.")]
        [Range(0, MaxBandSteps)] [SerializeField] private int _bandSteps;

        [Tooltip("How far the core is pulled toward white (0 = the lamp's own colour, 1 = white). A red " +
                 "sidelight wants little of it or it stops being red.")]
        [Range(0f, 1f)] [SerializeField] private float _coreWhiten;

        [Tooltip("Art pixels per metre the glow is snapped to, so its bands are built of whole pixels. " +
                 "0 = no snap (the smooth, resolution-free glow).")]
        [Min(0f)] [SerializeField] private float _pixelsPerMetre;

        [Tooltip("Does this light draw its own additive glow? OFF = it draws nothing on top of the frame " +
                 "and only lights the ground through its pool (ReachMetres) and throws its shadows. A " +
                 "cabin's window spill is one: its light belongs ON the deck, not over it.")]
        [SerializeField] private bool _drawsBloom = true;

        [Header("Night gate (auto-fade with the day/night cycle)")]
        [Tooltip("Frame DARKNESS (0 = bright noon .. 1 = pitch black) at/below which the light is fully OFF, so " +
                 "it can't wash daytime out. The light fades in above this.")]
        [Range(0f, 1f)] [SerializeField] private float _gateThreshold = 0.12f;

        [Tooltip("Width of the fade-in band above the threshold. Small = a hard switch at dusk; wide = a slow " +
                 "ramp through twilight.")]
        [Range(0f, 1f)] [SerializeField] private float _gateSoftness = 0.35f;

        [Tooltip("What the light shows when the day/night cycle ISN'T running (EditMode / a bare art scene / " +
                 "the demo before Play): 1 = fully show (so you can see + tune the beam), 0 = hidden. Mirrors " +
                 "how the water shader treats an unset tint.")]
        [Range(0f, 1f)] [SerializeField] private float _gateFallback = 1f;

        [Header("Flicker (deterministic, optional)")]
        [Tooltip("Flicker amount: 0 = steady, up to 1 = a strong torch-like wobble. Deterministic (a hash of " +
                 "seed + time, never System.Random) — rule 5.")]
        [Range(0f, 1f)] [SerializeField] private float _flickerAmount = 0f;

        [Tooltip("Flicker speed multiplier. Higher = a faster, more nervous wobble.")]
        [Min(0f)] [SerializeField] private float _flickerSpeed = 1f;

        [Tooltip("Does the ground pool flicker with this light's own flicker? Off (every lamp until now): the pool " +
                 "is steady while the bloom breathes. On for a flame with no drawn bloom (the tavern's hearth), whose " +
                 "only picture is the light on the floor.")]
        [SerializeField] private bool _poolFlickers;

        [Header("Render")]
        [Tooltip("Sorting order of the additive light quad. MUST be ABOVE the day/night overlay (~32760) so the " +
                 "light brightens the darkened frame instead of being darkened by it.")]
        [SerializeField] private int _sortingOrder = MaxSortingOrder;

        /// <summary>
        /// <b>The highest sorting order Unity can actually store</b> — and the reason this constant has
        /// to exist at all.
        ///
        /// <para><c>Renderer.sortingOrder</c> is a <b>signed 16-bit</b> field. The property is typed
        /// <c>int</c>, it accepts any int you hand it without a warning, and it then WRAPS: this light
        /// shipped asking for <b>32770</b> and the renderer stored <b>−32766</b> — 32770 − 65536 — which
        /// is not "above the day/night overlay" but below every sprite in the world, the sea and the
        /// seabed included. Measured in the running game on 2026-08-28: the quad's own renderer
        /// reported <c>order = −32766</c>.</para>
        ///
        /// <para><b>This is what ADR 0016's two failed "quad-sort fixes" were fighting.</b> The ADR
        /// concluded the URP 2D renderer would not composite an additive mesh over the custom-shader
        /// water and built an in-shader water term to get round it; the asymmetry it found most telling
        /// — that the day/night overlay DOES draw over the water — has a simpler explanation than depth
        /// ordering: the overlay asks for ~32760, which fits in a short, and the light asked for 32770,
        /// which does not. The in-shader water path stays exactly as it is (it is shipped, tuned, and it
        /// composes the beam with the foam and the reflections in a way a quad on top never could); this
        /// only makes the LAND quad land where its own doc always said it did.</para>
        /// </summary>
        public const int MaxSortingOrder = short.MaxValue;   // 32767

        [Tooltip("Depth (metres) IN FRONT of the active camera to place the light quad each frame, mirroring how " +
                 "the day/night overlay sits at the camera (so the light reliably composites ABOVE the world). " +
                 "This fixes the URP-2D mesh-vs-sprite ordering quirk where a light at the SAME world depth as a " +
                 "big water/ground SPRITE could be overdrawn by it despite a higher sorting order: pinning the " +
                 "quad's depth to the camera (like the overlay) plus the Sort-as-2D group below makes the high " +
                 "sorting order win against every sprite. The quad's X/Y still track the lamp in world space; " +
                 "only its DEPTH along the view axis is camera-relative. 0 = leave the quad at world depth (the " +
                 "old behaviour). The light is depth-test-Always + additive, so this never affects the look — " +
                 "only the compositing order.")]
        [Min(0f)] [SerializeField] private float _cameraDepthOffset = DefaultCameraDepthOffset;

        /// <summary>
        /// The shipped depth pin of a light quad (metres in front of the camera). Named so the
        /// lamp-shadow quads can sit strictly NEARER (<see cref="LampShadowSystem.ShadowDepthOffset"/>)
        /// and so draw AFTER the glow at the same sorting order — the tie the 2D renderer breaks
        /// back-to-front. A test pins the ordering of the three constants.
        /// </summary>
        public const float DefaultCameraDepthOffset = 0.1f;

        [Header("Cast shadows (ADR 0016, lights PR B)")]
        [Tooltip("Does this lamp throw shadows? A caster inside its range throws its silhouette AWAY " +
                 "from the lamp, at the lamp's own falloff there. Off = the glow alone, exactly as before.")]
        [SerializeField] private bool _castsShadows = true;

        [Tooltip("How high the lamp sits above the ground (or water) its casters stand on, metres. It is " +
                 "what makes a lamp not the sun: a low lamp throws a long rake behind a far caster, a high " +
                 "one a stub. The cast shadows read it, and so does the ground POOL — it is what shapes a " +
                 "pool instead of stamping a disc. The bloom is unchanged by it.")]
        [Min(0f)] [SerializeField] private float _lampHeightMeters = DefaultLampHeightMeters;

        [Tooltip("How far UP the drawn art this lamp's own fitting sits, metres — a lantern on a post, a " +
                 "lens on a swan neck. The BLOOM is drawn there; the pool and the cast shadows still work " +
                 "from the foot, because that is where the lamp stands on the ground. 0 = the fitting is at " +
                 "the transform (a window glow, a boat's lamp mounted where its anchor already is).")]
        [Min(0f)] [SerializeField] private float _bloomLiftMetres;

        [Tooltip("How far this lamp LIGHTS the ground, metres — its pool, which is NOT the same as Range. " +
                 "Range is the BLOOM: how big the lit fitting looks. This is the patch of ground the lamp " +
                 "makes brighter, drawn by LampPoolSystem. 0 = this lamp casts no pool (a boat's sidelight " +
                 "is a signal, not a floodlight). LightPresets.Apply sets it from ReachMetres; the " +
                 "searchlight sets it from its own throw.")]
        [Min(0f)] [SerializeField] private float _reachMetres;

        [Tooltip("Is this lamp INSIDE a room (a barroom's wall lamp, a kitchen lantern)? ON: its pool adds " +
                 "the room's own colours under the lamp's own colour, and only the unlit part of the room " +
                 "keeps the evening tint (LightMath.IndoorPoolColor, dialled by the LampShadowProfile). OFF: " +
                 "the pool scales the tinted frame as every outdoor lamp does.")]
        [SerializeField] private bool _indoor;

        [Tooltip("This lamp's own ceiling on how far its pool may lift the ground (the multiply's gain). 0 = the " +
                 "profile's ceiling for every lamp, as before. A near-white floodlight over pale concrete reaches " +
                 "white at the shared ceiling; a lower one here keeps the concrete's colour and texture.")]
        [Min(0f)] [SerializeField] private float _poolMaxGain;

        /// <summary>The height a lamp that never said (2.5 m — the searchlight's own shipped figure).</summary>
        public const float DefaultLampHeightMeters = 2.5f;

        [Tooltip("Local offset of the light ORIGIN from this transform (metres), e.g. push a boat spotlight to " +
                 "the bow. For a cone the beam is thrown along this transform's local UP (the boat heading).")]
        [SerializeField] private Vector2 _originOffset = Vector2.zero;

        [Tooltip("How often (Hz) the flicker/gate values are recomputed + pushed. The light is slow; a few Hz " +
                 "is plenty. The quad POSE follows every frame regardless.")]
        [Min(1f)] [SerializeField] private float _refreshHz = 20f;

        private Transform _quad;
        private MeshRenderer _quadRenderer;
        [System.NonSerialized] private Color _drawnColor;
        private UnityEngine.Rendering.SortingGroup _sortingGroup;   // Sort-as-2D so the mesh beats sprites by order
        private MaterialPropertyBlock _mpb;
        private int _flickerSeed;
        private float _timer;
        private static Mesh _sharedMesh;

        // ---- glowing glass (GlassLook) — stamped at runtime from data, never serialized ----
        [System.NonSerialized] private GlassLook.Lens _glass;
        [System.NonSerialized] private float _glassWhiten;
        [System.NonSerialized] private float _glassPixelsPerMetre;
        [System.NonSerialized] private GlassLook.Streak _streak;
        [System.NonSerialized] private float _streakPixelsPerMetre;
        private Transform _streakQuad;
        private MeshRenderer _streakRenderer;
        private UnityEngine.Rendering.SortingGroup _streakSorting;
        private MaterialPropertyBlock _streakMpb;
        private bool _staggers;

        // ---- occlusion (GlassLook): sort among the world, behind whatever stands in front ----
        [System.NonSerialized] private bool _worldSort;
        [System.NonSerialized] private bool _carrierResolved;
        private UnityEngine.Rendering.SortingGroup _carrierGroup;
        private SpriteRenderer _carrierSprite;

        /// <summary>Rungs a lamp sorts over the thing that carries it: one, so it draws over its own
        /// post or hull and under anything that stands a quarter metre or more nearer the camera.</summary>
        public const int RungsOverCarrier = 1;

        /// <summary>Where a lamp's streak sorts when it sorts among the world: the north row of the
        /// wharf deck, over the sea and under every other deck row, every hull and everything standing.
        /// No whole order lies between the sea (-5) and that row (-4), so the tie with the row itself is
        /// broken by <see cref="StreakRenderQueue"/>.</summary>
        public const int StreakWorldOrder = SortingBands.WharfDeckMin;

        /// <summary>The streak's render queue: one under the transparent queue every sprite and deck row
        /// draws in. Among renderers at the same layer and order the 2D renderer draws the lower queue
        /// first, so the north deck row (order -4, queue 3000) draws over a streak at -4 instead of tying
        /// with it.</summary>
        public const int StreakRenderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 1;
        private static Material _streakMaterial;

        /// <summary>The streak's shared material: the light material at <see cref="StreakRenderQueue"/>,
        /// one instance for every streak (made once, never per lamp).</summary>
        public static Material SharedStreakMaterial()
        {
            Material light = SharedLightMaterial();
            if (light == null) return null;
            if (_streakMaterial == null || _streakMaterial.shader != light.shader)
                _streakMaterial = new Material(light)
                {
                    name = "AdditiveLight streak (runtime shared)", hideFlags = HideFlags.DontSave,
                    renderQueue = StreakRenderQueue,
                };
            return _streakMaterial;
        }

        /// <summary>The highest order a lamp sorting among the world may take: under the day/night tint,
        /// whose darkening the shader then undoes for the light alone.</summary>
        public const int WorldSortCeiling = SortingBands.WorldTint - 1;

        // ---- public surface (so BoatSpotlight / tools drive a light without touching serialized fields) ----

        /// <summary>
        /// The sorting order actually written to the quad — the serialized wish, clamped into the
        /// signed 16-bit range the renderer stores it in. Clamped rather than wrapped, because the two
        /// answers are opposites: a wrap puts the light at the very BOTTOM of the world, which is
        /// indistinguishable from the light being broken, and it fails silently.
        /// </summary>
        public int SafeSortingOrder => Mathf.Clamp(_sortingOrder, short.MinValue, MaxSortingOrder);

        /// <summary>The glow shape (cone beam vs round halo).</summary>
        public LightShape Shape { get => _shape; set => _shape = value; }
        /// <summary>Cone half-angle in degrees (ignored for a radial; 180 = full radial).</summary>
        public float ConeHalfAngle { get => _coneHalfAngle; set => _coneHalfAngle = Mathf.Clamp(value, 0f, 180f); }
        /// <summary>Throw distance (world units).</summary>
        public float Range { get => _range; set => _range = Mathf.Max(0.01f, value); }
        /// <summary>Light colour.</summary>
        public Color Color { get => _color; set => _color = value; }
        /// <summary>The colour the lamp's own glass and bloom were last drawn with (the last throttled push).
        /// Follows <see cref="Color"/> at the next tick, or at once after <see cref="PushLookNow"/>.</summary>
        public Color DrawnColour => _drawnColor;
        /// <summary>Push colour, strength and look to the bloom and glass NOW instead of at the next throttled
        /// tick: a recolour (the lamp palette) shows on the lamp's head the frame it lands, also while the game
        /// clock or the engine is paused. No allocation.</summary>
        public void PushLookNow() => Tick();
        /// <summary>Master intensity (pre-gate / pre-flicker).</summary>
        public float Intensity { get => _intensity; set => _intensity = Mathf.Max(0f, value); }
        /// <summary>Local origin offset from this transform (e.g. the bow).</summary>
        public Vector2 OriginOffset { get => _originOffset; set => _originOffset = value; }
        /// <summary>Deterministic flicker amount (0 steady .. 1 strong).</summary>
        public float FlickerAmount { get => _flickerAmount; set => _flickerAmount = Mathf.Clamp01(value); }
        /// <summary>Does the ground pool (<see cref="LampPoolSystem"/>) flicker with this light's flicker?</summary>
        public bool PoolFlickers { get => _poolFlickers; set => _poolFlickers = value; }
        /// <summary>The share of this lamp's light a sheet of blown spray is taking at the moment, 0 to 1: bloom and
        /// pool alike (<see cref="GaleSpray"/>). 0 in any ordinary wind; never saved, never authored.</summary>
        public float PassingSpray { get => _passingSpray; set => _passingSpray = Mathf.Clamp01(value); }
        private float _passingSpray;

        /// <summary>The share of its intensity the ground pool takes now: this light's deterministic flicker (the same
        /// one its bloom takes) when <see cref="PoolFlickers"/> is on, else exactly 1.</summary>
        public float PoolFlickerNow()
        {
            return (_poolFlickers ? FlickerNow() : 1f) * (1f - _passingSpray);
        }

        // Deterministic flicker (rule 5): a pure hash of (seed, time). Use the unscaled game time so it is
        // reproducible and pause-aware; it is purely cosmetic and saves nothing. One read for the bloom and the pool.
        private float FlickerNow() => FlickerAt(FlickerSeed(), FlickerSeconds());

        private static int FlickerSeed() => GameServices.Environment != null ? GameServices.Environment.WorldSeed : 0;

        private static double FlickerSeconds()
        {
            double seconds = GameServices.Clock != null ? GameServices.Clock.TotalSeconds : Time.timeAsDouble;
            return seconds;
        }
        /// <summary>Radial edge softness (0 hard disc .. 1 soft halo).</summary>
        public float EdgeSoftness { get => _edgeSoftness; set => _edgeSoftness = Mathf.Clamp01(value); }
        /// <summary>Angular (cone) edge softness, as a fraction of the half-angle (0 hard .. 1 soft).</summary>
        public float AngularSoftness { get => _angularSoftness; set => _angularSoftness = Mathf.Clamp01(value); }

        /// <summary>
        /// The bright CORE — a small extra punch right at the lamp so the source reads as a hot point
        /// rather than as a haze (0 = none, the shipped default 1 = the fitting glows).
        ///
        /// <para>Settable since the boat glows were confined (owner's ruling 2026-09-03): a navigation
        /// lamp that shrank to the size of its own fitting needs the core to carry what the radius gave
        /// up, and a window SPILL needs it at zero — the spill's job is a wash on the deck, and a hot
        /// point at the wall would put back the blob the ruling took away.</para>
        /// </summary>
        public float CoreBoost { get => _coreBoost; set => _coreBoost = Mathf.Clamp(value, 0f, 4f); }

        // ---- the LAMP look (owner, 2026-11-13: "boat lights still look off") ----

        /// <summary>
        /// Radius of the HARD hot core, metres (0 = the smooth glow). Above zero the shader stops
        /// drawing one gradient and draws a lamp: a flat hot disc this big, and a faint halo from its
        /// edge out to <see cref="Range"/>. Mirrored headless by <see cref="LightMath.LampShape"/>.
        /// </summary>
        public float CoreRadiusMetres { get => _coreRadiusMetres; set => _coreRadiusMetres = Mathf.Max(0f, value); }
        /// <summary>Halo brightness next to the core's 1 (only read with a core radius above 0).</summary>
        public float HaloStrength { get => _haloStrength; set => _haloStrength = Mathf.Clamp01(value); }
        /// <summary>Flat bands the falloff is cut into (0 = smooth).</summary>
        public int BandSteps { get => _bandSteps; set => _bandSteps = Mathf.Clamp(value, 0, MaxBandSteps); }
        /// <summary>How far the core is pulled toward white (0 = the lamp's colour .. 1 = white).</summary>
        public float CoreWhiten { get => _coreWhiten; set => _coreWhiten = Mathf.Clamp01(value); }
        /// <summary>Art pixels per metre the glow snaps to (0 = no snap).</summary>
        public float PixelsPerMetre { get => _pixelsPerMetre; set => _pixelsPerMetre = Mathf.Max(0f, value); }
        /// <summary>The most bands a falloff may be cut into (past this it is a gradient again).</summary>
        public const int MaxBandSteps = 8;

        /// <summary>
        /// Does this light draw its own additive glow? False = nothing is painted over the frame; the
        /// light still registers, so <see cref="LampPoolSystem"/> pools it (given a
        /// <see cref="ReachMetres"/>) and <see cref="LampShadowSystem"/> throws its shadows.
        /// </summary>
        public bool DrawsBloom
        {
            get => _drawsBloom;
            set { _drawsBloom = value; ApplyQuadEnabled(); }
        }

        /// <summary>Is the additive quad actually drawing right now? Tests and fixtures.</summary>
        public bool BloomVisible => _quadRenderer != null && _quadRenderer.enabled;

        /// <summary>Back to the smooth glow: no core, no bands, no snap, bloom drawn. What
        /// <c>LightPresets.Stamp</c> calls, so a re-stamped light never keeps another look's lamp.</summary>
        public void ClearLampLook()
        {
            _coreRadiusMetres = 0f;
            _haloStrength = 0f;
            _bandSteps = 0;
            _coreWhiten = 0f;
            _pixelsPerMetre = 0f;
            ClearGlass();
            DrawsBloom = true;
        }

        /// <summary>
        /// <b>Glowing glass</b> (<see cref="GlassLook"/>): draw this lamp as a hot core, a rim of its own
        /// colour and a glow that falls off like light, in place of the core-and-halo or smooth glow.
        /// The bloom's SIZE stays <see cref="Range"/>; the glass lives inside it. A lens that is off
        /// (<see cref="GlassLook.Lens.IsOn"/> false) clears the glass.
        /// </summary>
        public void SetGlass(in GlassLook.Lens lens, bool coloured, float pixelsPerMetre)
        {
            _glass = lens;
            _glassWhiten = coloured ? lens.ColouredWhiten : lens.Whiten;
            _glassPixelsPerMetre = Mathf.Max(0f, pixelsPerMetre);
        }

        /// <summary>The broken reflection under this lamp (<see cref="GlassLook.Streak"/>). One more
        /// pooled quad, built only the first time a streak is switched on.</summary>
        public void SetStreak(in GlassLook.Streak streak, float pixelsPerMetre)
        {
            _streak = streak;
            _streakPixelsPerMetre = Mathf.Max(0f, pixelsPerMetre);
            if (_streak.IsOn) EnsureStreakQuad();
            ApplyQuadEnabled();
        }

        /// <summary>No glass and no streak: the look before <see cref="GlassLook"/>.</summary>
        public void ClearGlass()
        {
            _glass = default;
            _glassWhiten = 0f;
            _streak = default;
            _worldSort = false;
            ApplyQuadEnabled();
        }

        /// <summary>
        /// <b>Sort among the world</b> (owner, 2026-11-25: "objects shouldnt glow through objects they
        /// normally wouldnt"). On, the bloom sorts inside the boat's sorting group when one carries it,
        /// else <see cref="RungsOverCarrier"/> over the post's own sprite, else over the decor band's
        /// Y-sort at the lamp's foot, so a hull, a shed, a wall or a figure nearer the camera draws over it as it
        /// would over the lamp itself; the streak sorts at <see cref="StreakWorldOrder"/>, under every
        /// hull, deck and stander. Both then sit under the day/night tint, and the shader divides that
        /// tint back out of the light, so where nothing covers it a lamp adds exactly what it added
        /// before. Off = over everything (<see cref="SafeSortingOrder"/>), the order before.
        /// </summary>
        public void SetWorldSort(bool on)
        {
            _worldSort = on;
            _carrierResolved = false;
        }

        /// <summary>Does this lamp sort among the world? Tests and fixtures.</summary>
        public bool SortsInWorld => _worldSort;

        /// <summary>
        /// Does the bloom sort INSIDE the sorting group that carries it (a boat's), rather than as its own
        /// root element one rung over it? Inside is what a lamp carried by a group does: the group sorts
        /// as one object, so nothing nearer the camera can tie with the lamp, only with the whole boat.
        /// One rung over a root group tied with a hull a quarter metre nearer and could draw through it.
        /// </summary>
        public bool BloomNestsInCarrier => _worldSort && !_hasCarrierOrder && CarrierGroup() != null;

        /// <summary>The order the bloom quad is given now: inside its carrier group, the top of that group
        /// (<see cref="WorldSortCeiling"/> as a local order); otherwise its order among the world.</summary>
        public int BloomSortingOrder =>
            !_worldSort ? SafeSortingOrder
            : BloomNestsInCarrier ? WorldSortCeiling
            : Mathf.Min(CarrierOrder() + RungsOverCarrier, WorldSortCeiling);

        /// <summary>The order the bloom actually competes at among the world: its carrier group's own
        /// order when it nests inside it, else <see cref="BloomSortingOrder"/>.</summary>
        public int BloomWorldOrder => BloomNestsInCarrier ? CarrierGroup().sortingOrder : BloomSortingOrder;

        /// <summary>The order the streak quad is given now.</summary>
        public int StreakSortingOrder => _worldSort ? StreakWorldOrder : SafeSortingOrder;

        private void OnTransformParentChanged() => _carrierResolved = false;

        /// <summary>The order of the thing that carries this lamp: the sorting group its renderers
        /// actually compete in (the outermost, or the first that sorts at the root), else its own or an
        /// ancestor's sprite, else the decor band's Y-sort at its foot. Resolved once, not per frame.</summary>
        private int CarrierOrder()
        {
            if (_hasCarrierOrder) return _carrierOrderOverride;
            if (!_carrierResolved || (_carrierGroup == null && _carrierSprite == null && _carrierWasFound))
                ResolveCarrier();
            if (_carrierGroup != null) return _carrierGroup.sortingOrder;
            if (_carrierSprite != null) return _carrierSprite.sortingOrder;
            return CarrierOrderAtFoot(WorldOrigin.y);
        }

        // ---- the mount (LampMounts): a lamp on a wall, a lamp worn by a figure ----
        [System.NonSerialized] private Vector2 _wallFacing;
        [System.NonSerialized] private float _wallBackMetres, _wallSoftMetres = 0.35f;
        [System.NonSerialized] private bool _hasCarrierOrder;
        [System.NonSerialized] private int _carrierOrderOverride;

        /// <summary>
        /// Fix this lamp to a wall facing <paramref name="facing"/> (zero = free-standing): its ground pool
        /// lights only what is in front of the wall line, <paramref name="wallBackMetres"/> behind its foot,
        /// softened over <paramref name="softMetres"/>. Runtime state, stamped by <see cref="LampMounts"/>;
        /// never saved.
        /// </summary>
        public void SetWallMount(Vector2 facing, float wallBackMetres, float softMetres)
        {
            _wallFacing = facing.sqrMagnitude > 1e-6f ? facing.normalized : Vector2.zero;
            _wallBackMetres = Mathf.Max(0f, wallBackMetres);
            _wallSoftMetres = Mathf.Max(0.01f, softMetres);
        }

        /// <summary>The way the lamp's wall faces (zero = free-standing).</summary>
        public Vector2 WallFacing => _wallFacing;
        /// <summary>How far behind the lamp's foot its wall line stands, metres.</summary>
        public float WallBackMetres => _wallBackMetres;
        /// <summary>The wall line's soft edge, metres.</summary>
        public float WallSoftMetres => _wallSoftMetres;

        // ---- the throw: a lamp held high and tilted down lights the ground AHEAD of its foot ----
        [System.NonSerialized] private float _throwStartMetres, _throwFullMetres;

        /// <summary>
        /// Light a tilted lamp's ground from where its beam's lower edge lands: nothing nearer than
        /// <paramref name="startMetres"/> along the beam axis, full from <paramref name="fullMetres"/>, a
        /// smoothstep between (<see cref="LightMath.ThrowGate"/>). Both zero (the default) = no throw, the
        /// pool runs from the foot as every placed lamp's does. Runtime state, stamped each frame by the
        /// worn <see cref="Headlamp"/> from its lens height (2026-11-25: the light must start at the lamp
        /// on his head, not at his feet); never saved.
        /// </summary>
        public void SetThrow(float startMetres, float fullMetres)
        {
            _throwStartMetres = Mathf.Max(0f, startMetres);
            _throwFullMetres = Mathf.Max(_throwStartMetres, fullMetres);
        }

        /// <summary>Where along the beam the lit ground begins, metres from the foot (0 = at the foot).</summary>
        public float ThrowStartMetres => _throwStartMetres;
        /// <summary>Where along the beam the lit ground is at full strength, metres from the foot.</summary>
        public float ThrowFullMetres => _throwFullMetres;
        /// <summary>Does this lamp throw its light ahead (a tilted, worn lamp)?</summary>
        public bool HasThrow => _throwFullMetres > _throwStartMetres + 1e-4f;

        /// <summary>
        /// Sort over a carrier the hierarchy cannot find: the order of the thing that wears this lamp (the
        /// headlamp's drawn fitting on his head). The bloom then sorts one rung over it, among the world.
        /// Null hands it back to the hierarchy.
        /// </summary>
        public void SetCarrierOrder(int? order)
        {
            _hasCarrierOrder = order.HasValue;
            _carrierOrderOverride = order ?? 0;
        }

        /// <summary>The carrier's sorting group, resolved once; null when it has none.</summary>
        private UnityEngine.Rendering.SortingGroup CarrierGroup()
        {
            if (!_carrierResolved || (_carrierGroup == null && _carrierSprite == null && _carrierWasFound))
                ResolveCarrier();
            return _carrierGroup;
        }

        [System.NonSerialized] private bool _carrierWasFound;

        private void ResolveCarrier()
        {
            _carrierResolved = true;
            _carrierGroup = OuterSortingGroup(transform);
            _carrierSprite = _carrierGroup == null ? GetComponentInParent<SpriteRenderer>() : null;
            _carrierWasFound = _carrierGroup != null || _carrierSprite != null;
        }

        /// <summary>The sorting group a renderer under <paramref name="from"/> really sorts in: walking up,
        /// the first group that sorts at the root, else the outermost. Null when there is none.</summary>
        public static UnityEngine.Rendering.SortingGroup OuterSortingGroup(Transform from)
        {
            UnityEngine.Rendering.SortingGroup found = null;
            for (Transform n = from; n != null; n = n.parent)
            {
                var g = n.GetComponent<UnityEngine.Rendering.SortingGroup>();
                if (g == null || !g.enabled) continue;
                found = g;
                if (g.sortAtRoot) break;
            }
            return found;
        }

        /// <summary>The decor band's Y-sort at a lamp's foot: the order of a thing standing there.</summary>
        public static int CarrierOrderAtFoot(float footY) =>
            YSortSprite.OrderFor(footY, SortingBands.DecorBase, SortingBands.OrdersPerMetre,
                                 SortingBands.DecorFloor, SortingBands.DecorCeiling);

        /// <summary>Is this lamp drawn as glowing glass? Tests and fixtures.</summary>
        public bool HasGlass => _glass.IsOn;
        /// <summary>The glass in force (default when none).</summary>
        public GlassLook.Lens Glass => _glass;
        /// <summary>The streak in force (default when none).</summary>
        public GlassLook.Streak Streak => _streak;
        /// <summary>Is the reflection streak actually drawing right now? Tests and fixtures.</summary>
        public bool StreakVisible => _streakRenderer != null && _streakRenderer.enabled;

        private void ApplyQuadEnabled()
        {
            if (_quadRenderer == null) return;
            _quadRenderer.enabled = _drawsBloom && isActiveAndEnabled && _quadRenderer.sharedMaterial != null;
            if (_streakRenderer != null)
                _streakRenderer.enabled = _quadRenderer.enabled && _streak.IsOn && _streakRenderer.sharedMaterial != null;
        }

        // ---- what the lamp-shadow system reads (ADR 0016, lights PR B) ----

        /// <summary>Does this lamp throw cast shadows (<see cref="LampShadowSystem"/>)?</summary>
        public bool CastsShadows { get => _castsShadows; set => _castsShadows = value; }
        /// <summary>Lamp height above its casters' ground, metres — the cast shadows' rake lever, and what
        /// gives the ground pool its shape.</summary>
        public float LampHeightMeters { get => _lampHeightMeters; set => _lampHeightMeters = Mathf.Max(0f, value); }

        /// <summary>
        /// <b>How far up the drawn art the lit FITTING sits</b>, metres — the lantern on its post, the lens
        /// on its swan neck. The bloom is drawn THERE; <see cref="WorldOrigin"/>, and therefore the ground
        /// pool and every cast shadow, stays at the foot, because that is where the lamp stands.
        ///
        /// <para><b>⚠ It exists because the owner looked at the plates and said so</b> (2026-09-05):
        /// <i>"the glow emitters seem to always be at the base and not the lantern lens."</i> He was right,
        /// and it had been true since lamp posts were placed. The reason is a fossil: the
        /// <c>Lightpost</c> preset's origin offset is (0, −0.2), nudged DOWN — which was correct when the
        /// thing being drawn was a POOL that should fall just below the head, and became wrong the moment
        /// #733 made the quad the FITTING instead. A fitting-sized glow at the foot of a post is a lamp
        /// that glows out of its own base.</para>
        ///
        /// <para>Set from the piece's published head height (<c>LampPosts.HeadHeightMetres</c>), so it is
        /// read off the art like everything else about these lamps and never guessed.</para>
        /// </summary>
        public float BloomLiftMetres { get => _bloomLiftMetres; set => _bloomLiftMetres = Mathf.Max(0f, value); }

        /// <summary>The world point the BLOOM is drawn at — the lamp's origin lifted to its fitting. The
        /// pool and the shadows use <see cref="WorldOrigin"/> instead, which stays on the ground.</summary>
        public Vector2 BloomWorldOrigin => (Vector2)WorldOrigin + new Vector2(0f, _bloomLiftMetres);

        /// <summary>
        /// <b>How far this lamp LIGHTS the ground</b>, metres — its POOL, and not to be confused with
        /// <see cref="Range"/>, which since 2026-09-04 is the BLOOM: the size of the lit fitting.
        ///
        /// <para>The split was made in the preset library (<c>LightPresets.ReachMetres</c>) where the
        /// SITING could read it, and this is the other half — the runtime needs it too, because the thing
        /// that draws a pool is handed a <see cref="SceneLight"/> and not a preset kind. Set by
        /// <c>LightPresets.Apply</c> for a placed lamp and by <c>BoatSpotlight</c> for the searchlight.</para>
        ///
        /// <para><b>0 means this lamp casts no pool, and that is a real answer rather than a missing one.</b>
        /// A boat's sidelight is a SIGNAL — a coloured point another skipper reads your aspect from — and
        /// lighting the sea under it would be a lie about what it is for. Every boat lamp therefore leaves
        /// this at zero by default, and only the searchlight, which is aimed at the world, sets it.</para>
        /// </summary>
        public float ReachMetres { get => _reachMetres; set => _reachMetres = Mathf.Max(0f, value); }
        /// <summary>Is this lamp inside a room? Its pool then lights in the room's own colours, not the tint's.</summary>
        public bool Indoor { get => _indoor; set => _indoor = value; }
        /// <summary>This lamp's own pool gain ceiling (0 = the profile's).</summary>
        public float PoolMaxGain { get => _poolMaxGain; set => _poolMaxGain = Mathf.Max(0f, value); }

        /// <summary>The gain ceiling this lamp's pool works under: its own, when it has one and it is lower,
        /// else the profile's. Pure.</summary>
        public static float PoolCeiling(float profileCeiling, float ownCeiling) =>
            ownCeiling > 0f ? Mathf.Min(profileCeiling, ownCeiling) : profileCeiling;
        /// <summary>Night-gate darkness threshold (0..1) — read-only mirror for the shadow system.</summary>
        public float GateThreshold => _gateThreshold;
        /// <summary>Night-gate fade band (0..1).</summary>
        public float GateSoftness => _gateSoftness;
        /// <summary>What the light shows when no cycle runs (0..1).</summary>
        public float GateFallback => _gateFallback;

        /// <summary>
        /// Does this light take its OWN turn at dusk (the village's dusk stagger, <see cref="LightMath.StaggeredNightGate"/>)?
        /// Off by default, so a boat lamp, a headlamp, a sign's cast or a lighthouse keeps the one shared ramp; a
        /// fixed fitting (<see cref="PreconfiguredLight"/>) turns it on. Not saved: the fitting decides on wake.
        /// </summary>
        public bool Staggers { get => _staggers; set => _staggers = value; }

        /// <summary>This light's own 0..1 place in the dusk, before the world seed's turn: a pure hash of its
        /// authored hierarchy names (the same key its flicker uses), so it is the same every run.</summary>
        public float StaggerKeyPhase => LightMath.StaggerKeyPhase(_flickerSeed);

        /// <summary>
        /// The night gate this light shows right now, as the additive shader computes it: the shared gate, or its
        /// own staggered turn when <see cref="Staggers"/>. The one C# copy every system that follows a lamp (its
        /// pool, its shadows, the room it lights) reads, so they fade in with its glow and never ahead of it.
        /// </summary>
        public float NightGateNow(float tintLuminance, bool cycleActive) =>
            _staggers
                ? LightMath.StaggeredNightGateWithFallback(tintLuminance, _gateThreshold, _gateSoftness,
                                                           cycleActive, _gateFallback, StaggerKeyPhase)
                : LightMath.NightGateWithFallback(tintLuminance, _gateThreshold, _gateSoftness,
                                                  cycleActive, _gateFallback);
        /// <summary>The depth pin this light's quad uses (metres in front of the camera).</summary>
        public float CameraDepthOffset => _cameraDepthOffset;
        /// <summary>The lamp's world origin on the ground plane — this transform plus <see cref="OriginOffset"/>.</summary>
        public Vector2 WorldOrigin => transform.TransformPoint(new Vector3(_originOffset.x, _originOffset.y, 0f));
        /// <summary>The beam axis in world space (this transform's up — the boat heading for a spotlight).</summary>
        public Vector2 BeamDirection => transform.up;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            // A stable per-light seed (so two lights flicker out of phase) that is the SAME across runs for a
            // given object — deterministic. Hash its authored hierarchy names, never load order or instance ids.
            _flickerSeed = StableFittingSeed(transform);
            EnsureQuad();
        }

        private void OnEnable()
        {
            // A lamp the palette's rules give a type takes that type's colour (LampPalette), so a scene's lamps
            // change colour by data with no scene edit. Play only: an edit-mode recolour would be saved into the
            // scene. A PreconfiguredLight on the same object re-stamps its preset after this and applies it again.
            if (Application.isPlaying) LampPalette.Current.ApplyTo(this, LampType.Unset);
            ApplyQuadEnabled();
            _timer = 0f;
            Tick();   // correct on the first frame
            PoseQuad();
            LampShadowSystem.RegisterLight(this);   // a lamp that is on may throw shadows (PR B)
        }

        private void OnDisable()
        {
            if (_quadRenderer != null) _quadRenderer.enabled = false;   // pooled, not destroyed
            if (_streakRenderer != null) _streakRenderer.enabled = false;
            LampShadowSystem.UnregisterLight(this);   // a dark lamp throws nothing
        }

        private void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = _refreshHz > 0f ? 1f / _refreshHz : 0.05f;
            Tick();
        }

        // The pose follows the carrier every frame (a boat turns/moves faster than the throttle); cheap, no alloc.
        // A lamp nobody can see, or one the day has put out, is left where it hangs: its quad is its own child.
        private void LateUpdate()
        {
            if (_quad != null && (!Application.isPlaying || Shows())) PoseQuad();
        }

        /// <summary>How far outside the view a glow is still placed, metres: the camera may move after the lamps have.</summary>
        const float ViewMarginMetres = 2f;

        // The camera, its view and the night, looked up once a frame for every lamp together.
        static int s_viewFrame = -1;
        static Camera s_viewCamera;
        static Vector2 s_viewEye, s_viewHalf;
        static float s_viewLuminance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetView() { s_viewFrame = -1; s_viewCamera = null; }

        static Camera FrameCamera()
        {
            if (!Application.isPlaying) return ResolveCamera();
            if (s_viewFrame == Time.frameCount && s_viewCamera != null) return s_viewCamera;
            s_viewFrame = Time.frameCount;
            s_viewCamera = ResolveCamera();
            s_viewLuminance = LightMath.Luminance(Shader.GetGlobalColor(IdViewTint));
            if (s_viewCamera != null)
            {
                float high = s_viewCamera.orthographicSize;
                s_viewEye = s_viewCamera.transform.position;
                s_viewHalf = new Vector2(high * s_viewCamera.aspect, high) + Vector2.one * ViewMarginMetres;
            }
            return s_viewCamera;
        }
        static readonly int IdViewTint = Shader.PropertyToID("_DayNightTint");

        /// <summary>Is any of this lamp's glow, or its streak on the water, lit and in the camera's view this frame?</summary>
        private bool Shows()
        {
            Camera cam = FrameCamera();
            if (cam == null || !cam.orthographic) return true;
            if (NightGateNow(s_viewLuminance, s_viewLuminance >= LampShadowSystem.CycleActiveLuminance) <= 0f) return false;
            float round = _range + _originOffset.magnitude + _bloomLiftMetres;
            if (_shape != LightShape.Radial) round += ConeWorldWidth(_range) * 0.5f;
            if (_streak.IsOn) round += _streak.DropMetres + _streak.HeightShare * _lampHeightMeters * SpriteLightMath.HeightScale + _streak.LengthMetres;
            return LightMath.PoolInView(transform.position, round, s_viewEye, s_viewHalf);
        }

        internal void RefreshMount() => PoseQuad();

        private float FlickerAt(int worldSeed, double seconds) =>
            LightMath.Flicker(_flickerSeed ^ worldSeed, (float)seconds, _flickerAmount, _flickerSpeed);

        private static int StableFittingSeed(Transform fitting)
        {
            unchecked
            {
                uint hash = 2166136261u;
                for (Transform node = fitting; node != null; node = node.parent)
                {
                    string label = node.name;
                    for (int i = 0; i < label.Length; i++) hash = (hash ^ label[i]) * 16777619u;
                    hash = (hash ^ 47u) * 16777619u;
                }
                return (int)hash;
            }
        }

        private void EnsureQuad()
        {
            if (_quad != null) return;

            var go = new GameObject("SceneLightQuad") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(transform, worldPositionStays: false);
            _quad = go.transform;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = SharedMesh();

            _quadRenderer = go.AddComponent<MeshRenderer>();
            _quadRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _quadRenderer.receiveShadows = false;
            _quadRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            _quadRenderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            _quadRenderer.sortingOrder = SafeSortingOrder;   // ABOVE the day/night overlay (~32760)

            // ⚠️ READ THE NOTE ON MaxSortingOrder BEFORE THIS BLOCK. It was written as "the fix for the beam lit
            // land but NOT the water", and that diagnosis was wrong: the beam was invisible because the order
            // asked for did not fit in a short and wrapped to the bottom of the world. The Sort-as-2D group is
            // KEPT — a MeshRenderer genuinely does need it to sort against sprites by order at all, so it is
            // load-bearing — but it never was the cure for the missing beam, and the paragraph below describes a
            // mechanism that was never the one biting. Left standing, corrected rather than deleted, because the
            // sorting fact it states is true and worth knowing.
            //
            // SORT AS 2D. In the URP 2D renderer a MeshRenderer
            // does NOT reliably sort against SpriteRenderers by sortingOrder alone — for a mesh-vs-sprite pair it
            // falls back to world-space DEPTH, so this light quad (at the boat's world depth) could be OVERDRAWN by
            // the big Sea SPRITE that shares that depth, even though the light's sortingOrder (~32770) is far above
            // the Sea's (-5). Land is small unlit sprites the cone happened to win against; the full-screen water
            // sprite is not. A SortingGroup with sortAtRoot/"sort as 2D" makes the quad participate in 2D sorting
            // like a sprite, so its high sortingOrder is honoured against EVERY sprite (water included). It clears
            // the quad's depth info, which is fine — the light is ZTest Always and writes no depth, and nothing
            // depth-based reads it. (The day/night overlay dodges this quirk a different way — it sits AT the
            // camera near plane, the closest depth — which we ALSO mirror via _cameraDepthOffset in PoseQuad.)
            _sortingGroup = go.AddComponent<UnityEngine.Rendering.SortingGroup>();
            _sortingGroup.sortingOrder = SafeSortingOrder;
            _sortingGroup.sortAtRoot = true;   // "Sort as 2D": sort the group as one 2D element by its sorting order

            Material mat = SharedLightMaterial();
            if (mat != null) _quadRenderer.sharedMaterial = mat;
            else _quadRenderer.enabled = false;   // no shader/material yet -> no light (harmless)
        }

        /// <summary>
        /// <b>The one additive-light material every glow in the project draws with</b> — the shipped
        /// <c>Resources/AdditiveLight.mat</c> (which is also what force-compiles the shader, so a break
        /// fails CI RED rather than shipping magenta), with a runtime-built shared instance as the
        /// fallback for a scene that has no Resources folder. Null when the shader itself is missing,
        /// which every caller must treat as "draw nothing" rather than as an error.
        ///
        /// <para>Public because <see cref="BoatWindowGlow"/> draws lit window panes with the very same
        /// material and MUST NOT reach for it by a second copy of this path and this fallback: two
        /// copies is how one of them ends up loading a material the other does not.</para>
        /// </summary>
        public static Material SharedLightMaterial()
        {
            Material mat = Resources.Load<Material>(LightMaterialPath);
            if (mat != null) return mat;
            if (_sharedFallbackMaterial == null)
            {
                var shader = Shader.Find(LightShaderName);
                if (shader != null)
                    _sharedFallbackMaterial = new Material(shader) { name = "AdditiveLight (runtime shared)" };
            }
            return _sharedFallbackMaterial;
        }

        /// <summary>The active camera (MainCamera, else the first enabled one). Public so the window
        /// glow pins its pane mesh to the SAME camera this light pins its quad to — two answers to
        /// "which camera" is two depths, and the pair would composite in the wrong order.</summary>
        public static Camera ActiveCamera() => ResolveCamera();

        /// <summary>Push the (throttled) shape/colour/intensity/gate/flicker tunables to the shared material via the MPB.</summary>
        private void Tick()
        {
            _drawnColor = _color;
            if (_quadRenderer == null || _mpb == null) return;

            float halfAngle = _shape == LightShape.Radial ? 180f : _coneHalfAngle;

            // Deterministic flicker (rule 5): a pure hash of (seed, time). Use the unscaled game time so it is
            // reproducible and pause-aware; it is purely cosmetic and saves nothing.
            double seconds = FlickerSeconds();
            float flicker = FlickerAt(FlickerSeed(), seconds) * (1f - _passingSpray);

            // Geometry the shader needs to know in QUAD SPACE (q in [-1,1]^2): where the lamp sits and how far
            // it throws. A cone's lamp is at the bottom-centre (0,-1) throwing "up" 2 units across the quad; a
            // radial's lamp is at the centre (0,0) throwing 1 unit to the edge. PoseQuad scales the world quad so
            // these quad-space units == the world Range.
            bool radial = _shape == LightShape.Radial;
            Vector4 lampPos = radial ? new Vector4(0f, 0f, 0f, 0f) : new Vector4(0f, -1f, 0f, 0f);
            float throwQuad = radial ? 1f : 2f;

            _quadRenderer.GetPropertyBlock(_mpb);
            _mpb.SetColor(IdLightColor, _color);
            _mpb.SetFloat(IdIntensity, Mathf.Max(_intensity, 0f) * flicker);
            _mpb.SetFloat(IdConeHalfAngle, halfAngle);
            _mpb.SetFloat(IdAngularSoft, _angularSoftness);
            _mpb.SetFloat(IdEdgeSoftness, _edgeSoftness);
            _mpb.SetFloat(IdCoreBoost, _coreBoost);
            _mpb.SetFloat(IdGateThreshold, _gateThreshold);
            _mpb.SetFloat(IdGateSoftness, _gateSoftness);
            _mpb.SetFloat(IdGateFallback, _gateFallback);
            _mpb.SetVector(IdGateStagger, new Vector4(StaggerKeyPhase, _staggers ? 1f : 0f, 0f, 0f));
            _mpb.SetVector(IdLampPos, lampPos);
            _mpb.SetFloat(IdThrow, throwQuad);

            // The LAMP look. The core is handed over as a fraction of the throw, which is what the
            // shader measures distance in; the pixel grid as the size of one art pixel in QUAD space,
            // per axis, because a cone's quad is not square.
            float r = Mathf.Max(_range, 0.01f);
            _mpb.SetFloat(IdCoreRadius, Mathf.Clamp01(_coreRadiusMetres / r));
            _mpb.SetFloat(IdHaloStrength, _haloStrength);
            _mpb.SetFloat(IdBandSteps, _bandSteps);
            _mpb.SetFloat(IdCoreWhiten, _coreWhiten);
            Vector4 grid = Vector4.zero;
            if (_pixelsPerMetre > 0f)
            {
                // A radial quad's half-extent is the range on both axes; a cone's is half its width
                // by half its range (see PoseQuad). One art pixel is 1/ppm metres, so in a quad space
                // of half-extent 1 it is (1/ppm) / halfExtent.
                float halfX = radial ? r : ConeWorldWidth(r) * 0.5f;
                float halfY = radial ? r : r * 0.5f;
                float px = 1f / _pixelsPerMetre;
                grid = new Vector4(px / Mathf.Max(halfX, 1e-4f), px / Mathf.Max(halfY, 1e-4f), 0f, 0f);
            }
            _mpb.SetVector(IdPixelGrid, grid);

            // GLOWING GLASS. Fractions of the throw, like the core above. The rim is whole art pixels;
            // with no grid of its own it borrows the lamp look's. Zero core = no glass, the branch the
            // shader skips, so a lamp nobody stamped glass on draws exactly as before.
            float glassPpm = _glassPixelsPerMetre > 0f ? _glassPixelsPerMetre : _pixelsPerMetre;
            bool glass = _glass.IsOn;
            _mpb.SetFloat(IdGlassCore, glass ? Mathf.Clamp01(_glass.CoreFraction) : 0f);
            _mpb.SetFloat(IdGlassRim, glass && glassPpm > 0f ? Mathf.Clamp01(_glass.RimPixels / glassPpm / r) : 0f);
            _mpb.SetFloat(IdGlassWhiten, glass ? _glassWhiten : 0f);
            _mpb.SetFloat(IdGlassRimLevel, glass ? _glass.RimLevel : 0f);
            _mpb.SetFloat(IdGlassTail, glass ? _glass.Tail : 0f);
            _mpb.SetFloat(IdGlassTailScale, glass ? Mathf.Max(_glass.TailScale, 0.01f) : 1f);
            _mpb.SetFloat(IdGlassBands, glass ? _glass.Bands : 0f);
            _mpb.SetFloat(IdGlassHot, glass ? Mathf.Clamp01(_glass.HotFraction) : 1f);
            _mpb.SetFloat(IdGlassBody, glass ? Mathf.Clamp01(_glass.BodyLevel) : 1f);
            _mpb.SetFloat(IdGlassBodyWhiten, glass ? Mathf.Clamp01(_glass.BodyWhiten) : 1f);
            _mpb.SetFloat(IdGlassRimFade, glass ? Mathf.Clamp01(_glass.RimFade) : 0f);
            if (glass && grid == Vector4.zero && glassPpm > 0f)
            {
                float halfX = radial ? r : ConeWorldWidth(r) * 0.5f;
                float halfY = radial ? r : r * 0.5f;
                float px = 1f / glassPpm;
                _mpb.SetVector(IdPixelGrid, new Vector4(px / Mathf.Max(halfX, 1e-4f), px / Mathf.Max(halfY, 1e-4f), 0f, 0f));
            }
            _mpb.SetFloat(IdStreakMode, 0f);
            _mpb.SetFloat(IdInWorld, _worldSort ? 1f : 0f);
            _quadRenderer.SetPropertyBlock(_mpb);

            int order = BloomSortingOrder;
            _quadRenderer.sortingOrder = order;
            if (_sortingGroup != null)
            {
                _sortingGroup.sortingOrder = order;   // keep the 2D-sort group in sync
                bool atRoot = !BloomNestsInCarrier;   // a group-carried lamp sorts as part of its boat
                if (_sortingGroup.sortAtRoot != atRoot) _sortingGroup.sortAtRoot = atRoot;
            }
            ApplyQuadEnabled();
            TickStreak(Mathf.Max(_intensity, 0f) * flicker, seconds);
        }

        /// <summary>The streak's own block: the lamp's colour and (flickering) brightness, scaled by the
        /// streak's strength, and the row/sway shape in quad space. Same 20 Hz throttle as the bloom.</summary>
        private void TickStreak(float lampIntensity, double seconds)
        {
            if (_streakRenderer == null || _streakMpb == null || !_streak.IsOn) return;
            float ppm = _streakPixelsPerMetre > 0f ? _streakPixelsPerMetre : 32f;
            float rows = Mathf.Max(1f, _streak.LengthMetres * ppm / Mathf.Max(1f, _streak.RowPixels));
            float halfX = Mathf.Max(_streak.WidthMetres * 0.5f, 1e-3f);
            float halfY = Mathf.Max(_streak.LengthMetres * 0.5f, 1e-3f);
            float px = 1f / ppm;

            _streakRenderer.GetPropertyBlock(_streakMpb);
            _streakMpb.SetColor(IdLightColor, _color);
            _streakMpb.SetFloat(IdIntensity, lampIntensity * _streak.Strength);
            _streakMpb.SetFloat(IdGateThreshold, _gateThreshold);
            _streakMpb.SetFloat(IdGateSoftness, _gateSoftness);
            _streakMpb.SetFloat(IdGateFallback, _gateFallback);
            _streakMpb.SetVector(IdGateStagger, new Vector4(StaggerKeyPhase, _staggers ? 1f : 0f, 0f, 0f));
            _streakMpb.SetFloat(IdStreakMode, 1f);
            _streakMpb.SetVector(IdStreakLook, new Vector4(rows, _streak.Breakup, _streak.Wobble, _streak.Speed));
            // Game time, wrapped so a float keeps its precision late in a long game (the streak only
            // needs whole seconds and a sway phase; 3600 s is a whole number of both).
            _streakMpb.SetFloat(IdStreakTime, (float)(seconds % 3600.0));
            _streakMpb.SetVector(IdPixelGrid, new Vector4(px / halfX, px / halfY, 0f, 0f));
            _streakMpb.SetFloat(IdGlassCore, 0f);
            _streakMpb.SetFloat(IdCoreRadius, 0f);
            _streakMpb.SetFloat(IdInWorld, _worldSort ? 1f : 0f);
            _streakRenderer.SetPropertyBlock(_streakMpb);
            int order = StreakSortingOrder;
            _streakRenderer.sortingOrder = order;
            if (_streakSorting != null) _streakSorting.sortingOrder = order;
        }

        /// <summary>The streak's pooled quad: the same shared mesh, material and sort-as-2D group as the
        /// bloom's, built once, the first time a streak is switched on.</summary>
        private void EnsureStreakQuad()
        {
            if (_streakQuad != null) return;
            var go = new GameObject("SceneLightStreak") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(transform, worldPositionStays: false);
            _streakQuad = go.transform;
            go.AddComponent<MeshFilter>().sharedMesh = SharedMesh();
            _streakRenderer = go.AddComponent<MeshRenderer>();
            _streakRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _streakRenderer.receiveShadows = false;
            _streakRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            _streakRenderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            _streakRenderer.sortingOrder = SafeSortingOrder;
            _streakSorting = go.AddComponent<UnityEngine.Rendering.SortingGroup>();
            _streakSorting.sortingOrder = SafeSortingOrder;
            _streakSorting.sortAtRoot = true;
            Material mat = SharedStreakMaterial();
            if (mat != null) _streakRenderer.sharedMaterial = mat;
            _streakRenderer.enabled = false;
            _streakMpb = new MaterialPropertyBlock();
        }

        /// <summary>The world width of a cone's quad at its far end — one rule, read by the pose and
        /// by the pixel grid, so the two cannot disagree about how big the quad is.</summary>
        private float ConeWorldWidth(float r)
        {
            float halfAngle = Mathf.Clamp(_coneHalfAngle, 0f, 180f);
            float halfWidth = r * Mathf.Tan(Mathf.Min(halfAngle, 89f) * Mathf.Deg2Rad);
            return Mathf.Clamp(2f * halfWidth, 0.1f, 8f * r);
        }

        /// <summary>
        /// Pose + size the pooled quad each frame. The shared mesh is a CENTRED unit quad (X,Y ∈ [-1,1]). For a
        /// CONE the lamp is at the quad's bottom-centre (quad space (0,-1)) throwing along local +Y = this
        /// transform's UP (the boat heading): so we place the quad's CENTRE half a range forward of the origin
        /// and scale Y to 'range', X to the cone's far-end width. For a RADIAL the lamp is at the quad CENTRE
        /// (quad space (0,0)): the quad is centred on the origin, a 2·range square so the round halo reaches
        /// 'range' to the edge. The quad's DEPTH (Z along the view axis) is then pinned just in front of the
        /// active camera (like the day/night overlay) so the additive light reliably composites ABOVE the world
        /// sprites — this is the half of the over-water fix that handles the URP-2D mesh-vs-sprite depth quirk
        /// (the SortingGroup in EnsureQuad is the other half). Cheap, no alloc.
        /// </summary>
        private void PoseQuad()
        {
            if (_quad == null) return;

            // ⚠ THE BLOOM IS DRAWN AT THE FITTING, NOT AT THE FEET. A lamp post's transform is its FOOT
            // (both iso packs pivot at the ground centre), so a quad posed on the transform puts the glow
            // where the post meets the ground — which is what the owner saw and named on 2026-09-05. The
            // lift raises it to the lantern; WorldOrigin below is deliberately NOT lifted, because the
            // pool and the cast shadows are asking where the lamp STANDS, not where it glows.
            Vector3 origin = transform.TransformPoint(new Vector3(_originOffset.x, _originOffset.y, 0f))
                           + new Vector3(0f, _bloomLiftMetres, 0f);
            _quad.rotation = transform.rotation;

            float r = Mathf.Max(_range, 0.01f);

            if (_shape == LightShape.Radial)
            {
                // Lamp at the quad centre: centre the quad on the origin. Quad spans 2 local units; scale by r so
                // the world quad spans 2·r (the halo reaches r to the edge).
                _quad.position = PinDepthToCamera(origin);
                _quad.localScale = new Vector3(r, r, 1f);
            }
            else
            {
                // Lamp at the quad bottom-centre: the quad must extend forward (local +Y, = transform.up) from
                // the origin. Quad spans 2 local-Y; scale Y by r/2 so the world height == r (bottom→top == r).
                // Centre sits r/2 forward of the lamp.
                float worldWidth = ConeWorldWidth(r);
                _quad.localScale = new Vector3(worldWidth * 0.5f, r * 0.5f, 1f);   // local span 2 -> world width/height
                _quad.position = PinDepthToCamera(origin + (Vector3)((Vector2)(transform.up) * (r * 0.5f)));
            }

            // THE STREAK hangs straight DOWN the screen from the lamp whatever the carrier's heading: a
            // reflection lies under the light, toward the viewer, not along the boat. Upright, unscaled
            // by the parent. It starts at the WATERLINE under the fitting (the lamp's own height brought
            // down the screen, so a masthead's streak starts below her hull, not on her roof), plus
            // DropMetres.
            if (_streakQuad != null && _streak.IsOn)
            {
                float halfLen = Mathf.Max(_streak.LengthMetres * 0.5f, 1e-3f);
                Vector3 top = origin - new Vector3(0f, _streak.DropMetres + _streak.HeightShare * _lampHeightMeters * SpriteLightMath.HeightScale, 0f);
                _streakQuad.rotation = Quaternion.identity;
                _streakQuad.position = PinDepthToCamera(top - new Vector3(0f, halfLen, 0f));
                Vector3 parent = transform.lossyScale;
                _streakQuad.localScale = new Vector3(
                    Mathf.Max(_streak.WidthMetres * 0.5f, 1e-3f) / (Mathf.Approximately(parent.x, 0f) ? 1f : parent.x),
                    halfLen / (Mathf.Approximately(parent.y, 0f) ? 1f : parent.y), 1f);
            }
        }

        /// <summary>
        /// Keep the quad's X/Y at the lamp's world position but pull its DEPTH (Z) to just in front of the active
        /// 2D camera, mirroring how the day/night overlay sits at the camera near plane. This is the world-depth
        /// half of the over-water fix: in the URP 2D renderer a MeshRenderer at the SAME world depth as a big
        /// water/ground SPRITE can be overdrawn by it regardless of sorting order, so placing the light at the
        /// camera's (closest) depth — the same trick the overlay uses to reliably draw over the water — makes the
        /// light win. The camera is orthographic and looks down +Z (camera at z≈-10 looking toward +Z), so
        /// "in front" is camera.z + offset. Look-direction-agnostic via the camera's forward. When there is no
        /// camera, or the offset is 0, the quad keeps its world depth (the old behaviour). PRESENTATION ONLY: the
        /// light is ZTest Always + additive, so depth never changes the LOOK — only the compositing order.
        /// </summary>
        private Vector3 PinDepthToCamera(Vector3 worldPos)
        {
            if (_cameraDepthOffset <= 0f) return worldPos;
            Camera cam = FrameCamera();
            if (cam == null) return worldPos;
            // Depth along the view axis: place the quad _cameraDepthOffset metres in front of the camera, keeping
            // its X/Y. The pure depth math lives in LightMath.CameraDepthZ (unit-tested headless); for a 2D ortho
            // camera moving the quad along Z never changes its on-screen X/Y, only the compositing order.
            Transform ct = cam.transform;
            float aheadZ = LightMath.CameraDepthZ(ct.position.z, ct.forward.z, cam.nearClipPlane, _cameraDepthOffset);
            return new Vector3(worldPos.x, worldPos.y, aheadZ);
        }

        /// <summary>The active camera (MainCamera, else the first enabled one). Mirrors DayNightController.</summary>
        private static Camera ResolveCamera()
        {
            Camera cam = Camera.main;
            if (cam != null) return cam;
            var all = Camera.allCameras;
            return (all != null && all.Length > 0) ? all[0] : null;
        }

        /// <summary>
        /// The shared CENTRED unit mesh: a quad spanning X,Y ∈ [-1,1] with UVs [0,1]² (so the shader maps uv to
        /// q ∈ [-1,1]²). The lamp position within it is set per-shape via the <c>_LampPos</c> uniform. Built
        /// once and reused by every light (rule 7).
        /// </summary>
        private static Mesh SharedMesh()
        {
            if (_sharedMesh != null) return _sharedMesh;
            var mesh = new Mesh { name = "SceneLightUnitQuad" };
            mesh.vertices = new[]
            {
                new Vector3(-1f, -1f, 0f),
                new Vector3( 1f, -1f, 0f),
                new Vector3( 1f,  1f, 0f),
                new Vector3(-1f,  1f, 0f),
            };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f),
            };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f);   // never frustum-cull the moving light
            _sharedMesh = mesh;
            return mesh;
        }
    }
}
