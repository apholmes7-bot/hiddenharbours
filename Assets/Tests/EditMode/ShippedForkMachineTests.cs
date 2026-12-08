using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The shipped machines that wear pallet forks: each def names its implement, its fork heel is the
    /// anchor its own art publishes, the implement's mast travel is the body's drawn travel, and a lift,
    /// carry and set-down of the shipped pallet with the SHIPPED def keeps every unit of goods. The fork
    /// component is stepped directly (its FixedUpdate body), as in <see cref="VehicleForkTests"/>, so no
    /// physics or scene is involved.
    ///
    /// <para><b>The frame.</b> A body's gameplay sidecar publishes <c>FORKS.fork_heel</c> as [x, y, z]
    /// metres from the ground beneath the centre of the wheelbase, +x her right, +y her nose, +z up. That
    /// is the same origin and the same plan axes as <see cref="VehicleDef.ForkMountLocal"/> (and as the
    /// drive door, which the baker copies across unchanged), so the mount is the anchor's (x, y); its z is
    /// the heel's height at rest, which the implement's own <c>MinLiftMeters</c> owns.</para>
    /// </summary>
    public class ShippedForkMachineTests
    {
        public sealed class Machine
        {
            public string DefPath, SidecarPath, VehicleId, ImplementId;
            public override string ToString() => VehicleId;
        }

        /// <summary>Every shipped machine that carries forks. A def with forks that is not listed here
        /// fails <see cref="VehicleForkTests.OnlyTheFittedMachines_CarryForks"/>.</summary>
        public static readonly Machine[] Machines =
        {
            new Machine
            {
                DefPath = "Assets/_Project/Data/Vehicles/CompactTractor.asset",
                SidecarPath = "docs/art/rigs/gameplay/vehicles/tractorIsoRig.compactTractor.gameplay.json",
                VehicleId = "vehicle.compact_tractor",
                ImplementId = "implement.tractor_forks",
            },
            new Machine
            {
                DefPath = "Assets/_Project/Data/Vehicles/Forklift.asset",
                SidecarPath = "docs/art/rigs/gameplay/vehicles/forkliftIsoRig.forklift.gameplay.json",
                VehicleId = "vehicle.forklift",
                ImplementId = "implement.forklift_forks",
            },
        };

        const string PalletPath = "Assets/_Project/Data/Vehicles/Pallets/PalletGma.asset";
        const string GroceriesPath = "Assets/_Project/Data/Resources/IslandSupply/Goods/Groceries.asset";
        const string PropanePath = "Assets/_Project/Data/Resources/IslandSupply/Goods/Propane.asset";
        const float GroceriesUnits = 120f, PropaneUnits = 40f;
        const float Dt = 0.02f;
        const float AnchorTolerance = 1e-4f;

        readonly List<Object> _made = new List<Object>();
        readonly List<ForkRefused> _refused = new List<ForkRefused>();
        readonly List<LoadLifted> _lifted = new List<LoadLifted>();
        readonly List<LoadSetDown> _setDown = new List<LoadSetDown>();

        [SetUp]
        public void SetUp()
        {
            Liftables.Clear();
            EventBus.Subscribe<ForkRefused>(OnRefused);
            EventBus.Subscribe<LoadLifted>(OnLifted);
            EventBus.Subscribe<LoadSetDown>(OnSetDown);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<ForkRefused>(OnRefused);
            EventBus.Unsubscribe<LoadLifted>(OnLifted);
            EventBus.Unsubscribe<LoadSetDown>(OnSetDown);
            _refused.Clear();
            _lifted.Clear();
            _setDown.Clear();
            Liftables.Clear();
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
        }

        void OnRefused(ForkRefused e) => _refused.Add(e);
        void OnLifted(LoadLifted e) => _lifted.Add(e);
        void OnSetDown(LoadSetDown e) => _setDown.Add(e);

        static T Load<T>(string path) where T : Object
        {
            var t = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.That(t, Is.Not.Null, path);
            return t;
        }

        // ---- the sidecar's FORKS block ----------------------------------------------------------------

        static string ForksBlock(Machine m)
        {
            Assert.That(File.Exists(m.SidecarPath), Is.True, m.SidecarPath);
            string json = File.ReadAllText(m.SidecarPath);
            int at = json.IndexOf("\"FORKS\"", System.StringComparison.Ordinal);
            Assert.That(at, Is.GreaterThanOrEqualTo(0), $"{m.SidecarPath} publishes no FORKS block");
            return json.Substring(at);
        }

        static Vector3 PublishedHeel(Machine m)
        {
            Match h = Regex.Match(ForksBlock(m),
                "\"fork_heel\"\\s*:\\s*\\[\\s*([-0-9.eE]+)\\s*,\\s*([-0-9.eE]+)\\s*,\\s*([-0-9.eE]+)\\s*\\]");
            Assert.That(h.Success, Is.True, $"{m.SidecarPath}: FORKS.fork_heel is not a numeric [x, y, z]");
            return new Vector3(F(h.Groups[1].Value), F(h.Groups[2].Value), F(h.Groups[3].Value));
        }

        static float PublishedTravel(Machine m)
        {
            Match t = Regex.Match(ForksBlock(m), "\"travel_m\"\\s*:\\s*([-0-9.eE]+)");
            Assert.That(t.Success, Is.True, $"{m.SidecarPath}: FORKS.travel_m is not a number");
            return F(t.Groups[1].Value);
        }

        static float F(string s) => float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);

        // ---- the shipped data -------------------------------------------------------------------------

        [TestCaseSource(nameof(Machines))]
        public void TheShippedMachine_NamesItsForks(Machine m)
        {
            var def = Load<VehicleDef>(m.DefPath);
            Assert.That(def.Id, Is.EqualTo(m.VehicleId));
            Assert.That(def.Forks, Is.Not.Null, $"{def.Id} names no forks");
            Assert.That(def.Forks.Id, Is.EqualTo(m.ImplementId));
            Assert.That(def.Forks.IsUsable(), Is.True, $"{m.ImplementId} is not usable");
            Assert.That(def.Forks.Carrier, Is.Not.Null, "the rating is a supply carrier's, never a second number");
            Assert.That(def.ForkMountName, Is.EqualTo("fork_heel"));
        }

        [TestCaseSource(nameof(Machines))]
        public void TheForkHeel_IsTheAnchorHerArtPublishes(Machine m)
        {
            var def = Load<VehicleDef>(m.DefPath);
            Vector3 heel = PublishedHeel(m);
            Assert.That(def.ForkMountLocal.x, Is.EqualTo(heel.x).Within(AnchorTolerance), "heel x (her right)");
            Assert.That(def.ForkMountLocal.y, Is.EqualTo(heel.y).Within(AnchorTolerance), "heel y (her nose)");
            Assert.That(def.ForkMountLocal.y, Is.GreaterThan(def.Mesh.FrontAxleY),
                "the heel is ahead of her front axle: the blades run forward of her");
        }

        [TestCaseSource(nameof(Machines))]
        public void TheMastTravel_IsTheBodysDrawnTravel(Machine m)
        {
            var def = Load<VehicleDef>(m.DefPath);
            float travel = def.Forks.MaxLiftMeters - def.Forks.MinLiftMeters;
            Assert.That(travel, Is.EqualTo(PublishedTravel(m)).Within(AnchorTolerance),
                "one mast travel: the body's drawn FORKS.travel_m");
        }

        // ---- the forks at work ------------------------------------------------------------------------

        [TestCaseSource(nameof(Machines))]
        public void TheShippedMachine_LiftsCarriesAndSetsDownTheShippedPallet_WithEveryUnitIntact(Machine m)
        {
            var def = Load<VehicleDef>(m.DefPath);
            var kind = Load<PalletDef>(PalletPath);
            var groceries = Load<IslandGoodDef>(GroceriesPath);
            var propane = Load<IslandGoodDef>(PropanePath);

            var go = new GameObject("ShippedForkMachine", typeof(Rigidbody2D));
            _made.Add(go);
            var controller = go.AddComponent<VehicleController>();
            controller.SetVehicle(def);
            var forks = go.AddComponent<ForkCarrier>();
            Assert.That(forks.HasForks, Is.True);

            Vector2 under = def.ForkMountLocal + new Vector2(0f, kind.DepthMeters * 0.5f);
            var palletGo = new GameObject("Pallet_shipped");
            _made.Add(palletGo);
            palletGo.transform.position = under;
            var pallet = palletGo.AddComponent<Pallet>();
            pallet.Configure(kind, "pallet.shipped_machine");
            Liftables.Register(pallet);   // OnEnable does not run for an EditMode-added component
            Assert.That(pallet.TryLoad(groceries, GroceriesUnits), Is.True);
            Assert.That(pallet.TryLoad(propane, PropaneUnits), Is.True);
            GoodsLine[] before = { pallet.LineAt(0), pallet.LineAt(1) };

            Hold(forks, 1f, 50);
            Assert.That(forks.Load, Is.SameAs(pallet), $"{def.Id}: in its pockets and raised, the pallet is on the forks");
            Assert.That(pallet.Support, Is.EqualTo(LoadSupportKind.Forks));
            Assert.That(pallet.LiftMeters, Is.GreaterThan(0f));
            Assert.That(_lifted.Count, Is.EqualTo(1));
            Assert.That(_lifted[0].VehicleId, Is.EqualTo(m.VehicleId));

            go.transform.SetPositionAndRotation(new Vector3(-8f, 18f, 0f), Quaternion.Euler(0f, 0f, 90f));
            forks.Step(Dt);
            Vector2 expect = ForkMath.ToWorld(new Vector2(-8f, 18f), 90f, under);
            Assert.That(Vector2.Distance(pallet.Position, expect), Is.LessThan(1e-4f), "the pallet rides her forks");

            Hold(forks, -1f, 200);
            Assert.That(forks.Load, Is.Null);
            Assert.That(pallet.Support, Is.EqualTo(LoadSupportKind.Ground));
            Assert.That(pallet.LiftMeters, Is.EqualTo(0f));
            Assert.That(_setDown.Count, Is.EqualTo(1));
            Assert.That(Vector2.Distance(_setDown[0].Position, expect), Is.LessThan(1e-4f));
            Assert.That(_refused, Is.Empty);

            Assert.That(pallet.LineCount, Is.EqualTo(before.Length), "goods conservation: no line lost or added");
            for (int i = 0; i < before.Length; i++)
            {
                Assert.That(pallet.LineAt(i).Good, Is.SameAs(before[i].Good));
                Assert.That(pallet.LineAt(i).Units, Is.EqualTo(before[i].Units), "goods conservation: units exact");
            }
        }

        static void Hold(ForkCarrier forks, float demand, int ticks)
        {
            forks.LiftDemand = demand;
            for (int i = 0; i < ticks; i++) forks.Step(Dt);
            forks.LiftDemand = 0f;
            forks.Step(Dt);
        }
    }
}
