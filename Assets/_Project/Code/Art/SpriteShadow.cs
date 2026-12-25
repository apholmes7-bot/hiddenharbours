using UnityEngine;
using HiddenHarbours.Core;   // SortingBands — the ONE place the sorting axis is partitioned

namespace HiddenHarbours.Art
{
    /// <summary>
    /// A drop-on PROJECTED SPRITE SHADOW (PR 2, ADR 0013 §"Projected shadows"). Attach it to any
    /// <see cref="SpriteRenderer"/> caster (the player, a boat, a tree, a post, a building) and it draws a
    /// flat, dark, semi-transparent, SHEARED + LENGTH-SCALED copy of that sprite on the ground — anchored at
    /// the caster's FEET — that swings and lengthens with the sun across the day: long WEST at dawn, a short
    /// NORTHWARD stub at noon, long EAST at dusk. The player reads the time of day from their shadow
    /// (P1 "The Sea Has Moods"). It fades to nothing at night and softens under overcast (the weather hook).
    ///
    /// <para><b>Reads the globals the controller already pushes — no new wiring.</b> It consumes
    /// <c>_SunDir</c> + <c>_SunElevation</c> (the sun's heading + height, for the swing/length) and
    /// <c>_ShadowStrength</c> (how firmly the shadow reads NOW — the sun being up folded with the LIVE
    /// weather; this is the weather hook, so overcast/storm genuinely softens the shadow in-game), all
    /// published every tick by <see cref="DayNightController"/>, plus the owner's
    /// <see cref="DayNightProfile"/> shadow-arc tuning. It evaluates the PURE <see cref="DayNightMath"/>
    /// projection (length / skew / alpha — all unit-tested headless) and feeds the result to ONE shared
    /// <c>HiddenHarbours/SpriteShadow</c> material (the shear runs in the shader's vertex stage; every caster
    /// shares the one material via a <see cref="MaterialPropertyBlock"/> — GPU-batch friendly, CLAUDE.md
    /// rule 7). When the cycle isn't running (a bare art scene / EditMode, no sim) it falls back to a tunable
    /// daylight hour and computes the strength locally (no weather) so the shadow still shows.</para>
    ///
    /// <para><b>Mirrors <see cref="CottageDayNight"/>'s drop-on pattern.</b> No scene wiring beyond attaching
    /// it (the editor menu "Hidden Harbours ▸ Lighting ▸ Add Sprite Shadow to Selection" batch-adds it; the
    /// "Build Shadow Test" demo shows it off). World-content / the menu add it to real casters later.</para>
    ///
    /// <para><b>It is anchored at the caster's PIVOT.</b> A projected shadow is pinned where its caster meets
    /// the ground, and that point is the pivot — the feet by contract across every rig family (ADR 0026: a
    /// tree's pivot is its TRUNK FOOT, a character's is <c>(0.5, GroundInsetPx/cellH)</c>, a shrub's and a
    /// shore plant's is the root crown). So the shear is proportional to height ABOVE THE PIVOT, which
    /// <see cref="PivotShearMap(Sprite)"/> derives from the sprite's own rect / pivot / sheet height / PPU and
    /// publishes for the vertex stage. It is NOT proportional to raw <c>uv.y</c>: uv is TEXTURE space, and every
    /// caster in production is a sliced sheet, so raw uv.y both misses the pivot and barely varies across a cell
    /// on a multi-row sheet. A caster whose pivot IS its cell-bottom-centre and whose sprite fills its texture
    /// gets <see cref="IdentityShearMap"/> and draws exactly as it always did.</para>
    ///
    /// <para><b>⚠️ WHERE THE SHADE LANDS IS A SWITCH, NOT A CONSTANT</b>
    /// (<see cref="SpriteShadowProfile.ScreenSpaceShade"/>). By default — and in every frame this project
    /// has rendered — the shadow is a dark sprite sorted ONE ORDER UNDER its caster, which darkens the
    /// GROUND and nothing else: a fisher standing in a tree's shadow draws over it at full brightness, by
    /// construction rather than by tuning. Turn the arm on and the same silhouettes are composited over
    /// the assembled frame as a MULTIPLY in the <see cref="SortingBands.SunShade"/> band — above every
    /// world sprite, below the lamps' additive glow — so whatever occupies the pixel loses the same
    /// fraction: the ground, the fisher on it, a mesh hull moored in it. Same casters, same silhouettes,
    /// same draw count; one rung up the compositing ladder. See the shader header for the trade.</para>
    ///
    /// <para><b>Determinism (rule 5).</b> The shadow is a pure function of <c>(hour, weather, profile, caster
    /// height)</c> — nothing is saved or randomised. <b>Performance (rule 7):</b> the child shadow renderer is
    /// created ONCE and POOLED (reused every frame), updated on a throttled tick with NO per-frame allocation;
    /// the heavy shear is on the GPU. Per frame a caster costs only the pose and one sprite-reference compare
    /// — static decor never gets past that compare, and only an ANIMATED caster (the walking player) pays for
    /// the silhouette swap. <b>Pixel-art faithful:</b> the shadow position is pixel-snapped to the project's
    /// PPU grid (toggleable).</para>
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class SpriteShadow : MonoBehaviour, ILampShadowCaster
    {
        private const string ShadowMaterialPath = "SpriteShadow";          // Resources/SpriteShadow.mat
        private const string ShadowShaderName   = "HiddenHarbours/SpriteShadow";

        /// <summary>Resources/SpriteShadowShade.mat — the SCREEN-SPACE SHADE arm of the same shader
        /// (<c>Blend Zero SrcColor</c>, <c>_ScreenShade 1</c>). Selected by
        /// <see cref="SpriteShadowProfile.ScreenSpaceShade"/>; the two materials differ only in that
        /// blend state and that flag, which is why the arm cannot be a property-block value.</summary>
        public const string ShadeMaterialPath = "SpriteShadowShade";

        private static readonly int IdMainTex      = Shader.PropertyToID("_MainTex");
        private static readonly int IdShadowColor  = Shader.PropertyToID("_ShadowColor");
        private static readonly int IdShadowDir    = Shader.PropertyToID("_ShadowDir");
        private static readonly int IdShadowLen    = Shader.PropertyToID("_ShadowLen");
        private static readonly int IdShadowUV     = Shader.PropertyToID("_ShadowUV");
        private static readonly int IdShadowUVPerUnit = Shader.PropertyToID("_ShadowUVPerUnit");
        private static readonly int IdShadowSelfRect = Shader.PropertyToID("_ShadowSelfRect");
        private static readonly int IdShadowCastFloor = Shader.PropertyToID("_ShadowCastFloor");
        private static readonly int IdEdgeSoftness = Shader.PropertyToID("_EdgeSoftness");
        private static readonly int IdGroundContact = Shader.PropertyToID("_GroundContact");
        private static readonly int IdSunDir        = Shader.PropertyToID("_SunDir");
        private static readonly int IdSunElevation  = Shader.PropertyToID("_SunElevation");
        private static readonly int IdShadowStrength = Shader.PropertyToID("_ShadowStrength");
        private static readonly int IdFootShade  = Shader.PropertyToID("_FootShade");
        private static readonly int IdFootTex    = Shader.PropertyToID("_FootTex");
        private static readonly int IdFootMap    = Shader.PropertyToID("_FootMap");
        private static readonly int IdFootUV     = Shader.PropertyToID("_FootUV");
        private static readonly int IdFootShape  = Shader.PropertyToID("_FootShape");
        private static readonly int IdDeckOccluderId    = Shader.PropertyToID("_HHDeckOccluderId");
        private static readonly int IdDeckOccluderIdTop = Shader.PropertyToID("_HHDeckOccluderIdTop");

        /// <summary>The shader a caster aboard a mesh hull draws through, so the hull's own parts can stand in
        /// front of it (the deck-occupant seam).</summary>
        public const string DeckOccludedShaderName = "HiddenHarbours/DeckOccludedSprite";

        // The caster's deck-occupant ids, read from its own block (see PublishDeckOccluder). The material is
        // checked only when it changes, so a caster that is not aboard pays one reference compare a tick.
        private MaterialPropertyBlock _casterBlock;
        private Material _occluderCheckedFor;
        private bool _casterAboard;

        // ONE shared fallback material for the missing-Resources path, minted at most once across ALL
        // casters (the normal path loads Resources/SpriteShadow.mat). A per-instance Material here would
        // leak one material per caster and break the shared-material GPU batching this component relies on.
        private static Material _sharedFallbackMaterial, _sharedFallbackShadeMaterial;

        // The two SHIPPED arms, resolved once for every caster in the game (the SharedProfile reasoning:
        // 438 casters must not run 438 Resources lookups for one answer). Null until first asked for.
        private static Material _legacyArmMaterial, _shadeArmMaterial;

        /// <summary>
        /// The material for the arm the profile asks for: <c>Resources/SpriteShadow.mat</c> (a dark sprite
        /// laid over the world) or <c>Resources/SpriteShadowShade.mat</c> (a multiply laid over the frame).
        ///
        /// <para>⚠️ It has to be a MATERIAL and not a property-block value, because the two arms differ in
        /// BLEND STATE — the same wall the stencil hit in tree shading PR 2: a
        /// <see cref="MaterialPropertyBlock"/> feeds shader uniforms and cannot change render state. It is
        /// two materials on ONE shader rather than two shaders, so the shear maths has exactly one
        /// transcription.</para>
        ///
        /// <para>A missing Resources material mints ONE shared runtime fallback per arm, never one per
        /// caster (that would leak a material each and break the shared-material batching). The fallback
        /// carries the arm as material FLOATS, which is also why the arm is not a shader keyword: a
        /// runtime-built material's <c>shader_feature</c> variant is stripped out of a player build and
        /// the feature then works in the editor and never in the game.</para>
        /// </summary>
        public static Material ArmMaterial(bool screenSpaceShade)
        {
            if (!screenSpaceShade)
            {
                if (_legacyArmMaterial == null) _legacyArmMaterial = Resources.Load<Material>(ShadowMaterialPath);
                if (_legacyArmMaterial != null) return _legacyArmMaterial;
                // ⚠️ NOT ??=. The null-coalescing operators use the CLR null, not Unity fake null, so a
                // destroyed material would be handed back instead of re-minted.
                if (_sharedFallbackMaterial == null) _sharedFallbackMaterial = MintFallback("SpriteShadow (runtime shared)", 0f);
                return _sharedFallbackMaterial;
            }

            if (_shadeArmMaterial == null) _shadeArmMaterial = Resources.Load<Material>(ShadeMaterialPath);
            if (_shadeArmMaterial != null) return _shadeArmMaterial;
            if (_sharedFallbackShadeMaterial == null) _sharedFallbackShadeMaterial = MintFallback("SpriteShadowShade (runtime shared)", 1f);
            return _sharedFallbackShadeMaterial;
        }

        /// <summary>One shared runtime material for an arm whose shipped asset is missing. Null if the
        /// shader itself is gone, in which case the caster simply draws no shadow.</summary>
        private static Material MintFallback(string name, float screenShade)
        {
            var shader = Shader.Find(ShadowShaderName);
            if (shader == null) return null;
            var mat = new Material(shader) { name = name };
            // Zero / SrcColor for the shade arm, SrcAlpha / OneMinusSrcAlpha for the legacy one — the
            // shader's own declared defaults are the legacy pair, so only the shade arm has to state them.
            mat.SetFloat("_ScreenShade", screenShade);
            mat.SetFloat("_SrcBlend", screenShade > 0f ? (float)UnityEngine.Rendering.BlendMode.Zero
                                                       : (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", screenShade > 0f ? (float)UnityEngine.Rendering.BlendMode.SrcColor
                                                       : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            return mat;
        }

        /// <summary>Resources/SpriteShadowProfile.asset — the owner's look dials (optional; defaults otherwise).</summary>
        public const string ProfileResourcePath = "SpriteShadowProfile";

        // ONE profile across every caster in the game — a shadow's look is a property of the WORLD's sun,
        // not of the thing standing in it, and 438 casters resolving their own would be 438 Resources
        // lookups for one answer.
        private static SpriteShadowProfile _sharedShadowProfile;

        /// <summary>
        /// The look profile in force for every caster: <c>Resources/SpriteShadowProfile</c> if the owner has
        /// shipped one, otherwise the built-in default — which carries the component's own historical
        /// numbers, so a project with no asset renders exactly the pre-PR frame.
        ///
        /// <para>Settable so a test can drive a dial without an asset on disk. ⚠️ It is STATIC and therefore
        /// leaks between tests: set it back to <c>null</c> in TearDown to fall back to the shipped asset.</para>
        /// </summary>
        public static SpriteShadowProfile SharedProfile
        {
            get
            {
                if (_sharedShadowProfile == null)
                    _sharedShadowProfile = Resources.Load<SpriteShadowProfile>(ProfileResourcePath);
                if (_sharedShadowProfile == null)
                    _sharedShadowProfile = SpriteShadowProfile.CreateDefault();
                return _sharedShadowProfile;
            }
            set => _sharedShadowProfile = value;
        }

        // The GROUND-CONTACT pool's quad: ONE 1x1-world-unit sprite shared by every caster, scaled into an
        // ellipse per caster by the transform. Its texels are never read — the shader draws a radial
        // falloff from the quad's uv in pool mode — so a 4 px white square is the whole texture.
        private static Sprite _sharedPoolSprite;

        private static Sprite PoolSprite()
        {
            if (_sharedPoolSprite != null) return _sharedPoolSprite;
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false)
            {
                name = "SpriteShadowPool",
                hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            var px = new Color32[16];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            tex.Apply();
            // 4 px at 4 PPU = exactly one world unit, pivoted at its centre: the transform's scale then IS
            // the pool's diameter, which is what makes the ellipse one multiply instead of a mesh.
            _sharedPoolSprite = Sprite.Create(tex, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f);
            _sharedPoolSprite.name = "SpriteShadowPool";
            _sharedPoolSprite.hideFlags = HideFlags.DontSave;
            return _sharedPoolSprite;
        }

        // 🔴 THE LOOK LIVES ON THE PROFILE, NOT HERE (tree shading PR 2). Darkness, colour, the length
        // curve, the cap and the edge feather used to be [SerializeField]s on this component — and
        // AcadianTreeCatalog attaches it with NO per-tree dials, so the length of a dawn rake was a
        // constant in a C# file that the owner could not reach without a code change and a re-plant.
        // They are now Resources/SpriteShadowProfile.asset, read through SharedProfile below. What stays
        // here is per-caster MACHINERY: where this caster's feet are, what it does with no clock, how
        // often it recomputes, the pixel grid it snaps to, and where it sorts.
        //
        // ⚠️ Every SpriteShadow in the project was at the code defaults when they moved (verified across
        // every scene and prefab), so nothing lost a hand-tuned value. Stale keys left in scene YAML are
        // ignored by Unity and cost a re-save nobody needs to make.

        [Header("Sorting")]
        [Tooltip("How far UNDER the caster the shadow sorts (sorting-order offset, negative = behind). The " +
                 "shadow must draw beneath its caster and beneath things in front.")]
        [SerializeField] private int _sortingOffset = -1;

        [Tooltip("Snap the shadow's anchor to the pixel grid so it stays crisp pixel art (no shimmer as it " +
                 "swings). Off = smooth sub-pixel motion.")]
        [SerializeField] private bool _pixelSnap = true;

        [Tooltip("Pixels-per-unit the snap uses (match the project's sprite PPU). Ignored when snap is off.")]
        [Min(1f)] [SerializeField] private float _pixelsPerUnit = 32f;

        [Header("Caster")]
        [Tooltip("Does this caster get a GROUND-CONTACT pool at its feet (when the profile's radius and " +
                 "height gate would give it one)? On for the things the pool was built for — a tree, a " +
                 "shrub, anything with mass overhead. OFF for a tall THIN caster: a lamp post is over " +
                 "three metres and has no crown, so the profile's height gate would put a shade disc " +
                 "under it, and under a lamp post is the one patch of ground that is not in shade.")]
        [SerializeField] private bool _castsGroundContact = true;

        /// <summary>Whether this caster draws the profile's ground-contact pool. See the tooltip: the
        /// profile's gate is a HEIGHT, which is a proxy for mass overhead, and a lamp post is the case
        /// where the proxy misfires.</summary>
        public bool CastsGroundContact
        {
            get => _castsGroundContact;
            set => _castsGroundContact = value;
        }

        [Tooltip("Does this caster draw the profile's narrow TRUNK-FOOT shade at its pivot instead of the round " +
                 "pool? Set from the sun-caster rules (the tree classes). Off by default: nothing that is not " +
                 "named a trunk draws one.")]
        [SerializeField] private bool _castsTrunkFoot = false;

        /// <summary>Whether this caster draws the trunk-foot shade (it then draws no round pool).</summary>
        public bool CastsTrunkFoot
        {
            get => _castsTrunkFoot;
            set => _castsTrunkFoot = value;
        }

        [Tooltip("Does this caster throw LAMP shadows (LampShadowSystem)? On for anything standing on ground or " +
                 "deck. OFF for a mark that floats: the water round a buoy takes no lamp shadow, so a can near a " +
                 "pier-head lantern must not lay a dark spike across open water. Set from the sun-caster rules' " +
                 "Floats flag; the sun shadow is unaffected.")]
        [SerializeField] private bool _castsLampShadow = true;

        /// <summary>Whether this caster is a lamp-shadow candidate at all. See the tooltip.</summary>
        public bool CastsLampShadow
        {
            get => _castsLampShadow;
            set => _castsLampShadow = value;
        }

        [Tooltip("World-Y of the caster's FEET below its transform origin (metres). 0 = the transform sits at " +
                 "the feet. Used to anchor the shadow at the ground and to measure the caster's height.")]
        [SerializeField] private float _footOffset = 0f;

        /// <summary>
        /// World-Y of the caster's feet below its transform origin, metres - where the shadow's anchor
        /// is taken from.
        ///
        /// <para><b>It moves the shadow, not the shear.</b> The projected LENGTH comes from
        /// <c>CasterWorldHeight()</c>, which measures the sprite; this only says where on the ground
        /// the projection starts. That distinction is what lets a FLYING caster work:
        /// <see cref="GullFlock"/> lifts a gull's transform up the screen by its altitude and sets this
        /// to the same number, so the shadow stays down at the pivot and the bird descends onto it -
        /// at the size it would have had standing there, not a shadow inflated by how high it is.
        /// </para>
        /// </summary>
        public float FootOffset
        {
            get => _footOffset;
            set => _footOffset = value;
        }

        // ── the cast floor ──────────────────────────────────────────────────────────────────────────
        private float _castFloorBelowPivot = float.PositiveInfinity;

        /// <summary>
        /// How far BELOW the pivot, in the caster's local units, its picture still casts; rows drawn lower than
        /// that receive the shadow but throw no silhouette of their own.
        /// Infinity (the default) is no floor: every caster casts exactly as before. Set by
        /// <see cref="SunCasterInstaller"/> from a <see cref="SunCastFloor"/> on the caster: a building whose
        /// pivot is the centre of its ground footprint draws its front wall below the pivot, and low entry steps
        /// drawn out below that wall's foot would otherwise rake south like a wall-high slab.
        /// </summary>
        public float CastFloorBelowPivot
        {
            get => _castFloorBelowPivot;
            set
            {
                float next = value >= 0f ? value : float.PositiveInfinity;
                if (next.Equals(_castFloorBelowPivot)) return;
                _castFloorBelowPivot = next;
                if (isActiveAndEnabled && _shadow != null) Tick();   // published at once, not at the next refresh
            }
        }

        /// <summary>The value published to the shader when there is no floor: far below any picture.</summary>
        public const float NoCastFloor = -1000000f;

        /// <summary>
        /// The cast floor in the shader's units (caster heights above the pivot, the same as its upFrac) for a
        /// floor <paramref name="metresBelowPivot"/> under the pivot of a caster
        /// <paramref name="casterLocalHeight"/> tall. No floor (infinite, NaN or negative) or no height gives
        /// <see cref="NoCastFloor"/>. Pure.
        /// </summary>
        public static float CastFloorUpFrac(float metresBelowPivot, float casterLocalHeight)
        {
            if (!(metresBelowPivot >= 0f) || float.IsInfinity(metresBelowPivot) || !(casterLocalHeight > 1e-6f))
                return NoCastFloor;
            return -metresBelowPivot / casterLocalHeight;
        }

        // ── a caster in the air ─────────────────────────────────────────────────────────────────────
        // Everything above treats the caster as an upright standee, which is right for a tree, a post or
        // a figure and wrong for a bird on the wing: seen by the sun a flying gull is FLAT, so its shadow
        // keeps roughly its own outline at every hour. Stretched by the dusk multiplier instead, a gull's
        // few-pixel-tall silhouette became a 2.5 m sliver on the water that nobody could read as a bird.
        private float _heightAboveGround;
        // What the last Tick folded in, so LateUpdate re-ticks only when the visible result would move.
        private float _tickedAloftWeight, _tickedAloftAlpha = 1f;

        /// <summary>
        /// How high above the ground the caster is, metres (0 = standing on it, the default for every
        /// caster). Above 0 the caster is treated as FLAT to the sun rather than upright: its rake is capped
        /// at <see cref="SpriteShadowProfile.AloftMaxLength"/> (eased in over
        /// <see cref="SpriteShadowProfile.AloftBlendMetres"/>, so a take-off or a landing never jumps) and its
        /// darkness fades with height toward <see cref="SpriteShadowProfile.AloftFarAlpha"/>. Set by the owner
        /// that knows the height (<see cref="GullFlock"/>); a gull standing on the ground or a post sets 0
        /// and keeps the normal standing shadow. Not the <see cref="FootOffset"/>, which only moves the anchor.
        /// </summary>
        public float HeightAboveGround
        {
            get => _heightAboveGround;
            set => _heightAboveGround = value > 0f ? value : 0f;
        }

        /// <summary>The smallest change in the aloft weight or fade that is worth an extra tick between the
        /// throttled ones. A climbing bird re-ticks a few times a second, a cruising one never.</summary>
        private const float AloftRetickStep = 0.02f;

        /// <summary>
        /// How far a caster at <paramref name="heightMetres"/> has gone from STANDING (0) to FLAT (1):
        /// smoothstep over <paramref name="blendMetres"/>, so value and rate are continuous through a take-off.
        /// A blend of 0 is a switch at the first centimetre. Pure, allocation-free.
        /// </summary>
        public static float AloftWeight(float heightMetres, float blendMetres)
        {
            if (!(heightMetres > 0f)) return 0f;
            if (!(blendMetres > 0f)) return 1f;
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(heightMetres / blendMetres));
        }

        /// <summary>
        /// The length multiplier a caster actually rakes by: the standing multiplier, capped at
        /// <paramref name="aloftCap"/> in proportion to how far aloft it is. Never LONGER than standing (a cap
        /// above the standing value is no change), so the noon stub is untouched and only the low-sun
        /// stretch is taken away from a bird in the air.
        /// </summary>
        public static float AloftLengthMultiplier(float standingMultiplier, float aloftWeight, float aloftCap)
        {
            float flat = Mathf.Min(standingMultiplier, Mathf.Max(0f, aloftCap));
            return Mathf.Lerp(standingMultiplier, flat, Mathf.Clamp01(aloftWeight));
        }

        /// <summary>
        /// The fraction of its darkness a caster's shadow keeps at <paramref name="heightMetres"/>: 1 on the
        /// ground, falling evenly to <paramref name="farAlpha"/> at <paramref name="fadeMetres"/> and held
        /// there above it. A fade height of 0 drops straight to the far value once airborne.
        /// </summary>
        public static float AloftAlphaScale(float heightMetres, float fadeMetres, float farAlpha)
        {
            if (!(heightMetres > 0f)) return 1f;
            float far = Mathf.Clamp01(farAlpha);
            if (!(fadeMetres > 0f)) return far;
            return Mathf.Lerp(1f, far, Mathf.Clamp01(heightMetres / fadeMetres));
        }

        private bool _castOnWalkingDeck;
        // A supported pallet already has its contact on the host and shares its ground shadow.
        // Projecting another standing silhouette here paints a second shadow across the cab.
        private ILiftable _load;
        private bool _onBed;
        private bool CasterVisible => !_onBed && _caster != null && !(_artExcluded && _silhouetteOverride == null) && !Quiet &&
            (_caster.enabled || (_castOnWalkingDeck && DeckStance.IsActive));

        // ── what the shadow traces when the caster is drawn some other way ─────────────────────────
        private Sprite _silhouetteOverride;

        /// <summary>
        /// The outline this caster's shadow traces INSTEAD of its own sprite, or null for its own sprite
        /// (the default). For an owner that draws the caster as something else while its sprite stays
        /// enabled and hidden: the player's mesh figure (<see cref="MeshFigureCastSilhouette"/>), whose
        /// hidden body sprite otherwise cast the old standing pose whatever he was doing. The override is
        /// in the caster's local space with its feet at the sprite's pivot, and it is never flipped (it is
        /// already the drawn shape). Visibility is unchanged: still the caster's own rules.
        /// </summary>
        public Sprite SilhouetteOverride
        {
            get => _silhouetteOverride;
            set
            {
                if (value == _silhouetteOverride) return;
                _silhouetteOverride = value;
                _lastSprite = null;                    // force the silhouette re-sync onto the new outline
                if (isActiveAndEnabled) Tick();
            }
        }

        /// <summary>
        /// Where the override's feet stand relative to the caster's, world metres (zero by default, and
        /// ignored without an override). For a mesh figure drawn away from its hidden body: a moored
        /// skipper stands on his deck while his body stays at the hull's pivot, and his shadow was cast from
        /// the pivot, as a fragment of him clipped by the outline's window (the 12-17 sixth review: a hooked
        /// mark on the wall by the doorway and dark fragments on the deck where he used to stand).
        /// </summary>
        public Vector3 SilhouetteFeetShift { get; set; }

        private Vector3 CastShift => _silhouetteOverride != null ? SilhouetteFeetShift : Vector3.zero;

        /// <summary>Whether the caster's own visibility rules would show a shadow now, whatever its shape:
        /// an owner that traces an override asks this first, so nothing is traced for a shadow nobody
        /// sees (the rower at the oars, whose body is disabled off a walking deck).</summary>
        public bool WouldCast => !_onBed && isActiveAndEnabled && _caster != null && !Quiet &&
            (_caster.enabled || (_castOnWalkingDeck && DeckStance.IsActive));

        /// <summary>The sprite the shadow is cast from this frame: the override, else the caster's own.</summary>
        private Sprite CastSprite => _silhouetteOverride != null ? _silhouetteOverride
                                     : _caster != null ? _caster.sprite : null;

        /// <summary>
        /// True: this caster throws no silhouette, no ground pool and no lamp shadow, whatever its sprite
        /// does, until cleared (picked up at the next refresh). For an owner that draws the caster some
        /// other way for a while: the player's mesh swimming (ADR 0061), whose hidden body sprite would
        /// otherwise cast an upright ghost on the water. Not the installers' enable switch, which they own.
        /// </summary>
        public bool Quiet { get; set; }

        // ── excluded art: a cell that must cast nothing ─────────────────────────────────────────────
        // SunCasterRules says splash, spray, foam, shade and the rest cast no shadow. The installer asks
        // that ONCE, when it decides to attach, and an owner that attaches its own caster (GullFlock)
        // never asks at all, so an ANIMATED caster kept casting when its sprite swapped onto an excluded
        // cell: a gull's splash row threw the spray's silhouette on the water. The caster now asks on
        // every swap, through the renderer's own sprite-change callback, so it stands down in the same
        // frame the cell lands and returns the frame it leaves. Only the CELL half of the rule is asked
        // here: the object half (name, UI canvas) cannot change while a sprite animates, and it stays
        // the installer's and the audit's.
        private bool _artExcluded;
        private Sprite _artCheckedSprite;
        private bool _artChecked;
        private UnityEngine.Events.UnityAction<SpriteRenderer> _onSpriteChanged;

        /// <summary>The caster's current sprite is excluded art (<see cref="SunCasterRules.IsExcludedSprite"/>),
        /// so it draws no silhouette, no ground pool and no lamp shadow until the sprite leaves it.</summary>
        public bool StandsDownForExcludedArt => _artExcluded;

        /// <summary>Whether either pooled child (the silhouette or the ground-contact pool) is drawing.</summary>
        public bool IsDrawing => (_shadow != null && _shadow.enabled) || (_pool != null && _pool.enabled);

        private static SunCasterRules s_artRules;
        private static bool s_artRulesLoaded;
        // One answer per distinct sprite: Sprite.name allocates, and a walking figure swaps several times a
        // second. A gull sheet is 384 cells; the bound only keeps runtime-minted sprites from piling up.
        internal const int ExcludedSpriteCacheBound = 4096;
        private static readonly System.Collections.Generic.Dictionary<Sprite, bool> s_excludedSprites = new();
        // Prewarmed sheets are finite and their owners never ask twice, so the bound must not evict them:
        // a long session's other art would send every bird back to Sprite.name in the middle of a frame.
        private static readonly System.Collections.Generic.Dictionary<Sprite, bool> s_prewarmedSprites = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetExcludedArtCache()
        {
            s_artRules = null;
            s_artRulesLoaded = false;
            s_excludedSprites.Clear();
            s_prewarmedSprites.Clear();
        }

        /// <summary>
        /// Settle the excluded-art verdict for every sprite of a sheet up front, off the hot path. The first
        /// ask for a sprite reads <c>Sprite.name</c> (a managed string per call), so an animated caster that
        /// meets a cell for the first time mid-tick would allocate; an owner that knows its whole sheet
        /// (GullFlock) prewarms it once at setup and its ticks then only ever hit the cache.
        /// </summary>
        public static void PrewarmExcludedArt(System.Collections.Generic.IReadOnlyList<Sprite> sprites)
        {
            if (sprites == null) return;
            for (int i = 0; i < sprites.Count; i++)
            {
                Sprite sprite = sprites[i];
                if (sprite == null) continue;
                bool excluded = IsExcludedSprite(sprite);
                if (s_artRules != null) s_prewarmedSprites[sprite] = excluded;
            }
        }

        /// <summary>Whether a verdict for this sprite is already cached (tests prove the cache with it).</summary>
        internal static bool HasExcludedArtVerdict(Sprite sprite)
            => sprite != null && (s_prewarmedSprites.ContainsKey(sprite) || s_excludedSprites.ContainsKey(sprite));

        internal static bool IsExcludedSprite(Sprite sprite)
        {
            if (sprite == null) return false;
            if (!s_artRulesLoaded)
            {
                s_artRules = Resources.Load<SunCasterRules>(nameof(SunCasterRules));
                s_artRulesLoaded = true;
            }
            if (s_artRules == null) return false;
            if (s_prewarmedSprites.TryGetValue(sprite, out bool excluded)) return excluded;
            if (s_excludedSprites.TryGetValue(sprite, out excluded)) return excluded;
            if (s_excludedSprites.Count >= ExcludedSpriteCacheBound) s_excludedSprites.Clear();
            excluded = s_artRules.IsExcludedSprite(sprite);
            s_excludedSprites.Add(sprite, excluded);
            return excluded;
        }

        /// <summary>Re-ask the rule when the sprite moved. One reference compare when it did not.</summary>
        private void RefreshArtExclusion()
        {
            if (_caster == null) _caster = GetComponent<SpriteRenderer>();
            if (_caster == null) return;
            Sprite sprite = _caster.sprite;
            if (_artChecked && sprite == _artCheckedSprite) return;
            _artChecked = true;
            _artCheckedSprite = sprite;
            bool excluded = IsExcludedSprite(sprite);
            if (excluded == _artExcluded) return;
            _artExcluded = excluded;
            if (excluded)
            {
                // Off NOW, not at the next tick: the frame the splash lands must not draw its shade.
                if (_shadow != null) _shadow.enabled = false;
                if (_pool != null) _pool.enabled = false;
            }
            else if (isActiveAndEnabled)
            {
                Tick();   // back on in the same frame, at the current sun alpha
            }
        }

        private void OnSpriteChanged(SpriteRenderer changed) => RefreshArtExclusion();

        /// <summary>
        /// Attach once, optionally keeping the fisher's hidden body as the walking-deck silhouette.
        /// Core's stance clears at the helm; the renderer's own visibility remains its owner's decision.
        /// Existing caster profile, contact and pivot settings are preserved.
        /// </summary>
        public static SpriteShadow Attach(SpriteRenderer renderer, bool castOnWalkingDeck = false)
        {
            if (renderer == null) return null;
            var caster = renderer.GetComponent<SpriteShadow>();
            if (caster == null)
            {
                if (!renderer.enabled) return null;
                caster = renderer.gameObject.AddComponent<SpriteShadow>();
            }
            if (caster._castOnWalkingDeck != castOnWalkingDeck)
            {
                caster._castOnWalkingDeck = castOnWalkingDeck;
                if (caster.isActiveAndEnabled) caster.Tick();
            }
            return caster;
        }

        [Header("Sun (when no clock is running)")]
        [Tooltip("Hour (0..24) used for the sun arc when the day/night cycle isn't pushing the globals yet " +
                 "(EditMode / a bare art scene), so the demo shadow still shows. Ignored once the cycle runs.")]
        [Range(0f, 24f)] [SerializeField] private float _fallbackHour = 10f;

        [Tooltip("How often (Hz) the shadow is recomputed. The sun is slow; a few Hz is plenty and cheap.")]
        [Min(1f)] [SerializeField] private float _refreshHz = 10f;

        [Tooltip("Optional explicit profile for the shadow arc + weather fade. Leave empty to use " +
                 "Resources/DayNightProfile (the same the controller uses), or a built-in default.")]
        [SerializeField] private DayNightProfile _profile;

        private SpriteRenderer _caster;
        private SpriteRenderer _shadow;          // the pooled child renderer (created once)
        private SpriteRenderer _pool;            // the pooled GROUND-CONTACT child (created once, may stay off)
        private MaterialPropertyBlock _mpb;
        private DayNightProfile _resolvedProfile;
        private float _timer;
        private Sprite _lastSprite;
        private Texture _lastTexture;    // the caster's current SHEET — rewriting the block is gated on it
        // The affine map uv.y -> height above the PIVOT, in caster heights (see PivotShearMap). Cached because
        // it is pure sprite geometry: it only moves when the caster's sprite moves to a different CELL, and it
        // is IDENTICAL across the frames of one animation row, so a walking fisher recomputes it once per
        // turn rather than once per step. Identity until a sprite arrives.
        private Vector2 _shearMap = IdentityShearMap;
        // The mask pass draws this same sprite unprojected. Use the cell's world height
        // in both passes so sheet padding and off-centre pivots cancel out.
        private Vector4 HeightMap(float height) => new Vector4(_shearMap.x, _shearMap.y, height, _heightAboveGround);
        private bool _receivesShade;
        // uv per OBJECT unit for the current cell — (ppu / texWidth, ppu / texHeight). The shade arm needs
        // it to convert the vertex shear back into texture space and find the caster's own texel under a
        // shade fragment; see UvPerObjectUnit. Cached and republished exactly like _shearMap.
        private Vector2 _uvPerUnit = Vector2.one;
        // The caster's CELL on its sheet, in uv (xMin, yMin, xMax, yMax): where the self lookup may land.
        private Vector4 _cellUvRect = FullSheetUvRect;

        /// <summary>
        /// The map for a caster whose pivot IS its cell-bottom-centre and whose sprite fills its whole texture:
        /// <c>upFrac == uv.y</c>. This is exactly what the shader did for every caster before the pivot anchor
        /// was fixed, so such a caster renders byte-for-byte as it did — the negative control.
        /// </summary>
        public static readonly Vector2 IdentityShearMap = new Vector2(1f, 0f);

        /// <summary>
        /// <b>The pivot anchor, as a pure function.</b> Returns <c>(x, y)</c> such that
        /// <c>upFrac = uv.y * x + y</c> is the vertex's height above the caster's PIVOT measured in CASTER
        /// HEIGHTS — so <c>upFrac == 0</c> exactly at the pivot (the feet, where the caster meets the ground)
        /// and <c>1</c> one caster-height above it. That is what the shear must be proportional to: a projected
        /// shadow's length is set by height ABOVE THE GROUND, and the ground is the pivot (ADR 0026).
        ///
        /// <para>It is the inverse of the sprite's own texture mapping, which is
        /// <c>uv.y = (rectBottomPx + pivotPx + localY * ppu) / sheetHeightPx</c>. Inverting and dividing by the
        /// caster height gives the two coefficients below. Because it inverts only the texture mapping — which
        /// FullRect and Tight meshes share — it is exact for both, and the trees are Tight.</para>
        ///
        /// <para><b>Why it cannot just be <c>uv.y</c>.</b> uv is TEXTURE space. Every caster in production is a
        /// sliced sheet, so a cell on the top row of a 4-row shrub sheet has uv.y in [0.75, 1.0]: raw uv.y both
        /// misses the pivot and barely varies across the sprite. Deriving the map from the sheet's own geometry
        /// is what makes one component correct for a 1-row tree sheet, a 4-row shrub sheet and an 8-row
        /// character sheet alike.</para>
        ///
        /// <para>Degenerate input (no sheet, no height, a nonsense PPU) returns
        /// <see cref="IdentityShearMap"/> — the old behaviour — rather than a divide-by-zero that would blow
        /// the silhouette to infinity. Pure / deterministic / allocation-free.</para>
        /// </summary>
        /// <param name="sheetHeightPx">Height of the whole TEXTURE the sprite is sliced from, in pixels.</param>
        /// <param name="rectBottomPx">The sprite cell's bottom edge within that texture, in pixels.</param>
        /// <param name="pivotPx">The pivot's height above the cell's bottom edge, in pixels.</param>
        /// <param name="pixelsPerUnit">The sprite's own PPU.</param>
        /// <param name="casterLocalHeight">The caster's height in local units — the sprite's bounds height, the
        /// same quantity the shear length is scaled by.</param>
        public static Vector2 PivotShearMap(float sheetHeightPx, float rectBottomPx, float pivotPx,
                                            float pixelsPerUnit, float casterLocalHeight)
        {
            float denom = pixelsPerUnit * casterLocalHeight;
            if (!(sheetHeightPx > 0f) || !(denom > 1e-6f)) return IdentityShearMap;
            return new Vector2(sheetHeightPx / denom, -(rectBottomPx + pivotPx) / denom);
        }

        /// <summary>
        /// <see cref="PivotShearMap(float,float,float,float,float)"/> read off a live sprite. A null sprite (or
        /// one with no readable sheet) maps to <see cref="IdentityShearMap"/>.
        /// </summary>
        public static Vector2 PivotShearMap(Sprite sprite)
        {
            if (sprite == null || sprite.texture == null) return IdentityShearMap;
            // sprite.rect is the CELL within the source texture and sprite.pivot is in pixels from that cell's
            // bottom-left — the pair Unity's own slicing writes. (A packed SpriteAtlas would need textureRect /
            // textureRectOffset instead; this project ships none, and adding one is an ADR-level change.)
            return PivotShearMap(sprite.texture.height, sprite.rect.y, sprite.pivot.y,
                                 sprite.pixelsPerUnit, sprite.bounds.size.y);
        }

        /// <summary>
        /// <b>How much uv one OBJECT unit of the caster's quad spans, as a pure function</b> — the inverse
        /// of the sprite's own <c>pos = (uv × textureSize − offset) / ppu</c> mapping, so it is exactly
        /// <c>ppu / textureSize</c> on each axis.
        ///
        /// <para>The shade arm shears in the VERTEX stage, which leaves a fragment carrying its own texel
        /// (<c>uv</c>) while sitting at the screen point of a DIFFERENT texel — the one the caster itself
        /// draws there, at <c>uv + shear × this</c>. That is what lets the shade refuse to darken its own
        /// caster, the rule the lamp shader states as "a shadow never darkens ITS OWN CASTER".</para>
        ///
        /// <para>It is exact for FullRect AND Tight sprite meshes for the same reason
        /// <see cref="PivotShearMap(Sprite)"/> is: it inverts only the texture mapping, which both share,
        /// and never touches the mesh's own bounds. A null / textureless sprite or a nonsense PPU returns
        /// <see cref="Vector2.one"/>, which is the unit-square case and shears nothing away.</para>
        /// </summary>
        public static Vector2 UvPerObjectUnit(Sprite sprite)
        {
            if (sprite == null || sprite.texture == null) return Vector2.one;
            float ppu = sprite.pixelsPerUnit;
            int w = sprite.texture.width, h = sprite.texture.height;
            if (!(ppu > 1e-6f) || w <= 0 || h <= 0) return Vector2.one;
            return new Vector2(ppu / w, ppu / h);
        }

        /// <summary>
        /// <b>The ground-contact pool's ellipse, as a pure function.</b> Returns the quad's WORLD size
        /// <c>(width, height)</c> for a caster of <paramref name="casterWorldWidth"/> at a profile
        /// <paramref name="radius"/>: the width is the pool's diameter, and the height is that diameter
        /// squashed to the GROUND PLANE.
        ///
        /// <para>The squash is <see cref="SpriteLightMath.GroundDepthScale"/> — <c>sin(40°)</c>, the same
        /// factor the lit-sprite path carries and the reason a circle lying flat on the ground reads as an
        /// ellipse under this camera. Taking it from there rather than restating 0.6428 is what stops the
        /// shade and the light disagreeing about what the ground plane is if the camera is ever re-pitched.</para>
        ///
        /// <para>Sizing from the caster's own drawn WIDTH is what lets one dial serve a 4.9 m spruce and a
        /// 0.4 m shore plant with no per-species table: a crown's footprint is about as wide as the crown.
        /// A radius of 0 returns <see cref="Vector2.zero"/> — no pool, which is the built-in default and the
        /// pre-PR frame.</para>
        /// </summary>
        public static Vector2 GroundContactSize(float casterWorldWidth, float radius)
        {
            if (!(radius > 0f) || !(casterWorldWidth > 0f)) return Vector2.zero;
            float diameter = 2f * radius * casterWorldWidth;
            return new Vector2(diameter, diameter * SpriteLightMath.GroundDepthScale);
        }

        /// <summary>
        /// <b>How many sorting orders a shadow drops when it is sorted by its FAR END, as a pure function.</b>
        ///
        /// <para>A shadow is a flat thing lying on the ground from the caster's feet to a tip
        /// <c>shadowDirY x worldLength</c> metres NORTH. Y-sort gives a sprite
        /// <see cref="SortingBands.OrdersPerMetre"/> more order per metre SOUTH, so a point that far north
        /// belongs that many orders LOWER — and this returns the (negative) difference.</para>
        ///
        /// <para><b>Why it is worth doing.</b> Sorted at the caster's own feet, a rake is drawn AFTER every
        /// sprite it crosses on its way north, so a neighbouring tree wears the caster's crown as a
        /// tree-shaped blot across its own canopy. Sorted by the tip it slides UNDER them all, and a tree
        /// standing in a shadow simply draws over it. Neither is a real shading model — the honest one is a
        /// receiver that knows it is in shade — but one puts a blot on a canopy and the other does not, and
        /// this one costs an integer.</para>
        ///
        /// <para>⚠️ It uses <see cref="SortingBands.OrdersPerMetre"/> rather than a number of its own,
        /// because a shadow that dropped by a different metre-to-order rate than the Y-sort it is competing
        /// with would slide past the wrong neighbours as the sun swung.</para>
        /// </summary>
        public static int FarEndSortingDelta(float shadowDirY, float worldLength, float ordersPerMetre)
            => -Mathf.RoundToInt(shadowDirY * worldLength * ordersPerMetre);

        private void Reset() => _caster = GetComponent<SpriteRenderer>();

        private void Awake()
        {
            _caster = GetComponent<SpriteRenderer>();
            _load = GetComponentInParent<ILiftable>();
            _onBed = _load?.Support == LoadSupportKind.VehicleBed;
            _mpb = new MaterialPropertyBlock();
            _resolvedProfile = _profile != null ? _profile : Resources.Load<DayNightProfile>("DayNightProfile");
            if (_resolvedProfile == null) _resolvedProfile = DayNightProfile.CreateDefault();
            EnsureShadow();
            // Registered for the component's whole life, not per enable: a caster the installer culls by
            // distance (disabled) must still know what it is showing when it is switched back on.
            if (_caster != null)
            {
                _onSpriteChanged ??= OnSpriteChanged;
                _caster.RegisterSpriteChangeCallback(_onSpriteChanged);
            }
            RefreshArtExclusion();
        }

        private void OnDestroy()
        {
            if (_caster != null && _onSpriteChanged != null) _caster.UnregisterSpriteChangeCallback(_onSpriteChanged);
        }

        private void OnEnable()
        {
            if (_shadow != null) _shadow.enabled = true;
            // NOT switched on here: TickPool decides, and the profile may want no pool at all.
            
            _timer = 0f;
            Tick();   // correct on the first frame, not a stale default
            // Every sun caster is a LAMP caster too (ADR 0016, lights PR B): the lamp-shadow system draws
            // its own pooled quads from this caster's silhouette and touches nothing of this component's
            // — the sun shadow above is byte-identical with or without a lamp in range.
            LampShadowSystem.RegisterCaster(this);
            CausticShadowMask.Register(_shadow);
            PondShadow.Register(_shadow);   // after the mask, for the visible shade only
        }

        private void OnDisable()
        {
            if (_shadow != null) _shadow.enabled = false;   // pooled, not destroyed — reused on re-enable
            if (_pool != null) _pool.enabled = false;
            LampShadowSystem.UnregisterCaster(this);
            CausticShadowMask.Unregister(_shadow);
            PondShadow.Unregister(_shadow);
        }

        /// <summary>
        /// This caster as the lamp-shadow system sees it: its feet (the pivot, shifted down by the foot
        /// offset exactly as <see cref="PoseShadow"/> anchors the sun shadow), the world rect its sprite
        /// CELL fills, and the sheet + cell uv the shader samples the silhouette from. A disabled or
        /// sprite-less caster has nothing to throw.
        /// </summary>
        public bool TryGetLampShadowCaster(out LampShadowCasterState state)
        {
            state = default;
            if (!_castsLampShadow) return false;   // a floating mark: open water takes no lamp shadow
            if (_caster == null) _caster = GetComponent<SpriteRenderer>();
            if (!CasterVisible) return false;
            Sprite sprite = CastSprite;
            if (sprite == null || sprite.texture == null) return false;
            bool flipX = _silhouetteOverride == null && _caster.flipX;   // an override is the drawn shape
            bool flipY = _silhouetteOverride == null && _caster.flipY;

            Vector3 foot = transform.TransformPoint(new Vector3(0f, -_footOffset, 0f)) + CastShift;
            LampShadowMath.SpriteWorldRect(
                (Vector2)(transform.position + CastShift), transform.lossyScale, sprite.rect, sprite.pivot,
                sprite.pixelsPerUnit, flipX, flipY, out Vector2 min, out Vector2 max);

            state.Foot = new Vector2(foot.x, foot.y);
            state.RectMin = min;
            state.RectMax = max;
            state.Sheet = sprite.texture;
            state.UvRect = LampShadowMath.SpriteUvRect(
                sprite.rect, sprite.texture.width, sprite.texture.height, flipX, flipY);
            return state.IsValid;
        }

        private void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = _refreshHz > 0f ? 1f / _refreshHz : 0.1f;
            Tick();
        }

        // The pose AND the silhouette must follow the caster every frame (it can move/animate faster than
        // the throttle); both are cheap, and the heavier light recompute stays throttled in Update.
        private void LateUpdate()
        {
            if (_load != null && _onBed != (_load.Support == LoadSupportKind.VehicleBed))
            {
                _onBed = _load.Support == LoadSupportKind.VehicleBed;
                Tick();
            }
            SyncSilhouette();
            PoseShadow();
            SyncFootOffset();
            SyncAloft();
        }

        /// <summary>
        /// Re-tick between the throttled ticks when the caster's height has moved its shadow visibly: a gull
        /// landing goes from flat to standing in well under a second, and at 10 Hz the dusk rake would grow
        /// in visible steps. Everything on the ground (height 0, weight 0, fade 1) pays two compares.
        /// </summary>
        private void SyncAloft()
        {
            if (_heightAboveGround <= 0f && _tickedAloftWeight <= 0f && _tickedAloftAlpha >= 1f) return;
            SpriteShadowProfile look = SharedProfile;
            float w = AloftWeight(_heightAboveGround, look.AloftBlendMetres);
            float a = AloftAlphaScale(_heightAboveGround, look.AloftFadeMetres, look.AloftFarAlpha);
            if (Mathf.Abs(w - _tickedAloftWeight) < AloftRetickStep && Mathf.Abs(a - _tickedAloftAlpha) < AloftRetickStep
                && !(w == 0f && _tickedAloftWeight > 0f) && !(a == 1f && _tickedAloftAlpha < 1f))
                return;
            Tick();
        }

        // The foot offset the shadow's block last carried, in the shadow's LOCAL units (NaN = never).
        private float _publishedFootLocal = float.NaN;

        /// <summary>
        /// The foot offset in the shadow sprite's local units - what the shader subtracts to find the
        /// caster's own texel (see <see cref="SyncFootOffset"/>). <c>_footOffset</c> is in the CASTER's
        /// local units (PoseShadow anchors at <c>TransformPoint(0, -_footOffset)</c>), so it is carried
        /// across by the two lossy scales - equal for the planted child, which takes localScale 1.
        /// </summary>
        private float FootOffsetLocal() => FootOffsetInShadowUnits(
            _footOffset, transform.lossyScale.y,
            _shadow != null ? _shadow.transform.lossyScale.y : transform.lossyScale.y);

        /// <summary>A caster-local foot offset in its shadow's local units (the ratio of the two lossy Y
        /// scales; a degenerate shadow scale passes the offset through).</summary>
        public static float FootOffsetInShadowUnits(float footOffset, float casterScaleY, float shadowScaleY)
        {
            float c = Mathf.Abs(casterScaleY), s = Mathf.Abs(shadowScaleY);
            return s > 1e-5f ? footOffset * c / s : footOffset;
        }

        /// <summary>
        /// C# mirror of the shade arm's self-test lookup: the CASTER's texel under a shadow fragment at
        /// <paramref name="uv"/>, given the vertex shear and the foot offset (both in shadow-local units).
        /// The vertex stage computes <c>(shear - (0, foot)) * uvPerUnit</c>; the fragment adds it to uv.
        /// </summary>
        public static Vector2 CasterSelfTexelUv(Vector2 uv, Vector2 shear, float footLocal, Vector2 uvPerUnit)
            => uv + Vector2.Scale(shear - new Vector2(0f, footLocal), uvPerUnit);

        /// <summary>
        /// The <c>_ShadowUVPerUnit</c> block: xy = uv per object unit, z = the foot offset in local units.
        /// Recorded as published, so <see cref="SyncFootOffset"/> rewrites only on a change.
        /// </summary>
        /// <summary>
        /// Copy the caster's deck-occupant id range (<c>_HHDeckOccluderId</c>, <c>_HHDeckOccluderIdTop</c>) into
        /// <paramref name="block"/>, so wherever the hull's own parts stand in front of a caster aboard her (a
        /// skipper inside her wheelhouse), the shade it throws is hidden there just as the caster is: a man under
        /// a roof throws no shade over the roof. A caster not drawn through the deck-occluded shader publishes
        /// zero, which the shadow shader takes as "nothing in front of it", exactly as before.
        /// </summary>
        private void PublishDeckOccluder(MaterialPropertyBlock block)
        {
            float id = 0f, top = 0f;
            Material material = _caster != null ? _caster.sharedMaterial : null;
            if (!ReferenceEquals(material, _occluderCheckedFor))
            {
                _occluderCheckedFor = material;
                _casterAboard = material != null && material.shader != null &&
                                material.shader.name == DeckOccludedShaderName;
            }
            if (_casterAboard && _caster.HasPropertyBlock())
            {
                _casterBlock ??= new MaterialPropertyBlock();
                _caster.GetPropertyBlock(_casterBlock);
                id = _casterBlock.GetFloat(IdDeckOccluderId);
                top = _casterBlock.GetFloat(IdDeckOccluderIdTop);
            }
            block.SetFloat(IdDeckOccluderId, id);
            block.SetFloat(IdDeckOccluderIdTop, top);
        }

        /// <summary>
        /// Write the shade arm's self lookup into <paramref name="block"/>: <c>_ShadowUVPerUnit</c> (uv per
        /// unit, foot offset) and <c>_ShadowSelfRect</c> (the caster's own cell). Every write of either goes
        /// through here, so the two can never disagree about which caster they describe.
        /// </summary>
        private void PublishSelfLookup(MaterialPropertyBlock block)
        {
            block.SetVector(IdShadowUVPerUnit, UvPerUnitBlock());
            block.SetVector(IdShadowSelfRect, _cellUvRect);
        }

        /// <summary>The whole sheet in uv - the self lookup's bound before it knew the cell.</summary>
        public static readonly Vector4 FullSheetUvRect = new Vector4(0f, 0f, 1f, 1f);

        /// <summary>
        /// The sprite's CELL on its sheet in uv, <c>(xMin, yMin, xMax, yMax)</c>; the whole sheet when there
        /// is no sprite or texture. The self lookup is bounded by this and not by the sheet: displaced by a
        /// gull's altitude it would otherwise land in a NEIGHBOURING cell (the sheet's eight bearing rows)
        /// and punch this shadow with another frame's bird.
        /// </summary>
        public static Vector4 CellUvRect(Sprite sprite)
        {
            if (sprite == null || sprite.texture == null) return FullSheetUvRect;
            return CellUvRect(sprite.rect, sprite.texture.width, sprite.texture.height);
        }

        /// <summary><see cref="CellUvRect(Sprite)"/> on the raw numbers.</summary>
        public static Vector4 CellUvRect(Rect rectPx, int textureWidth, int textureHeight)
        {
            if (textureWidth <= 0 || textureHeight <= 0) return FullSheetUvRect;
            return new Vector4(rectPx.xMin / textureWidth, rectPx.yMin / textureHeight,
                               rectPx.xMax / textureWidth, rectPx.yMax / textureHeight);
        }

        private Vector4 UvPerUnitBlock()
        {
            _publishedFootLocal = FootOffsetLocal();
            return new Vector4(_uvPerUnit.x, _uvPerUnit.y, _publishedFootLocal, 0f);
        }

        /// <summary>
        /// Keep the shader told how far ABOVE its shadow's anchor the caster is drawn. <b>Every frame, on
        /// a change only</b>: a gull's altitude moves its foot offset every frame it climbs or settles,
        /// while every grounded caster (offset fixed) pays one compare and nothing else.
        ///
        /// <para>Why the shader needs it: the screen-space shade refuses to darken its OWN caster, and
        /// finds the caster's texel at each shadow pixel by undoing the shear. That assumed the caster
        /// stood on the anchor. A flying gull is drawn its altitude above it, so the test was punching
        /// the shadow with a silhouette that was not there: the bird's own outline, offset only by the
        /// small noon shear, cut the shadow down to a rim and two wingtips (owner, 2026-11-15: "only
        /// take to certain parts of the gull. Not the whole silhouette").</para>
        /// </summary>
        private void SyncFootOffset()
        {
            if (_shadow == null) return;
            float foot = FootOffsetLocal();
            if (foot == _publishedFootLocal) return;   // grounded casters: the common case, one compare
            _shadow.GetPropertyBlock(_mpb);
            PublishSelfLookup(_mpb);
            _shadow.SetPropertyBlock(_mpb);
        }

        /// <summary>
        /// Keep the shadow's shape on the caster's CURRENT sprite. <b>Every frame, not on the throttled
        /// tick</b>: an ANIMATED caster — the walking player, the first one in production — changes sprite
        /// several times a second, and at the 10 Hz recompute the silhouette could lag the body by up to a
        /// whole walk frame, so the shadow's legs stepped out of time with the fisher's. Static decor (every
        /// tree, shrub and shore plant) never trips the reference compare below, so this costs them one
        /// comparison per frame and nothing else.
        /// </summary>
        private void SyncSilhouette()
        {
            if (_shadow == null || _caster == null) return;

            Sprite sprite = CastSprite;
            if (sprite == _lastSprite) return;      // the overwhelmingly common case — one compare, no work
            _lastSprite = sprite;
            RefreshArtExclusion();                  // belt and braces behind the sprite-change callback
            _shadow.sprite = sprite;

            // The PIVOT ANCHOR travels with the cell, so it is re-derived here and not on the throttled tick:
            // a different cell sits on a different row of the sheet, and the shadow would otherwise stay
            // anchored to the row the last light tick happened to see. It is IDENTICAL across the frames of one
            // animation row, so the compare below means a walking fisher rewrites the block when they TURN, not
            // on every step — and static decor never gets here at all.
            Vector2 map = PivotShearMap(sprite);
            bool mapMoved = map != _shearMap;
            _shearMap = map;

            // The uv-per-unit travels with the SHEET, not the cell, but it is derived here for the same
            // reason and at the same cadence — one compare, and static decor never reaches this line.
            Vector2 perUnit = UvPerObjectUnit(sprite);
            if (perUnit != _uvPerUnit) { _uvPerUnit = perUnit; mapMoved = true; }
            // The cell travels with the frame (a gull's flap is a new cell every few frames), so this is the
            // one value here that moves on an animation step rather than a turn.
            Vector4 cell = CellUvRect(sprite);
            if (cell != _cellUvRect) { _cellUvRect = cell; mapMoved = true; }

            // Only when the SHEET changes (a walk skin handing over to a fight skin) is the texture worth
            // rewriting — frames from one sheet all share a texture, and the block already points at it.
            Texture tex = sprite != null ? sprite.texture : null;
            bool texMoved = tex != null && tex != _lastTexture;
            if (texMoved) _lastTexture = tex;

            if (!mapMoved && !texMoved) return;
            _shadow.GetPropertyBlock(_mpb);
            if (texMoved) _mpb.SetTexture(IdMainTex, tex);
            if (mapMoved)
            {
                _mpb.SetVector(IdShadowUV, HeightMap(CasterWorldHeight()));
                PublishSelfLookup(_mpb);
            }
            _shadow.SetPropertyBlock(_mpb);
        }

        private void EnsureShadow()
        {
            if (_shadow != null) return;
            if (_caster == null) _caster = GetComponent<SpriteRenderer>();

            var go = new GameObject("SpriteShadow") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(transform, worldPositionStays: false);
            _shadow = go.AddComponent<SpriteRenderer>();
            _shadow.sortingLayerID = _caster != null ? _caster.sortingLayerID : 0;

            // The arm in force right now; Tick re-checks it every tick, so the owner flipping the profile
            // switch moves every caster without a re-plant or a domain reload.
            Material mat = ArmMaterial(SharedProfile.ScreenSpaceShade);
            if (mat != null) _shadow.sharedMaterial = mat;
            else _shadow.enabled = false;   // no shader/material yet -> no shadow (still harmless)

            // The GROUND-CONTACT pool: a second pooled child on the SAME material (so the two batch
            // together) carrying the shared unit quad. Minted whether or not the profile currently asks
            // for one — creating a disabled renderer once is cheaper than deciding per tick whether to
            // create it, and the owner turning the radius up must not require a re-plant.
            var poolGo = new GameObject("SpriteShadowPool") { hideFlags = HideFlags.DontSave };
            poolGo.transform.SetParent(transform, worldPositionStays: false);
            _pool = poolGo.AddComponent<SpriteRenderer>();
            _pool.sortingLayerID = _shadow.sortingLayerID;
            _pool.sprite = PoolSprite();
            _pool.enabled = false;          // TickPool turns it on if the profile asks for a pool
            if (mat != null) _pool.sharedMaterial = mat;
        }

        /// <summary>Read the sun + shadow-strength globals (or the fallback hour) and push the projection to the shadow material.</summary>
        private void Tick()
        {
            if (_shadow == null || _caster == null) return;
            RefreshArtExclusion();

            // The silhouette itself is synced in LateUpdate (see SyncSilhouette) so an animating caster
            // cannot lag it; this call still seeds it, which is what makes OnEnable's first tick correct.
            SyncSilhouette();

            DayNightProfile p = _resolvedProfile;
            float sunrise = p != null ? p.SunriseHour : DaylightHours.DefaultSunriseHour;
            float sunset  = p != null ? p.SunsetHour : DaylightHours.DefaultSunsetHour;
            float bias    = p != null ? p.ShadowSouthBias : 0.2f;
            float lift    = p != null ? p.ShadowNoonLift : 0.9f;
            float overcastFades = p != null ? p.OvercastFadesShadow : 0.85f;

            // Prefer the LIVE globals the controller publishes; fall back to evaluating the arc ourselves at a
            // daylight hour so a bare art scene (no cycle) still shows a shadow.
            float elevation;
            Vector2 shadowDir;

            Vector4 gSun = Shader.GetGlobalVector(IdSunDir);
            float gElev = Shader.GetGlobalFloat(IdSunElevation);
            bool cycleRunning = gSun.sqrMagnitude > 1e-6f || Mathf.Abs(gElev) > 1e-6f;
            if (cycleRunning)
            {
                elevation = gElev;
                shadowDir = new Vector2(-gSun.x, -gSun.y);          // shadow runs opposite the sun
                if (shadowDir.sqrMagnitude < 1e-6f)
                    shadowDir = DayNightMath.ShadowDirection(_fallbackHour, sunrise, sunset, bias, lift);
            }
            else
            {
                elevation = DayNightMath.SunElevation(_fallbackHour, sunrise, sunset);
                shadowDir = DayNightMath.ShadowDirection(_fallbackHour, sunrise, sunset, bias, lift);
            }
            shadowDir = shadowDir.sqrMagnitude > 1e-6f ? shadowDir.normalized : Vector2.up;

            // Alpha = maxAlpha × ShadowStrength (folds the sun being up + the weather). When the live cycle is
            // on, READ the controller's published _ShadowStrength global — it already folds the LIVE weather
            // (overcast/storm fades the shadow, OvercastFadesShadow live), computed once per tick where the
            // real sim is, so OvercastFadesShadow takes effect in-game. Off the cycle (a bare art scene, no
            // sim) we evaluate the arc locally at the fallback hour with no weather.
            float strength = cycleRunning
                ? Mathf.Clamp01(Shader.GetGlobalFloat(IdShadowStrength))
                : DayNightMath.ShadowStrength(_fallbackHour, sunrise, sunset, 0f, overcastFades);
            SpriteShadowProfile look = SharedProfile;
            // A caster in the air keeps less of its darkness the higher it is (1 for everything standing).
            _tickedAloftWeight = AloftWeight(_heightAboveGround, look.AloftBlendMetres);
            _tickedAloftAlpha = AloftAlphaScale(_heightAboveGround, look.AloftFadeMetres, look.AloftFarAlpha);
            float alpha = DayNightMath.ShadowAlpha(look.MaxAlpha, strength) * _tickedAloftAlpha;

            // Length multiplier (× height) from the elevation, clamped so dawn/dusk don't shoot to infinity.
            // ⚠️ The cap is on the MULTIPLIER, and the multiplier's own ceiling is LengthAtHorizon — so a cap
            // above that never binds. The component's historical 7 never once clamped a caster in this game;
            // the shipped asset carries 3, which does. See SpriteShadowProfile.
            float lenMul = DayNightMath.ShadowLength(elevation, look.LengthAtNoon, look.LengthAtHorizon, look.MaxLength);
            // ...and a caster in the AIR is flat to the sun, not upright: no low-sun stretch (see HeightAboveGround).
            lenMul = AloftLengthMultiplier(lenMul, _tickedAloftWeight, look.AloftMaxLength);

            // ...and a caster that stands over open water throws a short, faint, broken shade (ShadowOnWater:
            // one rule for the hulls, the masts, the piles and the gangways; a caster spanning the edge is
            // judged by the majority of its foot and its drawn bounds). Asked only when the profile has a
            // water rule at all, so a land-only profile does not sample the terrain.
            bool overWater = ShadowOnWater.AnyRule(look) &&
                             (_caster != null ? ShadowOnWater.IsOverWater(transform.position + CastShift, _caster.bounds)
                                              : ShadowOnWater.IsOverWater(transform.position + CastShift));
            lenMul = ShadowOnWater.LengthMultiplier(lenMul, overWater, look.WaterMaxLength);
            alpha *= ShadowOnWater.AlphaScale(elevation, overWater, look.HullWaterLowSunAlpha,
                                              look.HullWaterFullSunElevation, look.WaterAlpha);
            float waterBreak = ShadowOnWater.Breakup(overWater, look.WaterBreakup);
            // A caster on land still rakes across the basin (a crane on the apron, a lamp at the quay edge):
            // the shader cuts and breaks just the part of its shade that lands on open water.
            Vector4 waterEdge = overWater
                ? Vector4.zero
                : ShadowOnWater.LandCasterEdge(ShadowOnWater.AnyRule(look), lenMul, look.WaterMaxLength,
                    ShadowOnWater.AlphaScale(elevation, true, look.HullWaterLowSunAlpha,
                                             look.HullWaterFullSunElevation, look.WaterAlpha),
                    look.WaterBreakup);

            // Convert the world shear length into the shadow sprite's LOCAL-Y units (the shader shears in
            // object space, scaled by uv.y feet->head). worldHeight = caster height; localHeight = the sprite
            // quad's local height; their ratio maps world length -> local length so 1 sprite-height of shear
            // == the sprite's own height regardless of PPU/scale.
            float worldHeight = CasterWorldHeight();
            float worldLen = lenMul * worldHeight;
            float localLen = WorldToLocalShearLength(worldLen);

            Color tint = look.ShadowColor;
            var color = new Color(tint.r, tint.g, tint.b, alpha);

            _shadow.GetPropertyBlock(_mpb);
            Sprite cast = CastSprite;
            if (cast != null && cast.texture != null)
                _mpb.SetTexture(IdMainTex, cast.texture);
            _mpb.SetColor(IdShadowColor, color);
            _mpb.SetVector(IdShadowDir, new Vector4(shadowDir.x, shadowDir.y, 0f, 0f));
            _mpb.SetFloat(IdShadowLen, localLen);
            // Republished on every tick as well as on the sprite change above: this is the block write that
            // seeds a caster which never changes sprite (all of the decor), so the anchor is right from the
            // first frame without depending on a silhouette swap ever happening.
            _mpb.SetVector(IdShadowUV, HeightMap(worldHeight));
            PublishSelfLookup(_mpb);
            // Republished every tick: a property block is sticky, and the default must read as no floor.
            _mpb.SetFloat(IdShadowCastFloor,
                CastFloorUpFrac(_castFloorBelowPivot, cast != null ? cast.bounds.size.y : 0f));
            PublishDeckOccluder(_mpb);
            _mpb.SetFloat(IdEdgeSoftness, look.EdgeSoftness);
            // 0 = draw this caster's sheared SILHOUETTE. Published explicitly rather than left to the
            // material's default, because a MaterialPropertyBlock is STICKY: the pool below sets this on
            // ITS block, and a block that once carried pool mode would keep it forever.
            _mpb.SetFloat(IdGroundContact, 0f);
            _mpb.SetFloat(ShadowOnWater.BreakId, waterBreak);
            _mpb.SetVector(ShadowOnWater.GridId, ShadowOnWater.Grid(look));
            _mpb.SetVector(ShadowOnWater.EdgeId, waterEdge);
            _shadow.SetPropertyBlock(_mpb);

            // THE ARM. Re-read every tick and applied by reference compare, so flipping the profile switch
            // in the inspector moves every caster in the scene at the next tick.
            bool shade = look.ScreenSpaceShade;
            bool receiver = shade && worldHeight >= look.ReceiverMinHeight && _heightAboveGround <= 0f;
            if (receiver != _receivesShade)
            {
                _receivesShade = receiver;
                _shadow.renderingLayerMask = receiver
                    ? _shadow.renderingLayerMask | SilhouetteRegistry.RenderingLayer
                    : _shadow.renderingLayerMask & ~SilhouetteRegistry.RenderingLayer;
            }
            Material arm = ArmMaterial(shade);
            if (arm != null && _shadow.sharedMaterial != arm) _shadow.sharedMaterial = arm;

            if (shade)
            {
                // OVER the assembled frame, in the compositing band the lamps already occupy — so the shade
                // multiplies whatever is at the pixel instead of hiding under it. It spends two FIXED
                // orders and none in the decor band, which is the point: SortByFarEnd spends
                // shadowDir.y x length x OrdersPerMetre per caster inside a band that is already tight
                // (ADR 0032), and this spends the same two whatever the sun does.
                //
                // Layer 0 ("Default") explicitly, not the caster's: a sorting LAYER outranks a sorting
                // order, and the rest of this band (the day/night overlay, the lamp quads, the lamp
                // shadows) is on the default layer. The project ships exactly one sorting layer today, so
                // this is a no-op now and a refusal to break silently if a second one is ever added.
                _shadow.sortingLayerID = 0;
                _shadow.sortingOrder = SortingBands.SunShade;
            }
            else
            {
                // Sort just UNDER the caster — and, when the profile asks, under everything the rake crosses
                // as well (see FarEndSortingDelta). The `off` branch is the exact pre-PR expression, unclamped,
                // so a project with no profile asset sorts byte-for-byte as it always did.
                _shadow.sortingLayerID = _caster.sortingLayerID;
                if (look.SortByFarEnd)
                {
                    int order = _caster.sortingOrder + _sortingOffset
                              + FarEndSortingDelta(shadowDir.y, worldLen, SortingBands.OrdersPerMetre);
                    _shadow.sortingOrder = Mathf.Clamp(order, SortingBands.DecorFloor, SortingBands.DecorCeiling);
                }
                else
                {
                    _shadow.sortingOrder = _caster.sortingOrder + _sortingOffset;
                }
            }
            _shadow.enabled = CasterVisible && alpha > 0f && _shadow.sharedMaterial != null;

            TickPool(look, color, alpha, waterBreak, shadowDir);
        }

        /// <summary>
        /// The GROUND-CONTACT pool: the shade a crown throws STRAIGHT DOWN, which the sheared silhouette
        /// cannot draw. At noon the shear is short and runs north, so the trunk foot — the one place you are
        /// certainly under the tree — was left in full sun; standing at a trunk read as standing in a field.
        ///
        /// <para>It rides the SAME <c>_ShadowStrength</c> as the cast shadow (it is handed that shadow's own
        /// alpha), so it fades under cloud and vanishes at night with everything else, and it writes the same
        /// stencil, so a crown's pool and its own rake meet without doubling.</para>
        ///
        /// <para><b>Off is free and exact.</b> At <see cref="SpriteShadowProfile.GroundContactRadius"/> 0 —
        /// the built-in default — the renderer is simply disabled, which is the pre-PR frame with no pool
        /// drawn and nothing else changed.</para>
        /// </summary>
        private void TickPool(SpriteShadowProfile look, Color color, float castAlpha, float waterBreak, Vector2 shadowDir)
        {
            if (_pool == null) return;

            float radius = look.GroundContactRadius;
            float poolAlpha = castAlpha * look.GroundContactAlpha;
            // ⚠️ HEIGHT GATE, and it is a cost decision as much as a look one. A short caster does not need
            // a pool — its own noon shadow is LengthAtNoon x its height, so for anything under a couple of
            // metres the sheared silhouette already lands on its own footprint and a pool would be a second
            // quad drawing the same shade. Measured on St Peters: ungated, 439 pool quads cost 4.5 ms a
            // frame at 900x900; gated at 3 m only the 259 trees draw one, and the 148 shrubs and 384 shore
            // plants are left bit-identical.
            // ⚠️ AND THE GATE IS A PROXY. "Tall" stands in for "has mass overhead", which is true of every
            // caster the pool was measured on (trees, and the shrubs it deliberately excludes) and FALSE of
            // a lamp post: 4.5 m of thin pole with a lamp on top, which clears the 3 m gate and has no crown
            // to throw anything straight down. Worse, a post's feet are the brightest ground in the frame at
            // night, so the pool would land a dark ellipse in the middle of its own light. Per-caster,
            // default ON, so nothing that had a pool before loses one.
            bool tallEnough = CasterWorldHeight() >= look.GroundContactMinHeight;
            // The pool draws on the SAME arm as the cast shade — they are one crown's shade and must not
            // composite two different ways.
            Material arm = ArmMaterial(look.ScreenSpaceShade);
            if (arm != null && _pool.sharedMaterial != arm) _pool.sharedMaterial = arm;
            // A TRUNK draws the narrow foot shade on this child instead of the round pool.
            if (_castsTrunkFoot && look.TrunkFootAlpha > 0f && CasterVisible && CastSprite != null &&
                CastSprite.texture != null && _pool.sharedMaterial != null)
            {
                TickTrunkFoot(look, color, castAlpha, waterBreak, shadowDir);
                return;
            }
            bool on = radius > 0f && poolAlpha > 0f && tallEnough && _castsGroundContact && CasterVisible
                   && CastSprite != null && _pool.sharedMaterial != null;
            _pool.enabled = on;
            if (!on) return;

            float worldWidth = CastSprite.bounds.size.x * Mathf.Abs(transform.lossyScale.x);
            Vector2 size = GroundContactSize(worldWidth, radius);

            float parentX = Mathf.Abs(transform.lossyScale.x); if (parentX < 1e-5f) parentX = 1f;
            float parentY = Mathf.Abs(transform.lossyScale.y); if (parentY < 1e-5f) parentY = 1f;
            _pool.transform.localScale = new Vector3(size.x / parentX, size.y / parentY, 1f);

            _pool.GetPropertyBlock(_mpb);
            PublishDeckOccluder(_mpb);
            _mpb.SetColor(IdShadowColor, new Color(color.r, color.g, color.b, poolAlpha));
            // ⚠️ ONE float carries BOTH "this is a pool" and "this is its softness", and the shader's mode
            // test is `> 0`. So a hard-edged pool (softness 0) must still publish something positive or it
            // would fall back to silhouette mode and draw the caster's sprite flat on the ground.
            _mpb.SetFloat(IdGroundContact, Mathf.Max(look.GroundContactSoftness, 1e-3f));
            _mpb.SetFloat(IdFootShade, 0f);   // a block is sticky: a caster that once drew a foot must not keep it
            _mpb.SetFloat(IdShadowLen, 0f);
            _mpb.SetFloat(ShadowOnWater.BreakId, waterBreak);
            _mpb.SetVector(ShadowOnWater.GridId, ShadowOnWater.Grid(look));
            _pool.SetPropertyBlock(_mpb);

            // One order UNDER the cast shadow either way, so with a lowered GroundContactAlpha the pool is
            // the deterministic winner of the stencil where the two overlap (at the default 1 they are the
            // same shade and the question does not arise). The relationship is what matters, so it is the
            // same relationship in both bands.
            if (look.ScreenSpaceShade)
            {
                _pool.sortingLayerID = 0;
                _pool.sortingOrder = SortingBands.SunShadePool;
            }
            else
            {
                _pool.sortingLayerID = _caster.sortingLayerID;
                _pool.sortingOrder = _caster.sortingOrder + _sortingOffset - 1;
            }
        }

        /// <summary>
        /// The TRUNK FOOT, on the pool child: the shade that meets a trunk to the ground. The round pool was a
        /// disc the width of the crown, centred on the foot, and read as a default. This is the trunk's own
        /// columns (read by the shader off the caster's sheet, a few pixels above the pivot), widened by the
        /// profile's spread, in a short band at the foot and dragged toward the shadow side by its lean: narrow,
        /// lopsided, never round. Every size is the profile's; the quad is whole art pixels on the foot, so the
        /// shape lands on the art grid.
        /// </summary>
        private void TickTrunkFoot(SpriteShadowProfile look, Color color, float castAlpha, float waterBreak, Vector2 shadowDir)
        {
            Sprite cast = CastSprite;
            Texture tex = cast.texture;
            float sx = Mathf.Abs(transform.lossyScale.x); if (sx < 1e-5f) sx = 1f;
            float sy = Mathf.Abs(transform.lossyScale.y); if (sy < 1e-5f) sy = 1f;
            float grid = _pixelsPerUnit > 0f ? _pixelsPerUnit : cast.pixelsPerUnit;
            float halfX = look.TrunkFootMaxHalfWidth + look.TrunkFootSpread + look.TrunkFootLean;
            float halfY = Mathf.Max(look.TrunkFootFront, look.TrunkFootBack) + look.TrunkFootLean;
            var size = new Vector2(2f * Mathf.Ceil(halfX * grid) / grid, 2f * Mathf.Ceil(halfY * grid) / grid);
            _pool.transform.localScale = new Vector3(size.x / sx, size.y / sy, 1f);

            float flip = _caster != null && _caster.flipX ? -1f : 1f;
            var pivotUv = new Vector2((cast.rect.x + cast.pivot.x) / tex.width, (cast.rect.y + cast.pivot.y) / tex.height);
            var uvPerMetre = new Vector2(flip * cast.pixelsPerUnit / (tex.width * sx), cast.pixelsPerUnit / (tex.height * sy));
            float alpha = castAlpha * look.TrunkFootAlpha;

            _pool.GetPropertyBlock(_mpb);
            PublishDeckOccluder(_mpb);
            _mpb.SetTexture(IdFootTex, tex);
            _mpb.SetFloat(IdFootShade, 1f);
            // Ground mode in the shader (no shear, no cast-path self-exclusion); the foot flag picks its shape.
            _mpb.SetFloat(IdGroundContact, 1f);
            _mpb.SetFloat(IdShadowLen, 0f);
            _mpb.SetVector(IdShadowDir, new Vector4(shadowDir.x, shadowDir.y, 0f, 0f));
            _mpb.SetColor(IdShadowColor, new Color(color.r, color.g, color.b, alpha));
            _mpb.SetVector(IdFootMap, new Vector4(size.x, size.y, pivotUv.x, pivotUv.y));
            _mpb.SetVector(IdFootUV, new Vector4(uvPerMetre.x, uvPerMetre.y, look.TrunkFootSampleHeight, grid));
            _mpb.SetVector(IdFootShape, new Vector4(look.TrunkFootFront, look.TrunkFootBack, look.TrunkFootSpread, look.TrunkFootLean));
            _mpb.SetVector(IdShadowSelfRect, CellUvRect(cast));
            _mpb.SetFloat(ShadowOnWater.BreakId, waterBreak);
            _mpb.SetVector(ShadowOnWater.GridId, ShadowOnWater.Grid(look));
            _pool.SetPropertyBlock(_mpb);

            if (look.ScreenSpaceShade)
            {
                _pool.sortingLayerID = 0;
                _pool.sortingOrder = SortingBands.SunShadePool;
            }
            else
            {
                _pool.sortingLayerID = _caster.sortingLayerID;
                _pool.sortingOrder = _caster.sortingOrder + _sortingOffset - 1;
            }
            _pool.enabled = alpha > 0f;
        }

        /// <summary>Pose the pooled shadow child at the caster's feet (every frame; cheap, no alloc).</summary>
        private void PoseShadow()
        {
            if (_shadow == null || _caster == null) return;

            // Anchor at the caster's feet (its origin shifted DOWN by the foot offset). The shadow always lies
            // FLAT on the world ground plane (identity world rotation) so the shear — applied along the
            // WORLD-space _ShadowDir in the vertex stage — stays correct even if the caster sprite itself
            // rotates (a top-down boat turning); only its on-screen size tracks the caster (localScale 1, so it
            // inherits the parent's scale and matches the caster's footprint).
            Vector3 footWorld = transform.TransformPoint(new Vector3(0f, -_footOffset, 0f)) + CastShift;
            if (_pixelSnap && _pixelsPerUnit > 0f)
            {
                // Snap the WORLD anchor to the pixel grid so the swinging shadow stays crisp pixel art.
                float ppu = _pixelsPerUnit;
                footWorld.x = Mathf.Round(footWorld.x * ppu) / ppu;
                footWorld.y = Mathf.Round(footWorld.y * ppu) / ppu;
            }
            _shadow.transform.position = footWorld;
            _shadow.transform.rotation = Quaternion.identity;
            _shadow.transform.localScale = Vector3.one;

            // The pool sits on the SAME feet and lies just as flat. Its localScale is the ellipse and is
            // owned by TickPool, so it is deliberately not touched here.
            if (_pool != null)
            {
                _pool.transform.position = footWorld;
                _pool.transform.rotation = Quaternion.identity;
            }
        }

        /// <summary>The caster's on-screen height in world units (sprite bounds × lossy Y scale).</summary>
        private float CasterWorldHeight()
        {
            Sprite cast = CastSprite;
            if (cast != null)
                return cast.bounds.size.y * Mathf.Abs(transform.lossyScale.y);
            return Mathf.Abs(transform.lossyScale.y);   // fallback: 1 unit at unit scale
        }

        /// <summary>
        /// Map a shear length in WORLD units to the shadow sprite's LOCAL-Y units (the shader shears in object
        /// space). Local height of the sprite quad is its bounds.size.y; world height multiplies by the scale.
        /// So localLen = worldLen / lossyScaleY.
        /// </summary>
        private float WorldToLocalShearLength(float worldLen)
        {
            float scaleY = Mathf.Abs(_shadow != null ? _shadow.transform.lossyScale.y : transform.lossyScale.y);
            return scaleY > 1e-5f ? worldLen / scaleY : worldLen;
        }
    }
}
