using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>A building's front door began to open, or came to rest shut.</b> Raised once at each edge by the door that
    /// swung (World's <c>DoorLeaf</c>), never per frame, so whatever wants to hear a door (a latch, the hinges, the
    /// room's sound coming through) can listen without naming the World class (rule 4). Nothing listens yet.
    ///
    /// <para>Presentation only: the door's state follows from who is standing at it and is never saved (rule 5).</para>
    /// </summary>
    public readonly struct DoorLeafSwung
    {
        /// <summary>The building the door belongs to: its stable content id (a tavern's <c>tavern.snake_case</c>).</summary>
        public readonly string BuildingId;

        /// <summary>The doorway's middle, in world space.</summary>
        public readonly Vector2 Position;

        /// <summary>True as the door starts to open; false the moment it is shut again.</summary>
        public readonly bool Opened;

        public DoorLeafSwung(string buildingId, Vector2 position, bool opened)
        {
            BuildingId = buildingId;
            Position = position;
            Opened = opened;
        }
    }
}
