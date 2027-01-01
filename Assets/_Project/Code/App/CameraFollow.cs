using UnityEngine;
using UnityEngine.Rendering.Universal; // PixelPerfectCamera — per-tier reference for the data-driven zoom
using HiddenHarbours.Core;

namespace HiddenHarbours.App
{
    /// <summary>
    /// Greybox follow-cam: smoothly tracks the dory with a slight look-ahead, framed for an intimate
    /// PC-first LANDSCAPE view so the boat reads large instead of getting lost in open blue. The
    /// framing is now DATA-DRIVEN per boat (P2 scale fantasy): each hull declares how much world height
    /// the camera should show (<c>BoatHullDef.CameraWorldHeightMeters</c>), and on an upgrade the view
    /// zooms out a touch — bigger boat, more water. The camera reads this only through the Core
    /// <see cref="ActiveBoatChanged"/> signal, so it never references the Boats module.
    ///
    /// Pixel-perfect is preserved at each discrete tier (the Pixel-Perfect reference resolution is
    /// bumped to the tier — NOT a continuous lerp); the upgrade transition briefly eases the zoom for a
    /// tangible beat. The framing helpers below are the single source of truth shared by the greybox
    /// builder and the EditMode tests. PC-first (ADR 0005).
    ///
    /// WORLD BOUNDS (scene-sizing §6 item 4): the view is clamped inside the region's authored
    /// rectangle — see <see cref="CameraBounds"/> and <see cref="ConfigureBounds"/>. Unconfigured
    /// (zero size) means unclamped, so this is inert until a region builder wires its extent.
    ///
    /// ON-DECK ZOOM (owner playtest 2026-07-08): stepping onto the DECK steps the camera IN one
    /// pixel-perfect step past the on-foot framing, so the boat fills the screen and deck work reads in
    /// detail — and (tunably) one step closer again while a trap haul is LIVE, releasing on surface/idle.
    /// The decisions live in <see cref="CameraZoomPolicy"/> (a tested POCO with a commit hold so rapid
    /// helm⇄deck hops don't thrash); inputs arrive only via the Core <see cref="ControlModeChanged"/> /
    /// <see cref="TrapHaulStateChanged"/> signals — App never references Player/Boats/Fishing (rule 4).
    ///
    /// PLAYER ZOOM (owner ruling 2026-08-19, "the wheel is the player's eye"): the mouse wheel walks the
    /// view up and down the same integer ladder — closer to read an interior, wider to see where you are
    /// going. It is a second hand on one ladder, not a second zoom system.
    ///
    /// ON FOOT she owns the RUNG outright, between the owner's two metre clamps, and it survives the
    /// whole voyage: stepping ashore simply lands back on the rung the walker left, because that rung IS
    /// the on-foot framing.
    ///
    /// ABOARD AND ON DECK (owner ruling 2026-08-22) the wheel works too, but there she owns an OFFSET in
    /// whole rungs from whatever the context ruled, bounded by the band on <c>GameConfig.PlayerZoom</c>
    /// and RELEASED on every tier change — a mode commit, a new hull. That is what keeps the framing the
    /// hull's: §9.8's "whole vessel visible" derivation and the deck step are still what she is handed
    /// each time she arrives, and the wheel is a look around from there. A live haul and a road vehicle
    /// stay ruled outright. Every stop, at every framing, is an integer pixel-perfect step.
    ///
    /// The range, the band and the wheel's feel are owner-tunable on <c>GameConfig.PlayerZoom</c>
    /// (rule 6); the device is read by <see cref="CameraZoomInput"/>, so this class still knows nothing
    /// about input.
    /// </summary>
    public class CameraFollow : MonoBehaviour
    {
        // ---- framing (single source of truth; PC-first landscape) ---------------------------

        /// <summary>Default dory framing request; the lens selects the nearest stop.</summary>
        public const float DefaultWorldHeightMeters = 14f;

        /// <summary>Shipped walking default. Live cameras read the owner's GameConfig value.</summary>
        public const float OnFootWorldHeightMeters = PlayerZoomSettings.ShippedDefaultWorldHeightMeters;

        /// <summary>Default ON-DECK framing: the ruled fifth pixel-perfect step (×5 at
        /// the design screen = 1080 / (5 × 32) = 6.75 m), so deck work reads in detail. Default for the
        /// serialized owner-tunable <c>_deckWorldHeightMeters</c>.</summary>
        public const float DeckWorldHeightMeters = DesignScreenHeightPx / (5f * AssetsPPU);

        /// <summary>Default LIVE-HAUL framing: one pixel-perfect step tighter than the deck (×6 at the
        /// design screen = 1080 / (6 × 32) = 5.625 m) — the rope is the star while a pot comes up.
        /// Default for the serialized owner-tunable <c>_haulWorldHeightMeters</c>.</summary>
        public const float HaulWorldHeightMeters = DesignScreenHeightPx / (6f * AssetsPPU);

        /// <summary>VS-23 locked assets PPU (mirrors ArtCameraSetup.AssetsPPU; one PPU never changes).</summary>
        public const int AssetsPPU = 32;

        /// <summary>The desktop screen height the discrete tiers are tuned to be pixel-perfect at.</summary>
        public const int DesignScreenHeightPx = 1080;

        /// <summary>
        /// The Pixel-Perfect 16:9 LANDSCAPE reference for the DEFAULT (Dory) framing, in reference
        /// pixels at the locked PPU. Equals <see cref="ReferenceResolutionForWorldHeight"/> of
        /// <see cref="DefaultWorldHeightMeters"/>; kept as named constants for callers/tests.
        /// </summary>
        public const int ReferenceWidthPx = 640;
        public const int ReferenceHeightPx = 360;

        /// <summary>Orthographic size is half the visible world height.</summary>
        public static float OrthoSizeForWorldHeight(float worldHeightMeters)
            => Mathf.Max(0.01f, worldHeightMeters * 0.5f);

        /// <summary>Visible world height for an orthographic size.</summary>
        public static float WorldHeightForOrthoSize(float orthographicSize)
            => orthographicSize * 2f;

        /// <summary>Visible world width for a height at an aspect (16:9 ≈ 1.778 for PC landscape).</summary>
        public static float WorldWidthForHeight(float worldHeightMeters, float aspect)
            => worldHeightMeters * aspect;

        /// <summary>
        /// The integer pixel-perfect zoom URP's Pixel Perfect Camera picks for a screen vs a reference
        /// (mirrors its documented min-of-axes floor, clamped to ≥1). Lets us reason about and test the
        /// live framing without entering play mode.
        /// </summary>
        public static int PixelPerfectZoom(int screenWidthPx, int screenHeightPx, int refWidthPx, int refHeightPx)
            => Mathf.Max(1, Mathf.Min(screenWidthPx / Mathf.Max(1, refWidthPx),
                                      screenHeightPx / Mathf.Max(1, refHeightPx)));

        /// <summary>
        /// World height the pixel-snapping camera actually shows at a screen height for a given integer
        /// zoom and PPU (= screenHeight / (zoom × ppu)).
        /// </summary>
        public static float WorldHeightAtZoom(int screenHeightPx, int zoom, int pixelsPerUnit)
            => screenHeightPx / (float)(Mathf.Max(1, zoom) * Mathf.Max(1, pixelsPerUnit));

        /// <summary>
        /// The 16:9 Pixel-Perfect reference resolution to frame a given world height, DISCRETELY (not a
        /// continuous lerp). It picks the integer zoom whose live height is closest to the request at
        /// the design screen, then returns the reference that yields that zoom — so each boat tier is
        /// crisp/pixel-perfect and a bigger boat shows more water. (Locked PPU 32 quantises to steps, so
        /// the live height is the nearest step to the requested value, not exact.)
        /// </summary>
        public static void ReferenceResolutionForWorldHeight(float worldHeightMeters,
            out int refWidthPx, out int refHeightPx, int ppu = AssetsPPU, int designScreenHeightPx = DesignScreenHeightPx)
        {
            float wanted = Mathf.Max(0.5f, worldHeightMeters);
            int bestZoom = 1;
            float bestErr = float.MaxValue;
            for (int z = 1; z <= 8; z++)
            {
                float live = designScreenHeightPx / (float)(z * Mathf.Max(1, ppu));
                float err = Mathf.Abs(live - wanted);
                if (err < bestErr) { bestErr = err; bestZoom = z; }
            }
            refHeightPx = Mathf.Max(1, designScreenHeightPx / bestZoom);
            refWidthPx = Mathf.RoundToInt(refHeightPx * 16f / 9f);
        }

        // ---- live framing (data-driven per boat) --------------------------------------------

        [Header("Framing")]
        [Tooltip("World height (m) the camera frames for the ACTIVE boat. Set initially by the greybox " +
                 "builder from the Dory hull, then updated on an upgrade swap via ActiveBoatChanged.")]
        [SerializeField] private float _worldHeightMeters = DefaultWorldHeightMeters;

        [Tooltip("Seconds to ease the zoom on a boat/on-foot framing change (an upgrade, stepping ashore). " +
                 "0 = hard-cut straight to the pixel-perfect step.")]
        [SerializeField] private float _framingTweenSeconds = 0.4f;

        [Tooltip("HELM framing margin (owner ruling 2026-07-29 §9.8, 'the whole vessel visible, WITH " +
                 "margin'): how much more than the hull's own footprint the view must show. 1 = the " +
                 "hull exactly fills the short axis at its worst heading; 1.4 leaves a comfortable " +
                 "band of water around it. Only ever pushes the framing OUT — a small boat keeps its " +
                 "authored intimate framing.")]
        [Min(1f)] [SerializeField] private float _helmFitMarginFactor = 1.4f;

        [Tooltip("The fleet's iso elevation (degrees) — the rigs bake at 40. Bow-on, a hull is " +
                 "foreshortened into sin(elevation) of the screen's SHORT axis, which is what makes " +
                 "the fit requirement 0.64x the hull's length rather than 1x. Matches " +
                 "HullMeshDef.ElevationDeg; change both together or the framing over-zooms.")]
        [SerializeField] private float _isoElevationDegrees = 40f;

