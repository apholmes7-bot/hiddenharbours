using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>How one off-road machine slides in a turn. A machine without one of these never does.</summary>
    [CreateAssetMenu(fileName = "VehicleSlide", menuName = "Hidden Harbours/Vehicles/Vehicle Slide", order = 61)]
    public sealed class VehicleSlideDef : ScriptableObject
    {
        [Tooltip("Stable id, append-only: vehicleslide.snake_case.")]
        public string Id = "vehicleslide.unnamed";
        public string DisplayName = "Unnamed Slide";
        [Tooltip("The machine it belongs to.")]
        public VehicleDef Vehicle;
        public SlideGroundDef Ground;
        [Tooltip("How loose she is as a whole: 1 = as the numbers below say, 1.5 = half as far again.")]
        [Range(0.5f, 2f)] public float Strength = 1f;

        [Header("Letting go")]
        [Tooltip("Her tyres' share of what the ground holds. 1 = all of it.")]
        [Min(0.1f)] public float GripScale = 1f;
        [Tooltip("Degrees the tail stands out for asking twice what the ground holds.")]
        [Min(0f)] public float DegreesPerOverload = 15f;
        [Tooltip("The furthest the tail ever steps out, degrees.")]
        [Range(0f, 35f)] public float MaxDegrees = 14f;
        [Tooltip("How fast it steps out, degrees a second.")]
        [Min(1f)] public float StepOutDegreesPerSecond = 40f;
        [Tooltip("How fast she catches it, degrees a second.")]
        [Min(1f)] public float CatchDegreesPerSecond = 60f;

        [Header("How it shows")]
        [Tooltip("1 = the tail swings round and she keeps her line; 0 = she keeps pointing and runs wide.")]
        [Range(0f, 1f)] public float TailShare = 0.6f;
        [Tooltip("Share of her turning lost at twice what the ground holds: the front pushes wide.")]
        [Range(0f, 0.6f)] public float PushWide = 0f;
        [Tooltip("Speed scrubbed off at the furthest slide, metres per second squared.")]
        [Min(0f)] public float ScrubMetersPerSecondSquared = 1.5f;
        [Tooltip("How many times wider her tyre marks are at the furthest slide.")]
        [Range(1f, 4f)] public float MarkWidening = 2f;
        [Tooltip("How far the front wheels and bars are drawn turned into the slide at its furthest, as a share of full lock. Picture only.")]
        [Range(0f, 1.5f)] public float SteersIntoIt = 0.9f;
        [Tooltip("Share of the furthest slide from which the wheels throw dust or spatter.")]
        [Range(0f, 1f)] public float ThrowFrom = 0.25f;
        [Tooltip("Metres ridden between two throws.")]
        [Min(0.1f)] public float ThrowEveryMetres = 0.6f;
    }
}
