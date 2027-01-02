using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;   // LicenseDef: the scene-wired licences the landing rule (UnlicensedCatch) reads

namespace HiddenHarbours.Fishing
{
    /// <summary>
    /// The fishing interaction (VS-13 core loop + the Rod Fishing v2 FLICK-CAST, design/
    /// rod-fishing-v2-brainstorm.md §2.2). A hold/drag/release gesture opens the loop, then the small
    /// state machine runs it home:
    ///
    ///   Idle ──press──▶ WindBack ──release──▶ Cast ──(flight)──▶ Waiting ──(bite delay)──▶ Bite
    ///        ◀── result (Landed / Snapped / NoBite, brief) ◀── Fighting/Tending ◀──press/auto-hook──┘
    ///
    /// <para><b>The flick-cast (replaces the old press-to-cast / the two discrete casts).</b> Holding the
    /// action starts the WIND-BACK: the pointer is sampled while the player drags the mouse behind the
    /// character (the rod rig follows it — the baked Fisher_castBack sheet animates off the WindBack
    /// phase). Releasing evaluates the whole gesture through the pure <see cref="FlickCastMath"/>:
    /// direction = the flick vector, RANGE = how far you wound back (capped per rod — the cap is
    /// the held rod's numeric profile), SNAP = how hard you swept forward,
    /// which decides how much of that range you deliver. A good flick flies the line (Cast phase) out to
    /// <see cref="LastCast"/>.LandingPoint; a weak one is just a SHORT cast, and a gesture that never
    /// wound back simply doesn't fly — reel in, recast, no penalty.</para>
    ///
    /// The WHICH-fish decision is the existing <see cref="CatchResolver"/>, run at bite-time — the
    /// mini-game is only how an already-resolved catch is delivered (we don't re-implement catch logic).
    /// A clean land adds the fish to the boat's hold via the unchanged <see cref="IHold"/> /
    /// <see cref="FishCaught"/> path. A snap is cozy: "it threw the hook", no penalty.
    ///
    /// State is published read-only via the Core <see cref="FishingStateChanged"/> signal so the
    /// transient rod gauge (and, later, ui-ux's formal HUD — VS-14) can render it WITHOUT referencing
    /// this module. The fight maths live in the testable <see cref="FishFight"/> POCO.
    ///
    /// Input is fed each frame by DevFishingInput now (Space/mouse + pointer), the InputService later —
    /// this component owns no input; it just advances on <see cref="Tick"/>.
    /// </summary>
    public class FishingController : MonoBehaviour
    {
        [Header("Region & gear")]
        [SerializeField] private string _regionId = "region.coddle_cove";
        [SerializeField] private Gear _gear = Gear.Handline;
        [Tooltip("The fish that can be caught in this region (region scenes provide these).")]
        [SerializeField] private FishSpeciesDef[] _regionFish;
        [Tooltip("The authored licences in play (e.g. the cod licence) — supplied by the region/world the " +
                 "same way the region fish are. Used ONLY to look up which licence (if any) a species " +
                 "requires at land-time (UnlicensedCatch); the player's held licences come from the " +
                 "Core ILicenseService. In a live game the shipped licence catalog gates as well, so " +
                 "this list only ADDS gates; with no licence wallet and an empty list nothing is gated.")]
        [SerializeField] private LicenseDef[] _licenses;
        [Tooltip("A GameObject carrying an IHold (the boat's ShipHold).")]
        [SerializeField] private GameObject _holdProvider;
        [Tooltip("The ANGLER — the pawn actually holding the rod (the on-foot Player). Every spatial read " +
                 "(the cast's aim anchor, the fight's steer origin, the bathymetry under a dropped rig) " +
                 "measures from HERE, so fishing follows the walking player onto the dock/shore AND around " +
                 "the deck, wherever this component itself is mounted. Left empty it falls back to this " +
                 "component's own transform — every existing rig/test behaves exactly as before.")]
        [SerializeField] private Transform _angler;
        [Header("What's on the hook (bait & tackle — owner's ruling 2026-07-25)")]
        [Tooltip("The BAIT currently on the hook. Its FavorsSpeciesIds steer what bites, and one is " +
                 "spent each time a fish takes it. Empty (or an empty tackle box) = you're fishing the " +
                 "lure alone — which always works. See TackleBox for the wallet.")]
        [SerializeField] private BaitDef _bait;
        [Tooltip("The TACKLE tied on. Always works, never consumed — the fallback that guarantees you " +
                 "can fish with an empty bait box, and the reason running out is never a dead end.")]
        [SerializeField] private TackleDef _tackle;
        [Tooltip("Every bait the player can put on here (the dev cycle walks this list). The shop " +
                 "supplies these later; for now the start builder wires the authored set.")]
        [SerializeField] private BaitDef[] _baitBox;
        [Tooltip("Every tackle the player can tie on (the dev cycle walks this list).")]
        [SerializeField] private TackleDef[] _tackleBox;

        [Tooltip("0 = world seed + game time per cast/drop; non-zero keeps an explicit RNG stream for testing.")]
        [SerializeField] private int _rngSeed = 0;
        [Tooltip("Shared GameConfig for the owner's flick-cast tuning (GameConfig.FlickCast — no magic " +
                 "numbers, rule 6). Left unset, the code falls back to FlickCastSettings.Default, so a " +
                 "test/greybox rig without a config still casts.")]
        [SerializeField] private GameConfig _config;

        [Header("Interaction tuning (forgiving — no magic numbers)")]
        [Tooltip("How long a Landed/Snapped/NoBite result is shown before returning to Idle (real seconds).")]
        [SerializeField] private float _resultDisplay = 1.5f;

        [Header("Rod fight v2 (the deep→surface arc — presentation dials, rule 6)")]
        [Tooltip("How far (world m) a surfaced fish roams around the line's entry point — the size of " +
                 "her on-screen dart choreography (RodFightMotionMath). Feel/readability, not balance: " +
                 "the steer reads DIRECTION, so the radius never changes difficulty.")]
        [Min(0f)] [SerializeField] private float _fishRoamRadiusM = 2.5f;
        [Tooltip("Pointer closer than this (world m) to the character reads as NO steer (neutral) — a " +
                 "resting mouse is never a hidden penalty. A dead-band, not a feel dial.")]
        [Min(0f)] [SerializeField] private float _steerDeadzoneM = 0.3f;
        [Tooltip("How close (world m) a fully-landed fish is drawn in to the angler — where 'alongside' " +
                 "is. REELING WALKS HER IN from where she was hooked to here, and a run that takes line " +
                 "pushes her back out: with no HUD, watching her close that gap IS the progress read.")]
        [Min(0.1f)] [SerializeField] private float _alongsideMetres = 1.1f;
        [Tooltip("How much of the surfaced roam the line's ENTRY POINT works while she is still deep and " +
                 "unseen (0..1 of the roam radius). This is the read you lean against before you can see " +
                 "her: a fish well down moves the entry point a little, not a lot. 0 pins the line dead " +
                 "still while deep — which leaves the deep half unreadable now that the bars are gone.")]
        [Range(0f, 1f)] [SerializeField] private float _deepEntryRoamFraction = 0.45f;

        private RodFishingProfile _rod = RodFishingProfile.Default;
        private RodFishingProfile? _configuredRod;

        /// <summary>Session-only rig override; live play reads the held rod at each new cast.</summary>
        public void ConfigureRod(RodFishingProfile? profile)
        {
            if (profile.HasValue && !profile.Value.IsValid)
                throw new System.ArgumentException("Invalid rod profile.", nameof(profile));
            _configuredRod = profile;
        }

        public RodFishingProfile RodSnapshot => _rod;

        [Tooltip("Whose rod skill this rig reads and feeds (co-op: each player's own key). The default is " +
                 "the player at this machine.")]
        [SerializeField] private string _anglerKey = RodSkillBook.LocalPlayerKey;

        /// <summary>The player key the rod skill is read and earned under (see the serialized field).</summary>
        public string AnglerKey { get => _anglerKey; set => _anglerKey = value; }

        // The fight in progress earns rod skill when won: false for a hand-gathered tend. Its difficulty
        // is fixed at the hook, so the experience is the same however the fight goes.
        private bool _fightEarnsSkill;
        private float _fightDifficulty01;

        private IRodSkill AnglerSkill => GameServices.RodSkills.For(_anglerKey);

        /// <summary>The cast's numbers, captured once at its start: the held rod (or the rig's own) PLUS
        /// the angler's rod skill (owner ruling 2026-11-25, effective = rod + skill).</summary>
        private void CaptureRod()
        {
            CaptureRodAlone();
            _rod = AnglerSkill.Apply(in _rod);
        }

        private void CaptureRodAlone()
        {
            if (_configuredRod.HasValue) { _rod = _configuredRod.Value; return; }
            // A rod made from parts is fished with this angler's own line and reel on it (rods from parts).
            if (RodFit.TryReadHeld(GameServices.Hands, GameServices.RodFittings.For(_anglerKey), out _rod)) return;
            _rod = RodFishingProfile.Default;
            // Unwired rigs retain their authored configuration; held rods own these limits.
            if (_config == null) return;
            _rod.CastMetres = _config.FlickCast.MaxCastDistanceMetres;
            _rod.LineMetres = _config.DepthDrop.MaxLineMeters;
            _rod.ReelUpMetresPerSecond = _config.DepthDrop.ReelUpMps;
        }

        private IHold _hold;
        private System.Random _rng;

        // ---- live interaction state ---------------------------------------------------------
        private FishingPhase _phase = FishingPhase.Idle;
        private float _phaseTimer;
        private bool _actionWasHeld;
        private FishFight _fight;
        private FishSpeciesDef _pendingFish;
        private float _pendingWeight;
        private FishingState _state = FishingState.Idle;

        // ---- the bite sequence (owner drop §10.2; the sim is BiteSequenceSim) -----------------
        private BiteSequenceSim _biteSim;       // non-null only while a nibble/take sequence runs
        private readonly StrikeYank _strikeYank = new StrikeYank();   // the pull-back candidate's accumulator

        // ---- rod fight v2 state (the deep→surface arc; the sim is RodFightSim) ---------------
        private RodFightSim _rodFight;          // non-null only while a v2 fight runs
        private float _lastSteerAlignment;      // this tick's steer read, for the RodBend01 publish
        private Vector2 _fightAnchorWorld;      // where she was HOOKED (world) — the far end of the approach
        private bool _hasFightAnchor;

        // ---- flick-cast gesture state (see the class doc; the maths is FlickCastMath) --------
        // Kept by time, not by frames, and without per-frame garbage (rule 7): see FlickMemory.
        private readonly FlickMemory _gesture = new FlickMemory();
        private float _gestureClock;   // seconds since the wind-back began (integrated from injected dt)
        private FlickCastResult _lastCast;

        // The most recent pointer fed to the wind-back (for the live castBack/aim publish) and the
        // resolved cast's total flight time (for the Cast phase's progress publish). Presentation
        // reads only — the cast itself still resolves from the whole gesture at release.
        private Vector2 _lastPointerWorld;
        private bool _lastPointerValid;
        private float _castFlightSeconds;

        /// <summary>Read-only snapshot of the live interaction (for tests / direct readers).</summary>
        public FishingState State => _state;
        public FishingPhase Phase => _phase;
        public Gear Gear { get => _gear; set => _gear = value; }

        /// <summary>The resolved result of the most recent successful flick (direction, power, quality,
        /// landing point). Valid from the Cast phase on; presentation (line/bobber art) reads the landing
        /// point here — it is deliberately NOT added to the Core FishingState struct.</summary>
        public FlickCastResult LastCast => _lastCast;

        /// <summary>The pawn holding the rod (see the serialized field) — settable so a dev/bootstrap rig
        /// can wire it in code the way the scene builders wire it serialized.</summary>
        public Transform Angler { get => _angler; set => _angler = value; }

