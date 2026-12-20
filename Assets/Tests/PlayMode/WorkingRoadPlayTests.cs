using System.Collections;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    public sealed class WorkingRoadPlayTests
    {
        WharfNightStage _stage;
        string _dir;

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (_stage != null) yield return _stage.TearDown();
        }

        IEnumerator Plate(string name)
        {
            if (string.IsNullOrEmpty(_dir)) yield break;
            for (int i = 0; i < 3; i++) yield return null;
            _stage.SavePlate(name + ".png", _stage.Capture());
        }

        [UnityTest]
        public IEnumerator BorrowFlatbedAtTruckPark()
        {
            WharfNightStage.RequireAGraphicsDevice();
            _dir = System.Environment.GetEnvironmentVariable("HH_ROAD_PROOF");
            _stage = new WharfNightStage("NineMileCreek", _dir ?? "TruckPark");
            yield return _stage.Load();
            yield return _stage.SetNight(10f);
            var truck = GameObject.Find("WharfLoanFlatbed").GetComponent<ParkedVehicle>();
            var controls = Object.FindAnyObjectByType<ControlSwitcher>();
            var walk = Object.FindAnyObjectByType<PlayerWalkController>();
            var body = walk.GetComponent<Rigidbody2D>();
            var drive = new HeldDriveInput();
            if (ShellFlow.WorldInputBlocked) ShellFlow.Reset();
            InteractionGate.Reset();
            controls.ConfigureDriveInput(drive);
            Assert.IsFalse(controls.TryEnterDriving(GameObject.Find("Modern3500AtThePark").GetComponent<VehicleDoor>()));
            Vector2 start = truck.transform.position;
            body.position = truck.Door.WorldPosition + Vector2.left * 2;
            yield return _stage.FrameOn(start);
            truck.gameObject.SetActive(false);
            yield return Plate("01-before");
            truck.gameObject.SetActive(true);
            yield return Plate("02-approach");
            var bed = truck.GetComponent<RoadBed>();
            Assert.NotNull(bed);
            var hands = walk.GetComponent<CarryHands>();
            var crate = GameObject.Find("container.lobster_crate").GetComponent<CarriableBucket>();
            var at = bed.WorldPosition + Vector2.down * 0.6f;
            body.position = at;
            walk.transform.position = at;
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(crate));
            yield return Plate("02b-lift");
            var actor = InteractActor.For(at, Vector2.up, ControlMode.OnFoot);
            bed.Interact(actor);
            Assert.IsTrue(bed.Holds(crate));
            Assert.IsFalse(hands.IsCarrying);
            var save = new SaveData();
            bed.Restore(save);
            bed.WriteRows(save);
            Assert.AreEqual(1, CarriedItemRows.OnDeck(save, bed.Id).Count);
            yield return Plate("02c-loaded");
            body.position = truck.Door.WorldPosition;
            walk.transform.position = truck.Door.WorldPosition;
            yield return Plate("03-door");
            Assert.IsTrue(controls.TryEnterDriving(truck.Door));
            yield return Plate("04-aboard");
            Time.timeScale = 1;
            drive.Set(1, 0, false);
            for (int i = 0; i < 250 && truck.Controller.OdometerMeters < 3; i++)
                yield return new WaitForFixedUpdate();
            drive.Set(0, 0, true);
            for (int i = 0; i < 100 && truck.Controller.SpeedMetersPerSecond > 0; i++)
                yield return new WaitForFixedUpdate();
            Assert.Greater(Vector2.Distance(start, truck.transform.position), 2);
            yield return _stage.ReFrameOn(truck.transform.position);
            yield return Plate("05-drive");
            yield return _stage.SetNight(23);
            yield return _stage.ReFrameOn(truck.transform.position);
            Assert.GreaterOrEqual(truck.GetComponentsInChildren<SceneLight>().Length, 4);
            yield return Plate("06-night");
            Assert.IsTrue(controls.LeaveDriving());
            Assert.AreEqual(ControlMode.OnFoot, controls.Mode);
            yield return Plate("07-exit");
            Assert.True(bed.Holds(crate));
            at = bed.WorldPosition + Vector2.down * 0.6f;
            body.position = at;
            walk.transform.position = at;
            bed.Interact(InteractActor.For(at, Vector2.up, ControlMode.OnFoot));
            Assert.AreSame(crate, hands.Carried);
            Assert.Zero(bed.Count);
        }
    }
}
