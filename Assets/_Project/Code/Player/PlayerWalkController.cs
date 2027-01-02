using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Core.Placing;

namespace HiddenHarbours.Player
{
    /// <summary>4-way facing for the on-foot fisher — matches the FisherSheet row order.</summary>
    public enum Facing { Down = 0, Up = 1, Left = 2, Right = 3 }

    /// <summary>
    /// On-foot, top-down WASD walk (step 1 of the on-foot player; boarding/sailing is the next step).
    /// Drives a Rigidbody2D (gravityScale 0) from WASD/arrows and animates the sliced FisherSheet
    /// (3×4 of 32×64 px: rows Down/Up/Side, cols idle/walk1/walk2) on a gentle [walk1, idle,
    /// walk2, idle] cycle (~230 ms/frame). Honest metric scale — the 32×64 frame is 1×2 m at PPU 32
    /// (~1.8 m of fisher within it); never rescaled. A footprint collider (added in the scene) plus the
    /// island's shore edge keep the player out of open water.
    ///
    /// <para><b>Three facings of art, four facings on screen.</b> The fisher art carries only THREE drawn
    /// rows — Down (row 0), Up (row 1) and ONE Side (row 2, drawn facing LEFT). The OTHER side is a
    /// guaranteed-matched MIRROR: Right reuses the same Side-row frames with <c>SpriteRenderer.flipX</c>.
    /// So only three facings ever need to be authored and the fourth can never drift from its mirror.
    /// (The sheet keeps the historical 12-cell/96×256 shape — row 3 is a harmless un-flipped copy of the
    /// Side row, never read here — so the FisherSheet asset and the scene builders stay byte-for-byte
    /// shaped like the classic and a revert is a one-file swap.) The flip mirrors about the cell's
    /// horizontal centre because the slices use a BottomCentre pivot, so the mirrored Right facing lands
    /// exactly where Left/Down/Up do — no sideways jump.</para>
    ///
    /// <para><b>Input arrives as INTENTS</b> (<see cref="WalkIntents"/>, ADR 0043), read once per frame
    /// from <see cref="WalkInputSource"/>: the bindings asset by default
    /// (<see cref="DeviceWalkIntentSource"/> — the keys this controller used to poll inline, byte for
    /// byte, now declared in <c>HiddenHarbours.inputactions</c>), or whatever
    /// <see cref="ConfigureWalkInput"/> hands in — a <see cref="HeldWalkIntents"/> is how a PlayMode
    /// journey walks her without a keypress. This controller never touches a device. The
    /// movement/facing/animation logic is pure static helpers so it is fully unit-testable without the
    /// play-mode lifecycle.</para>
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    public class PlayerWalkController : MonoBehaviour, IConstrainedWalker, IReachingFeet, IStandsOnGround
    {
        [Tooltip("Walk speed on foot (m/s).")]
        [SerializeField] private float _moveSpeed = 3f;

        [Tooltip("Sprint speed on foot (m/s) while Shift is held — the fisher's hurry. This must stay " +
                 "comfortably ABOVE the character skin's RunSpeedThreshold (CharacterVisualDef, 4.5 m/s on " +
                 "FisherIso) or the run sheet can never play: the sprite driver picks idle/walk/run purely " +
                 "from MEASURED speed, so sprint is expressed as speed and nothing else. Raise this to run " +
                 "sooner and harder; drop it below the skin's threshold and the fisher merely walks faster.")]
        [SerializeField, Min(0f)] private float _sprintSpeed = 5.5f;

        [Tooltip("Enforce the falling-tide walkability gate (St Peters): the fisher may only step onto " +
                 "ground exposed by the tide; a move into the water gently stops at the wading edge. " +
                 "Off-by-default so non-tidal land scenes (no terrain wired) need no change; the St " +
                 "Peters scene turns it on. Pure inland scenes can also just not register a TidalTerrain " +
                 "— the gate self-disables when no height map is present.")]
        [SerializeField] private bool _tideGatedWalk = false;

        [Tooltip("Optional shared GameConfig — the owner's wade tunables (WadeDepth / SwimLimit / " +
                 "WadeSlowFactor / SwimSlowFactor). When wired, its values override the serialized " +
                 "fallbacks below at Awake so there are no magic numbers in the build (rule 6). Left null " +
                 "in EditMode / non-tidal scenes the fallbacks apply (which mirror the config defaults).")]
        [SerializeField] private GameConfig _config;

        [Header("Wade model (owner-tunable; mirror GameConfig)")]
        [Tooltip("Deepest water still walkable on foot (m). Fallback for _config.WadeDepth.")]
        [SerializeField, Min(0f)] private float _wadeDepth = 0.5f;
        [Tooltip("Deepest water the player can move through on foot (m) — the escape-valve limit; deeper " +
                 "is boat-only (soft wall). Fallback for _config.SwimLimit.")]
        [SerializeField, Min(0f)] private float _swimLimit = 2.0f;
        [Tooltip("Move-speed multiplier at the deep edge of the wade band (0..1). Fallback for _config.WadeSlowFactor.")]
        [SerializeField, Range(0f, 1f)] private float _wadeSlowFactor = 0.6f;
        [Tooltip("Move-speed multiplier in the slow-swim band (0..1). Fallback for _config.SwimSlowFactor.")]
        [SerializeField, Range(0f, 1f)] private float _swimSlowFactor = 0.25f;
        [Tooltip("How close (m) to a HULL OUTLINE the boat-only soft wall steps aside, so a swimmer " +
                 "can get alongside a boat and climb aboard. Fallback for _config.SwimBoardReachMetres.")]
        [SerializeField, Min(0f)] private float _swimBoardReach = 6.0f;

        /// <summary>The RESOLVED wade threshold (m) this walker is actually using — the shared
        /// <see cref="GameConfig"/>'s value once <see cref="Awake"/> has read it, else the serialized
        /// fallback. Exposed so anything that must agree with the walk model reads the SAME number rather
        /// than resolving GameConfig a second time: <see cref="ControlSwitcher"/> asks it before setting a
        /// driver down, and a second resolution is a second place for the owner's tuning to be missed.</summary>
        public float WadeDepth => _wadeDepth;

        /// <summary>The RESOLVED boat-only threshold (m) this walker is using — see
        /// <see cref="WadeDepth"/> for why it is read from here rather than from the config again.</summary>
        public float SwimLimit => _swimLimit;

        /// <summary>
        /// The RESOLVED hull reach (m) at which this walker lets the boat-only wall step aside.
        ///
        /// <para>⚠ <b>Resolved LIVE off <see cref="GameServices.Config"/>, not cached in
        /// <see cref="Awake"/> like its four wade siblings above — and that is deliberate.</b>
        /// <c>PersistentCoreBuilder</c> never wires this component's <c>_config</c> reference (it sets
        /// <c>_tideGatedWalk</c> and the sheets and nothing else), so on the SHIPPED player the cached read
        /// finds null and every wade tunable falls back to its serialized mirror. Those four mirror the
        /// asset's values today, so nothing is visibly wrong — but a NEW key resolved that way would be a
        /// dial the owner can turn in <c>GameConfig.asset</c> with no effect whatsoever, which is exactly
        /// the trap rule 6 exists to prevent. This reads the live service the way
        /// <c>ControlSwitcher.BoardReachMetres</c> does, so the owner's number lands with no scene re-bank
        /// and no Awake-order assumption. (The four siblings are left alone on purpose: changing how a
        /// shipped tunable resolves is a behaviour change, and this PR is not the place for it.)</para>
        /// </summary>
        public float SwimBoardReach =>
            GameServices.Config != null ? GameServices.Config.SwimBoardReachMetres : _swimBoardReach;

        [Tooltip("Seconds per animation frame (~230 ms — a gentle, readable walk).")]
        [SerializeField] private float _frameSeconds = 0.23f;

        [Tooltip("The FisherSheet frames in slice order (_0..): rows Down/Up/Side(+padding), cols " +
                 "idle/walk1/walk2. Wired by the greybox builder from the sliced sheet. Only the first " +
                 "three rows (9 frames) are read — Right mirrors the Side row via flipX.")]
        [SerializeField] private Sprite[] _frames;

        // Walk cycle as COLUMN indices within a facing's 3 frames: walk1, idle, walk2, idle.
        private static readonly int[] WalkCycle = { 1, 0, 2, 0 };

        private Rigidbody2D _rb;
        private SpriteRenderer _renderer;
        // Set once at Awake: an 8-direction iso skin (IsoCharacterSprite) is installed and complete, so THAT
        // component owns SpriteRenderer.sprite and this controller must not write a frame or a flipX — two
        // drivers writing the same renderer is a fight, not a fallback. The 4-way facing/animation logic
        // below is left intact and still runs (it is pure, tested, and the fallback path when no iso skin is
        // wired), it just stops being drawn. Cached as a bool so there is no per-frame GetComponent (rule 7).
        private bool _isoSkinOwnsSprite;
        private Facing _facing = Facing.Down;
        private Vector2 _moveInput;
        private bool _sprintHeld;

        /// <summary>
        /// ⭐ Where the on-foot intents come from — the one input seam of the walk (ADR 0043). Unset means
        /// the bindings asset (<see cref="DeviceWalkIntentSource"/>); a test hands in a
        /// <see cref="HeldWalkIntents"/> so a move survives the frame. Never serialized: a source is code,
        /// not scene data (the <c>ControlSwitcher.DriveInputSource</c> pattern).
        /// </summary>
        private IControlIntentSource<WalkIntents> _input;
        private float _animTimer;
        private int _animStep;

        // On-foot water state — the last band we published, so the signal fires only on a genuine change.
        private OnFootWaterState _waterState = OnFootWaterState.Dry;
        private bool _waterStateInit;

        public Facing CurrentFacing => _facing;

        public IWalkMovementConstraint MovementConstraint { get; set; }

        /// <summary>What the player asks of his feet this frame, whoever is moving them.</summary>
        public Vector2 AskedMove { get; private set; }

        bool IReachingFeet.OnItsFeet => isActiveAndEnabled;
        bool IReachingFeet.Swimming => WaterState == OnFootWaterState.Swim;
        Vector2 IReachingFeet.FacingUnit => FacingUnitVector(CurrentFacing);

        private bool _guided;
        private Vector2 _guideMove;
        private Vector2? _guideShift;

        /// <summary>His hands are at something, and his feet go with them: he walks the way of
        /// <paramref name="move"/>, or shifts at <paramref name="shift"/> (m/s) without a stride. The shore,
        /// the walls and every other rule of his walking hold as ever.</summary>
        public void Guide(Vector2 move, Vector2? shift)
        {
            _guided = true;
            _guideMove = move;
            _guideShift = shift;
        }

        public void EndGuide()
        {
            _guided = false;
            _guideShift = null;
        }

        /// <summary>The source the walk is read from — the bindings asset until something else is
        /// configured. Made lazily, so a controller that never runs a frame never touches the input
        /// system for it.</summary>
        public IControlIntentSource<WalkIntents> WalkInputSource
        {
            get
            {
                if (_input == null) _input = new DeviceWalkIntentSource();
                return _input;
            }
        }

        /// <summary>Hand the walk a different source — a scripted journey, tooling, a future device. Null
        /// restores the bindings asset. Takes effect on the next frame's read.</summary>
        public void ConfigureWalkInput(IControlIntentSource<WalkIntents> source) => _input = source;

        /// <summary>The player's current on-foot water state (Dry/Wade/Swim) — public so the HUD/VFX can
        /// read it directly as well as via the <see cref="OnFootWaterStateChanged"/> signal. Deep never
        /// occurs on foot (it is soft-walled off).</summary>
        public OnFootWaterState WaterState => _waterState;

        // ---- pure logic (unit-testable) -----------------------------------------------------

        /// <summary>Desired top-down velocity for a move input (diagonals clamped so they're not faster).</summary>
        public static Vector2 VelocityFor(Vector2 moveInput, float speed)
            => Vector2.ClampMagnitude(moveInput, 1f) * Mathf.Max(0f, speed);

        /// <summary>
        /// The speed the fisher should move at this tick (m/s) — the ONE signal that expresses sprinting.
        ///
        /// <para>There is deliberately no "is running" flag anywhere: <see cref="Core.IsoCharacterSprite"/>
        /// already chooses idle/walk/run from the speed it MEASURES off the transform, so raising the speed
        /// past the skin's <c>RunSpeedThreshold</c> is the whole feature. One speed signal, one selector —
        /// a second path for choosing the run sheet could only ever drift out of step with the first.</para>
        ///
        /// <para><b>Sprinting is a dry-and-wading privilege, never a swimming one (P5).</b> Past the wade
        /// band the fisher is swimming for the shore, and a swimmer who could sprint would make the water
        /// toothless — so beyond <paramref name="wadeDepth"/> the sprint is simply refused and the walk speed
        /// stands. Within the wade band sprint IS allowed, but it is still handed to
        /// <see cref="ApplyWaterEdge"/> afterwards, so the owner's wade slow-factor multiplies it DOWN like
        /// any other speed (5.5 m/s × a 0.6 wade factor = 3.3 m/s — below the run threshold, so the fisher
        /// visibly drops back to a walk as the water takes her legs, for free and with no extra code).</para>
        /// </summary>
        /// <param name="sprintHeld">Is the sprint control held this tick?</param>
        /// <param name="walkSpeed">The ordinary walk speed (m/s).</param>
        /// <param name="sprintSpeed">The sprint speed (m/s).</param>
        /// <param name="depthAtFeet">Water depth at the fisher's feet (m); ≤ 0 is dry. Pass
        /// <see cref="float.NegativeInfinity"/> where no tide/terrain is wired — dry land, sprint allowed.</param>
        /// <param name="wadeDepth">Deepest walkable-wade water (m); deeper than this is swimming.</param>
        public static float SpeedFor(bool sprintHeld, float walkSpeed, float sprintSpeed,
                                     float depthAtFeet, float wadeDepth)
        {
            if (!sprintHeld) return walkSpeed;
            if (depthAtFeet > wadeDepth) return walkSpeed;   // swimming — you don't sprint out of the sea
            // Never let a mis-set sprint tunable make the fisher SLOWER than her own walk.
            return Mathf.Max(walkSpeed, sprintSpeed);
        }

        /// <summary>
        /// <paramref name="speed"/> (a walk or sprint speed, m/s) with the player's
        /// <see cref="TraitStat.WalkSpeed"/> factor applied (traits slice 1, Speedwalker), read through the
        /// Core seam <see cref="GameServices.Traits"/>. With no traits the factor is exactly 1 and the speed
        /// comes back untouched, so the walk is bit-for-bit what it was. Applied BEFORE <see cref="SpeedFor"/>
        /// and the wade bands, so the sea still slows a fast walker exactly as much, proportionally.
        ///
        /// <para>Needs slice 1: the factor is now the trait x needs product from
        /// <see cref="CharacterFactors"/>, so hunger and tiredness slow the walk gently (never below the
        /// config floor). Fed, rested and trait-less it is still exactly 1.</para>
        /// </summary>
        public static float WithWalkTrait(float speed)
            => CharacterFactors.ApplyPlayer(speed, TraitStat.WalkSpeed);

        /// <summary>Facing from the move direction; keeps the current facing when input is ~zero.</summary>
        public static Facing FacingFor(Vector2 moveInput, Facing current)
        {
            if (moveInput.sqrMagnitude < 0.0001f) return current;
            if (Mathf.Abs(moveInput.x) > Mathf.Abs(moveInput.y))
                return moveInput.x > 0f ? Facing.Right : Facing.Left;
            return moveInput.y > 0f ? Facing.Up : Facing.Down;
        }

        /// <summary>
        /// The four-way facing nearest a <b>GROUND compass bearing</b> (degrees, 0 = North, clockwise) —
        /// how a fisher who has been PLACED somewhere ends up looking, rather than one who walked there.
        ///
        /// <para><b>A ground bearing, not a world-XY angle, and the distinction is the whole point</b>
        /// (ADR 0034). The ¾ camera foreshortens the depth axis by <c>sin 40°</c>, so a direction that
        /// looks like 45° in world XY is a ground bearing of 32.7°; feeding raw world XY into a bucketing
        /// like this one draws the neighbouring facing across about a fifth of the compass. Callers pass a
        /// bearing already un-squashed through <see cref="IsoCharacterMath.GroundHeadingFor"/> — the number
        /// has one home, and this function does not get to re-derive it.</para>
        ///
        /// <para>Buckets to the nearest CARDINAL, because there are only four of them: the diagonals have
        /// no row of their own in this fallback model and each falls to the axis it is nearer.</para>
        /// </summary>
        public static Facing FacingForGroundBearing(float bearingDegrees)
        {
            float b = Mathf.Repeat(bearingDegrees, 360f);
            if (b < 45f || b >= 315f) return Facing.Up;      // North
            if (b < 135f) return Facing.Right;               // East
            if (b < 225f) return Facing.Down;                // South
            return Facing.Left;                              // West
        }

        /// <summary>
        /// Point the fisher a way without moving them — for a transition that PLACES the character (stepping
        /// out of a truck at her door), where there is no motion for the usual velocity read to measure.
        ///
        /// <para><b>It is not only about the sprite.</b> On a rig with an iso skin the drawn row is chosen
        /// by <see cref="IsoCharacterSprite"/> from measured motion and this flag changes nothing visible —
        /// but <c>ControlSwitcher.ActorNow</c> reports <see cref="FacingUnitVector"/> of exactly this value
        /// to <see cref="InteractResolver"/>, so it decides which facing-requiring candidates are reachable
        /// the instant the player is set down. A fisher placed beside a fixture while still "facing" the way
        /// they were when they got in would find it unreachable for no visible reason.</para>
        /// </summary>
        public void Face(Facing facing) => _facing = facing;

        /// <summary>
        /// The facing as a world-space UNIT VECTOR — the form the interact verb's forward-arc test needs
        /// (<see cref="InteractResolver"/>), where <see cref="Facing"/> the enum means nothing.
        ///
        /// <para>Screen axes, matching the enum's own meaning and the sheet rows it selects: Down is −Y,
        /// Up is +Y. Kept here rather than in Core because the four-way facing is this controller's model
        /// of the fisher, and Core may not name it (rule 4) — Core is handed the vector, not the enum.</para>
        /// </summary>
        public static Vector2 FacingUnitVector(Facing facing) => facing switch
        {
            Facing.Up => Vector2.up,
            Facing.Left => Vector2.left,
            Facing.Right => Vector2.right,
            _ => Vector2.down,   // Down is the enum's default and the sheet's row 0.
        };

        /// <summary>
        /// Which SHEET ROW a facing draws from. Down/Up have their own rows (0, 1); Left and Right BOTH
        /// draw the single Side row (2) — Right is the mirror (see <see cref="FlipXFor"/>). This is what
        /// lets the art carry only three facings while the screen shows four.
        /// </summary>
        public static int SheetRow(Facing facing) => facing switch
        {
            Facing.Down => 0,
            Facing.Up => 1,
            _ => 2, // Left and Right share the Side row; Right flips it.
        };

        /// <summary>True when the facing should be drawn mirrored (flipX). The Side art is drawn facing
        /// LEFT, so only Right is flipped — the matched mirror of the drawn side.</summary>
        public static bool FlipXFor(Facing facing) => facing == Facing.Right;

        /// <summary>Sheet frame index for a facing + column (0 = idle, 1 = walk1, 2 = walk2). Left and
        /// Right resolve to the SAME Side-row frames; Right is differentiated by <see cref="FlipXFor"/>.</summary>
        public static int FrameIndex(Facing facing, int column)
            => SheetRow(facing) * 3 + Mathf.Clamp(column, 0, 2);

        /// <summary>The column to show at a given step of the walk cycle (wraps; negative-safe).</summary>
        public static int WalkCycleColumn(int step)
            => WalkCycle[((step % WalkCycle.Length) + WalkCycle.Length) % WalkCycle.Length];

        /// <summary>
        /// Resolve a tide-gated move into a wading-edge stop (St Peters falling-tide walkability, P1).
        /// Given the would-be velocity and a per-axis "is the position a small step along this axis
        /// walkable?" probe, this zeroes any velocity component that would step the fisher off exposed
        /// ground into the water — a gentle stop at the wading edge, never a teleport. The X and Y axes
        /// are gated independently so the player can still slide ALONG a shoreline (only the into-water
        /// component is cut), which keeps the emerging-sandbar walk feeling smooth rather than sticky.
        ///
        /// <para>Pure + static so it is fully EditMode-testable with a fake walkability probe — the probe
        /// is "would a step of <paramref name="probeDistance"/> m in this direction land on exposed
        /// ground?". The controller supplies a probe backed by <see cref="TidalWalkability"/>.</para>
        /// </summary>
        /// <param name="desiredVelocity">The velocity the input wants this tick (m/s).</param>
        /// <param name="origin">The fisher's current world position.</param>
        /// <param name="walkableAt">Probe: is this world position currently walkable (exposed)?</param>
        /// <param name="probeDistance">How far ahead to test along each axis (m). A small look-ahead so we
        /// stop at the edge before the body slides into the water.</param>
        public static Vector2 ApplyWadingEdge(Vector2 desiredVelocity, Vector2 origin,
                                              System.Func<Vector2, bool> walkableAt, float probeDistance)
        {
            if (walkableAt == null) return desiredVelocity;

            // If the fisher isn't on exposed ground right now (e.g. the tide rose under them), don't trap
            // them: allow any move so they can wade back toward dry ground. The gate only blocks STEPPING
            // OFF exposed ground INTO water, never escaping water you're already in (P5 forgiving).
            if (!walkableAt(origin)) return desiredVelocity;

            Vector2 v = desiredVelocity;
            float look = Mathf.Max(0f, probeDistance);

            // Gate each axis independently so you can slide along the shoreline.
            if (v.x != 0f)
            {
                Vector2 probe = origin + new Vector2(Mathf.Sign(v.x) * look, 0f);
                if (!walkableAt(probe)) v.x = 0f;
            }
            if (v.y != 0f)
            {
                Vector2 probe = origin + new Vector2(0f, Mathf.Sign(v.y) * look);
                if (!walkableAt(probe)) v.y = 0f;
            }
            return v;
        }

        /// <summary>
        /// Resolve a move against the owner's three-band wade model (P1/P5), depth-aware. Unlike the binary
        /// <see cref="ApplyWadingEdge"/>, this reads the water <b>depth</b> along each axis so it can (a)
        /// soft-wall only the boat-only band (depth &gt; <paramref name="swimLimit"/>) while <em>allowing</em>
        /// wade + swim (depth ≤ swimLimit), and (b) scale the whole velocity by the depth at the fisher's
        /// feet via <see cref="TidalExposure.MoveScaleForDepth"/> (full on dry, heavier as it deepens).
        ///
        /// <para><b>⭐ Alongside a boat, the wall steps aside (2026-09-04).</b> A registered hull within
        /// <c>GameConfig.SwimBoardReachMetres</c> of where the fisher stands opens the boat-only band, so
        /// she can get into the water beside a boat and climb aboard — the owner's "swim up to a hull and
        /// climb aboard anywhere". It is the narrowest relaxation of the boats-only rule that satisfies
        /// that sentence: out of reach of every hull the wall is exactly as it was, and a world with no
        /// hulls registered behaves bit-identically to one that never had the seam.</para>
        ///
        /// <para><b>Never trapped (P5).</b> If the fisher's ORIGIN is already deeper than the wade band
        /// (swim or deep — caught by a rising tide, or just disembarked), the boat-only wall is lifted for
        /// this tick so they can always move OUT toward shallower ground (they just move at the slow-swim
        /// crawl). The wall only ever blocks STEPPING FROM shallow-enough water INTO boat-only depth.</para>
        ///
        /// <para>Pure + static, fully EditMode-testable with a fake depth probe (depth in metres at a world
        /// position; ≤ 0 is dry). The controller supplies a probe backed by <see cref="TidalWalkability.DepthNow"/>.</para>
        /// </summary>
        /// <param name="desiredVelocity">The velocity the input wants this tick (m/s).</param>
        /// <param name="origin">The fisher's current world position.</param>
        /// <param name="depthAt">Probe: water depth (m) at a world position (≤ 0 = dry).</param>
        /// <param name="probeDistance">Look-ahead along each axis (m) for the soft wall.</param>
        /// <param name="wadeDepth">Deepest walkable-wade water (m).</param>
        /// <param name="swimLimit">Deepest on-foot water (m) — beyond is boat-only.</param>
        /// <param name="wadeSlowFactor">Speed multiplier at the deep edge of the wade band (0..1).</param>
        /// <param name="swimSlowFactor">Speed multiplier in the slow-swim band (0..1).</param>
        /// <param name="alongsideHullAt">Optional probe: is this world position within
        /// <c>GameConfig.SwimBoardReachMetres</c> of a registered hull's outline? Where it answers true
        /// the boat-only wall does not apply. Null (the default) is "there are no boats in this world",
        /// under which the model is exactly what it was before <see cref="HullPresences"/> existed.</param>
        public static Vector2 ApplyWaterEdge(Vector2 desiredVelocity, Vector2 origin,
                                             System.Func<Vector2, float> depthAt, float probeDistance,
                                             float wadeDepth, float swimLimit,
                                             float wadeSlowFactor, float swimSlowFactor,
                                             System.Func<Vector2, bool> alongsideHullAt = null)
        {
            if (depthAt == null) return desiredVelocity;

            float originDepth = depthAt(origin);
            // Scale the whole move by how deep the fisher is standing (feel curve; full on dry ground).
            float scale = TidalExposure.MoveScaleForDepth(originDepth, wadeDepth, swimLimit, wadeSlowFactor, swimSlowFactor);
            Vector2 v = desiredVelocity * scale;

            // ⭐ ALONGSIDE A BOAT THE WALL STEPS ASIDE (the owner, 2026-09-02: "a player should be able to
            // swim up to a hull and climb aboard anywhere"). A hull LIES in boat-only water, so the wall
            // that keeps a person out of it was also the thing standing between her and the gunwale she is
            // meant to be able to reach — and off the plank edge at St Peters both the dory and the cape
            // float over a dredged −4 m pocket. Asked of the fisher's OWN position, not of the probe: the
            // permission is "I am alongside a boat", which is a fact about where SHE is, and asking it per
            // axis would let a step reach into water she is not herself alongside.
            //
            // ⚠ This is the single narrowest relaxation of the ratified water-travel model (water travel
            // is boats only — memory `wading-and-water-travel-model`). Everywhere out of reach of a hull
            // the wall below is untouched, and with no hull registered this whole function is bit-identical
            // to what it was before the seam existed.
            if (alongsideHullAt != null && alongsideHullAt(origin)) return v;

            // If the fisher is ALREADY beyond the wade band (swim/deep), never trap them: lift the wall so
            // any direction is allowed — they swim OUT (at the slow-swim crawl already applied above).
            bool alreadyBeyondWade = originDepth > wadeDepth;
            if (alreadyBeyondWade) return v;

            float look = Mathf.Max(0f, probeDistance);

            // Soft-wall the boat-only band (depth > swimLimit) per axis, so you can still slide along shore.
            if (v.x != 0f)
            {
                Vector2 probe = origin + new Vector2(Mathf.Sign(v.x) * look, 0f);
                if (depthAt(probe) > swimLimit) v.x = 0f;
            }
            if (v.y != 0f)
            {
                Vector2 probe = origin + new Vector2(0f, Mathf.Sign(v.y) * look);
                if (depthAt(probe) > swimLimit) v.y = 0f;
            }
            return v;
        }

        /// <summary>The on-foot <see cref="OnFootWaterState"/> for a <see cref="DepthBand"/> — Deep folds to
        /// Swim because the player is soft-walled out of the deep band, so on foot they are only ever
        /// Dry/Wade/Swim.</summary>
        public static OnFootWaterState StateForBand(DepthBand band) => band switch
        {
            DepthBand.Dry => OnFootWaterState.Dry,
            DepthBand.Wade => OnFootWaterState.Wade,
            _ => OnFootWaterState.Swim, // Swim and (soft-walled) Deep both read as "in the water, swim out".
        };

        // ---- lifecycle ----------------------------------------------------------------------

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _renderer = GetComponent<SpriteRenderer>();
            // The stink lines over his head while he is dirty ride along with the player, so no scene or
            // prefab needs editing to get them (GameConfig.StinkLines.Enabled).
            if (GetComponent<StinkLinesPresenter>() == null) gameObject.AddComponent<StinkLinesPresenter>();
            // The same for the bath and seat poses and the soap bubbles while he washes (GameConfig.WashVisuals).
            if (GetComponent<PlayerFixturePosePresenter>() == null) gameObject.AddComponent<PlayerFixturePosePresenter>();
            if (GetComponent<PlayerFrothPresenter>() == null) gameObject.AddComponent<PlayerFrothPresenter>();
            // Hand the picture over to the 8-direction iso skin when one is installed (see the field's note).
            // HasArt reads only serialized data, so this is safe whichever component's Awake runs first.
            var isoSkin = GetComponent<HiddenHarbours.Core.IsoCharacterSprite>();
            _isoSkinOwnsSprite = isoSkin != null && isoSkin.HasArt;
            // Direct region starts can supply an iso walker without the persistent core's
            // foot sort. Give it the same moving sort, leaving an authored writer alone.
            if (isoSkin != null && !TryGetComponent<HiddenHarbours.Art.YSortSprite>(out _))
                gameObject.AddComponent<HiddenHarbours.Art.YSortSprite>().Dynamic = true;
            // His sheet's footfalls are the player's own (heard clearly), not a passer-by's.
            if (isoSkin != null) isoSkin.Footfalls = FootfallSource.Player;
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous; // don't tunnel the shore edge

            // Owner's wade tunables: prefer the shared GameConfig (no magic numbers, rule 6); the serialized
            // fields are the fallback (they mirror the config defaults) so EditMode/non-tidal scenes work unwired.
            if (_config != null)
            {
                _wadeDepth = _config.WadeDepth;
                _swimLimit = _config.SwimLimit;
                _wadeSlowFactor = _config.WadeSlowFactor;
                _swimSlowFactor = _config.SwimSlowFactor;
                _swimBoardReach = _config.SwimBoardReachMetres;   // the fallback, kept in step where wired
            }

            // Built ONCE, not per tick: this closure is handed to ApplyWaterEdge every FixedUpdate, and a
            // fresh lambda each time would be a per-frame allocation on the player's hot path (rule 7).
            // It reads the resolved field rather than capturing its value, so a runtime re-tune lands.
            _alongsideHull = p => HullPresences.WithinReachNow(p, SwimBoardReach);

            ApplyFrame(_facing, 0);
        }

