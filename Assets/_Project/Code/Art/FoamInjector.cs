using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// Drop this on a hull and it churns the advected foam buffer (ADR 0027 #6) where it works
    /// against the water. It is the item's INJECTION seam, and it reads BOTH components of
    /// hull-vs-water relative motion:
    ///
    /// <list type="number">
    /// <item><b>Horizontal</b> — speed through the water (world velocity minus the tidal current, so
    /// a boat drifting WITH the stream churns nothing while a boat holding station against it
    /// does). The classic wake case.</item>
    /// <item><b>Vertical</b> — the hull's heave RATE relative to the local wave surface. This is the
    /// one nothing served before, and it is why the owner moved this item forward from the fleet era
    /// (2026-08-01): <i>"The hull doesn't create realistic foam when bobbing etc."</i> A dory at her
    /// mooring in a chop has zero speed and should still churn.</item>
    /// </list>
    ///
    /// <para><b>How the bob signal is obtained, stated plainly.</b> A hull that tracked the surface
    /// perfectly would displace nothing and churn nothing — the churn IS the hull's inertia losing
    /// the race with the wave face. So this samples the same displaced sea the ride already samples
    /// (<c>WaveFieldAnimator</c> + <see cref="ShoreFadeMath.DisplacedHeight"/>, through the
    /// <see cref="DisplacedSea"/> Core seam, at the surface's own <c>FreqScale</c> so it reads the sea
    /// as DRAWN) and models the hull's response as a first-order lag,
    /// <see cref="FoamBuffer.FollowSurface"/>. <b>It never writes anything back to Boats</b> — no
    /// force, no pose, no heave — and it holds no reference to a boat class at all, so a buoy, a raft
    /// or a swimmer can carry one later without touching this file. Setting
    /// <c>hullResponseSeconds</c> to 0 makes the hull track the surface exactly and the bob channel
    /// falls silent, which is a real off switch rather than an approximation of one.</para>
    ///
    /// <para><b>Zero cost when idle.</b> Off water (the hull hauled out, or over dry ground at low
    /// tide) it unregisters, so <see cref="FoamInjectionRegistry.Count"/> falls to 0 and
    /// <see cref="IsoFacetHullFeature"/> records no pass at all. Disabled likewise.</para>
    ///
    /// <para><b>Presentation only</b> (rule 5): it reads the sim, feeds no sim, and saves nothing.
    /// Everything downstream is accumulated visual state — see <see cref="FoamBuffer"/>'s
    /// determinism-boundary note.</para>
    ///
    /// <para>ℹ️ This does NOT replace <c>BoatWakeEmitter</c>. The emitter's pooled sprite trail is the
    /// young, bright churn right at the stern; the buffer is the mark left on the sea that persists
    /// and drifts downwind after the boat has gone, plus the bobbing case the emitter has no signal
    /// for. They add.</para>
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Hidden Harbours/Art/Foam Injector (advected foam buffer)")]
    [DefaultExecutionOrder(30)]
    public sealed class FoamInjector : MonoBehaviour, IVesselWayListener
    {
        private IHullWakePoseSource _wakePoseSource;
        private Rigidbody2D _hullBody;
        private VesselWay _way = VesselWay.UnderWay;

        public void OnVesselWayChanged(VesselWay way) => _way = way;
        // Plan-driven boats have no body. A posed stern also moves with pitch,
        // heave and water displacement, even when the prop has stopped.
        private IWakeSource PlannedWake()
        {
            for (int i = 0; i < WakeSources.Count; ++i)
            {
                var source = WakeSources.At(i);
                if (source.WakeRoot && transform.IsChildOf(source.WakeRoot)) return source;
            }
            return null;
        }

        internal static float WayShare(Vector2 velocity, float knee)
            => Mathf.Clamp01(velocity.magnitude / Mathf.Max(knee, Mathf.Epsilon));

        private Vector2 _wakeHeading = Vector2.up;

        /// <summary>Water-frame point used for this frame's newly deposited foam: the drawn transom with
        /// the water's drawing lift inverted, so the water draws the deposit under the drawn stern.</summary>
        public Vector2 EmissionStern => SternWorld(out _);
        public Vector2 EmissionHeading => _wakeHeading;
        [Header("Master")]
        [Tooltip("This hull's contribution scale. 0 = it churns nothing (but still costs its slot — " +
                 "disable the component instead to give the slot back).")]
        [Range(0f, 4f)] [SerializeField] private float _strength = 1f;

        [Tooltip("How much foam a fully-churning hull lays per SECOND (0..1 of a cell's capacity). " +
                 "dt-scaled, so the deposit is frame-rate independent.")]
        [Range(0.1f, 10f)] [SerializeField] private float _depositPerSecond = 2.5f;

        [Tooltip("Half-width of the churned band, metres. Roughly the hull's beam — a dory wants " +
                 "~0.9, a coastal packet several times that.")]
        [Min(0.05f)] [SerializeField] private float _radiusMeters = 0.9f;

        [Tooltip("Metres from the hull's ORIGIN back to her transom, where the churn is actually shed. " +
                 "0 lays the trail at the origin — amidships — which is the owner's 2026-09-04 defect: " +
                 "\"the foam seem to come from the cetnre of a boat when turning and not accuratly from " +
                 "the stern\". On a turn the centre traces a tighter arc than the transom, so the trail " +
                 "springs from her middle. Configured from the hull def by the presentation service; a " +
                 "hull whose stern has never been measured keeps 0 and is unchanged (absence is data).")]
        [Min(0f)] [SerializeField] private float _sternOffsetMeters;

        [Tooltip("The elevation the hull's art was baked at, degrees. The stern is a distance ON THE " +
                 "WATER, and a 3/4 camera draws that distance shorter to the north than to the east — so " +
                 "the offset above is foreshortened exactly as the artwork is, or the trail would breathe " +
                 "toward and away from the transom as she turns. 90 = plan view = no foreshortening.")]
        [Range(1f, 90f)] [SerializeField] private float _bakeElevationDegrees = 90f;

        [Tooltip("Move further than this in ONE frame and it is treated as a teleport (a scene load, " +
                 "a respawn, a debug warp), not as way through the water: the history re-primes and " +
                 "nothing is laid. Without it a teleport paints one capsule of foam straight across " +
                 "the map. Well above any sailed frame step — the fastest hull at 60fps moves ~0.2 m.")]
        [Min(0.5f)] [SerializeField] private float _teleportMeters = 8f;

        [Header("Wake channel — speed through the water")]
        [Tooltip("Speed (m/s) at which the wake channel saturates. The dory's cruise, near enough.")]
        [Min(0.01f)] [SerializeField] private float _wakeSpeedKnee = 3f;
        [Tooltip("Shaping exponent for speed. 1 = linear (a wake builds evenly with way).")]
        [Min(1f)] [SerializeField] private float _wakeExponent = 1f;
        [Tooltip("Moored hulls meet the tidal current but have no propulsive wake. A cubic response keeps " +
                 "a harbour stream below a solid foam deposit while retaining churn in strong flow.")]
        [Min(1f)] [SerializeField] private float _mooredWakeExponent = 3f;
        [Tooltip("Weight of the wake channel in the sum. 0 = bobbing only.")]
        [Range(0f, 2f)] [SerializeField] private float _wakeWeight = 1f;

        [Header("Dispersal — the trail widens and thins with age (PR 11b)")]
        [Tooltip("HOW FAST THE CHURN SPREADS ABEAM, as a fraction of the Kelvin slope — the " +
                 "physical outer limit a hull's disturbance can spread at (tan 19.5 degrees per " +
                 "metre of track). The churn inside the arms spreads slower, so this is below 1. " +
                 "0 IS THE PASSTHROUGH: no dispersal, and this hull lays exactly the trail PR 11a " +
                 "shipped, bit for bit. The owner, 2026-09-06: \"the foam always stays to the " +
                 "original foam path, it doesnt widen over time and fade away.\"")]
        [Range(0f, 1f)] [SerializeField] private float _spreadKelvinFraction = 0.8f;
        // This frame's fan: _spreadKelvinFraction, or 0 while hull waves retire the fan. The trail's
        // sample step (TrailStepMeters) keeps the serialized dial, so toggling never re-cuts the track.
        private float _fanNow = 0.8f;

        [Tooltip("THE ENVELOPE the churn spreads to, in multiples of the band's own half-width — " +
                 "where the widening band's outer taper reaches exactly zero, and therefore how far " +
                 "astern the dispersal keeps working. A multiple rather than metres so a dory and a " +
                 "tanker disperse alike (rule 6). 1 = no dispersal, same as a spread of 0.\n\n" +
                 "Its ceiling is not taste: the buffer is 8 bits per channel, and a deposit thinner " +
                 "than half a code is rounded away entirely. See docs/design/water-rendering.md " +
                 "section 35 for where that floor lands.")]
        [Range(1f, 6f)] [SerializeField] private float _spreadEnvelopeHalfBeams = 2.5f;

        [Header("Bob channel — the owner's ask (hull vs wave surface)")]
        [Tooltip("The hull's vertical INERTIA: the time constant of its lag behind the wave surface. " +
                 "0 = the hull tracks the surface exactly and never slaps, so this channel goes " +
                 "silent. The default matches BoatWaveMotion's own motion smoothing.")]
        [Min(0f)] [SerializeField] private float _hullResponseSeconds = 0.2f;
        [Tooltip("Relative vertical speed (m/s) at which the bob channel saturates.")]
        [Min(0.01f)] [SerializeField] private float _slapRateKnee = 0.5f;
        [Tooltip("Shaping exponent for the bob. ABOVE 1 on purpose: a hard slap must churn " +
                 "disproportionately more than a gentle rise-and-fall, which is a super-linear curve, " +
                 "not a steeper straight line.")]
        [Min(1f)] [SerializeField] private float _slapExponent = 2.5f;
        [Tooltip("Weight of the bob channel in the sum. 0 = wake only (today's behaviour).")]
        [Range(0f, 2f)] [SerializeField] private float _slapWeight = 1f;

        // The injector's own eased view of the shared field — the SeaweedPresenter / BoatWakeEmitter
        // pattern (each floater owns one; they all read the same GameServices settings, so they agree).
        private readonly WaveFieldAnimator _animator = new WaveFieldAnimator();

        private bool _registered;
        private bool _primed;
        private float _bowRipple;
        private Vector2 _previousPosition;

        // ---- the whole hull (HullContactFoam) --------------------------------------------------------
        // The trail is shed from the end that trails, and the end and side she pushes through the water
        // foam too. One capsule a frame is all a hull has, so the contact stamps take turns with the
        // trail's: what a stamp is owed while it waits is carried (seconds for a contact stamp, amount for
        // the trail), so the foam laid per second does not depend on whose turn it is.
        private bool _trailFromBow;
        private bool _requiresGroundMotion;
        private bool _hasPose;

        // ---- the waves she makes (HullWaves) -------------------------------------------------------
        // Two chains of wave sources: one laid at the end she trails from (her stern, making way
        // ahead), one at the end she drives into the water. Each keeps only where and when it last
        // looked; the sources themselves live in the shared field on the Core seam.
        private HullWaveChain _waveTrail;
        private HullWaveChain _waveLead;
        // Whether she is rowed (the Core seam the Boats lane answers, rule 4): rowed, her rings stay the
        // owner's approved soft arcs; otherwise she lays the V (owner 11-21). Found once and kept; while
        // nothing answers it is looked for again every RowedLookFrames (the oars may be bolted on after her).
        private IRowedHull _rowed;
        private int _nextRowedLook;
        private const int RowedLookFrames = 30;
        private Vector2 _poseDrawnStern;
        private Vector2 _previousStern;
        private Vector2 _previousHeading = Vector2.up;
        private Vector2 _trailFrom;
        private float _trailOwed;
        private float _trailOwedVigour;
        private float _leadSeconds;
        private float _sideSeconds;
        private int _turn;
        // Which flank's arm of her bow wave the next lead stamp lays (HullContactFoam.Lead): the two take turns.
        private bool _leadStarboard;
        /// <summary>The longest a waiting stamp is owed for, seconds: a hitch never lands as one slab.</summary>
        private const float MaxOwedSeconds = 0.25f;

        /// <summary>Whether her trail is being shed from the bow (she is making way astern).</summary>
        public bool TrailFromBow => _trailFromBow;
        private double _previousGameSeconds;
        private float _hullY;
        private float _surfaceY;
        private float _previousHullY;
        private float _previousSurfaceY;

        private FoamInjection _pending;
        // Identifies the capsule returned by TryTakeInjection, including when a bow stamp takes the trail's turn.
        internal bool PendingIsContact { get; private set; }
        private bool _hasPending;
        private int _pendingFrame = -1;

        // ---- the transom's recent TRACK, which is what the dispersal edge rides ----------------
        // A ring of positions stamped at a fixed distance apart, plus the clock reading at each, so
        // the six nodes the shader is given can be resampled at equal ARC LENGTH astern. Distance,
        // not time: the edge's law is a slope, so its reach is the same at any speed and the spacing
        // can be a constant. Allocation-free and fixed size (rule 7); cleared on a teleport with the
        // rest of the history, because a track that jumps is not a track.
        private const int TrailCapacity = 64;
        private readonly Vector2[] _trailPos = new Vector2[TrailCapacity];
        private readonly float[] _trailTime = new float[TrailCapacity];
        private int _trailCount;
        private int _trailNewest;
        private float _elapsed;

        /// <summary>The churned band's half-width (m) — read by the feature when it packs the slot.</summary>
        public float RadiusMeters => Mathf.Max(0.05f, _radiusMeters);

        /// <summary>
        /// Set the churned band's half-width from the hull that carries it.
        /// <see cref="IsoFacetHullPresentationService"/> calls this with the def's
        /// <c>WatertightHalfBeamMeters</c> when it fits an injector to a mesh hull, so the band is the
        /// hull's own beam rather than a constant repeated per boat (rule 6). Floored, so a bad number
        /// degrades to a thin ribbon rather than to a divide.
        /// </summary>
        public void ConfigureRadius(float halfBeamMeters)
        {
            _radiusMeters = Mathf.Max(0.05f, halfBeamMeters);
        }

        /// <summary>
        /// Where this hull sheds her churn: <paramref name="sternOffsetMeters"/> back from the origin along
        /// her heading, projected at <paramref name="bakeElevationDegrees"/>. Configured from the hull def
        /// the same way the radius is — Art must not reach into Boats for a hull's geometry (rule 4), so
        /// the number arrives as data.
        /// </summary>
        public void ConfigureStern(float sternOffsetMeters, float bakeElevationDegrees, bool requiresGroundMotion = false)
        {
            _requiresGroundMotion = requiresGroundMotion;
            _sternOffsetMeters = Mathf.Max(0f, sternOffsetMeters);
            _bakeElevationDegrees = Mathf.Clamp(bakeElevationDegrees, 1f, 90f);
            _wakePoseSource = null;
            _primed = false;
            _rowed = null;
            _nextRowedLook = 0;
        }

        /// <summary>
        /// The point the trail is laid at this frame: her TRANSOM, in world space.
        ///
        /// <para>The offset is foreshortened in Y by <c>sin(bakeElevation)</c> — the same projection the
        /// hull art itself is drawn under. Without it the anchor would sit the full distance astern when
        /// she heads east and too far astern when she heads north, and the gap between hull and foam would
        /// open and close through every turn. (The plume anchor paid for this lesson already: "not even
        /// connected to it and way off to the stern".)</para>
        ///
        /// <para>At <c>_sternOffsetMeters</c> 0 this returns <c>transform.position</c> exactly, which is
        /// the shipped behaviour for any hull whose stern has not been measured.</para>
        ///
        /// <para>⭐ TWO FRAMES (way A, the owner's ruling of 2026-09-23, #875). The water draws a deposit
        /// at its ground point plus the surface's drawing lift, and the water has NO tide term
        /// (<c>HiddenHarboursWater.shader</c>, <c>vertDisplaced</c>). So the point returned, where the foam
        /// is LAID and therefore where it DRAWS, is the drawn transom with that lift inverted: the water
        /// draws it at <c>pose.DrawnStern</c>. <paramref name="trueStern"/> is the same inversion taken
        /// from the drawn transom LESS the tide's rise, her true plan-frame stern, for everything that asks
        /// about the sea or the ground UNDER the hull. Laying the foam at that true stern drew it a whole
        /// tide's rise off her track on an east or west leg (Gate B: +1.16 m at 11:00, L02 and L03).</para>
        /// </summary>
        private Vector2 SternWorld(out Vector2 trueStern)
        {
            if (_wakePoseSource == null) _wakePoseSource = GetComponentInParent<IHullWakePoseSource>();
            if (_hullBody == null) _hullBody = GetComponentInParent<Rigidbody2D>();
            if (_wakePoseSource != null && _wakePoseSource.TryGetWakePose(out HullWakePose pose))
            {
                _wakeHeading = pose.Heading;
                _hasPose = true;
                _poseDrawnStern = pose.DrawnStern;
                Vector2 laid = BelowSurfaceLift(pose.DrawnStern);
                trueStern = pose.TideRise == 0f
                    ? laid : BelowSurfaceLift(pose.DrawnStern - Vector2.up * pose.TideRise);
                return laid;
            }
            _wakeHeading = transform.up;
            _hasPose = false;
            trueStern = FoamBuffer.SternWorld(transform.position, _wakeHeading,
                                              _sternOffsetMeters, _bakeElevationDegrees);
            return trueStern;
        }

        /// <summary>
        /// Where foam is laid so the water draws it at a point of her hull: <paramref name="local"/> is in
        /// her own plan frame (x to starboard, y toward the bow, metres from her centre, which sits one
        /// stern offset ahead of her transom). Same two steps as her transom: projected the way her art is
        /// drawn, then the surface's drawing lift inverted (way A).
        /// </summary>
        private Vector2 HullPointLaid(Vector2 local)
        {
            if (!_hasPose)
                return HullContactFoam.ToDrawn(transform.position, _wakeHeading, local, _bakeElevationDegrees);
            Vector2 centre = WakeRootMath.ProjectAlongHeading(_poseDrawnStern, _wakeHeading,
                                                              _sternOffsetMeters, _bakeElevationDegrees);
            return BelowSurfaceLift(HullContactFoam.ToDrawn(centre, _wakeHeading, local, _bakeElevationDegrees));
        }

        /// <summary>The ground point the water draws at <paramref name="drawn"/>. Also used for the small
        /// deposits (<see cref="HiddenHarbours.Core.FoamSplashes"/>), so an oar's foam lands where it is seen.</summary>
        internal static Vector2 BelowSurfaceLift(Vector2 drawn)
        {
            Vector2 at = drawn;
            // Invert the surface's drawing lift at birth, so it is not added twice.
            // History is never reprojected when the hull turns or rocks: a deposit keeps the rise of
            // its birth.
            for (int i = 0; i < 3; i++) at = drawn - Vector2.up * SurfaceLift(at);
            return at;
        }

        private static float SurfaceLift(Vector2 at)
        {
            if (!DisplacedSea.TryGet(out DisplacedSeaState sea)) return 0f;
            var field = WaveFieldBridge.ReadPublishedField();
            float height = WaveFieldBridge.ShaderTwinSample(at, in field, sea.FreqScale,
                GameServices.FetchAt(at)).Height;
            float level = GameServices.Environment != null && GameServices.Clock != null
                ? GameServices.Environment.WaterLevelAt(GameServices.Clock.TotalSeconds) : 0f;
            float bed = GameServices.TidalTerrain != null ? GameServices.TidalTerrain.ElevationAt(at) : float.NegativeInfinity;
            return ShoreFadeMath.DisplacedHeight(height, level - bed, sea.ShoreFadeBandMeters, sea.Exaggeration);
        }

        private void OnEnable()
        {
            _way = GetComponentInParent<IVesselWay>()?.Way ?? VesselWay.UnderWay;
            _primed = false;
            _hasPending = false;
            _pendingFrame = -1;
            _trailCount = 0;
            _elapsed = 0f;
        }

        private void OnDisable()
        {
            Leave();
            _primed = false;
            _hasPending = false;
            _pendingFrame = -1;
            _trailCount = 0;
        }

        // LateUpdate: after physics has moved the boat and after BoatWaveMotion has run, so the
        // position this reads is the one the frame actually drew.
        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            // ⚠️ The TRANSOM, not the origin. This one line is half of the owner's 2026-09-04 defect:
            // the churn is shed where the hull leaves the water, and on a turn her centre and her transom
            // trace different arcs.
            // ⭐ TWO FRAMES (way A, 2026-09-23, #875). `position` is where the foam DRAWS, laid under the
            // drawn stern: the trail, the dispersal edge, the swept capsule, the teleport check and the
            // stern wave's root all follow it. `trueStern` is where she actually is, the tide's rise taken
            // back out: what asks about the sea or the ground UNDER her (the depth gate, the sea she rides)
            // reads it, never the drawn point.
            Vector2 stern = SternWorld(out Vector2 trueStern);

            var env = GameServices.Environment;
            IGameClock clock = GameServices.Clock;
            ITidalTerrain terrain = GameServices.TidalTerrain;
            if (env == null || clock == null || terrain == null)
            {
                Leave();
                _primed = false;
                return;
            }

            double now = clock.FlowSeconds;
            // A clock seek changes the sampled wave phase instantly; it is not a physical slap.
            double expectedStep = WallFrame.DeltaSeconds * Mathf.Max(0f, clock.TimeScale);
            bool clockSeek = _primed && (now < _previousGameSeconds ||
                now - _previousGameSeconds > expectedStep + 1.0);
            _previousGameSeconds = now;
            // The game's one depth rule, computed from Core directly (Art cannot reach Boats'
            // BoatCrossing, and must not — rule 4).
            float depth = TidalExposure.WaterDepth(env.WaterLevelAt(clock.TotalSeconds), terrain.ElevationAt(trueStern));
            if (depth <= 0f)
            {
                // Off the water: hauled out, or over ground that has bared on the ebb. Give the slot
                // back so a scene whose only injector is ashore records no pass at all.
                Leave();
                _primed = false;
                return;
            }
            Join();

            // ---- the sea this hull rides, sampled as the surface DRAWS it -------------------------
            EnvironmentSample sample = LocalWeather.ShadeSurface(env.Sample());   // a local storm that asks for it included
            WaveFieldSettings field = GameServices.WaveField;
            WaveFieldAnimatorSettings smoothing = GameServices.WaveFieldAnimator;
            if (clockSeek) _animator.Reset();
            _animator.Tick(dt, WaveFieldAnimator.HourTimeSeconds, WaveFieldAnimator.GameTimeSeconds,
                           sample.WindVector, sample.SeaState01, in field, in smoothing);

            float exaggeration = 1f;
            float bandMeters = 0f;
            float freqScale = 1f;
            if (DisplacedSea.TryGet(out DisplacedSeaState sea))
            {
                exaggeration = sea.Exaggeration;
                bandMeters = sea.ShoreFadeBandMeters;
                // ⚠️ The DRAWN sea's wavelengths, not the raw field's. Sampling at scale 1 while the
                // surface draws at 2.8 reads a different wave entirely — the documented
                // _OceanSwellScale defect class (see DisplacedSeaState.FreqScale).
                freqScale = sea.FreqScale;
            }
            Vector2 samplePos = freqScale == 1f ? trueStern : trueStern * freqScale;
            float rawHeight = _animator.Sample(samplePos, GameServices.FetchAt(trueStern)).Height;
            float surfaceY = ShoreFadeMath.DisplacedHeight(rawHeight, depth, bandMeters, exaggeration);

            // ---- her way through the water, in her own frame ----------------------------------------
            // Speed THROUGH THE WATER, not over the ground: a boat carried along by the stream is
            // stationary relative to the water she floats on and leaves no wake in it.
            // Rendered heave/pitch move the anchor but are not forward drive through water.
            // A moored visual moves with tide and waves; that movement is not travel.
            Vector2 heading = _wakeHeading.sqrMagnitude > 1e-8f ? _wakeHeading.normalized : Vector2.up;
            var plan = _hullBody == null ? PlannedWake() : null;
            float way = plan == null ? 1f : WayShare(plan.WakeVelocity, _wakeSpeedKnee);
            // A following stream can overtake a slow hull. For boats that
            // require ground motion, fade the trail as she stops and require
            // actual sternway as well as reverse flow to swap its ends.
            bool checkMotion = _requiresGroundMotion && _hullBody != null && _way != VesselWay.Moored;
            bool canTrailFromBow = !checkMotion;
            Vector2 through = Vector2.zero;
            float yawRate = 0f;
            if (_primed && dt > 0f && _way != VesselWay.Moored)
            {
                Vector2 overGround = _hullBody != null
                    ? _hullBody.linearVelocity : plan != null ? plan.WakeVelocity : (stern - _previousStern) / dt;
                through = overGround - sample.CurrentVector;
                if (checkMotion)
                {
                    way = WayShare(overGround, sample.CurrentVector.magnitude);
                    canTrailFromBow = Vector2.Dot(overGround, heading) < 0f;
                }
                if (plan != null) through = Vector2.ClampMagnitude(through, overGround.magnitude);
                yawRate = Vector2.SignedAngle(_previousHeading, heading) * Mathf.Deg2Rad / dt;
            }
            _previousStern = stern;
            _previousHeading = heading;
            float surge = Vector2.Dot(through, heading);
            float sway = Vector2.Dot(through, new Vector2(heading.y, -heading.x));
            HullFoamSettings hullFoam = GameServices.HullFoam;
            float halfLength = _sternOffsetMeters;
            // Freeze the last rendered ripple with the surface on pause. A clock
            // seek or a mooring takes it away even if the water has not ticked yet.
            if (!_primed || clockSeek || _way == VesselWay.Moored) _bowRipple = 0f;
            else if (dt > 0f) _bowRipple = hullFoam.BowRipple(surge);
            PublishFootprint(halfLength, in hullFoam, sample.SeaState01);
            // While the water draws her real waves, her trail foam thins and its fan is not laid, so
            // the waves behind her show (HullWaveSettings: TrailFoamShare, RetireFoamFan).
            // A short hull (a rowed dory) lays a thinner share still (HullWaveSettings.SmallHullTrailFoamShare).
            // A hull under motor or sail lays MotorVTrailFoamScale of that, so her bow's V reads over her stern.
            HullWaveSettings hullWaves = GameServices.HullWaves;
            float strength = Mathf.Max(HullWaveMath.TrailFoamStrength(
                _strength, _way != VesselWay.Moored, HullLengthMetres, !IsRowed(), in hullWaves), 0f);
            // The plan owns the wake, including the stop. Do not switch back
            // to full-strength stern slap as she makes fast. Unscripted moorings
            // retain their independent current and heave response.
            strength *= way;
            bool sailing = hullWaves.SailTrailWidth > 0f && hullWaves.SailTrailWidth < 1f && hullWaves.MotorVTrailCover > 0f
                           && _hullBody != null && HullsUnderSail.Contains(_hullBody.gameObject);
            _fanNow = sailing ? 0f : HullWaveMath.FoamFanFraction(_spreadKelvinFraction, _way != VesselWay.Moored && !IsRowed(), in hullWaves);

            // The trail is shed from the end that TRAILS: the bow, when she makes way astern (the owner,
            // 2026-11-02: it "looks off when going in reverse"). A swap of ends is a jump of the anchor,
            // so it starts the trail again exactly as a teleport does.
            bool fromBow = canTrailFromBow && halfLength > 0f && HullContactFoam.TrailFromBow(surge, _trailFromBow, in hullFoam);
            bool swappedEnds = _primed && fromBow != _trailFromBow;
            _trailFromBow = fromBow;
            Vector2 position = fromBow ? HullPointLaid(new Vector2(0f, halfLength)) : stern;

            // A teleport is not way through the water. Re-prime rather than laying one capsule of
            // foam straight across the map (scene load, respawn, a debug warp).
            bool teleported = _primed &&
                              (position - _previousPosition).sqrMagnitude >
                              _teleportMeters * _teleportMeters;

            if (way <= 0f || !_primed || teleported || swappedEnds || clockSeek || dt <= 0f)
            {
                // First tick after (re)entering the water: seed the history so the hull does not
                // register a phantom slap from a standing start, and lay nothing this frame.
                _previousPosition = position;
                _trailFrom = position;
                _trailOwed = 0f;
                _trailOwedVigour = 0f;
                _leadSeconds = 0f;
                _sideSeconds = 0f;
                _surfaceY = surfaceY;
                _hullY = surfaceY;
                _previousSurfaceY = surfaceY;
                _previousHullY = surfaceY;
                _primed = true;
                _hasPending = false;
                // A track that jumps is not a track: the dispersal edge would ride a chord across
                // the map. Start it again from where she actually is.
                _trailCount = 0;
                AppendTrail(position);
                // She has no way through the water this frame that anything could measure, so she
                // draws no stern wave — and saying so explicitly is what stops one frame of train
                // standing at the position she jumped FROM.
                //
                // ⚠️ A STOPPED CLOCK IS NOT THAT CASE. dt == 0 is the acceptance fixture's shutter
                // (Time.timeScale = 0 freezes the sea so a plate can be exposed) and a paused game;
                // the sea is being held still deliberately, and the wake must hold with it. So the
                // slot keeps what it already has whenever the only reason we are here is dt.
                if (dt > 0f) PublishWakeLift(position, 0f, 0f);
                _waveTrail.Reset();
                _waveLead.Reset();
                return;
            }

            _elapsed += dt;
            _previousSurfaceY = _surfaceY;
            _previousHullY = _hullY;
            _surfaceY = surfaceY;
            _hullY = FoamBuffer.FollowSurface(_previousHullY, surfaceY, _hullResponseSeconds, dt);

            // ---- the two motion channels ----------------------------------------------------------
            // (Her way through the water is taken above, where the trailing end is chosen.)
            float wakeExponent = _way == VesselWay.Moored ? _mooredWakeExponent : _wakeExponent;
            // A moored hull makes no way of her own, so she has no leading end and no swept side; but the
            // stream still runs past her, and that is the speed her trail and her wave train are gated on.
            float horizontalSpeed = _way == VesselWay.Moored ? sample.CurrentVector.magnitude : through.magnitude;
            float verticalRate = FoamBuffer.RelativeHeaveRate(_surfaceY, _hullY,
                                                              _previousSurfaceY, _previousHullY, dt);

            float rate01 = FoamBuffer.Injection01(horizontalSpeed, verticalRate,
                                                  _wakeSpeedKnee, wakeExponent, _wakeWeight,
                                                  _slapRateKnee, _slapExponent, _slapWeight);
            // A hull under motor making way at harbour speed still stirs a little water at her stern
            // (HullWaveSettings.MotorVSlowTrail); at speed, and at rest, this is the rate above unchanged.
            bool slowTrail = _way != VesselWay.Moored && !IsRowed();
            if (slowTrail) rate01 = HullWaveMath.MotorSlowTrail01(rate01, horizontalSpeed, in hullWaves);
            float amount = rate01 * Mathf.Max(_depositPerSecond, 0f) * dt * strength;
            // The FRESHNESS mark (the buffer's age channel) is the dt-INDEPENDENT rate, scaled by this
            // hull's own contribution dial but never by the frame's dt — a clock reset, not a deposit.
            float vigour = Mathf.Clamp01(rate01 * strength);
            // Under motor or sail her trail is laid by the metre, not by the second: a fast hull leaves as full a
            // churn astern as a slow one (HullWaveSettings.MotorVTrailCover).
            bool byTheMetre = slowTrail && hullWaves.Enabled && hullWaves.MotorVTrailCover > 0f;
            if (byTheMetre)
            {
                float churned = HullWaveMath.MotorTrailRadius(HullWaveMath.TrailFoamRadius(RadiusMeters, true, in hullWaves), horizontalSpeed, in hullWaves);
                if (sailing) churned *= hullWaves.SailTrailWidth;
                amount = HullWaveMath.MotorTrailDeposit(rate01, horizontalSpeed * dt, churned, in hullWaves) * Mathf.Max(_strength, 0f) * way;
                if (!sailing) amount *= HullWaveMath.SmallHullTrailShare(HullLengthMetres, in hullWaves);
                vigour = Mathf.Clamp01(rate01 * _strength * way);
            }

            // ---- the DISPERSAL (PR 11b) ---------------------------------------------------------
            // The share of this hull's churn that leaves her band is taken OUT of the stamp above and
            // handed to the widening edge, so the two together lay exactly what PR 11a laid. The
            // share is DERIVED from the envelope (FoamBuffer.DispersingShare), never dialled — which
            // is also why a spread of 0 leaves the line above untouched, bit for bit.
            AppendTrail(position);
            // ⚠️ Only the churn she makes by MAKING WAY forms a trail that disperses astern. A hull
            // slapping at anchor churns IN PLACE, and the edge's whole premise — that it lays the
            // envelope once, as its rim sweeps past a parcel — needs the rim to be moving: with no way
            // on, the rim stands still and the same ring is painted into the same water every frame
            // until it saturates. So the edge is fed the WAKE channel alone, and the share is taken
            // out of only that part of the stamp, which keeps the two conserved against each other at
            // any mix of the two channels. At rest the bob channel's churn is untouched.
            float wakeShape = FoamBuffer.Shape01(horizontalSpeed, _wakeSpeedKnee, wakeExponent)
                              * Mathf.Max(_wakeWeight, 0f);
            if (slowTrail) wakeShape = HullWaveMath.MotorSlowTrail01(wakeShape, horizontalSpeed, in hullWaves);
            float wake01 = Mathf.Min(rate01, wakeShape);
            float depositRate = byTheMetre ? (rate01 > 1e-6f ? amount / dt * (wake01 / rate01) : 0f)
                                           : wake01 * Mathf.Max(_depositPerSecond, 0f) * strength;
            FoamDispersal dispersal = BuildDispersal(position, depositRate, horizontalSpeed, dt,
                                                     out float share);
            if (share > 0f && rate01 > 1e-6f) amount *= 1f - share * (wake01 / rate01);

            // ---- THE WHOLE HULL (the owner, 2026-11-02) ------------------------------------------
            // The end she drives into the water and the side she pushes through it foam too. A hull
            // has one capsule a frame, so on its turn a contact stamp takes the frame and the trail's
            // amount is owed to the trail's next capsule, which spans both frames: nothing is lost and
            // nothing is laid twice. With no contact (at rest, or the weights at 0) every frame is the
            // trail's and this is the capsule the game laid before.
            float halfBeam = RadiusMeters;
            HullContactFoam.Stamp lead = HullContactFoam.Lead(surge, halfLength, halfBeam, in hullFoam, _leadStarboard);
            HullContactFoam.Stamp side = HullContactFoam.Side(sway, yawRate, halfLength, halfBeam, in hullFoam);
            _leadSeconds = lead.IsActive ? Mathf.Min(_leadSeconds + dt, MaxOwedSeconds) : 0f;
            _sideSeconds = side.IsActive ? Mathf.Min(_sideSeconds + dt, MaxOwedSeconds) : 0f;
            _turn = lead.IsActive || side.IsActive ? (_turn + 1) & 3 : 0;
            // Turns: trail, one contact stamp, trail, the other. A stamp with nothing to lay hands its
            // turn to the other, so a hull running dead straight alternates trail and bow.
            bool contactTurn = (_turn & 1) == 1;
            bool leadTurn = contactTurn && (lead.IsActive && (_turn == 1 || !side.IsActive));
            bool sideTurn = contactTurn && !leadTurn && side.IsActive;

            PendingIsContact = leadTurn || sideTurn;
            if (PendingIsContact)
            {
                HullContactFoam.Stamp stamp = leadTurn ? lead : side;
                float seconds = leadTurn ? _leadSeconds : _sideSeconds;
                // The owed lead time goes to whichever arm lays it, so the two arms share it and the bow
                // lays what one bar across her did.
                if (leadTurn) { _leadSeconds = 0f; _leadStarboard = !_leadStarboard; } else _sideSeconds = 0f;
                float perSecond = Mathf.Max(_depositPerSecond, 0f) * strength;
                float stampAmount = stamp.Rate01 * perSecond * seconds;
                _trailOwed += amount;
                _trailOwedVigour = Mathf.Max(_trailOwedVigour, vigour);
                _pending = new FoamInjection(HullPointLaid(stamp.From), HullPointLaid(stamp.To), stamp.Radius,
                                             Mathf.Clamp01(stampAmount),
                                             Mathf.Clamp01(stamp.Rate01 * strength), in dispersal);
                _hasPending = stampAmount > 1e-5f || dispersal.IsActive;
            }
            else
            {
                amount += _trailOwed;
                vigour = Mathf.Max(vigour, _trailOwedVigour);
                _trailOwed = 0f;
                _trailOwedVigour = 0f;
                // The capsule from the trail's last capsule to here — continuous at any frame rate.
                // While the water draws her waves, a broad hull's trail band is held to her prop wash,
                // so the waves beside it show (HullWaveSettings.TrailFoamMaxHalfWidthMetres).
                float radius = HullWaveMath.TrailFoamRadius(RadiusMeters, _way != VesselWay.Moored, in hullWaves);
                if (slowTrail) radius = HullWaveMath.MotorTrailRadius(radius, horizontalSpeed, in hullWaves);
                if (sailing) radius *= hullWaves.SailTrailWidth;
                _pending = new FoamInjection(_trailFrom, position, radius,
                                             Mathf.Clamp01(amount), vigour, in dispersal);
                _trailFrom = position;
                // The dispersal can outlive the stamp it was taken from: a gently-working hull whose
                // amount rounds toward nothing may still have a live edge, and dropping the injection
                // would drop that too.
                _hasPending = amount > 1e-5f || dispersal.IsActive;
            }
            _pendingFrame = Time.frameCount;

            // ---- THE WAKE LIFT (water PR F, register row 27) --------------------------------------
            // The owner, 2026-09-11: "i do want the wake to lift the water and create visual waves."
            // Same transom, same speed through the water, same gate the foam's wake channel rides —
            // the stern wave train is the DRAWN consequence of numbers this method already holds, and
            // it is published for the water shader's vertex stage alone.
            PublishWakeLift(position, WakeLiftMath.TransverseWavelength(horizontalSpeed), wake01);

            // ---- THE WAVES SHE MAKES (the owner, 2026-11-17: "real waves from boats, from the stern, i
            // also think the bow would cause wake waves") ------------------------------------------------
            // Moored she makes no way of her own, so she lays nothing.
            LayHullWaves(position, _way == VesselWay.Moored ? 0f : through.magnitude, through, now);

            _previousPosition = position;
        }

        /// <summary>
        /// This frame's deposit, or false if there is none. Read by the feature once per camera —
        /// deliberately NOT consumed, because a second camera rendering the same frame owns its own
        /// buffer and needs the same deposit. The frame stamp is what stops a stale deposit being
        /// re-applied on a frame this injector never ticked.
        /// </summary>
        internal bool TryTakeInjection(out FoamInjection injection)
        {
            injection = _pending;
            return _hasPending && _pendingFrame == Time.frameCount;
        }

        /// <summary>
        /// The distance between stored track samples, metres — the reach the edge can ever want,
        /// cut into 24. Constant at runtime (both dials are serialized), floored at two world cells
        /// so a sample can never land inside the one before it.
        /// </summary>
        private float TrailStepMeters()
        {
            float slope = FoamBuffer.SpreadSlope(_spreadKelvinFraction);
            float r0 = RadiusMeters;
            float wMax = r0 * Mathf.Max(1f, _spreadEnvelopeHalfBeams);
            float reach = slope > 0f ? (wMax - r0) / slope : 0f;
            return Mathf.Max(2f * FoamBuffer.CellSize, reach / 24f);
        }

        /// <summary>Stamp the transom's position onto the track once it has moved a whole step from
        /// the last stamp. The CURRENT position is always the polyline's head and is not stored, so
        /// node 0 is exact at every frame rate.</summary>
        private void AppendTrail(Vector2 position)
        {
            if (_trailCount > 0)
            {
                float step = TrailStepMeters();
                if ((position - _trailPos[_trailNewest]).sqrMagnitude < step * step) return;
                _trailNewest = (_trailNewest + 1) % TrailCapacity;
                if (_trailCount < TrailCapacity) _trailCount++;
            }
            else
            {
                _trailNewest = 0;
                _trailCount = 1;
            }
            _trailPos[_trailNewest] = position;
            _trailTime[_trailNewest] = _elapsed;
        }

        /// <summary>The i-th stored sample counting BACK from the newest (0 = newest).</summary>
        private Vector2 TrailPos(int back)
        {
            int i = _trailNewest - back;
            while (i < 0) i += TrailCapacity;
            return _trailPos[i];
        }

        private float TrailTime(int back)
        {
            int i = _trailNewest - back;
            while (i < 0) i += TrailCapacity;
            return _trailTime[i];
        }

        /// <summary>How much track is actually behind her, metres — measured from the live transom
        /// position back through every stored sample. A wake that has only just started is SHORT, and
        /// the dispersal is sized to what is there rather than to what it would like.</summary>
        private float TrailLength(Vector2 head)
        {
            float total = 0f;
            Vector2 prev = head;
            for (int i = 0; i < _trailCount; i++)
            {
                Vector2 next = TrailPos(i);
                total += (next - prev).magnitude;
                prev = next;
            }
            return total;
        }

        /// <summary>
        /// The point <paramref name="astern"/> metres back along the track, and how long ago she was
        /// there. Walks the polyline and interpolates within the segment it lands in; past the oldest
        /// sample it clamps, which only happens when the caller has already shortened the reach to
        /// <see cref="TrailLength"/>.
        /// </summary>
        private void SampleTrail(Vector2 head, float astern, out Vector2 point, out float ageSeconds)
        {
            point = head;
            ageSeconds = 0f;
            if (astern <= 0f) return;
            float walked = 0f;
            Vector2 prev = head;
            float prevTime = _elapsed;
            for (int i = 0; i < _trailCount; i++)
            {
                Vector2 next = TrailPos(i);
                float nextTime = TrailTime(i);
                float len = (next - prev).magnitude;
                if (len > 1e-6f && walked + len >= astern)
                {
                    float t = (astern - walked) / len;
                    point = Vector2.Lerp(prev, next, t);
                    ageSeconds = Mathf.Max(0f, _elapsed - Mathf.Lerp(prevTime, nextTime, t));
                    return;
                }
                walked += len;
                prev = next;
                prevTime = nextTime;
            }
            point = prev;
            ageSeconds = Mathf.Max(0f, _elapsed - prevTime);
        }

        /// <summary>
        /// This frame's dispersal edge, and the share of the churn it carries (0 when there is none,
        /// which is what keeps the stamp above bit-identical to PR 11a's).
        ///
        /// <para>The envelope is cut down to what her available track can reach, so the share, the
        /// envelope integral and the gain all describe the SAME annulus and conservation holds while
        /// a wake is still being born — not only once it is full length.</para>
        /// </summary>
        private FoamDispersal BuildDispersal(Vector2 head, float depositRate, float speed, float dt,
                                             out float share)
        {
            share = 0f;
            float slope = FoamBuffer.SpreadSlope(_fanNow);
            float r0 = RadiusMeters;
            if (slope <= 0f || depositRate <= 0f || dt <= 0f) return default;

            float wWanted = r0 * Mathf.Max(1f, _spreadEnvelopeHalfBeams);
            if (wWanted <= r0) return default;

            // A wake still being born has a short track, so the envelope is cut down to what she
            // can actually reach — the share, the envelope integral and the gain then all describe
            // the SAME annulus and conservation holds while she is getting under way, not only once
            // the trail is full length. Below a couple of cells there is no annulus to speak of.
            float reach = Mathf.Min((wWanted - r0) / slope, TrailLength(head));
            if (reach < 2f * FoamBuffer.CellSize) return default;
            float wMax = r0 + slope * reach;
            if (wMax <= r0) return default;

            share = FoamBuffer.DispersingShare(r0, wMax);
            if (share <= 0f) return default;

            // The edge advances at slope x speed; its soft width is floored on the world grid so it
            // can never fall between texels, and on its own advance so it cannot outrun itself. The
            // gain divides by it, so the frames a parcel spends under the sweeping edge SUM to the
            // envelope rather than to a multiple of it.
            float edgeWidth = FoamBuffer.EdgeWidth(FoamBuffer.EdgeSlope(_fanNow, r0, wMax) * speed, dt);
            float gain = FoamBuffer.EdgeGain(depositRate, r0, wMax, _fanNow, dt,
                                             edgeWidth);
            if (gain <= 0f) { share = 0f; return default; }

            const float span = FoamDispersal.Nodes - 1;
            SampleTrail(head, reach * (1f / span), out Vector2 n1, out _);
            SampleTrail(head, reach * (2f / span), out Vector2 n2, out _);
            SampleTrail(head, reach * (3f / span), out Vector2 n3, out _);
            SampleTrail(head, reach * (4f / span), out Vector2 n4, out _);
            SampleTrail(head, reach, out Vector2 n5, out float tailAge);

            float tailMark = FoamBuffer.AgeMark(tailAge, FoamInjectionRegistry.AgeHalfLifeSeconds);
            return new FoamDispersal(head, n1, n2, n3, n4, n5, r0, wMax, gain, edgeWidth, tailMark);
        }

        private void Join()
        {
            if (_registered) return;
            FoamInjectionRegistry.Register(this);
            _registered = true;
            // No lift slot is claimed here, on purpose: the registry packs them per frame from the hulls
            // that are actually making way, so joining the water reserves nothing (see PublishWakeLift).
        }

        /// <summary>Her length as her waves and her trail's share read it: twice her stern offset, or four
        /// churn radii for a hull with no offset set.</summary>
        private float HullLengthMetres => _sternOffsetMeters > 0f ? 2f * _sternOffsetMeters : 4f * RadiusMeters;

        /// <summary>
        /// Lay this frame's wave sources: one chain at the end she trails from, one at the end she
        /// drives into the water. Sized and timed by her length (twice her stern offset) and her speed
        /// through the water; owned by the object her body sits on (her controller's), so her own drawn
        /// ride never rises on them.
        /// </summary>
        private void LayHullWaves(Vector2 trailing, float speed, Vector2 through, double now)
        {
            HullWaveField field = HullWaves.Field;
            HullWaveSettings s = GameServices.HullWaves;
            if (field == null || !s.Enabled) return;
            // Rowed: no direction, her rings exactly as before. Otherwise her way through the water, so each
            // ring draws its piece of the arms of her V (HullWaveChain.Step, HullWaveSettings.MotorVShare); her
            // stern's waves are then kept under her bow's and her bow arm is laid as closely as her stern's
            // (MotorVSternShare, MotorVBowSourceShare; owner 11-21 second look).
            Vector2 travel = IsRowed() ? Vector2.zero : through;
            bool v = HullWaveMath.LaysV(travel, in s);
            float sternShare = v ? Mathf.Max(s.MotorVSternShare, 0f) : 1f;
            float bowSources = v ? s.MotorVBowSourceShare : s.BowSourceShare;
            float halfLength = _sternOffsetMeters;
            float length = HullLengthMetres;
            int owner = HullWaves.OwnerOf(_hullBody != null ? (Object)_hullBody.gameObject : gameObject);
            int budget = Mathf.Max(2, s.SourcesPerHull);
            int leadBudget = Mathf.Clamp(Mathf.RoundToInt(budget * Mathf.Clamp01(bowSources)), 0, budget - 1);
            _waveTrail.Step(field, trailing, now, speed, length, sternShare, budget - leadBudget, owner, travel, in s);
            if (leadBudget > 0 && halfLength > 0f && s.BowShare > 0f)
            {
                Vector2 leading = HullPointLaid(new Vector2(0f, _trailFromBow ? -halfLength : halfLength));
                _waveLead.Step(field, leading, now, speed, length, s.BowShare, leadBudget, owner, travel, in s);
            }
        }

        // The Core seam's answer, the hull's own (her oar layer sits on her root, above or beside this host).
        // Lookups are non-allocating; a found answer is kept until it is destroyed.
        private bool IsRowed()
        {
            if (_rowed is Object alive && alive == null) _rowed = null;   // destroyed (Unity null)
            if (_rowed == null && Time.frameCount >= _nextRowedLook)
            {
                _nextRowedLook = Time.frameCount + RowedLookFrames;
                _rowed = GetComponentInParent<IRowedHull>();
                if (_rowed is Object up && up == null) _rowed = null;
                if (_rowed == null)
                {
                    _rowed = GetComponentInChildren<IRowedHull>();
                    if (_rowed is Object down && down == null) _rowed = null;
                }
            }
            return _rowed != null && _rowed.IsRowed;
        }

        private void Leave()
        {
            _waveTrail.Reset();
            _waveLead.Reset();
            if (!_registered) return;
            FoamInjectionRegistry.Unregister(this);
            _registered = false;
            _hasPending = false;
            // Her stern wave comes off the sea inside Unregister — there is no per-hull slot to hand
            // back, and the clearing is the registry's invariant to keep, not a caller's to remember.
        }

        /// <summary>
        /// Hand this hull's stern wave train to the water shader's vertex stage (water PR F, register
        /// row 27). Every argument is a number the foam buffer already made this frame — the transom
        /// root, her speed through the water, her churned half-beam, her wake gate — so the lift adds
        /// no march, no history and no second field. She is given a slot in THIS frame's packing only
        /// if she is actually making way; a hull at rest is simply absent from it.
        ///
        /// <para>🔴 <b>DRAWN ONLY.</b> This is published for the water SHADER and read by nothing
        /// else. It is not on the <c>DisplacedSea</c> seam, so no hull, buoy, deck rider or seakeeping
        /// force can see it: whether other boats ride another's wash is a simulation change with its
        /// own PR and its own helm verdict (ADR 0018, one sea / one force path).</para>
        /// </summary>
        /// <summary>
        /// Hand her waterline to the water shader (<see cref="HullFootprintRegistry"/>), laid exactly as
        /// her foam is laid, so the sea's own foam can part round her. Every hull, moving or not: a moored
        /// boat sits in the lanes too. Ranked by distance from the camera, so the hulls in view keep the slots.
        /// </summary>
        private void PublishFootprint(float halfLength, in HullFoamSettings hullFoam, float sea01)
        {
            if (!(halfLength > 0f)) return;
            if (hullFoam.LaneClearMeters <= 0f && hullFoam.LaneClearSoftMeters <= 0f) return;
            Vector2 centre = HullPointLaid(Vector2.zero);
            Vector2 stem = HullPointLaid(new Vector2(0f, halfLength));
            Vector2 beam = HullPointLaid(new Vector2(RadiusMeters, 0f));
            Camera cam = Camera.main;
            float rank = cam != null ? ((Vector2)cam.transform.position - centre).sqrMagnitude : 0f;
            float rough = hullFoam.RoughContact(sea01);
            float scale = Mathf.Lerp(1f, hullFoam.RoughClearShare, rough);
            HullFootprintRegistry.Publish(centre, stem - centre, beam - centre,
                                          hullFoam.LaneClearMeters * scale, hullFoam.LaneClearSoftMeters * scale, rank, rough, _bowRipple);
        }

        private void PublishWakeLift(Vector2 root, float wavelengthMetres, float gate01)
        {
            // The same forward direction the stern offset is measured along, so the train's axis and
            // its root can never disagree about which way she is pointing.
            // Making way astern she trails her wave train off the bow, so the train's "ahead" is her stern.
            Vector2 heading = _trailFromBow ? -_wakeHeading : _wakeHeading;
            float mag = heading.magnitude;
            heading = mag > 1e-6f ? heading / mag : Vector2.up;
            // Her leading end as she is DRAWN (the same foreshortening the root took), measured along the
            // heading from the end she trails from, whichever that is.
            // Laid the way the root is laid (the same below-surface shift), or the two ends disagree by
            // that shift and the mound stands off her stem.
            Vector2 lead = HullPointLaid(new Vector2(0f, _trailFromBow ? -_sternOffsetMeters : _sternOffsetMeters));
            FoamInjectionRegistry.PublishWakeLift(root, heading, wavelengthMetres, RadiusMeters, gate01,
                                                  Mathf.Max(Vector2.Dot(lead - root, heading), 0f));
        }
    }
}
