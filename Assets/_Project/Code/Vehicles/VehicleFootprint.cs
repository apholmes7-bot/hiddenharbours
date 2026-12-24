using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>
    /// <b>The ground a machine covers</b>: her published solid box (<c>VehicleMeshDef.ColliderMinMeters</c>
    /// and <c>ColliderMaxMeters</c>), turned to her heading and laid flat on the ground the way she is DRAWN.
    ///
    /// <para><b>Laid flat, not stood up.</b> The box has a height and nothing here reads it: a wall is met by
    /// what stands on the ground. And the outline is foreshortened up the screen
    /// (<see cref="IsoGround.GroundDepthScale"/>), because every building footprint and fence run in the
    /// world is drawn foreshortened too. A quad 2.16 m long pointing north covers 1.39 m of the map; without
    /// the squash she would stop a wheel's width short of a wall she faces north, and be too wide for a gate
    /// she can be seen to fit.</para>
    ///
    /// <para><b>Corners cut off</b> (<c>VehicleDef.SolidCornerMeters</c>), so the tip of an empty box corner
    /// does not catch on a fence post the wheel would have missed.</para>
    ///
    /// <para>Pure and allocation-free: the outline goes into the caller's array.</para>
    /// </summary>
    public static class VehicleFootprint
    {
        /// <summary>A box with its four corners cut has eight.</summary>
        public const int CornerCount = 8;

        private const float Nothing = 1e-12f;

        /// <summary>
        /// Write the outline, relative to her root, in world axes, counter-clockwise.
        /// </summary>
        /// <param name="nose">Her heading, unit length (<c>transform.up</c>).</param>
        /// <param name="cornerCut">How far along each side a corner is cut, metres. Held to a little under half
        /// the shorter side, so a large number gives a long point and never a crossed outline.</param>
        public static void Write(Vector3 boxMin, Vector3 boxMax, float cornerCut, Vector2 nose, Vector2[] outline)
        {
            float cut = Mathf.Clamp(cornerCut, 0f, 0.49f * Mathf.Min(boxMax.x - boxMin.x, boxMax.y - boxMin.y));
            outline[0] = OnTheGround(boxMax.x, boxMin.y + cut, nose);
            outline[1] = OnTheGround(boxMax.x, boxMax.y - cut, nose);
            outline[2] = OnTheGround(boxMax.x - cut, boxMax.y, nose);
            outline[3] = OnTheGround(boxMin.x + cut, boxMax.y, nose);
            outline[4] = OnTheGround(boxMin.x, boxMax.y - cut, nose);
            outline[5] = OnTheGround(boxMin.x, boxMin.y + cut, nose);
            outline[6] = OnTheGround(boxMin.x + cut, boxMin.y, nose);
            outline[7] = OnTheGround(boxMax.x - cut, boxMin.y, nose);
        }

        /// <summary>A rig point (x to the curb side, y to the nose) where it is drawn on the map.</summary>
        private static Vector2 OnTheGround(float x, float y, Vector2 nose) => new Vector2(
            nose.y * x + nose.x * y,
            (nose.y * y - nose.x * x) * IsoGround.GroundDepthScale);

        /// <summary>
        /// How far the outline, standing at <paramref name="at"/>, is from one convex solid: metres apart, or
        /// NEGATIVE by how deep it stands in it. <paramref name="away"/> is the unit direction that takes the
        /// outline out of (or further from) the solid by the shortest way.
        /// </summary>
        /// <param name="points">Holds the solid's vertices from <paramref name="first"/>: one for a disc, two
        /// for a capsule or an edge, three or more for a convex polygon wound either way.</param>
        /// <param name="radius">The solid's own rounding, metres.</param>
        public static float Separation(Vector2[] outline, Vector2 at, List<Vector2> points, int first, int count,
                                       float radius, out Vector2 away)
        {
            float widest = float.NegativeInfinity;
            away = Vector2.up;

            for (int i = 0; i < outline.Length; i++)
            {
                Vector2 a = outline[i] + at;
                if (!Outward(a, outline[(i + 1) % outline.Length] + at, 1f, out Vector2 n)) continue;
                float gap = float.PositiveInfinity;
                for (int j = 0; j < count; j++) gap = Mathf.Min(gap, Vector2.Dot(n, points[first + j] - a));
                if (gap > widest) { widest = gap; away = -n; }
            }

            // A disc has no side of its own; an edge has the same side twice, once each way round.
            int sides = count >= 2 ? count : 0;
            float winding = count >= 3 ? Winding(points, first, count) : 1f;
            for (int j = 0; j < sides; j++)
            {
                Vector2 b = points[first + j];
                if (!Outward(b, points[first + (j + 1) % count], winding, out Vector2 n)) continue;
                float gap = float.PositiveInfinity;
                for (int i = 0; i < outline.Length; i++) gap = Mathf.Min(gap, Vector2.Dot(n, outline[i] + at - b));
                if (gap > widest) { widest = gap; away = n; }
            }

            if (widest <= 0f) return widest - radius;

            // Apart. The side-to-side gap is short of the truth where two corners face each other.
            float nearest = float.PositiveInfinity;
            Vector2 between = away;
            for (int i = 0; i < outline.Length; i++)
            {
                Vector2 a = outline[i] + at, a2 = outline[(i + 1) % outline.Length] + at;
                for (int j = 0; j < count; j++)
                {
                    Vector2 b = points[first + j];
                    Closer(OnSegment(a, a2, b) - b, ref nearest, ref between);
                    if (count >= 2) Closer(a - OnSegment(b, points[first + (j + 1) % count], a), ref nearest, ref between);
                }
            }

            float distance = Mathf.Sqrt(nearest);
            if (distance > 1e-6f) away = between / distance;
            return distance - radius;
        }

        private static void Closer(Vector2 between, ref float nearest, ref Vector2 best)
        {
            float d = between.sqrMagnitude;
            if (d >= nearest) return;
            nearest = d;
            best = between;
        }

        private static bool Outward(Vector2 from, Vector2 to, float winding, out Vector2 normal)
        {
            Vector2 side = to - from;
            normal = Vector2.zero;
            if (side.sqrMagnitude < Nothing) return false;
            normal = new Vector2(side.y, -side.x) * (winding / side.magnitude);
            return true;
        }

        private static float Winding(List<Vector2> points, int first, int count)
        {
            float twice = 0f;
            Vector2 origin = points[first];
            for (int j = 1; j + 1 < count; j++)
            {
                Vector2 a = points[first + j] - origin, b = points[first + j + 1] - origin;
                twice += a.x * b.y - a.y * b.x;
            }
            return twice < 0f ? -1f : 1f;
        }

        private static Vector2 OnSegment(Vector2 a, Vector2 b, Vector2 p)
        {
            Vector2 side = b - a;
            float length = side.sqrMagnitude;
            return length < Nothing ? a : a + side * Mathf.Clamp01(Vector2.Dot(p - a, side) / length);
        }
    }
}