        /// <summary>Where the angler stands (world m): the wired pawn, else this component's own
        /// transform (the pre-seam behaviour — tests and legacy rigs unchanged).</summary>
        public Vector2 AnglerPosition => _angler != null ? (Vector2)_angler.position : (Vector2)transform.position;

        /// <summary>The region catches resolve against: the TRAVEL-AWARE current region
        /// (<see cref="GameServices.CurrentRegionId"/> — written by the active region's anchor) when one
        /// is reported, else the serialized/authored fallback. Fixes "sail to Nine Mile Creek, fish, and the
        /// roll still asks Coddle Cove's pool" — the region follows the player now.</summary>
        private string EffectiveRegionId
            => string.IsNullOrEmpty(GameServices.CurrentRegionId) ? _regionId : GameServices.CurrentRegionId;

        // The sailing boat is inactive before launch. Borrow its authored kit, never its hold.
        public GameObject CreateShoreRig(Transform angler)
        {
            var rig = new GameObject("Shore rod");
            rig.SetActive(false);
            rig.transform.SetParent(angler, false);
            var fishing = rig.AddComponent<FishingController>();
            fishing._angler = angler;
            fishing._shoreOnly = true;
            fishing._holdProvider = angler.gameObject;
            fishing._config = _config;
            fishing._regionId = _regionId;
            fishing._regionFish = _regionFish;
            fishing._licenses = _licenses;
            fishing._gear = _gear;
            fishing._bait = _bait;
            fishing._tackle = _tackle;
            fishing._baitBox = _baitBox;
            fishing._tackleBox = _tackleBox;
            rig.AddComponent<DevFishingInput>();
            return rig;
        }

        private bool _shoreOnly;
        private ShoreSpotLibrary _spots;
        private ShoreSpotDef _shoreCast;
        private FishSpeciesDef[] _shorePool;

        private ShoreSpotDef LocalShore()
        {
            if (_mode != ControlMode.OnFoot || _carried || _spots == null) return null;
            foreach (var spot in _spots.Spots)
                if (spot != null && spot.PlayerShore && spot.RegionId == EffectiveRegionId && spot.Gear == _gear)
                    return spot;
            return null;
        }

        private bool _byWater;
        private float _probeIn;
        private bool _taughtTake;
        private bool _taughtFight;

        internal void CheckShorePrompt(float dt, bool live)
        {
            if (_phase != FishingPhase.Idle) return;
            if (!live || PlayerStorey.Indoors) { _byWater = false; return; }
            ShoreSpotDef spot = LocalShore();
            if (spot == null || GameServices.TidalTerrain == null || GameServices.Environment == null) return;
            _probeIn -= dt;
            if (_probeIn > 0f) return;
            _probeIn = spot.PromptIntervalSeconds;
            if (ShoreCatchHandOver.TryGetCatchHands(out var hands) && hands.TryPeekHand(out _)) return;

            CaptureRod();
            float reach = _rod.CastMetres * spot.ReachFraction;
            bool wet = false;
            const int bearings = 8;
            for (int i = 0; i < bearings; i++)
            {
                Vector2 ray = Quaternion.Euler(0f, 0f, i * (360f / bearings)) * Vector2.up;
                if (IsWaterAt(AnglerPosition + ray * reach)) { wet = true; break; }
            }
            if (wet && !_byWater)
            {
                EventBus.Publish(new DevNotice(KeyNames.Pick(FishingStrings.ShoreCast, FishingStrings.PadShoreCast)));
                foreach (string id in spot.SpeciesIds)
                    if (UnlicensedCatch.MustRelease(id, _licenses))
                    {
                        EventBus.Publish(new DevNotice(FishingStrings.ShorePaper));
                        break;
                    }
            }
            _byWater = wet;
        }

        // On somebody else's boat the fish is his to carry: his hand or his bucket, never her hold, and never
        // the hold of his own boat wherever she lies.
        private bool _carried;
        private IHold LandingHold => _shoreCast != null || _carried ? ShoreCatchHandOver.CarriedHold() : _hold;

        private void Awake()
        {
            if (_angler != null) _spots = Resources.Load<ShoreSpotLibrary>(ShoreCatchRegistrar.ResourcesPath);
            ResetCatchRandom();
            EnsureHold();
            if (_hold == null)
                Debug.LogWarning("[FishingController] No IHold found on the hold provider.", this);
        }

        [Tooltip("ON FOOT, land the fish IN THE FISHER'S HAND rather than into the hold (the owner's " +
                 "ruling, 2026-08-13). At sea this changes nothing — a boat has a hold and that is where " +
                 "a catch goes. Falls back to the hold wherever there are no hands to land into, so no " +
                 "context can drop a fish. Turn OFF for the pre-ruling behaviour everywhere.")]
        [SerializeField] private bool _landInHandOnFoot = true;

        // Where the fisher's control lives. The controller is mounted on the BOAT (the dev rig puts it on
        // the Dory alongside DevFishingInput), so it cannot infer "on foot" from its own transform — it
        // has to be told, and ControlModeChanged is the same Core signal DevFishingInput already rides.
        // Defaults to OnFoot for the same reason DevFishingInput does: the game starts ashore.
        private ControlMode _mode = ControlMode.OnFoot;

        private void OnEnable()
        {
            InstallSchoolModel();
            _carried = false;
            EventBus.Subscribe<ControlModeChanged>(OnControlModeChanged);
            EventBus.Subscribe<CalledAshore>(OnCalledAshore);
            EventBus.Subscribe<CarriedAboardChanged>(OnCarriedAboardChanged);
            EventBus.Subscribe<InnerVoiceCueSpoken>(OnInnerVoiceCueSpoken);
        }

        /// <summary>Public so a test can drive the mode through the same path the bus uses (the
        /// DevFishingInput convention).</summary>
        public void OnControlModeChanged(ControlModeChanged e)
        {
            if (_mode != e.Mode && _phase != FishingPhase.Idle && (_shoreCast != null || e.Mode == ControlMode.OnFoot))
                ToIdle();
            _mode = e.Mode;
        }

        /// <summary>Stepping onto or off somebody else's boat brings the line in. Public so a test, and the
        /// travel code that wakes the shore rod for the ride, can say it the way the bus does.</summary>
        public void OnCarriedAboardChanged(CarriedAboardChanged e)
        {
            if (_carried != e.Carried && _phase != FishingPhase.Idle) ToIdle();
            _carried = e.Carried;
        }

        /// <summary>He is put ashore: the line comes in, and a fish still on it is lost. Public as above.</summary>
        public void OnCalledAshore(CalledAshore e)
        {
            if (_phase != FishingPhase.Idle) ToIdle();
        }

        /// <summary>Offer the fish to her hands. False = no hands published, or hands already full of a
        /// catch — the caller then lands it in the hold, which is the compatibility path.</summary>
        private static bool TryLandInHand(in CatchItem item)
        {
            ICatchHands hands = GameServices.CatchHands;
            return hands != null && hands.TryPutInHand(item);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ControlModeChanged>(OnControlModeChanged);
            EventBus.Unsubscribe<CalledAshore>(OnCalledAshore);
            EventBus.Unsubscribe<CarriedAboardChanged>(OnCarriedAboardChanged);
            EventBus.Unsubscribe<InnerVoiceCueSpoken>(OnInnerVoiceCueSpoken);

            // Only clear what we still own — a later producer may already have taken over (the
            // GameServices.CurrentRegionBounds discipline). Assigning null is what turns the accessor back
            // into EmptyFishSchools, so a torn-down region leaves an honest empty sea, never a dead model.
            if ((_shoreCast != null || _carried) && _phase != FishingPhase.Idle) ToIdle();
            if (ReferenceEquals(GameServices.FishSchools, _schoolModel)) GameServices.FishSchools = null;
            _schoolModel = null;
        }

        private void Update() { /* input-driven: DevFishingInput (or the InputService) calls Tick. */ }

        /// <summary>Legacy two-arg tick (no pointer). The flick-cast needs a pointer to aim, so a press
        /// here can never START a cast — but every in-flight phase (waiting/bite/fight/result) still
        /// advances normally, which is exactly what the gate-forced <c>held=false</c> path relies on.</summary>
        public void Tick(float dt, bool actionHeld) => Tick(dt, actionHeld, default, pointerValid: false);

        /// <summary>
        /// Advance the interaction by <paramref name="dt"/> seconds. <paramref name="actionHeld"/> is the
        /// single fishing action's held state (Space/mouse-button down). The flick-cast reads the edges:
        /// a press with a valid pointer starts the WIND-BACK, the held drag is sampled, and the RELEASE
        /// evaluates the gesture and (if it flew) casts. The hook beat fires on the press edge; the fight
        /// reads the continuous hold as reel-vs-ease.
        /// </summary>
        /// <param name="pointerWorld">The pointer in world space (the mouse under the camera).</param>
        /// <param name="pointerValid">False when no pointer is available this tick (no mouse/camera) —
        /// the gesture then can't start, and a wind-back in progress simply records nothing.</param>
        public void Tick(float dt, bool actionHeld, Vector2 pointerWorld, bool pointerValid)
        {
            if ((_shoreCast != null || _carried) && _phase != FishingPhase.Idle &&
                ((_shoreCast != null && (PlayerStorey.Indoors || _shoreCast.RegionId != EffectiveRegionId)) ||
                 (_lastCast.IsCast && _phase != FishingPhase.WindBack &&
                  (_lastCast.LandingPoint - AnglerPosition).sqrMagnitude > _rod.LineMetres * _rod.LineMetres)))
            {
                ToIdle();
                return;
            }
            bool pressed = actionHeld && !_actionWasHeld;
            _actionWasHeld = actionHeld;

            switch (_phase)
            {
                case FishingPhase.Idle:
                    // A weighted rig needs NO pointer — the press drops the rig straight down (§2.1:
                    // "no cast — drop and read the column"); only the cast GESTURE needs the mouse.
                    // BeginWindBack runs the hold checks first, then forks to BeginDrop before it
                    // touches the pointer, so the pointer gate applies only to the gesture path.
                    if (pressed && (pointerValid ||
                        DepthDropMath.IsWeightedRig(_gear, _rigWeightKg, DepthSettings.WeightedHandlineMinKg)))
                        BeginWindBack(pointerWorld);
                    break;

                case FishingPhase.WindBack:
                    if (!actionHeld) ReleaseFlick();
                    else RecordGestureSample(dt, pointerWorld, pointerValid);
                    break;

                case FishingPhase.Cast:
                    // The line is in flight. Touchdown hands off to the waiting/bite flow at the landing
                    // point. (Depth-drop seam: a weighted rig's Sinking phase slots in HERE, between
                    // touchdown and Waiting — the sink/column game is its own build, not this one.)
                    // Publishes every tick so presentation can fly the bobber along CastCharge01.
                    _phaseTimer -= dt;
                    if (_phaseTimer <= 0f) BeginWaiting();
                    else Emit(FishingPhase.Cast, 0f, 0f);
                    break;

                case FishingPhase.Waiting:
                    // A LIVE BITE SEQUENCE parks the wire phase on Waiting through her quiet stretches
                    // (approach / circling back after a miss) — the sequence owns the beat, not the
                    // bite-delay clock, so it must tick FIRST or the old wait would re-fire OnBite
                    // underneath a fish that is already working the hook.
                    if (_biteSim != null) { TickBiteSequence(dt, pressed, pointerWorld, pointerValid); break; }

                    if (_depthGame) TickDepthHold(dt, actionHeld);   // hold = reel up slightly (§2.3 step 4)
                    else Emit(FishingPhase.Waiting, 0f, 0f);         // cast path: the aim tracks a walking angler

                    // THE WAIT IS NOW SOMETHING YOU DO (owner's ask 2026-07-25). Bait fishes itself, so
                    // its timer runs at full speed; a LURE only fishes if you work it, and the clock
                    // runs slow — up to ten times slow — for a rod hanging dead in the water.
                    _jig.Tick(dt, pointerWorld, pointerValid);
                    _phaseTimer -= dt / Mathf.Max(0.01f, JigDelayScale());
                    if (_phaseTimer <= 0f) OnBite();
                    break;

                case FishingPhase.Sinking:
                    TickSinking(dt, pressed);                        // the depth drop (§2.3)
                    break;

                case FishingPhase.BiteNibble:
                    TickBiteSequence(dt, pressed, pointerWorld, pointerValid);   // a tease is showing (§10.2)
                    break;

                case FishingPhase.Bite:
                    // A species with a BiteDef runs the owner's §10.2 moment: Bite now means the TRUE
                    // take, and the strike is judged by the sequence sim — the same state the tells
                    // render from (one quantity, one computation; the flick-cast lesson).
                    if (_biteSim != null) { TickBiteSequence(dt, pressed, pointerWorld, pointerValid); break; }

                    // Legacy (no BiteDef): the forgiving auto-hook beat, exactly as shipped.
                    _phaseTimer -= dt;
                    if (pressed || _phaseTimer <= 0f) BeginFight(); // press hooks early; else auto-hook (forgiving)
                    else Emit(FishingPhase.Bite, 0f, 0f);           // the bobber tell anchors on the live publish
                    break;

                case FishingPhase.Fighting:
                case FishingPhase.Tending:
                    _fight.Tick(dt, actionHeld);                    // hold = reel/tend
                    if (_fight.Result == FishFightResult.Landed)      OnLanded();
                    else if (_fight.Result == FishFightResult.Snapped) OnSnapped();
                    else Emit(_phase, _fight.Tension01, _fight.Landing01);
                    break;

                case FishingPhase.FightDeep:
                case FishingPhase.FightSurface:
                    TickRodFight(dt, actionHeld, pointerWorld, pointerValid);   // the v2 arc (design §3)
                    break;

                case FishingPhase.Landed:
                case FishingPhase.Snapped:
                case FishingPhase.NoBite:
                    _phaseTimer -= dt;
                    if (_phaseTimer <= 0f) ToIdle();
                    break;
            }
        }

