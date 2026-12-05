using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>
    /// <b>A set of pallet forks, as a committed asset</b> — the implement a machine carries, with every
    /// number the fork rules read (<see cref="ForkMath"/>). One asset per implement under
    /// <c>Data/Vehicles/Implements/</c>, id <c>implement.snake_case</c> (rule 2). A <see cref="VehicleDef"/>
    /// names one in <see cref="VehicleDef.Forks"/>; the body only has to say where the fork heel is.
    ///
    /// <para><b>The rating is not repeated here.</b> What the forks may hold is the island supply carrier's
    /// own number (<see cref="Carrier"/>, e.g. <c>carrier.tractor_forks</c>, 600 kg), so the supply plan and
    /// the machine can never disagree. This asset adds what the carrier does not say: the load centre the
    /// rating is quoted at, how it falls with height, the mast's travel and speed, the blade geometry, the
    /// pick-up tolerances, and what a load costs the machine's handling.</para>
    /// </summary>
    [CreateAssetMenu(fileName = "ForkImplement", menuName = "Hidden Harbours/Vehicle Fork Implement", order = 61)]
    public sealed class ForkImplementDef : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable id, append-only: implement.snake_case.")]
        public string Id = "implement.unnamed";

        public string DisplayName = "Pallet forks";

        [Tooltip("The island supply carrier these forks ARE (carrier.tractor_forks). Its RatedKg is the forks' " +
                 "rating at RatedLoadCentreMeters and the lowest lift.")]
        public CarrierDef Carrier;

        [Header("Rating")]
        [Tooltip("The load centre the rating is quoted at, metres from the fork heel. A load whose centre sits " +
                 "further out is derated by the ratio (the maker's capacity plate works this way).")]
        [Min(0.05f)] public float RatedLoadCentreMeters = 0.5f;

        [Tooltip("The share of the rating left at full lift. The rating falls linearly from the lowest lift to " +
                 "this at the highest: a load high on the mast is what tips a machine.")]
        [Range(0.1f, 1f)] public float RatedFractionAtMaxLift = 0.8f;

        [Header("Mast")]
        [Tooltip("Height of the fork tops above the ground with the forks fully lowered, metres. Must sit " +
                 "inside a pallet's pockets (above the bottom boards by the blade thickness, below the deck).")]
        [Min(0f)] public float MinLiftMeters = 0.06f;

        [Tooltip("Height of the fork tops at full lift, metres.")]
        [Min(0.1f)] public float MaxLiftMeters = 2.2f;

        [Tooltip("How fast the forks rise at full lever, metres per second.")]
        [Min(0.01f)] public float RaiseMetersPerSecond = 0.35f;

        [Tooltip("How fast the forks come down at full lever, metres per second.")]
        [Min(0.01f)] public float LowerMetersPerSecond = 0.45f;

        [Header("Blades")]
        [Tooltip("Length of the blades from the heel to the tips, metres.")]
        [Min(0.1f)] public float ForkLengthMeters = 1.07f;

        [Tooltip("Thickness of a blade, metres.")]
        [Min(0.005f)] public float ForkThicknessMeters = 0.04f;

        [Header("Picking up and setting down")]
        [Tooltip("How far the blades' centre may be off the load's centre line and still be in its pockets, metres.")]
        [Min(0f)] public float LateralToleranceMeters = 0.15f;

        [Tooltip("How far off square to the load the forks may be, degrees.")]
        [Range(0f, 45f)] public float AlignToleranceDegrees = 8f;

        [Tooltip("How much of the load's depth the blades must reach under before it may be lifted (0.6 = 60%).")]
        [Range(0.1f, 1f)] public float MinInsertionFraction = 0.6f;

        [Tooltip("The fastest the machine may be moving while the forks take or set down a load, m/s.")]
        [Min(0f)] public float MaxEngageSpeedMetersPerSecond = 0.3f;

        [Tooltip("Gap a load needs from any other load where it is set down, metres.")]
        [Min(0f)] public float SetDownClearanceMeters = 0.05f;

        [Tooltip("How close a load must be (its centre to the middle of the blades) for a miss to be explained " +
                 "as 'the forks are not under it', metres.")]
        [Min(0f)] public float NearbyMeters = 2.5f;

        [Header("Handling with a load (the owner's knobs)")]
        [Tooltip("Above this fork height the machine counts as driving with her forks raised, metres.")]
        [Min(0f)] public float TravelHeightMeters = 0.3f;

        [Tooltip("Top speed with a load on the forks, as a fraction of her own.")]
        [Range(0.05f, 1f)] public float LoadedSpeedFraction = 0.6f;

        [Tooltip("How hard she pulls away with a load on, as a fraction of her own.")]
        [Range(0.05f, 1f)] public float LoadedAccelerationFraction = 0.6f;

        [Tooltip("How hard she stops with a load on, as a fraction of her own.")]
        [Range(0.05f, 1f)] public float LoadedBrakingFraction = 0.8f;

        [Tooltip("Top speed with the forks raised above the travel height, as a fraction (on top of the loaded one).")]
        [Range(0.05f, 1f)] public float RaisedSpeedFraction = 0.35f;

        [Tooltip("Steering lock available with the forks raised above the travel height, as a fraction.")]
        [Range(0.05f, 1f)] public float RaisedSteerFraction = 0.6f;

        /// <summary>The forks' maker's rating, kg, off the carrier; 0 when no carrier is named.</summary>
        public float RatedKg => Carrier != null ? Carrier.RatedKg : 0f;

        /// <summary>The numbers the fork maths reads.</summary>
        public ForkSpec Spec => new ForkSpec(
            MinLiftMeters, MaxLiftMeters, RaiseMetersPerSecond, LowerMetersPerSecond, ForkLengthMeters,
            ForkThicknessMeters, RatedKg, RatedLoadCentreMeters, RatedFractionAtMaxLift, LateralToleranceMeters,
            AlignToleranceDegrees, MinInsertionFraction, MaxEngageSpeedMetersPerSecond, SetDownClearanceMeters,
            NearbyMeters);

        /// <summary>True when the forks can be worked: a rated carrier, a mast that travels upward, blades
        /// thinner than the lowest lift.</summary>
        public bool IsUsable() =>
            Carrier != null && Carrier.RatedKg > 0f && MaxLiftMeters > MinLiftMeters
            && MinLiftMeters >= ForkThicknessMeters && ForkLengthMeters > 0f;
    }
}
