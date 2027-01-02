#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.App.Editor
{
    /// <summary>
    /// <b>The cliff-foot growth</b> (named step <see cref="ShoreGrowthStep"/>): the loose rockweed, moss, mussel and
    /// barnacle decals strewn along the toes of St Peters' live cliff walls, as <see cref="StPetersShoreGrowth"/> plans
    /// them. One root, <see cref="ShoreGrowthRootName"/>, and under it one plain sprite object per site at
    /// <see cref="SortingBands.UnderHulls"/>: over the painted seabed, under every hull and under the sea plane, so the
    /// tide covers the growth where the ground is under water and the ebb shows it.
    ///
    /// <para>Idempotent like its siblings: the plan is a pure function of the Defs, the walls and the height map, every
    /// document's id is allocated from its site's name, and a second plan over an applied scene changes nothing. The
    /// dry run writes only the patch and the report under <see cref="PatchFolder"/>.</para>
    /// </summary>
    public static partial class StPetersLayerRefresh
    {
        public const string ShoreGrowthStep = "ShoreGrowth";
        public const string ShoreGrowthRootName = "StPetersShoreGrowth";
        public const string ShoreGrowthScatterPath = ShoreGrowthDefBuilder.DefFolder + "/ShoreGrowthScatter_StPetersCliffFoot.asset";
        const string StPetersRocksFolder = "Assets/_Project/Data/Terrain/StPetersRocks";

        /// <summary>Everything the plan reads, loaded once.</summary>
        public sealed class ShoreGrowthInputs
        {
            public ShoreGrowthScatterDef Scatter;
            public List<ShoreGrowthDef> Pieces = new List<ShoreGrowthDef>();
            public List<StPetersShoreGrowth.WallToe> Walls = new List<StPetersShoreGrowth.WallToe>();
            public List<StPetersShoreGrowth.Decal> Decals = new List<StPetersShoreGrowth.Decal>();
            public ITidalTerrain Terrain;
            /// <summary>The painted ground at a point (<see cref="PaintedGround"/>).</summary>
            public Func<Vector2, string> Ground;
            /// <summary>Where the region's own shore plants stand (<see cref="StPetersShorePlants.Scatter"/>).</summary>
            public List<Vector2> Plants = new List<Vector2>();
            /// <summary>The live cliff faces as the scene draws them (<see cref="DrawnCliffFaces"/>).</summary>
            public List<Vector2[]> Faces = new List<Vector2[]>();
        }

        // The faces read from one version of the scene file, so the tests' repeated loads open it once.
        static (DateTime written, long length, List<Vector2[]> faces) _facesRead;

        /// <summary>
        /// <b>The cliff faces as they are DRAWN</b>: for every live <see cref="CliffWallSurface"/> chunk in StPeters.unity,
        /// the ground from its brow down to its drawn toe, the toe pushed out by the region's rough-edges jag exactly as
        /// the chunk's face blocker stands it (<see cref="CliffWallSurface.DrawnToe"/>, <see cref="CliffWallGeometry.FacePieces"/>).
        /// The growth sorts under the face, so a site in here would be drawn under rock. The jag reads the kit's profile
        /// and the chunk's own run, which only the built chunk knows, so the scene is opened alongside whatever is open,
        /// read and closed again unsaved (left open if it already was).
        /// </summary>
        public static List<Vector2[]> DrawnCliffFaces()
        {
            var file = new FileInfo(ScenePath);
            if (_facesRead.faces != null && _facesRead.written == file.LastWriteTimeUtc && _facesRead.length == file.Length)
                return _facesRead.faces;

            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath, UnityEditor.SceneManagement.OpenSceneMode.Additive);
            var faces = new List<Vector2[]>();
            try
            {
                var chunks = new List<HiddenHarbours.Art.CliffWallSurface>();
                foreach (GameObject root in scene.GetRootGameObjects())
                    chunks.AddRange(root.GetComponentsInChildren<HiddenHarbours.Art.CliffWallSurface>(false));
                foreach (HiddenHarbours.Art.CliffWallSurface c in chunks.Where(c => c.enabled)
                             .OrderBy(c => c.transform.position.x).ThenBy(c => c.transform.position.y))
                {
                    IReadOnlyList<Vector2> brow = c.BrowPlan;
                    Vector2[] toe = c.DrawnToe();
                    int n = Mathf.Min(brow.Count, toe.Length);
                    for (int s = 0; s + 1 < n; s++)
                        faces.AddRange(HiddenHarbours.Art.CliffWallGeometry.FacePieces(brow[s], brow[s + 1], toe[s + 1], toe[s]));
                }
            }
            finally
            {
                if (opened) UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
            }
            if (faces.Count == 0) throw new Refusal($"{ShoreGrowthStep}: {ScenePath} has no live cliff face to keep the growth off.");
            _facesRead = (file.LastWriteTimeUtc, file.Length, faces);
            return faces;
        }

        /// <summary>True when <paramref name="p"/> lies inside any of <paramref name="faces"/> (even-odd per piece).</summary>
        public static bool UnderAFace(IReadOnlyList<Vector2[]> faces, Vector2 p)
        {
            foreach (Vector2[] poly in faces)
            {
                bool inside = false;
                for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                {
                    Vector2 a = poly[i], b = poly[j];
                    if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
                }
                if (inside) return true;
            }
            return false;
        }

        /// <summary>
        /// <b>The ground the player sees at a point</b>, by the terrain's material names
        /// (<see cref="TerrainSplatBrush.MaterialNames"/>): the strongest layer painted in St Peters' committed splat
        /// maps there, or, where nothing is painted, the band ladder's own material (<see cref="StPetersShoreMap.MaterialAt"/>,
        /// the classifier the ground shader mirrors). "None" past the paint floor. Pure over the committed maps: the
        /// same files always answer the same.
        /// </summary>
        public sealed class PaintedGround
        {
            readonly Color32[][] _maps;
            readonly int _w, _h;
            readonly Vector2 _min, _size;
            readonly ITidalTerrain _terrain;

            public PaintedGround(Color32[][] maps, int width, int height, Vector2 worldMin, Vector2 worldSize, ITidalTerrain terrain)
            {
                _maps = maps; _w = width; _h = height; _min = worldMin; _size = worldSize; _terrain = terrain;
            }

            /// <summary>St Peters' committed splat maps over the region's world rectangle.</summary>
            public static PaintedGround StPeters(ITidalTerrain terrain)
            {
                var maps = new Color32[TerrainSplatBrush.TextureCount][];
                int w = 0, h = 0;
                for (int i = 0; i < maps.Length; i++)
                {
                    string path = TerrainSplatAssets.PathOf(i);
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path)
                              ?? throw new Refusal($"{ShoreGrowthStep}: {path} is not an imported splat map.");
                    if (!tex.isReadable) throw new Refusal($"{ShoreGrowthStep}: {path} is not readable.");
                    if (i == 0) { w = tex.width; h = tex.height; }
                    else if (tex.width != w || tex.height != h) throw new Refusal($"{ShoreGrowthStep}: {path} is not {w}x{h}.");
                    maps[i] = tex.GetPixels32();
                }
                Vector2 size = StPetersBuilder.RegionWorldSize;
                return new PaintedGround(maps, w, h, StPetersBuilder.RegionWorldCenter - size * 0.5f, size, terrain);
            }

            public string At(Vector2 p)
            {
                int x = Mathf.FloorToInt((p.x - _min.x) / _size.x * _w);
                int y = Mathf.FloorToInt((p.y - _min.y) / _size.y * _h);
                if (x >= 0 && y >= 0 && x < _w && y < _h)
                {
                    int best = -1, bestWeight = 0;
                    for (int m = 0; m < TerrainSplatBrush.MaterialCount; m++)
                    {
                        Color32 c = _maps[TerrainSplatBrush.TextureOf(m)][y * _w + x];
                        int ch = TerrainSplatBrush.ChannelOf(m);
                        int v = ch == 0 ? c.r : ch == 1 ? c.g : ch == 2 ? c.b : c.a;
                        if (v > bestWeight) { bestWeight = v; best = m; }
                    }
                    if (best >= 0) return TerrainSplatBrush.MaterialNames[best];
                }
                ShoreMaterial band = StPetersShoreMap.MaterialAt(_terrain, p);
                return band == ShoreMaterial.None ? "None" : TerrainSplatBrush.MaterialNames[(int)band - 1];
            }
        }

        /// <summary>The scatter, its pieces (ordinal id order), the live walls and the map.</summary>
        public static ShoreGrowthInputs LoadShoreGrowthInputs()
        {
            // First: reading the faces may open and close the scene, and Unity drops assets loaded before that.
            List<Vector2[]> faces = DrawnCliffFaces();
            var inputs = new ShoreGrowthInputs
            {
                Scatter = AssetDatabase.LoadAssetAtPath<ShoreGrowthScatterDef>(ShoreGrowthScatterPath)
                          ?? throw new Refusal($"{ShoreGrowthStep}: {ShoreGrowthScatterPath} is not an imported scatter."),
                Faces = faces,
            };
            var region = AssetDatabase.LoadAssetAtPath<RegionDef>(StPetersRegionPath)
                         ?? throw new Refusal($"{ShoreGrowthStep}: {StPetersRegionPath} is not an imported region.");
            if (inputs.Scatter.RegionId != region.Id)
                throw new Refusal($"{ShoreGrowthStep}: {inputs.Scatter.Id} dresses '{inputs.Scatter.RegionId}', not {region.Id}.");

            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(ShoreGrowthDef), new[] { ShoreGrowthDefBuilder.DefFolder }))
            {
                var d = AssetDatabase.LoadAssetAtPath<ShoreGrowthDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (d != null) inputs.Pieces.Add(d);
            }
            inputs.Pieces.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
            for (int i = 1; i < inputs.Pieces.Count; i++)
                if (inputs.Pieces[i].Id == inputs.Pieces[i - 1].Id)
                    throw new Refusal($"{ShoreGrowthStep}: {inputs.Pieces[i].Id} is authored twice.");
            foreach (ShoreGrowthDef d in inputs.Pieces.Where(p => p.IsDecal))
            {
                if (d.Sprite == null) throw new Refusal($"{ShoreGrowthStep}: {d.Id} has no picture.");
                inputs.Decals.Add(new StPetersShoreGrowth.Decal
                    { Id = d.Id, Kind = d.Kind, SizePx = d.SizePx, Weight = inputs.Scatter.WeightOf(d.Id) });
            }
            if (inputs.Decals.Count == 0) throw new Refusal($"{ShoreGrowthStep}: no decal to scatter.");

            foreach (CliffWallDef w in StPetersCliffWalls.LoadDefs())
                if (w.IsLive && w.Toe != null && w.Toe.Length > 0)
                    inputs.Walls.Add(new StPetersShoreGrowth.WallToe { Id = w.Id, Toe = w.Toe, Brow = w.Brow, Drop = w.DropMetres });

            inputs.Terrain = AssetDatabase.LoadAssetAtPath<PaintedHeightMap>(StPetersTerrainPlan.SeabedPath)
                             ?? throw new Refusal($"{ShoreGrowthStep}: {StPetersTerrainPlan.SeabedPath} is not imported.");
            inputs.Ground = PaintedGround.StPeters(inputs.Terrain).At;
            inputs.Plants = StPetersShorePlants.Scatter(inputs.Terrain).Select(p => p.Position).ToList();
            return inputs;
        }

        /// <summary>The plan over the loaded inputs, kept off the shore's own clearings and out from under the drawn
        /// cliff faces (a site's centre under the rock it sorts beneath would be a picture nobody sees).</summary>
        public static List<StPetersShoreGrowth.Site> PlanShoreGrowth(ShoreGrowthInputs inputs)
        {
            Func<Vector2, bool> clearOfPlants = ClearOfPoints(inputs.Plants, inputs.Scatter.ShorePlantClearanceMetres);
            List<Vector2[]> faces = inputs.Faces ?? new List<Vector2[]>();
            return StPetersShoreGrowth.Plan(inputs.Walls, inputs.Terrain, inputs.Decals, inputs.Scatter,
                p => StPetersShorePlants.IsPlantableShore(p) && clearOfPlants(p) && !UnderAFace(faces, p), inputs.Ground);
        }

        /// <summary>A test that a point lies at least <paramref name="clearance"/> from every one of
        /// <paramref name="points"/> (bucketed, so it stays cheap over a thousand plants). 0 clears every point.</summary>
        public static Func<Vector2, bool> ClearOfPoints(IReadOnlyList<Vector2> points, float clearance)
        {
            if (points == null || points.Count == 0 || clearance <= 0f) return _ => true;
            var buckets = new Dictionary<(int, int), List<Vector2>>();
            foreach (Vector2 q in points)
            {
                var k = (Mathf.FloorToInt(q.x / clearance), Mathf.FloorToInt(q.y / clearance));
                if (!buckets.TryGetValue(k, out var list)) buckets[k] = list = new List<Vector2>();
                list.Add(q);
            }
            return p =>
            {
                int bx = Mathf.FloorToInt(p.x / clearance), by = Mathf.FloorToInt(p.y / clearance);
                for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    if (buckets.TryGetValue((bx + dx, by + dy), out var list))
                        foreach (Vector2 q in list)
                            if ((p - q).sqrMagnitude < clearance * clearance) return false;
                return true;
            };
        }

        /// <summary>The patch that stands the planned sites under <see cref="ShoreGrowthRootName"/>.</summary>
        public static LayerPatch ShoreGrowth(SceneYaml scene, IReadOnlyList<StPetersShoreGrowth.Site> sites,
            IReadOnlyDictionary<string, SpriteRef> sprites, ObjRef material)
        {
            if (sites == null || sites.Count == 0) throw new Refusal($"{ShoreGrowthStep}: no sites to place.");
            if (sites.Select(s => s.Name).Distinct(StringComparer.Ordinal).Count() != sites.Count)
                throw new Refusal($"{ShoreGrowthStep}: sites have duplicate names.");
            const string rootName = ShoreGrowthRootName;
            var root = scene.Docs.Any(d => d.ClassId == GameObjectClass && d.Field("m_Name") == rootName)
                ? scene.RootNamed(rootName) : null;
            var owned = root == null ? new HashSet<long>() : scene.SubtreeOf(root.FileId);
            var ids = new IdAllocator(scene, owned);
            long Next(string name, string kind) => ids.Next(rootName + "/" + name + "/" + kind);
            long rootGo = Next("", "GameObject"), rootTr = Next("", "Transform");
            if (root != null && root.FileId != rootGo) throw new Refusal($"{ShoreGrowthStep}: the root has unexpected ids.");

            var wanted = new List<Wanted>();
            var children = new List<long>();
            var none = new List<long>();
            foreach (var s in sites)
            {
                if (!sprites.TryGetValue(s.PieceId, out SpriteRef sprite))
                    throw new Refusal($"{ShoreGrowthStep}: {s.PieceId} has no sprite.");
                string name = s.Name;
                long go = Next(name, "GameObject"), tr = Next(name, "Transform"), sr = Next(name, "SpriteRenderer");
                wanted.Add(Want(GameObjectYaml(go, name, new[] { tr, sr }), name, "GameObject"));
                wanted.Add(Want(TransformYaml(tr, go, s.At, none, rootTr), name, "Transform"));
                wanted.Add(Want(SpriteRendererYaml(sr, go, material, sprite, SortingBands.UnderHulls, s.FlipX, false), name, "SpriteRenderer"));
                children.Add(tr);
            }
            wanted.Insert(0, Want(GameObjectYaml(rootGo, rootName, new[] { rootTr }), rootName, "GameObject"));
            wanted.Insert(1, Want(TransformYaml(rootTr, rootGo, Vector2.zero, children, 0), rootName, "Transform"));

            var patch = new LayerPatch(ShoreGrowthStep, rootName, rootGo);
            var desired = new HashSet<long>(wanted.Select(w => w.FileId));
            foreach (var doc in scene.Docs.Where(d => owned.Contains(d.FileId) && !desired.Contains(d.FileId)))
                patch.Delete(doc, NameOfExisting(scene, doc));
            foreach (var want in wanted)
            {
                var doc = scene.Get(want.FileId);
                if (doc == null) patch.Add(want.Text, want.Name);
                else patch.Edit(doc, want.Text, want.Name);
            }
            if (root == null)
            {
                var list = SceneRootsOf(scene);
                patch.Edit(list, WithRootListed(list.Text, rootTr), rootName + " joins SceneRoots");
            }
            return patch.Seal(scene);
        }

        /// <summary>The decals' sprites as the scene references them, by piece id.</summary>
        public static Dictionary<string, SpriteRef> ShoreGrowthSprites(ShoreGrowthInputs inputs)
        {
            var map = new Dictionary<string, SpriteRef>(StringComparer.Ordinal);
            foreach (ShoreGrowthDef d in inputs.Pieces.Where(p => p.IsDecal))
                map[d.Id] = EditorShoreRockSprites.RefOf(d.Sprite);
            return map;
        }

        // =========================================================================================
        //  the dry run's report: counts, where they stand, what they overlap
        // =========================================================================================

        /// <summary>The report the dry run prints: counts by kind and piece, by compass sector of the island, the tide's
        /// reach over them, and what they overlap (each other, the shore rocks, the picking beds, the shore plants).</summary>
        public static string ShoreGrowthReport(ShoreGrowthInputs inputs, IReadOnlyList<StPetersShoreGrowth.Site> sites)
        {
            var inv = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.Append($"{ShoreGrowthStep}: {sites.Count} decals along {inputs.Walls.Count} live walls ({inputs.Scatter.Id}, seed {inputs.Scatter.Seed}).\n");
            if (sites.Count == 0) return sb.ToString();
            sb.Append("By kind: ").Append(string.Join(", ", sites.GroupBy(s => s.Kind).OrderBy(g => g.Key, StringComparer.Ordinal)
                .Select(g => $"{g.Key} {g.Count()}"))).Append('\n');
            sb.Append("By piece: ").Append(string.Join(", ", sites.GroupBy(s => s.PieceId).OrderBy(g => g.Key, StringComparer.Ordinal)
                .Select(g => $"{g.Key.Replace(ShoreGrowthDefBuilder.IdPrefix, "")} {g.Count()}"))).Append('\n');
            sb.Append($"Mirrored {sites.Count(s => s.FlipX)}, satellites {sites.Count(s => s.Satellite)}, walls dressed {sites.Select(s => s.WallId).Distinct().Count()}.\n");

            // The painted ground under each picture's centre, by kind: where they land (rock, sand, weed).
            foreach (var g in sites.GroupBy(s => s.Kind).OrderBy(g => g.Key, StringComparer.Ordinal))
                sb.Append($"  {g.Key} on ").Append(string.Join(", ", g.GroupBy(s => s.Ground ?? inputs.Ground?.Invoke(s.At) ?? "?")
                    .OrderBy(x => x.Key, StringComparer.Ordinal).Select(x => $"{x.Key} {x.Count()}"))).Append('\n');
            // Elevation, by kind, against the tide's +-2.2 m: the zonation as planned.
            foreach (var g in sites.GroupBy(s => s.Kind).OrderBy(g => g.Key, StringComparer.Ordinal))
                sb.Append($"  {g.Key} ground {g.Min(s => s.Elevation).ToString("0.00", inv)}..{g.Max(s => s.Elevation).ToString("0.00", inv)} m, " +
                          $"quartiles {Quantile(g, 0.25f).ToString("0.00", inv)} / {Quantile(g, 0.5f).ToString("0.00", inv)} / " +
                          $"{Quantile(g, 0.75f).ToString("0.00", inv)} m\n");

            // Where: by compass sector about the island's centre, with each sector's box.
            string[] names = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
            foreach (var g in sites.GroupBy(s => Sector(s.At - StPetersBuilder.IslandCenter)).OrderBy(g => g.Key))
            {
                var xs = g.Select(s => s.At.x).ToList(); var ys = g.Select(s => s.At.y).ToList();
                sb.Append($"  {names[g.Key],-2} {g.Count(),4} decals in x {xs.Min().ToString("0.#", inv)}..{xs.Max().ToString("0.#", inv)}, " +
                          $"y {ys.Min().ToString("0.#", inv)}..{ys.Max().ToString("0.#", inv)}\n");
            }

            // The tide: this island runs +-2.2 m about a zero mean.
            int underAtHigh = sites.Count(s => s.Elevation < StPetersShorePlants.HighWaterElevation);
            int underAtMean = sites.Count(s => s.Elevation < 0f);
            int underAtLow = sites.Count(s => s.Elevation < StPetersShorePlants.LowWaterElevation);
            sb.Append($"Tide: under water at high water (+{StPetersShorePlants.HighWaterElevation.ToString("0.0", inv)} m) {underAtHigh}, " +
                      $"at mean level {underAtMean}, at low water ({StPetersShorePlants.LowWaterElevation.ToString("0.0", inv)} m) {underAtLow}; " +
                      $"never wet {sites.Count - underAtHigh}. Ground {sites.Min(s => s.Elevation).ToString("0.00", inv)}..{sites.Max(s => s.Elevation).ToString("0.00", inv)} m.\n");

            // Overlaps.
            int selfPairs = 0;
            for (int i = 0; i < sites.Count; i++)
            for (int j = i + 1; j < sites.Count; j++)
                if (StPetersShoreGrowth.PicturesOverlap(sites[i], sites[j])) selfPairs++;
            sb.Append($"Overlaps: {selfPairs} pairs of growth pictures touch (spacing {inputs.Scatter.MinSpacingMetres.ToString("0.##", inv)} m centre to centre).\n");

            var rocks = new List<(string, Vector2)>();
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(RockScatterDef), new[] { StPetersRocksFolder }))
            {
                var r = AssetDatabase.LoadAssetAtPath<RockScatterDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (r?.Rocks != null) foreach (var rock in r.Rocks) rocks.Add((r.Id, rock.At));
            }
            const float rockReach = 0.6f;   // a shore rock's drawn half-width, near enough for a report
            sb.Append(OverlapLine("shore rocks (RockScatterDef records)", sites, rocks, rockReach));

            var beds = new List<(string, Vector2)>();
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(PickingBedDef), new[] { PickingBedsFolder }))
            {
                var b = AssetDatabase.LoadAssetAtPath<PickingBedDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (b != null) beds.Add((b.Id, b.Position));
            }
            const float bedReach = 2f;
            sb.Append(OverlapLine("picking beds", sites, beds, bedReach));

            var plants = StPetersShorePlants.Scatter(inputs.Terrain).Select(p => (p.SpeciesKey, p.Position)).ToList();
            const float plantReach = 0.5f;
            sb.Append(OverlapLine("shore plants (the planned automatic pass)", sites, plants, plantReach));
            return sb.ToString();
        }

        static float Quantile(IEnumerable<StPetersShoreGrowth.Site> sites, float q)
        {
            var e = sites.Select(s => s.Elevation).OrderBy(x => x).ToList();
            return e[Mathf.Clamp(Mathf.FloorToInt(q * e.Count), 0, e.Count - 1)];
        }

        static int Sector(Vector2 d)
        {
            float bearing = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;   // 0 = N, clockwise
            if (bearing < 0f) bearing += 360f;
            return Mathf.FloorToInt((bearing + 22.5f) / 45f) % 8;
        }

        static string OverlapLine(string what, IReadOnlyList<StPetersShoreGrowth.Site> sites,
            List<(string Id, Vector2 At)> others, float reach)
        {
            int hits = 0; var named = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var s in sites)
            {
                Vector2 half = s.SizeMetres * 0.5f + Vector2.one * reach;
                foreach (var o in others)
                    if (Mathf.Abs(o.At.x - s.At.x) < half.x && Mathf.Abs(o.At.y - s.At.y) < half.y) { hits++; named.Add(o.Id); break; }
            }
            return $"  over {what}: {hits} decals (of {others.Count} checked){(named.Count > 0 ? ": " + string.Join(", ", named.Take(8)) + (named.Count > 8 ? " …" : "") : "")}\n";
        }

        // =========================================================================================
        //  the run
        // =========================================================================================

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Write the Shore Growth Patch (dry run)")]
        static void WriteShoreGrowthMenu() { try { RunShoreGrowth(false); } catch (Refusal r) { Debug.LogError(r.Message); } }

        [MenuItem("Hidden Harbours/World/St Peters Layer Refresh/Apply the Shore Growth Patch to StPeters.unity")]
        static void ApplyShoreGrowthMenu()
        {
            if (!EditorUtility.DisplayDialog("Shore growth", "Apply the cliff-foot growth patch to the closed scene file?", "Apply", "Cancel")) return;
            try { RunShoreGrowth(true); } catch (Refusal r) { Debug.LogError(r.Message); }
        }

        /// <summary>The dry run for <c>-executeMethod</c>: writes the patch and report, never the scene.</summary>
        public static void DryRunShoreGrowthBatch() => ShoreGrowthBatch(false);

        /// <summary>The apply for <c>-executeMethod</c>.</summary>
        public static void ApplyShoreGrowthBatch() => ShoreGrowthBatch(true);

        static void ShoreGrowthBatch(bool apply)
        {
            bool ok;
            try { RunShoreGrowth(apply); ok = true; }
            catch (Exception e) { Debug.LogError($"[{ShoreGrowthStep}] FAILED: {e}"); ok = false; }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        public static LayerPatch RunShoreGrowth(bool apply)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (apply && string.Equals(SceneManager.GetSceneAt(i).path, ScenePath, StringComparison.Ordinal))
                    throw new Refusal("StPeters is open in the editor. Close it first: an open scene would overwrite the file on its next save.");

            ShoreGrowthInputs inputs = LoadShoreGrowthInputs();
            List<StPetersShoreGrowth.Site> sites = PlanShoreGrowth(inputs);
            string text = File.ReadAllText(ScenePath);
            LayerPatch patch = ShoreGrowth(SceneYaml.Parse(text), sites, ShoreGrowthSprites(inputs),
                new EditorKeySceneAssets().SpriteMaterial);
            string report = ShoreGrowthReport(inputs, sites);
            Directory.CreateDirectory(PatchFolder);
            var utf8 = new UTF8Encoding(false);
            File.WriteAllText(Path.Combine(PatchFolder, patch.Step + ".patch.yaml"), patch.ToYaml(), utf8);
            File.WriteAllText(Path.Combine(PatchFolder, patch.Step + ".report.txt"), report + "\n" + StPetersShoreGrowth.Describe(sites), utf8);
            string after = patch.ApplyTo(text);
            if (apply && after != text)
            {
                if (File.ReadAllText(ScenePath) != text) throw new Refusal($"{ShoreGrowthStep}: the scene changed while planning.");
                File.WriteAllText(ScenePath, after, utf8);
            }
            Debug.Log($"[StPetersLayerRefresh] {(apply ? "applied to " + ScenePath : "dry run, nothing written to the scene")} " +
                      $"(patch in {PatchFolder}):\n{patch.Summary()}\n{report}");
            return patch;
        }
    }
}
#endif
