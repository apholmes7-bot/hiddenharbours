#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HiddenHarbours.Art;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The tavern's sitters drawn between their seats and their tables</b>: the stools were drawn over the people
    /// sitting on them (at the round tables and on the stage), because a sitter's feet, her stool and the table beside
    /// her stand on one row and the furniture won the tie. ONE named step, prefab only: every stool and round table
    /// of the tavern's own furniture (<see cref="StPetersTavern.IsSeat"/>, <see cref="StPetersTavern.IsSeatTable"/>)
    /// is ranked where <see cref="StPetersTavern.SortPivotYOffsetOf"/> says (Core <c>SeatSorting</c>): a stool behind
    /// its sitter, a round table at its front edge. Only their Y-sort points change; nothing moves, nothing is
    /// added. The scene holds an instance of the prefab, so it is not touched. A second run on what the first wrote
    /// changes nothing.
    /// </summary>
    public static partial class StPetersLayerRefresh
    {
        public const string TavernSeatRanksStep = "TavernSeatRanks";
        const string TavernSeatRanksLog = "[TavernSeatRanks]";

        /// <summary>The tavern's own pieces this step ranks: its ground-floor stools and round tables.</summary>
        public static IEnumerable<StPetersTavern.Piece> TavernSeatRankedPieces =>
            StPetersTavern.Furniture.Where(p => p.Level == 0 && (StPetersTavern.IsSeat(p) || StPetersTavern.IsSeatTable(p)));

        /// <summary>Rank each piece in the prefab on disk; with <paramref name="apply"/>, write exactly that and save
        /// the prefab only when something changed. One line per piece to <paramref name="log"/>; returns how many
        /// were (or would be) written.</summary>
        public static int RunTavernSeatRanksPrefab(bool apply, StringBuilder log)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(StPetersTavern.PrefabPath);
            try
            {
                Transform ground = root.transform.Find(BuildingInteriorStander.PropsChildName)
                                   ?? throw new Refusal($"{StPetersTavern.PrefabPath} has no {BuildingInteriorStander.PropsChildName}.");
                int n = 0;
                foreach (StPetersTavern.Piece p in TavernSeatRankedPieces)
                {
                    List<Transform> found = ground.Cast<Transform>()
                                                  .Where(t => t.name == p.Name && t.GetComponent<SetPiecePlacement>() == null).ToList();
                    if (found.Count != 1) throw new Refusal($"the prefab has {found.Count} '{p.Name}' under {ground.name}; expected one.");
                    if (((Vector2)found[0].localPosition - p.Offset).sqrMagnitude > 1e-8f)
                        throw new Refusal($"'{p.Name}' does not stand where the furniture list says; run the tavern's own steps first.");
                    var sort = found[0].GetComponent<YSortSprite>() ?? throw new Refusal($"'{p.Name}' has no Y-sort.");
                    float want = StPetersTavern.SortPivotYOffsetOf(p, StPetersTavern.PieceDefOf(p));
                    bool change = Mathf.Abs(sort.SortPivotYOffset - want) > 1e-5f;
                    log.Append($"{TavernSeatRanksLog}   {(change ? "Ranked" : "Unchanged"),-9} the tavern's own {p.Name}: " +
                               $"sort point {sort.SortPivotYOffset:0.####} -> {want:0.####} m\n");
                    if (!change) continue;
                    n++;
                    if (apply) sort.SortPivotYOffset = want;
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

        [MenuItem("Hidden Harbours/World/St Peters Tavern/Seat Ranks (dry run)")]
        public static void TavernSeatRanksDryRun() => RunTavernSeatRanks(false);

        [MenuItem("Hidden Harbours/World/St Peters Tavern/Seat Ranks (apply)")]
        public static void TavernSeatRanksApply() => RunTavernSeatRanks(true);

        /// <summary>Plan; on <paramref name="apply"/>, write, then plan again on what was written and refuse unless
        /// that second plan is empty. Returns how many pieces were (or would be) ranked.</summary>
        public static int RunTavernSeatRanks(bool apply)
        {
            var log = new StringBuilder();
            log.Append($"{TavernSeatRanksLog} {(apply ? "Apply" : "Dry run")} on {StPetersTavern.PrefabPath}:\n");
            int writes = RunTavernSeatRanksPrefab(apply, log);
            if (apply && writes > 0)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                var again = new StringBuilder();
                int left = RunTavernSeatRanksPrefab(false, again);
                log.Append($"{TavernSeatRanksLog} wrote {writes} piece(s); a second plan on them: {left} change(s)\n");
                if (left != 0) throw new Refusal($"{TavernSeatRanksStep}: a second plan on what was written is not empty.\n{again}");
            }
            Debug.Log(log.ToString());
            return writes;
        }

        /// <summary>Batch: <c>-executeMethod HiddenHarbours.App.Editor.StPetersLayerRefresh.TavernSeatRanksDryRunBatch</c>.</summary>
        public static void TavernSeatRanksDryRunBatch() => TavernSeatRanksBatch(false);

        /// <summary>Batch: <c>-executeMethod HiddenHarbours.App.Editor.StPetersLayerRefresh.TavernSeatRanksApplyBatch</c>.</summary>
        public static void TavernSeatRanksApplyBatch() => TavernSeatRanksBatch(true);

        static void TavernSeatRanksBatch(bool apply)
        {
            try
            {
                RunTavernSeatRanks(apply);
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError($"{TavernSeatRanksLog} FAILED: {e}");
                EditorApplication.Exit(1);
            }
        }
    }
}
#endif
