using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using HiddenHarbours.Environment;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class PorpoiseSheetTests
    {
#pragma warning disable CS0649 // JsonUtility reads the rig's manifest.
        [Serializable] class Contract { public Sheet[] sheets; }
        [Serializable] class Cell { public int w, h; }
        [Serializable] class Sheet
        {
            public string sheet, look, rgbaSha256;
            public int rows, columns, width, height;
            public Cell cell;
            public Vector2 pivotTopLeft;
        }
#pragma warning restore CS0649

        [TestCase("HarbourPorpoise", 5)]
        [TestCase("SeaMarks", 2)]
        public void ImportedCellsAndPixelsMatchRig(string rig, int count)
        {
            string path = "docs/art/rigs/sea-mammals-1/contracts/" + rig + ".contract.json";
            var sheets = JsonUtility.FromJson<Contract>(File.ReadAllText(path)).sheets
                .Where(s => rig != "SeaMarks" || s.sheet == "SeaMark_ring_small.png" || s.sheet == "SeaMark_wake_small.png").ToArray();
            Assert.AreEqual(count, sheets.Length);
            foreach (var s in sheets)
            {
                string asset = "Assets/_Project/Art/Sprites/Creatures/" + s.sheet;
                var importer = (TextureImporter)AssetImporter.GetAtPath(asset);
                Assert.AreEqual(s.look != "height", importer.sRGBTexture);
                Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression);
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(asset);
                Assert.AreEqual(FilterMode.Point, texture.filterMode);
                Assert.AreEqual(1, texture.mipmapCount);
                Assert.AreEqual(s.width, texture.width);
                Assert.AreEqual(s.height, texture.height);
                Assert.AreEqual(s.width, s.columns * s.cell.w);
                Assert.AreEqual(s.height, s.rows * s.cell.h);
                var source = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                try
                {
                    Assert.IsTrue(source.LoadImage(File.ReadAllBytes(asset)));
                    var pixels = source.GetPixels32();
                    var rgba = new byte[pixels.Length * 4];
                    for (int i = 0; i < pixels.Length; i++)
                    {
                        var c = pixels[(s.height - 1 - i / s.width) * s.width + i % s.width];
                        rgba[4*i] = c.r;
                        rgba[4*i+1] = c.g;
                        rgba[4*i+2] = c.b;
                        rgba[4*i+3] = c.a;
                    }
                    using var sha = SHA256.Create();
                    Assert.AreEqual(s.rgbaSha256, BitConverter.ToString(sha.ComputeHash(rgba)).Replace("-", "").ToLowerInvariant(), asset);
                }
                finally { UnityEngine.Object.DestroyImmediate(source); }
                if (s.look == "height") continue;
                var cells = AssetDatabase.LoadAllAssetsAtPath(asset).OfType<Sprite>()
                    .OrderByDescending(x => x.rect.y).ThenBy(x => x.rect.x).ToArray();
                Assert.AreEqual(s.rows * s.columns, cells.Length);
                for (int i = 0; i < cells.Length; i++)
                {
                    var sprite = cells[i];
                    Assert.AreEqual(32, sprite.pixelsPerUnit);
                    Assert.AreEqual(new Rect(i % s.columns * s.cell.w, (s.rows - 1 - i / s.columns) * s.cell.h,
                        s.cell.w, s.cell.h), sprite.rect);
                    Assert.AreEqual(s.pivotTopLeft.x, sprite.pivot.x, .001);
                    Assert.AreEqual(s.cell.h - s.pivotTopLeft.y, sprite.pivot.y, .001);
                }
            }
        }

        [Test]
        public void AllHeadingsAndMarksAreWired()
        {
            var animal = Resources.Load<SeaMammalDef>("SeaMammals/HarbourPorpoise");
            foreach (SwimStroke stroke in Enum.GetValues(typeof(SwimStroke)))
            {
                var clip = animal.Clip(stroke);
                Assert.AreEqual(8 * clip.Depth.Length, clip.Pictures.Length);
                for (int i = 0; i < clip.Pictures.Length; i++)
                {
                    var cell = clip.Pictures[i];
                    Assert.IsNotNull(cell.Under, stroke + " " + i);
                    Assert.AreEqual(clip.Depth[i % clip.Depth.Length], cell.AxisDepth, .0001);
                    if (stroke == SwimStroke.Roll || stroke == SwimStroke.Dive)
                    {
                        Assert.AreEqual(cell.Above.rect, cell.Under.rect);
                        Assert.IsNotNull(cell.Height);
                        Assert.AreEqual(-1, cell.Zero);
                        Assert.AreEqual(1.6f, cell.Range);
                    }
                    else Assert.AreEqual(cell.Under.rect, cell.Deep.rect);
                }
            }
            Assert.AreEqual(32, animal.Wake.Frames.Length);
            Assert.AreEqual(6, animal.Ring.Frames.Length);
            Assert.IsTrue(animal.Wake.Frames.Concat(animal.Ring.Frames).All(s => s != null));
            Assert.IsNull(animal.Ring.At(0, 1.2, false));
        }
    }
}
