using System;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>What a step does to a piece of dressing (a store's display, a clam bucket) at its moment.</summary>
    public enum ChoreoPieceAction
    {
        /// <summary>Nothing.</summary>
        None = 0,
        /// <summary>Turns a store's board (OPEN or CLOSED, as <see cref="NpcChoreographyActivityDef.TurnsToOpen"/>).</summary>
        Turn = 1,
        /// <summary>Takes the piece up off its place: from this moment it rides in her hands.</summary>
        PickUp = 2,
        /// <summary>Puts the piece away out of sight (in through the door): from this moment it is gone.</summary>
        PutAway = 3,
        /// <summary>Sets the piece down on its own place: from this moment it stands there.</summary>
        SetDown = 4,
        /// <summary>Brings the piece out from out of sight (from inside the door) into her hands.</summary>
        BringOut = 5,
        /// <summary>Adds one to the piece's fill (a clam into the bucket).</summary>
        Fill = 6,
        /// <summary>Empties the piece (the bucket tipped into the barrel): its fill back to none.</summary>
        Empty = 7,
    }

    /// <summary>Where a piece of dressing is at a moment of a choreography.</summary>
    public enum ChoreoPieceWhere
    {
        /// <summary>The choreography does not say (no step of it acts on the piece, or not yet / no more).</summary>
        Untold = 0,
        /// <summary>On its own place.</summary>
        AtHome = 1,
        /// <summary>In the hands of the person doing it.</summary>
        InHands = 2,
        /// <summary>Put away, out of sight.</summary>
        Gone = 3,
    }

    /// <summary>One step of a choreography: where she is, which way she faces, what she plays, and what it does.</summary>
    [Serializable]
    public struct ChoreoStep
    {
        [Tooltip("What happens in this step, in words (for the reader and the evidence plates).")]
        public string Note;

        [Tooltip("On: she WALKS from where the step before left her to At, at her routine's walking pace (the step " +
                 "lasts as long as that walk). Off: she stands at At (the same place the step before left her) for Seconds.")]
        public bool Walk;

        [Tooltip("Where, in metres from the station her block names (the same frame as the start place).")]
        public Vector2 At;

        [Tooltip("Standing: the way she faces (degrees, 0 = north/up the screen, 90 = east). Walking: unused, she " +
                 "faces the way she walks.")]
        [Range(0f, 360f)] public float FacingDegrees;

        [Tooltip("Standing: how long the step lasts, real seconds. Walking: unused (the walk's own length).")]
        [Min(0f)] public float Seconds;

        [Tooltip("The skin state she plays (already drawn on her rig). Empty = her plain idle or walk.")]
        public string State;

        [Tooltip("A one-shot's own length on her skin, real seconds: the clip is played from its first frame at that " +
                 "pace, again from the start if the step is longer. 0 = the clip is a loop, played on the game clock.")]
        [Min(0f)] public float ClipSeconds;

        [Tooltip("On: this step takes up the slack of her window (a later or earlier departure than the authored " +
                 "length), so she is never left standing about at the end. Split evenly over every such step.")]
        public bool Stretch;

        [Tooltip("A tool in her right hand for this step (the clam shovel), or none.")]
        public HeldPropMeshDef HeldProp;

        [Tooltip("The piece of dressing this step acts on (a StoreFront piece id, or one of this activity's Props). " +
                 "Empty = none.")]
        public string Piece;

        [Tooltip("What the step does to the piece.")]
        public ChoreoPieceAction Action;

        [Tooltip("When in the step the action happens, real seconds from its start (clamped to the step).")]
        [Min(0f)] public float ActAtSeconds;

        [Tooltip("SetDown on one of this activity's own Props only: where it is set down, metres from the station (a " +
                 "store's goods go back on their own places and ignore this).")]
        public Vector2 PlaceAt;

        [Tooltip("A small thing in her hand for part of this step (the clam between the hole and the bucket), or none: from " +
                 "ShownFromSeconds (her hand on it) until ShownUntilSeconds (she lets it go; 0 = the end of the step).")]
        public Sprite Shown;
        [Min(0f)] public float ShownFromSeconds;
        [Min(0f)] public float ShownUntilSeconds;

        [Tooltip("It is in her right hand until this moment of the step, and in her left after it (0 = in her left throughout).")]
        [Min(0f)] public float ShownPassesAtSeconds;
    }

    /// <summary>A piece of dressing an activity brings with it (Junior's clam bucket): its pictures and its place.</summary>
    [Serializable]
    public struct ChoreoProp
    {
        [Tooltip("Stable id, prop.snake_case, unique in this activity. Steps name it in Piece.")]
        public string Id;

        [Tooltip("Its pictures by fill, emptiest first (the fill counts up one per Fill step, held at the last).")]
        public Sprite[] SpritesByFill;

        [Tooltip("How many Fill steps make one picture's worth (5 clams to go from few to half, say). At least 1.")]
        [Min(1)] public int FillsPerPicture;

        [Tooltip("Where it stands on the ground, metres from the station of the block that sets it down.")]
        public Vector2 At;

        [Tooltip("Where it rides while carried, from the carrier's feet (metres): x across her body to her right hand, " +
                 "y ahead of her on the ground, z up the screen to her hands.")]
        public Vector3 CarriedOffset;

        [Tooltip("How far above the foot of its picture her hand holds it (metres): a pail's bail.")]
        [Min(0f)] public float GripAboveFootMetres;

        [Tooltip("On: carried in both hands, between them. Off: in her right hand.")]
        public bool BothHands;

        [Tooltip("On: it stands at At all day, whether she is there or not (a work table, a barrel). Steps may still fill it.")]
        public bool Stays;

        [Tooltip("How far above the ground it rests where it is set down (metres): a fish on the table. Its place on the " +
                 "ground still decides what it is drawn in front of.")]
        [Min(0f)] public float RestsAboveGroundMetres;

        [Tooltip("The ground it takes up (metres across, metres deep), which nobody walks through. Only for a thing that Stays. Zero = none.")]
        public Vector2 SolidMetres;
    }

    /// <summary>
    /// <b>A little piece of acted work at a station</b> (2026-12-20: "the store goods shouldn't vanish immediately, the
    /// clam digger should dig a clam put it in a bucket and start walking away"). As data: a run of steps from the moment
    /// she arrives (<see cref="Opening"/>), a run repeated while there is time (<see cref="Loop"/>), and a run that ends
    /// exactly at the moment she sets off for her next block (<see cref="Closing"/>). Each step stands or walks a few
    /// metres about her station, plays a clip her rig already draws, and can take a piece of dressing up, put it away,
    /// set it down or fill it.
    ///
    /// <para><b>Pure function of her plan and the clock</b> (rule 5): everything here is worked out from the real seconds
    /// since she arrived and the window to her next departure; nothing ticks and nothing is saved. Her routine draws her
    /// at the step's place (<see cref="VillagerRoutine"/>), her figure plays the step's clip
    /// (<see cref="NpcFigureStand"/>), and the store's front and the activity's own props read where each piece is from
    /// the same numbers, so a piece goes the frame her hands take it.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/NPC Choreography Activity", fileName = "ChoreographyActivity")]
    public sealed class NpcChoreographyActivityDef : NpcActivityDef
    {
        [Tooltip("Where she stands when she arrives, metres from the station her block names: the first place of the " +
                 "Opening (and of the Loop and Closing when there is no Opening step before them).")]
        public Vector2 StartAt;

        [Tooltip("The way she faces when she arrives (degrees, 0 = north/up the screen, 90 = east).")]
        [Range(0f, 360f)] public float StartFacingDegrees = 180f;

        [Tooltip("The steps played once from the moment she arrives.")]
        public ChoreoStep[] Opening = Array.Empty<ChoreoStep>();

        [Tooltip("The steps played over and over after the Opening while there is time before the Closing. Must end where " +
                 "it starts. Empty = none.")]
        public ChoreoStep[] Loop = Array.Empty<ChoreoStep>();

        [Tooltip("The steps played once so that they end the moment she sets off for her next block. Must end where she " +
                 "started (the station's place), so the walk away begins under her feet.")]
        public ChoreoStep[] Closing = Array.Empty<ChoreoStep>();

        [Tooltip("The store front whose board a Turn step turns (its StoreFrontDef Id), or empty.")]
        public string StoreFrontId;

        [Tooltip("On: a Turn step turns the board to OPEN (the morning). Off: to CLOSED.")]
        public bool TurnsToOpen;

        [Tooltip("Dressing this activity brings with it (the clam bucket). Store goods are the store front's own pieces " +
                 "and are not listed here.")]
        public ChoreoProp[] Props = Array.Empty<ChoreoProp>();

        [Tooltip("The skin state she walks in while carrying a piece on the walk to this block (a piece the Opening first " +
                 "sets down) or away from it (a piece the Closing last picks up): 'walk_buckets' for a bucket at her side.")]
        public string CarryWalkState;

        [Tooltip("How long a thing takes to come the last of the way into her hand, or from it onto its place, real seconds.")]
        [Min(0f)] public float HandOverSeconds = 0.15f;

        [Tooltip("Farther than this from her hand (metres) it is not a hand-over (a clock moved on, a new day): it is there at once.")]
        [Min(0f)] public float HandOverReachMetres = 0.6f;

        /// <summary>A sampled moment: where she is (metres from her station), her facing, whether she walks, and the clip.</summary>
        public struct Sample
        {
            /// <summary>Metres from the station.</summary>
            public Vector2 Offset;
            /// <summary>Degrees, 0 = north.</summary>
            public float HeadingDegrees;
            /// <summary>True while a step walks her.</summary>
            public bool Walking;
            /// <summary>The clip, or null for her plain idle/walk.</summary>
            public string State;
            /// <summary>How far through a one-shot (0 to 1), NaN for a loop played on the clock.</summary>
            public float Scrub01;
            /// <summary>The tool in her hand, or null.</summary>
            public HeldPropMeshDef HeldProp;
            /// <summary>The small thing in her hand now, or null.</summary>
            public Sprite Shown;
            /// <summary>It is in her right hand.</summary>
            public bool ShownInRight;
            /// <summary>Which list the step is in (0 opening, 1 loop, 2 closing) and its index there; -1 before any.</summary>
            public int List, Step;
        }

        /// <summary>She is placed on her start place, facing as she arrives.</summary>
        public override bool TryPlaceAt(in RoutineStationEntry station, out Vector2 position, out float headingDegrees)
        {
            position = station.Position + StartAt;
            headingDegrees = StartFacingDegrees;
            return true;
        }

        // ---- the timeline -------------------------------------------------------------------------------------------

        static float StepLength(in ChoreoStep step, Vector2 from, float walkSpeed) =>
            step.Walk ? (walkSpeed > 0f ? Vector2.Distance(from, step.At) / walkSpeed : 0f) : Mathf.Max(0f, step.Seconds);

        /// <summary>The authored length of a list (no stretch), from <paramref name="from"/>, and where it ends.</summary>
        public static float ListSeconds(ChoreoStep[] list, Vector2 from, float walkSpeed, out Vector2 end)
        {
            float total = 0f;
            end = from;
            if (list == null) return 0f;
            for (int i = 0; i < list.Length; i++)
            {
                total += StepLength(in list[i], end, walkSpeed);
                if (list[i].Walk) end = list[i].At;
            }
            return total;
        }

        static int StretchCount(ChoreoStep[] list)
        {
            int n = 0;
            if (list != null) for (int i = 0; i < list.Length; i++) if (list[i].Stretch && !list[i].Walk) n++;
            return n;
        }

        /// <summary>
        /// How the window is laid out: the opening's length, the loop's cycle length and how many whole cycles fit, the
        /// closing's start (seconds after arrival), and the slack each stretching step takes up. Pure.
        /// </summary>
        public void Layout(double windowSeconds, float walkSpeed, out float opening, out float cycle, out int cycles,
                           out double closingStart, out float stretchEach, out bool stretchInClosing)
        {
            opening = ListSeconds(Opening, StartAt, walkSpeed, out Vector2 afterOpening);
            cycle = ListSeconds(Loop, afterOpening, walkSpeed, out _);
            float closing = ListSeconds(Closing, afterOpening, walkSpeed, out _);
            double avail = windowSeconds - opening - closing;
            cycles = 0;
            stretchEach = 0f;
            stretchInClosing = false;
            if (double.IsNaN(avail) || avail <= 0d)
            {
                closingStart = Math.Max(0d, windowSeconds - closing);
                return;
            }
            if (cycle > 0f) cycles = (int)Math.Floor(avail / cycle);
            double slack = avail - cycles * (double)cycle;
            // The slack goes to the stretching steps of the closing first (the work's last beat), else of the opening.
            int inClosing = StretchCount(Closing), inOpening = StretchCount(Opening);
            if (inClosing > 0) { stretchInClosing = true; stretchEach = (float)(slack / inClosing); }
            else if (inOpening > 0) { stretchEach = (float)(slack / inOpening); }
            closingStart = opening + (inClosing == 0 && inOpening > 0 ? slack : 0d) + cycles * (double)cycle
                           + (inClosing == 0 && inOpening == 0 ? slack : 0d);
        }

        /// <summary>
        /// The moment <paramref name="since"/> real seconds after she arrived, in a window of
        /// <paramref name="windowSeconds"/> from her arrival to her next departure, walking at
        /// <paramref name="walkSpeed"/> m/s. False before she arrives (negative) and after she sets off. Pure;
        /// allocation-free.
        /// </summary>
        public bool TrySampleAt(double since, double windowSeconds, float walkSpeed, double flowSeconds, out Sample sample)
        {
            sample = new Sample { Offset = StartAt, HeadingDegrees = StartFacingDegrees, Scrub01 = float.NaN, List = -1, Step = -1 };
            if (double.IsNaN(since) || since < 0d || since >= windowSeconds) return false;
            Layout(windowSeconds, walkSpeed, out float opening, out float cycle, out int cycles, out double closingStart,
                   out float stretchEach, out bool stretchInClosing);
            ListSeconds(Opening, StartAt, walkSpeed, out Vector2 afterOpening);
            float openingStretch = stretchInClosing ? 0f : stretchEach;
            float openingLength = opening + openingStretch * StretchCount(Opening);
            if (since >= closingStart && Closing != null && Closing.Length > 0)
                return Walk(Closing, since - closingStart, afterOpening, walkSpeed, stretchInClosing ? stretchEach : 0f,
                            2, ref sample) || Hold(ref sample);
            if (since < openingLength && Opening != null && Opening.Length > 0)
                return Walk(Opening, since, StartAt, walkSpeed, openingStretch, 0, ref sample) || Hold(ref sample);
            if (cycles > 0 && cycle > 0f && Loop != null && Loop.Length > 0)
            {
                double into = since - openingLength;
                if (into >= 0d && into < cycles * (double)cycle)
                    return Walk(Loop, into % cycle, afterOpening, walkSpeed, 0f, 1, ref sample) || Hold(ref sample);
            }
            // Between the work and the closing (no stretching step to take the slack): stood at the last place.
            sample.Offset = afterOpening;
            return true;
        }

        static bool Hold(ref Sample sample) => true;

        static bool Walk(ChoreoStep[] list, double t, Vector2 from, float walkSpeed, float stretch, int which, ref Sample s)
        {
            Vector2 at = from;
            float heading = s.HeadingDegrees;
            for (int i = 0; i < list.Length; i++)
            {
                ref readonly ChoreoStep step = ref list[i];
                float length = StepLength(in step, at, walkSpeed) + (step.Stretch && !step.Walk ? stretch : 0f);
                if (t < length || i == list.Length - 1)
                {
                    double into = Math.Min(t, length);
                    s.List = which;
                    s.Step = i;
                    s.State = string.IsNullOrEmpty(step.State) ? null : step.State;
                    s.HeldProp = step.HeldProp;
                    s.Shown = into >= step.ShownFromSeconds && (step.ShownUntilSeconds <= 0f || into < step.ShownUntilSeconds) ? step.Shown : null;
                    s.ShownInRight = into < step.ShownPassesAtSeconds;
                    if (step.Walk)
                    {
                        float k = length > 0f ? (float)(into / length) : 1f;
                        s.Offset = Vector2.Lerp(at, step.At, k);
                        s.Walking = length > 0f && into < length;
                        s.HeadingDegrees = (step.At - at).sqrMagnitude > 1e-8f ? Bearing(step.At - at) : heading;
                    }
                    else
                    {
                        s.Offset = at;
                        s.Walking = false;
                        s.HeadingDegrees = step.FacingDegrees;
                    }
                    s.Scrub01 = step.ClipSeconds > 0f ? (float)((into / step.ClipSeconds) % 1d) : float.NaN;
                    // A one-shot that has played to its end and is not repeated whole holds its last frame.
                    if (step.ClipSeconds > 0f && into >= step.ClipSeconds && into >= length - 1e-4) s.Scrub01 = 1f;
                    return true;
                }
                t -= length;
                if (step.Walk) at = step.At;
                else heading = step.FacingDegrees;
            }
            return false;
        }

        /// <summary>The bearing of a ground direction: 0 = north (up the screen), 90 = east.</summary>
        public static float Bearing(Vector2 d) => Mathf.Repeat(Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, 360f);

        // ---- the pieces ---------------------------------------------------------------------------------------------

        /// <summary>
        /// Where <paramref name="piece"/> is <paramref name="since"/> real seconds after she arrived, in this window,
        /// and how many Fill steps on it have been done by then. <see cref="ChoreoPieceWhere.Untold"/> before the first
        /// step that acts on it, when none does, and outside the window. Pure; allocation-free.
        /// </summary>
        public ChoreoPieceWhere PieceAt(string piece, double since, double windowSeconds, float walkSpeed, out int fills) =>
            PieceAt(piece, since, windowSeconds, walkSpeed, out fills, out _, out _, out _);

        /// <summary>As <see cref="PieceAt(string,double,double,float,out int)"/>, also saying whether a step has emptied
        /// it (its fill counts from there) and where the last step that set it down put it (metres from the station).</summary>
        public ChoreoPieceWhere PieceAt(string piece, double since, double windowSeconds, float walkSpeed, out int fills,
                                        out bool emptied, out bool placed, out Vector2 placedAt)
        {
            fills = 0;
            emptied = false;
            placed = false;
            placedAt = default;
            if (string.IsNullOrEmpty(piece) || double.IsNaN(since)) return ChoreoPieceWhere.Untold;
            if (since >= windowSeconds) since = windowSeconds;   // after she leaves: as she left it
            if (since < 0d) return ChoreoPieceWhere.Untold;
            Layout(windowSeconds, walkSpeed, out float opening, out float cycle, out int cycles, out double closingStart,
                   out float stretchEach, out bool stretchInClosing);
            ListSeconds(Opening, StartAt, walkSpeed, out Vector2 afterOpening);
            float openingStretch = stretchInClosing ? 0f : stretchEach;
            float openingLength = opening + openingStretch * StretchCount(Opening);
            var where = ChoreoPieceWhere.Untold;
            var mark = new Mark();
            Scan(Opening, piece, 0d, Math.Min(since, openingLength), StartAt, walkSpeed, openingStretch, ref where, ref fills, ref mark);
            if (cycles > 0 && cycle > 0f && Loop != null && Loop.Length > 0 && since > openingLength)
            {
                double inLoop = Math.Min(since - openingLength, cycles * (double)cycle);
                int whole = (int)Math.Floor(inLoop / cycle);
                int perCycle = 0;
                var cycleWhere = ChoreoPieceWhere.Untold;
                var cycleMark = new Mark();
                Scan(Loop, piece, 0d, cycle, afterOpening, walkSpeed, 0f, ref cycleWhere, ref perCycle, ref cycleMark);
                if (whole > 0)
                {
                    fills = cycleMark.Emptied ? perCycle : fills + perCycle * whole;
                    if (cycleWhere != ChoreoPieceWhere.Untold) where = cycleWhere;
                    mark.Merge(cycleMark);
                }
                Scan(Loop, piece, 0d, inLoop - whole * (double)cycle, afterOpening, walkSpeed, 0f, ref where, ref fills, ref mark);
            }
            if (since >= closingStart)
                Scan(Closing, piece, 0d, since - closingStart, afterOpening, walkSpeed, stretchInClosing ? stretchEach : 0f,
                     ref where, ref fills, ref mark);
            emptied = mark.Emptied;
            placed = mark.Placed;
            placedAt = mark.PlacedAt;
            // Before the first step that acts on it, it is where that step finds it: on its place for a piece taken
            // up, inside for one brought out, in her hands for one set down.
            if (where == ChoreoPieceWhere.Untold)
                switch (FirstActionOn(piece))
                {
                    case ChoreoPieceAction.PickUp:
                    case ChoreoPieceAction.PutAway: where = ChoreoPieceWhere.AtHome; break;
                    case ChoreoPieceAction.BringOut: where = ChoreoPieceWhere.Gone; break;
                    case ChoreoPieceAction.SetDown: where = ChoreoPieceWhere.InHands; break;
                }
            return where;
        }

        /// <summary>What a scan saw besides where the piece is: an emptying, and the last place it was set down.</summary>
        struct Mark
        {
            public bool Emptied, Placed;
            public Vector2 PlacedAt;

            public void Merge(in Mark later)
            {
                Emptied |= later.Emptied;
                if (later.Placed) { Placed = true; PlacedAt = later.PlacedAt; }
            }
        }

        static void Scan(ChoreoStep[] list, string piece, double start, double until, Vector2 from, float walkSpeed,
                         float stretch, ref ChoreoPieceWhere where, ref int fills, ref Mark mark)
        {
            if (list == null) return;
            double t = start;
            Vector2 at = from;
            for (int i = 0; i < list.Length; i++)
            {
                ref readonly ChoreoStep step = ref list[i];
                float length = StepLength(in step, at, walkSpeed) + (step.Stretch && !step.Walk ? stretch : 0f);
                double actAt = t + Math.Min(step.ActAtSeconds, length);
                if (actAt > until) return;
                if (step.Action != ChoreoPieceAction.None && step.Piece == piece)
                {
                    Apply(step.Action, ref where, ref fills);
                    if (step.Action == ChoreoPieceAction.Empty) mark.Emptied = true;
                    if (step.Action == ChoreoPieceAction.SetDown) { mark.Placed = true; mark.PlacedAt = step.PlaceAt; }
                }
                t += length;
                if (step.Walk) at = step.At;
            }
        }

        static void Apply(ChoreoPieceAction action, ref ChoreoPieceWhere where, ref int fills)
        {
            switch (action)
            {
                case ChoreoPieceAction.PickUp:
                case ChoreoPieceAction.BringOut: where = ChoreoPieceWhere.InHands; break;
                case ChoreoPieceAction.PutAway: where = ChoreoPieceWhere.Gone; break;
                case ChoreoPieceAction.SetDown: where = ChoreoPieceWhere.AtHome; break;
                case ChoreoPieceAction.Fill: fills++; break;
                case ChoreoPieceAction.Empty: fills = 0; break;
            }
        }

        /// <summary>The first action any step takes on <paramref name="piece"/>, in authored order (opening, loop,
        /// closing); None when no step does.</summary>
        public ChoreoPieceAction FirstActionOn(string piece) =>
            First(Opening, piece) is var a && a != ChoreoPieceAction.None ? a
            : First(Loop, piece) is var b && b != ChoreoPieceAction.None ? b
            : First(Closing, piece);

        /// <summary>The last action any step takes on <paramref name="piece"/> (closing, loop, opening); None when none.</summary>
        public ChoreoPieceAction LastActionOn(string piece) =>
            Last(Closing, piece) is var a && a != ChoreoPieceAction.None ? a
            : Last(Loop, piece) is var b && b != ChoreoPieceAction.None ? b
            : Last(Opening, piece);

        static ChoreoPieceAction First(ChoreoStep[] list, string piece)
        {
            if (list != null)
                for (int i = 0; i < list.Length; i++)
                    if (Moves(list[i].Action) && list[i].Piece == piece) return list[i].Action;
            return ChoreoPieceAction.None;
        }

        static ChoreoPieceAction Last(ChoreoStep[] list, string piece)
        {
            if (list != null)
                for (int i = list.Length - 1; i >= 0; i--)
                    if (Moves(list[i].Action) && list[i].Piece == piece) return list[i].Action;
            return ChoreoPieceAction.None;
        }

        static bool Moves(ChoreoPieceAction a) =>
            a == ChoreoPieceAction.PickUp || a == ChoreoPieceAction.PutAway || a == ChoreoPieceAction.SetDown
            || a == ChoreoPieceAction.BringOut;

        /// <summary>True when the piece is in her hands as she arrives (the first thing done to it is setting it down).</summary>
        public bool ArrivesCarrying(string piece) => FirstActionOn(piece) == ChoreoPieceAction.SetDown;

        /// <summary>True when the piece is in her hands as she leaves (the last thing done to it is taking it up).</summary>
        public bool LeavesCarrying(string piece) =>
            LastActionOn(piece) is var a && (a == ChoreoPieceAction.PickUp || a == ChoreoPieceAction.BringOut);

        /// <summary>The real seconds after her arrival that the board turns, in this window; NaN when no step turns it.</summary>
        public double TurnSecondsAfterArrival(double windowSeconds, float walkSpeed)
        {
            Layout(windowSeconds, walkSpeed, out float opening, out float cycle, out int cycles, out double closingStart,
                   out float stretchEach, out bool stretchInClosing);
            ListSeconds(Opening, StartAt, walkSpeed, out Vector2 afterOpening);
            float openingStretch = stretchInClosing ? 0f : stretchEach;
            double t = FindTurn(Opening, 0d, StartAt, walkSpeed, openingStretch);
            if (!double.IsNaN(t)) return t;
            return FindTurn(Closing, closingStart, afterOpening, walkSpeed, stretchInClosing ? stretchEach : 0f);
        }

        static double FindTurn(ChoreoStep[] list, double start, Vector2 from, float walkSpeed, float stretch)
        {
            if (list == null) return double.NaN;
            double t = start;
            Vector2 at = from;
            for (int i = 0; i < list.Length; i++)
            {
                ref readonly ChoreoStep step = ref list[i];
                float length = StepLength(in step, at, walkSpeed) + (step.Stretch && !step.Walk ? stretch : 0f);
                if (step.Action == ChoreoPieceAction.Turn) return t + Math.Min(step.ActAtSeconds, length);
                t += length;
                if (step.Walk) at = step.At;
            }
            return double.NaN;
        }

        /// <summary>The prop with this id, or false.</summary>
        public bool TryProp(string id, out ChoreoProp prop)
        {
            if (Props != null)
                for (int i = 0; i < Props.Length; i++)
                    if (Props[i].Id == id) { prop = Props[i]; return true; }
            prop = default;
            return false;
        }

        // ---- reading her plan ---------------------------------------------------------------------------------------

        /// <summary>
        /// Real seconds since block <paramref name="block"/>'s person arrived at its station at
        /// <paramref name="hourOfDay"/>, and the real seconds from that arrival to the next departure. Pure.
        /// </summary>
        public static void Window(RoutinePlan plan, int block, float hourOfDay, float secondsPerGameHour,
                                  out double since, out double window)
        {
            since = double.NaN;
            window = 0d;
            if (plan == null || block < 0 || block >= plan.BlockCount) return;
            float arrival = plan.ArrivalHour(block, secondsPerGameHour);
            float next = plan.DepartureHours[(block + 1) % plan.BlockCount];
            float length = RoutineSchedule.ElapsedHours(next, arrival);
            if (plan.BlockCount == 1 || length <= 0f) length = RoutineSchedule.HoursPerDay;
            window = length * (double)secondsPerGameHour;
            float elapsed = RoutineSchedule.ElapsedHours(hourOfDay, arrival);
            // An hour past the window (the next block's walk) or before the arrival (this block's own walk) reads as
            // elapsed past the window: tell the two apart by the block the clock is in.
            int now = RoutineSchedule.BlockIndexAt(hourOfDay, plan.DepartureHours);
            if (now != block) { since = elapsed * (double)secondsPerGameHour; if (since < window) since = window; return; }
            plan.StationWindowAt(hourOfDay, secondsPerGameHour, out _, out float hoursSince, out _);
            since = hoursSince * (double)secondsPerGameHour;
        }

        /// <summary>
        /// The clock's pose with this block's choreography played on it: once she has arrived (not walking her
        /// routine's leg) and is out of doors, at the step's place and facing. Every other pose is returned as it came.
        /// Pure; allocation-free. Her station is the pose's place less <see cref="StartAt"/> (where she was placed).
        /// </summary>
        public static RoutinePose Choreograph(RoutinePlan plan, in RoutinePose pose, float hourOfDay,
                                              float secondsPerGameHour, out Sample sample)
        {
            sample = default;
            if (plan == null || pose.Walking || pose.Shelter != RoutineShelter.Outdoors) return pose;
            if (!(plan.DoingAt(pose.BlockIndex) is NpcChoreographyActivityDef c)) return pose;
            Window(plan, pose.BlockIndex, hourOfDay, secondsPerGameHour, out double since, out double window);
            if (!c.TrySampleAt(since, window, plan.WalkSpeedMetresPerSecond, 0d, out sample)) return pose;
            Vector2 station = pose.Position - c.StartAt;
            return new RoutinePose(station + sample.Offset, pose.BlockIndex, pose.Activity, false,
                                   sample.HeadingDegrees, pose.Shelter, pose.Storey);
        }
    }
}
