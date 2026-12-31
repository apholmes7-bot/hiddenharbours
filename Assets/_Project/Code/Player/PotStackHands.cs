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
    /// <summary>
    /// <b>The pictures of a carried pot</b>, wired by the app from the trap's own art: its flat sprite and the mesh
    /// dressing (<see cref="CarriableTrap.AttachMesh"/>). Art factories, the same for every player; no player state.
    /// </summary>
    public static class CarriedPotPictures
    {
        /// <summary>The flat picture of a carried pot by trap id (the fallback).</summary>
        public static Func<string, Sprite> Sprites;

        /// <summary>Dresses a carried pot in its trap mesh (null leaves the flat sprite).</summary>
        public static Action<CarriableTrap> Dresser;

        public static Sprite Sprite(string trapDefId) => Sprites != null ? Sprites(trapDefId) : null;

        public static void Dress(CarriableTrap pot) => Dresser?.Invoke(pot);
    }

    [DisallowMultipleComponent]
    public sealed class PotStackHands : MonoBehaviour, IInteractable, IMultiActionInteractable, IHandAct
    {
        public const string StackLabel = "Stack the pot";
        public const string TakeLabel = "Take a pot";
        public const string BringOutLabel = "Bring a pot out";

        /// <summary>The hands on this same player object (this component belongs to one player: each player has his own).</summary>
        public CarryHands Hands { get { return GetComponent<CarryHands>(); } }

        /// <summary>The key his pots are carried under in the ledger: his hands' save key (per player).</summary>
        public string CarrierKey
        {
            get
            {
                CarryHands hands = Hands;
                return hands != null ? hands.SaveKey : "";
            }
        }

        private void OnEnable() => Interactables.Register(this);
        private void OnDisable() => Interactables.Unregister(this);

        /// <summary>
        /// A pot in his arms that the ledger no longer has in his hands went over the side (set from his arms aboard
        /// a boat with no deck stack): its picture goes too. Two reads a frame, no allocation.
        /// </summary>
        private void LateUpdate()
        {
            if (PlayerPotStacks.State.CarriedBy(CarrierKey).Count > 0) return;
            CarriableTrap pot = Carried;
            if (pot == null) return;
            Hands.LetGoOfPot(pot, transform);
            Destroy(pot.gameObject);
        }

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
            if (pot == null || PlayerPotStacks.State.CarriedBy(CarrierKey).Count <= 0) return PotStackRefusal.NothingCarried;
            if (spot == null) return PotStackRefusal.NoSpot;
            PotStackRefusal why = PlayerPotStacks.TryStack(spot, CarrierKey);
            if (why != PotStackRefusal.None) return why;
            Hands.LetGoOfPot(pot, transform);
            Destroy(pot.gameObject);
            return PotStackRefusal.None;
        }

        /// <summary>Take the top pot off the nearest spot into both arms. Nothing changes on a refusal.</summary>
        public PotStackRefusal TryTakeOne() => TryTakeOne(Spot);

        public PotStackRefusal TryTakeOne(IPotStackSpot spot)
        {
            if (spot == null) return PotStackRefusal.NoSpot;
            if (Carried != null || !HandsFree()) return PotStackRefusal.NothingCarried;
            PotStackRefusal why = PlayerPotStacks.TryTake(spot, CarrierKey, out string trap);
            if (why != PotStackRefusal.None) return why;
            Sprite art = CarriedPotPictures.Sprite(trap);
            CarriableTrap pot = CarriableTrap.Create(trap, art, null);
            pot.transform.position = transform.position;
            CarriedPotPictures.Dress(pot);
            if (Hands.TryPickUp(pot) != CarryRefusal.None)
            {
                // His arms would not take it after all: it goes back on the stack it came off.
                PlayerPotStacks.TryStack(spot, CarrierKey);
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
            return slots == null ? !hands.IsCarrying : slots.CanTake(HandLoad.Container, true) == HandSlotRefusal.None
                                                       || hands.GivesWayTo(HandLoad.Container, true) != null;
        }

        /// <summary>
        /// "Bring a pot out": one of his locker pots onto the nearest wharf spot's stack, by his own act. Each press
        /// brings one (the interaction system fires a held key once). Nothing changes on a refusal.
        /// </summary>
        public PotStackRefusal TryBringOut() => TryBringOut(Spot);

        public PotStackRefusal TryBringOut(IPotStackSpot spot)
        {
            if (spot == null || Carried != null) return PotStackRefusal.NoSpot;
            return PlayerPotStacks.TryBringOut(GameServices.Save?.Current, spot);
        }

        // ---- IInteractable / IMultiActionInteractable ------------------------------------------------------
        private enum Act { None, Stack, Take, BringOut }

        private bool Stacking => Carried != null;

        private bool CanTakeHere(IPotStackSpot s)
            => s != null && HandsFree() && PlayerPotStacks.State.CanTake(s.SpotId) == PotStackRefusal.None;

        private static bool CanBringOutHere(IPotStackSpot s)
            => s != null && !s.IsDeck && PlayerPotStacks.CanBringOut(GameServices.Save?.Current, s) == PotStackRefusal.None;

        /// <summary>The <paramref name="index"/>th action offered here right now: only the ones that can be done.</summary>
        private Act ActionAt(int index)
        {
            IPotStackSpot s = Spot;
            if (s == null || Hands == null) return Act.None;
            if (Stacking)
                return index == 0 && PlayerPotStacks.State.CanStack(s.SpotId, s.Capacity, CarrierKey) == PotStackRefusal.None
                    ? Act.Stack : Act.None;
            int n = 0;
            if (CanTakeHere(s) && n++ == index) return Act.Take;
            if (CanBringOutHere(s) && n++ == index) return Act.BringOut;
            return Act.None;
        }

        public int ActionCount
        {
            get
            {
                int n = 0;
                while (n < 2 && ActionAt(n) != Act.None) n++;
                return n;
            }
        }

        public string ActionLabel(int index) => LabelOf(ActionAt(index));
        public bool ActionAvailable(int index) => ActionAt(index) != Act.None;
        public void Interact(in InteractActor actor, int index) => Do(ActionAt(index));

        /// <summary>One pot's place on a stack, while his arms are at it.</summary>
        private sealed class Place : IStandingPlace
        {
            public IPotStackSpot Spot;
            public int Index;
            public bool TryStand(out Vector2 drawn, out float heading)
            {
                drawn = default; heading = 0f;
                return Spot is { IsLive: true } && Spot.TryPlace(Index, out _, out drawn, out heading);
            }
        }

        private readonly Place _place = new Place();

        /// <summary>Up to the stack with both arms: the pot goes from them onto it, or off it into them. The bottom ones
        /// he bends to; the others are at his chest. One out of the locker is seen only once it stands there.</summary>
        bool IHandAct.TryHandReach(in InteractActor actor, int action, out HandReach reach)
        {
            reach = default;
            Act a = ActionAt(Mathf.Max(0, action));
            IPotStackSpot spot = Spot;
            if (a == Act.None || spot == null) return false;
            int count = PlayerPotStacks.State.CountAt(spot.SpotId);
            _place.Spot = spot;
            _place.Index = a == Act.Take ? count - 1 : count;
            if (!spot.TryPlace(_place.Index, out Vector2 column, out Vector2 pot, out _)) return false;
            HandPlace place = pot.y - column.y < 0.01f ? HandPlace.Ground : HandPlace.Waist;
            if (a == Act.BringOut) reach = new HandReach(HandMove.Put, place, column, comesUp: true);
            else reach = new HandReach(a == Act.Take ? HandMove.Take : HandMove.Put, place, column, a == Act.Stack ? Carried : null,
                                       bothArms: true, stands: _place);
            return true;
        }

        private static string LabelOf(Act a) => a switch
        {
            Act.Stack => StackLabel,
            Act.Take => TakeLabel,
            Act.BringOut => BringOutLabel,
            _ => "",
        };

        private void Do(Act a)
        {
            if (a == Act.Stack) TryStackHeld();
            else if (a == Act.Take) TryTakeOne();
            else if (a == Act.BringOut) TryBringOut();
        }

        public string Id => ActionAt(0) switch
        {
            Act.Stack => "potstack.stack",
            Act.BringOut => "potstack.bring_out",
            _ => "potstack.take",
        };

        public string VerbLabel
        {
            get
            {
                Act a = ActionAt(0);
                return a != Act.None ? LabelOf(a) : (Stacking ? StackLabel : TakeLabel);
            }
        }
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

        public bool IsAvailable => ActionAt(0) != Act.None;

        /// <summary>A plain press: the one action offered (with two, the chooser calls the indexed form).</summary>
        public void Interact(in InteractActor actor) => Do(ActionAt(0));
    }
}
