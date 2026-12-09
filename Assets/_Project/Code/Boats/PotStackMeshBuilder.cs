using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using HiddenHarbours.Core;

namespace HiddenHarbours.Boats
{
    /// <summary>What one merged stack mesh cost.</summary>
    public struct PotStackMeshStats
    {
        public int Pots;
        public int Columns;
        /// <summary>Triangles kept.</summary>
        public int Triangles;
        /// <summary>Triangles the same pots would cost drawn one by one, nothing culled.</summary>
        public int TrianglesUnculled;
        public int Vertices;
    }

    /// <summary>
    /// <b>A deck's pot stacks as ONE mesh</b>, so a loaded boat draws her whole load in one draw call: every pot
    /// copied into place from the baked pot mesh, every face a neighbour or the pot above hides dropped, the top
    /// pot of each stack wearing its warp and buoy, and a far block for a boat seen from afar.
    ///
    /// <para><b>What is culled.</b> A pot's underside (it stands on the deck or on a pot). The crown of a pot with
    /// another on it (inside the upper pot's floor). The end or flank of a pot that faces a neighbouring stack at
    /// least as tall at that tier (pressed against the neighbour). Nothing is culled on a guess: each rule tests
    /// the face's own normal and position against the contact planes the rig publishes.</para>
    ///
    /// <para>Vertices land in hull-local metres with the source meshes' attribute channels copied verbatim, so the
    /// result draws through the hull's facet pass with the pot's own ramp table.</para>
    /// </summary>
    public static class PotStackMeshBuilder
    {
        // A face is "facing" an axis when its normal is within about 45 degrees of it.
        private const float Facing = 0.7f;
        // A face whose normal rises more steeply than this is seen from above, even down a narrow gap.
        private const float SkyFacing = 0.5f;
        // How far in from the plan's edge a face may sit and still be pressed against a neighbour, metres:
        // the pot's end bows, nets and funnels lie within 0.10 of its end; its lowest two laths and its runners'
        // outer sides within 0.12 of its flank.
        private const float EndMargin = 0.10f, FlankMargin = 0.12f, FarMargin = 0.01f;
        // Two stacks are neighbours when the gap between their plans is under this (clearance both sides + slack).
        private const float NeighbourGap = 0.14f;

