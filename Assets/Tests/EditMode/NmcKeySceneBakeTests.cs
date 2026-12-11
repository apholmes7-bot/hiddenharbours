using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Pins the baked sprites of two Nine Mile Creek key scenes, the town bridge and the Falls, against
    /// the records that own them. The sprites come from <c>docs/art/rigs/nmc-key-scenes-bake/bake.cjs</c>;
    /// each scene's manifest sits beside its sprites. Pixels are read with <c>LoadImage</c> and
    /// <c>GetPixels32</c>: no GPU, nothing written.
    /// </summary>
    public sealed class NmcKeySceneBakeTests
    {
        const string Art = "Assets/_Project/Art/Sprites/NineMileCreek/KeyScenes/";
        const string KitFamily = "NmcSetPieces";
        const string Schema = "hidden-harbours/nmc-key-scene-bake@1";
        const int PixelsPerMetre = 32;

        // The retired outline colour, and the set pieces kit's own keyline (ADR 0031).
        static readonly Color32[] Keylines = { new Color32(0x1a, 0x1c, 0x22, 255), new Color32(0x10, 0x1d, 0x21, 255) };

        static readonly string[] Folders = { "TownBridge", "TheFalls" };

        // Ids are append-only. These are the kit pieces each record owned when its sprites were first baked.
        static readonly string[] FallsIds =
        {
            "structure.nmc_the_falls_water", "structure.nmc_falls_deck", "structure.nmc_falls_deck_landing",
            "prop.nmc_lookout_rail", "prop.nmc_lookout_bench", "prop.nmc_falls_sign",
        };
        // Re-counted from the manifest: the record has 52 kit pieces on 34 sprites. The twelve once held back (the eleven
        // boardwalk runs, the river deck) are drawn to the look rules now, so none is held.
        const int TownBridgePlacements = 52;
        const int TownBridgeSprites = 34;
        const int TownBridgeHeld = 0;
        const string BridgeId = "structure.nmc_route91_bridge";

        [Serializable]
        sealed class Manifest
        {
            public string schema = "";
            public string scene = "";
            public string record = "";
            public string folder = "";
            public int recordPlaced = -1;
            public SpriteRow[] sprites = Array.Empty<SpriteRow>();
            public PlacementRow[] placements = Array.Empty<PlacementRow>();
            public GameplayRow[] gameplay = Array.Empty<GameplayRow>();
            public HeldRow[] held = Array.Empty<HeldRow>();
        }

        [Serializable]
        sealed class HeldRow
        {
            public string sprite = "";
            public string piece = "";
            public string reason = "";
            public string[] ids = Array.Empty<string>();
        }

        [Serializable]
        sealed class SpriteRow
        {
            public string sprite = "";
            public string file = "";
            public string guid = "";
            public string piece = "";
            public int dir;
            public int w;
            public int h;
            public int pivotX;
            public int pivotY;
            public string[] usedBy = Array.Empty<string>();
        }

        [Serializable]
        sealed class PlacementRow
        {
            public string id = "";
            public string sprite = "";
            public string piece = "";
            public float atX;
            public float atY;
            public float z;
            public int dir;
            public string lightsJson = "";
            public string lampKind = "";
            public string lampColour = "";
            public string era = "";
        }

        [Serializable]
        sealed class GameplayRow
        {
            public string sprite = "";
            public string piece = "";
            public string sidecar = "";
            public string walk = "";
            public string layer = "";
        }

        static string Abs(string projectPath) =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", projectPath));

        static Manifest Read(string folder)
        {
            string path = Abs(Art + folder + "/" + folder + ".bake.json");
            Assert.IsTrue(File.Exists(path), "missing bake manifest: " + path);
            Manifest m = JsonUtility.FromJson<Manifest>(File.ReadAllText(path));
            Assert.AreEqual(Schema, m.schema, folder + ": manifest schema");
            Assert.AreEqual(Art + folder, m.folder, folder + ": manifest folder");
            return m;
        }

        static IEnumerable<(Manifest manifest, SpriteRow row)> AllSprites() =>
            Folders.Select(Read).SelectMany(m => m.sprites.Select(s => (m, s)));

        static Color32[] Pixels(string projectPath, out int width, out int height)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.IsTrue(tex.LoadImage(File.ReadAllBytes(Abs(projectPath)), false), projectPath + " must decode");
                width = tex.width;
                height = tex.height;
                return tex.GetPixels32();
            }
            finally { UnityEngine.Object.DestroyImmediate(tex); }
        }

        static bool OnSilhouette(Color32[] px, int w, int h, int x, int y)
        {
            if (px[y * w + x].a == 0) return false;
            if (x == 0 || y == 0 || x == w - 1 || y == h - 1) return true;
            return px[y * w + x - 1].a == 0 || px[y * w + x + 1].a == 0 || px[(y - 1) * w + x].a == 0 || px[(y + 1) * w + x].a == 0;
        }

        [Test]
        public void EveryKitPieceOfTheRecordHasItsPlacementInTheRecordsOrder()
        {
            foreach (string folder in Folders)
            {
                Manifest m = Read(folder);
                KeySceneDef def = AssetDatabase.LoadAssetAtPath<KeySceneDef>(m.record);
                Assert.IsNotNull(def, m.record);
                Assert.AreEqual(def.Id, m.scene, folder + ": the manifest's scene is the record's id");
                var held = new HashSet<string>(m.held.SelectMany(h => h.ids), StringComparer.Ordinal);
                KeyScenePiece[] mine = def.Pieces.Where(p => p.Kit.StartsWith(KitFamily, StringComparison.Ordinal) && !held.Contains(p.Id)).ToArray();
                CollectionAssert.AreEqual(mine.Select(p => p.Id).ToArray(), m.placements.Select(p => p.id).ToArray(),
                    folder + ": one placement per kit piece, in the record's order");
                for (int i = 0; i < mine.Length; i++)
                {
                    PlacementRow row = m.placements[i];
                    Assert.AreEqual(mine[i].Piece, row.piece, row.id + ": kit piece");
                    Assert.AreEqual(mine[i].At.x, row.atX, 1e-4f, row.id + ": x");
                    Assert.AreEqual(mine[i].At.y, row.atY, 1e-4f, row.id + ": y");
                    Assert.AreEqual(mine[i].Dir, row.dir, row.id + ": facing");
                    SpriteRow sprite = m.sprites.SingleOrDefault(s => s.sprite == row.sprite);
                    Assert.IsNotNull(sprite, row.id + ": names a sprite the manifest has");
                    CollectionAssert.Contains(sprite.usedBy, row.id, row.sprite + " names the placement back");
                    Assert.AreEqual(row.piece, sprite.piece, row.id + ": the sprite is of the same kit piece");
                    Assert.AreEqual(row.dir, sprite.dir, row.id + ": the sprite is of the same facing");
                }
            }
        }

        [Test]
        public void TheIdsAreTheOnesFirstBaked()
        {
            Manifest falls = Read("TheFalls"), bridge = Read("TownBridge");
            Assert.AreEqual("keyscene.nmc_the_falls", falls.scene);
            Assert.AreEqual("keyscene.nmc_town_bridge", bridge.scene);
            CollectionAssert.AreEqual(FallsIds, falls.placements.Select(p => p.id).ToArray());
            Assert.AreEqual(FallsIds.Length, falls.sprites.Length);
            Assert.AreEqual(TownBridgePlacements, bridge.placements.Length);
            Assert.AreEqual(TownBridgeSprites, bridge.sprites.Length);
            Assert.AreEqual(TownBridgeHeld, bridge.held.Length);
            Assert.AreEqual(0, falls.held.Length);
            foreach (HeldRow h in bridge.held)
            {
                Assert.IsNotEmpty(h.reason, h.sprite + ": a held picture says why");
                Assert.IsFalse(File.Exists(Abs(Art + "TownBridge/" + h.sprite + ".png")), h.sprite + ": a held picture is not in the game");
                foreach (string id in h.ids) Assert.IsFalse(bridge.placements.Any(p => p.id == id), id + ": a held row has no placement");
            }
            Assert.AreEqual(BridgeId, bridge.placements[0].id);
            foreach (Manifest m in new[] { falls, bridge })
            {
                CollectionAssert.AllItemsAreUnique(m.placements.Select(p => p.id).ToArray());
                CollectionAssert.AllItemsAreUnique(m.sprites.Select(s => s.sprite).ToArray());
                foreach (PlacementRow p in m.placements)
                    StringAssert.IsMatch("^(structure|prop)\\.nmc_[a-z0-9_]+$", p.id);
            }
            CollectionAssert.AllItemsAreUnique(falls.sprites.Concat(bridge.sprites).Select(s => s.guid).ToArray());
        }

        [Test]
        public void EverySpriteLiesInsideItsPngAndKeepsItsGroundPoint()
        {
            foreach ((Manifest m, SpriteRow row) in AllSprites())
            {
                string path = m.folder + "/" + row.file;
                Pixels(path, out int w, out int h);
                Assert.AreEqual(row.w, w, path + ": width");
                Assert.AreEqual(row.h, h, path + ": height");
                Assert.IsTrue(File.Exists(Abs(path + ".meta")), path + ": meta");
                Assert.AreEqual(row.guid, AssetDatabase.AssetPathToGUID(path), path + ": guid");

                Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
                Assert.AreEqual(1, sprites.Length, path + ": one sprite");
                Sprite sprite = sprites[0];
                Assert.AreEqual(row.sprite, sprite.name, path + ": sprite name");
                Assert.AreEqual((float)PixelsPerMetre, sprite.pixelsPerUnit, 1e-4f, path + ": pixels per unit");
                Rect r = sprite.rect;
                Assert.IsTrue(r.xMin >= 0f && r.yMin >= 0f && r.xMax <= w && r.yMax <= h, path + ": rect inside the PNG");
                Assert.AreEqual(w, r.width, 1e-3f, path + ": rect width");
                Assert.AreEqual(h, r.height, 1e-3f, path + ": rect height");
                // The manifest counts the pivot from the top-left; Unity counts it from the bottom-left.
                Assert.AreEqual(row.pivotX, sprite.pivot.x, 0.01f, path + ": pivot x");
                Assert.AreEqual(row.h - row.pivotY, sprite.pivot.y, 0.01f, path + ": pivot y");
            }
        }

        [Test]
        public void EverySpriteImportsAtThirtyTwoPixelsAMetrePointFilteredUncompressedWithoutMips()
        {
            foreach ((Manifest m, SpriteRow row) in AllSprites())
            {
                string path = m.folder + "/" + row.file;
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.IsNotNull(importer, path + ": a texture importer");
                Assert.AreEqual(TextureImporterType.Sprite, importer.textureType, path + ": sprite");
                Assert.AreEqual((float)PixelsPerMetre, importer.spritePixelsPerUnit, 1e-4f, path + ": pixels per unit");
                Assert.AreEqual(FilterMode.Point, importer.filterMode, path + ": point filter");
                Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression, path + ": no compression");
                Assert.IsFalse(importer.mipmapEnabled, path + ": no mipmaps");
                Assert.IsTrue(importer.alphaIsTransparency, path + ": alpha is transparency");
                Assert.AreEqual(TextureImporterNPOTScale.None, importer.npotScale, path + ": no power-of-two rescale");
                foreach (string target in new[] { "Standalone", "iOS" })
                {
                    TextureImporterPlatformSettings platform = importer.GetPlatformTextureSettings(target);
                    Assert.IsFalse(platform.overridden && platform.textureCompression != TextureImporterCompression.Uncompressed,
                        path + ": " + target + " keeps it uncompressed");
                }
            }
        }

        [Test]
        public void NoSpriteHasAnOutlineColourOnItsSilhouetteOrASoftEdge()
        {
            foreach ((Manifest m, SpriteRow row) in AllSprites())
            {
                string path = m.folder + "/" + row.file;
                Color32[] px = Pixels(path, out int w, out int h);
                int opaque = 0;
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color32 c = px[y * w + x];
                    if (c.a != 0 && c.a != 255) Assert.Fail(path + ": soft alpha at " + x + "," + y);
                    if (c.a == 0) continue;
                    opaque++;
                    if (!OnSilhouette(px, w, h, x, y)) continue;
                    foreach (Color32 k in Keylines)
                        if (c.r == k.r && c.g == k.g && c.b == k.b)
                            Assert.Fail(path + ": outline colour on the silhouette at " + x + "," + y);
                }
                Assert.Greater(opaque, 0, path + ": draws something");
            }
        }

        [Test]
        public void EverySpriteNamesItsKitSidecar()
        {
            foreach (string folder in Folders)
            {
                Manifest m = Read(folder);
                Assert.AreEqual(m.sprites.Length, m.gameplay.Length, folder + ": one gameplay block per sprite");
                for (int i = 0; i < m.sprites.Length; i++)
                {
                    GameplayRow g = m.gameplay[i];
                    Assert.AreEqual(m.sprites[i].sprite, g.sprite);
                    Assert.AreEqual(m.sprites[i].piece, g.piece);
                    Assert.IsTrue(File.Exists(Abs(g.sidecar)), g.sidecar);
                    StringAssert.EndsWith("/" + g.piece + ".gameplay.json", g.sidecar);
                    Assert.IsNotEmpty(g.walk, g.sprite + ": walk");
                    Assert.IsNotEmpty(g.layer, g.sprite + ": layer");
                }
            }
        }

        [Test]
        public void TheBridgeIsSquareToItsRoadAndItsDeckIsTheWalkSurface()
        {
            Manifest m = Read("TownBridge");
            PlacementRow bridge = m.placements.Single(p => p.id == BridgeId);
            Assert.AreEqual("routeBridge", bridge.piece);
            Assert.AreEqual(0, bridge.dir % 2, "a quarter-turn facing: the deck runs with the map's axes");
            Assert.AreEqual("deck", m.gameplay.Single(g => g.piece == "routeBridge").walk);
        }

        [Test]
        public void TheFallsSpriteIsRockWithNoWaterInIt()
        {
            Manifest m = Read("TheFalls");
            SpriteRow row = m.sprites.Single(s => s.piece == "cascade");
            string path = m.folder + "/" + row.file;
            Color32[] px = Pixels(path, out int w, out int h);
            // The Falls are red sandstone; the kit's white water and river lip are blue-grey. The game draws the water.
            for (int i = 0; i < px.Length; i++)
                if (px[i].a != 0 && px[i].r <= px[i].b)
                    Assert.Fail(path + ": a water-coloured pixel at " + (i % w) + "," + (i / w));
            Assert.AreEqual(row.w * row.h, px.Length, path + ": pixel count");
        }

        [Test]
        public void TheBakeOptsIntoTheKitsFlatTonePassOnMapsAsFineAsTheArtGrid()
        {
            // Flat stepped tones: the stray-pixel fix lives in the kit's own light, not in a step after the bake. The pass is
            // opt-in, so the wharf's and the landing's sheets (lit in the light pass's own flat mode) do not move.
            string kit = File.ReadAllText(Abs("docs/art/rigs/nmc-set-pieces-kit/nmcSetPieces.js"));
            var maps = System.Text.RegularExpressions.Regex.Match(kit, @"FLAT = \{ aoRes: (\d+), sunRes: (\d+),");
            Assert.IsTrue(maps.Success, "the kit names its light map sizes in FLAT");
            Assert.GreaterOrEqual(int.Parse(maps.Groups[1].Value), PixelsPerMetre, "sky map texels a metre");
            Assert.GreaterOrEqual(int.Parse(maps.Groups[2].Value), PixelsPerMetre, "sun map texels a metre");
            StringAssert.Contains("if (!o.outline && o.flatPass) flat(fr, px);", kit, "the light ends with the flat pass when asked");
            StringAssert.Contains("fr.flatLight = !(o && (o.flat === false || o.flatPass));", kit, "every other frame keeps the light's flat mode");
            StringAssert.Contains("flatPass: true", File.ReadAllText(Abs("docs/art/rigs/nmc-key-scenes-bake/bake.cjs")), "the bake asks for the pass");
            Assert.IsFalse(File.Exists(Abs("docs/art/rigs/nmc-key-scenes-bake/look.cjs")), "no second look pass after the bake");
        }

        [Test]
        public void EveryLitPlacementCarriesItsLampKindColourAndEra()
        {
            // The game lights each lamp; the art supplies the data and paints no light.
            string[] kinds = { "sodium", "incandescent", "fluorescent", "mercury", "neon", "navigation" };
            string[] eras = { "rustic", "mid", "contemporary" };
            foreach (string folder in Folders)
                foreach (PlacementRow p in Read(folder).placements)
                {
                    if (string.IsNullOrEmpty(p.lightsJson))
                    {
                        Assert.IsEmpty(p.lampKind, p.id + ": no lights, no lamp kind");
                        continue;
                    }
                    CollectionAssert.Contains(kinds, p.lampKind, p.id + ": lamp kind");
                    CollectionAssert.Contains(eras, p.era, p.id + ": era");
                    Assert.IsTrue(System.Text.RegularExpressions.Regex.IsMatch(p.lampColour, "^#[0-9a-f]{6}$"), p.id + ": lamp colour is a hex colour");
                }
        }

        [Test]
        public void TheRecordsWereBakedUnplaced_AndArePlacedOnlyWhereTheSceneStepStoodTheirRoot()
        {
            string scene = File.ReadAllText("Assets/_Project/Scenes/NineMileCreek.unity");
            foreach (string folder in Folders)
            {
                Manifest m = Read(folder);
                KeySceneDef def = AssetDatabase.LoadAssetAtPath<KeySceneDef>(m.record);
                Assert.AreEqual(0, m.recordPlaced, folder + ": the bake drew its pictures against an unplaced record");
                string root = "m_Name: NmcKeyScene_" + def.Id.Substring("keyscene.".Length) + "\n";
                Assert.AreEqual(def.Placed, scene.Replace("\r\n", "\n").Contains(root),
                    folder + ": the record says placed exactly when the key-scene step's root stands in the scene");
            }
        }
    }
}
