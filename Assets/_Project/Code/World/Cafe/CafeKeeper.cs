using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>A figure sent about by something other than its day's routine, for as long as it stands at its place in
    /// that day. Read by <see cref="NpcFigureStand"/>.</summary>
    public interface IFigureErrand
    {
        /// <summary>Where her feet are and which way she faces. False: her routine says.</summary>
        bool TryFeet(out Vector2 world, out float headingDegrees);

        /// <summary>The clip she plays; an unset scrub lets it run on the clock. False: her routine says.</summary>
        bool TryClip(out string stateKey, out float scrub01);
    }

    /// <summary>
    /// <b>The keeper's own serving, one step at a time.</b> Each step is worked out afresh from what is in her hands and
    /// what the room needs, so she and the player can work side by side: whatever the other has done meanwhile, she does
    /// the next sensible thing, and a bowl she no longer needs goes back. She moves over <see cref="CafeServing.Rules.Lane"/>
    /// at walking pace, and a thing changes place only when her hand is at it.
    /// </summary>
    public sealed class CafeKeeper
    {
        private readonly CafeServing.Rules _rules;
        private readonly CafeService _service;
        private readonly CafeTable[] _tables;
        private readonly Vector2[] _path = new Vector2[16];
        private int _pathCount, _pathAt;
        private CafeDeed _deed;
        private int _seat = -1;
        private float _heading, _reach = -1f;   // seconds into the reach; under 0 she is not reaching
        private bool _met, _going;
        private HandActDef.Row _way;
        private CafeThing _held;
        private int _coins;

        public CafeKeeper(CafeServing.Rules rules, CafeService service, CafeTable[] tables)
        {
            _rules = rules;
            _service = service;
            _tables = tables;
            Feet = rules.KeeperHome;
            _heading = 180f;
        }

        /// <summary>Metres east and north of the room's middle.</summary>
        public Vector2 Feet { get; private set; }
        public float Heading => _heading;
        public CafeThing Held => _held;
        public CafeDeed Deed => _deed;
        public int Seat => _seat;
        public bool Walking => _going;
        public bool Reaching => _reach >= 0f;
        /// <summary>At her own place with nothing in hand and nothing to do.</summary>
        public bool AtRest => _deed == CafeDeed.None && !_going && _held == CafeThing.None;
        public float Reach01 => _reach < 0f ? 0f : Mathf.Clamp01(_reach / _way.LengthSeconds);
        /// <summary>Her hands' movement now, as the table of hand movements has it.</summary>
        public ref readonly HandActDef.Row Way => ref _way;

        /// <summary>Her routine had her for a while (a talk, another place): she begins again from there.</summary>
        public void StandAt(Vector2 feet)
        {
            Feet = feet;
            _going = false;
            _reach = -1f;
            _deed = CafeDeed.None;
        }

        /// <summary>Let go of whatever she holds, unseen.</summary>
        public void EmptyHands()
        {
            _service.BringHome(_held, _coins);
            _held = CafeThing.None;
            _coins = 0;
            StandAt(_rules.KeeperHome);
        }

        /// <param name="helped">The player has lately lent a hand: she leaves him time.</param>
        /// <param name="mayBegin">There is time for another job before her day moves her on.</param>
        /// <param name="leavesIn">Seconds until the guest at each seat goes.</param>
        public void Step(float seconds, bool helped, bool playerBringsSoup, bool mayBegin, float[] leavesIn)
        {
            if (Reaching)
            {
                _reach += seconds;
                if (!_met && _reach >= _way.ContactSeconds)
                {
                    _met = true;
                    _service.Do(_deed, ref _held, ref _coins, _seat);
                }
                if (_reach < _way.LengthSeconds) return;
                _reach = -1f;
                _deed = CafeDeed.None;
            }
            if (!_going && _deed == CafeDeed.None) Choose(helped, playerBringsSoup, mayBegin, leavesIn);
            if (_going) Walk(seconds);
            if (!_going && _deed != CafeDeed.None && !Reaching)
            {
                // The player may have been quicker.
                if (!_service.Can(_deed, _held, _seat)) { _deed = CafeDeed.None; return; }
                _way = _rules.WayOf(_deed);
                _reach = 0f;
                _met = false;
            }
        }

        private void Choose(bool helped, bool playerBringsSoup, bool mayBegin, float[] leavesIn)
        {
            _seat = -1;
            int waits = mayBegin || _held != CafeThing.None ? Due(helped, playerBringsSoup, leavesIn) : -1;
            bool meal = _service.MealDue;
            switch (_held)
            {
                case CafeThing.FullBowl:
                    if (waits >= 0) ToSeat(CafeDeed.Serve, waits); else Go(meal ? CafeDeed.SetMeal : CafeDeed.PourBack);
                    return;
                case CafeThing.CleanBowl:
                    Go((waits >= 0 || meal) && _service.SoupLeft > 0 ? CafeDeed.Fill : CafeDeed.PutBowlBack);
                    return;
                case CafeThing.EatenBowl:
                    Go(CafeDeed.Wash);
                    return;
                case CafeThing.Coins: Go(CafeDeed.PutInTill); return;
            }
            if ((waits >= 0 || (meal && mayBegin)) && _service.CleanBowls > 0) { Go(CafeDeed.TakeBowl); return; }
            if (mayBegin)
            {
                float patience = helped ? _rules.ClearsForHelpSeconds : _rules.ClearsSeconds;
                for (int i = 0; i < _service.SeatCount; i++)
                {
                    if (_service.GuestAt(i) == CafeGuest.Eating || _service.GuestAt(i) == CafeGuest.Waiting || _service.GuestAt(i) == CafeGuest.Paying || _service.SecondsAt(i) < patience) continue;
                    if (_service.CoinsAt(i) > 0) { ToSeat(CafeDeed.TakeCoins, i); return; }
                    if (_service.GuestAt(i) == CafeGuest.Away && _service.Can(CafeDeed.Clear, _held, i)) { ToSeat(CafeDeed.Clear, i); return; }
                }
            }
            if ((Feet - _rules.KeeperHome).sqrMagnitude > 1e-4f) Head(_rules.KeeperHome, 180f);
            else _heading = 180f;
        }

        /// <summary>The guest she serves next, or -1: at once as a rule; with help about, only when he would otherwise go
        /// without, and not while the player has a bowl of soup on the way.</summary>
        private int Due(bool helped, bool playerBringsSoup, float[] leavesIn)
        {
            int best = -1;
            for (int i = 0; i < _service.SeatCount; i++)
            {
                if (_service.GuestAt(i) != CafeGuest.Waiting || _service.BowlAt(i) != CafeThing.None) continue;
                bool due = _service.SecondsAt(i) >= _rules.ServesAfterSeconds;
                if (helped || playerBringsSoup) due = leavesIn[i] <= _rules.StepsInBeforeLeavingSeconds && !playerBringsSoup;
                if (due && (best < 0 || leavesIn[i] < leavesIn[best])) best = i;
            }
            return best;
        }

        private void Go(CafeDeed deed)
        {
            _deed = deed;
            CafePost post = _rules.PostFor(deed);
            Head(post.Stand, post.HeadingDegrees);
        }

        private void ToSeat(CafeDeed deed, int seat)
        {
            _deed = deed;
            _seat = seat;
            CafePlaces.SeatPost(_rules, _tables, seat, out Vector2 stand, out float heading);
            Head(stand, heading);
        }

        private float _facesThere;

        private void Head(Vector2 to, float heading)
        {
            _pathCount = CafePlaces.WriteWay(_rules.Lane, Feet, to, _path);
            _pathAt = 1;
            _facesThere = heading;
            _going = true;
        }

        private void Walk(float seconds)
        {
            float left = _rules.KeeperWalkMetresPerSecond * seconds;
            while (_pathAt < _pathCount)
            {
                Vector2 to = _path[_pathAt] - Feet;
                float far = to.magnitude;
                if (far > 1e-3f) _heading = Mathf.Repeat(Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg, 360f);
                if (far > left) { Feet += to * (left / far); return; }
                Feet = _path[_pathAt++];
                left -= far;
            }
            _going = false;
            _heading = _facesThere;
        }
    }

    /// <summary>Where things are in the room: pure sums over the cafe's own data.</summary>
    public static class CafePlaces
    {
        public static void Find(CafeTable[] tables, int seat, out CafeTable table, out CafeSeat chair)
        {
            foreach (CafeTable t in tables)
            {
                if (seat < t.Seats.Length) { table = t; chair = t.Seats[seat]; return; }
                seat -= t.Seats.Length;
            }
            throw new System.ArgumentOutOfRangeException(nameof(seat));
        }

        /// <summary>Where a guest's bowl lies.</summary>
        public static Vector2 Bowl(CafeServing.Rules rules, CafeTable[] tables, int seat)
        {
            Find(tables, seat, out CafeTable t, out CafeSeat s);
            return t.Position + s.FromTable + Core.SeatSorting.Ahead(s.HeadingDegrees) * rules.BowlFromSeat;
        }

        /// <summary>Where one stands to serve it: on the aisle's side of the table.</summary>
        public static void SeatPost(CafeServing.Rules rules, CafeTable[] tables, int seat, out Vector2 stand, out float heading)
        {
            Find(tables, seat, out CafeTable t, out _);
            bool aisleIsNorth = t.Position.y < rules.AisleNorth;
            Vector2 bowl = Bowl(rules, tables, seat);
            stand = bowl + new Vector2(0f, aisleIsNorth ? rules.StandFromBowl : -rules.StandFromBowl);
            heading = aisleIsNorth ? 180f : 0f;
        }

        /// <summary>From one spot to another: straight to the lane, along it, and straight off it. Returns the points.</summary>
        public static int WriteWay(Vector2[] lane, Vector2 from, Vector2 to, Vector2[] into)
        {
            int n = 0;
            into[n++] = from;
            Nearest(lane, from, out int a, out Vector2 on);
            Nearest(lane, to, out int b, out Vector2 off);
            if ((to - from).sqrMagnitude > 1e-4f)
            {
                into[n++] = on;
                for (int i = a; i < b; i++) into[n++] = lane[i + 1];
                for (int i = a; i > b; i--) into[n++] = lane[i];
                into[n++] = off;
            }
            into[n++] = to;
            return n;
        }

        private static void Nearest(Vector2[] lane, Vector2 p, out int segment, out Vector2 at)
        {
            segment = 0;
            at = lane[0];
            float best = float.MaxValue;
            for (int i = 0; i + 1 < lane.Length; i++)
            {
                Vector2 d = lane[i + 1] - lane[i];
                Vector2 q = lane[i] + d * Mathf.Clamp01(Vector2.Dot(p - lane[i], d) / d.sqrMagnitude);
                float far = (q - p).sqrMagnitude;
                if (far < best - 1e-6f) { best = far; segment = i; at = q; }
            }
        }
    }
}
