using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>THE PATCH OF GROUND A LAMP MAKES BRIGHTER</b> — the half of a lamp nothing in this game has ever
    /// drawn (ADR 0016 amendment, world-lighting PR 2c).
    ///
    /// <para><b>The owner, 2026-09-04:</b> <i>"dock lights are just a round glow, it should glow from within
    /// the lamp reasilitcally."</i> #733 answered the first half — every lamp's additive quad came down to
    /// the size of its lit fitting, so a lantern reads as a lantern. It also left the pier honestly dark,
    /// because ADR 0016's quad is the SOURCE'S OWN BLOOM and can only add a sheet of cream to the frame. This
    /// is the second half, and it is a different picture of the same lamp: the ground.</para>
    ///
    /// <para><b>⭐⭐ WHY IT IS A SCREEN-SPACE PASS AND NOT A LIGHTING TERM IN A SHADER.</b> The obvious design
    /// — extend <c>SpriteLitDecor.hlsl</c> and the terrain splat with a point-light term — lights the wrong
    /// things here, and the wharf is where the owner was looking. <b>Every wharf deck tile, every fitting and
    /// every lamp post is a plain <c>SpriteRenderer</c> with no material set</b> (grep both regions'
    /// builders: not one <c>sharedMaterial</c> or <c>SpriteLightBinder</c> among them) — only trees, shrubs
    /// and shore plants are on the lit-decor path. And there is no painted ground at a pier either: the splat
    /// shader clips below its paint floor, and the St Peters pier stands over a slip dredged to −1.0 m, so
    /// under those planks is sea. A lit-path term would therefore light the shore, the trees and the yards,
    /// and light NOTHING at either wharf. A pass that multiplies the assembled frame lights whatever occupies
    /// the pixel — planks, bollards, a mesh hull, the walker — with no per-family art and no bake.</para>
    ///
    /// <para><b>⚠️ The cost, stated rather than bounded away.</b> Screen space cannot tell a plank from a
    /// gull: something ABOVE the ground passing over a pool is brightened as though it were standing in it.
    /// <see cref="LampShadowSystem"/> has accepted exactly this cost since #698 and the sun's shade arm since
    /// #727; this is the third member of that family and the trade is the same one. <see cref="Enabled"/> is
    /// the way back.</para>
    ///
    /// <para><b>The ladder.</b> The pool sits at <see cref="SceneLight.MaxSortingOrder"/> like every other
    /// lamp quad, with the camera-depth tiebreak putting it FARTHEST of the three, so the three draw in the
    /// only order that composes:</para>
    /// <list type="number">
    ///   <item><b>the pool</b> (this, depth <see cref="PoolDepthOffset"/> 0.14) — multiplies the ground UP;</item>
    ///   <item><b>the bloom</b> (<see cref="SceneLight"/>, depth 0.10) — adds the lit fitting on top, so the
    ///         lamp itself is still the hottest thing in frame;</item>
    ///   <item><b>the shadows</b> (<see cref="LampShadowSystem"/>, depth 0.06) — multiply back DOWN, so a
    ///         bollard's shadow is cut into the light this pass just laid, which is what makes the two of
    ///         them one picture rather than two.</item>
    /// </list>
    ///
    /// <para><b>Budget (rule 7).</b> <see cref="LampShadowProfile.MaxPools"/> quads, one shared mesh, one
    /// shared material, one property block, no per-frame allocation; the nearest lamps to the camera win the
    /// slots. A lamp with no <see cref="SceneLight.ReachMetres"/> — every boat lamp, by default — is not a
    /// candidate at all, so a wharf full of moored hulls costs nothing. The one boat lamp that DOES claim a reach
    /// is a lit cabin's wall spill (<see cref="BoatLampPresets.ApplyWallSpill"/>, 2026-11-13): it moves and
    /// turns with the hull, which costs nothing extra here because every pool is posed from its lamp's live
    /// origin and beam direction each frame. A dark cabin's spills are disabled, so they are not candidates.</para>
    ///
    /// <para><b>Determinism (rule 5).</b> Visual only: it reads the registry, the published day/night tint
    /// and the camera, drives no sim and saves nothing.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LampPoolSystem : MonoBehaviour
    {
        /// <summary>
        /// Metres in front of the camera the pool quads are pinned — FARTHER than the bloom's
        /// <see cref="SceneLight.DefaultCameraDepthOffset"/> (0.10) and the shadows'
        /// <see cref="LampShadowSystem.ShadowDepthOffset"/> (0.06), because the 2D renderer breaks equal
        /// sorting orders back-to-front along the view axis and this must be the FIRST of the three to draw.
        /// Pinned by a test alongside the other two.
        /// </summary>
        public const float PoolDepthOffset = 0.14f;

        private const string PoolShaderName = "HiddenHarbours/LampPool";
        private const string PoolMaterialPath = "LampPool";          // Resources/LampPool.mat
        private const string ProfileResourcePath = "LampShadowProfile";

        /// <summary>Below this tint luminance the day/night cycle is treated as not running (the same
        /// threshold <see cref="LampShadowSystem"/> uses, so the two agree about what "night" is).</summary>
        private const float CycleActiveLuminance = 0.001f;

        private static readonly int IdPoolColor = Shader.PropertyToID("_PoolColor");
        private static readonly int IdPoolLamp  = Shader.PropertyToID("_PoolLamp");
        private static readonly int IdPoolCone  = Shader.PropertyToID("_PoolCone");
        private static readonly int IdPoolGate  = Shader.PropertyToID("_PoolGate");
        private static readonly int IdDayNightTint = Shader.PropertyToID("_DayNightTint");
        private static readonly int IdPoolLampSea = Shader.PropertyToID("_PoolLampSea");
        private static readonly int IdPoolWall = Shader.PropertyToID("_PoolWall");
        private static readonly int IdPoolRoom = Shader.PropertyToID("_PoolRoom");
        private static readonly int IdPoolRoomColor = Shader.PropertyToID("_PoolRoomColor");
        private static readonly int IdPoolRoomUv = Shader.PropertyToID("_PoolRoomUv");
        private static readonly int IdPoolRoomCutoff = Shader.PropertyToID("_PoolRoomCutoff");
        private static readonly int IdPoolRoomTex = Shader.PropertyToID("_PoolRoomTex");
        private static readonly int IdHullPlane = Shader.PropertyToID("_HHLampHullPlane");
        private static readonly int IdFaceCount = Shader.PropertyToID("_HHLampFaceCount");
        private static readonly int IdHoldCount = Shader.PropertyToID("_HHPoolHoldCount");
        private static readonly int IdHoldColor = Shader.PropertyToID("_HHPoolHoldColor");
        private static readonly int IdPoolAll = Shader.PropertyToID("_PoolAll");
        private static readonly int IdHold = Shader.PropertyToID("_HHPoolHold");
        private static readonly int IdFaceScale = Shader.PropertyToID("_HHLampFaceScale");
        private static readonly int IdFaceColor = Shader.PropertyToID("_HHLampFaceColor");
        private static readonly int IdFaceLamp  = Shader.PropertyToID("_HHLampFaceLamp");
        private static readonly int IdFaceCone  = Shader.PropertyToID("_HHLampFaceCone");
        private static readonly int IdFaceSea   = Shader.PropertyToID("_HHLampFaceSea");
        private static readonly int IdFaceWall  = Shader.PropertyToID("_HHLampFaceWall");

        /// <summary>The most pools whose light the hull overlay can read for her FACES — the size of the
        /// shader's arrays (HiddenHarboursIsoFacetOverlay.shader, HH_LAMP_FACE_MAX), which is the profile's
        /// own ceiling on <see cref="LampShadowProfile.MaxPools"/>, so every pool drawn is one she can read.</summary>
        public const int MaxFaceLamps = 32;

        // The pools, restated as globals for the hull overlay, which lights a mesh pixel by its own face
        // where she is SEEN (ADR 0016, "lamps light what they can see"). Fixed length, allocated once: the
        // array size a shader global takes is fixed by its first upload, and a per-frame array is garbage.
        private static readonly Vector4[] s_FaceColor = new Vector4[MaxFaceLamps];
        private static readonly Vector4[] s_HoldColor = new Vector4[MaxFaceLamps];
        private static readonly Vector4[] s_FaceLamp  = new Vector4[MaxFaceLamps];
        private static readonly Vector4[] s_FaceCone  = new Vector4[MaxFaceLamps];
        private static readonly Vector4[] s_FaceSea   = new Vector4[MaxFaceLamps];
        private static readonly Vector4[] s_FaceWall  = new Vector4[MaxFaceLamps];

        private struct Slot
        {
            public Transform T;
            public MeshRenderer Renderer;
            public SortingGroup Group;
            public SceneLight Light;
            // The hand-over: 0..1, eased toward 1 while the lamp holds the slot (Wanted) and toward 0 once it
            // has lost it; the pool's gain is scaled by it, so a pool fades rather than pops.
            public float Weight;
            public bool Wanted;
            // How far this lamp's ground stands above the still sea when it lights a mesh face (0 for a lamp
            // carried by a hull, the profile's shore lift otherwise). Decided when the lamp takes the slot.
            public float SeaLift;
            // The lamp object's name, read once when it takes the slot (reading it allocates): LampShadowProfile.PoolShareOf.
            public string Lamp;
        }

        private static LampPoolSystem s_Instance;
        private static Mesh s_UnitQuad;
        private static Material s_Material;

        private Slot[] _slots = new Slot[0];
        // With the hold on, one quad over all the outdoor pools: each pixel is worked out once, not once a pool.
        private Slot _held;
        private readonly List<SceneLight> _chosen = new List<SceneLight>(8);
        private readonly List<float> _chosenDistSq = new List<float>(8);
        // The slots drawn this frame, nearest lamp first (indices into _slots). Sized with the pool.
        private int[] _drawn = new int[0];
        // Scratch for the draw order (chosen nearest first, then fading). Sized with the pool.
        private int[] _order = new int[0];
        private LampShadowProfile _profile;
        private MaterialPropertyBlock _mpb;
        private float _timer;
        private int _active;

        // ---- public surface ----------------------------------------------------------------------

        /// <summary>The live system (null before install / in a bare edit-mode scene).</summary>
        public static LampPoolSystem Instance => s_Instance;

        /// <summary>How many pools the last selection drew. The budget plate's number.</summary>
        public int ActivePoolCount => _active;

        /// <summary>The pool size actually built. Tests.</summary>
        public int PoolSize => _slots.Length;

        /// <summary>The lamp drawn pool <paramref name="i"/> is pooling for (null when idle). Tests.
        /// The drawn pools are numbered nearest lamp first; a pool still fading out comes after them.</summary>
        public SceneLight SlotLight(int i) => i >= 0 && i < _active ? _slots[_drawn[i]].Light : null;

        /// <summary>The renderer of drawn pool <paramref name="i"/> (numbered as <see cref="SlotLight"/>); past
        /// the drawn ones, the raw slot <paramref name="i"/>. Null before the pool exists. Tests.</summary>
        public MeshRenderer SlotRenderer(int i)
        {
            if (i >= 0 && i < _active) return _slots[_drawn[i]].Renderer;
            return i >= 0 && i < _slots.Length ? _slots[i].Renderer : null;
        }

        /// <summary>The hand-over weight of drawn pool <paramref name="i"/> (0..1; 1 = full). Tests.</summary>
        public float SlotWeight(int i) => i >= 0 && i < _active ? _slots[_drawn[i]].Weight : 0f;

        /// <summary>The profile in force — the lamp system's own, so one asset tunes both halves.</summary>
        public LampShadowProfile Profile
        {
            get => EnsureProfile();
            set => _profile = value;
        }

        /// <summary>
        /// Does a lamp cast a pool at all? A lamp must be live, gated on by the night, and — the part that
        /// makes this cheap — must have BOTH a reach and a height. No reach means it does not claim to light
        /// the ground; no height means it cannot say at what angle, and a pool without an angle is the flat
        /// disc this whole arc removed.
        /// </summary>
        public static bool PoolsLight(SceneLight light, float tintLuminance, bool cycleActive, out float gate)
        {
            gate = 0f;
            if (light == null || !light.isActiveAndEnabled) return false;
            if (light.Intensity <= 0f || light.ReachMetres <= 0f || light.LampHeightMeters <= 0f) return false;
            gate = light.NightGateNow(tintLuminance, cycleActive);
            return gate > 0f;
        }

        // ---- lifecycle ---------------------------------------------------------------------------

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            var host = new GameObject("LampPoolSystem") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
            host.AddComponent<LampPoolSystem>();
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
            // UNSCALED: the pools are a picture of the camera, not of the game's clock. On scaled time a
            // paused game (a menu, a photo, a plate fixture freezing engine time) never chose again, and the
            // slots stayed with the lamps round wherever the camera had been: measured 2026-12-04, all eight
            // pools 200 m away at the creek's wharf while the camera stood in the campground.
            float dt = HiddenHarbours.Core.WallFrame.DeltaSeconds;
            _timer -= dt;
            bool reselect = _timer <= 0f;
            if (reselect) _timer = p.RefreshHz > 0f ? 1f / p.RefreshHz : 0.1f;
            Step(ResolveCamera(), reselect, dt);
        }

        /// <summary>
        /// One frame of the system: (re)choose the nearest lamps when <paramref name="reselect"/>, then pose
        /// every chosen pool against <paramref name="camera"/>. Public so a fixture can drive a deterministic
        /// frame without a play session — the shape <see cref="LampShadowSystem.PublishFrame"/> keeps.
        /// </summary>
        /// <para>A fixture's frame has no hand-over: every pool jumps straight to its full weight (or out).</para>
        public void PublishFrame(Camera camera, bool reselect = true) => Step(camera, reselect, -1f);

        /// <summary>One frame, with the hand-over advanced by <paramref name="fadeDeltaSeconds"/> (negative =
        /// snap, the fixture's frame).</summary>
        private void Step(Camera camera, bool reselect, float fadeDeltaSeconds)
        {
            LampShadowProfile p = EnsureProfile();
            if (!p.PoolsEnabled || p.PoolStrength <= 0f)
            {
                DisableAll();
                return;
            }
            EnsureMaterial();
            EnsurePool(p);
            _mpb ??= new MaterialPropertyBlock();
            bool snap = fadeDeltaSeconds < 0f || p.PoolHandOverSeconds <= 0f;
            if (reselect) Select(camera, p, snap);
            Pose(camera, p, fadeDeltaSeconds);
        }

        /// <summary>Stand every pool down (the dial at zero, a disabled system, a stopped session).</summary>
        public void DisableAll()
        {
            SetEnabled(ref _held, false);
            _active = s_Drawn = 0;
            Shader.SetGlobalFloat(IdFaceCount, 0f);   // no pool, so no face of hers to light
            Shader.SetGlobalFloat(IdHoldCount, 0f);   // and none to hold
            for (int i = 0; i < _slots.Length; i++)
            {
                SetEnabled(ref _slots[i], false);
                _slots[i].Light = null;
                _slots[i].Wanted = false;
                _slots[i].Weight = 0f;
            }
        }

        // ---- the choosing (throttled) -------------------------------------------------------------

        private void Select(Camera camera, LampShadowProfile p, bool snap)
        {
            _chosen.Clear();
            _chosenDistSq.Clear();

            IReadOnlyList<SceneLight> lights = LampShadowSystem.LiveLights;
            Color tint = Shader.GetGlobalColor(IdDayNightTint);
            float luma = LightMath.Luminance(tint);
            bool cycleActive = luma >= CycleActiveLuminance;
            Vector2 eye = camera != null ? (Vector2)camera.transform.position : Vector2.zero;
            // The view rectangle, for an orthographic camera (the game's): a lamp whose pool cannot reach the
            // screen takes no slot, so a campground of fifty lamps spends its slots on the ones in frame.
            bool cull = p.PoolsOnlyInView && camera != null && camera.orthographic;
            Vector2 half = cull ? new Vector2(camera.orthographicSize * camera.aspect, camera.orthographicSize) : Vector2.zero;
            int cap = _slots.Length;

            for (int i = 0; i < lights.Count; i++)
            {
                SceneLight light = lights[i];
                if (!PoolsLight(light, luma, cycleActive, out _)) continue;
                Vector2 at = light.WorldOrigin;
                if (cull && !LightMath.PoolInView(at, light.ReachMetres, eye, half)) continue;
                // Nearest to the CAMERA, not to the player: the slots should go to the pools that are on
                // screen. The same rule WaterLightBridge picks its four water lights by.
                Insert(light, (at - eye).sqrMagnitude, cap);
            }
            Assign(p, snap);
        }

        /// <summary>
        /// Hand the chosen lamps their slots. A lamp already in a slot keeps it (so a pool never jumps between
        /// slots); a slot whose lamp was not chosen again starts fading out; a newly chosen lamp takes a free
        /// slot and fades in. With <paramref name="snap"/> (a fixture's frame, or no hand-over) a dropped lamp
        /// leaves its slot at once. When every slot is busy with a fading pool, the new lamp waits for the next
        /// choosing (RefreshHz), which a hand-over of a few tenths of a second hides.
        /// </summary>
        private void Assign(LampShadowProfile p, bool snap)
        {
            for (int s = 0; s < _slots.Length; s++)
            {
                ref Slot slot = ref _slots[s];
                slot.Wanted = slot.Light != null && _chosen.Contains(slot.Light);
                if (!slot.Wanted && (snap || slot.Light == null)) { slot.Light = null; slot.Weight = 0f; }
            }
            float shoreLift = p.ShoreLampDeckLiftMetres;
            for (int k = 0; k < _chosen.Count; k++)
            {
                SceneLight light = _chosen[k];
                if (SlotOf(light) >= 0) continue;
                int free = -1;
                for (int s = 0; s < _slots.Length && free < 0; s++) if (_slots[s].Light == null) free = s;
                if (free < 0) continue;   // waits for a fading pool to finish
                ref Slot slot = ref _slots[free];
                slot.Light = light;
                slot.Lamp = light.name;
                slot.Wanted = true;
                slot.Weight = snap ? 1f : 0f;
                slot.SeaLift = light.GetComponentInParent<IsoFacetHullRenderer>() != null ? 0f : shoreLift;
            }
        }

        private int SlotOf(SceneLight light)
        {
            for (int s = 0; s < _slots.Length; s++) if (_slots[s].Light == light) return s;
            return -1;
        }

        /// <summary>Insertion-sort a lamp into the nearest-N slots by camera distance. O(N) with N = the pool
        /// size and allocation-free — the shape <see cref="LampShadowSystem"/> and <see cref="WaterLightBridge"/>
        /// both keep. A lamp farther than every kept one is dropped.</summary>
        private void Insert(SceneLight light, float distSq, int cap)
        {
            if (cap <= 0) return;
            int at = _chosen.Count;
            while (at > 0 && _chosenDistSq[at - 1] > distSq) at--;
            if (at >= cap) return;

            _chosen.Insert(at, light);
            _chosenDistSq.Insert(at, distSq);
            if (_chosen.Count > cap)
            {
                _chosen.RemoveAt(_chosen.Count - 1);
                _chosenDistSq.RemoveAt(_chosenDistSq.Count - 1);
            }
        }

        // ---- the pose (every frame) ---------------------------------------------------------------

        private void Pose(Camera camera, LampShadowProfile p, float fadeDeltaSeconds)
        {
            float z = PinnedDepth(camera);
            Color tint = Shader.GetGlobalColor(IdDayNightTint);
            float luma = LightMath.Luminance(tint);
            bool cycleActive = luma >= CycleActiveLuminance;
            // The ambient the pool divides by: the tint as the frame holds it (see FrameAmbientLuminance).
            float ambient = p.PoolAmbientInFrameSpace
                ? LightMath.FrameAmbientLuminance(tint, QualitySettings.activeColorSpace == ColorSpace.Linear)
                : luma;

            // The hand-over, advanced once per frame for every occupied slot; a pool that has faded all the
            // way out gives its slot back.
            for (int s = 0; s < _slots.Length; s++)
            {
                ref Slot slot = ref _slots[s];
                if (slot.Light == null) continue;
                slot.Weight = LightMath.PoolHandOverStep(slot.Weight, slot.Wanted, fadeDeltaSeconds, p.PoolHandOverSeconds);
                if (!slot.Wanted && slot.Weight <= 0f) { slot.Light = null; slot.Weight = 0f; }
            }

            // The plane that turns a hull pixel's depth into its height above the still sea. It needs the
            // displaced sea's iso-depth frame (the hull depth is calibrated against it); with no sea there
            // is no frame, the plane is zero and every pixel is lit as ground, as before.
            WaterIsoDepthFrame frame = default;
            bool faces = p.PoolsLightMeshFaces && DisplacedWaterRegistry.TryGetIsoDepthFrame(out frame);
            Shader.SetGlobalVector(IdHullPlane, faces
                ? LightMath.HullHeightPlane(frame.ReferenceY, frame.CosElev, frame.SinElev, frame.BaseZ,
                      DisplacedWaterMath.HullDepthShear(HiddenHarbours.Core.IsoGround.CameraElevationDegrees))
                : Vector4.zero);

            // Draw order: the chosen lamps nearest first, then the pools still fading out.
            int n = 0;
            for (int k = 0; k < _chosen.Count; k++)
            {
                int s = SlotOf(_chosen[k]);
                if (s >= 0 && _slots[s].Wanted) _order[n++] = s;
            }
            for (int s = 0; s < _slots.Length; s++)
            {
                if (_slots[s].Light == null) SetEnabled(ref _slots[s], false);
                else if (!_slots[s].Wanted) _order[n++] = s;
            }

            bool together = p.PoolHoldAt > 0f && n <= MaxFaceLamps;
            Vector2 heldMin = new Vector2(float.MaxValue, float.MaxValue), heldMax = -heldMin;
            int drawn = 0;
            for (int j = 0; j < n; j++)
            {
                int i = _order[j];
                ref Slot slot = ref _slots[i];
                SceneLight light = slot.Light;
                if (light == null || !PoolsLight(light, luma, cycleActive, out float gate))
                {
                    SetEnabled(ref slot, false);
                    continue;
                }

                Vector2 lamp = light.WorldOrigin;
                float reach = light.ReachMetres;

                // The quad covers the pool and not one metre more: a square of side 2·reach centred on the
                // lamp. The shader clips itself by distance, so an oversized quad is pure fill rate.
                slot.T.position = new Vector3(lamp.x, lamp.y, z);
                slot.T.rotation = Quaternion.identity;
                slot.T.localScale = new Vector3(reach, reach, 1f);

                // A cone lamp pools a WEDGE — the searchlight sweeping a dock. A radial ships cosHalf at −1,
                // which the shader's angular gate (LightMath.PoolCone) branches to exactly 1 in every
                // direction. (It used to run the radial through the cone's feather, which cut a dark wedge
                // out of the ground straight south of every round lamp.)
                bool cone = light.Shape == SceneLight.LightShape.Cone && light.ConeHalfAngle < 180f;
                float cosHalf = cone ? Mathf.Cos(Mathf.Clamp(light.ConeHalfAngle, 0f, 180f) * Mathf.Deg2Rad) : -1f;
                Vector2 axis = cone ? light.BeamDirection.normalized : Vector2.up;

                // The ground light: the lamp's colour, a share of the way to white (PoolColourWhiteShare).
                Color c = Color.Lerp(light.Color, Color.white, p.PoolColourWhiteShare);
                bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
                // A lamp in a room lights the room's own colours: the tint's hue comes back out of what it
                // adds (LightMath.IndoorPoolColor), from the lamp's own colour as the in-room branch below does.
                if (light.Indoor)
                    c = LightMath.IndoorPoolColor(light.Color, tint, p.IndoorPoolOwnColour, p.IndoorPoolMaxChannelLift, linear);
                // ⚠⚠ DIVIDED BY THE NIGHT'S OWN LUMINANCE, and that division is what makes the pass
                // visible at all. A multiply is bounded by what it multiplies, and by the time this pass
                // runs ADR 0013's tint has crushed the pier to a mean luminance around 0.04 — so a naive
                // dst × 1.6 lifted a plank by six values in 255 and the first measured run reported ZERO
                // pixels changed. The factor that reconstructs albedo × (ambient + lamp) from a frame
                // holding albedo × ambient is exactly 1 + lamp/ambient. See LightMath.PoolBaseGain.
                // The hand-over weight scales the whole lift, so a pool fades in and out instead of popping.
                // A flame whose only picture is its pool (the tavern's hearth) breathes on the floor with its own
                // flicker; every other lamp's pool is steady, as it always was (SceneLight.PoolFlickers).
                float poolIntensity = light.Intensity * light.PoolFlickerNow();
                float gain = LightMath.PoolBaseGain(p.PoolStrength, poolIntensity, gate, ambient,
                                 SceneLight.PoolCeiling(p.PoolMaxGain, light.PoolMaxGain)) * slot.Weight
                             * p.PoolShareOf(slot.Lamp);

                // A lamp standing in a lit room (RoomAmbient): INSIDE the room's rectangle the frame under
                // its pool holds the room's ambient, not the evening, so there the hue correction and the
                // gain's division read that ambient instead. Outside it (a pool that spills past the walls)
                // the pool is exactly the one above, so the ground beyond the walls does not change.
                // The gate stays on the outdoor night. No lit room: the room slot ships empty.
                Vector4 roomRect = Vector4.zero;
                Vector4 roomUv = Vector4.zero;          // zw <= xy: no sheet to test, the rectangle alone
                Texture roomSheet = Texture2D.whiteTexture;
                float roomCut = 0f;
                Color roomColor = new Color(c.r, c.g, c.b, gain);
                bool ownQuad = !together;               // a pool in a lit room keeps its own quad: the room is its own
                RoomAmbient lit = null;
                if (light.Indoor ? RoomAmbient.TryRoomAt(lamp, out lit) : RoomAmbient.TryRoomClosedTo(lamp, reach, out lit))
                {
                    Color roomTint = lit.AmbientTint;
                    Bounds room = lit.Edge;
                    Color rc = LightMath.IndoorPoolColor(light.Color, roomTint, p.IndoorPoolOwnColour,
                                                         p.IndoorPoolMaxChannelLift, linear);
                    float roomGain = LightMath.PoolBaseGain(p.PoolStrength, poolIntensity, gate,
                                                            LightMath.Luminance(roomTint));
                    // Never a hotter patch than the lamp made before the room was lit: a new highlight is
                    // one the grade's bloom would spread past the walls (LightMath.RoomPoolGain).
                    roomGain = LightMath.RoomPoolGain(roomGain, gain, LightMath.RoomAmbientRatio(tint, roomTint, linear),
                                                      p.RoomLightPoolMinGain);
                    // A lamp outdoors adds nothing on the floor of a room whose walls stop it.
                    roomColor = new Color(rc.r, rc.g, rc.b, light.Indoor ? roomGain : 0f);
                    roomRect = new Vector4(room.min.x, room.min.y, room.max.x, room.max.y);
                    if (lit.SheetTexture != null)
                    {
                        roomSheet = lit.SheetTexture;
                        roomUv = lit.SheetUv;
                    }
                    roomCut = lit.MaskCutoff;
                    ownQuad = true;
                    // ...and a lamp behind such walls adds nothing on the ground outside them.
                    if (light.Indoor && lit.WallsStopLamps) gain = 0f;
                }

                slot.Renderer.GetPropertyBlock(_mpb);
                _mpb.SetColor(IdPoolColor, new Color(c.r, c.g, c.b, gain));
                _mpb.SetColor(IdPoolRoomColor, roomColor);
                _mpb.SetVector(IdPoolRoom, roomRect);
                _mpb.SetVector(IdPoolRoomUv, roomUv);
                _mpb.SetFloat(IdPoolRoomCutoff, roomCut);
                _mpb.SetTexture(IdPoolRoomTex, roomSheet);
                _mpb.SetVector(IdPoolLamp, new Vector4(lamp.x, lamp.y, light.LampHeightMeters, reach));
                _mpb.SetVector(IdPoolCone, new Vector4(p.PoolEdgeSoftness, cosHalf, axis.x, axis.y));
                // The night gate is already inside `gain` (PoolBaseGain takes it), so the shader's own
                // gate slot ships at 1: applying it twice would square a fraction and put dusk out.
                // y/z: a tilted lamp's THROW (SceneLight.SetThrow, LightMath.ThrowGate), measured along `axis`:
                // the worn headlamp lights the ground ahead of his feet, not at them. 0/0 = no throw.
                _mpb.SetVector(IdPoolGate, new Vector4(1f, light.ThrowStartMetres, light.ThrowFullMetres, 0f));
                float seaLift = slot.SeaLift;
                _mpb.SetVector(IdPoolLampSea, new Vector4(light.LampHeightMeters + seaLift, faces ? 1f : 0f,
                                                          HiddenHarbours.Core.IsoGround.HeightScale, 0f));
                // A lamp on a wall lights only what is in front of it (LampMounts, LightMath.PoolWallGate).
                Vector2 wall = light.WallFacing;
                _mpb.SetVector(IdPoolWall, new Vector4(wall.x, wall.y, light.WallBackMetres, light.WallSoftMetres));
                slot.Renderer.SetPropertyBlock(_mpb);

                // The same numbers for her overlay, which lights her faces where she is seen.
                if (drawn < MaxFaceLamps)
                {
                    s_FaceColor[drawn] = new Vector4(c.r, c.g, c.b, gain);
                    // A colour property is made linear on its way to the shader and an array is not, so the one
                    // shared quad is handed the colour as a pool's own quad gets it.
                    Color own = linear ? c.linear : c;
                    s_HoldColor[drawn] = new Vector4(own.r, own.g, own.b, gain);
                    s_FaceLamp[drawn]  = new Vector4(lamp.x, lamp.y, light.LampHeightMeters, reach);
                    s_FaceCone[drawn]  = new Vector4(p.PoolEdgeSoftness, cosHalf, axis.x, axis.y);
                    s_FaceSea[drawn]   = new Vector4(light.LampHeightMeters + seaLift, light.ThrowStartMetres,
                                                     light.ThrowFullMetres, ownQuad ? 1f : 0f);
                    s_FaceWall[drawn]  = new Vector4(wall.x, wall.y, light.WallBackMetres, light.WallSoftMetres);
                }

                slot.Renderer.sortingOrder = SceneLight.MaxSortingOrder;
                slot.Group.sortingOrder = SceneLight.MaxSortingOrder;
                SetEnabled(ref slot, ownQuad);
                if (!ownQuad)
                {
                    heldMin = Vector2.Min(heldMin, lamp - new Vector2(reach, reach));
                    heldMax = Vector2.Max(heldMax, lamp + new Vector2(reach, reach));
                }
                _drawn[drawn] = i;
                drawn++;
            }
            _active = drawn;
            PoseHeld(together, heldMin, heldMax, z);
            s_Drawn = Mathf.Min(drawn, MaxFaceLamps);

            // Every slot of the arrays goes up each frame (a shader global's length is fixed by its first
            // upload); the count says how many are live. No faces (the switch off, or no sea frame to read
            // her height from) = count 0, and every pixel of her is lit as ground.
            Shader.SetGlobalVectorArray(IdFaceColor, s_FaceColor);
            Shader.SetGlobalVectorArray(IdFaceLamp, s_FaceLamp);
            Shader.SetGlobalVectorArray(IdFaceCone, s_FaceCone);
            Shader.SetGlobalVectorArray(IdFaceSea, s_FaceSea);
            Shader.SetGlobalVectorArray(IdFaceWall, s_FaceWall);
            Shader.SetGlobalFloat(IdFaceScale, HiddenHarbours.Core.IsoGround.HeightScale);
            Shader.SetGlobalFloat(IdFaceCount, faces ? Mathf.Min(drawn, MaxFaceLamps) : 0f);
            if (together) Shader.SetGlobalVectorArray(IdHoldColor, s_HoldColor);
            Shader.SetGlobalFloat(IdHoldCount, p.PoolHoldAt > 0f ? Mathf.Min(drawn, MaxFaceLamps) : 0f);
            Vector4 hold = LightMath.PoolHold(tint, p.PoolHoldAt, QualitySettings.activeColorSpace == ColorSpace.Linear);
            hold.w = p.PoolHoldEase;
            Shader.SetGlobalVector(IdHold, hold);
            s_Hold = p.PoolHoldAt > 0f ? hold : Vector4.zero;
        }

        /// <summary>The one quad over every held pool; off when there is none.</summary>
        private void PoseHeld(bool together, Vector2 min, Vector2 max, float z)
        {
            bool any = together && max.x > min.x;
            if (any && _held.T == null)
            {
                _held = MakeQuad("LampPool_held");
                var one = new MaterialPropertyBlock();
                one.SetFloat(IdPoolAll, 1f);
                _held.Renderer.SetPropertyBlock(one);
                _held.Renderer.sortingOrder = SceneLight.MaxSortingOrder;
                _held.Group.sortingOrder = SceneLight.MaxSortingOrder;
            }
            if (any)
            {
                _held.T.position = new Vector3((min.x + max.x) * .5f, (min.y + max.y) * .5f, z);
                _held.T.rotation = Quaternion.identity;
                _held.T.localScale = new Vector3((max.x - min.x) * .5f, (max.y - min.y) * .5f, 1f);
            }
            SetEnabled(ref _held, any);
        }

        private static int s_Drawn;
        private static Vector4 s_Hold;   // what the pools may lift the frame by together, and the ease past it; none: zero

        /// <summary>Any pool on screen now.</summary>
        public static bool AnyDrawn => s_Drawn > 0;

        /// <summary>How many times brighter the pools make the frame over a box of ground, channel by channel in linear light: at
        /// the point of it nearest to each lamp, so nowhere in it is it more. The CPU twin of the pool shader, for what must
        /// know its own colour under a lamp. 1 where no lamp reaches.</summary>
        public static Color LiftOver(Vector2 low, Vector2 high)
        {
            Color lift = Color.white, all = Color.white, inARoom = Color.white;
            bool held = s_Hold.x > 0f;
            for (int i = 0; i < s_Drawn; i++)
            {
                Vector4 lamp = s_FaceLamp[i];
                var off = new Vector2(Mathf.Clamp(lamp.x, low.x, high.x) - lamp.x, Mathf.Clamp(lamp.y, low.y, high.y) - lamp.y);
                float d = off.magnitude;
                if (d >= lamp.w || lamp.z <= 0f) continue;
                Vector4 cone = s_FaceCone[i], wall = s_FaceWall[i], sea = s_FaceSea[i], c = s_FaceColor[i];
                var axis = new Vector2(cone.z, cone.w);
                float gain = LightMath.PoolGain(c.w, lamp.z, d, lamp.w, cone.x);
                // Inside the box the way to the lamp may turn: a gate that opens anywhere in it is taken as open.
                if (d > 1e-3f)
                    gain *= LightMath.PoolCone(Vector2.Dot(off / d, axis), cone.y, cone.x) * LightMath.PoolWallGate(off, new Vector2(wall.x, wall.y), wall.z, wall.w)
                          * LightMath.ThrowGate(off, axis, sea.y, sea.z);
                lift.r *= 1f + gain * Mathf.GammaToLinearSpace(Mathf.Max(0f, c.x));
                lift.g *= 1f + gain * Mathf.GammaToLinearSpace(Mathf.Max(0f, c.y));
                lift.b *= 1f + gain * Mathf.GammaToLinearSpace(Mathf.Max(0f, c.z));
                if (!held) continue;
                // The limit is measured on the colours as they are chosen (HHPoolsTogether).
                all.r *= 1f + gain * c.x; all.g *= 1f + gain * c.y; all.b *= 1f + gain * c.z;
                if (sea.w < 0.5f) continue;
                inARoom.r *= 1f + gain * Mathf.GammaToLinearSpace(Mathf.Max(0f, c.x));
                inARoom.g *= 1f + gain * Mathf.GammaToLinearSpace(Mathf.Max(0f, c.y));
                inARoom.b *= 1f + gain * Mathf.GammaToLinearSpace(Mathf.Max(0f, c.z));
            }
            return held ? Held(lift, all, inARoom) : lift;
        }

        /// <summary>HHHeldFactor of the pool shader: together the pools lift the frame no further than the hold. A pool in a lit
        /// room is drawn unheld.</summary>
        private static Color Held(Color own, Color all, Color inARoom)
        {
            float share = 1f;
            for (int i = 0; i < 3; i++) share = Mathf.Min(share, Mathf.Max(s_Hold[i] - 1f, 0f) / Mathf.Max(all[i] - 1f, 1e-4f));
            if (share >= 1f) return own;
            share *= 1f - s_Hold.w * Mathf.Log(Mathf.Max(share, 1e-4f));
            for (int i = 0; i < 3; i++)
                own[i] = inARoom[i] * Mathf.Pow(own[i] / inARoom[i], Mathf.Log(1f + (all[i] - 1f) * share) / Mathf.Max(Mathf.Log(all[i]), 1e-4f));
            return own;
        }

        /// <summary>The world Z the pool quads sit at: <see cref="PoolDepthOffset"/> in front of the camera,
        /// through the same <see cref="LightMath.CameraDepthZ"/> the bloom and the shadows use. No camera ⇒
        /// world depth 0.</summary>
        public static float PinnedDepth(Camera camera)
        {
            if (camera == null) return 0f;
            Transform ct = camera.transform;
            return LightMath.CameraDepthZ(ct.position.z, ct.forward.z, camera.nearClipPlane, PoolDepthOffset);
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

        private static void EnsureMaterial()
        {
            if (s_Material != null) return;
            s_Material = Resources.Load<Material>(PoolMaterialPath);
            if (s_Material != null) return;
            // The runtime fallback for a scene with no Resources copy. It carries no keywords at all (the
            // pass declares none), so there is no variant for a stripper to drop out of a player build.
            Shader sh = Shader.Find(PoolShaderName);
            if (sh != null) s_Material = new Material(sh) { name = "LampPool (runtime shared)" };
        }

        private void EnsurePool(LampShadowProfile p)
        {
            int want = Mathf.Max(0, p.MaxPools);
            if (_slots.Length == want) return;

            for (int i = want; i < _slots.Length; i++)
                if (_slots[i].T != null) Destroy(_slots[i].T.gameObject);

            var grown = new Slot[want];
            for (int i = 0; i < want; i++)
            {
                if (i < _slots.Length && _slots[i].T != null) { grown[i] = _slots[i]; continue; }

                grown[i] = MakeQuad($"LampPool_{i}");
            }
            _slots = grown;
            _drawn = new int[want];
            _order = new int[want];
            _active = s_Drawn = 0;
        }

        private Slot MakeQuad(string called)
        {
            var go = new GameObject(called) { hideFlags = HideFlags.HideAndDontSave };
            go.transform.SetParent(transform, worldPositionStays: false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = UnitQuad();
            var mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            mr.sharedMaterial = s_Material;
            mr.enabled = false;
            // Sort as 2D, for the reason SceneLight documents: a MeshRenderer does not sort against
            // SpriteRenderers by order alone in the URP 2D renderer without it.
            var group = go.AddComponent<SortingGroup>();
            group.sortAtRoot = true;
            return new Slot { T = go.transform, Renderer = mr, Group = group };
        }

        /// <summary>The shared CENTRED unit quad (X,Y ∈ [−1,1]), so a localScale of <c>reach</c> spans
        /// 2·reach — exactly the pool's diameter. Built once for every slot (rule 7).</summary>
        private static Mesh UnitQuad()
        {
            if (s_UnitQuad != null) return s_UnitQuad;
            var mesh = new Mesh { name = "LampPoolUnitQuad" };
            mesh.vertices = new[]
            {
                new Vector3(-1f, -1f, 0f), new Vector3(1f, -1f, 0f),
                new Vector3(1f, 1f, 0f),   new Vector3(-1f, 1f, 0f),
            };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f);   // never frustum-cull a moving pool
            s_UnitQuad = mesh;
            return mesh;
        }

        /// <summary>The active camera (MainCamera, else the first enabled one) — the same resolution the
        /// bloom and the shadows make, so all three quads land at one camera's depth.</summary>
        private static Camera ResolveCamera()
        {
            Camera cam = Camera.main;
            if (cam != null) return cam;
            Camera[] all = Camera.allCameras;
            return (all != null && all.Length > 0) ? all[0] : null;
        }
    }
}
