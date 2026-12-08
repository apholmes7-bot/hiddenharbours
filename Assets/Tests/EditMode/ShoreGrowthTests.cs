using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The cliff-foot shore growth: the kit's 68 pictures and their import lock, one record per piece in the contract's
    /// ids, the scatter's tunables, the planned scatter (deterministic, banded by the tide's ground, never a row) and the
    /// St Peters step that would stand it (idempotent; the scene is never written here).
    /// </summary>
    public class ShoreGrowthTests
    {
        // Counted from the contract (CliffFootGrowth.json): four kinds, each 13 tiles and 4 decals.
        const int PieceCount = 68, TileCount = 52, DecalCount = 16;
        static readonly string[] Kinds = { "barnacle", "moss", "mussel", "rockweed" };

        static ShoreGrowthDefBuilder.Contract _contract;
        static ShoreGrowthDefBuilder.Contract Contract => _contract ??= ShoreGrowthDefBuilder.LoadContract();

        // =========================================================================================
        //  the pictures and their records
        // =========================================================================================

        [Test]
        public void Contract_ListsEveryPiece_WithItsStableId()
        {
            Assert.AreEqual(PieceCount, Contract.pieces.Length);
            Assert.AreEqual(TileCount, Contract.pieces.Count(p => p.tile));
            Assert.AreEqual(DecalCount, Contract.pieces.Count(p => !p.tile));
            CollectionAssert.AreEquivalent(Kinds, Contract.pieces.Select(p => p.kind).Distinct().ToArray());
            Assert.AreEqual(PieceCount, Contract.pieces.Select(p => p.id).Distinct().Count(), "ids are unique");
            foreach (var p in Contract.pieces)
            {
                Assert.AreEqual(ShoreGrowthDefBuilder.IdPrefix + p.kind + "_" + p.piece, p.id);
                Assert.IsTrue(ContentIdentityPolicy.IsWellFormed(p.id), p.id);
                Assert.IsTrue(ContentIdentityPolicy.HasExpectedPrefix(typeof(ShoreGrowthDef).FullName, p.id), p.id);
                Assert.AreEqual("CliffFootGrowth_" + p.kind + "_" + p.piece + ".png", p.file, p.id);
            }
        }

        [Test]
        public void EveryPiece_HasOneRecord_ThatAgreesWithTheContract()
        {
            var defs = AssetDatabase.FindAssets("t:" + nameof(ShoreGrowthDef), new[] { ShoreGrowthDefBuilder.DefFolder })
                .Select(g => AssetDatabase.LoadAssetAtPath<ShoreGrowthDef>(AssetDatabase.GUIDToAssetPath(g))).ToList();
            Assert.AreEqual(PieceCount, defs.Count, "one record per piece");
            foreach (var p in Contract.pieces)
            {
                var def = AssetDatabase.LoadAssetAtPath<ShoreGrowthDef>(ShoreGrowthDefBuilder.DefPath(p));
                Assert.IsNotNull(def, p.id);
                Assert.AreEqual(p.id, def.Id);
                Assert.AreEqual(p.kind, def.Kind, p.id);
                Assert.AreEqual(p.piece, def.Piece, p.id);
                Assert.AreEqual(p.tile ? ShoreGrowthDef.RoleTile : ShoreGrowthDef.RoleDecal, def.Role, p.id);
                Assert.AreEqual(new Vector2Int(p.size[0], p.size[1]), def.SizePx, p.id);
                CollectionAssert.AreEqual(p.tile ? p.corners : new int[0], def.Corners, p.id);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ShoreGrowthDefBuilder.ArtFolder + "/" + p.file);
                Assert.IsNotNull(sprite, p.file);
                Assert.AreSame(sprite, def.Sprite, p.id);
                Assert.AreEqual(def.SizePx.x, (int)sprite.rect.width, p.id);
                Assert.AreEqual(def.SizePx.y, (int)sprite.rect.height, p.id);
            }
        }

        [Test]
        public void EveryPicture_WearsThePixelArtImportLock()
        {
            foreach (var p in Contract.pieces)
            {
                string path = ShoreGrowthDefBuilder.ArtFolder + "/" + p.file;
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.IsNotNull(imp, path);
                Assert.AreEqual(TextureImporterType.Sprite, imp.textureType, path);
                // The art import lock, and one Single sprite of the WHOLE picture: Multiple mode would cut each picture
                // to its opaque box and throw a tile off its grid (ShoreGrowthDefBuilder.EnsureWholePictureSprite).
                Assert.AreEqual(SpriteImportMode.Single, imp.spriteImportMode, path);
                var sprites = AssetDatabase.LoadAllAssetRepresentationsAtPath(path).OfType<Sprite>().ToList();
                Assert.AreEqual(1, sprites.Count, path + ": one sprite");
                Assert.AreEqual(new Vector2(p.size[0], p.size[1]), sprites[0].rect.size, path);
                Assert.AreEqual(sprites[0].rect.size * 0.5f, sprites[0].pivot, path + ": pivot centre");
                Assert.AreEqual(32f, imp.spritePixelsPerUnit, path);
                Assert.AreEqual(FilterMode.Point, imp.filterMode, path);
                Assert.AreEqual(TextureImporterCompression.Uncompressed, imp.textureCompression, path);
                Assert.IsFalse(imp.mipmapEnabled, path);
                Assert.AreEqual(TextureWrapMode.Clamp, imp.wrapMode, path);
                Assert.IsTrue(imp.alphaIsTransparency, path);
            }
        }

        /// <summary>The look rules, read off the files: 1-bit alpha, every colour in its kind's palette, and no lone
        /// texel (each opaque texel has a 4-neighbour of its own colour), which is what "no dots" means here.</summary>
        [Test]
        public void EveryPicture_IsFlatTones_WithNoDots()
        {
            var palette = PaletteByKind();
            foreach (var p in Contract.pieces)
            {
                var tex = new Texture2D(2, 2);
                try
                {
                    Assert.IsTrue(tex.LoadImage(File.ReadAllBytes(ShoreGrowthDefBuilder.ArtFolder + "/" + p.file)), p.file);
                    Color32[] px = tex.GetPixels32();
                    int w = tex.width, h = tex.height, lone = 0;
                    for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        Color32 c = px[y * w + x];
                        Assert.IsTrue(c.a == 0 || c.a == 255, $"{p.file}: alpha {c.a} at {x},{y} is not 1-bit");
                        if (c.a == 0) continue;
                        Assert.IsTrue(palette[p.kind].Contains(Rgb(c)), $"{p.file}: #{Rgb(c):x6} at {x},{y} is not in the {p.kind} palette");
                        // Tiles wrap: a texel on an edge has its neighbour across the seam.
                        bool Same(int dx, int dy)
                        {
                            int nx = x + dx, ny = y + dy;
                            if (p.tile) { nx = (nx + w) % w; ny = (ny + h) % h; }
                            else if (nx < 0 || ny < 0 || nx >= w || ny >= h) return false;
                            Color32 n = px[ny * w + nx];
                            return n.a == 255 && Rgb(n) == Rgb(c);
                        }
                        if (!Same(1, 0) && !Same(-1, 0) && !Same(0, 1) && !Same(0, -1)) lone++;
                    }
                    Assert.AreEqual(0, lone, $"{p.file}: lone texels");
                }
                finally { Object.DestroyImmediate(tex); }
            }
        }

        /// <summary>Barnacles are a low crust a step paler than the rock, not pale blotches: each decal is a strip (its
        /// width at least twice its height, less 8 texels so the few-shell speck counts), and no tone is near-white.</summary>
        [Test]
        public void BarnacleDecals_AreLowStrips_OnlyAStepPalerThanTheRock()
        {
            const float maxLuminance = 160f;   // the rock grounds sit near 85..100; the first, near-white cut reached 210
            const int stripSlack = 8;
            foreach (int c in PaletteByKind()["barnacle"])
            {
                float lum = 0.299f * ((c >> 16) & 255) + 0.587f * ((c >> 8) & 255) + 0.114f * (c & 255);
                Assert.LessOrEqual(lum, maxLuminance, $"#{c:x6} is too pale for a crust on this rock");
            }
            foreach (var p in Contract.pieces.Where(p => p.kind == "barnacle" && !p.tile))
                Assert.GreaterOrEqual(p.size[0], 2 * p.size[1] - stripSlack, p.id + " is a strip along the rock, not an oval");
        }

        static int Rgb(Color32 c) => (c.r << 16) | (c.g << 8) | c.b;

        static Dictionary<string, HashSet<int>> PaletteByKind()
        {
            // JsonUtility cannot read a map; the palette block is read by hand, kind by kind.
            string json = File.ReadAllText(ShoreGrowthDefBuilder.ContractPath);
            var result = new Dictionary<string, HashSet<int>>();
            int start = json.IndexOf("\"palette\"", StringComparison.Ordinal);
            int end = json.IndexOf('}', start);
            string block = json.Substring(start, end - start);
            foreach (string kind in Kinds)
            {
                int k = block.IndexOf("\"" + kind + "\"", StringComparison.Ordinal);
                Assert.GreaterOrEqual(k, 0, kind + " has a palette");
                int a = block.IndexOf('[', k), b = block.IndexOf(']', a);
                result[kind] = new HashSet<int>(block.Substring(a + 1, b - a - 1).Split(',')
                    .Select(s => s.Trim().Trim('"').TrimStart('#')).Where(s => s.Length == 6)
                    .Select(s => Convert.ToInt32(s, 16)));
            }
            return result;
        }

        // =========================================================================================
        //  the scatter's tunables
        // =========================================================================================

        [Test]
        public void Scatter_WeighsEveryDecal_AndBandsEveryKindInsideTheTide()
        {
            var scatter = AssetDatabase.LoadAssetAtPath<ShoreGrowthScatterDef>(StPetersLayerRefresh.ShoreGrowthScatterPath);
            Assert.IsNotNull(scatter);
            Assert.AreEqual("scatter.stp_cliff_foot_growth", scatter.Id);
            Assert.IsTrue(ContentIdentityPolicy.HasExpectedPrefix(typeof(ShoreGrowthScatterDef).FullName, scatter.Id));
            Assert.AreEqual("region.st_peters", scatter.RegionId);
            var decals = Contract.pieces.Where(p => !p.tile).Select(p => p.id).ToList();
            CollectionAssert.AreEquivalent(decals, scatter.Weights.Select(w => w.PieceId).ToArray(), "every decal, and only decals, is weighed");
            foreach (string id in decals) Assert.Greater(scatter.WeightOf(id), 0, id);
            CollectionAssert.AreEquivalent(Kinds, scatter.Bands.Select(b => b.Kind).ToArray());
            foreach (var b in scatter.Bands)
            {
                Assert.Less(b.MinElevation, b.MaxElevation, b.Kind);
                Assert.GreaterOrEqual(b.MinElevation, StPetersShorePlants.LowWaterElevation, b.Kind + ": nothing plants where the ebb never bares it");
                Assert.Less(b.MinElevation, StPetersShorePlants.HighWaterElevation, b.Kind + ": every kind is covered by some tide");
            }
            Assert.Greater(scatter.SeawardMetres.y, scatter.SeawardMetres.x);
            Assert.Greater(scatter.SatelliteMetres.y, scatter.SatelliteMetres.x);
        }

        // =========================================================================================
        //  the plan, on synthetic ground
        // =========================================================================================

        sealed class SlopeTerrain : ITidalTerrain
        {
            public float Top, PerMetre;
            // The ground falls seaward (south, -y) from Top at y = 0.
            public float ElevationAt(Vector2 p) => Top + p.y * PerMetre;
        }

        static ShoreGrowthScatterDef Tuning(int seed)
        {
            var t = ScriptableObject.CreateInstance<ShoreGrowthScatterDef>();
            t.Id = "scatter.test_growth"; t.Seed = seed;
            t.Bands = new[]
            {
                new ShoreGrowthBand { Kind = "mussel", MinElevation = -2.2f, MaxElevation = -0.4f, Weight = 3 },
                new ShoreGrowthBand { Kind = "rockweed", MinElevation = -1f, MaxElevation = 1f, Weight = 4 },
                new ShoreGrowthBand { Kind = "barnacle", MinElevation = 0.6f, MaxElevation = 2f, Weight = 3 },
            };
            t.Weights = new[]
            {
                new ShoreGrowthWeight { PieceId = "decor.t_mussel_a", Weight = 1 }, new ShoreGrowthWeight { PieceId = "decor.t_mussel_b", Weight = 2 },
                new ShoreGrowthWeight { PieceId = "decor.t_rockweed_a", Weight = 1 }, new ShoreGrowthWeight { PieceId = "decor.t_barnacle_a", Weight = 1 },
            };
            return t;
        }

        static List<StPetersShoreGrowth.Decal> Decals(ShoreGrowthScatterDef t) => new List<StPetersShoreGrowth.Decal>
        {
            new StPetersShoreGrowth.Decal { Id = "decor.t_mussel_a", Kind = "mussel", SizePx = new Vector2Int(13, 10), Weight = t.WeightOf("decor.t_mussel_a") },
            new StPetersShoreGrowth.Decal { Id = "decor.t_mussel_b", Kind = "mussel", SizePx = new Vector2Int(40, 28), Weight = t.WeightOf("decor.t_mussel_b") },
            new StPetersShoreGrowth.Decal { Id = "decor.t_rockweed_a", Kind = "rockweed", SizePx = new Vector2Int(18, 16), Weight = t.WeightOf("decor.t_rockweed_a") },
            new StPetersShoreGrowth.Decal { Id = "decor.t_barnacle_a", Kind = "barnacle", SizePx = new Vector2Int(9, 8), Weight = t.WeightOf("decor.t_barnacle_a") },
        };

        static List<StPetersShoreGrowth.WallToe> StraightToe() => new List<StPetersShoreGrowth.WallToe>
        {
            new StPetersShoreGrowth.WallToe
            {
                Id = "wall.test_000",
                Toe = Enumerable.Range(0, 161).Select(i => new Vector2(i * 0.5f, 0f)).ToArray(),
                Brow = Enumerable.Range(0, 161).Select(i => new Vector2(i * 0.5f, 3f)).ToArray(),
            },
        };

        [Test]
        public void Plan_IsTheSamePatch_PlannedTwice_AndADifferentOne_OnAnotherSeed()
        {
            var t = Tuning(1663); var other = Tuning(1664);
            var ground = new SlopeTerrain { Top = 1.8f, PerMetre = 1.4f };
            try
            {
                string a = StPetersShoreGrowth.Describe(StPetersShoreGrowth.Plan(StraightToe(), ground, Decals(t), t, null));
                string b = StPetersShoreGrowth.Describe(StPetersShoreGrowth.Plan(StraightToe(), ground, Decals(t), t, null));
                string c = StPetersShoreGrowth.Describe(StPetersShoreGrowth.Plan(StraightToe(), ground, Decals(other), other, null));
                Assert.IsNotEmpty(a);
                Assert.AreEqual(a, b, "planned twice, the same patch");
                Assert.AreNotEqual(a, c, "the seed deals the scatter");
            }
            finally { Object.DestroyImmediate(t); Object.DestroyImmediate(other); }
        }

        [Test]
        public void Plan_ChoosesEachKind_ByTheGroundUnderIt_AndStaysSeawardOfTheToe()
        {
            var t = Tuning(7);
            var ground = new SlopeTerrain { Top = 1.8f, PerMetre = 1.4f };
            try
            {
                var sites = StPetersShoreGrowth.Plan(StraightToe(), ground, Decals(t), t, null);
                Assert.Greater(sites.Count, 10);
                foreach (var s in sites)
                {
                    Assert.IsTrue(StPetersShoreGrowth.BandHolds(t, s.Kind, ground.ElevationAt(s.At)), $"{s.Name} on {s.Elevation} m is out of the {s.Kind} band");
                    // A first piece stands seaward of the toe; a satellite may lean back toward it by its own reach.
                    float limit = s.Satellite ? t.SatelliteMetres.y : -t.SeawardMetres.x + 1f / 32f;
                    Assert.LessOrEqual(s.At.y, limit, s.Name + " stands seaward of the toe");
                    Assert.AreEqual(s.At.x * 32f - s.SizeMetres.x * 16f, Mathf.Round(s.At.x * 32f - s.SizeMetres.x * 16f), 1e-3f, s.Name + ": corner on the pixel grid");
                }
                CollectionAssert.IsSubsetOf(new[] { "barnacle", "rockweed", "mussel" }, sites.Select(s => s.Kind).Distinct().ToArray(),
                    "a falling shore takes every band");
                Assert.Greater(sites.Count(s => s.FlipX), 0); Assert.Greater(sites.Count(s => !s.FlipX), 0);
            }
            finally { Object.DestroyImmediate(t); }
        }

        [Test]
        public void Plan_LeavesGroundOutsideEveryBand_Bare_AndHonoursTheClearings()
        {
            var t = Tuning(7);
            try
            {
                Assert.AreEqual(0, StPetersShoreGrowth.Plan(StraightToe(), new SlopeTerrain { Top = 9f, PerMetre = 0f }, Decals(t), t, null).Count,
                    "high dry ground grows none of these");
                Assert.AreEqual(0, StPetersShoreGrowth.Plan(StraightToe(), new SlopeTerrain { Top = -6f, PerMetre = 0f }, Decals(t), t, null).Count,
                    "ground the ebb never bares grows none");
                var turnedAway = StraightToe();
                turnedAway[0].Brow = turnedAway[0].Toe.Select(p => p - new Vector2(0f, 3f)).ToArray();   // the sea is up-screen
                Assert.AreEqual(0, StPetersShoreGrowth.Plan(turnedAway, new SlopeTerrain { Top = -1.8f, PerMetre = -1.4f }, Decals(t), t, null).Count,
                    "the foot of a face turned from the camera lies under its picture and is not dressed");
                var sites = StPetersShoreGrowth.Plan(StraightToe(), new SlopeTerrain { Top = 1.8f, PerMetre = 1.4f }, Decals(t), t, p => p.x > 40f);
                Assert.Greater(sites.Count, 0);
                Assert.IsTrue(sites.All(s => s.At.x > 40f), "a cleared point is never dressed");
            }
            finally { Object.DestroyImmediate(t); }
        }

        // =========================================================================================
        //  the plan, on St Peters
        // =========================================================================================

        [Test]
        public void StPeters_PlannedTwice_IsTheSamePatch_BandedAndNeverARow()
        {
            var inputs = StPetersLayerRefresh.LoadShoreGrowthInputs();
            var first = StPetersLayerRefresh.PlanShoreGrowth(inputs);
            var second = StPetersLayerRefresh.PlanShoreGrowth(StPetersLayerRefresh.LoadShoreGrowthInputs());
            Assert.Greater(first.Count, 0, "the cliff foot is dressed");
            Assert.AreEqual(StPetersShoreGrowth.Describe(first), StPetersShoreGrowth.Describe(second), "planned twice, the same patch");

            foreach (var s in first)
            {
                Assert.IsTrue(StPetersShoreGrowth.BandHolds(inputs.Scatter, s.Kind, s.Elevation), $"{s.Name}: {s.Elevation} m is out of the {s.Kind} band");
                Assert.IsTrue(StPetersShorePlants.IsPlantableShore(s.At), s.Name + " is in a clearing");
            }
            float spacing = inputs.Scatter.MinSpacingMetres;
            for (int i = 0; i < first.Count; i++)
            for (int j = i + 1; j < first.Count; j++)
                Assert.GreaterOrEqual(Vector2.Distance(first[i].At, first[j].At), spacing - 1e-4f, $"{first[i].Name} and {first[j].Name}");

            // Never a row: no three pieces of the same picture and mirror stand evenly spaced on a line.
            const float texel = 1f / 32f;
            int rows = 0;
            foreach (var g in first.GroupBy(s => s.PieceId + (s.FlipX ? "/m" : "")))
            {
                var pts = g.Select(s => s.At).ToList();
                var set = new HashSet<(int, int)>(pts.Select(p => (Mathf.RoundToInt(p.x / texel), Mathf.RoundToInt(p.y / texel))));
                for (int i = 0; i < pts.Count; i++)
                for (int j = 0; j < pts.Count; j++)
                {
                    if (i == j) continue;
                    Vector2 d = pts[j] - pts[i];
                    if (d.magnitude > 4f) continue;      // a row the eye reads is a near one
                    Vector2 next = pts[j] + d;
                    if (set.Contains((Mathf.RoundToInt(next.x / texel), Mathf.RoundToInt(next.y / texel)))) rows++;
                }
            }
            Assert.AreEqual(0, rows, "evenly spaced runs of one picture");
        }

        [Test]
        public void StPeters_Patch_StandsEverySite_UnderTheSea_AndASecondRunChangesNothing()
        {
            var inputs = StPetersLayerRefresh.LoadShoreGrowthInputs();
            var sites = StPetersLayerRefresh.PlanShoreGrowth(inputs);
            string text = File.ReadAllText(StPetersLayerRefresh.ScenePath);
            var material = new StPetersLayerRefresh.ObjRef(10754, "0000000000000000f000000000000000", 0);
            var sprites = StPetersLayerRefresh.ShoreGrowthSprites(inputs);
            var patch = StPetersLayerRefresh.ShoreGrowth(StPetersLayerRefresh.SceneYaml.Parse(text), sites, sprites, material);
            bool applied = text.Contains("m_Name: " + StPetersLayerRefresh.ShoreGrowthRootName + "\n");
            if (!applied)
            {
                Assert.AreEqual(2 + 3 * sites.Count, patch.Ops.Count(o => o.Kind == StPetersLayerRefresh.OpKind.Add));
                Assert.AreEqual(1, patch.Ops.Count(o => o.Kind == StPetersLayerRefresh.OpKind.Edit), "only SceneRoots is edited");
                Assert.AreEqual(0, patch.Ops.Count(o => o.Kind == StPetersLayerRefresh.OpKind.Delete));
            }
            string after = patch.ApplyTo(text);
            StringAssert.Contains("m_SortingOrder: " + SortingBands.UnderHulls + "\n", after);
            var again = StPetersLayerRefresh.ShoreGrowth(StPetersLayerRefresh.SceneYaml.Parse(after),
                StPetersLayerRefresh.PlanShoreGrowth(StPetersLayerRefresh.LoadShoreGrowthInputs()), sprites, material);
            Assert.AreEqual(after, again.ApplyTo(after), "a second run changes nothing");
        }

        // =========================================================================================
        //  the scatter, applied: the committed scene is the plan
        // =========================================================================================

        [Test]
        public void TheCommittedScene_HoldsTheGrowth_SoTheStepPlansNothing()
        {
            string text = File.ReadAllText(StPetersLayerRefresh.ScenePath);
            StringAssert.Contains("m_Name: " + StPetersLayerRefresh.ShoreGrowthRootName + "\n", text, "the growth is applied");
            var inputs = StPetersLayerRefresh.LoadShoreGrowthInputs();
            var sites = StPetersLayerRefresh.PlanShoreGrowth(inputs);
            var patch = StPetersLayerRefresh.ShoreGrowth(StPetersLayerRefresh.SceneYaml.Parse(text), sites,
                StPetersLayerRefresh.ShoreGrowthSprites(inputs), new StPetersLayerRefresh.EditorKeySceneAssets().SpriteMaterial);
            Assert.IsTrue(patch.IsEmpty, "the committed scene is what the step writes: " + patch.Summary());
            var scene = StPetersLayerRefresh.SceneYaml.Parse(text);
            var root = scene.RootNamed(StPetersLayerRefresh.ShoreGrowthRootName);
            Assert.AreEqual(2 + 3 * sites.Count, scene.SubtreeOf(root.FileId).Count, "a root, its transform, and three documents per piece");
            foreach (var s in sites) StringAssert.Contains("  m_Name: " + s.Name + "\n", text);
        }

        // =========================================================================================
        //  the tuning rules: the ground under the picture, and the seed
        // =========================================================================================

        /// <summary>The terrain's soft grounds: sand, dune, the flats and the muds. No growth here lies on any of them.</summary>
        static readonly string[] SoftGrounds = { "Sand", "Marram", "Ripple", "Foreshore", "Silt", "Mud", "Marsh", "Sedge", "Grass", "Lawn", "Dirt", "Path", "None" };

        static ShoreGrowthScatterDef GroundTuning(int seed)
        {
            var t = Tuning(seed);
            var rock = new[] { "Talus", "Ledge" };
            for (int i = 0; i < t.Bands.Length; i++) t.Bands[i].Grounds = rock;
            return t;
        }

        /// <summary>Sand to the west of x = 30, rock (Talus) to the east, with a sand pocket inside the rock.</summary>
        static string SandThenRock(Vector2 p) =>
            p.x < 30f || (p.x > 52f && p.x < 56f) ? "Sand" : "Talus";

        [Test]
        public void Plan_NeverLaysAPictureOnGround_ItsBandForbids_AnywhereUnderThePicture()
        {
            var t = GroundTuning(7);
            var ground = new SlopeTerrain { Top = 1.8f, PerMetre = 1.4f };
            try
            {
                var free = StPetersShoreGrowth.Plan(StraightToe(), ground, Decals(t), t, null);
                Assert.Greater(free.Count(s => s.At.x < 30f), 0, "without the rule the sand is dressed: the test can fail");
                var sites = StPetersShoreGrowth.Plan(StraightToe(), ground, Decals(t), t, null, SandThenRock);
                Assert.Greater(sites.Count, 4, "the rock is dressed");
                foreach (var s in sites)
                {
                    Assert.AreEqual("Talus", s.Ground, s.Name);
                    foreach (Vector2 p in StPetersShoreGrowth.FootprintProbes(s.At, s.SizeMetres, t.GroundCheckInset))
                        Assert.AreEqual("Talus", SandThenRock(p), $"{s.Name}: a corner of its picture lies on sand at {p}");
                }
            }
            finally { Object.DestroyImmediate(t); }
        }

        [Test]
        public void Plan_WithTheGroundRule_IsTheSamePatch_PlannedTwice_AndADifferentOne_OnAnotherSeed()
        {
            var t = GroundTuning(1663); var other = GroundTuning(1664);
            var ground = new SlopeTerrain { Top = 1.8f, PerMetre = 1.4f };
            try
            {
                string a = StPetersShoreGrowth.Describe(StPetersShoreGrowth.Plan(StraightToe(), ground, Decals(t), t, null, SandThenRock));
                string b = StPetersShoreGrowth.Describe(StPetersShoreGrowth.Plan(StraightToe(), ground, Decals(t), t, null, SandThenRock));
                string c = StPetersShoreGrowth.Describe(StPetersShoreGrowth.Plan(StraightToe(), ground, Decals(other), other, null, SandThenRock));
                Assert.IsNotEmpty(a);
                Assert.AreEqual(a, b, "planned twice, the same patch");
                Assert.AreNotEqual(a, c, "the seed deals the scatter");
            }
            finally { Object.DestroyImmediate(t); Object.DestroyImmediate(other); }
        }

        [Test]
        public void StPetersScatter_ZonesTheKindsByTheTide_OnRockOnly_AndKeepsWeedOffItsOwnColour()
        {
            var t = AssetDatabase.LoadAssetAtPath<ShoreGrowthScatterDef>(StPetersLayerRefresh.ShoreGrowthScatterPath);
            var order = new[] { "mussel", "rockweed", "barnacle", "moss" };
            var bands = order.Select(k => t.Bands.Single(b => b.Kind == k)).ToArray();
            for (int i = 1; i < bands.Length; i++)
                Assert.LessOrEqual(bands[i - 1].MaxElevation, bands[i].MinElevation,
                    $"{bands[i - 1].Kind} lies below {bands[i].Kind} and does not overlap it, so a falling toe grows them in order");
            foreach (var b in t.Bands)
            {
                Assert.IsNotNull(b.Grounds, b.Kind); Assert.IsNotEmpty(b.Grounds, b.Kind + " names the rock it lies on");
                foreach (string g in b.Grounds)
                {
                    CollectionAssert.Contains(TerrainSplatBrush.MaterialNames, g, b.Kind + ": a ground the terrain paints");
                    CollectionAssert.DoesNotContain(SoftGrounds, g, b.Kind + " never lies on soft ground");
                }
            }
            foreach (string k in new[] { "rockweed", "mussel" })
                CollectionAssert.DoesNotContain(t.Bands.Single(b => b.Kind == k).Grounds, "Rockweed",
                    k + " is kept off the painted rockweed canopy (an olive frond on olive weed does not read; mussels and rockweed do not share a rock)");
            // Barnacles are a crust on bare rock: never on a painted weed (rockweed or Irish moss), where a pale crust
            // reads as a blotch lying on the weed rather than as part of the rock.
            foreach (string weed in new[] { "Rockweed", "Irishmoss" })
                CollectionAssert.DoesNotContain(t.Bands.Single(b => b.Kind == "barnacle").Grounds, weed, "barnacles lie on bare rock only, not on " + weed);
            Assert.Greater(t.ShorePlantClearanceMetres, 0f, "the growth keeps off the region's own shore plants");
        }

        [Test]
        public void StPeters_NoPieceLiesOnSand_AndNoneOverAShorePlant()
        {
            var inputs = StPetersLayerRefresh.LoadShoreGrowthInputs();
            var sites = StPetersLayerRefresh.PlanShoreGrowth(inputs);
            Assert.Greater(sites.Count, 0);
            foreach (var s in sites)
            {
                foreach (Vector2 p in StPetersShoreGrowth.FootprintProbes(s.At, s.SizeMetres, inputs.Scatter.GroundCheckInset))
                {
                    string g = inputs.Ground(p);
                    CollectionAssert.DoesNotContain(SoftGrounds, g, $"{s.Name}: part of its picture lies on {g} at {p}");
                    Assert.IsTrue(StPetersShoreGrowth.BandAllowsGround(inputs.Scatter, s.Kind, s.Elevation, g), $"{s.Name} on {g}");
                }
                foreach (Vector2 q in inputs.Plants)
                    Assert.GreaterOrEqual(Vector2.Distance(s.At, q), inputs.Scatter.ShorePlantClearanceMetres - 1e-4f, $"{s.Name} over a shore plant at {q}");
            }
            // The tuning's aims. Barnacles are not planted on St Peters: the dressed toes show weed in game at the
            // barnacle band's height, so even the low crust strips read as grey pieces lying on weed. Their band's weight
            // is 0; the pictures and the bare-rock rule stay for a shore with rock to show.
            var crusts = sites.Where(s => s.Kind == "barnacle").ToList();
            Assert.AreEqual(0, crusts.Count, "no barnacles are planted on St Peters");
            // Should a band ever plant them again, they are mostly the crust strip, not the few-shell speck.
            if (crusts.Count > 0)
                Assert.Greater(crusts.Count(s => s.PieceId.EndsWith("_crust")), crusts.Count(s => s.PieceId.EndsWith("_speck")),
                    "barnacles are mostly the crust strip, not the few-shell speck");
            // Rockweed is mostly the large pictures.
            var weed = sites.Where(s => s.Kind == "rockweed").ToList();
            Assert.Greater(weed.Count(s => s.PieceId.EndsWith("_drape") || s.PieceId.EndsWith("_clump")),
                weed.Count(s => s.PieceId.EndsWith("_sprig") || s.PieceId.EndsWith("_tuft")), "rockweed is mostly the large pictures that read");
        }

        [Test]
        public void StPeters_NoPieceStands_UnderACliffFace_AsTheSceneDrawsIt()
        {
            // The growth sorts under the cliff faces, so a site inside a drawn face (brow to the jagged drawn toe, the
            // face blocker's own outline) would be a picture under rock. The faces are read from the scene's live chunks.
            var inputs = StPetersLayerRefresh.LoadShoreGrowthInputs();
            Assert.Greater(inputs.Faces.Count, 100, "too few drawn face pieces read to prove anything");
            var sites = StPetersLayerRefresh.PlanShoreGrowth(inputs);
            Assert.Greater(sites.Count, 0);
            foreach (var s in sites)
                Assert.IsFalse(StPetersLayerRefresh.UnderAFace(inputs.Faces, s.At), $"{s.Name} at {s.At} stands under a drawn cliff face");
        }

        [Test]
        public void UnderAFace_IsInsideThePiece_AndOutsideItsEdge()
        {
            var square = new List<Vector2[]> { new[] { new Vector2(0, 0), new Vector2(2, 0), new Vector2(2, 2), new Vector2(0, 2) } };
            Assert.IsTrue(StPetersLayerRefresh.UnderAFace(square, new Vector2(1, 1)));
            Assert.IsFalse(StPetersLayerRefresh.UnderAFace(square, new Vector2(2.1f, 1)));
            Assert.IsFalse(StPetersLayerRefresh.UnderAFace(square, new Vector2(1, -0.05f)));
        }
    }
}
