using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using HiddenHarbours.Core;

namespace HiddenHarbours.Fishing
{
    /// <summary>
    /// THE DECK WORK (trap-fishing arc Build 7) — the owner's post-haul minigame. When a haul surfaces a
    /// ready pot it no longer lands the catch instantly: the POT lands on the DECK with the catch still
    /// inside (exactly what the Build-3 deterministic resolver decided — this changes WHEN/HOW it lands,
    /// never WHAT), and the player works her by hand, walking the deck (<see cref="ControlMode.OnDeck"/>):
    ///
    /// <list type="bullet">
    ///   <item><b>PICK</b> — stand over the pot and HOLD the work key: the next animal lifts out and comes
    ///   free at the top of the lift, a big one slower than a small one; let go sooner to snatch it. The
    ///   teeth (P5, cozy): a snatch can get NIPPED — a recoil beat, the animal stays in the pot, try again;
    ///   the cost is only time. The nip risk eases with CARE, the share of the lift he held for (the
    ///   diegetic read, no meter). Nip rolls are deterministic per animal + attempt
    ///   (<see cref="DeckWork"/>). Work that follows on without a pause goes a little quicker each time.</item>
    ///   <item><b>SORT</b> — each picked animal is sorted on the spot by its deterministic size (and
    ///   berried flag): shorts and berried hens arc back over the side, value zero, a toast says why (the
    ///   honest-fishery read); keepers wait on the deck.</item>
    ///   <item><b>BAND</b> — stand over a waiting keeper and HOLD to band its claws; only a banded keeper
    ///   counts — it lands in the hold through the unchanged <see cref="IHold.TryAdd"/> +
    ///   <see cref="FishCaught"/> path (zero economy change), or with the hold full into a container within
    ///   reach (<see cref="DeckStow"/>). With room nowhere he is told, and a second, longer hold lets it go.</item>
    ///   <item><b>RE-BAIT</b> — the emptied pot is baited by hand (HOLD over her), consuming ONE of the
    ///   trap's required bait from <see cref="SaveData.BaitStock"/> — the physical replacement for the
    ///   abstract at-placement consumption. A baited pot is ready to SET (T), as today. With none of her
    ///   bait aboard the same hold puts her away empty, on the deck stack or with his other pots.</item>
    /// </list>
    ///
    /// <para><b>Diegetic, no HUD (owner canon).</b> The pot and the animals ARE the interface; toasts
    /// (Core <see cref="DevNotice"/>) carry OUTCOMES only, plus one teaching line per new verb, first
    /// time. No timing prompts, no meters. Leaving the deck mid-work is a cozy PAUSE — the pot stays
    /// aboard riding the boat; the work resumes when you step back (the live-haul drop rule's spirit,
    /// gentler: nothing is lost).</para>
    ///
    /// <para><b>Saved (ADR 0072).</b> A pot's trap row leaves the save the moment she comes aboard (so a reload
    /// can never re-haul her) and a deck row takes its place (<see cref="DeckPotRows"/>), one per boat: a load
    /// puts her back on that deck with each animal where he had got to. On a region change she AUTO-RESOLVES
    /// cozily: everything still aboard lands as if picked + banded per the already-derived deterministic sort,
    /// one toast, nothing silent (see <see cref="DeckPot.AutoResolve"/>).</para>
    ///
    /// <para><b>Seam discipline (rule 4).</b> Fishing-lane component on the boat GameObject (spawned by
    /// its sibling <see cref="TrapHaulController"/> at pot-aboard). Cross-module strictly via Core: the
    /// deck gate reads <see cref="ControlModeChanged"/>, feedback goes out as <see cref="DevNotice"/> /
    /// <see cref="FishCaught"/>, the boat root and the deck-walking player arrive as plain
    /// <see cref="Transform"/>s. Rule 7: the prop/animal renderers are a pooled, reused set built once
    /// per pot at event time; the per-frame path allocates nothing.</para>
    /// </summary>
    public sealed class PotDeckWorkController : MonoBehaviour, ILoadAboardSource
    {
        // The boat's load ledger (Core seam on the boat root), found at Configure: the pot riding the
        // deck weighs, so it counts in her load while it is aboard.
        private ILoadAboard _loadLedger;

        /// <summary>What the pot on this deck weighs, kg (ILoadAboardSource): its own trap's
        /// <see cref="TrapDef.MassKg"/>, the one authored mass for that trap. 0 with no pot aboard.
        /// Derived from the deck state; never saved.</summary>
        public float LoadAboardKg =>
            _pot != null && _pot.Trap != null ? Mathf.Max(0f, _pot.Trap.MassKg) : 0f;

        /// <summary>The contextual deck verb the current hold is performing.</summary>
        public enum DeckVerb
        {
            /// <summary>No target in reach (or no pot aboard).</summary>
            None = 0,
            /// <summary>Holding over the pot to pick the next animal (resolves on RELEASE — the care read).</summary>
            Grab = 1,
            /// <summary>Holding over a waiting keeper to band its claws (completes at BandSeconds).</summary>
            Band = 2,
            /// <summary>Holding over the emptied pot to bait her (completes at BaitSeconds).</summary>
            Bait = 3,
            /// <summary>Holding over the emptied pot with none of her bait aboard: she is put away empty.</summary>
            PutAway = 4,
        }

        /// <summary>Why T can (or can't) set the pot aboard right now — the sibling
        /// <see cref="DevTrapInput"/> reads this to phrase the cozy refusal.</summary>
        public enum DeckSetState
        {
            /// <summary>No pot aboard — the legacy T flow applies.</summary>
            NoPot = 0,
            /// <summary>Animals still in the pot — pick her out first.</summary>
            StillFull = 1,
            /// <summary>Keepers wait unbanded on the deck.</summary>
            KeepersUnbanded = 2,
            /// <summary>Emptied but not yet baited.</summary>
            Unbaited = 3,
            /// <summary>Baited and squared away — T sets her.</summary>
            Ready = 4,
        }

        [Header("Keys (dev only — replaced by the InputService later, ui-ux)")]
        [Tooltip("HOLD to work the deck: pick from the pot / band a keeper / bait the emptied pot, " +
                 "contextual on the nearest work within reach. The same hold-language as the haul " +
                 "(mouse-hold + gamepad South also hold).")]
        [SerializeField] private Key _workKey = Key.Space;

        // Sorting orders for the greybox props: above the water/rope (rope draws at 50), under any HUD.
        // Draw-order constants, not balance numbers.
        private const int PotSortingOrder = 51;
        private const int AnimalSortingOrder = 52;
        // Pixels-per-unit of the code-built silhouettes and the splash arc's visual height (metres).
        // Greybox-art constants, not balance numbers — the owner's sprites replace the silhouettes.
        private const float SilhouettePixelsPerUnit = 24f;
        // How often a returned animal beats its tail between the rail and the water. A picture constant.
        private const int TailBeatsPerThrow = 3;
        // A pointing shorter than this is no hold at all: the shortest full grab stays above the quick mark.
        private const float ShortestFullGrabOverQuick = 1.5f;

        // ---- wiring (given by TrapHaulController.Configure or tests) ----------------------------
        private PlacedTrapService _service;
        private DeckStow _stow;        // the boat's hold, then any container within his reach
        private Transform _boatRoot;   // the deck anchor the props ride (the haul's rail / physics root)
        private Transform _worker;     // the deck-walking player (reach measures from here); null → boat

