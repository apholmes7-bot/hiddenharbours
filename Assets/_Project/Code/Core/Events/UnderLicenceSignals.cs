namespace HiddenHarbours.Core
{
    /// <summary>
    /// A conversation asks for the holder's catch to be handed over (<see cref="UnderLicenceArrangementDef"/>):
    /// published by the World module's hand-over row with the container in the acting player's hands, answered
    /// on the same publish by the Economy module with <see cref="UnderLicenceHandOverReported"/>. The same
    /// request-and-report shape as <see cref="CounterSellRequested"/>, so neither module names the other.
    /// </summary>
    public readonly struct UnderLicenceHandOverRequested
    {
        /// <summary>The arrangement whose holder is taking his catch.</summary>
        public readonly string ArrangementId;

        /// <summary>The container in the acting player's hands (the bucket he carried to him), or null.</summary>
        public readonly IHold Carried;

        public UnderLicenceHandOverRequested(string arrangementId, IHold carried)
        {
            ArrangementId = arrangementId ?? "";
            Carried = carried;
        }
    }

    /// <summary>
    /// The facts of a hand-over, never words: what the holder paid and how many animals he took. The
    /// conversation speaks the holder's authored lines with these figures in them.
    /// </summary>
    public readonly struct UnderLicenceHandOverReported
    {
        /// <summary>The arrangement asked.</summary>
        public readonly string ArrangementId;

        /// <summary>Coin paid to the player.</summary>
        public readonly int Payout;

        /// <summary>How many animals the holder took. This, not the payout, says a hand-over happened.</summary>
        public readonly int Units;

        public UnderLicenceHandOverReported(string arrangementId, int payout, int units)
        {
            ArrangementId = arrangementId ?? "";
            Payout = payout;
            Units = units;
        }
    }
}
