#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.Fishing;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>No shore plant is rooted on a picking bed</b> (named step <see cref="StepName"/>). The plant field draws
    /// every plant by its root's y, above the beds, which lie on the ground under everything that stands; a
    /// weed clump rooted on a bed hides the shellfish the player has come to pick.
    ///
    /// <para>The keep-out is each placed bed's own: its drawn pictures' footprint grown by the bed's
    /// <see cref="PickingBedDef.PlantClearanceMetres"/> (<see cref="PickingBedDef.TryGetPlantKeepOut"/>), read
    /// from the bed Defs the island places (<see cref="StPetersLayerRefresh.PlacedPickingBeds"/>), so a moved or
    /// newly placed bed is covered by running the step again. The host stands the beds in the region frame at
    /// the scene origin, which is the plant field's world frame.</para>
    ///
    /// <para>What it changes: the plant field's ground grid is closed (<c>255</c>) under every cell that meets a
    /// keep-out, so the recipe scatter never seeds there, and any authored plant inside one is taken off the
    /// list. The weed round the beds stays. Data only: the scene is not touched. The dry run lists every plant
    /// the change removes (its cell or id, its root and which bed) and writes nothing. Idempotent: a second run
    /// changes nothing.</para>
    /// </summary>
    public static class StPetersPickingBedClearance
    {
        public const string StepName = "PickingBedClearance";

        /// <summary>One plant the clearing removes.</summary>
        public sealed class Removal
        {
            public string Id;
            public Vector2 Root;
            public string BedId;
            /// <summary>True when the root lies inside the bed's keep-out itself; false for a root just outside
            /// it whose grid cell meets the keep-out.</summary>
            public bool Inside;
        }

        public sealed class Plan
        {
            public readonly List<(PickingBedDef Bed, Rect KeepOut)> Beds = new();
            public readonly List<Removal> Removed = new();
            public readonly List<int> CellsToClose = new();
            public readonly List<string> AuthoredToRemove = new();
            public int PlantsBefore, PlantsAfter;

            public string Describe()
            {
                var sb = new StringBuilder();
                sb.Append($"[{StepName}] {Beds.Count} placed beds; {CellsToClose.Count} ground cell(s) to close, " +
                          $"{AuthoredToRemove.Count} authored plant(s) to remove; plants {PlantsBefore} -> {PlantsAfter}");
                foreach (var (bed, k) in Beds)
                {
                    var mine = Removed.Where(r => r.BedId == bed.Id).ToList();
                    sb.Append($"\n  {bed.Id} keep-out x {F(k.xMin)}..{F(k.xMax)} y {F(k.yMin)}..{F(k.yMax)}: " +
                              $"{mine.Count(r => r.Inside)} rooted inside, {mine.Count(r => !r.Inside)} just outside");
                    foreach (Removal r in mine)
                        sb.Append($"\n    - {r.Id} at ({F(r.Root.x)}, {F(r.Root.y)}) {(r.Inside ? "inside" : "outside, in a closed cell")}");
                }
                return sb.ToString();
            }

            static string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
        }

        /// <summary>The placed beds' keep-outs, in id order.</summary>
        public static List<(PickingBedDef Bed, Rect KeepOut)> KeepOuts()
        {
            var list = new List<(PickingBedDef, Rect)>();
            foreach (PickingBedDef bed in StPetersLayerRefresh.PlacedPickingBeds())
                if (bed.TryGetPlantKeepOut(out Rect k)) list.Add((bed, k));
            return list;
        }

        /// <summary>Every root the field builds from these assets.</summary>
        public static List<Vector2> Roots(PlantFieldDefinition definition, PlantFieldGroundData ground)
        {
            var go = new GameObject("PickingBedClearanceRead") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var g = go.AddComponent<StPetersPlantGround>(); g.Data = ground;
                var field = go.AddComponent<PlantField>(); field.Definition = definition; field.GroundSource = g;
                field.Rebuild(false);
                var roots = new List<Vector2>(); field.CopyRootsTo(roots);
                return roots;
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }

        static bool Meets(Rect keepOut, Rect cell) =>
            cell.xMax > keepOut.xMin && cell.xMin < keepOut.xMax && cell.yMax > keepOut.yMin && cell.yMin < keepOut.yMax;

        /// <summary>The change, worked out against the field as committed, without writing anything.</summary>
        public static Plan Work(PlantFieldDefinition definition, PlantFieldGroundData ground)
        {
            var plan = new Plan();
            plan.Beds.AddRange(KeepOuts());
            byte[] map = ground.Decode();
            float cell = ground.CellSize;
            foreach (var (_, k) in plan.Beds)
            {
                int x0 = Mathf.Max(0, Mathf.FloorToInt((k.xMin - ground.Origin.x) / cell));
                int x1 = Mathf.Min(ground.Width - 1, Mathf.FloorToInt((k.xMax - ground.Origin.x) / cell));
                int y0 = Mathf.Max(0, Mathf.FloorToInt((k.yMin - ground.Origin.y) / cell));
                int y1 = Mathf.Min(ground.Height - 1, Mathf.FloorToInt((k.yMax - ground.Origin.y) / cell));
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var r = new Rect(ground.Origin.x + x * cell, ground.Origin.y + y * cell, cell, cell);
                    int at = y * ground.Width + x;
                    if (Meets(k, r) && map[at] != 255 && !plan.CellsToClose.Contains(at)) plan.CellsToClose.Add(at);
                }
            }
            foreach (PlantFieldSite row in definition.Authored)
                if (row != null && plan.Beds.Any(b => b.KeepOut.Contains(row.At))) plan.AuthoredToRemove.Add(row.Id);

            List<Vector2> before = Roots(definition, ground);
            plan.PlantsBefore = before.Count;
            if (plan.CellsToClose.Count == 0 && plan.AuthoredToRemove.Count == 0) { plan.PlantsAfter = before.Count; return plan; }

            // The field as it would be: the same assets with the cells closed and the authored rows taken off.
            var groundAfter = UnityEngine.Object.Instantiate(ground);
            var definitionAfter = UnityEngine.Object.Instantiate(definition);
            try
            {
                foreach (int at in plan.CellsToClose) map[at] = 255;
                groundAfter.Payload = StPetersBuildingClearance.Encode(map);
                var gone = new HashSet<string>(plan.AuthoredToRemove);
                definitionAfter.Authored = definition.Authored.Where(a => a == null || !gone.Contains(a.Id)).ToArray();
                List<Vector2> after = Roots(definitionAfter, groundAfter);
                plan.PlantsAfter = after.Count;
                var left = new Dictionary<Vector2, int>();
                foreach (Vector2 p in after) left[p] = left.TryGetValue(p, out int n) ? n + 1 : 1;
                foreach (Vector2 p in before)
                {
                    if (left.TryGetValue(p, out int n) && n > 0) { left[p] = n - 1; continue; }
                    var (bed, k) = plan.Beds.OrderBy(b => Vector2.Distance(b.KeepOut.center, p)).First();
                    int c = Mathf.FloorToInt((p.x - ground.Origin.x) / cell), r = Mathf.FloorToInt((p.y - ground.Origin.y) / cell);
                    plan.Removed.Add(new Removal { Id = $"cell({c},{r})", Root = p, BedId = bed.Id, Inside = k.Contains(p) });
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(groundAfter);
                UnityEngine.Object.DestroyImmediate(definitionAfter);
            }
            return plan;
        }

        /// <summary>Plan, and with <paramref name="apply"/> write the ground grid and the field's authored list.</summary>
        public static Plan Run(bool apply)
        {
            var definition = AssetDatabase.LoadAssetAtPath<PlantFieldDefinition>(StPetersBuildingClearance.DefinitionPath)
                ?? throw new InvalidOperationException(StPetersBuildingClearance.DefinitionPath + " does not load.");
            var ground = AssetDatabase.LoadAssetAtPath<PlantFieldGroundData>(StPetersBuildingClearance.GroundPath)
                ?? throw new InvalidOperationException(StPetersBuildingClearance.GroundPath + " does not load.");
            Plan plan = Work(definition, ground);
            if (apply && plan.CellsToClose.Count > 0)
            {
                byte[] map = ground.Decode();
                foreach (int at in plan.CellsToClose) map[at] = 255;
                ground.Payload = StPetersBuildingClearance.Encode(map);
                EditorUtility.SetDirty(ground);
                AssetDatabase.SaveAssetIfDirty(ground);
            }
            if (apply && plan.AuthoredToRemove.Count > 0)
            {
                var gone = new HashSet<string>(plan.AuthoredToRemove);
                definition.Authored = definition.Authored.Where(a => a == null || !gone.Contains(a.Id)).ToArray();
                EditorUtility.SetDirty(definition);
                AssetDatabase.SaveAssetIfDirty(definition);
            }
            Debug.Log((apply ? "APPLIED " : "DRY RUN, nothing written ") + plan.Describe());
            return plan;
        }

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Picking Bed Plant Clearing (dry run)")]
        static void DryRunMenu() => Run(false);

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Apply the Picking Bed Plant Clearing")]
        static void ApplyMenu()
        {
            if (EditorUtility.DisplayDialog("Picking bed plant clearing", "Close the plant field's ground under the placed beds?", "Apply", "Cancel"))
                Run(true);
        }

        /// <summary>Batch: <c>-executeMethod HiddenHarbours.App.Editor.StPetersPickingBedClearance.DryRunBatch</c>.</summary>
        public static void DryRunBatch() => Batch(false);

        /// <summary>Batch: <c>-executeMethod HiddenHarbours.App.Editor.StPetersPickingBedClearance.ApplyBatch</c>.</summary>
        public static void ApplyBatch() => Batch(true);

        static void Batch(bool apply)
        {
            bool ok;
            try { Run(apply); ok = true; }
            catch (Exception e) { Debug.LogError($"[{StepName}] FAILED: {e}"); ok = false; }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
#endif
