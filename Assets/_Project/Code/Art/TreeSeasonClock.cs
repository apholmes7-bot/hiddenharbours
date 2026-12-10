using System;
using HiddenHarbours.Core;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>Where a pass-6 tree is in its year, from the clock and the world seed alone.</b> The pure half of the
    /// season driver (<see cref="TreeSeasonBridge"/> is the half that publishes): the day of the game's year, the
    /// tree's own number <c>u</c> from the world seed and its placement, and the ramp table rows and turn that a
    /// <see cref="TreeSeasonSample"/> asks the shader for. Nothing here is saved (rule 5): reload a game and every
    /// tree is recomputed to the same state, since the inputs are <c>(worldSeed, gameTime, placement)</c>.
    ///
    /// <para>Engine-light: no UnityEngine, no allocation, deterministic.</para>
    /// </summary>
    public static class TreeSeasonClock
    {
        /// <summary>Seasons in the year, EarlySpring first: day 0 of the rig's year is EarlySpring's first day.</summary>
        public const int SeasonsPerYear = 4;

        /// <summary>The game year's length in days (four seasons of <paramref name="daysPerSeason"/>).</summary>
        public static int YearDays(int daysPerSeason) => SeasonsPerYear * Math.Max(1, daysPerSeason);

        /// <summary>
        /// The day of the game's year, fractions allowed: 0 is the first instant of EarlySpring. Day of season is
        /// 1-based as <see cref="IGameClock.DayOfSeason"/> reports it; <paramref name="dayFraction"/> is 0..1 through
        /// the day.
        /// </summary>
        public static double DayOfYear(Season season, int dayOfSeason, double dayFraction, int daysPerSeason)
        {
            int per = Math.Max(1, daysPerSeason);
            int day = Math.Min(Math.Max(dayOfSeason, 1), per) - 1;
            double f = dayFraction < 0 ? 0 : dayFraction >= 1 ? 0.999999 : dayFraction;
            return (int)season * per + day + f;
        }

        /// <summary>The day of the year the clock is on (with its fraction of the day).</summary>
        public static double DayOfYear(IGameClock clock, int daysPerSeason) =>
            DayOfYear(clock.Season, clock.DayOfSeason, clock.DayFraction, daysPerSeason);

        // FNV-1a, 64 bit: stable across runtimes and platforms (string.GetHashCode is not).
        private const ulong FnvOffset = 14695981039346656037UL;
        private const ulong FnvPrime = 1099511628211UL;
        private const double TwoPow53 = 9007199254740992.0;

        /// <summary>
        /// The tree's own number, 0 (inclusive) to 1 (exclusive), fixed for its life: a hash of the world seed and
        /// the tree's placement key (<see cref="PlacementKey(float, float)"/>, or a stable id a placement step wrote).
        /// The same inputs always give the same number; a new world seed gives a new hillside.
        /// </summary>
        public static double TreeNumber(int worldSeed, string placementKey)
        {
            ulong h = FnvOffset;
            unchecked
            {
                uint s = (uint)worldSeed;
                for (int i = 0; i < 4; i++) { h ^= (byte)(s >> (8 * i)); h *= FnvPrime; }
                string k = placementKey ?? string.Empty;
                for (int i = 0; i < k.Length; i++)
                {
                    char c = k[i];
                    h ^= (byte)c; h *= FnvPrime;
                    h ^= (byte)(c >> 8); h *= FnvPrime;
                }
                // a final avalanche so neighbouring keys do not land on neighbouring numbers
                h ^= h >> 33; h *= 0xff51afd7ed558ccdUL; h ^= h >> 33; h *= 0xc4ceb9fe1a85ec53UL; h ^= h >> 33;
            }
            return (h >> 11) / TwoPow53;
        }

        /// <summary>Pixels a metre (PPU, locked at 32): a placement key is the foot's position in whole pixels.</summary>
        public const int PlacementPixelsPerMetre = 32;

        /// <summary>
        /// A placement key from where the tree's foot stands, in whole pixels, so a tree that is not moved keeps its
        /// number and two trees never share one. Formatted with the invariant culture.
        /// </summary>
        public static string PlacementKey(float footX, float footY) =>
            string.Concat(
                Math.Round((double)footX * PlacementPixelsPerMetre).ToString("R", System.Globalization.CultureInfo.InvariantCulture),
                ",",
                Math.Round((double)footY * PlacementPixelsPerMetre).ToString("R", System.Globalization.CultureInfo.InvariantCulture));

        /// <summary>
        /// The ramp table row a state wears for a tree's peak variant: the extra row <c>state/N</c> (N = variant + 1)
        /// where the species has one for that state, otherwise the state's own row. -1 when the state has no row.
        /// Rows are counted from the TOP of the ramp table, as the rig writes it.
        /// </summary>
        public static int RampRow(string[] rampRows, string state, int peakVariant)
        {
            if (rampRows == null || string.IsNullOrEmpty(state)) return -1;
            int own = -1;
            for (int i = 0; i < rampRows.Length; i++)
                if (string.Equals(rampRows[i], state, StringComparison.Ordinal)) { own = i; break; }
            if (peakVariant <= 0) return own;
            string alt = state + "/" + (peakVariant + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
            for (int i = 0; i < rampRows.Length; i++)
                if (string.Equals(rampRows[i], alt, StringComparison.Ordinal)) return i;
            return own;
        }

        /// <summary>What the shader is told about one tree on one day.</summary>
        public readonly struct TreeLook
        {
            public readonly string Shape;
            public readonly int FromRow;
            public readonly int ToRow;
            public readonly float Turn;
            public readonly float WindShare;
            public readonly string State;

            public TreeLook(string shape, string state, int fromRow, int toRow, float turn, float windShare)
            {
                Shape = shape; State = state; FromRow = fromRow; ToRow = toRow; Turn = turn; WindShare = windShare;
            }
        }

        /// <summary>
        /// The look of one tree on a day of the game's year: the shape to draw, the two ramp rows and the turn
        /// between them, and the state's wind share. <paramref name="u"/> is <see cref="TreeNumber"/>.
        /// </summary>
        public static TreeLook LookAt(TreeSpeciesDef def, double dayOfYear, double u, int gameYearDays)
        {
            TreeSeasonSample s = def.SeasonAt(dayOfYear, u, gameYearDays);
            int v = def.PeakVariant(u);
            return new TreeLook(s.Shape, s.State, RampRow(def.RampRows, s.From, v), RampRow(def.RampRows, s.To, v),
                                (float)s.Turn, (float)s.WindShare);
        }
    }
}
