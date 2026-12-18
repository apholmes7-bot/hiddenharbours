using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HiddenHarbours.Tests.Art.EditMode
{
    public class PondTuftTests
    {
        [Test]
        public void PondTuftDensity_DefaultPreservesBakedMarramAndWaterOptsIn()
        {
            const string dial = "_PondTuftDensity";
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Project/Art/Shaders/HiddenHarboursWater.shader");
            var water = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/Water.mat");
            Assert.That(shader, Is.Not.Null);
            Assert.That(water, Is.Not.Null);
            Assert.That(water.shader, Is.EqualTo(shader));
            int index = shader.FindPropertyIndex(dial);
            Assert.That(index, Is.GreaterThanOrEqualTo(0));
            Assert.That(shader.GetPropertyType(index), Is.EqualTo(ShaderPropertyType.Range));
            Assert.That(shader.GetPropertyRangeLimits(index), Is.EqualTo(new Vector2(0f, 1f)));
            Assert.That(shader.GetPropertyDefaultFloatValue(index), Is.Zero);
            Assert.That(water.GetFloat(dial), Is.EqualTo(0.52f).Within(1e-6f));
        }
    }
}
