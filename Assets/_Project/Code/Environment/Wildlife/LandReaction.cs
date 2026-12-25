using System;
using static System.Math;

namespace HiddenHarbours.Environment
{
    public enum LandPhase { Calm, Alert, Walk, Flee, Hidden, Return }

    public struct LandMind
    {
        public LandPhase Phase;
        public double Seconds, Calm, Settle;
        public bool Arrived;
    }

    public struct LandVisitor
    {
        public double Distance, ClosingSpeed;
        public bool OnPath, Vehicle, Home;
    }

    [Serializable]
    public struct LandReaction
    {
        public double look, leave, upwind, downwind, fullScentWind, stillSpeed, startleSpeed, sprintSpeed;
        public double alertSeconds, settleSeconds, walkSeconds, fleeSeconds, hideSeconds, returnSeconds;

        public double WindScale(LandPoint from, LandPoint wind)
        {
            double s = wind.Distance(default), d = from.Distance(default);
            if (s <= 1e-4 || d <= 1e-4) return 1;
            double a = (from.x * wind.x + from.y * wind.y) / (s * d) * Min(1, s / fullScentWind);
            return a >= 0 ? 1 + a * (upwind - 1) : 1 - a * (downwind - 1);
        }

        public LandMind React(LandMind s, LandVisitor who, double scale, double dt, bool leaveAfterPathAlert = true)
        {
            if (dt <= 0) return s;
            double d = who.Distance / (scale == 0 ? 1 : scale);
            bool near = d < look, close = d < leave, still = who.ClosingSpeed <= stillSpeed;
            bool arrived = s.Arrived;
            s.Arrived = false;
            s.Seconds += dt;
            s.Calm = near && !still ? 0 : s.Calm + dt;
            bool scared = near && (who.Vehicle || who.ClosingSpeed > (who.OnPath ? sprintSpeed : startleSpeed))
                          || close && !still && !who.OnPath;
            if (who.Home && s.Phase == LandPhase.Calm) return close ? To(LandPhase.Hidden) : s;
            switch (s.Phase)
            {
                case LandPhase.Calm:
                case LandPhase.Alert:
                    if (scared) return To(LandPhase.Flee);
                    if (close) return To(LandPhase.Walk);
                    if (s.Phase == LandPhase.Calm) return near && !still ? To(LandPhase.Alert) : s;
                    s.Settle = !near || still ? s.Settle + dt : 0;
                    if (s.Settle >= settleSeconds) return default;
                    if (!still && near && s.Seconds >= alertSeconds && (!who.OnPath || leaveAfterPathAlert))
                        return To(LandPhase.Walk);
                    break;
                case LandPhase.Walk:
                    if (scared && !arrived) return To(LandPhase.Flee);
                    if (arrived || s.Seconds >= walkSeconds) return To(LandPhase.Hidden);
                    break;
                case LandPhase.Flee:
                    if (arrived || s.Seconds >= fleeSeconds) return To(LandPhase.Hidden);
                    break;
                case LandPhase.Hidden:
                    if (s.Calm >= hideSeconds && !close) return To(LandPhase.Return);
                    if (close) s.Calm = Min(s.Calm, hideSeconds - settleSeconds);
                    break;
                case LandPhase.Return:
                    if (scared) return To(LandPhase.Flee);
                    if (close && !arrived) return To(LandPhase.Walk);
                    if (arrived || s.Seconds >= returnSeconds) return default;
                    break;
            }
            return s;
        }

        private static LandMind To(LandPhase phase) => new() { Phase = phase };
    }
}