        private void Update()
        {
            // THE ONE READ PER FRAME (ADR 0043 §2): the gates — the shell holding the world, a UI owning
            // the move axis — are applied inside the source, so the facing, the walk cycle and the
            // velocity all derive from one already-gated answer and cannot disagree about it.
            WalkIntents intents = WalkInputSource.Read();
            _moveInput = intents.Move;
            _sprintHeld = intents.Sprint;
            AskedMove = _moveInput;
            if (_guided) { _moveInput = _guideMove; _sprintHeld = false; }
            _facing = FacingFor(_moveInput, _facing);

            int column;
            if (_moveInput.sqrMagnitude > 0.0001f)
            {
                _animTimer += Time.deltaTime;
                while (_frameSeconds > 0f && _animTimer >= _frameSeconds)
                {
                    _animTimer -= _frameSeconds;
                    _animStep++;
                }
                column = WalkCycleColumn(_animStep);
            }
            else
            {
                _animTimer = 0f;
                _animStep = 0;
                column = 0; // idle frame when still
            }
            ApplyFrame(_facing, column);

            // Boot prints (GroundPrintMade): spaced by distance walked, so standing still lays none; the
            // print layer decides whether this ground takes them (grass/sand/mud/dirt, never decks or water).
            _footPrints.Track(_rb != null ? _rb.position : (Vector2)transform.position);
        }

