using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.Audio;

namespace HiddenHarbours.Tests.Audio
{
    /// <summary>
    /// The score's tunes, played through real sources: each place tune, the sea and the title starts, keeps to
    /// the one shared playhead through a change of mix (a tune that restarted would jump away from it), wraps at
    /// its loop end with no gap, and the title stops cleanly when the game is entered. Each run logs its numbers
    /// under "[Score test]". Without a running audio output (the DSP clock never moves) a test is inconclusive.
    /// </summary>
    public class ScoreThemePlayTests
    {
        private const float FastFadeSeconds = 0.2f;
        private const float StartBudgetSeconds = 10f;
        private const float SwitchBudgetSeconds = 12f;
        private const float ClockToleranceSeconds = 0.2f;   // output latency and a frame's slack
        private const float SeekBeforeEndSeconds = 0.3f;
        private const float AfterWrapSeconds = 0.6f;

        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void Clean()
        {
            foreach (var o in _made) if (o != null) Object.Destroy(o);
            _made.Clear();
        }

        private ScoreThemeDef Copy(string id)
        {
            ScoreThemeDef def = null;
            foreach (var d in Resources.LoadAll<ScoreThemeDef>(AudioDirector.ScoreMusicFolder)) if (d.Id == id) def = d;
            Assert.That(def, Is.Not.Null, id);
            var copy = Object.Instantiate(def);   // never write the asset
            copy.FadeInSeconds = FastFadeSeconds;
            copy.FadeOutSeconds = FastFadeSeconds;
            _made.Add(copy);
            return copy;
        }

        private AudioSource[] Sources(int n)
        {
            if (Object.FindAnyObjectByType<AudioListener>() == null)
            {
                var ears = new GameObject("[test listener]");
                ears.AddComponent<AudioListener>();
                _made.Add(ears);
            }
            var go = new GameObject("[test score]");
            _made.Add(go);
            var s = new AudioSource[n];
            for (int i = 0; i < n; i++)
            {
                s[i] = go.AddComponent<AudioSource>();
                s[i].playOnAwake = false;
                s[i].spatialBlend = 0f;
            }
            return s;
        }

        private static IThemeVoice[] Voices(AudioSource[] s)
        {
            var v = new IThemeVoice[s.Length];
            for (int i = 0; i < s.Length; i++) v[i] = new AudioSourceThemeVoice(s[i]);
            return v;
        }

        /// <summary>How far (in seconds, either way round the loop) a source is from the shared playhead.</summary>
        private static double OffClock(AudioSource s, ScoreThemeDef def)
        {
            long clock = RegionThemeLogic.LoopFrame(RegionThemeLogic.AbsoluteFrame(AudioSettings.dspTime, def.SampleRate), def.LoopFrames);
            long d = System.Math.Abs(s.timeSamples - clock);
            d = System.Math.Min(d, def.LoopFrames - d);
            return d / (double)def.SampleRate;
        }

        private int[] _lastSamples = new int[0];

        /// <summary>Every source that is sounding (its position moved since the last look; a voice scheduled for
        /// a coming bar line holds still until then) sits on the shared playhead.</summary>
        private void AssertOnTheClock(AudioSource[] sources, ScoreThemeDef def, string when)
        {
            if (_lastSamples.Length != sources.Length) _lastSamples = new int[sources.Length];
            for (int i = 0; i < sources.Length; i++)
            {
                var s = sources[i];
                int now = s.timeSamples;
                if (s.isPlaying && now != _lastSamples[i] && _lastSamples[i] != 0)
                    Assert.That(OffClock(s, def), Is.LessThan(ClockToleranceSeconds),
                                $"{def.Id} {s.clip?.name} {when}: off the shared playhead (restarted?)");
                _lastSamples[i] = s.isPlaying ? now : 0;
            }
        }

        private static ThemeFrame Frame(ScoreThemeDef def, bool wanted, int state)
            => new ThemeFrame
            {
                Wanted = wanted, State = state, DspNow = AudioSettings.dspTime, DeltaSeconds = Time.unscaledDeltaTime,
                MusicBus = 1f, Volume = def.Volume,
            };

        /// <summary>The loop end: seek just before it and the source carries on from the top.</summary>
        private static IEnumerator WrapsAtTheEnd(AudioSource s, ScoreThemeDef def)
        {
            s.timeSamples = def.LoopFrames - (int)(SeekBeforeEndSeconds * def.SampleRate);
            float until = Time.realtimeSinceStartup + AfterWrapSeconds;
            while (Time.realtimeSinceStartup < until) yield return null;
            Debug.Log($"[Score test] {def.Id} {s.clip.name}: after the join at {s.timeSamples} of {def.LoopFrames}");
            Assert.That(s.isPlaying, Is.True, def.Id + ": still playing past the join");
            Assert.That(s.timeSamples, Is.InRange(1, (int)(AfterWrapSeconds * def.SampleRate)), def.Id + ": wrapped to the top");
        }

