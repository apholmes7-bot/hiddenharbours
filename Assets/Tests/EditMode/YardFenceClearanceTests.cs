using System;
using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.Tests.EditMode
{
    // Read saved objects (including prefab instances) independently of the builders.
    public sealed class YardFenceClearanceTests
    {
        const string Ginny = StPetersYards.GinnyPlotYard;
        const float CentreTolerance = .1f, ExtraWidth = .2f;
        static readonly string[] Island = { "WhiteFarmhouse", "WhiteGable", "School", "SageCottage", "HarbourGable", "RedSaltbox", Ginny };
        static readonly string[] Creek = { "ParishHall", "HouseSouth", "HouseNorthWest", "HouseNorth",
            "yard.nmc_sale_house_bungalow", "yard.nmc_sale_house_saltbox", "yard.nmc_sale_house_centre_gable" };

        Scene _island, _creek;
        StPetersVillageTestData _village;
        float _epsilon, _offset;
        static IEnumerable<T> All<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true));
        static IEnumerable<PropertyBoundary> Walls(Scene scene) =>
            All<PropertyBoundary>(scene).Where(w => !w.Reason.StartsWith("The quay edge:", StringComparison.Ordinal));
        static string Name(PropertyBoundary w) => w.Reason.Split(':')[0];

        [OneTimeSetUp]
        public void Open()
        {
            _village = StPetersVillageTestData.Load();
            _epsilon = _village.T("EPSILON");
            _offset = _village.T("FENCE_OFF");
            _island = EditorSceneManager.OpenPreviewScene(StPetersLayerRefresh.ScenePath);
            _creek = EditorSceneManager.OpenPreviewScene("Assets/_Project/Scenes/NineMileCreek.unity");
        }

        [OneTimeTearDown]
        public void Close()
        {
            if (_island.IsValid()) EditorSceneManager.ClosePreviewScene(_island);
            if (_creek.IsValid()) EditorSceneManager.ClosePreviewScene(_creek);
        }

        [Test]
        public void NoUnlistedBoundaries()
        {
            CollectionAssert.AreEquivalent(Island, Walls(_island).Select(Name));
            CollectionAssert.AreEquivalent(Creek, Walls(_creek).Select(Name));
            CollectionAssert.AreEquivalent(Island, StPetersYards.Yards.Where(y => y.Fence != YardFence.None).Select(y => y.Name));
            CollectionAssert.AreEquivalent(Creek, NineMileCreekYards.Yards.Where(y => y.Fence != YardFence.None).Select(y => y.Name)
                .Concat(NmcSaleHouseYards.All().Where(d => d.Fence != YardFence.None).Select(d => d.Id))
                .Concat(new[] { "HouseSouth", "HouseNorthWest", "HouseNorth" }));
        }

        static IEnumerable<(Vector2 a, Vector2 b)> Edges(IEnumerable<Vector2[]> runs)
        {
            foreach (var line in runs)
                for (int i = 1; i < line.Length; i++) yield return (line[i - 1], line[i]);
        }

        // VillageGeometry measures in ground metres. Cancel its projection for the mainland baker.
        static Vector2 Map(Vector2 p, bool creek) => creek ? new Vector2(p.x, p.y * IsoGround.GroundDepthScale) : p;

        static float Gap(List<Vector2[]> runs, Vector2[] line, float width = 0, bool creek = false, bool flat = false)
        {
            float gap = float.PositiveInfinity;
            foreach (var (x, y) in Edges(runs))
            foreach (var (u, v) in Edges(new[] { line }))
            {
                var a = Map(x, creek); var b = Map(y, creek);
                var c = Map(u, creek); var d = Map(v, creek);
                if (flat && u != v)
                {
                    var side = Map(Vector2.Perpendicular((v - u).normalized) * (width / 2), creek);
                    var strip = new[] { c + side, d + side, d - side, c - side };
                    gap = Mathf.Min(gap, VillageGeometry.PolygonDistance(new[] { a, b }, strip));
                }
                else gap = Mathf.Min(gap, VillageGeometry.SegmentDistance(a, b, c, d) - width / 2);
            }
            return gap;
        }

        [Test]
        public void FormerFarmhouseCutsGreenRow()
        {
            var diamond = new[] { new Vector2(20.65f,18.14f), new Vector2(32.88f,26),
                new Vector2(20.65f,33.86f), new Vector2(8.41f,26) };
            var road = _village.Routes.Single(r => r.Id == "route.stpeters.school_lane");
            var gap = Gap(new List<Vector2[]> { new GroundPolygon(diamond).ClosedRun() }, road.Points, road.WidthMetres);
            TestContext.Out.WriteLine($"Former WhiteFarmhouse / {road.Id}: {gap:F3} m");
            Assert.That(gap, Is.EqualTo(-2f).Within(_epsilon));
        }

        // The before plates show continuous grass at these four paint-only lines.
        // Recheck the saved paint at the actual crossing. A later ground bake
        // which paints one of them must also cut a gate there. A trodden walk is painted
        // in either of two slots: the path's own, or plain dirt.
        TerrainPlanPng.Image[] _paint;
        bool Trodden(Vector2 p, GroundFileDef grid)
        {
            var slots = new[] { TerrainPlanZones.Path, StPetersStarterSplat.Dirt };
            _paint ??= slots.Select(s => TerrainPlanPng.ReadFile(TerrainSplatAssets.PathOf(s / 4))).ToArray();
            for (int i = 0; i < slots.Length; i++)
            {
                var map = _paint[i];
                int col = (int)(map.Width * Mathf.InverseLerp(grid.RectMin.x, grid.RectMax.x, p.x));
                int row = (int)(map.Height * Mathf.InverseLerp(grid.RectMax.y, grid.RectMin.y, p.y));
                for (int y = row-2; y <= row+2; y++)
                for (int x = col-2; x <= col+2; x++)
                    if (map.Samples[(y * map.Width + x) * map.Channels + slots[i] % 4] != 0) return true;
            }
            return false;
        }

        // At Ginny's rail the plot path is worn dirt alone; on the green it is laid path. Both must read as trodden.
        [Test]
        public void PaintedWalksReadAsTroddenInEitherSlot()
        {
            var grid = StPetersTerrainPlan.LoadPlan().Ground;
            var plot = _village.Routes.Single(r => r.Id == "route.stpeters.plot_path").Points;
            var gate = StPetersYards.Require(Ginny).Gates[0];
            Assert.IsTrue(Trodden(gate, grid), "the plot path at Ginny's gate " + gate);
            Assert.IsTrue(Trodden(Vector2.Lerp(plot[plot.Length-3], plot[plot.Length-2], .5f), grid), "the plot path out on the green");
        }

        bool UnpaintedCrossing(PathDef path, GroundPolygon yard, GroundFileDef grid)
        {
            if (!path.PaintOnly || !(path.Id is "path.stp_ginnys_north_walk" or "path.stp_ginnys_hens_walk"
                or "path.stp_ginnys_woodshed_walk" or "path.stp_ginnys_garden_row")) return false;
            bool crosses = false;
            foreach (var (a,b) in Edges(new[] { yard.ClosedRun() }))
            foreach (var (c,d) in Edges(new[] { path.Points }))
            {
                if (!VillageGeometry.Intersects(a,b,c,d)) continue;
                var normal = Vector2.Perpendicular(d-c);
                var p = a + (b-a) * (Vector2.Dot(c-a,normal) / Vector2.Dot(b-a,normal));
                if (Trodden(p, grid)) return false;
                crosses = true;
            }
            return crosses;
        }

        [TestCaseSource(nameof(Island))]
        [TestCaseSource(nameof(Creek))]
        public void YardKeepsClear(string name)
        {
            bool creek = Creek.Contains(name);
            var scene = creek ? _creek : _island;
            var wall = Walls(scene).Single(w => Name(w) == name);
            var saved = wall.WorldRuns();
            var errors = new List<string>();
            var colliders = wall.GetComponentsInChildren<PolygonCollider2D>();
            Assert.AreEqual(wall.SegmentCount, colliders.Length, name + " saved collision strips");
            foreach (var (a,b) in Edges(saved))
            {
                var mid = (a+b)/2;
                var delta = colliders.Min(c => Vector2.Distance(mid,
                    c.transform.TransformPoint(c.offset + c.points.Aggregate(Vector2.zero,(sum,p) => sum+p)/c.points.Length)));
                if (delta > _epsilon) errors.Add($"{name} / collision strip at {mid}: shifted {delta:F3} m");
            }
            var sources = new Dictionary<string,List<Vector2[]>> { ["scene"] = saved };
            Yard yard = default;
            string key = null;
            if (!creek)
            {
                yard = StPetersYards.Require(name);
                StPetersVillageYards.TryKey(name, out key);
                sources.Add("data", yard.FenceRuns());
                if (key != null)
                {
                    var lot = _village.Lots.Single(l => l.Id == "lot.st_peters." + key);
                    CollectionAssert.AreEqual(lot.Outline, yard.Polygon.Vertices, name + " lot disagrees with yard");
                    Assert.AreEqual(lot.Gate, yard.Gates.Single(), name + " lot gate disagrees with yard");
                }
                if (name is "WhiteFarmhouse" or "WhiteGable" or "RedSaltbox")
                {
                    var piece = _village.Plan.Pieces.Single(p => p.Id == "prop.stp_vl_fence_" + key);
                    var panels = wall.transform.parent.Cast<Transform>()
                        .Where(t => t.name.StartsWith(piece.Piece + "_", StringComparison.Ordinal)).ToArray();
                    Assert.AreEqual(panels.Length, piece.CasterAnchors.Length, name + " fence caster count");
                    foreach (var anchor in piece.CasterAnchors)
                    {
                        float delta = panels.Min(t => VillageGeometry.Distance(t.position,anchor));
                        if (delta > _epsilon) errors.Add($"{name} / caster at {anchor}: panel is {delta:F3} m away");
                    }
                }
            }
            else if (name == "ParishHall") sources.Add("data", NineMileCreekYards.Require(name).FenceRuns());
            else if (name.StartsWith("yard.", StringComparison.Ordinal))
            {
                var def = NmcSaleHouseYards.All().Single(d => d.Id == name);
                var site = NmcSaleHouses.All.Single(s => s.Name == def.BuildingName).Centre;
                sources.Add("data", NmcSaleHouseYards.BlockingRuns(def).Select(r => r.Select(p => p + site).ToArray()).ToList());
            }

            foreach (var source in sources)
            {
                var runs = source.Value;
                void Check(string thing, float metres, float minimum = 0)
                {
                    if (metres < minimum - _epsilon || (minimum == 0 && metres <= _epsilon))
                        errors.Add($"{name} {source.Key} / {thing}: {metres:F3} m (needs {minimum:F3} m clear)");
                }
                if (creek) CreekRoads(name, runs, Check);
                else
                {
                    void Road(string id, Vector2[] p, float width, bool own)
                    {
                        float gap = Gap(runs, p, width);
                        // The kitchen leaves just .97 m to the farm walk. The bluff path ends at the harbour gate approach.
                        float need = own ? 0 : _offset;
                        if (name == "RedSaltbox" && id == "route.stpeters.farm_walk") need = .35f;
                        if (name == "HarbourGable" && id == "route.stpeters.bluff_path") need = .385f;
                        Check(id, gap, need);
                        if (!own) return;
                        var ends = runs.SelectMany(r => new[] { r[0], r[r.Length - 1] }).ToArray();
                        int crossings = 0;
                        foreach (var (a,b) in Edges(new[] { yard.Polygon.ClosedRun() }))
                        foreach (var (c,d) in Edges(new[] { p }))
                        {
                            if (!VillageGeometry.Intersects(a,b,c,d)) continue;
                            crossings++;
                            var normal = Vector2.Perpendicular(d-c);
                            float scale = Vector2.Dot(b-a,normal);
                            if (Mathf.Abs(scale) < _epsilon) { errors.Add(name + " runs along " + id); continue; }
                            var crossing = a + (b-a) * (Vector2.Dot(c-a,normal)/scale);
                            var posts = ends.OrderBy(q => (q-crossing).sqrMagnitude).Take(2).ToArray();
                            float distance = VillageGeometry.Distance((posts[0]+posts[1])/2, crossing);
                            if (distance > CentreTolerance + _epsilon) errors.Add($"{name} {source.Key} / {id}: gate misses by {distance:F3} m");
                            Check(id + " gate width", VillageGeometry.Distance(posts[0], posts[1]), width + ExtraWidth);
                        }
                        if (crossings == 0) errors.Add(name + " has lost its approach " + id);
                    }
                    foreach (var r in _village.Routes)
                        Road(r.Id, r.Points, r.WidthMetres, key != null ? r.LotId == "lot.st_peters." + key : r.Id == "route.stpeters.plot_path");
                    var terrain = StPetersTerrainPlan.LoadPlan();
                    foreach (var path in terrain.Paths)
                    {
                        if (name == Ginny && UnpaintedCrossing(path, yard.Polygon, terrain.Ground)) continue;
                        var points = path.Points.Length > 0 ? path.Points : path.LineSource.EndsWith("VillageToBarHeadPath")
                            ? StPetersRoutines.BarHeadRoadCentre(path) : StPetersStarterSplat.VillageToSlipPath();
                        bool own = name == Ginny && path.Id.StartsWith("path.stp_ginnys_") &&
                            Edges(new[] { yard.Polygon.ClosedRun() }).Any(edge => Edges(new[] { points }).Any(e =>
                                VillageGeometry.Intersects(edge.a, edge.b, e.a, e.b)));
                        Road(path.Id, points, path.Width, own);
                    }
                    foreach (var line in StPetersGrass.WalkedPaths) Road("starter paint", line, StPetersStarterSplat.PathWidthMetres, false);
                    foreach (var lot in _village.Lots)
                    {
                        var bounds = _village.Plan.Footprints.Single(f => f.Id == lot.FootprintId).LocalBounds;
                        var hull = VillageGeometry.Rectangle(bounds).Select(p => p + lot.Position).ToArray();
                        Check(lot.Id + " wall", PolygonGap(runs, hull), _village.T("YARD_HOLD"));
                        var door = lot.Position + lot.DoorOffset;
                        Check(lot.Id + " door", Gap(runs, new[] { door, door }));
                        if (lot.Id != "lot.st_peters." + key) Check(lot.Id, PolygonGap(runs, lot.Outline), _village.T("YARD_GAP"));
                    }
                }
                // Non-blocking planted pieces still occupy a site. The four rose hedges
                // are the saltbox's planted east border, not another plot.
                foreach (var tree in All<HiddenHarbours.Art.TreeTrunkAnchor>(scene))
                {
                    Vector2 p = tree.transform.position;
                    Check(tree.name + " trunk", Gap(runs, new[] { p, p }, creek: creek));
                }
                foreach (var plant in All<Transform>(scene))
                {
                    string id = plant.name;
                    if (name == "RedSaltbox" && (id == "rose_hedge_13" || id == "rose_hedge_14.52" ||
                        id == "rose_hedge_16.04" || id == "rose_hedge_17.56")) continue;
                    if (id.Contains("hedge") || id.Contains("bed_") || id.Contains("vegetables") || id.Contains("planter") ||
                        id.Contains("clothesline") || id == "farm_potato" || id == "farm_cabbage" || id.Contains("doorstep"))
                    {
                        Vector2 p = plant.position;
                        Check(id, Gap(runs, new[] { p, p }, creek: creek));
                    }
                }
                foreach (var poly in All<PolygonCollider2D>(scene))
                {
                    if (poly.isTrigger || poly.GetComponentInParent<PropertyBoundary>() != null) continue;
                    for (int i = 0; i < poly.pathCount; i++)
                    {
                        var points = poly.GetPath(i).Select(q => Map(poly.transform.TransformPoint(q + poly.offset), creek)).ToArray();
                        if (points.Length < 3) continue;
                        float hold = poly.name.EndsWith("_cellarHatch") || poly.name.EndsWith("_backKitchen") ||
                            poly.name.EndsWith("_wallWoodshed") || poly.name == "root_cellar" ? _village.T("YARD_HOLD") : 0;
                        // The existing school shed ends .37 m inside its rail. Keep that clearance.
                        if (name == "School" && poly.name == "school_wallWoodshed") hold = .37f;
                        Check(poly.name, PolygonGap(runs, points, creek), hold);
                    }
                }
            }
            if (sources.TryGetValue("data", out var data))
            {
                var actual = saved.SelectMany(r => r).ToArray();
                var expected = data.SelectMany(r => r).ToArray();
                if (!data.Select(r => r.Length).SequenceEqual(saved.Select(r => r.Length))) errors.Add(name + " saved run topology differs");
                else for (int i = 0; i < actual.Length; i++)
                {
                    float delta = Vector2.Distance(actual[i], expected[i]);
                    if (delta > _epsilon) errors.Add($"{name} saved vertex {i} differs by {delta:F3} m");
                }
            }
            Assert.That(errors, Is.Empty, string.Join("\n", errors));
        }

        static float PolygonGap(List<Vector2[]> runs, Vector2[] polygon, bool creek = false) =>
            Edges(runs).Min(e => VillageGeometry.PolygonDistance(new[] { Map(e.a, creek), Map(e.b, creek) }, polygon));

        void CreekRoads(string name, List<Vector2[]> runs, Action<string,float,float> check)
        {
            foreach (var def in NmcSaleHouseYards.All())
            {
                var site = NmcSaleHouses.All.Single(s => s.Name == def.BuildingName).Centre;
                foreach (var walk in def.Walks)
                {
                    var path = walk.Path.Select(p => site + p).ToArray();
                    check(walk.Id, Gap(runs, path, creek: true), 0);
                    if (def.Id != name) continue;
                    foreach (var gate in def.Gates)
                    {
                        var ends = runs.SelectMany(r => new[] { r[0], r[r.Length-1] })
                            .OrderBy(p => (p-site-gate).sqrMagnitude).Take(2).ToArray();
                        var centre = (ends[0]+ends[1])/2;
                        float miss = Edges(new[] { path }).Min(e => NmcSaleHouseYards.DistanceToSegment(centre,e.a,e.b));
                        Assert.LessOrEqual(miss, CentreTolerance, $"{name} / {walk.Id}: gate misses by {miss:F3} m");
                    }
                }
            }
            var net = NineMileCreekRoadNetwork.Load();
            foreach (var r in net.Routes.Concat(net.Flares).Concat(net.Forecourt.Routes))
            {
                // Pending the mainland road refresh. Only the named obsolete runs may cross these particular strips.
                if (name == "HouseSouth" && (r.Id == "drive.nmc_plaza_east" || r.Id == "lot.nmc_plaza_parking" || r.Id == "walk.nmc_plaza_flats_back")) continue;
                if (name == "ParishHall" && r.Id == "walk.nmc_parish_hall") continue;
                float need = name == "yard.nmc_sale_house_bungalow" && r.Id == "flare.nmc_shore_lane_l_4" ? .24f : _offset;
                check(r.Id, Gap(runs, r.Points, r.Width, true, r.Ends == "flat"), need);
            }
            var wharf = AssetDatabase.LoadAssetAtPath<KeySceneDef>("Assets/_Project/Data/KeyScenes/KeyScene_nmc_wharf.asset");
            string boards = wharf.Pieces.SelectMany(p => p.Options).Single(o => o.Key == "nmc.plan.boardwalks").Value;
            foreach (var board in (List<object>)MiniJson.Parse(boards))
            {
                string id = MiniJson.String(board, "id");
                if (name == "HouseNorthWest" && id == "boardwalk.nmc_town_south") continue;
                var line = MiniJson.List(board, "pts").Cast<List<object>>().Select(p => new Vector2((float)(double)p[0], (float)(double)p[1])).ToArray();
                check(id, Gap(runs, line, MiniJson.Float(board, "width"), true), _offset);
            }
        }

        [Test]
        public void EverySavedLaneIncludingItsBendsClearsTheWalls()
        {
            var errors = new List<string>();
            foreach (var scene in new[] { _island, _creek })
            {
                var lanes = All<RoutineLanes>(scene).ToArray();
                Assert.IsNotEmpty(lanes, scene.name);
                foreach (var t in lanes)
                foreach (var wall in Walls(scene))
                for (int i = 0; i < t.NodeCount; i++)
                {
                    if (t.NodeParents[i] < 0) continue;
                    var line = new[] { t.NodePositions[i] }.Concat(t.Via.Skip(t.ViaStart[i]).Take(t.ViaCount[i]))
                        .Append(t.NodePositions[t.NodeParents[i]]).ToArray();
                    float gap = Gap(wall.WorldRuns(), line, creek: scene == _creek);
                    if (gap <= _epsilon) errors.Add($"{Name(wall)} / {t.NodeNames[i]}: {gap:F3} m");
                }
            }
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        // A villager leaves the lane at a station's junction and walks straight to it, by the door when it is indoors.
        [Test]
        public void EveryWalkFromTheLaneToAStationClearsTheWalls()
        {
            var errors = new List<string>();
            foreach (var scene in new[] { _island, _creek })
            {
                int walked = 0;
                foreach (var table in All<RoutineStations>(scene))
                foreach (var stop in table.Stations)
                {
                    // Where the game's own director looks for them. The mainland's visitor stops have no lanes to leave.
                    var lanes = table.GetComponent<RoutineLanes>();
                    if (lanes == null && table.transform.parent != null) lanes = table.transform.parent.GetComponentInChildren<RoutineLanes>(true);
                    if (stop.OutOfSight || lanes == null) continue;
                    int node = Array.IndexOf(lanes.NodeNames, stop.LaneNodeName);
                    Assert.GreaterOrEqual(node, 0, stop.Id + " hangs off no junction");
                    var line = new List<Vector2> { lanes.NodePositions[node] };
                    if (stop.Indoors) line.Add(stop.Interior.DoorWorld);
                    line.Add(stop.Position);
                    walked++;
                    foreach (var wall in Walls(scene))
                    {
                        float gap = Gap(wall.WorldRuns(), line.ToArray(), creek: scene == _creek);
                        if (gap <= _epsilon) errors.Add($"{Name(wall)} / {stop.LaneNodeName} to {stop.Id}: {gap:F3} m");
                    }
                }
                Assert.Greater(walked, 0, scene.name + " has no stations");
                TestContext.Out.WriteLine($"{scene.name}: {walked} stations");
            }
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        // The things set out round the village, measured by the width drawn on the ground line they stand on.
        // Buildings and what is built onto them keep the wall distance, checked above, and people move.
        const float PropHoldMetres = .4f, DrawnTolerance = .005f;
        static readonly string[] PropRoots = { "StPetersHallSquare", "StPetersVillageCommons", "Shoreline" };
        static readonly string[] BuiltOn = { "Village_dress_", "_backKitchen", "_leanTo", "_wallWoodshed", "_cellarHatch" };
        static readonly (string yard, string prop, float metres)[] CloseProps =
        {
            // The gates' own leaves and the hedge planted along Rose's east rail belong to the fence.
            ("School", "gate_school", .02f), ("HarbourGable", "gate_harbour", .08f), ("RedSaltbox", "gate_rose", .08f),
            ("RedSaltbox", "rose_hedge_13", 0), ("RedSaltbox", "rose_hedge_14.52", 0),
            ("RedSaltbox", "rose_hedge_16.04", 0), ("RedSaltbox", "rose_hedge_17.56", 0),
            // A field boulder the east rail runs over, Junior's gear by his rail, and the barrow at the cellar.
            ("WhiteGable", "FieldRock_bs", 0), ("SageCottage", "gear_junior_3", .21f), ("WhiteFarmhouse", "cellar_barrow", .11f),
        };

        readonly Dictionary<Sprite, Vector2> _drawn = new Dictionary<Sprite, Vector2>();
        Vector2 DrawnSpan(Sprite sprite)
        {
            if (_drawn.TryGetValue(sprite, out var span)) return span;
            string path = AssetDatabase.GetAssetPath(sprite.texture);
            var image = new Texture2D(2, 2);
            try
            {
                Assert.IsTrue(image.LoadImage(System.IO.File.ReadAllBytes(path)), path);
                Assert.AreEqual(sprite.texture.width, image.width, path);
                var rect = sprite.rect;
                var pixels = image.GetPixels32();
                int low = int.MaxValue, high = -1;
                for (int y = (int)rect.yMin; y < (int)rect.yMax; y++)
                for (int x = (int)rect.xMin; x < (int)rect.xMax; x++)
                {
                    if (pixels[y * image.width + x].a == 0) continue;
                    low = Mathf.Min(low, x); high = Mathf.Max(high, x + 1);
                }
                Assert.GreaterOrEqual(high, 0, path + " is empty");
                span = new Vector2(low - rect.xMin - sprite.pivot.x, high - rect.xMin - sprite.pivot.x) / sprite.pixelsPerUnit;
            }
            finally { UnityEngine.Object.DestroyImmediate(image); }
            return _drawn[sprite] = span;
        }

        IEnumerable<(string name, Vector2[] line)> Props()
        {
            foreach (var art in All<SpriteRenderer>(_island))
            {
                if (art.sprite == null) continue;
                string root = art.transform.root.name;
                if (!PropRoots.Contains(root) || BuiltOn.Any(art.name.Contains) || art.GetComponent<HiddenHarbours.Art.TreeTrunkAnchor>() != null) continue;
                var span = DrawnSpan(art.sprite);
                yield return (art.name, new Vector2[] { art.transform.TransformPoint(new Vector3(span.x, 0)),
                    art.transform.TransformPoint(new Vector3(span.y, 0)) });
            }
        }

        [Test]
        public void PropsStandOffTheFencesByTheirDrawnWidth()
        {
            var errors = new List<string>();
            var props = Props().ToArray();
            Assert.IsTrue(props.Any(p => p.name.StartsWith("hens_flakes")), "the hen pen is among the props");
            foreach (var close in CloseProps) Assert.IsTrue(props.Any(p => p.name == close.prop), close.prop + " is gone: drop its exception");
            foreach (var wall in Walls(_island))
            foreach (var (name, line) in props)
            {
                float gap = Gap(wall.WorldRuns(), line);
                if (gap < PropHoldMetres * 2) TestContext.Out.WriteLine($"{Name(wall)} / {name}: {gap:F2} m, x {line[0].x:F2} to {line[1].x:F2} at y {line[0].y:F2}");
                float need = CloseProps.Where(c => c.yard == Name(wall) && c.prop == name).Select(c => c.metres).DefaultIfEmpty(PropHoldMetres).Single();
                if (gap < need - DrawnTolerance) errors.Add($"{Name(wall)} / {name}: {gap:F2} m (needs {need:F2})");
            }
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }
    }
}
