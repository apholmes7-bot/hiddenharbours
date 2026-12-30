#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.Vehicles;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>One run at a region's edge in a real scene, for any vehicle the player may drive.</summary>
    static class VehicleAtTheEdge
    {
        public static float Out(VehicleController m, RegionDef region)
        {
            var outline = new Vector2[VehicleFootprint.CornerCount];
            VehicleFootprint.Write(m.Vehicle.Mesh.ColliderMinMeters, m.Vehicle.Mesh.ColliderMaxMeters, 0f, m.transform.up, outline);
            Vector2 at = m.GetComponent<Rigidbody2D>().position, half = region.WorldSizeMeters / 2f;
            return outline.Max(p => Mathf.Max(Mathf.Abs(at.x + p.x) - half.x, Mathf.Abs(at.y + p.y) - half.y));
        }

        public static void Put(ParkedVehicle truck, Vector2 at, float turn)
        {
            var body = truck.GetComponent<Rigidbody2D>();
            body.position = at; body.rotation = turn; body.linearVelocity = Vector2.zero; body.angularVelocity = 0f;
            truck.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, turn));
            Physics2D.SyncTransforms();
        }

        public static void Enter(ControlSwitcher switcher, PlayerWalkController walk, ParkedVehicle truck)
        {
            walk.transform.position = truck.Door.DoorWorldPosition;
            walk.GetComponent<Rigidbody2D>().position = truck.Door.DoorWorldPosition;
            Physics2D.SyncTransforms();
            Assert.That(switcher.TryEnterDriving(truck.Door), Is.True, "he takes the wheel");
        }

        /// <summary>Full ahead at the edge, held there, then back off it, and out of the door.</summary>
        public static IEnumerator Drive(ControlSwitcher switcher, PlayerWalkController walk, ParkedVehicle truck, Vector2 from, float turn, RegionDef region)
        {
            var input = new HeldDriveInput();
            switcher.ConfigureDriveInput(input);
            Put(truck, from, turn);
            Enter(switcher, walk, truck);
            yield return Run(input, truck, turn, region);
            Assert.That(switcher.LeaveDriving(), Is.True);
            yield return null;
        }

        /// <summary>She is driven already: full ahead at the edge, held there, then back off it.</summary>
        public static IEnumerator Run(HeldDriveInput input, ParkedVehicle truck, float turn, RegionDef region)
        {
            var body = truck.GetComponent<Rigidbody2D>();
            input.Set(1f, 0f, false);
            for (float t = 0f; t < 10f; t += Time.fixedDeltaTime)
            {
                yield return new WaitForFixedUpdate();
                Assert.That(Out(truck.Controller, region), Is.LessThan(-1f), "too near the edge at " + body.position);
            }
            Assert.That(Out(truck.Controller, region), Is.GreaterThan(-2f), "premise: she drove up to the edge, " + body.position);
            Assert.That(truck.Controller.SpeedMetersPerSecond, Is.LessThan(0.3f));
            Assert.That(Mathf.DeltaAngle(body.rotation, turn), Is.EqualTo(0f).Within(1f), "no spin");
            Vector2 stood = body.position;
            input.Set(-1f, 0f, false);
            for (float t = 0f; t < 3f; t += Time.fixedDeltaTime) yield return new WaitForFixedUpdate();
            input.Release();
            Assert.That(Vector2.Distance(stood, body.position), Is.GreaterThan(truck.Controller.IsAfloat ? 0.5f : 1.5f), "she backs away");
        }

        /// <summary>Her door on the edge's side: he still lands inside, and stays in this region.</summary>
        public static IEnumerator StepOutBeside(ControlSwitcher switcher, PlayerWalkController walk, ParkedVehicle truck, Vector2 at, float turn, RegionDef region)
        {
            var input = new HeldDriveInput();
            switcher.ConfigureDriveInput(input);
            Put(truck, at, turn);
            Enter(switcher, walk, truck);
            for (int i = 0; i < 5; i++) yield return new WaitForFixedUpdate();
            Assert.That(switcher.LeaveDriving(), Is.True);
            for (int i = 0; i < 60; i++)
            {
                yield return new WaitForFixedUpdate();
                Vector2 half = region.WorldSizeMeters / 2f, p = walk.transform.position;
                Assert.That(Mathf.Abs(p.x) < half.x && Mathf.Abs(p.y) < half.y, Is.True, "he stepped out over the edge at " + p);
            }
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(region.SceneName));
        }
    }

    /// <summary>Nine Mile Creek: her west edge is dry from end to end, her east edge is deep water, shared with St Peters south of y 60 only.</summary>
    public sealed class VehicleRegionEdgePlayTests
    {
        WharfNightStage _stage;
        ControlSwitcher _switcher;
        PlayerWalkController _walk;
        RegionDef _creek;
        GameObject _travel;

        IEnumerator Load()
        {
            _creek = AssetDatabase.LoadAssetAtPath<RegionDef>("Assets/_Project/Data/Regions/NineMileCreek.asset");
            _stage = new WharfNightStage("NineMileCreek", "VehicleRegionEdge");
            yield return _stage.Load();
            yield return _stage.SetNight(12f);
            Time.timeScale = 1f;
            if (ShellFlow.WorldInputBlocked) ShellFlow.Reset();
            InteractionGate.Reset();
            _switcher = Object.FindFirstObjectByType<ControlSwitcher>();
            _walk = Object.FindFirstObjectByType<PlayerWalkController>();
            Assert.That(_switcher, Is.Not.Null);
            Assert.That(_walk, Is.Not.Null);
            // The Creek opened by itself has no travel coordinator; the persistent core he arrives with has one.
            _travel = new GameObject("Travel");
            _travel.SetActive(false);
            _travel.AddComponent<RegionTravelCoordinator>().Configure(_walk.transform, null, _switcher, null);
            _travel.SetActive(true);
            yield return new WaitForFixedUpdate();
            Assert.That(GameServices.CurrentRegionId, Is.EqualTo(_creek.Id));
            Assert.That(GameServices.WorldFrame, Is.Not.Null);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_switcher != null && _switcher.Mode == ControlMode.Driving) _switcher.LeaveDriving();
            if (_travel != null) Object.DestroyImmediate(_travel);   // before any scene is left
            if (_stage != null) yield return _stage.TearDown();
            _stage = null; _switcher = null; _walk = null;
        }

        static ParkedVehicle LoanTruck() => Object.FindObjectsByType<ParkedVehicle>(FindObjectsSortMode.None)
            .Single(v => v.InstanceId == "vehicle.nmc_wharf_loan");

        sealed class HeldSave : ISaveService
        {
            public SaveData Current { get; } = SaveMigration.NewGame();
            public bool GetFlag(string key) => false;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator AtTheCreeksWestEdge_TheTruckIsKeptInside()
        {
            yield return Load();
            var truck = LoanTruck();
            yield return VehicleAtTheEdge.Drive(_switcher, _walk, truck, new Vector2(-362f, -60f), 90f, _creek);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator AtTheCreeksPartlySharedEastEdge_TheOtterIsKeptInside_Afloat()
        {
            yield return Load();
            var otter = GameObject.Find("OtterAtTheRamp").GetComponent<ParkedVehicle>();
            Vector2 ramp = otter.transform.position;
            float stood = otter.transform.eulerAngles.z;
            var input = new HeldDriveInput();
            _switcher.ConfigureDriveInput(input);
            VehicleAtTheEdge.Enter(_switcher, _walk, otter);
            foreach (float y in new[] { -60f, 150f })   // St Peters beyond, then nothing beyond
            {
                VehicleAtTheEdge.Put(otter, new Vector2(372f, y), -90f);
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                Assert.That(otter.Controller.IsAfloat, Is.True, "premise: she swims there");
                yield return VehicleAtTheEdge.Run(input, otter, -90f, _creek);
                Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(_creek.SceneName));
            }
            VehicleAtTheEdge.Put(otter, ramp, stood);
            for (int i = 0; i < 5; i++) yield return new WaitForFixedUpdate();
            Assert.That(_switcher.LeaveDriving(), Is.True);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator ATruckSavedPastTheEdge_ComesBackInside_OnDryGround()
        {
            yield return Load();
            var truck = LoanTruck();
            truck.enabled = false;
            GameServices.Save = new HeldSave();   // the stage's teardown clears it
            RoadVehicleRows.Write(GameServices.Save.Current, truck.InstanceId, _creek.Id, -402f, 120f, 90f);
            truck.enabled = true;
            for (int i = 0; i < 3; i++) yield return new WaitForFixedUpdate();
            Assert.That(VehicleAtTheEdge.Out(truck.Controller, _creek), Is.LessThan(-1f), "still out at " + truck.transform.position);
            var body = truck.GetComponent<Rigidbody2D>();
            Vector2 nose = truck.transform.up;
            foreach (float axle in new[] { truck.Vehicle.Mesh.FrontAxleY, truck.Vehicle.Mesh.RearAxleY })
                Assert.That(VehicleGrounding.IsDryLandNow(body.position + nose * axle), Is.True, "an axle in the water at " + body.position);
            TestContext.WriteLine("brought in to " + body.position);
        }
    }
}
#endif
