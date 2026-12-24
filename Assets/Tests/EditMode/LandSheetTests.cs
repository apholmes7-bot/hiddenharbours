using System.IO;
using System.Linq;
using HiddenHarbours.Environment;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class LandSheetTests
    {
        [TestCase(0, "RedFox", 64, 46, 54)]
        [TestCase(1, "SnowshoeHare", 48, 35, 43)]
        [TestCase(1, "SnowshoeHare_winter", 48, 35, 43)]
        public void CellsMatchContract(int place, string name, int size, int foot, int columns)
        {
            var animal = Resources.Load<LandAnimalLibrary>("LandAnimals").Places[place].Species;
            var cells = name.EndsWith("_winter") ? animal.WinterCells : animal.Cells;
            Assert.AreEqual(columns * 8, cells.Length);
            CheckSheet(cells[0], name);
            Assert.AreEqual(columns, animal.Habits.columns);
            for (int r = 0; r < 8; r++)
            foreach (var m in animal.Habits.motions)
            for (int f = 0; f < m.frames; f++)
            {
                int col = m.firstColumn + f;
                var cell = cells[r * columns + col];
                Assert.AreEqual($"{name.ToLowerInvariant()}_{m.state}_{f}_d{r}", cell.name);
                Assert.AreEqual(new Rect(col * size, (7 - r) * size, size, size), cell.rect);
                Assert.Less((cell.pivot - new Vector2(size / 2, size - foot)).magnitude, .001);
                Assert.AreEqual(32, cell.pixelsPerUnit);
            }
        }

        [Test]
        public void MouthsFaceSouthThroughAllSeasons()
        {
            var dens = Resources.Load<LandAnimalLibrary>("LandAnimals").DenBySeason;
            Assert.AreEqual(4, dens.Length);
            int i = 0;
            foreach (string name in new[] { "foxDen_spring", "foxDen", "foxDen_autumn", "foxDen_snow" })
            {
                var cell = dens[i++];
                CheckSheet(cell, name, "props/");
                Assert.Less((cell.pivot - new Vector2(27, 22)).magnitude, .001);
            }
        }

        static void CheckSheet(Sprite cell, string name, string source = "")
        {
            string path = "Assets/_Project/Art/Sprites/Creatures/" + name + ".png";
            string kit = "docs/art/rigs/land-animals-1/sheets/" + source + name + ".png";
            Assert.AreEqual(path, AssetDatabase.GetAssetPath(cell));
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            Assert.AreEqual(4096, importer.maxTextureSize);
            Assert.AreEqual(FilterMode.Point, importer.filterMode);
            Assert.IsFalse(importer.mipmapEnabled);
            Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression);
            if (File.Exists(kit) && new FileInfo(kit).Length > 200)
                Assert.IsTrue(File.ReadAllBytes(path).SequenceEqual(File.ReadAllBytes(kit)), path);
        }
    }
}
