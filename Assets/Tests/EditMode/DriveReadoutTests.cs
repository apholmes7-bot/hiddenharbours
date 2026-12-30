using System.Reflection;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class DriveReadoutTests
    {
        GameObject _root;
        VehicleDef _quad;
        VehicleDoor _door;
        VehicleController _drive;
        Color _tint;

        [SetUp]
        public void SetUp()
        {
            _tint = Shader.GetGlobalColor("_DayNightTint");
            _quad = AssetDatabase.LoadAssetAtPath<VehicleDef>(StPetersMachines.QuadDefPath);
            _root = new GameObject("Quad");
            var parked = _root.AddComponent<ParkedVehicle>();
            parked.ConfigurePaint(_quad.PaintSchemes[1]);
            parked.Configure(_quad, true);
            _drive = parked.Controller;
            _door = parked.Door;
            _door.TakeControls();
        }

        [TearDown]
        public void TearDown()
        {
            Shader.SetGlobalColor("_DayNightTint", _tint);
            Object.DestroyImmediate(_root);
        }

        [TestCase(1f)]
        [TestCase(-1f)]
        public void SignedSpeedAndActualSteering(float throttle)
        {
            _door.SetDriveInput(throttle, 1, false);
            _drive.StepPhysics(0.02f);
            var value = _door.Reading;
            Assert.Greater(value.SpeedMetersPerSecond * throttle, 0);
            Assert.AreEqual(_drive.SpeedMetersPerSecond, value.SpeedMetersPerSecond);
            Assert.AreEqual(throttle, value.Throttle);
            Assert.AreEqual(_drive.Steer, value.Steer);
            Assert.AreNotEqual(_drive.SteerDemand, value.Steer);
        }

        [Test]
        public void PaintAndTowAreLive()
        {
            Assert.AreEqual(_quad.PaintSchemes[1].Id, _door.Reading.PaintId);
            Assert.IsFalse(_door.Reading.Towing);
            _drive.SetTow(new VehicleKingpin { Published = true });
            Assert.IsTrue(_door.Reading.Towing);
        }

        RoadLamps Fit()
        {
            var lamps = new GameObject("Lenses").AddComponent<RoadLamps>();
            lamps.transform.SetParent(_root.transform, false);
            lamps.Fit(_root.transform, _quad.Mesh);
            return lamps;
        }

        [Test]
        public void LateFitDarknessReplacementAndHandbrake()
        {
            Shader.SetGlobalColor("_DayNightTint", Color.gray * 0.1f);
            Assert.IsFalse(_door.Reading.HeadlampsLit);
            var lamps = Fit();
            Assert.IsTrue(_door.Reading.HeadlampsLit);
            Shader.SetGlobalColor("_DayNightTint", Color.white);
            Assert.IsFalse(_door.Reading.HeadlampsLit);
            Object.DestroyImmediate(lamps.gameObject);
            Shader.SetGlobalColor("_DayNightTint", Color.gray * 0.1f);
            Assert.IsFalse(_door.Reading.HeadlampsLit);
            Fit();
            _door.SetDriveInput(0, 0, true);
            Assert.IsTrue(_door.Reading.Brake);
            Assert.IsTrue(_door.Reading.HeadlampsLit);
            _door.ReleaseControls();
            Assert.IsTrue(_drive.Brake);
            Assert.IsFalse(_door.Reading.Brake);
            Assert.IsFalse(_door.Reading.HeadlampsLit);
        }

        [Test]
        public void FirstInputAfterModalRestoresLightsUntilDismount()
        {
            Shader.SetGlobalColor("_DayNightTint", Color.gray * 0.1f);
            var lamps = Fit();
            var refresh = typeof(RoadLamps).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
            _door.ReleaseControls();
            refresh.Invoke(lamps, null);
            Assert.IsFalse(lamps.HeadlampsLit);
            _door.SetDriveInput(0, 0, true);
            refresh.Invoke(lamps, null);
            Assert.IsTrue(_door.Reading.Brake);
            Assert.IsTrue(_door.Reading.HeadlampsLit);
            _door.ReleaseControls();
            refresh.Invoke(lamps, null);
            Assert.IsTrue(_drive.Brake);
            Assert.IsFalse(_door.RunningLights);
            Assert.IsFalse(_door.Reading.Brake);
            Assert.IsFalse(_door.Reading.HeadlampsLit);
            Assert.IsFalse(lamps.HeadlampsLit);
        }

        [Test]
        public void LostSeatReturnsEmpty()
        {
            IDriveReadout held = _door;
            Object.DestroyImmediate(_door);
            Assert.AreEqual(default(DriveReading), held.Reading);
        }

        [Test]
        public void ThousandReadsAllocateNothing()
        {
            Fit();
            var last = _door.Reading;
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) last = _door.Reading;
            long used = System.GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.Zero(used);
            Assert.IsNotNull(last.PaintId);
        }
    }
}
