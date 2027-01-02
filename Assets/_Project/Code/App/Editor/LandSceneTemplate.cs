using System;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace HiddenHarbours.App.Editor
{
    /// <summary>CREATE once. REFRESH rewires existing objects; it never replaces owner art or transforms.</summary>
    public static class LandSceneTemplate
    {
        const string RootName = "LandRegion";
        const string LogicName = "Logic";
        const string VisualName = "Visuals";

        public static void Create(LandScenePlanDef plan)
        {
            // The new scene unloads every asset that no scene or static field holds, the plan among them,
            // and a serialized write of an unloaded asset saves null. So the wiring reads the plan from disk.
            var planPath = plan == null ? "" : AssetDatabase.GetAssetPath(plan);
            if (string.IsNullOrEmpty(planPath))
                throw new InvalidOperationException(
                    "CREATE needs the land plan saved as an asset; it re-loads the plan after opening the new scene.");
            plan.Validate();
            if (File.Exists(plan.ScenePath))
                throw new InvalidOperationException("Land scene already exists; use REFRESH Logic.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            PreflightArt(plan);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            plan = AssetDatabase.LoadAssetAtPath<LandScenePlanDef>(planPath);
            if (plan == null) throw new InvalidOperationException("Land plan did not re-load: " + planPath);
            plan.Validate();
            var root = new GameObject(RootName);
            var logic = Child(root.transform, LogicName);
            logic.gameObject.AddComponent<RegionLogicRoot>();
            var visuals = Child(root.transform, VisualName);

            // Inactive configuration is the NMC splat lesson: ExecuteAlways must see its final frame.
            var ground = Child(logic, "Ground").gameObject;
            ground.SetActive(false);
            ground.AddComponent<PaintedTidalTerrain>().Map = plan.Ground;
            ground.SetActive(true);
            var splat = Child(visuals, "SurfacePaint").gameObject;
            splat.SetActive(false);
            splat.AddComponent<TerrainSplatSurface>();
            var sea = Child(visuals, "Sea").gameObject;
            sea.SetActive(false);
            sea.AddComponent<SpriteRenderer>();
            sea.AddComponent<WaterSurface>();
            ConfigureSurfaces(plan, splat, sea);
            splat.SetActive(true); sea.SetActive(true);

            var camera = Child(visuals, "ReviewCamera").gameObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = CameraFollow.OrthoSizeForWorldHeight(CameraFollow.OnFootWorldHeightMeters);
            camera.backgroundColor = plan.Backdrop;
            camera.transform.position = (Vector3)LandScenePlanDef.Project(plan.PlayerStart) + Vector3.back * 10f;
            camera.gameObject.AddComponent<AudioListener>();
            ArtCameraSetup.ConfigurePixelPerfect(camera.gameObject);

            var loader = WaterSceneTemplate.AddSceneLoader(plan.Region.SceneName, Targets(plan));
            loader.transform.SetParent(logic, false);
            var registrar = Child(logic, "DisplayNames").gameObject.AddComponent<RegionDisplayNameRegistrar>();
            WaterSceneTemplate.SetRefArray(registrar, "_regions", new Object[] { plan.Region });
            AddAnchor(plan, logic);
            AddDoors(plan, Child(logic, "Doors"), loader);
            AddClosedEdges(plan, Child(logic, "ClosedEdges"));
            AddDevCore(plan, camera, scene);
            CheckWiring(plan, scene);
            WaterSceneTemplate.SaveAndRegister(scene, plan.ScenePath);
        }

        /// <summary>Reads back every asset reference CREATE wires, and throws on the first that did not take,
        /// so a null fails CREATE instead of being saved. Returns what it checked.</summary>
        public static string CheckWiring(LandScenePlanDef plan, Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            var logic = roots.Single(g => g.name == RootName).transform.Find(LogicName);
            Expect(logic.Find("Ground").GetComponent<PaintedTidalTerrain>(), "_map", plan.Ground);
            Expect(logic.GetComponentInChildren<RegionDisplayNameRegistrar>(true), "_regions", plan.Region);
            int lists = 1 + ExpectEach<RegionSceneLoader>(roots, "_regions", Targets(plan));
            var loader = logic.GetComponentInChildren<RegionSceneLoader>(true);
            var doors = logic.Find("Doors");
            var placed = (plan.Doors ?? Array.Empty<LandDoor>()).Where(d => d.Target != null).ToArray();
            if (doors.childCount != placed.Length)
                throw new InvalidOperationException("CREATE placed " + doors.childCount + " of " + placed.Length + " passages.");
            foreach (var door in placed)
            {
                var found = doors.Find(door.Id);
                var passage = found == null ? null : found.GetComponent<RegionPassage>();
                Expect(passage, "_target", door.Target);
                Expect(passage, "_loader", loader);
                if (passage.ArrivalKey != door.TargetArrival)
                    throw new InvalidOperationException("CREATE did not wire " + door.Id + " _arrivalKey.");
                if (passage.GetComponent<BoxCollider2D>().enabled == door.Shut)
                    throw new InvalidOperationException("CREATE left " + door.Id + "'s band " + (door.Shut ? "open." : "shut."));
            }
            int hulls = ExpectEach<BoatController>(roots, "_hull", plan.DevHull)
                + ExpectEach<ShipHold>(roots, "_hull", plan.DevHull);
            int fish = plan.DevFish == null || plan.DevFish.Length == 0 ? 0
                : plan.DevFish.Length * ExpectEach<FishingController>(roots, "_regionFish", plan.DevFish);
            return placed.Length + " passages, region in " + lists + " lists, hull " + plan.DevHull.Id + " x" + hulls +
                ", " + fish + " fish slots";
        }

        static int ExpectEach<T>(GameObject[] roots, string field, params Object[] expected) where T : Component
        {
            var found = roots.SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray();
            if (found.Length == 0) throw new InvalidOperationException("CREATE placed no " + typeof(T).Name + ".");
            foreach (var component in found) Expect(component, field, expected);
            return found.Length;
        }

        static void Expect(Component component, string field, params Object[] expected)
        {
            var property = component == null ? null : new SerializedObject(component).FindProperty(field);
            var saved = property == null ? Array.Empty<Object>() : Enumerable.Range(0, property.isArray ? property.arraySize : 1)
                .Select(i => (property.isArray ? property.GetArrayElementAtIndex(i) : property).objectReferenceValue).ToArray();
            if (property == null || expected.Any(e => e == null) || !saved.SequenceEqual(expected))
                throw new InvalidOperationException("CREATE did not wire " +
                    (component == null ? "a missing object" : component.name) + " " + field + ".");
        }

        public static RegionAnchor AddAnchor(LandScenePlanDef plan, Transform logic)
        {
            var anchor = Child(logic, "Anchor").gameObject.AddComponent<RegionAnchor>();
            var defaultArrival = Point(anchor.transform, "DefaultArrival", plan.BoatStart);
            var defaultShore = Point(anchor.transform, "DefaultShore", plan.PlayerStart);
            anchor.Configure(plan.Region.Id, defaultArrival, defaultArrival, defaultShore);
            anchor.ConfigureExtent(Vector2.zero, plan.WorldSize);
            anchor.ConfigureArrivals((plan.Doors ?? Array.Empty<LandDoor>()).Select(d => new NamedArrival(
                d.OwnArrival, d.OnFootOnly ? null : Point(anchor.transform, d.OwnArrival, d.Arrival),
                Point(anchor.transform, d.OwnArrival + "_shore", d.Disembark))).ToArray());
            return anchor;
        }

        public static void AddDoors(LandScenePlanDef plan, Transform doors, RegionSceneLoader loader)
        {
            foreach (var door in plan.Doors ?? Array.Empty<LandDoor>())
            {
                // Only this scene's half. An absent neighbour never produces a dangling passage.
                if (door.Target == null) continue;
                var passage = WaterSceneTemplate.AddPassage(door.Id, LandScenePlanDef.Project(door.Centre),
                    LandScenePlanDef.Project(door.Size), door.Target, loader, door.TargetArrival);
                passage.transform.SetParent(doors, true);
                if (door.OnFootOnly) passage.ConfigureAccess(passage.gameObject.AddComponent<LandPassageAccess>());
                SetBand(passage, door);
            }
        }

        /// <summary>A shut door's band is off (<see cref="LandDoor.Shut"/>): a disabled trigger raises no crossing.
        /// Writes only a change, so a no-op refresh stays a no-op.</summary>
        static void SetBand(RegionPassage passage, LandDoor door)
        {
            var band = passage.GetComponent<BoxCollider2D>();
            if (band.enabled != door.Shut) return;
            band.enabled = !door.Shut;
            EditorUtility.SetDirty(band);
        }

        public static void Refresh(LandScenePlanDef plan)
        {
            plan.Validate();
            var scene = SceneManager.GetActiveScene();
            if (scene.path != plan.ScenePath) throw new InvalidOperationException("Open the plan's scene before REFRESH.");
            var root = scene.GetRootGameObjects().Single(g => g.name == RootName).transform;
            var logic = root.Find(LogicName);
            var terrain = logic.Find("Ground").GetComponent<PaintedTidalTerrain>();
            if (terrain.Map != plan.Ground) { terrain.Map = plan.Ground; EditorUtility.SetDirty(terrain); }
            var loader = logic.GetComponentInChildren<RegionSceneLoader>(true);
            WaterSceneTemplate.SetRefArray(loader, "_regions", Targets(plan));
            WaterSceneTemplate.SetRefArray(logic.GetComponentInChildren<RegionDisplayNameRegistrar>(true),
                "_regions", new Object[] { plan.Region });
            foreach (var door in plan.Doors ?? Array.Empty<LandDoor>())
            {
                var placed = logic.Find("Doors/" + door.Id);
                if (placed == null)
                {
                    if (door.Target != null) throw new InvalidOperationException("Door needs explicit authoring: " + door.Id);
                    continue;
                }
                var passage = placed.GetComponent<RegionPassage>();
                WaterSceneTemplate.SetRef(passage, "_target", door.Target);
                WaterSceneTemplate.SetRef(passage, "_loader", loader);
                WaterSceneTemplate.SetString(passage, "_arrivalKey", door.TargetArrival);
                SetBand(passage, door);
            }
            RefreshGroundRange(plan, root.Find(VisualName));
            // No destroy/recreate, no re-paint, no transform resets, no new file IDs on a no-op refresh.
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>
        /// The two surfaces that decode the height raster keep its encoding range (and the paint its
        /// floor) as their own numbers. When the ground's range moves (a harbour dredged below the old
        /// floor), a refresh carries the plan's numbers to them; when it has not, this writes nothing.
        /// </summary>
        static void RefreshGroundRange(LandScenePlanDef plan, Transform visuals)
        {
            if (visuals == null) return;
            SetFloats(visuals.Find("SurfacePaint")?.GetComponent<TerrainSplatSurface>(),
                ("_heightMin", plan.Ground.MinElevation), ("_heightMax", plan.Ground.MaxElevation), ("_floorPaint", plan.PaintFloor));
            SetFloats(visuals.Find("Sea")?.GetComponent<WaterSurface>(),
                ("_heightMin", plan.Ground.MinElevation), ("_heightMax", plan.Ground.MaxElevation));
        }

        static void SetFloats(Object target, params (string Name, float Value)[] values)
        {
            if (target == null) return;
            var so = new SerializedObject(target);
            foreach (var (name, value) in values)
            {
                var property = so.FindProperty(name);
                if (property == null) throw new InvalidOperationException("No " + name + " on " + target.GetType().Name);
                if (property.floatValue != value) property.floatValue = value;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static RegionDef[] Targets(LandScenePlanDef plan) => new[] { plan.Region }
            .Concat((plan.Doors ?? Array.Empty<LandDoor>()).Select(d => d.Target)).Where(r => r != null).Distinct().ToArray();

        static void PreflightArt(LandScenePlanDef plan)
        {
            Required<Material>("Assets/_Project/Art/Materials/Water.mat");
            Required<Material>("Assets/_Project/Art/Materials/TerrainSplat.mat");
            Required<Sprite>("Assets/_Project/Art/Tilesets/Water/SeaTile.png");
            TerrainArrayAssets.LoadDetailRequired(TerrainArrayAssets.DetailRecipeFor("")); TerrainArrayAssets.LoadRelightRequired(TerrainArrayAssets.RelightRecipeFor(""));
        }

        static T Required<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) throw new InvalidOperationException("Missing land scene input: " + path);
            return asset;
        }

        static void ConfigureSurfaces(LandScenePlanDef plan, GameObject paint, GameObject sea)
        {
            var splat = paint.GetComponent<TerrainSplatSurface>();
            splat.Configure(Vector2.zero, plan.WorldSize, Required<Material>("Assets/_Project/Art/Materials/TerrainSplat.mat"),
                TerrainSplatSurface.DefaultSortingOrder);
            splat.ConfigureHeightMap(plan.Ground.HeightTexture, plan.Ground.MinElevation, plan.Ground.MaxElevation);
            var b = plan.HeightBands;
            splat.ConfigureBands(plan.PaintFloor, b[0], b[1], b[2], b[3], b[4], 0, 1, 0, 1);
            splat.ConfigureDetail(TerrainArrayAssets.LoadDetailRequired(TerrainArrayAssets.DetailRecipeFor("")), null);
            var relight = TerrainArrayAssets.LoadRelightRequired(TerrainArrayAssets.RelightRecipeFor(""));
            splat.ConfigureRelight(relight.Normal, relight.Light, relight.Detail, relight.Ramp);
            var s = plan.SurfacePaint;
            splat.ConfigureSplat(s[0], s[1], s[2], s[3], s[4], s[5]);
            var sr = sea.GetComponent<SpriteRenderer>();
            sr.sprite = Required<Sprite>("Assets/_Project/Art/Tilesets/Water/SeaTile.png");
            sr.sharedMaterial = Required<Material>("Assets/_Project/Art/Materials/Water.mat");
            sr.sortingOrder = SortingBands.Sea;
            WaterSceneTemplate.ConfigureLandRegionWater(sea, Vector2.zero, plan.WorldSize,
                plan.Region.SeabedTexels.x, plan.Ground.MinElevation, plan.Ground.MaxElevation, plan.MaxShoreGradient);
            sea.GetComponent<WaterSurface>().ConfigurePaintedHeightMap(plan.Ground.HeightTexture,
                Vector2.zero, plan.WorldSize, plan.Ground.MinElevation, plan.Ground.MaxElevation);
        }

        static Transform Child(Transform parent, string name)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false); return child;
        }
        static Transform Point(Transform parent, string name, Vector2 position)
        {
            var point = Child(parent, name); point.position = LandScenePlanDef.Project(position); return point;
        }

        static void AddClosedEdges(LandScenePlanDef plan, Transform parent)
        {
            var half = plan.Region.WorldSizeMeters * 0.5f;
            Edge(parent, "West", new Vector2(-half.x - plan.EdgeThickness * 0.5f, 0),
                new Vector2(plan.EdgeThickness, plan.Region.WorldSizeMeters.y));
            Edge(parent, "South", new Vector2(0, -half.y - plan.EdgeThickness * 0.5f),
                new Vector2(plan.Region.WorldSizeMeters.x, plan.EdgeThickness));
            Edge(parent, "North", new Vector2(0, half.y + plan.EdgeThickness * 0.5f),
                new Vector2(plan.Region.WorldSizeMeters.x, plan.EdgeThickness));
            // East stays physically closed just beyond the travel bands. Until NR1 it cannot leak off-map.
            Edge(parent, "East", new Vector2(half.x + plan.EdgeThickness * 0.5f, 0),
                new Vector2(plan.EdgeThickness, plan.Region.WorldSizeMeters.y));
        }
        static void Edge(Transform parent, string name, Vector2 centre, Vector2 size)
        {
            var edge = Point(parent, name, centre).gameObject.AddComponent<BoxCollider2D>();
            edge.size = LandScenePlanDef.Project(size);
        }

        static void AddDevCore(LandScenePlanDef plan, Camera review, Scene scene)
        {
            var before = scene.GetRootGameObjects();
            var handle = PersistentCoreBuilder.Build(new PersistentCoreBuilder.Params {
                Config = Required<GameConfig>(WaterSceneTemplate.GameConfigAsset), StartDory = plan.DevHull,
                RegionFish = plan.DevFish, Square = Required<Sprite>("Assets/_Project/Art/Sprites/Square.png"),
                CameraBackground = plan.Backdrop, PlayerStartPos = LandScenePlanDef.Project(plan.PlayerStart),
                BoatMooredPos = LandScenePlanDef.Project(plan.BoatStart), BoatMooredHeadingDegrees = plan.BoatHeading,
                TideGatedWalk = true, CurrentSceneName = plan.Region.SceneName,
                TideMean = plan.Region.TideMeanLevel, TideAmplitude = plan.Region.TideAmplitude, TidePhaseHours = plan.Region.TidePhaseHours
            });
            var roots = scene.GetRootGameObjects().Except(before).ToArray();
            // Travel activates destination roots before Start. Keep the inactive core one level
            // below an active envelope so that root activation cannot awaken a second rig.
            var envelope = new GameObject("DevCoreEnvelope");
            var dev = Child(envelope.transform, "DevCore").gameObject; dev.SetActive(false);
            dev.AddComponent<LandDevCoreRoots>();
            foreach (var root in roots) root.transform.SetParent(dev.transform, true);
            var gameRoot = new SerializedObject(handle.ServicesRoot.GetComponent<GameRoot>());
            gameRoot.FindProperty("_bootToTitle").boolValue = false;
            gameRoot.ApplyModifiedPropertiesWithoutUndo();
            var boat = new SerializedObject(handle.Boat);
            boat.FindProperty("_tideGatedCrossing").boolValue = true;
            boat.ApplyModifiedPropertiesWithoutUndo();
            WaterSceneTemplate.SetRefArray(handle.Loader, "_regions", Targets(plan));
            foreach (var fishing in dev.GetComponentsInChildren<FishingController>(true))
                WaterSceneTemplate.SetString(fishing, "_regionId", plan.Region.Id);
            var bootstrap = new GameObject("DevRegionBootstrap").AddComponent<DevRegionBootstrap>();
            bootstrap.Configure(dev, review);
        }
    }
}
