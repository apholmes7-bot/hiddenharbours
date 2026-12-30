#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Art;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// Walking on at night, a lamp goes off the edge of the screen and the shadow it throws is still in the picture:
    /// the shadow stays while any of it can be seen, and none comes or goes from one frame to the next.
    /// </summary>
    public sealed class LampShadowWalkPlayTests
    {
        const float Frame = 1f / 60f, Walk = 1.5f, HalfHigh = 11.25f / 2f, HalfWide = HalfHigh * 16f / 9f, MostInAFrame = 0.08f;
        static readonly int Tint = Shader.PropertyToID("_DayNightTint"), ShadowColour = Shader.PropertyToID("_ShadowColor");
        WharfNightStage _stage;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator PastALampJustOffTheScreen_NoShadowJumps([Values("FinnigansLanding", "StPeters")] string scene)
        {
            _stage = new WharfNightStage(scene, "lamp-shadow-walk");
            yield return _stage.Load();
            // Everything below happens within one frame: the tint, the camera and the choosing are this test's own.
            var before = Shader.GetGlobalColor(Tint);
            Shader.SetGlobalColor(Tint, new Color(0.10f, 0.13f, 0.22f, 1f));
            var eye = new GameObject("Walking camera");
            try
            {
                var cam = eye.AddComponent<Camera>();
                cam.enabled = false; cam.orthographic = true; cam.orthographicSize = HalfHigh; cam.aspect = 16f / 9f;
                var system = LampShadowSystem.Instance;
                Assert.That(system, Is.Not.Null);
                var lamps = Object.FindObjectsByType<SceneLight>(FindObjectsSortMode.None).Where(l => l.isActiveAndEnabled && l.CastsShadows && !l.Indoor && l.ReachMetres > 0f)
                    .OrderBy(l => l.WorldOrigin.x).ThenBy(l => l.WorldOrigin.y).ToArray();
                Assert.That(lamps.Length, Is.GreaterThan(20));
                var block = new MaterialPropertyBlock();
                float worst = 0f; string where = "";
                int seenPastTheLight = 0, places = Mathf.Min(24, lamps.Length);
                for (int n = 0; n < places; n++)
                {
                    SceneLight lamp = lamps[n * lamps.Length / places];
                    var last = new Dictionary<(SceneLight, object), (float strength, bool seen)>();
                    float from = lamp.WorldOrigin.x + HalfWide - 2f, to = lamp.WorldOrigin.x + HalfWide + 14f;
                    int frames = Mathf.CeilToInt((to - from) / (Walk * Frame));
                    for (int i = -60; i < frames; i++)
                    {
                        eye.transform.position = new Vector3(from + Mathf.Max(0, i) * Walk * Frame, lamp.WorldOrigin.y, -10f);
                        system.Step(cam, (i + 60) % 6 == 0, Frame);
                        var view = Rect.MinMaxRect(eye.transform.position.x - HalfWide, lamp.WorldOrigin.y - HalfHigh, eye.transform.position.x + HalfWide, lamp.WorldOrigin.y + HalfHigh);
                        var now = new Dictionary<(SceneLight, object), (float strength, bool seen)>();
                        for (int s = 0; s < system.ActiveShadowCount; s++)
                        {
                            MeshRenderer drawn = system.SlotRenderer(s);
                            if (drawn == null || !drawn.enabled) continue;
                            drawn.GetPropertyBlock(block);
                            bool seen = view.Overlaps(new Rect(drawn.transform.position, drawn.transform.localScale));
                            now[(system.SlotLight(s), system.SlotCaster(s))] = (block.GetColor(ShadowColour).a, seen);
                            if (seen && system.SlotLight(s) == lamp && lamp.WorldOrigin.x + lamp.ReachMetres < view.xMin) seenPastTheLight++;
                        }
                        if (i >= 0)
                            foreach (var pair in now.Keys.Union(last.Keys))
                            {
                                now.TryGetValue(pair, out var a); last.TryGetValue(pair, out var b);   // not there at all = nothing drawn
                                if (!a.seen && !b.seen) continue;
                                if (Mathf.Abs(a.strength - b.strength) > worst) { worst = Mathf.Abs(a.strength - b.strength); where = pair.Item1.name + " on " + (pair.Item2 as Component)?.name + ", the eye at " + eye.transform.position; }
                            }
                        last = now;
                    }
                }
                Debug.Log("[lamp-shadow-walk] " + scene + ": " + places + " lamps walked past, largest change between two frames " + worst.ToString("0.000") + " (" + where + "), " + seenPastTheLight + " frames with a shadow in view past its lamp's light");
                Assert.That(seenPastTheLight, Is.GreaterThan(0), "a shadow outlasted its lamp's light on the screen");
                Assert.That(worst, Is.LessThanOrEqualTo(MostInAFrame), where);
            }
            finally
            {
                Object.Destroy(eye);
                Shader.SetGlobalColor(Tint, before);
            }
        }
    }
}
#endif
