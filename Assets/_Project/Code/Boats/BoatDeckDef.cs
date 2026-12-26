using System;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Boats
{
    /// <summary>What a walkable area IS — the sidecar section it came from.</summary>
    public enum DeckAreaKind
    {
        /// <summary>A <c>DECK</c> polygon: the working sole/foredeck the player walks freely.</summary>
        Deck = 0,
        /// <summary>A <c>WASHBOARD</c> strip: the side deck you CLIMB onto (Space — M2-37's boarding
        /// move, not built here). Carried as data so the climb has bounds to land in; deliberately NOT
        /// part of the free-walk area until that verb exists.</summary>
        Washboard = 1,
    }

    /// <summary>
    /// One walkable polygon in HULL-LOCAL METRES (origin amidships / keel bottom / centreline;
    /// +x starboard, +y bow, +z up — the sidecars' frame, `docs/art/rigs/gameplay/README.md`),
    /// with the cheap runtime form baked alongside it.
    ///
    /// <para><b>Everything here is imported, never typed.</b> <see cref="Outline"/> is the sidecar's
    /// own <c>polygon</c>/<c>polygon3d</c> vertex list; <see cref="HeightPlane"/> and
    /// <see cref="Bounds"/> are computed FROM it at import. Editing these by hand re-opens exactly the
    /// failure the baked-anchors JSON died of (a hand-copied constant drifting from the rig) — re-run
    /// <c>Hidden Harbours ▸ Dev ▸ Boats ▸ Import deck sidecars</c> instead.</para>
    /// </summary>
    [Serializable]
    public sealed class DeckArea
    {
        [Tooltip("The sidecar's own area id — 'cockpit_sole', 'foredeck', 'washboard_port'.")]
        public string Id = "";

        [Tooltip("DECK (walk freely) or WASHBOARD (climb onto — M2-37's Space move).")]
        public DeckAreaKind Kind = DeckAreaKind.Deck;

        [Tooltip("The polygon in hull-local metres, x abeam (+starboard) / y along the keel (+bow), " +
                 "counter-clockwise from above. Imported verbatim from the sidecar.")]
        public Vector2[] Outline = Array.Empty<Vector2>();

        [Tooltip("Player-centre holes subtracted from Outline, without another inset.")]
        public DeckAreaHole[] Holes = Array.Empty<DeckAreaHole>();

        [Tooltip("The area's height as a fitted PLANE: z = x·HeightPlane.x + y·HeightPlane.y + " +
                 "HeightPlane.z (hull-local metres). A flat 'polygon' + 'z' area fits exactly (x,y = 0); " +
                 "a sheer-following 'polygon3d' area fits to within HeightResidualMax. A plane is O(1) " +
                 "per tick where interpolating the authored triples would not be (rule 7).")]
        public Vector3 HeightPlane = Vector3.zero;

        [Tooltip("Worst |authored z − fitted z| over this area's own vertices (m) — the honest error bar " +
                 "on HeightPlane. Reported by the importer; a big number means the deck is not a plane " +
                 "and this area wants a real height field, not a tighter fit.")]
        public float HeightResidualMax;

        [Tooltip("Baked axis-aligned bounds in the hull frame: (minX, minY, maxX, maxY). The cheap " +
                 "reject before the point-in-polygon test.")]
        public Vector4 Bounds = Vector4.zero;

        /// <summary>True when this area has enough vertices to bound anything.</summary>
        public bool IsUsable() => Outline != null && Outline.Length >= 3;

        /// <summary>
        /// Bake an area from authored hull-local (x, y, z) vertices: the plan outline, the fitted
        /// height plane and its error bar, and the AABB the per-tick containment test rejects against.
        /// <b>The one place an area is built</b> — the sidecar importer and the tests both come through
        /// here, so a test can never be pinning a bake the importer does not perform.
        /// </summary>
        public static DeckArea From(string id, DeckAreaKind kind, Vector3[] hullVertices)
        {
            Vector3[] verts = hullVertices ?? Array.Empty<Vector3>();
            var outline = new Vector2[verts.Length];
            for (int i = 0; i < verts.Length; i++) outline[i] = new Vector2(verts[i].x, verts[i].y);

            Vector3 plane = DeckAreaMath.FitHeightPlane(verts);
            return new DeckArea
            {
                Id = id ?? "",
                Kind = kind,
                Outline = outline,
                HeightPlane = plane,
                HeightResidualMax = DeckAreaMath.HeightPlaneResidualMax(verts, plane),
                Bounds = DeckAreaMath.BoundsOf(outline),
            };
        }
    }

    [Serializable]
    public sealed class DeckAreaHole
    {
        public Vector2[] Outline = Array.Empty<Vector2>();
    }

    /// <summary>
    /// A casing standing on her deck (the engine under its lid): nothing is stowed through it, and what stands on
    /// its top stands at <see cref="TopMeters"/>. Her own measurement, read from her sidecar's <c>casings</c>.
    /// </summary>
    [Serializable]
    public sealed class DeckCasing
    {
        [Tooltip("The sidecar's id: engine_casing.")]
        public string Id = "";
        [Tooltip("What it holds. 'engine': its lid must be free wherever the engine is ever opened.")]
        public string Kind = "";
        [Tooltip("Hull-local metres (+x starboard, +y bow): the low corner of its top.")]
        public Vector2 Min;
        [Tooltip("Hull-local metres: the high corner of its top.")]
        public Vector2 Max;
        [Tooltip("The height of its top, hull-local metres.")]
        public float TopMeters;

        public Rect PlanRect => Rect.MinMaxRect(Min.x, Min.y, Max.x, Max.y);
    }

    /// <summary>A named tie-off point in hull-local metres — the sidecars' <c>CLEATS</c>. Carried
    /// through as data for M2-38 (ropes); nothing consumes it yet, by design.</summary>
    [Serializable]
    public sealed class DeckCleat
    {
        [Tooltip("The sidecar's id: bow_1, stern_port, quarter_star…")]
        public string Id = "";
        [Tooltip("The fitting the rig actually models: cleat, samson_post, bow_bitt, bollard, bitt, painter.")]
        public string Type = "";
        [Tooltip("The modelled fitting's box centre, hull-local metres (+x starboard, +y bow, +z up).")]
        public Vector3 PositionMeters = Vector3.zero;
    }

    /// <summary>
    /// <b>Where you can stand on THIS hull — as data, from the rig (ADR 0003, rule 2).</b> One of these
    /// per hull rig, IMPORTED from that rig's <c>docs/art/rigs/gameplay/&lt;rig&gt;.gameplay.json</c>
    /// sidecar by <c>GameplaySidecarImporter</c> and pointed at by <see cref="BoatVisualDef.Deck"/>.
    /// <c>DeckWalkController</c> clamps the on-deck player to
    /// <see cref="Areas"/> instead of the one-size greybox rectangle it used before.
    ///
    /// <para><b>Do not author this asset by hand.</b> The design ruling this slice executes
    /// (`docs/design/deck-boarding-cleats-and-interact-capture.md` §2) is explicit that the extractor
    /// must carry the polygons straight through with <b>no human copy step</b> — the baked-anchors JSON
    /// became dead code precisely because the runtime read a hand-transcribed constant instead. The
    /// importer overwrites every IMPORTED field below on each run; anything typed into one is lost,
    /// which is the point. <b>The one exception is the "Boarding rule" block</b> (freeboard, rails,
    /// the ladder-only flag, boarding points): no sidecar carries those yet, the importer never touches them, and they are
    /// the owner's to tune.</para>
    ///
    /// <para><b>Absence is data, at two levels</b> (the sidecar contract's own rule). A hull with no
    /// sidecar has no <see cref="BoatVisualDef.Deck"/> at all and keeps the greybox rectangle — she has
    /// not been measured, and a rectangle is a better answer than no deck. A hull WITH a sidecar but no
    /// <c>WASHBOARD</c> section simply grows no <see cref="DeckAreaKind.Washboard"/> areas: an open boat
    /// never offers the climb. Neither is an error.</para>
    ///
    /// <para><b>The frame is the rig's, not the screen's.</b> Every number here is hull-local metres and
    /// heading-independent. Projecting them onto the drawn hull — which needs that artwork's own iso
    /// foreshortening — is <see cref="DeckAreaMath"/>'s job, per artwork, never baked in here.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Boat Deck", fileName = "BoatDeck")]
    public sealed class BoatDeckDef : ScriptableObject
    {
        [Header("Identity (imported — see the class doc before editing)")]
        [Tooltip("Stable id, append-only (CLAUDE.md §5): deck.<rig_basename>, e.g. deck.lobster_boat_iso.")]
        public string Id = "";

        [Header("Provenance (imported)")]
        [Tooltip("The sidecar these polygons were read from, repo-relative.")]
        public string SourceSidecar = "";
        [Tooltip("The rig the sidecar was derived from, repo-relative.")]
        public string SourceRig = "";
        [Tooltip("The sidecar's derivedFromRigSha256 at import time. The importer refuses a sidecar whose " +
                 "rig no longer hashes to this (the staleness rule) — this field records what it matched.")]
        public string DerivedFromRigSha256 = "";
        [Tooltip("The hull's LOA in metres as the sidecar states it. Provenance/inspection only — nothing " +
                 "reads it for gameplay.")]
        public float LoaMeters;

        [Header("Geometry (imported)")]
        [Tooltip("Every walkable area on this hull, DECK and WASHBOARD alike, in hull-local metres.")]
        public DeckArea[] Areas = Array.Empty<DeckArea>();

        [Tooltip("The hull's named tie-off points (M2-38 ropes). Data only — nothing consumes it yet.")]
        public DeckCleat[] Cleats = Array.Empty<DeckCleat>();

        [Tooltip("The casings standing on her deck (her engine casing). Pots are stowed around them.")]
        public DeckCasing[] Casings = Array.Empty<DeckCasing>();

        [Header("Stations (imported)")]
        [Tooltip("TRUE when this hull's rig publishes a helm station and it was imported. It is a flag " +
                 "and not a magic value because (0, 0, 0) is a LEGAL station — the hull's own pivot — and " +
                 "a serialized field that is absent from the .asset reads ZERO, which would silently seat " +
                 "every un-imported hull's pilot amidships on her keel.")]
        public bool HasHelmStation;

        [Tooltip("WHERE HER PILOT STANDS TO STEER HER — hull-local metres in the sidecars' frame (origin " +
                 "amidships / keel bottom / centreline; +x starboard, +y bow, +z up), IMPORTED from this " +
                 "hull's rig sidecar by Hidden Harbours ▸ Dev ▸ Boats ▸ Import deck sidecars.\n\n" +
                 "A cape islander's wheelhouse, a console skiff's console, an outboard dory's transom " +
                 "tiller and a rowed dory's oar seat are four different places on four different boats, " +
                 "and before this they shared ONE number on the player (ControlSwitcher._helmLocalOffset, " +
                 "tooltipped 'the tiller at the DORY'S stern'). Never hand-authored, for the reason the " +
                 "class remarks give: the baked-anchors JSON died of a hand-copied constant drifting from " +
                 "its rig.\n\n" +
                 "HasHelmStation false = this hull's rig publishes no station, and the switcher falls back " +
                 "to its own tuned offset and says so once, by name. Absence is data.")]
        public Vector3 HelmStationLocalMeters = Vector3.zero;

        [Tooltip("Which key of the sidecar the station came out of (ANCHORS.helm, STATIONS[id=helm], " +
                 "STATIONS[id=helm_seat]). Provenance only — nothing reads it for gameplay, and it is what " +
                 "the parity test quotes when an asset and its sidecar disagree.")]
        public string HelmStationSource = "";

        [Header("Walkable bounds (baked from the DECK areas)")]
        [Tooltip("Centre of the axis-aligned box enclosing every DECK area, in the deck frame. This is " +
                 "what DeckStance publishes as DeckCenter, so consumers that grade against a rectangle " +
                 "(the fight's deck-angle term) grade against THIS hull's box instead of the dory's.")]
        public Vector2 WalkCenter = Vector2.zero;
        [Tooltip("Half-extents of that box (m; x = half-beam of the walk area, y = half its length).")]
        public Vector2 WalkHalfExtents = Vector2.zero;

        // ---- the boarding rule (AUTHORED — the one block on this asset a person edits) --------------
        //
        // ⚠ Everything above is imported and the importer rewrites it. These three are NOT in any
        // sidecar yet and no importer assigns them. DeckSidecarImporter updates the existing asset in
        // place; HullWalkSidecarImporter rebuilds the deck and overwrites the asset, so it carries this
        // block across with CopyAuthoredBoardingRuleFrom first. Either way they survive a re-import. They are the owner's dials for "only ladders, and rails stop you
        // jumping in" (2026-11-13). If a later slice teaches the sidecars to carry them, the importer
        // takes them over and this note goes.

        [Header("Boarding rule (AUTHORED — owner-tunable; the importer leaves these alone)")]
        [Tooltip("How high the TOP OF HER SIDE (gunwale / bulwark / rail cap) stands above the water at " +
                 "the lowest point of her sheer, in metres — the wall a swimmer has to get over. Seeded " +
                 "from her lowest gunwale cleat's height minus her hull mesh's resting draft. Over " +
                 "GameConfig.ClimbAnywhereMaxFreeboardMetres she is climbed from the water only at a " +
                 "boarding point below.")]
        [Min(0f)] public float BoardingFreeboardMetres;

        [Tooltip("TRUE = her rails block the side: no climbing aboard from the water AND no going over " +
                 "the side except at a boarding point, however low she is. FALSE = you can still go over " +
                 "her side anywhere (every working boat today).")]
        public bool RailsBlockTheSide;

        [Tooltip("TRUE = she is climbed from the water ONLY at a boarding point, whatever her measured " +
                 "freeboard says (owner, 2026-11-13: the cape islander and the lobster boats 'would " +
                 "definitely be too tall to climb'). Going over her side is NOT affected — that is " +
                 "RailsBlockTheSide. FALSE = the freeboard number alone decides.")]
        public bool ClimbAboardOnlyAtBoardingPoints;

        [Tooltip("Her ladders, swim platforms and rail gates that reach the water. Where climbing " +
                 "aboard is restricted these are the ONLY places to climb out of the water; where her " +
                 "rails block the side they are also the only places to go over it. None = wharf or " +
                 "gangway only.")]
        public BoardingPoint[] BoardingPoints = Array.Empty<BoardingPoint>();

        /// <summary>Copies the AUTHORED boarding block — these four fields and nothing else — from
        /// another deck Def of the same hull. An importer that rebuilds a deck from scratch and then
        /// overwrites the saved asset (<c>HullWalkSidecarImporter</c>) calls this first, so a re-import
        /// never wipes what a person typed. A field added to the block above must be added here.</summary>
        public void CopyAuthoredBoardingRuleFrom(BoatDeckDef authored)
        {
            if (authored == null || ReferenceEquals(authored, this)) return;
            BoardingFreeboardMetres = authored.BoardingFreeboardMetres;
            RailsBlockTheSide = authored.RailsBlockTheSide;
            ClimbAboardOnlyAtBoardingPoints = authored.ClimbAboardOnlyAtBoardingPoints;
            BoardingPoints = authored.BoardingPoints != null
                ? (BoardingPoint[])authored.BoardingPoints.Clone()
                : Array.Empty<BoardingPoint>();
        }

        /// <summary>May a swimmer climb aboard from this spot beside her (deck frame)? Pure pass-through
        /// to <see cref="BoardingRuleMath"/> with this hull's own data; the two limits come from
        /// <c>GameConfig</c>.</summary>
        public BoardingAccess ClimbAccessAt(Vector2 deckLocal, float climbAnywhereMaxFreeboardMetres,
                                            float defaultPointReachMetres)
            => BoardingRuleMath.EvaluateClimb(BoardingFreeboardMetres, RailsBlockTheSide,
                                              ClimbAboardOnlyAtBoardingPoints, BoardingPoints, deckLocal,
                                              climbAnywhereMaxFreeboardMetres, defaultPointReachMetres);

        /// <summary>May a rider go over the side from this spot at her rail (deck frame)? Only her
        /// rails restrict it.</summary>
        public BoardingAccess OverTheSideAccessAt(Vector2 deckLocal, float defaultPointReachMetres)
            => BoardingRuleMath.EvaluateOverTheSide(RailsBlockTheSide, BoardingPoints, deckLocal,
                                                    defaultPointReachMetres);

        /// <summary>True when at least one <see cref="DeckAreaKind.Deck"/> area is usable — the gate
        /// <c>DeckWalkController</c> takes the polygon path behind. False
        /// falls back to the greybox rectangle, loudly in neither direction: absence is data.</summary>
        public bool HasWalkableDeck()
        {
            if (Areas == null) return false;
            for (int i = 0; i < Areas.Length; i++)
                if (Areas[i] != null && Areas[i].Kind == DeckAreaKind.Deck && Areas[i].IsUsable())
                    return true;
            return false;
        }

        /// <summary>True when this hull offers washboards to climb onto (M2-37's Space move). False on
        /// every open boat — and that is the DATA saying so, not a missing import.</summary>
        public bool HasWashboards()
        {
            if (Areas == null) return false;
            for (int i = 0; i < Areas.Length; i++)
                if (Areas[i] != null && Areas[i].Kind == DeckAreaKind.Washboard && Areas[i].IsUsable())
                    return true;
            return false;
        }

        /// <summary>
        /// Clamp a DECK-FRAME point (hull-local metres, x abeam / y toward the bow) onto this hull's
        /// walkable area, and report which area holds it and how high that area stands.
        ///
        /// <para><b>Allocation-free and cheap enough for Update (rule 7).</b> The hint is the area the
        /// caller was standing in last tick: it is tested first, and an inside hit costs one AABB reject
        /// plus one crossing test and returns. The all-areas sweep only runs on a genuine excursion —
        /// which is a player pressing into a rail, not a per-frame cost on a hull they are standing
        /// well inside of.</para>
        /// </summary>
        /// <param name="deckPoint">The candidate position, deck frame (m).</param>
        /// <param name="areaHint">In: the area index to try first (−1 = none). Out: the area the result
        /// lies in or on. Pass the same variable back each tick.</param>
        /// <param name="heightMeters">The clamped point's height above the keel (m), from that area's
        /// fitted plane — this is what lifts the player up-screen onto a raised foredeck.</param>
        /// <param name="includeWashboards">Whether the side decks count as standable. FALSE is what the
        /// walk uses: a washboard is somewhere you CLIMB onto, and that verb (Space) is M2-37's other
        /// half. The parameter exists so the climb can turn it on without re-deriving anything.</param>
        public Vector2 ClampToWalkable(Vector2 deckPoint, ref int areaHint, out float heightMeters,
                                       bool includeWashboards = false)
            => Clamp(deckPoint, ref areaHint, out heightMeters, includeWashboards,
                     false, Vector2.zero, 0f, 0f);

        /// <summary>
        /// ⭐ <b><see cref="ClampToWalkable"/>, held to ONE FLOOR</b> (Phase B, 2026-09-19): the same three
        /// steps in the same order, over only the deck areas that stand at
        /// <paramref name="floorHeightMeters"/> to within <paramref name="toleranceMetres"/>, each measured
        /// at its point nearest <paramref name="floorPoint"/>. Washboards stay out, as they do for the walk.
        ///
        /// <para><b>Why a floor and not an area.</b> A working deck is often several areas at one height —
        /// the trawlers' trawl deck and house alleys at 3.5 m, the packet's seven areas at 5.0 m — and the
        /// plain clamp moves her between them freely. Holding the seat to ONE of them would change where
        /// she lands on every one of those hulls for no reason; holding it to their FLOOR changes only
        /// the hulls whose plan stacks a second floor over the spot. Measured over the fleet at 360
        /// headings (<c>c4_band.py</c>): the two sport fishers, whose plan-first seat was the flybridge or
        /// the foredeck, and the tanker, whose seat stops reaching the 13.875 m catwalk. Every other hull
        /// lands exactly where it did.</para>
        ///
        /// <para>Allocation-free, like its twin. The board seat asks it every tick of the vault.</para>
        /// </summary>
        /// <param name="floorPoint">Where the floor is measured from, deck frame (m) — the spot the caller
        /// named, not the point being clamped.</param>
        /// <param name="floorHeightMeters">The floor's height above the keel (m), from
        /// <see cref="TryFloorNearestHeight"/>.</param>
        /// <param name="toleranceMetres">How far an area may stand from that height and still be the same
        /// floor (m) — the cabin def's own <c>FloorTolerance</c>, never a number of this file's.</param>
        public Vector2 ClampToWalkableOnFloor(Vector2 deckPoint, ref int areaHint, out float heightMeters,
                                              Vector2 floorPoint, float floorHeightMeters, float toleranceMetres)
            => Clamp(deckPoint, ref areaHint, out heightMeters, false,
                     true, floorPoint, floorHeightMeters, Mathf.Max(0f, toleranceMetres));

        /// <summary>
        /// <b>Which deck floor does a spot named at <paramref name="heightMeters"/> mean?</b> The height,
        /// at its point nearest <paramref name="deckPoint"/>, of the DECK area standing nearest that height
        /// — the nearer in plan on a tie, then the first in the def's order. False, with 0, on a hull with
        /// no walkable deck.
        ///
        /// <para>The question a snap asks when its spot was authored in the SCREEN frame at a known height:
        /// the boarding seat is drawn at deck height 0, so the floor it means is the lowest deck under her —
        /// the one she steps down onto from the wharf — however many floors the hull stacks over it.</para>
        /// </summary>
        public bool TryFloorNearestHeight(Vector2 deckPoint, float heightMeters, out float floorHeightMeters)
        {
            floorHeightMeters = 0f;
            if (Areas == null) return false;

            bool found = false;
            float bestGap = float.PositiveInfinity;
            float bestPlanSqr = float.PositiveInfinity;
            for (int i = 0; i < Areas.Length; i++)
            {
                DeckArea a = Areas[i];
                if (!Accepts(a, false)) continue;

                Vector2 q = NearestPointOn(a, deckPoint, out float planSqr);
                float h = DeckAreaMath.HeightAt(a.HeightPlane, q);
                float gap = Mathf.Abs(h - heightMeters);
                if (found && (gap > bestGap || (gap == bestGap && planSqr >= bestPlanSqr))) continue;
                bestGap = gap;
                bestPlanSqr = planSqr;
                floorHeightMeters = h;
                found = true;
            }
            return found;
        }

        /// <summary>The one clamp both public forms are: <paramref name="oneFloor"/> false is
        /// <see cref="ClampToWalkable"/> exactly, operation for operation; true skips every area off the
        /// floor (<see cref="IsOnTheFloor"/>) at each of the three steps, and nothing else.</summary>
        private Vector2 Clamp(Vector2 deckPoint, ref int areaHint, out float heightMeters, bool includeWashboards,
                              bool oneFloor, Vector2 floorPoint, float floorHeightMeters, float toleranceMetres)
        {
            heightMeters = 0f;
            if (Areas == null || Areas.Length == 0) return deckPoint;

            // (1) The hinted area, first and usually last: standing still on a deck is the common case.
            if (areaHint >= 0 && areaHint < Areas.Length)
            {
                DeckArea hinted = Areas[areaHint];
                if (Accepts(hinted, includeWashboards)
                    && (!oneFloor || IsOnTheFloor(hinted, floorPoint, floorHeightMeters, toleranceMetres))
                    && DeckAreaMath.Contains(hinted, deckPoint))
                {
                    heightMeters = DeckAreaMath.HeightAt(hinted.HeightPlane, deckPoint);
                    return deckPoint;
                }
            }

            // (2) Any OTHER area that contains it — stepping from the cockpit onto the foredeck.
            for (int i = 0; i < Areas.Length; i++)
            {
                if (i == areaHint) continue;
                DeckArea a = Areas[i];
                if (!Accepts(a, includeWashboards)) continue;
                if (oneFloor && !IsOnTheFloor(a, floorPoint, floorHeightMeters, toleranceMetres)) continue;
                if (!DeckAreaMath.Contains(a, deckPoint)) continue;
                areaHint = i;
                heightMeters = DeckAreaMath.HeightAt(a.HeightPlane, deckPoint);
                return deckPoint;
            }

            // (3) Outside every area: the nearest point on any of their outlines. Nearest ACROSS all of
            // them, not within the hinted one — walking off the foredeck's forward edge should put you
            // back on the foredeck, but stepping off its aft edge should put you in the cockpit.
            float bestSqr = float.PositiveInfinity;
            Vector2 best = deckPoint;
            int bestArea = -1;
            for (int i = 0; i < Areas.Length; i++)
            {
                DeckArea a = Areas[i];
                if (!Accepts(a, includeWashboards)) continue;
                if (oneFloor && !IsOnTheFloor(a, floorPoint, floorHeightMeters, toleranceMetres)) continue;
                Vector2 p = DeckAreaMath.ClosestPointOnOutline(a, deckPoint, out float sqr);
                if (sqr >= bestSqr) continue;
                bestSqr = sqr;
                best = p;
                bestArea = i;
            }

            if (bestArea < 0) return deckPoint;      // nothing of the requested kind — leave it alone
            areaHint = bestArea;
            heightMeters = DeckAreaMath.HeightAt(Areas[bestArea].HeightPlane, best);
            return best;
        }

        /// <summary>
        /// ⭐ <b>Is this boat-relative WORLD offset over a walkable deck of this hull?</b> The reader for
        /// "is she standing on planking or on water" — and the twin, in the same frame and through the
        /// same projection, of the <see cref="ClampToWalkable"/> the walk is bounded by. Where a walk
        /// clamp and a standable test are two different shapes, one of them lets somebody stand on the
        /// sea; asking both questions of the same polygons is what makes that impossible.
        ///
        /// <para>Exact, and per area: each area's height is its own fitted plane, so
        /// <see cref="DeckAreaMath.TryWorldToDeckOnPlane"/> inverts the projection in closed form and the
        /// crossing test then answers honestly. No tolerance and no iteration — an offset either draws on
        /// her planking or it does not.</para>
        ///
        /// <para><paramref name="includeWashboards"/> follows <see cref="ClampToWalkable"/>'s law: the side
        /// decks are somewhere you CLIMB onto, so they are out by default and the free walk and this test
        /// keep exactly the same bounds.</para>
        /// </summary>
        /// <param name="worldOffset">Position relative to the hull's pivot, screen axes (m).</param>
        /// <param name="drawnHeadingDegrees">The heading the hull PICTURE is drawn at.</param>
        /// <param name="bakeElevationDegrees">That artwork's own foreshortening.</param>
        /// <param name="heightMeters">The deck's height above the keel there (m); 0 when not over a deck.</param>
        /// <param name="includeWashboards">Whether the side decks count. False — the walk's own answer.</param>
        public bool IsOverWalkableDeck(Vector2 worldOffset, float drawnHeadingDegrees,
                                       float bakeElevationDegrees, out float heightMeters,
                                       bool includeWashboards = false)
        {
            heightMeters = 0f;
            if (Areas == null) return false;

            bool found = false;
            for (int i = 0; i < Areas.Length; i++)
            {
                DeckArea a = Areas[i];
                if (a == null || !a.IsUsable()) continue;
                if (a.Kind != DeckAreaKind.Deck && !(includeWashboards && a.Kind == DeckAreaKind.Washboard)) continue;

                if (!DeckAreaMath.TryWorldToDeckOnPlane(worldOffset, a.HeightPlane, drawnHeadingDegrees,
                                                        out Vector2 deckPoint, bakeElevationDegrees)) continue;
                if (!DeckAreaMath.Contains(a, deckPoint) && !OnTheOutline(a, deckPoint)) continue;

                // ⭐ The HIGHEST match, not the first. A raised foredeck 2.3 m over the sole DRAWS across
                // the sole behind it, so at a ¾ bake one screen point genuinely is over two decks — measured
                // on the cape: the sole and the foredeck overlap by up to 2.26 m of height at her turning
                // headings. The surface drawn in FRONT is the one somebody is standing on, and up-screen is
                // up: taking the first match in array order would make the answer depend on import order.
                float h = DeckAreaMath.HeightAt(a.HeightPlane, deckPoint);
                if (found && h <= heightMeters) continue;
                heightMeters = h;
                found = true;
            }
            return found;
        }

        /// <summary>
        /// Is this deck point ON the outline, to within float noise? The edge case that is not an edge
        /// case: <see cref="ClampToWalkable"/> puts a player pressed into a rail EXACTLY on the outline,
        /// and <see cref="DeckAreaMath.Contains"/> says in as many words that "points exactly on an edge
        /// may read either way" — so without this the commonest thing a player does on a small deck
        /// (walk into the rail and stay there) could read as standing on water.
        ///
        /// <para><b>1 mm, and it is a float-noise budget rather than a feel knob.</b> The point has been
        /// through the projection and back, which on this hull costs about 1e-6 m; a millimetre is three
        /// orders above that and thirty times BELOW one pixel at the sheets' 32 px/m, so it can widen her
        /// deck by nothing anybody can see and cannot reach water — the nearest sea to a clamped point is
        /// the length of her freeboard away.</para>
        /// </summary>
        private static bool OnTheOutline(DeckArea area, Vector2 deckPoint)
        {
            DeckAreaMath.ClosestPointOnOutline(area, deckPoint, out float sqrDistance);
            return sqrDistance <= OutlineSkinMetres * OutlineSkinMetres;
        }

        /// <summary>The float-noise skin <see cref="OnTheOutline"/> allows (m). See its remarks.</summary>
        private const float OutlineSkinMetres = 0.001f;

        /// <summary>
        /// ⭐ <b>Seat her on the deck NEAREST where she is — in three dimensions, not in plan</b>
        /// (Phase B, 2026-09-19): the walkable point, over every DECK area, closest to
        /// <paramref name="hullLocal"/> by plan distance and height gap together.
        ///
        /// <para><b>Why <see cref="ClampToWalkable"/> cannot answer this.</b> With no hint it takes the
        /// FIRST area in the import's order that contains the point in plan, which is right on a hull
        /// whose decks never stack and wrong on the sport fishers, where the plan under a doorway is
        /// three floors deep (a deck 2.88 m over the Convertible's sill, a cockpit 0.53 m under it). A
        /// walker coming out of a door, off a ladder or away from a helm KNOWS which floor she was on —
        /// its height — and this is the question that uses it: a floor above her is as far away as its
        /// height gap, so it wins only when there is genuinely nothing nearer.</para>
        ///
        /// <para>Ties keep the first area in the def's order (strictly-less), so the answer is a function
        /// of the data, not of iteration luck. Allocation-free; asked on a seat, never per tick.</para>
        /// </summary>
        /// <param name="hullLocal">Where she is: hull-local metres, z her floor's height above the keel.</param>
        /// <param name="areaHint">Out: the area she was seated on (unchanged when there is none).</param>
        /// <param name="heightMeters">That area's height under the seat (m); 0 when there is none.</param>
        public Vector2 SeatNearest(Vector3 hullLocal, ref int areaHint, out float heightMeters)
        {
            heightMeters = 0f;
            Vector2 p = new Vector2(hullLocal.x, hullLocal.y);
            if (Areas == null) return p;

            float bestScore = float.PositiveInfinity;
            Vector2 best = p;
            int bestArea = -1;
            float bestHeight = 0f;
            for (int i = 0; i < Areas.Length; i++)
            {
                DeckArea a = Areas[i];
                if (!Accepts(a, false)) continue;

                Vector2 q = NearestPointOn(a, p, out float planSqr);
                float h = DeckAreaMath.HeightAt(a.HeightPlane, q);
                float gap = h - hullLocal.z;
                float score = planSqr + gap * gap;
                if (score >= bestScore) continue;
                bestScore = score;
                best = q;
                bestArea = i;
                bestHeight = h;
            }

            if (bestArea < 0) return p;
            areaHint = bestArea;
            heightMeters = bestHeight;
            return best;
        }

        /// <summary>
        /// <b>Is there walkable DECK under <paramref name="hullLocal"/>, to within
        /// <paramref name="toleranceMetres"/> in plan and in height?</b> The deck half of the importer's
        /// landing test (<c>BoatInteriorRouteLanding</c>), asked at run time of the deck the hull actually
        /// wears — so a route end that names a level no picture draws (the tanker's <c>main_deck</c>) is
        /// a place on the deck exactly when there IS deck there, and a stair that lands on nothing is
        /// never taken.
        /// </summary>
        public bool HasFloorAt(Vector3 hullLocal, float toleranceMetres)
        {
            if (Areas == null) return false;
            Vector2 p = new Vector2(hullLocal.x, hullLocal.y);
            float tol = Mathf.Max(0f, toleranceMetres);
            for (int i = 0; i < Areas.Length; i++)
            {
                DeckArea a = Areas[i];
                if (!Accepts(a, false)) continue;
                Vector2 q = NearestPointOn(a, p, out float planSqr);
                if (planSqr > tol * tol) continue;
                if (Mathf.Abs(DeckAreaMath.HeightAt(a.HeightPlane, q) - hullLocal.z) <= tol) return true;
            }
            return false;
        }

        /// <summary>Does <paramref name="a"/> stand at <paramref name="floorHeightMeters"/>, to within
        /// <paramref name="toleranceMetres"/>, at its point nearest <paramref name="floorPoint"/>? The
        /// membership test of <see cref="ClampToWalkableOnFloor"/>.</summary>
        private static bool IsOnTheFloor(DeckArea a, Vector2 floorPoint, float floorHeightMeters, float toleranceMetres)
            => Mathf.Abs(DeckAreaMath.HeightAt(a.HeightPlane, NearestPointOn(a, floorPoint, out _)) - floorHeightMeters)
               <= toleranceMetres;

        /// <summary><paramref name="p"/> itself when the area contains it, else the nearest point of its
        /// outline; <paramref name="planSqr"/> is the squared plan distance between the two.</summary>
        private static Vector2 NearestPointOn(DeckArea a, Vector2 p, out float planSqr)
        {
            if (DeckAreaMath.Contains(a, p)) { planSqr = 0f; return p; }
            return DeckAreaMath.ClosestPointOnOutline(a, p, out planSqr);
        }

        /// <summary>The height (m above the keel) of the area at <paramref name="areaIndex"/> under
        /// <paramref name="deckPoint"/>; 0 for an index that is not an area.</summary>
        public float HeightAt(int areaIndex, Vector2 deckPoint)
            => (Areas != null && areaIndex >= 0 && areaIndex < Areas.Length && Areas[areaIndex] != null)
                ? DeckAreaMath.HeightAt(Areas[areaIndex].HeightPlane, deckPoint)
                : 0f;

        private static bool Accepts(DeckArea a, bool includeWashboards)
            => a != null && a.IsUsable() &&
               (a.Kind == DeckAreaKind.Deck || (includeWashboards && a.Kind == DeckAreaKind.Washboard));
    }
}
