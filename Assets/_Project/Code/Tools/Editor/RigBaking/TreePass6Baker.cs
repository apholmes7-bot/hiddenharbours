using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace HiddenHarbours.Tools.RigBaking
{
    /// <summary>What one pass-6 bake wrote.</summary>
    public sealed class TreePass6BakeResult
    {
        public string EngineName;
        public readonly List<string> Sheets = new List<string>();
        public string ContractPath;
        public long PngBytes;
        public long RawBytes;
        public double TotalMilliseconds;
        /// <summary>What the clean-up changed, one line a shape.</summary>
        public readonly List<string> CleanUp = new List<string>();
    }

    /// <summary>
    /// <b>The pass-6 tree bake: the mature sheets into <see cref="TreeKit6Catalog.SheetsRoot"/>.</b> Runs the rig
    /// unmodified in the editor's script host (ADR 0021) with the three sources it reads first, then the glue
    /// (<see cref="TreeKit6Catalog.GlueScriptPath"/>) that does the rig harness's work synchronously, one species at
    /// a time. Writes, per species, each mature shape's five sheets and the ramp table, then Trees6.json, then
    /// import-locks every sheet (<see cref="TreeKit6Import"/>).
    ///
    /// <para><b>Refuses before writing anything</b> when the rig is not the one the Defs were written from (its
    /// SHA-256 against <see cref="TreeSpeciesDef.RigSha256"/>), when the glue is not the version this reads, or when
    /// a sheet comes back a size the Defs do not give. It never writes into pass 4's folder, never touches a scene,
    /// and running it twice gives the same files (sprite ids are kept, so a re-bake is no .meta churn).</para>
    ///
    /// <para><see cref="Plan"/> is the dry run: every path the bake would write, and the texture memory.</para>
    /// </summary>
    public static class TreePass6Baker
    {
        private const string MenuRoot = "Hidden Harbours/Art/Trees pass 6/";
        private const string G = TreeKit6Catalog.GlueGlobal;

        [MenuItem(MenuRoot + "Bake mature sheets")]
        private static void BakeMenu()
        {
            try
            {
                TreePass6BakeResult r = Bake(progress: (what, f) =>
                    EditorUtility.DisplayProgressBar("Tree pass 6 bake", what, f));
                Debug.Log($"[TreePass6Baker] {r.Sheets.Count} sheets + {TreeKit6Catalog.ContractFileName}, " +
                          $"{r.PngBytes / 1048576.0:F1} MB of PNG, {r.RawBytes / 1048576.0:F1} MB raw, " +
                          $"{r.TotalMilliseconds / 1000.0:F1} s on {r.EngineName}.");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        /// <summary>The command-line bake: <c>-batchmode -executeMethod
        /// HiddenHarbours.Tools.RigBaking.TreePass6Baker.BakeFromCommandLine</c>. Exits 0 on a full bake, 1 on any
        /// refusal or error, so a script can tell the two apart.</summary>
        public static void BakeFromCommandLine()
        {
            int code = 1;
            try
            {
                TreePass6BakeResult r = Bake(progress: (what, f) => Debug.Log($"[TreePass6Baker] {f:P0} {what}"));
                Debug.Log($"[TreePass6Baker] {r.Sheets.Count} sheets + {TreeKit6Catalog.ContractFileName}, " +
                          $"{r.PngBytes / 1048576.0:F1} MB of PNG, {r.RawBytes / 1048576.0:F1} MB raw, " +
                          $"{r.TotalMilliseconds / 1000.0:F1} s on {r.EngineName}. Clean-up v{TreeSheetCleanup.Version}:\n" +
                          string.Join("\n", r.CleanUp));
                code = 0;
            }
            catch (Exception e)
            {
                Debug.LogError($"[TreePass6Baker] bake refused: {e}");
            }
            EditorApplication.Exit(code);
        }

        /// <summary>The street trees' own size, from the command line. The full-grown sheets are not touched.</summary>
        [MenuItem(MenuRoot + "Bake street size")]
        public static void BakeStreetSize()
        {
            TreePass6BakeResult r = Bake(TreeKit6Catalog.StreetSpecies, stages: new[] { TreeKit6Catalog.StreetStage });
            Debug.Log($"[TreePass6Baker] street size: {r.Sheets.Count} sheets, {r.PngBytes / 1048576.0:F1} MB of PNG, {r.RawBytes / 1048576.0:F1} MB raw");
        }

        [MenuItem(MenuRoot + "Dry run (list what the bake writes)")]
        private static void DryRunMenu()
        {
            var plan = Plan(TreeKit6Catalog.LoadDefs(), out long bytes, out long rawBytes);
            Debug.Log($"[TreePass6Baker] dry run: {plan.Count} files, runtime texture memory " +
                      $"{bytes / 1e6:F2} MB as imported ({rawBytes / 1e6:F2} MB at the rig's raw count)\n" +
                      string.Join("\n", plan));
        }

        /// <summary>Every asset path the bake writes for these Defs, in order, and the runtime texture memory of the
        /// sheets: as imported (each channel's Standalone format), and at the rig's raw count with the shadow
        /// casters.</summary>
        public static List<string> Plan(IEnumerable<TreeSpeciesDef> defs, out long bytes, out long rawBytes)
        {
            var paths = new List<string>();
            bytes = 0; rawBytes = 0;
            foreach (TreeSpeciesDef def in defs)
            {
                foreach (string stem in TreeKit6Catalog.BakeSheetStems(def)) paths.Add(TreeKit6Catalog.SheetPath(stem));
                bytes += TreeKit6Catalog.ImportedBytes(def, TreeKit6Catalog.BakeStages);
                rawBytes += TreeKit6Catalog.TextureBytes(def, TreeKit6Catalog.BakeStages, withShadow: true);
            }
            paths.Add(TreeKit6Catalog.SheetsRoot + TreeKit6Catalog.ContractFileName);
            return paths;
        }

        /// <summary>The SHA-256 of a rig source with LF line endings, as the sidecars record it.</summary>
        public static string RigSha256(string repoRelativePath)
        {
            string text = File.ReadAllText(Path.Combine(RigCatalog.RepoRoot, repoRelativePath)).Replace("\r\n", "\n");
            using var sha = SHA256.Create();
            byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(text));
            var sb = new StringBuilder(hash.Length * 2);
            foreach (byte b in hash) sb.Append(b.ToString("x2", CultureInfo.InvariantCulture));
            return sb.ToString();
        }

        public static TreePass6BakeResult Bake(IReadOnlyList<string> species = null, Action<string, float> progress = null,
                                               IReadOnlyList<string> stages = null)
        {
            bool whole = stages == null;
            stages ??= TreeKit6Catalog.BakeStages;
            var total = Stopwatch.StartNew();
            string folder = TreeKit6Catalog.SheetsRoot.TrimEnd('/');
            if (string.Equals(folder, TreeKitCatalog.TreesRoot.TrimEnd('/'), StringComparison.Ordinal))
                throw new InvalidOperationException("The pass-6 bake never writes into pass 4's folder.");

            TreeSpeciesDef[] defs = TreeKit6Catalog.LoadDefs()
                .Where(d => species == null || species.Contains(d.SpeciesKey)).ToArray();
            if (defs.Length == 0) throw new InvalidOperationException("No pass-6 species Defs to bake.");

            string sha = RigSha256(TreeKit6Catalog.RigScriptPath);
            foreach (TreeSpeciesDef d in defs)
                if (!string.Equals(d.RigSha256, sha, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException(
                        $"{d.Id} was written from rig {d.RigSha256} but {TreeKit6Catalog.RigScriptPath} is {sha}. " +
                        "Regenerate the Defs (node tools/tree-pass-6/defs.mjs) before baking; nothing was written.");

            var result = new TreePass6BakeResult();
            using IRigScriptHost host = RigScriptHostFactory.Create();
            result.EngineName = host.EngineName;
            foreach (string src in TreeKit6Catalog.Prerequisites
                         .Concat(new[] { TreeKit6Catalog.RigScriptPath, TreeKit6Catalog.GlueScriptPath }))
                host.Execute(File.ReadAllText(Path.Combine(RigCatalog.RepoRoot, src)));
            if (!host.EvaluateBool($"typeof globalThis.{G} === 'object' && globalThis.{G} !== null"))
                throw new InvalidOperationException($"{TreeKit6Catalog.GlueScriptPath} did not install {G}.");
            int version = (int)host.EvaluateNumber($"{G}.VERSION");
            if (version != TreeKit6Catalog.GlueVersion)
                throw new InvalidOperationException($"The glue is version {version}; this baker reads {TreeKit6Catalog.GlueVersion}.");

            host.Execute($"{G}.begin({Js(TreeKit6Catalog.SheetsRoot)});");
            Directory.CreateDirectory(Path.Combine(RigCatalog.RepoRoot, folder));

            // Render and check one species, then write it: the heaviest (the oak) holds about 30 MB at once.
            for (int i = 0; i < defs.Length; i++)
            {
                TreeSpeciesDef def = defs[i];
                progress?.Invoke(def.SpeciesKey, (float)i / defs.Length);
                // The glue makes every rig sheet (mask and snow too, which the clean-up reads and nothing imports) and
                // the ramp table; the clean-up below makes the shadow caster.
                var expected = new HashSet<string>(stages
                                                       .SelectMany(st => def.Shapes.SelectMany(sh => TreeKit6Catalog.Channels
                                                           .Select(r => TreeKit6Catalog.StemFor(def.SpeciesKey, st, sh, r.Channel))))
                                                       .Append(TreeKit6Catalog.RampStem(def.SpeciesKey))
                                                       .Select(TreeKit6Catalog.SheetPath),
                                                   StringComparer.Ordinal);
                string listJson = host.EvaluateString(
                    $"{G}.species({Js(def.SpeciesKey)}, {JsArray(stages)})");
                var pending = new List<(string path, int w, int h, byte[] rgba)>();
                foreach (object o in (List<object>)MiniJson.Parse(listJson))
                {
                    string path = MiniJson.String(o, "path");
                    int w = MiniJson.Int(o, "w"), h = MiniJson.Int(o, "h");
                    if (!expected.Remove(path))
                        throw new InvalidOperationException($"The glue made {path}, which the Defs do not name; nothing of {def.Id} was written.");
                    AssertSize(def, path, w, h);
                    byte[] rgba = host.EvaluateBytes($"{G}.take({Js(path)})");
                    if (rgba.Length != w * h * 4)
                        throw new InvalidOperationException($"{path} came back {rgba.Length} bytes, expected {w * h * 4}.");
                    pending.Add((path, w, h, rgba));
                }
                if (expected.Count > 0)
                    throw new InvalidOperationException($"The glue did not make {string.Join(", ", expected)}; nothing of {def.Id} was written.");
                CleanUp(def, pending, result, stages);
                var written = new HashSet<string>(TreeKit6Catalog.BakeSheetStems(def, stages).Select(TreeKit6Catalog.SheetPath),
                                                  StringComparer.Ordinal);
                foreach (var p in pending)
                {
                    if (!written.Contains(p.path)) continue;   // mask and snow: read by the clean-up, never imported
                    result.PngBytes += WritePng(p.path, p.w, p.h, p.rgba);
                    result.RawBytes += p.rgba.Length;
                    result.Sheets.Add(p.path);
                }
            }

            result.ContractPath = TreeKit6Catalog.SheetsRoot + TreeKit6Catalog.ContractFileName;
            if (whole) File.WriteAllText(Path.Combine(RigCatalog.RepoRoot, result.ContractPath), host.EvaluateString($"{G}.json()"));

            AssetDatabase.Refresh();
            foreach (TreeSpeciesDef def in defs)
                foreach (string stem in TreeKit6Catalog.BakeSheetStems(def, stages))
                    TreeKit6Import.ImportLock(TreeKit6Catalog.SheetPath(stem), def);

            total.Stop();
            result.TotalMilliseconds = total.Elapsed.TotalMilliseconds;
            return result;
        }

        /// <summary>The clean-up (<see cref="TreeSheetCleanup"/>) on each shape's five sheets, in place, then its shadow
        /// caster added to what is written.</summary>
        private static void CleanUp(TreeSpeciesDef def, List<(string path, int w, int h, byte[] rgba)> pending,
                                    TreePass6BakeResult result, IReadOnlyList<string> stages)
        {
            var byPath = pending.ToDictionary(p => p.path, StringComparer.Ordinal);
            foreach (string stage in stages)
            {
                TreeStageRow row = def.Stage(stage);
                foreach (string shape in def.Shapes)
                {
                    string P(TreeKit6Catalog.Channel c) => TreeKit6Catalog.SheetPath(TreeKit6Catalog.StemFor(def.SpeciesKey, stage, shape, c));
                    var form = byPath[P(TreeKit6Catalog.Channel.Form)];
                    TreeSheetCleanup.Counts n = TreeSheetCleanup.Apply(
                        byPath[P(TreeKit6Catalog.Channel.Albedo)].rgba, byPath[P(TreeKit6Catalog.Channel.Mask)].rgba,
                        byPath[P(TreeKit6Catalog.Channel.Normal)].rgba, form.rgba, byPath[P(TreeKit6Catalog.Channel.Snow)].rgba,
                        form.w, form.h);
                    int raised = TreeSheetCleanup.PackSnowIntoNormal(form.rgba, byPath[P(TreeKit6Catalog.Channel.Normal)].rgba,
                                                                     byPath[P(TreeKit6Catalog.Channel.Snow)].rgba, form.w, form.h);
                    result.CleanUp.Add($"{def.SpeciesKey} {stage} {shape}: {n}, snow packed ({raised} raised from 0)");
                    pending.Add((P(TreeKit6Catalog.Channel.Shadow), form.w, form.h,
                                 TreeSheetCleanup.ShadowCaster(form.rgba, form.w, form.h, row.CellW)));
                }
            }
        }

        /// <summary>A sheet must be the rest-sheet size the Defs give for its stage; a ramp table four px a column it has
        /// (24, or 28 with the apple's fruit) by its rows.</summary>
        private static void AssertSize(TreeSpeciesDef def, string path, int w, int h)
        {
            string stem = Path.GetFileNameWithoutExtension(path);
            if (stem == TreeKit6Catalog.RampStem(def.SpeciesKey))
            {
                int rampW = TreeKit6Catalog.RampTableWidthOf(def);
                if (w != rampW || h != def.RampRows.Length)
                    throw new InvalidOperationException($"{path} is {w}x{h}; the Def gives {rampW}x{def.RampRows.Length}.");
                return;
            }
            TreeStageRow stage = def.Stages.FirstOrDefault(s => stem.StartsWith(def.SpeciesKey + "_" + s.Stage + "_", StringComparison.Ordinal));
            if (stage == null || stage.RestSheetW != w || stage.RestSheetH != h)
                throw new InvalidOperationException(
                    $"{path} is {w}x{h}; the Def gives {(stage == null ? "no stage" : stage.RestSheetW + "x" + stage.RestSheetH)}.");
        }

        /// <summary>The rig hands rows top first; a Texture2D fills from the bottom row, so the rows are turned over
        /// and the PNG reads as the rig drew it (ramp row 0 is the top line).</summary>
        private static long WritePng(string assetPath, int w, int h, byte[] rgba)
        {
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                int src = y * w * 4, dst = (h - 1 - y) * w;
                for (int x = 0; x < w; x++, src += 4)
                    pixels[dst + x] = new Color32(rgba[src], rgba[src + 1], rgba[src + 2], rgba[src + 3]);
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false, linear: false);
            try
            {
                tex.SetPixels32(pixels);
                tex.Apply(false, false);
                byte[] png = tex.EncodeToPNG();
                File.WriteAllBytes(Path.Combine(RigCatalog.RepoRoot, assetPath), png);
                return png.Length;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        private static string Js(string s)
        {
            var sb = new StringBuilder("\"");
            foreach (char c in s ?? string.Empty)
            {
                if (c == '\\' || c == '"') sb.Append('\\').Append(c);
                else if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                else sb.Append(c);
            }
            return sb.Append('"').ToString();
        }

        private static string JsArray(IEnumerable<string> items) => "[" + string.Join(",", items.Select(Js)) + "]";
    }
}
