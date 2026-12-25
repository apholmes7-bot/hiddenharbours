using System;
using HiddenHarbours.Core;
using UnityEngine;
using static System.Math;
using Phase = HiddenHarbours.Art.BirdFright.Phase;

namespace HiddenHarbours.Art
{
    public sealed partial class CoastalFlock
    {
        const int Samples = 8; // two seconds at the kit's quarter-second decision interval
        readonly IHullPresence[] _boats = new IHullPresence[GullFlock.MaxTrackedHulls];
        readonly GullHullThreat[] _hulls = new GullHullThreat[GullFlock.MaxTrackedHulls];
        GullFlushTuning _flush;
        int _history;

        sealed class Walker
        {
            public Transform Person;
            public readonly Vector2[] Positions = new Vector2[Samples];
            public Vector2 Now, Before;
            public bool Quiet;
            public double SampleTime;
        }
        readonly Walker[] _walkers = new Walker[GullFlock.MaxTrackedHulls];

        public static double ClosingSpeed(Vector2 before, Vector2 now, Vector2 target, bool quiet, double carefulSpeed)
        {
            double speed = (Vector2.Distance(target,before)-Vector2.Distance(target,now))/2;
            return quiet ? Min(speed,carefulSpeed) : speed;
        }

        void ReadThreats(bool reset, double time)
        {
            var people = OnFootPresences.Active;
            for (int i = 0; i < _walkers.Length; i++)
            {
                var p = i < people.Count ? people[i] : null;
                if (!p)
                {
                    _walkers[i].Person = null;
                    continue;
                }
                var w = _walkers[i];
                Vector2 now = p.position;
                if (reset || w.Person != p)
                {
                    w.Person = p;
                    w.SampleTime = time;
                    w.Now = now;
                    for (int j = 0; j < Samples; j++) w.Positions[j] = now;
                }
                w.Before = w.Positions[_history];
                w.Positions[_history] = now;
                // Physics publishes whole steps. Two render samples can straddle one extra step.
                double allowance = _library.MaxWalkingSpeed*(time-w.SampleTime+Time.fixedDeltaTime);
                w.SampleTime = time;
                w.Quiet = QuietPaths && Vector2.Distance(w.Now,now) <= allowance &&
                    WalkedPaths.IsOnPath(now) && WalkedPaths.IsOnPath(w.Now);
                w.Now = now;
            }
            _history = (_history+1)%Samples;

            var live = HullPresences.Active;
            double weight = GullFlush.SmoothingWeight(_flush,Tick);
            for (int i = 0; i < _boats.Length; i++)
            {
                var hull = live != null && i < live.Count ? live[i] : null;
                bool fresh = reset || !ReferenceEquals(hull,_boats[i]);
                _boats[i] = hull;
                if (hull == null || (hull is UnityEngine.Object o && !o)) { _boats[i] = null; continue; }
                var f = hull.Footprint;
                ref var h = ref _hulls[i];
                double dx = f.Center.x-h.CentreX, dy = f.Center.y-h.CentreY;
                if (fresh || dx*dx+dy*dy > (double)f.HalfLength*f.HalfLength) h.VelocityX = h.VelocityY = 0;
                else
                {
                    h.VelocityX += (dx/Tick-h.VelocityX)*weight;
                    h.VelocityY += (dy/Tick-h.VelocityY)*weight;
                }
                h.CentreX = f.Center.x; h.CentreY = f.Center.y;
                h.BowX = f.BowDirection.x; h.BowY = f.BowDirection.y;
                h.HalfLength = f.HalfLength; h.HalfBeam = f.HalfBeam;
            }
        }

