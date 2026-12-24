#if UNITY_EDITOR
using System.Collections;
using System.IO;
using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    public class TrafficWheelPlatePlayTests
    {
        const string Vehicles = "Assets/_Project/Data/Vehicles/";
        WharfNightStage _stage;

        [UnityTearDown]
        public IEnumerator Unload()
        {
            if (_stage != null) yield return _stage.TearDown();
        }

        [UnityTest]
        public IEnumerator WharfRoadAtTwentyFramesPerSecond()
        {
            string folder = System.Environment.GetEnvironmentVariable("HH_TRAFFIC_WHEEL_PLATES");
            if (string.IsNullOrEmpty(folder)) Assert.Ignore("Set HH_TRAFFIC_WHEEL_PLATES to record the road.");
            WharfNightStage.RequireAGraphicsDevice();
            _stage = new WharfNightStage("NineMileCreek", "TrafficWheels");
            yield return _stage.Load();
            yield return _stage.SetNight(12f);
            Vector2 centre = new(-70, 92);
            yield return _stage.FrameOn(centre);
            var timetable = AssetDatabase.LoadAssetAtPath<VehicleTripDef>(Vehicles + "Trips/FishBuyerRun.asset");
            foreach (string model in new[] { "Sedan4Door", "banks_pickup_regular_long", "ClassicSemi" })
            {
                var vehicle = AssetDatabase.LoadAssetAtPath<VehicleDef>(Vehicles + model + ".asset");
                var root = _stage.Track(new GameObject(model, typeof(Rigidbody2D)));
                root.SetActive(false);
                root.transform.position = centre;
                root.transform.up = Vector2.right;
                root.GetComponent<Rigidbody2D>().gravityScale = 0f;
                var parked = root.AddComponent<ParkedVehicle>();
                parked.Configure(vehicle, true);
                root.SetActive(true);
                var driver = root.GetComponent<VehicleMeshDriver>();
                Assert.IsTrue(parked.IsSkinned);
                VehicleMeshDriver tow = null;
                Vector2 offset = Vector2.zero;
                if (vehicle.Mesh.CanTow)
                {
                    var mesh = AssetDatabase.LoadAssetAtPath<VehicleMeshDef>(Vehicles + "Meshes/TrailerFlatbed28VehicleMesh.asset");
                    var body = _stage.Track(new GameObject("Flatbed"));
                    body.SetActive(false);
                    body.transform.up = Vector2.right;
                    var trailer = body.AddComponent<ParkedTrailer>();
                    trailer.Configure(mesh);
                    body.SetActive(true);
                    Assert.IsTrue(trailer.IsSkinned);
                    tow = body.GetComponent<VehicleMeshDriver>();
                    var plate = vehicle.Mesh.FifthWheel.CouplingPointLocal;
                    offset = VehicleCouplingMath.BodyOriginFromKingpin(new Vector2(plate.y, -plate.x), 90f, mesh.Kingpin);
                }
                for (int pass = 0; pass < 2; pass++)
                for (int frame = 0; frame < 6; frame++)
                {
                    float travel = timetable.CruiseMetresPerSecond * frame * 0.05f;
                    Vector2 at = centre - offset * 0.5f + Vector2.right * travel;
                    root.transform.position = at;
                    if (pass == 1) driver.SetWheelPose(travel, 0f);
                    if (tow != null)
                    {
                        tow.transform.position = at + offset;
                        if (pass == 1) tow.SetWheelPose(travel, 0f);
                    }
                    for (int i = 0; i < 3; i++) yield return null;
                    _stage.SavePlate($"{model}-{pass}-{frame}.png", _stage.Capture());
                    if (frame == 0)
                        Debug.Log($"[WheelPlate] {model} {_stage.Width}x{_stage.Height} at {_stage.Camera.WorldToScreenPoint(at)}, offset {offset}, ortho {_stage.Camera.orthographicSize}");
                }
                root.SetActive(false);
                if (tow != null) tow.gameObject.SetActive(false);
            }
        }
    }
}
#endif
