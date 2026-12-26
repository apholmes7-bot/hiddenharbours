using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.Audio;
using HiddenHarbours.Core;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.Audio
{
    /// <summary>
    /// The sand, the wading and the wind in the grass through the real audio director: a walk from grass onto sand
    /// and into water over the shins hears each ground's own steps on the drawn plant; the wind in a grass field comes
    /// up in a breeze, never on bare ground, and goes in still air.
    /// </summary>
    public class MissingSoundsPlayTests
    {
        private readonly List<Object> _made = new List<Object>();
        private readonly List<AudioListener> _silenced = new List<AudioListener>();
        private FootstepsRainHearthPlayTests.StripZones _zones;
        private IEnvironmentService _envWas;
        private ITidalTerrain _terrainWas;

        /// <summary>Dry ground before <see cref="DeepFromX"/>, water over the shins (0.4 m under the test weather's
        /// -10 m tide) from it on.</summary>
        private sealed class Shelving : ITidalTerrain
        {
            public float DeepFromX = float.PositiveInfinity;
            public float ElevationAt(Vector2 p) => p.x >= DeepFromX ? -10.4f : 5f;
        }

        [SetUp]
        public void Remember()
        {
            _envWas = GameServices.Environment;
            _terrainWas = GameServices.TidalTerrain;
        }

        [TearDown]
        public void Clean()
        {
            GameServices.Environment = _envWas;
            GameServices.TidalTerrain = _terrainWas;
            if (_zones != null) GroundZoneSources.Unregister(_zones);
            _zones = null;
            PlayerStorey.Clear();
            foreach (var o in _made) if (o != null) Object.Destroy(o);
            _made.Clear();
            foreach (var l in _silenced) if (l != null) l.enabled = true;
            _silenced.Clear();
        }

        private Transform Ears()
        {
            foreach (var l in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                if (l.enabled) { l.enabled = false; _silenced.Add(l); }
            var go = new GameObject("[test ears]");
            _made.Add(go);
            go.AddComponent<AudioListener>();
            return go.transform;
        }

        [UnityTest]
        public IEnumerator Walking_GrassThenSandThenDeepWater_EachStepIsThatGroundsOwn()
        {
            AudioDirector director = FootstepsRainHearthPlayTests.Director(_made);
            FootstepTuning t = director.Footsteps.Tuning;
            Assert.That(t.IndexOf("sand"), Is.GreaterThanOrEqualTo(0), "the sand has steps");
            Assert.That(t.IndexOf(t.WadeSurface), Is.GreaterThanOrEqualTo(0), "the wade has steps");
            Transform ears = Ears();
            GameServices.Environment = new FootstepsRainHearthPlayTests.TestWeather { Visibility = 1f };
            GameServices.TidalTerrain = new Shelving { DeepFromX = 10f };
            _zones = new FootstepsRainHearthPlayTests.StripZones { From = new[] { -100f, 5f }, Zone = new[] { "grass", "sand" } };
            GroundZoneSources.Register(_zones);

            var walker = new GameObject("[test walker]");
            _made.Add(walker);
            walker.AddComponent<SpriteRenderer>();
            var sheet = walker.AddComponent<IsoCharacterSprite>();
            sheet.Configure(FootstepsRainHearthPlayTests.BlankVisual(_made));
            sheet.Footfalls = FootfallSource.Player;
            sheet.HoldSpeed(FootstepsRainHearthPlayTests.WalkMetresPerSecond);

            var plants = new List<(float x, string surface, string clip)>();
            System.Action<FootPlanted> heard = e =>
            {
                string clip = null;
                for (int i = 0; i < 4; i++)
                {
                    Transform v = director.transform.Find(FootstepPlayer.VoiceName(true, i));
                    if (v != null && v.GetComponent<AudioSource>().isPlaying && v.GetComponent<AudioSource>().time < 0.05f)
                        clip = v.GetComponent<AudioSource>().clip.name;
                }
                plants.Add((e.Position.x, director.Footsteps.LastSurface, clip));
            };
            EventBus.Subscribe(heard);
            try
            {
                float x = 0f;
                while (x < 15f)
                {
                    yield return null;
                    x += FootstepsRainHearthPlayTests.WalkMetresPerSecond * Time.deltaTime;
                    walker.transform.position = new Vector3(x, 0f, 0f);
                    ears.position = new Vector3(x, 0f, 0f);
                }
                Debug.Log($"[Footsteps test] {plants.Count} plants over 15 m: " +
                          string.Join(" ", plants.ConvertAll(p => $"x{p.x:F1}/{p.surface}/{p.clip}")));
                Assert.That(plants.Count, Is.GreaterThanOrEqualTo(9), "a step every 0.4 s at the walk");
                foreach (var p in plants)
                {
                    if (Mathf.Abs(p.x - 5f) < 0.3f || Mathf.Abs(p.x - 10f) < 0.3f) continue;   // on a strip's edge
                    string want = p.x < 5f ? "grass" : p.x < 10f ? "sand" : t.WadeSurface;
                    Assert.AreEqual(want, p.surface, $"the plant at x {p.x:F2}");
                    if (p.clip != null) StringAssert.StartsWith("step_" + want + "_", p.clip);
                }
                Assert.That(plants.Exists(p => p.surface == "sand") && plants.Exists(p => p.surface == t.WadeSurface));
            }
            finally { EventBus.Unsubscribe(heard); }
        }

        [UnityTest]
        public IEnumerator TheWindInTheGrass_ComesUpInABreezeInAField_NotOnBareGround_AndGoesInStillAir()
        {
            AudioDirector director = FootstepsRainHearthPlayTests.Director(_made);
            Assert.IsNotNull(director.MeadowVoice, "the shipped set fills the slot");
            MeadowWindTuning m = Resources.Load<AudioClipSetDef>("AudioClipSet").Outdoor.Meadow;
            Transform ears = Ears();
            var weather = new FootstepsRainHearthPlayTests.TestWeather { Visibility = 1f, Wind = m.WindFullMs };
            GameServices.Environment = weather;
            GameServices.TidalTerrain = new Shelving();
            _zones = new FootstepsRainHearthPlayTests.StripZones { From = new[] { -1000f, 0f }, Zone = new[] { "dirt", "grass" } };
            GroundZoneSources.Register(_zones);

            // Far south of any region a scene may have left loaded, so only this test's strips answer. An earlier test
            // may leave the director (it lives across scenes) with the grass up: it eases down over its seconds first.
            const float South = -20000f;
            ears.position = new Vector3(-3000f, South, 0f);   // bare ground: the grass is 3 km off
            yield return FootstepsRainHearthPlayTests.Seconds(m.FollowSeconds + 1.5f);
            Assert.AreEqual(0f, director.MeadowLevel, 1e-4f, "no grass around: nothing");

            ears.position = new Vector3(3000f, South, 0f);   // in the field
            yield return FootstepsRainHearthPlayTests.Seconds(0.5f);
            float early = director.MeadowLevel;
            yield return FootstepsRainHearthPlayTests.Seconds(m.FollowSeconds + 1f);
            Assert.That(early, Is.LessThan(m.Gain * 0.5f), "it comes up over its seconds, not at once");
            Assert.AreEqual(m.Gain, director.MeadowLevel, 0.02f, "full in a fresh breeze in the field");
            Assert.That(director.MeadowVoice.isPlaying, "playing");
            Assert.Greater(director.MeadowVoice.volume, 0f);

            // From here the rising-wind warning sounds, and the grass steps back under it.
            Assert.LessOrEqual(m.WindFullMs, AudioDirectorLogic.TellOnsetMs, "full before the warning begins");
            weather.Wind = AudioDirectorLogic.TellOnsetMs + 1f;
            yield return FootstepsRainHearthPlayTests.Seconds(m.FollowSeconds + 1f);
            Assert.Less(director.MeadowLevel, m.Gain * 0.9f, "gives way to the warning");
            Assert.Greater(director.MeadowLevel, 0f, "but is still there");

            weather.Wind = 0f;
            yield return FootstepsRainHearthPlayTests.Seconds(m.FollowSeconds + 1.5f);
            Assert.AreEqual(0f, director.MeadowLevel, 1e-4f, "still air: the grass is still");
            Assert.IsFalse(director.MeadowVoice.isPlaying, "stopped when silent");
        }
    }
}
