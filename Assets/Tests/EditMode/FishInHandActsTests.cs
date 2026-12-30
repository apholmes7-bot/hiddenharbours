using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>What the common key offers with a fish in his hand, and a fish on the ground.</summary>
    public class FishInHandActsTests
    {
        private readonly List<Object> _made = new List<Object>();
        private CarryHands _hands;
        private ClamBucket _belt;

        private sealed class Env : IEnvironmentService
        {
            public int WorldSeed => 1;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => default;
            public float TideHeightAt(double seconds) => 0f;
            public float WaterLevelAt(double seconds) => 0f;
        }

        private sealed class Shore : ITidalTerrain
        {
            public float ElevationAt(Vector2 at) => at.y > 1f ? -1f : 1f;
        }

        private static CatchItem Cod(float kg = 1f)
            => new CatchItem("fish.atlantic_cod", "Atlantic cod", FishCategory.InshoreGroundfish, kg, 1, 0.3f, 1f, default);

        private static CatchItem Clam()
            => new CatchItem("fish.soft_shell_clam", "Soft-shell clam", FishCategory.Shellfish, 0.05f, 1, 0.3f, 1f, default);

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            Interactables.Clear();
            StandableSurfaces.Clear();
            var player = new GameObject("Player");
            _made.Add(player);
            _hands = player.AddComponent<CarryHands>();
            _belt = player.AddComponent<ClamBucket>();
            _belt.Configure(2, requireOwnedBucket: false);
            GameServices.Hands = _hands;
            GameServices.CatchHands = _hands;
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

        private CarriableCatch Hold(CatchItem item)
        {
            Assert.IsTrue(_hands.TryPutInHand(item));
            return (CarriableCatch)_hands.Slots.FirstOf(HandLoad.Catch);
        }

        private static string[] Acts(CarriableCatch f) => Enumerable.Range(0, f.ActionCount).Select(f.ActionLabel).ToArray();

        private InteractActor Actor => new InteractActor(_hands.transform.position, Vector2.up, InteractContext.OnFoot);

        [Test]
        public void A_fish_goes_in_the_bucket_first_or_down_and_back_in_the_water_only_beside_it()
        {
            CarriableCatch cod = Hold(Cod());
            CollectionAssert.AreEqual(new[] { "Put it in the bucket", "Set the Atlantic cod down" }, Acts(cod));

            GameServices.Environment = new Env();
            GameServices.TidalTerrain = new Shore();
            CollectionAssert.AreEqual(new[] { "Put it in the bucket", "Set the Atlantic cod down", "Let the Atlantic cod go" }, Acts(cod));
            cod.Interact(Actor, 2);
            Assert.IsFalse(_hands.TryPeekHand(out _));
            Assert.AreEqual(0, _belt.UsedUnits);
        }

        [Test]
        public void The_first_row_puts_it_in_the_bucket()
        {
            CarriableCatch cod = Hold(Cod());
            cod.Interact(Actor);
            Assert.AreEqual(1, _belt.UsedUnits);
            Assert.IsFalse(_hands.TryPeekHand(out _));
        }

        [Test]
        public void With_the_bucket_full_the_fish_can_still_be_set_down_and_picked_up_the_same()
        {
            _belt.TryAdd(Clam());
            _belt.TryAdd(Clam());
            CarriableCatch cod = Hold(Cod(1.3f));
            CollectionAssert.AreEqual(new[] { "Set the Atlantic cod down" }, Acts(cod));
            cod.Interact(Actor);
            Assert.IsFalse(_hands.TryPeekHand(out _));
            Assert.AreEqual("Pick up the Atlantic cod", cod.VerbLabel);
            cod.Interact(Actor);
            Assert.IsTrue(_hands.TryPeekHand(out CatchItem back));
            Assert.AreEqual(1.3f, back.WeightKg, 1e-6f);
        }

        [Test]
        public void A_long_fish_is_lifted_off_the_ground_with_both_hands()
        {
            CarriableCatch cod = Hold(Cod(12f));
            Assert.IsTrue(_hands.Slots.SpansBoth);
            Assert.AreEqual(CarryRefusal.None, _hands.TryPlaceAhead(cod));
            Assert.AreEqual(2, cod.HandsNeeded);
            Assert.AreEqual(CarryRefusal.None, _hands.TryPickUp(cod));
            Assert.IsTrue(_hands.Slots.SpansBoth);
            Assert.AreEqual(1, cod.HandsNeeded, "the two-handed container's lift is not a fish's pose");
        }

        [Test]
        public void A_dug_clam_keeps_its_one_press_into_the_bucket_until_the_bucket_is_full()
        {
            CarriableCatch clam = Hold(Clam());
            Assert.IsFalse(clam.IsAvailable, "the bucket answers");
            Assert.IsTrue(_belt.IsAvailable);
            _belt.TryAdd(Clam());
            _belt.TryAdd(Clam());
            Assert.IsTrue(clam.IsAvailable, "no room: it can be set down");
        }

        [Test]
        public void A_container_he_walks_up_to_comes_before_the_one_on_his_belt()
        {
            CarriableCatch cod = Hold(Cod());
            var go = new GameObject("Bucket");
            _made.Add(go);
            var bucket = go.AddComponent<CarriableBucket>();
            bucket.Configure(1, go.AddComponent<SpriteRenderer>(), "container.test.near");
            Assert.Greater(bucket.Priority, cod.Priority);
            Assert.Greater(cod.Priority, _belt.Priority);
            bucket.Interact(Actor);
            Assert.AreEqual(1, bucket.UsedUnits);
            Assert.AreEqual(0, _belt.UsedUnits);
        }
    }
}
