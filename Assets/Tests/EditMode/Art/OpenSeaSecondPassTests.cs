using System.IO;
using HiddenHarbours.Art;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// The open-sea audit's second pass: the sea mist's fog gate, broken ripples, broken drift lines and the sun
    /// glint's ceiling. Arithmetic and source text only; how each LOOKS is a plate and an eyeball.
    /// </summary>
    public class OpenSeaSecondPassTests
    {
        const string WaterShaderPath = "Assets/_Project/Art/Shaders/HiddenHarboursWater.shader";
        const string WaterMatPath = "Assets/_Project/Art/Materials/Water.mat";

        static string Shader() => File.ReadAllText(WaterShaderPath);
        static string Mat() => File.ReadAllText(WaterMatPath);

        // [mist] ---- the sea mist's fog gate -------------------------------------------------------------------

        [Test]
        public void SeaMist_IsGoneInClearWeather_AndWholeInFog()
        {
            SeaMistConfig c = SeaMistConfig.Default;
            Assert.AreEqual(0f, AmbientParticleMath.MistFogGate(0.86f, c.FogVisibility, c.ClearVisibility), 0f,
                "a clear day's 0.86 visibility carries no wisps: they read as pale lozenges and orange darts");
            Assert.AreEqual(1f, AmbientParticleMath.MistFogGate(0.38f, c.FogVisibility, c.ClearVisibility), 0f, "fog");
            Assert.AreEqual(1f, AmbientParticleMath.MistFogGate(0.42f, c.FogVisibility, c.ClearVisibility), 0f, "a storm");
            float prev = 1f;
            for (float v = 0.3f; v <= 1f; v += 0.05f)
            {
                float g = AmbientParticleMath.MistFogGate(v, c.FogVisibility, c.ClearVisibility);
                Assert.LessOrEqual(g, prev + 1e-6f, "thins as the air clears");
                prev = g;
            }
        }

        [Test]
        public void SeaMist_IsASoftWideHaze_NotALozenge()
        {
            SeaMistConfig c = SeaMistConfig.Default;
            Assert.GreaterOrEqual(c.Size, 6f, "many metres across");
            Assert.LessOrEqual(c.Stretch, 2f, "drawn out a little, not into a lozenge");
        }

        // [end]
    }
}
