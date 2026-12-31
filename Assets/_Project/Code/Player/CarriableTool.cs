using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Art;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// <b>A tool lying in the world that you pick up, carry and put back down</b> — the owner's ruling
    /// made physical: "currently the player always has a rod available to use; this should be a carried
    /// item like any item", and "they should need a shovel to dig clams".
    ///
    /// <para><b>This is the fuel can's twin, and that is the whole design.</b> It implements the same two
    /// Core contracts (<see cref="ICarriable"/> to be held, <see cref="IInteractable"/> to answer the
    /// press), reports the same two rungs (<see cref="InteractPriority.Portable"/> on the ground,
    /// <see cref="InteractPriority.Held"/> in your hands), and closes the same loop with no mode flag: the
    /// resolver picks the held thing over the loose thing, so E means "put it down" while carrying and
    /// "pick it up" while not. Nothing here is a new mechanism — a second implementor is exactly what the
    /// carry seam was extracted for.</para>
    ///
    /// <para><b>What a tool does that a fuel can does not: it makes a gate somewhere else true.</b>
    /// Digging asks "is <c>tool.shovel</c> in the fisher's hands"; casting asks the same of
    /// <c>tool.rod</c>. Both askers live in <c>HiddenHarbours.Fishing</c>, which cannot see this class at
    /// all — they ask <see cref="CarriedItem.InHand"/> through Core (rule 4). <b>This component therefore
    /// has no idea what it enables</b>, and must not learn: a shovel that knew about clams would be the
    /// coupling the seam exists to prevent.</para>
    ///
    /// <para><b>⚠️ The priority inversion this created, and where it is answered.</b> A held tool reports
    /// <c>Held</c> (20) and a clam hole is a fixture (0) — so with the shovel in hand E would mean "put
    /// the shovel down" while standing on the very hole you meant to dig, and digging would be
    /// IMPOSSIBLE. The answer is not here and not a special case: the hole reports
    /// <see cref="InteractPriority.ToolTarget"/> (30), because using the thing you are holding on the
    /// thing in front of you is more specific than putting it down. Put-down is what you get by stepping
    /// away, which is legible and is what a person does.</para>
    ///
    /// <para><b>Non-directional art, deliberately, for now.</b> <see cref="BakedFacings"/> is 0 — the
    /// documented "no directional art" answer — so <see cref="ShowFacing"/> is a no-op and the tool draws
    /// the one sprite the builder wired at every heading. The rod and shovel each have a committed 32 px
    /// gear sprite; the DIRECTIONAL kits (<c>shovelIsoRig.js</c>, a carried-rod stance) are art-pipeline's
    /// and land later without touching this file: this class already asks the Def and the carrier for
    /// everything a directional version would need.</para>
    ///
    /// <para><b>No persistence.</b> A tool set down is SESSION-LOCAL, the same honest half-measure the
    /// fuel can ships with — world-placed persistence is net-new save schema and its own ADR
    /// (<c>diegetic-ui-and-inventory.md</c> §4.3). A tool put down therefore lives until the scene does.
    /// The one exception is a rack with memory (save v25, <see cref="StowageRack"/>): a tool with an
    /// authored id put away in one is kept there across saves, as the same object.</para>
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Hidden Harbours/Carriable Tool")]
    public sealed class CarriableTool : MonoBehaviour, IInteractable, ICarriable, ICarryAnchored, IRodFishingEquipment,
                                        IRodPartsEquipment, IHandsNeeded, IMultiActionInteractable, IHandAct, IDeckSetDownItem,
                                        ILaidFlatItem, ISavedCarriable
    {
        [Header("What it is (content is data — rule 2)")]
        [Tooltip("The tool this object IS. Null makes the object inert rather than universally " +
                 "liftable — an unbuilt thing should do nothing, never everything.")]
        [SerializeField] private ToolDef _tool;

        [Header("Wiring (auto-resolved off this object if empty)")]
        [Tooltip("What it looks like on the ground and in the hand. Wired by the builder that stands the " +
                 "tool in the world (the clam hole's arrangement), not carried on the Def.")]
        [SerializeField] private SpriteRenderer _renderer;

        [Header("Reach (rule 6 — a tunable, not a literal)")]
        [Tooltip("How close (m) the on-foot fisher must be to pick this up. Matches the fuel can's reach: " +
                 "you bend for a tool you are standing over, not one across the wharf.")]
        [SerializeField, Min(0f)] private float _reachMeters = 1.5f;

        [Tooltip("Stable INSTANCE id — the resolver's last tie-break and what the art highlight matches " +
                 "on. ⚠️ Must be unique among live registrants; left empty a unique one is derived from " +
                 "the tool id and this instance. NOT the same thing as the tool id (see DefId).")]
        [SerializeField] private string _id;

        // In your hands is in reach BY DEFINITION — the fuel can's constant, for the fuel can's reason: no
        // hip-offset tuning may ever push a held tool outside its own pick-up reach and strand it there.
        private const float HeldReachMeters = 4f;

        private CarryHands _hands;      // cached — Priority reads IsCarried EVERY FRAME (rule 7)
        private YSortSprite _ySort;
        private string _resolvedId;

        /// <summary>The Def this tool draws its identity from.</summary>
        public ToolDef Tool => _tool != null && _tool.PurchasedSetup != null && PlayerGear.Owns(_tool.GearId)
            ? _tool.PurchasedSetup : _tool;
        public bool IsFishingRod => _tool != null && _tool.IsFishingRod;
        public RodFishingProfile RodFishing => _tool != null ? Tool.RodFishing : RodFishingProfile.Default;

        // ---- IRodPartsEquipment: the fit is keyed by the tool id (this player's deep rod) ----------
        public string RodKey => _tool != null ? Tool.Id : null;
        public RodBlankDef RodBlank => _tool != null ? Tool.RodBlank : null;
        public FishingLineDef DefaultLine => _tool != null ? Tool.DefaultLine : null;
        public FishingReelDef DefaultReel => _tool != null ? Tool.DefaultReel : null;

        // ---- ICarriable -----------------------------------------------------------------------------

        /// <summary>The KIND — <c>tool.shovel</c>. What a gate matches on, shared by every shovel there
        /// will ever be. Deliberately not <see cref="Id"/>; see <see cref="ICarriable.DefId"/>.</summary>
        public string DefId => _tool != null ? _tool.Id : null;

        /// <summary>Every tool is light enough to lift — that is what makes it a tool rather than a
        /// fixture. A missing Def is NOT carriable: an unbuilt object should be inert.</summary>
        public bool IsCarriable => _tool != null;

        /// <summary>How many hands it takes — the Def's <see cref="ToolDef.HandsNeeded"/>, one when there
        /// is no Def.</summary>
        public int HandsNeeded => _tool != null ? _tool.HandsNeeded : 1;

        // ---- ICarryAnchored -------------------------------------------------------------------------

        /// <summary>
        /// Which hand-prop row holds this tool — <b>the Def's, never this class's</b>. The rod says
        /// <c>rodTrail</c>; the shovel says nothing, because the rig bakes no spade row and an empty key
        /// is the documented "keep the carrier's own offset" answer.
        ///
        /// <para>It comes off <see cref="ToolDef"/> rather than being switched on <see cref="DefId"/>
        /// here for the reason rule 2 exists: the day the art lane bakes a shovel row, the owner fills a
        /// field in an asset and nothing recompiles. A <c>switch</c> on the tool id would have made that
        /// a code change, and would have put a fact about an art drop inside a gameplay component.</para>
        /// </summary>
        public string HandPropKey => _tool != null ? _tool.HandPropKey : null;

        /// <inheritdoc/>
        public Transform Transform => transform;

        /// <summary>0 — no directional art yet (see the class remarks). The documented null-safe answer,
        /// which <c>CarryMath.BakedFacingIndex</c> resolves to cell 0 rather than dividing by.</summary>
        public int BakedFacings => 0;

        /// <summary>A no-op while the art is non-directional. Kept honest rather than removed: when the
        /// tool rigs bake, this is the one method that changes and the carrier does not.</summary>
        public void ShowFacing(int facingIndex) { }

        /// <summary>Draw at the sorting slot the CARRIER computed, inside the band it already occupies
        /// (ADR 0032). No order is authored here and none is stored — the deck rider's arrangement.</summary>
        public void RideSortingBand(int sortingLayerId, int sortingOrder)
        {
            ResolveRenderer();
            if (_renderer == null) return;
            _renderer.sortingLayerID = sortingLayerId;
            _renderer.sortingOrder = sortingOrder;
        }

        /// <summary>Lifted: remember whose hands, and stand this object's own Y-sort down so the two do
        /// not fight over the renderer.</summary>
        public void OnLifted(ICarrier carrier)
        {
            LayBearing = IsLaidFlat ? _layBearing : float.NaN;
            // Narrowed for the press path's TryPickUp/TryPlace, which are the carrier's own verbs and not
            // on the read-only Core contract — the same arrangement, for the same reason, as the fuel can.
            _hands = carrier as CarryHands;
            _deck = null;
            StandUp();
            ResolveYSort();
            if (_ySort != null) _ySort.enabled = false;
            // In his hands = in no container: the save row goes on ANY lift, not only a rack's TryTake.
            StowageRack.ForgetStored(this);
        }

        /// <summary>Back on the ground at its final position: hand Y-sorting back, which is what re-sorts
        /// it for where it now stands.</summary>
        public void OnPlaced()
        {
            _deck = null;
            StandUp();   // a rack or a holder shows the held look; a ground set-down lies flat after this
            ResolveYSort();
            if (_ySort != null) _ySort.enabled = true;
            SetDrawnElsewhere(false);   // a tool on the ground is drawn: nothing else is drawing it
        }

        /// <summary>
        /// <b>Held out of the picture while something else draws this very tool in her hands.</b> The fight
        /// draws its own rod for the cast and the fight (ADR 0053 D5); the gear rod left drawn at her hip
        /// beside it was a second, floating rod. The carrier states it every frame and never latches it.
        /// By <see cref="Renderer.forceRenderingOff"/>, never <c>enabled</c>, so no other writer's enable is
        /// overwritten; given back on <see cref="OnPlaced"/>.
        /// </summary>
        public void SetDrawnElsewhere(bool drawnElsewhere)
        {
            ResolveRenderer();
            if (_renderer == null) return;
            if (_renderer.forceRenderingOff != drawnElsewhere)
                _renderer.forceRenderingOff = drawnElsewhere;
            // ⚠️ forceRenderingOff hides the sprite but not its sun shadow: SpriteShadow keys off the
            // caster's ENABLED, so a hidden gear rod kept throwing its silhouette on the ground and the
            // water beside the figure that is really holding it. Quiet goes with the hide, both ways.
            if (_shadow == null) _shadow = _renderer.GetComponent<SpriteShadow>();
            if (_shadow != null && _shadow.Quiet != drawnElsewhere) _shadow.Quiet = drawnElsewhere;
        }

        private SpriteShadow _shadow;   // the hidden sprite's sun caster, if the installer gave it one

        // ---- set down on a boat's deck (IDeckSetDownItem) -------------------------------------------

        private IDeckSetDown _deck;   // the deck it stands on, or null

        /// <summary>True while this tool stands on a boat's deck.</summary>
        public bool OnDeck => DeckSetDownItems.Live(_deck) != null;

        /// <inheritdoc/>
        public SpriteRenderer DeckRenderer { get { ResolveRenderer(); return _renderer; } }

        /// <summary>The deck holds it now: its Y-sort stands down (the deck writes the order), it is drawn as
        /// its sprite, and its sun shadow goes quiet (that shadow is cast for level ground, not a rocking deck).</summary>
        public void OnSetDownOnDeck(IDeckSetDown deck)
        {
            _deck = deck;
            ResolveYSort();
            if (_ySort != null) _ySort.enabled = false;
            SetDrawnElsewhere(false);
            if (_shadow != null) _shadow.Quiet = true;
        }

        /// <summary>The tool lies flat on the deck at the cell nearest the heading the deck states (the hull's
        /// plus the bearing it was set down at), so it turns with her one step at a time; the renderer is
        /// written only when the cell changes. With no laid picture it keeps today's look.</summary>
        public void ShowDeckHeading(float compassDegrees)
        {
            ShowFacing(CarryMath.BakedFacingIndex(compassDegrees, BakedFacings));
            LayFlat(compassDegrees);
        }

        // ---- lying flat when set down (ILaidFlatItem) -------------------------------------------------

        private float _layBearing;

        /// <summary>The way it lay before he took it up (compass), NaN when it stood.</summary>
        internal float LayBearing { get; private set; } = float.NaN;

        private readonly LaidFlatSprite _laid = new LaidFlatSprite();

        /// <summary>True while the tool is drawn lying flat (set down on the ground or a deck).</summary>
        public bool IsLaidFlat => _laid.IsLaid;

        /// <summary>The laid cell drawn (0..7, clockwise from north), or -1 while not lying flat.</summary>
        public int LaidCell => _laid.Cell;

        /// <summary>Lie flat toward <paramref name="compassDegrees"/>: the tool's laid picture
        /// (<see cref="LaidToolDef"/>, found by <see cref="DefId"/>) at the nearest of its eight bearings. A tool
        /// lies at ground height, so its upright sun shadow goes quiet while it lies there.</summary>
        public void LayFlat(float compassDegrees)
        {
            ResolveRenderer();
            if (!_laid.Show(_renderer, LaidToolDef.Find(DefId, LaidToolContents.Any), compassDegrees)) return;
            _layBearing = compassDegrees;
            if (_shadow == null && _renderer != null) _shadow = _renderer.GetComponent<SpriteShadow>();
            if (_shadow != null) _shadow.Quiet = true;
        }

        /// <summary>Back to the held look (lifted, or put in a rack).</summary>
        private void StandUp()
        {
            if (!_laid.IsLaid) return;
            ResolveRenderer();
            _laid.Restore(_renderer);
            if (_shadow != null && _renderer != null && !_renderer.forceRenderingOff) _shadow.Quiet = false;
        }

        // ---- IInteractable --------------------------------------------------------------------------

        /// <inheritdoc/>
        public string Id => _resolvedId ??= ResolveId();

        /// <inheritdoc/>
        public Vector2 WorldPosition => DeckSetDownItems.WorldPosition(_deck, this, transform);

        /// <inheritdoc/>
        public float ReachMeters => IsCarried ? HeldReachMeters : _reachMeters;

        /// <summary>Held outranks loose — the two rungs that close the pick-up/put-down loop with no mode
        /// flag. ⚠️ It does NOT outrank a work-site the held tool operates; see the class remarks on the
        /// inversion and <see cref="InteractPriority.ToolTarget"/>.</summary>
        public int Priority => IsCarried ? InteractPriority.Held : LooseRung();

        /// <summary>On your own two feet and on a boat's deck: set down aboard, the tool rides the hull at its
        /// deck spot (<see cref="IDeckSetDown"/>) and is picked up again from the deck or the wharf beside her.</summary>
        public InteractContext Contexts => InteractContext.OnFoot | InteractContext.OnDeck;

        /// <inheritdoc/>
        public bool RequiresFacing => false;

        /// <summary>Always available — a refusal is something the press EARNS a sentence for (P5), not a
        /// reason to vanish from the resolver.</summary>
        public bool IsAvailable => true;

        /// <summary>
        /// "Pick up the shovel" / "Set the shovel down" — the same two states <see cref="Priority"/> and
        /// <see cref="Interact"/> are derived from, so the words, the rung and the action can never
        /// disagree.
        ///
        /// <para><b>⚠ Cached, because this is read on the offer path, not on the press.</b>
        /// <c>InteractVerb</c> asks for a label every frame it has a candidate, and an interpolated string
        /// built there would be one allocation per frame for as long as the player stands near a pail —
        /// exactly the per-frame garbage rule 7 rules out. The two lines are built ONCE and rebuilt only if
        /// the display name they were made from changes (a def swapped in by <c>Configure</c> after
        /// Awake), which is the only way they can go stale.</para>
        /// </summary>
        public string VerbLabel
        {
            get
            {
                string what = _tool != null && !string.IsNullOrEmpty(Tool.DisplayName) ? Tool.DisplayName : "it";
                if (!string.Equals(what, _labelledWhat, System.StringComparison.Ordinal))
                {
                    _labelledWhat = what;
                    _pickUpLabel = "Pick up the " + what;
                    _setDownLabel = "Set the " + what + " down";
                }
                return IsCarried ? _setDownLabel : _pickUpLabel;
            }
        }

        // The label pair above, and the display name they were built from. Never read outside VerbLabel.
        private string _labelledWhat, _pickUpLabel, _setDownLabel;

        /// <summary>True while this is in EITHER of the fisher's hands. Derived from the hands, never
        /// stored — a second copy of "am I carried" is a copy that can disagree.
        ///
        /// <para>⚠️ Asked through <see cref="CarriedItem.IsHeld"/> rather than
        /// <c>ReferenceEquals(_hands.Carried, this)</c>: that was right while there was one slot, and now
        /// there are two it silently answers "no" for the off hand — so a rod carried alongside a pail
        /// would report itself loose, drop to <see cref="InteractPriority.Portable"/>, and E would offer
        /// to pick up the thing already in your hand.</para></summary>
        public bool IsCarried => CarriedItem.IsHeld(_hands, this);

        /// <summary>The press: lift it if it is on the ground, set it down if it is in your hands.</summary>
        public void Interact(in InteractActor actor)
        {
            ResolveHands();
            if (_hands == null)
            {
                EventBus.Publish(new DevNotice("No one here to pick that up."));
                return;
            }

            bool wasCarried = IsCarried;
            // Asked BEFORE the set-down empties a hand: a full pair beside something loose is the case the
            // line has to explain.
            bool handsFull = wasCarried && CarryRung.HandsFullBesideLooseThing(_hands, actor);
            CarryRefusal refusal = wasCarried ? _hands.TryPlace(this, actor.Context == InteractContext.OnDeck) : _hands.TryPickUp(this);

            if (refusal != CarryRefusal.None)
            {
                EventBus.Publish(new DevNotice(CarryMath.Message(refusal)));
                return;
            }

            string what = _tool != null && !string.IsNullOrEmpty(Tool.DisplayName) ? Tool.DisplayName : "it";
            EventBus.Publish(new DevNotice(wasCarried ? CarryMath.SetDownLine(what, handsFull)
                                                      : $"You pick up the {what}."));
        }

        // ---- which of two held things to set down (the choice list) -------------------------------

        /// <summary>Two rows with both hands full (this one's set-down, then the other held thing's), else
        /// one. Read on the per-frame list build: allocation-free.</summary>
        public int ActionCount
        {
            get { ResolveHands(); return HeldPair.ActionCount(_hands, this, Priority); }
        }

        /// <inheritdoc/>
        public string ActionLabel(int index)
        {
            ResolveHands();
            return index == 1 && HeldPair.OtherSetDown(_hands, this) is IInteractable other ? other.VerbLabel : VerbLabel;
        }

        /// <inheritdoc/>
        public bool ActionAvailable(int index) => true;

        /// <summary>Row 0 is this thing's own press; row 1 is the other held thing's own press.</summary>
        bool IHandAct.TryHandReach(in InteractActor actor, int action, out HandReach reach)
        {
            ResolveHands();
            reach = default;
            ICarriable what = action == 1 ? HeldPair.OtherSetDown(_hands, this) as ICarriable : this;
            return _hands != null && _hands.TryReachFor(what, actor.Context == InteractContext.OnDeck, out reach);
        }

        public void Interact(in InteractActor actor, int index)
        {
            ResolveHands();
            if (index == 1 && HeldPair.OtherSetDown(_hands, this) is IInteractable other) other.Interact(actor);
            else Interact(actor);
        }
        // ---- registration ---------------------------------------------------------------------------

        private void OnEnable() => RefreshRegistration();

        private void OnDisable() => Interactables.Unregister(this);

        // ---- the save (v30): found again by its authored id -----------------------------------------

        private void Awake() => SavedCarriableLife.Join(this, gameObject);

        private void OnDestroy() => SavedCarriables.Unregister(this);

        /// <inheritdoc/>
        public string SaveInstanceId => string.IsNullOrEmpty(_id) ? null : _id;

        /// <inheritdoc/>
        public bool AwayFromItsSpot => IsCarried || OnDeck || (_hands != null && ReferenceEquals(_hands.Slung, this));

        /// <summary>A tool holds nothing.</summary>
        public void SaveContents(System.Collections.Generic.List<HeldCatchDto> catchRows, out float litres)
        {
            catchRows?.Clear();
            litres = 0f;
        }

        /// <summary>A tool holds nothing.</summary>
        public void LoadContents(System.Collections.Generic.IReadOnlyList<HeldCatchDto> catchRows, float litres) { }

        // A remembered tool whose scene loads after its rack bound walks back into that rack (save v25):
        // on Start, not OnEnable, so it is never switched off in the middle of its own activation.
        private void Start()
        {
            if (!StowageRack.ReturnIfStored(this)) LieWhereItStarts();
        }

        // One that has stood in the world since the start lies there as it does once set down, so its first pick-up
        // looks like every other. Not one in a hand, in a rack, on a deck, or already laid back by the save.
        private void LieWhereItStarts()
        {
            if (!HasAuthoredId || IsLaidFlat || AwayFromItsSpot || StowageRack.InAnyRack(this)) return;
            LaidToolDef def = LaidToolDef.Find(DefId, LaidToolContents.Any);
            if (def != null && def.StartBearing >= 0f) LayFlat(def.StartBearing);
        }

        /// <summary>True when the id is authored (the builder's stable <c>tool.st_peters.rod</c>), not the
        /// per-instance fallback: only such a tool can be remembered in a rack on the save.</summary>
        public bool HasAuthoredId => !string.IsNullOrEmpty(_id);

        /// <summary>
        /// Register or relinquish according to what the Def now says. <b>Call this if the Def arrives
        /// AFTER the component does</b> — registration is decided from <see cref="IsCarriable"/>, which is
        /// a fact about the Def, so a component added before its Def would decide "not carriable" and stay
        /// silently out of the registry. The builder sets the Def first; this is the way back for anything
        /// that cannot. (EditMode never fires <c>OnEnable</c> on a plain MonoBehaviour, so a test must
        /// call this explicitly — the fuel can's tests carry the same load-bearing line.)
        /// </summary>
        public void RefreshRegistration()
        {
            if (IsCarriable) Interactables.Register(this);
            else Interactables.Unregister(this);
        }

        /// <summary>Wire the tool in one call (tests / editor builder), mirroring the Configure pattern
        /// used across the lane. A negative <paramref name="reachMeters"/> leaves the serialized reach
        /// untouched.</summary>
        public void Configure(ToolDef tool, SpriteRenderer renderer, string id, float reachMeters = -1f)
        {
            _tool = tool;
            if (renderer != null) _renderer = renderer;
            SavedCarriables.Unregister(this);
            _id = id;
            _resolvedId = null;
            SavedCarriables.Register(this);
            if (reachMeters >= 0f) _reachMeters = reachMeters;
        }

        // The rung for a loose thing, from the hands this object resolves (the one-player census allows only
        // ResolveHands to read the relay). Found once and cached: a live player is always there.
        private int LooseRung()
        {
            ResolveHands();
            return CarryRung.Loose(_hands, this);
        }

        private void ResolveHands()
        {
            if (_hands != null) return;
            if (GameServices.Hands is CarryHands published) _hands = published;
            if (_hands == null) _hands = FindAnyObjectByType<CarryHands>();
        }

        private void ResolveRenderer()
        {
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
        }

        private void ResolveYSort()
        {
            if (_ySort == null) _ySort = GetComponent<YSortSprite>();
        }

        private string ResolveId()
        {
            if (!string.IsNullOrEmpty(_id)) return _id;
            string def = _tool != null && !string.IsNullOrEmpty(_tool.Id) ? _tool.Id : "tool.unknown";
            // Instance-scoped, so two spawned shovels cannot collide. Readable ids are the builder's job;
            // this is the safety net. GetEntityId, not the deprecated GetInstanceID — 6000.5 marks that
            // obsolete-as-ERROR, which compiles locally and reds CI.
            return $"{def}#{GetEntityId()}";
        }
    }
}
