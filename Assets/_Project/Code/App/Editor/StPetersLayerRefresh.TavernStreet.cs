#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The tavern street, stage 1</b> (named step <see cref="TavernStreetStep"/>): the woodshed, the privy and the net
    /// loft west of the tavern, the white cedar at its west corner, a dory turned over across the road and the yard props,
    /// each ONE prefab instance under the root <see cref="TavernStreetRootName"/>. Built the island yard's way
    /// (<see cref="PrefabPieces"/>): which prefab and where come from the <see cref="IslandYardSiteDef"/>s under
    /// <see cref="TavernStreetFolder"/> (written by <see cref="StPetersTavernStreetBuilder"/>), and the scene gains the
    /// root, its transform, and an instance and a stripped transform per piece.
    ///
    /// <para>Its own folder and root, apart from the island yard's and the keel-up dory's, so neither of those steps
    /// sees these pieces. Idempotent: the run plans on the committed text, proves a second plan over the result is empty
    /// and byte-identical, and only then writes. The dry run writes only the patch file under <see cref="PatchFolder"/>
    /// and reports the hash the apply would leave.</para>
    /// </summary>
    public static partial class StPetersLayerRefresh
    {
        public const string TavernStreetStep = "TavernStreet";
        public const string TavernStreetRootName = "StPetersTavernStreet";
        public const string TavernStreetFolder = "Assets/_Project/Data/Regions/StPetersTavernStreet";

        /// <summary>St Peters' tavern street sites: in this region, with a prefab, ordinal id order.</summary>
        public static List<IslandYardSiteDef> PlacedTavernStreetSites() => PlacedSitesIn(TavernStreetFolder, TavernStreetStep);

        /// <summary>The patch over a scene's text, from the authored sites. Reads; writes nothing.</summary>
        public static LayerPatch PlanTavernStreet(string sceneText) =>
            PrefabPieces(SceneYaml.Parse(sceneText), IslandYardPieces(PlacedTavernStreetSites()), TavernStreetStep, TavernStreetRootName,
                         standRooms: true);

        /// <summary>True when the step would change nothing in <paramref name="sceneText"/>: the pieces stand, and
        /// Basil's home row and junction are in the routine tables (stage 2).</summary>
        public static bool TavernStreetIsSettled(string sceneText) =>
            PlanTavernStreet(sceneText).IsEmpty && PlanBasilHouseRoutines(sceneText).IsEmpty;

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Write the Tavern Street Patch (dry run)")]
        static void WriteTavernStreetMenu() { try { RunTavernStreet(false); } catch (Refusal r) { Debug.LogError(r.Message); } }

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Apply the Tavern Street Patch to StPeters.unity")]
        static void ApplyTavernStreetMenu()
        {
            if (!EditorUtility.DisplayDialog("Tavern street", "Apply the tavern street patch (outbuildings, cedar and yard props) to the closed scene file?", "Apply", "Cancel")) return;
            try { RunTavernStreet(true); } catch (Refusal r) { Debug.LogError(r.Message); }
        }

        /// <summary>The dry run for <c>-executeMethod</c>: prints the patch, the pieces and the planned hash, writes no
        /// scene. <c>-tsResult &lt;file&gt;</c> receives the report.</summary>
        public static void DryRunTavernStreetBatch() => TavernStreetBatch(false);

        /// <summary>The apply for <c>-executeMethod</c>.</summary>
        public static void ApplyTavernStreetBatch() => TavernStreetBatch(true);

        static void TavernStreetBatch(bool apply)
        {
            bool ok;
            string report;
            try { report = RunTavernStreet(apply); ok = true; }
            catch (Exception e) { report = $"[{TavernStreetStep}] FAILED: {e}"; Debug.LogError(report); ok = false; }
            string[] args = System.Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-tsResult");
            if (at >= 0 && at + 1 < args.Length) File.WriteAllText(args[at + 1], report + (ok ? "\nDONE\n" : "\nFAILED\n"));
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>The whole step. Apply writes the scene only if the patch changes it, and only after proving that a
        /// second plan over the result is empty and gives the same bytes.</summary>
        public static string RunTavernStreet(bool apply)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (apply && string.Equals(SceneManager.GetSceneAt(i).path, ScenePath, StringComparison.Ordinal))
                    throw new Refusal("StPeters is open in the editor. Close it first: an open scene would overwrite the file on its next save.");

            List<IslandYardSiteDef> sites = PlacedTavernStreetSites();
            string text = File.ReadAllText(ScenePath);
            var sb = new StringBuilder();
            sb.Append($"{(apply ? "APPLY" : "DRY RUN")} {ScenePath} {text.Length} chars, sha256 {Sha(text)}\n");
            LayerPatch patch = PlanTavernStreet(text);
            Directory.CreateDirectory(PatchFolder);
            var utf8 = new UTF8Encoding(false);
            File.WriteAllText(Path.Combine(PatchFolder, patch.Step + ".patch.yaml"), patch.ToYaml(), utf8);
            string placed = patch.ApplyTo(text);
            // Stage 2: Basil's home row and junction, planned on the scene with his house standing.
            LayerPatch routines = PlanBasilHouseRoutines(placed);
            File.WriteAllText(Path.Combine(PatchFolder, routines.Step + ".patch.yaml"), routines.ToYaml(), utf8);
            string after = routines.ApplyTo(placed);
            LayerPatch again = PlanTavernStreet(after), againRoutines = PlanBasilHouseRoutines(after);
            if (!again.IsEmpty) throw new Refusal($"{TavernStreetStep}: a second plan still has {again.Ops.Count} operations.");
            if (!againRoutines.IsEmpty) throw new Refusal($"{BasilHouseRoutinesStep}: a second plan still has {againRoutines.Ops.Count} operations.");
            if (again.ApplyTo(after) != after || againRoutines.ApplyTo(after) != after)
                throw new Refusal($"{TavernStreetStep}: a second apply is not byte-identical.");
            sb.Append($"{TavernStreetStep}: {sites.Count} pieces, {(patch.IsEmpty ? "no change" : patch.Ops.Count + " operations")}\n")
              .Append(string.Concat(patch.Ops.Select(o => "  " + o.Kind + " " + o.Name + "\n")))
              .Append($"{BasilHouseRoutinesStep}: {(routines.IsEmpty ? "no change" : routines.Ops.Count + " operations")}\n")
              .Append(string.Concat(routines.Ops.Select(o => "  " + o.Kind + " " + o.Name + "\n")))
              .Append(DescribeIslandYard(sites).TrimStart('\n')).Append('\n')
              .Append($"planned scene sha256 {Sha(after)}; a second plan on it is empty and byte-identical\n");
            if (apply && after != text)
            {
                if (File.ReadAllText(ScenePath) != text) throw new Refusal($"{TavernStreetStep}: the scene changed while planning.");
                File.WriteAllText(ScenePath, after, utf8);
            }
            sb.Append($"scene now sha256 {Sha(File.ReadAllText(ScenePath))}{(apply ? "" : " (dry run: unchanged)")}\n");
            Debug.Log("[StPetersLayerRefresh] tavern street\n" + sb);
            return sb.ToString();
        }
    }
}
#endif
