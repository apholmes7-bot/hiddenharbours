using System.Collections.Generic;
using System.Reflection;
using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using static HiddenHarbours.App.Editor.NineMileCreekTrips;

namespace HiddenHarbours.Tests.EditMode
{
    public class TrafficWheelTests
    {
        const string Vehicles = "Assets/_Project/Data/Vehicles/";
        const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        readonly List<Object> _objects = new();

        [TearDown]
        public void CleanUp()
        {
            foreach (var item in _objects) Object.DestroyImmediate(item);
            _objects.Clear();
        }

        sealed class Wheel : IHullPropRenderer
        {
            public Quaternion LocalRotation { get; set; } = Quaternion.identity;
            public float LateralOffsetMeters { get; set; }
            public Vector3 FitmentOffsetMeters { get; set; }
            public bool Visible { get; set; }
            public bool IsConfigured => true;
        }

        sealed class Rig
        {
            public VehicleMeshDef Mesh;
            public VehicleMeshDriver Driver;
            public VehicleController Controller;
            public Wheel[] Wheels;
            public GameObject Root => Driver.gameObject;

            public void Draw() => typeof(VehicleMeshDriver).GetMethod("PoseWheels", Private).Invoke(Driver, null);

            public void Check(float meters, float steer = 0f, float split = 0f)
            {
                Draw();
                VehicleSteeringMath.SteeredPairDegrees(Mesh.SteeredAxle, steer, Mesh.MaxInnerSteerDegrees,
                    Mesh.WheelbaseMeters, Mesh.FrontTrackMeters, out float left, out float right);
                int count = 0;
                for (int i = 0; i < Wheels.Length; i++)
                {
                    if (Wheels[i] == null) continue;
                    var f = Mesh.Wheels[i];
                    bool port = f.Side == VehicleFitmentSide.Left;
                    float travel = meters + (port ? -split : split);
                    float radius = f.RollRadiusOr(Mesh.WheelRadiusMeters);
                    float roll = -360f * travel / (2f * Mathf.PI * radius);
                    float angle = f.Motion == VehicleFitmentMotion.SteerAndRoll ? (port ? left : right) : 0f;
                    Quaternion expected = Quaternion.AngleAxis(angle, Vector3.forward) * Quaternion.AngleAxis(roll, Vector3.right);
                    Assert.Less(Quaternion.Angle(Wheels[i].LocalRotation, expected), 0.15f,
                        $"{Mesh.Id}/{f.Slot} at {travel} m on radius {radius}");
                    count++;
                }
                Assert.Positive(count, Mesh.Id);
            }
        }

        Rig MakeRig(string path, bool trailer = false)
        {
            var root = new GameObject(path);
            root.SetActive(false);
            _objects.Add(root);
            var rig = new Rig();
            if (trailer)
            {
                rig.Mesh = AssetDatabase.LoadAssetAtPath<VehicleMeshDef>(path);
                var parked = root.AddComponent<ParkedTrailer>();
                parked.Configure(rig.Mesh);
                parked.Skin();
            }
            else
            {
                var def = AssetDatabase.LoadAssetAtPath<VehicleDef>(path);
                rig.Mesh = def.Mesh;
                root.AddComponent<ParkedVehicle>().Configure(def, true);
                rig.Controller = root.AddComponent<VehicleController>();
                rig.Controller.SetVehicle(def);
            }
            rig.Driver = root.GetComponent<VehicleMeshDriver>() ?? root.AddComponent<VehicleMeshDriver>();
            rig.Wheels = new Wheel[rig.Mesh.Wheels.Length];
            for (int i = 0; i < rig.Wheels.Length; i++)
            {
                var f = rig.Mesh.Wheels[i];
                if (f.Motion != VehicleFitmentMotion.SteerAndRoll && f.Motion != VehicleFitmentMotion.RollOnly &&
                    f.Motion != VehicleFitmentMotion.AxisSteerAndRoll) continue;
                Assert.IsNotNull(f.Prop, f.Slot);
                rig.Wheels[i] = new Wheel();
            }
            rig.Driver.Configure(null, null, rig.Mesh, rig.Controller, rig.Mesh.Wheels, rig.Wheels);
            return rig;
        }

