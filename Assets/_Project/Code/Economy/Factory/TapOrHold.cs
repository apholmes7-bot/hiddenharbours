using System;

namespace HiddenHarbours.Economy.Factory
{
    public enum PressRead { None, Tap, HoldBegan, HoldEnded }

    /// <summary>
    /// Tells a tap from a hold for one person's button. It is asked only while that person carries the
    /// clipboard; everywhere else the interact press acts the moment it goes down, as it always has.
    /// </summary>
    public sealed class TapOrHold
    {
        private readonly float _holdSeconds;
        private float _downFor;
        private bool _down, _holding, _spent;

        public bool IsHolding => _holding;

        public TapOrHold(float holdSeconds)
        {
            if (!(holdSeconds > 0f)) throw new ArgumentOutOfRangeException(nameof(holdSeconds));
            _holdSeconds = holdSeconds;
        }

        /// <summary>
        /// Start afresh. A button already down is ignored until it comes up, so the press that took the
        /// clipboard can never also turn the piece beside it.
        /// </summary>
        public void Reset(bool buttonIsDown)
        {
            _down = buttonIsDown; _spent = buttonIsDown; _holding = false; _downFor = 0f;
        }

        /// <summary>Walking while the button is down is a push at once; there is no need to wait it out.</summary>
        public PressRead Read(bool buttonIsDown, bool walking, float seconds)
        {
            if (!buttonIsDown)
            {
                bool wasDown = _down, wasHolding = _holding, wasSpent = _spent;
                Reset(false);
                if (!wasDown || wasSpent) return PressRead.None;
                return wasHolding ? PressRead.HoldEnded : PressRead.Tap;
            }
            if (!_down) { _down = true; _downFor = 0f; }
            else _downFor += seconds;
            if (_spent || _holding || (!walking && _downFor < _holdSeconds)) return PressRead.None;
            _holding = true;
            return PressRead.HoldBegan;
        }
    }
}
