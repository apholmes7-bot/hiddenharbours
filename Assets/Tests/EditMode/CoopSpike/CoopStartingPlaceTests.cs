using HiddenHarbours.CoopSpike;
using NUnit.Framework;

namespace HiddenHarbours.Tests.CoopSpike
{
    public sealed class CoopStartingPlaceTests
    {
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(100000)]
        public void DelayCannotChangeTheAssignedDestination(int waitingFrames)
        {
            var place = new CoopStartingPlace();
            for (int i = 0; i < waitingFrames; i++)
            {
                Assert.That(place.TryTake(true, CoopSlots.None, 4), Is.False);
                Assert.That(place.Finished, Is.False);
                Assert.That(place.Slot, Is.EqualTo(CoopSlots.None));
            }
            Assert.That(place.TryTake(true, 3, 4), Is.True);
            Assert.That(place.Slot, Is.EqualTo(3));
            Assert.That(place.Finished, Is.True);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void EveryParticipantTakesItsPlaceExactlyOnce(int slot)
        {
            var place = new CoopStartingPlace();
            Assert.That(place.TryTake(true, slot, 4), Is.True);
            Assert.That(place.TryTake(true, slot, 4), Is.False);
            Assert.That(place.TryTake(true, (slot + 1) % 4, 4), Is.False);
            Assert.That(place.TryTake(false, CoopSlots.None, 4), Is.False);
            Assert.That(place.Slot, Is.EqualTo(slot));
        }

        [TestCase(-2, 4)]
        [TestCase(-1, 4)]
        [TestCase(4, 4)]
        [TestCase(0, 0)]
        [TestCase(0, -1)]
        public void InvalidAssignmentWaitsWithoutInventingAPlace(int slot, int capacity)
        {
            var place = new CoopStartingPlace();
            Assert.That(place.TryTake(true, slot, capacity), Is.False);
            Assert.That(place.Finished, Is.False);
            Assert.That(place.Slot, Is.EqualTo(CoopSlots.None));
            Assert.That(place.TryTake(true, 1, 2), Is.True);
            Assert.That(place.Slot, Is.EqualTo(1));
        }

        [TestCase(-1)]
        [TestCase(0)]
        public void LostSessionReplicaOrOwnershipEndsTheAttempt(int assignedSlot)
        {
            var place = new CoopStartingPlace();
            Assert.That(place.TryTake(true, CoopSlots.None, 2), Is.False);
            Assert.That(place.TryTake(false, assignedSlot, 2), Is.False);
            Assert.That(place.Finished, Is.True);
            Assert.That(place.Slot, Is.EqualTo(CoopSlots.None));
            Assert.That(place.TryTake(true, 0, 2), Is.False, "A dead replica cannot revive its attempt.");
            Assert.That(new CoopStartingPlace().TryTake(true, 0, 2), Is.True);
        }

        [Test]
        public void OneParticipantWaitingDoesNotConsumeAnotherParticipantsPlace()
        {
            var host = new CoopStartingPlace();
            var guest = new CoopStartingPlace();
            Assert.That(guest.TryTake(true, CoopSlots.None, 2), Is.False);
            Assert.That(host.TryTake(true, 0, 2), Is.True);
            Assert.That(guest.TryTake(true, 1, 2), Is.True);
            Assert.That(host.Slot, Is.EqualTo(0));
            Assert.That(guest.Slot, Is.EqualTo(1));
        }
    }
}
