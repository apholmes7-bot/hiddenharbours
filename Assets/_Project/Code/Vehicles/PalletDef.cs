using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>
    /// <b>A kind of pallet</b>: its footprint and fork pockets. One asset per kind under
    /// <c>Data/Vehicles/Pallets/</c>, id <c>pallet.snake_case</c> (rule 2). Its capacity and tare are the
    /// island supply carrier's (<see cref="Carrier"/>, <c>carrier.pallet_gma</c>), not repeated here.
    /// </summary>
    [CreateAssetMenu(fileName = "Pallet", menuName = "Hidden Harbours/Pallet", order = 62)]
    public sealed class PalletDef : ScriptableObject
    {
        [Tooltip("Stable id, append-only: pallet.snake_case.")]
        public string Id = "pallet.unnamed";

        public string DisplayName = "Pallet";

        [Tooltip("The island supply carrier this pallet IS (carrier.pallet_gma): capacity by weight and volume, and tare.")]
        public CarrierDef Carrier;

        [Tooltip("Length along the stringers, the way the forks go in, metres.")]
        [Min(0.1f)] public float DepthMeters = 1.219f;

        [Tooltip("Width across the stringers (the entry face), metres.")]
        [Min(0.1f)] public float WidthMeters = 1.016f;

        [Tooltip("Height of the top of the bottom boards (the floor of the fork pockets), metres.")]
        [Min(0f)] public float PocketBottomMeters = 0.016f;

        [Tooltip("Height of the underside of the top deck (the roof of the fork pockets), metres.")]
        [Min(0.01f)] public float PocketTopMeters = 0.105f;

        [Tooltip("Height of the top deck surface, metres.")]
        [Min(0.01f)] public float DeckHeightMeters = 0.14f;

        [Tooltip("True when forks may also go in from the two long sides.")]
        public bool FourWay;

        [Header("Look (PalletLook picks the picture)")]
        [Tooltip("The bare pallet, one picture per facing in rig dir order: N, NW, W, SW, S, SE, E, NE. " +
                 "Each pivots on the ground at the pallet's centre.")]
        public Sprite[] BareFrames = System.Array.Empty<Sprite>();

        [Tooltip("The loads this pallet can wear, each for its own goods. A pallet whose goods all belong " +
                 "to one look wears it.")]
        public PalletLoadLookDef[] LoadLooks = System.Array.Empty<PalletLoadLookDef>();

        [Tooltip("The generic wrapped load, worn when the goods are mixed across looks or not covered by any.")]
        public PalletLoadLookDef WrappedLoadLook;

        /// <summary>The shape the fork maths reads.</summary>
        public LiftableShape Shape =>
            new LiftableShape(DepthMeters, WidthMeters, PocketBottomMeters, PocketTopMeters, FourWay);

        /// <summary>Its own empty mass, kg, off the carrier.</summary>
        public float TareKg => Carrier != null ? Carrier.TareKg : 0f;

        public bool IsUsable() =>
            Carrier != null && PocketTopMeters > PocketBottomMeters && DeckHeightMeters >= PocketTopMeters;
    }
}