        static ScheduledTrip Trip(Rig rig, VehicleTripDef def, Vector2[] road, Vector2[] back, Rig trailer = null)
        {
            var trip = rig.Root.AddComponent<ScheduledTrip>();
            trip.Configure(def, rig.Root.GetComponent<ParkedVehicle>(), null, road, back,
                road[0] + Vector2.left, Vector2.right, back[0] + Vector2.right, Vector2.left,
                trailer: trailer?.Root.GetComponent<ParkedTrailer>());
            typeof(ScheduledTrip).GetMethod("TryPlan", Private).Invoke(trip, null);
            Assert.IsNotNull(trip.Plan, def.Id);
            Assert.AreEqual(trailer != null, trip.Plan.Tows, trip.LastRefusalReason);
            return trip;
        }

        static VehicleTripPose Apply(ScheduledTrip trip, Rig rig, float hour)
        {
            var pose = trip.Plan.SampleAt(hour, rig.Mesh.WheelbaseMeters);
            typeof(ScheduledTrip).GetMethod("ApplyMachine", Private).Invoke(trip, new object[] { pose });
            if (pose.HasTrailer)
                typeof(ScheduledTrip).GetMethod("ApplyTrailer", Private).Invoke(trip, new object[] { pose });
            rig.Draw();
            return pose;
        }

        [Test]
        public void EveryTripAssetRollsEveryWheelOnBothRoadsAndHoldsAtTheStop()
        {
            var assets = AssetDatabase.FindAssets("t:VehicleTripDef", new[] { "Assets/_Project" });
            Assert.IsNotEmpty(assets);
            foreach (string guid in assets)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var def = AssetDatabase.LoadAssetAtPath<VehicleTripDef>(path);
                var (model, road, back) = path switch
                {
                    FishBuyerTripPath => (Vehicles + "banks_pickup_regular_long.asset", OutboundRoute(), ReturnRoute()),
                    ChandleryTripPath => (ChandleryVanDefPath, ToTheForecourt(ThroughRoad, ChandleryPost()),
                                           FromTheForecourt(ThroughRoad, ChandleryPost())),
                    OutboardTripPath => (OutboardTruckDefPath, ToTheForecourt(WharfRoad, DoryYardPost()),
                                         FromTheForecourt(WharfRoad, DoryYardPost())),
                    _ => throw new AssertionException("Supply the placed rig and route for " + path)
                };
                Rig rig = MakeRig(model);
                var trip = Trip(rig, def, road, back);
                var plan = trip.Plan;
                float completed = 0f;
                foreach (int leg in new[] { VehicleTripPlan.LegDriveOut, VehicleTripPlan.LegDriveHome })
                {
                    float start = plan.DepartureHours[leg];
                    float duration = plan.MachineLegs.TravelHours(leg, plan.SecondsPerGameHour);
                    float length = plan.MachineLegs.LengthMetres[leg];
                    var a = Apply(trip, rig, start);
                    rig.Check(completed);
                    int checkedSamples = 0;
                    for (int i = 1; i < 100; i++)
                    {
                        var p = Apply(trip, rig, start + duration * i / 100f);
                        Assert.That(p.MachineTravelMeters, Is.EqualTo(completed + length * i / 100f).Within(0.005f));
                        if (p.CurvaturePerMeter != 0f) continue;
                        Assert.IsTrue(p.Moving);
                        Assert.AreNotEqual(a.MachinePosition, p.MachinePosition);
                        rig.Check(p.MachineTravelMeters);
                        checkedSamples++;
                    }
                    Assert.Positive(checkedSamples, path);
                    completed += length;
                    Apply(trip, rig, plan.DepartureHours[leg + 1]);
                    rig.Check(completed);
                    Apply(trip, rig, plan.DepartureHours[(leg + 2) % plan.BlockCount]);
                    rig.Check(completed);
                }
            }
        }

        const string Flatbed = Vehicles + "Meshes/TrailerFlatbed28VehicleMesh.asset";

