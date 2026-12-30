using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Json = HiddenHarbours.App.Editor.KeySceneImport.Json;
using Object = UnityEngine.Object;

namespace HiddenHarbours.App.Editor
{
    /// <summary>Rebuild only the owned exterior layer. The nine bake inputs stay byte-pinned.
    /// The layer selects today's rows and resolves the four unrecorded farm lots from the village manifest.</summary>
    public sealed partial class CumberlandExteriors
    {
        public const string Root = "CumberlandExteriors";
        const string Art = "Assets/_Project/Art/Sprites/";
        const string Kit = Art + "Cumberland/";
        const string Layer = CumberlandBuilder.GroundFolder + "/exteriors.json";
        readonly Json _settings = Read(Layer);
        readonly Json _plan = Read(CumberlandCourse.SourcePath);
        readonly Dictionary<string, Json> _rows = new();
        readonly Dictionary<string, Json> _sprites = new();
        readonly Dictionary<string, Json> _parts = new();
        readonly Dictionary<string, string> _folders = new();
        readonly Dictionary<string, Sprite[]> _sheets = new();
        readonly HashSet<string> _embedded = new();

        [MenuItem("Hidden Harbours/Regions/Cumberland/Apply Exterior Layer")]
        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(CumberlandBuilder.LoadPlan().ScenePath);
            var old = scene.GetRootGameObjects().SingleOrDefault(g => g.name == Root);
            var layer = new CumberlandExteriors();
            var root = new GameObject(Root);
            try { layer.Build(root.transform); }
            catch { Object.DestroyImmediate(root); throw; }
            if (old != null) Object.DestroyImmediate(old);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
            Debug.Log("[Cumberland] Exterior layer saved: " + root.GetComponentsInChildren<SpriteRenderer>(true).Length + " pictures");
        }

        static Json Read(string path) => Json.Parse(File.ReadAllText(path), path);
        static float Number(Json v) => v.Float("Cumberland exterior");
        static Vector2 Point(Json v) => new(Number(v.Items[0]), Number(v.Items[1]));
        static string Text(Json v, string key) => v.Get(key)?.Text;
        static GameObject Child(Transform parent, string id, Vector2 at)
        {
            var go = new GameObject(id);
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            return go;
        }

        Sprite Load(string path, string name = null)
        {
            if (!_sheets.TryGetValue(path, out var sheet))
                _sheets.Add(path, sheet = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray());
            return sheet.SingleOrDefault(s => name == null || s.name == name)
                ?? throw new InvalidDataException(path + " missing " + name);
        }

        void Index(string folder)
        {
            var manifest = Read(Kit + folder + "/cmb" + folder + ".today.json");
            if (manifest.Has("rows"))
                foreach (var row in manifest.Get("rows").Items) _rows.Add(Text(row, "id"), row);
            if (manifest.Has("sprites"))
                foreach (var sprite in manifest.Get("sprites").Items)
                {
                    string name = Text(sprite, "name");
                    _sprites.Add(name, sprite);
                    _folders.Add(name, folder);
                }
            if (manifest.Has("parts"))
                foreach (var part in manifest.Get("parts").Items)
                {
                    string name = Text(part, "key");
                    _parts.Add(name, part);
                    _folders.Add(name, folder);
                }
            foreach (string collection in new[] { "onLodge", "onCanteen", "onClubhouse", "boardsOnBuildings" })
                if (manifest.Has(collection))
                    foreach (var row in manifest.Get(collection).Items) _embedded.Add(Text(row, "id"));
        }

        void Build(Transform root)
        {
            foreach (var kit in _settings.Get("kits").Items) Index(kit.Text);
            Roads(root);
            foreach (var scene in _settings.Get("scenes").Items)
            {
                string key = scene.Text;
                var data = AssetDatabase.LoadAssetAtPath<KeySceneDef>(
                    "Assets/_Project/Data/KeyScenes/KeyScene_cmb_" + key + ".asset");
                var group = Child(root, data.Id, Vector2.zero).transform;
                if (key == "fork")
                    foreach (var lot in _rows.Values.Where(r => Text(r, "from") == "lot"))
                        Place(group, new KeyScenePiece { Id = Text(lot, "id"), At = Point(lot.Get("at")),
                            Z = Number(lot.Get("z")), Dir = lot.Get("dir").Int("lot") });
                foreach (var light in data.Lights) _lights[light.PieceId] = light;
                foreach (var row in data.Pieces) Place(group, row);
            }
            ConnectDocks();
        }

