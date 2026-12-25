using System;
using static System.Math;
using static HiddenHarbours.Art.GullSchedule;

namespace HiddenHarbours.Art
{
    // The wire names mirror behaviour/data. Only the three habits used on the island are loaded.
    [Serializable] public struct BirdPoint
    {
        public double x, y;
        public BirdPoint(double x, double y) { this.x = x; this.y = y; }
        public BirdPoint Along(BirdPoint direction, double length) =>
            new(x + direction.x * length, y + direction.y * length);
    }

    [Serializable] public struct BirdClip
    {
        public string state, surface, hen;
        public double ms, v, travel;
        public double[] baked_z;
        public int frames;
        public bool loop;
        public double Length => frames * ms / 1000;
        public int Frame(double age)
        {
            double f = Floor(Max(0, age) * 1000 / ms);
            return (int)(loop ? f % frames : Min(f, frames - 1));
        }
    }

    [Serializable] public struct BirdIdle { public string state; public double weight; }

    [Serializable] public struct BirdReaction
    {
        public double slow_ms, fast_ms, still_ms, warn_s, crouch_s, back_s;
        public double flee_radius_m, flee_hasty_m, alert_margin_m, settle_after_s, return_after_s;
        public double[] relocate_m;
    }

    [Serializable] public sealed class BirdProfile
    {
        public string species, habit, lift_water, land_water;
        public double[] night, season, storm, alt, poise_s, depth, under_s;
        public double day_jitter, gale_tell_h, shelter_keep, fog_keep, idle_s, share;
        public double cruise, lift, climb, sink, out_m;
        public double cycle_s, spread_s, depth_mid, edge_change_m, first_flood_m, flood_look_s;
        public double round_s, walk_s, turn_s, wander_m, run_ms, lift_run, drop_m;
        public double wave_s, wave_p, lag_s, spacing_m;
        public int across;
        public bool territorial;
        public BirdPoint[] day;
        public BirdIdle[] idle;
        public BirdReaction react;
        public BirdClip[] clips;
        public BirdClip Clip(string name)
        {
            foreach (var clip in clips) if (clip.state == name) return clip;
            throw new ArgumentException(name);
        }
    }

    [Serializable] public struct BirdOval { public double[] values; }

    [Serializable] public sealed class BirdSite
    {
        public string id, territory;
        public bool sheltered, freezes;
        public BirdPoint away, from, to, outward;
        public BirdPoint[] bank, perches, rising;
        public BirdOval[] pans;
        public double[] seasons, bed, water, edge;
        public double typical, below, ramp, high_keep, edgeBelow;
        public int cap;
    }

    public interface IBirdWorld
    {
        int Season(double seconds);
        int Day(double seconds);
        double Tide(double seconds);
        double Storm(double seconds);
        double Fog(double seconds);
    }

    public struct BirdPose
    {
        public string State, Surface;
        public double Age, X, Y, Z;
        public int Dir, Frame;
        public bool Hidden, Wing;
        public bool Here => State != null;
        public BirdPoint Point => new(X, Y);
        public BirdPose(string state, double age, BirdPoint point, int dir, double z = 0,
            string surface = null, bool wing = false, bool hidden = false)
        {
            State = state; Age = age; X = point.x; Y = point.y; Z = z; Dir = dir;
            Surface = surface; Wing = wing; Hidden = hidden; Frame = 0;
        }
    }

    // Stable context per slot. No elapsed-time integration in the schedule.
    public sealed partial class BirdHabits
    {
        readonly int _seed, _slot;
        readonly BirdSite _site;
        readonly BirdSite[] _territories;
        readonly BirdProfile _sp;
        readonly IBirdWorld _world;
        readonly Func<BirdPoint,double,BirdPoint> _footing;
        readonly uint _place, _species;
        readonly bool _hen;
        readonly double Hour, DaySeconds;
        const double Diagonal = 0.7071067811865476;
        static readonly BirdPoint[] Directions = {
            new(0,1), new(Diagonal,Diagonal), new(1,0), new(Diagonal,-Diagonal),
            new(0,-1), new(-Diagonal,-Diagonal), new(-1,0), new(-Diagonal,Diagonal)
        };

