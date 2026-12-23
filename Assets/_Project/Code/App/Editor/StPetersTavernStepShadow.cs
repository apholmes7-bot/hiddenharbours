#if UNITY_EDITOR
using System;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The tavern's step throws a step's shadow, not a wall's</b>: ONE named step on the tavern prefab
    /// (<see cref="StPetersTavern.PrefabPath"/>), dry run first, that gives the shell a <see cref="SunCastFloor"/> at
    /// its front wall's foot and nothing else.
    ///
    /// <para>The shell takes its sun shadow at run time (<see cref="SunCasterInstaller"/>, the building class). Its
    /// pivot is the centre of its ground footprint, so its front wall is drawn below the pivot and rakes south as the
    /// band along the front; the planked entry steps are drawn out below that wall's foot, and raked the same way they
    /// laid a step-wide slab of shade, as tall as the wall's, across the road. Below the floor the picture casts
    /// nothing, so the band runs straight past the steps and the road beyond them stays in sun.</para>
    ///
    /// <para>The floor is measured, never typed: the distance from the shell's pivot down to the door's threshold
    /// on the front wall (<see cref="BuildingInterior.DoorWorld"/>, the bake's own door anchor), on the sprite's
    /// pixel grid. The scene is not touched: it holds an instance of the prefab. Applying twice writes nothing the
    /// second time.</para>
    /// </summary>
    public static class StPetersTavernStepShadow
    {
        public const string StepName = "TavernStepShadow";
        const string Log = "[TavernStepShadow]";

        /// <summary>The floor for a shell standing on <paramref name="building"/>: its pivot down to the door's
        /// threshold, in the shell's local units, taken down to the next line of its sprite's pixel grid. Refuses when the door is not
        /// on the wall below the pivot (a building facing away has no front wall drawn under it).</summary>
        public static float MeasureFloor(GameObject building)
        {
            var shell = building.GetComponent<SpriteRenderer>()
                        ?? throw new StPetersLayerRefresh.Refusal($"{StepName}: the tavern root has no shell renderer.");
            if (shell.sprite == null) throw new StPetersLayerRefresh.Refusal($"{StepName}: the tavern shell has no sprite.");
            var interior = building.GetComponent<BuildingInterior>()
                           ?? throw new StPetersLayerRefresh.Refusal($"{StepName}: the tavern root has no BuildingInterior.");
            float scale = Mathf.Abs(shell.transform.lossyScale.y);
            if (!(scale > 1e-6f)) throw new StPetersLayerRefresh.Refusal($"{StepName}: the tavern shell has no height.");
            float below = (shell.transform.position.y - interior.DoorWorld.y) / scale;
            if (!(below > 0f))
                throw new StPetersLayerRefresh.Refusal($"{StepName}: the tavern's door ({below:0.###} below the pivot) is not on a wall drawn below it.");
            float ppu = shell.sprite.pixelsPerUnit;
            // Up to the next whole art pixel BELOW the threshold, never above it: the wall's own last row of pixels
            // (the threshold falls inside it) keeps casting, so the band along the front stays whole.
            return ppu > 0f ? Mathf.Ceil(below * ppu - 1e-3f) / ppu : below;
        }

        /// <summary>Plan the floor on <paramref name="building"/>; with <paramref name="apply"/>, write it.
        /// Returns the number of changes.</summary>
        public static int Stand(GameObject building, bool apply, StringBuilder log)
        {
            float floor = MeasureFloor(building);
            var have = building.GetComponent<SunCastFloor>();
            bool same = have != null && Mathf.Approximately(have.MetresBelowPivot, floor);
            string what = have == null ? "Added" : same ? "Unchanged" : "Updated";
            log.Append($"{Log}   {what,-9} SunCastFloor on the shell: {floor:0.#####} below the pivot\n");
            if (same) return 0;
            if (apply)
            {
                if (have == null) have = building.AddComponent<SunCastFloor>();
                have.Configure(floor);
                EditorUtility.SetDirty(have);
            }
            return 1;
        }

        /// <summary>For <see cref="StPetersTavern"/>'s prefab build: stand the floor on a tavern being built.</summary>
        public static void StandInBuild(GameObject building) => Stand(building, apply: true, new StringBuilder());

        /// <summary>Plan the step against the prefab on disk; with <paramref name="apply"/>, write exactly that.</summary>
        public static int RunPrefab(bool apply, StringBuilder log)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(StPetersTavern.PrefabPath);
            try
            {
                int n = Stand(root, apply, log);
                if (apply && n > 0)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, StPetersTavern.PrefabPath, out bool saved);
                    if (!saved) throw new StPetersLayerRefresh.Refusal($"{StepName}: could not save {StPetersTavern.PrefabPath}.");
                }
                return n;
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        [MenuItem("Hidden Harbours/World/St Peters Tavern/Step Shadow (dry run)")]
        public static void DryRun() => Run(false);

        [MenuItem("Hidden Harbours/World/St Peters Tavern/Step Shadow (apply)")]
        public static void Apply() => Run(true);

        /// <summary>Plan; on <paramref name="apply"/>, write, then plan again and refuse unless that plan is empty.</summary>
        public static int Run(bool apply)
        {
            var log = new StringBuilder();
            log.Append($"{Log} {StepName} {(apply ? "apply" : "dry run")} on {StPetersTavern.PrefabPath}\n");
            int n = RunPrefab(apply, log);
            if (apply)
            {
                AssetDatabase.SaveAssets();
                var again = new StringBuilder();
                int second = RunPrefab(false, again);
                log.Append($"{Log} second plan on what was written: {second} change(s)\n").Append(again);
                if (second != 0) throw new StPetersLayerRefresh.Refusal($"{StepName}: a second run would still write {second} thing(s); not idempotent.");
            }
            log.Append($"{Log} {n} thing(s) {(apply ? "written" : "would be written")}.");
            Debug.Log(log.ToString());
            return n;
        }

        /// <summary>Batch: the dry run. <c>-executeMethod HiddenHarbours.App.Editor.StPetersTavernStepShadow.DryRunBatch</c></summary>
        public static void DryRunBatch() => Batch(false);

        /// <summary>Batch: the dry run, then apply, then plan again and fail if the second run would write anything.
        /// <c>-executeMethod HiddenHarbours.App.Editor.StPetersTavernStepShadow.ApplyBatch</c></summary>
        public static void ApplyBatch() => Batch(true);

        static void Batch(bool apply)
        {
            try
            {
                Run(false);
                if (apply) Run(true);
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError($"{Log} FAILED: " + e);
                EditorApplication.Exit(1);
            }
        }
    }
}
#endif
