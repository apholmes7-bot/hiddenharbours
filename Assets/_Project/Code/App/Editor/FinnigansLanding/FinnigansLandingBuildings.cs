using System;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Json = HiddenHarbours.App.Editor.KeySceneImport.Json;
using Object = UnityEngine.Object;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// The city's buildings, a prefab to a row of the street. What stands where, what is solid, which glass is lit and where it
    /// lights the pavement are read from the buildings' own record (tools/finnigans-landing/buildings.cjs); nothing is typed in here.
    /// </summary>
    public static class FinnigansLandingBuildings
    {
        public const string Root = "FinnigansBuildings";
        public const string Art = FinnigansLandingWays.Art + "Buildings/";
        public const string RecordPath = Art + "FinnigansBuildings.json";
        public const string PrefabFolder = "Assets/_Project/Prefabs/Buildings/Finnigans/";
        const float PixelsPerMetre = 32f;

        // A window's pool reaches across the walk to the kerb, and a wide shop front lights it more than one pane does.
        const float PaneReachMetres = 3.2f, ShopReachMetres = 4.6f, PaneStrength = 0.6f, ShopStrength = 1f, PaneGlass = 1f, ShopGlass = 5f, SillMetres = 1.5f;
        // The lamp by a door, the shed's over its platform, the crane's over the apron.
        const float DoorReachMetres = 4f, YardReachMetres = 7f, HighMetres = 4.5f, SignGlowMetres = 0.3f, DoorGlowMetres = 0.36f;

        [MenuItem("Hidden Harbours/Regions/Finnigan's Landing/Apply Buildings")]
        public static void Apply()
        {
            string path = FinnigansLandingBuilder.LoadPlan().ScenePath;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != path) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var record = Json.Parse(File.ReadAllText(RecordPath), RecordPath);
            var prefabs = record.Get("rows").Items.Select(row => Build(row, record.Get("pictures"))).ToArray();
            foreach (var old in scene.GetRootGameObjects().Where(g => g.name == Root)) Object.DestroyImmediate(old);
            var root = new GameObject(Root);
            foreach (var prefab in prefabs) PrefabUtility.InstantiatePrefab(prefab, root.transform);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
        }

        /// <summary>What the saved scene holds, or a throw at the first building that did not take.</summary>
        public static string Check(Scene scene)
        {
            var root = scene.GetRootGameObjects().Single(g => g.name == Root);
            var buildings = root.transform.Cast<Transform>().SelectMany(row => row.Cast<Transform>()).ToArray();
            foreach (var building in buildings)
                if (building.GetComponent<SpriteRenderer>().sprite == null || building.GetComponent<PolygonCollider2D>().pathCount == 0)
                    throw new InvalidOperationException(building.name + " did not take.");
            var lights = root.GetComponentsInChildren<PreconfiguredLight>(true);
            return buildings.Length + " buildings in " + root.transform.childCount + " rows, " + root.GetComponentsInChildren<NightGlass>(true).Length
                + " with lit glass, " + lights.Count(l => l.PoolOnly) + " window pools, " + lights.Count(l => !l.PoolOnly) + " building lamps";
        }

        static float Number(Json v) => v.Float("the city's buildings");
        static Vector2 Point(Json v) => new(Number(v.Items[0]), Number(v.Items[1]));

        static Sprite Picture(string file)
            => AssetDatabase.LoadAssetAtPath<Sprite>(Art + file) ?? throw new FileNotFoundException("Missing " + Art + file);

        static GameObject Child(Transform parent, string name, Vector2 local)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            return go;
        }

        static GameObject Build(Json row, Json pictures)
        {
            var go = new GameObject(row.Get("prefab").Text);
            try
            {
                foreach (var building in row.Get("buildings").Items) Building(go.transform, building, pictures);
                Directory.CreateDirectory(PrefabFolder);
                string path = PrefabFolder + go.name + ".prefab";
                return PrefabUtility.SaveAsPrefabAsset(go, path) ?? throw new IOException(path + " did not save.");
            }
            finally { Object.DestroyImmediate(go); }
        }

        static void Building(Transform street, Json row, Json pictures)
        {
            var go = Child(street, row.Get("id").Text, Point(row.Get("at")));
            var drawn = go.AddComponent<SpriteRenderer>();
            drawn.sprite = Picture(pictures.Get(row.Get("picture").Text).Get("file").Text);
            drawn.sortingOrder = SortingBands.DecorFloor;
            go.AddComponent<YSortSprite>().SortPivotYOffset = row.Has("sort") ? Number(row.Get("sort")) : 0f;

            var solid = go.AddComponent<PolygonCollider2D>();
            var boxes = row.Get("solid").Items.Select(b => b.Items.Select(Number).ToArray()).ToArray();
            solid.pathCount = boxes.Length;
            for (int i = 0; i < boxes.Length; i++)
            {
                float[] b = boxes[i];
                solid.SetPath(i, new[] { new Vector2(b[0], b[1]), new Vector2(b[2], b[1]), new Vector2(b[2], b[3]), new Vector2(b[0], b[3]) });
            }

            if (row.Has("glass"))
            {
                var glass = Child(go.transform, "Glass", Vector2.zero);
                var lit = glass.AddComponent<SpriteRenderer>();
                lit.sprite = Picture(row.Get("glass").Get("file").Text);
                lit.sortingOrder = SceneLight.MaxSortingOrder;
                glass.AddComponent<NightGlass>().Bind(lit);
                lit.enabled = false;
            }
            if (row.Has("spills")) foreach (var spill in row.Get("spills").Items) WindowPool(go.transform, spill);
            foreach (var lamp in row.Get("lamps").Items) Lamp(go.transform, lamp);
        }

        /// <summary>A street window's light on the walk. The window spill is a light out of a wall, so none of it climbs the front.</summary>
        static void WindowPool(Transform building, Json spill)
        {
            float shop = Mathf.InverseLerp(PaneGlass, ShopGlass, Number(spill.Get("glass")));
            var go = Child(building, "WindowPool", new Vector2(Number(spill.Get("x")), 0f));
            var source = go.AddComponent<SceneLight>();
            source.CastsShadows = false;
            source.LampHeightMeters = SillMetres;
            source.BloomLiftMetres = SillMetres * IsoGround.HeightScale;
            var preset = go.AddComponent<PreconfiguredLight>();
            preset.Preset = LightPresets.Kind.WindowGlow;
            preset.ReachOverrideMetres = Mathf.Lerp(PaneReachMetres, ShopReachMetres, shop);
            preset.IntensityScale = Mathf.Lerp(PaneStrength, ShopStrength, shop);
            preset.PoolOnly = true;
        }

        /// <summary>A drawn fitting. Every one glows; those the record says light the ground do that too, from their wall outward.</summary>
        static void Lamp(Transform building, Json lamp)
        {
            float height = Number(lamp.Get("z"));
            bool ground = lamp.Get("ground").Text == "true";
            var go = Child(building, "Lamp", new Vector2(Number(lamp.Get("x")), Number(lamp.Get("y"))));
            var source = go.AddComponent<SceneLight>();
            source.LampHeightMeters = ground ? height : 0f;   // a lamp with no height throws no light on the ground
            source.BloomLiftMetres = height * IsoGround.HeightScale;
            var preset = go.AddComponent<PreconfiguredLight>();
            preset.Preset = ground ? LightPresets.Kind.WindowGlow : LightPresets.Kind.Lightpost;
            preset.ReachOverrideMetres = height > HighMetres ? YardReachMetres : DoorReachMetres;
            preset.FittingWidthMetres = ground ? DoorGlowMetres : SignGlowMetres;
        }
    }
}
