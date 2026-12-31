using UnityEngine;
using UnityEngine.InputSystem;
using HiddenHarbours.Core;

namespace HiddenHarbours.Fishing
{
    /// <summary>
    /// PLACEHOLDER fishing input for the greybox: Space OR the left mouse button is the single fishing
    /// action, and the MOUSE aims the flick-cast (Rod Fishing v2 §2.2 — mouse-first, the owner's call).
    /// HOLD to start the wind-back, drag the mouse behind the character, sweep it forward past them and
    /// RELEASE to let the spool loose; after a bite, HOLD to reel and RELEASE to ease — pulse to land the
    /// fish before the line snaps. Feeds the held state + the pointer (world space, under the main
    /// camera) to <see cref="FishingController.Tick"/> every frame. Replace with the real Action binding
    /// via the InputService later (ui-ux, the Haul(hold/release) intent).
    ///
    /// <para><b>GAMEPAD SEAM (deliberately not built).</b> The pad fallback maps the RIGHT STICK to the
    /// gesture: stick pulled back = wind-back, snapped forward = the sweep, trigger release = the spool.
    /// When it lands it slots in HERE — synthesize a pointer offset around the character from the stick
    /// and feed the same <c>(held, pointerWorld, pointerValid)</c> triple; the controller and the maths
    /// need no change (they only ever see samples).</para>
    ///
    /// <para><b>The mode gate (Build 5, re-cut for DOCK-FIRST rod fishing).</b> Rod/handline fishing is
    /// live wherever the player can actually work a rod: <see cref="ControlMode.OnFoot"/> (the dock, the
    /// shore, wading the flats — Rod Fishing v2 is DOCK-FIRST, the owner's locked decision) and
    /// <see cref="ControlMode.OnDeck"/> (the boat's deck, exactly as Build 5 shipped). It stays DEAD at
    /// the helm (<see cref="ControlMode.Aboard"/> — you're steering, and Space is the oar brace there)
    /// and under a modal <see cref="InteractionGate"/>, the same <see cref="ControlModeChanged"/>
    /// subscription discipline as <see cref="DevTrapInput"/>/<see cref="TrapHaulController"/>.
    /// AND — because Space is ALSO the trap-haul pull key on the same GameObject — the cast stands down while
    /// a <see cref="TrapHaulController"/> haul is live, so pressing Space during a haul pulls the rope and
    /// never also casts a line (the owner's blocking bug: Space double-bound cast + pull). On foot there is
    /// no key clash: the dig/interact verbs ride E, and the helm's Space brace is gated Aboard.</para>
    ///
    /// <para><b>The haul is now a HOLD — the release latch (Build 6, the resurrected bug).</b> The trap haul
    /// was redesigned from a tap into a <b>hold</b> (hold Space with the swell), so the player is very likely
    /// STILL HOLDING Space at the instant the haul ends. The cast gate reopens on that same frame, and
    /// <see cref="FishingController"/> starts a cast on the RISING EDGE of <c>held</c> — so the held key would
    /// flip false→true and immediately fling out a handline (exactly the owner's bug, resurrected by the hold).
    /// This component kills it with a <b>latch</b>: any tick during which a haul is live ARMS a
    /// "require-release" flag, and once armed the cast swallows the still-held key until it sees a genuine
    /// RELEASE. So after a haul a new cast needs an actual release-then-press, never the carried-over hold.
    /// (The off-deck / modal gates do NOT arm the latch — only a live haul does — so coming on deck with the
    /// key already down still casts, the established behaviour.)</para>
    ///
    /// <para><b>No stranded casts.</b> When the gate is closed we do NOT stop calling <see cref="FishingController.Tick"/>
    /// — that would freeze a cast/fight already in flight. We keep ticking with <c>held=false</c>, which
    /// (a) can never START a new cast (a fresh cast needs a rising edge, impossible while held is forced
    /// false) and (b) lets any in-flight bite/fight ease to its cozy resolution (a slack line throws the
    /// hook, no penalty) instead of hanging mid-cast.</para>
    /// </summary>
    [RequireComponent(typeof(FishingController))]
    public sealed class DevFishingInput : MonoBehaviour
    {
        private FishingController _fishing;
        private TrapHaulController _haul;   // sibling on the same Dory GO; may be null on a fishing-only rig
        private PotDeckWorkController _deckWork;   // Build-7 deck-work sibling; may be null / appear late
        // Where the player's control lives (ControlModeChanged, via Core). The rod is live ON FOOT (the
        // dock/shore — dock-first, the owner's call) and ON DECK; dead at the helm (you're steering).
        private ControlMode _mode;
        // The hold-haul release latch (Build 6): true once a live haul has been seen, until the pull key is
        // released. While set, a still-held key is swallowed so the haul's carried-over hold can never flip
        // into a fresh cast the instant the haul ends. Only a live haul arms it (not the deck/modal gates).
        private bool _requireReleaseBeforeCast;

