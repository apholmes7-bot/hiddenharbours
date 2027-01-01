using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// The owner-tunable look of SUN-CAST SPRITE SHADOWS (ADR 0013 §"Projected shadows"; CLAUDE.md rule 6
    /// — no magic numbers). One asset says how dark a shadow is, how far it rakes as the sun drops, how
    /// far it is allowed to rake at all, and how big the pool of shade under a crown is. Every
    /// <see cref="SpriteShadow"/> in the game reads exactly one of these (from
    /// <c>Resources/SpriteShadowProfile</c> if present, otherwise the built-in default — the same
    /// convention as <see cref="DayNightProfile"/> and <see cref="LampShadowProfile"/>).
    ///
    /// <para><b>Why this exists.</b> Until now every one of these numbers was a <c>[SerializeField]</c> on
    /// the component, and <see cref="AcadianTreeCatalog"/> attaches that component with NO per-tree dials —
    /// so the length of a dawn rake was a constant in a C# file that the owner could not reach without a
    /// code change, and re-tuning it meant re-planting a forest. Now it is one asset and one Build click.
    /// Per-caster machinery stays on the component — the foot offset, the fallback hour, the pixel grid,
    /// the refresh rate and the sorting offset are how ONE caster works, not how the game looks; every
    /// LOOK decision lives here. A profile field nothing reads would be dead config, so there are none.</para>
    ///
    /// <para><b>How to tune (owner).</b> <c>Assets ▸ Create ▸ Hidden Harbours ▸ Lighting ▸ Sprite Shadow
    /// Profile</c>, saved at <c>Assets/_Project/Resources/SpriteShadowProfile.asset</c> (the name matters —
    /// that is the path the component loads).</para>
    ///
    /// <para><b>⚠️ <see cref="ScreenSpaceShade"/> is the one dial here that is not a look NUMBER but a
    /// MECHANISM.</b> Every other field tunes a shade that darkens the ground; that one decides whether
    /// the shade darkens what stands in it at all. It ships OFF in both the code default and the asset,
    /// so this profile alone cannot change the frame — the owner turns it on once he has judged the
    /// trade it carries (see its own remark).</para>
    ///
    /// <para><b>⚠️ THREE values deliberately differ between the code default and the shipped asset</b>, and
    /// each is a proposal this PR puts in front of the owner on a plate: <see cref="MaxLength"/> (below),
    /// <see cref="GroundContactRadius"/> (0 in code — no pool at all — against the asset's 0.42) and
    /// <see cref="SortByFarEnd"/> (false in code against the asset's true). The code defaults are the
    /// component's own historical numbers, so a project with NO asset renders exactly the pre-PR frame; the
    /// asset is where the proposals live, and each is one field in an inspector.</para>
    ///
    /// <para><b>On <see cref="MaxLength"/>.</b> The code default is 7, which is what the component has always carried —
    /// so a project with no asset renders exactly today's frame. But 7 caps a MULTIPLIER whose own ceiling
    /// is <see cref="LengthAtHorizon"/> (5), so it has never once bound on any caster in the game: a mature
    /// white pine rakes 54.8 m at 07:00 and 61.9 m at 06:30, unclamped. The shipped asset carries 3, which
    /// binds. Which of the two the game keeps is the owner's call off the PR's rake plate, and it is one
    /// field in an inspector either way.</para>
    ///
    /// <para><b>Determinism (rule 5).</b> Authored constants only; a shadow is a pure function of (the
    /// published sun globals, the caster's sprite, these) and nothing here is saved or randomised.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Lighting/Sprite Shadow Profile", fileName = "SpriteShadowProfile")]
    public sealed class SpriteShadowProfile : ScriptableObject
    {
        [Header("Darkness")]
        [Tooltip("The darkest a shadow ever gets (its alpha at a firm clear noon). Scaled DOWN by the sun " +
                 "being low and by overcast — so this is the cap, not the constant. 0 = no sun shadows at " +
                 "all, 1 = solid.")]
        [Range(0f, 1f)] [SerializeField] private float _maxAlpha = 0.45f;

        [Tooltip("The flat shadow colour (RGB). Near-black with a hint of the cool sky reads best on the " +
                 "North-Atlantic palette; pure black is harsher. Shared with the lamp shadows.")]
        [SerializeField] private Color _shadowColor = new Color(0.04f, 0.05f, 0.10f, 1f);

        [Header("Length (× the caster's height)")]
        [Tooltip("Shadow length at NOON (sun overhead), as a multiple of the caster's height — a short " +
                 "stub under the feet. 0.3..0.5 reads well.")]
        [Min(0f)] [SerializeField] private float _lengthAtNoon = 0.35f;

        [Tooltip("Shadow length at a LOW sun (near the horizon), as a multiple of the caster's height — " +
                 "the long dawn/dusk rake. Bigger = more dramatic raking shadows.")]
        [Min(0f)] [SerializeField] private float _lengthAtHorizon = 5f;

        [Tooltip("Hard CAP on the shadow length (× height). ⚠️ It caps the MULTIPLIER, whose own ceiling " +
                 "is 'Length at horizon' — so a value above that never binds. At the shipped 3 a mature " +
                 "white pine rakes 41 m at dawn instead of 55 m; at 7 (the code default) nothing in the " +
                 "game is ever clamped.")]
        [Min(0f)] [SerializeField] private float _maxLength = 3f;

        [Header("The shade under a crown")]
        [Tooltip("A GROUND-CONTACT pool at the caster's feet — the shade a crown throws straight down, " +
                 "which a sheared silhouette cannot draw because at noon it rakes NORTH and leaves the " +
                 "trunk foot in full sun. Its radius is this × the caster's own drawn WIDTH, squashed to " +
                 "the ground plane. 0 = off (no pool at all), which is exactly the pre-PR frame.")]
        [Range(0f, 2f)] [SerializeField] private float _groundContactRadius = 0.42f;

        [Tooltip("How dark the ground-contact pool is, as a fraction of the cast shadow's own alpha at the " +
                 "same moment. 1 = the same shade (seamless where the two meet — recommended, since they " +
                 "are the same sun); lower reads as a lighter halo around a darker rake.")]
        [Range(0f, 1f)] [SerializeField] private float _groundContactAlpha = 1f;

        [Tooltip("Only casters at least this tall (metres, as DRAWN) get a pool. A short caster does not " +
                 "need one: its own noon shadow is 'Length at noon' x its height, which for anything under " +
                 "a couple of metres lands ON its own footprint already. The gate is what keeps 148 shrubs " +
                 "and 384 shore plants out of the pool pass — they are unchanged, and the shade under a " +
                 "CROWN is what this is for.")]
        [Min(0f)] [SerializeField] private float _groundContactMinHeight = 3f;

        [Tooltip("How soft the pool's edge is, as a fraction of its radius. 0 = a hard ellipse (reads as a " +
                 "sticker); 1 = fades all the way from the centre. The default keeps a solid core with a " +
                 "feathered rim.")]
        [Range(0f, 1f)] [SerializeField] private float _groundContactSoftness = 0.55f;

        [Header("The shade at a trunk's foot")]
        [Tooltip("A caster whose class asks for it (the trees) gets a NARROW shade at its foot instead of the " +
                 "round pool: the trunk's own columns, read off its sprite a few pixels above the pivot, " +
                 "widened a little and dragged toward the shadow side. It is what meets the trunk to the " +
                 "ground at noon, when the cast shadow lies behind the trunk. Its darkness as a fraction of " +
                 "the cast shadow's alpha at the same moment; 0 = off.")]
        [Range(0f, 1f)] [SerializeField] private float _trunkFootAlpha = 1f;

        [Tooltip("How far the foot shade reaches IN FRONT of the foot (metres; 1 art pixel = 0.03125).")]
        [Min(0f)] [SerializeField] private float _trunkFootFront = 0.0625f;

        [Tooltip("How far it reaches BEHIND the foot before it is dragged (metres).")]
        [Min(0f)] [SerializeField] private float _trunkFootBack = 0.09375f;

        [Tooltip("How far past the trunk's own edge it spreads on each side (metres).")]
        [Min(0f)] [SerializeField] private float _trunkFootSpread = 0.125f;

        [Tooltip("How far it is dragged SIDEWAYS toward the shadow side (metres, times the shadow direction's east-west part): what makes it lopsided, never a disc.")]
        [Min(0f)] [SerializeField] private float _trunkFootLean = 0.375f;

        [Tooltip("The row the trunk's width is read from, this far above the pivot (metres), so a root flare " +
                 "or a stray grass pixel at the very foot does not set the width.")]
        [Min(0f)] [SerializeField] private float _trunkFootSampleHeight = 0.125f;

        [Tooltip("The widest a trunk is looked for either side of the pivot (metres). Bounds the quad the " +
                 "foot shade draws on, which is what it costs.")]
        [Min(0f)] [SerializeField] private float _trunkFootMaxHalfWidth = 1f;

        [Header("Where a shadow lands")]
        [Tooltip("Sort a shadow by its FAR END rather than by the caster's feet. A rake runs NORTH, which " +
                 "is up-screen and therefore BEHIND — so sorted by its far end a shadow slides under " +
                 "everything it crosses, and a tree standing in it draws over it instead of wearing it as " +
                 "a crown-shaped blot. Off = the pre-PR behaviour, where a shadow paints over every sprite " +
                 "between its caster and its tip.")]
        [SerializeField] private bool _sortByFarEnd = true;

        [Tooltip("THE SHADE ARM. On (SHIPPED - owner ruling 2026-09-06, \"Shade buffer on\") = the " +
                 "shade is composited over the assembled frame as one multiply, above every world sprite " +
                 "and below the lamps' glow, so whatever occupies the pixel loses the same fraction: the " +
                 "ground, the fisher on it, a mesh hull moored in it. Off = a sun shadow is a dark sprite " +
                 "sorted UNDER its caster, so the ground reads shaded and anything STANDING in the shade " +
                 "draws over it at full brightness - a fisher in a tree's shadow is not darkened, by " +
                 "construction. The cost of ON is that something ABOVE the shade in the world - a boat's " +
                 "upper works, a roof edge - is darkened too, because a screen-space multiply cannot " +
                 "tell the two apart. Both are wrong in some frame; this switch is which one the game is " +
                 "wrong in, and the owner has picked.")]
        [SerializeField] private bool _screenSpaceShade = true;

        [Tooltip("Standing sprites this tall (metres) contribute their solid rows to the sunlight height mask.")]
        [Min(0f)] [SerializeField] private float _receiverMinHeight = 3f;
        public float ReceiverMinHeight => _receiverMinHeight;

        [Tooltip("The roof keeps the sun off the room the player is in (RoomRoofShade): while the cutaway " +
                 "shows a room, no sun shade lands on its floor or far walls, whoever casts it - a tree " +
                 "outside, a post at the door, the people inside. The ground outside the walls keeps its " +
                 "shadows. Off = the sun's shade crosses the shown room as if it had no roof (long bands " +
                 "across the barroom floor in the afternoon). Needs Screen Space Shade on.")]
        [SerializeField] private bool _roofKeepsSunOffRoom = true;

        [Header("Look")]
        [Tooltip("Edge feather of the silhouette (0 = crisp pixel cutout — the pixel-art default; up to " +
                 "1 = soft-edged). The shape is always the caster's own sprite alpha.")]
        [Range(0f, 1f)] [SerializeField] private float _edgeSoftness = 0f;

        [Header("Any shadow on open water (a hull, a mast, a pile)")]
        [Tooltip("How much of its cast-shadow darkness a caster standing OVER WATER keeps with the sun at the " +
                 "horizon (1 = the full shadow, as on land). Water scatters a low sun's shade, so a long hard " +
                 "box trailing off the stern at dusk reads wrong; this fades it to a faint tint. Every caster " +
                 "whose foot is over water at the live tide - a floating hull, a pile, a post: a caster on " +
                 "land or a wharf keeps its full shadow.")]
        [Range(0f, 1f)] [SerializeField] private float _hullWaterLowSunAlpha = 0.25f;

        [Tooltip("Sun elevation (0 horizon .. 1 overhead) at and above which a shadow over water is its " +
                 "full self (before 'Water alpha'). Below it the darkness eases (smoothly) down to 'Low sun " +
                 "alpha' at the horizon.")]
        [Range(0.01f, 1f)] [SerializeField] private float _hullWaterFullSunElevation = 0.6f;

        [Tooltip("The longest a shadow ON WATER may rake, as a multiple of its caster's height. The " +
                 "surface does not hold a long thin shade: a mast's dawn shadow was a hard bar across the " +
                 "basin. 0.35 = the noon stub.")]
        [Min(0f)] [SerializeField] private float _waterMaxLength = 0.6f;

        [Tooltip("How much of its darkness a shadow on water keeps at ANY sun height (1 = as on land). " +
                 "Multiplies the low-sun fade above.")]
        [Range(0f, 1f)] [SerializeField] private float _waterAlpha = 0.85f;

        [Tooltip("How much the ripples break a shadow on water into dashes along the wave rows (0 = a " +
                 "solid shade, 1 = every lit dash fully lit).")]
        [Range(0f, 1f)] [SerializeField] private float _waterBreakup = 0.6f;

        [Tooltip("The breakup's grid: x = the art's pixels per world unit (so the dashes are whole pixels), " +
                 "y = one wave row's height and z = the mean dash length, both in art pixels.")]
        [SerializeField] private Vector3 _waterBreakupGrid = new Vector3(32f, 3f, 7f);

        [Header("A caster in the air (a flying bird)")]
        [Tooltip("The longest a caster IN THE AIR may rake, as a multiple of its height. A flying bird is " +
                 "flat to the sun, not an upright standee, so its shadow keeps roughly its own shape at " +
                 "every hour: at the dusk stretch (up to 'Max length') its few-pixel-tall outline became a " +
                 "thin dark line across the water. 0.35 = the noon stub, so a bird's shadow looks the same " +
                 "at 20:30 as at noon. A caster on the ground or a post keeps the normal standing shadow.")]
        [Min(0f)] [SerializeField] private float _aloftMaxLength = 0.35f;

        [Tooltip("Height above the ground (metres) over which a caster goes from STANDING to FLAT: a gull " +
                 "taking off or landing eases between the two over this much climb, so the shadow never " +
                 "jumps. 0 = flat the moment it leaves the ground.")]
        [Min(0f)] [SerializeField] private float _aloftBlendMetres = 0.5f;

        [Tooltip("Height (metres) at which a flying caster's shadow has faded to 'Far alpha'. Between the " +
                 "ground and this height the shadow fades evenly; above it, it stays at 'Far alpha'. The " +
                 "default is the top of the gulls' wheel.")]
        [Min(0f)] [SerializeField] private float _aloftFadeMetres = 14f;

        [Tooltip("How much of its darkness a flying caster's shadow keeps at 'Fade height' (1 = no fade, " +
                 "0 = gone). A high bird's shadow is fainter and softer than a low one's.")]
        [Range(0f, 1f)] [SerializeField] private float _aloftFarAlpha = 0.5f;

        public float MaxAlpha { get => _maxAlpha; set => _maxAlpha = Mathf.Clamp01(value); }
        public Color ShadowColor { get => _shadowColor; set => _shadowColor = value; }
        public float LengthAtNoon { get => _lengthAtNoon; set => _lengthAtNoon = Mathf.Max(0f, value); }
        public float LengthAtHorizon { get => _lengthAtHorizon; set => _lengthAtHorizon = Mathf.Max(0f, value); }
        public float MaxLength { get => _maxLength; set => _maxLength = Mathf.Max(0f, value); }
        public float GroundContactRadius { get => _groundContactRadius; set => _groundContactRadius = Mathf.Clamp(value, 0f, 2f); }
        public float GroundContactAlpha { get => _groundContactAlpha; set => _groundContactAlpha = Mathf.Clamp01(value); }
        public float GroundContactMinHeight { get => _groundContactMinHeight; set => _groundContactMinHeight = Mathf.Max(0f, value); }
        public float GroundContactSoftness { get => _groundContactSoftness; set => _groundContactSoftness = Mathf.Clamp01(value); }
        public float TrunkFootAlpha { get => _trunkFootAlpha; set => _trunkFootAlpha = Mathf.Clamp01(value); }
        public float TrunkFootFront { get => _trunkFootFront; set => _trunkFootFront = Mathf.Max(0f, value); }
        public float TrunkFootBack { get => _trunkFootBack; set => _trunkFootBack = Mathf.Max(0f, value); }
        public float TrunkFootSpread { get => _trunkFootSpread; set => _trunkFootSpread = Mathf.Max(0f, value); }
        public float TrunkFootLean { get => _trunkFootLean; set => _trunkFootLean = Mathf.Max(0f, value); }
        public float TrunkFootSampleHeight { get => _trunkFootSampleHeight; set => _trunkFootSampleHeight = Mathf.Max(0f, value); }
        public float TrunkFootMaxHalfWidth { get => _trunkFootMaxHalfWidth; set => _trunkFootMaxHalfWidth = Mathf.Max(0f, value); }
        public bool SortByFarEnd { get => _sortByFarEnd; set => _sortByFarEnd = value; }

        /// <summary>
        /// <b>Does the sun's shade darken what STANDS in it?</b> Off — the shipped default and every
        /// frame this project has ever rendered — a sun shadow is a dark sprite sorted one order under
        /// its caster, so it darkens the ground and nothing else: a sprite standing in it draws over it
        /// at full brightness. On, the shade is composited over the assembled frame as a multiply in the
        /// <c>SortingBands.SunShade</c> band (the rung <c>LampShadowSystem</c> proved for the lamps), and
        /// every pixel under it loses the same fraction whoever drew it.
        ///
        /// <para>⚠️ Not a free improvement, which is why it is a switch and not a fix. A screen-space
        /// multiply darkens whatever occupies the pixel, including something that is ABOVE the shade in
        /// the world rather than standing in it. Today's cost is that nothing standing in a sun shadow is
        /// ever shaded; this cost is that something passing over one sometimes is. The owner picks.</para>
        ///
        /// <para>When it is on, <see cref="SortByFarEnd"/> stops mattering — the shade no longer competes
        /// with the decor band at all, and spends two fixed sorting orders instead of
        /// <c>shadowDir.y × length × OrdersPerMetre</c> per caster inside a band that is already tight
        /// (ADR 0032).</para>
        /// </summary>
        public bool ScreenSpaceShade { get => _screenSpaceShade; set => _screenSpaceShade = value; }
        public bool RoofKeepsSunOffRoom { get => _roofKeepsSunOffRoom; set => _roofKeepsSunOffRoom = value; }
        public float EdgeSoftness { get => _edgeSoftness; set => _edgeSoftness = Mathf.Clamp01(value); }
        public float HullWaterLowSunAlpha { get => _hullWaterLowSunAlpha; set => _hullWaterLowSunAlpha = Mathf.Clamp01(value); }
        public float HullWaterFullSunElevation { get => _hullWaterFullSunElevation; set => _hullWaterFullSunElevation = Mathf.Clamp(value, 0.01f, 1f); }
        public float WaterMaxLength { get => _waterMaxLength; set => _waterMaxLength = Mathf.Max(0f, value); }
        public float WaterAlpha { get => _waterAlpha; set => _waterAlpha = Mathf.Clamp01(value); }
        public float WaterBreakup { get => _waterBreakup; set => _waterBreakup = Mathf.Clamp01(value); }
        public Vector3 WaterBreakupGrid
        {
            get => _waterBreakupGrid;
            set => _waterBreakupGrid = new Vector3(Mathf.Max(1f, value.x), Mathf.Max(1f, value.y), Mathf.Max(1f, value.z));
        }
        public float AloftMaxLength { get => _aloftMaxLength;set => _aloftMaxLength = Mathf.Max(0f, value); }
        public float AloftBlendMetres { get => _aloftBlendMetres; set => _aloftBlendMetres = Mathf.Max(0f, value); }
        public float AloftFadeMetres { get => _aloftFadeMetres; set => _aloftFadeMetres = Mathf.Max(0f, value); }
        public float AloftFarAlpha { get => _aloftFarAlpha; set => _aloftFarAlpha = Mathf.Clamp01(value); }

        /// <summary>
        /// The COMPONENT'S OWN historical defaults as an in-memory profile — what every
        /// <see cref="SpriteShadow"/> carried as serialized fields before this asset existed. A project
        /// with no <c>Resources/SpriteShadowProfile.asset</c> therefore renders exactly the pre-PR frame,
        /// which is what makes the asset an override rather than a dependency.
        ///
        /// <para>⚠️ Two of these are NOT the shipped asset's values, deliberately, and both are the
        /// owner's call off this PR's plates: <see cref="MaxLength"/> (7 here — the dead clamp — against
        /// the asset's binding 3) and <see cref="GroundContactRadius"/> (0 here — no pool at all — against
        /// the asset's 0.42). Everything else agrees, and the shipped-asset test names each divergence
        /// explicitly rather than skipping it.</para>
        ///
        /// <para>⚠️ <b><see cref="ScreenSpaceShade"/> is the one historical default this method no longer
        /// reproduces.</b> It used to be <c>false</c> here, matching the pre-asset component. The owner
        /// ruled the shade ON (2026-09-06), and the shade is not a tuning value — it decides whether a
        /// figure standing in a tree's shadow is darkened at all. Leaving the fallback off would mean a
        /// project without the asset renders a materially different game and says nothing about it, which
        /// is worse than losing the historical fidelity. <c>SortByFarEnd</c> is still historical here,
        /// because that one only re-sorts a shadow rather than changing what the frame contains.</para>
        /// </summary>
        public static SpriteShadowProfile CreateDefault()
        {
            var p = CreateInstance<SpriteShadowProfile>();
            p.name = "SpriteShadowProfile (built-in default)";
            p._maxLength = 7f;              // the dead clamp the component always carried
            p._groundContactRadius = 0f;    // no ground pool: the pre-PR frame
            p._sortByFarEnd = false;        // shadows paint over what they cross, as they always did
            p._screenSpaceShade = true;     // owner ruling 2026-09-06: the shade is ON, fallback included
            p._hullWaterLowSunAlpha = 1f;   // no water fade: a floating hull's shadow as it always was
            p._waterMaxLength = 1e6f;       // and no water rule at all: the shadow on water as it always was
            p._waterAlpha = 1f;
            p._waterBreakup = 0f;
            return p;
        }
    }
}
