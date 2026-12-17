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
    /// The footsteps and the rain through the real audio director: a walker drawn by the sprite sheet crosses
    /// two grounds and every step is voiced on the frame its foot is drawn landing, from that ground's set; and
    /// the rain beds come up when the weather brings the drawn rain and go when it clears.
    /// </summary>
    public class FootstepsRainHearthPlayTests
    {
        internal const float WalkMetresPerSecond = 3f;   // the player's on-foot walk (PlayerWalkController)

        private readonly List<Object> _made = new List<Object>();
        private readonly List<AudioListener> _silenced = new List<AudioListener>();
        private StripZones _zones;
        private IEnvironmentService _env;
        private AudioDirector _director;

        /// <summary>A painted ground in strips along x: each strip's zone name, from its start.</summary>
        internal sealed class StripZones : IGroundZoneSource
        {
            public float[] From;
            public string[] Zone;
            public bool TryGetZone(Vector2 worldPos, out string zone)
            {
                zone = null;
                for (int i = From.Length - 1; i >= 0; i--)
                    if (worldPos.x >= From[i]) { zone = Zone[i]; return zone != null; }
                return false;
            }
        }

        /// <summary>Weather the test sets: the falling rain reads its visibility and sea state.</summary>
        internal sealed class TestWeather : IEnvironmentService
        {
            public float Visibility = 1f, SeaState01, Wind;
            public int WorldSeed => 11;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample()
                => new EnvironmentSample(new Vector2(Wind, 0f), Vector2.zero, 0f, SeaState.Calm, Visibility, SeaState01);
            public float TideHeightAt(double totalSeconds) => -10f;
        }

        /// <summary>A visual def drawn from blank cells: an 8-direction idle (6 frames) and walk (8 frames at the
        /// shipped 10 fps), enough for the sheet to draw and step.</summary>
        internal static CharacterVisualDef BlankVisual(List<Object> made)
        {
            var tex = new Texture2D(4, 4);
            made.Add(tex);
            Sprite cell = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0f), 32f);
            made.Add(cell);
            var def = ScriptableObject.CreateInstance<CharacterVisualDef>();
            made.Add(def);
            def.IdleSheet = Fill(cell, def.FacingCount * def.IdleFrameCount);
            def.WalkSheet = Fill(cell, def.FacingCount * def.WalkFrameCount);
            return def;
        }

        private static Sprite[] Fill(Sprite s, int n)
        {
            var a = new Sprite[n];
            for (int i = 0; i < n; i++) a[i] = s;
            return a;
        }

        internal static AudioDirector Director(List<Object> made)
        {
            var d = Object.FindAnyObjectByType<AudioDirector>();
            if (d != null) return d;
            d = new GameObject("[test audio director]").AddComponent<AudioDirector>();
            made.Add(d.gameObject);
            return d;
        }

        [TearDown]
        public void Clean()
        {
            if (_zones != null) GroundZoneSources.Unregister(_zones);
            _zones = null;
            if (_env != null && ReferenceEquals(GameServices.Environment, _env)) GameServices.Environment = null;
            _env = null;
            PlayerStorey.Clear();
            foreach (var o in _made) if (o != null) Object.Destroy(o);
            _made.Clear();
            foreach (var l in _silenced) if (l != null) l.enabled = true;
            _silenced.Clear();
        }

        private Transform Ears(bool camera)
        {
            foreach (var l in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                if (l.enabled) { l.enabled = false; _silenced.Add(l); }
            var go = new GameObject("[test ears]");
            _made.Add(go);
            go.AddComponent<AudioListener>();
            if (camera)
            {
                go.tag = "MainCamera";
                var cam = go.AddComponent<Camera>();
                cam.orthographic = true;
                go.transform.position = new Vector3(0f, 0f, -10f);
            }
            return go.transform;
        }

        [UnityTest]
        public IEnumerator Walking_FromDirtOntoGrass_EachStepIsThatGroundsOnTheDrawnPlant()
        {
            _director = Director(_made);
            Assert.That(_director.Footsteps, Is.Not.Null);
            FootstepTuning t = _director.Footsteps.Tuning;
            Transform ears = Ears(camera: false);
            _zones = new StripZones { From = new[] { -100f, 5f }, Zone = new[] { "dirt", "grass" } };
            GroundZoneSources.Register(_zones);

            var walker = new GameObject("[test walker]");
            _made.Add(walker);
            walker.AddComponent<SpriteRenderer>();
            var sheet = walker.AddComponent<IsoCharacterSprite>();
            sheet.Configure(BlankVisual(_made));
            sheet.Footfalls = FootfallSource.Player;
            sheet.HoldSpeed(WalkMetresPerSecond);

            var plants = new List<(float x, int frame, int started, string surface, float time, string clip)>();
            System.Action<FootPlanted> heard = e =>
            {
                // The director heard it first (it subscribed first): its step is already started, this frame.
                string clip = null;
                for (int i = 0; i < 4; i++)
                {
                    Transform v = _director.transform.Find(FootstepPlayer.VoiceName(true, i));
                    if (v != null && v.GetComponent<AudioSource>().isPlaying && v.GetComponent<AudioSource>().time < 0.05f)
                        clip = v.GetComponent<AudioSource>().clip.name;
                }
                plants.Add((e.Position.x, sheet.Frame, _director.Footsteps.Started, _director.Footsteps.LastSurface, Time.time, clip));
            };
            EventBus.Subscribe(heard);
            try
            {
                int before = _director.Footsteps.Started;
                float x = 0f;
                while (x < 10f)
                {
                    yield return null;
                    x += WalkMetresPerSecond * Time.deltaTime;
                    walker.transform.position = new Vector3(x, 0f, 0f);
                    ears.position = new Vector3(x, 0f, 0f);
                }
                Debug.Log($"[Footsteps test] {plants.Count} plants over 10 m: " +
                          string.Join(" ", plants.ConvertAll(p => $"x{p.x:F1}/f{p.frame}/{p.surface}/{p.clip}")));
                Assert.That(plants.Count, Is.InRange(6, 10), "a step every 0.4 s at the walk (the clip's two plants a cycle)");
                for (int i = 0; i < plants.Count; i++)
                {
                    var p = plants[i];
                    Assert.That(p.frame == 0 || p.frame == 4, $"plant {i} on drawn frame {p.frame}: a foot lands on 0 or 4");
                    Assert.AreEqual(before + i + 1, p.started, $"plant {i}: voiced on the same frame");
                    string want = p.x < 5f ? "dirt" : "grass";
                    Assert.AreEqual(want, p.surface, $"plant {i} at x {p.x:F2}");
                    if (p.clip != null) StringAssert.StartsWith("step_" + want + "_", p.clip);
                    if (i > 0) Assert.AreNotEqual(plants[i - 1].frame, p.frame, "left, right, left");
                }
                for (int i = 1; i < plants.Count; i++)
                    Assert.That(plants[i].time - plants[i - 1].time, Is.InRange(0.3f, 0.55f), $"interval {i}");
                Assert.That(plants.Exists(p => p.surface == "dirt") && plants.Exists(p => p.surface == "grass"));
                Assert.That(t.PlayerGain, Is.GreaterThan(0f));
            }
            finally { EventBus.Unsubscribe(heard); }
        }

        [UnityTest]
        public IEnumerator Rain_StartsWithTheWeather_AndStopsWhenItClears()
        {
            _director = Director(_made);
            Transform ears = Ears(camera: true);
            var weather = new TestWeather { Visibility = 1f, SeaState01 = 0f };
            _env = weather;
            GameServices.Environment = weather;
            RainBedPlayer rain = _director.RainBeds;
            Assert.That(rain, Is.Not.Null);
            AudioSource ground = _director.transform.Find("RainOnGround").GetComponent<AudioSource>();

            yield return Seconds(1f);
            Assert.AreEqual(0f, VisibleRain.Intensity01, "clear: no rain drawn");
            Assert.AreEqual(0f, rain.Level);
            Assert.IsFalse(ground.isPlaying, "and none heard");

            weather.Visibility = 0.3f;
            weather.SeaState01 = 0.9f;
            yield return Seconds(1f);
            float drawn = VisibleRain.Intensity01;
            Assert.That(drawn, Is.GreaterThan(0.5f), "the weather brings the drawn rain");
            float early = rain.Level;
            Assert.That(early, Is.GreaterThan(0f).And.LessThan(RainAudioLogic.Wanted(drawn, 1.3f)), "easing in, not a jump");
            yield return Seconds(_director.RainBeds != null ? 5f : 0f);
            Assert.That(ground.isPlaying, Is.True, "the ground bed plays");
            Assert.That(ground.volume, Is.GreaterThan(0f));
            Debug.Log($"[Rain test] drawn {drawn:F3}, level after 1 s {early:F3}, after 6 s {rain.Level:F3}, ground volume {ground.volume:F4}");

            PlayerStorey.Report(this, true, 0);
            float outside = ground.volume;
            yield return Seconds(0.25f);
            Assert.That(ground.volume, Is.GreaterThan(outside * 0.9f), "a step indoors muffles the rain, it does not switch it off");
            yield return Seconds(_director.RainBeds != null ? 2.75f : 0f);
            Assert.That(ground.volume, Is.LessThan(outside * 0.6f), "under a roof the rain is lower");
            Assert.That(ground.GetComponent<AudioLowPassFilter>().enabled, Is.True, "and muffled");
            PlayerStorey.Clear();

            weather.Visibility = 1f;
            weather.SeaState01 = 0f;
            yield return Seconds(7f);
            Assert.AreEqual(0f, VisibleRain.Intensity01, "cleared");
            Assert.AreEqual(0f, rain.Level, "the rain has eased away");
            Assert.IsFalse(ground.isPlaying, "and its bed is stopped");
        }

        internal static IEnumerator Seconds(float s)
        {
            float t = 0f;
            while (t < s) { yield return null; t += Time.unscaledDeltaTime; }
        }
    }
}
