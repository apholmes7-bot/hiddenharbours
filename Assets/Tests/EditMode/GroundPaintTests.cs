using System.IO;
using System.IO.Compression;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using UnityEditor;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class GroundPaintTests
    {
        [TestCase("StPeters", 1040)]
        [TestCase("NineMileCreek", 1120)]
        [TestCase("Cumberland", 1120)]
        [TestCase("RicePoint", 720)]
        public void VisualLayer_HasOneSlotPerCellAndAllThreeSteps(string region, int height)
        {
            var asset = Resources.Load<TextAsset>("GroundPaint/" + region + "SplatA");
            Assert.IsNotNull(asset);
            using var source = new MemoryStream(System.Convert.FromBase64String(asset.text));
            using var unzip = new GZipStream(source, CompressionMode.Decompress);
            using var reader = new BinaryReader(unzip);
            int count = 1520 * height;
            byte[] pixels = reader.ReadBytes(count);
            Assert.AreEqual(count, pixels.Length);
            Assert.AreEqual(-1, unzip.ReadByte());
            var bins = new int[256];
            foreach (byte p in pixels) bins[p]++;
            foreach (int slot in new[] { 0, 18, 21, 22, 23 })
            {
                int total = 0;
                for (int step = 1; step <= 3; step++)
                {
                    int mark = 4 * slot + step;
                    if (slot == 0) Assert.Positive(bins[mark]);
                    total += bins[mark];
                    bins[mark] = 0;
                }
                if (slot != 23 || region == "StPeters") Assert.Positive(total, region + " slot " + slot);
            }
            for (int mark = 1; mark < bins.Length; mark++) Assert.Zero(bins[mark], "invalid paint " + mark);
        }

        [Test]
        public void ShoreGrowth_UsesTheSameSitesAsTheOriginalTwentyOneChannels()
        {
            var inputs = StPetersLayerRefresh.LoadShoreGrowthInputs();
            var extended = StPetersLayerRefresh.PlanShoreGrowth(inputs);
            var maps = new Color32[6][];
            for (int i = 0; i < maps.Length; i++)
                maps[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(TerrainSplatAssets.PathOf(i)).GetPixels32();
            foreach (var f in maps[5])
                if ((f.g | f.b | f.a) != 0) Assert.Fail("The original map now carries visual-only paint.");

            var size = StPetersBuilder.RegionWorldSize;
            var min = StPetersBuilder.RegionWorldCenter - size * 0.5f;
            inputs.Ground = p =>
            {
                int x = Mathf.FloorToInt((p.x - min.x) / size.x * 1520);
                int y = Mathf.FloorToInt((p.y - min.y) / size.y * 1040);
                int most = 0, best = -1;
                if (x >= 0 && y >= 0 && x < 1520 && y < 1040)
                    for (int slot = 0; slot < 21; slot++)
                    {
                        int weight = maps[slot / 4][y * 1520 + x][slot % 4];
                        if (weight > most) { most = weight; best = slot; }
                    }
                if (best >= 0) return TerrainSplatBrush.MaterialNames[best];
                var band = StPetersShoreMap.MaterialAt(inputs.Terrain, p);
                return band == ShoreMaterial.None ? "None" : TerrainSplatBrush.MaterialNames[(int)band - 1];
            };
            var original = StPetersLayerRefresh.PlanShoreGrowth(inputs);
            TestContext.WriteLine($"Original shore sites {original.Count}, extended {extended.Count}, walls {inputs.Walls.Count}");
            CollectionAssert.AreEqual(original.ConvertAll(s => (s.Name, s.At)), extended.ConvertAll(s => (s.Name, s.At)));
        }

        [TestCase(14)]
        [TestCase(28)]
        public void Calendar_TurnsAcrossEveryBoundaryIncludingSpring(int days)
        {
            for (int i = 0; i < 4; i++)
            {
                var early = TerrainSplatSurface.GroundYear((i + .5) * days, days, 78);
                var turn = TerrainSplatSurface.GroundYear((i + .875) * days, days, 78);
                var next = TerrainSplatSurface.GroundYear((i + 1) * days, days, 78);
                Assert.AreEqual(((i + 3) % 4) * 78, early.x);
                Assert.AreEqual(0, early.z);
                Assert.AreEqual(.5f, turn.z, 1e-5f);
                Assert.AreEqual(next.x, turn.y);
                Assert.AreEqual(0, next.z);
            }
        }
    }
}