        public BirdHabits(int seed, BirdProfile species, BirdSite[] sites, BirdSite site, int slot, IBirdWorld world,
            Func<BirdPoint,double,BirdPoint> footing = null,
            double secondsPerDay = HiddenHarbours.Core.GameConfig.DefaultSecondsPerDay)
        {
            DaySeconds = secondsPerDay; Hour = DaySeconds/24;
            _seed = seed; _slot = slot; _world = world; _footing = footing; _site = site; _territories = sites;
            _sp = species; _place = GullHash.Id(site.id); _species = GullHash.Id(species.species);
            _hen = Draw(slot, 0, 21) < species.share;
        }

        public static double Unit(int seed, uint place, uint species, int a, int b, int tag)
        {
            unchecked
            {
                uint h = GullHash.Mix(2166136261, seed);
                h = GullHash.Mix(GullHash.Mix(h, (int)place), (int)species);
                h = GullHash.Mix(GullHash.Mix(GullHash.Mix(h, a), b), tag);
                return SeagullFlockMath.Mulberry32.FromState(h).Next();
            }
        }

        double Draw(int a, int b, int tag) => Unit(_seed, _place, _species, a, b, tag);
        double Pick(double[] bounds, int n, int tag) => Lerp(bounds[0], bounds[1], Draw(_slot, n, tag));
        double Clock(double t) => (t - Floor(t / DaySeconds) * DaySeconds) / Hour;
        int BirdDay(double t) => _world.Day(t - 3 * Hour);
        bool Night(double t) => Clock(t) >= _sp.night[0] || Clock(t) < _sp.night[1];
        double Length(string name) => _sp.Clip(name).Length;

        // Match the reference Newton steps even on runtimes with different math libraries.
        public static double Hyp(double x, double y)
        {
            double a = Max(Abs(x), Abs(y));
            if (a == 0) return 0;
            double r = Min(Abs(x), Abs(y)) / a, s = 1 + r*r, v = 1 + 0.4142135623730951*r*r;
            for (int i = 0; i < 4; i++) v = (v + s/v) * .5;
            return a*v;
        }

        public static int Heading(double x, double y)
        {
            const double k = 0.41421356237309503;
            if (Abs(x) <= Abs(y)*k) return y > 0 ? 0 : 4;
            if (Abs(y) <= Abs(x)*k) return x > 0 ? 2 : 6;
            return x > 0 ? (y > 0 ? 1 : 3) : (y > 0 ? 7 : 5);
        }

        static double Curve(BirdPoint[] points, double x, bool inverse = false)
        {
            BirdPoint a = points[0];
            if (x <= (inverse ? a.y : a.x)) return inverse ? a.x : a.y;
            for (int i = 1; i < points.Length; i++)
            {
                BirdPoint b = points[i];
                if (inverse && x <= b.y) return b.y == a.y ? b.x : Lerp(a.x,b.x,(x-a.y)/(b.y-a.y));
                if (!inverse && x <= b.x) return b.x == a.x ? b.y : Lerp(a.y,b.y,(x-a.x)/(b.x-a.x));
                a = b;
            }
            return inverse ? a.x : a.y;
        }

        static double Weight(BirdSite site, int season) => site.freezes && season == 3 ? 0 :
            site.seasons == null || site.seasons.Length == 0 ? 1 : site.seasons[season];

        bool Owns(int season, int day)
        {
            int count = 0, index = 0;
            foreach (var site in _territories)
            {
                if (site.territory != _site.territory || Weight(site,season) <= 0) continue;
                if (site == _site) index = count;
                count++;
            }
            return count < 2 || (int)(Unit(_seed,GullHash.Id(_site.territory),_species,day,0,16)*count) == index;
        }

