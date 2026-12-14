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
    /// <b>The tavern keeper's hearth station</b>: while the bar is open he goes across the barroom now and then to
    /// tend the fire on its west wall, and comes back (his routine, Data/Routines). ONE named step, the smallest
    /// patch that stands it: the island's <see cref="RoutineStations"/> gains the hearth's row
    /// (<see cref="StPetersRoutines.StationTavernHearth"/>), and the keeper's own row gains its way out from behind
    /// the bar (<see cref="StPetersTavern.InsideWayOffsets"/>), so the walk between the two crosses the room and
    /// not the counter. The rows are the ones every tavern step writes (<see cref="PlanTavernRoutines"/>), so a
    /// later tavern or village-life run finds them already as it would write them.
    ///
    /// <para>Refuses to write anything else: any other station row, or the lane table, coming out different is a
    /// scene that has drifted from the tavern's own steps, and that is not this step's to settle. A second plan on
    /// the patched scene is empty.</para>
    /// </summary>
    public static partial class StPetersLayerRefresh
    {
        public const string TavernHearthStep = "TavernHearth";

        /// <summary>The only station rows this step may add or change.</summary>
        public static readonly string[] TavernHearthRowIds =
            { StPetersRoutines.StationTavernHearth, StPetersRoutines.StationTavernKeeper };

        /// <summary>Plan the hearth's row and the keeper's way on <paramref name="scene"/>, from the tavern's rows
        /// (<see cref="StPetersTavern.Rows(Vector2)"/>, which already hold both). Pure on the text.</summary>
        public static LayerPatch PlanTavernHearth(SceneYaml scene, long interior, IReadOnlyList<TavernStationRow> rows)
        {
            if (rows.All(r => r.Id != StPetersRoutines.StationTavernHearth))
                throw new Refusal($"{TavernHearthStep}: the tavern's rows have no {StPetersRoutines.StationTavernHearth}.");
            LayerPatch all = PlanTavernRoutines(scene, interior, rows, StPetersRoutines.LaneTavern, StPetersTavern.Dooryard,
                                                StPetersRoutines.LaneGreen);
            SceneYaml after = all.Apply(scene);

            Doc root = scene.RootNamed(StPetersRoutines.RootName);
            Doc rootTr = scene.TransformOf(root);
            Doc stationsBefore = StationsDoc(scene, rootTr);
            Doc stationsAfter = after.Require(stationsBefore.FileId, "the stations after the plan");
            Doc lanesBefore = LanesDoc(scene, rootTr);
            if (after.Require(lanesBefore.FileId, "the lanes after the plan").Text != lanesBefore.Text)
                throw new Refusal($"{TavernHearthStep}: the tavern's lane junction would change too. The scene's lanes " +
                                  "have drifted from the tavern's own steps; run those, not this.");
            foreach (Op op in all.Ops)
                if (op.FileId != stationsBefore.FileId && op.FileId != lanesBefore.FileId)
                    throw new Refusal($"{TavernHearthStep}: the plan touches {op.Name} (&{op.FileId}), outside the stations.");

            Dictionary<string, string> was = StationRows(stationsBefore.Text), now = StationRows(stationsAfter.Text);
            foreach (KeyValuePair<string, string> row in now)
            {
                if (TavernHearthRowIds.Contains(row.Key)) continue;
                if (!was.TryGetValue(row.Key, out string before) || before != row.Value)
                    throw new Refusal($"{TavernHearthStep}: the station {row.Key} would change too. The scene's stations " +
                                      "have drifted from the tavern's own steps; run those, not this.");
            }
            if (was.Keys.Any(id => !now.ContainsKey(id)))
                throw new Refusal($"{TavernHearthStep}: a station row would go.");

            var patch = new LayerPatch(TavernHearthStep, StPetersRoutines.RootName, root.FileId);
            patch.Edit(stationsBefore, stationsAfter.Text, "RoutineStations: the tavern hearth, and the keeper's way round the bar");
            foreach (string id in TavernHearthRowIds)
            {
                bool had = was.TryGetValue(id, out string a);
                string b = now[id];
                if (!had) patch.Note(id, "a station", "added: " + FirstLine(b, "    Position: "));
                else if (a != b) patch.Note(id, "a station", "rewritten (its way across the room)");
            }
            return patch.Seal(scene);
        }

        static Doc StationsDoc(SceneYaml scene, Doc routinesRoot)
        {
            Doc go = scene.ChildNamed(routinesRoot, RoutineStations.ObjectName);
            return scene.ComponentsOf(go).Single(d => d.IsScript(typeof(RoutineStations).FullName));
        }

        static Doc LanesDoc(SceneYaml scene, Doc routinesRoot)
        {
            Doc go = scene.ChildNamed(routinesRoot, RoutineLanes.ObjectName);
            return scene.ComponentsOf(go).Single(d => d.IsScript(typeof(RoutineLanes).FullName));
        }

        /// <summary>The station rows of a <see cref="RoutineStations"/> document, by id, each its whole text.</summary>
        static Dictionary<string, string> StationRows(string docText)
        {
            string[] block = WallFieldBlock(docText, "_stations").Split('\n');
            var rows = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 1; i < block.Length;)
            {
                int end = i + 1;
                while (end < block.Length && !block[end].StartsWith("  - Id: ", StringComparison.Ordinal)) end++;
                rows[block[i].Substring(8)] = string.Join("\n", block, i, end - i);
                i = end;
            }
            return rows;
        }

        static string FirstLine(string text, string prefix) =>
            text.Split('\n').FirstOrDefault(l => l.StartsWith(prefix, StringComparison.Ordinal))?.Trim() ?? "";

        // ---- running it ------------------------------------------------------------------------------

        const string TavernHearthLog = "[TavernHearth]";

        [MenuItem("Hidden Harbours/World/St Peters Tavern/Hearth Station (dry run)")]
        public static void TavernHearthDryRun() => RunTavernHearth(false);

        [MenuItem("Hidden Harbours/World/St Peters Tavern/Hearth Station (apply)")]
        public static void TavernHearthApply() => RunTavernHearth(true);

        /// <summary>Plan the step on the scene file; on <paramref name="apply"/>, write it, then plan again on what
        /// was written and refuse unless that second plan is empty. Writes the patch beside the tavern's own.</summary>
        public static LayerPatch RunTavernHearth(bool apply)
        {
            if (apply)
                for (int i = 0; i < SceneManager.sceneCount; i++)
                    if (SceneManager.GetSceneAt(i).path == ScenePath)
                        throw new Refusal($"{ScenePath} is open. Close it before applying text patches.");
            string check = StPetersTavern.CheckAgainstTheRoom();
            var facts = TavernPrefabFacts.Read(Directory.GetCurrentDirectory(), StPetersTavern.PrefabPath);
            List<TavernStationRow> rows = StPetersTavern.Rows(StPetersTavern.Site);
            string before = File.ReadAllText(ScenePath);
            SceneYaml scene = SceneYaml.Parse(before);
            long interior = TavernInteriorId(scene, facts, StPetersTavern.BuildingName);
            LayerPatch patch = PlanTavernHearth(scene, interior, rows);

            Directory.CreateDirectory(StPetersTavern.PatchFolder);
            var utf8 = new UTF8Encoding(false);
            File.WriteAllText(Path.Combine(StPetersTavern.PatchFolder, $"hearth.{patch.Step}.{patch.Root}.yaml"), patch.ToYaml(), utf8);
            var log = new StringBuilder();
            log.Append($"{TavernHearthLog} {(apply ? "Apply" : "Dry run")} ({check}):\n{patch.Summary()}");
            if (apply)
            {
                string after = patch.Apply(scene).Render();
                if (after != before) File.WriteAllText(ScenePath, after, utf8);
                SceneYaml written = SceneYaml.Parse(File.ReadAllText(ScenePath));
                LayerPatch again = PlanTavernHearth(written, TavernInteriorId(written, facts, StPetersTavern.BuildingName), rows);
                log.Append($"\n{TavernHearthLog} wrote {(after != before ? "the scene" : "nothing (already as planned)")}; " +
                           $"a second plan on it: {(again.IsEmpty ? "empty" : "NOT EMPTY")}");
                if (!again.IsEmpty) throw new Refusal($"{TavernHearthStep}: a second plan on the written scene is not empty.\n{again.Summary()}");
                AssetDatabase.Refresh();
            }
            Debug.Log(log.ToString());
            return patch;
        }

        /// <summary>Batch: <c>-executeMethod HiddenHarbours.App.Editor.StPetersLayerRefresh.TavernHearthDryRunBatch</c>.</summary>
        public static void TavernHearthDryRunBatch() => TavernHearthBatch(false);

        /// <summary>Batch: <c>-executeMethod HiddenHarbours.App.Editor.StPetersLayerRefresh.TavernHearthApplyBatch</c>.</summary>
        public static void TavernHearthApplyBatch() => TavernHearthBatch(true);

        static void TavernHearthBatch(bool apply)
        {
            try
            {
                RunTavernHearth(apply);
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError($"{TavernHearthLog} FAILED: {e}");
                EditorApplication.Exit(1);
            }
        }
    }
}
#endif
