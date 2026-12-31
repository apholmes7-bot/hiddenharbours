using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// One authored conversation, as DATA (ADR 0003 / CLAUDE.md rule 2): one asset per file under
    /// <c>Data/NPCs/Dialogue</c>, keyed by a stable, append-only <see cref="Id"/>
    /// (<c>dialogue.snake_case</c>, e.g. <c>dialogue.ginny_first</c>). The lines an NPC speaks are no
    /// longer hard-coded in <see cref="WorldStrings"/> — they live here so the owner can edit the
    /// opening's words without touching code, and so new NPCs are a new asset, not a new C# branch.
    ///
    /// <para>Two pools: <see cref="FirstLines"/> plays the first time (the full beat), and
    /// <see cref="RepeatLines"/> is a shorter, warmer re-greet once met — exactly the
    /// <c>metBefore</c> split the legacy <see cref="WorldStrings.Conversation"/> had, now per-asset.
    /// Empty <see cref="RepeatLines"/> falls back to <see cref="FirstLines"/>.</para>
    ///
    /// <para>Localization seam: each line is plain English copy for now (the same stand-in the rest of
    /// the world layer uses — there is no runtime loc table wired yet, a lead-architect call). When loc
    /// tables land, a line becomes a key lookup and no call site changes (see <see cref="WorldStrings"/>).
    /// Keeping the FORMAT data-driven is the commitment now (design/npcs-and-routines.md §6).</para>
    ///
    /// <para><b>A third, CONDITIONAL pool</b> (<see cref="ConditionalLines"/>) can replace the repeat
    /// greeting during a supply run (<see cref="RepeatWhileMending"/>). Otherwise a
    /// <see cref="ConditionalFlag"/> lets a speaker acknowledge something that has happened to this
    /// player — Aunt Ginny mentioning the licence fee she fronted — without a C# branch per beat. The
    /// gate is a stable save-flag KEY authored in the asset, read through the world's own
    /// <see cref="IFlagStore"/>, so a flag another module persists (the economy's fronted-fee grant
    /// records <c>ginny_fronted_clam_fee</c> through the Core save service) is reachable as DATA rather
    /// than through a cross-module reference (CLAUDE.md rule 4). One condition per asset is deliberate:
    /// a second beat is a second block appended here later, not a rules engine now (rule 8).</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Dialogue", fileName = "Dialogue")]
    public class DialogueDef : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Stable id, append-only (dialogue.snake_case, e.g. dialogue.ginny_first). Content-validated for uniqueness.")]
        public string Id = "dialogue.example";

        [Header("Lines (the localization seam — plain copy for now)")]
        [Tooltip("The conversation the FIRST time it plays (the full opening beat).")]
        [TextArea] public string[] FirstLines = new string[0];

        [Tooltip("A shorter, warmer re-greet once the player has met this speaker. Empty = reuse FirstLines.")]
        [TextArea] public string[] RepeatLines = new string[0];

        [Header("Conditional lines (flag reminder or alternate mending greeting)")]
        [Tooltip("When set, use ConditionalLines instead of RepeatLines while this boat is owned " +
                 "and still needs work at the slip. The first meeting is unchanged.")]
        public SupplyRunDef RepeatWhileMending;

        [Tooltip("Stable, append-only save-flag key that unlocks ConditionalLines (e.g. " +
                 "\"ginny_fronted_clam_fee\", the key the economy's fronted-fee grant persists). " +
                 "Leave empty for a mending greeting.")]
        public string ConditionalFlag = "";

        [Tooltip("Stop giving this reminder once this licence is held. Empty keeps the flag-only condition.")]
        public string UntilLicenceId = "";

        [Tooltip("Extra lines after the greeting for a flag reminder, or the alternate greeting for a mending run.")]
        [TextArea] public string[] ConditionalLines = new string[0];

        [Header("Player options (the picker at the end of the exchange)")]
        [Tooltip("Rows the player can choose once the lines have played — gameplay choices (\"can you " +
                 "front me the fee?\") and questions to ask (people are knowledge surfaces, " +
                 "design/dialogue-and-knowledge.md §3). LEAVE IT EMPTY and nothing changes: the " +
                 "conversation simply ends on the last line, exactly as it did before options existed. " +
                 "\"See you later.\" is NOT authored here — the picker appends it, always last, so no " +
                 "conversation can be shipped without a safe way out.")]
        public DialogueOption[] Options = new DialogueOption[0];

        [Header("Today's weather, read aloud (optional)")]
        [Tooltip("When set, the speaker ends every conversation with his read of TODAY'S real wind: where " +
                 "it is from, how hard, whether it builds or eases, and what that means for a dory. The " +
                 "words and thresholds live on the WeatherReadDef; the wind is the sim's, so the line is " +
                 "always true. LEAVE IT EMPTY and nothing changes.")]
        public WeatherReadDef WeatherRead;

        /// <summary>True when this conversation ends in a choice rather than just ending. Half-typed rows
        /// do not count — see <see cref="DialogueOptionPicker.RowsFor"/>, which is the one place a row is
        /// judged fit to show.</summary>
        public bool HasOptions => DialogueOptionPicker.RowsFor(Options) != null;

        /// <summary>
        /// The lines to play given whether the speaker has been met before. The conditional pool is NOT
        /// consulted (no flag store to ask) — every pre-existing caller keeps its exact behaviour.
        /// </summary>
        public string[] Lines(bool metBefore) => Lines(metBefore, null);

        /// <summary>
        /// Flag reminders follow either greeting. A mending question replaces only a repeat greeting.
        /// </summary>
        public string[] Lines(bool metBefore, IFlagStore flags)
        {
            string[] pool = (metBefore && RepeatLines != null && RepeatLines.Length > 0)
                ? RepeatLines
                : FirstLines;

            if (ConditionalLines == null || ConditionalLines.Length == 0)
                return pool;

            if (RepeatWhileMending != null)
                return metBefore && ConditionMet(flags) ? ConditionalLines : pool;
            if (!ConditionMet(flags)) return pool;

            int poolCount = pool != null ? pool.Length : 0;
            var combined = new string[poolCount + ConditionalLines.Length];
            if (poolCount > 0) System.Array.Copy(pool, combined, poolCount);
            System.Array.Copy(ConditionalLines, 0, combined, poolCount, ConditionalLines.Length);
            return combined;
        }

        /// <summary>
        /// Recheck the current save at each conversation. Finishing the work can precede launch,
        /// so the question expires as soon as the last supply is used.
        /// </summary>
        public bool ConditionMet(IFlagStore flags)
        {
            if (flags == null) return false;
            if (RepeatWhileMending != null)
            {
                if (RepeatWhileMending.Gifts == null ||
                    !SupplyRunTalk.IsUnderway(RepeatWhileMending, Core.GameServices.Save)) return false;
                foreach (var gift in RepeatWhileMending.Gifts)
                    if (gift != null && !gift.Used(flags)) return true;
                return false;
            }
            return !string.IsNullOrEmpty(ConditionalFlag) && flags.Get(ConditionalFlag)
                && (string.IsNullOrEmpty(UntilLicenceId) ||
                    Core.GameServices.Save?.Current?.OwnedLicenses?.Contains(UntilLicenceId) != true);
        }
    }
}
