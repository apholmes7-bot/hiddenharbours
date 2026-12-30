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
            InteractVerb.Reset();
            InteractionGate.Reset();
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
            InteractVerb.Reset();
            InteractionGate.Reset();
            Interactables.Clear();
            GameServices.Reset();
        }

        private CarriableCatch Hold(CatchItem item)
        {
            Assert.IsTrue(_hands.TryPutInHand(item));
            return (CarriableCatch)_hands.Slots.FirstOf(HandLoad.Catch);
        }

        private bool _down;

        private static string[] Acts(CarriableCatch f) => Enumerable.Range(0, f.ActionCount).Select(f.ActionLabel).ToArray();

        private static string[] Listed() => Enumerable.Range(0, InteractChooser.Rows.Count).Select(i => InteractChooser.Rows[i].Label).ToArray();

        // The press as the switcher makes it, with the key down.
        private bool Press()
        {
            _down = true;
            _hands.UseActKey(() => _down);
            return InteractVerb.TryPress(Actor, 360f);
        }

        // Down long enough for the list, which is left open to look at.
        private void HoldIt(CarriableCatch f)
        {
            Assert.IsTrue(Press());
            f.TickPress(GameConfig.DefaultInteractHoldSeconds + 0.01f);
        }

        private CarriableBucket BucketBeside(int room = 2)
        {
            var go = new GameObject("Bucket");
            _made.Add(go);
            var bucket = go.AddComponent<CarriableBucket>();
            bucket.Configure(room, go.AddComponent<SpriteRenderer>(), "container.test.near");
            Interactables.Register(bucket);
            return bucket;
        }


        private InteractActor Actor => new InteractActor(_hands.transform.position, Vector2.up, InteractContext.OnFoot);

        [Test]
        public void A_fish_goes_in_the_bucket_first_or_down_and_back_in_the_water_only_beside_it()
        {
            CarriableCatch cod = Hold(Cod());
            Interactables.Register(cod);
            HoldIt(cod);
            CollectionAssert.AreEqual(new[] { "Put it in the bucket", "Set the Atlantic cod down" }, Listed());
            InteractChooser.Reset();

            GameServices.Environment = new Env();
            GameServices.TidalTerrain = new Shore();
            CollectionAssert.AreEqual(new[] { "Put it in the bucket", "Set the Atlantic cod down", "Let the Atlantic cod go" }, Held(cod));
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
            CollectionAssert.AreEqual(new[] { "Set the Atlantic cod down", "Keep hold of it" }, Acts(cod));
            cod.Interact(Actor);
            Assert.IsFalse(_hands.TryPeekHand(out _));
            Assert.AreEqual("Pick up the Atlantic cod", cod.VerbLabel);
            cod.Interact(Actor);
            Assert.IsTrue(_hands.TryPeekHand(out CatchItem back));
            Assert.AreEqual(1.3f, back.WeightKg, 1e-6f);
        }

        private string[] Held(CarriableCatch f)
        {
            HoldIt(f);
            return Listed();
        }

        [Test]
        public void A_tap_puts_it_in_the_bucket_as_the_key_comes_up_and_the_prompt_says_so()
        {
            CarriableCatch cod = Hold(Cod());
            Interactables.Register(cod);
            Assert.AreEqual("Put it in the bucket", cod.VerbLabel);
            Assert.IsTrue(Press());
            cod.TickPress(0.03f);
            Assert.AreEqual(0, _belt.UsedUnits, "still down: it may be a hold");
            _down = false;
            cod.TickPress(0.03f);
            Assert.AreEqual(1, _belt.UsedUnits);
            Assert.IsFalse(InteractChooser.IsOpen);
            Assert.IsFalse(_hands.TryPeekHand(out _));
        }

        [Test]
        public void A_press_with_no_key_behind_it_puts_it_in_at_once()
        {
            Interactables.Register(Hold(Cod()));
            _hands.UseActKey(() => false);
            Assert.IsTrue(InteractVerb.TryPress(Actor, 360f));
            Assert.AreEqual(1, _belt.UsedUnits);
        }

        [Test]
        public void A_hold_opens_the_list_and_letting_go_of_the_key_changes_nothing()
        {
            CarriableCatch cod = Hold(Cod());
            Interactables.Register(cod);
            HoldIt(cod);
            Assert.IsTrue(InteractChooser.IsOpen);
            _down = false;
            cod.TickPress(0.03f);
            Assert.AreEqual(0, _belt.UsedUnits);
            InteractChooser.Cancel();
            cod.TickPress(0.03f);
            Assert.IsTrue(_hands.TryPeekHand(out _), "put down the list and he still has the fish");

            InteractChooser.Reset();
            HoldIt(cod);
            Assert.IsTrue(InteractChooser.Pick(0));
            Assert.AreEqual(1, _belt.UsedUnits, "the first row is the container, with the key still down");
        }

        [Test]
        public void The_bucket_beside_him_takes_the_tap_and_heads_the_list()
        {
            CarriableCatch cod = Hold(Cod());
            Interactables.Register(cod);
            CarriableBucket bucket = BucketBeside();
            HoldIt(cod);
            CollectionAssert.AreEqual(new[] { bucket.VerbLabel, "Set the Atlantic cod down" }, Listed());
            Assert.IsTrue(InteractChooser.Pick(0));
            Assert.AreEqual(1, bucket.UsedUnits);

            InteractChooser.Reset();
            CarriableCatch next = Hold(Cod());
            Interactables.Register(next);
            Assert.IsTrue(Press());
            _down = false;
            next.TickPress(0.03f);
            Assert.AreEqual(2, bucket.UsedUnits);
            Assert.AreEqual(0, _belt.UsedUnits);
        }

        [Test]
        public void With_nothing_to_take_it_a_tap_opens_the_list_and_he_still_holds_the_fish()
        {
            _belt.TryAdd(Clam());
            _belt.TryAdd(Clam());
            CarriableCatch cod = Hold(Cod());
            Interactables.Register(cod);
            Assert.IsTrue(Press());
            Assert.IsTrue(InteractChooser.IsOpen, "on the press");
            CollectionAssert.AreEqual(new[] { "Set the Atlantic cod down", "Keep hold of it" }, Listed());
            Assert.IsTrue(InteractChooser.Pick(1));
            Assert.IsTrue(_hands.TryPeekHand(out _));
        }

        [Test]
        public void Everything_else_still_acts_on_the_press_itself()
        {
            CarriableBucket bucket = BucketBeside();
            Assert.IsTrue(Press());
            Assert.IsTrue(bucket.IsCarried, "picked up with the key still down");

            CarriableCatch clam = Hold(Clam());
            Interactables.Register(clam);
            InteractChooser.Reset();
            Assert.IsTrue(Press());
            Assert.AreEqual(1, bucket.UsedUnits, "a dug clam, with the key still down");
        }

        [Test]
        public void He_is_told_of_the_hold_once()
        {
            int told = 0;
            void On(DevNotice n) { if (n.Text == "Hold E for other choices.") told++; }
            EventBus.Subscribe<DevNotice>(On);
            try
            {
                CarriableCatch cod = Hold(Cod());
                cod.TickPress(5f);
                cod.TickPress(5f);
                cod.Interact(Actor);
                Hold(Cod()).TickPress(5f);
            }
            finally { EventBus.Unsubscribe<DevNotice>(On); }
            Assert.AreEqual(1, told);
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
