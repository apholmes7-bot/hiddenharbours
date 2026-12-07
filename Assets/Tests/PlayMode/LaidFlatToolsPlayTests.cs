using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>A hand tool set down lies flat</b> through the real press, on the ground and on a boat's deck: on the
    /// ground it lies the way he faced; on the deck it keeps its bearing off the bow and its picture turns with
    /// the hull; picking it up gives the held look back. A fixture boat, not a region scene.
    /// </summary>
    public class LaidFlatToolsPlayTests
    {
        private readonly List<Object> _spawned = new();

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            InteractionGate.Reset();
            Interactables.Clear();
            LaidToolDef.ClearCache();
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
            LaidToolDef.ClearCache();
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

        private CarriableTool Shovel(Vector3 at, out Sprite held)
        {
            var def = ScriptableObject.CreateInstance<ToolDef>();
            def.Id = "tool.shovel";
            def.DisplayName = "shovel";
            _spawned.Add(def);
            var go = NewGo("Shovel", at);
            var renderer = go.AddComponent<SpriteRenderer>();
            held = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 32f);
            _spawned.Add(held);
            renderer.sprite = held;
            var tool = go.AddComponent<CarriableTool>();
            tool.Configure(def, renderer, "tool.shovel#laid-play");
            tool.RefreshRegistration();
            return tool;
        }

        private static IInteractable Press(Transform player, ControlMode mode)
        {
            InteractActor actor = InteractActor.For(player.position, Vector2.up, mode);
            Assert.IsTrue(InteractResolver.TryResolveNow(actor, InteractResolver.DefaultFacingArcDegrees,
                                                         out IInteractable best), "nothing answered the press");
            best.Interact(actor);
            return best;
        }

        [UnityTest]
        public IEnumerator On_the_ground_the_shovel_lies_the_way_he_faced_and_stands_again_in_hand()
        {
            var playerGo = NewGo("Player", Vector3.zero);
            playerGo.AddComponent<SpriteRenderer>();
            var walk = playerGo.AddComponent<PlayerWalkController>();
            walk.Face(Facing.Right);
            var hands = playerGo.AddComponent<CarryHands>();
            GameServices.Hands = hands;

            CarriableTool shovel = Shovel(new Vector3(0.3f, 0f, 0f), out Sprite held);
            var renderer = shovel.GetComponent<SpriteRenderer>();
            yield return null;

            Assert.AreSame(shovel, Press(playerGo.transform, ControlMode.OnFoot), "picks it up");
            Assert.IsTrue(CarriedItem.IsHeld(hands, shovel));
            yield return null;
            walk.Face(Facing.Right);
            Assert.AreSame(shovel, Press(playerGo.transform, ControlMode.OnFoot), "sets it down");
            yield return null;

            Assert.IsTrue(shovel.IsLaidFlat);
            Assert.AreEqual(LaidFlatMath.Cell(hands.DrawnHeadingDegrees), shovel.LaidCell);
            Assert.AreSame(LaidToolDef.Find("tool.shovel", LaidToolContents.Any).SpriteAt(shovel.LaidCell),
                           renderer.sprite);
            for (int i = 0; i < 5; i++) yield return null;
            Assert.AreSame(LaidToolDef.Find("tool.shovel", LaidToolContents.Any).SpriteAt(shovel.LaidCell),
                           renderer.sprite, "it keeps that bearing while it lies there");

            Assert.AreSame(shovel, Press(playerGo.transform, ControlMode.OnFoot), "picks it up again");
            yield return null;
            Assert.IsFalse(shovel.IsLaidFlat);
            Assert.AreSame(held, renderer.sprite, "the held look is back");
        }

        [UnityTest]
        public IEnumerator On_a_deck_the_shovel_turns_with_the_boat_and_stands_again_in_hand()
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
            hullDef.Id = "boat.laid_flat_test";
            hullDef.DisplayName = "Laid Flat Test";
            _spawned.Add(hullDef);

            walk.enabled = true; boat.enabled = false; input.enabled = false;
            var sw = NewGo("Switcher", Vector3.zero).AddComponent<ControlSwitcher>();
            sw.Configure(walk, boat, input, dockZone: null, zoneRadius: 3f, disembarkPoint: null);

            CarriableTool shovel = Shovel(new Vector3(0.6f, 0f, 0f), out Sprite held);
            var renderer = shovel.GetComponent<SpriteRenderer>();
            LaidToolDef def = LaidToolDef.Find("tool.shovel", LaidToolContents.Any);
            yield return null;
            boat.SetHull(hullDef);
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(shovel));

            Assert.IsTrue(HiddenHarbours.Tests.Support.TimedBoarding.Interact(sw), "boards");
            Assert.AreEqual(ControlMode.OnDeck, sw.Mode);
            yield return null;
            deckWalk.SnapToDeckLocal(new Vector2(0.4f, 0.8f));
            yield return null;

            float faced = hands.DrawnHeadingDegrees;
            Assert.AreSame(shovel, Press(playerGo.transform, ControlMode.OnDeck), "sets it down on the deck");
            Assert.IsTrue(deck.Holds(shovel));
            yield return null;
            Assert.IsTrue(shovel.IsLaidFlat);
            Assert.AreEqual(LaidFlatMath.Cell(faced), shovel.LaidCell, "lies the way he faced");

            // Turn her through a full circle in 15-degree steps: the picture is always the nearest of the
            // eight to her heading plus the bearing it was put down at.
            for (int i = 1; i <= 24; i++)
            {
                hull.Heading = 15f * i;
                yield return null;
                int cell = LaidFlatMath.Cell(faced + hull.Heading);
                Assert.AreEqual(cell, shovel.LaidCell, $"heading {hull.Heading}");
                Assert.AreSame(def.SpriteAt(cell), renderer.sprite, $"heading {hull.Heading}");
            }

            deckWalk.SnapToDeckLocal(new Vector2(0.4f, 0.4f));
            yield return null;
            Assert.AreSame(shovel, Press(playerGo.transform, ControlMode.OnDeck), "picks it up from the deck");
            yield return null;
            Assert.IsTrue(CarriedItem.IsHeld(hands, shovel));
            Assert.IsFalse(shovel.IsLaidFlat);
            Assert.AreSame(held, renderer.sprite, "the held look is back");
        }

        private BoatDeckDef FlatDeck()
        {
            var def = ScriptableObject.CreateInstance<BoatDeckDef>();
            def.Id = "deck.laid_flat_play_test";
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

        /// <summary>A mesh hull with a continuous heading, no rock, and twelve occupant positions.</summary>
        private sealed class Hull : IBoatHullPresenter, IDeckOccupantSlots
        {
            public float Heading;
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
            public float AppliedRollDegrees => 0f;
            public float AppliedPitchDegrees => 0f;
            public float AppliedHeaveMeters => 0f;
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
    }
}
