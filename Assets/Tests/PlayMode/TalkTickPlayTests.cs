using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>Talk is heard as the bubble fills, and stops when it does.</b> A real <see cref="DialoguePresenter"/>
    /// fills a line at the shipped cadence; the self-installed audio director's talk voices
    /// (<c>Audio.TalkTickPlayer</c>, found by name: this assembly does not reference Audio) must sound while
    /// it fills, and nothing may sound once the line is skipped to its end or the conversation closes.
    ///
    /// <para>Headless-safe: a voice "sounds" while it plays OR while the player holds its level up, which is
    /// what a machine with no audio device still shows (the gull tests' rule).</para>
    /// </summary>
    public class TalkTickPlayTests
    {
        const string TalkVoicePrefix = "TalkTick ";

        readonly List<Object> _spawned = new();
        DialoguePresenter _presenter;
        Transform _speaker;
        int _ticks;

        [SetUp]
        public void SetUp()
        {
            Spawn("AudioListener").AddComponent<AudioListener>();
            InteractionGate.Reset();

            var camGo = Spawn("TestCamera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.transform.position = new Vector3(0f, 0f, -10f);

            _speaker = Spawn("Speaker").transform;
            _presenter = Spawn("DialoguePresenter").AddComponent<DialoguePresenter>();
            EventBus.Subscribe<DialogueTypewriterTick>(OnTick);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<DialogueTypewriterTick>(OnTick);
            if (_presenter != null && _presenter.IsShowing) _presenter.Close();
            foreach (Object o in _spawned) if (o != null) Object.Destroy(o);
            _spawned.Clear();
            InteractionGate.Reset();
        }

        void OnTick(DialogueTypewriterTick t) => _ticks++;

        GameObject Spawn(string name)
        {
            var go = new GameObject(name);
            _spawned.Add(go);
            return go;
        }

        DialogueRequest Request(string text)
            => new DialogueRequest(new[] { new DialogueLine("Aunt Ginny", text) }, _speaker,
                                   new Vector3(0f, 2.1f, 0f), DialogueVoice.Default, null,
                                   "dialogue.test", "npc.aunt_ginny");

        static List<AudioSource> TalkVoices()
        {
            var voices = new List<AudioSource>();
            foreach (AudioSource s in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include))
                if (s != null && s.gameObject.name.StartsWith(TalkVoicePrefix, StringComparison.Ordinal)) voices.Add(s);
            return voices;
        }

        static bool AnySounding(List<AudioSource> voices)
        {
            foreach (AudioSource v in voices)
                if (v != null && (v.isPlaying || v.volume > 0f)) return true;
            return false;
        }

        /// <summary>Waits up to <paramref name="seconds"/> of real time; true if a talk voice sounded.</summary>
        static IEnumerator Listen(List<AudioSource> voices, float seconds, bool[] heard)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end)
            {
                if (AnySounding(voices)) heard[0] = true;
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator AFillingBubble_PlaysTicks_AndASkippedOrFinishedLineStopsThem()
        {
            List<AudioSource> voices = TalkVoices();
            Assert.Greater(voices.Count, 0, "no AudioSource named \"" + TalkVoicePrefix + "*\": the director built no " +
                                            "talk voices, or they were renamed");

            // A long line at the shipped 42 characters a second: it is still filling after half a second.
            const string text = "Morning, love. The tide's turning early today, so mind the wharf steps and " +
                                "keep the dory off the ladder, there's a swell coming in under the fog.";
            _presenter.Play(Request(text));
            var heard = new bool[1];
            yield return Listen(voices, 0.5f, heard);
            Assert.That(_ticks, Is.GreaterThan(0), "the bubble published its typewriter ticks");
            Assert.That(heard[0], Is.True, "a filling bubble is heard");
            Assert.That(_presenter.IsFilling, Is.True, "the line is still filling (the case is not a race)");

            // Skip to the end of the line: the press that completes it.
            _presenter.Advance();
            Assert.That(_presenter.IsFilling, Is.False);
            yield return Listen(voices, 0.25f, new bool[1]);          // the last tick runs out (0.12 s at most)
            var afterSkip = new bool[1];
            yield return Listen(voices, 0.75f, afterSkip);
            Assert.That(afterSkip[0], Is.False, "a skipped line stops ticking");

            // A second line, closed mid-fill: the conversation's ticks stop at once.
            _presenter.Close();
            _presenter.Play(Request(text));
            var second = new bool[1];
            yield return Listen(voices, 0.4f, second);
            Assert.That(second[0], Is.True, "the next line is heard from its start");
            _presenter.Close();
            yield return null;
            var afterClose = new bool[1];
            yield return Listen(voices, 0.6f, afterClose);
            Assert.That(afterClose[0], Is.False, "a closed conversation stops ticking");
        }
    }
}
