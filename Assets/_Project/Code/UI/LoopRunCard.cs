using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.UI
{
    /// <summary>What a rider needs told on a flagged loop and no more: where to start, the countdown, the next gate and the
    /// clock, a word when a gate was missed, and at the end the time against the posted ones.</summary>
    public sealed class LoopRunCard : RaceCard
    {
        private const float MetresStep = 5f, TenthsPerSecond = 10f;
        private ILoopRunReadout _run;
        private int _key = int.MinValue, _noticeKey = int.MinValue;

        protected override float ArrowHidesMetres => 5f;
        protected override Vector3 RacerRoom => new Vector3(120f, 90f, 150f);
        protected override Vector3 MarkRoom => new Vector3(150f, 60f, 140f);
        protected override bool Over => _run == null || (_run is Object gone && gone == null);

        public static LoopRunCard Show(ILoopRunReadout run, Camera view)
        {
            var card = Make<LoopRunCard>("LoopRunCard", view);
            card._run = run;
            card.Paint();
            return card;
        }

        protected override bool Say(out Places places)
        {
            places = default;
            if (!_run.TryRead(out LoopRunView view)) return true;      // nobody riding here: nothing on the page
            Lines(in view);
            Warn(in view);
            bool going = view.Stage != LoopRunStage.Finished;
            places = new Places
            {
                Shown = true, KeepsNextClear = going, PointsAtNext = going && !view.EdgesShowTheWay,
                Player = _run.RiderPosition, Next = view.NextPosition,
            };
            return true;
        }

        private void Lines(in LoopRunView v)
        {
            int metres = Mathf.RoundToInt(v.NextMetres / MetresStep) * (int)MetresStep;
            int key = v.Stage switch
            {
                LoopRunStage.Waiting => (v.Ready ? 1 : 0) + metres * 2,
                LoopRunStage.Countdown => 1000000 + Mathf.CeilToInt(v.SecondsToGo),
                LoopRunStage.Finished => 2000000 + Mathf.RoundToInt(v.TotalSeconds * TenthsPerSecond),
                _ => 3000000 + v.NextGate * 10000 + Mathf.FloorToInt(v.TotalSeconds),
            };
            if (key == _key) return;
            _key = key;
            LoopPostedTime[] posted = _run.Posted;
            switch (v.Stage)
            {
                case LoopRunStage.Waiting:
                    Big.text = v.Ready ? "Ready: press E" : $"Start: {metres} m";
                    Turn.text = "Once round the flags";
                    Small.text = Times(posted);
                    Foot.text = v.BestSeconds > 0f ? $"Your best {Clock(v.BestSeconds)}" : "";
                    break;
                case LoopRunStage.Countdown:
                    Big.text = $"{Mathf.CeilToInt(v.SecondsToGo)}";
                    Turn.text = v.EdgesShowTheWay ? "Follow the track" : "Follow the arrow";
                    Small.text = v.EdgesShowTheWay ? "" : "Ride between the stakes";
                    break;
                case LoopRunStage.Finished:
                    int beaten = Beaten(posted, v.TotalSeconds);
                    Big.text = Clock(v.TotalSeconds);
                    Turn.text = beaten == 0 ? "No posted time beaten" : beaten == posted.Length ? "Beat them all" : $"Beat {beaten} of {posted.Length}";
                    Small.text = Times(posted);
                    Foot.text = v.MissedGates > 0 ? $"{v.MissedGates} missed: {v.MissedSeconds:0} s added" : "Backspace: again";
                    break;
                default:
                    Big.text = v.NextGate == v.Gates ? "Finish" : $"Gate {v.NextGate} of {v.Gates}";
                    int seconds = Mathf.FloorToInt(v.TotalSeconds);
                    Turn.text = $"{seconds / 60}:{seconds % 60:00}";
                    int next = NextToBeat(posted, v.TotalSeconds);
                    Small.text = next < 0 ? "" : $"{posted[next].Name}: {Whole(posted[next].Seconds)}";
                    Foot.text = v.MissedGates > 0 ? $"{v.MissedGates} missed: {v.MissedSeconds:0} s added" : "";
                    break;
            }
        }

        private void Warn(in LoopRunView v)
        {
            int key = v.Stage == LoopRunStage.Waiting && v.WrongWay ? 1 : v.Stage == LoopRunStage.Riding && v.JustMissed ? 2 : 0;
            if (key == _noticeKey) return;
            _noticeKey = key;
            Notice.text = key == 1 ? "Turn round: face the first gate" : key == 2 ? "Missed a gate: ride on" : "";
        }

        /// <summary>How many posted times this one is under.</summary>
        public static int Beaten(LoopPostedTime[] posted, float seconds)
        {
            int count = 0;
            for (int i = 0; i < posted.Length; i++) if (seconds < posted[i].Seconds) count++;
            return count;
        }

        // The quickest one still to be had: posted slowest first.
        private static int NextToBeat(LoopPostedTime[] posted, float seconds)
        {
            for (int i = posted.Length - 1; i >= 0; i--) if (seconds < posted[i].Seconds) return i;
            return -1;
        }

        private static string Times(LoopPostedTime[] posted)
        {
            string line = "";
            for (int i = 0; i < posted.Length; i++) line += (i > 0 ? "  " : "") + Whole(posted[i].Seconds);
            return line;
        }

        private static string Whole(float seconds)
        {
            int whole = Mathf.RoundToInt(seconds);
            return $"{whole / 60}:{whole % 60:00}";
        }

        private static string Clock(float seconds)
        {
            int tenths = Mathf.RoundToInt(seconds * TenthsPerSecond);
            return $"{tenths / 600}:{tenths / 10 % 60:00}.{tenths % 10}";
        }
    }
}
