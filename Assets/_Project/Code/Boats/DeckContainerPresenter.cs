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
            _renderer.transform.position = OnHerDeck();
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
            var host = GetComponent<BoatHullPresenterHost>();
            var presenter = (host != null && host.Presenter != null) ? host.Presenter : _hull;
            float heading = DrawnHull.HeadingOf(presenter, DirectionalBoatSprite.HeadingDegreesFromBow(transform.up));
            return DrawnHull.RootOf(transform) + DeckOffsetToWorld(_lastHull.DeckContainerOffset, heading);
        }

        // ---- the fill read (event-time only) ----------------------------------------------------

        /// <summary>Re-read the hold and show the matching fill state. Event-time only (plus the hull
        /// ref-compare edge) — never a per-frame poll. Public so tests/tools can force a re-read.</summary>
        public void Refresh()
        {
            BoatHullDef hull = _hold != null ? _hold.Hull : null;
            _lastHull = hull;
            DeckContainerDef def = hull != null ? hull.DeckContainer : null;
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
