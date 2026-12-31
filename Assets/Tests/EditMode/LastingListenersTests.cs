using HiddenHarbours.Core;
using HiddenHarbours.Tests.Support;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>A test that empties a channel gives it back as it found it.</summary>
    public class LastingListenersTests
    {
        private readonly struct Rung { }

        private sealed class Bell : ScriptableObject
        {
            public static int Heard;
            public void Hear(Rung _) => Heard++;
        }

        [TearDown]
        public void TearDown() => EventBus.Clear<Rung>();

        [Test]
        public void TakenAndPutBack_TheLastingOneHearsOnce_TheTestsOwnAndTheDestroyedDoNot()
        {
            int lasting = 0, own = 0;
            Bell.Heard = 0;
            var bell = ScriptableObject.CreateInstance<Bell>();
            EventBus.Subscribe<Rung>(_ => lasting++);
            EventBus.Subscribe<Rung>(bell.Hear);

            LastingListeners kept = new LastingListeners().Take<Rung>();
            Assert.IsFalse(EventBus.HasSubscribers<Rung>(), "the channel is quiet for the test");
            EventBus.Subscribe<Rung>(_ => own++);
            UnityEngine.Object.DestroyImmediate(bell);
            kept.PutBack();
            EventBus.Publish(new Rung());

            Assert.AreEqual((1, 0, 0), (lasting, own, Bell.Heard));
        }

        [Test]
        public void Kept_TheLastingOneHearsAllTheWhile_AndOnlyOnceAfter()
        {
            int lasting = 0, own = 0;
            EventBus.Subscribe<Rung>(_ => lasting++);

            LastingListeners kept = new LastingListeners().Keep<Rung>();
            EventBus.Subscribe<Rung>(_ => own++);
            EventBus.Publish(new Rung());
            kept.PutBack();
            EventBus.Publish(new Rung());

            Assert.AreEqual((2, 1), (lasting, own));
        }
    }
}
