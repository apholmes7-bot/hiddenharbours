using System;
using System.Collections.Generic;
using System.Reflection;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public sealed class ActorHeldRodTests
    {
        private const string Local = InteractActor.LocalPlayerKey;
        private const string Guest = "player.guest";

        [Test]
        public void SoloAddressingMatchesTheDirectHeldRodBits()
        {
            ICarrier before = GameServices.Hands;
            try
            {
                var hands = new Hands { Carried = new Rod(31f) };
                GameServices.Hands = hands;
                var book = new Fittings();
                Assert.That(RodFit.TryReadHeld(hands, book.For(Local), out var direct), Is.True);
                Assert.That(ActorHeldRod.TryRead(new SinglePlayerActorServices(), Local, book, out var addressed), Is.True);
                AssertBits(direct, addressed);
                Assert.That(book.Keys, Is.EqualTo(new[] { Local, Local }));
            }
            finally { GameServices.Hands = before; }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TwoPlayersReadTheirOwnHandsAndFittingEntries(bool guestFirst)
        {
            var actors = new ActorServicesByPlayer(new Purse());
            var hostRod = new Rod(17f);
            var guestRod = new Rod(29f);
            actors.Bind(Local, new Hands { Carried = hostRod }, null);
            actors.Bind(Guest, new Hands { Carried = guestRod }, null);
            var book = new Fittings();
            string[] order = guestFirst ? new[] { Guest, Local } : new[] { Local, Guest };
            foreach (string key in order)
            {
                Assert.That(ActorHeldRod.TryRead(actors, key, book, out var profile), Is.True);
                AssertBits(key == Local ? hostRod.RodFishing : guestRod.RodFishing, profile);
            }
            Assert.That(book.Keys, Is.EqualTo(order));
        }

        [Test]
        public void RebindingAndChangingWhatIsHeldAreReadOnTheNextCast()
        {
            var actors = new ActorServicesByPlayer(new Purse());
            var hands = new Hands { Carried = new Rod(17f) };
            var book = new Fittings();
            actors.Bind(Guest, hands, null);
            Assert.That(ActorHeldRod.TryRead(actors, Guest, book, out var first), Is.True);
            var next = new Rod(23f);
            hands.Carried = next;
            Assert.That(ActorHeldRod.TryRead(actors, Guest, book, out var second), Is.True);
            AssertBits(next.RodFishing, second);
            var returned = new Rod(37f);
            actors.Bind(Guest, new Hands { Carried = returned }, null);
            Assert.That(ActorHeldRod.TryRead(actors, Guest, book, out var third), Is.True);
            AssertBits(returned.RodFishing, third);
            Assert.That(first.CastMetres, Is.EqualTo(17f), "The captured profile is still a value.");
            Assert.That(actors.Unbind(Guest), Is.True);
            Assert.That(ActorHeldRod.TryRead(actors, Guest, book, out _), Is.False);
            Assert.That(book.Keys.Count, Is.EqualTo(3));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        [TestCase("player.unknown")]
        [TestCase("PLAYER.LOCAL")]
        public void UnresolvedIdentityCannotReadAnotherPlayersHandsOrCreateFittings(string key)
        {
            var actors = new ActorServicesByPlayer(new Purse());
            actors.Bind(Local, new Hands { Carried = new Rod(43f) }, null);
            var book = new Fittings();
            Assert.That(ActorHeldRod.TryRead(actors, key, book, out var profile), Is.False);
            AssertBits(RodFishingProfile.Default, profile);
            Assert.That(book.Keys, Is.Empty);
        }

        [Test]
        public void SoloAdapterRefusesAnExplicitGuestEvenWithALocalRod()
        {
            ICarrier before = GameServices.Hands;
            try
            {
                GameServices.Hands = new Hands { Carried = new Rod(43f) };
                var book = new Fittings();
                Assert.That(ActorHeldRod.TryRead(new SinglePlayerActorServices(), Guest, book, out _), Is.False);
                Assert.That(book.Keys, Is.Empty);
            }
            finally { GameServices.Hands = before; }
        }

        [Test]
        public void EmptyHandsAndMissingDependenciesNeverCreateAHeldRod()
        {
            var actors = new ActorServicesByPlayer(new Purse());
            actors.Bind(Guest, new Hands(), null);
            var book = new Fittings();
            Assert.That(ActorHeldRod.TryRead(actors, Guest, book, out _), Is.False);
            Assert.That(ActorHeldRod.TryRead(null, Guest, book, out _), Is.False);
            Assert.That(ActorHeldRod.TryRead(actors, Guest, null, out _), Is.False);
            Assert.That(book.Keys, Is.EqualTo(new[] { Guest }));
        }

        [Test]
        public void RealFittingBookKeepsSeparateEntriesAndResetsOnSessionReplacement()
        {
            object session = new object();
            var book = new RodFittingBook(() => session);
            var mine = book.For(Local);
            var guests = book.For(Guest);
            var actors = new ActorServicesByPlayer(new Purse());
            actors.Bind(Local, new Hands { Carried = new Rod(17f) }, null);
            actors.Bind(Guest, new Hands { Carried = new Rod(29f) }, null);
            Assert.That(ActorHeldRod.TryRead(actors, Local, book, out _), Is.True);
            Assert.That(ActorHeldRod.TryRead(actors, Guest, book, out _), Is.True);
            Assert.That(book.For(Local), Is.SameAs(mine));
            Assert.That(book.For(Guest), Is.SameAs(guests));
            Assert.That(guests, Is.Not.SameAs(mine));
            session = new object();
            Assert.That(ActorHeldRod.TryRead(actors, Guest, book, out var returned), Is.True);
            Assert.That(book.For(Guest), Is.Not.SameAs(guests));
            Assert.That(returned.CastMetres, Is.EqualTo(29f));
        }

        [Test]
        public void AddressingLeavesTheExistingSkillAdditionBitExact()
        {
            var rod = new Rod(17f);
            var actors = new ActorServicesByPlayer(new Purse());
            actors.Bind(Guest, new Hands { Carried = rod }, null);
            Assert.That(ActorHeldRod.TryRead(actors, Guest, new Fittings(), out var addressed), Is.True);
            var bonus = new RodSkillBonus(2f, 0.25f, 0.5f, 0.125f);
            RodFishingProfile direct = rod.RodFishing;
            AssertBits(RodSkillMath.Apply(in direct, in bonus), RodSkillMath.Apply(in addressed, in bonus));
            AssertBits(direct, RodSkillMath.Apply(in addressed, RodSkillBonus.None));
        }

        private static void AssertBits(RodFishingProfile expected, RodFishingProfile actual)
        {
            foreach (FieldInfo field in typeof(RodFishingProfile).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                Assert.That(field.FieldType, Is.EqualTo(typeof(float)), field.Name);
                Assert.That(BitConverter.SingleToInt32Bits((float)field.GetValue(actual)),
                    Is.EqualTo(BitConverter.SingleToInt32Bits((float)field.GetValue(expected))), field.Name);
            }
        }

        private sealed class Fittings : IRodFittingBook
        {
            public readonly List<string> Keys = new List<string>();
            public IRodFitting For(string key) { Keys.Add(key); return new RodFitting(key); }
        }

        private sealed class Hands : ICarrier
        {
            public ICarriable Carried { get; set; }
            public bool IsCarrying => Carried != null;
        }

        private sealed class Purse : IWallet
        {
            public int Money => 0;
            public void Add(int amount) => throw new InvalidOperationException("Rod lookup cannot spend.");
            public bool TrySpend(int amount) => throw new InvalidOperationException("Rod lookup cannot spend.");
        }

        private sealed class Rod : ICarriable, IRodFishingEquipment
        {
            public Rod(float cast)
            {
                RodFishingProfile profile = RodFishingProfile.Default;
                profile.CastMetres = cast;
                RodFishing = profile;
            }
            public string DefId => "tool.test_rod";
            public bool IsCarriable => true;
            public Transform Transform => null;
            public int BakedFacings => 0;
            public void ShowFacing(int facingIndex) { }
            public void RideSortingBand(int sortingLayerId, int sortingOrder) { }
            public void OnLifted(ICarrier carrier) => throw new InvalidOperationException("Lookup cannot move goods.");
            public void OnPlaced() => throw new InvalidOperationException("Lookup cannot move goods.");
            public bool IsFishingRod => true;
            public RodFishingProfile RodFishing { get; }
        }
    }
}