        // ---- deck zoom (control-mode-keyed; owner playtest 2026-07-08) ------------------------

        [Header("Deck Zoom")]
        [Tooltip("World height (m) framed while ON DECK — one pixel-perfect step closer than on foot so " +
                 "the boat fills the screen and deck work reads in detail. Default 6.75 = exactly the ×5 " +
                 "PPU-32 step at 1080p (requests quantise to the nearest step regardless).")]
        [SerializeField] private float _deckWorldHeightMeters = DeckWorldHeightMeters;

        [Tooltip("World height (m) framed while a trap haul is LIVE on deck — one step closer again so " +
                 "the rope-and-buoy action is the star. Default 5.625 = exactly the ×6 PPU-32 step at 1080p.")]
        [SerializeField] private float _haulWorldHeightMeters = HaulWorldHeightMeters;

        [Tooltip("Tighten that extra step while a trap haul is live (released the moment the pot surfaces " +
                 "or the haul goes idle). Untick to keep the plain deck framing throughout the haul.")]
        [SerializeField] private bool _haulTightensZoom = true;

        [Tooltip("Seconds to ease a deck zoom step (deck/haul). 0 = snap instantly to the pixel-perfect " +
                 "step. Either way the zoom LANDS exactly on a crisp integer step.")]
        [SerializeField] private float _deckZoomTweenSeconds = 0.25f;

        [Tooltip("Minimum seconds between committed zoom changes — rapid helm⇄deck hops inside this window " +
                 "collapse into a single re-zoom (a there-and-back hop re-zooms zero times). 0 = no hold.")]
        [SerializeField] private float _zoomHoldSeconds = 0.35f;

        // ---- follow behaviour ---------------------------------------------------------------

        [Header("Follow")]
        [Tooltip("The transform currently followed (player on foot, or the boat when aboard).")]
        public Transform Target;

        [Tooltip("Follow target while ON FOOT (the player). The control switcher picks between this and " +
                 "the boat target via the Core ControlModeChanged signal — the camera never references Player/Boats.")]
        [SerializeField] private Transform _onFootTarget;
        [Tooltip("Follow target while ABOARD (the boat).")]
        [SerializeField] private Transform _boatTarget;

        [Tooltip("Follow stiffness — higher snaps to the target faster.")]
        public float Smooth = 6f;

        [Tooltip("Seconds of the target's motion to lead by (look-ahead). 0 = locked on the boat.")]
        [SerializeField] private float _lookaheadSeconds = 0.35f;

        [Tooltip("Maximum look-ahead offset (metres) so a fast boat doesn't shove the camera too far.")]
        [SerializeField] private float _lookaheadMaxMeters = 2.5f;

        [Tooltip("How quickly the look-ahead offset eases in and out.")]
        [SerializeField] private float _lookaheadSmooth = 3f;

        // ---- world bounds (scene-sizing §6 item 4) -------------------------------------------
        //
        // ⚠️ DELIBERATELY NOT SERIALIZED HERE. This camera lives on the PERSISTENT CORE — it survives
        // every region hop — so a rectangle baked onto it at build time would be the START region's
        // extent forever, and travelling to a bigger region would clamp the view to a box in the
        // middle of it. The bounds must change WITH the region, so they arrive through the same seam
        // the region id does: RegionAnchor publishes them on enable (which covers boot AND travel,
        // where the travel coordinator alone would miss boot), and this reads them live.

        private Camera _cam;
        private PixelPerfectCamera _ppc;

        private Vector3 _lastTargetPos;
        private Vector2 _lookahead;   // current (smoothed) look-ahead offset
        private bool _hasLast;

        // The speed the boat lead reads while the followed hull is rowed (stroke-averaged), and which
        // target was last asked whether it carries oars (so the answer is looked up once per target).
        private Vector2 _leadVelocity;
        private Transform _rowedProbeTarget;
        private bool _targetIsRowed;

        // THE FOLLOW FILTER'S OWN CONTINUOUS POSITION. The transform is a rounded COPY of this once
        // the pixel snap is on (see ApplyPixelGrid); the smoothing must never read the rounded value
        // back, or the rounding enters the filter and a slow pan stalls on a pixel until the error
        // passes half a grid step and then jumps. Seeded from the transform on first use, and
        // re-synced whenever the bounds clamp moves the camera, so with the snap OFF the follow is
        // byte-for-byte the one that shipped.
        private Vector3 _smoothPos;
        private bool _hasSmoothPos;

        // What this component LEFT on the transform at the end of the last LateUpdate. If the
        // transform no longer reads that, somebody else moved the camera — a builder placing it, a
        // region hop, a test parking it off-map — and the filter must adopt the new spot instead of
        // gliding to it from where it privately thought it was. Before _smoothPos existed the filter
        // state WAS the transform, so an external write re-seeded it for free; this is what keeps
        // that behaviour exactly.
        private Vector3 _lastAppliedPos;

        // ---- the helm's footprint (ADR 0050) ------------------------------------------------------
        //
        // While the helm's UI covers a FULL-WIDTH band along the bottom of the screen (the Core seam,
        // HelmFootprint — never UI, rule 4), the boat's place on screen eases UP by a share of the
        // band's height (GameConfig.HelmFootprint.CameraBandShare, 0.5 ruled), so the sea she is
        // heading into is not under the band. It is an offset added WITH the look-ahead in the follow:
        // before the feel, the snap and the clamp, so the grid still holds it and a region's edge
        // still wins. It is turned into metres by the framing on screen that frame. Zero for a card
        // (the ruling moves the camera for the band only) and whenever nothing is covered, hide-all
        // included. Presentation only, never saved (rule 5); with nothing covered the follow is the
        // one that shipped, bit-exact.
        private float _bandWeight;       // the ease's linear clock, 0..1 (smoothstepped where it is used)
        private float _bandShiftPx;      // the full shift the ease is heading to, or leaving from — screen px
        private float _bandShiftMeters;  // this frame's offset, metres: the goal stands this far below her

        /// <summary>This frame's band offset, metres: how far the follow's goal stands below the target
        /// so the boat sits higher on screen while the helm covers a full-width band (ADR 0050). 0 for
        /// a card and for nothing covered. Read-only, for tests and tools.</summary>
        public float BandShiftMeters => _bandShiftMeters;

        /// <summary>
        /// Test seam: the screen, in pixels, the band offset is converted at. Zero on an axis (the
        /// default) reads the live camera's — an EditMode camera's pixel size is whatever the runner
        /// allocated, so a fixture that asserts the conversion at a named screen pins it here.
        /// </summary>
        public Vector2Int ScreenPixelsOverride { get; set; }

        // framing-tween state (an upgrade zoom-out / a deck zoom step)
        private bool _tweening;
        private float _tweenElapsed;
        private float _tweenSeconds;             // duration of the ACTIVE tween (upgrade vs deck step use different dials)
        private float _tweenFromOrtho, _tweenToOrtho;


        // zoom-policy state — the POCO decides WHICH discrete framing shows; this component only applies it
        private readonly CameraZoomPolicy _zoomPolicy = new CameraZoomPolicy();
        private ControlMode _mode;
        private bool _modeKnown;                 // no policy ticks until control declares itself — the builder-authored initial framing rules
        private bool _haulLive;                  // TrapHaulPhase.Hauling is live (via TrapHaulStateChanged)
        private bool _carriedAboard;             // riding someone else's deck as a passenger (CarriedAboardChanged)
        private float _boatWorldHeightMeters = DefaultWorldHeightMeters; // last ActiveBoatChanged hull framing (Dory fallback, mirrors ControlSwitcher's)
        // Last ActiveVehicleChanged framing. The fallback is the on-foot step rather than a made-up number:
        // with no vehicle ever announced this framing is unreachable (nothing can be Driving), and if it
        // somehow were reached, showing what a walker sees is the harmless answer.
        private float _vehicleWorldHeightMeters = OnFootWorldHeightMeters;

        // PLAYER ZOOM (the wheel, owner ruling 2026-08-19) — the walker's chosen rung on the SAME
        // ladder every other framing lands on. Seeded lazily from the configured walking default. Not saved
        // and never read by the sim: this is presentation (rule 5), the same as the deck step above.
        private int _playerZoomStep;
        private bool _playerZoomStepKnown;
        // INDOORS (the evening light, item 5): while a roofed room is shown the walker frames one stop closer
        // (PlayerZoomSettings.IndoorStopsCloser), unless her hand says otherwise; her hand is kept apart for
        // indoors and outdoors (CameraZoomPolicy.IndoorStep). Presentation only, never saved, per camera.
        private bool _outdoorZoomByHand;
        private int _indoorZoomStep;
        private bool _indoorZoomByHand;
        private bool _indoorsLast;

        // THE ABOARD BAND (owner ruling 2026-08-22) — her offset in whole rungs from whatever the helm
        // or the deck ruled. Transient by design and RESET on every tier change (a commit, a new hull),
        // which is what keeps §9.8's per-hull derivation and the deck step authoritative: arriving
        // anywhere hands her the ruled framing, and the wheel is a look around from there. Zero is the
        // ruled framing exactly, byte-for-byte — see CameraZoomPolicy.BandWorldHeightMeters.
        private int _playerBandOffset;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _ppc = GetComponent<PixelPerfectCamera>();
            ApplyFramingHard(_worldHeightMeters); // initial framing from the active (Dory) hull
        }

