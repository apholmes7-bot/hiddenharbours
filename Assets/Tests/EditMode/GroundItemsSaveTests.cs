using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Player;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>A thing set down ashore is where he left it after a load</b> (save v35, ADR 0071). Each case plays a
    /// small world to a state, writes it through the file format, throws the world away, builds it again with
    /// everything at its scene spot, and lets the hands put the things back.
    /// </summary>
    public class GroundItemsSaveTests
    {
        const string Here = "region.test_here";
        const string There = "region.test_there";
        const string ShovelId = "tool.test_ground.shovel";
        const string PailId = "container.test_ground.pail";
        const string CanId = "fuelstore.test_ground.can";
        const string ClamId = "fish.soft_shell_clam";

        private readonly List<Object> _assets = new();
        private readonly List<GameObject> _world = new();
        private ToolDef _shovelDef;
        private FuelContainerDef _canDef;
        private CarryHands _hands;
        private CarriableTool _shovel;
        private CarriableBucket _pail;
        private CarriableFuelContainer _can;

        private sealed class HeldSave : ISaveService
        {
            public SaveData Current { get; set; } = SaveMigration.NewGame();
            public void Save() { }
            public bool GetFlag(string key) => false;
            public void SetFlag(string key, bool value) { }
        }

        private sealed class Clams : ICatchItemFactory
        {
            public bool TryCreate(string id, out CatchItem item)
            {
                item = new CatchItem(ClamId, "Soft-shell clam", FishCategory.InshoreGroundfish, 0.05f, 1, 0.3f, 1f,
                                     default);
                return id == ClamId;
            }
        }

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            ShellFlow.Reset();
            Interactables.Clear();
            SavedCarriables.Reset();
            GameServices.CatchFactory = new Clams();
            GameServices.Save = new HeldSave();
            GameServices.CurrentRegionId = Here;

            _shovelDef = ScriptableObject.CreateInstance<ToolDef>();
            _shovelDef.Id = "tool.shovel";
            _assets.Add(_shovelDef);
            _canDef = ScriptableObject.CreateInstance<FuelContainerDef>();
            _canDef.Id = "fuelstore.gas_jerry_s20";
            _canDef.Carriable = true;
            _canDef.Facings = 8;
            _canDef.CapacityLitres = 20f;
            _canDef.FillFractions = new[] { 0f, 0.25f, 0.5f, 0.75f, 1f };
            _assets.Add(_canDef);
            Build();
        }

        [TearDown]
        public void TearDown()
        {
            ThrowAway();
            foreach (Object o in _assets) Object.DestroyImmediate(o);
            _assets.Clear();
            SavedCarriables.Reset();
            GameServices.Reset();
            ShellFlow.Reset();
        }

        private GameObject Make(string name, Vector2 at)
        {
            var go = new GameObject(name);
            go.transform.position = at;
            _world.Add(go);
            return go;
        }

        private void Build()
        {
            GameObject hands = Make("Hands", Vector2.zero);
            hands.AddComponent<SpriteRenderer>();
            _hands = hands.AddComponent<CarryHands>();
            GameServices.Hands = _hands;

            GameObject shovel = Make("Shovel", new Vector2(2f, 1f));
            _shovel = shovel.AddComponent<CarriableTool>();
            _shovel.Configure(_shovelDef, shovel.AddComponent<SpriteRenderer>(), ShovelId);

            GameObject pail = Make("Pail", new Vector2(3f, 1f));
            _pail = pail.AddComponent<CarriableBucket>();
            _pail.Configure(20, pail.AddComponent<SpriteRenderer>(), PailId, null, 1);

            GameObject can = Make("Can", new Vector2(4f, 1f));
            var level = can.AddComponent<FuelLevelPresenter>();
            level.Container = _canDef;
            level.Fill = 1f;
            _can = can.AddComponent<CarriableFuelContainer>();
            _can.Configure(CanId);
        }

        private void ThrowAway()
        {
            foreach (GameObject go in _world) if (go != null) Object.DestroyImmediate(go);
            _world.Clear();
            SavedCarriables.Reset();   // as each thing's own OnDestroy does in play
        }

        private void SaveAndLoad(string wakesIn = Here)
        {
            SaveData save = GameServices.Save.Current;
            _hands.WriteHeld(save);
            _hands.WriteGround(save);
            string file = SaveSerialization.ToJson(save);
            ThrowAway();
            Build();
            GameServices.Save = new HeldSave { Current = SaveSerialization.FromJson(file) };
            GameServices.CurrentRegionId = wakesIn;
            _hands.KeepGround();
        }

        private void CarryTo(ICarriable thing, Vector2 at)
        {
            Assert.AreEqual(CarryRefusal.None, _hands.TryPickUp(thing));
            _hands.transform.position = at;
            Assert.AreEqual(CarryRefusal.None, _hands.TryPlace(thing));
        }

        [Test]
        public void ARodOrAShovelLiesWhereItWasSetDown_AndOneThatNeverMovedStaysHome()
        {
            CarryTo(_shovel, new Vector2(12f, -7f));
            SaveAndLoad();
            Assert.AreEqual(new Vector2(12f, -7f), (Vector2)_shovel.transform.position);
            Assert.AreEqual(new Vector2(3f, 1f), (Vector2)_pail.transform.position);
            Assert.AreEqual(1, GameServices.Save.Current.GroundItems.Count);
            SaveAndLoad();
            Assert.AreEqual(new Vector2(12f, -7f), (Vector2)_shovel.transform.position, "and after a second load");
        }

        [Test]
        public void TheCanKeepsWhatIsInIt_IncludingWhatWasPouredAfterItWasSetDown()
        {
            CarryTo(_can, new Vector2(6f, 6f));
            _can.GetComponent<FuelLevelPresenter>().Fill = 0f;
            SaveAndLoad();
            Assert.AreEqual(new Vector2(6f, 6f), (Vector2)_can.transform.position);
            Assert.AreEqual(0f, _can.GetComponent<FuelLevelPresenter>().Litres, 1e-3f);
        }

        [Test]
        public void ThePailIsMovedWithoutTouchingItsCatch()
        {
            CarryTo(_pail, new Vector2(8f, 2f));
            new Clams().TryCreate(ClamId, out CatchItem clam);
            Assert.IsTrue(_pail.TryAdd(clam));
            _hands.WriteGround(GameServices.Save.Current);
            _hands.KeepGround();
            Assert.AreEqual(1, _pail.UsedUnits);
            Assert.AreEqual(1, GameServices.Save.Current.GroundItems.Count);
        }

        [Test]
        public void TakenUpAgain_ItIsNoLongerOnTheGround()
        {
            CarryTo(_shovel, new Vector2(12f, -7f));
            Assert.AreEqual(CarryRefusal.None, _hands.TryPickUp(_shovel));
            Assert.IsEmpty(GameServices.Save.Current.GroundItems);
        }

        [Test]
        public void LeftInAnotherRegion_ItIsNotAlsoAtItsSceneSpot_AndIsThereWhenHeGoes()
        {
            GameServices.CurrentRegionId = There;
            CarryTo(_shovel, new Vector2(12f, -7f));
            SaveAndLoad(wakesIn: Here);
            Assert.IsFalse(_shovel.gameObject.activeInHierarchy, "out of sight while he is elsewhere");
            GameServices.CurrentRegionId = There;
            _hands.KeepGround();
            Assert.IsTrue(_shovel.gameObject.activeInHierarchy);
            Assert.AreEqual(new Vector2(12f, -7f), (Vector2)_shovel.transform.position);
            GameServices.CurrentRegionId = Here;
            _hands.KeepGround();
            Assert.AreEqual(1, GameServices.Save.Current.GroundItems.Count);
            SaveAndLoad(wakesIn: There);
            Assert.AreEqual(new Vector2(12f, -7f), (Vector2)_shovel.transform.position);
        }

        [Test]
        public void ASecondCopyOfAThingLeftAshore_IsTurnedAway()
        {
            CarryTo(_shovel, new Vector2(12f, -7f));
            GameObject copy = Make("Copy", Vector2.zero);
            var second = copy.AddComponent<CarriableTool>();
            second.Configure(_shovelDef, copy.AddComponent<SpriteRenderer>(), ShovelId);
            Assert.IsFalse(SavedCarriables.Register(second));
        }

        // ---- the file -------------------------------------------------------------------------------------

        [Test]
        public void AnOlderFileLoadsUnchanged_WithNothingOnTheGround()
        {
            SaveData save = SaveSerialization.FromJson("{\"SchemaVersion\":33,\"Money\":77,\"WorldSeed\":56," +
                "\"DeckItems\":[{\"DeckKey\":\"boat.dory\",\"KindId\":\"tool.rod\",\"InstanceId\":\"rod\",\"X\":0.5}]}");
            Assert.AreEqual(SaveMigration.CurrentVersion, save.SchemaVersion);
            Assert.AreEqual(77, save.Money);
            Assert.AreEqual(56, save.WorldSeed);
            Assert.AreEqual(0.5f, save.DeckItems[0].X);
            Assert.IsEmpty(save.GroundItems);
        }

        [Test]
        public void TheRepairKeepsOneThingInOnePlace_AndIsIdempotent()
        {
            SaveData save = SaveMigration.NewGame();
            save.DeckItems.Add(new DeckItemDto { DeckKey = "d", KindId = "tool.rod", InstanceId = "rod" });
            save.GroundItems.Add(null);
            save.GroundItems.Add(Row("rod"));
            save.GroundItems.Add(Row("pail"));
            save.GroundItems.Add(Row("pail"));
            save.GroundItems.Add(new GroundItemDto { RegionId = Here, KindId = "k", InstanceId = "bad", X = float.NaN });
            SaveMigration.Migrate(save);
            Assert.AreEqual(1, save.GroundItems.Count);
            Assert.AreEqual("pail", save.GroundItems[0].InstanceId);
            string once = SaveSerialization.ToJson(save);
            Assert.AreEqual(once, SaveSerialization.ToJson(SaveMigration.Migrate(save)));
        }

        [Test]
        public void TheListHasALimit_AndAKnownThingStillMovesWhenItIsFull()
        {
            SaveData save = SaveMigration.NewGame();
            for (int i = 0; i < GroundItemRows.Capacity; i++) Assert.IsTrue(GroundItemRows.Put(save, Row("t" + i)));
            Assert.IsFalse(GroundItemRows.Put(save, Row("one more")));
            GroundItemDto moved = Row("t3");
            moved.X = 9f;
            Assert.IsTrue(GroundItemRows.Put(save, moved));
            Assert.AreEqual(9f, GroundItemRows.Find(save, "t3").X);
            Assert.AreEqual(GroundItemRows.Capacity, save.GroundItems.Count);
        }

        private static GroundItemDto Row(string id) =>
            new GroundItemDto { RegionId = Here, KindId = "tool.rod", InstanceId = id, X = 1f, Y = 2f, Bearing = 90f };
    }
}
