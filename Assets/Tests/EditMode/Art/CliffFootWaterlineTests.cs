using System.IO;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Art;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// The cliff's waterline goes out with the tide (owner 2026-12-07: <i>"look at the cliffs lower edge with tide
    /// out, i think i still see the water line which should be out with the tide"</i>).
    ///
    /// <para>The face compared its own elevation with the sea and drew its foam collar wherever the two crossed. At
    /// St Peters' south cliff the plan toe lies in the plunge (about -3.2 m), but the face's toe is DRAWN several
    /// metres down screen, over foreshore that stands above low water, so at -2.2 m a white line ran along the foot
    /// over dry weed and sand. The face now asks the seabed the water draws: the line shows only where water is drawn
    /// where it falls, and the foot dissolves only where water is drawn behind it. These tests pin the twin, its
    /// agreement with the seabed publisher's packing, and the shader's use of both gates.</para>
    /// </summary>
    public class CliffFootWaterlineTests
    {
        private const string CliffShaderPath = "Assets/_Project/Art/Shaders/HiddenHarboursCliffFace.shader";

        // A seabed over a 10 m square at (0, 0), elevation -4..+6 m (the WaterSurface defaults), bound.
        private static readonly Vector4 Rect = new Vector4(0f, 0f, 10f, 10f);
        private static readonly Vector4 Range = new Vector4(-4f, 6f, 0.5f, 1f);

        private static float Bed01(float elevation) => (elevation - Range.x) / (Range.y - Range.x);

        private static string ShaderSource()
        {
            string path = Path.Combine(Application.dataPath, "..", CliffShaderPath);
            Assert.IsTrue(File.Exists(path), $"missing: {CliffShaderPath}");
            return File.ReadAllText(path);
        }

        [Test]
        public void AtLowWater_ADryForeshore_CarriesNoLine()
        {
            // The south cliff's picture: foreshore at -1.9 m drawn below the toe, the sea at -2.2 m.
            float foreshore = Bed01(-1.9f);
            Assert.IsFalse(CliffWaterlineMath.SeaDrawnAt(new Vector2(5f, 5f), -2.2f, Rect, Range, _ => foreshore),
                "the bed stands above the sea, so no water is drawn there and the face may draw no line over it.");
            Assert.IsTrue(CliffWaterlineMath.SeaDrawnAt(new Vector2(5f, 5f), -1.2f, Rect, Range, _ => foreshore),
                "once the tide is over the bed the water is drawn there and the line belongs.");
        }

        [Test]
        public void TheLine_GoesOutAndComesBackWithTheTide()
        {
            // One bed, the tide swept from spring low to spring high: the line is drawn exactly while the sea stands
            // over the bed, so it leaves as the water leaves and returns with it.
            float bed = -0.75f, b01 = Bed01(bed);   // half way between two sampled tides, so no tie
            for (int i = 0; i <= 44; i++)
            {
                float tide = -2.2f + 0.1f * i;
                Assert.AreEqual(tide > bed,
                    CliffWaterlineMath.SeaDrawnAt(new Vector2(2f, 8f), tide, Rect, Range, _ => b01),
                    $"tide {tide:0.00} m over a bed at {bed} m");
            }
        }

        [Test]
        public void WithoutASeabed_TheFaceDrawsAsBefore()
        {
            // Unbound (an art scene, a fixture, a region with no height map) and outside the rect both read as deep,
            // the water's own no-height-map contract: the gate is then an exact passthrough.
            Assert.IsTrue(CliffWaterlineMath.SeaDrawnAt(new Vector2(5f, 5f), -2.2f, Rect, Vector4.zero, _ => 1f));
            Assert.IsTrue(CliffWaterlineMath.SeaDrawnAt(new Vector2(5f, 5f), -2.2f, Rect, Range, null));
            Assert.IsTrue(CliffWaterlineMath.SeaDrawnAt(new Vector2(-1f, 5f), -2.2f, Rect, Range, _ => 1f));
            Assert.IsTrue(CliffWaterlineMath.SeaDrawnAt(new Vector2(5f, 11f), -2.2f, Rect, Range, _ => 1f));
        }

        [Test]
        public void TheTwin_ReadsTheSeabedAsItsPublisherPacksIt()
        {
            // Publish a real seabed and read the globals back: min in x, max in y, bound in w, rect as min and size.
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            try
            {
                tex.SetPixels(new[] { Color.black, Color.black, Color.black, Color.black });
                tex.Apply();
                SeabedGlobals.Publish(tex, new Vector2(10f, 20f), new Vector2(30f, 40f), -4f, 6f, 0.5f);
                Vector4 rect = Shader.GetGlobalVector(SeabedGlobals.Rect);
                Vector4 range = Shader.GetGlobalVector(SeabedGlobals.Range);
                // r = 0.25 decodes to -1.5 m: dry under a -2.2 m sea, wet under a -1.2 m one.
                Assert.IsFalse(CliffWaterlineMath.SeaDrawnAt(new Vector2(25f, 40f), -2.2f, rect, range, _ => 0.25f));
                Assert.IsTrue(CliffWaterlineMath.SeaDrawnAt(new Vector2(25f, 40f), -1.2f, rect, range, _ => 0.25f));
                // Just outside the published rect reads as deep.
                Assert.IsTrue(CliffWaterlineMath.SeaDrawnAt(new Vector2(9f, 40f), -2.2f, rect, range, _ => 0.25f));
            }
            finally
            {
                SeabedGlobals.PublishUnset();
                Object.DestroyImmediate(tex);
            }
        }

        [Test]
        public void TheLineStep_LandsOnTheSeaLevelRow()
        {
            // Elevation rising 0.05 m a pixel up the screen and 0.01 m a pixel across it.
            var grad = new Vector2(0.01f, 0.05f);
            foreach (float submergence in new[] { -1.5f, -0.2f, 0f, 0.4f, 2.0f })
            {
                Vector2 step = CliffWaterlineMath.LineStep(grad, submergence);
                Assert.AreEqual(submergence, Vector2.Dot(grad, step), 1e-5f,
                    "stepping along the gradient changes the elevation by exactly the submergence.");
            }
            Assert.AreEqual(Vector2.zero, CliffWaterlineMath.LineStep(Vector2.zero, 1f), "a flat gradient does not step.");
        }

        [Test]
        public void ALineOverHiddenWater_IsNotDressed()
        {
            // The south cliff's last fleck: the line row falls over the plunge's water (hidden behind solid rock),
            // but the row just under it, where the foot would open, stands over dry foreshore. No visible water.
            float plunge = Bed01(-3.0f), foreshore = Bed01(-1.9f);
            bool atLine = CliffWaterlineMath.SeaDrawnAt(new Vector2(5f, 6f), -2.2f, Rect, Range, _ => plunge);
            bool atOpening = CliffWaterlineMath.SeaDrawnAt(new Vector2(5f, 5f), -2.2f, Rect, Range, _ => foreshore);
            Assert.IsTrue(atLine);
            Assert.IsFalse(CliffWaterlineMath.LineIsDressed(atLine, atOpening));
            Assert.IsTrue(CliffWaterlineMath.LineIsDressed(true, true));
            // The opening is the wider of the material's dissolve and collar (0.5 and 0.16 on the shipped material).
            Assert.AreEqual(0.5f, CliffWaterlineMath.LineOpeningMetres(0.5f, 0.16f), 1e-6f);
            Assert.AreEqual(0.3f, CliffWaterlineMath.LineOpeningMetres(0f, 0.3f), 1e-6f);
            Assert.AreEqual(0f, CliffWaterlineMath.LineOpeningMetres(-1f, -1f), 1e-6f);
        }

        [Test]
        public void ABeachInFrontBuriesTheFoot_AndTheSlopeUnderAFaceDoesNot()
        {
            Assert.IsTrue(CliffWaterlineMath.Buried(-3f, 0.6f, 0.2f, 1f), "a fan of gravel lies on in front");
            Assert.IsFalse(CliffWaterlineMath.Buried(1.2f, 2f, -0.4f, 0f), "the slope under a face falls away in front");
            Assert.IsFalse(CliffWaterlineMath.Buried(-1f, -0.95f, -0.8f, 0f), "a toe that stands on its ground is not cut");
            Assert.IsFalse(CliffWaterlineMath.Buried(4f, 5.5f, 5.5f, 0f), "a face turned sideways keeps its brow");
            string src = System.IO.File.ReadAllText("Assets/_Project/Art/Shaders/HiddenHarboursCliffFace.shader");
            foreach (var (name, v) in new[] { ("AHEAD", CliffWaterlineMath.BuriedAhead), ("LEAST", CliffWaterlineMath.BuriedLeast),
                                              ("RAGGED", CliffWaterlineMath.BuriedRagged), ("TOP", CliffWaterlineMath.BuriedTop) })
                StringAssert.Contains("#define CLIFF_BURIED_" + name + " " + v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), src);
        }

        [Test]
        public void TheShader_GatesTheLineAndTheFootOnTheDrawnSea()
        {
            string src = ShaderSource();
            // The same three globals SeabedGlobals publishes, read the way the water decodes them.
            StringAssert.Contains("TEXTURE2D(_HHSeabedTex)", src);
            StringAssert.Contains("float4 _HHSeabedRect;", src);
            StringAssert.Contains("float4 _HHSeabedRange;", src);
            StringAssert.Contains("if (_HHSeabedRange.w < 0.5) return true;", src, "unbound reads as deep: a passthrough.");
            StringAssert.Contains("lerp(_HHSeabedRange.x, _HHSeabedRange.y,", src);
            StringAssert.Contains("return bed < seaElevation;", src);
            // Both gates, judged against the column's own drawn sea.
            StringAssert.Contains("bool seaHere = CliffSeaDrawnAt(cellWorld, cellWaterline.y);", src);
            StringAssert.Contains("bool seaAtLine = CliffSeaDrawnAt(lineWorld, cellWaterline.y)", src);
            StringAssert.Contains("&& CliffSeaDrawnAt(openWorld, cellWaterline.y);", src,
                "the line is dressed only where the foot also opens onto drawn water just under it.");
            StringAssert.Contains("float opening = max(max(_WetFadeMetres, _FoamCollarMetres), 0.0);", src);
            StringAssert.Contains("CliffWaterlineLineStep(elevGrad, submergence)", src);
            StringAssert.Contains("CliffWaterlineLineStep(elevGrad, submergence - opening)", src);
            // The foot drowns and dissolves only over drawn water; the line's dressing only where the line has water.
            StringAssert.Contains("float drown = submergence > 0.0 && seaHere", src);
            StringAssert.Contains("if (submergence > 0.0 && _WetFadeMetres > 0.0 && seaHere)", src);
            StringAssert.Contains("if (band > 0.0 && above >= 0.0 && seaAtLine)", src);
            StringAssert.Contains("if (_WeedMetres > 0.0 && seaAtLine &&", src);
            StringAssert.Contains("if (_BarnacleMetres > 0.0 && seaAtLine &&", src);
            StringAssert.Contains("if (collar > 0.0 && seaAtLine)", src, "the foam collar shows only where water is drawn.");
            // Derivatives are taken outside the waterline branch.
            int grad = src.IndexOf("float2 elevGrad = float2(ddx(IN.waterline.x), ddy(IN.waterline.x));", System.StringComparison.Ordinal);
            int branch = src.IndexOf("if (_WaterlineStrength > 0.001 && _HHSeaLevelWorld.w > 0.5 && cellWaterline.z > 0.5)", System.StringComparison.Ordinal);
            Assert.Greater(grad, 0); Assert.Greater(branch, grad, "the elevation gradient must be taken before the branch.");
        }
    }
}
