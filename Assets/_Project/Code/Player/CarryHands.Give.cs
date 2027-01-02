using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Player
{
    public sealed partial class CarryHands : IGivingHands
    {
        bool IGivingHands.TryTake(ICarriable thing) => TryPickUp(thing) == CarryRefusal.None;

        bool IGivingHands.TryGive(ICarriable thing, Transform holder) => TryStowInto(thing, holder);
    }
}