        void Decide(Bird bird, int index, bool reset)
        {
            if (reset)
            {
                bird.Fright = default;
                bird.Release = double.NegativeInfinity;
            }
            var p = Scheduled(bird,_at);
            var q = Scheduled(bird,_at+Tick);
            ref var fright = ref bird.Fright;
            if (PassesOver(bird,p)) return;
            if (fright.Mode == Phase.Rejoin && bird.JoinDuration > 0)
            {
                fright.Age += Tick;
                if (fright.Age < bird.JoinDuration)
                {
                    JoinFlight(bird);
                    return;
                }
                fright.Mode = Phase.Calm;
            }
            if (fright.Mode == Phase.Rejoin && bird.End.Here)
            {
                // End is the position the last interpolation actually reached.
                if (p.Here && !Diving(p) && bird.End.X == p.X && bird.End.Y == p.Y) fright.Mode = Phase.Calm;
                else bird.Origin = bird.End;
            }
            if (!p.Here && fright.Mode == Phase.Calm)
            {
                bird.Start = default;
                bird.End = q;
                return;
            }
            if (!p.Here && fright.Mode is Phase.Alert or Phase.Crouch or Phase.Rejoin)
            {
                fright.Mode = Phase.Away;
                fright.Age = -Tick;
                fright.Calm = 0;
            }
            if (fright.Mode == Phase.Calm && (p.Wing || p.Surface == "air"))
            {
                bird.Start = p;
                bird.End = q;
                return;
            }

            var k = bird.Place.Species.Profile.react;
            var drawn = fright.Mode == Phase.Calm ? p : bird.Origin;
            if (fright.Mode == Phase.Away && !bird.End.Here)
            {
                // Once he is out of sight, what matters is who stands where he would come down.
                var home = Scheduled(bird,_at+k.back_s);
                if (home.Here) drawn = home;
            }
            Vector2 target = new((float)drawn.X,(float)drawn.Y);
            double distance = double.PositiveInfinity, closing = 0, wind = 0, nearest = double.PositiveInfinity;
            var away = bird.Place.Site.away;
            foreach (var w in _walkers)
            {
                if (!w.Person) continue;
                double d = Vector2.Distance(target,w.Now);
                double speed = ClosingSpeed(w.Before,w.Now,target,w.Quiet,k.slow_ms);
                double along = WindFrom(w,drawn);
                double relative = d/BirdFright.FleeRadius(k,speed,along);
                if (relative >= nearest) continue;
                nearest = relative;
                distance = d; closing = speed; wind = along;
                if (d > 0) away = new((drawn.X-w.Now.x)/d,(drawn.Y-w.Now.y)/d);
            }
            for (int i = 0; i < _boats.Length; i++)
            {
                if (_boats[i] == null || !GullFlush.Threatens(_hulls[i],drawn.X,drawn.Y,_flush,k.flee_radius_m,
                    p.Hidden || p.State is "surface" or "surface_hen" ? 1.5 : 1,(index&1)==0 ? 1 : -1,out double h)) continue;
                distance = 0;
                away = new(Sin(h),Cos(h));
                break;
            }

            if (_overhead.Here)
            {
                double dx = drawn.X-_overhead.X, dy = drawn.Y-_overhead.Y;
                double d = BirdHabits.Hyp(dx,dy);
                if (d < _library.Pass.Reach)
                {
                    distance = 0;
                    if (d > 0) away = new(dx/d,dy/d);
                }
            }
            if (p.Hidden && fright.Mode == Phase.Calm)
            {
                bird.Start = p;
                bird.End = distance == 0 ? p : q;
                return;
            }
            var old = fright.Mode;
            fright.Step(k,distance,closing,wind,Tick);
            if (old == Phase.Away && fright.Mode == Phase.Back)
            {
                // Aim for the pose at rendezvous, never chase a moving shadow.
                bird.Destination = Scheduled(bird,_at+k.back_s);
                if (!bird.Destination.Here || bird.Destination.Hidden || Occupied(bird.Destination,k,true))
                {
                    fright.Mode = Phase.Away;
                    fright.Age = k.return_after_s;
                    bird.Start = bird.End = default;
                    return;
                }
            }
            if (old == Phase.Alert && fright.Mode == Phase.Calm)
            {
                fright.Mode = Phase.Rejoin;
                bird.JoinDuration = 0;
            }
            if (fright.Mode == Phase.Rejoin)
            {
                Rejoin(bird,p,q);
                return;
            }
            if (old != Phase.Alert && fright.Mode == Phase.Alert)
            {
                bird.Origin = drawn;
                bird.Away = away;
            }
            if (old != Phase.Away && fright.Mode == Phase.Away && !double.IsInfinity(distance))
                bird.Away = away;
            bird.Start = ReactionPose(bird,p,fright.Age);
            bird.End = ReactionPose(bird,q,fright.Age+Tick);
        }

