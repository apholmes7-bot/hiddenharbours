using System.IO;
using HiddenHarbours.Art;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// The night star glints (the open-sea audit, second pass: 12 to 15 px square blocks). Arithmetic and source
    /// text only; whether the night still reads dark is a plate and an eyeball.
    /// </summary>
    public class StarGlintTests
    {
        const string WaterShaderPath = "Assets/_Project/Art/Shaders/HiddenHarboursWater.shader";
        const string WaterMatPath = "Assets/_Project/Art/Materials/Water.mat";
        static readonly Vector4 Glint = new Vector4(1f, 32f, 3f, 1f);
        const float StarDensity = 7f;   // Water.mat

        [Test]
        public void ACellLightsAtMostTwoArtPixels_NotTheWholeBlock()
        {
            float n = StarGlintMath.PixelsPerCell(Glint.y, StarDensity);
            Assert.GreaterOrEqual(n, 4f, "a star cell spans several art pixels: the block the audit saw");
            foreach (bool pair in new[] { false, true })
            {
                int lit = 0;
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    if (StarGlintMath.Lit(x - 1, y - 1, pair) > 0f) lit++;
                Assert.LessOrEqual(lit, pair ? 2 : 1);
                Assert.GreaterOrEqual(lit, 1);
            }
        }

        [Test]
        public void AGlint_IsNeverBrighterThanTheStarItReplaces_SoTheNightStaysDark()
        {
            for (float s = 0f; s <= 1f; s += 0.05f)
                Assert.LessOrEqual(StarGlintMath.Glint(0.8f, 1f, StarGlintMath.Facet(s, Glint.z, 0.3f), Glint), 0.8f + 1e-6f);
        }

        [Test]
        public void AGlint_WinksWithTheSurfaceTilt()
        {
            float lo = float.MaxValue, hi = float.MinValue;
            for (float s = 0f; s <= 1f; s += 0.02f)
            {
                float f = StarGlintMath.Facet(s, Glint.z, 0.3f);
                lo = Mathf.Min(lo, f); hi = Mathf.Max(hi, f);
            }
            Assert.AreEqual(0f, lo, 1e-6f, "dark while the facet looks away");
            Assert.Greater(hi, 0.9f, "lit while it faces the sky");
        }

        [Test]
        public void ShareZero_IsTheWholeCell_Exactly()
        {
            Assert.AreEqual(0.7f, StarGlintMath.Glint(0.7f, 0f, 0f, new Vector4(0f, 32f, 3f, 1f)), 0f);
        }

        [Test]
        public void TheShaderMirrorsTheTwin()
        {
            string src = File.ReadAllText(WaterShaderPath);
            StringAssert.Contains("[branch] if (_StarGlint.x > 0.0)", src);
            StringAssert.Contains(
                "float lit = (dd.x + dd.y < 0.5) ? 1.0 : ((pair > 0.5 && dd.y < 0.5 && inCell.x - spot.x == 1.0) ? 0.6 : 0.0);", src);
            StringAssert.Contains(
                "float facet = saturate(1.0 - abs(frac(surf * _StarGlint.z + FoamHash21(cell + 3.7)) - 0.5) * 4.0);", src);
            StringAssert.Contains("star *= lerp(1.0, lit * facet * _StarGlint.w, saturate(_StarGlint.x));", src);
            StringAssert.Contains("- _StarGlint: {r: 1, g: 32, b: 3, a: 1}", File.ReadAllText(WaterMatPath));
        }
    }
}
