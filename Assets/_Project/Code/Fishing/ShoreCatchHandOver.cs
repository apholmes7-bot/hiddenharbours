using HiddenHarbours.Core;

namespace HiddenHarbours.Fishing
{
    /// <summary>
    /// <b>Who takes a shore catch, and where is he?</b> The one place a catch taken by hand on the shore
    /// (a dug clam, a picked mussel or oyster) reads the single local player from Core: his catch hands,
    /// his carrier (is a hand already full), the bucket he carries, and the region he is in.
    ///
    /// <para><b>Why one place.</b> These reads assume one player (docs/design/one-player-assumptions.md).
    /// <see cref="ClamDig"/> and <see cref="PickingBedSite"/> both call this helper instead of reading the
    /// services themselves, so when the acting player is passed in through Core, this file is the one to
    /// change.</para>
    ///
    /// <para>Each method reads its service and returns it as it is, with no caching and no fallback added.
    /// Each caller keeps its own fallback.</para>
    /// </summary>
    public static class ShoreCatchHandOver
    {
        /// <summary>His catch hands, if published. False (and null) in EditMode or a bare art scene.</summary>
        public static bool TryGetCatchHands(out ICatchHands hands)
        {
            hands = GameServices.CatchHands;
            return hands != null;
        }

        /// <summary>His carrier (the read side of his hands), if published.</summary>
        public static bool TryGetCarrier(out ICarrier carrier)
        {
            carrier = GameServices.Hands;
            return carrier != null;
        }

        /// <summary>The bucket he carries, or null where there is none.</summary>
        public static IHold CarriedHold() => GameServices.PlayerHold;

        /// <summary>The region he is in, or <paramref name="fallback"/> before any region has reported.</summary>
        public static string ActiveRegionOr(string fallback)
        {
            string current = GameServices.CurrentRegionId;
            return string.IsNullOrEmpty(current) ? fallback : current;
        }
    }
}
