using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Vehicles
{
    /// <summary>
    /// The arithmetic of keeping a machine's whole body inside an upright rectangle: how fast she may still go toward a side,
    /// and where her root must be for no corner to stand over one. Pure.
    /// </summary>
    public static class VehicleEdgeHold
    {
        private static readonly Vector2[] s_outline = new Vector2[VehicleFootprint.CornerCount];

        /// <summary>Where her root may be, at this heading, with her solid box wholly inside.</summary>
        public static Rect RootRoom(VehicleMeshDef mesh, Vector2 nose, Rect bounds)
        {
            Vector2 low = Vector2.zero, high = Vector2.zero;
            if (mesh != null && mesh.HasCollider)
            {
                VehicleFootprint.Write(mesh.ColliderMinMeters, mesh.ColliderMaxMeters, 0f, nose, s_outline);
                low = high = s_outline[0];
                foreach (Vector2 corner in s_outline) { low = Vector2.Min(low, corner); high = Vector2.Max(high, corner); }
            }
            return Rect.MinMaxRect(bounds.xMin - low.x, bounds.yMin - low.y, bounds.xMax - high.x, bounds.yMax - high.y);
        }

        public static Vector2 Inside(Rect room, Vector2 at) =>
            new Vector2(Mathf.Clamp(at.x, room.xMin, room.xMax), Mathf.Clamp(at.y, room.yMin, room.yMax));

        /// <summary>
        /// The most she may be doing along <paramref name="way"/>: what she can still brake from before the side she heads for,
        /// or the share she keeps when she runs along it at a slant (<see cref="VehicleWallContact.SlideShare"/>).
        /// </summary>
        public static float SpeedCap(Rect room, Vector2 at, Vector2 way, float ceiling, float braking, float stopDegrees)
            => Mathf.Min(Toward(way.x > 0f ? room.xMax - at.x : at.x - room.xMin, Mathf.Abs(way.x), ceiling, braking, stopDegrees),
                         Toward(way.y > 0f ? room.yMax - at.y : at.y - room.yMin, Mathf.Abs(way.y), ceiling, braking, stopDegrees));

        private static float Toward(float clear, float into, float ceiling, float braking, float stopDegrees)
        {
            if (into < 1e-4f) return float.PositiveInfinity;
            return Mathf.Max(VehicleGrounding.MaxApproachSpeedMetersPerSecond(clear, braking) / into,
                             ceiling * VehicleWallContact.SlideShare(Mathf.Min(1f, into), stopDegrees));
        }
    }
}