        // The raw cast action on the previous tick: a refused cast speaks on the PRESS (the rising edge),
        // once, and never on the frames the key stays down.
        private bool _rawHeldLastTick;

        /// <summary>
        /// What a refused cast says, on the notice channel (<see cref="DevNotice"/>). Constants on the
        /// component, the in-lane pattern <see cref="DevTrapInput"/> keeps: Fishing may not reach the
        /// HUD's or the player's strings class (rule 4), and a notice is the ruled home of a refusal.
        /// The keys named are the ones this file and the interact verb read today (Space / left mouse
        /// here, E for the interact) — main binds no display name to read them from, so if either is
        /// rebound these lines move with it.
        /// </summary>
        public const string NoticeCastAtHelm =
            "No casting from the helm — " + KeyNames.Interact + " to step back on deck, then cast.";

        /// <inheritdoc cref="NoticeCastAtHelm"/>
        public const string NoticeCastNeedsRod =
            "Pick up a rod first with " + KeyNames.Interact + " — then hold " + KeyNames.LeftMouse + " or " + KeyNames.Space + " and flick to cast.";

        /// <summary>The two above with a pad in hand.</summary>
        public const string PadNoticeCastAtHelm =
            "No casting from the helm — " + KeyNames.PadConfirm + " to step back on deck, then cast.";

        /// <inheritdoc cref="PadNoticeCastAtHelm"/>
        public const string PadNoticeCastNeedsRod =
            "Pick up a rod first with " + KeyNames.PadConfirm + " — then hold " + KeyNames.PadWork + ", pull the " + KeyNames.PadRod + " back and let go to cast.";

        /// <inheritdoc cref="NoticeCastAtHelm"/>
        public const string NoticeCastHandsFull = "Put one thing down first. Your rod is on your back.";

        /// <inheritdoc cref="NoticeCastAtHelm"/>
        public const string NoticeCastOnAnothersDeck = "No casting from somebody else's boat.";

        /// <summary>The handline FSM this drives (required sibling). Resolved lazily + cached so it works
        /// whether Awake has run (play mode) or not (EditMode AddComponent doesn't fire Awake).</summary>
        private FishingController Fishing => _fishing != null ? _fishing : (_fishing = GetComponent<FishingController>());

        /// <summary>The sibling haul controller (may be null on a fishing-only rig). Resolved lazily and
        /// cached: the editor builders add DevFishingInput before the TrapHaulController, so an Awake-time
        /// lookup would miss it — this self-heals whenever the sibling appears (a cheap, alloc-free lookup
        /// on the one boat object until it resolves).</summary>
        private TrapHaulController Haul => _haul != null ? _haul : (_haul = GetComponent<TrapHaulController>());

