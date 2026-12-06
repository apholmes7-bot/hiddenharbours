using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Core;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tools.RigBaking
{
    /// <summary>
    /// <b>Review pictures for the vehicle look</b>: per vehicle a before/after flat-tones sheet (native and
    /// 4x) and a paint-scheme sheet. Drawn by <see cref="RigMeshReferenceRasterizer"/> — the CPU reference
    /// the facet shader is held to — from a fresh extraction of the vehicle's rig at rest (body and fittings
    /// together), with the committed def's ramp table (or a scheme's) laid over the rig's materials. They are
    /// reference renders, not engine captures: no scene light, no shadow.
    ///
    /// <para>Writes to the directory named by the <c>HH_VEHICLE_EVIDENCE_DIR</c> environment variable, so a
    /// headless run never writes into the project's assets.</para>
    /// </summary>
    public static class VehicleLookProofSheet
    {
        const string EnvDir = "HH_VEHICLE_EVIDENCE_DIR";
        static readonly int[] NativeDirs = { 0, 1, 2, 3, 4, 5, 6, 7 };
        static readonly int[] ZoomDirs = { 1, 3, 5, 7 };
        static readonly int[] PaintDirs = { 3, 7 };
        static readonly string[] OutlineKeys = { "dually3500", "hightopVan", "utilityQuad" };
        const int Zoom = 4, PaintZoom = 2, Gap = 8;
        static readonly Color32 Ground = new Color32(112, 118, 104, 255);
        static readonly Color32 Sheet = new Color32(40, 42, 40, 255);

        /// <summary>Headless entry: re-bake the vehicle meshes, bake the paint tables, draw the sheets.</summary>
        public static void RunPassCli()
        {
            try
            {
                VehicleMeshAssetBaker.BakeAllCli();
                VehiclePaintSchemeBaker.BakeAllCli();
                WriteAll();
                Debug.Log("[VehicleLookProofSheet] CLI pass OK.");
            }
            catch (Exception e)
            {
                Debug.LogError($"[VehicleLookProofSheet] CLI pass FAILED: {e}");
                EditorApplication.Exit(1);
            }
        }

        /// <summary>Headless entry: the sheets only.</summary>
        public static void WriteCli()
        {
            try { WriteAll(); }
            catch (Exception e)
            {
                Debug.LogError($"[VehicleLookProofSheet] FAILED: {e}");
                EditorApplication.Exit(1);
            }
        }

        public static void WriteAll()
        {
            string dir = Environment.GetEnvironmentVariable(EnvDir);
            if (string.IsNullOrEmpty(dir)) throw new InvalidOperationException($"Set {EnvDir} to an output directory.");
            Directory.CreateDirectory(dir);
            var schemes = VehiclePaintSchemeBaker.LoadAll();
            var summary = new StringBuilder("vehicle | facings | isolated before/after | checker cells before/after | " +
                                            "keyline px after\n");

            foreach (string key in VehicleRigFleet.Baked)
            {
                VehicleRigFleet.Vehicle v = VehicleRigFleet.Vehicles.First(x => x.Key == key);
                var mesh = AssetDatabase.LoadAssetAtPath<VehicleMeshDef>(v.MeshAssetPath);
                if (mesh == null) continue;

                RigMeshData data;
                using (IRigScriptHost host = RigScriptHostFactory.Create())
                    data = RigMeshExtractor.ExtractFrom(host, v.ScriptPath, v.GlobalName, hull: v.Extraction);
                if (data.Materials.Count != mesh.Ramps.Length)
                {
                    summary.AppendLine($"{key} | SKIPPED: rig resolves {data.Materials.Count} materials, def holds {mesh.Ramps.Length}");
                    continue;
                }

                // ---- flat tones: before (the rig's weights) and after (the flat weight) ----------------------
                // Before: the rig's own picture (its weights and its keyline). After: what ships (flat, and the
                // keyline as the owner's gate has it).
                var before = Render(data, mesh.Ramps, flat: false, keyline: true);
                var after = Render(data, mesh.Ramps, flat: true);

                if (OutlineKeys.Contains(key))
                {
                    var inked = Render(data, mesh.Ramps, flat: true, keyline: true);
                    var bare = Render(data, mesh.Ramps, flat: true, keyline: false);
                    RectInt obox = Bounds(inked.Concat(bare), data.W, data.H);
                    var orows = new List<Color32[][]>
                    {
                        NativeDirs.Select(d => Crop(inked[d], data.W, obox)).ToArray(),
                        NativeDirs.Select(d => Crop(bare[d], data.W, obox)).ToArray(),
                    };
                    var ozoom = new List<int> { 1, 1 };
                    for (int p = 0; p < ZoomDirs.Length; p += 2)
                    {
                        int[] pair = ZoomDirs.Skip(p).Take(2).ToArray();
                        orows.Add(pair.Select(d => Crop(inked[d], data.W, obox)).ToArray()); ozoom.Add(Zoom);
                        orows.Add(pair.Select(d => Crop(bare[d], data.W, obox)).ToArray()); ozoom.Add(Zoom);
                    }
                    WriteSheet(Path.Combine(dir, $"{key}_outline_before_after.png"), orows, ozoom, obox.width, obox.height);
                    int ring = NativeDirs.Sum(d => Count(inked[d], data.Keyline)), left = NativeDirs.Sum(d => Count(bare[d], data.Keyline));
                    summary.AppendLine($"{key} outline | keyline px with ring {ring} / without {left}");
                }
                RectInt box = Bounds(before.Concat(after), data.W, data.H);

                int isoB = 0, isoA = 0, chkB = 0, chkA = 0, keyA = 0;
                foreach (int d in NativeDirs)
                {
                    isoB += Isolated(before[d], data.W, data.H); isoA += Isolated(after[d], data.W, data.H);
                    chkB += Checker(before[d], data.W, data.H); chkA += Checker(after[d], data.W, data.H);
                    keyA += Count(after[d], data.Keyline);
                }
                summary.AppendLine($"{key} | {NativeDirs.Length} | {isoB}/{isoA} | {chkB}/{chkA} | {keyA}");

                var rows = new List<Color32[][]>
                {
                    NativeDirs.Select(d => Crop(before[d], data.W, box)).ToArray(),
                    NativeDirs.Select(d => Crop(after[d], data.W, box)).ToArray(),
                };
                var rowZoom = new List<int> { 1, 1 };
                // 4x in pairs (before above after), so the long trailers stay inside a texture's width.
                for (int p = 0; p < ZoomDirs.Length; p += 2)
                {
                    int[] pair = ZoomDirs.Skip(p).Take(2).ToArray();
                    rows.Add(pair.Select(d => Crop(before[d], data.W, box)).ToArray()); rowZoom.Add(Zoom);
                    rows.Add(pair.Select(d => Crop(after[d], data.W, box)).ToArray()); rowZoom.Add(Zoom);
                }
                WriteSheet(Path.Combine(dir, $"{key}_flat_before_after.png"), rows, rowZoom, box.width, box.height);

                // ---- paint schemes: one column per scheme, two facings at 2x ----------------------------------
                var mine = schemes.Where(s => s.VehicleMeshId == mesh.Id && s.IsUsableFor(mesh)).ToList();
                if (mine.Count == 0) continue;
                var paintRows = new List<Color32[][]>();
                var paintZoom = new List<int>();
                var renders = mine.Select(s => Render(data, s.Ramps, flat: true)).ToList();
                RectInt pbox = Bounds(renders.SelectMany(r => r), data.W, data.H);
                foreach (int d in PaintDirs)
                {
                    paintRows.Add(renders.Select(r => Crop(r[d], data.W, pbox)).ToArray());
                    paintZoom.Add(PaintZoom);
                }
                WriteSheet(Path.Combine(dir, $"{key}_paint_schemes.png"), paintRows, paintZoom, pbox.width, pbox.height);
                File.WriteAllText(Path.Combine(dir, $"{key}_paint_schemes.txt"),
                    "left to right:\n" + string.Join("\n", mine.Select(s =>
                        $"{s.Id}  {s.Label}  ({s.RigPaint}{(s.RigPaintRamp != null && s.RigPaintRamp.Length > 0 ? " own ramp" : "")}" +
                        $"{(string.IsNullOrEmpty(s.RigTrim) ? "" : "/" + s.RigTrim)}, weather " +
                        $"{s.RigWeather.ToString("0.00", CultureInfo.InvariantCulture)})")) + "\n");
            }
            File.WriteAllText(Path.Combine(dir, "flat_tones_summary.txt"), summary.ToString());
            Debug.Log($"[VehicleLookProofSheet] wrote sheets to {dir}\n{summary}");
        }

        /// <summary>
        /// Whether the game draws the 1 px keyline round a hull: the owner's <see cref="GameConfig.HullKeylineFlood"/>
        /// (ADR 0031 gate, ship OFF), read from the committed config so a sheet shows what ships.
        /// </summary>
        static bool ShippedKeyline()
        {
            string guid = AssetDatabase.FindAssets("t:GameConfig", new[] { "Assets/_Project/Data/Config" }).FirstOrDefault();
            var cfg = guid == null ? null : AssetDatabase.LoadAssetAtPath<GameConfig>(AssetDatabase.GUIDToAssetPath(guid));
            return cfg != null ? cfg.HullKeylineFlood : GameConfig.DefaultHullKeylineFlood;
        }

        // A keyline colour no vehicle ramp holds: the reference rasteriser always floods its keyline, so a sheet
        // that must match the gate OFF floods this, then clears exactly those pixels back to empty.
        static readonly Color32 NoKeylineSentinel = new Color32(255, 0, 254, 255);

        /// <summary>The eight facings of <paramref name="data"/> drawn with <paramref name="table"/>'s colours,
        /// with the game's keyline (<see cref="ShippedKeyline"/>).</summary>
        static Color32[][] Render(RigMeshData data, HullMeshDef.Ramp[] table, bool flat)
            => Render(data, table, flat, ShippedKeyline());

        /// <summary>The eight facings, with or without the 1 px keyline.</summary>
        static Color32[][] Render(RigMeshData data, HullMeshDef.Ramp[] table, bool flat, bool keyline)
        {
            var saved = data.Materials.Select(m => (m.Ramp, m.RampHex, m.Off, m.DitherWeight)).ToArray();
            Color32 savedKey = data.Keyline;
            if (!keyline)
            {
                foreach (var ramp in table)
                    if (ramp.Colors.Any(c => Key(c) == Key(NoKeylineSentinel)))
                        throw new InvalidOperationException("a vehicle ramp holds the no-keyline sentinel colour");
                data.Keyline = NoKeylineSentinel;
            }
            try
            {
                for (int i = 0; i < table.Length; i++)
                {
                    RigMaterial m = data.Materials[i];
                    m.Ramp = table[i].Colors;
                    m.RampHex = table[i].Colors.Select(c => $"#{c.r:x2}{c.g:x2}{c.b:x2}").ToArray();
                    m.Off = table[i].Offset;
                    m.DitherWeight = flat ? VehicleMeshDef.FlatToneDitherWeight : table[i].DitherWeight;
                }
                var frames = new Color32[8][];
                for (int d = 0; d < 8; d++)
                {
                    byte[] rgba = RigMeshReferenceRasterizer.RenderFromFaces(data, new RigViewOptions(d, data.DefaultElev));
                    var px = new Color32[data.W * data.H];
                    for (int p = 0; p < px.Length; p++)
                    {
                        px[p] = new Color32(rgba[p * 4], rgba[p * 4 + 1], rgba[p * 4 + 2], rgba[p * 4 + 3]);
                        if (!keyline && Key(px[p]) == Key(NoKeylineSentinel)) px[p] = default;
                    }
                    frames[d] = px;
                }
                return frames;
            }
            finally
            {
                data.Keyline = savedKey;
                for (int i = 0; i < saved.Length; i++)
                {
                    RigMaterial m = data.Materials[i];
                    (m.Ramp, m.RampHex, m.Off, m.DitherWeight) = saved[i];
                }
            }
        }

        static RectInt Bounds(IEnumerable<Color32[]> frames, int w, int h)
        {
            int x0 = w, y0 = h, x1 = -1, y1 = -1;
            foreach (var f in frames)
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        if (f[y * w + x].a != 0)
                        {
                            if (x < x0) x0 = x; if (x > x1) x1 = x;
                            if (y < y0) y0 = y; if (y > y1) y1 = y;
                        }
            if (x1 < 0) return new RectInt(0, 0, w, h);
            x0 = Math.Max(0, x0 - 2); y0 = Math.Max(0, y0 - 2);
            x1 = Math.Min(w - 1, x1 + 2); y1 = Math.Min(h - 1, y1 + 2);
            return new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
        }

        static Color32[] Crop(Color32[] f, int w, RectInt r)
        {
            var o = new Color32[r.width * r.height];
            for (int y = 0; y < r.height; y++)
                for (int x = 0; x < r.width; x++)
                {
                    Color32 c = f[(r.y + y) * w + r.x + x];
                    o[y * r.width + x] = c.a == 0 ? Ground : c;
                }
            return o;
        }

        /// <summary>Rows top to bottom, each frame scaled by its row's zoom (nearest neighbour), on a dark sheet.
        /// Frames are stored top row first.</summary>
        static void WriteSheet(string path, List<Color32[][]> rows, List<int> zoom, int fw, int fh)
        {
            int W = 0, H = Gap;
            for (int r = 0; r < rows.Count; r++)
            {
                W = Math.Max(W, Gap + rows[r].Length * (fw * zoom[r] + Gap));
                H += fh * zoom[r] + Gap;
            }
            var px = new Color32[W * H];
            for (int i = 0; i < px.Length; i++) px[i] = Sheet;
            int top = Gap;
            for (int r = 0; r < rows.Count; r++)
            {
                int z = zoom[r], left = Gap;
                foreach (var f in rows[r])
                {
                    for (int y = 0; y < fh * z; y++)
                        for (int x = 0; x < fw * z; x++)
                            px[(top + y) * W + left + x] = f[(y / z) * fw + x / z];
                    left += fw * z + Gap;
                }
                top += fh * z + Gap;
            }
            // Texture2D rows run bottom-up; flip on the way in.
            var flipped = new Color32[px.Length];
            for (int y = 0; y < H; y++) Array.Copy(px, y * W, flipped, (H - 1 - y) * W, W);
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            try
            {
                tex.SetPixels32(flipped);
                File.WriteAllBytes(path, tex.EncodeToPNG());
            }
            finally { UnityEngine.Object.DestroyImmediate(tex); }
        }

        static uint Key(Color32 c) => c.a == 0 ? 0u : (uint)(c.r | c.g << 8 | c.b << 16 | 0xFF000000);

        /// <summary>Opaque pixels whose colour differs from all eight opaque neighbours (a dot).</summary>
        static int Isolated(Color32[] f, int w, int h)
        {
            int n = 0;
            for (int y = 1; y + 1 < h; y++)
                for (int x = 1; x + 1 < w; x++)
                {
                    uint c = Key(f[y * w + x]);
                    if (c == 0) continue;
                    bool alone = true;
                    for (int dy = -1; dy <= 1 && alone; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            if (dx == 0 && dy == 0) continue;
                            uint o = Key(f[(y + dy) * w + x + dx]);
                            if (o == 0 || o == c) { alone = false; break; }
                        }
                    if (alone) n++;
                }
            return n;
        }

        /// <summary>2x2 cells a b / b a with a != b: the ordered dither's mark.</summary>
        static int Checker(Color32[] f, int w, int h)
        {
            int n = 0;
            for (int y = 0; y + 1 < h; y++)
                for (int x = 0; x + 1 < w; x++)
                {
                    uint a = Key(f[y * w + x]), b = Key(f[y * w + x + 1]), c = Key(f[(y + 1) * w + x]), d = Key(f[(y + 1) * w + x + 1]);
                    if (a != 0 && b != 0 && a == d && b == c && a != b) n++;
                }
            return n;
        }

        static int Count(Color32[] f, Color32 k)
        {
            int n = 0;
            foreach (var c in f) if (c.a != 0 && c.r == k.r && c.g == k.g && c.b == k.b) n++;
            return n;
        }
    }
}
