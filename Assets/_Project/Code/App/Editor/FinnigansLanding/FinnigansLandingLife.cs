using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Vehicles;
using HiddenHarbours.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Json = HiddenHarbours.App.Editor.KeySceneImport.Json;
using Object = UnityEngine.Object;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// Who and what stands about the Landing: parked vehicles from the fleet and a few passers-by on the ordinary routines. The places,
    /// the walks between them and the people's days are data (FinnigansLandingLife.json, the routines). Nobody here can be spoken to.
    /// </summary>
    public static class FinnigansLandingLife
    {
        public const string Root = "FinnigansLife", ParkedName = "ParkedVehicles", PeopleName = "PassersBy";
        public const string RecordPath = "Assets/_Project/Data/Terrain/FinnigansLandingRoads/FinnigansLandingLife.json";
        const string Vehicles = "Assets/_Project/Data/Vehicles/", Days = "Assets/_Project/Data/Routines/Finnigans/";
        const int CheckSeed = 1;

        [MenuItem("Hidden Harbours/Regions/Finnigan's Landing/Apply Life")]
        public static void Apply()
        {
            string path = FinnigansLandingBuilder.LoadPlan().ScenePath;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != path) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var record = Json.Parse(File.ReadAllText(RecordPath), RecordPath);
            foreach (var old in scene.GetRootGameObjects().Where(g => g.name == Root)) Object.DestroyImmediate(old);
            var root = new GameObject(Root).transform;
            var parked = Child(root, ParkedName, Vector2.zero).transform;
            foreach (var row in record.Get("parked").Items) Park(parked, row);
            People(Child(root, PeopleName, Vector2.zero), record);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
        }

        /// <summary>What the saved scene holds, or a throw at the first day that cannot be walked.</summary>
        public static string Check(Scene scene)
        {
            var root = scene.GetRootGameObjects().Single(g => g.name == Root);
            var parked = root.GetComponentsInChildren<ParkedVehicle>(true);
            var walkers = root.GetComponentsInChildren<VillagerRoutine>(true);
            var stations = root.GetComponentInChildren<RoutineStations>(true);
            foreach (var walker in walkers)
                if (RoutinePlanner.Build(walker.Routine, stations, walker.Lanes, CheckSeed, out _, out string problem) == null)
                    throw new InvalidOperationException(walker.name + ": " + problem);
            return parked.Length + " parked vehicles, " + walkers.Length + " passers-by";
        }

        /// <summary>Every place the passers-by go to, as the record has them.</summary>
        public static string[] StationIds() => Json.Parse(File.ReadAllText(RecordPath), RecordPath).Get("stations").Items.Select(s => s.Get("id").Text).ToArray();

        /// <summary>Every walk the passers-by take, by id: from each named place to the one before it, over the crossings.</summary>
        public static IEnumerable<(string id, Vector2[] points)> Walks()
        {
            var nodes = Json.Parse(File.ReadAllText(RecordPath), RecordPath).Get("nodes").Items.ToDictionary(n => n.Get("name").Text);
            foreach (var n in nodes.Values.Where(n => nodes.ContainsKey(n.Get("parent").Text)))
                yield return ("walk.finnigans_" + n.Get("name").Text,
                    n.Get("via").Items.Select(Point).Prepend(Point(n.Get("at"))).Append(Point(nodes[n.Get("parent").Text].Get("at"))).ToArray());
        }

        static float Number(Json v) => v.Float("the city's life");
        static Vector2 Point(Json v) => new(Number(v.Items[0]), Number(v.Items[1]));

        static GameObject Child(Transform parent, string name, Vector2 at)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            return go;
        }

        /// <summary>Scenery: she draws herself as the fleet does, cannot be driven, and is as solid as her own body.</summary>
        static void Park(Transform parent, Json row)
        {
            var def = FinnigansLandingWays.Load<VehicleDef>(Vehicles + row.Get("def").Text + ".asset");
            if (!def.Mesh.HasCollider) throw new InvalidOperationException(def.name + " has no solid box.");
            var go = Child(parent, row.Get("id").Text, Point(row.Get("at")));
            go.transform.rotation = Quaternion.Euler(0f, 0f, -Number(row.Get("heading")));
            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Static;
            // Her outline as it lies on the drawn ground; with no corner cut the eight points are four, two by two.
            var outline = new Vector2[VehicleFootprint.CornerCount];
            VehicleFootprint.Write(def.Mesh.ColliderMinMeters, def.Mesh.ColliderMaxMeters, 0f, go.transform.up, outline);
            go.AddComponent<PolygonCollider2D>().SetPath(0, outline.Where((_, i) => i % 2 == 0).Select(p => (Vector2)go.transform.InverseTransformVector(p)).ToArray());
            go.AddComponent<ParkedVehicle>().Configure(def, drivable: false);
        }

        static void People(GameObject root, Json record)
        {
            var nodes = record.Get("nodes").Items.ToArray();
            string[] names = nodes.Select(n => n.Get("name").Text).ToArray();
            var bends = nodes.Select(n => n.Get("via").Items.Select(Point).ToArray()).ToArray();
            var lanes = root.AddComponent<RoutineLanes>();
            lanes.Configure(nodes.Select(n => Point(n.Get("at"))).ToArray(), nodes.Select(n => Array.IndexOf(names, n.Get("parent").Text)).ToArray(), names,
                bends.Select((_, i) => bends.Take(i).Sum(b => b.Length)).ToArray(), bends.Select(b => b.Length).ToArray(), bends.SelectMany(b => b).ToArray());
            string wrong = lanes.Validate();
            if (!string.IsNullOrEmpty(wrong)) throw new InvalidOperationException(wrong);
            var stations = root.AddComponent<RoutineStations>();
            stations.Configure(record.Get("stations").Items.Select(s => new RoutineStationEntry
            {
                Id = s.Get("id").Text, Position = Point(s.Get("at")), StandHeadingDegrees = Number(s.Get("heading")),
                LaneNodeName = s.Get("node").Text, Why = s.Get("why").Text, OutOfSight = s.Has("hidden")
            }).ToArray());

            root.AddComponent<PassersByDays>();   // the market's day, and home in a gale
            foreach (var person in record.Get("people").Items)
            {
                var day = FinnigansLandingWays.Load<RoutineDef>(Days + person.Text + "Routine.asset");
                if (!day.Npc.PasserBy) throw new InvalidOperationException(day.Npc.Id + " is somebody: only passers-by walk here without a word.");
                var go = Child(root.transform, person.Text, stations.Stations.Single(s => s.Id == day.Entries[^1].StationId).Position);
                var drawn = go.AddComponent<SpriteRenderer>();
                NpcBodyDresser.Dress(go, drawn, day.Npc, "", null, Color.white, 180f);
                go.AddComponent<HeronViewGolferColours>().Configure(day.Npc.Build);
                go.AddComponent<YSortSprite>().Dynamic = true;
                go.AddComponent<VillagerRoutine>().Configure(day, stations, lanes, drawn);
            }
        }
    }
}
