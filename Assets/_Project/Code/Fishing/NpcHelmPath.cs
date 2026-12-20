using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Fishing
{
    /// <summary>One piece of a steered track: a straight run or an arc of her turning circle.</summary>
    public readonly struct NpcHelmPiece
    {
        /// <summary>Where the piece starts, world metres.</summary>
        public readonly Vector2 Start;
        /// <summary>Her compass heading where the piece starts (0 = North, clockwise).</summary>
        public readonly float StartHeadingDegrees;
        /// <summary>Metres along the piece.</summary>
        public readonly float Length;
        /// <summary>Degrees of heading per metre run: positive turns to starboard, 0 is a straight run.</summary>
        public readonly float DegreesPerMeter;

        public NpcHelmPiece(Vector2 start, float startHeadingDegrees, float length, float degreesPerMeter)
        {
            Start = start;
            StartHeadingDegrees = startHeadingDegrees;
            Length = length;
            DegreesPerMeter = degreesPerMeter;
        }

        /// <summary>Her heading <paramref name="s"/> metres along the piece.</summary>
        public float HeadingAt(float s) => StartHeadingDegrees + DegreesPerMeter * s;

        /// <summary>Where she is <paramref name="s"/> metres along the piece.</summary>
        public Vector2 PositionAt(float s)
        {
            if (Mathf.Abs(DegreesPerMeter) < 1e-6f) return Start + NpcPotDay.Along(StartHeadingDegrees) * s;
            float k = DegreesPerMeter * Mathf.Deg2Rad;          // radians per metre
            float h0 = StartHeadingDegrees * Mathf.Deg2Rad;
            float h = h0 + k * s;
            return Start + new Vector2(Mathf.Cos(h0) - Mathf.Cos(h), Mathf.Sin(h) - Mathf.Sin(h0)) / k;
        }

        /// <summary>The rest of this piece from <paramref name="s"/> metres on, as a piece of its own.</summary>
        public NpcHelmPiece From(float s, float length) => new NpcHelmPiece(PositionAt(s), HeadingAt(s), length, DegreesPerMeter);
    }

    /// <summary>
    /// <b>How a skipper steers her boat between two poses</b>: the shortest track a hull with a fixed turning
    /// circle can run from one position and heading to another (a turn, a straight, a turn; the classic
    /// shortest path for a craft that cannot pivot), and the speed she carries along it (gathering way from
    /// rest, holding her speed, shedding it to a stop). Her heading only changes while she moves, and its rate
    /// is her speed over her turning radius, as a real hull's is. Pure and allocation-free past the list it
    /// fills: the day is still a lookup on <c>(def, worldSeed, dayIndex)</c> (rule 5).
    /// </summary>
    public static class NpcHelmPath
    {
        private const float Tiny = 1e-4f;

        /// <summary>Unit vector to starboard of a compass heading.</summary>
        private static Vector2 Starboard(float headingDegrees) => NpcPotDay.Starboard(headingDegrees);

        /// <summary>
        /// Appends to <paramref name="into"/> the shortest turn-straight-turn track from (<paramref name="from"/>,
        /// <paramref name="fromHeading"/>) to (<paramref name="to"/>, <paramref name="toHeading"/>) on circles of
        /// <paramref name="radius"/>. Pieces of no length are left out. Returns the track's length.
        /// </summary>
        public static float Plan(Vector2 from, float fromHeading, Vector2 to, float toHeading, float radius,
                                 List<NpcHelmPiece> into)
        {
            float r = Mathf.Max(radius, 0.01f);
            float best = float.MaxValue;
            int bestA = 1, bestB = 1;
            float bestStraightHeading = 0f, bestTurnA = 0f, bestTurnB = 0f, bestStraight = 0f;
            for (int i = 0; i < 4; i++)
            {
                int a = (i & 1) == 0 ? 1 : -1;   // +1 = to starboard
                int b = (i & 2) == 0 ? 1 : -1;
                if (!Candidate(from, fromHeading, to, toHeading, r, a, b, out float hs, out float turnA,
                               out float straight, out float turnB))
                    continue;
                float length = r * Mathf.Deg2Rad * (turnA + turnB) + straight;
                if (length < best - Tiny)
                {
                    best = length; bestA = a; bestB = b; bestStraightHeading = hs;
                    bestTurnA = turnA; bestTurnB = turnB; bestStraight = straight;
                }
            }
            if (best == float.MaxValue)
            {
                // Cannot happen for two same-hand turns, which always connect; kept as a straight run for safety.
                float d = (to - from).magnitude;
                if (d > Tiny) into.Add(new NpcHelmPiece(from, NpcPotDay.Bearing(from, to, fromHeading), d, 0f));
                return d;
            }

            float degPerMeterA = bestA * Mathf.Rad2Deg / r, degPerMeterB = bestB * Mathf.Rad2Deg / r;
            Vector2 p = from;
            float lengthA = r * Mathf.Deg2Rad * bestTurnA;
            if (lengthA > Tiny)
            {
                var arc = new NpcHelmPiece(p, fromHeading, lengthA, degPerMeterA);
                into.Add(arc);
                p = arc.PositionAt(lengthA);
            }
            if (bestStraight > Tiny)
            {
                var run = new NpcHelmPiece(p, bestStraightHeading, bestStraight, 0f);
                into.Add(run);
                p = run.PositionAt(bestStraight);
            }
            float lengthB = r * Mathf.Deg2Rad * bestTurnB;
            if (lengthB > Tiny) into.Add(new NpcHelmPiece(p, bestStraightHeading, lengthB, degPerMeterB));
            return best;
        }

        /// <summary>One turn-straight-turn candidate: first turn to <paramref name="a"/> (+1 starboard), last to
        /// <paramref name="b"/>. Turns come back in degrees (0 to 360), the straight in metres.</summary>
        private static bool Candidate(Vector2 from, float h0, Vector2 to, float h1, float r, int a, int b,
                                      out float straightHeading, out float turnA, out float straight, out float turnB)
        {
            straightHeading = turnA = straight = turnB = 0f;
            Vector2 c0 = from + Starboard(h0) * (a * r);
            Vector2 c1 = to + Starboard(h1) * (b * r);
            Vector2 v = c1 - c0;
            float d = v.magnitude;
            float beta = NpcPotDay.Bearing(c0, c1, h0);
            if (a == b)
            {
                straightHeading = beta;
                straight = d;
            }
            else
            {
                if (d < 2f * r - Tiny) return false;
                float ratio = Mathf.Clamp(2f * a * r / Mathf.Max(d, Tiny), -1f, 1f);
                straightHeading = beta + Mathf.Asin(ratio) * Mathf.Rad2Deg;
                straight = Mathf.Sqrt(Mathf.Max(0f, d * d - 4f * r * r));
            }
            turnA = Sweep(a * (straightHeading - h0));
            turnB = Sweep(b * (h1 - straightHeading));
            return true;
        }

        private static float Sweep(float degrees)
        {
            float s = Mathf.Repeat(degrees, 360f);
            return s > 360f - 1e-3f ? 0f : s;
        }

        /// <summary>
        /// Her speed <paramref name="s"/> metres along a track of <paramref name="total"/> metres: from
        /// <paramref name="startSpeed"/> she gathers way at <paramref name="gatherPerMeter"/> (speed squared per
        /// metre) up to <paramref name="cruise"/>, and sheds it at <paramref name="shedPerMeter"/> to arrive at
        /// <paramref name="endSpeed"/>. Constant acceleration in each part.
        /// </summary>
        public static float SpeedAt(float s, float total, float startSpeed, float cruise, float endSpeed,
                                    float gatherPerMeter, float shedPerMeter)
        {
            float up = Mathf.Sqrt(Mathf.Max(0f, startSpeed * startSpeed + gatherPerMeter * s));
            float down = Mathf.Sqrt(Mathf.Max(0f, endSpeed * endSpeed + shedPerMeter * (total - s)));
            return Mathf.Min(cruise, Mathf.Min(up, down));
        }

        /// <summary>
        /// The metres along the track where her speed profile changes: where she stops gathering way and where
        /// she starts to shed it (equal when she never reaches <paramref name="cruise"/>).
        /// </summary>
        public static void Breaks(float total, float startSpeed, float cruise, float endSpeed,
                                  float gatherPerMeter, float shedPerMeter, out float gatheredAt, out float sheddingFrom)
        {
            float v0 = Mathf.Min(startSpeed, cruise), v1 = Mathf.Min(endSpeed, cruise);
            gatheredAt = gatherPerMeter > 0f ? Mathf.Max(0f, (cruise * cruise - v0 * v0) / gatherPerMeter) : 0f;
            float shed = shedPerMeter > 0f ? Mathf.Max(0f, (cruise * cruise - v1 * v1) / shedPerMeter) : 0f;
            sheddingFrom = total - shed;
            if (gatheredAt <= sheddingFrom) return;
            // She never reaches cruise: the two parabolas meet.
            float meet = gatherPerMeter + shedPerMeter > 0f
                ? (v1 * v1 - v0 * v0 + shedPerMeter * total) / (gatherPerMeter + shedPerMeter)
                : total * 0.5f;
            gatheredAt = sheddingFrom = Mathf.Clamp(meet, 0f, total);
        }
    }
}
