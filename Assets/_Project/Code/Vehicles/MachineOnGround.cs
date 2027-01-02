using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using HiddenHarbours.Core.Placing;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>
    /// One machine or trailer as it stands on the ground. What is hitched together is moved together, by the same way, so that
    /// nothing is uncoupled and no heading changes.
    /// </summary>
    internal sealed class MachineOnGround : IStandsOnGround
    {
        private const float StepMetres = 0.5f, FarthestMetres = 30f, RoomMetres = 0.3f, WayOutMetres = 3f;
        private const int Ways = 24;

        private readonly Component _who;
        private readonly Func<VehicleMeshDef> _mesh;
        private readonly Func<MachineOnGround> _pulledBy;      // null when it stands by itself
        private readonly Func<MachineOnGround> _pulls;
        private readonly Vector2[] _outline = new Vector2[VehicleFootprint.CornerCount];

        private static readonly Collider2D[] s_near = new Collider2D[32];
        private static readonly List<Vector2> s_others = new List<Vector2>();
        private static readonly List<Vector2> s_one = new List<Vector2>();

        internal MachineOnGround(Component who, Func<VehicleMeshDef> mesh, Func<MachineOnGround> pulledBy, Func<MachineOnGround> pulls)
        {
            _who = who;
            _mesh = mesh;
            _pulledBy = pulledBy;
            _pulls = pulls;
        }

        private Vector2 At => _who.transform.position;

        public bool TryOutline(List<Vector2> corners)
        {
            if (!Measure()) return false;
            foreach (Vector2 corner in _outline) corners.Add(corner + At);
            return true;
        }

        private bool Measure()
        {
            VehicleMeshDef mesh = _who != null ? _mesh() : null;
            if (mesh == null || !mesh.HasCollider) return false;
            VehicleFootprint.Write(mesh.ColliderMinMeters, mesh.ColliderMaxMeters, 0f, _who.transform.up, _outline);
            return true;
        }

        public bool StandOutside(Rect ground)
        {
            MachineOnGround first = _pulledBy?.Invoke();
            if (first != null && first != this) return first.StandOutside(ground);
            MachineOnGround second = _pulls?.Invoke();
            if (!Measure() || second != null && !second.Measure()) return false;

            Physics2D.SyncTransforms();
            s_others.Clear();
            for (int i = 0; i < GroundStanders.Count; i++)
            {
                IStandsOnGround other = GroundStanders.Get(i);
                if (ReferenceEquals(other, this) || ReferenceEquals(other, second)) continue;
                s_one.Clear();
                if (!other.TryOutline(s_one)) continue;
                while (s_one.Count < VehicleFootprint.CornerCount) s_one.Add(s_one[s_one.Count - 1]);
                s_others.AddRange(s_one);
            }

            ground = Rect.MinMaxRect(ground.xMin - RoomMetres, ground.yMin - RoomMetres, ground.xMax + RoomMetres, ground.yMax + RoomMetres);
            bool Good(Vector2 by) => StandsWell(by, ground, second) && (second == null || second.StandsWell(by, ground, this));
            for (float far = StepMetres; far <= FarthestMetres; far += StepMetres)
                for (int k = 0; k < Ways; k++)
                {
                    float angle = k * Mathf.PI * 2f / Ways;
                    Vector2 by = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * far, nose = _who.transform.up;
                    if (!Good(by)) continue;
                    // She must be able to drive away from there: ahead, or back when nothing hangs on her.
                    if (!WayOut(by, nose, Good) && (second != null || !WayOut(by, -nose, Good))) continue;
                    MoveBy(by);
                    second?.MoveBy(by);
                    Physics2D.SyncTransforms();
                    return true;
                }
            return false;
        }

        private static bool WayOut(Vector2 from, Vector2 way, Func<Vector2, bool> good)
        {
            for (float far = 1f; far <= WayOutMetres; far += 1f) if (!good(from + way * far)) return false;
            return true;
        }

        private bool StandsWell(Vector2 by, Rect ground, MachineOnGround with)
        {
            VehicleMeshDef mesh = _mesh();
            Vector2 at = At + by, nose = _who.transform.up;
            s_one.Clear();
            foreach (Vector2 corner in _outline) s_one.Add(corner + at);
            if (GroundStanders.Meets(ground, s_one)) return false;
            if (!VehicleGrounding.IsDryLandNow(at + nose * mesh.FrontAxleY) || !VehicleGrounding.IsDryLandNow(at + nose * mesh.RearAxleY)) return false;
            for (int first = 0; first < s_others.Count; first += VehicleFootprint.CornerCount)
                if (VehicleFootprint.Separation(_outline, at, s_others, first, VehicleFootprint.CornerCount, 0f, out _) < RoomMetres) return false;

            Vector2 low = mesh.ColliderMinMeters, high = mesh.ColliderMaxMeters;
            Vector2 middle = at + (Vector2)(_who.transform.rotation * ((low + high) * 0.5f));
            var solids = new ContactFilter2D { useTriggers = false };
            int found = Physics2D.OverlapBox(middle, high - low, _who.transform.eulerAngles.z, solids, s_near);
            for (int i = 0; i < found; i++)
            {
                Collider2D it = s_near[i];
                if (it.transform.IsChildOf(_who.transform) || with != null && it.transform.IsChildOf(with._who.transform)) continue;
                if (it.attachedRigidbody == null || it.attachedRigidbody.bodyType == RigidbodyType2D.Static) return false;
            }
            return true;
        }

        private void MoveBy(Vector2 by)
        {
            Transform its = _who.transform;
            its.position += (Vector3)by;
            if (!_who.TryGetComponent(out Rigidbody2D body)) return;
            body.position = its.position;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
        }
    }
}
