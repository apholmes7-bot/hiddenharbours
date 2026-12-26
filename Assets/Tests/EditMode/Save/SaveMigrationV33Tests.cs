using HiddenHarbours.Core;
using NUnit.Framework;

namespace HiddenHarbours.Tests.EditMode
{
    public class SaveMigrationV33Tests
    {
        const string V32 = "{\"SchemaVersion\":32,\"Money\":77,\"WorldSeed\":56,\"PotStacks\":[]," +
            "\"Pallets\":[{\"PalletId\":\"p1\",\"KindId\":\"pallet.gma\",\"X\":-12,\"Y\":3.25,\"Bearing\":90," +
            "\"Goods\":[{\"GoodId\":\"islandgood.bait\",\"Units\":3}]}]}";

        [Test]
        public void OldFileKeepsGroundPoseGoodsAndWorld()
        {
            var save = SaveSerialization.FromJson(V32);
            Assert.AreEqual(SaveMigration.CurrentVersion, save.SchemaVersion);
            Assert.AreEqual(77, save.Money);
            Assert.AreEqual(56, save.WorldSeed);
            Assert.IsEmpty(save.RoadVehicles);
            var p = PalletRows.Find(save, "p1");
            Assert.AreEqual(0, p.SupportKind);
            Assert.AreEqual(-12, p.X);
            Assert.AreEqual(3.25f, p.Y);
            Assert.AreEqual(90, p.Bearing);
            Assert.AreEqual(3, p.Goods[0].Units);
        }

        [Test]
        public void TwoPlacementsRoundTripWithOneUpdatedAndSupported()
        {
            var save = SaveSerialization.FromJson(V32);
            RoadVehicleRows.Write(save, "a", "r", 1, 2, 3);
            RoadVehicleRows.Write(save, "b", "r", 4, 5, 6);
            RoadVehicleRows.Write(save, "a", "r", 7, 8, 9);
            var p = save.Pallets[0];
            p.SupportKind = (int)LoadSupportKind.VehicleBed;
            p.VehicleInstanceId = "a";
            p.BayId = "bed";
            p.SlotId = "rear";
            p.LocalBearingDegrees = 180;
            var json = SaveSerialization.ToJson(save);
            var loaded = SaveSerialization.FromJson(json);
            Assert.AreEqual(2, loaded.RoadVehicles.Count);
            Assert.AreEqual(9, RoadVehicleRows.Find(loaded, "a").Bearing);
            Assert.AreEqual(json, SaveSerialization.ToJson(loaded));
        }

        [Test]
        public void BadSupportFallsBackWithoutLosingGoodsAndFirstValidPoseWins()
        {
            var save = SaveSerialization.FromJson(V32);
            save.RoadVehicles.Add(null);
            RoadVehicleRows.Write(save, "a", "r", float.NaN, 0, 0);
            save.RoadVehicles.Add(new RoadVehicleRowDto { VehicleInstanceId = "a", Region = "r", X = 1 });
            save.RoadVehicles.Add(new RoadVehicleRowDto { VehicleInstanceId = "a", Region = "r", X = 2 });
            save.Pallets[0].SupportKind = (int)LoadSupportKind.VehicleBed;
            SaveMigration.Migrate(save);
            Assert.AreEqual(1, save.RoadVehicles.Count);
            Assert.AreEqual(1, save.RoadVehicles[0].X);
            Assert.AreEqual(0, save.Pallets[0].SupportKind);
            Assert.AreEqual(1, save.Pallets[0].Goods.Count);
            var once = SaveSerialization.ToJson(save);
            Assert.AreEqual(once, SaveSerialization.ToJson(SaveMigration.Migrate(save)));
        }
    }
}
