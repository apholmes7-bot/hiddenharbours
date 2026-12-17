using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using HiddenHarbours.Audio;
using HiddenHarbours.Core;
using HiddenHarbours.Tests.Support;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.Audio
{
    /// <summary>
    /// <b>Opt-in demo captures</b> (set <c>HH_SOUND_CAPTURE_DIR</c>; ignored otherwise) of the outdoor sounds in the
    /// real St Peters scene, from the game's own output at the shipped faders (Master 1, Ambience 0.8, SFX 1,
    /// Music 0.6): each place twice, the full mix and the new sounds alone. Plus the sea beds by nearness: a walk
    /// from the waterline through the village into the tavern, and the store visit, the home kitchen and the
    /// notebook outside the home, each with the sea's level noted. The sea is held calm and the hour at 08:00 by a wrapper around the scene's own weather.
    /// </summary>
    public class OutdoorSoundsCapturePlayTests
    {
        private const string CaptureDirVariable = "HH_SOUND_CAPTURE_DIR";
        private const float Master = 1f, Ambience = 0.8f, Sfx = 1f, Music = 0.6f;
        private static readonly Vector2 WestGapBeach = new Vector2(31f, -70f);
        private static readonly Vector2 WharfHaunt = new Vector2(206f, 6.25f);
        private static readonly Vector2 CoveBrook = new Vector2(55f, 61.5f);
        private static readonly Vector2[] InlandCandidates =
        {
            new Vector2(92f, 63f), new Vector2(120f, 60f), new Vector2(100f, 40f), new Vector2(70f, 45f),
            new Vector2(130f, 30f), new Vector2(80f, 20f),
        };

        private readonly List<Object> _made = new List<Object>();
        private readonly List<AudioListener> _silenced = new List<AudioListener>();
        private AudioDirector _director;
        private IEnvironmentService _envWas;
        private Transform _ears;
        private Tap _tap;
        private Mixer _mixer;
        private readonly StringBuilder _notes = new StringBuilder();

        private sealed class Tap : MonoBehaviour
        {
            private readonly object _gate = new object();
            private float[] _buffer = new float[0];
            private int _written;
            private bool _armed;
            public int Channels { get; private set; }
            public void Arm(int samples) { lock (_gate) { _buffer = new float[samples]; _written = 0; _armed = true; } }
            public bool Armed { get { lock (_gate) return _armed; } }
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

        /// <summary>Test-only, after the director's mix each frame: the new sounds alone (every other source of the
        /// director silenced), and the calm bed scaled by a factor (the -3 / -5 dB demos).</summary>
        private sealed class Mixer : MonoBehaviour
        {
            public Transform Director;
            public bool NewAlone;
            public float BedFactor = 1f;
            private readonly List<AudioSource> _sources = new List<AudioSource>();
            private void LateUpdate()
            {
                if (Director == null) return;
                Director.GetComponentsInChildren(true, _sources);
                foreach (AudioSource s in _sources)
                {
                    string n = s.gameObject.name;
                    bool isNew = n.StartsWith("PlaceLoop ", StringComparison.Ordinal) || n == "Songbirds";
                    if (NewAlone && !isNew) s.volume = 0f;
                    else if (n == "Bed" && BedFactor != 1f) s.volume *= BedFactor;
                }
            }
        }

        /// <summary>The scene's own weather, with the sea and the wind held: the tide and the seed stay its own.</summary>
        private sealed class HeldSea : IEnvironmentService
        {
            private readonly IEnvironmentService _real;
            public float SeaState01, WindMs;
            public HeldSea(IEnvironmentService real, float sea, float wind) { _real = real; SeaState01 = sea; WindMs = wind; }
            public int WorldSeed => _real.WorldSeed;
            public TideProfile ActiveTideProfile { get => _real.ActiveTideProfile; set => _real.ActiveTideProfile = value; }
            public EnvironmentSample Sample()
                => new EnvironmentSample(new Vector2(WindMs, 0f), Vector2.zero, 0f, SeaState.Calm, 1f, SeaState01);
            public float TideHeightAt(double totalSeconds) => _real.TideHeightAt(totalSeconds);
            public float WaterLevelAt(double totalSeconds) => _real.WaterLevelAt(totalSeconds);
        }

        [UnitySetUp]
        public IEnumerator Stage()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(CaptureDirVariable)))
                Assert.Ignore("demo captures are opt-in: set " + CaptureDirVariable);
            yield return SceneSettle.Load("StPeters", LoadSceneMode.Single);
            for (int i = 0; i < 30; i++) yield return null;
            // The region's clock: republished if the boot's was torn down with the old scene.
            if (GameServices.Clock == null)
                foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                    if (mb is IGameClock c) { GameServices.Clock = c; break; }
            Assert.IsNotNull(GameServices.Clock, "St Peters has a clock");
            Assert.IsNotNull(GameServices.Environment, "and weather");
            Assert.IsNotNull(GameServices.TidalTerrain, "and terrain");
            float day = GameServices.Config != null ? GameServices.Config.SecondsPerDay : 1800f;
            GameServices.Clock.SeekTo((1.0 + 8.0 / 24.0) * day);
            _envWas = GameServices.Environment;
            GameServices.Environment = new HeldSea(_envWas, 0.05f, 2f);
            _director = FootstepsRainHearthPlayTests.Director(_made);
            _director.MasterVolume = Master; _director.AmbienceVolume = Ambience; _director.SfxVolume = Sfx; _director.MusicVolume = Music;
            foreach (var l in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                if (l.enabled) { l.enabled = false; _silenced.Add(l); }
            var go = new GameObject("[outdoor capture ears]");
            _made.Add(go);
            go.AddComponent<AudioListener>();
            _tap = go.AddComponent<Tap>();
            _mixer = go.AddComponent<Mixer>();
            _mixer.Director = _director.transform;
            _ears = go.transform;
            _notes.Clear();
            _notes.AppendLine($"rate={AudioSettings.outputSampleRate} hour={GameServices.Clock.HourOfDay:F2} seed={_envWas.WorldSeed}");
            double dsp0 = AudioSettings.dspTime;
            yield return FootstepsRainHearthPlayTests.Seconds(0.5f);
            if (AudioSettings.dspTime - dsp0 <= 0.0) Assert.Inconclusive("the DSP clock did not move: no audio output");
        }

        [TearDown]
        public void Clean()
        {
            if (_envWas != null) GameServices.Environment = _envWas;
            _envWas = null;
            PlayerStorey.Clear();
            foreach (var o in _made) if (o != null) Object.Destroy(o);
            _made.Clear();
            foreach (var l in _silenced) if (l != null) l.enabled = true;
            _silenced.Clear();
        }

        // ---- helpers ----------------------------------------------------------------------------------

        private void Put(Vector2 at) => _ears.position = new Vector3(at.x, at.y, 0f);

        private string Now()
        {
            ShoreReading r = _director.Places.Reading;
            var b = new StringBuilder();
            b.Append($"at=({_ears.position.x:F1},{_ears.position.y:F1}) hour={GameServices.Clock.HourOfDay:F2} ");
            b.Append($"sand={r.Sand:F1} rock={r.Rock:F1} dock={r.Dock:F1} creek={r.Creek:F1} water={r.Water:F1} ");
            for (int i = 0; i < PlaceLoopMixer.Slots; i++)
            {
                AudioSource s = _director.transform.Find(PlaceLoopPlayer.VoiceName(i)).GetComponent<AudioSource>();
                b.Append($"v{i}={(s.isPlaying && s.clip != null ? s.clip.name : "-")}@{s.volume:F4} ");
            }
            AudioSource birds = _director.transform.Find("Songbirds").GetComponent<AudioSource>();
            AudioSource bed = _director.transform.Find("Bed").GetComponent<AudioSource>();
            b.Append($"birds={_director.Songbirds.Conditions:F2}/{_director.Songbirds.Gate:F2}@{birds.volume:F4} bed@{bed.volume:F4}");
            return b.ToString();
        }

        /// <summary>Capture <paramref name="seconds"/> into <paramref name="name"/>, calling <paramref name="each"/>
        /// every frame with the seconds into the capture; a line of state every second into the notes.</summary>
        private IEnumerator Capture(string name, float seconds, Action<float> each)
        {
            int rate = AudioSettings.outputSampleRate;
            int ch = Math.Max(1, _tap.Channels);
            _tap.Arm((int)(seconds * rate) * ch);
            float t = 0f, nextNote = 0f;
            _notes.AppendLine($"== {name} alone={_mixer.NewAlone} bed_factor={_mixer.BedFactor:F4}");
            while (_tap.Armed)
            {
                each?.Invoke(t);
                if (t >= nextNote) { _notes.AppendLine($"t={t:F1} {Now()}"); nextNote += 1f; }
                yield return null;
                t += Time.unscaledDeltaTime;
            }
            WriteWav(name, _tap.Take(), ch, rate);
            WriteNotes();
        }

        private static void WriteWav(string name, float[] samples, int channels, int rate)
        {
            string dir = Environment.GetEnvironmentVariable(CaptureDirVariable);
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

        private void WriteNotes()
        {
            string dir = Environment.GetEnvironmentVariable(CaptureDirVariable);
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "outdoor_" + TestContext.CurrentContext.Test.Name + ".txt"), _notes.ToString());
        }

        /// <summary>Is the sea over the ground here now (the tide, as the director reads it)?</summary>
        private static bool Wet(Vector2 p)
            => GameServices.TidalTerrain.ElevationAt(p) < GameServices.Environment.WaterLevelAt(GameServices.Clock.TotalSeconds);

        /// <summary>The nearest open water from <paramref name="from"/> on 32 rays (metres, +inf: none within reach).</summary>
        private static float WaterDistance(Vector2 from, float reach, out Vector2 direction)
        {
            direction = Vector2.right;
            float best = float.PositiveInfinity;
            for (int k = 0; k < 32; k++)
            {
                float a = k * Mathf.PI * 2f / 32f;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                for (float r = 0f; r <= reach && r < best; r += 1f)
                    if (Wet(from + d * r)) { best = r; direction = d; break; }
            }
            return best;
        }

        private IEnumerator Settle(Vector2 at, float seconds)
        {
            Put(at);
            yield return FootstepsRainHearthPlayTests.Seconds(seconds);
        }

        // ---- the demos --------------------------------------------------------------------------------

        /// <summary>St Peters' west gap beach in a calm: walking from 70 m inland down to the water's edge.</summary>
        [UnityTest]
        public IEnumerator Demo_BeachCalm_WalkingFromTheVillageToTheWater()
        {
            float d = WaterDistance(WestGapBeach, 80f, out Vector2 dir);
            Assert.That(d, Is.LessThan(80f), "the west gap beach has water within 80 m");
            Vector2 edge = WestGapBeach + dir * Mathf.Max(0f, d - 2f);
            Vector2 start = edge - dir * 70f;
            _notes.AppendLine($"beach water {d:F1} m along ({dir.x:F2},{dir.y:F2}); walk ({start.x:F1},{start.y:F1}) -> ({edge.x:F1},{edge.y:F1})");
            float speed = FootstepsRainHearthPlayTests.WalkMetresPerSecond;
            float walk = 70f / speed;
            foreach (bool alone in new[] { false, true })
            {
                _mixer.NewAlone = alone;
                yield return Settle(start, 5f);
                yield return Capture(alone ? "outdoor_beach_walk_new_alone.wav" : "outdoor_beach_walk_full.wav", walk + 6f,
                                     t => Put(Vector2.Lerp(start, edge, Mathf.Clamp01(t / walk))));
            }
        }

        /// <summary>Standing on the wharf: the lapping under the deck.</summary>
        [UnityTest]
        public IEnumerator Demo_Wharf()
        {
            foreach (bool alone in new[] { false, true })
            {
                _mixer.NewAlone = alone;
                yield return Settle(WharfHaunt, 5f);
                yield return Capture(alone ? "outdoor_wharf_new_alone.wav" : "outdoor_wharf_full.wav", 14f, null);
            }
        }

        /// <summary>A fair morning inland: the songbirds, at the candidate point farthest from the water and the hens.</summary>
        [UnityTest]
        public IEnumerator Demo_FairMorningInland_Birds()
        {
            Vector2 best = InlandCandidates[0];
            float bestScore = -1f;
            foreach (Vector2 c in InlandCandidates)
            {
                float w = WaterDistance(c, 60f, out _);
                float h = HenYards.TryNearestWithHensOut(c, out float hd, out _) ? hd : 999f;
                float score = Mathf.Min(w, h);
                _notes.AppendLine($"candidate ({c.x},{c.y}) water {w:F0} hens {h:F0}");
                if (score > bestScore) { bestScore = score; best = c; }
            }
            // The region's clock may stand still in a test scene: carry it forward with real time, so the
            // songbirds' seeded phrases come and go as they do in play.
            double clock0 = GameServices.Clock.TotalSeconds;
            foreach (bool alone in new[] { false, true })
            {
                _mixer.NewAlone = alone;
                yield return Settle(best, 5f);
                double from = GameServices.Clock.TotalSeconds;
                yield return Capture(alone ? "outdoor_inland_birds_new_alone.wav" : "outdoor_inland_birds_full.wav", 40f,
                                     t => GameServices.Clock.SeekTo(from + t));
            }
            _notes.AppendLine($"clock carried from {clock0:F0} s");
            WriteNotes();
        }

        /// <summary>By the cove brook, where it runs down to the shore.</summary>
        [UnityTest]
        public IEnumerator Demo_Creek()
        {
            foreach (bool alone in new[] { false, true })
            {
                _mixer.NewAlone = alone;
                yield return Settle(CoveBrook, 5f);
                yield return Capture(alone ? "outdoor_creek_new_alone.wav" : "outdoor_creek_full.wav", 14f, null);
            }
        }

        /// <summary>Three metres from the nearest hen run with hens out at 08:00.</summary>
        [UnityTest]
        public IEnumerator Demo_Hens()
        {
            Assert.That(HenYards.Count, Is.GreaterThan(0), "St Peters places a hen run");
            Assert.IsTrue(HenYards.TryNearestWithHensOut(new Vector2(92f, 63f), out float d, out float share), "hens out at 08:00");
            _notes.AppendLine($"hens nearest Ginny's plot at {d:F1} m, {share:P0} out");
            Vector2 at = Vector2.zero;
            // The run's own position: walk the nearest back from the plot.
            float bestD = float.PositiveInfinity;
            for (int k = 0; k < 64; k++)
            {
                float a = k * Mathf.PI * 2f / 64f;
                Vector2 p = new Vector2(92f, 63f) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                if (HenYards.TryNearestWithHensOut(p, out float pd, out _) && pd < bestD) { bestD = pd; at = p; }
            }
            Vector2 near = at + (new Vector2(92f, 63f) - at).normalized * 3f;
            foreach (bool alone in new[] { false, true })
            {
                _mixer.NewAlone = alone;
                yield return Settle(near, 5f);
                yield return Capture(alone ? "outdoor_hens_new_alone.wav" : "outdoor_hens_full.wav", 14f, null);
            }
        }

        // ---- the sea by nearness: the village, and indoors ---------------------------------------------

        private static readonly Vector2 StoreOutside = new Vector2(2.5f, 28f), StoreInside = new Vector2(2.5f, 35f);
        private static readonly Vector2 HomeKitchen = new Vector2(84f, 27.5f);    // Ginny's cottage, ground floor
        private static readonly Vector2 HomeYard = new Vector2(84f, 22f);         // outside her door: the notebook and the letter

        private sealed class Roof { }
        private readonly Roof _roof = new Roof();

        private string SeaLine(string place)
        {
            float bed = _director.transform.Find("Bed").GetComponent<AudioSource>().volume;
            float d = WaterDistance(_ears.position, 80f, out _);
            return $"SEA {place}: water {(float.IsPositiveInfinity(d) ? ">80" : d.ToString("F0"))} m, nearness {_director.SeaNearness:F3}, " +
                   $"roof {_director.SeaRoof:F2}, bed volume {bed:F4} (before: {(PlayerStorey.Indoors ? 0.8f * 0.35f : 0.8f):F3})";
        }

        /// <summary>From the waterline nearest the tavern, up through the village to the tavern and in: full mix.</summary>
        [UnityTest]
        public IEnumerator Demo_SeaWalk_WaterlineThroughTheVillageToTheTavernAndIn()
        {
            IMusicVenue tavern = MusicVenues.Find("tavern.st_peters");
            Assert.IsNotNull(tavern, "St Peters registers its tavern");
            Vector2 inside = tavern.Position;
            float d = WaterDistance(inside, 120f, out Vector2 dir);
            Assert.That(d, Is.LessThan(120f), "open water within 120 m of the tavern");
            Vector2 water = inside + dir * Mathf.Max(0f, d - 1f);
            float walk = (water - inside).magnitude / FootstepsRainHearthPlayTests.WalkMetresPerSecond;
            _notes.AppendLine($"tavern at ({inside.x:F1},{inside.y:F1}); open water {d:F1} m along ({dir.x:F2},{dir.y:F2}); walk {walk:F1} s");
            _mixer.NewAlone = false;
            yield return Settle(water, 6f);
            _notes.AppendLine(SeaLine("waterline"));
            bool inDoors = false;
            yield return Capture("outdoor_sea_walk_to_tavern_full.wav", walk + 12f, t =>
            {
                float k = Mathf.Clamp01(t / walk);
                Put(Vector2.Lerp(water, inside, k));
                if (!inDoors && (inside - (Vector2)_ears.position).magnitude < 3f)
                {
                    inDoors = true;
                    PlayerStorey.Report(_roof, true, 0);
                }
            });
            _notes.AppendLine(SeaLine("in the tavern"));
            PlayerStorey.Report(_roof, false, 0);
            WriteNotes();
        }

        /// <summary>The store visit (outside then in), the home kitchen and the notebook by Ginny's door, at the new
        /// levels: full mix, the sea's level noted at each.</summary>
        [UnityTest]
        public IEnumerator Demo_SeaAtTheStoreTheKitchenAndTheNotebook()
        {
            _mixer.NewAlone = false;
            yield return Settle(StoreOutside, 6f);
            _notes.AppendLine(SeaLine("store, outside"));
            yield return Capture("outdoor_sea_store_visit.wav", 14f, t =>
            {
                if (t >= 4f && !PlayerStorey.Indoors) { Put(StoreInside); PlayerStorey.Report(_roof, true, 0); }
            });
            _notes.AppendLine(SeaLine("store, inside"));
            Put(HomeKitchen);
            yield return FootstepsRainHearthPlayTests.Seconds(6f);
            _notes.AppendLine(SeaLine("home kitchen"));
            yield return Capture("outdoor_sea_home_kitchen.wav", 12f, null);
            PlayerStorey.Report(_roof, false, 0);
            yield return Settle(HomeYard, 6f);
            _notes.AppendLine(SeaLine("notebook by the home door"));
            yield return Capture("outdoor_sea_notebook_outside.wav", 12f, null);
            WriteNotes();
        }
    }
}
