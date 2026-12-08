#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Fishing;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The picking beds</b> (named step <see cref="PickingBedsStep"/>). One small host object,
    /// <see cref="PickingBedsRootName"/>, carrying a <see cref="PickingBedHost"/> that lists St Peters' placed
    /// bed Defs. The host stands each bed at runtime from its Def (position, marker art, tide height), so the
    /// scene gains three documents and never a bed; moving or retuning a bed is a Def edit, not a re-run.
    ///
    /// <para><b>Which beds.</b> Every <see cref="PickingBedDef"/> under <see cref="PickingBedsFolder"/> whose
    /// region is St Peters' (read from the region asset, never typed here) and which carries stand-in marker
    /// art (<see cref="PickingBedDef.HasMarker"/>). A bed without a marker would be an invisible work-site, so
    /// it is left out; that is how the two first-slice beds on the bar-head flats stay unplaced. Listed in
    /// ordinal id order, so the same content always writes the same text.</para>
    ///
    /// <para>Idempotent like its siblings: a second plan over an applied scene changes nothing. The dry run
    /// writes only the patch file under <see cref="PatchFolder"/> and prints the beds it would place.</para>
    /// </summary>
    public static partial class StPetersLayerRefresh
    {
        public const string PickingBedsStep = "PickingBeds";
        public const string PickingBedsRootName = "StPetersPickingBeds";
        public const string PickingBedsFolder = "Assets/_Project/Data/PickingBeds";
        public const string StPetersRegionPath = "Assets/_Project/Data/Regions/StPeters.asset";

        /// <summary>The patch that stands the bed host under <see cref="PickingBedsRootName"/>.</summary>
        public static LayerPatch PickingBeds(SceneYaml scene, ScriptRef hostScript, IReadOnlyList<ObjRef> beds)
        {
            if (beds == null || beds.Count == 0) throw new Refusal($"{PickingBedsStep}: no beds to place.");
            const string rootName = PickingBedsRootName;
            var root = scene.Docs.Any(d => d.ClassId == GameObjectClass && d.Field("m_Name") == rootName)
                ? scene.RootNamed(rootName) : null;
            var owned = root == null ? new HashSet<long>() : scene.SubtreeOf(root.FileId);
            var ids = new IdAllocator(scene, owned);
            long Next(string name, string kind) => ids.Next(rootName + "/" + name + "/" + kind);
            long rootGo = Next("", "GameObject"), rootTr = Next("", "Transform"), host = Next("", "PickingBedHost");
            if (root != null && root.FileId != rootGo) throw new Refusal($"{PickingBedsStep}: the root has unexpected ids.");

            var fields = new List<string> { "  _beds:" };
            fields.AddRange(beds.Select(b => "  - " + b.Yaml));
            var wanted = new List<Wanted>
            {
                Want(GameObjectYaml(rootGo, rootName, new[] { rootTr, host }), rootName, "GameObject"),
                Want(TransformYaml(rootTr, rootGo, Vector2.zero, new List<long>(), 0), rootName, "Transform"),
                Want(MonoBehaviourYaml(host, rootGo, hostScript, fields), rootName, "PickingBedHost"),
            };
            var patch = new LayerPatch(PickingBedsStep, rootName, rootGo);
            var desired = new HashSet<long>(wanted.Select(w => w.FileId));
            foreach (var doc in scene.Docs.Where(d => owned.Contains(d.FileId) && !desired.Contains(d.FileId)))
                patch.Delete(doc, NameOfExisting(scene, doc));
            foreach (var want in wanted)
            {
                var doc = scene.Get(want.FileId);
                if (doc == null) patch.Add(want.Text, want.Name);
                else patch.Edit(doc, want.Text, want.Name);
            }
            if (root == null)
            {
                var list = SceneRootsOf(scene);
                patch.Edit(list, WithRootListed(list.Text, rootTr), rootName + " joins SceneRoots");
            }
            return patch.Seal(scene);
        }

        /// <summary>St Peters' placed beds: in this region, with marker art, ordinal id order.</summary>
        public static List<PickingBedDef> PlacedPickingBeds()
        {
            var region = AssetDatabase.LoadAssetAtPath<RegionDef>(StPetersRegionPath)
                ?? throw new Refusal($"{PickingBedsStep}: {StPetersRegionPath} is not an imported region.");
            var beds = new List<PickingBedDef>();
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(PickingBedDef), new[] { PickingBedsFolder }))
            {
                var bed = AssetDatabase.LoadAssetAtPath<PickingBedDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (bed == null || bed.RegionId != region.Id || !bed.HasMarker) continue;
                if (!bed.HasValidTuning) throw new Refusal($"{PickingBedsStep}: {bed.Id ?? bed.name} has invalid tuning.");
                beds.Add(bed);
            }
            beds.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            for (int i = 1; i < beds.Count; i++)
                if (beds[i].Id == beds[i - 1].Id) throw new Refusal($"{PickingBedsStep}: {beds[i].Id} is authored twice.");
            return beds;
        }

        /// <summary>One line per bed, for the dry run and the log.</summary>
        public static string DescribePickingBeds(IEnumerable<PickingBedDef> beds)
        {
            var sb = new StringBuilder();
            foreach (PickingBedDef b in beds)
                sb.Append("\n  - ").Append(b.Id).Append(" at (")
                  .Append(b.Position.x.ToString("0.##", CultureInfo.InvariantCulture)).Append(", ")
                  .Append(b.Position.y.ToString("0.##", CultureInfo.InvariantCulture)).Append("): ")
                  .Append(b.Species != null ? b.Species.Id : "no species").Append(", ")
                  .Append(b.Capacity.ToString(CultureInfo.InvariantCulture)).Append(" shellfish, regrow ")
                  .Append(b.RegrowDays.ToString("0.##", CultureInfo.InvariantCulture)).Append(" days, bare below ")
                  .Append(b.UncoveredBelowMetres.ToString("0.##", CultureInfo.InvariantCulture)).Append(" m, marker ")
                  .Append(b.MarkerSprite != null ? b.MarkerSprite.name : "none");
            return sb.ToString();
        }

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Write the Picking Beds Patch (dry run)")]
        static void WritePickingBedsMenu() { try { RunPickingBeds(false); } catch (Refusal r) { Debug.LogError(r.Message); } }

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Apply the Picking Beds Patch to StPeters.unity")]
        static void ApplyPickingBedsMenu()
        {
            if (!EditorUtility.DisplayDialog("Picking beds", "Apply the picking beds patch to the closed scene file?", "Apply", "Cancel")) return;
            try { RunPickingBeds(true); } catch (Refusal r) { Debug.LogError(r.Message); }
        }

        /// <summary>The dry run for <c>-executeMethod</c>: prints the patch and the beds, writes no scene.</summary>
        public static void DryRunPickingBedsBatch() => PickingBedsBatch(false);

        /// <summary>The apply for <c>-executeMethod</c>.</summary>
        public static void ApplyPickingBedsBatch() => PickingBedsBatch(true);

        static void PickingBedsBatch(bool apply)
        {
            bool ok;
            try { RunPickingBeds(apply); ok = true; }
            catch (Exception e) { Debug.LogError($"[{PickingBedsStep}] FAILED: {e}"); ok = false; }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        public static LayerPatch RunPickingBeds(bool apply)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (apply && string.Equals(SceneManager.GetSceneAt(i).path, ScenePath, StringComparison.Ordinal))
                    throw new Refusal("StPeters is open in the editor. Close it first: an open scene would overwrite the file on its next save.");

            List<PickingBedDef> beds = PlacedPickingBeds();
            var refs = new List<ObjRef>();
            foreach (PickingBedDef bed in beds)
            {
                if (!AssetDatabase.TryGetGUIDAndLocalFileIdentifier(bed, out string guid, out long local))
                    throw new Refusal($"{PickingBedsStep}: {bed.Id} has no guid.");
                refs.Add(new ObjRef(local, guid, 2));
            }
            ScriptRef script = new EditorVillageLightAssets().ScriptFor(typeof(PickingBedHost));

            string text = File.ReadAllText(ScenePath);
            LayerPatch patch = PickingBeds(SceneYaml.Parse(text), script, refs);
            Directory.CreateDirectory(PatchFolder);
            var utf8 = new UTF8Encoding(false);
            File.WriteAllText(Path.Combine(PatchFolder, patch.Step + ".patch.yaml"), patch.ToYaml(), utf8);
            string after = patch.ApplyTo(text);
            if (apply && after != text)
            {
                if (File.ReadAllText(ScenePath) != text) throw new Refusal($"{PickingBedsStep}: the scene changed while planning.");
                File.WriteAllText(ScenePath, after, utf8);
            }
            Debug.Log($"[StPetersLayerRefresh] {(apply ? "applied to " + ScenePath : "dry run, nothing written to the scene")} " +
                      $"(patch in {PatchFolder}):\n{patch.Summary()}\n{PickingBedsStep}: {beds.Count} beds{DescribePickingBeds(beds)}");
            return patch;
        }
    }
}
#endif
