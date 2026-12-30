using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Where the press sets a thing down ashore: in front of him, on ground that holds it, clear of walls,
    /// doorways and other things, and always within reach to pick up again. He faces north in every case
    /// (no walker and no skin: the drawn heading is 0).
    /// </summary>
    public class SetDownAheadTests
    {
        private readonly List<Object> _made = new List<Object>();
        private CarryHands _hands;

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
            public System.Func<Vector2, float> Height;
            public float ElevationAt(Vector2 at) => Height(at);
        }

        private sealed class Room : IRoomReachSource, IRoomDoorway
        {
            public Vector2 DoorWorld { get; set; }
            public bool CanReach(Transform fixture, Vector2 actor, Vector2 target) => true;
            public bool CanReachExterior(Vector2 actor, Vector2 target) => true;
        }

        private readonly Room _room = new Room();

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            Interactables.Clear();
            StandableSurfaces.Clear();
            var player = new GameObject("Player");
            _made.Add(player);
            player.AddComponent<CircleCollider2D>().radius = 0.2f;   // his own body is never in the way
            _hands = player.AddComponent<CarryHands>();
        }

        [TearDown]
        public void TearDown()
        {
            RoomFixtureReach.Unregister(_room);
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
            Interactables.Clear();
            GameServices.Reset();
        }

        private CarriableBucket Bucket(string id, Vector2 at, int room = 4)
        {
            var go = new GameObject(id);
            _made.Add(go);
            go.transform.position = at;
            var bucket = go.AddComponent<CarriableBucket>();
            bucket.Configure(room, go.AddComponent<SpriteRenderer>(), id);
            Interactables.Register(bucket);
            return bucket;
        }

        private void Wall(Vector2 at, Vector2 size)
        {
            var go = new GameObject("Wall");
            _made.Add(go);
            go.transform.position = at;
            go.AddComponent<BoxCollider2D>().size = size;
            Physics2D.SyncTransforms();
        }

        private void Ground(System.Func<Vector2, float> height)
        {
            GameServices.Environment = new Env();
            GameServices.TidalTerrain = new Shore { Height = height };
        }

        private CarriableBucket Carrying()
        {
            CarriableBucket b = Bucket("container.test.a", Vector2.zero);
            Assert.AreEqual(CarryRefusal.None, _hands.TryPickUp(b));
            return b;
        }

        private static void At(Vector2 want, CarriableBucket b)
            => Assert.Less(Vector2.Distance(want, b.transform.position), 0.01f, $"wanted {want}, lies at {b.transform.position}");

        [Test]
        public void On_open_ground_it_lands_in_front_of_him_and_can_be_picked_up_again()
        {
            CarriableBucket b = Carrying();
            Assert.AreEqual(CarryRefusal.None, _hands.TryPlace(b, aboard: false));
            At(new Vector2(0f, 0.6f), b);
            var actor = new InteractActor(Vector2.zero, Vector2.down, InteractContext.OnFoot);
            Assert.IsTrue(InteractResolver.TryResolveNow(actor, 180f, out IInteractable best));
            Assert.AreSame(b, best);
        }

        [Test]
        public void A_wall_in_front_sends_it_to_the_side_never_through()
        {
            CarriableBucket b = Carrying();
            Wall(new Vector2(0f, 0.55f), new Vector2(4f, 0.1f));
            Assert.AreEqual(CarryRefusal.None, _hands.TryPlace(b, aboard: false));
            Assert.Less(b.transform.position.y, 0.4f, "on his side of the wall");
        }

        [Test]
        public void Walled_in_all_round_it_goes_down_where_he_stands()
        {
            CarriableBucket b = Carrying();
            Wall(new Vector2(0f, 0.45f), new Vector2(1f, 0.1f));
            Wall(new Vector2(0f, -0.45f), new Vector2(1f, 0.1f));
            Wall(new Vector2(0.45f, 0f), new Vector2(0.1f, 1f));
            Wall(new Vector2(-0.45f, 0f), new Vector2(0.1f, 1f));
            Assert.AreEqual(CarryRefusal.None, _hands.TryPlace(b, aboard: false));
            At(Vector2.zero, b);
        }

        [Test]
        public void At_the_waters_edge_it_stays_on_dry_ground()
        {
            CarriableBucket b = Carrying();
            Ground(p => p.y > 0.3f ? -1f : 1f);
            Assert.AreEqual(CarryRefusal.None, _hands.TryPlace(b, aboard: false));
            Assert.LessOrEqual(b.transform.position.y, 0.3f);
        }

        [Test]
        public void It_is_not_dropped_off_a_wharf_onto_the_beach_below()
        {
            CarriableBucket b = Carrying();
            Ground(p => p.y > 0.3f ? 0.5f : 3f);   // the beach is dry too, and two and a half metres down
            Assert.AreEqual(CarryRefusal.None, _hands.TryPlace(b, aboard: false));
            Assert.LessOrEqual(b.transform.position.y, 0.3f);
        }

        [Test]
        public void A_pot_in_his_arms_is_never_put_down_loose()
        {
            var go = new GameObject("Pot");
            _made.Add(go);
            Assert.AreEqual(CarryRefusal.NothingCarried, _hands.TryPlaceAhead(go.AddComponent<CarriableTrap>()));
            Assert.AreEqual(CarryRefusal.None, _hands.TryPickUp(go.GetComponent<CarriableTrap>()));
            Assert.AreEqual(CarryRefusal.GoesOnAStack, _hands.TryPlaceAhead(go.GetComponent<CarriableTrap>()));
        }

        [Test]
        public void With_no_dry_ground_it_stays_in_his_hand()
        {
            CarriableBucket b = Carrying();
            Ground(_ => -1f);
            Assert.AreEqual(CarryRefusal.NoGround, _hands.TryPlace(b, aboard: false));
            Assert.IsTrue(b.IsCarried);
        }

        [Test]
        public void It_is_not_left_in_a_doorway()
        {
            CarriableBucket b = Carrying();
            _room.DoorWorld = new Vector2(0f, 0.6f);
            RoomFixtureReach.Register(_room);
            Assert.AreEqual(CarryRefusal.None, _hands.TryPlace(b, aboard: false));
            Assert.GreaterOrEqual(Vector2.Distance(_room.DoorWorld, b.transform.position), 0.45f);
        }

        [Test]
        public void Things_set_down_one_after_another_never_land_on_each_other_and_a_full_spot_is_refused_in_words()
        {
            var down = new List<CarriableBucket>();
            CarryRefusal last = CarryRefusal.None;
            for (int i = 0; i < 12; i++)
            {
                CarriableBucket b = Bucket("container.test." + i, new Vector2(50f, 50f));
                Assert.AreEqual(CarryRefusal.None, _hands.TryPickUp(b));
                last = _hands.TryPlace(b, aboard: false);
                if (last != CarryRefusal.None) break;
                foreach (CarriableBucket other in down)
                    Assert.GreaterOrEqual(Vector2.Distance(other.transform.position, b.transform.position), 0.34f);
                down.Add(b);
            }
            Assert.AreEqual(9, down.Count, "eight round him and one where he stands");
            Assert.AreEqual(CarryRefusal.SpotTaken, last);
            Assert.IsNotEmpty(CarryMath.Message(last));
        }

        [Test]
        public void A_full_bucket_can_be_set_down_with_a_fish_in_the_other_hand_and_picked_up_again()
        {
            var clam = new CatchItem("fish.soft_shell_clam", "Soft-shell clam", FishCategory.Shellfish, 0.05f, 1, 0.3f, 1f, default);
            CarriableBucket b = Bucket("container.test.a", Vector2.zero, room: 1);
            Assert.AreEqual(CarryRefusal.None, _hands.TryPickUp(b));
            Assert.IsTrue(_hands.TryPutInHand(clam));
            Assert.AreEqual("Put it in the bucket", b.VerbLabel);
            var actor = new InteractActor(Vector2.zero, Vector2.up, InteractContext.OnFoot);
            b.Interact(actor);
            Assert.AreEqual(1, b.UsedUnits);

            Assert.IsTrue(_hands.TryPutInHand(clam));
            Assert.AreEqual("Set the bucket down", b.VerbLabel, "it has no room: it is only a thing in his hand");
            b.Interact(actor);
            Assert.IsFalse(b.IsCarried);
            Assert.IsTrue(_hands.TryPeekHand(out _), "the clam is still in the other hand");
            Assert.AreEqual("Pick up the bucket", b.VerbLabel);
            b.Interact(actor);
            Assert.IsTrue(b.IsCarried);
        }
    }
}
