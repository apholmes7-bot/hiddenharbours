using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>Where the mark belongs on the local map.</summary>
    public readonly struct LocalMapSpot
    {
        /// <summary>There is a place to put the mark: where she stands, or the shore she left.</summary>
        public readonly bool Known;
        public readonly Vector2 At;
        /// <summary>The way she faces, zero when that is not known.</summary>
        public readonly Vector2 Facing;
        /// <summary>She is on a boat, so <see cref="At"/> is only where she stepped aboard.</summary>
        public readonly bool Aboard;
        /// <summary>The boat is no longer lying where she stepped aboard. Never said of a region she came to by boat: tied up
        /// or not, the map cannot tell there.</summary>
        public readonly bool AtSea;

        public LocalMapSpot(bool known, Vector2 at, Vector2 facing, bool aboard, bool atSea)
        {
            Known = known;
            At = at;
            Facing = facing;
            Aboard = aboard;
            AtSea = atSea;
        }
    }

    /// <summary>
    /// <b>Where the player is, as far as a paper map may know.</b> On foot, indoors and at the wheel of a land
    /// vehicle that is where she stands. <b>On a boat the map does not follow her</b>: the mark stays at the place
    /// she stepped aboard, whatever the boat does after, so the map is never a way to find one's way at sea.
    /// </summary>
    public sealed class LocalMapWhereabouts
    {
        /// <summary>Farther than this from the place she boarded, the boat has left it.</summary>
        public const float LeftMetres = 15f;
        // Further from her last step than this, she was put aboard, not walking there.
        private const float StepMetres = 10f;

        private readonly System.Func<string> _region;
        private IDriveSeat _seat;
        private bool _boarded, _unsure;
        private Vector2 _boardedAt;
        private string _boardedIn;

        public LocalMapWhereabouts(System.Func<string> region) => _region = region;

        public void Listen()
        {
            EventBus.Subscribe<ControlModeChanged>(OnMode);
            EventBus.Subscribe<ActiveVehicleChanged>(OnVehicle);
        }

        public void StopListening()
        {
            EventBus.Unsubscribe<ControlModeChanged>(OnMode);
            EventBus.Unsubscribe<ActiveVehicleChanged>(OnVehicle);
        }

        private void OnVehicle(ActiveVehicleChanged e) => _seat = e.Seat;

        private void OnMode(ControlModeChanged e)
        {
            // Getting out is only a change of mode; nothing says the seat is empty.
            if (e.Mode != ControlMode.Driving) _seat = null;
            if (e.Mode == ControlMode.OnFoot || e.Mode == ControlMode.Driving) { _boarded = false; return; }
            // The actor is still the last frame's: ashore only when this is the step from the shore to the boat.
            if (!InteractActorProbe.Has || InteractActorProbe.Current.Context != InteractContext.OnFoot) return;
            _boardedAt = InteractActorProbe.Current.Position;
            _boardedIn = _region();
            _boarded = _unsure = true;
        }

        /// <summary>Once a frame, also with the book shut: her first place aboard shows whether she stepped there from
        /// the shore or was put there.</summary>
        public void Tick()
        {
            if (!_unsure || !Aboard) return;
            _unsure = false;
            _boarded &= Vector2.Distance(InteractActorProbe.Current.Position, _boardedAt) <= StepMetres;
        }

        private static bool Aboard =>
            InteractActorProbe.Has && (InteractActorProbe.Current.Context & (InteractContext.OnDeck | InteractContext.AtHelm)) != 0;

        public LocalMapSpot Now()
        {
            Tick();
            InteractActor actor = InteractActorProbe.Current;
            if (Aboard)
            {
                bool known = _boarded && _boardedIn == _region();
                bool away = known && Vector2.Distance(actor.Position, _boardedAt) > LeftMetres;
                return new LocalMapSpot(known, _boardedAt, Vector2.zero, true, away);
            }

            if (_seat != null && _seat.IsAlive && _seat.Root != null)
                return new LocalMapSpot(true, _seat.Root.position, _seat.Root.up, false, false);
            return InteractActorProbe.Has ? new LocalMapSpot(true, actor.Position, actor.Facing, false, false) : default;
        }
    }
}