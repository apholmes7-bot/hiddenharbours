using System;
using System.IO;
using System.Linq;
using HiddenHarbours.Art;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class CoastalSheetTests
    {
#pragma warning disable CS0649
        [Serializable] class CellSize { public int w, h; }
        [Serializable] class Column { public string anim; public int frame, col; }
        [Serializable] class Sheet
        {
            public CellSize cell;
            public Vector2 pivotNormalisedBottomLeft;
            public int columns, rows, pixelsPerUnit;
            public string spriteName;
            public Column[] order;
        }
#pragma warning restore CS0649

        [TestCase("Heron","bird.great_blue_heron"),TestCase("Crow","bird.american_crow")]
        [TestCase("Eider","bird.common_eider"),TestCase("Eagle","bird.bald_eagle")]
        public void EveryCellMatchesContract(string name, string id)
        {
            string source = "docs/art/rigs/birds-2/birds/sheets/"+name;
            string path = "Assets/_Project/Art/Sprites/Creatures/"+name+".png";
            var sheet = JsonUtility.FromJson<Sheet>(File.ReadAllText(source+".contract.json"));
            Assert.IsTrue(File.ReadAllBytes(path).SequenceEqual(File.ReadAllBytes(source+".png")));
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            Assert.AreEqual(4096,imp.maxTextureSize);
            Assert.AreEqual(FilterMode.Point,imp.filterMode);
            Assert.AreEqual(TextureImporterCompression.Uncompressed,imp.textureCompression);
            Assert.IsFalse(imp.mipmapEnabled);
            var species = Resources.Load<CoastalBirdLibrary>("CoastalBirdLibrary").Species.Single(s => s.Id == id);
            Assert.AreEqual(sheet.columns*sheet.rows,species.Cells.Length);
            for (int row = 0; row < sheet.rows; row++)
            foreach (var c in sheet.order)
            {
                var sp = species.Cell(new BirdPose { State=c.anim, Frame=c.frame, Dir=row });
                Assert.IsNotNull(sp,c.anim);
                Assert.AreEqual(sheet.spriteName.Replace("<anim>",c.anim).Replace("<frame>",c.frame.ToString())
                    .Replace("<row>",row.ToString()),sp.name);
                Assert.AreEqual(32,sp.pixelsPerUnit);
                var size = new Vector2(sheet.cell.w,sheet.cell.h);
                Assert.AreEqual(new Rect(c.col*size.x,(sheet.rows-1-row)*size.y,size.x,size.y),sp.rect);
                Assert.Less(Vector2.Distance(sp.pivot,Vector2.Scale(size,sheet.pivotNormalisedBottomLeft)),.001f);
            }
        }
    }
}
