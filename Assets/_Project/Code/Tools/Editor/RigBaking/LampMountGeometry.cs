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

        /// <summary>
        /// The first triangle a ray meets (Moller-Trumbore, both faces): its distance along the unit
        /// <paramref name="dir"/>, which triangle (index of its first corner in <paramref name="t"/>), and its
        /// geometric normal turned to face back along the ray. <paramref name="skip"/> (optional, per triangle)
        /// leaves triangles out. False when it meets nothing within <paramref name="maxDistance"/>.
        /// </summary>
        public static bool Raycast(Vector3 origin, Vector3 dir, Vector3[] v, int[] t, bool[] skip, float maxDistance,
                                   out float distance, out int tri, out Vector3 normal)
        {
            distance = maxDistance; tri = -1; normal = Vector3.zero;
            for (int i = 0; i < t.Length; i += 3)
            {
                if (skip != null && skip[i / 3]) continue;
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                Vector3 e1 = b - a, e2 = c - a;
                Vector3 pv = Vector3.Cross(dir, e2);
                float det = Vector3.Dot(e1, pv);
                if (Mathf.Abs(det) < 1e-12f) continue;
                float inv = 1f / det;
                Vector3 tv = origin - a;
                float u = Vector3.Dot(tv, pv) * inv;
                if (u < 0f || u > 1f) continue;
                Vector3 qv = Vector3.Cross(tv, e1);
                float w = Vector3.Dot(dir, qv) * inv;
                if (w < 0f || u + w > 1f) continue;
                float d = Vector3.Dot(e2, qv) * inv;
                if (d < 0f || d >= distance) continue;
                distance = d; tri = i;
            }
            if (tri < 0) return false;
            Vector3 n = Vector3.Cross(v[t[tri + 1]] - v[t[tri]], v[t[tri + 2]] - v[t[tri]]);
            if (n.sqrMagnitude < 1e-16f) return false;
            n.Normalize();
            normal = Vector3.Dot(n, dir) > 0f ? -n : n;
            return true;
        }

        /// <summary>The level id each triangle carries (UV1.x, the rig's geometry().ids: 0 hull, 5 rigging,
        /// the walkable levels between), or null when her mesh carries no level tags.</summary>
        public static int[] TriangleLevels(Mesh mesh)
        {
            if (mesh == null || !mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1)) return null;
            var uv1 = new System.Collections.Generic.List<Vector4>();
            mesh.GetUVs(1, uv1);
            int[] t = mesh.triangles;
            if (uv1.Count != mesh.vertexCount) return null;
            var lv = new int[t.Length / 3];
            for (int i = 0; i < lv.Length; i++) lv[i] = Mathf.RoundToInt(uv1[t[i * 3]].x);
            return lv;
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
