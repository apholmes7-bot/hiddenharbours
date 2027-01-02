using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>What comes back when somebody asks to step onto a boat that is not his.</summary>
    public enum BoardingAnswer { Yes, NotFriends, LeavingSoon, NotAtBerth }

    /// <summary>The boat he wants onto, as she lies now.</summary>
    public readonly struct BoardingAsk
    {
        /// <summary>Whose boat (<c>owner.*</c>).</summary>
        public readonly string OwnerId;
        /// <summary>Who keeps her, as people know each other (<c>npc.*</c>). Blank = nobody he can befriend yet.</summary>
        public readonly string KeeperId;
        public readonly bool AtBerth;
        /// <summary>Game minutes until she next leaves her berth; infinity when she stays.</summary>
        public readonly double MinutesLeft;
        /// <summary>True when she leaves for work, false for her mooring: nobody is crew for that.</summary>
        public readonly bool ForWork;

        public BoardingAsk(string ownerId, string keeperId, bool atBerth, double minutesLeft, bool forWork)
        {
            OwnerId = ownerId; KeeperId = keeperId; AtBerth = atBerth; MinutesLeft = minutesLeft; ForWork = forWork;
        }
    }

    /// <summary>The skipper puts a person ashore now: a line in the water comes in, a talk or a page closes.</summary>
    public readonly struct CalledAshore { }

    /// <summary>He changes place without a way there that can be shown: the screen is covered for the moment.</summary>
    public readonly struct PlaceCut { }

    /// <summary>
    /// <b>The one answer to "may I come aboard?"</b> for every boat that is somebody else's. Every way onto her
    /// deck asks here (today her ladder, later a jump, a rail or another boat), so none can forget the rule:
    /// her crew always, a guest while he is invited, a friend of her keeper while she lies at her berth, and
    /// nobody but her crew when she is about to leave.
    ///
    /// <para>His own boat, a borrowed one and the ferry are not asked about: they are his to board.</para>
    /// </summary>
    public static class Boarding
    {
        /// <summary>The Resources name of the asset.</summary>
        public const string ResourceName = "Boarding";

        private readonly struct Guest
        {
            public readonly string OwnerId, PlayerId; public readonly bool SailsToo;
            public Guest(string ownerId, string playerId, bool sailsToo) { OwnerId = ownerId; PlayerId = playerId; SailsToo = sailsToo; }
        }

        private static BoardingRulesDef _rules;
        private static readonly List<Guest> Guests = new List<Guest>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset() { _rules = null; Guests.Clear(); }

        public static BoardingRulesDef Rules
        {
            get
            {
                if (_rules == null) _rules = Resources.Load<BoardingRulesDef>(ResourceName);
                if (_rules == null) _rules = ScriptableObject.CreateInstance<BoardingRulesDef>();
                return _rules;
            }
        }

        /// <summary>Her keeper asks him aboard (a lesson, a visit), until <see cref="EndInvitation"/>. With
        /// <paramref name="sailsToo"/> he goes with her on her trips like one of her crew.</summary>
        public static void Invite(string ownerId, string playerId, bool sailsToo)
        {
            EndInvitation(ownerId, playerId);
            if (!string.IsNullOrEmpty(ownerId)) Guests.Add(new Guest(ownerId, playerId ?? "", sailsToo));
        }

        public static void EndInvitation(string ownerId, string playerId)
            => Guests.RemoveAll(g => Same(g.OwnerId, ownerId) && Same(g.PlayerId, playerId ?? ""));

        /// <summary>May <paramref name="playerId"/> step aboard her now? Blank means the single player.</summary>
        public static BoardingAnswer Ask(in BoardingAsk boat, string playerId)
        {
            if (!boat.AtBerth) return BoardingAnswer.NotAtBerth;
            if (boat.ForWork && SailsWithHer(boat.OwnerId, playerId)) return BoardingAnswer.Yes;
            if (boat.MinutesLeft <= Rules.ClosesGameMinutes) return BoardingAnswer.LeavingSoon;
            return SailsWithHer(boat.OwnerId, playerId) || IsGuest(boat.OwnerId, playerId, false) || IsFriend(boat.KeeperId, playerId)
                ? BoardingAnswer.Yes : BoardingAnswer.NotFriends;
        }

        /// <summary>The line for a refusal, or null when there is nothing to say.</summary>
        public static string LineFor(BoardingAnswer answer) => answer switch
        {
            BoardingAnswer.NotFriends => Rules.NotFriends,
            BoardingAnswer.LeavingSoon => Rules.LeavingSoon,
            _ => null,
        };

        /// <summary>He belongs on her next trip: signed on as her hand, or asked along for it.</summary>
        public static bool SailsWithHer(string ownerId, string playerId)
        {
            ICrewAboard crew = GameServices.CrewAboard;
            return (crew != null && IsSignedOn(crew.Aboard(ownerId), playerId)) || IsGuest(ownerId, playerId, true);
        }

        /// <summary>True when a player is on this roster. With <paramref name="playerId"/> set, that one must be;
        /// blank means any member who is a player.</summary>
        public static bool IsSignedOn(IReadOnlyList<CrewMember> aboard, string playerId)
        {
            if (aboard == null) return false;
            for (int i = 0; i < aboard.Count; i++)
                if (aboard[i].Kind == CrewMemberKind.Player &&
                    (string.IsNullOrEmpty(playerId) || Same(aboard[i].MemberId, playerId))) return true;
            return false;
        }

        private static bool IsGuest(string ownerId, string playerId, bool sailing)
        {
            for (int i = 0; i < Guests.Count; i++)
                if (Same(Guests[i].OwnerId, ownerId) && (Guests[i].SailsToo || !sailing) &&
                    (string.IsNullOrEmpty(playerId) || Same(Guests[i].PlayerId, playerId))) return true;
            return false;
        }

        private static bool IsFriend(string keeperId, string playerId)
        {
            IRelationshipService people = GameServices.Relationships;
            return people != null && !string.IsNullOrEmpty(keeperId) &&
                   people.Stage(RelationshipGraph.EndpointFor(playerId), keeperId) >= Rules.BoardsFrom;
        }

        private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.Ordinal);
    }
}