        /// <summary>Wire the controller without the scene lifecycle (tests / editor). Seed 0 derives
        /// each cast/drop from the world seed, region and in-game start time.
        /// Licences default to none (nothing gated); use the overload to supply the licence data.</summary>
        public void Configure(IHold hold, FishSpeciesDef[] regionFish, string regionId, Gear gear, int seed)
            => Configure(hold, regionFish, regionId, gear, seed, null);

        /// <summary>The skipper supplies a rig and targets one unrestricted species.</summary>
        public void ConfigureLesson(IHold bucket, FishSpeciesDef species, string region, GameConfig config)
            => Configure(bucket, new[] { species }, region, Gear.Handline, 0, null, config);

        /// <summary>Wire the controller, including the authored licence data used for the land-time gate
        /// (the cod licence gates cod). The player's HELD licences still come from
        /// <see cref="GameServices.Licenses"/> at land-time — this is only the species→licence mapping.</summary>
        public void Configure(IHold hold, FishSpeciesDef[] regionFish, string regionId, Gear gear, int seed,
                              LicenseDef[] licenses)
        {
            _hold = hold;
            _regionFish = regionFish;
            _regionId = regionId;
            _gear = gear;
            _licenses = licenses;
            _rngSeed = seed;
            ResetCatchRandom();
            _phase = FishingPhase.Idle;
            _state = FishingState.Idle;
            _actionWasHeld = false;
            _gesture.Clear();
            _gestureClock = 0f;
            _lastPointerValid = false;
            _castFlightSeconds = 0f;
            _lastCast = FlickCastResult.NoCast;
            _fight = null;
            _biteSim = null;
            EndRodFight();
            ResetDepthGame();
            // Re-point the school model at the newly wired region/pool — but only if one is already
            // installed (i.e. we are live in a scene). EditMode has no OnEnable, so a Configure there must
            // not quietly register a model into GameServices behind an unrelated test's back.
            if (_schoolModel != null) InstallSchoolModel();
        }

        /// <summary>Wire the controller including the shared GameConfig (the owner's FlickCast tuning).
        /// Null falls back to <see cref="FlickCastSettings.Default"/>.</summary>
        public void Configure(IHold hold, FishSpeciesDef[] regionFish, string regionId, Gear gear, int seed,
                              LicenseDef[] licenses, GameConfig config)
        {
            Configure(hold, regionFish, regionId, gear, seed, licenses);
            _config = config;
            // The config carries the school tuning, and the base Configure above already rebuilt the model
            // — off the OLD config. Rebuild once more now that the new one is in place.
            if (_schoolModel != null) InstallSchoolModel();
        }

        // ---- phase transitions --------------------------------------------------------------

        private void ResetCatchRandom()
        {
            int seed = _rngSeed != 0 ? _rngSeed : StableHash.CatchSeed(
                GameServices.Environment?.WorldSeed ?? 0, "rod:" + EffectiveRegionId,
                GameServices.Clock?.TotalSeconds ?? 0.0);
            _rng = new System.Random(seed);
        }

        #region The flick-cast (WindBack → Cast → touchdown; the maths is FlickCastMath)

        /// <summary>The press edge: start winding the rod back and sampling the drag. The hold-full
        /// refusal lives here (same UX as the retired press-to-cast: a full hold never starts a cast),
        /// and it is SAID: this runs once per press, so the refusal earns one sentence per attempt
        /// rather than a silent dead rod.</summary>
        private void BeginWindBack(Vector2 pointerWorld)
        {
            EnsureHold();
            _shoreCast = LocalShore();
            if (_shoreOnly && _shoreCast == null && !_carried) return;
            if (_shoreCast != null && (PlayerStorey.Indoors || GameServices.TidalTerrain == null ||
                GameServices.Environment == null || (ShoreCatchHandOver.TryGetCatchHands(out var hands)
                && hands.TryPeekHand(out _)))) return;
            IHold destination = LandingHold;
            if (destination == null) { Debug.LogWarning("[Fishing] No hold to land into.", this); return; }
            if (destination.UsedUnits >= destination.CapacityUnits)
            {
                // Refused BEFORE the line is wet: nothing is hooked, fought and then lost for want of
                // room. Told to the player on the one feedback channel, not only to the console.
                string full = _carried ? FishingStrings.PailFull : FishingStrings.HoldFull;
                Debug.Log($"[Fishing] {full}");
                EventBus.Publish(new DevNotice(full));
                return; // stay Idle; nothing to cast into
            }

            // Nothing on the end of the line at all — no bait in the box AND no tackle tied on. The
            // starting grant makes this near-impossible in play; it exists so a stripped rig fails
            // legibly instead of casting a bare hook that can never catch anything.
            if (!HasSomethingOnTheHook)
            {
                Debug.Log("[Fishing] Nothing on the hook — tie something on, or bait up.");
                EventBus.Publish(new DevNotice("Nothing on the hook — you need bait or a lure."));
                return;
            }

            CaptureRod();
            if (_shoreCast != null)
            {
                _rod.CastMetres *= _shoreCast.ReachFraction;
                var ids = _shoreCast.SpeciesIds;
                if (_shorePool == null || _shorePool.Length != ids.Length)
                    _shorePool = new FishSpeciesDef[ids.Length];
                for (int i = 0; i < ids.Length; i++) _shorePool[i] = FishSpeciesRegistry.Get(ids[i]);
            }
            _pendingFish = null;
            _pendingWeight = 0f;

            // Read live services at the action boundary: Awake can precede the persistent core.
            // Explicit seeds retain their continuous stream, including across successive casts.
            if (_rngSeed == 0) ResetCatchRandom();

            // Gear decides the branch (v2 §2.1): a weighted rig DROPS and reads the column — no cast,
            // no gesture, no bobber (rebase resolution: the depth branch moved here from the retired
            // press-to-cast entry — the press itself starts the drop). Cast gear winds back as below.
            if (_shoreCast == null && DepthDropMath.IsWeightedRig(_gear, _rigWeightKg, DepthSettings.WeightedHandlineMinKg))
            {
                BeginDrop();
                return;
            }

            _gesture.Clear();
            _gestureClock = 0f;
            _lastPointerValid = false;
            // Records the first sample AND publishes WindBack (the rod rig / Fisher_castBack sheet
            // animates off the per-tick publish, scrubbed by the live CastCharge01 read).
            RecordGestureSample(0f, pointerWorld, pointerValid: true);
        }

        /// <summary>One tick of the held drag: advance the gesture clock and record the pointer
        /// (<see cref="FlickMemory"/> forgets the oldest). An invalid pointer records
        /// nothing but keeps time, so a hiccup mid-gesture degrades, never corrupts. Publishes the
        /// wind-back every tick so presentation scrubs the castBack sheets on the live charge.</summary>
        private void RecordGestureSample(float dt, Vector2 pointerWorld, bool pointerValid)
        {
            _gestureClock += dt;
            if (pointerValid)
            {
                _lastPointerWorld = pointerWorld;
                _lastPointerValid = true;
                _gesture.Add(new FlickSample(pointerWorld, _gestureClock));
            }
            Emit(FishingPhase.WindBack, 0f, 0f);
        }

        /// <summary>The release edge: resolve the whole gesture through the pure
        /// <see cref="FlickCastMath"/>. A gesture that never became a cast (no wind-back / a twitch) is
        /// the cozy nothing — back to Idle, recast at will. A cast flies the line (Cast phase) for
        /// distance/flight-speed seconds, then touches down into the waiting flow.</summary>
        private void ReleaseFlick()
        {
            FlickCastSettings s = _config != null ? _config.FlickCast : FlickCastSettings.Default;
            float cap = _rod.CastMetres;

            FlickCastResult cast = FlickCastMath.Evaluate(
                _gesture.InOrder(), _gesture.Count, AnglerPosition, in s, cap);
            _gesture.Clear();

            if (!cast.IsCast)
            {
                Debug.Log("[Fishing] The rod never loaded up — no cast. Wind back and flick again.");
                ToIdle();
                return;
            }

            // A cast must land IN WATER (dock/shore fishing: on foot the flick can point inland). The
            // cozy clamp: land at the farthest wet point along the arc; a fully-dry arc is "no water
            // that way" — a short-cast reset, no penalty, no stuck state. Skipped when no bathymetry is
            // authored (services absent → open water, the established gate-off posture).
            cast = ClampCastToWater(in cast);
            if (!cast.IsCast)
            {
                Debug.Log("[Fishing] No water that way — the line falls at your feet. Face the sea and flick again.");
                EventBus.Publish(new DevNotice("No water that way — face the sea and cast again."));
                ToIdle();
                return;
            }

            _lastCast = cast;
            _phaseTimer = cast.DistanceMetres / Mathf.Max(0.01f, s.LineFlightMetresPerSec);
            _castFlightSeconds = _phaseTimer;   // total flight, for the Cast progress publish
            Emit(FishingPhase.Cast, 0f, 0f);
        }

        /// <summary>Touchdown: the line is in the water at <see cref="LastCast"/>.LandingPoint — start
        /// the (unchanged) wait-for-a-bite flow. (The weighted-rig depth branch never reaches here —
        /// it forks to <see cref="BeginDrop"/> at the press, in <see cref="BeginWindBack"/>.)</summary>
        private void BeginWaiting()
        {
            _phaseTimer = RandomBiteDelay();
            if (_shoreCast != null)
            {
                _phaseTimer *= _shoreCast.WaitMultiplier;
                if (!_taughtTake) EventBus.Publish(new DevNotice(KeyNames.Pick(FishingStrings.ShoreTake, FishingStrings.PadShoreTake)));
                _taughtTake = true;
            }
            // A fresh cast starts with a dead rod: the working has to be earned again, so the flick's
            // own sweep can't be mistaken for the first few strokes of a jig.
            _jig.Reset();
            // THE CAST ENTRY (juice charter §4.3, §4.5): the line touches down — the rings and the audio
            // slot key off this one beat.
            EventBus.Publish(new JuiceMomentCue(JuiceMoment.CastEntry, _lastCast.LandingPoint, 0f));
            PromiseAFeedingSea();
            Emit(FishingPhase.Waiting, 0f, 0f);
        }