        private void Start()
        {
            if (!_modeKnown && _onFootTarget != null)
                SetFraming(PlayerZoomWorldHeightMeters, 0f);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<ActiveBoatChanged>(OnActiveBoatChanged);
            EventBus.Subscribe<ActiveVehicleChanged>(OnActiveVehicleChanged);
            EventBus.Subscribe<ControlModeChanged>(OnControlModeChanged);
            EventBus.Subscribe<TrapHaulStateChanged>(OnTrapHaulStateChanged);
            EventBus.Subscribe<CarriedAboardChanged>(OnCarriedAboardChanged);
            EventBus.Subscribe<CatchLanded>(OnCatchLanded);        // the feel layer (juice PR 2)
            EventBus.Subscribe<BoatGrounded>(OnBoatGrounded);
            EventBus.Subscribe<MachineBumped>(OnMachineBumped);
            EventBus.Subscribe<CabinEntered>(OnCabinEntered);
            EventBus.Subscribe<CabinEntryLandingEntered>(OnEntryLandingEntered);
            EventBus.Subscribe<CabinLeft>(OnCabinLeft);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ActiveBoatChanged>(OnActiveBoatChanged);
            EventBus.Unsubscribe<ActiveVehicleChanged>(OnActiveVehicleChanged);
            EventBus.Unsubscribe<ControlModeChanged>(OnControlModeChanged);
            EventBus.Unsubscribe<CarriedAboardChanged>(OnCarriedAboardChanged);
            EventBus.Unsubscribe<TrapHaulStateChanged>(OnTrapHaulStateChanged);
            EventBus.Unsubscribe<CatchLanded>(OnCatchLanded);
            EventBus.Unsubscribe<BoatGrounded>(OnBoatGrounded);
            EventBus.Unsubscribe<MachineBumped>(OnMachineBumped);
            EventBus.Unsubscribe<CabinEntered>(OnCabinEntered);
            EventBus.Unsubscribe<CabinEntryLandingEntered>(OnEntryLandingEntered);
            EventBus.Unsubscribe<CabinLeft>(OnCabinLeft);
        }

        // An active-boat change carries the hull's data-driven framing. It is only PUBLISHED while
        // piloting (a helm-take, or an upgrade granted at the helm — OwnedFleet stays quiet on a wharf
        // buy), so: store it always; re-apply now only if the boat framing is the one on screen (the
        // tangible bigger-boat beat). On a helm-take this arrives one signal BEFORE ControlModeChanged
        // (Aboard) — the stored height is fresh when the zoom policy commits the Boat framing.
        // Public so EditMode tests can drive the flow without the play-mode lifecycle (OwnedFleet pattern).
        public void OnActiveBoatChanged(ActiveBoatChanged e)
        {
            // The owner's §9.8 ruling: the authored framing is FLOORED by what it takes to show the
            // whole vessel. A floor, not a replacement — small boats keep their intimate framing.
            float ruled = CameraZoomPolicy.HelmWorldHeightMeters(
                e.CameraWorldHeightMeters, e.HullLengthMeters,
                _helmFitMarginFactor, _isoElevationDegrees, CurrentAspect());

            // A DIFFERENT HULL IS A TIER CHANGE, so the player's band offset is released here as surely
            // as it is on a mode commit. Keeping it would frame the new boat at the old boat's zoom —
            // the exact defect §9.8 exists to kill, arriving through the back door. Guarded on the
            // framing actually CHANGING because this signal is also re-published verbatim on every
            // region arrival (ControlSwitcher.ReassertControlMode), and a hop across a passage is not
            // a new boat: snapping her band on every landfall would be a twitch with no cause.
            if (!Mathf.Approximately(ruled, _boatWorldHeightMeters)) _playerBandOffset = 0;
            _boatWorldHeightMeters = ruled;

            if (_zoomPolicy.HasCommitted && _zoomPolicy.Committed == CameraFraming.Boat)
                SetFraming(WorldHeightFor(CameraFraming.Boat), _framingTweenSeconds);
        }

        // A vehicle taken over carries her own framing, exactly as a hull does. No length term and so no
        // "whole vessel visible" floor: the §9.8 ruling exists because big hulls outgrew their authored
        // framing, and a road vehicle is many times smaller than the view she asks for.
        // Stored ALWAYS, re-applied now only if the vehicle framing is already the one on screen — the
        // ActiveBoatChanged rule, for the ActiveBoatChanged reason (this arrives one signal BEFORE the mode
        // change on taking a wheel, so the stored height is fresh when the policy commits).
        // Public so EditMode tests can drive the flow without the play-mode lifecycle.
        public void OnActiveVehicleChanged(ActiveVehicleChanged e)
        {
            _vehicleWorldHeightMeters = Mathf.Max(0.5f, e.CameraWorldHeightMeters);
            if (_zoomPolicy.HasCommitted && _zoomPolicy.Committed == CameraFraming.Vehicle)
                SetFraming(_vehicleWorldHeightMeters, _framingTweenSeconds);
        }

        // Switching control retargets the follow-cam IMMEDIATELY (the subject changed); the ZOOM follows
        // via the policy tick (same frame), which owns the discrete step choice and the anti-thrash hold.
        // Only the HELM (Aboard) gets the boat target; on foot AND on deck the camera follows the visible,
        // walking player — the deck-walking fisher is the subject, the boat just happens to be under them
        // (Build 5 on-deck state). Public for EditMode tests (see OnActiveBoatChanged).
        //
        // ⚠️ DRIVING deliberately takes the on-foot target too, and that is not an oversight to tidy up:
        // the driver is SEATED on the machine's root every frame by ControlSwitcher, so following the
        // player IS following the truck — and it keeps working when she is despawned under him, where a
        // captured vehicle transform would leave the camera parked on a destroyed object.
        public void OnControlModeChanged(ControlModeChanged e)
        {
            Transform next = e.Mode == ControlMode.Aboard ? _boatTarget : _onFootTarget;
            if (next != null && !FramingHeld) Target = next;
            _mode = e.Mode;
            _modeKnown = true;
            // Both deck-context flags are released by leaving the deck. The haul because it is deck
            // work; the carry because a passenger who is no longer on the deck is no longer a passenger
            // — and a carry flag left standing would frame every later boarding as a passage. Its
            // publisher clears it too; this is the belt that cannot be forgotten.
            if (e.Mode != ControlMode.OnDeck) { _haulLive = false; _carriedAboard = false; }
        }

        // She is a PASSENGER on the deck under her, not a hand working it — so the view is the vessel's
        // rather than the workbench's. Value-struct payload, no GC. Public for EditMode tests.
        public void OnCarriedAboardChanged(CarriedAboardChanged e) => _carriedAboard = e.Carried;

        // The trap haul's live phase drives the optional extra tighten: Hauling = live; Surfaced / Empty /
        // Idle release it. Value-struct payload, no GC. Public for EditMode tests (see OnActiveBoatChanged).
        public void OnTrapHaulStateChanged(TrapHaulStateChanged e)
            => _haulLive = e.State.Phase == TrapHaulPhase.Hauling;

        // ================= THE CAMERA SPEAKS — the feel layer (juice PR 2) ==========================
        //
        // One CameraFeel, fed by three signals and UNSCALED time, applied on top of whatever the follow
        // and the framing decided this frame. Three facts of the wiring rather than of the curves:
        //
        //  1. IT MULTIPLIES, IT DOES NOT SET. The framing writes _framingOrtho; the feel writes
        //     _framingOrtho × ZoomMultiplier to the camera and never remembers a camera value. The
        //     ladder step underneath is untouched, so when the feel returns to rest the camera is
        //     handed back byte-for-byte — including the PixelPerfectCamera's enabled state, which the
        //     framing owns (_ppcWantedByFraming) and the feel only borrows.
        //  2. THE PIXEL-PERFECT CAMERA IS PAUSED WHILE AN EFFECT IS LIVE, exactly as the framing tween
        //     pauses it: it re-imposes its integer zoom on every render, so a continuous push-in has
        //     to go around it. For the push-in and the shake that is the tween's cost — a few
        //     non-integer frames. The PULL-BACK holds for as long as she drives fast, and that is the
        //     trade the slot must look at (see the PR): SpeedPullBackFraction = 0 turns it off outright.
        //  3. CONTROL MODE GATES THE LAYER (charter §3). Ashore and at the helm it is live; on deck only
        //     by the owner's FeelOnDeckEnabled (the intro fishes from the deck — owner ruling
        //     2026-09-06 — so that one is a number, not a rule); in a cabin and at a road wheel never.
        //     The pull-back is the helm's, and a PASSENGER's (the intro) only by the owner's
        //     SpeedPullBackWhenCarriedAboard (boat feel PR 1, ruling 2026-09-19 "intro gets it too"):
        //     walking fast is not open water, and neither is her own deck. A gate that closes on a
        //     live effect lets it decay out rather than cutting it — no pop.

        private readonly CameraFeel _feel = new CameraFeel();
        private float _framingOrtho;             // the ortho the FRAMING wants this frame (the feel multiplies it)
        private bool _ppcWantedByFraming = true; // whether the framing wants PixelPerfectCamera on (the feel borrows it)
        private bool _feelApplied;               // a feel effect is on the camera right now
        private Vector3 _shakeApplied;           // this frame's shake, so the clamp's re-sync can subtract it
        private Vector3 _shakeInTransform;       // the shake the transform still carries (the follow clears it when it rewrites the position)
        private float _targetSpeedMps;           // |target velocity| from the follow, the pull-back's speed term
        private bool _inCabin;                   // CabinEntered..CabinLeft: interior, the layer is off
        private float _seaState01;               // last sampled sea state for the pull-back
        private float _seaSampleDue;             // seconds until the next sea-state sample (FeelSeaStateRefreshHz)

        /// <summary>The live feel state — read-only, for tests and tools.</summary>
        public CameraFeel Feel => _feel;

        /// <summary>True while a feel effect is on the camera (and the PixelPerfectCamera is paused for it).</summary>
        public bool FeelApplied => _feelApplied;

        /// <summary>The juice dials, live from the config asset (rule 6) with the shipped defaults when
        /// no asset is wired — the same null-tolerant read as <see cref="ZoomSettings"/>.</summary>
        private static JuiceSettings FeelSettings
            => GameServices.Config != null ? GameServices.Config.Juice : JuiceSettings.Default;

        /// <summary>The band offset's two dials (ADR 0050), live from the config asset with the shipped
        /// defaults when none is wired — the same null-tolerant read as <see cref="FeelSettings"/>.</summary>
        private static HelmFootprintSettings FootprintSettings
            => GameServices.Config != null ? GameServices.Config.HelmFootprint : HelmFootprintSettings.Default;

        /// <summary>The mode the layer reasons about: an un-declared camera is a WALKING camera (see
        /// <see cref="CameraZoomPolicy.FramingOnScreen"/> for the dead path that rule exists for).</summary>
        private ControlMode FeelMode => _modeKnown ? _mode : ControlMode.OnFoot;

