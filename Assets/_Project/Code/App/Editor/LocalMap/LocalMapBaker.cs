using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>Draws the notebook's local maps</b> from the regions' own scenes and saves each as one small picture and
    /// one <see cref="LocalMapDef"/>. Draw a region again whenever its scene, roads or places change: the same scene
    /// gives the same file.
    /// </summary>
    public static class LocalMapBaker
    {
        /// <summary>The regions that have a map. A further region is one more line here.</summary>
        static readonly string[] Regions = { "region.st_peters", "region.nine_mile_creek", "region.rice_point", "region.cumberland" };

        public const string Folder = "Assets/_Project/Art/UI/Resources/" + LocalMapDef.ResourcesFolder;

        const string DrawnFolder = "Assets/_Project/Code/App/Editor/LocalMap/Drawn";

        /// <summary>Where it is written down what stood in the region when its map was drawn.</summary>
        public static string DrawnFrom(string regionId) => DrawnFolder + "/" + LocalMapDef.FileFor(regionId) + ".txt";

        [MenuItem("Hidden Harbours/World/Draw The Local Maps", priority = 120)]
        public static void DrawAll()
        {
            foreach (string region in Regions) Draw(region);
        }

        /// <summary>Opens the region's own scene, alone.</summary>
        public static RegionDef Open(string regionId)
        {
            RegionDef region = WorldMap.LoadShipped().Regions.FirstOrDefault(r => r != null && r.Id == regionId);
            if (region == null) throw new InvalidOperationException($"[local map] no region '{regionId}' on the world map.");
            string scene = AssetDatabase.FindAssets(region.SceneName + " t:Scene").Select(AssetDatabase.GUIDToAssetPath)
                                        .First(p => Path.GetFileNameWithoutExtension(p) == region.SceneName);
            EditorSceneManager.OpenScene(scene);
            return region;
        }

        public static LocalMapDef Draw(string regionId)
        {
            RegionDef region = Open(regionId);
            List<LocalMapPlan> plans = LocalMapScene.Read(regionId, out string stands);
            string name = LocalMapDef.FileFor(regionId);
            Directory.CreateDirectory(Folder);
            var sheets = new List<LocalMapDef.Sheet>();
            var report = new StringBuilder();
            foreach (LocalMapPlan plan in plans)
            {
                int[] drawn = LocalMapPainter.Paint(plan, out string said);
                if (said.Contains("NO ROOM")) throw new InvalidOperationException($"[local map] a sign of {name} found no room:\n" + said);
                string picture = name + (plans.Count > 1 ? "_map_" + (plan.Sheet + 1) : "_map");
                Save(picture, drawn, plan.Width, plan.Height);
                sheets.Add(new LocalMapDef.Sheet
                {
                    Picture = LocalMapDef.ResourcesFolder + "/" + picture,
                    Origin = new Vector2(plan.Origin.X, plan.Origin.Y),
                    MetresPerPixel = plan.MetresPerPixel,
                    Width = plan.Width,
                    Height = plan.Height,
                    Signs = plan.Signs.Select(s => Sign(s, picture)).ToArray(),
                });
                report.Append($"sheet {plan.Sheet + 1}: {plan.Width} x {plan.Height} at {plan.MetresPerPixel} m a pixel from {plan.Origin.X}, {plan.Origin.Y}\n{said}");
            }

            string asset = Folder + "/" + name + ".asset";
            var def = AssetDatabase.LoadAssetAtPath<LocalMapDef>(asset);
            bool fresh = def == null;
            if (fresh) def = ScriptableObject.CreateInstance<LocalMapDef>();
            def.name = name;
            def.Id = regionId.Replace("region.", "local_map.");
            def.RegionId = regionId;
            def.Title = region.DisplayName;
            def.Sheets = sheets.ToArray();
            if (fresh) AssetDatabase.CreateAsset(def, asset);
            else EditorUtility.SetDirty(def);
            AssetDatabase.SaveAssetIfDirty(def);
            Directory.CreateDirectory(DrawnFolder);
            File.WriteAllText(DrawnFrom(regionId), stands);
            AssetDatabase.ImportAsset(DrawnFrom(regionId));
            Debug.Log($"[local map] {region.DisplayName}: {plans.Count} sheet(s), {plans[0].Buildings.Count} buildings\n{report}");
            return def;
        }

        static LocalMapDef.Sign Sign(LocalMapSign s, string sheet)
        {
            var sign = new LocalMapDef.Sign
            {
                Kind = (LocalPlaceKind)s.Kind, Name = s.Name, At = new Vector2(s.At.X, s.At.Y),
                Words = new RectInt(s.WordsX, s.WordsY, s.WordsWidth, s.WordsHeight), Number = s.Number, Tag = new RectInt(s.TagX, s.TagY, s.TagWidth, s.TagHeight), BedId = "", Picture = "",
            };
            if (s.Live == null) return sign;
            sign.BedId = s.Live;
            sign.Area = new RectInt(s.LiveX, s.LiveY, s.LiveWidth, s.LiveHeight);
            string picture = sheet.Replace("_map", "_bed");
            Save(picture, s.LivePixels, s.LiveWidth, s.LiveHeight);
            sign.Picture = LocalMapDef.ResourcesFolder + "/" + picture;
            return sign;
        }

        static void Save(string picture, int[] drawn, int width, int height)
        {
            string path = Folder + "/" + picture + ".png";
            File.WriteAllBytes(path, Png(drawn, width, height));
            AssetDatabase.ImportAsset(path);
            Import(path);
        }

        /// <summary>A picture file from 0xRRGGBB, bottom row first; a pixel below zero is clear.</summary>
        public static byte[] Png(int[] drawn, int width, int height)
        {
            bool clear = drawn.Any(c => c < 0);
            var sheet = new Texture2D(width, height, clear ? TextureFormat.RGBA32 : TextureFormat.RGB24, false);
            sheet.SetPixels32(drawn.Select(c => c < 0 ? default : new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255)).ToArray());
            byte[] file = sheet.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(sheet);
            return file;
        }
        static void Import(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 32;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 1024;
            importer.SaveAndReimport();
        }
    }
}