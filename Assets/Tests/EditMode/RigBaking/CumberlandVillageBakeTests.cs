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
    /// Cumberland's own village buildings and its two farms, as baked by <c>docs/art/rigs/cmb-village-kit/bake.cjs</c>: the store, the
    /// hall and the church (rows of the fork's and the village's key scene records, their ids unchanged), the two farmhouses and the two
    /// barns (lots of the ground plan, rows of no record yet). Each picture is the pinned PNG with its pivot inside it, at 32 px a metre,
    /// point filtered and uncompressed, with its gameplay sidecar. Every building is rustic: incandescent lamps by the doors, one
    /// high-pressure sodium yard light over each barn. The five lived-in buildings have their night pictures (<c>_glow</c>, window glass
    /// only); the barns have none. No silhouette edge carries a retired outline colour, and no pixel is half-transparent or a dot (by the
    /// kit's rule or by main's). The pins are the plain tables under <c>cmb-village-kit/pins/</c>, written by the bake. File reads and one
    /// image decode per picture: no rig host. <c>cmb-village-kit/checks/check-kit.cjs</c> holds the same pins (and draws every picture
    /// again) where the PNGs are LFS pointers.
    /// </summary>
    public class CumberlandVillageBakeTests
    {
        const string Kit = "docs/art/rigs/cmb-village-kit/";
        const string Art = "Assets/_Project/Art/Sprites/Cumberland/Village/";
        const string Records = "Assets/_Project/Data/KeyScenes/";
        const string Plan = "Assets/_Project/Data/Terrain/CumberlandGround/plan.json";
        const int PixelsPerUnit = 32, Buildings = 7, FromRecords = 3, Barns = 2;

        /// <summary>The outline colours the look rules retired: the old rig keyline and the set-pieces kit's.</summary>
        static readonly Color32[] RetiredOutlines = { new Color32(0x1a, 0x1c, 0x22, 255), new Color32(0x10, 0x1d, 0x21, 255) };

        sealed class Pin
        {
            public string Sprite, Kind, Recipe, PngSha, GlowSha, SidecarSha, From;
            public int Dir, W, H, PivotX, PivotY, Lights;
        }

        static string[][] Table(string name) =>
            File.ReadAllLines(Kit + "pins/" + name).Skip(1).Where(l => l.Length > 0).Select(l => l.TrimEnd('\r').Split('\t')).ToArray();

        static List<Pin> Pins() => Table("sprites.tsv").Select(c => new Pin
        {
            Sprite = c[0], Kind = c[1], Recipe = c[2], Dir = int.Parse(c[3]), W = int.Parse(c[4]), H = int.Parse(c[5]), PivotX = int.Parse(c[6]), PivotY = int.Parse(c[7]),
            PngSha = c[8], GlowSha = c[9], SidecarSha = c[10], Lights = int.Parse(c[11]), From = c[12],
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
        public void EveryBuilding_IsARowOfItsRecord_OrALotOfThePlan_ToAPinnedSprite()
        {
            var rows = Table("rows.tsv");
            var pins = Pins();
            Assert.That(pins.Count, Is.EqualTo(Buildings));
            Assert.That(rows.Length, Is.EqualTo(Buildings));
            var names = new HashSet<string>(pins.Select(s => s.Sprite));
            var allRecordIds = new HashSet<string>(Directory.GetFiles(Records, "KeyScene_cmb_*.asset").SelectMany(RecordRowIds));
            string plan = File.ReadAllText(Plan);
            foreach (var r in rows)
            {
                Assert.That(Regex.IsMatch(r[0], "^structure\\.cmb_[a-z0-9_]+$"), r[0]);
                Assert.That(names.Contains(r[1]), r[0] + " names " + r[1]);
                Assert.That(Regex.IsMatch(plan, "\"id\":\\s*\"" + Regex.Escape(r[0]) + "\""), r[0] + " is a building of the ground plan");
                Assert.That(Regex.IsMatch(plan, "\"id\":\\s*\"" + Regex.Escape(r[4]) + "\""), r[0] + "'s lot " + r[4] + " is in the ground plan");
                if (r[2] == "row")
                    Assert.That(RecordRowIds(Records + "KeyScene_" + r[3].Replace("keyscene.", "") + ".asset"), Does.Contain(r[0]), r[0] + " is a row of " + r[3] + ", its id unchanged");
                else
                {
                    Assert.That(r[2], Is.EqualTo("lot"), r[0] + " how");
                    Assert.That(allRecordIds.Contains(r[0]), Is.False, r[0] + " is a lot only: no record has a row for it yet");
                }
            }
            Assert.That(rows.Count(r => r[2] == "row"), Is.EqualTo(FromRecords), "the store, the hall and the church are rows of the records");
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
                Assert.That(s.Dir, Is.EqualTo(2).Or.EqualTo(4).Or.EqualTo(6), s.Sprite + " facing");
                Assert.That(s.W, Is.LessThanOrEqualTo(4096), s.Sprite + " width inside the import cap");
                Assert.That(s.H, Is.LessThanOrEqualTo(4096), s.Sprite + " height inside the import cap");

                byte[] png = Png(path);
                if (png == null) continue;
                read++;
                Assert.That(BigEndian(png, 16), Is.EqualTo(s.W), s.Sprite + " width");
                Assert.That(BigEndian(png, 20), Is.EqualTo(s.H), s.Sprite + " height");
                Assert.That(Sha256Hex(png), Is.EqualTo(s.PngSha), s.Sprite + " is not the baked PNG: bake again with bake.cjs");
            }
            if (read == 0) Assert.Ignore("the sprites are LFS pointers in this checkout; cmb-village-kit/checks/check-kit.cjs is the pin");
        }

        [Test]
        public void EachSprite_HasItsSidecar_AsBaked_Rustic_WithItsLampsKinds()
        {
            foreach (var s in Pins())
            {
                string path = Kit + "gameplay/" + s.Sprite + ".gameplay.json";
                Assert.That(File.Exists(path), path + " is missing");
                Assert.That(Sha256Hex(Lf(path)), Is.EqualTo(s.SidecarSha), s.Sprite + " sidecar is not the baked one");
                string text = File.ReadAllText(path);
                foreach (string key in new[] { "\"foot\"", "\"colliders\"", "\"decks\"", "\"sort\"", "\"walk\"", "\"layer\"", "\"sprite\"", "\"building\"", "\"lot\"", "\"door\"" })
                    Assert.That(text, Does.Contain(key), s.Sprite + " sidecar lacks " + key);
                Assert.That(text, Does.Contain("\"era\": \"rustic\""), s.Sprite + ": an old village building, rustic (the owner's round 7)");
                Assert.That(s.Lights, Is.GreaterThan(0), s.Sprite + " has its door lamps");
                Assert.That(Regex.Matches(text, "\"castsShadows\": true").Count, Is.EqualTo(s.Lights), s.Sprite + ": every light casts shadows");
                int incandescent = Regex.Matches(text, "\"lampKind\": \"incandescent\",\\s*\"colour\": \"#ffc774\"").Count;
                int sodium = Regex.Matches(text, "\"lampKind\": \"high-pressure sodium\",\\s*\"colour\": \"#ff9a3c\"").Count;
                Assert.That(incandescent + sodium, Is.EqualTo(s.Lights), s.Sprite + ": every lamp carries a rustic kind and its kind's colour");
                Assert.That(sodium, Is.EqualTo(s.Kind == "cmbBarn" ? 1 : 0), s.Sprite + ": one sodium yard light over a barn's doors, none elsewhere");
            }
        }

        [Test]
        public void LivedInBuildings_HaveGlowingWindows_AndANightPicture_OfTheirSize_AndTheBarnsStayDark()
        {
            var pins = Pins();
            Assert.That(pins.Count(s => s.Kind == "cmbBarn"), Is.EqualTo(Barns), "two barns");
            foreach (var s in pins)
            {
                string side = Sidecar(s.Sprite), glow = Art + s.Sprite + "_glow.png";
                var windows = Regex.Match(side, "\"glowingWindows\": (\\d+)");
                Assert.That(windows.Success, s.Sprite + " counts its glowing windows");
                if (s.Kind == "cmbBarn")
                {
                    // a barn is not lived in: no night picture, its windows unlit; its lamps are the game's to light from the sidecar
                    Assert.That(s.GlowSha, Is.EqualTo("-"), s.Sprite + " has no night picture");
                    Assert.That(File.Exists(glow), Is.False, s.Sprite + " has no night picture");
                    Assert.That(int.Parse(windows.Groups[1].Value), Is.Zero, s.Sprite + " has no glowing window");
                    continue;
                }
                Assert.That(int.Parse(windows.Groups[1].Value), Is.GreaterThan(0), s.Sprite + " has windows that glow");
                Assert.That(File.Exists(glow), s.Sprite + " has its night picture");
                AssertOneTexelSize(Meta(glow), s.Sprite + "_glow");
                byte[] png = Png(glow);
                if (png == null) continue;
                Assert.That(BigEndian(png, 16), Is.EqualTo(s.W), s.Sprite + "_glow width");
                Assert.That(BigEndian(png, 20), Is.EqualTo(s.H), s.Sprite + "_glow height");
                Assert.That(Sha256Hex(png), Is.EqualTo(s.GlowSha), s.Sprite + "_glow is not the baked PNG");
            }
        }

        [Test]
        public void NoSilhouetteEdge_CarriesARetiredOutlineColour_NoPixelIsHalfTransparent_OrADot()
        {
            int read = 0;
            var paths = Pins().SelectMany(s => s.GlowSha == "-" ? new[] { Art + s.Sprite + ".png" } : new[] { Art + s.Sprite + ".png", Art + s.Sprite + "_glow.png" });
            foreach (string path in paths)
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
                    Func<int, int, Color32, bool> like = (x, y, c) => solid(x, y) && px[y * w + x].r == c.r && px[y * w + x].g == c.g && px[y * w + x].b == c.b;
                    int outlined = 0, soft = 0, dots = 0, checks = 0;
                    for (int y = 0; y < h; y++)
                        for (int x = 0; x < w; x++)
                        {
                            Color32 c = px[y * w + x];
                            if (c.a != 0 && c.a != 255) soft++;
                            if (c.a != 0)
                            {
                                // a dot by the kit's rule: none of its eight neighbours has its colour
                                bool same = false;
                                for (int dy = -1; dy <= 1 && !same; dy++)
                                    for (int dx = -1; dx <= 1 && !same; dx++)
                                        if ((dx != 0 || dy != 0) && like(x + dx, y + dy, c)) same = true;
                                if (!same) dots++;
                                // a dot by main's rule: unlike its four side neighbours, with none or three or more of its corners like it
                                if (x > 0 && y > 0 && x < w - 1 && y < h - 1 && !like(x - 1, y, c) && !like(x + 1, y, c) && !like(x, y - 1, c) && !like(x, y + 1, c))
                                {
                                    int corners = (like(x - 1, y - 1, c) ? 1 : 0) + (like(x + 1, y - 1, c) ? 1 : 0) + (like(x - 1, y + 1, c) ? 1 : 0) + (like(x + 1, y + 1, c) ? 1 : 0);
                                    if (corners == 0 || corners >= 3) checks++;
                                }
                            }
                            if (c.a == 0 || (solid(x - 1, y) && solid(x + 1, y) && solid(x, y - 1) && solid(x, y + 1))) continue;
                            foreach (Color32 k in RetiredOutlines)
                                if (c.r == k.r && c.g == k.g && c.b == k.b) outlined++;
                        }
                    Assert.That(outlined, Is.Zero, path + " has outline-coloured pixels on its silhouette edge");
                    Assert.That(soft, Is.Zero, path + " has half-transparent pixels");
                    Assert.That(dots, Is.Zero, path + " has scattered single pixels");
                    Assert.That(checks, Is.Zero, path + " has dots by main's rule");
                }
                finally { UnityEngine.Object.DestroyImmediate(tex); }
            }
            if (read == 0) Assert.Ignore("the pictures are LFS pointers in this checkout; cmb-village-kit/checks/check-kit.cjs is the pin");
        }

        [Test]
        public void TheKitsOwnSources_AreTheOnesTheBakeRead()
        {
            // the shared kits are other work's to change; the node check holds those
            foreach (var row in Table("scripts.tsv").Where(r => r[0].StartsWith("cmb-village-kit/") || r[0].StartsWith("Assets/")))
            {
                string path = row[0].StartsWith("Assets/") ? row[0] : "docs/art/rigs/" + row[0];
                Assert.That(File.Exists(path), path + " is missing");
                Assert.That(Sha256Hex(Lf(path)), Is.EqualTo(row[1]), path + " changed since the bake: run bake.cjs again");
            }
        }
    }
}
