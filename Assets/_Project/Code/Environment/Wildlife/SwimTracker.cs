using System;
using HiddenHarbours.Core;
using static System.Math;

namespace HiddenHarbours.Environment
{
    /// <summary>Follows every animal of one place from frame to frame, between the timetable and the
    /// frights. Frights are decided on a half-second grid of flow time. A slow frame makes up the half
    /// seconds it missed, so a stall never puts a fleeing animal back on its way. What is shown glides
    /// between decisions, and swims back onto the timetable instead of jumping to it.</summary>
    public sealed class SwimTracker
    {
        public const double Tick = .5;

        struct Slot
        {
            public SwimAvoidance Memory;
            public SwimPose From, Shown;
            public SwimPoint Lead;
            // What is left between the picture and the timetable after a fright, and how long it takes.
            public SwimPoint Shift;
            public double Sunk, Turned, Since, Settle;
            public bool Active, Judged;
        }

        readonly SwimPlaceDef _place;
        readonly SeaMammalDef _animal;
        readonly SwimRoute _route;
        readonly Func<double, double> _level, _sea;
        readonly Func<SwimPoint, double> _bed;
        readonly Func<int, bool> _closed;
        readonly SwimPose[] _wanted;
        readonly Slot[] _slots;
        double _tick, _flow, _hour;
        bool _running;

        public SwimTracker(SwimPlaceDef place, GameConfig config, Func<double, double> level,
            Func<double, double> sea, Func<SwimPoint, double> bed, Func<int, bool> closed)
        {
            _place = place;
            _animal = place.Species;
            _route = new SwimRoute(place, config);
            _level = level;
            _sea = sea;
            _bed = bed;
            _closed = closed;
            _wanted = new SwimPose[_animal.Slots.Length];
            _slots = new Slot[_wanted.Length * place.Groups.Length];
        }

        public int Count => _place.Groups.Length * _wanted.Length;

        public void Reset()
        {
            Array.Clear(_slots, 0, _slots.Length);
            _running = false;
        }

        /// <summary>False after a sleep, a load or any other jump: then nothing of the past holds.</summary>
        public bool Continues(double flow, double hour) => _running && flow >= _flow && hour >= _hour
            && flow - _flow <= _animal.CatchUpSeconds && hour - _hour <= _animal.CatchUpSeconds;

        public bool Due(double flow) => !_running || flow - _tick >= Tick;

        public SwimMode Mode(int key) => _slots[key].Memory.Mode;

        public bool TryGet(int key, out SwimPose pose)
        {
            ref Slot slot = ref _slots[key];
            pose = slot.Shown;
            return slot.Active;
        }

        public void Advance(int seed, double flow, double hour, SwimHull[] boats, int count)
        {
            if (!_running)
            {
                _tick = flow;
                Decide(seed, flow, hour, boats, count);
                _running = true;
            }
            while (flow - _tick >= Tick)
            {
                double next = _tick + Tick, ago = flow - next;
                // The hulls are where they are now. Take them back to where they were then.
                Sail(boats, count, -ago);
                Decide(seed, next, hour - ago, boats, count);
                Sail(boats, count, ago);
                _tick = next;
            }
            _flow = flow;
            _hour = hour;
            double level = _level(hour);
            for (int g = 0; g < _place.Groups.Length; g++)
            {
                int n = _route.Sample(seed, _place.Groups[g], flow, hour, level, _sea, _level, _wanted);
                for (int i = 0; i < _wanted.Length; i++)
                {
                    ref Slot slot = ref _slots[g * _wanted.Length + i];
                    if (!Keeps(ref slot, i, n)) continue;
                    // It came onto its way since the last decision.
                    if (!slot.Active) Start(ref slot, i, flow, level, boats, count);
                    slot.Shown = Show(ref slot, Want(i, flow), flow, level, boats, count);
                }
            }
        }

        static void Sail(SwimHull[] boats, int count, double seconds)
        {
            for (int i = 0; i < count; i++) boats[i].Centre += boats[i].Velocity * seconds;
        }

        // A frightened animal finishes its escape although its pass is over.
        bool Keeps(ref Slot slot, int i, int n)
        {
            if (i < n && (_wanted[i].Present || (slot.Active && slot.Memory.Mode != SwimMode.Calm))) return true;
            slot = default;
            return false;
        }

        // While its water is shut an animal makes no rise there. It swims on beneath.
        SwimPose Want(int i, double at)
        {
            SwimPose want = _wanted[i];
            if (_closed(want.Mark)) Dip(ref want, _animal.Travel.Depth[0], at);
            return want;
        }

        void Start(ref Slot slot, int i, double at, double level, SwimHull[] boats, int count)
        {
            slot.From = Want(i, at);
            slot.Memory.Step(_place, i, slot.From, boats, count, Tick, level, _bed);
            slot.Active = true;
        }

