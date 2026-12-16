#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The island yards</b> (named step <see cref="IslandYardStep"/>): the henhouse and run, the fuel shed and
    /// the kitchen garden bed, each stood as ONE prefab instance under the root <see cref="IslandYardRootName"/>.
    /// Which prefab and where come from the <see cref="IslandYardSiteDef"/>s under <see cref="IslandYardFolder"/>
    /// whose region is St Peters' (read from the region asset), in ordinal id order, so the same content always
    /// writes the same text. The scene gains the root, its transform, and two documents per piece (the instance
    /// and its stripped transform); everything the pieces are lives in their prefabs.
    ///
    /// <para>Idempotent like its siblings: a second plan over an applied scene changes nothing. Moving a piece is
    /// an edit to its site Def and a re-run (the instance's position records are rewritten in place). The dry run
    /// writes only the patch file under <see cref="PatchFolder"/> and prints the pieces it would place.</para>
    /// </summary>
    public static partial class StPetersLayerRefresh
    {
        public const string IslandYardStep = "IslandYard";
        public const string IslandYardRootName = "StPetersIslandYard";
        public const string IslandYardFolder = "Assets/_Project/Data/Regions/StPetersIslandYard";

        /// <summary>A prefab as an instance points at it: its guid and the file ids of its root GameObject and
        /// root Transform.</summary>
        public struct PrefabRoot
        {
            public string Path, Guid;
            public long GameObject, Transform;

            /// <summary>The root's <see cref="BuildingInterior"/> and its script reference as the prefab file writes it,
            /// for a piece with a room inside (0 and null otherwise). A step that stands rooms gives the instance a
            /// stripped copy of it, so the island's routine stations can point at the room.</summary>
            public long Interior;
            public string InteriorScript;
        }

        /// <summary>One piece to stand: its scene name, its prefab and where.</summary>
        public struct YardPiece
        {
            public string Name;
            public PrefabRoot Prefab;
            public Vector2 At;
        }

        /// <summary>The patch that stands the pieces under <see cref="IslandYardRootName"/>.</summary>
        public static LayerPatch IslandYard(SceneYaml scene, IReadOnlyList<YardPiece> pieces) =>
            PrefabPieces(scene, pieces, IslandYardStep, IslandYardRootName);

        /// <summary>
        /// The patch that stands prefab pieces under one root of their own, for any step built the island yard's
        /// way (the island yard itself, the keel-up dory): the root, its transform, and an instance and a stripped
        /// transform per piece, with ids derived from the root's name and each piece's, so a re-run edits in place.
        /// </summary>
        public static LayerPatch PrefabPieces(SceneYaml scene, IReadOnlyList<YardPiece> pieces, string step, string rootName,
                                              bool standRooms = false)
        {
            if (pieces == null || pieces.Count == 0) throw new Refusal($"{step}: no pieces to place.");
            var root = scene.Docs.Any(d => d.ClassId == GameObjectClass && !d.Stripped && d.Field("m_Name") == rootName)
                ? scene.RootNamed(rootName) : null;
            if (root != null) RequireIdentity(scene.TransformOf(root), rootName);
            var owned = root == null ? new HashSet<long>() : scene.SubtreeOf(root.FileId);
            var ids = new IdAllocator(scene, owned);
            long Next(string name, string kind) => ids.Next(rootName + "/" + name + "/" + kind);
            long rootGo = Next("", "GameObject"), rootTr = Next("", "Transform");
            if (root != null && root.FileId != rootGo) throw new Refusal($"{step}: the root has unexpected ids.");

            var wanted = new List<Wanted>();
            var children = new List<long>();
            foreach (YardPiece p in pieces)
            {
                long pi = Next(p.Name, "PrefabInstance"), tr = Next(p.Name, "Transform");
                children.Add(tr);
                wanted.Add(Want(YardInstanceYaml(pi, rootTr, p), p.Name, "PrefabInstance"));
                wanted.Add(Want(YardStrippedYaml(tr, pi, p.Prefab), p.Name, "Transform (stripped)"));
                if (standRooms && p.Prefab.Interior != 0)
                    wanted.Add(Want(YardStrippedInteriorYaml(Next(p.Name, "BuildingInterior"), pi, p.Prefab), p.Name,
                                    "BuildingInterior (stripped)"));
            }
            wanted.Add(Want(GameObjectYaml(rootGo, rootName, new[] { rootTr }), rootName, "GameObject"));
            wanted.Add(Want(TransformYaml(rootTr, rootGo, Vector2.zero, children, 0), rootName, "Transform"));

            var patch = new LayerPatch(step, rootName, rootGo);
            var desired = new HashSet<long>(wanted.Select(w => w.FileId));
            foreach (var doc in scene.Docs.Where(d => owned.Contains(d.FileId) && !desired.Contains(d.FileId)))
                patch.Delete(doc, NameOfExisting(scene, doc));
            foreach (var want in wanted)
            {
                var doc = scene.Get(want.FileId);
                if (doc == null) { patch.Add(want.Text, want.Name); patch.Note(want.Owner, "added", want.Name); }
                else if (owned.Contains(doc.FileId)) patch.Edit(doc, want.Text, want.Name);
                else throw new Refusal($"{step}: {want.Name} would take an id another object holds.");
            }
            if (root == null)
            {
                var list = SceneRootsOf(scene);
                patch.Edit(list, WithRootListed(list.Text, rootTr), rootName + " joins SceneRoots");
            }
            return patch.Seal(scene);
        }

        /// <summary>The instance as the editor writes one dropped under a parent: its name and its root
        /// transform's records, nothing else overridden.</summary>
        static string YardInstanceYaml(long id, long parent, YardPiece p)
        {
            PrefabRoot prefab = p.Prefab;
            var records = new List<(long target, string path, string value)>
            {
                (prefab.GameObject, "m_Name", Plain(p.Name)),
                (prefab.Transform, "m_LocalPosition.x", F(p.At.x)),
                (prefab.Transform, "m_LocalPosition.y", F(p.At.y)),
                (prefab.Transform, "m_LocalPosition.z", "0"),
                (prefab.Transform, "m_LocalRotation.w", "1"),
                (prefab.Transform, "m_LocalRotation.x", "0"),
                (prefab.Transform, "m_LocalRotation.y", "0"),
                (prefab.Transform, "m_LocalRotation.z", "0"),
                (prefab.Transform, "m_LocalEulerAnglesHint.x", "0"),
                (prefab.Transform, "m_LocalEulerAnglesHint.y", "0"),
                (prefab.Transform, "m_LocalEulerAnglesHint.z", "0"),
            };
            var lines = new List<string>
            {
                $"--- !u!{Int(PrefabInstanceClass)} &{Id(id)}", "PrefabInstance:", "  m_ObjectHideFlags: 0", "  serializedVersion: 2",
                "  m_Modification:", "    serializedVersion: 3", $"    m_TransformParent: {{fileID: {Id(parent)}}}", "    m_Modifications:",
            };
            foreach (var r in records)
            {
                lines.Add($"    - target: {{fileID: {Id(r.target)}, guid: {prefab.Guid}, type: 3}}");
                lines.Add("      propertyPath: " + r.path);
                lines.Add("      value: " + r.value);
                lines.Add("      objectReference: {fileID: 0}");
            }
            lines.Add("    m_RemovedComponents: []");
            lines.Add("    m_RemovedGameObjects: []");
            lines.Add("    m_AddedGameObjects: []");
            lines.Add("    m_AddedComponents: []");
            lines.Add($"  m_SourcePrefab: {{fileID: 100100000, guid: {prefab.Guid}, type: 3}}");
            return string.Join("\n", lines);
        }

        static string YardStrippedYaml(long id, long instance, PrefabRoot prefab) => string.Join("\n",
            $"--- !u!{Int(TransformClass)} &{Id(id)} stripped",
            "Transform:",
            $"  m_CorrespondingSourceObject: {{fileID: {Id(prefab.Transform)}, guid: {prefab.Guid}, type: 3}}",
            $"  m_PrefabInstance: {{fileID: {Id(instance)}}}",
            "  m_PrefabAsset: {fileID: 0}");

        /// <summary>A room's stripped <see cref="BuildingInterior"/>, the doc a routine station's <c>Interior</c> points at.</summary>
        static string YardStrippedInteriorYaml(long id, long instance, PrefabRoot prefab) => string.Join("\n",
            $"--- !u!{Int(MonoBehaviourClass)} &{Id(id)} stripped",
            "MonoBehaviour:",
            $"  m_CorrespondingSourceObject: {{fileID: {Id(prefab.Interior)}, guid: {prefab.Guid}, type: 3}}",
            $"  m_PrefabInstance: {{fileID: {Id(instance)}}}",
            "  m_PrefabAsset: {fileID: 0}",
            "  m_GameObject: {fileID: 0}",
            "  m_Enabled: 1",
            "  m_EditorHideFlags: 0",
            "  m_Script: " + prefab.InteriorScript,
            "  m_Name: ",
            "  m_EditorClassIdentifier: HiddenHarbours.World::HiddenHarbours.World.BuildingInterior");

        /// <summary>A prefab file's root: the one GameObject whose Transform has no father.</summary>
        public static PrefabRoot ReadPrefabRoot(string path, string guid, string text)
        {
            SceneYaml prefab = SceneYaml.Parse(text);
            var roots = prefab.Docs.Where(d => d.ClassId == TransformClass && !d.Stripped && d.FieldRef("m_Father") == 0).ToList();
            if (roots.Count != 1) throw new Refusal($"{IslandYardStep}: {path} has {roots.Count} root transforms.");
            long rootGo = roots[0].FieldRef("m_GameObject");
            Doc interior = prefab.Docs.FirstOrDefault(d => d.ClassId == MonoBehaviourClass && !d.Stripped &&
                                                          d.FieldRef("m_GameObject") == rootGo &&
                                                          d.IsScript("HiddenHarbours.World.BuildingInterior"));
            return new PrefabRoot
            {
                Path = path, Guid = guid, GameObject = rootGo, Transform = roots[0].FileId,
                Interior = interior?.FileId ?? 0, InteriorScript = interior?.Field("m_Script"),
            };
        }

        /// <summary>St Peters' placed island-yard pieces: in this region, with a prefab, ordinal id order.</summary>
        public static List<IslandYardSiteDef> PlacedIslandYardSites() => PlacedSitesIn(IslandYardFolder, IslandYardStep);

        /// <summary>St Peters' placed sites under one folder (and its subfolders): in this region, with a prefab,
        /// ordinal id order.</summary>
        public static List<IslandYardSiteDef> PlacedSitesIn(string folder, string step)
        {
            var region = AssetDatabase.LoadAssetAtPath<RegionDef>(StPetersRegionPath)
                ?? throw new Refusal($"{step}: {StPetersRegionPath} is not an imported region.");
            var sites = new List<IslandYardSiteDef>();
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(IslandYardSiteDef), new[] { folder }))
            {
                var site = AssetDatabase.LoadAssetAtPath<IslandYardSiteDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (site == null || site.RegionId != region.Id) continue;
                if (site.Prefab == null) throw new Refusal($"{step}: {site.Id ?? site.name} has no prefab.");
                if (string.IsNullOrEmpty(site.ObjectName)) throw new Refusal($"{step}: {site.Id ?? site.name} has no scene name.");
                sites.Add(site);
            }
            sites.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            for (int i = 1; i < sites.Count; i++)
                if (sites[i].Id == sites[i - 1].Id || sites[i].ObjectName == sites[i - 1].ObjectName)
                    throw new Refusal($"{step}: {sites[i].Id} is authored twice.");
            return sites;
        }

        /// <summary>One line per piece, for the dry run and the log.</summary>
        public static string DescribeIslandYard(IEnumerable<IslandYardSiteDef> sites)
        {
            var sb = new StringBuilder();
            foreach (IslandYardSiteDef s in sites)
                sb.Append("\n  - ").Append(s.Id).Append(" '").Append(s.ObjectName).Append("' at (")
                  .Append(s.Position.x.ToString("0.##", CultureInfo.InvariantCulture)).Append(", ")
                  .Append(s.Position.y.ToString("0.##", CultureInfo.InvariantCulture)).Append("): ")
                  .Append(AssetDatabase.GetAssetPath(s.Prefab));
            return sb.ToString();
        }

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Write the Island Yard Patch (dry run)")]
        static void WriteIslandYardMenu() { try { RunIslandYard(false); } catch (Refusal r) { Debug.LogError(r.Message); } }

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Apply the Island Yard Patch to StPeters.unity")]
        static void ApplyIslandYardMenu()
        {
            if (!EditorUtility.DisplayDialog("Island yard", "Apply the island yard patch to the closed scene file?", "Apply", "Cancel")) return;
            try { RunIslandYard(true); } catch (Refusal r) { Debug.LogError(r.Message); }
        }

        /// <summary>The dry run for <c>-executeMethod</c>: prints the patch and the pieces, writes no scene.</summary>
        public static void DryRunIslandYardBatch() => IslandYardBatch(false);

        /// <summary>The apply for <c>-executeMethod</c>.</summary>
        public static void ApplyIslandYardBatch() => IslandYardBatch(true);

        static void IslandYardBatch(bool apply)
        {
            bool ok;
            try { RunIslandYard(apply); ok = true; }
            catch (Exception e) { Debug.LogError($"[{IslandYardStep}] FAILED: {e}"); ok = false; }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>The pieces as the patch takes them, from the site Defs and the prefab files.</summary>
        public static List<YardPiece> IslandYardPieces(IEnumerable<IslandYardSiteDef> sites)
        {
            var pieces = new List<YardPiece>();
            foreach (IslandYardSiteDef s in sites)
            {
                string path = AssetDatabase.GetAssetPath(s.Prefab);
                string guid = AssetDatabase.AssetPathToGUID(path);
                if (string.IsNullOrEmpty(guid)) throw new Refusal($"{IslandYardStep}: {s.Id} has no prefab guid.");
                pieces.Add(new YardPiece { Name = s.ObjectName, Prefab = ReadPrefabRoot(path, guid, File.ReadAllText(path)), At = s.Position });
            }
            return pieces;
        }

        public static LayerPatch RunIslandYard(bool apply)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (apply && string.Equals(SceneManager.GetSceneAt(i).path, ScenePath, StringComparison.Ordinal))
                    throw new Refusal("StPeters is open in the editor. Close it first: an open scene would overwrite the file on its next save.");

            List<IslandYardSiteDef> sites = PlacedIslandYardSites();
            List<YardPiece> pieces = IslandYardPieces(sites);
            string text = File.ReadAllText(ScenePath);
            LayerPatch patch = IslandYard(SceneYaml.Parse(text), pieces);
            Directory.CreateDirectory(PatchFolder);
            var utf8 = new UTF8Encoding(false);
            File.WriteAllText(Path.Combine(PatchFolder, patch.Step + ".patch.yaml"), patch.ToYaml(), utf8);
            string after = patch.ApplyTo(text);
            if (apply && after != text)
            {
                if (File.ReadAllText(ScenePath) != text) throw new Refusal($"{IslandYardStep}: the scene changed while planning.");
                File.WriteAllText(ScenePath, after, utf8);
            }
            Debug.Log($"[StPetersLayerRefresh] {(apply ? "applied to " + ScenePath : "dry run, nothing written to the scene")} " +
                      $"(patch in {PatchFolder}):\n{patch.Summary()}\n{IslandYardStep}: {sites.Count} pieces, " +
                      $"{(patch.IsEmpty ? "no change" : patch.Ops.Count + " operations")}{DescribeIslandYard(sites)}");
            return patch;
        }
    }
}
#endif
