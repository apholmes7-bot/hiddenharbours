#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class NmcTownArtTests
    {
        const string Rig = "docs/art/rigs/nine-mile-creek-1/";
        const string Folder = "Assets/_Project/Art/Sprites/NmcTown/";
#pragma warning disable CS0649
        [Serializable] class Lamp { public float[] atM; public float reachM; public string colour; }
        [Serializable] class Picture
        {
            public string name, kind;
            public int w, h;
            public float[] pivotPx, footprintM;
            public Lamp[] lamps;
        }
        [Serializable] class Manifest { public Picture[] pictures; }
        [Serializable] class Piece { public string role, picture; public float[] foot; public int dir; }
        [Serializable] class Plan { public Piece[] pieces; }
#pragma warning restore CS0649
        static Picture[] Pictures => JsonUtility.FromJson<Manifest>(File.ReadAllText(Rig + "manifest.json")).pictures;

        [Test]
        public void WholeKitKeepsItsPixelGridAndGroundPoints()
        {
            var pictures = Pictures;
            Assert.AreEqual(374, pictures.Select(p => p.name).Distinct().Count());
            foreach (var p in pictures)
            {
                string path = Folder + p.name + ".png";
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                Assert.IsNotNull(sprite, path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression, path);
                Assert.AreEqual(FilterMode.Point, importer.filterMode, path);
                Assert.IsFalse(importer.mipmapEnabled, path);
                Assert.AreEqual(32, sprite.pixelsPerUnit, path);
                Assert.AreEqual(new Vector2(p.w, p.h), sprite.rect.size, path);
                Assert.Less(Vector2.Distance(sprite.pivot, new Vector2(p.pivotPx[0], p.h - p.pivotPx[1])), .001f, path);
            }
        }

        [Test]
        public void BuildingPairsMatchThePlanAndHaveValidLampSockets()
        {
            var all = Pictures.ToDictionary(p => p.name);
            var buildings = new[] { "MainStreet", "Wharf" }.SelectMany(side =>
                JsonUtility.FromJson<Plan>(File.ReadAllText(Rig + "plan/nmc" + side + ".plan.json")).pieces)
                .Where(p => p.role == "building").ToArray();
            Assert.AreEqual(26, buildings.Length);
            foreach (var b in buildings)
            {
                Assert.AreEqual(4, b.dir);
                var p = all[b.picture];
                CollectionAssert.AreEqual(b.foot, p.footprintM, p.name);
                var night = all[p.name + "_night"];
                Assert.AreEqual((p.w, p.h), (night.w, night.h), p.name);
                CollectionAssert.AreEqual(p.pivotPx, night.pivotPx);
                Assert.AreEqual(p.name == "nmTown_east_row", p.lamps.Length == 0, p.name);
            }
            foreach (var p in all.Values)
                foreach (var l in p.lamps ?? Array.Empty<Lamp>())
                {
                    Assert.AreEqual(3, l.atM.Length, p.name);
                    Assert.Greater(l.atM[2], 0, p.name);
                    Assert.Greater(l.reachM, 0, p.name);
                    Assert.True(ColorUtility.TryParseHtmlString(l.colour, out _), p.name);
                }
        }
    }
}
#endif
