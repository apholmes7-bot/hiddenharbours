using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// Which side of a threshold a pose is on. <b>A visibility question, not a position one</b>: an
    /// occupant of an interior is drawn only while the player shares that interior (the seamless-interiors
    /// reveal's own rule), and the whole point of walking through a real drawn door is that the crossing
    /// happens where the player can see it.
    ///
    /// <para>Two "inside" answers rather than one because a single walk can cross two thresholds — out of
    /// the house you slept in and into the school you teach at — and the two are different buildings, so
    /// "am I hidden?" is asked of a different <see cref="BuildingInterior"/> at each end.</para>
    /// </summary>
    public enum RoutineShelter
    {
        /// <summary>Out in the world. Always drawn.</summary>
        Outdoors = 0,
        /// <summary>Still inside the building this block set out FROM — has not crossed out yet.</summary>
        InsideOrigin = 1,
        /// <summary>Inside the building this block was headed FOR — has crossed in.</summary>
        InsideDestination = 2,
        /// <summary>Away from the visible region. Never drawn or talkable.</summary>
        OutOfSight = 3,
    }

    /// <summary>
    /// Where a villager is and what they are doing at one instant — the whole answer to "where is Aunt
    /// Ginny at 14:20?", and the only thing <see cref="VillagerRoutine"/> pushes onto a transform.
    /// A value, so the rule that produces it is POCO-testable.
    /// </summary>
    public readonly struct RoutinePose
    {
        /// <summary>World position, in metres.</summary>
        public readonly Vector2 Position;

        /// <summary>Which block of the day is running.</summary>
        public readonly int BlockIndex;

        /// <summary>What they are doing (the block's tag).</summary>
        public readonly RoutineActivity Activity;

        /// <summary>True while still on the way — the gait is a walk and the facing follows the route.</summary>
        public readonly bool Walking;

        /// <summary>Compass heading (degrees, 0 = North, CW): the route's direction while walking, the
        /// station's own stance once arrived.</summary>
        public readonly float HeadingDegrees;

        /// <summary>Which side of a threshold they are on — see <see cref="RoutineShelter"/>.</summary>
        public readonly RoutineShelter Shelter;

        /// <summary>Which storey of the building they are in, while inside one: 0 the ground floor, 1 the storey
        /// above, or <see cref="RoutinePlan.OnTheStair"/> while climbing between them (drawn on neither).
        /// Always 0 outdoors.</summary>
        public readonly int Storey;

        public RoutinePose(Vector2 position, int blockIndex, RoutineActivity activity, bool walking,
                           float headingDegrees, RoutineShelter shelter, int storey = 0)
        {
            Position = position;
            BlockIndex = blockIndex;
            Activity = activity;
            Walking = walking;
            HeadingDegrees = headingDegrees;
            Shelter = shelter;
            Storey = storey;
        }
    }

    /// <summary>
    /// <b>One villager's day, resolved and ready to read off the clock.</b> Built once (at spawn, or in a
    /// test) from a <see cref="RoutineDef"/> plus the region's stations and lanes; after that
    /// <see cref="SampleAt"/> is a PURE, allocation-free function of the hour — which is the whole
    /// determinism contract (CLAUDE.md rule 5) in one method:
    ///
    /// <list type="bullet">
    ///   <item>the same <c>(worldSeed, gameTime)</c> yields the same pose, this run and every future run;</item>
    ///   <item>nothing is ticked, integrated or accumulated, so nothing can drift and nothing needs saving;</item>
    ///   <item>a villager spawning mid-leg on region load appears ON the leg, mid-stride — not at the
    ///   station they were heading for and not at the one they left — because "mid-leg" is just what the
    ///   function returns for that hour.</item>
    /// </list>
    ///
    /// <para><b>Flat arrays, one allocation at construction, none afterwards</b> (rule 7). Every block's
    /// route is a slice of one <see cref="Waypoints"/> array; sampling walks that slice with a running
    /// remainder. A day is a handful of blocks and a route a handful of points, so a sample is a few
    /// dozen float operations — cheaper than the <c>GetComponent</c> it would take to avoid it.</para>
    /// </summary>
    public sealed class RoutinePlan
    {
        /// <summary>Departure hour of each block, already jittered (see
        /// <see cref="RoutineSchedule.DepartureHour"/>).</summary>
        public readonly float[] DepartureHours;

        /// <summary>All blocks' routes, flattened. Block <c>i</c>'s route is the slice
        /// <c>[RouteStart[i], RouteStart[i] + RouteCount[i])</c>, running from the PREVIOUS block's station
        /// to this block's.</summary>
        public readonly Vector2[] Waypoints;

        public readonly int[] RouteStart;
        public readonly int[] RouteCount;

        /// <summary>Walked length of each block's route, in metres. Precomputed: it never changes, and
        /// re-measuring a polyline every frame would be the one avoidable cost here.</summary>
        public readonly float[] RouteLengthMetres;

        public readonly RoutineActivity[] Activities;

        /// <summary>Which way they stand once arrived at each block's station.</summary>
        public readonly float[] StandHeadingDegrees;

        /// <summary>
        /// Distance along block <c>i</c>'s route at which they step OUT of the building the block started
        /// in. 0 for a block that starts outdoors — the common case — so "am I still inside where I was?"
        /// is <c>distance &lt; this</c> and is false immediately.
        /// </summary>
        public readonly float[] ExitAtMetres;

        /// <summary>
        /// Distance along block <c>i</c>'s route at which they step INTO the building the block is headed
        /// for. <see cref="float.PositiveInfinity"/> for a block ending outdoors, so "have I crossed in?"
        /// is <c>distance &gt;= this</c> and is never true.
        /// </summary>
        public readonly float[] EnterAtMetres;

        /// <summary>Metres per second this person walks.</summary>
        public readonly float WalkSpeedMetresPerSecond;

        /// <summary>Metres per second they move when they are LATE — hurrying back onto the day after a
        /// conversation held them up. See <see cref="ConversationHold"/>.</summary>
        public readonly float CatchUpSpeedMetresPerSecond;

        /// <summary>
        /// Whether each block may be interrupted by a conversation — <b>authored data, not a heuristic</b>
        /// (<see cref="RoutineEntry.Uninterruptible"/>). Default true: stopping to talk is the rule and
        /// the exception is typed by a person who knows why.
        ///
        /// <para>Note it is a property of the BLOCK, not of the villager: the same fisher will stop for
        /// you on the green at noon and keep walking through the timed beat she must not miss.</para>
        /// </summary>
        public readonly bool[] Interruptible;

        /// <summary>Each destination's optional hidden mark. Empty keeps the existing day.</summary>
        public readonly bool[] OutOfSight;

        /// <summary>What each block's villager DOES at its station (<see cref="RoutineEntry.Doing"/>), or
        /// null. Empty for a day planned before activities existed: every block then does nothing more.</summary>
        public readonly NpcActivityDef[] Doings;
        internal string[] StationIds = System.Array.Empty<string>();

        /// <summary>The activity block <paramref name="block"/> names, or null (out of range included).</summary>
        public NpcActivityDef DoingAt(int block) =>
            block >= 0 && block < Doings.Length ? Doings[block] : null;

        /// <summary>
        /// The game hours, at <paramref name="hourOfDay"/>, since this block's villager ARRIVED at its station
        /// (negative while still walking) and until the next block sets off (both on the hour clock, so
        /// midnight wraps as the day does). Pure. A caller turns them into seconds of its own clock.
        /// </summary>
        public void StationWindowAt(float hourOfDay, float secondsPerGameHour, out int block,
                                    out float hoursSinceArrival, out float hoursUntilDeparture)
        {
            block = -1;
            hoursSinceArrival = 0f;
            hoursUntilDeparture = 0f;
            if (BlockCount == 0) return;
            block = RoutineSchedule.BlockIndexAt(hourOfDay, DepartureHours);
            float elapsed = RoutineSchedule.ElapsedHours(hourOfDay, DepartureHours[block]);
            float length = RoutineSchedule.ElapsedHours(DepartureHours[(block + 1) % BlockCount],
                                                        DepartureHours[block]);
            if (BlockCount == 1 || length <= 0f) length = RoutineSchedule.HoursPerDay;
            hoursSinceArrival = elapsed - TravelHours(block, secondsPerGameHour);
            hoursUntilDeparture = length - elapsed;
        }

        /// <summary>The hour of the day block <paramref name="block"/>'s villager reaches its station: its departure
        /// plus its walk, wrapped to the day. Pure; NaN for a block out of range.</summary>
        public float ArrivalHour(int block, float secondsPerGameHour) =>
            block < 0 || block >= BlockCount
                ? float.NaN
                : Mathf.Repeat(DepartureHours[block] + TravelHours(block, secondsPerGameHour), RoutineSchedule.HoursPerDay);

        public static bool IsVisible(RoutineShelter shelter, bool sharesInterior) =>
            shelter != RoutineShelter.OutOfSight &&
            (shelter == RoutineShelter.Outdoors || sharesInterior);

        /// <summary>
        /// The reveal with storeys (tavern round 8): an occupant indoors is drawn only while the player is
        /// inside the same building (<paramref name="playerInside"/>) AND on the same storey
        /// (<paramref name="playerStorey"/>). One on the stair (<see cref="OnTheStair"/>) is drawn on neither.
        /// Outdoors, the storeys say nothing. With every storey 0 this is <see cref="IsVisible(RoutineShelter,
        /// bool)"/> for a player on the ground floor, which is every house's day before storeys.
        /// </summary>
        public static bool IsVisible(RoutineShelter shelter, bool playerInside, int occupantStorey, int playerStorey) =>
            IsVisible(shelter, playerInside && occupantStorey == playerStorey);

        /// <summary>The storey of someone on the stair between two floors: on neither.</summary>
        public const int OnTheStair = -1;

        // ---- storeys (empty for a day with no upstairs station: every pose is on storey 0) -----------------
        int[] _leaveStorey = System.Array.Empty<int>(), _arriveStorey = System.Array.Empty<int>();
        float[] _leaveStairFrom = System.Array.Empty<float>(), _leaveStairTo = System.Array.Empty<float>();
        float[] _arriveStairFrom = System.Array.Empty<float>(), _arriveStairTo = System.Array.Empty<float>();

        /// <summary>True when some block of this day goes up a stair.</summary>
        public bool HasStoreys => _leaveStorey.Length > 0;

        /// <summary>
        /// Give the day its storeys (<see cref="RoutinePlanner"/>). Per block, along its route: the storey it
        /// sets out on (<paramref name="leaveStorey"/>) until <paramref name="leaveStairFrom"/>, on the stair to
        /// <paramref name="leaveStairTo"/>, the ground floor until <paramref name="arriveStairFrom"/>, on the
        /// stair to <paramref name="arriveStairTo"/>, then <paramref name="arriveStorey"/>. Read only while the
        /// pose is indoors.
        /// </summary>
        public void SetStoreys(int[] leaveStorey, float[] leaveStairFrom, float[] leaveStairTo,
                               int[] arriveStorey, float[] arriveStairFrom, float[] arriveStairTo)
        {
            int n = BlockCount;
            if (leaveStorey == null || leaveStorey.Length != n || leaveStairFrom == null || leaveStairFrom.Length != n ||
                leaveStairTo == null || leaveStairTo.Length != n || arriveStorey == null || arriveStorey.Length != n ||
                arriveStairFrom == null || arriveStairFrom.Length != n || arriveStairTo == null || arriveStairTo.Length != n)
                throw new System.ArgumentException("one storey entry per block");
            _leaveStorey = leaveStorey; _leaveStairFrom = leaveStairFrom; _leaveStairTo = leaveStairTo;
            _arriveStorey = arriveStorey; _arriveStairFrom = arriveStairFrom; _arriveStairTo = arriveStairTo;
        }

        /// <summary>Give <paramref name="other"/> (a plan of the same blocks) this plan's storeys, so a rebuilt
        /// copy samples the same floors. Nothing happens when this plan has none.</summary>
        public void CopyStoreysTo(RoutinePlan other)
        {
            if (other == null || !HasStoreys) return;
            other.SetStoreys(_leaveStorey, _leaveStairFrom, _leaveStairTo, _arriveStorey, _arriveStairFrom, _arriveStairTo);
        }

        /// <summary>The storey <paramref name="distance"/> metres along block <paramref name="block"/>'s route
        /// is on, for a pose indoors. 0 for a day with no storeys. Pure.</summary>
        public int StoreyAlong(int block, float distance)
        {
            if (block < 0 || block >= _leaveStorey.Length) return 0;
            if (distance < _leaveStairFrom[block]) return _leaveStorey[block];
            if (distance < _leaveStairTo[block]) return OnTheStair;
            if (distance < _arriveStairFrom[block]) return 0;
            if (distance < _arriveStairTo[block]) return OnTheStair;
            return _arriveStorey[block];
        }

        bool HiddenAt(int block) => block >= 0 && block < OutOfSight.Length && OutOfSight[block];

        public int BlockCount => DepartureHours.Length;

        /// <summary>Can a conversation stop them during block <paramref name="block"/>? Out-of-range
        /// answers YES — the same fail-open every other unauthored field here takes, because a villager
        /// who cannot be talked to is a worse bug than one who stops when she might not have.</summary>
        public bool InterruptibleAt(int block)
            => block < 0 || block >= Interruptible.Length || Interruptible[block];

        public RoutinePlan(float[] departureHours, Vector2[] waypoints, int[] routeStart, int[] routeCount,
                           float[] routeLengthMetres, RoutineActivity[] activities,
                           float[] standHeadingDegrees, float[] exitAtMetres, float[] enterAtMetres,
                           float walkSpeedMetresPerSecond, bool[] interruptible = null,
                           float catchUpSpeedMetresPerSecond = 0f, bool[] outOfSight = null,
                           NpcActivityDef[] doings = null)
        {
            Doings = doings ?? System.Array.Empty<NpcActivityDef>();
            DepartureHours = departureHours ?? System.Array.Empty<float>();
            Waypoints = waypoints ?? System.Array.Empty<Vector2>();
            RouteStart = routeStart ?? System.Array.Empty<int>();
            RouteCount = routeCount ?? System.Array.Empty<int>();
            RouteLengthMetres = routeLengthMetres ?? System.Array.Empty<float>();
            Activities = activities ?? System.Array.Empty<RoutineActivity>();
            StandHeadingDegrees = standHeadingDegrees ?? System.Array.Empty<float>();
            ExitAtMetres = exitAtMetres ?? System.Array.Empty<float>();
            EnterAtMetres = enterAtMetres ?? System.Array.Empty<float>();
            WalkSpeedMetresPerSecond = Mathf.Max(0f, walkSpeedMetresPerSecond);
            Interruptible = interruptible ?? System.Array.Empty<bool>();
            OutOfSight = outOfSight ?? System.Array.Empty<bool>();
            // A caller that names no hurry gets the walk itself, which converges on a stationary target
            // and simply cannot on a moving one — safe, and visibly wrong enough to be noticed.
            CatchUpSpeedMetresPerSecond = catchUpSpeedMetresPerSecond > 0f
                ? catchUpSpeedMetresPerSecond
                : WalkSpeedMetresPerSecond;
        }

        /// <summary>How many game hours block <paramref name="block"/>'s walk takes.</summary>
        public float TravelHours(int block, float secondsPerGameHour) =>
            block < 0 || block >= RouteLengthMetres.Length
                ? 0f
                : RoutineSchedule.TravelHours(RouteLengthMetres[block], WalkSpeedMetresPerSecond,
                                              secondsPerGameHour);

        /// <summary>
        /// <b>The pose at an hour of the game day.</b> Pure, total, allocation-free.
        ///
        /// <para>The block is whichever departed most recently; the walk is <c>elapsed × speed</c> metres
        /// along that block's route; past the end of the route you are standing at its last point, which is
        /// the station — so arrival is the clamp and needs no branch of its own. A block whose walk is
        /// longer than the block itself would still be walking when the next departure arrives; that is an
        /// authoring error <c>RoutineContentTests</c> catches, and here it simply means the next block's
        /// route starts from where they had got to, which is graceful rather than glitchy.</para>
        /// </summary>
        public RoutinePose SampleAt(float hourOfDay, float secondsPerGameHour)
        {
            if (BlockCount == 0)
                return new RoutinePose(Vector2.zero, -1, RoutineActivity.Home, false, 180f,
                                       RoutineShelter.Outdoors);

            int block = RoutineSchedule.BlockIndexAt(hourOfDay, DepartureHours);
            float elapsed = RoutineSchedule.ElapsedHours(hourOfDay, DepartureHours[block]);

            int start = RouteStart[block], count = RouteCount[block];
            float length = RouteLengthMetres[block];
            float travel = RoutineSchedule.TravelHours(length, WalkSpeedMetresPerSecond, secondsPerGameHour);
            bool walking = travel > 0f && elapsed < travel;

            float distance = walking
                ? RoutineSchedule.DistanceWalked(elapsed, WalkSpeedMetresPerSecond, secondsPerGameHour)
                : length;

            Vector2 position = RoutineLaneTree.PointAlong(Waypoints, start, count, distance);

            float stand = StandHeadingDegrees.Length > block ? StandHeadingDegrees[block] : 180f;
            float heading = walking
                ? RoutineLaneTree.HeadingAlong(Waypoints, start, count, distance, stand)
                : stand;

            // ⭐ WHERE THE THRESHOLD IS, IN METRES ALONG THE WALK — not "at the end of the block". A
            // villager who set off home is OUTDOORS all the way down the lane and must stay drawn; she is
            // inside only once she is past her own doorway, which is a distance along this route and is
            // where the player standing in the lane watches her go in. Flagging the whole block would make
            // her vanish the moment she set off, which is the teleport-from-the-lane the seamless-interiors
            // ruling forbids, in reverse.
            float exitAt = ExitAtMetres.Length > block ? ExitAtMetres[block] : 0f;
            float enterAt = EnterAtMetres.Length > block ? EnterAtMetres[block] : float.PositiveInfinity;
            RoutineShelter shelter = distance >= enterAt
                                   ? (HiddenAt(block) ? RoutineShelter.OutOfSight : RoutineShelter.InsideDestination)
                                   : distance < exitAt
                                   ? (HiddenAt((block - 1 + BlockCount) % BlockCount)
                                      ? RoutineShelter.OutOfSight : RoutineShelter.InsideOrigin)
                                   : RoutineShelter.Outdoors;

            int storey = shelter == RoutineShelter.InsideOrigin || shelter == RoutineShelter.InsideDestination
                ? StoreyAlong(block, distance)
                : 0;

            // A couple on the tavern floor travels round it while the band plays: her place is moved off her spot
            // onto the band's circuit, still a pure function of the hour (NpcDanceActivityDef.TryTravelAt).
            if (!walking && block < Doings.Length && Doings[block] is NpcDanceActivityDef dance)
            {
                float blockHours = RoutineSchedule.ElapsedHours(DepartureHours[(block + 1) % BlockCount],
                                                                DepartureHours[block]);
                if (BlockCount == 1 || blockHours <= 0f) blockHours = RoutineSchedule.HoursPerDay;
                if (dance.TryTravelAt(hourOfDay, secondsPerGameHour, elapsed - travel, blockHours - elapsed,
                                      IsoGround.GroundDepthScale, out Vector2 travelled, out float facing))
                {
                    position += travelled - dance.OffsetFromStation;
                    heading = facing;
                }
            }

            return new RoutinePose(position, block,
                                   Activities.Length > block ? Activities[block] : RoutineActivity.Home,
                                   walking, heading, shelter, storey);
        }
    }
}
