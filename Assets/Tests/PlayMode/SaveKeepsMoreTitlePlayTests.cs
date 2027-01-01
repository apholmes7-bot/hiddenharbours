#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.Tests.Support;
using HiddenHarbours.Vehicles;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// The machine he rides, over the way the game is really left and opened: quit, the title, Continue or New Game.
    /// The save is a file of the test's own. The island is loaded again by the test and not by the quit itself, with
    /// the same teardown of the world before it.
    /// </summary>
    public sealed class SaveKeepsMoreTitlePlayTests
    {
        const string Quad = "UtilityQuadAtTheStore";
        string _path, _previousPath;
        SaveService _save;

        [SetUp]
        public void SetUp()
        {
            _path = Path.Combine(Path.GetTempPath(), "hh_machines_title_" + Guid.NewGuid().ToString("N"), "fixture.json");
            Directory.CreateDirectory(Path.GetDirectoryName(_path));
            _previousPath = System.Environment.GetEnvironmentVariable(SaveStore.TestRunSaveVariable);
            Assert.IsNotEmpty(_previousPath, "the test runner must redirect saves before the fixture starts");
            System.Environment.SetEnvironmentVariable(SaveStore.TestRunSaveVariable, _path);
            _save = Object.FindAnyObjectByType<SaveService>();
            Assert.IsNotNull(_save, "the running game's save service must be available");
            SaveData arrived = SaveMigration.NewGame();
            arrived.OnboardingFlags.Add(new SaveFlag(ArrivalOpening.ArrivedFlagKey, true));
            File.WriteAllText(_path, SaveSerialization.ToJson(arrived));
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            ShellPause.Resume();
            ShellRestart.DestroyPersistentCore();
            yield return null;
            Scene empty = SceneManager.CreateScene("AfterMachinesTitle" + Time.frameCount);
            SceneManager.SetActiveScene(empty);
            foreach (string name in new[] { "EastWater", "StPeters" })
            {
                Scene scene = SceneManager.GetSceneByName(name);
                if (scene.IsValid() && scene.isLoaded) yield return SceneSettle.Unload(scene);
            }
            GameServices.Reset();
            ShellFlow.Reset();
            System.Environment.SetEnvironmentVariable(SaveStore.TestRunSaveVariable, _previousPath);
            if (_save != null && !string.IsNullOrEmpty(_previousPath))
            {
                _save.Open(_previousPath);
                GameServices.Save = _save;
            }
            string dir = Path.GetDirectoryName(_path);
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }

        /// <summary>The island behind the title, with the file read, as the game is started.</summary>
        IEnumerator ToTheTitle()
        {
            ShellRestart.DestroyPersistentCore();
            yield return null;
            _save.Open(_path);
            GameServices.Save = _save;
            LogAssert.ignoreFailingMessages = true;
            yield return SceneSettle.Load("StPeters", LoadSceneMode.Single);
            for (int i = 0; i < 40; i++) yield return null;
            Assert.IsTrue(ShellFlow.AtTitle, "the title is up");
        }

        /// <summary>What quitting to the title does before the world is put back.</summary>
        IEnumerator Quit()
        {
            GameServices.Save.Save();
            SleepFlow.Abandon();
            ShellPause.Resume();
            yield return ToTheTitle();
        }

        static IEnumerator Settle()
        {
            for (int i = 0; i < 10; i++) { yield return new WaitForFixedUpdate(); yield return null; }
        }

        static IEnumerator Continue()
        {
            ShellFlow.ContinueGame();
            yield return Settle();
            Assert.IsFalse(ShellFlow.AtTitle);
        }

        static ParkedVehicle TheQuad()
        {
            var all = Object.FindObjectsByType<ParkedVehicle>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                            .Where(v => v.InstanceId == "vehicle.st_peters_quad" || v.name == Quad).ToArray();
            Assert.AreEqual(1, all.Length, "one quad");
            return all[0];
        }

        static ControlSwitcher Controls => Object.FindFirstObjectByType<ControlSwitcher>();
        static Vector2 Him => GameServices.PlayerTransform.position;

        static void AssertStands(Vector2 at, float turn, string when)
        {
            Transform quad = TheQuad().transform;
            float off = Vector2.Distance(quad.position, at), turned = Mathf.Abs(Mathf.DeltaAngle(quad.eulerAngles.z, turn));
            TestContext.WriteLine($"{when}: off by {off:0.000} m, {turned:0.0} degrees");
            Assert.Less(off, 0.1f, when);
            Assert.Less(turned, 2f, when);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator QuitWhileRiding_ThenContinueTwice_ThenNewGame()
        {
            yield return ToTheTitle();
            Vector2 home = TheQuad().transform.position;
            float homeTurn = TheQuad().transform.eulerAngles.z;
            yield return Continue();
            AssertStands(home, homeTurn, "a game in which nobody touched her");

            ControlSwitcher controls = Controls;
            Assert.IsTrue(controls.TryEnterDriving(TheQuad().Door), "premise: he gets on");
            var hands = new HeldDriveInput();
            controls.ConfigureDriveInput(hands);
            foreach (float way in new[] { 1f, -1f })
            {
                hands.Set(way, 0.3f, false);
                for (int i = 0; i < 250 && Vector2.Distance(TheQuad().transform.position, home) < 4f; i++)
                    yield return new WaitForFixedUpdate();
            }
            Assert.Greater(Vector2.Distance(TheQuad().transform.position, home), 2f, "premise: he rode her away");
            Assert.AreEqual(ControlMode.Driving, controls.Mode, "premise: still riding when he quits");

            // Written and read off in one frame: she is moving.
            GameServices.Save.Save();
            Vector2 left = TheQuad().transform.position;
            float leftTurn = TheQuad().transform.eulerAngles.z;
            yield return ToTheTitle();
            AssertStands(left, leftTurn, "behind the title");
            yield return Continue();
            Assert.AreEqual(ControlMode.OnFoot, Controls.Mode, "he is on his feet");
            AssertStands(left, leftTurn, "Continue");

            yield return Quit();
            yield return Continue();
            AssertStands(left, leftTurn, "Continue again");

            yield return Quit();
            ShellFlow.StartNewGame();
            yield return Settle();
            AssertStands(home, homeTurn, "New Game");
            Assert.IsEmpty(GameServices.Save.Current.RoadVehicles, "the new game knows nothing of the old one's machines");
            GameServices.Save.Save();
            Assert.IsEmpty(SaveStore.Read(_path).RoadVehicles);
        }

        /// <summary>He has not slept yet, so he stands at the island's own spot after Continue, whatever he left on it.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator AMachineLeftWhereHeWakes_DoesNotHoldHim([Values("on the spot", "at the nearest door")] string where)
        {
            yield return ToTheTitle();
            yield return Continue();
            Vector2 spot = Him, put = spot;
            if (where == "at the nearest door")
            {
                Vector2 door = Object.FindObjectsByType<BuildingInterior>(FindObjectsSortMode.None)
                    .Select(b => b.DoorWorld).OrderBy(d => Vector2.Distance(d, spot)).First();
                put = door + Vector2.down * 1f;
                TestContext.WriteLine($"the nearest door is {Vector2.Distance(door, spot):0.0} m from him");
            }
            Transform quad = TheQuad().transform;
            quad.position = new Vector3(put.x, put.y, quad.position.z);
            quad.GetComponent<Rigidbody2D>().position = put;
            Physics2D.SyncTransforms();
            yield return Quit();
            yield return Continue();
            Assert.AreEqual(0f, Vector2.Distance(TheQuad().transform.position, put), 1.5f, "premise: she is there");
            TestContext.WriteLine($"{where}: he is {Vector2.Distance(Him, spot):0.00} m from the spot, she {Vector2.Distance(TheQuad().transform.position, put):0.00} m from hers");

            // He gets away from there on his feet.
            var walk = GameServices.PlayerTransform.GetComponent<PlayerWalkController>();
            var legs = new HeldWalkIntents();
            walk.ConfigureWalkInput(legs);
            Vector2 from = Him;
            float best = 0f;
            for (int k = 0; k < 8 && best < 2f; k++)
            {
                float a = k * Mathf.PI / 4f;
                legs.Set(new WalkIntents(new Vector2(Mathf.Cos(a), Mathf.Sin(a)), false, false, false));
                for (int i = 0; i < 75 && best < 2f; i++)
                {
                    yield return new WaitForFixedUpdate();
                    best = Mathf.Max(best, Vector2.Distance(Him, from));
                }
            }
            legs.Release();
            Assert.GreaterOrEqual(best, 2f, where + ": he cannot walk away");

            // And one of her sides is free, so he can get on and take her away from the door.
            VehicleDoor seat = TheQuad().Door;
            var sides = new List<Vector2> { seat.DoorWorldPosition };
            if (seat.HasAltDoor) sides.Add(seat.AltDoorWorldPosition);
            Assert.IsTrue(sides.Any(s => !Physics2D.OverlapCircleAll(s, 0.2f).Any(c => !c.isTrigger
                && !c.transform.IsChildOf(TheQuad().transform) && !c.transform.IsChildOf(GameServices.PlayerTransform))),
                where + ": nobody can get on her");
            yield return null;
            Assert.IsTrue(Controls.TryEnterDriving(seat), where + ": he cannot take her away");
        }
    }
}
#endif
