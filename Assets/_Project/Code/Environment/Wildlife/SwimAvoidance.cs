using System;
using HiddenHarbours.Core;
using static System.Math;

namespace HiddenHarbours.Environment
{
    /// <summary>Plan-space swept hull. Matches GullFlush's default approach, with room for the
    /// animal and the remaining surface run. Kept here to avoid coupling Environment to Art.</summary>
    public struct SwimHull
    {
        public SwimPoint Centre, Bow, Velocity;
        public double HalfLength, HalfBeam;
        const double Moving = .15;

        public double Outline(SwimPoint point)
        {
            SwimPoint d = point - Centre;
            return new SwimPoint(Max(0, Abs(d.Dot(Bow)) - HalfLength),
                                 Max(0, Abs(d.Dot(Bow.Right)) - HalfBeam)).Length;
        }

        public bool Threatens(SwimPoint point, double half, double scale, int side, double extra,
            out double heading, out double ahead)
        {
            heading = ahead = 0;
            double speed = Velocity.Length;
            if (speed <= Moving) return false;
            SwimPoint normal = Velocity.Unit, d = point - Centre;
            double a = d.Dot(normal), l = d.Dot(normal.Right);
            double c = Abs(Bow.Dot(normal)), s = Abs(Bow.Dot(normal.Right));
            double ha = HalfLength * c + HalfBeam * s, hc = HalfLength * s + HalfBeam * c;
            double lead = (2 * HalfLength * (1.25 + 1.75 * Min(speed / 5, 1)) + speed * 2) * scale;
            ahead = a - ha;
            if (Abs(l) > hc + 2 + half || a < -ha - half || ahead > lead + half + speed * extra) return false;
            SwimPoint flee = normal.Right * (Abs(l) > 1e-6 ? Sign(l) : side) + normal * .35;
            heading = Atan2(flee.X, flee.Y);
            return true;
        }

        public double PathDistance(SwimPoint point)
        {
            double speed = Velocity.Length;
            if (speed <= Moving) return double.PositiveInfinity;
            SwimPoint d = point - Centre, v = Velocity.Unit;
            return (d - v * Clamp(d.Dot(v), -50, speed * 20 + HalfLength)).Length - HalfBeam;
        }

        public static SwimPoint Movement(SwimPoint delta, double seconds, double jumpSpeed)
            => seconds > 0 && delta.Length <= seconds * jumpSpeed ? delta * (1 / seconds) : default;
    }

    public enum SwimMode { Calm, Dive, Veer, Under, Return }

    /// <summary>One animal's transient fright. Step at half-second intervals. Discard on discontinuities.</summary>
    public struct SwimAvoidance
    {
        static readonly double[] Alternatives = { 0, .5, -.5, 1, -1, 1.6, -1.6, 2.4, -2.4, PI };
        public SwimPose Pose;
        public SwimMode Mode { get; private set; }
        public bool Hold { get; private set; }
        public double Shy { get; private set; }
        /// <summary>Seconds in this mode, at the last step.</summary>
        public double Elapsed => _time;
        bool _started, _wasSurface;
        double _time, _flee, _sink;
        SwimStroke _turn;

        void Enter(SwimMode mode) { Mode = mode; _time = 0; }
        void Veer()
        {
            _turn = Sin(_flee - Pose.Heading) > 0 ? SwimStroke.VeerRight : SwimStroke.VeerLeft;
            Enter(SwimMode.Veer);
        }

        static double Turn(double a, double b, double d)
            => SwimRoute.Mod(a + Clamp(SwimRoute.Mod(b - a + PI, 2 * PI) - PI, -d, d), 2 * PI);

        void Swim(SwimPlaceDef place, Func<SwimPoint, double> bed, double level, double to,
            double speed, double dt, bool straight = false)
        {
            var animal = place.Species;
            double turn = animal.TurnRate * dt;
            Pose.Heading = Turn(Pose.Heading, to, turn);
            foreach (double off in Alternatives)
            {
                double h = (straight ? to : Pose.Heading) + off;
                SwimPoint dir = SwimPoint.Forward(h);
                SwimPoint next = Pose.Position + dir * (speed * dt), ahead = Pose.Position + dir * animal.Length;
                if (level - bed(next) < animal.MinWater || level - bed(ahead) < animal.MinWater) continue;
                bool blocked = false;
                foreach (var box in place.KeepOff)
                    if (box.Contains(ahead)) { blocked = true; break; }
                if (blocked) continue;
                if (off != 0) Pose.Heading = Turn(Pose.Heading, h, turn * 2);
                Pose.Position = next;
                break;
            }
        }

        /// <summary>Would a rise from here come up beside a hull, or in front of one?</summary>
        public bool Blocked(SeaMammalDef animal, SwimHull[] boats, int count, SwimPose want)
        {
            double half = animal.Length / 2;
            SwimPoint run = SwimPoint.Forward(want.Heading) * want.Run;
            for (int i = 0; i < count; i++)
            {
                ref SwimHull hull = ref boats[i];
                for (int j = 0; j <= 4; j++)
                {
                    SwimPoint p = want.Position + run * (.25 * j);
                    if (hull.Outline(p) < animal.Clearance + half + .5 ||
                        hull.Threatens(p, half, animal.LeadScale, 1, want.Left, out _, out _)) return true;
                }
                if (Shy > 0 && hull.PathDistance(want.Position) < animal.PathClearance + half) return true;
            }
            return false;
        }