        // ---- live state (the pot is saved, his hands are not: see the class doc) ------------------
        private DeckPot _pot;
        private string _boatId = "";    // the boat whose deck she is on
        private bool _onDeck;
        private bool _wasHolding;
        private bool _requireRelease;   // after a band/bait completion or a nip — a fresh action needs a release
        private float _holdSeconds;
        private float _recoilLeft;
        private DeckVerb _holdVerb = DeckVerb.None;
        private DeckPot.Animal _inHand;   // the keeper this hold is banding
        private bool _triedAgain;         // this hold already looked again for room for it
        private int _run;                 // picks and bands since the hands last stood empty
        private float _idleSeconds;

        // One teaching toast per new verb, first time (owner legibility) — session-only flags.
        private bool _taughtPick, _taughtNip, _taughtBand, _taughtBait, _toldBeside;

        // ---- greybox visuals (pooled — built once per pot at event time, reused; rule 7) ---------
        private SpriteRenderer _potRenderer;
        private readonly List<SpriteRenderer> _animalRenderers = new();
        private enum FlightTo { TheWater, TheDeck, HisHands }
        // From and Out are plan offsets from the boat: an animal in the air goes along with her.
        private struct Flight
        {
            public DeckPot.Animal Animal; public FlightTo To; public Vector2 From, Out;
            public float Span, Arc, T; public bool Active;
        }
        private readonly List<Flight> _flights = new();
        private static readonly Dictionary<DeckAnimalShape, Sprite> _silhouetteCache = new();
        private static Sprite _fallbackPotSprite;

        /// <summary>True while a hauled pot sits on the deck being worked. The handline (and a fresh
        /// haul) stand down while this is true — the deck belongs to the work.</summary>
        public bool HasPotAboard => _pot != null;

        /// <summary>The live deck pot (null when none aboard). For the sibling set-flow / tests.</summary>
        public DeckPot Pot => _pot;

        /// <summary>Where the T-set flow stands with the pot aboard (see <see cref="DeckSetState"/>).</summary>
        public DeckSetState SetState
        {
            get
            {
                if (_pot == null) return DeckSetState.NoPot;
                if (_pot.InPotCount > 0) return DeckSetState.StillFull;
                if (_pot.OnDeckCount > 0) return DeckSetState.KeepersUnbanded;
                return _pot.Baited ? DeckSetState.Ready : DeckSetState.Unbaited;
            }
        }

        /// <summary>True while the deck-work key is live — ON DECK and not under a modal dialogue.
        /// Public + input-free so the gate itself is EditMode-testable.</summary>
        public bool GearKeysLive => _onDeck && !_carried && !InteractionGate.IsBlocked;

        /// <summary>The current hold's verb (None when idle) — for tests/tooling.</summary>
        public DeckVerb CurrentVerb => _holdVerb;

        // ---- toast text (OUTCOMES only + one teaching line per verb — the owner's no-HUD rule) ----
        private const string NoticePotAboard = "Pot's aboard — stand over her and HOLD to pick";
        private const string NoticeNipTeach = "Nipped! A fuller hold is a safer grab";
        private const string NoticeNip = "Nipped — she's still in the pot";
        private const string NoticeKeeperTeach = "A keeper — HOLD over it to band the claws";
        private const string NoticeOutOfSeason = "Out of season here — back she goes";
        private const string NoticeBaitTeach = "Pot's empty — HOLD over her to bait";
        private const string NoticePotBaited = "Pot baited — T sets her";
        private const string PadNoticePotBaited = "Pot baited — d-pad up sets her";

        // ---- the deck BEAT (presentation only — published on change, never per frame) ---------------

        // The last beat published, so a snapshot only goes out when something actually changed (rule 7).
        // Seeded to a stage that is not None so the FIRST idle publish is not swallowed.
        private DeckLoopState _lastBeat = new DeckLoopState((SternDeckStage)(-1), 0f, 0, false);

        /// <summary>
        /// <b>Which beat of the owner's gear cycle this deck is on</b>, derived from the state that already
        /// exists — this adds no state machine of its own and decides nothing.
        ///
        /// <list type="bullet">
        ///   <item>Animals still in her → <see cref="SternDeckStage.Emptying"/>, worked = picked/total.</item>
        ///   <item>Keepers waiting on the deck → still <see cref="SternDeckStage.Emptying"/>: banding is the
        ///   same bench task the rig authors one clip for.</item>
        ///   <item>Picked empty and unbaited → <see cref="SternDeckStage.Baiting"/>.</item>
        ///   <item>Baited and squared away → <see cref="SternDeckStage.Stacking"/>: she is off the hands
        ///   and waiting to go over the side, which is what a stacked pot IS.</item>
        /// </list>
        ///
        /// <para>A squared-away pot counts as ONE on the stack and is no longer "in play" — the two are
        /// exclusive, so the deck never draws her twice.</para>
        /// </summary>
        public DeckLoopState CurrentBeat()
        {
            if (_pot == null) return DeckLoopState.Idle;

            var look = new DeckPotLook(_pot.Trap != null ? _pot.Trap.TrapSprite : null,
                                       _pot.Trap != null ? _pot.Trap.StackStepMeters : 0f,
                                       _pot.Trap != null ? _pot.Trap.StackSlew : null,
                                       _pot.Trap != null ? _pot.Trap.StackSlewMeters : -1f);

            int total = _pot.Animals != null ? _pot.Animals.Count : 0;
            int left = _pot.InPotCount + _pot.OnDeckCount;

            if (left > 0)
                return new DeckLoopState(SternDeckStage.Emptying,
                                         SternDeckLoop.Worked01(total - left, total), 0, true, look);

            if (_pot.NeedsBait)
                return new DeckLoopState(SternDeckStage.Baiting, 0f, 0, true, look);

            // Squared away: on the stack, out of the hands, waiting for the toss.
            return new DeckLoopState(SternDeckStage.Stacking, 1f, 1, false, look);
        }

        /// <summary>Publish the beat, but only when it has actually CHANGED — a deck snapshot is a
        /// picture, and a picture that has not changed is not news (rule 7). Public so a test can drive
        /// the publish path without a play-mode loop.</summary>
        public void PublishBeat()
        {
            DeckLoopState beat = CurrentBeat();
            if (beat.Stage == _lastBeat.Stage
                && Mathf.Approximately(beat.Worked01, _lastBeat.Worked01)
                && beat.StackedPots == _lastBeat.StackedPots
                && beat.PotInPlay == _lastBeat.PotInPlay) return;
            _lastBeat = beat;
            EventBus.Publish(new DeckLoopStateChanged(beat));
        }

        /// <summary>Publish an explicit stage the derived beat cannot express, because it is a MOMENT
        /// rather than a state: the pot landing on the deck, and the pot going back over the rail. Both
        /// are one-shots the deck plays and neither is readable from the pot afterwards — she is aboard
        /// either way, and by the time she is set she is gone.</summary>
        private void PublishMoment(SternDeckStage stage)
        {
            DeckLoopState beat = CurrentBeat();
            _lastBeat = new DeckLoopState(stage, beat.Worked01, beat.StackedPots, beat.PotInPlay, beat.Pot);
            EventBus.Publish(new DeckLoopStateChanged(_lastBeat));
        }

