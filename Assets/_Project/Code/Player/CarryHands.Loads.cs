using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Player
{
    public sealed partial class CarryHands : ILoadHands
    {
        bool ILoadHands.HasRoomFor(int hands)
        {
            bool both = hands > 1;
            return _slots.CanTake(HandLoad.Container, both) == HandSlotRefusal.None || GivesWayTo(HandLoad.Container, both) != null;
        }

        void ILoadHands.SayFull() => EventBus.Publish(new DevNotice(CarryMath.Message(CarryRefusal.HandsFull)));

        ILooseLoad ILoadHands.TakeLoad(LoadLook look, Vector2 from)
        {
            if (look == null) return null;
            CarriableLoad load = CarriableLoad.Create(look, this);
            load.transform.position = from;
            if (TryPickUp(load) == CarryRefusal.None) return load;
            load.OnPlaced();
            return load;
        }

        ILooseLoad ILoadHands.LayLoad(LoadLook look, Vector2 at)
        {
            if (look == null) return null;
            CarriableLoad load = CarriableLoad.Create(look, this);
            load.transform.position = at;
            load.OnPlaced();
            return load;
        }
    }
}
