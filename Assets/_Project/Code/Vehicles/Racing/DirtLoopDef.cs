using System;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>A flagged loop ridden against the clock: where it starts, its gates in order, what a missed one costs and
    /// the times to beat on each machine. Placed in the region's own metres.</summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Vehicles/Dirt Loop", fileName = "DirtLoop")]
    public sealed class DirtLoopDef : ScriptableObject
    {
        [Serializable]
        public struct Gate
        {
            public Vector2 Middle;
            [Tooltip("The way it is ridden through.")]
            public Vector2 Forward;
            [Min(0.5f)] public float WidthMetres;
            public RaceLine Line => RaceLine.Across(Middle, Forward, WidthMetres);
        }

        /// <summary>A length of the track with a width of its own: room to pass at a ramp, or a narrow place kept for character.</summary>
        [Serializable]
        public struct Stretch
        {
            public string Name;
            [Tooltip("Metres from the start, the way it is ridden. To may lie past the start again.")]
            public float FromMetres, ToMetres;
            [Min(0.5f)] public float HalfWidth;
        }

        /// <summary>Something that stood where the track is worn, and where it stands now: moved, never taken away.</summary>
        [Serializable]
        public struct Setback
        {
            public string Name;
            public Vector2 From, To;
        }

        /// <summary>The posted times for one machine, slowest first.</summary>
        [Serializable]
        public struct Board
        {
            [Tooltip("The machine these are for (vehicle.*).")]
            public string VehicleId;
            [Tooltip("What the card calls her.")]
            public string Called;
            [Tooltip("How she takes the mounds, and how she slides. Hers from the first time she is ridden here.")]
            public VehicleJumpDef Jump;
            public VehicleSlideDef Slide;
            public LoopPostedTime[] Times;
        }

        public string Id;
        public string DisplayName;
        [Tooltip("The region it stands in (region.*).")]
        public string RegionId;

        [Header("The start")]
        public Vector2 StartPlace;
        public Vector2 StartForward = Vector2.right;
        [Min(0.5f)] public float StartRadiusMetres = 3f;
        [Tooltip("How far off the rider's nose may point, in degrees.")]
        [Range(5f, 180f)] public float StartFacingDegrees = 60f;
        [Tooltip("Slower than this to be started.")]
        [Min(0.1f)] public float StartSpeedMetresPerSecond = 1.5f;
        [Min(0f)] public float CountdownSeconds = 3f;
        [Tooltip("The card shows itself this near the start.")]
        [Min(1f)] public float ShowWithinMetres = 45f;

        [Header("The gates, in order; the last is the finish")]
        public Gate[] Gates = Array.Empty<Gate>();
        [Tooltip("What each missed gate adds to the time.")]
        [Min(0f)] public float MissedGateSeconds = 8f;
        [Tooltip("Riding past the next gate no further than this from its middle, outside its stakes, is missing it.")]
        [Min(1f)] public float MissReachMetres = 14f;
        [Tooltip("How many gates further on may be taken when the next one was not; past that, go back for it.")]
        [Min(0)] public int SkipAhead = 2;

        [Header("The worn dirt along the riding line")]
        [Min(0.5f)] public float StraightHalfWidth = 1.9f;
        [Min(0.5f)] public float BendHalfWidth = 2.8f;
        [Tooltip("A bend this tight or tighter is as wide as bends get.")]
        [Min(1f)] public float BendRadiusMetres = 9f;
        [Tooltip("Lengths with a width of their own; everywhere else the bend decides.")]
        public Stretch[] Stretches = Array.Empty<Stretch>();
        [Tooltip("Trees and stones set beside the track. The map step 'Dirt Loop Trees' moves them.")]
        public Setback[] Setbacks = Array.Empty<Setback>();
        [Tooltip("The earth heaped on it, in order round the track.")]
        public DirtMound[] Mounds = Array.Empty<DirtMound>();
        [Tooltip("Earth from its dark side to its lit one.")]
        public Color[] MoundTones = Array.Empty<Color>();
        [Header("The shade under a machine in the air")]
        [Min(0.1f)] public float ShadeMetres = 1.7f;
        public Color ShadeTint = new Color(0.05f, 0.05f, 0.08f, 0.5f);
        [Tooltip("Higher: it shrinks sooner as she rises.")]
        [Min(0f)] public float ShadeShrinkPerMetre = 0.45f;

        [Header("The edges, only while it is raced on")]
        public TrackWallLook Walls;

        [Header("Lanterns to ride by at night")]
        public TrackLanternLook Lanterns;

        [Header("Putting the edges out")]
        [Tooltip("The screen goes dark, stays dark and clears again: seconds of each.")]
        public Vector3 DarkSeconds = new Vector3(0.4f, 1.4f, 0.4f);
        [Tooltip("Game minutes that pass in the dark.")]
        [Min(0f)] public float RollOutGameMinutes = 10f;
        [Tooltip("They are back on the stack once the rider is this far from the track.")]
        [Min(5f)] public float PutAwayMetres = 45f;
        [Tooltip("Where the stack of bales and boards stands between races.")]
        public Vector2 StackPlace;
        [Tooltip("The stack under its tarp, and the tarp left lying while the bales are out. Empty: a plain stand-in.")]
        public Sprite StackCovered, StackOpen;
        public Vector2 SignPlace;
        [Tooltip("The ground each takes up, metres round its place.")]
        public Vector2 StackSolid, SignSolid;

        [Header("What it pays")]
        [Tooltip("For beating your own best on a machine, once a day in all.")]
        [Min(0)] public int DailyCoins = 5;

        public LoopRunWords Words = new LoopRunWords();

        [Header("What stands on the ground")]
        public Sprite Stake;
        public Material StakeMaterial;
        public Color NextTint = Color.white;
        public Color OtherTint = Color.white;
        [Tooltip("The plain flag on each gate stake: a flat patch of colour until somebody draws one.")]
        public Vector2 FlagSizeMetres = new Vector2(0.9f, 0.55f);
        [Min(0f)] public float FlagTopMetres = 2.1f;
        [Tooltip("The flags of the gate that is next.")]
        public Color NextFlag = Color.red;
        public Color OtherFlag = Color.white;
        [Tooltip("Single stakes that mark where not to ride, such as the outside of a bend by the cliff.")]
        public Vector2[] Markers = Array.Empty<Vector2>();

        [Header("The times to beat")]
        public Board[] Boards = Array.Empty<Board>();

        [Tooltip("The line a good rider takes, once round from the start past the finish: what a computer rider follows.")]
        public Vector2[] RidingLine = Array.Empty<Vector2>();

        /// <summary>The widest the worn dirt gets anywhere, half of it.</summary>
        public float WidestHalf
        {
            get
            {
                float widest = Mathf.Max(StraightHalfWidth, BendHalfWidth);
                for (int i = 0; i < Stretches.Length; i++) widest = Mathf.Max(widest, Stretches[i].HalfWidth);
                return widest;
            }
        }

        public LoopPostedTime[] TimesFor(string vehicleId)
        {
            for (int i = 0; i < Boards.Length; i++) if (Boards[i].VehicleId == vehicleId) return Boards[i].Times;
            return null;
        }

        public bool TryBoard(string vehicleId, out Board board)
        {
            for (int i = 0; i < Boards.Length; i++) if (Boards[i].VehicleId == vehicleId) { board = Boards[i]; return true; }
            board = default;
            return false;
        }

        private void OnValidate()
        {
            for (int i = 0; i < Gates.Length; i++)
                if (Gates[i].Forward == Vector2.zero) Debug.LogError($"[DirtLoop] '{name}': gate {i + 1} has no way through it.", this);
            foreach (Board board in Boards)
                for (int i = 1; board.Times != null && i < board.Times.Length; i++)
                    if (board.Times[i].Seconds > board.Times[i - 1].Seconds)
                        Debug.LogError($"[DirtLoop] '{name}': the times for {board.VehicleId} must run slowest first.", this);
        }
    }
}
