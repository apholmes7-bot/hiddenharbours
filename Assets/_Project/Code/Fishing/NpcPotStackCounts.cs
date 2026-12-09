using UnityEngine;

namespace HiddenHarbours.Fishing
{
    /// <summary>
    /// <b>Where her pots are stacked</b> at any second of her day, read off the day's own plan: how many stand in
    /// the stack on her deck and how many in the stack on the wharf at her berth. A pot being worked (at her hauler,
    /// going over the side) is in neither; it is drawn on its own.
    ///
    /// <para>A closed day: her whole string is ashore at her berth. Setting day: ashore until a trip leaves, when
    /// that trip's load goes aboard, and the deck stack loses one as each pot goes over; a string her deck cannot
    /// carry at once goes out in several trips, so the wharf stack shrinks trip by trip. Any other open day: her
    /// pots are on the bottom and only the one she is working comes aboard, so both stacks are empty. Pure: the same
    /// day and second give the same counts, and nothing is saved.</para>
    /// </summary>
    public static class NpcPotStackCounts
    {
        /// <summary>Pots in the stack on her deck at <paramref name="totalSeconds"/>.</summary>
        public static int Aboard(NpcPotDay today, double totalSeconds)
        {
            int trip = TripUnderWay(today, totalSeconds, out int first);
            if (trip < 0) return 0;
            int n = 0;
            for (int j = first; j < first + today.TripLoad[trip]; j++)
                if (totalSeconds < today.StringSetStart[j]) n++;
            return n;
        }

        /// <summary>Pots in the stack on the wharf at her berth at <paramref name="totalSeconds"/>.</summary>
        public static int Ashore(NpcPotDay today, double totalSeconds)
        {
            if (today == null) return 0;
            if (!today.Fishing) return today.StringPots;
            if (!today.SettingDay) return 0;
            int left = today.StringPots;
            for (int k = 0; k < today.TripDepartSeconds.Length && k < today.TripLoad.Length; k++)
                if (totalSeconds >= today.TripDepartSeconds[k]) left -= today.TripLoad[k];
            return Mathf.Max(0, left);
        }

        /// <summary>The setting-day trip whose load is aboard at <paramref name="totalSeconds"/> (-1 for none), and
        /// the string index of its first pot.</summary>
        public static int TripUnderWay(NpcPotDay today, double totalSeconds, out int firstPot)
        {
            firstPot = 0;
            if (today == null || !today.Fishing || !today.SettingDay || today.TripDepartSeconds.Length == 0) return -1;
            int trip = -1, first = 0;
            for (int k = 0; k < today.TripDepartSeconds.Length; k++)
            {
                if (totalSeconds < today.TripDepartSeconds[k]) break;
                if (k > 0) first += today.TripLoad[k - 1];
                trip = k;
            }
            if (trip < 0 || first + today.TripLoad[trip] > today.StringSetStart.Length) return -1;
            firstPot = first;
            return trip;
        }
    }
}