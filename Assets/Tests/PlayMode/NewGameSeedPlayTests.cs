#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using HiddenHarbours.App;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using HiddenHarbours.Vehicles;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// New games in the running game, on its own save service and St Peters' own scene: each is on the seed drawn for
    /// it from the first frame, the parked trucks and the neighbours take it up, and a load goes back to the old one.
    /// </summary>
    public sealed class NewGameSeedPlayTests
    {
        const string Plates = "NewGameSeed";
        static readonly FieldInfo PaintSeed = typeof(ParkedVehicle).GetField("_paintSeed", BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly FieldInfo PlannedSeed = typeof(VillagerRoutine).GetField("_plannedSeed", BindingFlags.Instance | BindingFlags.NonPublic);

        WharfNightStage _stage;
        ISaveService _saveBefore;
        SaveService _save;
        GameObject _made;

        [UnityTest]
        public IEnumerator EachNewGame_IsOnItsOwnSeed_AndALoadGoesBack()
        {
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must not touch the player's save");
            Assert.AreEqual(WorldSeeds.Authored, WorldSeeds.FixedSeed, "a run's new games are on the authored seed unless a test says otherwise");
            _saveBefore = GameServices.Save;
            _save = _saveBefore as SaveService;
            if (_save == null)
            {
                _save = Object.FindAnyObjectByType<SaveService>();
                if (_save == null) _save = (_made = new GameObject("save")).AddComponent<SaveService>();
                GameServices.Save = _save;
            }
            string file = _save.SavePath;
            Assert.AreEqual(SaveStore.ActivePath, file);
            _stage = new WharfNightStage("StPeters", Plates, 180);
            yield return _stage.Load();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None)) opening.enabled = false;
            var world = GameServices.Environment as EnvironmentService;
            Assert.IsNotNull(world);

            double late = 20 * 24 * GameServices.SecondsPerDay / 24.0;
            Vector2 first = default;
            foreach (int seed in new[] { 777, 888 })
            {
                ShellFlow.EnterTitle();
                using (WorldSeeds.Fix(seed)) ShellFlow.StartNewGame();
                Assert.AreEqual(seed, world.WorldSeed, "from the moment it is begun");
                foreach (var opening in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None)) opening.enabled = false;
                for (int i = 0; i < 30; i++) yield return null;
                Assert.AreEqual(seed, SaveStore.Read(file).WorldSeed);
                foreach (var parked in Object.FindObjectsByType<ParkedVehicle>(FindObjectsSortMode.None))
                    if (ParkedVehicle.NeedsWorldSeed(parked.Vehicle, null) && (int)PaintSeed.GetValue(parked) != 0)
                        Assert.AreEqual(seed, (int)PaintSeed.GetValue(parked), parked.name + " wears another game's paint");
                int planned = 0;
                foreach (var villager in Object.FindObjectsByType<VillagerRoutine>(FindObjectsSortMode.None))
                    if (villager.Today != null) { planned++; Assert.AreEqual(seed, (int)PlannedSeed.GetValue(villager), villager.name + " walks another game's day"); }
                Assert.Greater(planned, 5, "the neighbours are about");
                if (seed == 777) first = world.WaveWindAt(late).Wind;
                else Assert.AreNotEqual(first, world.WaveWindAt(late).Wind, "another game, another sky");
            }

            string kept = SaveStore.KeptPath(file, 1);
            Assert.AreEqual(777, SaveStore.Read(kept).WorldSeed, "the game before is beside the save");
            ShellFlow.EnterTitle();
            _save.Open(kept);
            Assert.AreEqual(777, world.WorldSeed, "loaded: its own seed, before the world is entered");
            ShellFlow.ContinueGame();
            yield return null;
            Assert.AreEqual(first, world.WaveWindAt(late).Wind, "and its own sky");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            ShellFlow.Reset();
            if (_save != null) _save.Open(SaveStore.ActivePath);
            GameServices.Save = _saveBefore;
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
            if (_made != null) Object.Destroy(_made);
        }
    }
}
#endif