        /// <summary>Abort an un-flown wind-back (the input gate closed — a modal opened, a haul took the
        /// key). Cozy: nothing was in the water yet, so nothing is lost — straight back to Idle. Any
        /// LATER phase is untouched (an in-flight cast/bite/fight still eases to its own resolution).</summary>
        public void CancelCastGesture()
        {
            if (_phase != FishingPhase.WindBack) return;
            _gesture.Clear();
            ToIdle();
        }

        // The water probe fed to CastWaterMath — allocated once (rule 7), not per cast.
        private CastWaterMath.WaterAt _waterProbe;

        /// <summary>Apply the land-in-water rule to a resolved cast (see <see cref="CastWaterMath"/>).
        /// No authored bathymetry (terrain/env service absent) → open water, the cast stands as flicked.
        /// Wet landing → unchanged. Dry landing → clamped to the farthest wet point of the arc (same
        /// direction/power/quality, shorter line); a fully-dry arc → <see cref="FlickCastResult.NoCast"/>
        /// (the caller resets cozily).</summary>
        private FlickCastResult ClampCastToWater(in FlickCastResult cast)
        {
            if (GameServices.TidalTerrain == null || GameServices.Environment == null) return cast;
            _waterProbe ??= IsWaterAt;
            if (_waterProbe(cast.LandingPoint)) return cast;

            Vector2 anchor = AnglerPosition;
            if (!CastWaterMath.TryClampToWater(anchor, cast.Direction, cast.DistanceMetres,
                                               CastWaterMath.DefaultProbeSamples, _waterProbe, out float wetM))
                return FlickCastResult.NoCast;

            return new FlickCastResult(true, cast.Direction, cast.Range01, cast.Snap01,
                                       wetM, anchor + cast.Direction * wetM);
        }

        /// <summary>Is this world point water right now? The one bathymetry truth — the TidalWalkability
        /// composition (deterministic water level − authored ground elevation &gt; 0), read over the Core
        /// seams only (rule 4). Callers guard the services null-check.</summary>
        private bool IsWaterAt(Vector2 worldPoint)
        {
            double now = GameServices.Clock != null ? GameServices.Clock.TotalSeconds : 0.0;
            return TidalExposure.WaterDepth(GameServices.Environment.WaterLevelAt(now),
                                            GameServices.TidalTerrain.ElevationAt(worldPoint)) > 0f;
        }

        #endregion

        private void OnBite()
        {
            // Resolve WHICH fish at bite-time via the existing resolver (we don't rewrite catch logic).
            CatchContext ctx = BuildContext();
            BaitTackleSettings kit = _config != null ? _config.BaitTackle : BaitTackleSettings.Default;
            // The line on the rod may put small fish off; with a line that puts nothing off this is the
            // resolver's own roll, unchanged.
            bool feeding = _shoreCast == null || _rng.NextDouble() < _shoreCast.PlayerBiteChance(in ctx, SeaState01());
            FishSpeciesDef fish = feeding ? LineShyCatch.Resolve(_shoreCast != null ? _shorePool : _regionFish,
                in ctx, DepthSettings, in kit, in _rod, _rng) : null;
            if (fish == null)
            {
                _phaseTimer = _resultDisplay;
                Debug.Log("[Fishing] Nothing biting here, now.");
                EventBus.Publish(new DevNotice(FishingStrings.NothingBiting));   // say why the line came back empty
                Emit(FishingPhase.NoBite, 0f, 0f);
                return;
            }

            // OFF preserves bite-time spending, once for the whole sequence. The shipped config is
            // ON: teases, misses and lost fights cost time only; spend after the licence gate at landing.
            // A missing config keeps the legacy OFF behaviour. No fish resolved means no spend in either mode.
            if (!(_config != null && _config.BaitSpentOnCatchOnly)) SpendBait();

            _pendingFish = fish;
            // The sea leans the size roll up — a blow brings the better fish up to feed (the other half
            // of the weather reward; §P1). Exactly the shipped uniform roll in a flat calm.
            SeaFishingSettings sea = _config != null ? _config.SeaFishing : SeaFishingSettings.Default;
            _pendingWeight = CatchResolver.RollWeight(
                fish, _rng, SeaFightMath.WeightBias01(SeaState01(), sea.SeaBigFishBias01));

            // A species with a BITE personality runs the §10.2 nibble/take sequence (opt-in, the
            // RodFightDef shape); everything else keeps the forgiving auto-hook window exactly.
            if (fish.Bite != null)
            {
                _biteSim = new BiteSequenceSim(fish.Bite.ToProfile(_rod.TakeWindowMultiplier), _rng);
                _strikeYank.Reset();   // a fresh sequence starts with a clean pull-back accumulator
                Emit(BitePhases.ToFishingPhase(_biteSim.Phase), 0f, 0f);
                return;
            }

            _phaseTimer = _rod.AutoHookSeconds;
            Emit(FishingPhase.Bite, 0f, 0f);
        }

        /// <summary>
        /// Advance a live §10.2 bite sequence: the sim owns the beat (teases, the true take, her
        /// returns after a miss); this maps its state onto the Core wire phases and hands the
        /// terminals off — <see cref="BitePhase.Hooked"/> to the fight, <see cref="BitePhase.Gone"/>
        /// to the NoBite result.
        ///
        /// <para><b>The strike is BOTH §10.2 candidates, each behind its own toggle</b>
        /// (<c>GameConfig.Strike</c> — "pull back and press maybe?", so the owner picks in play): the
        /// plain action press, and/or a pull-back yank of the pointer away from the bobber
        /// (<see cref="StrikeYank"/>). Either fires the ONE strike edge the sim judges — a yank on a
        /// tease is exactly as early as a press on one; the gesture never gets its own opinion about
        /// what phase the bite is in (the flick-cast lesson).</para>
        /// </summary>
        private void TickBiteSequence(float dt, bool strikePressed, Vector2 pointerWorld, bool pointerValid)
        {
            StrikeSettings strike = _config != null ? _config.Strike : StrikeSettings.Default;

            // The pull-back axis runs from the line's far end back to the angler: the bobber on the
            // cast path, the water entry at the angler's feet on the depth path (pulling UP-and-back).
            Vector2 farEnd = !_depthGame && _lastCast.IsCast
                ? _lastCast.LandingPoint
                : AnglerPosition + Vector2.down;
            bool yanked = _strikeYank.Tick(dt, pointerWorld, pointerValid,
                                           AnglerPosition, farEnd, in strike)
                          && strike.PullBackStrikes;
            bool struck = (strike.PressStrikes && strikePressed) || yanked;

            int passesBefore = _biteSim.PassIndex;
            _biteSim.Tick(dt, struck);

            // A pass that ended in a miss says WHY, whether she circles back or is gone for good: a
            // strike at a tease ("too soon") or a take slept through ("she spat it"). One constant
            // line per miss, on the pass edge only — nothing is published while the sequence runs.
            if (_biteSim.PassIndex != passesBefore)
            {
                string why = FishingStrings.MissedStrike(_biteSim.LastMiss);
                if (why != null) EventBus.Publish(new DevNotice(why));
            }

            if (_biteSim.Phase == BitePhase.Hooked)
            {
                _biteSim = null;
                BeginFight();
                return;
            }
            if (_biteSim.Phase == BitePhase.Gone)
            {
                bool late = _biteSim.LastMiss == BiteMiss.Late;
                _biteSim = null;
                _phaseTimer = _resultDisplay;
                Debug.Log(late ? "[Fishing] She spat it and moved on."
                               : "[Fishing] She's off — struck at a tease once too often.");
                Emit(FishingPhase.NoBite, 0f, 0f);   // ToIdle clears the pending fish after the beat
                return;
            }

            Emit(BitePhases.ToFishingPhase(_biteSim.Phase), 0f, 0f);
        }

        /// <summary>The strike: the hook is set and the fight begins. A species that OPTED INTO a
        /// <see cref="RodFightDef"/> (design §5 — the TrapDef→DeckWorkDef shape) fights the v2
        /// deep→surface arc (<see cref="RodFightSim"/>: FightDeep, fought unseen through the tackle →
        /// FightSurface, fought in sight); every species WITHOUT a Def keeps the legacy fight EXACTLY as
        /// shipped — that branch is untouched. Hand-gathered categories always tend (a clam never
        /// snaps a line), whatever a stray Def says.</summary>
        private void BeginFight()
        {
            if (_shoreCast != null && !_taughtFight)
            {
                EventBus.Publish(new DevNotice(KeyNames.Pick(FishingStrings.ShoreFight, FishingStrings.PadShoreFight)));
                _taughtFight = true;
            }
            bool tend = FishFightTuning.IsHandGathered(_pendingFish.Category);
            _fightEarnsSkill = !tend;
            _fightDifficulty01 = _pendingFish.RodFight != null
                ? _pendingFish.RodFight.Strength
                : FishFightTuning.Strength01(_pendingFish.Category, _pendingWeight,
                                             _pendingFish.MinWeightKg, _pendingFish.MaxWeightKg);
            if (!tend) AnnounceBigOne();
            if (_pendingFish.RodFight != null && !tend)
            {
                _rodFight = new RodFightSim(_pendingFish.RodFight, _rng, _rod);
                _lastSteerAlignment = 0f;
                // The surface anchor — where the line entered the water: the cast's landing point on
                // the cast path, the rig's drop spot (the angler) on the depth path. The fish's
                // published offset is measured from the ANGLER each tick, so a walking angler reads a
                // moving line angle for free — and on a deck the same live geometry feeds the
                // deck-angle tension term (design §4.2, DeckAnglePressurePerSec).
                _fightAnchorWorld = !_depthGame && _lastCast.IsCast
                    ? _lastCast.LandingPoint
                    : AnglerPosition;
                _hasFightAnchor = true;
                Emit(FishingPhase.FightDeep, 0f, 0f);   // she's down deep — pure timing first (§3)
                return;
            }

            var tuning = FishFightTuning.For(
                _pendingFish.Category, _pendingWeight, _pendingFish.MinWeightKg, _pendingFish.MaxWeightKg, _rod);
            _fight = new FishFight(in tuning, _rng);

            Emit(tend ? FishingPhase.Tending : FishingPhase.Fighting, 0f, 0f);
        }

        /// <summary>One tick of the v2 deep→surface fight: read the lean (live in both phases — she runs
        /// from the hookup and the rod answers to it), advance the sim (which
        /// integrates <see cref="RodFightMath"/>'s rates), and publish through the SAME cozy results the
        /// legacy fight uses — a snap is "threw the hook", losing the catch and time, never gear (§7). The
        /// published phase follows the sim's landing progress, so the FightDeep→FightSurface crossing
        /// emits the moment she breaks the surface.</summary>
        private void TickRodFight(float dt, bool actionHeld, Vector2 pointerWorld, bool pointerValid)
        {
            // The lean, read in BOTH phases (owner's ruling 2026-07-23 — "lean against her, always"): where
            // the pointer sits relative to the angler IS which way the rod is being leaned, and she is
            // running from the hookup, deep or up. No pointer this tick = neutral, never a hidden penalty.
            _lastSteerAlignment = 0f;
            if (pointerValid)
                _lastSteerAlignment = RodFightMotionMath.SteerAlignment(
                    pointerWorld - AnglerPosition, _rodFight.DartDir, _steerDeadzoneM);

            // Both spatial reads above and below measure from the angler's LIVE transform THIS tick —
            // on a deck that transform rides the hull's physics root, so when the unmanned boat
            // weathervanes mid-fight the steer target and the line angle drift under the player
            // (design §4.2 decision #3, the moving platform). Nothing is cached across ticks.
            _rodFight.Tick(dt, actionHeld, _lastSteerAlignment,
                           DeckAnglePressurePerSec(), SeaPressurePerSec());

            if (_rodFight.Result == FishFightResult.Landed) OnLanded();
            else if (_rodFight.Result == FishFightResult.Snapped) OnSnapped();
            else Emit(RodFightPhases.ToFishingPhase(_rodFight.Phase), _rodFight.Tension01, _rodFight.Landing01);
        }

