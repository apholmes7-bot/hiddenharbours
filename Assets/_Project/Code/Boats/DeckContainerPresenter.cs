using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// THE CATCH ON THE DECK (owner's diegetic physical-inventory vision, first slice): a fish tray at a
    /// fixed spot on the deck whose sprite steps through FILL STATES as the hold fills — band a keeper
    /// and the tray visibly gains; sell at the wharf and it empties. No HUD, no counter: the tray IS the
    /// "how full am I?" readout (P2 — the catch you earned sits there looking earned).
    ///
    /// <para><b>A pure read of the hold.</b> This is presentation over today's systems, NOT a container
    /// inventory: the catch still lands through the unchanged <see cref="IHold.TryAdd"/> +
    /// <see cref="FishCaught"/> path and leaves through the market's <see cref="IHold.Clear"/> +
    /// <see cref="CatchSold"/>. Nothing here gates gameplay, owns items, or saves. Which container a
    /// hull carries (tray → the M2 blue totes) and where it sits are hull DATA
    /// (<see cref="BoatHullDef.DeckContainer"/> / <see cref="BoatHullDef.DeckContainerOffset"/>).</para>
    ///
    /// <para><b>Riding the drawn facing.</b> The visible hull is the snap-directional PICTURE: the
    /// physics body yaws continuously, but the player sees one of 8 pre-drawn facings, screen-aligned
    /// (<see cref="DirectionalBoatSprite"/> — whose child renderer is stomped to identity every
    /// LateUpdate, so nothing may anchor to it). This component therefore lives on the PHYSICS ROOT and
    /// places the tray itself: the anchor is authored in the DECK FRAME (x abeam toward starboard, y
    /// along the keel toward the bow) and rotated by <see cref="DirectionalBoatSprite.DrawnHeadingDegrees"/>
    /// each LateUpdate — exactly the frame the deck-walk clamp uses — so when the picture snaps N→NE the
    /// tray JUMPS with it and stays on the same spot of the PICTURED deck (the starboard quarter stays
    /// the starboard quarter at every heading). The tray sprite itself never rotates (screen-upright,
    /// the DirectionalBoatSprite convention). A hull without facing art rides the true heading.</para>
    ///
    /// <para><b>Seams + budget (rules 4/7).</b> Spawned at runtime by its same-module sibling
    /// <see cref="ShipHold"/> (no builder re-run needed; boats without a hold get no tray). Cross-module
    /// input is Core-only: the fill refreshes on <see cref="FishCaught"/> / <see cref="CatchSold"/> /
    /// <see cref="CatchDumped"/> / <see cref="GameLoaded"/> / <see cref="BoatPurchased"/> /
    /// <see cref="GiftGiven"/> (a gift can come off the boat) — event-driven sprite swaps, never a
    /// per-frame poll. LateUpdate only repositions (plus a no-alloc hull ref-compare that catches a
    /// hull swap regardless of bus subscription order). The owner's painted fill states drop into the
    /// Def with zero code change.</para>
    ///
    /// <para><b>No painted art, no tray.</b> A container whose Def carries no fill sprites draws
    /// NOTHING. There used to be a code-built placeholder tray for that case; it is a flat,
    /// screen-upright sprite that does not sit in a mesh hull at most headings, so in play it floated
    /// as a grey rectangle over the water, over the rower's legs or above his head as the boat turned
    /// (the reason the larger hulls were already left without a container). The tray comes back the
    /// moment its painted states are authored.</para>
    ///
    /// <para><b>The ice box.</b> A container with pictures aboard (<see cref="DeckContainerDef.AboardSprites"/>) is
    /// stood on her deck by her <see cref="DeckSetDownHost"/>, exactly like a bucket set down there: it turns, rocks
    /// and is hidden with her. Open, it shows what is in it and its lid leans on it; shut, the lid is on it
    /// (<see cref="DeckIceBox"/>, which asks for a re-read when lid or ice change).</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DeckContainerPresenter : MonoBehaviour
    {
        // Draw-order constant, not balance: above the water/rope band and the hull facing (1), below the
        // worked deck pot (51) and its animals (52) so a pot landed near the tray reads on top of it.
        // INTERNAL so the freshness tag that rides just above the tray (DeckFreshnessTag) can sort
        // against it by name rather than repeating the number.
        internal const int ContainerSortingOrder = 50;

        private ShipHold _hold;                       // same-module sibling on the physics root
        private IBoatHullPresenter _hull;             // the drawn-facing read via the seam (null = smooth hull)
        private SpriteRenderer _renderer;             // the tray child (created once, reused)
        private BoatHullDef _lastHull;                // ref-compare guard so a hull swap re-reads the Def

        // The hold's minimal glanceable FRESHNESS read (M1 §7.3): the tray itself green-shifts with
        // the WORST item's settled spoil (Core RotTint — the same formula the tote fill uses, so the
        // two reads can never disagree). Spoil accrues continuously, so this rides a slow realtime
        // tick rather than the event edges; display only, throttled (rules 5/7). ui-ux owns the
        // eventual richer read (§7.6) — this is the diegetic floor: a rotting tray LOOKS rotting.
        private const float SpoilTickSeconds = 2f;
        private float _nextSpoilTick;

        // ---- pure logic (unit-testable, deterministic) --------------------------------------

        /// <summary>
        /// Map hold fullness onto a fill-state index in [0, <paramref name="stateCount"/>): the EMPTY
        /// state (0) is pinned to an empty hold, the BRIM state (count-1) to a full one, and every
        /// partial fill spreads linearly across the interior states — so one banded keeper always shows
        /// (never reads empty) and only a truly full hold reads brim. With only two states of art, any
        /// partial reads as the fuller state. Degenerate inputs (no capacity, no states) fall to 0.
        /// Pure + static + deterministic (no engine state, no allocation).
        /// </summary>
        public static int FillStateIndex(int usedUnits, int capacityUnits, int stateCount)
        {
            if (stateCount <= 1) return 0;
            if (usedUnits <= 0 || capacityUnits <= 0) return 0;
            if (usedUnits >= capacityUnits) return stateCount - 1;
            if (stateCount == 2) return 1;   // only empty/brim art: anything aboard reads as the fuller state
            float fraction = (float)usedUnits / capacityUnits;
            int idx = 1 + (int)(fraction * (stateCount - 2));
            return Mathf.Min(idx, stateCount - 2);   // partials never touch the pinned brim state
        }

        /// <summary>
        /// A DECK-FRAME offset (x abeam toward starboard, y along the keel toward the bow) expressed as a
        /// boat-relative WORLD offset, for a hull drawn at compass heading
        /// <paramref name="drawnHeadingDeg"/> (0 = North/up, 90 = East, clockwise — the project's bearing
        /// convention). Mirrors the deck-walk clamp's <c>DeckFrameToWorld</c> (Player lane — Boats cannot
        /// reference it; an EditMode parity test keeps the two from drifting). Pure + static.
        /// </summary>
        public static Vector2 DeckOffsetToWorld(Vector2 deckOffset, float drawnHeadingDeg)
        {
            float rad = drawnHeadingDeg * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad), sin = Mathf.Sin(rad);
            return new Vector2(deckOffset.x * cos + deckOffset.y * sin,
                               -deckOffset.x * sin + deckOffset.y * cos);
        }

        // ---- lifecycle ------------------------------------------------------------------------

        private void Awake()
        {
            _hold = GetComponent<ShipHold>();
            // The drawn-facing read goes through the presenter seam (ADR 0022 phase 4), resolved like
            // the deck-walk clamp does; a boat without one rides its true heading (smooth hull).
            _hull = BoatHullPresenterHost.Resolve(gameObject);
        }

        private void OnEnable()
        {
            // The four edges the hold's contents (or its hull) can change on — all Core, no polling:
            // a landed catch, a sale, a load-restore, and a bought hull (capacity + container change).
            EventBus.Subscribe<FishCaught>(OnFishCaught);
            EventBus.Subscribe<CatchSold>(OnCatchSold);
            EventBus.Subscribe<CatchDumped>(OnCatchDumped);
            EventBus.Subscribe<GameLoaded>(OnGameLoaded);
            EventBus.Subscribe<BoatPurchased>(OnBoatPurchased);
            // A gift taken off the boat moves one item with no hold event of its own: re-read at once.
            EventBus.Subscribe<GiftGiven>(OnGiftGiven);
            Refresh();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<FishCaught>(OnFishCaught);
            EventBus.Unsubscribe<CatchSold>(OnCatchSold);
            EventBus.Unsubscribe<CatchDumped>(OnCatchDumped);
            EventBus.Unsubscribe<GameLoaded>(OnGameLoaded);
            EventBus.Unsubscribe<BoatPurchased>(OnBoatPurchased);
            EventBus.Unsubscribe<GiftGiven>(OnGiftGiven);
        }

        private void OnFishCaught(FishCaught _) => Refresh();
        private void OnCatchSold(CatchSold _) => Refresh();
        private void OnCatchDumped(CatchDumped _) => Refresh();   // dumped rubbish empties the tray too
        private void OnGameLoaded(GameLoaded _) => Refresh();
        private void OnBoatPurchased(BoatPurchased _) => Refresh();
        private void OnGiftGiven(GiftGiven _) => Refresh();          // a gift may have come off the boat

        /// <summary>
        /// Where the tray is drawn RIGHT NOW, in world space — the anchor anything riding the container
        /// must use, because the tray jumps with the pictured deck each LateUpdate rather than sitting at
        /// a fixed local offset. With no picture of it yet, the place on her deck where it stands; without a
        /// container at all, the physics root. Read-only; the tray owns its own placement.
        /// </summary>
        public Vector3 ContainerWorldPosition =>
            _renderer != null && _renderer.enabled ? _renderer.transform.position
            : _lastHull != null && _lastHull.DeckContainer != null ? OnHerDeck() : transform.position;

        private void LateUpdate()
        {
            // A hull swap can outrun the bus (subscription order) or bypass it entirely (a direct
            // SetHull) — a reference compare per frame costs nothing and keeps the tray honest.
            BoatHullDef hull = _hold != null ? _hold.Hull : null;
            if (!ReferenceEquals(hull, _lastHull)) Refresh();
            if (_renderer == null || !_renderer.enabled) return;

            // Ride the physics root, sit on the PICTURED deck: the deck-frame anchor rotated by the
            // drawn heading (snapped for a sprite compass, continuous for a mesh hull), the sprite
            // held screen-upright — the deck-walk convention. Read through the live host so a hull
            // swapped under us (the dev picker) is never read through a stale presenter.
            if (_standing == null)
            {
                _renderer.transform.position = OnHerDeck();
            }
            else MoveLid();
            if (_renderer.transform.rotation != Quaternion.identity)
                _renderer.transform.rotation = Quaternion.identity;

            if (Time.unscaledTime >= _nextSpoilTick)
            {
                _nextSpoilTick = Time.unscaledTime + SpoilTickSeconds;
                UpdateSpoilTint();
            }
        }

        // Her pictured deck, turned as she is drawn.
        private Vector3 OnHerDeck()
        {
            float heading = DrawnHull.HeadingOf(Shown(), DirectionalBoatSprite.HeadingDegreesFromBow(transform.up));
            return DrawnHull.RootOf(transform) + DeckOffsetToWorld(_lastHull.DeckContainerOffset, heading);
        }

        // What she is drawn by right now.
        private IBoatHullPresenter Shown()
        {
            if (_shownBy == null) _shownBy = GetComponent<BoatHullPresenterHost>();
            return _shownBy != null && _shownBy.Presenter != null ? _shownBy.Presenter : _hull;
        }

        private BoatHullPresenterHost _shownBy;

        // ---- the fill read (event-time only) ----------------------------------------------------

        /// <summary>Re-read the hold and show the matching fill state. Event-time only (plus the hull
        /// ref-compare edge) — never a per-frame poll. Public so tests/tools can force a re-read.</summary>
        public void Refresh()
        {
            BoatHullDef hull = _hold != null ? _hold.Hull : null;
            _lastHull = hull;
            DeckContainerDef def = hull != null ? hull.DeckContainer : null;
            if (Stand(hull, def)) return;
            if (def == null)
            {
                if (_renderer != null) _renderer.enabled = false;   // no container on this hull → no prop
                return;
            }

            Sprite s = SpriteForFill(def, _hold.UsedUnits, _hold.CapacityUnits);
            if (s == null)
            {
                if (_renderer != null) _renderer.enabled = false;   // no painted fill states → no prop
                return;
            }

            EnsureRenderer();
            if (_renderer.sprite != s) _renderer.sprite = s;
            _renderer.enabled = true;
            UpdateSpoilTint();
        }

        // Her container as a thing that stands on her deck, its lid on it or leaning on it.
        private sealed class Standing : IDeckSetDownItem
        {
            public DeckContainerDef Def;
            public SpriteRenderer Picture, Lid;
            public Vector2 Spot;
            public int Fill, Look;
            public bool Ice;
            public bool Shut;          // where the lid is, or is on its way to
            public bool Aft => Frame >= 3 && Frame <= 5;   // it leans on the side away from the eye: aft when her bow is to us
            public float Under = 1f;   // 0 as it leaves, 1 there
            public int Frame { get; private set; }

            public string DefId => Def.Id;
            public bool IsCarriable => false;
            public Transform Transform => Picture != null ? Picture.transform : null;
            public int BakedFacings => DeckContainerDef.StandingFacings;
            public SpriteRenderer DeckRenderer => Picture;
            public void OnSetDownOnDeck(IDeckSetDown deck) { }
            public void OnLifted(ICarrier carrier) { }
            public void OnPlaced() { }
            public void RideSortingBand(int sortingLayerId, int sortingOrder) { }
            public void ShowDeckHeading(float compassDegrees)
                => ShowFacing(Mathf.RoundToInt(compassDegrees * DeckContainerDef.StandingFacings / 360f));

            public void ShowFacing(int facing)
            {
                Frame = ((facing % DeckContainerDef.StandingFacings) + DeckContainerDef.StandingFacings) % DeckContainerDef.StandingFacings;
                Show();
            }

            public void Show()
            {
                bool there = Under >= 1f;
                Put(Picture, Shut && there ? Def.AboardShut(Frame) : Def.AboardOpen(Fill, Look, Ice, Frame));
                bool lid = !(Shut && there);
                if (Lid.enabled != lid) Lid.enabled = lid;
                if (!lid) return;
                int side = Aft ? (Frame + DeckContainerDef.StandingFacings / 2) % DeckContainerDef.StandingFacings : Frame;
                Put(Lid, there ? Def.LidLeaning(side) : Def.LidOff(Frame));
                int order = Picture.sortingOrder + (!there || Def.LidOverBox[side] ? 1 : -1);
                if (Lid.sortingOrder != order) Lid.sortingOrder = order;
            }

            // How far the lid is from lying on the box: 0 on it, 1 beside it.
            public float Off => Shut ? 1f - Under : Under;

            private static void Put(SpriteRenderer r, Sprite s) { if (r.sprite != s) r.sprite = s; }
        }

        private Standing _standing;
        private SpriteRenderer _lid;
        private DeckIceBox _iceBox;
        private int[] _perLook;

        /// <summary>Where the lid is drawn, for the hand that goes to it: on the box, or beside it.</summary>
        public Vector3 LidWorldPosition
            => _standing == null || (_standing.Shut && _standing.Under >= 1f) ? ContainerWorldPosition
               : _renderer.transform.position + LidOffset(1f, 0f);

        // The lid's middle from the box's foot, as she is drawn: `off` of the way beside it, `high` metres up.
        private Vector3 LidOffset(float off, float high)
        {
            IBoatHullPresenter presenter = Shown();
            float heading = DrawnHull.HeadingOf(presenter, DirectionalBoatSprite.HeadingDegreesFromBow(transform.up));
            float beside = _standing.Def.LidLeansMeters * off * (_standing.Aft ? -1f : 1f);
            return DeckAreaMath.DeckToWorld(new Vector2(0f, beside), high, heading + _standing.Def.AboardBearingDegrees,
                                            presenter != null ? presenter.BakeElevationDegrees : DeckAreaMath.PlanViewElevationDegrees);
        }

        // The lid on its way: up off the box, over, and down beside it; or back.
        private void MoveLid()
        {
            if (_standing.Under >= 1f) return;
            _standing.Under = Mathf.Min(1f, _standing.Under + Time.deltaTime / Mathf.Max(0.001f, _standing.Def.LidTravelSeconds));
            float off = _standing.Off;
            _lid.transform.localPosition = _standing.Under >= 1f ? Vector3.zero
                                           : LidOffset(off, _standing.Def.LidHeightMeters * (1f - off * off));
            _standing.Show();
        }

        // True when she carries a container that is drawn standing on her deck.
        private bool Stand(BoatHullDef hull, DeckContainerDef def)
        {
            var deck = GetComponent<DeckSetDownHost>();
            bool stands = def != null && def.HasAboardPictures && (def.FillSprites == null || def.FillSprites.Length == 0);
            if (_standing != null && (!stands || _standing.Def != def || _standing.Spot != hull.DeckContainerOffset))
            {
                if (deck != null) deck.RemoveFixture();
                _standing = null;
                if (_renderer != null) _renderer.enabled = false;
                if (_lid != null) _lid.enabled = false;
            }
            if (!stands) return false;
            EnsureRenderer();
            _renderer.enabled = true;
            if (_iceBox == null) _iceBox = GetComponent<DeckIceBox>();
            bool shut = _iceBox != null && _iceBox.LidOn;
            bool first = _standing == null;
            if (first)
            {
                if (_lid == null)
                {
                    _lid = new GameObject("Lid").AddComponent<SpriteRenderer>();
                    _lid.transform.SetParent(_renderer.transform, false);
                }
                _lid.transform.localPosition = Vector3.zero;
                _standing = new Standing { Def = def, Picture = _renderer, Lid = _lid, Spot = hull.DeckContainerOffset, Shut = shut };
            }
            else if (_standing.Shut != shut)
            {
                _standing.Shut = shut;
                _standing.Under = 1f - _standing.Under;   // turned round on its way, it goes back from where it is
                if (_standing.Under >= 1f) _standing.Under = 0f;
            }
            _standing.Ice = _iceBox != null && _iceBox.ProtectionActive;
            _standing.Fill = FillStateIndex(_hold.UsedUnits, _hold.CapacityUnits, DeckContainerDef.AboardFills + 1);
            _standing.Look = LookOfTheCatch(def);
            _standing.Show();
            if (first)
                (deck != null ? deck : DeckSetDownHost.EnsureOn(gameObject))
                    .StandFixture(_standing, hull.DeckContainerOffset, def.AboardBearingDegrees, def.AboardHalfSizeMeters, _lid);
            UpdateSpoilTint();
            return true;
        }

        // The look most of what is in it has; the earlier one of two alike.
        private int LookOfTheCatch(DeckContainerDef def)
        {
            if (_perLook == null || _perLook.Length != def.AboardLooks.Length) _perLook = new int[def.AboardLooks.Length];
            System.Array.Clear(_perLook, 0, _perLook.Length);
            var items = _hold.Items;
            int best = 0;
            for (int i = 0; i < items.Count; i++) _perLook[def.LookOf(items[i].SpeciesId)]++;
            for (int i = 1; i < _perLook.Length; i++) if (_perLook[i] > _perLook[best]) best = i;
            return best;
        }

        /// <summary>Tint the tray by the worst item's settled spoil (white when empty/fresh). Reads
        /// through the Core maths only; no allocation on the warm path.</summary>
        private void UpdateSpoilTint()
        {
            if (_renderer == null || !_renderer.enabled || _hold == null) return;

            SpoilContext spoil = SpoilContext.Capture();
            float worst = 0f;
            var items = _hold.Items;
            for (int i = 0; i < items.Count; i++)
            {
                float sp = spoil.SpoilOf(items[i]);
                if (sp > worst) worst = sp;
            }
            Color tint = RotTint.Uniform(worst);
            if (_standing != null && _standing.Shut) tint = Color.white;   // nothing of the catch is seen
            if (_renderer.color != tint) _renderer.color = tint;
        }

        /// <summary>The sprite for a hold fill: the Def's authored fill state (the owner's painted art),
        /// or null when the Def has no fill states or that state is a hole, which means draw nothing.
        /// There is no code-built placeholder: it floated off the mesh hulls as a bare rectangle.
        /// Pure + static (no engine state, no allocation).</summary>
        public static Sprite SpriteForFill(DeckContainerDef def, int used, int capacity)
        {
            if (def == null || def.FillSprites == null || def.FillSprites.Length == 0) return null;
            int idx = FillStateIndex(used, capacity, def.FillSprites.Length);
            return def.FillSprites[idx];
        }

        private void EnsureRenderer()
        {
            if (_renderer != null) return;
            var go = new GameObject("DeckContainer");
            go.transform.SetParent(transform, false);
            _renderer = go.AddComponent<SpriteRenderer>();
            _renderer.sortingOrder = ContainerSortingOrder;
        }
    }
}