        [UnityTest]
        public IEnumerator EachPlaceTune_Starts_ChangesMixOnTheClock_AndLoops(
            [Values("music.home", "music.light_station", "music.general_store")] string id)
        {
            var def = Copy(id);
            var src = Sources(2);
            var player = new RegionThemePlayer(def, new AudioSourceThemeVoice(src[0]), new AudioSourceThemeVoice(src[1]));
            yield return Run(def, src,
                             state => player.Tick(Frame(def, true, state)),
                             () => player.Playing && src[player.ActiveVoice].isPlaying,
                             () => src[player.ActiveVoice],
                             () => player.StateIndex,
                             def.Mixes.Length > 1 ? 1 : -1);
        }

        [UnityTest]
        public IEnumerator TheSea_Starts_CrossesToRoughOnTheClock_AndLoops()
        {
            var def = Copy("music.sea");
            def.BlendSeconds = 1f;
            var src = Sources(def.Mixes.Length);
            var player = new SeaThemePlayer(def, Voices(src));
            float sea = 0.05f;
            yield return Run(def, src,
                             state =>
                             {
                                 if (state > 0) sea = 0.9f;
                                 player.Tick(new SeaThemeFrame { Wanted = true, SeaState01 = sea, DspNow = AudioSettings.dspTime,
                                                                 DeltaSeconds = Time.unscaledDeltaTime, MusicBus = 1f });
                             },
                             () => player.Playing && src[player.Band].isPlaying,
                             () => src[player.Band],
                             () => player.Gain(ScoreThemeLogic.Rough) >= 0.999f ? ScoreThemeLogic.Rough : player.Band == ScoreThemeLogic.Rough ? -2 : player.Band,
                             ScoreThemeLogic.Rough);
        }

        [UnityTest]
        public IEnumerator TheTitle_Starts_Loops_AndStopsCleanlyOnEnteringTheGame()
        {
            var def = Copy("music.title");
            var src = Sources(2);
            var player = new RegionThemePlayer(def, new AudioSourceThemeVoice(src[0]), new AudioSourceThemeVoice(src[1]));
            yield return Run(def, src,
                             state => player.Tick(Frame(def, true, 0)),
                             () => player.Playing && src[player.ActiveVoice].isPlaying,
                             () => src[player.ActiveVoice],
                             () => player.StateIndex,
                             -1);
            if (_inconclusive) yield break;

            float until = Time.realtimeSinceStartup + FastFadeSeconds + 1f;
            while (player.Playing && Time.realtimeSinceStartup < until)
            {
                player.Tick(Frame(def, false, 0));
                yield return null;
            }
            Assert.That(player.Playing, Is.False, "the title stopped");
            Assert.That(src[0].isPlaying || src[1].isPlaying, Is.False, "no voice left running");
        }

        private bool _inconclusive;

        /// <summary>Start, keep to the clock, change mix (when <paramref name="toState"/> is 0 or more), wrap.</summary>
        private IEnumerator Run(ScoreThemeDef def, AudioSource[] src, System.Action<int> tick, System.Func<bool> sounding,
                                System.Func<AudioSource> active, System.Func<int> state, int toState)
        {
            _inconclusive = false;
            double dsp0 = AudioSettings.dspTime;
            float until = Time.realtimeSinceStartup + StartBudgetSeconds;
            // A scheduled source reads as playing before its start time: wait until its position moves.
            int firstSamples = -1;
            while (Time.realtimeSinceStartup < until)
            {
                tick(0);
                yield return null;
                if (!sounding()) continue;
                int now = active().timeSamples;
                if (firstSamples < 0) firstSamples = now;
                else if (now != firstSamples) break;
            }
            if (AudioSettings.dspTime <= dsp0)
            {
                _inconclusive = true;
                Assert.Inconclusive("the DSP clock does not move: no audio output to measure");
            }
            Assert.That(sounding(), Is.True, def.Id + ": started");
            _lastSamples = new int[0];
            for (int i = 0; i < 10; i++) { tick(0); AssertOnTheClock(src, def, "after the start"); yield return null; }
            Debug.Log($"[Score test] {def.Id}: started {active().clip.name} at {active().timeSamples}, " +
                      $"{OffClock(active(), def) * 1000.0:F1} ms off the shared playhead");

            if (toState >= 0)
            {
                until = Time.realtimeSinceStartup + SwitchBudgetSeconds;
                while (state() != toState && Time.realtimeSinceStartup < until)
                {
                    tick(toState);
                    AssertOnTheClock(src, def, "during the change");
                    yield return null;
                }
                Assert.That(state(), Is.EqualTo(toState), def.Id + ": the mix changed");
                for (int i = 0; i < 10; i++) { tick(toState); AssertOnTheClock(src, def, "after the change"); yield return null; }
                Debug.Log($"[Score test] {def.Id}: now {active().clip.name} at {active().timeSamples}, " +
                          $"{OffClock(active(), def) * 1000.0:F1} ms off the shared playhead");
            }
            yield return WrapsAtTheEnd(active(), def);
        }
    }
}
