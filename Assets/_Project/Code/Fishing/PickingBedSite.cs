using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Fishing
{
    /// <summary>
    /// <b>One mussel or oyster bed on the shore</b>, the thing he walks up to at low water and presses the
    /// interact verb on. It hosts the already-tested rule (<see cref="PickingBedSession"/>) and adds nothing
    /// to it: the tide gate, stock, regrowth, licence release and the weight roll are all the session's.
    ///
    /// <para><b>One press, one shellfish, into his hand.</b> The pick goes through Core's
    /// <see cref="ICatchHands"/>, exactly as a dug clam does (<see cref="ClamDig"/>): the shellfish is in his
    /// free hand, and he stows it in the bucket with the carry verb as he does a clam. Where no hands are
    /// published (EditMode, a bare art scene) it falls back to the bucket he carries
    /// (<see cref="GameServices.PlayerHold"/>), the same fallback the clam dig keeps, so nothing is ever
    /// dropped.</para>
    ///
    /// <para><b>The tide decides when it is a thing to act on.</b> <see cref="IsAvailable"/> is true only
    /// while the deterministic water level (Core <see cref="IEnvironmentService.WaterLevelAt"/>) is below the
    /// bed's authored <see cref="PickingBedDef.UncoveredBelowMetres"/>, the bed has stock, and he has a hand
    /// free for a catch. That last condition is what lets the bed claim
    /// <see cref="InteractPriority.ToolTarget"/>: with a bucket held, the press picks into the other hand,
    /// and once a shellfish is in hand the bed steps aside so the same press stows it.</para>
    ///
    /// <para><b>Positions.</b> The bed's position is content (<see cref="PickingBedDef.Position"/>, region
    /// metres). The site stands at that point under its <see cref="PickingBedHost"/>, and the player's world
    /// position is taken into the host's frame before the session compares the two.</para>
    ///
    /// <para><b>Seams.</b> Core only: environment, clock, hands, licences, current region and the EventBus.
    /// No Player, World or Economy class is referenced (rule 4).</para>
    /// </summary>
    public sealed class PickingBedSite : MonoBehaviour, IInteractable
    {
        /// <summary>The one word on the interact prompt.</summary>
        public const string PickVerb = "Pick";

        [SerializeField] private PickingBedDef _bed;
        [SerializeField] private SpriteRenderer _marker;

        private bool _markerCovered;
        private bool _markerStateKnown;

        // The bed-look cache: the picture changes only when a pick lands, a picked shellfish grows back, or
        // the registry refills the beds, so the per-frame read is three comparisons until one of those.
        private bool _lookKnown;
        private int _lookGeneration;
        private double _lookCheckedAt, _lookNextChange;
        private PickingBedLookState _lookState;

        /// <summary>The picture the bed shows now (full, part picked or bare).</summary>
        public PickingBedLookState LookState => _lookState;

        /// <summary>The bed this site hosts.</summary>
        public PickingBedDef Bed => _bed;

        /// <summary>The marker renderer (may be null when the bed has no stand-in art).</summary>
        public SpriteRenderer Marker => _marker;

        /// <summary>Wire the site in one call (host / tests).</summary>
        public void Configure(PickingBedDef bed, SpriteRenderer marker)
        {
            _bed = bed;
            _marker = marker;
            _markerStateKnown = false;
            _lookKnown = false;
            RefreshMarker();
        }

        // ---- the rule, through Core ---------------------------------------------------------------------

        private static double NowSeconds()
        {
            IGameClock clock = GameServices.Clock;
            return clock != null ? clock.TotalSeconds : 0.0;
        }

        /// <summary>The world session's one session for this bed, or null with no bed or no tide.</summary>
        public PickingBedSession Session => _bed == null ? null
            : PickingBedRegistry.SessionFor(_bed, GameServices.Environment, GameServices.SecondsPerDay, NowSeconds());

        /// <summary>The region he is in. Before any region reports (EditMode, a bare scene) the bed's own
        /// region stands in, the fallback <see cref="GameServices.CurrentRegionId"/> asks consumers to use.</summary>
        public string ActiveRegionId => ShoreCatchHandOver.ActiveRegionOr(_bed != null ? _bed.RegionId : null);

        /// <summary>A world position in the bed's own (region) frame: the host's local space.</summary>
        public Vector2 ToBedFrame(Vector2 world)
        {
            Transform frame = transform.parent;
            return frame != null ? (Vector2)frame.InverseTransformPoint(world) : world;
        }

        /// <summary>Preview a pick from <paramref name="worldPosition"/> now. Changes nothing.</summary>
        public PickingBedCheck CheckFrom(Vector2 worldPosition)
        {
            PickingBedSession session = Session;
            if (session == null) return new PickingBedCheck(PickingBedStatus.TideUnavailable, 0);
            return session.Check(ActiveRegionId, ToBedFrame(worldPosition), NowSeconds(),
                GameServices.Licenses);
        }

        /// <summary>
        /// One press: one shellfish into his hand (or bucket, with no hands), or a sentence saying why not.
        /// Returns the session's result. Public so EditMode can drive it without the resolver.
        /// </summary>
        public PickingBedCheck TryPick(Vector2 worldPosition)
        {
            PickingBedSession session = Session;
            if (session == null)
            {
                Say(_bed == null ? "This bed has no shellfish data." : "The tide for this shore is unavailable.");
                return new PickingBedCheck(PickingBedStatus.TideUnavailable, 0);
            }

            double now = NowSeconds();
            Vector2 at = ToBedFrame(worldPosition);
            ILicenseService licences = GameServices.Licenses;
            PickingBedCheck preview = session.Check(ActiveRegionId, at, now, licences);
            if (!preview.CanPick)
            {
                Say(preview.Reason);
                return preview;
            }
            // Picking is steady work, not a heave: the gate's settings decide whether it can ever refuse.
            if (!EffortGate.TryBegin(EffortClass.Moderate)) return preview;

            PickingBedCheck result = session.TryPick(ActiveRegionId, at, now,
                HandsOrBucket(ShoreCatchHandOver.CarriedHold()), licences);
            // A release without a licence already said its own line (UnlicensedCatch.ReleaseAndSay).
            if (result.Kept)
            {
                Debug.Log($"[PickingBed] {_bed.Id}: picked one; {result.Remaining} left.");
                // The beat, as the clam dig signals its dig: the body clip keys off it. The catch above has
                // already landed; nothing waits on this.
                EventBus.Publish(new JuiceMomentCue(JuiceMoment.ShellPick, (Vector2)transform.position, 0f));
                WriteBedsToSave();   // v30: the save holds the pick even if he leaves the shore before saving
            }
            else if (result.Status != PickingBedStatus.ReleasedUnlicensed)
                Say(result.Reason);
            _lookKnown = false;
            RefreshMarker();
            return result;
        }

        /// <summary>Write every bed's row into the live save blob, at the clock's time (save v30). With no save
        /// service nothing is written; with no clock each bed is written as of its last pick.</summary>
        public static void WriteBedsToSave()
        {
            IGameClock clock = GameServices.Clock;
            PickingBedRegistry.WriteTo(GameServices.Save?.Current, clock != null ? clock.TotalSeconds : double.NaN);
        }

        /// <summary>His hands if they are published; otherwise the bucket he carries, as the clam dig does.
        /// Both reads go through <see cref="ShoreCatchHandOver"/>, the one path the clam dig shares.</summary>
        private static ICatchHands HandsOrBucket(IHold carriedBucket)
        {
            if (ShoreCatchHandOver.TryGetCatchHands(out ICatchHands hands)) return hands;
            return carriedBucket != null ? new HoldCatchHands(carriedBucket) : null;
        }

        /// <summary>Is a hand free for a catch? No published hands reads true (the bucket fallback decides).</summary>
        public static bool HasHandForCatch(ICarrier hands)
        {
            if (hands == null) return true;
            if (hands is IHandsCarrier two && two.Slots != null)
                return !two.Slots.SpansBoth && !two.Slots.Holds(HandLoad.Catch);
            ICarriable held = hands.Carried;
            return held == null || HandSlots.LoadOf(held) != HandLoad.Catch;
        }

        /// <summary>Is the bed bare right now? No environment reads as covered (the safe default).</summary>
        public bool IsUncoveredNow()
        {
            IEnvironmentService env = GameServices.Environment;
            return _bed != null && env != null && _bed.IsUncoveredAt(env.WaterLevelAt(NowSeconds()));
        }

        private void Say(string message)
        {
            EventBus.Publish(new DevNotice(message));
            Debug.Log($"[PickingBed] {message}");
        }

        // ---- the marker ---------------------------------------------------------------------------------

        private void Update() => RefreshMarker();

        /// <summary>Put the marker above or under the water as the tide covers the bed, and show the picture
        /// for how much of the bed is left. Only writes on change.</summary>
        public void RefreshMarker()
        {
            if (_marker == null || _bed == null) return;
            RefreshLook();
            bool covered = !IsUncoveredNow();
            if (_markerStateKnown && covered == _markerCovered) return;
            _markerCovered = covered;
            _markerStateKnown = true;
            _marker.sortingOrder = covered ? _bed.MarkerSortingOrderCovered : _bed.MarkerSortingOrderUncovered;
        }

        /// <summary>Re-read the stock and show its picture now, whatever the cache says (tools, plates).</summary>
        public void RefreshLookNow()
        {
            if (_marker == null || _bed == null) return;
            _lookKnown = false;
            RefreshLook();
        }

        /// <summary>
        /// Show the state picture for the stock left now (<see cref="PickingBedDef.LookStateFor"/>). Recomputed
        /// only when something can have changed it: a pick (TryPick clears the cache), the next regrow time
        /// passing, the clock going back, or the registry refilling the beds (a load).
        /// </summary>
        private void RefreshLook()
        {
            if (!_bed.HasStateLook) return;
            double now = NowSeconds();
            if (_lookKnown && _lookGeneration == PickingBedRegistry.Generation
                && now >= _lookCheckedAt && now < _lookNextChange) return;

            int remaining = _bed.Capacity;
            double next = double.PositiveInfinity;
            PickingBedSession session = Session;   // may refill the registry (a rewound clock): read Generation after
            if (session != null && session.TryRemainingAt(now, out int left))
            {
                remaining = left;
                next = session.NextRegrowSeconds(now);
            }
            _lookGeneration = PickingBedRegistry.Generation;
            _lookCheckedAt = now;
            _lookNextChange = next;
            _lookKnown = true;

            _lookState = _bed.LookStateFor(remaining);
            Sprite wanted = _bed.LookSpriteFor(_lookState);
            if (_marker.sprite != wanted) _marker.sprite = wanted;
        }

        // ---- the interact seam --------------------------------------------------------------------------

        /// <inheritdoc/>
        public string Id => _bed != null ? _bed.Id : $"pickingbed#{GetEntityId()}";

        /// <inheritdoc/>
        public Vector2 WorldPosition => transform.position;

        /// <summary>The bed's authored reach.</summary>
        public float ReachMeters => _bed != null ? _bed.ReachMetres : 0f;

        /// <summary>A work-site, gated by <see cref="IsAvailable"/> so it never outranks putting things down
        /// when there is no hand to pick into.</summary>
        public int Priority => InteractPriority.ToolTarget;

        /// <summary>Walked to, not sailed to.</summary>
        public InteractContext Contexts => InteractContext.OnFoot;

        /// <summary>A bed at his feet needs no facing, like the clam hole.</summary>
        public bool RequiresFacing => false;

        /// <summary>Bare, in this region, with stock, and a hand free for the shellfish.</summary>
        public bool IsAvailable
        {
            get
            {
                if (_bed == null || !string.Equals(ActiveRegionId, _bed.RegionId, System.StringComparison.Ordinal)) return false;
                ShoreCatchHandOver.TryGetCarrier(out ICarrier carrier);
                if (!IsUncoveredNow() || !HasHandForCatch(carrier)) return false;
                PickingBedSession session = Session;
                return session != null && session.RemainingAt(NowSeconds()) > 0;
            }
        }

        /// <inheritdoc/>
        public string VerbLabel => PickVerb;

        /// <inheritdoc/>
        public void Interact(in InteractActor actor) => TryPick(actor.Position);

        private void OnEnable()
        {
            Interactables.Register(this);
            _markerStateKnown = false;
            _lookKnown = false;
        }

        private void OnDisable() => Interactables.Unregister(this);

        /// <summary>
        /// The bucket as a pair of hands, for contexts with no hands published. A shellfish offered here goes
        /// straight into the bucket and announces <see cref="FishCaught"/>, which is what that event means
        /// (a catch entered a hold). Nothing can be taken back out through it.
        /// </summary>
        public sealed class HoldCatchHands : ICatchHands
        {
            private readonly IHold _hold;

            public HoldCatchHands(IHold hold) => _hold = hold;

            public bool TryPutInHand(in CatchItem item)
            {
                if (_hold == null || _hold.UsedUnits >= _hold.CapacityUnits || !_hold.TryAdd(item)) return false;
                EventBus.Publish(new FishCaught(item));
                return true;
            }

            public bool TryTakeFromHand(out CatchItem item) { item = default; return false; }

            public bool TryPeekHand(out CatchItem item) { item = default; return false; }
        }
    }
}
