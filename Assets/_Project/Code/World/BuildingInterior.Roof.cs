using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.World
{
    /// <summary>The building as the lighting sees it while it holds the player: the floor its roof covers and
    /// the sheet the cutaway shows (Core's <see cref="IRoofedRoom"/>, read through <see cref="PlayerStorey.Room"/>).</summary>
    public sealed partial class BuildingInterior : IRoofedRoom
    {
        /// <summary>On the floor of the storey he is on (the walls themselves included: a wall lamp's shadow
        /// rule must hold for someone standing against the wall).</summary>
        public bool Covers(Vector2 world) => FootprintFor(Level).Contains(world, 0f);

        /// <summary>The shown storey's room picture: the upper one while he is upstairs, else the ground one.
        /// Null on a mesh dwelling, which draws no room sheet.</summary>
        public SpriteRenderer ShownRoomSheet => Level > 0 && _upperRoom != null ? _upperRoom : _room;
    }
}