        private readonly FootPrintTrail _footPrints = new FootPrintTrail();

        private void OnEnable()
        {
            OnFootPresences.Register(transform);
            GroundStanders.Join(this);
        }

        // Under the feet, while this player is on foot: nothing is set down there.
        bool IStandsOnGround.TryOutline(System.Collections.Generic.List<Vector2> corners)
        {
            const float half = 0.15f;
            Vector2 at = transform.position;
            corners.Add(at + new Vector2(-half, -half)); corners.Add(at + new Vector2(half, -half));
            corners.Add(at + new Vector2(half, half)); corners.Add(at + new Vector2(-half, half));
            return true;
        }

        bool IStandsOnGround.StandOutside(Rect ground) => false;

        bool IStandsOnGround.StandAt(Vector2 spot)
        {
            transform.position = new Vector3(spot.x, spot.y, transform.position.z);
            if (_rb != null) _rb.position = spot;
            return true;
        }

        // Re-enabled after a boat or a vehicle: start a fresh trail rather than one stride from the old one.
        private void OnDisable()
        {
            OnFootPresences.Unregister(transform);
            _throughPlants.Reset();
            GroundStanders.Leave(this);
            _footPrints.Reset();
            LeaveTheWater();
        }

        /// <summary>
        /// The player has stopped being ON FOOT (the switcher hands him to the deck, the helm, a vehicle,
        /// or the boarding move): whatever band he was in, he is out of the water now, so a Wade or Swim
        /// ends here with one <see cref="OnFootWaterStateChanged"/> back to Dry.
        ///
        /// <para>Without it the last band was simply left standing. The band is published on transitions
        /// only and this controller stops ticking while he is aboard, so climbing out of a swim onto a
        /// deck never said "dry": the sea rinse kept washing him (the cleanliness responder ends the wash
        /// on that edge), and the swim splashes and pose kept their Swim too. Back on foot, the next tick
        /// publishes whatever water he steps into, from Dry, as a fresh edge.</para>
        ///
        /// <para>Called from <c>OnDisable</c>; public so an EditMode test can drive it (a disable in edit
        /// mode runs no callbacks). Idempotent: already dry, or never placed, publishes nothing.</para>
        /// </summary>
        public void LeaveTheWater()
        {
            if (!_waterStateInit || _waterState == OnFootWaterState.Dry) return;
            OnFootWaterState prev = _waterState;
            _waterState = OnFootWaterState.Dry;
            EventBus.Publish(new OnFootWaterStateChanged(OnFootWaterState.Dry, prev, false, 0f));
        }

