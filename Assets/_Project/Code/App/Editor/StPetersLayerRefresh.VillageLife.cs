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
    /// <b>The village's evening life</b> (named step <see cref="VillageLifeStep"/>): the scene half of the fixes the
    /// dusk promo clip asked for. Each part is planned against the committed scene text and sealed; the run applies
    /// them one after another and proves a second plan of every part is empty, so applying twice gives a byte-identical
    /// scene. The dry run writes each part's patch to <see cref="PatchFolder"/> and changes nothing.
    ///
    /// <para>Parts, in order:</para>
    /// <list type="number">
    /// <item><b>store-machines</b> — the quad, trike and enduro move off the shop's doorstep to the side lot down its
    /// east gable (<see cref="StPetersMachines.StandFor"/>), noses out. Position and heading only: each stays the same
    /// object with the same drivable <c>ParkedVehicle</c>, and none of them has a deed, so nothing saved moves.</item>
    /// <item><b>routine-lanes</b> — the lane tree as <see cref="StPetersRoutines.BuildLaneTable"/> lays it: the tavern's
    /// junction gains its bend in along the door yard (clear of the kegs, crate and bench), and the flats hang off the
    /// tavern, so nobody off the flats walks past its door to the green and back.</item>
    /// <item><b>tavern-seats</b> — the tavern's seat rows with their way across the barroom by the aisle.</item>
    /// </list>
    /// </summary>
    public static partial class StPetersLayerRefresh
    {
        public const string VillageLifeStep = "village-life";

        /// <summary>One named part of the step: its name and its planner (scene in, sealed patches out).</summary>
        static readonly (string Part, Func<SceneYaml, IEnumerable<LayerPatch>> Plan)[] VillageLifeParts =
        {
            ("store-machines", VillageLifeMachines),
            ("routine-lanes", s => new[] { VillageLifeLanes(s) }),
            ("tavern-seats", s => new[] { VillageLifeTavernSeats(s) }),
        };

        /// <summary>The lanes' part: the whole lane tree as <see cref="StPetersRoutines.BuildLaneTable"/> now lays it —
        /// the tavern's junction with its bend in along the door yard, and the flats hung off the tavern rather than
        /// the green. Node names and order are unchanged (refused if they are not), so every station keeps its node.</summary>
        public static LayerPatch VillageLifeLanes(SceneYaml scene)
        {
            Doc root = scene.RootNamed(StPetersRoutines.RootName);
            Doc rootTr = scene.TransformOf(root);
            Doc laneGo = scene.ChildNamed(rootTr, RoutineLanes.ObjectName);
            Doc lanes = scene.ComponentsOf(laneGo).Single(d => d.IsScript(typeof(RoutineLanes).FullName));
            StPetersRoutines.LaneTable table = StPetersRoutines.BuildLaneTable();
            List<string> names = WallFieldBlock(lanes.Text, "_nodeNames").Split('\n').Skip(1).Select(l => l.Substring(4)).ToList();
            if (!names.SequenceEqual(table.Names))
                throw new Refusal($"{VillageLifeStep}: the scene's lane nodes ({string.Join(", ", names)}) are not the table's ({string.Join(", ", table.Names)}).");
            var patch = new LayerPatch(VillageLifeStep, StPetersRoutines.RootName, root.FileId);
            string l = DockVectorArray(lanes.Text, "_nodePositions", table.Positions);
            l = DockVectorArray(l, "_via", table.Via);
            l = SetField(l, "_nodeParents", Hex(table.Parents));
            l = SetField(l, "_viaStart", Hex(table.ViaStart));
            l = SetField(l, "_viaCount", Hex(table.ViaCount));
            patch.Edit(lanes, l, "RoutineLanes: the tavern's approach bend, the flats off the tavern");
            return patch.Seal(scene);
        }

        /// <summary>The tavern seats' part: the tavern's own routine planner (<see cref="PlanTavernRoutines"/>), whose
        /// ground-floor rows now carry their way across the barroom (<see cref="StPetersTavern.InsideWayOffsets"/>).</summary>
        public static LayerPatch VillageLifeTavernSeats(SceneYaml scene)
        {
            var facts = TavernPrefabFacts.Read(Directory.GetCurrentDirectory(), StPetersTavern.PrefabPath);
            long interior = TavernInteriorId(scene, facts, StPetersTavern.BuildingName);
            return PlanTavernRoutines(scene, interior, StPetersTavern.Rows(StPetersTavern.Site), StPetersRoutines.LaneTavern,
                                      StPetersTavern.Dooryard, StPetersRoutines.LaneGreen);
        }

        /// <summary>The machines' part: where <see cref="StPetersMachines"/> now says each stands, and its heading.</summary>
        public static IEnumerable<LayerPatch> VillageLifeMachines(SceneYaml scene)
        {
            List<float> beams = StPetersMachines.Beams();
            if (beams.Count != StPetersMachines.Row.Count) throw new Refusal($"{VillageLifeStep}: all three machine defs are needed.");
            var stands = Enumerable.Range(0, beams.Count).Select(i => StPetersMachines.StandFor(i, beams)).ToArray();
            return VillageMachines(scene, stands, StPetersMachines.Heading);
        }

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Write the Village Life Patch (dry run)")]
        static void WriteVillageLifeMenu() { try { RunVillageLife(false); } catch (Refusal r) { Debug.LogError(r.Message); } }

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Apply the Village Life Patch to StPeters.unity")]
        static void ApplyVillageLifeMenu()
        {
            if (!EditorUtility.DisplayDialog("Village life", "Apply the village life patch (store machines, tavern ways) to the closed scene file?", "Apply", "Cancel")) return;
            try { RunVillageLife(true); } catch (Refusal r) { Debug.LogError(r.Message); }
        }

        /// <summary>The dry run for <c>-executeMethod</c>: prints every part's plan, writes no scene.
        /// <c>-villageLifeResult &lt;file&gt;</c> receives the report.</summary>
        public static void DryRunVillageLifeBatch() => VillageLifeBatch(false);

        /// <summary>The apply for <c>-executeMethod</c>.</summary>
        public static void ApplyVillageLifeBatch() => VillageLifeBatch(true);

        static void VillageLifeBatch(bool apply)
        {
            bool ok;
            string report;
            try { report = RunVillageLife(apply); ok = true; }
            catch (Exception e) { report = $"[{VillageLifeStep}] FAILED: {e}"; Debug.LogError(report); ok = false; }
            string[] args = System.Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-villageLifeResult");
            if (at >= 0 && at + 1 < args.Length) File.WriteAllText(args[at + 1], report + (ok ? "\nDONE\n" : "\nFAILED\n"));
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>Plans every part on the scene text, in order, each on the text the previous part left. Pure: reads
        /// and returns text, writes nothing. <paramref name="report"/> gets one block per part.</summary>
        public static string PlanVillageLife(string text, StringBuilder report, bool writePatches)
        {
            var utf8 = new UTF8Encoding(false);
            foreach ((string part, Func<SceneYaml, IEnumerable<LayerPatch>> plan) in VillageLifeParts)
            {
                int n = 0;
                foreach (LayerPatch p in plan(SceneYaml.Parse(text)).ToList())
                {
                    if (writePatches && !p.IsEmpty)
                    {
                        Directory.CreateDirectory(PatchFolder);
                        File.WriteAllText(Path.Combine(PatchFolder, $"{VillageLifeStep}.{part}.{n}.patch.yaml"), p.ToYaml(), utf8);
                    }
                    report?.Append($"{VillageLifeStep}/{part}[{n}]: {(p.IsEmpty ? "no change" : p.Ops.Count + " operations")}\n")
                           .Append(string.Concat(p.Ops.Select(o => "  " + o.Kind + " " + o.Name + "\n")));
                    text = p.ApplyTo(text);
                    n++;
                }
            }
            return text;
        }

        /// <summary>True when no part would change <paramref name="text"/> — the committed scene is the planned one.</summary>
        public static bool VillageLifeIsSettled(string text)
        {
            foreach ((string _, Func<SceneYaml, IEnumerable<LayerPatch>> plan) in VillageLifeParts)
                if (plan(SceneYaml.Parse(text)).Any(p => !p.IsEmpty)) return false;
            return true;
        }

        /// <summary>The whole step. Apply writes the scene only if a part changes it, and proves a second plan is empty
        /// and byte-identical before writing.</summary>
        public static string RunVillageLife(bool apply)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (apply && string.Equals(SceneManager.GetSceneAt(i).path, ScenePath, StringComparison.Ordinal))
                    throw new Refusal("StPeters is open in the editor. Close it first: an open scene would overwrite the file on its next save.");
            var sb = new StringBuilder();
            string text = File.ReadAllText(ScenePath);
            long before = new FileInfo(ScenePath).Length;
            sb.Append($"{(apply ? "APPLY" : "DRY RUN")} {ScenePath} {before} bytes\n");
            string after = PlanVillageLife(text, sb, writePatches: true);
            if (!VillageLifeIsSettled(after)) throw new Refusal($"{VillageLifeStep}: a second plan still changes documents.");
            if (PlanVillageLife(after, null, writePatches: false) != after) throw new Refusal($"{VillageLifeStep}: a second apply is not byte-identical.");
            sb.Append(DescribeVillageLife());
            if (apply && after != text) File.WriteAllText(ScenePath, after, new UTF8Encoding(false));
            sb.Append($"scene {before} -> {new FileInfo(ScenePath).Length} bytes{(apply ? "" : " (dry run: unchanged)")}\n");
            Debug.Log("[StPetersLayerRefresh] village life\n" + sb);
            return sb.ToString();
        }

        /// <summary>The dry run's facts: where each machine will stand.</summary>
        public static string DescribeVillageLife()
        {
            var sb = new StringBuilder();
            List<float> beams = StPetersMachines.Beams();
            Vector4 hull = StPetersMachines.StoreHull;
            sb.Append($"  store hull x {F(hull.x)}..{F(hull.z)}, y {F(hull.y)}..{F(hull.w)}; machines nose {StPetersMachines.Forward}\n");
            for (int i = 0; i < beams.Count; i++)
            {
                Vector2 p = StPetersMachines.StandFor(i, beams);
                sb.Append($"  {StPetersMachines.Row[i].Name}: ({F(p.x)}, {F(p.y)}), beam {F(beams[i])} m\n");
            }
            return sb.ToString();
        }
    }
}
#endif
