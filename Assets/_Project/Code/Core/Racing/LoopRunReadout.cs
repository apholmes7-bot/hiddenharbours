using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>Where a run round a flagged loop stands.</summary>
    public enum LoopRunStage
    {
        Waiting, Countdown, Riding, Finished,
        /// <summary>The screen is dark a moment while the edges are put out.</summary>
        SettingUp,
    }

    /// <summary>What a rider needs told on a loop against the clock: a value, rebuilt when asked for, never saved.</summary>
    public struct LoopRunView
    {
        public LoopRunStage Stage;
        /// <summary>Seconds left before the off; 0 once it has gone.</summary>
        public float SecondsToGo;
        /// <summary>The clock since the off, without what missed gates cost; frozen at the finish.</summary>
        public float ElapsedSeconds;
        /// <summary>What the missed gates have cost so far.</summary>
        public float MissedSeconds;
        public int MissedGates;
        /// <summary>1-based gate that is next; the last one is the finish.</summary>
        public int NextGate;
        public int Gates;
        /// <summary>The next gate's middle, or the starting place while waiting.</summary>
        public Vector2 NextPosition;
        public float NextMetres;
        /// <summary>The last gate that was passed was missed.</summary>
        public bool JustMissed;
        /// <summary>Waiting: near enough, slow enough and facing the right way to be started.</summary>
        public bool Ready;
        /// <summary>Waiting: in the starting place but pointing the wrong way.</summary>
        public bool WrongWay;
        /// <summary>This rider's best on this machine; 0 when there is none.</summary>
        public float BestSeconds;
        /// <summary>Edges stand all along the track, so nobody needs pointing on.</summary>
        public bool EdgesShowTheWay;
        /// <summary>Finished: quicker than this rider had ever been on this machine.</summary>
        public bool NewBest;
        /// <summary>Finished: what that paid today.</summary>
        public int Coins;
        /// <summary>How dark the screen is, 0 to 1.</summary>
        public float Dark;
        public float TotalSeconds => ElapsedSeconds + MissedSeconds;
    }

    /// <summary>One posted time.</summary>
    [System.Serializable]
    public struct LoopPostedTime
    {
        [Tooltip("Whose time it is, as the card names them.")]
        public string Name;
        [Min(0f)] public float Seconds;

        /// <summary>How many posted times this one is under, in the tenths the card shows.</summary>
        public static int Beaten(LoopPostedTime[] posted, float seconds)
        {
            int count = 0;
            for (int i = 0; i < posted.Length; i++)
                if (Mathf.RoundToInt(seconds * 10f) < Mathf.RoundToInt(posted[i].Seconds * 10f)) count++;
            return count;
        }
    }

    /// <summary>A flagged loop as its rider sees it. The loop owns the facts; a display only reads.</summary>
    public interface ILoopRunReadout
    {
        /// <summary>False when there is nothing to show: nobody riding, or too far off to care.</summary>
        bool TryRead(out LoopRunView view);
        Vector2 RiderPosition { get; }
        /// <summary>The posted times for the machine being ridden, slowest first.</summary>
        LoopPostedTime[] Posted { get; }
        LoopRunWords Words { get; }
        /// <summary>What the machine being ridden is called, "the quad".</summary>
        string Machine { get; }
        /// <summary>What a missed gate costs.</summary>
        float MissedGateSeconds { get; }
        /// <summary>Where the lanterns stand, on the ground, when they are out.</summary>
        System.Collections.Generic.IReadOnlyList<Vector2> LanternPlaces { get; }
        bool LanternsOut { get; }
    }

    /// <summary>A loop now stands in the world, for whoever draws its card.</summary>
    public readonly struct LoopRunPutUp
    {
        public readonly ILoopRunReadout Run;
        public LoopRunPutUp(ILoopRunReadout run) { Run = run; }
    }
}
