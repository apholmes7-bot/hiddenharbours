using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>Where a run round a flagged loop stands.</summary>
    public enum LoopRunStage { Waiting, Countdown, Riding, Finished }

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
        /// <summary>This rider's best on this machine since the loop was put up; 0 when there is none.</summary>
        public float BestSeconds;
        /// <summary>Edges stand all along the track, so nobody needs pointing on.</summary>
        public bool EdgesShowTheWay;
        public float TotalSeconds => ElapsedSeconds + MissedSeconds;
    }

    /// <summary>One posted time.</summary>
    [System.Serializable]
    public struct LoopPostedTime
    {
        public string Name;
        [Min(0f)] public float Seconds;
    }

    /// <summary>A flagged loop as its rider sees it. The loop owns the facts; a display only reads.</summary>
    public interface ILoopRunReadout
    {
        /// <summary>False when there is nothing to show: nobody riding, or too far off to care.</summary>
        bool TryRead(out LoopRunView view);
        Vector2 RiderPosition { get; }
        /// <summary>The posted times for the machine being ridden, slowest first.</summary>
        LoopPostedTime[] Posted { get; }
    }
}
