using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>Where a race stands for one boat.</summary>
    public enum SailRaceStage { Countdown, Racing, Finished, Stopped }

    /// <summary>What one racing boat's skipper needs told: a value, rebuilt when asked for, never saved.</summary>
    public struct SailRaceView
    {
        public SailRaceStage Stage;
        /// <summary>Seconds left before the gun; 0 once it has gone.</summary>
        public float SecondsToGun;
        /// <summary>Seconds since the gun; frozen at her own finish.</summary>
        public float ElapsedSeconds;
        /// <summary>True once she has crossed the start line properly.</summary>
        public bool Started;
        /// <summary>She was over the line at the gun and must go back.</summary>
        public bool OverEarly;
        /// <summary>1-based lap she is on, never past <see cref="Laps"/>.</summary>
        public int Lap;
        public int Laps;
        /// <summary>1 = leading.</summary>
        public int Place;
        public int Boats;
        /// <summary>1-based number of the next mark; 0 when the start or finish line is next.</summary>
        public int NextMark;
        /// <summary>The next mark goes down her port side.</summary>
        public bool LeaveToPort;
        /// <summary>The next mark, or the middle of the line.</summary>
        public Vector2 NextPosition;
        public float NextMetres;
        /// <summary>She has gone past the next mark without rounding it.</summary>
        public bool Missed;
        /// <summary>Her finishing time less the other boat's (minus = she won); NaN until both are in.</summary>
        public float FinishGapSeconds;
    }

    /// <summary>A running race as one boat's skipper sees it. The race owns the facts; a display only reads.</summary>
    public interface ISailRaceReadout
    {
        /// <summary>False when there is nothing to show.</summary>
        bool TryRead(out SailRaceView view);
        /// <summary>Where the boat is, for a pointer drawn beside her.</summary>
        Vector2 BoatPosition { get; }
        /// <summary>Where the rival is, for a tag drawn over her.</summary>
        Vector2 RivalPosition { get; }
        /// <summary>The wind over the course: the way it blows towards, metres per second.</summary>
        Vector2 Wind { get; }
        /// <summary>She is pointing too close to the wind to sail.</summary>
        bool TooCloseToTheWind { get; }
        /// <summary>Seconds until her start mooring is let go; 0 once she is sailing.</summary>
        float SecondsToLetGo { get; }
    }
}
