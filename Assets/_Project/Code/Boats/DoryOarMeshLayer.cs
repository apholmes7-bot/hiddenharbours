using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// <b>The iso dory's oars on the MESH path (ADR 0022 phase 7)</b> — the same two independent
    /// strokes <see cref="DoryOarLayer"/> draws, posing two real meshes through
    /// <see cref="IHullPropRenderer"/> instead of picking a baked cell.
    ///
    /// <para><b>It is the same state machine, not a second one.</b> Every decision below goes through
    /// <see cref="DoryOarMath"/> — the same signed phase accumulator, the same
    /// <see cref="DoryOarMath.StrokeFramesPerSecond"/> effort curve, the same
    /// <see cref="DoryOarMath.ColumnForOar"/> working/trailing/shipped rule with the same grace. That
    /// matters more here than anywhere: the owner flips the dory between sprite and mesh to compare
    /// the LOOK, and a second transcription of "when does an oar ship" would quietly make him compare
    /// two different boats.</para>
    ///
    /// <para><b>The one thing that changes, and it is the whole point.</b>
    /// <see cref="DoryOarMath.ColumnForOar"/> is asked WHICH STATE the oar is in and its rounding is
    /// then thrown away: a working oar is posed from the CONTINUOUS phase
    /// (<c>phase / StrokeColumns</c> turns) rather than from the floor of it. Same tuned stroke, same
    /// tempo, read between the sprite path's eight frames — exactly what #243 did for the hull's wave
    /// rock, and for the same reason.</para>
    ///
    /// <para><b>What it deletes.</b> No rock coupling. The sprite oars are baked rock-FREE and have to
    /// be leaned onto a rock-BAKED hull frame by hand (<see cref="DoryOarMath.RockPose"/>: a heave in
    /// metres, an approximated roll, a pitch stand-in — five tunables to keep an overlay on the
    /// gunwale). A mesh fitting is parented to the hull's posed mesh child, so it inherits roll, pitch
    /// and heave exactly, for nothing. None of that is transcribed below, on purpose.</para>
    ///
    /// <para><b>The one thing it decides that the sprite layer does not: whether the boat is under
    /// POWER</b> (§7.7). The dory is the first hull to carry oars and an outboard at once — a mesh
    /// fitting is posed by rotation rather than indexed by facing, so it can share a hull with the
    /// oars where the sprite sheets' sorting bands cannot — and a boat with a running prop stows her
    /// oars rather than trailing them beside it. The state is the existing SHIPPED one, wired to the
    /// engine (see <see cref="ColumnForOar"/>); where a shipped oar is DRAWN under power is the hull's
    /// <see cref="OarStowConfig"/> (owner 2026-11-22: stowed fore and aft in the boat, out of the
    /// tholes; see <see cref="Placement"/>). Cut the motor and the rowing machine takes over again,
    /// unchanged, from where it left off.</para>
    ///
    /// <para>Visual-only, allocation-free per frame, and it never writes to the sim (rule 5): it READS
    /// the per-oar state <see cref="BoatController"/> already computed.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public class DoryOarMeshLayer : MonoBehaviour, IOarStroke, IRowingStation, IRowedHull
    {
        // The stroke's TEMPO (frames per second, effort curve, the phase lock) moved to the boat's own
        // stroke clock (BoatController, advanced on the physics step) so the hull's surge and these
        // oars read one phase. What stays here is the state rule: when an oar counts as rowed, and how
        // long both must rest before they ship.
        [Header("Oar state (tunable — defaults shared with the sprite oars)")]
        [Tooltip("|oar state| at or below which the oar is idle (trailing/shipped) rather than stroking.")]
        [SerializeField] private float _oarDeadzone = DoryOarMath.DefaultOarDeadzone;

        [Tooltip("Seconds BOTH oars must be idle before they ship. Below this they trail, so a brief " +
                 "pause between strokes doesn't stow them.")]
        [SerializeField] private float _restGraceSeconds = DoryOarMath.DefaultRestGraceSeconds;

        [Tooltip("The boat whose REAL per-oar state (LeftOar = port, RightOar = starboard) drives the " +
                 "strokes. Read only while the controller is enabled — a dropped helm ships the oars.")]
        [SerializeField] private BoatController _boat;

        [Tooltip("This boat's OUTBOARD, when she has one. While it runs the oars are SHIPPED — stowed " +
                 "fore along the gunwale — and cutting it brings them straight back out. Null on a " +
                 "rowed hull, which is the dory before she buys her kicker.")]
        [SerializeField] private OutboardMotorMeshLayer _motor;

        // Set through Configure. Interfaces, so they are never serialized — a scene-serialised layer
        // idles until the skinner re-wires it, which is the same contract the mesh HULL driver has.
        private IHullPropRenderer _port, _star;

        private float _portPhase, _starPhase, _bothIdleSeconds;

        /// <summary>True when both fittings are attached and configured — the gate the whole component
        /// runs behind. False = it poses nothing, rather than posing one oar.</summary>
        public bool IsWired =>
            _port != null && _port.IsConfigured && _star != null && _star.IsConfigured;

        /// <summary>The port oar's live pose, for tests and the inspector.</summary>
        public DoryOarMeshPose.Pose PortPose { get; private set; } = DoryOarMeshPose.Resting;

        /// <summary>The starboard oar's live pose.</summary>
        public DoryOarMeshPose.Pose StarboardPose { get; private set; } = DoryOarMeshPose.Resting;

        /// <summary>True while the port oar is drawn ROWING — a stroke pose, not trailing, not
        /// shipped, not stowed under power. The oar splash's gate.</summary>
        public bool PortStroking { get; private set; }

        /// <summary>True while the starboard oar is drawn rowing.</summary>
        public bool StarboardStroking { get; private set; }

        /// <summary>The port oar's signed state while it is rowing (+ ahead, − backing), else 0.</summary>
        public float PortOarState { get; private set; }

        /// <summary>The starboard oar's signed state while it is rowing, else 0.</summary>
        public float StarboardOarState { get; private set; }

        /// <summary>True while either oar is drawn rowing on a live, wired layer: what the rower's
        /// body follows (<see cref="IOarStroke"/>).</summary>
        public bool IsStroking => _stroking && isActiveAndEnabled && IsWired;

        /// <summary>The leading oar's stroke phase in [0, 1), 0 = catch, 0.5 = release; 0 while not
        /// stroking. Read from the SAME phase the oar was just posed from, so the body cannot drift
        /// from the blade.</summary>
        public float StrokePhase => IsStroking ? _strokePhase : 0f;

        /// <summary>The part of the stroke <see cref="StrokePhase"/> is in.</summary>
        public OarStrokePart StrokePart => OarStrokeMath.PartOf(IsStroking, _strokePhase);

        private bool _stroking;
        private float _strokePhase;

        /// <summary>
        /// The phase (in stroke columns) of the oar the rower's body should follow, or false when
        /// neither is rowing. One body, two oars: it follows the one pulling HARDER (a turn on one oar
        /// is rowed with that oar), and port on a tie, so a straight pull reads one oar consistently.
        /// </summary>
        public static bool LeadingOarPhase(bool portStroking, float portPhase, float portState,
                                           bool starStroking, float starPhase, float starState,
                                           out float phase)
        {
            if (portStroking && (!starStroking || Mathf.Abs(portState) >= Mathf.Abs(starState)))
            {
                phase = portPhase;
                return true;
            }
            if (starStroking)
            {
                phase = starPhase;
                return true;
            }
            phase = 0f;
            return false;
        }

        /// <summary>The <see cref="IOarStroke"/> phase of an oar at <paramref name="phaseColumns"/> of
        /// its <see cref="DoryOarMath.StrokeColumns"/>-column cycle.</summary>
        public static float StrokePhaseOf(float phaseColumns) =>
            OarStrokeMath.PhaseFromOarTurns(phaseColumns / DoryOarMath.StrokeColumns, DoryOarMeshPose.RowCatchTurns);

        /// <summary>True when <paramref name="column"/> is one of the stroke cycle's own columns
        /// rather than the trailing or shipped pose.</summary>
        public static bool IsStrokeColumn(int column) => column >= 0 && column < DoryOarMath.StrokeColumns;

        /// <summary>Wire the layer from the skinner. Idempotent — a re-skin re-points it rather than
        /// stacking a second layer (the component is <see cref="DisallowMultipleComponent"/>).
        ///
        /// <para><paramref name="motor"/> is this boat's outboard, or null on a rowed hull. It is a
        /// LIVE reference, not a flag copied at install: an engine that stops — because the layer was
        /// disabled, or because the skinner took it off on a hull swap — brings the oars back out on
        /// the next tick, which is what "cutting the motor" has to mean.</para></summary>
        public void Configure(IHullPropRenderer port, IHullPropRenderer star, BoatController boat,
                              OutboardMotorMeshLayer motor = null)
        {
            _port = port;
            _star = star;
            _boat = boat;
            _motor = motor;
            _driverLooked = false;
            _portPhase = 0f;
            _starPhase = 0f;
            _bothIdleSeconds = 0f;
            _portSettle = default;
            _starSettle = default;
        }

        /// <summary>Nobody has just let go of these oars: they lie at rest from the first frame, with no swing. Laid here and
        /// not at this layer's own turn in the frame, which may come after the oars are drawn.</summary>
        public void LieAtRest()
        {
            _bothIdleSeconds = float.MaxValue;
            _portSettle = default;
            _starSettle = default;
            Pose(0f);
        }

        // Where the oars lie under power (owner 2026-11-22), and each oar's own oarlock (its fitting's
        // pivot) the stowed placement is measured from. Set through ConfigureStow; unset = shipped in
        // the tholes under power, as before.
        private OarStowConfig _stow;
        private Vector3 _portPivot, _starPivot;
        private bool _hasStow;
        // This frame's shift of each whole oar fitting: zero unless stowed.
        private Vector3 _portShift, _starShift;

        /// <summary>True while both oars are drawn STOWED: out of the tholes, lying fore and aft in the
        /// boat because her outboard is driving her.</summary>
        public bool OarsStowed { get; private set; }

        /// <summary>
        /// Wire where the oars lie under power from the skinner: the hull's <see cref="OarStowConfig"/>
        /// and each oar fitting's pivot (<c>PivotLocalMeters</c>, the oarlock it turns about), so the
        /// stowed placement can be written as a shift of the whole fitting. A disabled config leaves the
        /// oars shipped in their tholes under power.
        /// </summary>
        public void ConfigureStow(in OarStowConfig stow, Vector3 portPivot, Vector3 starboardPivot)
        {
            _stow = stow;
            _portPivot = portPivot;
            _starPivot = starboardPivot;
            _hasStow = stow.Enabled;
        }

        /// <summary>
        /// <b>How one oar is drawn: its pose and the shift of its whole fitting.</b> Rowed (no motor
        /// running) the answer is exactly what it always was: <see cref="PoseFor"/> and no shift, so the
        /// rowed dory is untouched. Under power with a stow configured, the oar is STOWED: the stow's
        /// pose, and the shift that carries its oarlock from the tholes (<paramref name="pivot"/>) to
        /// where the stow lays it, plus <see cref="OarStowConfig.CameraLiftMeters"/> along
        /// <paramref name="towardCamera"/> (the unit view axis in the fitting's frame; zero where there
        /// is no camera to face), which moves only its depth. Under power without one, shipped in the
        /// tholes as before. Pure, so the rule is provable without a scene.
        /// </summary>
        public static DoryOarMeshPose.Pose Placement(bool motorRunning, bool hasStow, in OarStowConfig stow,
                                                     int side, Vector3 pivot, int column, float phase,
                                                     out Vector3 fitmentOffset, Vector3 towardCamera = default)
        {
            if (motorRunning && hasStow)
            {
                fitmentOffset = stow.LockLocalMeters(side) - pivot + towardCamera * stow.CameraLiftMeters;
                return stow.Pose;
            }
            fitmentOffset = Vector3.zero;
            return PoseFor(column, phase);
        }

        // The rowing station: where the oarlocks are (the fittings' pivots, hull rig metres) and the
        // hull's station data. Set through ConfigureStation; unset = no station, the rower plays his clip.
        private bool _hasStation;
        private Vector3 _portLock, _starLock;
        private float _waterlineZ;
        private RowingStationConfig _station;

        /// <summary>
        /// Wire the rowing station from the skinner: the two oarlocks (the fittings'
        /// <c>PivotLocalMeters</c>, the point each oar turns about) and the hull's
        /// <see cref="RowingStationConfig"/>. A disabled config leaves no station.
        /// <paramref name="designWaterlineMeters"/> is the hull's design waterline in the same rig
        /// metres, the height the drawn blades are held clear of.
        /// </summary>
        public void ConfigureStation(Vector3 portOarlock, Vector3 starboardOarlock, in RowingStationConfig station,
                                     float designWaterlineMeters = 0f)
        {
            _waterlineZ = designWaterlineMeters;
            _portLock = portOarlock;
            _starLock = starboardOarlock;
            _station = station;
            _hasStation = station.Enabled;
        }

        /// <summary>
        /// <see cref="IRowingStation"/>: the grips where the oars were posed this frame, the seat and the
        /// braces, all in the hull's rig frame. Answers whenever the station is wired, rowed or not: a
        /// rower resting on his oars stays sat on his thwart instead of standing up between strokes. An
        /// oar's grip is valid while his hands are on it (<see cref="HandsOn"/>: rowing, trailing, or
        /// swinging to rest, where a handle out of reach is reached toward with a straight arm); once it
        /// lies at rest, or is stowed, it is marked invalid and that hand lets go.
        /// </summary>
        public bool TryGetRowingTargets(out RowingTargets targets)
        {
            targets = default;
            if (!_hasStation || !IsWired || !isActiveAndEnabled) return false;
            // A stowed oar's lock point is where the stow laid it, not the tholes: the handle ends the
            // station reports are then where the handles are drawn. The hands take the DRAWN oars.
            // A hand that is letting go still has its grip to come away from, until it is in his lap.
            targets = StationTargets(_portLock + _portShift, _starLock + _starShift, in _station,
                                     DrawnPortPose, PortHeld || _portLetGo < 1f,
                                     DrawnStarboardPose, StarboardHeld || _starLetGo < 1f);
            // As an oar seats, his hand slides down its loom toward the thole and stays on it until it lands.
            if (_station.ShippedGripInboardMeters > 0f)
            {
                targets.PortGrip = RowingStationMath.Grip(_portLock + _portShift,
                    DoryOarMeshPose.Direction(PortSide, DrawnPortPose.SweepDegrees, DrawnPortPose.DipDegrees),
                    HeldGripInboard(_station.GripInboardMeters, _station.ShippedGripInboardMeters, _portSeatWeight));
                targets.StarboardGrip = RowingStationMath.Grip(_starLock + _starShift,
                    DoryOarMeshPose.Direction(StarboardSide, DrawnStarboardPose.SweepDegrees, DrawnStarboardPose.DipDegrees),
                    HeldGripInboard(_station.GripInboardMeters, _station.ShippedGripInboardMeters, _starSeatWeight));
            }
            targets.PortLetGo = PortHeld ? 0f : _portLetGo;
            targets.StarboardLetGo = StarboardHeld ? 0f : _starLetGo;
            targets.LaybackDegrees *= _laybackScale;
            targets.RestWeight = _restWeight;
            targets.RestBreath = _restBreath;
            return true;
        }

        // How far each oar is seated at rest this frame (SeatWeight), taken with the pose: where his hand holds it.
        private float _portSeatWeight, _starSeatWeight;

        /// <summary>
        /// How far inboard of the thole his hand holds a loom (metres): <paramref name="gripInboard"/> while
        /// it rows, sliding to <paramref name="shippedGripInboard"/> (never further out than the handle) as it
        /// seats at rest (<paramref name="seat01"/>, 0 rowing, 1 at rest). A shipped grip of 0 keeps the handle.
        /// </summary>
        public static float HeldGripInboard(float gripInboard, float shippedGripInboard, float seat01)
            => shippedGripInboard > 0f
                ? Mathf.Lerp(gripInboard, Mathf.Min(shippedGripInboard, gripInboard), Mathf.Clamp01(seat01))
                : gripInboard;

        // The rower's style's rest this frame (RowingStyle.RestWeight / RestBreath), taken with the pose.
        private float _restWeight, _restBreath;

        /// <summary>
        /// A rowing oar's pose with the style's rest folded in: through a rest the blade settles from the
        /// stroke's own dip to <paramref name="restBladeDipDegrees"/> (feathered just over the water) by
        /// <paramref name="restWeight"/>, so the hands sit relaxed instead of holding the stroke's highest
        /// blade still. The sweep is the stroke's. Weight 0 is the stroke exactly.
        /// </summary>
        public static DoryOarMeshPose.Pose Rested(in DoryOarMeshPose.Pose rowing, float restWeight, float restBladeDipDegrees)
        {
            if (restWeight <= 0f) return rowing;
            return new DoryOarMeshPose.Pose(rowing.SweepDegrees,
                                            Mathf.Lerp(rowing.DipDegrees, restBladeDipDegrees, Mathf.Clamp01(restWeight)));
        }

        // The rower's style's lean-back scale, taken with the pose each frame (1 = the station's own).
        private float _laybackScale = 1f;

        /// <summary>
        /// The phase (stroke columns) an oar is DRAWN at when the stroke clock reads
        /// <paramref name="rawColumns"/> and the rower rows <paramref name="style"/>: the style's timing
        /// warp, applied in the stroke's own phase (0 = catch) and handed back in columns. The plain
        /// stroke returns <paramref name="rawColumns"/> itself, untouched.
        /// </summary>
        public static float StyledColumns(in RowingStyle style, float rawColumns)
        {
            if (style.IdentityTiming) return rawColumns;
            float warped = style.WarpStrokePhase(RowStrokeClock.StrokePhaseOfColumns(rawColumns));
            float columns = Mathf.Repeat((warped + DoryOarMeshPose.RowCatchTurns) * DoryOarMath.StrokeColumns,
                                         DoryOarMath.StrokeColumns);
            return columns >= DoryOarMath.StrokeColumns ? 0f : columns;
        }

        /// <summary>The station's targets for two oar poses. Pure, so the arithmetic is provable without
        /// a scene.</summary>
        public static RowingTargets StationTargets(Vector3 portLock, Vector3 starLock, in RowingStationConfig station,
                                                   DoryOarMeshPose.Pose portPose, bool portRowing,
                                                   DoryOarMeshPose.Pose starPose, bool starRowing)
        {
            Vector3 portDir = DoryOarMeshPose.Direction(PortSide, portPose.SweepDegrees, portPose.DipDegrees);
            Vector3 starDir = DoryOarMeshPose.Direction(StarboardSide, starPose.SweepDegrees, starPose.DipDegrees);
            return new RowingTargets
            {
                PortGripValid = portRowing,
                StarboardGripValid = starRowing,
                PortGrip = RowingStationMath.Grip(portLock, portDir, station.GripInboardMeters),
                StarboardGrip = RowingStationMath.Grip(starLock, starDir, station.GripInboardMeters),
                PortHandleEnd = RowingStationMath.Grip(portLock, portDir, station.LoomInboardMeters),
                StarboardHandleEnd = RowingStationMath.Grip(starLock, starDir, station.LoomInboardMeters),
                Seat = station.SeatLocalMeters,
                StarboardBrace = station.FootBraceLocalMeters,
                PortBrace = RowingStationMath.MirrorAcrossCentreline(station.FootBraceLocalMeters),
                LaybackDegrees = station.LaybackDegrees,
                ReachLeanMaxDegrees = station.ReachLeanMaxDegrees,
                BodyClearanceMeters = station.BodyClearanceMeters,
                BodyClearLeanMaxDegrees = station.BodyClearLeanMaxDegrees,
                BodyClearTwistMaxDegrees = station.BodyClearTwistMaxDegrees,
                RestSlumpDegrees = station.RestSlumpDegrees,
                RestBreathDegrees = station.RestBreathDegrees,
                RestBreathSeconds = station.RestBreathSeconds,
                RestHandAlongThigh = station.RestHandAlongThigh,
                RestHandAboveThighMeters = station.RestHandAboveThighMeters,
            };
        }

        /// <summary>
        /// <b>True while this boat is under her own power</b> — the state that ships the oars.
        ///
        /// <para>An outboard that is WIRED is an outboard that is running: M1 has no ignition, no
        /// fuel and no kill switch (those questions are the owner's, and open), so the honest signal
        /// available is whether the engine the skinner bolted on is there and live. That is exactly
        /// the D8 shape — the engine is a purchase, so <c>boat.dory_outboard</c> has one and
        /// <c>boat.dory</c> does not — and it is why this reads the layer every tick instead of
        /// caching a bool: the day a kill switch exists, disabling the motor layer is already the
        /// whole of "cut the engine, ship the oars back out".</para>
        /// </summary>
        public bool MotorIsRunning => _motor != null && _motor.isActiveAndEnabled && _motor.IsWired;

        /// <summary>Rowed while her oars are wired and her outboard is not running: the water draws her
        /// waves as the owner's approved soft arcs; under motor, as the clean V (owner 11-21).</summary>
        public bool IsRowed => isActiveAndEnabled && IsWired && !MotorIsRunning;

        private void LateUpdate() => Pose(Time.deltaTime);

        private void Pose(float dt)
        {
            if (!IsWired)
            {
                _stroking = false;
                return;
            }

            bool underPower = MotorIsRunning;

            // NOBODY AT THE HELM = NOBODY ROWING — the same gate the sprite layer uses, and for the
            // same reason: BoatController.Stop() is not called on every helm-drop path, so trusting
            // LeftOar/RightOar to have been cleared would leave an empty boat rowing itself across the
            // harbour. Gating on the controller is right by construction.
            bool helmManned = _boat != null && _boat.isActiveAndEnabled;
            float portState = helmManned ? _boat.LeftOar : 0f;
            float starState = helmManned ? _boat.RightOar : 0f;

            bool portWorking = DoryOarMath.IsWorking(portState, _oarDeadzone);
            bool starWorking = DoryOarMath.IsWorking(starState, _oarDeadzone);

            // THE ACCUMULATORS FREEZE UNDER POWER. Stowed oars are not stroking and not resting-up
            // toward anything, so neither the phase nor the grace advances — cutting the motor puts
            // the oars back in the hands that left them, mid-sweep, instead of at the top of a cycle.
            if (!underPower)
            {
                _bothIdleSeconds = (portWorking || starWorking) ? 0f : _bothIdleSeconds + dt;

                // THE BOAT'S STROKE CLOCK, drawn where the hull is drawn. The phase is advanced on the
                // physics step (BoatController), the same phase her thrust reads, so the surge lines up
                // with the blades; an interpolated hull is drawn up to one step behind its body, and the
                // oars are read at that same offset so they sit on it. Nobody at the helm: the phases
                // hold where the oars left them, as they always did.
                if (helmManned)
                {
                    RowStrokeClock clock = _boat.StrokeClock;
                    float behind = RowStrokeClock.InterpolationLag(Time.time, Time.fixedTime, Time.fixedDeltaTime);
                    _portPhase = clock.PortAt(-behind);
                    _starPhase = clock.StarboardAt(-behind);
                }
            }

            // The rower's style shapes WHEN the oar is where (a slower pull, a rest with the blades
            // out); the angles are the rig's own. The plain stroke passes the phase through unchanged.
            RowingStyle style = _boat != null ? _boat.RowingStyle : RowingStyle.Unstyled;
            _laybackScale = style.LaybackScale;
            float portStyled = StyledColumns(in style, _portPhase);
            float starStyled = StyledColumns(in style, _starPhase);

            int portColumn = ColumnForOar(underPower, portWorking, _portPhase, starWorking,
                                          _bothIdleSeconds, _restGraceSeconds, DoryOarMath.StrokeColumns);
            int starColumn = ColumnForOar(underPower, starWorking, _starPhase, portWorking,
                                          _bothIdleSeconds, _restGraceSeconds, DoryOarMath.StrokeColumns);
            PortPose = PoseFor(portColumn, portStyled);
            StarboardPose = PoseFor(starColumn, starStyled);
            // Shipped where the station lays it (the 12-17 fourth review: looms along the gunwales, each in its
            // own oarlock), not at the rig's fixed resting angle. The column is unchanged, so nothing that reads
            // it (splash, hands, body) sees a difference.
            if (_hasStation)
            {
                PortPose = ShippedOr(portColumn, PortPose, in _station);
                StarboardPose = ShippedOr(starColumn, StarboardPose, in _station);
            }

            // EASED TO REST: an oar that stops rowing swings to trailing, and on to rest, over the station's
            // settle time instead of in one frame. Only the drawn pose eases; the column (what the splash, the
            // rower's body and the boat read) changes at once, as before.
            if (_hasStation && !underPower)
            {
                PortPose = StepSettle(ref _portSettle, portColumn, PortPose, dt, in _station);
                StarboardPose = StepSettle(ref _starSettle, starColumn, StarboardPose, dt, in _station);
            }
            else
            {
                _portSettle = default;
                _starSettle = default;
            }

            // The style's rest: the blades settle feathered over the water and the rower relaxes, by the
            // same weight, read off the same raw phase the warp held still.
            float portRest = IsStrokeColumn(portColumn) ? style.RestWeight(RowStrokeClock.StrokePhaseOfColumns(_portPhase)) : 0f;
            float starRest = IsStrokeColumn(starColumn) ? style.RestWeight(RowStrokeClock.StrokePhaseOfColumns(_starPhase)) : 0f;
            if (_hasStation)
            {
                PortPose = Rested(PortPose, portRest, _station.RestBladeDipDegrees);
                StarboardPose = Rested(StarboardPose, starRest, _station.RestBladeDipDegrees);
            }
            // Where each oar was drawn this frame: the next settle starts from here.
            _portSettle.Shown = PortPose;
            _starSettle.Shown = StarboardPose;
            bool portLeads = portRest >= starRest;
            _restWeight = Mathf.Max(portRest, starRest);
            _restBreath = _restWeight > 0f
                ? style.RestBreath(RowStrokeClock.StrokePhaseOfColumns(portLeads ? _portPhase : _starPhase))
                : 0f;

            // What the oar splash reads: the SAME decision the pose was just made from, so a blade
            // can only splash on a frame it was drawn rowing.
            PortStroking = IsStrokeColumn(portColumn);
            StarboardStroking = IsStrokeColumn(starColumn);
            // What the hands read: an oar is in his hands while it rows, while it trails and while it swings
            // to rest; he lets go once it lies at rest (or is stowed under power).
            float holdShare = _hasStation ? _station.HoldIntoRestShare : 1f;
            // The hand on the far gunwale's oar may come off a moment sooner (FarHandHoldIntoRestShare).
            float farShare = _hasStation ? Mathf.Min(holdShare, _station.FarHandHoldIntoRestShare) : 1f;
            float settleSeconds = _hasStation ? _station.OarSettleSeconds : 0f;
            PortHeld = HandsOn(underPower, portColumn, _portSettle.Easing, _portSettle.Elapsed, settleSeconds,
                               DrawnFarSide(PortSide) ? farShare : holdShare);
            StarboardHeld = HandsOn(underPower, starColumn, _starSettle.Easing, _starSettle.Elapsed, settleSeconds,
                                    DrawnFarSide(StarboardSide) ? farShare : holdShare);
            // And once he lets go, his hands and body come back to his lap over the station's let-go time.
            float letGoSeconds = _hasStation ? _station.LetGoSeconds : 0f;
            _portLetGo = StepLetGo(_portLetGo, PortHeld, underPower, dt, letGoSeconds);
            _starLetGo = StepLetGo(_starLetGo, StarboardHeld, underPower, dt, letGoSeconds);
            PortOarState = PortStroking ? portState : 0f;
            StarboardOarState = StarboardStroking ? starState : 0f;

            // What the rower's body reads: the same decision, the same phase.
            _stroking = LeadingOarPhase(PortStroking, portStyled, PortOarState,
                                        StarboardStroking, starStyled, StarboardOarState, out float leading);
            _strokePhase = _stroking ? StrokePhaseOf(leading) : 0f;

            // UNDER POWER THE OARS ARE STOWED (owner 2026-11-22): out of the tholes and laid fore and
            // aft in the boat. Under power both columns are already the shipped one (never stroking,
            // never splashing), so only where they are drawn changes; rowed, no shift, as before.
            OarsStowed = underPower && _hasStow;
            if (OarsStowed)
            {
                PortPose = Placement(true, true, in _stow, PortSide, _portPivot, portColumn, portStyled,
                                     out _portShift, TowardCamera(_port));
                StarboardPose = Placement(true, true, in _stow, StarboardSide, _starPivot, starColumn, starStyled,
                                          out _starShift, TowardCamera(_star));
            }
            else
            {
                _portShift = Vector3.zero;
                _starShift = Vector3.zero;
            }

            // DRAWN against the hull's roll: each blade holds its height over the water (the station's
            // RockLevelling), and is held off the sea (BladeFloorMeters).
            // The stroke's own poses above stay as they were, so the splash, the body's phase and the
            // timing read exactly what they read before; the hands take the drawn oars. A stowed oar
            // lies in the boat and is drawn as the stow laid it, not levelled.
            float roll = DrawnRollDegrees();
            bool level = _hasStation && !OarsStowed;
            // How far each oar is into its rest (0 rowing, 1 at rest, eased through the swing): the idle
            // floor comes in with it, so nothing about the blade jumps at the stop.
            float portIdle = level ? IdleWeight(PortStroking, _portSettle.Easing, _portSettle.Elapsed,
                                                _station.OarSettleSeconds, _portSettle.IdleFrom) : 0f;
            float starIdle = level ? IdleWeight(StarboardStroking, _starSettle.Easing, _starSettle.Elapsed,
                                                _station.OarSettleSeconds, _starSettle.IdleFrom) : 0f;
            _portSettle.Idle = portIdle;
            _starSettle.Idle = starIdle;
            // A SHIPPED oar lies in its tholes along the gunwale and rocks with her: the levelling (and the
            // floor it carries) fades out as it comes into rest, so its loom stays seated on the rail through
            // the whole rocking cycle instead of being held level over the water above it.
            float portSeat = level ? SeatWeight(portColumn, _portSettle.Easing, _portSettle.Elapsed, in _station) : 0f;
            float starSeat = level ? SeatWeight(starColumn, _starSettle.Easing, _starSettle.Elapsed, in _station) : 0f;
            // And laid in from the tholes as it seats, so its straight loom stays inside the curved gunwale.
            _portSeatWeight = portSeat;
            _starSeatWeight = starSeat;
            if (level)
            {
                _portShift = ShippedShift(PortSide, portSeat, _station.ShippedInboardMeters);
                _starShift = ShippedShift(StarboardSide, starSeat, _station.ShippedInboardMeters);
            }
            DrawnPortPose = level ? DoryOarMeshPose.Levelled(PortSide, PortPose, _portLock, roll,
                                        _station.RockLevelReachMeters, _station.RockLevelling * (1f - portSeat),
                                        _waterlineZ, BladeFloorAt(portIdle, in _station)) : PortPose;
            DrawnStarboardPose = level ? DoryOarMeshPose.Levelled(StarboardSide, StarboardPose, _starLock, roll,
                                             _station.RockLevelReachMeters, _station.RockLevelling * (1f - starSeat),
                                             _waterlineZ, BladeFloorAt(starIdle, in _station)) : StarboardPose;
            _port.LocalRotation = DoryOarMeshPose.Rotation(PortSide, DrawnPortPose);
            _star.LocalRotation = DoryOarMeshPose.Rotation(StarboardSide, DrawnStarboardPose);
            _port.FitmentOffsetMeters = _portShift;
            _star.FitmentOffsetMeters = _starShift;
            // And the sea does not draw over an oar that is not rowing: it lies at its true height and depth,
            // its hull still sorts against it, and its blade never sinks from view.
            bool exempt = _hasStation && _station.IdleOarsAheadOfSea;
            if (_port is ISeaCoverExemptFitting portFit) portFit.AheadOfSea = exempt && level && portIdle > 0f;
            if (_star is ISeaCoverExemptFitting starFit) starFit.AheadOfSea = exempt && level && starIdle > 0f;
        }

        /// <summary>
        /// The pose an oar is drawn in for <paramref name="column"/>: where the station ships it
        /// (<see cref="RowingStationConfig.ShippedSweepDegrees"/>, <see cref="RowingStationConfig.ShippedDipDegrees"/>)
        /// when it lies at rest, otherwise <paramref name="pose"/> unchanged.
        /// </summary>
        public static DoryOarMeshPose.Pose ShippedOr(int column, DoryOarMeshPose.Pose pose, in RowingStationConfig station)
            => column == DoryOarMath.RestingColumn
                ? new DoryOarMeshPose.Pose(station.ShippedSweepDegrees, station.ShippedDipDegrees)
                : pose;

        /// <summary>
        /// How far an oar is seated in its tholes for <paramref name="column"/>: 0 unless it is shipped at
        /// rest, 1 once it lies there, and through the swing into rest the same smoothstep the swing takes,
        /// scaled by the station's <see cref="RowingStationConfig.RestSeatedWeight"/>.
        /// </summary>
        public static float SeatWeight(int column, bool easing, float elapsed, in RowingStationConfig station)
        {
            if (column != DoryOarMath.RestingColumn) return 0f;
            float w = Mathf.Clamp01(station.RestSeatedWeight);
            if (!easing || !(station.OarSettleSeconds > 0f)) return w;
            float t = Mathf.Clamp01(elapsed / station.OarSettleSeconds);
            return w * t * t * (3f - 2f * t);
        }

        // How far each hand has come away from its grip since he let go (0 on the grip, 1 at rest in his lap).
        // Starts at rest: a rower found with his oars shipped has nothing to let go of.
        private float _portLetGo = 1f, _starLetGo = 1f;

        /// <summary>
        /// One hand's let-go after a frame of <paramref name="dt"/>: 0 while it <paramref name="held"/> the
        /// oar; once it lets go, up to 1 over <paramref name="letGoSeconds"/> (0 = at once); at once under
        /// power, where the oars are stowed.
        /// </summary>
        public static float StepLetGo(float letGo, bool held, bool underPower, float dt, float letGoSeconds)
        {
            if (held) return 0f;
            if (underPower || !(letGoSeconds > 0f)) return 1f;
            return Mathf.Min(1f, Mathf.Max(0f, letGo) + Mathf.Max(0f, dt) / letGoSeconds);
        }

        /// <summary>True while the rower's hands are on the port oar: rowing, trailing, or swinging to rest.</summary>
        public bool PortHeld { get; private set; }

        /// <summary>True while the rower's hands are on the starboard oar (see <see cref="PortHeld"/>).</summary>
        public bool StarboardHeld { get; private set; }

        /// <summary>
        /// Whether the hands are on an oar drawn for <paramref name="column"/>: always while it rows or trails,
        /// and while it is still <paramref name="settling"/> into rest, so the hands carry the handles round
        /// the swing; once it lies at rest he lets go. Under power the oars are shipped and never held.
        /// </summary>
        public static bool HandsOn(bool underPower, int column, bool settling)
        {
            if (underPower) return false;
            return IsStrokeColumn(column) || column == DoryOarMath.TrailingColumn || settling;
        }

        /// <summary>
        /// <see cref="HandsOn(bool,int,bool)"/>, letting go part way into the swing to REST: once
        /// <paramref name="elapsed"/> of <paramref name="settleSeconds"/> passes <paramref name="holdShare"/>
        /// the oar is laid home on its own, before its handle swings out of his reach. A share of 1 (or no
        /// settle time) is the plain rule.
        /// </summary>
        public static bool HandsOn(bool underPower, int column, bool settling, float elapsed, float settleSeconds,
                                   float holdShare)
        {
            if (!HandsOn(underPower, column, settling)) return false;
            if (!settling || column != DoryOarMath.RestingColumn || holdShare >= 1f || !(settleSeconds > 0f)) return true;
            return elapsed < Mathf.Max(0f, holdShare) * settleSeconds;
        }

        /// <summary>
        /// Where a shipped oar's whole fitting is laid, in the hull's rig metres: <paramref name="inboardMeters"/>
        /// in from its tholes toward the centreline, by how far it is seated (<paramref name="seat01"/>, 0 rowing,
        /// 1 at rest). The loom is straight and the gunwale curves in toward both ends, so a loom through the
        /// tholes stands outside the planking at its ends.
        /// </summary>
        public static Vector3 ShippedShift(int side, float seat01, float inboardMeters)
            => new Vector3(-Mathf.Sign(side) * Mathf.Max(0f, inboardMeters) * Mathf.Clamp01(seat01), 0f, 0f);

        /// <summary>
        /// The floor a blade is held over (metres above the design waterline): the rowing floor while it
        /// rows, and the higher idle floor while it trails or rests, so a resting blade stays in sight
        /// where a sea lifts round her (it is depth-tested against the drawn sea).
        /// </summary>
        public static float BladeFloorFor(bool stroking, in RowingStationConfig station)
            => BladeFloorAt(stroking ? 0f : 1f, in station);

        /// <summary>The blade floor part way into rest: the rowing floor at <paramref name="idle01"/> 0, the
        /// idle floor (when higher) at 1.</summary>
        public static float BladeFloorAt(float idle01, in RowingStationConfig station)
            => Mathf.Lerp(station.BladeFloorMeters, Mathf.Max(station.BladeFloorMeters, station.IdleBladeFloorMeters),
                          Mathf.Clamp01(idle01));

        /// <summary>
        /// How far an oar is into its rest: 0 while it rows, 1 once it trails or rests, and through the swing
        /// between (<paramref name="easing"/>, <paramref name="elapsed"/> of <paramref name="settleSeconds"/>)
        /// the same smoothstep the swing itself takes.
        /// </summary>
        public static float IdleWeight(bool stroking, bool easing, float elapsed, float settleSeconds, float idleFrom = 0f)
        {
            if (stroking) return 0f;
            if (!easing || !(settleSeconds > 0f)) return 1f;
            float t = Mathf.Clamp01(elapsed / settleSeconds);
            return Mathf.Lerp(Mathf.Clamp01(idleFrom), 1f, t * t * (3f - 2f * t));
        }

        /// <summary>One oar's swing into a pose it was not drawn in last frame.</summary>
        private struct OarSettle
        {
            public int Column;              // the column it was last drawn for (Seen: a column was recorded)
            public bool Seen;
            public bool Easing;
            public float Elapsed;           // seconds into the swing
            public DoryOarMeshPose.Pose From;
            public DoryOarMeshPose.Pose Shown;   // where it was drawn last frame (before the levelling)
            public float IdleFrom;          // how far into rest it was when this swing began
            public float Idle;              // how far into rest it is drawn this frame (IdleWeight)
        }

        private OarSettle _portSettle, _starSettle;

        /// <summary>
        /// Advance one oar's settle and return the pose to draw. A change INTO trailing or rest starts a swing
        /// from wherever the oar was last drawn (even mid-swing, so trailing-then-rest is one continuous
        /// movement); a change into a stroke draws the stroke at once, so a blade only ever splashes where it
        /// is drawn. With no settle time the target is returned unchanged.
        /// </summary>
        private static DoryOarMeshPose.Pose StepSettle(ref OarSettle s, int column, DoryOarMeshPose.Pose target,
                                                       float dt, in RowingStationConfig station)
        {
            if (!s.Seen || column != s.Column)
            {
                s.Easing = s.Seen && !IsStrokeColumn(column) && station.OarSettleSeconds > 0f;
                // The swing brings the idle floor in from wherever it stood: 0 leaving a stroke,
                // already 1 going on from trailing to rest.
                s.IdleFrom = s.Seen ? s.Idle : 1f;
                s.From = s.Shown;
                s.Elapsed = 0f;
                s.Column = column;
                s.Seen = true;
            }
            if (!s.Easing) return target;
            s.Elapsed += Mathf.Max(0f, dt);
            float t01 = s.Elapsed / station.OarSettleSeconds;
            if (t01 >= 1f)
            {
                s.Easing = false;
                return target;
            }
            return Settled(s.From, target, t01, station.OarSettleLiftDegrees);
        }

        /// <summary>
        /// <b>An oar part way through its swing to rest.</b> Sweep and dip ease from <paramref name="from"/> to
        /// <paramref name="to"/> (smoothstep on <paramref name="t01"/>: it starts and ends gently, as a pair
        /// of hands does), and the blade is lifted by up to <paramref name="liftDegrees"/> of dip at the middle
        /// of the swing, clear of the water. t 0 is <paramref name="from"/> exactly, t 1 is <paramref name="to"/>.
        /// </summary>
        public static DoryOarMeshPose.Pose Settled(in DoryOarMeshPose.Pose from, in DoryOarMeshPose.Pose to,
                                                   float t01, float liftDegrees)
        {
            float t = Mathf.Clamp01(t01);
            float s = t * t * (3f - 2f * t);
            float lift = Mathf.Max(0f, liftDegrees) * Mathf.Sin(Mathf.PI * t);
            return new DoryOarMeshPose.Pose(Mathf.Lerp(from.SweepDegrees, to.SweepDegrees, s),
                                            Mathf.Lerp(from.DipDegrees, to.DipDegrees, s) - lift);
        }

        /// <summary>The port oar as DRAWN: <see cref="PortPose"/> turned in its oarlock against the
        /// hull's roll (<see cref="DoryOarMeshPose.Levelled"/>). The hands follow this one.</summary>
        public DoryOarMeshPose.Pose DrawnPortPose { get; private set; } = DoryOarMeshPose.Resting;

        /// <summary>The starboard oar as drawn.</summary>
        public DoryOarMeshPose.Pose DrawnStarboardPose { get; private set; } = DoryOarMeshPose.Resting;

        private MeshHullDriver _driver;
        private bool _driverLooked;

        // The roll the hull's mesh is drawn at this frame, the rotation the oars inherit. The driver
        // runs its pose in its own LateUpdate; a frame's order between the two at most lags this by
        // one frame of a slow rock.
        /// <summary>
        /// True when <paramref name="side"/>'s gunwale is the FAR one on screen: its outboard direction, through
        /// the hull's drawn turn (<paramref name="turntableRadians"/>) and the view's
        /// <paramref name="elevationRadians"/>, points up the screen, away from the camera. Pure.
        /// </summary>
        public static bool IsFarSide(int side, float turntableRadians, float elevationRadians)
            => MountedRockPoseMath.Project(new Vector3(Mathf.Sign(side), 0f, 0f), turntableRadians, 0f, 0f,
                                           elevationRadians).y > 0f;

        // Whether this side's gunwale is the far one as the hull is drawn now (false with no driver).
        private bool DrawnFarSide(int side)
        {
            if (!_driverLooked) { _driver = GetComponent<MeshHullDriver>(); _driverLooked = true; }
            if (_driver == null || !_driver.isActiveAndEnabled) return false;
            return IsFarSide(side, _driver.CurrentDirUnits * (Mathf.PI / 4f), _driver.ElevationDegrees * Mathf.Deg2Rad);
        }

        private float DrawnRollDegrees()
        {
            if (!_driverLooked) { _driver = GetComponent<MeshHullDriver>(); _driverLooked = true; }
            return _driver != null && _driver.isActiveAndEnabled ? _driver.AppliedRollDegrees : 0f;
        }

        /// <summary>
        /// The unit vector toward the camera in the frame a fitting's shift is written in (its own
        /// transform's: the hull's posed mesh frame, heading, rock and heave included), or zero for a
        /// renderer that is not a scene object. The scene camera looks along world +Z, so world −Z is
        /// toward it; a shift along this moves the fitting's depth and nothing on screen.
        /// </summary>
        static Vector3 TowardCamera(IHullPropRenderer fitting) =>
            fitting is Component c && c != null ? c.transform.InverseTransformDirection(Vector3.back) : Vector3.zero;

        /// <summary>The rig's side factor: port is −1 on the beam axis, starboard +1.</summary>
        public const int PortSide = -1;
        public const int StarboardSide = +1;

        /// <summary>
        /// The pose a column stands for, with the column's ROUNDING discarded for a working oar.
        ///
        /// <para><see cref="DoryOarMath.ColumnForOar"/> answers two questions at once — which state the
        /// oar is in, and (for a working one) which of eight cells the sprite path would draw. The mesh
        /// path wants only the first: the state selects between the rig's three named poses, and a
        /// working oar is posed from the continuous phase instead of the cell. Shipped and trailing are
        /// the rig's own fixed poses (<c>oarPose('resting')</c> / <c>('trailing')</c>), so they are the
        /// same on both paths by construction.</para>
        /// </summary>
        /// <summary>
        /// <b>Which column an oar draws, once the boat's ENGINE gets a say.</b> Under power the
        /// answer is <see cref="DoryOarMath.RestingColumn"/> — shipped, at once, with no grace to
        /// wait out — and otherwise it is <see cref="DoryOarMath.ColumnForOar"/>, unchanged and
        /// untouched.
        ///
        /// <para>That is the whole of "ship the oars when the motor runs" (§7.7): the shipped state
        /// already existed and is the rig's own <c>oarPose('resting')</c>, so this wires it rather
        /// than inventing a fourth state. Written as a pure static, like everything else this layer
        /// decides, so the rule is provable without a scene — and so the sprite path can borrow it
        /// unchanged the day a sprite hull ever wears both.</para>
        /// </summary>
        public static int ColumnForOar(bool motorRunning, bool thisOarWorking, float phase,
                                       bool otherOarWorking, float bothIdleSeconds,
                                       float restGraceSeconds, int strokeColumns)
            => motorRunning
                ? DoryOarMath.RestingColumn
                : DoryOarMath.ColumnForOar(thisOarWorking, phase, otherOarWorking, bothIdleSeconds,
                                           restGraceSeconds, strokeColumns);

        public static DoryOarMeshPose.Pose PoseFor(int column, float phase)
        {
            if (column == DoryOarMath.RestingColumn) return DoryOarMeshPose.Resting;
            if (column == DoryOarMath.TrailingColumn) return DoryOarMeshPose.Trailing;
            return DoryOarMeshPose.Row(phase / DoryOarMath.StrokeColumns);
        }
    }
}
