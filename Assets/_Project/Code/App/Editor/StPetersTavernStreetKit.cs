#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The tavern street kit, imported</b> (stage 3: the stone path, the hedge, the apple tree, the flowers and the
    /// smokehouse; <c>docs/art/rigs/tavern-street-kit</c>). Each picture the street uses is copied into
    /// <see cref="SpriteFolder"/> and imported the way the kit's sidecars say (Point, PPU 32, no compression, no mips,
    /// the sidecar's custom pivot), and each gets one <see cref="PropPieceDef"/> with a stable id under
    /// <see cref="DefFolder"/>: the picture, its layer, its height, its walk-blocking shape and whether it casts.
    ///
    /// <para><b>The stone walks are ground decals, not a terrain layer.</b> The terrain's last named zone (Path, index
    /// 20) is taken, and a new layer would need a new splat channel, array slice, relight rows and a repaint of the St
    /// Peters splat, which is frozen and only ever regenerated whole. So each walk is one flat sprite cut from the
    /// kit's own tile at the world's texel grid (32 px a metre, the tile repeating every 8 m) and laid at
    /// <see cref="HiddenHarbours.Core.SortingBands.DecorFloor"/>, under every figure. Its edge follows the kit's rule ("show the path where
    /// keep / 255 &gt; 1 - coverage"), but decided once per STONE at the stone's centre, so a stone is drawn whole or
    /// not at all, joints are kept only against a kept stone, and a lone pixel is dropped.</para>
    ///
    /// <para>Idempotent: a picture already copied byte for byte, an importer already set and a Def already holding
    /// the same values are left as they are; a walk is re-cut only when its picture would change.</para>
    /// </summary>
    public static class StPetersTavernStreetKit
    {
        public const string KitFolder = "docs/art/rigs/tavern-street-kit";
        public const string SpriteFolder = "Assets/_Project/Art/Sprites/TavernStreet";
        public const string DefFolder = "Assets/_Project/Data/PropPieces/TavernStreet";
        public const int PixelsPerUnit = 32;
        public const string IdPrefix = "proppiece.tavern_street_";

        /// <summary>The kit pictures the street stands, by sidecar family. The apple tree's blossom and bare pictures
        /// are not imported (owner 2026-12-16: they wait to be redrawn), nor the hedge's north-south runs, corners and
        /// 50 cm north-south pieces (no run turns).</summary>
        public static readonly (string Family, string[] Stems)[] Used =
        {
            ("hedge", new[]
            {
                "hedge100EndW", "hedge100EndE", "hedge100RunEwA", "hedge100RunEwB", "hedge100RunEwC", "hedge100RunEwD",
                "hedge50EndW", "hedge50EndE", "hedge50RunEwA", "hedge50RunEwB", "hedge50RunEwC", "hedge50RunEwD",
            }),
            ("appleTree", new[] { "appleTreeSummer", "appleTreeAutumn" }),
            ("flowers", new[] { "flowerClumpDaisy", "flowerClumpLupin", "flowerClumpRose", "flowerBedWall" }),
            ("smokehouse", new[] { "smokehouse" }),
        };

        /// <summary>One stone walk: its ground line (world), its width, the kit tile it is cut from, and the road's near
        /// edge where it stops (two world points on the edge as the road draws it).</summary>
        public sealed class Walk
        {
            public string Name, Tile, Why;
            public Vector2[] Line;
            public float WidthMetres;
            public Vector2[] RoadEdge;
            public string Stem => "walk_" + Name;
        }

        /// <summary>The margin round a walk's strip that its cut rectangle and its cleared ground take, m: a whole edge
        /// stone, kept by its centre, reaches up to about this far past the strip.</summary>
        public const float WalkFeatherMetres = 0.35f;

        /// <summary>How far past the road's near edge a stone's centre may lie and still be laid, m: the last row tucks
        /// into the dirt, no more.</summary>
        public const float WalkTuckMetres = 0.1f;

        /// <summary>How close two stones' texels come for the stones to touch, texels: the joint between them is one
        /// or two texels wide.</summary>
        public const int StoneTouchTexels = 3;

        /// <summary>The stone walks. Each runs from a door's step down to the road on the ground its lane already
        /// takes, and stops in a tidy edge at the road's near edge (round 2: the tavern's crossed the whole road).</summary>
        public static readonly Walk[] Walks =
        {
            new Walk { Name = "tavern", Tile = "StonePath_Hi", WidthMetres = 1.5f,
                Line = new[] { new Vector2(-7.25f, 4.9f), new Vector2(-7.25f, 3.6f) },
                RoadEdge = new[] { new Vector2(-8.1f, 3.95f), new Vector2(-6.4f, 4.3f) },
                Why = "From the foot of the tavern's front step straight down to the road's near edge, the way its lane " +
                      "goes; the hardest-trodden tile (_Hi), for the busiest door on the street. The road climbs to the " +
                      "east here, so the walk is short and its end follows the road's slant." },
            new Walk { Name = "basil", Tile = "StonePath", WidthMetres = 1.2f,
                Line = new[] { new Vector2(-24.0f, 4.75f), new Vector2(-24.05f, 2.6f) },
                RoadEdge = new[] { new Vector2(-24.9f, 3.15f), new Vector2(-23.2f, 2.85f) },
                Why = "From the foot of Basil's porch steps down to the road's near edge, on his house walk; the base tile." },
        };

        public static string SpritePath(string stem) => $"{SpriteFolder}/TavernStreet_{stem}.png";
        public static string DefPath(string stem) => $"{DefFolder}/PropPiece_TavernStreet_{stem}.asset";
        public static string IdOf(string stem) => IdPrefix + Snake(stem);

        /// <summary>camelCase to snake_case, a capital or a digit run starting a word: hedge100EndW → hedge_100_end_w.</summary>
        public static string Snake(string s)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                bool cut = i > 0 && (char.IsUpper(c) || (char.IsDigit(c) && !char.IsDigit(s[i - 1])));
                if (cut && sb[sb.Length - 1] != '_') sb.Append('_');
                sb.Append(char.ToLowerInvariant(c));
            }
            return sb.ToString();
        }

        public static PropPieceDef Def(string stem) =>
            AssetDatabase.LoadAssetAtPath<PropPieceDef>(DefPath(stem))
            ?? throw new InvalidOperationException($"no {DefPath(stem)}: run the tavern street builder.");

        // ---- the sidecars -------------------------------------------------------------------------------------------

        [Serializable] sealed class Sidecar
        {
            public string family, layer;
            public bool castsShadow;
            public SidecarSize sizeMetres;
            public SidecarPiece[] pieces;
        }

        [Serializable] sealed class SidecarSize
        {
            public float east, north, wall, ridge, height, crown, cellEast;
            public float[] thick, heights;
        }

        [Serializable] sealed class SidecarPiece
        {
            public string key, file;
            public int w, h;
            public float[] pivotUnity;
        }

        static Sidecar ReadSidecar(string family)
        {
            string path = $"{KitFolder}/gameplay/{family}.gameplay.json";
            var car = JsonUtility.FromJson<Sidecar>(File.ReadAllText(path));
            if (car?.pieces == null) throw new InvalidOperationException($"{path} has no pieces.");
            return car;
        }

        // ---- the import -------------------------------------------------------------------------------------------

        /// <summary>Copy and import every used picture, write its Def, then cut the walks. Returns a line per change.</summary>
        public static List<string> Import()
        {
            var log = new List<string>();
            Ensure(SpriteFolder);
            Ensure(DefFolder);
            foreach (var (family, stems) in Used)
            {
                Sidecar car = ReadSidecar(family);
                foreach (string stem in stems)
                {
                    string file = $"TavernStreet_{stem}.png";
                    SidecarPiece piece = car.pieces.FirstOrDefault(p => p.file == file)
                                         ?? throw new InvalidOperationException($"{family}.gameplay.json has no {file}.");
                    Sprite sprite = ImportPicture($"{KitFolder}/sprites/{file}", SpritePath(stem),
                                                  new Vector2(piece.pivotUnity[0], piece.pivotUnity[1]), log);
                    WriteDef(stem, DisplayName(stem), PropPieceDef.RaisedLayer, sprite, HeightOf(car, stem),
                             ThickOf(car, stem), ShapeOf(car, stem), CastsOf(car, stem), log);
                }
            }
            foreach (Walk w in Walks)
            {
                Sprite sprite = CutWalk(w, log);
                WriteDef(w.Stem, "Stone walk (" + w.Name + ")", PropPieceDef.FloorLayer, sprite, 0f, 0f, null, false, log);
            }
            AssetDatabase.SaveAssets();
            return log;
        }

        static string DisplayName(string stem)
        {
            if (stem.StartsWith("hedge100")) return "Hedge, 1 m";
            if (stem.StartsWith("hedge50")) return "Hedge, 50 cm";
            if (stem.StartsWith("appleTree")) return "Apple tree";
            if (stem == "flowerBedWall") return "Flower bed";
            if (stem.StartsWith("flowerClump")) return "Flowers";
            if (stem == "smokehouse") return "Smokehouse";
            return stem;
        }

        static float HeightOf(Sidecar car, string stem)
        {
            if (car.family == "hedge") return stem.StartsWith("hedge100") ? car.sizeMetres.heights[0] : car.sizeMetres.heights[1];
            if (car.family == "appleTree") return car.sizeMetres.height;
            if (car.family == "smokehouse") return car.sizeMetres.ridge;
            return 0f;
        }

        /// <summary>A hedge cell's walk-blocking depth across the run (the kit's thickness); 0 lets a walker through.</summary>
        static float ThickOf(Sidecar car, string stem) =>
            car.family != "hedge" ? 0f : stem.StartsWith("hedge100") ? car.sizeMetres.thick[0] : car.sizeMetres.thick[1];

        /// <summary>The smokehouse's walls: the kit's footprint, east by north from the front wall's foot, the north
        /// side foreshortened to screen.</summary>
        static PropPieceShape[] ShapeOf(Sidecar car, string stem)
        {
            if (car.family != "smokehouse") return null;
            float hx = car.sizeMetres.east * 0.5f;
            float d = (float)Math.Round(car.sizeMetres.north * SpriteLightMath.GroundDepthScale, 3);
            return new[] { new PropPieceShape { Points = new[] { new Vector2(-hx, 0f), new Vector2(hx, 0f), new Vector2(hx, d), new Vector2(-hx, d) } } };
        }

        /// <summary>The hedge and the tree cast as the island's shrubs and trees do; the flowers are grass-sized and do
        /// not; the smokehouse is a building, and no St Peters building carries a sprite shadow (the tavern, the village
        /// houses, the woodshed and the loft beside it).</summary>
        static bool CastsOf(Sidecar car, string stem) => car.castsShadow && (car.family == "hedge" || car.family == "appleTree");

        static Sprite ImportPicture(string source, string target, Vector2 pivot, List<string> log)
        {
            byte[] bytes = File.ReadAllBytes(source);
            if (!File.Exists(target) || !File.ReadAllBytes(target).SequenceEqual(bytes))
            {
                File.WriteAllBytes(target, bytes);
                AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceUpdate);
                log.Add("copied " + target);
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(target)
                           ?? throw new InvalidOperationException("no importer for " + target);
            if (SetPixelArt(importer, pivot)) { importer.SaveAndReimport(); log.Add("imported " + target); }
            return AssetDatabase.LoadAssetAtPath<Sprite>(target) ?? throw new InvalidOperationException("no sprite at " + target);
        }

        /// <summary>The kit's import hints: a single sprite, custom pivot, Point, PPU 32, no compression, no mips.
        /// Returns whether anything changed.</summary>
        static bool SetPixelArt(TextureImporter ti, Vector2 pivot)
        {
            bool changed = false;
            void Set<T>(T now, T want, Action<T> set) { if (!EqualityComparer<T>.Default.Equals(now, want)) { set(want); changed = true; } }
            Set(ti.textureType, TextureImporterType.Sprite, v => ti.textureType = v);
            Set(ti.spriteImportMode, SpriteImportMode.Single, v => ti.spriteImportMode = v);
            Set(ti.spritePixelsPerUnit, (float)PixelsPerUnit, v => ti.spritePixelsPerUnit = v);
            Set(ti.filterMode, FilterMode.Point, v => ti.filterMode = v);
            Set(ti.textureCompression, TextureImporterCompression.Uncompressed, v => ti.textureCompression = v);
            Set(ti.mipmapEnabled, false, v => ti.mipmapEnabled = v);
            Set(ti.alphaIsTransparency, true, v => ti.alphaIsTransparency = v);
            Set(ti.wrapMode, TextureWrapMode.Clamp, v => ti.wrapMode = v);
            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            if (s.spriteAlignment != (int)SpriteAlignment.Custom || s.spritePivot != pivot || s.spriteMeshType != SpriteMeshType.FullRect)
            {
                s.spriteAlignment = (int)SpriteAlignment.Custom;
                s.spritePivot = pivot;
                s.spriteMeshType = SpriteMeshType.FullRect;
                ti.SetTextureSettings(s);
                changed = true;
            }
            return changed;
        }

        static void WriteDef(string stem, string display, string layer, Sprite sprite, float height, float thick,
                             PropPieceShape[] shape, bool casts, List<string> log)
        {
            string path = DefPath(stem);
            var def = AssetDatabase.LoadAssetAtPath<PropPieceDef>(path);
            bool created = def == null;
            if (created)
            {
                def = ScriptableObject.CreateInstance<PropPieceDef>();
                AssetDatabase.CreateAsset(def, path);
            }
            string before = created ? "" : EditorJsonUtility.ToJson(def);
            def.Id = IdOf(stem);
            def.DisplayName = display;
            def.Layer = layer;
            def.Sprites = new[] { sprite };
            def.DirectionStepDegrees = 0f;
            def.PlanLengthMetres = thick > 0f ? 1f : 0f;
            def.HeightMetres = height;
            def.RunColliderThicknessMetres = thick;
            def.Colliders = shape ?? Array.Empty<PropPieceShape>();
            def.CastsShadow = casts;
            if (created || EditorJsonUtility.ToJson(def) != before)
            {
                EditorUtility.SetDirty(def);
                log.Add((created ? "wrote " : "updated ") + path);
            }
        }

        // ---- the walks ----------------------------------------------------------------------------------------------

        /// <summary>A walk's cut, as pixels: the texel rectangle it covers (world texels, x0/y0 inclusive) and an RGBA
        /// buffer, bottom row first.</summary>
        public sealed class Cut
        {
            public int X0, Y0, W, H;
            public Color32[] Pixels;
            public int Kept => Pixels.Count(p => p.a > 0);
            public Vector2 WorldMin => new Vector2(X0 / (float)PixelsPerUnit, Y0 / (float)PixelsPerUnit);
        }

        static Texture2D LoadKitTexture(string file)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
            if (!tex.LoadImage(File.ReadAllBytes($"{KitFolder}/sprites/{file}"), false))
                throw new InvalidOperationException("cannot read " + file);
            return tex;
        }

        /// <summary>True where a stone centred at world point <paramref name="p"/> is laid: within the walk's half width
        /// of its line, not behind its first point (the walk starts square at the step), and not more than the tuck
        /// past the road's near edge.</summary>
        public static bool Inside(Walk w, Vector2 p)
        {
            Vector2 start = w.Line[0], dir = w.Line[w.Line.Length - 1] - start;
            if (Vector2.Dot(p - start, dir) < 0f) return false;
            float d = float.MaxValue;
            for (int i = 0; i + 1 < w.Line.Length; i++)
            {
                Vector2 a = w.Line[i], ab = w.Line[i + 1] - a;
                float t = ab.sqrMagnitude < 1e-12f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                d = Mathf.Min(d, Vector2.Distance(p, a + ab * t));
            }
            if (d > w.WidthMetres * 0.5f) return false;
            return RoadSide(w, p) >= -WalkTuckMetres;
        }

        /// <summary>A point's distance from the road's near edge, m: positive on the walk's side (toward its step),
        /// negative into the road.</summary>
        public static float RoadSide(Walk w, Vector2 p)
        {
            Vector2 e0 = w.RoadEdge[0], along = (w.RoadEdge[1] - e0).normalized;
            var normal = new Vector2(-along.y, along.x);
            if (Vector2.Dot(w.Line[0] - e0, normal) < 0f) normal = -normal;
            return Vector2.Dot(p - e0, normal);
        }

        /// <summary>Cut a walk from its tile: whole stones laid by their centre, a stone that touches no other laid
        /// stone dropped, joints only between two laid stones, lone pixels dropped.</summary>
        public static Cut CutPixels(Walk w)
        {
            Texture2D albedo = LoadKitTexture(w.Tile + ".png"), keepTex = LoadKitTexture(w.Tile + "_keep.png");
            try
            {
                int size = albedo.width;
                Color32[] alb = albedo.GetPixels32(), kp = keepTex.GetPixels32();
                float reach = w.WidthMetres * 0.5f + WalkFeatherMetres;
                int x0 = Mathf.FloorToInt((w.Line.Min(p => p.x) - reach) * PixelsPerUnit);
                int x1 = Mathf.CeilToInt((w.Line.Max(p => p.x) + reach) * PixelsPerUnit);
                int y0 = Mathf.FloorToInt((w.Line.Min(p => p.y) - reach) * PixelsPerUnit);
                int y1 = Mathf.CeilToInt((w.Line.Max(p => p.y) + reach) * PixelsPerUnit);
                int W = x1 - x0, H = y1 - y0;
                int Mod(int v) => ((v % size) + size) % size;
                int KeepAt(int ix, int iy) => kp[Mod(iy) * size + Mod(ix)].r;
                Vector2 CentreOf(int ix, int iy) => new Vector2((ix + 0.5f) / PixelsPerUnit, (iy + 0.5f) / PixelsPerUnit);

                // Label the stones: 4-connected texels sharing one keep rank (>= 64) inside the rectangle grown by a
                // tile so a stone cut by the rectangle's edge is still measured whole.
                const int Pad = 24;
                int PW = W + 2 * Pad, PH = H + 2 * Pad;
                var label = new int[PW * PH];
                for (int i = 0; i < label.Length; i++) label[i] = -1;
                var sumX = new List<double>(); var sumY = new List<double>(); var count = new List<int>(); var rank = new List<int>();
                var stack = new Stack<int>();
                for (int py = 0; py < PH; py++)
                for (int px = 0; px < PW; px++)
                {
                    int at = py * PW + px;
                    int k = KeepAt(x0 - Pad + px, y0 - Pad + py);
                    if (label[at] >= 0 || k < 64) continue;
                    int id = count.Count;
                    sumX.Add(0); sumY.Add(0); count.Add(0); rank.Add(k);
                    label[at] = id; stack.Push(at);
                    while (stack.Count > 0)
                    {
                        int c = stack.Pop(), cx = c % PW, cy = c / PW;
                        sumX[id] += cx; sumY[id] += cy; count[id]++;
                        foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                        {
                            int nx = cx + dx, ny = cy + dy;
                            if (nx < 0 || ny < 0 || nx >= PW || ny >= PH) continue;
                            int n = ny * PW + nx;
                            if (label[n] >= 0 || KeepAt(x0 - Pad + nx, y0 - Pad + ny) != k) continue;
                            label[n] = id; stack.Push(n);
                        }
                    }
                }
                var stoneKept = new bool[count.Count];
                for (int id = 0; id < count.Count; id++)
                {
                    var centre = CentreOf(x0 - Pad + (int)Math.Round(sumX[id] / count[id]), y0 - Pad + (int)Math.Round(sumY[id] / count[id]));
                    stoneKept[id] = Inside(w, centre);
                }
                // Which stones touch: any two texels within StoneTouchTexels of each other (the joint between them).
                var touches = new HashSet<long>();
                for (int py = 0; py < PH; py++)
                for (int px = 0; px < PW; px++)
                {
                    int a = label[py * PW + px];
                    if (a < 0 || !stoneKept[a]) continue;
                    for (int dy = -StoneTouchTexels; dy <= StoneTouchTexels; dy++)
                    for (int dx = -StoneTouchTexels; dx <= StoneTouchTexels; dx++)
                    {
                        int nx = px + dx, ny = py + dy;
                        if (nx < 0 || ny < 0 || nx >= PW || ny >= PH) continue;
                        int b = label[ny * PW + nx];
                        if (b >= 0 && b != a) touches.Add(((long)a << 32) | (uint)b);
                    }
                }
                // A laid stone that touches no other laid stone is dropped, until none is left loose.
                for (bool dropped = true; dropped;)
                {
                    dropped = false;
                    for (int id = 0; id < count.Count; id++)
                    {
                        if (!stoneKept[id]) continue;
                        bool held = false;
                        foreach (long t in touches)
                            if ((int)(t >> 32) == id && stoneKept[(int)(uint)t]) { held = true; break; }
                        if (!held) { stoneKept[id] = false; dropped = true; }
                    }
                }

                var keep = new bool[W * H];
                for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int l = label[(y + Pad) * PW + x + Pad];
                    if (l >= 0) keep[y * W + x] = stoneKept[l];
                }
                // Joints: only between two laid stones (a laid stone beside it, and another within two texels), so the
                // walk's outer stones meet the grass with no joint drawn round them.
                var joint = new bool[W * H];
                for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (label[(y + Pad) * PW + x + Pad] >= 0) continue;
                    int first = -1;
                    bool beside = false, between = false;
                    for (int dy = -2; dy <= 2; dy++)
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        int l = label[(y + Pad + dy) * PW + x + Pad + dx];
                        if (l < 0 || !stoneKept[l]) continue;
                        if (Math.Abs(dx) <= 1 && Math.Abs(dy) <= 1) beside = true;
                        if (first < 0) first = l;
                        else if (l != first) between = true;
                    }
                    joint[y * W + x] = beside && between;
                }
                for (int i = 0; i < keep.Length; i++) keep[i] |= joint[i];
                // A lone pixel (fewer than two kept 4-neighbours) is dropped, once, from a copy.
                var final = (bool[])keep.Clone();
                for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (!keep[y * W + x]) continue;
                    int n = 0;
                    if (x > 0 && keep[y * W + x - 1]) n++;
                    if (x + 1 < W && keep[y * W + x + 1]) n++;
                    if (y > 0 && keep[(y - 1) * W + x]) n++;
                    if (y + 1 < H && keep[(y + 1) * W + x]) n++;
                    if (n < 2) final[y * W + x] = false;
                }
                var pixels = new Color32[W * H];
                for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (!final[y * W + x]) continue;
                    Color32 c = alb[Mod(y0 + y) * size + Mod(x0 + x)];
                    pixels[y * W + x] = new Color32(c.r, c.g, c.b, 255);
                }
                return new Cut { X0 = x0, Y0 = y0, W = W, H = H, Pixels = pixels };
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(albedo);
                UnityEngine.Object.DestroyImmediate(keepTex);
            }
        }

        /// <summary>Where a walk's sprite stands: its cut's bottom-left corner (the sprite's pivot).</summary>
        public static Vector2 WalkOrigin(Walk w)
        {
            Cut c = CutPixels(w);
            return c.WorldMin;
        }

        static Sprite CutWalk(Walk w, List<string> log)
        {
            Cut cut = CutPixels(w);
            var tex = new Texture2D(cut.W, cut.H, TextureFormat.RGBA32, false, false);
            tex.SetPixels32(cut.Pixels);
            tex.Apply(false, false);
            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);
            string target = SpritePath(w.Stem);
            if (!File.Exists(target) || !File.ReadAllBytes(target).SequenceEqual(png))
            {
                File.WriteAllBytes(target, png);
                AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceUpdate);
                log.Add($"cut {target}: {cut.W}x{cut.H} px, {cut.Kept} kept");
            }
            var importer = (TextureImporter)AssetImporter.GetAtPath(target);
            if (SetPixelArt(importer, Vector2.zero)) { importer.SaveAndReimport(); log.Add("imported " + target); }
            return AssetDatabase.LoadAssetAtPath<Sprite>(target);
        }

        static void Ensure(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            Ensure(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        public static string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
    }
}
#endif
