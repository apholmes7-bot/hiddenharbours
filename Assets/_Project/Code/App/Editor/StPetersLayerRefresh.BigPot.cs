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
    /// <b>The Big Pot's scene step</b>: one prefab instance under a root of its own in the closed StPeters.unity, placed
    /// by its <see cref="IslandYardSiteDef"/> in <see cref="BigPotFolder"/>. Everything else about the shop lives in the
    /// prefab (<see cref="StPetersBigPot"/>). A second plan is empty and byte-identical.
    /// </summary>
    public static partial class StPetersLayerRefresh
    {
        public const string BigPotStep = "BigPot";
        public const string BigPotRootName = "StPetersBigPot";
        public const string BigPotFolder = "Assets/_Project/Data/Regions/StPetersBigPot";

        public static List<IslandYardSiteDef> PlacedBigPotSites() => PlacedSitesIn(BigPotFolder, BigPotStep);

        public static LayerPatch PlanBigPot(string sceneText) =>
            PrefabPieces(SceneYaml.Parse(sceneText), IslandYardPieces(PlacedBigPotSites()), BigPotStep, BigPotRootName, standRooms: true);

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Write the Big Pot Patch (dry run)")]
        static void WriteBigPotMenu() { try { RunBigPot(false); } catch (Refusal r) { Debug.LogError(r.Message); } }

        /// <summary>The oak that stood before the shop's front, where it was planted and where it stands now, 3.5 m west,
        /// so that the front, the door and the walk are seen (approved 2026-12-31).</summary>
        public const string BigPotOakName = "RedOak_1";
        public static readonly Vector2 BigPotOakPlanted = new Vector2(66.42915f, -8.200993f),
                                       BigPotOakStands = new Vector2(62.92915f, -8.200993f);

        public static LayerPatch PlanBigPotOak(SceneYaml scene)
        {
            Doc woods = scene.TransformOf(scene.RootNamed("IslandWoods"));
            Doc oak = woods.FieldRefs("m_Children").Select(scene.Get)
                .Where(t => !t.Stripped && scene.Get(t.FieldRef("m_GameObject")).Field("m_Name") == BigPotOakName)
                .Single(t =>
                {
                    Vector2 p = ParseVec3(t.Field("m_LocalPosition"));
                    return Vector2.Distance(p, BigPotOakPlanted) < .001f || Vector2.Distance(p, BigPotOakStands) < .001f;
                });
            var patch = new LayerPatch("BigPotOak", "IslandWoods", woods.FieldRef("m_GameObject"));
            patch.Edit(oak, SetField(oak.Text, "m_LocalPosition", Vec3Yaml(BigPotOakStands.x, BigPotOakStands.y, 0)), "Clear the view of The Big Pot's front");
            return patch.Seal(scene);
        }

        /// <summary>The oak out of the front's view, and the road's lamps where their records have them.</summary>
        public static string RunBigPotFront()
        {
            var scene = SceneYaml.Parse(File.ReadAllText(ScenePath));
            var report = new StringBuilder();
            void Lay(LayerPatch patch)
            {
                report.Append(patch.Summary()).Append('\n');
                scene = patch.Apply(scene);
            }
            Lay(PlanBigPotOak(scene));
            foreach (LayerPatch lamps in PlanNightLamps(scene)) Lay(lamps);
            if (!PlanBigPotOak(scene).IsEmpty || PlanNightLamps(scene).Any(p => !p.IsEmpty)) throw new Refusal("The Big Pot's front: a second plan is not empty.");
            File.WriteAllText(ScenePath, scene.Render(), new UTF8Encoding(false));
            return report.ToString();
        }

        public static string RunBigPot(bool apply)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (apply && string.Equals(SceneManager.GetSceneAt(i).path, ScenePath, StringComparison.Ordinal))
                    throw new Refusal("StPeters is open in the editor. Close it first: an open scene would overwrite the file on its next save.");
            string text = File.ReadAllText(ScenePath);
            LayerPatch patch = PlanBigPot(text);
            Directory.CreateDirectory(PatchFolder);
            var utf8 = new UTF8Encoding(false);
            File.WriteAllText(Path.Combine(PatchFolder, patch.Step + ".patch.yaml"), patch.ToYaml(), utf8);
            string placed = patch.ApplyTo(text);
            LayerPatch routines = PlanBigPotRoutines(placed);
            string after = routines.ApplyTo(placed);
            LayerPatch again = PlanBigPot(after), againRoutines = PlanBigPotRoutines(after);
            if (!again.IsEmpty || again.ApplyTo(after) != after) throw new Refusal($"{BigPotStep}: a second apply is not byte-identical.");
            if (!againRoutines.IsEmpty || againRoutines.ApplyTo(after) != after) throw new Refusal($"{BigPotRoutinesStep}: a second apply is not byte-identical.");
            if (apply && after != text) File.WriteAllText(ScenePath, after, utf8);
            string report = $"{BigPotStep} {(apply ? "applied" : "dry run")}: {(patch.IsEmpty && routines.IsEmpty ? "no change" : patch.Ops.Count + routines.Ops.Count + " operations")}, " +
                            $"{after.Length - text.Length} characters added\n" + string.Concat(patch.Ops.Concat(routines.Ops).Select(o => "  " + o.Kind + " " + o.Name + "\n"));
            Debug.Log("[StPetersLayerRefresh] " + report);
            return report;
        }
    }
}
#endif
