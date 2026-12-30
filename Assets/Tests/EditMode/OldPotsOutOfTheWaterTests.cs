using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;
using HiddenHarbours.Fishing;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Older games saved every pot as St Peters'. One set at Nine Mile Creek can then lie on St Peters' land. It goes
    /// back to the locker with its bait, once. A pot that any tide covers is left alone. Run on both regions' real
    /// ground.
    /// </summary>
    public class OldPotsOutOfTheWaterTests
    {
        private const string Scenes = "Assets/_Project/Scenes/";
        private const string Home = "region.st_peters", Creek = "region.nine_mile_creek";
        private const float GridMetres = 4f, HalfWidth = 380f, HalfHeight = 260f;

        private sealed class Sea : IEnvironmentService
        {
            public float Level;
            public int WorldSeed => 4242;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => default;
            public float TideHeightAt(double totalSeconds) => Level;
            public float WaterLevelAt(double totalSeconds) => Level;
        }

        private sealed class Held : ISaveService
        {
            public Held(SaveData data) { Current = data; }
            public SaveData Current { get; }
            public bool GetFlag(string key) => false;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        private readonly List<string> _said = new();
        private Scene _home, _creek;
        private ITidalTerrain _homeGround, _creekGround;
        private TrapDef _pot;
        private BaitDef _bait;
        private Sea _sea;
        private GameObject _go;
        private PlacedTrapService _service;

        [OneTimeSetUp]
        public void OpenTheGround()
        {
            _home = EditorSceneManager.OpenScene(Scenes + "StPeters.unity", OpenSceneMode.Additive);
            _creek = EditorSceneManager.OpenScene(Scenes + "NineMileCreek.unity", OpenSceneMode.Additive);
            _homeGround = Ground<TidalTerrain>(_home);
            var painted = Ground<PaintedTidalTerrain>(_creek);
            painted.Map.Rebuild();
            _creekGround = painted;
        }

        [OneTimeTearDown]
        public void CloseTheGround()
        {
            EditorSceneManager.CloseScene(_creek, true);
            EditorSceneManager.CloseScene(_home, true);
        }

        private static T Ground<T>(Scene scene) where T : Component
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                T found = root.GetComponentInChildren<T>(true);
                if (found != null) return found;
            }
            Assert.Fail($"harness: {scene.name} has no {typeof(T).Name}");
            return null;
        }

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            ShellFlow.Reset();
            EventBus.Subscribe<DevNotice>(Hear);
            _said.Clear();
            _pot = AssetDatabase.LoadAssetAtPath<TrapDef>("Assets/_Project/Data/Traps/LobsterTrap.asset");
            foreach (string guid in AssetDatabase.FindAssets("t:BaitDef", new[] { "Assets/_Project/Data" }))
            {
                var bait = AssetDatabase.LoadAssetAtPath<BaitDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (bait.Id == _pot.RequiredBaitId) _bait = bait;
            }
            Assert.IsNotNull(_bait);
            _sea = new Sea { ActiveTideProfile = new TideProfile { MeanLevel = 0f, Amplitude = 2.2f, PhaseHours = 1f } };
            GameServices.Environment = _sea;
            _go = new GameObject("Pots");
            _service = _go.AddComponent<PlacedTrapService>();
            _service.Configure(new[] { _pot }, new[] { _bait }, null);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<DevNotice>(Hear);
            Object.DestroyImmediate(_go);
            GameServices.Reset();
        }

        private void Hear(DevNotice n) => _said.Add(n.Text);

        /// <summary>Water a pot could be set in at the creek at an ordinary tide, that is St Peters' dry land.</summary>
        private Vector2 CreekWaterOnHomeLand()
        {
            for (float y = -HalfHeight; y <= HalfHeight; y += GridMetres)
                for (float x = -HalfWidth; x <= HalfWidth; x += GridMetres)
                {
                    var at = new Vector2(x, y);
                    if (-_creekGround.ElevationAt(at) >= _pot.MinSoakDepthMeters && _homeGround.ElevationAt(at) > _sea.ActiveTideProfile.Amplitude)
                        return at;
                }
            Assert.Fail("harness: no creek water over St Peters' land");
            return default;
        }

        /// <summary>A save as the game wrote it before pots knew their region (schema 32), read by today's loader.</summary>
        private SaveData OldSave(Vector2 at)
        {
            var c = System.Globalization.CultureInfo.InvariantCulture;
            string row = "{\"InstanceId\":\"trap.lobster#5000.1\",\"TrapDefId\":\"" + _pot.Id + "\",\"PosX\":" + at.x.ToString(c) +
                         ",\"PosY\":" + at.y.ToString(c) + ",\"BaitId\":\"" + _bait.Id +
                         "\",\"PlacementGameTimeSeconds\":5000.0,\"Region\":\"" + Home + "\"}";
            return SaveSerialization.FromJson("{\"SchemaVersion\":32,\"WorldSeed\":4242,\"PlacedTraps\":[" + row +
                "],\"PotStock\":[{\"TrapDefId\":\"" + _pot.Id + "\",\"Count\":1}]}");
        }

        private int BaitHeld(SaveData save)
        {
            int n = 0;
            if (save.BaitStock != null) foreach (BaitStock b in save.BaitStock) if (b.BaitId == _bait.Id) n += b.Count;
            return n;
        }

        private void Load(SaveData save)
        {
            GameServices.Save = new Held(save);
            _service.RestoreFromSave(save);
        }

        private void Settle() { for (int i = 0; i < PlacedTrapService.SettleFrames + 2; i++) _service.TickSpots(); }

        private void Stand(string region, ITidalTerrain ground)
        {
            GameServices.CurrentRegionId = region;
            GameServices.TidalTerrain = ground;
            _service.OnRegionReported(new RegionReported(region));
        }

        [Test]
        public void AnOldCreekPotOnStPetersLand_ComesBackWithItsBait_Once()
        {
            SaveData save = OldSave(CreekWaterOnHomeLand());
            int baitBefore = BaitHeld(save);
            Load(save);
            Assert.AreEqual(0, PotLocker.AvailableCount(save, _pot.Id, 0), "stuck: it counts as set");
            Stand(Home, _homeGround);
            _service.TickSpots();
            Assert.AreEqual(1, save.PlacedTraps.Count, "not before the region has settled");

            Settle();
            Assert.AreEqual(0, save.PlacedTraps.Count);
            Assert.AreEqual(0, _service.Live.Count);
            Assert.AreEqual(1, PotLocker.OwnedCount(save, _pot.Id), "he owns as many as before");
            Assert.AreEqual(1, PotLocker.AvailableCount(save, _pot.Id, 0), "and can set it again");
            Assert.AreEqual(baitBefore + 1, BaitHeld(save));
            Assert.AreEqual(1, _said.Count, "told in one line");

            Load(SaveSerialization.FromJson(SaveSerialization.ToJson(save)));
            Settle();
            Assert.AreEqual(baitBefore + 1, BaitHeld(GameServices.Save.Current), "never twice");
            Assert.AreEqual(1, _said.Count);
        }

        [Test]
        public void NothingHappens_WhileItsRegionIsNotTheOneHeIsIn_OrIsNotReady()
        {
            SaveData save = OldSave(CreekWaterOnHomeLand());
            Load(save);
            Stand(Creek, _creekGround);
            Settle();
            Assert.AreEqual(1, save.PlacedTraps.Count, "he is at the creek; the row says St Peters");
            Stand(Home, null);
            Settle();
            Assert.AreEqual(1, save.PlacedTraps.Count, "St Peters without its ground yet");
            Stand(null, _homeGround);
            Settle();
            Assert.AreEqual(1, save.PlacedTraps.Count, "ground, but no region reported");
            Assert.IsEmpty(_said);
        }

        [Test]
        public void EverySpotAPotCanBeSetIn_IsLeftAlone_AtTheLowestTide()
        {
            GameServices.CurrentRegionId = Home;
            GameServices.TidalTerrain = _homeGround;
            float high = _sea.ActiveTideProfile.Amplitude;
            var save = OldSave(Vector2.zero);
            PlacedTrapDto row = save.PlacedTraps[0];
            save.PlacedTraps.Clear();
            int shoalAtLow = 0;
            for (float y = -HalfHeight; y <= HalfHeight; y += GridMetres)
                for (float x = -HalfWidth; x <= HalfWidth; x += GridMetres)
                {
                    float depth = high - _homeGround.ElevationAt(new Vector2(x, y));
                    // Around the shore is where it matters; the open floor is one depth.
                    if (depth < _pot.MinSoakDepthMeters || depth > _pot.MinSoakDepthMeters + 2f * high) continue;
                    if (depth - 2f * high < _pot.MinSoakDepthMeters) shoalAtLow++;
                    row.InstanceId = "trap.lobster#5000." + (save.PlacedTraps.Count + 2);
                    row.PosX = x;
                    row.PosY = y;
                    save.PlacedTraps.Add(row);
                }
            Assert.Greater(shoalAtLow, 0, "harness: spots a low tide leaves too shoal");
            int set = save.PlacedTraps.Count;
            _sea.Level = -high;
            Load(save);
            Stand(Home, _homeGround);
            Settle();
            Assert.AreEqual(set, save.PlacedTraps.Count);
            Assert.IsEmpty(_said);
        }
    }
}
