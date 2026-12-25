#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// The step that draws the player's dory from sea level in the committed St Peters scene: one field on her
    /// <c>HullTideRide</c>, <c>_bakedWaterlineElevation</c>, set to
    /// <see cref="StPetersBuilder.DoryPictureDatumElevation"/>.
    ///
    /// <para>The field is written by the dock step's own <see cref="LandingDory"/>, so the two cannot disagree. This
    /// step runs that patch alone and refuses it when it would touch anything but that one component: her berth, her
    /// sorting and the rest of the landing are not this step's to change.</para>
    /// </summary>
    public static partial class StPetersLayerRefresh
    {
        public const string DoryPictureStep = "landing-dory";

        /// <summary>The one-field patch. Reads; writes nothing. Empty once applied.</summary>
        public static LayerPatch PlanDoryPicture(SceneYaml scene)
        {
            LayerPatch patch = LandingDory(scene);
            if (patch.Ops.Count == 0) return patch;
            Doc ride = DockComponent(scene, scene.RootNamed("Dory"), "HullTideRide");
            string wanted = SetField(ride.Text, "_bakedWaterlineElevation", F(StPetersBuilder.DoryPictureDatumElevation));
            Doc after = patch.Apply(scene).Require(ride.FileId, "the dory's tide ride");
            if (patch.Ops.Count != 1 || patch.Ops[0].FileId != ride.FileId || after.Text != wanted)
                throw new Refusal($"{DoryPictureStep}: more than her picture datum would change: " +
                                  string.Join(", ", patch.Ops.Select(o => o.Kind + " " + o.Name)));
            return patch;
        }

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Write the Dory Picture Patch (dry run)")]
        static void WriteDoryPictureMenu() { try { RunDoryPicture(false); } catch (Refusal r) { Debug.LogError(r.Message); } }

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Apply the Dory Picture Patch to StPeters.unity")]
        static void ApplyDoryPictureMenu()
        {
            if (!EditorUtility.DisplayDialog("Dory picture", "Draw the dory from sea level in the closed scene file?", "Apply", "Cancel")) return;
            try { RunDoryPicture(true); } catch (Refusal r) { Debug.LogError(r.Message); }
        }

        /// <summary>The dry run for <c>-executeMethod</c>: prints the patch, writes no scene.</summary>
        public static void DryRunDoryPictureBatch() => DoryPictureBatch(false);

        /// <summary>The apply for <c>-executeMethod</c>.</summary>
        public static void ApplyDoryPictureBatch() => DoryPictureBatch(true);

        static void DoryPictureBatch(bool apply)
        {
            bool ok;
            try { RunDoryPicture(apply); ok = true; }
            catch (Exception e) { Debug.LogError($"[{DoryPictureStep}] FAILED: {e}"); ok = false; }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        public static LayerPatch RunDoryPicture(bool apply)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (apply && string.Equals(SceneManager.GetSceneAt(i).path, ScenePath, StringComparison.Ordinal))
                    throw new Refusal("StPeters is open in the editor. Close it first: an open scene would overwrite the file on its next save.");

            string text = File.ReadAllText(ScenePath);
            LayerPatch patch = PlanDoryPicture(SceneYaml.Parse(text));
            Directory.CreateDirectory(PatchFolder);
            var utf8 = new UTF8Encoding(false);
            File.WriteAllText(Path.Combine(PatchFolder, patch.Step + ".patch.yaml"), patch.ToYaml(), utf8);
            string after = patch.ApplyTo(text);
            if (!PlanDoryPicture(SceneYaml.Parse(after)).IsEmpty)
                throw new Refusal($"{DoryPictureStep}: a second plan still changes documents.");
            if (apply && after != text)
            {
                if (File.ReadAllText(ScenePath) != text) throw new Refusal($"{DoryPictureStep}: the scene changed while planning.");
                File.WriteAllText(ScenePath, after, utf8);
            }
            Debug.Log($"[StPetersLayerRefresh] {(apply ? "applied to " + ScenePath : "dry run, nothing written to the scene")} " +
                      $"(patch in {PatchFolder}):\n{patch.Summary()}\n{DoryPictureStep}: " +
                      $"{(patch.IsEmpty ? "no change" : patch.Ops.Count + " operations")}");
            return patch;
        }
    }
}
#endif
