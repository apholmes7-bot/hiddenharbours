using HiddenHarbours.Core;

namespace HiddenHarbours.UI
{
    /// <summary>
    /// The single home for every user-facing string the HUD shows. There is no runtime
    /// localization system wired yet (that is a cross-cutting, lead-architect call — see the M1
    /// DoD "all player-facing strings go through localization tables"). Centralising the strings
    /// here is the seam: when a loc system lands, these accessors route to the loc tables instead
    /// of returning literals, and no call site changes. Flagged as a known DoD gap in the PR.
    ///
    /// Kept allocation-free: returns interned literals / cached constants, never builds strings.
    /// </summary>
    public static class HudStrings
    {
        // Glyphs (shape-based redundant coding, never colour alone — accessibility §8).
        public const string TideRisingArrow  = "▲"; // ▲ filled up-triangle
        public const string TideFallingArrow = "▼"; // ▼ filled down-triangle
        public const string TurnGlyph        = "⤴"; // ⤴ "turns in" marker
        // ⚠ ONE spelling of the coin, and it is Core's. The notebook shows a balance too now (the
        // 2026-08-22 diegetic ruling put the money there), and World cannot reference UI — so the glyph
        // and the grouping live in MoneyFormat where both modules reach them. Still a const: it inlines,
        // so nothing here got slower for being shared.
        public const string Currency         = MoneyFormat.Currency;

        // Wind-strength barbs — LENGTH encodes strength (colourblind-safe), pairing the kt/Beaufort
        // numbers with a glanceable shape. Marine convention: a full barb ≈ 10 kt, a half ≈ 5 kt.
        public const string WindBarbFull     = "▮"; // ▮ full barb ≈ 10 kt
        public const string WindBarbHalf     = "▪"; // ▪ half barb ≈ 5 kt
        public const string WindCalm         = "○"; // ○ calm (met ring)

        // Placeholders shown before services are ready / when a value is unknown.
        /// <summary>
        /// ⭐ Shown at the wheel while a kingpin is in the fifth wheel's slot.
        ///
        /// <para><b>It names the verb the player is about to be offered</b>, word for word —
        /// <c>VehicleHitch.VerbLabel</c> reads "Couple the trailer" while a pin is captured, and
        /// "Pull the release" only once she is already on. A line at the wheel that said "pull
        /// the release" would send him out to look for a verb that is not there until AFTER he
        /// has done the thing it was telling him to do.</para>
        /// </summary>
        public const string TrailerCaptured = "Pin's in the slot — get out and couple her";

        /// <summary>A control hint, not an unearned instrument readout.</summary>
        public const string FishingAtHelm = "No fishing at the helm — " + KeyNames.Interact + " to the deck.";
        public const string PadFishingAtHelm = "No fishing at the helm — " + KeyNames.PadConfirm + " to the deck.";

        public const string Unknown   = "--";
        public const string Booting   = "";   // empty = HUD shows nothing until services are up

        // Static labels.
        public const string MoneyPrefix = Currency;

        /// <summary>Word for a sea state (redundant text alongside the icon/number).</summary>
        public static string SeaState(SeaState state) => state switch
        {
            Core.SeaState.Glass    => "Glass",
            Core.SeaState.Calm     => "Calm",
            Core.SeaState.Light    => "Light",
            Core.SeaState.Moderate => "Moderate",
            Core.SeaState.Lively   => "Lively",
            Core.SeaState.Rough    => "Rough",
            Core.SeaState.Gale     => "Gale",
            Core.SeaState.Storm    => "Storm",
            _ => Unknown
        };

        /// <summary>Short season label for the clock readout.</summary>
        public static string Season(Season season) => season switch
        {
            Core.Season.EarlySpring => "Early Spring",
            Core.Season.HighSummer  => "High Summer",
            Core.Season.TheTurn     => "The Turn",
            Core.Season.HardWinter  => "Hard Winter",
            _ => Unknown
        };

        /// <summary>Tide arrow glyph for a rising/falling state.</summary>
        public static string TideArrow(bool rising) => rising ? TideRisingArrow : TideFallingArrow;

        // ---- the tide table (VS-06) ---------------------------------------------------------
        // The almanac page's words, on the same loc seam as everything above. The ones that take an
        // argument DO allocate; the page is built once on open (time is frozen while it is read), so
        // none of them are ever called per frame.

        /// <summary>The mark for where "now" falls among the day's turns — a pencil line on the page.</summary>
        public const string TideTableNowMarker = "◀ now";

        public const string TideTableTitle        = "Tide table";
        public const string TideTableNowLabel     = "Now";
        public const string TideTableClose        = "Close";
        // Names TidePanelInput's key. It said N until now, which has been the notebook's key since
        // 2026-08-20 (the table moved to Tab that day and this line was left behind). Pinned to the
        // shipped binding by TidePanelKeyTests, so a rebind cannot leave it stale again unnoticed.
        public const string TideTableCloseHint    = KeyNames.Back + " or " + KeyNames.TideTable + KeyNames.Says + "close. Time is stopped.";
        public const string PadTideTableCloseHint = KeyNames.PadBack + KeyNames.Says + "close. Time is stopped.";
        public const string TideTableNoTurnsToday = "(no turn this day)";
        public const string TideTableNoTurn       = "No turn found within a tidal period.";
        public const string TideTableUnavailable  = "No tide to read here yet.";

        /// <summary>"High water" / "Low water", with the shape glyph that carries it without colour (§8).</summary>
        public static string TideTurnLabel(bool high)
            => high ? TideRisingArrow + " High water" : TideFallingArrow + " Low water";

        /// <summary>The word for which way the water is going — "making" floods, "ebbing" falls.</summary>
        public static string TideDirection(bool rising) => rising ? "making (flood)" : "ebbing";

        /// <summary>"Next high water in" / "Next low water in" — the lead-in to a duration.</summary>
        public static string TideTableNextTurn(bool rising)
            => rising ? "Next high water in" : "Next low water in";

        /// <summary>A column heading: "Today" / "Tomorrow", with the day number the title page uses.
        /// <paramref name="dayIndex"/> counts from 0 (the clock's day); the player reads days from 1,
        /// the same as the title page's "Day N".</summary>
        public static string TideTableDayHeading(bool isToday, int dayIndex)
            => isToday ? "Today" : "Tomorrow — day " + (dayIndex + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>Which place the page is for — a tide table is always local. Takes the place's
        /// DISPLAY name; an empty name gives an empty line (never a raw region id).</summary>
        public static string TideTableForRegion(string placeName)
            => string.IsNullOrWhiteSpace(placeName) ? string.Empty : "for " + placeName;
    }
}
