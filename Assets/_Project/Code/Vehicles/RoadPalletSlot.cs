using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>Single-tier rear relay, in the vehicle's rest frame. Tip is the handoff,
    /// Anchor the stowed centre. Source: road-fleet-kit-2/pickup/deck.gameplay.json.</summary>
    [System.Serializable]
    public sealed class RoadPalletSlot
    {
        public string BayId, SlotId;
        public Vector3 Anchor, Tip;
        public float Width, Depth, PayloadKg, ApproachTolerance;
        [Range(0, 1)] public float ContactOpacity;
        public float ContactOffset;
        public string[] Accepts;

        public bool Rated => !string.IsNullOrEmpty(BayId) && !string.IsNullOrEmpty(SlotId)
            && Anchor.z > 0 && Tip.z > Anchor.z && ApproachTolerance > 0 && Accepts != null;

        public bool Fits(Pallet pallet)
        {
            if (!Rated || pallet == null || pallet.Def == null || string.IsNullOrEmpty(pallet.LiftableId)) return false;
            var look = PalletLook.LookFor(pallet.Def, pallet);
            return pallet.Shape.WidthMeters <= Width && pallet.Shape.DepthMeters <= Depth
                && pallet.GrossMassKg <= PayloadKg && System.Array.IndexOf(Accepts, pallet.Def.Id) >= 0
                && (PalletLook.IsEmpty(pallet) || (look != null && System.Array.IndexOf(Accepts, look.Id) >= 0));
        }

        public bool Aligned(Vector2 tipLocal, float headingDelta, in ForkSpec spec) =>
            Rated && Mathf.Abs(tipLocal.x - Tip.x) <= spec.LateralToleranceMeters
            && Mathf.Abs(tipLocal.y - Tip.y) <= ApproachTolerance
            && Mathf.Abs(Mathf.DeltaAngle(0, headingDelta)) <= spec.AlignToleranceDegrees;
    }
}
