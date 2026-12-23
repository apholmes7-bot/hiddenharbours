using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.RigBaking
{
    /// <summary>
    /// The Cumberland north beach's and the marina point's Group D pictures, as baked by <c>docs/art/rigs/cmb-shore-kit/bake.cjs</c>
    /// from the north beach's key scene record and the marina's (its point's ledges and bank only). Every pinned row is a row of
    /// one of the two records, its id unchanged; every row of the north beach is drawn here, and the CANTEEN board is drawn on the
    /// canteen. Each picture is the pinned PNG with its pivot inside it, at 32 px a metre, point filtered and uncompressed. Each
    /// piece has its gameplay sidecar; the canteen and the two change huts have their night pictures (<c>_glow</c>, window glass
    /// only), are drawn facing the camera, and nothing else glows. The one board carries plain working words. The umbrellas and
    /// the towels come in two colourways. No silhouette edge carries a retired outline colour, and no pixel is half-transparent or
    /// a scattered dot. The pins are the plain tables under <c>cmb-shore-kit/pins/</c>, written by the bake. File reads and one
    /// image decode per picture: no rig host. <c>cmb-shore-kit/checks/check-kit.cjs</c> holds the same pins (and draws every
    /// picture again) where the PNGs are LFS pointers.
    /// </summary>
    public class CumberlandShoreBakeTests
    {
        const string Kit = "docs/art/rigs/cmb-shore-kit/";
        const string Art = "Assets/_Project/Art/Sprites/Cumberland/Shore/";
        const string Beach = "Assets/_Project/Data/KeyScenes/KeyScene_cmb_north_beach.asset";
        const string Marina = "Assets/_Project/Data/KeyScenes/KeyScene_cmb_marina.asset";
        const int PixelsPerUnit = 32, BeachRows = 29, PointRows = 8, Sprites = 18, Buildings = 3;

        /// <summary>The outline colours the look rules retired: the old rig keyline and the set-pieces kit's.</summary>
        static readonly Color32[] RetiredOutlines = { new Color32(0x1a, 0x1c, 0x22, 255), new Color32(0x10, 0x1d, 0x21, 255) };

        /// <summary>The marina's rows drawn here: the point's ledges and its bank. The rest of the marina is the marina kit's.</summary>
        static bool OnThePoint(string id) => id.StartsWith("rock.cmb_point_ledge_") || id.StartsWith("structure.cmb_point_bank_");

        sealed class Pin
        {
            public string Sprite, Piece, PngSha, GlowSha, SidecarSha;
            public int Dir, W, H, PivotX, PivotY, Lights, Rows;
            public bool Building;
        }

        static string[][] Table(string name) =>
            File.ReadAllLines(Kit + "pins/" + name).Skip(1).Where(l => l.Length > 0).Select(l => l.TrimEnd('\r').Split('\t')).ToArray();

        static List<Pin> Pins() => Table("sprites.tsv").Select(c => new Pin
        {
            Sprite = c[0], Piece = c[1], Dir = int.Parse(c[2]), W = int.Parse(c[3]), H = int.Parse(c[4]), PivotX = int.Parse(c[5]), PivotY = int.Parse(c[6]),
            PngSha = c[7], GlowSha = c[8], SidecarSha = c[9], Building = c[10] == "1", Lights = int.Parse(c[11]), Rows = int.Parse(c[12]),
        }).ToList();

        static string Sha256Hex(byte[] bytes)
        {
            using (var sha = SHA256.Create())
                return string.Concat(sha.ComputeHash(bytes).Select(b => b.ToString("x2")));
        }

        static byte[] Lf(string path)
        {
            byte[] raw = File.ReadAllBytes(path);
            var lf = new List<byte>(raw.Length);
            for (int i = 0; i < raw.Length; i++)
                if (!(raw[i] == (byte)'\r' && i + 1 < raw.Length && raw[i + 1] == (byte)'\n')) lf.Add(raw[i]);
            return lf.ToArray();
        }

        /// <summary>The PNG's bytes, or null when the checkout holds an LFS pointer in its place.</summary>
        static byte[] Png(string path)
        {
            Assert.That(File.Exists(path), path + " is missing");
            byte[] b = File.ReadAllBytes(path);
            return b.Length > 24 && b[0] == 0x89 && b[1] == (byte)'P' && b[2] == (byte)'N' && b[3] == (byte)'G' ? b : null;
        }

        static int BigEndian(byte[] b, int at) => (b[at] << 24) | (b[at + 1] << 16) | (b[at + 2] << 8) | b[at + 3];

        static string Meta(string path) => File.ReadAllText(path + ".meta").Replace("\r\n", "\n");

        static string Sidecar(string sprite) => File.ReadAllText(Kit + "gameplay/" + sprite + ".gameplay.json");

        static void AssertOneTexelSize(string meta, string what)
        {
            Assert.That(meta, Does.Contain("spritePixelsToUnits: " + PixelsPerUnit + "\n"), what + " pixels per unit");
            Assert.That(meta, Does.Contain("filterMode: 0\n"), what + " point filter");
            Assert.That(meta, Does.Contain("enableMipMap: 0\n"), what + " no mipmaps");
            Assert.That(Regex.IsMatch(meta, "textureCompression: [1-9]"), Is.False, what + " uncompressed");
        }

        static List<string> RecordRowIds(string record) =>
            File.ReadAllLines(record).Where(l => l.StartsWith("  - Id: ") && !l.StartsWith("  - Id: prop.cmb_yard_")).Select(l => l.Substring(8).Trim()).ToList();

        [Test]
        public void EveryPinnedRow_IsARowOfTheRecords_ToAPinnedSprite()
        {
            var beach = RecordRowIds(Beach);
            Assert.That(beach.Count, Is.EqualTo(BeachRows));
            var point = RecordRowIds(Marina).Where(OnThePoint).ToList();
            Assert.That(point.Count, Is.EqualTo(PointRows), "the point's five ledges and three runs of bank");
            var ids = new HashSet<string>(beach.Concat(point));
            Assert.That(ids.Count, Is.EqualTo(BeachRows + PointRows), "row ids are unique");

            var rows = Table("rows.tsv");
            var pins = Pins();
            Assert.That(pins.Count, Is.EqualTo(Sprites));
            var names = new HashSet<string>(pins.Select(s => s.Sprite));
            Assert.That(rows.Select(r => r[0]).Distinct().Count(), Is.EqualTo(rows.Length));
            foreach (var r in rows)
            {
                Assert.That(Regex.IsMatch(r[0], "^[a-z]+\\.cmb_[a-z0-9_]+$"), r[0]);
                Assert.That(ids.Contains(r[0]), r[0] + " is a Group D row of a record, its id unchanged");
                Assert.That(names.Contains(r[1]), r[0] + " names " + r[1]);
            }
            Assert.That(rows.Any(r => r[0] == "prop.cmb_canteen_sign" && r[1] == "CmbShore_Canteen"), "the CANTEEN board is drawn on the canteen");
            foreach (var s in pins)
                Assert.That(rows.Count(r => r[1] == s.Sprite), Is.GreaterThanOrEqualTo(s.Rows), s.Sprite + " rows");
            // every row of the north beach and of the point is drawn by this kit
            Assert.That(ids.Count(id => !rows.Any(r => r[0] == id)), Is.Zero, "rows drawn elsewhere");
            // the umbrellas and the towels in their two colourways
            foreach (string piece in new[] { "BeachUmbrella", "BeachTowel" })
                foreach (string c in new[] { "_A", "_B" })
                    Assert.That(names.Contains("CmbShore_" + piece + c), piece + c);
        }

        [Test]
        public void EachSprite_IsThePinnedPng_WithItsPivotInside_AtOneTexelSize()
        {
            int read = 0;
            foreach (var s in Pins())
            {
                string path = Art + s.Sprite + ".png";
                AssertOneTexelSize(Meta(path), s.Sprite);
                Assert.That(s.PivotX, Is.InRange(0, s.W - 1), s.Sprite + " pivot x");
                Assert.That(s.PivotY, Is.InRange(0, s.H), s.Sprite + " pivot y");
                Assert.That(s.Dir, Is.InRange(0, 7), s.Sprite + " facing");

                byte[] png = Png(path);
                if (png == null) continue;
                read++;
                Assert.That(BigEndian(png, 16), Is.EqualTo(s.W), s.Sprite + " width");
                Assert.That(BigEndian(png, 20), Is.EqualTo(s.H), s.Sprite + " height");
                Assert.That(Sha256Hex(png), Is.EqualTo(s.PngSha), s.Sprite + " is not the baked PNG: bake again with bake.cjs");
            }
            if (read == 0) Assert.Ignore("the sprites are LFS pointers in this checkout; cmb-shore-kit/checks/check-kit.cjs is the pin");
        }

        [Test]
        public void EachSprite_HasItsSidecar_AsBaked()
        {
            foreach (var s in Pins())
            {
                string path = Kit + "gameplay/" + s.Sprite + ".gameplay.json";
                Assert.That(File.Exists(path), path + " is missing");
                Assert.That(Sha256Hex(Lf(path)), Is.EqualTo(s.SidecarSha), s.Sprite + " sidecar is not the baked one");
                string text = File.ReadAllText(path);
                foreach (string key in new[] { "\"foot\"", "\"colliders\"", "\"decks\"", "\"sort\"", "\"walk\"", "\"layer\"", "\"sprite\"" })
                    Assert.That(text, Does.Contain(key), s.Sprite + " sidecar lacks " + key);
                Assert.That(Regex.Matches(text, "\"castsShadows\": true").Count, Is.EqualTo(s.Lights), s.Sprite + ": every light casts shadows");
                Assert.That(Regex.Matches(text, "\"lampKind\": \"incandescent\",\\s*\"colour\": \"#ffc774\"").Count, Is.EqualTo(s.Lights), s.Sprite + ": every lamp here is an incandescent gooseneck, warm");
                if (s.Lights > 0 || s.Building) Assert.That(text, Does.Contain("\"era\": \"rustic\""), s.Sprite + ": the canteen and the huts are old, rustic (the owner's round 7)");
            }
        }

        [Test]
        public void Buildings_FaceTheCamera_HaveADoor_GlowingWindows_AndANightPicture_OfTheirSize_AndNothingElseGlows()
        {
            var pins = Pins();
            Assert.That(pins.Count(s => s.Building), Is.EqualTo(Buildings), "the canteen and the two change huts");
            foreach (var s in pins)
            {
                if (!s.Building)
                {
                    // the canteen's lamps are lit by the game from its sidecar; no prop is painted into a night picture
                    Assert.That(s.GlowSha, Is.EqualTo("-"), s.Sprite + " has no night picture");
                    Assert.That(File.Exists(Art + s.Sprite + "_glow.png"), Is.False, s.Sprite + " has no night picture");
                    continue;
                }
                // their rows face east (facing 6), a wall this camera never shows: they are drawn facing the camera
                Assert.That(s.Dir, Is.EqualTo(4), s.Sprite + " is drawn facing the camera");
                string side = Sidecar(s.Sprite);
                Assert.That(side, Does.Contain("\"door\""), s.Sprite + " has a door");
                var windows = Regex.Match(side, "\"glowingWindows\": (\\d+)");
                Assert.That(windows.Success && int.Parse(windows.Groups[1].Value) > 0, s.Sprite + " has windows that glow");
                Assert.That(s.GlowSha, Is.Not.EqualTo("-"), s.Sprite + " has a night picture");
            }
            int read = 0;
            foreach (var s in pins.Where(s => s.GlowSha != "-"))
            {
                string path = Art + s.Sprite + "_glow.png";
                AssertOneTexelSize(Meta(path), s.Sprite + "_glow");
                byte[] png = Png(path);
                if (png == null) continue;
                read++;
                Assert.That(BigEndian(png, 16), Is.EqualTo(s.W), s.Sprite + " night picture width");
                Assert.That(BigEndian(png, 20), Is.EqualTo(s.H), s.Sprite + " night picture height");
                Assert.That(Sha256Hex(png), Is.EqualTo(s.GlowSha), s.Sprite + " night picture");
            }
            if (read == 0) Assert.Ignore("the night pictures are LFS pointers in this checkout; the sidecar half of this test ran");
        }

        [Test]
        public void TheOneBoard_ReadsCanteen()
        {
            var boards = new List<string>();
            foreach (var s in Pins())
                foreach (Match m in Regex.Matches(Sidecar(s.Sprite), "\"words\": (null|\"([^\"]*)\"),\\s*\"waitingFor\": (null|\"([^\"]*)\")"))
                {
                    Assert.That(m.Groups[3].Value, Is.EqualTo("null"), s.Sprite + ": the beach's board waits for no name");
                    boards.Add(s.Sprite + ": " + m.Groups[2].Value);
                }
            Assert.That(boards, Is.EqualTo(new[] { "CmbShore_Canteen: CANTEEN" }));
        }

        [Test]
        public void NoSilhouetteEdge_CarriesARetiredOutlineColour_NoPixelIsHalfTransparent_OrAScatteredDot()
        {
            int read = 0;
            foreach (string path in Pins().Select(s => Art + s.Sprite + ".png"))
            {
                byte[] png = Png(path);
                if (png == null) continue;
                read++;
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                try
                {
                    Assert.That(tex.LoadImage(png), path + " decodes");
                    int w = tex.width, h = tex.height;
                    Color32[] px = tex.GetPixels32();
                    Func<int, int, bool> solid = (x, y) => x >= 0 && y >= 0 && x < w && y < h && px[y * w + x].a > 0;
                    int outlined = 0, soft = 0, dots = 0;
                    for (int y = 0; y < h; y++)
                        for (int x = 0; x < w; x++)
                        {
                            Color32 c = px[y * w + x];
                            if (c.a != 0 && c.a != 255) soft++;
                            // a dot: an opaque pixel none of whose eight neighbours has its colour (the owner's flat-tone rule)
                            if (c.a != 0)
                            {
                                bool same = false;
                                for (int dy = -1; dy <= 1 && !same; dy++)
                                    for (int dx = -1; dx <= 1 && !same; dx++)
                                    {
                                        if ((dx == 0 && dy == 0) || !solid(x + dx, y + dy)) continue;
                                        Color32 n = px[(y + dy) * w + x + dx];
                                        same = n.r == c.r && n.g == c.g && n.b == c.b;
                                    }
                                if (!same) dots++;
                            }
                            if (c.a == 0 || (solid(x - 1, y) && solid(x + 1, y) && solid(x, y - 1) && solid(x, y + 1))) continue;
                            foreach (Color32 k in RetiredOutlines)
                                if (c.r == k.r && c.g == k.g && c.b == k.b) outlined++;
                        }
                    Assert.That(outlined, Is.Zero, path + " has outline-coloured pixels on its silhouette edge");
                    Assert.That(soft, Is.Zero, path + " has half-transparent pixels");
                    Assert.That(dots, Is.Zero, path + " has scattered single pixels");
                }
                finally { UnityEngine.Object.DestroyImmediate(tex); }
            }
            if (read == 0) Assert.Ignore("the pictures are LFS pointers in this checkout; cmb-shore-kit/checks/check-kit.cjs is the pin");
        }

        [Test]
        public void TheKitsOwnSources_AreTheOnesTheBakeRead()
        {
            // the shared kits are other work's to change; the node check holds those
            foreach (var row in Table("scripts.tsv").Where(r => r[0].StartsWith("cmb-shore-kit/") || r[0].StartsWith("Assets/")))
            {
                string path = row[0].StartsWith("Assets/") ? row[0] : "docs/art/rigs/" + row[0];
                Assert.That(File.Exists(path), path + " is missing");
                Assert.That(Sha256Hex(Lf(path)), Is.EqualTo(row[1]), path + " changed since the bake: run bake.cjs again");
            }
        }
    }
}
