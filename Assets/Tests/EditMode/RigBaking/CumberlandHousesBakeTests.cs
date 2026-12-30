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
    /// Cumberland's Group E pictures, the houses and lanes, as baked by <c>docs/art/rigs/cmb-houses-kit/bake.cjs</c> from the four
    /// key scene records that hold Group E rows (the village, Route 91, the fork, and the marina's parked cars). Every pinned row is a
    /// row of one of the four records, its id unchanged, each to its sprite: a hedgerow to the sprites of its runs, the farm gate to
    /// both its states, a road or lane to the pieces it is laid from. Each picture is the pinned PNG with its pivot inside it, at 32 px a
    /// metre, point filtered and uncompressed. Each piece has its gameplay sidecar; the seven houses and their seven garages have their
    /// night pictures (<c>_glow</c>, window glass only), and nothing else glows. The cars come in two bodies, two paints a body, four
    /// facings each. The fork's two boards are blank, waiting for the place names. The road pieces fit their 7 m cell. No silhouette
    /// edge carries a retired outline colour, and no pixel is half-transparent or a scattered dot. The pins are the plain tables under
    /// <c>cmb-houses-kit/pins/</c>, written by the bake. File reads and one image decode per picture: no rig host.
    /// <c>cmb-houses-kit/checks/check-kit.cjs</c> holds the same pins (and draws every picture again) where the PNGs are LFS pointers.
    /// </summary>
    public class CumberlandHousesBakeTests
    {
        const string Kit = "docs/art/rigs/cmb-houses-kit/";
        const string Art = "Assets/_Project/Art/Sprites/Cumberland/Houses/";
        static readonly string[] Records =
        {
            "Assets/_Project/Data/KeyScenes/KeyScene_cmb_village.asset", "Assets/_Project/Data/KeyScenes/KeyScene_cmb_route_91.asset",
            "Assets/_Project/Data/KeyScenes/KeyScene_cmb_fork.asset", "Assets/_Project/Data/KeyScenes/KeyScene_cmb_marina_ashore.asset",
        };
        const int PixelsPerUnit = 32, GroupERows = 51, Sprites = 105, Buildings = 14, Cars = 16, CellW = 226, CellH = 146;

        /// <summary>The outline colours the look rules retired: the old rig keyline and the set-pieces kit's.</summary>
        static readonly Color32[] RetiredOutlines = { new Color32(0x1a, 0x1c, 0x22, 255), new Color32(0x10, 0x1d, 0x21, 255) };

        sealed class Pin
        {
            public string Sprite, Piece, Kind, PngSha, GlowSha, SidecarSha;
            public int Dir, W, H, PivotX, PivotY, Lights, Rows;
            public bool Building, KitPiece;
        }

        static string[][] Table(string name) =>
            File.ReadAllLines(Kit + "pins/" + name).Skip(1).Where(l => l.Length > 0).Select(l => l.TrimEnd('\r').Split('\t')).ToArray();

        static List<Pin> Pins() => Table("sprites.tsv").Select(c => new Pin
        {
            Sprite = c[0], Piece = c[1], Kind = c[2], Dir = int.Parse(c[3]), W = int.Parse(c[4]), H = int.Parse(c[5]), PivotX = int.Parse(c[6]), PivotY = int.Parse(c[7]),
            PngSha = c[8], GlowSha = c[9], SidecarSha = c[10], Building = c[11] == "1", Lights = int.Parse(c[12]), Rows = int.Parse(c[13]), KitPiece = c[14] == "1",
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
            var ids = new HashSet<string>(Records.SelectMany(RecordRowIds));
            var rows = Table("rows.tsv");
            var pins = Pins();
            Assert.That(pins.Count, Is.EqualTo(Sprites));
            var names = new HashSet<string>(pins.Select(s => s.Sprite));
            Assert.That(rows.Select(r => r[0]).Distinct().Count(), Is.EqualTo(GroupERows), "every Group E row of the four records");
            foreach (var r in rows)
            {
                Assert.That(Regex.IsMatch(r[0], "^[a-z]+\\.cmb_[a-z0-9_]+$"), r[0]);
                Assert.That(ids.Contains(r[0]), r[0] + " is a row of a record, its id unchanged");
                Assert.That(names.Contains(r[1]), r[0] + " names " + r[1]);
                Assert.That(Regex.IsMatch(r[2], "^(row|run|laid|state:(open|shut))$"), r[0] + " how " + r[2]);
            }
            // a row that is one picture points at exactly one sprite
            foreach (var g in rows.Where(r => r[2] == "row").GroupBy(r => r[0]))
                Assert.That(g.Count(), Is.EqualTo(1), g.Key + " points at one sprite");
            foreach (var s in pins.Where(s => !s.KitPiece))
                Assert.That(rows.Count(r => r[1] == s.Sprite && r[2] != "laid"), Is.GreaterThanOrEqualTo(s.Rows), s.Sprite + " rows");
            // the hedgerows are drawn run by run, and the farm gate in both its states
            Assert.That(rows.Count(r => r[2] == "run"), Is.EqualTo(7), "the two hedgerows' seven runs");
            Assert.That(rows.Where(r => r[0] == "prop.cmb_south_farm_gate").Select(r => r[1]).OrderBy(n => n),
                Is.EqualTo(new[] { "CmbHouses_FarmGate_Open_d6", "CmbHouses_FarmGate_Shut_d6" }));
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
            if (read == 0) Assert.Ignore("the sprites are LFS pointers in this checkout; cmb-houses-kit/checks/check-kit.cjs is the pin");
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
                // the street lamps are older fittings, high-pressure sodium; the houses' and garages' door lamps are incandescent porch lights
                string kind = s.Sprite.Contains("StreetLamp") ? "\"lampKind\": \"high-pressure sodium\",\\s*\"colour\": \"#ff9a3c\"" : "\"lampKind\": \"incandescent\",\\s*\"colour\": \"#ffc774\"";
                Assert.That(Regex.Matches(text, kind).Count, Is.EqualTo(s.Lights), s.Sprite + ": every lamp carries its kind and its kind's colour");
                if (s.Lights > 0 || s.Building) Assert.That(text, Does.Contain("\"era\": \"rustic\""), s.Sprite + ": the village is older houses and old street lamps, rustic (the owner's round 7)");
            }
        }

        [Test]
        public void HousesAndGarages_HaveADoor_GlowingWindows_AndANightPicture_OfTheirSize_AndNothingElseGlows()
        {
            var pins = Pins();
            Assert.That(pins.Count(s => s.Building), Is.EqualTo(Buildings), "seven houses and seven garages");
            Assert.That(pins.Where(s => s.Building).Select(s => s.Kind).Distinct().OrderBy(k => k), Is.EqualTo(new[] { "cmbGarage", "cmbHouse" }));
            foreach (var s in pins)
            {
                if (!s.Building)
                {
                    // the street lamps are lit by the game from their sidecars; no prop is painted into a night picture
                    Assert.That(s.GlowSha, Is.EqualTo("-"), s.Sprite + " has no night picture");
                    Assert.That(File.Exists(Art + s.Sprite + "_glow.png"), Is.False, s.Sprite + " has no night picture");
                    continue;
                }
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
        public void Cars_ComeInTwoBodies_TwoPaintsABody_FourFacingsEach()
        {
            var cars = Pins().Where(s => s.Kind == "cmbCar").Select(s => s.Sprite).OrderBy(n => n).ToList();
            var want = new List<string>();
            foreach (string body in new[] { "Sedan_Grey", "Sedan_Red", "Wagon_Blue", "Wagon_White" })
                foreach (int dir in new[] { 0, 2, 4, 6 })
                    want.Add("CmbHouses_Car_" + body + "_d" + dir);
            Assert.That(cars.Count, Is.EqualTo(Cars));
            Assert.That(cars, Is.EqualTo(want.OrderBy(n => n).ToList()));
        }

        [Test]
        public void TheForkBoards_AreBlank_WaitingForThePlaceNames_AndNoOtherPieceHasABoard()
        {
            var boards = new List<string>();
            foreach (var s in Pins())
                foreach (Match m in Regex.Matches(Sidecar(s.Sprite), "\"words\": (null|\"([^\"]*)\"),\\s*\"waitingFor\": (null|\"([^\"]*)\")"))
                {
                    Assert.That(m.Groups[1].Value, Is.EqualTo("null"), s.Sprite + ": the board is drawn blank");
                    Assert.That(m.Groups[4].Value, Does.Contain("owner to confirm"), s.Sprite + ": the board waits for the owner's names");
                    boards.Add(s.Sprite);
                }
            Assert.That(boards, Is.EqualTo(new[] { "CmbHouses_ForkSign", "CmbHouses_ForkSign" }), "the fork's two boards, and no other");
        }

        [Test]
        public void RoadPieces_FitTheir7mCell_AndTheStraightsFillIt()
        {
            foreach (var s in Pins().Where(s => s.Kind == "cmbRoad" && !s.Sprite.EndsWith("_Y")))
            {
                Assert.That(s.W, Is.LessThanOrEqualTo(CellW), s.Sprite + " width");
                Assert.That(s.H, Is.LessThanOrEqualTo(CellH), s.Sprite + " height");
                StringAssert.Contains("\"tiling\"", Sidecar(s.Sprite), s.Sprite + " says how it tiles");
            }
            foreach (string n in new[] { "CmbHouses_Road_Asphalt_Straight_d2", "CmbHouses_Road_Asphalt_Straight_d4" })
            {
                var s = Pins().Single(p => p.Sprite == n);
                Assert.That(new[] { s.W, s.H, s.PivotX, s.PivotY }, Is.EqualTo(new[] { CellW, CellH, CellW / 2, CellH / 2 }), n + ": the whole cell, its pivot the middle");
            }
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
            if (read == 0) Assert.Ignore("the pictures are LFS pointers in this checkout; cmb-houses-kit/checks/check-kit.cjs is the pin");
        }

        [Test]
        public void TheKitsOwnSources_AreTheOnesTheBakeRead()
        {
            // the shared kits are other work's to change; the node check holds those
            foreach (var row in Table("scripts.tsv").Where(r => r[0].StartsWith("cmb-houses-kit/") || r[0].StartsWith("Assets/")))
            {
                string path = row[0].StartsWith("Assets/") ? row[0] : "docs/art/rigs/" + row[0];
                Assert.That(File.Exists(path), path + " is missing");
                Assert.That(Sha256Hex(Lf(path)), Is.EqualTo(row[1]), path + " changed since the bake: run bake.cjs again");
            }
        }
    }
}
