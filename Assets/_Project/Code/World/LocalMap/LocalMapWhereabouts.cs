using System;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>Where she is in the map's eyes: on land, a wharf or a float, or not.</summary>
    public enum LocalMapStanding { Ashore, Aboard, InTheWater }

    /// <summary>Where the mark belongs on the local map.</summary>
    public readonly struct LocalMapSpot
    {
        /// <summary>There is a place to put the mark: where she stands ashore, or the shore she left.</summary>
        public readonly bool Known;
        public readonly Vector2 At;
        /// <summary>The way she faces, zero when that is not known.</summary>
        public readonly Vector2 Facing;
        /// <summary>The region <see cref="At"/> is in, and the one the map opens at. Off the shore it is the region
        /// she left, whichever she is in by now.</summary>
        public readonly string Region;
        public readonly LocalMapStanding Standing;

        public LocalMapSpot(bool known, Vector2 at, Vector2 facing, string region, LocalMapStanding standing)
        {
            Known = known;
            At = at;
            Facing = facing;
            Region = region;
            Standing = standing;
        }
    }

    /// <summary>
    /// <b>Where the player is, as far as a paper map may know: only where she last stood ashore.</b> On dry ground, a
    /// wharf or a float, on foot or at the wheel of a land vehicle, that is where she stands now. Aboard any boat, her own
    /// or one that carries her, and in the water, the mark stays at the shore she left, in the region she left, until she
    /// stands ashore again: nothing on the map changes with where the boat goes, so it is never a way to find one's way at sea.
    /// </summary>
    public sealed class LocalMapWhereabouts
    {
        // The shore is looked at this often, and remembered once she has stood on it for this many looks without
        // being put somewhere else: a spawn point she is taken from at once was never a shore she left.
        private const float LookSeconds = 0.25f, PutElsewhereMetres = 10f;
        private const int SureLooks = 4;

        private readonly Func<string> _region;
        private IDriveSeat _seat;
        private bool _carried;
        private string _shoreIn, _lookedIn, _setDownIn;
        private Vector2 _shoreAt, _lookedAt;
        private int _looks;
        private float _wait;

        public LocalMapWhereabouts(Func<string> region) => _region = region;

        /// <summary>The region she last stood ashore in, null before she has.</summary>
        public string ShoreRegion => _shoreIn;

        public void Listen()
        {
            EventBus.Subscribe<ControlModeChanged>(OnMode);
            EventBus.Subscribe<ActiveVehicleChanged>(OnVehicle);
            EventBus.Subscribe<CarriedAboardChanged>(OnCarried);
            EventBus.Subscribe<GameLoaded>(OnGameLoaded);
        }

        public void StopListening()
        {
            EventBus.Unsubscribe<ControlModeChanged>(OnMode);
            EventBus.Unsubscribe<ActiveVehicleChanged>(OnVehicle);
            EventBus.Unsubscribe<CarriedAboardChanged>(OnCarried);
            EventBus.Unsubscribe<GameLoaded>(OnGameLoaded);
        }

        private void OnVehicle(ActiveVehicleChanged e) => _seat = e.Seat;

        // Getting out is only a change of mode; nothing says the seat is empty.
        private void OnMode(ControlModeChanged e) { if (e.Mode != ControlMode.Driving) _seat = null; }

        // Somebody else's boat has her: her own controls still read as on foot.
        private void OnCarried(CarriedAboardChanged e) => _carried = e.Carried;

        // Another game: the shore of the last one is not hers.
        private void OnGameLoaded(GameLoaded e) => Forget();

        private void Forget()
        {
            _shoreIn = _setDownIn = null;
            _looks = 0;
        }

        /// <summary>Once a frame, also with the book shut.</summary>
        public void Tick(float seconds)
        {
            // Behind the title nobody has set foot anywhere yet.
            if (ShellFlow.AtTitle) { Forget(); return; }
            _wait -= seconds;
            if (_wait > 0f) return;
            _wait = LookSeconds;
            string region = _region();
            if (string.IsNullOrEmpty(region) || !StandsAshore(out Vector2 at, out _))
            {
                _looks = 0;
                if (InteractActorProbe.Has) SetDown(region);
                return;
            }
            bool stayed = _looks > 0 && region == _lookedIn && Vector2.Distance(at, _lookedAt) <= PutElsewhereMetres;
            _looks = stayed ? Mathf.Min(_looks + 1, SureLooks) : 1;
            _lookedAt = at;
            _lookedIn = region;
            if (_looks < SureLooks) return;
            _shoreAt = at;
            _shoreIn = region;
        }

        /// <summary>Before she has stood on any shore, the map is that of the region she was first seen in, and stays so.</summary>
        private void SetDown(string region)
        {
            if (string.IsNullOrEmpty(_setDownIn) && !string.IsNullOrEmpty(region)) _setDownIn = region;
        }

        private static bool OnABoat =>
            InteractActorProbe.Has && (InteractActorProbe.Current.Context & (InteractContext.OnDeck | InteractContext.AtHelm)) != 0;

        private bool StandsAshore(out Vector2 at, out Vector2 facing)
        {
            at = facing = Vector2.zero;
            if (_carried || OnABoat) return false;
            if (_seat != null && _seat.IsAlive && _seat.Root != null)
            {
                at = _seat.Root.position;
                facing = _seat.Root.up;
            }
            else
            {
                if (!InteractActorProbe.Has) return false;
                at = InteractActorProbe.Current.Position;
                facing = InteractActorProbe.Current.Facing;
            }
            // Wharves, floats and bridges count as ground here; wading and swimming do not.
            return StandableSurfaces.OnFootDepthNow(at) <= 0f;
        }

        public LocalMapSpot Now()
        {
            if (StandsAshore(out Vector2 at, out Vector2 facing)) return new LocalMapSpot(true, at, facing, _region(), LocalMapStanding.Ashore);
            bool aboard = _carried || OnABoat;
            if (!aboard && !InteractActorProbe.Has) return new LocalMapSpot(false, Vector2.zero, Vector2.zero, _shoreIn ?? _region(), LocalMapStanding.Ashore);
            LocalMapStanding standing = aboard ? LocalMapStanding.Aboard : LocalMapStanding.InTheWater;
            if (_shoreIn != null) return new LocalMapSpot(true, _shoreAt, Vector2.zero, _shoreIn, standing);
            SetDown(_region());
            return new LocalMapSpot(false, Vector2.zero, Vector2.zero, _setDownIn, standing);
        }
    }
}