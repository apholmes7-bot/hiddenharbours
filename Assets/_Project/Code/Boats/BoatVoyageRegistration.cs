using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// <b>Registers the live voyage catalog with Core</b> (deckhand slice S2), so the crew roster stops
    /// answering "unknown hull" for the boats the game has met. One <see cref="BoatVoyageCatalog"/> is
    /// built from <see cref="BoatVoyageLibrary"/> and set as both <see cref="GameServices.Voyages"/> and
    /// <see cref="GameServices.BoatOwnerHulls"/>; <see cref="OwnedFleet"/> feeds it the player's hulls and
    /// each <see cref="MooredBoat"/> its owner as it wakes.
    ///
    /// <para><b>Respects a registration it did not make.</b> When a test (or a later composition root) has
    /// set its own <see cref="GameServices.Voyages"/>, nothing here replaces it and the calls return
    /// false. After <see cref="GameServices.Reset"/> the next call installs a fresh catalog.</para>
    /// </summary>
    public static class BoatVoyageRegistration
    {
        private static BoatVoyageCatalog _live;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _live = null;

        /// <summary>The catalog registered with Core, installing it from the shipped library when Core reads
        /// the empty catalog. Null when another catalog is registered.</summary>
        public static BoatVoyageCatalog Live => Ensure(null);

        /// <summary>As <see cref="Live"/>, but a first install uses <paramref name="library"/> (a test's)
        /// instead of the shipped asset.</summary>
        public static BoatVoyageCatalog Ensure(BoatVoyageLibrary library)
        {
            IVoyageCatalog current = GameServices.Voyages;
            if (_live != null && ReferenceEquals(current, _live))
            {
                if (!ReferenceEquals(GameServices.BoatOwnerHulls, _live)) GameServices.BoatOwnerHulls = _live;
                return _live;
            }
            if (!ReferenceEquals(current, EmptyVoyageCatalog.Instance)) return null;
            BoatVoyageLibrary source = library != null ? library : BoatVoyageLibrary.Load();
            _live = new BoatVoyageCatalog(null, source != null ? source.Voyages : null);
            GameServices.Voyages = _live;
            GameServices.BoatOwnerHulls = _live;
            return _live;
        }

        /// <summary>Join this hull to the live catalog. False when it has no voyage record or another
        /// catalog is registered.</summary>
        public static bool RegisterHull(BoatHullDef hull)
        {
            BoatVoyageCatalog live = Live;
            return live != null && live.AddHull(hull);
        }

        /// <summary>Record this owner's boat in the live catalog. False when the owner has no boat, the
        /// boat has no voyage record, or another catalog is registered.</summary>
        public static bool RegisterOwner(BoatOwnerDef owner)
        {
            BoatVoyageCatalog live = Live;
            return live != null && live.AddOwner(owner);
        }
    }
}
