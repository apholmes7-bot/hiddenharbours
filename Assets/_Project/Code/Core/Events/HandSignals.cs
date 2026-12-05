namespace HiddenHarbours.Core
{
    /// <summary>
    /// Raised by <see cref="ICrewAboard.SignOn"/> when someone signs on to a skipper's boat (deckhand
    /// slice S2). The ride, the deck work and the sign-on talk listen; none of them references another.
    /// <see cref="SkipperId"/> is the boat owner's id (<c>owner.*</c>), the key every hand signal uses.
    /// </summary>
    public readonly struct HandSignedOn
    {
        public readonly string SkipperId;
        public readonly string HullId;
        public readonly string MemberId;
        public readonly string RoleId;
        public readonly bool IsPlayer;

        public HandSignedOn(string skipperId, string hullId, string memberId, string roleId, bool isPlayer)
        {
            SkipperId = skipperId; HullId = hullId; MemberId = memberId; RoleId = roleId; IsPlayer = isPlayer;
        }
    }

    /// <summary>
    /// Raised when a hand is paid for a day's work at the landing (deckhand slice S2 declares it; the pay
    /// slice raises it after the cash has moved). <see cref="LandedValue"/> is the day's landed value,
    /// <see cref="SharePercent"/> the hand's share of it (from <see cref="HandShareDef.ShareFor"/>), and
    /// <see cref="Amount"/> what was paid, already rounded by the payer. Money is whole units, as
    /// everywhere in the economy.
    /// </summary>
    public readonly struct HandDayPaid
    {
        public readonly string SkipperId;
        public readonly string MemberId;
        public readonly int LandedValue;
        public readonly float SharePercent;
        public readonly int Amount;

        public HandDayPaid(string skipperId, string memberId, int landedValue, float sharePercent, int amount)
        {
            SkipperId = skipperId; MemberId = memberId; LandedValue = landedValue;
            SharePercent = sharePercent; Amount = amount;
        }
    }

    /// <summary>
    /// Raised when a hand who was expected was not aboard by the muster deadline
    /// (<see cref="HandShareDef.MusterDeadlineHour"/>) and the boat went without him (deckhand slice S2
    /// declares it; the sign-on slice raises it). The day is named the way <see cref="DayStarted"/> names it.
    /// </summary>
    public readonly struct HandMissedMuster
    {
        public readonly string SkipperId;
        public readonly string MemberId;
        public readonly int DayOfSeason;
        public readonly Season Season;
        public readonly int Year;

        public HandMissedMuster(string skipperId, string memberId, int dayOfSeason, Season season, int year)
        {
            SkipperId = skipperId; MemberId = memberId; DayOfSeason = dayOfSeason; Season = season; Year = year;
        }
    }
}