        bool Here(double t)
        {
            int day = BirdDay(t), season = _world.Season(t);
            double sw = _sp.season[season], ew = Weight(_site,season);
            if (sw*ew <= 0 || (_sp.territorial && !Owns(season,day))) return false;
            double jitter = 1 + _sp.day_jitter*(2*Draw(day,0,1)-1);
            double storm = Max(_world.Storm(t), _world.Storm(t + _sp.gale_tell_h*Hour));
            double keep = _site.sheltered ? _sp.shelter_keep : 0;
            double wind = storm <= _sp.storm[0] ? 1 : storm >= _sp.storm[1] ? keep :
                Lerp(1,keep,(storm-_sp.storm[0])/(_sp.storm[1]-_sp.storm[0]));
            double fog = Lerp(1,_sp.fog_keep,Clamp01(_world.Fog(t)));
            double tide = _site.ramp > 0 ? Lerp(_site.high_keep,1,Smooth((_site.below-_world.Tide(t))/_site.ramp)) : 1;
            double count = _site.typical*jitter*sw*ew*Curve(_sp.day,Clock(t))*wind*fog*tide;
            return Min(_site.cap,count) > _slot + Draw(_slot,day,2);
        }

        // Sample both ends of a fixed window. A gust that reverses inside it
        // cannot start two opposing flights. Locate the crossing once, using the
        // kit's ten-second brackets, independent of the frame that asks.
        const double Bracket = 10;
        double _windowStart = double.NaN, _change, _previous;
        bool _present;

        double Crossing(double end, bool here, double width)
        {
            if (Here(end-width) == here) return double.NegativeInfinity;
            double hi = end, lo = end-Bracket;
            while (lo > end-width && Here(lo) == here)
            {
                hi = lo;
                lo -= Bracket;
            }
            return Refine(lo,hi,here);
        }

        double Refine(double lo, double hi, bool here)
        {
            while (hi-lo > .01)
            {
                double mid = (lo+hi)*.5;
                if (Here(mid) == here) hi = mid;
                else lo = mid;
            }
            return hi;
        }

        double Rise(string name) => Max(0,_sp.Clip(name).baked_z[^1] - _sp.Clip("fly").baked_z[0]);
        internal double Reach(string name) => Max(0,_sp.Clip(name).baked_z[0] - _sp.Clip("fly").baked_z[0]);

        // Where a flying bird joins a finished pose. A ground clip holds the body up in its picture.
        internal double Meet(in BirdPose p) => p.Surface == "air" ? p.Z :
            Max(0,_sp.Clip(p.State).baked_z[p.Frame] - _sp.Clip("fly").baked_z[0]);

        BirdPose Flight(BirdPoint a, BirdPoint b, double s, string from, string to, double alt, out double total, double duration = 0, double? joinHeight = null)
        {
            double dx = b.x-a.x, dy = b.y-a.y, d = Hyp(dx,dy), k = d > 0 ? 1/d : 0;
            int dir = Heading(dx,dy);
            double up = Length(from)*(from == "patter" ? 3 : 1), down = Length(to), air = Max(1.2,d/_sp.cruise);
            if (joinHeight.HasValue) down = 0;
            if (duration > 0) air = duration-up-down;
            total = up+air+down;
            if (s < 0 || s >= total) return default;
            double r0 = Min(d*.25,_sp.lift*up*.5), travel = _sp.Clip(to).travel;
            double r1 = Min(d*.25,travel == 0 ? .6 : travel);
            if (s < up)
            {
                double u = s/up;
                return new(from,s,new(a.x+dx*k*r0*u*u,a.y+dy*k*r0*u*u),dir,
                    surface:from == "patter" ? "water" : _sp.Clip(from).surface,wing:true);
            }
            if (down > 0 && s >= total-down)
            {
                double u = s-(total-down), e = (1-u/down)*(1-u/down);
                return new(to,u,new(b.x-dx*k*r1*e,b.y-dy*k*r1*e),dir,surface:_sp.Clip(to).surface,wing:u < down*.6);
            }
            if (joinHeight.HasValue) r1 = 0;
            double q = (s-up)/air, g = r0+(d-r0-r1)*q;
            double z = Min(alt,Min(Rise(from)+(s-up)*_sp.climb,Reach(to)+(total-down-s)*_sp.sink));
            if (joinHeight.HasValue) z = Lerp(Rise(from),joinHeight.Value,q);
            return new(q > .72 && air > 3 ? "glide" : "fly",s-up,new(a.x+dx*k*g,a.y+dy*k*g),dir,z,"air",true);
        }