        private void OnLanded()
        {
            FishSpeciesDef fish = _pendingFish;
            float tension = _fight != null ? _fight.Tension01 : (_rodFight != null ? _rodFight.Tension01 : 0f);
            _fight = null;
            EndRodFight();

            // A won rod fight is rod skill earned, whatever happens to the fish next (kept, documented
            // and released, or sent back for want of a licence): the skill is in landing it.
            if (_fightEarnsSkill) AnglerSkill.RecordLanded(_fightDifficulty01);
            _fightEarnsSkill = false;

            // --- Licence (owner ruling 2026-11-23): the bite and the fight were never blocked, but a
            // species he holds no licence for goes straight back at the landing, he says so in his own
            // voice, and nothing is recorded. Asked FIRST, ahead of the protected rule: an unlicensed
            // protected fish is not documented either (the licence line wins). Which species need which
            // licence is the licence data, read by the one shared rule (UnlicensedCatch); the held
            // licences come from the Core ILicenseService. Ungated species are unaffected.
            if (UnlicensedCatch.MustRelease(fish.Id, _licenses))
            {
                ReleaseUnlicensed(fish, tension);
                return;
            }

            // --- Protected species (owner ruling 2026-11-15): "documented but must be released": a
            // protected fish he may land is landed and documented, and then it goes back. The verdict is
            // data (FishSpeciesDef.Protected) read through the one pure rule, never a species list here.
            if (CatchReleaseRule.MustRelease(fish, GameServices.FishConservation))
            {
                ReleaseProtected(fish, tension);
                return;
            }

            // ON (the shipped asset) spends once here, before either hand/hold destination. Unlicensed
            // releases above, teases and lost fights spend nothing. OFF already spent at the bite.
            if (_config != null && _config.BaitSpentOnCatchOnly) SpendBait();

            // Stamp the freshness clock at landing (M1 §7.3): the moment it leaves the water it is on
            // the clock. Time comes from the Core clock, never Time.deltaTime (rule 5).
            double landedAt = GameServices.Clock != null ? GameServices.Clock.TotalSeconds : 0.0;
            var item = new CatchItem(fish.Id, fish.DisplayName, fish.Category,
                                     _pendingWeight, fish.BaseValue, fish.SupplyElasticity,
                                     fish.SpoilPerDay, Freshness.Landed(landedAt));

            // Capture origin before delivery or presentation subscribers can change the occupied hull
            // or repair ledger. Only a successful keep below publishes this moment; later stows do not.
            string landingHullId = _shoreCast != null || _carried ? null : GameServices.Helm.PlayersBoatId;
            bool hullWasRepaired = !string.IsNullOrEmpty(landingHullId)
                && GameServices.Save?.Current?.RepairedBoats?.Contains(landingHullId) == true;
            var landing = new FreshCatchKept(item, landingHullId, hullWasRepaired);

            // ON FOOT, THE FISH COMES INTO YOUR HAND (the owner's ruling, 2026-08-13) — you are standing
            // on a dock with a rod, not loading a hold. At sea it lands in the hold exactly as it always
            // has: a boat HAS a hold, that is most of the point of a boat, and the deck ladder (tote,
            // tray, ice box) is its own arc.
            //
            // ⚠️ FishCaught is NOT published on the in-hand path — see ClamDig for the full reasoning.
            // It means "a catch entered a hold", and the hand is not a hold. CarryHands publishes
            // CatchLanded for the hand moment; FishCaught fires when the fish goes in the pail.
            // THE LANDING FRAME (juice charter §4.1, §4.5): one published beat at the point the fish
            // leaves the water. The hit-stop, the weight-sized splash, the audio slot and the notebook's
            // readout all key off this cue, never off this class (rule 4). Published BEFORE the
            // hand/hold branch so every landing path fires it exactly once. Strength = kg.
            Vector2 exit = !_depthGame && _lastCast.IsCast ? _lastCast.LandingPoint : AnglerPosition;
            EventBus.Publish(new JuiceMomentCue(JuiceMoment.Landing, exit, _pendingWeight));

            if (_landInHandOnFoot && (_mode == ControlMode.OnFoot || _carried) && TryLandInHand(item))
            {
                EventBus.Publish(landing);
                Debug.Log($"[Fishing] Landed {item} — it's in your hand.");
            }
            else if (LandingHold != null && LandingHold.TryAdd(item))
            {
                EventBus.Publish(new FishCaught(item));          // unchanged land path
                EventBus.Publish(landing);
                Debug.Log($"[Fishing] Landed {item}!");
            }
            else
            {
                // The cast gate refuses a full hold, so this is only reached when the hold filled (or
                // went away) between the cast and the landing. The fish has nowhere to go; say so, so a
                // lost fish is never a silent one.
                Debug.Log($"[Fishing] {FishingStrings.LandedNoRoom}");
                EventBus.Publish(new DevNotice(FishingStrings.LandedNoRoom));
            }

            _phaseTimer = _resultDisplay;
            Emit(FishingPhase.Landed, tension, 1f);
        }

        /// <summary>
        /// A won fight on a protected species: documented exactly as a kept fish is at the landing (the
        /// same item, the same landing cue, the Landed phase), then released. Nothing is offered to a hand
        /// or a hold, so <see cref="FishCaught"/> and <see cref="CatchLanded"/> are never raised; instead
        /// <see cref="CatchReleased"/> carries the documented catch, and one spoken line says why she went
        /// back. Bait follows the same rule as a kept catch: the fish took it.
        /// </summary>
        private void ReleaseProtected(FishSpeciesDef fish, float tension)
        {
            ReleaseAtLanding(fish, tension, unlicensed: false);
        }

        /// <summary>
        /// A won fight on a species he holds no licence for (owner ruling 2026-11-23): the same release
        /// presentation as a protected fish (the landing beat, the Landed phase, nothing offered to a hand
        /// or a hold), but nothing is documented: <see cref="UnlicensedCatchReleased"/> goes out instead of
        /// <see cref="CatchReleased"/>, and he says "I don't have a licence for this &lt;species&gt; yet"
        /// through the inner-voice line. The shipped bait rule is unchanged: an unlicensed release spends
        /// no bait.
        /// </summary>
        private void ReleaseUnlicensed(FishSpeciesDef fish, float tension)
        {
            ReleaseAtLanding(fish, tension, unlicensed: true);
        }

        /// <summary>The one release presentation at the landing (the landing beat, the Landed phase, the
        /// fish to no hand and no hold). What differs is only what is said and recorded: a protected fish
        /// is documented (<see cref="CatchReleased"/>) and spends bait as a kept catch would; an
        /// unlicensed one records nothing, spends nothing, and he says the licence line.</summary>
        private void ReleaseAtLanding(FishSpeciesDef fish, float tension, bool unlicensed)
        {
            if (!unlicensed && _config != null && _config.BaitSpentOnCatchOnly) SpendBait();

            double landedAt = GameServices.Clock != null ? GameServices.Clock.TotalSeconds : 0.0;
            var item = new CatchItem(fish.Id, fish.DisplayName, fish.Category,
                                     _pendingWeight, fish.BaseValue, fish.SupplyElasticity,
                                     fish.SpoilPerDay, Freshness.Landed(landedAt));

            Vector2 exit = !_depthGame && _lastCast.IsCast ? _lastCast.LandingPoint : AnglerPosition;
            EventBus.Publish(new JuiceMomentCue(JuiceMoment.Landing, exit, _pendingWeight));

            if (unlicensed)
            {
                UnlicensedCatch.ReleaseAndSay(in item, _licenses);
                Debug.Log($"[Fishing] {fish.DisplayName}: no licence for it yet, so it went back. Nothing recorded.");
            }
            else
            {
                EventBus.Publish(new CatchReleased(item));
                string line = FishingStrings.ProtectedReleased(fish.DisplayName, _pendingWeight);
                Debug.Log($"[Fishing] {line}");
                EventBus.Publish(new DevNotice(line));
            }

            _phaseTimer = _resultDisplay;
            Emit(FishingPhase.Landed, tension, 1f);
        }

        private void OnSnapped()
        {
            float landing = _fight != null ? _fight.Landing01 : (_rodFight != null ? _rodFight.Landing01 : 0f);
            _fight = null;
            _fightEarnsSkill = false;   // a lost fish earns nothing, and costs nothing
            EndRodFight();
            _phaseTimer = _resultDisplay;
            Debug.Log("[Fishing] The line ran slack — it threw the hook. (No harm done.)");
            EventBus.Publish(new DevNotice(FishingStrings.ThrewTheHook));
            Emit(FishingPhase.Snapped, 1f, landing);
        }

        private void ToIdle()
        {
            _shoreCast = null;
            _pendingFish = null;
            _pendingWeight = 0f;
            _fight = null;
            _biteSim = null;
            EndRodFight();
            ResetDepthGame();
            Emit(FishingPhase.Idle, 0f, 0f);
        }

        /// <summary>Drop the v2 fight state (fight resolved or interaction reset) — idempotent.</summary>
        private void EndRodFight()
        {
            _rodFight = null;
            _lastSteerAlignment = 0f;
            _hasFightAnchor = false;
        }

        /// <summary>
        /// The deck-angle tension pressure THIS tick (Rod Fishing v2 Wave 4 — design §4.2, the owner's
        /// "light real factor"): where the angler stands on the live deck frame vs where the fish is,
        /// graded by the pure <see cref="DeckAngleMath"/> and scaled by the owner's
        /// <c>GameConfig.RodFight.DeckAngleFactor</c>. Exactly 0 whenever any of it doesn't apply — no
        /// published <see cref="DeckStance"/> (the dock/shore: off a boat there IS no stance), the
        /// factor at 0 (the owner's off-switch / dock-parity check), or no fight anchor yet — so the
        /// dock path integrates a literal 0 and stays bit-for-bit (test-pinned). Everything is measured
        /// fresh from the LIVE frame each tick: the weathervaning hull swings the deck rectangle AND the
        /// angler with it, so a drifted-bad line angle appears (and walking the rail relieves it) with
        /// no cached state. The cozy rule: a line across the hull only pressures the tension gauge —
        /// there is no line-cutting and no snag damage, just the nudge to walk the rail.
        /// </summary>
        private float DeckAnglePressurePerSec()
        {
            if (_rodFight == null || !_hasFightAnchor) return 0f;
            if (!DeckStance.TryGet(out DeckStanceState deck)) return 0f;

            RodFightSettings fight = _config != null ? _config.RodFight : RodFightSettings.Default;
            if (fight.DeckAngleFactor <= 0f) return 0f;

            // The ANGLER's deck-frame position comes straight off the stance, never re-derived here: on
            // a hull with authored deck polygons the walk projects them with that artwork's own iso
            // foreshortening, and un-projecting a world offset needs the elevation AND the height of the
            // deck underfoot — both the publisher's to know. The FISH is un-projected as before, and
            // deliberately: she is on the water in honest world metres, not standing on the drawn hull.
            Vector2 fishWorld = FishWorldPosition();
            float across = DeckAngleMath.AcrossHull01(
                deck.AnglerDeckPosition,
                DeckAngleMath.WorldToDeckFrame(fishWorld - deck.HullPosition, deck.DrawnHeadingDegrees),
                deck.DeckCenter, deck.DeckHalfExtents);
            return DeckAngleMath.TensionPerSec(across, fight.DeckAngleFactor);
        }