        /// <summary>Whether the layer is live at all right now — the charter's mode gate.</summary>
        public bool FeelIsLive
        {
            get
            {
                JuiceSettings s = FeelSettings;
                if (!s.FeelEnabled || _inCabin) return false;
                switch (FeelMode)
                {
                    case ControlMode.OnFoot:
                    case ControlMode.Aboard: return true;
                    case ControlMode.OnDeck: return s.FeelOnDeckEnabled;
                    default: return false;
                }
            }
        }

        /// <summary>Open water = the helm, or a passenger's deck when the owner's
        /// <see cref="JuiceSettings.SpeedPullBackWhenCarriedAboard"/> says so (the intro — boat feel PR 1).
        /// Her own deck never pulls back, and the deck gate (<see cref="FeelIsLive"/>) still holds.</summary>
        private bool OpenWater
            => FeelIsLive
               && (FeelMode == ControlMode.Aboard
                   || (FeelMode == ControlMode.OnDeck && _carriedAboard
                       && FeelSettings.SpeedPullBackWhenCarriedAboard));

        /// <summary>A catch has landed in her hands: the push-in, by weight class. Public for EditMode tests.</summary>
        public void OnCatchLanded(CatchLanded e)
        {
            if (!FeelIsLive) return;
            _feel.OnCatch(e.Item.WeightKg, FeelSettings);
        }

        /// <summary>The hull touched bottom: the shake, by severity — felt at the helm and (if the owner
        /// says so) on deck, never ashore, where the boat that grounded may not even be hers. Public for
        /// EditMode tests.</summary>
        public void OnBoatGrounded(BoatGrounded e)
        {
            if (!FeelIsLive || FeelMode == ControlMode.OnFoot) return;
            _feel.OnImpact(e.Severity, FeelSettings);
        }

        /// <summary>The machine he rides met a tree: a small shake, felt at her wheel and nowhere else. Public for
        /// EditMode tests.</summary>
        public void OnMachineBumped(MachineBumped e)
        {
            JuiceSettings s = FeelSettings;
            if (!s.FeelEnabled || _inCabin || FeelMode != ControlMode.Driving) return;
            _feel.OnImpact(e.Severity, s);
        }

        /// <summary>Interior: the layer stands off until she comes back out. Public for EditMode tests.</summary>
        public void OnCabinEntered(CabinEntered e) => _inCabin = true;

        private void OnEntryLandingEntered(CabinEntryLandingEntered e) => _inCabin = true;

        /// <inheritdoc cref="OnCabinEntered"/>
        public void OnCabinLeft(CabinLeft e) => _inCabin = false;

        /// <summary>
        /// One frame of the feel layer, applied to the camera. Runs inside <see cref="TickFrame"/> after
        /// the framing and before the snap and the clamp; public with explicit UNSCALED time and speed so
        /// EditMode tests drive it without play mode. When nothing has fired and nothing is asking this
        /// returns before touching anything — the byte-for-byte path.
        /// </summary>
        public void TickFeel(float unscaledDt, float targetSpeedMps)
        {
            bool openWater = OpenWater;
            if (_feel.AtRest && !_feelApplied)
            {
                _shakeApplied = Vector3.zero;
                if (!openWater || targetSpeedMps <= 0f) return;
            }
            JuiceSettings s = FeelSettings;
            float sea = openWater ? SampleSeaState(unscaledDt, in s) : 0f;
            _feel.Tick(unscaledDt, targetSpeedMps, sea, openWater, in s);
            ApplyFeel();
        }

        /// <summary>The sea state for the pull-back, sampled on a slow tick (rule 7): the environment
        /// sample is the wind/wave model's, and the pull-back is slewed over seconds anyway.</summary>
        private float SampleSeaState(float unscaledDt, in JuiceSettings s)
        {
            _seaSampleDue -= unscaledDt;
            if (_seaSampleDue > 0f) return _seaState01;
            _seaSampleDue = 1f / Mathf.Max(1f, s.FeelSeaStateRefreshHz);
            var env = GameServices.Environment;
            _seaState01 = env != null ? env.Sample().SeaState01 : 0f;
            return _seaState01;
        }

        /// <summary>Put the feel's two outputs on the camera — or hand the camera back to the framing.</summary>
        private void ApplyFeel()
        {
            if (_cam == null) _cam = GetComponent<Camera>();
            if (_ppc == null) _ppc = GetComponent<PixelPerfectCamera>();

            float mult = _feel.ZoomMultiplier;
            Vector2 shake = _feel.ShakeOffset;
            bool wantApplied = mult != 1f || shake.x != 0f || shake.y != 0f;

            if (wantApplied)
            {
                if (!_feelApplied)
                {
                    // A camera framed before this layer saw it (a builder's hard-set, a rig that never
                    // committed a framing) has no _framingOrtho yet: adopt what it is showing.
                    if (_framingOrtho <= 0f && _cam != null) _framingOrtho = _cam.orthographicSize;
                    _feelApplied = true;
                }
                if (_ppc != null && _ppc.enabled) _ppc.enabled = false;
                if (_cam != null) _cam.orthographicSize = _framingOrtho * mult;
                // On top of the UNSHAKEN position. With a target the follow rewrote the transform this
                // frame (and cleared _shakeInTransform); with none — a parked camera, an EditMode rig —
                // last frame's shake is still in it and comes out first, so a shake never accumulates.
                Vector3 basePos = transform.position - _shakeInTransform;
                _shakeApplied = new Vector3(shake.x, shake.y, 0f);
                _shakeInTransform = _shakeApplied;
                transform.position = basePos + _shakeApplied;
                return;
            }

            _shakeApplied = Vector3.zero;
            if (_shakeInTransform != Vector3.zero)
            {
                transform.position -= _shakeInTransform;   // the last shake out, exactly
                _shakeInTransform = Vector3.zero;
            }
            if (!_feelApplied) return;
            _feelApplied = false;
            if (_cam != null) _cam.orthographicSize = _framingOrtho;   // the framing's own number, byte-for-byte
            if (_ppc != null) _ppc.enabled = _ppcWantedByFraming;     // and its PixelPerfectCamera state
        }


        /// <summary>
        /// Frame the camera for a world height. <paramref name="animate"/> eases the zoom (the upgrade
        /// beat) then snaps the Pixel-Perfect reference to the new tier; otherwise it's a hard-cut.
        /// Public so the greybox builder / tests can set framing directly.
        /// </summary>
        public void SetFraming(float worldHeightMeters, bool animate)
            => SetFraming(worldHeightMeters, animate ? _framingTweenSeconds : 0f);

        /// <summary>
        /// Frame the camera for a world height, easing over <paramref name="tweenSeconds"/> (≤ 0 = hard
        /// snap). Either way the endpoint is a crisp pixel-perfect step — the ease only bridges frames.
        /// </summary>
        public void SetFraming(float worldHeightMeters, float tweenSeconds)
        {
            _worldHeightMeters = Mathf.Max(0.5f, worldHeightMeters);
            if (_cam == null) _cam = GetComponent<Camera>();
            if (_ppc == null) _ppc = GetComponent<PixelPerfectCamera>();

            if (tweenSeconds <= 0f || _cam == null || !Application.isPlaying)
            {
                ApplyFramingHard(_worldHeightMeters);
                return;
            }

            _tweenFromOrtho = _feelApplied ? _framingOrtho : _cam.orthographicSize;
            _framingOrtho = _tweenFromOrtho;
            _tweenToOrtho = OrthoSizeForWorldHeight(FramingHeightOnStop(_worldHeightMeters));
            _tweenSeconds = tweenSeconds;
            _tweenElapsed = 0f;
            _tweening = true;
            _ppcWantedByFraming = false;
            if (_ppc != null) _ppc.enabled = false;
        }

        private void ApplyFramingHard(float worldHeightMeters)
        {
            _tweening = false;
            if (_cam == null) _cam = GetComponent<Camera>();
            if (_ppc == null) _ppc = GetComponent<PixelPerfectCamera>();

            int ppu = CurrentPpu();
            int height = FramingScreenHeightPx;
            int step = CameraZoomPolicy.StepForWorldHeight(worldHeightMeters, ppu, height);
            bool upscale = CameraZoomPolicy.StepIsPixelPerfectUpscale(step);

            // Road framing retains its authored reference and size.
            if (_zoomPolicy.HasCommitted && _zoomPolicy.Committed == CameraFraming.Vehicle)
            {
                ReferenceResolutionForWorldHeight(worldHeightMeters, out int rw, out int rh, ppu);
                if (_ppc != null) { _ppc.refResolutionX = rw; _ppc.refResolutionY = rh; _ppc.enabled = true; }
                _framingOrtho = OrthoSizeForWorldHeight(worldHeightMeters);
                _ppcWantedByFraming = true;
                if (_cam != null) _cam.orthographicSize = _framingOrtho;
                return;
            }

            if (_ppc != null)
            {
                if (upscale)
                {
                    Vector2Int pixels = FramingScreenPixels;
                    _ppc.refResolutionX = Mathf.Max(1, pixels.x / step);
                    _ppc.refResolutionY = Mathf.Max(1, pixels.y / step);
                }
                _ppc.enabled = upscale;
            }
            _framingOrtho = OrthoSizeForWorldHeight(CameraZoomPolicy.WorldHeightForStep(step, ppu, height));
            _ppcWantedByFraming = upscale;
            if (_cam != null) _cam.orthographicSize = _framingOrtho;
        }

        private Vector2Int FramingScreenPixels
        {
            get
            {
                if (ScreenPixelsOverride.x > 0 && ScreenPixelsOverride.y > 0) return ScreenPixelsOverride;
                if (Application.isPlaying && _cam != null && _cam.targetTexture != null)
                    return new Vector2Int(_cam.targetTexture.width, _cam.targetTexture.height);
                if (Application.isPlaying && Screen.width > 0 && Screen.height > 0)
                    return new Vector2Int(Screen.width, Screen.height);
                return new Vector2Int(1920, DesignScreenHeightPx);
            }
        }

