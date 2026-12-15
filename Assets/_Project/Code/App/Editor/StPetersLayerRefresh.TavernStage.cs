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
using Object = UnityEngine.Object;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The tavern's stage and dance floor</b>: the barroom rearranged for the band. The two booths on the north
    /// wall give way to a stage (5.3 m along the wall, 2.0 m deep) with three of the room's own stools on it for the
    /// seated players; the round table by the door and its two stools move south-east, out of the dance floor in
    /// front of the stage (3.9 m by 4.0 m), which is kept clear. The stage and the floor are the band's data
    /// (<see cref="TavernBandDef.StageArea"/>, <see cref="TavernBandDef.DanceFloor"/>); nothing is drawn for the
    /// stage yet, its floor is bare. ONE named step, the smallest change that stands it:
    ///
    /// <para><b>The prefab</b> (<see cref="StPetersTavern.PrefabPath"/>): the retired kit booths taken out
    /// (<see cref="StPetersTavernKit.RetiredKit"/>), the door table and its stools moved, and the stage stools stood
    /// (each a copy of the room's own bar stool, as <see cref="StPetersTavern.BuildPrefab"/> stands every stool), all
    /// where <see cref="StPetersTavern.Furniture"/> says. Refused unless <see cref="StPetersTavern.CheckTheStage"/>
    /// passes. The scene holds an instance of the prefab, so it is not touched for this.</para>
    ///
    /// <para><b>The scene</b>: the island's <see cref="RoutineStations"/> gains the stage's row
    /// (<see cref="StPetersRoutines.StationTavernStage"/>) and the three table seats' rows move with their stools.
    /// The rows are the ones every tavern step writes (<see cref="PlanTavernRoutines"/>); any other row, or the lane
    /// table, coming out different is refused.</para>
    ///
    /// <para><b>The placement pass</b> (the same step): the stage's west player 0.3 m east, clear of the hearth's
    /// chimney, the band evenly spaced (<see cref="StPetersTavern.StagePlayerX"/>; the stage stools move with it); the
    /// tool shelf off the stair's top and clear of its foot landing, into the backroom's south-east corner, its back
    /// on the front wall
    /// (<see cref="TavernStagePlacedPieces"/>, refused unless <see cref="StPetersTavern.CheckTheShelf"/> passes); and
    /// the three table seats' rows moved to where the sitters' feet are, ahead of their stools
    /// (<see cref="StPetersTavern.SeatBehindFeetMetres"/>), with ways that come down beside the table to the stool.</para>
    ///
    /// <para>A second run on what the first wrote changes nothing.</para>
    /// </summary>
    public static partial class StPetersLayerRefresh
    {
        public const string TavernStageStep = "TavernStage";

        /// <summary>The only station rows this step may add or change.</summary>
        public static readonly string[] TavernStageRowIds =
        {
            StPetersRoutines.StationTavernTableA, StPetersRoutines.StationTavernTableB, StPetersRoutines.StationTavernTableC,
            StPetersRoutines.StationTavernStage,
        };

        /// <summary>The tavern's own pieces the step moves to where <see cref="StPetersTavern.Furniture"/> says.</summary>
        public static readonly string[] TavernStageMovedPieces =
            { "round table by the door", "door table stool west", "door table stool east" };

        /// <summary>The tavern's own pieces the step stands where AND as <see cref="StPetersTavern.Furniture"/> says,
        /// turned to its facing (the placement pass: the tool shelf off the stair's top and its foot, into the south-east corner).</summary>
        public static readonly string[] TavernStagePlacedPieces = { "tool shelf" };

        /// <summary>The room's own stool every stage stool is a copy of.</summary>
        public const string TavernStageStoolTemplate = "bar stool west";

        const string TavernStageLog = "[TavernStage]";

        // ---- the scene ---------------------------------------------------------------------------------

        /// <summary>Plan the stage's row and the table seats' moves on <paramref name="scene"/>, from the tavern's
        /// rows (<see cref="StPetersTavern.Rows(Vector2)"/>). Pure on the text.</summary>
        public static LayerPatch PlanTavernStage(SceneYaml scene, long interior, IReadOnlyList<TavernStationRow> rows)
        {
            if (rows.All(r => r.Id != StPetersRoutines.StationTavernStage))
                throw new Refusal($"{TavernStageStep}: the tavern's rows have no {StPetersRoutines.StationTavernStage}.");
            LayerPatch all = PlanTavernRoutines(scene, interior, rows, StPetersRoutines.LaneTavern, StPetersTavern.Dooryard,
                                                StPetersRoutines.LaneGreen);
            SceneYaml after = all.Apply(scene);

            Doc root = scene.RootNamed(StPetersRoutines.RootName);
            Doc rootTr = scene.TransformOf(root);
            Doc stationsBefore = StationsDoc(scene, rootTr);
            Doc stationsAfter = after.Require(stationsBefore.FileId, "the stations after the plan");
            Doc lanesBefore = LanesDoc(scene, rootTr);
            if (after.Require(lanesBefore.FileId, "the lanes after the plan").Text != lanesBefore.Text)
                throw new Refusal($"{TavernStageStep}: the tavern's lane junction would change too. The scene's lanes " +
                                  "have drifted from the tavern's own steps; run those, not this.");
            foreach (Op op in all.Ops)
                if (op.FileId != stationsBefore.FileId && op.FileId != lanesBefore.FileId)
                    throw new Refusal($"{TavernStageStep}: the plan touches {op.Name} (&{op.FileId}), outside the stations.");

            Dictionary<string, string> was = StationRows(stationsBefore.Text), now = StationRows(stationsAfter.Text);
            foreach (KeyValuePair<string, string> row in now)
            {
                if (TavernStageRowIds.Contains(row.Key)) continue;
                if (!was.TryGetValue(row.Key, out string before) || before != row.Value)
                    throw new Refusal($"{TavernStageStep}: the station {row.Key} would change too. The scene's stations " +
                                      "have drifted from the tavern's own steps; run those, not this.");
            }
            foreach (string id in was.Keys.Where(id => !now.ContainsKey(id)))
                throw new Refusal($"{TavernStageStep}: the station row {id} would go.");

            var patch = new LayerPatch(TavernStageStep, StPetersRoutines.RootName, root.FileId);
            patch.Edit(stationsBefore, stationsAfter.Text, "RoutineStations: the tavern's stage, and the table seats moved with their stools");
            foreach (string id in TavernStageRowIds)
            {
                bool had = was.TryGetValue(id, out string a);
                string b = now[id];
                if (!had) patch.Note(id, "a station", "added: " + FirstLine(b, "    Position: "));
                else if (a != b) patch.Note(id, "a station", "moved: " + FirstLine(b, "    Position: "));
            }
            return patch.Seal(scene);
        }

        // ---- the prefab --------------------------------------------------------------------------------

        /// <summary>Take the booths out, move the door table and its stools, and stand the stage stools in the prefab
        /// on disk; with <paramref name="apply"/>, write exactly that and save the prefab only when something changed.
        /// Appends one line per piece to <paramref name="log"/>; returns how many were (or would be) written.</summary>
        public static int RunTavernStagePrefab(bool apply, StringBuilder log)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(StPetersTavern.PrefabPath);
            try
            {
                Transform ground = root.transform.Find(BuildingInteriorStander.PropsChildName)
                                   ?? throw new Refusal($"{StPetersTavern.PrefabPath} has no {BuildingInteriorStander.PropsChildName}.");
                var interior = root.GetComponent<BuildingInterior>()
                               ?? throw new Refusal($"{StPetersTavern.PrefabPath} has no BuildingInterior.");
                int n = 0;
                foreach (string name in StPetersTavernKit.RetiredKit)
                {
                    List<Transform> found = StPetersTavernKit.RetiredKitChildren(ground, name).ToList();
                    log.Append($"{TavernStageLog}   {(found.Count > 0 ? "Removed" : "Unchanged"),-9} the kit's {name}\n");
                    if (found.Count == 0) continue;
                    n++;
                    if (apply) foreach (Transform t in found) Object.DestroyImmediate(t.gameObject);
                }
                foreach (string name in TavernStageMovedPieces)
                {
                    bool moved = StPetersTavern.MoveOwnPiece(ground, name, StPetersTavern.UpperLift(interior), apply);
                    log.Append($"{TavernStageLog}   {(moved ? "Moved" : "Unchanged"),-9} the tavern's own {name}\n");
                    if (moved) n++;
                }
                foreach (string name in TavernStagePlacedPieces)
                {
                    bool placed = StPetersTavern.PlaceOwnPiece(ground, name, apply);
                    StPetersTavern.Piece p = StPetersTavern.Furniture.Single(x => x.Name == name);
                    log.Append($"{TavernStageLog}   {(placed ? "Placed" : "Unchanged"),-9} the tavern's own {name} at " +
                               $"{p.Offset.x:0.###}, {p.Offset.y:0.###} facing {p.Facing}\n");
                    if (placed) n++;
                }
                foreach (string name in StPetersTavern.StageStoolNames)
                {
                    string change = StandStageStool(ground, name, apply);
                    StPetersTavern.Piece p = StPetersTavern.Furniture.Single(x => x.Name == name);
                    log.Append($"{TavernStageLog}   {change,-9} the tavern's own {name} at {p.Offset.x:0.###}, {p.Offset.y:0.###}\n");
                    if (change != "Unchanged") n++;
                }
                if (apply && n > 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, StPetersTavern.PrefabPath, out bool saved);
                    if (!saved) throw new Refusal($"could not save {StPetersTavern.PrefabPath}.");
                }
                return n;
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// <summary>Stand one stage stool: a copy of the room's own bar stool, at its place in the furniture list.
        /// Returns "Added", "Moved" or "Unchanged".</summary>
        static string StandStageStool(Transform ground, string name, bool apply)
        {
            StPetersTavern.Piece own = StPetersTavern.Furniture.FirstOrDefault(p => p.Name == name);
            if (own.Name != name) throw new Refusal($"'{name}' is not in the tavern's furniture list.");
            List<Transform> found = ground.Cast<Transform>()
                                          .Where(t => t.name == name && t.GetComponent<HiddenHarbours.Art.SetPiecePlacement>() == null).ToList();
            if (found.Count > 1) throw new Refusal($"the prefab has {found.Count} '{name}'s.");
            if (found.Count == 1) return StPetersTavern.MoveOwnPiece(ground, name, Vector2.zero, apply) ? "Moved" : "Unchanged";
            Transform template = ground.Cast<Transform>().SingleOrDefault(t => t.name == TavernStageStoolTemplate)
                                 ?? throw new Refusal($"the prefab has no single '{TavernStageStoolTemplate}' to copy.");
            if (apply)
            {
                GameObject go = Object.Instantiate(template.gameObject, ground, false);
                go.name = name;
                go.transform.localPosition = new Vector3(own.Offset.x, own.Offset.y, template.localPosition.z);
            }
            return "Added";
        }

        // ---- running it ------------------------------------------------------------------------------

        [MenuItem("Hidden Harbours/World/St Peters Tavern/Stage and Dance Floor (dry run)")]
        public static void TavernStageDryRun() => RunTavernStage(false);

        [MenuItem("Hidden Harbours/World/St Peters Tavern/Stage and Dance Floor (apply)")]
        public static void TavernStageApply() => RunTavernStage(true);

        /// <summary>Plan both halves; on <paramref name="apply"/>, write them, then plan again on what was written
        /// and refuse unless that second plan is empty. Writes the scene patch beside the tavern's own. Returns how
        /// many things were (or would be) written: prefab pieces plus the scene's stations.</summary>
        public static int RunTavernStage(bool apply)
        {
            if (apply)
                for (int i = 0; i < SceneManager.sceneCount; i++)
                    if (SceneManager.GetSceneAt(i).path == ScenePath)
                        throw new Refusal($"{ScenePath} is open. Close it before applying text patches.");
            string stageCheck = StPetersTavern.CheckTheStage(StPetersTavern.LoadBand());
            string stoveCheck = StPetersTavern.CheckTheStove();
            string shelfCheck = StPetersTavern.CheckTheShelf();
            var log = new StringBuilder();
            log.Append($"{TavernStageLog} {(apply ? "Apply" : "Dry run")} ({stageCheck}; {stoveCheck}; {shelfCheck}):\n");
            log.Append($"{TavernStageLog} the prefab {StPetersTavern.PrefabPath}:\n");
            int prefabWrites = RunTavernStagePrefab(apply, log);
            if (apply && prefabWrites > 0)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
            // Checked against the room the prefab now is (a dry run checks the one on disk).
            string room = StPetersTavern.CheckAgainstTheRoom();
            log.Append($"{TavernStageLog} the room: {room}\n");

            var facts = TavernPrefabFacts.Read(Directory.GetCurrentDirectory(), StPetersTavern.PrefabPath);
            List<TavernStationRow> rows = StPetersTavern.Rows(StPetersTavern.Site);
            string before = File.ReadAllText(ScenePath);
            SceneYaml scene = SceneYaml.Parse(before);
            long interior = TavernInteriorId(scene, facts, StPetersTavern.BuildingName);
            LayerPatch patch = PlanTavernStage(scene, interior, rows);

            Directory.CreateDirectory(StPetersTavern.PatchFolder);
            var utf8 = new UTF8Encoding(false);
            File.WriteAllText(Path.Combine(StPetersTavern.PatchFolder, $"stage.{patch.Step}.{patch.Root}.yaml"), patch.ToYaml(), utf8);
            log.Append($"{TavernStageLog} the scene:\n{patch.Summary()}");
            if (apply)
            {
                string after = patch.Apply(scene).Render();
                if (after != before) File.WriteAllText(ScenePath, after, utf8);
                SceneYaml written = SceneYaml.Parse(File.ReadAllText(ScenePath));
                LayerPatch again = PlanTavernStage(written, TavernInteriorId(written, facts, StPetersTavern.BuildingName), rows);
                var prefabAgain = new StringBuilder();
                int prefabAgainWrites = RunTavernStagePrefab(false, prefabAgain);
                log.Append($"\n{TavernStageLog} wrote {(prefabWrites > 0 ? "the prefab" : "no prefab change")} and " +
                           $"{(after != before ? "the scene" : "no scene change (already as planned)")}; a second plan on " +
                           $"them: prefab {prefabAgainWrites} change(s), scene {(again.IsEmpty ? "empty" : "NOT EMPTY")}");
                if (!again.IsEmpty || prefabAgainWrites != 0)
                    throw new Refusal($"{TavernStageStep}: a second plan on what was written is not empty.\n{again.Summary()}\n{prefabAgain}");
                AssetDatabase.Refresh();
            }
            Debug.Log(log.ToString());
            return prefabWrites + (patch.IsEmpty ? 0 : 1);
        }

        /// <summary>Batch: <c>-executeMethod HiddenHarbours.App.Editor.StPetersLayerRefresh.TavernStageDryRunBatch</c>.</summary>
        public static void TavernStageDryRunBatch() => TavernStageBatch(false);

        /// <summary>Batch: <c>-executeMethod HiddenHarbours.App.Editor.StPetersLayerRefresh.TavernStageApplyBatch</c>.</summary>
        public static void TavernStageApplyBatch() => TavernStageBatch(true);

        static void TavernStageBatch(bool apply)
        {
            try
            {
                RunTavernStage(apply);
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError($"{TavernStageLog} FAILED: {e}");
                EditorApplication.Exit(1);
            }
        }
    }
}
#endif
