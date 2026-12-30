using System;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;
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
    /// The city's buildings and what stands in its streets, a prefab to a row or a group. What stands where, what is solid, which glass is lit and where it
    /// lights the pavement are read from the buildings' own record (tools/finnigans-landing/buildings.cjs); nothing is typed in here.
    /// </summary>
    public static class FinnigansLandingBuildings
    {
        public const string Root = "FinnigansBuildings";
        public const string Art = FinnigansLandingWays.Art + "Buildings/";
        public const string RecordPath = Art + "FinnigansBuildings.json", StreetPath = Art + "FinnigansStreet.json", StreetRoot = "FinnigansStreet";
        public const string PrefabFolder = "Assets/_Project/Prefabs/Buildings/Finnigans/", TreesName = "FinnigansTrees";
        const float PixelsPerMetre = 32f;

        // A window's pool reaches across the walk to the kerb, and a wide shop front lights it more than one pane does.
        const float PaneReachMetres = 4.5f, ShopReachMetres = 5.5f, PaneStrength = 1.2f, ShopStrength = 1.8f, PaneGlass = 1f, ShopGlass = 5f, SillMetres = 1.5f;
        // The lamp by a door, the shed's over its platform, the crane's over the apron.
        const float DoorReachMetres = 4f, YardReachMetres = 7f, HighMetres = 4.5f, SignGlowMetres = 0.3f, DoorGlowMetres = 0.36f;
        // The game's lamps leave what is drawn with this alone: the upper part of a building, whose roof a street behind it would light.
        public const string UnlitMaterial = "Assets/_Project/Art/Materials/LitKeySceneBuilding.mat";
        // The street's posts stand nine to eleven metres apart: their pools meet and do not add up. The mast lights the freight apron.
        const float PostReachMetres = 6.4f, PostStrength = 1.3f, MastReachMetres = 12f;

        [MenuItem("Hidden Harbours/Regions/Finnigan's Landing/Apply Buildings")]
        public static void Apply()
        {
            string path = FinnigansLandingBuilder.LoadPlan().ScenePath;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != path) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var record = Json.Parse(File.ReadAllText(RecordPath), RecordPath);
            Stand(scene, Root, record.Get("rows").Items.Select(row => Build(row, record.Get("pictures"))).ToArray());
            var street = Json.Parse(File.ReadAllText(StreetPath), StreetPath);
            Stand(scene, StreetRoot, street.Get("rows").Items.Select(row => Build(row, street.Get("pictures"))).Append(Trees(street.Get("trees"))).ToArray());
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
        }

        static void Stand(Scene scene, string name, GameObject[] prefabs)
        {
            foreach (var old in scene.GetRootGameObjects().Where(g => g.name == name)) Object.DestroyImmediate(old);
            var root = new GameObject(name);
            foreach (var prefab in prefabs) PrefabUtility.InstantiatePrefab(prefab, root.transform);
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

        public static string CheckStreet(Scene scene)
        {
            var root = scene.GetRootGameObjects().Single(g => g.name == StreetRoot).transform;
            var trees = root.GetComponentsInChildren<TreeStateRenderer>(true);
            var pieces = root.Cast<Transform>().Where(g => g.name != TreesName).SelectMany(g => g.Cast<Transform>()).ToArray();
            if (pieces.Any(p => p.GetComponent<SpriteRenderer>().sprite == null) || trees.Any(t => t.GetComponent<SpriteRenderer>().sprite == null))
                throw new InvalidOperationException("A street piece or a tree did not take.");
            return pieces.Length + " street pieces, " + trees.Length + " trees, " + root.GetComponentsInChildren<PreconfiguredLight>(true).Length + " street lamps";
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

        static GameObject Trees(Json rows)
        {
            var defs = TreeKit6Catalog.LoadDefs().ToDictionary(d => d.SpeciesKey);
            var go = new GameObject(TreesName);
            try
            {
                foreach (var row in rows.Items)
                    TreeKit6Plant.Configure(Child(go.transform, row.Get("species").Text, Point(row.Get("at"))), defs[row.Get("species").Text],
                        (int)Number(row.Get("variant")), row.Get("stage").Text);
                return Save(go);
            }
            finally { Object.DestroyImmediate(go); }
        }

        static GameObject Save(GameObject go)
        {
            Directory.CreateDirectory(PrefabFolder);
            string path = PrefabFolder + go.name + ".prefab";
            return PrefabUtility.SaveAsPrefabAsset(go, path) ?? throw new IOException(path + " did not save.");
        }

        static GameObject Build(Json row, Json pictures)
        {
            var go = new GameObject(row.Get("prefab").Text);
            try
            {
                foreach (var building in row.Get("buildings").Items) Building(go.transform, building, pictures);
                return Save(go);
            }
            finally { Object.DestroyImmediate(go); }
        }

        static void Building(Transform street, Json row, Json pictures)
        {
            var go = Child(street, row.Get("id").Text, Point(row.Get("at")));
            var picture = pictures.Get(row.Get("picture").Text);
            float sort = row.Has("sort") ? Number(row.Get("sort")) : 0f;
            Draw(go, picture, sort, picture.Has("unlit"));
            if (picture.Has("upper")) Draw(Child(go.transform, "Upper", Vector2.zero), picture.Get("upper"), sort, true);

            var boxes = row.Get("solid").Items.Select(b => b.Items.Select(Number).ToArray()).ToArray();
            var solid = boxes.Length > 0 ? go.AddComponent<PolygonCollider2D>() : null;
            if (solid != null) solid.pathCount = boxes.Length;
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

        static void Draw(GameObject go, Json picture, float sort, bool unlit)
        {
            var drawn = go.AddComponent<SpriteRenderer>();
            drawn.sprite = Picture(picture.Get("file").Text);
            if (unlit) drawn.sharedMaterial = FinnigansLandingWays.Load<Material>(UnlitMaterial);
            drawn.sortingOrder = SortingBands.DecorFloor;
            go.AddComponent<YSortSprite>().SortPivotYOffset = sort;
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
            bool ground = lamp.Get("ground").Text == "true", post = lamp.Get("kind").Text == "post", mast = lamp.Get("kind").Text == "mast";
            var go = Child(building, "Lamp", new Vector2(Number(lamp.Get("x")), Number(lamp.Get("y"))));
            var source = go.AddComponent<SceneLight>();
            source.LampHeightMeters = ground ? height : 0f;   // a lamp with no height throws no light on the ground
            source.BloomLiftMetres = height * IsoGround.HeightScale;
            var preset = go.AddComponent<PreconfiguredLight>();
            preset.Preset = mast ? LightPresets.Kind.Floodlight : ground && !post ? LightPresets.Kind.WindowGlow : LightPresets.Kind.Lightpost;
            preset.ReachOverrideMetres = mast ? MastReachMetres : post ? PostReachMetres : height > HighMetres ? YardReachMetres : DoorReachMetres;
            preset.FittingWidthMetres = ground ? DoorGlowMetres : SignGlowMetres;
            if (!post && !mast) return;
            if (post) preset.IntensityScale = PostStrength;
            preset.FittingColour = FinnigansLandingWays.StreetColour;
        }
    }
}
