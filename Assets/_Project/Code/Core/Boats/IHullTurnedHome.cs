using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// A hull that can be brought about for her crew where they can see nothing (a bank of fog): what whoever turns
    /// her must ask first, and what the hull puts right when she is given back.
    /// FLAG lead-architect: new Core contract, so the World lane can turn a boat it does not know.
    /// </summary>
    public interface IHullTurnedHome
    {
        /// <summary>Her anchor is down and holding: she is lying to it, not under way.</summary>
        bool LyingToAnchor { get; }

        /// <summary>Degrees off the eye of the wind she must be pointed to make way, or 0 for a hull that needs none.</summary>
        float OffWindDegrees { get; }

        /// <summary>She is about to be turned: no hold that would steer her back out may stay on.</summary>
        void TakenInHand();

        /// <summary>She is her crew's again, heading for land: an engine left going astern is put out of gear.</summary>
        void HandedBack();
    }
}
