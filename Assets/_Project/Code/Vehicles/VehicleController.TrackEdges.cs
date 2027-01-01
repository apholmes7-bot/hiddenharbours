using System;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>What touching a soft edge does to a machine.</summary>
    [Serializable]
    public struct TrackEdgeFeel
    {
        [Tooltip("Share of her speed lost straight on; less the flatter she meets it.")]
        [Range(0f, 1f)] public float Cost;
        [Tooltip("Share of the speed she met it with that she is nudged back at.")]
        [Range(0f, 1f)] public float Bounce;
        [Min(0f)] public float MostBounceMetresPerSecond;
        [Tooltip("How long the nudge and the turn along the edge last.")]
        [Min(0.02f)] public float Seconds;
        [Min(0f)] public float TurnDegreesPerSecond;
        [Tooltip("How near her middle line comes before she touches.")]
        [Min(0f)] public float RoomMetres;

        public static TrackEdgeFeel Default => new TrackEdgeFeel
        {
            Cost = 0.55f, Bounce = 0.4f, MostBounceMetresPerSecond = 2f, Seconds = 0.25f, TurnDegreesPerSecond = 260f, RoomMetres = 0.4f,
        };
    }

    /// <summary>Edges put up along a track while it is raced on. They stop nobody but the machine they are given to.</summary>
    public interface ITrackEdges
    {
        TrackEdgeFeel Feel { get; }
        /// <summary>Would this step touch an edge? <paramref name="back"/> points off it, to the side she is on;
        /// <paramref name="way"/> runs along it the way the track is ridden;
        /// <paramref name="deep"/> is how far past touching it the step would end, metres.</summary>
        bool Touches(Vector2 from, Vector2 to, float room, out Vector2 back, out Vector2 way, out float deep);
    }

    // The soft edges of a track being raced on. None (every machine outside a race) = nothing here runs.
    public partial class VehicleController
    {
        private const float HeadOn = 0.05f;     // nearer to square on than this, the track says which way is on
        private Vector2 _edgeBack, _edgeWay;
        private float _edgeFor, _edgeNudge;

        public ITrackEdges TrackEdges { get; set; }
        /// <summary>Times she has met an edge since she was built.</summary>
        public int EdgeTouches { get; private set; }

        /// <summary>Costs her speed, turns her along the edge and returns the nudge back off it, metres a second.</summary>
        private Vector2 StepTrackEdge(float deltaTime, ref float yaw, ref Vector2 travel)
        {
            if (TrackEdges == null || _vehicle.Mesh == null) { _edgeFor = 0f; return Vector2.zero; }
            TrackEdgeFeel feel = TrackEdges.Feel;
            VehicleMeshDef mesh = _vehicle.Mesh;
            Vector2 nose = transform.up, at = _rb != null ? _rb.position : (Vector2)transform.position;
            Vector2 lead = at + nose * (_speed < 0f ? mesh.RearAxleY : mesh.FrontAxleY);
            float room = Mathf.Max(feel.RoomMetres, mesh.TrackWidthMeters * 0.5f);
            // Her leading axle first; then her middle, which cuts the corner where an edge bends round towards her.
            MeetEdge(lead, room, feel, deltaTime, ref travel);
            MeetEdge(at, room, feel, deltaTime, ref travel);
            if (_edgeFor <= 0f) return Vector2.zero;
            Vector2 nudge = _edgeBack * Nudge(feel);
            _edgeFor -= deltaTime;
            float facing = Vector2.Dot(nose, _edgeBack);
            if (_speed >= 0f && facing < 0f)
            {
                Vector2 on = nose - _edgeBack * facing;
                if (on.sqrMagnitude < HeadOn * HeadOn) on = _edgeWay;
                float off = Vector2.SignedAngle(nose, on);
                yaw = Mathf.Clamp(off / deltaTime, -feel.TurnDegreesPerSecond, feel.TurnDegreesPerSecond);
            }
            return nudge;
        }

        private void MeetEdge(Vector2 from, float room, in TrackEdgeFeel feel, float deltaTime, ref Vector2 travel)
        {
            Vector2 going = travel * _speed;
            if (!TrackEdges.Touches(from, from + (going + _edgeBack * Nudge(feel)) * deltaTime, room, out Vector2 back, out Vector2 way, out float deep)) return;
            float into = -Vector2.Dot(going, back);
            if (into <= 0f) return;
            float share = into / Mathf.Max(Mathf.Abs(_speed), 1e-4f);
            if (_edgeFor <= 0f)
            {
                _edgeNudge = Mathf.Min(feel.MostBounceMetresPerSecond, into * feel.Bounce);
                _speed *= 1f - feel.Cost * share;
                EdgeTouches++;
            }
            // Pressed in deeper than a touch, she is eased back out.
            _edgeNudge = Mathf.Max(_edgeNudge, Mathf.Min(feel.MostBounceMetresPerSecond, deep / feel.Seconds));
            _edgeFor = feel.Seconds;
            _edgeBack = back;
            _edgeWay = way;
            Vector2 flat = travel - back * Vector2.Dot(travel, back);
            if (flat.sqrMagnitude > HeadOn * HeadOn) travel = flat.normalized;
            else _speed = 0f;
            _slideDegrees = 0f;
            if (InAir) _flightWay = travel;
        }

        private float Nudge(in TrackEdgeFeel feel) => _edgeFor > 0f ? _edgeNudge * Mathf.Clamp01(_edgeFor / feel.Seconds) : 0f;
    }
}
