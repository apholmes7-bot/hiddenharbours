#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using static HiddenHarbours.App.Editor.StPetersLayerRefresh;
using Json = HiddenHarbours.App.Editor.KeySceneImport.Json;
using W = HiddenHarbours.App.Editor.NineMileCreekWharfLandSide;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>Nine Mile Creek's key scenes, placed from their records.</b> One named step for every creek key scene that
    /// has no step of its own (the wharf has 13, the fuel stop 19): each record that says <see cref="KeySceneDef.Placed"/>
    /// gets one root, <c>NmcKeyScene_&lt;id&gt;</c>, written whole as a text patch on the committed scene, never a rebuild.
    ///
    /// <para><b>Which rows.</b> Rows in today's variant; when the record lists <see cref="KeySceneDef.PlacementIds"/>,
    /// only those (one that does not resolve is refused). With none listed, every row that resolves is placed and the
    /// rest are reported as waiting for their art; applying writes the placed ids back into the record.</para>
    ///
    /// <para><b>How a row finds its picture</b>, first match wins: (1) a bake manifest under
    /// <see cref="ArtFolder"/> that names the row (the key-scene bake's <c>*.bake.json</c>, the town bake's
    /// <c>*.today.json</c>, the creek-and-camp bake's <c>*.sprites.json</c> with walls from its gameplay sidecars, the shore bake's
    /// <c>nmcShore.today.json</c> with walls from each sprite's sidecar); (2) a <see cref="SetPieceDef"/> of the scene with frames, by its rig key. Each placed row
    /// stands at its ground point (<see cref="KeyScenePiece.At"/>) with a sprite, a static y-sort on its sort line, a
    /// walk-blocking polygon when its piece blocks, a day/night swap when the bake drew a lit picture, and the set
    /// piece's source component when it came from a Def.</para>
    ///
    /// <para>Each placed row also carries its fittings (<c>NineMileCreekKeyScenePieces.Fittings.cs</c>, tuned by
    /// <see cref="KeySceneFittingsDef"/>): its lamps, the spill below its lit windows, its deck, and a footprint where its
    /// bake gives none. Not placed here, kept as data: the bridge's drive strips, the Falls' water, stairs as slopes, and
    /// rows whose kits are owned by other steps (rocks, boats, vehicles, other buildings).</para>
    /// </summary>
    public static partial class NineMileCreekKeyScenePieces
    {
        public const string Step = "21-key-scene-pieces";
        public const string PatchFolder = "artifacts/nmc-key-scenes";
        public const string KeySceneFolder = "Assets/_Project/Data/KeyScenes";
        public const string SetPieceFolder = "Assets/_Project/Data/SetPieces";
        public const string ArtFolder = "Assets/_Project/Art/Sprites/NineMileCreek";
        public const string RegionId = "region.nine_mile_creek";
        public const string RootPrefix = "NmcKeyScene_";
        public const string BakeSchema = "hidden-harbours/nmc-key-scene-bake@1";
        public const string TownSchema = "hidden-harbours/nmc-town-today@1";

        /// <summary>The creek's scenes another step places: never placed here, so never placed twice.</summary>
        public static readonly string[] PlacedByTheirOwnSteps = { "keyscene.nmc_wharf", "keyscene.nmc_fuel_stop", NineMileCreekMainStreet.SceneId };

        // =====================================================================================================
        //  What a row resolves to
        // =====================================================================================================

        /// <summary>A row's picture and how it stands: everything the scene text needs, read from the asset database.</summary>
        public sealed class Resolved
        {
            public string Route;
            public Sprite Sprite, Night;
            public float SortY;
            public List<Vector2[]> Walls = new List<Vector2[]>();
            public SetPieceDef Def;
            public string DefPath;
            public List<PieceLight> Lights = new List<PieceLight>();
            public string GlowPath;
            /// <summary>The lit-window overlay as a sprite (same rect and pivot as <see cref="Sprite"/>), drawn over the
            /// night's darkness when the fittings place lit glass; null when the row has no overlay.</summary>
            public Sprite Glow;
            public DeckStrip Deck;
        }

        sealed class ManifestRow
        {
            public string File;
            public string SpritePath;
            public string SpriteName;
            public long SpriteFileId;
            public string NightPath;
            public bool HasSortY;
            public float SortY;
            public List<Vector2[]> Walls = new List<Vector2[]>();
            /// <summary>Whether <see cref="Walls"/> are in the piece's own frame (turned by the row's facing here) rather
            /// than already turned to the world.</summary>
            public bool WallsInPieceFrame;
            /// <summary>The row's lights, in world axes from its ground point.</summary>
            public List<PieceLight> Lights = new List<PieceLight>();
            /// <summary>The bake's lit-window overlay, when it drew one.</summary>
            public string GlowPath;
            public DeckStrip Deck;
            /// <summary>A raised deck the picture carries (the kit's <c>deck</c> anchor: box x0, x1, y0, y1 in the piece's
            /// frame), or null. A row with one sorts from the deck's far edge, so whoever stands on it draws over it.</summary>
            public Vector4? DeckBox;
            /// <summary>The deck's parapet walls in the piece's frame, cut to the land when the row resolves.</summary>
            public List<Vector2[]> Parapets;
        }

        /// <summary>The kit's raised-deck anchor: the walkable strips run inside the box, the parapets outside them block.
        /// Returns the deck box (x0, x1, y0, y1, piece frame) and the two parapet walls, or null when the anchor is not
        /// a whole deck (box, roadway and two sidewalks), as the bake's own surfaces read it.</summary>
        public static (Vector4 box, List<Vector2[]> parapets)? DeckOf(Json anchors, string where)
        {
            Json d = anchors?.Get("deck");
            if (d == null || d.Kind != Json.Of.Object) return null;
            Json box = d.Get("box"), road = d.Get("roadway"), walks = d.Get("sidewalks");
            if (box?.Kind != Json.Of.Array || road?.Kind != Json.Of.Array || walks?.Kind != Json.Of.Array
                || box.Items.Count != 4 || walks.Items.Count != 2 || walks.Items.Any(w => w.Kind != Json.Of.Array || w.Items.Count != 2)) return null;
            var b = new Vector4(box.Items[0].Float(where), box.Items[1].Float(where), box.Items[2].Float(where), box.Items[3].Float(where));
            float innerWest = walks.Items[0].Items[0].Float(where), innerEast = walks.Items[1].Items[1].Float(where);
            if (!(b.x < innerWest && innerWest < innerEast && innerEast < b.y && b.z < b.w))
                throw new Refusal($"{Step}: {where}: the deck's sidewalks do not sit inside its box.");
            Vector2[] Strip(float x0, float x1) => new[] { new Vector2(x0, b.z), new Vector2(x1, b.z), new Vector2(x1, b.w), new Vector2(x0, b.w) };
            // Each wall is a parapet's thickness laid against the box's outside face, not over the parapet itself: the
            // deck box is the road network's standable platform and the road the player and vehicles cross by, and no
            // wall stands on it. A walker's feet stop at the box edge, on the parapet's inner half at most.
            float g = ParapetWallGapMetres;
            return (b, new List<Vector2[]> { Strip(b.x - g - (innerWest - b.x), b.x - g), Strip(b.y + g, b.y + g + (b.y - innerEast)) });
        }

        /// <summary>
        /// The parapet walls of a raised deck, cut so they stand only over land: the walls are not height-aware (no
        /// blocker in the game is; the footbridge rails are the same plain walls), so a wall over the creek would stop a
        /// boat, and the water stays open. Where the creek runs is the road network's measure for the bridge under the
        /// row (<c>measures.water</c>, at spring high water). Returns the walls in the piece's frame.
        /// </summary>
        static List<Vector2[]> ParapetsOverLand(KeyScenePiece row, List<Vector2[]> parapets)
        {
            if (row.Dir % 4 != 0) throw new Refusal($"{Step}: {row.Id}: a raised deck's walls are cut to the land only for a deck that runs north-south (rig dir 0 or 4).");
            NineMileCreekRoadNetwork.Bridge bridge = NineMileCreekRoadNetwork.Load().Bridges.SingleOrDefault(b => b.Footprint.Contains(row.At))
                ?? throw new Refusal($"{Step}: {row.Id} carries a raised deck, and no road network bridge stands under it.");
            float sign = row.Dir % 8 == 0 ? 1f : -1f;
            // the water as the piece's own y (dir 4 runs the other way)
            var water = bridge.WaterY().Select(w => { float a = sign * (w.x - row.At.y), b = sign * (w.y - row.At.y); return new Vector2(Mathf.Min(a, b), Mathf.Max(a, b)); }).ToList();
            return CutToLand(parapets, water);
        }

        /// <summary>Each strip (an upright rectangle, y along its length) less the y ranges given: pure, for tests.</summary>
        public static List<Vector2[]> CutToLand(List<Vector2[]> strips, List<Vector2> water)
        {
            var land = new List<Vector2[]>();
            foreach (Vector2[] s in strips)
            {
                float x0 = s.Min(p => p.x), x1 = s.Max(p => p.x), y0 = s.Min(p => p.y), y1 = s.Max(p => p.y);
                var pieces = new List<Vector2> { new Vector2(y0, y1) };
                foreach (Vector2 w in water)
                    pieces = pieces.SelectMany(q => w.y <= q.x || w.x >= q.y ? new[] { q }
                        : new[] { new Vector2(q.x, w.x), new Vector2(w.y, q.y) }.Where(r => r.y - r.x > 0.05f)).ToList();
                foreach (Vector2 q in pieces)
                    land.Add(new[] { new Vector2(x0, q.x), new Vector2(x1, q.x), new Vector2(x1, q.y), new Vector2(x0, q.y) });
            }
            return land;
        }

        /// <summary>How far outside the deck box a parapet wall starts, metres: off the box's edge, so no wall point lies on
        /// the deck (a rectangle's edge counts as inside it).</summary>
        public const float ParapetWallGapMetres = 0.01f;

        /// <summary>The far (north) edge of a deck box turned to a facing, as a world offset from the ground point.</summary>
        public static float DeckFarEdge(Vector4 box, int dir)
        {
            float far = float.MinValue;
            foreach (Vector2 c in new[] { new Vector2(box.x, box.z), new Vector2(box.y, box.z), new Vector2(box.y, box.w), new Vector2(box.x, box.w) })
                far = Mathf.Max(far, SetPieceDef.ToWorld(c, dir).y);
            return far;
        }

        /// <summary>The town bake's blocks are turned to the row's facing by the bake (a north-south fence runs north-south
        /// in the manifest), except a set-pieces kit row's, which the bake copies unchanged from the kit's own gameplay:
        /// those are in the piece's frame and are turned here, as a set piece Def's are.</summary>
        public const string PieceFrameKitPrefix = "NmcSetPieces";

        /// <summary>Every manifest row under <see cref="ArtFolder"/>, by scene id then row id.</summary>
        static Dictionary<string, Dictionary<string, ManifestRow>> ReadManifests()
        {
            var all = new Dictionary<string, Dictionary<string, ManifestRow>>(StringComparer.Ordinal);
            if (!Directory.Exists(ArtFolder)) return all;
            Sidecars sidecars = null;
            foreach (string file in Directory.GetFiles(ArtFolder, "*.json", SearchOption.AllDirectories)
                         .Select(f => f.Replace('\\', '/')).OrderBy(f => f, StringComparer.Ordinal))
            {
                if (!file.EndsWith(".bake.json", StringComparison.Ordinal) && !file.EndsWith(".today.json", StringComparison.Ordinal)
                    && !file.EndsWith(".sprites.json", StringComparison.Ordinal)) continue;
                Json json = Json.Parse(File.ReadAllText(file), file);
                Json schema = json.Get("schema");
                if (schema == null || schema.Kind != Json.Of.String) continue;
                if (schema.Text == BakeSchema) ReadBake(file, json, all);
                else if (schema.Text == TownSchema) ReadTown(file, json, all);
                else if (schema.Text == SpritesSchema) ReadSprites(file, json, all, sidecars ??= ReadSidecars());
                else if (schema.Text == ShoreSchema) ReadShore(file, json, all);
            }
            return all;
        }

        // ---- the creek-and-camp bake (north creek, campground): sprites by name, placements by row id, walls from
        //      the per-kind gameplay sidecars beside the rig sources -------------------------------------------------

        public const string SpritesSchema = "hidden-harbours/nmc-key-scene-sprites@1";
        public const string PieceSidecarSchema = "hidden-harbours/nmc-key-scene-piece@1";
        public const string KitSidecarSchema = "hidden-harbours/nmc-set-piece@1";
        public const string RigsFolder = "docs/art/rigs";
        public const string KitSidecarFolder = "docs/art/rigs/nmc-set-pieces-kit/gameplay";
        const string GameplayFolderName = "gameplay", GameplaySuffix = ".gameplay.json";
        /// <summary>The facing a creek-and-camp sidecar is written in: its blocks stand as the dir-4 picture shows them.</summary>
        public const int PieceSidecarDir = 4;
        const string WalkSolid = "solid";

        /// <summary>A sprite's walls, in its own frame, and the facing that frame is drawn at.</summary>
        sealed class Sidecar
        {
            public List<Vector2[]> Walls = new List<Vector2[]>();
            public int FrameDir;
            public List<PieceLight> Lights = new List<PieceLight>();
            public DeckStrip Deck;
        }

        /// <summary>The creek-and-camp sidecars' variants by sprite name (the facing they are drawn at), and the set-pieces
        /// kit's sidecars by piece key (its own frame, turned by the row's dir as a set piece Def's are).</summary>
        sealed class Sidecars
        {
            public readonly Dictionary<string, Sidecar> BySprite = new Dictionary<string, Sidecar>(StringComparer.Ordinal);
            public readonly Dictionary<string, Sidecar> ByKitPiece = new Dictionary<string, Sidecar>(StringComparer.Ordinal);
        }

        static Vector2[] Box(Json b, string what)
        {
            float e0 = b.Items[0].Float(what), e1 = b.Items[1].Float(what), n0 = b.Items[2].Float(what), n1 = b.Items[3].Float(what);
            return new[] { new Vector2(e0, n0), new Vector2(e1, n0), new Vector2(e1, n1), new Vector2(e0, n1) };
        }

        static Sidecars ReadSidecars()
        {
            var all = new Sidecars();
            if (!Directory.Exists(RigsFolder)) return all;
            // One level only: each rig folder's own gameplay folder, never a recursive walk (another kit's sidecars are
            // told apart by their schema, and a nested folder is not read).
            IEnumerable<string> files = Directory.GetDirectories(RigsFolder)
                .Select(d => d.Replace('\\', '/') + "/" + GameplayFolderName).Where(Directory.Exists)
                .SelectMany(d => Directory.GetFiles(d, "*" + GameplaySuffix, SearchOption.TopDirectoryOnly))
                .Select(f => f.Replace('\\', '/')).OrderBy(f => f, StringComparer.Ordinal);
            foreach (string file in files)
            {
                string text = File.ReadAllText(file);
                if (text.Contains(PieceSidecarSchema))
                {
                    Json json = Json.Parse(text, file);
                    if (json.Get("schema")?.Text != PieceSidecarSchema) continue;
                    foreach (Json v in json.Get("variants").Items)
                    {
                        string sprite = v.Get("sprite").Str(file + " sprite");
                        var car = new Sidecar { FrameDir = PieceSidecarDir };
                        Json c = v.Get("collider");
                        if (v.Get("walk")?.Text == WalkSolid && c != null && c.Kind != Json.Of.Null)
                        {
                            if (c.Get("box") != null) car.Walls.Add(Box(c.Get("box"), file + " " + sprite));
                            foreach (Json b in c.Get("boxes")?.Items ?? new List<Json>()) car.Walls.Add(Box(b, file + " " + sprite));
                        }
                        car.Lights = ReadLights(v.Get("lights"), file + " " + sprite);
                        if (all.BySprite.ContainsKey(sprite)) throw new Refusal($"{Step}: {sprite} has two gameplay sidecars ({file}).");
                        all.BySprite.Add(sprite, car);
                    }
                }
                else if (file.StartsWith(KitSidecarFolder + "/", StringComparison.Ordinal) && text.Contains(KitSidecarSchema))
                {
                    Json json = Json.Parse(text, file);
                    if (json.Get("schema")?.Text != KitSidecarSchema) continue;
                    var car = new Sidecar { FrameDir = 0 };
                    foreach (Json c in json.Get("colliders")?.Items ?? new List<Json>())
                    {
                        if (c.Get("type")?.Text != PolygonShape || c.Get("blocks")?.Text != BlocksWalk) continue;
                        car.Walls.Add(c.Get("pts").Items.Select(pt => new Vector2(pt.Items[0].Float(file), pt.Items[1].Float(file))).ToArray());
                    }
                    car.Deck = ReadDeck(json, file, Fittings());
                    all.ByKitPiece[json.Get("key").Str(file + " key")] = car;
                }
            }
            return all;
        }

        /// <summary>The creek-and-camp bake: each placement's sprite by name under the manifest's folder, its sort line when
        /// the record gave one, and its walls from the sidecar of the sprite it shows (or, for a set-pieces kit piece, the
        /// kit's own sidecar), turned from the sidecar's facing to the row's.</summary>
        static void ReadSprites(string file, Json json, Dictionary<string, Dictionary<string, ManifestRow>> all, Sidecars sidecars)
        {
            string scene = json.Get("scene").Str(file + " scene");
            string folder = json.Get("folder").Str(file + " folder");
            var sprites = new Dictionary<string, (string file, string kit, string piece, string glow)>(StringComparer.Ordinal);
            foreach (Json s in json.Get("sprites").Items)
                sprites[s.Get("sprite").Str(file + " sprite")] = (s.Get("file").Str(file + " file"),
                    s.Get("kit")?.Text ?? "", s.Get("piece")?.Text ?? "",
                    s.Get("glow") == null || s.Get("glow").Kind == Json.Of.Null ? null : s.Get("glow").Str(file + " glow"));
            var rows = SceneRows(all, scene);
            foreach (Json p in json.Get("placements").Items)
            {
                string id = p.Get("id").Str(file + " id");
                string name = p.Get("sprite").Str(file + " " + id + " sprite");
                if (!sprites.TryGetValue(name, out var sprite)) throw new Refusal($"{Step}: {file}: {id} names no baked sprite '{name}'.");
                int dir = p.Get("dir").Int(file + " " + id + " dir");
                var row = new ManifestRow
                {
                    File = file, SpritePath = folder + "/" + sprite.file, SpriteName = name,
                    GlowPath = sprite.glow == null ? null : folder + "/" + sprite.glow,
                    HasSortY = p.Get("sortY") != null && p.Get("sortY").Kind == Json.Of.Number,
                };
                if (row.HasSortY) row.SortY = p.Get("sortY").Float(file + " " + id + " sortY");
                Sidecar car = sidecars.BySprite.TryGetValue(name, out Sidecar bySprite) ? bySprite
                    : sprite.kit.StartsWith(PieceFrameKitPrefix, StringComparison.Ordinal) && sidecars.ByKitPiece.TryGetValue(sprite.piece, out Sidecar byKit) ? byKit
                    : null;
                if (car != null)
                {
                    foreach (Vector2[] wall in car.Walls)
                        row.Walls.Add(wall.Select(pt => SetPieceDef.ToWorld(pt, dir - car.FrameDir)).ToArray());
                    row.Lights.AddRange(car.Lights.Select(l => l.Turned(dir - car.FrameDir)));
                    row.Deck = car.Deck?.Turned(dir - car.FrameDir);
                }
                Put(rows, id, row);
            }
        }

        static Dictionary<string, ManifestRow> SceneRows(Dictionary<string, Dictionary<string, ManifestRow>> all, string scene)
        {
            if (!all.TryGetValue(scene, out var rows)) all.Add(scene, rows = new Dictionary<string, ManifestRow>(StringComparer.Ordinal));
            return rows;
        }

        static void Put(Dictionary<string, ManifestRow> rows, string id, ManifestRow row)
        {
            if (rows.TryGetValue(id, out ManifestRow had))
                throw new Refusal($"{Step}: {id} is named by two manifests ({had.File}, {row.File}).");
            rows.Add(id, row);
        }

        /// <summary>The key-scene bake (town bridge, the Falls): sprites by name with their guid and file id, placements
        /// by row id.</summary>
        static void ReadBake(string file, Json json, Dictionary<string, Dictionary<string, ManifestRow>> all)
        {
            string scene = json.Get("scene").Str(file + " scene");
            string folder = json.Get("folder").Str(file + " folder");
            var sprites = new Dictionary<string, (string path, long fileId)>(StringComparer.Ordinal);
            foreach (Json s in json.Get("sprites").Items)
                sprites[s.Get("sprite").Str(file + " sprite")] = (folder + "/" + s.Get("file").Str(file + " file"),
                    long.Parse(s.Get("spriteFileId").Str(file + " spriteFileId"), CultureInfo.InvariantCulture));
            // a raised deck's box and parapets, by sprite, from the kit's gameplay the bake copies (piece frame)
            var decks = new Dictionary<string, (Vector4 box, List<Vector2[]> parapets)>(StringComparer.Ordinal);
            foreach (Json g in json.Get("gameplay")?.Items ?? new List<Json>())
            {
                string name = g.Get("sprite").Str(file + " gameplay sprite");
                var deck = DeckOf(g.Get("anchors"), file + " " + name + " deck");
                if (deck != null) decks[name] = deck.Value;
            }
            var rows = SceneRows(all, scene);
            foreach (Json p in json.Get("placements").Items)
            {
                string id = p.Get("id").Str(file + " id");
                string name = p.Get("sprite").Str(file + " " + id + " sprite");
                if (!sprites.TryGetValue(name, out var sprite)) throw new Refusal($"{Step}: {file}: {id} names no baked sprite '{name}'.");
                var row = new ManifestRow
                {
                    File = file, SpritePath = sprite.path, SpriteName = name, SpriteFileId = sprite.fileId,
                    HasSortY = p.Get("hasSortY") != null && (p.Get("hasSortY").IsTrue
                        || (p.Get("hasSortY").Kind == Json.Of.Number && p.Get("hasSortY").Int(file + " hasSortY") == 1)),
                    SortY = p.Get("sortY") != null && p.Get("sortY").Kind == Json.Of.Number ? p.Get("sortY").Float(file + " sortY") : 0f,
                };
                if (decks.TryGetValue(name, out var d))
                {
                    // the parapets block the walk off the deck's sides, as a footbridge's rails do; the deck itself is the
                    // road network's (its standable platform), never written twice
                    row.DeckBox = d.box;
                    row.Parapets = d.parapets;
                    row.WallsInPieceFrame = true;
                }
                Put(rows, id, row);
            }
        }

        /// <summary>The town bake (main street, the plaza): a row per record row, its picture by name under the sprite
        /// folder (null when another route draws it), its lit overlay, its sort line and its walk-blocking polygons.
        /// The bake's <c>_night</c> picture holds the lit panes only and its <c>_glow</c> a lit sign only (every other
        /// pixel clear, the day picture's size and pivot: its README), so either is an overlay over the day picture, the
        /// lit glass, never a whole night picture to swap in; the panes win when a row has both. A row the bake marks
        /// <c>referenceOnly</c> (its cars and forklift: vehicles are driveable meshes) is not a picture to place.</summary>
        static void ReadTown(string file, Json json, Dictionary<string, Dictionary<string, ManifestRow>> all)
        {
            string scene = json.Get("scene").Str(file + " scene");
            string folder = json.Get("spriteFolder").Str(file + " spriteFolder");
            var rows = SceneRows(all, scene);
            foreach (Json r in json.Get("rows").Items)
            {
                string id = r.Get("id").Str(file + " id");
                Json sprite = r.Get("sprite");
                if (sprite == null || sprite.Kind == Json.Of.Null) continue;
                if (r.Get("referenceOnly")?.IsTrue == true) continue;
                Json night = r.Get("night"), glow = r.Get("glow");
                Json lit = night != null && night.Kind != Json.Of.Null ? night : glow != null && glow.Kind != Json.Of.Null ? glow : null;
                var row = new ManifestRow
                {
                    File = file, SpritePath = folder + "/" + sprite.Str(id) + ".png", SpriteName = sprite.Str(id),
                    GlowPath = lit == null ? null : folder + "/" + lit.Str(id) + ".png",
                    HasSortY = r.Get("sortY") != null && r.Get("sortY").Kind == Json.Of.Number,
                    WallsInPieceFrame = (r.Get("kit")?.Text ?? "").StartsWith(PieceFrameKitPrefix, StringComparison.Ordinal),
                };
                if (row.HasSortY) row.SortY = r.Get("sortY").Float(id + " sortY");
                foreach (Json c in r.Get("colliders")?.Items ?? new List<Json>())
                {
                    if (c.Get("type")?.Text != PolygonShape || c.Get("blocks")?.Text != BlocksWalk) continue;
                    row.Walls.Add(c.Get("pts").Items.Select(pt => new Vector2(pt.Items[0].Float(id), pt.Items[1].Float(id))).ToArray());
                }
                Put(rows, id, row);
            }
        }

        // ---- the shore bake (south shore, Shore Lane): one manifest for two scenes, each sprite naming its own sidecar --

        public const string ShoreSchema = "hidden-harbours/nmc-shore-today@1";
        public const string ShoreSidecarSchema = "hidden-harbours/nmc-shore-piece@1";

        /// <summary>The shore bake: rows by id with their scene, sprite and sort line; each sprite's file beside the
        /// manifest and its sidecar under the kit folder, whose walk-blocking polygons are in the frame of the facing the
        /// picture was drawn at and are turned to the row's. The night pictures are overlays (lit windows only), not
        /// whole pictures, so they are not a day/night swap and are left for the lighting step.</summary>
        static void ReadShore(string file, Json json, Dictionary<string, Dictionary<string, ManifestRow>> all)
        {
            string folder = Path.GetDirectoryName(file).Replace('\\', '/');
            string kitFolder = json.Get("kit").Get("folder").Str(file + " kit folder");
            var sprites = new Dictionary<string, (string file, List<Vector2[]> walls, int frameDir, string night)>(StringComparer.Ordinal);
            foreach (Json s in json.Get("sprites").Items)
            {
                string name = s.Get("name").Str(file + " sprite name");
                string sidecarPath = kitFolder + "/" + s.Get("sidecar").Str(file + " " + name + " sidecar");
                if (!File.Exists(sidecarPath)) throw new Refusal($"{Step}: {name}'s sidecar {sidecarPath} is missing.");
                Json car = Json.Parse(File.ReadAllText(sidecarPath), sidecarPath);
                if (car.Get("schema")?.Text != ShoreSidecarSchema) throw new Refusal($"{Step}: {sidecarPath} is not a shore piece sidecar.");
                var walls = new List<Vector2[]>();
                foreach (Json c in car.Get("colliders")?.Items ?? new List<Json>())
                {
                    if (c.Get("type")?.Text != PolygonShape || c.Get("blocks")?.Text != BlocksWalk) continue;
                    walls.Add(c.Get("pts").Items.Select(pt => new Vector2(pt.Items[0].Float(sidecarPath), pt.Items[1].Float(sidecarPath))).ToArray());
                }
                Json night = s.Get("night");
                sprites[name] = (s.Get("file").Str(file + " " + name + " file"), walls, car.Get("sprite").Get("dir").Int(sidecarPath + " dir"),
                    night == null || night.Kind == Json.Of.Null ? null : night.Str(file + " " + name + " night"));
            }
            foreach (Json r in json.Get("rows").Items)
            {
                string id = r.Get("id").Str(file + " id");
                string name = r.Get("sprite").Str(file + " " + id + " sprite");
                if (!sprites.TryGetValue(name, out var sprite)) throw new Refusal($"{Step}: {file}: {id} names no baked sprite '{name}'.");
                int dir = r.Get("dir").Int(file + " " + id + " dir");
                var row = new ManifestRow
                {
                    File = file, SpritePath = folder + "/" + sprite.file, SpriteName = name,
                    GlowPath = sprite.night == null ? null : folder + "/" + sprite.night,
                    HasSortY = r.Get("sortY") != null && r.Get("sortY").Kind == Json.Of.Number,
                };
                if (row.HasSortY) row.SortY = r.Get("sortY").Float(file + " " + id + " sortY");
                foreach (Vector2[] wall in sprite.walls)
                    row.Walls.Add(wall.Select(pt => SetPieceDef.ToWorld(pt, dir - sprite.frameDir)).ToArray());
                Put(SceneRows(all, r.Get("scene").Str(file + " " + id + " scene")), id, row);
            }
        }

        internal static Sprite LoadSprite(string path, string name, long fileId)
        {
            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
            if (fileId != 0)
                foreach (Sprite s in sprites)
                    if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(s, out _, out long id) && id == fileId) return s;
            if (sprites.Length == 1) return sprites[0];
            return sprites.FirstOrDefault(s => s.name == name)
                ?? throw new Refusal($"{Step}: {path} has no imported sprite {name} (open the project once so it imports).");
        }

        /// <summary>The scene's Defs with frames, by rig key: the piece the record names, drawn for this scene.</summary>
        static Dictionary<string, (SetPieceDef def, string path)> SceneDefs(string sceneId)
        {
            var defs = new Dictionary<string, (SetPieceDef, string)>(StringComparer.Ordinal);
            foreach (string guid in AssetDatabase.FindAssets("t:SetPieceDef", new[] { SetPieceFolder }).OrderBy(g => g, StringComparer.Ordinal))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var def = AssetDatabase.LoadAssetAtPath<SetPieceDef>(path);
                if (def == null || def.SceneId != sceneId || !def.HasArt || string.IsNullOrEmpty(def.RigKey)) continue;
                if (defs.ContainsKey(def.RigKey)) throw new Refusal($"{Step}: two Defs of {sceneId} draw {def.RigKey}.");
                defs.Add(def.RigKey, (def, path));
            }
            return defs;
        }

        /// <summary>Resolves a row, or null when nothing draws it yet.</summary>
        static Resolved Resolve(KeyScenePiece row, Dictionary<string, ManifestRow> manifest,
            Dictionary<string, (SetPieceDef def, string path)> defs)
        {
            if (manifest != null && manifest.TryGetValue(row.Id, out ManifestRow m))
            {
                var r = new Resolved
                {
                    Route = m.File,
                    Sprite = LoadSprite(m.SpritePath, m.SpriteName, m.SpriteFileId),
                    Night = m.NightPath == null ? null : LoadSprite(m.NightPath, Path.GetFileNameWithoutExtension(m.NightPath), 0),
                    // a raised deck sorts from its far edge: a walker anywhere on it stands nearer than that edge, so he
                    // draws over the deck (a sort line at the near end put everyone on the bridge behind it)
                    SortY = m.DeckBox.HasValue ? row.At.y + DeckFarEdge(m.DeckBox.Value, row.Dir)
                        : m.HasSortY ? m.SortY : row.HasSortY ? row.SortY : row.At.y,
                    GlowPath = m.GlowPath, Deck = m.Deck,
                    Glow = m.GlowPath == null ? null : LoadSprite(m.GlowPath, Path.GetFileNameWithoutExtension(m.GlowPath), 0),
                };
                if (r.Glow != null && (r.Glow.rect.size != r.Sprite.rect.size || r.Glow.pivot != r.Sprite.pivot))
                    throw new Refusal($"{Step}: {row.Id}'s lit-window overlay is not its day picture's size and ground point.");
                r.Lights.AddRange(m.Lights);
                IEnumerable<Vector2[]> walls = m.Parapets == null ? m.Walls : m.Walls.Concat(ParapetsOverLand(row, m.Parapets));
                foreach (Vector2[] wall in walls)
                {
                    if (wall.Length < 3) throw new Refusal($"{Step}: {row.Id}: a block of {wall.Length} points in {m.File}.");
                    r.Walls.Add(m.WallsInPieceFrame ? wall.Select(p => SetPieceDef.ToWorld(p, row.Dir)).ToArray() : wall);
                }
                if (r.Night != null && r.Night.rect.size != r.Sprite.rect.size)
                    throw new Refusal($"{Step}: {row.Id}'s lit picture is not its day picture's size.");
                return r;
            }
            if (row.Kind == KeySceneDef.KindSetPiece && defs.TryGetValue(row.Piece, out var d))
            {
                int frame = SetPieceDef.FrameForRigDir(row.Dir);
                return new Resolved
                {
                    Route = d.path, Def = d.def, DefPath = d.path,
                    Sprite = d.def.SpriteFor(frame) ?? throw new Refusal($"{Step}: {d.path} has no sprite for {row.Id}'s facing."),
                    SortY = row.HasSortY ? row.SortY : row.At.y,
                    Walls = WallsOf(d.def.Colliders, frame, row.Id),
                };
            }
            // A building another kit was to draw, redrawn as a Def of this scene under the row's own id (the missing
            // buildings: the restaurant and bar), rendered at the row's one facing only. Its lit panes are the
            // missing-buildings manifest's glow for that Def; it sorts at the sort line its sidecar names (its front
            // wall's foot, north of the ground point), as the street's blocks sort at theirs.
            var byId = OwnDefs().Where(v => v.def.Id == row.Id).ToList();
            if (byId.Count > 1) throw new Refusal($"{Step}: two Defs of {row.Id}'s scene carry its id.");
            if (byId.Count == 1)
            {
                var own = byId[0];
                int frame = SetPieceDef.FrameForRigDir(row.Dir);
                Match rendered = Regex.Match(own.def.GameplayJson ?? "", "\"renderDir\"\\s*:\\s*(-?[0-9]+)");
                if (own.def.Frames.Length != SetPieceDef.Facings
                    && (!rendered.Success || int.Parse(rendered.Groups[1].Value, CultureInfo.InvariantCulture) != row.Dir))
                    throw new Refusal($"{Step}: {own.path} is drawn at one facing, not {row.Id}'s dir {row.Dir}.");
                Match line = Regex.Match(own.def.GameplayJson ?? "", "\"sortLine\"\\s*:\\s*\\{\\s*\"y\"\\s*:\\s*(-?[0-9.]+)");
                string glowPath = MissingBuildingGlows().TryGetValue(Path.GetFileName(own.path), out string g) ? g : null;
                var r = new Resolved
                {
                    Route = own.path, Def = own.def, DefPath = own.path,
                    Sprite = own.def.SpriteFor(frame) ?? throw new Refusal($"{Step}: {own.path} has no sprite for {row.Id}'s facing."),
                    SortY = line.Success ? row.At.y + float.Parse(line.Groups[1].Value, CultureInfo.InvariantCulture)
                        : row.HasSortY ? row.SortY : row.At.y,
                    Walls = WallsOf(own.def.Colliders, frame, row.Id),
                    GlowPath = glowPath,
                    Glow = glowPath == null ? null : LoadSprite(glowPath, Path.GetFileNameWithoutExtension(glowPath), 0),
                };
                if (r.Glow != null && (r.Glow.rect.size != r.Sprite.rect.size || r.Glow.pivot != r.Sprite.pivot))
                    throw new Refusal($"{Step}: {row.Id}'s lit-window overlay is not its day picture's size and ground point.");
                return r;
            }
            return null;
        }

        static string s_planning;

        /// <summary>Every Def of the scene being planned that has a picture, whatever its facings.</summary>
        static List<(SetPieceDef def, string path)> OwnDefs()
        {
            var own = new List<(SetPieceDef, string)>();
            foreach (string guid in AssetDatabase.FindAssets("t:SetPieceDef", new[] { SetPieceFolder }).OrderBy(g => g, StringComparer.Ordinal))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var def = AssetDatabase.LoadAssetAtPath<SetPieceDef>(path);
                if (def != null && def.SceneId == s_planning && def.Frames != null && def.Frames.Length > 0 && def.Frames.All(f => f?.Sprite != null))
                    own.Add((def, path));
            }
            return own;
        }

        public const string MissingBuildingsManifest = "Assets/_Project/Art/Sprites/NineMileCreek/MissingBuildings/NmcMissingBuildings.sprites.json";
        public const string MissingBuildingsSchema = "hidden-harbours/nmc-missing-buildings-sprites@1";

        /// <summary>The missing-buildings bake's lit-pane pictures, by the Def file each building's sprite feeds.</summary>
        static Dictionary<string, string> MissingBuildingGlows()
        {
            var glows = new Dictionary<string, string>(StringComparer.Ordinal);
            if (!File.Exists(MissingBuildingsManifest)) return glows;
            Json json = Json.Parse(File.ReadAllText(MissingBuildingsManifest), MissingBuildingsManifest);
            if (json.Get("schema")?.Text != MissingBuildingsSchema) throw new Refusal($"{Step}: {MissingBuildingsManifest} is not {MissingBuildingsSchema}.");
            foreach (Json s in json.Get("sprites").Items)
            {
                Json def = s.Get("setPieceDef"), glow = s.Get("glow");
                if (def == null || def.Kind == Json.Of.Null || glow == null || glow.Kind == Json.Of.Null) continue;
                glows[def.Str(MissingBuildingsManifest + " setPieceDef")] =
                    s.Get("folder").Str(MissingBuildingsManifest + " folder") + "/" + glow.Str(MissingBuildingsManifest + " glow");
            }
            return glows;
        }

        // =====================================================================================================
        //  The plan
        // =====================================================================================================

        /// <summary>One scene's plan: the rows placed, and the rows waiting for art.</summary>
        public sealed class ScenePlan
        {
            public KeySceneDef Scene;
            public string ScenePath;
            public readonly List<(KeyScenePiece row, Resolved art)> Placed = new List<(KeyScenePiece, Resolved)>();
            public readonly List<KeyScenePiece> Waiting = new List<KeyScenePiece>();
            public string RootName => RootNameFor(Scene.Id);
        }

        public static string RootNameFor(string sceneId) =>
            RootPrefix + (sceneId.StartsWith("keyscene.", StringComparison.Ordinal) ? sceneId.Substring("keyscene.".Length) : sceneId);

        /// <summary>The creek's records this step places: in the region, placed, and not another step's.</summary>
        public static List<(KeySceneDef scene, string path)> PlacedScenes()
        {
            var scenes = new List<(KeySceneDef, string)>();
            foreach (string guid in AssetDatabase.FindAssets("t:KeySceneDef", new[] { KeySceneFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var scene = AssetDatabase.LoadAssetAtPath<KeySceneDef>(path);
                if (scene == null || scene.RegionId != RegionId || !scene.Placed || PlacedByTheirOwnSteps.Contains(scene.Id)) continue;
                scenes.Add((scene, path));
            }
            return scenes.OrderBy(s => s.Item1.Id, StringComparer.Ordinal).ToList();
        }

        public static List<ScenePlan> PlanScenes() => PlanScenes(PlacedScenes());

        /// <summary>The plan for the given records, placed or not (the step itself passes <see cref="PlacedScenes"/>).</summary>
        public static List<ScenePlan> PlanScenes(List<(KeySceneDef scene, string path)> scenes)
        {
            s_fittings = null;
            s_pictures.Clear();
            KeySceneFittingsDef fittings = Fittings();
            var manifests = ReadManifests();
            var plans = new List<ScenePlan>();
            foreach (var (scene, path) in scenes)
            {
                var plan = new ScenePlan { Scene = scene, ScenePath = path };
                s_planning = scene.Id;
                manifests.TryGetValue(scene.Id, out var manifest);
                var defs = SceneDefs(scene.Id);
                var only = new HashSet<string>(scene.PlacementIds ?? Array.Empty<string>(), StringComparer.Ordinal);
                var seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (KeyScenePiece row in scene.Pieces)
                {
                    if (!seen.Add(row.Id)) throw new Refusal($"{Step}: {scene.Id} holds {row.Id} twice.");
                    if (row.Variants == null || !row.Variants.Contains(KeySceneDef.Today)) continue;
                    if (only.Count > 0 && !only.Contains(row.Id)) continue;
                    Resolved art = Resolve(row, manifest, defs);
                    if (art != null && row.Id == "structure.nmc_camp_pool")
                    {
                        art.Sprite = NmcOutskirtsLayer.Load("campPool_day");
                        art.Glow = art.Night = null;
                        art.GlowPath = null;
                    }
                    if (art != null) Fit(scene, row, art, fittings);
                    if (art == null)
                    {
                        if (only.Count > 0) throw new Refusal($"{Step}: {scene.Id} lists {row.Id} to place, and nothing draws it.");
                        plan.Waiting.Add(row);
                    }
                    else plan.Placed.Add((row, art));
                }
                foreach (string id in only)
                    if (!seen.Contains(id)) throw new Refusal($"{Step}: {scene.Id} lists {id} to place, and holds no such row.");
                plans.Add(plan);
            }
            return plans;
        }

        /// <summary>The name of a placed row's lit-glass child (its lit-window overlay at night).</summary>
        public const string LitGlassName = "litGlass";

        /// <summary>A component's text with its <c>m_Enabled</c> off (the first one, the component's own).</summary>
        static string Hidden(string componentYaml)
        {
            const string on = "\n  m_Enabled: 1\n";
            int at = componentYaml.IndexOf(on, StringComparison.Ordinal);
            if (at < 0) throw new Refusal($"{Step}: a component with no enabled flag to clear.");
            return componentYaml.Substring(0, at) + "\n  m_Enabled: 0\n" + componentYaml.Substring(at + on.Length);
        }

        /// <summary>One scene's root, whole: a re-plan on what it wrote is empty.</summary>
        public static LayerPatch PlaceScene(SceneYaml scene, ScenePlan plan, string step = Step)
        {
            string name = plan.RootName;
            Doc current = W.ExistingRoot(scene, name);
            var ids = new IdAllocator(scene, current == null ? new HashSet<long>() : scene.SubtreeOf(current.FileId));
            long Alloc(string key) => ids.Next("nmc-keyscenes/" + name + "/" + key);
            long go = Alloc("go"), tr = Alloc("tr");
            var wanted = new List<(string name, string text)>();
            var children = new List<long>();
            ObjRef material = new EditorKeySceneAssets().SpriteMaterial;
            ScriptRef sortScript = W.Script("Assets/_Project/Code/Art/YSortSprite.cs", "HiddenHarbours.Art", "HiddenHarbours.Art.YSortSprite");
            ScriptRef dayNight = W.Script("Assets/_Project/Code/Art/CottageDayNight.cs", "HiddenHarbours.Art", "HiddenHarbours.Art.CottageDayNight");
            ScriptRef source = W.Script("Assets/_Project/Code/Art/SetPiecePlacement.cs", "HiddenHarbours.Art", "HiddenHarbours.Art.SetPiecePlacement");
            ScriptRef nightGlass = W.Script("Assets/_Project/Code/Art/NightGlass.cs", "HiddenHarbours.Art", "HiddenHarbours.Art.NightGlass");
            KeySceneFittingsDef fittings = Fittings();
            foreach (var (row, art) in plan.Placed)
            {
                long pg = Alloc(row.Id + "/go"), pt = Alloc(row.Id + "/tr"), sr = Alloc(row.Id + "/sprite"), sort = Alloc(row.Id + "/sort");
                var comps = new List<long> { pt, sr, sort };
                var parts = new List<(string name, string text)>();
                SpriteRef day = W.SpriteAsset(art.Sprite);
                int order = YSortSprite.OrderFor(art.SortY, SortingBands.DecorBase, SortingBands.OrdersPerMetre, SortingBands.DecorFloor, SortingBands.DecorCeiling);
                parts.Add((row.Id + "/sprite", W.SpriteRendererYaml(sr, pg, material, day, order)));
                parts.Add((row.Id + "/sort", W.MonoBehaviourYaml(sort, pg, sortScript, new[] {
                    "  _dynamic: 0", "  _baseOrder: " + F(SortingBands.DecorBase), "  _orderPerUnit: " + F(SortingBands.OrdersPerMetre),
                    "  _minOrder: " + SortingBands.DecorFloor.ToString(CultureInfo.InvariantCulture),
                    "  _maxOrder: " + SortingBands.DecorCeiling.ToString(CultureInfo.InvariantCulture),
                    "  _pivotYOffset: " + F(art.SortY - row.At.y) })));
                if (art.Walls.Count > 0)
                {
                    long walls = Alloc(row.Id + "/walls"); comps.Add(walls);
                    parts.Add((row.Id + "/walls", W.PolygonColliderYaml(walls, pg, art.Walls)));
                }
                if (art.Night != null)
                {
                    long swap = Alloc(row.Id + "/daynight"); comps.Add(swap);
                    parts.Add((row.Id + "/daynight", W.MonoBehaviourYaml(swap, pg, dayNight, new[] {
                        "  _renderer: {fileID: " + sr.ToString(CultureInfo.InvariantCulture) + "}",
                        "  _daySprite: " + day.Sprite.Yaml, "  _nightSprite: " + W.SpriteAsset(art.Night).Sprite.Yaml })));
                }
                if (art.Def != null)
                {
                    long src = Alloc(row.Id + "/source"); comps.Add(src);
                    parts.Add((row.Id + "/source", W.MonoBehaviourYaml(src, pg, source, new[] {
                        "  _def: " + W.Asset(art.DefPath).Yaml, "  _definitionId: " + art.Def.Id,
                        "  _placementId: " + row.Id, "  _rigDir: " + row.Dir.ToString(CultureInfo.InvariantCulture) })));
                }
                List<long> fitted = PlaceFittings(row, art, pt, Alloc, parts, fittings);
                if (fittings.PlaceLitGlass && art.Glow != null)
                {
                    // The lit panes: the overlay over the night's darkness from dusk (NightGlass), hidden in the scene
                    // file so the editor shows the day.
                    string key = row.Id + "/glass";
                    long gg = Alloc(key + "/go"), gt = Alloc(key + "/tr"), gr = Alloc(key + "/sprite"), gn = Alloc(key + "/night");
                    fitted.Add(gt);
                    parts.Add((key + "/go", W.GameObjectYaml(gg, LitGlassName, new[] { gt, gr, gn })));
                    parts.Add((key + "/tr", W.TransformYaml(gt, gg, Vector2.zero, Array.Empty<long>(), pt)));
                    parts.Add((key + "/sprite", Hidden(W.SpriteRendererYaml(gr, gg, material, W.SpriteAsset(art.Glow), SceneLight.MaxSortingOrder))));
                    parts.Add((key + "/night", W.MonoBehaviourYaml(gn, gg, nightGlass, new[] {
                        "  _glass: {fileID: " + gr.ToString(CultureInfo.InvariantCulture) + "}" })));
                }
                wanted.Add((row.Id + "/go", W.GameObjectYaml(pg, row.Id, comps)));
                wanted.Add((row.Id + "/tr", W.TransformYaml(pt, pg, row.At, fitted, tr)));
                wanted.AddRange(parts);
                children.Add(pt);
            }
            wanted.Insert(0, (name + "/go", W.GameObjectYaml(go, name, new[] { tr })));
            wanted.Insert(1, (name + "/tr", W.TransformYaml(tr, go, Vector2.zero, children, 0)));
            return W.WriteRoot(scene, name, go, wanted, step);
        }

        /// <summary>Every placed scene's patch on <paramref name="sceneText"/>, in id order, each on the text the one before
        /// it leaves. Returns the patches and, in <paramref name="after"/>, the scene they write.</summary>
        public static List<LayerPatch> Plan(string sceneText, List<ScenePlan> plans, out string after)
        {
            var patches = new List<LayerPatch>();
            after = sceneText;
            foreach (ScenePlan plan in plans)
            {
                SceneYaml scene = SceneYaml.Parse(after);
                LayerPatch patch = PlaceScene(scene, plan);
                patches.Add(patch);
                after = patch.Apply(scene).Render();
            }
            return patches;
        }

        static string F(float value) => value == 0f ? "0" : value.ToString("G9", CultureInfo.InvariantCulture);

        // =====================================================================================================
        //  The menu
        // =====================================================================================================

        [MenuItem("Hidden Harbours/Nine Mile Creek Layers/Key scene pieces (dry run)")]
        public static void DryRun() => Run(apply: false);

        [MenuItem("Hidden Harbours/Nine Mile Creek Layers/Apply key scene pieces")]
        public static void Apply() => Run(apply: true);

        public static void DryRunCli() => Cli(apply: false);
        public static void ApplyCli() => Cli(apply: true);

        /// <summary>The batch entry: runs the step, then plans it again on the scene it leaves, which must be empty. Exits 1
        /// on any refusal, so a half-written scene never reports success.</summary>
        static void Cli(bool apply)
        {
            try
            {
                Run(apply);
                if (apply)
                {
                    List<LayerPatch> again = Plan(File.ReadAllText(NineMileCreekLayerRefresh.ScenePath), PlanScenes(), out _);
                    if (again.Any(p => !p.IsEmpty)) throw new Refusal(Step + ": a second plan is not empty.");
                    Debug.Log("[" + Step + "] APPLIED; a second plan is empty.");
                }
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        public static List<LayerPatch> Run(bool apply)
        {
            string path = NineMileCreekLayerRefresh.ScenePath;
            if (apply)
                for (int i = 0; i < SceneManager.sceneCount; i++)
                    if (SceneManager.GetSceneAt(i).path == path)
                        throw new Refusal("NineMileCreek is open. Close it before applying text patches.");
            string before = File.ReadAllText(path);
            List<ScenePlan> plans = PlanScenes();
            List<LayerPatch> patches = Plan(before, plans, out string after);
            Directory.CreateDirectory(PatchFolder);
            var utf8 = new UTF8Encoding(false);
            foreach (LayerPatch p in patches)
                File.WriteAllText(Path.Combine(PatchFolder, NineMileCreekGroundSteps.PatchFileName(p)), p.ToYaml(), utf8);
            string report = Report(plans);
            File.WriteAllText(Path.Combine(PatchFolder, Step + ".summary.txt"),
                string.Join("\n", patches.Select(p => p.Summary())) + "\n\n" + report, utf8);
            if (apply)
            {
                if (after != before) File.WriteAllText(path, after, utf8);
                foreach (ScenePlan plan in plans) RecordPlacement(plan);
            }
            Debug.Log("[" + Step + "] " + (apply ? "Applied" : "Dry run") + ": scene sha256 " + Sha256(before, utf8) + " -> " +
                      Sha256(after, utf8) + (after == before ? " (unchanged)" : "") + "\n" +
                      string.Join("\n", patches.Select(p => p.Summary())) + "\n" + report);
            return patches;
        }

        /// <summary>The sha256 of the scene text as the step writes it, so a dry run names the file an apply will leave.</summary>
        static string Sha256(string text, Encoding encoding)
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            return string.Concat(sha.ComputeHash(encoding.GetBytes(text)).Select(b => b.ToString("x2", CultureInfo.InvariantCulture)));
        }

        /// <summary>Per scene: how many rows stand and by which route, and every row still waiting for its art.</summary>
        public static string Report(List<ScenePlan> plans)
        {
            var sb = new StringBuilder();
            if (plans.Count == 0) sb.Append("No creek key scene is placed by this step (set Placed on a record to turn one on).\n");
            foreach (ScenePlan plan in plans)
            {
                sb.Append(plan.Scene.Id).Append(": ").Append(plan.Placed.Count).Append(" placed, ").Append(plan.Waiting.Count).Append(" waiting\n");
                foreach (var g in plan.Placed.GroupBy(p => p.art.Route).OrderBy(g => g.Key, StringComparer.Ordinal))
                    sb.Append("  placed from ").Append(g.Key).Append(": ").Append(g.Count()).Append('\n');
                foreach (var g in plan.Waiting.GroupBy(w => w.Kind + " " + w.Piece).OrderBy(g => g.Key, StringComparer.Ordinal))
                    sb.Append("  waiting (").Append(g.Key).Append("): ").Append(string.Join(", ", g.Select(w => w.Id))).Append('\n');
            }
            return sb.ToString();
        }

        /// <summary>The record names what stands: its placed ids become its <see cref="KeySceneDef.PlacementIds"/>.</summary>
        static void RecordPlacement(ScenePlan plan)
        {
            string text = File.ReadAllText(plan.ScenePath);
            string ids = plan.Placed.Count == 0 ? "  PlacementIds: []"
                : "  PlacementIds:\n" + string.Join("\n", plan.Placed.Select(p => "  - " + p.row.Id));
            string next = System.Text.RegularExpressions.Regex.Replace(text, @"(?m)^  PlacementIds:(?: \[\])?(?:\r?\n  - [^\r\n]+)*", ids);
            if (next != text) File.WriteAllText(plan.ScenePath, next, new UTF8Encoding(false));
            AssetDatabase.ImportAsset(plan.ScenePath, ImportAssetOptions.ForceUpdate);
        }
    }
}
#endif
