namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>Whose the rope button is.</b> Ashore it holds or drops the painter, aboard it drops or weighs the anchor;
    /// beside a cleat with one of her dock lines to throw or let go, it is that line's. Claimed by where the player
    /// stands and never by the press, as <see cref="CastActionClaim"/> is, so the order of components says nothing.
    /// </summary>
    public static class RopeActionClaim
    {
        public static bool IsClaimed { get; set; }
        public static void Reset() => IsClaimed = false;
    }
}
