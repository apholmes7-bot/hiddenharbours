using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.Environment
{
    /// <summary>One pool owned by the loaded region. Only an interrupted outing needs live state, and what
    /// is drawn never leaves its spot except on foot: a warning pauses the timetable, everything else is
    /// walked back to along the proven ways. Runs after the clock and the walkers have moved.</summary>
    [DefaultExecutionOrder(50)]
    public sealed class LandAnimalHost : MonoBehaviour, IWildlifePresence, IWildlifePictures
    {
        sealed class Animal
        {
            public LandSpeciesDef Species;
            public LandSchedule Schedule;
            public LandRoutes Routes;
            public LandPoint Den;
            public LandMind Mind;
            // Out of sight, At is still the spot he went into.
            public LandSample Drawn;
            public LandRoutes.Escape Escape;
            public double LeavingAt, Lag, Joined;
            public bool Joining, Far, Flooded;
            // The coat he came out in. Nobody sees him change it.
            public string Coat;
            public SpriteRenderer Renderer;
            public int Key;
        }

        struct Walker
        {
            public Transform Person;
            public Vector2 At, Velocity;
            public bool Path;
        }

        static readonly LandWeather Fair = new() { visibility = 1 };
        // Far enough that no way out is past him.
        static readonly LandPoint Nobody = new(1e6, 1e6);

        LandAnimalLibrary _library;
        Animal[] _pool;
        SpriteRenderer[] _holes;
        WildlifeSighting[] _sightings;
        readonly List<Walker> _walkers = new(2);
        int _seed;
        double _last = double.NaN, _tick;
        LandWeather _weather;
        double _tide;
        LandPoint _wind;
        public int Count { get; private set; }
        public int PoolSize => _pool.Length;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            SceneManager.sceneLoaded -= SceneLoaded;
            SceneManager.sceneLoaded += SceneLoaded;
        }

        static void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            var library = Resources.Load<LandAnimalLibrary>("LandAnimals");
            if (!library || scene.name != library.SceneName) return;
            var host = new GameObject(nameof(LandAnimalHost));
            SceneManager.MoveGameObjectToScene(host, scene);
            host.AddComponent<LandAnimalHost>();
        }

        void Awake()
        {
            _library = Resources.Load<LandAnimalLibrary>("LandAnimals");
            int capacity = 0, dens = 0;
            foreach (var place in _library.Places)
            {
                capacity += place.Range.slots.Length;
                dens += place.Mouths.Length;
            }
            _pool = new Animal[capacity];
            _sightings = new WildlifeSighting[capacity];
            _holes = new SpriteRenderer[dens];
            int i = 0, hole = 0;
            foreach (var place in _library.Places)
            {
                var routes = new LandRoutes(place.Range);
                foreach (string slot in place.Range.slots)
                {
                    var species = place.Species;
                    string label = place.Id + "." + slot;
                    _pool[i++] = new Animal
                    {
                        Species = species, Routes = routes,
                        Schedule = new LandSchedule(species.Habits, routes, species.Id, place.Id, slot),
                        Den = place.Range.nodes[place.Range.Index(place.Range.den)],
                        Key = unchecked((int)SealHash.Id(label)), Renderer = Make(label)
                    };
                }
                foreach (var mouth in place.Mouths)
                {
                    var sprite = Make("foxDen");
                    Put(sprite, mouth);
                    _holes[hole++] = sprite;
                }
            }
        }

        SpriteRenderer Make(string label)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            var sr = child.AddComponent<SpriteRenderer>();
            sr.enabled = false;
            return sr;
        }

        static void Put(SpriteRenderer sr, Vector2 at)
        {
            if ((Vector2)sr.transform.position != at) sr.transform.position = at;
            int order = Mathf.Clamp(Mathf.RoundToInt(SortingBands.DecorBase - at.y * SortingBands.OrdersPerMetre),
                SortingBands.DecorFloor, SortingBands.DecorCeiling);
            if (sr.sortingOrder != order) sr.sortingOrder = order;
        }

        void OnEnable() => WildlifePresences.Register(this);

        void OnDisable()
        {
            WildlifePresences.Unregister(this);
            Count = 0;
            _last = double.NaN;
            foreach (var a in _pool) if (a.Renderer) a.Renderer.enabled = false;
            foreach (var h in _holes) if (h) h.enabled = false;
        }

        public int CopySightings(WildlifeSighting[] into)
        {
            int n = Math.Min(Count, into?.Length ?? 0);
            if (n > 0) Array.Copy(_sightings, into, n);
            return n;
        }

        public int CopyPictures(string subjectId, int key, Renderer[] into, int count)
        {
            for (int i = 0; _pool != null && i < _pool.Length && count < into.Length; i++)
                if (_pool[i].Key == key && _pool[i].Renderer && string.Equals(_pool[i].Species.Id, subjectId, StringComparison.Ordinal))
                    into[count++] = _pool[i].Renderer;
            return count;
        }

        public LandPhase Reaction(int index) => _pool[index].Mind.Phase;
        public LandSample Drawn(int index) => _pool[index].Drawn;

        public void Update()
        {
            var clock = GameServices.Clock;
            var env = GameServices.Environment;
            if (clock == null || env == null) return;
            double flow = clock.FlowSeconds;
            if (_last == flow && _seed == env.WorldSeed) return;
            if (Due(flow, env.WorldSeed))
            {
                var sample = env.Sample();
                Vector2 wind = sample.WindVector;
                _wind = new LandPoint(wind.x, wind.y);
                _tide = sample.TideHeight;
                // Core exposes the weather inputs. Use the same gates as the island rain,
                // independently of whether a particle renderer is installed.
                var gates = _library.Precipitation;
                float fall = LocalWeather.Precipitation(
                    Mathf.SmoothStep(0, 1, Mathf.InverseLerp(gates.x, gates.y, sample.Visibility)) *
                    Mathf.SmoothStep(0, 1, Mathf.InverseLerp(gates.z, 1, sample.SeaState01)));
                var snow = GameServices.SnowToday;
                _weather = new LandWeather { wind = wind.magnitude, sea01 = sample.SeaState01,
                    visibility = sample.Visibility, rain = LocalWeather.Rain(fall),
                    snow = snow.Cover > 0 && !snow.Thaw ? fall : 0 };
            }
            Step(env.WorldSeed, clock.TotalSeconds, flow, clock.DayIndex, (int)clock.Season, _weather, _wind);
        }

        bool ResetAt(double flow, int seed) => double.IsNaN(_last) || seed != _seed || flow < _last ||
            flow - _last > _library.ResetAfterSeconds;
        bool Due(double flow, int seed) => ResetAt(flow, seed) || flow - _tick >= _library.ThinkSeconds - 1e-6;

        public void Step(int seed, double total, double flow, int day, int season, LandWeather weather, LandPoint wind)
        {
            bool reset = ResetAt(flow, seed), think = Due(flow, seed);
            double dt = reset ? _library.ThinkSeconds : flow - _tick;
            double frame = reset ? 0 : flow - _last;
            _last = flow;
            _seed = seed;
            if (think)
            {
                _tick = flow;
                ReadWalkers(reset, dt);
                // The white cap belongs to lying snow. A bare winter day keeps the autumn grass.
                bool bare = season == (int)Season.HardWinter && GameServices.Clock != null &&
                    GameServices.SnowToday.Cover <= 0;
                var sprite = _library.DenBySeason[bare ? (int)Season.TheTurn : season];
                foreach (var hole in _holes)
                {
                    if (hole.sprite != sprite) hole.sprite = sprite;
                    if (!hole.enabled) hole.enabled = true;
                }
            }
            Count = 0;
            foreach (var a in _pool)
            {
                if (reset)
                {
                    a.Mind = default;
                    a.Joining = a.Flooded = a.Drawn.Present = false;
                    a.Schedule.DaySeconds = GameServices.SecondsPerDay;
                    a.Schedule.SeasonDays = GameServices.DaysPerSeason;
                    a.Coat = null;
                }
                // Unseen, he keeps the island's time. In view a warning only holds his up, so he
                // takes up the same step, listen or pounce again.
                if (!a.Drawn.Present) a.Lag = 0;
                else if (a.Mind.Phase == LandPhase.Alert && !a.Joining) a.Lag += frame;
                var plan = a.Schedule.Schedule(seed, total - a.Lag, flow - a.Lag, day, season, Fair);
                if (think)
                {
                    // A dry range has no regular tidal cutoff. Never stand below the current tide.
                    var terrain = GameServices.TidalTerrain;
                    a.Flooded = plan.Present && terrain != null && _tide > terrain.ElevationAt(World(plan.At));
                }
                // The timetable is asked for its own moment, the weather for this one.
                bool abroad = plan.Present && !a.Flooded && !a.Species.Habits.Shelter(weather);
                if (reset)
                {
                    a.Drawn = plan;
                    a.Drawn.Present = abroad;
                    if (!abroad) a.Drawn.At = a.Den;
                    else if (Watched(plan.At, a.Species.Habits.react.leave))
                    {
                        // A game that opens beside his spot finds him gone to ground already.
                        a.Drawn.Present = false;
                        a.Drawn.At = a.Den;
                        a.Mind.Phase = LandPhase.Hidden;
                    }
                }
                if (think) Decide(a, abroad, wind, dt, flow);
                Move(a, plan, abroad, frame, flow);
                Show(a);
            }
        }
        void ReadWalkers(bool reset, double dt)
        {
            var active = OnFootPresences.Active;
            if (reset) _walkers.Clear();
            for (int i = _walkers.Count - 1; i >= 0; i--)
            {
                bool found = false;
                for (int j = 0; j < active.Count; j++)
                    if (active[j] && active[j] == _walkers[i].Person) { found = true; break; }
                if (!found) _walkers.RemoveAt(i);
            }
            for (int i = 0; i < active.Count; i++)
            {
                var person = active[i];
                if (!person) continue;
                Vector2 at = person.position;
                int j = 0;
                while (j < _walkers.Count && _walkers[j].Person != person) j++;
                if (j == _walkers.Count) _walkers.Add(new Walker { Person = person, At = at });
                var w = _walkers[j];
                // The body moves in whole physics steps, and two looks can straddle one more step
                // than the time between them. Without that step an ordinary walk reads as a hurry.
                w.Velocity = (at - w.At) / (float)(dt + Time.fixedDeltaTime);
                w.Path = WalkedPaths.IsOnPath(at) && WalkedPaths.IsOnPath(w.At);
                w.At = at;
                _walkers[j] = w;
            }
        }

        bool Watched(LandPoint at, double metres)
        {
            foreach (var w in _walkers)
                if ((World(at) - w.At).magnitude < metres) return true;
            return false;
        }

        static Vector2 World(LandPoint p) => new((float)p.x, (float)p.y);

        // Evaluate each visitor from the same pre-tick mind. A runner must still scare the
        // animal when a closer, motionless walker is watching it from the path.
        void Decide(Animal a, bool abroad, LandPoint wind, double dt, double flow)
        {
            var k = a.Species.Habits.react;
            var before = a.Mind;
            bool leaving = before.Phase == LandPhase.Walk || before.Phase == LandPhase.Flee;
            bool visible = a.Drawn.Present;
            var here = a.Drawn.At;
            if (visible && !abroad && !leaving && here.Distance(a.Den) > _library.MouthRadius)
            {
                a.Mind = new LandMind { Phase = LandPhase.Walk };
                Leave(a, Nobody, flow);
                return;
            }

            var selected = new LandVisitor { Distance = double.PositiveInfinity, Home = !visible };
            var person = Nobody;
            int priority = -1;
            foreach (var w in _walkers)
            {
                Vector2 from = World(here) - w.At;
                double scent = k.WindScale(new LandPoint(from.x, from.y), wind);
                // Wind towards the animal widens its circle past the nearest path. A walk on one stays quiet.
                if (w.Path && w.Velocity.magnitude <= k.sprintSpeed) scent = Math.Min(1, scent);
                double d = from.magnitude / scent;
                double speed = Vector2.Dot(w.Velocity, from.normalized);
                bool moving = speed > k.stillSpeed;
                // Someone running along the path is as loud as someone running at him.
                if (w.Path && moving && w.Velocity.magnitude > k.sprintSpeed) speed = w.Velocity.magnitude;
                bool scared = speed > (w.Path ? k.sprintSpeed : k.startleSpeed) || d < k.leave && moving && !w.Path;
                int rank = d >= k.look ? 0 : scared ? 5 : d < k.leave ? 4 : moving ? w.Path ? 2 : 3 : 1;
                if (rank < priority || rank == priority && d >= selected.Distance) continue;
                priority = rank;
                selected.Distance = d;
                selected.ClosingSpeed = speed;
                selected.OnPath = w.Path;
                person = new LandPoint(w.At.x, w.At.y);
            }

            a.Mind = k.React(before, selected, 1, dt, a.Species.LeaveAfterPathAlert);
            // The kit's clock can end before a long way out does. Nobody fades away on open ground.
            if (leaving && a.Mind.Phase == LandPhase.Hidden && !before.Arrived) a.Mind = before;
            switch (a.Mind.Phase)
            {
                case LandPhase.Alert:
                    if (priority > 0) a.Drawn.Heading = LandSchedule.Facing(person.x - here.x, person.y - here.y);
                    break;
                case LandPhase.Walk:
                case LandPhase.Flee:
                    if (a.Mind.Phase != before.Phase) Leave(a, person, flow);
                    break;
                case LandPhase.Calm:
                case LandPhase.Return:
                    if (visible) break;
                    if (!abroad) a.Mind = default;
                    else if (Clear(a)) ComeOut(a);
                    else a.Mind = before;
                    break;
            }
        }

        // One at a time out of the same hole: the next waits until the last is well away from it.
        bool Clear(Animal a)
        {
            foreach (var other in _pool)
                if (other != a && other.Routes == a.Routes && other.Drawn.Present &&
                    other.Drawn.At.Distance(a.Drawn.At) < a.Routes.Range.apart) return false;
            return true;
        }

        static void ComeOut(Animal a)
        {
            a.Drawn.Present = a.Joining = true;
            a.Far = false;
            a.Joined = 0;
        }

        static void Leave(Animal a, LandPoint person, double flow)
        {
            a.Escape = a.Routes.CoverFor(a.Drawn.At, person, a.Species.Habits.react.leave);
            a.LeavingAt = flow;
            a.Joining = false;
        }

        void Move(Animal a, LandSample plan, bool abroad, double frame, double flow)
        {
            switch (a.Mind.Phase)
            {
                case LandPhase.Alert:
                    a.Drawn.Motion = a.Species.Habits.Clip("alert");
                    a.Drawn.Frame = a.Drawn.Motion.Frame(a.Mind.Seconds + flow - _tick);
                    return;
                case LandPhase.Walk:
                case LandPhase.Flee:
                    Escape(a, flow);
                    return;
                case LandPhase.Hidden:
                    a.Drawn.Present = false;
                    return;
            }
            if (!a.Drawn.Present) return;
            if (!abroad)
            {
                // At his own door he goes in. Anywhere else the next decision walks him home.
                if (a.Drawn.At.Distance(a.Den) > _library.MouthRadius) return;
                a.Drawn.Present = a.Joining = false;
                a.Mind = default;
                return;
            }
            // The calendar may turn, or a frame may stall: from any real gap he walks.
            double reach = _library.MouthRadius + a.Species.Habits.Clip("run").v * frame;
            if (!a.Joining && a.Drawn.At.Distance(plan.At) > reach) ComeOut(a);
            if (a.Joining && !Join(a, plan, frame)) return;
            a.Joining = false;
            a.Drawn = plan;
            a.Mind.Arrived = a.Mind.Phase == LandPhase.Return;
        }

        // Follow the timetable's present spot along the proven ways until he stands on it.
        static bool Join(Animal a, LandSample plan, double frame)
        {
            var habits = a.Species.Habits;
            double left = a.Routes.Toward(a.Drawn.At, plan.At, out var next);
            a.Far |= left > habits.travel.farMetres;
            var clip = habits.Clip(a.Far ? habits.travel.far : habits.travel.near);
            double step = clip.v * frame;
            if (step >= left) return true;
            while (step > 0)
            {
                var at = a.Drawn.At;
                double d = at.Distance(next);
                if (d <= 0) break;
                a.Drawn.Heading = LandSchedule.Facing(next.x - at.x, next.y - at.y);
                a.Drawn.At = step < d ? at.Towards(next, step / d) : next;
                step -= d;
                if (step > 0) a.Routes.Toward(a.Drawn.At, plan.At, out next);
            }
            a.Joined += frame;
            a.Drawn.Coat = plan.Coat;
            a.Drawn.Motion = clip;
            a.Drawn.Frame = clip.Frame(a.Joined);
            return false;
        }

        static void Escape(Animal a, double flow)
        {
            var habits = a.Species.Habits;
            var clip = habits.Clip(a.Mind.Phase == LandPhase.Flee ? "run" : habits.travel.far);
            var path = a.Escape;
            double elapsed = flow - a.LeavingAt, distance = elapsed * clip.v;
            var start = path.Start;
            a.Drawn.Motion = clip;
            a.Drawn.Frame = clip.Frame(elapsed);
            for (int i = path.First; i < path.Points.Length; i++)
            {
                var end = path.Points[i];
                double length = start.Distance(end);
                if (distance < length)
                {
                    a.Drawn.At = start.Towards(end, distance / length);
                    a.Drawn.Heading = LandSchedule.Facing(end.x - start.x, end.y - start.y);
                    return;
                }
                distance -= length;
                start = end;
            }
            a.Drawn.At = start;
            a.Drawn.Present = false;
            a.Mind.Arrived = true;
        }

        void Show(Animal a)
        {
            var pose = a.Drawn;
            var sr = a.Renderer;
            if (sr.enabled != pose.Present) sr.enabled = pose.Present;
            if (!pose.Present)
            {
                a.Coat = null;
                return;
            }
            a.Drawn.Coat = a.Coat ??= pose.Coat;
            int index = pose.Heading * a.Species.Habits.columns + pose.Motion.firstColumn + pose.Frame;
            var cells = a.Coat == "winter" ? a.Species.WinterCells : a.Species.Cells;
            if (sr.sprite != cells[index]) sr.sprite = cells[index];
            Vector2 at = World(pose.At);
            Put(sr, at);
            WildlifePose camera = pose.Motion.camera switch
            {
                "Alert" => WildlifePose.Alert,
                "Sliding" => WildlifePose.Sliding,
                _ => WildlifePose.Resting
            };
            _sightings[Count++] = new WildlifeSighting(a.Species.Id, at, camera, a.Key,
                pose.Motion.moment == "the pounce" ? "moment.fox_pounce" : "");
        }
    }
}
