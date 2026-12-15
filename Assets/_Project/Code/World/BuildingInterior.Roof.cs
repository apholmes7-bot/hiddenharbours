using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.World
{
    /// <summary>The building as the lighting sees it while its cutaway is open: the floor its roof covers and
    /// the sheet the cutaway shows (Core's <see cref="IRoofedRoom"/>). The reveal announces it in
    /// <see cref="ShownRoofedRooms"/> when it opens and withdraws it when it closes.</summary>
    public sealed partial class BuildingInterior : IRoofedRoom, IRoomDoorway
    {
        /// <summary>On the floor of the storey shown now (the walls themselves included: a wall lamp's shadow
        /// rule must hold for someone standing against the wall).</summary>
        public bool Covers(Vector2 world) => FootprintFor(Level).Contains(world, 0f);

        /// <summary>The shown storey's room picture: the upper one while the upper storey is shown, else the
        /// ground one. Null on a mesh dwelling, which draws no room sheet.</summary>
        public SpriteRenderer ShownRoomSheet => Level > 0 && _upperRoom != null ? _upperRoom : _room;
    }
}
