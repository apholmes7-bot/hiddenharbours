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
    /// The three demos, heard through the real audio director at the shipped levels: a walk from dirt over
    /// grass onto a wharf with the sea and the village tune running; the rain coming on and the player stepping
    /// indoors; a tavern evening with the band and the hearth. When <c>HH_SOUND_CAPTURE_DIR</c> names a folder,
    /// each capture is written there as a 32-bit float WAV with a notes file (step times, voice levels) for the
    /// loudness to be measured offline, with each layer alone beside it. Without audio output it is inconclusive.
    /// </summary>
    public class FootstepsRainHearthCapturePlayTests
    {
        private const string CaptureDirVariable = "HH_SOUND_CAPTURE_DIR";
        private const float Master = 1f, Ambience = 0.8f, Sfx = 1f, Music = 0.6f;   // the authored faders
        private const string StPeters = "region.st_peters";
        private const string Tavern = "tavern.st_peters";

        private readonly List<Object> _made = new List<Object>();
        private readonly List<AudioListener> _silenced = new List<AudioListener>();
        private readonly List<IStandableSurface> _surfaces = new List<IStandableSurface>();
        private FootstepsRainHearthPlayTests.StripZones _zones;
        private IMusicVenue _venue;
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

        private sealed class Wharf : IStandableSurface
        {
            public float FromX;
            public string Id => "wharf.test";
            public bool TryGetDeckElevation(Vector2 p, out float e) { e = 2f; return p.x >= FromX; }
        }

        private sealed class Venue : IMusicVenue
        {
            public string VenueId { get; set; }
            public bool MusicWanted { get; set; }
            public bool ListenerInside { get; set; }
            public Vector2 Position { get; set; }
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

        [SetUp]
        public void Remember()
        {
            _clockWas = GameServices.Clock;
            _envWas = GameServices.Environment;
            _regionWas = GameServices.CurrentRegionId;
        }

        [TearDown]
        public void Clean()
        {
            GameServices.Clock = _clockWas;
            GameServices.Environment = _envWas;
            GameServices.CurrentRegionId = _regionWas;
            if (_terrainSet) GameServices.TidalTerrain = _terrainWas;
            _terrainSet = false;
            if (_zones != null) GroundZoneSources.Unregister(_zones);
            _zones = null;
            foreach (var s in _surfaces) StandableSurfaces.Unregister(s);
            _surfaces.Clear();
            if (_venue != null) MusicVenues.Unregister(_venue);
            _venue = null;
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

        private (Transform ears, Tap tap) Ears(bool camera)
        {
            foreach (var l in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                if (l.enabled) { l.enabled = false; _silenced.Add(l); }
            var go = new GameObject("[capture ears]");
            _made.Add(go);
            go.AddComponent<AudioListener>();
            Tap tap = go.AddComponent<Tap>();
            if (camera)
            {
                go.tag = "MainCamera";
                var cam = go.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 6f;
            }
            go.transform.position = new Vector3(0f, 0f, -10f);
            return (go.transform, tap);
        }

        private static void Put(Transform t, Vector2 at) => t.position = new Vector3(at.x, at.y, t.position.z);

        private IEnumerator Begin()
        {
            _director = FootstepsRainHearthPlayTests.Director(_made);
            _m = _director.MasterVolume; _a = _director.AmbienceVolume; _s = _director.SfxVolume; _mu = _director.MusicVolume;
            Faders(Master, Ambience, Sfx, Music);
            double dsp0 = AudioSettings.dspTime;
            yield return FootstepsRainHearthPlayTests.Seconds(0.5f);
            if (AudioSettings.dspTime - dsp0 <= 0.0) Assert.Inconclusive("the DSP clock did not move: no audio output");
        }

        /// <summary>Capture <paramref name="seconds"/>, calling <paramref name="each"/> every frame with the
        /// seconds into the capture and the frames written so far.</summary>
        private static IEnumerator Capture(Tap tap, float seconds, Action<float, int> each, Action<float[], int> done)
        {
            int rate = AudioSettings.outputSampleRate;
            int ch = Math.Max(1, tap.Channels);
            tap.Arm((int)(seconds * rate) * ch);
            float t = 0f;
            while (tap.Armed)
            {
                each?.Invoke(t, tap.Written / ch);
                yield return null;
                t += Time.unscaledDeltaTime;
            }
            done(tap.Take(), ch);
        }

        private static void WriteWav(string name, float[] samples, int channels)
        {
            string dir = Environment.GetEnvironmentVariable(CaptureDirVariable);
            if (string.IsNullOrEmpty(dir)) return;
            Directory.CreateDirectory(dir);
            int rate = AudioSettings.outputSampleRate;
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

        private static float Volume(AudioDirector d, string child)
        {
            Transform t = d.transform.Find(child);
            return t != null ? t.GetComponent<AudioSource>().volume : -1f;
        }

        // ---- 1 and 4. the walks -------------------------------------------------------------------------

        /// <summary>Wet ground for the water leg: the terrain lies under the test weather's water level from
        /// <see cref="FromX"/> on, dry before it.</summary>
        private sealed class Foreshore : ITidalTerrain
        {
            public float FromX;
            public float ElevationAt(Vector2 p) => p.x >= FromX ? -10.2f : 5f;   // TestWeather's water stands at -10
        }

        /// <summary>
        /// One walk at the walk's pace, leg by leg (<paramref name="legMetres"/> each), the listener with the
        /// walker: the whole walk with everything up; then, standing, the bed and the music alone (the steps'
        /// fader down); then each leg again with only the steps up. Returns each step's ground.
        /// </summary>
        private IEnumerator Walk(string name, string[] legs, float legMetres, List<string> grounds)
        {
            var (ears, tap) = Ears(camera: false);
            var walker = new GameObject("[capture walker]");
            _made.Add(walker);
            walker.AddComponent<SpriteRenderer>();
            var sheet = walker.AddComponent<IsoCharacterSprite>();
            sheet.Configure(FootstepsRainHearthPlayTests.BlankVisual(_made));
            sheet.Footfalls = FootfallSource.Player;
            sheet.HoldSpeed(0f);
            walker.transform.position = new Vector3(-1f, 0f, 0f);
            Put(ears, new Vector2(-1f, 0f));
            yield return FootstepsRainHearthPlayTests.Seconds(6f);   // the village tune comes in

            float speed = FootstepsRainHearthPlayTests.WalkMetresPerSecond;
            var notes = new StringBuilder();
            notes.AppendLine($"rate={AudioSettings.outputSampleRate} legs={string.Join(",", legs)} leg_seconds={legMetres / speed:F2}");
            int frameNow = 0;
            Action<FootPlanted> heard = e =>
            {
                grounds.Add(_director.Footsteps.LastSurface);
                notes.AppendLine($"step {frameNow} {e.Position.x:F2} {(e.Left ? "L" : "R")} {_director.Footsteps.LastSurface}");
            };
            EventBus.Subscribe(heard);
            try
            {
                sheet.HoldSpeed(speed);
                yield return Capture(tap, legs.Length * legMetres / speed, (t, f) =>
                {
                    frameNow = f;
                    float x = t * speed;
                    walker.transform.position = new Vector3(x, 0f, 0f);
                    Put(ears, new Vector2(x, 0f));
                }, (s, ch) => WriteWav($"{name}_walk.wav", s, ch));
            }
            finally { EventBus.Unsubscribe(heard); }

            sheet.HoldSpeed(0f);
            walker.transform.position = new Vector3(-1f, 0f, 0f);
            Put(ears, new Vector2(-1f, 0f));
            Faders(Master, Ambience, 0f, Music);
            yield return FootstepsRainHearthPlayTests.Seconds(1.5f);
            yield return Capture(tap, 8f, null, (s, ch) => WriteWav($"{name}_bed_music_alone.wav", s, ch));
            Faders(Master, Ambience, 0f, 0f);
            yield return FootstepsRainHearthPlayTests.Seconds(1.5f);
            yield return Capture(tap, 6f, null, (s, ch) => WriteWav($"{name}_bed_alone.wav", s, ch));
            Faders(Master, 0f, 0f, Music);
            yield return FootstepsRainHearthPlayTests.Seconds(1.5f);
            yield return Capture(tap, 6f, null, (s, ch) => WriteWav($"{name}_music_alone.wav", s, ch));

            Faders(Master, 0f, Sfx, 0f);
            for (int i = 0; i < legs.Length; i++)
            {
                float x0 = i * legMetres;
                walker.transform.position = new Vector3(x0, 0f, 0f);
                Put(ears, new Vector2(x0, 0f));
                yield return null;
                sheet.HoldSpeed(speed);
                yield return Capture(tap, legMetres / speed, (t, f) =>
                {
                    float x = x0 + t * speed;
                    walker.transform.position = new Vector3(x, 0f, 0f);
                    Put(ears, new Vector2(x, 0f));
                }, (s, ch) => WriteWav($"{name}_steps_alone_{legs[i]}.wav", s, ch));
                sheet.HoldSpeed(0f);
                yield return FootstepsRainHearthPlayTests.Seconds(0.5f);
            }
            Faders(Master, Ambience, Sfx, Music);
            WriteNote($"{name}_notes.txt", notes.ToString());
            Debug.Log($"[Footsteps capture] {name}: {grounds.Count} steps");
        }

        [UnityTest]
        public IEnumerator Demo1_AWalk_DirtGrassWharf_WithTheSeaAndTheVillageTune()
        {
            yield return Begin();
            GameServices.Clock = new MiddayClock();
            GameServices.Environment = null;
            GameServices.CurrentRegionId = StPeters;
            const float Leg = 24f;   // metres per ground: 8 s at the walk
            _zones = new FootstepsRainHearthPlayTests.StripZones { From = new[] { -1000f, Leg }, Zone = new[] { "dirt", "grass" } };
            GroundZoneSources.Register(_zones);
            var wharf = new Wharf { FromX = 2f * Leg };
            StandableSurfaces.Register(wharf);
            _surfaces.Add(wharf);

            var grounds = new List<string>();
            yield return Walk("demo1", new[] { "dirt", "grass", "wharf" }, Leg, grounds);
            Assert.That(grounds.Count, Is.GreaterThan(40), "a step every 0.4 s for 24 s");
            Assert.That(grounds.Contains("dirt") && grounds.Contains("grass") && grounds.Contains("boat_deck"),
                        "dirt, grass and the wharf's planks");
        }

        [UnityTest]
        public IEnumerator Demo4_AWalk_GravelShingleMudShallowWater()
        {
            yield return Begin();
            GameServices.Clock = new MiddayClock();
            var weather = new FootstepsRainHearthPlayTests.TestWeather { Visibility = 1f, SeaState01 = 0f };
            GameServices.Environment = weather;
            GameServices.CurrentRegionId = StPeters;
            const float Leg = 15f;   // 5 s a ground
            _terrainWas = GameServices.TidalTerrain;
            _terrainSet = true;
            GameServices.TidalTerrain = new Foreshore { FromX = 3f * Leg };
            _zones = new FootstepsRainHearthPlayTests.StripZones
            {
                From = new[] { -1000f, Leg, 2f * Leg },
                Zone = new string[] { null, "shingle", "mud" },   // unpainted (a road) is gravel; the water leg is mud under water
            };
            GroundZoneSources.Register(_zones);

            var grounds = new List<string>();
            yield return Walk("demo4", new[] { "gravel", "shingle", "mud", "shallow_water" }, Leg, grounds);
            foreach (string g in new[] { "gravel", "shingle", "mud", "shallow_water" })
                Assert.That(grounds.Contains(g), $"{g} heard");
        }
        // ---- 2. the rain, then indoors ----------------------------------------------------------------

        [UnityTest]
        public IEnumerator Demo2_RainComesOn_ThenThePlayerStepsIndoors()
        {
            yield return Begin();
            GameServices.Clock = null;
            GameServices.CurrentRegionId = null;
            var weather = new FootstepsRainHearthPlayTests.TestWeather { Visibility = 1f, SeaState01 = 0.3f };
            GameServices.Environment = weather;
            var (ears, tap) = Ears(camera: true);
            yield return FootstepsRainHearthPlayTests.Seconds(3f);

            var notes = new StringBuilder();
            const float RainAt = 3f, InAt = 16f, Length = 26f;
            bool inside = false;
            var log = new List<string>();
            float nextLog = 0f;
            yield return Capture(tap, Length, (t, f) =>
            {
                if (t >= RainAt) { weather.Visibility = 0.3f; weather.SeaState01 = 0.85f; }
                if (!inside && t >= InAt) { inside = true; PlayerStorey.Report(this, true, 0); }
                if (t >= nextLog)
                {
                    nextLog += t >= InAt - 0.5f && t < InAt + 3.5f ? 0.25f : 1f;
                    log.Add($"t={t:F2} frame={f} drawn={VisibleRain.Intensity01:F3} level={_director.RainBeds.Level:F3} " +
                            $"water={_director.RainBeds.WaterShare:F2} ground_vol={Volume(_director, "RainOnGround"):F4} " +
                            $"bed_vol={Volume(_director, "Bed"):F4} moderate_vol={Volume(_director, "ModerateSea"):F4} roof={_director.RainBeds.Roof01:F2} inside={inside}");
                }
            }, (s, ch) => WriteWav("demo2_rain_indoors.wav", s, ch));
            foreach (string l in log) notes.AppendLine(l);
            notes.AppendLine($"rain_at={RainAt} in_at={InAt}");

            // Settled rain outdoors, then the rain against the rising-wind tell at its knee and above, each beside
            // the tell alone (the beds alone are the dry lead-in of the capture above).
            PlayerStorey.Clear();
            yield return FootstepsRainHearthPlayTests.Seconds(2f);
            yield return Capture(tap, 6f, null, (s, ch) => WriteWav("demo2_rain_outdoors_settled.wav", s, ch));
            foreach (float wind in new[] { 9.2f, 12f })
            {
                weather.Wind = wind;
                yield return FootstepsRainHearthPlayTests.Seconds(2f);
                yield return Capture(tap, 6f, null, (s, ch) => WriteWav($"demo2_rain_under_tell_{wind:F0}ms.wav", s, ch));
                notes.AppendLine($"tell_{wind:F1}: tell_vol={Volume(_director, "WindTell"):F4} ground_vol={Volume(_director, "RainOnGround"):F4}");
                weather.Visibility = 1f; weather.SeaState01 = 0.3f;
                yield return FootstepsRainHearthPlayTests.Seconds(6f);
                yield return Capture(tap, 6f, null, (s, ch) => WriteWav($"demo2_tell_alone_{wind:F0}ms.wav", s, ch));
                notes.AppendLine($"tell_alone_{wind:F1}: tell_vol={Volume(_director, "WindTell"):F4} ground_vol={Volume(_director, "RainOnGround"):F4}");
                weather.Visibility = 0.3f; weather.SeaState01 = 0.85f;
                yield return FootstepsRainHearthPlayTests.Seconds(6f);
            }
            WriteNote("demo2_notes.txt", notes.ToString());
            Assert.That(log.Exists(l => l.Contains("level=0.000") && l.Contains("inside=False")), "dry at first");
            Assert.That(_director.RainBeds.Level, Is.GreaterThan(0.3f), "raining at the end");
        }

        // ---- 3. the tavern evening ----------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Demo3_ATavernEvening_TheBandAndTheHearth()
        {
            yield return Begin();
            GameServices.Clock = null;
            GameServices.Environment = null;
            GameServices.CurrentRegionId = null;
            var venue = new Venue { VenueId = Tavern, MusicWanted = true, ListenerInside = false, Position = Vector2.zero };
            _venue = venue;
            MusicVenues.Register(venue);
            var (ears, tap) = Ears(camera: false);
            HearthAudioTuning h = _director.Hearth.Tuning;
            Vector2 hearth = h.OffsetMetres;
            Vector2 wall = new Vector2(4f, -6f), door = new Vector2(2f, -3f), mid = new Vector2(1f, 0f), stone = hearth + new Vector2(1.2f, -0.3f);
            Put(ears, wall);
            yield return FootstepsRainHearthPlayTests.Seconds(6f);   // the band fades in

            var notes = new StringBuilder();
            var log = new List<string>();
            float nextLog = 0f;
            bool talked = false, untalked = false;
            yield return Capture(tap, 26f, (t, f) =>
            {
                Vector2 at = t < 4f ? wall : t < 8f ? Vector2.Lerp(door, mid, (t - 4f) / 4f) : t < 13f ? Vector2.Lerp(mid, stone, (t - 8f) / 5f) : stone;
                bool inside = t >= 4f;
                venue.ListenerInside = inside;
                PlayerStorey.Report(this, inside, 0);
                Put(ears, at);
                if (!talked && t >= 18f) { talked = true; EventBus.Publish(new DialogueOpened("test.speaker")); }
                if (!untalked && t >= 22f) { untalked = true; EventBus.Publish(new DialogueClosed("test.speaker")); }
                if (t >= nextLog)
                {
                    nextLog += 1f;
                    log.Add($"t={t:F1} frame={f} at=({at.x:F1},{at.y:F1}) inside={inside} hearth_vol={Volume(_director, "Hearth"):F4} " +
                            $"band_vol={Volume(_director, "VenueMusic music.tavern_waltz"):F4} talk={(talked && !untalked)}");
                }
            }, (s, ch) => WriteWav("demo3_tavern_evening.wav", s, ch));
            foreach (string l in log) notes.AppendLine(l);

            // Each alone at the stone: the hearth (music down), the band (ambience down).
            Faders(Master, Ambience, Sfx, 0f);
            yield return FootstepsRainHearthPlayTests.Seconds(1.5f);
            yield return Capture(tap, 6f, null, (s, ch) => WriteWav("demo3_hearth_alone_at_stone.wav", s, ch));
            Put(ears, mid);
            yield return FootstepsRainHearthPlayTests.Seconds(1.5f);
            yield return Capture(tap, 6f, null, (s, ch) => WriteWav("demo3_hearth_alone_mid_room.wav", s, ch));
            Faders(Master, 0f, Sfx, Music);
            Put(ears, stone);
            yield return FootstepsRainHearthPlayTests.Seconds(1.5f);
            yield return Capture(tap, 6f, null, (s, ch) => WriteWav("demo3_band_alone_at_stone.wav", s, ch));
            // The evening over: the fire dies away.
            Faders(Master, Ambience, Sfx, Music);
            venue.MusicWanted = false;
            yield return FootstepsRainHearthPlayTests.Seconds(h.FadeOutSeconds + 1f);
            notes.AppendLine($"after_evening: hearth_playing={_director.Hearth.Playing} hearth_vol={Volume(_director, "Hearth"):F4}");
            WriteNote("demo3_notes.txt", notes.ToString());
            Assert.That(log.Exists(l => l.Contains("inside=False") && l.Contains("hearth_vol=0.0000")), "outside: no fire heard");
            Assert.IsFalse(_director.Hearth.Playing, "the fire is out when the evening ends");
        }
    }
}
