using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>Rear-wheel steer</b>: the arithmetic (a machine yawing about her fixed axle, a steered pair posed
    /// on its own axle) and the production controller driving the shipped forklift and the shipped tractor
    /// through the same <see cref="VehicleController.StepPhysics"/> the game runs.
    /// </summary>
    public class RearSteerTests
    {
        const string ForkliftPath = "Assets/_Project/Data/Vehicles/Forklift.asset";
        const string TractorPath = "Assets/_Project/Data/Vehicles/CompactTractor.asset";

        static VehicleDef Def(string path)
        {
            var def = AssetDatabase.LoadAssetAtPath<VehicleDef>(path);
            Assert.That(def, Is.Not.Null, path);
            return def;
        }

        [Test]
        public void TheFixedAxleMovesAlongHerHeading_AndAPointBehindItSwingsOutOfALeftTurn()
        {
            Vector2 up = Vector2.up;
            Vector2 axle = VehicleSteeringMath.VelocityAboutFixedAxle(up, 3f, 90f, Vector2.zero);
            Assert.That(axle, Is.EqualTo(up * 3f), "no slip at the fixed axle");

            Vector2 tail = VehicleSteeringMath.VelocityAboutFixedAxle(up, 3f, 90f, new Vector2(0f, -2f));
            Assert.That(tail.x, Is.EqualTo(Mathf.PI / 2f * 2f).Within(1e-5f), "a left turn swings the tail RIGHT");
            Assert.That(tail.y, Is.EqualTo(3f).Within(1e-6f));

            Vector2 tailRight = VehicleSteeringMath.VelocityAboutFixedAxle(up, 3f, -90f, new Vector2(0f, -2f));
            Assert.That(tailRight.x, Is.LessThan(0f), "and a right turn swings it LEFT");
        }

        [Test]
        public void AFrontPairIsTheAckermannSolveBitForBit_AndARearPairIsItNegated()
        {
            foreach (float steer in new[] { -1f, -0.37f, 0f, 0.2f, 0.81f, 1f })
            {
                VehicleSteeringMath.AckermannDegrees(steer, 30f, 4.3f, 1.8f, out float al, out float ar);
                VehicleSteeringMath.SteeredPairDegrees(VehicleSteeredAxle.Front, steer, 30f, 4.3f, 1.8f,
                                                       out float fl, out float fr);
                Assert.That(fl, Is.EqualTo(al));
                Assert.That(fr, Is.EqualTo(ar));

                VehicleSteeringMath.SteeredPairDegrees(VehicleSteeredAxle.Rear, steer, 30f, 4.3f, 1.8f,
                                                       out float rl, out float rr);
                Assert.That(rl, Is.EqualTo(-al));
                Assert.That(rr, Is.EqualTo(-ar));
            }
        }

        static (Vector2 velocity, float yaw, Vector2 com) Drive(VehicleDef def, float steer, float throttle, int ticks,
                                                                  GameObject go)
        {
            var controller = go.GetComponent<VehicleController>();
            var body = go.GetComponent<Rigidbody2D>();
            controller.SetVehicle(def);
            controller.SteerDemand = steer;
            controller.Throttle = throttle;
            for (int i = 0; i < ticks; i++) controller.StepPhysics(0.02f);
            return (body.linearVelocity, body.angularVelocity, body.worldCenterOfMass);
        }

        [TestCase(1f, 1f)]
        [TestCase(-1f, 1f)]
        [TestCase(1f, -1f)]
        [TestCase(0.5f, 0.6f)]
        public void TheForkliftPivotsAboutHerFrontAxle_AndHerTailSwingsOutOfTheTurn(float steer, float throttle)
        {
            VehicleDef def = Def(ForkliftPath);
            VehicleMeshDef mesh = def.Mesh;
            Assert.That(mesh.SteersAtTheRear, Is.True);
            var go = new GameObject("Forklift", typeof(Rigidbody2D), typeof(VehicleController));
            try
            {
                go.transform.rotation = Quaternion.Euler(0f, 0f, 30f);
                var (v, yaw, com) = Drive(def, steer, throttle, 200, go);
                Vector2 up = go.transform.up, right = go.transform.right;
                Vector2 root = go.GetComponent<Rigidbody2D>().position;
                float w = yaw * Mathf.Deg2Rad;
                Vector2 At(Vector2 p) { Vector2 r = p - com; return v + new Vector2(-w * r.y, w * r.x); }

                Vector2 front = At(root + up * mesh.FrontAxleY);
                Vector2 rear = At(root + up * mesh.RearAxleY);
                float speed = go.GetComponent<VehicleController>().SpeedMetersPerSecond;
                Assert.That(Mathf.Abs(speed), Is.GreaterThan(0.5f), "fixture: she must be moving");
                Assert.That(Mathf.Sign(yaw), Is.EqualTo(Mathf.Sign(steer) * Mathf.Sign(speed)), "she turns the way the stick says");
                Assert.That(Vector2.Dot(front, right), Is.EqualTo(0f).Within(1e-4f), "the front axle does not slip sideways");
                Assert.That(Vector2.Dot(front, up), Is.EqualTo(speed).Within(1e-4f), "the front axle runs at her speed");

                // The tail swings OUT of the turn: right in a left turn (yaw > 0), left in a right turn.
                float tailLateral = Vector2.Dot(rear, right);
                Assert.That(Mathf.Sign(tailLateral), Is.EqualTo(Mathf.Sign(yaw)), "the tail swings out of the turn");
                Assert.That(Mathf.Abs(tailLateral), Is.EqualTo(Mathf.Abs(w) * mesh.WheelbaseMeters).Within(1e-3f),
                    "the rear axle moves sideways at yaw rate times the wheelbase");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void SameInputs_SamePath()
        {
            VehicleDef def = Def(ForkliftPath);
            var a = new GameObject("A", typeof(Rigidbody2D), typeof(VehicleController));
            var b = new GameObject("B", typeof(Rigidbody2D), typeof(VehicleController));
            try
            {
                var ca = a.GetComponent<VehicleController>();
                var cb = b.GetComponent<VehicleController>();
                ca.SetVehicle(def); cb.SetVehicle(def);
                for (int i = 0; i < 400; i++)
                {
                    float steer = Mathf.Sin(i * 0.05f), throttle = i < 300 ? 1f : -1f;
                    ca.SteerDemand = cb.SteerDemand = steer;
                    ca.Throttle = cb.Throttle = throttle;
                    ca.StepPhysics(0.02f); cb.StepPhysics(0.02f);
                    Assert.That(a.GetComponent<Rigidbody2D>().linearVelocity, Is.EqualTo(b.GetComponent<Rigidbody2D>().linearVelocity), $"tick {i}");
                    Assert.That(a.GetComponent<Rigidbody2D>().angularVelocity, Is.EqualTo(b.GetComponent<Rigidbody2D>().angularVelocity), $"tick {i}");
                }
            }
            finally { Object.DestroyImmediate(a); Object.DestroyImmediate(b); }
        }

        [Test]
        public void AFrontSteeredMachineStillMovesAlongHerNose()
        {
            VehicleDef def = Def(TractorPath);
            Assert.That(def.Mesh.SteersAtTheRear, Is.False);
            var go = new GameObject("Tractor", typeof(Rigidbody2D), typeof(VehicleController));
            try
            {
                go.transform.rotation = Quaternion.Euler(0f, 0f, -20f);
                var (v, _, _) = Drive(def, 1f, 1f, 200, go);
                float speed = go.GetComponent<VehicleController>().SpeedMetersPerSecond;
                Assert.That(v, Is.EqualTo((Vector2)go.transform.up * speed), "the front-steer path is unchanged");
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
