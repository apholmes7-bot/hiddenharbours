#if UNITY_EDITOR
using System.IO;
using HiddenHarbours.Tools.RigBaking;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    public class WorkingRoadTests
    {
        [System.Serializable] class Pick { public string id; public Body BODY; }
        [System.Serializable] class Body { public float mass_kg; }

        [Test]
        public void EveryPublishedBuildHasItsOwnWorkingChassis()
        {
            var picks = WorkingRoadBake.Sidecars();
            Assert.That(picks, Has.Length.EqualTo(35));
            foreach (string file in picks)
            {
                var pick = JsonUtility.FromJson<Pick>(File.ReadAllText(file));
                string key = pick.id.Substring("vehicle.".Length);
                var def = AssetDatabase.LoadAssetAtPath<VehicleDef>($"Assets/_Project/Data/Vehicles/{key}.asset");
                Assert.IsNotNull(def, key);
                Assert.AreEqual(pick.id, def.Id);
                Assert.IsTrue(def.WorkFleetOnly, key);
                Assert.IsTrue(def.IsUsable(), key);
                Assert.AreEqual(pick.BODY.mass_kg, def.MassKg);
                Assert.Positive(def.MaxSpeedMetersPerSecond);
                Assert.Positive(def.Mesh.FullLockTurnRadiusMeters);
                Assert.Positive(def.Mesh.SeatCount);
                Assert.IsFalse(def.Mesh.CanTow, key + " lacks a published vertical rating");
                Assert.Negative(def.Mesh.DriveDoorLocal.x);
                Assert.GreaterOrEqual(def.Mesh.HeadLenses.Length, 2);
                Assert.GreaterOrEqual(def.Mesh.TailLenses.Length, 2);
                Assert.IsTrue(def.Mesh.SourceFaceBuilder.Contains("variant:"));
            }
        }

        [TestCase("banks_pickup_deck")]
        [TestCase("creek_panel")]
        [TestCase("strait_freight_short")]
        public void OnlyMeasuredContainersFit(string key)
        {
            var truck = AssetDatabase.LoadAssetAtPath<VehicleDef>($"Assets/_Project/Data/Vehicles/{key}.asset");
            Assert.IsTrue(truck.Fits("container.lobster_crate"));
            Assert.IsTrue(truck.Fits("container.fish_tray"));
            Assert.IsTrue(truck.Fits("container.clam_tote"));
            Assert.IsFalse(truck.Fits("tool.shovel"));
            Assert.IsFalse(truck.Fits(null));
            Assert.Positive(truck.CargoSpot.z);
        }

        [Test]
        public void AnUnlentTruckRefusesTheDoor()
        {
            var root = new GameObject();
            try
            {
                var parked = root.AddComponent<ParkedVehicle>();
                var def = AssetDatabase.LoadAssetAtPath<VehicleDef>("Assets/_Project/Data/Vehicles/banks_pickup_deck.asset");
                parked.Configure(def, true, lent: false);
                Assert.IsFalse(parked.Door.IsDrivable);
                parked.Configure(def, true, lent: true);
                Assert.IsTrue(parked.Door.IsDrivable);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
#endif
