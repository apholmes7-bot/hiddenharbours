using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.Core;
using HiddenHarbours.Tools.RigBaking;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.RigBaking
{
    /// <summary>
    /// The compact tractor's bake: two wheel radii carried per axle, an open seat that shows her driver,
    /// and the front pallet forks as one fitting that slides along +z from a published heel. Every number
    /// is read back from the rig (in the repo's own V8) or its sidecar, never restated.
    /// </summary>
    public class CompactTractorBakeTests
    {
        const string Key = "compactTractor";
        const string DefPath = "Assets/_Project/Data/Vehicles/CompactTractor.asset";

        static string Full(string repoRelative) => Path.Combine(RigCatalog.RepoRoot, repoRelative);

        static VehicleMeshDef Mesh()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<VehicleMeshDef>(VehicleRigFleet.Get(Key).MeshAssetPath);
            Assert.That(mesh, Is.Not.Null, "the tractor mesh did not load; re-run VehicleBodyBakeCli -vehicleKey compactTractor.");
            return mesh;
        }

        static IRigScriptHost Host()
        {
            VehicleRigFleet.Vehicle v = VehicleRigFleet.Get(Key);
            IRigScriptHost host = RigScriptHostFactory.Create();
            host.Execute(RigMeshExtractor.WidenExportedLiteral(
                File.ReadAllText(Full(v.ScriptPath)), v.GlobalName, new[] { "build" }, v.ScriptPath));
            return host;
        }

        static VehicleFitment Fitting(VehicleMeshDef mesh, string slot)
        {
            foreach (VehicleFitment f in mesh.Wheels)
                if (f.Slot == slot) return f;
            Assert.Fail($"the tractor has no '{slot}' fitting. She has: {string.Join(", ", mesh.Wheels.Select(w => w.Slot))}");
            return default;
        }

        [Test]
        public void SheIsBakedAndUsable_WithHerSevenFittings()
        {
            Assert.That(VehicleRigFleet.Baked, Does.Contain(Key));
            VehicleMeshDef mesh = Mesh();
            Assert.That(mesh.IsUsable(), Is.True);
            Assert.That(mesh.FlatTones, Is.True, "flat stepped tones are the house rule for vehicles");
            Assert.That(mesh.Wheels.Select(f => f.Slot).ToArray(), Is.EquivalentTo(new[]
                { "WheelFL", "WheelFR", "WheelRL", "WheelRR", "KnuckleFL", "KnuckleFR", "Forks" }));
            foreach (VehicleFitment f in mesh.Wheels)
            {
                Assert.That(f.Prop, Is.Not.Null, f.Slot);
                Assert.That(f.Prop.IsUsable(), Is.True, f.Slot);
                Assert.That(f.Prop.FlatTones, Is.True, f.Slot);
            }
        }

        [Test]
        public void EachAxleRollsOnItsOwnRadius_AsTheRigPublishesIt()
        {
            VehicleMeshDef mesh = Mesh();
            using IRigScriptHost host = Host();
            float front = (float)host.EvaluateNumber("TractorIso.G.frontR");
            float rear = (float)host.EvaluateNumber("TractorIso.G.rearR");
            Assert.That(front, Is.LessThan(rear * 0.75f), "a tractor's fronts are much smaller than her rears");

            Assert.That(mesh.WheelRadiusMeters, Is.EqualTo(rear).Within(1e-5f),
                "the chassis radius is the DRIVEN (rear) axle's: the rig's roll is rear-wheel revolutions");

            foreach (string slot in new[] { "WheelFL", "WheelFR" })
            {
                VehicleFitment f = Fitting(mesh, slot);
                Assert.That(f.RollRadiusMeters, Is.EqualTo(front).Within(1e-5f), slot);
                Assert.That(f.Prop.PivotLocalMeters.z, Is.EqualTo(front).Within(1e-5f), slot + ": hub at its own radius");
            }
            foreach (string slot in new[] { "WheelRL", "WheelRR" })
            {
                VehicleFitment f = Fitting(mesh, slot);
                Assert.That(f.RollRadiusMeters, Is.EqualTo(rear).Within(1e-5f), slot);
                Assert.That(f.Prop.PivotLocalMeters.z, Is.EqualTo(rear).Within(1e-5f), slot + ": hub at its own radius");
            }
            foreach (string slot in new[] { "KnuckleFL", "KnuckleFR" })
                Assert.That(Fitting(mesh, slot).RollRadiusMeters, Is.EqualTo(0f), slot + ": a knuckle does not roll");
        }

        [Test]
        public void BothAxlesCoverTheSameGround_ThroughTheDriversRollMath()
        {
            VehicleMeshDef mesh = Mesh();
            VehicleFitment fl = Fitting(mesh, "WheelFL"), rl = Fitting(mesh, "WheelRL");
            foreach (float metres in new[] { 0.5f, 3f, 17.25f, -4f })
            {
                float chassis = -VehicleSteeringMath.RollRevolutions(metres, mesh.WheelRadiusMeters) * 360f;
                float frontDeg = VehicleSteeringMath.FittingRollDegrees(chassis, mesh.WheelRadiusMeters, fl.RollRadiusMeters);
                float rearDeg = VehicleSteeringMath.FittingRollDegrees(chassis, mesh.WheelRadiusMeters, rl.RollRadiusMeters);
                float frontArc = frontDeg * Mathf.Deg2Rad * fl.RollRadiusMeters;
                float rearArc = rearDeg * Mathf.Deg2Rad * rl.RollRadiusMeters;
                Assert.That(frontArc, Is.EqualTo(rearArc).Within(1e-4f), $"{metres} m: the two axles slid against the ground");
                Assert.That(Mathf.Abs(rearArc), Is.EqualTo(Mathf.Abs(metres)).Within(1e-4f), $"{metres} m: the tread is the ground covered");
                Assert.That(Mathf.Abs(frontDeg), Is.GreaterThan(Mathf.Abs(rearDeg)), "the small wheel turns faster");
            }
        }

        [Test]
        public void TheForksAreOneGroup_SlidingStraightUp_FromTheHeelTheSidecarPublishes()
        {
            VehicleMeshDef mesh = Mesh();
            VehicleFitment forks = Fitting(mesh, "Forks");
            Assert.That(forks.Motion, Is.EqualTo(VehicleFitmentMotion.Slide));
            Assert.That(forks.Side, Is.EqualTo(VehicleFitmentSide.Centre));
            Assert.That(forks.RollRadiusMeters, Is.EqualTo(0f));

            using IRigScriptHost host = Host();
            float travel = (float)host.EvaluateNumber("TractorIso.G.forks.travel");
            Vector3 heel = new Vector3(
                (float)host.EvaluateNumber("TractorIso.anchors(0,{}).fork_heel.m[0]"),
                (float)host.EvaluateNumber("TractorIso.anchors(0,{}).fork_heel.m[1]"),
                (float)host.EvaluateNumber("TractorIso.anchors(0,{}).fork_heel.m[2]"));
            float raisedZ = (float)host.EvaluateNumber("TractorIso.anchors(0,{lift:1}).fork_heel.m[2]");
            Assert.That(raisedZ - heel.z, Is.EqualTo(travel).Within(1e-5f), "the heel rides the lift");

            Assert.That(forks.Prop.PivotLocalMeters.x, Is.EqualTo(heel.x).Within(1e-5f));
            Assert.That(forks.Prop.PivotLocalMeters.y, Is.EqualTo(heel.y).Within(1e-5f));
            Assert.That(forks.Prop.PivotLocalMeters.z, Is.EqualTo(heel.z).Within(1e-5f));

            Assert.That(forks.SlideOffsetAt(0f), Is.EqualTo(Vector3.zero), "drawn at rest, lowered");
            Vector3 top = forks.SlideOffsetAt(1f);
            Assert.That(top.x, Is.EqualTo(0f).Within(1e-5f));
            Assert.That(top.y, Is.EqualTo(0f).Within(1e-5f));
            Assert.That(top.z, Is.EqualTo(travel).Within(1e-4f), "one axis, +z, the published travel");

            string sidecar = File.ReadAllText(Full(VehicleRigFleet.Get(Key).SidecarPath));
            var forksBlock = DeckSidecarJson.Member(DeckSidecarJson.Parse(sidecar), "FORKS");
            Assert.That(DeckSidecarJson.String(DeckSidecarJson.Member(forksBlock, "fitting_slot")), Is.EqualTo("Forks"));
            List<object> h = DeckSidecarJson.AsArray(DeckSidecarJson.Member(forksBlock, "fork_heel"));
            Assert.That(h, Has.Count.EqualTo(3));
            for (int i = 0; i < 3; i++)
            {
                Assert.That(DeckSidecarJson.TryDouble(h[i], out double c), Is.True);
                Assert.That((float)c, Is.EqualTo(heel[i]).Within(1e-5f), $"sidecar fork_heel[{i}] matches the rig's anchor");
            }
            Assert.That(DeckSidecarJson.TryDouble(DeckSidecarJson.Member(forksBlock, "travel_m"), out double t), Is.True);
            Assert.That((float)t, Is.EqualTo(travel).Within(1e-5f));
        }

        [Test]
        public void HerSeatIsInTheOpen_SoHerDriverIsShown()
        {
            VehicleMeshDef mesh = Mesh();
            Assert.That(mesh.ShowsDriver, Is.True, "an open station shows its driver");
            Assert.That(mesh.IsSaddle, Is.False, "she is climbed onto and sat on, not straddled");
            Assert.That(mesh.WayInInteractId, Is.EqualTo("drive"));
            using IRigScriptHost host = Host();
            for (int i = 0; i < 3; i++)
                Assert.That(mesh.DriverSeatLocal[i],
                    Is.EqualTo((float)host.EvaluateNumber($"TractorIso.G.seatRef[{i}]")).Within(1e-5f));
            Assert.That(mesh.DriveDoorLocal.x, Is.LessThan(-mesh.ColliderMaxMeters.x), "she is mounted from outside her street side");
        }

        [Test]
        public void HerEnvelopeIsSlow_BacksSlower_AndFollowsTheFleetTurningLaw()
        {
            var def = AssetDatabase.LoadAssetAtPath<VehicleDef>(DefPath);
            Assert.That(def, Is.Not.Null);
            VehicleMeshDef mesh = def.Mesh;
            var road = AssetDatabase.LoadAssetAtPath<VehicleDef>("Assets/_Project/Data/Vehicles/Sedan4Door.asset");
            Assert.That(def.MaxSpeedMetersPerSecond, Is.LessThan(road.MaxSpeedMetersPerSecond * 0.6f), "a tractor is slow");
            Assert.That(def.MaxReverseSpeedMetersPerSecond, Is.LessThan(def.MaxSpeedMetersPerSecond));

            // The fleet's falloff law: half-speed = sqrt(a_lat * R_min), a_lat anchored on the Dually.
            var dually = AssetDatabase.LoadAssetAtPath<VehicleDef>("Assets/_Project/Data/Vehicles/Dually3500.asset");
            float RMin(VehicleMeshDef m) => m.WheelbaseMeters / Mathf.Tan(m.MaxInnerSteerDegrees * Mathf.Deg2Rad);
            float aLat = dually.SteerFalloffHalfSpeedMetersPerSecond * dually.SteerFalloffHalfSpeedMetersPerSecond / RMin(dually.Mesh);
            Assert.That(def.SteerFalloffHalfSpeedMetersPerSecond,
                Is.EqualTo(Mathf.Sqrt(aLat * RMin(mesh))).Within(0.01f));
            Assert.That(RMin(mesh), Is.LessThan(RMin(road.Mesh)), "she turns tighter than a car");
        }

        [Test]
        public void NoOtherVehicleCarriesAPerAxleRadius()
        {
            // Proof that the extension moved nothing else: every other fleet entry declares radius 0 on
            // every axis, and every other committed mesh carries 0 on every fitting. The forklift is the
            // one other machine built on per-axle radii (ForkliftBakeTests holds hers).
            foreach (VehicleRigFleet.Vehicle v in VehicleRigFleet.Vehicles)
            {
                if (v.Key == Key || v.Key == "forklift") continue;
                foreach (VehicleRigFleet.Axis a in v.Axes)
                    Assert.That(a.RollRadius, Is.EqualTo(0f), $"{v.Key}.{a.Slot}");
                if (string.IsNullOrEmpty(v.MeshAssetPath)) continue;
                var m = AssetDatabase.LoadAssetAtPath<VehicleMeshDef>(v.MeshAssetPath);
                if (m == null) continue;
                foreach (VehicleFitment f in m.Wheels)
                    Assert.That(f.RollRadiusMeters, Is.EqualTo(0f), $"{v.Key}.{f.Slot}");
            }
        }
    }
}
