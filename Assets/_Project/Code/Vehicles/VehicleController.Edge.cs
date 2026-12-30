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
            if (_rb == null) _rb = GetComponent<Rigidbody2D>();
            if (!_bounded || _rb == null || !_rb.simulated) return speed;
            PutBack(_bounds, PutBackMetres);
            Vector2 nose = transform.up;
            float cap = VehicleEdgeHold.SpeedCap(VehicleEdgeHold.RootRoom(_vehicle.Mesh, nose, _bounds), _rb.position,
                speed < 0f ? -nose : nose, envelope.CeilingFor(speed), envelope.BrakingMetersPerSecondSquared, _vehicle.WallStopDegrees);
            return Mathf.Clamp(speed, speed < 0f ? -Mathf.Min(cap, TowedCap(in envelope)) : -cap, cap);
        }

        // Backing up, what she tows reaches the side first. Going ahead it follows her, and wherever it stands she may pull it in.
        private float TowedCap(in DriveEnvelope envelope)
        {
            VehicleMeshDef mesh = null;
            Transform towed = null;
            if (Ball != null && Ball.Trailer != null) { mesh = Ball.Trailer.Body; towed = Ball.Trailer.transform; }
            else if (Towed != null) { mesh = Towed.Mesh; towed = Towed.transform; }
            if (mesh == null) return float.PositiveInfinity;
            Rect room = VehicleEdgeHold.RootRoom(mesh, towed.up, _bounds);
            Vector2 at = towed.position, way = -towed.up;
            Vector2 past = at - VehicleEdgeHold.Inside(room, at);
            if (Vector2.Dot(past, way) > 1e-3f) return 0f;
            return VehicleEdgeHold.SpeedCap(room, at, way, envelope.CeilingFor(-1f), envelope.BrakingMetersPerSecondSquared, _vehicle.WallStopDegrees);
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

        // The nearest place along the edge she came over where both her axles stand dry and no building or vehicle stands; if there is none,
        // the nearest dry place; the nearest place at all if none is dry.
        private Vector2 DryAlong(Rect room, Vector2 was, Vector2 at)
        {
            FindOthers();
            bool Dry(Vector2 there) => Kind == VehicleKind.AmphibiousVehicle || StandsDry(there);
            if (Along(room, was, at, there => Dry(there) && StandsClear(there), out Vector2 clear)) return clear;
            return Along(room, was, at, Dry, out Vector2 dry) ? dry : at;
        }

        private static bool Along(Rect room, Vector2 was, Vector2 at, System.Func<Vector2, bool> good, out Vector2 found)
        {
            found = at;
            if (good(at)) return true;
            Vector2 along = Mathf.Abs(was.x - at.x) > Mathf.Abs(was.y - at.y) ? Vector2.up : Vector2.right;
            float reach = Mathf.Max(room.width, room.height);
            for (float d = LookMetres; d <= reach; d += LookMetres)
                foreach (int side in s_sides)
                {
                    Vector2 there = at + along * (d * side);
                    if (VehicleEdgeHold.Inside(room, there) != there || !good(there)) continue;
                    found = there;
                    return true;
                }
            return false;
        }

        // Nothing that stands still, a wall or a building, inside her solid box there.
        private bool StandsClear(Vector2 at)
        {
            VehicleMeshDef mesh = _vehicle.Mesh;
            if (mesh == null || !mesh.HasCollider) return true;
            Vector2 low = mesh.ColliderMinMeters, high = mesh.ColliderMaxMeters;
            Vector2 middle = at + (Vector2)(transform.rotation * ((low + high) * 0.5f));
            var filter = new ContactFilter2D { useTriggers = false };
            int found = Physics2D.OverlapBox(middle, high - low, transform.eulerAngles.z, filter, s_standing);
            for (int i = 0; i < found; i++)
            {
                Rigidbody2D body = s_standing[i].attachedRigidbody;
                if (body == null || (body != _rb && body.bodyType == RigidbodyType2D.Static)) return false;
            }
            VehicleFootprint.Write(mesh.ColliderMinMeters, mesh.ColliderMaxMeters, 0f, transform.up, s_outline);
            for (int first = 0; first < s_others.Count; first += VehicleFootprint.CornerCount)
                if (VehicleFootprint.Separation(s_outline, at, s_others, first, VehicleFootprint.CornerCount, 0f, out _) <= 0f) return false;
            return true;
        }

        // A vehicle is solid to walls and not to another vehicle, so physics cannot tell where the others stand: their own ground
        // outlines do. Asked once for a put-back, which is rare. What she tows comes with her and is not in her way.
        private void FindOthers()
        {
            s_others.Clear();
            foreach (ParkedVehicle other in FindObjectsByType<ParkedVehicle>(FindObjectsSortMode.None))
                if (other.gameObject != gameObject && other.Vehicle != null) AddOther(other.transform, other.Vehicle.Mesh);
            foreach (VehicleController other in FindObjectsByType<VehicleController>(FindObjectsSortMode.None))
                if (other != this && other.Vehicle != null && other.GetComponent<ParkedVehicle>() == null) AddOther(other.transform, other.Vehicle.Mesh);
            foreach (TowedBody other in FindObjectsByType<TowedBody>(FindObjectsSortMode.None))
                if (other != Towed) AddOther(other.transform, other.Mesh);
            foreach (BallTrailer other in FindObjectsByType<BallTrailer>(FindObjectsSortMode.None))
                if (Ball == null || other != Ball.Trailer) AddOther(other.transform, other.Body);
        }

        private static void AddOther(Transform where, VehicleMeshDef mesh)
        {
            if (mesh == null || !mesh.HasCollider) return;
            VehicleFootprint.Write(mesh.ColliderMinMeters, mesh.ColliderMaxMeters, 0f, where.up, s_outline);
            foreach (Vector2 corner in s_outline) s_others.Add(corner + (Vector2)where.position);
        }

        private static readonly Vector2[] s_outline = new Vector2[VehicleFootprint.CornerCount];
        private static readonly System.Collections.Generic.List<Vector2> s_others = new System.Collections.Generic.List<Vector2>();

        private static readonly Collider2D[] s_standing = new Collider2D[16];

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
