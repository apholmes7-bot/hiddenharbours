#if UNITY_EDITOR
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// N1 step <see cref="NineMileCreekGroundSteps.WallsStep"/> on its own: the <c>CliffWalls</c> root written from the
    /// walls' Defs, the same planner the full refresh runs (<see cref="StPetersLayerRefresh.CliffWalls"/> under the step's
    /// name, cut at <see cref="NineMileCreekCliffWalls.ChunkToeSpanMetres"/>), so a change to the walls' Defs can be
    /// planned and applied without planning every other step. Idempotent: planned on its own output, it is empty.
    /// The dry run writes the patch and its summary under <see cref="DryRunFolder"/> and leaves the scene alone.
    /// </summary>
    public static class NineMileCreekWallsStep
    {
        public const string DryRunFolder = "Evidence~/nmc-banked-walls/dry-run";

        [MenuItem("Hidden Harbours/Nine Mile Creek Layers/Walls step only (dry run)")]
        public static void DryRun() => Run(false);
        [MenuItem("Hidden Harbours/Nine Mile Creek Layers/Walls step only (apply)")]
        public static void Apply() => Run(true);

        public static void Run(bool apply)
        {
            if (apply)
                for (int i = 0; i < SceneManager.sceneCount; i++)
                    if (SceneManager.GetSceneAt(i).path == NineMileCreekLayerRefresh.ScenePath)
                        throw new Refusal("NineMileCreek is open. Close it before applying text patches.");
            string before = File.ReadAllText(NineMileCreekLayerRefresh.ScenePath);
            SceneYaml scene = SceneYaml.Parse(before);
            LayerPatch patch = CliffWalls(scene, NineMileCreekCliffWalls.LoadDefs(), NineMileCreekCliffWalls.ChunkToeSpanMetres,
                                          NineMileCreekGroundSteps.WallsStep);
            string after = patch.Apply(scene).Render();
            var utf8 = new UTF8Encoding(false);
            Directory.CreateDirectory(DryRunFolder);
            File.WriteAllText(Path.Combine(DryRunFolder, NineMileCreekGroundSteps.PatchFileName(patch)), patch.ToYaml(), utf8);
            string again = CliffWalls(SceneYaml.Parse(after), NineMileCreekCliffWalls.LoadDefs(),
                                      NineMileCreekCliffWalls.ChunkToeSpanMetres, NineMileCreekGroundSteps.WallsStep).Apply(SceneYaml.Parse(after)).Render();
            string summary = patch.Summary() + $"\nchanged: {before != after}; planned again on its own output, the step is " +
                             (again == after ? "empty" : "NOT empty");
            File.WriteAllText(Path.Combine(DryRunFolder, "summary.txt"), summary + "\n", utf8);
            if (apply && before != after) File.WriteAllText(NineMileCreekLayerRefresh.ScenePath, after, utf8);
            Debug.Log($"[NineMileCreekWallsStep] {(apply ? "Applied" : "Dry run")}:\n{summary}");
            if (Application.isBatchMode) EditorApplication.Exit(again == after ? 0 : 1);
        }
    }
}
#endif
