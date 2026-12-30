using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>The bodies a hull's lights are bolted into, as ONE fitting mesh per hull</b> — every lamp in
    /// her lamp table gets the fitting <see cref="BoatLampFittingSet"/> gives its kind, placed with its
    /// lens on the lamp's own point, and the lot is merged into one mesh drawn as one hull fitting.
    ///
    /// <para><b>Why one merged mesh.</b> A fitting is a draw call; a lobster boat wears six lamps and
    /// Nine Mile Creek moors two dozen hulls. Every fitting is baked from one rig against one material
    /// table, so they merge exactly as a pot stack's pots do: one mesh, one ramp table, one draw. Built
    /// once per hull DEF and shared by every boat wearing that def (rule 7) — never per boat, never per
    /// frame.</para>
    ///
    /// <para><b>No pose of its own.</b> The merged mesh is in the hull's rig metres and is hung from her
    /// posed child at identity, exactly where <see cref="BoatLamps"/> poses each glow, so a fitting and
    /// its light are one point through one transform at every heading, heel and heave.</para>
    /// </summary>
    public static class HullLampFittings
    {
        /// <summary>The child slot the merged fittings hang in under the hull's posed mesh.</summary>
        public const string Slot = "LampFittings";

        /// <summary>The fittings that stand on the hull and stay when the rest lift with the roof; drawn only while the roof is open.</summary>
        public const string StaySlot = "LampFittingsOnHull";

        /// <summary>Straight down in her rig metres (+x starboard, +y bow, +z up).</summary>
        static readonly Vector3 RigDown = new Vector3(0f, 0f, -1f);

        /// <summary>One fitting placed on a hull: which lamp row, which body, and the point its lens is on.</summary>
        public readonly struct Placement
        {
            public readonly int Row;
            public readonly HullLampKind Kind;
            public readonly BoatLampFittingSet.Fitting Fitting;
            public readonly Vector3 LensRigMetres;
            /// <summary>The bracket from the post's foot to her hull (zero when the post meets her).</summary>
            public readonly Vector3 BracketMetres;
            /// <summary>True for a sidelight bolted FLUSH on a structure: no post, its back on the surface.</summary>
            public readonly bool Flush;
            /// <summary>The flush fitting's turn onto its surface (identity for every fitting on a post).</summary>
            public readonly Quaternion Turn;
            /// <summary>What a flush fitting is bolted to (meaningless for a post fitting).</summary>
            public readonly BoatLampFittingSet.SidelightMount Mount;
            /// <summary>The point of the structure a flush fitting's back is centred on (the lens for a post fitting).</summary>
            public readonly Vector3 SurfaceRigMetres;
            /// <summary>The structure's outward normal under a flush fitting (zero for a post fitting).</summary>
            public readonly Vector3 NormalRigMetres;

            public Placement(int row, HullLampKind kind, BoatLampFittingSet.Fitting fitting, Vector3 lens, Vector3 bracket)
            {
                Row = row; Kind = kind; Fitting = fitting; LensRigMetres = lens; BracketMetres = bracket;
                Flush = false; Turn = Quaternion.identity; Mount = BoatLampFittingSet.SidelightMount.Hull;
                SurfaceRigMetres = lens; NormalRigMetres = Vector3.zero; Work = false;
            }

            public Placement(int row, HullLampKind kind, HullPropMeshDef flushMesh, BoatLampFittingSet.FlushMount m)
            {
                Row = row; Kind = kind; LensRigMetres = m.LensMetres; BracketMetres = Vector3.zero;
                Fitting = new BoatLampFittingSet.Fitting { Mesh = flushMesh, FootDepthMetres = 0f, PostHalfWidthMetres = 0f };
                Flush = true; Mount = m.Mount; SurfaceRigMetres = m.SurfaceMetres; NormalRigMetres = m.NormalMetres;
                Turn = FlushTurn(kind, m.NormalMetres); Work = false;
            }

            /// <summary>A WORK light (a deck light, a lantern): no lamp row of hers (Row -1), bolted where the
            /// bake measured it, the fitting turned as its rig draws it.</summary>
            public Placement(HullPropMeshDef mesh, BoatLampFittingSet.WorkLight w)
            {
                Row = -1; Kind = HullLampKind.CabinGlow; LensRigMetres = w.LensMetres; BracketMetres = Vector3.zero;
                Fitting = new BoatLampFittingSet.Fitting { Mesh = mesh, FootDepthMetres = 0f, PostHalfWidthMetres = 0f };
                Flush = true; Mount = BoatLampFittingSet.SidelightMount.House; SurfaceRigMetres = w.MountMetres;
                NormalRigMetres = Vector3.zero; Turn = Quaternion.identity; Work = true;
            }

            /// <summary>A work light on its own POLE (a pole flood): the head at the measured point, its stub's foot
            /// carried on down to where the pole is stepped on her deck by the unit post, as a bracket is.</summary>
            public Placement(BoatLampFittingSet.Fitting fitting, BoatLampFittingSet.WorkLight w)
            {
                Row = -1; Kind = HullLampKind.CabinGlow; Fitting = fitting; LensRigMetres = w.LensMetres;
                BracketMetres = w.MountMetres - (w.LensMetres - new Vector3(0f, 0f, fitting.FootDepthMetres));
                Flush = false; Turn = Quaternion.identity; Mount = BoatLampFittingSet.SidelightMount.Hull;
                SurfaceRigMetres = w.MountMetres; NormalRigMetres = Vector3.zero; Work = true;
            }

            /// <summary>True for a work light (no lamp row: <see cref="Row"/> is -1).</summary>
            public readonly bool Work;

            /// <summary>The bottom of the fitting's own post, in her rig metres.</summary>
            public Vector3 PostFootRigMetres => LensRigMetres - new Vector3(0f, 0f, Fitting.FootDepthMetres);

            /// <summary>Where the fitting is bolted to her hull: the post's foot, or the bracket's far end.</summary>
            public Vector3 MountRigMetres => PostFootRigMetres + BracketMetres;
        }

        /// <summary>
        /// The turn that lays a flush sidelight on its surface: the fitting's outboard axis (+x for the
        /// starboard body, -x for the port one) onto the surface's outward normal, its bow axis onto the
        /// boat's bow laid along that surface, so the housing follows the topside's flare and the sheer's
        /// slope. A proper rotation (no mirror), so the baked faces keep their winding.
        /// </summary>
        public static Quaternion FlushTurn(HullLampKind kind, Vector3 normal)
        {
            if (normal.sqrMagnitude < 1e-8f) return Quaternion.identity;
            Vector3 n = normal.normalized;
            float side = kind == HullLampKind.PortSidelight ? -1f : 1f;
            Vector3 xr = side * n;                                    // where the fitting's +x goes
            Vector3 bow = Vector3.up - Vector3.Dot(Vector3.up, n) * n; // rig +y (bow) laid on the surface
            if (bow.sqrMagnitude < 1e-6f) bow = Vector3.forward - Vector3.Dot(Vector3.forward, n) * n;
            bow.Normalize();
            Vector3 zr = Vector3.Cross(xr, bow);                      // right-handed: x × y = z
            return Quaternion.LookRotation(zr, bow);
        }

        /// <summary>
        /// Where each of this table's fittings goes, by the one convention: every lamp but the cabin
        /// glow gets the body for its kind with its lens on the lamp point; a lamp that shares a point
        /// with an earlier lamp of the same body (the anchor light at the masthead) shares its fitting.
        /// A SIDELIGHT the bake has measured a flush mount for is bolted flush there instead, with its
        /// lens where the mount says (no post); one whose hull's own rig draws the box gets no fitting.
        /// </summary>
        public static List<Placement> Placements(BoatLampFittingSet set, HullMeshDef hull) =>
            hull == null ? new List<Placement>() : Placements(set, hull.Lamps, hull.Id);

        /// <summary>As <see cref="Placements(BoatLampFittingSet, HullMeshDef)"/>, for a lamp table and the id
        /// her measured post drops are filed under (null: no drops).</summary>
        public static List<Placement> Placements(BoatLampFittingSet set, HullLamp[] lamps, string hullId)
        {
            var list = new List<Placement>();
            if (set == null || lamps == null) return list;
            for (int i = 0; i < lamps.Length; i++)
            {
                if (BoatLampFittingSet.IsRoomLight(lamps[i].Kind)) continue;
                if (hullId != null && (BoatLampFittingSet.IsSidelight(lamps[i].Kind) || lamps[i].Kind == HullLampKind.Spotlight)
                    && set.TryMount(hullId, i, out var m))
                {
                    if (m.Mount == BoatLampFittingSet.SidelightMount.Rig) continue;   // her rig draws the box
                    if (set.TryFlushFor(lamps[i].Kind, out var flush))
                    {
                        list.Add(new Placement(i, lamps[i].Kind, flush.Mesh, m));
                        continue;
                    }
                }
                if (BoatLampFittingSet.SharesEarlierFitting(lamps, i, set.LightToleranceMetres)) continue;
                if (!set.TryFor(lamps[i].Kind, out BoatLampFittingSet.Fitting f)) continue;
                Vector3 bracket = hullId != null ? set.BracketFor(hullId, i) : Vector3.zero;
                list.Add(new Placement(i, lamps[i].Kind, f, LensRigMetres(lamps[i]), bracket));
            }
            return list;
        }

        /// <summary>Her work lights' fittings (a deck light under her roof, a lantern on its thwart, a flood on its pole),
        /// where the bake measured them.</summary>
        public static List<Placement> WorkPlacements(BoatLampFittingSet set, string hullId)
        {
            var list = new List<Placement>();
            if (set == null || hullId == null || set.WorkLights == null) return list;
            foreach (BoatLampFittingSet.WorkLight w in set.WorkLights)
                if (w.HullId == hullId && set.TryWorkFitting(w.Kind, out var fit))
                    list.Add(w.Kind == BoatLampFittingSet.WorkLightKind.PoleFlood ? new Placement(set.PoleFlood, w) : new Placement(fit.Mesh, w));
            return list;
        }

        /// <summary>Her work lights' lenses and kinds, rig metres (empty when she carries none).</summary>
        public static BoatLampFittingSet.WorkLight[] WorkLightsOf(BoatLampFittingSet set, string hullId)
        {
            if (set == null || hullId == null || set.WorkLights == null) return System.Array.Empty<BoatLampFittingSet.WorkLight>();
            return System.Array.FindAll(set.WorkLights, w => w.HullId == hullId);
        }

        /// <summary>Each of <paramref name="lights"/>' reach from the owner's table (0 = the look's own), same order.</summary>
        public static float[] WorkReachOf(BoatLampFittingSet set, string hullId, BoatLampFittingSet.WorkLight[] lights)
        {
            if (lights == null || lights.Length == 0) return System.Array.Empty<float>();
            var r = new float[lights.Length];
            for (int i = 0; i < r.Length; i++) r[i] = set != null ? set.WorkReachFor(hullId, lights[i].Kind) : 0f;
            return r;
        }

        /// <summary>Each of <paramref name="lights"/>' strength from the owner's table (0 = the look's own), same order.</summary>
        public static float[] WorkStrengthOf(BoatLampFittingSet set, string hullId, BoatLampFittingSet.WorkLight[] lights)
        {
            if (lights == null || lights.Length == 0) return System.Array.Empty<float>();
            var s = new float[lights.Length];
            for (int i = 0; i < s.Length; i++) s[i] = set != null ? set.WorkStrengthFor(hullId, lights[i].Kind) : 0f;
            return s;
        }

        /// <summary>How far above each of <paramref name="lights"/> her sail begins, from the owner's table (0 = no sail), same order.</summary>
        public static float[] WorkClothOf(BoatLampFittingSet set, string hullId, BoatLampFittingSet.WorkLight[] lights)
        {
            if (lights == null || lights.Length == 0) return System.Array.Empty<float>();
            var c = new float[lights.Length];
            for (int i = 0; i < c.Length; i++) c[i] = set != null ? set.WorkClothFor(hullId, lights[i].Kind) : 0f;
            return c;
        }

        /// <summary>The lens point of a lamp's fitting, in her rig metres: the lamp point itself (the
        /// fitting's origin is its lens). The one statement of the convention the lights read too.</summary>
        public static Vector3 LensRigMetres(HullLamp lamp) => lamp.RigLocalMetres;

        /// <summary>
        /// Where row <paramref name="row"/>'s light is drawn, in her rig metres: the lens of the fitting it
        /// burns in. A flush sidelight's lens is where the bake measured it (on her side, her rail or her
        /// wing); every other lamp's lens is its own point. The glows and the hull glow read this, so a light
        /// always moves with its fitting.
        /// </summary>
        public static Vector3 LensFor(BoatLampFittingSet set, string hullId, int row, HullLamp lamp)
        {
            if (set != null && hullId != null && BoatLampFittingSet.IsSidelight(lamp.Kind)
                && set.TryMount(hullId, row, out var m))
                return m.LensMetres;
            return lamp.RigLocalMetres;
        }

        // ---- the merged mesh, built once per hull def ------------------------------------------

        private static readonly Dictionary<HullMeshDef, (HullLamp[] Lamps, BoatLampFittingSet Set, HullPropMeshDef Def)> s_Built =
            new Dictionary<HullMeshDef, (HullLamp[], BoatLampFittingSet, HullPropMeshDef)>();

        /// <summary>The runtime fitting def for this hull's lamps, built on first ask and shared; null when
        /// she has no fittings to wear (no lamps, no fitting set, or only a cabin).</summary>
        public static HullPropMeshDef DefFor(HullMeshDef hull, BoatLampFittingSet set)
        {
            if (hull == null || set == null) return null;
            if (s_Built.TryGetValue(hull, out var cached) && cached.Def != null
                && ReferenceEquals(cached.Lamps, hull.Lamps) && ReferenceEquals(cached.Set, set))
                return cached.Def;

            List<Placement> places = Placements(set, hull);
            places.AddRange(WorkPlacements(set, hull.Id));
            HullPropMeshDef def = null;
            if (places.Count > 0)
            {
                Mesh mesh = Build(places, set.PostUnit, set.PostEmbedMetres);
                if (mesh != null) def = CreateRuntimeDef(places[0].Fitting.Mesh, mesh, "hullprop.lamp_fittings." + hull.Id);
            }
            s_Built[hull] = (hull.Lamps, set, def);
            return def;
        }

        private static readonly Dictionary<HullMeshDef, (HullLamp[] Lamps, BoatLampFittingSet Set, HullPropMeshDef Def)> s_Staying =
            new Dictionary<HullMeshDef, (HullLamp[], BoatLampFittingSet, HullPropMeshDef)>();

        /// <summary>The part of <see cref="DefFor"/>'s mesh that stands on the hull of a boat whose other fittings lift with
        /// her roof (<see cref="BoatLampFittingSet.HullLightsStay"/>): her sidelights and stern light. Null when none.</summary>
        public static HullPropMeshDef StayingDefFor(HullMeshDef hull, BoatLampFittingSet set)
        {
            if (hull == null || set == null || !set.HullLightsStay(hull.Id)) return null;
            if (s_Staying.TryGetValue(hull, out var cached) && cached.Def != null
                && ReferenceEquals(cached.Lamps, hull.Lamps) && ReferenceEquals(cached.Set, set))
                return cached.Def;

            List<Placement> places = Placements(set, hull);
            places.RemoveAll(p => p.Work || !BoatLampFittingSet.IsHullLight(p.Kind));
            HullPropMeshDef def = null;
            if (places.Count > 0)
            {
                Mesh mesh = Build(places, set.PostUnit, set.PostEmbedMetres);
                if (mesh != null) def = CreateRuntimeDef(places[0].Fitting.Mesh, mesh, "hullprop.lamp_fittings_on_hull." + hull.Id);
            }
            s_Staying[hull] = (hull.Lamps, set, def);
            return def;
        }

        /// <summary>Merge the placed fittings into one mesh in the hull's rig metres. Every fitting comes
        /// from one rig and one material table, so their channels agree; one that does not is left out
        /// rather than merged with the wrong material ids.</summary>
        public static Mesh Build(List<Placement> places, HullPropMeshDef postUnit, float embedMetres)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var tris = new List<int>();
            List<int> channels = null;
            var uvs = new List<List<Vector4>>();
            var scratch = new List<Vector4>();

            foreach (Placement p in places)
            {
                Mesh src = p.Fitting.Mesh != null ? p.Fitting.Mesh.Mesh : null;
                if (src == null) continue;
                var ch = new List<int>();
                for (int c = 0; c < 8; c++)
                    if (src.HasVertexAttribute((VertexAttribute)((int)VertexAttribute.TexCoord0 + c))) ch.Add(c);
                if (channels == null)
                {
                    channels = ch;
                    foreach (int _ in channels) uvs.Add(new List<Vector4>());
                }
                else if (!SameChannels(channels, ch)) continue;

                Append(src, Vector3.one, p.Turn, p.LensRigMetres, channels, verts, norms, uvs, tris, scratch);
                if (p.Flush) continue;   // bolted flush: no post, no bracket

                // A bracket carried on to the hull: the unit post, as thick as this fitting's own and as
                // long as the measured bracket plus the embed at each end, from the fitting's foot.
                Mesh unit = postUnit != null ? postUnit.Mesh : null;
                float reach = p.BracketMetres.magnitude;
                if (reach > 0f && unit != null)
                {
                    var uch = new List<int>();
                    for (int c = 0; c < 8; c++)
                        if (unit.HasVertexAttribute((VertexAttribute)((int)VertexAttribute.TexCoord0 + c))) uch.Add(c);
                    if (SameChannels(channels, uch))
                    {
                        float w = p.Fitting.PostHalfWidthMetres;
                        Vector3 dir = p.BracketMetres / reach;
                        // The unit post hangs DOWN from its origin, down being her rig's -z (z is up in rig
                        // metres; Vector3.down is -y, her stern); turn that "down" onto the bracket.
                        Quaternion turn = Quaternion.FromToRotation(RigDown, dir);
                        Append(unit, new Vector3(w, w, reach + 2f * embedMetres), turn,
                               p.PostFootRigMetres - dir * embedMetres, channels, verts, norms, uvs, tris, scratch);
                    }
                }
            }
            if (verts.Count == 0) return null;

            var mesh = new Mesh { name = "LampFittings", hideFlags = HideFlags.DontSave };
            mesh.indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            for (int u = 0; u < uvs.Count; u++) mesh.SetUVs(channels[u], uvs[u]);
            mesh.SetTriangles(tris, 0, calculateBounds: true);
            return mesh;
        }

        static void Append(Mesh src, Vector3 scale, Quaternion turn, Vector3 offset, List<int> channels, List<Vector3> verts,
                           List<Vector3> norms, List<List<Vector4>> uvs, List<int> tris, List<Vector4> scratch)
        {
            int b = verts.Count;
            Vector3[] v = src.vertices;
            Vector3[] n = src.normals;
            for (int i = 0; i < v.Length; i++)
            {
                verts.Add(turn * Vector3.Scale(v[i], scale) + offset);
                // A box scaled on its own axes keeps its face normals; the turn carries them round.
                norms.Add(turn * (n != null && n.Length == v.Length ? n[i] : Vector3.forward));
            }
            for (int u = 0; u < channels.Count; u++)
            {
                scratch.Clear();
                src.GetUVs(channels[u], scratch);
                uvs[u].AddRange(scratch);
            }
            int[] t = src.triangles;
            for (int i = 0; i < t.Length; i++) tris.Add(b + t[i]);
        }

        static bool SameChannels(List<int> a, List<int> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++) if (a[i] != b[i]) return false;
            return true;
        }

        /// <summary>A fitting def for the merged mesh: the fittings' own shading (ramps, light, flat tones)
        /// and a cell wide enough for the whole hull's spread of lamps. Made at runtime, never saved.</summary>
        static HullPropMeshDef CreateRuntimeDef(HullPropMeshDef shading, Mesh mesh, string id)
        {
            var def = ScriptableObject.CreateInstance<HullPropMeshDef>();
            def.hideFlags = HideFlags.DontSave;
            def.name = id;
            def.Id = id;
            def.SourceRigPath = shading.SourceRigPath;
            def.SourceFaceBuilder = nameof(HullLampFittings);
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
            def.StandsOnDeck = false;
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
