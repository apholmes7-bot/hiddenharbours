using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEditor;

namespace HiddenHarbours.Tests.EditMode
{
    public class ShortTowTests
    {
        const string Folder = "Assets/_Project/Data/Vehicles/";
        VehicleDef Pickup => AssetDatabase.LoadAssetAtPath<VehicleDef>(Folder + "banks_pickup_crew_short.asset");

        [TestCase(0, 400, 645, 72, 573, 1628, 1424)]
        [TestCase(1, 320, 935, 104, 831, 1619, 1465)]
        public void ReactionsUseTheSeatBallAndAxlePositions(int index, float kg, int gross,
            int tongue, int axle, int front, int rear)
        {
            var truck = Pickup;
            var r = truck.BallTrailers[index];
            var w = new TrailerRating.Weights(r, truck, kg);
            Assert.AreEqual(truck.Mesh.ReceiverBall.y, r.BallY);
            Assert.AreEqual(1500, r.TowKg);
            Assert.AreEqual(150, r.TongueKg);
            Assert.AreEqual(950, r.TrailerAxleKg);
            Assert.AreEqual(index == 0 ? 650 : 750, r.CargoKg);
            Assert.AreEqual(2100, r.FrontKg);
            Assert.AreEqual(2700, r.RearKg);
            Assert.AreEqual(4250, r.TruckKg);
            Assert.AreEqual(gross, w.Gross);
            Assert.AreEqual(tongue, w.Tongue, 0.51);
            Assert.AreEqual(axle, w.Axle, 0.51);
            Assert.AreEqual(front, w.Front, 0.51);
            Assert.AreEqual(rear, w.Rear, 0.51);
            Assert.IsNull(r.Refusal(truck, r.BodyId, r.LoadId, r.Units, kg, true, true));
        }

        [Test]
        public void EachLimitCanRefuseIndependently()
        {
            var truck = UnityEngine.Object.Instantiate(Pickup);
            var r = UnityEngine.Object.Instantiate(truck.BallTrailers[1]);
            truck.BallTrailers = new[] { r };
            string Check(float kg = 320, bool secured = true, bool empty = true) =>
                r.Refusal(truck, r.BodyId, r.LoadId, 2, kg, secured, empty);
            try
            {
                StringAssert.Contains("bed", Check(empty:false));
                StringAssert.Contains("Secure", Check(secured:false));
                StringAssert.Contains("hitch", Check(620));
                StringAssert.Contains("cargo", Check(380));
                r.TongueKg = 100;
                StringAssert.Contains("ball", Check());
                r.TongueKg = 0;
                Assert.False(r.Accepts(truck, r.BodyId, r.LoadId, 2));
                r.TongueKg = 150;
                r.TrailerAxleKg = 830;
                StringAssert.Contains("trailer axle", Check());
                r.TrailerAxleKg = 950;
                r.FrontKg = 1600;
                StringAssert.Contains("front axle", Check());
                r.FrontKg = 2100;
                r.RearKg = 1400;
                StringAssert.Contains("rear axle", Check());
                r.RearKg = 2700;
                r.TruckKg = 3000;
                StringAssert.Contains("overloaded", Check());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(r);
                UnityEngine.Object.DestroyImmediate(truck);
            }
        }

        [TestCase("HightopVan"), TestCase("creek_highroof"),
         TestCase("creek_panel"), TestCase("strait_cube")]
        public void CargoVansUseTheVanRecordings(string name) =>
            Assert.AreEqual(HiddenHarbours.Core.RoadMotor.Van, AssetDatabase.LoadAssetAtPath<VehicleDef>(Folder + name + ".asset").EngineSound);

        [Test]
        public void OnlyTheseTwoFixedCombinationsHaveRatings()
        {
            var truck = Pickup;
            var ratings = truck.BallTrailers;
            Assert.AreEqual(2, ratings.Length);
            Assert.True(ratings[0].Accepts(truck, "vehiclemesh.trailer_bunk_dory", "boat.dory", 1));
            Assert.True(ratings[1].Accepts(truck, "vehiclemesh.trailer_utility_short", "palletload.fish_totes", 2));
            foreach (var r in ratings)
            {
                Assert.False(r.Accepts(truck, r.BodyId, "boat.go_fast", 1));
                Assert.False(r.Accepts(truck, r.BodyId, r.LoadId, r.Units - 1));
                Assert.False(r.Accepts(truck, r.BodyId, r == ratings[0] ? ratings[1].LoadId : ratings[0].LoadId, r.Units));
                Assert.False(r.Accepts(truck, "vehiclemesh.trailer_bunk_punt", r.LoadId, r.Units));
            }
            foreach (var guid in AssetDatabase.FindAssets("t:VehicleDef", new[] { Folder.TrimEnd('/') }))
            {
                var other = AssetDatabase.LoadAssetAtPath<VehicleDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (other != truck) Assert.That(other.BallTrailers, Is.Null.Or.Empty, other.Id);
            }
        }
    }
}