        /// <summary>
        /// THE SEA'S PRESSURE ON THE LINE this tick (owner's ruling 2026-07-25) — the swell working the
        /// rod, graded by the pure <see cref="SeaFightMath.TensionPerSec"/> from the LIVE sea state and
        /// the owner's <c>GameConfig.SeaFishing.SeaFightFactor</c>.
        ///
        /// <para>Read fresh every tick rather than captured at the hookup: the weather is a real force
        /// that keeps acting, and it turns over slowly enough (hours) that a fight never sees it jump.
        /// Exactly 0 with no environment service (EditMode rigs, greybox — the established gate-off
        /// posture), with the factor at 0, or in a flat calm, so the weather-blind fight is preserved
        /// bit-for-bit.</para>
        /// </summary>
        private float SeaPressurePerSec()
        {
            if (GameServices.Environment == null) return 0f;
            SeaFishingSettings s = _config != null ? _config.SeaFishing : SeaFishingSettings.Default;
            if (s.SeaFightFactor <= 0f) return 0f;
            return SeaFightMath.TensionPerSec(GameServices.Environment.Sample().SeaState01, s.SeaFightFactor);
        }

        /// <summary>The live sea state 0..1, or 0 (flat calm) when no environment service is wired —
        /// the one place the rod loop asks the world what the weather is doing.</summary>
        private float SeaState01()
            => GameServices.Environment != null ? GameServices.Environment.Sample().SeaState01 : 0f;

        /// <summary>One promise per blow (see <see cref="SeaPromise"/>): which weather was last announced.</summary>
        private readonly SeaPromise _seaPromise = new SeaPromise();

        /// <summary>The gear that puts a LINE in the water. The feeding-sea thought belongs to a cast
        /// line; a fork in the sand in a blow is not a cast and must not raise it.</summary>
        private const Gear LineGear = Gear.Handline | Gear.Jig | Gear.Longline;

        /// <summary>A line has just gone in the water. If the sea is up past the point where it fishes
        /// better, and this blow's line has not been SAID yet, raise the Core cue her inner voice
        /// answers ("They'll be feeding in this."). Fishing only says WHEN; the words are a World line
        /// asset keyed on the cue id, and neither module names the other (rule 4).
        ///
        /// <para>Raising the cue does not spend the blow. Whoever speaks the line answers with
        /// <see cref="InnerVoiceCueSpoken"/> (<see cref="OnInnerVoiceCueSpoken"/>); a refused cue gets
        /// no answer, and the next cast in the same blow asks again.</para></summary>
        private void PromiseAFeedingSea()
        {
            if ((_gear & LineGear) == 0) return;   // hand-gathering gear: not a cast line
            SeaFishingSettings sea = _config != null ? _config.SeaFishing : SeaFishingSettings.Default;
            if (_seaPromise.OnCast(SeaState01(), in sea))
                EventBus.Publish(new InnerVoiceCue(InnerVoiceCues.FeedingSea));
        }

        /// <summary>The feeding-sea line really played: this blow is spent. Public so a test can drive
        /// it through the same path the bus uses (the <see cref="OnControlModeChanged"/> convention).</summary>
        public void OnInnerVoiceCueSpoken(InnerVoiceCueSpoken e)
        {
            if (e.CueId == InnerVoiceCues.FeedingSea) _seaPromise.Kept();
        }

        // ---- helpers ------------------------------------------------------------------------

        /// <summary>How big the hooked fish is FOR HER KIND, 0..1 of her species' authored weight range
        /// (Core <c>FishingState.Size01</c>) — the read the rod, line, camera and strain voice scale to.
        /// 0 with nothing on the line. Presentation only: no fight rule reads it.</summary>
        private float PendingSize01()
            => _pendingFish != null
                ? FishFeelMath.Size01(_pendingWeight, _pendingFish.MinWeightKg, _pendingFish.MaxWeightKg)
                : 0f;

        /// <summary>
        /// "WOAH — THAT'S A BIG ONE!" (owner's ask 2026-11-13). When the fish just hooked is in the top
        /// band of her species (<c>GameConfig.FishFeel.BigOneThreshold01</c>), the rod loop raises the
        /// Core cue her inner voice answers, once at the hook-set. Fishing only says WHEN: the words,
        /// the voice and how often they may come back are a World line asset keyed on the cue id
        /// (<see cref="InnerVoiceCues.BigOneHooked"/>), and neither module names the other (rule 4).
        /// Says nothing about the fight's rules and changes none of them.
        /// </summary>
        private void AnnounceBigOne()
        {
            FishFeelSettings feel = _config != null ? _config.FishFeel : FishFeelSettings.Default;
            if (!FishFeelMath.IsBigOne(PendingSize01(), in feel)) return;
            EventBus.Publish(new InnerVoiceCue(InnerVoiceCues.BigOneHooked));
        }

        private void Emit(FishingPhase phase, float tension, float landing)
        {
            _phase = phase;
            string id = _pendingFish != null ? _pendingFish.Id : null;
            string name = _pendingFish != null ? _pendingFish.DisplayName : null;
            FishCategory cat = _pendingFish != null ? _pendingFish.Category : FishCategory.InshoreGroundfish;
            Vector2 fishOffset = FightOffset(phase);
            Vector2 castAim = CastAimRead(phase);
            Vector2 runDir = FightRunDir(phase);
            _state = new FishingState(phase, tension, landing, id, name, cat, _pendingWeight,
                                      depth01: DepthRead01(phase),
                                      slackWindowOpen: BottomSlackOpen(phase) || FightSlackOpen(phase),
                                      rodBend01: FightRodBend01(phase),
                                      fishOffsetX: fishOffset.x, fishOffsetY: fishOffset.y,
                                      castCharge01: CastChargeRead(phase),
                                      castAimX: castAim.x, castAimY: castAim.y,
                                      rigDepthM: RigDepthRead(phase),
                                      fishRunDirX: runDir.x, fishRunDirY: runDir.y,
                                      size01: PendingSize01());
            EventBus.Publish(new FishingStateChanged(_state));
        }

        // ---- the presenter-wave reads (all neutral outside the phases that own them) -----------------

        /// <summary>The live cast-gesture read (<c>FishingState.CastCharge01</c>): the wind-back charge
        /// while the gesture is held, the flight progress while the line flies. 0 everywhere else.</summary>
        private float CastChargeRead(FishingPhase phase)
        {
            if (phase == FishingPhase.WindBack)
            {
                if (!_lastPointerValid) return 0f;
                FlickCastSettings s = _config != null ? _config.FlickCast : FlickCastSettings.Default;
                return FlickCastMath.WindBackCharge01(_lastPointerWorld, AnglerPosition,
                                                      s.FullRangeWindBackMetres);
            }
            if (phase == FishingPhase.Cast && _castFlightSeconds > 1e-4f)
                return 1f - Mathf.Clamp01(_phaseTimer / _castFlightSeconds);
            return 0f;
        }

        /// <summary>The cast-path line-far-end read (<c>FishingState.CastAimX/Y</c>, rel. the angler):
        /// the wind-back's live aim preview, the flying far end through Cast, the resting bobber through
        /// Waiting/Bite, and the hooked spot through the LEGACY fight (she fights at the bobber there).
        /// (0,0) on the weighted/depth path, in the v2 fight (FishOffset owns it — a pinned contract)
        /// and in every result/idle beat. Measured from the LIVE angler each publish, so a walking
        /// angler reads a moving line for free (the FightOffset precedent).</summary>
        private Vector2 CastAimRead(FishingPhase phase)
        {
            if (phase == FishingPhase.WindBack)
            {
                if (!_lastPointerValid) return Vector2.zero;
                FlickCastSettings s = _config != null ? _config.FlickCast : FlickCastSettings.Default;
                return FlickCastMath.WindBackAimOffset(_lastPointerWorld, AnglerPosition,
                                                       s.FullRangeWindBackMetres, _rod.CastMetres);
            }

            if (_depthGame || !_lastCast.IsCast) return Vector2.zero;
            switch (phase)
            {
                case FishingPhase.Cast:
                    return (_lastCast.LandingPoint - AnglerPosition) * CastChargeRead(phase);
                case FishingPhase.Waiting:
                case FishingPhase.Bite:
                case FishingPhase.Fighting:   // the legacy fight only — v2 phases publish FishOffset instead
                    return _lastCast.LandingPoint - AnglerPosition;
                default:
                    return Vector2.zero;
            }
        }

        /// <summary>The raw rig depth read (<c>FishingState.RigDepthM</c>): metres of line under the
        /// surface on the weighted path — the sink ripples pace on it. 0 on the cast path and idle.</summary>
        private float RigDepthRead(FishingPhase phase)
            => _depthGame && phase != FishingPhase.Idle ? _depthM : 0f;

        // ---- the v2 fight's published reads (all neutral outside a live v2 fight) --------------

        /// <summary>The fish-slack "PULL now" tell (design §3): open while the hooked fish is between
        /// runs. Only the v2 fight phases carry it — pre-bite the field means the BOTTOM tell
        /// (<see cref="BottomSlackOpen"/>), and the legacy fight never signals it (contract).</summary>
        private bool FightSlackOpen(FishingPhase phase)
            => _rodFight != null && _rodFight.Effort01 <= 0f
               && (phase == FishingPhase.FightDeep || phase == FishingPhase.FightSurface);

        /// <summary>The diegetic rod-bend read (<see cref="RodFightMath.RodBend01"/>) — how loaded the
        /// rod DRAWS, published so the Art lane bends the rod and sags the line without knowing the
        /// maths. 0 outside the v2 fight (the legacy gauge reads Tension01 only, unchanged).</summary>
        private float FightRodBend01(FishingPhase phase)
        {
            if (_rodFight == null ||
                (phase != FishingPhase.FightDeep && phase != FishingPhase.FightSurface)) return 0f;
            return RodFightMath.RodBend01(_rodFight.Effort01, _lastSteerAlignment, _rodFight.Phase);
        }

        /// <summary>
        /// WHICH WAY SHE IS PULLING (Core <c>FishingState.FishRunDirX/Y</c>) — the EXACT vector the
        /// player's lean is scored against, handed to presentation so the water can show the truth rather
        /// than an approximation of it (see the field's own doc for why that distinction has teeth).
        /// Neutral (0,0) whenever she isn't running: outside the v2 fight, and in her slack windows, where
        /// there is nothing to lean against and a direction shown would be a lie.
        /// </summary>
        private Vector2 FightRunDir(FishingPhase phase)
        {
            if (_rodFight == null || _rodFight.Effort01 <= 0f ||
                (phase != FishingPhase.FightDeep && phase != FishingPhase.FightSurface)) return Vector2.zero;
            return _rodFight.DartDir;
        }

        /// <summary>
        /// WHERE SHE IS RIGHT NOW, in world metres — the one place the fight's geometry is composed, read
        /// by both the published line far-end and the deck-angle stance.
        ///
        /// <para><b>She is walked IN as she is won</b> (owner ask 2026-07-24). The fight runs along the
        /// line from where she was hooked to <see cref="_alongsideMetres"/> off the angler, and
        /// <c>RodFightSim.Approach01</c> says how far down that line she has been dragged. Reeling brings
        /// her closer; a run that takes line back pushes her out again. With no HUD, watching that gap
        /// close is the entire progress read — it is what replaced the landing bar.</para>
        ///
        /// <para>Her roam shrinks with the approach too (a fish a metre off the rod tip cannot range two
        /// metres), so the choreography tightens into a thrash at your feet instead of a wide swim.
        /// Measured from the LIVE angler each call, so walking the deck re-aims the whole thing free.</para>
        /// </summary>
        private Vector2 FishWorldPosition()
        {
            Vector2 angler = AnglerPosition;
            Vector2 fromAngler = _fightAnchorWorld - angler;
            float hookedRange = fromAngler.magnitude;

            // The line she is fought along. Degenerate (hooked on top of the angler) → hold the anchor.
            Vector2 dir = hookedRange > 1e-4f ? fromAngler / hookedRange : Vector2.zero;
            float alongside = Mathf.Min(_alongsideMetres, hookedRange);
            float range = Mathf.Lerp(hookedRange, alongside, Mathf.Clamp01(_rodFight.Approach01));

            // Her roam closes with her: at arm's length she thrashes, she doesn't swim.
            float roam = _fishRoamRadiusM * _rodFight.RoamRadiusScale
                       * (hookedRange > 1e-4f ? Mathf.Clamp01(range / hookedRange) : 1f);

            return angler + dir * range + _rodFight.FishOffset(roam, _deepEntryRoamFraction);
        }

