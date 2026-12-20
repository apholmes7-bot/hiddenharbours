using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEditor;

namespace HiddenHarbours.Tests.EditMode
{
    public class ShortTowTests
    {
        const string Folder = "Assets/_Project/Data/Vehicles/";
        VehicleDef Pickup => AssetDatabase.LoadAssetAtPath<VehicleDef>(Folder + "banks_pickup_crew_short.asset");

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