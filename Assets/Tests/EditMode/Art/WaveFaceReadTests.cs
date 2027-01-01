using System.IO;
using HiddenHarbours.Art;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// The face read in a building sea (the open-sea audit, second pass: the travelling waves could not be
    /// followed from Moderate up). Arithmetic and source text only; whether a wave can be followed is motion
    /// frames and an eyeball.
    /// </summary>
    public class WaveFaceReadTests
    {
        const string WaterShaderPath = "Assets/_Project/Art/Shaders/HiddenHarboursWater.shader";
        const string WaterMatPath = "Assets/_Project/Art/Materials/Water.mat";
        static readonly Vector4 Read = new Vector4(3f, 0.3f, 0.9f, 0f);

        [Test]
        public void ShareZero_IsTheShippedShading()
        {
            foreach (float r in new[] { 0f, 0.5f, 1f })
                Assert.AreEqual(1f, WaveFaceReadMath.Gain(r, new Vector4(0f, 0.3f, 0.9f, 0f)), 0f);
        }

        [Test]
        public void CalmAndALightBreeze_KeepTheirShading_Exactly()
        {
            // a calm and St Peters' light breeze (3.04 m/s over the 12 m/s full-roughness wind)
            Assert.AreEqual(1f, WaveFaceReadMath.Gain(0f, Read), 0f);
            Assert.AreEqual(1f, WaveFaceReadMath.Gain(3.04f / 12f, Read), 0f);
        }

        [Test]
        public void SwellFaceEdge_LeavesLowSunExact_AndFadesWithTheSky()
        {
            var edge = new Vector4(1f, 0.01f, 6f, 1f);
            var blue = new Vector3(-0.0114f, 0f, 0.0299f);
            Vector3 Delta(float elevation) => WaterRipple.FaceEdgeDelta(blue, 0f, 0.08f, 0.78f, 0.35f, 0.35f,
                edge, WaterLowSun.Weight(elevation, Color.white, -0.2f, 0.35f, 0.5f));
            Vector3 day = Delta(1f);
            Assert.Greater(day.magnitude, 0f);
            Assert.AreEqual(Vector3.zero, Delta(0.2f));
            Assert.AreEqual(Vector3.zero, Delta(0.35f));
            Assert.Less((Delta(0.425f) - day * 0.5f).magnitude, 1e-7f);
        }

        [Test]
        public void TheReadClimbsWithTheSea()
        {
            float moderate = WaveFaceReadMath.Gain(5.7f / 12f, Read);
            float storm = WaveFaceReadMath.Gain(11.9f / 12f, Read);
            Assert.Greater(moderate, 1f);
            Assert.Greater(storm, moderate);
            Assert.AreEqual(1f + Read.x, storm, 1e-5f, "full past z");
        }

        [Test]
        public void TheShaderMirrorsTheTwin()
        {
            string src = File.ReadAllText(WaterShaderPath);
            StringAssert.Contains("[branch] if (_FaceRead.x > 0.0)", src, "share 0 skips the gain: bit-exact");
            StringAssert.Contains(
                "faceGain = 1.0 + _FaceRead.x * smoothstep(_FaceRead.y, max(_FaceRead.z, _FaceRead.y + 1e-3),", src);
            StringAssert.Contains("col.rgb += faceSigned * saturate(_SwellFaceShade) * swellReadGate * 0.15 * faceGain;", src);
            StringAssert.Contains("- _FaceRead: {r: 3, g: 0.3, b: 0.9, a: 0}", File.ReadAllText(WaterMatPath));
        }
    }
}
