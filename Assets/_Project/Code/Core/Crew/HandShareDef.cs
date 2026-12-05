using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>The terms of working as a hand on someone else's boat</b> (deckhand slice S2; design
    /// <c>docs/design/limited-licences-and-crewing.md</c> §5): the role a hand signs on in, his share of the
    /// day's landed value by trust, and the muster: when the boat leaves, how late he may be, and how many
    /// days a week she fishes. One asset, <c>Data/Resources/Crew/HandShare.asset</c>; every number is the
    /// owner's to tune (rule 6). Core, because the ride, the pay and the sign-on slices all read it.
    ///
    /// <para><b>Trust is a relationship stage.</b> The share is read by the
    /// <see cref="RelationshipStage"/> between the player and the skipper, so trust is never a bar and a
    /// colder stage than the first row still gets the first row's (new hand's) share.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Crew/Hand Share", fileName = "HandShare")]
    public sealed class HandShareDef : ScriptableObject
    {
        /// <summary>Where the one shipped asset loads from under <c>Resources</c>.</summary>
        public const string ResourcesPath = "Crew/HandShare";

        /// <summary>One row of the share table: from this stage up, this share.</summary>
        [Serializable]
        public sealed class StageShare
        {
            public RelationshipStage Stage = RelationshipStage.Stranger;

            [Tooltip("The hand's share of the day's landed value, in percent.")]
            [Range(0f, 100f)] public float SharePercent;
        }

        [Tooltip("Stable id, append-only: handshare.<snake_case>.")]
        public string Id = "handshare.";

        [Tooltip("The role a hand signs on in (a StaffRoleDef id).")]
        public string HandRoleId = "role.deckhand";

        [Tooltip("The share by trust stage, coldest stage first, never falling. A stage between rows takes " +
                 "the row below it; a stage colder than the first row takes the first row.")]
        public StageShare[] SharesByStage = Array.Empty<StageShare>();

        [Tooltip("The hour of the day the boat leaves the wharf (24-hour clock).")]
        [Range(0f, 23.99f)] public float MusterHour = 3f;

        [Tooltip("Minutes after the muster hour the boat still waits for her hand.")]
        [Min(0)] public int LateGraceMinutes;

        [Tooltip("Days a week the boat fishes and wants her hand; the rest are days off.")]
        [Range(1, 7)] public int HandDaysPerWeek = 6;

        /// <summary>The share, in percent, for a hand at this trust stage. 0 for an empty table.</summary>
        public float ShareFor(RelationshipStage stage)
        {
            if (SharesByStage == null || SharesByStage.Length == 0) return 0f;
            float share = SharesByStage[0] != null ? SharesByStage[0].SharePercent : 0f;
            for (int i = 0; i < SharesByStage.Length; i++)
            {
                StageShare row = SharesByStage[i];
                if (row != null && row.Stage <= stage) share = row.SharePercent;
            }
            return share;
        }

        /// <summary>The latest hour a hand may step aboard: the muster hour plus the grace.</summary>
        public float MusterDeadlineHour => MusterHour + LateGraceMinutes / 60f;

        /// <summary>Why this asset is malformed, or null when it is sound. Content validation asserts null.</summary>
        public string ValidationError()
        {
            if (string.IsNullOrWhiteSpace(Id) || !Id.StartsWith("handshare.", StringComparison.Ordinal) ||
                Id.Length <= "handshare.".Length)
                return "Id must be handshare.<snake_case>";
            if (string.IsNullOrWhiteSpace(HandRoleId) || !HandRoleId.StartsWith("role.", StringComparison.Ordinal))
                return "HandRoleId must be a role.* id";
            if (SharesByStage == null || SharesByStage.Length == 0) return "SharesByStage is empty";
            for (int i = 0; i < SharesByStage.Length; i++)
            {
                StageShare row = SharesByStage[i];
                if (row == null) return "SharesByStage[" + i + "] is empty";
                if (row.SharePercent < 0f || row.SharePercent > 100f) return "SharesByStage[" + i + "] is outside 0-100";
                if (i == 0) continue;
                StageShare prev = SharesByStage[i - 1];
                if (row.Stage <= prev.Stage) return "SharesByStage must run coldest stage first, each stage once";
                if (row.SharePercent < prev.SharePercent) return "SharesByStage must never fall as trust rises";
            }
            if (MusterHour < 0f || MusterHour >= 24f) return "MusterHour must be in [0, 24)";
            if (LateGraceMinutes < 0) return "LateGraceMinutes must not be negative";
            if (MusterDeadlineHour >= 24f) return "the muster deadline must fall on the same day";
            if (HandDaysPerWeek < 1 || HandDaysPerWeek > 7) return "HandDaysPerWeek must be 1 to 7";
            return null;
        }

        /// <summary>The shipped asset, or null when it is missing.</summary>
        public static HandShareDef Load() => Resources.Load<HandShareDef>(ResourcesPath);
    }
}
