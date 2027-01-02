using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using static HiddenHarbours.Tests.Art.EditMode.ShallowsFloorShaderTests;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// <b>THE SPLAT WARP</b> (terrain-fidelity 3b, seat ruling t16, option B): the splats' half-metre texels
    /// stair-step every painted edge, so the six splat reads sample a point moved by the meander, under one
    /// texel. One helper in the shared include (<c>TSA_WarpUV</c>); the ground and the floor in the shallows
    /// both pass its uv to <c>TSA_GroundWeights</c>, so the floor under the sea still reads the ground at the
    /// terrain's point (<c>ShallowsFloorShaderTests</c> pins that parity statement for statement).
    ///
    /// <para>Read from the sources: CI has no GPU. How the warped edges LOOK is the granted slot's plates.</para>
    ///
    /// <para><b>On the base</b> (4585b97e) the include has no <c>TSA_WarpUV</c>: the three source tests fail at
    /// their first assert; the mix's bound is arithmetic and holds on any base.</para>
    /// </summary>
    public sealed class TerrainSplatWarpTests
    {
        private const string ShaderDir = "Assets/_Project/Art/Shaders";
        private const string IncludePath = ShaderDir + "/Include/TerrainSplatAlbedo.hlsl";
        private const string TerrainPath = ShaderDir + "/HiddenHarboursTerrainSplat.shader";
        private const string Helper = "float2 TSA_WarpUV(float2 wpx, float2 uv)";
        private const string Weights = "void TSA_GroundWeights(";
        private const string TerrainFrag = "half4 frag (Varyings i) : SV_Target";
        private const string FloorHelper = "half4 ShallowsFloorBed(";

        /// <summary>t16: "amplitude under one texel (at most 0.9 texel of the 0.5 m splat)".</summary>
        private const double MostTexels = 0.9;

        /// <summary>The meander, as <c>TSA_GroundWeights</c> reads it: the band ladder's two octaves (the
        /// 16 m wiggle on salt 3, the 6 m detail on salt 7) over the ground's pixel grid.</summary>
        private static readonly string[] Meander =
        {
            "floatwig=TSA_VNoise(wpx/max(_BandWiggleScale,1e-3),3.0)*2.0-1.0;",
            "floatwigD=TSA_VNoise(wpx/max(_BandDetailScale,1e-3),7.0)*2.0-1.0;",
        };

        [Test]
        public void TheAmplitude_IsUnderOneTexel()
        {
            Match m = Regex.Match(Code(IncludePath),
                @"static\s+const\s+float\s+TSA_SPLAT_WARP_TEXELS\s*=\s*([0-9]*\.?[0-9]+)\s*;");
            Assert.IsTrue(m.Success, "the warp's amplitude is one named constant in the include");
            double texels = double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            Assert.That(texels, Is.GreaterThan(0.0).And.LessThanOrEqualTo(MostTexels),
                "the warp moves an edge inside its own texel, never across a category");
        }

        /// <summary>A material's pattern is shifted square by square. At the wharf beach the edge of a square cut the
        /// stones along x = 192 for more than three metres: the edge has to wander, and every shifted material
        /// has to take its square from the one place that lets it.</summary>
        [Test]
        public void ThePatternsSquares_MeetAlongNoStraightLine()
        {
            string include = Code(IncludePath);
            StringAssert.Contains("float2cell=TSA_PatternCell(wp);", Squash(Body(include, "float2 TSA_MatUV(int i, float2 wp)")));
            Assert.AreEqual(1, Count(include, "/ max\\(_DetailOffsetCellMetres") + Count(include, "= max\\(_DetailOffsetCellMetres"),
                "only the pattern's own cell reads the square's size");
            float bend = Metres(include, "TSA_EDGE_BEND_METRES"), bendEvery = Metres(include, "TSA_EDGE_BEND_EVERY");
            float stone = Metres(include, "TSA_EDGE_STONE_METRES"), stoneEvery = Metres(include, "TSA_EDGE_STONE_EVERY");

            StringAssert.Contains("p=float2(0.8*p.x-0.6*p.y,0.6*p.x+0.8*p.y);", Squash(Body(include, "float2 TSA_PatternCell(float2 wp)")));

            // The cut that was seen, then whole lines across the island, both ways.
            EdgeRunsStraightForLessThan(0.5f, 192f, -12, 0, false);
            foreach (float line in new[] { 0f, 64f }) { EdgeRunsStraightForLessThan(1f, line, -96, 96, false); EdgeRunsStraightForLessThan(1f, -line, -96, 96, true); }

            // Texel row by texel row: where the wandering point first passes the line.
            void EdgeRunsStraightForLessThan(float metres, float line, int from, int to, bool across)
            {
                int last = int.MinValue, same = 0, longest = 0, least = int.MaxValue, most = int.MinValue;
                for (int row = from * 32; row < to * 32; row++)
                {
                    float along = row / 32f; int edge = int.MinValue;
                    for (int step = -80; step <= 80 && edge == int.MinValue; step++)
                    {
                        float off = line + step / 32f, x = across ? along : off, y = across ? off : along;
                        float u = 0.8f * x - 0.6f * y, v = 0.6f * x + 0.8f * y;
                        float at = off + bend * (Noise(u / bendEvery, v / bendEvery, across ? 71f : 61f) - .5f)
                            + stone * (Noise(u / stoneEvery, v / stoneEvery, across ? 73f : 67f) - .5f);
                        if (at >= line) edge = step;
                    }
                    Assert.That(edge, Is.GreaterThan(-80), "the edge stays within its reach of " + line + " at " + along);
                    same = edge == last ? same + 1 : 1; last = edge;
                    longest = Math.Max(longest, same); least = Math.Min(least, edge); most = Math.Max(most, edge);
                }
                string which = (across ? "y = " : "x = ") + line;
                Assert.That(longest / 32f, Is.LessThan(metres), "metres the edge at " + which + " runs straight");
                Assert.That((most - least) / 32f, Is.GreaterThan(0.5f), "metres the edge at " + which + " wanders");
            }
        }

        private static float Metres(string include, string name)
        {
            Match m = Regex.Match(include, name + @"\s*=\s*([0-9]*\.?[0-9]+)");
            Assert.IsTrue(m.Success, name);
            return float.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
        }

        // TSA_Hash21 and TSA_VNoise, statement for statement.
        private static float Frac(float v) => v - (float)Math.Floor(v);

        private static float Hash(float x, float y)
        {
            x = Frac(x * 123.34f); y = Frac(y * 456.21f);
            float d = x * (x + 45.32f) + y * (y + 45.32f);
            return Frac((x + d) * (y + d));
        }

        private static float Noise(float x, float y, float salt)
        {
            float ix = (float)Math.Floor(x), iy = (float)Math.Floor(y), u = x - ix, v = y - iy;
            u = u * u * (3f - 2f * u); v = v * v * (3f - 2f * v); ix += salt * 101.7f; iy += salt * 101.7f;
            float low = Hash(ix, iy) + (Hash(ix + 1f, iy) - Hash(ix, iy)) * u, high = Hash(ix, iy + 1f) + (Hash(ix + 1f, iy + 1f) - Hash(ix, iy + 1f)) * u;
            return low + (high - low) * v;
        }

        [Test]
        public void TheWarp_IsDrivenByTheMeander_AndNothingElse()
        {
            string include = Code(IncludePath);
            string helper = Squash(Body(include, Helper));
            string weights = Squash(Body(include, Weights));
            foreach (string octave in Meander)
            {
                StringAssert.Contains(octave, helper, "the warp reads the meander: " + octave);
                StringAssert.Contains(octave, weights, "the same octave the band ladder reads: " + octave);
            }
            // The two octaves mixed into the two axes, scaled to the splat's own texel.
            StringAssert.Contains("float2shift=(0.5*TSA_SPLAT_WARP_TEXELS)*float2(wig+wigD,wig-wigD);", helper);
            StringAssert.Contains("_SplatA.GetDimensions(sw,sh);", helper);
            StringAssert.Contains("returnuv+shift/float2((float)sw,(float)sh);", helper);

            // The warp stays arithmetic. Only the later packed cell lookup owns a texture.
            foreach (string read in new[] { "SAMPLE_TEXTURE", "TSA_SAMPLE_SPLAT", "TSA_SAMPLE_KIT", "LOAD_TEXTURE", ".Sample(", ".Load(" })
                Assert.AreEqual(-1, helper.IndexOf(read, StringComparison.Ordinal), "the warp reads no texture: " + read);
            const string packed = "TEXTURE2D(_GroundPaint);";
            Assert.AreEqual(1, Count(include, Regex.Escape(packed)), "one shared cover map, loaded without a sampler");
            Assert.AreEqual(0, Count(include.Replace(packed, ""), @"(?<![A-Za-z0-9_])(TEXTURE2D\w*|SAMPLER)\s*\("),
                "no additional texture or sampler for the warp");
        }

        /// <summary>The mix (a + b, a - b) / 2 of two octaves each in [-1, 1] is at most one amplitude long:
        /// |shift|^2 = (a^2 + b^2) * T^2 / 2 &lt;= T^2. Swept, so the bound is a figure and not a claim.</summary>
        [Test]
        public void TheMix_IsAtMostOneAmplitudeLong()
        {
            double longest = 0.0;
            for (int i = 0; i <= 200; i++)
            for (int j = 0; j <= 200; j++)
            {
                double a = -1.0 + i / 100.0, b = -1.0 + j / 100.0;
                double x = 0.5 * MostTexels * (a + b), y = 0.5 * MostTexels * (a - b);
                longest = Math.Max(longest, Math.Sqrt(x * x + y * y));
            }
            Assert.That(longest, Is.LessThanOrEqualTo(MostTexels + 1e-9), "the shift's length, at the octaves' extremes");
            Assert.That(longest, Is.GreaterThan(MostTexels - 1e-6), "the bound is reached, so the sweep covers the extremes");
        }

        /// <summary>The warped coordinate reaches the six splat reads and nothing else: in the weights its
        /// only uses are the splat reads, and in both frags the warped name is declared once and used once.</summary>
        [Test]
        public void OnlyTheSplatReads_TakeTheWarpedUV()
        {
            string include = Code(IncludePath);
            string weights = Body(include, Weights);
            int uses = Count(weights, @"(?<![A-Za-z0-9_.])uv(?![A-Za-z0-9_])");
            int reads = Count(weights, @"TSA_SAMPLE_SPLAT\(\s*_Splat[A-F]\s*,\s*sampler_Splat[A-F]\s*,\s*uv\s*\)");
            Assert.AreEqual(6, reads, "the six splat reads");
            Assert.AreEqual(1, Count(weights, @"int2\s+cell\s*=\s*int2\(\s*uv\s*\*\s*float2\(width,\s*height\)"),
                "the packed cover uses the same warped grid as the six splats");
            Assert.AreEqual(1, Count(weights, @"LOAD_TEXTURE2D\(_GroundPaint,\s*cell\)"),
                "the cover is read by cell without filtering its packed material index");
            Assert.AreEqual(reads + 1, uses, "only the six splats and the packed cover take warped uv");

            string terrainCode = Body(Code(TerrainPath), TerrainFrag);
            string floorCode = Body(Code(WaterPath), FloorHelper);
            string terrain = Squash(terrainCode);
            string floor = Squash(floorCode);
            foreach ((string name, string body) in new[] { ("the ground", terrainCode), ("the floor", floorCode) })
            {
                Assert.AreEqual(2, Count(body, @"(?<![A-Za-z0-9_])suv(?![A-Za-z0-9_])"),
                    name + ": the warped uv is declared once and passed to the weights once; the height, the hem, " +
                    "the wet band, the macro drift and the relight stay on the true uv");
            }
            // The ground's shore re-read takes the same law at its own point (t16, one law or none: one).
            StringAssert.Contains("float2weightWPX=floor(weightWP*ppm)/ppm;", terrain);
            StringAssert.Contains("TSA_GroundWeights(weightWP,weightWPX,TSA_WarpUV(weightWPX,weightUV),weightE,w,intensity);", terrain);
            // The pixel-true blend reads the ground a third time, at the art texel's centre, by the same law
            // (terrain blends; TerrainPixelTrueBlendTests holds that read). A moved premise: two on the base.
            StringAssert.Contains("TSA_GroundWeights(texelWP,texelWPX,TSA_WarpUV(texelWPX,texelUV),texelE,w,intensity);", terrain);
            Assert.AreEqual(3, Count(terrain, @"TSA_WarpUV\("),
                "the ground warps its first read, its shore re-read and its texel re-read, no fourth");
            Assert.AreEqual(1, Count(floor, @"TSA_WarpUV\("), "the floor warps its one read");
        }
    }
}
