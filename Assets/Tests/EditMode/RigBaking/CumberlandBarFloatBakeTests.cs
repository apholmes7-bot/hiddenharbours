using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace HiddenHarbours.Tests.RigBaking
{
    /// <summary>
    /// Cumberland's bar float with its bar and stage, as baked by <c>docs/art/rigs/cmb-bar-float-kit/bake.cjs</c>: the marina
    /// kit's venue family at Cumberland's plan, drawn by the wharf rig pass 2 in eight facings and cut into three parts, one for
    /// each of the plan's rows (the deck, the bar, the stage). Every pinned row is a row of the marina's record, ids unchanged.
    /// Each sheet is the pinned PNG at 32 px a metre, point filtered and uncompressed, its meta cutting its eight facings. Nothing
    /// on the float is window glass, so there is no night picture; its lamps are LED and the float's era is contemporary.
    /// The pins are <c>cmb-bar-float-kit/pins/sheets.tsv</c>, written by the bake. File reads only: no rig host.
    /// <c>cmb-bar-float-kit/checks/check-kit.cjs</c> holds the same pins (and bakes again) where the PNGs are LFS pointers.
    /// </summary>
    public class CumberlandBarFloatBakeTests
    {
        const string Kit = "docs/art/rigs/cmb-bar-float-kit/";
        const string Art = "Assets/_Project/Art/Sprites/Cumberland/BarFloat/";
        const string Record = "Assets/_Project/Data/KeyScenes/KeyScene_cmb_marina.asset";
        const int PixelsPerUnit = 32, Facings = 8, Parts = 3, ImportCap = 4096;

        static readonly string[] Rows = { "dock.cmb_bar_float", "structure.cmb_float_bar", "structure.cmb_float_stage" };

        static string[][] Pins() =>
            File.ReadAllLines(Kit + "pins/sheets.tsv").Skip(1).Where(l => l.Length > 0).Select(l => l.TrimEnd('\r').Split('\t')).ToArray();

        static string Sha256Hex(byte[] bytes)
        {
            using (var sha = SHA256.Create())
                return string.Concat(sha.ComputeHash(bytes).Select(b => b.ToString("x2")));
        }

        /// <summary>The PNG's bytes, or null when the checkout holds an LFS pointer in its place.</summary>
        static byte[] Png(string path)
        {
            Assert.That(File.Exists(path), path + " is missing");
            byte[] b = File.ReadAllBytes(path);
            return b.Length > 24 && b[0] == 0x89 && b[1] == (byte)'P' && b[2] == (byte)'N' && b[3] == (byte)'G' ? b : null;
        }

        static int BigEndian(byte[] b, int at) => (b[at] << 24) | (b[at + 1] << 16) | (b[at + 2] << 8) | b[at + 3];

        [Test]
        public void EachPlanRow_HasOnePinnedPart_AndIsARowOfTheRecord()
        {
            var pins = Pins();
            var ids = new HashSet<string>(File.ReadAllLines(Record).Where(l => l.StartsWith("  - Id: ") && !l.StartsWith("  - Id: prop.cmb_yard_")).Select(l => l.Substring(8).Trim()));
            Assert.That(pins.Length, Is.EqualTo(Parts), "one sheet a part");
            CollectionAssert.AreEquivalent(Rows, pins.Select(p => p[2]).ToArray());
            foreach (string row in Rows)
                Assert.That(ids.Contains(row), row + " is a row of the marina's record, its id unchanged");
        }

        [Test]
        public void EachSheet_IsThePinnedPicture_UnderTheCap()
        {
            foreach (var p in Pins())
            {
                int w = int.Parse(p[3]), h = int.Parse(p[4]);
                Assert.That(w, Is.LessThanOrEqualTo(ImportCap), p[0]);
                Assert.That(h, Is.LessThanOrEqualTo(ImportCap), p[0]);
                byte[] png = Png(Art + p[0]);
                if (png == null) continue;   // an LFS pointer: check-kit.cjs holds the same pins
                Assert.That(BigEndian(png, 16), Is.EqualTo(w), p[0] + " width");
                Assert.That(BigEndian(png, 20), Is.EqualTo(h), p[0] + " height");
                Assert.That(Sha256Hex(png), Is.EqualTo(p[5]), p[0] + " is the pinned picture");
            }
        }

        [Test]
        public void EachSheetMeta_CutsItsEightFacings_AtOneTexelSize()
        {
            foreach (var p in Pins())
            {
                string meta = File.ReadAllText(Art + p[0] + ".meta").Replace("\r\n", "\n");
                Assert.That(meta, Does.Contain("spritePixelsToUnits: " + PixelsPerUnit + "\n"), p[0] + " pixels per unit");
                Assert.That(meta, Does.Contain("filterMode: 0\n"), p[0] + " point filter");
                Assert.That(meta, Does.Contain("enableMipMap: 0\n"), p[0] + " no mipmaps");
                Assert.That(Regex.IsMatch(meta, "textureCompression: [1-9]"), Is.False, p[0] + " uncompressed");
                string[] sprites = p[6].Split(',');
                Assert.That(sprites.Length, Is.EqualTo(Facings), p[0] + " facings");
                foreach (string s in sprites)
                    Assert.That(meta, Does.Contain("      name: " + s + "\n"), p[0] + " cuts " + s);
            }
        }

        [Test]
        public void TheFloat_HasNoNightPicture_ItsLampsAreLed_ItsEraContemporary()
        {
            Assert.That(Directory.GetFiles(Art, "*_glow.png"), Is.Empty, "nothing on the float is window glass");
            string today = File.ReadAllText(Art + "cmbBarFloat.today.json");
            Assert.That(today, Does.Contain("\"era\": \"contemporary\""));
            int lamps = Regex.Matches(today, "\"lampKind\": \"").Count;
            Assert.That(lamps, Is.EqualTo(42), "three pendants, six stage cans, 33 festoon lamps");
            Assert.That(Regex.Matches(today, "\"lampKind\": \"LED\"").Count, Is.EqualTo(lamps), "every lamp LED");
            Assert.That(Regex.Matches(today, "\"painted\": false").Count, Is.EqualTo(lamps), "lamps are the game's to light");
        }
    }
}
