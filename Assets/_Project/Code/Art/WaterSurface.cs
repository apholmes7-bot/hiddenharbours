using UnityEngine;
using UnityEngine.Rendering;      // GraphicsDeviceType: the height format is probed per device
using UnityEngine.Tilemaps;
using HiddenHarbours.Core;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// The SIM-DRIVEN bridge for the layered water shader (ADR 0010 / design/water-rendering.md): feeds the
    /// deterministic <see cref="EnvironmentSample"/> + <see cref="IEnvironmentService.WaterLevelAt"/> into the
    /// <c>HiddenHarbours/Water</c> material each THROTTLED tick, so what the player SEES on the surface matches
    /// what the physics DOES (the P1 integrity rule):
    /// <list type="bullet">
    /// <item><description><b>Current → flow.</b> The tidal set (<see cref="EnvironmentSample.CurrentVector"/>)
    /// becomes the surface scroll direction + speed — the water visibly runs with the tide.</description></item>
    /// <item><description><b>Wind → roughness.</b> Wind strength (<see cref="EnvironmentSample.WindVector"/>)
    /// raises the whitecap / foam roughness — a breeze ruffles, a gale whitens.</description></item>
    /// <item><description><b>Water level → shoreline.</b> <see cref="IEnvironmentService.WaterLevelAt"/> drives
    /// the shader's <c>_WaterLevel</c>; combined with the baked seabed height map the depth gradient + foam band
    /// sweep across the SAME zero-crossing the walkability sim gates on.</description></item>
    /// <item><description><b>Sea-state → chop.</b> The CONTINUOUS sea-state axis
    /// (<see cref="EnvironmentSample.SeaState01"/>) sets the swell amplitude / choppiness — glassy to storm,
    /// easing smoothly with the wind (never popping at an enum band edge).</description></item>
    /// </list>
    ///
    /// <para><b>Depth source.</b> The shader needs the seabed elevation per pixel to draw shallow→deep and place
    /// the foam band. This component BAKES a low-res height texture (<c>_HeightTex</c>) over the water plane's
    /// world bounds ONCE on enable (the geometry is static), in one of two modes (see <see cref="DepthSource"/>):
    /// <list type="number">
    /// <item><description><b>Tidal terrain</b> — when an <see cref="ITidalTerrain"/> is wired for the active
    /// region (St Peters), bake <see cref="ITidalTerrain.ElevationAt"/> so the VISIBLE depth == the PHYSICAL
    /// depth the gameplay reads (they cannot disagree — the P1 integrity rule). This stays the source when it is
    /// present.</description></item>
    /// <item><description><b>Distance to land</b> — the FALLBACK when there is NO tidal terrain (the hand-painted
    /// cove, Nine Mile Creek): derive a smooth shallow→deep gradient purely from the scene geometry. Build a land mask
    /// from the best available source (painted land tilemaps, land/shore colliders, the closed shore fence), run a
    /// distance transform, and map distance-to-nearest-land → depth via a tunable curve (shallow at the shoreline,
    /// deepening offshore). This gives any scene a gradual drop-off + foam at the coast WITHOUT an authored
    /// per-region height map. It is a VISUAL-ONLY estimate (no sim/save change) — exactly why it is the fallback
    /// and tidal terrain wins when present (there the depth is gameplay-true).</description></item>
    /// </list>
    /// With neither source resolvable the shader falls back to uniform deep water (no false shoreline).</para>
    ///
    /// <para><b>Seam discipline (CLAUDE.md rule 4) &amp; determinism (rule 5).</b> Reads the sim only through the
    /// Core <see cref="GameServices.Environment"/> / <see cref="GameServices.TidalTerrain"/> accessors — never the
    /// Environment or World concrete classes — and never WRITES it. The land mask is built from generic Unity
    /// geometry (<see cref="Tilemap"/> / <see cref="Physics2D"/> / <see cref="EdgeCollider2D"/>), not another
    /// feature module's types. Visual-only: drives no simulation, saves nothing. The surface ANIMATION is
    /// <c>_Time</c> in the shader (motion only). The bake is a pure function of static scene geometry, so the look
    /// is reproducible.</para>
    ///
    /// <para><b>Performance (rule 7).</b> Uniforms are pushed through a pooled <see cref="MaterialPropertyBlock"/>
    /// on a throttled tick (default a few Hz — the tide/wind are slow), NOT per frame, with no per-frame
    /// allocation. Both the terrain bake and the distance-to-land transform run ONCE on enable. Mobile-portable.</para>
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    [DisallowMultipleComponent]
    [ExecuteAlways]   // ADR 0014: bake/feed the height map + push the (preview) water level in EDIT MODE too,
                      // so the owner SEES the coast bare/flood while designing — not only in Play.
    public sealed class WaterSurface : MonoBehaviour
    {
        /// <summary>Which seabed-elevation source feeds the shader's <c>_HeightTex</c>.</summary>
        public enum DepthSource
        {
            /// <summary>Tidal terrain when present (gameplay-true depth); else distance-to-land. The default.</summary>
            Auto = 0,
            /// <summary>Force the <see cref="ITidalTerrain.ElevationAt"/> bake (uniform deep water if absent).</summary>
            TidalTerrain = 1,
            /// <summary>Force the distance-to-nearest-land depth estimate (the no-height-map shore gradient).</summary>
            DistanceToLand = 2,
            /// <summary>
            /// Feed a HAND-PAINTED height texture (ADR 0014) STRAIGHT into the shader's <c>_HeightTex</c> —
            /// no re-bake. The SAME texture the sim's <c>PaintedTidalTerrain</c> decodes, so render == sim by
            /// construction. Wire <see cref="_paintedHeightTex"/> + the painted world rect / elevation range
            /// (the St Peters builder + the paint tool copy these from the <c>PaintedHeightMap</c> asset).
            /// </summary>
            PaintedHeightMap = 3,
        }

        /// <summary>Shape of the distance→depth ramp from the shoreline out to the drop-off distance.</summary>
        public enum DropoffCurve
        {
            /// <summary>Depth rises linearly with distance — a straight, even slope.</summary>
            Linear = 0,
            /// <summary>Ease-in-out (smoothstep) — a gentle shelf at the shore that steepens then eases to depth.</summary>
            Smooth = 1,
        }

        [Header("GameConfig (ADR 0023 arc step 3 — the owner's salience knobs)")]
        [Tooltip("The shared GameConfig (Data/Config/GameConfig.asset; the builders wire this). When " +
                 "wired, its Displaced Water salience knobs — Cap Salience Strength / Cap Envelope " +
                 "Threshold / Envelope Band Strength — are pushed onto the water each tick, " +
                 "overriding the material defaults, so the owner tunes how loudly the big wave is " +
                 "marked on ONE asset with no code (rule 6). BOTH passes receive them: the displaced " +
                 "surface copies this renderer's property block each tick. Left null, the " +
                 "material/shader defaults apply (identical values by the lockstep pin).")]
        [SerializeField] private GameConfig _config;

        [Header("Sim → surface mapping (tunable; no magic numbers — rule 6)")]
        [Tooltip("Current speed (m/s) that maps to full surface scroll. The tidal set is scaled into 0..1 flow " +
                 "against this, then onto the material's base Flow.")]
        [Min(0.01f)] [SerializeField] private float _currentForFullFlow = 1.2f;
        [Tooltip("Wind speed (m/s) that maps to full surface roughness / whitecaps (saturates here).")]
        [Min(0.01f)] [SerializeField] private float _windForFullRoughness = 12f;
        [Tooltip("Base flow speed multiplier the normalized current scales — the material's own Flow is the floor; " +
                 "the live current adds on top so even slack water drifts a little.")]
        [Min(0f)] [SerializeField] private float _flowSpeedScale = 0.12f;

        [Header("Refresh")]
        [Tooltip("How often (Hz) the sim SAMPLE runs — reading the tide/weather and re-reading the mood " +
                 "anchors. The sea is slow; a few Hz is plenty and cheap. NB this is NOT how often the " +
                 "uniforms are PUSHED: every continuously-varying value is eased and pushed EVERY FRAME " +
                 "from these sampled targets (see the response times below), because a few-Hz push of a " +
                 "moving value is a visible staircase.")]
        [Min(0.5f)] [SerializeField] private float _refreshHz = 8f;

        [Header("Current momentum")]
        [Tooltip("Response time in seconds for decorative current motion. Wind uses WaveField's short memory window.")]
        [Min(0f)] [SerializeField] private float _flowResponseTime = 3f;

        [Header("Transition continuity")]
        [Tooltip("Response time (seconds) for the drawn WATER LEVEL (_WaterLevel) to ease toward the " +
                 "sampled tide. The tide moves at most ~3.5 cm/s at peak spring, so a sample-and-hold push " +
                 "marched the waterline in visible jerks across near-flat sand (millimetres of level become " +
                 "decimetres of horizontal travel on the flats). This melts the staircase without visibly " +
                 "lagging the tide: an exponential ease trails a steady ramp by exactly rate × τ, so at the " +
                 "0.5 s default the drawn level trails the real one by ≤ 1.75 cm — under one code of the " +
                 "8-bit seabed height map, i.e. below the resolution the shore band can even represent. " +
                 "SEE==FEEL is preserved in substance: the gameplay waterline is unchanged and the drawn " +
                 "one converges to it. Keep this SMALL.")]
        [Min(0f)] [SerializeField] private float _waterLevelResponseTime = 0.5f;

        [Header("Height map bake (the DEPTH source)")]
        [Tooltip("Bake a height texture so the shader's depth gradient + foam band have a seabed to read. Off → " +
                 "the shader reads uniform deep water (no false shoreline).")]
        [SerializeField] private bool _bakeHeightMap = true;
        [Tooltip("Which seabed source to bake. Auto: use ITidalTerrain.ElevationAt when a region wires it (the " +
                 "visible depth then equals the gameplay depth); otherwise estimate depth from distance-to-land so " +
                 "even a scene with NO tidal terrain (the painted cove, Nine Mile Creek) shallows up at the coast.")]
        [SerializeField] private DepthSource _depthSource = DepthSource.Auto;
        [Tooltip("World-space rectangle the height map covers (centre + size). Should span the visible water.")]
        [SerializeField] private Vector2 _heightWorldCenter = new Vector2(0f, 0f);
        [SerializeField] private Vector2 _heightWorldSize = new Vector2(160f, 120f);
        [Tooltip("Baked texture resolution (px). Coarse is fine — the gradient is smooth and the shader pixelizes.")]
        [Range(16, 256)] [SerializeField] private int _heightResolution = 96;
        [Tooltip("Elevation range (m above datum) the baked R channel maps across. Must bracket the terrain AND " +
                 "the distance-to-land depths (Reference water level − Max depth at the low end, land above at top).")]
        [SerializeField] private float _heightMin = -4f;
        [SerializeField] private float _heightMax = 6f;

        [Header("Painted height map (ADR 0014; DepthSource.PaintedHeightMap)")]
        [Tooltip("A hand-painted, CPU-readable height texture (R = normalized elevation) fed STRAIGHT to the " +
                 "shader's _HeightTex — no re-bake. The SAME texture the sim's PaintedTidalTerrain decodes, so " +
                 "the visible depth and the gameplay depth come from the same bytes. The St Peters builder / " +
                 "Terrain Paint Tool copy this (and the world rect / elevation range fields above) from the " +
                 "PaintedHeightMap asset. Used when Depth Source is PaintedHeightMap (or Auto, if assigned).")]
        [SerializeField] private Texture2D _paintedHeightTex;

        [Header("Seabed absorption (ADR 0027 num 7; the bottom seen THROUGH the column)")]
        [Tooltip("This region's baked _SeabedTex — the BOTTOM's albedo over the SAME world rect as the " +
                 "height map above (rgb = albedo, A = coverage). Bake it with Hidden Harbours > Art > Bake " +
                 "Seabed Texture. Leave it empty and the sea composites no bottom at all.\n\n" +
                 "It lives HERE, per surface, and NOT on Water.mat — the material is SHARED by every region " +
                 "and a bake belongs to ONE region's world rect. Assigning it on the material would stretch " +
                 "one region's bottom across another region's coast.")]
        [SerializeField] private Texture2D _seabedTexture;

        [Header("Water type (ADR 0027 num 7, gains 2; colour by place and by rain)")]
        [Tooltip("This region's water: what it carries when dry and how a wet spell muddies it. Leave it " +
                 "empty and the sea is today's, exactly. It lives HERE, per surface, and NOT on Water.mat, " +
                 "which every region shares.")]
        [SerializeField] private WaterTypeDef _waterType;
        [Tooltip("Creek and river mouths whose own water reaches into this region's (the first 4 are drawn).")]
        [SerializeField] private WaterPlumeDef[] _waterPlumes;
        [Tooltip("The band inside this surface's edges over which its water fades to the default, so two " +
                 "regions' water meets without a step. Default 32 m; 0 = no fade.")]
        [Min(0f)] [SerializeField] private float _waterTypeSeamMeters = 32f;

        [Header("Edit-mode shoreline preview (ADR 0014; design without pressing Play)")]
        [Tooltip("In the Scene view (not playing) drive the shader's water level from the slider below so the " +
                 "coast is VISIBLE — land dry, the bar baring, the channel flooded — while you design. " +
                 "Presentation only: feeds no sim and saves nothing (rule 5). At runtime the live tide " +
                 "(WaterLevelAt) overrides it.")]
        [SerializeField] private bool _previewInEditMode = true;
        [Tooltip("The water-surface level (m above datum) to show in the Scene view while not playing. Scrub " +
                 "this to watch what bares/floods at any tide WITHOUT entering Play.")]
        [Range(-6f, 6f)] [SerializeField] private float _previewTideLevel = 0.5f;

        [Header("Weather-driven palette (ADR 0017; OPT-IN — off = today's static look)")]
        [Tooltip("Master ENABLE for the weather-driven water mood (ADR 0017). When ON, the sea's MOOD/COLOUR " +
                 "(palette / foam character / swell / specular / caustics / reflection — NOT the physics props " +
                 "the sim already drives) EASES through the assigned anchor presets as the deterministic weather " +
                 "shifts: calm <-> storm by sea-state, pulled toward fog by low visibility. OFF (default) = the " +
                 "Sea reads as its authored Water.mat preset exactly (today's look). Presentation only: reads the " +
                 "sim, never writes it, blends via the per-renderer MaterialPropertyBlock (the Water.mat asset is " +
                 "NEVER mutated), saves nothing (rule 5).")]
        [SerializeField] private bool _weatherPaletteEnabled = false;
        [Tooltip("Master STRENGTH of the weather mood (0..1). 0 (or this whole mode DISABLED) = the BASE anchor " +
                 "only = exactly the live Water.mat look the renderer already shows (the feature is inert — no " +
                 "departure at any weather); 1 = the full weather-driven blend. Lerps every mood prop from the " +
                 "BASE anchor toward the weather-blended set, so the owner dials how far the sea departs from its " +
                 "base mood as the weather turns. NB the BASE anchor is the renderer's live Water.mat unless an " +
                 "explicit Base Mood Material is assigned below — so at strength 0 the sea is the live Water.mat, " +
                 "and the owner's Water.mat tuning always flows through the calm baseline.")]
        [Range(0f, 1f)] [SerializeField] private float _weatherPaletteStrength = 1f;
        [Tooltip("OPTIONAL explicit BASE / region mood preset — the calm baseline the storm/fog moods blend " +
                 "RELATIVE TO and that the blend backfills toward (at strength 0 the sea reads as this). LEAVE " +
                 "EMPTY (the St Peters default) to use the renderer's own live Water.mat as the base — then the " +
                 "owner's hand-tuning of Water.mat always drives the calm sea, and weather-off / strength-0 is " +
                 "byte-identical to Water.mat. Assign one only to PIN the calm look to a fixed preset COPY " +
                 "instead of the live material (it then stops tracking Water.mat edits). Must use the " +
                 "HiddenHarbours/Water shader (the same property key set).")]
        [SerializeField] private Material _baseMoodMaterial;
        [Tooltip("The serene/glassy CALM mood preset — strongest at the lowest sea-state (e.g. Water_GlassyCalm).")]
        [SerializeField] private Material _calmMoodMaterial;
        [Tooltip("The grey/choppy/desaturated STORM mood preset — strongest at high sea-state (e.g. Water_StormGrey).")]
        [SerializeField] private Material _stormMoodMaterial;
        [Tooltip("The pale/low-contrast/soft FOG mood preset — strongest at low visibility (e.g. Water_FoggySmother).")]
        [SerializeField] private Material _fogMoodMaterial;

        [Header("Weather-palette mapping (tunable; no magic numbers — rule 6)")]
        [Tooltip("Sea-state axis THRESHOLD (0..1 over Glass..Storm) below which the sea stays at its calm/base " +
                 "mood — the storm pull only engages above this. Raise it so only a real blow turns the sea grey.")]
        [Range(0f, 0.99f)] [SerializeField] private float _seaStateThreshold = 0.15f;
        [Tooltip("Sea-state axis CURVE exponent. 1 = linear; >1 = the storm mood bites LATE (a slow build that " +
                 "ramps near the top of the scale — most of the range stays calm-ish, only a gale/storm goes grey).")]
        [Min(0.05f)] [SerializeField] private float _seaStateCurve = 1.4f;
        [Tooltip("Fog axis THRESHOLD (0..1 over 1 - Visibility) below which no fog pull — light haze leaves the " +
                 "mood alone; only a genuine smother pulls the sea pale.")]
        [Range(0f, 0.99f)] [SerializeField] private float _fogThreshold = 0.25f;
        [Tooltip("Fog axis CURVE exponent. 1 = linear; >1 = the fog mood bites LATE (only a thick smother goes pale).")]
        [Min(0.05f)] [SerializeField] private float _fogCurve = 1.2f;
        [Tooltip("How far the LOWEST sea-state pulls toward the pure CALM preset vs sitting on the BASE preset " +
                 "(0..1). 0 = the base IS the calm look (the Calm anchor is unused); 1 = glassy water reads fully " +
                 "as the Calm preset. The base always backfills.")]
        [Range(0f, 1f)] [SerializeField] private float _calmReach = 0.8f;
        [Tooltip("Response time (seconds) for the visible MOOD to ease toward the weather target — the same " +
                 "frame-rate-independent exponential ease as the flow momentum. Larger = the palette slides more " +
                 "slowly between moods (it never POPS); 0 = snap. Presentation only; the sim is unaffected (rule 5).")]
        [Min(0f)] [SerializeField] private float _weatherPaletteResponseTime = 8f;

        [Header("Distance-to-land depth (fallback when there is no tidal terrain)")]
        [Tooltip("How far (m) the shallows reach from shore before the water hits full depth. Larger = a wider, " +
                 "gentler shelf; smaller = the bottom drops away quickly right off the beach.")]
        [Min(0.1f)] [SerializeField] private float _shoreDropoffDistance = 14f;
        [Tooltip("The deep-water depth (m) offshore, past the drop-off. The shader's deep-water tint maxes out " +
                 "around here; the foam band sits at depth≈0 right at the shore.")]
        [Min(0.1f)] [SerializeField] private float _maxDepth = 3.5f;
        [Tooltip("Shape of the shallow→deep ramp. Linear = an even slope; Smooth = a gentle shelf at the shore " +
                 "that eases into deep water (reads more like a real beach).")]
        [SerializeField] private DropoffCurve _dropoffCurve = DropoffCurve.Smooth;
        [Tooltip("The water-surface level (m above datum) the distance→depth estimate measures depth DOWN from. " +
                 "Leave at 0 (mean datum) unless the scene's water plane sits at a different level; this is the " +
                 "estimate's reference, NOT the live sim tide (which the shader applies as _WaterLevel on top).")]
        [SerializeField] private float _referenceWaterLevel = 0f;

        [Header("Shore waves (the drawn waves turn to meet each beach)")]
        [Tooltip("Cells per side of the shore-wave field, built once when this sea's seabed is fed. It holds how " +
                 "far each spot lies offshore; the shader turns the waves along it. Coarse is fine: it is smooth.")]
        [Range(32, 512)] [SerializeField] private int _shoreWaveResolution = 256;
        [Tooltip("The seabed elevation (m above datum) that counts as the shoreline for the shore-wave field. " +
                 "0 = the mean tide. Not the live tide: the field is built once and the turn reads it at any level.")]
        [SerializeField] private float _shoreWaveReferenceLevel = 0f;
        [Tooltip("Distances past this (m) read as open sea. Keep it above the material's shore-wave reach.")]
        [Min(1f)] [SerializeField] private float _shoreWaveMaxDistance = 192f;
        [Tooltip("3x3 smoothing passes over the distance, rounding the creases where two shores meet in a bay.")]
        [Range(0, 8)] [SerializeField] private int _shoreWaveSmoothing = 3;
        [Tooltip("Painted LAND tilemaps to read as land (any cell holding a tile = land). For the hand-painted " +
                 "cove, assign the terrain tilemap(s) you paint the island/beach on. Empty → every Tilemap in the " +
                 "scene is treated as land (fine when you only paint ground; assign explicitly if you also paint " +
                 "water tiles, so the sea isn't mistaken for land).")]
        [SerializeField] private Tilemap[] _landTilemaps = System.Array.Empty<Tilemap>();
        [Tooltip("Physics layers whose colliders count as solid LAND (buildings, island bodies, a filled shore). " +
                 "Sampled by overlap at each cell. Leave empty to rely on tilemaps + the shore fence.")]
        [SerializeField] private LayerMask _landColliderMask = 0;
        [Tooltip("The closed shore-fence EdgeCollider2D dividing land from water (the cove's 'ShoreEdge', " +
                 "Nine Mile Creek's 'Shoreline'). If its polyline is CLOSED, the interior is filled as land. Auto-found " +
                 "by name when left empty; assign to override. An OPEN fence is skipped (use tilemaps/colliders).")]
        [SerializeField] private EdgeCollider2D _shoreFence;
        [Tooltip("Names searched (in order) to auto-find the shore fence when none is assigned.")]
        [SerializeField] private string[] _shoreFenceNames = { "ShoreEdge", "Shoreline" };

        [Header("Surface rain rings (derived _RainIntensity push; Arc C)")]
        // The SHADER draws the surface rain rings; the INTENSITY is DERIVED here (not in HLSL) and pushed as
        // _RainIntensity, mirroring how RainEmitter derives its falling rain via AmbientParticleMath.RainIntensity
        // (visibility + sea-state). Rain is an OCCASIONAL SQUALL: it needs BOTH genuine low visibility (real
        // murk) AND real chop, so a clear or lightly-choppy night rings NOTHING. These shape floats DEFAULT to
        // RainConfig.Default (baseline 0, seaStateWeight 1.0, visOnset 0.65, visFull 0.40, seaOnset 0.30) so the
        // surface RINGS and the falling-RAIN particles agree out of the box. CRITICAL: if the owner retunes rain
        // FEEL, match BOTH this and the RainEmitter's RainConfig — they MUST stay in lockstep so rings + drops
        // share the one derivation (a future refactor can unify them into one shared config - flagged, not built
        // here). Derived-physics push, NOT a per-mood colour, so it is NOT in MoodFloatNames (that would
        // double-drive it). Visual only; reads the deterministic EnvironmentSample, feeds no sim, saves nothing (rule 5).
        // WHERE THE RINGS ARE TURNED ON (2026-07-31 activation): the STRENGTH dial is the material's
        // _RainRingStrength (Water.mat, live everywhere - every scene builder assigns Water.mat to the Sea
        // renderer). It is deliberately ALSO out of MoodFloatNames: _RainIntensity already scales the rings by
        // {sea-state, visibility}, and the mood blend runs on those SAME two axes, so mood-blending the strength
        // would multiply one signal by itself. Kept a single owner knob instead. Every WaterPresets/*.mat carries
        // the key so the editor's "Apply water preset" (a wholesale CopyPropertiesFromMaterial) can't zero it.
        [Tooltip("Rain on a clear, glassy day (0..1). DEFAULT 0 = the rings are OFF until the sea builds AND murks up (matches RainConfig.Default).")]
        [Range(0f, 1f)] [SerializeField] private float _rainBaselineIntensity = 0f;
        [Tooltip("How much HIGHER sea-state (above the onset) drives the rings - the main knob (matches RainConfig SeaStateWeight).")]
        [Range(0f, 2f)] [SerializeField] private float _rainSeaStateWeight = 1.0f;
        [Tooltip("Visibility (0..1) AT/ABOVE which there is NO rain - clear/lightly-hazy air stays dry (matches RainConfig VisOnset).")]
        [Range(0f, 1f)] [SerializeField] private float _rainVisOnset = 0.65f;
        [Tooltip("Visibility (0..1) AT/BELOW which the murk gate is fully OPEN. Must be < VisOnset (matches RainConfig VisFull).")]
        [Range(0f, 1f)] [SerializeField] private float _rainVisFull = 0.40f;
        [Tooltip("Sea-state (0..1) AT/BELOW which the sea is too near-glassy to rain even in murk (matches RainConfig SeaOnset).")]
        [Range(0f, 1f)] [SerializeField] private float _rainSeaOnset = 0.30f;

        // --- shader property ids (cached; no per-frame string lookups) ---
        private static readonly int IdWaterLevel = Shader.PropertyToID("_WaterLevel");
        private static readonly int IdFlow       = Shader.PropertyToID("_Flow");
        private static readonly int IdFlowDir    = Shader.PropertyToID("_FlowDir");
        private static readonly int IdWindDir    = Shader.PropertyToID("_WindDir");
        private static readonly int IdRoughness  = Shader.PropertyToID("_Roughness");
        private static readonly int IdChop       = Shader.PropertyToID("_Chop");
        private static readonly int IdRainIntensity = Shader.PropertyToID("_RainIntensity");
        private static readonly int IdHeightTex  = Shader.PropertyToID("_HeightTex");
        private static readonly int IdHeightMin  = Shader.PropertyToID("_HeightMin");
        private static readonly int IdHeightMax  = Shader.PropertyToID("_HeightMax");
        private static readonly int IdHWorldMin  = Shader.PropertyToID("_HeightWorldMin");
        private static readonly int IdHWorldSize = Shader.PropertyToID("_HeightWorldSize");
        private static readonly int IdSeabedTex  = Shader.PropertyToID("_SeabedTex");
        // The shore-wave field (ShoreWaveField): metres offshore + gradient over the height rect, and its gate.
        private static readonly int IdShoreWaveTex = Shader.PropertyToID("_ShoreWaveTex");
        private static readonly int IdShoreWaveOn  = Shader.PropertyToID("_ShoreWaveOn");
        // (W4-4) The floor's gate: 1 only while a live ground sharing this sea's frame is bound with
        // its kit loaded (TerrainSplatSurface.WriteGroundFloor writes it); 0 keeps the floor off.
        private static readonly int IdDetailLoaded = Shader.PropertyToID("_DetailLoaded");
        // (ADR 0023 arc step 3) the owner's GameConfig salience knobs — pushed from _config when wired.
        private static readonly int IdCapSalienceStrength  = Shader.PropertyToID("_CapSalienceStrength");
        private static readonly int IdCapEnvelopeThreshold = Shader.PropertyToID("_CapEnvelopeThreshold");
        private static readonly int IdEnvelopeBandStrength = Shader.PropertyToID("_EnvelopeBandStrength");
        // The one foam sheet (owner 2026-11-19): how each foam source joins it, pushed from _config when wired.
        private static readonly int IdFoamSheetShore = Shader.PropertyToID("_FoamSheetShore");
        private static readonly int IdFoamSheetCaps = Shader.PropertyToID("_FoamSheetCaps");
        private static readonly int IdFoamSheetStorm = Shader.PropertyToID("_FoamSheetStorm");
        private static readonly int IdFoamSheetConv = Shader.PropertyToID("_FoamSheetConv");
        private static readonly int IdFoamSheetWash = Shader.PropertyToID("_FoamSheetWash");
        private static readonly int IdFoamSheetAgeTear = Shader.PropertyToID("_FoamSheetAgeTear");
        private static readonly int IdFoamSheetEdge = Shader.PropertyToID("_FoamSheetEdge");
        private static readonly int IdFoamSheetDither = Shader.PropertyToID("_FoamSheetDither");
        // (W4-4b) The floor in the shallows: its switch and its bend, pushed from _config beside the salience
        // knobs (GameConfig.ShallowsFloor / ShallowsFloorRefraction). Shader globals, never Properties.
        private static readonly int IdShallowsFloor = Shader.PropertyToID("_ShallowsFloor");
        private static readonly int IdShallowsFloorRefraction = Shader.PropertyToID("_ShallowsFloorRefraction");
        // (2026-11-17, the kelp beds) The weed's clarity under the water (GameConfig.UnderWaterWeedClarity),
        // pushed with the floor's switch. A shader global, never a Property.
        private static readonly int IdUnderWaterClarity = Shader.PropertyToID("_HHUnderWaterClarity");
        // (ADR 0027 #7, gains 2) The water type: the region's sigma and body, the surface's rect and seam, and
        // up to four plumes. Shader globals, never Properties: a surface with no type never writes them, so
        // the shader reads 0 and draws today's sea.
        private static readonly int IdWaterTypeSigma = Shader.PropertyToID("_WaterTypeSigma");
        private static readonly int IdCrestGlowStrength = Shader.PropertyToID("_CrestGlowStrength");
        private static readonly int IdCrestGlowTop = Shader.PropertyToID("_CrestGlowTop");
        private static readonly int IdCrestGlowThickness = Shader.PropertyToID("_CrestGlowThickness");
        private static readonly int IdCrestGlowBands = Shader.PropertyToID("_CrestGlowBands");
        private bool _crestGlowOverride;
        private Vector4 _crestGlowBeforeOverride;
        private static readonly int IdWaterTypeBody = Shader.PropertyToID("_WaterTypeBody");
        private static readonly int IdWaterTypeRect = Shader.PropertyToID("_WaterTypeRect");
        private static readonly int IdWaterTypeSeam = Shader.PropertyToID("_WaterTypeSeam");
        private static readonly int IdWaterPlumeShape = Shader.PropertyToID("_WaterPlumeShape");
        private static readonly int IdWaterPlumeSigma = Shader.PropertyToID("_WaterPlumeSigma");
        private static readonly int IdWaterPlumeBody = Shader.PropertyToID("_WaterPlumeBody");
        private static readonly int IdWaterPlumeCount = Shader.PropertyToID("_WaterPlumeCount");
        // (ADR 0027 #10) The camera FRAMING the ripple band's density fade reads — a GLOBAL, not an MPB
        // property, because it belongs to the camera rather than to this renderer.
        private static readonly int IdSeaFramingHeight = Shader.PropertyToID("_SeaFramingHeight");
        /// <summary>The DRAWN WATERLINE, published for every surface that meets the sea without being it
        /// (the cliff faces of ADR 0032 first). See <see cref="PublishSeaLevel"/> for the packing.</summary>
        private static readonly int IdSeaLevelWorld = Shader.PropertyToID("_HHSeaLevelWorld");
        // (ADR 0027 #6) The advected foam buffer's two drives, READ from the live material rather than
        // pushed to it: the owner's look dial (which gates whether the buffer pass runs at all) and the
        // wind/current blend the buffer advects along.
        private static readonly int IdWakeFoamStrength = Shader.PropertyToID("_WakeFoamStrength");
        private static readonly int IdFoamDriftWindVsCurrent = Shader.PropertyToID("_FoamDriftWindVsCurrent");
        private static readonly int IdSurfDepositStrength = Shader.PropertyToID("_SurfDepositStrength");
        private static readonly int IdSurfSheetSweepMps = Shader.PropertyToID("_SurfSheetSweepMps");
        private static readonly int IdSurfDepositSweepFrom = Shader.PropertyToID("_SurfDepositSweepFromMetres");
        private static readonly int IdShoreSlopeFloorRead = Shader.PropertyToID("_ShoreSlopeFloor");
        private static readonly int IdWashGroundScaleRead = Shader.PropertyToID("_WashGroundScale");
        private static readonly int IdOceanSwellScaleRead = Shader.PropertyToID("_OceanSwellScale");
        private static readonly int IdShoreSampleStep = Shader.PropertyToID("_ShoreSampleStep");

        // ==== Weather-palette MOOD property key set (ADR 0017) ============================================
        // The MOOD/COLOUR properties the weather blend lerps from the anchor presets and pushes via the MPB.
        // This is EXACTLY the non-sim-overridden set the §12 preset library varies (palette grade / colours /
        // foam character / swell / specular / caustics / reflection / fbm tint / surface dressing). It
        // DELIBERATELY EXCLUDES every PHYSICS prop WaterSurface already drives from the sim — _Chop,
        // _Roughness, _Flow, _FlowDir, _WindDir, _WaterLevel, _HeightTex/_Height* — and, for the same
        // reason, the ADR 0027 #10 camera-framing global _SeaFramingHeight (a derived-physics PUSH; easing
        // it from the presets would double-drive it) — so the two are disjoint
        // and compose (no double-drive). The blend reads each anchor material's value PER KEY at runtime
        // (HasProperty-guarded), so the set is read from the SHARED keys the presets actually carry and can't
        // drift from the materials. Names are append-only/stable like the shader properties.
        private static readonly string[] MoodFloatNames =
        {
            // palette grade (ADR 0015) — the guard-rail bounds, per-mood
            "_PaletteGradeStrength", "_PaletteValueFloor", "_PaletteValueCeil", "_PaletteSatCap",
            "_PalettePullStrength", "_PaletteNightFloor",
            // surface tint + dressing strengths
            "_SurfaceTint", "_SurfaceTexStrength", "_FbmStrength", "_SparkleTexStrength",
            // swell character (rolling cohesion bands — visual, NOT _Chop)
            "_OceanSwellStrength", "_OceanSwellSharpness", "_OceanSwellScale",
            // foam character (the §5.9–§5.11 lifecycle/density — NOT _Roughness)
            "_FoamDensity", "_FoamDensityWind", "_FoamThreshold", "_FoamThresholdSoft", "_FoamSolidThreshold",
            "_FoamStreakStretch", "_FoamCrestGate", "_FoamSoftness", "_FoamWidth", "_FoamNoise",
            "_FoamTexStrength", "_WhitecapTexStrength",
            "_WhitecapFormSharpness", "_WhitecapPeakDensity", "_WhitecapCollapseRate",
            // specular
            "_SpecAmount", "_SpecSharpness", "_SpecSwellBias",
            // caustics (+ the Arc C day gate, so a FoggySmother preset can kill the sun-dapple)
            "_CausticAmount", "_CausticScale", "_CausticDepth", "_CausticTexStrength", "_CausticDayGate",
            "_CausticCurvatureBlend", "_CausticCurvatureStep", "_CausticCurvatureGain",
            // seabed absorption (ADR 0027 #7) — ONE turbidity scalar in 1/m, so the weather blend
            // makes a MURKY sea a DERIVED state (Water_StirredBrown is no longer a hand-picked
            // colour: it is high sigma over the same painted ramp). Supersedes the retired
            // "_ShallowTranslucency", which could only fade a SCALAR alpha and never carried
            // per-channel transmission. The per-channel character lives in the fixed
            // _AbsorptionRatio VECTOR (authored art, not eased), which is why the mood-eased half
            // is a single float and fits here (rule 6; twin: WaterAbsorption.Sigma).
            "_Turbidity",
            // aesthetic pass (owner mandate 2026-07-08): deep-blue enrichment, foam clumping, face shading —
            // all look/mood props (a fog preset kills the navy pull + the lit faces; a storm mood can gather
            // the foam harder), never physics.
            "_DeepBlueStrength", "_DeepBlueStart",
            "_FoamClumpStrength", "_FoamClumpScale", "_FoamClumpStretch",
            "_SwellFaceShade",
            // the crest glow (gains 3): light through a thin crest at low sun. A mood float so the fog
            // anchor takes it away, the way a fog preset kills the lit faces: FoggySmother carries none,
            // so it reads the shader's 0 and the ease lands there as the fog thickens. Ships at 0 on
            // every material, an exact passthrough.
            "_CrestGlowStrength",
            // reflection (the §11 sea-state mirror)
            "_ReflectionStrength", "_ReflectionFadeChop", "_ReflectionWindFade", "_ReflectionChopScatter",
            "_ReflectionWindScatter", "_ReflectionSkyTint", "_ReflectionSmear", "_ReflectionSunStreak",
            "_ReflectionSunSharp",
            // the wake's mid stop (W4-1, design 3A): how much brighter than its water churned water reads,
            // and how far it whitens toward the foam — a look per mood (a fog can hush it), never physics.
            "_WakeBodyLift", "_WakeBodyWhiten", "_WakeBodyLiftChroma",
        };
        private static readonly string[] MoodColorNames =
        {
            "_DeepColor", "_ShallowColor", "_FoamColor", "_SpecColor", "_CausticColor", "_ReflectionColor",
            "_FbmTint",
            // palette grade anchor colours (ADR 0015)
            "_PaletteDeep", "_PaletteMid", "_PaletteShallow", "_PaletteFoam",
            // deep-blue enrichment target (the aesthetic pass; per-mood navy)
            "_DeepBlueColor",
        };

        private Renderer _renderer;
        private MaterialPropertyBlock _mpb;
        private Texture2D _heightTex;
        private Texture2D _shoreWaveTex;

        /// <summary>The graphics device the height format was probed on — a probe is only valid for the
        /// device that answered it, and an editor can change device without a domain reload.</summary>
        private GraphicsDeviceType _heightFormatProbedOn = GraphicsDeviceType.Null;
        private TextureFormat _heightFormat = TextureFormat.R8;

        /// <summary>
        /// 🔴 <b>The height bake's texel format — R16 where the device has it, R8 where it does not.</b>
        ///
        /// <para>Rows 9 + 10: eight bits could not hold a SHORELINE. At Nine Mile Creek's spring low the
        /// bared shelf falls 1.6 m in 60 m, and half an 8-bit code — 2.35 cm of elevation — is two
        /// thirds of a metre of GROUND there; the drawn waterline missed the sim's contour by 28.7 cm
        /// RMS, against 1.2 cm with exact values. Measured in <c>SeabedBakeCombTests</c>; the policy and
        /// its reasoning live in <see cref="SeabedBakeMath.FormatPreference"/>.</para>
        ///
        /// <para>Probed once per device rather than per bake: <c>SupportsTextureFormat</c> is a driver
        /// query and a region hop must not pay for it (rule 7).</para>
        /// </summary>
        private TextureFormat HeightFormat()
        {
            GraphicsDeviceType device = SystemInfo.graphicsDeviceType;
            if (_heightFormatProbedOn != device)
            {
                _heightFormatProbedOn = device;
                _heightFormat = SeabedBakeMath.SelectFormat(SystemInfo.SupportsTextureFormat);
            }
            return _heightFormat;
        }
        private float _baseFlow = 0.06f;   // the material's authored Flow floor (read once)
        private float _timer;
        private Camera _framingCam;        // (ADR 0027 #10) cached Camera.main for the ripple framing push

        // --- flow-momentum state (the water's MASS): the VISUAL flow eases toward the live sim ----------
        // Persistent SMOOTHED twins of the live EnvironmentSample current/wind vectors. Each push moves these
        // toward the real sim vectors via frame-rate-independent exponential smoothing (SmoothVectorToward),
        // and ALL pushed uniforms are derived from THESE — so when the sim's wind/current heading wanders the
        // surface eases round instead of snapping. We smooth the VECTORS (not heading+speed apart) so the
        // magnitude naturally DIPS as the vector rotates through a reversal — the "slows, turns, speeds back
        // up" momentum, for free. Presentation only: the boat physics still read the real sample (rule 5).
        private Vector2 _smoothedCurrent;
        private Vector2 _smoothedWind;
        private bool _flowInitialized;     // first push snaps to the live sim (no ease-in from zero on enable)
        private int _groundFloorVersion = -1;   // (W4-4) the ground registry's version at the last floor bind

        // ==== the SAMPLED targets (slow tier) the per-frame ease chases ====================================
        // The sim read is throttled — the tide and the weather are slow, and re-reading four anchor materials
        // key-by-key is the expensive part of a push. What is NOT throttled is the EASE: every value below is
        // a target, and Update eases the drawn value toward it EVERY FRAME. That split is the whole fix for
        // the owner's "choppy/stuttery when transitioning between states": the sim may step, the surface may
        // not. Presentation only — nothing here feeds the sim or is saved (rule 5).
        private bool _targetsValid;              // a slow tick has sampled the sim at least once
        private int _surfaceWeatherEdition;      // LocalWeather.SurfaceEdition as last sampled
        private EnvironmentSample _sample;       // the last sampled weather (the mood blend + rain read it)
        // (ADR 0027 #7, gains 2) The water type's values, folded on the slow tick and pushed every frame.
        // Sized once (rule 7): the push hands the same three arrays back each frame without allocating.
        private readonly WaterRainSignal _waterRain = new WaterRainSignal();
        private readonly Vector4[] _plumeShape = new Vector4[WaterType.MaxPlumes];
        private readonly Vector4[] _plumeSigma = new Vector4[WaterType.MaxPlumes];
        private readonly Vector4[] _plumeBody = new Vector4[WaterType.MaxPlumes];
        private Vector4 _waterTypeSigma;
        private Vector4 _waterTypeBody;
        private Vector4 _waterTypeRect;
        private int _plumeCount;
        private bool _waterTypeLive;             // this surface has a type or a plume to draw
        private bool _waterTypePushed;           // the block holds a type's values (zeros go out once after)
        private Vector2 _targetCurrent, _targetWind;
        private float _targetChop;
        private float _targetWaterLevel;
        private float _easedChop;
        private float _easedWaterLevel;

        // ==== weather-palette state (ADR 0017) — all cached/preallocated so the per-tick blend never allocs --
        private int[] _moodFloatIds;       // cached Shader.PropertyToID for each MoodFloatNames entry
        private int[] _moodColorIds;       // cached Shader.PropertyToID for each MoodColorNames entry
        private float[] _weatherTargetWeights;   // sampled on the slow tick (over {Base,Calm,Storm,Fog})
        private float[] _weatherSmoothedWeights; // persistent eased twin, stepped EVERY FRAME
        private float[] _weatherBlendWeights;    // scratch: the smoothed weights after the master strength
        private bool _weatherInitialized;        // first push snaps the smoothed weights (no ease-in from zero)
        private Material[] _anchorMaterials;      // {Base,Calm,Storm,Fog} resolved once, indexed by Anchor
        private bool _anchorsResolved;            // whether _anchorMaterials + the cached ids are ready

        // ---- the anchor VALUE cache: what makes a per-frame mood blend affordable ------------------------
        // The blend is a weighted sum of the four anchors' value for each key. Reading those values off the
        // Materials costs a HasProperty + GetFloat per anchor per key (~4 × 60 native calls) — fine at 8 Hz,
        // wasteful at 60. The values only change when the owner edits a preset, so they are snapshotted on
        // the slow tick and the per-frame blend is then pure float math over these arrays. An in-Play preset
        // edit still reaches the sea within one refresh, exactly as before. Layout: [anchor * keyCount + key].
        private float[] _anchorFloatValues;
        private bool[] _anchorFloatHas;
        private Color[] _anchorColorValues;
        private bool[] _anchorColorHas;

        // ---- WHICH seabed the current bake actually came from --------------------------------------------
        // Not a cache and not an optimisation: it is the answer to "is the sea drawing this region's real
        // bottom, or the fallback?", which nothing could ask before. Null after a distance-to-land bake, a
        // painted feed, or no bake at all. Read by OnTidalTerrainChanged to re-bake exactly once when a
        // terrain registers LATE, and exposed as BakedTerrain so a test can assert the fact rather than
        // infer it from pixels.
        private ITidalTerrain _bakedTerrain;

        private void Awake()
        {
            _renderer = GetComponent<Renderer>();
            _mpb = new MaterialPropertyBlock();
            if (_renderer.sharedMaterial != null && _renderer.sharedMaterial.HasProperty(IdFlow))
                _baseFlow = _renderer.sharedMaterial.GetFloat(IdFlow);
        }

        private static readonly System.Collections.Generic.List<WaterSurface> s_Live = new System.Collections.Generic.List<WaterSurface>();

        /// <summary>The sea that came in last of those shown now, or null: while one region leaves and the next comes in there
        /// are two, and the next one's is the sea to go by.</summary>
        internal static WaterSurface Newest => s_Live.Count > 0 ? s_Live[s_Live.Count - 1] : null;

        private void OnEnable()
        {
            s_Live.Remove(this);
            s_Live.Add(this);
            // Subscribe BEFORE the bake, never after. A terrain that registers between the bake and the
            // subscription would be missed by both, and that half-frame is exactly the window this is
            // here to close — the whole failure is a registration arriving at a moment nobody is looking.
            GameServices.TidalTerrainChanged += OnTidalTerrainChanged;
            // (ADR 0046) Hold the still-water globals: they follow the registered still water while any sea
            // is live, and read "none" — this shader's pre-seam waterline — wherever a region has no still map.
            StillWaterGlobals.Hold(this);
            BakeHeightMapIfNeeded();
            // (ADR 0027 #7) Publish this region's seabed unconditionally, not only down the two
            // height-feed paths above. Those are skipped whenever the height bake is off or no source
            // resolves — and a surface that never pushes anything would sample the MATERIAL's default
            // _SeabedTex, which is opaque black, and paint a black bottom across its shallows the
            // moment another region turns the keyword on. The push is one SetTexture on enable.
            if (_renderer != null)
            {
                _mpb ??= new MaterialPropertyBlock();
                _renderer.GetPropertyBlock(_mpb);
                FeedSeabedTexture(_mpb);
                _renderer.SetPropertyBlock(_mpb);
            }
            _timer = 0f;
            // First push snaps the smoothed flow to the LIVE sim (no ease-in from a stale zero on enable) — the
            // momentum kicks in only once the surface is already tracking the real current/wind.
            _flowInitialized = false;
            // (ADR 0017) Prepare the weather-palette caches (anchor materials + cached property ids + scratch
            // weight buffers); the first push snaps the smoothed mood weights to the live weather (no ease-in
            // from a stale zero). Cheap; a no-op when the mode is disabled.
            ResolveWeatherAnchorsIfNeeded();
            _weatherInitialized = false;
            // Push once immediately so the surface is correct on the first frame (not a stale material default).
            PushUniforms();
        }

        private void OnDisable()
        {
            s_Live.Remove(this);
            // A STATIC event: an un-hooked subscriber outlives its own GameObject and re-bakes into a
            // destroyed renderer on the next region hop.
            GameServices.TidalTerrainChanged -= OnTidalTerrainChanged;
            // Clear the per-renderer overrides so the shared material reads as authored if this is removed.
            if (_renderer != null) _renderer.SetPropertyBlock(null);
            // Withdraw the published palette. Only this surface's own entry is cleared (the seam checks the
            // owner), so a region hop that enables the next sea before disabling the old one cannot leave
            // the wake with no palette.
            SeaPalette.Clear(this);
            // Leave the published waterline UNSET rather than frozen on the last tide — a stopped play
            // session must not haunt the editor's globals, and a scene with no water must not leave a
            // cliff standing in a sea that is not there (the _DayNightTint / _MoonDir "unset" convention,
            // and the WaveFieldBridge.PublishEmpty discipline).
            PublishSeaLevelUnset();
            SeabedGlobals.PublishUnset();   // the published seabed goes with the waterline (ADR 0040 rev 3)
            StillWaterGlobals.Release(this);   // the last sea to go unsets the still water too (ADR 0046)
            SeaReachGlobals.Release(this);     // ...and its sea-reach map (only this sea's own)
            // (WS-2) Free the baked fallback height texture (the painted path never allocates _heightTex).
            DestroyBakedHeightTexture();
            DestroyShoreWaveTexture();
        }

        /// <summary>
        /// Publish THE DRAWN WATERLINE as one global, for everything that is not water but MEETS it.
        ///
        /// <para><b>Packing</b> (<c>_HHSeaLevelWorld</c>):
        /// <c>x</c> = the drawn sea level in metres — the SAME eased number this component is about to
        /// push as <c>_WaterLevel</c>, never a second read of the tide;
        /// <c>y</c> = the frequency scale the DRAWN sea runs its wave field at, and
        /// <c>z</c> = the displaced-sea exaggeration, both read live from the Core
        /// <see cref="DisplacedSea"/> seam (1 and 1 when there is no displaced sea — the flat plane);
        /// <c>w</c> = 1, the "published at all" flag. All-zero (w = 0) is the unset state and every
        /// consumer must treat it as "there is no sea here", exactly as the water shader treats
        /// <c>_HHFoamBufferWorld.z &lt;= 0</c>.</para>
        ///
        /// <para>⚠️ <b>y and z are borrowed, not re-declared.</b> <c>_OceanSwellScale</c> becoming
        /// geometry is this repo's most expensive art defect (it let the real crests board every hull for
        /// weeks), and the fix was to publish the LIVE value instead of letting a second consumer assume
        /// 1. A cliff waterline that surged at the sim's wavelengths while the sea drew at 2.8× would be
        /// the same defect wearing a different hat, so both terms come off the one seam that already
        /// carries them. Twin: <see cref="CliffWaterlineMath"/>.</para>
        /// </summary>
        private void PublishSeaLevel(float waterLevelMeters)
        {
            FoamInjectionRegistry.PublishTransportSeaLevel(waterLevelMeters, true);
            float freqScale = 1f;
            float exaggeration = 1f;
            if (DisplacedSea.TryGet(out DisplacedSeaState sea))
            {
                freqScale = sea.FreqScale;
                exaggeration = sea.Exaggeration;
            }
            Shader.SetGlobalVector(IdSeaLevelWorld,
                                   new Vector4(waterLevelMeters, freqScale, exaggeration, 1f));
        }

        /// <summary>The waterline SILENT — the unset convention (see <see cref="PublishSeaLevel"/>).</summary>
        /// <summary>The material's shore-gradient sample step, for the published seabed's consumers (the
        /// foam buffer's deposit derives the shore direction with it, as the fragment does).</summary>
        private float ShoreSampleStep()
        {
            Material m = _renderer != null ? _renderer.sharedMaterial : null;
            return m != null && m.HasProperty(IdShoreSampleStep) ? m.GetFloat(IdShoreSampleStep) : 0.4f;
        }

        private static void PublishSeaLevelUnset()
        {
            Shader.SetGlobalVector(IdSeaLevelWorld, Vector4.zero);
            FoamInjectionRegistry.PublishTransportSeaLevel(0, false);
            FoamInjectionRegistry.PublishTransportStrengths(Vector3.zero);
        }

        private void OnDestroy()
        {
            // (WS-2) Belt-and-braces: ensure the baked texture is freed even if OnDisable didn't run.
            DestroyBakedHeightTexture();
            DestroyShoreWaveTexture();
        }

        private void DestroyShoreWaveTexture()
        {
            if (_shoreWaveTex == null) return;
            if (Application.isPlaying) Destroy(_shoreWaveTex);
            else DestroyImmediate(_shoreWaveTex);
            _shoreWaveTex = null;
        }

        /// <summary>
        /// (WS-2) Destroy the baked distance-to-land fallback texture if one was allocated, choosing the
        /// play/edit-correct teardown. The painted St Peters path feeds <see cref="_paintedHeightTex"/> (an
        /// asset texture we never own) and never allocates <see cref="_heightTex"/>, so this is a no-op there.
        /// </summary>
        private void DestroyBakedHeightTexture()
        {
            _bakedTerrain = null;   // invariant: no bake texture ⇒ nothing was baked from a terrain
            if (_heightTex == null) return;
            if (Application.isPlaying) Destroy(_heightTex);
            else DestroyImmediate(_heightTex);
            _heightTex = null;
        }

        private void Update()
        {
            // Every frame, NOT on the throttled tick: the framing changes on a zoom step and eases over the
            // CameraFollow tween, so a few-Hz push would visibly step the ripple density through the ease.
            // One SetGlobalFloat, no allocation (rule 7).
            PushCameraFraming();

            // The two tiers. SAMPLING the sim is throttled (the sea is slow, and re-reading the mood anchors
            // is the expensive half); EASING and PUSHING is not. The old code did both on the same few-Hz
            // tick and pushed the sampled values RAW, so every state change arrived as a staircase of ~125 ms
            // steps — the owner's "choppy when transitioning between states, it gets stuttery". Two of the
            // stepped values were spatial FREQUENCIES (_Chop through _BandScaleResponse, _OceanSwellScale
            // through the vertex stage), and a frequency step slides every pattern by an amount proportional
            // to distance from the world origin — at St Peters' ±380 m that is tens of radians of phase in
            // one step, on the surface AND, through DisplacedSea, under the hull.
            _timer -= Time.deltaTime;
            bool sampleTick = _timer <= 0f;
            if (sampleTick) _timer = _refreshHz > 0f ? 1f / _refreshHz : 0.2f;

            PushUniforms(sampleTick, Time.deltaTime);
        }

        /// <summary>
        /// (ADR 0027 #10) Publish how many METRES of sea the camera currently frames down the screen, as the
        /// global <c>_SeaFramingHeight</c>. Only the ripple band's density fade reads it.
        ///
        /// <para><b>Why the shader needs this at all.</b> The ADR asked #10 for a per-discrete-zoom-tier
        /// amplitude fade, on the premise that a ripple goes sub-pixel at a wider tier. It does not:
        /// <c>assetsPPU</c> is locked at 32 and the camera frames a tier by changing its REFERENCE
        /// RESOLUTION, so a ripple is the same 3.8 px at every framing the game has (pinned by
        /// <c>RipplePixelFootprintTests</c>). What varies is how many ripple CYCLES are on screen — ~6× more
        /// at the widest framing than the tightest — so the fade is keyed to the framing instead. See
        /// <see cref="WaterRipple.FramingFade01"/> and the ADR's #10 amendment.</para>
        ///
        /// <para><b>Unset means NO fade, deliberately.</b> Edit mode publishes 0 (rather than leaving a stale
        /// value from a previous Play session), and the shader's <c>&lt;= 0</c> branch turns that into full
        /// strength — so the owner authoring in the Scene view sees the band he is tuning, instead of a
        /// silently blank sea. Same convention as the <c>_WaveFieldParams</c> "count 0 = not published".</para>
        ///
        /// <para>A GLOBAL rather than an MPB property because it belongs to the CAMERA, not to this renderer;
        /// the <c>WaveFieldBridge</c>/<c>GrassWindBridge</c> pattern. Reads the camera only — feeds no sim,
        /// saves nothing (rule 5).</para>
        /// </summary>
        private void PushCameraFraming()
        {
            float framingMetres = 0f;
            if (Application.isPlaying)
            {
                if (_framingCam == null) _framingCam = Camera.main;
                // Orthographic only: the whole framing argument is "half-height × 2 = metres of sea down the
                // screen", which a perspective camera does not have. A non-ortho (or absent) camera publishes
                // 0 = no fade, which is the safe end — the band renders, it just does not thin out.
                if (_framingCam != null && _framingCam.orthographic)
                    framingMetres = Mathf.Max(0f, _framingCam.orthographicSize * 2f);
            }
            Shader.SetGlobalFloat(IdSeaFramingHeight, framingMetres);
        }

#if UNITY_EDITOR
        /// <summary>
        /// (ADR 0014) When an Inspector value changes in EDIT MODE — the painted texture, the world rect, or
        /// the preview tide slider — re-feed the height map + re-push the preview level so the Scene view
        /// updates immediately (no Play, no re-enable). Skipped in Play (the live sim drives it) and guarded
        /// for the un-awoken state. Editor-only; presentation, drives no sim (rule 5).
        /// </summary>
        private void OnValidate()
        {
            if (Application.isPlaying) return;
            if (this == null || !isActiveAndEnabled) return;
            if (_renderer == null) _renderer = GetComponent<Renderer>();
            if (_renderer == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            // Defer to avoid SendMessage-during-OnValidate warnings on some Unity versions.
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this == null || _renderer == null) return;
                BakeHeightMapIfNeeded();
                PushUniforms();
            };
        }