        double WindFrom(Walker w, in BirdPose at)
        {
            double along = BirdFright.WindAlong(at.X-w.Now.x,at.Y-w.Now.y,_wind.x,_wind.y,_library.FullWindSpeed);
            // Wind towards the bird widens his circle past the nearest path. A walk on one stays quiet.
            return w.Quiet ? Min(0,along) : along;
        }

        // Would he have to flee from there at once? A bird that was scared keeps the wider, calm circle.
        bool Occupied(in BirdPose down, in BirdReaction k, bool scared)
        {
            Vector2 target = new((float)down.X,(float)down.Y);
            foreach (var w in _walkers)
            {
                if (!w.Person) continue;
                double along = WindFrom(w,down);
                double radius = scared ? BirdFright.CalmRadius(k,along) :
                    BirdFright.FleeRadius(k,ClosingSpeed(w.Before,w.Now,target,w.Quiet,k.slow_ms),along);
                if (Vector2.Distance(target,w.Now) < radius) return true;
            }
            return false;
        }

        // Every way down ends here, by the timetable, after a warning or after a fright. A bird on
        // the wing that finds somebody standing at his landing keeps his heading and flies on past.
        bool PassesOver(Bird bird, BirdPose p)
        {
            ref var fright = ref bird.Fright;
            var k = bird.Place.Species.Profile.react;
            bool calm = fright.Mode == Phase.Calm;
            if (!calm && fright.Mode != Phase.Back && fright.Mode != Phase.Rejoin) return false;
            var at = calm ? p : bird.End;
            if (at.Surface != "air") return false;
            var down = calm ? Scheduled(bird,_at+k.back_s) : bird.Destination;
            if (!down.Here || down.Wing || down.Surface == "air" || !Occupied(down,k,false)) return false;
            double dx = down.X-at.X, dy = down.Y-at.Y, d = BirdHabits.Hyp(dx,dy);
            if (d > 0) bird.Away = new(dx/d,dy/d);
            bird.Origin = at;
            fright.Mode = Phase.Away;
            fright.Age = fright.Calm = 0;
            bird.Start = ReactionPose(bird,p,0);
            bird.End = ReactionPose(bird,p,Tick);
            return true;
        }

        // A warning paused the body, never the timetable. Walk a short distance at
        // clip speed. For a longer crossing intercept a future pose, including its height.
        void Rejoin(Bird bird, BirdPose p, BirdPose q)
        {
            var sp = bird.Place.Species.Profile;
            bool wet = sp.habit == "raft";
            string walk = wet ? "float" : sp.habit == "forager" ? "walk" :
                bird.Origin.Surface == "wading" ? "stalk" : "walk_dry";
            double pace = sp.Clip(walk).v;
            var a = bird.Origin;
            double dx = q.X-a.X, dy = q.Y-a.Y, d = BirdHabits.Hyp(dx,dy);
            if (wet && (Diving(p) || Diving(q)))
            {
                // His plan is under water. He swims above it and takes his day up again when it surfaces.
                double step = Min(d,pace*Tick);
                int heading = d > step ? BirdHabits.Heading(dx,dy) : q.Dir;
                bird.Start = bird.Schedule.Dress(new(walk,bird.Fright.Age,a.Point,heading,surface:a.Surface));
                bird.End = bird.Schedule.Dress(new(walk,bird.Fright.Age+Tick,d > step ?
                    a.Point.Along(new(dx/d,dy/d),step) : q.Point,heading,surface:a.Surface));
                return;
            }
            if (q.Here && !p.Wing && !q.Wing && !q.Hidden && q.Surface == a.Surface &&
                d <= pace*sp.react.settle_after_s)
            {
                if (bird.Fright.Age == 0 && d <= pace*Tick)
                {
                    // His plan hardly moved. Take up its pose from here instead of turning on the spot.
                    bird.Start = p;
                    bird.Start.X = a.X; bird.Start.Y = a.Y;
                    bird.End = q;
                    return;
                }
                int dir = BirdHabits.Heading(dx,dy);
                bird.Start = bird.Schedule.Dress(new(walk,bird.Fright.Age,a.Point,dir,surface:a.Surface));
                bird.End = d <= pace*Tick ? q : bird.Schedule.Dress(new(walk,bird.Fright.Age+Tick,
                    a.Point.Along(new(dx/d,dy/d),pace*Tick),dir,surface:a.Surface));
                return;
            }
            double duration = sp.react.back_s;
            var goal = Scheduled(bird,_at+duration);
            if (!goal.Here || goal.Hidden || BirdHabits.Hyp(goal.X-a.X,goal.Y-a.Y) > sp.cruise*duration)
            {
                bird.Fright.Mode = Phase.Away;
                bird.Fright.Age = 0;
                bird.Fright.Calm = 0;
                bird.Start = ReactionPose(bird,p,0);
                bird.End = ReactionPose(bird,q,Tick);
                return;
            }
            if (!goal.Wing && Occupied(goal,sp.react,false))
            {
                // Somebody stands where his day has gone. He stays alert here until that spot is free.
                bird.Fright.Mode = Phase.Alert;
                bird.Start = ReactionPose(bird,p,0);
                bird.End = ReactionPose(bird,q,Tick);
                return;
            }
            bird.Destination = goal;
            bird.JoinDuration = duration;
            bird.Fright.Age = 0;
            JoinFlight(bird);
        }