        /// <summary>The Build-7 deck-work sibling (spawned on demand by the haul controller when the first
        /// deck-working pot surfaces — so this MUST stay lazy and self-healing, same as <see cref="Haul"/>).
        /// While a pot is aboard being worked, Space belongs to the DECK (pick/band/bait holds): the cast
        /// stands down and, because those are HOLDS, the release latch arms exactly as it does for the
        /// haul — the deck's carried-over hold can never flip into a cast when the pot clears.</summary>
        private PotDeckWorkController DeckWork
            => _deckWork != null ? _deckWork : (_deckWork = GetComponent<PotDeckWorkController>());

        private void OnEnable()
        {
            // Fresh components boot ON FOOT — the game starts ashore (the ControlSwitcher's own default)
            // and the walking player must be able to fish from the very first frame (the owner's dock-first
            // playtest bug: standing on the dock, "clicking or space did not take out my rod"). Every
            // transition (and the region-arrival re-assert) republishes the mode, which keeps this correct
            // across boarding, the helm and scene hops.
            _mode = ControlMode.OnFoot;
            _carried = false;
            EventBus.Subscribe<ControlModeChanged>(OnControlModeChanged);
            EventBus.Subscribe<CarriedAboardChanged>(OnCarriedAboardChanged);
            LiveCount++;
        }

        /// <summary>How many of these are awake. With none (his boat withheld, or in another region) nothing
        /// here can say why a cast is refused; <see cref="AnothersDeckCastRefusal"/> then does.</summary>
        public static int LiveCount { get; private set; }

        private void OnDisable()
        {
            LiveCount--;
            EventBus.Unsubscribe<ControlModeChanged>(OnControlModeChanged);
            EventBus.Unsubscribe<CarriedAboardChanged>(OnCarriedAboardChanged);
        }

        // On somebody else's deck the mode reads OnDeck, but a fish landed from here would go into HIS boat's
        // hold, wherever she lies. The rod stands down there, as the pot and haul keys do.
        private bool _carried;

        /// <summary>Public so tests can drive the carried gate through the same path the bus uses.</summary>
        public void OnCarriedAboardChanged(CarriedAboardChanged e) => _carried = e.Carried;

        /// <summary>Public so tests can drive the mode gate through the same path the bus uses.</summary>
        public void OnControlModeChanged(ControlModeChanged e) => _mode = e.Mode;

        /// <summary>True while the rod/handline cast is worked — ON FOOT (dock/shore) or ON DECK, not at
        /// the helm, not under a modal dialogue, not while a trap haul OR a deck pot being worked
        /// (Build 7) owns the Space key, and not while a ROPE owns the flick (M2-38: standing at a cleat,
        /// the cast gesture throws a mooring line, not a handline — see <see cref="CastActionClaim"/>).
        /// Public + input-free so the gate itself is EditMode-testable.</summary>
        public bool FishingLive => (_mode == ControlMode.OnFoot || _mode == ControlMode.OnDeck)
                                   && !_carried
                                   && !InteractionGate.IsBlocked
                                   && !CastActionClaim.IsClaimed
                                   && !(Haul != null && Haul.IsHauling)
                                   && !(DeckWork != null && DeckWork.HasPotAboard)
                                   && RodIsToHand;

        [Header("The rod is a THING you hold (owner's ruling, 2026-08-13)")]
        [Tooltip("Require the rod to be IN THE FISHER'S HANDS before a cast is live. This is the ruling — " +
                 "'the player always has a rod available to use; this should be a carried item like any " +
                 "item'. ⚠️ Turn it OFF and fishing is always-on again, which is the pre-ruling behaviour: " +
                 "it exists for QA and for bisecting a cast bug without hunting down a rod, and it ships ON.")]
        [SerializeField] private bool _requireRodInHand = true;

        [Tooltip("The TOOL id that must be in hand (tool.rod). Distinct from gear.rod, which is the " +
                 "OWNERSHIP record — holding and owning are different facts.")]
        [SerializeField] private string _rodToolId = "tool.rod";

