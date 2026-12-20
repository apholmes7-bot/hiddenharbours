using System.Collections.Generic;
using System.Reflection;
using HiddenHarbours.Art;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.Art.EditMode
{
    /// <summary>
    /// <b>A man under a roof throws no shade over the roof.</b> A moored boat's skipper stands inside her
    /// wheelhouse; his sprite draws through the deck-occluded shader, which hides him wherever the hull's own
    /// parts stand in front of him, but his sun shadow did not know that and was multiplied over the roof as a
    /// pale figure (the 12-17 third review). His shadow now carries the same occupant id range as he does, and
    /// the shadow shader makes the same test; a caster that is not aboard publishes none and is untouched.
    /// </summary>
    public class DeckCasterShadeTests
    {
        static readonly int IdSunDir = Shader.PropertyToID("_SunDir");
        static readonly int IdSunElevation = Shader.PropertyToID("_SunElevation");
        static readonly int IdShadowStrength = Shader.PropertyToID("_ShadowStrength");
        static readonly int IdOccluderId = Shader.PropertyToID("_HHDeckOccluderId");
        static readonly int IdOccluderIdTop = Shader.PropertyToID("_HHDeckOccluderIdTop");

        readonly List<Object> _owned = new();
        Vector4 _sunDir;
        float _sunElevation, _shadowStrength;

        [SetUp]
        public void SetUp()
        {
            _sunDir = Shader.GetGlobalVector(IdSunDir);
            _sunElevation = Shader.GetGlobalFloat(IdSunElevation);
            _shadowStrength = Shader.GetGlobalFloat(IdShadowStrength);
            Shader.SetGlobalVector(IdSunDir, new Vector4(0f, -1f, 0f, 0f));
            Shader.SetGlobalFloat(IdSunElevation, 60f);
            Shader.SetGlobalFloat(IdShadowStrength, 1f);
            SpriteShadow.SharedProfile = Resources.Load<SpriteShadowProfile>(SpriteShadow.ProfileResourcePath);
            Assert.IsNotNull(SpriteShadow.SharedProfile, "Resources/SpriteShadowProfile.asset must ship");
        }

        [TearDown]
        public void TearDown()
        {
            Shader.SetGlobalVector(IdSunDir, _sunDir);
            Shader.SetGlobalFloat(IdSunElevation, _sunElevation);
            Shader.SetGlobalFloat(IdShadowStrength, _shadowStrength);
            for (int i = _owned.Count - 1; i >= 0; i--)
                if (_owned[i] != null) Object.DestroyImmediate(_owned[i]);
            _owned.Clear();
            SpriteShadow.SharedProfile = null;
        }

        SpriteShadow Caster(bool aboard, float id, float top)
        {
            var texture = new Texture2D(8, 16);
            _owned.Add(texture);
            var sprite = Sprite.Create(texture, new Rect(0, 0, 8, 16), new Vector2(0.5f, 0f), 32f);
            sprite.name = "skipper_idle_d2_f0";
            _owned.Add(sprite);
            var go = new GameObject("Skipper");
            _owned.Add(go);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            if (aboard)
            {
                Shader shader = Shader.Find(SpriteShadow.DeckOccludedShaderName);
                Assert.IsNotNull(shader, "the deck-occluded sprite shader must ship");
                var material = new Material(shader);
                _owned.Add(material);
                renderer.sharedMaterial = material;
                var block = new MaterialPropertyBlock();
                block.SetFloat(IdOccluderId, id);
                block.SetFloat(IdOccluderIdTop, top);
                renderer.SetPropertyBlock(block);
            }
            var shadow = go.AddComponent<SpriteShadow>();
            Invoke(shadow, "Awake");
            Invoke(shadow, "Tick");
            return shadow;
        }

        static void Invoke(SpriteShadow s, string method)
        {
            MethodInfo m = typeof(SpriteShadow).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.That(m, Is.Not.Null, $"SpriteShadow.{method}() not found (private API moved?)");
            m.Invoke(s, null);
        }

        static MaterialPropertyBlock Block(SpriteShadow s)
        {
            var child = s.transform.Find("SpriteShadow").GetComponent<SpriteRenderer>();
            var block = new MaterialPropertyBlock();
            child.GetPropertyBlock(block);
            return block;
        }

        [Test]
        public void ACasterAboard_PublishesItsOccupantIds_OnItsShadow()
        {
            SpriteShadow s = Caster(true, 7f / 255f, 9f / 255f);
            MaterialPropertyBlock b = Block(s);
            Assert.AreEqual(7f / 255f, b.GetFloat(IdOccluderId), 1e-6f, "the shade is hidden where he is");
            Assert.AreEqual(9f / 255f, b.GetFloat(IdOccluderIdTop), 1e-6f);
        }

        [Test]
        public void ACasterAshore_PublishesNone_SoItsShadeIsUntouched()
        {
            SpriteShadow s = Caster(false, 0f, 0f);
            MaterialPropertyBlock b = Block(s);
            Assert.AreEqual(0f, b.GetFloat(IdOccluderId), 0f);
            Assert.AreEqual(0f, b.GetFloat(IdOccluderIdTop), 0f);
        }

        [Test]
        public void TheShadowShader_DeclaresTheOccupantIds()
        {
            Shader shader = Shader.Find("HiddenHarbours/SpriteShadow");
            Assert.IsNotNull(shader);
            Assert.GreaterOrEqual(shader.FindPropertyIndex("_HHDeckOccluderId"), 0);
            Assert.GreaterOrEqual(shader.FindPropertyIndex("_HHDeckOccluderIdTop"), 0);
        }
    }
}
