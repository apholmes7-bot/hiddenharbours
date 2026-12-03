namespace HiddenHarbours.CoopSpike
{
    /// <summary>
    /// One replica lifetime's starting-place decision. Transport delay is not a placement input:
    /// a live owner waits for a valid host assignment, then takes it once. Loss of the session,
    /// replica or ownership ends this attempt; a replacement replica needs a new attempt.
    /// </summary>
    public sealed class CoopStartingPlace
    {
        public int Slot { get; private set; } = CoopSlots.None;
        public bool Finished { get; private set; }

        public bool TryTake(bool available, int assignedSlot, int capacity)
        {
            if (Finished) return false;
            if (!available)
            {
                Finished = true;
                return false;
            }
            if (assignedSlot < 0 || assignedSlot >= capacity) return false;
            Slot = assignedSlot;
            Finished = true;
            return true;
        }
    }
}
