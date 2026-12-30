using static System.Math;
using static HiddenHarbours.Art.GullSchedule;

namespace HiddenHarbours.Art
{
    public sealed partial class BirdHabits
    {
        (string state, double age) Idle(double t)
        {
            int n = (int)Floor(t/_sp.idle_s);
            double u = Draw(_slot,n,112), weight = 0, age = t-n*_sp.idle_s;
            foreach (var choice in _sp.idle)
            {
                weight += choice.weight;
                if (u >= weight) continue;
                var clip = _sp.Clip(choice.state);
                return !clip.loop && age >= clip.Length ? (_sp.idle[0].state,age-clip.Length) : (choice.state,age);
            }
            return (_sp.idle[0].state,age);
        }

        static BirdPoint Ellipse(double[] e, double u, double v)
        {
            double a = 2*u-1, b = 2*v-1, m = Hyp(a,b);
            if (m > 1) { a /= m; b /= m; }
            return new(e[0]+a*e[2]*.8,e[1]+b*e[3]*.8);
        }

        (BirdPoint point, bool feed, bool night) Spot(int n)
        {
            double t = n*_sp.cycle_s;
            bool night = Night(t+_sp.cycle_s*.5);
            if (!night)
            {
                double h0 = _world.Tide(t), h1 = _world.Tide(t+_sp.cycle_s), bed = (h0+h1)*.5-_sp.depth_mid;
                double u = Draw(_slot,n,3), v = Draw(_slot,n,4);
                bool early = _world.Tide(t+_sp.flood_look_s)-h0 < _sp.first_flood_m;
                if (_site.pans is { Length: > 0 })
                {
                    var e = _site.pans[(int)(Draw(_slot,n>>3,11)*_site.pans.Length)].values;
                    if (e.Length < 5 || (Max(h0,h1) < e[4] && early)) return (Ellipse(e,u,v),true,false);
                }
                if (_site.edge is { Length: > 0 } && early && Abs(h1-h0) <= _sp.edge_change_m && bed < _site.edgeBelow)
                {
                    double d = Curve(_site.rising,bed,true), floor = Curve(_site.rising,d);
                    if (Min(h0,h1)-floor >= _sp.depth[0] && Max(h0,h1)-floor <= _sp.depth[1])
                    {
                        double f = Lerp(_site.edge[0],_site.edge[1],.5+(Draw(_slot,BirdDay(t),19)-.5)*.9)+(u-.5)*.03;
                        return (new BirdPoint(Lerp(_site.from.x,_site.to.x,f)-_site.outward.x*d,
                            Lerp(_site.from.y,_site.to.y,f)-_site.outward.y*d),true,false);
                    }
                }
            }
            return (_site.bank[(int)(Draw(_slot,n>>2,11)*_site.bank.Length)],false,night);
        }

        BirdPose Wader(double t)
        {
            double cycle = _sp.cycle_s;
            int n = (int)Floor(t/cycle);
            var a = Spot(n-1);
            var b = Spot(n);
            double s = t-n*cycle, dx = b.point.x-a.point.x, dy = b.point.y-a.point.y, d = Hyp(dx,dy);
            int dir = d > .05 ? Heading(dx,dy) : (int)(Draw(_slot,n>>2,13)*8);
            double poise = Pick(_sp.poise_s,n,7), tail = poise+Length("strike")+Length("swallow"), moved = 0;
            if (d > .05)
            {
                bool wet = a.feed && b.feed;
                string walk = wet ? "stalk" : "walk_dry";
                double duration = d/_sp.Clip(walk).v;
                if ((wet || (!a.feed && !b.feed && d < 9)) && duration <= cycle-(b.feed ? tail+1 : 0))
                {
                    if (s < duration) return new(walk,s,new(a.point.x+dx*s/duration,a.point.y+dy*s/duration),dir);
                    moved = duration;
                }
                else
                {
                    var f = Flight(a.point,b.point,s,"takeoff","land",_sp.alt[0],out moved);
                    if (f.Here)
                    {
                        f.Surface = f.State == "takeoff" ? (a.feed ? "wading" : "ground") :
                            f.State == "land" ? (b.feed ? "wading" : "ground") : "air";
                        return f;
                    }
                }
            }
            if (!b.feed)
            {
                if (b.night) return new("roost",t,b.point,dir);
                var idle = Idle(t);
                return new(idle.state,idle.age,b.point,dir);
            }
            double at = Max(moved+poise,cycle-Length("strike")-Length("swallow")-Draw(_slot,n,15)*Min(_sp.spread_s,cycle-tail-moved));
            if (s < at-poise) return new("stand",s-moved,b.point,dir);
            if (s < at) return new("poise",s-at+poise,b.point,dir);
            s -= at;
            if (s < Length("strike")) return new("strike",s,b.point,dir);
            s -= Length("strike");
            return s < Length("swallow") ? new("swallow",s,b.point,dir) : new("stand",s-Length("swallow"),b.point,dir);
        }