        private Vector2 BoatPos => _boatRoot != null ? (Vector2)_boatRoot.position : (Vector2)transform.position;
        private Vector2 WorkerPos => _worker != null ? (Vector2)_worker.position : BoatPos;
        private Vector2 PotWorldPos => BoatPos + (_pot != null ? _pot.Def.PotDeckOffset : Vector2.zero);

        /// <summary>Where a deck prop at a plan point is DRAWN: up or down the screen with her picture, as her
        /// hull and the hand working beside it are. Reach is measured in the plan and never reads this.</summary>
        private Vector2 Drawn(Vector2 plan)
        {
            if (_ride as Object == null && _boatRoot != null) _ride = _boatRoot.GetComponent<IHullTideRide>();
            return _ride as Object != null ? plan + Vector2.up * _ride.ScreenRiseNow() : plan;
        }
        private IHullTideRide _ride;

        private void OnEnable()
        {
            // Deck work is a DECK action — the same Core-mediated gate every gear verb uses. Fresh
            // components start un-decked; every transition republishes the mode.
            _onDeck = false;
            _carried = false;
            EventBus.Subscribe<ControlModeChanged>(OnControlModeChanged);
            EventBus.Subscribe<CarriedAboardChanged>(OnCarriedAboardChanged);
            EventBus.Subscribe<GameLoaded>(OnGameLoaded);
            EventBus.Subscribe<SaveSnapshotting>(OnSaveSnapshotting);
            // A region hop squares her away cozily.
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ControlModeChanged>(OnControlModeChanged);
            EventBus.Unsubscribe<CarriedAboardChanged>(OnCarriedAboardChanged);
            EventBus.Unsubscribe<GameLoaded>(OnGameLoaded);
            EventBus.Unsubscribe<SaveSnapshotting>(OnSaveSnapshotting);
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        /// <summary>Public so tests can drive the deck gate through the same path the bus uses. Leaving
        /// the deck mid-work is a cozy PAUSE (the hold resets, the pot stays) — never a penalty.</summary>
        public void OnControlModeChanged(ControlModeChanged e)
        {
            _onDeck = e.Mode == ControlMode.OnDeck;
            if (!_onDeck) CancelHold();
        }

        // On somebody else's deck (CarriedAboardChanged: a passage, a hand on a skipper's boat). The mode
        // reads OnDeck there too, but a pot aboard THIS boat is not under his hands: the work stays paused.
        private bool _carried;

        /// <summary>Public so tests can drive the carried gate through the same path the bus uses.</summary>
        public void OnCarriedAboardChanged(CarriedAboardChanged e)
        {
            _carried = e.Carried;
            if (_carried) CancelHold();
        }

        /// <summary>Seed the deck gate for a controller spawned MID-MODE: the spawner (the haul
        /// controller) heard the last <see cref="ControlModeChanged"/>; a just-added component did not —
        /// without this a pot brought aboard would sit dead until the next mode transition.</summary>
        public void SeedDeckGate(bool onDeck) => _onDeck = onDeck;

        private void OnGameLoaded(GameLoaded _) => RestoreFromSave(GameServices.Save?.Current);

        private void OnSaveSnapshotting(SaveSnapshotting _) => KeepInSave();

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => AutoResolvePot();

        // ---- the save, and his other boats ----------------------------------------------------------

        private bool IsOfThisGame => _potSave != null && ReferenceEquals(_potSave, GameServices.Save?.Current);

        /// <summary>Her row, as she stands now. Done before every save; public so a test can ask for it.</summary>
        public void KeepInSave()
        {
            if (_pot != null && IsOfThisGame) DeckPotRows.Write(_potSave, _pot.ToRow(_boatId));
        }

        /// <summary>After a load: the pot of the game before is that game's and leaves nothing in this one, and the pot
        /// this save has on the deck of the boat he sailed last is put back.</summary>
        public void RestoreFromSave(SaveData save)
        {
            if (_pot != null && IsOfThisGame) return;
            LeaveTheDeck();
            PutOnDeck(save, save?.ActiveHullId);
        }

        /// <summary>This hull is <paramref name="boatId"/> now, and the boat she was lies where he left her: each keeps
        /// the pot on her own deck.</summary>
        public void ChangeBoats(string boatId)
        {
            if (_pot != null && _boatId == boatId) return;
            KeepInSave();
            LeaveTheDeck();
            PutOnDeck(GameServices.Save?.Current, boatId);
        }

        /// <summary>He was given <paramref name="boatId"/> with all that is on his deck. If a pot stood on hers already,
        /// the one he brings is squared away first: one deck, one pot.</summary>
        public void ComeWith(string boatId)
        {
            SaveData save = GameServices.Save?.Current;
            if (_pot != null && _boatId != boatId && IsOfThisGame)
            {
                if (DeckPotRows.Find(save, boatId) != null) AutoResolvePot();
                else
                {
                    DeckPotRows.Remove(save, _boatId);
                    _boatId = boatId ?? "";
                    KeepInSave();
                }
            }
            if (_pot == null) PutOnDeck(save, boatId);
        }

        private void PutOnDeck(SaveData save, string boatId)
        {
            DeckPotDto row = DeckPotRows.Find(save, boatId);
            if (_pot != null || row == null) return;
            TrapDef trap = _service != null ? _service.TrapById(row.TrapDefId) : null;
            if (trap == null || trap.DeckWork == null)
            {
                Debug.LogWarning($"[DeckWork] The pot on {boatId}'s deck is of a kind this game does not have: '{row.TrapDefId}'. Left in the save.");
                return;
            }
            _pot = DeckPot.FromRow(row, trap, _service.ResolveBait(row.BaitId), save.WorldSeed);
            _potSave = save;
            _boatId = boatId;
            EnsureLoadLedger();
            StandReady();
            BuildPotVisuals();
            PublishBeat();
        }

        // She is off this hull and nobody threw her: the save keeps her row, or it is another game's.
        private void LeaveTheDeck()
        {
            if (_pot == null) return;
            _pot = null;
            _potSave = null;
            _boatId = "";
            StandReady();
            HideVisuals();
            PublishBeat();
        }

        private void StandReady()
        {
            _holdSeconds = 0f;
            _recoilLeft = 0f;
            _holdVerb = DeckVerb.None;
            _requireRelease = true;   // the haul's hold is likely still down — a fresh verb needs a release
            _run = 0;
            _idleSeconds = 0f;
            _toldBeside = false;
        }

        /// <summary>Wire the controller in one call (the sibling haul controller / tests). The boat root
        /// is the deck the props ride; the worker is the deck-walking player reach measures from (null →
        /// the boat root — any unwired rig keeps working, just centre-measured).</summary>
        public void Configure(PlacedTrapService service, IHold hold, Transform boatRoot, Transform worker)
        {
            _service = service;
            _stow = new DeckStow(hold, () => WorkerPos, () => _pot != null ? _pot.Def.WorkReachMeters : 0f);
            _boatRoot = boatRoot;
            _ride = null;
            _worker = worker;

            // Pots-are-owned: the pot riding the deck is one of the player's OWNED pots, so it must
            // count against the fresh-set stock gate (available = owned − deployed − ABOARD). Register
            // this controller as the service's aboard source (same-module wiring; the method reference
            // allocates once here, never per query).
            _countAboard ??= CountAboardOf;
            if (_service != null) _service.SetAboardPotCounter(_countAboard);
            PlayerPotStacks.AddAboardCounter(_countAboard);   // the stacks' tally sums every deck being worked

            // The pot aboard is part of the boat's load (Core ILoadAboard on the boat root; Boats owns it).
            // A re-configure onto another boat moves the contribution with it.
            if (_loadLedger != null) _loadLedger.RemoveSource(this);
            _loadLedger = null;
            EnsureLoadLedger();
        }

        /// <summary>
        /// Register with the boat root's load ledger if not yet registered. Called at Configure AND when a
        /// pot comes aboard: the boat mounts its ledger in its own Awake, and a Configure that runs before
        /// that (a rig composed in one frame) finds nothing — the haul, which is the only moment the pot
        /// starts to weigh, looks again. Event time only; never per frame.
        /// </summary>
        private void EnsureLoadLedger()
        {
            if (_loadLedger != null || _boatRoot == null) return;
            _loadLedger = _boatRoot.GetComponent<ILoadAboard>();
            if (_loadLedger != null) _loadLedger.AddSource(this);
        }

        private void OnDestroy()
        {
            if (_loadLedger != null) _loadLedger.RemoveSource(this);
            _loadLedger = null;
            if (_countAboard != null) PlayerPotStacks.RemoveAboardCounter(_countAboard);
        }

        private System.Func<string, int> _countAboard;
        private SaveData _potSave;

        /// <summary>How many pots of <paramref name="trapDefId"/> are on his decks right now: 1 while the hauled
        /// pot of that kind rides this one (one deck pot at a time by construction — <see cref="BringAboard"/>
        /// refuses a second), and those on the decks of his boats that lie elsewhere.</summary>
        public int CountAboardOf(string trapDefId)
            => (_pot != null && _pot.Trap != null && _pot.Trap.Id == trapDefId ? 1 : 0)
               + DeckPotRows.CountOf(GameServices.Save?.Current, trapDefId, _pot != null ? _boatId : "");

        // ---- pot aboard --------------------------------------------------------------------------

        /// <summary>
        /// Land the hauled pot ON THE DECK with its already-resolved catch inside (called by the sibling
        /// <see cref="TrapHaulController"/> at surface, BEFORE the trap object is removed). Derives the
        /// deterministic per-animal facts once, shows the greybox props, teaches the pick verb the first
        /// time. Returns false (and lands nothing) if a pot is already aboard or the facts are unusable —
        /// the caller falls back to the legacy instant-land.
        /// </summary>
        public bool BringAboard(PlacedTrap trap, IReadOnlyList<CatchItem> catchItems)
        {
            if (_pot != null || trap == null || trap.Trap == null || trap.Trap.DeckWork == null) return false;
            if (catchItems == null) return false;

            // The season is read at the haul (today's date where the pot was SET) — recomputed, never saved.
            SeasonDate haulDate = SeasonDate.From(GameServices.Clock, GameServices.DaysPerSeason);
            _pot = new DeckPot(trap.Trap, trap.Trap.DeckWork, trap.InstanceId,
                               trap.PlacementGameTimeSeconds, trap.WorldSeed, catchItems,
                               trap.RegionId, haulDate);
            _potSave = GameServices.Save?.Current;   // the save this pot belongs to (a load never takes it into another)
            _boatId = _potSave?.ActiveHullId ?? "";   // he stands on her deck: she is the boat he sails
            KeepInSave();
            EnsureLoadLedger();   // the pot now weighs: make sure the boat is counting it
            StandReady();
            ReleaseUnlicensed(_pot);
            BuildPotVisuals();

            if (_pot.Animals.Count == 0) { EventBus.Publish(new DevNotice(FishingStrings.PotCameUpEmpty)); MaybeTeachBait(); }
            else if (!_taughtPick) { EventBus.Publish(new DevNotice(NoticePotAboard)); _taughtPick = true; }
            Debug.Log($"[DeckWork] Pot aboard with {catchItems.Count} in her — pick, sort, band, bait.");
            // She's ON THE DECK — the moment the deck plays its one-shot for (canon M2-33's "trap aboard
            // on the stern deck"). Presentation only; the catch inside her is untouched.
            PublishMoment(SternDeckStage.Aboard);
            return true;
        }

        /// <summary>
        /// The animals he holds no licence for went back at the haul (the deck pot is built with them
        /// already Returned, see <see cref="DeckPot.Animal.Unlicensed"/>): publish the unrecorded release
        /// for each, and say ONE line for the haul naming the first species let go (owner ruling
        /// 2026-11-23). Event-time, no allocation.
        /// </summary>
        private static void ReleaseUnlicensed(DeckPot pot)
        {
            if (pot == null) return;
            DeckPot.Animal first = null;
            var animals = pot.Animals;
            for (int i = 0; i < animals.Count; i++)
            {
                DeckPot.Animal a = animals[i];
                if (!a.Unlicensed) continue;
                UnlicensedCatch.Release(in a.Item);
                first ??= a;
            }
            if (first != null) UnlicensedCatch.Say(first.Item.DisplayName, first.Item.SpeciesId);
        }

        /// <summary>Drop the deck pot after a successful SET (the sibling dev input placed it back in the
        /// water) — visuals away, state cleared. Idempotent.</summary>
        public void ClearPot()
        {
            bool had = _pot != null;
            if (had && IsOfThisGame) DeckPotRows.Remove(_potSave, _boatId);
            _pot = null;
            _holdVerb = DeckVerb.None;
            _holdSeconds = 0f;
            HideVisuals();
            // Over the rail she goes — the last beat of the cycle. Published as a MOMENT because by the
            // time this runs there is no pot left to read it off, and then the deck falls idle on the
            // next real change. A deck that was already empty has nothing to toss.
            if (had) PublishMoment(SternDeckStage.Setting);
        }

        /// <summary>
        /// The cozy auto-resolve (a region change): everything
        /// still aboard lands as if picked + banded per the already-derived deterministic sort. Keepers go
        /// through the unchanged <see cref="FishCaught"/> land path; ONE summary toast, nothing silent.
        /// Safe to call any time (no-op without a pot). Public so tests and teardown paths can drive it.
        /// </summary>
        public void AutoResolvePot()
        {
            if (_pot == null) return;
            var landed = new List<CatchItem>(_pot.Animals.Count);   // event-time alloc, never per frame
            var released = new List<CatchItem>();                     // event-time alloc, never per frame
            _pot.AutoResolve(_stow, landed, released, out int kept, out int returned, out int noRoom);
            for (int i = 0; i < landed.Count; i++)
                EventBus.Publish(new FishCaught(landed[i]));
            for (int i = 0; i < released.Count; i++)
                EventBus.Publish(new CatchReleased(released[i]));   // documented, then back, as the hand grab

            string summary = noRoom > 0
                ? $"Squared away the pot — {kept} stowed, {returned} went back, {noRoom} let go for want of room"
                : $"Squared away the pot — {kept} stowed, {returned} went back";
            EventBus.Publish(new DevNotice(summary));
            Debug.Log($"[DeckWork] Auto-resolved the deck pot: {kept} kept, {returned} returned, {noRoom} no room.");
            PutPotAway();
        }

        /// <summary>
        /// The pot aboard is brought back for good: she stops weighing (<see cref="ClearPot"/>) and goes onto the
        /// deck stack of the boat he skippers when it has room, else she is his again in the locker's remainder.
        /// One pot, one place, never weighed twice (<see cref="PlayerPotStacks"/>). A bait already in her goes back
        /// to the locker. Only into the save she came aboard under: a load in between leaves it all out of the new
        /// save. True when she went onto the stack.
        /// </summary>
        private bool PutPotAway()
        {
            SaveData save = GameServices.Save?.Current;
            bool hers = save != null && ReferenceEquals(save, _potSave);
            string trapId = _pot.Trap != null ? _pot.Trap.Id : "";
            if (hers && _pot.Baited && _pot.Trap != null && _service != null) _service.PutBaitBack(_pot.Trap.RequiredBaitId);
            ClearPot();
            bool stacked = hers && PlayerPotStacks.Def != null && !string.IsNullOrEmpty(trapId)
                           && PlayerPotStacks.ReturnFromWork(save, trapId, PlayerPotStacks.ActiveDeck(save));
            // The cozy square-away is not a toss: ClearPot published the moment, and this follows it with
            // the honest idle so the deck does not sit showing a throw that nobody made.
            PublishBeat();
            return stacked;
        }

        // ---- the live work -------------------------------------------------------------------------

        private void Update()
        {
            if (_pot == null) return;
            bool holding = GearKeysLive && ReadHeld();
            TickWork(Time.deltaTime, holding);
        }

        /// <summary>The work hold, dev-keyed (the same three holds the haul reads: key + mouse + pad).</summary>
        private bool ReadHeld()
        {
            var kb = Keyboard.current;
            return (kb != null && kb[_workKey].isPressed)
                   || (Mouse.current != null && Mouse.current.leftButton.isPressed)
                   || PadInput.Held(PadAct.Work);
        }

        /// <summary>
        /// Advance the deck work by <paramref name="dt"/> seconds with the work key
        /// <paramref name="holding"/> (or not). Pure of real input so tests drive it directly:
        /// <list type="bullet">
        ///   <item>A GRAB comes free by itself at the full lift, or on an earlier RELEASE — the share of the lift
        ///   held is the care read (nip risk eases as it matures). Releases shorter than the quick-grab
        ///   threshold do nothing.</item>
        ///   <item>Every other hold completes at its own time. A finished hold wants a genuine release before
        ///   the next action (no accidental chained verbs off one long hold).</item>
        ///   <item>The time each takes is the ruleset's, by the animal's weight and by how long he has worked
        ///   without a pause (<see cref="NeededSeconds"/>).</item>
        ///   <item>A nip locks the hands out for the recoil beat and also requires a release.</item>
        ///   <item>Walking out of reach mid-hold cancels the hold cozily (nothing lost).</item>
        /// </list>
        /// </summary>
        public void TickWork(float dt, bool holding)
        {
            if (_pot == null) return;
            float step = Mathf.Max(0f, dt);
            if (!holding && (_idleSeconds += step) > _pot.Def.RhythmWindowSeconds) _run = 0;

            if (_recoilLeft > 0f)
            {
                _recoilLeft -= step;
                _wasHolding = false;   // time held during the recoil does not count…
                _holdSeconds = 0f;
                if (!holding) _requireRelease = false;   // …but a key pressed again in it takes hold as it ends
                return;
            }

            if (_requireRelease)
            {
                if (holding) { _wasHolding = true; return; }   // swallow the carried-over hold
                _requireRelease = false;
                _wasHolding = false;
                return;
            }

            if (holding)
            {
                if (!_wasHolding)
                {
                    // A fresh hold locks onto the nearest work within reach NOW (walk-to, diegetic).
                    _holdVerb = ResolveVerb(out _inHand);
                    _holdSeconds = 0f;
                    _triedAgain = false;
                }

                if (_holdVerb != DeckVerb.None)
                {
                    // Walking off the work mid-hold lets go cozily (nothing lost, try again).
                    if (!TargetInReach(_holdVerb)) { CancelHold(); _wasHolding = true; return; }

                    _holdSeconds += step;
                    if (_holdSeconds >= NeededSeconds() && FinishHold())
                    {
                        _requireRelease = true;
                        _holdVerb = DeckVerb.None;
                        _inHand = null;
                    }
                }
                _wasHolding = true;
                return;
            }

            // Released before the full lift: a snatch — the hold length is the care read.
            if (_wasHolding && _holdVerb == DeckVerb.Grab && _pot.Def != null
                && _holdSeconds >= _pot.Def.QuickGrabSeconds)
            {
                ResolveGrab(_holdSeconds);
            }
            _holdVerb = DeckVerb.None;
            _holdSeconds = 0f;
            _wasHolding = false;
        }

        /// <summary>Reset the live hold without touching the pot (cozy pause — off deck, out of reach).</summary>
        private void CancelHold()
        {
            _holdVerb = DeckVerb.None;
            _holdSeconds = 0f;
            _inHand = null;
        }

        /// <summary>How long the live hold must last: the ruleset's time for the job, by the weight of the animal
        /// in hand and the pace he has worked up. 0 with no hold.</summary>
        public float NeededSeconds()
        {
            if (_pot == null || _pot.Def == null) return 0f;
            DeckWorkDef def = _pot.Def;
            float pace = DeckWork.Pace01(_run, def.RhythmStep01, def.RhythmFloor01);
            switch (_holdVerb)
            {
                case DeckVerb.Grab:
                    DeckPot.Animal next = _pot.NextInPot();
                    return Mathf.Max(def.QuickGrabSeconds * ShortestFullGrabOverQuick,
                                     def.FullGrabSeconds * (next != null ? next.Handling : 1f) * pace);
                case DeckVerb.Band: return def.BandSeconds * (_inHand != null ? _inHand.Handling : 1f) * pace;
                case DeckVerb.Bait: return def.BaitSeconds;
                case DeckVerb.PutAway: return def.StowPotSeconds;
                default: return 0f;
            }
        }

        /// <summary>The live hold has lasted: do its job. False while it must go on (a keeper with no room for it
        /// is let go only at the end of a longer hold).</summary>
        private bool FinishHold()
        {
            switch (_holdVerb)
            {
                case DeckVerb.Grab: ResolveGrab(_holdSeconds); return true;
                case DeckVerb.Bait: ResolveBait(); return true;
                case DeckVerb.PutAway: ResolvePutAway(); return true;
                case DeckVerb.Band:
                    if (_inHand == null) return true;
                    if (!_inHand.RefusedRoom) { ResolveBand(); return true; }
                    // Told once that there is no room for it: look again first (a crate may stand there now), then
                    // hold on to let it go.
                    if (!_triedAgain)
                    {
                        _triedAgain = true;
                        if (ResolveBand()) return true;
                    }
                    if (_holdSeconds < _pot.Def.LetGoSeconds) return false;
                    LetGo(_inHand);
                    return true;
                default: return true;
            }
        }

        /// <summary>A pick or a band is done: the next one that follows without a pause goes quicker.</summary>
        private void KeepTheRhythm()
        {
            _run++;
            _idleSeconds = 0f;
        }

        /// <summary>The contextual verb for a hold starting NOW: the nearest actionable work within the
        /// Def's reach — a waiting keeper (band) or the pot (grab while she holds animals; bait once she's
        /// empty and unbanded keepers are stowed, or put her away when none of her bait is aboard). Nearest
        /// wins so standing over a keeper bands it even with the pot alongside. Beside the emptied pot every
        /// waiting keeper is in reach, wherever the deck let him stand.</summary>
        public DeckVerb ResolveVerb() => ResolveVerb(out _);

        private DeckVerb ResolveVerb(out DeckPot.Animal keeper)
        {
            keeper = null;
            if (_pot == null || _pot.Def == null) return DeckVerb.None;
            Vector2 worker = WorkerPos;
            float reach = _pot.Def.WorkReachMeters;
            float reachSqr = reach * reach;

            DeckVerb best = DeckVerb.None;
            float bestSqr = reachSqr;

            // The pot's verb (grab, or bait once she's squared away).
            float potSqr = (PotWorldPos - worker).sqrMagnitude;
            if (potSqr <= bestSqr)
            {
                if (_pot.InPotCount > 0) { best = DeckVerb.Grab; bestSqr = potSqr; }
                else if (_pot.OnDeckCount > 0) { best = DeckVerb.Band; keeper = _pot.NextOnDeck(); }
                else if (_pot.NeedsBait)
                    return _service == null || _service.HasBaitFor(_pot.Trap) ? DeckVerb.Bait : DeckVerb.PutAway;
            }

            // The nearest waiting keeper (band).
            var animals = _pot.Animals;
            for (int i = 0; i < animals.Count; i++)
            {
                if (animals[i].Fate != DeckAnimalFate.OnDeck) continue;
                float sqr = (KeeperWorldPos(animals[i]) - worker).sqrMagnitude;
                if (sqr <= bestSqr) { best = DeckVerb.Band; bestSqr = sqr; keeper = animals[i]; }
            }
            return best;
        }

        /// <summary>Is the live hold's target still within working reach?</summary>
        private bool TargetInReach(DeckVerb verb)
        {
            if (_pot == null || _pot.Def == null) return false;
            float reachSqr = _pot.Def.WorkReachMeters * _pot.Def.WorkReachMeters;
            Vector2 worker = WorkerPos;

            if ((PotWorldPos - worker).sqrMagnitude <= reachSqr) return true;
            return verb == DeckVerb.Band && _inHand != null
                   && (KeeperWorldPos(_inHand) - worker).sqrMagnitude <= reachSqr;
        }

        /// <summary>Where a waiting keeper lies: in its place in the row along her deck, beside the pot
        /// (<see cref="DeckWork.KeeperPlace"/>). A place is taken up again when the keeper in it is banded, so the
        /// row stays short.</summary>
        private Vector2 KeeperWorldPos(DeckPot.Animal a)
        {
            DeckWorkDef def = _pot.Def;
            Vector2 axis = _boatRoot != null ? (Vector2)_boatRoot.up : Vector2.up;
            return PotWorldPos + DeckWork.KeeperPlace(a.DeckSlot, axis, def.PotDeckOffset, def.KeeperRowOffset,
                def.KeeperSpacingMeters, def.KeeperLengthMeters, def.WorkReachMeters);
        }

        // ---- verb resolutions -----------------------------------------------------------------------

        private void ResolveGrab(float heldSeconds)
        {
            GrabOutcome outcome = _pot.TryGrabNext(heldSeconds, NeededSeconds(), out DeckPot.Animal animal);
            if (outcome == GrabOutcome.Nipped) _run = 0;
            else KeepTheRhythm();
            switch (outcome)
            {
                case GrabOutcome.Nipped:
                    _recoilLeft = _pot.Def.NipRecoilSeconds;
                    _requireRelease = true;
                    if (!_taughtNip) { EventBus.Publish(new DevNotice(NoticeNipTeach)); _taughtNip = true; }
                    else EventBus.Publish(new DevNotice(NoticeNip));
                    break;

                case GrabOutcome.Keeper:
                    Fly(animal, FlightTo.TheDeck, _pot.Def.PotDeckOffset, _pot.Def.SetDownSeconds, _pot.Def.GrabLiftMeters);
                    if (!_taughtBand) { EventBus.Publish(new DevNotice(NoticeKeeperTeach)); _taughtBand = true; }
                    else EventBus.Publish(new DevNotice($"Keeper ({animal.ShownMm} mm)"));
                    break;

                case GrabOutcome.ReturnedShort:
                    ThrowBack(animal, _pot.Def.PotDeckOffset);
                    EventBus.Publish(new DevNotice($"Short ({animal.ShownMm} mm) — back over the side"));
                    break;

                case GrabOutcome.ReturnedBerried:
                    ThrowBack(animal, _pot.Def.PotDeckOffset);
                    EventBus.Publish(new DevNotice("Berried hen — back she goes"));
                    break;

                case GrabOutcome.ReturnedOutOfSeason:
                    ThrowBack(animal, _pot.Def.PotDeckOffset);
                    EventBus.Publish(new DevNotice(NoticeOutOfSeason));
                    break;

                case GrabOutcome.ReturnedProtected:
                    // Documented, then released (owner ruling 2026-11-15): the record hears the whole item.
                    ThrowBack(animal, _pot.Def.PotDeckOffset);
                    EventBus.Publish(new CatchReleased(animal.Item));
                    EventBus.Publish(new DevNotice(FishingStrings.ProtectedReleased(animal.Item.DisplayName, animal.Item.WeightKg)));
                    break;
            }
            RefreshPotSprite();
            MaybeTeachBait();
            PublishBeat();   // one animal fewer in her — the bench's hands move with the QUANTITY worked
        }

        /// <summary>Band the keeper in his hands and stow it. False when there was room for it nowhere.</summary>
        private bool ResolveBand()
        {
            DeckPot.Animal keeper = _inHand;
            Vector2 from = KeeperWorldPos(keeper) - BoatPos;
            bool told = keeper.RefusedRoom;
            BandOutcome outcome = _pot.TryBand(keeper, _stow);
            if (outcome == BandOutcome.Banded)
            {
                KeepTheRhythm();
                Fly(keeper, FlightTo.HisHands, from, _pot.Def.StowSeconds, _pot.Def.GrabLiftMeters);
                EventBus.Publish(new FishCaught(keeper.Item));   // the unchanged land path — sellable
                if (_stow.WentBeside && !_toldBeside)
                {
                    _toldBeside = true;
                    EventBus.Publish(new DevNotice(FishingStrings.IntoTheContainer));
                }
                MaybeTeachBait();
            }
            else if (outcome == BandOutcome.NoRoom && !told)
            {
                EventBus.Publish(new DevNotice(FishingStrings.NoRoomForKeeper));
            }
            PublishBeat();
            return outcome != BandOutcome.NoRoom;
        }

        /// <summary>Room for it nowhere, and he held on: the keeper goes over the side.</summary>
        private void LetGo(DeckPot.Animal keeper)
        {
            Vector2 from = KeeperWorldPos(keeper) - BoatPos;
            if (!_pot.LetGo(keeper)) return;
            ThrowBack(keeper, from);
            EventBus.Publish(new DevNotice(FishingStrings.KeeperLetGo));
            MaybeTeachBait();
            PublishBeat();
        }

        private void ResolveBait()
        {
            if (_pot == null || _pot.Trap == null || _service == null) return;
            string baitId = _pot.Trap.RequiredBaitId;
            if (string.IsNullOrEmpty(baitId) || _service.TryConsumeBaitFromStock(baitId))
            {
                _pot.MarkBaited(_service.ResolveBait(baitId));
                RefreshPotSprite();
                EventBus.Publish(new DevNotice(KeyNames.Pick(NoticePotBaited, PadNoticePotBaited)));
            }
            else
            {
                EventBus.Publish(new DevNotice(FishingStrings.NoBaitForDeckPot(_service.BaitWord(_pot.Trap))));
            }
            PublishBeat();   // baited → squared away → on the stack, waiting for the toss
        }

        /// <summary>None of her bait aboard: the empty pot goes back where his pots are kept.</summary>
        private void ResolvePutAway()
            => EventBus.Publish(new DevNotice(FishingStrings.PotPutAway(PutPotAway())));

        /// <summary>She is empty: what he does with her next, once in a session; and every time when her bait is
        /// missing, because then it is not the usual thing.</summary>
        private void MaybeTeachBait()
        {
            if (_pot == null || !_pot.NeedsBait) return;
            if (_service != null && !_service.HasBaitFor(_pot.Trap))
                EventBus.Publish(new DevNotice(FishingStrings.NoBaitForDeckPot(_service.BaitWord(_pot.Trap))));
            else if (!_taughtBait)
            {
                EventBus.Publish(new DevNotice(NoticeBaitTeach));
                _taughtBait = true;
            }
        }

        // ---- greybox visuals (pooled; presentation only — never seeds or writes sim state) -----------

        private void BuildPotVisuals()
        {
            if (_potRenderer == null)
            {
                var go = new GameObject("DeckPot");
                go.transform.SetParent(transform, false);
                _potRenderer = go.AddComponent<SpriteRenderer>();
                _potRenderer.sortingOrder = PotSortingOrder;
            }
            RefreshPotSprite();
            _potRenderer.enabled = true;

            // One pooled renderer per animal (grown to the largest pot seen this session, then reused).
            int need = _pot.Animals.Count;
            while (_animalRenderers.Count < need)
            {
                var go = new GameObject("DeckAnimal_" + _animalRenderers.Count);
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = AnimalSortingOrder;
                sr.enabled = false;
                _animalRenderers.Add(sr);
            }
            for (int i = 0; i < _animalRenderers.Count; i++)
            {
                if (_animalRenderers[i] == null) continue;
                _animalRenderers[i].enabled = false;
                if (i < need)
                    _animalRenderers[i].sprite = StillSprite(_pot.Animals[i]);
            }
            _flights.Clear();
        }

        /// <summary>The pot reads WET while she still holds animals, DRY once picked empty — the readable
        /// state signal. Ruleset-wide override first (DeckWorkDef.PotSpriteWet/Dry), then the trap's own
        /// painted wet/dry pair (TrapDef.TrapSpriteWet / TrapSprite — wood vs wire read apart), then the
        /// wet look for an unauthored dry, then the code-built greybox box.</summary>
        private void RefreshPotSprite()
        {
            if (_potRenderer == null || _pot == null) return;
            bool wet = _pot.InPotCount > 0;
            TrapDef trap = _pot.Trap;
            Sprite s;
            if (wet)
            {
                s = _pot.Def.PotSpriteWet;
                if (s == null && trap != null) s = trap.TrapSpriteWet;
                if (s == null && trap != null) s = trap.TrapSprite;
            }
            else
            {
                s = _pot.Def.PotSpriteDry;
                if (s == null && trap != null) s = trap.TrapSprite;
                if (s == null) s = _pot.Def.PotSpriteWet;                   // dry unauthored → stay wet-look
                if (s == null && trap != null) s = trap.TrapSpriteWet;
            }
            if (s == null) s = FallbackPotSprite();
            _potRenderer.sprite = s;
        }

        /// <summary>Back over the side: the big one low and slow, the small one a quick flick, into the water on
        /// the side the pot stands nearer. Visual only; the sort is already decided.</summary>
        private void ThrowBack(DeckPot.Animal a, Vector2 from)
        {
            DeckWorkDef def = _pot.Def;
            Vector2 axis = _boatRoot != null ? (Vector2)_boatRoot.up : Vector2.up;
            var cross = new Vector2(axis.y, -axis.x);
            float side = Vector2.Dot(def.PotDeckOffset, cross) < -0.01f ? -1f : 1f;
            float heavy = Mathf.Max(0.1f, a.Handling);
            Fly(a, FlightTo.TheWater, from, def.SplashOutSeconds * heavy, def.SplashArcHeightMeters / heavy,
                from + cross * (side * def.SplashOutDistanceMeters));
        }

        private void Fly(DeckPot.Animal a, FlightTo to, Vector2 from, float seconds, float arc, Vector2 outTo = default)
        {
            SpriteRenderer sr = RendererFor(a);
            if (sr == null) return;
            sr.enabled = to != FlightTo.HisHands || seconds > 0f;
            _flights.Add(new Flight
            {
                Animal = a, To = to, From = from, Out = outTo, Span = Mathf.Max(0.01f, seconds), Arc = arc, Active = true,
            });
        }

        private bool IsFlying(DeckPot.Animal a)
        {
            for (int i = 0; i < _flights.Count; i++)
                if (_flights[i].Active && _flights[i].Animal == a) return true;
            return false;
        }

        private SpriteRenderer RendererFor(DeckPot.Animal a)
            => a != null && a.Index >= 0 && a.Index < _animalRenderers.Count ? _animalRenderers[a.Index] : null;

        private void HideVisuals()
        {
            if (_potRenderer != null) _potRenderer.enabled = false;
            for (int i = 0; i < _animalRenderers.Count; i++)
                if (_animalRenderers[i] != null) _animalRenderers[i].enabled = false;
            _flights.Clear();
        }

        private void LateUpdate()
        {
            if (_pot == null) return;

            // The props ride the boat but stay screen-upright (the DirectionalBoatSprite convention —
            // position from the physics root, rotation stomped by never rotating at all).
            if (_potRenderer != null)
                _potRenderer.transform.position = Drawn(PotWorldPos);

            var animals = _pot.Animals;
            for (int i = 0; i < animals.Count; i++)
            {
                DeckPot.Animal a = animals[i];
                SpriteRenderer sr = RendererFor(a);
                if (sr == null) continue;

                if (a.Fate == DeckAnimalFate.OnDeck)
                {
                    // A waiting keeper plays its crawl / tail-flip loop (the owner's deck-sheet frames
                    // 0-5, authored on the rule) — staggered by its stable index so a row of keepers
                    // doesn't move in lockstep. No frames authored → the still (the greybox behaviour).
                    // The one in his hands comes up off the deck with its claws out while he bands it.
                    if (IsFlying(a)) continue;
                    bool inHand = a == _inHand && _holdVerb == DeckVerb.Band && _wasHolding;
                    float up = inHand && NeededSeconds() > 0f
                        ? Mathf.Clamp01(_holdSeconds / NeededSeconds()) * _pot.Def.GrabLiftMeters : 0f;
                    sr.enabled = true;
                    sr.flipX = a.DeckSlot % 2 == 1;   // heads both ways along the row
                    sr.transform.position = Drawn(KeeperWorldPos(a)) + Vector2.up * up;
                    SetSpriteIfChanged(sr, inHand && a.DefendSprite != null ? a.DefendSprite : CrawlSprite(a));
                }
                else if (a.Fate == DeckAnimalFate.InPot)
                {
                    // The nip beat: the animal that got you rears up at the pot with claws gaping (the
                    // sheet's DEFEND pose) for the recoil window — the P5 teeth made visible.
                    bool nipped = _recoilLeft > 0f && a == _pot.NextInPot();
                    // The diegetic care read: the animal being grabbed LIFTS out of the pot as the hold
                    // matures — a full lift is a full, safe grab. No meter, the pot is the interface.
                    bool lifting = !nipped && _holdVerb == DeckVerb.Grab && _wasHolding && a == _pot.NextInPot();
                    sr.enabled = nipped || lifting;
                    if (nipped && _pot.Def != null)
                    {
                        // At the top of the reach — where she got you (the Def's lift height, no new number).
                        sr.transform.position = Drawn(PotWorldPos) + Vector2.up * _pot.Def.GrabLiftMeters;
                        SetSpriteIfChanged(sr, a.DefendSprite != null ? a.DefendSprite : StillSprite(a));
                    }
                    else if (lifting && _pot.Def != null)
                    {
                        float full = NeededSeconds();
                        float lift01 = full > 0f ? Mathf.Clamp01(_holdSeconds / full) : 1f;
                        sr.transform.position = Drawn(PotWorldPos) + Vector2.up * (_pot.Def.GrabLiftMeters * lift01);
                        // Lifted clear, the animal REARS (the sheet's frame-6 pose) — the picked/held read.
                        SetSpriteIfChanged(sr, a.RearSprite != null ? a.RearSprite : StillSprite(a));
                    }
                }
            }
            TickFlights(Time.deltaTime);
        }

        /// <summary>Advance the animals in the air: down to the deck, up into his hands, or over the side, where it
        /// breaks the water (the moment the line's own entry makes: its splash and its sound). Visual only;
        /// finished entries deactivate in place and the list resets with the next pot.</summary>
        private void TickFlights(float dt)
        {
            for (int i = 0; i < _flights.Count; i++)
            {
                Flight f = _flights[i];
                if (!f.Active) continue;
                f.T += dt / f.Span;
                SpriteRenderer sr = RendererFor(f.Animal);
                Vector2 to = f.To == FlightTo.TheWater ? BoatPos + f.Out
                    : f.To == FlightTo.TheDeck && f.Animal.DeckSlot >= 0 ? KeeperWorldPos(f.Animal) : WorkerPos;
                if (f.T >= 1f)
                {
                    f.Active = false;
                    if (f.To != FlightTo.TheDeck && sr != null) sr.enabled = false;
                    if (f.To == FlightTo.TheWater)
                        EventBus.Publish(new JuiceMomentCue(JuiceMoment.CastEntry, to, 0f));
                }
                else if (sr != null)
                {
                    // It leaves the hands at the top of the lift and falls from there.
                    float rise = Mathf.Lerp(_pot.Def.GrabLiftMeters, 0f, f.T) + Mathf.Sin(f.T * Mathf.PI) * f.Arc;
                    sr.enabled = true;
                    sr.transform.position = Drawn(Vector2.Lerp(BoatPos + f.From, to, f.T)) + Vector2.up * rise;
                    SetSpriteIfChanged(sr, f.To == FlightTo.TheWater ? TailBeat(f.Animal, f.T) : StillSprite(f.Animal));
                }
                _flights[i] = f;
            }
        }

        /// <summary>An animal in the air beats its tail: rearing and stretched by turns.</summary>
        private static Sprite TailBeat(DeckPot.Animal a, float t)
            => a.RearSprite != null && (int)(t * TailBeatsPerThrow * 2) % 2 == 0 ? a.RearSprite : StillSprite(a);

        // ---- animal state sprites (the owner's deck-sheet poses, all data on the rule) ---------------

        /// <summary>The animal's still: the owner's painted sprite from the rule, else the code-built
        /// silhouette — the splash-out look and the fallback for every unauthored pose.</summary>
        private static Sprite StillSprite(DeckPot.Animal a)
            => a.SpriteOverride != null ? a.SpriteOverride : Silhouette(a.Shape);

        /// <summary>The crawl-loop frame a waiting keeper shows right now (presentation time through the
        /// pure <see cref="FlipbookMath"/>; cadence is the rule's CrawlFps — data). Staggered by the
        /// animal's stable index so keepers desync without a tuning number. No frames → the still.</summary>
        private static Sprite CrawlSprite(DeckPot.Animal a)
        {
            Sprite[] frames = a.CrawlFrames;
            if (frames == null || frames.Length == 0) return StillSprite(a);
            int frame = FlipbookMath.LoopFrame(Time.timeAsDouble, a.CrawlFps, frames.Length);
            if (frame < 0) return StillSprite(a);
            frame = (frame + a.Index) % frames.Length;   // the index stagger
            return frames[frame] != null ? frames[frame] : StillSprite(a);
        }

        /// <summary>Assign only on change — the per-frame path never dirties a renderer redundantly.</summary>
        private static void SetSpriteIfChanged(SpriteRenderer sr, Sprite s)
        {
            if (sr.sprite != s) sr.sprite = s;
        }

        // ---- code-built greybox silhouettes (cached; the owner's sprites replace them via the Def) ----

        private static Sprite Silhouette(DeckAnimalShape shape)
        {
            if (_silhouetteCache.TryGetValue(shape, out Sprite cached) && cached != null) return cached;
            Sprite built = shape == DeckAnimalShape.Crab
                ? BuildSprite(CrabMap, new Color(0.62f, 0.32f, 0.22f, 1f))     // brick-brown crab
                : BuildSprite(LobsterMap, new Color(0.16f, 0.25f, 0.32f, 1f)); // dark blue-green lobster
            _silhouetteCache[shape] = built;
            return built;
        }

        private static Sprite FallbackPotSprite()
        {
            if (_fallbackPotSprite != null) return _fallbackPotSprite;
            _fallbackPotSprite = BuildSprite(PotMap, new Color(0.42f, 0.33f, 0.22f, 1f));   // slatted timber
            return _fallbackPotSprite;
        }

        // Pixel maps ('X' = filled), drawn top row first. Greybox art, not balance data.
        private static readonly string[] LobsterMap =
        {
            ".XX..XX.",
            "XXX..XXX",
            "XXX..XXX",
            ".X....X.",
            "..XXXX..",
            "..XXXX..",
            "..XXXX..",
            "..XXXX..",
            "...XX...",
            "...XX...",
            "..XXXX..",
            ".XXXXXX.",
        };

        private static readonly string[] CrabMap =
        {
            "XX..........XX",
            "X.X.X....X.X.X",
            "...XXXXXXXX...",
            ".XXXXXXXXXXXX.",
            ".XXXXXXXXXXXX.",
            "...XXXXXXXX...",
            "X.X.X....X.X.X",
            "XX..........XX",
        };

        private static readonly string[] PotMap =
        {
            "XXXXXXXXXXXXXXXXXXXX",
            "X..X..X..X..X..X...X",
            "X..X..X..X..X..X...X",
            "XXXXXXXXXXXXXXXXXXXX",
            "X..X..X..X..X..X...X",
            "X..X..X..X..X..X...X",
            "XXXXXXXXXXXXXXXXXXXX",
            "X..X..X..X..X..X...X",
            "X..X..X..X..X..X...X",
            "XXXXXXXXXXXXXXXXXXXX",
            "X..X..X..X..X..X...X",
            "XXXXXXXXXXXXXXXXXXXX",
        };

        private static Sprite BuildSprite(string[] map, Color color)
        {
            int h = map.Length;
            int w = map[0].Length;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var clear = new Color(0f, 0f, 0f, 0f);
            for (int y = 0; y < h; y++)
            {
                string row = map[y];
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, h - 1 - y, x < row.Length && row[x] == 'X' ? color : clear);
            }
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), SilhouettePixelsPerUnit);
        }
    }
}
