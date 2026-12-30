using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.Audio;
using HiddenHarbours.Core;

namespace HiddenHarbours.Tests.Audio
{
    /// <summary>
    /// The tavern waltz, played: the loop starts and fades in, its sample position advances, it wraps at the
    /// join with no gap in sample position, the beat clock follows it, outside is quieter than inside, and
    /// it fades out and stops when the venue no longer wants it. A test cannot hear: these are the measurable
    /// halves of "it sounds right". Each run logs its numbers under "[Venue music test]".
    ///
    /// <para>If the machine has no running audio output (the DSP clock never moves) the test is
    /// inconclusive rather than green: nothing about playback could be measured.</para>
    /// </summary>
    public class VenueMusicPlayTests
    {
        private const float FastFadeSeconds = 0.5f;
        private const float StartBudgetSeconds = 10f;
        private const float SeekBeforeEndSeconds = 0.5f;

        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void Clean()
        {
            Time.captureFramerate = 0;
            foreach (var o in _made) if (o != null) Object.Destroy(o);
            _made.Clear();
        }

        private sealed class TestVenue : IMusicVenue
        {
            public string VenueId { get; set; }
            public bool MusicWanted { get; set; }
            public bool ListenerInside { get; set; }
            public Vector2 Position { get; set; }
        }

        private VenueMusicDef WaltzWithFastFades()
        {
            var defs = Resources.LoadAll<VenueMusicDef>(AudioDirector.VenueMusicFolder);
            Assert.That(defs, Is.Not.Empty);
            VenueMusicDef def = null;
            foreach (var d in defs) if (d.Id == "music.tavern_waltz") def = d;
            Assert.That(def, Is.Not.Null, "music.tavern_waltz");
            var copy = Object.Instantiate(def);   // never write the asset
            copy.FadeInSeconds = FastFadeSeconds;
            copy.FadeOutSeconds = FastFadeSeconds;
            _made.Add(copy);
            return copy;
        }

        private (VenueMusicPlayer player, AudioSource source) Build(VenueMusicDef def)
        {
            if (Object.FindAnyObjectByType<AudioListener>() == null)
            {
                var ears = new GameObject("[test listener]");
                ears.AddComponent<AudioListener>();
                _made.Add(ears);
            }
            var go = new GameObject("[test venue music]");
            _made.Add(go);
            var src = go.AddComponent<AudioSource>();
            src.spatialBlend = 0f;
            var filter = go.AddComponent<AudioLowPassFilter>();
            return (new VenueMusicPlayer(def, src, filter), src);
        }

        private static float ListenerRms(float[] buffer)
        {
            AudioListener.GetOutputData(buffer, 0);
            double sum = 0;
            for (int i = 0; i < buffer.Length; i++) sum += buffer[i] * buffer[i];
            return (float)System.Math.Sqrt(sum / buffer.Length);
        }

        // The mixer advances independently, including while NUnit formats a message or a frame yields.
        // Bracket the live tick with source reads, then check its beat against that exact observation.
        private static void AssertLiveBeat(VenueMusicPlayer player, AudioSource src, TestVenue venue, VenueMusicDef def)
        {
            int before = src.timeSamples;
            player.Tick(venue, Vector2.zero, 0f, 0f, 1f);
            double sample = player.Clock.SamplePosition;
            int after = src.timeSamples;
            Assert.That(sample, Is.InRange((double)before, (double)after), "the clock reads the live source");
            double expectBeat = sample / def.Loop.samples * def.LoopBeats;
            Assert.That(player.Clock.Beat, Is.EqualTo(expectBeat).Within(0.05), "the clock reads the source");
        }

