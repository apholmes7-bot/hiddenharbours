using System;
using System.Linq;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;

namespace HiddenHarbours.Tests.Art.EditMode
{
    public class PlantYearTests
    {
        [Test]
        public void SummerAlwaysReturnsOriginalSpriteAndFieldCell()
        {
            foreach (int per in new[] { 1, 7, 28, 35 })
            for (int i = 0; i < 100; i++)
            foreach (double u in new[] { 0d, .5, .99999 })
            {
                double t = i / 100.0;
                Assert.AreEqual(PlantYear.Picture.Original, PlantYear.At(per * (1+t), per, u, 1));
                Assert.AreEqual(1, PlantYear.FieldSeason((int)Season.HighSummer, t, u));
            }
        }

        [Test]
        public void FootAndSeedGiveRepeatableStaggerAndCalendarWrap()
        {
            var numbers = Enumerable.Range(0, 30).Select(x => TreeSeasonClock.PlacementKey(x, 2))
                .Select(k => TreeSeasonClock.TreeNumber(17, k)).ToArray();
            var pictures = numbers.Select(u => PlantYear.At(58, 28, u, 0)).ToArray();
            Assert.AreEqual(2, pictures.Distinct().Count());
            for (int x = 0; x < numbers.Length; x++)
            {
                string key = TreeSeasonClock.PlacementKey(x, 2);
                Assert.AreEqual(numbers[x], TreeSeasonClock.TreeNumber(17, key));
                Assert.AreNotEqual(numbers[x], TreeSeasonClock.TreeNumber(18, key));
                Assert.AreEqual(pictures[x], PlantYear.At(170, 28, numbers[x], 0));
            }
            Assert.AreEqual(PlantYear.Picture.Bare, PlantYear.At(97,28,.5,0));
            Assert.AreEqual(PlantYear.Picture.Snow, PlantYear.At(97,28,.5,1));
            Assert.AreEqual(PlantYear.Picture.Bud, PlantYear.At(9,28,.5,0));
            Assert.AreEqual(PlantYear.Picture.Spring, PlantYear.At(19,28,.5,0));
            Assert.AreEqual(PlantYear.Picture.Fall, PlantYear.At(71,28,.5,0));
            Assert.AreEqual(PlantYear.Picture.Dust, PlantYear.At(81,28,.5,.4f));
            Assert.AreEqual(PlantYear.Picture.Spring, PlantYear.At(21,28,.5,.25f));
        }

        [Test]
        public void GardenShapesSharePaletteRowsAndKeepTheirOriginalCellSize()
        {
            var index = JsonUtility.FromJson<PlantYear.Index>(Resources.Load<TextAsset>("GardenYearIndex").text);
            var page = Resources.Load<Texture2D>("GardenYear");
            Assert.AreEqual(FilterMode.Point, page.filterMode);
            Assert.AreEqual(1, page.mipmapCount);
            var palette = Resources.Load<Texture2D>("GardenPalette");
            Assert.AreEqual(FilterMode.Point, palette.filterMode);
            Assert.AreEqual(1, palette.mipmapCount);
            Assert.AreEqual(index.states.Length + 1, palette.height);
            Assert.LessOrEqual(palette.width, 4096);
            Assert.IsFalse(page.isReadable || palette.isReadable);
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(page));
            Assert.IsFalse(importer.sRGBTexture);
            Assert.AreEqual(TextureImporterFormat.RGBA16, importer.GetDefaultPlatformTextureSettings().format);
            var shader = Resources.Load<Shader>("GardenYearSprite");
            Assert.IsNotNull(shader);
            var material = new Material(shader);
            try
            {
                for (int pass = 0; pass < material.passCount; pass++)
                    ShaderUtil.CompilePass(material, pass, true);
                Assert.IsFalse(ShaderUtil.ShaderHasError(shader), string.Join("\n",
                    ShaderUtil.GetShaderMessages(shader).Select(m => m.message)));
            }
            finally { UnityEngine.Object.DestroyImmediate(material); }
            TestContext.WriteLine($"Garden textures {page.width}x{page.height} {page.graphicsFormat}, " +
                                  $"{palette.width}x{palette.height} {palette.graphicsFormat}");
            CollectionAssert.AreEqual(Enum.GetNames(typeof(PlantYear.Picture)).Skip(1)
                .Select(x => x.ToLowerInvariant()), index.states);
            Assert.AreEqual(96, index.rows.Select(r => r.key).Distinct().Count());
            CollectionAssert.AreEquivalent(new[] {"kitchen","basket","row","hedge","evergreen","flower","bed"},
                index.rows.Select(r => r.kind).Distinct());
            foreach (var row in index.rows)
            {
                if (row.kind == "basket")
                {
                    Assert.IsEmpty(row.cells, "Keep lamps and bridge on their original texture");
                    continue;
                }
                Assert.AreEqual(index.states.Length, row.cells.Length, row.key);
                // Autumn colours share geometry, as do clear and snowy winter.
                foreach (var pair in new[] { (0,1), (2,3), (2,4) })
                {
                    var a = row.cells[pair.Item1];
                    var b = row.cells[pair.Item2];
                    Assert.AreEqual((a.x,a.y), (b.x,b.y), row.key);
                }
                foreach (var cell in row.cells)
                {
                    Assert.Greater(cell.x, 0); Assert.Greater(cell.y, 0);
                    Assert.LessOrEqual(cell.x + row.w, page.width, row.key);
                    Assert.LessOrEqual(cell.y + row.h, page.height, row.key);
                }
            }
            var shapes = index.rows.SelectMany(r => r.cells.Select(c => new RectInt(c.x,c.y,r.w,r.h)))
                .Distinct().ToArray();
            Assert.LessOrEqual(page.width * page.height, 2048 * 1024);
            for (int i = 0; i < shapes.Length; i++)
            for (int k = 0; k < i; k++)
                Assert.IsFalse(shapes[i].Overlaps(shapes[k]));
        }

        [Test]
        public void AllFieldSpeciesDeclareFourSeasons()
        {
            var defs = AssetDatabase.FindAssets("t:PlantSpeciesDef", new[] {"Assets/_Project/Data/Plants5"});
            Assert.AreEqual(50, defs.Length);
            foreach (string guid in defs)
            {
                var def = AssetDatabase.LoadAssetAtPath<PlantSpeciesDef>(AssetDatabase.GUIDToAssetPath(guid));
                CollectionAssert.AreEquivalent(new[] {0,1,2,3},def.Cells.Select(c=>c.Season).Distinct(),def.name);
            }
            var grove = Resources.Load<SeasonalGrove>("SeasonalGrove");
            Assert.AreEqual(20, grove.Entries.Length);
            foreach (var e in grove.Entries)
            {
                Assert.IsNotNull(e.Ramps);
                CollectionAssert.AreEquivalent(e.Species.Shapes,e.Shapes.Select(s=>s.Shape));
                Assert.IsTrue(e.Shapes.All(s=>s.Sprite && s.Normal && s.Form && s.Shadow));
            }
        }
    }
}
