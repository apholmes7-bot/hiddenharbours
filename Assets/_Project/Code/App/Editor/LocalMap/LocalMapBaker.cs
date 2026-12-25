using System;
using System.IO;
using System.Linq;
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
        static readonly string[] Regions = { "region.st_peters" };

        public const string Folder = "Assets/_Project/Art/UI/Resources/" + LocalMapDef.ResourcesFolder;

        [MenuItem("Hidden Harbours/World/Draw The Local Maps", priority = 120)]
        public static void DrawAll()
        {
            foreach (string region in Regions) Draw(region);
        }

        public static LocalMapDef Draw(string regionId)
        {
            RegionDef region = WorldMap.LoadShipped().Regions.FirstOrDefault(r => r != null && r.Id == regionId);
            if (region == null) throw new InvalidOperationException($"[local map] no region '{regionId}' on the world map.");
            string scene = AssetDatabase.FindAssets(region.SceneName + " t:Scene").Select(AssetDatabase.GUIDToAssetPath)
                                        .First(p => Path.GetFileNameWithoutExtension(p) == region.SceneName);
            EditorSceneManager.OpenScene(scene);
            LocalMapPlan plan = LocalMapScene.Read(regionId);
            int[] drawn = LocalMapPainter.Paint(plan, out string report);
            if (report.Contains("NO ROOM")) throw new InvalidOperationException("[local map] a sign found no room:\n" + report);

            string name = regionId.Replace("region.", ""), picture = Folder + "/" + name + "_map.png";
            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(picture, Png(drawn, plan.Width, plan.Height));
            AssetDatabase.ImportAsset(picture);
            Import(picture);

            string asset = Folder + "/" + name + ".asset";
            var def = AssetDatabase.LoadAssetAtPath<LocalMapDef>(asset);
            bool fresh = def == null;
            if (fresh) def = ScriptableObject.CreateInstance<LocalMapDef>();
            def.Id = "local_map." + name;
            def.RegionId = regionId;
            def.Sheets = new[]
            {
                new LocalMapDef.Sheet
                {
                    Picture = LocalMapDef.ResourcesFolder + "/" + name + "_map",
                    Origin = new Vector2(plan.Origin.X, plan.Origin.Y),
                    MetresPerPixel = plan.MetresPerPixel,
                    Width = plan.Width,
                    Height = plan.Height,
                    Signs = plan.Signs.Select(s => new LocalMapDef.Sign { Kind = (LocalPlaceKind)s.Kind, Name = s.Name, At = new Vector2(s.At.X, s.At.Y) }).ToArray(),
                },
            };
            if (fresh) AssetDatabase.CreateAsset(def, asset);
            else EditorUtility.SetDirty(def);
            AssetDatabase.SaveAssetIfDirty(def);
            Debug.Log($"[local map] {region.DisplayName}: {plan.Width} x {plan.Height} at {plan.MetresPerPixel} m a pixel, {plan.Buildings.Count} buildings, {plan.Signs.Count} signs\n{report}");
            return def;
        }

        public static byte[] Png(int[] drawn, int width, int height)
        {
            var sheet = new Texture2D(width, height, TextureFormat.RGB24, false);
            sheet.SetPixels32(drawn.Select(c => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255)).ToArray());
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
            importer.alphaSource = TextureImporterAlphaSource.None;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 1024;
            importer.SaveAndReimport();
        }
    }
}