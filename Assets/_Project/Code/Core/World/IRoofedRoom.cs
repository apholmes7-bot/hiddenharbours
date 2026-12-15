using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>The roofed room the player stands in</b>, as the lighting sees it: which ground its roof covers and
    /// which sheet draws its floor and far walls while the cutaway shows it. The building that holds the player
    /// is reported to <see cref="PlayerStorey"/> (World's <c>BuildingInterior</c> implements this), and Art reads
    /// it there through <see cref="PlayerStorey.Room"/> without naming the World class (rule 4).
    ///
    /// <para>Two readers, one sentence each: a lamp outside the walls throws no shadow of a caster on this floor
    /// (<c>LampShadowSystem</c>), and the sun's shade does not fall on this sheet (<c>RoomRoofShade</c>), because
    /// the roof is over it even while the cutaway hides the roof.</para>
    /// </summary>
    public interface IRoofedRoom
    {
        /// <summary>Is this world point on the floor of the storey shown now (under the roof)?</summary>
        bool Covers(Vector2 world);

        /// <summary>The sheet that draws the shown storey's floor and far walls (null when none is shown).</summary>
        SpriteRenderer ShownRoomSheet { get; }
    }
}
