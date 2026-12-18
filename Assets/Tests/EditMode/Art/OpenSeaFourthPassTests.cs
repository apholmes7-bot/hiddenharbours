using System.IO;
using HiddenHarbours.Art;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// The open-sea audit's fourth pass: the swell's relief in ordinary weather, caps that age inside and leave
    /// remnants between them in a storm, and storm lanes that age on the water instead of sliding along whole.
    /// Arithmetic and source text only; how each LOOKS is a plate and an eyeball.
    /// </summary>
    public class OpenSeaFourthPassTests
    {
        const string WaterShaderPath = "Assets/_Project/Art/Shaders/HiddenHarboursWater.shader";
        const string WaterMatPath = "Assets/_Project/Art/Materials/Water.mat";

        static string Shader() => File.ReadAllText(WaterShaderPath);
        static string Mat() => File.ReadAllText(WaterMatPath);

        // [faces] ---- the swell's relief in ordinary weather -------------------------------------------------------

        static readonly Vector4 Low = new Vector4(4f, 0.1f, 0.3f, 2f);

        [Test]
        public void TheLift_AtOneOne_IsTheThirdPassAdd()
        {
            var one = new Vector4(1f, 1f, 0f, 0f);
            foreach (float face in new[] { -0.4f, -0.05f, 0.02f, 0.3f })
                foreach (float rough in new[] { 0.05f, 0.2f, 0.5f })
                    foreach (float sun in new[] { 0f, 0.6f, 1f })
                        Assert.AreEqual(WaveFaceReadMath.LowAdd(face, 1f, rough, Low, 0.9f, sun),
                                        WaveFaceReadMath.LowAddLifted(face, 1f, rough, Low, 0.9f, sun, one), 1e-6f);
        }

        [Test]
        public void TheLift_RaisesTheCeiling_AndHoldsTheLowSunBack()
        {
            var lift = new Vector4(3.5f, 0.4f, 0f, 0f);
            float noon = WaveFaceReadMath.LowAdd(0.3f, 1f, 0.2f, Low, 0.9f, 0f);
            Assert.AreEqual(noon * 3.5f, WaveFaceReadMath.LowAddLifted(0.3f, 1f, 0.2f, Low, 0.9f, 0f, lift), 1e-6f,
                "at noon the relief is the face shade's own times x");
            float gold = WaveFaceReadMath.LowAddLifted(0.3f, 1f, 0.2f, Low, 0.9f, 1f, lift);
            float goldAll = WaveFaceReadMath.LowAdd(0.3f, 1f, 0.2f, Low, 0.9f, 1f) * 3.5f;
            Assert.Less(gold, goldAll, "the low sun keeps only y of its own gain, so golden hour is not doubled");
            Assert.Greater(gold, noon * 3.5f, "but still more than noon");
            Assert.AreEqual(0f, WaveFaceReadMath.LowAddLifted(0.3f, 1f, 0.05f, Low, 0.9f, 1f, lift), 1e-7f,
                "calm stays exactly calm");
        }

        [Test]
        public void TheShader_CarriesTheLift_AndTheMaterialShipsIt()
        {
            string src = Shader();
            StringAssert.Contains("_FaceReadLift (\"Face read lift", src);
            StringAssert.Contains("max(_FaceReadLift.x, 1.0)", src);
            StringAssert.Contains("SunGlitterGate(_SunElevation) * saturate(_FaceReadLift.y)", src);
            StringAssert.Contains("- _FaceReadLift: {r: 3.5, g: 0.4, b: 0, a: 0}", Mat());
        }

        // [end]
    }
}
