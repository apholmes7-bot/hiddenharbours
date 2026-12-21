#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The landing's ladder and fender strings meet the water where its lobster boat does</b> (named step
    /// <see cref="FittingsWaterlineStep"/>; director, 2026-12-20: "hiding the underwater part of the St Peters
    /// wharf ladder and fenders").
    ///
    /// <para>Each hung ladder and fender string is cut at the live tide by its own height map
    /// (<see cref="HiddenHarbours.Art.TidalFaceWaterline"/>), read down from a datum. Behind the island lobster
    /// boat's berth the deck's datum ran them on below her waterline, over the water and through her cut hull.
    /// This step sets every hung <c>Fitting_ladder</c> and <c>Fitting_tyre</c> under the
    /// <see cref="StPetersWharf.RootName"/> root to <see cref="StPetersWharf.HungFittingDatumMetres"/>: her line
    /// for the fittings within her length of her berth, the deck for the rest (so those are not edited). Only the
    /// <c>_heightDecode</c> datum changes; the lip, its elevation (which the sun casters read) and everything else
    /// stay. The steps that write these fittings (Fenders, Extension, the builder) write the same datum, so each
    /// stays idempotent.</para>
    ///
    /// <para>The dry run writes only the patch file under <see cref="PatchFolder"/> and prints the change; it never
    /// writes the scene. A second plan on the result is empty.</para>
    /// </summary>
    public static partial class StPetersLayerRefresh
    {
        public const string FittingsWaterlineStep = "wharf-fittings-waterline";
        static readonly string[] WaterlineFittingNames = { "Fitting_ladder", FenderFittingName };
        const string WaterlineScript = "HiddenHarbours.Art.TidalFaceWaterline";

        /// <summary>A hung face's <c>TidalFaceWaterline</c> text with its datum set for a fitting at world
        /// <paramref name="x"/> (its deck elevation read off its own <c>_lipElevation</c>).</summary>
        internal static string WithHungDatum(string faceText, float x)
        {
            Vector3 decode = ParseVec3(FieldOf(faceText, "_heightDecode"));
            float deck = ParseFloat(FieldOf(faceText, "_lipElevation"));
            return SetField(faceText, "_heightDecode", Vec3Yaml(decode.x, decode.y, -StPetersWharf.HungFittingDatumMetres(x, deck)));
        }

        static string FieldOf(string docText, string key)
        {
            foreach (string line in docText.Split('\n'))
            {
                string t = line.TrimEnd('\r').TrimStart();
                if (t.StartsWith(key + ":", StringComparison.Ordinal)) return t.Substring(key.Length + 1).Trim();
            }
            throw new Refusal($"{FittingsWaterlineStep}: no {key} in a hung face.");
        }

        static float WorldX(SceneYaml scene, Doc go)
        {
            float x = 0f;
            for (Doc t = scene.TransformOf(go); t != null; t = scene.Get(t.FieldRef("m_Father")))
                x += ParseVec3(t.Field("m_LocalPosition")).x;
            return x;
        }

        /// <summary>The patch over a scene: every hung ladder and fender string under the wharf read down from
        /// its datum. Reads; writes nothing.</summary>
        public static LayerPatch PlanFittingsWaterline(SceneYaml scene)
        {
            Doc root = scene.RootNamed(StPetersWharf.RootName);
            var patch = new LayerPatch(FittingsWaterlineStep, StPetersWharf.RootName, root.FileId);
            int found = 0;
            foreach (long id in scene.SubtreeOf(root.FileId))
            {
                Doc go = scene.Get(id);
                if (go == null || go.ClassId != 1 || Array.IndexOf(WaterlineFittingNames, go.Field("m_Name")) < 0) continue;
                Doc face = scene.ComponentsOf(go).SingleOrDefault(c => c.IsScript(WaterlineScript));
                if (face == null) continue;
                found++;
                if (ParseVec3(face.Field("_heightDecode")).z >= 0f)
                    throw new Refusal($"{FittingsWaterlineStep}: {go.Field("m_Name")} &{go.FileId} is not hung from its lip.");
                float x = WorldX(scene, go);
                patch.Edit(face, WithHungDatum(face.Text, x), $"{go.Field("m_Name")}@{F(x)}: TidalFaceWaterline");
            }
            if (found == 0) throw new Refusal($"{FittingsWaterlineStep}: no hung ladder or fender string under {StPetersWharf.RootName}.");
            return patch.Seal(scene);
        }

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Write the Wharf Fittings Waterline Patch (dry run)")]
        static void WriteFittingsWaterlineMenu() { try { RunFittingsWaterline(false); } catch (Refusal r) { Debug.LogError(r.Message); } }

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Apply the Wharf Fittings Waterline Patch to StPeters.unity")]
        static void ApplyFittingsWaterlineMenu()
        {
            if (!EditorUtility.DisplayDialog("Wharf fittings waterline", "Apply the wharf fittings waterline patch to the closed scene file?", "Apply", "Cancel")) return;
            try { RunFittingsWaterline(true); } catch (Refusal r) { Debug.LogError(r.Message); }
        }

        /// <summary>The dry run for <c>-executeMethod</c>: prints the patch, writes no scene.</summary>
        public static void DryRunFittingsWaterlineBatch() => FittingsWaterlineBatch(false);

        /// <summary>The apply for <c>-executeMethod</c>.</summary>
        public static void ApplyFittingsWaterlineBatch() => FittingsWaterlineBatch(true);

        static void FittingsWaterlineBatch(bool apply)
        {
            bool ok;
            try { RunFittingsWaterline(apply); ok = true; }
            catch (Exception e) { Debug.LogError($"[{FittingsWaterlineStep}] FAILED: {e}"); ok = false; }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        public static LayerPatch RunFittingsWaterline(bool apply)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (apply && string.Equals(SceneManager.GetSceneAt(i).path, ScenePath, StringComparison.Ordinal))
                    throw new Refusal("StPeters is open in the editor. Close it first: an open scene would overwrite the file on its next save.");

            string text = File.ReadAllText(ScenePath);
            LayerPatch patch = PlanFittingsWaterline(SceneYaml.Parse(text));
            Directory.CreateDirectory(PatchFolder);
            var utf8 = new UTF8Encoding(false);
            File.WriteAllText(Path.Combine(PatchFolder, patch.Step + ".patch.yaml"), patch.ToYaml(), utf8);
            string after = patch.ApplyTo(text);
            if (!PlanFittingsWaterline(SceneYaml.Parse(after)).IsEmpty)
                throw new Refusal($"{FittingsWaterlineStep}: a second plan still changes documents.");
            if (apply && after != text)
            {
                if (File.ReadAllText(ScenePath) != text) throw new Refusal($"{FittingsWaterlineStep}: the scene changed while planning.");
                File.WriteAllText(ScenePath, after, utf8);
            }
            var berth = StPetersWharf.LandingBerth();
            Debug.Log($"[StPetersLayerRefresh] {(apply ? "applied to " + ScenePath : "dry run, nothing written to the scene")} " +
                      $"(patch in {PatchFolder}):\n{patch.Summary()}\n{FittingsWaterlineStep}: landing berth {berth.position} ±{F(berth.halfLength)} m, " +
                      $"datum there {F(StPetersWharf.HungFittingDatumMetres(berth.position.x, 0f))} m, " +
                      $"{(patch.IsEmpty ? "no change" : patch.Ops.Count + " operations")}");
            return patch;
        }
    }
}
#endif
