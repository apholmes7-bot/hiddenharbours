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
    /// The four indoor demos, heard through the real audio director at the shipped faders: into the tavern on an
    /// evening and standing 20 s; a store visit with a sale; the notebook, Ned's letter and the camera; a home
    /// kitchen. The moments are the Core signals the game publishes for them (the tavern's drinkers and keeper as
    /// their clips' contact frames, at the clips' own cadence). When <c>HH_SOUND_CAPTURE_DIR</c> names a folder,
    /// each is written as a 32-bit float WAV with a notes file of the moments' times, then again with the cues
    /// alone, the bed alone and the music alone, for the levels to be measured offline.
    /// </summary>
    public class IndoorSoundsCapturePlayTests
    {
        private const string CaptureDirVariable = "HH_SOUND_CAPTURE_DIR";
        private const float Master = 1f, Ambience = 0.8f, Sfx = 1f, Music = 0.6f;   // the authored faders

        private readonly List<Object> _made = new List<Object>();
        private readonly List<AudioListener> _silenced = new List<AudioListener>();
        private IndoorSoundsPlayTests.Venue _venue;
        private AudioDirector _director;
        private float _m, _a, _s, _mu;
        private IGameClock _clockWas;
        private string _regionWas;
        private Transform _playerWas;
        private Transform _player;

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

        private sealed class EveningClock : IGameClock
        {
            public float Hour = 20f;
            public double TotalSeconds => 86400d + Hour * 3600d + Time.timeAsDouble;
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

        private struct Moment
        {
            public float At;
            public string Label;
            public Action Do;
            public Moment(float at, string label, Action act) { At = at; Label = label; Do = act; }
        }

        private IndoorSoundsPlayTests.Controls _controls;
        private bool _running;   // false when SetUp skipped the class: TearDown then restores nothing it did not take

        [SetUp]
        public void Remember()
        {
            _controls = IndoorSoundsPlayTests.Controls.Now();
            // Opt-in: these are the demos, not checks the build needs (IndoorSoundsPlayTests is). They run only when
            // HH_SOUND_CAPTURE_DIR names a folder to write them to, and are skipped in every other run.
            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(CaptureDirVariable)))
                Assert.Ignore("The indoor sound demos run only when " + CaptureDirVariable + " names a capture folder.");
            _running = true;
            _clockWas = GameServices.Clock;
            _regionWas = GameServices.CurrentRegionId;
            _playerWas = GameServices.PlayerTransform;
        }

        [TearDown]
        public void Clean()
        {
            if (!_running) return;
            _running = false;
            GameServices.Clock = _clockWas;
            GameServices.CurrentRegionId = _regionWas;
            GameServices.PlayerTransform = _playerWas;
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
            IndoorSoundsPlayTests.AssertControlsReleased(_controls);
        }

        private void Faders(float master, float amb, float sfx, float music)
        {
            _director.MasterVolume = master; _director.AmbienceVolume = amb; _director.SfxVolume = sfx; _director.MusicVolume = music;
        }

        private Tap Ears()
        {
            foreach (var l in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                if (l.enabled) { l.enabled = false; _silenced.Add(l); }
            var go = new GameObject("[capture ears]");
            _made.Add(go);
            go.AddComponent<AudioListener>();
            Tap tap = go.AddComponent<Tap>();
            _player = go.transform;   // the ears are the player's: he hears where he stands
            GameServices.PlayerTransform = _player;
            return tap;
        }

        private void Stand(Vector2 at) => _player.position = new Vector3(at.x, at.y, 0f);

        private IEnumerator Begin(string region, float hour)
        {
            _director = FootstepsRainHearthPlayTests.Director(_made);
            _m = _director.MasterVolume; _a = _director.AmbienceVolume; _s = _director.SfxVolume; _mu = _director.MusicVolume;
            Faders(Master, Ambience, Sfx, Music);
            GameServices.Clock = new EveningClock { Hour = hour };
            GameServices.CurrentRegionId = region;
            double dsp0 = AudioSettings.dspTime;
            yield return FootstepsRainHearthPlayTests.Seconds(0.5f);
            if (AudioSettings.dspTime - dsp0 <= 0.0) Assert.Inconclusive("the DSP clock did not move: no audio output");
        }

        private IEnumerator Capture(Tap tap, float seconds, List<Moment> moments, StringBuilder notes, Action<float> each,
                                    string file)
        {
            int rate = AudioSettings.outputSampleRate;
            int ch = Math.Max(1, tap.Channels);
            tap.Arm((int)(seconds * rate) * ch);
            int next = 0;
            float t = 0f;
            int started0 = _director.OneShots.Started;
            while (tap.Armed)
            {
                each?.Invoke(t);
                while (moments != null && next < moments.Count && moments[next].At <= t)
                {
                    int before = _director.OneShots.Started;
                    moments[next].Do();
                    notes?.AppendLine($"{file} t={tap.Written / (float)ch / rate:F3} {moments[next].Label} " +
                                      $"started={_director.OneShots.Started - before} last={_director.OneShots.LastCue}");
                    next++;
                }
                yield return null;
                t += Time.unscaledDeltaTime;
            }
            notes?.AppendLine($"{file} cues_started={_director.OneShots.Started - started0} dropped_total={_director.OneShots.Dropped}");
            WriteWav(file, tap.Take(), ch);
        }

        /// <summary>The whole demo, then the cues alone, then the bed alone and the music alone.</summary>
        private IEnumerator Layers(Tap tap, string name, float seconds, Func<List<Moment>> moments, Action reset, Action<float> each)
        {
            var notes = new StringBuilder();
            notes.AppendLine($"rate={AudioSettings.outputSampleRate} faders master={Master} ambience={Ambience} sfx={Sfx} music={Music}");
            reset();
            yield return Capture(tap, seconds, moments(), notes, each, $"{name}_full.wav");
            reset();
            Faders(Master, 0f, Sfx, 0f);
            yield return FootstepsRainHearthPlayTests.Seconds(2f);
            yield return Capture(tap, seconds, moments(), notes, each, $"{name}_cues_alone.wav");
            reset();
            each?.Invoke(seconds);   // the bed and the music alone are heard where the demo ends (inside)
            Faders(Master, Ambience, 0f, 0f);
            yield return FootstepsRainHearthPlayTests.Seconds(2f);
            yield return Capture(tap, 8f, null, null, null, $"{name}_bed_alone.wav");
            Faders(Master, 0f, 0f, Music);
            yield return FootstepsRainHearthPlayTests.Seconds(2f);
            yield return Capture(tap, 8f, null, null, null, $"{name}_music_alone.wav");
            Faders(Master, Ambience, Sfx, Music);
            WriteNote($"{name}_notes.txt", notes.ToString());
            Debug.Log($"[Audio test] {name}: {_director.OneShots.Started} cues started in all, {_director.OneShots.Dropped} dropped");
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

        private static Action Contact(string key, int frame, Vector2 at, int who)
            => () => EventBus.Publish(new FigureClipContact(key, frame, at, who));

        // ---- 1. into the tavern of an evening, then standing 20 s -----------------------------------------

        [UnityTest]
        public IEnumerator Demo1_IntoTheTavernOfAnEvening()
        {
            yield return Begin(null, 22f);   // the band plays 21:30-23:00 (TavernWaltz's hours)
            Tap tap = Ears();
            var venue = new IndoorSoundsPlayTests.Venue { VenueId = IndoorSoundsPlayTests.Tavern, MusicWanted = true, ListenerInside = false, Position = Vector2.zero };
            _venue = venue;
            MusicVenues.Register(venue);
            Vector2 outside = new Vector2(2f, -6f), door = new Vector2(2f, -3.2f), inside = new Vector2(1.5f, -1.5f);
            Vector2 drinkerA = new Vector2(-1.5f, 0.5f), drinkerB = new Vector2(3f, 1f), bar = new Vector2(-3f, 2.5f);
            Stand(outside);
            yield return FootstepsRainHearthPlayTests.Seconds(6f);   // the band comes in

            Func<List<Moment>> moments = () =>
            {
                var m = new List<Moment>
                {
                    new Moment(3.2f, "the door comes to rest shut behind him", () => EventBus.Publish(new DoorLeafSwung("building.st_peters_tavern", door, false))),
                    new Moment(6.0f, "the keeper pulls a pint", Contact("barPullPint", 1, bar, 9)),
                    new Moment(9.0f, "the keeper serves it", Contact("barServe", 5, bar, 9)),
                    new Moment(13.5f, "a table toasts", Contact("toast", 9, drinkerB, 3)),
                    new Moment(18.0f, "the keeper sets a glass down", Contact("barPutDownGlass", 6, bar, 9)),
                };
                // Two seated drinkers at their clip's cadence (24 frames at 5.88 fps: one sip every 4.08 s).
                for (float t = 4.5f; t < 24f; t += 4.08f) m.Add(new Moment(t, "drinker A sets the mug down", Contact("drinkSeated", 18, drinkerA, 1)));
                for (float t = 6.3f; t < 24f; t += 4.08f) m.Add(new Moment(t, "drinker B sets the mug down", Contact("drinkSeated", 18, drinkerB, 2)));
                m.Sort((a, b) => a.At.CompareTo(b.At));
                return m;
            };
            Action reset = () => { venue.ListenerInside = false; PlayerStorey.Report(this, false, 0); Stand(outside); };
            Action<float> each = t =>
            {
                bool inRoom = t >= 3f;
                venue.ListenerInside = inRoom;
                PlayerStorey.Report(this, inRoom, 0);
                Stand(t < 2f ? outside : t < 3f ? door : inside);
            };
            yield return Layers(tap, "demo1_tavern_evening", 24f, moments, reset, each);
            Assert.Greater(_director.OneShots.StartedOf("cue.mug_down_seated"), 0);
            Assert.Greater(_director.OneShots.StartedOf("cue.door_shut_soft"), 0);
        }

        // ---- 2. a store visit with a sale ------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Demo2_AStoreVisitWithASale()
        {
            yield return Begin(IndoorSoundsPlayTests.StPeters, 11f);
            Tap tap = Ears();
            Vector2 outside = IndoorSoundsPlayTests.StoreOutside, inside = IndoorSoundsPlayTests.StoreInside;
            Stand(outside);
            yield return FootstepsRainHearthPlayTests.Seconds(4f);
            Func<List<Moment>> moments = () => new List<Moment>
            {
                new Moment(2.0f, "walks in through the door (the bell rings on the next frame)", () => { }),
                new Moment(7.0f, "a sale at the counter", () => EventBus.Publish(new CatchSold(24, 3))),
            };
            Action reset = () => { PlayerStorey.Report(this, false, 0); Stand(outside); };
            Action<float> each = t =>
            {
                bool inStore = t >= 2f;
                PlayerStorey.Report(this, inStore, 0);
                Stand(inStore ? inside : outside);
            };
            yield return Layers(tap, "demo2_store_sale", 12f, moments, reset, each);
            Assert.Greater(_director.OneShots.StartedOf("cue.store_bell"), 0);
            Assert.Greater(_director.OneShots.StartedOf("cue.till_register"), 0);
        }

        // ---- 3. the notebook, the letter and the camera ----------------------------------------------------

        [UnityTest]
        public IEnumerator Demo3_TheNotebookTheLetterAndTheCamera()
        {
            yield return Begin(IndoorSoundsPlayTests.StPeters, 11f);
            Tap tap = Ears();
            Stand(new Vector2(30f, 10f));
            yield return FootstepsRainHearthPlayTests.Seconds(4f);
            Func<List<Moment>> moments = () => new List<Moment>
            {
                new Moment(1.0f, "notebook opened", () => EventBus.Publish(new NotebookShown(true))),
                new Moment(2.2f, "a page turned", () => EventBus.Publish(new NotebookPageTurned(false))),
                new Moment(3.0f, "a page turned", () => EventBus.Publish(new NotebookPageTurned(false))),
                new Moment(4.2f, "a tab turned", () => EventBus.Publish(new NotebookPageTurned(true))),
                new Moment(5.5f, "notebook put away", () => EventBus.Publish(new NotebookShown(false))),
                new Moment(7.0f, "Ned's letter read", () => EventBus.Publish(new DialogueOpened("npc.ned_letter"))),
                new Moment(10.0f, "the letter put down", () => EventBus.Publish(new DialogueClosed("npc.ned_letter"))),
                new Moment(11.0f, "a task done and the next written", () => EventBus.Publish(new QuestStepCompleted("quest.demo", 0, false))),
                new Moment(14.5f, "a photograph", () => EventBus.Publish(new PhotoTaken("player.demo", 1))),
            };
            yield return Layers(tap, "demo3_notebook_letter_camera", 17f, moments, () => { }, null);
            Assert.Greater(_director.OneShots.StartedOf("cue.camera_shutter"), 0);
        }

        // ---- 4. a home kitchen -----------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator Demo4_AHomeKitchen()
        {
            yield return Begin(IndoorSoundsPlayTests.StPeters, 18f);
            Tap tap = Ears();
            Stand(new Vector2(30f, 10f));
            PlayerStorey.Report(this, true, 0);
            yield return FootstepsRainHearthPlayTests.Seconds(4f);
            Func<List<Moment>> moments = () => new List<Moment>
            {
                new Moment(1.0f, "the clothes cupboard opened", () => { EventBus.Publish(new WardrobeRequested("fixture.demo_wardrobe")); IndoorSoundsPlayTests.CloseWardrobe(); }),
                new Moment(3.5f, "the board: chopping begins", () => EventBus.Publish(new FoodCookStarted("cooking_station.prep_counter", "prep.demo", "recipe.demo", "item.demo", 0d))),
                new Moment(6.5f, "the stove lit", () => EventBus.Publish(new FoodCookStarted("cooking_station.stove", "stove.demo", "recipe.demo", "item.demo", 0d))),
                new Moment(10.5f, "a light switch (a boat cabin's)", () => EventBus.Publish(new CabinLightSwitchThrown(default, "fixture.boat.demo.light_switch.a", true))),
            };
            yield return Layers(tap, "demo4_home_kitchen", 13f, moments, () => PlayerStorey.Report(this, true, 0), null);
            Assert.Greater(_director.OneShots.StartedOf("cue.stove_lights"), 0);
        }
    }
}
