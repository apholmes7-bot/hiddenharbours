using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>A bucket set down on a deck stays on the deck</b>, through the real lifecycle: board a fixture boat
    /// through the real <see cref="ControlSwitcher"/>, set the bucket down with the interact press, sail her
    /// 40 m, turn her and roll her, and the bucket is still at its deck spot where her picture is drawn; then
    /// pick it up with the press again. A test fixture boat, not a region scene.
    /// </summary>
    public class DeckSetDownPlayTests
    {
        private readonly List<Object> _spawned = new();

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            InteractionGate.Reset();
            Interactables.Clear();
            EventBus.Clear<ControlModeChanged>();
            EventBus.Clear<ActiveBoatChanged>();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Clear<ControlModeChanged>();
            EventBus.Clear<ActiveBoatChanged>();
            Interactables.Clear();
            InteractionGate.Reset();
            GameServices.Reset();
            foreach (Object o in _spawned) if (o != null) Object.Destroy(o);
            _spawned.Clear();
        }

        private GameObject NewGo(string name, Vector3 pos)
        {
            var g = new GameObject(name);
            g.transform.position = pos;
            _spawned.Add(g);
            return g;
        }

        /// <summary>A mesh hull as the deck and the walk read it: a continuous heading, an applied attitude, a
        /// picture origin, a fixed pool of twelve occupant positions.</summary>
        private sealed class Hull : IBoatHullPresenter, IDeckOccupantSlots
        {
            public float Heading;
            public float Roll, Pitch, Heave;
            public Transform Picture;
            private readonly object[] _owners = new object[12];
            private readonly bool[] _active = new bool[12];

            public BoatHullVariant Variant => BoatHullVariant.Mesh;
            public float DrawnHeadingDegrees() => Heading;
            public int FacingCellIndex => 0;
            public int FacingCount => 0;
            public bool FacingsAreCounterClockwise => false;
            public float BakeElevationDegrees => 40f;
            public float WakeSternOffsetMeters => 0f;
            public float WatertightHalfBeamMeters => 0f;
            public float DesignWaterlineMeters => 0f;
            public bool HasRockGrid => false;
            public int RockFrame { get; set; }
            public bool SupportsContinuousRock => true;
            public void SetRockPhaseDegrees(float phaseDegrees) { }
            public float VisualTiltDegrees { get; set; }
            public void SetDisplacedHeaveMeters(float heaveMeters) { }
            public float DrawnRideMeters => 0f;
            public float AppliedRollDegrees => Roll;
            public float AppliedPitchDegrees => Pitch;
            public float AppliedHeaveMeters => Heave;
            public void SetDrawnRideMeters(float rideMeters) { }
            public void SetStormRock(float amplitudeScale, float extraRollDegrees, float extraPitchDegrees) { }
            public void SetDeckOccupant(Vector3 rigLocalMeters, bool active) { }
            public float DeckOccluderId => 0f;
            public IDeckOccupantSlots DeckOccupants => this;
            public Transform Visual => Picture;
            public IBoatHullAnchors Anchors => null;

            public int Capacity => _owners.Length;
            public int ActiveCount { get { int n = 0; foreach (bool a in _active) if (a) n++; return n; } }
            public int Claim(object owner)
            {
                for (int i = 0; i < _owners.Length; i++) if (ReferenceEquals(_owners[i], owner)) return i;
                for (int i = 0; i < _owners.Length; i++) if (_owners[i] == null) { _owners[i] = owner; return i; }
                return -1;
            }
            public void Release(int slot, object owner)
            {
                if (slot < 0 || !ReferenceEquals(_owners[slot], owner)) return;
                _owners[slot] = null;
                _active[slot] = false;
            }
            public void Set(int slot, object owner, Vector3 rigLocalMeters, bool active)
            {
                if (slot >= 0 && ReferenceEquals(_owners[slot], owner)) _active[slot] = active;
            }
            public float OccluderId(int slot) => slot >= 0 && _active[slot] ? (10 + slot) / 255f : 0f;
            public float OccluderIdTop => 30 / 255f;
        }

        private BoatDeckDef FlatDeck()
        {
            var def = ScriptableObject.CreateInstance<BoatDeckDef>();
            def.Id = "deck.set_down_play_test";
            def.Areas = new[]
            {
                DeckArea.From("sole", DeckAreaKind.Deck, new[]
                {
                    new Vector3(-1.2f, -2.5f, 0.5f), new Vector3(1.2f, -2.5f, 0.5f),
                    new Vector3(1.2f, 2.5f, 0.5f), new Vector3(-1.2f, 2.5f, 0.5f),
                }),
            };
            def.WalkCenter = Vector2.zero;
            def.WalkHalfExtents = new Vector2(1.2f, 2.5f);
            _spawned.Add(def);
            return def;
        }

        private static IInteractable Press(Transform player)
        {
            InteractActor actor = InteractActor.For(player.position, Vector2.up, ControlMode.OnDeck);
            Assert.IsTrue(InteractResolver.TryResolveNow(actor, InteractResolver.DefaultFacingArcDegrees,
                                                         out IInteractable best), "nothing answered the press aboard");
            best.Interact(actor);
            return best;
        }

        [UnityTest]
        public IEnumerator Board_set_the_bucket_down_sail_and_roll_it_stays_then_pick_it_up()
        {
            var playerGo = NewGo("Player", new Vector3(0.5f, 0f, 0f));
            playerGo.AddComponent<SpriteRenderer>();
            var walk = playerGo.AddComponent<PlayerWalkController>();
            var deckWalk = playerGo.AddComponent<DeckWalkController>();
            deckWalk.enabled = false;
            var hands = playerGo.AddComponent<CarryHands>();
            GameServices.Hands = hands;

            var boatGo = NewGo("Boat", Vector3.zero);
            var boat = boatGo.AddComponent<BoatController>();
            var input = boatGo.AddComponent<DevBoatInput>();
            var picture = new GameObject("Visual");
            picture.transform.SetParent(boatGo.transform, false);
            var hull = new Hull { Picture = picture.transform };
            var host = boatGo.AddComponent<BoatHullPresenterHost>();
            PropertyInfo presenter = typeof(BoatHullPresenterHost).GetProperty(nameof(BoatHullPresenterHost.Presenter));
            presenter.GetSetMethod(true).Invoke(host, new object[] { hull });
            BoatDeckAreas.Write(boatGo, FlatDeck());
            DeckSetDownHost deck = DeckSetDownHost.EnsureOn(boatGo);

            var hullDef = ScriptableObject.CreateInstance<BoatHullDef>();
            hullDef.Id = "boat.deck_set_down_test";
            hullDef.DisplayName = "Deck Set Down Test";
            _spawned.Add(hullDef);

            walk.enabled = true; boat.enabled = false; input.enabled = false;
            var sw = NewGo("Switcher", Vector3.zero).AddComponent<ControlSwitcher>();
            sw.Configure(walk, boat, input, dockZone: null, zoneRadius: 3f, disembarkPoint: null);

            // The bucket starts on the wharf beside her, in his hand.
            var bucketGo = NewGo("Bucket", new Vector3(0.6f, 0f, 0f));
            var bucket = bucketGo.AddComponent<CarriableBucket>();
            bucket.Configure(20, bucketGo.AddComponent<SpriteRenderer>(), "container.bucket#deck-play");
            yield return null;
            boat.SetHull(hullDef);
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(bucket));

            Assert.IsTrue(HiddenHarbours.Tests.Support.TimedBoarding.Interact(sw), "boards");
            Assert.AreEqual(ControlMode.OnDeck, sw.Mode);
            yield return null;
            deckWalk.SnapToDeckLocal(new Vector2(0.4f, 0.8f));
            yield return null;

            // E aboard with the bucket in hand: set it down on the deck at his feet.
            Assert.AreSame(bucket, Press(playerGo.transform), "the press lands on the held bucket");
            Assert.IsFalse(hands.IsCarrying, "it left his hand");
            Assert.IsTrue(deck.Holds(bucket), "the deck holds it");
            Assert.IsTrue(deck.TryGetSpot(bucket, out Vector3 spot));
            Assert.AreEqual(0.4f, spot.x, 1e-3f);
            Assert.AreEqual(0.8f, spot.y, 1e-3f);
            Assert.GreaterOrEqual(deck.SlotOf(bucket), 0, "it holds an occupant position");

            // Sail her 40 m east, turn her to 95 degrees, roll and heave her.
            for (int i = 1; i <= 20; i++)
            {
                boatGo.transform.position = new Vector3(2f * i, 0.3f * i, 0f);
                picture.transform.position = boatGo.transform.position + new Vector3(0f, 0.15f, 0f);
                hull.Heading = 95f * i / 20f;
                hull.Roll = 8f * Mathf.Sin(i * 0.7f);
                hull.Pitch = 2f * Mathf.Cos(i * 0.5f);
                hull.Heave = 0.15f * Mathf.Sin(i * 0.9f);
                yield return null;

                Assert.IsTrue(deck.TryGetSpot(bucket, out Vector3 now), $"step {i}: still on the deck");
                Assert.AreEqual(spot, now, $"step {i}: the deck spot never moves");
                Assert.IsTrue(MountedRockPoseMath.TryDrawnPoint(picture.transform.position, spot, hull.Heading,
                                                                hull.Roll, hull.Pitch, hull.Heave, 40f,
                                                                out Vector2 drawn));
                Assert.Less(Vector2.Distance(drawn, bucket.transform.position), 1e-3f,
                            $"step {i}: drawn where her picture puts that deck spot");
            }
            Assert.AreSame(boatGo.transform, bucket.transform.parent, "it rode with her");

            // Pick it up again with the press: back in his hand, off the deck.
            deckWalk.SnapToDeckLocal(new Vector2(0.4f, 0.4f));
            yield return null;
            Assert.AreSame(bucket, Press(playerGo.transform), "the press lands on the bucket on deck");
            Assert.IsTrue(CarriedItem.IsHeld(hands, bucket), "back in his hand");
            Assert.IsFalse(deck.Holds(bucket));
            Assert.AreEqual(0, hull.ActiveCount, "its occupant position was given back (no rider in this fixture)");
        }
    }
}
