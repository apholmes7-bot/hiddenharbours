using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// Which picture of a rider a machine calls for (rig 13's ride clips, <c>characterIsoRig13.ride.js</c>). A clip there is
    /// an axis, not a film: its frame stands for a value the machine already has. Only the seat's breath, the turn to look
    /// back and getting on and off go by the clock.
    ///
    /// <para>A value may jump; the picture may not. Inside an axis it moves one frame at a time, no faster than
    /// <see cref="StepSeconds"/>, and it holds a frame until the value is clearly nearer the next, so bars held between
    /// two frames do not make the rider tremble.</para>
    /// </summary>
    public sealed class RiderPose
    {
        public enum Axis { Sit, Bend, Slide, Pace, Back, Air, On }

        static readonly string[] Suffix = { "_sit", "_bend", "_slide", "_pace", "_back", "_air", "_on" };

        // The frames of the clips, as their rig file orders them.
        public const int SitFrames = 6, BendFrames = 9, SlideFrames = 10, PaceFrames = 4, BackFrames = 3, AirFrames = 14;
        static readonly int[] Lengths = { SitFrames, BendFrames, SlideFrames, PaceFrames, BackFrames, AirFrames };
        const int BendMiddle = 4, BendSlides = 2, SlideHalf = 5, SlideSteps = 5;
        const int AirClimb = 3, AirLip = 4, AirFalling = 6, AirTouch = 7;
        // From where in the air part he comes down, and where on the way down he would be sent up again.
        static readonly int[] DownFrom = { 12, 8, 7, 6, 5, 6, 7 }, UpFrom = { 2, 1, 0, 0, 0, 0, 0 };
        const float SitSeconds = 0.19f, OnSeconds = 0.04f, StepSeconds = 0.04f, BackSeconds = 0.09f, HoldShare = 0.62f;

        // Where one axis takes over from another.
        const float SlidesFrom = 0.12f, BendsFrom = 0.125f, PacesFrom = 0.4f, BacksFrom = 0.25f, ClimbsFrom = 0.06f, RisesFrom = 0.2f, MovesFrom = 0.6f;
        const float HurryOn = 3f, OffPace = 1.7f, PaceSmoothing = 8f, RiseSmoothing = 25f;

        /// <summary>Whether <paramref name="stateKey"/> is a rider's: both his palms are on her grips.</summary>
        public static bool IsRide(string stateKey) =>
            stateKey != null && stateKey.StartsWith("ride_", System.StringComparison.Ordinal);

        string _machine;
        readonly string[] _keys = new string[Suffix.Length];

        public Axis Now { get; private set; }
        public int Frame { get; private set; }
        public bool GettingOn => Now == Axis.On;
        /// <summary>The skin's key for the clip drawn.</summary>
        public string Key => _keys[(int)Now];

        float _clock, _stepClock, _lastSpeed, _lastHeight, _pace, _rise;
        int _onFrames;
        bool _flew, _hasLast;

        /// <summary>Whether a skin has every clip of a machine's rider at the length this reads them, and how long getting on is.
        /// One missing, and he keeps the old pose rather than a broken one.</summary>
        public static bool CarriedBy(CharacterSkinDef skin, string rideClips, out int onFrames)
        {
            onFrames = 0;
            if (skin == null || string.IsNullOrEmpty(rideClips)) return false;
            for (int i = 0; i < Suffix.Length; i++)
            {
                if (!skin.TryGetClip(rideClips + Suffix[i], out CharacterSkinDef.SkinClip clip) || !clip.KeysWellFormed(skin.BoneCount)) return false;
                if (i == (int)Axis.On) onFrames = clip.FrameCount;
                else if (clip.FrameCount != Lengths[i]) return false;
            }
            return onFrames > 0;
        }

        /// <summary>Sat on <paramref name="rideClips"/>'s machine; from the ground beside her when
        /// <paramref name="onFrames"/> says how long getting on is, else at once.</summary>
        public void Mount(string rideClips, int onFrames)
        {
            if (_machine != rideClips)
            {
                _machine = rideClips;
                for (int i = 0; i < Suffix.Length; i++) _keys[i] = rideClips + Suffix[i];
            }
            _hasLast = _flew = false;
            _pace = _rise = 0f;
            _onFrames = onFrames;
            Go(onFrames > 0 ? Axis.On : Axis.Sit, 0);
        }

        /// <summary>One frame on. <paramref name="hardest"/>: x the most she speeds up, y the most she brakes, m/s2.</summary>
        public void Step(in RideNow m, Vector2 hardest, float dt)
        {
            if (dt <= 0f) return;
            _clock += dt;
            _stepClock += dt;
            float speedUp = _hasLast ? (m.Speed - _lastSpeed) / dt : 0f, rise = _hasLast ? (m.Height - _lastHeight) / dt : 0f;
            _lastSpeed = m.Speed;
            _lastHeight = m.Height;
            _hasLast = true;
            float pace = Mathf.Clamp(speedUp / Mathf.Max(0.1f, speedUp >= 0f ? hardest.x : hardest.y), -1f, 1f);
            _pace = Mathf.Lerp(_pace, pace, 1f - Mathf.Exp(-PaceSmoothing * dt));
            _rise = Mathf.Lerp(_rise, rise, 1f - Mathf.Exp(-RiseSmoothing * dt));   // she moves in physics steps, he is drawn in frames

            if (Now == Axis.On)
            {
                // Riding off before he has settled: he settles faster, he does not jump to the seat.
                if (Mathf.Abs(m.Speed) > MovesFrom) _clock += dt * (HurryOn - 1f);
                int f = (int)(_clock / OnSeconds);
                if (f < _onFrames) { Frame = f; return; }
                Go(Axis.Sit, 0);
            }
            if (StepAir(m)) return;

            if (Mathf.Abs(m.Slide) > (Now == Axis.Slide ? SlidesFrom * 0.5f : SlidesFrom))
            {
                float steps = Mathf.Abs(m.Slide) * SlideSteps - 1f;      // 0 the first fifth, 4 the last
                bool right = m.Slide > 0f;
                int side = right ? SlideHalf : SlideHalf - 1, way = right ? 1 : -1;
                // Out of a hard bend he comes in a little first.
                if (Now == Axis.Bend && Mathf.Abs(Frame - BendMiddle) > BendSlides) { Move(BendMiddle, 0, BendFrames - 1); return; }
                if (Now != Axis.Slide || (Frame >= SlideHalf) != right) Go(Axis.Slide, side);
                Move(side + way * Mathf.Clamp(steps, 0f, SlideSteps - 1), right ? SlideHalf : 0, right ? SlideFrames - 1 : SlideHalf - 1);
                return;
            }
            // Up out of the slide the way he went down into it.
            if (Now == Axis.Slide && Frame != SlideHalf && Frame != SlideHalf - 1)
            {
                if (Due()) Frame += Frame > SlideHalf ? -1 : 1;
                return;
            }
            // The bars come first: his hands are on them.
            if (Mathf.Abs(m.Bars) > (Now == Axis.Bend ? BendsFrom * 0.7f : BendsFrom) || (Now == Axis.Bend && Frame != BendMiddle))
            {
                if (Now != Axis.Bend) Go(Axis.Bend, BendMiddle);
                Move(BendMiddle + m.Bars * BendMiddle, 0, BendFrames - 1);
                return;
            }
            if (m.Speed < -BacksFrom)
            {
                if (Now != Axis.Back) Go(Axis.Back, 0);
                Frame = Mathf.Min(BackFrames - 1, (int)(_clock / BackSeconds));
                return;
            }
            if (Mathf.Abs(_pace) > (Now == Axis.Pace ? PacesFrom * 0.6f : PacesFrom))
            {
                // -1, -1/2, 1/2, 1
                int half = _pace > 0f ? 2 : 1, full = _pace > 0f ? 3 : 0;
                bool hard = Mathf.Abs(_pace) > (Now == Axis.Pace && Frame == full ? 0.65f : 0.8f);
                if (Now != Axis.Pace || (Frame >= 2) != (_pace > 0f)) Go(Axis.Pace, half);
                else if (Due()) Frame = hard ? full : half;
                return;
            }
            if (Now != Axis.Sit)
            {
                if (Now == Axis.Pace && !Due()) return;
                Go(Axis.Sit, 0);
            }
            Frame = (int)(_clock / SitSeconds) % SitFrames;
        }

        /// <summary>Getting off is getting on, read backwards. False once he stands beside her.</summary>
        public bool StepOff(int onFrames, float dt)
        {
            if (Now != Axis.On || _onFrames >= 0) { Go(Axis.On, onFrames - 1); _onFrames = -1; }
            _clock += dt * OffPace;
            Frame = Mathf.Max(0, onFrames - 1 - (int)(_clock / OnSeconds));
            return _clock / OnSeconds < onFrames;
        }

        // Up the ramp, stood at the lip, down with the ground, taken in the knees, up again.
        bool StepAir(in RideNow m)
        {
            bool climbing = !m.InAir && m.Mound > ClimbsFrom && _rise > RisesFrom && m.Speed > MovesFrom;
            if (Now != Axis.Air)
            {
                if (!climbing && !m.InAir) return false;
                Go(Axis.Air, 0);
                _flew = m.InAir;
                return true;
            }
            _flew |= m.InAir;
            if (!Due()) return true;
            if (m.InAir)
            {
                if (Frame >= AirTouch) Frame = UpFrom[Frame - AirTouch];
                else if (Frame < (_rise > 0f ? AirLip : AirFalling)) Frame++;
                return true;
            }
            if (_flew)
            {
                Frame = Frame < AirTouch ? DownFrom[Frame] : Frame + 1;
                if (Frame < AirFrames) return true;
                Go(Axis.Sit, 0);
                return false;
            }
            if (climbing) { if (Frame < AirClimb) Frame++; return true; }
            if (--Frame >= 0) return true;
            Go(Axis.Sit, 0);
            return false;
        }

        void Move(float want, int least, int most)
        {
            if (Mathf.Abs(want - Frame) < HoldShare || !Due()) return;
            Frame = Mathf.Clamp(Frame + (want > Frame ? 1 : -1), least, most);
        }

        bool Due()
        {
            if (_stepClock < StepSeconds) return false;
            _stepClock = Mathf.Min(_stepClock - StepSeconds, StepSeconds);
            return true;
        }

        void Go(Axis axis, int frame) { Now = axis; Frame = frame; _clock = _stepClock = 0f; }
    }
}
