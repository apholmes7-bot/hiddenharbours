using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>One run through a loop's gates: which is next, which were missed, and the clock. Fed where the rider was and
    /// is each step; it knows nothing of machines or scenes, so the same path always gives the same time.</summary>
    public sealed class GateRun
    {
        private readonly RaceLine[] _lines;
        private readonly float _missedSeconds, _missReach;
        private readonly int _skipAhead;

        public GateRun(DirtLoopDef loop)
        {
            _lines = new RaceLine[loop.Gates.Length];
            for (int i = 0; i < _lines.Length; i++) _lines[i] = loop.Gates[i].Line;
            _missedSeconds = loop.MissedGateSeconds;
            _missReach = loop.MissReachMetres;
            _skipAhead = loop.SkipAhead;
        }

        public int Count => _lines.Length;
        /// <summary>0-based gate that is next; Count once finished.</summary>
        public int Next { get; private set; }
        public int Missed { get; private set; }
        public bool JustMissed { get; private set; }
        public bool Finished => Next >= _lines.Length;
        public float ElapsedSeconds { get; private set; }
        public float MissedSeconds => Missed * _missedSeconds;
        public float TotalSeconds => ElapsedSeconds + MissedSeconds;

        public void Restart()
        {
            Next = Missed = 0;
            JustMissed = false;
            ElapsedSeconds = 0f;
        }

        /// <summary>The rider went from here to there in this long.</summary>
        public void Step(Vector2 from, Vector2 to, float seconds)
        {
            if (Finished) return;
            float at = 1f;
            int last = Mathf.Min(Next + _skipAhead, _lines.Length - 1);
            for (int i = Next; i <= last; i++)
            {
                if (!_lines[i].Passes(from, to, out float fraction, out float along)) continue;
                if (along >= 0f && along <= 1f)
                {
                    Missed += i - Next;
                    JustMissed = i > Next;
                    Next = i + 1;
                    at = fraction;
                    break;
                }
                // Past the next gate, but outside its stakes. The finish has to be ridden through.
                bool near = (Vector2.LerpUnclamped(from, to, fraction) - _lines[i].Midpoint).magnitude <= _missReach;
                if (i != Next || !near || i == _lines.Length - 1) continue;
                Missed++;
                JustMissed = true;
                Next = i + 1;
                break;
            }
            ElapsedSeconds += Finished ? seconds * at : seconds;
        }
    }
}
