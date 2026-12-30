using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>Executable registration policy, not an installed GameServices reset hook.
    /// See docs/testing/fixture-service-registration-contract.md.</summary>
    public sealed class FixtureServiceRestoreContractTests
    {
        enum Ownership { Bootstrap, Scene, Fixture }
        enum Result { Restored, AlreadyRegistered, Ineligible, Expired, Conflict }

        sealed class Registration<T> where T : class
        {
            readonly T _value;
            readonly bool _eligible, _liveAtCapture;
            readonly Func<bool> _ownerLive, _serviceLive;

            public Registration(Ownership ownership, object ownerRoot, IReadOnlyList<object> incomingRoots,
                T value, Func<bool> ownerLive, Func<bool> serviceLive)
            {
                _value = value;
                _ownerLive = ownerLive;
                _serviceLive = serviceLive;
                bool incoming = false;
                foreach (var root in incomingRoots)
                    if (ReferenceEquals(root, ownerRoot)) incoming = true;
                _eligible = ownership == Ownership.Bootstrap && !ReferenceEquals(ownerRoot, null)
                    && incoming && !ReferenceEquals(value, null);
                _liveAtCapture = _eligible && ownerLive() && serviceLive();
            }

            public Result Restore(Func<T> read, Action<T> write)
            {
                if (!_eligible) return Result.Ineligible;
                if (!_liveAtCapture || !_ownerLive() || !_serviceLive()) return Result.Expired;
                T current = read();
                if (ReferenceEquals(current, _value)) return Result.AlreadyRegistered;
                // Unity fake-null is still an occupied slot. Its owning adapter must withdraw it;
                // this policy does not claim someone else's registration by overloaded equality.
                if (!ReferenceEquals(current, null)) return Result.Conflict;
                write(_value);
                return Result.Restored;
            }
        }

        sealed class Host
        {
            public bool Live = true;
        }

        sealed class EqualHost
        {
            public override bool Equals(object other) => other is EqualHost;
            public override int GetHashCode() => 0;
        }

        static Registration<object> Capture(Host host, object service, Ownership ownership = Ownership.Bootstrap)
            => new Registration<object>(ownership, host, new object[] { host }, service,
                () => host.Live, () => true);

        static Result RestoreToEmpty(Registration<object> entry, out object restored)
        {
            object slot = null;
            Result result = entry.Restore(() => slot, value => slot = value);
            restored = slot;
            return result;
        }

        [Test]
        public void LiveIncomingBootstrap_RestoresTheExactRegistrationAfterSlotReset()
        {
            var host = new Host(); var service = new object();
            var entry = Capture(host, service);
            Assert.That(RestoreToEmpty(entry, out object restored), Is.EqualTo(Result.Restored));
            Assert.That(restored, Is.SameAs(service));
        }

        [Test]
        public void RepeatedRestore_DoesNotRegisterTwice()
        {
            var service = new object(); var entry = Capture(new Host(), service);
            object slot = null; int writes = 0;
            Action<object> write = value => { slot = value; writes++; };
            Assert.That(entry.Restore(() => slot, write), Is.EqualTo(Result.Restored));
            Assert.That(entry.Restore(() => slot, write), Is.EqualTo(Result.AlreadyRegistered));
            Assert.That(writes, Is.EqualTo(1));
            Assert.That(slot, Is.SameAs(service));
        }

        [Test]
        public void AReplacementRegistration_IsPreservedAndReportedAsAConflict()
        {
            var replacement = new object(); object slot = replacement;
            var entry = Capture(new Host(), new object());
            Assert.That(entry.Restore(() => slot, value => slot = value), Is.EqualTo(Result.Conflict));
            Assert.That(slot, Is.SameAs(replacement));
        }

        [Test]
        public void DeadOwner_DoesNotReadOrWriteTheSlot()
        {
            var host = new Host(); var entry = Capture(host, new object()); host.Live = false;
            Assert.That(entry.Restore(() => throw new Exception("must not read"),
                value => throw new Exception("must not write")), Is.EqualTo(Result.Expired));
        }

        [Test]
        public void OwnerDeadAtCapture_CannotBecomeEligibleLater()
        {
            var host = new Host { Live = false }; var entry = Capture(host, new object()); host.Live = true;
            Assert.That(RestoreToEmpty(entry, out object restored), Is.EqualTo(Result.Expired));
            Assert.That(restored, Is.Null);
        }

        [Test]
        public void LiveSceneService_IsExcludedEvenOnAnIncomingRoot()
        {
            var entry = Capture(new Host(), new object(), Ownership.Scene);
            Assert.That(RestoreToEmpty(entry, out object restored), Is.EqualTo(Result.Ineligible));
            Assert.That(restored, Is.Null);
        }

        [Test]
        public void FixtureFake_IsExcludedEvenWhileAlive()
        {
            var entry = Capture(new Host(), new object(), Ownership.Fixture);
            Assert.That(RestoreToEmpty(entry, out object restored), Is.EqualTo(Result.Ineligible));
            Assert.That(restored, Is.Null);
        }

        [Test]
        public void BootstrapCreatedAfterCapture_IsExcluded()
        {
            var host = new Host();
            var entry = new Registration<object>(Ownership.Bootstrap, host, new object[] { new Host() },
                new object(), () => true, () => true);
            Assert.That(RestoreToEmpty(entry, out object restored), Is.EqualTo(Result.Ineligible));
            Assert.That(restored, Is.Null);
        }

        [Test]
        public void IncomingMembership_UsesIdentityRatherThanValueEquality()
        {
            var incoming = new EqualHost(); var replacement = new EqualHost();
            Assert.That(incoming.Equals(replacement), Is.True);
            var entry = new Registration<object>(Ownership.Bootstrap, replacement, new object[] { incoming },
                new object(), () => true, () => true);
            Assert.That(RestoreToEmpty(entry, out object restored), Is.EqualTo(Result.Ineligible));
            Assert.That(restored, Is.Null);
        }

        [Test]
        public void MissingRegistration_DoesNotConstructAReplacement()
        {
            var entry = Capture(new Host(), null);
            Assert.That(RestoreToEmpty(entry, out object restored), Is.EqualTo(Result.Ineligible));
            Assert.That(restored, Is.Null);
        }

        [Test]
        public void MissingOwner_CannotUseANullIncomingEntryAsProof()
        {
            var entry = new Registration<object>(Ownership.Bootstrap, null, new object[] { null },
                new object(), () => true, () => true);
            Assert.That(RestoreToEmpty(entry, out object restored), Is.EqualTo(Result.Ineligible));
            Assert.That(restored, Is.Null);
        }

        [Test]
        public void ExpiredService_DoesNotRestoreJustBecauseItsRootSurvives()
        {
            var host = new Host(); bool serviceLive = true;
            var entry = new Registration<object>(Ownership.Bootstrap, host, new object[] { host },
                new object(), () => host.Live, () => serviceLive);
            serviceLive = false;
            Assert.That(RestoreToEmpty(entry, out object restored), Is.EqualTo(Result.Expired));
            Assert.That(restored, Is.Null);
        }

        [Test]
        public void ServiceDeadAtCapture_CannotBeReintroducedByALaterLease()
        {
            var host = new Host(); bool serviceLive = false;
            var entry = new Registration<object>(Ownership.Bootstrap, host, new object[] { host },
                new object(), () => host.Live, () => serviceLive);
            serviceLive = true;
            Assert.That(RestoreToEmpty(entry, out object restored), Is.EqualTo(Result.Expired));
            Assert.That(restored, Is.Null);
        }

        struct RegistrationProbe { }

        [Test]
        public void Restore_PreservesExistingSubscriptionsWithoutReplayingBootstrap()
        {
            int calls = 0; Action<RegistrationProbe> handler = message => calls++;
            var entry = Capture(new Host(), new object());
            EventBus.Subscribe(handler);
            try
            {
                EventBus.Publish(new RegistrationProbe());
                Assert.That(calls, Is.EqualTo(1));
                Assert.That(RestoreToEmpty(entry, out object restored), Is.EqualTo(Result.Restored));
                Assert.That(restored, Is.Not.Null);
                EventBus.Publish(new RegistrationProbe());
                Assert.That(calls, Is.EqualTo(2), "restoration neither clears nor duplicates the subscriber");
            }
            finally { EventBus.Unsubscribe(handler); }
        }

        [Test]
        public void ASecondSlotReset_CanRestoreTheSameStillLiveRegistration()
        {
            var service = new object(); var entry = Capture(new Host(), service);
            object slot = null; int writes = 0;
            Action<object> write = value => { slot = value; writes++; };
            Assert.That(entry.Restore(() => slot, write), Is.EqualTo(Result.Restored));
            slot = null; // a second reset, while the same bootstrap lease is still alive
            Assert.That(entry.Restore(() => slot, write), Is.EqualTo(Result.Restored));
            Assert.That(writes, Is.EqualTo(2));
            Assert.That(slot, Is.SameAs(service));
        }

        sealed class MemorySave : ISaveService
        {
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => false;
            public void SetFlag(string key, bool value) { }
            public void Save() { throw new InvalidOperationException("Registration must not write a save."); }
        }

        [Test, Category("RequiresUnity")]
        public void TypedSaveSlot_RestoresOnlyTheReferenceWithoutWritingASave()
        {
            var previous = GameServices.Save;
            var host = new GameObject("Incoming save host");
            try
            {
                ISaveService service = new MemorySave();
                GameServices.Save = service;
                var entry = new Registration<ISaveService>(Ownership.Bootstrap, host, new object[] { host },
                    GameServices.Save, () => host != null, () => true);
                // Exercise the actual slot without clearing unrelated global state in this fixture.
                GameServices.Save = null;
                Assert.That(entry.Restore(() => GameServices.Save, value => GameServices.Save = value),
                    Is.EqualTo(Result.Restored));
                Assert.That(GameServices.Save, Is.SameAs(service));
            }
            finally
            {
                GameServices.Save = previous;
                Object.DestroyImmediate(host);
            }
        }

        // Native cases pin Unity fake-null at the adapter boundary. The offline runner excludes
        // this category; these are ordinary EditMode tests in Unity, never ignored or Explicit.
        [Test, Category("RequiresUnity")]
        public void DestroyedUnityOwnerBehindObject_IsNotResurrected()
        {
            var host = new GameObject("Registration owner");
            object boxed = host;
            try
            {
                var entry = new Registration<object>(Ownership.Bootstrap, boxed, new[] { boxed },
                    new object(), () => (Object)boxed != null, () => true);
                Object.DestroyImmediate(host);
                Assert.That(ReferenceEquals(boxed, null), Is.False);
                Assert.That(RestoreToEmpty(entry, out object restored), Is.EqualTo(Result.Expired));
                Assert.That(restored, Is.Null);
            }
            finally { if (host != null) Object.DestroyImmediate(host); }
        }

        [Test, Category("RequiresUnity")]
        public void DestroyedServiceComponent_DoesNotReturnOnItsLiveRoot()
        {
            var host = new GameObject("Registration root");
            try
            {
                var service = host.AddComponent<BoxCollider>(); object boxed = service;
                var entry = new Registration<object>(Ownership.Bootstrap, host, new object[] { host },
                    boxed, () => host != null, () => (Object)boxed != null);
                Object.DestroyImmediate(service);
                Assert.That(host != null, Is.True);
                Assert.That(RestoreToEmpty(entry, out object restored), Is.EqualTo(Result.Expired));
                Assert.That(restored, Is.Null);
            }
            finally { Object.DestroyImmediate(host); }
        }

        [Test, Category("RequiresUnity")]
        public void DestroyedReplacement_IsStillAConflictingRegistration()
        {
            var replacement = new GameObject("Stale replacement"); object slot = replacement;
            try
            {
                var entry = Capture(new Host(), new object());
                Object.DestroyImmediate(replacement);
                Assert.That(entry.Restore(() => slot, value => slot = value), Is.EqualTo(Result.Conflict));
                Assert.That(ReferenceEquals(slot, replacement), Is.True);
            }
            finally { if (replacement != null) Object.DestroyImmediate(replacement); }
        }
    }
}
