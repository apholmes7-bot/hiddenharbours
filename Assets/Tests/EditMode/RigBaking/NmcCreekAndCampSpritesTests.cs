using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.RigBaking
{
    /// <summary>
    /// The baked sprites of two Nine Mile Creek key scenes, the north creek and the campground, held to their
    /// manifests (<c>NmcNorthCreek.sprites.json</c>, <c>NmcCampground.sprites.json</c>, written by
    /// <c>docs/art/rigs/north-creek-bake/bake.cjs</c> and <c>docs/art/rigs/campground/bake.cjs</c>): every record
    /// piece has a sprite or a stated reason it is baked elsewhere, every sprite is a PNG of the manifest's size with
    /// a rect inside it, every kind has its gameplay sidecar, no silhouette edge carries the retired outline colour,
    /// and the piece ids are the ones the records held when the art was baked. File reads only: no rig host.
    /// The node checks beside the kits re-render every picture; this fixture is the engine-side guard.
    /// </summary>
    public class NmcCreekAndCampSpritesTests
    {
        const string Sprites = "Assets/_Project/Art/Sprites/NineMileCreek/";
        const string Records = "Assets/_Project/Data/KeyScenes/";
        const string Rigs = "docs/art/rigs/";
        const int MaxSide = 2048;                      // the .meta's maxTextureSize: a larger picture is scaled on import

        // The retired keyline (ADR 0031) and the light pass's own keyline colour.
        static readonly Color32 OldOutline = new Color32(0x1a, 0x1c, 0x22, 255);
        static readonly Color32 PassKeyline = new Color32(0x10, 0x1d, 0x21, 255);

        static readonly (string Scene, string Folder, string Manifest, string Record, string Gameplay, int Pieces, int SpriteCount, string IdsSha256)[] Scenes =
        {
            ("keyscene.nmc_north_creek", "NorthCreek/", "NmcNorthCreek.sprites.json", "KeyScene_nmc_north_creek.asset",
                "north-creek-bake/gameplay/", 53, 42, "2d4616ff484114b8b9d79a542ccd196d5144ef68d4c2ed75e089d84d05fb28e9"),
            ("keyscene.nmc_campground", "Campground/", "NmcCampground.sprites.json", "KeyScene_nmc_campground.asset",
                "campground/gameplay/", 178, 85, "1f34d5fada411bc358c658886a29fb15fa705243a6c4aca812e4e59c9f39fbfd"),
        };

        [Serializable] class SpriteRow { public string sprite; public string file; public string kit; public string piece; public int dir; public int w; public int h; public int[] pivotPx; public string glow; public string[] ids; }
        [Serializable] class PlacementRow { public string id; public string sprite; public string piece; }
        [Serializable] class ElsewhereRow { public string id; public string piece; public string why; }
        [Serializable] class ManifestFile { public string schema; public string scene; public string folder; public SpriteRow[] sprites; public PlacementRow[] placements; public ElsewhereRow[] notBakedHere; }

        static ManifestFile Load((string Scene, string Folder, string Manifest, string Record, string Gameplay, int Pieces, int SpriteCount, string IdsSha256) s)
        {
            string path = Sprites + s.Folder + s.Manifest;
            Assert.That(File.Exists(path), Is.True, path + " is missing: run the scene's bake.cjs");
            var m = JsonUtility.FromJson<ManifestFile>(File.ReadAllText(path, Encoding.UTF8));
            Assert.That(m, Is.Not.Null, path + " does not parse");
            Assert.That(m.scene, Is.EqualTo(s.Scene), path + " scene");
            return m;
        }

        static string[] RecordIds(string record)
        {
            string text = File.ReadAllText(Records + record, Encoding.UTF8).Replace("\r\n", "\n");
            return Regex.Matches(text, @"^  - Id: (\S+)$", RegexOptions.Multiline).Cast<Match>().Select(x => x.Groups[1].Value).ToArray();
        }

        static Texture2D LoadPng(string path)
        {
            Assert.That(File.Exists(path), Is.True, "art missing: " + path);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Assert.That(tex.LoadImage(File.ReadAllBytes(path)), Is.True, "not a decodable PNG (an LFS pointer?): " + path);
            return tex;
        }

        static int MetaInt(string meta, string key)
        {
            var m = Regex.Match(meta, @"^\s+" + key + @": (\d+)\s*$", RegexOptions.Multiline);
            Assert.That(m.Success, Is.True, "the .meta has no " + key);
            return int.Parse(m.Groups[1].Value);
        }

        [Test]
        public void EveryRecordPieceHasASpriteOrAReason_AndTheIdsAreTheBakedOnes()
        {
            foreach (var s in Scenes)
            {
                var m = Load(s);
                string[] record = RecordIds(s.Record);
                Assert.That(record.Length, Is.EqualTo(s.Pieces), s.Scene + " piece count");
                Assert.That(record.Distinct().Count(), Is.EqualTo(record.Length), s.Scene + " has a repeated piece id");
                var covered = m.placements.Select(p => p.id).Concat(m.notBakedHere.Select(p => p.id)).ToArray();
                Assert.That(covered, Is.EquivalentTo(record), s.Scene + ": the manifest and the record name different pieces");
                foreach (var e in m.notBakedHere)
                    Assert.That(string.IsNullOrEmpty(e.why), Is.False, e.id + " is not baked here and gives no reason");
                string joined = string.Join("\n", record.OrderBy(x => x, StringComparer.Ordinal));
                using (var sha = SHA256.Create())
                {
                    string hex = string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(joined)).Select(b => b.ToString("x2")));
                    Assert.That(hex, Is.EqualTo(s.IdsSha256), s.Scene + ": a piece id was added, renamed or removed; ids are append-only, re-bake and re-pin");
                }
                var names = new HashSet<string>(m.sprites.Select(x => x.sprite));
                Assert.That(names.Count, Is.EqualTo(m.sprites.Length), s.Scene + " has two sprites of one name");
                Assert.That(m.sprites.Length, Is.EqualTo(s.SpriteCount), s.Scene + " sprite count");
                foreach (var p in m.placements)
                    Assert.That(names.Contains(p.sprite), Is.True, p.id + " names a sprite the manifest does not hold: " + p.sprite);
            }
        }

        [Test]
        public void EverySpriteIsAPngOfItsManifestSize_WithItsRectInsideIt()
        {
            foreach (var s in Scenes)
            {
                var m = Load(s);
                foreach (var row in m.sprites)
                {
                    var files = new List<string> { row.file };
                    if (!string.IsNullOrEmpty(row.glow)) files.Add(row.glow);
                    foreach (string file in files)
                    {
                        string path = Sprites + s.Folder + file;
                        var tex = LoadPng(path);
                        try
                        {
                            Assert.That(tex.width, Is.EqualTo(row.w), file + " width");
                            Assert.That(tex.height, Is.EqualTo(row.h), file + " height");
                            Assert.That(Mathf.Max(tex.width, tex.height), Is.LessThanOrEqualTo(MaxSide), file + " would be scaled on import");
                            Assert.That(File.Exists(path + ".meta"), Is.True, file + " has no .meta");
                            string meta = File.ReadAllText(path + ".meta");
                            Assert.That(MetaInt(meta, "width"), Is.LessThanOrEqualTo(tex.width), file + ": the sprite rect is wider than the PNG");
                            Assert.That(MetaInt(meta, "height"), Is.LessThanOrEqualTo(tex.height), file + ": the sprite rect is taller than the PNG");
                            Assert.That(MetaInt(meta, "spritePixelsToUnits"), Is.EqualTo(32), file + " is not 32 px a unit");
                            Assert.That(MetaInt(meta, "filterMode"), Is.EqualTo(0), file + " is not point filtered");
                        }
                        finally { UnityEngine.Object.DestroyImmediate(tex); }
                    }
                }
            }
        }

        [Test]
        public void NoSilhouetteEdgePixelIsTheOldOutlineColour()
        {
            foreach (var s in Scenes)
            {
                var m = Load(s);
                foreach (var row in m.sprites)
                {
                    var tex = LoadPng(Sprites + s.Folder + row.file);
                    try
                    {
                        int w = tex.width, h = tex.height;
                        Color32[] px = tex.GetPixels32();
                        int opaque = 0;
                        for (int y = 0; y < h; y++)
                            for (int x = 0; x < w; x++)
                            {
                                Color32 c = px[y * w + x];
                                if (c.a == 0) continue;
                                opaque++;
                                bool edge = x == 0 || y == 0 || x == w - 1 || y == h - 1 ||
                                            px[y * w + x - 1].a == 0 || px[y * w + x + 1].a == 0 ||
                                            px[(y - 1) * w + x].a == 0 || px[(y + 1) * w + x].a == 0;
                                if (!edge) continue;
                                bool old = (c.r == OldOutline.r && c.g == OldOutline.g && c.b == OldOutline.b) ||
                                           (c.r == PassKeyline.r && c.g == PassKeyline.g && c.b == PassKeyline.b);
                                Assert.That(old, Is.False, row.file + " has an outline-coloured pixel on its silhouette at " + x + "," + y);
                            }
                        Assert.That(opaque, Is.GreaterThan(0), row.file + " is empty");
                    }
                    finally { UnityEngine.Object.DestroyImmediate(tex); }
                }
            }
        }

        [Test]
        public void EveryKindHasItsGameplaySidecar_NamingEachOfItsSprites()
        {
            foreach (var s in Scenes)
            {
                var m = Load(s);
                foreach (var row in m.sprites)
                {
                    if (row.kit.StartsWith("NmcSetPieces", StringComparison.Ordinal))
                    {
                        string kitSide = Rigs + "nmc-set-pieces-kit/gameplay/" + row.piece + ".gameplay.json";
                        Assert.That(File.Exists(kitSide), Is.True, row.piece + " has no sidecar in the set pieces kit");
                        continue;
                    }
                    if (row.kit.Contains("CamperIso"))
                    {
                        Assert.That(Directory.GetFiles(Rigs + "gameplay/dwellings/", "camperIsoRig.*.gameplay.json").Length, Is.GreaterThan(0), "the camper kit's sidecars are gone");
                        continue;
                    }
                    string side = Rigs + s.Gameplay + row.piece + ".gameplay.json";
                    Assert.That(File.Exists(side), Is.True, row.piece + " has no gameplay sidecar: " + side);
                    Assert.That(File.ReadAllText(side, Encoding.UTF8), Does.Contain("\"" + row.sprite + "\""), side + " does not cover " + row.sprite);
                }
            }
        }

        [Test]
        public void EveryResidenceHasAGlowSprite_SoItsWindowsCanLight()
        {
            var homes = new[] { "creekHouse", "boxCamper", "fifthWheel", "popup" };
            int seen = 0;
            foreach (var s in Scenes)
                foreach (var row in Load(s).sprites.Where(r => homes.Contains(r.piece)))
                {
                    seen++;
                    Assert.That(string.IsNullOrEmpty(row.glow), Is.False, row.sprite + " is a residence without a glow sprite");
                }
            Assert.That(seen, Is.GreaterThanOrEqualTo(8 + 10), "the houses and campers are not all baked");
        }

        [Test]
        public void BothScenesArePlaced_EveryBakedRowStands()
        {
            foreach (var s in Scenes)
            {
                string text = File.ReadAllText(Records + s.Record, Encoding.UTF8).Replace("\r\n", "\n");
                Assert.That(Regex.IsMatch(text, @"^  Placed: 1$", RegexOptions.Multiline), Is.True,
                    s.Scene + " is not turned on: the key scene pieces step (21) places it from its record");
                Match list = Regex.Match(text, @"^  PlacementIds:\n((?:  - [^\n]+\n?)*)", RegexOptions.Multiline);
                Assert.That(list.Success, Is.True, s.Scene + " has no PlacementIds: apply the key scene pieces step");
                string[] placed = Regex.Matches(list.Groups[1].Value, @"^  - (\S+)$", RegexOptions.Multiline).Cast<Match>().Select(x => x.Groups[1].Value).ToArray();
                ManifestFile m = Load(s);
                Assert.That(placed, Is.EquivalentTo(m.placements.Select(p => p.id)),
                    s.Scene + ": the placed rows are not the baked rows (re-apply the key scene pieces step)");
            }
        }
    }
}
