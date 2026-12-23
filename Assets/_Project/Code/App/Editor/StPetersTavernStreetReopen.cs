#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The tavern street gives back the ground it no longer needs</b> (stage 3). Stages 1 and 2 closed plant-ground
    /// cells under pieces that have since moved (Basil's sawhorses and anchor at his porch, round 2) and round his
    /// walk before it had stones; those cells show as straight-edged plain patches. This reopens every cell the street
    /// closed that nothing needs closed now, at the value it held before the street.
    ///
    /// <para><b>What it reads.</b> <see cref="LedgerPath"/> lists every cell the two street clearances closed, each
    /// with its value before them (read from the ground asset at the commit before stage 1; the ground changed only in
    /// those two commits since). A cell reopens only when it is still closed, no current street zone closes it
    /// (<see cref="StPetersTavernStreetClearance.Closes"/>), and no building's kept ground holds it
    /// (<see cref="StPetersBuildingClearance"/>: its rooms, 1.5 m round and the rise behind). A cell another step closed
    /// is never in the ledger, so it is never touched.</para>
    ///
    /// <para>Idempotent: a second run reopens nothing. Hand-set plants the clearances took off are not put back (none
    /// stood on these cells).</para>
    /// </summary>
    public static class StPetersTavernStreetReopen
    {
        public const string LedgerPath = StPetersLayerRefresh.TavernStreetFolder + "/TavernStreetGroundBefore.json";

        [Serializable] sealed class Ledger
        {
            public string before;
            public int width, height;
        }

        /// <summary>The ledger's cells: ground index and the value before the street.</summary>
        public static List<(int At, byte Before)> ReadLedger()
        {
            string text = File.ReadAllText(LedgerPath);
            var head = JsonUtility.FromJson<Ledger>(text);
            var ground = AssetDatabase.LoadAssetAtPath<PlantFieldGroundData>(StPetersBuildingClearance.GroundPath);
            if (head == null || head.width != ground.Width || head.height != ground.Height)
                throw new InvalidOperationException($"{LedgerPath} is not for a {ground.Width} x {ground.Height} ground.");
            int open = text.IndexOf("\"cells\"", StringComparison.Ordinal);
            if (open < 0) throw new InvalidOperationException($"{LedgerPath} has no cells.");
            var cells = new List<(int, byte)>();
            int i = text.IndexOf('[', open) + 1;
            while (true)
            {
                int a = text.IndexOf('[', i);
                if (a < 0) break;
                int b = text.IndexOf(']', a);
                string[] parts = text.Substring(a + 1, b - a - 1).Split(',');
                cells.Add((int.Parse(parts[0].Trim()), byte.Parse(parts[1].Trim())));
                i = b + 1;
            }
            return cells;
        }

        public sealed class Plan
        {
            public readonly List<(int At, byte Before)> ToReopen = new List<(int, byte)>();
            public int Ledger, StillNeeded, AlreadyOpen;

            public string Describe() =>
                $"tavern street spare ground: {Ledger} cell(s) in the ledger, {StillNeeded} still needed closed, " +
                $"{AlreadyOpen} open already, {ToReopen.Count} to reopen";
        }

        public static Plan Work()
        {
            var ground = AssetDatabase.LoadAssetAtPath<PlantFieldGroundData>(StPetersBuildingClearance.GroundPath);
            var definition = AssetDatabase.LoadAssetAtPath<PlantFieldDefinition>(StPetersBuildingClearance.DefinitionPath);
            byte[] map = ground.Decode();
            float cell = ground.CellSize;
            List<StPetersTavernStreetClearance.Zone> street = StPetersTavernStreetClearance.Zones();
            var scene = StPetersLayerRefresh.SceneYaml.Parse(File.ReadAllText(StPetersLayerRefresh.ScenePath));
            var buildings = StPetersBuildingClearance.ReadZones(scene).Where(z => !StPetersBuildingClearance.IsException(z.Path)).ToList();
            float halfDiagonal = definition.CellSize * 0.70710678f;
            var plan = new Plan();
            foreach (var (at, before) in ReadLedger())
            {
                plan.Ledger++;
                if (map[at] != 255) { plan.AlreadyOpen++; continue; }
                int x = at % ground.Width, y = at / ground.Width;
                var centre = new Vector2(ground.Origin.x + (x + 0.5f) * cell, ground.Origin.y + (y + 0.5f) * cell);
                if (StPetersTavernStreetClearance.Closes(street, x, y, centre, cell) ||
                    buildings.Any(z => z.Contains(centre, halfDiagonal)))
                {
                    plan.StillNeeded++;
                    continue;
                }
                plan.ToReopen.Add((at, before));
            }
            return plan;
        }

        [MenuItem("Hidden Harbours/World/St Peters/Reopen the Tavern Street's Spare Ground (dry run)")]
        static void DryRunMenu() => Run(false);

        [MenuItem("Hidden Harbours/World/St Peters/Reopen the Tavern Street's Spare Ground")]
        static void ApplyMenu() => Run(true);

        /// <summary>Batch: <c>-executeMethod HiddenHarbours.App.Editor.StPetersTavernStreetReopen.DryRunBatch</c>;
        /// <c>-tsResult &lt;file&gt;</c> receives the report.</summary>
        public static void DryRunBatch() => Batch(false);

        public static void ApplyBatch() => Batch(true);

        static void Batch(bool apply)
        {
            string report; bool ok;
            try { report = Run(apply); ok = true; }
            catch (Exception e) { report = "[tavern-street-reopen] FAILED: " + e; Debug.LogError(report); ok = false; }
            string[] args = System.Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-tsResult");
            if (at >= 0 && at + 1 < args.Length) File.WriteAllText(args[at + 1], report + (ok ? "\nDONE\n" : "\nFAILED\n"));
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        public static string Run(bool apply)
        {
            var log = new StringBuilder();
            Plan plan = Work();
            log.AppendLine((apply ? "APPLY " : "DRY RUN ") + plan.Describe());
            if (apply && plan.ToReopen.Count > 0)
            {
                var ground = AssetDatabase.LoadAssetAtPath<PlantFieldGroundData>(StPetersBuildingClearance.GroundPath);
                byte[] map = ground.Decode();
                foreach (var (at, before) in plan.ToReopen) map[at] = before;
                ground.Payload = StPetersBuildingClearance.Encode(map);
                EditorUtility.SetDirty(ground);
                AssetDatabase.SaveAssetIfDirty(ground);
                Plan again = Work();
                if (again.ToReopen.Count > 0) throw new InvalidOperationException("A second run still has work: " + again.Describe());
                log.AppendLine("second run: " + again.Describe());
            }
            Debug.Log("[StPetersTavernStreetReopen]\n" + log);
            return log.ToString();
        }
    }
}
#endif
