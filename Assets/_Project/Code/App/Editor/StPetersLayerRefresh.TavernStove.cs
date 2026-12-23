#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The tavern's kitchen stove, and the keeper's station at it</b>: while the bar is open he goes through the
    /// staff door behind the bar now and then to see to the pot on the stove, and comes back (his routine,
    /// Data/Routines). ONE named step, the smallest change that stands it:
    ///
    /// <para><b>The prefab</b> (<see cref="StPetersTavern.PrefabPath"/>): the room kit's Stove stood on the
    /// backroom's back wall just through the staff door (<see cref="StPetersTavern.BarStove"/>,
    /// <see cref="StPetersTavern.StandTheStove"/>), and the tool shelf moved east to make the room
    /// (<see cref="StPetersTavern.Furniture"/>). Refused unless the stove is clear of every place a person stands,
    /// every solid piece and the stair (<see cref="StPetersTavern.CheckTheStove"/>). The scene holds an instance of
    /// the prefab, so it is not touched for this.</para>
    ///
    /// <para><b>The scene</b>: the island's <see cref="RoutineStations"/> gains the stove's row
    /// (<see cref="StPetersRoutines.StationTavernStove"/>), the keeper's own row gains its way from behind the bar
    /// (<see cref="StPetersTavern.InsideWayOffsets"/>), and the retired hearth row (an earlier cut of this change)
    /// goes where a scene still has it. The rows are the ones every tavern step writes
    /// (<see cref="PlanTavernRoutines"/>), so a later tavern or village-life run finds them already as it would
    /// write them. Any other row, or the lane table, coming out different is refused.</para>
    ///
    /// <para>A second run on what the first wrote changes nothing.</para>
    /// </summary>
    public static partial class StPetersLayerRefresh
    {
        public const string TavernStoveStep = "TavernStove";

        /// <summary>The only station rows this step may add or change.</summary>
        public static readonly string[] TavernStoveRowIds =
            { StPetersRoutines.StationTavernStove, StPetersRoutines.StationTavernKeeper };

        /// <summary>Station rows this step takes out where a scene still has them: the hearth the keeper tended in
        /// an earlier cut of this change (never on main).</summary>
        public static readonly string[] TavernStoveRetiredRowIds = { "station.st_peters.tavern_hearth" };

        /// <summary>The tavern's own pieces the step moves to where <see cref="StPetersTavern.Furniture"/> says.</summary>
        public static readonly string[] TavernStoveMovedPieces = { "tool shelf" };

        // ---- the scene ---------------------------------------------------------------------------------

        /// <summary>Plan the stove's row, the keeper's way and the retired rows' going on <paramref name="scene"/>,
        /// from the tavern's rows (<see cref="StPetersTavern.Rows(Vector2)"/>, which already hold the first two).
        /// Pure on the text.</summary>
        public static LayerPatch PlanTavernStove(SceneYaml scene, long interior, IReadOnlyList<TavernStationRow> rows)
        {
            if (rows.All(r => r.Id != StPetersRoutines.StationTavernStove))
                throw new Refusal($"{TavernStoveStep}: the tavern's rows have no {StPetersRoutines.StationTavernStove}.");
            if (rows.Any(r => TavernStoveRetiredRowIds.Contains(r.Id)))
                throw new Refusal($"{TavernStoveStep}: the tavern's rows still hold a retired station.");
            LayerPatch all = PlanTavernRoutines(scene, interior, rows, StPetersRoutines.LaneTavern, StPetersTavern.Dooryard,
                                                StPetersRoutines.LaneGreen);
            SceneYaml after = all.Apply(scene);

            Doc root = scene.RootNamed(StPetersRoutines.RootName);
            Doc rootTr = scene.TransformOf(root);
            Doc stationsBefore = StationsDoc(scene, rootTr);
            Doc stationsAfter = after.Require(stationsBefore.FileId, "the stations after the plan");
            Doc lanesBefore = LanesDoc(scene, rootTr);
            if (after.Require(lanesBefore.FileId, "the lanes after the plan").Text != lanesBefore.Text)
                throw new Refusal($"{TavernStoveStep}: the tavern's lane junction would change too. The scene's lanes " +
                                  "have drifted from the tavern's own steps; run those, not this.");
            foreach (Op op in all.Ops)
                if (op.FileId != stationsBefore.FileId && op.FileId != lanesBefore.FileId)
                    throw new Refusal($"{TavernStoveStep}: the plan touches {op.Name} (&{op.FileId}), outside the stations.");

            // The retired rows go: the block rewritten without them, every other row's text as it stands.
            List<(string id, string text)> planned = StationRowList(stationsAfter.Text);
            string kept = "  _stations:\n" + string.Join("\n", planned.Where(r => !TavernStoveRetiredRowIds.Contains(r.id)).Select(r => r.text));
            string finalText = WithWallFieldBlock(stationsAfter.Text, "_stations", kept);

            Dictionary<string, string> was = StationRows(stationsBefore.Text), now = StationRows(finalText);
            foreach (KeyValuePair<string, string> row in now)
            {
                if (TavernStoveRowIds.Contains(row.Key)) continue;
                if (!was.TryGetValue(row.Key, out string before) || before != row.Value)
                    throw new Refusal($"{TavernStoveStep}: the station {row.Key} would change too. The scene's stations " +
                                      "have drifted from the tavern's own steps; run those, not this.");
            }
            foreach (string id in was.Keys.Where(id => !now.ContainsKey(id)))
                if (!TavernStoveRetiredRowIds.Contains(id))
                    throw new Refusal($"{TavernStoveStep}: the station row {id} would go.");

            var patch = new LayerPatch(TavernStoveStep, StPetersRoutines.RootName, root.FileId);
            patch.Edit(stationsBefore, finalText, "RoutineStations: the tavern's stove, and the keeper's way to it");
            foreach (string id in TavernStoveRowIds)
            {
                bool had = was.TryGetValue(id, out string a);
                string b = now[id];
                if (!had) patch.Note(id, "a station", "added: " + FirstLine(b, "    Position: "));
                else if (a != b) patch.Note(id, "a station", "rewritten (its way from behind the bar)");
            }
            foreach (string id in TavernStoveRetiredRowIds)
                if (was.ContainsKey(id)) patch.Note(id, "a station", "removed (retired)");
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

        /// <summary>The station rows of a <see cref="RoutineStations"/> document in their order, each its whole text.</summary>
        static List<(string id, string text)> StationRowList(string docText)
        {
            string[] block = WallFieldBlock(docText, "_stations").Split('\n');
            var rows = new List<(string, string)>();
            for (int i = 1; i < block.Length;)
            {
                int end = i + 1;
                while (end < block.Length && !block[end].StartsWith("  - Id: ", StringComparison.Ordinal)) end++;
                rows.Add((block[i].Substring(8), string.Join("\n", block, i, end - i)));
                i = end;
            }
            return rows;
        }

        /// <summary>The station rows of a <see cref="RoutineStations"/> document, by id, each its whole text.</summary>
        static Dictionary<string, string> StationRows(string docText)
        {
            var rows = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach ((string id, string text) in StationRowList(docText)) rows[id] = text;
            return rows;
        }

        static string FirstLine(string text, string prefix) =>
            text.Split('\n').FirstOrDefault(l => l.StartsWith(prefix, StringComparison.Ordinal))?.Trim() ?? "";

        // ---- the prefab --------------------------------------------------------------------------------

        /// <summary>Stand the stove and move the tool shelf in the prefab on disk; with <paramref name="apply"/>,
        /// write exactly that and save the prefab only when something changed. Appends one line per piece to
        /// <paramref name="log"/>; returns how many were (or would be) written.</summary>
        public static int RunTavernStovePrefab(bool apply, StringBuilder log)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(StPetersTavern.PrefabPath);
            try
            {
                Transform ground = root.transform.Find(BuildingInteriorStander.PropsChildName)
                                   ?? throw new Refusal($"{StPetersTavern.PrefabPath} has no {BuildingInteriorStander.PropsChildName}.");
                var interior = root.GetComponent<BuildingInterior>()
                               ?? throw new Refusal($"{StPetersTavern.PrefabPath} has no BuildingInterior.");
                int n = 0;
                foreach (string name in TavernStoveMovedPieces)
                {
                    bool moved = StPetersTavern.MoveOwnPiece(ground, name, StPetersTavern.UpperLift(interior), apply);
                    log.Append($"{TavernStoveLog}   {(moved ? "Moved" : "Unchanged"),-9} the tavern's own {name}\n");
                    if (moved) n++;
                }
                StPetersTavern.StoveChange stove = StPetersTavern.StandTheStove(ground, interior, apply);
                InteriorFixturePlacement.Site site = InteriorFixturePlacement.SiteOf(StPetersTavern.BarStove);
                log.Append($"{TavernStoveLog}   {stove,-9} {site.Name} ({site.InteractId}) at {StPetersTavern.StoveOffset.x:0.###}, " +
                           $"{StPetersTavern.StoveOffset.y:0.###} in the backroom\n");
                if (stove != StPetersTavern.StoveChange.Unchanged) n++;
                if (apply && n > 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, StPetersTavern.PrefabPath, out bool saved);
                    if (!saved) throw new Refusal($"could not save {StPetersTavern.PrefabPath}.");
                }
                return n;
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        // ---- running it ------------------------------------------------------------------------------

        const string TavernStoveLog = "[TavernStove]";

        [MenuItem("Hidden Harbours/World/St Peters Tavern/Kitchen Stove (dry run)")]
        public static void TavernStoveDryRun() => RunTavernStove(false);

        [MenuItem("Hidden Harbours/World/St Peters Tavern/Kitchen Stove (apply)")]
        public static void TavernStoveApply() => RunTavernStove(true);

        /// <summary>Plan both halves; on <paramref name="apply"/>, write them, then plan again on what was written
        /// and refuse unless that second plan is empty. Writes the scene patch beside the tavern's own. Returns how
        /// many things were (or would be) written: prefab pieces plus the scene's stations.</summary>
        public static int RunTavernStove(bool apply)
        {
            if (apply)
                for (int i = 0; i < SceneManager.sceneCount; i++)
                    if (SceneManager.GetSceneAt(i).path == ScenePath)
                        throw new Refusal($"{ScenePath} is open. Close it before applying text patches.");
            string room = StPetersTavern.CheckAgainstTheRoom();
            string stoveCheck = StPetersTavern.CheckTheStove();
            var log = new StringBuilder();
            log.Append($"{TavernStoveLog} {(apply ? "Apply" : "Dry run")} ({room}; {stoveCheck}):\n");
            log.Append($"{TavernStoveLog} the prefab {StPetersTavern.PrefabPath}:\n");
            int prefabWrites = RunTavernStovePrefab(apply, log);
            if (apply && prefabWrites > 0)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            var facts = TavernPrefabFacts.Read(Directory.GetCurrentDirectory(), StPetersTavern.PrefabPath);
            List<TavernStationRow> rows = StPetersTavern.Rows(StPetersTavern.Site);
            string before = File.ReadAllText(ScenePath);
            SceneYaml scene = SceneYaml.Parse(before);
            long interior = TavernInteriorId(scene, facts, StPetersTavern.BuildingName);
            LayerPatch patch = PlanTavernStove(scene, interior, rows);

            Directory.CreateDirectory(StPetersTavern.PatchFolder);
            var utf8 = new UTF8Encoding(false);
            File.WriteAllText(Path.Combine(StPetersTavern.PatchFolder, $"stove.{patch.Step}.{patch.Root}.yaml"), patch.ToYaml(), utf8);
            log.Append($"{TavernStoveLog} the scene:\n{patch.Summary()}");
            if (apply)
            {
                string after = patch.Apply(scene).Render();
                if (after != before) File.WriteAllText(ScenePath, after, utf8);
                SceneYaml written = SceneYaml.Parse(File.ReadAllText(ScenePath));
                LayerPatch again = PlanTavernStove(written, TavernInteriorId(written, facts, StPetersTavern.BuildingName), rows);
                var prefabAgain = new StringBuilder();
                int prefabAgainWrites = RunTavernStovePrefab(false, prefabAgain);
                log.Append($"\n{TavernStoveLog} wrote {(prefabWrites > 0 ? "the prefab" : "no prefab change")} and " +
                           $"{(after != before ? "the scene" : "no scene change (already as planned)")}; a second plan on " +
                           $"them: prefab {prefabAgainWrites} change(s), scene {(again.IsEmpty ? "empty" : "NOT EMPTY")}");
                if (!again.IsEmpty || prefabAgainWrites != 0)
                    throw new Refusal($"{TavernStoveStep}: a second plan on what was written is not empty.\n{again.Summary()}\n{prefabAgain}");
                AssetDatabase.Refresh();
            }
            Debug.Log(log.ToString());
            return prefabWrites + (patch.IsEmpty ? 0 : 1);
        }

        /// <summary>Batch: <c>-executeMethod HiddenHarbours.App.Editor.StPetersLayerRefresh.TavernStoveDryRunBatch</c>.</summary>
        public static void TavernStoveDryRunBatch() => TavernStoveBatch(false);

        /// <summary>Batch: <c>-executeMethod HiddenHarbours.App.Editor.StPetersLayerRefresh.TavernStoveApplyBatch</c>.</summary>
        public static void TavernStoveApplyBatch() => TavernStoveBatch(true);

        static void TavernStoveBatch(bool apply)
        {
            try
            {
                RunTavernStove(apply);
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError($"{TavernStoveLog} FAILED: {e}");
                EditorApplication.Exit(1);
            }
        }
    }
}
#endif
