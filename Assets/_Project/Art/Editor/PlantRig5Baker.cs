using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace HiddenHarbours.Art.Editor
{
    public static class PlantRig5Baker
    {
        public const string Source = "docs/art/rigs/plants";
        public const string Destination = "Assets/_Project/Art/Foliage/Plants5";
        public const string DefFolder = "Assets/_Project/Data/Plants5";
        // The importer's cap. A larger page would be downscaled, which moves every cell's pixels, so Import refuses it.
        public const int MaxPageSize = 2048;

        [Serializable] public sealed class Catalog { public int ppu; public Species[] species; }
        [Serializable] public sealed class Species
        {
            public string key, main;
            public float[] widthM;
            public float depthM;
            public Page[] pages;
            public Cell[] cells;
            public Gap[] dormant;
        }
        [Serializable] public sealed class Page { public int w, h; }
        [Serializable] public sealed class Gap { public string stage, season, state; public int variant, tide; }
        [Serializable] public sealed class Cell
        {
            public string stage, season;
            public int variant, tide, page, x, y, w, h;
            public float[] pivot;
            public float heightM;
        }

        [Serializable] public sealed class Plan { public Kit[] catalogs; }
        [Serializable] public sealed class Kit { public string source; public string[] keys; }
        public static Kit[] Kits => JsonUtility.FromJson<Plan>(File.ReadAllText("docs/art/plant-catalogs.json")).catalogs;

        public static Dictionary<string, Species> Resolve(Kit[] kits, IEnumerable<string> required)
        {
            var entries = new Dictionary<string, Species>(StringComparer.Ordinal);
            foreach (var kit in kits)
            {
                var catalog = JsonUtility.FromJson<Catalog>(File.ReadAllText(kit.source + "/catalog.json"));
                if (catalog.ppu != 32) throw new InvalidOperationException("Plant PPU changed in " + kit.source);
                var available = new Dictionary<string, Species>(StringComparer.Ordinal);
                foreach (var row in catalog.species)
                    if (!available.TryAdd(row.key, row)) throw new InvalidOperationException("Duplicate plant " + row.key);
                foreach (var key in kit.keys)
                {
                    if (!available.TryGetValue(key, out var row)) throw new InvalidOperationException("Missing plant " + key);
                    if (!entries.TryAdd(key, row)) throw new InvalidOperationException("Duplicate plant " + key);
                }
            }
            foreach (var key in required)
                if (!entries.ContainsKey(key)) throw new InvalidOperationException("Missing plant " + key);
            return entries;
        }

        static IEnumerable<string> RequiredKeys() =>
            Directory.GetFiles(DefFolder, "Plant_*.asset").Select(p => Path.GetFileNameWithoutExtension(p).Substring("Plant_".Length))
                .Concat(Directory.GetFiles(DefFolder, "Group_*.asset").Select(p => Path.GetFileNameWithoutExtension(p).Substring("Group_".Length)));

        [MenuItem("Hidden Harbours/Art/Bake Plant Catalogs")]
        public static void Bake()
        {
            var kits = Kits;
            var entries = Resolve(kits, RequiredKeys());
            string project = Directory.GetParent(Application.dataPath).FullName;
            // Older scripts always emit a whole kit. Keep their unselected sheets out of Assets.
            foreach (var kit in kits)
            {
                string stage = Path.Combine(project, "Library", "PlantBake", Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(stage);
                try
                {
                    var start = new ProcessStartInfo("node", "\"" + Path.Combine(project, kit.source, "bake.cjs") + "\" \"" + stage + "\"")
                    { WorkingDirectory = project, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                    using (var process = Process.Start(start))
                    {
                        var output = process.StandardOutput.ReadToEndAsync();
                        var error = process.StandardError.ReadToEndAsync();
                        process.WaitForExit();
                        if (process.ExitCode != 0) throw new InvalidOperationException(error.Result);
                        Debug.Log(output.Result);
                    }
                    foreach (string key in kit.keys)
                        for (int i = 0; i < entries[key].pages.Length; i++)
                            foreach (string channel in new[] { "unlit", "normal", "light", "detail" })
                            {
                                string file = $"{key}_{i}_{channel}.png";
                                File.Copy(Path.Combine(stage, file), Path.Combine(Destination, file), true);
                            }
                }
                finally { Directory.Delete(stage, true); }
            }
            Import();
        }

        public static void Import()
        {
            var entries = Resolve(Kits, RequiredKeys());
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            int gaps = 0;
            foreach (var sp in entries.Values)
            {
                bool piece = !string.IsNullOrEmpty(sp.main);
                string key = piece ? sp.main : sp.key;
                var def = AssetDatabase.LoadAssetAtPath<PlantSpeciesDef>(DefFolder + "/Plant_" + key + ".asset");
                if (def == null || def.SpeciesKey != key) throw new InvalidOperationException("Missing plant Def " + key);
                var pages = new PlantSheetPage[sp.pages.Length];
                for (int p = 0; p < sp.pages.Length; p++)
                {
                    if (sp.pages[p].w > MaxPageSize || sp.pages[p].h > MaxPageSize) throw new InvalidOperationException("Plant atlas too large");
                    pages[p] = new PlantSheetPage { Albedo = Load(sp.key, p, "unlit", sp.pages[p]),
                        Normal = Load(sp.key, p, "normal", sp.pages[p]), Light = Load(sp.key, p, "light", sp.pages[p]),
                        Detail = Load(sp.key, p, "detail", sp.pages[p]), Through = ThroughOf(sp.key, p) };
                }
                var cells = new PlantCell[sp.cells.Length + sp.dormant.Length];
                for (int i = 0; i < sp.cells.Length; i++)
                {
                    var c = sp.cells[i];
                    int stage = Array.IndexOf(new[] { "mature", "young", "seedling" }, c.stage);
                    int season = Array.IndexOf(new[] { "spring", "summer", "autumn", "winter" }, c.season);
                    if (stage < 0 || season < 0) throw new InvalidOperationException("Unknown plant state");
                    cells[i] = new PlantCell { Stage = stage, Season = season, Variant = c.variant, Tide = c.tide, Page = c.page,
                        Rect = new Rect(c.x, sp.pages[c.page].h - c.y - c.h, c.w, c.h),
                        Pivot = new Vector2(c.pivot[0], c.h - c.pivot[1]), HeightM = c.heightM };
                }
                for (int i = 0; i < sp.dormant.Length; i++)
                {
                    var d = sp.dormant[i];
                    if (d.state != "DORMANT") throw new InvalidOperationException("Unknown dormant state");
                    cells[sp.cells.Length + i] = new PlantCell { Dormant = true,
                        Stage = Array.IndexOf(new[] { "mature", "young", "seedling" }, d.stage),
                        Season = Array.IndexOf(new[] { "spring", "summer", "autumn", "winter" }, d.season),
                        Variant = d.variant, Tide = d.tide };
                }
                gaps += sp.dormant.Length;
                if (piece)
                {
                    var group = AssetDatabase.LoadAssetAtPath<PlantGroupDef>(DefFolder + "/Group_" + sp.key + ".asset");
                    if (!group || group.Key != sp.key || group.Main != def || sp.widthM?.Length != 4 || sp.depthM <= 0)
                        throw new InvalidOperationException("Invalid plant group " + sp.key);
                    group.WidthM = sp.widthM;
                    group.DepthM = sp.depthM;
                    group.Pages = pages;
                    group.Cells = cells;
                    EditorUtility.SetDirty(group);
                }
                else
                {
                    def.Pages = pages;
                    def.Cells = cells;
                    EditorUtility.SetDirty(def);
                }
            }
            var shader = Shader.Find("HiddenHarbours/Plant");
            if (shader == null || ShaderUtil.ShaderHasError(shader)) throw new InvalidOperationException("Plant shader did not compile");
            string matPath = Destination + "/Plant5.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(matPath) == null)
                AssetDatabase.CreateAsset(new Material(shader), matPath);
            AssetDatabase.SaveAssets();
            Debug.Log("Imported " + entries.Count + " plant entries. Dormant cells: " + gaps + ".");
        }
        static Texture2D Load(string key, int page, string channel, Page spec)
        {
            string path = Destination + "/" + key + "_" + page + "_" + channel + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Missing plant map " + path);
            importer.textureType = TextureImporterType.Default;
            importer.spriteImportMode = SpriteImportMode.None;
            // Clear the old Sprite table even though this map now imports as a texture.
#pragma warning disable 0618
            importer.spritesheet = Array.Empty<SpriteMetaData>();
#pragma warning restore 0618
            importer.sRGBTexture = channel == "unlit"; importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point; importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None; importer.maxTextureSize = MaxPageSize;
            importer.alphaIsTransparency = false; importer.isReadable = false;
            // The detail map's part moves from b to r on every platform, so the shader reads .r whatever the format.
            importer.swizzleR = channel == "detail" ? TextureImporterSwizzle.B : TextureImporterSwizzle.R;
            // Light's height moves from b to g the same way; what was in g is ThroughOf's four numbers.
            importer.swizzleG = channel == "light" ? TextureImporterSwizzle.B : TextureImporterSwizzle.G; importer.swizzleB = TextureImporterSwizzle.B; importer.swizzleA = TextureImporterSwizzle.A;
            // DefaultTexturePlatform stays Uncompressed (RGBA32, the exact pixels) for every platform without an
            // override. Standalone names each kind's format instead of trusting Automatic, as ADR 0046 does for R16.
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Standalone", overridden = true,
                maxTextureSize = MaxPageSize, textureCompression = TextureImporterCompression.Uncompressed, format = StandaloneFormat(channel) });
            importer.SaveAndReimport();
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null || tex.width != spec.w || tex.height != spec.h) throw new InvalidOperationException("Plant map size changed " + path);
            return tex;
        }
        // The narrowest uncompressed format that keeps every channel HiddenHarboursPlant.shader reads, byte for byte
        // (art bible §9.2: Compression None). It reads all of unlit (rgba) and normal (rgb); r (sky) and b (height) of light,
        // which the swizzle above has moved to g; and only the part of detail, moved to r.
        // Block formats need whole 4x4 blocks and change pixels: BC7 moved a quarter of the drawn albedo texels.
        static TextureImporterFormat StandaloneFormat(string channel) =>
            channel == "light" ? TextureImporterFormat.RG16 : channel == "detail" ? TextureImporterFormat.R8 : TextureImporterFormat.RGBA32;

        /// <summary>The light a sheet lets through for each of its four leaf and flower parts (the detail map's b at
        /// 128, 170, 212 and 255). The rig paints one value per part per sheet into the light map's g, and none on
        /// stems, so four numbers say all of it and the map need not carry it. Throws if a sheet ever says otherwise.</summary>
        public static Vector4 ThroughOf(string key, int page)
        {
            Color32[] Read(string channel)
            {
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                try { tex.LoadImage(File.ReadAllBytes(Destination + "/" + key + "_" + page + "_" + channel + ".png")); return tex.GetPixels32(); }
                finally { UnityEngine.Object.DestroyImmediate(tex); }
            }
            Color32[] drawn = Read("unlit"), light = Read("light"), detail = Read("detail");
            var through = Vector4.zero; var seen = new bool[4];
            for (int i = 0; i < drawn.Length; i++)
            {
                if (drawn[i].a == 0) continue;
                float value = light[i].g / 255f; int part = PlantSheetPage.ThroughIndex(detail[i].b / 255f);
                if (part < 0 ? value != 0 : seen[part] && through[part] != value)
                    throw new InvalidOperationException("Plant sheet " + key + " lets light through unevenly");
                if (part >= 0) { through[part] = value; seen[part] = true; }
            }
            return through;
        }
    }
}
