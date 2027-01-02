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
    /// A skipper's boat carries him in on the first day, and another takes him out to work. Neither is his: the save
    /// the real game writes must not say so. The save is a file of the test's own.
    /// </summary>
    public class SkippersBoatIsNotHisPlayTests
    {
        const string Dory = "boat.dory";

        string _path, _previousPath;
        SaveService _saveService;

        [SetUp]
        public void SetUp()
        {
            _path = Path.Combine(Path.GetTempPath(), "hh_skippers_boat_" + Guid.NewGuid().ToString("N"), "fixture.json");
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
            Scene empty = SceneManager.CreateScene("AfterSkippersBoat" + Time.frameCount);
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

        /// <summary>The game as it is started: the island behind the title, with the file read.</summary>
        IEnumerator StartAtTheTitle()
        {
            ShellRestart.DestroyPersistentCore();
            yield return null;
            _saveService.Open(_path);
            GameServices.Save = _saveService;
            LogAssert.ignoreFailingMessages = true;
            yield return HiddenHarbours.Tests.Support.SceneSettle.Load("StPeters", LoadSceneMode.Single);
            for (int i = 0; i < 40; i++) yield return null;
            Assert.IsTrue(ShellFlow.AtTitle, "the title is up");
        }

        static IEnumerator Continue()
        {
            ShellFlow.ContinueGame();
            for (int i = 0; i < 6; i++) yield return null;
            LogAssert.ignoreFailingMessages = false;
        }

        static BoatController ArrivalBoat => Object.FindObjectsByType<BoatController>(FindObjectsSortMode.None)
            .FirstOrDefault(b => b.name.StartsWith("ArrivalBoat_", StringComparison.Ordinal));

        /// <summary>The first day of a new game, up to the moment the skipper has him aboard.</summary>
        IEnumerator BroughtOver()
        {
            Write(SaveMigration.NewGame());
            _saveService.Open(_path);
            SlipDoryStory.BeginForNewGame(_saveService);
            _saveService.Save();
            yield return StartAtTheTitle();
            yield return Continue();
            for (int i = 0; i < 900 && !(GameServices.OpeningCinematicRunning && ArrivalBoat != null); i++) yield return null;
            Assert.IsNotNull(ArrivalBoat, "he is being brought over");
            for (int i = 0; i < 10; i++) yield return null;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TheBoatThatBringsHimOver_IsNotWrittenDownAsHis()
        {
            yield return BroughtOver();
            Assert.IsEmpty(GameServices.Save.Current.OwnedBoats, "he owns no boat yet");
            Assert.AreEqual("", GameServices.Save.Current.ActiveHullId, "and none is the one he uses");
        }

        [Test]
        public void ARideOnSomebodysBoat_IsNotWrittenDown_AndHisOwnHelmIs()
        {
            SaveData save = SaveMigration.NewGame();
            save.OwnedBoats = new List<string> { Dory };
            save.ActiveHullId = Dory;
            Write(save);
            _saveService.Open(_path);
            EventBus.Publish(new ActiveBoatChanged("boat.cape_islander", 24f, 12.9f, passenger: true));
            CollectionAssert.AreEqual(new[] { Dory }, _saveService.Current.OwnedBoats);
            Assert.AreEqual(Dory, _saveService.Current.ActiveHullId);
            EventBus.Publish(new ActiveBoatChanged("boat.punt", 17f));
            Assert.AreEqual("boat.punt", _saveService.Current.ActiveHullId, "his own helm is written as before");
        }
    }
}
#endif
