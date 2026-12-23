using System.Linq;
using HiddenHarbours.App.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class HallSquareSheetTests
    {
        [Test]
        public void Plan_ResolvesEveryPlacedCell()
        {
            var plan = new HallSquarePlan();
            foreach (var row in plan.Rows("buildings").Where(b => !b.Get("art").Has("game") || b.Get("id").Text == "ice_house")
                     .Concat(plan.Rows("addons")).Concat(plan.Rows("things")))
            {
                string id = row.Get("id").Text;
                var sprite = HallSquarePlan.SpriteFor(row);
                Assert.IsNotNull(sprite, id);
                Assert.AreEqual(32, sprite.pixelsPerUnit, id);
                if (HallSquarePlan.Key(row) is string name)
                    Assert.IsTrue(plan.Sheets.ContainsKey(name), name);
            }
            Assert.AreEqual(3, plan.Rows("trees").Count(t => t.Get("habit")?.Text == "yard"),
                "Two mountain ashes and Rose's apple await yard-grown art");
        }

        [Test]
        public void BakedCells_KeepTheirPivotsAndMatchingMaps()
        {
            var rows = HallSquareSheets.Read();
            Assert.AreEqual(82, rows.Length, "One sheet per used facing, including the shared bare winter crop bed");
            Assert.AreEqual(rows.Length, rows.Select(r => r.name).Distinct().Count());
            Assert.LessOrEqual(rows.Sum(r => r.gpuBytes), 22 * 1024 * 1024);
            foreach (var row in rows)
            {
                void Check(string path, bool colour = false)
                {
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    Assert.IsNotNull(tex, path);
                    Assert.AreEqual(row.cellW, tex.width, path);
                    Assert.AreEqual(row.cellH, tex.height, path);
                    Assert.AreEqual(FilterMode.Point, tex.filterMode, path);
                    Assert.AreEqual(1, tex.mipmapCount, path);
                    var t = (TextureImporter)AssetImporter.GetAtPath(path);
                    Assert.AreEqual(colour, t.sRGBTexture, path);
                    Assert.AreEqual(TextureImporterCompression.Uncompressed, t.textureCompression, path);
                }
                string stem = HallSquareSheets.Root + row.name;
                Check(stem + ".png", true);
                Check(HallSquareSheets.Snow + row.name + ".png");
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(stem + ".png");
                Assert.IsNotNull(sprite, stem);
                Assert.AreEqual(32, sprite.pixelsPerUnit);
                Assert.AreEqual(row.pivotUnity[0]*row.cellW, sprite.pivot.x, .01, stem);
                Assert.AreEqual(row.pivotUnity[1]*row.cellH, sprite.pivot.y, .01, stem);
                if (row.building)
                {
                    Check(stem + "_normal.png");
                    Check(stem + "_mask.png");
                }
                if (row.building || row.litPixels > 0) Check(stem + "_emit.png");
            }
        }
    }
}