        // The cached "am I alongside a boat?" probe (see Awake). Null until Awake runs, which is exactly
        // the pure function's "no boats in this world" case — so an unawakened rig behaves as before.
        private System.Func<Vector2, bool> _alongsideHull;

        [Tooltip("Wading-edge look-ahead (m): how far ahead of the fisher the tide gate probes for exposed " +
                 "ground, so movement stops just before stepping into the water. A little more than one " +
                 "tick of travel keeps the stop clean without feeling sticky.")]
        [SerializeField] private float _wadeProbeDistance = 0.5f;

        private PlantSlowing.Pace _throughPlants;

        private void FixedUpdate()
        {
            if (_rb == null) return;

            // Depth at the feet, read ONCE per tick and shared by the sprint gate and the water state (the
            // probe is the same reading; calling it twice would only invite the two to disagree). Where no
            // tide gate is wired there is no water to be in, so the sprint gate sees "dry".
            float depthAtFeet = _tideGatedWalk ? TidalWalkability.DepthNow(_rb.position) : float.NegativeInfinity;

            float speed = SpeedFor(_sprintHeld, WithWalkTrait(_moveSpeed), WithWalkTrait(_sprintSpeed),
                                   depthAtFeet, _wadeDepth);
            // Thick growth holds him back a little, walking or running (PlantSlowing; nothing where no field answers).
            speed *= 1f - _throughPlants.Step(_rb.position, false, Time.fixedDeltaTime);
            Vector2 desired = _guided && _guideShift.HasValue ? Vector2.ClampMagnitude(_guideShift.Value, speed)
                                                              : VelocityFor(_moveInput, speed);

            // The owner's three-band wade model (St Peters, P1/P5): full speed on dry ground, slowed as you
            // wade, a crawl in the slow-swim escape band, and a soft wall at boat-only depth — but NEVER a
            // trap (already-deep → free to swim out). Depth-aware, per-axis so you slide along the shore.
            // Pure helper + a Core-seam depth probe (TidalWalkability.DepthNow), self-disabling where no
            // terrain/tide is wired (DepthNow returns -inf → dry → full speed, no wall).
            if (_tideGatedWalk)
            {
                desired = ApplyWaterEdge(desired, _rb.position, TidalWalkability.DepthNow, _wadeProbeDistance,
                                         _wadeDepth, _swimLimit, _wadeSlowFactor, _swimSlowFactor,
                                         _alongsideHull);
                UpdateWaterState(depthAtFeet);
            }

            var constraint = MovementConstraint;
            if (constraint is Object obj && obj == null) MovementConstraint = constraint = null;
            if (constraint != null && Time.fixedDeltaTime > 0f)
                desired = (constraint.ConstrainWalk(_rb.position + desired * Time.fixedDeltaTime)
                           - _rb.position) / Time.fixedDeltaTime;
            _rb.linearVelocity = desired;
        }

