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
    /// Nine Mile Creek's main street and plaza: the sprites <c>docs/art/rigs/nmc-main-street-plaza-kit/bake.cjs</c>
    /// writes for <c>keyscene.nmc_main_street</c> and <c>keyscene.nmc_plaza</c>. The node check beside the bake
    /// (<c>checks/check-kit.cjs</c>) re-draws every picture; this holds what the editor can hold without a rig host:
    /// every source is the one pinned, every piece of both records is in its scene's manifest by its own id and in
    /// the record's order, every drawn row names a sprite whose rect is its PNG, with a sidecar, and no picture
    /// carries the retired outline colour on its silhouette or a soft edge. File reads and a CPU PNG decode only.
    /// </summary>
    public class NmcTownBakeTests
    {
        const string Kit = "docs/art/rigs/nmc-main-street-plaza-kit/";
        const string Sprites = "Assets/_Project/Art/Sprites/NineMileCreek/Town/";

        static readonly (string Key, string Id, string Record, int Rows, string[] DrawnElsewhere)[] Scenes =
        {
            ("nmcMainStreet", "keyscene.nmc_main_street", "Assets/_Project/Data/KeyScenes/KeyScene_nmc_main_street.asset", 91, new[]
            {
                "structure.nmc_restaurant_bar", "vehicle.nmc_bakery_van", "vehicle.nmc_lot_pickup", "vehicle.nmc_outfitter_van",
                "vehicle.nmc_water_street_truck",
                // the shared set pieces keep the shared kit's one copy (ruled 12-05): none is baked a second time here
                "prop.nmc_square_bench_1", "prop.nmc_square_bench_2", "prop.nmc_square_bench_3", "prop.nmc_square_bench_4",
                "prop.nmc_square_picnic_1", "prop.nmc_square_picnic_2", "prop.nmc_water_street_lamp_1", "prop.nmc_water_street_lamp_2",
                "prop.nmc_water_street_lamp_3", "prop.nmc_water_street_lamp_4", "prop.nmc_water_street_lamp_5",
                "prop.nmc_water_street_lamp_6", "prop.nmc_water_street_lamp_7", "prop.nmc_route_91_town_lamp_1",
                "prop.nmc_route_91_town_lamp_2", "prop.nmc_main_street_lot_lamp_1", "prop.nmc_main_street_lot_lamp_2",
                "prop.nmc_main_street_lot_lamp_3", "prop.nmc_main_street_bench_1", "prop.nmc_main_street_bench_2",
                "prop.nmc_water_street_east_lamp_1", "prop.nmc_water_street_east_lamp_2", "prop.nmc_water_street_east_lamp_3",
                "structure.nmc_chandlery",
            }),
            ("nmcPlaza", "keyscene.nmc_plaza", "Assets/_Project/Data/KeyScenes/KeyScene_nmc_plaza.asset", 122, new[]
            {
                "structure.nmc_plaza_cannery", "structure.nmc_plaza_terrace", "structure.nmc_plaza_walkup", "vehicle.nmc_plaza_reefer",
                "vehicle.nmc_plaza_tractor",
            }),
        };

        /// <summary>The retired outline: the house keyline #1a1c22 and the light pass's own KEYLINE #101d21.</summary>
        static readonly Color32[] Outline = { new Color32(0x1a, 0x1c, 0x22, 255), new Color32(0x10, 0x1d, 0x21, 255) };

        static string Lf(string path) => File.ReadAllText(path, new UTF8Encoding(false)).Replace("\r\n", "\n");

        static string Sha256Lf(string path, Func<string, string> read = null)
        {
            string text = Lf(path);
            if (read != null) text = read(text);
            using (var sha = SHA256.Create())
                return string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(text)).Select(b => b.ToString("x2")));
        }

        static (int W, int H) PngSize(string path)
        {
            byte[] head = new byte[24];
            using (var f = File.OpenRead(path)) Assert.That(f.Read(head, 0, 24), Is.EqualTo(24), path + " is too short for a PNG");
            Assert.That(Encoding.ASCII.GetString(head, 12, 4), Is.EqualTo("IHDR"), path + " is not a PNG (an LFS pointer?)");
            int w = (head[16] << 24) | (head[17] << 16) | (head[18] << 8) | head[19];
            int h = (head[20] << 24) | (head[21] << 16) | (head[22] << 8) | head[23];
            return (w, h);
        }

        /// <summary>One manifest row: its id and its sprite (null where another route draws the piece).</summary>
        static List<(string Id, string Sprite, string Night)> Rows(string key)
        {
            string text = Lf(Sprites + key + ".today.json");
            var ids = Regex.Matches(text, "^   \"id\": \"([^\"]+)\",$", RegexOptions.Multiline);
            var sprites = Regex.Matches(text, "^   \"sprite\": (null|\"([^\"]+)\"),$", RegexOptions.Multiline);
            Assert.That(sprites.Count, Is.EqualTo(ids.Count), key + ": a sprite line per row");
            var rows = new List<(string, string, string)>();
            for (int i = 0; i < ids.Count; i++)
            {
                string sprite = sprites[i].Groups[2].Success ? sprites[i].Groups[2].Value : null;
                string night = sprite != null && File.Exists(Sprites + sprite + "_night.png") ? sprite + "_night" : null;
                rows.Add((ids[i].Groups[1].Value, sprite, night));
            }
            return rows;
        }

        static IEnumerable<string> Pictures() => Scenes.SelectMany(s => Rows(s.Key))
            .SelectMany(r => new[] { r.Sprite, r.Night }).Where(n => n != null).Distinct().OrderBy(n => n, StringComparer.Ordinal);

        [Test]
        public void EverySourceTheBakeLoadsIsTheOnePinned()
        {
            string text = Lf(Kit + "sources.json");
            var pins = Regex.Matches(text, "\"path\": \"([^\"]+)\",\\s*\"sha256Lf\": \"([0-9a-f]{64})\"");
            Assert.That(pins.Count, Is.EqualTo(12), "ten scripts and the two records");
            foreach (Match pin in pins)
            {
                string path = pin.Groups[1].Value;
                bool placed = Scenes.Any(s => s.Record == path && Placed.Contains(s.Id));
                Assert.That(Sha256Lf(path, placed ? AsBaked : (Func<string, string>)null), Is.EqualTo(pin.Groups[2].Value), path + " changed without a re-bake");
            }
        }

        /// <summary>A placed record as the bake loaded it: its placement (<c>Placed</c>, <c>PlacementIds</c>) is the
        /// editor step's to write once the bake is placed (the main street's, step 31), so it is read back as unplaced;
        /// any other change to the record is still a change the bake did not see.</summary>
        static string AsBaked(string text)
        {
            text = Regex.Replace(text, "(?m)^  Placed: 1$", "  Placed: 0");
            return Regex.Replace(text, "(?m)^  PlacementIds:\n(?:  - [^\n]*\n)+", "  PlacementIds: []\n");
        }

        /// <summary>The town bake's records the editor has placed, each by its own step: the main street (31).</summary>
        static readonly string[] Placed = { "keyscene.nmc_main_street" };

        [Test]
        public void EachManifestHoldsEveryPieceOfItsRecord_ByItsOwnIdAndInItsOrder()
        {
            foreach (var scene in Scenes)
            {
                var recordIds = Regex.Matches(Lf(scene.Record), "^  - Id: (\\S+)$", RegexOptions.Multiline).Cast<Match>().Select(m => m.Groups[1].Value).ToArray();
                var rows = Rows(scene.Key);
                Assert.That(recordIds.Length, Is.EqualTo(scene.Rows), scene.Id + " rows in the record");
                Assert.That(recordIds.Distinct().Count(), Is.EqualTo(recordIds.Length), scene.Id + " carries an id twice");
                Assert.That(rows.Select(r => r.Id), Is.EqualTo(recordIds), scene.Id + ": the manifest's ids are the record's");
                Assert.That(rows.Where(r => r.Sprite == null).Select(r => r.Id), Is.EquivalentTo(scene.DrawnElsewhere),
                    scene.Id + ": only the road fleet's, the house kits' and the shared set pieces are left to another route");
            }
        }

        [Test]
        public void TheRecordsStayUnplaced_PlacingIsTheEditorStep()
        {
            foreach (var scene in Scenes)
            {
                // a record placed by its own editor step is on, and names the rows that step stood up
                if (Placed.Contains(scene.Id))
                {
                    Assert.That(Lf(scene.Record), Does.Match("(?m)^  Placed: 1$"), scene.Id + " is placed by its own step");
                    Assert.That(Lf(scene.Record), Does.Match("(?m)^  PlacementIds:\n  - "), scene.Id + " names the rows its step placed");
                    continue;
                }
                Assert.That(Lf(scene.Record), Does.Match("(?m)^  Placed: 0$"), scene.Id + " was switched on without its placement patch");
            }
        }

        [Test]
        public void EveryDrawnRowHasASpriteWhoseRectIsItsPng_APivotInsideIt_AndASidecar()
        {
            foreach (string name in Pictures())
            {
                string png = Sprites + name + ".png";
                Assert.That(File.Exists(png), Is.True, png + " is missing");
                var (w, h) = PngSize(png);
                string meta = Lf(png + ".meta");
                var rect = Regex.Match(meta, "name: " + Regex.Escape(name) + "\n      rect:\n        serializedVersion: 2\n        x: (-?\\d+)\n        y: (-?\\d+)\n        width: (\\d+)\n        height: (\\d+)\n");
                Assert.That(rect.Success, Is.True, name + ": the meta has no sprite of this name");
                int x = int.Parse(rect.Groups[1].Value), y = int.Parse(rect.Groups[2].Value), rw = int.Parse(rect.Groups[3].Value), rh = int.Parse(rect.Groups[4].Value);
                Assert.That(x >= 0 && y >= 0 && x + rw <= w && y + rh <= h && rw > 0 && rh > 0, Is.True, name + ": the sprite's rect leaves its " + w + " x " + h + " PNG");
                Assert.That(rw == w && rh == h, Is.True, name + ": one sprite, the whole picture");
                var pivot = Regex.Match(meta, "      pivot: \\{x: ([0-9.eE+-]+), y: ([0-9.eE+-]+)\\}");
                Assert.That(pivot.Success, Is.True, name + ": no pivot");
                float px = float.Parse(pivot.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
                float py = float.Parse(pivot.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
                Assert.That(px >= 0f && px <= 1f && py >= 0f && py <= 1f, Is.True, name + ": the ground point is outside the picture");
                Assert.That(meta, Does.Contain("spritePixelsToUnits: 32\n"), name + ": not 32 px to the unit (a mixel)");
                Assert.That(meta, Does.Contain("    filterMode: 0\n"), name + ": not point filtered");
                string side = Kit + "gameplay/" + (name.EndsWith("_night") ? name.Substring(0, name.Length - 6) : name) + ".gameplay.json";
                Assert.That(File.Exists(side), Is.True, side + " is missing");
                Assert.That(Lf(side), Does.Contain("\"file\": \"" + (name.EndsWith("_night") ? name.Substring(0, name.Length - 6) : name) + ".png\""), side + " is another picture's");
            }
        }

        [Test]
        public void ANightPictureIsItsDaysSize()
        {
            foreach (string name in Pictures().Where(n => n.EndsWith("_night")))
                Assert.That(PngSize(Sprites + name + ".png"), Is.EqualTo(PngSize(Sprites + name.Substring(0, name.Length - 6) + ".png")), name);
        }

        /// <summary>
        /// Ruled 12-05: a lit sign glows in the game at night in its own colour. Its glow picture lies over the day
        /// picture (same size), every pixel clear or solid, and the day picture's sidecar names it and its signs.
        /// </summary>
        [Test]
        public void ALitSignsGlowPictureIsItsDaysSize_SolidOrClear_AndNamedInItsSidecar()
        {
            string[] glows = Directory.GetFiles(Sprites, "*_glow.png");
            Assert.That(glows.Length, Is.GreaterThan(0), "no glow picture at all");
            foreach (string file in glows)
            {
                string name = Path.GetFileNameWithoutExtension(file), day = name.Substring(0, name.Length - 5);
                Assert.That(File.Exists(Sprites + day + ".png"), Is.True, name + " has no day picture");
                Assert.That(PngSize(Sprites + name + ".png"), Is.EqualTo(PngSize(Sprites + day + ".png")), name);
                string side = Lf(Kit + "gameplay/" + day + ".gameplay.json");
                Assert.That(side, Does.Contain("\"glow\": \"" + name + ".png\""), day + "'s sidecar does not name its glow picture");
                Assert.That(side, Does.Contain("\"glowSprite\": \"" + name + "\""), day + "'s sidecar lists no lit sign");
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                try
                {
                    Assert.That(tex.LoadImage(File.ReadAllBytes(file), false), Is.True, name + " does not decode");
                    int lit = 0, soft = 0;
                    foreach (Color32 c in tex.GetPixels32())
                    {
                        if (c.a == 0) continue;
                        if (c.a == 255) lit++;
                        else soft++;
                    }
                    Assert.That(lit, Is.GreaterThan(0), name + " lights nothing");
                    Assert.That(soft, Is.EqualTo(0), name + ": a glow picture has no soft edge or halo");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(tex);
                }
            }
        }

        /// <summary>The warm-glass steps (edge, mid, centre) and the one-step-darker shade of a dim pane.</summary>
        static readonly Color32[] Glass =
        {
            new Color32(0xc8, 0x8b, 0x3d, 255), new Color32(0xe6, 0xb3, 0x5a, 255), new Color32(0xf6, 0xd6, 0x8b, 255), new Color32(0x93, 0x60, 0x2b, 255),
        };

        /// <summary>
        /// Ruled 12-05: the night picture carries warm window glass in flat steps and nothing else. No lamp, no sign
        /// light and no pool on the ground is painted in; the game lights each lamp from the sidecar's list.
        /// </summary>
        [Test]
        public void ANightPictureHoldsOnlyWarmGlass()
        {
            foreach (string name in Pictures().Where(n => n.EndsWith("_night")))
            {
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                try
                {
                    Assert.That(tex.LoadImage(File.ReadAllBytes(Sprites + name + ".png"), false), Is.True, name + " does not decode");
                    int glass = 0, other = 0;
                    foreach (Color32 c in tex.GetPixels32())
                    {
                        if (c.a == 0) continue;
                        if (c.a == 255 && Glass.Any(g => g.r == c.r && g.g == c.g && g.b == c.b)) glass++;
                        else other++;
                    }
                    Assert.That(glass, Is.GreaterThan(0), name + " lights no pane");
                    Assert.That(other, Is.EqualTo(0), name + ": pixels that are not warm glass");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(tex);
                }
            }
        }

        [Test]
        public void NoPictureCarriesTheRetiredOutlineOnItsSilhouette_OrASoftEdge()
        {
            foreach (string name in Pictures())
            {
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                try
                {
                    Assert.That(tex.LoadImage(File.ReadAllBytes(Sprites + name + ".png"), false), Is.True, name + " does not decode");
                    int w = tex.width, h = tex.height;
                    Color32[] px = tex.GetPixels32();
                    int soft = 0, outlined = 0, ink = 0;
                    for (int y = 0; y < h; y++)
                    {
                        for (int x = 0; x < w; x++)
                        {
                            Color32 c = px[y * w + x];
                            if (c.a == 0) continue;
                            ink++;
                            if (c.a != 255) soft++;
                            bool edge = x == 0 || y == 0 || x == w - 1 || y == h - 1 || px[y * w + x - 1].a == 0 || px[y * w + x + 1].a == 0
                                || px[(y - 1) * w + x].a == 0 || px[(y + 1) * w + x].a == 0;
                            if (!edge) continue;
                            foreach (Color32 o in Outline)
                                if (c.r == o.r && c.g == o.g && c.b == o.b) outlined++;
                        }
                    }
                    Assert.That(ink, Is.GreaterThan(0), name + " is empty");
                    Assert.That(soft, Is.EqualTo(0), name + ": pixels that are neither clear nor solid");
                    Assert.That(outlined, Is.EqualTo(0), name + ": silhouette pixels in the retired outline colour");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(tex);
                }
            }
        }
    }
}