        private int FramingScreenHeightPx => _zoomPolicy.HasCommitted && _zoomPolicy.Committed == CameraFraming.Vehicle
            ? DesignScreenHeightPx : FramingScreenPixels.y;

        private float FramingHeightOnStop(float requested)
        {
            if (_zoomPolicy.HasCommitted && _zoomPolicy.Committed == CameraFraming.Vehicle) return requested;
            int ppu = CurrentPpu();
            int height = FramingScreenHeightPx;
            return CameraZoomPolicy.WorldHeightForStep(CameraZoomPolicy.StepForWorldHeight(requested, ppu, height), ppu, height);
        }

        private int CurrentPpu() => (_ppc != null && _ppc.assetsPPU > 0) ? _ppc.assetsPPU : AssetsPPU;

        /// <summary>The live viewport aspect, falling back to the 16:9 design reference before a
        /// camera exists (EditMode, a test rig). An ultrawide window shows more world WIDTH at the
        /// same zoom, so a beam-on hull needs less height there — the fit derivation reads it.</summary>
        private float CurrentAspect()
        {
            if (_cam == null) _cam = GetComponent<Camera>();
            return (_cam != null && _cam.aspect > 0f)
                ? _cam.aspect : ReferenceWidthPx / (float)ReferenceHeightPx;
        }

        private void LateUpdate()
        {
            ReframeOnIndoorsChange();
            FollowTarget(Time.deltaTime);
            TickFrame(Time.timeAsDouble, WallFrame.DeltaSeconds, _targetSpeedMps);
        }

        /// <summary>
        /// The rest of the frame after the follow, in the order the comments below defend: zoom
        /// policy → framing tween → <b>feel</b> (juice PR 2) → pixel snap → clamp. Public with explicit
        /// time so EditMode tests drive a whole frame; in play <paramref name="unscaledDt"/> is
        /// the wall frame (<c>WallFrame.DeltaSeconds</c>, the unscaled delta) (charter §3: PR 3's hit-stop must not freeze a shake mid-frame).
        /// </summary>
        public void TickFrame(double nowSeconds, float unscaledDt, float targetSpeedMps)
        {
            TickZoom(nowSeconds);
            if (_tweening) TickFramingTween();
            // ⚠️ The feel goes AFTER the framing (it multiplies what the framing decided this frame)
            // and BEFORE the snap and the clamp: a shake is a world offset like any other, and gets
            // snapped to the grid and held inside the rect exactly as the follow does.
            TickFeel(unscaledDt, targetSpeedMps);
            // ⚠️ The snap goes AFTER the zoom and BEFORE the clamp, and both halves matter. After,
            // because the grid is a function of the framing this frame — snapping first would round
            // to the PREVIOUS zoom's pixel. Before, because the clamp is the harder guarantee: the
            // view may never leave the authored rectangle, and a snap running after it could round a
            // hard-won edge position half a pixel back out over the map. Nothing is lost by yielding
            // there: parked against an edge the camera is STATIONARY, and a fixed sub-pixel offset
            // that never changes is invisible. The softness this exists to cure is the offset
            // CHANGING frame to frame, which only happens while the view is free to move — which is
            // exactly the case the snap does land on.
            // Close the remaining gap during a zoom or lead, even before the band ease settles.
            var covered = HelmFootprint.Current;
            if (_mode == ControlMode.Aboard && covered.SpansFullWidth && _cam != null)
            {
                var screen = FramingScreenPixels;
                if (HelmHullView.TryScreenRect(Target, _cam, screen.x, screen.y, out Rect hull))
                {
                    float extra = covered.TopPx + 1f - hull.yMin;
                    if (extra > 0) transform.position -= Vector3.up * (extra * MetersPerScreenPixelNow());
                }
            }
            ApplyPixelGrid();
            // ⚠️ The clamp runs after the zoom has settled for this frame. Its allowance is a
            // function of the half-extents, so clamping before TickZoom/TickFramingTween would size
            // the allowance to the PREVIOUS frame's zoom — visible as a one-frame overshoot past the
            // map edge on every zoom step, which is exactly where a bounds rig gets noticed.
            ApplyBounds();
            _lastAppliedPos = transform.position;   // the teleport tripwire — see the field
        }

        /// <summary>
        /// The rectangle the view is kept inside — the ACTIVE region's authored extent, read live
        /// from the region seam (<c>GameServices.CurrentRegionBounds</c>, published by
        /// <see cref="RegionAnchor"/> from <c>RegionDef.WorldCenter</c>/<c>WorldSizeMeters</c>). No
        /// region reporting an extent (a bare test scene, a region built before this rig, EditMode)
        /// means zero size, which means unbounded — so nothing changes anywhere until a region
        /// publishes one.
        /// </summary>
        public CameraBounds Bounds
        {
            get
            {
                Rect r = GameServices.CurrentRegionBounds;
                return new CameraBounds(r.center, r.size);
            }
        }

        /// <summary>
        /// Half-extents of what the camera shows RIGHT NOW, in world metres — orthographic size is
        /// half the visible height, and the width follows the viewport aspect. Read live rather than
        /// derived from the framing constants so it is correct mid-tween and at whatever aspect the
        /// window happens to be (an ultrawide monitor sees more world width at the same zoom, and must
        /// be held further from the edge for it).
        /// </summary>
        private bool TryGetHalfExtents(out float halfWidth, out float halfHeight)
        {
            if (_cam == null) _cam = GetComponent<Camera>();
            if (_cam == null) { halfWidth = halfHeight = 0f; return false; }

            halfHeight = _cam.orthographicSize;
            float aspect = _cam.aspect > 0f ? _cam.aspect : (ReferenceWidthPx / (float)ReferenceHeightPx);
            halfWidth = halfHeight * aspect;
            return true;
        }

        private void ApplyBounds()
        {
            CameraBounds bounds = Bounds;
            if (!bounds.IsBounded) return;
            if (!TryGetHalfExtents(out float halfWidth, out float halfHeight)) return;

            Vector3 p = transform.position;
            Vector2 clamped = CameraBounds.Clamp(new Vector2(p.x, p.y), in bounds, halfWidth, halfHeight);
            if (clamped.x != p.x || clamped.y != p.y)
            {
                transform.position = new Vector3(clamped.x, clamped.y, p.z);   // depth is never touched
                // The filter follows the wall too. Before _smoothPos existed the filter's state WAS
                // the transform, so the clamp fed back into it for free; keeping that feedback is
                // what makes the snap-off path byte-identical — without it the camera would keep
                // integrating toward a goal outside the wall and lag by the accumulated error when
                // the target finally turned back inward.
                // Minus this frame's shake (juice PR 2): the shake is a world offset on top of the
                // filter, not part of it, and _shakeApplied is exactly zero when none is live.
                _smoothPos = transform.position - _shakeApplied;
            }
        }

        /// <summary>
        /// ⭐ <b>Carry the view across a world-frame crossing</b> (ADR 0057), under the seam fade: the mover
        /// was moved into the neighbour's local frame by <paramref name="localShift"/>, so the camera and
        /// every piece of its follow state move by the same translation (no re-seed, no velocity spike from
        /// the target's 400 m local jump), and then the view is SETTLED into the new region's clamp at once.
        ///
        /// <para>Why it settles here (owner ruling on PR 1223: "the camera should stop as the player runs
        /// towards the edge"). The view is clamped at every region edge, seams included, so before the hop
        /// it stood a half-view inside the region being left, which is a half-view OUTSIDE the region
        /// arrived in. Left to the follow, it would glide that half-view back in after the fade cleared,
        /// a visible pan. Clamped now, while the screen is black, the first clear frame is already where
        /// the follow would rest: the mover just inside the near edge, the view stopped at it. The filter
        /// and the teleport tripwire take the settled position, so the next LateUpdate sees no jump.</para>
        /// </summary>
        public void CarryAcross(Vector2 localShift)
        {
            var d = new Vector3(localShift.x, localShift.y, 0f);
            transform.position += d;
            _smoothPos += d;
            _lastAppliedPos += d;
            _lastTargetPos += d;
            ApplyBounds();                          // the arrived region's bounds are already published
            _lastAppliedPos = transform.position;   // the tripwire takes the settled view, not a teleport
        }

        /// <summary>
        /// <b>How much world ONE RENDERED SCREEN PIXEL covers right now</b> — the grid
        /// <see cref="PixelGrid"/> rounds onto, and what this camera publishes to
        /// <see cref="GameServices.WorldUnitsPerRenderedPixel"/> for the mesh vehicles that cannot
        /// reference App (rule 4).
        ///
        /// <para><b>Derived from the selected stop rather than the current effect.</b> The tempting
        /// version is <c>orthographicSize·2 / cam.pixelHeight</c> — the physical screen pixel. It is
        /// rejected for one reason that outranks its directness: <b>the grid must stay compatible
        /// with the ASSET lattice</b>, and only the ladder guarantees that. Every step resolves to
        /// <c>1/(ppu·step)</c> or <c>(−step)/ppu</c>, both of which are whole-number relatives of the
        /// 1/32 asset grid the sprites are snapped onto, so a texel boundary can never end up
        /// straddling the camera's own lattice. A number measured off an arbitrary window height is
        /// not a relative of anything, and snapping to it would trade one sub-pixel offset for
        /// another while looking like a fix.</para>
        ///
        /// <para>Fixtures pin their viewport through ScreenPixelsOverride; the live view reads its
        /// render target or display size. A short effect keeps the framing stop's grid.</para>
        /// </summary>
        public float WorldUnitsPerRenderedPixel
        {
            get
            {
                int ppu = CurrentPpu();
                int step = CameraZoomPolicy.StepForWorldHeight(_worldHeightMeters, ppu, FramingScreenHeightPx);
                return CameraZoomPolicy.WorldUnitsPerRenderedPixel(step, ppu, FramingScreenHeightPx);
            }
        }