        // From the first picture of a dive to the last one of coming up again.
        static bool Diving(in BirdPose p) => p.Hidden || p.State is "dive" or "dive_hen" or "surface" or "surface_hen";

        static void JoinFlight(Bird bird)
        {
            bird.Start = bird.Schedule.Cross(bird.Origin,bird.Destination,bird.Fright.Age,bird.JoinDuration);
            bird.End = bird.Schedule.Cross(bird.Origin,bird.Destination,bird.Fright.Age+Tick,bird.JoinDuration);
        }

        BirdPose Scheduled(Bird bird, double t)
        {
            var p = bird.Schedule.Schedule(t);
            if (p.Here && !bird.Place.ResolveFooting(ref p,(float)Tide(t),GameServices.TidalTerrain,GameServices.StillWater))
                return default;
            return p;
        }

        static BirdPose ReactionPose(Bird bird, BirdPose calm, double age)
        {
            var phase = bird.Fright.Mode;
            if (phase == Phase.Calm) return calm;
            var origin = bird.Origin;
            var sp = bird.Place.Species.Profile;
            bool wet = sp.habit == "raft";
            string alert = wet ? "alert_float" : sp.habit == "wader" && origin.Surface != "wading" ? "alert_dry" : "alert";
            int dir = BirdHabits.Heading(bird.Away.x,bird.Away.y);
            if (phase == Phase.Alert || phase == Phase.Crouch)
                return bird.Schedule.Dress(new(phase == Phase.Crouch && !wet ? "crouch" : alert,
                    age,origin.Point,origin.Dir,surface:origin.Surface));

            if (phase == Phase.Away)
            {
                if (origin.Surface == "air")
                    return age*sp.cruise > sp.out_m ? default : bird.Schedule.Dress(new("fly",age,
                        origin.Point.Along(bird.Away,age*sp.cruise),dir,origin.Z+Min(age*sp.climb,sp.alt[1]),"air",true));
                string launch = wet ? sp.lift_water : "takeoff";
                double duration = sp.Clip(launch).Length*(wet ? 3 : 1);
                if (age < duration)
                    return bird.Schedule.Dress(new(launch,age,origin.Point.Along(bird.Away,sp.lift*age*age/(2*duration)),
                        dir,surface:origin.Surface,wing:true));
                double air = age-duration, distance = sp.lift*duration*.5+sp.cruise*air;
                if (distance > sp.out_m) return default;
                double rose = Max(0,sp.Clip(launch).baked_z[^1]-sp.Clip("fly").baked_z[0]);
                return bird.Schedule.Dress(new("fly",air,origin.Point.Along(bird.Away,distance),dir,
                    Min(sp.alt[1],rose+air*sp.climb),"air",true));
            }
            calm = bird.Destination;
            if (age >= sp.react.back_s) return calm;
            string land = wet ? sp.land_water : "land";
            double remaining = sp.react.back_s-age;
            double descent = remaining-(calm.Wing ? 0 : sp.Clip(land).Length);
            double reach = calm.Wing ? bird.Schedule.Meet(calm) : bird.Schedule.Reach(land);
            dir = (dir+4)%8;
            return bird.Schedule.Dress(descent > 0
                ? new("glide",age,calm.Point.Along(bird.Away,descent*sp.cruise),dir,Min(sp.alt[1],reach+descent*sp.sink),"air",true)
                : new(land,-descent,calm.Point,dir,surface:calm.Surface));
        }
    }
}
