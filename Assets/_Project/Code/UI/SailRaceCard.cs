using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.UI
{
    /// <summary>What a skipper needs told in a race and no more: the countdown, the next mark and which side to leave
    /// it, lap and place, the wind, and a word when something is wrong. It draws an <see cref="ISailRaceReadout"/> it is
    /// handed.</summary>
    public sealed class SailRaceCard : RaceCard
    {
        private const float MetresStep = 5f;
        private const float KnotsPerMetrePerSecond = 1.943844f;
        private static readonly string[] Winds =
            { "N", "NNE", "NE", "ENE", "E", "ESE", "SE", "SSE", "S", "SSW", "SW", "WSW", "W", "WNW", "NW", "NNW" };

        private ISailRaceReadout _race;
        private int _bigKey = int.MinValue, _smallKey = int.MinValue, _noticeKey = int.MinValue, _windKey = int.MinValue;

        public string WindLine => FootLine;
        protected override float ArrowHidesMetres => 7f;
        protected override Vector3 RacerRoom => new Vector3(170f, 90f, 270f);
        protected override Vector3 MarkRoom => new Vector3(60f, 40f, 110f);
        // A race that has gone (its object destroyed) takes its card with it.
        protected override bool Over => _race == null || (_race is Object gone && gone == null);

        /// <summary>Show a race; the arrow and the rival's tag are placed by the camera it is watched through.</summary>
        public static SailRaceCard Show(ISailRaceReadout race, Camera view)
        {
            var card = Make<SailRaceCard>("SailRaceCard", view);
            card._race = race;
            card.NameTheOther("Rival");
            card.Paint();
            return card;
        }

        protected override bool Say(out Places places)
        {
            places = default;
            if (!_race.TryRead(out SailRaceView view)) return false;
            PaintBig(in view);
            PaintSmall(in view);
            PaintNotice(in view);
            PaintWind();
            bool done = view.Stage == SailRaceStage.Finished;
            places = new Places
            {
                Shown = true, HasOther = true, KeepsNextClear = !done,
                PointsAtNext = !done && view.Stage != SailRaceStage.Stopped,
                Player = _race.BoatPosition, Next = view.NextPosition, Other = _race.RivalPosition,
            };
            return true;
        }

        private void PaintBig(in SailRaceView v)
        {
            int metres = Mathf.RoundToInt(v.NextMetres / MetresStep) * (int)MetresStep;
            int key = v.Stage switch
            {
                SailRaceStage.Countdown => 1000000 + Mathf.CeilToInt(v.SecondsToGun),
                SailRaceStage.Finished => 2000000 + v.Place,
                SailRaceStage.Stopped => 3000000,
                _ => (!v.Started ? 5000000 : v.Lap == v.Laps ? 4000000 : 4500000) + v.NextMark * 10000 + metres,
            };
            if (key == _bigKey) return;
            _bigKey = key;
            Big.text = v.Stage switch
            {
                SailRaceStage.Countdown => $"Start in {Mathf.CeilToInt(v.SecondsToGun)}",
                SailRaceStage.Finished => v.Place == 1 ? "Finished: you won" : "Finished: second",
                SailRaceStage.Stopped => "Race stopped",
                _ when v.NextMark == 0 => $"{(!v.Started ? "Start" : v.Lap == v.Laps ? "Finish" : "Next lap")}: {metres} m",
                _ => $"Mark {v.NextMark}: {metres} m",
            };
            Turn.text = v.Stage switch
            {
                SailRaceStage.Countdown => "A and D steer",
                SailRaceStage.Finished or SailRaceStage.Stopped => "Backspace: again",
                _ when v.NextMark == 0 => "between white buoys",
                _ => v.LeaveToPort ? "keep it on your LEFT" : "keep it on your RIGHT",
            };
        }

        private void PaintSmall(in SailRaceView v)
        {
            int seconds = Mathf.FloorToInt(v.ElapsedSeconds);
            bool over = v.Stage == SailRaceStage.Finished;
            bool gap = over && !float.IsNaN(v.FinishGapSeconds);
            int key = seconds * 100 + v.Lap * 10 + v.Place + (over ? 5000000 : 0) + (gap ? 2000000 : 0)
                + (v.Stage == SailRaceStage.Countdown ? 1 << 30 : 0);
            if (key == _smallKey) return;
            _smallKey = key;
            string clock = $"{seconds / 60}:{seconds % 60:00}";
            Small.text = v.Stage switch
            {
                SailRaceStage.Countdown => "The wind does the rest",
                SailRaceStage.Finished => gap
                    ? $"{clock}, {(v.FinishGapSeconds <= 0f ? "ahead by" : "behind by")} {Mathf.Abs(v.FinishGapSeconds):0} s"
                    : clock,
                SailRaceStage.Stopped => "",
                _ => $"Lap {v.Lap} of {v.Laps}   {(v.Place == 1 ? "1st" : "2nd")}   {clock}",
            };
        }

        private void PaintNotice(in SailRaceView v)
        {
            int moored = Mathf.CeilToInt(_race.SecondsToLetGo);
            int key = v.Stage == SailRaceStage.Finished || v.Stage == SailRaceStage.Stopped ? 0
                : moored > 0 ? 100 + moored
                : v.OverEarly ? 1 : v.Missed ? 2 : _race.TooCloseToTheWind ? 3 : 0;
            if (key == _noticeKey) return;
            _noticeKey = key;
            Notice.text = key switch
            {
                0 => "",
                1 => "Too soon: go back behind the line",
                2 => "Missed the mark: go back round it",
                3 => "Too close to the wind: turn away from it",
                _ => $"Mooring let go in {moored}",
            };
        }

        private void PaintWind()
        {
            Vector2 wind = _race.Wind;
            int knots = Mathf.RoundToInt(wind.magnitude * KnotsPerMetrePerSecond);
            float from = Mathf.Repeat(Mathf.Atan2(-wind.x, -wind.y) * Mathf.Rad2Deg, 360f);
            int point = Mathf.RoundToInt(from / 22.5f) % 16;
            int key = knots * 16 + point;
            if (key == _windKey) return;
            _windKey = key;
            Foot.text = knots == 0 ? "No wind" : $"Wind from {Winds[point]}, {knots} kn";
        }
    }
}
