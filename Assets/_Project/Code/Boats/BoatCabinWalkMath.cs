using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// <b>THE CABIN SOLE, AS SOMETHING YOU CAN WALK ABOUT ON</b> — the pure geometry of standing inside a
    /// measured boat interior while the hull she is inside is under way.
    ///
    /// <para><b>Why this exists beside <see cref="DeckAreaMath"/> rather than inside it.</b> A deck and a
    /// cabin sole are the same KIND of thing — a hull-local polygon you stand on, projected onto a hull
    /// the ¾ camera draws — and every line of the transform half is <see cref="DeckAreaMath"/>'s,
    /// unchanged and called rather than copied. What differs is the DATA: a deck is a
    /// <see cref="BoatDeckDef"/> of <c>DeckArea</c>s with fitted height planes, and a cabin level is a
    /// <see cref="BoatInteriorLevel"/> — one flat sole at one <see cref="BoatInteriorLevel.SoleZMeters"/>,
    /// with its furniture listed BESIDE it rather than cut out of it. Those two shapes cannot share a
    /// clamp without one of them pretending to be the other.</para>
    ///
    /// <para><b>⭐ Obstructions BLOCK — both kinds of them, and the def says so in as many words.</b>
    /// <see cref="BoatInteriorObstruction.Treatment"/> is the sidecar's own word: <c>wall</c> ("blocks and
    /// hides") and <c>waist_block</c> ("blocks, seen over"). The difference between them is what you can
    /// SEE over, which is a drawing question; to a walker they are both furniture, and neither is a hole
    /// in the floor. The def's own remark — <i>"carried verbatim — the runtime rules on it, not this"</i>
    /// — is this class ruling on it: an unrecognised treatment blocks too, because a thing the art bothered
    /// to measure and name is a thing that is there.</para>
    ///
    /// <para><b>The clamp slides rather than stopping.</b> Off the sole you are pulled to its nearest edge
    /// (so walking into her side deck-house wall carries you along it); into a locker you are pushed to
    /// the nearest point of ITS outline (so you round the helm console instead of sticking to it). A point
    /// that is still blocked after <see cref="ClearPasses"/> of that — a walker wedged between two pieces
    /// of furniture that touch — keeps the position it came in with, which is what a collider does and the
    /// only answer that cannot put somebody inside a bunk.</para>
    ///
    /// <para><b>⚠ Handedness is a PARAMETER, never an assumption.</b> <see cref="DeckAreaMath"/> bakes the
    /// counter-clockwise convention into its heading argument (it is
    /// <c>MountedRockPoseMath.Project(local, −heading, …)</c>); <see cref="HullLocalAnchor"/> — which is
    /// what puts this cabin's DOOR on screen — picks the sign from the hull's MEASURED
    /// <see cref="HullMeshDef.AzimuthCounterClockwise"/>. If those two disagreed, the player would walk in
    /// a cabin mirrored end for end against the doorway she is trying to reach. So the sign is folded in
    /// once, here, by <see cref="TurntableHeading"/>, and every entry point takes it.</para>
    ///
    /// <para>Pure, static, allocation-free and deterministic — the same discipline as
    /// <see cref="DeckAreaMath"/>, and for the same reason: the rule about where a player may stand is
    /// worth being able to assert without a scene.</para>
    /// </summary>
    public static class BoatCabinWalkMath
    {
        /// <summary>How many times a blocked point is pushed clear before the step is refused outright.
        /// Four, matching <c>DeckWalkController</c>'s own seeding passes: a walker pushed out of one
        /// locker can land in the one beside it, and two adjacent pieces of furniture is the deepest
        /// arrangement any hull in this kit measures.</summary>
        public const int ClearPasses = 4;

        /// <summary>How far past an obstruction's edge a cleared point is put, metres. Small enough to be
        /// invisible and large enough that the crossing test on the next tick cannot report the walker as
        /// still inside the thing they were just pushed out of. Public for the doorway's wall line
        /// (<see cref="BoatCabinThreshold.OnTheWallLineMetres"/>), which has to admit it.</summary>
        public const float ClearEpsilonMetres = 0.001f;

        /// <summary>The side of one cell of the walk grid a cabin sole is measured on, metres: the
        /// narrowest floor that counts as somewhere to stand. The clamp never lands her in a strip of sole
        /// narrower than this (<see cref="PullOntoTheSole"/>); the tests' walk graph rasters every level at
        /// this size.</summary>
        public const double WalkGridCellMetres = 0.02;

        /// <summary>How far aside she is stood when a piece of furniture holds the place she would get down to: a step,
        /// from a wheel to the floor beside its chair. A place farther than this from any clear side is no place on this
        /// floor, and she is stood in the middle of the floor instead.</summary>
        public const float FarthestAsideMetres = 1f;

        /// <summary>The longest piece of a step taken at once, metres. A slow frame's step is longer than her furniture is
        /// deep: taken whole it ends beyond a console, or inside one, and the clamp puts her out at its far side, on
        /// floor she never walked to. In pieces, every frame length walks her the way short frames do. Longer than any
        /// step at 60 frames a second, so those are taken whole.</summary>
        public const float LongestStrideMetres = 0.05f;

        /// <summary>How many equal pieces a step this long is taken in; never under one.</summary>
        public static int StridesIn(float stepMetres)
            => Mathf.Clamp(Mathf.CeilToInt(stepMetres / LongestStrideMetres), 1, MostStrides);

        /// <summary>The most pieces one step is taken in: a tick that long is a stall, not a walk.</summary>
        private const int MostStrides = 64;

        // ---- the frame -------------------------------------------------------------------------------

        /// <summary>
        /// The heading to hand <see cref="DeckAreaMath"/> so that its projection is the one this hull's
        /// art is actually drawn by. <see cref="DeckAreaMath"/> assumes the counter-clockwise convention;
        /// a clockwise-baked hull is the same transform with the turntable run the other way, which is one
        /// negation and not a second projection.
        /// </summary>
        public static float TurntableHeading(float drawnHeadingDegrees, bool azimuthCounterClockwise)
            => azimuthCounterClockwise ? drawnHeadingDegrees : -drawnHeadingDegrees;

        /// <summary>A point on the sole, as a boat-relative WORLD (screen-axis) offset from the hull's
        /// pivot — the same transform, through the same helper, that puts the cabin DOOR where it is.
        /// </summary>
        public static Vector2 ToWorldOffset(Vector2 cabinLocal, float soleZMeters,
                                            float drawnHeadingDegrees, float bakeElevationDegrees,
                                            bool azimuthCounterClockwise)
            => DeckAreaMath.DeckToWorld(cabinLocal, soleZMeters,
                                        TurntableHeading(drawnHeadingDegrees, azimuthCounterClockwise),
                                        bakeElevationDegrees);

        /// <summary>The exact inverse of <see cref="ToWorldOffset"/> — a boat-relative world offset read
        /// back as a point on the sole. The sole's own height is supplied because the projection folds
        /// along-hull distance and height onto one screen axis; a cabin level is FLAT, so unlike the deck's
        /// sheer-following foredeck this inverse is exact on the first pass and needs no iteration.
        /// </summary>
        public static Vector2 FromWorldOffset(Vector2 worldOffset, float soleZMeters,
                                              float drawnHeadingDegrees, float bakeElevationDegrees,
                                              bool azimuthCounterClockwise)
            => DeckAreaMath.WorldToDeck(worldOffset, soleZMeters,
                                        TurntableHeading(drawnHeadingDegrees, azimuthCounterClockwise),
                                        bakeElevationDegrees);

        // ---- what blocks -----------------------------------------------------------------------------

        /// <summary>
        /// Does this obstruction stop a walker? Every measured one does — see the class remarks. Null, and
        /// a footprint with fewer than three points, do not: a measurement that did not finish is not a
        /// wall, and treating it as one would put invisible furniture in the middle of a room.
        /// </summary>
        public static bool Blocks(BoatInteriorObstruction obstruction)
            => obstruction != null && obstruction.Footprint != null && obstruction.Footprint.Length >= 3;

        /// <summary>True when <paramref name="cabinLocal"/> is somewhere a walker may actually stand on
        /// this level: inside the sole, and inside none of its furniture.</summary>
        public static bool IsStandable(BoatInteriorLevel level, Vector2 cabinLocal)
        {
            if (level == null || !level.IsUsable()) return false;
            if (!DeckAreaMath.Contains(level.Outline, cabinLocal)) return false;
            return IndexOfBlockingObstruction(level, cabinLocal) < 0;
        }

        /// <summary>The first obstruction on this level that contains the point, or −1. FIRST in the def's
        /// own order rather than nearest, so the answer is a function of the data and not of iteration
        /// luck (the determinism rule, one level down).</summary>
        private static int IndexOfBlockingObstruction(BoatInteriorLevel level, Vector2 cabinLocal)
        {
            BoatInteriorObstruction[] furniture = level.Obstructions;
            if (furniture == null) return -1;
            for (int i = 0; i < furniture.Length; i++)
            {
                if (!Blocks(furniture[i])) continue;
                if (DeckAreaMath.Contains(furniture[i].Footprint, cabinLocal)) return i;
            }
            return -1;
        }

        // ---- the clamp -------------------------------------------------------------------------------

        /// <summary>
        /// Put <paramref name="wanted"/> somewhere a walker may stand, sliding rather than stopping where
        /// it can. <paramref name="fallback"/> is the position to keep when it cannot — the walker's own
        /// previous point, which is standable by induction because this method is the only thing that
        /// produces one.
        /// </summary>
        public static Vector2 ClampToSole(BoatInteriorLevel level, Vector2 wanted, Vector2 fallback)
        {
            if (level == null || !level.IsUsable()) return wanted;

            Vector2 p = PullOntoTheSole(level, wanted);

            for (int pass = 0; pass < ClearPasses; pass++)
            {
                int blocking = IndexOfBlockingObstruction(level, p);
                if (blocking < 0) return p;
                p = PullOntoTheSole(level, PushClearOf(level.Obstructions[blocking].Footprint, p));
            }

            // Still wedged. Keep what we had: a walker who cannot be placed is a walker who does not move,
            // and there is no arrangement of furniture in which that is worse than standing in a locker.
            if (IsStandable(level, fallback)) return fallback;
            // Nor was she anywhere before (got down from a wheel whose chair stands against the console): out by the
            // nearest side of a piece that has floor beside it, if that is a step away. Farther than a step the place
            // asked for is not on this floor, and she stands in its middle, or on the clear floor nearest where the clamp
            // left her when the middle is taken. Never nowhere, while there is any floor to stand on.
            Vector2 best = p;
            float bestSqr = float.PositiveInfinity;
            foreach (BoatInteriorObstruction piece in level.Obstructions)
            {
                if (!Blocks(piece)) continue;
                Vector2 middle = CentroidOf(piece.Footprint);
                for (int i = 0; i < piece.Footprint.Length; i++)
                {
                    Vector2 a = piece.Footprint[i], b = piece.Footprint[(i + 1) % piece.Footprint.Length];
                    Vector2 side = DeckAreaMath.ClosestPointOnSegment(a, b, wanted), along = (b - a).normalized;
                    Vector2 outward = new Vector2(-along.y, along.x);
                    if (Vector2.Dot(outward, side - middle) < 0f) outward = -outward;
                    Vector2 beside = side + outward * ClearEpsilonMetres;
                    float sqr = (beside - wanted).sqrMagnitude;
                    if (sqr >= bestSqr || !IsStandable(level, beside)) continue;
                    best = beside;
                    bestSqr = sqr;
                }
            }
            if (bestSqr <= FarthestAsideMetres * FarthestAsideMetres) return best;
            Vector2 centre = CentroidOf(level.Outline);
            return IsStandable(level, centre) ? centre : NearestClearFloor(level, p);
        }

        /// <summary>The clear place nearest <paramref name="from"/> on a net of strides laid over the whole floor;
        /// <paramref name="from"/> itself where the net finds none.</summary>
        private static Vector2 NearestClearFloor(BoatInteriorLevel level, Vector2 from)
        {
            Vector4 bounds = DeckAreaMath.BoundsOf(level.Outline);
            Vector2 best = from;
            float bestSqr = float.PositiveInfinity;
            for (float x = bounds.x + 0.5f * LongestStrideMetres; x < bounds.z; x += LongestStrideMetres)
                for (float y = bounds.y + 0.5f * LongestStrideMetres; y < bounds.w; y += LongestStrideMetres)
                {
                    var at = new Vector2(x, y);
                    float sqr = (at - from).sqrMagnitude;
                    if (sqr >= bestSqr || !IsStandable(level, at)) continue;
                    best = at;
                    bestSqr = sqr;
                }
            return best;
        }

        /// <summary>
        /// Inside the sole already, or the nearest point of its outline — <b>and then a hair further
        /// in</b>.
        ///
        /// <para>⚠ <b>The nudge is not tidiness; without it this method's own output is not standable.</b>
        /// <see cref="DeckAreaMath.Contains"/> says in as many words that a point exactly on an edge
        /// "may read either way", which is harmless for a deck clamp that only ever runs when the player
        /// has pressed off the deck — and is NOT harmless here, because a cabin door's threshold sits on
        /// the sole's edge BY CONSTRUCTION, so the very first frame of the game would place her on a line
        /// she is on the wrong side of about half the time. Landing strictly inside makes
        /// <c>IsStandable(ClampToSole(x))</c> true for every x, which is the property the caller needs and
        /// the one a test can hold it to.</para>
        ///
        /// <para>The inward direction is the one that brought her here (outside → edge). A point already
        /// ON the outline has no such direction, so it borrows the sole's own centre.</para>
        ///
        /// <para><b>Never into a sliver.</b> The nearest edge can border a strip of sole narrower than one
        /// walk-grid cell (a seat hole turned into a notch leaves one beside it), and a walker put there
        /// stands on no floor the walk measures. So a pull that lands with less than
        /// <see cref="WalkGridCellMetres"/> of sole behind it goes instead to the nearest point of any
        /// edge that has that much; where no edge has, the nearest edge stands.</para>
        /// </summary>
        private static Vector2 PullOntoTheSole(BoatInteriorLevel level, Vector2 p)
        {
            Vector2[] outline = level.Outline;
            if (DeckAreaMath.Contains(outline, p)) return p;

            Vector2 edge = DeckAreaMath.ClosestPointOnOutline(outline, p, out float sqr);
            Vector2 inward = sqr > 1e-12f ? edge - p : CentroidOf(outline) - edge;
            if (inward.sqrMagnitude <= 1e-12f) return edge;
            Vector2 nearest = edge + inward.normalized * ClearEpsilonMetres;
            // In a sharp corner the hair further in, along the way she came, can land outside the other wall: there it goes
            // toward the middle of the floor.
            if (!DeckAreaMath.Contains(outline, nearest))
                nearest = edge + (CentroidOf(outline) - edge).normalized * ClearEpsilonMetres;
            if (sqr <= 1e-12f || HasStandingRoom(outline, nearest, inward)) return nearest;

            // Every edge in order, the first of equally near ones kept: a function of the data.
            Vector2 best = nearest;
            float bestSqr = float.PositiveInfinity;
            for (int i = 0; i < outline.Length; i++)
            {
                Vector2 onEdge = DeckAreaMath.ClosestPointOnSegment(outline[i], outline[(i + 1) % outline.Length], p);
                Vector2 toEdge = onEdge - p;
                float edgeSqr = toEdge.sqrMagnitude;
                if (edgeSqr <= 1e-12f || edgeSqr >= bestSqr) continue;
                Vector2 candidate = onEdge + toEdge.normalized * ClearEpsilonMetres;
                if (!DeckAreaMath.Contains(outline, candidate) || !HasStandingRoom(outline, candidate, toEdge)) continue;
                best = candidate;
                bestSqr = edgeSqr;
            }
            return best;
        }

        /// <summary>Is there sole one walk-grid cell further along <paramref name="inward"/> from
        /// <paramref name="at"/>? False is a strip of floor too narrow to stand in.</summary>
        private static bool HasStandingRoom(Vector2[] outline, Vector2 at, Vector2 inward)
            => DeckAreaMath.Contains(outline, at + inward.normalized * (float)WalkGridCellMetres);

        /// <summary>Out of a footprint by the nearest edge, plus a hair — so the crossing test on the next
        /// tick cannot report the walker as still inside the thing they were just pushed out of.</summary>
        private static Vector2 PushClearOf(Vector2[] footprint, Vector2 inside)
        {
            Vector2 edge = DeckAreaMath.ClosestPointOnOutline(footprint, inside, out float sqr);
            if (sqr <= 1e-12f)
            {
                // On the face itself there is no way back to point along, and left there she would be refused every
                // step the same way. Off it, then, from the middle of the piece.
                Vector2 off = edge - CentroidOf(footprint);
                return off.sqrMagnitude <= 1e-12f ? edge : edge + off.normalized * ClearEpsilonMetres;
            }
            return edge + (edge - inside).normalized * ClearEpsilonMetres;
        }

        // ---- the step --------------------------------------------------------------------------------

        /// <summary>
        /// One step about the cabin, in the sole's own metres.
        ///
        /// <para>The screen-axis <paramref name="moveInput"/> becomes the sole direction that DRAWS along
        /// it (press up-screen, walk up-screen, at every heading — <c>DeckWalkController</c>'s rule and
        /// <see cref="DeckAreaMath.WorldDirectionToDeck"/>'s reason), the step is
        /// <paramref name="speedMetresPerSecond"/> metres of SOLE per second, and the result is clamped
        /// onto somewhere she may stand.</para>
        ///
        /// <para><b>Clamps with no input too</b>, and that is not a formality: the hull yaws under her the
        /// whole passage, and a point that was on the sole is still on the sole — but a level swapped under
        /// her, or a seed taken from a world position that was never inside, would leave her outside it.
        /// </para>
        /// </summary>
        public static Vector2 Step(BoatInteriorLevel level, Vector2 cabinLocal, Vector2 moveInput,
                                   float speedMetresPerSecond, float deltaSeconds,
                                   float drawnHeadingDegrees, float bakeElevationDegrees,
                                   bool azimuthCounterClockwise)
            => StepHeld(level, cabinLocal,
                        HeldOnTheSole(moveInput, drawnHeadingDegrees, bakeElevationDegrees,
                                      azimuthCounterClockwise),
                        speedMetresPerSecond, deltaSeconds);

        /// <summary>
        /// <b>The held key, on the sole</b>: the screen-axis <paramref name="moveInput"/> as the hull-local
        /// direction that DRAWS along it (<see cref="Step"/>'s projection, handedness and all), at the
        /// key's own length up to 1. Zero for no key. The doorway asks this — where her key points, not
        /// where she went — because a walker pressed against a wall goes nowhere and still means it
        /// (<see cref="BoatCabinThreshold.IsHeldThrough"/>).
        /// </summary>
        public static Vector2 HeldOnTheSole(Vector2 moveInput, float drawnHeadingDegrees,
                                            float bakeElevationDegrees, bool azimuthCounterClockwise)
        {
            float magnitude = Mathf.Min(1f, moveInput.magnitude);
            if (magnitude <= 1e-4f) return Vector2.zero;
            Vector2 dir = DeckAreaMath.WorldDirectionToDeck(
                moveInput, TurntableHeading(drawnHeadingDegrees, azimuthCounterClockwise), bakeElevationDegrees);
            return dir.sqrMagnitude > 1e-10f ? dir.normalized * magnitude : Vector2.zero;
        }

        /// <summary>
        /// One step along a key already in the hull's frame (<see cref="HeldOnTheSole"/>, or that key as
        /// a doorway steered it — <see cref="BoatCabinThreshold.Steer"/>): <paramref name="heldHullLocal"/>
        /// times <paramref name="speedMetresPerSecond"/> times the tick, clamped onto somewhere she may
        /// stand.
        /// </summary>
        public static Vector2 StepHeld(BoatInteriorLevel level, Vector2 cabinLocal, Vector2 heldHullLocal,
                                       float speedMetresPerSecond, float deltaSeconds)
        {
            Vector2 step = heldHullLocal * (Mathf.Max(0f, speedMetresPerSecond) * Mathf.Max(0f, deltaSeconds));
            int strides = StridesIn(step.magnitude);
            for (int i = 0; i < strides; i++) cabinLocal = ClampTheStep(level, cabinLocal, cabinLocal + step / strides);
            return cabinLocal;
        }

        /// <summary>
        /// <b>D1 (a)'s second half, owner 2026-09-30: <i>"just inside, it takes her round the helm seat on
        /// the side her key leans to (starboard on a dead-centre tie)."</i></b> <see cref="StepHeld"/>,
        /// except that a step which would end inside a piece of furniture is turned along the face she is
        /// standing at — at the full length of the step, toward the side the key leans to — instead of
        /// being pushed back onto that face. Pressed square into a seat, the plain clamp leaves her
        /// exactly where she was; this walks her round it.
        ///
        /// <para>Only for a key the doorway is carrying (<see cref="BoatCabinThreshold.IsInThePull"/>,
        /// either way along the axis): anywhere else a wall is a wall and the plain clamp is the answer.
        /// The lean is the key's own component along the face; a key with none (square on, to float
        /// noise) goes to starboard, +x in the hull's frame.</para>
        /// </summary>
        public static Vector2 StepRound(BoatInteriorLevel level, Vector2 cabinLocal, Vector2 heldHullLocal,
                                        float speedMetresPerSecond, float deltaSeconds)
        {
            float step = heldHullLocal.magnitude * Mathf.Max(0f, speedMetresPerSecond) * Mathf.Max(0f, deltaSeconds);
            if (level == null || !level.IsUsable() || step <= 0f)
                return StepHeld(level, cabinLocal, heldHullLocal, speedMetresPerSecond, deltaSeconds);

            int strides = StridesIn(step);
            for (int i = 0; i < strides; i++)
                cabinLocal = StrideRound(level, cabinLocal, heldHullLocal.normalized, step / strides);
            return cabinLocal;
        }

        private static Vector2 StrideRound(BoatInteriorLevel level, Vector2 cabinLocal, Vector2 direction, float step)
        {
            Vector2 wanted = cabinLocal + direction * step;
            int blocking = IndexOfBlockingObstruction(level, wanted);
            if (blocking >= 0)
            {
                Vector2[] footprint = level.Obstructions[blocking].Footprint;
                Vector2 face = DeckAreaMath.ClosestPointOnOutline(footprint, cabinLocal, out float sqr);
                Vector2 away = sqr > 1e-12f ? cabinLocal - face : cabinLocal - CentroidOf(footprint);
                if (away.sqrMagnitude > 1e-12f)
                {
                    // By hand: Vector2.normalized is zero under 1e-5 m, and a step can stop her that near a face.
                    Vector2 along = new Vector2(-away.y, away.x) / away.magnitude;
                    float lean = Vector2.Dot(along, direction);
                    if (Mathf.Abs(lean) <= 1e-4f) lean = Vector2.Dot(along, Vector2.right);   // starboard
                    wanted = cabinLocal + (lean >= 0f ? along : -along) * step;
                }
            }
            return ClampTheStep(level, cabinLocal, wanted);
        }

        /// <summary>
        /// <see cref="ClampToSole"/> for a step, which never carries her farther than the step itself.
        /// The clamp pushes a point inside a piece of furniture out by that footprint's NEAREST face, and
        /// at a corner the nearest face can be one she was not walking toward: sliding down the side of
        /// the cape's helm seat with her key 48° off its face, one tick put her round its corner 56%
        /// farther than her step. Then the step stops at the face it runs into and slides the rest of its
        /// length along that face, which is what the plain clamp does everywhere else.
        /// </summary>
        private static Vector2 ClampTheStep(BoatInteriorLevel level, Vector2 from, Vector2 wanted)
        {
            Vector2 got = ClampToSole(level, wanted, from);
            Vector2 step = wanted - from;
            if ((got - from).magnitude <= step.magnitude + ClearEpsilonMetres) return got;

            int blocking = IndexOfBlockingObstruction(level, wanted);
            if (blocking < 0) return got;   // the outline's own clamp, not furniture's
            Vector2[] footprint = level.Obstructions[blocking].Footprint;

            // Where the step first runs into the footprint, and along which face.
            float enter = float.PositiveInfinity;
            Vector2 face = Vector2.zero;
            for (int i = 0; i < footprint.Length; i++)
            {
                Vector2 a = footprint[i], edge = footprint[(i + 1) % footprint.Length] - a;
                float cross = step.x * edge.y - step.y * edge.x;
                if (Mathf.Abs(cross) <= 1e-12f) continue;   // parallel: never runs into it
                Vector2 toA = a - from;
                float t = (toA.x * edge.y - toA.y * edge.x) / cross;
                float u = (toA.x * step.y - toA.y * step.x) / cross;
                if (t < 0f || t > 1f || u < 0f || u > 1f || t >= enter) continue;
                enter = t;
                face = edge;
            }
            if (float.IsPositiveInfinity(enter)) return got;

            float length = step.magnitude;
            Vector2 direction = step / length;
            Vector2 contact = from + direction * Mathf.Max(0f, enter * length - ClearEpsilonMetres);
            Vector2 along = face.normalized;
            Vector2 slid = contact + along * Vector2.Dot(step * (1f - enter), along);
            if (IsStandable(level, slid)) return slid;
            return IsStandable(level, contact) ? contact : got;
        }

        /// <summary>
        /// <b>Out of the room, by its nearest edge and a hair further</b> — the deck walk's side of a
        /// doorway. A deck def may measure its planking straight under a deckhouse (the cape islander's
        /// cockpit sole runs forward under the whole of it), and a walker on deck who could stand inside
        /// the house's outline would come up against the doorway from the wrong side of its wall line.
        /// <see cref="PullOntoTheSole"/> turned inside out: a point outside <paramref name="room"/>'s
        /// outline is returned as it is.
        /// </summary>
        public static Vector2 PushOutOfTheRoom(BoatInteriorLevel room, Vector2 deckLocal)
        {
            if (room == null || !room.IsUsable() || !DeckAreaMath.Contains(room.Outline, deckLocal))
                return deckLocal;
            Vector2 edge = DeckAreaMath.ClosestPointOnOutline(room.Outline, deckLocal, out float sqr);
            Vector2 outward = sqr > 1e-12f ? edge - deckLocal : edge - CentroidOf(room.Outline);
            return outward.sqrMagnitude > 1e-12f ? edge + outward.normalized * ClearEpsilonMetres : edge;
        }

        // ---- where you come in -----------------------------------------------------------------------

        /// <summary>
        /// <b>Where a walker stands the moment she is inside</b> — just in from
        /// <paramref name="door"/>'s threshold, on <paramref name="level"/>.
        ///
        /// <para>The threshold itself is the DOORWAY, and a doorway is a hole in a wall: it is on the
        /// sole's edge by construction, and a walker placed exactly on an edge is a walker one clamp away
        /// from being somewhere else. So the start is the threshold pulled onto the sole by the ordinary
        /// clamp — the same call every subsequent tick makes, which is what makes the first frame and the
        /// second frame agree.</para>
        ///
        /// <para>A hull with no door starts at the sole's own centroid, which is the only point a polygon
        /// can nominate without being asked about a doorway.</para>
        /// </summary>
        public static Vector2 StartPointFor(BoatInteriorLevel level, BoatInteriorDoor door)
        {
            if (level == null || !level.IsUsable()) return Vector2.zero;

            Vector2 seed = door != null
                ? new Vector2(door.ThresholdPoint.x, door.ThresholdPoint.y)
                : CentroidOf(level.Outline);

            // ⚠ The fallback is the CENTROID and not the seed: ClampToSole's fallback is "the point you
            // came in with", and on this one call there is no previous point to come in with. A convex
            // sole's centroid is inside it; a concave one's may not be, and then the clamp's own pull is
            // the answer — which is why it is passed through the clamp rather than used raw.
            Vector2 centre = CentroidOf(level.Outline);
            return ClampToSole(level, seed, IsStandable(level, centre) ? centre : seed);
        }

        /// <summary>The mean of a polygon's vertices. Not the area centroid — this is a seed for a clamp,
        /// not a physical property, and the vertex mean is the one that cannot divide by a zero area.
        /// </summary>
        public static Vector2 CentroidOf(Vector2[] polygon)
        {
            if (polygon == null || polygon.Length == 0) return Vector2.zero;
            Vector2 sum = Vector2.zero;
            for (int i = 0; i < polygon.Length; i++) sum += polygon[i];
            return sum / polygon.Length;
        }
    }
}
