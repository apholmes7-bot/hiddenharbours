using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>Save v36: the switch of each of his boats' cabin lights comes back as he left it (ADR 0072). The save is
    /// held in memory; nothing is read from or written to a disk.</summary>
    public class CabinLightsSaveTests
    {
        const string Dory = "boat.dory", Punt = "boat.punt";

        sealed class MemorySave : ISaveService
        {
            public MemorySave(SaveData data) { Current = data; }
            public SaveData Current { get; }
            public bool GetFlag(string key) => false;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        sealed class Lights : ICabinLightsOutlet
        {
            public CabinLightSwitchSetting Last;
            public bool TryReadLit(out bool lit) { lit = Last == CabinLightSwitchSetting.On; return true; }
            public void Apply(CabinLightSwitchSetting setting) => Last = setting;
        }

        readonly List<GameObject> _made = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            SaveData save = SaveMigration.NewGame();
            save.OwnedBoats = new List<string> { Dory, Punt };
            save.ActiveHullId = Dory;
            GameServices.Save = new MemorySave(save);
        }

        [TearDown]
        public void TearDown()
        {
            GameServices.Reset();
            foreach (GameObject go in _made) if (go != null) Object.DestroyImmediate(go);
            _made.Clear();
        }

        (CabinLightSwitchboard board, Lights lights) Board(string boat, bool his = true)
        {
            var go = new GameObject("Boat");
            _made.Add(go);
            if (his) go.AddComponent<OwnedFleet>();
            var board = go.AddComponent<CabinLightSwitchboard>();
            var lights = new Lights();
            board.SetOutlet(lights);
            board.BeginBoat(boat);
            return (board, lights);
        }

        static SaveData CloseAndOpen()
        {
            SaveData back = SaveSerialization.FromJson(SaveSerialization.ToJson(GameServices.Save.Current));
            GameServices.Save = new MemorySave(back);
            return back;
        }

        [Test]
        public void EachBoatsSwitch_IsAsHeLeftIt_AfterALoad()
        {
            var (board, _) = Board(Dory);
            board.Throw("helm");                                    // the dory's on
            board.BeginBoat(Punt);
            board.Throw("helm");
            board.Throw("helm");                                    // the punt's on, then off
            CloseAndOpen();
            var (dorys, lit) = Board(Dory);
            Assert.AreEqual(CabinLightSwitchSetting.On, dorys.Setting);
            Assert.AreEqual(CabinLightSwitchSetting.On, lit.Last, "and the lights are told");
            dorys.BeginBoat(Punt);
            Assert.AreEqual(CabinLightSwitchSetting.Off, dorys.Setting);
            Assert.AreEqual(CabinLightSwitchSetting.Off, lit.Last);
        }

        [Test]
        public void AnotherGameLoaded_ForgetsWhatWasPressedInTheLast([Values] bool herOwnRow)
        {
            var (board, lights) = Board(Dory);
            board.Throw("helm");
            SaveData other = SaveMigration.NewGame();
            other.OwnedBoats = new List<string> { Dory };
            if (herOwnRow) BoatLightsRows.Write(other, Dory, BoatLightsRows.Off);
            GameServices.Save = new MemorySave(other);
            board.OnGameLoaded(new GameLoaded());
            Assert.AreEqual(herOwnRow ? CabinLightSwitchSetting.Off : CabinLightSwitchSetting.Auto, board.Setting);
            Assert.AreEqual(board.Setting, lights.Last);
            Assert.AreEqual(herOwnRow ? 1 : 0, other.BoatLights.Count);
        }

        [Test]
        public void ASkippersBoatOfTheSameKind_NeitherReadsNorWritesHis()
        {
            BoatLightsRows.Write(GameServices.Save.Current, Dory, BoatLightsRows.Off);
            var (skippers, _) = Board(Dory, his: false);
            Assert.AreEqual(CabinLightSwitchSetting.Auto, skippers.Setting);
            skippers.Throw("helm");
            Assert.AreEqual(BoatLightsRows.Off, BoatLightsRows.Of(GameServices.Save.Current, Dory));
        }

        [Test]
        public void EveryOlderSave_HasNoSwitchPressed_AndBrokenRowsAreDropped()
        {
            Assert.AreEqual((BoatLightsRows.Untouched, BoatLightsRows.On, BoatLightsRows.Off),
                ((int)CabinLightSwitchSetting.Auto, (int)CabinLightSwitchSetting.On, (int)CabinLightSwitchSetting.Off));
            for (int version = 0; version < 36; version++)
            {
                SaveData old = SaveSerialization.FromJson("{\"SchemaVersion\":" + version + ",\"ActiveHullId\":\"" + Dory + "\"}");
                Assert.IsNotNull(old.BoatLights, "from " + version);
                Assert.IsEmpty(old.BoatLights, "from " + version);
            }
            SaveData save = GameServices.Save.Current;
            BoatLightsDto Row(string boat, int setting) => new BoatLightsDto { BoatId = boat, Setting = setting };
            save.BoatLights = new List<BoatLightsDto> { null, Row("", 1), Row(Dory, 0), Row(Dory, 7), Row(Dory, 2), Row(Dory, 1), Row("boat.not_his", 1) };
            SaveMigration.Migrate(save);
            Assert.AreEqual(1, save.BoatLights.Count);
            Assert.AreEqual(BoatLightsRows.Off, BoatLightsRows.Of(save, Dory));
        }
    }
}
