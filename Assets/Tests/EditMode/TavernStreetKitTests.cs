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
    /// stable id, the stone walks are cut from the kit's tile in whole stones and are settled on disk, and the apple
    /// tree's season picture falls back to summer where the kit has no picture for a season.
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
            Assert.IsFalse(File.Exists(StPetersTavernStreetKit.SpritePath("appleTreeBlossom")), "the blossom picture waits to be redrawn");
            Assert.IsFalse(File.Exists(StPetersTavernStreetKit.SpritePath("appleTreeBare")), "the bare picture waits to be redrawn");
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
                    Assert.Greater(whole, 4, $"{w.Name}: {stones} stones, {whole} drawn");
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
        public void TheAppleTree_DrawsSummer_InASeasonWithNoPictureOfItsOwn()
        {
            Texture2D a = new Texture2D(2, 2), b = new Texture2D(2, 2);
            var go = new GameObject("apple");
            try
            {
                Sprite summer = Sprite.Create(a, new Rect(0, 0, 2, 2), Vector2.zero), autumn = Sprite.Create(b, new Rect(0, 0, 2, 2), Vector2.zero);
                go.AddComponent<SpriteRenderer>();
                var s = go.AddComponent<SeasonSprite>();
                var by = new Sprite[4];
                by[(int)Season.HighSummer] = summer;
                by[(int)Season.TheTurn] = autumn;
                s.SetPictures(by);
                Assert.AreSame(summer, s.PictureFor(Season.EarlySpring));
                Assert.AreSame(summer, s.PictureFor(Season.HighSummer));
                Assert.AreSame(autumn, s.PictureFor(Season.TheTurn));
                Assert.AreSame(summer, s.PictureFor(Season.HardWinter));
                SeasonSprite.OverrideSeason(Season.TheTurn);
                s.Apply();
                Assert.AreSame(autumn, go.GetComponent<SpriteRenderer>().sprite);
                SeasonSprite.ClearOverride();
            }
            finally
            {
                SeasonSprite.ClearOverride();
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(a);
                Object.DestroyImmediate(b);
            }
        }

        [Test]
        public void TheAppleTreePrefab_HoldsOnlyTheSummerAndAutumnPictures()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StPetersTavernStreetBuilder.Find("apple_tree").PrefabPath);
            var s = prefab.GetComponent<SeasonSprite>();
            Assert.IsNotNull(s, "the apple tree does not change with the seasons");
            Assert.AreEqual(StPetersTavernStreetKit.Def("appleTreeSummer").Sprites[0], s.BySeason[(int)Season.HighSummer]);
            Assert.AreEqual(StPetersTavernStreetKit.Def("appleTreeAutumn").Sprites[0], s.BySeason[(int)Season.TheTurn]);
            Assert.IsNull(s.BySeason[(int)Season.EarlySpring], "spring draws summer until the blossom is redrawn");
            Assert.IsNull(s.BySeason[(int)Season.HardWinter], "winter draws summer, as the island's trees do");
        }
    }
}
