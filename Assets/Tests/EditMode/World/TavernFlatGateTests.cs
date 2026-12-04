using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.World.EditMode
{
    /// <summary>
    /// <b>The keeper's flat opens with the keeper's friendship</b> (owner 2026-12-04: "tavern flat should be
    /// visitible once player has relationship with tavern keeper"). The stair's up half asks the relationship
    /// seam how the player stands with the keeper; below the tavern's stage it says its closed line and stays
    /// put, at or above it, it climbs. The stage is the tavern's data, not a number here.
    /// </summary>
    public class TavernFlatGateTests
    {
        const string KeeperId = "npc.test_keeper";
        const string Local = InteractActor.LocalPlayerKey;
        readonly List<Object> _spawned = new();
        readonly List<string> _notices = new();
        System.Action<DevNotice> _listen;

        [SetUp]
        public void SetUp()
        {
            _listen = n => _notices.Add(n.Text);
            EventBus.Subscribe(_listen);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe(_listen);
            _notices.Clear();
            foreach (Object o in _spawned) if (o != null) Object.DestroyImmediate(o);
            _spawned.Clear();
        }

        sealed class StandsAt : IRelationshipService
        {
            readonly RelationshipStage _stage;
            public StandsAt(RelationshipStage stage) { _stage = stage; }
            public RelationshipStage Stage(string a, string b) =>
                (a == RelationshipGraph.PlayerId && b == KeeperId) || (b == RelationshipGraph.PlayerId && a == KeeperId)
                    ? _stage : RelationshipStage.Stranger;
            public bool Record(in RelationshipEvent e) => false;
            public int ApplyDay() => 0;
        }

        TavernDef Def(RelationshipStage opensAt = RelationshipStage.Acquaintance)
        {
            var keeper = Keep(ScriptableObject.CreateInstance<NpcDef>());
            keeper.Id = KeeperId;
            var def = Keep(ScriptableObject.CreateInstance<TavernDef>());
            def.Keeper = keeper;
            def.KeeperStaffed = true;
            def.FlatOpensAtStage = opensAt;
            def.FlatClosedLine = "Not yet.";
            return def;
        }

        [TestCase(RelationshipStage.Rival)]
        [TestCase(RelationshipStage.Strained)]
        [TestCase(RelationshipStage.Stranger)]
        public void BelowTheTaverns_Stage_TheFlatIsClosed(RelationshipStage stage) =>
            Assert.That(TavernFlatGate.LetsThrough(Def(), new StandsAt(stage), Local), Is.False);

        [TestCase(RelationshipStage.Acquaintance)]
        [TestCase(RelationshipStage.Friend)]
        [TestCase(RelationshipStage.Close)]
        public void AtTheStage_OrWarmer_TheFlatIsOpen(RelationshipStage stage) =>
            Assert.That(TavernFlatGate.LetsThrough(Def(), new StandsAt(stage), Local), Is.True);

        [Test]
        public void TheStageIsTheTavernsData_NotANumberInCode()
        {
            Assert.That(Keep(ScriptableObject.CreateInstance<TavernDef>()).FlatOpensAtStage, Is.EqualTo(RelationshipStage.Acquaintance),
                        "the lowest warm tier by default (the owner named none)");
            TavernDef stricter = Def(RelationshipStage.Friend);
            Assert.That(TavernFlatGate.LetsThrough(stricter, new StandsAt(RelationshipStage.Acquaintance), Local), Is.False);
            Assert.That(TavernFlatGate.LetsThrough(stricter, new StandsAt(RelationshipStage.Friend), Local), Is.True);
        }

        [Test]
        public void ATavernWithNoKeeper_KeepsItsStairOpen()
        {
            var def = Keep(ScriptableObject.CreateInstance<TavernDef>());
            Assert.That(TavernFlatGate.LetsThrough(def, new StandsAt(RelationshipStage.Stranger), Local), Is.True);
            Assert.That(TavernFlatGate.LetsThrough(null, new StandsAt(RelationshipStage.Stranger), Local), Is.True);
        }

        [Test]
        public void AShutGate_AnswersThePressWithItsLine_AndTheStairDoesNotMove()
        {
            IRelationshipService before = GameServices.Relationships;
            try
            {
                GameServices.Relationships = new StandsAt(RelationshipStage.Stranger);
                (InteriorStair stair, BuildingInterior interior, TavernFlatGate gate) = StandStair();
                gate.Configure(Def());

                Assert.That(stair.Climb(InteractActor.LocalPlayerKey), Is.False);
                Assert.That(interior.Level, Is.EqualTo(0));
                Assert.That(_notices, Is.EqualTo(new[] { "Not yet." }), "the closed line, the way a shut door says so");
            }
            finally { GameServices.Relationships = before; }
        }

        [Test]
        public void AnOpenGate_SaysNothing_AndLeavesTheClimbToTheStair()
        {
            IRelationshipService before = GameServices.Relationships;
            try
            {
                GameServices.Relationships = new StandsAt(RelationshipStage.Acquaintance);
                (InteriorStair stair, _, TavernFlatGate gate) = StandStair();
                gate.Configure(Def());
                stair.Climb(InteractActor.LocalPlayerKey);   // this rig's house has no storey above, so the stair itself goes nowhere
                Assert.That(_notices, Does.Not.Contain("Not yet."), "an open gate never speaks");
            }
            finally { GameServices.Relationships = before; }
        }

        [Test]
        public void APressWithNoPlayerNamed_IsRefused()
        {
            Assert.That(TavernFlatGate.LetsThrough(Def(), new StandsAt(RelationshipStage.Close), null), Is.False);
            Assert.That(TavernFlatGate.LetsThrough(Def(), new StandsAt(RelationshipStage.Close), ""), Is.False);
        }

        [Test]
        public void AStairWithNoGate_IsOpen_AndOnlyAGateCanBeSet()
        {
            (InteriorStair stair, _, _) = StandStair(gated: false);
            Assert.That(stair.Gate, Is.Null);
            stair.SetGate(stair);   // a stair is not a gate
            Assert.That(stair.Gate, Is.Null, "anything but an IStairGate is refused");
        }

        (InteriorStair, BuildingInterior, TavernFlatGate) StandStair(bool gated = true)
        {
            var go = Keep(new GameObject("house"));
            var interior = go.AddComponent<BuildingInterior>();
            interior.Configure(shell: null, room: null, props: null, widthMetres: 6f, lengthMetres: 6f, facing: 0,
                               facings: 8, groundDepthScale: 0.6427876f, wallThicknessMetres: 0.3f,
                               doorwayWidthMetres: 1.4f);
            TavernFlatGate gate = gated ? go.AddComponent<TavernFlatGate>() : null;
            var stairGo = new GameObject("stair_up");
            stairGo.transform.SetParent(go.transform, false);
            var stair = stairGo.AddComponent<InteriorStair>();
            stair.Configure(interior, "fixture.test.stair_up", 0, 1, 1.2f, "You go up.");
            if (gate != null) stair.SetGate(gate);
            return (stair, interior, gate);
        }

        T Keep<T>(T o) where T : Object { _spawned.Add(o); return o; }
    }
}