        /// <summary>Settles a rise on its first frame. The steps that follow keep to it, and a fright
        /// finds the animal rolling, so it sinks out of the roll.</summary>
        public void Judge(SeaMammalDef animal, SwimHull[] boats, int count, SwimPose want)
        {
            Hold = Blocked(animal, boats, count, want);
            _wasSurface = true;
            if (Hold) return;
            Pose.Stroke = want.Stroke;
            Pose.Frame = want.Frame;
        }

        void Travel(SeaMammalDef animal)
        {
            Pose.Stroke = SwimStroke.Travel;
            Pose.Frame = (int)SwimRoute.Mod(_time * 1000 / animal.Travel.Milliseconds, animal.Travel.Depth.Length);
            Pose.Moment = false;
        }

        public void Step(SwimPlaceDef place, int slot, SwimPose want, SwimHull[] boats, int count,
            double dt, double level, Func<SwimPoint, double> bed)
        {
            SeaMammalDef animal = place.Species;
            double half = animal.Length / 2, travel = animal.Travel.Depth[0];
            _time += dt;
            if (!_started)
            {
                _started = true;
                Pose = want;
                if (want.Surface && Blocked(animal, boats, count, want))
                {
                    Hold = true;
                    Pose.Stroke = SwimStroke.Travel;
                    Pose.Depth = travel;
                    Pose.Moment = false;
                }
            }
            Shy = Max(0, Shy - dt);
            double closest = double.PositiveInfinity;
            for (int i = 0; i < count; i++)
                if (boats[i].Threatens(Pose.Position, half, animal.LeadScale, slot % 2 == 0 ? 1 : -1,
                    0, out double heading, out double ahead) && ahead < closest)
                {
                    closest = ahead;
                    _flee = heading;
                }
            bool threat = closest < double.PositiveInfinity;
            bool begins = want.Surface && !_wasSurface;
            _wasSurface = want.Surface;
            if (Mode == SwimMode.Calm)
            {
                if (!want.Surface) Hold = false;
                else if (begins || (!Hold && !Pose.Surface)) Hold = Blocked(animal, boats, count, want);
                if (!threat)
                {
                    Pose = want;
                    if (Hold)
                    {
                        Travel(animal);
                        Pose.Depth = Min(travel, Max(.4, level - bed(Pose.Position) - animal.Belly - .3));
                    }
                    return;
                }
                // What it does now decides, not what it did at the last step. Out of a roll it sinks on
                // from where it is and from the frame now in view.
                if (want.Surface && !Hold)
                {
                    Pose = want;
                    Enter(SwimMode.Dive);
                }
                else
                {
                    if (!want.Surface) Pose.Depth = want.Depth;
                    Veer();
                }
            }
            if (threat) Shy = animal.ShySeconds;
            Pose.Moment = false;
            double water = Max(.4, level - bed(Pose.Position) - animal.Belly - .3);
            double step = animal.SinkSpeed * dt;
            if (Mode == SwimMode.Dive)
            {
                SwimClip clip = animal.Clip(Pose.Stroke);
                _sink += step;
                if (_time > 0) Swim(place, bed, level, Pose.Heading, clip.Speed, dt);
                if (dt * 1000 >= clip.Milliseconds) Pose.Frame = Min(clip.Depth.Length - 1, Pose.Frame + 1);
                Pose.Depth = Min(water, clip.Depth[Pose.Frame] + _sink);
                if (_sink >= animal.Sunk)
                {
                    _sink = 0;
                    Pose.Depth = Max(Pose.Depth, Min(water, travel));
                    Veer();
                }
                return;
            }

            if (Mode != SwimMode.Veer) Travel(animal);
            if (Mode == SwimMode.Return && threat) { Enter(SwimMode.Under); return; }
            Pose.Depth = Clamp(Min(water, animal.Deep), Pose.Depth - step, Pose.Depth + step);
            if (Mode == SwimMode.Veer)
            {
                SwimClip clip = animal.Clip(_turn);
                Pose.Stroke = _turn;
                Pose.Frame = clip.Frame(_time);
                Swim(place, bed, level, _flee, animal.FleeSpeed * .8, dt);
                if (_time >= clip.Seconds) Enter(SwimMode.Under);
            }
            else if (Mode == SwimMode.Under)
            {
                Swim(place, bed, level, _flee, animal.FleeSpeed, dt);
                bool clear = !threat;
                for (int i = 0; i < count; i++)
                    if (boats[i].PathDistance(Pose.Position) < animal.PathClearance + half) clear = false;
                if ((clear && _time > animal.UnderSeconds) || (!threat && _time > animal.GiveUpSeconds))
                    Enter(SwimMode.Return);
            }
            else
            {
                SwimPoint d = want.Position - Pose.Position;
                double speed = Min(animal.ReturnSpeed, d.Length / dt);
                if (d.Length > 1e-6)
                {
                    if (d.Length < 3)
                    {
                        Pose.Heading = Turn(Pose.Heading, d.Bearing, animal.TurnRate * dt);
                        Pose.Position += d.Unit * (speed * dt);
                    }
                    else Swim(place, bed, level, d.Bearing, speed, dt, true);
                }
                if ((want.Position - Pose.Position).Length < .2 && !want.Surface &&
                    Abs(want.Depth - Pose.Depth) < .5 + animal.Deep)
                {
                    Pose.Depth = Clamp(want.Depth, Pose.Depth - step, Pose.Depth + step);
                    if (Abs(Pose.Depth - want.Depth) < .35) { Hold = false; Enter(SwimMode.Calm); }
                }
            }
        }
    }
}
