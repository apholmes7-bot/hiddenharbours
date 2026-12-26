using System;
using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.RigBaking
{
    /// <summary>
    /// <b>No large hull panel may be stored without a sound facing.</b>
    ///
    /// <para>The rig's painter and the mesh bake both take a panel's facing from its first three corners. On one line
    /// they gave none: the stored facing comes out empty or backwards, the panel is lit from the wrong side or not drawn
    /// at all, and the in-or-out-of-the-water marks around it follow. The sport fishers' and the 120's stern bands had it,
    /// and three pictures of eight were wrong. The cure is in the rig: begin the panel at a true corner.
    /// Since then the bake also takes such a panel's facing from the whole panel (<c>RigMeshBuilder.FaceNormal</c>), so a
    /// boat baked again is sound; the boats named below still carry what they were baked with before.</para>
    /// </summary>
    public class HullPanelCornerTests
    {
        const float LargePanelM2 = 0.2f;

        /// <summary>Sine of the angle at the panel's first corner. The panels at fault measure below 1e-5 in stored
        /// single precision; the flattest sound start of a large panel in the fleet is about 8e-4.</summary>
        const float OnOneLine = 1e-4f;

        /// <summary>A stored facing within about 2.5 degrees of the panel's own is sound, whatever its first corners.</summary>
        const float SameFacing = 0.999f;

        const string WheelhouseFloor =
            "the wheelhouse floor, cut to the hull's side; it shows only with the house open; goes when she is redrawn";
        const string BothFloors =
            "the wheelhouse and cuddy floors, cut to the hull's side; they show only with a room open; go when she is redrawn";

        /// <summary>The panels known on 2026-12-25: how many, and why they stand. Never add to it for a new or a re-baked
        /// boat; mend her rig. A boat may have fewer than her entry says, so a redrawn hull does not have to
        /// land together with this file; take her entry out when she has.</summary>
        static readonly Dictionary<string, (int Count, string Why)> Known = new(StringComparer.Ordinal)
        {
            { "CapeIslanderIsoHullMesh", (1, WheelhouseFloor) },
            { "LobsterInshoreHardtopFundyIsoHullMesh", (1, WheelhouseFloor) },
            { "LobsterInshoreHardtopNewfoundlandIsoHullMesh", (1, WheelhouseFloor) },
            { "LobsterInshoreHardtopNorthumberlandIsoHullMesh", (1, WheelhouseFloor) },
            { "LobsterInshoreOpenFundyIsoHullMesh", (1, WheelhouseFloor) },
            { "LobsterInshoreOpenNewfoundlandIsoHullMesh", (1, WheelhouseFloor) },
            { "LobsterInshoreOpenNorthumberlandIsoHullMesh", (1, WheelhouseFloor) },
            { "LobsterStandardHardtopNewfoundlandIsoHullMesh", (1, WheelhouseFloor) },
            { "LobsterStandardOpenNewfoundlandIsoHullMesh", (1, WheelhouseFloor) },
            { "LobsterStandardHardtopFundyIsoHullMesh", (2, BothFloors) },
            { "LobsterStandardOpenNorthumberlandIsoHullMesh", (2, BothFloors) },
            { "LobsterOffshoreHardtopFundyIsoHullMesh", (2, BothFloors) },
            { "LobsterOffshoreHardtopNewfoundlandIsoHullMesh", (2, BothFloors) },
            { "LobsterOffshoreHardtopNorthumberlandIsoHullMesh", (2, BothFloors) },
            { "LobsterOffshoreOpenFundyIsoHullMesh", (2, BothFloors) },
            { "LobsterOffshoreOpenNewfoundlandIsoHullMesh", (2, BothFloors) },
            { "LobsterOffshoreOpenNorthumberlandIsoHullMesh", (2, BothFloors) },
            { "ExpressCruiserIsoHullMesh", (3, "small upright panels in the cabin below; they show only with it open") },
        };

        [Test]
        public void NoLargePanel_IsStoredWithoutASoundFacing()
        {
            var wrong = new List<string>();
            int hulls = 0, panels = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:HullMeshDef"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var def = AssetDatabase.LoadAssetAtPath<HullMeshDef>(path);
                if (def == null || def.Mesh == null) continue;
                hulls++;
                var found = new List<string>();
                foreach (Mesh mesh in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>())
                    found.AddRange(PanelsOnOneLine(mesh, ref panels));
                int allowed = Known.TryGetValue(def.name, out var known) ? known.Count : 0;
                if (found.Count > allowed)
                    wrong.Add($"{def.name}: {found.Count} (known: {allowed})\n    " + string.Join("\n    ", found));
            }
            Assert.Greater(hulls, 40, "the hull meshes were not found, so nothing was read");
            Assert.Greater(panels, 1000, "no large panels were read; the panel reader no longer fits the baked meshes");
            CollectionAssert.IsEmpty(wrong,
                "These large panels begin with three corners on one line and are stored without a sound facing, so they are lit wrongly " +
                "or not drawn. Let the rig begin them at a true corner (see fromCorner in sportFisherIsoRig2.js) and " +
                "bake her again:\n" + string.Join("\n", wrong));
        }

        [Test]
        public void TheReader_NamesAPanelWithNoFacing_AndPassesTheSameOneWithIts()
        {
            // A 2 m by 1 m board with an extra corner halfway along its lower edge.
            var ring = new[]
            {
                new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), new Vector3(2f, 0f, 0f),
                new Vector3(2f, 0f, 1f), new Vector3(0f, 0f, 1f),
            };
            int panels = 0;
            Vector3 none = Vector3.zero, own = Vector3.down;
            Assert.AreEqual(1, Read(ring, none, ref panels).Count, "begins along the lower edge, stored with no facing");
            Assert.AreEqual(1, Read(ring, -own, ref panels).Count, "begins along the lower edge, stored back to front");
            Assert.AreEqual(0, Read(ring, own, ref panels).Count, "begins along the lower edge, stored with its own facing");
            Assert.AreEqual(0, Read(ring.Skip(2).Concat(ring.Take(2)).ToArray(), own, ref panels).Count, "begins at a true corner");
            Assert.AreEqual(0, Read(ring.Select(p => p * 0.3f).ToArray(), none, ref panels).Count, "under the size that counts");
            Assert.AreEqual(4, panels, "large panels read");
        }

        static List<string> Read(Vector3[] ring, Vector3 stored, ref int panels)
        {
            var mesh = new Mesh { name = "board", vertices = ring, normals = Enumerable.Repeat(stored, ring.Length).ToArray() };
            mesh.triangles = Enumerable.Range(1, ring.Length - 2).SelectMany(k => new[] { 0, k, k + 1 }).ToArray();
            try { return PanelsOnOneLine(mesh, ref panels); }
            finally { UnityEngine.Object.DestroyImmediate(mesh); }
        }

        /// <summary>The bake writes each panel as its own run of corners and a fan of triangles from the first.</summary>
        static List<string> PanelsOnOneLine(Mesh mesh, ref int panels)
        {
            var found = new List<string>();
            Vector3[] v = mesh.vertices, n = mesh.normals;
            int[] ix = mesh.triangles;
            for (int i = 0; i < ix.Length;)
            {
                int first = ix[i], end = i;
                while (end < ix.Length && ix[end] == first) end += 3;
                int last = ix[end - 1];
                Vector3 sum = Vector3.zero;
                for (int k = i; k < end; k += 3) sum += Vector3.Cross(v[ix[k + 1]] - v[first], v[ix[k + 2]] - v[first]);
                Vector3 a = v[ix[i + 1]] - v[first], b = v[ix[i + 2]] - v[first];
                i = end;
                float area = sum.magnitude * 0.5f;
                if (area <= LargePanelM2) continue;
                panels++;
                if (Vector3.Cross(a, b).magnitude > OnOneLine * a.magnitude * b.magnitude) continue;
                if (Vector3.Dot(n[first], sum.normalized) > SameFacing) continue;
                Vector3 c = Vector3.zero;
                for (int k = first; k <= last; k++) c += v[k] / (last - first + 1);
                found.Add(FormattableString.Invariant(
                    $"{mesh.name}: {area:F2} m2, {last - first + 1} corners, round ({c.x:F2}, {c.y:F2}, {c.z:F2})"));
            }
            return found;
        }
    }
}