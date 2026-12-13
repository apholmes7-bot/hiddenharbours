using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>A place that has music of its own</b> (the St Peters tavern's evening waltz). The building's own
    /// module says whether the music is on and whether the listener is inside; the Audio module plays it
    /// and never names the building's classes (rule 4). Nothing here is saved: it follows from the clock and
    /// from where the player stands.
    /// </summary>
    public interface IMusicVenue
    {
        /// <summary>The venue's stable Def id (for example <c>tavern.st_peters</c>); a music Def names the
        /// venue it plays in by this id.</summary>
        string VenueId { get; }

        /// <summary>True while the venue's music should be playing (the tavern: open and its lamps lit).</summary>
        bool MusicWanted { get; }

        /// <summary>True while the player is inside the room the music is played in (the barroom: inside
        /// the building and on its ground floor). Outside, or upstairs, the music is heard through the
        /// walls.</summary>
        bool ListenerInside { get; }

        /// <summary>Where the music comes from, in world metres.</summary>
        Vector2 Position { get; }
    }

    /// <summary>
    /// The venues present now: each registers while it is enabled (its region loaded) and unregisters when
    /// it goes. Read by the Audio module through <see cref="Find"/>.
    /// </summary>
    public static class MusicVenues
    {
        private static readonly List<IMusicVenue> Present = new List<IMusicVenue>();

        /// <summary>How many venues are registered.</summary>
        public static int Count => Present.Count;

        /// <summary>Adds a venue (once).</summary>
        public static void Register(IMusicVenue venue)
        {
            if (venue != null && !Present.Contains(venue)) Present.Add(venue);
        }

        /// <summary>Removes a venue.</summary>
        public static void Unregister(IMusicVenue venue)
        {
            if (venue != null) Present.Remove(venue);
        }

        /// <summary>The first registered venue with <paramref name="venueId"/>, or null. Allocation-free.</summary>
        public static IMusicVenue Find(string venueId)
        {
            if (string.IsNullOrEmpty(venueId)) return null;
            for (int i = 0; i < Present.Count; i++)
            {
                var v = Present[i];
                if (v is Object unityObject && unityObject == null) continue;   // destroyed without unregistering
                if (v != null && v.VenueId == venueId) return v;
            }
            return null;
        }

        /// <summary>Forgets every venue (service teardown, tests).</summary>
        public static void Clear() => Present.Clear();
    }
}
