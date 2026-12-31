using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    // What grows in a machine's way: green slows her (PlantSlowing), wood nudges her back (GentleStop). Both only ever
    // take speed off her or turn it round; where she may go is still for the walls and the water to say.
    public partial class VehicleController
    {
        private static readonly List<Collider2D> s_wood = new List<Collider2D>(8);
        private PlantSlowing.Pace _throughPlants;

        /// <summary>Times she has been nudged back off a trunk or a stump since she was built.</summary>
        public int WoodBumps { get; private set; }
        /// <summary>The share of speed the plants take now.</summary>
        public float PlantShare => _throughPlants.Share;

        // Somebody at the wheel, not a work trip that keeps to its line.
        private bool IsRidden
        {
            get
            {
                if (_door == null) TryGetComponent(out _door);
                return _door != null && _door.RunningLights;
            }
        }
        private VehicleDoor _door;

        private DriveEnvelope ThroughPlants(in DriveEnvelope envelope, float deltaTime)
        {
            float was = _throughPlants.Share;
            Vector2 at = _rb != null ? _rb.position : (Vector2)transform.position;
            // Her front wheels meet it first.
            if (_vehicle.Mesh != null) at += (Vector2)transform.up * ((_speed < 0f ? _vehicle.Mesh.RearAxleY : _vehicle.Mesh.FrontAxleY) * 0.5f);
            bool over = IsAfloat || InAir;   // off a mound she is above them
            float share = over ? 0f : _throughPlants.Step(at, true, deltaTime);
            if (over) _throughPlants.Reset();
            if (share <= 0f) return envelope;
            // Pushing in costs her at any speed; coming out, her engine brings it back.
            if (share > was) _speed *= (1f - share) / (1f - was);
            return new DriveEnvelope(envelope.MaxAheadMetersPerSecond * (1f - share), envelope.MaxAsternMetersPerSecond * (1f - share),
                                     envelope.AccelerationMetersPerSecondSquared, envelope.BrakingMetersPerSecondSquared,
                                     envelope.CoastDecelerationMetersPerSecondSquared);
        }

        /// <summary>Her speed after a wall: what the wall left her, or a gentle roll back when it is wood she met
        /// fairly square on. The next tick's walls, water and edges judge the roll like any other going astern.</summary>
        private float BackOffWood(float met, float left)
        {
            WoodBumpFeel feel = _vehicle.WoodBump;
            float lost = Mathf.Abs(met) - Mathf.Abs(left);
            if (lost < feel.FromMetresPerSecond || lost < Mathf.Abs(met) * 0.5f || !WoodAhead(met)) return left;
            float light = Mathf.Clamp(feel.FullBelowKg / Mathf.Max(1f, _vehicle.MassKg), 0.3f, 1f);
            WoodBumps++;
            EventBus.Publish(new MachineBumped(transform, feel.Shake * light * Mathf.Clamp01(lost / 6f)));
            return -Mathf.Sign(met) * light * Mathf.Min(feel.MostMetresPerSecond, lost * feel.Bounce);
        }

        private bool WoodAhead(float speed)
        {
            VehicleMeshDef mesh = _vehicle.Mesh;
            if (mesh == null) return false;
            const float reach = 0.25f;
            Vector2 at = _rb != null ? _rb.position : (Vector2)transform.position, nose = transform.up;
            float end = speed < 0f ? mesh.ColliderMinMeters.y : mesh.ColliderMaxMeters.y;
            var size = new Vector2(mesh.ColliderMaxMeters.x - mesh.ColliderMinMeters.x + 0.1f, 2f * (reach + Mathf.Abs(speed) * Time.fixedDeltaTime));
            Physics2D.OverlapBox(at + nose * end, size, Vector2.SignedAngle(Vector2.up, nose), new ContactFilter2D { useTriggers = false }, s_wood);
            for (int i = 0; i < s_wood.Count; i++)
                if (s_wood[i] != null && s_wood[i].TryGetComponent(out GentleStop _)) return true;
            return false;
        }
    }

    /// <summary>How wood sends a machine back.</summary>
    [System.Serializable]
    public struct WoodBumpFeel
    {
        [Tooltip("Share of the speed she lost that she rolls back at.")]
        [Range(0f, 1f)] public float Bounce;
        [Min(0f)] public float MostMetresPerSecond;
        [Tooltip("Slower than this she only stops.")]
        [Min(0f)] public float FromMetresPerSecond;
        [Tooltip("Up to this mass she gets all of it; a truck gets less.")]
        [Min(1f)] public float FullBelowKg;
        [Tooltip("The camera's shake at a hard bump, 0 to 1.")]
        [Range(0f, 1f)] public float Shake;

        public static WoodBumpFeel Default => new WoodBumpFeel { Bounce = 0.3f, MostMetresPerSecond = 1.8f, FromMetresPerSecond = 0.8f, FullBelowKg = 600f, Shake = 0.5f };
    }
}
