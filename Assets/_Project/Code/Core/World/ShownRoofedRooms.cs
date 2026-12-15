using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>The roofed rooms the cutaway is showing on this screen now.</b> A fact about the VIEW, not about a
    /// player: whoever opens a building's cutaway (World's <c>BuildingInterior</c>, when it reveals a storey)
    /// says so here, and says so again when it closes it or goes away. The lighting reads the list (Art's lamp
    /// shadows and the roof's sun block) without naming the World class (rule 4) and without asking which
    /// player is where.
    ///
    /// <para>Keyed by the room itself: showing a room twice keeps one entry, hiding a room that is not shown
    /// changes nothing. A room destroyed without hiding itself drops out on the next read. Not saved: it
    /// follows from the reveal, which follows from where people stand.</para>
    /// </summary>
    public static class ShownRoofedRooms
    {
        private static readonly List<IRoofedRoom> _rooms = new List<IRoofedRoom>(4);

        /// <summary>How many rooms are shown now (dead ones pruned first).</summary>
        public static int Count
        {
            get
            {
                Prune();
                return _rooms.Count;
            }
        }

        /// <summary>The i-th shown room (0 &lt;= i &lt; <see cref="Count"/>).</summary>
        public static IRoofedRoom Get(int i) => _rooms[i];

        /// <summary>The cutaway shows <paramref name="room"/> (true) or no longer does (false).</summary>
        public static void Set(IRoofedRoom room, bool shown)
        {
            if (room == null) return;
            int at = _rooms.IndexOf(room);
            if (shown && at < 0) _rooms.Add(room);
            else if (!shown && at >= 0) _rooms.RemoveAt(at);
        }

        /// <summary>Is the world point on the floor of any shown room (under a roof the cutaway has opened)?</summary>
        public static bool AnyCovers(Vector2 world)
        {
            Prune();
            for (int i = 0; i < _rooms.Count; i++)
                if (_rooms[i].Covers(world)) return true;
            return false;
        }

        /// <summary>Nothing shown (the services were torn down, a test).</summary>
        public static void Clear() => _rooms.Clear();

        private static void Prune()
        {
            for (int i = _rooms.Count - 1; i >= 0; i--)
                if (_rooms[i] is Object o && o == null) _rooms.RemoveAt(i);
        }
    }
}