        /// <summary>The line's far end relative to the ANGLER (Core FishingState.FishOffsetX/Y): the entry
        /// point working around the anchor while she's deep (a smaller excursion — see
        /// <see cref="_deepEntryRoamFraction"/>; it is what tells the player which way to lean before she's
        /// visible), the anchor plus her full choreography once she's up. Measured from the live transform
        /// each publish, so an angler repositioning on the deck reads a changing line angle for free.
        /// (0,0) outside the v2 fight.</summary>
        private Vector2 FightOffset(FishingPhase phase)
        {
            if (_rodFight == null || !_hasFightAnchor ||
                (phase != FishingPhase.FightDeep && phase != FishingPhase.FightSurface)) return Vector2.zero;
            return FishWorldPosition() - AnglerPosition;
        }

        private void EnsureHold()
        {
            if (_hold == null && _holdProvider != null)
                _hold = _holdProvider.GetComponent<IHold>();
        }

        /// <summary>How long until the next bite. Broken water emboldens fish, so a rough day simply
        /// FISHES FASTER (owner's ruling 2026-07-25 — the reward half of the weather trade): the whole
        /// window scales by <see cref="SeaFightMath.BiteDelayScale"/>, ×1 in a flat calm. The RNG draw
        /// itself is untouched, so a seeded rig still replays its own bite sequence.
        ///
        /// <para><b>And by the fish actually under you</b> (ADR 0025 S3): sitting on a school divides the
        /// wait by <see cref="SchoolInfluence.BiteRateMultiplier"/> — the owner's "one fish, lower bite
        /// rate; several fish, higher" — read from the SAME schools the fish finder is drawing. ×1 with no
        /// school under the rod, so an unwired rig and the owner's off switch both fish exactly as
        /// before.</para></summary>
        private float RandomBiteDelay()
        {
            float lo = Mathf.Min(_rod.MinBiteDelaySeconds, _rod.MaxBiteDelaySeconds);
            float hi = Mathf.Max(_rod.MinBiteDelaySeconds, _rod.MaxBiteDelaySeconds);
            float delay = lo + (float)(_rng?.NextDouble() ?? 0.0) * (hi - lo);

            SeaFishingSettings s = _config != null ? _config.SeaFishing : SeaFishingSettings.Default;
            return WithBiteWaitTrait(delay * SeaFightMath.BiteDelayScale(SeaState01(), s.SeaBoldness01)
                                           * CurrentSchoolInfluence().BiteDelayScale);
        }

        /// <summary>
        /// <paramref name="delay"/> (seconds to the next bite) with the player's
        /// <see cref="TraitStat.BiteWait"/> factor applied (traits slice 1, Patient Angler), read through
        /// the Core seam <see cref="GameServices.Traits"/>. Applied last, after the sea and the school, and it
        /// never touches the RNG draw, so a seeded rig replays the same bite sequence, only sooner. With no
        /// traits the factor is exactly 1 and the delay comes back untouched (bit-for-bit the old wait).
        /// </summary>
        public static float WithBiteWaitTrait(float delay)
            => TraitMath.Apply(delay, GameServices.Traits.PlayerMultiplier(TraitStat.BiteWait));

        #region Depth drop (Rod Fishing v2 Wave 2 — design §2.1/§2.3; maths in DepthDropMath)
        // The weighted-rig branch: no cast — the rig DROPS (Sinking), the player counts the fall
        // (heavier = faster), clicks to re-engage the reel and hold a band (→ Waiting at that depth), or
        // lets it bottom out (line goes slack — Depth01 = 1 + SlackWindowOpen, the "you felt the floor"
        // tell the Art lane's RodLineMath.SlackOvershoot pops on) and then HOLDS to reel up slightly into
        // the off-floor sweet spot. The held depth feeds the catch roll through BuildContext (a soft
        // weight — CatchResolver.EffectiveWeight). Everything here is deliberately self-contained so the
        // parallel flick-cast wave (WindBack/Cast) rebases past it trivially.

        // The owner's DepthDrop tunables ride the SAME serialized GameConfig field the flick-cast uses
        // (declared with the cast fields above) — one config, both settings blocks (rebase dedupe).

        [Header("Depth drop (Rod Fishing v2 — the weighted-rig branch)")]
        [Tooltip("The rig/lure weight tied on (kg) — HEAVIER FALLS FASTER, so this is the count-the-fall " +
                 "tactical choice (§2.3, owner decision #4). A Handline at/above the config's " +
                 "WeightedHandlineMinKg fishes the depth branch; below it, the cast/bobber branch. " +
                 "Jig/Longline gear always fish the depth branch. Gear/tackle UI drives this later.")]
        [Min(0f)] [SerializeField] private float _rigWeightKg = 0.05f;
        [Tooltip("Dev/test override for the bathymetric water column here (m). < 0 = read the real " +
                 "bathymetry (TidalTerrain + water level — the TidalWalkability composition).")]
        [SerializeField] private float _waterColumnOverrideM = -1f;

        // Live depth-game state. NOT saved — the drop is a live interaction, re-run from input.
        private bool _depthGame;    // this cast is the weighted-rig branch
        private float _depthM;      // how deep the rig is (m)
        private float _floorM;      // floor of the reachable band (m) — min(bathymetry, line)
        private bool _bottomed;     // resting on the floor (the slack tell)

        /// <summary>The rig depth read, 0 surface .. 1 floor — what <c>FishingState.Depth01</c> publishes.</summary>
        public float Depth01 => _depthGame ? DepthDropMath.Depth01(_depthM, _floorM) : 0f;

        private DepthDropSettings DepthSettings => _config != null ? _config.DepthDrop : DepthDropSettings.Default;

        /// <summary>Wire the depth game without the scene lifecycle (tests / dev): the rig weight, a fixed
        /// water column (PositiveInfinity = uncapped open water), and optionally the config. Call after
        /// <see cref="Configure(IHold, FishSpeciesDef[], string, Gear, int)"/>.</summary>
        public void ConfigureDepthDrop(float rigWeightKg, float waterColumnMeters = float.PositiveInfinity,
                                       GameConfig config = null)
        {
            _rigWeightKg = rigWeightKg;
            _waterColumnOverrideM = waterColumnMeters;   // +Infinity = uncapped; FloorMeters clamps to the line
            if (config != null) _config = config;
        }

        /// <summary>Start the drop: freeze this spot's reachable band, spool loose, publish Sinking.
        /// A DRY spot (an on-foot angler standing on planks/land — the bathymetry under the rig reads no
        /// water column) refuses cozily and stays Idle: a weighted rig straight down lands on the boards,
        /// not in the sea. No penalty, no stuck state — step to the water (or wade in) and drop there.
        /// Over any actual water the shallows behave as ever: a short column just bottoms out fast (the
        /// slack tell reads quickly in the shallows — correct, not a bug).</summary>
        private void BeginDrop()
        {
            float columnM = WaterColumnMeters();
            if (columnM <= 0f)
            {
                Debug.Log("[Fishing] No water under the rig here — it would just sit on the boards. Drop it over the side.");
                EventBus.Publish(new DevNotice("No water under you here — drop the rig over the water."));
                return;   // stay Idle; nothing entered the water
            }

            _depthGame = true;
            _depthM = 0f;
            _bottomed = false;
            _floorM = DepthDropMath.FloorMeters(columnM, _rod.LineMetres);
            PromiseAFeedingSea();
            Emit(FishingPhase.Sinking, 0f, 0f);
        }

        /// <summary>The Sinking tick: integrate the fall (weight → speed, DepthDropMath.SinkSpeedMps), then
        /// either a CLICK re-engages the reel (hold this band → Waiting), or the floor arrives and the line
        /// goes slack (→ Waiting, bottomed). Publishes every tick so Depth01 is a continuous read.</summary>
        private void TickSinking(float dt, bool pressed)
        {
            DepthDropSettings s = DepthSettings;
            float speed = DepthDropMath.SinkSpeedMps(_rigWeightKg, s.SinkSpeedPerKgMps,
                                                     s.MinSinkSpeedMps, s.MaxSinkSpeedMps);
            _depthM = DepthDropMath.FallStep(_depthM, speed, dt, _floorM);

            if (pressed) { EngageReel(); return; }                       // click → hold this band (§2.3 step 2)
            if (DepthDropMath.IsBottomed(_depthM, _floorM)) { OnBottomedOut(); return; }
            Emit(FishingPhase.Sinking, 0f, 0f);
        }

        /// <summary>The Waiting-with-a-held-depth tick: HOLD reels the rig UP a little (the lift off the
        /// floor into the sweet window — §2.3 step 4). The reel is engaged, so releasing just holds the
        /// band; the bite timer runs in the caller as ever.</summary>
        private void TickDepthHold(float dt, bool actionHeld)
        {
            if (!actionHeld) return;
            _depthM = DepthDropMath.ReelStep(_depthM, _rod.ReelUpMetresPerSecond, dt);
            _bottomed = DepthDropMath.IsBottomed(_depthM, _floorM);
            Emit(FishingPhase.Waiting, 0f, 0f);
        }

        /// <summary>Click during the fall: the reel re-engages and the rig holds this band — Waiting, at
        /// the held Depth01, bite timer running against the depth-weighted pool.</summary>
        private void EngageReel()
        {
            _bottomed = DepthDropMath.IsBottomed(_depthM, _floorM);
            _phaseTimer = RandomBiteDelay();
            Emit(FishingPhase.Waiting, 0f, 0f);
        }

        /// <summary>The rig hit the floor of the reachable band: the line goes SLACK — Depth01 = 1 and
        /// SlackWindowOpen turns on in one publish (the transition the Art lane pops its overshoot from).
        /// The reel winds on; the bait sits on the mud until the player lifts it.</summary>
        private void OnBottomedOut()
        {
            _bottomed = true;
            _phaseTimer = RandomBiteDelay();
            Emit(FishingPhase.Waiting, 0f, 0f);
        }

        private void ResetDepthGame()
        {
            _depthGame = false;
            _depthM = 0f;
            _floorM = 0f;
            _bottomed = false;
        }

        /// <summary>The bathymetric water column here (m) — the TidalWalkability composition (water level −
        /// ground elevation) over the Core seams, never the World/Player concretes (rule 4). Either service
        /// absent → no authored bathymetry → an uncapped column (the band is line-length-capped only, the
        /// same "service absent → gate off" posture). The dev/test override wins when set.</summary>
        private float WaterColumnMeters()
        {
            if (_waterColumnOverrideM >= 0f) return _waterColumnOverrideM;
            ITidalTerrain terrain = GameServices.TidalTerrain;
            IEnvironmentService env = GameServices.Environment;
            if (terrain == null || env == null) return float.PositiveInfinity;
            double now = GameServices.Clock != null ? GameServices.Clock.TotalSeconds : 0.0;
            return TidalExposure.WaterDepth(env.WaterLevelAt(now), terrain.ElevationAt(AnglerPosition));
        }

