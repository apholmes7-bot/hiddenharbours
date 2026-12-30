using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// The owner-tunable look of LAMP-CAST SHADOWS (ADR 0016, lights PR B; CLAUDE.md rule 6 — no
    /// magic numbers). One asset says how dark a lamp's shadow is, how many the pool may draw at
    /// once, how the rake lengthens as a caster walks away from the lamp, and the pixel grid it
    /// snaps to. The self-installing <see cref="LampShadowSystem"/> reads exactly one of these
    /// (from <c>Resources/LampShadowProfile</c> if present, otherwise the built-in default — the
    /// same convention as <see cref="DayNightProfile"/>).
    ///
    /// <para><b>How to tune (owner).</b> <c>Assets ▸ Create ▸ Hidden Harbours ▸ Lighting ▸ Lamp
    /// Shadow Profile</c>, saved at <c>Assets/_Project/Resources/LampShadowProfile.asset</c> (the name
    /// matters — that is the path the system loads). <see cref="Strength"/> is THE dial: 0 is today's
    /// frame exactly, byte for byte (the passthrough the render fixture proves).</para>
    ///
    /// <para><b>Determinism (rule 5).</b> Authored constants only; a shadow is a pure function of
    /// (the published day/night tint, the lamps, the casters) evaluated against these, and nothing
    /// here is saved or randomised.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Lighting/Lamp Shadow Profile", fileName = "LampShadowProfile")]
    public sealed class LampShadowProfile : ScriptableObject
    {
        [Header("The ground pool (world-lighting PR 2c) — what the lamp does to the ground")]
        [Tooltip("Do lamps light the ground at all? OFF restores the frame exactly as it was before the " +
                 "pool existed: a lamp glows at its fitting and the planks under it stay dark. This is the " +
                 "way back from the one trade the pool makes — a screen-space multiply brightens whatever " +
                 "occupies the pixel, including something passing OVER a pool rather than standing in it.")]
        [SerializeField] private bool _poolsEnabled = true;

        [Tooltip("THE dial. How close to FULLY LIT the ground under a lamp comes back: 1 = roughly what it " +
                 "would return in open light, 0 = no pools at all (today's frame, byte-identical). It is a " +
                 "fraction of daylight rather than of the night because the pass divides by the night's own " +
                 "tint — a multiply is bounded by what it multiplies, and the crushed night frame is almost " +
                 "nothing. The lamp's own intensity, the incidence angle, the edge falloff and the night " +
                 "gate all scale it from here.")]
        [Range(0f, 1f)] [SerializeField] private float _poolStrength = 0.6f;

        [Tooltip("How much of the pool's radius is edge: 0 = a hard rim (a decal), 1 = fading from the " +
                 "lamp's own foot. A lamp's light does not stop at a line, and the hard edge is exactly " +
                 "what read as a disc.")]
        [Range(0f, 1f)] [SerializeField] private float _poolEdgeSoftness = 0.55f;

        [Tooltip("How many ground pools may draw at once. The nearest lamps to the camera win the slots; " +
                 "a lamp with no published reach (every boat lamp, by default) is not a candidate at all.")]
        [Range(0, 32)] [SerializeField] private int _maxPools = 8;

        [Tooltip("The most a pool may multiply what the ground already returns (dst x (1 + gain)). At night " +
                 "the frame holds about 1% of the day's light, so this ceiling, not the lamp's intensity, is " +
                 "what a pool looks like after dark. Raise it and every lamp's pool reads brighter at night.")]
        [Min(1f)] [SerializeField] private float _poolMaxGain = LightMath.MaxPoolGain;

        [Tooltip("ON: a pool's gain is measured against the night tint as the FRAME holds it (linear light in " +
                 "a linear project, about a tenth of the sRGB number at night), so the pool restores the ground " +
                 "to albedo x (ambient + lamp). OFF: against the sRGB number, the frame before (pools ~10x too " +
                 "weak at night in a linear project).")]
        [SerializeField] private bool _poolAmbientInFrameSpace;

        [Tooltip("The most all the pools TOGETHER may lift the ground, as a share of full day. 0 = no limit: " +
                 "overlapping pools multiply one another and can burn the ground out. 1 = the light " +
                 "is held at full day, and with the ease at 0 ground and props under the pools never pass their " +
                 "own colours by day; with an ease they rise a little past it where many pools lie over one another.")]
        [Range(0f, 2f)] [SerializeField] private float _poolHoldAt;

        [Tooltip("How far light past the hold may still rise. 0 = the hold is a flat ceiling, which also flattens a " +
                 "pool's bright middle; higher keeps the middle brighter than the edge.")]
        [Range(0f, 1f)] [SerializeField] private float _poolHoldEase;

        [Tooltip("Turn one lamp's ground pool down without touching the scene: the lamp object's name and a share " +
                 "of its pool (1 = as built).")]
        [SerializeField] private PoolTrim[] _poolTrims = System.Array.Empty<PoolTrim>();

        [System.Serializable]
        public struct PoolTrim
        {
            public string Lamp;
            [Range(0f, 1f)] public float Share;
        }

        [Tooltip("Pools only for lamps whose pool reaches the camera's view. Off-screen lamps then take no " +
                 "slot, so the slots go to the lamps you can see.")]
        [SerializeField] private bool _poolsOnlyInView;

        [Tooltip("Seconds a pool takes to fade in when its lamp wins a slot, and out when it loses one " +
                 "(unscaled time). 0 = the old hard swap, where a pool popped on or off as the camera moved.")]
        [Min(0f)] [SerializeField] private float _poolHandOverSeconds;

        [Tooltip("How much of the lamp's colour the GROUND light leaves out, toward white (0 = the lamp's own " +
                 "colour, 1 = white light). A lantern's bloom colour is a saturated orange (1, 0.5, 0): used " +
                 "as is, the pool lifts red only and leaves blue at zero, so lit grass reads as dark brown. A " +
                 "share keeps the pool warm and lets the ground's own colours come up.")]
        [Range(0f, 1f)] [SerializeField] private float _poolColourWhiteShare;

        [Tooltip("Do the pools light a MESH (a hull, a vehicle, a camper) by its own faces? ON: each mesh " +
                 "pixel is lit by how squarely its face looks at the lamp, so a deck near the lamp lifts and " +
                 "the far side of a cabin stays dark. OFF: every pixel is lit as ground, the frame before.")]
        [SerializeField] private bool _poolsLightMeshFaces = true;

        [Tooltip("How far a SHORE lamp's ground stands above the still sea (metres), added to its own height " +
                 "when it lights a mesh: a wharf's planks stand over water, and the lamp's height is " +
                 "measured from them. A lamp carried by a hull measures from the water already and adds " +
                 "nothing.")]
        [Min(0f)] [SerializeField] private float _shoreLampDeckLiftMetres = 1.5f;

        [Header("Lamps in rooms")]
        [Tooltip("How much of the evening tint a lamp marked as INSIDE a room takes back out of the light it " +
                 "adds: 1 = what the lamp adds is the room's own colour under the lamp's colour (the unlit " +
                 "part of the room still carries the tint), 0 = it lights like an outdoor lamp (byte-identical " +
                 "to before). 0.5 keeps the room's colours with half the evening's warmth left in the lamp " +
                 "light, read off plates at 21:00 and 23:00. Outdoor lamps are never touched.")]
        [Range(0f, 1f)] [SerializeField] private float _indoorPoolOwnColour = 0.5f;

        [Tooltip("The most times over any ONE colour channel an indoor lamp's light may be lifted to take the " +
                 "tint out. Bounds the correction when the tint has an almost-empty channel.")]
        [Min(1f)] [SerializeField] private float _indoorPoolMaxChannelLift = 4f;

        [Header("The room light (a lit room's even ambient, RoomAmbient)")]
        [Tooltip("Do lit rooms get an even room light over their own pixels? OFF = a lit room carries the " +
                 "outdoor tint between its lamp pools, the frame before (byte-identical).")]
        [SerializeField] private bool _roomLightEnabled = true;

        [Tooltip("The room light's colour (sRGB). Only its HUE is used (it is scaled to unit brightness): the " +
                 "evening tint's hue is moved toward it, and any brightness the floor adds is this colour. A " +
                 "pale warm white keeps the room reading as lamplight while its materials keep their colours.")]
        [SerializeField] private Color _roomLightColour = new Color(1f, 0.97f, 0.9f, 1f);

        [Tooltip("How much of the evening/night tint's HUE a lit room takes out, toward the room light's: " +
                 "0 = the room keeps the outdoor tint, 1 = the room's ambient is the room light's hue at the " +
                 "tint's brightness.")]
        [Range(0f, 1f)] [SerializeField] private float _roomLightShare = 1f;

        [Tooltip("The least brightness (linear Rec. 709 luminance of the ambient) a lit room keeps: where the " +
                 "night outside is darker than this, room light makes up the difference, so a lit room at " +
                 "midnight still reads. 0 = no floor.")]
        [Min(0f)] [SerializeField] private float _roomLightFloorLuminance = 0.22f;

        [Tooltip("The most times over any one colour channel the room light may lift what the tint left. " +
                 "Bounds the lift on the darkest nights and in an almost-empty channel.")]
        [Min(1f)] [SerializeField] private float _roomLightMaxLift = 64f;

        [Tooltip("The room sprite's alpha above which a pixel is the room's: the room light is drawn through " +
                 "the room sheet's own shape, so it stops at the walls and never reaches the ground outside.")]
        [Range(0.01f, 1f)] [SerializeField] private float _roomLightMaskCutoff = 0.5f;

        [Tooltip("The least a lamp's pool may still add over a lit room's light (its gain): patches show on top " +
                 "of the room light even when the lamp's old pool was dimmer than it. A pool is otherwise held " +
                 "to the brightest patch it made before the room was lit, so the grade's bloom spreads no new " +
                 "halo past the walls.")]
        [Min(0f)] [SerializeField] private float _roomLightPoolMinGain = 1f;

        public enum FigureLook { Now, RoomPools, WarmFill, Stage }

        [Header("People in lit rooms")]
        public FigureLook RoomFigures = FigureLook.WarmFill;
        [Tooltip("Extra warm light on figure midtones in linear space. Black ink and white highlights stay put.")]
        public Vector3 FigureFill = new Vector3(1.6f, 1.22f, 0.85f);
        [Tooltip("Only this room sprite has a stage. Leave empty for none.")]
        public string StageSheet;
        [Tooltip("Pool centre relative to the room pivot (xy), then horizontal and vertical radii in metres.")]
        public Vector4 StagePool;
        [Tooltip("Extra light at the centre of the stage, fading to zero at the edge.")]
        public Vector3 StageLift;

        [Header("The village recedes while a room is shown")]
        [Tooltip("How far everything outside a shown roofed room steps back while the player is in it: the frame " +
                 "outside the room's sheet is dimmed and greyed by this share of the two amounts below. 0 = no " +
                 "recede at all, today's frame (the pass is not even recorded). The room itself and the HUD are " +
                 "never touched. Flat tones: a multiply and a pull toward grey per pixel, no dither, no blur.")]
        [Range(0f, 1f)] [SerializeField] private float _roomRecedeStrength = 0.5f;

        [Tooltip("At strength 1, the share of its brightness the village outside the room loses (0.5 = half as bright).")]
        [Range(0f, 1f)] [SerializeField] private float _roomRecedeDimAtFull = 0.5f;

        [Tooltip("At strength 1, the share of the way the village outside the room is pulled toward its own grey " +
                 "(0 = colours kept, 1 = grey).")]
        [Range(0f, 1f)] [SerializeField] private float _roomRecedeGreyAtFull = 0.5f;

        [Tooltip("Seconds the recede takes to come in when a room is shown, and to go when none is. 0 = a cut.")]
        [Min(0f)] [SerializeField] private float _roomRecedeEaseSeconds = 0.35f;

        [Header("Darkness")]
        [Tooltip("THE dial. The fraction of the light at a pixel a lamp's shadow removes, at the caster's " +
                 "feet, at the cone's core: 1 = a fully shadowed pixel keeps none of the lamp's light, 0 = " +
                 "no lamp shadows at all (today's frame, byte-identical). The cone's own feathering, the " +
                 "night-gate and a dimmed searchlight all scale it down from here.")]
        [Range(0f, 1f)] [SerializeField] private float _strength = 0.8f;

        [Tooltip("The colour a fully shadowed pixel is pulled TOWARD (rgb). Near-black with a hint of the " +
                 "cool sky reads best on the North-Atlantic palette — the same swatch the sun shadow uses.")]
        [SerializeField] private Color _shadowColor = new Color(0.04f, 0.05f, 0.10f, 1f);

        [Header("Budget (rule 7)")]
        [Tooltip("The POOL: how many lamp shadows may be drawn at once, across every lamp and every " +
                 "caster in range. Past this the STRONGEST lamp-to-caster pairs win (the lamp's intensity × " +
                 "its falloff at the caster's feet). Each is one quad, one shared material, no per-frame " +
                 "allocation.")]
        [Range(1, 64)] [SerializeField] private int _maxShadows = 48;

        [Tooltip("How many lamps may throw ONE caster's shadow at once: its strongest K. A figure between " +
                 "two dock lamps throws two shadows; a third, weaker lamp behind does not spend the pool.")]
        [Range(1, 8)] [SerializeField] private int _maxShadowsPerCaster = 2;

        [Tooltip("The eased fade at the budget's edge, as a fraction of the cut-off score: a pair at the " +
                 "cut-off draws nothing and one this much stronger draws in full, so a pair that crosses the " +
                 "edge (the pool or its caster's K) fades instead of popping. 0 = a hard edge.")]
        [Range(0f, 4f)] [SerializeField] private float _budgetFadeWidth = 0.5f;

        [Tooltip("How far outside the camera's view a shadow is already chosen, in metres, so that it has faded in " +
                 "(PoolHandOverSeconds) before it is seen.")]
        [Min(0f)] [SerializeField] private float _shadowViewMarginMetres = 2f;

        [Tooltip("How often (Hz) the pairing of lamps to casters is re-decided. The pose of the chosen " +
                 "shadows follows every frame regardless (a boat sails, a beam sweeps); only the CHOICE " +
                 "of which pairs to draw is throttled.")]
        [Min(1f)] [SerializeField] private float _refreshHz = 10f;

        [Tooltip("Art LYING ON THE GROUND throws no lamp shadow: a caster with more than this fraction of its " +
                 "drawn height below its own feet is a track, a path or a mat seen from above, not something " +
                 "standing. A lamp shadow is thrown from the feet up, so the part below them folded back over " +
                 "the lamp (a trolley line threw a dark wedge across the headlamp's pool). 1 = never skip.")]
        [Range(0f, 1f)] [SerializeField] private float _groundArtBelowFootFraction = 0.5f;

        [Header("Length (× the caster's height) — the sun's own curve, driven by the LAMP's elevation")]
        [Tooltip("Shadow length when the lamp is straight overhead the caster — a short stub under the feet.")]
        [Min(0f)] [SerializeField] private float _lengthAtNoon = 0.35f;

        [Tooltip("Shadow length when the lamp sits on the caster's horizon (far away, or very low) — the " +
                 "long rake a searchlight throws behind a distant piling.")]
        [Min(0f)] [SerializeField] private float _lengthAtHorizon = 5f;

        [Tooltip("Hard CAP on the length (× height), so a low lamp cannot shoot a silhouette across the " +
                 "whole harbour.")]
        [Min(0f)] [SerializeField] private float _maxLength = 7f;

        [Tooltip("The cap for a lamp INSIDE a room (× the caster's height). Wall sconces hang at about the " +
                 "height of the people beside them, so the outdoor cap lays a seated figure over into a " +
                 "thin streak across the walls and booths; indoors the shadow stays short at the feet.")]
        [Min(0f)] [SerializeField] private float _indoorMaxLength = 0.6f;

        [Tooltip("How much of a caster's height a lamp INSIDE a room lays down on the floor (0..1; capped at " +
                 "1 − the min shear denominator). 0 = the upright skewed silhouette an outdoor lamp throws, which " +
                 "stands a figure's shadow up the wall behind it or leans it into a sliver past its head; higher " +
                 "squashes the same silhouette toward the floor, so a room's shadows lie as short pools round " +
                 "the feet.")]
        [Range(0f, 0.95f)] [SerializeField] private float _indoorLayDown = 0.7f;

        [Tooltip("How dark a shadow from a lamp INSIDE a room is, as a share of an outdoor one (0..1). A room's " +
                 "walls throw the lamplight back into the shade; 1 = as dark as under a lamp post.")]
        [Range(0f, 1f)] [SerializeField] private float _indoorShadowStrength = 0.6f;

        [Tooltip("The lowest a lamp is ever treated as sitting above the ground its casters stand on " +
                 "(metres). A lamp that declares no height, or one declared at ground level, is floored " +
                 "here so its rake stays bounded.")]
        [Min(0.05f)] [SerializeField] private float _minLampHeightMeters = 0.5f;

        [Tooltip("How far a shadow thrown DOWN the screen (toward the camera) may compress before the " +
                 "shear is capped: the silhouette's vertical scale never falls below this. 0.2 = a shadow " +
                 "at the camera is at most five times foreshortened. Keeps the per-pixel un-shear invertible.")]
        [Range(0.05f, 1f)] [SerializeField] private float _minShearDenominator = 0.2f;

        [Header("Pixel art")]
        [Tooltip("Snap each shadow's anchor to the pixel grid so it stays crisp as the lamp sweeps (no " +
                 "shimmer). Off = smooth sub-pixel motion.")]
        [SerializeField] private bool _pixelSnap = true;

        [Tooltip("Pixels-per-unit the snap uses (match the project's sprite PPU).")]
        [Min(1f)] [SerializeField] private float _pixelsPerUnit = 32f;

        /// <summary>Do lamps light the ground? False is the way back to the pre-pool frame.</summary>
        public bool PoolsEnabled { get => _poolsEnabled; set => _poolsEnabled = value; }
        /// <summary>How much brighter the ground reads under a lamp, as a fraction of unlit (0 = no pools).</summary>
        public float PoolStrength { get => _poolStrength; set => _poolStrength = Mathf.Clamp01(value); }
        /// <summary>The pool's edge, as a fraction of its radius.</summary>
        public float PoolEdgeSoftness { get => _poolEdgeSoftness; set => _poolEdgeSoftness = Mathf.Clamp01(value); }
        /// <summary>How many ground pools may draw at once.</summary>
        public int MaxPools { get => _maxPools; set => _maxPools = Mathf.Clamp(value, 0, 32); }
        /// <summary>The ceiling on a pool's multiply (dst x (1 + gain)).</summary>
        public float PoolMaxGain { get => _poolMaxGain; set => _poolMaxGain = Mathf.Max(1f, value); }
        public float PoolHoldAt { get => _poolHoldAt; set => _poolHoldAt = Mathf.Clamp(value, 0f, 2f); }
        public float PoolHoldEase { get => _poolHoldEase; set => _poolHoldEase = Mathf.Clamp01(value); }

        /// <summary>The share of its pool the lamp called <paramref name="lamp"/> keeps; 1 when it is not listed.</summary>
        public float PoolShareOf(string lamp)
        {
            for (int i = 0; _poolTrims != null && i < _poolTrims.Length; i++)
                if (_poolTrims[i].Lamp == lamp) return Mathf.Clamp01(_poolTrims[i].Share);
            return 1f;
        }

        public void SetPoolShare(string lamp, float share)
        {
            for (int i = 0; _poolTrims != null && i < _poolTrims.Length; i++)
                if (_poolTrims[i].Lamp == lamp) { _poolTrims[i].Share = share; return; }
            System.Array.Resize(ref _poolTrims, (_poolTrims?.Length ?? 0) + 1);
            _poolTrims[_poolTrims.Length - 1] = new PoolTrim { Lamp = lamp, Share = share };
        }
        /// <summary>Measure a pool's gain against the tint as the frame holds it (linear in a linear project)?</summary>
        public bool PoolAmbientInFrameSpace { get => _poolAmbientInFrameSpace; set => _poolAmbientInFrameSpace = value; }
        /// <summary>Only lamps whose pool reaches the camera's view take a slot?</summary>
        public bool PoolsOnlyInView { get => _poolsOnlyInView; set => _poolsOnlyInView = value; }
        /// <summary>Seconds a pool fades in or out over when its lamp wins or loses a slot (0 = hard swap).</summary>
        public float PoolHandOverSeconds { get => _poolHandOverSeconds; set => _poolHandOverSeconds = Mathf.Max(0f, value); }
        /// <summary>How much of the lamp's colour the ground light leaves out, toward white (0..1).</summary>
        public float PoolColourWhiteShare { get => _poolColourWhiteShare; set => _poolColourWhiteShare = Mathf.Clamp01(value); }
        /// <summary>Do the pools light a mesh pixel by its own face (true) or as ground (false)?</summary>
        public bool PoolsLightMeshFaces { get => _poolsLightMeshFaces; set => _poolsLightMeshFaces = value; }
        /// <summary>How far a shore lamp's ground stands above the still sea when it lights a mesh (m).</summary>
        public float ShoreLampDeckLiftMetres { get => _shoreLampDeckLiftMetres; set => _shoreLampDeckLiftMetres = Mathf.Max(0f, value); }
        /// <summary>How much of the tint an indoor lamp takes out of the light it adds (0..1).</summary>
        public float IndoorPoolOwnColour { get => _indoorPoolOwnColour; set => _indoorPoolOwnColour = Mathf.Clamp01(value); }
        /// <summary>The cap on any one channel's lift for an indoor lamp (never below 1).</summary>
        public float IndoorPoolMaxChannelLift { get => _indoorPoolMaxChannelLift; set => _indoorPoolMaxChannelLift = Mathf.Max(1f, value); }
        /// <summary>Do lit rooms get the even room light?</summary>
        public bool RoomLightEnabled { get => _roomLightEnabled; set => _roomLightEnabled = value; }
        /// <summary>The room light's colour (sRGB); only its hue is used.</summary>
        public Color RoomLightColour { get => _roomLightColour; set => _roomLightColour = value; }
        /// <summary>How much of the tint's hue a lit room takes out (0..1).</summary>
        public float RoomLightShare { get => _roomLightShare; set => _roomLightShare = Mathf.Clamp01(value); }
        /// <summary>The least linear luminance a lit room's ambient keeps.</summary>
        public float RoomLightFloorLuminance { get => _roomLightFloorLuminance; set => _roomLightFloorLuminance = Mathf.Max(0f, value); }
        /// <summary>The cap on any one channel's lift by the room light (never below 1).</summary>
        public float RoomLightMaxLift { get => _roomLightMaxLift; set => _roomLightMaxLift = Mathf.Max(1f, value); }
        /// <summary>The room sprite alpha above which a pixel takes the room light.</summary>
        public float RoomLightMaskCutoff { get => _roomLightMaskCutoff; set => _roomLightMaskCutoff = Mathf.Clamp(value, 0.01f, 1f); }
        /// <summary>The least gain a lamp's pool keeps over a lit room's light (LightMath.RoomPoolGain).</summary>
        public float RoomLightPoolMinGain { get => _roomLightPoolMinGain; set => _roomLightPoolMinGain = Mathf.Max(0f, value); }
        /// <summary>How far the village outside a shown room recedes (0 = not at all, today's frame).</summary>
        public float RoomRecedeStrength { get => _roomRecedeStrength; set => _roomRecedeStrength = Mathf.Clamp01(value); }
        /// <summary>At strength 1, the share of brightness the village outside the room loses.</summary>
        public float RoomRecedeDimAtFull { get => _roomRecedeDimAtFull; set => _roomRecedeDimAtFull = Mathf.Clamp01(value); }
        /// <summary>At strength 1, the share of the way the village outside the room is pulled toward grey.</summary>
        public float RoomRecedeGreyAtFull { get => _roomRecedeGreyAtFull; set => _roomRecedeGreyAtFull = Mathf.Clamp01(value); }
        /// <summary>Seconds the recede takes to come and to go (0 = a cut).</summary>
        public float RoomRecedeEaseSeconds { get => _roomRecedeEaseSeconds; set => _roomRecedeEaseSeconds = Mathf.Max(0f, value); }

        public float Strength { get => _strength; set => _strength = Mathf.Clamp01(value); }
        public Color ShadowColor { get => _shadowColor; set => _shadowColor = value; }
        public int MaxShadows { get => _maxShadows; set => _maxShadows = Mathf.Clamp(value, 1, 64); }
        /// <summary>How many lamps may throw one caster's shadow at once (its strongest K).</summary>
        public int MaxShadowsPerCaster { get => _maxShadowsPerCaster; set => _maxShadowsPerCaster = Mathf.Clamp(value, 1, 8); }
        /// <summary>How far outside the view a shadow is already chosen, metres.</summary>
        public float ShadowViewMarginMetres { get => _shadowViewMarginMetres; set => _shadowViewMarginMetres = Mathf.Max(0f, value); }
        /// <summary>The fade at the budget's edge, as a fraction of the cut-off score (0 = hard).</summary>
        public float BudgetFadeWidth { get => _budgetFadeWidth; set => _budgetFadeWidth = Mathf.Clamp(value, 0f, 4f); }
        public float RefreshHz { get => _refreshHz; set => _refreshHz = Mathf.Max(1f, value); }
        /// <summary>Above this share of its height below its feet, a caster lies on the ground and throws nothing.</summary>
        public float GroundArtBelowFootFraction
        {
            get => _groundArtBelowFootFraction;
            set => _groundArtBelowFootFraction = Mathf.Clamp01(value);
        }
        public float LengthAtNoon { get => _lengthAtNoon; set => _lengthAtNoon = Mathf.Max(0f, value); }
        public float LengthAtHorizon { get => _lengthAtHorizon; set => _lengthAtHorizon = Mathf.Max(0f, value); }
        public float MaxLength { get => _maxLength; set => _maxLength = Mathf.Max(0f, value); }
        /// <summary>The length cap for a lamp inside a room (× height); see <see cref="LampShadowMath.MaxLengthFor"/>.</summary>
        public float IndoorMaxLength { get => _indoorMaxLength; set => _indoorMaxLength = Mathf.Max(0f, value); }
        public float IndoorLayDown { get => _indoorLayDown; set => _indoorLayDown = Mathf.Clamp(value, 0f, 0.95f); }
        public float IndoorShadowStrength { get => _indoorShadowStrength; set => _indoorShadowStrength = Mathf.Clamp01(value); }
        public float MinLampHeightMeters { get => _minLampHeightMeters; set => _minLampHeightMeters = Mathf.Max(0.05f, value); }
        public float MinShearDenominator { get => _minShearDenominator; set => _minShearDenominator = Mathf.Clamp(value, 0.05f, 1f); }
        public bool PixelSnap { get => _pixelSnap; set => _pixelSnap = value; }
        public float PixelsPerUnit { get => _pixelsPerUnit; set => _pixelsPerUnit = Mathf.Max(1f, value); }

        /// <summary>
        /// The shipped defaults as an in-memory profile (no asset on disk), so the system works in
        /// EVERY scene with zero wiring — the self-installing requirement. The owner overrides it by
        /// shipping a tuned <c>Resources/LampShadowProfile.asset</c>.
        /// </summary>
        public static LampShadowProfile CreateDefault()
        {
            var p = CreateInstance<LampShadowProfile>();
            p.name = "LampShadowProfile (built-in default)";
            return p;
        }
    }
}
