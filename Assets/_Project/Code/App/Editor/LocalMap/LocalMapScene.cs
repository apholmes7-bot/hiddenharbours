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
        /// <summary>A building blocks at least this much ground, and is drawn standing this far above it.</summary>
        const float LeastFootprint = 7f, LeastStanding = 2.4f;

        public static LocalMapPlan Read(string regionId)
        {
            _ground = null;
            var plan = new LocalMapPlan { Width = SheetWidth, Height = SheetHeight };
            foreach (LocalPlaceKind kind in Enum.GetValues(typeof(LocalPlaceKind)))
                if (kind != LocalPlaceKind.House) plan.KindWords[(int)kind] = LocalMapStrings.Kind(kind);
            ReadLetters(plan);
            ReadBuildings(plan);
            ReadDecks(plan);
            ReadSigns(plan, regionId);
            Frame(plan);
            ReadGround(plan);
            KeepTheShoreWhole(plan);
            ReadWays(plan, regionId);
            ReadTrees(plan);
            return plan;
        }

        // ---- the sheet ----

        static void Frame(LocalMapPlan plan)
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
                var surface = Object.FindAnyObjectByType<TerrainSplatSurface>();
                if (surface == null) throw new InvalidOperationException("[local map] the scene has no painted ground.");
                var so = new SerializedObject(surface);
                Centre = so.FindProperty("_worldCenter").vector2Value;
                Size = so.FindProperty("_worldSize").vector2Value;
                Low = so.FindProperty("_heightMin").floatValue;
                High = so.FindProperty("_heightMax").floatValue;
                Height = Png(so, "_heightTexture");
                Splats = "ABCDEF".Select(c => Png(so, "_splat" + c)).ToArray();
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
            TerrainPlanPng.Image[] splats = ground.Splats;
            plan.Rise = new float[plan.Width * plan.Height];
            plan.Ground = new LocalMapGround[plan.Width * plan.Height];
            for (int y = 0; y < plan.Height; y++)
                for (int x = 0; x < plan.Width; x++)
                {
                    float u = (plan.Origin.X + (x + 0.5f) * plan.MetresPerPixel - centre.x) / size.x + 0.5f;
                    float v = 0.5f - (plan.Origin.Y + (y + 0.5f) * plan.MetresPerPixel - centre.y) / size.y;   // a file's first row is north
                    int i = y * plan.Width + x;
                    if (u < 0f || v < 0f || u >= 1f || v >= 1f) { plan.Rise[i] = low; continue; }
                    plan.Rise[i] = Mathf.Lerp(low, high, Smooth(height, u, v) / top);
                    int best = 0, most = -1;
                    for (int c = 0; c < Painted.Length; c++)
                    {
                        TerrainPlanPng.Image map = splats[c / 4];
                        if (map == null || c % 4 >= map.Channels) continue;
                        int s = map.Samples[((int)(v * map.Height) * map.Width + (int)(u * map.Width)) * map.Channels + c % 4];
                        if (s > most) { most = s; best = c; }
                    }
                    plan.Ground[i] = Painted[best];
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
            foreach (SpriteRenderer drawn in Standing<SpriteRenderer>())
            {
                Sprite sprite = drawn.sprite;
                if (sprite == null || drawn.GetComponent<TreeTrunkAnchor>() != null || drawn.GetComponentInParent<Rigidbody2D>() != null) continue;
                var room = drawn.GetComponent<BuildingInterior>();
                if (room == null && drawn.GetComponentInParent<BuildingInterior>() != null) continue;      // furniture and floors

                Vector2[] ground = null;
                if (room != null)
                {
                    var walls = new SerializedObject(room).FindProperty("_groundWalls").objectReferenceValue as Transform;
                    if (walls == null) walls = room.transform.Find("Walls");
                    if (walls != null) ground = Blocked(walls);
                }
                if (ground == null) ground = Blocked(drawn.transform);
                if (ground == null) ground = FromKit(kit, sprite.name, drawn.transform.position);
                if (ground == null) continue;

                float foot = ground.Min(p => p.y), area = Area(ground);
                if (room == null && (area < LeastFootprint || drawn.bounds.max.y - ground.Max(p => p.y) < LeastStanding)) continue;
                if (foot > drawn.bounds.max.y) continue;
                plan.Buildings.Add(new LocalMapShape { Name = PathOf(drawn.transform), Corners = ground.Select(P).ToArray() });
            }
            plan.Buildings.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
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
            Dictionary<string, SellerDef> sellers = Assets<SellerDef>().Where(s => !string.IsNullOrEmpty(s.Id)).ToDictionary(s => s.Id);
            var buyers = new List<Vector2>();
            // A bedroom's furniture is put away while nobody is upstairs, so the things that are off count too.
            foreach (MonoBehaviour part in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (part == null || !part.gameObject.activeInHierarchy && !(part is InteriorBed)) continue;
                switch (part)
                {
                    case FishBuyer _:
                        buyers.Add(part.transform.position);
                        continue;
                    case LightStationLamp lamp when lamp.Def != null:
                        AddSign(plan, LocalPlaceKind.Light, lamp.Def.DisplayName, lamp.transform.position);
                        continue;
                    case InteriorBed bed when bed.IsPlayerBed:
                        string words = new SerializedObject(bed).FindProperty("_placeName").stringValue;
                        AddSign(plan, LocalPlaceKind.Bed, words, bed.transform.position);
                        continue;
                    case FuelPump _:
                        Object station = new SerializedObject(part).FindProperty("_station").objectReferenceValue;
                        if (station != null) AddSign(plan, LocalPlaceKind.Fuel, new SerializedObject(station).FindProperty("DisplayName")?.stringValue, part.transform.position);
                        continue;
                }
                if (!(part is SupplyShop || part is GearShop || part is BaitShop || part is PotShop || part is InstrumentShop || part is Shipwright)) continue;
                string id = new SerializedObject(part).FindProperty("_sellerId")?.stringValue;
                if (!string.IsNullOrEmpty(id) && sellers.TryGetValue(id, out SellerDef seller))
                    AddSign(plan, part is Shipwright ? LocalPlaceKind.BoatYard : LocalPlaceKind.Store, seller.DisplayName, part.transform.position);
            }
            foreach (TavernDef tavern in Assets<TavernDef>())
                if (tavern.RegionId == regionId) AddSign(plan, LocalPlaceKind.Tavern, tavern.DisplayName, FindByName(tavern.BuildingName).position);
            foreach (LocalPlaceDef place in Assets<LocalPlaceDef>())
            {
                if (place.RegionId != regionId) continue;
                if (string.IsNullOrWhiteSpace(place.Name)) throw new InvalidOperationException($"[local map] '{place.Id}' has no name.");
                AddSign(plan, place.Kind, place.Name, WhereIs(FindByPath(place)));
            }
            foreach (Vector2 at in buyers)
            {
                Vector2 stands = OnItsBuilding(plan, at);
                LocalMapSign shop = plan.Signs.Find(s => s.Kind == (int)LocalPlaceKind.Store && Vector2.Distance(new Vector2(s.At.X, s.At.Y), stands) < 1f);
                if (shop != null) shop.Also = (int)LocalPlaceKind.Buyer;
                else AddSign(plan, LocalPlaceKind.Buyer, LocalMapStrings.FishBuyer, at);
            }
            plan.Signs.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
        }

        static void AddSign(LocalMapPlan plan, LocalPlaceKind kind, string name, Vector2 at)
        {
            if (string.IsNullOrWhiteSpace(name) || plan.Signs.Exists(s => s.Kind == (int)kind && string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase))) return;
            plan.Signs.Add(new LocalMapSign { Kind = (int)kind, Name = char.ToUpperInvariant(name[0]) + name.Substring(1), At = P(OnItsBuilding(plan, at)) });
        }

        /// <summary>A counter or a bed inside a building, or just before its door, is that building on the map.</summary>
        static Vector2 OnItsBuilding(LocalMapPlan plan, Vector2 at)
        {
            const float DoorStep = 2.5f;
            LocalMapShape best = null;
            float near = DoorStep;
            foreach (LocalMapShape shape in plan.Buildings.Concat(plan.Decks))
            {
                float off = Off(shape.Corners, at);
                if (off < near) { near = off; best = shape; }
                if (off <= 0f) break;
            }
            if (best == null) return at;
            best.Named = true;
            return new Vector2(best.Corners.Average(c => c.X), best.Corners.Average(c => c.Y));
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
