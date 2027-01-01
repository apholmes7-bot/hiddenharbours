using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The rod or the shovel in one hand and the other hand full: taking up more puts the tool on his back.</summary>
    public class ToolOnHisBackTests
    {
        private readonly List<Object> _spawned = new();
        private readonly List<string> _notices = new();
        private CarryHands _hands;

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            Interactables.Clear();
            EventBus.Clear<DevNotice>();
            EventBus.Subscribe<DevNotice>(n => _notices.Add(n.Text));
            _notices.Clear();
            _hands = ToolInHand.Empty(_spawned);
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

        private CarriableTool Tool(string id, bool goesOnBack = true)
        {
            var def = ScriptableObject.CreateInstance<ToolDef>();
            def.Id = def.DisplayName = id;
            def.StowOnBack = goesOnBack;
            _spawned.Add(def);
            var go = new GameObject(id);
            _spawned.Add(go);
            var tool = go.AddComponent<CarriableTool>();
            tool.Configure(def, go.AddComponent<SpriteRenderer>(), id + "#back");
            tool.RefreshRegistration();
            return tool;
        }

        private CarriableBucket Bucket(string id, int handsNeeded = 1)
        {
            var go = new GameObject(id);
            _spawned.Add(go);
            var bucket = go.AddComponent<CarriableBucket>();
            bucket.Configure(20, go.AddComponent<SpriteRenderer>(), id, null, handsNeeded);
            Interactables.Register(bucket);
            return bucket;
        }

        private static CatchItem Fish(float kg) => new CatchItem("fish.atlantic_cod", "Atlantic cod", FishCategory.InshoreGroundfish,
                                                                 kg, 17, 0.23f, 0.42f, new FreshnessState(0.19f, 716.5d, StorageMode.Ambient));

        private void Take(ICarriable thing) => Assert.AreEqual(CarryRefusal.None, _hands.TryPickUp(thing), thing.DefId);

        [Test]
        public void The_shipped_rods_and_the_shovel_go_on_his_back()
        {
            foreach (string name in new[] { "Rod", "RodCoast", "RodDeep", "Shovel" })
            {
                var def = UnityEditor.AssetDatabase.LoadAssetAtPath<ToolDef>($"Assets/_Project/Data/Tools/{name}.asset");
                Assert.IsNotNull(def, name);
                Assert.IsTrue(def.StowOnBack, name);
            }
        }

        [TestCase(ToolDef.RodId)]
        [TestCase(ToolDef.ShovelId)]
        public void A_load_for_both_hands_puts_the_tool_on_his_back(string id)
        {
            CarriableTool tool = Tool(id);
            CarriableBucket tote = Bucket("container.tote", 2);
            Take(tool);
            Assert.AreEqual(InteractPriority.Takeable, tote.Priority);
            Take(tote);
            Assert.AreSame(tool, _hands.Slung);
            Assert.IsTrue(_hands.Slots.SpansBoth);
            Assert.IsEmpty(_notices, "nothing is said and nothing is asked");
            Assert.IsTrue(ToolsOnBack.Carries(_hands, id), "it is still carried");
            Assert.IsFalse(CarriedItem.InHand(_hands, id), "and in no hand");
        }

        [Test]
        public void A_third_thing_puts_the_tool_on_his_back_and_takes_its_hand()
        {
            CarriableTool rod = Tool(ToolDef.RodId);
            CarriableBucket bucket = Bucket("container.bucket");
            Take(rod);
            CarryHandSide hand = _hands.Slots.SideOf(rod);
            Take(bucket);
            Assert.IsNull(_hands.Slung, "beside a bucket the rod stays in its hand");
            CarriableCatch fish = CarriableCatch.Create(Fish(1.2f), null, null);
            _spawned.Add(fish.gameObject);
            Take(fish);
            Assert.AreSame(rod, _hands.Slung);
            Assert.AreEqual(hand, _hands.Slots.SideOf(fish));
        }

        [Test]
        public void When_it_would_not_help_nothing_moves_and_the_words_are_todays()
        {
            CarriableTool rod = Tool(ToolDef.RodId);
            Take(rod);
            Take(Bucket("container.bucket"));
            Assert.AreEqual(CarryRefusal.NeedsBothHands, _hands.TryPickUp(Bucket("container.tote", 2)));
            Assert.AreEqual(CarryRefusal.OneOfThoseAlready, _hands.TryPickUp(Bucket("container.other")));
            Assert.IsNull(_hands.Slung);
            Assert.AreNotEqual(CarryHandSide.None, _hands.Slots.SideOf(rod));
        }

        [Test]
        public void One_long_tool_on_his_back_and_no_second_one()
        {
            CarriableTool rod = Tool(ToolDef.RodId), shovel = Tool(ToolDef.ShovelId);
            CarriableBucket tote = Bucket("container.tote", 2);
            Take(rod);
            Assert.AreEqual(CarryRefusal.OneOfThoseAlready, _hands.TryPickUp(shovel));
            Take(tote);
            Assert.AreEqual(CarryRefusal.HandsFull, _hands.TryPickUp(shovel));
            Assert.AreEqual(CarryRefusal.None, _hands.TryPlace(tote));
            Assert.AreSame(rod, _hands.Slung);
            Assert.AreEqual(CarryRefusal.OneOfThoseAlready, _hands.TryPickUp(shovel), "the one on his back counts");
        }

        [Test]
        public void A_tool_that_does_not_go_on_the_back_is_refused_as_before()
        {
            Take(Tool("tool.rake", goesOnBack: false));
            Assert.AreEqual(CarryRefusal.NeedsBothHands, _hands.TryPickUp(Bucket("container.tote", 2)));
            Assert.IsNull(_hands.Slung);
        }

        [Test]
        public void It_stays_there_while_things_go_up_and_down_until_it_is_asked_for()
        {
            CarriableTool rod = Tool(ToolDef.RodId);
            CarriableBucket bucket = Bucket("container.bucket");
            Take(rod);
            Take(bucket);
            CarriableCatch fish = CarriableCatch.Create(Fish(1.2f), null, null);
            _spawned.Add(fish.gameObject);
            Take(fish);
            Assert.IsFalse(_hands.CanTakeDown, "no hand is free");
            Assert.IsFalse(_hands.TakeDown());
            for (int i = 0; i < 4; i++)
            {
                Assert.AreEqual(CarryRefusal.None, _hands.TryPlace(bucket));
                Assert.AreSame(rod, _hands.Slung, "a free hand alone does not bring it");
                Take(bucket);
                Assert.AreSame(rod, _hands.Slung);
            }
            Assert.AreEqual(CarryRefusal.None, _hands.TryPlace(bucket));
            Assert.IsTrue(_hands.TakeDown());
            Assert.IsNull(_hands.Slung);
            Assert.AreNotEqual(CarryHandSide.None, _hands.Slots.SideOf(rod));
            Assert.AreNotEqual(CarryHandSide.None, _hands.Slots.SideOf(fish), "the fish keeps its hand");
        }

        [Test]
        public void A_big_fish_landed_puts_the_rod_on_his_back_and_gives_it_back_when_it_goes()
        {
            var config = ScriptableObject.CreateInstance<GameConfig>();
            _spawned.Add(config);
            GameServices.Config = config;
            CarriableTool rod = Tool(ToolDef.RodId);
            Take(rod);
            CatchItem big = Fish(40f);
            Assert.IsTrue(HandSlots.NeedsBothHands(CatchSize.LengthMeters(big), GameServices.MaxOneHandFishLengthMeters), "harness: a fish for both arms");
            Assert.IsTrue(_hands.TryPutInHand(big));
            Assert.AreSame(rod, _hands.Slung);
            Assert.IsTrue(_hands.TryTakeFromHand(out _));
            Assert.IsNull(_hands.Slung);
            Assert.AreNotEqual(CarryHandSide.None, _hands.Slots.SideOf(rod));
        }

        [Test]
        public void For_a_ride_it_goes_there_at_once()
        {
            Assert.IsFalse(_hands.PutLongToolOnBack(atOnce: true), "nothing to put there");
            CarriableTool shovel = Tool(ToolDef.ShovelId);
            Take(shovel);
            Assert.IsTrue(_hands.PutLongToolOnBack(atOnce: true));
            Assert.AreSame(shovel, _hands.Slung);
            Assert.IsTrue(_hands.Slots.IsEmpty);
        }
    }
}
