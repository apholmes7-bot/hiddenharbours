using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>Whether an external threshold has a movable leaf. Zero preserves existing assets.</summary>
    public enum BoatInteriorDoorOpeningMode
    {
        Leafed = 0,
        AlwaysOpen = 1,
    }

    /// <summary>An open connection within one sole. It has no cabin transition or interaction.</summary>
    [Serializable]
    public sealed class BoatInteriorPassage
    {
        public string Id = "";
        public string LevelId = "";
        public string RigLevelId = "";
        public float SoleZMeters;
        public string WallAxis = "";
        public float WallAtMeters;
        public Vector2 ApertureMeters;
        public float ClearWidthMeters;
        public float ClearHeightMeters;
        public string Reason = "";
    }

    /// <summary>How a cabin door actually opens — the sidecars' <c>THRESHOLD.mechanism</c>.</summary>
    public enum BoatInteriorDoorMechanism
    {
        /// <summary>A sliding leaf on a track. No swept arc: the collider is the leaf itself, riding
        /// <c>doorOpen * travel</c> along its axis. Lobster, cape, both sport fishers, all 18 variants.</summary>
        Sliding = 0,
        /// <summary>A hinged leaf with a swept arc to keep clear. Dragger, both trawlers, packet, tanker.</summary>
        Hinged = 1,
    }

    /// <summary>
    /// Something standing on a cabin sole that the player cannot walk through — the sidecars'
    /// per-level <c>obstructions</c>.
    ///
    /// <para><b>Carried, not subtracted.</b> The level's <see cref="BoatInteriorLevel.Outline"/> is the
    /// whole sole with no holes cut in it, exactly as the deck sidecars do it: obstructions are listed
    /// beside the polygon and become game-side colliders. That treatment is the owner's 2026-07-22
    /// ruling (`docs/art/rigs/gameplay/README.md`), and it is why a bunk can be waist-high — something
    /// you see over — rather than a hole in the floor.</para>
    /// </summary>
    [Serializable]
    public sealed class BoatInteriorObstruction
    {
        [Tooltip("The sidecar's own id — 'bunk', 'helm_console', 'helm_deck_riser'.")]
        public string Id = "";

        [Tooltip("Plan footprint in hull-local metres (+x starboard, +y bow), as the sidecar states it.")]
        public Vector2[] Footprint = Array.Empty<Vector2>();

        [Tooltip("How far this stands above its own level's sole (m).")]
        public float HeightAboveSoleMeters;

        [Tooltip("The sidecar's own word for what it does to a walker: 'wall' (blocks and hides), " +
                 "'waist_block' (blocks, seen over). Carried verbatim — the runtime rules on it, not this.")]
        public string Treatment = "";
    }

    /// <summary>
    /// One standable plane inside the hull — the sidecars' <c>WALKABLE</c>, one entry per level.
    ///
    /// <para><b>A level is a LAYER, not a place</b> (ADR 0036, carried onto boats by ADR 0038). The
    /// <see cref="SoleZMeters"/> is hull-local height above the keel, so <c>below_sole</c> sitting under
    /// the waterline is simply a smaller z and not a special case.</para>
    /// </summary>
    [Serializable]
    public sealed class BoatInteriorLevel
    {
        [Tooltip("The sidecar's level key — 'house_sole', 'below_sole', 'helm_deck', 'bridge_sole'.")]
        public string Id = "";

        [Tooltip("Height of this sole above the keel, hull-local metres.")]
        public float SoleZMeters;

        [Tooltip("The sole's plan outline in hull-local metres, imported verbatim. No holes: see " +
                 "BoatInteriorObstruction.")]
        public Vector2[] Outline = Array.Empty<Vector2>();

        [Tooltip("What stands on this sole. May be empty — an empty helm deck is data, not a gap.")]
        public BoatInteriorObstruction[] Obstructions = Array.Empty<BoatInteriorObstruction>();

        /// <summary>True when this level has enough vertices to bound anything.</summary>
        public bool IsUsable() => Outline != null && Outline.Length >= 3;
    }

    /// <summary>A door surface at the head of an authored climb, not an indoor sole.</summary>
    [Serializable]
    public sealed class BoatInteriorEntryLanding
    {
        public Vector2 OpeningStart;
        public Vector2 OpeningEnd;
        public Vector2[] UpperPlateau = Array.Empty<Vector2>();
        public float HeightMetres;
        public string RouteId = "";
    }

    /// <summary>
    /// The way in — the sidecars' <c>THRESHOLD</c>, one per interior.
    ///
    /// <para><b>The door is a declaration, not an animation.</b> The kit bakes an 8-frame cue
    /// (<c>doorOpen = k/7</c>, ~70 ms a frame) played reversed on exit; what is carried here is the
    /// frame count and the timing, so whoever plays it does not re-derive them.</para>
    /// </summary>
    [Serializable]
    public sealed class BoatInteriorDoor
    {
        [Tooltip("Optional authored entry surface at the head of this door's stair. Empty means legacy.")]
        public BoatInteriorEntryLanding EntryLanding;
        [Tooltip("Leafed keeps the existing shut-on-load door; AlwaysOpen is an external opening with no leaf.")]
        public BoatInteriorDoorOpeningMode OpeningMode = BoatInteriorDoorOpeningMode.Leafed;
        public string OpeningReason = "";

        [Tooltip("The sidecar's threshold id — 'entry', 'sky_entry'.")]
        public string Id = "";

        [Tooltip("Which end of the hull it is on, as the sidecar says: 'aft', 'fwd'.")]
        public string Side = "";

        [Tooltip("Clear opening width (m) — the leaf, not the whole aperture, on a two-panel slider.")]
        public float ClearWidthMeters;

        [Tooltip("Clear opening height (m).")]
        public float ClearHeightMeters;

        /// <summary>The pull's cone a door carries until the owner tunes it (D1 (a), 2026-09-30).</summary>
        public const float DefaultPullConeDegrees = 30f;
        /// <summary>The pull's reach a door carries until the owner tunes it: one clear width.</summary>
        public const float DefaultPullReachClearWidths = 1f;
        /// <summary>The crossing's cone a door carries until the owner tunes it.</summary>
        public const float DefaultCrossingConeDegrees = 60f;
        /// <summary>The settle a door carries until the owner tunes it.</summary>
        public const float DefaultCrossingSettleSeconds = 0.16f;

        [Header("Walking through (tunable — ≤ 0 means unset: the default is used)")]
        [Tooltip("D1 (a), owner 2026-09-30: how far off the doorway's axis (degrees) a held key may point " +
                 "and still be CARRIED through the opening — steered onto it from anywhere within the " +
                 "pull's reach, and round the furniture just inside on the side the key leans to. Farther " +
                 "off than this, nothing is bent.")]
        public float PullConeDegrees = DefaultPullConeDegrees;

        [Tooltip("D1 (a): how near the threshold the pull reaches, in clear widths of THIS opening — 1 is " +
                 "one clear width (0.74 m on the cape islander).")]
        public float PullReachClearWidths = DefaultPullReachClearWidths;

        [Tooltip("How far off the way through (degrees) a held key may point and still take her across " +
                 "when she stands in the doorway. 60: at least half of her step goes through it. A key " +
                 "further round than this is walking along the wall, not through the door.")]
        public float CrossingConeDegrees = DefaultCrossingConeDegrees;

        [Tooltip("How long (s) after a crossing before this doorway will take her again. What keeps a key " +
                 "rocked back and forth in the doorway from strobing the cabin; a player walking back " +
                 "through on purpose never meets it.")]
        public float CrossingSettleSeconds = DefaultCrossingSettleSeconds;

        /// <summary>The pull's cone in force: the owner's value, or the default where unset.</summary>
        public float PullCone => PullConeDegrees > 0f ? PullConeDegrees : DefaultPullConeDegrees;

        /// <summary>The pull's reach in force, in clear widths.</summary>
        public float PullReach => PullReachClearWidths > 0f ? PullReachClearWidths : DefaultPullReachClearWidths;

        /// <summary>The crossing's cone in force.</summary>
        public float CrossingCone => CrossingConeDegrees > 0f ? CrossingConeDegrees : DefaultCrossingConeDegrees;

        /// <summary>The settle in force.</summary>
        public float CrossingSettle =>
            CrossingSettleSeconds > 0f ? CrossingSettleSeconds : DefaultCrossingSettleSeconds;

        [Tooltip("The sill, hull-local metres (+x starboard, +y bow, +z up). z is the level you walk in " +
                 "onto — the sport fishers' sill sits at MEZZANINE height, so you walk in level.")]
        public Vector3 ThresholdPoint = Vector3.zero;

        [Tooltip("Sliding or hinged. A slider has no hinge axis and the sidecars flag that in their note.")]
        public BoatInteriorDoorMechanism Mechanism = BoatInteriorDoorMechanism.Sliding;

        [Tooltip("The area to keep clear of the moving leaf (or its swept arc), hull-local metres.")]
        public Vector2[] KeepClear = Array.Empty<Vector2>();

        [Tooltip("How many baked frames the open cue has. 8 across this whole kit.")]
        public int CueFrames;

        [Tooltip("Suggested milliseconds per cue frame (~70 across this kit).")]
        public float CueMillisecondsPerFrame;

        [Tooltip("Whether the cue is played backwards to close. True across this kit.")]
        public bool CueReversedOnExit = true;
    }

    /// <summary>A thing you can use inside — the sidecars' <c>INTERACT</c>. Ids are append-only from
    /// the kit forward.</summary>
    [Serializable]
    public sealed class BoatInteriorAnchor
    {
        [Tooltip("The sidecar's id — 'helm', 'bunk', 'locker', 'stove'.")]
        public string Id = "";

        [Tooltip("The verb, as the sidecar names it: 'enter_helm', 'sleep', 'storage', 'cook'.")]
        public string Action = "";

        [Tooltip("Where the player stands to reach it, hull-local metres.")]
        public Vector3 ReachPoint = Vector3.zero;

        [Tooltip("For a bunk: how close the player must stand to be offered it, metres. 0 = the shared setting " +
                 "(GameConfig, Bunk Reach Metres). Smaller in a one-room house, where the shared reach covers " +
                 "the door and the wheel as well.")]
        [Min(0f)] public float ReachMetres;

        [Tooltip("The facings this reads from — the kit's own 8-facing names. Empty means every facing.")]
        public string[] VisibleFacings = Array.Empty<string>();

        // ---- appended 2026-11-14: prep stations and bunk geometry (all optional) ----------------

        /// <summary>The verb a cooktop carries. The trawlers' single <c>galley</c> anchor and the kit's
        /// <c>stove</c> both bake as this, so runtime finds a cooktop by its action, never by its id.</summary>
        public const string ActionCook = "cook";

        /// <summary>The verb a prep station carries: raw food is cut/prepared here, then cooked at an
        /// <see cref="ActionCook"/> anchor (owner ruling 2026-11-14: two steps).</summary>
        public const string ActionPrep = "prep";

        /// <summary>The verb a bunk carries.</summary>
        public const string ActionSleep = "sleep";

        /// <summary>How far (m, hull frame, same level) a prep station may stand from the cooktop it
        /// serves: the stations share one counter, so this is a whole small galley at most.</summary>
        public const float PrepToCookMaxMetres = 1.5f;

        /// <summary>How close (m, hull frame) two sleeping places aboard one hull may come: one
        /// shoulder width. Two sleepers' heads (pillow ends) are never nearer than this, and two bunk
        /// reach points on one level are never nearer either, so the nearest-wins press always tells
        /// the two berths apart (owner ruling 2026-11-15: two players never share one bed).</summary>
        public const float BunkMinSeparationMetres = 0.45f;

        [Tooltip("For a bunk: the interior level its mattress is on. EMPTY means no bunk geometry was " +
                 "given, and the two points below mean nothing.")]
        public string BunkLevel = "";

        [Tooltip("For a bunk: the obstruction (on BunkLevel) its mattress was measured from.")]
        public string BunkObstruction = "";

        [Tooltip("For a bunk: the centre of the mattress top, hull-local metres (z = mattress top).")]
        public Vector3 MattressCentre = Vector3.zero;

        [Tooltip("For a bunk: the middle of the mattress's head edge, hull-local metres. The pillow is " +
                 "on this end; MattressCentre → PillowEnd is the way the sleeper's head points.")]
        public Vector3 PillowEnd = Vector3.zero;

        /// <summary>True when the sidecar gave where this bunk's mattress is and which end the pillow
        /// is on.</summary>
        public bool HasBunkGeometry => !string.IsNullOrEmpty(BunkLevel);

        // ---- appended 2026-11-15: kitchen pieces — food stores, seats, tables (all optional) ----------

        /// <summary>The verb a seat carries: the player sits here (rest short of a bed, and the meal boost
        /// when it is by a table or counter — owner ask 2026-11-15).</summary>
        public const string ActionSit = "sit";

        /// <summary>The verb a table carries. Nobody presses a table; it is here so a seat beside it reads
        /// as a DINING seat (<see cref="KitchenLayout.IsDiningSeat"/>).</summary>
        public const string ActionTable = "table";

        /// <summary>The verb a food store carries (pantry, cooler, fridge); <see cref="KitchenStorageId"/>
        /// names which.</summary>
        public const string ActionFoodStorage = "food_storage";

        /// <summary>How close (m, hull frame, same level) two kitchen reach points (prep, cook, store,
        /// seat) may come. Tighter than a bunk's: the kit's prep and cooktop reaches already stand 0.18 m
        /// apart on the small hulls, along one counter, and the nearest-wins press still tells them apart.</summary>
        public const float KitchenAnchorMinSeparationMetres = 0.15f;

        [Tooltip("For a food store: the KitchenStorageDef id it is ('kitchen_storage.cooler'). Empty otherwise.")]
        public string KitchenStorageId = "";

        [Tooltip("For a seat or a table: the interior level the furniture stands on. EMPTY means no " +
                 "furniture geometry was given, and the two fields below mean nothing.")]
        public string FurnitureLevel = "";

        [Tooltip("For a seat or a table: the drawn obstruction (on FurnitureLevel) it is — the helm seat, " +
                 "the bench, the table.")]
        public string FurnitureObstruction = "";

        [Tooltip("For a seat: where the sitter's hips rest, hull-local metres (z = the cushion or bench " +
                 "top). For a table: the centre of the table top (z = the top).")]
        public Vector3 FurniturePoint = Vector3.zero;

        /// <summary>True when the sidecar gave the furniture this seat or table is drawn as.</summary>
        public bool HasFurnitureGeometry => !string.IsNullOrEmpty(FurnitureLevel);
    }

    /// <summary>
    /// A way between two levels — the sidecars' <c>STAIRS.companionways</c> and their <c>LADDER</c>
    /// legs, carried in one shape because a consumer only needs to know where it starts, where it ends
    /// and which mechanism plays.
    ///
    /// <para><see cref="ToLevel"/> may name a level this def does NOT own: the 53's companionway lands
    /// on <c>bridge_sole</c>, which is an EXTERIOR deck belonging to the hull's own gameplay sidecar.
    /// That is legal and deliberate — an interior stair reaching an outdoor deck is how the flybridge
    /// becomes reachable without a teleport — so the builder resolves route ends against the union of
    /// this def's levels and the hull's DECK ids, never against this def alone.</para>
    ///
    /// <para><b>A route is walkable only when <see cref="Placed"/>.</b> The reader places a companionway
    /// from its opening, its direction and its treads, and a ladder leg from its base and its
    /// <c>connects</c>; the builder then lands each end on the level or deck it names, within
    /// <see cref="BoatInteriorDef.FloorToleranceMetres"/>. Anything short of that — an opening
    /// that names a bulkhead line rather than a hole, a ladder with no base, an end that floats in the
    /// air — leaves the route UNPLACED with its reason in <see cref="NotPlacedBecause"/>. That is honest
    /// absence, not a fault the walk papers over: a hull whose rig was never measured for a way up
    /// offers none, and the reason names what the art must supply.</para>
    /// </summary>
    [Serializable]
    public sealed class BoatInteriorRoute
    {
        [Tooltip("The sidecar's id — 'house_to_below', 'lounge_to_helm_deck', 'flybridge_ladder'.")]
        public string Id = "";

        [Tooltip("Level id this route leaves from.")]
        public string FromLevel = "";

        [Tooltip("Level id it arrives at. MAY be an exterior DECK id — see the class doc.")]
        public string ToLevel = "";

        [Tooltip("What plays it: 'InteriorStair' for a companionway, 'vertical_ladder' for a ladder leg.")]
        public string Mechanism = "";

        [Tooltip("True for a leg that runs up the OUTSIDE of the house — the kit bakes and declares those.")]
        public bool Exterior;

        [Tooltip("Total climb (m), as the sidecar states it.")]
        public float TotalRiseMeters;

        [Tooltip("True when both ends below were placed from the sidecar AND the builder landed each on " +
                 "the level or deck it names. False (the default) is honest absence: the walk offers " +
                 "no way here, and NotPlacedBecause says why.")]
        public bool Placed;

        [Tooltip("Where she stands to take it on FromLevel — hull-local metres, z = that floor's height.")]
        public Vector3 FromPoint = Vector3.zero;

        [Tooltip("Where she stands on ToLevel at the other end — hull-local metres.")]
        public Vector3 ToPoint = Vector3.zero;

        [Serializable]
        public struct EndReach
        {
            [Tooltip("Zero uses the hull reach at the landing point.")]
            [Min(0f)] public float RadiusMetres;
            [Tooltip("Shift the catch in hull metres without moving the arrival point.")]
            public Vector2 OffsetMetres;
        }

        public EndReach FromReach;
        public EndReach ToReach;

        public (Vector3 centre, float radius) CatchAt(bool from, BoatInteriorDef interior)
        {
            Vector3 point = from ? FromPoint : ToPoint;
            EndReach reach = from ? FromReach : ToReach;
            if (reach.RadiusMetres <= 0f) return (point, interior.RouteEndReach);
            return (point + (Vector3)reach.OffsetMetres, reach.RadiusMetres);
        }

        [Tooltip("Why this route is not placed, naming the end and the metres. Empty when Placed.")]
        public string NotPlacedBecause = "";
    }

    /// <summary>
    /// <b>The inside of one hull, as data (ADR 0003, rule 2; the architecture in ADR 0038).</b> One of
    /// these per hull instance, IMPORTED from that hull's
    /// <c>docs/art/rigs/boat-interiors-kit/&lt;stem&gt;.interior.json</c> by
    /// <c>BoatInteriorDefBuilder</c>. Nothing draws a cabin yet — this is the data half only.
    ///
    /// <para><b>Do not author this asset by hand.</b> Same rule and same reason as
    /// <c>BoatDeckDef</c>: the extractor carries the numbers straight through with no human copy step,
    /// because a hand-transcribed constant drifting from the rig is exactly how the baked-anchors JSON
    /// became dead code. The builder overwrites every field below on each run — except the two WALK
    /// TUNABLES (<see cref="FloorToleranceMetres"/>, <see cref="RouteEndReachMetres"/>), which are the
    /// owner's (rule 6): the builder writes their defaults only where they are unset (≤ 0) and keeps
    /// any value above zero.</para>
    ///
    /// <para><b>Two pixel grids live in this kit, and conflating them is the trap.</b> The tanker bakes
    /// at 16 px/m; the rest of the fleet is 32. <see cref="PixelsPerMetre"/> is therefore stated per def,
    /// as its sidecar states it, and the builder REFUSES a sidecar that omits it. Anything compositing
    /// these sheets must read this field rather than assume the fleet default. The METRES never change —
    /// only how many pixels one of them is.</para>
    ///
    /// <para><b>Absence is data, and refusal is louder than absence.</b> A hull with no interior def has
    /// no cabin to enter — she has not been measured, and that is not an error. A hull whose sidecar was
    /// REFUSED at intake (`docs/art/rigs/boat-interiors-intake/s0-verdicts.json`) also has no def, and
    /// that IS an error someone must fix upstream: the builder names it on every run rather than
    /// quietly skipping it.</para>
    ///
    /// <para><b>Why Core.</b> Boats poses the hull and Art draws her, and neither may reference the
    /// other (rule 4) — the same reason <c>HullMeshDef</c> lives here.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Boat Interior", fileName = "BoatInterior")]
    public sealed class BoatInteriorDef : ScriptableObject
    {
        [Header("Identity (imported — see the class doc before editing)")]
        [Tooltip("Stable id, append-only (CLAUDE.md §5): interior.<hull_def_id>, e.g. " +
                 "interior.sport_fisher_convertible_iso — the same hull name deck.<…> uses.")]
        public string Id = "";

        [Tooltip("The hull stems this interior fits, as the sidecar's fits_hulls states them.")]
        public string[] FitsHulls = Array.Empty<string>();

        [Header("Provenance (imported)")]
        [Tooltip("The interior sidecar these rooms were read from, repo-relative.")]
        public string SourceSidecar = "";
        [Tooltip("The interior RENDERER the sidecar was generated by, repo-relative.")]
        public string SourceInteriorRig = "";
        [Tooltip("The EXTERIOR hull rig the rooms were measured against, repo-relative.")]
        public string SourceHullRig = "";
        [Tooltip("The sidecar's derivedFromRigSha256 — the interior renderer's SHA — at import time. " +
                 "The builder refuses a sidecar whose renderer no longer hashes to this.")]
        public string InteriorRigSha256 = "";
        [Tooltip("The sidecar's hullRigSha256 — the exterior loft's SHA — at import time.")]
        public string HullRigSha256 = "";

        [Header("Cell (imported — ⚠️ px/m is PER HULL, see the class doc)")]
        [Tooltip("Pixels per metre this interior bakes at. 32 across the fleet; 16 on the tanker.")]
        public int PixelsPerMetre = 32;
        [Tooltip("The sheet cell in pixels (w, h) — the FULL hull cell, so interior composites under " +
                 "the exterior 1:1.")]
        public Vector2Int CellPixels = Vector2Int.zero;
        [Tooltip("The hull pivot within that cell, pixels.")]
        public Vector2Int PivotPixels = Vector2Int.zero;

        [Header("Geometry (imported)")]
        [Tooltip("The house envelope in hull-local metres — the sidecar's FOOTPRINT. ONE footprint per " +
                 "hull, shared by every level, which is what makes true-to-footprint structurally " +
                 "unable to fail (ADR 0036's property, kept).")]
        public Vector2[] FootprintOutline = Array.Empty<Vector2>();

        [Tooltip("Every standable plane inside her, deepest first is NOT guaranteed — read SoleZMeters.")]
        public BoatInteriorLevel[] Levels = Array.Empty<BoatInteriorLevel>();

        [Tooltip("The way in.")]
        public BoatInteriorDoor Door = new BoatInteriorDoor();

        [Tooltip("Additional doors beyond the main threshold — the 90's skylounge slider onto the aft " +
                 "deck. Empty on every hull with one way in.")]
        public BoatInteriorDoor[] AdditionalDoors = Array.Empty<BoatInteriorDoor>();

        [Tooltip("Open passages within their own sole. These never enter or exit the cabin.")]
        public BoatInteriorPassage[] InternalPassages = Array.Empty<BoatInteriorPassage>();

        [Tooltip("What you can use inside. Ids append-only from the kit forward.")]
        public BoatInteriorAnchor[] Anchors = Array.Empty<BoatInteriorAnchor>();

        [Tooltip("Companionways and ladder legs, interior and exterior alike.")]
        public BoatInteriorRoute[] Routes = Array.Empty<BoatInteriorRoute>();

        /// <summary>The floor tolerance a def carries until the owner tunes it.</summary>
        public const float DefaultFloorToleranceMetres = 0.1f;
        /// <summary>The route-end reach a def carries until the owner tunes it.</summary>
        public const float DefaultRouteEndReachMetres = 0.3f;

        [Header("Walk (tunable — the builder keeps an owner value above zero)")]
        [Tooltip("How far apart (m) two heights may be and still be ONE floor. The builder refuses to " +
                 "place a route whose end sits further than this from the level or deck it names (in " +
                 "plan, or in height), and the walk crosses a doorway or takes a route end only from a " +
                 "floor within this of its height — so a cockpit half a metre under the door never walks " +
                 "her into the saloon above it. ≤ 0 means unset: the default is used.")]
        public float FloorToleranceMetres = DefaultFloorToleranceMetres;

        [Tooltip("How close (m) she must stand to a placed route's end, in plan, to take it. ≤ 0 means " +
                 "unset: the walk uses the default.")]
        public float RouteEndReachMetres = DefaultRouteEndReachMetres;

        /// <summary>The floor tolerance in force: the owner's value, or the default where unset.</summary>
        public float FloorTolerance =>
            FloorToleranceMetres > 0f ? FloorToleranceMetres : DefaultFloorToleranceMetres;

        /// <summary>The route-end reach in force: the owner's value, or the default where unset.</summary>
        public float RouteEndReach =>
            RouteEndReachMetres > 0f ? RouteEndReachMetres : DefaultRouteEndReachMetres;

        [Header("Motion (imported — ADR 0038 proposal 1)")]
        [Tooltip("Whether these sheets ride the hull's rock(i) on the same camera basis. True across " +
                 "this kit: pass the SAME roll/pitch/heave to both renders and registration holds " +
                 "mid-wave. The comfort clamp scales what the INTERIOR is posed with; it never touches " +
                 "the hull, and it is not stored here because it is a player setting, not hull data.")]
        public bool RidesHullRock = true;

        /// <summary>The level with this id, or null. Linear over a handful of levels — no hull in the
        /// kit has more than four.</summary>
        public BoatInteriorLevel Level(string levelId)
        {
            if (Levels == null || string.IsNullOrEmpty(levelId)) return null;
            for (int i = 0; i < Levels.Length; i++)
                if (Levels[i] != null && string.Equals(Levels[i].Id, levelId, StringComparison.Ordinal))
                    return Levels[i];
            return null;
        }

        /// <summary>True when at least one level is usable — the gate a consumer takes the interior
        /// path behind. False means she has no inside to enter, and that is data.</summary>
        public bool HasInterior()
        {
            if (Levels == null) return false;
            for (int i = 0; i < Levels.Length; i++)
                if (Levels[i] != null && Levels[i].IsUsable()) return true;
            return false;
        }

        /// <summary>How many metres one baked pixel is on THIS hull — the tanker's 1/16 against the
        /// fleet's 1/32. Zero px/m would be a builder bug; it reports rather than dividing by it.</summary>
        public float MetresPerPixel => PixelsPerMetre > 0 ? 1f / PixelsPerMetre : 0f;
    }
}
