using System.Globalization;
using HiddenHarbours.Core;

namespace HiddenHarbours.UI
{
    /// <summary>
    /// Every word the shell says (M1 §7.8) — title page, confirm, pause menu, settings — in one place,
    /// on the same seam as <see cref="HudStrings"/>: there is no runtime localization system wired yet
    /// (a cross-cutting lead-architect call, and a hard M1 DoD line), so centralising the strings HERE is
    /// what makes wiring one a change to this file instead of a change to every call site. Kept separate
    /// from <see cref="HudStrings"/> because the HUD and the shell are different surfaces with different
    /// voices — and because a table split by screen is what a translator actually wants.
    ///
    /// <para><b>The voice.</b> Plain, quiet, coastal. The shell never shouts and never says "Are you
    /// sure?" — it says what will happen and what will be lost, and lets the player choose.</para>
    ///
    /// <para>Allocation-free where it matters: constants for the static words; the two composed lines
    /// build a string, and both are called exactly once when a page is built (never per frame).</para>
    /// </summary>
    public static class ShellStrings
    {
        // ---- the title page ------------------------------------------------------------------

        /// <summary>The wordmark: the game's title, the same words the built player's window and
        /// executable carry (the player build's product name).</summary>
        public const string GameTitle = "Red Skies At Night";
        public const string Loading = GameTitle + " Loading...";

        public const string Continue = "Continue";
        public const string NewGame  = "New game";
        public const string Settings = "Settings";
        public const string Quit     = "Quit";

        /// <summary>The tick that marks the line the keyboard/gamepad is on — the shape channel that
        /// carries the selection without relying on the strip's tint (§8).</summary>
        public const string MenuMarker = "▸";

        /// <summary>How to drive the page, said once, quietly, at the foot of it.
        /// Each stands beside its key, drawn as a key cap.</summary>
        public const string HintChoose = "choose";
        public const string HintPick   = "pick";

        /// <summary>Shown under Continue on a first launch, where there is nothing to go back to.</summary>
        public const string NoGameYet = "No harbour yet — start one.";

        // ---- the build stamp -------------------------------------------------------------------
        // M1 §7.8's exit criterion ends "...and can tell you which build they were on". A closed playtest
        // collects reports from several builds at once, and "it broke when I hauled a pot" is worth very
        // little if nobody can say WHICH build broke. So the page says it, quietly, in the corner.

        /// <summary>Marks the number as a version — "v0.1.0", the way a person writes it.</summary>
        public const string VersionPrefix = "v";

        /// <summary>Precedes the build id. The word matters: a tester copying "build 4f9c2a1" into a bug
        /// report has said something unambiguous, where a bare hex string reads like noise.</summary>
        public const string BuildLabel = "build ";

        /// <summary>Said instead of a build id when there is no build — the editor. Honest: an editor
        /// session is not a build, and a bug found in one is not attributable to the same thing.</summary>
        public const string EditorLabel = "editor";

        /// <summary>Marks a Development Build. Worth its four characters: stack traces, the profiler and
        /// the deep-profile costs all differ, so "is it slow?" has a different answer here.</summary>
        public const string DevelopmentLabel = "dev";

        /// <summary>
        /// The corner line: which version, and which build of it. Pure and parameterised so the whole
        /// thing is testable without a build — <see cref="BuildInfo"/> supplies the live values.
        /// An empty <paramref name="buildId"/> means "no build was made", i.e. the editor.
        /// </summary>
        public static string BuildStamp(string version, string buildId, bool development)
        {
            string stamp = string.IsNullOrEmpty(version) ? string.Empty : VersionPrefix + version;

            string which = string.IsNullOrEmpty(buildId) ? EditorLabel : BuildLabel + buildId;
            stamp = stamp.Length == 0 ? which : stamp + Separator + which;

            // Only in a player: Debug.isDebugBuild is true of every editor session, so saying it there
            // would be noise on the one line that exists to say something.
            if (development && !string.IsNullOrEmpty(buildId)) stamp += Separator + DevelopmentLabel;
            return stamp;
        }

        /// <summary>The shell's separator between two small facts on one line — the same spacing the
        /// hints use, so the corner reads in the page's own voice.</summary>
        public const string Separator = KeyNames.Gap;

        // ---- the New Game confirm ------------------------------------------------------------
        // The item M1 §7.8 says actually blocks the playtest. One slot, no undo — so the page states the
        // consequence in full and puts the safe answer under the cursor.

        public const string ConfirmNewGameTitle  = "Start again?";
        public const string ConfirmNewGameBody   =
            "There is one harbour, and starting again writes over it. The boat, the money, the licences " +
            "and the day you were on are gone for good.";
        public const string ConfirmNewGameYes    = "Write over it";
        public const string ConfirmNewGameNo     = "Keep my harbour";

        // ---- the pause menu ------------------------------------------------------------------
        // Mid-session, over a stopped world. It says where you are and offers the four things a tester
        // needs at 11pm: carry on, change the volume, go back to the title, stop playing.

