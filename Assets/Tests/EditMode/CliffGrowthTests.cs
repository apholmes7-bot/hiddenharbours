using System.IO;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Growth = HiddenHarbours.Art.CliffWaterlineMath.Growth;
using CliffGrowth = HiddenHarbours.Art.CliffWaterlineMath.CliffGrowth;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>Owner 12 03: more weed, mussel beds and barnacles at the east wall's foot, so the foot reads apart
    /// from the face. Fixed to elevation, inside the tidal band, never up the dry face; deterministic; clumps on the
    /// ground's own texel grid (square on screen, no mixels); off unless a mix turns it on for a wall's facing.</summary>
    public class CliffGrowthTests
    {
        const string StPetersMix = "Assets/_Project/Data/Resources/CliffFaceMixes/CliffFaceMix_StPeters.asset";
        const string CliffShader = "Assets/_Project/Art/Shaders/HiddenHarboursCliffFace.shader";
        const float T = CliffWaterlineMath.TexelsPerMetre;

        static readonly CliffGrowth East = new CliffGrowth(true, -4f, -1f, 0.2f, 1f, new Vector3(0.75f, 0.6f, 0.4f),
                                                           0.5f, 4, 3);

        static int Row(float elevation) => Mathf.FloorToInt(elevation * T);
        static float At(int row) => CliffWaterlineMath.CellElevation(new Vector2(0f, row));
        static Growth Pick(in CliffGrowth g, int row, int x, int y) =>
            CliffWaterlineMath.Pick(in g, At(row), new Vector2(x, y));

        [Test]
        public void Off_DrawsNothing_SoOtherWallsAndRegionsDoNotChange()
        {
            CliffGrowth off = default;
            Assert.IsFalse(off.On);
            Assert.IsFalse(CliffGrowth.From(null, 90f).On);
            var mix = ScriptableObject.CreateInstance<CliffFaceMixDef>();
            try { Assert.IsFalse(CliffGrowth.From(mix, 90f).On, "a mix's default facing window (0, 0) is off."); }
            finally { Object.DestroyImmediate(mix); }
            Assert.AreEqual(0f, off.ShaderB.w, "the shader's on flag is 0.");
            for (int x = 0; x < 64; x++)
            for (int row = Row(-5f); row < Row(3f); row++)
                Assert.AreEqual(Growth.None, Pick(in off, row, x, row));
        }

        [Test]
        public void TheFacingWindow_HoldsTheEastWalls_AndWrapsNorth()
        {
            var east = new Vector2(45f, 135f);
            Assert.IsTrue(CliffWaterlineMath.FacesInto(90f, east));
            Assert.IsTrue(CliffWaterlineMath.FacesInto(45f, east));
            Assert.IsTrue(CliffWaterlineMath.FacesInto(135f, east));
            Assert.IsFalse(CliffWaterlineMath.FacesInto(180f, east), "a south wall is outside it.");
            Assert.IsFalse(CliffWaterlineMath.FacesInto(270f, east));
            Assert.IsTrue(CliffWaterlineMath.FacesInto(-270f, east), "bearings wrap.");
            var north = new Vector2(300f, 60f);
            Assert.IsTrue(CliffWaterlineMath.FacesInto(0f, north));
            Assert.IsTrue(CliffWaterlineMath.FacesInto(330f, north));
            Assert.IsFalse(CliffWaterlineMath.FacesInto(180f, north));
            Assert.IsFalse(CliffWaterlineMath.FacesInto(90f, Vector2.zero), "an empty window holds nothing.");
        }

        [Test]
        public void Pick_IsDeterministic_AndNothingGrowsOverTheTop()
        {
            for (int x = -40; x < 200; x += 3)
            for (int row = Row(-5f); row < Row(3f); row++)
            {
                Growth a = Pick(in East, row, x, -row);
                Assert.AreEqual(a, Pick(in East, row, x, -row), "same cell, same growth.");
                if (At(row) >= East.Top)
                    Assert.AreEqual(Growth.None, a, $"nothing on the dry face over the top (row {row}).");
            }
        }

        [Test]
        public void TheBands_GoWeedThenMusselsThenBarnacles_UpTheFace()
        {
            int weed = 0, mussel = 0, barnacle = 0;
            for (int x = 0; x < 128; x++)
            for (int y = 0; y < 8; y++)
            for (int row = Row(-4.5f); row < Row(1.5f); row++)
            {
                float e = At(row);
                Growth g = Pick(in East, row, x, y);
                if (g == Growth.None) continue;
                if (e < East.WeedTop)
                {
                    Assert.IsTrue(g == Growth.Weed || g == Growth.WeedGreen, $"weed lowest (row {row}: {g}).");
                    weed++;
                }
                else if (e < East.MusselTop)
                {
                    Assert.AreEqual(Growth.Mussel, g, $"mussels above the weed (row {row}).");
                    mussel++;
                }
                else
                {
                    Assert.AreEqual(Growth.Barnacle, g, $"barnacles above the mussels (row {row}).");
                    barnacle++;
                }
            }
            Assert.Greater(weed, 0); Assert.Greater(mussel, 0); Assert.Greater(barnacle, 0);
        }

        /// <summary>No mixels: at one elevation, a clump is whole blocks of the GROUND's texels, so where a steep wall
        /// lays many elevation rows inside one screen texel the clump does not break into one-pixel streaks.</summary>
        [Test]
        public void Clumps_AreBlocksOfGroundTexels()
        {
            const float e = -2f;   // in the weed band
            int whole = 0, frayed = 0;
            for (int bx = 0; bx < 40; bx++)
            for (int by = 0; by < 40; by++)
            {
                int on = 0;
                for (int i = 0; i < East.Cluster; i++)
                for (int j = 0; j < East.Cluster; j++)
                    if (CliffWaterlineMath.Pick(in East, e, new Vector2(bx * East.Cluster + i, by * East.Cluster + j))
                        != Growth.None) on++;
                if (on == 0) continue;
                if (on >= East.Cluster * East.Cluster / 2) whole++; else frayed++;
            }
            Assert.Greater(whole, frayed * 2, "a picked block is mostly filled: a clump, not a scatter of single texels.");
        }

        [Test]
        public void Cover_IsFullAtTheFoot_AndThinsUpward_InFlatSteps()
        {
            Assert.AreEqual(1f, CliffWaterlineMath.GrowthDensity(in East, East.Foot), 1e-6f);
            Assert.AreEqual(1f, CliffWaterlineMath.GrowthDensity(in East, East.Foot - 1f), 1e-6f, "full under the foot.");
            Assert.AreEqual(1f - East.Thinning, CliffWaterlineMath.GrowthDensity(in East, East.Top), 1e-6f);
            float previous = 1f;
            int distinct = 0;
            for (float e = East.Foot; e <= East.Top; e += 1f / T)
            {
                float d = CliffWaterlineMath.GrowthDensity(in East, e);
                Assert.LessOrEqual(d, previous + 1e-6f, "never thicker higher up.");
                if (d < previous - 1e-6f) distinct++;
                previous = d;
            }
            Assert.LessOrEqual(distinct, East.Steps, "flat steps, not a ramp.");

            // Within the weed band the low rows carry more than the high rows.
            int low = 0, high = 0;
            for (int x = 0; x < 256; x++)
            for (int y = 0; y < 16; y++)
            {
                if (CliffWaterlineMath.Pick(in East, -3.8f, new Vector2(x, y)) != Growth.None) low++;
                if (CliffWaterlineMath.Pick(in East, -1.2f, new Vector2(x, y)) != Growth.None) high++;
            }
            Assert.Greater(low, high, "denser near the foot, thinning up the band.");
        }

        [Test]
        public void StPeters_GrowsOnTheEastWallsOnly_InsideTheTidalBand()
        {
            var mix = AssetDatabase.LoadAssetAtPath<CliffFaceMixDef>(StPetersMix);
            Assert.IsNotNull(mix, StPetersMix);
            Assert.IsTrue(CliffGrowth.From(mix, 90f).On, "an east facing wall grows it.");
            Assert.IsFalse(CliffGrowth.From(mix, 180f).On, "the south wall does not change.");
            Assert.IsFalse(CliffGrowth.From(mix, 270f).On);

            float springLow = StPetersBuilder.TideMean - StPetersBuilder.TideAmplitude;
            float springHigh = StPetersBuilder.TideMean + StPetersBuilder.TideAmplitude;
            float neapHigh = StPetersBuilder.TideMean + StPetersBuilder.TideAmplitude * GameConfig.DefaultNeapAmplitudeFraction;
            CliffGrowth g = CliffGrowth.From(mix, 90f);
            Assert.LessOrEqual(g.Foot, springLow, "full cover from the steep wall's toe up past spring low.");
            Assert.Less(g.Foot, g.WeedTop); Assert.Less(g.WeedTop, g.MusselTop); Assert.Less(g.MusselTop, g.Top);
            Assert.Less(g.Top, springHigh, "never above the tide's reach: the rub band, not the dry face.");
            Assert.LessOrEqual(g.Top, neapHigh + 1f / T, "about the neap high water mark.");
        }

        [Test]
        public void TheShader_IsTheTwinTheTestsDrive()
        {
            string src = File.ReadAllText(Path.Combine(Path.GetDirectoryName(Application.dataPath), CliffShader));
            StringAssert.Contains("CliffHash(block, 11.0) < saturate(_GrowthB.x) * density", src, "weed by block.");
            StringAssert.Contains("CliffHash(block, 14.0) < saturate(_GrowthB.y) * density", src, "mussels by block.");
            StringAssert.Contains("CliffHash(cell, 16.0) < saturate(_GrowthB.z) * density", src, "barnacles by cell.");
            StringAssert.Contains("CliffHash(cell, 12.0) < "
                                  + CliffWaterlineMath.ClusterFrayKeep.ToString("0.0#", System.Globalization.CultureInfo.InvariantCulture),
                                  src, "ClusterFrayKeep.");
            StringAssert.Contains("ceil(f * steps) / steps", src, "GrowthDensity's flat steps.");
            StringAssert.Contains("if (e >= _Growth.w) return 0.0;", src, "nothing over the top.");
            StringAssert.Contains("floor(gridW * CLIFF_TEXELS_PER_METRE)", src, "clumps on the ground's texel grid.");
            int growthAt = src.IndexOf("float growth = CliffGrowthPick(", System.StringComparison.Ordinal);
            int drownAt = src.IndexOf("float drown = submergence", System.StringComparison.Ordinal);
            Assert.Greater(growthAt, 0); Assert.Greater(drownAt, 0);
            Assert.Less(growthAt, drownAt, "growth is drawn before the drown tint, so it darkens under water.");
        }
    }
}
