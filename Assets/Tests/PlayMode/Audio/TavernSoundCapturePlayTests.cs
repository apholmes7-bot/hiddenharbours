using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.Audio;
using HiddenHarbours.Core;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.Audio
{
    /// <summary>
    /// The tavern heard through the real audio director: the mix at the listener is captured 20 m out, at the
    /// wall and in the room, across the step through the door, and across the loop's join. Nobody can listen
    /// here, so the test asserts the wiring it can measure (the room's level, the outdoor beds ducking under a
    /// roof, one playback that never jumps back) and, when <c>HH_SOUND_CAPTURE_DIR</c> names a folder, writes
    /// each capture there as a 32-bit float WAV for loudness and spectrum to be measured offline. Each run logs
    /// its numbers under "[Tavern sound capture]".
    /// </summary>
    public class TavernSoundCapturePlayTests
    {
        private const string CaptureDirVariable = "HH_SOUND_CAPTURE_DIR";
        private const string TavernMusicId = "music.tavern_waltz";
        private const float CaptureSeconds = 8f;
        private const float SettleSeconds = 1.5f;
        private const float StepCaptureSeconds = 3f;
        private const float StepAtSeconds = 1f;
        private const float SeamLeadSeconds = 1f;
        private const float SeamCaptureSeconds = 3f;
        private const float FarMetres = 20f;
        private const double CaptureFromBeat = 3.0;   // the downbeat of loop bar 2: the same music at each place

        // The director's authored faders, set for the run so the capture does not depend on stored settings.
        private const float Master = 1f, Ambience = 0.8f, Music = 0.6f;

        private readonly List<Object> _made = new List<Object>();
        private readonly List<AudioListener> _silenced = new List<AudioListener>();
        private readonly object _storeyKey = new object();
        private TestVenue _venue;
        private AudioDirector _director;
        private float _master, _ambience, _music;

        private sealed class TestVenue : IMusicVenue
        {
            public string VenueId { get; set; }
            public bool MusicWanted { get; set; }
            public bool ListenerInside { get; set; }
            public Vector2 Position { get; set; }
        }

        /// <summary>Copies what the listener hears (its final mix) while armed.</summary>
        private sealed class Tap : MonoBehaviour
        {
            private readonly object _gate = new object();
            private float[] _buffer = new float[0];
            private int _written;
            private bool _armed;
            public int Channels { get; private set; }

            public void Arm(int samples)
            {
                lock (_gate) { _buffer = new float[samples]; _written = 0; _armed = true; }
            }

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

        [TearDown]
        public void Clean()
        {
            if (_venue != null) MusicVenues.Unregister(_venue);
            _venue = null;
            PlayerStorey.Clear();
            if (_director != null)
            {
                _director.MasterVolume = _master;
                _director.AmbienceVolume = _ambience;
                _director.MusicVolume = _music;
            }
            foreach (var o in _made) if (o != null) Object.Destroy(o);
            _made.Clear();
            foreach (var l in _silenced) if (l != null) l.enabled = true;
            _silenced.Clear();
        }

        private static VenueMusicDef TavernDef()
        {
            foreach (var d in Resources.LoadAll<VenueMusicDef>(AudioDirector.VenueMusicFolder))
                if (d.Id == TavernMusicId) return d;
            Assert.Fail("no " + TavernMusicId);
            return null;
        }

        private static float Rms(float[] s, int from, int to)
        {
            double sum = 0;
            for (int i = from; i < to; i++) sum += s[i] * (double)s[i];
            return to > from ? (float)Math.Sqrt(sum / (to - from)) : 0f;
        }

        private static float Db(float rms) => 20f * Mathf.Log10(Mathf.Max(rms, 1e-9f));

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
                w.Write((short)3);   // IEEE float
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

        private IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds) { yield return null; t += Time.unscaledDeltaTime; }
        }

        private void Place(Transform ears, Vector2 at, bool inside)
        {
            ears.position = new Vector3(at.x, at.y, ears.position.z);
            _venue.ListenerInside = inside;
            PlayerStorey.Report(_storeyKey, inside, 0);
        }

        [UnityTest]
        public IEnumerator TheTavern_HeardFrom20m_TheWall_AndTheRoom_ThroughTheDoor_AndAcrossTheJoin()
        {
            if (GameServices.Clock != null)
                Assert.Inconclusive("a game clock is set: the band's hours would decide, not this test");
            VenueMusicDef def = TavernDef();
            AudioClipSetDef set = AudioClipSets.Effective();

            _director = Object.FindAnyObjectByType<AudioDirector>();
            if (_director == null)
            {
                _director = new GameObject("[test audio director]").AddComponent<AudioDirector>();
                _made.Add(_director.gameObject);
            }
            _master = _director.MasterVolume; _ambience = _director.AmbienceVolume; _music = _director.MusicVolume;
            _director.MasterVolume = Master; _director.AmbienceVolume = Ambience; _director.MusicVolume = Music;
            Transform venueVoice = _director.transform.Find("VenueMusic " + TavernMusicId);
            Transform bedVoice = _director.transform.Find("Bed");
            Assert.That(venueVoice, Is.Not.Null, "the director plays the tavern's waltz");
            Assert.That(bedVoice, Is.Not.Null, "the director plays the calm-sea bed");
            AudioSource band = venueVoice.GetComponent<AudioSource>();
            AudioSource bed = bedVoice.GetComponent<AudioSource>();
            AudioLowPassFilter walls = venueVoice.GetComponent<AudioLowPassFilter>();

            foreach (var l in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
                if (l.enabled) { l.enabled = false; _silenced.Add(l); }
            var earsGo = new GameObject("[test ears]");
            _made.Add(earsGo);
            earsGo.AddComponent<AudioListener>();
            Tap tap = earsGo.AddComponent<Tap>();
            Transform ears = earsGo.transform;

            _venue = new TestVenue { VenueId = def.VenueId, MusicWanted = true, ListenerInside = false, Position = Vector2.zero };
            MusicVenues.Register(_venue);
            Vector2 far = new Vector2(FarMetres, 0f);
            Vector2 wall = new Vector2(def.OutsideFullMetres * 0.5f, 0f);
            Vector2 room = new Vector2(1f, 0f);
            Place(ears, wall, false);

            double dsp0 = AudioSettings.dspTime;
            yield return Wait(def.FadeInSeconds + SettleSeconds);
            if (AudioSettings.dspTime - dsp0 <= 0.0)
                Assert.Inconclusive("the DSP clock did not move: no audio output on this machine");
            Assert.That(band.isPlaying, Is.True, "the band plays while the venue wants it");

            int rate = AudioSettings.outputSampleRate;
            int loop = def.Loop.samples;
            int startSample = (int)(CaptureFromBeat / def.LoopBeats * loop);
            float bus = Music * Master * MusicMixLogic.VenueGain(set.MusicMix);   // a venue's band has its own share of the bus
            var report = new System.Text.StringBuilder();
            report.AppendLine($"output_rate={rate}");

            // ---- 1. Three places, the same music --------------------------------------------------------------
            var places = new (string name, Vector2 at, bool inside)[] { ("20m", far, false), ("wall", wall, false), ("inside", room, true) };
            var rms = new Dictionary<string, float>();
            var bedLevel = new Dictionary<string, float>();
            foreach (var p in places)
            {
                Place(ears, p.at, p.inside);
                yield return Wait(SettleSeconds);
                band.timeSamples = startSample;
                yield return null;
                yield return null;
                int channels = Math.Max(1, tap.Channels);
                tap.Arm((int)(CaptureSeconds * rate) * channels);
                while (tap.Armed) yield return null;
                float[] s = tap.Take();
                rms[p.name] = Rms(s, 0, s.Length);
                bedLevel[p.name] = bed.volume;
                WriteWav($"mix_{p.name}.wav", s, channels, rate);
                string line = $"{p.name}: listener RMS {Db(rms[p.name]):F1} dBFS, band volume {band.volume:F4}, band pan {band.panStereo:F3}, " +
                              $"wall filter {(walls.enabled ? walls.cutoffFrequency.ToString("F0") + " Hz" : "off")}, bed volume {bed.volume:F4}";
                Debug.Log("[Tavern sound capture] " + line);
                report.AppendLine(line);
                if (p.inside)
                {
                    Assert.That(band.volume, Is.EqualTo(bus * def.Volume * VenueMusicLogic.RoomGain(def)).Within(1e-3f),
                        "the room: the def's level less its trim");
                    Assert.That(walls.enabled, Is.False, "the walls are open in the room");
                    Assert.That(band.panStereo, Is.EqualTo(0f), "centred in the room");
                }
                else
                {
                    Assert.That(band.panStereo, Is.LessThan(0f), "placed toward the building, which is to the listener's left");
                    Assert.That(walls.enabled, Is.True);
                    Assert.That(walls.cutoffFrequency, Is.EqualTo(def.OutsideCutoffHz).Within(1f), "muffled outside");
                }
            }
            Assert.That(bedLevel["inside"], Is.EqualTo(bedLevel["wall"] * set.Outdoor.Sea.IndoorGain).Within(1e-3f),
                "under the roof the sea bed ducks to the sea's own indoor level");
            Assert.That(bedLevel["20m"], Is.EqualTo(bedLevel["wall"]).Within(1e-4f), "outdoors the bed does not depend on the tavern");
            Assert.That(rms["inside"], Is.GreaterThan(rms["wall"]), "louder in the room than at the wall");
            Assert.That(rms["wall"], Is.GreaterThan(rms["20m"]), "louder at the wall than 20 m out");

            // ---- 2. Through the door: one playback, the walls open over the release ----------------------------
            Place(ears, wall, false);
            yield return Wait(SettleSeconds);
            {
                int channels = Math.Max(1, tap.Channels);
                tap.Arm((int)(StepCaptureSeconds * rate) * channels);
                int last = band.timeSamples, backwards = 0, stepAt = -1;
                float t = 0f;
                while (tap.Armed)
                {
                    yield return null;
                    t += Time.unscaledDeltaTime;
                    if (stepAt < 0 && t >= StepAtSeconds) { stepAt = tap.Written / channels; Place(ears, room, true); }
                    int now = band.timeSamples;
                    bool wrapped = last - now > loop / 2;
                    if (now < last && !wrapped) backwards++;
                    last = now;
                }
                float[] s = tap.Take();
                WriteWav("mix_step_in.wav", s, channels, rate);
                string line = $"step_in: stepped at frame {stepAt} of {s.Length / channels}; playback went backwards {backwards} times";
                Debug.Log("[Tavern sound capture] " + line);
                report.AppendLine(line);
                report.AppendLine($"step_in_frame={stepAt}");
                Assert.That(backwards, Is.EqualTo(0), "the phrase never restarts on entering");
                Assert.That(band.isPlaying, Is.True);
            }

            // ---- 3. Out again, the same playback ---------------------------------------------------------------
            {
                int before = band.timeSamples, backwards = 0, last = before;
                Place(ears, wall, false);
                float t = 0f;
                while (t < SettleSeconds)
                {
                    yield return null;
                    t += Time.unscaledDeltaTime;
                    int now = band.timeSamples;
                    if (now < last && last - now <= loop / 2) backwards++;
                    last = now;
                }
                Assert.That(backwards, Is.EqualTo(0), "the phrase never restarts on leaving");
                Assert.That(walls.enabled, Is.True);
            }

            // ---- 3b. A conversation opens in the room: the band dips, then comes back ------------------------
            Place(ears, room, true);
            yield return Wait(SettleSeconds);
            {
                float open = band.volume;
                EventBus.Publish(new DialogueOpened("test.speaker"));
                yield return Wait(Mathf.Max(def.TalkDuckAttackSeconds, set.MusicMix.TalkDipAttackSeconds) + 0.3f);
                float dipped = band.volume;
                EventBus.Publish(new DialogueClosed("test.speaker"));
                yield return Wait(Mathf.Max(def.TalkDuckReleaseSeconds, set.MusicMix.TalkDipReleaseSeconds) + 0.3f);
                float back = band.volume;
                string line = $"talk: band volume open {open:F4}, under a conversation {dipped:F4} ({Db(dipped) - Db(open):F2} dB), after {back:F4}";
                Debug.Log("[Tavern sound capture] " + line);
                report.AppendLine(line);
                Assert.That(Db(dipped) - Db(open), Is.EqualTo(def.TalkDuckDb + set.MusicMix.TalkDipDb).Within(0.05f),
                    "the band dips by its own duck and by the ease all the music gets under a conversation");
                Assert.That(back, Is.EqualTo(open).Within(1e-3f), "and comes back after it");
            }

            // ---- 4. The join, the band alone in the room -----------------------------------------------------
            _director.AmbienceVolume = 0f;
            Place(ears, room, true);
            yield return Wait(SettleSeconds);
            band.timeSamples = loop - (int)(SeamLeadSeconds * def.Loop.frequency);
            yield return null;
            {
                int channels = Math.Max(1, tap.Channels);
                tap.Arm((int)(SeamCaptureSeconds * rate) * channels);
                bool wrapped = false;
                int last = band.timeSamples;
                while (tap.Armed)
                {
                    yield return null;
                    int now = band.timeSamples;
                    if (last - now > loop / 2) wrapped = true;
                    last = now;
                }
                float[] s = tap.Take();
                WriteWav("mix_seam.wav", s, channels, rate);
                string line = $"seam: wrapped {wrapped}, band volume {band.volume:F4}, capture RMS {Db(Rms(s, 0, s.Length)):F1} dBFS";
                Debug.Log("[Tavern sound capture] " + line);
                report.AppendLine(line);
                Assert.That(wrapped, Is.True, "the capture runs across the join");
            }
            report.AppendLine($"band_volume_inside={bus * def.Volume * VenueMusicLogic.RoomGain(def):F6}");
            report.AppendLine($"seam_lead_seconds={SeamLeadSeconds}");
            report.AppendLine($"capture_from_beat={CaptureFromBeat}");
            WriteNote("capture_notes.txt", report.ToString());
        }
    }
}
