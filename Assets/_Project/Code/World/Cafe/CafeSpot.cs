using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>A place in a cafe where a press does one deed of the serving: the clean bowls, the big pot, a seat's
    /// place at the table, the till, the sink. What it offers follows from what the hands hold.</summary>
    public sealed class CafeSpot : IInteractable, IHandAct, IStandingPlace
    {
        public enum Kind { Bowls, Pot, Seat, Till, Sink, Counter }

        private readonly CafeServing _home;
        private readonly Kind _kind;
        private readonly int _seat;
        private readonly string _id;

        internal CafeSpot(CafeServing home, Kind kind, int seat = -1)
        {
            _home = home;
            _kind = kind;
            _seat = seat;
            _id = "cafe." + kind.ToString().ToLowerInvariant() + (seat >= 0 ? "." + seat : "");
        }

        public Kind Which => _kind;
        public int Seat => _seat;

        /// <summary>The deed a press would do now, or none.</summary>
        public CafeDeed Offered
        {
            get
            {
                CafeService s = _home.Service;
                if (s == null || _home.PlayerEats) return CafeDeed.None;
                CafeThing held = _home.PlayersHeld;
                CafeDeed First(CafeDeed a, CafeDeed b) => s.Can(a, held, _seat) ? a : s.Can(b, held, _seat) ? b : CafeDeed.None;
                switch (_kind)
                {
                    case Kind.Bowls: return First(CafeDeed.TakeBowl, CafeDeed.PutBowlBack);
                    case Kind.Pot: return First(CafeDeed.Fill, CafeDeed.PourBack);
                    case Kind.Till: return First(CafeDeed.PutInTill, CafeDeed.PutInTill);
                    case Kind.Sink: return First(CafeDeed.Wash, CafeDeed.Wash);
                    case Kind.Counter: return First(CafeDeed.TakeMeal, CafeDeed.TakeMeal);
                    default:
                        CafeDeed deed = First(CafeDeed.Serve, CafeDeed.TakeCoins);
                        if (deed == CafeDeed.None) deed = First(CafeDeed.Clear, CafeDeed.Clear);
                        return deed;
                }
            }
        }

        public string Id => _id;
        public string VerbLabel => _home.Words.For(Offered);
        public Vector2 WorldPosition => _home.SpotWorld(_kind, _seat);
        public float ReachMeters => _home.Serving.ReachMetres;
        public int Priority => InteractPriority.ToolTarget;
        public InteractContext Contexts => InteractContext.OnFoot;
        public bool RequiresFacing => false;
        public bool IsAvailable => _home.PlayerInside && Offered != CafeDeed.None;

        bool IHandAct.TryHandReach(in InteractActor actor, int action, out HandReach reach)
        {
            reach = default;
            CafeDeed deed = Offered;
            if (deed == CafeDeed.None || _home.HandsBusy(HandActs.HandsOf(actor), deed)) return false;
            bool take = deed == CafeDeed.TakeBowl || deed == CafeDeed.TakeCoins || deed == CafeDeed.Clear || deed == CafeDeed.TakeMeal;
            bool coins = deed == CafeDeed.TakeCoins || deed == CafeDeed.PutInTill;
            reach = new HandReach(take ? HandMove.Take : HandMove.Put, HandPlace.Waist, WorldPosition, comesUp: true, bothArms: !coins,
                                  stands: coins || _home.Serving.ShowsItself(deed) ? null : this);
            if (!coins) reach = reach.By(_home.Serving.WayNameOf(deed));
            if (_home.TryStandFor(deed, out Vector2 feet, out float facing)) reach = reach.From(feet, facing);
            return true;
        }

        bool IStandingPlace.TryStand(out Vector2 drawn, out float heading)
        {
            heading = 0f;
            drawn = _home.PlaceOf(_kind, _seat);
            return true;
        }

        public void Interact(in InteractActor actor) => _home.PlayerDoes(Offered, _seat, HandActs.HandsOf(actor), this);
    }
}
