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

        /// <summary>Every source that is heard (it has a level, and its position moved since the last look; a voice
        /// scheduled for a coming bar line is silent until then, and may be moved to a later one) sits on the
        /// shared playhead.</summary>
        private void AssertOnTheClock(AudioSource[] sources, ScoreThemeDef def, string when)
        {
            if (_lastSamples.Length != sources.Length) _lastSamples = new int[sources.Length];
            for (int i = 0; i < sources.Length; i++)
            {
                var s = sources[i];
                int now = s.timeSamples;
                if (s.isPlaying && s.volume > HeardVolume && now != _lastSamples[i] && _lastSamples[i] != 0)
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

        // ---- a frame longer than the lead ---------------------------------------------------------------

        private const int LongFrameMs = 600;        // well past the quarter second a start is scheduled ahead
        private const int PastTheBarMs = 400;       // a frame that ends this long after a bar line
        private const float ListenSeconds = 1.5f;
        private const float HeardVolume = 0.01f;
        private const float ShortStep = 1f / 60f;   // a player told its frames are short keeps its lead short, and misses again

        /// <summary>Plays frames for <paramref name="seconds"/>; in each, whatever is heard sits on the clock.
        /// A tune that comes in at full has its level before its start time (<paramref name="startsAt"/>), and its waiting
        /// position moves when the start is scheduled again: it is heard, and judged, from that time on.</summary>
        private IEnumerator Listen(AudioSource[] src, ScoreThemeDef def, System.Action tick, float seconds, string when,
                                   System.Func<bool> done = null, System.Func<double> startsAt = null)
        {
            int heard = 0;
            double worst = 0;
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until && (done == null || !done()))
            {
                tick();
                if (_lastSamples.Length != src.Length) _lastSamples = new int[src.Length];
                for (int i = 0; i < src.Length; i++)
                {
                    int now = src[i].timeSamples;
                    bool begun = startsAt == null || AudioSettings.dspTime >= startsAt();
                    if (begun && src[i].isPlaying && src[i].volume > HeardVolume && _lastSamples[i] != 0 && now != _lastSamples[i])
                    {
                        heard++;
                        worst = System.Math.Max(worst, OffClock(src[i], def));
                        Assert.That(worst, Is.LessThan(ClockToleranceSeconds), $"{def.Id} {src[i].clip.name} {when}: off the shared playhead");
                    }
                    _lastSamples[i] = src[i].isPlaying ? now : 0;
                }
                yield return null;
            }
            Debug.Log($"[Score test] {def.Id} {when}: heard in {heard} looks, at most {worst * 1000.0:F1} ms off the shared playhead");
            Assert.That(heard, Is.GreaterThan(0), def.Id + " " + when + ": heard");
        }

        private static IEnumerator NeedsAnAudioOutput()
        {
            double dsp0 = AudioSettings.dspTime;
            float until = Time.realtimeSinceStartup + 1f;
            while (AudioSettings.dspTime <= dsp0 && Time.realtimeSinceStartup < until) yield return null;
            if (AudioSettings.dspTime <= dsp0) Assert.Inconclusive("the DSP clock does not move: no audio output to measure");
        }

        /// <summary>A frame that lasts until well after an audio-clock time.</summary>
        private static void LongFramePast(double dsp)
            => System.Threading.Thread.Sleep((int)(System.Math.Max(0.0, dsp - AudioSettings.dspTime) * 1000.0) + PastTheBarMs);

        [UnityTest]
        public IEnumerator ATune_WhoseStartOrChangeALongFrameMisses_IsHeardOnTheClockAllTheSame(
            [Values("music.home", "music.light_station", "music.general_store", "music.title")] string id)
        {
            var def = Copy(id);
            var src = Sources(2);
            yield return NeedsAnAudioOutput();
            _lastSamples = new int[0];
            var player = new RegionThemePlayer(def, new AudioSourceThemeVoice(src[0]), new AudioSourceThemeVoice(src[1]));
            player.Tick(Frame(def, true, 0));
            System.Threading.Thread.Sleep(LongFrameMs);
            yield return null;
            yield return Listen(src, def, () => player.Tick(Frame(def, true, 0)), LongFrameMs / 1000f + ListenSeconds, "after a missed start");
            if (def.Mixes.Length < 2) yield break;

            float full = src[0].volume;
            player.Tick(Frame(def, true, 1));
            Assert.That(player.Switching, Is.True);
            double missed = player.SwitchDsp;
            LongFramePast(missed);
            yield return null;
            yield return Listen(src, def, () =>
            {
                player.Tick(Frame(def, true, 1));
                if (player.Switching && AudioSettings.dspTime < player.SwitchDsp)
                    Assert.That(src[0].isPlaying && src[0].volume > full * 0.9f, Is.True, def.Id + ": the old mix plays on to the bar line");
            }, SwitchBudgetSeconds, "over a missed change of mix", () => player.StateIndex == 1);
            Assert.That(player.StateIndex, Is.EqualTo(1), def.Id + ": the mix changed");
            Assert.That(player.SwitchDsp, Is.GreaterThan(missed), def.Id + ": on a later bar line");
            yield return Listen(src, def, () => player.Tick(Frame(def, true, 1)), 0.5f, "after a missed change of mix");
        }

        [UnityTest]
        public IEnumerator TheSea_WhoseStartOrCrossingALongFrameMisses_IsHeardOnTheClockAllTheSame()
        {
            var def = Copy("music.sea");
            def.BlendSeconds = 0.5f;
            var src = Sources(def.Mixes.Length);
            yield return NeedsAnAudioOutput();
            _lastSamples = new int[0];
            var player = new SeaThemePlayer(def, Voices(src));
            void Tick(float sea) => player.Tick(new SeaThemeFrame { Wanted = true, SeaState01 = sea, DspNow = AudioSettings.dspTime,
                                                                    DeltaSeconds = Time.unscaledDeltaTime, MusicBus = 1f });
            Tick(0.05f);
            System.Threading.Thread.Sleep(LongFrameMs);
            yield return null;
            yield return Listen(src, def, () => Tick(0.05f), LongFrameMs / 1000f + ListenSeconds, "after a missed start");

            Tick(0.9f);
            System.Threading.Thread.Sleep(LongFrameMs);
            yield return null;
            yield return Listen(src, def, () => Tick(0.9f), LongFrameMs / 1000f + ListenSeconds, "over a missed crossing");
            Assert.That(player.Gain(ScoreThemeLogic.Rough), Is.GreaterThan(0.99f), "the rough mix came in");
        }

        [UnityTest]
        public IEnumerator AStart_MissedThreeTimesRunning_IsHeardOnTheClockAllTheSame([Values("music.light_station", "music.sea")] string id)
        {
            var def = Copy(id);
            var src = Sources(id == "music.sea" ? def.Mixes.Length : 2);
            yield return NeedsAnAudioOutput();
            _lastSamples = new int[0];
            var sea = id == "music.sea" ? new SeaThemePlayer(def, Voices(src)) : null;
            var place = sea == null ? new RegionThemePlayer(def, new AudioSourceThemeVoice(src[0]), new AudioSourceThemeVoice(src[1])) : null;
            double Entry() => sea != null ? sea.EntryDsp : place.EntryDsp;
            void Tick()
            {
                if (sea != null)
                    sea.Tick(new SeaThemeFrame { Wanted = true, SeaState01 = 0.05f, DspNow = AudioSettings.dspTime, DeltaSeconds = ShortStep, MusicBus = 1f });
                else
                {
                    var frame = Frame(def, true, 0);
                    frame.DeltaSeconds = ShortStep;
                    place.Tick(frame);
                }
            }
            double missed = 0;
            for (int i = 0; i < 3; i++)
            {
                Tick();
                Assert.That(Entry(), Is.GreaterThan(missed), "scheduled again");
                missed = Entry();
                LongFramePast(missed);
                yield return null;
            }
            yield return Listen(src, def, Tick, ListenSeconds, "after three missed starts");
            Assert.That(Entry(), Is.GreaterThan(missed), "scheduled again");
        }

        [UnityTest]
        public IEnumerator AHandOver_ALongFrameMisses_WaitsForALaterBar_WithNoGap([Values(1, 2, 3)] int misses)
        {
            var home = Copy("music.home");
            var light = Copy("music.light_station");
            var was = Sources(2);
            var comes = Sources(2);
            yield return NeedsAnAudioOutput();
            _lastSamples = new int[0];
            var outgoing = new RegionThemePlayer(home, new AudioSourceThemeVoice(was[0]), new AudioSourceThemeVoice(was[1]));
            var incoming = new RegionThemePlayer(light, new AudioSourceThemeVoice(comes[0]), new AudioSourceThemeVoice(comes[1]));
            yield return Listen(was, home, () => outgoing.Tick(Frame(home, true, 0)), ListenSeconds, "before the hand-over");
            float full = was[0].volume;

            double hold = 0;
            void Both(bool first)
            {
                var frame = Frame(light, true, 0);
                frame.DeltaSeconds = ShortStep;
                if (first) frame.HandOver = new ThemeHandOver { EnterAtBar = true, EnterAtFull = true };
                bool playing = incoming.Playing;
                incoming.Tick(frame);
                hold = ScoreThemeLogic.HandOverHold(hold, first, playing, incoming.Playing, incoming.EntryDsp);
                frame = Frame(home, false, 0);
                frame.HandOver = new ThemeHandOver { HoldUntilDsp = hold, ReleaseSeconds = light.HandOverReleaseSeconds };
                outgoing.Tick(frame);
            }
            Both(true);
            double missed = hold;
            for (int i = 1; i < misses; i++)
            {
                LongFramePast(missed);
                yield return null;
                Both(false);
                Assert.That(hold, Is.GreaterThan(missed), "a later bar line");
                Assert.That(was[0].isPlaying && was[0].volume > full * 0.9f, Is.True, "the tune giving way plays on to the bar line");
                missed = hold;
            }
            LongFramePast(missed);
            yield return null;
            _lastSamples = new int[0];
            yield return Listen(comes, light, () =>
            {
                Both(false);
                if (AudioSettings.dspTime < hold)
                    Assert.That(was[0].isPlaying && was[0].volume > full * 0.9f, Is.True, "the tune giving way plays on to the bar line");
            }, SwitchBudgetSeconds, "taking over", () => AudioSettings.dspTime > hold + 1.0, () => incoming.EntryDsp);
            Assert.That(hold, Is.GreaterThan(missed), "a later bar line");
            Assert.That(outgoing.Playing, Is.False, "the tune giving way is gone");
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
