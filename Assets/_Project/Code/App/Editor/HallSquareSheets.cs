using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    public static class HallSquareSheets
    {
        public const string Source = "docs/art/rigs/st-peters-village-1/plan/";
        public const string Root = "Assets/_Project/Art/Sprites/StPeters/HallSquare/";
        public const string Snow = "Assets/_Project/Art/Resources/HouseSnow/";
        [Serializable] public class Catalog { public Sheet[] sheets; }
        [Serializable] public class Sheet
        {
            public string name;
            public int cellW, cellH, facing, gpuBytes, litPixels;
            public bool building;
            public float[] pivotUnity;
            public Anchors anchors;
            public Footprint footprintMetres;
        }
        [Serializable] public class Footprint
        {
            public float[] e, n;
            public Vector4 Bounds(int facing)
            {
                float k = HiddenHarbours.Core.IsoGround.GroundDepthScale;
                return facing switch
                {
                    4 => new Vector4(e[0],n[0]*k,e[1],n[1]*k),
                    2 => new Vector4(-n[1],e[0]*k,-n[0],e[1]*k),
                    6 => new Vector4(n[0],-e[1]*k,n[1],-e[0]*k),
                    _ => throw new InvalidDataException("Expected an orthogonal village piece")
                };
            }
        }
        [Serializable] public class Anchors { public Anchor[] smoke, lamps, festive; }
        [Serializable] public class Anchor { public float[] metres; }

        public static Sheet[] Read() =>
            JsonUtility.FromJson<Catalog>(File.ReadAllText(Source + "game-sheets.json")).sheets;

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Import Hall Square")]
        public static void Import()
        {
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var sheet in Read())
                {
                    string stem = Root + sheet.name;
                    Configure(stem + ".png", sheet);
                    Configure(Snow + sheet.name + ".png", null, true);
                    if (sheet.building)
                    {
                        Configure(stem + "_mask.png", null);
                        Configure(stem + "_normal.png", null);
                    }
                    if (sheet.building || sheet.litPixels > 0) Configure(stem + "_emit.png", null, true);
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
        }

        internal static void Configure(string path, Sheet sheet, bool single = false, TextureImporter importer = null)
        {
            var t = importer ?? AssetImporter.GetAtPath(path) as TextureImporter;
            if (t == null) throw new FileNotFoundException(path);
            t.textureType = sheet != null ? TextureImporterType.Sprite :
                single ? TextureImporterType.SingleChannel : TextureImporterType.Default;
            t.sRGBTexture = sheet != null;
            t.alphaIsTransparency = sheet != null;
            t.textureCompression = TextureImporterCompression.Uncompressed;
            t.mipmapEnabled = false;
            t.filterMode = FilterMode.Point;
            t.wrapMode = TextureWrapMode.Clamp;
            t.npotScale = TextureImporterNPOTScale.None;
            if (sheet != null)
            {
                t.spriteImportMode = SpriteImportMode.Single;
                t.spritePixelsPerUnit = 32;
                var settings = new TextureImporterSettings();
                t.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = new Vector2(sheet.pivotUnity[0], sheet.pivotUnity[1]);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                t.SetTextureSettings(settings);
            }
            else if (single)
            {
                var settings = new TextureImporterSettings();
                t.ReadTextureSettings(settings);
                settings.singleChannelComponent = TextureImporterSingleChannelComponent.Red;
                t.SetTextureSettings(settings);
                var pc = t.GetPlatformTextureSettings("Standalone");
                pc.overridden = true;
                pc.format = TextureImporterFormat.R8;
                t.SetPlatformTextureSettings(pc);
            }
            if (importer == null) t.SaveAndReimport();
        }
    }

    // Also configure first import when bringing the bake into an empty Library.
    sealed class HallSquareImporter : AssetPostprocessor
    {
        // Run after ArtImportPipeline stamps the project defaults.
        public override int GetPostprocessOrder() => 100;

        void OnPreprocessTexture()
        {
            if (!assetImporter.importSettingsMissing || !assetPath.EndsWith(".png", StringComparison.Ordinal)) return;
            bool snow = assetPath.StartsWith(HallSquareSheets.Snow, StringComparison.Ordinal);
            if (!snow && !assetPath.StartsWith(HallSquareSheets.Root, StringComparison.Ordinal)) return;
            string key = Path.GetFileNameWithoutExtension(assetPath);
            foreach (var sheet in HallSquareSheets.Read())
            {
                bool colour = !snow && key == sheet.name;
                bool single = snow || key == sheet.name + "_emit";
                if (key != sheet.name && (snow || (!single && key != sheet.name + "_normal" && key != sheet.name + "_mask"))) continue;
                HallSquareSheets.Configure(assetPath, colour ? sheet : null, single, (TextureImporter)assetImporter);
                return;
            }
        }
    }
}
