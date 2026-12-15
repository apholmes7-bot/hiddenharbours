using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.Core;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// The dialogue presenter's open / close pair on the bus (<see cref="DialogueOpened"/>,
    /// <see cref="DialogueClosed"/>): one of each per conversation, however it ends, so a listener that
    /// counts them (the score's quiet store mix) can never be left believing a conversation is up.
    /// </summary>
    public class DialogueOpenCloseSignalPlayTests
    {
        readonly List<Object> _spawned = new();
        readonly List<string> _heard = new();
        DialoguePresenter _presenter;
        Transform _speaker;

        static DialogueVoice FastVoice => new DialogueVoice
        {
            CharactersPerSecond = 400f,
            CharactersPerTick = 1,
            PunctuationPauseSeconds = 0f,
            TimbreId = "timbre.test",
        };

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

            EventBus.Subscribe<DialogueOpened>(OnOpened);
            EventBus.Subscribe<DialogueClosed>(OnClosed);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<DialogueOpened>(OnOpened);
            EventBus.Unsubscribe<DialogueClosed>(OnClosed);
            _heard.Clear();
            foreach (Object o in _spawned) if (o != null) Object.Destroy(o);
            _spawned.Clear();
            InteractionGate.Reset();
        }

        void OnOpened(DialogueOpened e) => _heard.Add("open:" + e.SpeakerId);
        void OnClosed(DialogueClosed e) => _heard.Add("close:" + e.SpeakerId);

        GameObject Spawn(string name)
        {
            var go = new GameObject(name);
            _spawned.Add(go);
            return go;
        }

        DialogueRequest Request(string speakerId, params string[] texts)
        {
            var lines = new DialogueLine[texts.Length];
            for (int i = 0; i < texts.Length; i++) lines[i] = new DialogueLine("Somebody", texts[i]);
            return new DialogueRequest(lines, _speaker, new Vector3(0f, 2.1f, 0f), FastVoice, null,
                                       "dialogue.test", speakerId);
        }

        /// <summary>Presses Interact until the conversation is over (fill, then advance, line by line).</summary>
        void TalkToTheEnd()
        {
            for (int i = 0; i < 20 && _presenter.IsShowing; i++) _presenter.Advance();
        }

        [UnityTest]
        public IEnumerator AConversationHeardToItsEnd_OpensOnceAndClosesOnce()
        {
            _presenter.Play(Request("npc.a", "One.", "Two."));
            yield return null;
            Assert.That(_heard, Is.EqualTo(new[] { "open:npc.a" }));

            TalkToTheEnd();
            Assert.That(_presenter.IsShowing, Is.False);
            Assert.That(_heard, Is.EqualTo(new[] { "open:npc.a", "close:npc.a" }));
        }

        [UnityTest]
        public IEnumerator WalkingAway_ClosesIt()
        {
            _presenter.Play(Request("npc.a", "Wait..."));
            yield return null;
            _presenter.Close();
            _presenter.Close();   // a second close is nothing
            Assert.That(_heard, Is.EqualTo(new[] { "open:npc.a", "close:npc.a" }));
        }

        [UnityTest]
        public IEnumerator AConversationChainedOnTheLast_ClosesTheFirstBeforeOpeningTheNext()
        {
            _presenter.Play(Request("npc.a", "First."), () => _presenter.Play(Request("npc.b", "Second.")));
            yield return null;
            TalkToTheEnd();
            Assert.That(_heard, Is.EqualTo(new[] { "open:npc.a", "close:npc.a", "open:npc.b", "close:npc.b" }));
        }

        [UnityTest]
        public IEnumerator APresenterDisabledMidLine_ClosesIt_AndReEnabledOpensItAgain()
        {
            _presenter.Play(Request("npc.a", "Mid-sentence..."));
            yield return null;
            _presenter.enabled = false;
            Assert.That(_heard, Is.EqualTo(new[] { "open:npc.a", "close:npc.a" }));
            _presenter.enabled = true;
            Assert.That(_heard, Is.EqualTo(new[] { "open:npc.a", "close:npc.a", "open:npc.a" }));
            _presenter.Close();
            Assert.That(_heard, Is.EqualTo(new[] { "open:npc.a", "close:npc.a", "open:npc.a", "close:npc.a" }));
        }

        [UnityTest]
        public IEnumerator AnEmptyConversation_SaysNothing()
        {
            _presenter.Play(Request("npc.a"));
            yield return null;
            Assert.That(_heard, Is.Empty, "nothing came up on screen");
        }
    }
}
