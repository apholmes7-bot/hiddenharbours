using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// The light station's walk-in rooms (the keepers' house and the tower's ground room) as the light station step
    /// stands them in the committed St Peters scene. From the tower's door he walks round to the keepers' side door
    /// on the house's east wall, where the ordinary press finds the knock; at noon the shut side door keeps him out;
    /// with the shut door taken away (the stand-in for the keeper relationship opening it) he walks in at the side
    /// door, through the sitting room into the kitchen and the bathroom, up the stair into both bedrooms, down and
    /// out; then into the tower to the foot of its spiral. Every step is held walk input. With a graphics device a
    /// plate of each stop is written (HH_PLATES_OUT, else the temp cache), with the side door at night; without
    /// one the walk is still proved and no plate is written.
    /// </summary>
    public class LightStationInteriorsPlayTests
    {
        const string Region = "StPeters";
        const string Cleanup = "LightStationInteriorsCleanup";
        const string HousePrefab = "Assets/_Project/Prefabs/LightStation/LightKeepersHouse.prefab";
        const string TowerPrefab = "Assets/_Project/Prefabs/LightStation/LightTower.prefab";
        const string HousePart = "KeepersHouse", TowerPart = "Tower", DoorShut = "DoorShut";
        const float Arrive = 0.08f, StairArrive = 0.005f, GridMetres = 0.2f, Clearance = 0.025f, StallSeconds = 1.5f;
        const float DayHour = 12f;

        // The keepers' house's rooms in its plan frame (StPetersInteriors): +x south, +y east (the door side).
        // The hall partition is at x -1.00, the kitchen | bathroom partition at y 0.90; upstairs the bedrooms are
        // past x +0.90 (south) and x -1.00 (north). Each region sits a step inside its room and is asked of where he
        // is drawn standing; the route is planned to a point deeper in (Deeper) so a settle cannot slide him out.
        const float Deeper = 0.15f;
        // (his drawn body stands 1.09 m of room x north of his foot circle: a body at x 0.60 has his feet at 1.69,
        // past the sitting room partition at 1.00 by more than his foot's radius)
        static bool InSittingRoom(Vector2 m, float d = 0f) => m.x > 0.60f + d;
        static bool InKitchen(Vector2 m, float d = 0f) => m.x < -1.30f - d && m.y < 0.60f - d;
        static bool InBathroom(Vector2 m, float d = 0f) => m.x < -1.30f - d && m.y > 1.20f + d;
        static bool InSouthBedroom(Vector2 m, float d = 0f) => m.x > 1.25f + d;
        static bool InNorthBedroom(Vector2 m, float d = 0f) => m.x < -1.35f - d;

        readonly HashSet<GameObject> _residentBefore = new HashSet<GameObject>();
        readonly List<string> _plates = new List<string>();
        PlayerWalkController _walker;
        Rigidbody2D _body;
        CircleCollider2D _foot;
        HeldWalkIntents _held;
        SaveService _save;
        ISaveService _previousSave;
        string _previousPath;
        float _timeScale, _captureBefore, _radius;
        Vector2 _footOffset;
        bool _loaded;

        static List<GameObject> PersistentRoots()
        {
            var probe = new GameObject("light station interiors persistent probe");
            Object.DontDestroyOnLoad(probe);
            Scene scene = probe.scene;
            Object.DestroyImmediate(probe);
            return scene.GetRootGameObjects().ToList();
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _loaded = false;
            _plates.Clear();
            _timeScale = Time.timeScale;
            _captureBefore = Time.captureDeltaTime;
            _residentBefore.Clear();
            foreach (GameObject root in PersistentRoots()) _residentBefore.Add(root);
            string run = System.Environment.GetEnvironmentVariable(SaveStore.TestRunSaveVariable);
            Assert.That(run, Is.Not.Null.And.Not.Empty, "TestRunSave must redirect before entering Play");
            Assert.That(SaveStore.ActivePath, Is.EqualTo(run));
            _save = Object.FindAnyObjectByType<SaveService>();
            Assert.That(_save, Is.Not.Null, "The BeforeSceneLoad save bootstrap ran");
            _previousPath = _save.SavePath;
            Assert.That(_previousPath, Is.EqualTo(run), "The shared save must never be opened");
            _previousSave = GameServices.Save;
            _save.Open(Path.Combine(Path.GetDirectoryName(run), "light-station-interiors.json"));
            GameServices.Save = _save;
            GameServices.Save.SetFlag(ArrivalOpening.ArrivedFlagKey, true);
            Time.timeScale = 1f;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            _held?.Release();
            LogAssert.ignoreFailingMessages = false;
            if (_loaded)
            {
                Scene clean = SceneManager.GetSceneByName(Cleanup);
                if (!clean.IsValid()) clean = SceneManager.CreateScene(Cleanup);
                SceneManager.SetActiveScene(clean);
                Scene region = SceneManager.GetSceneByName(Region);
                if (region.IsValid() && region.isLoaded) yield return HiddenHarbours.Tests.Support.SceneSettle.Unload(region);
            }
            foreach (GameObject root in PersistentRoots())
                if (root != null && !_residentBefore.Contains(root)) Object.DestroyImmediate(root);
            GameServices.Reset();
            if (_save != null && _previousPath != null) _save.Open(_previousPath);
            GameServices.Save = _previousSave;
            Time.timeScale = _timeScale;
            Time.captureDeltaTime = _captureBefore;
            _held = null;
            _walker = null;
            _save = null;
            _previousPath = null;
            yield return null;
        }

        IEnumerator LoadIslandWalker()
        {
            LogAssert.ignoreFailingMessages = true;
            _loaded = true;
            yield return HiddenHarbours.Tests.Support.SceneSettle.Load(Region, LoadSceneMode.Single);
            for (int frame = 0; frame < 4; frame++) yield return null;
            LogAssert.ignoreFailingMessages = false;
            ShellFlow.ContinueGame();
            for (int frame = 0; frame < 4; frame++) yield return null;
            Assert.That(ShellFlow.WorldInputBlocked, Is.False);
            _walker = Object.FindObjectsByType<PlayerWalkController>(FindObjectsSortMode.None)
                .Single(p => p.isActiveAndEnabled && p.transform == GameServices.PlayerTransform);
            _body = _walker.GetComponent<Rigidbody2D>();
            _foot = _walker.GetComponents<CircleCollider2D>().Single(c => !c.isTrigger && c.enabled);
            _footOffset = _foot.transform.TransformVector(_foot.offset);
            _radius = _foot.radius * Mathf.Max(Mathf.Abs(_foot.transform.lossyScale.x), Mathf.Abs(_foot.transform.lossyScale.y));
            _held = new HeldWalkIntents();
            _walker.ConfigureWalkInput(_held);
            yield return SetHour(DayHour);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator BasilYard_WalkFromTheLaneToTheChoppingStation()
        {
            yield return LoadIslandWalker();
            var stations = Object.FindAnyObjectByType<RoutineStations>();
            var lanes = Object.FindAnyObjectByType<RoutineLanes>();
            Assert.IsTrue(stations.TryFind("station.st_peters.chopping", out var stop));
            Vector2 from = lanes.NodePositions[lanes.IndexOfNode(stop.LaneNodeName)];
            yield return Place(from);
            yield return Follow(FindOutdoorPath(from, stop.Position), "to the chopping station");
            Assert.That(Vector2.Distance(_body.position, stop.Position), Is.LessThanOrEqualTo(Arrive));
        }

#if UNITY_EDITOR
        /// <summary>His foot follows the middle of the village roads and walks to the end and back, then goes a metre in
        /// and out of every gate on the island. A fence or a post on either stops him.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator VillageRoadsAndFenceGates_AreOpenToHisWalk()
        {
            const float StrideMetres = 2f;
            yield return LoadIslandWalker();
            GameServices.Clock.TimeScale = 0f;
            foreach (string road in new[] { "school_lane", "cross_walk_east", "east_walk", "farm_walk", "bluff_path", "bluff_walk", "shore_walk" })
            foreach (bool back in new[] { false, true })
            {
                var points = App.Editor.StPetersVillageYards.Read<RouteDef>("route.stpeters." + road).Points.ToArray();
                if (back) System.Array.Reverse(points);
                yield return Place(points[0] - _footOffset);
                for (int i = 1; i < points.Length; i++)
                {
                    int strides = Mathf.CeilToInt(Vector2.Distance(points[i - 1], points[i]) / StrideMetres);
                    for (int s = 1; s <= strides; s++)
                        yield return Walk(Vector2.Lerp(points[i - 1], points[i], (float)s / strides) - _footOffset, road + (back ? " back" : ""));
                }
            }
            foreach (var yard in App.Editor.StPetersYards.Yards.Where(y => y.Fence != YardFence.None))
            foreach (var gate in yard.Gates)
            {
                App.Editor.YardDressing.NearestOnBoundary(yard.Polygon, gate, out var middle, out var a, out var b);
                var outward = App.Editor.YardDressing.OutwardOf(yard, a, b);
                Vector2 outside = middle + outward - _footOffset, inside = middle - outward - _footOffset;
                yield return Place(outside);
                yield return Walk(inside, yard.Name + " in at the gate");
                yield return Walk(outside, yard.Name + " out at the gate");
            }
        }
#endif

        [UnityTest, Timeout(300000)]
        public IEnumerator RoseLane_FourCompleteDaysKeepClearOfTheHall()
        {
            yield return LoadIslandWalker();
            var hall = GameObject.Find("StPetersHallSquare/island_hall").GetComponents<PolygonCollider2D>();
            Assert.IsNotEmpty(hall);
            var roster = Object.FindObjectsByType<VillagerRoutine>(FindObjectsSortMode.None);
            foreach (string name in new[] { "RoseMacIsaac", "EileenDoiron", "GiselePoirier", "RaymondPoirier" })
            {
                var person = roster.Single(v => v.Routine != null && v.Routine.name == name + "Routine");
                var plan = person.Today;
                Assert.NotNull(plan,name);
                float rate = GameServices.SecondsPerDay / RoutineSchedule.HoursPerDay;
                int moving = 0;
                int previous = -1;
                // One game second resolves even the fastest walk down to a few centimetres.
                for (int t=0; t<86400; t++)
                {
                    var pose = plan.SampleAt(t / 3600f,rate);
                    if (pose.BlockIndex != previous)
                    {
                        Debug.Log($"Village day {name} {t/3600f:F2} {pose.Activity} {pose.Position} {pose.Shelter}");
                        previous = pose.BlockIndex;
                    }
                    if (pose.Walking) moving++;
                    foreach (var wall in hall)
                        if (wall.OverlapPoint(pose.Position))
                            Assert.Fail($"{name} inside hall at {t/3600f:F3} {pose.Position}");
                }
                Assert.Greater(moving,0,name);
            }
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator RoseLane_BothTurnedHouses_EnterVisitBothSidesAndLeave()
        {
            yield return LoadIslandWalker();
            foreach (string key in new[] { "redSaltbox", "whiteFarmhouse" })
            {
                var house = Object.FindObjectsByType<BuildingInterior>(FindObjectsSortMode.None)
                    .Single(h => h.name == key && h.gameObject.scene.name == Region);
                Assert.That(house.DoorWorld.x, Is.EqualTo(house.transform.position.x).Within(.1f), key);
                Assert.Less(house.DoorWorld.y,house.transform.position.y,key);
                DoorPoints(house,out Vector2 outside,out Vector2 inside);
                Vector2 lane = new Vector2(outside.x,11f);
                yield return Place(lane);
                yield return Walk(outside,key + " through gate");
                yield return Walk(inside,key + " through doorway");
                Assert.IsTrue(house.IsInside,key);
                var centre = (Vector2)house.transform.position;
                foreach (int side in new[] {-1,1})
                {
                    yield return Follow(FindPath(house,at => (at.x-centre.x)*side > 1f && at.y > centre.y),
                        key + " around furniture");
                    Assert.IsTrue(house.IsInside,key);
                }
                yield return Follow(PathToDoor(house,inside),key + " back to door");
                yield return Walk(outside,key + " outside");
                yield return Walk(lane,key + " through gate to lane");
                Assert.IsFalse(house.IsInside,key);
            }
        }

        [UnityTest]
        public IEnumerator TheKeepersHouseAndTheTower_AsTheSceneStandsThem_AreWalkedIntoAtNoon_ByTheSideDoor()
        {
#if !UNITY_EDITOR
            Assert.Ignore("the prefabs are checked against the project: editor only");
            yield break;
#else
            var housePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(HousePrefab);
            var towerPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(TowerPrefab);
            Assert.That(housePrefab, Is.Not.Null, HousePrefab + " is built");
            Assert.That(towerPrefab, Is.Not.Null, TowerPrefab + " is built");

            yield return LoadIslandWalker();

            // ---- the rooms as the scene stands them: the prefabs in place of the solid parts ----
            LightStationLamp station = Object.FindObjectsByType<LightStationLamp>(FindObjectsSortMode.None).Single(l => l.gameObject.scene.name == Region);
            BuildingInterior house = Room(station.transform, HousePart, housePrefab);
            BuildingInterior tower = Room(station.transform, TowerPart, towerPrefab);
            KnockDoor knock = Object.FindObjectsByType<KnockDoor>(FindObjectsSortMode.None)
                .Single(k => k.gameObject.scene.name == Region && k.name == KnockDoorName);
            Physics2D.SyncTransforms();
            for (int frame = 0; frame < 4; frame++) yield return null;

            // ---- from the tower's door round to the keepers' side door, on the east wall facing the tower ----
            DoorPoints(house, out Vector2 houseOutside, out Vector2 houseInside);
            DoorPoints(tower, out Vector2 towerOutside, out Vector2 towerInside);
            Assert.That(house.DoorWorld.x, Is.GreaterThan(house.transform.position.x + 2f), "the keepers' door is on the east wall");
            Assert.That(Vector2.Distance(knock.WorldPosition, house.DoorWorld), Is.LessThan(0.1f), "the knock is at the side door");
            yield return Place(towerOutside);
            yield return Plate("10-walk-1-from-the-tower-door");
            List<Vector2> round = FindOutdoorPath(towerOutside, houseOutside);
            int half = round.Count / 2;
            yield return Follow(round.Take(half).ToList(), "round toward the side door");
            yield return Plate("11-walk-2-toward-the-side-door");
            yield return Follow(round.Skip(half).ToList(), "to the side door");
            yield return Walk(houseOutside, "onto the side door's step");
            Assert.That(InteractResolver.TryResolveNow(new InteractActor(_body.position, Vector2.left, InteractContext.OnFoot),
                InteractResolver.DefaultFacingArcDegrees, out IInteractable atDoor), Is.True, "something answers the press at the side door");
            Assert.That(atDoor, Is.SameAs(knock), "the ordinary press at the side door knocks");
            yield return Plate("12-walk-3-at-the-side-door");

            // ---- the side door is shut: he is kept out ----
            Transform shut = house.transform.Find(DoorShut);
            Assert.That(shut, Is.Not.Null, "the keepers' side door is shut");
            yield return Push(houseInside, 2f);
            Assert.That(house.IsInside, Is.False, "the shut door keeps him out");

            // ---- at night: the side door and the keeper's lamp beside it ----
            yield return SetHour(NightHour);
            yield return Place(houseOutside);
            yield return Plate("08-house-side-door-night");
            yield return SetHour(DayHour, day: 2);

            // ---- the relationship opens it (stood in for by taking the shut door away) ----
            shut.GetComponent<Collider2D>().enabled = false;
            Physics2D.SyncTransforms();
            yield return Place(houseOutside);
            yield return Walk(houseInside, "in at the side door");
            Assert.That(house.IsInside, Is.True, "he is in the keepers' house");
            yield return Plate("15-walk-4-in-at-the-side-door");
            Assert.That(house.Level, Is.Zero);
            InteriorFootprint ground = house.FootprintFor(0);
            yield return Follow(FindPath(house, at => InSittingRoom(ground.WorldToModel(at), Deeper)), "into the sitting room");
            yield return Plate("02-house-sitting-room");

            yield return Follow(FindPath(house, at => InKitchen(ground.WorldToModel(at), Deeper)), "to the kitchen");
            Assert.That(InKitchen(ground.WorldToModel(_body.position)), Is.True, "he stands in the kitchen");
            yield return Plate("03-house-kitchen");

            yield return Follow(FindPath(house, at => InBathroom(ground.WorldToModel(at), Deeper)), "through the bathroom doorway");
            Assert.That(InBathroom(ground.WorldToModel(_body.position)), Is.True, "he stands in the bathroom");
            yield return Plate("04-house-bathroom");

            InteriorStair[] stairs = house.GetComponentsInChildren<InteriorStair>(true);
            InteriorStair up = stairs.Single(s => s.FromLevel == 0 && s.ToLevel == 1);
            InteriorStair down = stairs.Single(s => s.FromLevel == 1 && s.ToLevel == 0);
            _note = StairNote(up);
            yield return Follow(PathToStair(house, up), "to the foot of the stair", StairArrive);
            _note = "";
            yield return PressStair(up, house);
            Assert.That(house.Level, Is.EqualTo(1), "he is upstairs");

            InteriorFootprint upper = house.FootprintFor(1);
            yield return Follow(FindPath(house, at => InSouthBedroom(upper.WorldToModel(at), Deeper)), "into the south bedroom");
            Assert.That(InSouthBedroom(upper.WorldToModel(_body.position)), Is.True, "he stands in the south bedroom");
            yield return Plate("05-house-south-bedroom");
            yield return Follow(FindPath(house, at => InNorthBedroom(upper.WorldToModel(at), Deeper)), "into the north bedroom");
            Assert.That(InNorthBedroom(upper.WorldToModel(_body.position)), Is.True, "he stands in the north bedroom");
            yield return Plate("06-house-north-bedroom");

            yield return Follow(PathToStair(house, down), "to the head of the stair", StairArrive);
            yield return PressStair(down, house);
            Assert.That(house.Level, Is.Zero, "he is downstairs again");
            yield return Follow(PathToDoor(house, houseInside), "back to the side door");
            yield return Walk(houseOutside, "out of the side door");
            Assert.That(house.IsInside, Is.False, "he has left the house");

            // ---- the tower's ground room ----
            yield return Place(towerOutside);
            yield return Walk(towerInside, "in at the tower door");
            Assert.That(tower.IsInside, Is.True, "he is in the tower");
            Transform spiral = tower.transform.Find(TowerSpiralName);
            Assert.That(spiral, Is.Not.Null, "the tower has its spiral");
            Vector2[] treads = spiral.GetComponent<PolygonCollider2D>().GetPath(0);
            Vector2 stairFoot = spiral.TransformPoint((treads[0] + treads[treads.Length - 1]) * 0.5f);
            yield return Follow(FindPath(tower, at => Vector2.Distance(at + _footOffset, stairFoot) < _radius + 0.45f), "to the spiral's foot");
            Assert.That(Vector2.Distance(_body.position + _footOffset, stairFoot), Is.LessThan(_radius + 0.5f), "he stands at the stair's foot");
            yield return Plate("07-tower-ground-room");
            yield return Follow(PathToDoor(tower, towerInside), "back to the tower door");
            yield return Walk(towerOutside, "out of the tower");
            Assert.That(tower.IsInside, Is.False, "he has left the tower");
            TestContext.WriteLine("PLATES " + _plates.Count + ": " + string.Join(", ", _plates));
#endif
        }

        const string TowerSpiralName = "SpiralStair";

        const string KnockDoorName = "LightKeepersHouseDoor";
        const float NightHour = 22f;

        /// <summary>The station's part as the scene stands it: the walk-in prefab, the one child by that name.</summary>
        static BuildingInterior Room(Transform station, string part, GameObject prefab)
        {
            Transform[] named = station.Cast<Transform>().Where(t => t.name == part).ToArray();
            Assert.That(named.Length, Is.EqualTo(1), $"the station stands one {part}");
            var interior = named[0].GetComponent<BuildingInterior>();
            Assert.That(interior, Is.Not.Null, $"the station's {part} is the walk-in {prefab.name}");
            // (in Play the instance is no longer linked to its prefab: StPetersLightStationTests checks the source)
            return interior;
        }

        /// <summary>A foot-clear route over the open ground between two points outside (a 0.2 m grid round them).</summary>
        List<Vector2> FindOutdoorPath(Vector2 from, Vector2 to)
        {
            const float margin = 4f;
            Vector2 min = Vector2.Min(from, to) - Vector2.one * margin, max = Vector2.Max(from, to) + Vector2.one * margin;
            Vector2Int Key(Vector2 p) => new Vector2Int(Mathf.RoundToInt((p.x - min.x) / GridMetres), Mathf.RoundToInt((p.y - min.y) / GridMetres));
            Vector2 At(Vector2Int k) => min + new Vector2(k.x, k.y) * GridMetres;
            Vector2Int start = Key(from), goal = Key(to), end = Key(max);
            var previous = new Dictionary<Vector2Int, Vector2Int> { { start, start } };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                Vector2Int here = queue.Dequeue();
                if (Vector2.Distance(At(here), to) < GridMetres * 1.5f && Clear(At(here), to))
                {
                    var path = new List<Vector2> { to };
                    for (Vector2Int p = here; p != start; p = previous[p]) path.Add(At(p));
                    path.Reverse();
                    return path;
                }
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        Vector2Int next = here + new Vector2Int(dx, dy);
                        if (next.x < 0 || next.y < 0 || next.x > end.x || next.y > end.y || previous.ContainsKey(next)) continue;
                        Vector2 from2 = here == start ? from : At(here);
                        if (!Clear(from2, At(next))) continue;
                        previous.Add(next, here);
                        queue.Enqueue(next);
                    }
            }
            Assert.Fail($"no foot-clear way on the ground from {from} to {to} " +
                        $"({previous.Count} points reached; at the destination: " +
                        string.Join(", ", Physics2D.OverlapCircleAll(to + _footOffset, _radius + GridMetres).Where(Solid).Select(c => c.name)) + ")");
            return null;
        }

        IEnumerator SetHour(float hour, int day = 1)
        {
            Assert.That(GameServices.Clock, Is.Not.Null, "the region's clock");
            Assert.That(GameServices.Config, Is.Not.Null, "the region's config");
            GameServices.Clock.SeekTo((day + hour / 24.0) * GameServices.Config.SecondsPerDay);
            float wait = 1.2f;
            while (wait > 0f) { yield return null; wait -= Time.unscaledDeltaTime; }
            Assert.That(GameServices.Clock.HourOfDay, Is.EqualTo(hour).Within(0.5f));
        }

        void DoorPoints(BuildingInterior building, out Vector2 outside, out Vector2 inside)
        {
            InteriorFootprint floor = building.Footprint;
            Vector2 outwards = (floor.ModelToWorld(new Vector2(floor.DoorAcrossMetres,
                floor.DoorSign * (floor.LengthMetres * 0.5f + 1f))) - building.DoorWorld).normalized;
            // (0.3 out: the keepers' side door faces the tower's wall 1.40 m away)
            outside = building.DoorWorld + outwards * (_radius + building.WallThicknessMetres + 0.3f) - _footOffset;
            inside = building.DoorWorld - outwards * (_radius + building.WallThicknessMetres + 0.2f) - _footOffset;
        }

        IEnumerator Place(Vector2 outside)
        {
            _body.position = outside;
            _walker.transform.position = new Vector3(outside.x, outside.y, _walker.transform.position.z);
            Physics2D.SyncTransforms();
            return Settle();
        }

        IEnumerator Plate(string name)
        {
            for (int frame = 0; frame < 40; frame++) yield return null;   // let the follow camera arrive
            _plates.Add(name);
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) yield break;
            Camera cam = Camera.main;
            if (cam == null) yield break;
            const int h = 900;
            int w = Mathf.RoundToInt(h * cam.aspect);
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGBHalf);
            rt.Create();
            RenderTexture before = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            var read = new Texture2D(w, h, TextureFormat.RGBAFloat, false, true);
            read.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            read.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = before;
            Color[] px = read.GetPixels();
            var outTex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var bytes = new Color32[px.Length];
            for (int i = 0; i < px.Length; i++)
            {
                Color c = px[i];
                c.r = Mathf.Clamp01(c.r); c.g = Mathf.Clamp01(c.g); c.b = Mathf.Clamp01(c.b); c.a = 1f;
                bytes[i] = c.gamma;
            }
            outTex.SetPixels32(bytes);
            outTex.Apply();
            string dir = System.Environment.GetEnvironmentVariable("HH_PLATES_OUT");
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.temporaryCachePath, "LightStationInteriors");
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), outTex.EncodeToPNG());
            Object.DestroyImmediate(read);
            Object.DestroyImmediate(outTex);
            rt.Release();
            Object.DestroyImmediate(rt);
        }

        bool Solid(Collider2D collider) => collider != null && collider.enabled && !collider.isTrigger &&
            !collider.transform.IsChildOf(_walker.transform) &&
            !Physics2D.GetIgnoreLayerCollision(_foot.gameObject.layer, collider.gameObject.layer) &&
            !Physics2D.GetIgnoreCollision(_foot, collider);

        bool Clear(Vector2 a, Vector2 b)
        {
            if (Physics2D.OverlapCircleAll(b + _footOffset, _radius + Clearance).Any(Solid)) return false;
            Vector2 delta = b - a;
            return !Physics2D.CircleCastAll(a + _footOffset, _radius + Clearance, delta.normalized, delta.magnitude)
                .Any(hit => Solid(hit.collider));
        }

        IEnumerator Settle()
        {
            _held.Release();
            yield return null;
            yield return new WaitForFixedUpdate();
            yield return null;
        }

        // The walk closes its loop once a frame (the held input is read in Update) while the body moves once a physics
        // step (FixedUpdate). On a slow runner one long frame runs several steps on the same held input, and the
        // step after the release still runs on the last one, so he could coast past a 5 mm landing point by a
        // centimetre or more. Each walk therefore runs lock-step, one frame per physics step, which makes the
        // approach and the stop the same on every machine.
        static float LockStep()
        {
            float before = Time.captureDeltaTime;
            Time.captureDeltaTime = Time.fixedDeltaTime;
            return before;
        }

        IEnumerator Walk(Vector2 target, string why, float arrival = Arrive)
        {
            float capture = LockStep();
            try
            {
                float remaining = Vector2.Distance(_body.position, target) / 1.5f + 3f;
                float stalled = 0f;
                Vector2 checkpoint = _body.position;
                while (Vector2.Distance(_body.position, target) > arrival && remaining > 0f)
                {
                    _held.Walk(Vector2.ClampMagnitude((target - _body.position) / 0.4f, 1f));
                    yield return null;
                    remaining -= Time.deltaTime;
                    stalled += Time.deltaTime;
                    if (stalled < StallSeconds) continue;
                    Assert.That(Vector2.Distance(checkpoint, _body.position), Is.GreaterThan(Arrive),
                        $"{why}: blocked at {_body.position}, aiming for {target}");
                    checkpoint = _body.position;
                    stalled = 0f;
                }
                yield return Settle();
                Assert.That(Vector2.Distance(_body.position, target), Is.LessThanOrEqualTo(arrival * 1.5f), why);
            }
            finally { Time.captureDeltaTime = capture; }
        }

        /// <summary>Hold the walk toward a point for a while whether or not he gets there (the shut door).</summary>
        IEnumerator Push(Vector2 target, float seconds)
        {
            float capture = LockStep();
            try
            {
                while (seconds > 0f)
                {
                    _held.Walk(Vector2.ClampMagnitude((target - _body.position) / 0.4f, 1f));
                    yield return null;
                    seconds -= Time.deltaTime;
                }
                yield return Settle();
            }
            finally { Time.captureDeltaTime = capture; }
        }

        IEnumerator PressStair(InteriorStair stair, BuildingInterior building)
        {
            Assert.That(stair.IsAvailable, Is.True, stair.Id);
            var actor = new InteractActor(_body.position, Vector2.up, InteractContext.OnFoot);
            Assert.That(InteractResolver.TryResolveNow(actor, InteractResolver.DefaultFacingArcDegrees, out IInteractable best), Is.True);
            Assert.That(best, Is.SameAs(stair), building.name + ": the ordinary interact press finds " + stair.Id);
            best.Interact(actor);
            float budget = GameServices.StairClimbSeconds * 4f + 1f;
            while (building.IsClimbing && budget > 0f)
            {
                yield return null;
                budget -= Time.deltaTime;
            }
            Assert.That(building.IsClimbing, Is.False, "The real stair traversal finishes");
            yield return Settle();
        }

        string _note = "";

        /// <summary>What the ordinary press picks at and around a stair's point (for a failed route's message).</summary>
        string StairNote(InteriorStair stair)
        {
            var parts = new List<string> { $"stair {stair.Id} at {stair.WorldPosition} reach {stair.ReachMeters:F2} available {stair.IsAvailable}" };
            foreach (Vector2 d in new[] { Vector2.zero, Vector2.down * 0.3f, Vector2.up * 0.3f, Vector2.left * 0.3f, Vector2.right * 0.3f })
            {
                Vector2 at = stair.WorldPosition + d;
                bool any = InteractResolver.TryResolveNow(new InteractActor(at, Vector2.up, InteractContext.OnFoot),
                    InteractResolver.DefaultFacingArcDegrees, out IInteractable best);
                parts.Add($"{d}: {(any ? best.Id + " (" + best.GetType().Name + ")" : "nothing")} clear {Clear(at, at)}");
            }
            return string.Join("; ", parts);
        }

        List<Vector2> PathToStair(BuildingInterior building, InteriorStair stair) =>
            FindPath(building, at => Vector2.Distance(at, stair.WorldPosition) <= stair.ReachMeters - Arrive * 1.25f &&
                InteractResolver.TryResolveNow(new InteractActor(at, Vector2.up, InteractContext.OnFoot),
                    InteractResolver.DefaultFacingArcDegrees, out IInteractable best) && ReferenceEquals(best, stair));

        // (the keepers' stair foot is beside the side door: come down and he may already stand at it)
        List<Vector2> PathToDoor(BuildingInterior building, Vector2 door) =>
            Vector2.Distance(_body.position, door) < GridMetres * 1.5f ? new List<Vector2> { door } :
            FindPath(building, at => Vector2.Distance(at, door) < GridMetres && Clear(at, door))
                .Concat(new[] { door }).ToList();

        List<Vector2> FindPath(BuildingInterior building, Func<Vector2, bool> reached)
        {
            InteriorFootprint floor = building.FootprintFor(building.Level);
            int nx = Mathf.CeilToInt(floor.WidthMetres / GridMetres / 2f);
            int ny = Mathf.CeilToInt(floor.LengthMetres / GridMetres / 2f);
            var points = new Dictionary<Vector2Int, Vector2>();
            for (int x = -nx; x <= nx; x++)
                for (int y = -ny; y <= ny; y++)
                {
                    Vector2 at = floor.ModelToWorld(new Vector2(x * GridMetres, y * GridMetres));
                    if (floor.Contains(at, building.WallThicknessMetres) && Clear(at, at)) points.Add(new Vector2Int(x, y), at);
                }
            var queue = new Queue<Vector2Int>();
            var previous = new Dictionary<Vector2Int, Vector2Int>();
            var start = new Vector2Int(int.MinValue, int.MinValue);
            foreach (var point in points)
                // (a start point need not be cast to with the clearance: where he stands may be a hair from a jamb)
                if (Vector2.Distance(_body.position, point.Value) < GridMetres * 2f)
                { queue.Enqueue(point.Key); previous.Add(point.Key, start); }
            while (queue.Count > 0)
            {
                Vector2Int here = queue.Dequeue();
                if (reached(points[here]))
                {
                    var path = new List<Vector2>();
                    for (Vector2Int p = here; p != start; p = previous[p]) path.Add(points[p]);
                    path.Reverse();
                    return path;
                }
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        Vector2Int next = here + new Vector2Int(dx, dy);
                        if (previous.ContainsKey(next) || !points.ContainsKey(next) || !Clear(points[here], points[next])) continue;
                        previous.Add(next, here);
                        queue.Enqueue(next);
                    }
            }
            var reachedModel = previous.Keys.Where(points.ContainsKey).Select(k => floor.WorldToModel(points[k] + _footOffset)).ToList();
            var blockers = new SortedSet<string>();
            if (previous.Count == 0)   // nowhere to start: say what stands about his feet
                foreach (Collider2D c in Physics2D.OverlapCircleAll(_body.position + _footOffset, _radius + Clearance + GridMetres * 2f))
                    if (Solid(c)) blockers.Add((c.transform.parent != null ? c.transform.parent.name + "/" + c.name : c.name) +
                        " (" + c.GetType().Name + ") @plan " + floor.WorldToModel(c.bounds.center).ToString("F2") + " ext " + ((Vector2)c.bounds.extents).ToString("F2"));
            blockers.Add("grid points " + points.Count);
            var bodies = previous.Keys.Where(points.ContainsKey).Select(k => floor.WorldToModel(points[k])).ToList();
            if (bodies.Count > 0)
                blockers.Add($"body reachable x {bodies.Min(m => m.x):F2}..{bodies.Max(m => m.x):F2}, y {bodies.Min(m => m.y):F2}..{bodies.Max(m => m.y):F2}");
            foreach (Vector2Int k in previous.Keys.Where(points.ContainsKey))
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        Vector2 at = floor.ModelToWorld(new Vector2((k.x + dx) * GridMetres, (k.y + dy) * GridMetres));
                        foreach (Collider2D c in Physics2D.OverlapCircleAll(at + _footOffset, _radius + Clearance))
                            if (Solid(c)) blockers.Add((c.transform.parent != null ? c.transform.parent.name + "/" + c.name : c.name) +
                                " @plan " + floor.WorldToModel(c.bounds.center).ToString("F2") + " ext " + ((Vector2)c.bounds.extents).ToString("F2"));
                    }
            string span = reachedModel.Count == 0 ? "nothing" :
                $"x {reachedModel.Min(m => m.x):F2}..{reachedModel.Max(m => m.x):F2}, y {reachedModel.Min(m => m.y):F2}..{reachedModel.Max(m => m.y):F2} ({reachedModel.Count} points)";
            Assert.Fail(building.name + " has no foot-clear route on level " + building.Level + " from " + _body.position +
                " (plan " + floor.WorldToModel(_body.position) + ", foot " + floor.WorldToModel(_body.position + _footOffset) + "); foot reachable " + span + "; at its edge: " + string.Join(", ", blockers) + (_note.Length > 0 ? "; " + _note : ""));
            return null;
        }

        IEnumerator Follow(List<Vector2> path, string why, float arrival = Arrive)
        {
            while (path.Count > 0)
            {
                int next = path.Count - 1;
                while (next > 0 && !Clear(_body.position, path[next])) next--;
                yield return Walk(path[next], why, arrival);
                path.RemoveRange(0, next + 1);
            }
        }
    }
}