        internal BirdPose Cross(BirdPose a, BirdPose b, double age, double duration)
        {
            if (age >= duration) return b;
            bool wet = _sp.habit == "raft";
            var f = Flight(a.Point,b.Point,age,wet ? _sp.lift_water : "takeoff",
                wet ? _sp.land_water : "land",_sp.alt[0],out _,duration,b.Wing ? Meet(b) : null);
            if (f.Surface != "air") f.Surface = f.State is "land" or "splash" ? b.Surface : a.Surface;
            return Dress(f);
        }

        public BirdPose Dress(BirdPose pose)
        {
            if (!pose.Here) return pose;
            var clip = _sp.Clip(pose.State);
            if (_hen && !string.IsNullOrEmpty(clip.hen)) clip = _sp.Clip(clip.hen);
            pose.State = clip.state;
            pose.Frame = clip.Frame(pose.Age);
            pose.Surface ??= clip.surface;
            return pose;
        }

        BirdPose Habit(double t) => _sp.habit switch {
            "wader" => Wader(t), "forager" => Forager(t), "raft" => Raft(t),
            _ => throw new ArgumentException(_sp.habit)
        };

        public BirdPose Schedule(double t)
        {
            if (_slot >= _site.cap) return default;
            double travel = _sp.out_m/_sp.cruise;
            double flight = travel+1.5;
            // Two flight lengths fit in a window, so a delayed crossing cannot
            // delay the one after next. This cache is also valid for random seeks.
            double width = Bracket*Ceiling(2*flight/Bracket);
            double startTime = Floor(t/width)*width;
            if (_windowStart != startTime)
            {
                _windowStart = startTime;
                _present = Here(startTime);
                _previous = Crossing(startTime,_present,width);
                _change = Crossing(startTime+width,Here(startTime+width),width);
                if (!double.IsInfinity(_change)) _change = Max(_change,_previous+flight);
                else _change = double.PositiveInfinity;
            }
            bool changed = t >= _change;
            bool here = changed ? !_present : _present;
            double change = changed ? _change : _previous;
            // Inside the crossing bracket the reference bisects up to the query
            // itself. Preserve its sub-frame timing without accepting a second flip.
            double lo = Floor(t/Bracket)*Bracket;
            if (changed && change > lo && change > _previous+flight && Here(t) == here && Here(lo) != here)
            {
                double refined = Refine(lo,t,here);
                if (Abs(refined-change) <= .01) change = refined;
            }
            double s = t-change;
            if (s >= flight) return here ? Dress(Habit(t)) : default;
            var w = _site.away;
            if (!here)
            {
                var m = Habit(change);
                if (m.Hidden) return default;
                if (m.Wing || m.Z > 1)
                {
                    double k = s*_sp.cruise;
                    return k > _sp.out_m ? default : Dress(new("fly",s,m.Point.Along(w,k),Heading(w.x,w.y),
                        m.Z+Min(s*_sp.climb,_sp.alt[1]),"air",true));
                }
                bool wet = (m.Surface ?? _sp.Clip(m.State).surface) == "water";
                var f = Flight(m.Point,m.Point.Along(w,_sp.out_m),s,wet ? _sp.lift_water : "takeoff",
                    wet ? _sp.land_water : "land",_sp.alt[1],out _);
                return f.State is "land" or "splash" or "glide" ? default : Dress(f);
            }
            var target = Habit(change+travel+1.5);
            if (target.Hidden) return s < travel+1.5 ? default : Dress(Habit(t));
            string to = (target.Surface ?? _sp.Clip(target.State).surface) == "water" ? _sp.land_water : "land";
            var start = target.Point.Along(w,_sp.out_m);
            double at = travel+1.5-(target.Wing ? 0 : Length(to));
            int dir = Heading(-w.x,-w.y);
            if (s < at)
            {
                double q = s/at;
                return Dress(new(q > .75 ? "glide" : "fly",s,new(Lerp(start.x,target.X,q),Lerp(start.y,target.Y,q)),dir,
                    Min(_sp.alt[1],target.Z+(target.Wing ? 0 : Reach(to))+(at-s)*_sp.sink),"air",true));
            }
            if (s < travel+1.5) return Dress(new(target.Wing ? target.State : to,s-at,target.Point,
                target.Wing ? target.Dir : dir,target.Z,target.Surface));
            return Dress(Habit(t));
        }
    }
}
