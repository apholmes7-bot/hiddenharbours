using System;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>Where a dancer is on the floor's circuit, as a pure function of the clock</b> (rule 5): the couple's lap is
    /// the time since the band struck up over the lap's length, the place on the oval is that share of the way round
    /// (measured with <see cref="TavernDanceCircuit.TurnPace"/> hurrying the turns), and each partner stands half the
    /// hold either side of the couple's middle, square to the way they face. Allocation-free; no state.
    /// </summary>
    public static class DanceCircuitMath
    {
        /// <summary>Slices the oval is measured in, to find how far round a share of the lap is. Resolution of the
        /// method, not a tunable.</summary>
        public const int Slices = 96;

        const float Tau = Mathf.PI * 2f;

        /// <summary>The couple's middle on the oval at angle <paramref name="angle"/> (0 the east end, counter-clockwise),
        /// in ground metres from its centre.</summary>
        public static Vector2 GroundAt(in TavernDanceCircuit c, float angle) =>
            new Vector2(c.RadiiMetres.x * Mathf.Cos(angle), c.RadiiMetres.y * Mathf.Sin(angle));

        /// <summary>The way round at <paramref name="angle"/> (not unit), ground metres per radian.</summary>
        public static Vector2 TangentAt(in TavernDanceCircuit c, float angle) =>
            new Vector2(-c.RadiiMetres.x * Mathf.Sin(angle), c.RadiiMetres.y * Mathf.Cos(angle));

        /// <summary>The time a slice of the oval takes, per radian: its length, shortened by the turn pace where the
        /// couple travels across the picture.</summary>
        static float CostAt(in TavernDanceCircuit c, float angle)
        {
            Vector2 t = TangentAt(c, angle);
            float length = t.magnitude;
            if (!(length > 0f)) return 0f;
            float across = t.x / length;
            float pace = 1f + (Mathf.Max(1f, c.TurnPace) - 1f) * across * across;
            return length / pace;
        }

        /// <summary>The angle on the oval at <paramref name="lap01"/> of a lap (wrapped): 0 the east end, a half the
        /// west end (the oval is symmetric, so halves meet there exactly).</summary>
        public static float AngleAt(in TavernDanceCircuit c, double lap01)
        {
            float s = (float)(lap01 - Math.Floor(lap01));
            const float d = Tau / Slices;
            float total = 0f;
            for (int i = 0; i < Slices; i++) total += CostAt(c, (i + 0.5f) * d) * d;
            if (!(total > 0f)) return s * Tau;
            float want = s * total, run = 0f;
            for (int i = 0; i < Slices; i++)
            {
                float slice = CostAt(c, (i + 0.5f) * d) * d;
                if (run + slice >= want) return (i + (slice > 0f ? (want - run) / slice : 0f)) * d;
                run += slice;
            }
            return Tau;
        }

        /// <summary>
        /// One partner at <paramref name="lap01"/> of a lap: her place in metres from the band's anchor station (world,
        /// y at <paramref name="depthScale"/>) and the way she faces (degrees, 0 = North, clockwise; the couple faces
        /// the way it travels). The lead is half the hold to the couple's left (the inside of the oval), the follow
        /// half the hold to its right.
        /// </summary>
        public static void PartnerAt(in TavernDanceCircuit c, double lap01, DanceRole role, float depthScale,
                                     out Vector2 offsetFromStation, out float headingDegrees)
        {
            float angle = AngleAt(c, lap01);
            Vector2 t = TangentAt(c, angle);
            Vector2 f = t.sqrMagnitude > 0f ? t.normalized : Vector2.up;
            headingDegrees = Mathf.Repeat(Mathf.Atan2(f.x, f.y) * Mathf.Rad2Deg, 360f);
            var left = new Vector2(-f.y, f.x);
            float side = role == DanceRole.Lead ? 0.5f : -0.5f;
            Vector2 ground = GroundAt(c, angle) + left * (c.HoldGapMetres * side);
            offsetFromStation = c.CentreFromStation + new Vector2(ground.x, ground.y * depthScale);
        }

        // Differentiate this displacement to get a cosine peaking halfway through
        // beat one. Its integral over the bar is zero, so the travel never drifts
        // out of time. Offsets apply to the drawing only, never the planned route.
        public static double PulseSeconds(in TavernDanceCircuit c, double phase, double loopSeconds) =>
            c.DownbeatDrive * loopSeconds / (2 * Tau) * Math.Sin(2 * Tau * phase - Tau / 6);

        public static double GesturePhase(in TavernDanceCircuit c, DanceRole role, double phase, int beats)
        {
            if (role == DanceRole.Follow && beats > 0) phase -= c.FollowBeats / beats;
            return phase - Math.Floor(phase);
        }

        public static float Rise(in TavernDanceCircuit c, double phase) =>
            c.RisePixels * .5f * (1f - Mathf.Cos(2 * Tau * (float)phase));

        public static void Phrase(in TavernDanceCircuit c, double lap01, double lapSeconds,
            double loopSeconds, double phase, DanceRole role, out Vector2 step, out float heading)
        {
            PartnerAt(c, lap01, role, 1f, out Vector2 from, out _);
            double timed = lap01 + PulseSeconds(c, phase, loopSeconds) / lapSeconds;
            PartnerAt(c, timed, role, 1f, out Vector2 to, out heading);
            Vector2 inward = new Vector2(-Mathf.Cos(heading * Mathf.Deg2Rad), Mathf.Sin(heading * Mathf.Deg2Rad));
            // One slow sway over the pair of bars, shared so the handhold stays intact.
            step = to - from + inward * (c.SwayMetres * .5f * (1f - Mathf.Cos(Tau * (float)phase)));
        }

        /// <summary>Real seconds the band plays for on one evening (its hours on the hour clock).</summary>
        public static double EveningSeconds(TavernBandDef band, float secondsPerGameHour) =>
            band == null ? 0d
                : RoutineSchedule.ElapsedHours(band.PlaysUntilHour, band.PlaysFromHour) * (double)secondsPerGameHour;

        /// <summary>One lap's real seconds: the evening cut into the whole number of laps nearest
        /// <see cref="TavernDanceCircuit.LoopsPerLap"/> of the band's cycles, so the last lap ends where the first
        /// began. 0 when there is no evening or no circuit.</summary>
        public static double LapSeconds(in TavernDanceCircuit c, TavernBandDef band, float secondsPerGameHour)
        {
            double evening = EveningSeconds(band, secondsPerGameHour);
            double want = c.LoopsPerLap * (band != null ? band.LoopSeconds : 0d);
            if (!(evening > 0d) || !(want > 0d)) return 0d;
            return evening / Math.Max(1d, Math.Round(evening / want));
        }

        /// <summary>0 at <paramref name="seconds"/> &lt;= 0, rising smoothly to 1 at <paramref name="easeSeconds"/>.</summary>
        public static float Ease(double seconds, float easeSeconds)
        {
            if (!(easeSeconds > 0f)) return seconds > 0d ? 1f : 0f;
            float x = Mathf.Clamp01((float)(seconds / easeSeconds));
            return x * x * (3f - 2f * x);
        }
    }
}
