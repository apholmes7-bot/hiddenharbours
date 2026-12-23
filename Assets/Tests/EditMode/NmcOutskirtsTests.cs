using System.Linq;
using HiddenHarbours.App.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class NmcOutskirtsTests
    {
        [Test]
        public void EachCutRetainsItsOwnPivotEvenOutsideTheInk()
        {
            var pictures = NmcOutskirtsLayer.Pictures().ToArray();
            Assert.AreEqual(175, pictures.Select(p => p.name).Distinct().Count());
            foreach (var (name, size, pivot) in pictures)
            {
                var s = NmcOutskirtsLayer.Load(name);
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(s));
                Assert.AreEqual(FilterMode.Point, importer.filterMode, name);
                Assert.IsFalse(importer.mipmapEnabled, name);
                Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression, name);
                Assert.AreEqual(32, s.pixelsPerUnit, name);
                Assert.AreEqual(size, s.rect.size, name);
                Assert.Less(Vector2.Distance(s.pivot, pivot), .01f, name);
            }
        }

        [Test]
        public void FeetRunNorthFromTheFrontEdge()
        {
            var feet = NmcOutskirtsLayer.Feet().ToArray();
            Assert.AreEqual(31, feet.Length);
            foreach (var (name, foot) in feet)
            {
                Assert.AreEqual(0, foot.yMin, name);
                Assert.Greater(foot.width, 0, name);
                Assert.Greater(foot.height, 0, name);
            }
            var buildings = NmcOutskirtsLayer.Buildings().ToArray();
            Assert.AreEqual(12, buildings.Length);
            foreach (var (name, front, day) in buildings)
                Assert.That(front, Is.InRange(0f, (day.pivot.y + 1f) / 32), name);
        }

        [Test]
        public void FittingOffsetsLandOnTheDrawnLenses()
        {
            var lamps = NmcOutskirtsLayer.Lamps().ToArray();
            Assert.AreEqual(13, lamps.Select(l => l.id).Distinct().Count());
            foreach (var (id, drawn, offset, height) in lamps)
            {
                Assert.Less(Vector2.Distance(drawn, offset), .001f, id);
                Assert.Greater(height, 0, id);
            }
        }
    }
}
