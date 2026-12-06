using System.Collections.Generic;
using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The forks' picture follows the forks.</b> For every shipped fork machine
    /// (<see cref="ShippedForkMachineTests.Machines"/>), with her SHIPPED baked fittings wired into a real
    /// <see cref="VehicleMeshDriver"/> and her forks stepped directly:
    /// <list type="bullet">
    /// <item>the fittings named in <see cref="VehicleDef.ForkLiftSlots"/> are posed from the lift at rest, mid
    /// travel and the top, through the Core seam (<see cref="IVehicleBodyPose"/>): the lead slot by the
    /// metres the forks rose, the others by the same share of their own path (the forklift's inner mast at
    /// half, the rig's telescoping ratio);</item>
    /// <item>a carried load is DRAWN on the tine tops, between heel and tip, at every height, in her rig's
    /// own projection;</item>
    /// <item>the load sorts one rung over her picture and stands in her occupant slots at the heel line, at
    /// the blade tops' height, so her nearer parts cover it and the blades do not.</item>
    /// </list>
    /// </summary>
    public class ForkLiftPoseTests
    {
        const string PalletPath = "Assets/_Project/Data/Vehicles/Pallets/PalletGma.asset";
        const float Dt = 0.02f;
        const float Heading = -45f;
        const float OffsetTolerance = 1e-4f;
        const float DrawTolerance = 1e-3f;
        // How far over the pallet's pocket top the forks go before a "rest" carry, so it is off the ground.
        const float PickUpMargin = 0.05f;
        static readonly Vector2 Root = new Vector2(12f, -7f);

        public enum Height { Rest, Mid, Max }

        sealed class Prop : IHullPropRenderer
        {
            public Quaternion LocalRotation { get; set; } = Quaternion.identity;
            public float LateralOffsetMeters { get; set; }
            public Vector3 FitmentOffsetMeters { get; set; }
            public bool Visible { get; set; } = true;
            public bool IsConfigured => true;
        }

        /// <summary>Slots that behave as the facet hull's do: one held slot per owner, a recorded point.</summary>
        sealed class Slots : IDeckOccupantSlots
        {
            public object Owner;
            public Vector3 Point;
            public bool Active;
            public const float Id = 7f / 255f, Top = 9f / 255f;
            public int Capacity => 1;
            public int ActiveCount => Owner != null && Active ? 1 : 0;
            public int Claim(object owner)
            {
                if (Owner == null) Owner = owner;
                return ReferenceEquals(Owner, owner) ? 0 : -1;
            }
            public void Release(int slot, object owner) { if (ReferenceEquals(Owner, owner)) { Owner = null; Active = false; } }
            public void Set(int slot, object owner, Vector3 rigLocalMeters, bool active)
            {
                if (!ReferenceEquals(Owner, owner)) return;
                Point = rigLocalMeters;
                Active = active;
            }
            public float OccluderId(int slot) => Owner != null && Active ? Id : 0f;
            public float OccluderIdTop => Top;
        }

        sealed class Renderer : IHullMeshRenderer
        {
            public readonly Slots Occupants = new Slots();
            public float HeadingDirUnits { get; set; }
            public float RollDegrees { get; set; }
            public float PitchDegrees { get; set; }
            public float HeavePixels { get; set; }
            public float RidePixels { get; set; }
            public bool IsConfigured => true;
            public void SetSorting(int sortingLayerId, int sortingOrder) { }
            public void SetDeckOccupant(Vector3 rigLocalMeters, bool active) { }
            public float DeckOccluderId => 0f;
            public IDeckOccupantSlots DeckOccupants => Occupants;
        }

        sealed class Rig
        {
            public VehicleDef Def;
            public GameObject Go;
            public VehicleMeshDriver Body;
            public ForkCarrier Forks;
            public Renderer Renderer;
            public VehicleFitment[] Fitments;
            public Prop[] Props;

            public Prop PropFor(string slot, out VehicleFitment fitment)
            {
                for (int i = 0; i < Fitments.Length; i++)
                {
                    if (Fitments[i].Slot != slot) continue;
                    fitment = Fitments[i];
                    return Props[i];
                }
                Assert.Fail($"{Def.Id} bakes no fitting in slot '{slot}'");
                fitment = default;
                return null;
            }
        }

        readonly List<Object> _made = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            Liftables.Clear();
            CarriedLoads.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
            Liftables.Clear();
            CarriedLoads.Clear();
        }

        static IEnumerable<TestCaseData> Cases()
        {
            foreach (ShippedForkMachineTests.Machine m in ShippedForkMachineTests.Machines)
                foreach (Height h in new[] { Height.Rest, Height.Mid, Height.Max })
                    yield return new TestCaseData(m, h).SetArgDisplayNames(m.VehicleId, h.ToString());
        }

        static T Load<T>(string path) where T : Object
        {
            var t = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.That(t, Is.Not.Null, path);
            return t;
        }

        Rig Build(ShippedForkMachineTests.Machine m)
        {
            var rig = new Rig { Def = Load<VehicleDef>(m.DefPath) };
            Assert.That(rig.Def.Mesh, Is.Not.Null, $"{rig.Def.Id} has no baked body");
            rig.Go = new GameObject($"{rig.Def.name}@pose", typeof(Rigidbody2D));
            _made.Add(rig.Go);
            rig.Go.transform.SetPositionAndRotation(Root, Quaternion.Euler(0f, 0f, Heading));
            var controller = rig.Go.AddComponent<VehicleController>();
            controller.SetVehicle(rig.Def);

            var visual = new GameObject("VehicleVisual");
            visual.transform.SetParent(rig.Go.transform, false);
            rig.Fitments = rig.Def.Mesh.Wheels;
            rig.Props = new Prop[rig.Fitments.Length];
            var asProps = new IHullPropRenderer[rig.Fitments.Length];
            for (int i = 0; i < rig.Props.Length; i++) asProps[i] = rig.Props[i] = new Prop();
            rig.Renderer = new Renderer();
            rig.Body = rig.Go.AddComponent<VehicleMeshDriver>();
            rig.Body.Configure(visual.transform, rig.Renderer, rig.Def.Mesh, null, rig.Fitments, asProps);

            rig.Forks = rig.Go.AddComponent<ForkCarrier>();
            Assert.That(rig.Forks.HasForks, Is.True);
            return rig;
        }

        static float LiftFor(VehicleDef def, Height h) => h switch
        {
            Height.Rest => def.Forks.MinLiftMeters,
            Height.Mid => 0.5f * (def.Forks.MinLiftMeters + def.Forks.MaxLiftMeters),
            _ => def.Forks.MaxLiftMeters,
        };

        /// <summary>Drive the forks to <paramref name="target"/> through their own rate and clamp.</summary>
        static void LiftTo(ForkCarrier forks, float target)
        {
            forks.LiftDemand = 0f;
            forks.Step(Dt);
            // Full lever until one tick short, then exactly the lever that lands on the target (the
            // forks' rate is linear in demand), so mid travel is reached rather than overshot by a tick.
            float stepMeters = forks.Implement.RaiseMetersPerSecond * Dt;
            for (int i = 0; i < 4000 && forks.LiftMeters < target - 1e-5f; i++)
            {
                forks.LiftDemand = Mathf.Clamp01((target - forks.LiftMeters) / stepMeters);
                forks.Step(Dt);
            }
            forks.LiftDemand = 0f;
            forks.Step(Dt);
        }

        // ---- 1. the tines rise with the lift --------------------------------------------------------------

        [TestCaseSource(nameof(Cases))]
        public void TheLiftFittings_FollowTheLift(ShippedForkMachineTests.Machine m, Height h)
        {
            Rig rig = Build(m);
            string[] slots = rig.Def.ForkLiftSlots;
            Assert.That(slots, Is.Not.Null.And.Not.Empty, $"{rig.Def.Id} names no fittings that rise with her forks");
            Assert.That(slots[0], Is.EqualTo("Forks"), "the lead slot is the forks themselves");

            float target = LiftFor(rig.Def, h);
            LiftTo(rig.Forks, target);
            rig.Body.Drive();
            float lift = rig.Forks.LiftMeters;
            Assert.That(lift, Is.EqualTo(target).Within(1e-3f), "the forks reached the height asked");

            float travel = lift - rig.Def.Forks.MinLiftMeters;
            Prop forks = rig.PropFor(slots[0], out VehicleFitment lead);
            float leadLength = rig.Body.FittingTravelLengthMeters(slots[0]);
            Assert.That(leadLength, Is.GreaterThan(0f), "the forks fitting slides");
            Assert.That(forks.FitmentOffsetMeters.z, Is.EqualTo(travel).Within(OffsetTolerance),
                "the tines draw exactly as high above their rest as the forks have risen");
            AssertOffset(forks.FitmentOffsetMeters, lead.SlideOffsetAt(travel / leadLength), slots[0]);

            for (int i = 1; i < slots.Length; i++)
            {
                Prop part = rig.PropFor(slots[i], out VehicleFitment f);
                AssertOffset(part.FitmentOffsetMeters, f.SlideOffsetAt(travel / leadLength), slots[i]);
            }
        }

        [TestCaseSource(nameof(Cases))]
        public void TheInnerMast_TravelsHalfTheForks_TheRigsTelescopingRatio(ShippedForkMachineTests.Machine m, Height h)
        {
            Rig rig = Build(m);
            if (System.Array.IndexOf(rig.Def.ForkLiftSlots, "MastInner") < 0)
                Assert.Pass($"{rig.Def.Id} has no telescoping mast");

            Assert.That(rig.Body.FittingTravelLengthMeters("MastInner") / rig.Body.FittingTravelLengthMeters("Forks"),
                Is.EqualTo(0.5f).Within(1e-4f), "the baked inner mast path is half the carriage's");
            LiftTo(rig.Forks, LiftFor(rig.Def, h));
            rig.Body.Drive();
            float travel = rig.Forks.LiftMeters - rig.Def.Forks.MinLiftMeters;
            Assert.That(rig.PropFor("MastInner", out _).FitmentOffsetMeters.z, Is.EqualTo(0.5f * travel).Within(OffsetTolerance));
        }

        [TestCaseSource(nameof(Machines))]
        public void ThePose_IsWrittenOnlyWhenTheLiftChanges(ShippedForkMachineTests.Machine m)
        {
            Rig rig = Build(m);
            string lead = rig.Def.ForkLiftSlots[0];
            LiftTo(rig.Forks, LiftFor(rig.Def, Height.Mid));
            rig.Body.Drive();
            Prop forks = rig.PropFor(lead, out _);
            Vector3 posed = forks.FitmentOffsetMeters;

            // Someone else moves the travel; with the lift unchanged the forks do not write it back.
            rig.Body.SetFittingTravelMeters(lead, 0f);
            rig.Forks.PoseLiftFittings();
            rig.Body.Drive();
            Assert.That(forks.FitmentOffsetMeters.z, Is.EqualTo(0f).Within(OffsetTolerance),
                "an unchanged lift is not re-sent (the forks write only on a change)");

            // A re-wired body forgets every travel and bumps its version: the forks re-send.
            rig.Body.Configure(rig.Go.transform.GetChild(0), rig.Renderer, rig.Def.Mesh, null, rig.Fitments,
                               System.Array.ConvertAll(rig.Props, p => (IHullPropRenderer)p));
            rig.Forks.PoseLiftFittings();
            rig.Body.Drive();
            AssertOffset(forks.FitmentOffsetMeters, posed, lead);
        }

        static IEnumerable<ShippedForkMachineTests.Machine> Machines() => ShippedForkMachineTests.Machines;

        static void AssertOffset(Vector3 actual, Vector3 expected, string slot)
        {
            Assert.That(Vector3.Distance(actual, expected), Is.LessThan(OffsetTolerance),
                $"'{slot}' posed at {actual:F4}, expected {expected:F4}");
        }

        // ---- 2. the load sits ON the tines, and sorts in her picture ------------------------------------

        Pallet LoadPallet(Rig rig)
        {
            var kind = Load<PalletDef>(PalletPath);
            Vector2 under = ForkMath.ToWorld(Root, Heading, rig.Def.ForkMountLocal + new Vector2(0f, kind.DepthMeters * 0.5f));
            var palletGo = new GameObject("Pallet_pose");
            _made.Add(palletGo);
            palletGo.transform.SetPositionAndRotation(under, Quaternion.Euler(0f, 0f, Heading));
            var pallet = palletGo.AddComponent<Pallet>();
            pallet.Configure(kind, "pallet.pose");
            Liftables.Register(pallet);   // OnEnable does not run for an EditMode-added component
            return pallet;
        }

        static Vector2 Drawn(Vector2 planLocal, float height, VehicleDef def)
            => Root + ForkMath.ProjectRigOffset(ForkMath.Rotate(planLocal, Heading), height, def.Mesh.ElevationDeg);

        [TestCaseSource(nameof(Cases))]
        public void TheCarriedLoad_IsDrawnOnTheTineTops_BetweenHeelAndTip(ShippedForkMachineTests.Machine m, Height h)
        {
            Rig rig = Build(m);
            Pallet pallet = LoadPallet(rig);
            float target = Mathf.Max(LiftFor(rig.Def, h), pallet.Shape.PocketTopMeters + PickUpMargin);
            LiftTo(rig.Forks, target);
            Assert.That(rig.Forks.Load, Is.SameAs(pallet), "the pallet is on her forks");

            float lift = rig.Forks.LiftMeters;
            Vector2 heelLocal = rig.Def.ForkMountLocal;
            Vector2 tipLocal = heelLocal + new Vector2(0f, rig.Def.Forks.ForkLengthMeters);
            Vector2 heel = Drawn(heelLocal, lift, rig.Def);
            Vector2 tip = Drawn(tipLocal, lift, rig.Def);

            // The load's pocket top is where the tine tops bear: its drawn base plus the pocket's height.
            float cosE = Mathf.Cos(rig.Def.Mesh.ElevationDeg * Mathf.Deg2Rad);
            Vector2 bearing = rig.Forks.LoadDrawnWorldPosition + Vector2.up * (pallet.Shape.PocketTopMeters * cosE);
            Vector2 along = tip - heel;
            float t = Vector2.Dot(bearing - heel, along) / along.sqrMagnitude;
            float off = Vector2.Distance(bearing, heel + along * Mathf.Clamp01(t));
            Assert.That(t, Is.InRange(0f, 1f), $"the load bears between heel and tip (t = {t:F3})");
            Assert.That(off, Is.LessThan(DrawTolerance), $"the load bears ON the drawn tine line (off by {off:F4} m)");

            // And it is not the plan point: her picture is foreshortened, so the two differ once she has height.
            if (lift > 0.1f)
                Assert.That(Vector2.Distance(rig.Forks.LoadDrawnWorldPosition, pallet.Position), Is.GreaterThan(0.01f),
                    "the drawn place is her picture's, not the sim's plan footprint");
        }

        [TestCaseSource(nameof(Machines))]
        public void TheCarriedLoad_SortsOneRungOverHer_AndStandsInHerSlotsAtTheHeel(ShippedForkMachineTests.Machine m)
        {
            Rig rig = Build(m);
            Pallet pallet = LoadPallet(rig);
            LiftTo(rig.Forks, Mathf.Max(LiftFor(rig.Def, Height.Mid), pallet.Shape.PocketTopMeters + PickUpMargin));
            Assert.That(rig.Forks.Load, Is.SameAs(pallet));
            rig.Body.Drive();
            rig.Forks.PublishLoadOcclusion();

            ICarriedLoadView view = rig.Forks;
            Assert.That(view.Load, Is.SameAs(pallet));
            Assert.That(view.LoadSortingOrder, Is.EqualTo(rig.Body.SortingOrder + SortingBands.HullYieldRungs),
                "one rung over her whole picture, so her nearer parts cut it back by occluder id");

            Slots slots = rig.Renderer.Occupants;
            Assert.That(slots.Owner, Is.SameAs(rig.Forks), "the load holds an occupant slot of her picture");
            Assert.That(slots.Active, Is.True);
            Assert.That(slots.Point.y, Is.EqualTo(rig.Def.ForkMountLocal.y).Within(1e-5f),
                "it stands at the HEEL line: her fork frame/mast ahead of that covers it, the blades do not");
            Assert.That(slots.Point.z, Is.EqualTo(rig.Forks.LiftMeters).Within(1e-5f), "at the blade tops' height");
            Assert.That(view.LoadOccluderId, Is.EqualTo(Slots.Id));
            Assert.That(view.LoadOccluderIdTop, Is.EqualTo(Slots.Top));

            // Down and off: the slot goes back and the ids go to the shader's inert 0.
            rig.Forks.LiftDemand = -1f;
            for (int i = 0; i < 4000 && rig.Forks.Load != null; i++) rig.Forks.Step(Dt);
            rig.Forks.LiftDemand = 0f;
            Assert.That(rig.Forks.Load, Is.Null, "the pallet was set down");
            rig.Forks.PublishLoadOcclusion();
            Assert.That(slots.Owner, Is.Null, "the slot is released when the load goes down");
            Assert.That(view.LoadOccluderId, Is.EqualTo(0f));
        }

        [TestCaseSource(nameof(Machines))]
        public void TheView_IsFoundThroughCore(ShippedForkMachineTests.Machine m)
        {
            Rig rig = Build(m);
            Pallet pallet = LoadPallet(rig);
            LiftTo(rig.Forks, Mathf.Max(LiftFor(rig.Def, Height.Mid), pallet.Shape.PocketTopMeters + PickUpMargin));
            CarriedLoads.Register(rig.Forks);   // OnEnable does not run for an EditMode-added component
            Assert.That(CarriedLoads.TryFor(pallet, out ICarriedLoadView view), Is.True);
            Assert.That(view, Is.SameAs(rig.Forks));
            Assert.That(CarriedLoads.TryFor(null, out _), Is.False);
        }
    }
}
