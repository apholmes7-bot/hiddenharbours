using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>The mended ferry the demo ends on.</b> Where she is boarded, from which day, in which hours, and
    /// every word said about it. One switch (<see cref="Stands"/>) turns the whole of it on: while it is off
    /// the demo ends at the islander's word, as it did before there was a ferry.
    /// </summary>
    [CreateAssetMenu(fileName = "DemoFerry", menuName = "Progress/Demo Ferry")]
    public sealed class DemoFerryDef : ScriptableObject
    {
        [Tooltip("Stable id, append-only (demo_ferry.snake_case).")]
        public string Id = "demo_ferry.";
        [TextArea] public string Description = "";

        [Header("The switch")]
        [Tooltip("ON: she waits at her landing, the demo goes on until the player boards, and the islander's " +
                 "word ends nothing. OFF: there is no ferry and the demo ends at the word. Leave it off until " +
                 "the landing and the boat stand in the region.")]
        public bool Stands;

        [Header("Where she is boarded")]
        public string RegionId = "region.";
        [Tooltip("The spot on the landing she is boarded from, in the region's own metres.")]
        public Vector2 BoardAt;
        [Min(0.1f)] public float ReachMeters = 2.5f;

        [Header("When")]
        [Tooltip("The first day she is mended, counted from 1. The date alone decides it: no job, licence or " +
                 "word is asked for.")]
        [Min(1)] public int FromDay = 7;
        [Tooltip("The hour she begins to take people aboard, 0..24.")]
        [Range(0f, 24f)] public float FromHour = 6f;
        [Tooltip("The hour she stops for the day, 0..24. Later than the first hour.")]
        [Range(0f, 24f)] public float ToHour = 10f;

        [Header("With a friend in the game")]
        [Tooltip("How long the others may take to answer before it counts as no, in real seconds.")]
        [Min(1f)] public float AnswerSeconds = 30f;

        [Header("The still scene as she sails")]
        [Tooltip("The picture. Empty: a plain sky and sea are drawn.")]
        public Sprite Still;
        [Tooltip("How long the scene stays before the closing card, in real seconds.")]
        [Min(0.5f)] public float StillSeconds = 9f;
        [Tooltip("How long before a press may skip it, so the press that said yes does not.")]
        [Min(0f)] public float SkipAfterSeconds = 0.6f;

        [Header("Words: PROVISIONAL, not yet approved")]
        [Tooltip("What the button at the landing says.")]
        public string BoardLabel;
        [TextArea] public string QuestionText;
        public string NoLabel;
        public string YesLabel;
        [Tooltip("The question a friend in the game is asked. {name} is the one who asked first.")]
        [TextArea] public string FriendQuestionText;
        [Tooltip("Said at the landing outside the hours.")]
        [TextArea] public string OutsideHoursLine;
        [Tooltip("On the Tasks note the day she is mended, and the last line of the bedtime book after that. " +
                 "At most 30 letters.")]
        public string WaitsLine;
        [Tooltip("Added to the end of the islander's demo word.")]
        [TextArea] public string WordLine;
        [Tooltip("What the islander adds to her ordinary talk after the word, once a day.")]
        [TextArea] public string AfterWordLine;
        [Tooltip("Said over the still scene, top to bottom.")]
        [TextArea] public string[] SceneLines = Array.Empty<string>();
        public string CardTitle;
        [TextArea] public string CardFirstLine;
        [TextArea] public string CardSecondLine;
        [TextArea] public string CardSavedLine;

        /// <summary>True on and after her first day. <paramref name="dayIndex"/> counts from 0, as the clock does.</summary>
        public bool MendedOn(int dayIndex) => dayIndex + 1 >= FromDay;

        /// <summary>True inside her hours. Half-open, so an hour belongs to one side only.</summary>
        public bool InHours(float hourOfDay) => hourOfDay >= FromHour && hourOfDay < ToHour;

        /// <summary>Null when she is whole; otherwise the first thing wrong.</summary>
        public string ValidationError()
        {
            if (!HasPrefix(Id, "demo_ferry.")) return "Expected a demo_ferry.* id.";
            if (!HasPrefix(RegionId, "region.")) return "Expected a region.* id.";
            if (FromDay < 1) return "The first day is counted from 1.";
            if (!(FromHour >= 0f && FromHour < ToHour && ToHour <= 24f)) return "Her hours must run forward inside one day.";
            if (ReachMeters <= 0f || AnswerSeconds <= 0f || StillSeconds <= 0f) return "A reach or a time is not above zero.";
            foreach (string words in new[] { BoardLabel, QuestionText, NoLabel, YesLabel, FriendQuestionText, OutsideHoursLine,
                                             WaitsLine, WordLine, AfterWordLine, CardTitle, CardFirstLine, CardSecondLine, CardSavedLine })
                if (string.IsNullOrWhiteSpace(words)) return "A line is empty.";
            if (SceneLines == null || SceneLines.Length == 0) return "The scene has no lines.";
            foreach (string line in SceneLines)
                if (string.IsNullOrWhiteSpace(line)) return "A line of the scene is empty.";
            return null;
        }

        private static bool HasPrefix(string id, string prefix)
            => !string.IsNullOrWhiteSpace(id) && id.StartsWith(prefix, StringComparison.Ordinal)
               && id.Length > prefix.Length;
    }
}