        /// <summary>
        /// Publish this frame's pixel grid, and put the camera back on it.
        ///
        /// <para><b>The publish is unconditional; only the SNAP is gated.</b> The grid is just a true
        /// statement about the framing being shown, and a mesh vehicle needs it to decide anything at
        /// all — each consumer checks <see cref="GameServices.PixelGridSnap"/> for itself, so the
        /// owner's A/B flag flips the camera and every vehicle together, from one dial.</para>
        ///
        /// <para><b>Why the camera needs snapping when the sprites already snap.</b> The locked
        /// <c>PixelPerfectCamera</c> runs <c>GridSnapping.PixelSnapping</c>, which publishes
        /// <c>PixelPerfectRendering.pixelSnapSpacing</c> — a SpriteRenderer-only grid. It puts the
        /// sprites on a shared WORLD lattice and then leaves the camera to sample that lattice from
        /// wherever the follow filter's exponential ease happened to land, which is a different
        /// sub-pixel offset every frame. At an integer upscale that is exactly what makes an asset
        /// texel two screen pixels wide on one frame and three on the next: the running fisher going
        /// soft while she moves, with no blur filter anywhere in the pipeline.</para>
        ///
        /// <para>One float store and (when on) one rounded write per frame — no allocation (rule 7).</para>
        /// </summary>
        private void ApplyPixelGrid()
        {
            float grid = WorldUnitsPerRenderedPixel;
            GameServices.WorldUnitsPerRenderedPixel = grid;

            if (grid <= 0f || !GameServices.PixelGridSnap) return;
            transform.position = PixelGrid.Snap(transform.position, grid);
        }

        /// <summary>
        /// One zoom-policy tick: mode (+ live haul) → the discrete framing to show, gated by the commit
        /// hold. Runs every LateUpdate — not in the event handlers — so a HELD change keeps being fed and
        /// lands the moment the hold expires (event-driven inputs, polled commit; enums/floats only, no
        /// per-frame allocation). Public with explicit time so EditMode tests drive the full
        /// signal→decision→framing flow without play mode.
        /// </summary>
        public void TickZoom(double nowSeconds)
        {
            if (!_modeKnown) return; // hold the builder-authored initial framing until control declares itself
            if (FramingHeld) return; // a set shot owns the framing until it lets go (see FramingHeld)
            CameraFraming desired = CameraZoomPolicy.DesiredFraming(_mode, _haulLive, _haulTightensZoom,
                                                                    _carriedAboard);
            if (!_zoomPolicy.TryCommit(desired, nowSeconds, _zoomHoldSeconds)) return;

            // ⭐ A COMMITTED FRAMING CHANGE IS A TIER CHANGE, and a tier change releases the player's
            // aboard band (owner ruling 2026-08-22). Ashore ⇄ helm ⇄ deck, and a haul starting or
            // ending, all land here — each of them hands her a framing somebody else ruled, and she
            // gets it as ruled. Her WALKING rung is untouched by this and survives the whole voyage;
            // the two are different kinds of state for exactly this reason.
            _playerBandOffset = 0;
            SetFraming(WorldHeightFor(desired), TweenSecondsFor(desired));
        }

        /// <summary>
        /// <b>Hold a set framing</b> (recording fault, 2026-12-13). While true, a control change does not
        /// swap the follow target and the zoom policy commits nothing, so a shot that placed the camera
        /// with <see cref="Target"/> and <see cref="SetFraming"/> keeps it when the player stands up, sits
        /// down or steps ashore. The mode is still recorded, so letting go hands the camera straight back
        /// to the policy, which commits the framing for wherever the player now is (through its usual
        /// hold) on the next tick. False by default and nothing in the game sets it: in play, the re-frame
        /// on standing is the designed eased deck zoom (<c>_deckZoomTweenSeconds</c>), not a fault. Not
        /// saved.
        /// </summary>
        public bool FramingHeld
        {
            get => _framingHeld;
            set
            {
                _framingHeld = value;
                if (value || !_modeKnown) return;
                Transform next = _mode == ControlMode.Aboard ? _boatTarget : _onFootTarget;
                if (next != null) Target = next;   // letting go follows whoever is in control now
            }
        }
        private bool _framingHeld;

        /// <summary>The framing the camera has actually committed to right now, and whether it has
        /// committed at all. Read-only; public so a test can ask what the player is being shown rather
        /// than inferring it from an orthographic size that has been snapped to a ladder step.</summary>
        public CameraFraming Framing => _zoomPolicy.Committed;

        /// <summary>False until control has declared itself and the first framing has committed.</summary>
        public bool FramingKnown => _zoomPolicy.HasCommitted;

        /// <summary>The world height (m) a framing context maps to — the owner-tunable step table
        /// (Boat = the last <see cref="ActiveBoatChanged"/> hull height), with the player's own hand
        /// on it: her rung on foot, her band offset at the helm and on deck. Public for tests/tools.</summary>
        public float WorldHeightFor(CameraFraming framing)
        {
            switch (framing)
            {
                case CameraFraming.Boat: return BandedHeight(_boatWorldHeightMeters);
                case CameraFraming.Deck: return BandedHeight(_deckWorldHeightMeters);
                case CameraFraming.DeckHaul: return _haulWorldHeightMeters;   // ruled outright
                case CameraFraming.Vehicle: return _vehicleWorldHeightMeters; // ruled outright
                default: return PlayerZoomWorldHeightMeters;                  // the walker's own rung
            }
        }

        // Deck steps use the (snappier) deck dial; boat/on-foot keep the original upgrade-beat dial.
        private float TweenSecondsFor(CameraFraming framing)
            => framing == CameraFraming.Deck || framing == CameraFraming.DeckHaul
                ? _deckZoomTweenSeconds : _framingTweenSeconds;

        // ================= PLAYER ZOOM: the wheel is the player's eye (owner ruling 2026-08-19) =====
        //
        // The rules are all in CameraZoomPolicy (pure, EditMode-tested); this half only APPLIES them,
        // exactly as the deck step above does. Four facts worth stating here because they are
        // properties of the wiring rather than of the rules:
        //
        //  1. THE WHEEL DOES NOT GO THROUGH TickZoom. The policy commits on a CHANGE of framing, and a
        //     wheel turn changes nothing about WHICH framing is wanted — only which rung of it, or how
        //     far off the ruled one she is looking. So a nudge re-frames directly.
        //  2. DISEMBARKING RESTORES THE WALKER'S TIER FOR FREE. Stepping ashore commits OnFoot, and
        //     TickZoom asks WorldHeightFor(OnFoot) — which is the remembered rung. Nothing saves,
        //     reinstates, or even notices the restore; there is simply no other on-foot height.
        //  3. THE CLAMPS ARE READ LIVE, not cached. The owner tunes them on the GameConfig asset while
        //     the game runs (rule 6), and a range edited to exclude the current rung must pull the view
        //     back inside on the very next nudge rather than at the next scene load. The aboard band's
        //     two allowances are read the same way, through the same live property.
        //  4. THE BAND IS RELEASED IN TWO PLACES, and both are tier changes rather than wheel events:
        //     a committed framing change (TickZoom) and a hull whose framing actually differs
        //     (OnActiveBoatChanged). Nothing else may clear it, and nothing else needs to.

        /// <summary>The owner's walking-zoom range and wheel feel, live from the config asset — with
        /// the shipped defaults when no asset is wired (EditMode, a bare test rig), the same
        /// null-tolerant read every other consumer of <see cref="GameServices.Config"/> makes.</summary>
        private static PlayerZoomSettings ZoomSettings
            => GameServices.Config != null
                ? GameServices.Config.PlayerZoom.Sanitized()
                : PlayerZoomSettings.Default;

        /// <summary>How many crisp stops the wheel may take a RULED framing closer / wider — the
        /// owner's aboard band, live from the config asset (rule 6). Magnitudes: a negative typed into
        /// either simply means "no stops that way".</summary>
        private static int BandStopsCloser => Mathf.Abs(ZoomSettings.AboardStopsCloser);

        /// <inheritdoc cref="BandStopsCloser"/>
        private static int BandStopsWider => Mathf.Abs(ZoomSettings.AboardStopsWider);

        /// <summary>The player's band offset, held live inside the owner's allowance — so a config
        /// edited to a narrower band pulls the view back in on the very next read, not at the next
        /// scene load (the same live-clamp discipline <see cref="PlayerZoomStep"/> keeps).</summary>
        public int PlayerBandOffset
            => CameraZoomPolicy.ClampBandOffset(_playerBandOffset, BandStopsCloser, BandStopsWider);

        /// <summary>A ruled framing with the player's band offset applied — the helm's and the deck's
        /// heights as she is actually being shown them. At offset zero this is the ruled height
        /// byte-for-byte; see <see cref="CameraZoomPolicy.BandWorldHeightMeters"/> for why that
        /// matters more than it looks.</summary>
        private float BandedHeight(float ruledWorldHeightMeters)
            => CameraZoomPolicy.BandWorldHeightMeters(ruledWorldHeightMeters, _playerBandOffset,
                                                     BandStopsCloser, BandStopsWider,
                                                     CurrentPpu(), FramingScreenHeightPx);

        /// <summary>The RULED height a banded framing is measured from — the hull's or the deck's own
        /// number, before the player's offset. A framing with no band answers whatever
        /// <see cref="WorldHeightFor"/> would, so the two can never disagree about it.</summary>
        private float RuledHeightFor(CameraFraming framing)
        {
            switch (framing)
            {
                case CameraFraming.Boat: return _boatWorldHeightMeters;
                case CameraFraming.Deck: return _deckWorldHeightMeters;
                default: return WorldHeightFor(framing);
            }
        }

        /// <summary>The walking step, seeded from the configured default on the current viewport: outdoors her
        /// outdoor rung, indoors (a roofed room shown) <see cref="CameraZoomPolicy.IndoorStep"/>.</summary>
        public int PlayerZoomStep => Indoors ? IndoorZoomStep : OutdoorZoomStep;

        /// <summary>Is a roofed room shown (Core's <see cref="ShownRoofedRooms"/>, a fact about the view)?</summary>
        public static bool Indoors => ShownRoofedRooms.Count > 0;