        void Place(Transform group, KeyScenePiece row)
        {
            if (_embedded.Contains(row.Id) || row.Piece == "parkedCar"
                || _settings.Get("omit").Items.Any(id => id.Text == row.Id)) return;
            _rows.TryGetValue(row.Id, out var bake);
            if (bake == null && row.Id.StartsWith("road.", StringComparison.Ordinal)) return;
            string name = bake == null ? row.Options.FirstOrDefault(o => o.Key == "cmb.sprite")?.Value.Trim('"') : Text(bake, "sprite");
            if (name != null && _settings.Get("coast").Items.Any(p => name.StartsWith(p.Text, StringComparison.Ordinal))) return;
            var position = _settings.Get("adjust").Get(row.Id);
            var go = Child(group, row.Id, position == null ? row.At : Point(position));
            if (bake != null && (bake.Has("parts") || bake.Has("part"))) { Water(go, row, bake); return; }
            if (name == null) { Reuse(go, row); return; }
            if (bake != null && bake.Has("runs"))
            {
                foreach (var run in bake.Get("runs").Items)
                    Piece(Child(go.transform, Text(run, "sprite"), Point(run.Get("at"))), row, Text(run, "sprite"));
                return;
            }
            if (name.StartsWith("CmbCourse_BunkerLip_", StringComparison.Ordinal))
            {
                foreach (var frame in Read(Kit + "Course/cmbCourse.today.json").Get("bunkerLips").Items
                    .Single(l => Text(l, "file") == name + ".png").Get("frames").Items)
                {
                    string part = Text(frame, "sprite");
                    Draw(Child(go.transform, part, row.At), Load(Kit + "Course/" + name + ".png", part), SortingBands.WharfDeckMin);
                }
                return;
            }
            Piece(go, row, name);
        }

