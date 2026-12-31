using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// The one way fish go into and out of a freezer, for every freezer. In: the fish in his hand, then the
    /// bucket he is carrying, then the bucket on his belt. Out, when he has nothing to put in: into the bucket
    /// he is carrying, or the one on his belt when he carries none. Every fish is moved singly, out of one
    /// place only once the other has taken it, so a full freezer or a full bucket leaves the rest where it was.
    /// </summary>
    internal static class FreezerExchange
    {
        internal const string PutLabel = "Put it in the freezer";
        internal const string TakeLabel = "Take from the freezer";
        internal const string UseLabel = "Use the freezer";

        private enum Offer { None, Put, Take }

        // What his hands ask of it. The belt bucket asks nothing: it is always on him.
        private static Offer Asked(IHold freezer)
        {
            bool room = freezer.UsedUnits < freezer.CapacityUnits;
            if (ClamBucket.HeldCatch() != null) return room ? Offer.Put : Offer.None;
            if (!ClamBucket.CarryingAPail(out ICarriable carried) || !(carried is IHold pail)) return Offer.None;
            if (pail.UsedUnits > 0) return room ? Offer.Put : Offer.None;
            return freezer.UsedUnits > 0 ? Offer.Take : Offer.None;
        }

        /// <summary>Ahead of setting down what he carries while the two have something to give each other.</summary>
        internal static int Priority(IHold freezer)
            => Asked(freezer) == Offer.None ? InteractPriority.Fixture : InteractPriority.NearContainer;

        internal static string Label(IHold freezer)
        {
            Offer asked = Asked(freezer);
            return asked == Offer.Put ? PutLabel : asked == Offer.Take ? TakeLabel : UseLabel;
        }

        /// <summary>A fish in his hand is put in by a tap, and a hold offers the other choices.</summary>
        // The hand goes to the chest whenever a press on it would move anything.
        internal static bool TryReach(IHold freezer, IInteractable chest, in InteractActor actor, out HandReach reach)
        {
            reach = default;
            Offer asked = Asked(freezer);
            var hands = HandActs.HandsOf(actor) as CarryHands;
            CarriableCatch fish = ClamBucket.HeldCatch();
            if (asked == Offer.Put && fish != null && fish.WouldTakePress(actor)) return false;
            if (asked == Offer.None && (fish != null || (freezer.UsedUnits == 0 && !BeltHasCatch(hands)))) return false;
            HandMove move = asked == Offer.Put || (asked == Offer.None && fish == null && BeltHasCatch(hands)) ? HandMove.Put : HandMove.Take;
            reach = fish == null && TryAcross(hands, freezer, move, out CatchItem across)
                ? new HandReach(move, HandPlace.Waist, chest.WorldPosition, in across)
                : new HandReach(move, HandPlace.Waist, chest.WorldPosition, fish);
            return true;
        }

        // The first of what the press will move, and only when it will move one.
        private static bool TryAcross(CarryHands hands, IHold freezer, HandMove move, out CatchItem item)
        {
            item = default;
            if (hands == null || !hands.TryGetComponent(out ClamBucket belt)) return false;
            IHold pail = PailIn(hands);
            IHold from = move == HandMove.Take ? freezer : pail != null && pail.UsedUnits > 0 ? pail : belt;
            IHold into = move == HandMove.Put ? freezer : pail ?? belt;
            if (from.Items.Count == 0 || into.UsedUnits >= into.CapacityUnits) return false;
            item = from.Items[0];
            return true;
        }

        private static bool BeltHasCatch(CarryHands hands)
            => hands != null && hands.TryGetComponent(out ClamBucket belt) && belt.UsedUnits > 0;

        internal static bool LeftToTheFish(IHold freezer, in InteractActor actor)
            => Asked(freezer) == Offer.Put && ClamBucket.HeldCatch() is CarriableCatch fish
               && fish.TakesPress(freezer as IInteractable, actor);

        /// <summary>Everything he has on him into the freezer. <paramref name="had"/>: was there anything?</summary>
        internal static int Deposit(ClamBucket belt, IHold freezer, out bool had)
        {
            belt.TryGetComponent(out CarryHands hands);
            IHold pail = PailIn(hands);
            bool fish = hands != null && hands.TryPeekHand(out _);
            had = fish || belt.UsedUnits > 0 || (pail != null && pail.UsedUnits > 0);
            int moved = fish && hands.TryGiveCatchTo(freezer) ? 1 : 0;
            if (pail != null) moved += Pour(pail, freezer);
            return moved + Pour(belt, freezer);
        }

        private static IHold PailIn(CarryHands hands) => hands != null ? hands.Slots.FirstOf(HandLoad.Container) as IHold : null;

        private static int Pour(IHold from, IHold to)
        {
            if (!(from is IHoldRemove source)) return 0;
            int moved = 0;
            for (int i = 0; i < from.Items.Count;)
            {
                if (to.TryAdd(from.Items[i]) && source.TryRemoveAt(i)) moved++;
                else i++;
            }
            return moved;
        }

        /// <summary>As many as the bucket has room for, back on the clock.</summary>
        internal static int Withdraw(ClamBucket belt, IHold freezer)
        {
            belt.TryGetComponent(out CarryHands hands);
            IHold into = PailIn(hands) ?? belt;
            SpoilContext spoil = SpoilContext.Capture();
            int taken = 0;
            for (int i = 0; i < freezer.Items.Count && into.UsedUnits < into.CapacityUnits;)
            {
                CatchItem it = freezer.Items[i];
                CatchItem thawed = it.WithFreshness(Freshness.WithMode(it.Freshness, spoil.NowGameSeconds,
                                                                       it.SpoilPerDay, spoil.SecondsPerDay,
                                                                       spoil.Policy, StorageMode.Ambient));
                if (into.TryAdd(thawed) && ((IHoldRemove)freezer).TryRemoveAt(i)) taken++;
                else i++;
            }
            return taken;
        }
    }
}
