#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The keel-up dory</b> (named step <see cref="KeelUpDoryStep"/>): the dory turned bottom-up on two cribs in
    /// the Whelps cottage's yard, stood as ONE prefab instance under its own root <see cref="KeelUpDoryRootName"/>.
    /// Built the island yard's way (<see cref="PrefabPieces"/>): which prefab and where come from the
    /// <see cref="IslandYardSiteDef"/>s under <see cref="KeelUpDoryFolder"/> whose region is St Peters', and the
    /// scene gains the root, its transform, and an instance and a stripped transform for the dory.
    ///
    /// <para>Its own step and its own folder, apart from the island yard's: the island yard step plans nothing on
    /// the committed scene, and adding a site to its folder would change that. Idempotent like its siblings. The
    /// dry run writes only the patch file under <see cref="PatchFolder"/> (git-ignored) and prints where the dory
    /// would stand; it never writes the scene.</para>
    /// </summary>
    public static partial class StPetersLayerRefresh
    {
        public const string KeelUpDoryStep = "KeelUpDory";
        public const string KeelUpDoryRootName = "StPetersKeelUpDory";
        public const string KeelUpDoryFolder = "Assets/_Project/Data/Regions/StPetersKeelUpDory";

        /// <summary>St Peters' keel-up dory site(s): in this region, with a prefab, ordinal id order.</summary>
        public static List<IslandYardSiteDef> PlacedKeelUpDorySites() => PlacedSitesIn(KeelUpDoryFolder, KeelUpDoryStep);

        /// <summary>The patch over a scene's text, from the authored site(s). Reads; writes nothing.</summary>
        public static LayerPatch PlanKeelUpDory(string sceneText) =>
            PrefabPieces(SceneYaml.Parse(sceneText), IslandYardPieces(PlacedKeelUpDorySites()), KeelUpDoryStep, KeelUpDoryRootName);

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Write the Keel-up Dory Patch (dry run)")]
        static void WriteKeelUpDoryMenu() { try { RunKeelUpDory(false); } catch (Refusal r) { Debug.LogError(r.Message); } }

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Apply the Keel-up Dory Patch to StPeters.unity")]
        static void ApplyKeelUpDoryMenu()
        {
            if (!EditorUtility.DisplayDialog("Keel-up dory", "Apply the keel-up dory patch to the closed scene file?", "Apply", "Cancel")) return;
            try { RunKeelUpDory(true); } catch (Refusal r) { Debug.LogError(r.Message); }
        }

        /// <summary>The dry run for <c>-executeMethod</c>: prints the patch and the site, writes no scene.</summary>
        public static void DryRunKeelUpDoryBatch() => KeelUpDoryBatch(false);

        /// <summary>The apply for <c>-executeMethod</c>.</summary>
        public static void ApplyKeelUpDoryBatch() => KeelUpDoryBatch(true);

        static void KeelUpDoryBatch(bool apply)
        {
            bool ok;
            try { RunKeelUpDory(apply); ok = true; }
            catch (Exception e) { Debug.LogError($"[{KeelUpDoryStep}] FAILED: {e}"); ok = false; }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        public static LayerPatch RunKeelUpDory(bool apply)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (apply && string.Equals(SceneManager.GetSceneAt(i).path, ScenePath, StringComparison.Ordinal))
                    throw new Refusal("StPeters is open in the editor. Close it first: an open scene would overwrite the file on its next save.");

            List<IslandYardSiteDef> sites = PlacedKeelUpDorySites();
            string text = File.ReadAllText(ScenePath);
            LayerPatch patch = PlanKeelUpDory(text);
            Directory.CreateDirectory(PatchFolder);
            var utf8 = new UTF8Encoding(false);
            File.WriteAllText(Path.Combine(PatchFolder, patch.Step + ".patch.yaml"), patch.ToYaml(), utf8);
            string after = patch.ApplyTo(text);
            if (apply && after != text)
            {
                if (File.ReadAllText(ScenePath) != text) throw new Refusal($"{KeelUpDoryStep}: the scene changed while planning.");
                File.WriteAllText(ScenePath, after, utf8);
            }
            Debug.Log($"[StPetersLayerRefresh] {(apply ? "applied to " + ScenePath : "dry run, nothing written to the scene")} " +
                      $"(patch in {PatchFolder}):\n{patch.Summary()}\n{KeelUpDoryStep}: {sites.Count} pieces, " +
                      $"{(patch.IsEmpty ? "no change" : patch.Ops.Count + " operations")}{DescribeIslandYard(sites)}");
            return patch;
        }
    }
}
#endif