        [Test]
        public void HaulHasItsOwnTravelAndTheSameEasedSteeringAfterASeek()
        {
            var tractor = MakeRig(Vehicles + "ClassicSemi.asset");
            var trailer = MakeRig(Flatbed, true);
            var wheel = tractor.Mesh.FifthWheel;
            var pin = new Vector2(wheel.CouplingPointLocal.x, (wheel.RampMouthY + wheel.SlotSeatY) / 2f);
            trailer.Root.transform.position = VehicleCouplingMath.BodyOriginFromKingpin(pin, 0f, trailer.Mesh.Kingpin);
            var def = Object.Instantiate(AssetDatabase.LoadAssetAtPath<VehicleTripDef>(FishBuyerTripPath));
            _objects.Add(def);
            def.TowedBodyId = trailer.Mesh.Id;
            var trip = Trip(tractor, def,
                new Vector2[] { new(0, 0), new(0, 60), new(20, 80), new(60, 80) },
                new Vector2[] { new(60, 80), new(100, 80), new(120, 40), new(120, -40),
                    new(60, -60), new(0, -60), new(0, 0) }, trailer);
            var plan = trip.Plan;
            float start = plan.DepartureHours[VehicleTripPlan.TowedLegDriveOut];
            VehicleTripPose At(float meters) => Apply(trip, tractor,
                start + meters / (plan.SecondsPerGameHour * def.CruiseMetresPerSecond));
            var target = At(60f);
            int index = System.Array.FindIndex(tractor.Mesh.Wheels, f => f.Motion == VehicleFitmentMotion.SteerAndRoll);
            Quaternion jumped = tractor.Wheels[index].LocalRotation;
            float yaw = Vector2.SignedAngle(Vector2.right, jumped * Vector3.right);
            Assert.That(yaw, Is.InRange(-tractor.Mesh.MaxInnerSteerDegrees - 0.001f, -0.1f));
            Assert.That(At(60f - tractor.Mesh.WheelbaseMeters * 0.9f).CurvaturePerMeter,
                Is.InRange(target.CurvaturePerMeter, -0.001f));
            for (int i = 0; i <= 60; i++)
            {
                var pose = At(i);
                if (i < 50)
                {
                    tractor.Check(i);
                    trailer.Check(i);
                }
                else trailer.Check(pose.TrailerTravelMeters);
            }
            Assert.AreEqual(jumped, tractor.Wheels[index].LocalRotation);
            var parked = Apply(trip, tractor, plan.DepartureHours[VehicleTripPlan.TowedLegRestAtDestination]);
            Assert.AreNotEqual(parked.MachineTravelMeters, parked.TrailerTravelMeters);
            tractor.Check(plan.TrackOut.LengthMetres);
            trailer.Check(parked.TrailerTravelMeters);
            Apply(trip, tractor, plan.DepartureHours[VehicleTripPlan.TowedLegBoardAtDestination]);
            trailer.Check(parked.TrailerTravelMeters);
        }

        [TestCase("CompactTractor")]
        [TestCase("Forklift")]
        [TestCase("UtilityQuad")]
        [TestCase("Otter8x8")]
        public void BackingAndLiveDrivingUseThePublishedAxles(string model)
        {
            var rig = MakeRig(Vehicles + model + ".asset");
            rig.Driver.SetWheelPose(-0.25f, 10f, 0.2f);
            bool skid = rig.Controller.IsSkidSteered;
            rig.Check(-0.25f, skid ? 0f : 1f, skid ? 0.1f * rig.Mesh.TrackWidthMeters : 0f);
            rig.Driver.SetWheelPose(0f, 0f);
            var c = rig.Controller;
            c.Throttle = 1f;
            c.SteerDemand = -0.5f;
            for (int i = 0; i < 20; i++) c.StepPhysics(0.02f);
            Assert.Positive(c.OdometerMeters);
            float split = (c.RightTrackOdometerMeters - c.LeftTrackOdometerMeters) * 0.5f;
            rig.Check(c.OdometerMeters, c.EffectiveSteer, split);
            rig.Driver.SetWheelPose(-0.25f, 0f);
            rig.Check(c.OdometerMeters - 0.25f, c.EffectiveSteer, split);
        }

        [Test]
        public void LiveFifthWheelCountsBackingButNotTheCouplingSnap()
        {
            var rig = MakeRig(Flatbed, true);
            var body = rig.Root.GetComponent<TowedBody>();
            body.FollowKingpin(Vector2.up, 0f, 0f, 45f);
            rig.Check(0f);
            body.FollowKingpin(Vector2.up * 0.75f, 0f, -0.25f, 45f);
            rig.Check(-0.25f);
        }
    }
}
