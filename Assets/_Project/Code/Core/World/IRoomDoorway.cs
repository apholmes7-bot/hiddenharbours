using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>Where a roofed room's way in is</b>: the world point of its doorway, for anything that turns toward
    /// the door when someone comes through it. A room that has a doorway implements this beside
    /// <see cref="IRoofedRoom"/> (World's <c>BuildingInterior</c> does), so a reader asks for it without naming
    /// the World class (rule 4).
    /// </summary>
    public interface IRoomDoorway
    {
        /// <summary>The doorway's middle, in world space.</summary>
        Vector2 DoorWorld { get; }
    }
}
