using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>A long tool carried on the back</b> (the rod, the shovel), so that both hands can take other things. One at a
    /// time. It is still carried: it is in no hand slot, and it comes to a hand before it is used.
    /// </summary>
    public interface IToolsOnBack
    {
        /// <summary>The tool on the back, or null.</summary>
        ICarriable OnBack { get; }

        /// <summary>The tool in a hand that would go on the back to make room for a load of this kind, or null when
        /// nothing would help or nothing is in the way.</summary>
        ICarriable GivesWayTo(HandLoad load, bool bothHands);

        /// <summary>A hand is free to take the tool on the back.</summary>
        bool CanTakeDown { get; }

        /// <summary>He is reaching for the tool on his back, or straightening with it.</summary>
        bool IsTakingDown { get; }

        /// <summary>His hand goes to his back and brings the tool. False when it cannot (nothing there, no hand free, he
        /// is already reaching for something). Without a body to show it, it is in the hand at once.</summary>
        bool TakeDown();
    }

    /// <summary>What stands on a deck because the body that carries it on the back stands there, for the save only.</summary>
    public interface ICarriedAboard
    {
        bool TryBackToolOn(IDeckSetDown deck, out ISavedCarriable tool, out Vector3 spotRigLocal, out float bearingDegrees);
    }

    /// <summary>The questions about it that need no body: asked of one carrier, null-safe.</summary>
    public static class ToolsOnBack
    {
        /// <summary>The hands of the figure the press belongs to.</summary>
        public static ICarrier ActingHands => InteractActorProbe.Has ? HandActs.HandsOf(InteractActorProbe.Current) : null;

        public static bool Has(ICarrier hands, string defId)
            => !string.IsNullOrEmpty(defId) && hands is IToolsOnBack back && back.OnBack != null
               && string.Equals(back.OnBack.DefId, defId, System.StringComparison.Ordinal);

        /// <summary>In a hand or on the back.</summary>
        public static bool Carries(ICarrier hands, string defId) => CarriedItem.InHand(hands, defId) || Has(hands, defId);

        /// <summary>On the back, and a hand is free for it.</summary>
        public static bool IsToHand(ICarrier hands, string defId) => Has(hands, defId) && ((IToolsOnBack)hands).CanTakeDown;

        /// <summary>For a press that needs the tool: when it is on the back and a hand is free, the hand brings it first and
        /// the same press is made again when it is there. True = the press waits.</summary>
        public static bool TakeDownFirst(in InteractActor actor, ICarrier hands, string defId)
        {
            if (!IsToHand(hands, defId) || !((IToolsOnBack)hands).TakeDown()) return false;
            IHandFigure figure = HandActs.FigureOf(actor);
            if (figure == null || !figure.IsReaching) return false;   // it is in his hand already
            figure.RememberPress(InteractResolver.DefaultFacingArcDegrees);
            return true;
        }

        public static bool MakesRoom(ICarrier hands, HandLoad load, bool bothHands)
            => hands is IToolsOnBack back && back.GivesWayTo(load, bothHands) != null;
    }
}