        BirdPoint Mid(int n)
        {
            var b = _site.water;
            return new(b[0]+(2*Draw(n>>1,1,3)-1)*b[2],b[1]+(2*Draw(n>>1,1,4)-1)*b[3]);
        }

        BirdPose Raft(double t)
        {
            int n = (int)Floor(t/_sp.wave_s), c = _slot%_sp.across, r = _slot/_sp.across;
            double s = t-n*_sp.wave_s, q = Smooth(s/_sp.wave_s);
            BirdPoint a = Mid(n), b = Mid(n+1);
            BirdPoint p = new(Lerp(a.x,b.x,q)+(c-(_sp.across-1)/2d)*_sp.spacing_m+(r%2)*.7+(Draw(_slot,0,8)-.5)*.8,
                Lerp(a.y,b.y,q)+(r-1)*_sp.spacing_m*.8+(Draw(_slot,0,9)-.5)*.7);
            int dir = a.x != b.x || a.y != b.y ? Heading(b.x-a.x,b.y-a.y) :
                ((int)(Draw(n>>1,3,13)*8)+(Draw(_slot,0,7)-.5 > .3 ? 1 : 0))%8;
            if (Night(t)) return new("sleep_float",t,p,dir);
            bool waves = Draw(n,2,15) < _sp.wave_p;
            double u = s-(4+_slot*_sp.lag_s+Draw(_slot,n,19)*.8);
            if (waves && u >= 0)
            {
                double dive = Length("dive"), under = Pick(_sp.under_s,n,7);
                if (u < dive) return new("dive",u,p,dir);
                u -= dive;
                if (u < under) return new("dive",dive,p,dir,surface:"water",hidden:true);
                u -= under;
                if (u < Length("surface")) return new("surface",u,p,dir);
            }
            var idle = Idle(t);
            return new(idle.state,waves ? Min(idle.age,Max(0,s)) : idle.age,p,dir);
        }

        BirdPoint ForageAt(int k, int count)
        {
            int r = (int)Floor((double)k/count), index = _slot*32+(k-r*count);
            var p = Ellipse(_site.bed,Draw(_slot,r,3),Draw(_slot,r,4));
            var point = new BirdPoint(p.x+(Draw(index,r,8)-.5)*_sp.wander_m,p.y+(Draw(index,r,9)-.5)*_sp.wander_m);
            if (_footing == null) return point;
            // Both adjacent legs ask for the same endpoint, including the lift
            // and glide across rounds. Allow for the tide through the next turn.
            int step = k-r*count;
            double at = (r+Draw(_slot,0,5))*_sp.round_s+step*_sp.turn_s;
            double before = step == 0 ? _sp.round_s-_sp.walk_s : _sp.turn_s;
            return _footing(point,Max(_world.Tide(at-before),_world.Tide(at+_sp.turn_s)));
        }

