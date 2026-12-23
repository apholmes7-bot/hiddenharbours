using System.IO;
using System.IO.Compression;
using HiddenHarbours.Art;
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
            using var source = new MemoryStream(asset.bytes);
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
