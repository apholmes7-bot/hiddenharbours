using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// The dory's feel (Pillar 1). Each physics tick it reads the live <see cref="EnvironmentSample"/>
    /// (via the Core service contract — Boats never references the Environment module directly) and
    /// applies engine, rudder, hull drag relative to the water, wind shove, and a grounding check
    /// against tide. Built on Unity 6's Box2D-v3 2D physics. See design/boats-and-navigation.md.
    ///
    /// Greybox tuning note: the <see cref="ForceFeelScale"/>/<see cref="RudderFeelScale"/> constants
    /// translate the design-unit stats on the hull into a good 2D-physics feel; tune to taste. Real input
    /// arrives via DevBoatInput for now and an InputService later (ui-ux).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(CapsuleCollider2D))]   // hull collider: bumps shore + dock pilings (cozy, no damage)
    [RequireComponent(typeof(BoatMooring))]         // the rope/mooring (tie-up vs drift) rides on every boat
    public class BoatController : MonoBehaviour, IHullTrimSource, IHullAfloat, IHullTurnedHome
    {
        /// <summary>Astern thrust as a fraction of ahead, like a real prop pushes backward weaker (~40%).</summary>
        public const float DefaultAsternFactor = 0.4f;

        /// <summary>
        /// Greybox feel-scale that translates the hulls' design-unit FORCE stats (EnginePower, drag,
        /// windage, oar power) into a good 2D-physics feel. Shared by every force path so they stay in
        /// proportion to one another.
        ///
        /// <para>Public so the hull's OTHER force consumers can read the one scale instead of carrying a
        /// copy of the number: <see cref="BoatAnchor"/> reads it here. (<see cref="BoatMooring"/> predates
        /// this and still serializes its own <c>_driftFeelScale</c>, documented as "matched to
        /// BoatController.ForceFeelScale" — a copy this const exists to stop spreading.)</para>
        /// </summary>
        public const float ForceFeelScale = 0.01f;

        /// <summary>
        /// ⭐ <b>The body's own velocity drag</b>, handed to <c>Rigidbody2D.linearDamping</c> in
        /// <c>Awake</c> — a SECOND velocity-proportional resistance beside the hull's
        /// <see cref="BoatHullDef.ForwardDrag"/>, acting on a mass of <c>MassKg / 100</c>.
        /// The force pass adds <see cref="BodyDampingCurrentForce"/> so this resistance acts through
        /// the water; the mooring owns that correction while the controller is disabled.
        ///
        /// <para>Public and named because it is invisible from the def and therefore the term a drive
        /// forgets. <see cref="SailDrive"/> must balance BOTH to make a hull settle at a stated speed,
        /// and on a hull as heavy as a sloop this is the LARGER of the two; a test that wants the real
        /// number must read it here rather than transcribe 0.2 and quietly stop tracking it.</para>
        /// </summary>
        public const float HullLinearDamping = 0.2f;

        /// <summary>
        /// The body's own angular damping, handed to <c>Rigidbody2D.angularDamping</c> in <c>Awake</c>.
        /// Named so the load pass (<see cref="ApplyLoadInertia"/>) and a reader of her turn rate use the
        /// one number. Her steady turn rate is <c>T / (I · d)</c>; her turn's time constant is
        /// <c>1 / d</c>.
        /// </summary>
        public const float HullAngularDamping = 2.5f;

        /// <summary>
        /// The physics body's mass for a hull of <paramref name="massKg"/>: design kilograms over 100,
        /// never under 1. Named so a reader of her steady speed (the fuel meter) uses the SAME mass the
        /// body is given, instead of transcribing the 100 and quietly stopping tracking it.
        /// </summary>
        public static float BodyMassFor(float massKg) => Mathf.Max(1f, massKg / 100f);

        /// <summary>
        /// Moves the body's built-in damping into the water frame without changing its integrator.
        /// With implicit force-then-damping, adding m*d*current makes v'-current equal the damped
        /// through-water step. Read the live body's damping so a deliberately undamped fixture stays
        /// undamped. BoatMooring uses this same term while it owns the disabled controller's drift.
        /// Zero current adds exactly zero force. See design/hull-drag.md for the native-order gate.
        /// </summary>
        public static Vector2 BodyDampingCurrentForce(Vector2 current, float bodyMass, float linearDamping)
            => current * (bodyMass * linearDamping);

        /// <summary>
        /// Greybox feel-scale for the engine RUDDER torque. Matched to <see cref="ForceFeelScale"/> so the
        /// outboard's speed-scaled rudder has turning authority comparable to the Dory's differential-oar
        /// yaw on the same hull — i.e. the Punt actually answers the helm while making way (the §2 outboard
        /// turn), instead of the imperceptible swing the older 10×-smaller scale gave the larger hull. The
        /// "no pivot dead in the water" feel is unchanged: it lives in <see cref="RudderTorque"/>'s
        /// way-scaling, not here. Tune to taste.
        /// </summary>
        private const float RudderFeelScale = 0.01f;

        [SerializeField] private BoatHullDef _hull;
        [Tooltip("Fallback seabed depth below chart datum (m), used only where terrain/environment is absent.")]
        [SerializeField] private float _localSeabedDepth = 3f;

        [Header("Seakeeping (ADR 0018 B3 — the sea pushes the boat)")]
        [Tooltip("Optional shared GameConfig. When wired, its Seakeeping policy (master switch, bite strength, " +
                 "exposure falloff, per-axis weights) drives the environmental force — no magic numbers (rule 6). " +
                 "Left null (EditMode / unwired greybox) the serialized fallback below applies, which mirrors the " +
                 "config default.")]
        [SerializeField] private GameConfig _config;
        [Tooltip("Fallback seakeeping policy when no GameConfig is wired (mirrors SeakeepingSettings.Default). " +
                 "The FIELD shape is the same WaveFieldSettings the visual rock (BoatWaveMotion) and the shader " +
                 "bridge use — keep them identical until GameConfig unifies them (ADR 0018 note).")]
        [SerializeField] private SeakeepingSettings _seakeeping = SeakeepingSettings.Default;
        // The wave field's shape now comes from GameConfig.WaveField via GameServices (ADR 0018 §(5)),
        // so the hull is shoved by the same waves it visibly rocks on and the shader draws — no longer
        // "keep three copies identical" by hand. This is still the SIM path: the pure WaveMath at game
        // time, NOT the presentation animator (the addendum's contract is unchanged).
        [Tooltip("Shallows SLOW the boat — they never cut the helm. When the hull is aground/touching " +
                 "bottom this design-unit drag opposes its motion through the water, so the boat feels " +
                 "heavy and sluggish (the desired 'teeth'), but throttle, oars and rudder stay FULLY " +
                 "responsive — the player can always work their way out (P5, never-punishing). Friction, " +
                 "not a dead helm. Tune to taste.")]
        [SerializeField] private float _groundedSlowdownDrag = 900f;
        [Tooltip("Gate crossing on the authored tidal terrain (St Peters): the boat can only pass where " +
                 "the water is deeper than its draught, so the sandbar channel closes as the tide falls. " +
                 "Non-punishing — the hull eases to a stop at the shallows, no grounding/damage. " +
                 "Off-by-default; self-disables anyway where no TidalTerrain is wired (open water).")]
        [SerializeField] private bool _tideGatedCrossing = false;
        [Tooltip("How firmly the boat is held out of water too shallow to float it (design-unit drag " +
                 "against the into-shallows velocity). Forgiving: it stops you entering, it doesn't punish.")]
        [SerializeField] private float _shallowsHoldDrag = 600f;
        [Tooltip("Astern thrust as a fraction of ahead thrust. A real propeller pushes backward weaker " +
                 "(~40%) — enough to back off the dock without turning the dory into a reversing car.")]
        [SerializeField] private float _asternThrustFactor = DefaultAsternFactor;

        [Header("Rowing stroke (the one clock the oars, the rower and the surge read)")]
        [Tooltip("Frames/sec the 8-frame stroke cycle plays at a full-effort pull, before the rower's " +
                 "style scales it. The tempo the oars have always rowed at.")]
        [SerializeField] private float _strokeFramesPerSecond = DoryOarMath.DefaultStrokeFramesPerSecond;
        [Tooltip("|oar state| at or below which an oar's stroke phase holds.")]
        [SerializeField] private float _strokeDeadzone = DoryOarMath.DefaultOarDeadzone;
        [Tooltip("How much a GENTLE pull slows the sweep: 0 = every stroke at full tempo; 1 = the rate " +
                 "is proportional to effort.")]
        [Range(0f, 1f)]
        [SerializeField] private float _strokeEffortInfluence = DoryOarMath.DefaultEffortInfluence;
        [Tooltip("Stroke columns per second the second oar falls into step with the leading oar while " +
                 "both are pulled the same way. 0 = each oar keeps its own phase.")]
        [Min(0f)]
        [SerializeField] private float _strokePhaseLockColumnsPerSecond = DoryOarMath.DefaultPhaseLockColumnsPerSecond;
        [Tooltip("How whoever is at the oars rows: the stroke's timing and how the hull surges on the " +
                 "pull. Set by the rower (the player's helm input, or the game for a character it rows " +
                 "for); empty = the plain stroke and an even push, exactly as before.")]
        [SerializeField] private RowingStyleDef _rowingStyle;

        private RowStrokeClock _strokeClock;
        private RowingStyle _style = RowingStyle.Unstyled;
        private RowingStyleDef _styleBuiltFrom;
        private bool _styleBuilt;

        private Rigidbody2D _rb;
        private float _throttle;   // Engine: -1..1 (negative = astern)
        private BoatFuelTank _fuelTank;   // resolved lazily; none in an EditMode rig that adds none
        private float _dryTank01;         // 0 = her full engine, 1 = down to the dry crawl
        private float _steer;      // Engine: -1..1 (rudder)
        private float _leftOar;    // Oars: -1..1 (port-oar pull; negative = back-water)
        private float _rightOar;   // Oars: -1..1 (starboard-oar pull)
        private bool _brace;       // Oars: oars planted in the water = strong braking drag

        // --- Sail: the sheets, and what the last drive step read. -------------------------------
        // Sheets are HELD (a sheet is a held axis, not an edge) and default to the builder pages'
        // AUTO_TRIM, so a player who never touches one still sails. Hoist and furl are TRANSITIONS —
        // they change which sails are up, not how hard they are pulled — and are carried here for the
        // presenter, since nothing in the physics reads them yet (the polar is stated at full hoist).
        private bool _autoTrim = true;
        private float _mainSheet = 1f, _jibSheet = 1f;
        private float _hoist = 1f, _furl = 0f;

        /// <summary>The wind the last sail step resolved — true for the physics, apparent for the
        /// picture. Read by the HUD and by a presenter posing the rig; never written by them.</summary>
        public SailWind LastSailWind { get; private set; }

        /// <summary>The physics time of the last sail step, manned or drifting: how a presenter knows she is
        /// being sailed at all. Negative infinity before the first.</summary>
        public float LastSailStepTime { get; private set; } = float.NegativeInfinity;

        /// <summary>What the polar promised at that wind, knots. 0 in the no-go and 0 becalmed.</summary>
        public float LastSailTargetKn { get; private set; }

        /// <summary>
        /// The share of her full helm the wind and the sea asked of her on the last physics tick
        /// (<see cref="SeaYawMath"/>; positive = turning her bow to port). 0 in calm or sheltered water,
        /// with a line ashore, and on any tick that did not reach the sea-yaw pass. Read-only for tests and
        /// dev rigs; nothing steers by it.
        /// </summary>
        public float LastSeaYawHelmShare { get; private set; }

        // The mooring and anchor on this hull, if any. Looked up ONCE, on the first sea-yaw pass after the
        // hull is set (a test rig or a builder may add them after Awake but composes them before it sets
        // the hull), then cached, misses included: no per-tick component search. Read by the sea-yaw pass
        // only: a line ashore holds her head, an anchor turns it to the wind.
        private BoatMooring _mooringRef;
        private BoatAnchor _anchorRef;
        private bool _seaYawPartsResolved;

        // The sea the sim is running THIS tick (SimTrains), derived once and shared by the swell force
        // and the sea yaw. Cleared at the top of every physics tick; never saved (rule 5).
        private bool _simTrainsThisTick;
        private bool _simTrainsPublished;
        private WaveTrains _simTrains;

        /// <summary>
        /// ⭐ <b>Is she to be DRAWN in irons?</b> The one place anything may ask (owner ruling
        /// 2026-09-06): the picture is derived from the drive's OWN apparent wind, never from a second
        /// derivation and never from a threshold the presentation keeps for itself. A pose loop, a HUD
        /// instrument and a test all read THIS. False for a hull with no sail plan — she has no sails to
        /// flog. See <see cref="SailDrive.IsInIrons"/> for why it is a union of both frames.
        /// </summary>
        public bool DrawnInIrons => _hull != null && _hull.HasSailPlan &&
            SailDrive.IsInIrons(LastSailWind.TrueAngleDeg, LastSailWind.ApparentAngleDeg,
                                _hull.NoGoTrueWindDeg, _hull.SpriteIronsApparentDeg);

        /// <summary>Sheets, 0 eased .. 1 hardened — main then headsail. What the rig is posed with.</summary>
        public float MainSheet => _mainSheet;
        public float JibSheet => _jibSheet;

        /// <summary>Main up the mast, 0..1; headsail rolled onto the forestay, 0..1.</summary>
        public float Hoist => _hoist;
        public float Furl => _furl;

        /// <summary>True while the sheets are being trimmed for the player by AUTO_TRIM.</summary>
        public bool AutoTrim => _autoTrim;

        public BoatHullDef Hull => _hull;

        /// <summary>The region carrying this hull. It can stay behind when its owner walks away.</summary>
        public string BerthRegionId { get; set; }
        public BerthChart Berths { get; } = new BerthChart();

        /// <summary>Add to her position to measure a reach to the wharf she lies at (<see cref="PlayerBerth.PlanSide"/>).</summary>
        public Vector2 BerthPlanSide => Berths.PlanSide(BerthRegionId, transform, _hull);
        public bool IsAground { get; private set; }

        // True once a physics tick has measured the water under her (IsAground is then a reading, not a
        // default). Cleared by a hull swap, which has not been measured yet.
        private bool _hasGroundingReading;

        /// <summary>The <see cref="IHullAfloat"/> reading: none until a physics tick (manned or the
        /// unmanned drift) has measured the water under her, then afloat = not aground.</summary>
        public bool TryReadAfloat(out bool afloat)
        {
            afloat = _hasGroundingReading && !IsAground;
            return _hasGroundingReading;
        }
        public Vector2 Velocity => _rb != null ? _rb.linearVelocity : Vector2.zero;

        /// <summary>
        /// Helm state (-1 hard a-port .. 0 amidships .. +1 hard a-starboard) — the rudder input the Engine
        /// branch steers on, as set by <see cref="SetControl"/>. Symmetric with <see cref="LeftOar"/>/
        /// <see cref="RightOar"/>: the drive state a presentation layer must read to draw the boat honestly.
        ///
        /// <para>The outboard overlay (<c>OutboardMotorLayer</c>) PULLS this rather than being pushed a copy of
        /// it every frame. Pull is self-sourcing — the picture cannot fall out of step because some driving
        /// system forgot to write it, which is exactly the dropped-state blind spot #205 fixed for the oars.
        /// Read-only: presentation never writes back into the sim (rule 5).</para>
        /// </summary>
        public float Steer => _steer;

        /// <summary>
        /// Drive state (-1 full astern .. 0 neutral .. +1 full ahead) — the throttle the Engine branch
        /// runs, as set by <see cref="SetControl"/>. Same PULL contract as <see cref="Steer"/>: the
        /// diegetic lever/tiller overlay (ADR 0025 S1) draws THIS value each frame rather than being
        /// pushed a copy, so the picture cannot fall out of step with the physics — one state, one
        /// owner (the flick-cast lesson: never two computations of one quantity). Read-only:
        /// presentation never writes back into the sim (rule 5); input intents land in
        /// <see cref="SetControl"/>.
        /// </summary>
        public float Throttle => _throttle;

        // --- Autopilot (heading hold): transient, never saved, so a load starts with it off. ----
        private HeadingHoldAutopilot _autopilotCore;
        private bool _knockSinceLastStep;   // a hard enough collision since the last physics step

        // Built on first use (a component added in an EditMode rig never runs Awake) and wired once to
        // the Core signal, so every transition, from whichever call site, is announced exactly once.
        private HeadingHoldAutopilot Autopilot
        {
            get
            {
                if (_autopilotCore == null)
                {
                    _autopilotCore = new HeadingHoldAutopilot();
                    _autopilotCore.StateChanged += (engaged, reason) =>
                        EventBus.Publish(new AutopilotStateChanged(this, engaged, reason));
                }
                return _autopilotCore;
            }
        }

        /// <summary>Is the autopilot holding her heading? While it is, it writes <see cref="Steer"/>
        /// from the fixed step and the helm's key read passes that value through untouched.</summary>
        public bool AutopilotEngaged => Autopilot.Engaged;

        /// <summary>The heading the autopilot is holding (degrees, counter-clockwise; meaningful while
        /// <see cref="AutopilotEngaged"/>).</summary>
        public float AutopilotTargetHeadingDegrees => Autopilot.TargetHeadingDegrees;

        /// <summary>Why the autopilot last let go or refused to engage.</summary>
        public AutopilotDisengage AutopilotLastDisengage => Autopilot.LastDisengage;

        /// <summary>Port-oar stroke state (-1 back-water .. +1 forward), for the per-oar row rig animation.</summary>
        public float LeftOar => _leftOar;
        /// <summary>Starboard-oar stroke state (-1 back-water .. +1 forward), for the per-oar row rig animation.</summary>
        public float RightOar => _rightOar;

        /// <summary>The stroke clock as of the last physics step: both oars' raw phases and rates.
        /// Read by the oar picture, which draws it at the frame's interpolation offset.</summary>
        public RowStrokeClock StrokeClock => _strokeClock;

        /// <summary>The rowing style whoever is at the oars rows (null = unstyled).</summary>
        public RowingStyleDef RowingStyleDef => _rowingStyle;

        /// <summary>The baked form of <see cref="RowingStyleDef"/>, built once per change.</summary>
        public RowingStyle RowingStyle
        {
            get
            {
                EnsureRowingStyle();
                return _style;
            }
        }

        /// <summary>
        /// Who is at the oars says how they row. Cheap to call every frame: a repeat of the same def
        /// does nothing. Null = the plain stroke and an even push.
        /// </summary>
        public void SetRowingStyle(RowingStyleDef style)
        {
            _rowingStyle = style;
            EnsureRowingStyle();
        }

        private void EnsureRowingStyle()
        {
            if (_styleBuilt && ReferenceEquals(_styleBuiltFrom, _rowingStyle)) return;
            _style = RowingStyle.From(_rowingStyle);
            _styleBuiltFrom = _rowingStyle;
            _styleBuilt = true;
        }

        /// <summary>The stroke tempo from this hull's inspector.</summary>
        public RowStrokeTempo StrokeTempo => new RowStrokeTempo(_strokeFramesPerSecond, _strokeDeadzone,
                                                                _strokeEffortInfluence, _strokePhaseLockColumnsPerSecond);

        /// <summary>
        /// The per-oar drive multipliers for the oars at <paramref name="clock"/> rowing
        /// <paramref name="style"/>: how hard each oar pushes the hull at its own phase. Pure.
        /// </summary>
        public static void OarDriveMultipliers(in RowingStyle style, in RowStrokeClock clock,
                                               out float port, out float starboard)
        {
            port = style.ThrustMultiplier(RowStrokeClock.StrokePhaseOfColumns(clock.PortPhase));
            starboard = style.ThrustMultiplier(RowStrokeClock.StrokePhaseOfColumns(clock.StarboardPhase));
        }

        private void Awake()
        {
            // No boat flies a wind pennant (owner ruling 2026-11-20): the wind is read on the helm
            // instruments and the sea itself, so nothing is spawned for it here.

            // THE HELM-CONTROL SEAM (ADR 0025 S1): the Core relay the diegetic tiller/lever overlay
            // reads and steers through. Runtime-spawned like the hold's deck tray, so every already-built
            // scene grows the seam on load with no builder re-run; play mode only, because EditMode
            // tests build BoatControllers freely and must stay presentation-free.
            if (Application.isPlaying && GetComponent<HelmControlRelay>() == null)
                gameObject.AddComponent<HelmControlRelay>();

            // THE DEV BROW CYCLE (ADR 0025 S3d): one key steps the helm's brow instrument bare → depth
            // sounder → fish finder → bare, so every instrument that has shipped can be looked at from a
            // running game. Same runtime-spawn reasoning as the relay above (no builder re-run), and
            // mounted unconditionally on purpose: the component reads the relay's single dev predicate
            // rather than re-deriving it, so a shipped build has ONE flag to be false, not two.
            if (Application.isPlaying && GetComponent<DevInstrumentCycle>() == null)
                gameObject.AddComponent<DevInstrumentCycle>();

            // THE GROUND TACKLE: the anchor she lies to (sim) and the key that works it. Same
            // runtime-spawn reasoning as the three above — every already-built scene grows the hook on
            // load, with no builder re-run and no prefab churn. Play mode only for the same reason
            // (EditMode tests build BoatControllers freely and must stay presentation-free); an EditMode
            // rig that wants the tackle adds BoatAnchor itself.
            //
            // ⭐ Mounted on EVERY hull, rowed and consoled alike, including a hull whose data says she
            // carries no anchor: AnchorInput's own gate reads BoatHullDef.HasAnchor and simply stays
            // dead on her. Inert rather than absent — the BoatFuelTank convention — so the owner
            // enrolling a hull later is a Def edit with nothing to re-wire.
            if (Application.isPlaying && GetComponent<BoatAnchor>() == null)
            {
                gameObject.AddComponent<BoatAnchor>();
                gameObject.AddComponent<AnchorInput>();
            }

            // THE TANK (fuel-and-refuelling.md §9.2): what she carries, and the filler cap a can is
            // poured into. Same runtime-spawn reasoning as the tackle above — every already-built scene
            // grows the tank on load, no builder re-run, no prefab churn — and play mode only for the
            // same reason (EditMode tests build BoatControllers freely and must stay presentation-free;
            // an EditMode rig that wants the tank adds BoatFuelTank itself).
            //
            // ⭐ Mounted UNCONDITIONALLY, on every hull, including the ones with no tank. A hull whose
            // FuelCapacityLitres is 0 reports no grade, no capacity and no level, and the pour verb never
            // offers itself — so the component is inert rather than absent, and the owner enrolling a
            // hull later is a Def edit with nothing to re-wire. That is the whole point of the field
            // defaulting to "no tank".
            if (Application.isPlaying && GetComponent<BoatFuelTank>() == null)
                gameObject.AddComponent<BoatFuelTank>();

            // THE CABIN (ADR 0038): her interior, and the door into it. Same runtime-spawn reasoning as
            // the tank above — every already-built scene grows a cabin on load, no builder re-run and no
            // prefab churn — and play mode only for the same reason (EditMode tests build
            // BoatControllers freely and must stay presentation-free; an EditMode rig that wants a cabin
            // adds BoatInteriorInstaller itself).
            //
            // ⭐ Mounted UNCONDITIONALLY, like the tank, and INERT on the overwhelming majority of hulls:
            // a hull whose visual def names no BoatInteriorDef has never been measured, builds nothing,
            // and costs one null check. Enrolling a hull later is a Def edit with nothing to re-wire.
            if (Application.isPlaying && GetComponent<BoatInteriorInstaller>() == null)
                gameObject.AddComponent<BoatInteriorInstaller>();

            // ⭐ SHE IS A HULL YOU CAN SWIM UP TO (the owner, 2026-09-02). Puts her outline in
            // HullPresences so the wading model's boat-only wall steps aside within
            // GameConfig.SwimBoardReachMetres of her rail — without which the player's own dory floats in
            // water her owner is not allowed to enter, and "climb aboard anywhere" is unreachable from
            // the water. Same runtime-spawn reasoning as the components above (no builder re-run, no
            // prefab churn), and play mode only for the same reason — an EditMode rig that wants to be
            // in the registry installs HullPresence itself, which is also how a test says so on purpose.
            InstallHullPresence();

            // ⭐ SHE CARRIES WEIGHT. The load ledger sums what is aboard (the hold's catch, a pot on the
            // deck, anything a module adds through Core's ILoadAboard) and turns it into the factors the
            // force pass applies and the sink the drawer shows. Same runtime-spawn pattern and the same
            // play-mode-only reason as the parts above; INERT with nothing aboard (every factor exactly 1).
            if (Application.isPlaying && GetComponent<BoatLoadAboard>() == null)
                gameObject.AddComponent<BoatLoadAboard>();
            // …and it knows her hull NOW, not at the first helm tick: a boat loaded moored, parked at a
            // wharf or never boarded is resolved (and drawn) laden for her own hull from the first frame.
            BindLoadLedger();

            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.linearDamping = HullLinearDamping;
            _rb.angularDamping = HullAngularDamping;
            // Don't tunnel the thin shore-edge / dock colliders when nudging up to the dock.
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            // INTERPOLATE (ADR 0022 phase 5, the second half of the owner's "stuttery" rocking).
            // Physics steps at the fixed rate; the hull is DRAWN every render frame. Uninterpolated,
            // this body's transform is a 50 Hz staircase read by a 60 Hz renderer — some frames the
            // boat does not move, others it moves twice. A baked sprite hull hid that (it snaps to 8
            // or 32 facings and to 8 rock frames anyway); a mesh hull draws the staircase, because
            // drawing exactly what the transform says is the whole point of it. Measured on the wave
            // rider's own harness: the 50 Hz staircase TRIPLES the applied roll's frame-to-frame
            // acceleration ratio (1.57 → 4.59) even once the phase source is smooth, and on the old
            // phase it drove reconstruction sign-reversals from 1.7% of frames to 15.5%.
            // Set here, beside the other physics-policy normalisation, so every ALREADY-BUILT scene
            // self-heals on load — the owner does not have to re-run a builder to stop the stutter.
            // Visual-only: interpolation moves the rendered transform, never the simulated body, so
            // helm feel, colliders, mooring and the deck-walk clamp are untouched.
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            if (_hull != null) _rb.mass = BodyMassFor(_hull.MassKg);

            // Seakeeping policy: prefer the shared GameConfig (no magic numbers, rule 6); the serialized
            // field is the fallback (it mirrors the config default) so EditMode/unwired scenes still work.
            //
            // ⚠ The SHARED service is consulted when the serialized reference is empty, and that is a fix
            // rather than a flourish: `_config` is a per-COMPONENT reference, so a boat created at
            // runtime — spawned fleet, a test rig, anything not placed by a builder — had no config at
            // all and silently ran the CODE defaults, ignoring whatever the owner had tuned in
            // GameConfig.asset. ADR 0040's surf toggle is a GameConfig field, so without this a spawned
            // hull could not be switched off by the very dial that is supposed to switch it off.
            //
            // Behaviour-neutral today: every pre-existing key in the shipped asset already equals the
            // code default (Enabled 1, Strength 220, exponent 1.35, 6 m / 1 m, 1 / 1.3 / 0.7, yaw 0.9),
            // so this changes what a spawned boat READS, not what it currently does.
            if (_config != null) _seakeeping = _config.Seakeeping;
            else if (GameServices.Config != null) _seakeeping = GameServices.Config.Seakeeping;
        }

        /// <summary>
        /// The active seakeeping policy this controller is running (config-preferred, else the serialized
        /// fallback). Exposed for tests / dev rigs; resolved once at <see cref="Awake"/>.
        /// </summary>
        public SeakeepingSettings SeakeepingPolicy => _seakeeping;

        // The broken water under her as of the last physics tick — solved once in ApplySeakeeping and
        // read by BoatWaveMotion for the bore's LIFT. Calm on every tick that did not reach the solve.
        private SurfState _surfUnderHull = SurfState.Calm;

        /// <summary>
        /// <b>The broken water under this hull as of her last physics tick</b> (ADR 0040 revision 3) —
        /// the very <see cref="SurfState"/> the shove was assembled from, published for the presentation
        /// side rather than re-solved there. <see cref="SurfState.Calm"/> in deep water, on glass, with
        /// the seakeeping policy off, and on any tick that returned before the seakeeping pass.
        ///
        /// <para>A visual reader (LateUpdate) sees at most one fixed step of lag, which is the ordinary
        /// physics-to-presentation lag every other read here carries. What it can never see is a
        /// DIFFERENT surf from the one that shoved her.</para>
        /// </summary>
        public SurfState SurfUnderHull => _surfUnderHull;

        // --- Trim (owner 2026-09-21: "trim added to the boats depending on speed and deacceleration").
        // The along-keel force this step's DRIVE put on her, and the along-keel part of what her own
        // drag, brace and holds put on her — summed where each force is applied below, in the body's
        // force units, so the trim reads exactly the forces the physics got. Scratch for one step.
        private float _trimDrive, _trimResist;
        private float _trimTargetDegrees;
        private float _trimResponseSeconds;
        private int _trimRestSerial;

        /// <summary>
        /// <b>The bow angle her speed and her own drive ask for</b> (degrees, + = bow up), as of her
        /// last physics tick — <see cref="HullTrimMath.TargetDegrees"/> over her speed through the
        /// water, the speed her drive holds, and the along-keel acceleration her drive and drag
        /// produce. Published for the ONE drawer of her attitude (<see cref="MeshHullDriver"/>), which
        /// eases the picture after it; the physics never reads it. 0 with the policy off, on a hull
        /// that authors no trim, on a tick that returned before the forces, and while the helm is
        /// left (<c>OnDisable</c>) until the unmanned drift tick republishes it.
        /// </summary>
        public float TrimTargetDegrees => _trimTargetDegrees;

        /// <summary>Her drawn trim's lag, seconds — her hull's, else the policy default.</summary>
        public float TrimResponseSeconds => _trimResponseSeconds;

        /// <summary>Bumped by <see cref="Stop()"/> (a stop, a teleport, an arrival, a mooring) and
        /// <see cref="SetHull"/> (a swap, a load): the drawer puts her level AT ONCE rather than easing
        /// there. The helm let go under way (<see cref="Stop(bool)"/>, <c>levelAtOnce: false</c>) leaves
        /// it alone, so the bow she was carrying settles on her lag.</summary>
        public int TrimRestSerial => _trimRestSerial;

        // --- Load (the project lead: "Slower depending on motor hp/upgrades. Hull sits lower, slower to
        // respond to turns / holds momentum"). The ledger is looked up once per hull, misses included.
        private BoatLoadAboard _loadAboard;
        private bool _loadAboardResolved;
        private BoatLoadEffect _load = BoatLoadEffect.Neutral;
        // The inertia factor currently written into the body, and the body's own values before any was
        // written. At 1 the body is untouched — exactly today's — and returning to 1 restores the
        // captured values bit for bit rather than dividing back out.
        private float _appliedInertia = 1f;
        private float _baseBodyMass, _baseLinearDamping, _baseAngularDamping;

        /// <summary>
        /// What her load aboard did to her on the last physics tick (<see cref="BoatLoadMath"/>).
        /// <see cref="BoatLoadEffect.Neutral"/> with nothing aboard, with the policy off, with no ledger
        /// mounted (EditMode rigs), and on a tick that returned before the forces.
        /// </summary>
        public BoatLoadEffect LoadEffect => _load;

        private BoatLoadEffect ResolveLoad()
        {
            if (!_loadAboardResolved)
            {
                BindLoadLedger();
                _loadAboardResolved = true;   // looked up once per hull, misses included
            }
            return _loadAboard != null ? _loadAboard.Resolve() : BoatLoadEffect.Neutral;
        }

        /// <summary>
        /// Find this boat's load ledger and tell it her hull. Called from <see cref="Awake"/>, from every
        /// <see cref="SetHull"/> and, for a ledger mounted later, from the first helm tick — so the
        /// ledger is never left resolving a moored or parked boat for no hull or for the last one.
        /// </summary>
        private void BindLoadLedger()
        {
            _loadAboard = GetComponent<BoatLoadAboard>();
            _loadAboardResolved = _loadAboard != null;
            if (_loadAboard != null) _loadAboard.SetHull(_hull);
        }

        // Below this change in the inertia factor the body is not rewritten (a slow drift, like catch
        // coming aboard a fish at a time, rewrites mass and damping only when it adds up). A tolerance on
        // a write, not a tunable: a 0.1% change in her time constant is not something anyone can feel.
        private const float InertiaWriteEpsilon = 1e-3f;

        /// <summary>
        /// Write the load's inertia into the body: mass × factor, linear and angular damping ÷ factor.
        /// The damping FORCE (mass × damping) is unchanged, so her top speed is left to the speed factor
        /// alone; what changes is her time constant (m / k): she gathers way, loses way and swings into
        /// and out of a turn more slowly. Writes nothing while the factor is unchanged (within
        /// <see cref="InertiaWriteEpsilon"/> while laden), and nothing at all for an empty boat, so a
        /// fixture that set its own damping keeps it. Returning to 1 always writes, exactly.
        /// </summary>
        private void ApplyLoadInertia(float factor)
        {
            if (_rb == null || factor == _appliedInertia) return;
            if (factor != 1f && _appliedInertia != 1f &&
                Mathf.Abs(factor - _appliedInertia) < InertiaWriteEpsilon) return;
            if (_appliedInertia == 1f)
            {
                _baseBodyMass = _rb.mass;
                _baseLinearDamping = _rb.linearDamping;
                _baseAngularDamping = _rb.angularDamping;
            }
            if (factor == 1f)
            {
                _rb.mass = _baseBodyMass;
                _rb.linearDamping = _baseLinearDamping;
                _rb.angularDamping = _baseAngularDamping;
            }
            else
            {
                _rb.mass = _baseBodyMass * factor;
                _rb.linearDamping = _baseLinearDamping / factor;
                _rb.angularDamping = _baseAngularDamping / factor;
            }
            _appliedInertia = factor;
        }

        /// <summary>
        /// Set helm input. Throttle is -1..1: ahead (forward) or astern (reverse, for backing onto the
        /// dock). Called by DevBoatInput now, by the InputService later.
        /// </summary>
        public void SetControl(float throttle, float steer)
        {
            _throttle = Mathf.Clamp(throttle, -1f, 1f);
            _steer = Mathf.Clamp(steer, -1f, 1f);
        }

        /// <summary>
        /// Does this hull's helm carry an autopilot it can steer with? Her Def's
        /// <see cref="BoatHullDef.AutopilotOffered"/>, and a rudder to steer on (an engine helm or a sail
        /// plan; oars have no rudder). Pure + static.
        /// <para>Slice 1: offered means fitted. Once the purchase step exists, fitted becomes offered by
        /// the Def AND bought for this boat in the save, and this read gains that second half.</para>
        /// </summary>
        public static bool AutopilotFitted(BoatHullDef hull)
            => hull != null && hull.AutopilotOffered && (hull.HasSailPlan || UsesEngineHelm(hull.Propulsion));

        /// <summary>
        /// The autopilot switch: hold the heading she is on, or hand the helm back. Called by the helm's
        /// input read (<see cref="DevBoatInput"/>) on the <c>Helm/Autopilot</c> press. Engaging is
        /// refused, silently, under the rules that would hand it straight back (see
        /// <see cref="HeadingHoldAutopilot.HandBackReason"/>); the reason is in
        /// <see cref="AutopilotLastDisengage"/>.
        /// </summary>
        public bool ToggleAutopilot()
        {
            if (Autopilot.Engaged)
            {
                Autopilot.Disengage(AutopilotDisengage.Toggled);
                return false;
            }
            return Autopilot.TryEngage(ReadAutopilotSensors(collided: false), _steer, AutopilotPolicy());
        }

        /// <summary>Hand the helm back from the autopilot (a no-op while it is off). The helm's steer
        /// read calls it on a real steer input; the wheel's drag calls it on a grab.</summary>
        public void DisengageAutopilot(AutopilotDisengage reason) => Autopilot.Disengage(reason);

        /// <summary>The autopilot tuning this hull runs (her wired GameConfig, else the shared one).</summary>
        public HelmAutopilotSettings AutopilotSettings => AutopilotPolicy();

        private HelmAutopilotSettings AutopilotPolicy()
            => _config != null ? _config.HelmAutopilot : GameServices.HelmAutopilot;

        // What the autopilot reads this instant. "Manned" is this component's own enabled flag — the
        // "helm is manned" read the oar/motor/probe layers already rely on (ControlSwitcher disables it
        // when the helm is left). The way is forward speed through the moving water, the rudder's own
        // WAY term (ApplyEngineDrive).
        private AutopilotSensors ReadAutopilotSensors(bool collided)
        {
            Rigidbody2D rb = _rb != null ? _rb : GetComponent<Rigidbody2D>();
            float heading = rb != null ? rb.rotation : transform.eulerAngles.z;
            float yawRate = rb != null ? rb.angularVelocity : 0f;
            Vector2 vel = rb != null ? rb.linearVelocity : Vector2.zero;
            Vector2 current = GameServices.Environment != null
                ? GameServices.Environment.Sample().CurrentVector
                : Vector2.zero;
            float way = Vector2.Dot(vel - current, (Vector2)transform.up);
            return new AutopilotSensors(AutopilotFitted(_hull), isActiveAndEnabled, IsAground, collided,
                                        heading, yawRate, way);
        }

        // One fixed step of the autopilot, run from the manned physics pass BEFORE the drive reads the
        // helm, so the rudder this step answers is the autopilot's. Writes _steer only while it holds.
        private void TickAutopilot(Vector2 fwd, Vector2 vel, EnvironmentSample env)
        {
            bool knock = _knockSinceLastStep;
            _knockSinceLastStep = false;
            if (!Autopilot.Engaged) return;

            float way = Vector2.Dot(vel - env.CurrentVector, fwd);
            var sensors = new AutopilotSensors(AutopilotFitted(_hull), isActiveAndEnabled, IsAground, knock,
                                               _rb.rotation, _rb.angularVelocity, way);
            if (Autopilot.Tick(in sensors, Time.fixedDeltaTime, AutopilotPolicy(), out float helm))
                _steer = Mathf.Clamp(helm, -1f, 1f);
        }

        // A knock ends the hold; a fender touch or a hull resting on a quay does not (the impact floor).
        // Only flagged here; the fixed step reads and clears it.
        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (!Autopilot.Engaged) return;
            if (HeadingHoldAutopilot.IsHazardousImpact(collision.relativeVelocity.magnitude, AutopilotPolicy()))
                _knockSinceLastStep = true;
        }

        /// <summary>
        /// Trim the sheets by hand — 0 eased, 1 hardened. Takes the boat OFF auto-trim: once a player
        /// has pulled a sheet, the boat holds their trim until they change it or hand it back with
        /// <see cref="SetAutoTrim"/>. A sheet is a HELD axis, so this is a set and not an edge.
        /// </summary>
        public void SetSheets(float main, float jib)
        {
            _autoTrim = false;
            _mainSheet = Mathf.Clamp01(main);
            _jibSheet = Mathf.Clamp01(jib);
        }

        /// <summary>Hand the sheets back to (or take them off) the builder pages' AUTO_TRIM law.</summary>
        public void SetAutoTrim(bool on) => _autoTrim = on;

        /// <summary>
        /// Hoist the main (0 stowed .. 1 full) and roll the headsail away (0 set .. 1 furled) — the two
        /// TRANSITIONS. Nothing in the physics reads them yet: the shipped polar is stated at full
        /// hoist, so a reefed boat is currently as fast as a full one. That is a known gap and it is
        /// the honest place to add it when reefing is ruled (the rig has no reef points either).
        /// </summary>
        public void SetSailSet(float hoist, float furl)
        {
            _hoist = Mathf.Clamp01(hoist);
            _furl = Mathf.Clamp01(furl);
        }

        /// <summary>
        /// Effective engine thrust (design-unit force, before the physics-feel scale) for a throttle in
        /// -1..1. Ahead is full power; astern (throttle &lt; 0) is weaker by <paramref name="asternFactor"/>,
        /// like a real propeller — so the result is negative and smaller in magnitude than ahead. Pure +
        /// static so it's unit-testable without the physics step.
        /// </summary>
        public static float EngineThrust(float throttle, float enginePower, float asternFactor)
        {
            throttle = Mathf.Clamp(throttle, -1f, 1f);
            float factor = throttle < 0f ? asternFactor : 1f;
            return throttle * enginePower * factor;
        }

        /// <summary>
        /// THE propulsion branch (data-driven, ADR 0003): which control scheme a hull uses. Engine hulls
        /// (e.g. the Punt) take the outboard helm — <see cref="SetControl"/> (throttle + speed-scaled
        /// rudder, <see cref="ApplyEngineDrive"/>); Oars hulls (the Dory) take per-oar hand-rowing —
        /// <see cref="SetOarInput"/> (<see cref="ApplyOarDrive"/>). One place so the controller and the
        /// input layer (DevBoatInput) never drift apart. Pure + static.
        /// </summary>
        public static bool UsesEngineHelm(PropulsionType propulsion) => propulsion == PropulsionType.Engine;

        /// <summary>
        /// Engine rudder torque (design-unit, before the physics-feel scale) for a helm in -1..1. Authority
        /// scales with WAY — the forward speed through the water — so it is ~0 at rest (you CAN'T pivot dead
        /// in the water; give a burst of throttle to turn) and rises + saturates with speed. Positive helm →
        /// bow right (negative torque), matching the oar-yaw sign. The outboard's "speed-scaled rudder" from
        /// boats-and-navigation.md §2. Pure + static.
        ///
        /// Grounding never touches rudder authority: a boat in the shallows is SLOWED (the grounded-slowdown
        /// drag, <see cref="GroundedSlowdownForce"/>), not steering-crippled — so the helm never "cuts out"
        /// and the player can always steer their way back to deep water (P5, never-punishing). As speed
        /// bleeds off in the shallows the rudder naturally loses bite through the WAY term, which is the
        /// honest, recoverable feel; it is not zeroed by a grounding flag.
        /// </summary>
        public static float RudderTorque(float helm, float rudderAuthority, float wayMetersPerSec)
            => RudderTorque(helm, rudderAuthority, wayMetersPerSec, 2f);

        /// <summary>Sail hulls share their Def's full-way threshold with the irons assist.</summary>
        public static float RudderTorque(float helm, float rudderAuthority, float wayMetersPerSec,
                                        float fullAuthorityWayMs)
            => -Mathf.Clamp(helm, -1f, 1f) * rudderAuthority
               * (fullAuthorityWayMs > 0f ? Mathf.Clamp01(Mathf.Abs(wayMetersPerSec) / fullAuthorityWayMs) : 0f);

        /// <summary>
        /// Set per-oar rowing input (Propulsion = Oars). leftOar/rightOar in -1..1 (forward pull positive,
        /// back-water negative); a DIFFERENCE between the two yaws the boat. brace = oars planted for a
        /// strong braking drag. This is the per-oar control surface a real InputService/gamepad maps to —
        /// keyboard drives it now via DevBoatInput. Ignored by the Engine path (which reads SetControl).
        /// </summary>
        public void SetOarInput(float leftOar, float rightOar, bool brace)
        {
            _leftOar = Mathf.Clamp(leftOar, -1f, 1f);
            _rightOar = Mathf.Clamp(rightOar, -1f, 1f);
            _brace = brace;
        }

        /// <summary>
        /// Net forward oar thrust (design-unit force, before the physics-feel scale) from both oars.
        /// Both oars = 2× a single oar; astern (negative inputs) yields negative thrust. Pure + static.
        /// </summary>
        public static float OarThrust(float leftOar, float rightOar, float oarPower)
            => (leftOar + rightOar) * oarPower;

        /// <summary>
        /// Net yaw torque from the oar differential — the moment of the two offset oar forces about the
        /// hull centre. A one-sided forward stroke swings the bow to the OTHER side: left oar forward →
        /// negative torque → clockwise → bow yaws right (starboard), matching the engine steer-sign
        /// convention (positive steer → bow right → negative torque). Both oars equal → zero. Pure + static.
        /// </summary>
        public static float OarYawTorque(float leftOar, float rightOar, float oarPower, float lateralOffset)
            => -(leftOar - rightOar) * oarPower * lateralOffset;

        /// <summary>
        /// Extra drag force (design-unit, before the feel scale) when the oars are braced in the water —
        /// a strong brake opposing motion THROUGH THE WATER. Zero when braceDrag is 0. Pure + static.
        /// </summary>
        public static Vector2 BraceDragForce(Vector2 throughWater, float braceDrag)
            => -throughWater * braceDrag;

        /// <summary>
        /// The non-punishing <b>shallows-hold</b> force (design-unit, before the feel scale): when the boat
        /// is heading into water too shallow to float it (the boat-cross gate, <see cref="BoatCrossing"/>),
        /// a drag opposes ONLY the component of velocity pushing further into the shallows, easing the hull
        /// to a stop at the channel edge. It never opposes motion BACK toward deep water (so you can always
        /// retreat), and it does no damage — too-shallow water just can't be entered (P5 forgiving). Returns
        /// zero unless heading into the shallows. Pure + static so it's EditMode-testable.
        /// </summary>
        /// <param name="velocity">The hull's current velocity (m/s).</param>
        /// <param name="aheadShallow">True when the water just ahead of the bow is too shallow to float the hull.</param>
        /// <param name="towardShallow">Unit (or any) vector pointing from the hull toward the shallow water ahead.</param>
        /// <param name="holdDrag">Drag strength against the into-shallows velocity component.</param>
        public static Vector2 ShallowsHoldForce(Vector2 velocity, bool aheadShallow, Vector2 towardShallow, float holdDrag)
        {
            if (!aheadShallow || holdDrag <= 0f) return Vector2.zero;
            Vector2 dir = towardShallow.sqrMagnitude > 1e-6f ? towardShallow.normalized : Vector2.zero;
            if (dir == Vector2.zero) return Vector2.zero;
            float into = Vector2.Dot(velocity, dir);   // speed component heading into the shallows
            if (into <= 0f) return Vector2.zero;        // moving away / parallel → don't impede retreat
            return -dir * (into * holdDrag);
        }

        /// <summary>
        /// The <b>grounded-slowdown</b> force (design-unit, before the feel scale): when the hull is
        /// aground/touching bottom, a drag opposes its motion THROUGH THE WATER so the boat feels heavy and
        /// sluggish in the shallows — the desired "teeth". Crucially this is the <i>only</i> thing grounding
        /// does to handling: it <b>SLOWS</b> the boat, it never zeroes thrust or rudder authority. The player
        /// keeps full throttle/oar/helm response and can always work back to deep water (P5, never-punishing
        /// — the helm never cuts out). Symmetric in direction (unlike <see cref="ShallowsHoldForce"/>, which
        /// is one-way): it resists motion either way, just adding friction, so retreating is sluggish but
        /// always possible. Returns zero when not aground or when drag is non-positive. Pure + static so it's
        /// EditMode-testable without the physics step.
        /// </summary>
        /// <param name="throughWater">The hull's velocity relative to the ambient water (m/s).</param>
        /// <param name="aground">True when the keel is on/below the bottom (draught exceeds water depth).</param>
        /// <param name="slowdownDrag">Drag strength against the through-water velocity while aground.</param>
        public static Vector2 GroundedSlowdownForce(Vector2 throughWater, bool aground, float slowdownDrag)
        {
            if (!aground || slowdownDrag <= 0f) return Vector2.zero;
            return -throughWater * slowdownDrag;
        }

        /// <summary>
        /// Bring the boat to rest where it sits — zero its linear and angular velocity and clear any held
        /// control input. Called on disembark so a boat LEFT NEAR SHORE <b>parks where it's left</b> and
        /// doesn't coast on after the helm is dropped (the disembark-anywhere safety: an un-crewed boat is
        /// safe-moored, never strands itself). This is NOT the wind/tide mooring-drift mechanic (a separate
        /// follow-up); it is the deliberate "boat stays put" guarantee. Null-safe before <see cref="Awake"/>.
        /// Her drawn trim goes level AT ONCE with her way (a teleport arrives level).
        /// </summary>
        public void Stop() => Stop(levelAtOnce: true);

        // ==== turned home in the fog (IHullTurnedHome) ======================================================

        /// <inheritdoc/>
        public bool LyingToAnchor => TryGetComponent(out BoatAnchor anchor) && anchor.IsHolding;

        /// <inheritdoc/>
        public float OffWindDegrees => _hull != null && _hull.HasSailPlan ? _hull.NoGoTrueWindDeg : 0f;

        /// <inheritdoc/>
        public void TakenInHand() => Autopilot.Disengage(AutopilotDisengage.LeftHelm);

        /// <inheritdoc/>
        public void HandedBack()
        {
            if (_throttle < 0f) _throttle = 0f;
        }

        /// <summary>
        /// <see cref="Stop()"/>, saying how her drawn trim goes level. The physics is the same either way:
        /// the way, the drive and the held controls go at once, and she asks for level.
        /// </summary>
        /// <param name="levelAtOnce">True for a stop that moves her or starts her fresh (a teleport, a
        /// region arrival, a mooring, stepping ashore): the drawer puts her level at once. False when the
        /// helm is let go under way (<c>ControlSwitcher.LeaveHelm</c>): the bow she was carrying settles
        /// on her own lag instead of snapping level in one frame.</param>
        public void Stop(bool levelAtOnce)
        {
            // A stop (teleport, mooring, arrival, the helm let go) ends any autopilot hold with the way.
            Autopilot.Disengage(AutopilotDisengage.LeftHelm);
            _throttle = 0f; _steer = 0f;
            _leftOar = 0f; _rightOar = 0f; _brace = false;
            // Resolve the body lazily so Stop() works even before Awake has run (EditMode / on-arrival
            // before the first physics tick) — Awake may not have cached _rb yet.
            var rb = _rb != null ? _rb : GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
            }
            // …and she asks for level: the trim her way asked for goes with the way. At once for a
            // teleport, so she arrives level instead of nodding at the speed she left at; eased when
            // the helm is let go, where she has not moved.
            _trimTargetDegrees = 0f;
            if (levelAtOnce) _trimRestSerial++;
        }

        /// <summary>
        /// Swap the active hull (the player buys up the ladder — VS-16, driven by OwnedFleet; or the dev
        /// boat picker cycles hulls at the helm). Re-derives the rigidbody mass from the new displacement so
        /// feel tracks the bigger boat — WITHOUT it a swap is cosmetic, and a 1200 kg console would still
        /// shove around like a 400 kg dory. A small public setter so the swapper doesn't reach into the
        /// private serialized field.
        ///
        /// <para>Resolves the body LAZILY, exactly as <see cref="Stop(bool)"/> does and for the same reason:
        /// <see cref="Awake"/> may not have cached <c>_rb</c> yet (EditMode, or a swap wired up before the
        /// first tick). Going through the cache alone would silently drop the mass write in those cases —
        /// no throw, no warning, just a boat that weighs whatever the last one did.</para>
        /// </summary>
        public void SetHull(BoatHullDef hull)
        {
            // A different hull is a different helm: the old one's autopilot does not carry over.
            if (!ReferenceEquals(hull, _hull)) Autopilot.Disengage(AutopilotDisengage.HullChanged);
            _hull = hull;
            // A new hull (a swap, a load) starts level: her trim is recomputed from her own data on the
            // next physics tick, never carried over from the last hull's.
            _trimTargetDegrees = 0f;
            _trimRestSerial++;
            // A (re)built rig looks for its mooring and anchor again on the next sea-yaw pass.
            _seaYawPartsResolved = false;
            // …and for its load ledger, which re-reads the new hull. The old hull's load inertia comes out
            // of the body first, so the mass written below is the new hull's own; the next tick lays the
            // load back on over it.
            ApplyLoadInertia(1f);
            _load = BoatLoadEffect.Neutral;
            _hasGroundingReading = false;
            BindLoadLedger();
            if (_hull == null) return;
            var rb = _rb != null ? _rb : GetComponent<Rigidbody2D>();
            if (rb != null) rb.mass = BodyMassFor(_hull.MassKg);
            // Buying up the ladder changes how big she is, and the swimmer's reach to her rail is
            // measured off that — a 12.9 m cape left wearing a 4.5 m dory's outline would refuse a
            // swimmer holding on to her own quarter.
            InstallHullPresence();
            // …and her cabin is the new hull's too (owner, 2026-09-17). The installer built once at Start,
            // so a cape islander swapped onto a dory root kept the dory's answer — no door, no room, no
            // cutaway — for the whole session.
            RebuildCabin();
        }

        /// <summary>
        /// Build this hull's cabin again through the <see cref="BoatInteriorInstaller"/> mounted in
        /// <see cref="Awake"/>. Play mode only, like the mount itself; free when the hull's picture did
        /// not change (see <see cref="BoatInteriorInstaller.Rebuild"/>).
        /// </summary>
        private void RebuildCabin()
        {
            if (!Application.isPlaying) return;
            var installer = GetComponent<BoatInteriorInstaller>();
            if (installer != null) installer.Rebuild();
        }

        /// <summary>
        /// Put (or re-size) this hull's <see cref="HullPresence"/> — the registration that lets a swimmer
        /// get alongside her. Play mode only, and silently nothing on a hull with no def yet: she is
        /// registered by <see cref="SetHull"/> the moment she has one.
        /// </summary>
        private void InstallHullPresence()
        {
            if (!Application.isPlaying || _hull == null) return;
            HullPresence.Install(gameObject, _hull);
        }

        /// <summary>
        /// Set the fallback depth below chart datum, in metres, for scenes without terrain.
        /// ArrivalOpening's runtime channel-bed setting remains effective in those scenes.
        /// Authored terrain takes precedence whenever it is available; this is not a terrain override.
        /// </summary>
        public void SetLocalSeabedDepth(float metres) => _localSeabedDepth = metres;

        private void FixedUpdate() => StepPhysics();

        // The helm is left (this component is disabled while she drifts unmanned): the trim her drive
        // asked for goes with the hand on the throttle, so the drawer eases her back to level even
        // where no drift tick runs. TickUnmannedDrift republishes it from her next drift tick.
        // Leaving the helm hands the autopilot's helm back too: it is a helmsman's tool, not a drift mode.
        private void OnDisable()
        {
            _trimTargetDegrees = 0f;
            // The load's inertia rides the helm's force pass: with the helm left, the body goes back to
            // its own values so the mooring that may now own her drifts the hull it was tuned on. The
            // unmanned drift tick lays it back on. (The drawn sink is the ledger's and stays.)
            ApplyLoadInertia(1f);
            Autopilot.Disengage(AutopilotDisengage.LeftHelm);
        }

        /// <summary>
        /// One physics tick of the sea working an <b>unmanned</b> hull — the "leave the helm to haul /
        /// fish" drift (boats-and-navigation.md §3 beat 3; Rod Fishing v2 §4.1): while the player walks
        /// the deck the helm is unattended, this component stays DISABLED (<c>enabled</c> is the
        /// "helm is manned" read the oar/motor/probe layers rely on — that contract is untouched), and
        /// the mode owner (the Player lane's <c>ControlSwitcher</c>) calls this from its own FixedUpdate
        /// instead. It runs the exact same force pass the manned helm runs — hull drag against the
        /// current (she SETS with the tide), wind shove, the seakeeping push + yaw (the weathervane the
        /// deck angler fights against), grounding/shallows — just with the controls at rest
        /// (<see cref="Stop(bool)"/> zeroed them when the helm was left). Oar/motor propulsion is zero;
        /// sail propulsion remains live, with the hull's optional windward round-up opposing its pay-off.
        /// One force model, never a parallel drift copy. No-op while enabled (FixedUpdate already runs
        /// the pass — never double-integrate) and before a hull is wired.
        /// </summary>
        public void TickUnmannedDrift()
        {
            if (enabled) return;   // manned — the normal FixedUpdate owns the pass this tick
            StepPhysicsForHelm(unmanned: true);
        }

        private void StepPhysics() => StepPhysicsForHelm(unmanned: false);

        private void StepPhysicsForHelm(bool unmanned)
        {
            // The surf under her is re-solved from scratch every tick (rule 5 — nothing accumulates), so
            // clear it FIRST: a tick that never reaches the seakeeping pass (no hull, no body, the policy
            // switched off) must not leave last tick's bore lifting a boat that is no longer in it.
            _surfUnderHull = SurfState.Calm;
            // The trim target likewise: a tick that returns before the forces asks for level, never
            // for last tick's bow. The accumulators start empty and fill as each force is applied.
            _trimTargetDegrees = 0f;
            _trimDrive = 0f; _trimResist = 0f;
            LastSeaYawHelmShare = 0f;
            // The sea is derived at most once per tick (SimTrains): every reader this tick shares it.
            _simTrainsThisTick = false;
            if (_hull == null) return;
            // Resolve the body lazily (the Stop()/SetHull precedent): the unmanned drift tick can run
            // through the disabled component in rigs where Awake hasn't cached it yet.
            if (_rb == null && (_rb = GetComponent<Rigidbody2D>()) == null) return;

            // --- Load: what is aboard this tick, and what it does to her (rule 5: derived, never saved).
            // The inertia goes into the body here; the speed and helm factors are read by the drive below.
            // Nothing aboard = every factor exactly 1 and the body untouched. ---
            _load = ResolveLoad();
            ApplyLoadInertia(_load.InertiaFactor);

            EnvironmentSample env = GameServices.Environment != null
                ? GameServices.Environment.Sample()
                : default;

            // The same water frame as hull drag, for every propulsion and the unmanned deck tick.
            // Do not wake a sleeping body in still water. No ForceFeelScale: this compensates the
            // body's damping in native force units, not a design-unit force.
            Vector2 dampingCurrent = BodyDampingCurrentForce(env.CurrentVector, _rb.mass, _rb.linearDamping);
            if (dampingCurrent.sqrMagnitude > 0f) _rb.AddForce(dampingCurrent, ForceMode2D.Force);

            // --- Grounding: current terrain depth through Core, flat-bed fallback in unwired scenes. ---
            // NOTE: grounding is NON-killing. It SLOWS the boat (the grounded-slowdown drag below) so the
            // shallows feel heavy and sluggish — the "teeth" — but it NEVER zeroes thrust or cuts the rudder.
            // The helm/throttle/oars stay responsive so the player can work back into deep water.
            double now = GameServices.Clock != null ? GameServices.Clock.TotalSeconds : 0.0;
            float waterDepth = BoatCrossing.GroundingDepthAt(GameServices.TidalTerrain,
                GameServices.Environment, now, _rb.position, _localSeabedDepth, env.TideHeight);
            bool agroundNow = waterDepth < _hull.DraughtMeters;
            if (agroundNow && !IsAground)
                EventBus.Publish(new BoatGrounded(this, Mathf.Clamp01(_hull.DraughtMeters - waterDepth)));
            IsAground = agroundNow;
            _hasGroundingReading = true;

            Vector2 fwd = transform.up;            // bow direction (top-down view)
            Vector2 vel = _rb.linearVelocity;

            // --- Autopilot (heading hold): sets the helm before the drive reads it. The unmanned drift
            // tick means nobody is at the wheel, which hands the helm back. ---
            if (unmanned) Autopilot.Disengage(AutopilotDisengage.LeftHelm);
            else TickAutopilot(fwd, vel, env);

            // --- Propulsion (data-driven, ADR 0003): oars (Dory), an engine helm (Punt), or SAIL. ---
            // Always driven — drive authority is NOT gated on grounding (the helm never cuts out).
            //
            // ⚠️ Sail is tested FIRST, and on HasSailPlan rather than on Propulsion alone: a hull
            // declared Sail with no polar is not sailable, and falling through to her auxiliary is a
            // better answer than sitting still with no explanation.
            if (_hull.HasSailPlan)
                ApplySailDrive(fwd, vel, env, unmanned);
            else if (UsesEngineHelm(_hull.Propulsion))
                ApplyEngineDrive(fwd, vel, env);
            else if (!_hull.Propulsion.IsTowed())
                ApplyOarDrive(fwd, vel, env);

            // --- Hull drag RELATIVE TO THE WATER (tidal current is the ambient water velocity) ---
            Vector2 throughWater = vel - env.CurrentVector;
            Vector2 along = fwd * Vector2.Dot(throughWater, fwd);
            Vector2 sideways = throughWater - along;
            Vector2 drag = -(along * (_hull.ForwardDrag * ForceFeelScale) + sideways * (_hull.LateralDrag * ForceFeelScale));
            _rb.AddForce(drag, ForceMode2D.Force);
            _trimResist += Vector2.Dot(drag, fwd);

            // --- Grounded slowdown (P5 teeth, NOT a kill): aground → an extra through-water drag makes the
            // hull heavy and sluggish in the shallows, but input authority is untouched. Forgiving by design. ---
            Vector2 groundedSlow = GroundedSlowdownForce(throughWater, IsAground, _groundedSlowdownDrag);
            if (groundedSlow != Vector2.zero)
            {
                _rb.AddForce(groundedSlow * ForceFeelScale, ForceMode2D.Force);
                _trimResist += Vector2.Dot(groundedSlow * ForceFeelScale, fwd);
            }

            // --- Wind shove (Pillar 1: the dory gets pushed around) ---
            _rb.AddForce(env.WindVector * (_hull.WindExposure * ForceFeelScale), ForceMode2D.Force);

            // --- Seakeeping: THE SEA PUSHES THE BOAT (ADR 0018 B3, P1/P5). On top of everything above,
            // never replacing it. Head sea slows headway + a pitching shove; a beam sea shoves sideways +
            // yaws (demands the helm); a following sea surges + can slew. Scaled by SeaState01 (TIME) ×
            // exposure (PLACE) × the per-hull response, so calm sheltered water is UNCHANGED by
            // construction — and the whole thing is off when the policy switch is off. Gentle-to-medium
            // for M1: it makes rough/exposed water a real challenge, it does NOT capsize/swamp (M2). ---
            ApplySeakeeping(fwd, env);

            // --- Sea yaw: THE WIND AND THE SEA TURN HER HEAD (P1). The wind shove above acts at her
            // centre of mass and the seakeeping slew reads the sea at her middle, so neither has a lever;
            // this is the turn her windage and her bow-to-stern sea give her. A share of her own helm,
            // capped below it, so the rudder wins with way on. Zero in calm, in shelter, and tied up. ---
            ApplySeaYaw(fwd, env, unmanned);

            // --- Boat-cross gate (St Peters, P1/P5): can't pass water too shallow to float the hull. ---
            // The inverse of the on-foot walkability gate, over the SAME authored terrain + tide. Forgiving:
            // it eases the hull to a stop at the shallows — no grounding, no damage (that's a later wave).
            // Self-disables in open water (no TidalTerrain wired).
            if (_tideGatedCrossing)
            {
                // Probe just ahead of the bow; one boat-length is a sensible, draught-independent look-ahead.
                Vector2 ahead = _rb.position + fwd * Mathf.Max(0.5f, _hull.LengthMeters * 0.5f);
                bool aheadShallow = !BoatCrossing.CanFloatNow(ahead, _hull.DraughtMeters);
                Vector2 hold = ShallowsHoldForce(vel, aheadShallow, ahead - _rb.position, _shallowsHoldDrag);
                if (hold != Vector2.zero)
                {
                    _rb.AddForce(hold * ForceFeelScale, ForceMode2D.Force);
                    _trimResist += Vector2.Dot(hold * ForceFeelScale, fwd);
                }
            }

            // --- Trim (owner 2026-09-21): the bow angle her speed and her own drive ask for, published for
            // the one drawer of her attitude (MeshHullDriver). It READS the forces above and applies
            // nothing, so her physics is identical with trim on or off. The wind and the seakeeping
            // shove are deliberately not in it — see PublishTrimTarget. ---
            PublishTrimTarget(fwd, vel, env);
        }

        /// <summary>
        /// Resolve this tick's trim target (<see cref="TrimTargetDegrees"/>) from the forces the step
        /// just applied. The design is <c>boats-and-navigation.md</c> §2.7.3; the pure law is
        /// <see cref="HullTrimMath"/>.
        ///
        /// <para><b>The signals.</b> Her speed is the along-keel component of her velocity THROUGH THE
        /// WATER (less the current), so a tide under her does not trim her. Her acceleration is the
        /// along-keel sum of her DRIVE (engine, oars or sail thrust as applied) and her own RESISTANCE
        /// (hull drag, brace, the grounded and shallows holds, as applied) over her body mass, less the
        /// body's own damping — computed, not differenced from velocity, so nothing that is not drive
        /// or braking reaches the bow: the wind shove and the seakeeping push, yaw and damping (the
        /// sea's forces) are left out on purpose. The wave pitch stays the rock channel's.</para>
        ///
        /// <para><b>Known small biases, recorded rather than hidden.</b> A force from outside this sum —
        /// the wind, the sea, the anchor's or the mooring's line, a quay she is pressed against — that
        /// holds her away from the speed her own drive and drag balance at reads as the difference: a
        /// headwind holding her below her throttle's speed is a slight steady push (bow up), a line
        /// towing her or holding her against a stream reads her own drag as a slight check (bow down,
        /// faded by her low Froude number), and a hull pressed on a quay with the throttle open sits
        /// squatted as if gathering way. In a turn, her keel swinging across her way reads as a small
        /// push: the along-keel share of the turn is her yaw rate times her sideways slip.</para>
        /// </summary>
        private void PublishTrimTarget(Vector2 fwd, Vector2 vel, EnvironmentSample env)
        {
            HullTrimSettings policy = _config != null ? _config.HullTrim : GameServices.HullTrim;
            HullTrimProfile profile = HullTrimMath.Resolve(_hull, policy);
            _trimResponseSeconds = profile.ResponseSeconds;
            if (profile.IsNeutral) return;   // level — the target was cleared at the top of the step

            float waterSpeed = Vector2.Dot(vel - env.CurrentVector, fwd);
            float acceleration = HullTrimMath.DriveAcceleration(_trimDrive + _trimResist, _rb.mass,
                                                                _rb.linearDamping, waterSpeed);
            float resistance = SailDrive.LinearResistance(_hull.ForwardDrag, _rb.mass, _rb.linearDamping,
                                                          ForceFeelScale) * ForceFeelScale;
            float heldSpeed = HullTrimMath.HeldSpeed(_trimDrive, resistance);
            _trimTargetDegrees = HullTrimMath.TargetDegrees(profile, waterSpeed, heldSpeed, acceleration);
        }

        /// <summary>
        /// Engine helm (the outboard model, boats-and-navigation.md §2): throttle thrust along the hull
        /// (ahead full, astern weaker) + a rudder whose authority scales with WAY — the forward speed
        /// through the water. At rest there's ~no authority, so an outboard CANNOT pivot dead in the water
        /// (you give a burst of throttle to turn in tight quarters); it bites as you make speed. This is
        /// the Engine branch (the Punt); the Oars branch (the Dory) keeps per-oar rowing.
        ///
        /// Throttle + rudder are applied REGARDLESS of grounding — the helm never cuts out. Aground the
        /// boat is merely SLOWED by the grounded-slowdown drag (FixedUpdate); the player keeps full throttle
        /// and steering to work back to deep water (P5, never-punishing).
        ///
        /// A dry tank does not cut the helm out either: the push falls off to a crawl (see
        /// <see cref="DryTankCrawl"/>) and the rudder goes on answering to the way she still has.
        /// </summary>
        private void ApplyEngineDrive(Vector2 fwd, Vector2 vel, EnvironmentSample env)
        {
            // --- Engine thrust along the hull. Ahead full, astern weaker. Always live (never killed by ground). ---
            // The load's speed factor scales the push (power to weight); exactly 1 with nothing aboard.
            float thrust = EngineThrust(_throttle, _hull.EnginePower, _asternThrustFactor) * ForceFeelScale
                           * _load.SpeedFactor * StepFuelledPowerShare();
            _rb.AddForce(fwd * thrust, ForceMode2D.Force);
            _trimDrive += thrust;

            // --- Rudder: authority scales with WAY (forward speed through the water, §2) — nil at rest. ---
            float way = Vector2.Dot(vel - env.CurrentVector, fwd);   // forward way through the moving water
            _rb.AddTorque(RudderTorque(_steer, _hull.RudderAuthority, way) * RudderFeelScale * _load.TurnFactor);
        }

        /// <summary>
        /// The share of her engine's push she has this tick: 1 with fuel or with no tank at all, easing
        /// down to the dry crawl's share as the tank runs out and back up when fuel goes in. Derived
        /// from the tank and never saved, so a save made dry loads dry.
        /// </summary>
        private float StepFuelledPowerShare()
        {
            if (_fuelTank == null) TryGetComponent(out _fuelTank);
            bool dry = _fuelTank != null && _fuelTank.State == BoatFuelState.Dry;
            if (!dry && _dryTank01 <= 0f) return 1f;

            FuelSettings fuel = GameServices.Fuel;
            _dryTank01 = DryTankCrawl.Ease(_dryTank01, dry, Time.fixedDeltaTime, fuel.DryTankEaseSeconds);
            // Against her speed as loaded: the load's factor is already in the push, so a full hold must
            // not be charged a second time on the way home.
            float topSpeed = _load.SpeedFactor * FuelSpeedMeter.StillWaterTopSpeedMps(
                _hull.EnginePower, _hull.ForwardDrag, _hull.MassKg);
            return Mathf.Lerp(1f, DryTankCrawl.PowerShare(fuel.DryTankCrawlKnots, topSpeed), _dryTank01);
        }

        /// <summary>
        /// ⭐ <b>SAIL (P1: the first hull whose speed IS the wind).</b> No throttle: the wind and the
        /// angle she is sailing decide her speed, off her own polar, and the rudder is the only thing
        /// the helm holds.
        ///
        /// <para><b>Why there is no ramp.</b> <see cref="SailDrive.ThrustFor"/> asks for the force that
        /// balances her resistance AT the polar's target and lets the hull arrive on its own time
        /// constant (τ = m/k) — which is what a boat gathering way feels like, and what stops this
        /// becoming a second lag in series with a lag the hull already has.</para>
        ///
        /// <para><b>⚠️ Her resistance is TWO terms.</b> The hull drag applied below
        /// (<c>ForwardDrag × ForceFeelScale × v</c>) and the body's own <c>linearDamping</c> against a
        /// mass of <c>MassKg/100</c>. Only the first is a hull field, so the second is the one that gets
        /// forgotten — and on a hull as heavy as a sloop it is several times the larger of the two.
        /// Balancing the hull drag alone would sail the 30 at 17 % of her polar.</para>
        ///
        /// <para><b>⚠️ NO LEEWAY, deliberately and recorded.</b> The art rig has no crab angle — the
        /// heading IS the facing (<c>_excluded.leeway_current</c> in the sailing sidecar) — so a real
        /// close-hauled hull's slip to leeward is not modelled and this thrust runs straight along the
        /// bow. The hull's own LateralDrag still resists a beam sea and the tide still sets her; what
        /// is missing is the few degrees of sideslip sailing itself produces. Adding it needs art
        /// before it needs physics.</para>
        ///
        /// <para><b>⚠️ Astern does not exist.</b> A sail cannot push a boat backwards, so there is no
        /// negative branch here and none is wanted; a sloop backing out of a berth is her AUXILIARY,
        /// which is the engine seam, untouched.</para>
        /// </summary>
        private void ApplySailDrive(Vector2 fwd, Vector2 vel, EnvironmentSample env, bool unmanned)
        {
            // The wind she is actually in — true for the physics, apparent for the picture. One wind:
            // this reads the sim's WindVector and Core's own apparent maths, and adds neither.
            SailWind wind = SailDrive.ResolveWind(env.WindVector, fwd, vel);
            LastSailWind = wind;
            LastSailStepTime = Time.fixedTime;

            float targetKn = SailDrive.TargetSpeedKn(_hull.SailPolar, wind.TrueAngleDeg, wind.TrueKn,
                                                     _hull.NoGoTrueWindDeg);
            LastSailTargetKn = targetKn;

            // ⚠️ EVERYTHING that resists her, not just ForwardDrag: this body also carries
            // linearDamping (set in Awake), acting on a mass of MassKg/100, and for a hull as heavy as
            // a sloop that term is SEVERAL TIMES the hull drag. Read both off the LIVE body so the
            // drive follows the mass rule and the damping constant rather than transcribing them.
            float resistance = SailDrive.LinearResistance(_hull.ForwardDrag, _rb.mass, _rb.linearDamping,
                                                          ForceFeelScale);
            // A laden hull makes less of the same wind: the load's (gentler, sail) speed factor.
            float thrust = SailDrive.ThrustFor(SailDrive.ToMetresPerSecond(targetKn), resistance)
                           * _load.SpeedFactor;
            if (thrust > 0f)
            {
                _rb.AddForce(fwd * (thrust * ForceFeelScale), ForceMode2D.Force);
                _trimDrive += thrust * ForceFeelScale;
            }

            // The sheets a player who never touches one is sailing at. Held state, so a player who DOES
            // touch one keeps their trim until they change it (the sidecar's AUTO_TRIM is the default,
            // not a law that overrides them).
            if (_autoTrim) SailDrive.AutoTrim(wind.ApparentAngleDeg, out _mainSheet, out _jibSheet);

            // --- Rudder: the same law as the engine helm, and for the same reason — a boat with no way
            // on cannot steer, under sail every bit as much as under power. In irons she loses steerage
            // exactly as she should, because the polar has taken her way off. ---
            float way = Vector2.Dot(vel - env.CurrentVector, fwd);
            float rudder = RudderTorque(_steer, _hull.RudderAuthority, way, _hull.RudderFullAuthorityWayMs)
                           * _load.TurnFactor;
            float payOff = SailDrive.IronsPayOffTorque(DrawnInIrons, wind.TrueAngleDeg, _steer, way,
                _hull.IronsPayOffTorque, _hull.RudderFullAuthorityWayMs, wind.TrueKn, _hull.SailYawReferenceWindKn);
            float roundUp = SailDrive.UnmannedRoundUpTorque(unmanned, wind.TrueAngleDeg, targetKn,
                _hull.UnmannedRoundUpTorque, _hull.NoGoTrueWindDeg, _hull.RoundUpReferenceDriveKn,
                wind.TrueKn, _hull.SailYawReferenceWindKn);
            _rb.AddTorque((rudder + payOff + roundUp) * RudderFeelScale);
        }

        /// <summary>
        /// Differential hand-rowing. Each oar's forward pull acts at a lateral offset, so a one-sided
        /// stroke gives forward thrust AND a yaw torque about the hull centre (left oar → bow swings
        /// right); both oars equal → straight, no fighting. Space braces the oars for a strong braking
        /// drag. A forgiving feel prototype — tune via the hull's oar stats.
        ///
        /// Oar drive is applied REGARDLESS of grounding — the oars never stop answering. Aground the dory is
        /// just SLOWED by the grounded-slowdown drag (FixedUpdate), so you can always row off a soft bottom
        /// (P5, never-punishing; the dory's shallow draught + oars are exactly the "work your way out" tool).
        /// </summary>
        private void ApplyOarDrive(Vector2 fwd, Vector2 vel, EnvironmentSample env)
        {
            // The stroke clock runs on the physics step, so the push below and the oars drawn over the
            // hull read one phase: she surges while the blades are in the water and eases through the
            // release, the recovery and any rest. An idle oar's phase holds; its state is 0, so it pushes
            // nothing whatever its phase, and the coast-down is exactly as before.
            EnsureRowingStyle();
            _strokeClock.Step(_leftOar, _rightOar, Time.fixedDeltaTime, StrokeTempo, _style.TempoScale);
            OarDriveMultipliers(in _style, in _strokeClock, out float portDrive, out float starDrive);

            // Oar thrust + yaw always live — never killed by grounding (the player can always pull the oars).
            {
                float left = _leftOar * portDrive, right = _rightOar * starDrive;
                // The load's speed and helm factors; exactly 1 with nothing aboard.
                float thrust = OarThrust(left, right, _hull.OarPower) * ForceFeelScale * _load.SpeedFactor;
                float yaw    = OarYawTorque(left, right, _hull.OarPower, _hull.OarLateralOffset) * ForceFeelScale
                               * _load.TurnFactor;
                _rb.AddForce(fwd * thrust, ForceMode2D.Force);
                _rb.AddTorque(yaw);
                _trimDrive += thrust;
            }

            // Brace: oars planted = a strong extra drag relative to the water (brake/stop). Forgiving.
            if (_brace)
            {
                Vector2 throughWater = vel - env.CurrentVector;
                Vector2 brace = BraceDragForce(throughWater, _hull.OarBraceDrag) * ForceFeelScale;
                _rb.AddForce(brace, ForceMode2D.Force);
                _trimResist += Vector2.Dot(brace, fwd);
            }
        }

        /// <summary>
        /// The per-hull seakeeping response for a hull (how much the sea moves + slews it, and how it
        /// self-damps) — the small value <see cref="SeakeepingForcesMath.Resolve"/> takes. Pulled from the
        /// hull's seakeeping data (rule 2 — a dory corks about, a heavy hull shrugs). Null hull → inert.
        /// </summary>
        public static SeakeepingResponse ResponseFor(BoatHullDef hull)
            => hull == null
                ? SeakeepingResponse.Inert
                : SeakeepingForcesMath.ResponseFrom(hull.SeakeepingMassFactor, hull.SeakeepingLiveliness, hull.SeakeepingDamping);

        /// <summary>
        /// The broken water under the hull this tick (ADR 0040) — solved from the SAME trains the swell
        /// force just sampled, so the surf that shoves her and the sea she is riding are one sea.
        ///
        /// <para>The contour is inverted here rather than in <c>BreakerMath.SurfAt</c> because it is a
        /// per-tick constant, not a per-position one: one solve serves the hull's whole tick, and the
        /// march inside <c>SurfAt</c> reads it. No seabed map (open water) means nothing to break on, and
        /// the state comes back <see cref="SurfState.Calm"/>.</para>
        /// </summary>
        private static SurfState SurfUnderTheHull(Vector2 pos, double now, in WaveTrains trains,
                                                  float gravity, float freqScale, bool published)
        {
            ITidalTerrain terrain = GameServices.TidalTerrain;
            if (terrain == null) return SurfState.Calm;

            IEnvironmentService environment = GameServices.Environment;
            if (environment == null) return SurfState.Calm;

            WaveFetchSettings fetch = GameServices.WaveFetch;
            BreakerSettings breakers = GameServices.Breakers;
            WaveTrain dominant = trains.Dominant;

            BreakerContour contour = BreakerMath.ContourFor(
                in dominant, GameServices.SwellClimate != null && trains.DominantIndex >= SwellMath.FirstSlot
                    ? 0f : WaveFetch.TrainEnvelope01(0f, dominant.Wavelength, in fetch), in breakers);
            if (!contour.Breaks) return SurfState.Calm;

            float waterLevel = environment.WaterLevelAt(now);
            WaveFetchSample envelope = GameServices.FetchAt(pos);
            // THE BORE-AWARE READ (ADR 0040 revision 3). The overload that takes the FIELD adds the surf's
            // clock: the published phase at the break line, read forward at minus the march's own travel
            // time, and from it the pulse, the birth energy and the run-up. The overload without it — the
            // one this used to call — reports Bore01 = 1 at every phase, i.e. the steady boil, which is
            // exactly the surf this feature exists to stop being.
            //
            // freqScale is the DRAWN scale (the DisplacedSea seam's, 1 while the displaced sea is off).
            // The bore's phase is a read at a POSITION on the wave, so a hull consulting the field at
            // scale 1 while the surface draws it at 2.8 would be shoved by a crest that is not the one on
            // her — the _OceanSwellScale incident that already cost the ride and the watertight clamp.
            //
            // Published trains already carry travel in PhaseOffset, just as in the swell read.
            // Raw fallback trains still need the clock. Tide above always needs world time.
            return BreakerMath.SurfAt(pos, waterLevel, terrain, in contour, envelope,
                                      in trains, gravity, in breakers, freqScale, published ? 0.0 : now);
        }

        /// <summary>
        /// Assemble and apply the sea's force + yaw on the hull this tick (ADR 0018 B3). Samples the shared
        /// deterministic wave field under the hull via the PURE SIM PATH — <see cref="WaveMath.TrainsFrom"/>
        /// + <see cref="WaveMath.Sample"/> at the clock's game-time, NOT the presentation animator (the ADR
        /// addendum boundary: gameplay-consequential reads stay on the pure, gameTime-deterministic path).
        /// Exposure (PLACE) comes from the water depth under the hull (the same boat-cross signal — seabed +
        /// tide); open water reads fully exposed. The result rides on top of the existing forces at the
        /// shared feel-scale, and a light hull-specific damping settles the wave-driven motion between
        /// crests. A disabled policy / glass / full shelter / null hull all short-circuit to no force, so
        /// today's handling is preserved exactly.
        ///
        /// <para><b>SEE==FEEL (ADR 0023 phase 3 — owner ruling 2026-07-23, "Yes seas push should
        /// match").</b> While the displaced sea is active, the push reads the SAME displaced
        /// (exaggerated + shore-faded) height the player sees the hull ride — the resolved force ×
        /// <see cref="SeakeepingForcesMath.DisplacedForceScale"/> with the surface's OWN published
        /// exaggeration + band (the Core <see cref="DisplacedSea"/> seam, never a per-consumer config
        /// read). Offshore the sea shoves ×exaggeration harder; inside the shore-fade band the boat
        /// FEELS the calm it can see (and the between-crests damping stands down with the force, since
        /// the visible sea is no longer working the boat there). Displaced OFF ⇒ scale exactly 1 ⇒
        /// this whole path is byte-identical to before — the A/B contract extends to physics. While
        /// the dev A/B toggle exists this makes handling depend on a presentation toggle — deliberate,
        /// the owner's explicit call; once the displaced sea ships as the default the distinction
        /// collapses. The scale is recomputed every tick from published config+envelope state (rule 5
        /// — nothing saved, no hidden randomness).</para>
        /// </summary>
        private void ApplySeakeeping(Vector2 fwd, EnvironmentSample env)
        {
            if (!_seakeeping.Enabled) return;

            double now = GameServices.Clock != null ? GameServices.Clock.TotalSeconds : 0.0;
            Vector2 pos = _rb.position;

            WaveFieldSettings waveField = GameServices.WaveField;
            WaveTrains trains = SimTrains(env, now, in waveField, out bool published);
            // Published travel is baked; a first-frame fallback carries raw phases at the clock.
            WaveSample wave = WaveMath.Sample(pos, published ? 0.0 : now, in trains, GameServices.FetchAt(pos));

            // Exposure (PLACE): deeper/further offshore = full sea; the shallow lee = sheltered. Uses the
            // same depth the boat-cross gate reads; open water (no seabed map) = +Inf depth = fully exposed.
            float depth = BoatCrossing.DepthAt(GameServices.TidalTerrain, GameServices.Environment, now, pos);
            float exposure = SeakeepingForcesMath.Exposure01(
                depth, _seakeeping.ShelterDepthMeters, _seakeeping.FullExposureDepthMeters);

            SeakeepingResponse response = ResponseFor(_hull);
            SeakeepingForce sea = SeakeepingForcesMath.Resolve(
                in wave, fwd, exposure, env.SeaState01, in response, in _seakeeping);

            // SEE==FEEL (ADR 0023 — owner ruling 2026-07-23): displaced sea active ⇒ the push is the
            // displaced push (× the surface's published exaggeration × its shore fade at this depth,
            // the same depth read as the exposure above); inactive ⇒ scale exactly 1, byte-identical.
            bool displacedActive = DisplacedSea.TryGet(out DisplacedSeaState displaced);
            float displacedScale = SeakeepingForcesMath.DisplacedForceScale(displacedActive, depth, in displaced);
            Vector2 seaForce = sea.Force * displacedScale;
            float seaTorque = sea.Torque * displacedScale;

            // ---- THE SURF'S OWN BITE (ADR 0040 PR 3) --------------------------------------------
            // Broken water shoves a hull shoreward and the pocket slews her. It rides the SAME force
            // channel as the swell above — one AddForce, one AddTorque below — because the charter is
            // explicit that there is no second force path.
            //
            // ⚠️⚠️ IT IS ADDED BEFORE THE EARLY-OUT, AND THAT IS THE WHOLE POINT. `exposure` is a depth
            // ramp that reads shallow water as sheltered, so at the shipped tuning (shelter 1 m) it is
            // EXACTLY 0 at the 0.92 m break depth: the swell force in the surf zone is zero, `sea` is
            // None, and an early-out placed above this would return before the surf was ever asked for.
            // The feature would have been dead in precisely the water it exists for, silently, and every
            // unit test of SurfShove would still have passed.
            //
            // The surf term carries its own place-gate (Breaking01), which is a stricter form of the
            // same guarantee — zero in all calm water, all water too deep to break, and every sheltered
            // corner the waves never reach. See SurfState for the full note.
            //
            // NOT scaled by displacedScale either: that factor exists to make the SWELL force read the
            // displaced surface's exaggerated height, and it fades to 0 at the waterline. The surf is not
            // a displaced-height read — it is a bore's momentum — so scaling it there would fade the
            // shove out exactly up the beach where a bore is at its most insistent.
            // Cached on the way past, because the LIFT reads it too: the hull's visual rides the bore
            // through BoatWaveMotion, and a second SurfAt there would be a second solve of one quantity
            // (and a second contour inversion every frame). One computation, two consumers — the same
            // discipline SharedWaveField enforces one layer out.
            _surfUnderHull = SurfUnderTheHull(pos, now, in trains, waveField.Gravity,
                                              displacedActive ? displaced.FreqScale : 1f, published);
            SeakeepingForce surfPush = SeakeepingForcesMath.SurfShove(in _surfUnderHull, fwd, in response, in _seakeeping);
            seaForce += surfPush.Force;
            seaTorque += surfPush.Torque;

            if (seaForce == Vector2.zero && seaTorque == 0f) return;

            _rb.AddForce(seaForce * ForceFeelScale, ForceMode2D.Force);
            _rb.AddTorque(seaTorque * ForceFeelScale);

            // Light hull-specific damping: a steadier hull settles faster between crests, so it wanders off
            // course less in a beam sea. Only while the sea is actually working the boat (scaled by the same
            // exposure), so calm/sheltered water is untouched. Opposes linear + angular motion.
            if (response.Damping > 0f)
            {
                float damp = response.Damping * exposure * ForceFeelScale;
                _rb.AddForce(-_rb.linearVelocity * damp, ForceMode2D.Force);
                _rb.AddTorque(-_rb.angularVelocity * damp);
            }
        }

        /// <summary>
        /// The sea the sim is running this tick: the shared published trains when the surface has
        /// published them (their travel is baked, so they are sampled at time 0), else the trains derived
        /// from the wind history (or the instantaneous wind) plus the swell, sampled at the clock. One
        /// derivation for every force that reads the sea, so the swell's push and the sea yaw read one sea.
        /// Derived once per physics tick and cached for the rest of it (the clock, the wind and the
        /// published field cannot change inside a tick, so the second reader gets the identical value).
        /// </summary>
        private WaveTrains SimTrains(EnvironmentSample env, double now, in WaveFieldSettings waveField,
                                     out bool published)
        {
            if (!_simTrainsThisTick)
            {
                _simTrains = DeriveSimTrains(env, now, in waveField, out _simTrainsPublished);
                _simTrainsThisTick = true;
            }
            published = _simTrainsPublished;
            return _simTrains;
        }

        /// <summary>The derivation <see cref="SimTrains"/> caches: published trains first, else the boot
        /// fallbacks (the wind history, else the instantaneous wind) plus the swell.</summary>
        private static WaveTrains DeriveSimTrains(EnvironmentSample env, double now, in WaveFieldSettings waveField,
                                                  out bool published)
        {
            published = SharedWaveField.TryGet(out WaveTrains trains);
            if (published) return trains;
            trains = GameServices.Environment is IWaveWindSource history
                ? WaveMemory.TrainsAt(history, now, in waveField)
                : WaveMath.TrainsFrom(env.WindVector, env.SeaState01, in waveField);
            return GameServices.WithSwell(in trains, now, waveField.Gravity);
        }

        /// <summary>
        /// ⭐ <b>The wind and the sea turn her head</b> (P1; the law is <see cref="SeaYawMath"/>, the dials
        /// <see cref="SeaYawSettings"/> on GameConfig). Two turns, each a share of her own full helm:
        /// <list type="bullet">
        /// <item><b>Wind:</b> above the calm threshold every gust in the weather model's wind turns her,
        /// most with the wind on her beam. A hull blows off downwind; with her sails drawing her weather
        /// helm brings her up into it instead; at anchor she lies head to wind. Light, high-sided hulls
        /// are turned more (her WindExposure over her mass).</item>
        /// <item><b>Waves:</b> the difference in the sea's beam slope under her bow and her stern, read
        /// from the same trains the swell force reads. A quartering or following sea, met slowly, makes
        /// her stern wander. Scaled by her seakeeping response and by the displaced sea's SEE==FEEL factor
        /// like the swell force.</item>
        /// </list>
        /// Both fade with the seakeeping exposure (shelter turns nothing), the sum is capped below her
        /// helm, and a hull with a line ashore is held by it. Deterministic: wind and waves are the sim's
        /// own (worldSeed, gameTime) fields; nothing is drawn at random and nothing is stored.
        /// </summary>
        private void ApplySeaYaw(Vector2 fwd, EnvironmentSample env, bool unmanned)
        {
            SeaYawSettings policy = _config != null ? _config.SeaYaw : GameServices.SeaYaw;
            if (!policy.Enabled) return;

            // Tied up: the line holds her head. The dock is unchanged.
            if (!_seaYawPartsResolved)
            {
                TryGetComponent(out _mooringRef);
                TryGetComponent(out _anchorRef);
                _seaYawPartsResolved = true;
            }
            if (_mooringRef != null && _mooringRef.HasLineOut) return;

            float fullHelm = SeaYawMath.FullHelmTorque(_hull);
            if (fullHelm <= 0f) return;

            double now = GameServices.Clock != null ? GameServices.Clock.TotalSeconds : 0.0;
            Vector2 pos = _rb.position;

            // The same place gate as the swell force: the shallow lee is sheltered, open water is exposed.
            float depth = BoatCrossing.DepthAt(GameServices.TidalTerrain, GameServices.Environment, now, pos);
            float exposure = SeakeepingForcesMath.Exposure01(
                depth, _seakeeping.ShelterDepthMeters, _seakeeping.FullExposureDepthMeters);
            if (exposure <= 0f) return;

            // --- The wind's turn ---
            bool anchored = _anchorRef != null && _anchorRef.IsDown;
            bool sailPlan = _hull.HasSailPlan;
            bool sailsDrawing = sailPlan && LastSailTargetKn > 0f;
            float bias = SeaYawMath.WindYawBias(anchored, sailPlan, unmanned, sailsDrawing,
                                                _hull.SailWeatherHelm, in policy);
            float windSusceptibility = SeaYawMath.WindSusceptibility(_hull.WindExposure, _hull.MassKg, in policy);
            float windShare = SeaYawMath.WindShare(env.WindVector, fwd, bias, windSusceptibility, in policy);

            // --- The sea's turn (only while the seakeeping policy is working the hull at all) ---
            float waveShare = 0f;
            if (_seakeeping.Enabled && env.SeaState01 > 0f)
            {
                WaveFieldSettings waveField = GameServices.WaveField;
                WaveTrains trains = SimTrains(env, now, in waveField, out bool published);
                float halfSpan = SeaYawMath.WaveHalfSpan(_hull.LengthMeters, trains.Dominant.Wavelength, in policy);
                if (halfSpan > 0f)
                {
                    double t = published ? 0.0 : now;
                    WaveFetchSample fetch = GameServices.FetchAt(pos);
                    Vector2 bowSlope = WaveMath.Sample(pos + fwd * halfSpan, t, in trains, fetch).Slope;
                    Vector2 sternSlope = WaveMath.Sample(pos - fwd * halfSpan, t, in trains, fetch).Slope;
                    float waveSusceptibility = SeaYawMath.WaveSusceptibility(ResponseFor(_hull), in policy);
                    bool displacedActive = DisplacedSea.TryGet(out DisplacedSeaState displaced);
                    waveShare = SeaYawMath.WaveShare(bowSlope, sternSlope, fwd, waveSusceptibility, in policy)
                              * SeakeepingForcesMath.DisplacedForceScale(displacedActive, depth, in displaced);
                }
            }

            float share = SeaYawMath.Combine(windShare, waveShare, exposure, in policy);
            LastSeaYawHelmShare = share;
            // The same feel scale her own helm torque is applied at: the rudder's for a sailing or engine
            // hull, the oars' (the force scale) for a rowed one. A share of her helm stays a share of it.
            float feel = sailPlan || UsesEngineHelm(_hull.Propulsion) ? RudderFeelScale : ForceFeelScale;
            if (share != 0f) _rb.AddTorque(SeaYawMath.Torque(share, fullHelm, feel));
        }
    }
}
