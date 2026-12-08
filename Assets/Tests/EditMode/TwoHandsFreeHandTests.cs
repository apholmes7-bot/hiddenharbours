using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The free hand takes the thing</b> — the owner's playtest of 2026-12-05, pinned: "i couldnt carry a
    /// shovel and bucket with clams at the same time … same goes for rods, some storage containers might
    /// require two hands".
    ///
    /// <para>The slot table already allowed a shovel and a bucket together (<see cref="HandSlotsTests"/>).
    /// What broke the playtest was the PRESS: a held thing (20) outranked a loose one (10), so with the shovel
    /// in hand E beside the bucket always meant "set the shovel down", and the second hand was unreachable.
    /// These tests drive the real components through the real resolver, so they watch the press the player
    /// makes, not only the table.</para>
    /// </summary>
    public class TwoHandsFreeHandTests
    {
        private readonly List<Object> _spawned = new();
        private readonly List<string> _notices = new();

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            Interactables.Clear();
            EventBus.Clear<DevNotice>();
            EventBus.Subscribe<DevNotice>(OnNotice);
            _notices.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Clear<DevNotice>();
            Interactables.Clear();
            GameServices.Reset();
            foreach (Object o in _spawned) if (o != null) Object.DestroyImmediate(o);
            _spawned.Clear();
        }

        private void OnNotice(DevNotice n) => _notices.Add(n.Text);

        // ---- fixtures --------------------------------------------------------------------------------

        private CarryHands Hands()
        {
            CarryHands hands = ToolInHand.Empty(_spawned);
            hands.transform.position = Vector2.zero;
            return hands;
        }

        private CarriableTool Tool(string toolId, Vector2 at, int handsNeeded = 1)
        {
            var def = ScriptableObject.CreateInstance<ToolDef>();
            def.Id = toolId;
            def.DisplayName = toolId;
            def.HandsNeeded = handsNeeded;
            _spawned.Add(def);

            var go = new GameObject($"Tool({toolId})");
            _spawned.Add(go);
            go.transform.position = at;
            var tool = go.AddComponent<CarriableTool>();
            tool.Configure(def, go.AddComponent<SpriteRenderer>(), $"{toolId}#two-hands");
            tool.RefreshRegistration();          // EditMode fires no OnEnable
            return tool;
        }

        private CarriableBucket Bucket(Vector2 at, int handsNeeded = 1, string id = "container.bucket#two-hands")
        {
            var go = new GameObject("Bucket");
            _spawned.Add(go);
            go.transform.position = at;
            var bucket = go.AddComponent<CarriableBucket>();
            bucket.Configure(20, go.AddComponent<SpriteRenderer>(), id, null, handsNeeded);
            Interactables.Register(bucket);     // EditMode fires no OnEnable
            return bucket;
        }

        private static InteractActor ActorAt(CarryHands hands)
            => InteractActor.For(hands.transform.position, Vector2.up, ControlMode.OnFoot);

        private static IInteractable Press(CarryHands hands)
        {
            InteractActor actor = ActorAt(hands);
            Assert.IsTrue(InteractResolver.TryResolveNow(actor, InteractResolver.DefaultFacingArcDegrees,
                                                         out IInteractable best), "nothing answered the press");
            best.Interact(actor);
            return best;
        }

        // ---- the ladder ------------------------------------------------------------------------------

        [Test]
        public void Takeable_sits_between_Held_and_ToolTarget()
        {
            Assert.Greater(InteractPriority.Takeable, InteractPriority.Held,
                           "taking into the free hand outranks putting down what is held");
            Assert.Less(InteractPriority.Takeable, InteractPriority.ToolTarget,
                        "using the held tool on a work-site still wins (the dig)");
        }

        // ---- the owner's pairings, through the press ---------------------------------------------------

        [Test]
        public void Shovel_in_hand_beside_the_bucket_the_press_picks_the_bucket_up_into_the_free_hand()
        {
            CarryHands hands = Hands();
            CarriableTool shovel = Tool(ToolDef.ShovelId, new Vector2(0.1f, 0f));
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(shovel));
            CarryHandSide shovelHand = hands.Slots.SideOf(shovel);
            CarriableBucket bucket = Bucket(new Vector2(0.3f, 0f));

            Assert.AreEqual(InteractPriority.Takeable, bucket.Priority, "the bucket is takeable into the free hand");
            IInteractable pressed = Press(hands);

            Assert.AreSame(bucket, pressed, "the press belonged to the bucket, not to 'set the shovel down'");
            Assert.IsTrue(CarriedItem.IsHeld(hands, shovel), "the shovel is still held");
            Assert.IsTrue(CarriedItem.IsHeld(hands, bucket), "and the bucket is in the other hand");
            Assert.AreEqual(shovelHand, hands.Slots.SideOf(shovel), "the shovel did not move hands");
            Assert.AreNotEqual(shovelHand, hands.Slots.SideOf(bucket), "the bucket went into the FREE hand");
            Assert.AreEqual(2, hands.Slots.UsedHands);
        }

        [Test]
        public void Bucket_in_hand_beside_the_shovel_the_press_picks_the_shovel_up()
        {
            CarryHands hands = Hands();
            CarriableBucket bucket = Bucket(new Vector2(0.1f, 0f));
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(bucket));
            CarriableTool shovel = Tool(ToolDef.ShovelId, new Vector2(0.3f, 0f));

            Assert.AreSame(shovel, Press(hands));
            Assert.IsTrue(CarriedItem.IsHeld(hands, bucket));
            Assert.IsTrue(CarriedItem.IsHeld(hands, shovel));
            Assert.AreNotEqual(hands.Slots.SideOf(bucket), hands.Slots.SideOf(shovel));
        }

        [Test]
        public void Rod_and_bucket_go_together_the_same_way()
        {
            CarryHands hands = Hands();
            CarriableTool rod = Tool(ToolDef.RodId, new Vector2(0.1f, 0f));
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(rod));
            CarriableBucket bucket = Bucket(new Vector2(0.3f, 0f));

            Assert.AreSame(bucket, Press(hands));
            Assert.IsTrue(CarriedItem.IsHeld(hands, rod));
            Assert.IsTrue(CarriedItem.IsHeld(hands, bucket));
            Assert.AreEqual(CarryHandSide.Right, hands.Slots.SideOf(rod), "the rod took the right hand first");
            Assert.AreEqual(CarryHandSide.Left, hands.Slots.SideOf(bucket), "so the bucket took the left");
        }

        [Test]
        public void A_rod_taken_into_the_free_LEFT_hand_is_drawn_from_the_left_hand_not_slung()
        {
            CarryHands hands = Hands();
            CarriableBucket bucket = Bucket(new Vector2(0.1f, 0f));
            hands.TryPickUp(bucket);
            Assert.AreEqual(CarryHandSide.Right, hands.Slots.SideOf(bucket), "harness: the bucket took the right hand");
            CarriableTool rod = Tool(ToolDef.RodId, new Vector2(0.3f, 0f));

            Assert.AreSame(rod, Press(hands));
            Assert.AreEqual(CarryHandSide.Left, hands.Slots.SideOf(rod), "the rod went into the free hand");
            Assert.AreEqual(HeldPropSockets.LeftHandTool, hands.HeldFightRodSocket,
                            "and is drawn from that hand's socket");
            Assert.IsFalse(hands.FightRodHandsBusy, "a rod in a hand is not slung on his back");
        }

        [Test]
        public void Step_out_of_the_loose_things_reach_and_the_press_sets_the_held_thing_down()
        {
            CarryHands hands = Hands();
            CarriableTool shovel = Tool(ToolDef.ShovelId, new Vector2(0.1f, 0f));
            hands.TryPickUp(shovel);
            Bucket(new Vector2(6f, 0f));         // far outside the bucket's 1.5 m reach

            Assert.AreSame(shovel, Press(hands), "away from anything loose, the held tool is the answer");
            Assert.IsFalse(hands.IsCarrying, "the shovel was set down");
            Assert.AreEqual("You set the tool.shovel down.", _notices[_notices.Count - 1]);
        }

        [Test]
        public void A_second_of_the_same_kind_does_not_claim_the_rung_so_E_still_sets_down()
        {
            // One working tool at a time is the slot rule's diagonal; a loose second shovel must not steal
            // the press only to refuse it.
            CarryHands hands = Hands();
            CarriableTool shovel = Tool(ToolDef.ShovelId, new Vector2(0.1f, 0f));
            hands.TryPickUp(shovel);
            CarriableTool other = Tool(ToolDef.ShovelId, new Vector2(0.3f, 0f));

            Assert.AreEqual(InteractPriority.Portable, other.Priority);
            Assert.AreSame(shovel, Press(hands));
        }

        // ---- both hands full ---------------------------------------------------------------------------

        [Test]
        public void Both_hands_full_beside_a_loose_thing_the_press_sets_one_down_and_says_the_hands_were_full()
        {
            CarryHands hands = Hands();
            CarriableTool shovel = Tool(ToolDef.ShovelId, new Vector2(0.1f, 0f));
            CarriableBucket bucket = Bucket(new Vector2(0.1f, 0.1f));
            hands.TryPickUp(shovel);
            hands.TryPickUp(bucket);
            CarriableBucket loose = Bucket(new Vector2(0.3f, 0f), id: "container.bucket#loose");

            Assert.AreEqual(InteractPriority.Portable, loose.Priority, "full hands: the loose bucket does not claim the press");
            IInteractable pressed = Press(hands);

            Assert.IsTrue(ReferenceEquals(pressed, shovel) || ReferenceEquals(pressed, bucket),
                          "the press set down something she held");
            Assert.AreEqual(1, hands.Slots.UsedHands, "one hand is free now");
            Assert.IsFalse(CarriedItem.IsHeld(hands, loose), "the loose one was not picked up by the same press");
            StringAssert.StartsWith("Your hands are full, so you set the", _notices[_notices.Count - 1]);
        }

        // ---- two-handed containers ---------------------------------------------------------------------

        [Test]
        public void A_two_handed_container_is_refused_while_a_hand_is_busy_and_says_so()
        {
            CarryHands hands = Hands();
            CarriableTool shovel = Tool(ToolDef.ShovelId, new Vector2(0.1f, 0f));
            hands.TryPickUp(shovel);
            CarriableBucket tote = Bucket(new Vector2(0.3f, 0f), handsNeeded: 2, id: "container.tote#two-hands");

            Assert.AreEqual(InteractPriority.Takeable, tote.Priority,
                            "it claims the press, so the refusal is spoken rather than the shovel set down");
            Assert.AreSame(tote, Press(hands));

            Assert.IsTrue(CarriedItem.IsHeld(hands, shovel), "the shovel was NOT set down");
            Assert.IsFalse(CarriedItem.IsHeld(hands, tote));
            Assert.AreEqual(1, hands.Slots.UsedHands, "and nothing changed");
            Assert.AreEqual(CarryMath.Message(CarryRefusal.NeedsBothHands), _notices[_notices.Count - 1]);
        }

        [Test]
        public void A_two_handed_container_takes_both_hands_when_they_are_free()
        {
            CarryHands hands = Hands();
            CarriableBucket tote = Bucket(new Vector2(0.3f, 0f), handsNeeded: 2, id: "container.tote#two-hands");

            Assert.AreEqual(InteractPriority.Portable, tote.Priority, "empty hands: nothing to outrank");
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(tote));
            Assert.IsTrue(hands.Slots.SpansBoth);
            Assert.AreEqual(2, hands.Slots.UsedHands);

            CarriableTool shovel = Tool(ToolDef.ShovelId, new Vector2(0.2f, 0f));
            Assert.AreEqual(CarryRefusal.HandsFull, hands.TryPickUp(shovel), "nothing joins a two-handed load");

            Assert.AreEqual(CarryRefusal.None, hands.TryPlace(tote));
            Assert.IsTrue(hands.Slots.IsEmpty, "setting it down frees both hands");
        }

        [Test]
        public void Hands_needed_is_data_and_defaults_to_one()
        {
            var def = ScriptableObject.CreateInstance<ToolDef>();
            _spawned.Add(def);
            Assert.AreEqual(1, def.HandsNeeded, "a tool Def is one-handed unless it says otherwise");

            CarriableBucket bucket = Bucket(Vector2.zero);
            Assert.AreEqual(1, bucket.HandsNeeded);
            Assert.IsFalse(HandSlots.NeedsBothHands(bucket));

            CarriableTool twoHanded = Tool("tool.test_two_handed", Vector2.zero, handsNeeded: 2);
            Assert.IsTrue(HandSlots.NeedsBothHands(twoHanded));
        }

        // ---- put-down frees the right hand ---------------------------------------------------------------

        [Test]
        public void Setting_one_thing_down_frees_ITS_hand_and_the_other_stays_put()
        {
            CarryHands hands = Hands();
            CarriableTool shovel = Tool(ToolDef.ShovelId, new Vector2(0.1f, 0f));
            CarriableBucket bucket = Bucket(new Vector2(0.1f, 0.1f));
            hands.TryPickUp(shovel);
            hands.TryPickUp(bucket);
            CarryHandSide shovelHand = hands.Slots.SideOf(shovel);
            CarryHandSide bucketHand = hands.Slots.SideOf(bucket);

            Assert.AreEqual(CarryRefusal.None, hands.TryPlace(bucket));
            Assert.IsNull(hands.Slots.InHand(bucketHand), "the bucket's hand is empty");
            Assert.AreEqual(shovelHand, hands.Slots.SideOf(shovel), "the shovel never moved");

            CarriableBucket again = Bucket(new Vector2(0.2f, 0f), id: "container.bucket#again");
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(again));
            Assert.AreEqual(bucketHand, hands.Slots.SideOf(again), "the next thing goes into the hand that was freed");
        }

        // ---- the rung rule on its own --------------------------------------------------------------------

        [Test]
        public void CarryRung_is_Portable_with_empty_hands_or_no_hands()
        {
            CarryHands hands = Hands();
            CarriableBucket bucket = Bucket(new Vector2(0.3f, 0f));
            Assert.AreEqual(InteractPriority.Portable, CarryRung.Loose(hands, bucket));
            Assert.AreEqual(InteractPriority.Portable, CarryRung.Loose(null, bucket));
            Assert.AreEqual(InteractPriority.Portable, CarryRung.Loose(hands, null));
        }
        // ---- both hands full: the player chooses which to set down (the choice list) -----------------

        private static InteractChoiceList BuildList(CarryHands hands)
        {
            var list = new InteractChoiceList();
            list.Build(Interactables.Active, ActorAt(hands), InteractResolver.DefaultFacingArcDegrees,
                       InteractPriority.Fixture, InteractChoiceList.HardCap);
            return list;
        }

        [Test]
        public void Both_hands_full_the_list_offers_each_held_thing_to_set_down_and_sets_down_the_one_picked()
        {
            CarryHands hands = Hands();
            CarriableTool shovel = Tool(ToolDef.ShovelId, new Vector2(0.1f, 0f));
            CarriableBucket bucket = Bucket(new Vector2(0.2f, 0f));
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(shovel));
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(bucket));

            InteractChoiceList list = BuildList(hands);
            Assert.IsTrue(list.IsChoice, "two held things: a choice, not the ladder's pick");
            Assert.AreEqual(2, list.Count);
            var labels = new HashSet<string> { list[0].Label, list[1].Label };
            Assert.IsTrue(labels.Contains("Set the bucket down"), string.Join(" | ", labels));
            Assert.IsTrue(labels.Contains(shovel.VerbLabel), string.Join(" | ", labels));

            // Pick the row that is NOT the default thing's own: the other one goes down, the default stays.
            int otherRow = list[0].Action == 1 ? 0 : 1;
            InteractChoice pick = list[otherRow];
            Assert.AreEqual(1, pick.Action);
            ICarriable stays = (ICarriable)pick.Candidate;
            ICarriable goes = ReferenceEquals(stays, shovel) ? bucket : shovel;
            Assert.IsTrue(InteractVerb.Perform(pick.Candidate, pick.Action, ActorAt(hands)));
            Assert.AreEqual(CarryHandSide.None, hands.Slots.SideOf(goes), "the one picked is set down");
            Assert.AreNotEqual(CarryHandSide.None, hands.Slots.SideOf(stays), "the other stays in its hand");
        }

        [Test]
        public void One_thing_held_offers_one_action()
        {
            CarryHands hands = Hands();
            CarriableTool shovel = Tool(ToolDef.ShovelId, new Vector2(0.1f, 0f));
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(shovel));
            Assert.AreEqual(1, shovel.ActionCount);
            Assert.IsFalse(BuildList(hands).IsChoice);
        }
    }
}