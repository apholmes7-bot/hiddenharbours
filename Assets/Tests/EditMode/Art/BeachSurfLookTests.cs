using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Art;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// Headless guards for the beach surf of the 12-17 audit: the band in the water is one look on every breaker
    /// (no straight cut where the shore zone ends, no opaque slab on a bar), it draws its top tone only at its fresh
    /// front and steps down and drains behind it, and the foam a wave leaves on the sand reads its own churn, frozen
    /// at its crest's time, so each wave leaves its own remnant and it never moves while it fades. CI has no GPU: these
    /// pin the twins' arithmetic, the shader's wiring and the shipped dials; the look itself is in the hand-back's
    /// before and after pictures.
    /// </summary>
    public class BeachSurfLookTests
    {
        const string ShaderPath = "Assets/_Project/Art/Shaders/HiddenHarboursWater.shader";
        const string MatPath = "Assets/_Project/Art/Materials/Water.mat";

        static string Src() => File.ReadAllText(ShaderPath, Encoding.UTF8).Replace("\r\n", "\n");
        static string Mat() => File.ReadAllText(MatPath, Encoding.UTF8).Replace("\r\n", "\n");

        static int IndexOf(string src, string needle)
        {
            int at = src.IndexOf(needle, System.StringComparison.Ordinal);
            Assert.GreaterOrEqual(at, 0, "missing: " + needle);
            return at;
        }

        // ---- the one surf look ------------------------------------------------------------------------------

        [Test]
        public void TheLook_IsTheShoreShare_FlooredByTheDial()
        {
            Assert.AreEqual(0.3f, WaterSurface.ShoreSurfLook01(0.3f, 0f), 1e-6f, "floor 0 = the shore share");
            Assert.AreEqual(1f, WaterSurface.ShoreSurfLook01(0f, 1f), 1e-6f, "floor 1 = the shore look on a bar too");
            Assert.AreEqual(0.8f, WaterSurface.ShoreSurfLook01(0.8f, 0.5f), 1e-6f, "never below the share");
            // across the old switch (share 0 -> 1 over one ramp) the look at floor 1 does not move: no seam
            for (float share = 0f; share <= 1f; share += 0.125f)
                Assert.AreEqual(1f, WaterSurface.ShoreSurfLook01(share, 1f), 1e-6f);
        }

        [Test]
        public void TheShader_WearsTheLook_WhereTheShoreShareWasRead()
        {
            string src = Src();
            int share = IndexOf(src, "surfShore = saturate(-shoreTapDepth / max(surfBeachReach, 1e-3));");
            int look = IndexOf(src, "surfLook = max(surfShore, saturate(_SurfShoreLook));");
            int box = IndexOf(src, "surfGateDepth = max(lerp(surfEvalDepth, boxDepth, surfShore), 1e-3);");
            Assert.That(share < look && look < box, "the look is read after the share; the gate's box keeps the share");
            StringAssert.Contains("bool surfEnvRead = surfGateCanOpen || surfShore > 0.0", src, "the envelope reads keep the zone (their cost)");
            StringAssert.Contains("if (surfLook > 0.0)\n                        {\n                            float churnShore = EvolvingField(", src,
                "the shore surf's cover is drawn wherever the look is worn");
            StringAssert.Contains("shoreSurf = max(shoreSurf, surfLook * saturate(_SurfShoreLook));", src);
            int zone = IndexOf(src, "float washZone = max(saturate(washOnSand), surfShore * saturate(washPresence));");
            int zoneLook = IndexOf(src, "washZone = max(washZone, surfLook * saturate(_SurfShoreLook));");
            int call = IndexOf(src, "float wakeFoam = WakeFoamCoverage(worldXY, washZone > 0.001 ? 0.5 : sheetBay, hullCrestFoam, wakeFresh);");
            Assert.That(zone < zoneLook && zoneLook < call, "the bore's residue reads the same one look");
        }

    }
}
