using System;
using System.Collections.Generic;
using System.Text;
using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>THE PLAYER'S NOTEBOOK — the book itself, on screen.</b>
    ///
    /// <para><b>A pure view.</b> It owns no game state: quests come from <see cref="QuestBoard"/>
    /// reading the world's flags, knowledge from its Defs, and her notes are handed in already loaded.
    /// Closing the book changes nothing, so nothing here can corrupt a save.</para>
    ///
    /// <para><b>Right art or fallback, never wrong art.</b> Every baked piece is optional. A null
    /// sprite leaves that piece on a tinted rect drawn at the kit's own measured size — obviously
    /// unfinished, rather than finished and wrong (the <c>TryLoadCamperSprite</c> rule, #555). The
    /// same goes for the face: with no baked font the book sets in the built-in legacy font at the
    /// same cell pitch, which is ugly and legible rather than absent.</para>
    ///
    /// <para><b>Self-built canvas, screen space.</b> Like <c>DialoguePresenter</c> and every other
    /// screen in this repo, the hierarchy is built in code — there is no prefab to keep in sync and
    /// no scene to merge. It is built at KIT PIXELS (1 unit = 1 kit pixel) and the whole book is then
    /// scaled by an INTEGER, which is the only way the pointing hand lands on a whole cell.</para>
    ///
    /// <para><b>Overflow is MORE PAGES.</b> There is no scrollbar anywhere in this file and there must
    /// never be one: <see cref="NotebookLayout.Paginate"/> turns anything that does not fit into the
    /// next spread, and the player turns the page.</para>
    ///
    /// <para><b>Headless-safe.</b> Everything up to and including pagination runs with no canvas, no
    /// camera and no art — which is how the layout is proven in batch mode. Only
    /// <see cref="Rebuild"/> touches Unity objects.</para>
    ///
    /// <para><b>Self-installing</b>, in <c>ShellPresenter</c>'s and <c>WardrobePicker</c>'s shape and for
    /// their reason: the book is PLAYER-GLOBAL, not regional, so there is no region builder to add it and
    /// no scene to carry it. It installs at <c>AfterSceneLoad</c> onto a <c>DontDestroyOnLoad</c> host,
    /// which is what makes the pause menu's row reach something — before this, the row published
    /// <see cref="NotebookRequested"/> into an empty room. Nothing is BUILT until the book is first
    /// opened (rule 7): a save that never opens it pays for a subscription and an <c>Update</c> that
    /// early-outs.</para>
    ///
    /// <para><b>While it is up it owns three things, and gives all three back on every way out.</b>
    /// <see cref="InteractionGate"/> (the interact verb, so the press that turns a page cannot also board
    /// a boat), <see cref="MoveActionClaim"/> (the move axis, because the dev-key ledger is spent A–Z and
    /// the book steers on the keys that walk the fisher), and <see cref="CancelKeyClaim"/> (Esc, so the
    /// press that shuts the book does not also open the pause menu underneath it). There is exactly ONE
    /// close path — <see cref="Close"/> — and <c>OnDisable</c> takes it too, so a book torn down mid-read
    /// can never leave the player unable to walk.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NotebookPresenter : MonoBehaviour
    {
        /// <summary>Where the baked pieces live — the kit's own answer, not a second copy of it.</summary>
        public const string ArtFolder = NotebookKit.ArtFolder;

        /// <summary>
        /// The book's own key — <c>N</c> for the Notebook, by the owner's ruling (2026-08-20). It
        /// OPENS the shut book from anywhere no modal owns the screen, and it is one more way to shut
        /// the open one. The tide table, which held N since VS-06, moved to Tab in the same ruling.
        ///
        /// <para>Published as a constant so the one other place that must not sit on it — the tide
        /// table's default, and whatever binds a letter next — can be tested against it rather than
        /// against a second spelling of <c>Key.N</c>.</para>
        /// </summary>
        public const Key OpenKey = Key.N;

        /// <summary>
        /// The room the book is allowed, as a fraction of the screen.
        ///
        /// <para>The kit publishes the consequence rather than leaving it to be discovered: at the
        /// closest tier the open book is 73.4% of the screen and the world shows through the
        /// remaining 26.6%. It DOMINATES by design — it is held up in front of her, not docked in a
        /// corner — and this constant is where that choice is made knowingly.</para>
        /// </summary>
        public const float RoomFraction = 0.859f;

        // ---- the baked pieces, all optional -------------------------------------------------------

        [SerializeField] private Sprite _stock;
        [SerializeField] private Sprite _box;
        [SerializeField] private Sprite _boxTicked;
        [SerializeField] private Sprite _currentMark;
        [SerializeField] private Sprite _tab;
        [SerializeField] private Sprite _ribbon;
        [SerializeField] private Sprite _select;
        [SerializeField] private Sprite _cursor;
        [SerializeField] private Sprite _markNext;
        [SerializeField] private Sprite _markPrev;
        [SerializeField] private Sprite _stampDone;

        [Tooltip("The kit's face, baked to a custom Font asset. Null falls back to the built-in " +
                 "legacy font — legible, and obviously not the book's hand.")]
        [SerializeField] private Font _face;

        // ---- state ---------------------------------------------------------------------------------

        /// <summary>Is the book up? The one thing outside this file needs to know.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Which stub is selected, an index into <see cref="Tabs"/>.</summary>
        public int TabIndex { get; private set; }

        /// <summary>Which spread of the current tab is showing. A page turn moves this.</summary>
        public int SpreadIndex { get; private set; }

        /// <summary>The tab set as last built — data-driven, so its COUNT is content and not a constant.</summary>
        public IReadOnlyList<NotebookTab> Tabs => _tabs;

        /// <summary>The spreads of the CURRENT tab, already flowed.</summary>
        public IReadOnlyList<NotebookSpread> Spreads => _spreads;

        /// <summary>The size the book was last laid out at. <see cref="NotebookFit.Clamped"/> is worth
        /// reading — it says the room could not hold even the smallest legal book.</summary>
        public NotebookFit Fit { get; private set; }

        /// <summary>True when the face is the kit's own baked font rather than the built-in fallback.
        /// The readable half of "is the book still set in Arial".</summary>
        public bool HasKitFace => _face != null;

        private readonly List<NotebookTab> _tabs = new List<NotebookTab>();
        private List<NotebookSpread> _spreads = new List<NotebookSpread>();

        private Canvas _canvas;
        private RectTransform _canvasRect;
        private GameObject _root;
        private RectTransform _bookRect;

        private Func<IReadOnlyList<QuestDef>> _quests;
        private Func<IReadOnlyList<KnowledgePageDef>> _knowledge;
        private Func<IReadOnlyList<NotebookNote>> _notes;
        private Func<IReadOnlyList<CaughtSpeciesEntry>> _caught;
        private Func<IReadOnlyList<NotebookPhotoEntry>> _photos;
        private IFlagStore _flags;

        // The Gear page: what he holds (asked fresh on every open) and the page's authored shape.
        private INotebookGearSource _gearSource;
        private NotebookGearPageDef _gearPage;
        private readonly List<NotebookGearHolding> _gearHeld = new List<NotebookGearHolding>();

        // ---- the purse (the 2026-08-22 diegetic ruling) ---------------------------------------------
        // The money came OFF the HUD band and lives here. Tracked rather than read straight from the
        // wallet at draw time because the wallet is OPTIONAL in the greybox and in EditMode, and a
        // MoneyChanged is authoritative even where there is no IWallet to ask.

        private Text _purseLabel;      // the lettered line; kept so a sale can repaint it without a redraw
        private int _money;
        private bool _moneyKnown;
        private int _lastPayout;       // the gain annotated beside the balance, 0 for none

        // ---- THE MOMENTS ON THE PAGE (juice charter §4.1, §4.2, §4.4) ---------------------------------
        // The landing's weight counting up in the LEFT leaf's head with a pop on its last digit; the lift
        // line ("Lifted out a soft-shell clam — it's in your hand.") lettered into the same head; the
        // sale's coins flying from that register to the purse with the balance counting up behind them
        // and a pop when it lands. All of it ticks on UNSCALED time at Juice.MomentTickHz, and ONLY while
        // the book is open: a moment that happens with the book shut is simply already true when it
        // opens (the line stands, the weight is the weight, the balance is the balance).
        private Text _registerLabel;                      // the left head, left: the lift line
        private Text _weightLabel;                        // the left head, right: the weight readout
        private string _registerLine = "";                // the last landing's line (stands until the next)
        private readonly CountUp _weight = new CountUp(); // whole grams (WeightFormat reads them as g or kg)
        private int _weightTargetGrams;                   // where the readout lands (the register's reserve)
        private bool _weightAnimating;
        private readonly CountUp _purse = new CountUp();  // the balance after a sale
        private readonly StringBuilder _sb = new StringBuilder(32);   // pre-sized; ONE small string per tick
        private Image[] _coins;                           // the pooled coins, rebuilt with the page
        private int _coinsLanded;
        private float _saleClock;                         // unscaled seconds since the sale
        private bool _saleArmed;                          // coins and/or count-up in flight
        private int _saleFrom, _saleTo;
        private float _momentTimer;
        private int _leftHeadX, _leftHeadY, _leftHeadW;   // the register's home, cached by the last Rebuild
        private Vector2 _coinFrom, _coinTo;
        private JuiceSettings? _juiceOverride;            // tests pin the knobs; production reads GameServices.Config

        private bool _gateWasBlocked;
        private bool _moveWasClaimed;
        private Vector2 _lastAxis;
        private int _openedFrame = -1;
        private bool _artResolved;
        private bool _contentWired;

        // Says on the bus when a task in the book is done (QuestStepCompleted), open or shut. Built on the
        // first frame from the same quests and flags the book draws.
        private QuestCompletionWatch _questWatch;
        private IFlagStore _questFlags;

        private static NotebookPresenter _instance;

        // ---- installation ---------------------------------------------------------------------------

        /// <summary>
        /// Put a book in the game. The <c>ShellPresenter</c> / <c>WardrobePicker</c> hook, at the same
        /// load point and for the same reason: after every scene <c>Awake</c> and before any
        /// <c>Start</c>, so the subscription is live before anything can ask for the book.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (_instance != null) return;
            var go = new GameObject("[Notebook]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<NotebookPresenter>();
        }

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
            ReleasePolaroids();
        }

        /// <summary>
        /// The live book, or null before it installs. For tests and tooling — the installed one is the
        /// only one there is (<see cref="Awake"/> destroys a second), so a test drives THIS rather than
        /// standing up a rival that would be torn down under it.
        ///
        /// <para><b>⚠ Explicit <c>!= null</c></b>: a destroyed presenter is fake-null, and a caller doing
        /// <c>Instance?.Foo()</c> on the raw field would sail straight past Unity's overloaded
        /// <c>==</c>.</para>
        /// </summary>
        public static NotebookPresenter Instance => _instance != null ? _instance : null;

        /// <summary>
        /// <b>Esc belongs to the book right now</b> — true while it is up, AND on the frame it was shut.
        /// Read by <c>ShellPresenter.CanTogglePause</c> through <see cref="CancelKeyClaim"/>, because UI
        /// may not reference World (rule 4) and so cannot ask this type directly.
        ///
        /// <para><b>It asks the Core claim rather than keeping a latch of its own</b>, deliberately: the
        /// shell and this component must not be able to disagree about whose key it is, and two mirrors
        /// of one frame number is exactly how they would. The book is the claim's only claimant today —
        /// see <see cref="CancelKeyClaim"/> for why the closing FRAME counts and not merely the open
        /// state.</para>
        /// </summary>
        public static bool OwnsCancelKey => CancelKeyClaim.OwnedThisFrame;

        // ---- wiring ---------------------------------------------------------------------------------

        /// <summary>
        /// Hand the book its art directly — a test, or tooling with the sprites already in hand. Every
        /// argument is optional, and a null leaves that piece alone.
        ///
        /// <para><b>This is not how the shipped book gets dressed.</b> There is no region builder to call
        /// it: the book installs itself and outlives every scene, so what it is not given here it resolves
        /// from Resources the first time it opens (<see cref="EnsureArt"/>). Anything wired here WINS —
        /// only the nulls are filled in.</para>
        /// </summary>
        public void WireKitArt(Sprite stock = null, Sprite box = null, Sprite boxTicked = null,
                               Sprite currentMark = null, Sprite tab = null, Sprite ribbon = null,
                               Sprite select = null, Sprite cursor = null, Sprite markNext = null,
                               Sprite markPrev = null, Sprite stampDone = null, Font face = null)
        {
            if (stock != null) _stock = stock;
            if (box != null) _box = box;
            if (boxTicked != null) _boxTicked = boxTicked;
            if (currentMark != null) _currentMark = currentMark;
            if (tab != null) _tab = tab;
            if (ribbon != null) _ribbon = ribbon;
            if (select != null) _select = select;
            if (cursor != null) _cursor = cursor;
            if (markNext != null) _markNext = markNext;
            if (markPrev != null) _markPrev = markPrev;
            if (stampDone != null) _stampDone = stampDone;
            if (face != null) _face = face;
        }

        /// <summary>
        /// Tell the book where its contents come from.
        ///
        /// <para>Suppliers rather than lists, deliberately: the book is rebuilt every time it opens, so
        /// a quest completed while it was shut is simply true the next time she looks — there is no
        /// cache to invalidate and no subscription to leak.</para>
        /// </summary>
        public void WireContent(Func<IReadOnlyList<QuestDef>> quests,
                                Func<IReadOnlyList<KnowledgePageDef>> knowledge,
                                Func<IReadOnlyList<NotebookNote>> notes,
                                IFlagStore flags,
                                Func<IReadOnlyList<CaughtSpeciesEntry>> caught = null)
        {
            _quests = quests;
            _knowledge = knowledge;
            _notes = notes;
            _flags = flags;
            _caught = caught;

            // Wired EXPLICITLY, so the runtime defaults stand down — including when an argument is null.
            // A test that wants an empty book must be able to say so, and "you passed nothing" and "you
            // said nothing" are different sentences.
            _contentWired = true;
        }

        /// <summary>
        /// Tell the book where the Gear page's holdings and shape come from. A test or tooling hands in a
        /// fake source; <b>null puts the running game's back</b> (the save's lockers and the shipped page
        /// Def), so a test that borrowed the page cannot leave the installed book without one.
        /// <see cref="WireContent"/> alone leaves the Gear page off, so a book wired for an exact tab set
        /// keeps exactly that set.
        /// </summary>
        public void WireGear(INotebookGearSource source, NotebookGearPageDef page = null)
        {
            if (source == null)
            {
                _gearSource = NotebookContentSource.Gear();
                _gearPage = NotebookContentSource.GearPage();
                return;
            }

            _gearSource = source;
            _gearPage = page;
        }

        /// <summary>
        /// Tell the book where the album's pictures come from (save v28). Null puts the running game's
        /// back (the save, worded by <see cref="NotebookPhotoPage"/>). <see cref="WireContent"/> alone
        /// leaves the album off, so a book wired for an exact tab set keeps exactly that set.
        /// </summary>
        public void WirePhotos(Func<IReadOnlyList<NotebookPhotoEntry>> photos)
            => _photos = photos ?? NotebookContentSource.Photos;

        /// <summary>The index of the stub with this key in <see cref="Tabs"/>, or -1.</summary>
        public int TabIndexOf(string key)
        {
            for (int i = 0; i < _tabs.Count; i++)
                if (_tabs[i].Key == key) return i;
            return -1;
        }

        // ---- what the book resolves for itself --------------------------------------------------------

        /// <summary>
        /// Fill in whatever art was not handed in, from Resources. Runs ONCE, on the first open, so a
        /// save that never opens the book never pays for it (rule 7).
        ///
        /// <para><b>Right art or no art, never wrong art.</b> Each load is independent and each may fail;
        /// a null leaves that piece on the tinted-rect fallback drawn at the kit's own measured size —
        /// obviously unfinished, rather than finished and wrong. An unbaked project therefore gets a book
        /// with the right SHAPE and a grey surface, which is what the tripwire tests are for.</para>
        ///
        /// <para><b>⚠ Explicit <c>!= null</c> on every result</b>: <c>Resources.Load</c> returns Unity's
        /// fake-null on a miss, and a field holding one would sail past every <c>?.</c> and <c>??</c> in
        /// the drawing code.</para>
        /// </summary>
        private void EnsureArt()
        {
            if (_artResolved) return;
            _artResolved = true;

            if (_stock == null) _stock = LoadPiece(NotebookKit.ShippedStock);
            if (_box == null) _box = LoadPiece(NotebookKit.ShippedBox);
            if (_boxTicked == null) _boxTicked = LoadPiece(NotebookKit.PieceBoxTicked);
            if (_currentMark == null) _currentMark = LoadPiece(NotebookKit.ShippedCurrentMark);
            if (_tab == null) _tab = LoadPiece(NotebookKit.ShippedTab);
            if (_ribbon == null) _ribbon = LoadPiece(NotebookKit.PieceRibbon);
            if (_select == null) _select = LoadPiece(NotebookKit.ShippedSelect);
            if (_cursor == null) _cursor = LoadPiece(NotebookKit.PieceCursorHand);
            if (_markNext == null) _markNext = LoadPiece(NotebookKit.PieceMarkNext);
            if (_markPrev == null) _markPrev = LoadPiece(NotebookKit.PieceMarkPrev);
            if (_stampDone == null) _stampDone = LoadPiece(NotebookKit.PieceStampDone);
            if (_face == null) _face = LoadFace();
        }

        /// <summary>One baked piece by name, or null when the kit has not been baked.</summary>
        public static Sprite LoadPiece(string piece)
        {
            if (string.IsNullOrEmpty(piece)) return null;
            Sprite sprite = Resources.Load<Sprite>(NotebookKit.ResourceKeyFor(piece));
            return sprite != null ? sprite : null;
        }

        /// <summary>The kit's face, or null when it has not been baked — a real answer, and the one the
        /// built-in legacy fallback stands behind.</summary>
        public static Font LoadFace()
        {
            Font face = Resources.Load<Font>(HarbourType.ResourceKey);
            return face != null ? face : null;
        }

        /// <summary>
        /// Point the book at the running game's own contents, unless it was told otherwise. Runs once,
        /// on the first open, for the same reason <see cref="EnsureArt"/> does.
        ///
        /// <para>Suppliers rather than snapshots, so this resolves the SOURCES and never the values —
        /// what is on the page is still read fresh every time the book opens.</para>
        /// </summary>
        private void EnsureContent()
        {
            if (_contentWired) return;
            _contentWired = true;

            _quests = NotebookContentSource.Quests;
            _knowledge = NotebookContentSource.Knowledge;
            _notes = NotebookContentSource.Notes;
            _caught = NotebookContentSource.Caught;
            _flags = NotebookContentSource.Flags();
            if (_gearSource == null) WireGear(null);
            if (_photos == null) WirePhotos(null);
        }

        // ---- open / close ----------------------------------------------------------------------------

        private void OnEnable()
        {
            EventBus.Subscribe<NotebookRequested>(OnRequested);
            // The purse is only drawn while the book is open, but the balance has to be RIGHT the
            // moment it opens — including after a sale made while it was shut, which is the ordinary
            // case. So the money is followed all the time and only lettered when there is a page.
            EventBus.Subscribe<MoneyChanged>(OnMoneyChanged);
            EventBus.Subscribe<CatchSold>(OnCatchSold);
            EventBus.Subscribe<CatchLanded>(OnCatchLanded);
            EventBus.Subscribe<JuiceMomentCue>(OnMoment);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<NotebookRequested>(OnRequested);
            EventBus.Unsubscribe<MoneyChanged>(OnMoneyChanged);
            EventBus.Unsubscribe<CatchSold>(OnCatchSold);
            EventBus.Unsubscribe<CatchLanded>(OnCatchLanded);
            EventBus.Unsubscribe<JuiceMomentCue>(OnMoment);
            if (IsOpen) Close();
        }

        private void OnRequested(NotebookRequested e) => Toggle();

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        /// <summary>
        /// Open the book.
        ///
        /// <para><b>It takes the interact verb with it.</b> <see cref="InteractionGate"/> is how a modal
        /// says "the key is mine" in this repo, and the book up is exactly that: the pump, the ladder
        /// and every other candidate stand down until it is shut.</para>
        ///
        /// <para><b>And the move axis, and Esc.</b> <see cref="MoveActionClaim"/> because the book steers
        /// on the keys that walk the fisher (the dev-key ledger is spent A–Z), so without it turning a
        /// page would walk her off the wharf while she read. <see cref="CancelKeyClaim"/> because the
        /// press that shuts the book must not ALSO open the pause menu underneath it — the gate alone
        /// cannot say that, since the book lowers the gate on the very frame the press lands.</para>
        ///
        /// <para><b>Both holds are RESTORED on the way out, not cleared</b> — see <see cref="Close"/>.</para>
        /// </summary>
        public void Open()
        {
            if (IsOpen) return;

            IsOpen = true;
            _openedFrame = Time.frameCount;

            _gateWasBlocked = InteractionGate.IsBlocked;
            _moveWasClaimed = MoveActionClaim.IsClaimed;

            // ⭐ TAKE ALL THREE BEFORE ANYTHING ELSE — the press that asked for the book is still down
            // this frame (see the _openedFrame guard in Update), and these are what stop the world's
            // other readers spending it a second time meanwhile.
            InteractionGate.IsBlocked = true;
            MoveActionClaim.IsClaimed = true;
            CancelKeyClaim.Hold();

            EnsureArt();
            EnsureContent();
            ReadWallet();

            SpreadIndex = 0;
            RebuildModel();
            Rebuild();
            EventBus.Publish(new NotebookShown(true));   // the cover, heard (Audio); presentation only
        }

        /// <summary>
        /// Shut the book. <b>The one close path</b>, taken by Esc, by the interact verb, by the pause
        /// row's second press and by <c>OnDisable</c> — because a hold released on only some of the ways
        /// out is a player who cannot walk, and the way she gets there is always the way nobody tested.
        /// Safe to call when nothing is open.
        /// </summary>
        public void Close()
        {
            if (!IsOpen) return;

            IsOpen = false;
            _openedFrame = -1;

            // Restore rather than clear, both of them: a book opened over something that already owned
            // the key — or the axis — must not hand either back to the world on its way out.
            InteractionGate.IsBlocked = _gateWasBlocked;
            MoveActionClaim.IsClaimed = _moveWasClaimed;

            // Not restored, and deliberately: the cancel key is not a hold that predates the book, it is
            // a press being SPENT. Release latches this frame so the shell sees it as spent for the rest
            // of it, whichever Update ran first.
            CancelKeyClaim.Release();

            // The axis latch goes with the book. Otherwise a stick still held when it shut would be read
            // as a fresh push the next time it opens, and the book would open on the wrong tab.
            _lastAxis = Vector2.zero;

            if (_root != null) _root.SetActive(false);
            EventBus.Publish(new NotebookShown(false));
        }

        // ---- the model ---------------------------------------------------------------------------------

        /// <summary>
        /// Rebuild the tab set and re-flow the current tab. Headless-safe: no canvas is touched, which
        /// is how the whole of pagination is proven in batch mode.
        /// </summary>
        public void RebuildModel()
        {
            Fit = FitForScreen();

            _tabs.Clear();
            IReadOnlyList<NotebookGearHolding> gear = null;
            if (_gearSource != null)
            {
                _gearSource.Collect(_gearHeld);
                gear = _gearHeld;
            }
            IReadOnlyList<NotebookPhotoEntry> photos = _photos?.Invoke();
            NotePhotos(photos);
            var built = NotebookContent.Build(
                _quests?.Invoke(), _knowledge?.Invoke(), _notes?.Invoke(), _flags, Fit.Cols,
                droppedTabs: null, caught: _caught?.Invoke(), gear: gear, gearPage: _gearPage,
                photos: photos);
            _tabs.AddRange(built);

            if (_tabs.Count == 0)
            {
                _spreads = new List<NotebookSpread>();
                return;
            }

            TabIndex = Mathf.Clamp(TabIndex, 0, _tabs.Count - 1);
            _spreads = NotebookLayout.Paginate(_tabs[TabIndex].Blocks, Fit.Cols, Fit.Lines);
            SpreadIndex = Mathf.Clamp(SpreadIndex, 0, Mathf.Max(0, _spreads.Count - 1));
        }

        /// <summary>A plate's screen size in pixels, read in place of <c>Screen</c> (a batch run's screen is
        /// 640 x 480), as <c>CameraFollow.ScreenPixelsOverride</c> does for the camera. Null in the game.</summary>
        public Vector2Int? ScreenPixelsOverride { get; set; }

        /// <summary>The size the current screen affords. Split out so a test can drive it with an
        /// explicit room instead of a screen.</summary>
        public NotebookFit FitForScreen()
        {
            Vector2Int? over = ScreenPixelsOverride;
            int w = over.HasValue && over.Value.x > 0 ? over.Value.x : Screen.width > 0 ? Screen.width : 1280;
            int h = over.HasValue && over.Value.y > 0 ? over.Value.y : Screen.height > 0 ? Screen.height : 720;
            return NotebookLayout.Fit(Mathf.RoundToInt(w * RoomFraction), Mathf.RoundToInt(h * RoomFraction));
        }

        /// <summary>Select a stub. Turning to a tab always opens it at its FIRST spread — a book
        /// remembers where its ribbon is, not where every tab was left.</summary>
        public void SelectTab(int index)
        {
            if (_tabs.Count == 0) return;

            int wrapped = ((index % _tabs.Count) + _tabs.Count) % _tabs.Count;
            if (wrapped == TabIndex) return;

            TabIndex = wrapped;
            SpreadIndex = 0;
            _spreads = NotebookLayout.Paginate(_tabs[TabIndex].Blocks, Fit.Cols, Fit.Lines);
            if (IsOpen)
            {
                Rebuild();
                EventBus.Publish(new NotebookPageTurned(true));
            }
        }

        /// <summary>Turn a page. Clamped rather than wrapped: running off the end of a book puts you at
        /// the last page, not back at the front.</summary>
        public void TurnPage(int delta)
        {
            if (_spreads.Count == 0) return;

            int next = Mathf.Clamp(SpreadIndex + delta, 0, _spreads.Count - 1);
            if (next == SpreadIndex) return;

            SpreadIndex = next;
            if (IsOpen)
            {
                Rebuild();
                EventBus.Publish(new NotebookPageTurned(false));
            }
        }

        /// <summary>True when there is a spread after this one — what the "next" mark is drawn for.</summary>
        public bool HasNextSpread => SpreadIndex < _spreads.Count - 1;

        /// <summary>True when there is a spread before this one.</summary>
        public bool HasPrevSpread => SpreadIndex > 0;

        // ---- input ------------------------------------------------------------------------------------

        /// <summary>
        /// Drive selection from the move axis, with the option picker's EDGE LATCH — a held stick moves
        /// one step, not one per frame. Separated from <c>Update</c> so a headless test can drive it
        /// directly; virtual key presses are undeliverable in PlayMode and are never used here.
        /// </summary>
        public void DriveAxis(Vector2 axis)
        {
            const float On = 0.5f, Off = 0.35f;

            bool wasX = Mathf.Abs(_lastAxis.x) > Off;
            bool wasY = Mathf.Abs(_lastAxis.y) > Off;

            if (!wasY && Mathf.Abs(axis.y) > On) SelectTab(TabIndex + (axis.y > 0f ? -1 : 1));
            if (!wasX && Mathf.Abs(axis.x) > On) TurnPage(axis.x > 0f ? 1 : -1);

            _lastAxis = axis;
        }

        // ---- the frame --------------------------------------------------------------------------------

        /// <summary>
        /// The book's keys. While it is SHUT exactly one thing is read — <see cref="OpenKey"/>, the
        /// owner's 2026-08-20 ruling (the ledger's N freed up by moving the tide table to Tab), gated
        /// like every letter key must be: deaf while a text field owns the keyboard
        /// (<see cref="HelmKeyCapture"/> — naming a waypoint must not open the book), and refused
        /// while any modal holds <see cref="InteractionGate"/> (the pause menu, a dialogue, the
        /// wardrobe — the pause row's <c>NotebookRequested</c> stays the door in from there). While
        /// it is UP, every other key it reads is a key that already exists.
        ///
        /// <para><b>Esc / East shuts it</b>, the close key every overlay in this project already uses
        /// (the chartplotter, the sounder, the tide table, the wardrobe).</para>
        ///
        /// <para><b>⭐ INTERACT SHUTS IT TOO, and that is a decision rather than a convenience.</b> The
        /// book is not a chooser: there is nothing on a page to confirm, so E has no second meaning here
        /// to compete with. Meanwhile the book takes the interact verb the whole time it is up, so a
        /// player who opened it at a desk and presses the desk's own key would otherwise get NOTHING at
        /// all — a key that has visibly just worked, going dead. "Put it down" is the only sentence E can
        /// mean while the book is open, so it is the one it means. If a page ever grows something to
        /// press — a note to tick, a link to follow — this is the line that gives way, and Esc alone
        /// closes.</para>
        ///
        /// <para><b>The move axis turns pages and picks tabs</b>, through <see cref="DriveAxis"/>, which
        /// is edge-latched: a held key steps once, not once per frame. The claim raised in
        /// <see cref="Open"/> is what stops the same push also walking the fisher.</para>
        /// </summary>
        private void Update()
        {
            WatchTheTasks();

            Keyboard kb = Keyboard.current;

            if (!IsOpen)
            {
                if (kb != null && kb[OpenKey].wasPressedThisFrame
                    && !HelmKeyCapture.IsCapturing
                    && !InteractionGate.IsBlocked)
                {
                    Open();
                }
                return;
            }

            TickMomentsFrame();   // the count-ups and the coins, on unscaled time, while the page is up

            // ⭐ THE PRESS THAT OPENED THE BOOK IS STILL DOWN. Interact is read in other components'
            // Updates in an order nobody defines, so without this a book opened with E at a desk would be
            // shut by the same E on the same frame and never appear at all. The same guard covers N:
            // the press that just opened it must not also close it.
            if (Time.frameCount == _openedFrame) return;

            Gamepad pad = Gamepad.current;

            if (CancelPressed(kb, pad) || InteractPressed(kb, pad) || OpenKeyPressed(kb)) { Close(); return; }

            DriveAxis(ReadAxis(kb, pad));
        }

        /// <summary>
        /// The book is where the tasks are written, and it is always installed, so it is what notices one
        /// being done (<see cref="QuestCompletionWatch"/>, on its own slow tick). The save's root object is the
        /// watch's notion of "the same game": a load or a new game is a fresh first look, which never sounds.
        /// </summary>
        private void WatchTheTasks()
        {
            _questWatch ??= new QuestCompletionWatch(NotebookContentSource.Quests());
            _questFlags ??= NotebookContentSource.Flags();
            _questWatch.Tick(Time.unscaledDeltaTime, _questFlags, GameServices.Save?.Current);
        }

        /// <summary>The book's own key shuts it too — press N, put it away. See <see cref="OpenKey"/>.</summary>
        private static bool OpenKeyPressed(Keyboard kb) =>
            kb != null && kb[OpenKey].wasPressedThisFrame;

        /// <summary>Esc leaves it. East on a pad — the same pairing the wardrobe picker uses, so one
        /// gesture means "put it away" everywhere.</summary>
        private static bool CancelPressed(Keyboard kb, Gamepad pad) =>
            (kb != null && kb.escapeKey.wasPressedThisFrame) ||
            (pad != null && pad.buttonEast.wasPressedThisFrame);

        /// <summary>Interact closes it too — see <see cref="Update"/> for why. South on a pad.</summary>
        private static bool InteractPressed(Keyboard kb, Gamepad pad) =>
            (kb != null && kb.eKey.wasPressedThisFrame) ||
            (pad != null && pad.buttonSouth.wasPressedThisFrame);

        /// <summary>
        /// This frame's steering, as the book reads it: <b>up/down changes TAB, left/right turns the
        /// PAGE</b> — the axes a physical book has, so the gesture matches the object.
        ///
        /// <para>The SAME keys that walk the fisher (<c>PlayerWalkController.ReadInput</c>), which is why
        /// <see cref="Open"/> claims the move axis. The pad is read alongside on the stick and the d-pad;
        /// on-foot walking is keyboard-only today, so a pad cannot fight the claim.</para>
        /// </summary>
        private static Vector2 ReadAxis(Keyboard kb, Gamepad pad)
        {
            var axis = Vector2.zero;

            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) axis.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) axis.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) axis.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) axis.x -= 1f;
            }

            if (pad != null)
            {
                if (pad.dpad.up.isPressed) axis.y += 1f;
                if (pad.dpad.down.isPressed) axis.y -= 1f;
                if (pad.dpad.right.isPressed) axis.x += 1f;
                if (pad.dpad.left.isPressed) axis.x -= 1f;
                if (axis.sqrMagnitude < 0.01f) axis = pad.leftStick.ReadValue();
            }

            return axis;
        }

        // ---- the drawing -------------------------------------------------------------------------------

        /// <summary>
        /// Draw the current spread. The ONLY method here that needs Unity objects — everything the
        /// layout decided has already been decided by the time it runs.
        /// </summary>
        public void Rebuild()
        {
            EnsureCanvas();
            if (_root == null) return;

            _root.SetActive(true);

            // ⚠️ Detached AND deactivated before Destroy, which the teardown sites elsewhere do not
            // need to do. Destroy is deferred to the end of the frame, and this method REBUILDS in
            // place — so the old spread would still be parented and drawing while the new one was
            // added under it, and a page turn would show both leaves at once for a frame. Taking them
            // out of the hierarchy now makes the swap atomic; the deferred Destroy still collects them.
            for (int i = _bookRect.childCount - 1; i >= 0; i--)
            {
                GameObject child = _bookRect.GetChild(i).gameObject;
                child.transform.SetParent(null, false);
                child.SetActive(false);
                // Deferred Destroy needs a frame to defer TO. Outside play mode there is not one, and
                // Unity refuses the call by name — so an EditMode test or an editor preview that opens
                // the book a second time would log an error rather than redraw. The detach above has
                // already made the swap atomic; this only chooses who collects the corpses.
                if (Application.isPlaying) Destroy(child); else DestroyImmediate(child);
            }

            int cols = Fit.Cols, lines = Fit.Lines;
            _bookRect.sizeDelta = new Vector2(NotebookKit.SpreadWidthFor(cols), NotebookKit.SpreadHeightFor(lines));
            _bookRect.localScale = Vector3.one * Fit.Scale;

            // The cover, then the two leaves, then the fore-edge stubs.
            AddPiece(_bookRect, "Cover", null, 0, 0,
                     NotebookKit.SpreadWidthFor(cols), NotebookKit.SpreadHeightFor(lines), CoverInk);

            int inset = NotebookKit.CoverPad + NotebookKit.Edge;
            int pageW = NotebookKit.PageWidthFor(cols), pageH = NotebookKit.PageHeightFor(lines);

            NotebookSpread spread = _spreads.Count > 0 ? _spreads[SpreadIndex] : new NotebookSpread();

            DrawLeaf(spread.Left, inset, inset, pageW, pageH, cols, lines);
            DrawLeaf(spread.Right, inset + pageW + NotebookKit.Gutter, inset, pageW, pageH, cols, lines);

            DrawTabs(inset + 2 * pageW + NotebookKit.Gutter, inset);
            DrawPageMarks(inset, inset, pageW, pageH);
            DrawPurse(inset + pageW + NotebookKit.Gutter, inset, pageW);
            DrawRegister(inset, inset, pageW);
            BuildCoins(inset + pageW + NotebookKit.Gutter, inset, pageW);   // last, so they draw over both leaves
        }

        /// <summary>
        /// <b>The purse line</b> — what she is carrying, lettered into the RIGHT leaf's head (the 16 px
        /// strip above the first rule, which the book has always printed blank).
        ///
        /// <para>This is where the money went on 2026-08-22. It used to be a number on the always-on
        /// band, free and permanent; the ruling's point is that a balance is something you keep, so you
        /// look it up in the book you keep it in. The head is the right home for it: it is the one part
        /// of a leaf that is furniture rather than content, so the purse never competes with a step for
        /// a ruled line, and it reads on EVERY tab — the balance is not a quest.</para>
        ///
        /// <para>Right-aligned to the fore-edge, where a running head belongs and where the eye is not
        /// already busy with the margin rule.</para>
        /// </summary>
        private void DrawPurse(int x, int y, int pageW)
        {
            int w = pageW - NotebookKit.PadL - NotebookKit.PadR;
            _purseLabel = AddText(_bookRect, PurseLine(), x + NotebookKit.PadL, y + 2, w,
                                  InkStrong, TextAnchor.UpperRight);
        }

        private void DrawLeaf(NotebookLeaf leaf, int x, int y, int pageW, int pageH, int cols, int lines)
        {
            RectTransform page = AddPiece(_bookRect, "Leaf", _stock, x, y, pageW, pageH, PaperInk);

            // The printed margin rule — the lane the pointing hand rests over.
            AddPiece(page, "MarginRule", null, NotebookKit.PadL + NotebookKit.CursorLane - 1,
                     NotebookKit.HeadHeight, 1, lines * NotebookKit.Pitch, RuleInk);

            int titleX = NotebookKit.PadL + NotebookKit.CursorLane;
            int textX = titleX + NotebookKit.BoxLane;
            int titleW = NotebookKit.CellWidth * NotebookKit.TitleColsFor(cols) - 1;
            int textW = NotebookKit.CellWidth * cols - 1;

            for (int r = 0; r < lines; r++)
            {
                int rowY = NotebookKit.HeadHeight + r * NotebookKit.Pitch;

                // Every ruled line is printed, whether or not anything sits on it — it is stock, not
                // decoration that follows the text.
                AddPiece(page, "Rule", null, NotebookKit.RuleInset, rowY + NotebookKit.RuleRow,
                         pageW - 2 * NotebookKit.RuleInset, 1, RuleInk);
            }

            if (leaf == null) return;

            foreach (NotebookPlacement placement in leaf.Placements)
            {
                for (int k = 0; k < placement.RowCount; k++)
                {
                    NotebookRow row = placement.Block.Rows[placement.FromRow + k];
                    int r = placement.Row + k;
                    if (r >= lines) break;

                    int rowY = NotebookKit.HeadHeight + r * NotebookKit.Pitch;

                    if (row.HasBox)
                    {
                        bool ticked = row.State == NotebookStepState.Done;
                        Sprite boxSprite = ticked && _boxTicked != null ? _boxTicked : _box;
                        AddPiece(page, "Box", boxSprite,
                                 titleX + (NotebookKit.BoxLane - NotebookKit.BoxSize) / 2,
                                 rowY + NotebookKit.BaselineRow - NotebookKit.BoxSize + 1,
                                 NotebookKit.BoxSize, NotebookKit.BoxSize,
                                 ticked ? InkStrong : Ink);

                        if (row.State == NotebookStepState.Current)
                        {
                            AddPiece(page, "Current", _currentMark, NotebookKit.PadL + 2,
                                     rowY, 8, 8, GoldInk);
                        }
                    }

                    bool faint = row.State == NotebookStepState.Done;

                    if (row.HasIcon &&
                        row.IconId.StartsWith(NotebookContent.PhotoGridPrefix, StringComparison.Ordinal))
                    {
                        // A row of the album's Polaroids: every card and its caption once, from the block's
                        // first line; the block's other lines are the room they stand in.
                        if (!row.Continuation) DrawPolaroidRow(page, row.IconId, titleX, rowY, cols);
                        continue;
                    }

                    if (row.HasIcon)
                    {
                        // A pictured block (the Gear page): the picture once, beside its first line, and
                        // every line of the block indented past it.
                        if (!row.Continuation) DrawIcon(page, row.IconId, row.Text, titleX, rowY, faint);
                        int lane = NotebookLayout.IconLaneCells * NotebookKit.CellWidth;
                        AddText(page, row.Text, titleX + lane, rowY, titleW - lane, faint ? InkFaint : Ink);
                        continue;
                    }

                    bool wide = row.Wide;
                    AddText(page, row.Text,
                            wide ? titleX : textX,
                            rowY,
                            wide ? titleW : textW,
                            faint ? InkFaint : Ink);
                }

                if (placement.Block.Archived && _stampDone != null && placement.FromRow == 0)
                {
                    AddPiece(page, "Stamp", _stampDone, textX,
                             NotebookKit.HeadHeight + placement.Row * NotebookKit.Pitch, 25, 10, GoldInk);
                }
            }
        }

        /// <summary>The name of a drawn picture, and of the paper placeholder drawn where an id has none —
        /// what a test looks for.</summary>
        public const string IconPieceName = "GearIcon";
        public const string IconPlaceholderName = "GearIconPlaceholder";

        /// <summary>
        /// One picture beside a pictured block's first line: the id's icon from Core's
        /// <see cref="IconRegistry"/>, square and aspect-kept, or — where the id has none yet — a tidy
        /// paper placeholder (a ruled frame with the item's initial in faint pencil), never a blank and
        /// never a missing-texture square.
        /// </summary>
        private void DrawIcon(RectTransform page, string iconId, string name, int x, int rowY, bool faint)
        {
            int size = NotebookLayout.IconSize;
            int y = rowY - 2;   // two ruled lines tall, clear of the second line's rule
            Sprite icon = IconRegistry.Get(iconId);

            if (icon != null)
            {
                RectTransform piece = AddPiece(page, IconPieceName, icon, x, y, size, size, Ink);
                var image = piece.GetComponent<Image>();
                image.preserveAspect = true;
                if (faint) image.color = FaintPicture;
                return;
            }

            RectTransform slot = AddPiece(page, IconPlaceholderName, null, x, y, size, size, PaperInk);
            AddPiece(slot, "Edge", null, 0, 0, size, 1, RuleInk);
            AddPiece(slot, "Edge", null, 0, size - 1, size, 1, RuleInk);
            AddPiece(slot, "Edge", null, 0, 0, 1, size, RuleInk);
            AddPiece(slot, "Edge", null, size - 1, 0, 1, size, RuleInk);
            if (!string.IsNullOrEmpty(name))
                AddText(slot, name.Substring(0, 1).ToUpperInvariant(), 0, (size - NotebookKit.CellHeight) / 2 + 1,
                        size, InkFaint, TextAnchor.UpperCenter);
        }

        private static readonly Color FaintPicture = new Color(1f, 1f, 1f, 0.4f);

        // ---- the album's little Polaroids (owner 2026-11-26) --------------------------------------------

        /// <summary>The names of a Polaroid's card and of the picture inside it — what a test looks for.</summary>
        public const string PolaroidPieceName = "PhotoPolaroid";
        public const string PolaroidPicturePieceName = "PhotoPolaroidPicture";

        private readonly Dictionary<string, NotebookPhotoEntry> _photoBySource =
            new Dictionary<string, NotebookPhotoEntry>();

        // One texture per picture, made the first time its page is drawn and kept while the thumbnail is
        // the same string: a page turn never re-decodes.
        private readonly Dictionary<int, PolaroidPicture> _polaroids = new Dictionary<int, PolaroidPicture>();

        private sealed class PolaroidPicture
        {
            public string Thumbnail;
            public Texture2D Texture;
            public Sprite Sprite;
        }

        private void NotePhotos(IReadOnlyList<NotebookPhotoEntry> photos)
        {
            _photoBySource.Clear();
            if (photos == null) return;
            for (int i = 0; i < photos.Count; i++)
                _photoBySource[NotebookContent.PhotoSourcePrefix +
                               photos[i].Number.ToString(System.Globalization.CultureInfo.InvariantCulture)] = photos[i];
        }

        /// <summary>The name of a caption line under a Polaroid — what a test looks for.</summary>
        public const string PolaroidCaptionPieceName = "PhotoPolaroidCaption";

        /// <summary>The name of the line written on a Polaroid's strip — what a test looks for.</summary>
        public const string PolaroidCardCaptionPieceName = "PhotoPolaroidCardCaption";

        private bool TryPhoto(int number, out NotebookPhotoEntry photo) =>
            _photoBySource.TryGetValue(
                NotebookContent.PhotoSourcePrefix + number.ToString(System.Globalization.CultureInfo.InvariantCulture),
                out photo);

        /// <summary>
        /// One row of the album: each card straight (never tilted: a turned card would be mixels) and centred
        /// in its slot of <see cref="NotebookPhotoGrid"/>, its first caption line written on its strip and the
        /// day and place under it, all on whole pixels, clear of the card's edges, words never broken.
        /// </summary>
        private void DrawPolaroidRow(RectTransform page, string iconId, int titleX, int rowY, int cols)
        {
            List<int> numbers = NotebookContent.PhotoGridNumbers(iconId);
            for (int k = 0; k < numbers.Count; k++)
            {
                if (!TryPhoto(numbers[k], out NotebookPhotoEntry photo) || !photo.HasPolaroid) continue;
                NotebookPhotoGrid grid = NotebookPhotoGrid.For(photo.Style, cols);
                int slotX = titleX + k * grid.SlotWidthPx;
                RectTransform card = DrawPolaroid(page, photo, slotX + (grid.SlotWidthPx - photo.Style.WidthPx) / 2, rowY);

                // Written on the strip, as people write on a Polaroid: dark ink, centred, whole words only.
                string onCard = NotebookPhotoGrid.OnCardCaption(photo);
                if (onCard.Length > 0)
                {
                    int textW = onCard.Length * NotebookKit.CellWidth - 1;
                    Text t = AddText(card, onCard, (photo.Style.WidthPx - textW) / 2, photo.Style.OnCardTextY,
                                     textW, InkStrong);
                    if (t != null) t.gameObject.name = PolaroidCardCaptionPieceName;
                }

                // Under the card, clear of its edge by the style's gap.
                List<string> caption = grid.CaptionLines(photo);
                for (int i = 0; i < caption.Count; i++)
                {
                    int textW = caption[i].Length * NotebookKit.CellWidth - 1;
                    int x = slotX + System.Math.Max(0, (grid.SlotWidthPx - textW) / 2);
                    Text t = AddText(page, caption[i], x, rowY + photo.Style.UnderTextY + i * NotebookKit.Pitch,
                                     System.Math.Max(textW, 1), Ink);
                    if (t != null) t.gameObject.name = PolaroidCaptionPieceName;
                }
            }
        }

        /// <summary>
        /// One little Polaroid: the white card at the def's size, and inside it at (border, border) the stored
        /// thumbnail, one kit pixel per thumbnail pixel, point filtered (no mixels). A thumbnail that is
        /// missing draws the card alone.
        /// </summary>
        private RectTransform DrawPolaroid(RectTransform page, in NotebookPhotoEntry photo, int x, int rowY)
        {
            NotebookPolaroidStyle s = photo.Style;
            RectTransform card = AddPiece(page, PolaroidPieceName, null, x, rowY, s.WidthPx, s.HeightPx, s.FrameColour);
            Sprite picture = PolaroidSprite(photo.Number, photo.Thumbnail, out int w, out int h);
            if (picture == null) return card;
            int innerW = s.WidthPx - 2 * s.BorderPx;
            int innerH = s.HeightPx - s.BorderPx - s.BottomBorderPx;
            AddPiece(card, PolaroidPicturePieceName, picture, s.BorderPx, s.BorderPx,
                     Mathf.Min(w, innerW), Mathf.Min(h, innerH), Color.white);
            return card;
        }

        private Sprite PolaroidSprite(int number, string thumbnail, out int width, out int height)
        {
            width = height = 0;
            if (string.IsNullOrEmpty(thumbnail)) return null;
            if (_polaroids.TryGetValue(number, out PolaroidPicture held) && held.Thumbnail == thumbnail &&
                held.Sprite != null)
            {
                width = held.Texture.width;
                height = held.Texture.height;
                return held.Sprite;
            }
            Color32[] pixels = PhotoThumbnail.Decode(thumbnail, out width, out height);
            if (pixels == null) return null;
            if (held != null) Release(held);

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave,
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0f, 1f), 1f);
            sprite.hideFlags = HideFlags.DontSave;
            _polaroids[number] = new PolaroidPicture { Thumbnail = thumbnail, Texture = texture, Sprite = sprite };
            return sprite;
        }

        private void ReleasePolaroids()
        {
            foreach (PolaroidPicture p in _polaroids.Values) Release(p);
            _polaroids.Clear();
        }

        private static void Release(PolaroidPicture p)
        {
            if (p == null) return;
            if (p.Sprite != null) DestroyAsset(p.Sprite);
            if (p.Texture != null) DestroyAsset(p.Texture);
        }

        private static void DestroyAsset(UnityEngine.Object o)
        {
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }

        private void DrawTabs(int x, int y)
        {
            for (int i = 0; i < _tabs.Count && i < NotebookKit.MaxTabs; i++)
            {
                int tabY = y + NotebookKit.TabTop + i * (NotebookKit.TabHeight + NotebookKit.TabGap);

                // ⚠ TabChipWidth, not TabCol: the kit's chip is "the tab column plus the 9 px it
                // stands proud of the fore-edge", and those 9 px are exactly what a five-character
                // label needs — ChipChars × CellWidth = 25 px against TabCol's 22 px lane. Drawn at
                // TabCol, TASKS overflowed its own chip (found on the 2026-08-20 eyeball proofs).
                // The selected stub is the kit's "on" state: pulled out, inked edge, lit top row. A
                // tint alone cannot carry it: a baked chip draws white, so the gold never showed.
                bool on = i == TabIndex;
                RectTransform chip = AddPiece(_bookRect, "Tab", _tab, on ? x + NotebookKit.TabPull : x, tabY,
                                              NotebookKit.TabChipWidth, NotebookKit.TabHeight,
                                              on ? GoldInk : TabInk);
                if (on) DrawTabOn(chip);

                // The chip clips at the kit's cap, applied here rather than at the model, so the full
                // label stays readable to anything that wants it.
                string label = _tabs[i].Label ?? "";
                if (label.Length > NotebookKit.ChipChars) label = label.Substring(0, NotebookKit.ChipChars);

                AddText(chip, label, NotebookKit.TabPad, NotebookKit.TabPad - 1,
                        NotebookKit.TabChipWidth - 2 * NotebookKit.TabPad,
                        i == TabIndex ? InkStrong : Ink);
            }

            if (_ribbon != null && _tabs.Count > 0)
            {
                AddPiece(_bookRect, "Ribbon", _ribbon, x - NotebookKit.RibbonWidth - 1, y, 5, 26, GoldInk);
            }
        }

        /// <summary>The "on" stub's ink, drawn over the card in the rig's order: an ink line down the
        /// end nearest the page and along the top, and a paper-lit row under the top line. Its outer
        /// end takes the gold band, the one warm accent the shared palette keeps for the selected stub.</summary>
        private void DrawTabOn(RectTransform chip)
        {
            int w = NotebookKit.TabChipWidth, h = NotebookKit.TabHeight;
            AddPiece(chip, "TabOnGold", null, w - NotebookKit.TabPull, 0, NotebookKit.TabPull, h, GoldInk);
            AddPiece(chip, "TabOnEdge", null, 0, 0, NotebookKit.Edge, h, InkStrong);
            AddPiece(chip, "TabOnTop", null, 0, 0, w, NotebookKit.Edge, InkStrong);
            AddPiece(chip, "TabOnLit", null, NotebookKit.Edge, NotebookKit.Edge,
                     w - NotebookKit.Edge - NotebookKit.TabPull, NotebookKit.Edge, PaperInk);
        }

        private void DrawPageMarks(int x, int y, int pageW, int pageH)
        {
            if (HasPrevSpread)
                AddPiece(_bookRect, "Prev", _markPrev, x + NotebookKit.PadL, y + pageH - 8, 5, 7, InkFaint);

            if (HasNextSpread)
                AddPiece(_bookRect, "Next", _markNext,
                         x + 2 * pageW + NotebookKit.Gutter - NotebookKit.PadR - 5, y + pageH - 8, 5, 7, InkFaint);
        }

        // ---- the purse ----------------------------------------------------------------------------------

        /// <summary>
        /// Take the balance from the wallet, if there is one. Called on open so the book is right the
        /// moment it is held up, whatever happened while it was shut.
        ///
        /// <para><see cref="IWallet"/> is OPTIONAL — the greybox and EditMode both run without one, and
        /// <c>GameServices.Ready</c> deliberately does not require it. With no wallet the last
        /// <see cref="MoneyChanged"/> stands; with neither, the purse says so rather than lettering a
        /// confident zero she has not earned.</para>
        /// </summary>
        private void ReadWallet()
        {
            IWallet wallet = GameServices.Wallet;
            if (wallet == null) return;

            _money = wallet.Money;
            _moneyKnown = true;
        }

        /// <summary>
        /// The authoritative balance, from anywhere — it carries the number itself, so this works where
        /// there is no wallet reference to ask.
        ///
        /// <para><b>Money going OUT clears the payout annotation.</b> "+₲48" beside a balance means
        /// "this is what the last sale brought in"; leaving it up after she has spent the money would
        /// make it a claim about a balance that no longer contains it.</para>
        /// </summary>
        /// <summary>Public so tests drive the same path the bus does (EditMode never runs OnEnable).</summary>
        public void OnMoneyChanged(MoneyChanged e)
        {
            _money = e.NewBalance;
            _moneyKnown = true;
            if (e.Delta < 0) _lastPayout = 0;
            RepaintPurse();
        }

        /// <summary>
        /// A sale. This is the payout flash the HUD band used to show, in its new home: the same number
        /// from the same signal, annotating the balance it just moved.
        ///
        /// <para><b>It is a note, not a two-second flash, and that is the point.</b> On the band the
        /// flash had to be brief because it was over the game; in the book it can simply be there when
        /// she next looks — which is how a player actually checks what a load of cod was worth. It
        /// stands until she spends.</para>
        /// </summary>
        /// <summary>Public so tests drive the same path the bus does.</summary>
        public void OnCatchSold(CatchSold e)
        {
            _lastPayout = e.TotalPaid > 0 ? e.TotalPaid : 0;
            ArmSale(_lastPayout);
            RepaintPurse();
        }

        /// <summary>
        /// What the head reads: the balance, and the last sale beside it when there was one. Public
        /// because it is the money readout now — the thing a test asserts and a proof screenshots —
        /// and reading it must not mean reflecting into the presenter.
        /// </summary>
        public string PurseLine()
        {
            string balance = _moneyKnown ? MoneyFormat.Balance(DisplayedMoney) : MoneyFormat.Currency + "--";
            // The payout note waits for the coins: while the balance is still climbing it is the climb
            // that says what the sale was worth, and the note is the receipt once it has landed.
            return _lastPayout > 0 && !_saleArmed ? balance + "   " + MoneyFormat.Payout(_lastPayout) : balance;
        }

        /// <summary>
        /// Re-letter the purse in place. Only the one string is touched — a sale must not re-flow the
        /// page under the player's eyes, and there is nothing else on the spread that money changes.
        /// Silent when the book is shut: the line is drawn fresh on the next open.
        /// </summary>
        private void RepaintPurse()
        {
            if (!IsOpen || _purseLabel == null) return;

            string line = PurseLine();
            if (_purseLabel.text != line) _purseLabel.text = line;
        }

        // ---- the moments ---------------------------------------------------------------------------------

        private JuiceSettings Juice => _juiceOverride ?? (GameServices.Config != null ? GameServices.Config.Juice : JuiceSettings.Default);

        /// <summary>Tests pin the knobs without a GameConfig asset; null returns to the live config.</summary>
        public void OverrideJuice(JuiceSettings? settings) => _juiceOverride = settings;

        /// <summary>The last landing's line in the register — what the left head letters (tests, proofs).</summary>
        public string RegisterLine => _registerLine;

        /// <summary>The weight readout right now, in whole grams (tests: the count-up, and where it landed).
        /// It is lettered by <see cref="WeightFormat.WriteGrams"/>: grams under a kilogram, else kg to one decimal.</summary>
        public int WeightGrams => _weight.Value;

        /// <summary>The weight readout's text right now ("40 g", "1.2 kg") — what the left head letters.</summary>
        public string WeightReadout => WeightText();

        /// <summary>The balance the purse letters right now: the true balance, or — for the length of a sale's
        /// coins and count-up — the balance she SEES climbing toward it.</summary>
        public int DisplayedMoney => _saleArmed ? _purse.Value : _money;

        /// <summary>A sale's coins and/or count-up are still playing (tests).</summary>
        public bool SaleAnimating => _saleArmed;

        /// <summary>
        /// A catch reached her hand (the rod's in-hand landing, or the shovel's lift — #803). The register
        /// keeps the line the toast says, so the book agrees with the screen when she next looks.
        /// </summary>
        public void OnCatchLanded(CatchLanded e)
        {
            _registerLine = LiftLine.For(e.Item);
            if (!IsOpen) return;
            EnsureRegisterLabels();
            RepaintRegister();
        }

        /// <summary>The register line as the head letters it: fitted to the cells the head has beside the
        /// weight readout, so it never runs across the gutter onto the facing leaf.</summary>
        public string RegisterShown =>
            NotebookLayout.FitLine(_registerLine, NotebookLayout.RegisterCols(_leftHeadW, RegisterWeightGrams));

        // A lettered readout always takes its room, even reading "0 g" (hence the floor of one gram).
        private int RegisterWeightGrams =>
            _weightLabel != null || _weight.Value > 0 || _weight.Running
                ? Mathf.Max(1, Mathf.Max(_weight.Value, _weightTargetGrams)) : 0;

        private void RepaintRegister()
        {
            if (_registerLabel == null) return;
            string shown = RegisterShown;
            if (_registerLabel.text != shown) _registerLabel.text = shown;
        }

        /// <summary>
        /// A landing or a dig strike carries the catch's weight: the readout counts up to it over
        /// <c>WeightCountUpSeconds</c> and pops on the last digit (§4.1). Shut book: the weight is simply set.
        /// </summary>
        public void OnMoment(JuiceMomentCue e)
        {
            if (e.Kind != JuiceMoment.Landing && e.Kind != JuiceMoment.DigStrike) return;
            // Whole grams, not tenths of a kg: a 40 g smelt is 0 tenths, which read "0.0 kg" (or nothing).
            int grams = WeightFormat.Grams(e.Strength);
            _weightTargetGrams = grams;
            JuiceSettings j = Juice;
            if (!IsOpen || !j.MomentsEnabled || j.WeightCountUpSeconds <= 0f)
            {
                _weight.Set(grams);
                _weightAnimating = false;
                if (IsOpen) { EnsureRegisterLabels(); RepaintWeight(1f); RepaintRegister(); }
                return;
            }
            _weight.Start(0, grams, j.WeightCountUpSeconds);
            EnsureRegisterLabels();
            _weightAnimating = true;
            RepaintWeight(1f);
            RepaintRegister();
        }

        /// <summary>The sale: arm the coins (crate → purse) and the balance's climb behind them (§4.2).
        /// The balance already moved (<c>MoneyChanged</c> lands before <c>CatchSold</c>), so the climb runs from
        /// the balance BEFORE the sale to the one she has. Shut book, or the moments off: nothing to play.</summary>
        private void ArmSale(int paid)
        {
            JuiceSettings j = Juice;
            if (!IsOpen || !j.MomentsEnabled || paid <= 0 || !_moneyKnown) { _saleArmed = false; return; }
            _saleFrom = _money - paid;
            _saleTo = _money;
            _purse.Set(_saleFrom);
            _saleClock = 0f;
            _coinsLanded = 0;
            _saleArmed = true;
            if (CoinCount(j) == 0) _purse.Start(_saleFrom, _saleTo, j.SaleCountUpSeconds);   // no coins: the climb starts now
        }

        private static int CoinCount(in JuiceSettings j) => j.CoinFlySeconds > 0f ? Mathf.Max(0, j.CoinFlyCount) : 0;

        private bool MomentsLive => _saleArmed || _weightAnimating;

        private void TickMomentsFrame()
        {
            if (!MomentsLive) return;   // the idle cost: two bools
            // UNSCALED: the landing's hit-stop dips Time.timeScale and the readout must keep counting through it.
            _momentTimer -= Time.unscaledDeltaTime;
            if (_momentTimer > 0f) return;
            float step = 1f / Mathf.Max(1f, Juice.MomentTickHz);
            _momentTimer = step;
            TickMoments(step);
        }

        /// <summary>Advance the page's moments by <paramref name="dt"/> UNSCALED seconds. Public for tests.</summary>
        public void TickMoments(float dt)
        {
            JuiceSettings j = Juice;

            if (_weightAnimating)
            {
                _weight.Tick(dt);
                bool popping = _weight.Popping(j.CountUpPopSeconds);
                RepaintWeight(popping ? _weight.PopScale(j.CountUpPopScale, j.CountUpPopSeconds) : 1f);
                if (!_weight.Running && !popping) _weightAnimating = false;
            }

            if (_saleArmed) TickSale(dt, in j);
        }

        private void TickSale(float dt, in JuiceSettings j)
        {
            _saleClock += Mathf.Max(0f, dt);
            int n = CoinCount(j);
            int coins = _coins != null ? Mathf.Min(n, _coins.Length) : 0;
            int landed = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (_saleClock - i * j.CoinFlyStaggerSeconds) / j.CoinFlySeconds;
                bool inFlight = t >= 0f && t < 1f;
                if (t >= 1f) landed++;
                if (i >= coins) continue;   // the pool is smaller than the count (rebuilt at the next open)
                Image coin = _coins[i];
                if (coin == null) continue;
                if (!inFlight) { if (coin.gameObject.activeSelf) coin.gameObject.SetActive(false); continue; }
                // A lob: the straight line from the register to the purse, lifted by a half-sine of arc pixels.
                float lift = Mathf.Sin(t * Mathf.PI) * j.CoinFlyArcPixels;
                Vector2 p = Vector2.LerpUnclamped(_coinFrom, _coinTo, t);
                coin.rectTransform.anchoredPosition = new Vector2(p.x, -p.y + lift);
                if (!coin.gameObject.activeSelf) coin.gameObject.SetActive(true);
            }

            // The climb starts when the FIRST coin lands and runs while the rest arrive; it pops on landing.
            if (landed > 0 && _coinsLanded == 0 && n > 0) _purse.Start(_saleFrom, _saleTo, j.SaleCountUpSeconds);
            _coinsLanded = landed;

            bool wasRunning = _purse.Running;
            _purse.Tick(dt);
            bool popping = _purse.Popping(j.CountUpPopSeconds);
            if (_purseLabel != null)
            {
                float pop = popping ? _purse.PopScale(j.CountUpPopScale, j.CountUpPopSeconds) : 1f;
                _purseLabel.rectTransform.localScale = new Vector3(pop, pop, 1f);
            }
            if (wasRunning || _purse.Running || _purse.Landed) RepaintPurse();

            bool coinsDone = landed >= n;
            bool climbDone = !_purse.Running && (_purse.Landed || _purse.SinceLanded >= 0f) && !popping;
            if (coinsDone && climbDone)
            {
                _saleArmed = false;
                RepaintPurse();   // the receipt: the true balance with the payout note beside it
            }
        }

        /// <summary>The LEFT leaf's head: the register (the lift line on the left, the weight on the right) —
        /// the strip the book has always printed blank, opposite the purse.</summary>
        private void DrawRegister(int x, int y, int pageW)
        {
            _leftHeadX = x + NotebookKit.PadL;
            _leftHeadY = y + 2;
            _leftHeadW = pageW - NotebookKit.PadL - NotebookKit.PadR;
            _registerLabel = null;
            _weightLabel = null;
            EnsureRegisterLabels();
        }

        /// <summary>Letter the register's two labels if they are not on the page yet (a landing with the book
        /// open letters them then; an empty register letters nothing).</summary>
        private void EnsureRegisterLabels()
        {
            if (_bookRect == null) return;
            if (_registerLabel == null && !string.IsNullOrEmpty(_registerLine))
                _registerLabel = AddText(_bookRect, RegisterShown, _leftHeadX, _leftHeadY, _leftHeadW, Ink, TextAnchor.UpperLeft);
            if (_weightLabel == null && (_weight.Value > 0 || _weight.Running))
                _weightLabel = AddText(_bookRect, WeightText(), _leftHeadX, _leftHeadY, _leftHeadW, InkStrong, TextAnchor.UpperRight);
        }

        private string WeightText()
        {
            WeightFormat.WriteGrams(_sb, _weight.Value);
            return _sb.ToString();
        }

        private void RepaintWeight(float scale)
        {
            if (!IsOpen || _weightLabel == null) return;
            string text = WeightText();
            if (_weightLabel.text != text) _weightLabel.text = text;
            // The pop is on the whole readout (the last digit is its right edge, where the anchor is).
            _weightLabel.rectTransform.localScale = new Vector3(scale, scale, 1f);
        }

        /// <summary>The pooled coins: <c>CoinFlyCount</c> small gold squares, built with the page and parked
        /// inactive. They leave the register's right edge and land on the purse's fore-edge.</summary>
        private void BuildCoins(int purseX, int y, int pageW)
        {
            int n = CoinCount(Juice);
            _coins = new Image[n];
            int w = pageW - NotebookKit.PadL - NotebookKit.PadR;
            _coinFrom = new Vector2(_leftHeadX + _leftHeadW - 8, y + 2 + 2);
            _coinTo = new Vector2(purseX + NotebookKit.PadL + w - 8, y + 2 + 2);
            for (int i = 0; i < n; i++)
            {
                RectTransform r = AddPiece(_bookRect, "Coin", null, (int)_coinFrom.x, (int)_coinFrom.y, 3, 3, GoldInk);
                r.gameObject.SetActive(false);
                _coins[i] = r.GetComponent<Image>();
            }
        }

        // ---- primitives ---------------------------------------------------------------------------------

        /// <summary>
        /// One piece. <paramref name="sprite"/> null draws the tinted rect instead — at the same rect,
        /// so an unbaked book has the right SHAPE and obviously the wrong surface.
        /// </summary>
        private RectTransform AddPiece(RectTransform parent, string name, Sprite sprite,
                                       int x, int y, int w, int h, Color fallbackTint)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);

            // Top-left origin, in kit pixels — the same frame the contract's rects are quoted in, so a
            // number can be read off the kit and typed straight in.
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, h);

            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = sprite != null ? Color.white : fallbackTint;
            image.raycastTarget = false;

            return rect;
        }

        private Text AddText(RectTransform parent, string content, int x, int y, int w, Color ink,
                             TextAnchor align = TextAnchor.UpperLeft)
        {
            if (string.IsNullOrEmpty(content)) return null;

            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, NotebookKit.CellHeight);

            var text = go.GetComponent<Text>();
            text.text = content;
            text.font = _face != null ? _face : FallbackFont();
            text.color = ink;
            text.alignment = align;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;

            // ⚠️ Only meaningful on the FALLBACK. A bitmap font ignores fontSize entirely — Unity's own
            // words are "font size and style overrides are only supported for dynamic fonts" — so the
            // kit's face sets at its baked pixel size and the whole book is scaled by Fit.Scale
            // instead. That is exactly what a pixel face wants; setting it here would be a no-op that
            // reads like a knob.
            text.fontSize = NotebookKit.GlyphHeight;
            return text;
        }

        private static Font FallbackFont()
        {
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return f;
        }

        private void EnsureCanvas()
        {
            if (_root != null) return;

            var canvasGo = new GameObject("NotebookCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);

            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            // Above the HUD and above a bubble: the book is held up in front of everything.
            _canvas.sortingOrder = 400;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;

            _canvasRect = canvasGo.GetComponent<RectTransform>();

            _root = new GameObject("Notebook", typeof(RectTransform));
            var rootRect = _root.GetComponent<RectTransform>();
            rootRect.SetParent(_canvasRect, false);
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            var book = new GameObject("Book", typeof(RectTransform));
            _bookRect = book.GetComponent<RectTransform>();
            _bookRect.SetParent(rootRect, false);
            _bookRect.anchorMin = new Vector2(0.5f, 0.5f);
            _bookRect.anchorMax = new Vector2(0.5f, 0.5f);
            _bookRect.pivot = new Vector2(0.5f, 0.5f);
            _bookRect.anchoredPosition = Vector2.zero;
        }

        // ---- the palette, which is the bubble kit's ------------------------------------------------------
        // Moved to NotebookInk so the corner quest note (QuestPanelPresenter) is drawn in the SAME hand
        // rather than in a second copy of it. These aliases keep the drawing above reading as it did.

        private static readonly Color CoverInk = NotebookInk.Cover;
        private static readonly Color PaperInk = NotebookInk.Paper;
        private static readonly Color RuleInk = NotebookInk.Rule;
        private static readonly Color Ink = NotebookInk.Ink;
        private static readonly Color InkStrong = NotebookInk.InkStrong;
        private static readonly Color InkFaint = NotebookInk.InkFaint;
        private static readonly Color GoldInk = NotebookInk.Gold;
        private static readonly Color TabInk = NotebookInk.Tab;
    }
}
