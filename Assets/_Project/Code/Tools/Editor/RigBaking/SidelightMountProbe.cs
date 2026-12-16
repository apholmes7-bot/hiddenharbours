using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    /// <summary>
    /// <b>Where a flush sidelight is bolted, measured from her mesh</b> (owner, 2026-12-15: "the port and
    /// starboard navigation lights are usually mounted right on the hull and not on little standoffs";
    /// then "some can be mounted on the hull, some boats might have them on the sides of the mast
    /// head/roof rack"). Given the structure a hull's data names (<see cref="BoatLampFittingSet.SidelightMount"/>)
    /// and the side, this casts rays in from outboard against her own triangles and returns the point the
    /// housing's back sits on and the way that surface faces. Nothing is typed per hull: the rig's own nav
    /// point says roughly where (how far forward, how high) and the mesh says exactly where.
    ///
    /// <para><b>Hull</b>: the first outboard-facing topside under her sheer at the nav point's station,
    /// moved aft in small steps until the whole housing's back lands on her skin. <b>Rack</b>: the outermost
    /// outboard-facing face of her rigging class (the roof rail, an arch leg, a mast) that a ray from her own
    /// side meets first. <b>House</b>: the outboard-facing face of her house or bridge nearest the nav point,
    /// again only where a ray from her side meets it first. A ray that meets anything else first is refused,
    /// so a fitting is never placed behind another part of her.</para>
    /// </summary>
    public static class SidelightMountProbe
    {
        /// <summary>The level id every rig gives her rigging (arch, rail, masts, poles): ADR 0041's class.</summary>
        public const int RiggingLevel = 5;
        /// <summary>The level id every rig gives her hull shell.</summary>
        public const int HullLevel = 0;

        /// <summary>How square to her side a face must be to carry a sidelight (the cosine of its normal
        /// against straight outboard): a deck or a roof is not a side.</summary>
        public const float SideFacingMin = 0.5f;

        /// <summary>How far the housing's back may stand off the surface at its corners, metres (a slight
        /// flare or tumblehome under a 13 cm housing).</summary>
        public const float BackFitMetres = 0.03f;

        /// <summary>Step of the searches, metres.</summary>
        const float Step = 0.02f;

        public readonly struct Result
        {
            public readonly bool Found;
            public readonly Vector3 Surface;
            public readonly Vector3 Normal;
            public readonly string Note;
            public Result(bool found, Vector3 surface, Vector3 normal, string note)
            { Found = found; Surface = surface; Normal = normal; Note = note; }
        }

        /// <summary>The hull's geometry, read once.</summary>
        public sealed class HullShape
        {
            public Vector3[] V;
            public int[] T;
            public int[] Levels;   // per triangle, or null: no level tags (every face counts as any structure)
            public Bounds Bounds;

            public static HullShape Of(Mesh mesh)
            {
                var s = new HullShape { V = mesh.vertices, T = mesh.triangles, Levels = LampMountGeometry.TriangleLevels(mesh) };
                s.Bounds = mesh.bounds;
                return s;
            }

            /// <summary>Does triangle <paramref name="tri"/> (corner index) belong to the structure <paramref name="mount"/> names?</summary>
            public bool Belongs(int tri, BoatLampFittingSet.SidelightMount mount)
            {
                if (Levels == null) return true;
                int lv = Levels[tri / 3];
                switch (mount)
                {
                    case BoatLampFittingSet.SidelightMount.Hull: return lv == HullLevel;
                    case BoatLampFittingSet.SidelightMount.Rack: return lv == RiggingLevel;
                    case BoatLampFittingSet.SidelightMount.House: return lv != HullLevel && lv != RiggingLevel;
                    default: return true;
                }
            }
        }

        /// <summary>A ray in from outboard at (y, z): the first face of her it meets, if it is a side face of the
        /// named structure.</summary>
        public static bool SideHit(HullShape h, float side, float y, float z, BoatLampFittingSet.SidelightMount mount,
                                   out Vector3 point, out Vector3 normal)
        {
            float x0 = side * (Mathf.Max(Mathf.Abs(h.Bounds.min.x), Mathf.Abs(h.Bounds.max.x)) + 1f);
            var origin = new Vector3(x0, y, z);
            var dir = new Vector3(-side, 0f, 0f);
            point = normal = Vector3.zero;
            if (!LampMountGeometry.Raycast(origin, dir, h.V, h.T, null, Mathf.Abs(x0) * 2f + 1f, out float d, out int tri, out normal))
                return false;
            if (!h.Belongs(tri, mount)) return false;
            if (side * normal.x < SideFacingMin) return false;
            point = origin + dir * d;
            return true;
        }

        /// <summary>Does the whole housing's back (a patch <paramref name="half"/> along her bow and up her side,
        /// laid on the plane at <paramref name="p"/>) land on the named structure within <see cref="BackFitMetres"/>?</summary>
        public static bool BackLands(HullShape h, float side, Vector3 p, Vector3 n, Vector2 half,
                                     BoatLampFittingSet.SidelightMount mount)
        {
            for (int sy = -1; sy <= 1; sy += 2)
            for (int sz = -1; sz <= 1; sz += 2)
            {
                float y = p.y + sy * half.x, z = p.z + sz * half.y;
                if (!SideHit(h, side, y, z, mount, out Vector3 q, out _)) return false;
                // How far that corner of her stands from the plane the housing's back lies in.
                if (Mathf.Abs(Vector3.Dot(q - p, n)) > BackFitMetres) return false;
            }
            return true;
        }

        /// <summary>
        /// Measure one sidelight's flush mount. <paramref name="nav"/> is the lamp row's point (the rig's own
        /// nav mount), <paramref name="half"/> the housing back's half length and half height.
        /// </summary>
        public static Result Measure(HullShape h, HullLampKind kind, Vector3 nav, Vector2 half,
                                     BoatLampFittingSet.SidelightMount mount)
        {
            float side = kind == HullLampKind.PortSidelight ? -1f : 1f;
            switch (mount)
            {
                case BoatLampFittingSet.SidelightMount.Hull:  return MeasureHull(h, side, nav, half);
                case BoatLampFittingSet.SidelightMount.Rack:  return MeasureNearest(h, side, nav, half, mount, rack: true);
                case BoatLampFittingSet.SidelightMount.House: return MeasureNearest(h, side, nav, half, mount, rack: false);
                default: return new Result(false, nav, Vector3.zero, "her rig draws the box");
            }
        }

        static Result MeasureHull(HullShape h, float side, Vector3 nav, Vector2 half)
        {
            const BoatLampFittingSet.SidelightMount m = BoatLampFittingSet.SidelightMount.Hull;
            // From the nav point's station aft, up to 1.2 m: near the stem her side is narrow and raked.
            for (float dy = 0f; dy <= 1.2f; dy += Step * 2f)
            {
                float y = nav.y - dy;
                // Her sheer here: the highest point a ray from outboard meets her side.
                float zTop = float.NaN;
                for (float z = nav.z + 0.6f; z >= nav.z - 2.0f; z -= Step * 0.5f)
                    if (SideHit(h, side, y, z, m, out _, out _)) { zTop = z; break; }
                if (float.IsNaN(zTop)) continue;
                // Just under it, with the housing's whole back on her skin.
                for (float z = zTop - half.y - Step; z >= zTop - half.y - 0.30f; z -= Step * 0.5f)
                {
                    if (!SideHit(h, side, y, z, m, out Vector3 p, out Vector3 n)) continue;
                    if (!BackLands(h, side, p, n, half, m)) continue;
                    return new Result(true, p, n, $"hull side {dy:F2} m aft of the nav point, {zTop - z:F2} m under her sheer");
                }
            }
            return new Result(false, nav, Vector3.zero, "no stretch of her topside within 1.2 m aft of the nav point carries the housing");
        }

        static Result MeasureNearest(HullShape h, float side, Vector3 nav, Vector2 half,
                                     BoatLampFittingSet.SidelightMount m, bool rack)
        {
            // Where the structure is: the extent of its triangles (all of her when the mesh has no tags).
            Bounds b = default;
            bool any = false;
            for (int i = 0; i < h.T.Length; i += 3)
            {
                if (h.Levels != null && !h.Belongs(i, m)) continue;
                for (int k = 0; k < 3; k++)
                {
                    Vector3 q = h.V[h.T[i + k]];
                    if (side * q.x <= 0f) continue;   // her own side only
                    if (!any) { b = new Bounds(q, Vector3.zero); any = true; } else b.Encapsulate(q);
                }
            }
            if (!any) return new Result(false, nav, Vector3.zero, rack ? "she draws no rigging on that side" : "she draws no house on that side");
            if (!rack)
            {
                // A house side: near the nav point, not anywhere along a long deckhouse.
                b.SetMinMax(Vector3.Max(b.min, nav - new Vector3(99f, 2.5f, 2.0f)), Vector3.Min(b.max, nav + new Vector3(99f, 1.0f, 0.6f)));
                if (b.min.y > b.max.y || b.min.z > b.max.z) return new Result(false, nav, Vector3.zero, "her house is not near the nav point");
            }

            // Every point a ray from her side meets this structure first, square to the side.
            float bestScore = float.NegativeInfinity;
            Vector3 bestP = default, bestN = default;
            bool bestBack = false;
            float bonus = rack ? 0.5f : 1f;
            for (float y = b.min.y; y <= b.max.y; y += Step * 1.5f)
            for (float z = b.min.z; z <= b.max.z; z += Step * 1.5f)
            {
                if (!SideHit(h, side, y, z, m, out Vector3 p, out Vector3 n)) continue;
                // A rack: the outermost member (a fitting on its outer side shows from her side), forward
                // first among equals. A house: the face nearest the nav point. A whole back on the face wins.
                float score = rack ? side * p.x * 10f + p.y * 0.01f : -Vector3.Distance(p, nav);
                if (score + bonus <= bestScore) continue;
                bool back = BackLands(h, side, p, n, half, m);
                if (back) score += bonus;
                if (score > bestScore) { bestScore = score; bestP = p; bestN = n; bestBack = back; }
            }
            if (float.IsNegativeInfinity(bestScore))
                return new Result(false, nav, Vector3.zero, rack ? "no face of her rigging faces outboard to that side" : "no face of her house faces outboard near the nav point");
            return new Result(true, bestP, bestN, (rack ? "outer side of her rigging" : "her house side")
                + (bestBack ? "" : " (a member narrower than the housing)"));
        }
    }
}