        /// <summary>The walker's outdoor rung: her hand's, or the configured default.</summary>
        public int OutdoorZoomStep
        {
            get
            {
                if (!_playerZoomStepKnown)
                {
                    _playerZoomStep = OutdoorDefaultStep;
                    _playerZoomStepKnown = true;
                }
                return CameraZoomPolicy.ClampPlayerStep(_playerZoomStep, ClosestStep, FarthestStep);
            }
        }

        /// <summary>The walker's indoor rung (<see cref="CameraZoomPolicy.IndoorStep"/>).</summary>
        public int IndoorZoomStep
            => CameraZoomPolicy.IndoorStep(OutdoorDefaultStep, OutdoorZoomStep, _outdoorZoomByHand,
                                           _indoorZoomStep, _indoorZoomByHand, ZoomSettings.IndoorStopsCloser,
                                           ClosestStep, FarthestStep);

        private int OutdoorDefaultStep => CameraZoomPolicy.StepForWorldHeight(
            ZoomSettings.DefaultWorldHeightMeters, CurrentPpu(), FramingScreenHeightPx);

        /// <summary>
        /// A door crossed: when the view goes from outdoors to a shown room or back while she is on foot, ease to
        /// the rung for where she now is, with the wheel's own step ease. Nothing moves when the two rungs are one
        /// (her hand chose one view for both). Public so EditMode tests drive it.
        /// </summary>
        public void ReframeOnIndoorsChange()
        {
            bool indoors = Indoors;
            if (indoors == _indoorsLast) return;
            _indoorsLast = indoors;
            if (CameraZoomPolicy.FramingOnScreen(_zoomPolicy.Committed, _zoomPolicy.HasCommitted) != CameraFraming.OnFoot)
                return;
            if (Mathf.Approximately(_worldHeightMeters, WorldHeightFor(CameraFraming.OnFoot)))
                return;
            SetFraming(WorldHeightFor(CameraFraming.OnFoot), Mathf.Max(0f, ZoomSettings.StepSeconds));
        }

        /// <summary>The selected walking stop on the current viewport's pixel grid.</summary>
        public float PlayerZoomWorldHeightMeters
            => CameraZoomPolicy.WorldHeightForStep(PlayerZoomStep, CurrentPpu(), FramingScreenHeightPx);

        /// <summary>How much raw scroll earns one tier (owner-tunable). Read by the wheel reader so
        /// there is one config lookup for the whole rig, not one per component.</summary>
        public float WheelUnitsPerNotch => Mathf.Max(1f, ZoomSettings.WheelUnitsPerNotch);

        /// <summary>
        /// Whether a wheel notch would do anything RIGHT NOW: the wheel is enabled, a modal is not
        /// holding the interaction gate, and the framing on screen is one the player may move (on foot,
        /// at the helm or on deck — never a live haul or a road vehicle). The reader checks this before
        /// touching the device so a blocked wheel also banks no scroll.
        ///
        /// <para>⚠️ <b>"On screen", not "committed".</b> An un-committed camera is a WALKING camera —
        /// the on-foot dead path the owner hit on 2026-08-22, written up in full on
        /// <see cref="CameraZoomPolicy.FramingOnScreen"/>.</para>
        /// </summary>
        public bool WheelIsLive
            => ZoomSettings.WheelEnabled
               && CameraZoomPolicy.WheelIsLive(_zoomPolicy.Committed, _zoomPolicy.HasCommitted,
                                               InteractionGate.IsBlocked);

        /// <summary>
        /// Step the view by whole wheel notches — <b>+1 = one stop CLOSER</b>. What moves depends on
        /// what she is looking at: on foot her RUNG, at the helm or on deck her OFFSET from the framing
        /// that context ruled. Returns true when the view actually moved (false at a clamp, at the end
        /// of the ladder, or when <see cref="WheelIsLive"/> is not). Public so the wheel reader, the
        /// tests and any future in-world control all drive the one entry point.
        /// </summary>
        public bool NudgePlayerZoom(int notches)
        {
            if (notches == 0 || !WheelIsLive) return false;

            // The framing she is LOOKING AT, which before the first commit is the walker's — the
            // builders author the on-foot height into the camera and she cannot be at a helm she has
            // not taken. See CameraZoomPolicy.FramingOnScreen for the playtest bug that lived here.
            CameraFraming framing = CameraZoomPolicy.FramingOnScreen(_zoomPolicy.Committed,
                                                                    _zoomPolicy.HasCommitted);
            return framing == CameraFraming.OnFoot
                ? NudgeWalkersRung(notches)
                : NudgeAboardBand(framing, notches);
        }

        /// <summary>ON FOOT: she owns the rung outright, between the owner's two metre clamps.</summary>
        private bool NudgeWalkersRung(int notches)
        {
            int from = PlayerZoomStep;          // also seeds the rung on the first ever nudge
            int to = CameraZoomPolicy.StepPlayerZoom(from, notches, ClosestStep, FarthestStep);
            if (to == from) return false;       // saturated at a clamp — no re-frame, no tween

            // Her hand, kept apart for indoors and outdoors (CameraZoomPolicy.IndoorStep).
            if (Indoors) { _indoorZoomStep = to; _indoorZoomByHand = true; }
            else { _playerZoomStep = to; _playerZoomStepKnown = true; _outdoorZoomByHand = true; }
            SetFraming(WorldHeightFor(CameraFraming.OnFoot), Mathf.Max(0f, ZoomSettings.StepSeconds));
            return true;
        }

        /// <summary>
        /// ABOARD / ON DECK: she owns an OFFSET from the framing that context ruled, inside the band
        /// the owner allows (owner ruling 2026-08-22). Refused — with no re-frame at all — when the
        /// notch would change no step, whether because the allowance saturated or because the ladder
        /// itself ran out under a very wide hull.
        /// </summary>
        private bool NudgeAboardBand(CameraFraming framing, int notches)
        {
            int to = CameraZoomPolicy.StepBandOffset(
                _playerBandOffset, notches, RuledHeightFor(framing),
                BandStopsCloser, BandStopsWider, CurrentPpu(), FramingScreenHeightPx, out bool moved);
            if (!moved) return false;

            _playerBandOffset = to;
            SetFraming(WorldHeightFor(framing), Mathf.Max(0f, ZoomSettings.StepSeconds));
            return true;
        }

        /// <summary>The owner's CLOSEST clamp as a ladder step. Metres in the config, steps here — the
        /// conversion is the ladder's own nearest-step search, so a hand-typed height can only ever
        /// pick a neighbouring crisp stop, never a blurry framing.</summary>
        private int ClosestStep => CameraZoomPolicy.StepForWorldHeight(
            ZoomSettings.ClosestWorldHeightMeters, CurrentPpu(), FramingScreenHeightPx);

        /// <inheritdoc cref="ClosestStep"/>
        private int FarthestStep => CameraZoomPolicy.StepForWorldHeight(
            ZoomSettings.FarthestWorldHeightMeters, CurrentPpu(), FramingScreenHeightPx);

        /// <summary>One frame of the follow alone, on an explicit (scaled) delta — what
        /// <c>LateUpdate</c> runs on <c>Time.deltaTime</c> before <see cref="TickFrame"/>. Public so an
        /// EditMode fixture can own the clock and measure the lead a moving boat really gets.</summary>
        public void TickFollow(float dt) => FollowTarget(dt);

        /// <summary>Whether the camera is following a BOAT's way (boat feel PR 1): at the helm, or riding
        /// someone else's deck as a passenger (the intro). Only then does the boat lead read the owner's
        /// dials; walking, her own deck and a cabin keep the scene's look-ahead.</summary>
        public bool BoatLeadIsLive
            => _modeKnown && !_inCabin
               && (_mode == ControlMode.Aboard || (_mode == ControlMode.OnDeck && _carriedAboard));

        /// <summary>Half the view's height (m) at the rung the framing sits on — the boat lead's cap is a
        /// fraction of it. The rung, not the live ortho: the PixelPerfectCamera re-imposes the rung, and a
        /// cap read off a pull-back or a tween would breathe with it.</summary>
        private float HalfViewAtRungMeters => 0.5f * WorldUnitsPerRenderedPixel * FramingScreenHeightPx;

        /// <summary>
        /// Seconds of her travel the follow filter trails a target moving at a steady speed, at a frame
        /// of <paramref name="dt"/>. <c>Lerp(smooth, goal, α)</c> with α = 1 − e^(−S·dt) settles
        /// (1 − α)/α frames behind: 0.1585 s at 60 fps and Smooth 6, 0.163 s at 144, 1/6 in the limit.
        /// Zero for no time or no stiffness. Pure (boat feel PR 1).
        /// </summary>
        public static float FollowLagSeconds(float smooth, float dt)
        {
            if (smooth <= 0f || dt <= 0f) return 0f;
            float keep = Mathf.Exp(-smooth * dt);
            return keep / (1f - keep) * dt;
        }

        /// <summary>
        /// The look-ahead the follow aims for this frame (boat feel PR 1). The NET lead — what the view
        /// shows ahead of her once the follow has caught up — is <c>velocity × seconds</c>, capped at
        /// <paramref name="capMeters"/> along her heading; <paramref name="lagCompensation"/> of the
        /// follow's own lag (<see cref="FollowLagSeconds"/>) then goes on top so the lag cannot eat it.
        /// With no compensation this is exactly the old
        /// <c>ClampMagnitude(velocity × _lookaheadSeconds, _lookaheadMaxMeters)</c>. Pure, no allocation.
        /// </summary>
        public static Vector2 LeadOffset(Vector2 velocity, float seconds, float capMeters,
                                         float lagCompensation, float smooth, float dt)
        {
            Vector2 net = Vector2.ClampMagnitude(velocity * seconds, capMeters);
            if (lagCompensation <= 0f) return net;
            return net + velocity * (Mathf.Clamp01(lagCompensation) * FollowLagSeconds(smooth, dt));
        }

        /// <summary>
        /// One step of the rowed hull's lead speed: <paramref name="smoothed"/> eased toward
        /// <paramref name="raw"/> with a time constant of <paramref name="seconds"/>, frame-rate
        /// independent. A steady speed passes through unchanged; a stroke's surge is averaged out. 0 or
        /// less seconds (or no time) = the raw speed. Pure, no allocation.
        /// </summary>
        public static Vector2 SmoothLeadVelocity(Vector2 smoothed, Vector2 raw, float dt, float seconds)
        {
            if (!(seconds > 0f) || !(dt > 0f)) return raw;
            return Vector2.Lerp(smoothed, raw, 1f - Mathf.Exp(-dt / seconds));
        }

