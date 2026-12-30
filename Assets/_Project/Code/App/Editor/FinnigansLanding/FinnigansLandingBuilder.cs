using System;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// The main port city's scene. CREATE makes the region from its plan (<see cref="LandSceneTemplate"/>) once; the named layers
    /// (<see cref="FinnigansLandingWays"/>) are rebuilt whole, each under its own root, so a refresh leaves everything else alone.
    /// </summary>
    public static class FinnigansLandingBuilder
    {
        public const string GroundFolder = "Assets/_Project/Data/Terrain/FinnigansLandingGround";
        public const string PlanPath = GroundFolder + "/FinnigansLandingPlan.asset";
        const string Menu = "Hidden Harbours/Regions/Finnigan's Landing/";
        public static LandScenePlanDef LoadPlan() => AssetDatabase.LoadAssetAtPath<LandScenePlanDef>(PlanPath);

        [MenuItem(Menu + "CREATE Scene")]
        public static void Create()
        {
            GroundFileIntake.ReadFinnigansFolder(GroundFolder);
            LandSceneTemplate.Create(LoadPlan());
            FinnigansLandingWays.Apply();
            FinnigansLandingBuildings.Apply();
            FinnigansLandingLife.Apply();
        }

        [MenuItem(Menu + "REFRESH Logic")]
        public static void Refresh()
        {
            GroundFileIntake.ReadFinnigansFolder(GroundFolder);
            EditorSceneManager.OpenScene(LoadPlan().ScenePath, OpenSceneMode.Single);
            LandSceneTemplate.Refresh(LoadPlan());
            FinnigansLandingWays.Apply();
            FinnigansLandingBuildings.Apply();
            FinnigansLandingLife.Apply();
        }

        public static void CreateCli() => Run("CREATE", Create);
        public static void RefreshCli() => Run("REFRESH", Refresh);
        public static void BakeSeaFloorCli() => Run("SEA FLOOR", BakeSeaFloor);

        public const string SeaFloorPath = "Assets/_Project/Data/Terrain/FinnigansLandingSeabed_SeabedTex.png";

        /// <summary>
        /// The colour of the bottom under the city's water, from its ground by the shared palette, two texels a metre as at
        /// St Peters and Nine Mile Creek. Refresh hands it to the scene's water.
        /// </summary>
        [MenuItem(Menu + "BAKE Sea Floor Colour")]
        public static void BakeSeaFloor()
        {
            var ground = LoadPlan().Ground.Field;
            int width = Mathf.RoundToInt(ground.WorldSize.x * 2f), height = Mathf.RoundToInt(ground.WorldSize.y * 2f);
            var picture = new Texture2D(width, height, TextureFormat.RGBA32, false, false);
            try
            {
                picture.SetPixels32(SeabedBake.Build(width, height, ground.WorldMin, ground.WorldSize,
                    at => SeabedPalette.Sample(ground.ElevationAt(at)), Color.clear));
                picture.Apply(false, false);
                File.WriteAllBytes(SeaFloorPath, picture.EncodeToPNG());
            }
            finally { UnityEngine.Object.DestroyImmediate(picture); }
            AssetDatabase.ImportAsset(SeaFloorPath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(SeaFloorPath);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.alphaIsTransparency = false;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 4096;
            importer.SaveAndReimport();
        }

        static void Run(string what, Action action)
        {
            try
            {
                action();
                string path = LoadPlan().ScenePath;
                if (!File.Exists(path) || !EditorBuildSettings.scenes.Any(s => s.path == path && s.enabled))
                    throw new InvalidOperationException(what + " did not save and register its scene.");
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                Debug.Log("[finnigans] " + what + " OK: " + LandSceneTemplate.CheckWiring(LoadPlan(), scene)
                    + "; " + FinnigansLandingWays.Check(scene) + "; " + FinnigansLandingBuildings.Check(scene) + "; " + FinnigansLandingBuildings.CheckStreet(scene) + "; " + FinnigansLandingLife.Check(scene));
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }
    }
}
