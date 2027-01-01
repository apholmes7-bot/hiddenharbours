using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>Plants slow a machine on the ground and let her be while she flies off a mound.</summary>
    public class PlantsAndMoundsTests
    {
        private const float Dt = 0.02f, Green = 0.1f;

        private sealed class GreenAllOver : IPlantSlowing
        {
            public float SlowingAt(Vector2 feet, bool machine) => Green;
            public float SlowingEaseSeconds => 0.1f;
        }

        private sealed class OneMound : IMoundGround
        {
            public DirtMound Mound;
            public float HeightAt(Vector2 point) => Mound.HeightAt(point.y - 40f);
        }

        [Test]
        public void PlantsSlowHerOnTheGroundAndNotInTheAir()
        {
            GameServices.Reset();
            var green = new GreenAllOver();
            var go = new GameObject("Machine") { hideFlags = HideFlags.DontSave };
            PlantSlowing.Register(green);
            try
            {
                var body = go.AddComponent<Rigidbody2D>(); body.gravityScale = 0f;
                var machine = go.AddComponent<VehicleController>();
                machine.SetVehicle(AssetDatabase.LoadAssetAtPath<VehicleDef>(StPetersMachines.QuadDefPath));
                machine.Jump = AssetDatabase.LoadAssetAtPath<VehicleJumpDef>("Assets/_Project/Data/Vehicles/Jumping/UtilityQuadJump.asset");
                var loop = AssetDatabase.LoadAssetAtPath<DirtLoopDef>(DirtTrackPaint.LoopPath);
                MoundGround.Set(new OneMound { Mound = System.Array.Find(loop.Mounds, one => one.Name == "Long jump") });

                float onGround = 0f, landed = 0f; int flew = 0; bool was = false;
                for (float t = 0f; t < 30f && go.transform.position.y < 80f; t += Dt)
                {
                    was = machine.InAir;
                    machine.Throttle = 1f; machine.StepPhysics(Dt);
                    Vector2 at = body.position + body.linearVelocity * Dt;
                    go.transform.position = at; body.position = at;
                    if (was) { flew++; Assert.That(machine.PlantShare, Is.Zero, "in the air at " + at.y); }
                    else if (flew == 0) onGround = machine.PlantShare;
                    else landed = machine.PlantShare;
                }
                Assert.That(flew, Is.GreaterThan(5), "she left the ground");
                Assert.That(onGround, Is.EqualTo(Green).Within(1e-3f), "before the mound");
                Assert.That(landed, Is.EqualTo(Green).Within(1e-3f), "and again after it");
            }
            finally
            {
                PlantSlowing.Unregister(green); MoundGround.Set(null);
                Object.DestroyImmediate(go); GameServices.Reset();
            }
        }
    }
}
