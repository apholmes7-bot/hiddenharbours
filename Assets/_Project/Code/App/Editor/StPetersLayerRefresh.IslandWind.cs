#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The island's wind</b> (named step <see cref="IslandWindStep"/>): joins <c>Wind_StPeters.asset</c> to the
    /// committed scene's <see cref="EnvironmentService"/>, one field and nothing else. The scene's own inline wind
    /// (5.7 m/s at most) stays where it is: it is what still blows in the other regions this service is carried to,
    /// because the asset names St Peters as the one region it blows in (<see cref="WindProfileDef.OnlyInRegionId"/>).
    ///
    /// <para><see cref="StPetersBuilder"/> joins the same asset, so a rebuild would not undo this. Idempotent like
    /// its siblings: on the committed scene it plans nothing.</para>
    /// </summary>
    public static partial class StPetersLayerRefresh
    {
        public const string IslandWindStep = "IslandWind";
        public const string WindAssetPath = "Assets/_Project/Data/Wind/Wind_StPeters.asset";
        public const string WindField = "_windProfileAsset";
        const string ServicesRootName = "GameRoot";

        /// <summary>How the scene writes the reference to the island's wind.</summary>
        public static string IslandWindReference()
        {
            if (AssetDatabase.LoadAssetAtPath<WindProfileDef>(WindAssetPath) == null)
                throw new Refusal($"{IslandWindStep}: no wind at {WindAssetPath}.");
            return $"{{fileID: 11400000, guid: {AssetDatabase.AssetPathToGUID(WindAssetPath)}, type: 2}}";
        }

        /// <summary>The patch over a scene's text. Reads; writes nothing.</summary>
        public static LayerPatch PlanIslandWind(string sceneText)
        {
            SceneYaml scene = SceneYaml.Parse(sceneText);
            Doc root = scene.RootNamed(ServicesRootName);
            Doc env = scene.ComponentsOf(root).Single(d => d.IsScript(typeof(EnvironmentService).FullName));
            string value = IslandWindReference();
            string after = env.Field(WindField) != null
                ? SetField(env.Text, WindField, value)
                : InsertBefore(env.Text, "_channelAxis", WindField, value);

            var patch = new LayerPatch(IslandWindStep, ServicesRootName, root.FileId);
            patch.Edit(env, after, "the environment service's wind");
            return patch.Seal(scene);
        }

        /// <summary>Write a field the scene does not state yet on its own line, where Unity will write it: just
        /// before the field declared after it.</summary>
        static string InsertBefore(string docText, string nextKey, string key, string value)
        {
            var lines = docText.Split('\n').ToList();
            int at = lines.FindIndex(l => l.StartsWith("  " + nextKey + ":", StringComparison.Ordinal));
            if (at < 0) throw new Refusal($"no '{nextKey}' in {lines[0]}.");
            lines.Insert(at, "  " + key + ": " + value);
            return string.Join("\n", lines);
        }

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Write the Island Wind Patch (dry run)")]
        static void WriteIslandWindMenu() { try { RunIslandWind(false); } catch (Refusal r) { Debug.LogError(r.Message); } }

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Apply the Island Wind Patch to StPeters.unity")]
        static void ApplyIslandWindMenu()
        {
            if (!EditorUtility.DisplayDialog("Island wind", "Join the island's wind to the closed scene file?", "Apply", "Cancel")) return;
            try { RunIslandWind(true); } catch (Refusal r) { Debug.LogError(r.Message); }
        }

        /// <summary>The dry run for <c>-executeMethod</c>: prints the patch, writes no scene.</summary>
        public static void DryRunIslandWindBatch() => IslandWindBatch(false);

        /// <summary>The apply for <c>-executeMethod</c>.</summary>
        public static void ApplyIslandWindBatch() => IslandWindBatch(true);

        static void IslandWindBatch(bool apply)
        {
            bool ok;
            try { RunIslandWind(apply); ok = true; }
            catch (Exception e) { Debug.LogError($"[{IslandWindStep}] FAILED: {e}"); ok = false; }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        public static LayerPatch RunIslandWind(bool apply)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (apply && string.Equals(SceneManager.GetSceneAt(i).path, ScenePath, StringComparison.Ordinal))
                    throw new Refusal("StPeters is open in the editor. Close it first: an open scene would overwrite the file on its next save.");

            string text = File.ReadAllText(ScenePath);
            LayerPatch patch = PlanIslandWind(text);
            Directory.CreateDirectory(PatchFolder);
            var utf8 = new UTF8Encoding(false);
            File.WriteAllText(Path.Combine(PatchFolder, patch.Step + ".patch.yaml"), patch.ToYaml(), utf8);
            string after = patch.ApplyTo(text);
            if (apply && after != text)
            {
                if (File.ReadAllText(ScenePath) != text) throw new Refusal($"{IslandWindStep}: the scene changed while planning.");
                File.WriteAllText(ScenePath, after, utf8);
            }
            Debug.Log($"[StPetersLayerRefresh] {(apply ? "applied to " + ScenePath : "dry run, nothing written to the scene")} " +
                      $"(patch in {PatchFolder}):\n{patch.Summary()}\n{IslandWindStep}: " +
                      $"{(patch.IsEmpty ? "no change" : patch.Ops.Count + " operations")}");
            return patch;
        }
    }
}
#endif