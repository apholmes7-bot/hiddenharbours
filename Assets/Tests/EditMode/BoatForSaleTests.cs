using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The boats that are sold where they lie: the data, the ground and the water there, and the sale.</summary>
    public class BoatForSaleTests
    {
        const string Dinghy = "boat.sailing_dinghy";

        sealed class Purse : IWallet
        {
            public int Money { get; private set; }
            public Purse(int money) => Money = money;
            public void Add(int amount) => Money += amount;
            public bool TrySpend(int amount)
            {
                if (amount > Money) return false;
                Money -= amount;
                return true;
            }
        }

        static BoatForSaleDef[] Sales => Resources.LoadAll<BoatForSaleDef>(BoatForSaleDef.ResourcesFolder);
        static BoatForSaleDef TheDinghy => Sales.Single(s => s.BoatId == Dinghy);
        static BoatHomeDef HomeOf(string boat) =>
            Resources.LoadAll<BoatHomeDef>(BoatHomeDef.ResourcesFolder).Single(h => h.BoatId == boat);

        [Test]
        public void EverySale_IsWhole_AndItsBoatLiesThereForSale()
        {
            Assert.IsNotEmpty(Sales);
            foreach (BoatForSaleDef sale in Sales)
            {
                Assert.IsNull(sale.ValidationError(), sale.name);
                BoatHomeDef home = HomeOf(sale.BoatId);
                Assert.IsTrue(home.LiesHereForSale, home.name);
                Assert.AreEqual(sale.RegionId, home.RegionId, "her sign and she are in one region");
                Assert.Less(Vector2.Distance(sale.SignAt, home.Position), 10f, "the sign stands by her");
                StringAssert.Contains(MoneyFormat.Balance(sale.Price), sale.SignWords);
                StringAssert.DoesNotContain("{", sale.SignWords);
            }
        }

        [Test]
        public void TheQuestion_UsesTheWordInHerData_AndASaleWithoutOneIsNotWhole()
        {
            BoatForSaleDef sale = Object.Instantiate(TheDinghy);
            try
            {
                string price = MoneyFormat.Balance(sale.Price);
                foreach (string word in new[] { TheDinghy.BoughtAs, "the old tub" })
                {
                    sale.BoughtAs = word;
                    Assert.IsNull(sale.ValidationError());
                    Assert.AreEqual($"{sale.DisplayName}: buy {word} for {price}?", BoatForSale.QuestionFor(sale));
                }
                sale.BoughtAs = " ";
                Assert.IsNotNull(sale.ValidationError());
            }
            finally { Object.DestroyImmediate(sale); }
        }

        [Test]
        public void TheDinghy_Floats_HasAWayOut_AndHerSignIsDry_AtEveryTide()
        {
            var go = new GameObject("Ground");
            try
            {
                var ground = go.AddComponent<TidalTerrain>();
                StPetersBuilder.ConfigureTidalTerrain(ground);
                float low = StPetersBuilder.TideMean - StPetersBuilder.TideAmplitude;
                float high = StPetersBuilder.TideMean + StPetersBuilder.TideAmplitude;
                BoatHomeDef home = HomeOf(Dinghy);
                BoatHullDef hull = home.Hull;
                Assert.Greater(ground.ElevationAt(TheDinghy.SignAt), high, "the sign's foot is dry");
                float bearing = home.HeadingDegrees * Mathf.Deg2Rad;
                var bow = new Vector2(Mathf.Sin(bearing), Mathf.Cos(bearing));
                var side = new Vector2(bow.y, -bow.x) * HullPresence.HalfBeamOf(hull);
                void Floats(Vector2 at, string where) => Assert.LessOrEqual(ground.ElevationAt(at) + hull.DraughtMeters, low,
                    $"{where}, at {at}, she would touch at low water");
                for (float along = -hull.LengthMeters / 2f; along <= hull.LengthMeters / 2f; along += 0.25f)
                    for (int s = -1; s <= 1; s++) Floats(home.Position + bow * along + side * s, "where she lies");
                // Straight ahead is the shelf before the ferry's landing: her way out is to the east of it.
                Vector2 away = (WayOut - home.Position).normalized, abeam = new Vector2(away.y, -away.x);
                for (float along = 0f; along <= Vector2.Distance(home.Position, WayOut); along += 0.25f)
                    for (int s = -1; s <= 1; s++)
                        Floats(home.Position + away * along + abeam * s * HullPresence.HalfBeamOf(hull), "on her way out");
                Assert.Greater(ground.ElevationAt(home.TiedTo), low + 1f, "her line is ashore, not in the channel");
            }
            finally { Object.DestroyImmediate(go); }
        }

        // The Go-Between, from her art and her plan (she is not in the game yet): 16 m by 4.6 m, her berth at the
        // landing, off it to the north east as the last scene draws her, and the plan's way out along y -12.
        const float FerryLength = 16f, FerryHalfBeam = 2.3f, RoomMetres = 2f;
        static readonly Vector2 FerryBerth = new Vector2(204.5f, -15.6f), FerryOff = new Vector2(205.4f, -13.2f);
        static readonly Vector2 WayOut = new Vector2(214f, -7f);

        static IEnumerable<(string, HullFootprint)> FerryLiesOrPasses()
        {
            HullFootprint At(Vector2 at, float heading) => HullFootprint.FromHeading(at, heading, FerryLength, FerryHalfBeam);
            yield return ("the ferry at her landing", At(FerryBerth, 90f));
            for (float heading = 45f; heading <= 90f; heading += 5f) yield return ("the ferry swinging out", At(FerryOff, heading));
            for (float t = 0f; t <= 1f; t += 0.05f)
            {
                yield return ("the ferry in the last scene", At(Vector2.Lerp(FerryOff, new Vector2(212.6f, -12.3f), t), 45f));
                yield return ("the ferry going out", At(Vector2.Lerp(FerryBerth, new Vector2(212f, -12f), t), 64.4f));
                yield return ("the ferry outside", At(Vector2.Lerp(new Vector2(212f, -12f), new Vector2(250f, -12f), t), 90f));
            }
        }

        [Test]
        public void TheDinghyWithHerBoomOut_LiesTwoMetresClear_OfTheFerryAndTheIslandBoat()
        {
            BoatHomeDef home = HomeOf(Dinghy);
            BoatHullDef hull = home.Hull;
            var rig = AssetDatabase.LoadAssetAtPath<SailRigDef>("Assets/_Project/Data/Boats/SailRigs/SailingDinghy.asset");
            float bearing = home.HeadingDegrees * Mathf.Deg2Rad;
            var bow = new Vector2(Mathf.Sin(bearing), Mathf.Cos(bearing));
            var side = new Vector2(bow.y, -bow.x);
            var hers = new List<Vector2>();
            for (float along = -0.5f; along <= 0.5f; along += 0.05f)
                for (int s = -1; s <= 1; s++)
                    hers.Add(home.Position + bow * along * hull.LengthMeters + side * s * HullPresence.HalfBeamOf(hull));
            Vector2 gooseneck = home.Position + bow * (rig.MastY - rig.GooseneckAft);
            for (float a = -90f; a <= 90f; a += 5f)      // everywhere the end of the boom can swing, side to side over the stern
                hers.Add(gooseneck + (-bow * Mathf.Cos(a * Mathf.Deg2Rad) + side * Mathf.Sin(a * Mathf.Deg2Rad)) * rig.BoomLength);

            var pots = AssetDatabase.LoadAssetAtPath<HiddenHarbours.Fishing.NpcPotDayDef>("Assets/_Project/Data/Traps/StpLandryMoniquePotDay.asset");
            var island = AssetDatabase.LoadAssetAtPath<BoatHullDef>("Assets/_Project/Data/Boats/LobsterInshoreHardtopNorthumberland.asset");
            var others = FerryLiesOrPasses().ToList();
            others.Add(("the island boat's berth", HullFootprint.FromHeading(pots.BerthPosition, pots.BerthHeadingDegrees,
                island.LengthMeters, HullPresence.HalfBeamOf(island))));
            foreach ((string who, HullFootprint there) in others)
                Assert.GreaterOrEqual(hers.Min(p => there.DistanceTo(p)), RoomMetres, who);
        }

        [Test]
        public void HerDataSays_NoAutopilot_AndTwoUnitsOfHold()
        {
            BoatHullDef hull = HomeOf(Dinghy).Hull;
            Assert.IsFalse(hull.AutopilotOffered);
            Assert.AreEqual(2, hull.HoldUnits);
            Assert.IsTrue(hull.HasSailPlan);
        }

        [Test]
        public void TheSale_TakesThePriceOnce_AndLeavesTheBoatInUseAlone()
        {
            var save = new StoryGateTests.FlagSave { Current = SaveMigration.NewGame() };
            save.Current.ActiveHullId = "boat.dory";
            save.Current.OwnedBoats = new List<string> { "boat.dory" };
            BoatForSaleDef sale = TheDinghy;
            var bought = new List<BoatPurchased>();
            void Heard(BoatPurchased e) => bought.Add(e);
            EventBus.Subscribe<BoatPurchased>(Heard);
            try
            {
                var poor = new Purse(sale.Price - 1);
                Assert.IsFalse(BoatForSale.TryBuy(sale, save, poor));
                Assert.AreEqual(sale.Price - 1, poor.Money);
                Assert.IsFalse(BoatForSale.IsHis(sale, save));
                Assert.IsEmpty(bought);

                var purse = new Purse(sale.Price + 20);
                Assert.IsTrue(BoatForSale.TryBuy(sale, save, purse));
                Assert.AreEqual(20, purse.Money);
                Assert.IsTrue(BoatForSale.IsHis(sale, save));
                CollectionAssert.Contains(save.Current.RepairedBoats, Dinghy, "she needs no mending");
                Assert.AreEqual("boat.dory", save.Current.ActiveHullId, "his boat is still the one he sailed");
                Assert.AreEqual(1, bought.Count);
                Assert.IsTrue(bought[0].KeepsHerPlace);

                purse.Add(sale.Price);
                Assert.IsFalse(BoatForSale.TryBuy(sale, save, purse), "she is sold once");
                Assert.AreEqual(sale.Price + 20, purse.Money);
                Assert.AreEqual(1, save.Current.OwnedBoats.Count(b => b == Dinghy));
            }
            finally { EventBus.Unsubscribe<BoatPurchased>(Heard); }
        }
    }
}