        [Tooltip("ALSO require the player to OWN the rod. ⚠️ Ships OFF, and that is the owner's call: " +
                 "holding is enough, because ownership matters at the shop, not at the shore. It is a " +
                 "field rather than a deletion because the rod is meant to be BOUGHT at Nine Mile Creek — " +
                 "the day the opening stops standing a free rod on the wharf, this is the switch that " +
                 "makes the purchase bite.")]
        [SerializeField] private bool _requireRodOwnership;

        [Tooltip("Owned-gear id checked when the ownership gate above is on (gear.rod). Matches the " +
                 "GearOffer id, exactly as ClamDig's shovel-ownership field does.")]
        [SerializeField] private string _rodGearId = "gear.rod";

        /// <summary>
        /// Is the rod to hand — i.e. may a cast start at all?
        ///
        /// <para>Asked through Core (<see cref="CarriedItem.InHand"/>), so this file still cannot see
        /// <c>CarryHands</c>; Fishing does not reference Player and must not start (rule 4). Both gates
        /// are configurable and both default to the owner's stated answer: the rod must be HELD, and need
        /// not be OWNED.</para>
        ///
        /// <para><b>Why the ownership leg reads the save directly instead of calling
        /// <c>PlayerGear.CanRodFish</c>, which is exactly the helper written for this.</b> Same rule-4
        /// wall: <c>PlayerGear</c> is a Player-module static and Fishing may not reach it. So it asks the
        /// same question of the same Core save seam, which is what that helper does too — the in-lane
        /// pattern <c>ClamDig.OwnsShovel</c> has used since it shipped. The duplication is real and it is
        /// the honest cost of the boundary; collapsing it would mean moving the capability read into Core,
        /// which is a lead-architect call and not this PR's.</para>
        ///
        /// <para>Public + input-free so the gate is EditMode-testable, exactly like
        /// <see cref="FishingLive"/> around it.</para>
        /// </summary>
        public bool RodIsToHand
        {
            get
            {
                if (_requireRodInHand && !RodInHand) return false;
                if (_requireRodOwnership && !OwnsRod()) return false;
                return true;
            }
        }

        private bool RodInHand => CarriedItem.InHand(_rodToolId)
            || (_rodToolId == "tool.rod" && CarriedRod.TryRead(GameServices.Hands, out _));

        // On his back with a hand free: the cast press brings it to his hand and then goes on.
        private bool _rodComing;

        private bool RodOnBack(out IToolsOnBack back)
        {
            back = HandActs.HandsOf(InteractActorProbe.Current) as IToolsOnBack;
            return back != null && back.OnBack != null
                   && (string.Equals(back.OnBack.DefId, _rodToolId, System.StringComparison.Ordinal)
                       || (_rodToolId == "tool.rod" && back.OnBack is IRodFishingEquipment { IsFishingRod: true }));
        }

        private bool CastWouldBeLive => (_mode == ControlMode.OnFoot || _mode == ControlMode.OnDeck) && !_carried
            && !InteractionGate.IsBlocked && !ShellFlow.WorldInputBlocked && !CastActionClaim.IsClaimed
            && !(Haul != null && Haul.IsHauling) && !(DeckWork != null && DeckWork.HasPotAboard)
            && !(_requireRodOwnership && !OwnsRod());

        // True while the press waits for the rod. A press already let go is given back as the tap it was.
        private bool WaitsForTheRod(ref bool rawHeld)
        {
            if (!_rodComing) return false;
            if (HandActs.HandsOf(InteractActorProbe.Current) is IToolsOnBack { IsTakingDown: true }) return true;
            _rodComing = false;
            if (RodInHand) rawHeld = true;
            return false;
        }

        private bool OwnsRod()
        {
            var save = GameServices.Save?.Current;
            return save?.OwnedGear != null && !string.IsNullOrEmpty(_rodGearId)
                   && save.OwnedGear.Contains(_rodGearId);
        }

