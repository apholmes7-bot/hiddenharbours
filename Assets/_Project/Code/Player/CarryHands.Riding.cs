using HiddenHarbours.Core;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// <b>What he carries while he rides.</b> Astride a quad, a trike or a dirt bike both his palms are on her grips and he
    /// is out in the open, so nothing is hidden that can be seen: the rod or the shovel goes on his back, and a pail hangs
    /// from the handlebar by the hand that held it. Anything else is put out of the picture, as at every other wheel.
    /// </summary>
    public sealed partial class CarryHands
    {
        private ICarriable _hungPail;

        private bool RidesAstride => _drive != null && _drive.RidesAstride;

        private void StowForTheRide()
        {
            if (RidesAstride && Slung == null) PutLongToolOnBack(atOnce: true);
        }

        private bool TryHangPail(ICarriable carried, CarryHandSide hand)
            => carried is CarriableBucket && RidesAstride && !_slots.SpansBoth
               && TryMeshFigurePose(carried, hand) && _pailMeshPosed && ReferenceEquals(_hungPail, carried);
    }
}
