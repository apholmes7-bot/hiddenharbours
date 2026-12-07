using System.IO;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Art;
using HiddenHarbours.Core;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// <b>The glow per light source</b> (<see cref="EmitterSourceGains"/>): a building that keeps hours of its
    /// own (the tavern) scales each room light's glow on its emitter sheet; every other house leaves the gains
    /// unset and glows exactly as before. The sources agree with the bake's, the shader defaults are 1, and
    /// the HLSL's selection is the twin's.
    /// </summary>
    public sealed class EmitterSourceGainsTests
    {
        const string LitShaderPath = "Assets/_Project/Art/Shaders/HiddenHarboursLitSprite.shader";
        const string DecorPath = "Assets/_Project/Art/Shaders/Include/SpriteLitDecor.hlsl";

        [Test]
        public void TheSources_AreTheBakesSources()
        {
            Assert.AreEqual(SpriteLightMath.EmitSourceNone, EmitterSourceGains.None);
            Assert.AreEqual(SpriteLightMath.EmitSourceKitchen, EmitterSourceGains.Kitchen);
            Assert.AreEqual(SpriteLightMath.EmitSourceParlour, EmitterSourceGains.Parlour);
            Assert.AreEqual(SpriteLightMath.EmitSourceUpper, EmitterSourceGains.Upper);
            Assert.AreEqual(SpriteLightMath.EmitSourceHall, EmitterSourceGains.Hall);
            Assert.AreEqual(SpriteLightMath.EmitSourcePorch, EmitterSourceGains.Porch);
            Assert.AreEqual(SpriteLightMath.EmitSourceMax, EmitterSourceGains.Max);
        }

        [Test]
        public void UnsetGains_AreOne_SoEveryOtherHouseGlowsAsBefore()
        {
            var lit = Shader.Find("HiddenHarbours/LitSprite");
            Assert.IsNotNull(lit, "HiddenHarbours/LitSprite did not load.");
            foreach (string name in new[] { EmitterSourceGains.LowProperty, EmitterSourceGains.HighProperty })
            {
                int i = lit.FindPropertyIndex(name);
                Assert.GreaterOrEqual(i, 0, $"the lit sprite has no {name}");
                Assert.AreEqual(Vector4.one, lit.GetPropertyDefaultVectorValue(i), $"{name} must default to 1");
            }

            var go = new GameObject("house");
            try
            {
                var sr = go.AddComponent<SpriteRenderer>();
                EmitterSourceGains.Read(sr, out Vector4 low, out Vector4 high);
                Assert.AreEqual(Vector4.one, low, "a renderer with nothing written reads fully lit");
                Assert.AreEqual(Vector4.one, high);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [TestCase(1f, 0f)] [TestCase(0f, 1f)] [TestCase(1f, 1f)] [TestCase(0f, 0f)]
        public void ForStoreys_LightsTheGroundFloorsSourcesAndTheUpperOnesApart(float ground, float upper)
        {
            EmitterSourceGains.ForStoreys(ground, upper, out Vector4 low, out Vector4 high);
            for (int s = 1; s <= EmitterSourceGains.Max; s++)
                Assert.AreEqual(s == EmitterSourceGains.Upper ? upper : ground, EmitterSourceGains.GainOf(s, low, high), 0f,
                                $"source {s}");
        }

        [Test]
        public void Apply_KeepsTheLightBindersSheets()
        {
            var go = new GameObject("house");
            var sheet = new Texture2D(2, 2);
            try
            {
                var sr = go.AddComponent<SpriteRenderer>();
                var block = new MaterialPropertyBlock();
                SpriteLightBinding.Apply(sr, block, sheet, null, null, Vector4.zero, Vector3.zero, sheet);
                EmitterSourceGains.Apply(sr, block, new Vector4(0f, 0f, 0f, 1f), Vector4.zero);
                Assert.AreSame(sheet, SpriteLightBinding.EmitOn(sr), "the emitter sheet survived the gains");
                Assert.AreEqual(1f, SpriteLightBinding.EmitChannelsOn(sr), "the glow flag survived the gains");
                SpriteLightBinding.Apply(sr, block, sheet, null, null, Vector4.zero, Vector3.zero, sheet);
                EmitterSourceGains.Read(sr, out Vector4 low, out _);
                Assert.AreEqual(new Vector4(0f, 0f, 0f, 1f), low, "and the gains survive a re-bind");
            }
            finally { Object.DestroyImmediate(go); Object.DestroyImmediate(sheet); }
        }

        /// <summary>The HLSL picks the gain the twin picks, and the lit sprite applies it to the glow once.</summary>
        [Test]
        public void TheShader_AppliesTheTwinsGain_ToTheGlow()
        {
            string decor = File.ReadAllText(DecorPath);
            StringAssert.Contains("float4 _EmitSourceGainLo; \\", decor, "the gains ride the emitter's material rows");
            StringAssert.Contains("float4 _EmitSourceGainHi;", decor);
            // The include is pasted ABOVE each shader's UnityPerMaterial, so its functions may not name a material row:
            // the gains reach the function through the params struct, filled where the rows are in scope.
            StringAssert.Contains("e.sourceGainLo  = _EmitSourceGainLo; \\", decor);
            StringAssert.Contains("e.sourceGainHi  = _EmitSourceGainHi;", decor);
            foreach (string name in new[] { "HiddenHarbours/LitSprite", "HiddenHarbours/TreeWind" })
            {
                Shader shader = Shader.Find(name);
                Assert.IsNotNull(shader, name);
                Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(shader), $"{name} does not compile");
            }
            StringAssert.Contains("float SpriteLitDecorEmitSourceGain(float2 uv, SpriteLitDecorEmitParams e)", decor);
            StringAssert.Contains("float source = SpriteLightEmitSource(SAMPLE_TEXTURE2D(_LightEmit, sampler_LightEmit, uv).r);", decor);
            StringAssert.Contains("float4 pick = source < 3.5 ? e.sourceGainLo : e.sourceGainHi;", decor);

            string lit = File.ReadAllText(LitShaderPath);
            StringAssert.Contains(
                "col.rgb += SpriteLitDecorEmit(IN.uv, emitParams) * WindowGlassShape(IN.uv, emitParams) * SpriteLitDecorEmitSourceGain(IN.uv, emitParams);",
                lit, "the glow takes its source's gain");

            // The twin's selection, source by source, with distinct gains so a crossed lane shows.
            var low = new Vector4(0.1f, 0.2f, 0.3f, 0.4f);
            var high = new Vector4(0.5f, 0.6f, 0.7f, 0.8f);
            for (int s = 0; s <= EmitterSourceGains.Max; s++)
                Assert.AreEqual(0.1f * (s + 1), EmitterSourceGains.GainOf(s, low, high), 1e-6f, $"source {s}");
        }
    }
}
