using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>What is in his hands is put away while his hands are busy elsewhere</b>, and comes back to the SAME
    /// hand: at the helm, at the oars, on a ladder, seated, in a bunk, driving. Which modes stow is data
    /// (<see cref="GameConfig.CarriedStowModes"/>); the hands themselves are never touched.
    /// </summary>
    public class HeldItemsStowByModeTests
    {
        private readonly List<Object> _spawned = new();
        private GameConfig _config;

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            Interactables.Clear();
            _config = ScriptableObject.CreateInstance<GameConfig>();
            _spawned.Add(_config);
            GameServices.Config = _config;
        }

        [TearDown]
        public void TearDown()
        {
            Interactables.Clear();
            GameServices.Reset();
            foreach (Object o in _spawned) if (o != null) Object.DestroyImmediate(o);
            _spawned.Clear();
        }

        // ---- the pure rule -----------------------------------------------------------------------------

        [Test]
        public void Each_mode_is_read_from_its_own_signal()
        {
            Assert.AreEqual(CarryStowModes.None, Modes(CharacterStance.Free, CharacterClip.None));
            Assert.AreEqual(CarryStowModes.None, Modes(CharacterStance.Balance, CharacterClip.None),
                            "braced on a deck his hands are free");
            Assert.AreEqual(CarryStowModes.Helm, Modes(CharacterStance.Helm, CharacterClip.None));
            Assert.AreEqual(CarryStowModes.Oars, Modes(CharacterStance.Oars, CharacterClip.None));
            Assert.AreEqual(CarryStowModes.Ladder, Modes(CharacterStance.Free, CharacterClip.LadderDown));
            Assert.AreEqual(CarryStowModes.Bunk, Modes(CharacterStance.Free, CharacterClip.Sleep));
            Assert.AreEqual(CarryStowModes.Driving, Modes(CharacterStance.Free, CharacterClip.Drive));
            Assert.AreEqual(CarryStowModes.None, Modes(CharacterStance.Free, CharacterClip.Board),
                            "stepping over a rail with something in hand is a supported move: not stowed");
            Assert.AreEqual(CarryStowModes.Seated,
                            CarryHands.StowModesFrom(CharacterStance.Free, CharacterClip.None, true, false, false, false));
            Assert.AreEqual(CarryStowModes.Bunk,
                            CarryHands.StowModesFrom(CharacterStance.Free, CharacterClip.None, false, true, false, false),
                            "the sleep beat stows even with no sleep sheet to play");
            Assert.AreEqual(CarryStowModes.Driving,
                            CarryHands.StowModesFrom(CharacterStance.Free, CharacterClip.None, false, false, true, false));
            Assert.AreEqual(CarryStowModes.Swim,
                            CarryHands.StowModesFrom(CharacterStance.Free, CharacterClip.None, false, false, false, true));
        }

        [Test]
        public void A_seat_holds_the_drive_clip_but_reads_as_seated_not_driving()
        {
            Assert.AreEqual(CarryStowModes.Seated,
                            CarryHands.StowModesFrom(CharacterStance.Free, CharacterClip.Drive, true, false, false, false));
        }

        [Test]
        public void The_shipped_modes_stow_every_busy_hands_mode_and_leave_swim_to_its_own_switch()
        {
            Assert.AreEqual(CarryStow.DefaultModes, _config.CarriedStowModes);
            foreach (CarryStowModes m in new[] { CarryStowModes.Helm, CarryStowModes.Oars, CarryStowModes.Ladder,
                                                 CarryStowModes.Seated, CarryStowModes.Bunk, CarryStowModes.Driving })
                Assert.IsTrue(CarryStow.Stows(CarryStow.DefaultModes, m), m.ToString());
            Assert.IsFalse(CarryStow.Stows(CarryStow.DefaultModes, CarryStowModes.Swim));
            Assert.IsFalse(CarryStow.Stows(CarryStow.DefaultModes, CarryStowModes.None));
        }

        [Test]
        public void The_shipped_config_asset_stows_in_the_shipped_modes()
        {
            var shipped = Resources.Load<GameConfig>("GameConfig");
            if (shipped == null)
            {
#if UNITY_EDITOR
                shipped = UnityEditor.AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
#endif
            }
            Assert.IsNotNull(shipped, "the shipped GameConfig asset");
            Assert.AreEqual(CarryStow.DefaultModes, shipped.CarriedStowModes);
        }

        private static CarryStowModes Modes(CharacterStance stance, CharacterClip clip)
            => CarryHands.StowModesFrom(stance, clip, false, false, false, false);

        // ---- the real components -------------------------------------------------------------------------

        private (CarryHands hands, IsoCharacterSprite body) Fisher()
        {
            var go = new GameObject("Player(stow)");
            _spawned.Add(go);
            go.AddComponent<SpriteRenderer>();
            IsoCharacterSprite body = go.AddComponent<IsoCharacterSprite>();
            var hands = go.AddComponent<CarryHands>();
            GameServices.Hands = hands;
            GameServices.CatchHands = hands;
            return (hands, body);
        }

        private CarriableTool Shovel(Vector2 at)
        {
            var def = ScriptableObject.CreateInstance<ToolDef>();
            def.Id = ToolDef.ShovelId;
            def.DisplayName = "shovel";
            _spawned.Add(def);
            var go = new GameObject("Shovel");
            _spawned.Add(go);
            go.transform.position = at;
            var tool = go.AddComponent<CarriableTool>();
            tool.Configure(def, go.AddComponent<SpriteRenderer>(), "tool.shovel#stow");
            return tool;
        }

        private CarriableBucket Bucket(Vector2 at)
        {
            var go = new GameObject("Bucket");
            _spawned.Add(go);
            go.transform.position = at;
            var bucket = go.AddComponent<CarriableBucket>();
            bucket.Configure(20, go.AddComponent<SpriteRenderer>(), "container.bucket#stow", null, 1);
            return bucket;
        }

        private static bool Hidden(Component c) => c.GetComponent<SpriteRenderer>().forceRenderingOff;

        [Test]
        public void At_the_helm_the_shovel_and_the_bucket_are_put_away_and_come_back_to_the_same_hands()
        {
            (CarryHands hands, IsoCharacterSprite body) = Fisher();
            CarriableTool shovel = Shovel(new Vector2(0.1f, 0f));
            CarriableBucket bucket = Bucket(new Vector2(0.2f, 0f));
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(shovel));
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(bucket));
            CarryHandSide shovelHand = hands.Slots.SideOf(shovel), bucketHand = hands.Slots.SideOf(bucket);
            Assert.AreNotEqual(shovelHand, bucketHand);

            hands.ApplyCarriedPose();
            Assert.IsFalse(Hidden(shovel), "on foot the shovel is drawn");
            Assert.IsFalse(Hidden(bucket), "on foot the bucket is drawn");

            foreach (CharacterStance stance in new[] { CharacterStance.Helm, CharacterStance.Oars })
            {
                body.Stance = stance;
                Assert.IsTrue(hands.HeldItemsStowed, stance.ToString());
                Assert.IsTrue(hands.ToolsStowed, "tools follow the stow (the rod rides his back)");
                hands.ApplyCarriedPose();
                Assert.IsTrue(Hidden(shovel), $"{stance}: the shovel is not hung from a hand that is on the {stance}");
                Assert.IsTrue(Hidden(bucket), $"{stance}: nor is the bucket");
                Assert.AreEqual(shovelHand, hands.Slots.SideOf(shovel), "the hands are not touched");
                Assert.AreEqual(bucketHand, hands.Slots.SideOf(bucket));

                body.Stance = CharacterStance.Free;
                hands.ApplyCarriedPose();
                Assert.IsFalse(hands.HeldItemsStowed);
                Assert.IsFalse(Hidden(shovel), "back in his hand the moment he leaves the " + stance);
                Assert.IsFalse(Hidden(bucket));
                Assert.AreEqual(shovelHand, hands.Slots.SideOf(shovel), "the SAME hand");
                Assert.AreEqual(bucketHand, hands.Slots.SideOf(bucket));
            }
        }

        [Test]
        public void A_mode_the_owner_unticks_keeps_things_drawn()
        {
            (CarryHands hands, IsoCharacterSprite body) = Fisher();
            CarriableBucket bucket = Bucket(new Vector2(0.2f, 0f));
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(bucket));
            _config.CarriedStowModes = CarryStow.DefaultModes & ~CarryStowModes.Helm;

            body.Stance = CharacterStance.Helm;
            hands.ApplyCarriedPose();
            Assert.IsFalse(hands.HeldItemsStowed);
            Assert.IsFalse(Hidden(bucket));

            body.Stance = CharacterStance.Oars;
            hands.ApplyCarriedPose();
            Assert.IsTrue(Hidden(bucket), "the oars are still ticked");
        }

        // ---- swimming (the pail and the catch join the tools) ------------------------------------------

        [Test]
        public void Swimming_stows_the_pail_and_the_catch_under_the_tools_switch()
        {
            Assert.IsTrue(CarryHands.StowsLoads(_config, CarryStowModes.Swim), "the shipped swim switch is on");
            _config.SwimStowsCarriedTools = false;
            Assert.IsFalse(CarryHands.StowsLoads(_config, CarryStowModes.Swim), "off keeps them drawn, as the tools");
            Assert.IsTrue(CarryHands.StowsLoads(_config, CarryStowModes.Swim | CarryStowModes.Oars),
                          "a stowing mode still stows");
            Assert.IsFalse(CarryHands.StowsLoads(_config, CarryStowModes.None));
            Assert.IsFalse(CarryHands.StowsLoads(null, CarryStowModes.Swim));
        }

        [Test]
        public void A_swimmer_has_no_bucket_hung_from_his_wrist_and_gets_it_back_in_the_same_hand_ashore()
        {
            (CarryHands hands, IsoCharacterSprite _) = Fisher();
            var walk = hands.gameObject.AddComponent<PlayerWalkController>();
            System.Reflection.FieldInfo state = typeof(PlayerWalkController).GetField(
                "_waterState", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(state, "harness: the walker's water band field");
            CarriableTool shovel = Shovel(new Vector2(0.1f, 0f));
            CarriableBucket bucket = Bucket(new Vector2(0.2f, 0f));
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(shovel));
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(bucket));
            CarryHandSide bucketHand = hands.Slots.SideOf(bucket);

            state.SetValue(walk, OnFootWaterState.Swim);
            Assert.AreEqual(CarryStowModes.Swim, hands.StowModesNow);
            Assert.IsFalse(hands.HeldItemsStowed, "swim keeps its own switch, not the mode list");
            Assert.IsTrue(hands.LoadsStowed);
            hands.ApplyCarriedPose();
            Assert.IsTrue(Hidden(bucket), "the bucket is not drawn on a swimmer");
            Assert.IsTrue(Hidden(shovel), "nor the shovel, as before");

            state.SetValue(walk, OnFootWaterState.Wade);
            hands.ApplyCarriedPose();
            Assert.IsFalse(Hidden(bucket), "wading keeps it in his hand");
            Assert.AreEqual(bucketHand, hands.Slots.SideOf(bucket), "the same hand");
        }

        [Test]
        public void A_bucket_set_down_after_a_stow_is_drawn_on_the_ground()
        {
            (CarryHands hands, IsoCharacterSprite body) = Fisher();
            CarriableBucket bucket = Bucket(new Vector2(0.2f, 0f));
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(bucket));
            body.Stance = CharacterStance.Helm;
            hands.ApplyCarriedPose();
            Assert.IsTrue(Hidden(bucket));

            bucket.OnPlaced();
            Assert.IsFalse(Hidden(bucket), "nothing else draws a pail that is down");
        }
    }
}
