using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>How one machine leaves the ground over a mound and comes down again. Without one of these a machine never does.</summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Vehicles/Vehicle Jump", fileName = "VehicleJump")]
    public sealed class VehicleJumpDef : ScriptableObject
    {
        public string Id;
        public string DisplayName;
        public VehicleDef Vehicle;

        [Header("Leaving the ground")]
        [Tooltip("Share of the climb she leaves a lip with.")]
        [Range(0f, 1.5f)] public float LaunchShare = 1f;
        [Tooltip("Climbing slower than this over a lip she only rolls over it, metres a second.")]
        [Min(0f)] public float LeavesFromMetresPerSecond = 1.2f;
        [Tooltip("How hard she is pulled back down, metres per second squared.")]
        [Min(0.5f)] public float FallMetresPerSecondSquared = 8f;

        [Header("In the air")]
        [Tooltip("Share of her steering that still turns the nose. Her path does not turn at all.")]
        [Range(0f, 1f)] public float SteerShare = 0.35f;
        [Range(0f, 45f)] public float MostNoseUpDegrees = 18f;
        [Range(0f, 45f)] public float MostNoseDownDegrees = 14f;
        [Tooltip("How quickly the nose follows, degrees a second.")]
        [Min(1f)] public float NoseDegreesPerSecond = 120f;
        [Tooltip("How far the rider comes up off the seat.")]
        [Min(0f)] public float RiderUpMetres = 0.12f;
        [Min(0.01f)] public float RiderUpSeconds = 0.12f;

        [Header("Coming down")]
        [Tooltip("Nose this far off her path costs nothing.")]
        [Range(0f, 45f)] public float StraightWithinDegrees = 5f;
        [Tooltip("Share of her speed lost for each degree past that.")]
        [Min(0f)] public float LossPerDegree = 0.02f;
        [Range(0f, 1f)] public float MostLoss = 0.45f;
        [Tooltip("Coming down this fast raises the most dust.")]
        [Min(0.1f)] public float FullDustAtMetresPerSecond = 4f;

        private void OnValidate()
        {
            if (Vehicle == null) Debug.LogError($"[VehicleJump] '{name}' is for no vehicle.", this);
        }
    }
}