        public const string PauseTitle     = "Ashore for a moment";
        public const string Resume         = "Back to it";

        /// <summary>The notebook row on the pause menu. Named for the object, not the feature:
        /// he is reaching for a book, not opening a journal system.</summary>
        public const string Notebook       = "Your notebook";
        public const string QuitToTitle    = "Quit to title";
        public const string QuitToDesktop  = "Quit to desktop";
        public const string PauseHint      = KeyNames.Back + KeyNames.Says + "carry on" + KeyNames.Gap + "the tide is stopped while you're here";
        public const string PadPauseHint   = KeyNames.PadBack + KeyNames.Says + "carry on" + KeyNames.Gap + "the tide is stopped while you're here";

        /// <summary>Said under the two Quit lines, because both of them save and a player should know
        /// that before they pick one.</summary>
        public const string QuitSavesFirst = "Your harbour is saved either way.";

        // ---- settings ------------------------------------------------------------------------
        // Four independent faders (the M1 DoD's promise, which had no player-facing surface until now)
        // and the one display choice M1 offers. Graphics presets and key rebinding are deliberately not M1.

        public const string SettingsTitle    = "Settings";
        public const string VolumeMaster     = "Everything";
        public const string VolumeAmbience   = "Sea and weather";
        public const string VolumeSfx        = "Effects";
        public const string VolumeMusic      = "Music";
        public const string DisplayLabel     = "Window";
        public const string DisplayFullscreen = "Fullscreen";
        public const string DisplayWindowed   = "Windowed";
        public const string TasksNoteLabel   = "Tasks note";
        public const string TasksNoteShown   = "Shown";
        public const string TasksNoteChip    = "Chip";
        public const string TasksNoteHidden  = "Hidden";
        public const string FlashesLabel     = "Lightning flashes";
        public const string FlashesFull      = "Full";
        public const string FlashesSoft      = "Soft";
        public const string FlashesOff       = "Off";
        public const string Back             = "Back";
        public const string SettingsHint    = KeyNames.LeftRight + KeyNames.Says + "set a level" + KeyNames.Gap + KeyNames.Back + KeyNames.Says + "go back";
        public const string PadSettingsHint = KeyNames.LeftRight + KeyNames.Says + "set a level" + KeyNames.Gap + KeyNames.PadBack + KeyNames.Says + "go back";

        /// <summary>Shown in place of the faders when no audio director is running (EditMode, a stripped
        /// build). An honest "there is nothing to move here" beats four sliders that do nothing.</summary>
        public const string AudioUnavailable = "No sound running to set.";

        // ---- composed lines ------------------------------------------------------------------

        /// <summary>
        /// The one-line description of the game waiting behind Continue — enough for a player (and a
        /// playtester filing a bug) to know which game they are about to walk back into. Day is 1-based
        /// for reading; the save counts from 0.
        /// </summary>
        public static string SavedGameSummary(int dayIndex, int money)
            => "Day " + (dayIndex + 1).ToString(CultureInfo.InvariantCulture)
             + KeyNames.Gap + MoneyFormat.Balance(money);

        /// <summary>A fader's level as a whole percent. Called only when that whole number changes, never
        /// per frame of a drag.</summary>
        public static string VolumePercent(float value01)
            => System.Math.Round(value01 * 100f).ToString("0", CultureInfo.InvariantCulture) + "%";

        /// <summary>The word for the current display mode — the value half of the Window row.</summary>
        public static string DisplayMode(bool fullscreen)
            => fullscreen ? DisplayFullscreen : DisplayWindowed;

        /// <summary>The word for how the TASKS note stands — the value half of the Tasks note row.</summary>
        public static string TasksNoteModeWord(TasksNoteMode mode)
        {
            switch (mode)
            {
                case TasksNoteMode.Chip: return TasksNoteChip;
                case TasksNoteMode.Hidden: return TasksNoteHidden;
                default: return TasksNoteShown;
            }
        }

        /// <summary>The word for how lightning's flashes are drawn: the value half of the Lightning flashes row.</summary>
        public static string FlashesWord(StormFlashes flashes)
            => flashes == StormFlashes.Off ? FlashesOff : flashes == StormFlashes.Soft ? FlashesSoft : FlashesFull;

        // ── The demo's closing card ─────────────────────────────────────────────────────────────
        // Shown once, when the island week ends in a demo. PROPOSED wording, the owner's to change.
        public const string DemoEndTitle  = "Your first week is done.";
        public const string DemoEndLine1  = "You mended a boat, earned your licence and found your feet on the island.";
        public const string DemoEndLine2  = "The rest of the coast is still out there. Thank you for playing.";
        public const string DemoEndLeave  = "Back to the title";
        public const string DemoReturning = "Returning to the title...";
        public const string DemoEndSaved  = "Your island week is saved. Come back and fish whenever you like.";
    }
}