        /// <summary>Wire the rod gates in one call (tests / editor). Pass <c>requireInHand: false</c> to
        /// get the pre-ruling always-on behaviour, which is what a test sets to prove the gate is the
        /// thing doing the work.</summary>
        public void ConfigureRodGate(bool requireInHand, string rodToolId,
                                     bool requireOwnership = false, string rodGearId = "gear.rod")
        {
            _requireRodInHand = requireInHand;
            _rodToolId = rodToolId;
            _requireRodOwnership = requireOwnership;
            _rodGearId = rodGearId;
        }

        // The camera that maps the mouse into the world (cached; Camera.main is a tag lookup).
        private Camera _cam;
        private PadRodPointer _padRod;

        private void Update()
        {
            bool keyHeld = Keyboard.current != null && Keyboard.current.spaceKey.isPressed;
            bool mouseHeld = Mouse.current != null && Mouse.current.leftButton.isPressed;
            bool pointerValid = TryPointerWorld(out Vector2 pointerWorld);
            // The pad's hand on the rod: always followed, so a press is never met by a stale draw, and it is
            // the pointer whenever the pad is the device in use.
            GameConfig config = GameServices.Config;
            bool padHeld = PadInput.Held(PadAct.Work);
            Vector2 rod = _padRod.Tick(Time.deltaTime, PadInput.Aim, Fishing.Phase == FishingPhase.WindBack,
                Fishing.AnglerPosition,
                config != null ? config.PadRodReachMetres : GameConfig.DefaultPadRodReachMetres,
                config != null ? config.PadRodSwingSeconds : GameConfig.DefaultPadRodSwingSeconds,
                config != null ? config.PadRodLeastDraw : GameConfig.DefaultPadRodLeastDraw, ref padHeld);
            if (PadInput.Device != null && (padHeld || ActiveControlDevice.Current == ControlDevice.Gamepad))
            {
                pointerWorld = rod;
                pointerValid = true;
            }
            Fishing.CheckShorePrompt(Time.deltaTime, FishingLive && !ShellFlow.WorldInputBlocked);
            TickFishing(Time.deltaTime, keyHeld || mouseHeld || padHeld, pointerWorld, pointerValid);
        }

