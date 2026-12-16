using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The tavern street kit (stage 3): its pictures are imported as the kit's sidecars say, each has one Def with a
    /// stable id, and the stone walks are cut from the kit's tile in whole stones and are settled on disk. The street's
    /// apple is the pass-6 tree, standing on its trunk; the kit's own apple is gone.
    /// </summary>
    public class TavernStreetKitTests
    {
        [Test]
        public void EveryUsedPicture_IsImportedPointAt32_WithOneDef()
        {
            foreach (var (family, stems) in StPetersTavernStreetKit.Used)
                foreach (string stem in stems)
                {
                    var ti = (TextureImporter)AssetImporter.GetAtPath(StPetersTavernStreetKit.SpritePath(stem));
                    Assert.IsNotNull(ti, stem);
                    Assert.AreEqual(FilterMode.Point, ti.filterMode, stem);
                    Assert.AreEqual(32f, ti.spritePixelsPerUnit, stem);
                    Assert.IsFalse(ti.mipmapEnabled, stem);
                    Assert.AreEqual(TextureImporterCompression.Uncompressed, ti.textureCompression, stem);
                    PropPieceDef def = StPetersTavernStreetKit.Def(stem);
                    Assert.AreEqual(StPetersTavernStreetKit.IdOf(stem), def.Id, stem);
                    Assert.AreEqual(AssetDatabase.LoadAssetAtPath<Sprite>(StPetersTavernStreetKit.SpritePath(stem)), def.Sprites.Single(), stem);
                    StringAssert.IsMatch("^proppiece\\.tavern_street_[a-z0-9_]+$", def.Id);
                }
        }

        [Test]
        public void TheWalks_AreSettledOnDisk_AndCutInWholeStones()
        {
            foreach (StPetersTavernStreetKit.Walk w in StPetersTavernStreetKit.Walks)
            {
                StPetersTavernStreetKit.Cut cut = StPetersTavernStreetKit.CutPixels(w);
                var onDisk = new Texture2D(2, 2);
                try
                {
                    Assert.IsTrue(onDisk.LoadImage(File.ReadAllBytes(StPetersTavernStreetKit.SpritePath(w.Stem))), w.Name);
                    Assert.AreEqual(cut.W, onDisk.width, w.Name);
                    Assert.AreEqual(cut.H, onDisk.height, w.Name);
                    Color32[] disk = onDisk.GetPixels32();
                    for (int i = 0; i < disk.Length; i++)
                        Assert.AreEqual(cut.Pixels[i].a > 0, disk[i].a > 0, $"{w.Name}: the picture on disk is not today's cut (re-run the builder)");
                }
                finally { Object.DestroyImmediate(onDisk); }

                // Whole stones: a stone of the tile lying wholly inside the cut is drawn all (bar a lone pixel) or not at all.
                var keep = new Texture2D(2, 2);
                try
                {
                    Assert.IsTrue(keep.LoadImage(File.ReadAllBytes($"{StPetersTavernStreetKit.KitFolder}/sprites/{w.Tile}_keep.png")));
                    int size = keep.width;
                    Color32[] k = keep.GetPixels32();
                    int Rank(int x, int y) => k[(((cut.Y0 + y) % size + size) % size) * size + (((cut.X0 + x) % size + size) % size)].r;
                    var seen = new bool[cut.W * cut.H];
                    int stones = 0, whole = 0, none = 0;
                    for (int y = 0; y < cut.H; y++)
                    for (int x = 0; x < cut.W; x++)
                    {
                        if (seen[y * cut.W + x] || Rank(x, y) < 64) continue;
                        int r = Rank(x, y), count = 0, kept = 0;
                        bool touchesEdge = false;
                        var stack = new Stack<(int, int)>();
                        stack.Push((x, y)); seen[y * cut.W + x] = true;
                        while (stack.Count > 0)
                        {
                            var (cx, cy) = stack.Pop();
                            count++;
                            if (cut.Pixels[cy * cut.W + cx].a > 0) kept++;
                            if (cx == 0 || cy == 0 || cx == cut.W - 1 || cy == cut.H - 1) touchesEdge = true;
                            foreach (var (nx, ny) in new[] { (cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1) })
                            {
                                if (nx < 0 || ny < 0 || nx >= cut.W || ny >= cut.H || seen[ny * cut.W + nx] || Rank(nx, ny) != r) continue;
                                seen[ny * cut.W + nx] = true;
                                stack.Push((nx, ny));
                            }
                        }
                        if (touchesEdge) continue;
                        stones++;
                        if (kept == 0) none++;
                        else if (kept >= count - 2) whole++;
                        else Assert.Fail($"{w.Name}: a stone of {count} px at ({x}, {y}) is cut ({kept} kept)");
                    }
                    Assert.Greater(whole, 10,$"{w.Name}: {stones} stones, {whole} drawn");
                    Assert.Greater(none, 0, $"{w.Name}: no stone dropped at the edge");
                    // It stops at the road's near edge: no texel lies further into the road than the tuck and half a
                    // stone (round 2: the tavern's crossed the whole road).
                    float ppu = StPetersTavernStreetKit.PixelsPerUnit;
                    for (int y = 0; y < cut.H; y++)
                    for (int x = 0; x < cut.W; x++)
                    {
                        if (cut.Pixels[y * cut.W + x].a == 0) continue;
                        var at = new Vector2((cut.X0 + x + 0.5f) / ppu, (cut.Y0 + y + 0.5f) / ppu);
                        Assert.GreaterOrEqual(StPetersTavernStreetKit.RoadSide(w, at), -(StPetersTavernStreetKit.WalkTuckMetres + 0.3f),
                            $"{w.Name}: a stone at {at} lies out in the road");
                    }
                }
                finally { Object.DestroyImmediate(keep); }
            }
        }

        [Test]
        public void TheOldApple_IsThePass6Tree_StandingOnItsTrunk()
        {
            StPetersTavernStreetBuilder.Piece p = StPetersTavernStreetBuilder.Find("old_apple");
            Assert.AreEqual(StPetersTavernStreetBuilder.PieceKind.Tree6, p.Kind);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(p.PrefabPath);
            Assert.IsNotNull(prefab, p.PrefabPath);
            var tree = prefab.GetComponent<TreeStateRenderer>();
            Assert.IsNotNull(tree, "the apple is not drawn by the season driver");
            Assert.AreEqual("tree.apple_tree", tree.Species.Id);
            Assert.AreEqual(p.Cell, tree.Variant, "the open, crooked variant");
            CollectionAssert.AreEqual(tree.Species.Shapes, tree.Shapes.Select(s => s.Shape));
            foreach (TreeStateRenderer.ShapeSheets s in tree.Shapes)
            {
                Assert.IsNotNull(s.Sprite, s.Shape);
                Assert.IsNotNull(s.Form, s.Shape);
                Assert.IsNotNull(s.Normal, s.Shape);
                Assert.IsNotNull(s.Shadow, s.Shape);
                StringAssert.EndsWith("_v" + p.Cell, s.Sprite.name, s.Shape);
                // the lowest leaf mass, read from the form sheet as the grove plate reads it; bare has no leaf, so 0
                if (s.Shape == "bare") Assert.AreEqual(0f, s.LowestMassTrueM, "bare: no leaf mass");
                else Assert.Greater(s.LowestMassTrueM, 0f, s.Shape + ": the lowest leaf mass");
            }
            Assert.IsNotNull(tree.Ramps, "no ramp table");
            Assert.AreEqual(28, tree.Ramps.width, "seven ramp columns: the six and the fruit");
            Assert.AreEqual(HiddenHarbours.Art.Editor.TreeKit6Catalog.MaterialPath,
                            AssetDatabase.GetAssetPath(prefab.GetComponent<SpriteRenderer>().sharedMaterial));
            Assert.IsNull(prefab.GetComponent<TreeTrunkAnchor>(), "the stepped shader reads the anchor from its own block");
            Collider2D[] solid = prefab.GetComponentsInChildren<Collider2D>(true);
            Assert.AreEqual(1, solid.Length, "the trunk is the only solid part");
            var trunk = solid[0] as CircleCollider2D;
            Assert.IsNotNull(trunk, "the trunk is a circle");
            Assert.AreEqual(tree.Species.Stage("mature").TrunkRadiusM, trunk.radius, 1e-6f);
            Assert.AreEqual(Vector2.zero, trunk.offset, "the trunk stands at the foot");
            var shadow = prefab.GetComponent<SpriteShadow>();
            Assert.IsNotNull(shadow, "every St Peters tree casts");
            Assert.IsFalse(shadow.CastsGroundContact, "trees throw no round pool");
            Assert.IsTrue(shadow.CastsTrunkFoot, "the trunk-foot shade meets the ground");
        }

        [Test]
        public void TheKitsApple_IsGone()
        {
            foreach (string stem in new[] { "appleTreeSummer", "appleTreeAutumn", "appleTreeBlossom", "appleTreeBare" })
            {
                Assert.IsFalse(File.Exists(StPetersTavernStreetKit.SpritePath(stem)), stem + ": the street's apple is the pass-6 tree");
                Assert.IsFalse(File.Exists($"{StPetersTavernStreetKit.DefFolder}/PropPiece_TavernStreet_{stem}.asset"), stem);
                Assert.IsFalse(File.Exists($"{StPetersTavernStreetKit.KitFolder}/sprites/TavernStreet_{stem}.png"), stem + " is still in the kit");
            }
            Assert.IsFalse(File.Exists($"{StPetersTavernStreetKit.KitFolder}/gameplay/appleTree.gameplay.json"), "the kit's apple sidecar");
            Assert.IsFalse(StPetersTavernStreetKit.Used.Any(u => u.Family == "appleTree"));
            Assert.IsFalse(StPetersTavernStreetBuilder.Pieces.Any(x => x.Name == "apple_tree"));
        }
    }
}
