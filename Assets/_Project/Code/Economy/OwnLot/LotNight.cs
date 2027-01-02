using System;

namespace HiddenHarbours.Economy.OwnLot
{
    /// <summary>
    /// What a night does to things left out, worked out from two moments and the weather. Nothing is ticked
    /// and nothing is rolled: ask at any time, in any order, and the answer is the same.
    /// </summary>
    public static class LotNight
    {
        public const long Hour = 3600, Day = 24 * Hour;

        /// <summary>Days counted from one waking to the next, so work done after midnight is still yesterday's.</summary>
        public static int DayAt(long now, int wakeHour)
        {
            long since = now - wakeHour * Hour;
            return (int)(since >= 0 ? since / Day : -((-since + Day - 1) / Day));
        }

        /// <summary>How dry something is that was hung then.</summary>
        public static int Dryness(long hung, long now, int wakeHour, Func<int, bool> foggy, int clear, int fog)
        {
            int dry = 0;
            for (int night = DayAt(hung, wakeHour); night < DayAt(now, wakeHour); night++) dry += foggy(night) ? fog : clear;
            return dry;
        }

        /// <summary>Nights a bed has grown: those after a day it was watered, and the foggy ones, which water it.</summary>
        public static int Grown(long sown, ulong wateredDays, long now, int wakeHour, Func<int, bool> foggy, int most)
        {
            int grown = 0;
            for (int night = DayAt(sown, wakeHour); night < DayAt(now, wakeHour) && grown < most; night++)
                if (foggy(night) || WateredOn(wateredDays, night - DayAt(sown, wakeHour))) grown++;
            return grown;
        }

        public static bool WateredOn(ulong days, int day) => day >= 0 && day < 64 && (days >> day & 1UL) != 0;

        /// <summary>One egg each morning since the nest was last emptied, until it is full.</summary>
        public static int Eggs(long emptied, long now, int wakeHour, int holds)
            => Math.Max(0, Math.Min(holds, DayAt(now, wakeHour) - DayAt(emptied, wakeHour)));
    }
}
