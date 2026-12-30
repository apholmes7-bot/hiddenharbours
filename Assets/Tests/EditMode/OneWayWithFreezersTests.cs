using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>Both freezers answer the common key and take from (and give to) whichever bucket he has.</summary>
    [TestFixture(true)]
    [TestFixture(false)]
    public class OneWayWithFreezersTests
    {
        private readonly bool _ginnys;
        private readonly List<Object> _made = new List<Object>();
        private CarryHands _hands;
        private ClamBucket _belt;
        private CarriableBucket _bucket;
        private MonoBehaviour _freezer;

        public OneWayWithFreezersTests(bool ginnys) => _ginnys = ginnys;

        private IHold Cold => (IHold)_freezer;
        private IInteractable Fixture => (IInteractable)_freezer;

        private static CatchItem Clam()
            => new CatchItem("fish.soft_shell_clam", "Soft-shell clam", FishCategory.Shellfish, 0.05f, 1, 0.3f, 1f, default);

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            Interactables.Clear();
            var player = new GameObject("Player");
            _made.Add(player);
            _hands = player.AddComponent<CarryHands>();
            _belt = player.AddComponent<ClamBucket>();
            _belt.Configure(4, requireOwnedBucket: false);
            GameServices.Hands = _hands;
            GameServices.CatchHands = _hands;

            var pail = new GameObject("Bucket");
            _made.Add(pail);
            _bucket = pail.AddComponent<CarriableBucket>();
            _bucket.Configure(3, pail.AddComponent<SpriteRenderer>(), "container.test.bucket");

            var def = ScriptableObject.CreateInstance<FreezerDef>();
            _made.Add(def);
            def.Id = "freezer.test";
            def.DisplayName = "freezer";
            def.CapacityUnits = 5;
            var go = new GameObject("Freezer");
            _made.Add(go);
            if (_ginnys) _freezer = go.AddComponent<GinnyFreezer>();
            else
            {
                var camper = go.AddComponent<CamperFreezer>();
                camper.Configure(def);
                _freezer = camper;
            }
        }

        [TearDown]
        public void TearDown()
        {
            foreach (CarriableCatch c in Object.FindObjectsByType<CarriableCatch>(FindObjectsInactive.Include)) Object.DestroyImmediate(c.gameObject);
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
            Interactables.Clear();
            GameServices.Reset();
        }

        private void PressIt() => Fixture.Interact(new InteractActor(Vector2.zero, Vector2.up, InteractContext.OnFoot));

        [Test]
        public void The_carried_bucket_empties_into_it_and_fills_from_it_again()
        {
            Assert.AreEqual(CarryRefusal.None, _hands.TryPickUp(_bucket));
            for (int i = 0; i < 3; i++) Assert.IsTrue(_bucket.TryAdd(Clam()));
            Assert.Greater(Fixture.Priority, _bucket.Priority, "the freezer answers before setting the bucket down");
            Assert.AreEqual("Put it in the freezer", Fixture.VerbLabel);

            PressIt();
            Assert.AreEqual(0, _bucket.UsedUnits);
            Assert.AreEqual(3, Cold.UsedUnits);
            foreach (CatchItem c in Cold.Items) Assert.AreEqual(StorageMode.Frozen, c.Freshness.Mode);

            Assert.AreEqual("Take from the freezer", Fixture.VerbLabel);
            PressIt();
            Assert.AreEqual(3, _bucket.UsedUnits);
            Assert.AreEqual(0, _belt.UsedUnits, "into the bucket in his hand, not the one on his belt");
            foreach (CatchItem c in _bucket.Items) Assert.AreEqual(StorageMode.Ambient, c.Freshness.Mode);
        }

        [Test]
        public void The_bucket_on_his_belt_still_works_as_it_did()
        {
            _belt.TryAdd(Clam());
            _belt.TryAdd(Clam());
            PressIt();
            Assert.AreEqual(0, _belt.UsedUnits);
            Assert.AreEqual(2, Cold.UsedUnits);
            PressIt();
            Assert.AreEqual(2, _belt.UsedUnits);
            Assert.AreEqual(0, Cold.UsedUnits);
        }

        [Test]
        public void The_fish_in_his_hand_goes_straight_in()
        {
            Assert.IsTrue(_hands.TryPutInHand(Clam()));
            Assert.Greater(Fixture.Priority, _belt.Priority);
            PressIt();
            Assert.IsFalse(_hands.TryPeekHand(out _));
            Assert.AreEqual(1, Cold.UsedUnits);
        }

        [Test]
        public void A_full_freezer_takes_what_fits_and_leaves_the_rest_in_the_bucket()
        {
            while (Cold.UsedUnits < Cold.CapacityUnits - 1) Assert.IsTrue(Cold.TryAdd(Clam()));
            Assert.AreEqual(CarryRefusal.None, _hands.TryPickUp(_bucket));
            for (int i = 0; i < 3; i++) _bucket.TryAdd(Clam());
            PressIt();
            Assert.AreEqual(Cold.CapacityUnits, Cold.UsedUnits);
            Assert.AreEqual(2, _bucket.UsedUnits);
            Assert.AreEqual(InteractPriority.Fixture, Fixture.Priority, "full: the key sets the bucket down again");
        }

        [Test]
        public void With_an_empty_bucket_and_an_empty_freezer_the_key_sets_the_bucket_down()
        {
            Assert.AreEqual(CarryRefusal.None, _hands.TryPickUp(_bucket));
            Assert.Greater(_bucket.Priority, Fixture.Priority);
        }
    }
}