        void Decide(int seed, double at, double hour, SwimHull[] boats, int count)
        {
            double level = _level(hour);
            for (int g = 0; g < _place.Groups.Length; g++)
            {
                int n = _route.Sample(seed, _place.Groups[g], at, hour, level, _sea, _level, _wanted);
                for (int i = 0; i < _wanted.Length; i++)
                {
                    ref Slot slot = ref _slots[g * _wanted.Length + i];
                    if (!Keeps(ref slot, i, n)) continue;
                    if (!slot.Active) { Start(ref slot, i, at, level, boats, count); continue; }
                    SwimPose want = Want(i, at);
                    SwimPose shown = Show(ref slot, want, at, level, boats, count);
                    SwimPoint was = slot.Memory.Pose.Position;
                    bool fled = slot.Memory.Mode != SwimMode.Calm;
                    slot.Memory.Step(_place, i, want, boats, count, Tick, level, _bed);
                    slot.From = shown;
                    slot.Lead = slot.Memory.Pose.Position - was;
                    if (fled && slot.Memory.Mode == SwimMode.Calm) Rejoin(ref slot, shown, want, at);
                }
            }
        }

        // The last few metres back onto the timetable, no faster than the return itself.
        void Rejoin(ref Slot slot, SwimPose shown, SwimPose want, double at)
        {
            slot.Shift = shown.Position - want.Position;
            slot.Sunk = shown.Depth - want.Depth;
            slot.Turned = SwimRoute.Mod(shown.Heading - want.Heading + PI, 2 * PI) - PI;
            slot.Since = at;
            slot.Settle = 1.5 * Max(Max(slot.Shift.Length / (_animal.ReturnSpeed - _animal.Cruise),
                Abs(slot.Sunk) / _animal.SinkSpeed), Abs(slot.Turned) / _animal.TurnRate);
        }

        /// <summary>Makes it the picture of an animal swimming under the water, where it is.</summary>
        public void Dip(ref SwimPose pose, double depth, double at)
        {
            pose.Stroke = SwimStroke.Travel;
            pose.Moment = false;
            pose.Depth = depth;
            pose.Frame = Beat(at);
        }

        int Beat(double at) => (int)SwimRoute.Mod(at * 1000 / _animal.Travel.Milliseconds, _animal.Travel.Depth.Length);

        SwimPose Show(ref Slot slot, SwimPose want, double at, double level, SwimHull[] boats, int count)
        {
            SwimPose pose = want;
            if (slot.Memory.Mode == SwimMode.Calm)
            {
                // Judge a rise once, on its first frame. A boat that turns or hurries later on may still
                // frighten the animal, but does not call back a roll that has begun.
                if (!want.Surface) slot.Judged = false;
                else if (!slot.Judged)
                {
                    slot.Judged = true;
                    slot.Memory.Judge(_animal, boats, count, want);
                }
                if (want.Mark >= 0 && (!want.Surface || slot.Memory.Hold))
                {
                    // Stay under for the length of the roll, from its first depth to its last.
                    SwimClip roll = _animal.Clip(_place.Marks[want.Mark].Stroke);
                    double[] depths = roll.Depth;
                    double done = 1 - want.Left / roll.Seconds;
                    double depth = depths[0] + (depths[depths.Length - 1] - depths[0]) * Clamp(done, 0, 1);
                    Dip(ref pose, Min(depth, _animal.Room(level, _bed(want.Position))), at);
                }
                double left = slot.Settle > 0 ? 1 - SwimRoute.Smooth((at - slot.Since) / slot.Settle) : 0;
                if (left > 0)
                {
                    pose.Position += slot.Shift * left;
                    pose.Heading = SwimRoute.Mod(pose.Heading + slot.Turned * left, 2 * PI);
                    if (!pose.Surface) pose.Depth += slot.Sunk * left;
                }
                return pose;
            }
            slot.Judged = false;
            // The decision stands at the tick. Its last stride carries the picture on to the next one,
            // and on a sharp turn the picture rounds the corner rather than hurry.
            double u = Clamp((at - _tick) / Tick, 0, 1), reach = Max(_animal.FleeSpeed, _animal.ReturnSpeed) * Tick;
            pose = slot.Memory.Pose;
            SwimPoint go = pose.Position + slot.Lead - slot.From.Position;
            pose.Position = slot.From.Position + go * (u * Min(1, reach / Max(go.Length, 1e-9)));
            pose.Depth = slot.From.Depth + (pose.Depth - slot.From.Depth) * u;
            double turn = SwimRoute.Mod(pose.Heading - slot.From.Heading + PI, 2 * PI) - PI;
            pose.Heading = SwimRoute.Mod(slot.From.Heading + turn * u, 2 * PI);
            pose.Faint = 0;
            if (pose.Stroke == SwimStroke.Travel) pose.Frame = Beat(at);
            else if (!pose.Surface && slot.Memory.Mode == SwimMode.Veer)
                pose.Frame = _animal.Clip(pose.Stroke).Frame(Max(0, slot.Memory.Elapsed - Tick * (1 - u)));
            return pose;
        }
    }
}
