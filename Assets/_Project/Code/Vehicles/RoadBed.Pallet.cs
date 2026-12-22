using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    public sealed partial class RoadBed : ICarriedLoadView
    {
        public Pallet Pallet { get; private set; }
        internal RoadPalletSlot Slot => Def.PalletSlot;
        internal bool Ready => isActiveAndEnabled && Parked && !string.IsNullOrEmpty(_truck.InstanceId)
            && Slot != null && Slot.Rated && Count == 0 && _waiting == null;
        internal float Heading => transform.eulerAngles.z;
        private float _localBearing;
        private IDeckOccupantSlots _slots;
        private int _index = -1;

        public ILiftable Load => Pallet;
        public bool DrawsLoad => _driver != null && _driver.SortingOrder != int.MinValue;
        public int LoadSortingOrder => _driver.SortingOrder + SortingBands.HullYieldRungs;
        public float LoadOccluderId => _index >= 0 ? _slots.OccluderId(_index) : 0;
        public float LoadOccluderIdTop => _index >= 0 ? _slots.OccluderIdTop : 0;
        public Vector2 LoadDrawnWorldPosition => (Vector2)transform.position + ForkMath.ProjectRigOffset(
            ForkMath.ToWorld(Vector2.zero, Heading, Slot.Anchor), Slot.Anchor.z, Def.Mesh.ElevationDeg);

        internal void Attach(Pallet pallet, float localBearing)
        {
            Pallet = pallet;
            _localBearing = localBearing;
            pallet.Bed = this;
            PosePallet();
        }

        internal void ReleasePallet()
        {
            if (Pallet != null) Pallet.Bed = null;
            Pallet = null;
            ReleaseSlot();
        }

        private void ReleaseSlot()
        {
            if (_index >= 0) _slots.Release(_index, this);
            _index = -1;
            _slots = null;
        }

        private void PosePallet()
        {
            if (_driver == null) _driver = GetComponent<VehicleMeshDriver>();
            if (_driver != null)
            {
                var occupants = _driver.Occupants;
                if (!ReferenceEquals(occupants, _slots)) ReleaseSlot();
                _slots = occupants;
                _index = occupants.Claim(this);
                // Test depth at the near edge. At the centre the floor itself clips half the pallet.
                Vector2 near = ForkMath.Rotate(Vector2.down, -Heading);
                Vector2 half = Pallet.Shape.HalfExtents;
                Vector3 edge = new Vector3(Mathf.Sign(near.x) * half.x, Mathf.Sign(near.y) * half.y);
                if (_index >= 0) occupants.Set(_index, this, Slot.Anchor + edge, true);
            }
            Pallet.SetPose(ForkMath.ToWorld(transform.position, Heading, Slot.Anchor),
                Heading + _localBearing, Slot.Anchor.z);
        }

        internal void Describe(PalletRowDto row)
        {
            row.SupportKind = (int)LoadSupportKind.VehicleBed;
            row.VehicleInstanceId = _truck.InstanceId;
            row.BayId = Slot.BayId;
            row.SlotId = Slot.SlotId;
            row.LocalBearingDegrees = _localBearing;
            Vector2 at = ForkMath.ToWorld(transform.position, Heading, Slot.Anchor);
            row.X = at.x;
            row.Y = at.y;
            row.Bearing = Heading + _localBearing;
        }

        internal static bool RestoreSupport(Pallet pallet, PalletRowDto row)
        {
            if (row.Tier != 0 || row.SupportKind != (int)LoadSupportKind.VehicleBed) return false;
            var all = ParkedVehicle.Placements;
            for (int i = 0; i < all.Count; i++)
            {
                var truck = all[i];
                if (truck == null || truck.InstanceId != row.VehicleInstanceId || truck.gameObject.scene != pallet.gameObject.scene) continue;
                var bed = truck.Bed;
                if (bed == null || !bed.isActiveAndEnabled || bed.Pallet != null || bed.Count != 0 || bed._waiting != null
                    || bed.Slot == null || bed.Slot.SlotId != row.SlotId || bed.Slot.BayId != row.BayId
                    || !bed.Slot.Fits(pallet) || Mathf.Repeat(row.LocalBearingDegrees, 180f) != 0) return false;
                bed.Attach(pallet, row.LocalBearingDegrees);
                return true;
            }
            return false;
        }
    }
}
