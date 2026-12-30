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
    /// The Cumberland marina's Group A pictures, as baked by <c>docs/art/rigs/cmb-marina-kit/bake.cjs</c> (ashore) and
    /// <c>bakeWater.cjs</c> (the water side, the wharf rig and marina kit at Cumberland's sizes). Every pinned row is a row
    /// of the two records, ids unchanged. Each picture is the pinned PNG with its pivot inside it, at 32 px a metre, point
    /// filtered and uncompressed. Each shore piece has its gameplay sidecar, and each building has its night picture
    /// (<c>_glow</c>). Each sign board carries plain working words or the name the owner gave, or is blank, waiting for a name. Each water sheet's meta
    /// cuts its eight facings. No silhouette edge carries a retired outline colour.
    /// The pins are the plain tables under <c>cmb-marina-kit/pins/</c>, written by the two bakes. File reads and one image
    /// decode per picture: no rig host. <c>cmb-marina-kit/checks/check-kit.cjs</c> holds the same pins (and draws the shore
    /// pictures again) where the PNGs are LFS pointers.
    /// </summary>
    public class CumberlandMarinaBakeTests
    {
        const string Kit = "docs/art/rigs/cmb-marina-kit/";
        const string Art = "Assets/_Project/Art/Sprites/Cumberland/Marina/";
        const string WaterArt = "Assets/_Project/Art/Sprites/Cumberland/MarinaWater/";
        const string Records = "Assets/_Project/Data/KeyScenes/";
        const int PixelsPerUnit = 32, MarinaRows = 112, AshoreRows = 30, ShoreSprites = 12, Buildings = 4, FacingsPerPart = 8;

        /// <summary>The outline colours the look rules retired: the old rig keyline and the set-pieces kit's.</summary>
        static readonly Color32[] RetiredOutlines = { new Color32(0x1a, 0x1c, 0x22, 255), new Color32(0x10, 0x1d, 0x21, 255) };

        /// <summary>The words a board may carry: plain working words, and the marina's name as the owner gave it (2026-12-05).</summary>
        static readonly HashSet<string> WorkingWords = new HashSet<string> { "FUEL", "OFFICE", "CHANDLERY", "WASHROOMS SHOWERS", "BOAT SHED", "NO WAKE", "CUMBERLAND COVE MARINA" };

        sealed class Pin
        {
            public string Sprite, Piece, PngSha, GlowSha, SidecarSha;
            public int Dir, W, H, PivotX, PivotY, Lights, Rows;
            public bool Building;
        }

        static string[][] Table(string name) =>
            File.ReadAllLines(Kit + "pins/" + name).Skip(1).Where(l => l.Length > 0).Select(l => l.TrimEnd('\r').Split('\t')).ToArray();

        static List<Pin> Sprites() => Table("sprites.tsv").Select(c => new Pin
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

        static void AssertOneTexelSize(string meta, string what)
        {
            Assert.That(meta, Does.Contain("spritePixelsToUnits: " + PixelsPerUnit + "\n"), what + " pixels per unit");
            Assert.That(meta, Does.Contain("filterMode: 0\n"), what + " point filter");
            Assert.That(meta, Does.Contain("enableMipMap: 0\n"), what + " no mipmaps");
            Assert.That(Regex.IsMatch(meta, "textureCompression: [1-9]"), Is.False, what + " uncompressed");
        }

        static List<string> RecordRowIds(string asset) =>
            File.ReadAllLines(Records + asset).Where(l => l.StartsWith("  - Id: ") && !l.StartsWith("  - Id: prop.cmb_yard_")).Select(l => l.Substring(8).Trim()).ToList();

        [Test]
        public void EveryPinnedRow_IsARowOfTheRecords_ToAPinnedSprite()
        {
            var marina = RecordRowIds("KeyScene_cmb_marina.asset");
            var ashore = RecordRowIds("KeyScene_cmb_marina_ashore.asset");
            Assert.That(marina.Count, Is.EqualTo(MarinaRows));
            Assert.That(ashore.Count, Is.EqualTo(AshoreRows));
            var all = new HashSet<string>(marina.Concat(ashore));
            Assert.That(all.Count, Is.EqualTo(MarinaRows + AshoreRows), "row ids are unique across the two records");

            var rows = Table("rows.tsv");
            var sprites = Sprites();
            Assert.That(sprites.Count, Is.EqualTo(ShoreSprites));
            var names = new HashSet<string>(sprites.Select(s => s.Sprite));
            Assert.That(rows.Select(r => r[0]).Distinct().Count(), Is.EqualTo(rows.Length));
            foreach (var r in rows)
            {
                Assert.That(Regex.IsMatch(r[0], "^[a-z]+\\.cmb_[a-z0-9_]+$"), r[0]);
                Assert.That(all.Contains(r[0]), r[0] + " is a row of the records, its id unchanged");
                Assert.That(r[1], Is.EqualTo(marina.Contains(r[0]) ? "keyscene.cmb_marina" : "keyscene.cmb_marina_ashore"), r[0]);
                Assert.That(names.Contains(r[2]), r[0] + " names " + r[2]);
            }
            foreach (var s in sprites)
                Assert.That(rows.Count(r => r[2] == s.Sprite), Is.GreaterThanOrEqualTo(s.Rows), s.Sprite + " rows");
        }

        [Test]
        public void EachSprite_IsThePinnedPng_WithItsPivotInside_AtOneTexelSize()
        {
            int read = 0;
            foreach (var s in Sprites())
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
            if (read == 0) Assert.Ignore("the sprites are LFS pointers in this checkout; cmb-marina-kit/checks/check-kit.cjs is the pin");
        }

        [Test]
        public void EachSprite_HasItsSidecar_AsBaked()
        {
            foreach (var s in Sprites())
            {
                string path = Kit + "gameplay/" + s.Sprite + ".gameplay.json";
                Assert.That(File.Exists(path), path + " is missing");
                Assert.That(Sha256Hex(Lf(path)), Is.EqualTo(s.SidecarSha), s.Sprite + " sidecar is not the baked one");
                string text = File.ReadAllText(path);
                foreach (string key in new[] { "\"foot\"", "\"colliders\"", "\"sort\"", "\"walk\"", "\"layer\"", "\"sprite\"" })
                    Assert.That(text, Does.Contain(key), s.Sprite + " sidecar lacks " + key);
                Assert.That(Regex.Matches(text, "\"castsShadows\": true").Count, Is.EqualTo(s.Lights), s.Sprite + ": every light casts shadows");
                Assert.That(Regex.Matches(text, "\"lampKind\": \"LED\",\\s*\"colour\": \"#f2f5ff\"").Count, Is.EqualTo(s.Lights), s.Sprite + ": every lamp at the marina is a new LED fitting, cool white");
                if (s.Building || s.Lights > 0) Assert.That(text, Does.Contain("\"era\": \"contemporary\""), s.Sprite + ": the marina is new, so its pieces are contemporary");
                Assert.That(Regex.IsMatch(text, "\\bpails?\\b", RegexOptions.IgnoreCase), Is.False, s.Sprite + ": the word is bucket");
            }
        }

        [Test]
        public void Buildings_HaveADoor_GlowingWindows_AndANightPicture_OfTheirSize()
        {
            var sprites = Sprites();
            Assert.That(sprites.Count(s => s.Building), Is.EqualTo(Buildings));
            int read = 0;
            foreach (var s in sprites.Where(s => s.Building))
            {
                string side = File.ReadAllText(Kit + "gameplay/" + s.Sprite + ".gameplay.json");
                Assert.That(side, Does.Contain("\"door\""), s.Sprite + " has a door");
                var windows = Regex.Match(side, "\"glowingWindows\": (\\d+)");
                Assert.That(windows.Success && int.Parse(windows.Groups[1].Value) > 0, s.Sprite + " has windows that glow");
                Assert.That(s.GlowSha, Is.Not.EqualTo("-"), s.Sprite + " has a night picture");
            }
            foreach (var s in sprites.Where(s => s.GlowSha != "-"))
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
        public void SignBoards_CarryPlainWorkingWords_OrTheGivenName()
        {
            int boards = 0, named = 0;
            foreach (var s in Sprites())
            {
                string side = File.ReadAllText(Kit + "gameplay/" + s.Sprite + ".gameplay.json");
                foreach (Match m in Regex.Matches(side, "\"words\": (null|\"([^\"]*)\"),\\s*\"waitingFor\": (null|\"([^\"]*)\")"))
                {
                    boards++;
                    bool lettered = m.Groups[1].Value != "null", waiting = m.Groups[3].Value != "null";
                    Assert.That(lettered ^ waiting, s.Sprite + ": a board is lettered or waits for a name, not both or neither");
                    if (lettered) Assert.That(WorkingWords.Contains(m.Groups[2].Value), s.Sprite + ": \"" + m.Groups[2].Value + "\" is not a plain working word");
                    if (m.Groups[2].Value == "CUMBERLAND COVE MARINA") named++;
                }
            }
            Assert.That(boards, Is.GreaterThanOrEqualTo(7), "the six building boards and the NO WAKE sign");
            Assert.That(named, Is.EqualTo(1), "the marina's name board carries the name the owner gave");
        }

        [Test]
        public void WaterFixtureLamps_NameTheirKind_AsNewLedFittings()
        {
            // the pedestal's dome, the dock light's lens, the lamp post's lantern and the gate's lamp (the owner's rulings of 2026-12-05):
            // the marina's fittings are new, so each is LED, cool white; the game lights them, none is painted
            string manifest = File.ReadAllText(WaterArt + "cmbMarinaWater.today.json");
            Assert.That(Regex.Matches(manifest, "\"lampKind\": \"LED\",\\s*\"colour\": \"#f2f5ff\"").Count, Is.EqualTo(4), "the four lit fixtures each name an LED lamp");
            Assert.That(Regex.Matches(manifest, "\"lampKind\"").Count, Is.EqualTo(4), "no other water part names a lamp");
            Assert.That(Regex.Matches(manifest, "\"era\": \"contemporary\"").Count, Is.EqualTo(4), "each lit fixture is contemporary");
        }

        [Test]
        public void WaterSheets_AreThePinnedPngs_EachMetaCuttingItsEightFacings()
        {
            var sheets = Table("water.tsv");
            Assert.That(sheets.Length, Is.GreaterThan(0));
            int read = 0;
            foreach (var c in sheets)
            {
                string path = WaterArt + c[0], meta = Meta(path);
                AssertOneTexelSize(meta, c[0]);
                Assert.That(meta, Does.Contain("spriteMode: 2\n"), c[0] + " is a sheet of sprites");
                string[] names = c[6].Split(',');
                Assert.That(names.Length, Is.EqualTo(FacingsPerPart), c[0] + " facings");
                foreach (string n in names) Assert.That(meta, Does.Contain("      name: " + n + "\n"), c[0] + " cuts " + n);
                Assert.That(int.Parse(c[2]), Is.InRange(1, 4096), c[0] + " width under the import cap");
                Assert.That(int.Parse(c[3]), Is.InRange(1, 4096), c[0] + " height under the import cap");
                string glow = WaterArt + c[0].Replace(".png", "_glow.png");
                Assert.That(File.Exists(glow), Is.EqualTo(c[5] != "-"), c[0] + " has a night sheet only when window glass is on it");

                byte[] png = Png(path);
                if (png == null) continue;
                read++;
                Assert.That(BigEndian(png, 16), Is.EqualTo(int.Parse(c[2])), c[0] + " width");
                Assert.That(BigEndian(png, 20), Is.EqualTo(int.Parse(c[3])), c[0] + " height");
                Assert.That(Sha256Hex(png), Is.EqualTo(c[4]), c[0] + " is not the baked sheet: bake again with bakeWater.cjs");
                if (c[5] != "-")
                {
                    byte[] g = Png(glow);
                    if (g != null) Assert.That(Sha256Hex(g), Is.EqualTo(c[5]), c[0] + " night sheet");
                }
            }
            if (read == 0) Assert.Ignore("the sheets are LFS pointers in this checkout; cmb-marina-kit/checks/check-kit.cjs is the pin");
        }

        [Test]
        public void NoSilhouetteEdge_CarriesARetiredOutlineColour_NoPixelIsHalfTransparent_OrAScatteredDot()
        {
            var files = Sprites().Select(s => Art + s.Sprite + ".png").Concat(Table("water.tsv").Select(c => WaterArt + c[0])).ToList();
            int read = 0;
            foreach (string path in files)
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
            if (read == 0) Assert.Ignore("the pictures are LFS pointers in this checkout; cmb-marina-kit/checks/check-kit.cjs is the pin");
        }

        [Test]
        public void TheKitsOwnSources_AreTheOnesTheBakeRead()
        {
            // the shared kits are other work's to change; the node check holds those, and the water manifest its own sources
            foreach (var row in Table("scripts.tsv").Where(r => r[0].StartsWith("cmb-marina-kit/") || r[0].StartsWith("Assets/")))
            {
                string path = row[0].StartsWith("Assets/") ? row[0] : "docs/art/rigs/" + row[0];
                Assert.That(File.Exists(path), path + " is missing");
                Assert.That(Sha256Hex(Lf(path)), Is.EqualTo(row[1]), path + " changed since the bake: run bake.cjs again");
            }
        }
    }
}
