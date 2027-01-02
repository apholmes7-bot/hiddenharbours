using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// ONE caster's state for the lamp-shadow system — everything the shadow shader needs to draw
    /// its silhouette: where its feet are, the world rect its image fills, and the silhouette
    /// source (a sprite sheet + the cell's uv rect, or a mesh hull whose pixels sit in the feature's
    /// resolved screen texture). A plain value type: no scene, no GPU, so the packing is testable.
    /// </summary>
    public struct LampShadowCasterState
    {
        /// <summary>World ground-contact point — the pivot, the feet (ADR 0026).</summary>
        public Vector2 Foot;
        /// <summary>World AABB of the caster's UNSHEARED image (the sprite cell / the hull's overlay quad).</summary>
        public Vector2 RectMin, RectMax;
        /// <summary>Sprite path: the caster's sheet. Null for a hull.</summary>
        public Texture Sheet;
        /// <summary>Sprite path: the cell's uv rect as (u0, v0, du, dv) — see <see cref="LampShadowMath.SpriteUvRect"/>.</summary>
        public Vector4 UvRect;
        /// <summary>Hull path: the mesh hull whose id block marks her pixels. Null for a sprite.</summary>
        public IsoFacetHullRenderer Hull;

        public bool IsHull => Hull != null;
        public bool IsValid => RectMax.x > RectMin.x && RectMax.y > RectMin.y && (Hull != null || Sheet != null);
    }

    /// <summary>Anything that throws a lamp shadow. <see cref="SpriteShadow"/> (every sun caster)
    /// and <see cref="HullLampShadowCaster"/> (every mesh hull) implement it.</summary>
    public interface ILampShadowCaster
    {
        /// <summary>This caster's state right now; <c>false</c> when it has nothing to cast with.</summary>
        bool TryGetLampShadowCaster(out LampShadowCasterState state);
    }

    /// <summary>
    /// <b>The lamps cast shadows</b> (ADR 0016, lights PR B) — the second half of the owner's
    /// sentence: <i>"the spotlights and headlights need to put shadows ... the light needs to
    /// affect the environment, create shadows."</i>
    ///
    /// <para><b>What it does.</b> Every <see cref="SceneLight"/> registers here on enable; so does
    /// every caster (each sun-shadow caster, each mesh hull). On a throttled tick the system pairs
    /// every live, night-gated lamp with every caster inside its range, scores each pair by the
    /// shadow it would draw (intensity × falloff at the feet), keeps each caster's strongest K and
    /// then the strongest pairs up to the pool budget, fading those at the edge of either cut, and
    /// gives each pair one pooled quad drawn with
    /// <c>HiddenHarbours/LampShadow</c>: the caster's own silhouette, sheared AWAY from that lamp
    /// through the caster's feet, by a length that grows with the caster's distance from the lamp
    /// and shrinks with the lamp's height (<see cref="LampShadowMath"/>), at an alpha that is the
    /// lamp's own falloff at the feet — so a shadow is exactly as strong as the light it blocks,
    /// feathers out with the beam's edge, and vanishes with the beam. The pose follows every frame
    /// (a beam sweeps, a boat sails); only the pairing is throttled.</para>
    ///
    /// <para><b>Where it draws, and why (the sorting law).</b> A lamp's light is ADDED after ADR
    /// 0013's whole-frame multiply — the glow quads at <see cref="SceneLight.MaxSortingOrder"/>, the
    /// water beam inside the water shader — so a shadow must come AFTER the glow or it darkens
    /// nothing the night did not already crush. The pooled quads sort at that same ceiling order
    /// (there is no order above it; the field is 16-bit) and win the tie by DEPTH: the 2D renderer
    /// breaks equal orders back-to-front along the view axis, so a quad pinned
    /// <see cref="ShadowDepthOffset"/> in front of the camera — nearer than a light quad's
    /// <see cref="SceneLight.DefaultCameraDepthOffset"/>, farther than the overlay's
    /// <see cref="DayNightController.OverlayNearOffset"/> — draws after every glow. The three
    /// constants are pinned in that order by a test. The shader then MULTIPLIES the frame down
    /// (never a second illumination model — ADR 0016's additive glow stays the glow, the water's
    /// relief stays the water's).</para>
    ///
    /// <para><b>Budget (rule 7).</b> <see cref="LampShadowProfile.MaxShadows"/> quads (48 shipped),
    /// one shared mesh, two shared materials, one property block, no per-frame allocation. The
    /// pairing scan is O(lamps × casters) at <see cref="LampShadowProfile.RefreshHz"/>: St Peters
    /// today is six lamps against ~1,000 casters, six thousand squared distances ten times a
    /// second. Past the pool the strongest lamp-to-caster pairs win.</para>
    ///
    /// <para><b>Determinism and seams (rules 4, 5).</b> Visual-only: a shadow is a pure function of
    /// the published day/night tint, the lamps' state and the casters' state; nothing is saved. It
    /// references only Art types; casters and lamps reach it through this file's own interface and
    /// <see cref="SceneLight"/>. Self-installing on the <see cref="WaterLightBridge"/> pattern.
    /// <see cref="PublishFrame"/> is public so a fixture can drive one deterministic frame with its
    /// own camera and no play session.</para>
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(50)]   // after the hulls (-110), the lamps (-105) and the lights (0) have posed
    public sealed class LampShadowSystem : MonoBehaviour
    {
        /// <summary>
        /// Metres in front of the camera the shadow quads are pinned. Strictly between the day/night
        /// overlay's <see cref="DayNightController.OverlayNearOffset"/> (which must draw first —
        /// though its lower order already guarantees that) and a light quad's
        /// <see cref="SceneLight.DefaultCameraDepthOffset"/>: at an equal sorting order the 2D
        /// renderer draws the NEARER last, and this is what puts the shadow over the glow.
        /// </summary>
        public const float ShadowDepthOffset = 0.06f;

        /// <summary>Resources/LampShadowProfile.asset — the owner's tunables (optional; defaults otherwise).</summary>
        public const string ProfileResourcePath = "LampShadowProfile";
        /// <summary>Resources/LampShadow.mat — the sprite-silhouette variant.</summary>
        public const string SpriteMaterialPath = "LampShadow";
        /// <summary>Resources/LampShadowHull.mat — the mesh-hull variant (<see cref="HullKeyword"/> on).</summary>
        public const string HullMaterialPath = "LampShadowHull";
        public const string ShaderName = "HiddenHarbours/LampShadow";
        public const string HullKeyword = "HH_LAMP_SHADOW_HULL";

        /// <summary>
        /// The tint luminance at/above which the day/night cycle counts as RUNNING — mirrors the
        /// additive-light shader's <c>step(0.02, lum)</c>, so a shadow gates exactly as its lamp does
        /// (and, like the lamp, shows in edit mode / a bare art scene through the gate fallback).
        /// </summary>
        public const float CycleActiveLuminance = 0.02f;

        private static readonly int IdDayNightTint    = Shader.PropertyToID("_DayNightTint");
        private static readonly int IdMainTex         = Shader.PropertyToID("_MainTex");
        private static readonly int IdShadowColor     = Shader.PropertyToID("_ShadowColor");
        private static readonly int IdShadowDir       = Shader.PropertyToID("_ShadowDir");
        private static readonly int IdShadowFoot      = Shader.PropertyToID("_ShadowFoot");
        private static readonly int IdSpriteRectWorld = Shader.PropertyToID("_SpriteRectWorld");
        private static readonly int IdRoomCut         = Shader.PropertyToID("_RoomCut");
        private static readonly int IdRoomCutRect     = Shader.PropertyToID("_RoomCutRect");
        private static readonly int IdRoomCutUv       = Shader.PropertyToID("_RoomCutUv");
        private static readonly int IdRoomCutTex      = Shader.PropertyToID("_RoomCutTex");
        private static readonly int IdSpriteRectUV    = Shader.PropertyToID("_SpriteRectUV");
        private static readonly int IdHullIds         = Shader.PropertyToID("_HullIds");

        // The live lamps and casters. Static so a component registers from its own OnEnable without
        // finding the host (the WaterLightBridge shape). The set is the membership test; the list is
        // the deterministic iteration order.
        private static readonly List<SceneLight> Lights = new List<SceneLight>(16);
        private static readonly List<ILampShadowCaster> Casters = new List<ILampShadowCaster>(1024);
        private static readonly HashSet<ILampShadowCaster> CasterSet = new HashSet<ILampShadowCaster>();
        private static LampShadowSystem s_Instance;
        private static Mesh s_UnitQuad;
        private static Texture2D s_White;
        private static Material s_FallbackSprite, s_FallbackHull;

        private struct Slot
        {
            public Transform T;
            public MeshRenderer Renderer;
            public SortingGroup Group;
            public SceneLight Light;
            public ILampShadowCaster Caster;
            public bool HullMaterial;
            /// <summary>The score of this caster's strongest lamp past its K (0 = none turned away).</summary>
            public float CasterCut;
            public float Score;
            /// <summary>Chosen at the last pairing; a slot that is not fades out and is given back.</summary>
            public bool Wanted;
            /// <summary>Its share of its own strength, 0..1, moving toward its place in the budget.</summary>
            public float Weight;
        }

        private struct Pair
        {
            public SceneLight Light;
            public ILampShadowCaster Caster;
            public float Score;
            public float CasterCut;
        }

        /// <summary>The most lamps one caster may ever be thrown by (the profile's K is clamped to it).</summary>
        public const int MaxShadowsPerCasterCap = 8;

        private Slot[] _slots = System.Array.Empty<Slot>();
        /// <summary>The strongest pairs, best first, sized one past the pool: the extra entry is the cut.</summary>
        private Pair[] _chosen = System.Array.Empty<Pair>();
        private float _globalCut;
        private LampShadowCasterState[] _casterScratch = System.Array.Empty<LampShadowCasterState>();

        // This tick's live lamps, gathered once so the caster loop reads arrays, not lamps.
        private SceneLight[] _liveLight = System.Array.Empty<SceneLight>();
        private Vector2[] _liveLamp = System.Array.Empty<Vector2>();
        private float[] _liveGate = System.Array.Empty<float>();
        private float[] _liveReachSq = System.Array.Empty<float>();
        private Transform[] _liveCarrier = System.Array.Empty<Transform>();
        // One caster's strongest K + 1 lamps, best first (the extra one is its cut).
        private readonly SceneLight[] _topLight = new SceneLight[MaxShadowsPerCasterCap + 1];
        private readonly float[] _topScore = new float[MaxShadowsPerCasterCap + 1];

        /// <summary>
        /// Each scratch caster's own <see cref="Transform"/>, gathered in the same pass — the CARRIER rule
        /// in <see cref="Select"/> needs it, and an interface reference does not carry one.
        /// </summary>
        private Transform[] _casterCarrier = System.Array.Empty<Transform>();

        /// <summary>
        /// This tick's casters indexed BY their transform, so the carrier walk below can ask "is this
        /// ancestor a caster?" without scanning six hundred of them per lamp. Reused and cleared, never
        /// reallocated. (Two casters on one transform keep the first; nothing in the game does that, and
        /// the rule only needs to find A carrier, not every component on it.)
        /// </summary>
        private readonly Dictionary<Transform, int> _casterByTransform = new Dictionary<Transform, int>(1024);
        private int _active;
        private MaterialPropertyBlock _mpb;
        private Material _spriteMaterial, _hullMaterial;
        private LampShadowProfile _profile;
        private float _timer;

        // ---- public surface ----------------------------------------------------------------------

        /// <summary>The live system (null before install / in a bare edit-mode scene).</summary>
        public static LampShadowSystem Instance => s_Instance;
        /// <summary>How many lamps are registered right now. Diagnostics and tests.</summary>
        public static int LiveLightCount => Lights.Count;

        /// <summary>
        /// <b>Every registered lamp, as the ONE registry the lamp systems share.</b> A lamp registers here
        /// from <see cref="SceneLight.OnEnable"/> and leaves from its <c>OnDisable</c>, so this list is
        /// already the answer to "which lamps are live" — and <see cref="LampPoolSystem"/> reads it rather
        /// than keeping a second one.
        ///
        /// <para><b>⚠ Why not a second registry.</b> Two lists mean two registration points, and the second
        /// one is the one somebody forgets to unregister from: a lamp that goes dark in the shadow system
        /// and stays lit in the pool system is a bug nobody would look for. It also means the SHADOW a lamp
        /// throws and the POOL it throws can never disagree about which lamps exist — which matters here
        /// more than usual, because the two are halves of one picture (a shadow is the ABSENCE of the pool).
        /// </para>
        ///
        /// <para>Read-only by contract: registration goes through <see cref="RegisterLight"/>. Exposed as
        /// the concrete list rather than copied, because this is read every frame by the pooling loop and
        /// rule 7 does not allow an allocation there.</para>
        /// </summary>
        public static IReadOnlyList<SceneLight> LiveLights => Lights;
        /// <summary>How many casters are registered right now. Diagnostics and tests.</summary>
        public static int LiveCasterCount => Casters.Count;

        /// <summary>How many shadows the last pairing chose (≤ the pool). The budget plate's number.</summary>
        public int ActiveShadowCount => _active;
        /// <summary>The pool size actually built (the profile's MaxShadows once the pool exists).</summary>
        public int PoolSize => _slots.Length;

        /// <summary>The profile in force — Resources/LampShadowProfile, else the built-in default. Settable for tests.</summary>
        public LampShadowProfile Profile
        {
            get => EnsureProfile();
            set => _profile = value;
        }

        /// <summary>Register a lamp (from its <c>OnEnable</c>). Ignores nulls and duplicates.</summary>
        public static void RegisterLight(SceneLight light)
        {
            if (light == null || Lights.Contains(light)) return;
            Lights.Add(light);
        }

        /// <summary>Unregister a lamp (from its <c>OnDisable</c>), so a dead lamp throws nothing.</summary>
        public static void UnregisterLight(SceneLight light)
        {
            if (light == null) return;
            Lights.Remove(light);
        }

        /// <summary>Register a caster (from its <c>OnEnable</c>). Ignores nulls and duplicates.</summary>
        public static void RegisterCaster(ILampShadowCaster caster)
        {
            if (caster == null || !CasterSet.Add(caster)) return;
            Casters.Add(caster);
        }

        /// <summary>Unregister a caster (from its <c>OnDisable</c>).</summary>
        public static void UnregisterCaster(ILampShadowCaster caster)
        {
            if (caster == null || !CasterSet.Remove(caster)) return;
            Casters.Remove(caster);
        }

        /// <summary>Empty both registries. For fixtures only — a test must not inherit another's lamps.</summary>
        public static void ClearRegistries()
        {
            Lights.Clear();
            Casters.Clear();
            CasterSet.Clear();
        }

        /// <summary>The pooled renderer in slot <paramref name="i"/> (null before the pool exists). Tests.</summary>
        public MeshRenderer SlotRenderer(int i) => i >= 0 && i < _slots.Length ? _slots[i].Renderer : null;
        /// <summary>The lamp slot <paramref name="i"/> is drawing for (null when the slot is idle). Tests.</summary>
        public SceneLight SlotLight(int i) => i >= 0 && i < _active ? _slots[i].Light : null;
        /// <summary>The caster slot <paramref name="i"/> is drawing (null when the slot is idle). Tests.</summary>
        public ILampShadowCaster SlotCaster(int i) => i >= 0 && i < _active ? _slots[i].Caster : null;
        /// <summary>Is slot <paramref name="i"/> drawing with the hull-silhouette material? Tests.</summary>
        public bool SlotIsHull(int i) => i >= 0 && i < _slots.Length && _slots[i].HullMaterial;
        /// <summary>The score slot <paramref name="i"/> was chosen at (0 when idle). Tests and the budget plate.</summary>
        public float SlotScore(int i) => i >= 0 && i < _active ? _slots[i].Score : 0f;
        /// <summary>The strongest score the pool turned away at the last pairing (0 = nothing). Tests.</summary>
        public float GlobalCut => _globalCut;

        // ---- lifecycle ---------------------------------------------------------------------------

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            // "Enter Play Mode without domain reload" keeps statics: start every session empty so a
            // previous session's destroyed lamps and casters cannot hold pairs.
            ClearRegistries();
            var host = new GameObject("LampShadowSystem") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
            host.AddComponent<LampShadowSystem>();
        }

        private void Awake() => s_Instance = this;

        private void OnEnable()
        {
            if (s_Instance == null) s_Instance = this;
            _timer = 0f;
        }

        private void OnDisable()
        {
            DisableAll();
            if (s_Instance == this) s_Instance = null;
        }

        private void LateUpdate()
        {
            LampShadowProfile p = EnsureProfile();
            // Unscaled, as LampPoolSystem: the shadows follow the camera even while the game's clock is paused.
            _timer -= Time.unscaledDeltaTime;
            bool reselect = _timer <= 0f;
            if (reselect) _timer = p.RefreshHz > 0f ? 1f / p.RefreshHz : 0.1f;
            Step(ResolveCamera(), reselect, Time.unscaledDeltaTime);
        }

        /// <summary>
        /// One frame of the system: (re)pair lamps with casters when <paramref name="reselect"/>,
        /// then pose every chosen shadow against <paramref name="camera"/>. Public so a fixture can
        /// drive a deterministic frame without a play session: it has no hand-over, every shadow jumps to its strength.
        /// </summary>
        public void PublishFrame(Camera camera, bool reselect = true) => Step(camera, reselect, -1f);

        /// <summary>One frame, the hand-over advanced by <paramref name="fadeDeltaSeconds"/> (negative = none, the fixture's frame).</summary>
        internal void Step(Camera camera, bool reselect, float fadeDeltaSeconds)
        {
            EnsureProfile();
            EnsureMaterials();
            EnsurePool();
            _mpb ??= new MaterialPropertyBlock();
            bool snap = fadeDeltaSeconds < 0f || _profile.PoolHandOverSeconds <= 0f;
            if (reselect) Select(camera, snap);
            Pose(camera, snap ? 1f : fadeDeltaSeconds / _profile.PoolHandOverSeconds);
        }

        /// <summary>Stand every shadow down (a stopped session, a disabled system, strength 0).</summary>
        public void DisableAll()
        {
            _active = 0;
            _globalCut = 0f;
            for (int i = 0; i < _slots.Length; i++) SetEnabled(ref _slots[i], false);
        }

        /// <summary>Give slot <paramref name="i"/> back: the last one in use takes its place, so the used slots stay together.</summary>
        private void Release(int i)
        {
            SetEnabled(ref _slots[i], false);
            _slots[i].Light = null;
            _slots[i].Caster = null;
            _active--;
            if (i != _active) (_slots[i], _slots[_active]) = (_slots[_active], _slots[i]);
        }

        // ---- the pairing (throttled) -------------------------------------------------------------

        private void Select(Camera camera, bool atOnce)
        {
            LampShadowProfile p = _profile;
            _globalCut = 0f;
            if (atOnce || p.Strength <= 0f) _active = 0;
            for (int i = 0; i < _active; i++) _slots[i].Wanted = false;
            if (p.Strength <= 0f || Lights.Count == 0 || Casters.Count == 0) return;

            // Gather every caster's state ONCE per tick; each lamp then reads the scratch, not the
            // caster — a thousand casters against six lamps must not cost six thousand bounds reads.
            int casterCount = Casters.Count;
            if (_casterScratch.Length < casterCount)
            {
                _casterScratch = new LampShadowCasterState[Mathf.NextPowerOfTwo(casterCount)];
                _casterCarrier = new Transform[_casterScratch.Length];
            }
            // ⚠️ EVERY TICK. The index it stores is into THIS tick's caster list, and the keys are
            // transforms that may since have been destroyed: kept across a tick it would both resurrect
            // dead objects as dictionary keys and hand the carrier walk an index pointing at a different
            // caster than the one it matched — excluding the wrong silhouette, which is silent.
            _casterByTransform.Clear();
            for (int i = 0; i < casterCount; i++)
            {
                ILampShadowCaster caster = Casters[i];
                // An interface reference cannot see Unity's fake null; ask the object itself.
                if (caster == null || (caster is Object uo && uo == null) ||
                    !caster.TryGetLampShadowCaster(out LampShadowCasterState state))
                    state = default;
                // Art lying on the ground (a track drawn down the screen from its pivot) throws nothing: its
                // half below the feet folded back across the lamp — the trolley line's wedge in the headlamp
                // pool, 2026-11-25. Stays in the carrier map below; it only stops being a candidate.
                if (LampShadowMath.LiesOnTheGround(state, p.GroundArtBelowFootFraction)) state = default;
                _casterScratch[i] = state;
                Transform ct = caster is Component c ? c.transform : null;
                _casterCarrier[i] = ct;
                if (ct != null && !_casterByTransform.ContainsKey(ct)) _casterByTransform[ct] = i;
            }

            Color tint = Shader.GetGlobalColor(IdDayNightTint);
            float luma = LightMath.Luminance(tint);
            bool cycleActive = luma >= CycleActiveLuminance;

            // The live lamps, once: origin, gate, reach and carrier, read by every caster below.
            int lightCount = Lights.Count;
            if (_liveLight.Length < lightCount)
            {
                int n = Mathf.NextPowerOfTwo(lightCount);
                _liveLight = new SceneLight[n];
                _liveLamp = new Vector2[n];
                _liveGate = new float[n];
                _liveReachSq = new float[n];
                _liveCarrier = new Transform[n];
            }
            // As the pools (LampPoolSystem): what cannot be seen takes no slot, so a town of three hundred lamps
            // spends its slots on the shadows in frame. Asked of the SHADOW and not of the lamp: a tree beside a lamp
            // just off the screen throws one that runs far past the lamp's own light.
            bool cull = p.PoolsOnlyInView && camera != null && camera.orthographic;
            Vector2 eye = cull ? (Vector2)camera.transform.position : Vector2.zero;
            Vector2 half = cull ? new Vector2(camera.orthographicSize * camera.aspect, camera.orthographicSize) + Vector2.one * p.ShadowViewMarginMetres : Vector2.zero;
            int live = 0;
            for (int li = 0; li < lightCount; li++)
            {
                SceneLight light = Lights[li];
                if (!LightIsLive(light, luma, cycleActive, out float gate)) continue;
                // ⭐ THE CARRIER: a lamp never throws the silhouette of a caster it is MOUNTED ON.
                //
                // Until the land lamp posts (LampPosts) there was no such caster — every lamp in the game
                // was somewhere else from every caster, so the case could not arise. A lamp POST carries
                // both a SceneLight and a SpriteShadow on ONE GameObject, and its lamp-to-feet distance is
                // therefore just the light's own origin offset: ~0.2 m, the smallest distance anywhere in
                // the scene. Insert() keeps the nearest pairs GLOBALLY, so without this rule every post
                // sorts to the very front of the pool and spends one of the profile's MaxShadows slots
                // throwing a stub of itself at its own foot — nine posts would take nine of twenty-four
                // slots away from the bollards and hulls the lamps were placed to reveal.
                //
                // ⭐ THE CARRIER IS THE NEAREST CASTER AT OR ABOVE THE LAMP, which is both mountings at once.
                // PR 2 could compare the light's own GameObject and stop, because a lamp POST carries its
                // light and its SpriteShadow on one object. The walker does not: her headlamp hangs off a
                // child so it can turn with her face, and her SpriteShadow is on the root — so the exact
                // compare saw two different transforms and let her throw her own silhouette down her own
                // beam, from a lamp-to-feet distance of centimetres.
                //
                // ⚠ The walk is BOUNDED at the first caster it finds, and that bound is the whole design.
                // Walking to the scene root instead would sweep up whatever the lamp happens to be parented
                // under — `NineMileCreekDressing/Lamps` and the region root above it — and if anything up
                // there were ever a caster, EVERY caster beneath it would silently stop throwing from that
                // lamp. "Mounted on" means the nearest thing that is a caster, not the hierarchy above it.
                Transform carrier = CarrierCasterOf(light);
                // ⚠️⚠️ PAIRED BY THE LAMP'S REACH, NOT BY ITS BLOOM — and reading the wrong one of those
                // two silently switched every lamp shadow in the game OFF.
                //
                // This line read `light.Range` until 2026-09-04. Range then WAS the pool a lamp lights, so
                // "is this caster inside the light" and "how big is the glow" were the same question and
                // the same number. #733 split them on the owner's ruling: Range became the BLOOM, the size
                // of the lit fitting, and a lantern post's dropped from 3.6 m to 0.14 m. A bollard three
                // and a half metres away is not within fourteen centimetres of anything, so the pairing
                // loop stopped finding it — no error, no warning, and every plate simply came back with no
                // lamp shadows in it. Measured on the St Peters pier: 0 shadow pixels where there had been
                // a bollard's rake.
                //
                // ⭐ The lesson is the general one: when a number stops meaning what it meant, the bug is
                // not where you changed it — it is in every OTHER reader of the old meaning. Grep them.
                // A lamp throws a shadow of whatever stands in the ground it LIGHTS, so the reach is the
                // right number and always was — it simply did not exist under its own name until #733.
                // <see cref="LampPoolSystem"/> reads it for the same reason, which is what makes a
                // lamp's shadow and its pool two halves of one picture rather than two pictures.
                float r = Mathf.Max(ShadowReachOf(light), 1e-4f);
                _liveLight[live] = light;
                _liveLamp[live] = light.WorldOrigin;
                _liveGate[live] = gate;
                _liveReachSq[live] = r * r;
                _liveCarrier[live] = carrier;
                live++;
            }
            if (live == 0) return;

            // ⭐ RANKED BY STRENGTH, NOT DISTANCE (the 2026-11-25 shadow design, option A). Each pair scores
            // the lamp's intensity × its falloff at the caster's feet × the gate (LampShadowMath.PairScore):
            // the shadow a pair would draw, before the strength dial. A caster keeps its strongest K lamps
            // (the profile's MaxShadowsPerCaster), so a figure between two dock lamps throws two shadows and a
            // third lamp behind them spends nothing; the pool then keeps the strongest N of those. The score
            // just past each cut is kept, so the pose can fade a pair that sits at the edge (BudgetFade).
            int k = Mathf.Clamp(p.MaxShadowsPerCaster, 1, MaxShadowsPerCasterCap);
            bool snap = p.PixelSnap;
            float ppu = p.PixelsPerUnit;
            // The roofed rooms the cutaway shows now (Core's list; the buildings are World's). A caster on a shown
            // floor is thrown only by the room's own lamps: see LampShadowMath.ReachesThroughWalls.
            bool anyRoom = ShownRoofedRooms.Count > 0;
            float longest = Mathf.Max(p.MaxLength, p.IndoorMaxLength);
            int count = 0;
            for (int ci = 0; ci < casterCount; ci++)
            {
                ref LampShadowCasterState s = ref _casterScratch[ci];
                if (!s.IsValid) continue;
                if (cull)
                {
                    // The furthest its shadow could fall whatever lamp throws it: most of a town is out of the question here.
                    Vector2 low = s.Foot - s.RectMin, high = s.RectMax - s.Foot;
                    float away = (Mathf.Max(Mathf.Abs(low.x), Mathf.Abs(high.x)) + Mathf.Max(Mathf.Abs(low.y), Mathf.Abs(high.y))) * (1f + longest);
                    if (Mathf.Abs(s.Foot.x - eye.x) > half.x + away || Mathf.Abs(s.Foot.y - eye.y) > half.y + away) continue;
                }
                Vector2 foot = snap ? LampShadowMath.SnapToPixels(s.Foot, ppu) : s.Foot;
                Transform ct = _casterCarrier[ci];
                int inRoom = anyRoom ? -1 : 0;   // -1 = not asked yet: only a lamp in reach pays for the test
                int top = 0;
                for (int li = 0; li < live; li++)
                {
                    // The carrier AND what hangs under it: his silhouette mask is a caster of its own on a child
                    // of his body, and without the descendant check his headlamp threw it down its own beam (a
                    // dark wedge beside the pool facing north, measured 2026-11-25). Only a mounted lamp pays
                    // the walk, and only on the throttled pairing tick.
                    Transform carrier = _liveCarrier[li];
                    if (carrier != null && ct != null && ct.IsChildOf(carrier)) continue;
                    Vector2 lamp = _liveLamp[li];
                    if ((s.Foot - lamp).sqrMagnitude >= _liveReachSq[li]) continue;
                    SceneLight light = _liveLight[li];
                    if (!light.Indoor)
                    {
                        if (inRoom < 0) inRoom = ShownRoofedRooms.AnyCovers(s.Foot) ? 1 : 0;
                        if (!LampShadowMath.ReachesThroughWalls(false, inRoom == 1)) continue;
                    }
                    float score = LampShadowMath.PairScore(light.Intensity, ShapeAtFoot(light, lamp, foot), _liveGate[li]);
                    top = InsertTop(light, score, top, k + 1);
                }
                float casterCut = top > k ? _topScore[k] : 0f;
                int keep = Mathf.Min(top, k);
                for (int j = 0; j < keep; j++)
                {
                    if (cull)
                    {
                        Shape(p, _topLight[j], s, _topLight[j].WorldOrigin, foot, out _, out _, out _, out Vector2 min, out Vector2 max);
                        if (min.x > eye.x + half.x || max.x < eye.x - half.x || min.y > eye.y + half.y || max.y < eye.y - half.y) continue;
                    }
                    count = Insert(_topLight[j], Casters[ci], _topScore[j], casterCut, count);
                }
            }

            int pool = _slots.Length;
            _globalCut = count > pool ? _chosen[pool].Score : 0f;
            count = Mathf.Min(count, pool);
            // A pair that had a slot keeps it and its weight; a new one takes a free slot and fades in, or waits for
            // the next pairing while every slot is busy. The slots stay in the order of their scores, best first.
            int filled = 0;   // the places given out so far: fewer than the pairs looked at once one of them has to wait
            for (int i = 0; i < count; i++)
            {
                ref Pair pair = ref _chosen[i];
                int at = filled;
                while (at < _active && (_slots[at].Light != pair.Light || !ReferenceEquals(_slots[at].Caster, pair.Caster))) at++;
                if (at >= _active)
                {
                    if (_active >= pool) continue;
                    at = _active++;
                    _slots[at].Light = pair.Light;
                    _slots[at].Caster = pair.Caster;
                    _slots[at].Weight = 0f;
                }
                _slots[at].CasterCut = pair.CasterCut;
                _slots[at].Score = pair.Score;
                _slots[at].Wanted = true;
                if (at != filled) (_slots[at], _slots[filled]) = (_slots[filled], _slots[at]);
                filled++;
            }
        }

        /// <summary>Where a caster's shadow from a lamp lies: its direction, its length in heights, and the box round it.</summary>
        private static void Shape(LampShadowProfile p, SceneLight light, in LampShadowCasterState s, Vector2 lamp, Vector2 foot,
                                  out Vector2 dir, out float len, out float lay, out Vector2 bmin, out Vector2 bmax)
        {
            dir = LampShadowMath.ShadowDirection(lamp, foot, light.Shape == SceneLight.LightShape.Radial ? Vector2.down : light.BeamDirection);
            float elevation = LampShadowMath.LampElevation(light.LampHeightMeters, (foot - lamp).magnitude, p.MinLampHeightMeters);
            len = LampShadowMath.ShadowLengthMultiple(elevation, p.LengthAtNoon, p.LengthAtHorizon,
                                                      LampShadowMath.MaxLengthFor(light.Indoor, p.MaxLength, p.IndoorMaxLength));
            // A room's lamp lays its shadow down toward the floor (LampShadowMath.ClampLayDown); 0 elsewhere.
            lay = LampShadowMath.LayDownFor(light.Indoor, p.IndoorLayDown, p.MinShearDenominator);
            len = LampShadowMath.ClampShearFold(dir, len, p.MinShearDenominator, lay);
            LampShadowMath.ShearedBounds(s.RectMin, s.RectMax, foot, dir, len, lay, out bmin, out bmax);
        }

        /// <summary>
        /// The lamp's falloff at a caster's feet, as both the pairing and the pose read it: the reach, the
        /// cone and its feathering, and a tilted lamp's throw (the worn headlamp lights the ground ahead of
        /// his feet, from the lamp on his head, so it throws no shadow across ground nearer than that).
        /// </summary>
        internal static float ShapeAtFoot(SceneLight light, Vector2 lamp, Vector2 foot)
        {
            bool radial = light.Shape == SceneLight.LightShape.Radial;
            float shape = LampShadowMath.LampShapeAtFoot(
                lamp, light.BeamDirection, ShadowReachOf(light), radial ? 180f : light.ConeHalfAngle,
                light.AngularSoftness, light.EdgeSoftness, foot);
            if (light.HasThrow && shape > 0f)
                shape *= LightMath.ThrowGate(foot - lamp, light.BeamDirection,
                                             light.ThrowStartMetres, light.ThrowFullMetres);
            return shape;
        }

        /// <summary>Insertion-sort one lamp into this caster's strongest <paramref name="cap"/>, best first.
        /// A tie keeps the lamp registered first, so the choice is deterministic.</summary>
        private int InsertTop(SceneLight light, float score, int count, int cap)
        {
            int at = count;
            while (at > 0 && _topScore[at - 1] < score) at--;
            if (at >= cap) return count;
            for (int j = Mathf.Min(count, cap - 1); j > at; j--)
            {
                _topLight[j] = _topLight[j - 1];
                _topScore[j] = _topScore[j - 1];
            }
            _topLight[at] = light;
            _topScore[at] = score;
            return Mathf.Min(count + 1, cap);
        }

        /// <summary>
        /// The transform of the caster this lamp is MOUNTED ON: the nearest caster at or above the light in
        /// the hierarchy, or null if the lamp is mounted on nothing that casts (every placed lamp but the
        /// walker's two). Bounded at the first hit — see the note at the call site for why the alternative
        /// is a trap.
        /// </summary>
        private Transform CarrierCasterOf(SceneLight light)
        {
            for (Transform t = light.transform; t != null; t = t.parent)
                if (_casterByTransform.ContainsKey(t)) return t;
            return null;
        }

        /// <summary>
        /// Insertion-sort a pair into the strongest slots by score, best first, and return the new count.
        /// The array is one longer than the pool, so the strongest pair the pool turns away is kept as its
        /// cut. O(N) with N = the pool size, allocation-free. A tie keeps the pair seen first.
        /// </summary>
        private int Insert(SceneLight light, ILampShadowCaster caster, float score, float casterCut, int count)
        {
            int cap = _chosen.Length;
            int at = count;
            while (at > 0 && _chosen[at - 1].Score < score) at--;
            if (at >= cap) return count;
            for (int j = Mathf.Min(count, cap - 1); j > at; j--) _chosen[j] = _chosen[j - 1];
            _chosen[at] = new Pair { Light = light, Caster = caster, Score = score, CasterCut = casterCut };
            return Mathf.Min(count + 1, cap);
        }

        /// <summary>
        /// Is this lamp throwing shadows right now? Enabled, opted in, lit, and open at the night
        /// gate — the SAME gate the additive shader applies (<see cref="LightMath.NightGateWithFallback"/>),
        /// so the shadow and its glow fade together at dawn and are both absent at noon.
        /// </summary>
        /// <summary>
        /// How far this lamp throws shadows: its <see cref="SceneLight.ReachMetres"/> — the ground it
        /// lights — falling back to <see cref="SceneLight.Range"/> for a light that has never published a
        /// reach. The fallback is what keeps a bare hand-placed <c>SceneLight</c> behaving exactly as it did
        /// before the split, and it is safe because a light with no reach has no pool either: for such a
        /// light the two numbers still mean the one thing they always meant.
        /// </summary>
        internal static float ShadowReachOf(SceneLight light) =>
            light == null ? 0f : (light.ReachMetres > 0f ? light.ReachMetres : light.Range);

        private static bool LightIsLive(SceneLight light, float tintLuminance, bool cycleActive, out float gate)
        {
            gate = 0f;
            if (light == null || !light.isActiveAndEnabled || !light.CastsShadows) return false;
            if (light.Intensity <= 0f) return false;
            gate = light.NightGateNow(tintLuminance, cycleActive);
            return gate > 0f;
        }

        // ---- the pose (every frame) --------------------------------------------------------------

        private void Pose(Camera camera, float weightStep)
        {
            LampShadowProfile p = _profile;
            float z = PinnedDepth(camera);
            Color tint = Shader.GetGlobalColor(IdDayNightTint);
            float luma = LightMath.Luminance(tint);
            bool cycleActive = luma >= CycleActiveLuminance;
            Color shadowColor = p.ShadowColor;

            for (int i = 0; i < _slots.Length; i++)
            {
                ref Slot slot = ref _slots[i];
                if (i >= _active) { SetEnabled(ref slot, false); continue; }

                SceneLight light = slot.Light;
                ILampShadowCaster caster = slot.Caster;
                if (!slot.Wanted && slot.Weight <= 0f) { Release(i--); continue; }
                if (!LightIsLive(light, luma, cycleActive, out float gate) ||
                    caster == null || (caster is Object uo && uo == null) ||
                    !caster.TryGetLampShadowCaster(out LampShadowCasterState s) || !s.IsValid)
                {
                    slot.Weight = 0f;
                    SetEnabled(ref slot, false);
                    continue;
                }

                Vector2 lamp = light.WorldOrigin;
                Vector2 foot = p.PixelSnap ? LampShadowMath.SnapToPixels(s.Foot, p.PixelsPerUnit) : s.Foot;
                float shape = ShapeAtFoot(light, lamp, foot);
                float alpha = LampShadowMath.ShadowAlpha(
                    p.Strength, shape, gate, LampShadowMath.IntensityShare(light.Intensity))
                    * LampShadowMath.StrengthFor(light.Indoor, p.IndoorShadowStrength);
                // The eased edge: a pair near the strongest one the pool (or its caster's K) turned away
                // fades toward nothing, read against the LIVE score so it eases between the pairing ticks.
                float place = slot.Wanted ? 1f : 0f;
                if (slot.Wanted && (_globalCut > 0f || slot.CasterCut > 0f))
                {
                    float score = LampShadowMath.PairScore(light.Intensity, shape, gate);
                    place = LampShadowMath.BudgetFade(score, _globalCut, p.BudgetFadeWidth)
                          * LampShadowMath.BudgetFade(score, slot.CasterCut, p.BudgetFadeWidth);
                }
                // The cuts themselves move when the view does, so the place is walked to, never jumped to.
                slot.Weight = Mathf.MoveTowards(slot.Weight, place, weightStep);
                alpha *= slot.Weight;
                if (alpha <= 0f) { SetEnabled(ref slot, false); continue; }

                Shape(p, light, s, lamp, foot, out Vector2 dir, out float len, out float lay, out Vector2 bmin, out Vector2 bmax);
                if (p.PixelSnap)
                {
                    // Floor the corner and ceil the far edge to the grid so the quad always covers the
                    // whole sheared image; the ANCHOR (the feet) is what pixel-snaps the shadow itself.
                    float ppu = Mathf.Max(p.PixelsPerUnit, 1e-3f);
                    bmin = new Vector2(Mathf.Floor(bmin.x * ppu) / ppu, Mathf.Floor(bmin.y * ppu) / ppu);
                    bmax = new Vector2(Mathf.Ceil(bmax.x * ppu) / ppu, Mathf.Ceil(bmax.y * ppu) / ppu);
                }
                Vector2 size = bmax - bmin;
                if (size.x <= 1e-4f || size.y <= 1e-4f) { SetEnabled(ref slot, false); continue; }

                slot.T.position = new Vector3(bmin.x, bmin.y, z);
                slot.T.rotation = Quaternion.identity;
                slot.T.localScale = new Vector3(size.x, size.y, 1f);

                bool hull = s.IsHull;
                if (slot.HullMaterial != hull || slot.Renderer.sharedMaterial == null)
                {
                    slot.Renderer.sharedMaterial = hull ? _hullMaterial : _spriteMaterial;
                    slot.HullMaterial = hull;
                }

                // Every property, every frame: a property block is sticky, and a slot that drew a hull
                // last frame must not hand its ids to the sprite it draws this frame.
                slot.Renderer.GetPropertyBlock(_mpb);
                _mpb.SetColor(IdShadowColor, new Color(shadowColor.r, shadowColor.g, shadowColor.b, alpha));
                // z: a laid-down (room) shadow is drawn on the art-pixel grid; 0 keeps every other lamp's as it was.
                _mpb.SetVector(IdShadowDir, new Vector4(dir.x, dir.y, LampShadowMath.ArtGridFor(lay, p.PixelSnap, p.PixelsPerUnit), 0f));
                _mpb.SetVector(IdShadowFoot, new Vector4(foot.x, foot.y, len, lay));
                if (hull)
                {
                    IsoFacetHullRenderer h = s.Hull;
                    _mpb.SetVector(IdHullIds, new Vector4(h.HullId / 255f, h.ForeHullId / 255f,
                                                          IsoFacetHullRenderer.DeckOccupantSlots, 0f));
                    _mpb.SetTexture(IdMainTex, White());
                    _mpb.SetVector(IdSpriteRectWorld, new Vector4(0f, 0f, 1f, 1f));
                    _mpb.SetVector(IdSpriteRectUV, new Vector4(0f, 0f, 1f, 1f));
                }
                else
                {
                    Vector2 rs = s.RectMax - s.RectMin;
                    _mpb.SetVector(IdHullIds, Vector4.zero);
                    _mpb.SetTexture(IdMainTex, s.Sheet);
                    _mpb.SetVector(IdSpriteRectWorld, new Vector4(s.RectMin.x, s.RectMin.y, 1f / rs.x, 1f / rs.y));
                    _mpb.SetVector(IdSpriteRectUV, s.UvRect);
                }
                // A lit room whose walls stop lamps (RoomAmbient.WallsStopLamps) cuts the shadow at its picture's edge.
                bool cut = RoomAmbient.TryRoomCutting(light.Indoor, lamp, bmin, bmax, out RoomAmbient room, out bool keepIn);
                Bounds edge = cut ? room.Edge : default;
                bool sheet = cut && room.SheetTexture != null;
                _mpb.SetVector(IdRoomCut, new Vector4(cut ? (keepIn ? 1f : -1f) : 0f, cut ? room.MaskCutoff : 0f, 0f, 0f));
                _mpb.SetVector(IdRoomCutRect, new Vector4(edge.min.x, edge.min.y, edge.max.x, edge.max.y));
                _mpb.SetVector(IdRoomCutUv, sheet ? room.SheetUv : Vector4.zero);
                _mpb.SetTexture(IdRoomCutTex, sheet ? room.SheetTexture : White());
                slot.Renderer.SetPropertyBlock(_mpb);

                slot.Renderer.sortingOrder = SceneLight.MaxSortingOrder;
                slot.Group.sortingOrder = SceneLight.MaxSortingOrder;
                SetEnabled(ref slot, true);
            }
        }

        /// <summary>
        /// The world Z the shadow quads sit at: <see cref="ShadowDepthOffset"/> in front of the camera
        /// (the same <see cref="LightMath.CameraDepthZ"/> the light quads use, with a smaller offset).
        /// No camera ⇒ world depth 0.
        /// </summary>
        public static float PinnedDepth(Camera camera)
        {
            if (camera == null) return 0f;
            Transform ct = camera.transform;
            return LightMath.CameraDepthZ(ct.position.z, ct.forward.z, camera.nearClipPlane, ShadowDepthOffset);
        }

        private static void SetEnabled(ref Slot slot, bool on)
        {
            if (slot.Renderer != null && slot.Renderer.enabled != on) slot.Renderer.enabled = on;
        }

        // ---- resources ---------------------------------------------------------------------------

        private LampShadowProfile EnsureProfile()
        {
            if (_profile != null) return _profile;
            _profile = Resources.Load<LampShadowProfile>(ProfileResourcePath);
            if (_profile == null) _profile = LampShadowProfile.CreateDefault();
            return _profile;
        }

        private void EnsureMaterials()
        {
            if (_spriteMaterial == null)
            {
                _spriteMaterial = Resources.Load<Material>(SpriteMaterialPath);
                if (_spriteMaterial == null)
                {
                    // Missing Resources material: ONE shared fallback for every system (never per
                    // instance — that would leak and break the shared-material batching).
                    if (s_FallbackSprite == null)
                    {
                        var shader = Shader.Find(ShaderName);
                        if (shader != null) s_FallbackSprite = new Material(shader) { name = "LampShadow (runtime shared)" };
                    }
                    _spriteMaterial = s_FallbackSprite;
                }
            }
            if (_hullMaterial == null)
            {
                _hullMaterial = Resources.Load<Material>(HullMaterialPath);
                if (_hullMaterial == null)
                {
                    if (s_FallbackHull == null)
                    {
                        var shader = Shader.Find(ShaderName);
                        if (shader != null)
                        {
                            s_FallbackHull = new Material(shader) { name = "LampShadowHull (runtime shared)" };
                            s_FallbackHull.EnableKeyword(HullKeyword);
                        }
                    }
                    _hullMaterial = s_FallbackHull;
                }
            }
        }

        private void EnsurePool()
        {
            int wanted = Mathf.Clamp(_profile.MaxShadows, 1, 64);
            if (_slots.Length == wanted) return;

            for (int i = wanted; i < _slots.Length; i++)
            {
                if (_slots[i].Renderer == null) continue;
                if (Application.isPlaying) Destroy(_slots[i].Renderer.gameObject);
                else DestroyImmediate(_slots[i].Renderer.gameObject);
            }
            var slots = new Slot[wanted];
            for (int i = 0; i < wanted; i++)
            {
                if (i < _slots.Length && _slots[i].Renderer != null) { slots[i] = _slots[i]; continue; }
                slots[i] = MakeSlot(i);
            }
            _slots = slots;
            _chosen = new Pair[wanted + 1];   // one past the pool: the strongest pair turned away is the cut
            if (_active > wanted) _active = wanted;
        }

        private Slot MakeSlot(int index)
        {
            var go = new GameObject("LampShadow_" + index) { hideFlags = HideFlags.HideAndDontSave };
            go.transform.SetParent(transform, worldPositionStays: false);
            go.AddComponent<MeshFilter>().sharedMesh = UnitQuad();

            var mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            mr.sortingOrder = SceneLight.MaxSortingOrder;
            mr.enabled = false;

            // Sort as 2D, like the light quads: a MeshRenderer competes with sprites by order only
            // through a SortingGroup, and the ORDER is what puts this above the world.
            var group = go.AddComponent<SortingGroup>();
            group.sortingOrder = SceneLight.MaxSortingOrder;
            group.sortAtRoot = true;

            return new Slot { T = go.transform, Renderer = mr, Group = group };
        }

        /// <summary>A unit quad from (0,0) to (1,1) with matching uvs; the slot transform scales it to the shadow's box.</summary>
        private static Mesh UnitQuad()
        {
            if (s_UnitQuad != null) return s_UnitQuad;
            var mesh = new Mesh { name = "LampShadowUnitQuad", hideFlags = HideFlags.HideAndDontSave };
            mesh.vertices = new[]
            {
                new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), new Vector3(1f, 1f, 0f), new Vector3(0f, 1f, 0f),
            };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f),
            };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateBounds();
            s_UnitQuad = mesh;
            return mesh;
        }

        private static Texture2D White()
        {
            if (s_White != null) return s_White;
            s_White = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = "LampShadowWhite", hideFlags = HideFlags.HideAndDontSave };
            s_White.SetPixels32(new[] { new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255),
                                        new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255) });
            s_White.Apply(false, true);
            return s_White;
        }

        private static Camera ResolveCamera()
        {
            Camera cam = Camera.main;
            if (cam != null) return cam;
            var all = Camera.allCameras;
            return (all != null && all.Length > 0) ? all[0] : null;
        }
    }
}
