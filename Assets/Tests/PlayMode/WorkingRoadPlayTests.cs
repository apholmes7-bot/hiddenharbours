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
        int _tracks;
        VehicleMeshDef _tracked;

        void Tread(GroundPrintMade mark)
        {
            if (mark.Kind == GroundPrintKind.TirePair && Mathf.Approximately(mark.GaugeMetres, _tracked.TrackWidthMeters) &&
                Mathf.Approximately(mark.WidthMetres, _tracked.TireWidthMeters)) _tracks++;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            EventBus.Unsubscribe<GroundPrintMade>(Tread);
            if (_stage != null) yield return _stage.TearDown();
        }

        IEnumerator Plate(string name)
        {
            if (string.IsNullOrEmpty(_dir)) yield break;
            for (int i = 0; i < 3; i++) yield return null;
            _stage.SavePlate(name + ".png", _stage.Capture());
        }

        [UnityTest]
        public IEnumerator MorningFishMarketDelivery()
        {
            WharfNightStage.RequireAGraphicsDevice();
            _dir = System.Environment.GetEnvironmentVariable("HH_ROAD_PROOF");
            _stage = new WharfNightStage("NineMileCreek", _dir ?? "FishMarket");
            yield return _stage.Load();
            var truck = GameObject.Find("vehicle.nmc_lot_e");
            var trip = truck.GetComponent<ScheduledTrip>();
            Assert.True(trip.Trip.HasDelivery);
            var times = trip.Trip;
            yield return _stage.SetNight(times.WalkToTailHour);
            var counter = trip.Pose.DriverPosition;
            Vector2 centre = (counter + trip.Pose.MachinePosition) * 0.5f;
            yield return _stage.FrameOn(centre);
            var load = truck.transform.Find("Delivery").GetComponent<SpriteRenderer>();
            var driver = GameObject.Find("WendellArsenault").transform;
            Assert.IsNotNull(load.sprite);
            Assert.AreEqual(VehicleTripPlan.LegRestAtDestination, trip.Pose.LegIndex);
            Vector2 bed = load.transform.position;
            load.forceRenderingOff = true;
            yield return Plate("08-market");
            load.forceRenderingOff = false;
            yield return Plate("09-arrived");
            float[] steps = { (times.WalkToTailHour + times.LiftHour) / 2, times.LiftHour,
                Mathf.Lerp(times.LeaveTailHour, times.SetDownHour, 0.25f),
                Mathf.Lerp(times.LeaveTailHour, times.SetDownHour, 0.5f),
                Mathf.Lerp(times.LeaveTailHour, times.SetDownHour, 0.75f),
                times.SetDownHour + 0.02f };
            for (int i = 0; i < steps.Length; i++)
            {
                yield return _stage.SetNight(steps[i]);
                yield return _stage.ReFrameOn(centre);
                yield return Plate((10 + i) + "-unload");
                if (i == 3)
                {
                    Assert.Less(Vector2.Distance(driver.position, load.transform.position), 1f);
                    Assert.Greater(Vector2.Distance(load.transform.position, bed), 1f);
                }
            }
            Assert.Less(Vector2.Distance(load.transform.position, counter + times.CounterOffset), 0.05f);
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
            Assert.IsTrue(GameObject.Find("Modern3500AtThePark").GetComponent<VehicleDoor>().IsDrivable);
            Assert.IsFalse(controls.TryEnterDriving(GameObject.Find("vehicle.nmc_lot_e").GetComponent<VehicleDoor>()));
            Vector2 start = truck.transform.position;
            body.position = truck.Door.WorldPosition + Vector2.left * 2;
            yield return _stage.FrameOn(start);
            truck.gameObject.SetActive(false);
            yield return Plate("01-before");
            truck.gameObject.SetActive(true);
            yield return Plate("02-approach");
            var steps = new HeldWalkIntents();
            walk.ConfigureWalkInput(steps);
            float from = body.position.x;
            steps.Walk(Vector2.right);
            for (int i = 0; i < 3; i++)
            {
                Time.timeScale = 1;
                for (int j = 0; j < 6; j++) yield return new WaitForFixedUpdate();
                Time.timeScale = 0;
                yield return Plate("02-walk-" + i);
            }
            steps.Release();
            Assert.Greater(body.position.x, from);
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
            bed.Interact(InteractActor.For(at, Vector2.up, ControlMode.OnFoot, "player.guest"));
            Assert.AreSame(crate, hands.Carried);
            Assert.Zero(bed.Count);
            bed.Interact(actor);
            Assert.IsTrue(bed.Holds(crate));
            Assert.IsFalse(hands.IsCarrying);
            var save = new SaveData();
            bed.Restore(save);
            bed.WriteRows(save);
            Assert.AreEqual(1, CarriedItemRows.OnDeck(save, bed.Id).Count);
            yield return Plate("02c-loaded");
            // Cross the vehicle's Y-sort anchor on both sides while it carries a load.
            foreach (Vector2 side in new[] { Vector2.left, Vector2.up, Vector2.right, Vector2.down })
            {
                Vector2 edge = start + Vector2.Scale(side, (Vector2)truck.Vehicle.Mesh.ColliderMaxMeters + Vector2.one * 0.35f);
                body.position = edge;
                walk.transform.position = edge;
                string face = side == Vector2.up ? "north" : side == Vector2.down ? "south"
                    : side == Vector2.left ? "west" : "east";
                yield return Plate("side-" + face);
            }
            body.position = truck.Door.WorldPosition;
            walk.transform.position = truck.Door.WorldPosition;
            yield return Plate("03-door");
            Assert.IsTrue(controls.TryEnterDriving(truck.Door));
            yield return Plate("04-aboard");
            Time.timeScale = 1;
            _tracked = truck.Vehicle.Mesh;
            _tracks = 0;
            EventBus.Subscribe<GroundPrintMade>(Tread);
            drive.Set(1, 0, false);
            for (int i = 0; i < 250 && truck.Controller.OdometerMeters < 3; i++)
            {
                yield return new WaitForFixedUpdate();
                if (!string.IsNullOrEmpty(_dir) && i % 12 == 0)
                {
                    Time.timeScale = 0;
                    yield return Plate($"04-motion-{i:000}");
                    Time.timeScale = 1;
                }
            }
            drive.Set(0, 0, true);
            for (int i = 0; i < 100 && truck.Controller.SpeedMetersPerSecond > 0; i++)
                yield return new WaitForFixedUpdate();
            Assert.Greater(Vector2.Distance(start, truck.transform.position), 2);
            yield return _stage.ReFrameOn(truck.transform.position);
            yield return Plate("05-drive");
            Assert.Positive(_tracks, "No rear axle tyre marks");
            var visual = truck.GetComponentInChildren<IsoFacetHullRenderer>();
            var sun = visual.GetComponent<HullSunShadowCaster>();
            sun.Tick();
            Assert.True(sun.ShadowRenderer.enabled);
            Assert.IsNotNull(visual.GetComponent<HullLampShadowCaster>());
            Assert.AreEqual(VehicleMeshDriver.OrderAt(truck.transform.position.y),
                truck.GetComponent<VehicleMeshDriver>().SortingOrder);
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
            // Replay the saved cargo row against the registered, loose scene item.
            Assert.AreEqual(CarryRefusal.None, hands.TryPlace(crate));
            bed.Restore(save);
            yield return null;
            yield return null;
            Assert.True(bed.Holds(crate));
            bed.Interact(InteractActor.For(at, Vector2.up, ControlMode.OnFoot));
            Assert.AreSame(crate, hands.Carried);
            bed.WriteRows(save);
            Assert.IsEmpty(CarriedItemRows.OnDeck(save, bed.Id));

            if (string.IsNullOrEmpty(_dir)) yield break;
            yield return _stage.SetNight(10f);
            Vector2 market = GameObject.Find("structure.nmc_fish_market").transform.position;
            yield return _stage.ReFrameOn(market);
            // Pose the parked loan around the actual shop, holding the same camera and clock.
            var chassis = truck.GetComponent<Rigidbody2D>();
            foreach (Vector2 side in new[] { Vector2.up, Vector2.right, Vector2.down, Vector2.left })
            {
                string face = side == Vector2.up ? "north" : side == Vector2.down ? "south"
                    : side == Vector2.left ? "west" : "east";
                Vector2 point = market + Vector2.Scale(side, new Vector2(4.7f, 3.7f));
                float yaw = Vector2.SignedAngle(Vector2.up, side) - 90;
                chassis.position = point;
                chassis.rotation = yaw;
                truck.transform.SetPositionAndRotation(point, Quaternion.Euler(0, 0, yaw));
                yield return Plate("market-" + face);
            }
        }
    }
}
