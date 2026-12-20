using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.Audio;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.Tests.Support;
using HiddenHarbours.World;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.Audio
{
    /// <summary>
    /// <b>Opt-in demo captures with stems</b> (set <c>HH_SOUND_CAPTURE_DIR</c>; ignored otherwise) in the real St Peters
    /// scene, at the shipped faders (Master 1, Ambience 0.8, SFX 1, Music 0.6), with the scene's own player walking
    /// (his own feet plant the steps, on the ground under them), the real doors swinging and the real interiors
    /// reporting the roof. Each scene is captured once: the full mix from the listener, and in the same pass every
    /// voice's own output summed into aligned stems (music, sea beds, place loops, birds and hens, rain and hearth,
    /// footsteps, one-shot cues, talk ticks, anything else), written as float WAVs to
    /// <c>HH_SOUND_STEMS_DIR</c>/&lt;scene&gt;/ (default <c>&lt;capture dir&gt;/stems</c>), with the new sounds alone
    /// (place loops, songbirds, hens) beside them. How closely the stems sum to the mix is measured and noted.
    /// The sea and the wind are held by a wrapper around the scene's own weather; the clock is carried with real time.
    /// </summary>
    public class OutdoorSoundsCapturePlayTests
    {
        private const string CaptureDirVariable = "HH_SOUND_CAPTURE_DIR";
        private const string StemsDirVariable = "HH_SOUND_STEMS_DIR";
        private const float Master = 1f, Ambience = 0.8f, Sfx = 1f, Music = 0.6f;
        private static readonly Vector2 WestGapBeach = new Vector2(31f, -70f);
        private static readonly Vector2 WharfHaunt = new Vector2(206f, 6.25f);
        private static readonly Vector2 StoreInsidePoint = new Vector2(2.5f, 35f);
        private static readonly Vector2 HomeKitchenPoint = new Vector2(84f, 27.5f);
        private static readonly Vector2[] InlandCandidates =
        {
            new Vector2(92f, 63f), new Vector2(120f, 60f), new Vector2(100f, 40f), new Vector2(70f, 45f),
            new Vector2(130f, 30f), new Vector2(80f, 20f),
        };

        // ---- the stems ------------------------------------------------------------------------------------

        private enum Group { Music, Sea, Places, Songbirds, Hens, Gulls, RainHearth, Footsteps, Cues, Talk, Other }
        private const int GroupCount = 11;

        /// <summary>Where the audio thread adds what it hears, by DSP sample: the listener's mix and each group.</summary>
        private sealed class Bank
        {
            private readonly object _gate = new object();
            private long _start = long.MaxValue, _frames;
            private int _channels;
            public float[] Mix = new float[0];
            public readonly float[][] Groups = new float[GroupCount][];
            public int Rate;
            public int Channels => _channels;
            public long Start => _start;

            public void Arm(long startFrame, long frames, int channels, int rate)
            {
                lock (_gate)
                {
                    _start = startFrame; _frames = frames; _channels = channels; Rate = rate;
                    Mix = new float[frames * channels];
                    for (int g = 0; g < GroupCount; g++) Groups[g] = new float[frames * channels];
                }
            }

            public void Disarm() { lock (_gate) { _start = long.MaxValue; } }

            private static long BlockFrame(int rate) => (long)Math.Round(AudioSettings.dspTime * rate);

            public void AddMix(float[] data, int channels)
            {
                lock (_gate)
                {
                    if (_start == long.MaxValue || channels != _channels) return;
                    long at = BlockFrame(Rate) - _start;
                    int frames = data.Length / channels;
                    for (int f = 0; f < frames; f++)
                    {
                        long i = at + f;
                        if (i < 0 || i >= _frames) continue;
                        for (int c = 0; c < channels; c++) Mix[i * channels + c] += data[f * channels + c];
                    }
                }
            }

            /// <summary>A voice's own output. What reaches a source's filter already carries its volume and pan (a
            /// first run that applied them again came out at one over each voice's volume), so it is added as it
            /// comes; a muted or disabled voice adds nothing.</summary>
            public void AddVoice(int group, float[] data, int channels, bool on)
            {
                lock (_gate)
                {
                    if (_start == long.MaxValue || channels != _channels || !on) return;
                    float[] into = Groups[group];
                    long at = BlockFrame(Rate) - _start;
                    int frames = data.Length / channels;
                    for (int f = 0; f < frames; f++)
                    {
                        long i = at + f;
                        if (i < 0 || i >= _frames) continue;
                        for (int c = 0; c < channels; c++) into[i * channels + c] += data[f * channels + c];
                    }
                }
            }

            public bool Done => AudioSettings.dspTime * Rate >= _start + _frames + 4096;
        }

        private static Bank _bank;

        private sealed class MixTap : MonoBehaviour
        {
            private void OnAudioFilterRead(float[] data, int channels) => _bank?.AddMix(data, channels);
        }

        private sealed class VoiceTap : MonoBehaviour
        {
            public volatile int Group;
            public volatile bool On;
            private void OnAudioFilterRead(float[] data, int channels) => _bank?.AddVoice(Group, data, channels, On);
        }

        private static Group Classify(AudioSource s)
        {
            string n = s.gameObject.name;
            bool Starts(string p) => n.StartsWith(p, StringComparison.Ordinal);
            if (n == "Music" || n == "Stinger" || Starts("VenueMusic") || Starts("RegionTheme") || Starts("Score")) return Group.Music;
            if (n == "Bed" || n == "ModerateSea" || n == "RoughSea" || n == "WindTell" || n == "Foghorn" || n == "Outboard" ||
                Starts(OarStrokePlayer.VoicePrefix)) return Group.Sea;
            if (Starts("PlaceLoop ")) return s.clip != null && s.clip.name == "hens" ? Group.Hens : Group.Places;
            if (n == "Songbirds") return Group.Songbirds;
            if (n == "MeadowWind") return Group.Places;   // the wind in the grass: an outdoor bed, heard with the places
            if (Starts(GullCallPlayer.VoicePrefix)) return Group.Gulls;
            if (n == "RainOnGround" || n == "RainOnWater" || n == "Hearth") return Group.RainHearth;
            if (Starts("Footstep")) return Group.Footsteps;
            if (Starts("OneShot") || n == "Cue" || n == "FishingCue") return Group.Cues;
            if (Starts(TalkTickPlayer.VoicePrefix)) return Group.Talk;
            return Group.Other;
        }

        /// <summary>Every frame, after the mix is set: the ears follow the player, every voice in the scene has a
        /// tap, and each tap carries its voice's group and whether it sounds.</summary>
        private sealed class Rig : MonoBehaviour
        {
            public Transform Follow;
            private readonly List<AudioSource> _sources = new List<AudioSource>();
            private void LateUpdate()
            {
                if (Follow != null) transform.position = Follow.position;
                _sources.Clear();
                _sources.AddRange(Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None));
                foreach (AudioSource s in _sources)
                {
                    if (!s.TryGetComponent(out VoiceTap tap)) tap = s.gameObject.AddComponent<VoiceTap>();
                    tap.Group = (int)Classify(s);
                    tap.On = !s.mute && s.enabled;
                }
            }
        }

        /// <summary>The scene's own weather with the sea, the wind and the rain held: the tide and the seed stay its own.</summary>
        private sealed class HeldSea : IEnvironmentService
        {
            private readonly IEnvironmentService _real;
            public float SeaState01, WindMs, Visibility = 1f;
            public HeldSea(IEnvironmentService real, float sea, float wind) { _real = real; SeaState01 = sea; WindMs = wind; }
            public int WorldSeed => _real.WorldSeed;
            public TideProfile ActiveTideProfile { get => _real.ActiveTideProfile; set => _real.ActiveTideProfile = value; }
            public EnvironmentSample Sample()
                => new EnvironmentSample(new Vector2(WindMs, 0f), Vector2.zero, 0f, SeaState.Calm, Visibility, SeaState01);
            public float TideHeightAt(double totalSeconds) => _real.TideHeightAt(totalSeconds);
            public float WaterLevelAt(double totalSeconds) => _real.WaterLevelAt(totalSeconds);
        }

        // ---- the walking player --------------------------------------------------------------------------

        /// <summary>Holds the stick toward each point in turn; when the body has not moved for 1.5 s (a fence, a
        /// corner) it is set a metre on toward the point, and that is noted.</summary>
        private sealed class Walker
        {
            private readonly PlayerWalkController _walk;
            private readonly Rigidbody2D _body;
            private readonly HeldWalkIntents _input;
            private readonly List<Vector2> _points = new List<Vector2>();
            private int _next;
            private Vector2 _lastPos;
            private float _still;
            public int Nudges;
            public bool Done => _next >= _points.Count;
            public Vector2 Position => _body != null ? _body.position : (Vector2)_walk.transform.position;

            public Walker(PlayerWalkController walk, HeldWalkIntents input)
            {
                _walk = walk; _input = input; _body = walk.GetComponent<Rigidbody2D>();
            }

            public void Place(Vector2 at)
            {
                _input.Release();
                _walk.transform.position = new Vector3(at.x, at.y, _walk.transform.position.z);
                if (_body != null) { _body.position = at; _body.linearVelocity = Vector2.zero; }
                Physics2D.SyncTransforms();
                _points.Clear(); _next = 0; _lastPos = at; _still = 0f;
            }

            public void Go(params Vector2[] points)
            {
                _points.Clear(); _points.AddRange(points); _next = 0; _lastPos = Position; _still = 0f;
            }

            public void Tick(float dt)
            {
                if (Done) { _input.Release(); return; }
                Vector2 here = Position, to = _points[_next] - here;
                if (to.magnitude < 0.45f) { _next++; if (Done) _input.Release(); return; }
                _input.Walk(to.normalized);
                if ((here - _lastPos).magnitude > 0.3f) { _lastPos = here; _still = 0f; return; }
                _still += dt;
                if (_still < 1.5f) return;
                Vector2 on = here + to.normalized * Mathf.Min(1f, to.magnitude);
                _walk.transform.position = new Vector3(on.x, on.y, _walk.transform.position.z);
                if (_body != null) _body.position = on;
                Physics2D.SyncTransforms();
                _lastPos = on; _still = 0f; Nudges++;
            }
        }

        private readonly List<Object> _made = new List<Object>();
        private readonly List<AudioListener> _silenced = new List<AudioListener>();
        private AudioDirector _director;
        private IEnvironmentService _envWas;
        private HeldSea _sea;
        private PlayerWalkController _walk;
        private HeldWalkIntents _input;
        private Walker _walker;
        private readonly StringBuilder _notes = new StringBuilder();
        private readonly Dictionary<string, int> _steps = new Dictionary<string, int>();
        private int _villagerSteps;
        private readonly List<string> _events = new List<string>();
        private float _t;
        private Action<FootPlanted> _onStep;
        private Action<DoorLeafSwung> _onDoor;
        private string _stage = "";
        private readonly List<GameObject> _residentBefore = new List<GameObject>();
        private ISaveService _save;
        private bool _arrivedWas;
        private FootstepTuning _footTuning;

        [UnitySetUp]
        public IEnumerator Stage()
        {
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(CaptureDirVariable)))
                Assert.Ignore("demo captures are opt-in: set " + CaptureDirVariable);
            // The run's scratch save (never the shared one) with the arrival already made, and the world
            // entered: the walk is gated while the shell holds the title. The flag goes back as it was after,
            // and what St Peters leaves standing is taken down (one persistent player per load would pile up).
            string run = Environment.GetEnvironmentVariable(SaveStore.TestRunSaveVariable);
            Assert.That(run, Is.Not.Null.And.Not.Empty, "the run's save is redirected");
            Assert.AreEqual(run, SaveStore.ActivePath, "never the shared save");
            _residentBefore.Clear();
            _residentBefore.AddRange(PersistentRoots());
            _save = GameServices.Save;
            Assert.IsNotNull(_save, "the save bootstrap ran");
            _arrivedWas = _save.GetFlag(ArrivalOpening.ArrivedFlagKey);
            _save.SetFlag(ArrivalOpening.ArrivedFlagKey, true);
            LogAssert.ignoreFailingMessages = true;
            yield return SceneSettle.Load("StPeters", LoadSceneMode.Single);
            for (int i = 0; i < 4; i++) yield return null;
            LogAssert.ignoreFailingMessages = false;
            ShellFlow.ContinueGame();
            for (int i = 0; i < 30; i++) yield return null;
            Assert.IsFalse(ShellFlow.WorldInputBlocked, "the world is entered");
            if (GameServices.Clock == null)
                foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                    if (mb is IGameClock c) { GameServices.Clock = c; break; }
            Assert.IsNotNull(GameServices.Clock, "St Peters has a clock");
            Assert.IsNotNull(GameServices.Environment, "and weather");
            Assert.IsNotNull(GameServices.TidalTerrain, "and terrain");
            // The player the doors and rooms watch is the one published on the relay; earlier loads can leave other
            // walk controllers about, so the first one found is not always him.
            Transform published = GameServices.PlayerTransform;
            _walk = published != null ? published.GetComponentInChildren<PlayerWalkController>(true) : null;
            if (_walk == null && published != null) _walk = published.GetComponentInParent<PlayerWalkController>();
            int walkers = Object.FindObjectsByType<PlayerWalkController>(FindObjectsSortMode.None).Length;
            var switcher = Object.FindFirstObjectByType<ControlSwitcher>();
            _stage = $"player: published {(published != null ? published.name : "none")}, walk controllers {walkers}, " +
                     $"mode {(switcher != null ? switcher.Mode.ToString() : "-")}; listeners:";
            foreach (var l in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                _stage += $" {l.gameObject.name}[{l.gameObject.scene.name}{(l.enabled ? "" : ",off")}]";
            Debug.Log("[Stems] stage " + _stage);
            Assert.IsNotNull(_walk, "St Peters publishes its player, and he walks");
            _input = new HeldWalkIntents();
            _walk.ConfigureWalkInput(_input);
            _walker = new Walker(_walk, _input);
            _envWas = GameServices.Environment;
            _sea = new HeldSea(_envWas, 0.05f, 2f);
            GameServices.Environment = _sea;
            _director = FootstepsRainHearthPlayTests.Director(_made);
            _director.MasterVolume = Master; _director.AmbienceVolume = Ambience; _director.SfxVolume = Sfx; _director.MusicVolume = Music;
            foreach (var l in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                if (l.enabled) { l.enabled = false; _silenced.Add(l); }
            var go = new GameObject("[capture ears]");
            _made.Add(go);
            go.AddComponent<AudioListener>();
            go.AddComponent<MixTap>();
            go.AddComponent<Rig>().Follow = _walk.transform;
            _bank = new Bank();
            _footTuning = Resources.Load<AudioClipSetDef>("AudioClipSet").Footsteps;
            _notes.Clear(); _steps.Clear(); _events.Clear(); _villagerSteps = 0;
            _notes.AppendLine(_stage);
            _onStep = e =>
            {
                if (e.Source != FootfallSource.Player) { _villagerSteps++; return; }
                // The ground as the footstep player reads it (its LastSurface also follows villagers' steps).
                FootGround g = FootstepPlayer.GroundUnder(in e);
                string s = FootstepVoicing.SurfaceFor(in g, _footTuning);
                if (g.Aboard) s += "(aboard)"; else if (g.Indoors) s += "(floor)"; else if (g.OnWalkway) s += "(walkway)";
                _steps[s] = _steps.TryGetValue(s, out int n) ? n + 1 : 1;
            };
            _onDoor = e => _events.Add($"t={_t:F2} door {e.BuildingId} {(e.Opened ? "opens" : "shuts")}");
            EventBus.Subscribe(_onStep);
            EventBus.Subscribe(_onDoor);
            double dsp0 = AudioSettings.dspTime;
            yield return FootstepsRainHearthPlayTests.Seconds(0.5f);
            if (AudioSettings.dspTime - dsp0 <= 0.0) Assert.Inconclusive("the DSP clock did not move: no audio output");
        }

        [TearDown]
        public void Clean()
        {
            if (_onStep != null) EventBus.Unsubscribe(_onStep);
            if (_onDoor != null) EventBus.Unsubscribe(_onDoor);
            _onStep = null; _onDoor = null;
            _input?.Release();
            _bank = null;
            if (_envWas != null) GameServices.Environment = _envWas;
            _envWas = null;
            PlayerStorey.Clear();
            foreach (var o in _made) if (o != null) Object.Destroy(o);
            _made.Clear();
            foreach (var l in _silenced) if (l != null) l.enabled = true;
            _silenced.Clear();
            foreach (GameObject root in PersistentRoots())
                if (root != null && !_residentBefore.Contains(root)) Object.DestroyImmediate(root);
            _residentBefore.Clear();
            if (_save != null)
            {
                _save.SetFlag(ArrivalOpening.ArrivedFlagKey, _arrivedWas);
                GameServices.Reset();
                GameServices.Save = _save;
            }
            _save = null;
        }

        private static List<GameObject> PersistentRoots()
        {
            var probe = new GameObject("outdoor sounds persistent probe");
            Object.DontDestroyOnLoad(probe);
            Scene scene = probe.scene;
            Object.DestroyImmediate(probe);
            return new List<GameObject>(scene.GetRootGameObjects());
        }

        // ---- helpers ----------------------------------------------------------------------------------

        private static float Day => GameServices.Config != null ? GameServices.Config.SecondsPerDay : 1800f;

        private static void Hour(double hour) => GameServices.Clock.SeekTo((1.0 + hour / 24.0) * Day);

        private static bool Wet(Vector2 p)
            => GameServices.TidalTerrain.ElevationAt(p) < GameServices.Environment.WaterLevelAt(GameServices.Clock.TotalSeconds);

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

        /// <summary>The building whose ground floor holds <paramref name="inside"/>: its door, a point 3 m out from
        /// it and one 2.5 m in.</summary>
        private (BuildingInterior building, DoorLeaf door, Vector2 outside, Vector2 doorway, Vector2 inside) Building(Vector2 inside)
        {
            foreach (var b in Object.FindObjectsByType<BuildingInterior>(FindObjectsSortMode.None))
            {
                InteriorFootprint f = b.Footprint;
                if (!f.Contains(inside, 0f)) continue;
                Vector2 door = b.DoorWorld;
                Vector2 outward = (door - f.Centre).sqrMagnitude > 1e-4f ? (door - f.Centre).normalized : Vector2.down;
                b.TryGetComponent(out DoorLeaf leaf);
                return (b, leaf, door + outward * 3f, door, door - outward * 2.5f);
            }
            Assert.Fail($"no building holds ({inside.x},{inside.y})");
            return default;
        }

        /// <summary>True when an <paramref name="side"/> metre square walked from <paramref name="corner"/> stays out of
        /// every building (checked each metre along its edges, a metre clear of the walls).</summary>
        private static bool OpenSquare(Vector2 corner, float side)
        {
            var buildings = Object.FindObjectsByType<BuildingInterior>(FindObjectsSortMode.None);
            for (float s = 0f; s <= side; s += 1f)
                foreach (Vector2 p in new[] { corner + new Vector2(s, 0f), corner + new Vector2(side, s), corner + new Vector2(s, side), corner + new Vector2(0f, s) })
                    foreach (var b in buildings)
                        if (b.Footprint.Contains(p, -1f)) return false;
            return true;
        }

        /// <summary>The first hour from <paramref name="from"/> at which the door lets the player in.</summary>
        private double OpenHour(DoorLeaf door, double from)
        {
            if (door == null || !door.TryGetComponent(out IDoorHours hours)) return from;
            for (double h = from; h < from + 24; h += 0.5)
            {
                Hour(h % 24);
                if (hours.LetsInFromOutside) return h % 24;
            }
            return from;
        }

        private string Now()
        {
            ShoreReading r = _director.Places.Reading;
            var b = new StringBuilder();
            Vector2 p = _walker.Position;
            b.Append($"at=({p.x:F1},{p.y:F1}) hour={GameServices.Clock.HourOfDay:F2} indoors={PlayerStorey.Indoors} ");
            b.Append($"sand={r.Sand:F1} rock={r.Rock:F1} dock={r.Dock:F1} creek={r.Creek:F1} water={r.Water:F1} ");
            for (int i = 0; i < PlaceLoopMixer.Slots; i++)
            {
                AudioSource s = _director.transform.Find(PlaceLoopPlayer.VoiceName(i)).GetComponent<AudioSource>();
                b.Append($"v{i}={(s.isPlaying && s.clip != null ? s.clip.name : "-")}@{s.volume:F4} ");
            }
            b.Append($"birds={_director.Songbirds.Conditions:F2}/{_director.Songbirds.Level:F3} take={_director.Songbirds.LastTake} ");
            b.Append($"sea_near={_director.SeaNearness:F3} roof={_director.SeaRoof:F2} rain={VisibleRain.Intensity01:F2}");
            return b.ToString();
        }

        /// <summary>One moment in a scene: at <see cref="At"/> seconds, <see cref="Do"/>.</summary>
        private readonly struct Moment
        {
            public readonly float At; public readonly string Label; public readonly Action Do;
            public Moment(float at, string label, Action act) { At = at; Label = label; Do = act; }
        }

        /// <summary>Capture a scene: the walker walks, the clock runs on with real time, the moments fire; then the
        /// mix, the stems and the new sounds alone are written and the stems' sum is checked against the mix.</summary>
        private IEnumerator Scene(string scene, float seconds, List<Moment> moments, Action<float> each = null)
        {
            int rate = AudioSettings.outputSampleRate;
            AudioSettings.GetDSPBufferSize(out int block, out _);
            int ch = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
            yield return null;   // the taps on every voice before the first block
            long start = (long)Math.Round(AudioSettings.dspTime * rate) + 2L * block;
            _bank.Arm(start, (long)(seconds * rate), ch, rate);
            _notes.AppendLine($"== {scene} rate={rate} channels={ch} block={block} seconds={seconds}");
            double clock0 = GameServices.Clock.TotalSeconds;
            float wall0 = Time.realtimeSinceStartup;
            int next = 0;
            float nextNote = 0f;
            int cues0 = _director.OneShots.Started, cuesSeen = cues0;
            moments?.Sort((a, b) => a.At.CompareTo(b.At));
            while (!_bank.Done)
            {
                _t = (float)(AudioSettings.dspTime - start / (double)rate);
                GameServices.Clock.SeekTo(clock0 + (Time.realtimeSinceStartup - wall0));
                _walker.Tick(Time.unscaledDeltaTime);
                each?.Invoke(_t);
                while (moments != null && next < moments.Count && moments[next].At <= _t)
                {
                    moments[next].Do();
                    if (moments[next].Label != null) _events.Add($"t={_t:F2} {moments[next].Label} (last cue {_director.OneShots.LastCue})");
                    next++;
                }
                if (_director.OneShots.Started != cuesSeen)
                {
                    cuesSeen = _director.OneShots.Started;
                    _events.Add($"t={_t:F2} cue {_director.OneShots.LastCue}");
                }
                if (_t >= nextNote) { _notes.AppendLine($"t={_t:F1} {Now()}"); nextNote += 1f; }
                yield return null;
            }
            _input.Release();
            _bank.Disarm();

            string root = Environment.GetEnvironmentVariable(StemsDirVariable);
            if (string.IsNullOrEmpty(root)) root = Path.Combine(Environment.GetEnvironmentVariable(CaptureDirVariable), "stems");
            string dir = Path.Combine(root, scene);
            Directory.CreateDirectory(dir);
            float[][] g = _bank.Groups;
            float[] Sum(params Group[] which)
            {
                var o = new float[_bank.Mix.Length];
                foreach (Group w in which) { float[] s = g[(int)w]; for (int i = 0; i < o.Length; i++) o[i] += s[i]; }
                return o;
            }
            var stems = new (string name, float[] data)[]
            {
                ("music", Sum(Group.Music)), ("sea_beds", Sum(Group.Sea)), ("place_loops", Sum(Group.Places)),
                ("birds_and_hens", Sum(Group.Songbirds, Group.Hens, Group.Gulls)), ("rain_and_hearth", Sum(Group.RainHearth)),
                ("footsteps", Sum(Group.Footsteps)), ("one_shot_cues", Sum(Group.Cues)), ("talk_ticks", Sum(Group.Talk)),
                ("other", Sum(Group.Other)),
            };
            WriteWav(Path.Combine(dir, "full_mix.wav"), _bank.Mix, ch, rate);
            foreach (var (name, data) in stems) WriteWav(Path.Combine(dir, "stem_" + name + ".wav"), data, ch, rate);
            WriteWav(Path.Combine(dir, "new_sounds_alone.wav"), Sum(Group.Places, Group.Songbirds, Group.Hens), ch, rate);

            // How closely the stems sum to the mix.
            double mixE = 0, errE = 0, dot = 0, sumE = 0;
            float[] all = Sum(Group.Music, Group.Sea, Group.Places, Group.Songbirds, Group.Hens, Group.Gulls, Group.RainHearth,
                              Group.Footsteps, Group.Cues, Group.Talk, Group.Other);
            float peakErr = 0f;
            for (int i = 0; i < all.Length; i++)
            {
                double m = _bank.Mix[i], s = all[i];
                mixE += m * m; sumE += s * s; dot += m * s; errE += (m - s) * (m - s);
                peakErr = Mathf.Max(peakErr, Mathf.Abs((float)(m - s)));
            }
            double residualDb = 10 * Math.Log10(Math.Max(errE, 1e-20) / Math.Max(mixE, 1e-20));
            double fit = sumE > 0 ? dot / sumE : 0;
            string line = $"STEMS {scene}: residual {residualDb:F1} dB under the mix (rms), peak error {peakErr:E2}, " +
                          $"best-fit scale {fit:F4}, mix rms {10 * Math.Log10(Math.Max(mixE / all.Length, 1e-20)):F1} dBFS";
            var levels = new StringBuilder();
            foreach (var (name, data) in stems)
            {
                double e = 0; for (int i = 0; i < data.Length; i++) e += data[i] * (double)data[i];
                levels.Append($"{name} {10 * Math.Log10(Math.Max(e / data.Length, 1e-20)):F1} ");
            }
            string steps = string.Join(", ", new List<string>(Keys(_steps)));
            _notes.AppendLine(line);
            _notes.AppendLine("stem rms dBFS: " + levels);
            _notes.AppendLine($"player steps by ground: {steps}; villager steps {_villagerSteps}; walker nudges {_walker.Nudges}; " +
                              $"cues started {_director.OneShots.Started - cues0}");
            foreach (string e in _events) _notes.AppendLine(e);
            File.WriteAllText(Path.Combine(dir, "notes.txt"), _notes.ToString());
            File.AppendAllText(Path.Combine(root, "SUMMARY.txt"), line + " | steps " + steps + " | nudges " + _walker.Nudges + "\n");
            Debug.Log("[Stems] " + line + " | steps " + steps + " | nudges " + _walker.Nudges);
        }

        private IEnumerable<string> Keys(Dictionary<string, int> d) { foreach (var kv in d) yield return kv.Key + " " + kv.Value; }

        private static void WriteWav(string path, float[] samples, int channels, int rate)
        {
            using (var w = new BinaryWriter(File.Create(path)))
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

        private IEnumerator Settle(Vector2 at, float seconds)
        {
            _walker.Place(at);
            yield return FootstepsRainHearthPlayTests.Seconds(seconds);
        }

        private static void Talk(List<Moment> m, float at, string speaker, string line)
        {
            m.Add(new Moment(at, $"{speaker} opens a line", () => EventBus.Publish(new DialogueOpened(speaker))));
            for (int i = 0; i < line.Length; i++)
            {
                int k = i; char c = line[i];
                m.Add(new Moment(at + 0.2f + i / 42f, null, () => EventBus.Publish(new DialogueTypewriterTick(speaker, null, k, c))));
            }
            m.Add(new Moment(at + 0.4f + line.Length / 42f + 1.2f, $"{speaker} done", () => EventBus.Publish(new DialogueClosed(speaker))));
        }

        // ---- the scenes ---------------------------------------------------------------------------------

        /// <summary>St Peters' west gap beach in a calm at 08:00: walking from 45 m up the beach down to the water.</summary>
        [UnityTest]
        public IEnumerator Stems1_BeachWalk()
        {
            Hour(8);
            float d = WaterDistance(WestGapBeach, 80f, out Vector2 dir);
            Assert.That(d, Is.LessThan(80f), "the west gap beach has water within 80 m");
            Vector2 edge = WestGapBeach + dir * Mathf.Max(0f, d - 2f);
            yield return Settle(edge - dir * 45f, 6f);
            _walker.Go(edge);
            yield return Scene("beach_walk", 26f, null);
        }

        /// <summary>The wharf at 08:00: walking out along the deck to the haunt and standing.</summary>
        [UnityTest]
        public IEnumerator Stems2_Wharf()
        {
            Hour(8);
            WaterDistance(WharfHaunt, 40f, out Vector2 toWater);
            yield return Settle(WharfHaunt - toWater * 14f, 6f);
            _walker.Go(WharfHaunt);
            yield return Scene("wharf", 20f, null);
        }

        /// <summary>A fair morning inland at 08:00: a slow square walk at the point farthest from water and hens.</summary>
        [UnityTest]
        public IEnumerator Stems3_FairMorningInland()
        {
            Hour(8);
            Vector2 best = InlandCandidates[0];
            float bestScore = -1f;
            foreach (Vector2 c in InlandCandidates)
            {
                if (!OpenSquare(c, 8f)) continue;
                float w = WaterDistance(c, 60f, out _);
                float h = HenYards.TryNearestWithHensOut(c, out float hd, out _) ? hd : 999f;
                float score = Mathf.Min(w, h);
                if (score > bestScore) { bestScore = score; best = c; }
            }
            _notes.AppendLine($"inland point ({best.x},{best.y}), {bestScore:F0} m from water or hens");
            yield return Settle(best, 6f);
            _walker.Go(best + new Vector2(8f, 0f), best + new Vector2(8f, 8f), best + new Vector2(0f, 8f), best,
                       best + new Vector2(8f, 0f), best + new Vector2(8f, 8f), best + new Vector2(0f, 8f), best);
            yield return Scene("fair_morning_inland", 50f, null);
        }

        /// <summary>From the waterline nearest the tavern, up through the village to its door, in, and standing.</summary>
        [UnityTest]
        public IEnumerator Stems4_WaterlineToTheTavernAndIn()
        {
            IMusicVenue tavern = MusicVenues.Find("tavern.st_peters");
            Assert.IsNotNull(tavern, "St Peters registers its tavern");
            var b = Building(tavern.Position);
            double hour = OpenHour(b.door, 18.5);
            Hour(hour);
            float d = WaterDistance(b.outside, 120f, out Vector2 dir);
            Assert.That(d, Is.LessThan(120f), "open water within 120 m of the tavern");
            Vector2 water = b.outside + dir * Mathf.Max(0f, d - 1f);
            _notes.AppendLine($"tavern door ({b.doorway.x:F1},{b.doorway.y:F1}) open at {hour:F1} h; water {d:F0} m from its step");
            yield return Settle(water, 6f);
            _walker.Go(b.outside, b.doorway, b.inside);
            float walk = (d + 6f) / FootstepsRainHearthPlayTests.WalkMetresPerSecond;
            yield return Scene("waterline_to_tavern_and_in", walk + 22f, null);
        }

        /// <summary>A tavern evening: in through the door while the band plays, and a conversation at the bar.</summary>
        [UnityTest]
        public IEnumerator Stems5_TavernEveningWithAConversation()
        {
            IMusicVenue tavern = MusicVenues.Find("tavern.st_peters");
            Assert.IsNotNull(tavern);
            var b = Building(tavern.Position);
            double hour = OpenHour(b.door, 22.0);
            Hour(hour);
            _notes.AppendLine($"tavern evening at {hour:F1} h");
            yield return Settle(b.outside, 8f);
            _walker.Go(b.doorway, b.inside, b.inside + (tavern.Position - b.inside) * 0.5f);
            var m = new List<Moment>();
            Talk(m, 9f, "npc.tavern_keeper", "Evening. Cold one out there tonight, is it? Sit by the fire a while.");
            Talk(m, 14.5f, "npc.tavern_regular", "They say the mackerel came in thick off the point this morning.");
            Talk(m, 20f, "npc.tavern_keeper", "Aye, and every boat in the harbour went after them.");
            yield return Scene("tavern_evening_conversation", 30f, m);
        }

        /// <summary>A store visit at 11:00: in through the door (the bell), to the counter, a word and a sale.</summary>
        [UnityTest]
        public IEnumerator Stems6_StoreVisitWithASale()
        {
            var b = Building(StoreInsidePoint);
            double hour = OpenHour(b.door, 11.0);
            Hour(hour);
            yield return Settle(b.outside + (b.outside - b.doorway).normalized * 4f, 6f);
            _walker.Go(b.outside, b.doorway, b.inside, StoreInsidePoint);
            var m = new List<Moment>();
            Talk(m, 8.5f, "npc.marguerite", "Morning! What have you brought me today?");
            m.Add(new Moment(12.5f, "a sale at the counter", () => EventBus.Publish(new CatchSold(24, 3))));
            Talk(m, 14f, "npc.marguerite", "Lovely fish. Come again.");
            yield return Scene("store_visit_sale", 22f, m);
            Assert.Greater(_director.OneShots.StartedOf("cue.till_register"), 0, "the sale is heard");
        }

        /// <summary>The home kitchen at 18:00: in through the cottage door, the cupboard, the board and the stove.</summary>
        [UnityTest]
        public IEnumerator Stems7_HomeKitchen()
        {
            var b = Building(HomeKitchenPoint);
            Hour(OpenHour(b.door, 18.0));
            yield return Settle(b.outside + (b.outside - b.doorway).normalized * 3f, 6f);
            _walker.Go(b.outside, b.doorway, b.inside, HomeKitchenPoint);
            var m = new List<Moment>
            {
                new Moment(8.0f, "the board: chopping begins", () => EventBus.Publish(new FoodCookStarted("cooking_station.prep_counter", "prep.demo", "recipe.demo", "item.demo", 0d))),
                new Moment(12.5f, "the stove lit", () => EventBus.Publish(new FoodCookStarted("cooking_station.stove", "stove.demo", "recipe.demo", "item.demo", 0d))),
            };
            yield return Scene("home_kitchen", 22f, m);
        }

        /// <summary>The notebook by the home door at 11:00: a few steps, the notebook, the letter, a task, a photograph.</summary>
        [UnityTest]
        public IEnumerator Stems8_TheNotebookScene()
        {
            var b = Building(HomeKitchenPoint);
            Hour(11);
            Vector2 yard = b.outside + (b.outside - b.doorway).normalized * 2f;
            yield return Settle(yard + new Vector2(-6f, 0f), 6f);
            _walker.Go(yard);
            var m = new List<Moment>
            {
                new Moment(4.0f, "notebook opened", () => EventBus.Publish(new NotebookShown(true))),
                new Moment(5.2f, "a page turned", () => EventBus.Publish(new NotebookPageTurned(false))),
                new Moment(6.0f, "a page turned", () => EventBus.Publish(new NotebookPageTurned(false))),
                new Moment(7.2f, "a tab turned", () => EventBus.Publish(new NotebookPageTurned(true))),
                new Moment(8.5f, "notebook put away", () => EventBus.Publish(new NotebookShown(false))),
                new Moment(10.0f, "Ned's letter read", () => EventBus.Publish(new DialogueOpened("npc.ned_letter"))),
                new Moment(13.0f, "the letter put down", () => EventBus.Publish(new DialogueClosed("npc.ned_letter"))),
                new Moment(14.0f, "a task done and the next written", () => EventBus.Publish(new QuestStepCompleted("quest.demo", 0, false))),
                new Moment(17.5f, "a photograph", () => EventBus.Publish(new PhotoTaken("player.demo", 1))),
            };
            yield return Scene("notebook", 21f, m);
        }

        /// <summary>Rain at 15:00: walking up to the store in it, then in through the door.</summary>
        [UnityTest]
        public IEnumerator Stems9_RainThenIndoors()
        {
            var b = Building(StoreInsidePoint);
            Hour(OpenHour(b.door, 15.0));
            _sea.Visibility = 0.3f;
            _sea.SeaState01 = 0.9f;   // a wet blow: the rain the weather draws comes from both
            _sea.WindMs = 5f;
            yield return Settle(b.outside + (b.outside - b.doorway).normalized * 18f, 8f);
            _notes.AppendLine($"rain drawn {VisibleRain.Intensity01:F2}");
            _walker.Go(b.outside, b.doorway, b.inside, StoreInsidePoint);
            yield return Scene("rain_then_indoors", 26f, null);
        }
    }
}
