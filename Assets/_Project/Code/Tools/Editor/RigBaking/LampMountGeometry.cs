using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    /// <summary>
    /// The two questions a lamp fitting's mount asks of her hull mesh (rig metres, +z up): how far a post
    /// stands from the hull, and where the hull is straight below a point. Shared by the fitting bake, which
    /// measures how far each post must be carried down, and the fitting test, which proves it was.
    /// </summary>
    public static class LampMountGeometry
    {
        /// <summary>Samples along a post. Every fitting post is under 0.5 m, so this is under 2 cm apart.</summary>
        const int Samples = 24;

        /// <summary>The nearest any point of the segment comes to any triangle of the mesh.</summary>
        public static float SegmentToMesh(Vector3 a, Vector3 b, Vector3[] v, int[] t)
        {
            float best = float.MaxValue;
            for (int s = 0; s <= Samples; s++)
            {
                Vector3 p = Vector3.Lerp(a, b, s / (float)Samples);
                for (int i = 0; i < t.Length; i += 3)
                {
                    float d = PointToTriangle(p, v[t[i]], v[t[i + 1]], v[t[i + 2]]);
                    if (d < best) best = d;
                }
                if (best <= 0f) return 0f;
            }
            return best;
        }

        /// <summary>The point of the mesh nearest <paramref name="p"/>.</summary>
        public static Vector3 ClosestOnMesh(Vector3 p, Vector3[] v, int[] t)
        {
            float best = float.MaxValue;
            Vector3 at = p;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 q = ClosestOnTriangle(p, v[t[i]], v[t[i + 1]], v[t[i + 2]]);
                float d = (q - p).sqrMagnitude;
                if (d < best) { best = d; at = q; }
            }
            return at;
        }

        /// <summary>The highest surface of the mesh straight below <paramref name="p"/> (under its x,y and
        /// at or below its z). False when nothing of her is under it.</summary>
        public static bool HullBelow(Vector3 p, Vector3[] v, int[] t, out float z)
        {
            z = float.NegativeInfinity;
            bool hit = false;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                if (!Barycentric2D(new Vector2(p.x, p.y), a, b, c, out float u, out float w)) continue;
                float hz = a.z + u * (b.z - a.z) + w * (c.z - a.z);
                if (hz > p.z || hz <= z) continue;
                z = hz;
                hit = true;
            }
            return hit;
        }

        static bool Barycentric2D(Vector2 p, Vector3 a, Vector3 b, Vector3 c, out float u, out float w)
        {
            Vector2 e0 = new Vector2(b.x - a.x, b.y - a.y), e1 = new Vector2(c.x - a.x, c.y - a.y), ep = p - new Vector2(a.x, a.y);
            float den = e0.x * e1.y - e1.x * e0.y;
            u = w = 0f;
            if (Mathf.Abs(den) < 1e-9f) return false;   // a wall seen from above: no top to land on
            u = (ep.x * e1.y - e1.x * ep.y) / den;
            w = (e0.x * ep.y - ep.x * e0.y) / den;
            return u >= 0f && w >= 0f && u + w <= 1f;
        }

        public static float PointToTriangle(Vector3 p, Vector3 a, Vector3 b, Vector3 c) =>
            (p - ClosestOnTriangle(p, a, b, c)).magnitude;

        // Ericson, Real-Time Collision Detection 5.1.5.
        public static Vector3 ClosestOnTriangle(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 ab = b - a, ac = c - a, ap = p - a;
            float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap);
            if (d1 <= 0f && d2 <= 0f) return a;
            Vector3 bp = p - b;
            float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp);
            if (d3 >= 0f && d4 <= d3) return b;
            float vc = d1 * d4 - d3 * d2;
            if (vc <= 0f && d1 >= 0f && d3 <= 0f) return a + ab * (d1 / (d1 - d3));
            Vector3 cp = p - c;
            float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
            if (d6 >= 0f && d5 <= d6) return c;
            float vb = d5 * d2 - d1 * d6;
            if (vb <= 0f && d2 >= 0f && d6 <= 0f) return a + ac * (d2 / (d2 - d6));
            float va = d3 * d6 - d5 * d4;
            if (va <= 0f && (d4 - d3) >= 0f && (d5 - d6) >= 0f)
                return b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)));
            float denom = 1f / (va + vb + vc);
            return a + ab * (vb * denom) + ac * (vc * denom);
        }
    }
}
