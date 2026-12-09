using System;
using System.Collections.Generic;

namespace HiddenHarbours.Art
{
    /// <summary>One state a tree species can be in, and what it draws (tree rig pass 6).</summary>
    [Serializable]
    public sealed class TreeStateRow
    {
        /// <summary>The state key: bare, bud, leafout, summer, flush, peak, fall.</summary>
        public string State;

        /// <summary>The baked shape the state draws: full, thin, fall or bare.</summary>
        public string Shape;

        /// <summary>The share of the species' sway the state keeps (bare 0.45 to full 1).</summary>
        public float WindShare = 1f;
    }

    /// <summary>One row of a species' year table: the first day of a state.</summary>
    [Serializable]
    public sealed class TreeYearRow
    {
        public string State;

        /// <summary>Day of the table's year (0 = the first day of EarlySpring).</summary>
        public float FirstDay;
    }

    /// <summary>What one tree is on one day. Pure output of <see cref="TreeSeasonMath.At"/>.</summary>
    public readonly struct TreeSeasonSample
    {
        /// <summary>The state the tree is in.</summary>
        public readonly string State;

        /// <summary>The shape (sheet) that state draws.</summary>
        public readonly string Shape;

        /// <summary>The ramp the tree is turning from (always <see cref="State"/>).</summary>
        public readonly string From;

        /// <summary>The ramp the tree is turning to; equal to <see cref="From"/> outside a turn.</summary>
        public readonly string To;

        /// <summary>0 to 1 of the way from <see cref="From"/> to <see cref="To"/>. A clump whose turn-order
        /// byte is at or under <c>Turn x 255</c> already wears <see cref="To"/>. 1 outside a turn.</summary>
        public readonly double Turn;

        /// <summary>The state's share of the species' sway.</summary>
        public readonly float WindShare;

        /// <summary>The tree's own day in the table's year, after its stagger.</summary>
        public readonly double Day;

        public TreeSeasonSample(string state, string shape, string from, string to, double turn, float windShare,
                                double day)
        {
            State = state; Shape = shape; From = from; To = to; Turn = turn; WindShare = windShare; Day = day;
        }
    }

    /// <summary>
    /// The season function of tree rig pass 6, in C#: the twin of <c>TreeRig6.seasonAt</c> and
    /// <c>TreeRig6.peakOf</c> (<c>docs/art/rigs/treeIsoRig6.js</c>). Pure: no clock, no random, no state, so a
    /// tree's look is recomputed from the day and its own number and never saved (rule 5).
    ///
    /// <para>A tree runs its species' table shifted by <c>(u - 0.5) x staggerDays</c>. Inside one shape a
    /// change of colour runs clump by clump over the <c>turnDays</c> that END on the next state's first day; a
    /// change of shape is a sheet swap on the day. Snow is not a state: it is weather, the cover number against
    /// the snow sheet, on any shape. The golden values in <c>TreePass6IntakeTests</c> come from the rig itself.</para>
    /// </summary>
    public static class TreeSeasonMath
    {
        /// <param name="year">The species' year table, in day order, first row on day 0.</param>
        /// <param name="states">The states the table names, with their shape and wind share.</param>
        /// <param name="turnDays">Days a colour turn inside one shape takes.</param>
        /// <param name="staggerDays">Days a hillside of one species spreads its year over.</param>
        /// <param name="tableYearDays">Days in the year the table is written in (the rig's is 112).</param>
        /// <param name="day">The game's day of the year, fractions allowed.</param>
        /// <param name="u">The tree's own number, 0 to 1, fixed for its life.</param>
        /// <param name="gameYearDays">Days in the game's year; 0 means the table's own.</param>
        public static TreeSeasonSample At(IReadOnlyList<TreeYearRow> year, IReadOnlyList<TreeStateRow> states,
                                          float turnDays, float staggerDays, int tableYearDays,
                                          double day, double u, int gameYearDays = 0)
        {
            if (year == null || year.Count == 0) throw new ArgumentException("The year table is empty.", nameof(year));
            if (tableYearDays <= 0) throw new ArgumentOutOfRangeException(nameof(tableYearDays));
            double gameDays = gameYearDays > 0 ? gameYearDays : tableYearDays;
            double k = gameDays / tableYearDays;
            double d = (((day - (u - 0.5) * staggerDays * k) % gameDays) + gameDays) % gameDays / k;

            int i = year.Count - 1;
            while (i > 0 && year[i].FirstDay > d) i--;
            string cur = year[i].State;
            TreeStateRow curRow = Find(states, cur);
            string to = cur;
            double turn = 1.0;
            if (i + 1 < year.Count)
            {
                TreeYearRow next = year[i + 1];
                double until = next.FirstDay - d;
                if (!string.Equals(next.State, cur, StringComparison.Ordinal) &&
                    string.Equals(Find(states, next.State).Shape, curRow.Shape, StringComparison.Ordinal) &&
                    until < turnDays)
                {
                    to = next.State;
                    turn = Math.Min(1.0, Math.Max(0.0, 1.0 - until / turnDays));
                }
            }
            return new TreeSeasonSample(cur, curRow.Shape, cur, to, turn, curRow.WindShare, d);
        }

        /// <summary>Which peak colour a tree wears: 0 is the plain state row, v of 1 or more the ramp row named
        /// <c>state/(v+1)</c>. <paramref name="multiplier"/> is the species' pick multiplier (the rig's 4.618).</summary>
        public static int PeakVariant(int peakVariants, double multiplier, double u)
        {
            if (peakVariants <= 1) return 0;
            double f = (((u * multiplier) % 1.0) + 1.0) % 1.0;
            return Math.Min(peakVariants - 1, (int)Math.Floor(f * peakVariants));
        }

        static TreeStateRow Find(IReadOnlyList<TreeStateRow> states, string state)
        {
            if (states != null)
                for (int i = 0; i < states.Count; i++)
                    if (states[i] != null && string.Equals(states[i].State, state, StringComparison.Ordinal))
                        return states[i];
            throw new ArgumentException($"The year table names state '{state}', which the species does not declare.");
        }
    }
}
