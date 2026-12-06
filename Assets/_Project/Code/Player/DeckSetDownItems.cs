using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// The two reads every carriable that can stand on a deck makes the same way (<see cref="IDeckSetDownItem"/>):
    /// "is the deck I was set down on still alive" and "where am I, for interact reach".
    /// </summary>
    public static class DeckSetDownItems
    {
        /// <summary>The deck, or null when it is null or a destroyed component (an interface reference does not
        /// carry <see cref="Object"/>'s null overload, so the destroyed check is spelled here once).</summary>
        public static IDeckSetDown Live(IDeckSetDown deck)
            => deck == null || (deck is Object o && o == null) ? null : deck;

        /// <summary>
        /// The interact position of a thing that may be standing on a deck: on a deck, its LEVEL point (the
        /// deck spot without the hull's rock and heave), which is the frame the deck walk stands the player's
        /// root in, so reach compares like with like; otherwise where its transform is.
        /// </summary>
        public static Vector2 WorldPosition(IDeckSetDown deck, ICarriable self, Transform transform)
        {
            IDeckSetDown live = Live(deck);
            if (live != null && live.TryGetLevelPoint(self, out Vector2 level)) return level;
            return transform.position;
        }
    }
}
