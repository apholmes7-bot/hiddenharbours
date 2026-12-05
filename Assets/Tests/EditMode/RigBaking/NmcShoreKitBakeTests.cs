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
    /// The South Shore and Shore Lane key scenes' pieces as baked by <c>docs/art/rigs/nmc-shore-kit/bake.cjs</c>:
    /// every row of the two records has a picture or is named as a boat or vehicle rig's, each picture is the pinned
    /// PNG with its pivot inside it, at 32 px a metre and point filtered, each has its gameplay sidecar, each house
    /// has a night picture that is window glass only, and no silhouette edge carries a retired outline colour. The pins are the plain tables
    /// under <c>nmc-shore-kit/pins/</c>, written by the bake. File reads and one image decode per sprite: no rig host.
    /// </summary>
    public class NmcShoreKitBakeTests
    {
        const string Kit = "docs/art/rigs/nmc-shore-kit/";
        const string Art = "Assets/_Project/Art/Sprites/NineMileCreek/Shore/";
        const string Records = "Assets/_Project/Data/KeyScenes/";
        const int PixelsPerUnit = 32;
        const int SouthShoreRows = 66, ShoreLaneRows = 40, RowsOtherRigsDraw = 5, Residences = 9;

        /// <summary>The outline colours the look rules retired: the old rig keyline and the set-pieces kit's.</summary>
        /// <summary>The night picture's whole palette: window glass in three flat warm steps (bake.cjs WARM_GLASS).</summary>
        static readonly Color32[] WarmGlass = { new Color32(214, 146, 66, 255), new Color32(244, 184, 92, 255), new Color32(255, 214, 128, 255) };

        static readonly Color32[] RetiredOutlines = { new Color32(0x1a, 0x1c, 0x22, 255), new Color32(0x10, 0x1d, 0x21, 255) };

        sealed class Pin
        {
            public string Sprite, Piece, PngSha, NightSha, SidecarSha;
            public int W, H, PivotX, PivotY, Lights, Rows;
            public bool Residence;
        }

        static string[][] Table(string name) =>
            File.ReadAllLines(Kit + "pins/" + name).Skip(1).Where(l => l.Length > 0).Select(l => l.TrimEnd('\r').Split('\t')).ToArray();

        static List<Pin> Sprites() => Table("sprites.tsv").Select(c => new Pin
        {
            Sprite = c[0], Piece = c[1], W = int.Parse(c[2]), H = int.Parse(c[3]), PivotX = int.Parse(c[4]), PivotY = int.Parse(c[5]),
            PngSha = c[6], NightSha = c[7], SidecarSha = c[8], Residence = c[9] == "1", Lights = int.Parse(c[10]), Rows = int.Parse(c[11]),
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

        static List<string> RecordRowIds(string asset) =>
            File.ReadAllLines(Records + asset).Where(l => l.StartsWith("  - Id: ")).Select(l => l.Substring(8).Trim()).ToList();

        [Test]
        public void EveryRowOfBothRecords_HasItsPicture_OrIsAnotherRigs()
        {
            var south = RecordRowIds("KeyScene_nmc_south_shore.asset");
            var lane = RecordRowIds("KeyScene_nmc_shore_lane.asset");
            Assert.That(south.Count, Is.EqualTo(SouthShoreRows));
            Assert.That(lane.Count, Is.EqualTo(ShoreLaneRows));

            var rows = Table("rows.tsv");
            CollectionAssert.AreEquivalent(south.Concat(lane), rows.Select(r => r[0]), "the pinned rows are the records' rows, ids unchanged");
            Assert.That(rows.Select(r => r[0]).Distinct().Count(), Is.EqualTo(rows.Length));
            foreach (var r in rows)
                Assert.That(Regex.IsMatch(r[0], "^(structure|prop|boat|vehicle)\\.nmc_[a-z0-9_]+$"), r[0]);
            foreach (var r in rows.Where(r => south.Contains(r[0]))) Assert.That(r[1], Is.EqualTo("keyscene.nmc_south_shore"), r[0]);
            foreach (var r in rows.Where(r => lane.Contains(r[0]))) Assert.That(r[1], Is.EqualTo("keyscene.nmc_shore_lane"), r[0]);

            var names = new HashSet<string>(Sprites().Select(s => s.Sprite));
            Assert.That(rows.Count(r => r[2] == "-"), Is.EqualTo(RowsOtherRigsDraw), "the dory and the parked vehicles are other rigs' pictures");
            foreach (var r in rows.Where(r => r[2] != "-")) Assert.That(names.Contains(r[2]), r[0] + " names " + r[2]);
            foreach (var s in Sprites())
                Assert.That(rows.Count(r => r[2] == s.Sprite), Is.EqualTo(s.Rows), s.Sprite + " row count");
        }

        [Test]
        public void EachSprite_IsThePinnedPng_WithItsPivotInside_AtOneTexelSize()
        {
            int read = 0;
            foreach (var s in Sprites())
            {
                string path = Art + s.Sprite + ".png";
                string meta = File.ReadAllText(path + ".meta");
                Assert.That(meta, Does.Contain("spritePixelsToUnits: " + PixelsPerUnit + "\n").Or.Contain("spritePixelsToUnits: " + PixelsPerUnit + "\r"), s.Sprite + " pixels per unit");
                Assert.That(meta, Does.Contain("filterMode: 0"), s.Sprite + " point filter");
                Assert.That(s.PivotX, Is.InRange(0, s.W - 1), s.Sprite + " pivot x");
                Assert.That(s.PivotY, Is.InRange(0, s.H), s.Sprite + " pivot y");

                byte[] png = Png(path);
                if (png == null) continue;
                read++;
                Assert.That(BigEndian(png, 16), Is.EqualTo(s.W), s.Sprite + " width");
                Assert.That(BigEndian(png, 20), Is.EqualTo(s.H), s.Sprite + " height");
                Assert.That(Sha256Hex(png), Is.EqualTo(s.PngSha), s.Sprite + " is not the baked PNG: bake again with bake.cjs");
            }
            if (read == 0) Assert.Ignore("the sprites are LFS pointers in this checkout; nmc-shore-kit/checks/check-kit.cjs is the pin");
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
                foreach (string key in new[] { "\"foot\"", "\"colliders\"", "\"sort\"", "\"walk\"", "\"layer\"" })
                    Assert.That(text, Does.Contain(key), s.Sprite + " sidecar lacks " + key);
                Assert.That(Regex.Matches(text, "\"castsShadows\": true").Count, Is.EqualTo(s.Lights), s.Sprite + ": every light casts shadows");
                Assert.That(text, Does.Not.Contain("\"castsShadows\": false"));
                Assert.That(Regex.Matches(text, "\"lampType\": \"(incandescent|fire)\"").Count, Is.EqualTo(s.Lights), s.Sprite + ": every light names its lamp type");
                Assert.That(Regex.IsMatch(text, "\\bpails?\\b", RegexOptions.IgnoreCase), Is.False, s.Sprite + ": the word is bucket");
            }
        }

        [Test]
        public void Houses_HaveADoor_GlowingWindows_AndANightOverlay_AndLampsCarryALight()
        {
            var sprites = Sprites();
            var houses = sprites.Where(s => s.Residence).ToList();
            Assert.That(houses.Count, Is.EqualTo(Residences));
            int read = 0;
            foreach (var s in houses)
            {
                string side = File.ReadAllText(Kit + "gameplay/" + s.Sprite + ".gameplay.json");
                Assert.That(side, Does.Contain("\"residence\""), s.Sprite);
                Assert.That(side, Does.Contain("\"door\""), s.Sprite + " has a door");
                var windows = Regex.Match(side, "\"glowingWindows\": (\\d+)");
                Assert.That(windows.Success && int.Parse(windows.Groups[1].Value) > 0, s.Sprite + " has windows that glow");
                Assert.That(s.NightSha, Is.Not.EqualTo("-"), s.Sprite + " has a night overlay");
                if (side.Contains("\"interior\": {"))
                {
                    Assert.That(side, Does.Contain("\"kitchen\": true"), s.Sprite + " has a kitchen");
                    Assert.That(side, Does.Contain("\"bathroom\": true"), s.Sprite + " has a bathroom");
                }
            }
            foreach (var s in sprites.Where(s => s.NightSha != "-"))
            {
                byte[] png = Png(Art + s.Sprite + "_night.png");
                if (png == null) continue;
                read++;
                Assert.That(BigEndian(png, 16), Is.EqualTo(s.W), s.Sprite + " night overlay width");
                Assert.That(BigEndian(png, 20), Is.EqualTo(s.H), s.Sprite + " night overlay height");
                Assert.That(Sha256Hex(png), Is.EqualTo(s.NightSha), s.Sprite + " night overlay");
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                try
                {
                    Assert.That(tex.LoadImage(png), s.Sprite + " night picture decodes");
                    int offPalette = tex.GetPixels32().Count(c => c.a != 0 && !WarmGlass.Any(g => g.r == c.r && g.g == c.g && g.b == c.b && c.a == 255));
                    Assert.That(offPalette, Is.Zero, s.Sprite + " night picture holds something other than flat warm window glass");
                }
                finally { UnityEngine.Object.DestroyImmediate(tex); }
            }
            var lamp = sprites.Single(s => s.Piece == "lampPost");
            Assert.That(lamp.Lights, Is.EqualTo(1), "the lantern post carries one light");
            // the placed scene hangs a glow child on the lantern posts, gate piers and fire ring, so those keep a lantern-glass or
            // flame picture until the placing step is run without them (bake.cjs GLOW_KEPT); nothing else but a building has one
            var keptForThePlacedScene = new[] { "lampPost", "gatePiers", "fireRing" };
            Assert.That(sprites.Where(s => !s.Residence && s.Piece != "gardenShed" && !keptForThePlacedScene.Contains(s.Piece)).All(s => s.NightSha == "-"),
                "only buildings with windows, and the pieces the placed scene glows, have a night picture");
            if (read == 0) Assert.Ignore("the overlays are LFS pointers in this checkout; the sidecar half of this test ran");
        }

        [Test]
        public void NoSilhouetteEdge_CarriesARetiredOutlineColour()
        {
            int read = 0;
            foreach (var s in Sprites())
            {
                byte[] png = Png(Art + s.Sprite + ".png");
                if (png == null) continue;
                read++;
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                try
                {
                    Assert.That(tex.LoadImage(png), s.Sprite + " decodes");
                    int w = tex.width, h = tex.height;
                    Color32[] px = tex.GetPixels32();
                    Func<int, int, bool> solid = (x, y) => x >= 0 && y >= 0 && x < w && y < h && px[y * w + x].a > 0;
                    int outlined = 0, soft = 0;
                    for (int y = 0; y < h; y++)
                        for (int x = 0; x < w; x++)
                        {
                            Color32 c = px[y * w + x];
                            if (c.a != 0 && c.a != 255) soft++;
                            if (c.a == 0 || (solid(x - 1, y) && solid(x + 1, y) && solid(x, y - 1) && solid(x, y + 1))) continue;
                            foreach (Color32 k in RetiredOutlines)
                                if (c.r == k.r && c.g == k.g && c.b == k.b) outlined++;
                        }
                    Assert.That(outlined, Is.Zero, s.Sprite + " has outline-coloured pixels on its silhouette edge");
                    Assert.That(soft, Is.Zero, s.Sprite + " has half-transparent pixels");
                }
                finally { UnityEngine.Object.DestroyImmediate(tex); }
            }
            if (read == 0) Assert.Ignore("the sprites are LFS pointers in this checkout; nmc-shore-kit/checks/check-kit.cjs is the pin");
        }

        [Test]
        public void TheShoreKitsOwnSources_AreTheOnesTheBakeRead()
        {
            // the shared kits and the records are other work's to change; the node check holds those
            foreach (var row in Table("scripts.tsv").Where(r => r[0].StartsWith("nmc-shore-kit/")))
            {
                string path = row[0].StartsWith("Assets/") ? row[0] : "docs/art/rigs/" + row[0];
                Assert.That(File.Exists(path), path + " is missing");
                Assert.That(Sha256Hex(Lf(path)), Is.EqualTo(row[1]), path + " changed since the bake: run bake.cjs again");
            }
        }
    }
}
