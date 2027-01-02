using UnityEngine;
using UnityEngine.SceneManagement;
using HiddenHarbours.Core;
using HiddenHarbours.Art;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// <b>The fisher's hands</b> — the one place that knows what is being carried, and the component that
    /// draws it there.
    ///
    /// <para><b>Why the state lives HERE and not on the thing carried.</b> "Which hand is free" is a
    /// single-occupancy invariant, and an invariant enforced by each of N objects individually is not
    /// enforced at all — two containers both believing they were picked up is a state no test would catch
    /// until the second one drew inside the first. The hands are the resource, so the hands own the slots,
    /// and <see cref="CarriableFuelContainer"/> asks them. It is also why this is a component and not a
    /// field on <see cref="FuelLevelPresenter"/>: a presenter draws what it is handed and must never be the
    /// thing that remembers (the lesson of the six private ride smoothers — state parked in a presenter is
    /// state nothing else can read or test).</para>
    ///
    /// <para><b>⭐ TWO HANDS, and what that changed.</b> There used to be one slot, so a landed fish
    /// DISPLACED the rod: the rod slung under her arm and the fish took the hand. The owner's ruling is
    /// that she has two hands and should use them — a fish in one and the rod in the other, a pail in one
    /// and the rod in the other. The rule itself is <see cref="HandSlots"/>, a plain object in Core with
    /// no scene and no components, so the whole truth table is provable headless; this class is what
    /// re-parents, poses and speaks for it.</para>
    ///
    /// <para><b>THE CONTINUITY LAW, as it lands here.</b> <i>While a hand is free, nothing already held
    /// moves.</i> Taking something up fills a FREE slot — it never swaps hands, never slings, never
    /// re-poses the other hand — and a refusal changes nothing at all. Two consequences worth stating,
    /// because both would otherwise look like bugs: (1) the sling now fires ONLY when both hands are
    /// genuinely committed, which is the one case where the alternative is dropping the catch on the
    /// floor; (2) a thing held ALONE still follows the rig's own per-facing preferred hand as she turns
    /// (the shipped look, where a small prop moves to the near hand on the away headings), while a thing
    /// sharing the pair keeps the hand it was given — because with two things held, a per-facing swap
    /// would slide one of them across the body and through the other.</para>
    ///
    /// <para><b>What is NOT here.</b> No key is read: the press arrives through <see cref="InteractVerb"/>
    /// (M2-39), which is the entire point of that seam — the dev key ledger is spent A–Z and a new feature
    /// registers a candidate rather than binding a letter. No fuel is consumed, nothing is refuelled and
    /// nothing is priced; that is phase-gated.</para>
    ///
    /// <para><b>What is in the hands is saved</b> (save v30, <c>CarryHands.Saved.cs</c>): each hand's thing
    /// and its contents are back in the same hand after a load. <b>A thing set down ashore is not:</b> a set-down container is SESSION-LOCAL — it exists
    /// until the scene does. The world-placed wiring (the <c>PlacedTrap</c> / ADR 0020 precedent) belongs
    /// to the PR that actually stands containers on a wharf. Parenting is restored on set-down so a
    /// container put back down lands in the region it came from rather than leaking into the persistent
    /// core, which is the honest half-measure until that PR exists.</para>
    ///
    /// <para><b>Rules.</b> Visual + state only; the sim is untouched (rule 5). Every offset and magnitude is
    /// a serialized tunable (rule 6). The per-frame path does no allocation and no <c>Find</c> — the
    /// renderer and the character skin are resolved once (rule 7).</para>
    /// </summary>
    [DisallowMultipleComponent]
    // Runs AFTER YSortSprite (default 0) has written the body's order for this frame, so the carried
    // sprite mirrors the order the player ACTUALLY drew at rather than last frame's. And after
    // DeckRiderVisual (100), which states where her body is DRAWN this frame, and RodFightPresenter
    // (101), which says whether it is drawing its own rod: a carried prop posed before either would be
    // a frame behind the hand it is in.
    [DefaultExecutionOrder(102)]
    public sealed partial class CarryHands : MonoBehaviour, IHandsCarrier, IDeckLoadingHands, ICatchHands, IUnloadingHands, IDigBladeReader,
                                             IShoppingBagHands
    {
        [Header("Wiring (auto-resolved off this object if empty)")]
        [Tooltip("The player's own renderer — the SORTING DATUM the carried sprite rides. Null = the " +
                 "carried sprite keeps whatever order it had, which is wrong but never invisible.")]
        [SerializeField] private SpriteRenderer _bodyRenderer;

        [Tooltip("The 8-direction iso skin — the source of the DRAWN heading the carried object's facing " +
                 "is derived from. Absent (no iso art built) falls back to the four-way walk facing below.")]
        [SerializeField] private IsoCharacterSprite _character;

        [Tooltip("The four-way walk controller — the FALLBACK heading source when the iso skin is absent, " +
                 "matching the fallback the player's own picture uses.")]
        [SerializeField] private PlayerWalkController _walk;

        [Tooltip("The deck rider — where her body is DRAWN against this root (DeckRiderVisual." +
                 "DrawnBodyOffset). Aboard, the root stays on the hull's level deck while the body rides " +
                 "the hull's picture (the tide, the rock), so everything in her hands is posed off the root " +
                 "and then moved by that offset. Absent (no rider wired): the offset is zero, as ashore.")]
        [SerializeField] private DeckRiderVisual _rider;

        [Tooltip("The fight presenter — while it draws its own rod in her hands (the cast and the " +
                 "fight, a sprite act under ADR 0053 D5), the carried rod tool is not drawn, so she holds " +
                 "one rod and not two.")]
        [SerializeField] private RodFightPresenter _fight;

        [Tooltip("Which carried tool the fight's rod IS (a ToolDef id). While the fight draws its rod, " +
                 "a carried tool with this id is held out of the picture.")]
        [SerializeField] private string _fightRodToolId = ToolDef.RodId;

        [Header("Where it hangs")]
        [Tooltip("The character rig's HAND-PROP table (imported from the baked sidecar): per prop, per " +
                 "facing, per hand, which wrist holds it, how far off that wrist it sits and whether it " +
                 "draws over or under. Anything whose ICarryAnchored.HandPropKey names a row in here is " +
                 "posed from it. Null, or a carried thing with no row, falls back to the single offset " +
                 "below.")]
        [SerializeField] private CarryAnchorTableDef _carryAnchors;

        [Tooltip("The carry-pose table (CharacterCarryPoseDef): for a carried kind with a row that names " +
                 "sockets (the pail), which socket of the MESH figure it hangs from in each hand, where " +
                 "its grip sits above its sprite pivot, and the depth band that decides near side from " +
                 "far side. Empty = the shipped table under Resources.")]
        [SerializeField] private CharacterCarryPoseDef _carryPoses;

        [SerializeField, Tooltip("The catch ART table — which held sprite each landed species draws " +
                                 "in the hand. Empty = the shared fish art table's (Resources/" +
                                 "FishArtLibrary), so a scene saved before this field still draws the " +
                                 "new held art; only with neither does a catch fall back to its UI icon.")]
        private HiddenHarbours.Art.CatchItemLibrary _catchArt;

        [Header("How it is held (greybox tunables, rule 6)")]
        [Tooltip("FALLBACK only — where a carried object with no hand-prop row sits relative to the " +
                 "fisher's feet, in metres, on her RIGHT side. ⚠️ ONE offset for every facing, which is " +
                 "why it is only a fallback now: the fuel kit bakes no hand anchors and the rig bakes no " +
                 "spade or pail row, so a jerry can, a shovel and the dev bucket still hang here (the " +
                 "pail only while the sprite draws him: on the mesh figure it hangs from his hand " +
                 "socket, per the carry-pose table). " +
                 "Everything the rig DOES bake a row for (the rod, a fish, a handful of clams) is posed " +
                 "from the table above and ignores this.")]
        [SerializeField] private Vector2 _hipOffsetMeters = new Vector2(0.28f, 0.34f);

        [Tooltip("How many sorting orders the carried sprite draws ahead of the body when the fisher " +
                 "faces the camera (and behind it when she faces away) — see CarryMath.AheadOrdersFor. " +
                 "1 is one step of the decor band; 0 makes it tie with the body and sort by draw order, " +
                 "which flickers.")]
        [SerializeField, Min(0)] private int _aheadOrders = 1;

        private readonly HandSlots _slots = new HandSlots();

        // Where each hand's occupant hung before it was lifted, indexed by hand (0 = left, 1 = right).
        // Two fields rather than a dictionary because there are exactly two hands and the set-down path
        // must not allocate to answer "where did this come from".
        private readonly Transform[] _placedParents = new Transform[2];

        private ICarriable _lastTaken;
        private bool _resolved;

        /// <summary>
        /// <b>The two hands</b> — which hand holds what, and the whole sharing rule. Public so the interact
        /// candidates and the tests can ask; nothing outside this class may mutate it, which is why the
        /// verbs below are the only writers.
        /// </summary>
        public HandSlots Slots => _slots;

        /// <summary>
        /// The thing she took up MOST RECENTLY, or null — the single-slot read
        /// <see cref="ICarrier.Carried"/> has always been, generalised in the only way that keeps its old
        /// meaning: with one slot, the last thing put there IS the thing in her hands.
        ///
        /// <para><b>⚠️ Do not ask this "is X in her hands".</b> With two slots it answers only for the
        /// hand she filled last, so the off hand reads as empty. Every such question goes through
        /// <see cref="CarriedItem.IsHeld"/> / <see cref="CarriedItem.InHand"/> /
        /// <see cref="CarriedItem.Held"/>, which consult both and handle a one-slot carrier too.</para>
        ///
        /// <para>The getter launders Unity's fake-null: an interface reference does not carry
        /// <see cref="Object"/>'s <c>==</c> overload, so a carried object destroyed out from under the
        /// hands would read here as a live <see cref="ICarriable"/> and hand every consumer a corpse whose
        /// <c>!= null</c> passes.</para>
        /// </summary>
        public ICarriable Carried
        {
            get
            {
                ICarriable last = _lastTaken is Object o && o == null ? null : _lastTaken;
                if (last != null && _slots.SideOf(last) != CarryHandSide.None) return last;
                return _slots.Right ?? _slots.Left;
            }
        }

        /// <summary>True when either hand holds something.</summary>
        public bool IsCarrying => !_slots.IsEmpty;

        /// <summary>
        /// The Def of the rod the fight draws in his hands — the carried tool whose id is the one this
        /// carrier hides while the fight draws it — or null when neither hand holds it. The fight reads it
        /// for the rod's held mesh (ADR 0053). Allocation-free.
        /// </summary>
        public ToolDef HeldFightRod
        {
            get
            {
                if (_slots.Right is CarriableTool right && right != null
                    && string.Equals(right.DefId, _fightRodToolId, System.StringComparison.Ordinal)) return right.Tool;
                if (_slots.Left is CarriableTool left && left != null
                    && string.Equals(left.DefId, _fightRodToolId, System.StringComparison.Ordinal)) return left.Tool;
                return null;
            }
        }

        /// <summary>
        /// The Def of the fight's rod while it is SLUNG (<see cref="Slung"/>: tucked away to free a hand for a
        /// landed catch), or null. Still his rod, so the mesh figure draws it on his back. Allocation-free.
        /// </summary>
        public ToolDef SlungFightRod
            => Slung is CarriableTool slung && slung != null
               && string.Equals(slung.DefId, _fightRodToolId, System.StringComparison.Ordinal) ? slung.Tool : null;

        /// <summary>
        /// True while he has the fight's rod but it is not in a hand: it is slung for a catch. Read from
        /// the hands every call, never latched; the rod is then drawn on his back
        /// (<see cref="ToolDef.StowOnBack"/>). Allocation-free.
        ///
        /// <para>A rod sharing the pair with a bucket is NOT busy (owner playtest 2026-12-05: "player
        /// animation should grab the correct item with the free hand, same goes for rods"). It used to
        /// count as busy and ride his back while the bucket hung from the other hand; now it is drawn in
        /// the hand it is actually in (<see cref="HeldFightRodSocket"/>).</para>
        /// </summary>
        public bool FightRodHandsBusy => SlungFightRod != null;

        /// <summary>
        /// The tool socket of the hand the fight's rod is IN while the other hand holds something too, or
        /// null: carried alone, the rod keeps the Def's own nearer-hand art rule
        /// (<see cref="ToolDef.CarryInNearerHand"/>), since the other hand is free and nothing can meet it
        /// there. Sharing the pair, the rod must stay in its own hand, or it would cross into the bucket's.
        /// </summary>
        public string HeldFightRodSocket
        {
            get
            {
                if (_slots.UsedHands < 2 || _slots.SpansBoth) return null;
                ICarriable rod = null;
                if (_slots.Right is CarriableTool right && right != null
                    && string.Equals(right.DefId, _fightRodToolId, System.StringComparison.Ordinal)) rod = right;
                else if (_slots.Left is CarriableTool left && left != null
                         && string.Equals(left.DefId, _fightRodToolId, System.StringComparison.Ordinal)) rod = left;
                if (rod == null) return null;
                return _slots.SideOf(rod) == CarryHandSide.Left ? HeldPropSockets.LeftHandTool
                                                                : HeldPropSockets.RightHandTool;
            }
        }

        /// <summary>
        /// True while the tools he carries are stowed rather than drawn: he is swimming (or treading
        /// water) and <see cref="GameConfig.SwimStowsCarriedTools"/> is on. The carried sprite never draws
        /// then, and the fight's rod mesh is not in his hand: it rides his back when its Def slings it
        /// (<see cref="ToolDef.StowOnBack"/>), otherwise it draws nothing; both come back to his hand the
        /// frame he finds his footing. Stated from the
        /// walker's water state every read, never latched. Allocation-free.
        /// </summary>
        public bool ToolsStowed
        {
            get
            {
                Resolve();
                return (_walk != null && StowsTools(GameServices.Config, _walk.WaterState)) || HeldItemsStowed;
            }
        }

        /// <summary>
        /// True while EVERYTHING in his hands is put out of the picture because of what he is doing
        /// (<see cref="GameConfig.CarriedStowModes"/>): at the helm or the oars, on a ladder, seated on a
        /// fixture, in a bunk, driving. Tools follow <see cref="ToolsStowed"/> (the rod to his back when its
        /// Def slings it), a pail and a held catch are not drawn at all. The hands are not touched, so each
        /// thing is back in the same hand the frame the mode ends. Stated every read, never latched.
        /// Allocation-free.
        /// </summary>
        public bool HeldItemsStowed
        {
            get
            {
                GameConfig config = GameServices.Config;
                return config != null && CarryStow.Stows(config.CarriedStowModes, StowModesNow);
            }
        }

        /// <summary>The modes he is in right now, read off the body and the presenters that put him in
        /// them. For tests and the stow rule.</summary>
        public CarryStowModes StowModesNow
        {
            get
            {
                Resolve();
                return StowModesFrom(_character != null ? _character.Stance : CharacterStance.Free,
                                     _clipPlayer != null ? _clipPlayer.Clip : CharacterClip.None,
                                     _fixturePose != null && _fixturePose.IsPosed,
                                     _sleep != null && _sleep.IsSleeping,
                                     _drive != null && _drive.IsShowing,
                                     _walk != null && _walk.WaterState == OnFootWaterState.Swim);
            }
        }

        /// <summary>
        /// The modes, as pure maths. The presenter flags and the clip both count, so a mode still reads
        /// with no clip art (the sleep beat with no sleep sheet still stows), and a clip still reads when
        /// something other than the usual presenter plays it.
        /// </summary>
        public static CarryStowModes StowModesFrom(CharacterStance stance, CharacterClip clip, bool seated,
                                                   bool asleep, bool driving, bool swimming)
        {
            CarryStowModes m = CarryStowModes.None;
            if (stance == CharacterStance.Helm) m |= CarryStowModes.Helm;
            if (stance == CharacterStance.Oars) m |= CarryStowModes.Oars;
            if (clip == CharacterClip.LadderDown || clip == CharacterClip.LadderUp) m |= CarryStowModes.Ladder;
            if (seated) m |= CarryStowModes.Seated;
            if (asleep || clip == CharacterClip.Sleep) m |= CarryStowModes.Bunk;
            // The seated pose IS the drive clip held on its first frame, so the clip alone cannot tell a
            // seat from a vehicle: it counts as driving only when no fixture has him seated.
            if (driving || (clip == CharacterClip.Drive && !seated)) m |= CarryStowModes.Driving;
            if (swimming) m |= CarryStowModes.Swim;
            return m;
        }

        /// <summary>The stow rule on its own: only the swim band stows, and only with the switch on.
        /// Dry ground and wading keep the tools in his hands.</summary>
        public static bool StowsTools(GameConfig config, OnFootWaterState state)
            => config != null && config.SwimStowsCarriedTools && state == OnFootWaterState.Swim;

        // ---- the Core relay ------------------------------------------------------------------------

        /// <summary>
        /// Publish these hands so lanes that cannot reference Player can still ask what is held
        /// (<see cref="GameServices.Hands"/> — the seam <c>ClamDig</c> reads across the Fishing boundary).
        /// </summary>
        private void OnEnable()
        {
            GameServices.Hands = this;
            GameServices.CatchHands = this;
            if (Application.isPlaying && !TryGetComponent(out _acts)) _acts = gameObject.AddComponent<PlayerHandActs>();
            if (Application.isPlaying && !TryGetComponent(out _work)) _work = gameObject.AddComponent<PlayerWorkActs>();
            GameServices.BagHands = this;
            SubscribeBagSignals();
            SubscribeSaveSignals();
            RegisterFoodChoices();
        }

        /// <summary>
        /// Relinquish the relay — <b>in <c>OnDestroy</c>, and deliberately NOT in <c>OnDisable</c>.</b>
        ///
        /// <para>⚠️ The house law, learned the expensive way (fix/interior-reveal-travel): root-toggling
        /// IS how a region hop works, so "disabled" happens constantly and does not mean "gone". A service
        /// cleared on disable is a service wiped mid-crossing, and the symptom is silent and total — every
        /// consumer reads the null as "the thing does not exist". Whoever registers, unregisters, on
        /// destroy, guarded on still owning the slot (<c>GameRoot.OnDestroy</c> is the reference
        /// implementation).</para>
        /// </summary>
        private void OnDestroy()
        {
            if (ReferenceEquals(GameServices.Hands, this)) GameServices.Hands = null;
            if (ReferenceEquals(GameServices.CatchHands, this)) GameServices.CatchHands = null;
            if (ReferenceEquals(GameServices.BagHands, this)) GameServices.BagHands = null;
            _catchMesh?.Dispose();
            _catchMesh = null;
            _toolMesh?.Dispose();
            _toolMesh = null;
            _pailMesh?.Dispose();
            _pailMesh = null;
        }

        // ---- the catch seam: a landed catch takes the free hand ---------------------------------------

        /// <summary>
        /// What is SLUNG — the tool tucked away to free a hand for a landed catch, or null.
        ///
        /// <para>Two ways in. A catch landing with both hands committed tucks the tool away until the catch leaves. And
        /// the rod or the shovel goes on his back by itself when he takes up more than his hands hold, and stays there
        /// until he uses it or both hands are empty (CarryHands.Back.cs).</para>
        /// </summary>
        public ICarriable Slung => _slung is Object o && o == null ? null : _slung;

        private ICarriable _slung;

        /// <summary>
        /// Put a landed catch in her hands (<see cref="ICatchHands.TryPutInHand"/>).
        ///
        /// <para>Refuses — returning false, so the caller lands it in its own hold instead — when a hand
        /// already holds a CATCH (the over-encumbrance rule in its cheapest honest form: full is full, and
        /// you deal with the fish you have before you land another), and when the fish is too long for one
        /// hand and she is not empty-handed enough to cradle it.</para>
        ///
        /// <para><b>The size rule.</b> A fish past <see cref="GameConfig.MaxOneHandFishLengthMeters"/> is
        /// cradled across both arms, so it needs BOTH hands free. It will not displace the rod to get
        /// them — that would move something already held — so with anything at all in her hands a big fish
        /// simply does not come aboard by hand and goes into the hold the caller offers instead. Which is
        /// the honest picture: you do not one-hand a twelve-kilo cod while holding a rod.</para>
        ///
        /// <para><b>Nothing changes on a refusal.</b> Including the sling: if the tool is tucked away and
        /// the catch STILL cannot be taken, the tool comes straight back out. A half-applied refusal is
        /// the failure mode the continuity law exists to prevent.</para>
        /// </summary>
        public bool TryPutInHand(in CatchItem item) => TakeCatch(item, landed: true);

        public bool TryReceiveCatch(in CatchItem item) => TakeCatch(item, landed: false);

        private bool TakeCatch(in CatchItem item, bool landed)
        {
            if (!CatchKeep.MayKeep(in item)) return false;    // protected: release-only, never in hand

            float lengthMeters = CatchSize.LengthMeters(item);
            bool cradle = HandSlots.NeedsBothHands(lengthMeters, GameServices.MaxOneHandFishLengthMeters);

            // Asked BEFORE anything is built: a catch is spawned, so a refusal discovered afterwards would
            // mean creating a GameObject only to destroy it in the same frame.
            HandSlotRefusal refusal = _slots.CanTake(HandLoad.Catch, cradle);

            ICarriable tucked = null;
            if (refusal == HandSlotRefusal.HandsFull)
            {
                // Both hands committed. Tuck a TOOL under her arm — it stays parented to the fisher and
                // stays HERS, it simply stops being posed at a wrist. Deliberately not TryPlace(): setting
                // the shovel on the sand every time a clam comes up would be a different, worse game.
                tucked = Slung == null ? _slots.FirstOf(HandLoad.Tool) : null;
                if (tucked == null) return false;
                Sling(tucked);
                refusal = _slots.CanTake(HandLoad.Catch, cradle);
            }
            else if (refusal == HandSlotRefusal.NeedsBothHands && (tucked = GivesWayTo(HandLoad.Catch, cradle)) != null)
            {
                Sling(tucked);   // alone in his hands: a fish for both arms puts it on his back
                refusal = HandSlotRefusal.None;
            }
            _tuckedForCatch |= tucked != null;

            if (landed && refusal == HandSlotRefusal.None && _fight != null && _fight.DrawsRod) FreeTheLandingHand();

            if (refusal != HandSlotRefusal.None)
            {
                if (tucked != null) TakeBackSlung();          // put it back exactly as it was
                return false;
            }

            CarriableCatch catchObject = CarriableCatch.Create(item, transform, EffectiveCatchArt);
            catchObject.OnLifted(this);
            CarryHandSide preferred = PreferredHand(catchObject);
            if (_slots.TryTake(catchObject, cradle, preferred, out CarryHandSide side) != HandSlotRefusal.None)
            {
                // Unreachable: CanTake said yes on the same state a line ago. Belt-and-braces, because the
                // alternative to a cheap guard is a catch object orphaned on the fisher forever.
                DestroyCatch(catchObject);
                if (tucked != null) TakeBackSlung();
                return false;
            }

            RememberParent(side, null);
            _lastTaken = catchObject;
            ApplyCarriedPose();
            RegisterFoodChoices();
            if (landed) EventBus.Publish(new CatchLanded(item));
            return true;
        }

        /// <summary>
        /// Hand the held catch to a container. Returns false when there is no catch to give or the
        /// container would not take it, and NOTHING changes in that case — the catch stays in her hands
        /// rather than evaporating between the two.
        ///
        /// <para>The item is moved, never copied and never re-stamped: the same <see cref="CatchItem"/>
        /// that landed is the one that stacks, freshness clock and all.</para>
        /// </summary>
        public bool TryGiveCatchTo(IHold hold)
        {
            if (hold == null) return false;
            if (_slots.FirstOf(HandLoad.Catch) is not CarriableCatch held || !held.HasItem) return false;
            // The one storage rule (Core.StowageRule): a catch is General and every hold takes General, so
            // this is the old "full is full" check, asked where the rod rack asks it.
            if (StowageRule.Check(StowageClass.General, StowageRule.ExistingContainer,
                                  hold.UsedUnits, hold.CapacityUnits) != StowRefusal.None) return false;

            CatchItem item = held.Item;
            if (!hold.TryAdd(item)) return false;

            RemoveCatchFromHand(held);

            // ⚠️ THIS is where FishCaught belongs on the in-hand path, and it is easy to leave out — the
            // catch source no longer publishes it (it did not put anything in a hold), so if this line is
            // missing, nothing does. The event means "a catch entered a hold": the hold-fill renderers
            // re-read the container on it, the onboarding director counts clams with it, the deck
            // presenters re-stack. Without it a clam dug the new way would be in the pail and invisible to
            // every one of them.
            // Moved, not caught: the catch was announced when it came into his hand.
            EventBus.Publish(new FishCaught(item, fresh: false));

            return true;
        }

        /// <inheritdoc/>
        public bool TryTakeFromHand(out CatchItem item)
        {
            item = default;
            if (_slots.FirstOf(HandLoad.Catch) is not CarriableCatch held || !held.HasItem) return false;

            item = RemoveCatchFromHand(held);
            return true;
        }

        /// <inheritdoc/>
        public bool TryPeekHand(out CatchItem item)
        {
            item = default;
            if (_slots.FirstOf(HandLoad.Catch) is not CarriableCatch held || !held.HasItem) return false;

            item = held.Item;
            return true;
        }

        // One cleanup path for a container handoff and a station taking the loose catch.
        private CatchItem RemoveCatchFromHand(CarriableCatch held)
        {
            UnregisterFoodChoices();
            CatchItem item = held.Take();
            Forget(held);
            DestroyCatch(held);
            _catchMesh?.Hide();
            TakeBackTucked();
            EventBus.Publish(new CatchTakenFromHand(item));
            return item;
        }

        /// <summary>
        /// Put the slung tool back in her hands, if a hand is free. Idempotent and silent when there is
        /// nothing slung — this is called on every path that empties a hand, so "nothing to do" is the
        /// ordinary case.
        /// </summary>
        public void TakeBackSlung()
        {
            ICarriable slung = Slung;
            if (slung == null) return;
            if (_slots.CanTake(HandSlots.LoadOf(slung), needsBothHands: false) != HandSlotRefusal.None) return;

            _slung = null;
            _tuckedForCatch = false;
            if (slung.Transform != null) slung.Transform.gameObject.SetActive(true);
            if (_slots.TryTake(slung, false, PreferredHand(slung), out CarryHandSide side)
                == HandSlotRefusal.None)
            {
                RememberParent(side, _slungParent);
                _slungParent = null;
                _lastTaken = slung;
                NoteTakenUp(slung);
                ApplyCarriedPose();
            }
            else
            {
                Sling(slung);   // unreachable (CanTake agreed a line ago); never leave it in limbo
            }
        }

        /// <summary>The heading the BODY is drawn at right now (compass degrees, 0 = N, CW) — the one
        /// quantity a carried object's facing is derived from. Prefers the iso skin's drawn heading (the
        /// picture on screen); falls back to the four-way walk facing, which is what draws the fisher when
        /// the iso art is missing. Neither present = 0 (north), the null-safe default.</summary>
        public float DrawnHeadingDegrees
        {
            get
            {
                Resolve();
                if (_character != null) return _character.HeadingDegrees;
                if (_walk != null)
                    return CarryMath.HeadingFor(PlayerWalkController.FacingUnitVector(_walk.CurrentFacing));
                return 0f;
            }
        }

        /// <summary>
        /// Lift a container into a hand. Returns <see cref="CarryRefusal.None"/> on success; any other
        /// value means nothing changed and the caller should say so.
        ///
        /// <para>The GameObject is re-parented, never rebuilt — which is exactly why the fill survives a
        /// carry with no code to carry it: the <see cref="FuelLevelPresenter"/> that holds the level is the
        /// same component on the same object throughout. Its previous parent is remembered so
        /// <see cref="TryPlace(ICarriable)"/> can put it back in the region it came from.</para>
        ///
        /// <para>Which hand: the one the RIG prefers for this prop at the heading she is drawn at, when it
        /// is free; the other hand otherwise. Nothing already held is moved to make room.</para>
        /// </summary>
        public CarryRefusal TryPickUp(ICarriable container)
        {
            // The Unity-aware leg of the check is the one that matters: `container == null` on an
            // interface reference misses a destroyed component entirely (see the Carried remarks), and a
            // destroyed one has no transform to re-parent.
            if (container == null || container.Transform == null) return CarryRefusal.NotCarriable;

            // ⚠️ The SLOT verdict is asked first, and the order is the one CarryMath.CanPickUp has always
            // kept: standing over a bulk tank with your hands full, "Your hands are full." is the useful
            // sentence — it names the thing you can do something about. Telling you the ten-thousand-litre
            // tank is too heavy is true, unhelpful, and you knew.
            // How many hands it takes is the thing's own data (IHandsNeeded: a tote, a fish box), never
            // assumed: a two-handed load takes the pair or nothing, and never moves what is held.
            bool bothHands = HandSlots.NeedsBothHands(container);
            HandSlotRefusal verdict = _slots.CanTake(HandSlots.LoadOf(container), bothHands);
            if (verdict == HandSlotRefusal.None && Slung != null && HandSlots.LoadOf(container) == HandLoad.Tool)
                verdict = HandSlotRefusal.OneOfThoseAtATime;   // the one on his back counts
            if (verdict != HandSlotRefusal.None && (!container.IsCarriable || !MakeRoomFor(HandSlots.LoadOf(container), bothHands)))
                return CarryMath.From(verdict);
            if (!container.IsCarriable) return CarryRefusal.NotCarriable;

            HandSlotRefusal refusal =
                _slots.TryTake(container, bothHands, PreferredHand(container),
                               out CarryHandSide side);
            if (refusal != HandSlotRefusal.None) return CarryMath.From(refusal);

            // Lifted off a boat's deck: the deck gives it up (its occupant position, its sprite) and says
            // where it came from before it went aboard, so setting it down ashore again lands it in that
            // region and not under the boat.
            Transform home = container.Transform.parent;
            IDeckSetDown deck = home != null ? home.GetComponentInParent<IDeckSetDown>() : null;
            if (deck != null && deck.TryTakeBack(container, out Transform deckHome)) home = deckHome;
            RememberParent(side, home);
            _lastTaken = container;
            container.OnLifted(this);
            NoteTakenUp(container);
            if (container is CarriableCatch fish) NoteCatchTakenUp(fish);

            container.Transform.SetParent(transform, worldPositionStays: false);
            ApplyCarriedPose();
            return CarryRefusal.None;
        }

        /// <summary>Set down the thing she took up most recently. The no-argument form every press path
        /// used while there was one slot; a candidate that knows WHICH object it is should call
        /// <see cref="TryPlace(ICarriable)"/> so the off hand can be emptied too.</summary>
        public CarryRefusal TryPlace() => TryPlace(Carried);

        /// <summary>
        /// The press path's form: <paramref name="aboard"/> is the actor's mode (OnDeck). Aboard, a thing
        /// goes down on the deck being walked or stays in hand; it never falls through to the ashore
        /// set-down (which would re-parent it to a region while the boat sails off), even when no deck
        /// walk is live under him.
        /// </summary>
        public CarryRefusal TryPlace(ICarriable thing, bool aboard)
        {
            if (!aboard) return TryPlaceAhead(thing);
            if (!TryDeckUnderfoot(out IDeckSetDown underfoot, out Vector3 feetRigLocal, out float deckBearing))
                return TryPlaceOnDeck(thing, null, Vector3.zero, 0f);
            // Under his palm when he bends to it; a refusal is still told for where he stands.
            if (ReachesNow && TryFindDeckSpot(underfoot, feetRigLocal, out Vector3 spot) == DeckSetDownRefusal.None) feetRigLocal = spot;
            return TryPlaceOnDeck(thing, underfoot, feetRigLocal, deckBearing);
        }

        /// <summary>
        /// Set one carried thing down at the fisher's feet. Returns <see cref="CarryRefusal.None"/> on
        /// success; the other hand is untouched either way.
        ///
        /// <para>Valid ground is <see cref="TidalWalkability.IsWalkableNow"/> at the fisher's own position —
        /// the same read the walker gates on, so "somewhere I can stand" and "somewhere I can put this
        /// down" can never disagree. It fails open in a region with no tide gate, which is the right way
        /// round: a can that cannot be put down because a service is not installed is a soft-lock.</para>
        /// </summary>
        public CarryRefusal TryPlace(ICarriable thing)
        {
            if (thing is CarriableTrap) return CarryRefusal.GoesOnAStack;   // his pot leaves his arms only by the stacks
            // Standing on a deck: the thing goes down on THAT deck, in the hull's frame, or stays in hand.
            if (TryDeckUnderfoot(out IDeckSetDown underfoot, out Vector3 feetRigLocal, out float deckBearing))
                return TryPlaceOnDeck(thing, underfoot, feetRigLocal, deckBearing);

            Vector2 feet = transform.position;
            CarryHandSide side = _slots.SideOf(thing);
            CarryRefusal refusal = CarryMath.CanPlace(side != CarryHandSide.None,
                                                      TidalWalkability.IsWalkableNow(feet));
            return refusal != CarryRefusal.None ? refusal : PlaceAshore(thing, feet);
        }

        // Out of his hands and onto the ground at a spot already found good.
        private CarryRefusal PlaceAshore(ICarriable thing, Vector2 spot)
        {
            var fish = thing as CarriableCatch;
            if (fish != null && !RoomForLooseCatch()) return CarryRefusal.TooMuchAbout;
            CarryHandSide side = _slots.SideOf(thing);
            Transform remembered = ParentFor(side);
            bool settles = side == CarryHandSide.Both && HandSlots.NeedsBothHands(thing);
            Forget(thing);

            // Back to the region it came from when that parent is still alive AND still on screen; the
            // scene root otherwise (the region was unloaded or toggled out under it, which is not a
            // reason to refuse the press).
            //
            // ⚠️ The activeInHierarchy leg is not belt-and-braces — it is a real defect the moment
            // anything carriable is standing in a REGION rather than spawned by a dev menu. A region hop
            // does not unload the region you left; it SetActive(false)s its roots. So carrying a tool
            // from St Peters to Nine Mile Creek and setting it down would re-parent it under St Peters'
            // sleeping root: the object survives, inactive — invisible, unregistered from the interact
            // registry, and unrecoverable without going back and re-activating a scene. Dropping to the
            // scene root instead leaves it where the fisher actually stood, which is what she just did.
            Transform parent = remembered != null && remembered.gameObject.activeInHierarchy
                               ? remembered
                               : null;
            thing.Transform.SetParent(parent, worldPositionStays: false);
            if (parent == null) LeaveInThisRegion(thing.Transform.gameObject);
            thing.Transform.position = spot;

            thing.OnPlaced();
            if (thing is ILaidFlatItem laid) laid.LayFlat(DrawnHeadingDegrees);   // lies the way he faced
            NoteSetDownAshore(thing, spot, DrawnHeadingDegrees);
            if (fish != null) NoteCatchSetDown(fish, spot);
            TakeBackTucked();
            // Where it lands is decided above; its picture follows his hands until the set-down lets go.
            if (settles) BeginSettle(thing, spot);
            return CarryRefusal.None;
        }

        // Unparented from him it would stay in the scene he lives in, which no region hop ever hides: a rod
        // left at one harbour then lay at the same spot in every other. It goes to the region he stands in.
        private static void LeaveInThisRegion(GameObject thing)
        {
            Scene region = SceneManager.GetActiveScene();
            if (!Application.isPlaying || !region.IsValid() || !region.isLoaded || thing.scene == region) return;
            SceneManager.MoveGameObjectToScene(thing, region);
        }

        bool IDeckLoadingHands.LoadOnto(IDeckSetDown deck, Vector3 spot) =>
            TryPlaceOnDeck(Carried, deck, spot, 0f) == CarryRefusal.None;

        bool IDeckLoadingHands.LiftFrom(ICarriable item) => TryPickUp(item) == CarryRefusal.None;

        /// <summary>
        /// <b>Set one carried thing down on a boat's deck</b> (<see cref="IDeckSetDown"/>), at his feet in the
        /// hull's frame. The deck decides whether that spot is clear walkable deck on his floor, away from the
        /// helm and from other things, and whether the hull has an occupant position to hide it behind her
        /// wheelhouse; any refusal leaves the thing in his hand. The other hand is untouched either way.
        ///
        /// <para>Public with the deck and his feet handed in, so a test can drive it without a boarded rig;
        /// <see cref="TryPlace(ICarriable)"/> calls it with the deck he is standing on.</para>
        /// </summary>
        /// <param name="feetRigLocal">His feet in the hull's rig metres (deck point and deck height).</param>
        /// <param name="bearingDegrees">Which way he faces off the bow: the thing keeps that bearing on deck.</param>
        public CarryRefusal TryPlaceOnDeck(ICarriable thing, IDeckSetDown deck, Vector3 feetRigLocal,
                                           float bearingDegrees)
        {
            CarryHandSide side = _slots.SideOf(thing);
            if (side == CarryHandSide.None) return CarryRefusal.NothingCarried;
            if (thing is CarriableTrap) return CarryRefusal.GoesOnAStack;
            if (thing is not IDeckSetDownItem item) return CarryRefusal.StaysInHandAboard;
            if (deck == null) return CarryRefusal.NoDeck;

            DeckSetDownRefusal refusal = deck.TryPlace(item, feetRigLocal, bearingDegrees, ParentFor(side));
            if (refusal != DeckSetDownRefusal.None) return CarryMath.From(refusal);

            Forget(thing);
            TakeBackTucked();
            return CarryRefusal.None;
        }

        /// <summary>The deck he is walking right now, his feet on it in rig metres, and which way he faces off
        /// her bow — false ashore, at the helm or in transit (the deck walk runs only while he walks a deck).
        /// The deck is null on a boat that publishes none, which refuses rather than dropping into the sea.</summary>
        private bool TryDeckUnderfoot(out IDeckSetDown deck, out Vector3 feetRigLocal, out float bearingDegrees)
        {
            deck = null;
            feetRigLocal = default;
            bearingDegrees = 0f;
            if (_deckWalk == null) _deckWalk = GetComponent<DeckWalkController>();
            if (_deckWalk == null || !_deckWalk.isActiveAndEnabled) return false;
            Transform boat = _deckWalk.BoatRoot;
            if (boat == null) return false;

            deck = boat.GetComponent<IDeckSetDown>();
            Vector2 stand = _deckWalk.DeckLocalPosition;
            feetRigLocal = new Vector3(stand.x, stand.y, _deckWalk.DeckHeightMeters);
            bearingDegrees = Mathf.DeltaAngle(DeckWalkController.DrawnHeadingDegreesOf(boat), DrawnHeadingDegrees);
            return true;
        }

        private DeckWalkController _deckWalk;

        /// <summary>
        /// Hand one carried thing to a fixture that keeps it (a rod rack's slot) instead of setting it on
        /// the ground. The caller has already asked <see cref="StowageRule.Check"/>; this only moves it.
        /// Returns false, and NOTHING changes, when it is not in her hands or there is no holder — the
        /// thing stays where it legally was.
        ///
        /// <para>No ground check, unlike <see cref="TryPlace(ICarriable)"/>: it is not going on the
        /// ground. Re-parented, never rebuilt, so the object that comes back out is the one that went in.
        /// </para>
        /// </summary>
        public bool TryStowInto(ICarriable thing, Transform holder)
        {
            if (thing is CarriableTrap) return false;   // his pot leaves his arms only by the stacks (LetGoOfPot)
            return StowInto(thing, holder);
        }

        /// <summary>
        /// The stacks' own way for his pot to leave his arms: the ledger has already moved it (onto a stack, over
        /// the side, back at a save), so the picture goes from his hands. Nothing else may let a pot go.
        /// </summary>
        internal bool LetGoOfPot(CarriableTrap pot, Transform holder) => StowInto(pot, holder);

        /// <summary>The bag in his arms has run empty and is no more.</summary>
        internal void LetGoOfSupplyBag(CarriableSupplyBag bag)
        {
            if (_slots.SideOf(bag) == CarryHandSide.None) return;
            Forget(bag);
            TakeBackTucked();
        }

        private bool StowInto(ICarriable thing, Transform holder)
        {
            if (holder == null || thing == null || thing.Transform == null) return false;
            if (_slots.SideOf(thing) == CarryHandSide.None) return false;

            Forget(thing);
            thing.Transform.SetParent(holder, worldPositionStays: false);
            thing.Transform.localPosition = Vector3.zero;
            thing.OnPlaced();
            TakeBackTucked();
            return true;
        }

        private void LateUpdate()
        {
            KeepWaitingHeld();
            KeepGround();
            NoteDryGround();
            StowForTheRide();
            KeepBack(Time.deltaTime);
            KeepBag();
            PoseSettling();
            if (IsCarrying || SeenAcross || Slung != null) ApplyCarriedPose();
            else
            {
                if (_catchMesh != null && _catchMesh.Drawing) _catchMesh.Hide();
                if (_toolMesh != null && _toolMesh.Drawing) _toolMesh.Hide();
                if (_pailMesh != null && _pailMesh.Drawing) _pailMesh.Hide();
            }
        }

        // ---- a hand tool (the clam shovel) as its mesh on the mesh figure (ADR 0053) ---------------

        private HeldRodMesh _toolMesh;
        private bool _toolMeshPosed;

        /// <summary>The hand-tool mesh driver (every tool but the fight's rod), once made. For tests and
        /// plates.</summary>
        public HeldRodMesh ToolMesh => _toolMesh;

        /// <summary>The dig's blade as drawn on the last frame (<see cref="HeldRodMesh.TryTipOverGround"/>),
        /// and where he stands. False while the shovel is not a mesh aimed by the clip (the sprite body,
        /// carried, slung).</summary>
        public bool TryReadDigBlade(out Vector2 ground, out float lift, out Vector2 feet)
        {
            feet = transform.position;
            ground = Vector2.zero;
            lift = 0f;
            return _toolMesh != null && _toolMesh.TryTipOverGround(out ground, out lift);
        }

        /// <summary>
        /// A carried tool that is not the fight's rod (the fight presenter draws that one), as its held mesh
        /// in the mesh figure's hand when its Def asks for it: aimed by the clip's own tool track while he
        /// digs, at the Def's carried aim on a free gait, gripped in the hand it is in. The SAME driver the
        /// rod uses (<see cref="HeldRodMesh"/>); its sprite is held out of the picture exactly while the mesh
        /// draws. Stated every frame; nothing is latched or saved. One hand tool mesh at a time: a second
        /// non-rod tool would keep its sprite (none ships).
        /// </summary>
        private void StateToolMesh(ICarriable carried, CarryHandSide hand)
        {
            if (carried is not CarriableTool tool || tool.Tool == null || _toolMeshPosed) return;
            if (string.Equals(tool.DefId, _fightRodToolId, System.StringComparison.Ordinal)) return;
            GameConfig config = GameServices.Config;
            bool on = config != null && config.MeshHandToolInHand && !ToolsStowed;
            if (!on && _toolMesh == null) return;
            _toolMesh ??= new HeldRodMesh(transform, "HeldToolMesh", IsoCharacterFigureRenderer.HeldReachHandTool);
            CarryHandSide side = MeshHand(CarryHandSide.None, hand, carried);
            string carriedSocket = side == CarryHandSide.Left ? HeldPropSockets.LeftHandTool : HeldPropSockets.RightHandTool;
            float width = config != null ? config.HeldPropLineWidthPx : GameConfig.DefaultHeldPropLineWidthPx;
            // In a hand is in a hand: a tool sharing the pair with a bucket is drawn in ITS hand (the
            // socket above), never slung on his back as though both hands were taken (owner 2026-12-05).
            HeldRodMesh.Use use = ReachesWithOneHand || tool.Tool.StowOnBack ? HeldRodMesh.Use.Reaching : HeldRodMesh.Use.Free;
            _toolMesh.Lay(LyingInHand(tool, out float aside), aside);
            _toolMesh.Turn(TurningToBack(tool));
            if (!_toolMesh.TryDraw(on, tool.Tool, LiveFigure(), width, use, Time.deltaTime, carriedSocket)) return;
            tool.SetDrawnElsewhere(true);
            _toolMeshPosed = true;
        }

        // ---- the pail as its mesh hung from the mesh figure's hand (ADR 0053) -----------------------

        private HeldCatchMesh _pailMesh;
        private bool _pailMeshPosed;
        private Matrix4x4[] _swingWorld;
        private CharacterSkinDef _swingSkin;
        private string _swingClipKey;
        private bool _swingClipKnown;
        private CharacterSkinDef.SkinClip _swingClip;

        /// <summary>The pail mesh hanger, once made. For tests and plates.</summary>
        public HeldCatchMesh PailMesh => _pailMesh;

        /// <summary>
        /// A carried pail as the bucket rig's held mesh at its fill and catch, hung by its bail (the mesh's
        /// grip) from the socket <see cref="TryMeshFigurePose"/> chose, so his legs and the pail sort pixel by
        /// pixel instead of the whole sprite going in front or behind. It swings back from the hand's motion
        /// by the row's numbers. The sprite is held out of the picture exactly while the mesh draws; a pail
        /// with no baked mesh state (the clam hod) keeps it. Stated every frame; nothing is saved.
        /// </summary>
        private void StatePailMesh(ICarriable carried, in CharacterCarryPoseDef.Row row, string socket,
                                   int socketBone, IsoCharacterFigureRenderer figure)
        {
            if (carried is not CarriableBucket bucket || _pailMeshPosed) return;
            GameConfig config = GameServices.Config;
            bool on = config != null && config.MeshPailInHand && !string.IsNullOrEmpty(row.MeshTier);
            if (!on && _pailMesh == null) { bucket.SetDrawnElsewhere(false); return; }
            HeldPropMeshDef def = on ? bucket.HeldMeshFor(row.MeshTier) : null;
            _pailMesh ??= new HeldCatchMesh(transform, "HeldPailMesh", IsoCharacterFigureRenderer.HeldReachCarry);
            float perMetre = def != null && def.PxPerMetre > 0 ? 1f / def.PxPerMetre : 0f;
            float width = config != null ? config.HeldPropLineWidthPx : GameConfig.DefaultHeldPropLineWidthPx;
            var options = new IsoFacetHeldPropMesh.Options { Scale = 1f, LineWidthMeters = width * perMetre };
            // On a handlebar it hangs by the machine's own upright: in a bend it leans with her.
            Quaternion swing = on && !RidesAstride ? PailSwing(row, figure, socketBone) : Quaternion.identity;
            bool drawn = _pailMesh.TryDrawHung(on, def, options, socket, swing, figure);
            bucket.SetDrawnElsewhere(drawn);
            _pailMeshPosed |= drawn;
            if (drawn) _hungPail = carried;
        }

        /// <summary>The row's swing for the frame drawn, from the clip's own socket motion
        /// (<see cref="CarryMath.TryClipSocketVelocity"/>); the identity when it cannot be read.</summary>
        private Quaternion PailSwing(in CharacterCarryPoseDef.Row row, IsoCharacterFigureRenderer figure, int socketBone)
        {
            if (row.MeshSwingDegPerMetrePerSecond <= 0f || row.MeshSwingMaxDeg <= 0f) return Quaternion.identity;
            CharacterSkinDef skin = figure.SkinDef;
            string key = figure.DrawnStateKey;
            if (!ReferenceEquals(skin, _swingSkin) || !ReferenceEquals(key, _swingClipKey))
            {
                _swingSkin = skin;
                _swingClipKey = key;
                _swingClipKnown = skin.TryGetClip(key, out _swingClip);
                if (_swingWorld == null || _swingWorld.Length < skin.BoneCount) _swingWorld = new Matrix4x4[skin.BoneCount];
            }
            if (!_swingClipKnown
                || !CarryMath.TryClipSocketVelocity(_swingClip, skin.Bones, socketBone, figure.DrawnFrame, _swingWorld,
                                                    out Vector3 velocity))
                return Quaternion.identity;
            return CarryMath.HungSwing(velocity, row.MeshSwingDegPerMetrePerSecond, row.MeshSwingMaxDeg);
        }

        // ---- the catch as a mesh on the mesh figure (ADR 0053) -------------------------------------

        private HeldCatchMesh _catchMesh;
        private DeckRiderMeshPresenter _meshPresenter;
        private bool _catchMeshPosed;

        /// <summary>The fish-in-hand mesh, once made. For tests and plates.</summary>
        public HeldCatchMesh CatchMesh => _catchMesh;

        /// <summary>
        /// A carried fish, as its mesh on the hand's socket when the mesh figure draws him and its
        /// species has one (<see cref="HeldCatchMesh"/>); its sprite is hidden while the mesh draws and
        /// shown whenever it does not. <paramref name="hand"/> is the hand the pose path hung it from.
        /// </summary>
        private void StateCatchMesh(ICarriable carried, CarryHandSide hand)
        {
            if (carried is not CarriableCatch fish) return;
            // The fish just landed is drawn by the rod's landing (on the line, then in his fist through the
            // show-catch to the stow, RodFightPresenter at order 101): one fish, never two. Hands hold only one
            // catch, so the one carried is the one landed. Stated every frame, never latched.
            if (_fight != null && _fight.DrawsLandedCatch) { fish.SetSpriteVisible(false); return; }
            if (CatchStillComing) { fish.SetSpriteVisible(false); return; }   // still under the shovel
            float tilt = _acts != null ? CarriableCatch.LyingDegrees * _acts.Lying01(fish) : 0f;
            fish.transform.localRotation = Quaternion.Euler(0f, 0f, tilt);
            GameConfig config = GameServices.Config;
            bool wanted = fish.HeldMesh != null && config != null && config.MeshCatchInHand;
            if (!wanted && _catchMesh == null) { fish.SetSpriteVisible(true); return; }
            _catchMesh ??= new HeldCatchMesh(transform);
            string socket = hand == CarryHandSide.Left ? HeldPropSockets.LeftHandTool : HeldPropSockets.RightHandTool;
            float turn = HeldCatchMesh.TurnToFacingDegrees(fish.HeldMesh, fish.FacingMap, fish.Facing, DrawnHeadingDegrees);
            float scale = HeldCatchMesh.ReadableScale(fish.HeldMesh, fish.HeldMeshScale, config.HeldFishMinLengthPx);
            bool drawn = _catchMesh.TryDraw(config, fish.HeldMesh, scale, socket, turn, LiveFigure(), tilt);
            fish.SetSpriteVisible(!drawn);
            _catchMeshPosed |= drawn;
        }

        /// <summary>The figure drawing him this frame, or null while he is a sprite. The figure was posed
        /// for this frame at order 100, before this component's 102.</summary>
        private IsoCharacterFigureRenderer LiveFigure()
        {
            if (_meshPresenter == null) TryGetComponent(out _meshPresenter);
            DeckRiderMeshPresenter p = _meshPresenter;
            if (p == null || !p.DrawsInsteadOfSprite) return null;
            return p.DrawsAshore ? p.AshoreFigure : p.Figure;
        }

        /// <summary>
        /// State every carried object's pose from the body, every frame: where it hangs, which baked facing
        /// it shows, and which order it draws at. <b>Stated, never accumulated</b> — the deck rider's rule,
        /// for the deck rider's reason. Public so a test can settle the pose without waiting a frame.
        ///
        /// <para><b>The hand a thing is posed from depends on how many she is holding, and that is
        /// deliberate.</b> Alone, a prop is posed from the rig's own RESOLVED row for the facing she is
        /// drawn at — so a fish still moves to the near hand on the away headings, which is the shipped
        /// look and is measured art rather than a rule. Sharing the pair, each prop is posed from the row
        /// for the hand it was actually GIVEN: two things both following a per-facing preference would
        /// meet in the same hand at the headings where they agree.</para>
        /// </summary>
        public void ApplyCarriedPose()
        {
            _catchMeshPosed = _toolMeshPosed = _pailMeshPosed = false;
            _loadsStowed = LoadsStowed;
            PoseEveryCarried();
            PoseAcross();
            StateToolOnBack();
            if (!_catchMeshPosed && _catchMesh != null && _catchMesh.Drawing) _catchMesh.Hide();
            if (!_toolMeshPosed && _toolMesh != null && _toolMesh.Drawing) _toolMesh.Hide();
            if (!_pailMeshPosed)
            {
                // No pail mesh this frame (the sprite body, no socket, the switch off): the sprite draws.
                if (_pailMesh != null && _pailMesh.Drawing) _pailMesh.Hide();
                // Stowed, nothing draws it: the pose path already held the sprite out of the picture.
                if (!_loadsStowed)
                {
                    if (_slots.Right is CarriableBucket rightPail) rightPail.SetDrawnElsewhere(false);
                    if (_slots.Left is CarriableBucket leftPail) leftPail.SetDrawnElsewhere(false);
                }
            }
        }

        private bool _loadsStowed;

        /// <summary>
        /// True while a pail and a held catch are out of the picture: whenever
        /// <see cref="HeldItemsStowed"/> is, and while he swims under the same switch that stows his tools
        /// (<see cref="GameConfig.SwimStowsCarriedTools"/>): neither mesh has a waterline cut, so a pail
        /// hung from a swimming wrist stood out of the sea whole. Tools are governed by
        /// <see cref="ToolsStowed"/>. The hands keep both, so each is back in its hand ashore.
        /// </summary>
        public bool LoadsStowed => StowsLoads(GameServices.Config, StowModesNow);

        /// <summary>The pail-and-catch stow rule on its own: a mode the config stows in, or swimming with
        /// the swim switch on.</summary>
        public static bool StowsLoads(GameConfig config, CarryStowModes now)
            => config != null
               && (CarryStow.Stows(config.CarriedStowModes, now)
                   || (config.SwimStowsCarriedTools && (now & CarryStowModes.Swim) != 0));

        /// <summary>A pail or a catch put out of the picture while the hands are stowed. Its slot is untouched
        /// and its own pose path draws it again the first frame the stow ends.</summary>
        private static void HoldOutOfPicture(ICarriable carried)
        {
            if (carried is CarriableBucket bucket) bucket.SetDrawnElsewhere(true);
            else if (carried is CarriableCatch fish) fish.SetSpriteVisible(false);
            else if (carried is CarriableFuelContainer can) can.SetDrawnElsewhere(true);
        }

        private void PoseEveryCarried()
        {
            _slots.ForgetDestroyed();
            if (_slots.IsEmpty) return;
            Resolve();

            if (_slots.SpansBoth)
            {
                // A cradle is one object across both wrists, and the row that describes it is the rig's
                // own (whose Hand is Both, or — on the shipped table, which bakes no cradle row — one
                // hand). Asking for a named hand here would be asking the table a question about a pose
                // it does not describe.
                Pose(_slots.Right, CarryHandSide.None);
                return;
            }

            bool sharing = _slots.UsedHands >= 2;
            ICarriable right = _slots.Right, left = _slots.Left;
            if (right != null) Pose(right, sharing ? CarryHandSide.Right : CarryHandSide.None);
            if (left != null) Pose(left, sharing ? CarryHandSide.Left : CarryHandSide.None);
        }

        /// <summary>
        /// One carried thing, posed. <paramref name="hand"/> is <see cref="CarryHandSide.None"/> for "no
        /// particular hand — use the rig's resolved row", which is what a thing carried alone gets.
        ///
        /// <para><b>⚠️ The two paths must not be merged into one "compute an offset then apply it".</b>
        /// They disagree about the DRAW ORDER at north, and the table is the one that is right: deriving
        /// the order from the heading puts a small held item behind the body at N, where the wrist is
        /// 0.215 m out and the torso only ~0.115 m half-wide, so the item is really clear of the
        /// silhouette. That is the bug that made a held clam vanish, and it is fixed by taking the rig's
        /// answer rather than by tuning the epsilon in <see cref="CarryMath.AheadOrdersFor"/>.</para>
        /// </summary>
        private void Pose(ICarriable carried, CarryHandSide hand)
        {
            if (carried == null || carried.Transform == null) return;
            StateDrawnByTheFight(carried);
            StateToolMesh(carried, hand);
            if (_loadsStowed && (carried is CarriableBucket || carried is CarriableCatch || carried is CarriableFuelContainer))
            {
                if (!TryHangPail(carried, hand)) HoldOutOfPicture(carried);
                return;
            }
            if (carried is CarriableFuelContainer can) can.SetDrawnElsewhere(false);

            // One load in both hands: between his hands on the frame drawn (CarryHands.TwoHand.cs).
            if (TryTwoHandFigurePose(carried)) return;

            // Both paths are posed off the BODY AS DRAWN: the pin (or the fallback) is measured from her
            // feet in the picture, and aboard the picture is not at this root (DrawnBodyOffsetLocal). The
            // offset is added inside each path, not factored out of them: see the warning above.
            if (TryAnchorRow(carried, hand, out CarryAnchorRow row, out int facingRow))
            {
                carried.Transform.localPosition =
                    _carryAnchors.PinMeters(row, _character.Gait, facingRow, _character.Frame)
                    + DrawnBodyOffsetLocal() + HandTravelLocal(MeshHand(row.Hand, hand, carried));
                carried.ShowFacing(row.ItemFacing);
                RideBodyBand(carried, row.Behind ? -OrdersFor(hand) : OrdersFor(hand));
                StateCatchMesh(carried, MeshHand(row.Hand, hand, carried));
                return;
            }

            if (TryMeshFigurePose(carried, hand)) return;

            carried.Transform.localPosition = FallbackOffset(hand) + DrawnBodyOffsetLocal()
                                                + HandTravelLocal(MeshHand(CarryHandSide.None, hand, carried));

            float heading = DrawnHeadingDegrees;
            carried.ShowFacing(CarryMath.BakedFacingIndex(heading, carried.BakedFacings));
            RideBodyBand(carried, CarryMath.AheadOrdersFor(heading, OrdersFor(hand)));
            StateCatchMesh(carried, MeshHand(CarryHandSide.None, hand, carried));
        }

        /// <summary>The hand a carried mesh hangs from: the one the pose path named, else the rig's row,
        /// else the slot it was given. A cradle (Both) hangs from the right hand: the wrists' midpoint is
        /// inside his body, and a prop must never clip through him.</summary>
        private CarryHandSide MeshHand(CarryHandSide rowHand, CarryHandSide hand, ICarriable carried)
        {
            // What he is taking up or putting down is in the hand that does it.
            if (hand == CarryHandSide.None && ReachesWithOneHand && ReferenceEquals(_acts.Run.Reach.Thing, carried)
                && _acts.Run.Hand != CarryHandSide.Both) return _acts.Run.Hand;
            CarryHandSide side = hand != CarryHandSide.None ? hand
                : rowHand != CarryHandSide.None ? rowHand
                : _slots.SideOf(carried);
            return side == CarryHandSide.Left ? CarryHandSide.Left : CarryHandSide.Right;
        }

        /// <summary>
        /// <b>Hang a carried thing from the mesh figure's own hand</b>, when the figure is drawing him and
        /// the thing's kind has a carry row that names sockets (the pail: <c>carry_L</c> / <c>carry_R</c>,
        /// the rig's grip pins for a bail). False, and nothing written, otherwise: the sprite body, a
        /// thing with no row, a skin without the socket.
        ///
        /// <para><b>Where:</b> the grip on the socket of the hand the thing is actually IN (the slot, or
        /// the shared-pair hand), read off the frame the figure drew this frame. The single fallback
        /// offset hung the pail 0.28 m to screen-right of his feet at every heading, so it hung from his
        /// left hand facing the camera, in front of his stride facing east and behind his back facing
        /// west, with the grip 0.1 to 0.3 m above the hand.</para>
        ///
        /// <para><b>Which side it draws on:</b> the hand's own depth against the body bone, through
        /// <see cref="CarryMath.SideOrdersFor"/>. The heading-only rule put a pail in front of him at
        /// every southward and abeam heading even when it was in his far hand, where his legs pass in
        /// front of it.</para>
        /// </summary>
        private bool TryMeshFigurePose(ICarriable carried, CarryHandSide hand)
        {
            CharacterCarryPoseDef table = CarryPoses();
            if (table == null || !table.TryRow(carried.DefId, out CharacterCarryPoseDef.Row row)) return false;

            CarryHandSide side = hand != CarryHandSide.None ? hand : _slots.SideOf(carried);
            string socket = row.SocketFor(side);
            if (socket == null) return false;

            IsoCharacterFigureRenderer figure = DrawnMeshFigure();
            if (figure == null || figure.SkinDef == null || figure.FacetTransform == null) return false;

            ResolveFigureBones(figure.SkinDef, socket, row.BodyBone, out int socketBone, out int bodyBone);
            if (!figure.TryBonePoint(socketBone, out Vector3 socketFacet)) return false;
            if (!figure.TryBonePoint(bodyBone, out Vector3 bodyFacet)) return false;

            Matrix4x4 facetToWorld = figure.FacetTransform.localToWorldMatrix;
            Vector3 grip = facetToWorld.MultiplyPoint3x4(socketFacet);
            Transform t = carried.Transform;
            float above = row.GripAbovePivotMeters;
            if (row.GripBelowTopMeters > 0f && t.TryGetComponent(out SpriteRenderer worn) && worn.sprite != null)
                above = worn.sprite.bounds.max.y - row.GripBelowTopMeters;
            float drop = above * t.lossyScale.y;
            t.position = new Vector3(grip.x, grip.y - drop, transform.position.z);

            float heading = DrawnHeadingDegrees;
            carried.ShowFacing(CarryMath.BakedFacingIndex(heading, carried.BakedFacings));
            float towardCamera = CarryMath.TowardCameraMetres(facetToWorld, socketFacet, bodyFacet);
            RideBodyBand(carried, CarryMath.SideOrdersFor(towardCamera, row.DepthDeadbandMeters, heading,
                                                          OrdersFor(hand)));
            StatePailMesh(carried, row, socket, socketBone, figure);
            return true;
        }

        /// <summary>The mesh figure drawing him right now (ashore or on a facet hull), or null while his
        /// sprite is the picture.</summary>
        private IsoCharacterFigureRenderer DrawnMeshFigure()
        {
            if (_meshPresenter == null || !_meshPresenter.DrawsInsteadOfSprite) return null;
            return _meshPresenter.DrawsAshore ? _meshPresenter.AshoreFigure : _meshPresenter.Figure;
        }

        /// <summary>The carry-pose table: the wired one, else the shipped one, loaded once.</summary>
        private CharacterCarryPoseDef CarryPoses()
        {
            if (_carryPoses == null && !_carryPosesLoaded)
            {
                _carryPosesLoaded = true;
                _carryPoses = Resources.Load<CharacterCarryPoseDef>(CharacterCarryPoseDef.ResourcesPath);
            }
            return _carryPoses;
        }

        /// <summary>Bone indices for a socket and a body bone, looked up once per skin and name pair, not
        /// per frame (<see cref="CharacterSkinDef.IndexOfBone"/> is a linear scan).</summary>
        private void ResolveFigureBones(CharacterSkinDef skin, string socket, string body,
                                        out int socketBone, out int bodyBone)
        {
            if (!ReferenceEquals(skin, _boneSkin)
                || !string.Equals(socket, _boneSocketId, System.StringComparison.Ordinal)
                || !string.Equals(body, _boneBodyId, System.StringComparison.Ordinal))
            {
                _boneSkin = skin;
                _boneSocketId = socket;
                _boneBodyId = body;
                _socketBone = skin.IndexOfBone(socket);
                _bodyBone = skin.IndexOfBone(body);
            }
            socketBone = _socketBone;
            bodyBone = _bodyBone;
        }

        private bool _carryPosesLoaded;
        private CharacterSkinDef _boneSkin;
        private string _boneSocketId, _boneBodyId;
        private int _socketBone = CharacterSkinDef.NoBone, _bodyBone = CharacterSkinDef.NoBone;

        /// <summary>Wire the carry-pose table (tests, builders); null goes back to the shipped one.</summary>
        public void ConfigureCarryPoses(CharacterCarryPoseDef table)
        {
            _carryPoses = table;
            _carryPosesLoaded = table != null;
        }

        /// <summary>
        /// The fallback pose for a thing with no hand-prop row. The serialized offset is her RIGHT side;
        /// the left slot takes its mirror.
        ///
        /// <para><b>Mirroring is legal HERE and nowhere else in this feature.</b> This number is a greybox
        /// constant someone typed, not a measurement — so reflecting it costs nothing true. A measured
        /// anchor is the opposite case and must never be mirrored: see
        /// <see cref="CarryAnchorTableDef.TryRow(string,int,CarryHandSide,out CarryAnchorRow,out bool)"/>
        /// for why one hand's projected grip is not the other's reflection.</para>
        /// </summary>
        private Vector2 FallbackOffset(CarryHandSide hand)
            => hand == CarryHandSide.Left
                ? new Vector2(-_hipOffsetMeters.x, _hipOffsetMeters.y)
                : _hipOffsetMeters;

        /// <summary>
        /// <b>Where her body is drawn, against this root</b>, in this root's frame. Owner, 2026-11-13:
        /// <i>"lets fix the rod sprite, removing the old floating rod sprite"</i>. Aboard, the root stays on
        /// the hull's LEVEL deck while the body she is drawn with rides the hull's picture: the mesh figure
        /// under the posed mesh, the rider sprite at its ride pose, both down with the tide. A rod pinned
        /// to the root alone hung where her hand would have been at the tide the picture was struck at,
        /// about 1.5 m above her at a spring low. The rider states the offset every frame
        /// (<see cref="DeckRiderVisual.DrawnBodyOffset"/>), so this is a read, never a second model of
        /// the hull; zero with no rider, and zero ashore. XY only: depth never leaks into a prop.
        /// </summary>
        private Vector2 DrawnBodyOffsetLocal()
            => _rider != null ? (Vector2)transform.InverseTransformVector(_rider.DrawnBodyOffset) : Vector2.zero;

        /// <summary>
        /// <b>One rod, not two.</b> While the fight draws its own rod in her hands (the cast and the
        /// fight are a sprite act, ADR 0053 D5), the carried rod tool is held out of the picture; the
        /// moment the fight stops drawing it, it is drawn again. Stated every frame, never latched, and
        /// given back by the tool itself when it is put down (<see cref="CarriableTool.OnPlaced"/>) and
        /// by <see cref="OnDisable"/>.
        /// </summary>
        private void StateDrawnByTheFight(ICarriable carried)
        {
            if (!(carried is CarriableTool tool)) return;
            bool drawnByTheFight = _fight != null && _fight.DrawsRod
                && string.Equals(tool.DefId, _fightRodToolId, System.StringComparison.Ordinal);
            // Stowed while he swims (ToolsStowed): out of the picture the same way, so nothing hangs
            // above the water that is not really there.
            tool.SetDrawnElsewhere(drawnByTheFight || ToolsStowed);
        }

        /// <summary>Whatever the fight was drawing in its place is drawn again: a disabled carrier states
        /// nothing, so it must not leave a rod it hid hidden.</summary>
        private void OnDisable()
        {
            UnregisterFoodChoices();
            UnsubscribeBagSignals();
            UnsubscribeSaveSignals();
            _catchMesh?.Hide();
            _toolMesh?.Hide();
            _pailMesh?.Hide();
            if (_slots.Right is CarriableTool right) right.SetDrawnElsewhere(false);
            if (_slots.Left is CarriableTool left) left.SetDrawnElsewhere(false);
            if (_slots.Right is CarriableBucket rightPail) rightPail.SetDrawnElsewhere(false);
            if (_slots.Left is CarriableBucket leftPail) leftPail.SetDrawnElsewhere(false);
            if (_slots.Right is CarriableFuelContainer rightCan) rightCan.SetDrawnElsewhere(false);
            if (_slots.Left is CarriableFuelContainer leftCan) leftCan.SetDrawnElsewhere(false);
        }

        /// <summary>How far out of the body's sorting band this hand's item draws. The left hand takes one
        /// extra step so two things held at once cannot land on the SAME order, where they would sort by
        /// draw order — a flicker with no owner. Identical to the old behaviour whenever one thing is
        /// held (<see cref="CarryHandSide.None"/>).</summary>
        private int OrdersFor(CarryHandSide hand)
            => hand == CarryHandSide.Left ? _aheadOrders + 1 : _aheadOrders;

        /// <summary>
        /// The hand-prop row for one carried thing, and the facing row it applies at. False means "pose it
        /// the old way", and every false here is an ordinary state rather than a fault.
        ///
        /// <para><b>Why the iso skin is required and not merely preferred.</b> The rows are indexed by the
        /// CHARACTER kit's facing rows and describe the wrists in that kit's pictures. A fisher drawn by
        /// the four-way fallback sheets is not those pictures, and deriving a row index from the heading
        /// instead would mean restating the character kit's bake convention inside a helper that carries
        /// the FUEL kit's (<see cref="CarryMath.FuelKitFacingsAreCounterClockwise"/>) — two art lineages
        /// that agree today by coincidence and are documented as free to disagree. So the facing row is
        /// read off the picture that is actually up (<see cref="IsoCharacterSprite.FacingRow"/>), which is
        /// the same rule the deck rider was rebuilt around, and no skin means no row.</para>
        ///
        /// <para><b>⚠️ And why a SUSPENDED skin is refused too, which is not a corner case.</b> While
        /// another driver has claimed the renderer (<see cref="IsoCharacterSprite.Suspend"/>) the body is
        /// being drawn from a different sheet entirely — <c>CharacterClipPlayer</c>'s board / boardDown /
        /// haul / ladderDown, or the rod-fight animator's cast and land — and this skin's facing row and
        /// frame are frozen at whatever they last were. The table only carries the FREE body's idle, walk
        /// and run wrists, so posing from it through a clip would hang the prop off a wrist the fisher is
        /// not drawing. That is reachable and visible: boarding while carrying is a supported move, and
        /// the <c>board</c> clip's arms travel 19 px over its ten frames.</para>
        ///
        /// <para>The facing-count check is the other half of the same rule: a skin baked at four rows
        /// indexing an eight-row table would pose from a heading the body is not facing, silently and only
        /// at some headings — the worst shape of wrong. Nothing ships at four today; the check costs an
        /// int compare and closes it before it can happen.</para>
        /// </summary>
        private bool TryAnchorRow(ICarriable carried, CarryHandSide hand, out CarryAnchorRow row,
                                  out int facingRow)
        {
            row = default;
            facingRow = 0;

            if (!AnchorsUsable()) return false;
            if (carried is not ICarryAnchored anchored) return false;

            facingRow = _character.FacingRow;
            return _carryAnchors.TryRow(anchored.HandPropKey, facingRow, hand, out row, out _);
        }

        /// <summary>Is the hand-prop table readable for the body as it is drawn RIGHT NOW? Shared by the
        /// pose path and by <see cref="PreferredHand"/> so the two can never disagree about whether the
        /// rig has an answer.</summary>
        private bool AnchorsUsable()
        {
            Resolve();
            if (_carryAnchors == null || _character == null) return false;
            if (!_character.HasArt || _character.IsSuspended) return false;

            CharacterVisualDef visual = _character.Visual;
            return visual != null && visual.FacingCount == _carryAnchors.FacingCount;
        }

        /// <summary>
        /// Which hand the RIG prefers for this thing at the heading she is drawn at — the input
        /// <see cref="HandSlots.TryTake"/> honours when that hand is free.
        ///
        /// <para><see cref="CarryHandSide.Right"/> when the rig has nothing to say (no table, no iso skin,
        /// no row for this prop): it is the rig's own default for every one-handed prop but the rope, and
        /// a preference is only ever a preference — an occupied right hand sends the thing left
        /// anyway.</para>
        /// </summary>
        private CarryHandSide PreferredHand(ICarriable thing)
        {
            if (thing is not ICarryAnchored anchored || !AnchorsUsable()) return CarryHandSide.Right;
            return _carryAnchors.TryRow(anchored.HandPropKey, _character.FacingRow, out CarryAnchorRow row)
                   ? row.Hand
                   : CarryHandSide.Right;
        }

        /// <summary>Put the carried sprite in the body's own live sorting band, this many orders ahead of
        /// it (negative = behind). No order is authored anywhere — the body's Y-sort output this frame is
        /// the datum, ADR 0032.</summary>
        private void RideBodyBand(ICarriable carried, int aheadOrders)
        {
            if (_bodyRenderer == null) return;
            carried.RideSortingBand(_bodyRenderer.sortingLayerID,
                                    _bodyRenderer.sortingOrder + aheadOrders);
        }

        /// <summary>Wire the hand-prop table (the start builder / tests) — the same <c>Configure</c> seam
        /// <see cref="IsoCharacterSprite.Configure"/> offers, and needed for the same reason: EditMode
        /// never runs a builder, so a test states it.</summary>
        public void ConfigureCarryAnchors(CarryAnchorTableDef table) => _carryAnchors = table;

        /// <summary>Wire the catch art table (the builder's seam, and tests').</summary>
        public void ConfigureCatchArt(HiddenHarbours.Art.CatchItemLibrary art) => _catchArt = art;

        /// <summary>The catch art table currently wired, or null. For tests / tooling.</summary>
        public HiddenHarbours.Art.CatchItemLibrary CatchArt => _catchArt;

        /// <summary>The catch art table a landed catch is actually drawn from: the wired one, else the
        /// shared fish art table's (St Peters and Nine Mile Creek were saved before the field existed).
        /// Asked once per landed catch, never per frame.</summary>
        public HiddenHarbours.Art.CatchItemLibrary EffectiveCatchArt
            => FishArtLibrary.ResolveCatchArt(_catchArt, FishArtLibrary.Shared);

        /// <summary>The hand-prop table currently wired, or null. For tests / tooling.</summary>
        public CarryAnchorTableDef CarryAnchors => _carryAnchors;

        // ---- bookkeeping ------------------------------------------------------------------------------

        /// <summary>
        /// Tuck a tool under her arm: it stays parented to the fisher and stays HERS, it simply stops
        /// being posed at a wrist and stops occupying a hand.
        ///
        /// <para>⚠️ Its remembered PARENT travels with it. The hand it vacates is about to be filled by
        /// the catch, whose own <see cref="RememberParent"/> would overwrite the slot — and then the
        /// shovel, once taken back and set down, would land at the scene root instead of in the region it
        /// came from. Invisible until someone carries a tool across a region hop and puts it down.</para>
        /// </summary>
        private void Sling(ICarriable tool)
        {
            _slungParent = ParentFor(_slots.SideOf(tool));
            _slots.Release(tool);
            _slung = tool;
            if (tool.Transform != null) tool.Transform.gameObject.SetActive(false);
        }

        // The rod's landing brings the fish to his left fist (LandedCatchHold). What he has there goes over to his
        // free right hand, so the fish stays in the hand it came to.
        private void FreeTheLandingHand()
        {
            ICarriable inTheWay = _slots.Left;
            if (inTheWay == null || _slots.Right != null || _slots.SpansBoth) return;
            Transform parent = ParentFor(CarryHandSide.Left);
            _slots.Release(inTheWay);
            if (_slots.TryTake(inTheWay, false, CarryHandSide.Right, out CarryHandSide side) == HandSlotRefusal.None)
                RememberParent(side, parent);
        }

        // Where the slung tool hung before it was ever lifted — see Sling.
        private Transform _slungParent;

        /// <summary>Give up a hand and the parent it was remembering, and keep <see cref="Carried"/>
        /// pointing at something that is still held.</summary>
        private void Forget(ICarriable thing)
        {
            CarryHandSide side = _slots.SideOf(thing);
            if (side != CarryHandSide.Right) _placedParents[0] = null;
            if (side != CarryHandSide.Left) _placedParents[1] = null;
            _slots.Release(thing);
            if (ReferenceEquals(_lastTaken, thing)) _lastTaken = null;
        }

        private void RememberParent(CarryHandSide side, Transform parent)
        {
            if (side != CarryHandSide.Right) _placedParents[0] = parent;
            if (side != CarryHandSide.Left) _placedParents[1] = parent;
        }

        private Transform ParentFor(CarryHandSide side)
            => side == CarryHandSide.Left ? _placedParents[0] : _placedParents[1];

        /// <summary>
        /// ⚠️ <c>Destroy()</c> THROWS in edit mode ("Destroy may not be called from edit mode"), and the
        /// give-to-a-hold path is reached by every EditMode test of the stack. <c>Object.Destroy</c> is
        /// also DEFERRED to end of frame in play mode, which would leave a taken-from catch parented to
        /// the fisher for the rest of the frame — harmless, but the immediate form is the honest one here
        /// since the object has already given up its item.
        /// </summary>
        private static void DestroyCatch(CarriableCatch catchObject)
        {
            if (catchObject == null) return;
            if (Application.isPlaying) Destroy(catchObject.gameObject);
            else DestroyImmediate(catchObject.gameObject);
        }

        private void Resolve()
        {
            if (_resolved) return;
            _resolved = true;
            if (_bodyRenderer == null) _bodyRenderer = GetComponent<SpriteRenderer>();
            if (_character == null) _character = GetComponent<IsoCharacterSprite>();
            if (_walk == null) _walk = GetComponent<PlayerWalkController>();
            if (_rider == null) _rider = GetComponent<DeckRiderVisual>();
            if (_fight == null) _fight = GetComponent<RodFightPresenter>();
            if (_meshPresenter == null) _meshPresenter = GetComponent<DeckRiderMeshPresenter>();
            if (_clipPlayer == null) _clipPlayer = GetComponent<CharacterClipPlayer>();
            if (_fixturePose == null) _fixturePose = GetComponent<PlayerFixturePosePresenter>();
            if (_sleep == null) _sleep = GetComponent<PlayerSleepPresenter>();
            if (_drive == null) _drive = GetComponent<PlayerDrivePresenter>();
        }

        private CharacterClipPlayer _clipPlayer;
        private PlayerFixturePosePresenter _fixturePose;
        private PlayerSleepPresenter _sleep;
        private PlayerDrivePresenter _drive;
    }
}
