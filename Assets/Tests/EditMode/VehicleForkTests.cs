using System.Collections.Generic;
using System.Reflection;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// Pallet forks and pallets: the lift rules (rating by height and load centre, pick-up geometry, the
    /// set-down room check), the loaded handling limits, goods conservation through a carry, the refusals,
    /// the lever's input path and the shipped data. The fork component is stepped directly (its FixedUpdate
    /// body) on a stand-in machine, so no physics or scene is involved.
    /// </summary>
    public class VehicleForkTests
    {
        const string ForksPath = "Assets/_Project/Data/Vehicles/Implements/TractorForks.asset";
        const string PalletPath = "Assets/_Project/Data/Vehicles/Pallets/PalletGma.asset";
        const float Dt = 0.02f;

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

        // ---- fixture ---------------------------------------------------------------------------------

        T Make<T>() where T : ScriptableObject
        {
            var t = ScriptableObject.CreateInstance<T>();
            _made.Add(t);
            return t;
        }

        CarrierDef Carrier(string id, float ratedKg, float capacityKg, float litres, float tare)
        {
            var c = Make<CarrierDef>();
            c.Id = id;
            c.RatedKg = ratedKg;
            c.CapacityKg = capacityKg;
            c.CapacityLitres = litres;
            c.TareKg = tare;
            return c;
        }

        ForkImplementDef Forks(float ratedKg = 600f)
        {
            var f = Make<ForkImplementDef>();
            f.Id = "implement.test_forks";
            f.Carrier = Carrier("carrier.test_forks", ratedKg, ratedKg, 1486f, 0f);
            return f;   // every other field at the class defaults, which match the shipped asset
        }

        PalletDef PalletKind()
        {
            var p = Make<PalletDef>();
            p.Id = "pallet.test";
            p.Carrier = Carrier("carrier.test_pallet", 1000f, 1000f, 1486f, 20f);
            return p;
        }

        IslandGoodDef Good(string id, float dailyUnits, float dailyKg, float dailyLitres)
        {
            var g = Make<IslandGoodDef>();
            g.Id = id;
            g.DailyUnits = dailyUnits;
            g.DailyMassKg = dailyKg;
            g.DailyVolumeLitres = dailyLitres;
            return g;
        }

        sealed class Machine
        {
            public GameObject Go;
            public VehicleController Controller;
            public ForkCarrier Forks;
            public VehicleDef Def;
        }

        // The stand-in: a quad-sized machine with the forks' heel 1.2 m ahead of her root.
        static readonly Vector2 Heel = new Vector2(0f, 1.2f);

        Machine BuildMachine(ForkImplementDef forks)
        {
            var def = Make<VehicleDef>();
            def.Id = "vehicle.test_forks";
            def.Forks = forks;
            def.ForkMountLocal = Heel;
            var go = new GameObject("ForkMachine", typeof(Rigidbody2D));
            _made.Add(go);
            var controller = go.AddComponent<VehicleController>();
            controller.SetVehicle(def);
            var carrier = go.AddComponent<ForkCarrier>();
            return new Machine { Go = go, Controller = controller, Forks = carrier, Def = def };
        }

        Pallet BuildPallet(PalletDef kind, string key, Vector2 at, float heading = 0f)
        {
            var go = new GameObject("Pallet_" + key);
            _made.Add(go);
            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, heading));
            var p = go.AddComponent<Pallet>();
            p.Configure(kind, key);
            Liftables.Register(p);   // OnEnable does not run for an EditMode-added component
            return p;
        }

        /// <summary>Where a pallet centre must stand for the forks to be fully under it, square and centred.</summary>
        static Vector2 FullyUnder(float depth) => new Vector2(0f, Heel.y + depth * 0.5f);

        static void Hold(ForkCarrier forks, float demand, int ticks)
        {
            forks.LiftDemand = demand;
            for (int i = 0; i < ticks; i++) forks.Step(Dt);
            forks.LiftDemand = 0f;
            forks.Step(Dt);
        }

        // ---- the rules: pure maths -------------------------------------------------------------------

        [Test]
        public void Lift_TravelsAtItsRatesAndStopsAtTheMast()
        {
            ForkSpec s = Forks().Spec;
            float up = ForkMath.StepLift(s.MinLiftMeters, 1f, s, 1f);
            Assert.That(up, Is.EqualTo(s.MinLiftMeters + s.RaiseMetersPerSecond).Within(1e-6f));
            float down = ForkMath.StepLift(1f, -1f, s, 1f);
            Assert.That(down, Is.EqualTo(1f - s.LowerMetersPerSecond).Within(1e-6f));
            Assert.That(ForkMath.StepLift(s.MaxLiftMeters, 1f, s, 10f), Is.EqualTo(s.MaxLiftMeters));
            Assert.That(ForkMath.StepLift(s.MinLiftMeters, -1f, s, 10f), Is.EqualTo(s.MinLiftMeters));
            Assert.That(ForkMath.StepLift(0.5f, 0f, s, 1f), Is.EqualTo(0.5f), "no lever, no travel");
        }

        [Test]
        public void Rating_HoldsAtTheRatedCentre_DeratesByLoadCentreAndByHeight()
        {
            ForkSpec s = Forks(600f).Spec;
            Assert.That(ForkMath.RatedKgAt(s, s.MinLiftMeters, 0.5f), Is.EqualTo(600f).Within(1e-3f));
            Assert.That(ForkMath.RatedKgAt(s, s.MinLiftMeters, 0.4f), Is.EqualTo(600f).Within(1e-3f),
                "a load closer in than the rated centre is not rated above the plate");
            Assert.That(ForkMath.RatedKgAt(s, s.MinLiftMeters, 1.0f), Is.EqualTo(300f).Within(1e-3f),
                "twice the load centre, half the load");
            Assert.That(ForkMath.RatedKgAt(s, s.MaxLiftMeters, 0.5f), Is.EqualTo(600f * 0.8f).Within(1e-3f),
                "full lift keeps only the rated fraction");
            float mid = (s.MinLiftMeters + s.MaxLiftMeters) * 0.5f;
            Assert.That(ForkMath.RatedKgAt(s, mid, 0.5f), Is.EqualTo(600f * 0.9f).Within(1e-2f));
        }

        [Test]
        public void Engagement_SquareCentredAndInFar_IsInPlan_AndOffsetsAreRefused()
        {
            ForkSpec s = Forks().Spec;
            LiftableShape shape = PalletKind().Shape;
            Vector2 under = FullyUnder(shape.DepthMeters);

            var ok = ForkMath.Engagement(s, Heel, Vector2.zero, 0f, under, 0f, shape);
            Assert.That(ok.InPlan, Is.True);
            Assert.That(ok.LoadCentreMeters, Is.EqualTo(shape.DepthMeters * 0.5f).Within(1e-5f));

            var reversed = ForkMath.Engagement(s, Heel, Vector2.zero, 0f, under, 180f, shape);
            Assert.That(reversed.InPlan, Is.True, "a two-way pallet is entered from either end");

            var aside = ForkMath.Engagement(s, Heel, Vector2.zero, 0f, under + new Vector2(0.3f, 0f), 0f, shape);
            Assert.That(aside.InPlan, Is.False, "0.3 m off the centre line is not in the pockets");

            var skew = ForkMath.Engagement(s, Heel, Vector2.zero, 0f, under, 15f, shape);
            Assert.That(skew.InPlan, Is.False, "15 degrees off square is not in the pockets");

            var side = ForkMath.Engagement(s, Heel, Vector2.zero, 0f, under, 90f, shape);
            Assert.That(side.InPlan, Is.False, "a two-way pallet refuses the sides");

            var shallow = ForkMath.Engagement(s, Heel, Vector2.zero, 0f,
                new Vector2(0f, Heel.y + s.ForkLengthMeters + shape.DepthMeters * 0.5f - 0.2f), 0f, shape);
            Assert.That(shallow.InPlan, Is.False, "blade tips 0.2 m under is not far enough in");

            var fourWay = new LiftableShape(shape.DepthMeters, shape.WidthMeters, shape.PocketBottomMeters,
                                            shape.PocketTopMeters, true);
            var sideIn = ForkMath.Engagement(s, Heel, Vector2.zero, 0f,
                new Vector2(0f, Heel.y + shape.WidthMeters * 0.5f), 90f, fourWay);
            Assert.That(sideIn.InPlan, Is.True, "a four-way pallet is entered from the side");
            Assert.That(sideIn.DepthAlongForksMeters, Is.EqualTo(shape.WidthMeters).Within(1e-6f));
        }

        [Test]
        public void Engagement_IsTheSameInAnyMachineFrame()
        {
            ForkSpec s = Forks().Spec;
            LiftableShape shape = PalletKind().Shape;
            Vector2 machine = new Vector2(12.5f, -7.25f);
            float heading = 37f;
            Vector2 at = ForkMath.ToWorld(machine, heading, FullyUnder(shape.DepthMeters));
            var e = ForkMath.Engagement(s, Heel, machine, heading, at, heading + 180f, shape);
            Assert.That(e.InPlan, Is.True);
            Assert.That(e.LateralMeters, Is.EqualTo(0f).Within(1e-4f));
        }

        [Test]
        public void Pickup_RefusesTooHeavyTooHighTooFastAndNotUnder()
        {
            ForkSpec s = Forks(600f).Spec;
            LiftableShape shape = PalletKind().Shape;
            var e = ForkMath.Engagement(s, Heel, Vector2.zero, 0f, FullyUnder(shape.DepthMeters), 0f, shape);
            float rated = ForkMath.RatedKgAt(s, shape.PocketTopMeters, e.LoadCentreMeters);

            Assert.That(ForkMath.CheckPickup(s, e, s.MinLiftMeters, 0f, rated - 1f, shape), Is.EqualTo(ForkRefusal.None));
            Assert.That(ForkMath.CheckPickup(s, e, s.MinLiftMeters, 0f, rated + 1f, shape), Is.EqualTo(ForkRefusal.TooHeavy));
            Assert.That(ForkMath.CheckPickup(s, e, 0.5f, 0f, 100f, shape), Is.EqualTo(ForkRefusal.ForksTooHigh));
            Assert.That(ForkMath.CheckPickup(s, e, s.MinLiftMeters, 1f, 100f, shape), Is.EqualTo(ForkRefusal.TooFast));
            var miss = ForkMath.Engagement(s, Heel, Vector2.zero, 0f, FullyUnder(shape.DepthMeters) + Vector2.right, 0f, shape);
            Assert.That(ForkMath.CheckPickup(s, miss, s.MinLiftMeters, 0f, 100f, shape), Is.EqualTo(ForkRefusal.NotUnder));
        }

        [Test]
        public void ShippedForks_SitInsideTheShippedPalletsPockets_AndCarryAboutFiveHundredKg()
        {
            var forks = AssetDatabase.LoadAssetAtPath<ForkImplementDef>(ForksPath);
            var pallet = AssetDatabase.LoadAssetAtPath<PalletDef>(PalletPath);
            Assert.That(forks, Is.Not.Null, ForksPath);
            Assert.That(pallet, Is.Not.Null, PalletPath);
            ForkSpec s = forks.Spec;
            Assert.That(ForkMath.InPockets(s, s.MinLiftMeters, pallet.Shape), Is.True,
                "lowered forks must slide into the pallet's pockets");
            var e = ForkMath.Engagement(s, Heel, Vector2.zero, 0f, FullyUnder(pallet.DepthMeters), 0f, pallet.Shape);
            float rated = ForkMath.RatedKgAt(s, pallet.PocketTopMeters, e.LoadCentreMeters);
            // 600 kg at 500 mm; a 1219 mm pallet's centre is 609.5 mm out (x0.82), and the deck is a
            // little above the lowest lift (x0.993 on the tractor's 1.20 m mast): about 490 kg gross.
            float heightFactor = 1f - (1f - s.RatedFractionAtMaxLift)
                * (pallet.PocketTopMeters - s.MinLiftMeters) / (s.MaxLiftMeters - s.MinLiftMeters);
            Assert.That(rated, Is.EqualTo(600f * 0.5f / 0.6095f * heightFactor).Within(0.5f));
            Assert.That(rated, Is.InRange(480f, 500f));
        }

        [Test]
        public void Footprints_OverlapByTheSeparatingAxes_IncludingTurnedOnes()
        {
            Vector2 half = new Vector2(0.5f, 0.6f);
            Assert.That(ForkMath.FootprintsOverlap(Vector2.zero, 0f, half, new Vector2(0.9f, 0f), 0f, half, 0f), Is.True);
            Assert.That(ForkMath.FootprintsOverlap(Vector2.zero, 0f, half, new Vector2(1.1f, 0f), 0f, half, 0f), Is.False);
            Assert.That(ForkMath.FootprintsOverlap(Vector2.zero, 0f, half, new Vector2(1.05f, 0f), 0f, half, 0.1f), Is.True,
                "the clearance is part of the room needed");
            Assert.That(ForkMath.FootprintsOverlap(Vector2.zero, 45f, half, new Vector2(1.3f, 0f), 0f, half, 0f), Is.False);
            Assert.That(ForkMath.FootprintsOverlap(Vector2.zero, 45f, half, new Vector2(1.1f, 0f), 0f, half, 0f), Is.True);
        }

        // ---- goods ------------------------------------------------------------------------------------

        [Test]
        public void Goods_TakeTheirWeightsFromTheIslandGoodsTable()
        {
            var propane = Good("islandgood.test_propane", 2.5f, 4.7f, 9f);
            Assert.That(GoodsLoadMath.KgPerUnit(propane), Is.EqualTo(4.7f / 2.5f).Within(1e-6f));
            Assert.That(GoodsLoadMath.LitresPerUnit(propane), Is.EqualTo(9f / 2.5f).Within(1e-6f));
            Assert.That(GoodsLoadMath.KgPerUnit(Good("islandgood.test_none", 0f, 1f, 1f)), Is.EqualTo(0f));
        }

        [Test]
        public void Pallet_LoadsUpToItsCarrierCapacity_AndARefusedLoadChangesNothing()
        {
            var groceries = Good("islandgood.test_groceries", 18f, 18f, 40f);   // 1 kg, 2.22 L a unit
            Pallet p = BuildPallet(PalletKind(), "pallet_a", Vector2.zero);
            Assert.That(p.TryLoad(groceries, 300f), Is.True);
            Assert.That(p.GrossMassKg, Is.EqualTo(20f + 300f).Within(1e-3f));
            Assert.That(p.TryLoad(groceries, 350f), Is.True);
            Assert.That(p.LineCount, Is.EqualTo(1), "the same good merges into one line");
            // 650 units = 1444 L; 100 more would be 1667 L, over the 1486 L the pallet stacks to (by
            // volume, while 750 kg is still under its 1000 kg).
            Assert.That(p.TryLoad(groceries, 100f), Is.False);
            Assert.That(GoodsLoadMath.UnitsOf(p, groceries.Id), Is.EqualTo(650f), "a refused load changes nothing");
            var stoveOil = Good("islandgood.test_heavy", 1f, 2f, 0.1f);   // 2 kg, 0.1 L a unit
            Assert.That(p.TryLoad(stoveOil, 200f), Is.False, "1050 kg is over the 1000 kg by weight");
            Assert.That(p.LineCount, Is.EqualTo(1));
        }

        [Test]
        public void Spot_CountsOnlyGoodsStandingOnTheGroundInsideIt()
        {
            var ice = Good("islandgood.test_ice", 20f, 20f, 22f);
            PalletDef kind = PalletKind();
            Pallet inside = BuildPallet(kind, "in", new Vector2(10f, 0f));
            Pallet outside = BuildPallet(kind, "out", new Vector2(20f, 0f));
            Pallet carried = BuildPallet(kind, "carried", new Vector2(10.5f, 0.5f));
            inside.TryLoad(ice, 40f);
            outside.TryLoad(ice, 30f);
            carried.TryLoad(ice, 20f);
            carried.SetSupport(LoadSupportKind.Forks);
            float units = GoodsLoadMath.UnitsInArea(Liftables.All, new Vector2(10f, 0f), 0f, new Vector2(2f, 2f), ice.Id);
            Assert.That(units, Is.EqualTo(40f), "a load still on the forks counts at neither end");
        }

        // ---- the forks at work (component stepped directly) -------------------------------------------

        [Test]
        public void Forks_TakeASquareLoad_CarryItWithTheMachine_AndSetItDown_WithEveryUnitIntact()
        {
            var bait = Good("islandgood.test_bait", 10f, 10f, 12f);
            var hardware = Good("islandgood.test_hardware", 10f, 10f, 15f);
            Machine m = BuildMachine(Forks());
            PalletDef kind = PalletKind();
            Pallet p = BuildPallet(kind, "dock_1", FullyUnder(kind.DepthMeters));
            p.TryLoad(bait, 80f);
            p.TryLoad(hardware, 120f);
            GoodsLine[] before = { p.LineAt(0), p.LineAt(1) };

            Hold(m.Forks, 1f, 50);   // one second up
            Assert.That(m.Forks.Load, Is.SameAs(p), "the forks in its pockets, raised: it is on the forks");
            Assert.That(p.Support, Is.EqualTo(LoadSupportKind.Forks));
            Assert.That(_lifted.Count, Is.EqualTo(1));
            Assert.That(p.LiftMeters, Is.GreaterThan(0f), "it came off the ground");

            // The machine moves 20 m and turns: the load rides with her.
            m.Go.transform.SetPositionAndRotation(new Vector3(-8f, 18f, 0f), Quaternion.Euler(0f, 0f, 90f));
            m.Forks.Step(Dt);
            Vector2 expect = ForkMath.ToWorld(new Vector2(-8f, 18f), 90f, FullyUnder(kind.DepthMeters));
            Assert.That(Vector2.Distance(p.Position, expect), Is.LessThan(1e-4f));
            Assert.That(Mathf.DeltaAngle(p.HeadingDegrees, 90f), Is.EqualTo(0f).Within(1e-3f));

            Hold(m.Forks, -1f, 200);
            Assert.That(m.Forks.Load, Is.Null);
            Assert.That(p.Support, Is.EqualTo(LoadSupportKind.Ground));
            Assert.That(p.LiftMeters, Is.EqualTo(0f));
            Assert.That(_setDown.Count, Is.EqualTo(1));
            Assert.That(Vector2.Distance(_setDown[0].Position, expect), Is.LessThan(1e-4f));
            Assert.That(_refused, Is.Empty);

            Assert.That(p.LineCount, Is.EqualTo(2), "goods conservation: no line lost or added");
            for (int i = 0; i < before.Length; i++)
            {
                Assert.That(p.LineAt(i).Good, Is.SameAs(before[i].Good));
                Assert.That(p.LineAt(i).Units, Is.EqualTo(before[i].Units), "goods conservation: units exact");
            }
        }

        [Test]
        public void Forks_RefuseAnOverweightLoad_OncePerPress_AndLeaveItOnTheGround()
        {
            var stoveOil = Good("islandgood.test_stove_oil", 15f, 15f, 18f);
            Machine m = BuildMachine(Forks(600f));
            PalletDef kind = PalletKind();
            Pallet p = BuildPallet(kind, "heavy", FullyUnder(kind.DepthMeters));
            Assert.That(p.TryLoad(stoveOil, 700f), Is.True);   // 720 kg gross

            Hold(m.Forks, 1f, 100);
            Assert.That(m.Forks.Load, Is.Null);
            Assert.That(p.Support, Is.EqualTo(LoadSupportKind.Ground));
            Assert.That(m.Forks.LiftMeters, Is.LessThanOrEqualTo(kind.PocketTopMeters + 1e-5f),
                "the forks stall against the deck");
            Assert.That(_refused.Count, Is.EqualTo(1), "one refusal per press, not one per frame");
            Assert.That(_refused[0].Reason, Is.EqualTo(ForkRefusal.TooHeavy));
            Assert.That(_refused[0].LiftableId, Is.EqualTo("heavy"));
            Assert.That(_lifted, Is.Empty);

            Hold(m.Forks, 1f, 10);
            Assert.That(_refused.Count, Is.EqualTo(2), "a fresh press is told again");
        }

        [Test]
        public void Forks_ExplainAMiss_WhenALoadIsCloseButTheForksAreNotUnderIt()
        {
            Machine m = BuildMachine(Forks());
            PalletDef kind = PalletKind();
            BuildPallet(kind, "aside", FullyUnder(kind.DepthMeters) + new Vector2(0.6f, 0f));
            Hold(m.Forks, 1f, 20);
            Assert.That(_refused.Count, Is.EqualTo(1));
            Assert.That(_refused[0].Reason, Is.EqualTo(ForkRefusal.NotUnder));
            Assert.That(m.Forks.LiftMeters, Is.GreaterThan(kind.PocketTopMeters), "empty forks still rise");
        }

        [Test]
        public void Forks_RefuseToSetDownOnAnotherLoad_AndHoldItClear()
        {
            Machine m = BuildMachine(Forks());
            PalletDef kind = PalletKind();
            Pallet p = BuildPallet(kind, "carried", FullyUnder(kind.DepthMeters));
            Hold(m.Forks, 1f, 50);
            Assert.That(m.Forks.Load, Is.SameAs(p));

            m.Go.transform.position = new Vector3(0f, 10f, 0f);
            m.Forks.Step(Dt);
            Pallet blocker = BuildPallet(kind, "blocker", p.Position + new Vector2(0.5f, 0.3f));
            Hold(m.Forks, -1f, 200);

            Assert.That(m.Forks.Load, Is.SameAs(p), "no room: it stays on the forks");
            Assert.That(p.Support, Is.EqualTo(LoadSupportKind.Forks));
            Assert.That(m.Forks.LiftMeters, Is.EqualTo(kind.PocketTopMeters).Within(1e-5f));
            Assert.That(_refused.Count, Is.EqualTo(1));
            Assert.That(_refused[0].Reason, Is.EqualTo(ForkRefusal.NoRoom));
            Assert.That(blocker.Support, Is.EqualTo(LoadSupportKind.Ground));
            Assert.That(_setDown, Is.Empty);
        }

        [Test]
        public void Forks_RefuseToRaiseAHeavyLoadPastItsRatedHeight()
        {
            var oil = Good("islandgood.test_oil", 1f, 1f, 1f);
            Machine m = BuildMachine(Forks(600f));
            PalletDef kind = PalletKind();
            Pallet p = BuildPallet(kind, "near_limit", FullyUnder(kind.DepthMeters));
            // Gross 470 kg: liftable at the pocket (rated ~492) but not at full height (~394).
            p.TryLoad(oil, 450f);
            Hold(m.Forks, 1f, 1000);
            Assert.That(m.Forks.Load, Is.SameAs(p));
            ForkSpec s = m.Def.Forks.Spec;
            Assert.That(m.Forks.LiftMeters, Is.LessThan(s.MaxLiftMeters));
            Assert.That(ForkMath.CanHoldAt(s, m.Forks.LiftMeters, kind.DepthMeters * 0.5f, p.GrossMassKg), Is.True);
            Assert.That(_refused.Count, Is.EqualTo(1));
            Assert.That(_refused[0].Reason, Is.EqualTo(ForkRefusal.TooHighForLoad));
        }

        [Test]
        public void Forks_AreInert_OnAMachineWithoutAnImplement()
        {
            Machine m = BuildMachine(null);
            PalletDef kind = PalletKind();
            Pallet p = BuildPallet(kind, "ignored", FullyUnder(kind.DepthMeters));
            Hold(m.Forks, 1f, 100);
            Assert.That(m.Forks.HasForks, Is.False);
            Assert.That(p.Support, Is.EqualTo(LoadSupportKind.Ground));
            Assert.That(m.Controller.ImplementNarrowed, Is.False);
        }

        [Test]
        public void TheSameMoves_GiveTheSameAnswer_BitForBit()
        {
            float[] a = RunScript(), b = RunScript();
            Assert.That(a, Is.EqualTo(b));
        }

        float[] RunScript()
        {
            Liftables.Clear();
            Machine m = BuildMachine(Forks());
            PalletDef kind = PalletKind();
            Pallet p = BuildPallet(kind, "det", FullyUnder(kind.DepthMeters) + new Vector2(0.07f, 0.03f), 3f);
            Hold(m.Forks, 0.7f, 61);
            m.Go.transform.SetPositionAndRotation(new Vector3(3.3f, 7.1f, 0f), Quaternion.Euler(0f, 0f, 41f));
            m.Forks.Step(Dt);
            Hold(m.Forks, -0.9f, 77);
            return new[] { p.Position.x, p.Position.y, p.HeadingDegrees, m.Forks.LiftMeters, (float)p.Support };
        }

        // ---- handling ---------------------------------------------------------------------------------

        [Test]
        public void Handling_IsNarrowedByTheLoad_AndMoreWithTheForksRaised_AndRestoredWhenSetDown()
        {
            ForkImplementDef forks = Forks();
            Machine m = BuildMachine(forks);
            DriveEnvelope plain = m.Controller.Envelope;
            PalletDef kind = PalletKind();
            BuildPallet(kind, "h", FullyUnder(kind.DepthMeters));

            Hold(m.Forks, 1f, 1);
            Hold(m.Forks, 1f, 10);   // on the forks, still below the travel height
            Assert.That(m.Forks.Load, Is.Not.Null);
            Assert.That(m.Forks.LiftMeters, Is.LessThan(forks.TravelHeightMeters));
            Assert.That(m.Controller.Envelope.MaxAheadMetersPerSecond,
                Is.EqualTo(plain.MaxAheadMetersPerSecond * forks.LoadedSpeedFraction).Within(1e-5f));
            Assert.That(m.Controller.Envelope.AccelerationMetersPerSecondSquared,
                Is.EqualTo(plain.AccelerationMetersPerSecondSquared * forks.LoadedAccelerationFraction).Within(1e-5f));
            Assert.That(m.Controller.ImplementSteerFraction, Is.EqualTo(1f));

            Hold(m.Forks, 1f, 200);   // raised high
            Assert.That(m.Forks.LiftMeters, Is.GreaterThan(forks.TravelHeightMeters));
            Assert.That(m.Controller.Envelope.MaxAheadMetersPerSecond,
                Is.EqualTo(plain.MaxAheadMetersPerSecond * forks.LoadedSpeedFraction * forks.RaisedSpeedFraction).Within(1e-5f));
            Assert.That(m.Controller.ImplementSteerFraction, Is.EqualTo(forks.RaisedSteerFraction));

            Hold(m.Forks, -1f, 400);   // down and set down
            Assert.That(m.Forks.Load, Is.Null);
            Assert.That(m.Controller.ImplementNarrowed, Is.False);
            Assert.That(m.Controller.Envelope.MaxAheadMetersPerSecond, Is.EqualTo(plain.MaxAheadMetersPerSecond));
        }

        // ---- the lever's way in ------------------------------------------------------------------------

        [Test]
        public void Keyboard_RRaisesFLowersBothCancel_AndTheWheelIsUnchanged()
        {
            Assert.That(KeyboardDriveInputSource.Map(false, false, false, false, false, true, false).Lift, Is.EqualTo(1f));
            Assert.That(KeyboardDriveInputSource.Map(false, false, false, false, false, false, true).Lift, Is.EqualTo(-1f));
            Assert.That(KeyboardDriveInputSource.Map(false, false, false, false, false, true, true).Lift, Is.EqualTo(0f));
            DriveDemand old = KeyboardDriveInputSource.Map(true, false, true, false, true);
            DriveDemand now = KeyboardDriveInputSource.Map(true, false, true, false, true, false, false);
            Assert.That(now.Throttle, Is.EqualTo(old.Throttle));
            Assert.That(now.Steer, Is.EqualTo(old.Steer));
            Assert.That(now.Brake, Is.EqualTo(old.Brake));
            Assert.That(old.Lift, Is.EqualTo(0f), "the old mapping never touches the lever");
        }

        [Test]
        public void HeldInput_KeepsTheLeverAcrossWheelChanges()
        {
            var held = new HeldDriveInput();
            held.SetLift(1f);
            held.Set(0.5f, -0.2f, false);
            Assert.That(held.Read().Lift, Is.EqualTo(1f));
            held.Release();
            Assert.That(held.Read().Lift, Is.EqualTo(0f));
            Assert.That(new DriveDemand(1f, 0f, false).Lift, Is.EqualTo(0f));
        }

        [Test]
        public void TheDoor_HandsTheLeverToTheForks_AndLeavingStopsThem()
        {
            Machine m = BuildMachine(Forks());
            var door = m.Go.AddComponent<VehicleDoor>();
            IImplementSeat seat = door;
            seat.SetImplementInput(0.75f);
            Assert.That(m.Forks.LiftDemand, Is.EqualTo(0.75f));
            door.ReleaseControls();
            Assert.That(m.Forks.LiftDemand, Is.EqualTo(0f));
        }

        [Test]
        public void FinishedOrInterruptedJobCannotDriveAgainWithoutBegin()
        {
            Machine m = BuildMachine(Forks());
            var door = m.Go.AddComponent<VehicleDoor>();
            var job = m.Go.AddComponent<ForkJobRunner>();
            job.Configure(new[] { new ForkJobStep(ForkJobStepKind.Reverse, null, 0) });
            Assert.IsTrue(job.Begin());
            job.Tick();
            Assert.IsTrue(job.Done);
            CheckParked();

            job.Configure(new[] { new ForkJobStep(ForkJobStepKind.Reverse, null, 2) });
            Assert.IsTrue(job.Begin());
            job.Tick();
            typeof(ForkJobRunner).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(job, null);
            CheckParked();

            Assert.IsTrue(job.Begin());
            DriveSeats.Release(door);
            CheckParked();

            void CheckParked()
            {
                job.Tick();
                Assert.IsFalse(job.Running);
                Assert.IsFalse(door.RunningLights);
                Assert.IsTrue(m.Controller.Brake);
                Assert.IsFalse(door.Reading.Brake);
                Assert.IsFalse(door.Reading.HeadlampsLit);
                Assert.Zero(m.Controller.Throttle);
            }
        }

        [Test]
        public void EveryRefusal_HasPlainWords()
        {
            foreach (ForkRefusal r in System.Enum.GetValues(typeof(ForkRefusal)))
            {
                string words = ForkRefusalWords.For(r);
                if (r == ForkRefusal.None) Assert.That(words, Is.Empty);
                else Assert.That(words, Is.Not.Empty, r.ToString());
            }
        }

        // ---- shipped data ------------------------------------------------------------------------------

        [Test]
        public void ShippedForksAndPallet_NameTheIslandSupplyCarriers_AndAreUsable()
        {
            var forks = AssetDatabase.LoadAssetAtPath<ForkImplementDef>(ForksPath);
            var pallet = AssetDatabase.LoadAssetAtPath<PalletDef>(PalletPath);
            Assert.That(forks.Id, Is.EqualTo("implement.tractor_forks"));
            Assert.That(forks.Carrier, Is.Not.Null);
            Assert.That(forks.Carrier.Id, Is.EqualTo("carrier.tractor_forks"),
                "the forks' rating is the supply plan's carrier, not a second number");
            Assert.That(forks.Carrier.Kind, Is.EqualTo(CarrierKind.LoaderAttachment));
            Assert.That(forks.RatedKg, Is.EqualTo(forks.Carrier.RatedKg));
            Assert.That(forks.IsUsable(), Is.True);
            Assert.That(forks.LoadedSpeedFraction, Is.InRange(0.05f, 1f));
            Assert.That(forks.TravelHeightMeters, Is.InRange(forks.MinLiftMeters, forks.MaxLiftMeters));

            Assert.That(pallet.Id, Is.EqualTo("pallet.gma"));
            Assert.That(pallet.Carrier, Is.Not.Null);
            Assert.That(pallet.Carrier.Id, Is.EqualTo("carrier.pallet_gma"));
            Assert.That(pallet.Carrier.Kind, Is.EqualTo(CarrierKind.Pallet));
            Assert.That(pallet.TareKg, Is.EqualTo(pallet.Carrier.TareKg));
            Assert.That(pallet.IsUsable(), Is.True);
        }

        [Test]
        public void OnlyTheFittedMachines_CarryForks()
        {
            // Forks go on a body that publishes a fork heel (the tractor, the forklift); every such body is
            // listed, and proven, in ShippedForkMachineTests. Any other vehicle carrying forks is a mistake.
            var fitted = new HashSet<string>();
            foreach (ShippedForkMachineTests.Machine m in ShippedForkMachineTests.Machines) fitted.Add(m.VehicleId);
            foreach (string guid in AssetDatabase.FindAssets("t:VehicleDef", new[] { "Assets/_Project/Data/Vehicles" }))
            {
                var def = AssetDatabase.LoadAssetAtPath<VehicleDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (fitted.Contains(def.Id)) Assert.That(def.Forks, Is.Not.Null, def.Id + " is a fitted machine");
                else Assert.That(def.Forks, Is.Null, def.Id + " carries forks but is not a fitted machine");
            }
        }
    }
}
