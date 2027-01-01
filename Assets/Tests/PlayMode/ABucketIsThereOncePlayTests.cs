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
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// A bucket with a fish in it, in his hand, on his deck or on the ground, is there once after he has gone back to
    /// the title and pressed Continue, and so is the fish: in the world and in the save.
    /// </summary>
    public class ABucketIsThereOncePlayTests
    {
        const string Dory = "boat.dory", Cod = "fish.atlantic_cod", Pail = "container.st_peters.bucket";

        string _path, _previousPath;
        SaveService _saveService;

        [SetUp]
        public void SetUp()
        {
            _path = Path.Combine(Path.GetTempPath(), "hh_bucket_once_" + Guid.NewGuid().ToString("N"), "fixture.json");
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
            Scene empty = SceneManager.CreateScene("AfterBucketOnce" + Time.frameCount);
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

        public enum Left { InHisHand, OnTheDeck, Ashore }

        static List<CarriableBucket> Pails() => Object
            .FindObjectsByType<CarriableBucket>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(b => ((ISavedCarriable)b).SaveInstanceId == Pail).ToList();

        static CarryHands Hands => Object.FindFirstObjectByType<CarryHands>();
        static DeckSetDownHost Deck => Object.FindFirstObjectByType<OwnedFleet>(FindObjectsInactive.Include).GetComponent<DeckSetDownHost>();

        static int CodInTheWorld() =>
            Object.FindObjectsByType<ShipHold>(FindObjectsInactive.Include, FindObjectsSortMode.None).Sum(h => h.UsedUnits)
            + Object.FindObjectsByType<CarriableBucket>(FindObjectsInactive.Include, FindObjectsSortMode.None).Sum(b => b.UsedUnits);

        static int CodInTheSave() =>
            System.Text.RegularExpressions.Regex.Matches(Now, "\"SpeciesId\"\\s*:\\s*\"" + Cod + "\"").Count;

        [UnityTest, Timeout(300000)]
        public IEnumerator AfterTheTitle_TheBucketAndItsFish_AreThereOnce([Values] Left left)
        {
            SaveData save = SaveMigration.NewGame();
            save.OwnedBoats = new List<string> { Dory };
            save.RepairedBoats = new List<string> { Dory };
            save.ActiveHullId = Dory;
            save.OnboardingFlags.Add(new SaveFlag(ArrivalOpening.ArrivedFlagKey, true));
            Write(save);
            yield return StartAtTheTitle();
            yield return Continue();
            CarriableBucket pail = Pails().Single();
            Assert.IsTrue(GameServices.CatchFactory.TryCreate(Cod, out CatchItem fish));
            Assert.IsTrue(pail.TryAdd(fish));
            Assert.AreEqual(CarryRefusal.None, Hands.TryPickUp(pail));
            if (left == Left.Ashore) Assert.AreEqual(CarryRefusal.None, Hands.TryPlace(pail));
            if (left == Left.OnTheDeck)
            {
                Assert.IsTrue(Object.FindFirstObjectByType<ControlSwitcher>().WakeAboard(), "he is on her deck");
                for (int i = 0; i < 3; i++) yield return null;
                CarryRefusal refusal = Hands.TryPlace(pail);
                if (refusal != CarryRefusal.None) refusal = Hands.TryPlaceOnDeck(pail, Deck, new Vector3(0f, -0.4f, 0.3f), 0f);
                Assert.AreEqual(CarryRefusal.None, refusal, "it goes down on her deck");
                Assert.IsTrue(Deck.Holds(pail));
            }

            for (int time = 1; time <= 3; time++)
            {
                GameServices.Save.Save();
                Assert.AreEqual(1, CodInTheSave(), $"one fish in the save, time {time}");
                yield return StartAtTheTitle();
                yield return Continue();
                Assert.AreEqual(1, Pails().Count, $"one bucket, time {time}");
                Assert.AreEqual(1, CodInTheWorld(), $"one fish, time {time}");
                pail = Pails().Single();
                Assert.AreEqual(1, pail.UsedUnits, "and it is in the bucket");
                Assert.AreEqual(left == Left.OnTheDeck, Deck.Holds(pail), "on the deck or not, as he left it");
                Assert.AreEqual(left == Left.InHisHand, pail.IsCarried, "in his hand or not, as he left it");
            }
        }
    }
}
#endif
