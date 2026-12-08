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
    /// Nine Mile Creek's warm-glass night windows (<c>docs/art/rigs/nmc-warm-glass/</c>). Each overlay is baked on one
    /// day picture, so when a building's kit or its day picture is re-baked the overlay must be re-baked too. The node
    /// check beside the bake catches that; this holds it in the editor's test run: every script and record the bake
    /// read is the one pinned in <c>sources.json</c>, and every day picture, overlay and lamp record is the one the
    /// overlay was baked with. File reads and a CPU PNG decode only.
    /// </summary>
    public class NmcWarmGlassSourcesTests
    {
        const string Kit = "docs/art/rigs/nmc-warm-glass/";

        static string Lf(string path) => File.ReadAllText(path, new UTF8Encoding(false)).Replace("\r\n", "\n");

        static string Hex(byte[] hash) => string.Concat(hash.Select(b => b.ToString("x2")));

        static string Sha256Lf(string path)
        {
            using (var sha = SHA256.Create()) return Hex(sha.ComputeHash(Encoding.UTF8.GetBytes(Lf(path))));
        }

        /// <summary>sha256 of the RGBA pixels, rows top to bottom (the order the bake hashes them in).</summary>
        static string Sha256Pixels(string png)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Assert.That(tex.LoadImage(File.ReadAllBytes(png)), Is.True, png + " does not decode (an LFS pointer?)");
                Color32[] px = tex.GetPixels32();
                int w = tex.width, h = tex.height;
                byte[] raw = new byte[w * h * 4];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        Color32 c = px[(h - 1 - y) * w + x]; int i = (y * w + x) * 4;
                        raw[i] = c.r; raw[i + 1] = c.g; raw[i + 2] = c.b; raw[i + 3] = c.a;
                    }
                using (var sha = SHA256.Create()) return Hex(sha.ComputeHash(raw));
            }
            finally { Object.DestroyImmediate(tex); }
        }

        [Test]
        public void EveryScriptAndRecordTheBakeReadIsTheOnePinned()
        {
            var pins = Regex.Matches(Lf(Kit + "sources.json"), "\"path\": \"([^\"]+)\",\\s*\"sha256Lf\": \"([0-9a-f]{64})\"");
            Assert.That(pins.Count, Is.GreaterThan(0), "sources.json pins nothing");
            foreach (Match pin in pins)
                Assert.That(Sha256Lf(pin.Groups[1].Value), Is.EqualTo(pin.Groups[2].Value),
                    pin.Groups[1].Value + " changed after the warm-glass bake: re-bake the overlays (node " + Kit + "bake.cjs)");
        }

        [Test]
        public void EveryOverlayStandsOnTheDayPictureItWasBakedOn()
        {
            var rows = Regex.Matches(Lf(Kit + "sources.json"),
                "\"day\": \"([^\"]+)\",\\s*\"daySha256Pixels\": \"([0-9a-f]{64})\",\\s*\"glow\": \"([^\"]+)\",\\s*\"glowSha256Pixels\": \"([0-9a-f]{64})\"");
            Assert.That(rows.Count, Is.GreaterThan(0), "sources.json lists no overlay");
            foreach (Match row in rows)
            {
                Assert.That(Sha256Pixels(row.Groups[1].Value), Is.EqualTo(row.Groups[2].Value),
                    row.Groups[1].Value + " was re-baked after its night windows: re-bake the overlays (node " + Kit + "bake.cjs)");
                Assert.That(Sha256Pixels(row.Groups[3].Value), Is.EqualTo(row.Groups[4].Value), row.Groups[3].Value + " is not the overlay the bake wrote");
            }
        }
    }
}
