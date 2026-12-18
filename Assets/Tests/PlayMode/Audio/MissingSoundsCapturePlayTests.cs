using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.Audio;
using HiddenHarbours.Core;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.Audio
{
    /// <summary>
    /// Opt-in demo captures for the sand, grass, wading and meadow sounds, heard through the real audio director at
    /// the shipped levels (set <c>HH_SOUND_CAPTURE_DIR</c>; ignored otherwise): a walk from grass onto sand, into the
    /// ankle-deep water and on into water over the shins, in a breeze; then the breeze in a dry field, heard alone.
    /// Each capture is a 32-bit float WAV with a notes file. It reads only what the director had before these sounds
    /// (its voices by name), so the same demo runs on the commit before them for a before-and-after pair.
    /// </summary>
    public class MissingSoundsCapturePlayTests
    {
        private const string CaptureDirVariable = "HH_SOUND_CAPTURE_DIR";
        private const float Master = 1f, Ambience = 0.8f, Sfx = 1f, Music = 0.6f;   // the authored faders
        private const float Breeze = 6f;   // m/s: a fresh breeze, under the rising-wind tell's onset

        private readonly List<Object> _made = new List<Object>();
        private readonly List<AudioListener> _silenced = new List<AudioListener>();
        private FootstepsRainHearthPlayTests.StripZones _zones;
        private AudioDirector _director;
        private float _m, _a, _s, _mu;
        private IGameClock _clockWas;
        private IEnvironmentService _envWas;
        private string _regionWas;
        private ITidalTerrain _terrainWas;
        private bool _terrainSet;

        private sealed class Tap : MonoBehaviour
        {
            private readonly object _gate = new object();
            private float[] _buffer = new float[0];
            private int _written;
            private bool _armed;
            public int Channels { get; private set; }
            public void Arm(int samples) { lock (_gate) { _buffer = new float[samples]; _written = 0; _armed = true; } }
            public bool Armed { get { lock (_gate) return _armed; } }
            public int Written { get { lock (_gate) return _written; } }
            public float[] Take() { lock (_gate) return _buffer; }
            private void OnAudioFilterRead(float[] data, int channels)
            {
                lock (_gate)
                {
                    Channels = channels;
                    if (!_armed) return;
                    int n = Math.Min(data.Length, _buffer.Length - _written);
                    Array.Copy(data, 0, _buffer, _written, n);
                    _written += n;
                    if (_written >= _buffer.Length) _armed = false;
                }
            }
        }

        private sealed class MiddayClock : IGameClock
        {
            public double TotalSeconds => 86400d + 11d * 3600d + Time.timeAsDouble;
            public GameTime Now => new GameTime(TotalSeconds);
            public Season Season => Season.HighSummer;
            public int Year => 1;
            public int DayIndex => 1;
            public int DayOfSeason => 2;
            public Weekday Weekday => Weekday.Tuesday;
            public bool IsMarketDay => false;
            public float HourOfDay => 11f;
            public float DayFraction => 11f / 24f;
            public bool IsPaused { get; set; }
            public float TimeScale { get; set; } = 1f;
        }

        /// <summary>Dry ground, then from <see cref="ShallowFromX"/> a few centimetres under the test weather's water
        /// (which stands at -10), and from <see cref="DeepFromX"/> water over the shins.</summary>
        private sealed class Shelving : ITidalTerrain
        {
            public float ShallowFromX = float.PositiveInfinity, DeepFromX = float.PositiveInfinity;
            public float ElevationAt(Vector2 p) => p.x >= DeepFromX ? -10.4f : p.x >= ShallowFromX ? -10.1f : 5f;
        }

        [SetUp]
        public void Remember()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(CaptureDirVariable)))
                Assert.Ignore("The missing-sounds demos run only when " + CaptureDirVariable + " names a capture folder.");
            _clockWas = GameServices.Clock;
            _envWas = GameServices.Environment;
            _regionWas = GameServices.CurrentRegionId;
            _terrainWas = GameServices.TidalTerrain;
            _terrainSet = true;
        }

        [TearDown]
        public void Clean()
        {
            if (_terrainSet)
            {
                GameServices.Clock = _clockWas;
                GameServices.Environment = _envWas;
                GameServices.CurrentRegionId = _regionWas;
                GameServices.TidalTerrain = _terrainWas;
            }
            _terrainSet = false;
            if (_zones != null) GroundZoneSources.Unregister(_zones);
            _zones = null;
            PlayerStorey.Clear();
            if (_director != null)
            {
                _director.MasterVolume = _m; _director.AmbienceVolume = _a; _director.SfxVolume = _s; _director.MusicVolume = _mu;
            }
            foreach (var o in _made) if (o != null) Object.Destroy(o);
            _made.Clear();
            foreach (var l in _silenced) if (l != null) l.enabled = true;
            _silenced.Clear();
        }

        // ---- helpers ----------------------------------------------------------------------------------

        private void Faders(float master, float amb, float sfx, float music)
        {
            _director.MasterVolume = master; _director.AmbienceVolume = amb; _director.SfxVolume = sfx; _director.MusicVolume = music;
        }

        private (Transform ears, Tap tap) Ears()
        {
            foreach (var l in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                if (l.enabled) { l.enabled = false; _silenced.Add(l); }
            var go = new GameObject("[capture ears]");
            _made.Add(go);
            go.AddComponent<AudioListener>();
            Tap tap = go.AddComponent<Tap>();
            go.transform.position = new Vector3(0f, 0f, -10f);
            return (go.transform, tap);
        }

        private static void Put(Transform t, Vector2 at) => t.position = new Vector3(at.x, at.y, t.position.z);

        private IEnumerator Begin(float wind, ITidalTerrain terrain, float[] from, string[] zones)
        {
            _director = FootstepsRainHearthPlayTests.Director(_made);
            _m = _director.MasterVolume; _a = _director.AmbienceVolume; _s = _director.SfxVolume; _mu = _director.MusicVolume;
            Faders(Master, Ambience, Sfx, Music);
            GameServices.Clock = new MiddayClock();
            GameServices.Environment = new FootstepsRainHearthPlayTests.TestWeather { Visibility = 1f, SeaState01 = 0.2f, Wind = wind };
            GameServices.CurrentRegionId = "region.st_peters";
            GameServices.TidalTerrain = terrain;
            _zones = new FootstepsRainHearthPlayTests.StripZones { From = from, Zone = zones };
            GroundZoneSources.Register(_zones);
            double dsp0 = AudioSettings.dspTime;
            yield return FootstepsRainHearthPlayTests.Seconds(0.5f);
            if (AudioSettings.dspTime - dsp0 <= 0.0) Assert.Inconclusive("the DSP clock did not move: no audio output");
        }

        private static IEnumerator Capture(Tap tap, float seconds, Action<float> each, string name, StringBuilder notes)
        {
            int rate = AudioSettings.outputSampleRate;
            int ch = Math.Max(1, tap.Channels);
            tap.Arm((int)(seconds * rate) * ch);
            float t = 0f;
            while (tap.Armed)
            {
                each?.Invoke(t);
                yield return null;
                t += Time.unscaledDeltaTime;
            }
            WriteWav(name, tap.Take(), ch, rate);
            notes?.AppendLine($"wrote {name}: {seconds:F1} s");
        }

        private static void WriteWav(string name, float[] samples, int channels, int rate)
        {
            string dir = Environment.GetEnvironmentVariable(CaptureDirVariable);
            if (string.IsNullOrEmpty(dir)) return;
            Directory.CreateDirectory(dir);
            using (var w = new BinaryWriter(File.Create(Path.Combine(dir, name))))
            {
                int bytes = samples.Length * 4;
                w.Write(new[] { (byte)'R', (byte)'I', (byte)'F', (byte)'F' });
                w.Write(36 + bytes);
                w.Write(new[] { (byte)'W', (byte)'A', (byte)'V', (byte)'E', (byte)'f', (byte)'m', (byte)'t', (byte)' ' });
                w.Write(16);
                w.Write((short)3);
                w.Write((short)channels);
                w.Write(rate);
                w.Write(rate * channels * 4);
                w.Write((short)(channels * 4));
                w.Write((short)32);
                w.Write(new[] { (byte)'d', (byte)'a', (byte)'t', (byte)'a' });
                w.Write(bytes);
                foreach (float f in samples) w.Write(f);
            }
        }

        private static void WriteNote(string name, string text)
        {
            string dir = Environment.GetEnvironmentVariable(CaptureDirVariable);
            if (string.IsNullOrEmpty(dir)) return;
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, name), text);
        }

        /// <summary>A voice's volume by its name under the director (-1 when it has no such voice).</summary>
        private static float Volume(AudioDirector d, string child)
        {
            Transform t = d.transform.Find(child);
            return t != null ? t.GetComponent<AudioSource>().volume : -1f;
        }

        // ---- the demos ----------------------------------------------------------------------------------

        /// <summary>
        /// Grass, sand, ankle-deep water, water over the shins: 15 m (5 s) each at the walk, in a fresh breeze, the
        /// listener with the walker. The whole walk with everything up, then each leg again with only the steps up.
        /// </summary>
        [UnityTest]
        public IEnumerator Missing1_GrassSandAndIntoTheWater_InABreeze()
        {
            const float Leg = 15f;
            yield return Begin(Breeze, new Shelving { ShallowFromX = 2f * Leg, DeepFromX = 3f * Leg },
                               new[] { -1000f, Leg }, new[] { "grass", "sand" });
            var (ears, tap) = Ears();
            var walker = new GameObject("[capture walker]");
            _made.Add(walker);
            walker.AddComponent<SpriteRenderer>();
            var sheet = walker.AddComponent<IsoCharacterSprite>();
            sheet.Configure(FootstepsRainHearthPlayTests.BlankVisual(_made));
            sheet.Footfalls = FootfallSource.Player;
            sheet.HoldSpeed(0f);
            walker.transform.position = new Vector3(-1f, 0f, 0f);
            Put(ears, new Vector2(-1f, 0f));
            yield return FootstepsRainHearthPlayTests.Seconds(6f);

            float speed = FootstepsRainHearthPlayTests.WalkMetresPerSecond;
            string[] legs = { "grass", "sand", "shallow", "deep" };
            var notes = new StringBuilder();
            var grounds = new List<string>();
            notes.AppendLine($"rate={AudioSettings.outputSampleRate} legs={string.Join(",", legs)} leg_seconds={Leg / speed:F2} wind={Breeze}");
            float t0 = 0f;
            Action<FootPlanted> heard = e =>
            {
                grounds.Add(_director.Footsteps.LastSurface);
                notes.AppendLine($"step {t0:F2} {e.Position.x:F2} {_director.Footsteps.LastSurface}");
            };
            EventBus.Subscribe(heard);
            try
            {
                sheet.HoldSpeed(speed);
                yield return Capture(tap, legs.Length * Leg / speed, t =>
                {
                    t0 = t;
                    float x = t * speed;
                    walker.transform.position = new Vector3(x, 0f, 0f);
                    Put(ears, new Vector2(x, 0f));
                    if (Mathf.Repeat(t, 1f) < Time.unscaledDeltaTime)
                        notes.AppendLine($"t {t:F1} x {x:F1} meadow_voice {Volume(_director, "MeadowWind"):F3}");
                }, "missing1_walk.wav", notes);
            }
            finally { EventBus.Unsubscribe(heard); }

            Faders(Master, 0f, Sfx, 0f);
            for (int i = 0; i < legs.Length; i++)
            {
                float x0 = i * Leg;
                sheet.HoldSpeed(0f);
                walker.transform.position = new Vector3(x0, 0f, 0f);
                Put(ears, new Vector2(x0, 0f));
                yield return FootstepsRainHearthPlayTests.Seconds(0.5f);
                sheet.HoldSpeed(speed);
                yield return Capture(tap, Leg / speed, t =>
                {
                    float x = x0 + t * speed;
                    walker.transform.position = new Vector3(x, 0f, 0f);
                    Put(ears, new Vector2(x, 0f));
                }, $"missing1_steps_alone_{legs[i]}.wav", notes);
            }
            sheet.HoldSpeed(0f);
            Faders(Master, Ambience, Sfx, Music);
            var counts = new Dictionary<string, int>();
            foreach (string g in grounds) counts[g ?? "(silent)"] = counts.TryGetValue(g ?? "(silent)", out int c) ? c + 1 : 1;
            var line = new StringBuilder();
            foreach (var kv in counts) line.Append(kv.Key).Append(' ').Append(kv.Value).Append("; ");
            notes.AppendLine("grounds heard: " + line);
            WriteNote("missing1_notes.txt", notes.ToString());
            Debug.Log("[Missing capture] walk grounds: " + line);
            Assert.That(grounds.Count, Is.GreaterThan(30), "a step about every 0.4 s for 20 s");
        }

        /// <summary>A dry field of grass in a breeze, far from any water: the ambience alone for 16 s, then the same with
        /// the wind dropping to still.</summary>
        [UnityTest]
        public IEnumerator Missing2_AFieldInABreeze_TheAmbienceAlone()
        {
            var weather = new FootstepsRainHearthPlayTests.TestWeather { Visibility = 1f, SeaState01 = 0.2f, Wind = Breeze };
            yield return Begin(Breeze, new Shelving(), new[] { -1000f }, new[] { "grass" });
            GameServices.Environment = weather;
            var (ears, tap) = Ears();
            Put(ears, Vector2.zero);
            Faders(Master, Ambience, 0f, 0f);
            yield return FootstepsRainHearthPlayTests.Seconds(8f);
            var notes = new StringBuilder();
            notes.AppendLine($"rate={AudioSettings.outputSampleRate} wind={Breeze} meadow_voice {Volume(_director, "MeadowWind"):F3}");
            yield return Capture(tap, 16f, null, "missing2_field_breeze.wav", notes);
            weather.Wind = 0f;
            yield return FootstepsRainHearthPlayTests.Seconds(8f);
            notes.AppendLine($"still: meadow_voice {Volume(_director, "MeadowWind"):F3}");
            yield return Capture(tap, 8f, null, "missing2_field_still.wav", notes);
            Faders(Master, Ambience, Sfx, Music);
            WriteNote("missing2_notes.txt", notes.ToString());
            Debug.Log("[Missing capture] field: " + notes.ToString().Replace('\n', ' '));
        }
    }
}
