using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// <b>A pail standing in the world that you pick up, carry, fill and put back down</b> — the container
    /// half of the two-hand ruling: "a bucket in one hand and the rod in the other".
    ///
    /// <para><b>It is its own hold.</b> Unlike <see cref="ClamBucket"/>, which rides the player's belt and
    /// is always in reach, this pail has a transform, a picture and contents of its own — so what you can
    /// see is what you are carrying, and where you left it is where it is. That is exactly the change
    /// <see cref="ClamBucket"/>'s own remarks predicted ("this component gets a transform of its own and
    /// NOTHING else here has to move"), taken one object at a time rather than by rewriting the opening.
    /// While a pail is in her hands the belt pail stands down (<see cref="ClamBucket.IsAvailable"/>): what
    /// is in your hands beats what is on your belt.</para>
    ///
    /// <para><b>Three verbs, one press, no mode flag</b> — the <see cref="CarriableTool"/> arrangement with
    /// one rung added. With a catch in her hands the pail is a <see cref="InteractPriority.ToolTarget"/>
    /// and E stows the fish; otherwise it is <see cref="InteractPriority.Held"/> while carried and
    /// <see cref="InteractPriority.Portable"/> on the ground, so E means "set it down" or "pick it up".
    /// One consequence worth knowing: you cannot put the pail down while holding a fish, because stowing
    /// the fish is the more specific act — and it is also the one you were about to do.</para>
    ///
    /// <para>A bucket set down ashore returns to its authored spot on load. Its catch follows
    /// its instance id through StoredContainers. Hands and deck keep their own rows. No ownership gate:
    /// this is a physical object you are holding, so owning <c>gear.bucket</c> has nothing to say about
    /// it — the gate belongs to the belt pail, which is a capability rather than a thing.</para>
    ///
    /// <para><b>The picture is not here.</b> Contents → art goes through the Core bridge like every other
    /// container (<see cref="HoldCatchFillSource"/> → <see cref="BucketFillPresenter"/>): this class owns
    /// the items and nothing about how they are drawn, which is what lets the same pail wear the baked
    /// bucket states today and anything else later.</para>
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Hidden Harbours/Carriable Bucket")]
    public sealed class CarriableBucket : MonoBehaviour,
                                          IInteractable, ICarriable, ICarryAnchored, IHandLoad, IHold, IHoldRemove, IHandsNeeded, IMultiActionInteractable, IHandAct,
                                          IDeckSetDownItem, ILaidFlatItem, ISavedCarriable
    {
        [Header("What it holds (rule 6 — a tunable, not a literal)")]
        [Tooltip("How many catch units the pail takes. 20 is the design's clam pail, matched to the belt " +
                 "bucket so the two do not disagree about what a pail is.")]
        [SerializeField, Min(1)] private int _capacity = 20;

        [Tooltip("How many hands it takes to carry (Core.IHandsNeeded). 1 = a bail you hold in one hand, " +
                 "beside the shovel or the rod. 2 = a tote, a fish box or a big crate: lifted only with both " +
                 "hands free, and the press says so when one is busy.")]
        [SerializeField, Min(1)] private int _handsNeeded = 1;

        [Header("What it is (content is data — rule 2)")]
        [Tooltip("The KIND id a gate matches on — shared by every pail there will ever be. Not the " +
                 "instance id below.")]
        [SerializeField] private string _defId = "container.bucket";

        [Tooltip("Stable INSTANCE id for the interact registry — the resolver's last tie-break. ⚠️ Must " +
                 "be unique among live registrants; left empty a unique one is derived from this " +
                 "instance.")]
        [SerializeField] private string _id;

        [Header("Wiring (auto-resolved off this object if empty)")]
        [Tooltip("The pail's own renderer — what the carrier re-sorts while it is held.")]
        [SerializeField] private SpriteRenderer _renderer;

        [Header("Reach (rule 6)")]
        [Tooltip("How close (m) the on-foot fisher must be to pick it up. The carried tool's reach: you " +
                 "bend for a pail you are standing over, not one across the wharf.")]
        [SerializeField, Min(0f)] private float _reachMeters = 1.5f;

        [Header("A container lifted by hand (empty = a pail)")]
        [Tooltip("A fish tray, a clam tote or a lobster crate: its Def sets the capacity, the hands it needs, " +
                 "the kind id, the reach and the words, and a CarriedContainerPresenter draws it. Empty = a pail.")]
        [SerializeField] private DeckContainerDef _container;

        // In your hands is in reach BY DEFINITION — the carried tool's constant, for its reason: no
        // hip-offset tuning may ever push a held pail outside its own reach and strand it there.
        private const float HeldReachMeters = 4f;

        // The word in the set-down line for a pail; a container Def carries its own (its DisplayName).
        private const string BucketWord = "bucket";

        private readonly List<CatchItem> _items = new List<CatchItem>();
        private CarryHands _hands;      // cached — Priority reads IsCarried EVERY FRAME (rule 7)
        private YSortSprite _ySort;
        private BucketFillPresenter _presenter;
        private CarriedContainerPresenter _containerPresenter;
        private string _resolvedId;

        // The words, built once per container kind: the verb labels are read on the offer path every frame,
        // so nothing may be interpolated there (rule 7).
        private string _wordsFor;
        private string _word, _putInLabel, _setDownLabel, _pickUpLabel, _pickedUpLine, _fullLine, _stowLine;

        /// <summary>The container Def this is, or null for a pail.</summary>
        public DeckContainerDef Container => _container;

        /// <summary>What it weighs now with what is in it, kg, from its Def (0 for a pail, which has no weight data).</summary>
        public float WeightKg => _container != null ? _container.WeightKgFor(UsedUnits) : 0f;

        // ---- IHold ------------------------------------------------------------------------------------

        /// <inheritdoc/>
        public int CapacityUnits => _capacity;

        /// <inheritdoc/>
        public int UsedUnits => _items.Count;

        /// <inheritdoc/>
        public IReadOnlyList<CatchItem> Items => _items;

        /// <inheritdoc/>
        public bool TryAdd(CatchItem item)
        {
            if (!CatchKeep.MayKeep(in item)) return false;   // protected: release-only, never held
            if (!Accepts(in item)) return false;              // a crate takes lobster and crab, not clams
            if (_items.Count >= CapacityUnits) return false;
            _items.Add(item);
            return true;
        }

        /// <summary>True when this takes <paramref name="item"/>: a pail takes any catch; a container only the
        /// species its Def lists (<see cref="DeckContainerDef.AcceptedSpeciesIds"/>; an empty list takes any).</summary>
        public bool Accepts(in CatchItem item) => _container == null || _container.Accepts(item.SpeciesId);

        /// <inheritdoc/>
        public void Clear() => _items.Clear();

        public bool TryRemoveAt(int index)
        {
            if (index < 0 || index >= _items.Count) return false;
            _items.RemoveAt(index);
            if (_containerPresenter != null) _containerPresenter.RefreshNow();
            return true;
        }

        // ---- ICarriable / ICarryAnchored / IHandLoad ---------------------------------------------------

        /// <summary>The KIND — <c>container.bucket</c>, shared by every pail. Deliberately not
        /// <see cref="Id"/>; see <see cref="ICarriable.DefId"/>.</summary>
        public string DefId => _defId;

        /// <summary>A pail is always liftable — that is what a pail is for.</summary>
        public bool IsCarriable => true;

        /// <inheritdoc/>
        public int HandsNeeded => _handsNeeded;

        /// <summary>
        /// A <see cref="HandLoad.Container"/>. Stated rather than inferred even though
        /// <see cref="HandSlots.LoadOf"/> would reach the same answer from the <see cref="IHold"/> —
        /// because "this is the thing you stack into" is the fact the sharing rule turns on, and a class
        /// that stops implementing <see cref="IHold"/> some day should fail loudly rather than quietly
        /// become a tool.
        /// </summary>
        // Fully qualified deliberately: the property and the enum share a name, so the bare
        // form leans on C#'s "Color Color" resolution — legal, and one rename away from being
        // a confusing error message instead.
        public HandLoad HandLoad => HiddenHarbours.Core.HandLoad.Container;

        /// <summary>
        /// No hand-prop row — the carrier keeps its own fallback offset.
        ///
        /// <para>⚠️ A DECLARED ART DEBT, not an oversight, and it must not be pointed at another row. The
        /// character rig bakes seven prop rows (rod, sling, fish, clam, knife, gaff, rope) and none of
        /// them is a pail; <c>bucketRig.js</c> does publish a CARRY pivot at the bail apex, so the row is
        /// cheap to bake when the art lane gets to it, and the day it exists this returns its key and
        /// nothing else in this file changes. Borrowing the rope's row instead would hang a 0.28 m pail
        /// off a half-scale deck coil's grip — a tuned constant re-used on a new lever, which is the
        /// mistake this project has already paid for.</para>
        /// </summary>
        public string HandPropKey => null;

        /// <inheritdoc/>
        public Transform Transform => transform;

        /// <summary>
        /// 8 — the bucket rig bakes a full turntable, so a carried pail turns with her.
        ///
        /// <para>The presenter owns which cell is drawn (it picks the sprite for band × group × facing),
        /// so <see cref="ShowFacing"/> forwards rather than touching the renderer: two writers on one
        /// sprite is the flicker the deck rider was rebuilt to remove.</para>
        /// </summary>
        public int BakedFacings => BucketFillPresenter.Facings;

        /// <inheritdoc/>
        public void ShowFacing(int facingIndex)
        {
            ResolvePresenter();
            if (_presenter != null) _presenter.SetDirection(facingIndex);
            if (_containerPresenter != null) _containerPresenter.SetCarrierFacing(facingIndex);
        }

        /// <inheritdoc/>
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
            _hands = carrier as CarryHands;
            _deck = null;
            StandUp();
            ResolveYSort();
            if (_ySort != null) _ySort.enabled = false;
        }

        /// <summary>Back on the ground at its final position: hand Y-sorting back, which is what re-sorts
        /// it for where it now stands.</summary>
        public void OnPlaced()
        {
            _deck = null;
            StandUp();   // a ground set-down lies flat after this
            ResolveYSort();
            if (_ySort != null) _ySort.enabled = true;
            SetDrawnElsewhere(false);   // a pail on the ground is drawn: nothing else is drawing it
        }

        // ---- the pail as a mesh in his hand (ADR 0053) ---------------------------------------------------

        /// <summary>
        /// The bucket rig's held mesh for this pail at its fill and catch, as tier <paramref name="tierId"/>
        /// ('pail'), or null: a container that does not show its fill as baked bucket states (the clam hod
        /// stacks a heap between two sprites) has no mesh and keeps its sprite.
        /// </summary>
        public HeldPropMeshDef HeldMeshFor(string tierId)
        {
            ResolvePresenter();
            return _presenter != null ? _presenter.HeldMeshFor(tierId) : null;
        }

        /// <summary>Keep the fill it draws now until let go (<see cref="BucketFillPresenter.HoldPicture"/>).</summary>
        internal void HoldPicture(bool on)
        {
            ResolvePresenter();
            if (_presenter != null) _presenter.HoldPicture(on);
        }

        /// <summary>
        /// <b>Held out of the picture while the mesh figure draws this pail in his hand</b>, as
        /// <see cref="CarriableTool.SetDrawnElsewhere"/> is for a tool: the carrier states it every frame and
        /// never latches it. By <see cref="Renderer.forceRenderingOff"/>, never <c>enabled</c>, and the sprite's
        /// sun shadow goes quiet with it; given back on <see cref="OnPlaced"/>.
        /// </summary>
        public void SetDrawnElsewhere(bool drawnElsewhere)
        {
            ResolveRenderer();
            if (_renderer == null) return;
            if (_renderer.forceRenderingOff != drawnElsewhere)
                _renderer.forceRenderingOff = drawnElsewhere;
            if (_shadow == null) _shadow = _renderer.GetComponent<SpriteShadow>();
            if (_shadow != null && _shadow.Quiet != drawnElsewhere) _shadow.Quiet = drawnElsewhere;
        }

        /// <summary>True while the sprite is held out of the picture (<see cref="SetDrawnElsewhere"/>).</summary>
        public bool DrawnElsewhere => _renderer != null && _renderer.forceRenderingOff;

        private SpriteShadow _shadow;

        // ---- set down on a boat's deck (IDeckSetDownItem) -----------------------------------------------

        private IDeckSetDown _deck;   // the deck it stands on, or null

        /// <summary>True while this pail stands on a boat's deck.</summary>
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

        /// <summary>The pail's baked facing for the heading the deck states (the hull's plus its bearing).</summary>
        public void ShowDeckHeading(float compassDegrees)
        {
            ShowFacing(CarryMath.BakedFacingIndex(compassDegrees, BakedFacings));
            LayFlat(compassDegrees);
        }

        // ---- lying flat when set down (ILaidFlatItem) ---------------------------------------------------

        /// <summary>The bucket lies on its side, mouth toward <paramref name="compassDegrees"/>, empty or with
        /// clams by what it holds. The presenter owns the picture (one writer on the sprite).</summary>
        public void LayFlat(float compassDegrees)
        {
            if (_container != null) return;   // a tray, tote or crate stands on its base; it never lies on its side
            ResolvePresenter();
            if (_presenter != null) _presenter.SetLaid(DefId, compassDegrees);
        }

        private void StandUp()
        {
            ResolvePresenter();
            if (_presenter != null) _presenter.ClearLaid();
        }

        // ---- IInteractable -----------------------------------------------------------------------------

        /// <inheritdoc/>
        public string Id => _resolvedId ??= string.IsNullOrEmpty(_id) ? $"{_defId}#{GetEntityId()}" : _id;

        /// <inheritdoc/>
        public Vector2 WorldPosition => DeckSetDownItems.WorldPosition(_deck, this, transform);

        /// <inheritdoc/>
        public float ReachMeters => IsCarried ? HeldReachMeters
            : (_container != null ? _container.CarryReachMeters : _reachMeters);

        /// <summary>
        /// Three rungs, decided by what is in her hands. <see cref="InteractPriority.ToolTarget"/> with a
        /// catch held — using the thing you are holding on the thing in front of you is the most specific
        /// act, and it is the rung the belt pail already claims for the same reason. Otherwise the carried
        /// tool's two rungs, which close the pick-up/put-down loop with no mode flag.
        /// </summary>
        public int Priority => HeldCatch() is CarriableCatch held
            ? (!IsCarried && Accepts(held.Item) ? InteractPriority.NearContainer : InteractPriority.ToolTarget)
            : (IsCarried ? InteractPriority.Held : LooseRung());

        /// <summary>On your own two feet and on a boat's deck: set down aboard, the pail rides the hull at its
        /// deck spot (<see cref="IDeckSetDown"/>) and is picked up again from the deck or the wharf beside her.</summary>
        public InteractContext Contexts => InteractContext.OnFoot | InteractContext.OnDeck;

        /// <inheritdoc/>
        public bool RequiresFacing => false;

        /// <summary>Always — a refusal is something the press EARNS a sentence for (P5), not a reason to
        /// vanish from the resolver. A FULL pail still answers, and says it is full.</summary>
        public bool IsAvailable => true;

        /// <summary>
        /// "Put it in the bucket" / "Pick up the bucket" / "Set the bucket down" — derived from the same
        /// two facts <see cref="Priority"/> and <see cref="Interact"/> are, so the words, the rung and the
        /// action can never disagree. Constant strings: this is read on the OFFER path, every frame there
        /// is a candidate, so nothing may be interpolated here (rule 7).
        /// </summary>
        public string VerbLabel
        {
            get
            {
                ResolveWords();
                return HeldCatch() != null ? _putInLabel : (IsCarried ? _setDownLabel : _pickUpLabel);
            }
        }

        /// <summary>True while this pail is in EITHER hand. Derived from the hands, never stored — a
        /// second copy of "am I carried" is a copy that can disagree.</summary>
        public bool IsCarried => CarriedItem.IsHeld(_hands, this);

        /// <summary>The press: stow the catch if there is one, else lift or set down.</summary>
        public void Interact(in InteractActor actor)
        {
            ResolveHands();
            if (_hands == null)
            {
                EventBus.Publish(new DevNotice("No one here to pick that up."));
                return;
            }

            if (HeldCatch() is CarriableCatch fish)
            {
                if (Accepts(fish.Item) && fish.TakesPress(this, actor)) return;
                Stow();
                return;
            }

            bool wasCarried = IsCarried;
            bool handsFull = wasCarried && CarryRung.HandsFullBesideLooseThing(_hands, actor);
            CarryRefusal refusal = wasCarried ? _hands.TryPlace(this, actor.Context == InteractContext.OnDeck) : _hands.TryPickUp(this);
            if (refusal != CarryRefusal.None)
            {
                EventBus.Publish(new DevNotice(CarryMath.Message(refusal)));
                return;
            }

            ResolveWords();
            EventBus.Publish(new DevNotice(wasCarried ? CarryMath.SetDownLine(_word, handsFull)
                                                      : _pickedUpLine));
        }

        /// <summary>Move the catch from her hand into this pail, or say why it did not go.</summary>
        private void Stow()
        {
            CarriableCatch held = HeldCatch();
            string what = held != null && held.HasItem ? held.Item.DisplayName : "catch";

            ResolveWords();
            if (held != null && held.HasItem && !Accepts(held.Item))
            {
                EventBus.Publish(new DevNotice($"The {what} doesn't go in the {_word}."));
                return;
            }
            if (!_hands.TryGiveCatchTo(this))
            {
                EventBus.Publish(new DevNotice(_fullLine));
                return;
            }

            if (_containerPresenter != null) _containerPresenter.RefreshNow();
            EventBus.Publish(new DevNotice($"You drop the {what} {_stowLine} " +
                                           $"({UsedUnits}/{CapacityUnits})"));
        }

        /// <summary>The catch in the fisher's hands right now, or null — in EITHER hand, which is the
        /// whole point: she can be holding the pail as well.</summary>
        private CarriableCatch HeldCatch()
        {
            ResolveHands();
            var held = CarriedItem.Held(_hands, HandLoad.Catch) as CarriableCatch;
            return held != null && held.HasItem && UsedUnits < CapacityUnits ? held : null;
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
            if (_hands == null) return false;
            if (action != 1 && HeldCatch() is CarriableCatch fish)
            {
                if (!Accepts(fish.Item) || UsedUnits >= CapacityUnits || fish.WouldTakePress(actor)) return false;
                reach = CarryHands.FishInto(actor, fish, this);
                return true;
            }
            ICarriable what = action == 1 ? HeldPair.OtherSetDown(_hands, this) as ICarriable : this;
            return _hands.TryReachFor(what, actor.Context == InteractContext.OnDeck, out reach);
        }

        public void Interact(in InteractActor actor, int index)
        {
            ResolveHands();
            if (index == 1 && HeldPair.OtherSetDown(_hands, this) is IInteractable other) other.Interact(actor);
            else Interact(actor);
        }
        // ---- registration -------------------------------------------------------------------------------

        private void OnEnable() => Interactables.Register(this);

        private void OnDisable() => Interactables.Unregister(this);

        // ---- the save (v30): found again by its authored id, its catch kept -------------------------

        private void OnDestroy()
        {
            EventBus.Unsubscribe<SaveSnapshotting>(SnapshotAshore);
            EventBus.Unsubscribe<GameLoaded>(RestoreAshore);
            SavedCarriables.Unregister(this);
        }

        // A bucket left on the beach is neither a hand row nor a deck row. Preserve
        // its contents in the existing catch store, never a second copy of a delivery.
        private void SnapshotAshore(SaveSnapshotting _)
        {
            if (!SavedCarriables.TryGet(SaveInstanceId, out var live) || !ReferenceEquals(live, this)) return;
            if (GameServices.CatchFactory == null && _items.Count == 0 && !AwayFromItsSpot) return;
            StoredContainers.WriteCatch(GameServices.Save?.Current, SaveInstanceId, DefId,
                                        AwayFromItsSpot ? null : _items);
        }

        private void RestoreAshore(GameLoaded _)
        {
            if (AwayFromItsSpot || string.IsNullOrEmpty(SaveInstanceId)) return;
            SaveData data = GameServices.Save?.Current;
            if (data == null) return;
            // An absent row on New Game must also clear a previous slot's ground catch.
            var rows = StoredContainers.CatchIn(data, SaveInstanceId);
            if (rows == null || GameServices.CatchFactory != null) LoadContents(rows, 0f);
        }

        /// <inheritdoc/>
        public string SaveInstanceId => string.IsNullOrEmpty(_id) ? null : _id;

        /// <inheritdoc/>
        public bool AwayFromItsSpot => IsCarried || OnDeck;

        /// <summary>The pail's catch, freshness and all (the shared codec every hold uses). No fuel.</summary>
        public void SaveContents(List<HeldCatchDto> catchRows, out float litres)
        {
            litres = 0f;
            HoldCatchCodec.Capture(_items, catchRows);
        }

        /// <summary>Puts the saved catch back exactly (the codec's restore: a species that no longer resolves
        /// is skipped, a protected one goes back in the water) and redraws the fill. All of it, even past the
        /// capacity: it was legal when it was saved, and an over-full bucket only refuses more.</summary>
        public void LoadContents(IReadOnlyList<HeldCatchDto> catchRows, float litres)
        {
            HoldCatchCodec.Restore(catchRows, GameServices.CatchFactory, _items);
            HoldCatchFillSource fill = GetComponent<HoldCatchFillSource>();
            if (fill != null) fill.Refresh();
        }

        /// <summary>Wire the pail in one call (the region builders / tests) — the Configure seam used
        /// across the lane, because EditMode never runs a builder. A non-positive
        /// <paramref name="capacity"/> leaves the serialized value alone.</summary>
        public void Configure(int capacity, SpriteRenderer renderer, string id, string defId = null)
            => Configure(capacity, renderer, id, defId, 0);

        /// <summary>As above, also setting how many hands it takes (<see cref="HandsNeeded"/>); a
        /// non-positive <paramref name="handsNeeded"/> leaves the serialized value alone.</summary>
        public void Configure(int capacity, SpriteRenderer renderer, string id, string defId, int handsNeeded)
        {
            if (handsNeeded > 0) _handsNeeded = handsNeeded;
            if (capacity > 0) _capacity = capacity;
            if (renderer != null) _renderer = renderer;
            if (!string.IsNullOrEmpty(defId)) _defId = defId;
            SavedCarriables.Unregister(this);
            _id = id;
            _resolvedId = null;
            _wordsFor = null;
            SavedCarriables.Register(this);
        }

        /// <summary>
        /// Wire a container lifted by hand (a fish tray, a clam tote, a lobster crate) from its Def: the
        /// capacity, the hands it needs, its kind id and its words all come from the Def, so a tray is a Def
        /// edit and never a code change. False, and nothing changes, for a Def that is not liftable.
        /// </summary>
        public bool ConfigureContainer(DeckContainerDef container, SpriteRenderer renderer, string id)
        {
            if (container == null || !container.IsLiftable) return false;
            _container = container;
            Configure(container.CarryCapacityUnits, renderer, id, container.Id, container.HandsNeeded);
            _containerPresenter = null;
            ResolvePresenter();
            return true;
        }

        private void Awake()
        {
            // A container placed in a scene or prefab carries only its Def: the numbers follow from it.
            if (_container != null && _container.IsLiftable)
            {
                _capacity = _container.CarryCapacityUnits;
                _handsNeeded = _container.HandsNeeded;
                _defId = _container.Id;
            }
            EventBus.Subscribe<SaveSnapshotting>(SnapshotAshore);
            EventBus.Subscribe<GameLoaded>(RestoreAshore);
            SavedCarriableLife.Join(this, gameObject);
            // An additive region may arrive after GameLoaded.
            if (isActiveAndEnabled && !ShellFlow.AtTitle) RestoreAshore(default);
        }

        private void ResolveWords()
        {
            string kind = _container != null ? _container.Id : BucketWord;
            if (ReferenceEquals(_wordsFor, kind)) return;
            _wordsFor = kind;
            if (_container == null)
            {
                _word = BucketWord;
                _putInLabel = "Put it in the bucket";
                _setDownLabel = "Set the bucket down";
                _pickUpLabel = "Pick up the bucket";
                _pickedUpLine = "You pick up the bucket.";
                _fullLine = BucketStrings.Full;
                _stowLine = "in the bucket.";
                return;
            }
            _word = string.IsNullOrEmpty(_container.DisplayName) ? "container" : _container.DisplayName.ToLowerInvariant();
            _putInLabel = $"Put it in the {_word}";
            _setDownLabel = $"Set the {_word} down";
            _pickUpLabel = $"Pick up the {_word}";
            _pickedUpLine = $"You pick up the {_word}.";
            _fullLine = $"The {_word} is full.";
            _stowLine = $"in the {_word}.";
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

        private void ResolvePresenter()
        {
            if (_presenter == null) _presenter = GetComponent<BucketFillPresenter>();
            if (_containerPresenter == null) _containerPresenter = GetComponent<CarriedContainerPresenter>();
        }

        private void ResolveYSort()
        {
            if (_ySort == null) _ySort = GetComponent<YSortSprite>();
        }
    }
}
