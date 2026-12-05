using System;
using System.Collections.Generic;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>Working aboard someone else's boat</b> (deckhand slice S2): signing on to a skipper's boat as
    /// crew, by the boat owner's id, and asking who is aboard and in which role. A thin seam over
    /// <see cref="ICrewRoster"/>: the owner id is the roster's boat key and the hull comes from
    /// <see cref="IBoatOwnerHulls"/>, so the crew-slot limit and every refusal are the roster's own.
    ///
    /// <para><b>In memory only.</b> Nothing here is saved; a later save bump owns that. Never null on
    /// <see cref="GameServices.CrewAboard"/>. Riding the boat, the deck work, the pay and the sign-on
    /// talk are later slices that call this; none of them lives here.</para>
    ///
    /// <para>A person is on one boat at a time (the roster's rule): a player standing on his own boat's
    /// roster must leave it (<see cref="ICrewRoster.Leave"/>) before he can sign on, and is refused with
    /// <see cref="VoyageRefusal.AlreadyAboard"/> until he does.</para>
    /// FLAG lead-architect: new Core contract (crew).
    /// </summary>
    public interface ICrewAboard
    {
        /// <summary>Put <paramref name="member"/> aboard the boat <paramref name="ownerId"/> sails.
        /// Refused with <see cref="VoyageRefusal.InvalidBoat"/> for a blank id,
        /// <see cref="VoyageRefusal.UnknownBoatOwner"/> for an owner no boat is registered for, or any
        /// <see cref="ICrewRoster.TryBoard"/> refusal. Raises <see cref="HandSignedOn"/> when allowed.</summary>
        VoyageVerdict SignOn(string ownerId, CrewMember member);

        /// <summary>Sign a player on as a hand: member <paramref name="playerId"/> (the acting player's
        /// identity, supplied by the caller so two players aboard stay two people), kind
        /// <see cref="CrewMemberKind.Player"/>, in the role <see cref="HandShareDef.HandRoleId"/> names
        /// (<c>role.deckhand</c> as shipped). <see cref="VoyageRefusal.InvalidMember"/> for a blank id;
        /// <see cref="VoyageRefusal.UnknownRole"/> when no <see cref="HandShareDef"/> is loaded.</summary>
        VoyageVerdict SignOnPlayer(string ownerId, string playerId);

        /// <summary>Take this person off the owner's boat they are on. False when they are on none, or
        /// on a boat that is not an owner's (their own boat is left through the roster).</summary>
        bool SignOff(string memberId);

        /// <summary>The owner whose boat this person is aboard, or false.</summary>
        bool TryGetBoatOwner(string memberId, out string ownerId);

        /// <summary>The role this person holds aboard an owner's boat, or false.</summary>
        bool TryGetRole(string memberId, out string roleId);

        /// <summary>Everyone aboard the owner's boat, in boarding order. Empty for an unknown owner or an
        /// empty boat.</summary>
        IReadOnlyList<CrewMember> Aboard(string ownerId);
    }

    /// <summary>
    /// The in-memory <see cref="ICrewAboard"/>. Holds no state of its own: every answer is read from the
    /// roster and the owner directory at the call, so it never disagrees with <see cref="GameServices.Crew"/>.
    /// A test passes its own roster, directory and share Def.
    /// </summary>
    public sealed class CrewAboard : ICrewAboard
    {
        private readonly Func<ICrewRoster> _roster;
        private readonly Func<IBoatOwnerHulls> _owners;
        private readonly Func<HandShareDef> _share;

        /// <summary>The live seam: <see cref="GameServices.Crew"/>, <see cref="GameServices.BoatOwnerHulls"/>
        /// and <see cref="GameServices.HandShare"/>, read at each call.</summary>
        public CrewAboard() : this(null, null, null) { }

        public CrewAboard(Func<ICrewRoster> roster, Func<IBoatOwnerHulls> owners, Func<HandShareDef> share)
        {
            _roster = roster ?? (() => GameServices.Crew);
            _owners = owners ?? (() => GameServices.BoatOwnerHulls);
            _share = share ?? (() => GameServices.HandShare);
        }

        private IBoatOwnerHulls Owners => _owners() ?? EmptyBoatOwnerHulls.Instance;

        public VoyageVerdict SignOn(string ownerId, CrewMember member)
        {
            if (string.IsNullOrWhiteSpace(ownerId)) return VoyageVerdict.No(VoyageRefusal.InvalidBoat, "", 0, 0);
            if (!Owners.TryGetHull(ownerId, out string hullId) || string.IsNullOrEmpty(hullId))
                return VoyageVerdict.No(VoyageRefusal.UnknownBoatOwner, ownerId, 0, 0);
            ICrewRoster roster = _roster();
            if (roster == null) return VoyageVerdict.No(VoyageRefusal.NoCrew, "", 0, 0);
            VoyageVerdict verdict = roster.TryBoard(ownerId, hullId, member);
            if (verdict.Allowed)
                EventBus.Publish(new HandSignedOn(ownerId, hullId, member.MemberId, member.RoleId,
                    member.Kind == CrewMemberKind.Player));
            return verdict;
        }

        public VoyageVerdict SignOnPlayer(string ownerId, string playerId)
        {
            if (string.IsNullOrWhiteSpace(playerId)) return VoyageVerdict.No(VoyageRefusal.InvalidMember, "", 0, 0);
            HandShareDef share = _share();
            string role = share != null ? share.HandRoleId : null;
            if (string.IsNullOrWhiteSpace(role)) return VoyageVerdict.No(VoyageRefusal.UnknownRole, "", 0, 0);
            return SignOn(ownerId, CrewMember.Player(playerId, role));
        }

        public bool SignOff(string memberId)
        {
            if (!TryGetBoatOwner(memberId, out _)) return false;
            ICrewRoster roster = _roster();
            return roster != null && roster.Leave(memberId);
        }

        public bool TryGetBoatOwner(string memberId, out string ownerId)
        {
            ownerId = null;
            ICrewRoster roster = _roster();
            if (roster == null || string.IsNullOrEmpty(memberId)) return false;
            if (!roster.TryGetBoatOf(memberId, out string key) || !Owners.TryGetHull(key, out _)) return false;
            ownerId = key;
            return true;
        }

        public bool TryGetRole(string memberId, out string roleId)
        {
            roleId = null;
            if (!TryGetBoatOwner(memberId, out string ownerId)) return false;
            IReadOnlyList<CrewMember> aboard = _roster().Aboard(ownerId);
            for (int i = 0; i < aboard.Count; i++)
            {
                if (!string.Equals(aboard[i].MemberId, memberId, StringComparison.Ordinal)) continue;
                roleId = aboard[i].RoleId;
                return true;
            }
            return false;
        }

        public IReadOnlyList<CrewMember> Aboard(string ownerId)
        {
            ICrewRoster roster = _roster();
            if (roster == null || string.IsNullOrEmpty(ownerId) || !Owners.TryGetHull(ownerId, out _))
                return Array.Empty<CrewMember>();
            return roster.Aboard(ownerId);
        }
    }
}