        [UnityTest]
        public IEnumerator TheWaltz_Loops_TheClockTracksIt_AndOutsideIsQuieter()
        {
            var def = WaltzWithFastFades();
            var (player, src) = Build(def);
            var venue = new TestVenue { VenueId = def.VenueId, MusicWanted = true, ListenerInside = true, Position = Vector2.zero };
            int loopSamples = def.Loop.samples;
            int rate = def.Loop.frequency;
            Debug.Log($"[Venue music test] clip {def.Loop.samples} samples at {rate} Hz, {def.Loop.channels} ch, " +
                      $"load type {def.Loop.loadType}; output {AudioSettings.outputSampleRate} Hz");

            // 1. It starts, fades in, and the source's position moves.
            double dsp0 = AudioSettings.dspTime;
            float waited = 0f;
            while (waited < StartBudgetSeconds && (src.timeSamples == 0 || player.Fade < 1f || player.Inside < 1f))
            {
                player.Tick(venue, Vector2.zero, WallFrame.DeltaSeconds, 0f, 1f);
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            if (AudioSettings.dspTime - dsp0 <= 0.0)
                Assert.Inconclusive("the DSP clock did not move: no audio output on this machine, playback cannot be measured");
            Assert.That(src.isPlaying, Is.True, "the loop is playing");
            Assert.That(src.loop, Is.True);
            Assert.That(src.timeSamples, Is.GreaterThan(0), "its sample position advances");
            Assert.That(player.Fade, Is.EqualTo(1f), "faded in");
            Assert.That(src.volume, Is.EqualTo(def.Volume * VenueMusicLogic.RoomGain(def)).Within(1e-4f),
                "inside: full presence at the def's level less its room trim");
            Assert.That(player.Clock.Playing, Is.True);
            AssertLiveBeat(player, src, venue, def);

            // 2. Levels in the mix: inside, then outside by the walls (quieter, low-passed).
            var buffer = new float[2048];
            float insideRms = 0f;
            for (int i = 0; i < 20; i++)
            {
                player.Tick(venue, Vector2.zero, WallFrame.DeltaSeconds, 0f, 1f);
                insideRms = Mathf.Max(insideRms, ListenerRms(buffer));
                yield return null;
            }
            venue.ListenerInside = false;
            float t = 0f;
            while (t < def.InsideBlendSeconds + 0.2f)
            {
                player.Tick(venue, Vector2.zero, WallFrame.DeltaSeconds, 0f, 1f);
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            float outsideRms = 0f;
            for (int i = 0; i < 20; i++)
            {
                player.Tick(venue, Vector2.zero, WallFrame.DeltaSeconds, 0f, 1f);
                outsideRms = Mathf.Max(outsideRms, ListenerRms(buffer));
                yield return null;
            }
            var filter = src.GetComponent<AudioLowPassFilter>();
            Debug.Log($"[Venue music test] listener RMS inside {insideRms:F4}, outside {outsideRms:F4}; " +
                      $"source volume outside {src.volume:F3}; cutoff outside {filter.cutoffFrequency:F0} Hz, filter on {filter.enabled}");
            Assert.That(src.volume, Is.EqualTo(def.Volume * def.OutsideGain).Within(1e-3f), "by the walls: the outside level");
            Assert.That(filter.enabled, Is.True);
            Assert.That(filter.cutoffFrequency, Is.EqualTo(def.OutsideCutoffHz).Within(1f), "muffled through the walls");
            // Back inside, long after the start, the filter switched off: the room must be the loudest.
            venue.ListenerInside = true;
            t = 0f;
            while (t < def.InsideBlendSeconds + 0.3f)
            {
                player.Tick(venue, Vector2.zero, WallFrame.DeltaSeconds, 0f, 1f);
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            float backInsideRms = 0f, sourceRms = 0f;
            var srcBuffer = new float[2048];
            for (int i = 0; i < 30; i++)
            {
                player.Tick(venue, Vector2.zero, WallFrame.DeltaSeconds, 0f, 1f);
                backInsideRms = Mathf.Max(backInsideRms, ListenerRms(buffer));
                src.GetOutputData(srcBuffer, 0);
                double s2 = 0; for (int k = 0; k < srcBuffer.Length; k++) s2 += srcBuffer[k] * srcBuffer[k];
                sourceRms = Mathf.Max(sourceRms, (float)System.Math.Sqrt(s2 / srcBuffer.Length));
                yield return null;
            }
            Debug.Log($"[Venue music test] back inside: listener RMS {backInsideRms:F4}, source RMS {sourceRms:F4}, " +
                      $"volume {src.volume:F3}, filter on {filter.enabled}, inside {player.Inside:F2}");
            Assert.That(filter.enabled, Is.False, "wide open in the room: the filter is switched off");
            Assert.That(backInsideRms, Is.GreaterThan(0f), "the room is not silent with the filter switched off");
            Assert.That(outsideRms, Is.LessThan(backInsideRms), "quieter outside than in the room");

            // 3. The join: seek just short of the end and play across it.
            venue.ListenerInside = true;
            src.timeSamples = loopSamples - (int)(SeekBeforeEndSeconds * rate);
            yield return null;
            player.Tick(venue, Vector2.zero, WallFrame.DeltaSeconds, 0f, 1f);
            long passesBefore = player.Clock.Passes;
            int startSample = src.timeSamples;
            double dspStart = AudioSettings.dspTime;
            int lastSample = startSample;
            long advanced = 0;
            bool wrapped = false;
            float elapsed = 0f;
            while (elapsed < SeekBeforeEndSeconds + 1f)
            {
                yield return null;
                elapsed += Time.unscaledDeltaTime;
                player.Tick(venue, Vector2.zero, WallFrame.DeltaSeconds, 0f, 1f);
                int now = src.timeSamples;
                if (now < lastSample) { wrapped = true; advanced += loopSamples - lastSample + now; }
                else advanced += now - lastSample;
                lastSample = now;
            }
            double dspSeconds = AudioSettings.dspTime - dspStart;
            double sampleSeconds = (double)advanced / rate;
            Debug.Log($"[Venue music test] across the join: source advanced {sampleSeconds:F4} s, DSP clock {dspSeconds:F4} s, " +
                      $"wrapped {wrapped}, clock passes {player.Clock.Passes - passesBefore}, beat now {player.Clock.Beat:F3}");
            Assert.That(wrapped, Is.True, "the loop wrapped");
            Assert.That(player.Clock.Passes - passesBefore, Is.EqualTo(1), "the clock counted the pass");
            Assert.That(sampleSeconds, Is.EqualTo(dspSeconds).Within(0.1),
                "the source's position ran at the DSP clock's pace straight through the join: no gap, no skip");
            AssertLiveBeat(player, src, venue, def);

            // 4. Closed: it fades out and stops.
            venue.MusicWanted = false;
            float closing = 0f;
            while (closing < FastFadeSeconds + 1f && player.Started)
            {
                player.Tick(venue, Vector2.zero, WallFrame.DeltaSeconds, 0f, 1f);
                closing += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.That(player.Started, Is.False, "stopped after its fade");
            Assert.That(src.isPlaying, Is.False);
            Assert.That(player.Clock.Playing, Is.False);
        }

        [UnityTest]
        public IEnumerator UnderACapture_TheClockFollowsTheFrames_AndTheSourceIsMeasured()
        {
            var def = WaltzWithFastFades();
            var (player, src) = Build(def);
            var venue = new TestVenue { VenueId = def.VenueId, MusicWanted = true, ListenerInside = true, Position = Vector2.zero };
            int rate = def.Loop.frequency;
            double dsp0 = AudioSettings.dspTime;
            float waited = 0f;
            while (waited < StartBudgetSeconds && src.timeSamples == 0)
            {
                player.Tick(venue, Vector2.zero, WallFrame.DeltaSeconds, 0f, 1f);
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            if (AudioSettings.dspTime - dsp0 <= 0.0)
                Assert.Inconclusive("the DSP clock did not move: no audio output on this machine");

            // A capture at 30 fps where every frame takes about 100 ms of real time (a slow render).
            const int fps = 30;
            const int frames = 30;
            Time.captureFramerate = fps;
            yield return null;
            double beat0 = player.Clock.BeatsSinceStart;
            int sample0 = src.timeSamples;
            double dspStart = AudioSettings.dspTime;
            float wallSum = 0f;
            for (int i = 0; i < frames; i++)
            {
                System.Threading.Thread.Sleep(100);
                wallSum += WallFrame.DeltaSeconds;
                player.Tick(venue, Vector2.zero, WallFrame.DeltaSeconds, Time.captureDeltaTime, 1f);
                yield return null;
            }
            double clockBeats = player.Clock.BeatsSinceStart - beat0;
            double capturedSeconds = frames / (double)fps;
            int sample1 = src.timeSamples;
            double sourceSeconds = (sample1 >= sample0 ? sample1 - sample0 : sample1 + def.Loop.samples - sample0) / (double)rate;
            double dspSeconds = AudioSettings.dspTime - dspStart;
            Time.captureFramerate = 0;
            Debug.Log($"[Venue music test] capture at {fps} fps for {frames} frames: captured {capturedSeconds:F3} s, " +
                      $"WallFrame summed {wallSum:F3} s, clock advanced {clockBeats:F3} beats ({clockBeats * MusicClockMath.SecondsPerBeat(def.Bpm):F3} s), " +
                      $"audio source advanced {sourceSeconds:F3} s, DSP clock {dspSeconds:F3} s, captured flag {player.Clock.Captured}");
            Assert.That(player.Clock.Captured, Is.True);
            Assert.That(wallSum, Is.EqualTo(capturedSeconds).Within(0.01), "fades step by the captured frame");
            Assert.That(clockBeats * MusicClockMath.SecondsPerBeat(def.Bpm), Is.EqualTo(capturedSeconds).Within(0.01),
                "the clock advances with the captured frames, so the animations match the video");
        }
    }
}
