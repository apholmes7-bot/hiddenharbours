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
    /// The forklift's bake: her REAR wheels steer (and no other vehicle's do), two wheel radii carried per
    /// axle, an open seat that shows her driver, and a two-stage mast whose inner rails slide half and whose
    /// carriage group slides the full travel along +z from a published heel. Every number is read back
    /// from the rig (in the repo's own V8) or its sidecar, never restated.
    /// </summary>
    public class ForkliftBakeTests
    {
        const string Key = "forklift";
        const string DefPath = "Assets/_Project/Data/Vehicles/Forklift.asset";

        static string Full(string repoRelative) => Path.Combine(RigCatalog.RepoRoot, repoRelative);

        static VehicleMeshDef Mesh()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<VehicleMeshDef>(VehicleRigFleet.Get(Key).MeshAssetPath);
            Assert.That(mesh, Is.Not.Null, "the forklift mesh did not load; re-run VehicleBodyBakeCli -vehicleKey forklift.");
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
            Assert.Fail($"the forklift has no '{slot}' fitting. She has: {string.Join(", ", mesh.Wheels.Select(w => w.Slot))}");
            return default;
        }

        static object SidecarBlock(string name)
        {
            string sidecar = File.ReadAllText(Full(VehicleRigFleet.Get(Key).SidecarPath));
            return DeckSidecarJson.Member(DeckSidecarJson.Parse(sidecar), name);
        }

        static float SidecarNumber(object block, string member)
        {
            Assert.That(DeckSidecarJson.TryDouble(DeckSidecarJson.Member(block, member), out double d), Is.True, member);
            return (float)d;
        }

        [Test]
        public void SheIsBakedAndUsable_WithHerEightFittings()
        {
            Assert.That(VehicleRigFleet.Baked, Does.Contain(Key));
            VehicleMeshDef mesh = Mesh();
            Assert.That(mesh.IsUsable(), Is.True);
            Assert.That(mesh.FlatTones, Is.True, "flat stepped tones are the house rule for vehicles");
            Assert.That(mesh.Wheels.Select(f => f.Slot).ToArray(), Is.EquivalentTo(new[]
                { "WheelFL", "WheelFR", "WheelRL", "WheelRR", "KnuckleRL", "KnuckleRR", "MastInner", "Forks" }));
            foreach (VehicleFitment f in mesh.Wheels)
            {
                Assert.That(f.Prop, Is.Not.Null, f.Slot);
                Assert.That(f.Prop.IsUsable(), Is.True, f.Slot);
                Assert.That(f.Prop.FlatTones, Is.True, f.Slot);
            }
        }

        [Test]
        public void HerRearWheelsSteer_AsTheRigAndSidecarSay_AndHerFrontsOnlyRoll()
        {
            VehicleMeshDef mesh = Mesh();
            Assert.That(mesh.SteeredAxle, Is.EqualTo(VehicleSteeredAxle.Rear));
            Assert.That(mesh.SteersAtTheRear, Is.True);

            using IRigScriptHost host = Host();
            Assert.That(host.EvaluateNumber("ForkliftIso.steer.axle === 'rear' ? 1 : 0"), Is.EqualTo(1d),
                "the rig must publish steer.axle 'rear'");
            Assert.That(DeckSidecarJson.String(DeckSidecarJson.Member(SidecarBlock("STEERING"), "steered_axle")),
                        Is.EqualTo("rear"));

            foreach (string slot in new[] { "WheelFL", "WheelFR" })
                Assert.That(Fitting(mesh, slot).Motion, Is.EqualTo(VehicleFitmentMotion.RollOnly), slot);
            foreach (string slot in new[] { "WheelRL", "WheelRR" })
                Assert.That(Fitting(mesh, slot).Motion, Is.EqualTo(VehicleFitmentMotion.SteerAndRoll), slot);
            foreach (string slot in new[] { "KnuckleRL", "KnuckleRR" })
            {
                VehicleFitment k = Fitting(mesh, slot);
                Assert.That(k.Motion, Is.EqualTo(VehicleFitmentMotion.SteerOnly), slot);
                Assert.That(k.Prop.PivotLocalMeters.y, Is.EqualTo(mesh.RearAxleY).Within(1e-5f), slot + ": at the rear axle");
            }

            // The Ackermann split is solved on the steered (rear) track; her two tracks are equal, so the
            // one FrontTrackMeters field cannot mean two different things on her.
            float rearTrack = 2f * (float)host.EvaluateNumber("ForkliftIso.G.rearWX");
            float frontTrack = 2f * (float)host.EvaluateNumber("ForkliftIso.G.frontWX");
            Assert.That(frontTrack, Is.EqualTo(rearTrack).Within(1e-6f));
            Assert.That(mesh.FrontTrackMeters, Is.EqualTo(rearTrack).Within(1e-5f));

            // The drawn wheels and the rig agree at both locks: the rig's rear angles are negative for
            // a left turn, and the driver's solve gives the same numbers.
            foreach (float steer in new[] { -1f, -0.5f, 0.5f, 1f })
            {
                VehicleSteeringMath.SteeredPairDegrees(mesh.SteeredAxle, steer, mesh.MaxInnerSteerDegrees,
                    mesh.WheelbaseMeters, mesh.FrontTrackMeters, out float l, out float r);
                string s = steer.ToString(System.Globalization.CultureInfo.InvariantCulture);
                Assert.That(l, Is.EqualTo((float)host.EvaluateNumber($"ForkliftIso.steer.angles({s}).L")).Within(0.01f), $"L at {s}");
                Assert.That(r, Is.EqualTo((float)host.EvaluateNumber($"ForkliftIso.steer.angles({s}).R")).Within(0.01f), $"R at {s}");
                if (steer > 0f) Assert.That(l, Is.LessThan(0f), "a left turn swings the rear wheels right");
            }
        }

        [Test]
        public void NoOtherVehicleSteersAtTheRear()
        {
            // Proof that the extension moved nothing else: every other fleet entry declares Front, and
            // every other committed mesh reads Front.
            foreach (VehicleRigFleet.Vehicle v in VehicleRigFleet.Vehicles)
            {
                if (v.Key == Key) continue;
                if (v.ChassisSource != null)
                    Assert.That(v.ChassisSource.SteeredAxle, Is.EqualTo(VehicleSteeredAxle.Front), v.Key);
                if (string.IsNullOrEmpty(v.MeshAssetPath)) continue;
                var m = AssetDatabase.LoadAssetAtPath<VehicleMeshDef>(v.MeshAssetPath);
                if (m == null) continue;
                Assert.That(m.SteeredAxle, Is.EqualTo(VehicleSteeredAxle.Front), v.Key);
            }
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(VehicleMeshDef)))
            {
                var m = AssetDatabase.LoadAssetAtPath<VehicleMeshDef>(AssetDatabase.GUIDToAssetPath(guid));
                if (m == null || m.Id == "vehiclemesh.forklift") continue;
                Assert.That(m.SteersAtTheRear, Is.False, m.Id);
            }
        }

        [Test]
        public void EachAxleRollsOnItsOwnRadius_AndBothCoverTheSameGround()
        {
            VehicleMeshDef mesh = Mesh();
            using IRigScriptHost host = Host();
            float front = (float)host.EvaluateNumber("ForkliftIso.G.frontR");
            float rear = (float)host.EvaluateNumber("ForkliftIso.G.rearR");
            Assert.That(rear, Is.LessThan(front), "her steer tyres are smaller than her drive tyres");
            Assert.That(mesh.WheelRadiusMeters, Is.EqualTo(front).Within(1e-5f),
                "the chassis radius is the DRIVEN (front) axle's: the rig's roll is front-wheel revolutions");

            foreach (string slot in new[] { "WheelFL", "WheelFR" })
                Assert.That(Fitting(mesh, slot).RollRadiusMeters, Is.EqualTo(front).Within(1e-5f), slot);
            foreach (string slot in new[] { "WheelRL", "WheelRR" })
            {
                VehicleFitment f = Fitting(mesh, slot);
                Assert.That(f.RollRadiusMeters, Is.EqualTo(rear).Within(1e-5f), slot);
                Assert.That(f.Prop.PivotLocalMeters.z, Is.EqualTo(rear).Within(1e-5f), slot + ": hub at its own radius");
            }

            VehicleFitment fl = Fitting(mesh, "WheelFL"), rl = Fitting(mesh, "WheelRL");
            foreach (float metres in new[] { 0.5f, 3f, -4f })
            {
                float chassis = -VehicleSteeringMath.RollRevolutions(metres, mesh.WheelRadiusMeters) * 360f;
                float frontArc = VehicleSteeringMath.FittingRollDegrees(chassis, mesh.WheelRadiusMeters, fl.RollRadiusMeters) * Mathf.Deg2Rad * fl.RollRadiusMeters;
                float rearArc = VehicleSteeringMath.FittingRollDegrees(chassis, mesh.WheelRadiusMeters, rl.RollRadiusMeters) * Mathf.Deg2Rad * rl.RollRadiusMeters;
                Assert.That(rearArc, Is.EqualTo(frontArc).Within(1e-4f), $"{metres} m: the two axles slid against the ground");
            }
        }

        [Test]
        public void TheCarriageSlidesTheFullTravel_AndTheInnerRailsHalf_FromTheHeelTheSidecarPublishes()
        {
            VehicleMeshDef mesh = Mesh();
            VehicleFitment forks = Fitting(mesh, "Forks"), inner = Fitting(mesh, "MastInner");
            using IRigScriptHost host = Host();
            float travel = (float)host.EvaluateNumber("ForkliftIso.G.forks.travel");
            float innerTravel = (float)host.EvaluateNumber("ForkliftIso.G.forks.innerTravel");
            Assert.That(travel, Is.EqualTo(3.0f).Within(0.25f), "about 3 m of lift");
            Assert.That(innerTravel, Is.EqualTo(travel * 0.5f).Within(1e-6f), "a two-stage mast: the inner rails ride half");

            foreach (VehicleFitment f in new[] { forks, inner })
            {
                Assert.That(f.Motion, Is.EqualTo(VehicleFitmentMotion.Slide), f.Slot);
                Assert.That(f.Side, Is.EqualTo(VehicleFitmentSide.Centre), f.Slot);
                Assert.That(f.SlideOffsetAt(0f), Is.EqualTo(Vector3.zero), f.Slot + ": drawn at rest, lowered");
            }
            Vector3 top = forks.SlideOffsetAt(1f);
            Assert.That(new Vector2(top.x, top.y).magnitude, Is.LessThan(1e-5f), "one axis");
            Assert.That(top.z, Is.EqualTo(travel).Within(1e-4f), "+z, the published travel");
            Assert.That(inner.SlideOffsetAt(1f).z, Is.EqualTo(innerTravel).Within(1e-4f));

            Vector3 heel = new Vector3(
                (float)host.EvaluateNumber("ForkliftIso.anchors(0,{}).fork_heel.m[0]"),
                (float)host.EvaluateNumber("ForkliftIso.anchors(0,{}).fork_heel.m[1]"),
                (float)host.EvaluateNumber("ForkliftIso.anchors(0,{}).fork_heel.m[2]"));
            float raisedZ = (float)host.EvaluateNumber("ForkliftIso.anchors(0,{lift:1}).fork_heel.m[2]");
            Assert.That(raisedZ - heel.z, Is.EqualTo(travel).Within(1e-5f), "the heel rides the lift");
            for (int i = 0; i < 3; i++)
                Assert.That(forks.Prop.PivotLocalMeters[i], Is.EqualTo(heel[i]).Within(1e-5f), $"pivot[{i}] is the heel");

            object block = SidecarBlock("FORKS");
            Assert.That(DeckSidecarJson.String(DeckSidecarJson.Member(block, "fitting_slot")), Is.EqualTo("Forks"));
            List<object> h = DeckSidecarJson.AsArray(DeckSidecarJson.Member(block, "fork_heel"));
            Assert.That(h, Has.Count.EqualTo(3));
            for (int i = 0; i < 3; i++)
            {
                Assert.That(DeckSidecarJson.TryDouble(h[i], out double c), Is.True);
                Assert.That((float)c, Is.EqualTo(heel[i]).Within(1e-5f), $"sidecar fork_heel[{i}] matches the rig's anchor");
            }
            Assert.That(SidecarNumber(block, "travel_m"), Is.EqualTo(travel).Within(1e-5f));
            Assert.That(SidecarNumber(block, "load_centre_m"),
                        Is.EqualTo((float)host.EvaluateNumber("ForkliftIso.G.forks.loadCentre")).Within(1e-5f));
            Assert.That(SidecarNumber(DeckSidecarJson.Member(block, "tines"), "length"),
                        Is.EqualTo((float)host.EvaluateNumber("ForkliftIso.G.forks.tineLen")).Within(1e-5f));
            Assert.That(SidecarNumber(DeckSidecarJson.Member(SidecarBlock("MAST"), "inner_rails"), "travel_m"),
                        Is.EqualTo(innerTravel).Within(1e-5f));
        }

        [Test]
        public void HerSeatIsInTheOpen_SoHerDriverIsShown()
        {
            VehicleMeshDef mesh = Mesh();
            Assert.That(mesh.ShowsDriver, Is.True, "an open station shows its driver");
            Assert.That(mesh.IsSaddle, Is.False);
            Assert.That(mesh.WayInInteractId, Is.EqualTo("drive"));
            using IRigScriptHost host = Host();
            for (int i = 0; i < 3; i++)
                Assert.That(mesh.DriverSeatLocal[i],
                    Is.EqualTo((float)host.EvaluateNumber($"ForkliftIso.G.seatRef[{i}]")).Within(1e-5f));
            Assert.That(mesh.DriveDoorLocal.x, Is.LessThan(-mesh.ColliderMaxMeters.x), "she is mounted from outside her street side");
        }

        [Test]
        public void HerSizeIsAYardForklift()
        {
            using IRigScriptHost host = Host();
            Assert.That((float)host.EvaluateNumber("ForkliftIso.BODIES.forklift.loa"), Is.EqualTo(2.4f).Within(0.1f));
            Assert.That((float)host.EvaluateNumber("ForkliftIso.BODIES.forklift.width"), Is.EqualTo(1.15f).Within(0.05f));
            Assert.That((float)host.EvaluateNumber("ForkliftIso.BODIES.forklift.height"), Is.EqualTo(2.1f).Within(0.1f));
            Assert.That(host.EvaluateNumber("ForkliftIso.G.frontR"), Is.GreaterThan(host.EvaluateNumber("ForkliftIso.G.rearR")));
            VehicleMeshDef mesh = Mesh();
            Assert.That(mesh.ColliderMaxMeters.x - mesh.ColliderMinMeters.x, Is.LessThanOrEqualTo(1.16f), "nothing pokes past her body");
        }

        [Test]
        public void HerEnvelopeIsSlow_BacksNearlyAsFast_AndFollowsTheFleetTurningLaw()
        {
            var def = AssetDatabase.LoadAssetAtPath<VehicleDef>(DefPath);
            Assert.That(def, Is.Not.Null);
            VehicleMeshDef mesh = def.Mesh;
            var tractor = AssetDatabase.LoadAssetAtPath<VehicleDef>("Assets/_Project/Data/Vehicles/CompactTractor.asset");
            Assert.That(def.MaxSpeedMetersPerSecond, Is.LessThan(tractor.MaxSpeedMetersPerSecond), "slower than the tractor");
            Assert.That(def.MaxReverseSpeedMetersPerSecond, Is.LessThan(def.MaxSpeedMetersPerSecond));
            Assert.That(def.MaxReverseSpeedMetersPerSecond, Is.GreaterThan(def.MaxSpeedMetersPerSecond * 0.85f),
                "a forklift reverses nearly as fast as she drives");

            var dually = AssetDatabase.LoadAssetAtPath<VehicleDef>("Assets/_Project/Data/Vehicles/Dually3500.asset");
            float RMin(VehicleMeshDef m) => m.WheelbaseMeters / Mathf.Tan(m.MaxInnerSteerDegrees * Mathf.Deg2Rad);
            float aLat = dually.SteerFalloffHalfSpeedMetersPerSecond * dually.SteerFalloffHalfSpeedMetersPerSecond / RMin(dually.Mesh);
            Assert.That(def.SteerFalloffHalfSpeedMetersPerSecond, Is.EqualTo(Mathf.Sqrt(aLat * RMin(mesh))).Within(0.01f));
            Assert.That(RMin(mesh), Is.LessThan(RMin(tractor.Mesh)), "she turns tighter than the tractor");
        }

        [Test]
        public void HerSchemesAreHerOwn()
        {
            var def = AssetDatabase.LoadAssetAtPath<VehicleDef>(DefPath);
            Assert.That(def.PaintSchemes, Has.Length.EqualTo(4));
            var others = VehiclePaintSchemeBaker.LoadAll().Where(s => s.VehicleMeshId != "vehiclemesh.forklift").ToList();
            foreach (VehiclePaintSchemeDef s in def.PaintSchemes)
            {
                Assert.That(s.VehicleMeshId, Is.EqualTo("vehiclemesh.forklift"), s.Id);
                foreach (VehiclePaintSchemeDef o in others)
                    Assert.That(VehiclePaintSchemeBaker.SameTable(s.Ramps, o.Ramps), Is.False, $"{s.Id} paints exactly like {o.Id}");
            }
        }
    }
}
