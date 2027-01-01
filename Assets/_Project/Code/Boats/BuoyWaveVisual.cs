using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// THE WAVE-DRIVEN BUOY — a self-contained <b>visual-only</b> prop (Build 1 of the trap-fishing
    /// arc; NO traps/bait/soak/haul/placement gameplay — those are banked). A lobster buoy that rides
    /// the ONE shared deterministic wave field (P1 "The Sea Has Moods"): it BOBS on the same eased
    /// swell the boat rocks on, sits PARTIALLY SUBMERGED with a waterline that rises and falls as
    /// crests and troughs pass, and — the owner's exact ask — VANISHES COMPLETELY under a big crest,
    /// reappearing as the crest slides on.
    ///
    /// <para><b>Two proven seams, reused unchanged — this component only composes them:</b>
    /// <list type="bullet">
    /// <item><b>BOB</b> is the <see cref="BoatWaveMotion"/> pattern: a per-instance
    /// <see cref="WaveFieldAnimator"/> is ticked every frame with the game-time delta + the live
    /// <c>WindVector</c>/<c>SeaState01</c> from <see cref="GameServices"/>, then
    /// <see cref="WaveFieldAnimator.Sample"/> reads the surface under the buoy. Ticking the IDENTICAL
    /// animator code with the same inputs = the buoy rides the SAME eased sea the boat and the water
    /// shader do, by construction. The crest height offsets a CHILD visual transform's world +Y.</item>
    /// <item><b>SUBMERGE + VANISH</b> reuses the <c>HiddenHarbours/PlayerSubmerge</c> shader
    /// UNCHANGED (via a per-buoy material instance minted from <c>Resources/PlayerSubmerge.mat</c>,
    /// the <c>PlayerSubmergeVisual</c> pattern): each frame it pushes <c>_WaterlineFrac</c> — computed
    /// from the WAVE surface (<see cref="BuoyWaveMath.WaterlineFraction"/>), not tide depth — so the
    /// line climbs the flank as the local crest lifts past. The buoy gets its OWN tint/foam on the
    /// instance (the shader's shipped tints are seeded for a human body — never mutated here). The
    /// full VANISH is the sprite's own alpha fading to 0 under a crest taller than a
    /// <see cref="BuoyWaveMath.SwampThreshold"/> scaled off the field's <c>TotalAmplitude</c>.</item>
    /// </list></para>
    ///
    /// <para><b>Vanish vs awash (owner comparison toggle).</b> Default (owner's ask) is FULL VANISH.
    /// Flip <see cref="_swampMode"/> to <see cref="SwampMode.StayAwash"/> to instead drown the buoy —
    /// the waterline snaps to the top (<c>_WaterlineFrac</c> → 1, the whole buoy underwater-tinted/
    /// dimmed) while it stays visible — so the owner can compare the two reads. Ship default = vanish.</para>
    ///
    /// <para><b>Determinism &amp; rules.</b> The wave FIELD is deterministic (wind, seaState01,
    /// position, time — no RNG, nothing saved, rule 5); the animator is presentation-only stateful
    /// (documented on its class) and NEVER feeds sim or saved state — exactly the contract
    /// <see cref="BoatWaveMotion"/> documents for itself. This prop drives no gameplay-consequential
    /// state whatsoever. Allocation-free per frame (one cached MPB, one animator tick + one
    /// <c>Sample</c>); the material instance is minted ONCE (rule 7 — keep it to a handful of buoys).
    /// Reads the sim only through <see cref="GameServices"/> (rule 4 — Boats references Core only, and
    /// the shader is reused purely as a Resources material + MPB, with no Art-module code reference).
    /// Every amplitude/threshold/colour is a serialized tunable (rule 6).</para>
    ///
    /// <para>⚠ <b>Settings parity (ADR 0018 §(4)).</b> <see cref="_settings"/> /
    /// <see cref="_animatorSettings"/> start from the SAME <c>Default</c>s <see cref="BoatWaveMotion"/>
    /// and the Art-side <c>WaveFieldBridge</c> use, so the buoy rides the same waves the player sees.
    /// Until GameConfig unifies them, keep the field's shape identical across all three (or tune all
    /// three together); only the RESPONSE tunables here are buoy-specific.</para>
    ///
    /// <para><b>The waterline wraps the body.</b> A round float meets the water in a circle, which the
    /// 3/4 camera draws as an ellipse: the sides on the float line, the near side lower. With a radius set
    /// (<see cref="ConfigureWaterlineArc"/>) the cut, the underwater tint and the pale line all follow that
    /// arc (<see cref="BuoyWaveMath.WaterlineArc"/>); 0 keeps the straight row. One extra vector in the
    /// same property block, rebuilt only when the sprite changes: no new material, texture or keyword.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BuoyWaveVisual : MonoBehaviour, IStruckFloat
    {
        /// <summary>How a crest bigger than the swamp threshold reads (see the class doc).</summary>
        public enum SwampMode
        {
            /// <summary>The owner's ask: fade the sprite alpha to 0 — the buoy disappears under the crest.</summary>
            Vanish = 0,
            /// <summary>Comparison mode: keep it visible but fully awash (waterline → top, underwater-tinted/dimmed).</summary>
            StayAwash = 1,
        }

        private const string MaterialPath = "PlayerSubmerge";               // Resources/PlayerSubmerge.mat (reused UNCHANGED)
        private const string ShaderName   = "HiddenHarbours/PlayerSubmerge";

        private static readonly int IdMainTex            = Shader.PropertyToID("_MainTex");
        private static readonly int IdWaterlineFrac      = Shader.PropertyToID("_WaterlineFrac");
        private static readonly int IdSubmergeTint       = Shader.PropertyToID("_SubmergeTint");
        private static readonly int IdSubmergeTintAmount = Shader.PropertyToID("_SubmergeTintAmount");
        private static readonly int IdSubmergeDim        = Shader.PropertyToID("_SubmergeDim");
        private static readonly int IdWaterlineFoam      = Shader.PropertyToID("_WaterlineFoam");
        private static readonly int IdWaterlineFoamWidth = Shader.PropertyToID("_WaterlineFoamWidth");
        private static readonly int IdSpriteHeightPx     = Shader.PropertyToID("_SpriteHeightPx");
        private static readonly int IdWaterlineArc       = Shader.PropertyToID("_WaterlineArc");
        private static readonly int IdPaletteFrom        = Shader.PropertyToID("_CharPaletteFrom");
        private static readonly int IdPaletteTo          = Shader.PropertyToID("_CharPaletteTo");
        private static readonly int IdPaletteCount       = Shader.PropertyToID("_CharPaletteCount");
        private static readonly int IdPaletteEpsSq       = Shader.PropertyToID("_CharPaletteEpsSq");

        /// <summary>The shader's swap array length (CharacterPalette.hlsl CHARACTER_PALETTE_MAX). An
        /// array property is sized at its first upload, so it is always uploaded at full length.</summary>
        private const int PaletteSlots = CharacterPalette.MaxSwaps;

        /// <summary>The swap's match radius, squared, in linear space: the shader's own default. The
        /// closest any swappable float colour comes to another colour in the sheet is 0.0084 (measured,
        /// PotFloatArtTests), so this radius of 0.00176 cannot catch a neighbour.</summary>
        private const float PaintMatchEpsilonSquared = 3.1e-06f;

        [Header("Bob (the crest lifts the buoy)")]
        [Tooltip("Screen-vertical lift (world units) per metre of wave height under the buoy. The buoy floats HIGH on the water, so it reads a bigger bob than the heavy boat (BoatWaveMotion uses ~0.12) — a cork on the swell.")]
        [SerializeField] private float _bobPerMeter = 0.35f;
        [Tooltip("Hard cap on the bob (world units) so a freak sum of trains can't fling the sprite off the water.")]
        [SerializeField] private float _maxBob = 0.6f;

        [Header("Waterline (rides the wave up/down the buoy's side — reused PlayerSubmerge shader)")]
        [Tooltip("Resting draught (0 = base .. 1 = top): how far up the buoy the water sits in CALM. ~0.4 keeps it always low + wet, sitting ~mid-sprite in the water (tune by eye against the CENTER-pivot sprite).")]
        [Range(0f, 1f)] [SerializeField] private float _floatLineFrac = 0.4f;
        [Tooltip("The wave height (m) treated as 'rest' — the line sits at floatLineFrac here. 0 = the mean surface (the buoy's calm draught is at the average water level).")]
        [SerializeField] private float _restOffsetMeters = 0f;
        [Tooltip("The buoy's height (m) the crest climb is measured against — a bigger buoy has the same crest climb a SMALLER fraction of its side. The 16×32 sprite at 32 PPU is ~1 m tall.")]
        [Min(0.05f)] [SerializeField] private float _buoyHeightMeters = 1f;

        [Header("Vanish under a big crest (the owner's ask: 'larger waves make them disappear completely')")]
        [Tooltip("Default VANISH (fade to alpha 0) or StayAwash (waterline→top, stays visible) so the owner can compare. Ship default = Vanish.")]
        [SerializeField] private SwampMode _swampMode = SwampMode.Vanish;
        [Tooltip("Fraction of the field's TotalAmplitude a crest must reach to start swamping the buoy. Scaling off the envelope keeps it meaningful across sea states (~0.7 = only near-peak crests bury it).")]
        [Range(0f, 1.5f)] [SerializeField] private float _swampThresholdFraction = 0.7f;
        [Tooltip("Absolute floor (m) on the swamp threshold so a near-glass sea (tiny amplitude) never hides the buoy on a nothing crest.")]
        [Min(0f)] [SerializeField] private float _swampMinThresholdMeters = 0.6f;
        [Tooltip("Extra crest height (m) over the threshold across which the sprite fades 1→0 (Vanish) — small = a crisp duck-under, bigger = a softer fade.")]
        [Min(0.01f)] [SerializeField] private float _swampFadeBandMeters = 0.35f;

        [Header("Underwater look (the buoy's OWN tint/foam — the shared .mat is NEVER mutated)")]
        [Tooltip("The water colour the submerged part of the buoy tints toward — a cool North-Atlantic green/blue (seed the buoy's own, not the human-body default on the shipped material).")]
        [SerializeField] private Color _submergeTint = new Color(0.12f, 0.30f, 0.40f, 1f);
        [Tooltip("How strongly the submerged part takes the water tint (0 = the buoy's own colour, 1 = fully the tint).")]
        [Range(0f, 1f)] [SerializeField] private float _submergeTintAmount = 0.5f;
        [Tooltip("How much the submerged part dims (0 = as bright, 1 = black). Modest so the wet part stays visible.")]
        [Range(0f, 1f)] [SerializeField] private float _submergeDim = 0.3f;
        [Tooltip("Brightness (0..1) of the foam/ripple line at the waterline where the buoy meets the water.")]
        [Range(0f, 1f)] [SerializeField] private float _waterlineFoam = 0.75f;
        [Tooltip("Half-height (uv.y) of the foam band around the waterline — how thick the ripple reads.")]
        [Range(0.001f, 0.2f)] [SerializeField] private float _waterlineFoamWidth = 0.05f;

        [Header("The waterline wraps the body (0 = a straight cut)")]
        [Tooltip("The float's radius at the waterline (m). A round body meets the water in a circle the 3/4 camera draws as an ellipse: the sides on the float line, the near side lower. 0 = the straight row. The placer sets it from data (the nav mark's DiameterMeters, GameConfig.LobsterFloatRadiusMeters for the painted pot float).")]
        [Min(0f)] [SerializeField] private float _waterlineRadiusMeters;

        [Header("Wiring (the spawner/builder sets these)")]
        [Tooltip("The buoy's SpriteRenderer — the material instance + the vanish alpha drive this. Null → the component finds one in its children on Awake.")]
        [SerializeField] private SpriteRenderer _renderer;
        [Tooltip("The CHILD visual transform the BOB offsets in world +Y (like the boat's visual child). NEVER the root the field samples at — that would move the sample point with the bob. Null → the renderer's transform is used (the buoy bobs about its own origin).")]
        [SerializeField] private Transform _visual;

        // Wave field: GameConfig.WaveField via GameServices (ADR 0018 §(5)) — a buoy bobbing on a
        // different sea from the boat beside it was always the most visible way this could go wrong.

        private readonly WaveFieldAnimator _animator = new WaveFieldAnimator();
        private bool _hasLastTime;
        private double _lastTimeSeconds;

        private MaterialPropertyBlock _mpb;
        private Material _instanceMaterial;     // the per-buoy PlayerSubmerge instance (minted once)
        private Material _originalMaterial;     // the renderer's original sharedMaterial (restored on teardown)
        private float _spriteHeightPx = 32f;
        private Texture _lastTexture;
        private Sprite _arcSprite;              // the sprite the cached arc was read off
        private float _arcRadius = -1f;         // the radius the cached arc was built for
        private Vector4 _arc;                   // the packed _WaterlineArc for the current sprite
        private Vector4[] _paletteFrom;         // the owner's paint swap (null = the float as baked)
        private Vector4[] _paletteTo;
        private int _paletteCount;
        private bool _ride;                     // a small float riding the surface (ConfigureRide)
        private float _rideFollow;
        private float _rideDraftMeters;
        private float _rideFreeboardMeters;
        private float _rideFoamTexels;          // the ride's waterline band half-height in sprite texels (0 = the material's)
        private float _drawScale = 1f;          // the pot floats' drawn size against true size

        private bool _baseCached;
        private Vector3 _baseLocalPosition;
        private Color _baseColor = Color.white;
        private bool _applied;

        /// <summary>The last-computed waterline fraction (0 base .. 1 top). Exposed for tests / tooling.</summary>
        public float WaterlineFrac { get; private set; }

        /// <summary>The last-computed sprite alpha (0 vanished .. 1 visible). Exposed for tests / tooling.</summary>
        public float VanishAlpha { get; private set; } = 1f;

        /// <summary>The packed <c>_WaterlineArc</c> last pushed (zero = the straight row). For tests / tooling.</summary>
        public Vector4 WaterlineArc => _arc;

        /// <summary>The float's radius at the waterline (m) the arc is built from; 0 = straight.</summary>
        public float WaterlineRadiusMeters => _waterlineRadiusMeters;

        /// <summary>
        /// Opt this float into a waterline that wraps its body: the radius (m) of the hull where it meets
        /// the water. 0 keeps the straight cut. The arc itself is derived from the live sprite (rect, pivot,
        /// pixels per unit) and the camera's ground squash, and is rebuilt whenever the sprite changes.
        /// </summary>
        public void ConfigureWaterlineArc(float radiusMeters)
        {
            _waterlineRadiusMeters = float.IsNaN(radiusMeters) ? 0f : Mathf.Max(0f, radiusMeters);
            _arcRadius = -1f;   // force a rebuild on the next push
        }

        /// <summary>How many paint swaps the float carries (0 = drawn as baked). For tests / tooling.</summary>
        public int PaintSwapCount => _paletteCount;

        /// <summary>The owner's body coat last configured (white until <see cref="ConfigurePaint"/>).</summary>
        public Color PaintBody { get; private set; } = Color.white;

        /// <summary>
        /// Paint a pot float in its owner's colours: the baked key coats (<see cref="PotFloatPaint"/>)
        /// become <paramref name="body"/> and <paramref name="band"/> through the shader's exact ramp
        /// swap, so the shading, dither and wet line stay the art's own. An owner who wears the baked
        /// colours carries no swap at all. Leave the renderer's colour white: it still multiplies.
        /// </summary>
        public void ConfigurePaint(Color body, Color band)
        {
            _paletteFrom ??= new Vector4[PaletteSlots];
            _paletteTo ??= new Vector4[PaletteSlots];
            _paletteCount = PotFloatPaint.BuildSwaps(body, band, _paletteFrom, _paletteTo);
            PaintBody = body;
            // Upload now, not only on the next LateUpdate: a presenter may show the float with this
            // component disabled (a dip or rise beat) before it ever runs.
            if (_renderer == null) return;
            _mpb ??= new MaterialPropertyBlock();
            _renderer.GetPropertyBlock(_mpb);
            PushPaint();
            _renderer.SetPropertyBlock(_mpb);
        }

        private void PushPaint()
        {
            if (_paletteFrom == null) return;
            _mpb.SetVectorArray(IdPaletteFrom, _paletteFrom);
            _mpb.SetVectorArray(IdPaletteTo, _paletteTo);
            _mpb.SetFloat(IdPaletteCount, _paletteCount);
            _mpb.SetFloat(IdPaletteEpsSq, PaintMatchEpsilonSquared);
        }

        /// <summary>
        /// Seat the float geometry from its OWN art: the pot-float sheets pivot on the still waterline,
        /// exactly as the nav sheets do, so the sprite's height and normalised pivot ARE the hull's
        /// height and float line (no cork defaults). A foam float follows the slope like the cork the
        /// bob was tuned on. No-op without a sprite.
        /// </summary>
        public void ConfigureFloatFromSprite(Sprite sprite)
        {
            if (sprite == null || sprite.rect.height <= 0f || sprite.pixelsPerUnit <= 0f) return;
            ConfigureFloatGeometry(sprite.rect.height / sprite.pixelsPerUnit,
                                   sprite.pivot.y / sprite.rect.height, slopeFollow: 0f);
        }

        /// <summary>True once <see cref="ConfigureRide"/> has made this a small float riding the surface.</summary>
        public bool RidesTheSurface => _ride;

        /// <summary>The drawn size against true size (1 = true size). For tests / tooling.</summary>
        public float DrawScale => _drawScale;

        /// <summary>
        /// <b>A small float rides the surface.</b> The bob above was tuned on a 1 m cork whose waterline
        /// climbs by the whole wave height; on a 15 cm foam float that swamps the body on every crest and
        /// lifts it clean out, eye and all, in every trough. A float this small follows the water: it
        /// lifts by <paramref name="follow"/> of the wave and only the rest climbs its side, and that
        /// climb is held to its own body, from <paramref name="draftMeters"/> below the still line (a
        /// trough shows the body's foot, never the eye) to <paramref name="freeboardMeters"/> above (only
        /// a big crest washes over the top). All three come from data (GameConfig and the float's def,
        /// measured off the rig). Nav marks never call this, so they ride exactly as before.
        /// <paramref name="foamTexels"/> (GameConfig.PotFloatFoamTexels) sets the pale waterline band's
        /// half-height in the sprite's own texels: the buoy default is a fraction of the sprite's height,
        /// several texels on a small float, and it bled down a thin stick as a pale tick. 0 keeps the default.
        /// </summary>
        public void ConfigureRide(float follow, float draftMeters, float freeboardMeters, float foamTexels = 0f)
        {
            bool ok = follow > 0f && follow <= 1f && draftMeters > 0f && freeboardMeters > 0f;
            _ride = ok;
            if (!ok) return;
            _rideFollow = follow;
            _rideDraftMeters = draftMeters;
            _rideFreeboardMeters = freeboardMeters;
            _rideFoamTexels = Mathf.Max(0f, foamTexels);
        }

        /// <summary>The waterline band's half-height in uv.y this float draws with. For tests / tooling.</summary>
        public float WaterlineFoamWidth =>
            _ride && _rideFoamTexels > 0f ? _rideFoamTexels / Mathf.Max(1f, _spriteHeightPx) : _waterlineFoamWidth;

        /// <summary>
        /// Draw the float <paramref name="scale"/> times its true size (the owner's
        /// <c>GameConfig.PotFloatDrawScale</c>). Scales the visual child about its pivot, which is the
        /// still waterline, so the float stays seated; the wave's climb is measured against the drawn
        /// body. 1 = true size.
        /// </summary>
        public void ConfigureDrawScale(float scale)
        {
            _drawScale = float.IsNaN(scale) ? 1f : Mathf.Max(0.01f, scale);
            Transform t = _visual != null ? _visual : (_renderer != null ? _renderer.transform : null);
            if (t != null) t.localScale = new Vector3(_drawScale, _drawScale, 1f);
        }

        /// <summary>
        /// Drive the float from a given wave height instead of the live field (bob, waterline, vanish),
        /// for plates and tools that must photograph a crest or a trough on demand. The live
        /// <c>LateUpdate</c> overwrites it on the next frame unless the component is disabled.
        /// </summary>
        public void ApplyWaveHeight(float waveHeight, float totalAmplitude)
        {
            if (_renderer == null) return;
            if (!_baseCached)
            {
                _baseLocalPosition = _visual != null ? _visual.localPosition : Vector3.zero;
                _baseColor = _renderer.color;
                _baseCached = true;
            }
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            ApplyHeight(waveHeight, totalAmplitude);
        }

        /// <summary>Wire the buoy from code (the spawner's path — mirrors <see cref="BoatWaveMotion.Configure"/>).</summary>
        public void Configure(SpriteRenderer renderer, Transform visual)
        {
            _renderer = renderer;
            _visual = visual;
            _baseCached = false;
        }

        /// <summary>
        /// Re-seat the FLOAT GEOMETRY for a hull that is not the 1 m lobster float this component was
        /// first tuned for.
        ///
        /// <para>⚠️ <b>Added so the navigation marks could reuse this bob rather than grow a second
        /// one</b> (<see cref="NavBuoyDef"/>). The defaults above describe a 16×32 cork; a lit steel
        /// cardinal is 6.6 m tall, pivots ON its waterline rather than at its centre, and — per the
        /// kit's own hydrostatics — follows the wave slope about a fifth as much. Left on the cork's
        /// numbers a nav mark bobs like a toy and puts its waterline through the middle of its tower.
        /// Every value here is DERIVED from the bake or the rig, never eyeballed.</para>
        ///
        /// <para>Call after <see cref="Configure"/> and before the first <c>LateUpdate</c>; the
        /// response tunables (swamp mode, tint, foam) are deliberately untouched, so a nav buoy still
        /// ducks under a crest the way the trap buoys do.</para>
        /// </summary>
        /// <param name="spriteHeightMeters">Total painted height of the sprite in metres — what the
        /// crest climb is measured against.</param>
        /// <param name="floatLineFraction">Where the still waterline sits up the sprite (0 base ..
        /// 1 top). For the nav sheets this is the sprite's own normalised pivot y.</param>
        /// <param name="slopeFollow">The rig's <c>BM/(BM+BG)</c> for this hull: how much of the wave
        /// the body actually follows. Scales the bob off the cork's default.</param>
        public void ConfigureFloatGeometry(float spriteHeightMeters, float floatLineFraction,
                                           float slopeFollow)
        {
            _buoyHeightMeters = Mathf.Max(0.05f, spriteHeightMeters);
            _floatLineFrac = Mathf.Clamp01(floatLineFraction);

            // The cork's _bobPerMeter is authored for a can-like follow (~0.63). Scale off that so a
            // stiff steel hull rises less, and clamp the lift to the hull's own freeboard rather than
            // the cork's 0.6 — a 3 m mark may legitimately lift further than a pot float.
            const float CorkFollow = 0.63f;
            float follow = Mathf.Clamp01(slopeFollow <= 0f ? CorkFollow : slopeFollow);
            _bobPerMeter = _bobPerMeter * (follow / CorkFollow);
            _maxBob = Mathf.Max(_maxBob, spriteHeightMeters * 0.25f);

            _baseCached = false;
        }

        private void Reset() => _renderer = GetComponentInChildren<SpriteRenderer>();

        private void Awake()
        {
            if (_renderer == null) _renderer = GetComponentInChildren<SpriteRenderer>();
            if (_visual == null && _renderer != null) _visual = _renderer.transform;
            _mpb = new MaterialPropertyBlock();
            EnsureMaterial();
        }

        private void OnEnable()
        {
            _hasLastTime = false;     // fresh dt baseline — never ease across a disabled gap
            _animator.Reset();        // snap to the live weather on wake, don't chase a stale sea
            StruckFloats.Register(this);
            if (_instanceMaterial != null && _renderer != null)
                _renderer.sharedMaterial = _instanceMaterial;
        }

        /// <summary>Where a sea breaks on it (<see cref="IStruckFloat"/>): its own waterline as it is drawn now.</summary>
        public bool TryGetWaterline(out Vector2 drawnAt, out float radius, out float sortY)
        {
            drawnAt = default;
            radius = 0f;
            sortY = transform.position.y;
            if (_renderer == null || !_renderer.enabled || _renderer.sprite == null || VanishAlpha < 0.5f) return false;
            Bounds drawn = _renderer.bounds;
            // A big mark whose art names no waterline is nearly as wide there as it is drawn.
            radius = _waterlineRadiusMeters > 0f ? _waterlineRadiusMeters : Mathf.Max(UsualRadiusMetres, drawn.extents.x * 0.8f);
            drawnAt = new Vector2(drawn.center.x, drawn.min.y + drawn.size.y * Mathf.Clamp01(WaterlineFrac));
            return true;
        }

        private const float UsualRadiusMetres = 0.16f;   // a pot buoy whose art names none

        private void OnDisable()
        {
            StruckFloats.Unregister(this);
            RestoreVisual();
            // Put the original material + colour back so a disabled buoy leaves its sprite untouched. A
            // PAINTED float keeps its instance (dry: RestoreVisual zeroed the waterline, which is the
            // shader's passthrough) because its owner's colours live in that shader's swap; on the plain
            // sprite material it would flash the baked key coats while a presenter animates it.
            if (_renderer != null)
            {
                if (_originalMaterial != null && _paletteCount == 0) _renderer.sharedMaterial = _originalMaterial;
                if (_baseCached) _renderer.color = _baseColor;
            }
        }

        private void OnDestroy()
        {
            if (_instanceMaterial != null) Destroy(_instanceMaterial);
        }

        private void EnsureMaterial()
        {
            if (_renderer == null || _instanceMaterial != null) return;

            _originalMaterial = _renderer.sharedMaterial;

            Material src = Resources.Load<Material>(MaterialPath);
            if (src == null)
            {
                var shader = Shader.Find(ShaderName);
                if (shader != null) src = new Material(shader) { name = "PlayerSubmerge (buoy runtime)" };
            }
            if (src == null) return;   // no shader/material (first checkout before import) → the component is inert

            // A PER-BUOY instance so pushing the waterline can't touch any other sprite and the shipped
            // Resources material stays a clean template. Seed the BUOY'S OWN tunables (NOT the human-body
            // defaults baked into the .mat) — the shared material is never mutated (rule 5).
            _instanceMaterial = new Material(src) { name = "PlayerSubmerge (buoy)" };
            _instanceMaterial.SetColor(IdSubmergeTint, _submergeTint);
            _instanceMaterial.SetFloat(IdSubmergeTintAmount, _submergeTintAmount);
            _instanceMaterial.SetFloat(IdSubmergeDim, _submergeDim);
            _instanceMaterial.SetFloat(IdWaterlineFoam, _waterlineFoam);
            _instanceMaterial.SetFloat(IdWaterlineFoamWidth, _waterlineFoamWidth);
            _renderer.sharedMaterial = _instanceMaterial;
        }

        private void LateUpdate()
        {
            if (_renderer == null) return;

            if (!_baseCached)
            {
                _baseLocalPosition = _visual != null ? _visual.localPosition : Vector3.zero;
                _baseColor = _renderer.color;
                _baseCached = true;
            }

            // --- Sample the shared eased field under the buoy (the BoatWaveMotion pattern) ---------
            // Game-time delta for this presentation tick (a paused clock yields dt 0 and the sea freezes).
            double time = GameServices.Clock != null ? GameServices.Clock.TotalSeconds : Time.timeAsDouble;
            float dt = _hasLastTime ? Mathf.Max(0f, (float)(time - _lastTimeSeconds)) : Time.deltaTime;
            _lastTimeSeconds = time;
            _hasLastTime = true;

            WaveSample wave;
            float totalAmplitude;
            var env = GameServices.Environment;
            if (env != null)
            {
                EnvironmentSample sample = env.Sample();
                WaveFieldSettings field = GameServices.WaveField;
                WaveFieldAnimatorSettings smoothing = GameServices.WaveFieldAnimator;
                WaveTrains trains = _animator.Tick(dt, WaveFieldAnimator.HourTimeSeconds, WaveFieldAnimator.GameTimeSeconds,
                                                   sample.WindVector, sample.SeaState01, in field, in smoothing);
                // sample at the ROOT, not the bobbing visual; fetch envelope read at the same place
                Vector2 buoyPos = (Vector2)transform.position;
                wave = _animator.Sample(buoyPos, GameServices.FetchAt(buoyPos));
                totalAmplitude = trains.TotalAmplitude;
            }
            else
            {
                wave = WaveSample.Flat;   // no sim, no sea — dead still (EditMode / pre-boot), never stale
                totalAmplitude = 0f;
            }

            TideRise = TideRiseNow();
            ApplyHeight(wave.Height, totalAmplitude);
        }

        /// <summary>How far up-screen the tide draws her picture (world units): the hulls' rule, so a mark and the
        /// boat beside it stand on one sea. Her root, where every reach is measured, never moves.</summary>
        public float TideRise { get; private set; }

        private Vector2 _bedAt = new Vector2(float.NaN, float.NaN);
        private ITidalTerrain _bedOf;
        private float _bed;

        /// <summary>Read it now, for a presenter that draws the float while this component is off.</summary>
        public float TideRiseNow()
        {
            Vector2 at = transform.position;
            ITidalTerrain terrain = GameServices.TidalTerrain;
            if (at != _bedAt || !ReferenceEquals(terrain, _bedOf))
            {
                _bedAt = at;
                _bedOf = terrain;
                _bed = terrain != null ? terrain.ElevationAt(at) : float.NegativeInfinity;
            }
            return TidalRide.SurfaceRiseNow(_bed);
        }

        private void ApplyHeight(float height, float totalAmplitude)
        {
            // --- Turn the one Height read into bob + waterline + vanish (the pure math) ------------
            float bob, waterline;
            if (_ride)
            {
                bob = BuoyWaveMath.BobOffset(height, _rideFollow, _maxBob);
                waterline = BuoyWaveMath.RideWaterlineFraction(height, _floatLineFrac, _buoyHeightMeters, _rideFollow,
                                                               _rideDraftMeters, _rideFreeboardMeters, _drawScale);
            }
            else
            {
                bob = BuoyWaveMath.BobOffset(height, _bobPerMeter, _maxBob);
                waterline = BuoyWaveMath.WaterlineFraction(height, _floatLineFrac, _restOffsetMeters, _buoyHeightMeters);
            }
            float swampThreshold = BuoyWaveMath.SwampThreshold(totalAmplitude, _swampThresholdFraction, _swampMinThresholdMeters);
            float alpha = BuoyWaveMath.VanishAlpha(height, swampThreshold, _swampFadeBandMeters);

            if (_swampMode == SwampMode.StayAwash)
            {
                // Comparison mode: don't vanish — drown it. A crest over the threshold snaps the
                // waterline to the top (whole buoy awash, underwater-tinted/dimmed) and keeps it visible.
                waterline = Mathf.Max(waterline, 1f - alpha);   // alpha 1→0 over the band ⇒ waterline →1
                alpha = 1f;
            }

            WaterlineFrac = waterline;
            VanishAlpha = alpha;

            Apply(bob, waterline, alpha);
        }

        private void Apply(float bob, float waterline, float alpha)
        {
            // BOB: base local pose first, then the lift in WORLD +Y (screen-up), like the boat visual.
            if (_visual != null)
            {
                _visual.localPosition = _baseLocalPosition;
                _visual.position += new Vector3(0f, TideRise + bob, 0f);
            }

            // WATERLINE + the animating frame's texture/height (the PlayerSubmergeVisual push).
            Sprite spr = _renderer.sprite;
            Texture tex = spr != null ? spr.texture : null;
            if (spr != null && tex != _lastTexture)
            {
                _spriteHeightPx = Mathf.Max(1f, spr.rect.height);
                _lastTexture = tex;
            }

            // THE ARC: rebuilt only when the sprite (facing, frame) or the radius changes — the rect,
            // pivot and texture size are read once per sprite, never per frame (rule 7).
            if (spr != _arcSprite || _arcRadius != _waterlineRadiusMeters)
            {
                _arcSprite = spr;
                _arcRadius = _waterlineRadiusMeters;
                // A tightly packed atlas sprite has no rect to read (Unity throws): it keeps the straight row.
                bool readable = spr != null && tex != null && _waterlineRadiusMeters > 0f &&
                                !(spr.packed && spr.packingMode == SpritePackingMode.Tight);
                if (readable)
                {
                    Rect rect = spr.textureRect;
                    rect.x -= spr.textureRectOffset.x;   // the pivot is measured from the untrimmed rect
                    _arc = BuoyWaveMath.WaterlineArc(_waterlineRadiusMeters, spr.pixelsPerUnit, rect,
                                                     spr.pivot, new Vector2(tex.width, tex.height),
                                                     IsoGround.GroundDepthScale);
                }
                else _arc = Vector4.zero;
            }

            _renderer.GetPropertyBlock(_mpb);
            if (tex != null) _mpb.SetTexture(IdMainTex, tex);
            _mpb.SetFloat(IdWaterlineFrac, waterline);
            _mpb.SetFloat(IdSpriteHeightPx, _spriteHeightPx);
            if (_ride && _rideFoamTexels > 0f) _mpb.SetFloat(IdWaterlineFoamWidth, WaterlineFoamWidth);
            _mpb.SetVector(IdWaterlineArc, _arc);
            PushPaint();
            _renderer.SetPropertyBlock(_mpb);

            // VANISH: fade the sprite's own alpha (folded into the shader via IN.color) — the full
            // disappear under a crest, continuous, no stored state. Preserve the base RGB/alpha tint.
            var c = _baseColor;
            c.a = _baseColor.a * alpha;
            _renderer.color = c;

            _applied = true;
        }

        /// <summary>Put the visual back exactly as built (base pose, full colour, no waterline). Idempotent.</summary>
        private void RestoreVisual()
        {
            if (!_applied) return;
            _applied = false;
            if (!_baseCached) return;
            if (_visual != null) _visual.localPosition = _baseLocalPosition;
            if (_renderer != null)
            {
                _renderer.color = _baseColor;
                if (_mpb != null)
                {
                    _renderer.GetPropertyBlock(_mpb);
                    _mpb.SetFloat(IdWaterlineFrac, 0f);
                    _renderer.SetPropertyBlock(_mpb);
                }
            }
        }
    }
}
