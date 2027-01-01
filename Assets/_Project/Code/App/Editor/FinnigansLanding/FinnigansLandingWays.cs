using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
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
    /// The ways through the city: the streets' floor, both road bridges, the quays' edges and the scow over from the Point.
    /// Places and sizes are read from the ground's plan.json and the pieces' record; nothing is typed in here.
    /// </summary>
    public static class FinnigansLandingWays
    {
        public const string Root = "FinnigansWays";
        public const string RoadFolder = "RoadFloor/FinnigansLanding";
        public const string BridgePrefab = "Assets/_Project/Prefabs/Bridges/FinnigansRoadBridge.prefab";
        public const string BridgeDef = "Assets/_Project/Data/Bridges/FinnigansRoadBridge.asset";
        public const string ScowDef = "Assets/_Project/Data/Bridges/FinnigansCrossing.asset";
        public const string Art = "Assets/_Project/Art/Sprites/FinnigansLanding/";
        /// <summary>The street a piece stands on is drawn this far over the water its picture's pivot lies on, pixels (the kit's drop).</summary>
        const float PivotDropPixels = 56f;
        static float Drop => PivotDropPixels / ArtScale.PixelsPerMetre;

        static class ArtScale { public const float PixelsPerMetre = 32f; }

        [MenuItem("Hidden Harbours/Regions/Finnigan's Landing/Apply Streets, Bridges and Quays")]
        public static void Apply()
        {
            string path = FinnigansLandingBuilder.LoadPlan().ScenePath;
            var scene = SceneManager.GetActiveScene();
            if (scene.path != path) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var plan = Read(FinnigansLandingBuilder.GroundFolder + "/plan.json");
            var cells = Read(Art + "FinnigansCells.json").Get("cells");
            var bridge = BuildBridge(cells);
            var old = scene.GetRootGameObjects().SingleOrDefault(g => g.name == Root);
            var root = new GameObject(Root);
            try
            {
                Streets(scene);
                SeaFloor(scene);
                foreach (var row in plan.Get("bridges").Items) Place(bridge, root.transform, row);
                Quays(root.transform, plan, cells);
                Crossing(root.transform, plan, cells);
                Truck(root.transform, plan.Get("truck"));
                Ends(root.transform, plan, cells);
            }
            catch { Object.DestroyImmediate(root); throw; }
            if (old != null) Object.DestroyImmediate(old);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
        }

        /// <summary>What the saved scene holds, or a throw at the first thing missing.</summary>
        public static string Check(Scene scene)
        {
            var root = scene.GetRootGameObjects().Single(g => g.name == Root);
            var bridges = root.GetComponentsInChildren<RoadBridge>(true);
            var scows = root.GetComponentsInChildren<HarbourScow>(true);
            var floors = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<RoadFloorStreamer>(true)).ToArray();
            if (bridges.Length != 2 || bridges.Any(b => b.Def == null) || scows.Length != 1 || floors.Length != 1)
                throw new InvalidOperationException("The city's bridges, scow or street floor did not take.");
            return "2 bridges, 1 scow, " + root.GetComponentsInChildren<EdgeCollider2D>(true).Length + " walls, "
                + root.GetComponentsInChildren<SceneLight>(true).Length + " lamps, "
                + scene.GetRootGameObjects().Where(g => g.name == MarksRoot).Sum(g => g.transform.childCount) + " marks, "
                + root.GetComponentsInChildren<BoxCollider2D>(true).Count(b => b.name == Works && b.enabled && !b.isTrigger) + " barrier";
        }

        static Json Read(string path) => Json.Parse(File.ReadAllText(path), path);
        static float Number(Json v) => v.Float("the city's ways");
        static Vector2 Point(Json v) => new(Number(v.Items[0]), Number(v.Items[1]));

        internal static T Load<T>(string path) where T : Object
            => AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new FileNotFoundException("Missing " + path);

        static GameObject Child(Transform parent, string name, Vector2 local)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            return go;
        }

        static SpriteRenderer Draw(GameObject go, Sprite sprite, int order)
        {
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        // ---- the streets' floor: baked chunks, streamed as the camera reaches them -----------------------------

        static void Streets(Scene scene)
        {
            var splat = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<TerrainSplatSurface>(true)).Single();
            if (!splat.TryGetComponent<RoadFloorStreamer>(out var floor)) floor = splat.gameObject.AddComponent<RoadFloorStreamer>();
            floor.Configure(splat, RoadFolder, RoadFloorStreamer.DefaultCapacity, RoadFloorStreamer.DefaultUploadsPerFrame,
                RoadFloorStreamer.DefaultDecodesInFlight, RoadFloorStreamer.DefaultRingChunks, null);
            EditorUtility.SetDirty(floor);
        }

        // ---- the bottom's colour under the shallow water --------------------------------------------------------------

        static void SeaFloor(Scene scene)
        {
            var colour = AssetDatabase.LoadAssetAtPath<Texture2D>(FinnigansLandingBuilder.SeaFloorPath);
            if (colour == null) return;
            var water = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<WaterSurface>(true)).Single();
            water.ConfigureSeabedTexture(colour);
            EditorUtility.SetDirty(water);
        }

        // ---- the bridge, one prefab for both places ----------------------------------------------------------------

        static GameObject BuildBridge(Json cells)
        {
            var def = Load<RoadBridgeDef>(BridgeDef);
            var go = new GameObject("FinnigansRoadBridge");
            try
            {
                go.AddComponent<RoadBridge>().Configure(def, "");
                // The deck draws over every hull and under every walker on it: sorted at its far edge, and its near
                // parapet at its near one.
                Picture(go.transform, cells, "FinnigansRoadBridgeDeck", def.DeckSortsAt);
                Picture(go.transform, cells, "FinnigansRoadBridgeNear", -def.HalfWidth);
                foreach (int side in new[] { -1, 1 })
                    foreach (int edge in new[] { -1, 1 })
                        Child(go.transform, "Parapet" + (side < 0 ? "West" : "East") + (edge < 0 ? "South" : "North"), Vector2.zero)
                            .AddComponent<EdgeCollider2D>().points = def.Wall(side, edge);
                Directory.CreateDirectory(Path.GetDirectoryName(BridgePrefab)!);
                return PrefabUtility.SaveAsPrefabAsset(go, BridgePrefab) ?? throw new IOException("The bridge prefab did not save.");
            }
            finally { Object.DestroyImmediate(go); }
        }

        static void Picture(Transform bridge, Json cells, string name, float sortAt)
        {
            var row = cells.Get(name);
            var picture = Child(bridge, name, new Vector2(0f, -Drop));
            foreach (var file in row.Get("pieces").Items)
            {
                var piece = Child(picture.transform, "Piece", Vector2.zero);
                Draw(piece, Load<Sprite>(Art + file.Get("file").Text), SortingBands.DecorFloor);
                piece.AddComponent<YSortSprite>().SortPivotYOffset = sortAt + Drop;
            }
            Lamps(picture.transform, row);
        }

        static void Lamps(Transform picture, Json row)
        {
            foreach (string glow in row.Has("glows") ? row.Get("glows").Items.Select(g => g.Get("file").Text) : new[] { row.Get("glow").Text })
            {
                var glass = Child(picture, "Glass", Vector2.zero);
                var sr = Draw(glass, Load<Sprite>(Art + glow), SceneLight.MaxSortingOrder);
                glass.AddComponent<NightGlass>().Bind(sr);
                sr.enabled = false;
            }
            // Every lantern glows; of the two on a post one lights the ground, since pools that overlap multiply each other.
            var pivot = new Vector2(Number(row.Get("px")), Number(row.Get("py")));
            var heads = row.Get("lamps").Items.Where(l => !l.Get("kind").Text.StartsWith("navigation", StringComparison.Ordinal))
                .Select(l => (Kind: l.Get("kind").Text, At: new Vector2(Number(l.Get("x")) - pivot.x, pivot.y - Number(l.Get("y"))) / ArtScale.PixelsPerMetre))
                .OrderBy(l => l.At.x).ToList();
            for (int i = 0; i < heads.Count; i++)
            {
                bool pair = i + 1 < heads.Count && heads[i + 1].Kind == heads[i].Kind && heads[i + 1].At.x - heads[i].At.x < PairMetres;
                float height = heads[i].Kind.StartsWith("newel", StringComparison.Ordinal) ? NewelHeadMetres : heads[i].Kind == "lampPost" ? QuayPostHeadMetres : PostHeadMetres;
                bool quay = heads[i].Kind == "lampPost";
                Lamp(picture, heads[i].At, height, quay, lightsGround: true);
                if (!pair) continue;
                Lamp(picture, heads[++i].At, height, quay, lightsGround: false);
            }
        }

        // Read off the bridge's drawing: how far apart a post's two lanterns hang, and how high a head stands over the walk.
        const float PairMetres = 1.5f, PostHeadMetres = 3.6f, NewelHeadMetres = 1.3f, QuayPostHeadMetres = 4f;
        // Pools that overlap multiply each other, so a reach is measured against the posts' own spacing: the bridge's stand 12 m apart on
        // both sides of a 9 m road, the quay's 9 m apart in one row on pale stone. Any further and the light is brightest, and orange,
        // midway between two posts. A step less red than Nine Mile Creek's street posts, so the brick stays brick.
        const float BridgeStrength = 1f, BridgeReachMetres = 9.3f, QuayStrength = 0.8f, QuayReachMetres = 6.2f, StreetGlowMetres = 0.6f;
        internal static readonly Color StreetColour = new Color(1f, 0.8f, 0.54f);

        static void Lamp(Transform parent, Vector2 head, float height, bool quay, bool lightsGround)
        {
            var lamp = Child(parent, "Lamp", head + Vector2.down * height * IsoGround.HeightScale);
            var source = lamp.AddComponent<SceneLight>();
            source.LampHeightMeters = lightsGround ? height : 0f;   // a lamp with no height throws no light on the ground
            source.BloomLiftMetres = height * IsoGround.HeightScale;
            var preset = lamp.AddComponent<PreconfiguredLight>();
            preset.Preset = LightPresets.Kind.Lightpost;
            preset.ReachOverrideMetres = quay ? QuayReachMetres : BridgeReachMetres;
            preset.IntensityScale = quay ? QuayStrength : BridgeStrength;
            preset.FittingColour = StreetColour;
            preset.FittingWidthMetres = StreetGlowMetres / 2f;
        }

        static void Place(GameObject prefab, Transform root, Json row)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
            go.name = row.Get("id").Text;
            go.transform.localPosition = Point(row.Get("at"));
            go.GetComponent<RoadBridge>().Configure(Load<RoadBridgeDef>(BridgeDef), go.name);
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.GetComponent<RoadBridge>());
        }

        static void Truck(Transform root, Json row)
        {
            var truck = Child(root, "vehicle.finnigans_pickup", Point(row.Get("at")));
            truck.transform.rotation = Quaternion.Euler(0f, 0f, Number(row.Get("heading")));
            truck.AddComponent<Rigidbody2D>().gravityScale = 0f;
            var parked = truck.AddComponent<ParkedVehicle>();
            parked.Configure(Load<VehicleDef>(NineMileCreekTruckPark.Modern3500DefPath), drivable: true);
            parked.ConfigureKeeping(truck.name, "region.finnigans_landing");   // she stays where she was left
        }

        // ---- the quays' edges ----------------------------------------------------------------------------------------

        static void Quays(Transform root, Json plan, Json cells)
        {
            var quays = Child(root, "QuayEdges", Vector2.zero).transform;
            foreach (var line in plan.Get("quays").Items)
                Child(quays, "Quay" + quays.childCount, Vector2.zero).AddComponent<EdgeCollider2D>().points = line.Items.Select(Point).ToArray();
            // Each wall hangs from the quay's edge, where the plan puts it, and the sea covers it to its own height.
            float street = Number(plan.Get("street"));
            var walls = Child(root, "QuayWalls", Vector2.zero).transform;
            foreach (var row in plan.Get("walls").Items)
            {
                string cell = "Finnigans" + string.Concat(row.Get("cell").Text.Split('_').Select(w => char.ToUpperInvariant(w[0]) + w.Substring(1)));
                var picture = cells.Get(cell);
                Vector2 lip = Point(row.Get("at"));
                var go = Child(walls, cell + "_" + walls.childCount, lip + Vector2.down * Number(picture.Get("lipPx")) / ArtScale.PixelsPerMetre);
                Draw(go, Load<Sprite>(Art + picture.Get("file").Text), SortingBands.WharfDeckMax - 1);
                go.AddComponent<TidalFaceWaterline>().Configure(lip.y, street);
                if (picture.Get("lamps").Items.Any()) Lamps(go.transform, picture);
            }
        }

        // ---- the crossing --------------------------------------------------------------------------------------------

        static void Crossing(Transform root, Json plan, Json cells)
        {
            var crossing = plan.Get("crossing");
            var ways = Child(root, "Crossing", Vector2.zero).transform;
            var def = Load<HarbourScowDef>(ScowDef);
            var ends = new Dictionary<string, Vector2>();
            foreach (string place in new[] { "point", "city" })
            {
                bool north = crossing.Get(place).Get("dir").Text == "n";
                Vector2 end = Point(crossing.Get(place).Get("at"));
                var dock = crossing.Get("dock");
                float length = Number(dock.Get("length")), width = Number(dock.Get("width"));
                Vector2 middle = end + (north ? Vector2.down : Vector2.up) * length / 2f;
                string cell = north ? "FinnigansCrossingDockNorth" : "FinnigansCrossingDockSouth", id = "dock.finnigans_crossing_" + place;
                var go = Child(ways, id, middle);
                Draw(Child(go.transform, cell, new Vector2(0f, -Drop)), Load<Sprite>(Art + cells.Get(cell).Get("file").Text), SortingBands.WharfDeckMax - 1);
                go.AddComponent<StandablePlatform>().Configure(id, new Rect(middle - new Vector2(width, length) / 2f, new Vector2(width, length)), Number(dock.Get("elevation")));
                foreach (int side in new[] { -1, 1 })
                    Child(go.transform, side < 0 ? "RailWest" : "RailEast", Vector2.zero).AddComponent<EdgeCollider2D>().points =
                        new[] { new Vector2(side * width / 2f, -length / 2f), new Vector2(side * width / 2f, length / 2f) };
                // The scow lies with the end of her clear deck just over the dock's end, so the step across is never water.
                ends[place] = end + (north ? Vector2.up : Vector2.down) * (def.DeckSize.y / 2f - Overlap);
            }
            var scow = Child(ways, "CrossingScow", ends["point"]);
            scow.AddComponent<MooredBoat>().Configure(Load<BoatOwnerDef>(ScowOwner), 0f);
            scow.AddComponent<HarbourScow>().Configure(def, ends["point"], ends["city"]);
        }

        // ---- why the way ends: road works on Route 91, and buoys along the open water -------------------------------

        static void Ends(Transform root, Json plan, Json cells)
        {
            var ends = Child(root, "WhereTheWayEnds", Vector2.zero).transform;
            var works = plan.Get("works");
            Vector2 at = Point(works.Get("at"));
            float across = Number(works.Get("across"));
            var barrier = Child(ends, Works, at);
            foreach (var (piece, cell) in new[] { ("trestle", "FinnigansWorksTrestle"), ("cone", "FinnigansWorksCone"), ("sign", "FinnigansWorksSign"), ("gravel", "FinnigansWorksGravel") })
                foreach (var row in works.Get("pieces").Get(piece).Items)
                    Standing(barrier.transform, cells, cell, Point(row));
            barrier.AddComponent<BoxCollider2D>().size = new Vector2(1.6f, across);
            WestEdge(ends);

            var buoys = new NavMarkPlanResult();
            foreach (var (side, type) in new[] { ("north", "CardinalN"), ("east", "CardinalE") })
                foreach (var row in plan.Get("marks").Get(side).Items)
                {
                    buoys.Marks.Add(new PlannedNavMark { OwnerId = Id, Id = "mark.finnigans_" + side + "_" + buoys.Marks.Count, MarkType = type,
                        SizeId = "s12", At = Point(row), SpringLowDepthMetres = 3f });
                }
            float low = FinnigansLandingBuilder.LoadPlan().Region.TideMeanLevel - FinnigansLandingBuilder.LoadPlan().Region.TideAmplitude;
            // The placer adds a root of its own each time, so what an earlier refresh placed goes first.
            foreach (var before in root.gameObject.scene.GetRootGameObjects().Where(g => g.name == MarksRoot).ToArray()) Object.DestroyImmediate(before);
            NavMarkPlacer.Place(MarksRoot, StPetersNavMarks.DefFolder, StPetersNavMarks.PrefabPath, buoys, "finnigans", low);
        }

        /// <summary>
        /// The west edge is shared with Cumberland along its southern stretch only, and the whole of its own wall stands down
        /// for that. So the rest keeps a wall of its own, just inside.
        /// </summary>
        static void WestEdge(Transform ends)
        {
            var here = FinnigansLandingBuilder.LoadPlan().Region;
            var next = Load<RegionDef>("Assets/_Project/Data/Regions/Cumberland.asset");
            Vector2 half = here.WorldSizeMeters / 2f;
            float top = Mathf.Min(half.y, next.WorldOrigin.y + next.WorldSizeMeters.y / 2f - here.WorldOrigin.y);
            float foot = Mathf.Max(-half.y, next.WorldOrigin.y - next.WorldSizeMeters.y / 2f - here.WorldOrigin.y);
            if (foot > -half.y) throw new InvalidOperationException("The shared edge no longer reaches the south corner.");
            float x = -half.x + 0.5f;
            Child(ends, "WestWall", Vector2.zero).AddComponent<EdgeCollider2D>().points = new[] { new Vector2(x, top), new Vector2(x, half.y) };
        }

        const string Works = "works.finnigans_route_91";
        const string Id = "region.finnigans_landing";
        public const string MarksRoot = "FinnigansNavMarks";
        public const string ScowOwner = "Assets/_Project/Data/Bridges/FinnigansCrossingOwner.asset";

        static void Standing(Transform parent, Json cells, string cell, Vector2 local)
        {
            var go = Child(parent, cell, local);
            Draw(go, Load<Sprite>(Art + cells.Get(cell).Get("file").Text), SortingBands.DecorFloor);
            go.AddComponent<YSortSprite>();
        }
        const float Overlap = 0.3f;
    }
}
