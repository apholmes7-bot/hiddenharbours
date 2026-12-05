using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Relationships slice 2: the day tick (<see cref="RelationshipDays"/> on <see cref="DayStarted"/>), the save
    /// binding (rows written after each day, laid over the seeds on <see cref="GameLoaded"/>), determinism, and the
    /// pace ordinary play reaches Acquaintance at by talking. The rig tests make their own ties and rules; the
    /// pace tests read the SHIPPED config, so a retune moves the expected day count with it.
    /// </summary>
    public class RelationshipDaysTests
    {
        private const string Keeper = "npc.keeper";
        private const string Ann = "npc.ann";
        private const string Bob = "npc.bob";
        private const string Player = RelationshipGraph.PlayerId;

        private static RelationshipStageThresholds Edges => new RelationshipStageThresholds
        {
            MinStrength = -100, MaxStrength = 100, RivalAtOrBelow = -40, StrainedAtOrBelow = -15,
            AcquaintanceFrom = 10, FriendFrom = 35, CloseFrom = 70,
        };

        private static RelationshipRule[] Rules => new[]
        {
            new RelationshipRule(RelationshipEventKind.Talked, 1, 1, false),
            new RelationshipRule(RelationshipEventKind.GiftLoved, 8, 8, false),
            new RelationshipRule(RelationshipEventKind.GiftDisliked, -3, 3, false),
            new RelationshipRule(RelationshipEventKind.Introduced, 12, 12, false),
        };

        private readonly List<UnityEngine.Object> _made = new List<UnityEngine.Object>();
        private readonly List<RelationshipStageChanged> _heard = new List<RelationshipStageChanged>();
        private void Hear(RelationshipStageChanged e) => _heard.Add(e);

        private sealed class FakeSave : ISaveService
        {
            public SaveData Current { get; set; } = SaveMigration.NewGame();
            public bool GetFlag(string key) => false;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        private sealed class BareRelationships : IRelationshipService
        {
            public int Applied;
            public RelationshipStage Stage(string a, string b) => RelationshipStage.Stranger;
            public bool Record(in RelationshipEvent e) => true;
            public int ApplyDay() { Applied++; return 0; }
        }

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            _heard.Clear();
            EventBus.Subscribe<RelationshipStageChanged>(Hear);
            RelationshipDays.Install();
        }

        [TearDown]
        public void TearDown()
        {
            RelationshipDays.Uninstall();
            EventBus.Unsubscribe<RelationshipStageChanged>(Hear);
            GameServices.Reset();
            foreach (UnityEngine.Object o in _made) UnityEngine.Object.DestroyImmediate(o);
            _made.Clear();
        }

        // ---- the day tick -------------------------------------------------------------------------------

        [Test]
        public void Midnight_AppliesTheDaysEvents_AndWritesTheWebIntoTheLiveSave()
        {
            RelationshipService service = Service(Tie("tie.ann__bob", Ann, Bob, 20));
            var save = new FakeSave();
            GameServices.Relationships = service;
            GameServices.Save = save;

            service.Record(new RelationshipEvent(RelationshipEventKind.GiftLoved, Player, Keeper));
            Assert.AreEqual(0, service.Graph.Strength(Player, Keeper), "recorded, not yet applied");

            EventBus.Publish(new DayStarted(2, Season.EarlySpring, 1));

            Assert.AreEqual(8, service.Graph.Strength(Player, Keeper));
            Assert.AreEqual(0, service.Graph.PendingCount);
            List<RelationshipPairState> rows = RelationshipSaveRows.Read(save.Current);
            Assert.AreEqual(2, rows.Count, "the seed and the new pair are both written");
            Assert.AreEqual(Ann, rows[0].A);
            Assert.AreEqual(20, rows[0].Strength);
            Assert.AreEqual(Keeper, rows[1].A, "ordinal order: npc.keeper sorts before player");
            Assert.AreEqual(Player, rows[1].B);
            Assert.AreEqual(8, rows[1].Strength);
        }

        [Test]
        public void Midnight_AnnouncesAStageCrossing_Once()
        {
            RelationshipService service = Service();
            GameServices.Relationships = service;
            service.Record(new RelationshipEvent(RelationshipEventKind.Introduced, Ann, Bob));

            EventBus.Publish(new DayStarted(2, Season.EarlySpring, 1));
            EventBus.Publish(new DayStarted(3, Season.EarlySpring, 1));

            Assert.AreEqual(1, _heard.Count, "a night slept through two midnights applies once");
            Assert.AreEqual(RelationshipStage.Acquaintance, _heard[0].To);
        }

        [Test]
        public void AServiceThatCannotBeSaved_IsStillTicked_AndTheSaveIsLeftAlone()
        {
            var bare = new BareRelationships();
            var save = new FakeSave();
            GameServices.Relationships = bare;
            GameServices.Save = save;

            EventBus.Publish(new DayStarted(2, Season.EarlySpring, 1));
            EventBus.Publish(new GameLoaded());

            Assert.AreEqual(1, bare.Applied);
            Assert.AreEqual(0, save.Current.RelationshipPairs.Count);
        }

        [Test]
        public void WithNoSave_TheTickStillApplies()
        {
            RelationshipService service = Service();
            Assert.AreEqual(0, RelationshipDays.ApplyDay(null, null));
            service.Record(new RelationshipEvent(RelationshipEventKind.Introduced, Ann, Bob));
            Assert.AreEqual(1, RelationshipDays.ApplyDay(service, null));
            Assert.AreEqual(12, service.Graph.Strength(Ann, Bob));
        }

        [Test]
        public void Install_IsARearm_NeverASecondSubscription()
        {
            RelationshipDays.Install();
            RelationshipDays.Install();
            var bare = new BareRelationships();
            GameServices.Relationships = bare;

            EventBus.Publish(new DayStarted(2, Season.EarlySpring, 1));

            Assert.AreEqual(1, bare.Applied);
            RelationshipDays.Uninstall();
            EventBus.Publish(new DayStarted(3, Season.EarlySpring, 1));
            Assert.AreEqual(1, bare.Applied, "uninstalled: deaf");
            Assert.IsFalse(RelationshipDays.IsInstalled);
        }

        // ---- the save binding ---------------------------------------------------------------------------

        [Test]
        public void TheWeb_SurvivesASaveAndALoad_ThroughTheJson()
        {
            RelationshipService played = Service(Tie("tie.ann__bob", Ann, Bob, 20));
            var save = new FakeSave();
            played.Record(new RelationshipEvent(RelationshipEventKind.GiftLoved, Player, Keeper));
            played.Record(new RelationshipEvent(RelationshipEventKind.GiftDisliked, Ann, Bob));
            RelationshipDays.ApplyDay(played, save.Current);

            SaveData loaded = SaveSerialization.FromJson(SaveSerialization.ToJson(save.Current));
            RelationshipService resumed = Service(Tie("tie.ann__bob", Ann, Bob, 20));
            GameServices.Relationships = resumed;
            GameServices.Save = new FakeSave { Current = loaded };
            EventBus.Publish(new GameLoaded());

            AssertSame(played.Snapshot(), resumed.Snapshot());
            Assert.AreEqual(17, resumed.Graph.Strength(Ann, Bob));
            Assert.AreEqual(played.Stage(Player, Keeper), resumed.Stage(Player, Keeper));
        }

        [Test]
        public void ASaveWithNoRows_LoadsEveryoneAsSeeded_AndDropsWhatThisSessionHad()
        {
            RelationshipService service = Service(Tie("tie.ann__bob", Ann, Bob, 20));
            GameServices.Relationships = service;
            service.Record(new RelationshipEvent(RelationshipEventKind.Introduced, Player, Keeper));
            service.ApplyDay();
            service.Record(new RelationshipEvent(RelationshipEventKind.Introduced, Player, Ann));
            GameServices.Save = new FakeSave();   // a new game, or a save from before v29

            EventBus.Publish(new GameLoaded());

            Assert.AreEqual(20, service.Graph.Strength(Ann, Bob), "the seed stands");
            Assert.AreEqual(0, service.Graph.Strength(Player, Keeper), "another game's standing is gone");
            Assert.AreEqual(0, service.Graph.PendingCount, "and so is its queue");
        }

        [Test]
        public void ASavedPair_BeatsItsSeed_AndASeedTheSaveNeverNamed_StandsAsAuthored()
        {
            RelationshipService service = Service(Tie("tie.ann__bob", Ann, Bob, 20), Tie("tie.bob__keeper", Bob, Keeper, 40));
            var save = SaveMigration.NewGame();
            RelationshipSaveRows.Write(save, new[] { new RelationshipPairState(Ann, Bob, -20) });

            RelationshipDays.Restore(service, save);

            Assert.AreEqual(-20, service.Graph.Strength(Ann, Bob));
            Assert.AreEqual(RelationshipStage.Strained, service.Stage(Bob, Ann));
            Assert.AreEqual(40, service.Graph.Strength(Bob, Keeper), "a tie added by a later build is seeded");
        }

        [Test]
        public void ASavedStrength_IsHeldToTheConfigsBounds()
        {
            RelationshipService service = Service();
            var save = SaveMigration.NewGame();
            RelationshipSaveRows.Write(save, new[] { new RelationshipPairState(Ann, Bob, 999) });
            RelationshipDays.Restore(service, save);
            Assert.AreEqual(100, service.Graph.Strength(Ann, Bob));
        }

        [Test]
        public void TheStairGateRead_KeepsItsShape_AndSeesTheLoadedStage()
        {
            RelationshipService service = Service();
            var save = SaveMigration.NewGame();
            RelationshipSaveRows.Write(save, new[] { new RelationshipPairState(Keeper, Player, 10) });
            GameServices.Relationships = service;
            GameServices.Save = new FakeSave { Current = save };

            EventBus.Publish(new GameLoaded());

            IRelationshipService read = GameServices.Relationships;
            Assert.AreEqual(RelationshipStage.Acquaintance, read.Stage(RelationshipGraph.PlayerId, Keeper));
        }

        // ---- determinism --------------------------------------------------------------------------------

        [Test]
        public void SameSeedsAndSameEvents_GiveTheSameWeb_WhateverOrderTheyWereRecorded()
        {
            var events = new[]
            {
                new RelationshipEvent(RelationshipEventKind.Talked, Player, Keeper),
                new RelationshipEvent(RelationshipEventKind.GiftLoved, Player, Ann),
                new RelationshipEvent(RelationshipEventKind.Talked, Keeper, Player),
                new RelationshipEvent(RelationshipEventKind.GiftDisliked, Ann, Bob),
                new RelationshipEvent(RelationshipEventKind.Introduced, Bob, Keeper),
            };
            RelationshipService a = Service(Tie("tie.ann__bob", Ann, Bob, 20));
            RelationshipService b = Service(Tie("tie.ann__bob", Ann, Bob, 20));
            var saveA = SaveMigration.NewGame();
            var saveB = SaveMigration.NewGame();

            for (int day = 0; day < 6; day++)
            {
                for (int i = 0; i < events.Length; i++) a.Record(events[i]);
                for (int i = events.Length - 1; i >= 0; i--) b.Record(events[i]);
                RelationshipDays.ApplyDay(a, saveA);
                RelationshipDays.ApplyDay(b, saveB);
            }

            AssertSame(a.Snapshot(), b.Snapshot());
            Assert.AreEqual(SaveSerialization.ToJson(saveA), SaveSerialization.ToJson(saveB), "the saves match byte for byte");
        }

        // ---- the pace, on the SHIPPED config -------------------------------------------------------------

        [Test]
        public void TalkingToSomeoneEachDay_ReachesAcquaintance_AtTheConfigsPace()
        {
            var service = new RelationshipService();   // the shipped ties and config
            RelationshipRule talk = ShippedRule(RelationshipEventKind.Talked);
            int perDay = Math.Min(talk.PointsPerUnit, talk.CapPerPairPerDay);
            Assert.Greater(perDay, 0, "talk warms");
            int edge = service.Graph.Thresholds.AcquaintanceFrom;
            int expectedDays = (edge + perDay - 1) / perDay;
            Assert.Greater(expectedDays, 1, "the owner wants a grind, not an instant friend");

            int days = 0;
            while (service.Stage(Player, Keeper) < RelationshipStage.Acquaintance && days < 1000)
            {
                // Several conversations a day are worth one: the per-pair daily cap.
                for (int i = 0; i < 4; i++)
                    service.Record(new RelationshipEvent(RelationshipEventKind.Talked, Player, Keeper));
                RelationshipDays.ApplyDay(service, null);
                days++;
                if (days < expectedDays)
                    Assert.AreEqual(RelationshipStage.Stranger, service.Stage(Player, Keeper), "not yet, day " + days);
            }

            Assert.AreEqual(expectedDays, days);
            Assert.AreEqual(RelationshipStage.Acquaintance, service.Stage(Keeper, Player));
        }

        [Test]
        public void TheShippedPace_IsTenDaysOfTalk()
        {
            // The owner's number, pinned so a change to it is a reviewed change: one point a day for talk, and
            // Acquaintance from 10, is ten days of talking to the same person.
            RelationshipRule talk = ShippedRule(RelationshipEventKind.Talked);
            Assert.AreEqual(1, talk.PointsPerUnit);
            Assert.AreEqual(1, talk.CapPerPairPerDay);
            Assert.IsFalse(talk.CanMakeRival);
            Assert.AreEqual(10, new RelationshipService().Graph.Thresholds.AcquaintanceFrom);
        }

        [Test]
        public void ADayWithoutTalk_MovesNothing_SoMissedDaysOnlyDelay()
        {
            RelationshipService service = Service();
            for (int day = 0; day < 20; day++)
            {
                if (day % 2 == 0) service.Record(new RelationshipEvent(RelationshipEventKind.Talked, Player, Keeper));
                RelationshipDays.ApplyDay(service, null);
            }
            Assert.AreEqual(10, service.Graph.Strength(Player, Keeper), "ten talks over twenty days; no decay");
            Assert.AreEqual(RelationshipStage.Acquaintance, service.Stage(Player, Keeper));
        }

        // ---- helpers ------------------------------------------------------------------------------------

        private static RelationshipRule ShippedRule(RelationshipEventKind kind)
        {
            var config = Resources.Load<RelationshipConfig>(RelationshipService.ConfigPath);
            Assert.IsNotNull(config, "the shipped config loads from Resources/" + RelationshipService.ConfigPath);
            foreach (RelationshipRule rule in config.Rules)
                if (rule.Kind == kind) return rule;
            Assert.Fail("no shipped rule row for " + kind);
            return default;
        }

        private RelationshipService Service(params RelationshipTieDef[] ties)
            => new RelationshipService(() => ties, () => Config());

        private RelationshipTieDef Tie(string id, string a, string b, int strength)
        {
            var tie = ScriptableObject.CreateInstance<RelationshipTieDef>();
            tie.Id = id;
            tie.NpcA = a;
            tie.NpcB = b;
            tie.StartingStrength = strength;
            _made.Add(tie);
            return tie;
        }

        private RelationshipConfig Config()
        {
            var config = ScriptableObject.CreateInstance<RelationshipConfig>();
            config.Thresholds = Edges;
            config.Rules = Rules;
            _made.Add(config);
            return config;
        }

        private static void AssertSame(List<RelationshipPairState> expected, List<RelationshipPairState> actual)
        {
            Assert.AreEqual(expected.Count, actual.Count, "pair count");
            for (int i = 0; i < expected.Count; i++)
            {
                Assert.AreEqual(expected[i].A, actual[i].A, "pair " + i);
                Assert.AreEqual(expected[i].B, actual[i].B, "pair " + i);
                Assert.AreEqual(expected[i].Strength, actual[i].Strength, "pair " + i);
            }
        }
    }
}
