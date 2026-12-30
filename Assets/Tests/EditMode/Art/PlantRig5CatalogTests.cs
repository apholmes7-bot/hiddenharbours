using HiddenHarbours.Art.Editor;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace HiddenHarbours.Tests.Art.EditMode
{
    public class PlantRig5CatalogTests
    {
        [Test] public void CatalogKeysEqualThePinnedRig()
        {
            string dir = "docs/art/rigs/plants/";
            byte[] bytes = File.ReadAllBytes(dir + "plantIsoRig5.js");
            using (var sha = SHA256.Create()) Assert.That(string.Concat(sha.ComputeHash(bytes).Select(b => b.ToString("x2"))),
                Is.EqualTo("1c71a9b2eecc28b395da4ce2a932ab150c2f96ec82880774a9afc66824483833"));
            var keys = Regex.Matches(File.ReadAllText(dir + "catalog.json"), "\"key\": \"([^\"]+)\"").Cast<Match>().Select(m => m.Groups[1].Value).ToArray();
            byte[] extra = File.ReadAllBytes(dir + "afPieces.js");
            using (var sha = SHA256.Create()) Assert.That(string.Concat(sha.ComputeHash(extra).Select(b => b.ToString("x2"))),
                Is.EqualTo("9f46015cd644965c6c358d5c61715746379bc69aa55edb0696ff80a1aeae5fe8"));
            // Rig 5.1 owns all 50 keys; the pinned afPieces block now skips its two additions.
            var rig = Regex.Matches(System.Text.Encoding.UTF8.GetString(bytes), "\\{ key: '([^']+)'").Cast<Match>().Select(m => m.Groups[1].Value).ToArray();
            Assert.That(rig.Length, Is.EqualTo(50)); Assert.That(rig.Distinct().Count(), Is.EqualTo(50));
            Assert.That(keys.Length, Is.EqualTo(50)); Assert.That(keys.Distinct().Count(), Is.EqualTo(50)); Assert.That(keys, Is.EquivalentTo(rig));
        }
        [TestCase("plants", 50, 0, 5448)]
        [TestCase("plants-land-6", 39, 28, 2680)]
        public void CatalogDimensionsAndStates(string kit, int singles, int pieces, int cells)
        {
            var catalog = UnityEngine.JsonUtility.FromJson<PlantRig5Baker.Catalog>(
                File.ReadAllText("docs/art/rigs/" + kit + "/catalog.json"));
            Assert.AreEqual(singles, catalog.species.Count(s => string.IsNullOrEmpty(s.main)));
            Assert.AreEqual(pieces, catalog.species.Count(s => !string.IsNullOrEmpty(s.main)));
            Assert.AreEqual(cells, catalog.species.Sum(s => s.cells.Length));
            Assert.AreEqual(24, catalog.species.Sum(s => s.dormant.Length));
            foreach (var row in catalog.species)
            {
                foreach (var page in row.pages)
                {
                    Assert.That(page.w, Is.InRange(1, PlantRig5Baker.MaxPageSize), row.key);
                    Assert.That(page.h, Is.InRange(1, PlantRig5Baker.MaxPageSize), row.key);
                }
                foreach (var c in row.cells)
                {
                    Assert.That(c.w, Is.InRange(1, row.pages[c.page].w - c.x), row.key);
                    Assert.That(c.h, Is.InRange(1, row.pages[c.page].h - c.y), row.key);
                }
            }
        }

        [Test] public void OwnershipIsCompleteAndUnambiguous()
        {
            var kits = PlantRig5Baker.Kits;
            var expected = Directory.GetFiles(PlantRig5Baker.DefFolder, "Plant_*.asset")
                .Select(p => Path.GetFileNameWithoutExtension(p).Substring(6)).ToArray();
            var rows = PlantRig5Baker.Resolve(kits, expected);
            CollectionAssert.AreEquivalent(expected, rows.Values.Where(s => string.IsNullOrEmpty(s.main)).Select(s => s.key));
            var first = kits[0].keys.First();
            kits[0].keys = kits[0].keys.Skip(1).ToArray();
            StringAssert.Contains(first, Assert.Throws<System.InvalidOperationException>(() =>
                PlantRig5Baker.Resolve(kits, expected)).Message);
            kits[0].keys = new[] { first, first };
            StringAssert.Contains(first, Assert.Throws<System.InvalidOperationException>(() =>
                PlantRig5Baker.Resolve(kits, expected)).Message);
        }
    }
}
