using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.UI;

namespace HiddenHarbours.UI
{
    /// <summary>What a rider needs told on a flagged loop and no more: where to start, the countdown, the next gate and the
    /// clock, a word when a gate was missed, and at the end the time against the posted ones.</summary>
    public sealed class LoopRunCard : RaceCard
    {
        private const float MetresStep = 5f, GoSeconds = 0.8f, DarkReach = 6000f, WordsHeight = 60f;
        private ILoopRunReadout _run;
        private int _key = int.MinValue, _noticeKey = int.MinValue;
        private bool _pad;
        private Image _dark;
        private Text _darkWords;

        /// <summary>What stands on the dark screen.</summary>
        public string DarkLine => _darkWords.enabled ? _darkWords.text : "";

        protected override float PanelWidth => 480f;
        protected override float NoticeWidth => 780f;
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

        protected override void Awake()
        {
            base.Awake();
            RectTransform all = Fill("Dark", Page, Vector2.zero, Vector2.one * DarkReach, Color.black);
            all.anchorMin = all.anchorMax = all.pivot = new Vector2(0.5f, 0.5f);
            _dark = all.GetComponent<Image>();
            _darkWords = PaperUi.MakeText(Page, "", BigSize, TextAnchor.MiddleCenter, 0f,
                (WordsHeight - PaperUi.ReferenceResolution.y) * 0.5f, PaperUi.ReferenceResolution.x, WordsHeight, PaperUi.Chalk);
            Darken(0f);
        }

        private void Darken(float dark)
        {
            bool any = dark > 0f;
            if (_dark.enabled != any) _dark.enabled = _darkWords.enabled = any;
            if (!any) return;
            _dark.color = new Color(0f, 0f, 0f, dark);
            Color ink = _darkWords.color;
            ink.a = dark;
            _darkWords.color = ink;
        }

        protected override bool Say(out Places places)
        {
            places = default;
            if (!_run.TryRead(out LoopRunView view)) return true;      // nobody riding here: nothing on the page
            Lines(in view);
            Warn(in view);
            Darken(view.Dark);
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
            bool pad = ActiveControlDevice.Current == ControlDevice.Gamepad;
            bool off = v.Stage == LoopRunStage.Riding && v.ElapsedSeconds < GoSeconds;
            int key = v.Stage switch
            {
                LoopRunStage.Waiting => (v.Ready ? 1 : 0) + metres * 2,
                LoopRunStage.SettingUp => 900000,
                LoopRunStage.Countdown => 1000000 + Mathf.CeilToInt(v.SecondsToGo),
                LoopRunStage.Finished => 2000000 + Tenths(v.TotalSeconds),
                _ => off ? 2999999 : 3000000 + v.NextGate * 10000 + Mathf.FloorToInt(v.TotalSeconds),
            };
            if (key == _key && pad == _pad) return;
            _key = key;
            _pad = pad;
            LoopPostedTime[] posted = _run.Posted;
            LoopRunWords say = _run.Words;
            Big.text = Turn.text = Small.text = Foot.text = "";
            switch (v.Stage)
            {
                case LoopRunStage.Waiting:
                    if (v.Ready) Big.text = string.Format(say.AtStart, KeyNames.Pick(KeyNames.Interact, KeyNames.PadConfirm));
                    else Big.text = string.Format(say.RidingUp, metres);
                    if (v.BestSeconds > 0f) Small.text = string.Format(say.YourBest, _run.Machine, Clock(v.BestSeconds));
                    break;
                case LoopRunStage.SettingUp:
                    _darkWords.text = say.RollOut;
                    break;
                case LoopRunStage.Countdown:
                    Big.text = $"{Mathf.CeilToInt(v.SecondsToGo)}";
                    break;
                case LoopRunStage.Finished:
                    Big.text = Clock(v.TotalSeconds);
                    Turn.text = Against(posted, v.TotalSeconds, say);
                    Small.text = v.NewBest ? v.Coins > 0 ? string.Format(say.NewBestPaid, v.Coins) : say.NewBest
                        : string.Format(say.YourBest, _run.Machine, Clock(v.BestSeconds));
                    Foot.text = string.Format(say.Again, KeyNames.Pick(KeyNames.Backspace, KeyNames.PadX));
                    break;
                default:
                    if (off) { Big.text = say.Go; break; }
                    Big.text = v.NextGate == v.Gates ? say.LastGate : string.Format(say.Gate, v.NextGate, v.Gates);
                    int seconds = Mathf.FloorToInt(v.TotalSeconds);
                    Turn.text = $"{seconds / 60}:{seconds % 60:00}";
                    int next = NextToBeat(posted, v.TotalSeconds);
                    if (next >= 0) Small.text = string.Format(say.NextToBeat, posted[next].Name, Whole(posted[next].Seconds));
                    break;
            }
        }

        private void Warn(in LoopRunView v)
        {
            int key = v.Stage == LoopRunStage.Waiting && v.WrongWay ? 1 : v.Stage == LoopRunStage.Riding && v.JustMissed ? 2 : 0;
            if (key == _noticeKey) return;
            _noticeKey = key;
            Notice.text = key == 1 ? _run.Words.WrongWay : key == 2 ? string.Format(_run.Words.MissedGate, _run.MissedGateSeconds) : "";
        }

        private static string Against(LoopPostedTime[] posted, float seconds, LoopRunWords say)
        {
            int beaten = LoopPostedTime.Beaten(posted, seconds);
            if (beaten == 0) return string.Format(say.NoneBeaten, posted[0].Name);
            return string.Format(beaten == posted.Length ? say.AllBeaten : say.SomeBeaten, posted[beaten - 1].Name);
        }

        // The quickest one still to be had: posted slowest first.
        private static int NextToBeat(LoopPostedTime[] posted, float seconds)
        {
            for (int i = posted.Length - 1; i >= 0; i--) if (seconds < posted[i].Seconds) return i;
            return -1;
        }

        private static int Tenths(float seconds) => Mathf.RoundToInt(seconds * 10f);

        private static string Whole(float seconds)
        {
            int whole = Mathf.RoundToInt(seconds);
            return $"{whole / 60}:{whole % 60:00}";
        }

        private static string Clock(float seconds)
        {
            int tenths = Tenths(seconds);
            return $"{tenths / 600}:{tenths / 10 % 60:00}.{tenths % 10}";
        }
    }
}
