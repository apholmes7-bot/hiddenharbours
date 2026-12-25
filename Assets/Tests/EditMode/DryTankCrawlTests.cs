using System.Reflection;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The dry-tank crawl's arithmetic, its two shipped numbers, and its words. The boats
    /// themselves are driven in <c>DryTankCrawlPlayTests</c>.</summary>
    public class DryTankCrawlTests
    {
        const float Knot = SailDrive.MetresPerSecondPerKnot;

        [Test]
        public void TheShare_IsTheCrawlOverHerTopSpeed()
        {
            Assert.AreEqual(0.375f, DryTankCrawl.PowerShare(1.5f, 4f * Knot), 1e-5f);
            Assert.AreEqual(0.075f, DryTankCrawl.PowerShare(1.5f, 20f * Knot), 1e-5f);
        }

        [Test]
        public void TheShare_NeverSpeedsHerUp_AndSurvivesBadNumbers()
        {
            Assert.AreEqual(1f, DryTankCrawl.PowerShare(1.5f, 1f * Knot), "already slower than the crawl");
            Assert.AreEqual(1f, DryTankCrawl.PowerShare(1.5f, 0f), "no top speed to share out");
            Assert.AreEqual(0f, DryTankCrawl.PowerShare(0f, 4f), "0 knots is a dead engine, if it is ever asked for");
            Assert.AreEqual(0f, DryTankCrawl.PowerShare(float.NaN, 4f));
        }

        [Test]
        public void TheEase_TakesTheSecondsItIsGiven_BothWays()
        {
            float dry = 0f;
            for (int i = 0; i < 74; i++) dry = DryTankCrawl.Ease(dry, true, 0.02f, 1.5f);
            Assert.Less(dry, 1f);
            dry = DryTankCrawl.Ease(DryTankCrawl.Ease(dry, true, 0.02f, 1.5f), true, 0.02f, 1.5f);
            Assert.AreEqual(1f, dry, 1e-5f);
            Assert.AreEqual(0.5f, DryTankCrawl.Ease(1f, false, 0.75f, 1.5f), 1e-5f);
            Assert.AreEqual(1f, DryTankCrawl.Ease(0f, true, 0.02f, 0f), "0 seconds is at once");
        }

        [Test]
        public void TheShippedNumbers_AreTheDesignedOnes()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
            Assert.AreEqual(FuelSettings.Default.DryTankCrawlKnots, config.Fuel.DryTankCrawlKnots, 1e-6f,
                "an omitted key reads 0, and 0 strands every motor boat");
            Assert.AreEqual(FuelSettings.Default.DryTankEaseSeconds, config.Fuel.DryTankEaseSeconds, 1e-6f);
            Assert.AreEqual(1.5f, config.Fuel.DryTankCrawlKnots, 1e-6f);
        }

        [Test]
        public void TheWords_NameTheFuelSheBurns()
        {
            StringAssert.Contains("gas", BoatFuelTank.LowNotice(FuelGrades.Gas));
            StringAssert.Contains("gas", BoatFuelTank.DryNotice(FuelGrades.Gas));
            StringAssert.Contains("diesel", BoatFuelTank.DryNotice(FuelGrades.Diesel));
        }

        [Test]
        public void ASaveMadeDry_LoadsDry_AndWritesTheSameRowBack()
        {
            var hull = ScriptableObject.CreateInstance<BoatHullDef>();
            var go = new GameObject("dry save");
            var was = GameServices.Save;
            try
            {
                hull.Id = "boat.test_dry_save";
                hull.FuelCapacityLitres = 10f;
                hull.FuelGrade = FuelGrades.Gas;
                var save = new Memory();
                save.Current.HullFuel.Add(new HullFuelDto(hull.Id, 0f));
                GameServices.Save = save;
                var tank = go.AddComponent<BoatFuelTank>();
                tank.Configure(hull);
                Assert.AreEqual(BoatFuelState.Dry, tank.State);
                typeof(BoatFuelTank).GetMethod("FixedUpdate", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(tank, null);
                Assert.AreEqual(1, save.Current.HullFuel.Count);
                Assert.AreEqual(0f, save.Current.HullFuel[0].Litres);
            }
            finally
            {
                GameServices.Save = was;
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(hull);
                GameServices.ActiveBoatFuel = null;
            }
        }

        sealed class Memory : ISaveService
        {
            public SaveData Current { get; } = new SaveData { HullFuel = new System.Collections.Generic.List<HullFuelDto>() };
            public bool GetFlag(string key) => false;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }
    }
}