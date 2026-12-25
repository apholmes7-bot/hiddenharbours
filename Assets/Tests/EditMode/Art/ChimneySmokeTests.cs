using HiddenHarbours.Art;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// The chimney plume shows only while the building it rises from shows its own picture. A building
    /// interior cuts the shell away (disables its renderer) to show the rooms, and a plume drawn over the
    /// open rooms reads as smoke inside the house.
    /// </summary>
    public class ChimneySmokeTests
    {
        [Test]
        public void ThePlumeShowsWithTheBuilding_AndHidesWhileTheShellIsCutAway()
        {
            var go = new GameObject("cottage (test)");
            try
            {
                var shell = go.AddComponent<SpriteRenderer>();
                Assert.IsTrue(ChimneySmoke.PlumeShows(shell), "the plume is hidden over a standing house");
                shell.enabled = false;
                Assert.IsFalse(ChimneySmoke.PlumeShows(shell), "the plume still draws while the shell is cut away to show the rooms");
                shell.enabled = true;
                Assert.IsTrue(ChimneySmoke.PlumeShows(shell), "the plume does not come back when he steps outside");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void APlumeWithNoBuildingAboveItAlwaysShows()
        {
            Assert.IsTrue(ChimneySmoke.PlumeShows(null));
        }

        /// <summary>Flat steps only: a billow has no pixel left out of it and none standing by itself, at any size.</summary>
        [Test]
        public void NoBillowIsBrokenUpIntoDots()
        {
            for (int n = PixelPuffs.Narrowest; n <= PixelPuffs.Widest; n += 2)
                for (int shape = 0; shape < PixelPuffs.Shapes; shape++)
                {
                    bool Ink(int x, int y) => x >= 0 && y >= 0 && x < n && y < n && PixelPuffs.ToneAt(x, y, n, shape) >= 0;
                    int ink = 0;
                    for (int y = 0; y < n; y++)
                        for (int x = 0; x < n; x++)
                        {
                            int beside = (Ink(x - 1, y) ? 1 : 0) + (Ink(x + 1, y) ? 1 : 0) + (Ink(x, y - 1) ? 1 : 0) + (Ink(x, y + 1) ? 1 : 0);
                            if (Ink(x, y)) { ink++; Assert.Greater(beside, 0, $"{n} px, shape {shape}: a dot at {x},{y}"); }
                            else Assert.Less(beside, 4, $"{n} px, shape {shape}: a hole at {x},{y}");
                        }
                    Assert.Greater(ink, n * n * 0.45f, $"{n} px, shape {shape}: hardly a billow");
                }
        }

        /// <summary>It thins by whole puffs: each swells, then shrinks away with less and less body in its paler edge,
        /// and they end one by one. The hearth smoke of a day and a night, a gale's, and the steam off the pot.</summary>
        [Test]
        public void ItThins_ByPuffsGettingSmallerAndFewer_AndPalerAtTheEnd()
        {
            ChimneySmokeConfig hearth = ChimneySmokeConfig.Default, pot = hearth;
            pot.StartSize = 0.12f;
            foreach (var (config, thick, name) in new[] { (hearth, 0.5f, "day"), (hearth, 0.33f, "night"), (hearth, 0.75f, "gale"), (pot, 0.5f, "pot") })
            {
                int most = 0, last = 0, lastBody = int.MaxValue;
                string all = "";
                for (int k = 1; k < 40; k++)
                {
                    int width = ChimneySmoke.WidthAt(in config, 1f, k / 40f, thick, out int body);
                    all += $" {width}/{body}";
                    Assert.LessOrEqual(body, width);
                    Assert.AreEqual(0, (width - body) % 2, "its edge is not even all round");
                    if (k > 24) { Assert.LessOrEqual(width, last, name + all); Assert.LessOrEqual(body, lastBody, name + all); }
                    most = Mathf.Max(most, last = width); lastBody = body;
                }
                TestContext.WriteLine(name + all);
                Assert.AreEqual(0, lastBody, name + " ends in its body, not in the paler step");
                Assert.LessOrEqual(last, Mathf.Max(PixelPuffs.Narrowest, most / 2), name);
            }
            int body = 0, end = 0, apart = 0;
            for (int n = 0, last = 0; n < 200; n++)
            {
                float share = ChimneySmoke.ShareOfLife(n);
                if (share >= 0.75f) body++;
                if (share < 1f) continue;
                end++;
                apart = Mathf.Max(apart, n - last);
                last = n;
            }
            Assert.AreEqual(200, body);
            Assert.That(end, Is.InRange(80, 120), "as many puffs at the end as at the start");
            Assert.LessOrEqual(apart, 3, "a puff left by itself at the end");
        }
    }
}
