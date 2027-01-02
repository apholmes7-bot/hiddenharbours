using System.Collections;
using System.Linq;
using HiddenHarbours.Art;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>A lamp's glow is only placed while it can be seen, and is in its place on the frame it comes into view.</summary>
    public sealed class LampGlowViewPlayTests
    {
        static readonly int Tint = Shader.PropertyToID("_DayNightTint");
        GameObject _camera, _lamp;
        Color _before;
        DayNightController[] _cycles;

        [SetUp]
        public void SetUp()
        {
            // The game's own day cycle outlives every scene and writes the tint ten times a second: with no clock that is
            // daylight, which puts the lamp out, and a lamp that is out is not placed. It is a hidden object.
            _cycles = Resources.FindObjectsOfTypeAll<DayNightController>().Where(c => c.isActiveAndEnabled).ToArray();
            foreach (var cycle in _cycles) cycle.enabled = false;
            _before = Shader.GetGlobalColor(Tint);
            Shader.SetGlobalColor(Tint, new Color(0.05f, 0.07f, 0.12f, 1f));
            foreach (var other in Camera.allCameras) other.gameObject.SetActive(false);
            _camera = new GameObject("Glow test camera") { tag = "MainCamera" };
            var cam = _camera.AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = 5f; cam.aspect = 16f / 9f;
            _camera.transform.position = new Vector3(0f, 0f, -10f);
            _lamp = new GameObject("Glow test lamp");
        }

        [TearDown]
        public void TearDown()
        {
            Object.Destroy(_camera); Object.Destroy(_lamp);
            Shader.SetGlobalColor(Tint, _before);
            foreach (var cycle in _cycles) if (cycle != null) cycle.enabled = true;
        }

        [UnityTest]
        public IEnumerator AGlow_FollowsItsLampInView_RestsOutOfIt_AndIsRightAgainAtOnce()
        {
            var light = _lamp.AddComponent<SceneLight>();
            light.Shape = SceneLight.LightShape.Radial;
            light.Range = 1f;
            yield return null; yield return null;
            Transform quad = _lamp.GetComponentsInChildren<MeshRenderer>(true).First().transform;
            float Wide() => quad.localScale.x;
            Assert.That(Wide(), Is.EqualTo(1f).Within(1e-3f));
            light.Range = 2f; yield return null; yield return null;
            Assert.That(Wide(), Is.EqualTo(2f).Within(1e-3f), "in view it is placed every frame");

            _camera.transform.position = new Vector3(60f, 0f, -10f); yield return null; yield return null;
            light.Range = 3f; yield return null; yield return null;
            Assert.That(Wide(), Is.EqualTo(2f).Within(1e-3f), "out of view it rests");
            _lamp.transform.position = new Vector3(5f, 1f, 0f);
            Assert.That((Vector2)quad.position, Is.EqualTo(new Vector2(5f, 1f)), "and still goes where its lamp goes");

            _camera.transform.position = new Vector3(0f, 0f, -10f);
            yield return null;   // back before this frame places anything: what stands here is the frame before
            Assert.That(Wide(), Is.EqualTo(3f).Within(1e-3f), "the first frame in view has it right");
        }
    }
}