#endif

        /// <summary>
        /// The editor / on-enable entry point: sample the sim AND snap every eased value to what was
        /// sampled, then push. A zero <c>dt</c> means "no time has passed", which the ease reads as a snap —
        /// exactly right for <see cref="OnValidate"/> (the owner scrubs the preview tide slider and expects
        /// the Scene view to answer immediately, not to ease over half a second) and for the first push
        /// after enable (no ease-in from a stale zero).
        /// </summary>
        private void PushUniforms() => PushUniforms(true, 0f);

        /// <summary>
        /// Push the sim → shader uniforms, in two tiers.
        ///
        /// <para><paramref name="sampleSim"/> (the throttled tick) re-reads the deterministic sim and the
        /// mood anchor materials into the TARGET fields. <paramref name="dt"/> (every frame) eases the drawn
        /// values toward those targets and pushes them. Splitting the two is what removes the visible 8 Hz
        /// staircase: the sample rate no longer sets the motion rate.</para>
        ///
        /// <para>A <paramref name="dt"/> of 0 (or the first push) SNAPS — see <see cref="PushUniforms()"/>.</para>
        /// </summary>
        private void PushUniforms(bool sampleSim, float dt)
        {
            if (_renderer == null) return;
            var env = GameServices.Environment;
            if (env == null)
            {
                // No sim yet (EDIT MODE / pre-boot). ADR 0014: rather than leave the material at its
                // uniform-deep default (the coast invisible while designing), push the PREVIEW water level so
                // the baked/painted height map reveals the coast — land dry, the bar baring, the channel
                // flooded — and the owner can scrub _previewTideLevel to see any tide WITHOUT pressing Play.
                // Presentation only: feeds no sim, saves nothing (rule 5). In Play this branch is skipped and
                // the live tide drives _WaterLevel below.
                if (_previewInEditMode && !Application.isPlaying)
                {
                    _renderer.GetPropertyBlock(_mpb);
                    _mpb.SetFloat(IdWaterLevel, _previewTideLevel);
                    // Edit mode gets the same PUBLISHED waterline, from the same preview tide — so a
                    // cliff face drawn in the Scene view stands in the sea the owner is scrubbing rather
                    // than in a stale one (the ADR 0014 preview contract, extended to the new consumer).
                    PublishSeaLevel(_previewTideLevel);
                    // The owner's salience knobs show in the Scene view too, so edit-mode design
                    // reads the same sea Play will (a no-op while no config is wired).
                    PushSalienceKnobs(_mpb);
                    PushShallowsFloor(_mpb);
                    PushFoamSheet(_mpb);
                    // The region's water type shows in the Scene view too, dry: no clock, no rain to remember.
                    SampleWaterType(0.0, null);
                    PushWaterType(_mpb);
                    PushCrestGlow(_mpb, 1f);
                    // (W4-4) Re-bind the floor only when a ground enabled, disabled or re-pushed.
                    if (_groundFloorVersion != TerrainSplatSurface.LiveVersion) FeedGroundFloor(_mpb);
                    _renderer.SetPropertyBlock(_mpb);
                }
                return;
            }

            // ---- SLOW TIER: re-read the deterministic sim + the mood anchors into the TARGETS -------------
            // A local storm that shades the surface came on or lifted: read again now, not on the next
            // slow tick, so its sample is not drawn on after it has gone.
            if (_surfaceWeatherEdition != LocalWeather.SurfaceEdition)
            {
                _surfaceWeatherEdition = LocalWeather.SurfaceEdition;
                _targetsValid = false;
            }
            if (sampleSim || !_targetsValid) SampleSimTargets(env);
            // The sea-reach blend follows a tuning edit on the slow tier (no flood, no upload).
            if (sampleSim) SeaReachGlobals.RefreshBlend(this);

            // ---- FAST TIER: ease every drawn value toward its target, THIS FRAME --------------------------
            // Frame-rate-independent exponential easing, so a 30 fps machine and a 144 fps machine reach the
            // same place at the same wall-clock moment (the 1 − exp factors compose under sub-stepping).
            EaseTowardTargets(dt);

            EnvironmentSample s = _sample;
            float waterLevel = _easedWaterLevel;
            float chop = _easedChop;

            // All the direction/speed uniforms come from the SMOOTHED vectors, so every wind/current-driven
            // layer inherits the same momentum (cohesive). The boat physics still read the real
            // EnvironmentSample directly (rule 5).
            float flow = FlowSpeed(_smoothedCurrent, _baseFlow, _flowSpeedScale, _currentForFullFlow);
            Vector2 flowDir = FlowDirection(_smoothedCurrent);
            Vector2 windDir = WindDirection(_smoothedWind);
            float roughness = Roughness(_smoothedWind, _windForFullRoughness);

            // (ADR 0027 #6) Publish the advected foam buffer's two drives to the Art-side registry the
            // renderer feature consults. Both are READS of the live material, not pushes to it:
            //
            //  • the owner's LOOK DIAL (_WakeFoamStrength). This is the "effect off" half of the
            //    zero-cost-when-idle contract — at 0 (the shipped value) the water shader draws nothing
            //    from the buffer, so the feature does not bother filling one. It stays OUT of
            //    MoodFloatNames on purpose: it is owner look policy, not weather mood, and easing it
            //    from the eight presets would be the same double-drive trap _RainRingStrength documents.
            //  • the DRIFT AXIS the whole buffer advects along — the same wind/current blend the
            //    shader's own foam and whitecaps already drift with (FoamDriftDir), off the SMOOTHED
            //    vectors so the buffer inherits the same momentum as every other wind-driven layer,
            //    times the pushed flow speed (the shader scrolls foam at exactly _Flow m/s).
            //    ⚠️ The GLOBAL blend, without FoamDriftDir()'s per-position shoreward bias: a rigid
            //    buffer scroll is uniform by construction and cannot carry a position-dependent term.
            Material live = _renderer.sharedMaterial;
            // Owner transport policy, not a weather-eased mood. Absent material means exact passthrough.
            FoamInjectionRegistry.PublishTransportStrengths(FoamTransport.ReadStrengths(live));
            if (live != null)
            {
                float wakeFoamStrength = live.HasProperty(IdWakeFoamStrength)
                    ? live.GetFloat(IdWakeFoamStrength) : 0f;
                FoamInjectionRegistry.PublishLookStrength(wakeFoamStrength);
                float windVsCurrent = live.HasProperty(IdFoamDriftWindVsCurrent)
                    ? live.GetFloat(IdFoamDriftWindVsCurrent) : 0.5f;
                FoamInjectionRegistry.PublishDriftVelocity(
                    FoamDriftDirection(_smoothedWind, _smoothedCurrent, windVsCurrent) * flow);
                // (ADR 0040 rev 3) …and the bore's DEPOSIT dial, with the DRAWN wave scale the bore is
                // evaluated at — the same _OceanSwellScale / WAVE_LEGACY_SCALE_REF the fragment uses, so the
                // foam is laid under the front the water is drawing and not under the sim's.
                float surfDeposit = live.HasProperty(IdSurfDepositStrength) ? live.GetFloat(IdSurfDepositStrength) : 0f;
                float drawnScale = live.HasProperty(IdOceanSwellScaleRead)
                    ? live.GetFloat(IdOceanSwellScaleRead) / DisplacedWaterSurface.WaveLegacyScaleRef : 1f;
                FoamInjectionRegistry.PublishSurfDeposit(surfDeposit, drawnScale);
                // …and the sweep the foam it lays arrives by: the sheet's speed, from the deposit's own start (shorter
                // than the sheet's, so the residue is laid while the sheet still covers it).
                FoamInjectionRegistry.PublishSurfDepositSweep(new Vector4(
                    live.HasProperty(IdSurfSheetSweepMps) ? live.GetFloat(IdSurfSheetSweepMps) : 0f,
                    live.HasProperty(IdSurfDepositSweepFrom) ? live.GetFloat(IdSurfDepositSweepFrom) : 0f,
                    live.HasProperty(IdShoreSlopeFloorRead) ? live.GetFloat(IdShoreSlopeFloorRead) : 0f,
                    live.HasProperty(IdWashGroundScaleRead) ? live.GetFloat(IdWashGroundScaleRead) : 0f));
            }

            // ⭐ THE WATERLINE, PUBLISHED (2026-08-06). Everything that is NOT water but MEETS the water
            // needs the same drawn sea this material is about to be handed — the cliff faces that stand
            // in it (ADR 0032) are the first consumer, and any quay wall or piling after them is the
            // next. A GLOBAL rather than a per-renderer push, because the sea level belongs to the region
            // and not to any one renderer (the _SeaFramingHeight idiom), and ONE publisher, so no
            // consumer can ever draw a waterline the sea does not have.
            PublishSeaLevel(waterLevel);

            _renderer.GetPropertyBlock(_mpb);
            _mpb.SetFloat(IdWaterLevel, waterLevel);
            _mpb.SetFloat(IdFlow, flow);
            _mpb.SetVector(IdFlowDir, new Vector4(flowDir.x, flowDir.y, 0f, 0f));
            // Push the WIND direction too (the sim varies it over time): the shader scrolls its wind-chop
            // octave along this, so the surface follows the wind instead of only marching down the fixed
            // current axis. Direction only — wind STRENGTH still drives _Roughness below. Both come from the
            // SMOOTHED wind vector, so the wind-driven layers ease round with the same momentum as the flow.
            _mpb.SetVector(IdWindDir, new Vector4(windDir.x, windDir.y, 0f, 0f));
            _mpb.SetFloat(IdRoughness, roughness);
            _mpb.SetFloat(IdChop, chop);

            // DERIVED rain intensity for the shader's surface RAIN RINGS. Computed ONCE here (never re-derived
            // in HLSL) via the SHARED AmbientParticleMath.RainIntensity - the exact call RainEmitter makes for
            // the falling rain - so the surface rings and the rain particles share one derivation. It reads the
            // deterministic EnvironmentSample (sea-state + visibility); it is a physics-style push, NOT a mood
            // colour (so it stays out of MoodFloatNames - no double-drive). _Chop == SeaState01 today but is a
            // distinct retunable knob, so we pass s.SeaState01 directly, not the pushed _Chop. Visual only.
            float rainIntensity = AmbientParticleMath.RainIntensity(
                s.Visibility, s.SeaState01, _rainBaselineIntensity, _rainSeaStateWeight,
                _rainVisOnset, _rainVisFull, _rainSeaOnset);
            rainIntensity = LocalWeather.Rain(rainIntensity);   // and a local squall's own rain, as the drops do
            _mpb.SetFloat(IdRainIntensity, rainIntensity);

            // (ADR 0027 #7, gains 2) The water type, folded on the slow tick; a no-op for a surface that has
            // never had one (today's sea, exactly).
            PushWaterType(_mpb);

            // (ADR 0023 arc step 3) The owner's GameConfig salience knobs, re-read EVERY tick so an
            // in-Play config edit reaches the sea within one refresh. Pushed on the flat renderer's
            // block, which the displaced surface COPIES each tick — one push covers both passes.
            PushSalienceKnobs(_mpb);
            PushShallowsFloor(_mpb);
            PushFoamSheet(_mpb);

            // (W4-4) The ground's floor, re-bound only when a ground enabled, disabled or re-pushed: an
            // int compare per push, and the bind itself writes no new texture and allocates nothing.
            if (_groundFloorVersion != TerrainSplatSurface.LiveVersion) FeedGroundFloor(_mpb);

            // (ADR 0017) WEATHER-DRIVEN MOOD: when enabled, blend the MOOD/COLOUR props from the anchor presets
            // by the eased weather weights and override them on the SAME MPB — composing with the physics props
            // just pushed (disjoint key sets, no double-drive). The weights were eased THIS FRAME by
            // EaseTowardTargets and the anchor values were snapshotted on the sample tick, so this is pure
            // float math over cached arrays. Visual only: the Water.mat asset is never written (all overrides
            // ride the MPB), saves nothing (rule 5).
            ApplyWeatherPalette(_mpb);
            float glowNonFog = _weatherPaletteEnabled && _weatherBlendWeights != null
                ? 1f - _weatherBlendWeights[(int)WeatherWaterPalette.Anchor.Fog] : 1f;
            PushCrestGlow(_mpb, glowNonFog);

            _renderer.SetPropertyBlock(_mpb);

            // (owner ask 2026-08-27) PUBLISH THE PALETTE. The wake's foam ages down the sea's own ramp
            // rather than into transparency, and the ramp it must walk is the one THIS surface is drawing
            // itself with right now — after the mood blend above, which the weather moves every frame. So it
            // is published from the values that just went onto the block, never from the asset and never
            // from a copy taken once: a consumer holding a copy would keep yesterday's blues through a
            // squall. Core seam, so Boats never reaches into Art (rule 4). Presentation only (rule 5).
            PublishSeaPalette();
        }

        /// <summary>
        /// Push the four ADR 0015 palette anchors onto the Core <see cref="SeaPalette"/> seam as they stand
        /// after this frame's mood blend — and, since W4-1 (design 3A), the wake's two dials and the water
        /// body (<see cref="WaterBody"/>) the aged wake ends on.
        ///
        /// <para>Each anchor is read from the property BLOCK when the blend wrote one there and from the
        /// shared material otherwise — which is the honest reading of "what is this surface drawing with",
        /// because that is exactly the precedence the GPU will apply. A material with no palette anchors at
        /// all (an old preset) publishes nothing, and every consumer falls back to its own serialized colour:
        /// the OFF contract, reached by absence rather than by a flag.</para>
        /// </summary>
        private void PublishSeaPalette()
        {
            if (_renderer == null) return;
            Material mat = _renderer.sharedMaterial;
            if (mat == null || !mat.HasProperty(PaletteFoamId)) return;

            SeaPalette.Publish(this, new SeaPaletteState(
                EffectivePaletteColor(mat, PaletteDeepId),
                EffectivePaletteColor(mat, PaletteMidId),
                EffectivePaletteColor(mat, PaletteShallowId),
                EffectivePaletteColor(mat, PaletteFoamId),
                EffectiveFloat(mat, WakeBodyLiftId, 1f),
                EffectiveFloat(mat, WakeBodyWhitenId, 0f),
                1f - EffectiveFloat(mat, WakeBodyLiftChromaId, 1f),
                WaterBody(mat)));
        }

        /// <summary>
        /// THE WATER ITSELF, as this surface draws it before any light layer (W4-1, design 3A): the depth
        /// ramp or the two-colour lerp, the depth range and the deep-blue pull, each at the value the GPU
        /// will see. An aged wake sprite ends on this at its own depth. The band in the shader ends on the
        /// LIT water instead (<c>col.rgb</c> at its own composite; W4-1 C2): the reflection, the spec and the
        /// sky are GPU-only, so the sprites keep this water and reach the lit sea by their alpha fade.
        ///
        /// <para>The ramp's texels are read ONCE per ramp texture (<c>DepthRamp.png</c> is imported
        /// readable for exactly this: 256×8 RGBA, 8 KB of CPU memory, no GPU readback), then shared by
        /// reference every publish. A ramp that cannot be read publishes no water at all, so the sprites
        /// keep ending on the mid anchor as they did before 3A, and it is said once in the console.</para>
        /// </summary>
        private SeaWaterBody WaterBody(Material mat)
        {
            Color32[] ramp = null;
            if (mat.IsKeywordEnabled("_USE_DEPTHRAMP"))
            {
                ramp = DepthRampRow(mat.HasProperty(DepthRampId) ? mat.GetTexture(DepthRampId) : null);
                if (ramp == null) return default;
            }
            return new SeaWaterBody(ramp,
                EffectivePaletteColor(mat, ShallowColorId), EffectivePaletteColor(mat, DeepColorId),
                EffectiveFloat(mat, ShallowDepthId, 0f), EffectiveFloat(mat, DeepDepthId, 1f),
                EffectiveFloat(mat, DepthBandsId, 0f),
                EffectivePaletteColor(mat, DeepBlueColorId),
                EffectiveFloat(mat, DeepBlueStartId, 0f), EffectiveFloat(mat, DeepBlueStrengthId, 0f));
        }

        /// <summary>The row of the depth ramp the shader samples (v = 0.5, point: row ⌊h/2⌋), shallow end
        /// first — read when the ramp texture changes, never per tick. Null when it cannot be read.</summary>
        private Color32[] DepthRampRow(Texture texture)
        {
            if (ReferenceEquals(texture, _depthRampSource)) return _depthRampRow;
            _depthRampSource = texture;
            _depthRampRow = null;

            var tex = texture as Texture2D;
            if (tex != null && tex.isReadable && tex.width > 0 && tex.height > 0)
            {
                Color32[] all = tex.GetPixels32();
                int row = Mathf.Min(tex.height / 2, tex.height - 1);
                _depthRampRow = new Color32[tex.width];
                System.Array.Copy(all, row * tex.width, _depthRampRow, 0, tex.width);
            }
            else if (texture != null)
            {
                Debug.LogWarning($"[WaterSurface] the depth ramp '{texture.name}' is not readable, so wake " +
                                 "sprites cannot end on the water they ride on and keep ending on the mid " +
                                 "anchor (W4-1). Tick Read/Write on its import.", this);
            }
            return _depthRampRow;
        }

        /// <summary>The value the GPU will actually see for one colour property: the MPB override where one
        /// exists, else the shared material's own value.</summary>
        private Color EffectivePaletteColor(Material mat, int id)
        {
            if (_mpb != null && _mpb.HasColor(id)) return _mpb.GetColor(id);
            return mat.HasProperty(id) ? mat.GetColor(id) : Color.white;
        }

        /// <summary>The float twin of <see cref="EffectivePaletteColor"/>: the MPB value where the mood blend
        /// wrote one, else the shared material's; <paramref name="fallback"/> if the shader has no such
        /// property.</summary>
        private float EffectiveFloat(Material mat, int id, float fallback)
        {
            if (_mpb != null && _mpb.HasFloat(id)) return _mpb.GetFloat(id);
            return mat.HasProperty(id) ? mat.GetFloat(id) : fallback;
        }

        // W4-1 (design 3A): the wake's two dials and the water body's inputs, resolved once.
        private static readonly int WakeBodyLiftId     = Shader.PropertyToID("_WakeBodyLift");
        private static readonly int WakeBodyWhitenId   = Shader.PropertyToID("_WakeBodyWhiten");
        private static readonly int WakeBodyLiftChromaId = Shader.PropertyToID("_WakeBodyLiftChroma");
        private static readonly int DepthRampId        = Shader.PropertyToID("_DepthRamp");
        private static readonly int ShallowColorId     = Shader.PropertyToID("_ShallowColor");
        private static readonly int DeepColorId        = Shader.PropertyToID("_DeepColor");
        private static readonly int ShallowDepthId     = Shader.PropertyToID("_ShallowDepth");
        private static readonly int DeepDepthId        = Shader.PropertyToID("_DeepDepth");
        private static readonly int DepthBandsId       = Shader.PropertyToID("_DepthBands");
        private static readonly int DeepBlueColorId    = Shader.PropertyToID("_DeepBlueColor");
        private static readonly int DeepBlueStartId    = Shader.PropertyToID("_DeepBlueStart");
        private static readonly int DeepBlueStrengthId = Shader.PropertyToID("_DeepBlueStrength");
        private Texture _depthRampSource;    // the ramp texture _depthRampRow was read from
        private Color32[] _depthRampRow;     // its sampled row, shallow first (null = unreadable / none)

        // The four ADR 0015 anchor ids, resolved once. Deliberately independent of the MoodColorNames
        // array: the palette must publish whether or not the weather-mood blend is switched on.
        private static readonly int PaletteDeepId    = Shader.PropertyToID("_PaletteDeep");
        private static readonly int PaletteMidId     = Shader.PropertyToID("_PaletteMid");
        private static readonly int PaletteShallowId = Shader.PropertyToID("_PaletteShallow");
        private static readonly int PaletteFoamId    = Shader.PropertyToID("_PaletteFoam");

        /// <summary>
        /// SLOW TIER (the throttled tick): read the deterministic sim and the mood anchor materials into the
        /// TARGET fields the per-frame ease chases. Everything expensive lives here — the environment sample,
        /// the tide evaluation, and the four-anchor × ~60-key material read — so the per-frame tier stays
        /// pure arithmetic over cached arrays (rule 7).
        ///
        /// <para>Sampling at a few Hz remains correct: the tide moves ≤ 3.5 cm/s and the weather drifts over
        /// minutes, so 125 ms of sample latency is invisible. What was NOT correct was letting that cadence
        /// be the rate the surface MOVES at.</para>
        /// </summary>
        private void SampleSimTargets(IEnvironmentService env)
        {
            double now = GameServices.Clock != null ? GameServices.Clock.TotalSeconds : 0.0;
            _sample = LocalWeather.ShadeSurface(env.Sample());   // a local storm that asks for it is drawn too
            _targetWaterLevel = env.WaterLevelAt(now);
            _targetCurrent = _sample.CurrentVector;
            _targetWind = _sample.WindVector;
            _targetChop = Choppiness(_sample.SeaState01);
            SampleWaterType(now, env);

            // The mood blend's two slow halves: the target weights (a pure function of the sample) and the
            // snapshot of what each anchor material says for each key. Both only need the sample cadence; the
            // per-frame tier eases the WEIGHTS and re-blends from the snapshot.
            if (_weatherPaletteEnabled)
            {
                ResolveWeatherAnchorsIfNeeded();
                if (_anchorsResolved)
                {
                    WeatherWaterPalette.BlendWeightsNonAlloc(
                        _weatherTargetWeights, _sample.SeaState01, _sample.Visibility,
                        _seaStateThreshold, _seaStateCurve, _fogThreshold, _fogCurve, _calmReach);
                    RefreshAnchorValueCache();
                }
            }

            _targetsValid = true;
        }

        /// <summary>
        /// FAST TIER (every frame): step every continuously-varying drawn value one exponential step toward
        /// the sampled target. This is the fix for the owner's "choppy when transitioning between states, it
        /// gets stuttery" — and, through <c>_OceanSwellScale</c> reaching
        /// <c>DisplacedSea</c> → <c>BoatWaveMotion</c>, for part of "the boat physics still feel jerky".
        ///
        /// <para>A <paramref name="dt"/> ≤ 0, or the first pass, SNAPS: no ease-in from a stale zero on
        /// enable, and an edit-mode slider scrub answers immediately.</para>
        ///
        /// <para>Presentation only — every value here is something the player SEES. The sim is untouched and
        /// nothing is saved (rule 5).</para>
        /// </summary>
        private void EaseTowardTargets(float dt)
        {
            // Use the short trains' window at the same clock, including between slow weather ticks.
            if (GameServices.Environment is IWaveWindSource history)
            {
                var field = GameServices.WaveField;
                var wind = WaveMemory.ShortWind(history, WaveFieldAnimator.HourTimeSeconds, in field);
                _targetWind = wind.Wind;
                _targetChop = Choppiness(wind.SeaState01);
            }
            bool snap = dt <= 0f || !_flowInitialized;
            if (snap)
            {
                _smoothedCurrent = _targetCurrent;
                _smoothedWind = _targetWind;
                _easedChop = _targetChop;
                _easedWaterLevel = _targetWaterLevel;
                _flowInitialized = true;
            }
            else
            {
                _smoothedCurrent = SmoothVectorToward(_smoothedCurrent, _targetCurrent, _flowResponseTime, dt);
                _smoothedWind = _targetWind;
                _easedChop = _targetChop;
                _easedWaterLevel = SmoothScalarToward(_easedWaterLevel, _targetWaterLevel,
                                                      _waterLevelResponseTime, dt);
            }

            // The mood weights ride the same tier. Their τ is unchanged (the 8 s mood response the owner
            // tuned); what changed is that it is now EVALUATED per frame instead of 8 times a second, which
            // is what made a weather transition arrive as a staircase in _OceanSwellScale — a spatial
            // FREQUENCY, so each step slid every pattern by an amount proportional to distance from the
            // world origin. Same destination, same time constant, continuous path.
            if (_weatherPaletteEnabled && _anchorsResolved && _weatherSmoothedWeights != null)
            {
                if (snap || !_weatherInitialized)
                {
                    for (int i = 0; i < _weatherSmoothedWeights.Length; i++)
                        _weatherSmoothedWeights[i] = _weatherTargetWeights[i];
                    _weatherInitialized = true;
                }
                else
                {
                    WeatherWaterPalette.EaseWeights(
                        _weatherSmoothedWeights, _weatherTargetWeights, _weatherPaletteResponseTime, dt);
                }
            }
        }

        /// <summary>
        /// (ADR 0023 arc step 3) Push the owner's three GameConfig salience knobs onto the block —
        /// <c>_CapSalienceStrength</c> / <c>_CapEnvelopeThreshold</c> / <c>_EnvelopeBandStrength</c>
        /// from <see cref="GameConfig.DisplacedWater"/>. A no-op with no config wired (the
        /// material/shader defaults then apply — identical values by the lockstep pin, so wiring the
        /// config changes nothing until the owner actually tunes it). These keys are DELIBERATELY
        /// absent from <see cref="MoodFloatNames"/>: they are owner policy, not weather mood — adding
        /// them there would double-drive this push. The remaining salience properties
        /// (solid margin / dither band / band count / dither window) are style constants and stay
        /// material-level (see <c>DisplacedWaterSettings</c>).
        /// </summary>
        private void PushSalienceKnobs(MaterialPropertyBlock mpb)
        {
            if (_config == null) return;
            DisplacedWaterSettings dw = _config.DisplacedWater;
            mpb.SetFloat(IdCapSalienceStrength, dw.CapSalienceStrength);
            mpb.SetFloat(IdCapEnvelopeThreshold, dw.CapEnvelopeThreshold);
            mpb.SetFloat(IdEnvelopeBandStrength, dw.EnvelopeBandStrength);
        }

        /// <summary>
        /// The one foam sheet (the owner, 2026-11-19): how each foam source joins the sea's one foam sheet,
        /// from <see cref="GameConfig.FoamSheet"/>, re-read every push like the salience knobs. A no-op with
        /// no config wired: the shader's property defaults are the same values (<c>FoamSheetTests</c> pins
        /// the pair). Owner policy, not weather mood, so absent from <see cref="MoodFloatNames"/>.
        /// </summary>
        private void PushFoamSheet(MaterialPropertyBlock mpb)
        {
            if (_config == null) return;
            FoamSheetSettings fs = _config.FoamSheet;
            mpb.SetVector(IdFoamSheetShore, fs.ShoreVector);
            mpb.SetVector(IdFoamSheetCaps, fs.CapsVector);
            mpb.SetVector(IdFoamSheetStorm, fs.StormVector);
            mpb.SetVector(IdFoamSheetConv, fs.ConvVector);
            mpb.SetVector(IdFoamSheetWash, fs.WashVector);
            mpb.SetFloat(IdFoamSheetAgeTear, Mathf.Clamp01(fs.AgeTear));
            mpb.SetVector(IdFoamSheetEdge, fs.EdgeVector);
            mpb.SetVector(IdFoamSheetDither, fs.DitherVector);
        }

        /// <summary>
        /// (W4-4b) The floor in the shallows: its switch and its bend, from <see cref="GameConfig.ShallowsFloor"/>
        /// and <see cref="GameConfig.ShallowsFloorRefraction"/>, re-read every push as the salience knobs are,
        /// so turning it on in Play reaches the sea within one refresh. Unlike them it ALWAYS writes: with no
        /// config wired it writes the code's defaults, the switch OFF, so no block keeps a stale "on". The
        /// displaced chunks copy this block, so one push covers both passes. Visual only (rule 5).
        /// </summary>
        private void PushShallowsFloor(MaterialPropertyBlock mpb)
        {
            bool on = _config != null ? _config.ShallowsFloor : GameConfig.DefaultShallowsFloor;
            float bend = _config != null ? _config.ShallowsFloorRefraction : GameConfig.DefaultShallowsFloorRefraction;
            mpb.SetFloat(IdShallowsFloor, on ? 1f : 0f);
            mpb.SetFloat(IdShallowsFloorRefraction, bend);
            // The weed under the water is read through less of the column than the floor (the sea's
            // UnderWaterPropTransmission); with no config wired, the code's default.
            float clarity = _config != null ? _config.UnderWaterWeedClarity : GameConfig.DefaultUnderWaterWeedClarity;
            mpb.SetFloat(IdUnderWaterClarity, GameConfig.ClampUnderWaterWeedClarity(clarity));
        }

        /// <summary>
        /// (ADR 0027 #7, gains 2) The slow tick's water type: the region's type and each plume's, each with its
        /// silt averaged over its own window from the rain the Core seams report (<see cref="WaterType.SiltAt"/>),
        /// folded into the values <see cref="PushWaterType"/> hands the shader. The rain is the rings' own law
        /// with the rings' own dials, so the silt remembers the rain the rings drew. With no environment (edit
        /// mode) every type reads dry. Pure in (worldSeed, gameTime): a jump reads what playing to it would,
        /// and nothing is saved (rule 5). A surface with no type and no plume does no work.
        /// </summary>
        private void SampleWaterType(double now, IEnvironmentService env)
        {
            bool typed = _waterType != null;
            if (!typed && (_waterPlumes == null || _waterPlumes.Length == 0))
            {
                if (_waterTypeLive) ClearWaterType();
                return;
            }

            _waterRain.Bind(env as IVisibilitySource, env as IWaveWindSource, _rainBaselineIntensity,
                _rainSeaStateWeight, _rainVisOnset, _rainVisFull, _rainSeaOnset);
            IWorldTimeSignal rain = _waterRain.IsBound ? _waterRain : null;
            double secondsPerDay = GameServices.SecondsPerDay;

            if (typed)
            {
                WaterTypeValues region = _waterType.Water;
                WaterType.Uniforms(region, WaterType.SiltAt(region, rain, now, secondsPerDay),
                    out _waterTypeSigma, out _waterTypeBody);
            }
            else
            {
                _waterTypeSigma = Vector4.zero;
                _waterTypeBody = Vector4.zero;
            }

            int n = 0;
            if (_waterPlumes != null)
            {
                for (int i = 0; i < _waterPlumes.Length && n < WaterType.MaxPlumes; i++)
                {
                    WaterPlumeDef plume = _waterPlumes[i];
                    if (plume == null || plume.Type == null) continue;
                    WaterTypeValues mouth = plume.Type.Water;
                    WaterType.Uniforms(mouth, WaterType.SiltAt(mouth, rain, now, secondsPerDay),
                        out _plumeSigma[n], out _plumeBody[n]);
                    _plumeShape[n] = plume.Shape;
                    n++;
                }
            }
            for (int i = n; i < WaterType.MaxPlumes; i++)
            {
                _plumeShape[i] = Vector4.zero;
                _plumeSigma[i] = Vector4.zero;
                _plumeBody[i] = Vector4.zero;
            }
            _plumeCount = n;

            if (!typed && n == 0)
            {
                if (_waterTypeLive) ClearWaterType();
                return;
            }
            Bounds bounds = _renderer.bounds;
            _waterTypeRect = new Vector4(bounds.min.x, bounds.min.y, bounds.max.x, bounds.max.y);
            _waterTypeLive = true;
        }

        /// <summary>Today's water: every type value back to 0, so the next push writes zeros once.</summary>
        private void ClearWaterType()
        {
            _waterTypeSigma = Vector4.zero;
            _waterTypeBody = Vector4.zero;
            for (int i = 0; i < WaterType.MaxPlumes; i++)
            {
                _plumeShape[i] = Vector4.zero;
                _plumeSigma[i] = Vector4.zero;
                _plumeBody[i] = Vector4.zero;
            }
            _plumeCount = 0;
            _waterTypeLive = false;
        }

        /// <summary>
        /// (ADR 0027 #7, gains 2) Hand the water type to the shader: the region's sigma and body, the surface's
        /// rect and seam, and the plumes. A surface that has never had a type never writes these globals, so
        /// the shader reads 0 and draws today's sea exactly; one that loses its type writes zeros once. The
        /// arrays are the same three every frame (no allocation, rule 7), and the displaced chunks copy this
        /// block, so one push covers both passes. Visual only (rule 5).
        /// </summary>
        private void PushWaterType(MaterialPropertyBlock mpb)
        {
            if (!_waterTypeLive && !_waterTypePushed) return;
            mpb.SetVector(IdWaterTypeSigma, _waterTypeSigma);
            mpb.SetVector(IdWaterTypeBody, _waterTypeBody);
            mpb.SetVector(IdWaterTypeRect, _waterTypeRect);
            mpb.SetFloat(IdWaterTypeSeam, _waterTypeSeamMeters);
            mpb.SetVectorArray(IdWaterPlumeShape, _plumeShape);
            mpb.SetVectorArray(IdWaterPlumeSigma, _plumeSigma);
            mpb.SetVectorArray(IdWaterPlumeBody, _plumeBody);
            mpb.SetFloat(IdWaterPlumeCount, _plumeCount);
            _waterTypePushed = _waterTypeLive;
        }

        // ==== Weather-driven palette (ADR 0017) ===========================================================

        /// <summary>
        /// (ADR 0017) Enable the weather-driven mood and assign the four anchor preset materials in one call —
        /// the builder uses this so a "Build St Peters Scene" re-run gives weather-driven water immediately.
        /// Takes Unity-generic <see cref="Material"/> args (the preset moods), keeping Art decoupled from World
        /// (rule 4). The anchors must use the <c>HiddenHarbours/Water</c> shader (the shared mood key set); a
        /// null anchor falls back to the base (or, for the base, to the renderer's own material) so a partial
        /// wiring still renders. Re-resolves the caches immediately. Visual only; mutates no asset, saves
        /// nothing (rule 5).
        /// </summary>
        public void ConfigureWeatherPalette(bool enabled, Material baseMood, Material calmMood,
                                            Material stormMood, Material fogMood)
        {
            _weatherPaletteEnabled = enabled;
            _baseMoodMaterial = baseMood;
            _calmMoodMaterial = calmMood;
            _stormMoodMaterial = stormMood;
            _fogMoodMaterial = fogMood;
            _anchorsResolved = false;
            _weatherInitialized = false;
            ResolveWeatherAnchorsIfNeeded();
        }

        /// <summary>
        /// Resolve the weather-palette caches once: the {Base,Calm,Storm,Fog} anchor material array, the cached
        /// <see cref="Shader.PropertyToID"/> for every mood key (no per-tick string lookups — rule 7), and the
        /// preallocated scratch weight buffers (no per-tick alloc — rule 7). A no-op once resolved or when the
        /// mode is disabled. The base anchor falls back to the renderer's own shared material (the LIVE
        /// Water.mat) when no explicit base preset is wired — see <see cref="ResolveBaseAnchor"/> — so the
        /// blend's calm/base term IS the live material and the owner's Water.mat tuning always flows through the
        /// calm sea (strength 0 = exactly Water.mat).
        /// </summary>
        private void ResolveWeatherAnchorsIfNeeded()
        {
            if (_anchorsResolved) return;
            if (!_weatherPaletteEnabled) return;

            if (_moodFloatIds == null || _moodFloatIds.Length != MoodFloatNames.Length)
            {
                _moodFloatIds = new int[MoodFloatNames.Length];
                for (int i = 0; i < MoodFloatNames.Length; i++)
                    _moodFloatIds[i] = Shader.PropertyToID(MoodFloatNames[i]);
            }
            if (_moodColorIds == null || _moodColorIds.Length != MoodColorNames.Length)
            {
                _moodColorIds = new int[MoodColorNames.Length];
                for (int i = 0; i < MoodColorNames.Length; i++)
                    _moodColorIds[i] = Shader.PropertyToID(MoodColorNames[i]);
            }

            if (_anchorMaterials == null || _anchorMaterials.Length != WeatherWaterPalette.AnchorCount)
                _anchorMaterials = new Material[WeatherWaterPalette.AnchorCount];
            Material baseMat = ResolveBaseAnchor(_baseMoodMaterial,
                                                 _renderer != null ? _renderer.sharedMaterial : null);
            _anchorMaterials[(int)WeatherWaterPalette.Anchor.Base]  = baseMat;
            _anchorMaterials[(int)WeatherWaterPalette.Anchor.Calm]  = _calmMoodMaterial  != null ? _calmMoodMaterial  : baseMat;
            _anchorMaterials[(int)WeatherWaterPalette.Anchor.Storm] = _stormMoodMaterial != null ? _stormMoodMaterial : baseMat;
            _anchorMaterials[(int)WeatherWaterPalette.Anchor.Fog]   = _fogMoodMaterial   != null ? _fogMoodMaterial   : baseMat;

            if (_weatherTargetWeights == null)
                _weatherTargetWeights = new float[WeatherWaterPalette.AnchorCount];
            if (_weatherSmoothedWeights == null)
                _weatherSmoothedWeights = new float[WeatherWaterPalette.AnchorCount];
            // A THIRD buffer, because the target weights are now sampled on a slower tick than the blend
            // runs on: the old code borrowed the target array as strength scratch, which was safe only while
            // the two happened on the same tick. Borrowing it now would corrupt the target the per-frame
            // ease is chasing.
            if (_weatherBlendWeights == null)
                _weatherBlendWeights = new float[WeatherWaterPalette.AnchorCount];

            _anchorsResolved = true;
            // Snapshot the anchors' values immediately, so the cache the per-frame blend reads is never
            // empty just because a resolve happened between two sample ticks (ConfigureWeatherPalette
            // re-resolves mid-play). The sample tick refreshes it thereafter.
            RefreshAnchorValueCache();
        }

        /// <summary>
        /// (ADR 0017) Resolve the BASE/calm anchor for the weather blend: the explicit
        /// <paramref name="explicitBase"/> preset if one is assigned, otherwise the renderer's own
        /// <paramref name="sharedMaterial"/> — the LIVE <c>Water.mat</c>. Leaving the base unwired (the St
        /// Peters default) is deliberate: the calm/base term of the blend then IS the live material, so the
        /// owner's hand-tuning of <c>Water.mat</c> always flows through the calm sea and weather-off / strength-0
        /// is byte-identical to <c>Water.mat</c>. Assigning an explicit base instead PINS the calm look to a
        /// fixed preset COPY that no longer tracks <c>Water.mat</c> edits. Pure (no scene state); the same
        /// decision is unit-tested headless. Returns null only if BOTH are null (a partial wiring with no
        /// material at all — the blend then no-ops for the base term, the surface reads its own material).
        /// </summary>
        public static Material ResolveBaseAnchor(Material explicitBase, Material sharedMaterial)
        {
            return explicitBase != null ? explicitBase : sharedMaterial;
        }

        /// <summary>
        /// (ADR 0017) Blend the MOOD/COLOUR shader props from the anchor presets by the eased, weather-driven
        /// weights and OVERRIDE them on the supplied MPB — alongside (never replacing) the physics props the
        /// caller already set. Disabled / unresolved → a no-op (the surface reads its authored material). The
        /// weights come from the deterministic <paramref name="s"/> via <see cref="WeatherWaterPalette"/>; they
        /// are eased (presentation only) so the mood never pops. The master strength lerps the whole blend back
        /// toward the BASE anchor, so strength 0 = the base preset = today's static look. No per-tick alloc:
        /// the weight buffers + property ids are cached; per key we do one weighted sum across ≤4 materials.
        /// Visual only: every value goes onto the MPB (the Water.mat asset is never written), saves nothing
        /// (rule 5). Does NOT touch _Chop/_Roughness/_Flow/_FlowDir/_WindDir/_WaterLevel/_HeightTex/_Height*.
        /// </summary>
        private void ApplyWeatherPalette(MaterialPropertyBlock mpb)
        {
            if (!_weatherPaletteEnabled) return;
            if (!_anchorsResolved || _anchorMaterials == null) return;
            if (_weatherSmoothedWeights == null || _weatherBlendWeights == null) return;

            // Master strength: lerp the whole blend back toward the BASE anchor (strength 0 = base only =
            // today's look). Applied to a SEPARATE scratch buffer so the smoothed (eased) state stays
            // unscaled for the next frame — the sampled targets are no longer free to borrow as scratch,
            // because they now outlive the push that produced them.
            for (int i = 0; i < _weatherSmoothedWeights.Length; i++)
                _weatherBlendWeights[i] = _weatherSmoothedWeights[i];
            WeatherWaterPalette.ApplyStrengthInPlace(_weatherBlendWeights, _weatherPaletteStrength);

            BlendMoodProps(_weatherBlendWeights, mpb);
        }

        /// <summary>
        /// An optional type-selected review arm, after the mood blend. The same eased fog weight takes
        /// its strength to zero. An unselected type writes nothing; removing a selection restores the
        /// previous four values once. The displaced chunks copy this renderer block each frame.
        /// </summary>
        private void PushCrestGlow(MaterialPropertyBlock mpb, float nonFog)
        {
            CrestGlowDef glow = _waterType != null ? _waterType.CrestGlow : null;
            if (glow != null)
            {
                if (!_crestGlowOverride)
                {
                    Material material = _renderer.sharedMaterial;
                    _crestGlowBeforeOverride = new Vector4(
                        mpb.HasFloat(IdCrestGlowStrength) ? mpb.GetFloat(IdCrestGlowStrength) : material.GetFloat(IdCrestGlowStrength),
                        mpb.HasFloat(IdCrestGlowTop) ? mpb.GetFloat(IdCrestGlowTop) : material.GetFloat(IdCrestGlowTop),
                        mpb.HasFloat(IdCrestGlowThickness) ? mpb.GetFloat(IdCrestGlowThickness) : material.GetFloat(IdCrestGlowThickness),
                        mpb.HasFloat(IdCrestGlowBands) ? mpb.GetFloat(IdCrestGlowBands) : material.GetFloat(IdCrestGlowBands));
                    _crestGlowOverride = true;
                }
                mpb.SetFloat(IdCrestGlowStrength, glow.Strength * Mathf.Clamp01(nonFog));
                mpb.SetFloat(IdCrestGlowTop, glow.Onset);
                mpb.SetFloat(IdCrestGlowThickness, glow.ThicknessMeters);
                mpb.SetFloat(IdCrestGlowBands, glow.Bands);
            }
            else if (_crestGlowOverride)
            {
                mpb.SetFloat(IdCrestGlowStrength, _crestGlowBeforeOverride.x);
                mpb.SetFloat(IdCrestGlowTop, _crestGlowBeforeOverride.y);
                mpb.SetFloat(IdCrestGlowThickness, _crestGlowBeforeOverride.z);
                mpb.SetFloat(IdCrestGlowBands, _crestGlowBeforeOverride.w);
                _crestGlowOverride = false;
            }
        }

        /// <summary>Snapshot every anchor material's mood values on the sample tick, so the per-frame
        /// blend reads cached values without native material reads or allocations.</summary>
        private void RefreshAnchorValueCache()
        {
            int anchors = _anchorMaterials.Length;
            int floatKeys = _moodFloatIds.Length;
            int colorKeys = _moodColorIds.Length;

            if (_anchorFloatValues == null || _anchorFloatValues.Length != anchors * floatKeys)
            {
                _anchorFloatValues = new float[anchors * floatKeys];
                _anchorFloatHas = new bool[anchors * floatKeys];
            }
            if (_anchorColorValues == null || _anchorColorValues.Length != anchors * colorKeys)
            {
                _anchorColorValues = new Color[anchors * colorKeys];
                _anchorColorHas = new bool[anchors * colorKeys];
            }

            for (int a = 0; a < anchors; a++)
            {
                Material m = _anchorMaterials[a];
                int fBase = a * floatKeys;
                for (int k = 0; k < floatKeys; k++)
                {
                    bool has = m != null && m.HasProperty(_moodFloatIds[k]);
                    _anchorFloatHas[fBase + k] = has;
                    _anchorFloatValues[fBase + k] = has ? m.GetFloat(_moodFloatIds[k]) : 0f;
                }
                int cBase = a * colorKeys;
                for (int k = 0; k < colorKeys; k++)
                {
                    bool has = m != null && m.HasProperty(_moodColorIds[k]);
                    _anchorColorHas[cBase + k] = has;
                    _anchorColorValues[cBase + k] = has ? m.GetColor(_moodColorIds[k]) : default;
                }
            }
        }

        /// <summary>
        /// Override every mood FLOAT + COLOUR key on the MPB with the weighted blend of the anchor materials'
        /// values for that key, read from the sample-tick snapshot (<see cref="RefreshAnchorValueCache"/>).
        /// The blend uses the SHARED keys the presets actually carry; a missing key on an anchor contributes
        /// nothing (its weight is redistributed implicitly by skipping it) — the original semantics, now over
        /// cached arrays so this can run EVERY FRAME. Allocation-free.
        /// </summary>
        private void BlendMoodProps(float[] weights, MaterialPropertyBlock mpb)
        {
            if (_anchorFloatValues == null || _anchorColorValues == null) return;
            int anchors = _anchorMaterials.Length;

            // ---- floats ----
            int floatKeys = _moodFloatIds.Length;
            for (int k = 0; k < floatKeys; k++)
            {
                float sum = 0f, wsum = 0f;
                for (int a = 0; a < anchors; a++)
                {
                    float w = weights[a];
                    if (w <= 0f) continue;
                    int idx = a * floatKeys + k;
                    if (!_anchorFloatHas[idx]) continue;
                    sum += _anchorFloatValues[idx] * w;
                    wsum += w;
                }
                if (wsum > 1e-6f) mpb.SetFloat(_moodFloatIds[k], sum / wsum);
            }

            // ---- colours ----
            int colorKeys = _moodColorIds.Length;
            for (int k = 0; k < colorKeys; k++)
            {
                Color sum = new Color(0f, 0f, 0f, 0f);
                float wsum = 0f;
                for (int a = 0; a < anchors; a++)
                {
                    float w = weights[a];
                    if (w <= 0f) continue;
                    int idx = a * colorKeys + k;
                    if (!_anchorColorHas[idx]) continue;
                    sum += _anchorColorValues[idx] * w;
                    wsum += w;
                }
                if (wsum > 1e-6f) mpb.SetColor(_moodColorIds[k], sum / wsum);
            }
        }

        /// <summary>
        /// The world-space rectangle the height map covers — the SAME rect the shader receives as
        /// <c>_HeightWorldMin</c> / <c>_HeightWorldSize</c>. Exposed read-only so the ADR 0027 #7
        /// seabed bake can be authored over exactly that frame (a bottom baked over a different
        /// rect would slide against the coast whose depth decides how much of it shows).
        /// </summary>
        public Rect HeightWorldRect =>
            new Rect(_heightWorldCenter - _heightWorldSize * 0.5f, _heightWorldSize);

        /// <summary>
        /// (ADR 0014) Point this surface at a hand-painted height map: set the painted texture + its world
        /// rect (centre/size) + elevation range, select the painted depth source, and (in edit mode) re-feed
        /// the shader immediately so the Scene view updates. Takes Unity-generic args (a
        /// <see cref="Texture2D"/> + scalars), NOT a World type, so Art stays decoupled from World (rule 4);
        /// the St Peters builder / Terrain Paint Tool copy these from the <c>PaintedHeightMap</c> asset.
        /// </summary>
        public void ConfigurePaintedHeightMap(Texture2D heightTex, Vector2 worldCenter, Vector2 worldSize,
                                              float minElevation, float maxElevation)
        {
            _paintedHeightTex = heightTex;
            _heightWorldCenter = worldCenter;
            _heightWorldSize = worldSize;
            _heightMin = minElevation;
            _heightMax = maxElevation;
            _depthSource = DepthSource.PaintedHeightMap;
            _bakeHeightMap = true;
            if (_renderer == null) _renderer = GetComponent<Renderer>();
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            BakeHeightMapIfNeeded();   // feed it now so the (ExecuteAlways) Scene view shows the painted coast
        }

        // ---- the height-map bake (depth source) -----------------------------------------------------------

        /// <summary>
        /// The <see cref="ITidalTerrain"/> the CURRENT height bake sampled, or null when the sea is drawing
        /// the distance-to-land fallback, a painted map, or nothing at all.
        ///
        /// <para>This is the difference between "the water renders" and "the water renders THIS REGION'S
        /// BOTTOM", and until now nothing could tell them apart from outside: both paths enable the same
        /// shader keyword and hand over the same-shaped texture, so a sea baked from a terrain that was not
        /// registered yet looks like a working sea with a suspiciously flat seabed. Read by the guard tests
        /// so they assert the FACT rather than infer it from pixels.</para>
        /// </summary>
        public ITidalTerrain BakedTerrain => _bakedTerrain;

        /// <summary>
        /// Read back the seabed elevation (m above datum) THE SHADER WILL SEE at a world position —
        /// the baked bytes decoded through the same <c>_heightMin</c>/<c>_heightMax</c> mapping that
        /// wrote them. False when there is no bake to read.
        ///
        /// <para>Nearest-texel, not bilinear: this answers "what is in the texture", and a filtered read
        /// would hide precisely the defect it exists to catch — a constant field interpolates to the same
        /// constant and looks perfectly healthy. Quantisation is real and visible in the result
        /// (<c>span/255</c> ≈ 4.7 cm over Nine Mile Creek's −6…6 m range), so compare with a tolerance
        /// wider than one step.</para>
        ///
        /// <para>SCOPE: the BAKED texture only. The painted path (ADR 0014) hands the shader an asset
        /// texture whose bytes the sim's own <c>PaintedTidalTerrain</c> decodes and
        /// <c>PaintedHeightMapDecodeTests</c> already pins; there is nothing here that would not be a
        /// second, drifting copy of that.</para>
        /// </summary>
        public bool TryReadBakedElevation(Vector2 worldPos, out float elevationMeters)
        {
            elevationMeters = 0f;
            if (_heightTex == null) return false;

            Vector2 min = _heightWorldCenter - _heightWorldSize * 0.5f;
            Vector2 size = new Vector2(Mathf.Max(_heightWorldSize.x, 1e-3f),
                                       Mathf.Max(_heightWorldSize.y, 1e-3f));
            int res = _heightTex.width;
            // Clamp, matching the texture's own TextureWrapMode.Clamp: an off-rect read is the edge
            // depth on the GPU, and must be the edge depth here or the two disagree at the margins.
            int x = Mathf.Clamp(Mathf.FloorToInt((worldPos.x - min.x) / size.x * res), 0, res - 1);
            int y = Mathf.Clamp(Mathf.FloorToInt((worldPos.y - min.y) / size.y * res), 0, res - 1);

            // ⚠ The element type must follow the FORMAT. Reading R16 as bytes returns half a code —
            // a readback that silently disagrees with the shader is worse than none, because every
            // guard built on it would go green on a lie.
            int codes = SeabedBakeMath.CodeCountFor(_heightTex.format);
            int r = _heightTex.format == TextureFormat.R16
                ? _heightTex.GetRawTextureData<ushort>()[y * res + x]
                : _heightTex.GetRawTextureData<byte>()[y * res + x];
            elevationMeters = SeabedBakeMath.DecodeCode(r, _heightMin, _heightMax, codes);
            return true;
        }

        /// <summary>
        /// (The ordering fix — see <see cref="GameServices.TidalTerrainChanged"/> for the trap.) A region's
        /// terrain has started or stopped being the registered one; re-bake if that changes what this sea
        /// should be drawing.
        ///
        /// <para><b>A null registration is ignored, deliberately.</b> Travel clears the accessor when the
        /// region we are LEAVING switches its roots off, and only then does the arriving region register —
        /// so every hop passes through null. Re-baking there would spend a full grid of
        /// <c>ElevationAt</c> samples producing the fallback, one frame before throwing it away for the
        /// real thing. The last good bake is the better answer for that instant, and the surface's own
        /// <c>OnDisable</c> is what actually retires it.</para>
        ///
        /// <para>The painted and distance-to-land sources never read the accessor, so they never re-bake;
        /// and a terrain we have ALREADY baked re-bakes nothing. Net cost in the ordering that was already
        /// correct: zero extra bakes.</para>
        /// </summary>
        private void OnTidalTerrainChanged()
        {
            if (!_bakeHeightMap) return;
            if (_depthSource == DepthSource.PaintedHeightMap || _depthSource == DepthSource.DistanceToLand)
                return;

            var terrain = GameServices.TidalTerrain;
            if (terrain == null) return;                          // the teardown half of a hop — see above
            if (ReferenceEquals(terrain, _bakedTerrain)) return;   // already drawing this one

            BakeHeightMapIfNeeded();
        }

        private void BakeHeightMapIfNeeded()
        {
            if (!_bakeHeightMap) return;

            // (ADR 0014) PAINTED path: feed the hand-painted texture STRAIGHT to the shader — no re-bake. The
            // same texture the sim's PaintedTidalTerrain decodes, so render == sim by construction. Chosen
            // explicitly (PaintedHeightMap) or auto-detected (Auto with a painted texture assigned). The
            // world rect / elevation-range fields above describe the painted map's frame (the builder + the
            // paint tool copy them from the PaintedHeightMap asset).
            bool usePainted = _paintedHeightTex != null &&
                              (_depthSource == DepthSource.PaintedHeightMap ||
                               (_depthSource == DepthSource.Auto && GameServices.TidalTerrain == null));
            if (usePainted)
            {
                _bakedTerrain = null;   // the painted bytes are the source, not an ITidalTerrain
                FeedPaintedHeightTexture();
                return;
            }
            if (_depthSource == DepthSource.PaintedHeightMap)
                return;   // painted source chosen but no texture wired — leave the uniform-deep fallback

            // Pick the source. Auto prefers gameplay-true tidal terrain; falls back to the distance-to-land
            // estimate so a scene with no height map still shallows up at the coast.
            var terrain = GameServices.TidalTerrain;
            bool useTerrain = _depthSource switch
            {
                DepthSource.TidalTerrain   => terrain != null,
                DepthSource.DistanceToLand => false,
                _                          => terrain != null,   // Auto
            };
            bool useDistance = !useTerrain &&
                               (_depthSource == DepthSource.Auto || _depthSource == DepthSource.DistanceToLand);

            int res = Mathf.Clamp(_heightResolution, 16, 256);
            TextureFormat format = HeightFormat();
            if (_heightTex == null || _heightTex.width != res || _heightTex.format != format)
            {
                // (WS-2) Reallocating (e.g. dragging _heightResolution in edit mode) must DESTROY the prior
                // bake texture — otherwise it leaks (a new Texture2D each resolution change, unreachable).
                DestroyBakedHeightTexture();
                _heightTex = new Texture2D(res, res, format, false, true)
                {
                    name = "WaterSurface.HeightBake",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                };
            }

            float[] elevation;   // metres above datum, one per cell (row-major, y outer)
            if (useTerrain)
                elevation = BakeTerrainElevation(terrain, res);
            else if (useDistance)
                elevation = BakeDistanceToLandElevation(res);
            else
                return;   // no source resolvable — leave the shader on its uniform-deep fallback

            // ⚠ Recorded HERE, not at the top: only a bake that actually ran is a bake. A fallback bake
            // records null, which is what lets a terrain registering a moment later be seen as new and
            // re-do the work (OnTidalTerrainChanged) instead of being mistaken for the one we drew.
            _bakedTerrain = useTerrain ? terrain : null;

            Vector2 min = _heightWorldCenter - _heightWorldSize * 0.5f;
            WriteElevationTexture(elevation, res);

            _renderer.GetPropertyBlock(_mpb);
            _mpb.SetTexture(IdHeightTex, _heightTex);
            _mpb.SetFloat(IdHeightMin, _heightMin);
            _mpb.SetFloat(IdHeightMax, _heightMax);
            _mpb.SetVector(IdHWorldMin, new Vector4(min.x, min.y, 0f, 0f));
            _mpb.SetVector(IdHWorldSize, new Vector4(_heightWorldSize.x, _heightWorldSize.y, 0f, 0f));
            FeedSeabedTexture(_mpb);
            FeedShoreWaveField(_mpb, elevation, res);
            SeabedGlobals.Publish(_heightTex, min, _heightWorldSize, _heightMin, _heightMax, ShoreSampleStep());
            // The sea's reach (cut-off pools stay still) floods REAL heights only: a distance-to-land
            // stand-in has no sills, so it leaves the older look in place.
            if (useTerrain) SeaReachGlobals.PublishElevations(this, elevation, res, res, min, _heightWorldSize);
            else SeaReachGlobals.Release(this);
            _renderer.SetPropertyBlock(_mpb);

            // Enable the shader's height-map branch so the depth read uses the bake.
            EnableHeightTexKeyword();
        }

        /// <summary>
        /// (ADR 0014) Feed the hand-painted height texture straight into the shader's <c>_HeightTex</c> +
        /// its world rect / elevation range — no re-bake. The render then samples the EXACT bytes the sim's
        /// <see cref="ITidalTerrain"/> (PaintedTidalTerrain) decoded, so the visible depth and the gameplay
        /// depth cannot diverge. The texture is wrapped Clamp so off-rect reads the edge depth (matching the
        /// CPU sampler's clamp).
        /// </summary>
        private void FeedPaintedHeightTexture()
        {
            Vector2 min = _heightWorldCenter - _heightWorldSize * 0.5f;
            _renderer.GetPropertyBlock(_mpb);
            _mpb.SetTexture(IdHeightTex, _paintedHeightTex);
            _mpb.SetFloat(IdHeightMin, _heightMin);
            _mpb.SetFloat(IdHeightMax, _heightMax);
            _mpb.SetVector(IdHWorldMin, new Vector4(min.x, min.y, 0f, 0f));
            _mpb.SetVector(IdHWorldSize, new Vector4(_heightWorldSize.x, _heightWorldSize.y, 0f, 0f));
            FeedSeabedTexture(_mpb);
            FeedShoreWaveField(_mpb, null, 0);
            SeabedGlobals.Publish(_paintedHeightTex, min, _heightWorldSize, _heightMin, _heightMax, ShoreSampleStep());
            // The sea's reach (cut-off pools stay still): flooded once from this same seabed (cached by
            // texture, rect and settings, so a re-feed of the same bed costs nothing).
            SeaReachGlobals.PublishPainted(this, _paintedHeightTex, min, _heightWorldSize, _heightMin, _heightMax);
            _renderer.SetPropertyBlock(_mpb);

            EnableHeightTexKeyword();
        }

        /// <summary>
        /// Build this sea's shore-wave field (<see cref="ShoreWaveField"/>) from the seabed just fed and
        /// bind it, over the same world rect as <c>_HeightTex</c>. Runs only with a height feed (enable, a
        /// terrain arriving, an edit-mode inspector change), never per frame; nothing is saved. With
        /// <paramref name="baked"/> null it reads the painted height texture (readable by contract, the
        /// same bytes the sim decodes). If no source can be read the gate stays 0 and the waves draw
        /// straight, exactly as before.
        /// </summary>
        private void FeedShoreWaveField(MaterialPropertyBlock mpb, float[] baked, int bakedRes)
        {
            int res = Mathf.Clamp(_shoreWaveResolution, 32, 512);
            float[] elevation = ShoreWaveElevation(res, baked, bakedRes);
            if (elevation == null)
            {
                mpb.SetFloat(IdShoreWaveOn, 0f);
                return;
            }
            float[] field = ShoreWaveField.Build(elevation, res, res, _heightWorldSize.x / res,
                _heightWorldSize.y / res, _shoreWaveReferenceLevel, _shoreWaveMaxDistance,
                Mathf.Clamp(_shoreWaveSmoothing, 0, 8));

            if (_shoreWaveTex == null || _shoreWaveTex.width != res)
            {
                DestroyShoreWaveTexture();
                _shoreWaveTex = new Texture2D(res, res, TextureFormat.RGBAHalf, false, true)
                {
                    name = "WaterSurface.ShoreWaveField",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                    hideFlags = HideFlags.DontSave,
                };
            }
            var halves = new ushort[field.Length];
            for (int i = 0; i < field.Length; i++) halves[i] = Mathf.FloatToHalf(field[i]);
            _shoreWaveTex.SetPixelData(halves, 0);
            _shoreWaveTex.Apply(false, false);
            mpb.SetTexture(IdShoreWaveTex, _shoreWaveTex);
            mpb.SetFloat(IdShoreWaveOn, 1f);
        }

        // The seabed elevations (m) at the shore-wave field's cell centres: the painted texture through
        // its own bilinear read, or the baked grid by the same bilinear rule the GPU applies to it.
        private float[] ShoreWaveElevation(int res, float[] baked, int bakedRes)
        {
            bool painted = baked == null;
            if (painted && (_paintedHeightTex == null || !_paintedHeightTex.isReadable)) return null;
            if (!painted && (bakedRes < 1 || baked.Length != bakedRes * bakedRes)) return null;
            var elevation = new float[res * res];
            for (int y = 0; y < res; y++)
            for (int x = 0; x < res; x++)
            {
                float u = (x + 0.5f) / res, v = (y + 0.5f) / res;
                float e;
                if (painted)
                {
                    e = Mathf.Lerp(_heightMin, _heightMax, _paintedHeightTex.GetPixelBilinear(u, v).r);
                }
                else
                {
                    float gx = Mathf.Clamp(u * bakedRes - 0.5f, 0f, bakedRes - 1f);
                    float gy = Mathf.Clamp(v * bakedRes - 0.5f, 0f, bakedRes - 1f);
                    int x0 = Mathf.Min((int)gx, bakedRes - 1), y0 = Mathf.Min((int)gy, bakedRes - 1);
                    int x1 = Mathf.Min(x0 + 1, bakedRes - 1), y1 = Mathf.Min(y0 + 1, bakedRes - 1);
                    float fx = gx - x0, fy = gy - y0;
                    float bottom = Mathf.Lerp(baked[y0 * bakedRes + x0], baked[y0 * bakedRes + x1], fx);
                    float top = Mathf.Lerp(baked[y1 * bakedRes + x0], baked[y1 * bakedRes + x1], fx);
                    e = Mathf.Lerp(bottom, top, fy);
                }
                elevation[y * res + x] = e;
            }
            return elevation;
        }

        /// <summary>
        /// (ADR 0027 #7 activation) Push THIS region's baked seabed into <c>_SeabedTex</c>, over the same
        /// world rect the height map just published — so the bottom is registered to the elevation that
        /// decides how deep it is, with no second rect to keep in step.
        ///
        /// <para>⚠️ <b>Why the texture is per-SURFACE and not on the material.</b> <c>Water.mat</c> is
        /// SHARED by every region. A bake belongs to ONE region's world rect, so assigning it on the
        /// material would stretch the cove's bottom across St Peters' coast the moment both are loaded.
        /// The rect is already per-surface (an MPB push); the bottom has to travel with it.</para>
        ///
        /// <para>⚠️ <b>And why a CLEAR fallback, not "leave it unbound".</b> The <c>_USE_SEABEDTEX</c>
        /// keyword is a MATERIAL flag, so turning it on for the region that HAS a bake turns the shader
        /// block on for every region sharing the material. A surface with no bake would then sample the
        /// material's default <c>"black"</c> texture — which is opaque black, alpha 1 — and composite a
        /// BLACK BOTTOM across its whole shallows. Pushing an explicit transparent 1x1 makes "no bake"
        /// mean coverage 0, which composites nothing. Same lesson, same shape, as the interior guard's
        /// black 1x1 and the reflection target's clear one.</para>
        /// </summary>
        private void FeedSeabedTexture(MaterialPropertyBlock mpb)
        {
            mpb.SetTexture(IdSeabedTex, _seabedTexture != null ? _seabedTexture : ClearSeabedFallback());
            // (W4-4) The ground's floor rides every bottom feed, so it reaches the block (and the
            // displaced chunks, which copy it) wherever _SeabedTex does.
            FeedGroundFloor(mpb);
        }

        /// <summary>
        /// (W4-4) Bind the ground this sea is drawn over to its floor: the live
        /// <see cref="TerrainSplatSurface"/> holding the SAME height texture this block feeds the shader,
        /// over the same world rectangle and elevation range, writes its look onto this block through its
        /// own writer (<see cref="TerrainSplatSurface.WriteGroundFloor"/>). With no such ground it writes
        /// <c>_DetailLoaded</c> 0, which keeps the floor off. Runs with every bottom feed and whenever a
        /// ground enables, disables or re-pushes (<see cref="TerrainSplatSurface.LiveVersion"/>), never per
        /// frame. The shader's floor (W4-4b) reads it only while <see cref="GameConfig.ShallowsFloor"/> is on.
        /// </summary>
        private void FeedGroundFloor(MaterialPropertyBlock mpb)
        {
            _groundFloorVersion = TerrainSplatSurface.LiveVersion;
            Texture height = mpb.HasTexture(IdHeightTex) ? mpb.GetTexture(IdHeightTex) : null;
            Vector2 min = _heightWorldCenter - _heightWorldSize * 0.5f;
            TerrainSplatSurface ground = TerrainSplatSurface.FindSharing(height, min, _heightWorldSize,
                                                                         _heightMin, _heightMax);
            if (ground != null) ground.WriteGroundFloor(mpb);
            else mpb.SetFloat(IdDetailLoaded, 0f);
        }

        // A transparent 1x1 standing in for "this region has no baked bottom". Created once, shared by
        // every surface, never serialized.
        private static Texture2D s_ClearSeabed;

        private static Texture2D ClearSeabedFallback()
        {
            if (s_ClearSeabed != null) return s_ClearSeabed;
            s_ClearSeabed = new Texture2D(1, 1, TextureFormat.RGBA32, false, false)
            {
                name = "WaterSurface.NoSeabed",
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            s_ClearSeabed.SetPixel(0, 0, Color.clear);
            s_ClearSeabed.Apply(false, true);
            return s_ClearSeabed;
        }

        /// <summary>
        /// (ADR 0027 #7 activation) Point this surface at its region's baked seabed — the builder's
        /// wiring seam, mirroring <see cref="ConfigurePaintedHeightMap"/>. Takes a Unity-generic
        /// <see cref="Texture2D"/> so Art stays decoupled from World (rule 4). Re-feeds immediately so
        /// the Scene view updates without pressing Play.
        /// </summary>
        public void ConfigureSeabedTexture(Texture2D seabed)
        {
            _seabedTexture = seabed;
            if (_renderer == null) _renderer = GetComponent<Renderer>();
            if (_renderer == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            _renderer.GetPropertyBlock(_mpb);
            FeedSeabedTexture(_mpb);
            _renderer.SetPropertyBlock(_mpb);
        }

        /// <summary>The baked seabed this surface will hand the shader, or null when the region has none.
        /// Read by the builder tests, so "the bake reached the surface" is asserted against the component
        /// rather than against the builder call that was supposed to set it.</summary>
        public Texture2D SeabedTexture => _seabedTexture;

        /// <summary>
        /// (WS-1) Ensure the shader's <c>_USE_HEIGHTTEX</c> branch is on. The committed <c>Water.mat</c>
        /// PRE-ENABLES this keyword (it's a <c>multi_compile_local</c> runtime toggle, so the variant is
        /// always compiled and enabling it globally is safe — with the default black <c>_HeightTex</c> it
        /// reads as uniform-deep). We therefore must NOT write to the SHARED, COMMITTED material in EDIT
        /// MODE (that marks the asset dirty → a spurious "save Water.mat?" prompt + a stray diff). At RUNTIME
        /// we still enable it defensively (cheap, no asset to dirty); in edit mode we only enable it if a
        /// material somehow shipped without it, so the headline edit-mode coast preview still renders.
        /// </summary>
        private void EnableHeightTexKeyword()
        {
            var mat = _renderer != null ? _renderer.sharedMaterial : null;
            if (mat == null) return;
            if (Application.isPlaying)
            {
                mat.EnableKeyword("_USE_HEIGHTTEX");
                return;
            }
            // Edit mode: only touch the shared material if the keyword is genuinely missing (don't dirty the
            // committed asset on every bake/feed when it already pre-enables _USE_HEIGHTTEX).
            if (!mat.IsKeywordEnabled("_USE_HEIGHTTEX"))
                mat.EnableKeyword("_USE_HEIGHTTEX");
        }

        /// <summary>Bake the gameplay-true seabed: <see cref="ITidalTerrain.ElevationAt"/> per cell.</summary>
        private float[] BakeTerrainElevation(ITidalTerrain terrain, int res)
        {
            Vector2 min = _heightWorldCenter - _heightWorldSize * 0.5f;
            var elev = new float[res * res];
            for (int y = 0; y < res; y++)
            for (int x = 0; x < res; x++)
            {
                float wx = min.x + (x + 0.5f) / res * _heightWorldSize.x;
                float wy = min.y + (y + 0.5f) / res * _heightWorldSize.y;
                elev[y * res + x] = terrain.ElevationAt(new Vector2(wx, wy));
            }
            return elev;
        }

        /// <summary>
        /// Bake the FALLBACK seabed: a smooth shallow→deep gradient from the distance to the nearest land cell.
        /// Land cells are written ABOVE the reference water level (so the shader clips them — land shows through);
        /// water cells get <c>elevation = referenceWaterLevel − DistanceToDepth(distance)</c>, i.e. depth grows
        /// from ~0 at the shoreline to <see cref="_maxDepth"/> past the drop-off.
        /// </summary>
        private float[] BakeDistanceToLandElevation(int res)
        {
            bool[] land = BuildLandMask(res);
            // Per-axis metres/cell so a non-square rect measures true world distance, not cell counts.
            float cellW = _heightWorldSize.x / res;
            float cellH = _heightWorldSize.y / res;
            float[] dist = JumpFloodDistance(land, res, cellW, cellH); // world-metre distance to nearest land

            // Land that pokes above the surface: a fixed margin above the reference level so depth<=0 there and the
            // shader clips it (the painted ground / Rule-Tile land shows through, no false sea on top of the island).
            float landElevation = _referenceWaterLevel + Mathf.Max(0.5f, _maxDepth * 0.25f);

            var elev = new float[res * res];
            for (int i = 0; i < elev.Length; i++)
            {
                if (land[i] || dist[i] < 0f)
                {
                    elev[i] = landElevation;
                    continue;
                }
                float depth = DistanceToDepth(dist[i], _shoreDropoffDistance, _maxDepth, _dropoffCurve);
                elev[i] = _referenceWaterLevel - depth;
            }
            return elev;
        }

        /// <summary>
        /// Rasterize the scene's land geometry into a boolean mask over the bake rect. A cell is land if ANY
        /// source marks it: a painted land tilemap holds a tile there, a land-layer collider overlaps it, or it
        /// lies inside the closed shore fence. Source-agnostic so it works in the painted cove (tilemap) and the
        /// collider-fenced regions (Nine Mile Creek) without per-scene authoring.
        /// </summary>
        private bool[] BuildLandMask(int res)
        {
            var land = new bool[res * res];
            Vector2 min = _heightWorldCenter - _heightWorldSize * 0.5f;

            // Resolve the land sources once (outside the per-cell loop).
            Tilemap[] tilemaps = ResolveLandTilemaps();
            bool hasColliderMask = _landColliderMask.value != 0;
            EdgeCollider2D fence = ResolveShoreFence();
            Vector2[] fencePoly = fence != null ? ClosedPolygonWorld(fence) : null; // null if open/degenerate

            for (int y = 0; y < res; y++)
            for (int x = 0; x < res; x++)
            {
                float wx = min.x + (x + 0.5f) / res * _heightWorldSize.x;
                float wy = min.y + (y + 0.5f) / res * _heightWorldSize.y;
                var world = new Vector2(wx, wy);
                bool isLand = false;

                // (1) painted land tilemap cells
                if (tilemaps != null)
                {
                    for (int t = 0; t < tilemaps.Length && !isLand; t++)
                    {
                        var tm = tilemaps[t];
                        if (tm == null) continue;
                        Vector3Int cell = tm.WorldToCell(new Vector3(wx, wy, 0f));
                        if (tm.HasTile(cell)) isLand = true;
                    }
                }

                // (2) solid land colliders (buildings, island bodies, a filled shore)
                if (!isLand && hasColliderMask && Physics2D.OverlapPoint(world, _landColliderMask) != null)
                    isLand = true;

                // (3) inside the closed shore fence
                if (!isLand && fencePoly != null && PointInPolygon(world, fencePoly))
                    isLand = true;

                land[y * res + x] = isLand;
            }
            return land;
        }

        private Tilemap[] ResolveLandTilemaps()
        {
            if (_landTilemaps != null && _landTilemaps.Length > 0) return _landTilemaps;
            // Auto: every Tilemap in the scene reads as land. Fine when only ground is painted; assign explicitly
            // if water tiles are also painted (else the sea would be mistaken for land).
            var found = FindObjectsByType<Tilemap>();
            return found != null && found.Length > 0 ? found : null;
        }

        private EdgeCollider2D ResolveShoreFence()
        {
            if (_shoreFence != null) return _shoreFence;
            if (_shoreFenceNames == null) return null;
            var all = FindObjectsByType<EdgeCollider2D>();
            if (all == null) return null;
            foreach (string fenceName in _shoreFenceNames)
            {
                if (string.IsNullOrEmpty(fenceName)) continue;
                foreach (var e in all)
                    if (e != null && e.gameObject.name == fenceName) return e;
            }
            return null;
        }

        /// <summary>
        /// The shore fence's points in WORLD space IF the polyline is closed (first == last vertex); otherwise
        /// null. An open fence (Nine Mile Creek's west waterline) cannot be filled by point-in-polygon, so we skip it and
        /// rely on tilemaps/colliders for that scene.
        /// </summary>
        private static Vector2[] ClosedPolygonWorld(EdgeCollider2D edge)
        {
            var pts = edge.points;
            if (pts == null || pts.Length < 4) return null;
            var t = edge.transform;
            // The collider is closed when its first and last points coincide (the builders author it that way:
            // the cove's ShoreEdge ends where it began). Drop the duplicate closing vertex.
            bool closed = (pts[0] - pts[pts.Length - 1]).sqrMagnitude < 1e-4f;
            if (!closed) return null;
            int n = pts.Length - 1;
            if (n < 3) return null;
            var world = new Vector2[n];
            for (int i = 0; i < n; i++)
                world[i] = (Vector2)t.TransformPoint(pts[i] + edge.offset);
            return world;
        }

        private void WriteElevationTexture(float[] elevation, int res)
        {
            // The encode lives in Core (SeabedBakeMath) so the register can reason about the drawn
            // waterline offline — rows 9 + 10 measure the SHIPPED quantization, not a copy of it.
            int codes = SeabedBakeMath.CodeCountFor(_heightTex.format);
            if (_heightTex.format == TextureFormat.R16)
            {
                // ⚠ SetPixelData, not SetPixels32: a Color32 write would round-trip the 16-bit codes
                // through 8 bits and hand back exactly the quantization this format exists to remove.
                var raw = new ushort[res * res];
                for (int i = 0; i < raw.Length; i++)
                    raw[i] = (ushort)SeabedBakeMath.EncodeCode(elevation[i], _heightMin, _heightMax, codes);
                _heightTex.SetPixelData(raw, 0);
            }
            else
            {
                var pixels = new Color32[res * res];
                for (int i = 0; i < pixels.Length; i++)
                {
                    byte r = SeabedBakeMath.Encode(elevation[i], _heightMin, _heightMax);
                    pixels[i] = new Color32(r, r, r, 255);
                }
                _heightTex.SetPixels32(pixels);
            }
            _heightTex.Apply(false, false);
        }

        // ==== PURE distance → depth helpers (testable; no Unity scene needed) =============================

        /// <summary>
        /// Map a world-metre distance-to-nearest-land into a water DEPTH (metres below the surface). At the
        /// shoreline (<paramref name="distance"/> ≤ 0) the depth is ~0 (shallow, foam). It rises smoothly to
        /// <paramref name="maxDepth"/> by <paramref name="dropoffDistance"/> metres offshore and saturates there.
        /// <see cref="DropoffCurve.Linear"/> is an even slope; <see cref="DropoffCurve.Smooth"/> is an
        /// ease-in-out (smoothstep) — a gentle shelf at the shore that eases into deep water. Deterministic and
        /// monotonic non-decreasing in distance.
        /// </summary>
        public static float DistanceToDepth(float distance, float dropoffDistance, float maxDepth, DropoffCurve curve)
        {
            float drop = Mathf.Max(dropoffDistance, 1e-3f);
            float t = Mathf.Clamp01(distance / drop);
            float shaped = curve == DropoffCurve.Smooth ? Smoothstep01(t) : t;
            return Mathf.Max(maxDepth, 0f) * shaped;
        }

        /// <summary>Smoothstep on an already-clamped 0..1 input: 3t² − 2t³ (ease-in-out).</summary>
        public static float Smoothstep01(float t)
        {
            return t * t * (3f - 2f * t);
        }

        /// <summary>Even-odd point-in-polygon (ray cast) over a world-space polygon. Used to fill a closed shore fence.</summary>
        public static bool PointInPolygon(Vector2 p, Vector2[] poly)
        {
            if (poly == null || poly.Length < 3) return false;
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                Vector2 a = poly[i], b = poly[j];
                bool straddles = (a.y > p.y) != (b.y > p.y);
                if (straddles)
                {
                    float xCross = (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x;
                    if (p.x < xCross) inside = !inside;
                }
            }
            return inside;
        }

        /// <summary>
        /// Distance (world metres) from every WATER cell to the nearest LAND cell, via a Jump Flood Algorithm
        /// (O(n log n) over the grid — cheap for a ~96² bake, run once). Land cells return a negative sentinel
        /// (they are not water). If there is NO land at all, every cell returns <see cref="float.MaxValue"/> so
        /// the depth saturates to deep water (no false shoreline). The per-axis metre scale handles non-square
        /// rects so distances are true world metres, not cell counts.
        /// </summary>
        private static float[] JumpFloodDistance(bool[] land, int res, float cellW, float cellH)
        {
            int n = res * res;
            // seed[i] = index of the nearest land cell found so far (-1 = none yet). Land cells seed themselves.
            var seed = new int[n];
            for (int i = 0; i < n; i++) seed[i] = land[i] ? i : -1;

            // JFA passes at step sizes res/2, res/4, ... 1.
            for (int step = res / 2; step >= 1; step >>= 1)
            {
                for (int y = 0; y < res; y++)
                for (int x = 0; x < res; x++)
                {
                    int idx = y * res + x;
                    int best = seed[idx];
                    float bestD = best >= 0 ? SqDistCells(idx, best, res, cellW, cellH) : float.MaxValue;
                    for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int nx = x + dx * step, ny = y + dy * step;
                        if (nx < 0 || nx >= res || ny < 0 || ny >= res) continue;
                        int ncand = seed[ny * res + nx];
                        if (ncand < 0) continue;
                        float d = SqDistCells(idx, ncand, res, cellW, cellH);
                        if (d < bestD) { bestD = d; best = ncand; }
                    }
                    seed[idx] = best;
                }
            }

            var dist = new float[n];
            for (int i = 0; i < n; i++)
            {
                if (land[i]) { dist[i] = -1f; continue; }          // land sentinel
                dist[i] = seed[i] >= 0 ? Mathf.Sqrt(SqDistCells(i, seed[i], res, cellW, cellH)) : float.MaxValue;
            }
            return dist;
        }

        /// <summary>Squared world-metre distance between two grid indices (per-axis cell size).</summary>
        private static float SqDistCells(int a, int b, int res, float cellW, float cellH)
        {
            int ax = a % res, ay = a / res;
            int bx = b % res, by = b / res;
            float dx = (ax - bx) * cellW;
            float dy = (ay - by) * cellH;
            return dx * dx + dy * dy;
        }

        // ==== PURE sim → uniform mappings (testable; no Unity scene needed) ===============================

        /// <summary>
        /// Ease a SMOOTHED flow vector one step toward the live sim vector — the water's MASS. Frame-rate
        /// independent exponential smoothing: <c>smoothed += (target − smoothed)·(1 − exp(−dt/τ))</c>, where
        /// <paramref name="responseTime"/> (τ) is the time constant in seconds. Larger τ = more sluggish
        /// (heavier inertia); τ ≤ 0 returns the target unchanged (instant snap, no momentum).
        ///
        /// <para>This is the heart of the "water has mass" feel: <see cref="WaterSurface"/> keeps the smoothed
        /// current/wind vectors and steps them here each push, deriving ALL pushed uniforms from the result. We
        /// smooth the <b>vector</b> (not heading + magnitude separately) on purpose — when the sim's flow
        /// reverses heading, the smoothed vector travels THROUGH a low-magnitude region as it rotates, so the
        /// surface speed DIPS mid-turn and recovers: "slows, turns, then speeds back up" for free.</para>
        ///
        /// <para>The exponential form is exact under sub-stepping — smoothing once over <c>dt</c> reaches the
        /// same state as N steps of <c>dt/N</c> toward a fixed target (the <c>1 − exp</c> factors compose), so
        /// the look is independent of the refresh rate. Deterministic; presentation only (drives no sim,
        /// saves nothing — rule 5).</para>
        /// </summary>
        public static Vector2 SmoothVectorToward(Vector2 smoothed, Vector2 target, float responseTime, float dt)
        {
            if (responseTime <= 0f || dt < 0f) return target;   // no inertia (snap) / guard a negative dt
            float alpha = 1f - Mathf.Exp(-dt / responseTime);   // 0 (no move) .. 1 (full move) — fps-independent
            return smoothed + (target - smoothed) * alpha;
        }

        /// <summary>
        /// The SCALAR twin of <see cref="SmoothVectorToward"/> — identical form
        /// (<c>smoothed += (target − smoothed)·(1 − exp(−dt/τ))</c>), for the continuously-varying scalars the
        /// per-frame push tier eases: <c>_Chop</c> and <c>_WaterLevel</c>.
        ///
        /// <para><b>The two properties the continuity tests pin.</b> (1) <b>Bounded step</b>: a single call can
        /// move the value by at most <c>|target − smoothed| · (1 − exp(−dt/τ))</c> — at 60 fps and τ = 0.5 s
        /// that is 3.3% of the remaining gap, where the old raw sample-and-hold push moved 100% of it in one
        /// go. That bound IS the absence of the staircase. (2) <b>Bounded lag</b>: against a target ramping at
        /// a constant rate the steady-state trail is exactly <c>rate · τ</c>, which is what lets
        /// <c>_WaterLevel</c> be smoothed without the drawn waterline drifting away from the gameplay one —
        /// at the tide's 3.5 cm/s peak and τ = 0.5 s the trail is 1.75 cm, under one code of the 8-bit
        /// seabed height map.</para>
        ///
        /// <para>τ ≤ 0 returns the target unchanged (instant snap — the pre-fix behaviour, kept reachable so
        /// the easing can be dialled out from the Inspector without a code change). Deterministic; pure;
        /// presentation only (rule 5).</para>
        /// </summary>
        public static float SmoothScalarToward(float smoothed, float target, float responseTime, float dt)
        {
            if (responseTime <= 0f || dt < 0f) return target;   // no easing (snap) / guard a negative dt
            float alpha = 1f - Mathf.Exp(-dt / responseTime);   // 0 (no move) .. 1 (full move) — fps-independent
            return smoothed + (target - smoothed) * alpha;
        }

        /// <summary>
        /// Surface scroll speed from the tidal current. The material's authored <paramref name="baseFlow"/> is
        /// the floor (so slack water still drifts); the live current adds on top, its magnitude normalized
        /// against <paramref name="currentForFullFlow"/> and scaled by <paramref name="flowSpeedScale"/>.
        /// Deterministic; monotonic in current speed.
        /// </summary>
        public static float FlowSpeed(Vector2 currentVector, float baseFlow, float flowSpeedScale,
                                      float currentForFullFlow)
        {
            float norm = Mathf.Clamp01(currentVector.magnitude / Mathf.Max(currentForFullFlow, 1e-3f));
            return baseFlow + norm * Mathf.Max(flowSpeedScale, 0f);
        }

        /// <summary>
        /// Surface scroll DIRECTION from the tidal set: the normalized current vector. Slack water (near-zero
        /// current) falls back to +x so the surface never freezes to a NaN direction.
        /// </summary>
        public static Vector2 FlowDirection(Vector2 currentVector)
        {
            return currentVector.sqrMagnitude > 1e-6f ? currentVector.normalized : Vector2.right;
        }

        /// <summary>
        /// WIND DIRECTION for the shader's wind-chop octave: the normalized wind vector
        /// (<see cref="EnvironmentSample.WindVector"/> is direction × strength, so normalizing drops the
        /// strength — that still drives <c>_Roughness</c> separately). The sim VARIES wind direction over
        /// time (the prevailing wander + gust veer in WeatherModel.SampleWind), so this is what makes the
        /// surface follow the wind rather than only the fixed current axis. Slack wind (near-zero,
        /// sqrMagnitude &lt; 1e-6) falls back to <see cref="Vector2.up"/> — matching the shader's +Y default
        /// — so the surface never freezes to a NaN direction. Mirrors <see cref="FlowDirection"/>.
        /// </summary>
        public static Vector2 WindDirection(Vector2 windVector)
        {
            return windVector.sqrMagnitude > 1e-6f ? windVector.normalized : Vector2.up;
        }

        // ==== Cohesion-pass DIRECTION twins — pure mirrors of the shader's SwellDir()/FoamDriftDir() ========
        // The shader derives the rolling-swell axis and the foam-drift axis IN-SHADER from the already-pushed
        // _WindDir / _FlowDir (no NEW uniform — the cohesion follows the LIVE, time-wandering sim directions,
        // the P1 "sea has moods" integrity). These C# twins are NOT pushed to the material; they exist only so
        // the direction LOGIC (auto-from-wind swell, the wind/current foam-drift blend, the NaN-safe fallbacks)
        // is unit-tested headless without opening Unity — the determinism guard for the cohesion reorientation.

        /// <summary>
        /// The rolling-ocean-swell DIRECTION the shader's <c>SwellDir()</c> uses. Wind generates swell, so the
        /// axis defaults to the (time-wandering) wind direction; an explicit <paramref name="swellDirOverride"/>
        /// (non-zero) wins — matching the shader's <c>_OceanSwellDir (0,0) = auto-from-_WindDir</c>. Normalized;
        /// near-zero inputs fall back to <see cref="Vector2.up"/> (the shader's +Y default) so the swell bands
        /// never freeze to a NaN axis. As the sim wanders the wind, the swell bands REORIENT with it.
        /// </summary>
        public static Vector2 SwellDirection(Vector2 windVector, Vector2 swellDirOverride)
        {
            Vector2 d = swellDirOverride.sqrMagnitude > 1e-6f ? swellDirOverride : windVector;
            return d.sqrMagnitude > 1e-6f ? d.normalized : Vector2.up;
        }

        /// <summary>
        /// The foam-DRIFT direction the shader's <c>FoamDriftDir()</c> uses — a BLEND of the (wandering) wind
        /// and the (wandering) tidal current, both sim-driven. <paramref name="windVsCurrent"/> (0..1) dials
        /// current-led (0) ↔ wind-led (1), mirroring <c>_FoamDriftWindVsCurrent</c>. Replaces the old fixed
        /// counter-diagonal so the foam flows WITH the one connected body and reorients as the weather shifts.
        /// Each axis is normalized (NaN-safe fallbacks: wind→+Y, current→+X) before the blend, and the blended
        /// result is re-normalized; a slack blend falls back to +X so the drift never freezes to NaN.
        /// </summary>
        public static Vector2 FoamDriftDirection(Vector2 windVector, Vector2 currentVector, float windVsCurrent)
        {
            Vector2 wind    = windVector.sqrMagnitude > 1e-6f ? windVector.normalized : Vector2.up;
            Vector2 current = currentVector.sqrMagnitude > 1e-6f ? currentVector.normalized : Vector2.right;
            Vector2 blend   = Vector2.Lerp(current, wind, Mathf.Clamp01(windVsCurrent));
            return blend.sqrMagnitude > 1e-6f ? blend.normalized : Vector2.right;
        }

        // ==== Shoreward-bias DIRECTION twins — pure mirrors of the shader's BiasTowardShore()/ShorewardWeight() =
        // The owner saw the sea's swell + foam read as ORIGINATING AT THE SHORELINE and streaming OUT to sea
        // ("foam blowing out of the sand") whenever the (wandering) wind blew offshore — because the rolling
        // swell + the foam drift followed ONLY the wind/current. Real swell rolls SHOREWARD regardless of the
        // local wind. The shader fixes this by deriving a per-pixel SHORE direction from the seabed height
        // GRADIENT (shallower = toward land) and biasing the swell/foam direction toward it NEAR the coast,
        // fading to the wind/current axis in deep water. The height-gradient sampling is GPU-side (reads
        // _HeightTex, no C# mirror — it can't be evaluated headless), but the DIRECTION-BLEND + the near-shore
        // WEIGHT — the part that determines whether waves roll IN — are pure functions mirrored here so the
        // logic is unit-tested headless (the determinism guard). NOT pushed to the material; the shader owns
        // the live per-pixel bias. VISUAL direction only — drives no sim, saves nothing (P1, rule 5).

        /// <summary>
        /// The near-shore WEIGHT the shader's <c>ShorewardWeight(depth)</c> uses to steer the swell/foam toward
        /// the shore: full (= <paramref name="bias"/>) at the wet edge (<paramref name="depth"/> ≤ 0), fading
        /// smoothly to 0 by <paramref name="falloffDepth"/> metres deep, so waves/foam roll IN near the coast
        /// while the OPEN sea keeps its wind-driven direction. <paramref name="bias"/> is the master strength
        /// (<c>_ShorewardBias</c>); 0 = no bias (the old wind-led behaviour). Returns a 0..1 weight, monotonic
        /// non-increasing in depth. Visual steer only — never touches the gameplay depth/waterline (rule 5).
        /// </summary>
        public static float ShorewardWeight(float depth, float bias, float falloffDepth)
        {
            float falloff = Mathf.Max(falloffDepth, 1e-3f);
            float near = 1f - Smoothstep01(Mathf.Clamp01(Mathf.Max(depth, 0f) / falloff)); // 1 at edge -> 0 deep
            return Mathf.Clamp01(bias) * near;
        }

        /// <summary>
        /// Bias a base (wind/current) direction toward the shore by a weight — the pure mirror of the shader's
        /// <c>BiasTowardShore</c>. <c>lerp(baseDir, shoreDir, w)</c> then re-normalize. When the shore direction
        /// is zero (flat seabed / open deep water — the shader's height gradient was flat) or <paramref name="w"/>
        /// is ~0, the base direction is returned UNCHANGED (the open sea keeps its wind-driven cohesion). The
        /// result is unit-length and NaN-safe (a degenerate blend falls back to the base direction). The shore
        /// direction is a VISUAL steer for the swell/foam layers only — it never moves the waterline (rule 5).
        /// </summary>
        public static Vector2 BiasTowardShore(Vector2 baseDir, Vector2 shoreDir, float w)
        {
            if (w <= 1e-4f || shoreDir.sqrMagnitude < 1e-6f) return baseDir;
            Vector2 blended = Vector2.Lerp(baseDir, shoreDir, Mathf.Clamp01(w));
            return blended.sqrMagnitude > 1e-10f ? blended.normalized : baseDir;
        }

        /// <summary>The march count the shader's <c>ShoreSteerDir</c> uses (its <c>SHORE_DRY_SAMPLES</c>).</summary>
        public const int ShoreDrySamples = 8;

        /// <summary>
        /// The pure mirror of the shader's <c>ShoreSteerDir</c> march: walking uphill from the pixel in
        /// <see cref="ShoreDrySamples"/> equal steps to <paramref name="reach"/> metres, the distance (m) at which the
        /// bed first stands at or over <paramref name="waterLevel"/> (dry land at this tide), found between the two
        /// samples that straddle it; -1 when no dry land lies within reach. <paramref name="elevationAt"/> is the bed
        /// elevation at a distance uphill (0 = the pixel).
        /// </summary>
        public static float ShoreDryDistance(System.Func<float, float> elevationAt, float waterLevel, float reach)
        {
            float step = reach / ShoreDrySamples;
            float before = elevationAt(0f);
            for (int i = 1; i <= ShoreDrySamples; i++)
            {
                float e = elevationAt(step * i);
                if (e >= waterLevel) return step * (i - 1 + Mathf.Clamp01((waterLevel - before) / Mathf.Max(e - before, 1e-4f)));
                before = e;
            }
            return -1f;
        }

        /// <summary>
        /// How much of the shore direction the steer keeps, given the distance <paramref name="dryAt"/> (m) to dry land
        /// uphill (<see cref="ShoreDryDistance"/>): 1 within <paramref name="full"/>, easing to 0 by
        /// <paramref name="reach"/>, 0 when no dry land was found (a submerged bank far from any shore). A
        /// <paramref name="reach"/> of 0 or less keeps the old steer everywhere (1). The shader's
        /// <c>1 - smoothstep(min(full, reach), reach, dryAt)</c>. Visual direction only (rule 5).
        /// </summary>
        public static float ShoreDryKeep(float dryAt, float full, float reach)
        {
            if (!(reach > 0f)) return 1f;
            if (dryAt < 0f) return 0f;
            float lo = Mathf.Min(full, reach);
            if (dryAt <= lo) return 1f;
            if (dryAt >= reach) return 0f;
            return 1f - Smoothstep01((dryAt - lo) / (reach - lo));
        }

        /// <summary>
        /// Surface roughness / whitecap amount (0..1) from wind strength: wind speed normalized against
        /// <paramref name="windForFullRoughness"/> and saturated. A breeze ruffles; a gale whitens.
        /// </summary>
        public static float Roughness(Vector2 windVector, float windForFullRoughness)
        {
            return Mathf.Clamp01(windVector.magnitude / Mathf.Max(windForFullRoughness, 1e-3f));
        }

        /// <summary>
        /// Choppiness / swell amplitude (0..1) from the CONTINUOUS sea-state axis
        /// (<see cref="EnvironmentSample.SeaState01"/>): glassy water (0) is flat; a storm (1) is fully choppy.
        /// The axis already carries the canon Glass..Storm scale linearly (it equals <c>(int)state/7</c> at
        /// every band edge), so this is just the saturate — the old <c>(int)state/7</c> quantize is gone and
        /// the swell/chop eases with the wind instead of jumping 1/7 per enum step (the "sudden shader change"
        /// the owner reported).
        /// </summary>
        public static float Choppiness(float seaState01)
        {
            return Mathf.Clamp01(seaState01);
        }

        // ==== Beach swash (ALWAYS-ON cosmetic shoreline wash) — pure mirror of the shader's BeachSwash ======
        // The shader drives the wet-edge advance/recede off _Time; this C# twin lets the math be unit-tested
        // (oscillation, amplitude bound, foam-band confinement) without opening Unity. It feeds NO sim and is
        // NOT pushed to the material — the shader owns the live wash; this is the determinism/contract guard
        // for the "swash stays in the foam band and never moves the gameplay waterline" rule (P1, rule 5).

        /// <summary>
        /// The signed swash depth offset (metres) at a shoreline pixel and time — the same two-beat sine the
        /// shader's <c>BeachSwash</c> uses. Positive pulls the wet edge inshore (run-up), negative pushes it back
        /// (backwash). Bounded by |result| ≤ <paramref name="amplitude"/> (the two beats weigh 0.7 + 0.3 = 1).
        /// Continuous in time, independent of the tide.
        /// <para>
        /// SHOREWARD PHASE (mirrors PR #170's shader): the crest travels IN from the sea toward the beach, not
        /// around the island. The phase is driven by the SHOREWARD coordinate — the LOCAL visual
        /// <paramref name="depth"/>, which decreases toward shore — via <c>base = time*speed*2π +
        /// depth*wavelength</c> (<paramref name="wavelength"/> = <c>_SwashWavelength</c>). A crest sits at a
        /// constant total phase; holding it as time grows forces depth to shrink, so every crest marches to
        /// ever-shallower water (IN toward the beach). When <paramref name="haveShore"/> is false (flat seabed /
        /// no height map — the shader's <c>ShoreDir == 0</c>) the travelling term drops out and it degrades to a
        /// gentle time-only pulse.
        /// </para>
        /// The DESYNC comes from <paramref name="alongShoreNoise01"/> — a 0..1 value-noise sample the
        /// shader reads at the WATERLINE straight up the shore (GPU-only, so passed in here, the same way the old twin took its
        /// along-shore term) — mapped to a phase offset scaled by <paramref name="alongShoreVary"/>
        /// (<c>_SwashAlongShoreVary</c>): <c>(sample−0.5)·vary·2π</c>. It nudges neighbouring stretches slightly
        /// out of phase without a fixed travel direction.
        /// <para>This mirrors the shader's <c>wave · _SwashAmplitude</c>, i.e. the swash BEFORE the calm fade.
        /// Since 2026-08-01 <c>BeachSwash</c> multiplies that by <see cref="SwashSeaStateGate"/> (glass is
        /// near-still, a chop washes properly), which is mirrored as its own function so both halves stay
        /// testable and the amplitude bound below keeps its original meaning.</para>
        /// <para>No longer foam-ONLY: <see cref="SwashEdgeShift"/> carries a BOUNDED part of this offset to the
        /// drawn water edge (the owner's "swash in and out of the water"). Still visual — this twin feeds no
        /// sim, is never pushed to the material, and never touches the gameplay waterline (rule 5).</para>
        /// </summary>
        public static float SwashOffset(float time, float speed, float amplitude,
                                        float depth, float wavelength,
                                        float alongShoreVary, float alongShoreNoise01,
                                        bool haveShore)
        {
            float desync = (alongShoreNoise01 - 0.5f) * alongShoreVary * 2f * Mathf.PI;
            float shoreward = haveShore ? Mathf.Max(depth, 0f) * wavelength : 0f;
            float basePhase = time * speed * 2f * Mathf.PI + shoreward;
            float wave = Mathf.Sin(basePhase + desync) * 0.7f
                       + Mathf.Sin(basePhase * 0.5f + desync * 1.7f) * 0.3f;
            return wave * amplitude;
        }

        /// <summary>
        /// The foam-band gate (1 at the wet edge → 0 in deeper water) the shader multiplies the swash by, so the
        /// wash is CONFINED to the shallow/foam band and cannot move deep water or the gameplay waterline. Mirrors
        /// the shader's <c>1 - smoothstep(0, reach, depth)</c> with <c>reach = foamWidth*2 + |amplitude|</c>.
        /// Returns 0 for any depth at/beyond the reach — the invariant the P1 integrity rule depends on.
        /// </summary>
        public static float SwashBandGate(float depth, float foamWidth, float amplitude)
        {
            float reach = Mathf.Max(foamWidth, 1e-3f) * 2f + Mathf.Max(Mathf.Abs(amplitude), 1e-3f);
            float t = Mathf.Clamp01(depth / reach);
            return 1f - Smoothstep01(t);   // 1 at depth 0, 0 at depth >= reach
        }

        /// <summary>
        /// (owner judge pass 2026-08-01) The CALM fade the shader's <c>SwashSeaStateGate()</c> applies to the
        /// swash amplitude: glass should be near-still, a chop should wash properly. Reuses the swell read's
        /// sea-state axis (<c>_SwellReadSeaStateLo/Hi</c>) rather than a second pair of thresholds — one axis,
        /// one place to tune. Returns 1 at/above <paramref name="seaStateHi"/> and
        /// <c>1 − calmGate</c> at/below <paramref name="seaStateLo"/>; <paramref name="calmGate"/> 0 means
        /// "identical at every sea-state" (the pre-fix behaviour). Pure; presentation only (rule 5).
        /// </summary>
        public static float SwashSeaStateGate(float chop, float seaStateLo, float seaStateHi, float calmGate)
        {
            float lo = Mathf.Clamp01(seaStateLo);
            float hi = Mathf.Max(Mathf.Clamp01(seaStateHi), lo + 1e-3f);
            float sea = Smoothstep(lo, hi, Mathf.Clamp01(chop));
            return Mathf.Lerp(1f - Mathf.Clamp01(calmGate), 1f, sea);
        }

        /// <summary>
        /// (owner clip review 2026-11-15: "All pulsing should be with the waves and move perpendicular to the
        /// shoreline") How much of the offshore swell's light the shader's <c>SwellShoreKeep()</c> leaves at a
        /// shore pixel. The swell yields by <paramref name="yield"/> (<c>_SurfSwellYield</c>) to the shore-normal
        /// surf inside the break (<paramref name="surfBreaking01"/>) and over the shoaling band
        /// (<paramref name="shoalDepth"/>, <c>_SwellShoalDepth</c>, linear in depth to the waterline), whichever
        /// is further on. Both gates are functions of depth and the break, never of the swell's own phase, so
        /// nothing left near the beach can slide along it. 1 offshore; the break gate alone at shoalDepth 0.
        /// Pure; presentation only (rule 5).
        /// </summary>
        public static float SwellShoreKeep(float surfBreaking01, float depth, float yield, float shoalDepth)
        {
            float shoal = shoalDepth > 0f ? 1f - Mathf.Clamp01(Mathf.Max(depth, 0f) / shoalDepth) : 0f;
            return 1f - Mathf.Clamp01(yield) * Mathf.Max(Mathf.Clamp01(surfBreaking01), shoal);
        }

        /// <summary>
        /// (owner judge pass 2026-08-01) The bounded shift the swash applies to the DRAWN water edge — the
        /// shader's <c>edgeSwash</c>. The owner asked for "the swash in and out of the water along with the
        /// tides"; until now the swash moved only the FOAM band, so the water's own edge never budged and
        /// nothing read as water advancing and retreating.
        ///
        /// <para><b>⚠️ The one deliberate SEE≠FEEL divergence in this feature, and the reason it is a named,
        /// clamped function rather than an inline expression.</b> <paramref name="edgeShift"/> (0..1) dials how
        /// much of the swash reaches the drawn edge — 0 restores the previous edge exactly — and the result is
        /// HARD-CLAMPED to ±<paramref name="maxShift"/> metres of level. It moves the drawn fragment only:
        /// gameplay reads <c>ITidalTerrain</c> / the walkability sim, never this, and the cap is meant to sit
        /// well inside the standing "wade ~0.5 m" tolerance so no ground the player can stand on changes
        /// meaning. The vertex/displaced pass and the fetch march keep the clean <c>_WaterLevel</c>.</para>
        ///
        /// <para>Pure and bounded by construction — <c>|result| ≤ maxShift</c> for every input, which is what
        /// <c>WaterShoreBandAndSwashTests</c> pins.</para>
        /// </summary>
        public static float SwashEdgeShift(float swashOffset, float edgeShift, float maxShift)
        {
            float cap = Mathf.Max(Mathf.Clamp01(maxShift), 0f);
            return Mathf.Clamp(swashOffset * Mathf.Clamp01(edgeShift), -cap, cap);
        }

        /// <summary>
        /// The reference depth the drawn edge asks the break gate at — the shader's
        /// <c>SURF_EDGE_REF_DEPTH</c>, which is <see cref="BreakerMath.MinDepthMeters"/>, the same pin the
        /// surf block uses when it projects a dry fragment back to the waterline. Not a tunable: it is the
        /// statement that the edge is a SHORE quantity.
        /// </summary>
        public const float DrawnEdgeReferenceDepthMeters = 0.02f;

        /// <summary>
        /// <b>The blend that hands the drawn edge from the cosmetic swash to the bore's run-up</b> — the
        /// shader's <c>boreEdgeBlend</c> — and ONLY that one. The shader's foam fringe keeps its own
        /// separate <c>boreFoamBlend</c>, still read at the fragment's depth; the foam families are a
        /// different charter. ADR 0040 rev 3: where a bore is alive the drawn edge rides its run-up and
        /// drains between crests; elsewhere the cosmetic swash keeps its beat.
        ///
        /// <para><b>⚠️ <paramref name="breakingAtReferenceDepth01"/> must be the break gate read at
        /// <see cref="DrawnEdgeReferenceDepthMeters"/> — never at the fragment's own depth.</b> That is the
        /// whole content of this function and the reason it is named. The gate falls 1 → 0 across the break
        /// band; on a sheltered shore that band is centimetres deep, narrower than the metres of level the
        /// two arms differ by, so a fragment-depth weight sweeps the entire excursion inside the edge's own
        /// band and <c>depth + shift</c> stops rising with depth. The drawn surface then has TWO pieces and
        /// the sea strands a ribbon at the waterline — the 2026-09-13 shore-corner hairline. Asked at the
        /// reference depth the blend is constant along the shore normal, which is what
        /// <see cref="DrawnEdgeShift"/>'s one-piece law rests on.</para>
        ///
        /// <para>Beyond the wash's reach the caller passes 0: the shader gates this on the same
        /// <c>depth &gt; -surfBeachReach</c> predicate its surf block uses, so outside the reach the drawn
        /// edge is the cosmetic swash bit-for-bit as it shipped.</para>
        /// </summary>
        public static float BoreEdgeBlend(float breakingAtReferenceDepth01, float surfStrength,
                                          float runUpStrength)
            => Mathf.Clamp01(Mathf.Clamp01(breakingAtReferenceDepth01)
                             * Mathf.Clamp01(surfStrength) * Mathf.Clamp01(runUpStrength));

        /// <summary>
        /// <b>The composed drawn-edge offset</b> — the shader's <c>edgeSwash</c> after the bore lerp, the
        /// single number the wet edge's <c>clip(depth + edgeSwash)</c> is taken against. Mirrors
        /// <c>lerp(cosmetic, clamp(runUp, ±cap), blend)</c> exactly.
        ///
        /// <para><b>THE LAW this exists to make testable:</b> <c>depth ↦ depth + DrawnEdgeShift(…)</c> must
        /// be strictly increasing, because that — and only that — is what makes the drawn water ONE PIECE
        /// with a single edge. It holds when <paramref name="blend01"/> and <paramref name="runUpMeters"/>
        /// are shore quantities (constant along the shore normal): the derivative is then
        /// <c>1 + (1−blend)·C′</c>, and the cosmetic arm's own slope is bounded by
        /// <c>wavelength · amplitude · edgeShift ≤ 1.2 · 1 · 0.6 &lt; 1</c> at the shipped dials. Feed it a
        /// blend read at the fragment's depth instead and the <c>blend′·(runUp − cosmetic)</c> term appears,
        /// which on a shallow break band is large and negative — the hairline.
        /// <c>WaterDrawnEdgeOnePieceTests</c> pins both halves: the law, and the witness that the old
        /// composition breaks it.</para>
        ///
        /// <para>Still the bounded SEE≠FEEL divergence <see cref="SwashEdgeShift"/> documents: |result| ≤
        /// <paramref name="maxShift"/>, drawn fragments only, no sim, no gameplay waterline (P1, rule 5).</para>
        /// </summary>
        public static float DrawnEdgeShift(float cosmeticShift, float runUpMeters, float blend01,
                                           float maxShift)
        {
            float cap = Mathf.Max(Mathf.Clamp01(maxShift), 0f);
            float bore = Mathf.Clamp(runUpMeters, -cap, cap);
            return Mathf.Lerp(Mathf.Clamp(cosmeticShift, -cap, cap), bore, Mathf.Clamp01(blend01));
        }

        /// <summary>
        /// (owner clip review 2026-11-15, "the in is great, the return/pull is jarring") <b>The birth the DRAWN
        /// pulse is scaled by</b> — the shader's <c>SurfDrawnBoreBirth01</c>. The since-crest birth
        /// (<see cref="BreakerMath.BoreBirthEnergy01"/>) changes owner AT the front, where the pulse is 1, so in a
        /// lull the edge jumped from the run-in's reach to the small new crest's in one frame. The run-in (from half
        /// a period behind the last front up to the next) keeps <paramref name="sinceCrestBirth"/> exactly; behind a
        /// front the drain starts from <paramref name="previousBirth"/> (the crest one period earlier, the one the
        /// run-in was scaled by) and eases to the new crest's by half a period, where the pulse is 0. Pure time.
        /// </summary>
        public static float DrawnPulseBirth01(float sinceCrestBirth, float previousBirth, float secondsSinceCrest,
                                              float periodSeconds)
        {
            float half = Mathf.Max(periodSeconds, 0f) * 0.5f;
            if (half <= 1e-4f || secondsSinceCrest >= half) return sinceCrestBirth;
            float u = Mathf.Max(secondsSinceCrest, 0f) / half;
            return Mathf.Lerp(previousBirth, sinceCrestBirth, u * u * (3f - 2f * u));
        }

        /// <summary>
        /// (owner clip review 2026-11-15, "the return/pull is jarring") <b>The foam a wave leaves</b> — the
        /// shader's <c>leftFoamOnly</c>: a pixel the last crest's run-up reached (<paramref name="leftReachMeters"/>,
        /// the drawn-edge law at that crest's peak) but the live edge (<paramref name="liveRunUpMeters"/>) has drained
        /// from. It keeps that crest's foam, fading in place, instead of the edge's foam riding back to the sea.
        /// Off when either dial is 0 or the bore does not own the edge. Pure function of time: no history.
        /// With a wet film (<paramref name="filmMeters"/>) it also covers the row where the film is under its cut.
        /// </summary>
        public static bool LeftFoamDrawn(float depth, float cosmeticShift, float liveRunUpMeters,
                                         float leftReachMeters, float blend01, float maxShift,
                                         float leftFoamSeconds, float leftFoamOpacity,
                                         float filmMeters = 0f, float filmCut = 0f)
        {
            if (leftFoamOpacity <= 0.001f || leftFoamSeconds <= 0.001f || blend01 <= 0f || leftReachMeters <= 0f)
                return false;
            float inside = depth + DrawnEdgeShift(cosmeticShift, liveRunUpMeters, blend01, maxShift);
            bool drained = inside < 0f || (filmMeters > 0f && FilmShare01(inside, filmMeters) < filmCut);
            return drained && depth + DrawnEdgeShift(cosmeticShift, leftReachMeters, blend01, maxShift) >= 0f;
        }

        static float FilmShare01(float inside, float filmMeters)
        {
            float x = Mathf.Clamp01(inside / filmMeters);
            return x * x * (3f - 2f * x);
        }

        /// <summary>
        /// The left foam's fade — the shader's <c>exp(-secondsSinceCrest / _WashLeftFoamSeconds)</c>: 1 as its crest
        /// passes, falling smoothly (never a step) toward 0 over a few seconds. 0 seconds = none.
        /// </summary>
        public static float LeftFoamFade01(float secondsSinceCrest, float fadeSeconds)
            => fadeSeconds <= 0.001f ? 0f : Mathf.Exp(-Mathf.Max(secondsSinceCrest, 0f) / Mathf.Max(fadeSeconds, 1e-3f));

        /// <summary>
        /// The shore foam's hard tones — the shader's <c>ShoreToneHard</c>: a 0..1 cover to 1 at or over
        /// <paramref name="cut"/>, the edge tone at or over <paramref name="edgeCut"/> (two tones), else 0.
        /// <paramref name="tones"/> 0 returns the cover unchanged.
        /// </summary>
        public static float ShoreToneHard01(float v01, float tones, float cut, float edgeCut, float edgeTone)
        {
            if (tones < 0.5f) return v01;
            if (v01 >= cut) return 1f;
            return (tones >= 1.5f && v01 >= edgeCut) ? Mathf.Clamp01(edgeTone) : 0f;
        }

        /// <summary>
        /// (owner, 2026-11-28: the foam "vanishes then just appears quickly") <b>The drain's tail</b> — the shader's
        /// <c>ShoreToneDrain</c>: with the drain on (<paramref name="drainTones"/> &gt;= 0.5, two shore tones), a surf
        /// layer in the wash under the edge cut steps on down the drain's ladder (the edge tone scaled by the drain
        /// levels at the edge cut scaled by the drain cuts) instead of cutting to bare. Drain off = ShoreToneHard01.
        /// </summary>
        public static float ShoreToneDrain01(float v01, float tones, float cut, float edgeCut, float edgeTone,
                                             float drainTones, Vector3 drainCuts, Vector3 drainLevels)
        {
            float h = ShoreToneHard01(v01, tones, cut, edgeCut, edgeTone);
            if (drainTones < 0.5f || tones < 1.5f || h > 0f || v01 <= 1e-4f) return h;
            float cx = Mathf.Max(drainCuts.x, 1e-4f);
            float lx = Mathf.Max(drainLevels.x, 1e-4f);
            if (drainTones >= 1.5f && v01 >= edgeCut * drainCuts.y / cx) return Mathf.Clamp01(edgeTone * drainLevels.y / lx);
            if (drainTones >= 2.5f && v01 >= edgeCut * drainCuts.z / cx) return Mathf.Clamp01(edgeTone * drainLevels.z / lx);
            return 0f;
        }

        /// <summary>
        /// <b>The left foam's drain ladder</b> — the shader's <c>LeftFoamDrainStep</c>: a 0..1 cover to a fraction of
        /// the left foam's top tone, stepping down through <paramref name="drainTones"/> flat tones at
        /// <paramref name="drainCuts"/>. <paramref name="breakup"/> scales the cover by the churn (1 + b(2c - 1)) first,
        /// so each cell crosses a cut at its own moment. Never a ramp: the result is one of the levels or 0.
        /// </summary>
        public static float LeftFoamDrainStep01(float v01, float churn01, float breakup, float drainTones,
                                                Vector3 drainCuts, Vector3 drainLevels)
        {
            float vb = v01 * Mathf.Max(1f + breakup * (2f * churn01 - 1f), 0f);
            if (vb <= 1e-4f) return 0f;
            if (vb >= drainCuts.x) return Mathf.Clamp01(drainLevels.x);
            if (drainTones >= 1.5f && vb >= drainCuts.y) return Mathf.Clamp01(drainLevels.y);
            if (drainTones >= 2.5f && vb >= drainCuts.z) return Mathf.Clamp01(drainLevels.z);
            return 0f;
        }

        /// <summary>The left foam's top tone (an alpha) — the shader's <c>leftTopA</c>: the wet film's tone of the
        /// left foam's ceiling, moved by <paramref name="join01"/> to the sheet's edge tone (capped at the ceiling),
        /// so the left foam and the sheet's edge read as one body.</summary>
        public static float LeftFoamTopAlpha(float wetFilmTone, float edgeTone, float leftCeil, float join01)
            => Mathf.Lerp(Mathf.Clamp01(wetFilmTone) * leftCeil, Mathf.Min(Mathf.Clamp01(edgeTone), leftCeil), Mathf.Clamp01(join01));

        /// <summary>
        /// <b>The left foam's drawn alpha</b> — the shader's <c>LeftFoamToned</c>: the churn against a threshold
        /// lifted by its freshness, times its fade, the presence, the ceiling and the lee fade; then on the art grid
        /// (<paramref name="shoreTones"/> &gt;= 0.5) one flat tone (drain off: the wet film's cut and tone of the
        /// ceiling, as before) or the drain's ladder under <paramref name="leftTopA"/>.
        /// </summary>
        public static float LeftFoamToned01(float ageSeconds, float churn01, float presence, float leeFade,
                                            float leftFoamSeconds, float leftFoamOpacity, float maxCover,
                                            float threshold, float thresholdSoft, float shoreTones,
                                            float wetFilmCut, float wetFilmTone, float leftTopA, float drainTones,
                                            float breakup, Vector3 drainCuts, Vector3 drainLevels)
        {
            float fade = Mathf.Exp(-Mathf.Max(ageSeconds, 0f) / Mathf.Max(leftFoamSeconds, 1e-3f));
            float thr = Mathf.Clamp01(threshold);
            float soft = Mathf.Max(thresholdSoft, 1e-3f);
            float x = Mathf.Clamp01(churn01 + fade * 0.75f);
            float lo = thr - soft, hi = thr + soft;
            float u = Mathf.Clamp01((x - lo) / (hi - lo));
            float leftCeil = Mathf.Min(Mathf.Clamp01(leftFoamOpacity), Mathf.Clamp01(maxCover));
            float a = u * u * (3f - 2f * u) * fade * presence * leftCeil;
            a *= leeFade;
            if (shoreTones >= 0.5f && leftCeil > 1e-4f)
                a = drainTones < 0.5f ? (a / leftCeil >= wetFilmCut ? Mathf.Clamp01(wetFilmTone) : 0f) * leftCeil
                                      : LeftFoamDrainStep01(a / leftCeil, churn01, breakup, drainTones, drainCuts, drainLevels) * leftTopA;
            return a;
        }

        /// <summary>
        /// <b>The carry</b> — the shader's left foam with <c>_WashLeftFoamCarry</c>: the drawn alpha is the larger of
        /// the last crest's foam at <paramref name="ageSeconds"/> and the crest before's at one period older, scaled
        /// by <paramref name="carry01"/>, so the older foam keeps draining under the new one instead of vanishing at
        /// the wrap. <paramref name="toned"/> maps an age to the drawn alpha (LeftFoamToned01 with the rest fixed).
        /// </summary>
        public static float LeftFoamCarried01(float ageSeconds, float periodSeconds, float carry01, System.Func<float, float> toned)
        {
            float now = toned(ageSeconds);
            if (carry01 <= 0.001f || periodSeconds <= 1e-4f) return now;
            return Mathf.Max(now, Mathf.Clamp01(carry01) * toned(ageSeconds + periodSeconds));
        }

        /// <summary>
        /// (the editor look of 2026-11-15) <b>The wash's leading line, measured on the ground</b> — the shader's
        /// <c>washLine</c> test: a pixel inside the drawn edge (<paramref name="depthHere"/> + the held run-up
        /// <paramref name="drawnShift"/> &gt;= 0, the clip's own epsilon) whose ground one line-width SHOREWARD up the
        /// normal (<paramref name="depthLineWidthShoreward"/>) is already past the edge. A per-pixel law: no screen
        /// derivative, so no 2x2 quad can decide it for four pixels (the 2-px stair it replaced). v8: "up the normal"
        /// is the ground's own gradient at the pixel, and the run-up is the same at both reads (BeachSurfEvalPoint).
        /// </summary>
        public static bool WashLineDrawn(float depthHere, float depthLineWidthShoreward, float drawnShift)
            => depthHere + drawnShift >= -1e-4f && depthLineWidthShoreward + drawnShift < 0f;

        /// <summary>
        /// The share of a wash pixel that is BEACH, not water — the shader's <c>washBeach</c>: 0 at and below the
        /// still line (the breaker's lip and barrel draw untouched in the water), rising to the wash's presence by
        /// <paramref name="anatomyFade"/> metres of level above it, where the lip and barrel have given way.
        /// </summary>
        public static float WashBeachShare01(float depth, float washPresence, float anatomyFade)
            => Mathf.Clamp01(washPresence) * Mathf.Clamp01(-depth / Mathf.Max(anatomyFade, 1e-3f));

        /// <summary>
        /// The wash's cover cap — the shader's <c>washCapScale</c>: the factor that brings the heaviest surf layer's
        /// weight on the sand down to <paramref name="maxCover"/> (1 when it is already under), so the ground always
        /// keeps at least 1 - maxCover of its own colour.
        /// </summary>
        public static float WashCapScale(float heaviestWeight, float maxCover)
        {
            float cap = Mathf.Clamp01(maxCover);
            return heaviestWeight > cap ? cap / Mathf.Max(heaviestWeight, 1e-4f) : 1f;
        }

        /// <summary>
        /// (the editor look of f07a839) <b>Where a beach pixel reads the surf</b> — the shader's <c>surfEvalXY</c> for
        /// depth &lt;= 0: from the point the depth was read at (<paramref name="worldXY"/> + <paramref name="warp"/>),
        /// down the ground's uphill <paramref name="groundDir"/> by the tide depth read there over the floored slope.
        /// On a beach steeper than the floor every pixel of one shore normal lands on the same point of the still line,
        /// whatever the chop warp, so the run-up it reads is one shore quantity along the normal. (v7 started from
        /// <paramref name="worldXY"/> with the warped depth, so the warp's normal component moved the point.)
        /// v9: the direction and slope are the ground frame's over ±_WashGroundScale, and the shader then takes ONE
        /// correcting step (<see cref="BeachSurfEvalPointRefined"/>) so a gravel mound's pixels, sent past the still
        /// line by their bump, come back onto it.
        /// </summary>
        public static Vector2 BeachSurfEvalPoint(Vector2 worldXY, Vector2 warp, Vector2 groundDir,
                                                 float tideDepthAtWarped, float swashSlope)
            => worldXY + warp + groundDir * (tideDepthAtWarped / Mathf.Max(swashSlope, 1e-3f));

        /// <summary>
        /// (v9, the editor look of 7e16896, the line torn round the gravel mounds) <see cref="BeachSurfEvalPoint"/>
        /// plus the shader's one Newton step along the same normal: the tide depth read where the first step landed
        /// (<paramref name="tideDepthAt"/>, metres; &lt; 0 = still dry) moves the point on by that depth over the slope.
        /// On a planar beach the first step already lands on the still line and this one is 0.
        /// </summary>
        public static Vector2 BeachSurfEvalPointRefined(Vector2 worldXY, Vector2 warp, Vector2 groundDir,
                                                        float tideDepthAtWarped, float swashSlope,
                                                        System.Func<Vector2, float> tideDepthAt)
        {
            Vector2 p = BeachSurfEvalPoint(worldXY, warp, groundDir, tideDepthAtWarped, swashSlope);
            return p + groundDir * (tideDepthAt(p) / Mathf.Max(swashSlope, 1e-3f));
        }

        /// <summary>
        /// The share of the breaker that is SHORE surf — the shader's <c>surfShore</c>: 0 while the ground
        /// <c>_WashSurfReach</c> metres shoreward is under water (<paramref name="tapDepth"/> &gt;= 0: a bar with water
        /// behind it, open water; the open breaker's look), rising to 1 as that ground stands the run-up's whole reach
        /// (<paramref name="beachReach"/>, metres of level) above the water.
        /// </summary>
        public static float ShoreSurfShare01(float tapDepth, float beachReach)
            => Mathf.Clamp01(-tapDepth / Mathf.Max(beachReach, 1e-3f));

        /// <summary>
        /// The shore surf's cover — the shader's <c>surfCoverShore</c>: the churn, lifted by the bore's
        /// <paramref name="density"/> at <paramref name="lift"/> of the open breaker's 0.75, gated by the break
        /// (<paramref name="gate"/> = saturate(breaking * density)) INSIDE the soft threshold, so the band breaks into
        /// patches with water between them and its edges follow the churn, not the depth contour.
        /// </summary>
        public static float ShoreSurfCover01(float churn, float density, float gate, float lift, float threshold, float soft)
        {
            float field = Mathf.Clamp01(churn + density * 0.75f * Mathf.Clamp01(lift)) * Mathf.Clamp01(gate);
            return HlslSmoothStep(threshold - soft, threshold + soft, field);
        }

        /// <summary>The open breaker's cover law (the shader's <c>surfCover</c> before the pocket boost), for comparison.</summary>
        public static float OpenSurfCover01(float churn, float density, float breaking, float threshold, float soft)
            => HlslSmoothStep(threshold - soft, threshold + soft, Mathf.Clamp01(churn + density * 0.75f))
             * Mathf.Clamp01(breaking * density);

        /// <summary>
        /// (v9, the editor look of 7e16896) <b>The depth the break gate reads beside a beach</b>: the shader's
        /// <c>surfGateDepth</c>. On the 8-bit height map the shore runs in flat plateaus about 1.5 m long, so the gate's
        /// depth contour stepped about 20 px seaward at each one. Beside a beach (<paramref name="shoreShare"/>) the
        /// depth is the mean of the pixel's read and two reads <c>_WashSurfSmooth / 3</c> metres either side ALONG the
        /// shore, which spans a plateau and ramps the step. Out at sea (share 0) the gate reads its own depth as before.
        /// Wet water stays wet (floor 1e-3, the shader's): a tap on the next plateau up, above the still line, must not
        /// read a wet pixel as dry ground, the gate's 0, which cut thin unbroken lenses into the band.
        /// Only called for a wet pixel (centreDepth &gt; 0), as the shader's branch is.
        /// </summary>
        public static float AlongShoreGateDepth(float centreDepth, float plusDepth, float minusDepth, float shoreShare)
        {
            float box = (centreDepth + plusDepth + minusDepth) / 3f;
            return Mathf.Max(Mathf.Lerp(centreDepth, box, Mathf.Clamp01(shoreShare)), 1e-3f);
        }

        /// <summary>
        /// (v9) <b>The lip beside a beach breaks with the churn</b>, the shader's <c>lip * lerp(1, surfShoreBreak,
        /// shoreSurf)</c>. The slab at peak was the lip band: 1 across 1.5-2 m, drawn smooth since v8. Beside a beach
        /// (<paramref name="shoreSurf"/>) it is multiplied by the thresholded fine churn
        /// (<paramref name="shoreBreak"/>), so water shows through it; out at sea it is the open breaker's lip.
        /// </summary>
        public static float ShoreLip01(float lip, float shoreBreak, float shoreSurf)
            => Mathf.Clamp01(lip) * Mathf.Lerp(1f, Mathf.Clamp01(shoreBreak), Mathf.Clamp01(shoreSurf));

        /// <summary>
        /// (the beach audit of 12-17, the straight cut across the band) <b>The one surf look</b> — the shader's
        /// <c>surfLook</c>: the shore zone's share floored by <paramref name="lookFloor"/> (<c>_SurfShoreLook</c>), so
        /// the shore surf's look is worn by every breaker and the two looks cannot meet on a seam. 0 = the share.
        /// </summary>
        public static float ShoreSurfLook01(float shoreShare, float lookFloor)
            => Mathf.Max(shoreShare, Mathf.Clamp01(lookFloor));

        /// <summary>
        /// (the beach audit of 12-17, one flat white veil) The shore surf's clock as a pixel reads it — the shader's
        /// <c>ageRead</c>: seconds since its sheet's front passed, offset by the raw churn (low churn reads older, by up
        /// to half the fresh time), so the lip's back edge and each drain step tear instead of ruling a line.
        /// </summary>
        public static float ShoreSurfAgeRead(float frontAgeSeconds, float churnRead, float freshSeconds)
            => frontAgeSeconds + (0.5f - churnRead) * freshSeconds;

        /// <summary>How fresh the shore surf still draws — the shader's <c>surfFresh</c>: 1 at its front, 0 by
        /// <paramref name="freshSeconds"/> of read age (a smoothstep). 0 seconds = never fresh (the law is off).</summary>
        public static float ShoreSurfFresh01(float ageRead, float freshSeconds)
            => freshSeconds <= 0f ? 0f : 1f - HlslSmoothStep(0f, freshSeconds, ageRead);

        /// <summary>
        /// The share of its weight the shore surf keeps in the water — the shader's <c>surfAgedShare</c>: 1 while fresh,
        /// <paramref name="olderShare"/> once the fresh time is past, then falling on by exp(-age / drainSeconds), so
        /// through the shore's tone ladder it steps from the top tone to the edge tone and drains to bare water.
        /// </summary>
        public static float ShoreSurfAgedShare01(float ageRead, float freshSeconds, float olderShare, float drainSeconds)
        {
            float fresh = ShoreSurfFresh01(ageRead, freshSeconds);
            float older = Mathf.Clamp01(olderShare) * Mathf.Exp(-Mathf.Max(ageRead - freshSeconds, 0f) / Mathf.Max(drainSeconds, 1e-3f));
            return Mathf.Lerp(older, 1f, fresh);
        }

        /// <summary>The cap the fresh lip may reach — the shader's <c>freshCap</c>: <paramref name="maxCover"/> raised
        /// toward <paramref name="freshCap"/> (never below the cap) by how fresh the shore surf is here.</summary>
        public static float ShoreSurfFreshCap(float maxCover, float freshCap, float fresh01)
        {
            float cap = Mathf.Clamp01(maxCover);
            return Mathf.Lerp(cap, Mathf.Max(Mathf.Clamp01(freshCap), cap), Mathf.Clamp01(fresh01));
        }

        /// <summary>(the beach audit of 12-17: the solid white band was the lip) The lip band's width under the
        /// surf look — the shader's <c>lipWidth</c>: <paramref name="lipWidth"/> (floored at 0.05 m) times
        /// <paramref name="widthShare"/> (floored at 0.05) by <paramref name="look01"/>. A share of 1 = as wide.</summary>
        /// <remarks>Second pass: the share is taken by the look worn OFF the beach, <paramref name="look01"/> less
        /// <paramref name="shore01"/>, so beside a beach the lip keeps its whole width before
        /// <see cref="ShoreSurfBankWidth"/> applies the local shallow-bank limit.</remarks>
        public static float ShoreSurfLipWidth(float lipWidth, float widthShare, float look01, float shore01)
            => Mathf.Max(lipWidth, 0.05f) * Mathf.Lerp(1f, Mathf.Max(widthShare, 0.05f), Mathf.Clamp01(look01 - shore01));

        /// <summary>Limit the wash stroke by the larger height change along the beach relative to the rise inland.</summary>
        public static float WashBendCap01(float elevation, float left, float right, float slope, float slopeFloor, Vector4 bend,
                                          float startTurn = 0f, float across = 0f, float edgeTone = 1f, float farRise = 0f)
        {
            if (bend.x <= 0f) return 1f;
            float rise = Mathf.Max(Mathf.Abs(left - elevation), Mathf.Abs(right - elevation));
            float turn = rise / Mathf.Max(bend.x * Mathf.Max(slope, Mathf.Clamp01(slopeFloor)), 1e-3f);
            float cap = turn < bend.y ? 1f : turn < bend.z ? Mathf.Clamp01(bend.w) : 0f;
            if (startTurn > 0f && cap > 0f && bend.z > startTurn)
            {
                float farTurn = farRise / Mathf.Max(2f * bend.x * Mathf.Max(slope, Mathf.Clamp01(slopeFloor)), 1e-3f);
                float remaining = Mathf.Clamp01((bend.z - Mathf.Max(turn, farTurn)) / (bend.z - startTurn));
                if (remaining >= 1f) return cap;
                if (across >= remaining) return 0f;
                if (across >= remaining * remaining) return Mathf.Min(cap, Mathf.Clamp01(edgeTone));
            }
            return cap;
        }

        /// <summary>The upper half of the rise from chart datum to full high wash on an active run-up.</summary>
        public static float HighWashShare01(float level, float boreEdgeBlend, Vector4 high)
            => high.x > 0f && high.y > 0f && boreEdgeBlend > 0f ? HlslSmoothStep(0.5f * high.x, high.x, level) : 0f;

        /// <summary>Reduce churn before the drain steps using the crest's fixed reach on the sand.</summary>
        public static float HighWashChurn01(float churn, float depth, float crestQ, float patch, float share, Vector4 high)
        {
            if (share <= 0f || high.z <= 0f) return churn;
            float gap = 1f - patch;
            float loss = share * high.z * gap * gap;
            return Mathf.Max(0f, churn - loss * Mathf.Clamp01(-depth / Mathf.Max(crestQ - depth, 1e-4f)));
        }

        /// <summary>Age of a surviving wash stroke before the shared sheet tear and palette walk.</summary>
        public static float HighWashLipAge01(float age, float patch, float drain, float across, float edgeCut,
                                             float whiteHold, float share, Vector4 high)
            => share > 0f && high.w > 0f && 0.5f * (patch + drain) >= Mathf.Lerp(1f, high.w, share) + across * edgeCut
                ? Mathf.Min(age, Mathf.Clamp01(whiteHold)) : age;

        /// <summary>Fraction across the drawn stroke from its inset towards the water.</summary>
        public static float WashLineAcross01(float edgeQ, float inset, float depth, float landDepth)
            => Mathf.Clamp01((edgeQ - inset) / Mathf.Max(depth - landDepth, 1e-4f));

        /// <summary>Measure the water over the higher of the two seabed samples diagonally offshore.</summary>
        public static float ShoreSurfBank01(float waterLevel, float left, float right, Vector2 groundDir, float look, Vector4 bank)
        {
            if (bank.x <= 0f || look <= 0f || groundDir.sqrMagnitude < 1e-6f) return 0f;
            float bankDepth = waterLevel - Mathf.Max(left, right);
            float clearDepth = Mathf.Max(bank.y, 1e-3f);
            return look * (1f - HlslSmoothStep(0.5f * clearDepth, clearDepth, bankDepth));
        }

        /// <summary>Apply the bank opening to each crest before the left foam's drain cuts.</summary>
        public static float LeftFoamBankChurn01(float churn, float bank01, float opening,
                                                Vector4 taper = default, float backDepth = 0f, float clearDepth = 0f)
        {
            float cut = bank01 * Mathf.Clamp01(opening);
            if (cut > 0f && taper.y > 0f && taper.z > 0f)
                // Reach full recovery at the same half-clear depth where ShoreSurfBank01 starts fading the bank.
                cut *= 1f - Mathf.Clamp01(taper.y) * HlslSmoothStep(0f, 0.5f * Mathf.Max(clearDepth, 1e-3f), backDepth);
            return cut > 0f ? Mathf.Clamp01((churn - cut) / Mathf.Max(1f - cut, 1e-3f)) : churn;
        }

        public static float ShoreSurfBankWidth(float width, float fullWidth, float bank01, float widthShare)
            => Mathf.Lerp(width, Mathf.Min(width, Mathf.Max(fullWidth, 0.05f) * Mathf.Max(widthShare, 0.05f)), bank01);

        /// <summary>Open the lip from both margins. Over water the taper adds one thin interval before
        /// the edge tone. Use the distance between the two unit normals and the sheet's drain sample.</summary>
        public static float ShoreSurfBankCut(float cut, float behind, float bank01, float opening, float edgeInterval,
                                             out float bankWhite, float lipCutFloor = 0f, float depth = 0f,
                                             float normalDistance = 0f, float drainField = 0.5f)
        {
            bankWhite = 0f;
            if (bank01 <= 0f || opening <= 0f) return cut;
            float margin = Mathf.Abs(2f * behind - 1f);
            float bankCut = Mathf.Clamp01(opening) * (1f + margin);
            if (lipCutFloor > 0f && depth > 0f)
            {
                float tornCut = Mathf.Clamp01(lipCutFloor) * (1f + margin + normalDistance);
                // Centre the 0..1 drain field on its neutral midpoint so 0.5 leaves tornCut unchanged.
                bankCut = Mathf.Max(bankCut, tornCut + (0.5f - drainField));
            }
            bankWhite = bank01 * (bankCut + Mathf.Clamp01(edgeInterval));
            if (lipCutFloor > 0f && depth > 0f) bankWhite += bank01 * Mathf.Clamp01(edgeInterval);
            return Mathf.Lerp(cut, Mathf.Max(cut, bankCut), bank01);
        }

        /// <summary>The shore lip's own tear — the shader's <c>surfLipTear</c>: the churn before its evening, evened
        /// only by <paramref name="even"/> times one less <paramref name="tear"/>, thresholded like the break.
        /// 1 = the lip whole there.</summary>
        public static float ShoreSurfLipTear01(float churnRead, float even, float tear, float threshold, float soft)
        {
            float s = Mathf.Max(soft, 1e-3f);
            float thr = Mathf.Clamp01(threshold);
            return HlslSmoothStep(thr - s, thr + s,
                                  Mathf.Lerp(churnRead, 0.5f, Mathf.Clamp01(even) * (1f - Mathf.Clamp01(tear))));
        }

        /// <summary>(the blind verdict of 12-17: round soft holes, an even veil behind) Where in the lip a pixel stands —
        /// the shader's <c>surfLipBehind</c>: 0 at the leading (shoreward) edge of the band centred
        /// <paramref name="throwM"/> past the break line, 1 at its back edge.</summary>
        public static float ShoreSurfLipBehind01(float lipAgeM, float throwM, float lipWidth)
            => Mathf.Clamp01((throwM + lipWidth - lipAgeM) / (2f * lipWidth));

        /// <summary>The shore surf's opening field — the shader's <c>openField</c>: the churn as read, ragged by the
        /// finer second read at <paramref name="rag"/>.</summary>
        public static float ShoreSurfOpenField(float churnRead, float ragRead, float rag)
            => Mathf.Lerp(churnRead, ragRead, Mathf.Clamp01(rag));

        /// <summary>The shore surf's opening threshold — the shader's <c>lipThr</c> / <c>sheetThr</c>. In the lip
        /// (<paramref name="inLip"/>) it grows from <paramref name="front"/> to <paramref name="back"/> by
        /// <paramref name="behind01"/>; in the sheet from <paramref name="front"/> while fresh to the oldest
        /// <paramref name="oldest"/> (never below front) as the aged share falls from 1. The field at or above it
        /// stays foam. For the lip, apply <see cref="ShoreSurfBankCut"/> to this threshold before the step.</summary>
        public static float ShoreSurfOpenThreshold(bool inLip, float front, float back, float oldest,
                                                   float behind01, float agedShare)
            => inLip
                ? Mathf.Lerp(Mathf.Clamp01(front), Mathf.Clamp01(back), behind01)
                : Mathf.Lerp(Mathf.Clamp01(front), Mathf.Max(Mathf.Clamp01(oldest), Mathf.Clamp01(front)),
                             1f - Mathf.Clamp01(agedShare));

        /// <summary>Resolve the lip's position within a march step at the outer contour's speed.
        /// The caller supplies the floored ground slope and the shore look share. Water only.</summary>
        public static float ShoreSurfLipAgeM(float anatomyAge, float throwM, float depth, float gateDepth,
                                             float outerM, float slope, float ageM, float stepMetres,
                                             float beat, float look, Vector4 travel)
        {
            if (travel.x <= 0f || depth <= 0f || beat <= 0.001f || look <= 0f) return anatomyAge;
            float stepM = Mathf.Max(stepMetres, 0.05f);
            float withinM = (outerM - gateDepth) / Mathf.Max(slope, 1e-3f) - ageM;
            float inner = Mathf.Lerp(1f, Mathf.Clamp01(travel.w), Mathf.Clamp01(ageM / stepM));
            float resolvedM = Mathf.Clamp(withinM, 0f, stepM);
            float agreement = Mathf.Clamp01(1f - Mathf.Abs(withinM - resolvedM) / stepM);
            float speedRatio = Mathf.Sqrt(Mathf.Max(outerM, 0.02f) / Mathf.Max(depth, 0.02f));
            float offsetM = resolvedM - Mathf.Clamp01(travel.y) * stepM;
            float distanceM = anatomyAge * speedRatio + offsetM - throwM;
            return Mathf.Lerp(anatomyAge, throwM + distanceM * Mathf.Max(travel.z, 0.05f),
                              Mathf.Clamp01(travel.x) * beat * look * inner * agreement);
        }

        /// <summary>Metres out from the still line over which the flooded sand's cut still thins the incoming breaker's
        /// white, on a stretch whose wash lobe is <paramref name="lobe01"/> of the widest: none in a lobe's heart, the most
        /// in a gap, less on a flat shore (short metres) and on a steep one (a narrow break). A dial at 0 = 0.</summary>
        public static float ShoreSurfLipStandM(float bendM, float lobe01, float slope, float slopeFloor, float behind)
        {
            float steep = slope / Mathf.Max(Mathf.Clamp01(slopeFloor), 1e-3f);
            return 2f * Mathf.Max(bendM, 0f) * (1f - Mathf.Clamp01(lobe01)) * Mathf.Min(steep, 1f / Mathf.Max(steep, 1e-3f))
                 * (1.5f - behind);
        }

        /// <summary>That cut's share in the water: whole at the still line, gone <paramref name="standM"/> metres out.</summary>
        public static float ShoreSurfLipStand01(float shoreX, float standM)
            => standM > 0f && shoreX < standM ? 1f - HlslSmoothStep(0f, standM, shoreX) : 0f;

        /// <summary>On the water side drain the lip carried across a reset within the shore join, and the incoming one
        /// within <paramref name="standM"/> metres of the still line (<see cref="ShoreSurfLipStandM"/>; 0 = it keeps its
        /// full lip). The larger of the two.</summary>
        public static float ShoreSurfLipRelease01(float depth, bool lipOnly, float shoreX, float reach,
                                                  float age, float build, float standM = 0f)
            => depth <= 0f ? 1f : Mathf.Max(ShoreSurfLipStand01(shoreX, standM), lipOnly && shoreX < reach && build > 0f
                ? HlslSmoothStep(0f, build, age) * (1f - HlslSmoothStep(0f, reach, shoreX)) : 0f);

        /// <summary>Cap the projected lip on flooded sand with the drainage field. The caller supplies
        /// the lip after its opening and tone cuts, on a beating shore with drain patches enabled.
        /// <paramref name="bareShare"/> is the bare cut's own share where the incoming lip stands off the still line (the
        /// square of its release, so it notches the edge and opens no spots behind it); below 0 = the release.</summary>
        public static float ShoreSurfSandLip01(float lip, float strength, float field, float behind, float beach,
                                               Vector4 drain, Vector4 tones, float release, float bareShare = -1f)
        {
            if (bareShare < 0f) bareShare = release;
            if (drain.x <= 0f || lip <= 0f) return lip;
            float cut = drain.x + Mathf.Max(drain.y, 0f) * behind + Mathf.Max(drain.z, 0f) * beach;
            float edge = Mathf.Clamp01(drain.w);
            float sandTone = release < 1f && field >= release ? 1f
                           : field < bareShare * cut ? 0f
                           : field < release * (cut + Mathf.Clamp01(tones.z))
                           ? Mathf.Min(edge, Mathf.Clamp01(tones.w)) : edge;
            return Mathf.Min(lip, strength * sandTone);
        }

        /// <summary>Join the approaching lip to its sand position at the still waterline.</summary>
        public static float ShoreSurfLipJoinM(float lipAge, float anatomyAge, float throwM, float shoreX,
                                               float shore, float reach)
            => reach > 0f && lipAge > throwM
                ? Mathf.Lerp(lipAge, Mathf.Clamp(anatomyAge, throwM, lipAge),
                             shore * (1f - HlslSmoothStep(0f, reach, shoreX))) : lipAge;

        /// <summary>First march boundary on the shore normal. The caller supplies the floored slope
        /// used by ShoreSurfLipAgeM and enables this step only for a positive _SurfJoin.z.</summary>
        public static float ShoreSurfJoinStep01(float outer, float gateDepth, float slope, float stepMetres, float shore)
        {
            float rise = Mathf.Max(slope, 1e-3f) * Mathf.Max(stepMetres, 0.05f);
            return shore * Mathf.Clamp01(1f - Mathf.Abs((outer - gateDepth) / rise - 1f));
        }

        /// <summary>Keep the still line and the leading half of the outer tap clear of the join cut.
        /// Carry the cut across the tap boundary behind the travelling lip's centre.</summary>
        public static float ShoreSurfJoinBack01(float share, float step, float shoreX, float ageM, float stepMetres, float behind)
        {
            float stepM = Mathf.Max(stepMetres, 0.05f);
            float trailing = Mathf.Clamp01(4f * (behind - 0.5f));
            return Mathf.Clamp01(share) * step * Mathf.Clamp01(shoreX / stepM)
                 * Mathf.Max(Mathf.Clamp01(2f * ageM / stepM), trailing);
        }

        public static float ShoreSurfJoinTrail01(float trail, float back) => Mathf.Max(trail, back);

        public static float ShoreResidueReachM(float metres, float share, float step, float field, float look)
            => Mathf.Max(metres, 0f) * Mathf.Clamp01(share) * step * field * Mathf.Clamp01(look);

        /// <summary>Weight of the lip in the composite after the shore cover cap.</summary>
        public static float ShoreSurfJoinLip01(float lip, float alpha, float capScale, float beach, float shoreSurf)
            => lip * alpha * Mathf.Lerp(1f, capScale, Mathf.Max(beach, shoreSurf));

        /// <summary>Use the capped lip weight from ShoreSurfJoinLip01 and the toned residue coverage.</summary>
        public static float ShoreResidueOverLip(float cover, float lip, float share, float look)
        {
            float topUp = Mathf.Clamp01((cover - lip) / Mathf.Max(1f - lip, 1e-3f));
            return Mathf.Lerp(cover, topUp, Mathf.Clamp01(share) * look);
        }

        public static float ShoreResidueJoinCover(float cover, float field, float weight, float localShare)
            => cover * (1f + Mathf.Clamp01(localShare) * field * weight);

        /// <summary>Share remaining in the newest freshness interval of the local wash tent.</summary>
        public static float ShoreDepositShare01(float localFresh, float tones)
            => Mathf.Clamp01(1f - (1f - Mathf.Clamp01(localFresh)) * Mathf.Max(tones, 1f));

        /// <summary>Patch threshold on the travelling lip. The caller supplies the first step's shore share.</summary>
        public static float ShoreOverlapCut01(float behind, float shoreX, float stepMetres, float step, float bore, Vector4 overlap)
        {
            if (overlap.x <= 0f || step <= 0f) return 0f;
            float trail = HlslSmoothStep(overlap.y, Mathf.Max(overlap.z, overlap.y + 1e-3f), behind);
            float water = HlslSmoothStep(0f, Mathf.Max(stepMetres, 0.05f), shoreX);
            return Mathf.Clamp01(overlap.x * step * trail * bore * water);
        }

        /// <summary>Keep the thin lip tone until the deposit can carry the newest colour on its own.</summary>
        public static float ShoreOverlapLip(float lip, float strength, float thin, float field, float cut,
                                            float cover, float ceiling, float edgeCut, float deposited)
        {
            if (cover < Mathf.Clamp01(ceiling) * Mathf.Clamp01(edgeCut) || field >= cut * deposited) return lip;
            return Mathf.Min(lip, strength * (deposited >= 0.5f ? 0f : Mathf.Clamp01(thin))); // Fixed midpoint of the freshness share, set by rounding to the nearest tone.
        }

        public static float ShoreOverlapFreshness(float varied, float broad, float local, float gain, float step, float tones)
            => gain > 0f && step > 0f ? varied + Mathf.Max(local - broad, 0f) * gain * step * ShoreDepositShare01(local, tones) : varied;

        /// <summary>Freshness before the residue's hard colour cuts, in breaking water only.</summary>
        public static float ShoreResidueJoin01(float broad, float local, float field, float weight, Vector4 join,
                                                float recovery = 0f, float step = 0f, float tones = 1f)
        {
            if (join.y <= 0f && join.z <= 0f) return broad;
            float held = Mathf.Lerp(broad, Mathf.Max(broad, local), Mathf.Clamp01(join.z));
            float varied = held + (field - 0.5f) * Mathf.Max(join.y, 0f);
            varied = ShoreOverlapFreshness(varied, broad, local, recovery, step, tones);
            return Mathf.Lerp(broad, Mathf.Clamp01(varied), weight);
        }

        /// <summary>Share carried while the cover and barrel are absent at a crest reset.</summary>
        public static float ShoreSurfLipCarry01(float travelShare, float frontAge, float crestAge, float buildSeconds)
            => travelShare > 0f && frontAge < 0f && crestAge < buildSeconds
                ? travelShare * (1f - HlslSmoothStep(0f, buildSeconds, crestAge)) : 0f;

        /// <summary>Distance behind the shoreward edge in march steps, bounded by the still waterline
        /// and scaled by the passing lip. At the lip centre a full step keeps the distance,
        /// while halfway between steps the narrow rim keeps its front tone.
        /// Slope includes the same shore floor used to project the distance to the waterline.</summary>
        public static float ShoreSurfLipTrail01(float shoreX, float gateDepth, float outerDepth, float slope,
                                                 float ageM, float stepMetres, float lipBehind01)
        {
            float marchM = Mathf.Max(stepMetres, 0.05f);
            float trailM = marchM + ageM + (gateDepth - outerDepth) / Mathf.Max(slope, 1e-3f);
            float crossing = ageM / marchM - Mathf.Floor(ageM / marchM);
            float stepBack = Mathf.Clamp01(Mathf.Min(shoreX, trailM) / marchM) * Mathf.Abs(2f * crossing - 1f);
            return Mathf.Clamp01(stepBack * (2f * lipBehind01));
        }

        /// <summary>Upper bound on the water lip after its wash tones, with shore openings enabled.
        /// The white cut rises behind the crest. A zero back cut keeps the whole lip.
        /// <paramref name="bankWhite"/> is the minimum white cut from <see cref="ShoreSurfBankCut"/>.</summary>
        public static float ShoreSurfLipTone01(float field, float behind01, float edgeTone, Vector4 tones, float bankWhite = 0f)
        {
            if (tones.y <= 0f) return 1f;
            float whiteCut = Mathf.Lerp(Mathf.Clamp01(tones.x), Mathf.Clamp01(tones.y), behind01);
            if (bankWhite > 0f) whiteCut = Mathf.Max(whiteCut, bankWhite);
            float edge = Mathf.Clamp01(edgeTone);
            return field >= whiteCut ? 1f : field >= whiteCut - Mathf.Clamp01(tones.z) ? edge
                : Mathf.Min(edge, Mathf.Clamp01(tones.w));
        }

        /// <summary>Keep a thin tone through tears inside a fully formed beach lip before overlap.</summary>
        public static float ShoreCrestUnderlay(float lip, float washLip, float cut, float strength, float relief, float thin)
            => relief > 0f && washLip > 0f && washLip >= cut
                ? Mathf.Max(lip, strength * Mathf.Clamp01(relief) * Mathf.Clamp01(thin)) : lip;

        /// <summary>Inside the formed beach crest, hold one flat tone outside the sand join before overlap.</summary>
        public static float ShoreArrivalLip(float lip, float strength, float cover, float travel, float shoreX, float joinM,
            float edgeTone, float thin, float washCap)
        {
            if (cover <= 0f || travel <= 0f || shoreX < joinM) return lip;
            float body = Mathf.Clamp01(cover);
            float rim = body + Mathf.Clamp01(edgeTone) - Mathf.Clamp01(thin);
            if (lip >= strength * Mathf.Clamp01(edgeTone))
                body = Mathf.Max(body, Mathf.Min(rim, Mathf.Clamp01(washCap)));
            return Mathf.Max(lip, strength * body);
        }

        /// <summary>Release new wash in patches before its first freshness step and at either margin.</summary>
        public static float ShoreArrivalWash(float foam, float strength, float cover, float ceiling, float shoreX,
            float joinM, float breaking, float field, float depositShare)
        {
            if (cover <= 0f || foam <= 0f) return foam;
            float hold = Mathf.Min(depositShare, Mathf.Min(breaking, shoreX / Mathf.Max(joinM, 1e-3f)));
            return hold >= 1f - 0.5f * field
                ? Mathf.Max(foam, Mathf.Min(ceiling, Mathf.Clamp01(strength) * Mathf.Clamp01(cover))) : foam;
        }

        /// <summary>Only the top tone of the travelling lip can lift the cap.</summary>
        public static float ShoreCrestCapScale(float scale, float lip, float strength, float alpha, float heaviest,
            float crestCap, float field, float foamCut, float shoreX, float joinM)
        {
            if (crestCap <= 0f || lip < strength || lip * alpha <= 0f) return scale;
            float cut = Mathf.Clamp01(foamCut - shoreX / Mathf.Max(joinM, 1e-3f));
            return field >= cut ? Mathf.Max(scale, Mathf.Clamp01(crestCap / Mathf.Max(heaviest, 1e-4f))) : scale;
        }

        /// <summary>Thin the shore deposit on the raw drain patches before topping up the lip.</summary>
        public static float ShoreDepositTone(float cover, float field, float shore, float breaking, Vector4 contrast)
            => contrast.x > 0f && field < Mathf.Clamp01(contrast.x) * shore * breaking
                ? cover * Mathf.Clamp01(contrast.y) : cover;

        /// <summary>(the blind verdict of 12-17: an even milky veil behind) The shore residue's opening threshold —
        /// the shader's <c>residueThr</c>: from <paramref name="frontOpen"/> (_SurfShoreOpen.x) while fresh to
        /// <paramref name="oldestOpen"/> (never below front) as the freshness falls to 0.</summary>
        public static float ShoreResidueOpenThreshold(float frontOpen, float oldestOpen, float fresh01)
            => Mathf.Lerp(Mathf.Clamp01(frontOpen), Mathf.Max(Mathf.Clamp01(oldestOpen), Mathf.Clamp01(frontOpen)),
                          1f - Mathf.Clamp01(fresh01));

        /// <summary>The shore residue's colour freshness in <paramref name="tones"/> flat steps — the shader's
        /// <c>floor(saturate(wakeFresh) * y + 0.5) / y</c>. Under 1 tone = the smooth walk.</summary>
        public static float ShoreResidueFreshTone(float fresh01, float tones)
            => tones < 1f ? fresh01 : Mathf.Floor(Mathf.Clamp01(fresh01) * tones + 0.5f) / tones;

        /// <summary>
        /// (the beach audit of 12-17, the like-sized bites back every wave) The time the left foam's own churn is frozen
        /// at — the shader's <c>leftCrestT</c>: now less the foam's age (its crest's time), less a period for the carry.
        /// Constant while that foam fades, a new value each wave.
        /// </summary>
        public static float LeftFoamCrestSeconds(float now, float leftFoamAgeSeconds, float periodsBack, float periodSeconds)
            => now - leftFoamAgeSeconds - periodsBack * periodSeconds;

        /// <summary>The left foam's own churn from its two fields — the shader's <c>LeftFoamCrestChurn</c> mix: the fine
        /// field evened like the surf's, plus the broad survival field about its middle at <paramref name="survival"/>.</summary>
        public static float LeftFoamChurnMix01(float fine, float broad, float even, float survival)
            => Mathf.Lerp(fine, 0.5f, Mathf.Clamp01(even)) + (broad - 0.5f) * Mathf.Max(survival, 0f);

        /// <summary>Apply the crest's frozen patch sample before bank erosion and the drain ladder.</summary>
        public static float LeftFoamPatchChurn01(float churn, float field, Vector4 patches)
        {
            if (patches.x <= 0f || patches.z <= 0f) return churn;
            float shift = (field - 0.5f) * patches.x;
            return Mathf.Clamp01(churn + shift - Mathf.Max(shift, 0f) * churn);
        }

        /// <summary>Share of the patch field in the ageing sheet. The deposit uses the full share.</summary>
        public static float ShoreDrainShare01(float fresh, Vector4 patches)
            => patches.z > 0f ? Mathf.Clamp01(patches.y) * (1f - fresh) : 0f;

        public static float ShoreDrainField01(float original, float field, float fresh, float breaking, float localFresh,
                                              float tones, float even, Vector4 patches)
        {
            if (patches.z <= 0f || patches.y <= 0f) return original;
            float deposited = ShoreDepositShare01(localFresh, tones);
            float heldFresh = Mathf.Max(fresh, deposited) * breaking * Mathf.Clamp01(localFresh);
            return Mathf.Lerp(original, Mathf.Lerp(field, 0.5f, heldFresh * Mathf.Clamp01(even)), patches.y);
        }

        public static float ShoreDrainCut(float cut, float oldest, float breaking, Vector4 patches)
            => patches.z > 0f && patches.y > 0f
                ? Mathf.Max(cut, Mathf.Clamp01(oldest) * (1f - breaking) * Mathf.Clamp01(patches.y)) : cut;

        public static float ShoreDrainRimDepth(float gateDepth, float slope, float floor, float metres)
            => Mathf.Max(gateDepth - Mathf.Max(slope, Mathf.Clamp01(floor)) * metres, 1e-3f);

        static float HlslSmoothStep(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        /// <summary>
        /// (owner judge pass 2026-08-01) The FLOOR under the local seabed slope the shore cosmetics scale by —
        /// the shader's <c>max(shoreSlopeRaw, _ShoreSlopeFloor)</c>.
        ///
        /// <para>The 2026-07-23 swirl fix scaled the fringe/swash depth offsets by the local slope so the
        /// authored amplitudes read as CONTOUR metres on any coast. Correct — but it assumed a slope that is
        /// always measurably non-zero. On the sandbar flats the 8-bit height map is literally flat across whole
        /// texel runs, so the central difference returns 0 and the swash was multiplied to nothing, precisely
        /// where the owner was standing when he said he could not see it. Flooring the slope makes a flat beach
        /// behave like a flat beach — long, low run-up — instead of a dead one, while every slope at or above
        /// the floor is returned unchanged (which is why the swirl guard's 0.18 m/m reference coast is
        /// untouched by the shipped 0.15 floor).</para>
        ///
        /// <para><b>⚠️ The SWASH only.</b> The fringe NOISE deliberately keeps the raw, unfloored slope. That
        /// term is what painted the 2026-07-23 worm tongues, and on a near-flat bar a floored slope is exactly
        /// the licence to paint them again. The swash can be floored safely because it is a coherent travelling
        /// sine — it reads as a wash, never as a swirl. The foam-edge LINES the floor might otherwise have been
        /// asked to hide are killed by <see cref="FoamEdgeDither"/> instead, which addresses their actual cause
        /// (texture quantization) rather than drowning them in noise.</para>
        /// </summary>
        public static float ShoreCosmeticSlope(float rawSlope, float slopeFloor)
        {
            return Mathf.Max(Mathf.Clamp01(rawSlope), Mathf.Clamp01(slopeFloor));
        }

        /// <summary>
        /// (owner judge pass 2026-08-01) The Bayer offset applied to the foam band's iso-contour — the shader's
        /// <c>(bay − 0.5) · _FoamEdgeDither</c>.
        ///
        /// <para><b>Why the band drew LINES.</b> <c>foamEdge</c> is an iso-contour of a depth descended from the
        /// seabed height TEXTURE: 8 bits over a −4…+6 m range = 3.91 cm per code, bilinear at ~2 px/m. Where the
        /// seabed is near-flat one code step spans METRES of ground, so an entire texel row crosses the
        /// smoothstep at the same instant and the edge snaps to the texture lattice — a straight, axis-aligned
        /// line that foam noise cannot hide, because that noise rides ON the contour rather than across it.
        /// Offsetting the contour per world-locked Bayer cell scatters the crossing depth across the row.</para>
        ///
        /// <para>The natural dither size is about half a height code; <c>WaterShoreBandAndSwashTests</c> pins
        /// that the shipped amount is at least that and that a whole flat texel row no longer crosses
        /// together.</para>
        /// </summary>
        public static float FoamEdgeDither(float bayer01, float ditherMeters)
        {
            return (bayer01 - 0.5f) * ditherMeters;
        }

        /// <summary>
        /// (2026-11-26, the Whelps shelf sheets) The DEPTH the shore foam band spans, the shader's
        /// <c>foamBandDepth</c>. <c>_FoamWidth</c> is metres of water depth, so the band's width on the ground is
        /// depth / slope: on a near-flat shelf a 0.45 m band became a sheet tens of metres across. With
        /// <paramref name="maxGroundMetres"/> &gt; 0 the depth is capped at that many plan metres times the local
        /// painted slope (<paramref name="shoreSlope01"/>, the shader's saturated <c>SeabedSlopeMag</c>), floored at
        /// <paramref name="slopeFloor"/> so a flat texel run keeps a thin line. A coast steep enough that
        /// width / slope is already inside the cap keeps its band exactly; 0 = the old depth-only band.
        /// </summary>
        public static float FoamBandDepth(float foamWidth, float maxGroundMetres, float shoreSlope01, float slopeFloor)
        {
            float depth = Mathf.Max(foamWidth, 1e-3f);
            if (maxGroundMetres > 0f)
                depth = Mathf.Max(Mathf.Min(depth, maxGroundMetres * Mathf.Max(shoreSlope01, Mathf.Clamp01(slopeFloor))), 1e-3f);
            return depth;
        }

        // ==== Living foam: the SOFT-THRESHOLD (merge/separate) twin — pure mirror of the shader ==============
        // The shader's whitecaps + foam-fringe used to mask the foam with a HARD step() on a single ValueNoise
        // that only TRANSLATED — a fixed-shape sliding stamp, the "repeating pattern, shapes never change" the
        // owner saw. The fix turns the mask into a smoothstep around a threshold on an EVOLVING field
        // (EvolvingField, GPU-only). The EVOLUTION itself is value-noise on the GPU and isn't unit-testable
        // headless, but the SOFT-THRESHOLD math — the part that produces the metaball MERGE/SEPARATE behaviour —
        // is a pure function mirrored here so the mechanism is guarded without opening Unity. NOT pushed to the
        // material; the shader owns the live field. col.rgb/col.a foam dressing only — drives no sim (P1, rule 5).

        /// <summary>
        /// Smoothstep with explicit edges (the HLSL <c>smoothstep(edge0, edge1, x)</c>): 0 below
        /// <paramref name="edge0"/>, 1 above <paramref name="edge1"/>, an ease-in-out (3t²−2t³) between. If the
        /// edges are equal/inverted it degrades to a hard step at the edge (guarded, no divide-by-zero).
        /// </summary>
        public static float Smoothstep(float edge0, float edge1, float x)
        {
            float denom = edge1 - edge0;
            if (Mathf.Abs(denom) < 1e-6f) return x < edge0 ? 0f : 1f;
            float t = Mathf.Clamp01((x - edge0) / denom);
            return Smoothstep01(t);
        }

        /// <summary>
        /// The foam SOFT-THRESHOLD the shader applies to its evolving foam field —
        /// <c>smoothstep(threshold − softness, threshold + softness, field)</c>. This is the metaball mechanism:
        /// because it is a SOFT band (not a hard <c>step</c>), when two field maxima grow toward each other the
        /// rising valley between them crosses <c>threshold − softness</c> and the foam blobs MERGE; when the field
        /// dips below between them they SEPARATE; and a maximum rising through / falling back across the band
        /// fades the blob in / out. Monotonic non-decreasing in <paramref name="field"/>; returns a 0..1 coverage.
        /// <paramref name="softness"/> is floored so a zero softness still yields a (near-hard) finite edge.
        /// </summary>
        public static float FoamSoftThreshold(float field, float threshold, float softness)
        {
            float soft = Mathf.Max(softness, 1e-3f);
            return Smoothstep(threshold - soft, threshold + soft, field);
        }
    }
}
