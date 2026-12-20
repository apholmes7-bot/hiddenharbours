using System.IO;
using HiddenHarbours.Art;
using NUnit.Framework;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// The storm foam lanes' FORM (the open-sea audit's foam tracks: long even ridges joined into H, U and
    /// zigzag shapes). Arithmetic and source text only; whether the lanes LOOK right is a plate and an eyeball.
    /// </summary>
    public class StormFoamLaneFormTests
    {
        const string WaterShaderPath = "Assets/_Project/Art/Shaders/HiddenHarboursWater.shader";
        const float Eps = 1e-6f;

        [Test]
        public void TheBendIsShallowerThanOneLane_SoLanesNeverJoin()
        {
            Assert.Less(StormFoamLaneMath.MaxBendSlope, 1f,
                "a bend steeper than 1 lets the phase turn back across the wind, and two lanes meet: an H or a U");
        }

        [Test]
        public void ShareZero_KeepsTheOlderEaseIn_BitForBit()
        {
            foreach (float r in new[] { 0f, 0.25f, 0.475f, 0.8f, 1f })
                Assert.AreEqual((float)(r * r), StormFoamLaneMath.Blow01(r, 0f, 3f), 0f);   // float, as the twin rounds
        }

        [Test]
        public void AModerateBlow_IsMilderThanTheOldEaseIn_WhileAFullStormIsUnchanged()
        {
            // St Peters' Moderate sea: wind 5.7 m/s over the 12 m/s full-roughness wind = 0.475.
            float moderate = 5.7f / 12f;
            Assert.Less(StormFoamLaneMath.Blow01(moderate, 1f, 3f), moderate * moderate * 0.6f);
            Assert.AreEqual(1f, StormFoamLaneMath.Blow01(1f, 1f, 3f), Eps, "a storm keeps its full lanes");
        }

        [Test]
        public void APiece_TapersToNothingAtItsEnds()
        {
            Assert.AreEqual(0f, StormFoamLaneMath.Lane01(0f, 0f, 1f), Eps, "no piece, no foam");
            Assert.Greater(StormFoamLaneMath.Lane01(0f, 1f, 1f), StormFoamLaneMath.Lane01(0f, 0.3f, 1f));
            float edgeFull = StormFoamLaneMath.HalfWidth * 0.9f;
            Assert.Greater(StormFoamLaneMath.Lane01(edgeFull, 1f, 1f), 0f, "a full piece is this wide…");
            Assert.AreEqual(0f, StormFoamLaneMath.Lane01(edgeFull, 0.5f, 1f), Eps, "…and its taper is thinner");
        }

        [Test]
        public void TheShaderMirrorsTheTwin()
        {
            string src = File.ReadAllText(WaterShaderPath);
            StringAssert.Contains("#define STORM_LANE_BEND       0.6 ", src);
            StringAssert.Contains("#define STORM_LANE_BEND_FREQ  0.35 ", src);
            StringAssert.Contains("#define STORM_LANE_JITTER     0.5 ", src);
            StringAssert.Contains("#define STORM_LANE_HALF       0.12 ", src);
            StringAssert.Contains("#define STORM_LANE_TAPER      0.2 ", src);
            StringAssert.Contains("#define STORM_LANE_VARY       0.6 ", src);
            StringAssert.Contains(
                "blow = lerp(blow * blow, pow(blow, max(_StormFoamLaneForm.w, 1.0)), saturate(_StormFoamLaneForm.x));", src);
            StringAssert.Contains(
                "float lane = pow(saturate(1.0 - d / max(STORM_LANE_HALF * piece, 1e-3)), 2.0) * piece", src);
            StringAssert.Contains("[branch] if (_StormFoamLaneForm.x <= 0.0)", src,
                "share 0 returns the older ridge before the form is read: bit-exact");
        }

        [Test]
        public void BothLanePaths_ReadTheOneForm()
        {
            // The open-water lanes and the shore whitecaps' crest bins draw the same lanes.
            string src = File.ReadAllText(WaterShaderPath);
            int count = System.Text.RegularExpressions.Regex.Matches(src, @"StormFoamLaneRidge\(pp, wander,").Count;
            Assert.AreEqual(3, count, "the wind lanes and both crest bins");
        }
    }
}
