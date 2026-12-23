#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;
using K = HiddenHarbours.App.Editor.NineMileCreekKeyScenePieces;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>Nine Mile Creek's main street, placed.</b> One named step, <c>31-main-street</c>: it switches the main street's
    /// record on (<c>Placed: 1</c>, its <c>PlacementIds</c> the rows that stand) and writes one root,
    /// <c>NmcKeyScene_nmc_main_street</c>, whole, through the key-scene pieces step's own placer (step 21's resolution,
    /// sorting, walls, fittings and lit glass), so the street stands exactly as every other creek key scene does.
    ///
    /// <para><b>What stands.</b> Every row of today's variant that a picture draws: the town bake's blocks, the square's
    /// pieces and the street props (<c>Town/nmcMainStreet.today.json</c>), the restaurant and bar from its Def under its
    /// own id, with the missing-buildings bake's lit panes. Left out, and reported: the rows other steps own (the
    /// chandlery, step 27, the post office, step 28, and the boat gear wholesaler, step 22, on the east block's lot,
    /// already stand); the cars, which the bake drew for reference only
    /// (vehicles are driveable meshes) and the road fleet's vans and pickup; and the shared set pieces kit's benches,
    /// picnic tables and street lamps, which no picture of this scene draws yet.</para>
    ///
    /// <para><b>The sort line</b> is the bake's <c>sortY</c>: a block's front wall foot, a prop's south edge. That is the
    /// rule the street's two standing neighbours keep (the chandlery and the post office sort at their front wall's foot)
    /// and the one the bake's README recommends: on the record's line (porches and awnings included) a walker on the walk
    /// sorts behind the whole front. The record's <c>SortY</c> stays as data.</para>
    ///
    /// <para>It deletes nothing outside its root, and writes no runtime code, save, Def or art. A second plan is empty.</para>
    /// </summary>
    public static class NineMileCreekMainStreet
    {
        public const string Step = "31-main-street";
        public const string SceneId = "keyscene.nmc_main_street";
        public const string RecordPath = K.KeySceneFolder + "/KeyScene_nmc_main_street.asset";
        public const string PatchFolder = "artifacts/nmc-main-street";

        /// <summary>The east block's lot, which the boat gear wholesaler (step 22) took over: "the placement then takes
        /// this building rather than doubling it" (<see cref="NmcBuildingShells.BoatGearWholesaler"/>).</summary>
        public const string EastBlockId = "structure.nmc_main_street_east_block";

        /// <summary>The street's rows another step stands, never placed twice.</summary>
        public static readonly string[] OwnedByOtherSteps = { NmcMainStreetShops.ChandleryId, NmcMainStreetShops.PostOfficeId, EastBlockId };

        public static string RootName => K.RootNameFor(SceneId);

        public static KeySceneDef Record() => AssetDatabase.LoadAssetAtPath<KeySceneDef>(RecordPath)
            ?? throw new Refusal($"{Step}: no record at {RecordPath}.");

        /// <summary>The street's plan: every today row that resolves, but the rows other steps own, in record order. The
        /// record's own list is not read (a copy without it is planned), so the plan does not depend on a previous apply.</summary>
        public static K.ScenePlan PlanStreet()
        {
            KeySceneDef record = Record();
            KeySceneDef open = UnityEngine.Object.Instantiate(record);
            try
            {
                open.PlacementIds = Array.Empty<string>();
                K.ScenePlan all = K.PlanScenes(new List<(KeySceneDef, string)> { (open, RecordPath) }).Single();
                var plan = new K.ScenePlan { Scene = record, ScenePath = RecordPath };
                foreach (var p in all.Placed)
                    if (OwnedByOtherSteps.Contains(p.row.Id)) plan.Waiting.Add(p.row);
                    else plan.Placed.Add(p);
                plan.Waiting.AddRange(all.Waiting);
                NmcTownLayer.Dress(plan);
                return plan;
            }
            finally { UnityEngine.Object.DestroyImmediate(open); }
        }

        /// <summary>The record as the step writes it: placed, listing the rows that stand.</summary>
        public static string RecordText(string text, K.ScenePlan plan)
        {
            string ids = plan.Placed.Count == 0 ? "  PlacementIds: []"
                : "  PlacementIds:\n" + string.Join("\n", plan.Placed.Select(p => "  - " + p.row.Id));
            string next = Regex.Replace(text, @"(?m)^  Placed: [01]\r?$", "  Placed: 1");
            next = Regex.Replace(next, @"(?m)^  PlacementIds:(?: \[\])?(?:\r?\n  - [^\r\n]+)*", ids);
            if (!Regex.IsMatch(next, @"(?m)^  Placed: 1\r?$")) throw new Refusal($"{Step}: {RecordPath} has no Placed field.");
            return next;
        }

        /// <summary>The patch on <paramref name="sceneText"/> and, in <paramref name="after"/>, the scene it writes.</summary>
        public static LayerPatch Plan(string sceneText, K.ScenePlan plan, out string after)
        {
            SceneYaml scene = SceneYaml.Parse(sceneText);
            LayerPatch patch = K.PlaceScene(scene, plan, Step);
            after = patch.IsEmpty ? sceneText : patch.Apply(scene).Render();
            return patch;
        }

        public static string Report(K.ScenePlan plan)
        {
            var sb = new StringBuilder();
            sb.Append(plan.Scene.Id).Append(": ").Append(plan.Placed.Count).Append(" placed, ").Append(plan.Waiting.Count).Append(" not placed here\n");
            foreach (var g in plan.Placed.GroupBy(p => p.art.Route).OrderBy(g => g.Key, StringComparer.Ordinal))
                sb.Append("  placed from ").Append(g.Key).Append(": ").Append(g.Count()).Append('\n');
            sb.Append("  with lit glass: ").Append(plan.Placed.Count(p => p.art.Glow != null)).Append('\n');
            foreach (var g in plan.Waiting.GroupBy(w => OwnedByOtherSteps.Contains(w.Id) ? "owned by another step" : w.Kind + " " + w.Piece)
                         .OrderBy(g => g.Key, StringComparer.Ordinal))
                sb.Append("  not placed (").Append(g.Key).Append("): ").Append(string.Join(", ", g.Select(w => w.Id))).Append('\n');
            return sb.ToString();
        }

        // =====================================================================================================
        //  The menu and the batch entries
        // =====================================================================================================

        [MenuItem("Hidden Harbours/Nine Mile Creek Layers/Main street (dry run)")]
        public static void DryRun() => Run(apply: false);

        [MenuItem("Hidden Harbours/Nine Mile Creek Layers/Apply main street")]
        public static void Apply() => Run(apply: true);

        public static void DryRunCli() => Cli(() => Run(apply: false));

        /// <summary>Applies the step, then applies it again: the second run must leave the scene's and the record's bytes
        /// as the first left them, and a third plan must be empty. Writes the hashes beside the patches.</summary>
        public static void ApplyTwiceCli() => Cli(() =>
        {
            Run(apply: true);
            string first = Sha(NineMileCreekLayerRefresh.ScenePath) + " " + Sha(RecordPath);
            Run(apply: true);
            string second = Sha(NineMileCreekLayerRefresh.ScenePath) + " " + Sha(RecordPath);
            File.WriteAllText(Path.Combine(PatchFolder, Step + ".apply-twice.txt"), first + "\n" + second + "\n", new UTF8Encoding(false));
            if (first != second) throw new Refusal(Step + ": the second apply changed the scene's or the record's bytes.");
            if (!Plan(File.ReadAllText(NineMileCreekLayerRefresh.ScenePath), PlanStreet(), out _).IsEmpty)
                throw new Refusal(Step + ": a plan on the applied scene is not empty.");
            Debug.Log("[" + Step + "] APPLIED twice; the second changed nothing (" + second + ").");
        });

        static string Sha(string path)
        {
            using var sha = SHA256.Create();
            return string.Concat(sha.ComputeHash(File.ReadAllBytes(path)).Select(b => b.ToString("x2")));
        }

        static void Cli(Action run)
        {
            try
            {
                run();
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        public static LayerPatch Run(bool apply)
        {
            string path = NineMileCreekLayerRefresh.ScenePath;
            if (apply)
                for (int i = 0; i < SceneManager.sceneCount; i++)
                    if (SceneManager.GetSceneAt(i).path == path)
                        throw new Refusal("NineMileCreek is open. Close it before applying text patches.");
            string before = File.ReadAllText(path);
            K.ScenePlan plan = PlanStreet();
            LayerPatch patch = Plan(before, plan, out string after);
            // idempotent: the same plan twice, and nothing left to do on the scene it writes
            LayerPatch twice = Plan(before, PlanStreet(), out string after2);
            if (twice.ToYaml() != patch.ToYaml() || after2 != after) throw new Refusal(Step + ": two plans differ.");
            if (!Plan(after, PlanStreet(), out _).IsEmpty) throw new Refusal(Step + ": a second plan on the planned scene is not empty.");
            string record = File.ReadAllText(RecordPath), recordAfter = RecordText(record, plan);
            if (RecordText(recordAfter, plan) != recordAfter) throw new Refusal(Step + ": the record's edit is not stable.");
            Directory.CreateDirectory(PatchFolder);
            var utf8 = new UTF8Encoding(false);
            string summary = patch.Summary() + "\n" + (recordAfter == record ? "record: unchanged" : "record: Placed 1, " + plan.Placed.Count.ToString(CultureInfo.InvariantCulture) + " PlacementIds")
                             + "\n\n" + Report(plan) + (apply ? "" : "DRY RUN: neither the scene nor the record was written.\n");
            File.WriteAllText(Path.Combine(PatchFolder, NineMileCreekGroundSteps.PatchFileName(patch)), patch.ToYaml(), utf8);
            File.WriteAllText(Path.Combine(PatchFolder, Step + ".summary.txt"), summary, utf8);
            if (apply)
            {
                if (after != before) File.WriteAllText(path, after, utf8);
                if (recordAfter != record)
                {
                    File.WriteAllText(RecordPath, recordAfter, utf8);
                    AssetDatabase.ImportAsset(RecordPath, ImportAssetOptions.ForceUpdate);
                }
            }
            Debug.Log("[" + Step + "] " + (apply ? "Applied" : "Dry run") + ":\n" + summary);
            return patch;
        }
    }
}
#endif
