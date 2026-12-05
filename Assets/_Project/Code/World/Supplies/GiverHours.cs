using System.Collections.Generic;
using System.Text;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>When a giver is at home, read from their routine</b> (owner 2026-12-03: asked away from home, a
    /// villager says they have something at home for him and when to come). Pure arithmetic over a day's
    /// blocks, so the words are always the routine's: change the routine and the line changes with it.
    ///
    /// <para>A block runs from its StartHour to the next block's (the last wraps midnight), the way
    /// <see cref="RoutineEntry"/> is authored. The few minutes of walking and jitter after a StartHour are
    /// not something the player can catch out, so they are not counted.</para>
    /// </summary>
    public static class GiverHours
    {
        /// <summary>The token an away line carries where the hours go.</summary>
        public const string WhenToken = "{when}";

        /// <summary>A span of the day, From to To in hours; To below From runs past midnight. AllDay when every
        /// block of the day is in the set.</summary>
        public readonly struct Window
        {
            public readonly float From, To;
            public readonly bool AllDay;
            public Window(float from, float to, bool allDay = false) { From = from; To = to; AllDay = allDay; }
            public bool Contains(float hour)
            {
                if (AllDay) return true;
                return From < To ? hour >= From && hour < To : hour >= From || hour < To;
            }
        }

        /// <summary>The blocks the routine lives on <paramref name="weekday"/>: that day's own, or the ordinary day.</summary>
        public static RoutineEntry[] DayOf(RoutineDef routine, Weekday weekday)
        {
            if (routine == null) return System.Array.Empty<RoutineEntry>();
            if (routine.WeeklyDays != null)
                for (int i = 0; i < routine.WeeklyDays.Length; i++)
                    if (routine.WeeklyDays[i].Weekday == weekday && routine.WeeklyDays[i].Entries != null &&
                        routine.WeeklyDays[i].Entries.Length > 0)
                        return routine.WeeklyDays[i].Entries;
            return routine.Entries ?? System.Array.Empty<RoutineEntry>();
        }

        static bool In(string[] stations, string id)
        {
            if (stations == null || string.IsNullOrEmpty(id)) return false;
            for (int i = 0; i < stations.Length; i++)
                if (string.Equals(stations[i], id, System.StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>True when the block in force at <paramref name="hour"/> is at one of <paramref name="stations"/>.</summary>
        public static bool IsAt(RoutineEntry[] entries, float hour, string[] stations)
        {
            if (entries == null || entries.Length == 0) return false;
            return In(stations, entries[KeeperDay.BlockAt(entries, Mathf.Repeat(hour, RoutineSchedule.HoursPerDay))].StationId);
        }

        /// <summary>The spans of the day the blocks keep them at one of <paramref name="stations"/>, neighbouring
        /// blocks joined (a run through midnight is one span), earliest start first.</summary>
        public static List<Window> WindowsAt(RoutineEntry[] entries, string[] stations)
        {
            var found = new List<Window>();
            if (entries == null || entries.Length == 0) return found;
            int n = entries.Length;
            var inSet = new bool[n];
            int count = 0;
            for (int i = 0; i < n; i++) if (inSet[i] = In(stations, entries[i].StationId)) count++;
            if (count == 0) return found;
            if (count == n) { found.Add(new Window(entries[0].StartHour, entries[0].StartHour, allDay: true)); return found; }

            for (int i = 0; i < n; i++)
            {
                if (!inSet[i] || inSet[(i + n - 1) % n]) continue;   // not the start of a run
                int j = i;
                while (inSet[(j + 1) % n]) j = (j + 1) % n;
                found.Add(new Window(entries[i].StartHour, entries[(j + 1) % n].StartHour));
            }
            found.Sort((a, b) => a.From.CompareTo(b.From));
            return found;
        }

        // ---- the words -----------------------------------------------------------------------------

        static readonly string[] Numbers =
            { "twelve", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven" };

        /// <summary>Day parts by the hour they begin: before five is still night, then morning, afternoon, evening.</summary>
        const float MorningFrom = 5f, AfternoonFrom = 12f, EveningFrom = 17f, NightFrom = 21f;
        const float Noon = 12f;
        const int QuartersPerHour = 4;

        static string PartOf(float hour)
        {
            if (hour < MorningFrom || hour >= NightFrom) return "at night";
            if (hour < AfternoonFrom) return "in the morning";
            if (hour < EveningFrom) return "in the afternoon";
            return "in the evening";
        }

        /// <summary>The clock words for an hour, to the nearest quarter: "seven", "half past eight", "noon".</summary>
        public static string ClockWords(float hour)
        {
            float q = Mathf.Round(Mathf.Repeat(hour, RoutineSchedule.HoursPerDay) * QuartersPerHour) / QuartersPerHour;
            int whole = Mathf.FloorToInt(q);
            int quarter = Mathf.RoundToInt((q - whole) * QuartersPerHour);
            if (quarter == 0)
            {
                if (whole % 24 == 0) return "midnight";
                if (whole == (int)Noon) return "noon";
                return Numbers[whole % 12];
            }
            if (quarter == 1) return "quarter past " + Numbers[whole % 12];
            if (quarter == 2) return "half past " + Numbers[whole % 12];
            return "quarter to " + Numbers[(whole + 1) % 12];
        }

        static bool StandsAlone(string words) => words == "noon" || words == "midnight";

        /// <summary>One span in words: "from seven till half past eight in the morning".</summary>
        public static string Phrase(Window w)
        {
            if (w.AllDay) return "any time of the day";
            string from = ClockWords(w.From), to = ClockWords(w.To);
            // The end is named in the part of the day it closes, so five o'clock ends an afternoon.
            float lastMinute = Mathf.Repeat(w.To - 1f / 60f, RoutineSchedule.HoursPerDay);
            string fromPart = PartOf(w.From), toPart = PartOf(lastMinute);
            if (fromPart == toPart && !StandsAlone(from) && !StandsAlone(to))
                return "from " + from + " till " + to + " " + toPart;
            return "from " + from + (StandsAlone(from) ? "" : " " + fromPart) +
                   " till " + to + (StandsAlone(to) ? "" : " " + toPart);
        }

        /// <summary>Every span in words, joined with "or". Empty when there are none.</summary>
        public static string Phrase(IReadOnlyList<Window> windows)
        {
            if (windows == null || windows.Count == 0) return string.Empty;
            var text = new StringBuilder();
            for (int i = 0; i < windows.Count; i++)
            {
                if (i > 0) text.Append(", or ");
                text.Append(Phrase(windows[i]));
            }
            return text.ToString();
        }
    }
}