        static SpriteRenderer Draw(GameObject go, Sprite sprite, int order)
        {
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        // ADR 0042. Only offsets inside a baked picture use the depth scale.
        static Vector2 Offset(Json p, int dir)
        {
            Vector2 v = Quaternion.Euler(0, 0, (dir - 4) * 45f) * Point(p);
            return new Vector2(v.x, v.y * IsoGround.GroundDepthScale);
        }

        void Piece(GameObject go, KeyScenePiece row, string name)
        {
            Json spec = _sprites[name];
            string folder = _folders[name];
            string path = Kit + folder + "/";
            Json side = Read("docs/art/rigs/cmb-" + folder.ToLowerInvariant() + "-kit/" + Text(spec, "sidecar"));
            int dir = side.Get("sprite").Get("dir").Int(name);
            // The collider stays in chart coordinates when its picture follows the tide.
            var picture = row.StandsOn == "water" ? Child(go.transform, name, row.At) : go;
            var sr = Draw(picture, Load(path + Text(spec, "file")), SortingBands.WharfDeckMin);
            var walls = side.Get("colliders").Items.Select(c => c.Get("pts").Items.Select(p => Offset(p, dir)).ToArray()).ToArray();
            if (walls.Length > 0)
            {
                var collider = go.AddComponent<PolygonCollider2D>();
                collider.pathCount = walls.Length;
                for (int i = 0; i < walls.Length; ++i) collider.SetPath(i, walls[i]);
            }
            bool deck = Text(side, "walk") == "deck";
            if (Text(side, "layer") == "raised" && !deck)
                picture.AddComponent<YSortSprite>().SortPivotYOffset = row.HasSortY
                    ? (row.SortY - row.At.y) * IsoGround.GroundDepthScale
                    : walls.Length == 0 ? 0 : walls.SelectMany(p => p).Min(p => p.y);
            if (name.StartsWith("CmbResort_Walk_", StringComparison.Ordinal))
            {
                var joints = _rows[row.Id].Get("joints");
                // The plan locates centres in unsquashed metres. Restore each plank's run to meet its neighbours.
                sr.transform.localScale = new Vector3(1, 1 / IsoGround.GroundDepthScale, 1);
                Vector2 a = Point(joints.Get("a")), b = Point(joints.Get("b"));
                float width = Number(side.Get("size").Get("w"));
                float floor = Number(side.Get("size").Get("floor"));
                var strip = Child(go.transform, "Walk", row.At).AddComponent<FootbridgeDeck>();
                strip.Configure(row.Id, row.At, Vector2.SignedAngle(Vector2.right, b - a),
                    Vector2.Distance(a, b), width, 0, row.Z + floor, 0, 0);
            }
            else if (deck) Deck(go, row, side, dir);
            Fit(picture, sr, row, side, dir, path, spec);
        }

        void Reuse(GameObject go, KeyScenePiece row)
        {
            string file = Text(_settings.Get("reuse"), row.Id) ?? throw new InvalidDataException("No picture for " + row.Id);
            string key = Path.GetFileName(file);
            if (_sprites.ContainsKey(key)) { Piece(go, row, key); return; }
            string suffix = file.StartsWith("GasStation/", StringComparison.Ordinal) ? "_d" : "_";
            var picture = row.StandsOn == "water" ? Child(go.transform, key, row.At) : go;
            Draw(picture, Load(Art + file + ".png", key + suffix + row.Dir), 0);
            picture.AddComponent<YSortSprite>();
            if (row.StandsOn == "water") _riders.Add(picture);
            var size = _settings.Get("reuseSize").Get(key);
            if (size != null && row.Walk == "solid")
            {
                Vector2 metres = Point(size);
                metres.y *= IsoGround.GroundDepthScale;
                go.AddComponent<BoxCollider2D>().size = metres;
            }
        }

        static void Deck(GameObject go, KeyScenePiece row, Json side, int dir)
        {
            foreach (var deck in side.Get("decks").Items)
            {
                var pts = deck.Get("pts").Items.Select(p => Offset(p, dir)).ToArray();
                var lo = pts.Aggregate(Vector2.Min);
                var hi = pts.Aggregate(Vector2.Max);
                var floor = deck.Get("floor");
                float height = floor.Kind == Json.Of.Array ? Number(floor.Items[0]) : Number(floor);
                string id = row.Id + "." + Text(deck, "id");
                Child(go.transform, id, row.At).AddComponent<StandablePlatform>().Configure(
                    id, new Rect(row.At + lo, hi - lo), row.Z + height);
            }
        }

        void Fit(GameObject go, SpriteRenderer sr, KeyScenePiece row, Json side, int dir, string path, Json spec)
        {
            Transform fittings = go.transform;
            if (sr.sprite.name == "CmbShore_Canteen")
            {
                var open = Child(go.transform, "HighSummer", row.At);
                var shut = Child(go.transform, "Shut", row.At);
                var closed = Draw(shut, Load(Kit + "Yard/CmbYard_CanteenShut.png"), sr.sortingOrder);
                closed.gameObject.AddComponent<YSortSprite>().SortPivotYOffset = go.GetComponent<YSortSprite>().SortPivotYOffset;
                var summer = Draw(open, sr.sprite, sr.sortingOrder);
                summer.gameObject.AddComponent<YSortSprite>().SortPivotYOffset = go.GetComponent<YSortSprite>().SortPivotYOffset;
                Object.DestroyImmediate(go.GetComponent<YSortSprite>());
                Object.DestroyImmediate(sr);
                shut.SetActive(false);
                go.AddComponent<SeasonalCanteen>().Configure(open, shut);
                fittings = open.transform;
            }
            if (spec.Get("glow")?.Kind == Json.Of.String)
            {
                var glass = Load(path + Text(spec, "glow"));
                Glass(fittings, glass);
                if (row.Id == "structure.cmb_resort_lodge")
                    go.AddComponent<CumberlandInnPictures>().Configure(sr.sprite.texture, glass.texture);
            }
            foreach (var light in side.Get("light").Get("lights").Items)
            {
                var at = light.Get("at");
                Lamp(fittings, Offset(at, dir), Number(at.Items[2]), Text(light, "lampKind"),
                    Number(light.Get("reachM")), Number(light.Get("intensity")));
            }
            if (row.StandsOn == "water") _riders.Add(go);
        }

        static void Glass(Transform parent, Sprite sprite)
        {
            var glass = Child(parent, "Glass", parent.position);
            var sr = Draw(glass, sprite, SceneLight.MaxSortingOrder);
            glass.AddComponent<NightGlass>().Bind(sr);
            sr.enabled = false;
        }

        void Lamp(Transform parent, Vector2 at, float height, string kind, float reach, float intensity)
        {
            var lamp = Child(parent, "Lamp", (Vector2)parent.position + at);
            var source = lamp.AddComponent<SceneLight>();
            source.LampHeightMeters = height;
            source.BloomLiftMetres = height * IsoGround.HeightScale;
            source.CastsShadows = true;
            var preset = lamp.AddComponent<PreconfiguredLight>();
            preset.Preset = LightPresets.Kind.Lightpost;
            preset.LampType = kind == "incandescent" ? LampType.Incandescent :
                kind == "high-pressure sodium" ? LampType.HighPressureSodium : LampType.Led;
            preset.ReachOverrideMetres = reach;
            var fields = new SerializedObject(preset);
            fields.FindProperty("_intensityScale").floatValue = intensity * Number(_settings.Get("lampScale"));
            fields.ApplyModifiedPropertiesWithoutUndo();
        }

        void Roads(Transform root)
        {
            var ground = Child(root, "Ways", Vector2.zero);
            var ways = new List<CumberlandGroundZones.Way>();
            float module = Number(_settings.Get("roadModule"));
            float overlap = Number(_settings.Get("jointOverlap"));
            foreach (string list in new[] { "roads", "lanes", "drives", "paths" })
                foreach (var data in _plan.Get(list).Items)
                {
                    string id = Text(data, "id");
                    var line = data.Get("pts").Items.Select(Point).ToArray();
                    if (_settings.Get("starts").Has(id)) line[0] = Point(_settings.Get("starts").Get(id));
                    if (_settings.Get("ends").Has(id)) line[line.Length - 1] = Point(_settings.Get("ends").Get(id));
                    bool path = list == "paths";
                    float width = Number(data.Get("width") ?? _settings.Get(id == "path.cmb_cart_path" ? "cartWidth" : "footpathWidth"));
                    ways.Add(new CumberlandGroundZones.Way { Id = id, Line = line, Radius = width / 2, Footpath = path });
                    if (id == "path.cmb_beach_walk") continue; // already drawn from the twelve jointed boardwalks
                    string surface = Text(data, "surface") == "asphalt" ? "Asphalt" : list == "lanes" ? "Lane" : "Drive";
                    var tile = Load(Kit + "Houses/CmbHouses_Road_" + surface + "_Straight_d4.png");
                    var road = Child(ground.transform, id, Vector2.zero);
                    for (int i = 1; i < line.Length; ++i)
                    {
                        Vector2 delta = line[i] - line[i - 1];
                        // Extend each run far enough to meet its neighbour at the outside of a bend.
                        float Join(Vector2 other) => width * .5f * Mathf.Min(1,
                            Mathf.Tan(Vector2.Angle(delta, other) * Mathf.Deg2Rad * .5f));
                        float before = i > 1 ? Join(line[i - 1] - line[i - 2]) : 0;
                        float after = i + 1 < line.Length ? Join(line[i + 1] - line[i]) : 0;
                        Vector2 start = line[i - 1] - delta.normalized * before;
                        delta += delta.normalized * (before + after);
                        int count = Mathf.CeilToInt(delta.magnitude / module);
                        for (int j = 0; j < count; ++j)
                        {
                            Vector2 centre = start + delta * ((j + .5f) / count);
                            var piece = Child(road.transform, i + "-" + j, centre);
                            piece.transform.rotation = Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.right, delta));
                            piece.transform.localScale = new Vector3((delta.magnitude / count + overlap) / tile.bounds.size.x,
                                width / tile.bounds.size.y, 1);
                            Draw(piece, tile, SortingBands.Sea - (list == "roads" ? 1 : 2));
                        }
                    }
                }
            ground.AddComponent<CumberlandGroundZones>().Configure(ways.ToArray(),
                CumberlandBuilder.LoadPlan().SurfacePaint, Point(_plan.Get("region").Get("size")));
        }
    }
}
