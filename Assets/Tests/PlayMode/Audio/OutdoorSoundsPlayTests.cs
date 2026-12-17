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
    /// The outdoor places and the songbirds through the real audio director: walking from inland onto a beach
    /// brings the wash in and walking back takes it out, eased and never more than two place loops; the hens are
    /// heard while they are out and not once they roost; the songbirds sing by day inland in fair weather and fall
    /// silent at night and in the rain; a roof muffles the place loops.
    /// </summary>
    public class OutdoorSoundsPlayTests
    {
        private readonly List<Object> _made = new List<Object>();
        private readonly List<AudioListener> _silenced = new List<AudioListener>();
        private AudioDirector _director;
        private IGameClock _clockWas;
        private IEnvironmentService _envWas;
        private ITidalTerrain _terrainWas;
        private IBirdPresence _birdsWas;
        private FootstepsRainHearthPlayTests.StripZones _zones;
        private readonly List<IHenYard> _yards = new List<IHenYard>();
        private float _m, _a;

        /// <summary>The sea west of <see cref="Edge"/> (under the test weather's water at -10), dry land east.</summary>
        private sealed class Coast : ITidalTerrain
        {
            public float Edge;
            public float ElevationAt(Vector2 p) => p.x < Edge ? -10.5f : 3f;
        }

        private sealed class Yard : IHenYard
        {
            public Vector2 Position { get; set; }
            public int HensOut { get; set; }
            public int HenCount => 4;
        }

        /// <summary>A clock the test sets: its seconds and its hour.</summary>
        private sealed class SetClock : IGameClock
        {
            public double Seconds;
            public float Hour = 9f;
            public double TotalSeconds => Seconds;
            public GameTime Now => new GameTime(TotalSeconds);
            public Season Season => Season.HighSummer;
            public int Year => 1;
            public int DayIndex => 1;
            public int DayOfSeason => 2;
            public Weekday Weekday => Weekday.Tuesday;
            public bool IsMarketDay => false;
            public float HourOfDay => Hour;
            public float DayFraction => Hour / 24f;
            public bool IsPaused { get; set; }
            public float TimeScale { get; set; } = 1f;
        }

        [SetUp]
        public void Remember()
        {
            _clockWas = GameServices.Clock;
            _envWas = GameServices.Environment;
            _terrainWas = GameServices.TidalTerrain;
            _birdsWas = GameServices.BirdPresence;
        }

        [TearDown]
        public void Clean()
        {
            GameServices.Clock = _clockWas;
            GameServices.Environment = _envWas;
            GameServices.TidalTerrain = _terrainWas;
            GameServices.BirdPresence = _birdsWas;
            if (_zones != null) GroundZoneSources.Unregister(_zones);
            _zones = null;
            foreach (var y in _yards) HenYards.Unregister(y);
            _yards.Clear();
            PlayerStorey.Clear();
            if (_director != null) { _director.MasterVolume = _m; _director.AmbienceVolume = _a; }
            foreach (var o in _made) if (o != null) Object.Destroy(o);
            _made.Clear();
            foreach (var l in _silenced) if (l != null) l.enabled = true;
            _silenced.Clear();
            // Nothing here holds the player's input: the opening and dialogue tests that run after rely on it.
            Assert.IsFalse(InteractionGate.IsBlocked, "InteractionGate left blocked");
            Assert.IsFalse(MoveActionClaim.IsClaimed, "MoveActionClaim left claimed");
            Assert.IsFalse(CancelKeyClaim.IsHeld, "CancelKeyClaim left held");
        }

        private Transform Begin(FootstepsRainHearthPlayTests.TestWeather weather, ITidalTerrain terrain, IGameClock clock)
        {
            _director = FootstepsRainHearthPlayTests.Director(_made);
            _m = _director.MasterVolume; _a = _director.AmbienceVolume;
            _director.MasterVolume = 1f; _director.AmbienceVolume = 0.8f;
            GameServices.Environment = weather;
            GameServices.TidalTerrain = terrain;
            GameServices.Clock = clock;
            // No gulls near: a region a previous test loaded may have left its flock.
            GameServices.BirdPresence = EmptyBirdPresence.Instance;
            _zones = new FootstepsRainHearthPlayTests.StripZones { From = new[] { -1000f }, Zone = new[] { "sand" } };
            GroundZoneSources.Register(_zones);
            foreach (var l in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                if (l.enabled) { l.enabled = false; _silenced.Add(l); }
            var go = new GameObject("[outdoor ears]");
            _made.Add(go);
            go.AddComponent<AudioListener>();
            return go.transform;
        }

        private AudioSource Voice(int i) => _director.transform.Find(PlaceLoopPlayer.VoiceName(i)).GetComponent<AudioSource>();

        /// <summary>The level a place is heard at in the two voices (the clip carries it), and how many play.</summary>
        private float Heard(string clip, out int playing)
        {
            playing = 0;
            float v = 0f;
            for (int i = 0; i < PlaceLoopMixer.Slots; i++)
            {
                AudioSource s = Voice(i);
                if (!s.isPlaying) continue;
                playing++;
                if (s.clip != null && s.clip.name == clip) v = s.volume;
            }
            return v;
        }

        [UnityTest]
        public IEnumerator Walking_InlandToTheBeachAndBack_BringsTheWashInAndTakesItOut()
        {
            var weather = new FootstepsRainHearthPlayTests.TestWeather { SeaState01 = 0.5f, Wind = 3f };
            Transform ears = Begin(weather, new Coast { Edge = 0f }, new SetClock { Seconds = 5000d });
            Assert.That(_director.Places, Is.Not.Null);
            Assert.That(_director.Places.ClipFor(PlaceLoop.SandWash), Is.Not.Null, "the shipped set fills the slot");
            ears.position = new Vector3(150f, 0f, 0f);
            // Long enough for whatever a previous test left sounding to ease out.
            yield return FootstepsRainHearthPlayTests.Seconds(8f);
            Assert.AreEqual(0f, Heard("shore_sand", out int inland), "150 m inland: no wash");
            Assert.AreEqual(0, inland, "and no place loop running at all");

            float x = 150f, last = 0f, maxRise = 0f, peak = 0f;
            var marks = new List<string>();
            while (x > 3f)
            {
                yield return null;
                x = Mathf.Max(3f, x - 3f * Time.unscaledDeltaTime * 6f);   // a brisk walk in, six times the pace
                ears.position = new Vector3(x, 0f, 0f);
                float v = Heard("shore_sand", out int playing);
                Assert.That(playing, Is.LessThanOrEqualTo(2));
                maxRise = Mathf.Max(maxRise, v - last);
                last = v;
                peak = Mathf.Max(peak, v);
                if (marks.Count < 40 && Time.frameCount % 10 == 0) marks.Add($"x{x:F0}:{v:F3}");
            }
            yield return FootstepsRainHearthPlayTests.Seconds(_director.Places != null ? 4f : 0f);
            float atWater = Heard("shore_sand", out int nearPlaying);
            Debug.Log($"[Outdoor test] walk in: {string.Join(" ", marks)}; at the water {atWater:F4}, playing {nearPlaying}, " +
                      $"reading sand {_director.Places.Reading.Sand:F1} m, biggest rise per frame {maxRise:F4}");
            Assert.That(atWater, Is.GreaterThan(0.05f), "at the water the wash is up");
            Assert.That(maxRise, Is.LessThan(0.05f), "eased in, never a jump");

            PlayerStorey.Report(this, true, 0);
            yield return FootstepsRainHearthPlayTests.Seconds(2f);
            float under = Heard("shore_sand", out _);
            Assert.That(under, Is.LessThan(atWater * 0.6f).And.GreaterThan(0f), "under a roof it is muffled, not gone");
            PlayerStorey.Clear();

            ears.position = new Vector3(150f, 0f, 0f);
            yield return FootstepsRainHearthPlayTests.Seconds(0.6f);
            Assert.That(Heard("shore_sand", out _), Is.GreaterThan(0f), "it eases out, it does not cut");
            yield return FootstepsRainHearthPlayTests.Seconds(2.4f);
            Assert.That(Heard("shore_sand", out _), Is.GreaterThan(0f), "three seconds on it is still leaving: about 5 s, not 3");
            yield return FootstepsRainHearthPlayTests.Seconds(4f);
            Assert.AreEqual(0f, Heard("shore_sand", out int after));
            Assert.AreEqual(0, after, "back inland: every place loop stopped");
        }

        private float Bed() => _director.transform.Find("Bed").GetComponent<AudioSource>().volume;

        [UnityTest]
        public IEnumerator SeaBeds_FollowHowNearTheSeaIs_ThroughWallsToo_AndKeepTodaysLevelWithoutTerrain()
        {
            var weather = new FootstepsRainHearthPlayTests.TestWeather { SeaState01 = 0f, Wind = 1f };
            Transform ears = Begin(weather, new Coast { Edge = 0f }, new SetClock { Seconds = 5000d });
            ears.position = new Vector3(1f, 0f, 0f);
            yield return FootstepsRainHearthPlayTests.Seconds(5f);
            float water = Bed();
            float seaGain = Resources.Load<AudioClipSetDef>("AudioClipSet").Outdoor.Sea.Gain;
            Assert.That(water, Is.GreaterThan(0.7f * seaGain), "at the waterline: the bed at its level (bus 0.8 x the sea gain)");

            var marks = new List<string>();
            float last = water, x = 1f;
            while (x < 60f)
            {
                yield return null;
                x += 3f * Time.unscaledDeltaTime;   // the walk inland
                ears.position = new Vector3(x, 0f, 0f);
                float v = Bed();
                Assert.That(v, Is.LessThanOrEqualTo(last + 0.002f), $"walking away it never rises (x {x:F1})");
                last = v;
                if (Time.frameCount % 30 == 0) marks.Add($"x{x:F0}:{v:F3}");
            }
            yield return FootstepsRainHearthPlayTests.Seconds(3f);
            float inland = Bed();
            ears.position = new Vector3(15f, 0f, 0f);
            yield return FootstepsRainHearthPlayTests.Seconds(4f);
            float mid = Bed();
            Debug.Log($"[Sea test] walk: {string.Join(" ", marks)}; water {water:F3}, 15 m {mid:F3}, 60 m {inland:F4}");
            Assert.That(inland, Is.LessThan(water * 0.05f), "60 m inland: near silent");
            Assert.That(mid, Is.InRange(water * 0.25f, water * 0.75f), "15 m: about half");

            // Indoors right on the shore: lower and muffled, eased over about 0.8 s.
            ears.position = new Vector3(3f, 0f, 0f);
            yield return FootstepsRainHearthPlayTests.Seconds(6f);
            float outside = Bed();
            float washOut = Heard("shore_sand", out _);
            PlayerStorey.Report(this, true, 0);
            yield return FootstepsRainHearthPlayTests.Seconds(0.2f);
            Assert.That(Bed(), Is.GreaterThan(outside * 0.4f), "it eases under the roof, no cut");
            yield return FootstepsRainHearthPlayTests.Seconds(1f);
            float inside = Bed();
            float washIn = Heard("shore_sand", out _);
            var lp = _director.transform.Find("Bed").GetComponent<AudioLowPassFilter>();
            AudioLowPassFilter washLp = null;
            for (int i = 0; i < 2; i++)
            {
                var v = _director.transform.Find(PlaceLoopPlayer.VoiceName(i)).GetComponent<AudioSource>();
                if (v.clip != null && v.clip.name == "shore_sand") washLp = v.GetComponent<AudioLowPassFilter>();
            }
            Debug.Log($"[Sea test] shore house: outside {outside:F3}, inside {inside:F3}, low-pass {(lp != null && lp.enabled ? lp.cutoffFrequency : 0f):F0} Hz; " +
                      $"wash outside {washOut:F4}, inside {washIn:F4}, its low-pass {(washLp != null && washLp.enabled ? washLp.cutoffFrequency : 0f):F0} Hz");
            Assert.That(inside, Is.InRange(outside * 0.1f, outside * 0.3f), "a soft murmur");
            Assert.That(lp != null && lp.enabled && lp.cutoffFrequency < 1000f, "muffled through the walls");
            Assert.That(washOut, Is.GreaterThan(0f), "the wash is heard at the shore house");
            Assert.That(washIn, Is.InRange(washOut * 0.1f, washOut * 0.3f), "the wash comes through the walls as the bed does");
            Assert.That(washLp != null && washLp.enabled && washLp.cutoffFrequency < 1000f, "and muffled the same");
            PlayerStorey.Clear();
            yield return FootstepsRainHearthPlayTests.Seconds(1.2f);
            Assert.That(lp.enabled, Is.False, "outdoors again: no muffle");
            Assert.That(washLp.enabled, Is.False, "on the wash either");

            // The wind warning is unchanged inland, where the bed is gone.
            ears.position = new Vector3(60f, 0f, 0f);
            weather.Wind = 14f;
            yield return FootstepsRainHearthPlayTests.Seconds(4f);
            float tell = _director.transform.Find("WindTell").GetComponent<AudioSource>().volume;
            Debug.Log($"[Sea test] inland in a blow: tell {tell:F3}, bed {Bed():F4}");
            Assert.That(tell, Is.GreaterThan(0.1f), "the rising-wind warning stands clear inland");
            weather.Wind = 1f;

            // No terrain to ask: today's level.
            GameServices.TidalTerrain = null;
            yield return FootstepsRainHearthPlayTests.Seconds(4f);
            Assert.That(Bed(), Is.GreaterThan(0.7f * seaGain), "without an answer the bed keeps its full level");
        }

        [UnityTest]
        public IEnumerator FlatCalm_LeavesTheWashNearlySilent()
        {
            var weather = new FootstepsRainHearthPlayTests.TestWeather { SeaState01 = 0f, Wind = 1f };
            Transform ears = Begin(weather, new Coast { Edge = 0f }, new SetClock { Seconds = 5000d });
            ears.position = new Vector3(3f, 0f, 0f);
            yield return FootstepsRainHearthPlayTests.Seconds(7f);
            float calm = Heard("shore_sand", out _);
            weather.SeaState01 = 0.5f;
            yield return FootstepsRainHearthPlayTests.Seconds(7f);
            float lively = Heard("shore_sand", out _);
            Debug.Log($"[Outdoor test] wash at the water: flat calm {calm:F4}, sea state 0.5 {lively:F4}");
            Assert.That(calm, Is.GreaterThan(0f).And.LessThan(lively * 0.25f), "a glassy sea barely breaks");
        }

        [UnityTest]
        public IEnumerator Hens_AreHeardWhileOut_AndNotOnceTheyRoost()
        {
            var weather = new FootstepsRainHearthPlayTests.TestWeather { SeaState01 = 0.2f, Wind = 2f };
            Transform ears = Begin(weather, new Coast { Edge = -5000f }, new SetClock { Seconds = 5000d });
            var yard = new Yard { Position = new Vector2(500f, 0f), HensOut = 3 };
            HenYards.Register(yard);
            _yards.Add(yard);
            ears.position = new Vector3(504f, 0f, 0f);
            yield return FootstepsRainHearthPlayTests.Seconds(6f);
            float out3 = Heard("hens", out _);
            Assert.That(out3, Is.GreaterThan(0.02f), "hens out four metres away");
            yard.HensOut = 0;
            yield return FootstepsRainHearthPlayTests.Seconds(7f);
            Assert.AreEqual(0f, Heard("hens", out int playing), "roosting: none");
            Assert.AreEqual(0, playing);
        }

        [UnityTest]
        public IEnumerator Songbirds_SingByDayInland_AndFallSilentAtNightAndInRain()
        {
            var weather = new FootstepsRainHearthPlayTests.TestWeather { SeaState01 = 0.1f, Wind = 2f };
            var clock = new SetClock { Seconds = 3000d, Hour = 9f };
            Transform ears = Begin(weather, new Coast { Edge = -5000f }, clock);
            // The rain is drawn in a view: the ears carry the camera, so no scene's leftover one is relied on.
            ears.gameObject.tag = "MainCamera";
            ears.gameObject.AddComponent<Camera>().orthographic = true;
            ears.position = new Vector3(400f, 0f, -10f);
            AudioSource birds = _director.transform.Find("Songbirds").GetComponent<AudioSource>();
            SongbirdTuning s = Resources.Load<AudioClipSetDef>("AudioClipSet").Outdoor.Songbirds;   // what the director plays
            float[] lengths = _director.Songbirds.Lengths;
            Assert.AreEqual(8, lengths.Length, "the eight phrases are loaded");
            yield return FootstepsRainHearthPlayTests.Seconds(s.FollowSeconds + 0.5f);   // the conditions come up first
            Assert.That(_director.Songbirds.Conditions, Is.GreaterThan(0.9f), "a fair morning inland");

            // Two phrases in turn, the clock set just inside each: each plays once, and they are not the same take.
            int[] heard = new int[2];
            double at = 3000d + 2d * s.GapMaxSeconds;   // past any phrase the held clock already started
            for (int k = 0; k < 2; k++)
            {
                long slot; int take; double start;
                while (!OutdoorAudioLogic.PhraseAt(at, weather.WorldSeed, s, lengths, out slot, out take, out start)) at += 0.25d;
                clock.Seconds = start + 0.1d;
                yield return FootstepsRainHearthPlayTests.Seconds(0.5f);
                Debug.Log($"[Outdoor test] songbird phrase {k}: slot {slot} take {take} ({lengths[take]:F2} s), playing {birds.isPlaying}, " +
                          $"clip {(birds.clip != null ? birds.clip.name : "none")}, volume {birds.volume:F4}");
                Assert.That(birds.isPlaying && birds.volume > 0f, "a phrase sounding");
                Assert.AreEqual(take, _director.Songbirds.LastTake, "the scheduled take");
                Assert.IsFalse(birds.loop, "a phrase plays once");
                heard[k] = take;
                yield return FootstepsRainHearthPlayTests.Seconds(lengths[take] + 0.3f);
                Assert.IsFalse(birds.isPlaying, "and ends: the silence between is real silence");
                at = start + lengths[take] + 0.1d;
            }
            Assert.AreNotEqual(heard[0], heard[1], "never the same phrase twice running");

            clock.Hour = 1f;
            yield return FootstepsRainHearthPlayTests.Seconds(s.FollowSeconds + s.FadeSeconds + 0.5f);
            Assert.AreEqual(0f, _director.Songbirds.Level, "night: silent");
            Assert.IsFalse(birds.isPlaying, "and stopped");

            clock.Hour = 9f;
            weather.Visibility = 0.3f;
            weather.SeaState01 = 0.9f;
            yield return FootstepsRainHearthPlayTests.Seconds(s.FollowSeconds + s.FadeSeconds + 1.5f);
            Assert.That(VisibleRain.Intensity01, Is.GreaterThan(0.3f), "the rain is drawn");
            Assert.AreEqual(0f, _director.Songbirds.Level, "rain: silent");
        }
    }
}
