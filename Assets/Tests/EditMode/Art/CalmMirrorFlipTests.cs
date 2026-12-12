using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using HiddenHarbours.Art;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// The calm mirror's flip search, held on its C# twin (<see cref="CalmMirrorMath.PickFlip"/>): the two faults
    /// the dusk clip showed. A dithered cliff foot hung a dotted curtain under the cliffs (pixels of one column
    /// found different bases), and a gull or the dory cut a column out of the pier's reflection (a blocker whose
    /// flip missed ended the search).
    /// </summary>
    public class CalmMirrorFlipTests
    {
        const float Water = 0.0f, Ground = 0.5f, Stand = 1.0f, Mesh = 0.875f;
        const int StepPx = 6, ArtPx = 2, MaxPx = 640;
        const float MinStand = 2f;

        static float[] Column(int rows, params (int from, int to, float a)[] runs)
        {
            var c = new float[rows];
            foreach (var (from, to, a) in runs)
                for (int r = from; r <= to && r < rows; r++) c[r] = a;
            return c;
        }

        static int Pick(float[] c, int row) => CalmMirrorMath.PickFlip(c, row, StepPx, ArtPx, MinStand, MaxPx, out _);

        static int PickCliff(int x, int row, out int sample) =>
            CalmMirrorMath.PickFlip(CliffColumn(x), CliffColumn(x + 3), CliffColumn(x + 1), row, StepPx, ArtPx, MinStand, MaxPx, out sample);

        static readonly int[] Bayer = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        /// <summary>A cliff column: water, a foot that dissolves in four ordered-dither steps over 8 art pixels
        /// (as HiddenHarboursCliffFace.shader draws it), the face, then the ground on top.</summary>
        static float[] CliffColumn(int x)
        {
            var c = Column(700, (0, 199, Water), (216, 400, Stand), (401, 699, Ground));
            for (int r = 200; r < 216; r++)
            {
                int art = (r - 200) / ArtPx;                       // 0 = the deepest art row of the foot
                float level = (4 - art / 2) / 4f;                  // 1, .75, .5, .25 from the water up
                float th = (Bayer[(art % 4) * 4 + (x % 4)] + 0.5f) / 16f;
                c[r] = th >= level ? Stand : Water;
            }
            return c;
        }

        [Test]
        public void DitheredFoot_EveryPixelOfAColumn_FindsTheSameBase()
        {
            for (int x = 0; x < 4; x++)
            {
                float[] c = CliffColumn(x);
                var seen = new HashSet<int>();
                // From row 30 up: below it the mirror of the axis (2 x 214 - row) passes the face's top (400) onto the
                // ground above the cliff, which is not mirrored, so those pixels rightly show no reflection at all.
                for (int row = 30; row < 200; row++) seen.Add(PickCliff(x, row, out _) + row);
                Assert.AreEqual(1, seen.Count, $"column {x}: the pixels below the foot found bases {string.Join(",", seen)}");
            }
        }

        [Test]
        public void DitheredFoot_TheBase_IsInTheFoot_AndColumnsDifferByLittle()
        {
            var bases = new List<int>();
            for (int x = 0; x < 4; x++)
            {
                int b = PickCliff(x, 150, out _);
                Assert.GreaterOrEqual(b, 0, $"column {x} shows no reflection of the cliff");
                bases.Add(b + 150);
            }
            bases.Sort();
            Assert.GreaterOrEqual(bases[0], 200, "a base below the foot");
            Assert.LessOrEqual(bases[3], 216, "a base above the foot: the dissolve was skipped whole");
            Assert.AreEqual(bases[0], bases[3], $"the columns' axes spread {string.Join(",", bases)}");
            Assert.GreaterOrEqual(bases[0], 212, "the axis is at the top of the dissolve (its last step, 212..216): the waterline");
        }

        [Test]
        public void DitheredFoot_FarBelow_ShowsTheFace_NotNothing()
        {
            int b = PickCliff(1, 100, out int sample);
            Assert.GreaterOrEqual(b, 0);
            Assert.GreaterOrEqual(sample, 216, "the pixel shows the face above the foot");
            Assert.LessOrEqual(sample, 400);
        }

        [Test]
        public void AGull_InFrontOfThePier_CoversOnlyItsOwnReflection()
        {
            float[] c = Column(700, (100, 111, Stand), (140, 259, Stand), (260, 699, Ground));
            Assert.AreEqual(100 - 95, Pick(c, 95), "just under the gull the gull's own reflection shows");
            Assert.AreEqual(140 - 60, Pick(c, 60), "further down the pier behind the gull shows, not a hole");
        }

        [Test]
        public void TheDory_InFrontOfThePier_IsLookedThrough()
        {
            float[] c = Column(700, (100, 130, Mesh), (140, 259, Stand), (260, 699, Ground));
            Assert.AreEqual(140 - 60, Pick(c, 60));
            Assert.AreEqual(140 - 99, Pick(c, 99), "right under her hull too: her own reflection is the true layer's");
        }

        [Test]
        public void AThinRing_IsLookedPast()
        {
            float[] c = Column(700, (100, 101, Stand), (140, 259, Stand), (260, 699, Ground));
            Assert.AreEqual(140 - 60, Pick(c, 60));
        }

        [Test]
        public void SomethingOnLand_EndsTheSearch()
        {
            // a short cliff, the ground on top, a tree further up: the tree must never reflect in the sea
            float[] c = Column(700, (100, 150, Stand), (151, 699, Ground), (300, 360, Stand));
            Assert.AreEqual(-1, Pick(c, 0), "past the cliff's reflection there is water, not the clifftop tree");
            Assert.AreEqual(100 - 80, Pick(c, 80), "close under the cliff its face shows");
        }

        [Test]
        public void TheSearch_StopsAfterMaxBases()
        {
            // four short things on the water one above the other, the pier last: past the cap nothing is tried
            float[] c = Column(900, (100, 111, Stand), (150, 161, Stand), (200, 211, Stand), (250, 261, Stand),
                               (420, 700, Stand), (701, 899, Ground));
            Assert.AreEqual(-1, Pick(c, 0), "three misses and the search is over");
            float[] three = Column(900, (100, 111, Stand), (150, 161, Stand), (250, 261, Stand),
                                   (420, 700, Stand), (701, 899, Ground));
            Assert.AreEqual(250, Pick(three, 0), "the third base is still tried");
            Assert.AreEqual(3, CalmMirrorMath.MaxBases);
        }

        [Test]
        public void Shader_And_Twin_ShareTheirRules()
        {
            string src = File.ReadAllText("Assets/_Project/Art/Shaders/HiddenHarboursCalmMirror.shader");
            StringAssert.Contains("#define HH_MAX_BASES 3", src);
            StringAssert.Contains("float d0 = stepPx - (row - floor(row / stepPx) * stepPx);", src);
            StringAssert.Contains("bool IsSolid(float a) { return IsStanding(a) && !IsMesh(a); }", src);
            StringAssert.Contains("WaterShare(Tap(float2(uv.x, uv.y + e * texY)).a) <= 0.0) { ended = true; break; }", src);
        }
    }
}