        /// <summary>The pots up close: each one a copy of the baked pot (dry or wet), rigged tops if asked.</summary>
        public static Mesh BuildNear(PotStackDef def, IReadOnlyList<PotColumn> columns, int[] tiers, bool wet, bool rigged,
                                     out PotStackMeshStats stats)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));
            HullPropMeshDef pot = wet && def.PotMeshWet != null ? def.PotMeshWet : def.PotMesh;
            if (pot == null || pot.Mesh == null) throw new InvalidOperationException($"{def.Id}: no pot mesh baked");
            return Build(def, columns, tiers, pot.Mesh, rigged && def.RiggingMesh != null ? def.RiggingMesh.Mesh : null,
                         far: false, out stats);
        }

        /// <summary>The far block: one box per tier from the baked far tier, the top tier lifted to the pot's height.</summary>
        public static Mesh BuildFar(PotStackDef def, IReadOnlyList<PotColumn> columns, int[] tiers, out PotStackMeshStats stats)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));
            if (def.FarTierMesh == null || def.FarTierMesh.Mesh == null) throw new InvalidOperationException($"{def.Id}: no far tier baked");
            return Build(def, columns, tiers, def.FarTierMesh.Mesh, null, far: true, out stats);
        }

        private sealed class Source
        {
            public Vector3[] V;
            public Vector3[] N;
            public int[] T;
            public readonly List<List<Vector4>> Uv = new List<List<Vector4>>();
            public readonly List<int> UvChannels = new List<int>();

            public Source(Mesh m)
            {
                V = m.vertices;
                N = m.normals;
                T = m.triangles;
                for (int ch = 0; ch < 8; ch++)
                {
                    if (!m.HasVertexAttribute((VertexAttribute)((int)VertexAttribute.TexCoord0 + ch))) continue;
                    var l = new List<Vector4>();
                    m.GetUVs(ch, l);
                    Uv.Add(l);
                    UvChannels.Add(ch);
                }
            }
        }

        private static Mesh Build(PotStackDef def, IReadOnlyList<PotColumn> columns, int[] tiers, Mesh potMesh, Mesh rigMesh,
                                  bool far, out PotStackMeshStats stats)
        {
            stats = default;
            int n = columns?.Count ?? 0;
            if (tiers == null || tiers.Length != n) throw new ArgumentException("one tier count per column", nameof(tiers));
            var src = new Source(potMesh);
            Source rig = rigMesh != null ? new Source(rigMesh) : null;
            if (rig != null && !SameChannels(src, rig)) rig = null;

            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();
            var uvs = new List<List<Vector4>>();
            foreach (int _ in src.UvChannels) uvs.Add(new List<Vector4>());

            float step = def.StepMeters;
            for (int c = 0; c < n; c++)
            {
                int t = Mathf.Max(0, tiers[c]);
                if (t == 0) continue;
                stats.Columns++;
                PotColumn col = columns[c];
                // Hull-frame neighbour heights: +x, -x, +y, -y.
                var nb = new int[4];
                for (int o = 0; o < n; o++)
                {
                    if (o == c || tiers[o] <= 0) continue;
                    int d = NeighbourDirection(col, columns[o]);
                    if (d >= 0) nb[d] = Mathf.Max(nb[d], tiers[o]);
                }
                Vector2 half = col.HalfExtentsMeters;
                // Which hull axis is the pot's length: its ends lie along it.
                float marginX = far ? FarMargin : (col.AlongHull ? FlankMargin : EndMargin);
                float marginY = far ? FarMargin : (col.AlongHull ? EndMargin : FlankMargin);
                Vector3 lengthAxis = col.AlongHull ? Vector3.up : Vector3.right;

                for (int k = 0; k < t; k++)
                {
                    stats.Pots++;
                    stats.TrianglesUnculled += src.T.Length / 3 + (k == t - 1 && rig != null ? rig.T.Length / 3 : 0);
                    bool top = k == t - 1;
                    int slew = def.SlewPattern != null && def.SlewPattern.Length > 0 ? def.SlewPattern[k % def.SlewPattern.Length] : 0;
                    Vector3 at = col.BaseLocalMeters + new Vector3(0f, 0f, k * step) + lengthAxis * (slew * def.SlewMeters);

                    for (int i = 0; i < src.T.Length; i += 3)
                    {
                        int i0 = src.T[i], i1 = src.T[i + 1], i2 = src.T[i + 2];
                        Vector3 nrm = Rotate(src.N[i0], col.AlongHull);
                        Vector3 q0 = Rotate(src.V[i0], col.AlongHull), q1 = Rotate(src.V[i1], col.AlongHull), q2 = Rotate(src.V[i2], col.AlongHull);
                        if (Culled(nrm, q0, q1, q2, k, top, step, far, half, marginX, marginY, nb)) continue;
                        Emit(src, i0, i1, i2, q0, q1, q2, nrm, at, top && far ? def.HeightMeters : -1f, step, verts, norms, tris, uvs);
                    }
                    if (top && rig != null)
                        for (int i = 0; i < rig.T.Length; i += 3)
                        {
                            int i0 = rig.T[i], i1 = rig.T[i + 1], i2 = rig.T[i + 2];
                            Vector3 nrm = Rotate(rig.N[i0], col.AlongHull);
                            if (nrm.z < -Facing) continue;
                            Emit(rig, i0, i1, i2, Rotate(rig.V[i0], col.AlongHull), Rotate(rig.V[i1], col.AlongHull),
                                 Rotate(rig.V[i2], col.AlongHull), nrm, at, -1f, step, verts, norms, tris, uvs);
                        }
                }
            }

            var mesh = new Mesh { name = far ? "PotStackFar" : "PotStackNear" };
            mesh.indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            for (int u = 0; u < uvs.Count; u++) mesh.SetUVs(src.UvChannels[u], uvs[u]);
            mesh.SetTriangles(tris, 0, calculateBounds: true);
            stats.Triangles = tris.Count / 3;
            stats.Vertices = verts.Count;
            return mesh;
        }

        private static bool SameChannels(Source a, Source b)
        {
            if (a.UvChannels.Count != b.UvChannels.Count) return false;
            for (int i = 0; i < a.UvChannels.Count; i++) if (a.UvChannels[i] != b.UvChannels[i]) return false;
            return true;
        }

        /// <summary>Pot frame (x along the pot, y across) to hull frame: a pot along the hull turns a quarter left.</summary>
        public static Vector3 Rotate(Vector3 v, bool alongHull) => alongHull ? new Vector3(-v.y, v.x, v.z) : v;

        /// <summary>
        /// The direction of <paramref name="other"/> from <paramref name="col"/> when they are neighbours (0 = +x,
        /// 1 = -x, 2 = +y, 3 = -y), else -1: same surface, plans touching within <see cref="NeighbourGap"/> on one
        /// axis and overlapping by most of the smaller plan on the other.
        /// </summary>
        public static int NeighbourDirection(PotColumn col, PotColumn other)
        {
            if (other.Surface != col.Surface) return -1;
            Rect a = col.PlanRect, b = other.PlanRect;
            float overlapY = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            float overlapX = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
            if (overlapY >= 0.8f * Mathf.Min(a.height, b.height))
            {
                float gapR = b.xMin - a.xMax, gapL = a.xMin - b.xMax;
                if (gapR >= -0.01f && gapR <= NeighbourGap) return 0;
                if (gapL >= -0.01f && gapL <= NeighbourGap) return 1;
            }
            if (overlapX >= 0.8f * Mathf.Min(a.width, b.width))
            {
                float gapU = b.yMin - a.yMax, gapD = a.yMin - b.yMax;
                if (gapU >= -0.01f && gapU <= NeighbourGap) return 2;
                if (gapD >= -0.01f && gapD <= NeighbourGap) return 3;
            }
            return -1;
        }

        private static bool Culled(Vector3 n, Vector3 q0, Vector3 q1, Vector3 q2, int k, bool top, float step, bool far,
                                   Vector2 half, float marginX, float marginY, int[] nb)
        {
            // Its underside: on the deck or on the pot below.
            if (n.z < -Facing) return true;
            if (!top)
            {
                // Inside the floor of the pot above.
                if (far ? n.z > Facing : Mathf.Min(q0.z, Mathf.Min(q1.z, q2.z)) >= step - 0.005f) return true;
            }
            // Pressed against a neighbour at least this tall here: anything in the band along that side that does
            // not face the sky (the sky-facing tops still show down the gap between two stacks). On the far block
            // only the side wall itself.
            bool side = far ? false : n.z < SkyFacing;
            if (nb[0] > k && (n.x > Facing || side) && Mathf.Min(q0.x, Mathf.Min(q1.x, q2.x)) >= half.x - marginX) return true;
            if (nb[1] > k && (n.x < -Facing || side) && -Mathf.Max(q0.x, Mathf.Max(q1.x, q2.x)) >= half.x - marginX) return true;
            if (nb[2] > k && (n.y > Facing || side) && Mathf.Min(q0.y, Mathf.Min(q1.y, q2.y)) >= half.y - marginY) return true;
            if (nb[3] > k && (n.y < -Facing || side) && -Mathf.Max(q0.y, Mathf.Max(q1.y, q2.y)) >= half.y - marginY) return true;
            return false;
        }

        private static void Emit(Source s, int i0, int i1, int i2, Vector3 q0, Vector3 q1, Vector3 q2, Vector3 n, Vector3 at,
                                 float liftTopTo, float step, List<Vector3> verts, List<Vector3> norms, List<int> tris,
                                 List<List<Vector4>> uvs)
        {
            int b = verts.Count;
            foreach (Vector3 q in new[] { q0, q1, q2 })
            {
                Vector3 p = q;
                if (liftTopTo > 0f && p.z >= step - 1e-4f) p.z = liftTopTo;
                verts.Add(p + at);
                norms.Add(n);
            }
            for (int u = 0; u < uvs.Count; u++)
            {
                uvs[u].Add(s.Uv[u][i0]);
                uvs[u].Add(s.Uv[u][i1]);
                uvs[u].Add(s.Uv[u][i2]);
            }
            tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
        }

        /// <summary>
        /// A fitting def for a merged stack mesh: the pot's own shading (ramps, light, flat tones) and a cell wide
        /// enough for the whole load, so the hull's composite window covers it. Made at runtime, never saved.
        /// </summary>
        public static HullPropMeshDef CreateRuntimeDef(HullPropMeshDef shading, Mesh mesh, string id)
        {
            if (shading == null) throw new ArgumentNullException(nameof(shading));
            if (mesh == null) throw new ArgumentNullException(nameof(mesh));
            var def = ScriptableObject.CreateInstance<HullPropMeshDef>();
            def.hideFlags = HideFlags.DontSave;
            def.name = id;
            def.Id = id;
            def.SourceRigPath = shading.SourceRigPath;
            def.SourceFaceBuilder = "PotStackMeshBuilder";
            def.Mesh = mesh;
            def.Ramps = shading.Ramps;
            def.LightN = shading.LightN;
            def.Gain = shading.Gain;
            def.Bias = shading.Bias;
            def.Bayer16 = shading.Bayer16;
            def.FlatTones = shading.FlatTones;
            def.Keyline = shading.Keyline;
            def.PxPerMetre = shading.PxPerMetre;
            def.ElevationDeg = shading.ElevationDeg;
            def.StandsOnDeck = true;
            // The cell: every vertex's reach from the hull origin in plan, plus its height, either way round.
            float reach = 0f;
            foreach (Vector3 v in mesh.vertices) reach = Mathf.Max(reach, new Vector2(v.x, v.y).magnitude + Mathf.Max(0f, v.z));
            int half = Mathf.CeilToInt(reach * shading.PxPerMetre) + 8;
            def.CellW = def.CellH = 2 * half;
            def.PivotPx = new Vector2(half, half);
            def.PivotLocalMeters = Vector3.zero;
            return def;
        }
    }
}
