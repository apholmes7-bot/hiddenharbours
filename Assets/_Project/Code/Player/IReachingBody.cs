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

        /// <summary>Both arms are round one load: no hand can go anywhere.</summary>
        bool ArmsFull { get; }

        /// <summary>Where the palm of the body drawn now comes to when the hand meets the thing: how far from the feet
        /// along the ground, and how far round to the hand's own side. False = no body to ask.</summary>
        bool TryPalmAtContact(in HandActDef.Row row, CarryHandSide hand, out float meters, out float turnDegrees);

        /// <summary>When this body's set-down clip lets go of a load for both arms, and when it ends (s).</summary>
        bool TrySetDownRelease(out float lets, out float ends);

        /// <summary>The load he takes now comes into his arms from there, over these seconds.</summary>
        void ComesFrom(IStandingPlace place, float seconds);

        /// <summary>The bucket he carries keeps showing what it showed, while a fish that is already in it is still in
        /// his hand to look at.</summary>
        void HoldBucketPicture(bool on);

        /// <summary>The rod or shovel in his hand that must go on his back before this reach, or null.</summary>
        ICarriable GivesWayTo(in HandReach reach);

        /// <summary>It leaves his hand for his back.</summary>
        void PutOnBack(ICarriable tool);
    }
}
