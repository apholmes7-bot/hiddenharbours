#if UNITY_EDITOR
using System.IO;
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
            var picks = Directory.GetFiles("docs/art/rigs/road-fleet-kit-2", "*.gameplay.json", SearchOption.AllDirectories);
            Assert.That(picks, Has.Length.EqualTo(35));
            foreach (string file in picks)
            {
                var pick = JsonUtility.FromJson<Pick>(File.ReadAllText(file));
                string key = pick.id.Substring("vehicle.".Length);
                var def = AssetDatabase.LoadAssetAtPath<VehicleDef>($"Assets/_Project/Data/Vehicles/{key}.asset");
                Assert.IsNotNull(def, key);
                Assert.AreEqual(pick.id, def.Id);
                Assert.IsTrue(def.IsUsable(), key);
                Assert.AreEqual(pick.BODY.mass_kg, def.MassKg);
                Assert.Positive(def.MaxSpeedMetersPerSecond);
                Assert.Positive(def.Mesh.FullLockTurnRadiusMeters);
                Assert.Positive(def.Mesh.SeatCount);
                Assert.Negative(def.Mesh.DriveDoorLocal.x);
                Assert.GreaterOrEqual(def.Mesh.HeadLenses.Length, 2);
                Assert.GreaterOrEqual(def.Mesh.TailLenses.Length, 2);
                Assert.IsTrue(def.Mesh.SourceFaceBuilder.Contains("variant:"));
            }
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
