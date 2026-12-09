using HiddenHarbours.Core;

namespace HiddenHarbours.UI
{
    /// <summary>
    /// The helm band's dial instruments, PURE: which baked frame a reading shows. The frame counts and
    /// full scales are the band layout's data (<see cref="HelmBandDialSpec"/>), so the art's frame sheet
    /// can change without code. Angle dials step evenly round the circle with frame 0 at the dial's top
    /// (dead ahead for the wind, north for the compass) and run clockwise; speed dials step evenly from
    /// zero to the full scale and hold the last frame above it. Rounding is to the nearest frame. No
    /// allocation, no state.
    /// </summary>
    public static class HelmBandDials
    {
        /// <summary>No frame: the instrument has no reading, or the spec cannot index one.</summary>
        public const int Unread = -1;

        /// <summary>The frame an angle dial of <paramref name="frames"/> frames shows for
        /// <paramref name="degrees"/> (any range; signed angles off the bow wrap, so −5 is just left of
        /// the top). <see cref="Unread"/> for a non-finite angle or fewer than one frame.</summary>
        public static int AngleFrame(float degrees, int frames)
        {
            if (frames < 1 || float.IsNaN(degrees) || float.IsInfinity(degrees)) return Unread;
            double step = 360.0 / frames;
            double norm = degrees % 360.0;
            if (norm < 0.0) norm += 360.0;
            int frame = (int)System.Math.Floor(norm / step + 0.5);
            return frame % frames;   // the last half step before 360 rounds to the top again
        }

        /// <summary>The frame a speed dial of <paramref name="frames"/> frames over 0..<paramref name="fullScale"/>
        /// shows for <paramref name="value"/>, clamped to the dial. <see cref="Unread"/> for a non-finite
        /// value, a full scale that is not positive, or fewer than two frames.</summary>
        public static int ScaleFrame(float value, float fullScale, int frames)
        {
            if (frames < 2 || !(fullScale > 0f) || float.IsInfinity(fullScale)
                || float.IsNaN(value) || float.IsInfinity(value)) return Unread;
            double t = value / (double)fullScale;
            if (t < 0.0) t = 0.0;
            else if (t > 1.0) t = 1.0;
            return (int)System.Math.Floor(t * (frames - 1) + 0.5);
        }

        /// <summary>The wind dial's frame for a reading: the APPARENT angle off the bow, which every
        /// grade of instrument reports.</summary>
        public static int WindDialFrame(in HelmWindReading reading, in HelmBandDialSpec spec)
            => AngleFrame(reading.ApparentAngleDeg, spec.WindDialFrames);

        /// <summary>The wind-speed dial's frame for a reading: the apparent speed, knots.</summary>
        public static int WindSpeedFrame(in HelmWindReading reading, in HelmBandDialSpec spec)
            => ScaleFrame(reading.ApparentKn, spec.WindSpeedFullScaleKn, spec.WindSpeedFrames);

        /// <summary>The speed log's frame for a speed over the ground in m/s (the motion reading's unit),
        /// shown in knots.</summary>
        public static int SpeedLogFrame(float speedOverGroundMps, in HelmBandDialSpec spec)
            => ScaleFrame(SailDrive.ToKnots(speedOverGroundMps), spec.SpeedLogFullScaleKn, spec.SpeedLogFrames);

        /// <summary>The compass dial's frame for a heading (0 = north, clockwise).</summary>
        public static int CompassFrame(float headingDeg, in HelmBandDialSpec spec)
            => AngleFrame(headingDeg, spec.CompassFrames);
    }
}