        /// <summary>The mouse in world space under the main camera, or false when either is missing
        /// (headless / no camera yet) — the flick then simply can't start, nothing throws.</summary>
        private bool TryPointerWorld(out Vector2 world)
        {
            world = default;
            var mouse = Mouse.current;
            if (mouse == null) return false;
            if (_cam == null || !_cam.isActiveAndEnabled) _cam = Camera.main;
            if (_cam == null) return false;
            Vector2 screen = mouse.position.ReadValue();
            Vector3 w = _cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -_cam.transform.position.z));
            world = new Vector2(w.x, w.y);
            return true;
        }

        /// <summary>Pointer-less tick (legacy/test path): the gate + latch behave identically, but with no
        /// pointer a fresh wind-back can never start — in-flight phases still advance.</summary>
        public void TickFishing(float dt, bool rawHeld) => TickFishing(dt, rawHeld, default, false);

        /// <summary>Advance the handline FSM by <paramref name="dt"/>, applying the deck/haul gate AND the
        /// hold-haul release latch to the raw action state. When the gate is closed the fishing tick still runs
        /// but with <c>held=false</c> — it can never start a fresh cast (needs a rising edge) yet lets any
        /// cast/fight in flight ease to its cozy resolution rather than strand; an UN-FLOWN wind-back is the
        /// one exception and is aborted outright (<see cref="FishingController.CancelCastGesture"/>) — the
        /// forced release must not fling a half-made gesture. The latch (see the class doc) additionally
        /// swallows a key still held from a just-ended HAUL until it is released, so the haul's carried-over
        /// hold never flips into a cast. Public so a test can drive it without real key input.</summary>
        public void TickFishing(float dt, bool rawHeld, Vector2 pointerWorld, bool pointerValid)
        {
            // Arm the release latch for as long as a haul is (or has just been) live — any haul tick sets it,
            // so however the haul ends the still-held pull key is caught before it can become a cast. Build 7:
            // a pot being worked on the deck arms it the same way (its pick/band/bait actions are HOLDS on
            // the same key; the pot clearing — set, or auto-resolved — must not turn a held key into a cast).
            if ((Haul != null && Haul.IsHauling) || (DeckWork != null && DeckWork.HasPotAboard))
                _requireReleaseBeforeCast = true;

            // A PRESS that cannot cast says why, once (the frames the key stays down say nothing).
            bool pressed = rawHeld && !_rawHeldLastTick;
            _rawHeldLastTick = rawHeld;
            if (pressed && _requireRodInHand && !RodInHand && !_requireReleaseBeforeCast && CastWouldBeLive
                && RodOnBack(out IToolsOnBack back) && back.TakeDown()) _rodComing = true;
            else if (pressed && !_rodComing) SayWhyTheCastIsRefused();
            if (WaitsForTheRod(ref rawHeld)) { Fishing.Tick(dt, false, pointerWorld, pointerValid); return; }

            // Whenever this tick will NOT deliver the raw hold (the gate is closed, or the latch is about
            // to swallow it), a wind-back in progress is ABORTED rather than force-released: the controller
            // reads held=false as "the player let go" and would EVALUATE the half-made gesture into a flung
            // cast. Nothing was in the water yet, so the cozy outcome is simply "you stood back up". Later
            // phases are untouched (CancelCastGesture is a WindBack-only no-op) and keep easing under
            // held=false — the established no-stranded-cast behaviour.
            bool live = FishingLive;
            if (!live || (_requireReleaseBeforeCast && rawHeld)) Fishing.CancelCastGesture();

            // Once armed, require a genuine RELEASE before the key counts as a press again. A still-held key
            // is swallowed (held=false); seeing it up re-arms the cast.
            if (_requireReleaseBeforeCast)
            {
                if (rawHeld) { Fishing.Tick(dt, false, pointerWorld, pointerValid); return; }
                _requireReleaseBeforeCast = false;
            }

            bool held = live && rawHeld;
            Fishing.Tick(dt, held, pointerWorld, pointerValid);
        }

        /// <summary>
        /// The press that could not cast: tell the player what to do, through the notice channel, for
        /// the two reasons that are HERS to fix — she is at the helm with the rod in her hands, or she
        /// is on her feet without it. Called on the rising edge only, so it is one notice per press.
        ///
        /// <para><b>Silent whenever somebody else owns the key</b>, because then the press was not a
        /// cast at all: a modal page or a stopped world, a rope at a cleat
        /// (<see cref="CastActionClaim"/>), a live haul or a pot on the deck (the release latch, armed
        /// by both). And silent at the helm with EMPTY hands — Space is the oar brace there and the
        /// mouse drags the helm's own controls, so a rower would be told about a rod at every stroke.</para>
        ///
        /// <para>No allocation: both lines are constants and <see cref="DevNotice"/> is a struct.</para>
        /// </summary>
        private void SayWhyTheCastIsRefused()
        {
            if (_requireReleaseBeforeCast) return;
            if (InteractionGate.IsBlocked || ShellFlow.WorldInputBlocked || CastActionClaim.IsClaimed) return;

            bool rodInHand = RodInHand || RodOnBack(out _);
            if (_carried)
            {
                if (rodInHand) EventBus.Publish(new DevNotice(NoticeCastOnAnothersDeck));
                return;
            }
            if (_mode == ControlMode.Aboard)
            {
                if (rodInHand) EventBus.Publish(new DevNotice(KeyNames.Pick(NoticeCastAtHelm, PadNoticeCastAtHelm)));
                return;
            }

            if (_mode != ControlMode.OnFoot && _mode != ControlMode.OnDeck) return;
            if (_requireRodInHand && !RodInHand)
                EventBus.Publish(new DevNotice(RodOnBack(out _) ? NoticeCastHandsFull 
                    : KeyNames.Pick(NoticeCastNeedsRod, PadNoticeCastNeedsRod)));
        }
    }
}