        BirdPose Forager(double t)
        {
            if (Night(t))
            {
                int count = _site.perches.Length;
                return new("sleep",t,_site.perches[((int)(Draw(0,0,11)*count)+_slot)%count],2);
            }
            double phase = Draw(_slot,0,5)*_sp.round_s, turn = _sp.turn_s;
            int n = (int)Floor((t-phase)/_sp.round_s), turns = (int)Floor(_sp.walk_s/turn), k = n*(turns+1);
            double s = t-phase-n*_sp.round_s;
            if (s < turns*turn)
            {
                int i = (int)Floor(s/turn);
                BirdPoint a = ForageAt(k+i,turns+1), b = ForageAt(k+i+1,turns+1);
                double duration = Hyp(b.x-a.x,b.y-a.y)/_sp.Clip("walk").v, u = s-i*turn;
                int face = Heading(b.x-a.x,b.y-a.y);
                if (u < duration) return new("walk",u,new(Lerp(a.x,b.x,u/duration),Lerp(a.y,b.y,u/duration)),face);
                var idle = Idle(t);
                return new(idle.state,Min(idle.age,u-duration),b,face);
            }
            s -= turns*turn;
            var origin = ForageAt(k+turns,turns+1);
            int dir = (int)(Draw(_slot,n,18)*8);
            var v = Directions[dir];
            double z = Rise("lift"), h = _sp.drop_m, up = (h-z)/_sp.climb;
            if (s < Length("pick")) return new("pick",s,origin,dir);
            s -= Length("pick");
            if (s < Length("lift")) return new("lift",s,origin.Along(v,_sp.lift_run*s/Length("lift")),dir,wing:true);
            s -= Length("lift");
            if (s < up) return new("carry",s,origin.Along(v,_sp.lift_run+s*_sp.run_ms),dir,z+s*_sp.climb,"air",true);
            s -= up;
            var top = origin.Along(v,_sp.lift_run+up*_sp.run_ms);
            if (s < Length("drop")) return new("drop",s,top,dir,h,"air",true);
            s -= Length("drop");
            var back = ForageAt(k+turns+1,turns+1);
            double end = Reach("land"), dx = back.x-top.x, dy = back.y-top.y, down = Max((h-end)/2,Hyp(dx,dy)/6);
            dir = Heading(dx,dy);
            if (s < down)
            {
                double q = s/down;
                return new("glide",s,new(Lerp(top.x,back.x,q),Lerp(top.y,back.y,q)),dir,Lerp(h,end,q),"air",true);
            }
            s -= down;
            return s < Length("land") ? new("land",s,back,dir,wing:s < Length("land")*.6) : new("peck",s-Length("land"),back,dir);
        }
    }

    public struct BirdFright
    {
        public enum Phase { Calm, Alert, Crouch, Away, Back, Rejoin }
        public Phase Mode;
        public double Age, Calm, Still;
        bool _must;

        void Enter(Phase mode) { Mode = mode; Age = 0; }
        public static double WindAlong(double dx, double dy, double wx, double wy, double full)
        {
            double d = BirdHabits.Hyp(dx,dy), w = BirdHabits.Hyp(wx,wy);
            return d*w == 0 ? 0 : Max(-1,Min(1,(dx*wx+dy*wy)/(d*w)*Min(1,w/full)));
        }

        static double WindScale(double wind) =>
            wind >= 0 ? Lerp(1,1.5,Min(1,wind)) : Lerp(1,.7,Min(1,-wind));

        public static double FleeRadius(in BirdReaction k, double closing, double wind) =>
            (closing > k.fast_ms ? k.flee_hasty_m : k.flee_radius_m)*WindScale(wind);

        public static double CalmRadius(in BirdReaction k, double wind) =>
            (k.flee_hasty_m+k.alert_margin_m)*WindScale(wind);

        public void Step(in BirdReaction k, double distance, double closing, double wind, double dt)
        {
            if (dt <= 0) return;
            Age += dt;
            double scale = WindScale(wind);
            double warn = (closing <= k.slow_ms ? k.flee_radius_m : k.flee_hasty_m)*scale+k.alert_margin_m*scale;
            double go = FleeRadius(k,closing,wind);
            Still = closing <= k.still_ms ? Still+dt : 0;
            Calm = distance < CalmRadius(k,wind) ? 0 : Calm+dt;
            switch (Mode)
            {
                case Phase.Rejoin:
                case Phase.Calm:
                    if (distance < go || (distance < warn && Still < k.settle_after_s))
                    { Enter(Phase.Alert); _must = distance < go; }
                    break;
                case Phase.Alert:
                    _must |= distance < go;
                    if (_must && Age >= k.warn_s) Enter(Phase.Crouch);
                    else if (!_must && (Still >= k.settle_after_s || (distance >= warn && Age > k.settle_after_s))) Enter(Phase.Calm);
                    break;
                case Phase.Crouch: if (Age >= k.crouch_s) Enter(Phase.Away); break;
                case Phase.Away: if (Calm >= k.return_after_s) Enter(Phase.Back); break;
                case Phase.Back: if (Age >= k.back_s) Enter(Phase.Calm); break;
            }
        }
    }
}