        /// <summary>What <c>FishingState.Depth01</c> should carry for a publish: the live rig depth during
        /// the depth game (including through bite/fight — the rig IS at that depth), 0 on the legacy path
        /// and once the interaction resolves back to Idle.</summary>
        private float DepthRead01(FishingPhase phase)
            => _depthGame && phase != FishingPhase.Idle ? DepthDropMath.Depth01(_depthM, _floorM) : 0f;

        /// <summary>What <c>FishingState.SlackWindowOpen</c> should carry for a publish: the BOTTOM slack
        /// tell — true only while the bottomed rig rests on the floor pre-bite (Sinking/Waiting). Fight
        /// phases own the field's fish-slack meaning in the fight waves; results/idle never signal it.</summary>
        private bool BottomSlackOpen(FishingPhase phase)
            => _depthGame && _bottomed && (phase == FishingPhase.Sinking || phase == FishingPhase.Waiting);

        #endregion

        private CatchContext BuildContext()
        {
            IGameClock clock = GameServices.Clock;
            IEnvironmentService env = GameServices.Environment;
            float tide = env != null ? env.Sample().TideHeight : 0f;
            float hour = clock != null ? clock.HourOfDay : 12f;
            Season season = clock != null ? clock.Season : Season.HighSummer;
            // The tide's RATE, not its height — a central difference on the environment's own water
            // level, the same derivative the school model reads, so a species barred from the water at
            // slack is barred from the roll at slack (owner ruling 2026-09-06). NaN when there is no
            // environment to sample, which every gate reads as "no gate".
            double now = clock != null ? clock.TotalSeconds : 0.0;
            float tideRate = TideRateMetresPerHour(env, now);

            return new CatchContext(EffectiveRegionId, tide, hour, season, _gear,
                                    _depthGame ? _depthM : CatchContext.NoDepth, _floorM,
                                    TiedOnLure, BaitOnTheHook, CurrentSchoolInfluence(),
                                    tideRate, SchoolSettings.MovingWaterMetresPerHour);
        }

        /// <summary>
        /// Signed rate of change of the water level, metres per in-game hour — flood positive, ebb
        /// negative, near zero at slack. A CENTRAL DIFFERENCE on the environment's own
        /// <c>WaterLevelAt</c>, so it is the honest derivative of the one tide the whole game reads
        /// rather than a second tide model (rule 5). <see cref="float.NaN"/> when the tide cannot be
        /// sampled, which every gate reads as no gate.
        /// </summary>
        private float TideRateMetresPerHour(IEnvironmentService env, double gameSeconds)
        {
            if (env == null) return float.NaN;
            float secondsPerDay = _config != null ? _config.SecondsPerDay : GameConfig.DefaultSecondsPerDay;
            double secondsPerHour = secondsPerDay / 24.0;
            if (secondsPerHour <= 0.0) return float.NaN;

            const double stepHours = 0.1;
            double half = stepHours * secondsPerHour * 0.5;
            float a = env.WaterLevelAt(gameSeconds - half);
            float b = env.WaterLevelAt(gameSeconds + half);
            return (float)((b - a) / stepHours);
        }

        #region Fish schools (ADR 0025 S3 — the fish the finder draws ARE the fish that bite)
        // The owner's honesty invariant, wired: this controller PRODUCES the school model (so it exists
        // whether or not any boat has a fish finder fitted — delete the finder tomorrow and the fishing is
        // unchanged), and READS the same model twice per cast — once to scale the wait for a bite
        // (RandomBiteDelay) and once to weight the species roll (BuildContext). The finder's card reads
        // the very same registered instance through IFishSchools.MarksAt.

        private FishSchoolModel _schoolModel;

        // Read-path scratch, allocated once (rule 7): a cast is resolved without a single allocation.
        private readonly System.Collections.Generic.List<FishSchool> _schoolScratch =
            new System.Collections.Generic.List<FishSchool>(FishSchoolMath.SearchCells);
        private readonly System.Collections.Generic.List<string> _schoolSpeciesScratch =
            new System.Collections.Generic.List<string>(8);

        /// <summary>The owner's school tuning (<see cref="GameConfig.FishSchools"/>), falling back to the
        /// shipped defaults on a rig with no config — the module's standing gate-off posture.</summary>
        private FishSchoolSettings SchoolSettings
            => _config != null ? _config.FishSchools : FishSchoolSettings.Default;

        /// <summary>
        /// WHERE THE LINE IS IN THE WATER — the bobber on the cast path, the angler's own feet on the
        /// weighted/depth path (the rig goes straight down). The schools are queried here rather than at
        /// the boat, because "am I over the fish" is a question about the hook, not about the helm.
        /// </summary>
        private Vector2 FishingSpot
            => !_depthGame && _lastCast.IsCast ? _lastCast.LandingPoint : AnglerPosition;

        /// <summary>
        /// The schools under the hook right now, reduced to what they are worth
        /// (<see cref="SchoolInfluence"/>). Sampled at the moment it is needed rather than cached at the
        /// cast, so drifting off the fish while you wait genuinely loses you the school — which is the
        /// same truth the finder's glass is showing at that instant.
        ///
        /// <para><see cref="GameServices.FishSchools"/> is never null (it is the empty sea until a model
        /// registers), so this needs no null check and returns a neutral influence wherever there is no
        /// model — EditMode, a bare art scene, a region with no fish authored yet.</para>
        /// </summary>
        private SchoolInfluence CurrentSchoolInfluence()
        {
            double now = GameServices.Clock != null ? GameServices.Clock.TotalSeconds : 0.0;
            return SchoolInfluence.At(GameServices.FishSchools, FishingSpot, now,
                                      _depthGame ? _depthM : CatchContext.NoDepth,
                                      DepthSettings, SchoolSettings,
                                      _schoolScratch, _schoolSpeciesScratch);
        }

        /// <summary>
        /// Build and register the region's school model (<see cref="GameServices.FishSchools"/>).
        ///
        /// <para><b>The pool is the very same array the catch resolver rolls from</b>, which is what makes
        /// "the school holds fish that could actually bite here" structural rather than a thing to
        /// remember. Called on enable and again from <see cref="Configure"/> whenever a model is already
        /// installed, so a re-wired region's schools follow its species — and never installed from
        /// EditMode, where there is no scene lifecycle and tests build the model directly.</para>
        /// </summary>
        private void InstallSchoolModel()
        {
            _schoolModel = new FishSchoolModel(new LiveFishSchoolWorld(_config, _regionId), _regionFish);
            GameServices.FishSchools = _schoolModel;
        }
        #endregion

        // ---- what's on the hook (owner's ruling 2026-07-25) ---------------------------------------

        /// <summary>The lure presentation currently tied on, or <see cref="LureTag.None"/> with an empty
        /// rod. Tackle is presence-owned and never consumed, so this needs no stock check.</summary>
        private LureTag TiedOnLure => _tackle != null ? _tackle.Lure : LureTag.None;

        /// <summary>
        /// The species the bait on the hook draws — or null when there is no bait to fish with, which is
        /// the owner's rule made concrete: <b>no bait, no bait-fishing</b>. It reads the live wallet, not
        /// just the serialized selection, so an empty box silently reverts you to fishing the lure alone
        /// rather than pretending you baited up.
        /// </summary>
        private System.Collections.Generic.IReadOnlyList<string> BaitOnTheHook
            => _bait != null && TackleBox.HasBait(GameServices.Save?.Current, _bait.Id)
                ? _bait.FavorsSpeciesIds
                : null;

        /// <summary>
        /// Does this rig use the bait/tackle system at all? A rig with nothing wired — no bait, no
        /// tackle, no boxes to pick from — predates the system (every EditMode fixture, every greybox
        /// scene built before it), and must keep fishing exactly as it always did.
        ///
        /// <para>This is the same gate-off posture the rest of the module already takes: no authored
        /// bathymetry means open water, no environment service means a flat calm. A new subsystem
        /// degrades to "as before", never to "refuses to work".</para>
        /// </summary>
        private bool KitConfigured
            => _tackle != null || _bait != null
            || (_tackleBox != null && _tackleBox.Length > 0)
            || (_baitBox != null && _baitBox.Length > 0);

        /// <summary>
        /// TRUE when there is something on the end of the line worth casting — bait in the box, or
        /// tackle tied on. On an unconfigured rig this is always true (see <see cref="KitConfigured"/>).
        ///
        /// <para>On a rig that DOES carry a kit, the owner's rule bites: no bait and no tackle means
        /// nothing to fish with. The starting grant makes that near-impossible in play, so this is a
        /// safety net against a stripped rig rather than an everyday gate.</para>
        /// </summary>
        public bool HasSomethingOnTheHook
            => !KitConfigured
            || TiedOnLure != LureTag.None
            || (_bait != null && TackleBox.HasBait(GameServices.Save?.Current, _bait.Id));

        /// <summary>
        /// Spend one bait: at the LANDED CATCH with the shipped <c>GameConfig.BaitSpentOnCatchOnly</c>
        /// enabled, or at the BITE with the flag OFF (also the missing-config fallback). A cast with
        /// no bite costs nothing in either mode. Silent no-op on a bare lure or an unconfigured rig.
        /// </summary>
        private void SpendBait()
        {
            if (_bait == null) return;
            TackleBox.TrySpendBait(GameServices.Save?.Current, _bait.Id);
        }

        // ---- working the lure (owner's ask 2026-07-25) --------------------------------------------

        /// <summary>How the rod is actually being worked this cast — measured from the pointer, reset
        /// at every new cast so last cast's rhythm never carries over.</summary>
        private readonly JigWork _jig = new JigWork();

        /// <summary>
        /// THE ACTION THE ROD IS ASKING FOR right now. A lure's own <see cref="JigStyle"/> when one is
        /// tied on and NO bait is fishing — because bait fishes itself, and a baited hook doesn't care
        /// whether you sit still (the owner's rule: "nearly dead, but bait still fishes").
        /// </summary>
        private JigStyle WantedJigStyle
            => _tackle != null && BaitOnTheHook == null ? _tackle.JigStyle : JigStyle.None;

        /// <summary>How well the rod is being worked, 0..1. Always 1 when nothing needs working.</summary>
        public float JigQuality01
        {
            get
            {
                JiggingSettings j = _config != null ? _config.Jigging : JiggingSettings.Default;
                return JigMath.Quality01(WantedJigStyle, _jig.StrokesPerSec, _jig.StrokeMetres, in j);
            }
        }

        /// <summary>How much SLOWER the wait runs because the lure isn't being worked properly — 1 when
        /// it's worked well (or needs no working), rising toward the dead-lure multiple when it hangs
        /// still. The controller divides its countdown by this.</summary>
        private float JigDelayScale()
        {
            JiggingSettings j = _config != null ? _config.Jigging : JiggingSettings.Default;
            return JigMath.BiteDelayScale(WantedJigStyle, JigQuality01, in j);
        }

        /// <summary>Put a bait on / tie a tackle on (the dev cycle, the shop, and tests all come
        /// through here rather than poking the fields). Working state resets — a fresh lure is a fresh
        /// rhythm, and the old one's tempo must not be credited to the new one.</summary>
        public void SetBait(BaitDef bait) { _bait = bait; _jig.Reset(); }

        /// <summary>See <see cref="SetBait"/>.</summary>
        public void SetTackle(TackleDef tackle) { _tackle = tackle; _jig.Reset(); }

        /// <summary>The bait currently selected (may be one the player has run out of — see
        /// <see cref="BaitOnTheHook"/> for what is actually fishing).</summary>
        public BaitDef Bait => _bait;

        /// <summary>The tackle currently tied on.</summary>
        public TackleDef Tackle => _tackle;

        /// <summary>The authored bait/tackle the dev cycle walks (builder-wired).</summary>
        public BaitDef[] BaitBox => _baitBox;
        public TackleDef[] TackleBoxItems => _tackleBox;
    }
}