        /// <summary>
        /// Track the on-foot water band at the fisher's feet and publish <see cref="OnFootWaterStateChanged"/>
        /// on a genuine transition (never per frame) — the single edge the HUD hooks for the canon "flood
        /// making — head in" warning and audio/VFX for a wade splash. Deep folds to Swim (soft-walled).
        /// </summary>
        private void UpdateWaterState(float depth)
        {
            var band = TidalExposure.BandForDepth(depth, _wadeDepth, _swimLimit);
            var next = StateForBand(band);
            if (_waterStateInit && next == _waterState) return;

            var prev = _waterState;
            _waterState = next;
            bool firstEdge = !_waterStateInit;
            _waterStateInit = true;
            if (firstEdge && next == OnFootWaterState.Dry) return; // don't announce "already dry" at spawn

            bool deepening = (int)next > (int)prev;
            EventBus.Publish(new OnFootWaterStateChanged(next, prev, deepening, Mathf.Max(0f, depth)));
        }

        // The move and the sprint used to be read here off Keyboard.current (W/A/S/D and the arrows summed
        // per axis, either Shift), with the MoveActionClaim gate applied in the read. Both now arrive as
        // WalkIntents from the source above, the gate applied in the source; the keys are declared in
        // HiddenHarbours.inputactions and pinned by ControlIntentSourceTests. Sprint alone still does
        // nothing: it is only ever a MULTIPLIER on a move that is already happening (SpeedFor feeds
        // VelocityFor), and a zero move is still zero however fast you meant it.

        private void ApplyFrame(Facing facing, int column)
        {
            // The iso skin owns the renderer when one is wired — write nothing at all, not even the flip
            // (a stale flipX would invert every westward iso facing, which are all separately DRAWN).
            if (_isoSkinOwnsSprite) return;
            if (_renderer == null || _frames == null) return;
            // Mirror the Side row for Right so the fourth facing is a guaranteed match of the drawn side.
            // (Set the flip even when the frame is missing so a half-wired sheet still faces correctly.)
            _renderer.flipX = FlipXFor(facing);
            int idx = FrameIndex(facing, column);
            if (idx >= 0 && idx < _frames.Length && _frames[idx] != null)
                _renderer.sprite = _frames[idx];
        }
    }
}
