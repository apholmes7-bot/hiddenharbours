namespace HiddenHarbours.Fishing
{
    /// <summary>
    /// <b>Where her pots are stacked</b> at any second of her day, read off the day's own plan: how many stand in
    /// the stack on her deck and how many in the stack on the wharf at her berth. A pot being worked (at her hauler,
    /// going over the side) is in neither; it is drawn on its own.
    ///
    /// <para>A closed day: every pot is ashore at her berth. Setting day: ashore until she casts off, then all aboard,
    /// and the deck stack loses one as each pot goes over. Any other open day: her pots are on the bottom and only
    /// the one she is working comes aboard, so both stacks are empty. Pure: the same day and second give the same
    /// counts, and nothing is saved.</para>
    /// </summary>
    public static class NpcPotStackCounts
    {
        /// <summary>Pots in the stack on her deck at <paramref name="totalSeconds"/>.</summary>
        public static int Aboard(NpcPotDay today, double totalSeconds)
        {
            if (today == null || !today.Fishing || !today.SettingDay || totalSeconds < today.DepartSeconds) return 0;
            int n = 0;
            for (int i = 0; i < today.PotCount; i++)
                if (totalSeconds < today.SetStart[i]) n++;
            return n;
        }

        /// <summary>Pots in the stack on the wharf at her berth at <paramref name="totalSeconds"/>.</summary>
        public static int Ashore(NpcPotDay today, double totalSeconds)
        {
            if (today == null) return 0;
            if (!today.Fishing) return today.PotCount;
            if (today.SettingDay && totalSeconds < today.DepartSeconds) return today.PotCount;
            return 0;
        }
    }
}
