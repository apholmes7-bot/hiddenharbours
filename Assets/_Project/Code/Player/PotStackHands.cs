using System;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Player
{
    /// <summary>
    /// <b>Stacking and taking his own pots</b>, beside his <see cref="CarryHands"/>. Near a stack spot (his deck's,
    /// or a wharf spot; <see cref="PotStackSpots"/>) with his hands free it offers "Take a pot": the top pot comes
    /// off into both arms. Carrying a pot near a spot with room it offers "Stack the pot". Everything it changes is
    /// the Core ledger (<see cref="PlayerPotStacks"/>); the stacks and the boat's load follow from that.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PotStackHands : MonoBehaviour, IInteractable
    {
        public const string StackLabel = "Stack the pot";
        public const string TakeLabel = "Take a pot";

        /// <summary>The picture of a carried pot by trap id (wired by the app from the trap's own art).</summary>
        public static Func<string, Sprite> TrapSprites;

        private CarryHands _hands;

        public CarryHands Hands => _hands != null ? _hands : (_hands = GetComponent<CarryHands>());

        private void OnEnable() => Interactables.Register(this);
        private void OnDisable() => Interactables.Unregister(this);

        /// <summary>The pot in his arms, or null.</summary>
        public CarriableTrap Carried
        {
            get
            {
                CarriedItem.Both(Hands, out ICarriable a, out ICarriable b);
                if (a is CarriableTrap ta && ta != null) return ta;
                if (b is CarriableTrap tb && tb != null) return tb;
                return null;
            }
        }

        private IPotStackSpot Spot => PotStackSpots.Nearest(transform.position);

        /// <summary>Put the pot in his arms on the nearest spot. Nothing changes on a refusal.</summary>
        public PotStackRefusal TryStackHeld() => TryStackHeld(Spot);

        public PotStackRefusal TryStackHeld(IPotStackSpot spot)
        {
            CarriableTrap pot = Carried;
            if (pot == null || PlayerPotStacks.State.Carried <= 0) return PotStackRefusal.NothingCarried;
            if (spot == null) return PotStackRefusal.NoSpot;
            PotStackRefusal why = PlayerPotStacks.TryStack(spot);
            if (why != PotStackRefusal.None) return why;
            Hands.TryStowInto(pot, transform);
            Destroy(pot.gameObject);
            return PotStackRefusal.None;
        }

        /// <summary>Take the top pot off the nearest spot into both arms. Nothing changes on a refusal.</summary>
        public PotStackRefusal TryTakeOne() => TryTakeOne(Spot);

        public PotStackRefusal TryTakeOne(IPotStackSpot spot)
        {
            if (spot == null) return PotStackRefusal.NoSpot;
            if (Carried != null || !HandsFree()) return PotStackRefusal.NothingCarried;
            PotStackRefusal why = PlayerPotStacks.TryTake(spot, out string trap);
            if (why != PotStackRefusal.None) return why;
            Sprite art = TrapSprites != null ? TrapSprites(trap) : null;
            CarriableTrap pot = CarriableTrap.Create(trap, art, null);
            pot.transform.position = transform.position;
            if (Hands.TryPickUp(pot) != CarryRefusal.None)
            {
                // His arms would not take it after all: it goes back on the stack it came off.
                PlayerPotStacks.TryStack(spot);
                Destroy(pot.gameObject);
                return PotStackRefusal.NothingCarried;
            }
            return PotStackRefusal.None;
        }

        private bool HandsFree()
        {
            CarryHands hands = Hands;
            if (hands == null) return false;
            HandSlots slots = hands.Slots;
            return slots == null ? !hands.IsCarrying : slots.CanTake(HandLoad.Container, true) == HandSlotRefusal.None;
        }

        // ---- IInteractable --------------------------------------------------------------------------------
        private bool Stacking => Carried != null;

        public string Id => Stacking ? "potstack.stack" : "potstack.take";
        public string VerbLabel => Stacking ? StackLabel : TakeLabel;
        public Vector2 WorldPosition
        {
            get
            {
                IPotStackSpot s = Spot;
                return s != null ? s.WorldPosition : (Vector2)transform.position;
            }
        }
        public float ReachMeters
        {
            get
            {
                IPotStackSpot s = Spot;
                return s != null ? s.ReachMeters : 0f;
            }
        }
        public int Priority => Stacking ? InteractPriority.Held : InteractPriority.Takeable;
        public InteractContext Contexts => InteractContext.OnFoot | InteractContext.OnDeck;
        public bool RequiresFacing => false;

        public bool IsAvailable
        {
            get
            {
                IPotStackSpot s = Spot;
                if (s == null || Hands == null) return false;
                if (Stacking) return PlayerPotStacks.State.CanStack(s.SpotId, s.Capacity) == PotStackRefusal.None;
                return HandsFree() && PlayerPotStacks.State.CanTake(s.SpotId) == PotStackRefusal.None;
            }
        }

        public void Interact(in InteractActor actor)
        {
            if (Stacking) TryStackHeld();
            else TryTakeOne();
        }
    }
}
