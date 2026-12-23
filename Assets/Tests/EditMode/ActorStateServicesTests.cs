using System;
using System.Linq;
using System.Reflection;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public partial class ActorStateServicesTests
    {
        private const string Guest = "player.guest";

        [SetUp]
        public void SetUp() => GameServices.Reset();

        [TearDown]
        public void TearDown() => GameServices.Reset();

        private static InteractActor Actor(string key) =>
            new InteractActor(Vector2.zero, Vector2.up, InteractContext.OnFoot, key);

        [Test]
        public void Solo_ExistingInteractionLookupDoesNotInitializePersonalState()
        {
            IActorServices services = new SinglePlayerActorServices();
            Assert.That(services.TryResolve(default, out ActorServices interaction), Is.True);
            Assert.That(interaction.Hands, Is.Null);
            foreach (string name in new[] { "_needs", "_body", "_cleanliness", "_playerStrength" })
                Assert.That(typeof(GameServices).GetField(name, BindingFlags.NonPublic | BindingFlags.Static)
                    .GetValue(null), Is.Null, name + " was initialized by the old lookup");
        }

        [Test]
        public void Solo_StateLookupReadsCurrentServicesAfterReplacementAndReset()
        {
            IActorServices services = new SinglePlayerActorServices();
            var first = new Person();
            Publish(first);
            Assert.That(services.TryResolveState(default, out ActorStateServices a), Is.True);
            AssertSame(a, first.State);
            var second = new Person();
            Publish(second);
            Assert.That(services.TryResolveState(default, out ActorStateServices b), Is.True);
            AssertSame(b, second.State);
            Assert.That(a.Needs, Is.SameAs(first.Needs), "a view is not a mutable global slot");

            GameServices.Reset();
            Assert.That(services.TryResolveState(default, out ActorStateServices reset), Is.True);
            Assert.That(reset.CatchHands, Is.Null);
            Assert.That(reset.Hold, Is.Null);
            Assert.That(reset.Whereabouts, Is.Null);
            Assert.That(reset.Needs, Is.SameAs(GameServices.Needs).And.Not.SameAs(first.Needs));
            Assert.That(reset.Body, Is.SameAs(GameServices.Body).And.Not.SameAs(first.Body));
            Assert.That(reset.Cleanliness, Is.SameAs(GameServices.Cleanliness));
            Assert.That(reset.Strength, Is.SameAs(GameServices.PlayerStrength));
        }

        [TestCase(Guest)]
        [TestCase("PLAYER.LOCAL")]
        [TestCase("player.local ")]
        public void Solo_ExplicitOtherIdentityIsRefusedWithoutInitializingState(string key)
        {
            IActorServices services = new SinglePlayerActorServices();
            Assert.That(services.TryResolveState(Actor(key), out ActorStateServices state), Is.False);
            AssertEmpty(state);
            Assert.That(typeof(GameServices).GetField("_needs", BindingFlags.NonPublic | BindingFlags.Static)
                .GetValue(null), Is.Null);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Solo_DirectAndAddressedActionTracesAreByteEqual(bool sessionLookup)
        {
            var direct = new Person();
            Publish(direct);
            var oldView = new ActorStateServices(GameServices.CatchHands, GameServices.PlayerHold,
                GameServices.Needs, GameServices.Body, GameServices.Cleanliness,
                GameServices.PlayerStrength, GameServices.Whereabouts);
            byte[] expected = Exercise(direct, oldView);

            var addressed = new Person();
            Publish(addressed);
            IActorServices lookup;
            if (sessionLookup)
            {
                var players = new ActorServicesByPlayer(new Purse());
                players.Bind(InteractActor.LocalPlayerKey, null, null, addressed.State);
                lookup = players;
            }
            else lookup = new SinglePlayerActorServices();
            Assert.That(lookup.TryResolveState(default, out ActorStateServices state), Is.True);
            Assert.That(Exercise(addressed, state), Is.EqualTo(expected),
                "all observed values and in-memory personal fields retain their exact bytes");
        }

        [TestCase(2, false)]
        [TestCase(2, true)]
        [TestCase(4, false)]
        [TestCase(4, true)]
        public void Session_EachPlayerActsWithoutChangingAnyOtherPlayer(int count, bool reverseBinding)
        {
            var purse = new Purse();
            var players = new ActorServicesByPlayer(purse);
            var clock = new TestClock();
            var people = Enumerable.Range(0, count).Select(_ => new Person(clock: clock)).ToArray();
            int[] order = Enumerable.Range(0, count).ToArray();
            if (reverseBinding) Array.Reverse(order);
            foreach (int i in order) players.Bind(Key(i), null, null, people[i].State);
            Publish(new Person()); // poisoned solo path: no session operation may touch it
            byte[] soloBefore = Snapshot(GameServices.Needs.Level(NeedKind.Hunger), GameServices.Body.MassKg);

            for (int actor = 0; actor < count; actor++)
            {
                byte[][] before = people.Select(p => p.Bytes()).ToArray();
                Assert.That(players.TryResolveState(Actor(Key(actor)), out ActorStateServices state), Is.True);
                AssertSame(state, people[actor].State);
                Exercise(people[actor], state);
                Assert.That(people[actor].Bytes(), Is.Not.EqualTo(before[actor]), "the action must do work");
                for (int other = 0; other < count; other++)
                    if (other != actor) Assert.That(people[other].Bytes(), Is.EqualTo(before[other]),
                        "player " + actor + " changed player " + other);
                Assert.That(players.TryResolve(Actor(Key(actor)), out ActorServices interaction), Is.True);
                Assert.That(interaction.Purse, Is.SameAs(purse), "the purse remains shared");
            }
            Assert.That(Snapshot(GameServices.Needs.Level(NeedKind.Hunger), GameServices.Body.MassKg),
                Is.EqualTo(soloBefore));
        }

        [Test]
        public void Session_PersonalRegionsStayLiveWhileTheBoatRemainsShared()
        {
            var boat = new BoatPlace();
            var host = new Person(boat);
            var guest = new Person(boat);
            var players = new ActorServicesByPlayer(new Purse());
            players.Bind(InteractActor.LocalPlayerKey, null, null, host.State);
            players.Bind(Guest, null, null, guest.State);
            players.TryResolveState(default, out ActorStateServices h);
            players.TryResolveState(Actor(Guest), out ActorStateServices g);
            byte[] hostBefore = Snapshot(h.Whereabouts.Player);
            guest.Location.Player = new Whereabouts("region.other", new Vector2(-19f, 42f), 270f);
            Assert.That(Snapshot(h.Whereabouts.Player), Is.EqualTo(hostBefore));
            Assert.That(Snapshot(g.Whereabouts.Player), Is.EqualTo(Snapshot(guest.Location.Player)));
            boat.Place = new Whereabouts("region.sea", new Vector2(9f, -3f), 90f);
            Assert.That(Snapshot(h.Whereabouts.Boat), Is.EqualTo(Snapshot(boat.Place)));
            Assert.That(Snapshot(g.Whereabouts.Boat), Is.EqualTo(Snapshot(boat.Place)));
        }

        [Test]
        public void Session_UnbindAndRebindRetainStateOnlyWithItsSuppliedOwner()
        {
            var host = new Person();
            var guest = new Person();
            var players = new ActorServicesByPlayer(new Purse());
            players.Bind(InteractActor.LocalPlayerKey, null, null, host.State);
            players.Bind(Guest, null, null, guest.State);
            Exercise(guest, guest.State);
            byte[] hostBefore = host.Bytes(), guestBefore = guest.Bytes();
            Assert.That(players.Unbind(Guest), Is.True);
            Assert.That(players.TryResolveState(Actor(Guest), out ActorStateServices absent), Is.False);
            AssertEmpty(absent);
            Assert.That(guest.Bytes(), Is.EqualTo(guestBefore), "unbinding is not disposal or a save");
            players.Bind(Guest, null, null, guest.State);
            Assert.That(players.TryResolveState(Actor(Guest), out ActorStateServices returned), Is.True);
            AssertSame(returned, guest.State);
            Assert.That(guest.Bytes(), Is.EqualTo(guestBefore));
            Assert.That(host.Bytes(), Is.EqualTo(hostBefore));
            var replacement = new Person();
            players.Bind(Guest, null, null, replacement.State);
            Assert.That(players.TryResolveState(Actor(Guest), out ActorStateServices fresh), Is.True);
            AssertSame(fresh, replacement.State);
            Assert.That(guest.Bytes(), Is.EqualTo(guestBefore));
            players.Clear();
            Assert.That(players.TryResolveState(default, out ActorStateServices cleared), Is.False);
            AssertEmpty(cleared);
            Assert.That(players.TryResolveState(Actor(Guest), out _), Is.False);
        }

        [Test]
        public void Session_UnknownAndMissingCapabilitiesNeverFallBackToSolo()
        {
            Publish(new Person());
            var players = new ActorServicesByPlayer(new Purse());
            players.Bind(Guest, null, null, new Person().State);
            Assert.That(players.TryResolveState(default, out ActorStateServices unknown), Is.False);
            AssertEmpty(unknown);
            players.Bind(Guest, null, null); // legacy bind replaces the entire prior binding
            Assert.That(players.TryResolveState(Actor(Guest), out ActorStateServices missing), Is.True);
            AssertEmpty(missing);
            Assert.That(players.Unbind(null), Is.False);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        public void Session_AnInvalidBindingCannotOverwriteTheLocalPlayer(string key)
        {
            var players = new ActorServicesByPlayer(new Purse());
            var person = new Person();
            players.Bind(InteractActor.LocalPlayerKey, null, null, person.State);
            Assert.Throws<ArgumentException>(() => players.Bind(key, null, null, new Person().State));
            Assert.That(players.TryResolveState(default, out ActorStateServices state), Is.True);
            AssertSame(state, person.State);
        }

        [Test]
        public void Session_KeysAreOrdinalAndIndependentOfActorPose()
        {
            var players = new ActorServicesByPlayer(new Purse());
            var lower = new Person();
            var upper = new Person();
            players.Bind(Guest, null, null, lower.State);
            players.Bind("PLAYER.GUEST", null, null, upper.State);
            var moved = InteractActor.For(new Vector2(800, -90), Vector2.down, ControlMode.OnDeck, Guest);
            Assert.That(players.TryResolveState(moved, out ActorStateServices a), Is.True);
            AssertSame(a, lower.State);
            Assert.That(players.TryResolveState(Actor("PLAYER.GUEST"), out ActorStateServices b), Is.True);
            AssertSame(b, upper.State);
        }

        [Test]
        public void OlderProvidersRefuseTheNewCapabilityWithoutChangingTheirContract()
        {
            IActorServices old = new OlderProvider();
            Assert.That(old.TryResolve(default, out _), Is.True);
            Assert.That(old.TryResolveState(default, out ActorStateServices state), Is.False);
            AssertEmpty(state);
        }

        [Test]
        public void ExistingRodRowsAlreadyKeepEachPlayersFitForTheSameRod()
        {
            var data = new SaveData();
            const string rod = "tool.test_rod";
            Assert.That(RodFittingRows.Fit(data, InteractActor.LocalPlayerKey, rod, "line.host", "reel.host"), Is.True);
            byte[] host = Snapshot(RodFittingRows.Find(data, InteractActor.LocalPlayerKey, rod));
            Assert.That(RodFittingRows.Fit(data, Guest, rod, "line.guest", "reel.guest"), Is.True);
            Assert.That(data.RodFittings.Count, Is.EqualTo(2));
            Assert.That(RodFittingRows.LineOf(data, Guest, rod), Is.EqualTo("line.guest"));
            Assert.That(RodFittingRows.ReelOf(data, Guest, rod), Is.EqualTo("reel.guest"));
            Assert.That(RodFittingRows.Fit(data, Guest, rod, "", ""), Is.True);
            Assert.That(data.RodFittings.Count, Is.EqualTo(1));
            Assert.That(Snapshot(RodFittingRows.Find(data, InteractActor.LocalPlayerKey, rod)), Is.EqualTo(host));
        }

        private static string Key(int index) => index == 0 ? InteractActor.LocalPlayerKey : "player." + index;

        private static void AssertSame(ActorStateServices actual, ActorStateServices expected)
        {
            Assert.That(actual.CatchHands, Is.SameAs(expected.CatchHands));
            Assert.That(actual.Hold, Is.SameAs(expected.Hold));
            Assert.That(actual.Needs, Is.SameAs(expected.Needs));
            Assert.That(actual.Body, Is.SameAs(expected.Body));
            Assert.That(actual.Cleanliness, Is.SameAs(expected.Cleanliness));
            Assert.That(actual.Strength, Is.SameAs(expected.Strength));
            Assert.That(actual.Whereabouts, Is.SameAs(expected.Whereabouts));
        }

        private static void AssertEmpty(ActorStateServices state) => AssertSame(state, default);

        private sealed class OlderProvider : IActorServices
        {
            public bool TryResolve(in InteractActor actor, out ActorServices services)
            { services = default; return true; }
        }
    }
}
