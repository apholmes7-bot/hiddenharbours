using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>A vehicle that can be told the ground she may not leave while the player drives her.</summary>
    public interface IRegionBoundVehicle
    {
        /// <summary>Keep her whole body inside, from now on.</summary>
        void KeepInside(Rect bounds);

        /// <summary>The player has left the wheel: she is let go once she has come to rest.</summary>
        void LetGo();
    }

    /// <summary>
    /// How far a driven vehicle may go in a region. A walker and a hull cross a shared edge (ADR 0057); no vehicle crossing is
    /// built, so for a vehicle every edge is shut, whoever lies beyond it.
    /// </summary>
    public static class RegionDriveBounds
    {
        /// <summary>
        /// The ground open to a vehicle, in the region's own metres: its rectangle, less the room the driver needs to step
        /// out on the inside. THE ONE PLACE a vehicle crossing opens an edge, when it is built: move that side of the
        /// rectangle out past the seam here and every holder follows. False for a region that is not on the map.
        /// </summary>
        public static bool TryGet(WorldFrame frame, string regionId, out Rect bounds)
        {
            bounds = default;
            if (frame == null || !frame.TryGet(regionId, out RegionFrame region)) return false;
            Rect r = region.LocalRect;
            float room = Mathf.Min(GameServices.VehicleRegionEdgeMetres, Mathf.Min(r.width, r.height) * 0.25f);
            bounds = Rect.MinMaxRect(r.xMin + room, r.yMin + room, r.xMax - room, r.yMax - room);
            return true;
        }
    }
}
