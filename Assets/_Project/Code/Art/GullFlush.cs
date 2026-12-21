using System;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// How gulls get out of the way of boats (rule 6: every number here is the owner's, on
    /// <see cref="BirdHauntLibrary.Flush"/>). A gull resting on the water ahead of a hull under way gets up
    /// and flies clear well before she arrives - a few boat lengths for a fast boat, less for a dory at a
    /// crawl - and does not come back down in her path or under any hull. The rig's own
    /// <c>flee_radius_m</c> (<see cref="SeagullFlockRules.FleeRadiusMetres"/>) is the ring kept
    /// round every outline and round a person on foot.
    /// </summary>
    [Serializable]
    public sealed class GullFlushTuning
    {
        [Tooltip("Gulls get out of the way of boats (and of a person on foot). Off = the flock as it was before: " +
                 "no bird reacts to a hull.")]
        public bool Enabled = true;

        [Tooltip("Below this speed (m/s) a hull counts as lying still: only the ring round her outline is kept clear.")]
        [Min(0f)] public float MovingSpeedMetresPerSecond = 0.15f;

        [Tooltip("Boat lengths ahead of her bow a resting gull gets up, for a hull at a crawl.")]
        [Min(0f)] public float SlowLengthsAhead = 1.25f;

        [Tooltip("Boat lengths ahead of her bow a resting gull gets up, for a hull at FastSpeedMetresPerSecond or more.")]
        [Min(0f)] public float FastLengthsAhead = 3f;

        [Tooltip("The speed (m/s) at which FastLengthsAhead applies in full; slower hulls are eased toward SlowLengthsAhead.")]
        [Min(0.01f)] public float FastSpeedMetresPerSecond = 5f;

        [Tooltip("Seconds of her approach added on top of the lengths: the time a gull needs to see her coming and get up.")]
        [Min(0f)] public float ReactionSeconds = 2f;

        [Tooltip("Metres either side of her beam that count as her path.")]
        [Min(0f)] public float PathMarginMetres = 2f;

        [Tooltip("How far a gull looks ahead before she puts DOWN, as a multiple of the zone she would get up from: " +
                 "she does not land where she would have to leave again at once.")]
        [Min(1f)] public float SettleZoneScale = 1.5f;

        [Tooltip("How much a flushed gull's line leans forward along the boat's way (0 = straight out to the side).")]
        [Range(0f, 2f)] public float FleeForwardLean = 0.35f;

        [Tooltip("How far (m) a flushed gull's wheel is moved off the boat's path while she is about. Wider than " +
                 "the wheel she circles on, so she does not circle back over the hull.")]
        [Min(0f)] public float FleeDisplaceMetres = 24f;

        [Tooltip("Seconds a flushed gull keeps her wheel moved off the path after she was last put up.")]
        [Min(0f)] public float FleeHoldSeconds = 8f;

        [Tooltip("Seconds over which her wheel eases back over her place afterwards.")]
        [Min(0.01f)] public float FleeReturnSeconds = 6f;

        [Tooltip("Seconds over which a hull's speed is smoothed from her movement (she is watched, not asked).")]
        [Min(0.01f)] public float VelocitySmoothingSeconds = 0.25f;

        [Tooltip("Gulls also get up for a person on foot within the rig's flee radius.")]
        public bool FlushForPerson = true;

        /// <summary>The shipped defaults (a fresh instance: the caller may change it).</summary>
        public static GullFlushTuning Default => new GullFlushTuning();
    }

    /// <summary>One hull as the flush reads it, world metres: her outline this instant and her velocity.</summary>
    public struct GullHullThreat
    {
        public double CentreX, CentreY;
        /// <summary>Unit vector along her bow.</summary>
        public double BowX, BowY;
        public double HalfLength, HalfBeam;
        public double VelocityX, VelocityY;

        public double Speed => Math.Sqrt(VelocityX * VelocityX + VelocityY * VelocityY);
        public double Length => 2.0 * HalfLength;
    }

    /// <summary>
    /// The flush arithmetic: pure, no engine, no clock, no draws (rule 5). Given a hull and a point, is
    /// the point in her way, and which way does a gull there leave?
    /// </summary>
    public static class GullFlush
    {
        /// <summary>
        /// How far ahead of her bow a gull gets up, metres: boat lengths eased from the slow figure to
        /// the fast one with her speed, plus the reaction time at her speed.
        /// </summary>
        public static double LeadMetres(GullFlushTuning t, double speed, double length)
        {
            if (t == null) return 0.0;
            double k = t.FastSpeedMetresPerSecond > 0f ? GullSchedule.Clamp01(speed / t.FastSpeedMetresPerSecond) : 1.0;
            double lengths = t.SlowLengthsAhead + (t.FastLengthsAhead - t.SlowLengthsAhead) * k;
            return Math.Max(0.0, length) * lengths + Math.Max(0.0, speed) * t.ReactionSeconds;
        }

        /// <summary>The distance from a point to her outline, metres (0 inside it).</summary>
        public static double DistanceToOutline(in GullHullThreat h, double x, double y)
        {
            double lx = x - h.CentreX, ly = y - h.CentreY;
            double along = lx * h.BowX + ly * h.BowY;
            double across = lx * h.BowY - ly * h.BowX;
            double dx = Math.Max(0.0, Math.Abs(along) - h.HalfLength);
            double dy = Math.Max(0.0, Math.Abs(across) - h.HalfBeam);
            return Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>
        /// Is the point in this hull's way? Within <paramref name="ringMetres"/> of her outline (moving or
        /// still), or - while she is under way - in the strip her beam sweeps (plus the path margin) from
        /// her stern to the lead ahead of her bow. <paramref name="scale"/> grows the strip's margin and
        /// lead and the ring (1 = getting up; <see cref="GullFlushTuning.SettleZoneScale"/> = putting down).
        /// <paramref name="fleeHeading"/> is the way out, in the rig's <c>atan2(x, y)</c> convention:
        /// out to the side of her path she is already on (leaning a little along the boat's way), or
        /// straight away from a still hull. <paramref name="sideHint"/> (±1) breaks the tie for a point
        /// dead on her centreline.
        /// </summary>
        public static bool Threatens(in GullHullThreat h, double x, double y, GullFlushTuning t, double ringMetres,
                                     double scale, int sideHint, out double fleeHeading)
        {
            fleeHeading = 0.0;
            if (t == null) return false;
            double ring = Math.Max(0.0, ringMetres) * scale;
            double speed = h.Speed;
            bool moving = speed > t.MovingSpeedMetresPerSecond && speed > 1e-9;

            if (moving)
            {
                double vx = h.VelocityX / speed, vy = h.VelocityY / speed;
                double px = vy, py = -vx;   // to her right of the way she is going
                double lx = x - h.CentreX, ly = y - h.CentreY;
                double a = lx * vx + ly * vy;
                double l = lx * px + ly * py;
                double cos = Math.Abs(h.BowX * vx + h.BowY * vy);
                double sin = Math.Abs(h.BowX * vy - h.BowY * vx);
                double halfAlong = h.HalfLength * cos + h.HalfBeam * sin;
                double halfAcross = h.HalfLength * sin + h.HalfBeam * cos;
                double lead = LeadMetres(t, speed, h.Length) * scale;
                double margin = t.PathMarginMetres * scale + ring;
                bool inPath = Math.Abs(l) <= halfAcross + margin && a >= -halfAlong - ring && a <= halfAlong + lead;
                if (inPath)
                {
                    double side = Math.Abs(l) > 1e-6 ? Math.Sign(l) : (sideHint < 0 ? -1.0 : 1.0);
                    double fx = side * px + vx * t.FleeForwardLean;
                    double fy = side * py + vy * t.FleeForwardLean;
                    fleeHeading = Math.Atan2(fx, fy);
                    return true;
                }
            }

            if (DistanceToOutline(h, x, y) > ring) return false;
            fleeHeading = AwayFrom(h.CentreX, h.CentreY, x, y, h.BowY, -h.BowX, sideHint);
            return true;
        }

        /// <summary>Heading straight away from a point; with the two on top of each other, out along the
        /// given side vector (times the hint).</summary>
        public static double AwayFrom(double fromX, double fromY, double x, double y, double sideX, double sideY,
                                      int sideHint)
        {
            double dx = x - fromX, dy = y - fromY;
            if (dx * dx + dy * dy < 1e-12)
            {
                double s = sideHint < 0 ? -1.0 : 1.0;
                dx = sideX * s;
                dy = sideY * s;
                if (dx * dx + dy * dy < 1e-12) { dx = 0.0; dy = s; }
            }
            return Math.Atan2(dx, dy);
        }

        /// <summary>
        /// How much of a flushed gull's displacement is still applied: 1 until <paramref name="untilMilliseconds"/>,
        /// then eased to 0 over the return time (smoothstep, so her wheel slides back with no step).
        /// </summary>
        public static double FleeWeight(GullFlushTuning t, double nowMilliseconds, double untilMilliseconds)
        {
            if (t == null || untilMilliseconds <= 0.0) return 0.0;
            if (nowMilliseconds <= untilMilliseconds) return 1.0;
            double back = t.FleeReturnSeconds * 1000.0;
            if (back <= 0.0) return 0.0;
            double u = (nowMilliseconds - untilMilliseconds) / back;
            return u >= 1.0 ? 0.0 : 1.0 - SeagullStateMachine.SmoothStep01(u);
        }

        /// <summary>The smoothing weight for a new velocity reading over <paramref name="dtSeconds"/>.</summary>
        public static double SmoothingWeight(GullFlushTuning t, double dtSeconds)
        {
            if (t == null || dtSeconds <= 0.0) return 0.0;
            double tau = t.VelocitySmoothingSeconds;
            return tau <= 0.0 ? 1.0 : 1.0 - Math.Exp(-dtSeconds / tau);
        }
    }
}
