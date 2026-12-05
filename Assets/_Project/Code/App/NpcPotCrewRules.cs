using System;
using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;

namespace HiddenHarbours.App
{
    /// <summary>
    /// <b>The rules of riding a skipper's pot boat as her hand</b>, as pure functions, so they are proved in
    /// EditMode without a scene. <see cref="NpcPotCrewRide"/> is the only caller in the game.
    ///
    /// <para>A hand gets on and off only while she lies at her berth. Under way, at a pot or anywhere off the
    /// wharf there is no way off her: he goes where the day takes her and comes home with her.</para>
    /// </summary>
    public static class NpcPotCrewRules
    {
        /// <summary>Shortest hop the arc is ever given, so a zero-length step still ends.</summary>
        public const float MinimumStepSeconds = 0.05f;

        /// <summary>He may step aboard her only while she lies at her berth.</summary>
        public static bool MayBoard(NpcPotBoatStage stage) => stage == NpcPotBoatStage.AtBerth;

        /// <summary>He may step off her only while she lies at her berth.</summary>
        public static bool MayStepAshore(NpcPotBoatStage stage) => stage == NpcPotBoatStage.AtBerth;

        /// <summary>
        /// True when a player is on this owner's roster. With <paramref name="actingPlayerId"/> set, that one
        /// member must be aboard; blank means any member of kind <see cref="CrewMemberKind.Player"/> (the
        /// single player today, without naming his id in runtime code).
        /// </summary>
        public static bool IsSignedOn(IReadOnlyList<CrewMember> aboard, string actingPlayerId)
        {
            if (aboard == null) return false;
            bool anyPlayer = string.IsNullOrEmpty(actingPlayerId);
            for (int i = 0; i < aboard.Count; i++)
            {
                CrewMember member = aboard[i];
                if (member.Kind != CrewMemberKind.Player) continue;
                if (anyPlayer || string.Equals(member.MemberId, actingPlayerId, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        /// <summary>
        /// Where he lands when he steps off: the top of her ladder (the first point of her landing route, the
        /// same planks she steps onto herself), else the spot he stepped aboard from. False when there is
        /// neither, and then there is no way ashore that would not put him in the water.
        /// </summary>
        public static bool TryLanding(Vector2[] landingRoute, bool hasBoardedFrom, Vector2 boardedFrom,
                                      out Vector2 landing)
        {
            if (landingRoute != null && landingRoute.Length > 0) { landing = landingRoute[0]; return true; }
            landing = boardedFrom;
            return hasBoardedFrom;
        }

        /// <summary>How long the hop takes: the authored minimum, or longer for a long or high step.</summary>
        public static float StepSeconds(float distanceMetres, float walkMetresPerSecond, float hopMetres,
                                        float authoredSeconds)
            => Mathf.Max(MinimumStepSeconds, authoredSeconds,
                         LadderBoardingMath.StepSeconds(distanceMetres, walkMetresPerSecond, hopMetres));

        /// <summary>
        /// The hop at progress <paramref name="v01"/>: eased along the line and lifted on a parabola that is zero
        /// at both ends, so it leaves and lands with no jump in position (the arrival's step ashore, same shape).
        /// </summary>
        public static Vector3 HopAt(Vector3 from, Vector3 to, float v01, float hopMetres)
        {
            float v = Mathf.Clamp01(v01);
            Vector3 at = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, v));
            at.y += 4f * Mathf.Max(0f, hopMetres) * v * (1f - v);
            return at;
        }

        /// <summary>How far from her centre he can be and still be offered the step aboard: half her length
        /// plus the game's own boarding reach.</summary>
        public static float BoardReach(float hullLengthMetres, float boardReachMetres)
            => Mathf.Max(0f, hullLengthMetres) * 0.5f + Mathf.Max(0f, boardReachMetres);
    }
}
