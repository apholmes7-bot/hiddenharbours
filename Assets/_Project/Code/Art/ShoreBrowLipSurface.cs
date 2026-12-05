using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// Draws a region's turf lip on its banks that have no cliff wall, from the runs
    /// <see cref="ShoreBrowLipMath.Runs"/> found at load. One generated child of the ground, one mesh, built once;
    /// nothing here runs per frame. It is the same strip a wall's lip draws (<see cref="CliffTurfLipDef"/>) on the
    /// cliff face's own material, flagged a decal, so both lips take the same light. The banks that face across the
    /// screen or away from it hang the mix's edge strip (<see cref="CliffFaceMixDef.ShoreBrowEdgeTurfLip"/>) from a
    /// child of their own, one mesh for all three facings.
    /// </summary>
    internal static class ShoreBrowLipSurface
    {
        public const string ChildName = "ShoreBrowTurfLip";
        public const string EdgeChildName = "ShoreBrowEdgeTurfLip";

        static readonly int IdUnlit = Shader.PropertyToID("_Unlit");
        static readonly int IdPxDecal = Shader.PropertyToID("_PxDecal");
        static readonly int IdBaseTexelScale = Shader.PropertyToID("_BaseTexelScale");
        static readonly int IdVariantOn = Shader.PropertyToID("_VariantOn");
        static readonly int IdVariantFaceOn = Shader.PropertyToID("_VariantFaceOn");
        static readonly int IdFaultB = Shader.PropertyToID("_FaultB");

        /// <summary>The lip's child under <paramref name="parent"/>, or null where the region hangs none. The edge
        /// lip, where there is one, is a child of it (or stands alone under the parent when the banks facing down the
        /// screen hang none).</summary>
        internal static GameObject Create(Transform parent, CliffFaceMixDef mix, IReadOnlyList<ShoreBrowLipMath.Column[]> runs,
            IReadOnlyDictionary<ShoreBrowLipMath.Facing, List<ShoreBrowLipMath.Column[]>> edgeRuns = null)
        {
            if (parent == null || mix == null || mix.ShoreBrowMaterial == null) return null;
            // A bank may hang its own strip (its rock riser under the soil, owner 11 27); else the wall's.
            CliffTurfLipDef lip = mix.ShoreBrowTurfLip != null ? mix.ShoreBrowTurfLip : mix.TurfLip;
            GameObject main = null;
            if (lip != null && lip.IsDrawable && runs != null && runs.Count > 0)
            {
                var verts = new List<Vector3>();
                var uvs = new List<Vector2>();
                var tris = new List<int>();
                ShoreBrowLipMath.Mesh(runs, lip.StripTexels, lip.MeshLineRow, parent.position, verts, uvs, tris);
                main = Build(parent, ChildName, mix, lip, verts, uvs, tris);
            }

            CliffTurfLipDef edge = mix.ShoreBrowEdgeTurfLip;
            if (edge != null && edge.IsDrawable && edgeRuns != null)
            {
                var verts = new List<Vector3>();
                var uvs = new List<Vector2>();
                var tris = new List<int>();
                foreach (KeyValuePair<ShoreBrowLipMath.Facing, List<ShoreBrowLipMath.Column[]>> f in edgeRuns)
                    ShoreBrowLipMath.Mesh(f.Value, edge.StripTexels, edge.MeshLineRow, parent.position, verts, uvs, tris, f.Key);
                GameObject edgeGo = Build(main != null ? main.transform : parent, EdgeChildName, mix, edge, verts, uvs, tris);
                if (main == null) main = edgeGo;
            }
            return main;
        }

        static GameObject Build(Transform parent, string name, CliffFaceMixDef mix, CliffTurfLipDef lip,
                                List<Vector3> verts, List<Vector2> uvs, List<int> tris)
        {
            if (verts.Count == 0) return null;
            var mesh = new Mesh { name = "HH" + name, hideFlags = HideFlags.HideAndDontSave };
            if (verts.Count > ushort.MaxValue) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            // Every channel the cliff face shader reads is written, zero where it has nothing to say: no real
            // elevation (so no waterline), no mix weight, no band to cut. A channel left out does not read as zero.
            var none2 = new Vector2[verts.Count];
            var white = new Color[verts.Count];
            for (int i = 0; i < white.Length; i++) white[i] = Color.white;
            mesh.SetColors(white);
            mesh.SetUVs(1, none2);
            mesh.SetUVs(2, none2);
            mesh.SetUVs(3, none2);
            mesh.SetUVs(4, new Vector3[verts.Count]);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();

            var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
            // The vertices are relative to the ground's position, in world metres: undo every scale above.
            go.transform.SetParent(parent, false);
            go.transform.position = parent.position;
            Vector3 s = parent.lossyScale;
            Vector3 l = go.transform.localScale;
            go.transform.localScale = new Vector3(s.x != 0f ? l.x / s.x : l.x, s.y != 0f ? l.y / s.y : l.y, l.z);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mix.ShoreBrowMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.allowOcclusionWhenDynamic = false;
            // It lies on the ground: over the ground, under the sea where the tide reaches it, under a wharf's
            // deck and under everything that stands on the land.
            var group = go.AddComponent<SortingGroup>();
            group.sortingOrder = SortingBands.UnderHulls;
            renderer.sortingOrder = SortingBands.UnderHulls;

            var block = new MaterialPropertyBlock();
            block.SetTexture(IdUnlit, lip.Strip);
            block.SetFloat(IdPxDecal, 1f);
            block.SetFloat(IdBaseTexelScale, 1f);
            block.SetFloat(IdVariantOn, 0f);
            block.SetFloat(IdVariantFaceOn, 0f);
            block.SetVector(IdFaultB, Vector4.zero);
            renderer.SetPropertyBlock(block);
            return go;
        }

        internal static void Destroy(GameObject lip)
        {
            if (lip == null) return;
            var meshes = new List<Mesh>();
            foreach (MeshFilter filter in lip.GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh != null) meshes.Add(filter.sharedMesh);
            if (Application.isPlaying) { Object.Destroy(lip); foreach (Mesh m in meshes) Object.Destroy(m); }
            else { Object.DestroyImmediate(lip); foreach (Mesh m in meshes) Object.DestroyImmediate(m); }
        }
    }
}
