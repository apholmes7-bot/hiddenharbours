using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.World.EditMode
{
    /// <summary>
    /// The notebook's task watch (<see cref="QuestCompletionWatch"/>): a step going from not done to done in
    /// the same game is said once on the bus (<see cref="QuestStepCompleted"/>); a loaded or new game, a quest
    /// not yet in the book, and a step already done say nothing.
    /// </summary>
    public class QuestCompletionWatchTests
    {
        readonly List<QuestDef> _defs = new();
        readonly List<QuestStepCompleted> _heard = new();
        InMemoryFlagStore _flags;
        object _save;

        [SetUp]
        public void SetUp()
        {
            _flags = new InMemoryFlagStore();
            _save = new object();
            EventBus.Subscribe<QuestStepCompleted>(OnHeard);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<QuestStepCompleted>(OnHeard);
            foreach (var d in _defs) if (d != null) Object.DestroyImmediate(d);
            _defs.Clear();
            _heard.Clear();
        }

        void OnHeard(QuestStepCompleted e) => _heard.Add(e);

        QuestDef Quest(string id, string opensWith, params string[] stepFlags)
        {
            var def = ScriptableObject.CreateInstance<QuestDef>();
            def.Id = id;
            def.OpensWithFlag = opensWith ?? "";
            foreach (string f in stepFlags) def.Steps.Add(new QuestStep { Label = f, Flag = f });
            _defs.Add(def);
            return def;
        }

        [Test]
        public void AStepDone_IsSaidOnce_WithItsQuestAndIndex()
        {
            var watch = new QuestCompletionWatch(new[] { Quest("quest.a", null, "a.one", "a.two") });
            Assert.That(watch.Observe(_flags, _save), Is.EqualTo(0), "the first look only remembers");

            _flags.Set("a.two", true);
            Assert.That(watch.Observe(_flags, _save), Is.EqualTo(1));
            Assert.That(_heard.Count, Is.EqualTo(1));
            Assert.That(_heard[0].QuestId, Is.EqualTo("quest.a"));
            Assert.That(_heard[0].StepIndex, Is.EqualTo(1));
            Assert.That(_heard[0].QuestFinished, Is.False, "one step still to do");

            Assert.That(watch.Observe(_flags, _save), Is.EqualTo(0), "a done step stays quiet");

            _flags.Set("a.one", true);
            watch.Observe(_flags, _save);
            Assert.That(_heard.Count, Is.EqualTo(2));
            Assert.That(_heard[1].StepIndex, Is.EqualTo(0));
            Assert.That(_heard[1].QuestFinished, Is.True, "the last step to do finishes the quest");
        }

        [Test]
        public void StepsAlreadyDone_InALoadedOrNewGame_SayNothing()
        {
            var watch = new QuestCompletionWatch(new[] { Quest("quest.a", null, "a.one", "a.two") });
            watch.Observe(_flags, _save);

            var loaded = new InMemoryFlagStore();
            loaded.Set("a.one", true);
            Assert.That(watch.Observe(loaded, new object()), Is.EqualTo(0), "another save: a first look");
            Assert.That(_heard, Is.Empty);

            Assert.That(watch.Observe(loaded, null), Is.EqualTo(0), "no save: nothing read");
            loaded.Set("a.two", true);
            Assert.That(watch.Observe(loaded, new object()), Is.EqualTo(0), "after no save, a first look again");
            Assert.That(_heard, Is.Empty);
        }

        [Test]
        public void AQuestNotYetInTheBook_SaysNothing_NorWhenItOpensWithTheStepDone()
        {
            var watch = new QuestCompletionWatch(new[] { Quest("quest.b", "b.asked", "b.done") });
            watch.Observe(_flags, _save);

            _flags.Set("b.done", true);
            Assert.That(watch.Observe(_flags, _save), Is.EqualTo(0), "not asked yet: not in the book");

            _flags.Set("b.asked", true);
            Assert.That(watch.Observe(_flags, _save), Is.EqualTo(0), "it opens already done: no news");
            Assert.That(_heard, Is.Empty);
        }

        [Test]
        public void OneFlag_DoneInTwoQuests_IsSaidForEach()
        {
            var watch = new QuestCompletionWatch(new[]
            {
                Quest("quest.a", null, "shared", "a.more"),
                Quest("quest.c", null, "c.first", "shared"),
            });
            watch.Observe(_flags, _save);
            _flags.Set("shared", true);
            Assert.That(watch.Observe(_flags, _save), Is.EqualTo(2), "the stinger's own gap keeps it to one sound");
        }

        [Test]
        public void AStepUndone_AndDoneAgain_IsSaidAgain()
        {
            var watch = new QuestCompletionWatch(new[] { Quest("quest.a", null, "a.one") });
            watch.Observe(_flags, _save);
            _flags.Set("a.one", true);
            watch.Observe(_flags, _save);
            _flags.Set("a.one", false);
            watch.Observe(_flags, _save);
            _flags.Set("a.one", true);
            watch.Observe(_flags, _save);
            Assert.That(_heard.Count, Is.EqualTo(2));
        }

        [Test]
        public void Tick_LooksOnlyEveryCheckSeconds()
        {
            var watch = new QuestCompletionWatch(new[] { Quest("quest.a", null, "a.one") });
            watch.Tick(QuestCompletionWatch.CheckSeconds, _flags, _save);   // the first look
            _flags.Set("a.one", true);

            float under = QuestCompletionWatch.CheckSeconds * 0.4f;
            Assert.That(watch.Tick(under, _flags, _save), Is.EqualTo(0));
            Assert.That(watch.Tick(under, _flags, _save), Is.EqualTo(0));
            Assert.That(_heard, Is.Empty, "not yet a slow tick");
            Assert.That(watch.Tick(under, _flags, _save), Is.EqualTo(1));
        }

        [Test]
        public void NoQuests_OrBrokenOnes_AreHarmless()
        {
            Assert.That(new QuestCompletionWatch(null).Observe(_flags, _save), Is.EqualTo(0));
            var broken = Quest("quest.broken", null);
            broken.Steps = null;
            var watch = new QuestCompletionWatch(new[] { broken, null });
            watch.Observe(_flags, _save);
            Assert.That(watch.Observe(_flags, _save), Is.EqualTo(0));
        }

        [Test]
        public void TheShippedQuests_AreWhatTheBookWatches()
        {
            // The watch is built from the book's own source, so it sees every shipped quest.
            var quests = NotebookContentSource.Quests();
            Assert.That(quests.Count, Is.GreaterThan(0), "a completion concept exists: the quests in the book");
            var watch = new QuestCompletionWatch(quests);
            Assert.That(watch.Observe(new InMemoryFlagStore(), _save), Is.EqualTo(0));
        }
    }
}
