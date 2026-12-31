using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Player
{
    /// <summary>The feet of a figure whose hands are at something: they hold still, or go the last little way.
    /// <see cref="PlayerHandActs"/> asks for these on its own object, so it never names whose they are.</summary>
    internal interface IReachingFeet
    {
        /// <summary>It is walking about on its own feet now (not aboard, not driving).</summary>
        bool OnItsFeet { get; }
        /// <summary>Where it was asked to walk this frame, whatever its hands are doing.</summary>
        Vector2 AskedMove { get; }
        bool Swimming { get; }
        Vector2 FacingUnit { get; }
        void Guide(Vector2 move, Vector2? shift);
        void EndGuide();
    }

    /// <summary>The hands of that figure: which of them goes.</summary>
    internal interface IReachingHands
    {
        CarryHandSide HandFor(in HandReach reach, float towardDegrees);
    }
}
