#if UNITY_EDITOR
using System;
using System.Collections.Generic;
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
    /// <b>St Peters' night lamps, and nothing else.</b> Writes the village's lamps from their records and the
    /// pier's lanterns from the wharf's own list, on the scene text. It refuses to run if either would touch
    /// anything outside its own root, so no building, path or prop can move with a lamp.
    /// </summary>
    public static partial class StPetersLayerRefresh
    {
        const string NightLampsStep = "stp-night-lamps";

        public static List<LayerPatch> PlanNightLamps(SceneYaml scene)
        {
            var plan = StPetersVillageYards.Read<VillagePlanDef>("village_plan.st_peters");
            var village = VillageLights(scene, plan.LightIds.Select(StPetersVillageYards.Read<LightPostDef>).ToArray(),
                new EditorVillageLightAssets());
            StayUnder(village, scene, scene.RootNamed(StPetersVillageLights.RootName));
            scene = village.Apply(scene);
            var pier = LandingDock(scene);
            StayUnder(pier, scene, scene.ChildNamed(scene.TransformOf(scene.RootNamed(StPetersWharf.RootName)), "Lamps"));
            return new List<LayerPatch> { village, pier };
        }

        static void StayUnder(LayerPatch patch, SceneYaml before, Doc root)
        {
            var own = before.SubtreeOf(root.FileId);
            own.UnionWith(patch.Apply(before).SubtreeOf(root.FileId));
            foreach (var op in patch.Ops)
                if (!own.Contains(op.FileId))
                    throw new Refusal(NightLampsStep + ": would change something that is no lamp: " + op.Kind + " " + op.Name);
        }

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Apply Night Lamps")]
        static void ApplyNightLampsMenu()
        {
            if (EditorUtility.DisplayDialog("Night lamps", "Write the lamps to the closed scene file?", "Apply", "Cancel")) RunNightLamps();
        }

        public static void ApplyNightLampsBatch()
        {
            try { RunNightLamps(); }
            catch (Exception exception) { Debug.LogException(exception); EditorApplication.Exit(1); }
        }

        static void RunNightLamps()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).path == ScenePath) throw new Refusal("Close StPeters before writing its lamps.");
            var scene = SceneYaml.Parse(File.ReadAllText(ScenePath));
            foreach (var patch in PlanNightLamps(scene))
            {
                Debug.Log("[" + NightLampsStep + "] " + patch.Summary());
                scene = patch.Apply(scene);
            }
            File.WriteAllText(ScenePath, scene.Render(), new UTF8Encoding(false));
            if (PlanNightLamps(scene).Any(p => !p.IsEmpty)) throw new Refusal(NightLampsStep + ": a second plan is not empty.");
            Debug.Log("[" + NightLampsStep + "] APPLIED; a second plan is empty.");
        }
    }
}
#endif
