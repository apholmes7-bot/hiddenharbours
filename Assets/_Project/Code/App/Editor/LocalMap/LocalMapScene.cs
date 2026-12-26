using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Art.Editor;
using HiddenHarbours.Economy;
using HiddenHarbours.Vehicles;
using HiddenHarbours.World;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>Reads a region's open scene into a <see cref="LocalMapPlan"/></b>, by one rule for every region: the
    /// ground and the shore from its painted terrain, roads and paths from the lines the game walks and drives on,
    /// buildings from the ground they block, wharves from the decks a person can stand on, and the signs from the
    /// places themselves (sellers, taverns, lights, beds, fuel) or a <see cref="LocalPlaceDef"/>.
    /// </summary>
    public static class LocalMapScene
    {
        /// <summary>The largest sheet the notebook shows whole on a 1280 x 720 screen.</summary>
        public const int SheetWidth = 448, SheetHeight = 236;
        /// <summary>Bare ground kept round everything that stands in the region.</summary>
        const float EdgeMetres = 40f;
        const float ScaleStep = 0.05f;
        /// <summary>A sheet may show this much past the region's edge, so that a building at the edge is whole.</summary>
        const float PastEdgeMetres = 12f;
        /// <summary>A building blocks at least this much ground, and is drawn standing this far above it.</summary>
        const float LeastFootprint = 7f, LeastStanding = 2.4f;
        /// <summary>A big building's blocked ground reaches almost to the back of its picture, so it need stand only this much above it.</summary>
        const float BigFootprint = 25f, BigStanding = 0.4f;

        /// <summary>One sheet may be drawn no coarser than this; a region that would need more is cut into several
        /// sheets, every one at <see cref="SheetScale"/>.</summary>
        const float CoarsestScale = 1.3f, SheetScale = 1f;
        /// <summary>On one of several sheets, what is built keeps this far inside, and a sign this far so that its
        /// words find room.</summary>
        const float InsideMetres = 14f, SignInsideMetres = 30f;
        const int WholeWidth = 72;

        /// <summary>The region's sheets, one or several, in reading order.</summary>
        public static List<LocalMapPlan> Read(string regionId) => Read(regionId, out _);

        /// <param name="stands">What it was drawn from, as <see cref="Stands"/> gives it.</param>
        public static List<LocalMapPlan> Read(string regionId, out string stands)
        {
            _ground = null;
            var whole = new LocalMapPlan { Width = SheetWidth, Height = SheetHeight };
            foreach (LocalPlaceKind kind in Enum.GetValues(typeof(LocalPlaceKind)))
                if (kind != LocalPlaceKind.House && LocalMapStrings.Kind(kind).Length > 0) whole.KindWords[(int)kind] = LocalMapStrings.Kind(kind);
            ReadLetters(whole);
            ReadBuildings(whole);
            ReadDecks(whole);
            ReadSigns(whole, regionId);
            ReadWays(whole, regionId);
            stands = GroundLines() + Lines(whole);
            ReadTrees(whole);
            if (Frame(whole))
            {
                ReadGround(whole);
                KeepTheShoreWhole(whole);
                return new List<LocalMapPlan> { whole };
            }
            return Cut(whole);
        }

        /// <summary>What the map of the open scene is drawn from: one line each for the height of its ground and for the paint on it,
        /// then one for each sign, building, wharf and road, to the metre. The same as when it was drawn, or the map must be
        /// drawn again. A building is what it is and where it stands; its name in the scene is not asked.</summary>
        public static string Stands(string regionId)
        {
            var plan = new LocalMapPlan { Width = SheetWidth, Height = SheetHeight };
            ReadBuildings(plan);
            ReadDecks(plan);
            ReadSigns(plan, regionId);
            ReadWays(plan, regionId);
            return GroundLines() + Lines(plan);
        }

        /// <summary>How the line begins that gives the fingerprint of the ground's height (and so of the shore), and of its paint.</summary>
        public const string HeightLine = "height of the ground ", PaintLine = "paint of the ground ";

        /// <summary>The files and measures <see cref="Ground"/> reads, as two fingerprints.</summary>
        static string GroundLines()
        {
            var so = new SerializedObject(Surface());
            string Measure(string field)
            {
                SerializedProperty p = so.FindProperty(field);
                Vector2 v = p.propertyType == SerializedPropertyType.Vector2 ? p.vector2Value : new Vector2(p.floatValue, 0f);
                return string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0}={1:0.###},{2:0.###};", field, v.x, v.y);
            }
            string Print(string text, IEnumerable<byte[]> files)
            {
                using (var sha = System.Security.Cryptography.SHA256.Create())
                {
                    foreach (byte[] file in files.Append(System.Text.Encoding.UTF8.GetBytes(text))) sha.TransformBlock(file, 0, file.Length, null, 0);
                    sha.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
                    return string.Concat(sha.Hash.Take(8).Select(b => b.ToString("x2")));
                }
            }
            byte[] File(string field)
            {
                Object texture = so.FindProperty(field)?.objectReferenceValue;
                return texture == null ? Array.Empty<byte>() : System.IO.File.ReadAllBytes(AssetDatabase.GetAssetPath(texture));
            }
            string place = Measure("_worldCenter") + Measure("_worldSize");
            string floors = Measure("_floorGrass") + Measure("_floorMarram") + Measure("_islandCenter") + Measure("_weatherFacing") + Measure("_islandAspect");
            // The later cover is text, whose line ends a checkout may change.
            TextAsset cover = Cover(so);
            string covered = cover == null ? "" : cover.text.Replace("\r", "").Trim();
            return HeightLine + Print(place + Measure("_heightMin") + Measure("_heightMax"), new[] { File("_heightTexture") }) + "\n" +
                   PaintLine + Print(place + floors + covered, "ABCDEF".Select(c => File("_splat" + c))) + "\n";
        }

        static TerrainSplatSurface Surface()
        {
            var surface = Object.FindAnyObjectByType<TerrainSplatSurface>();
            if (surface == null) throw new InvalidOperationException("[local map] the scene has no painted ground.");
            return surface;
        }

        static TextAsset Cover(SerializedObject surface)
        {
            Object first = surface.FindProperty("_splatA").objectReferenceValue;
            return first == null ? null : Resources.Load<TextAsset>("GroundPaint/" + first.name);
        }

        static string Lines(LocalMapPlan plan)
        {
            string Metres(params LocalMapPoint[] points) => string.Join(" ", points.Select(p => Mathf.RoundToInt(p.X) + "," + Mathf.RoundToInt(p.Y)));
            IEnumerable<string> lines = plan.Signs.Select(s => $"sign {(LocalPlaceKind)s.Kind}{(s.Also > 0 ? "+" + (LocalPlaceKind)s.Also : "")} '{s.Name}' at {Metres(s.At)}")
                .Concat(plan.Buildings.Select(b => "building: " + Metres(b.Corners)))
                .Concat(plan.Decks.Select(d => "wharf: " + Metres(d.Corners)))
                .Concat(plan.Ways.Select(w => $"{w.Kind} {Mathf.RoundToInt(w.Width * 10f)} dm wide: {Metres(w.Points)}"));
            return string.Join("\n", lines.OrderBy(l => l, StringComparer.Ordinal)) + "\n";
        }

        // ---- the sheet ----

        /// <summary>One sheet round everything that stands in the region; false when it would be drawn too small.</summary>
        static bool Frame(LocalMapPlan plan)
        {
            float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
            void Take(LocalMapPoint p) { x0 = Mathf.Min(x0, p.X); x1 = Mathf.Max(x1, p.X); y0 = Mathf.Min(y0, p.Y); y1 = Mathf.Max(y1, p.Y); }
            foreach (LocalMapShape s in plan.Buildings.Concat(plan.Decks)) foreach (LocalMapPoint c in s.Corners) Take(c);
            foreach (LocalMapSign s in plan.Signs) Take(s.At);
            float scale = Mathf.Max((x1 - x0 + 2f * EdgeMetres) / plan.Width, (y1 - y0 + 2f * EdgeMetres) / plan.Height);
            plan.MetresPerPixel = Mathf.Ceil(scale / ScaleStep) * ScaleStep;
            plan.Origin = new LocalMapPoint(
                Mathf.Round((x0 + x1) * 0.5f - plan.Width * plan.MetresPerPixel * 0.5f),
                Mathf.Round((y0 + y1) * 0.5f - plan.Height * plan.MetresPerPixel * 0.5f));
            return plan.MetresPerPixel <= CoarsestScale;
        }

        /// <summary>
        /// The fewest sheets that hold everything built, each put where it holds the most that no other does yet,
        /// then moved to the middle of what is on it. They may overlap: a road is easier to follow from one to the
        /// next when a corner of it is on both.
        /// </summary>
        static List<LocalMapPlan> Cut(LocalMapPlan whole)
        {
            float wide = SheetWidth * SheetScale, high = SheetHeight * SheetScale;
            var sites = whole.Signs.Select(s => (Box: new Rect(s.At.X - SignInsideMetres, s.At.Y - SignInsideMetres, 2f * SignInsideMetres, 2f * SignInsideMetres), Worth: 6))
                .Concat(whole.Buildings.Select(b => (Box: Grown(b.Corners, InsideMetres), Worth: 1))).ToList();
            // No sheet looks far past the edge of the region, so a place at the edge stands near the sheet's own edge.
            Ground land = _ground ?? (_ground = new Ground());
            var all = new Rect(land.Centre - land.Size * 0.5f - Vector2.one * PastEdgeMetres, land.Size + 2f * PastEdgeMetres * Vector2.one);
            for (int n = 0; n < sites.Count; n++)
                sites[n] = (Rect.MinMaxRect(Mathf.Max(all.xMin, sites[n].Box.xMin), Mathf.Max(all.yMin, sites[n].Box.yMin),
                                            Mathf.Min(all.xMax, sites[n].Box.xMax), Mathf.Min(all.yMax, sites[n].Box.yMax)), sites[n].Worth);
            float left = sites.Min(s => s.Box.xMin), right = sites.Max(s => s.Box.xMax), low = sites.Min(s => s.Box.yMin), top = sites.Max(s => s.Box.yMax);
            var open = new List<(Rect Box, int Worth)>(sites);
            var frames = new List<Rect>();
            const float Step = 8f;
            while (open.Count > 0)
            {
                Rect best = default;
                float most = 0f;
                for (float y = low; y <= Mathf.Max(low, top - high) + Step; y += Step)
                    for (float x = left; x <= Mathf.Max(left, right - wide) + Step; x += Step)
                    {
                        var frame = new Rect(x, y, wide, high);
                        float got = 0f;
                        foreach (var site in open) if (Whole(frame, site.Box)) got += site.Worth;
                        if (got > most) { most = got; best = frame; }
                    }
                if (most <= 0f) throw new InvalidOperationException("[local map] something is too large for one sheet.");
                List<Rect> on = open.Where(s => Whole(best, s.Box)).Select(s => s.Box).ToList();
                best.center = new Vector2(Mathf.Round((on.Min(b => b.xMin) + on.Max(b => b.xMax)) * 0.5f), Mathf.Round((on.Min(b => b.yMin) + on.Max(b => b.yMax)) * 0.5f));
                best.x = Mathf.Clamp(best.x, all.xMin, all.xMax - wide);
                best.y = Mathf.Clamp(best.y, all.yMin, all.yMax - high);
                open.RemoveAll(s => Whole(best, s.Box));
                frames.Add(best);
            }
            // One whose every sign and building is on the others too is not needed.
            for (int n = frames.Count - 1; n >= 0; n--)
                if (sites.All(s => frames.Where((f, k) => k != n).Any(f => Whole(f, s.Box)))) frames.RemoveAt(n);
            // Nor one without a sign: nothing on it is worth a page.
            frames.RemoveAll(f => !whole.Signs.Exists(s => Whole(f, new Rect(s.At.X - 8f, s.At.Y - 8f, 16f, 16f))));
            frames = frames.OrderByDescending(f => Mathf.Round(f.center.y / (high * 0.6f))).ThenBy(f => f.center.x).ToList();

            ReadWhole(whole);
            foreach (Rect f in frames) whole.Sheets.Add(new LocalMapPoint(f.xMin, f.yMin));
            var sheets = new List<LocalMapPlan>();
            for (int n = 0; n < frames.Count; n++)
            {
                LocalMapPlan sheet = whole.SheetAt(n, SheetScale);
                ReadGround(sheet);
                sheets.Add(sheet);
            }
            return sheets;
        }

        static bool Whole(Rect frame, Rect box) => frame.xMin <= box.xMin && frame.yMin <= box.yMin && frame.xMax >= box.xMax && frame.yMax >= box.yMax;

        static Rect Grown(LocalMapPoint[] corners, float by) =>
            Rect.MinMaxRect(corners.Min(c => c.X) - by, corners.Min(c => c.Y) - by, corners.Max(c => c.X) + by, corners.Max(c => c.Y) + by);

        /// <summary>The whole region's land, a few dozen pixels wide, for the key of its sheets.</summary>
        static void ReadWhole(LocalMapPlan plan)
        {
            Ground ground = _ground ?? (_ground = new Ground());
            float scale = ground.Size.x / WholeWidth;
            var small = new LocalMapPlan { Width = WholeWidth, Height = Mathf.RoundToInt(ground.Size.y / scale), MetresPerPixel = scale };
            small.Origin = new LocalMapPoint(ground.Centre.x - ground.Size.x * 0.5f, ground.Centre.y - ground.Size.y * 0.5f);
            ReadGround(small);
            plan.WholeWidth = small.Width; plan.WholeHeight = small.Height; plan.WholeScale = scale; plan.WholeOrigin = small.Origin;
            plan.WholeLand = small.Rise.Select(r => r > 0f).ToArray();
        }
        /// <summary>Slides the sheet a little when that cuts less land at its edge, so a beach or a point just past
        /// the frame is drawn whole. Everything built stays well inside.</summary>
        static void KeepTheShoreWhole(LocalMapPlan plan)
        {
            const float Reach = 24f, Step = 4f;
            LocalMapPoint middle = plan.Origin, best = middle;
            float least = float.MaxValue;
            for (float dy = -Reach; dy <= Reach; dy += Step)
                for (float dx = -Reach; dx <= Reach; dx += Step)
                {
                    plan.Origin = new LocalMapPoint(middle.X + dx, middle.Y + dy);
                    ReadGround(plan);
                    int cut = 0;
                    for (int x = 0; x < plan.Width; x++) cut += (plan.Rise[x] > 0f ? 1 : 0) + (plan.Rise[(plan.Height - 1) * plan.Width + x] > 0f ? 1 : 0);
                    for (int y = 0; y < plan.Height; y++) cut += (plan.Rise[y * plan.Width] > 0f ? 1 : 0) + (plan.Rise[y * plan.Width + plan.Width - 1] > 0f ? 1 : 0);
                    float cost = cut + 0.5f * (Mathf.Abs(dx) + Mathf.Abs(dy));
                    if (cost < least) { least = cost; best = plan.Origin; }
                }
            plan.Origin = best;
            ReadGround(plan);
        }

        // ---- the ground ----

        // What each painted ground is on paper, in the maps' channel order (A to F).
        static readonly LocalMapGround[] Painted =
        {
            LocalMapGround.Grass, LocalMapGround.Grass, LocalMapGround.Sand, LocalMapGround.Shingle,
            LocalMapGround.Sand, LocalMapGround.Rock, LocalMapGround.Mud, LocalMapGround.Trodden,
            LocalMapGround.Marsh, LocalMapGround.Marsh, LocalMapGround.Sand, LocalMapGround.Rock,
            LocalMapGround.Rock, LocalMapGround.Rock, LocalMapGround.Rock, LocalMapGround.Rock,
            LocalMapGround.Mud, LocalMapGround.Rock, LocalMapGround.Grass, LocalMapGround.Mud,
            LocalMapGround.Trodden,
        };

        /// <summary>The region's painted ground, its files read once for a drawing.</summary>
        sealed class Ground
        {
            public readonly Vector2 Centre, Size;
            public readonly float Low, High;
            public readonly TerrainPlanPng.Image Height;
            public readonly TerrainPlanPng.Image[] Splats;

            public Ground()
            {
                var so = new SerializedObject(Surface());
                Centre = so.FindProperty("_worldCenter").vector2Value;
                Size = so.FindProperty("_worldSize").vector2Value;
                Low = so.FindProperty("_heightMin").floatValue;
                High = so.FindProperty("_heightMax").floatValue;
                Height = Png(so, "_heightTexture");
                Splats = "ABCDEF".Select(c => Png(so, "_splat" + c)).ToArray();
                _grass = so.FindProperty("_floorGrass").floatValue;
                _marram = so.FindProperty("_floorMarram").floatValue;
                _middle = so.FindProperty("_islandCenter").vector2Value;
                _weather = so.FindProperty("_weatherFacing").vector2Value;
                _aspect = so.FindProperty("_islandAspect").floatValue;
                TextAsset encoded = Cover(so);
                if (encoded == null) return;
                using (var bytes = new System.IO.MemoryStream(Convert.FromBase64String(encoded.text)))
                using (var stream = new System.IO.Compression.GZipStream(bytes, System.IO.Compression.CompressionMode.Decompress))
                using (var reader = new System.IO.BinaryReader(stream))
                    _cover = reader.ReadBytes(Splats[0].Width * Splats[0].Height);
            }

            readonly float _grass, _marram, _aspect;
            readonly Vector2 _middle, _weather;
            readonly byte[] _cover;

            /// <summary>What is seen underfoot there, as the ground is drawn in the game: the paint where there is
            /// enough of it, and otherwise what lies at that height (grass above, and beach below it down to the sea).
            /// u from the west, v from the north.</summary>
            public LocalMapGround At(float u, float v, float rise)
            {
                int best = -1;
                float most = 0f, sum = 0f;
                for (int c = 0; c < Painted.Length; c++)
                {
                    TerrainPlanPng.Image map = Splats[c / 4];
                    if (map == null || c % 4 >= map.Channels) continue;
                    float s = map.Samples[((int)(v * map.Height) * map.Width + (int)(u * map.Width)) * map.Channels + c % 4] * (map.BitDepth == 16 ? 1f / 65535f : 1f / 255f);
                    if (c == 0 || c == 18)
                    {
                        // Grass and lawn close at once. The later cover of wood floor, heath and field lies the same way up as a picture in memory.
                        if (c == 0 && _cover != null && _cover[(map.Height - 1 - (int)(v * map.Height)) * map.Width + (int)(u * map.Width)] > 0) s = 1f;
                        s = Mathf.Min(1f, s * 8f);
                    }
                    sum += s;
                    if (s > most) { most = s; best = c; }
                }
                if (best >= 0 && sum >= 0.5f) return Painted[best];
                var world = new Vector2((u - 0.5f) * Size.x, (0.5f - v) * Size.y) + Centre - _middle;
                world.y *= _aspect;
                bool weather = Vector2.Dot(world, _weather) > 0f;
                return rise >= (weather ? _grass : _marram) ? LocalMapGround.Grass : weather ? LocalMapGround.Shingle : LocalMapGround.Sand;
            }
        }

        static Ground _ground;

        static void ReadGround(LocalMapPlan plan)
        {
            Ground ground = _ground ?? (_ground = new Ground());
            Vector2 centre = ground.Centre, size = ground.Size;
            float low = ground.Low, high = ground.High;
            TerrainPlanPng.Image height = ground.Height;
            float top = height.BitDepth == 16 ? 65535f : 255f;
            plan.Rise = new float[plan.Width * plan.Height];
            plan.Ground = new LocalMapGround[plan.Width * plan.Height];
            for (int y = 0; y < plan.Height; y++)
                for (int x = 0; x < plan.Width; x++)
                {
                    // Past the region's own edge the ground goes on as it is at the edge.
                    float u = (plan.Origin.X + (x + 0.5f) * plan.MetresPerPixel - centre.x) / size.x + 0.5f;
                    float v = 0.5f - (plan.Origin.Y + (y + 0.5f) * plan.MetresPerPixel - centre.y) / size.y;   // a file's first row is north
                    int i = y * plan.Width + x;
                    u = Mathf.Clamp(u, 0f, 0.99999f);
                    v = Mathf.Clamp(v, 0f, 0.99999f);
                    plan.Rise[i] = Mathf.Lerp(low, high, Smooth(height, u, v) / top);
                    plan.Ground[i] = ground.At(u, v, plan.Rise[i]);
                }
        }

        static TerrainPlanPng.Image Png(SerializedObject so, string field)
        {
            Object texture = so.FindProperty(field)?.objectReferenceValue;
            return texture == null ? null : TerrainPlanPng.ReadFile(AssetDatabase.GetAssetPath(texture));
        }

        static float Smooth(TerrainPlanPng.Image map, float u, float v)
        {
            float x = Mathf.Clamp(u * map.Width - 0.5f, 0f, map.Width - 1.001f), y = Mathf.Clamp(v * map.Height - 0.5f, 0f, map.Height - 1.001f);
            int x0 = (int)x, y0 = (int)y;
            float At(int cx, int cy) => map.Samples[(cy * map.Width + cx) * map.Channels];
            return Mathf.Lerp(Mathf.Lerp(At(x0, y0), At(x0 + 1, y0), x - x0), Mathf.Lerp(At(x0, y0 + 1), At(x0 + 1, y0 + 1), x - x0), y - y0);
        }

        static void ReadTrees(LocalMapPlan plan)
        {
            string[] pointed = { "Spruce", "Fir", "Pine", "Cedar", "Larch", "Tamarack" };
            foreach (TreeTrunkAnchor tree in Standing<TreeTrunkAnchor>().OrderBy(t => t.transform.position.y).ThenBy(t => t.transform.position.x))
            {
                var drawn = tree.GetComponent<SpriteRenderer>();
                string kind = drawn != null && drawn.sprite != null ? drawn.sprite.name.Split('_')[0] : tree.name;
                plan.Trees.Add(new LocalMapTree { At = P(tree.transform.position), Pointed = pointed.Any(kind.Contains) });
            }
        }

        // ---- roads and paths ----

        static void ReadWays(LocalMapPlan plan, string regionId)
        {
            foreach (WalkedPathMap map in Assets<WalkedPathMap>())
                if (map.RegionId == regionId)
                    foreach (WalkedPathMap.Line line in map.Paths) AddWay(plan, line.Width, line.Points, false);

            foreach (VillagePlanDef village in Assets<VillagePlanDef>())
            {
                if (village.Id != regionId.Replace("region.", "village_plan.")) continue;
                foreach (RouteDef route in Assets<RouteDef>())
                    if (village.RouteIds.Contains(route.Id)) AddWay(plan, route.WidthMetres, route.Points, false);
            }

            foreach (CumberlandGroundZones zones in Standing<CumberlandGroundZones>())
                foreach (CumberlandGroundZones.Way way in zones.Ways)
                    AddWay(plan, way.Radius * 2f, way.Line, way.Id.StartsWith("road.", StringComparison.Ordinal));
            // Tracks that the ground is painted from, where the plan of the ground gives them and no scene object does.
            var seabed = AssetDatabase.GetAssetPath(new SerializedObject(Object.FindAnyObjectByType<TerrainSplatSurface>()).FindProperty("_splatA").objectReferenceValue);
            string drawing = System.IO.Path.GetDirectoryName(seabed) + "/plan.json";
            if (plan.Ways.Count == 0 && System.IO.File.Exists(drawing))
            {
                KeySceneImport.Json data = KeySceneImport.Json.Parse(System.IO.File.ReadAllText(drawing), drawing);
                foreach (string kind in new[] { "roads", "lanes", "drives" })
                    foreach (KeySceneImport.Json way in data.Get(kind)?.Items ?? new List<KeySceneImport.Json>())
                        AddWay(plan, way.Get("width").Float(drawing),
                               way.Get("pts").Items.Select(p => new Vector2(p.Items[0].Float(drawing), p.Items[1].Float(drawing))).ToArray(), false);
            }
            foreach (PavedRoads roads in Standing<PavedRoads>())
            {
                var file = new SerializedObject(roads).FindProperty("_network").objectReferenceValue as TextAsset;
                if (file == null) continue;
                JObject net = JObject.Parse(file.text);
                foreach (JToken list in new[] { net["routes"], net["flares"], net["forecourt"]?["routes"] })
                {
                    if (list == null) continue;
                    foreach (JToken route in list)
                    {
                        string surface = (string)route["surf"], kind = (string)route["cls"];
                        bool paved = surface != null ? surface == "asphalt" : kind == "route" || kind == "town" || kind == "paved" || kind == "street";
                        AddWay(plan, (float)route["w"], route["pts"].Select(p => new Vector2((float)p[0], (float)p[1])).ToArray(), paved);
                    }
                }
            }
        }

        static void AddWay(LocalMapPlan plan, float width, Vector2[] points, bool paved)
        {
            if (points == null || points.Length < 2) return;
            plan.Ways.Add(new LocalMapWay
            {
                Kind = paved ? LocalMapWayKind.Road : width >= 2.2f ? LocalMapWayKind.Lane : LocalMapWayKind.Footpath,
                Width = width,
                Points = points.Select(p => P(p)).ToArray(),
            });
        }

        // ---- buildings and wharves ----

        static void ReadBuildings(LocalMapPlan plan)
        {
            var kit = VillageBuildingCatalog.Scan().Where(p => p.IsValid).ToDictionary(p => p.Key);
            foreach (BuildingInterior room in Standing<BuildingInterior>())
            {
                var walls = new SerializedObject(room).FindProperty("_groundWalls").objectReferenceValue as Transform;
                if (walls == null) walls = room.transform.Find("Walls");
                Vector2[] ground = (walls != null ? Blocked(walls) : null) ?? Blocked(room.transform);
                var drawn = room.GetComponent<SpriteRenderer>();
                if (ground == null && drawn != null && drawn.sprite != null) ground = FromKit(kit, drawn.sprite.name, drawn.transform.position);
                if (ground != null) plan.Buildings.Add(new LocalMapShape { Name = PathOf(room.transform), Corners = ground.Select(P).ToArray() });
            }
            foreach (SpriteRenderer drawn in Standing<SpriteRenderer>())
            {
                Sprite sprite = drawn.sprite;
                if (sprite == null || drawn.GetComponent<TreeTrunkAnchor>() != null || drawn.GetComponentInParent<Rigidbody2D>() != null) continue;
                if (drawn.GetComponentInParent<BuildingInterior>() != null || IsProp(drawn.transform)) continue;      // furniture, floors and things standing about
                Vector2[] ground = Blocked(drawn.transform) ?? FromKit(kit, sprite.name, drawn.transform.position);
                if (ground == null) continue;
                float area = Area(ground), stands = drawn.bounds.max.y - ground.Max(p => p.y);
                if (area < LeastFootprint || stands < (area < BigFootprint ? LeastStanding : BigStanding)) continue;
                plan.Buildings.Add(new LocalMapShape { Name = PathOf(drawn.transform), Corners = ground.Select(P).ToArray() });
            }
            plan.Buildings.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
        }

        /// <summary>A thing standing about (a camper, a boat on trestles, a stack of pots), which its own name says.</summary>
        static bool IsProp(Transform t)
        {
            string[] kinds = { "prop.", "boat.", "vehicle.", "plant.", "wreck.", "aid.", "navmark." };
            for (; t != null; t = t.parent)
                if (kinds.Any(k => t.name.StartsWith(k, StringComparison.Ordinal))) return true;
            return false;
        }

        /// <summary>The outer edge of what this object's own solid shapes block; null when it blocks nothing.</summary>
        static Vector2[] Blocked(Transform t)
        {
            var points = new List<Vector2>();
            float solid = 0f;
            foreach (PolygonCollider2D shape in t.GetComponents<PolygonCollider2D>())
            {
                if (shape.isTrigger) continue;
                for (int k = 0; k < shape.pathCount; k++)
                {
                    Vector2[] path = shape.GetPath(k).Select(p => (Vector2)t.TransformPoint(p + shape.offset)).ToArray();
                    points.AddRange(path);
                    solid += Area(path);
                }
            }
            if (points.Count < 3) return null;
            Vector2[] hull = Hull(points);
            // Thin pieces far apart are walls round a room only for a building; on their own they are a fence.
            bool walls = t.name.StartsWith("Walls", StringComparison.Ordinal);
            return hull.Length < 3 || (!walls && solid < 0.5f * Area(hull)) ? null : hull;
        }

        /// <summary>A building of the village kit that has no solid shape of its own: its measured ground.</summary>
        static Vector2[] FromKit(Dictionary<string, VillageBuildingCatalog.Placement> kit, string sprite, Vector2 at)
        {
            int cut = sprite.LastIndexOf("_d", StringComparison.Ordinal);
            if (cut < 0 || !sprite.StartsWith(VillageBuildingKit.StemPrefix, StringComparison.Ordinal) || !int.TryParse(sprite.Substring(cut + 2), out int facing)) return null;
            if (!kit.TryGetValue(sprite.Substring(VillageBuildingKit.StemPrefix.Length, cut - VillageBuildingKit.StemPrefix.Length), out var build)) return null;
            return new InteriorFootprint(at, build.Entry.footprintWidthMetres, build.Entry.footprintLengthMetres,
                                         facing, VillageBuildingKit.Facings, SpriteLightMath.GroundDepthScale).Corners();
        }

        static void ReadDecks(LocalMapPlan plan)
        {
            foreach (StandablePlatform deck in Standing<StandablePlatform>()) AddDeck(plan, deck, Corners(deck.Footprint));
            foreach (FloatingPlatform deck in Standing<FloatingPlatform>()) AddDeck(plan, deck, Corners(deck.Footprint));
            foreach (NmcWharfWalkSurface deck in Standing<NmcWharfWalkSurface>())
            {
                SerializedProperty edge = new SerializedObject(deck).FindProperty("_polygon");
                AddDeck(plan, deck, Enumerable.Range(0, edge.arraySize).Select(n => edge.GetArrayElementAtIndex(n).vector2Value).ToArray());
            }
            foreach (FootbridgeDeck deck in Standing<FootbridgeDeck>())
            {
                Vector2 along = deck.Axis * deck.SpanMetres * 0.5f, across = new Vector2(-deck.Axis.y, deck.Axis.x) * deck.WidthMetres * 0.5f;
                AddDeck(plan, deck, new[] { deck.At - along - across, deck.At + along - across, deck.At + along + across, deck.At - along + across });
            }
            plan.Decks.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
        }

        static void AddDeck(LocalMapPlan plan, Component deck, Vector2[] corners)
        {
            if (corners.Length >= 3) plan.Decks.Add(new LocalMapShape { Name = PathOf(deck.transform), Corners = corners.Select(P).ToArray() });
        }

        static Vector2[] Corners(Rect r) => new[] { r.min, new Vector2(r.xMax, r.yMin), r.max, new Vector2(r.xMin, r.yMax) };

        // ---- the signs ----

        static void ReadSigns(LocalMapPlan plan, string regionId)
        {
            // A store's sign says that one can buy there today, so it stands only where a counter does. What a counter is
            // called and drawn as comes from its seller's own trade.
            Dictionary<string, SellerDef> sellers = Assets<SellerDef>().Where(s => !string.IsNullOrEmpty(s.Id)).ToDictionary(s => s.Id);
            var buyers = new List<Vector2>();
            var pumps = new Dictionary<Object, List<Vector2>>();
            var counters = new Dictionary<string, (LocalPlaceKind Kind, Vector2 At)>();
            // A bedroom's furniture is put away while nobody is upstairs, so the things that are off count too.
            foreach (MonoBehaviour part in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                                                 .Where(p => p != null && (p.gameObject.activeInHierarchy || p is InteriorBed))
                                                 .OrderBy(p => PathOf(p.transform), StringComparer.Ordinal).ThenBy(p => p.GetType().Name, StringComparer.Ordinal)
                                                 .ThenBy(p => p.transform.position.y).ThenBy(p => p.transform.position.x))
            {
                Vector2 at = part.transform.position;
                switch (part)
                {
                    case FishBuyer _:
                        buyers.Add(at);
                        continue;
                    case LightStationLamp lamp when lamp.Def != null:
                        AddSign(plan, LocalPlaceKind.Light, lamp.Def.DisplayName, at);
                        continue;
                    case InteriorBed bed when bed.IsPlayerBed:
                        LocalMapSign sleeps = AddSign(plan, LocalPlaceKind.Bed, new SerializedObject(bed).FindProperty("_placeName").stringValue, at);
                        if (sleeps != null) sleeps.Live = bed.Id;
                        continue;
                    case FuelPump _:
                        Object station = new SerializedObject(part).FindProperty("_station").objectReferenceValue;
                        if (station == null) continue;
                        if (!pumps.TryGetValue(station, out List<Vector2> of)) pumps[station] = of = new List<Vector2>();
                        of.Add(at);
                        continue;
                }
                SerializedObject counter = new SerializedObject(part);
                string id = (counter.FindProperty("_sellerId") ?? counter.FindProperty("_buyOnlySellerId"))?.stringValue;
                if (string.IsNullOrEmpty(id) || !sellers.ContainsKey(id)) continue;
                if (!counters.ContainsKey(id)) counters[id] = (OfTrade(sellers[id].TradeId), at);
            }
            foreach (var counter in counters.OrderBy(c => c.Key, StringComparer.Ordinal)) AddSign(plan, counter.Value.Kind, sellers[counter.Key].DisplayName, counter.Value.At);
            foreach (var station in pumps)
                AddSign(plan, LocalPlaceKind.Fuel, new SerializedObject(station.Key).FindProperty("DisplayName")?.stringValue,
                        new Vector2(station.Value.Average(p => p.x), station.Value.Average(p => p.y)));
            foreach (TavernDef tavern in Assets<TavernDef>())
                if (tavern.RegionId == regionId) AddSign(plan, LocalPlaceKind.Tavern, tavern.DisplayName, FindByName(tavern.BuildingName).position);
            foreach (LocalPlaceDef place in Assets<LocalPlaceDef>())
            {
                if (place.RegionId != regionId) continue;
                if (place.Kind == LocalPlaceKind.Store) throw new InvalidOperationException($"[local map] '{place.Id}' is drawn as a store, but only a seller's own counter may be.");
                if (string.IsNullOrWhiteSpace(place.Name)) plan.Signs.Add(new LocalMapSign { Kind = (int)place.Kind, Name = "", At = P(OnIts(plan.Buildings, WhereIs(FindByPath(place)))) });
                else AddSign(plan, place.Kind, place.Name, WhereIs(FindByPath(place)));
            }
            foreach (Vector2 at in buyers)
            {
                Vector2 stands = OnIts(plan.Buildings, at);
                LocalMapSign shop = plan.Signs.Find(s => s.Kind == (int)LocalPlaceKind.Store && Vector2.Distance(new Vector2(s.At.X, s.At.Y), stands) < 1f);
                if (shop != null) shop.Also = (int)LocalPlaceKind.Buyer;
                else if (!plan.Signs.Exists(s => s.Kind == (int)LocalPlaceKind.Buyer && Vector2.Distance(new Vector2(s.At.X, s.At.Y), stands) < 1f)) AddSign(plan, LocalPlaceKind.Buyer, LocalMapStrings.FishBuyer, at);
            }
            plan.Signs.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
        }

        static LocalPlaceKind OfTrade(string trade) => trade switch
        {
            "trade.boatyard" => LocalPlaceKind.BoatYard,
            "trade.licensing" => LocalPlaceKind.Office,
            "trade.fish_buyer" => LocalPlaceKind.Buyer,
            _ => LocalPlaceKind.Store,
        };

        static LocalMapSign AddSign(LocalMapPlan plan, LocalPlaceKind kind, string name, Vector2 at)
        {
            if (string.IsNullOrWhiteSpace(name) || plan.Signs.Exists(s => s.Kind == (int)kind && string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase))) return null;
            var sign = new LocalMapSign { Kind = (int)kind, Name = char.ToUpperInvariant(name[0]) + name.Substring(1), At = P(kind == LocalPlaceKind.Wharf ? ClearOf(plan, OnIts(plan.Decks, at)) : OnIts(plan.Buildings, at)) };
            plan.Signs.Add(sign);
            return sign;
        }

        /// <summary>A counter or a bed inside a building, or just before its door, is that building on the map; a wharf's own
        /// piece is the wharf. A thing that merely stands on a wharf stays where it stands.</summary>
        static Vector2 OnIts(List<LocalMapShape> shapes, Vector2 at)
        {
            const float DoorStep = 2.5f;
            LocalMapShape best = null;
            float near = DoorStep;
            foreach (LocalMapShape shape in shapes)
            {
                float off = Off(shape.Corners, at);
                if (off < near) { near = off; best = shape; }
                if (off <= 0f) break;
            }
            if (best == null) return at;
            best.Named = true;
            return new Vector2(best.Corners.Average(c => c.X), best.Corners.Average(c => c.Y));
        }

        /// <summary>Where a building stands on the middle of a wharf, the wharf's sign goes to the nearest bare planks,
        /// so that it does not point at the building.</summary>
        static Vector2 ClearOf(LocalMapPlan plan, Vector2 at)
        {
            const float Bare = 6f;
            LocalMapShape deck = plan.Decks.Find(d => Off(d.Corners, at) <= 0f);
            if (deck == null || !plan.Buildings.Exists(b => Off(b.Corners, at) < Bare)) return at;
            Vector2 best = at;
            float near = float.MaxValue;
            for (float y = deck.Corners.Min(c => c.Y); y <= deck.Corners.Max(c => c.Y); y++)
                for (float x = deck.Corners.Min(c => c.X); x <= deck.Corners.Max(c => c.X); x++)
                {
                    var p = new Vector2(x, y);
                    float far = Vector2.Distance(p, at);
                    if (far < near && Off(deck.Corners, p) <= 0f && !plan.Buildings.Exists(b => Off(b.Corners, p) < Bare)) { near = far; best = p; }
                }
            return best;
        }
        /// <summary>Metres from a point to a shape, zero inside it.</summary>
        static float Off(LocalMapPoint[] c, Vector2 p)
        {
            bool inside = false;
            float least = float.MaxValue;
            for (int a = 0, b = c.Length - 1; a < c.Length; b = a++)
            {
                Vector2 from = new Vector2(c[b].X, c[b].Y), to = new Vector2(c[a].X, c[a].Y), run = to - from;
                if (to.y > p.y != from.y > p.y && p.x < (from.x - to.x) * (p.y - to.y) / (from.y - to.y) + to.x) inside = !inside;
                float t = run.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(p - from, run) / run.sqrMagnitude) : 0f;
                least = Mathf.Min(least, Vector2.Distance(p, from + run * t));
            }
            return inside ? 0f : least;
        }

        static Vector2 WhereIs(Transform t)
        {
            var wharf = t.GetComponent<NmcWharfWalkSurface>();
            if (wharf != null)
            {
                SerializedProperty edge = new SerializedObject(wharf).FindProperty("_polygon");
                Vector2 sum = Vector2.zero;
                for (int n = 0; n < edge.arraySize; n++) sum += edge.GetArrayElementAtIndex(n).vector2Value;
                return sum / Mathf.Max(1, edge.arraySize);
            }
            var deck = t.GetComponentInChildren<StandablePlatform>();
            return deck != null && t.GetComponent<SpriteRenderer>() == null ? deck.Footprint.center : (Vector2)t.position;
        }

        static Transform FindByPath(LocalPlaceDef place)
        {
            string path = place.SceneObject ?? "";
            int cut = path.IndexOf('/');
            string root = cut < 0 ? path : path.Substring(0, cut);
            foreach (GameObject go in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (go.name != root) continue;
                Transform found = cut < 0 ? go.transform : go.transform.Find(path.Substring(cut + 1));
                if (found != null) return found;
            }
            throw new InvalidOperationException($"[local map] '{place.Id}' says it is '{path}', and the scene has no such object.");
        }

        static Transform FindByName(string name)
        {
            BuildingInterior found = Standing<BuildingInterior>().FirstOrDefault(b => b.name == name);
            return found != null ? found.transform : throw new InvalidOperationException($"[local map] the scene has no building called '{name}'.");
        }

        // ---- small things ----

        static void ReadLetters(LocalMapPlan plan)
        {
            var face = Resources.Load<Font>(HarbourTypeKey);
            string sheet = AssetDatabase.GetAssetPath(face).Replace(".fontsettings", ".png");
            TerrainPlanPng.Image image = TerrainPlanPng.ReadFile(sheet);
            foreach (CharacterInfo info in face.characterInfo)
            {
                int left = Mathf.RoundToInt(info.uvBottomLeft.x * image.Width), top = image.Height - Mathf.RoundToInt(info.uvTopLeft.y * image.Height);
                var bits = new bool[32];
                for (int r = 0; r < 8; r++)
                    for (int c = 0; c < 4; c++)
                        bits[r * 4 + c] = image.Samples[((top + r) * image.Width + left + c) * image.Channels + image.Channels - 1] > 127;
                plan.Letters[(char)info.index] = bits;
            }
        }

        const string HarbourTypeKey = "Type/HarbourType";

        static T[] Standing<T>() where T : Component =>
            Object.FindObjectsByType<T>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

        static IEnumerable<T> Assets<T>() where T : ScriptableObject =>
            AssetDatabase.FindAssets("t:" + typeof(T).Name).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p, StringComparer.Ordinal)
                         .Select(AssetDatabase.LoadAssetAtPath<T>).Where(a => a != null);

        static string PathOf(Transform t) => t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name;
        static LocalMapPoint P(Vector2 v) => new LocalMapPoint(v.x, v.y);

        static float Area(IReadOnlyList<Vector2> c)
        {
            float twice = 0f;
            for (int a = 0, b = c.Count - 1; a < c.Count; b = a++) twice += c[b].x * c[a].y - c[a].x * c[b].y;
            return Mathf.Abs(twice) * 0.5f;
        }

        static Vector2[] Hull(List<Vector2> points)
        {
            Vector2[] p = points.OrderBy(v => v.x).ThenBy(v => v.y).ToArray();
            var hull = new List<Vector2>();
            for (int pass = 0; pass < 2; pass++)
            {
                int start = hull.Count;
                foreach (Vector2 v in pass == 0 ? p : p.Reverse())
                {
                    while (hull.Count >= start + 2 && Turn(hull[hull.Count - 2], hull[hull.Count - 1], v) <= 0f) hull.RemoveAt(hull.Count - 1);
                    hull.Add(v);
                }
                hull.RemoveAt(hull.Count - 1);
            }
            return hull.ToArray();
        }

        static float Turn(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
    }
}
