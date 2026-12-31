using System.IO;
using NUnit.Framework;

namespace HiddenHarbours.Tests.Art.EditMode
{
    public class PlantShaderGlobalsTests
    {
        [Test] public void WindAndSnowUseTheSharedGlobalsAndCellRoot()
        {
            string shader = File.ReadAllText("Assets/_Project/Art/Shaders/HiddenHarboursPlant.shader");
            Assert.That(shader, Does.Contain("_WindWorld.xy")); Assert.That(shader, Does.Contain("saturate(_FoliageSnow)"));
            Assert.That(shader, Does.Contain("float bend = v.root.z * v.root.z"));
            Assert.That(shader, Does.Not.Contain("v.uv.y * v.uv.y"));
            // Whoever goes through them reaches the plants through the shared include, and their shade with them.
            const string give = "#include \"Assets/_Project/Art/Shaders/Include/PlantGive.hlsl\"";
            Assert.That(shader, Does.Contain(give)); Assert.That(shader, Does.Contain("PlantGive(o.rest, v.root.xy"));
            string shadow = File.ReadAllText("Assets/_Project/Art/Shaders/HiddenHarboursPlantShadow.shader");
            Assert.That(shadow, Does.Contain(give)); Assert.That(shadow, Does.Contain("wp.xy += PlantGive("));
            string law = File.ReadAllText("Assets/_Project/Art/Shaders/Include/PlantGive.hlsl");
            Assert.That(law, Does.Contain("#define MOVERS_N 8")); Assert.That(law, Does.Contain("#define WAY_N 24"));
            Assert.That(law, Does.Contain("mover.z < 0"));
        }
    }
}
