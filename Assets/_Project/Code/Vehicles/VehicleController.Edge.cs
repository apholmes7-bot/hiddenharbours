using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    // The region's edge (RegionDriveBounds): she slows for it as she does for the water, and no corner of her goes over it.
    public partial class VehicleController
    {
        private const float PutBackMetres = 0.5f;   // further out than one step can take her: she was put there, not driven
        private const float LookMetres = 2f;        // how finely the edge is searched for dry ground

        private Rect _bounds;
        private bool _bounded, _letGo;
        private string _comeInside;

        /// <summary>Is she being kept inside a region's edges?</summary>
        public bool IsKeptInside => _bounded;

        public void KeepInside(Rect bounds) { _bounds = bounds; _bounded = true; _letGo = false; }
        public void LetGo() => _letGo = true;

        /// <summary>She was put where a save had her: bring her in, once, if that is over an edge of <paramref name="regionId"/>.</summary>
        internal void ComeInside(string regionId) => _comeInside = regionId;

        private void ComeInsideOnce()
        {
            if (string.IsNullOrEmpty(_comeInside) || GameServices.WorldFrame == null) return;
            if (RegionDriveBounds.TryGet(GameServices.WorldFrame, _comeInside, out Rect bounds)) PutBack(bounds);
            _comeInside = null;
        }

        private float EdgeSpeed(float speed, in DriveEnvelope envelope)
        {
            if (_bounded && _letGo && speed == 0f) _bounded = false;
            if (!_bounded || _rb == null || !_rb.simulated) return speed;
            PutBack(_bounds, PutBackMetres);
            Vector2 nose = transform.up;
            float cap = VehicleEdgeHold.SpeedCap(VehicleEdgeHold.RootRoom(_vehicle.Mesh, nose, _bounds), _rb.position,
                speed < 0f ? -nose : nose, envelope.CeilingFor(speed), envelope.BrakingMetersPerSecondSquared, _vehicle.WallStopDegrees);
            return Mathf.Clamp(speed, -cap, cap);
        }

        // Where this step would leave her, turn included: any corner over a side moves her in by that much, no bounce, no spin.
        private void HoldInside(float deltaTime)
        {
            if (!_bounded || _rb == null || !_rb.simulated) return;
            Quaternion turn = Quaternion.Euler(0f, 0f, _rb.angularVelocity * deltaTime);
            Vector2 arm = _rb.worldCenterOfMass - _rb.position;
            Vector2 end = _rb.position + _rb.linearVelocity * deltaTime + arm - (Vector2)(turn * arm);
            Rect room = VehicleEdgeHold.RootRoom(_vehicle.Mesh, turn * transform.up, _bounds);
            Vector2 back = VehicleEdgeHold.Inside(room, end) - end;
            if (back.sqrMagnitude > 1e-10f) _rb.linearVelocity += back / deltaTime;
        }

        private void PutBack(Rect bounds, float beyond = 0f)
        {
            if (_rb == null && (_rb = GetComponent<Rigidbody2D>()) == null) return;
            Rect room = VehicleEdgeHold.RootRoom(_vehicle.Mesh, transform.up, bounds);
            Vector2 was = _rb.position, at = VehicleEdgeHold.Inside(room, was);
            if ((at - was).sqrMagnitude <= Mathf.Max(1e-8f, beyond * beyond)) return;
            at = DryAlong(room, was, at);
            _rb.position = at;
            transform.position = new Vector3(at.x, at.y, transform.position.z);
            _rb.linearVelocity = Vector2.zero;
            _rb.angularVelocity = 0f;
            _speed = 0f;
        }

        // The nearest place along the edge she came over where both her axles stand dry; the nearest place at all if none does.
        private Vector2 DryAlong(Rect room, Vector2 was, Vector2 at)
        {
            if (Kind == VehicleKind.AmphibiousVehicle || StandsDry(at)) return at;
            Vector2 along = Mathf.Abs(was.x - at.x) > Mathf.Abs(was.y - at.y) ? Vector2.up : Vector2.right;
            float reach = Mathf.Max(room.width, room.height);
            for (float d = LookMetres; d <= reach; d += LookMetres)
                foreach (int side in s_sides)
                {
                    Vector2 there = at + along * (d * side);
                    if (VehicleEdgeHold.Inside(room, there) == there && StandsDry(there)) return there;
                }
            return at;
        }

        private static readonly int[] s_sides = { 1, -1 };

        private bool StandsDry(Vector2 at)
        {
            VehicleMeshDef mesh = _vehicle.Mesh;
            if (mesh == null) return true;
            Vector2 nose = transform.up;
            return VehicleGrounding.IsDryLandNow(at + nose * mesh.FrontAxleY) && VehicleGrounding.IsDryLandNow(at + nose * mesh.RearAxleY);
        }
    }
}