        /// <summary>True when the follow target is a hull with oars (a Core <see cref="IOarStroke"/> on it,
        /// above it or below it). Looked up once per target, so no per-frame search.</summary>
        private bool TargetIsRowed()
        {
            if (!ReferenceEquals(_rowedProbeTarget, Target))
            {
                _rowedProbeTarget = Target;
                _targetIsRowed = Target != null
                                 && (Target.GetComponentInParent<IOarStroke>() != null
                                     || Target.GetComponentInChildren<IOarStroke>() != null);
            }
            return _targetIsRowed;
        }

        // ---- the helm's footprint: the band offset (ADR 0050) --------------------------------------

        /// <summary>
        /// The whole shift a covered area asks of the camera, in SCREEN pixels: <paramref name="share"/>
        /// of a full-width band's height (0.5 ruled — the boat's place on screen rises by half the band),
        /// and 0 for a card or for nothing covered. Pure.
        /// </summary>
        public static float BandShiftTargetPx(in HelmFootprintArea covered, float share)
            => covered.SpansFullWidth ? covered.FullWidthHeightPx * Mathf.Clamp01(share) : 0f;

        /// <summary>One step of the ease's linear clock toward 1 (a band is up) or 0 (none is): a whole
        /// ease takes <paramref name="easeSeconds"/>, and 0 or less is a cut. Pure.</summary>
        public static float EaseBandWeight(float weight, bool bandUp, float dt, float easeSeconds)
        {
            float target = bandUp ? 1f : 0f;
            if (!(easeSeconds > 0f)) return target;
            return Mathf.MoveTowards(weight, target, Mathf.Max(0f, dt) / easeSeconds);
        }

        /// <summary>The shift at a point on the ease, screen px — smoothstepped, so it leaves and arrives
        /// without a kick. 0 at the clock's start, the whole shift at its end. Pure.</summary>
        public static float BandShiftPx(float weight, float fullShiftPx)
            => weight <= 0f ? 0f : Mathf.SmoothStep(0f, 1f, weight) * fullShiftPx;

        /// <summary>
        /// Metres one SCREEN pixel covers for the framing on screen. With the Pixel Perfect Camera on it
        /// is <c>1/(zoom·ppu)</c> for the integer zoom it picks for this screen against its reference
        /// (it sets the ortho itself when it renders, so the camera's own number can be a frame stale);
        /// with it off — the feel, a tween, a downscale step — it is the camera's ortho over the
        /// screen's height. 0 for a screen with no height. Pure.
        /// </summary>
        public static float MetersPerScreenPixel(bool pixelPerfect, int screenWidthPx, int screenHeightPx,
                                                 int refWidthPx, int refHeightPx, int ppu,
                                                 float orthographicSize)
        {
            if (screenHeightPx <= 0) return 0f;
            if (pixelPerfect)
                return 1f / (PixelPerfectZoom(screenWidthPx, screenHeightPx, refWidthPx, refHeightPx)
                             * Mathf.Max(1, ppu));
            return 2f * orthographicSize / screenHeightPx;
        }

        /// <summary>
        /// This frame's band offset, metres. Reads the Core seam, steps the ease by
        /// <paramref name="dt"/> (the follow's own clock), and turns the smoothstepped pixels into
        /// metres by the framing on screen. A band going away keeps its pixels while it eases out, so
        /// it leaves as smoothly as it came. Exactly 0 from the start and once an ease out has ended —
        /// a follow that never sees a band is the one that shipped. No allocation (rule 7).
        /// </summary>
        private float TickBandShift(float dt)
        {
            HelmFootprintArea covered = HelmFootprint.Current;
            HelmFootprintSettings s = FootprintSettings;
            float targetPx = BandShiftTargetPx(in covered, s.CameraBandShare);
            bool up = targetPx > 0f;
            if (!up && _bandWeight <= 0f) { _bandShiftPx = 0f; return 0f; }
            if (up) _bandShiftPx = targetPx;
            _bandWeight = EaseBandWeight(_bandWeight, up, dt, s.CameraEaseSeconds);
            if (_bandWeight <= 0f) { _bandShiftPx = 0f; return 0f; }
            return BandShiftPx(_bandWeight, _bandShiftPx) * MetersPerScreenPixelNow();
        }

        /// <summary><see cref="MetersPerScreenPixel"/> for this camera now: its screen (or the test
        /// seam's), its Pixel Perfect Camera's state and reference, its ortho.</summary>
        private float MetersPerScreenPixelNow()
        {
            if (_cam == null) _cam = GetComponent<Camera>();
            if (_cam == null) return 0f;
            if (_ppc == null) _ppc = GetComponent<PixelPerfectCamera>();
            Vector2Int screen = ScreenPixelsOverride;
            int w = screen.x > 0 ? screen.x : _cam.pixelWidth;
            int h = screen.y > 0 ? screen.y : _cam.pixelHeight;
            bool pixelPerfect = _ppc != null && _ppc.enabled;
            return MetersPerScreenPixel(pixelPerfect, w, h,
                                        pixelPerfect ? _ppc.refResolutionX : 0,
                                        pixelPerfect ? _ppc.refResolutionY : 0,
                                        CurrentPpu(), _cam.orthographicSize);
        }

        /// <summary>The follow has his own boat under it: she is the target at the helm, or the target is him
        /// standing on her deck. Another vessel's passenger is not on her, and is followed at his root.</summary>
        private bool RidesHisOwnBoat =>
            _boatTarget != null &&
            ((_mode == ControlMode.Aboard && Target == _boatTarget) ||
             (_mode == ControlMode.OnDeck && Target == _onFootTarget && Target.IsChildOf(_boatTarget)));

        private void FollowTarget(float dt)
        {
            if (Target == null) return;

            Vector3 tp = Target.position;

            // Estimate target velocity from frame-to-frame motion (no coupling to the boat's body).
            Vector2 velocity = (_hasLast && dt > 0f)
                ? (Vector2)(tp - _lastTargetPos) / dt
                : Vector2.zero;
            _lastTargetPos = tp;
            _hasLast = true;
            _targetSpeedMps = velocity.magnitude;   // the pull-back's speed term (juice PR 2): one length, no allocation

            // Lead in the direction of travel, capped so it never throws the boat off-screen. Following a
            // boat, the owner's dials (boat feel PR 1) stand in for the scene's look-ahead; each one at 0
            // hands the scene's own number back, so a zero config is the old follow exactly.
            float leadSeconds = _lookaheadSeconds, leadCap = _lookaheadMaxMeters, lagPayBack = 0f;
            Vector2 leadVelocity = velocity;
            if (BoatLeadIsLive)
            {
                JuiceSettings s = FeelSettings;
                if (s.BoatLeadSeconds > 0f) leadSeconds = s.BoatLeadSeconds;
                if (s.BoatLeadMaxViewFraction > 0f) leadCap = s.BoatLeadMaxViewFraction * HalfViewAtRungMeters;
                lagPayBack = s.BoatLeadLagCompensation;
                // A rowed hull surges on every stroke; the lead reads her stroke-averaged speed so the
                // view does not lunge forward on each pull and fall back in each rest. Her own surge
                // still shows: the follow tracks her position, only the lead is averaged.
                if (s.BoatLeadRowedSpeedSmoothSeconds > 0f && TargetIsRowed())
                    leadVelocity = SmoothLeadVelocity(_leadVelocity, velocity, dt, s.BoatLeadRowedSpeedSmoothSeconds);
            }
            _leadVelocity = leadVelocity;
            Vector2 desiredLookahead = LeadOffset(leadVelocity, leadSeconds, leadCap, lagPayBack, Smooth, dt);
            _lookahead = Vector2.Lerp(_lookahead, desiredLookahead,
                                      1f - Mathf.Exp(-_lookaheadSmooth * dt));

            Vector3 goal = tp + (Vector3)_lookahead;
            // The camera follows the visible boat at the helm, including the difference
            // between the baked and live waterline. Never move the simulation root.
            // On her deck the target is the walking player: his root rides her plan, his figure her picture,
            // and the close deck view would cut him off at spring high and low water without the same rise.
            if (RidesHisOwnBoat && _boatTarget.TryGetComponent<IHullPresence>(out var hull))
                goal.y += hull.PictureRise;
            // ADR 0050: with a full-width helm band up, the goal stands below her by the band's shift,
            // so she sits higher on screen — added with the look-ahead, ahead of the feel, the snap
            // and the clamp. Exactly 0, and the old goal untouched, whenever no band is covered.
            _bandShiftMeters = TickBandShift(dt);
            if (_bandShiftMeters != 0f) goal.y -= _bandShiftMeters;
            goal.z = transform.position.z; // keep the camera's depth

            // Integrate on the filter's OWN position and publish a copy of it — see _smoothPos.
            if (!_hasSmoothPos || transform.position != _lastAppliedPos)
            {
                _smoothPos = transform.position;    // first frame, or somebody teleported us
                _hasSmoothPos = true;
            }
            _smoothPos.z = goal.z;
            _smoothPos = Vector3.Lerp(_smoothPos, goal,
                                      1f - Mathf.Exp(-Smooth * dt));
            transform.position = _smoothPos;
            _shakeInTransform = Vector3.zero;   // the follow's write holds no shake (juice PR 2)
        }

        private void TickFramingTween()
        {
            _tweenElapsed += Time.deltaTime;
            float t = _tweenSeconds > 0f ? Mathf.Clamp01(_tweenElapsed / _tweenSeconds) : 1f;
            _framingOrtho = Mathf.Lerp(_tweenFromOrtho, _tweenToOrtho, Mathf.SmoothStep(0f, 1f, t));
            if (_cam != null) _cam.orthographicSize = _framingOrtho;

            if (t >= 1f) ApplyFramingHard(_worldHeightMeters);
        }
    }
}
