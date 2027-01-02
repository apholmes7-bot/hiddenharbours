#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// A save of version 35, written by the game itself: two cod on ice in the dory with the lid on, a bucket with a
    /// fish on her deck, a shovel in his hand, the quad moved, money, pots, bait, ice and a note. Opened through the
    /// title, all of it is there, and still there when it has been written in the new form and opened again.
    /// </summary>
    public class AnOlderSaveOpensPlayTests
    {
        const string File35 = "Assets/Tests/EditMode/Fixtures/OldSaves/StPetersVersion35.json";
        const string Dory = "boat.dory", Cod = "fish.atlantic_cod", Pail = "container.st_peters.bucket";

        string _path, _previousPath;
        SaveService _saveService;

        [SetUp]
        public void SetUp()
        {
            _path = Path.Combine(Path.GetTempPath(), "hh_old_save_" + Guid.NewGuid().ToString("N"), "fixture.json");
            Directory.CreateDirectory(Path.GetDirectoryName(_path));
            _previousPath = System.Environment.GetEnvironmentVariable(SaveStore.TestRunSaveVariable);
            Assert.IsNotEmpty(_previousPath, "the test runner must redirect saves before the fixture starts");
            System.Environment.SetEnvironmentVariable(SaveStore.TestRunSaveVariable, _path);
            GameServices.CatchFactory ??= new SpeciesCatchItemFactory();     // an earlier fixture's reset clears it
            _saveService = Object.FindAnyObjectByType<SaveService>();
            Assert.IsNotNull(_saveService, "the running game's save service must be available");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            ShellPause.Resume();
            ShellRestart.DestroyPersistentCore();
            yield return null;
            Scene empty = SceneManager.CreateScene("AfterOldSave" + Time.frameCount);
            SceneManager.SetActiveScene(empty);
            foreach (string name in new[] { "EastWater", "StPeters" })
            {
                Scene scene = SceneManager.GetSceneByName(name);
                if (scene.IsValid() && scene.isLoaded) yield return HiddenHarbours.Tests.Support.SceneSettle.Unload(scene);
            }
            GameServices.Reset();
            ShellFlow.Reset();
            System.Environment.SetEnvironmentVariable(SaveStore.TestRunSaveVariable, _previousPath);
            if (_saveService != null && !string.IsNullOrEmpty(_previousPath))
            {
                _saveService.Open(_previousPath);
                GameServices.Save = _saveService;
            }
        }

        void Write(SaveData save) => File.WriteAllText(_path, SaveSerialization.ToJson(save));

        static string Now => SaveSerialization.ToJson(GameServices.Save.Current);

        /// <summary>The game as it is started: the island behind the title, with the file read.</summary>
        IEnumerator StartAtTheTitle()
        {
            ShellRestart.DestroyPersistentCore();
            yield return null;
            _saveService.Open(_path);
            GameServices.Save = _saveService;
            string read = Now;
            LogAssert.ignoreFailingMessages = true;
            yield return HiddenHarbours.Tests.Support.SceneSettle.Load("StPeters", LoadSceneMode.Single);
            for (int i = 0; i < 40; i++) yield return null;
            Assert.IsTrue(ShellFlow.AtTitle, "the title is up");
            Assert.AreEqual(read, Now, "nothing of the save has changed while the title is up");
        }

        static IEnumerator Continue()
        {
            ShellFlow.ContinueGame();
            for (int i = 0; i < 6; i++) yield return null;
            LogAssert.ignoreFailingMessages = false;
        }

        static CarryHands Hands => Object.FindFirstObjectByType<CarryHands>();
        static OwnedFleet Fleet => Object.FindFirstObjectByType<OwnedFleet>(FindObjectsInactive.Include);

        static T Thing<T>(string id) where T : MonoBehaviour => Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Single(t => t is ISavedCarriable s && s.SaveInstanceId == id);

        static ParkedVehicle Quad => Object.FindObjectsByType<ParkedVehicle>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Single(v => v.InstanceId == "vehicle.st_peters_quad");

        // The clock and his hunger go on; what he owns and where it stands does not.
        static readonly string[] Kept =
        {
            "OwnedBoats", "RepairedBoats", "OwnedLicenses", "OwnedGear", "PotStock", "BaitStock", "SupplyStock", "PlayerNotes",
            "HullFuel", "HullInstruments", "StoredContainers", "Pallets", "PotStacks", "RodFittings", "PlacedTraps", "PlayerClothing",
        };

        static string Written(SaveData save, string field)
        {
            var text = new System.Text.StringBuilder();
            foreach (object row in (IEnumerable)typeof(SaveData).GetField(field).GetValue(save))
                text.Append(row is string s ? s : JsonUtility.ToJson(row)).Append('\n');
            return text.ToString();
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator ASaveOfVersion35_OpensWithEverythingInItsPlace()
        {
            string old = File.ReadAllText(File35);
            SaveData was = JsonUtility.FromJson<SaveData>(old);     // as it stands in the file, no step run on it
            Assert.AreEqual(35, was.SchemaVersion);
            File.WriteAllText(_path, old);
            RoadVehicleRowDto quad = was.RoadVehicles.Single(r => r.VehicleInstanceId == "vehicle.st_peters_quad");
            string inHand = was.HeldItems.Single().InstanceId;
            int oldCodLeft = was.BoatHoldCatch.Sum(c => c.Quantity);
            Assert.AreEqual(2, oldCodLeft);

            for (int time = 1; time <= 2; time++)
            {
                string when = time == 1 ? "opened from the old file" : "written anew and opened again";
                yield return StartAtTheTitle();
                yield return Continue();
                SaveData now = GameServices.Save.Current;
                Assert.AreEqual(SaveMigration.CurrentVersion, now.SchemaVersion, when);
                Assert.AreEqual(was.Money, now.Money, when);
                Assert.AreEqual(was.WorldSeed, now.WorldSeed, when);
                Assert.AreEqual(Dory, now.ActiveHullId, when);
                foreach (SaveFlag flag in was.OnboardingFlags)
                    Assert.AreEqual(flag.Value, now.OnboardingFlags.Single(f => f.Key == flag.Key).Value, when + ": " + flag.Key);
                foreach (string field in Kept) Assert.AreEqual(Written(was, field), Written(now, field), when + ": " + field);

                Assert.AreEqual(Dory, Fleet.GetComponent<BoatController>().Hull.Id, when);
                var hold = Fleet.GetComponent<ShipHold>();
                Assert.AreEqual(2, hold.UsedUnits, when + ": the cod in the dory");
                Assert.IsTrue(hold.Items.All(c => c.Freshness.Mode == StorageMode.Ambient), when + ": an older save did not know the ice; fish on none do not keep for ever");
                Assert.IsFalse(Fleet.GetComponent<DeckIceBox>().ProtectionActive, when);
                var pail = Thing<CarriableBucket>(Pail);
                Assert.IsTrue(Fleet.GetComponent<DeckSetDownHost>().Holds(pail), when + ": the bucket on her deck");
                Assert.AreEqual(1, pail.UsedUnits, when + ": with its fish");
                CarriableTool held = Thing<CarriableTool>(inHand);
                Assert.IsTrue(held.IsCarried, when + ": the shovel in his hand");
                Assert.Less(Vector2.Distance(new Vector2(quad.X, quad.Y), Quad.transform.position), 0.1f, when + ": the quad where he left her");
                GameServices.Save.Save();
            }

            // Ice put in now is kept.
            Assert.IsTrue(Fleet.GetComponent<DeckIceBox>().TryAddIce(1));
            double ends = Fleet.GetComponent<DeckIceBox>().ProtectionEndsAtGameSeconds;
            GameServices.Save.Save();
            yield return StartAtTheTitle();
            yield return Continue();
            Assert.AreEqual(ends, Fleet.GetComponent<DeckIceBox>().ProtectionEndsAtGameSeconds, 0.01, "the ice is still in her");
            Assert.IsTrue(Fleet.GetComponent<ShipHold>().Items.All(c => c.Freshness.Mode == StorageMode.Iced), "and the cod on it");
        }
    }
}
#endif
