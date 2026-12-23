using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    public sealed partial class ForkCarrier
    {
        // The rear relay moves a pallet between the threshold and the deeper stow point.
        // Test the blade tip at the threshold in both directions.
        private bool TryLiftFromBed(in ForkSpec spec, float next)
        {
            var all = ParkedVehicle.Placements;
            ReadPose(out Vector2 pos, out float heading);
            Vector2 heel = Def.ForkMountLocal;
            Vector2 tip = ForkMath.ToWorld(pos, heading, heel + Vector2.up * spec.ForkLengthMeters);
            for (int i = 0; i < all.Count; i++)
            {
                var truck = all[i];
                if (truck == null || truck.Bed == null || truck.gameObject.scene != gameObject.scene) continue;
                RoadBed bed = truck.Bed;
                Pallet pallet = bed.Pallet;
                if (pallet == null || !bed.Ready) continue;
                var slot = bed.Slot;
                if (_lift > slot.Tip.z || next < slot.Tip.z ||
                    !slot.Aligned(ForkMath.ToLocal(truck.transform.position, bed.Heading, tip),
                        heading - bed.Heading, spec)) continue;

                float centre = pallet.Shape.DepthMeters * 0.5f;
                if (spec.ForkLengthMeters < pallet.Shape.DepthMeters * spec.MinInsertionFraction ||
                    !ForkMath.InPockets(spec, slot.Tip.z - slot.Anchor.z, pallet.Shape))
                    Refuse(ForkRefusal.NotUnder, pallet);
                else if (Mathf.Abs(_controller.SpeedMetersPerSecond) > spec.MaxEngageSpeedMetersPerSecond)
                    Refuse(ForkRefusal.TooFast, pallet);
                else if (!ForkMath.CanHoldAt(spec, next, centre, pallet.GrossMassKg))
                    Refuse(ForkRefusal.TooHeavy, pallet);
                else
                {
                    _loadCentre = centre;
                    _loadLocal = heel + Vector2.up * centre;
                    _loadLocalHeading = Mathf.DeltaAngle(heading, pallet.HeadingDegrees);
                    bed.ReleasePallet();
                    _load = pallet;
                    _lift = next;
                    PoseLoad();
                    pallet.SetSupport(LoadSupportKind.Forks);
                    EventBus.Publish(new LoadLifted(pallet.LiftableId, Def.Id));
                }
                return true;
            }
            return false;
        }

        private bool TryLowerOverVehicle(in ForkSpec spec, float next)
        {
            ReadPose(out Vector2 pos, out float heading);
            Vector2 at = ForkMath.ToWorld(pos, heading, _loadLocal);
            float bearing = heading + _loadLocalHeading;
            Vector2 tip = ForkMath.ToWorld(pos, heading, Def.ForkMountLocal + Vector2.up * spec.ForkLengthMeters);
            var all = ParkedVehicle.Placements;
            for (int i = 0; i < all.Count; i++)
            {
                var truck = all[i];
                if (truck == null || !truck.isActiveAndEnabled || truck.gameObject == gameObject ||
                    truck.gameObject.scene != gameObject.scene || truck.Vehicle.Mesh == null) continue;
                Vector2 min = truck.Vehicle.Mesh.ColliderMinMeters, max = truck.Vehicle.Mesh.ColliderMaxMeters;
                float yaw = truck.transform.eulerAngles.z;
                Vector2 origin = truck.transform.position;
                if (!ForkMath.FootprintsOverlap(at, bearing, _load.Shape.HalfExtents,
                    ForkMath.ToWorld(origin, yaw, (min + max) * 0.5f), yaw, (max - min) * 0.5f,
                    spec.SetDownClearanceMeters)) continue;

                RoadBed bed = truck.Bed;
                var slot = truck.Vehicle.PalletSlot;
                if (slot != null && slot.Rated && next > slot.Tip.z)
                {
                    _lift = next;
                    return true;
                }
                float relative = Mathf.DeltaAngle(yaw, bearing);
                float aligned = Mathf.Abs(relative) > 90 ? 180 : 0;
                if (bed == null || !bed.Ready || bed.Pallet != null || _load is not Pallet pallet ||
                    !slot.Fits(pallet) || _lift < slot.Tip.z ||
                    !slot.Aligned(ForkMath.ToLocal(origin, yaw, tip), heading - yaw, spec) ||
                    Mathf.Abs(Mathf.DeltaAngle(relative, aligned)) > spec.AlignToleranceDegrees ||
                    !ForkMath.InPockets(spec, slot.Tip.z - slot.Anchor.z, pallet.Shape))
                    Refuse(ForkRefusal.NoRoom, _load);
                else if (Mathf.Abs(_controller.SpeedMetersPerSecond) > spec.MaxEngageSpeedMetersPerSecond)
                    Refuse(ForkRefusal.TooFast, _load);
                else
                {
                    _load = null;
                    _lift = next;
                    bed.Attach(pallet, aligned);
                    truck.WritePose(default);
                    pallet.SetSupport(LoadSupportKind.VehicleBed);
                    EventBus.Publish(new LoadSetDown(pallet.LiftableId, Def.Id, pallet.Position));
                }
                return true;
            }
            return false;
        }
    }
}
