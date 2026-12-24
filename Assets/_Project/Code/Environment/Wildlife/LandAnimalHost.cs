using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.Environment
{
    /// <summary>One pool owned by the loaded region. Only an interrupted outing needs live state.</summary>
    public sealed class LandAnimalHost : MonoBehaviour, IWildlifePresence
    {
        sealed class Animal
        {
            public LandSpeciesDef Species;
            public LandSchedule Schedule;
            public LandRoutes Routes;
            public LandMind Mind;
            public LandSample Drawn;
            public LandRoutes.Escape Escape;
            public double LeavingAt, Lag;
            public bool CalledHome, Flooded;
            public SpriteRenderer Renderer;
            public int Key;
        }

        struct Walker
        {
            public Transform Person;
            public Vector2 At, Velocity;
            public bool Path;
        }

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
            var host = new GameObject(nameof(LandAnimalHost)) { hideFlags = HideFlags.DontSave };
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

        void Update()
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
                foreach (var hole in _holes)
                {
                    var sprite = _library.DenBySeason[season];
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
                    a.Drawn = default;
                    a.CalledHome = false;
                    a.Lag = 0;
                }
                if (a.Mind.Phase == LandPhase.Alert) a.Lag += frame;
                else a.Lag = Math.Max(0, a.Lag - frame);
                var pose = a.Schedule.Schedule(seed, total - a.Lag, flow - a.Lag, day, season, weather);
                if (think)
                {
                    // A dry range has no regular tidal cutoff. Never stand below the current tide.
                    var terrain = GameServices.TidalTerrain;
                    a.Flooded = pose.Present && terrain != null && _tide > terrain.ElevationAt(World(pose.At));
                }
                if (a.Flooded) pose.Present = false;
                if (think) Decide(a, pose, wind, dt, flow);
                Draw(a, pose, flow);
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
                w.Velocity = (at - w.At) / (float)dt;
                w.Path = WalkedPaths.IsOnPath(at) && WalkedPaths.IsOnPath(w.At);
                w.At = at;
                _walkers[j] = w;
            }
        }

        static Vector2 World(LandPoint p) => new((float)p.x, (float)p.y);

        // Evaluate each visitor from the same pre-tick mind. A runner must still scare the
        // animal when a closer, motionless walker is watching it from the path.
        void Decide(Animal a, LandSample pose, LandPoint wind, double dt, double flow)
        {
            var k = a.Species.Habits.react;
            var before = a.Mind;
            if (a.CalledHome && !before.Arrived) return;
            if (a.CalledHome)
            {
                a.CalledHome = false;
                before = default;
            }
            bool leaving = before.Phase == LandPhase.Walk || before.Phase == LandPhase.Flee;
            bool visible = a.Drawn.Present;
            var here = visible ? a.Drawn.At : pose.At;
            if (!pose.Present && visible && !leaving && (a.Flooded || here.Distance(pose.At) > _library.MouthRadius))
            {
                a.CalledHome = true;
                a.Mind = new LandMind { Phase = LandPhase.Walk };
                Leave(a, here, here, flow);
                return;
            }

            var selected = new LandVisitor { Distance = double.PositiveInfinity, Home = !pose.Present };
            var person = default(LandPoint);
            int priority = -1;
            foreach (var w in _walkers)
            {
                Vector2 from = World(here) - w.At;
                double d = from.magnitude / k.WindScale(new LandPoint(from.x, from.y), wind);
                double speed = Vector2.Dot(w.Velocity, from.normalized);
                bool moving = speed > k.stillSpeed;
                bool scared = speed > (w.Path ? k.sprintSpeed : k.startleSpeed) || d < k.leave && moving && !w.Path;
                int rank = d >= k.look ? 0 : scared ? 5 : d < k.leave ? 4 : moving ? w.Path ? 2 : 3 : 1;
                if (rank < priority || rank == priority && d >= selected.Distance) continue;
                priority = rank;
                selected.Distance = d;
                selected.ClosingSpeed = speed;
                selected.OnPath = w.Path;
                person = new LandPoint(w.At.x, w.At.y);
            }

            if (!pose.Present && !leaving && !visible) before = default;
            a.Mind = k.React(before, selected, 1, dt, a.Species.LeaveAfterPathAlert);
            if (before.Phase == LandPhase.Return && (a.Mind.Phase == LandPhase.Flee || a.Mind.Phase == LandPhase.Walk))
                a.Mind = new LandMind { Phase = LandPhase.Hidden };
            if (a.Mind.Phase == LandPhase.Alert)
            {
                if (!visible) a.Drawn = pose;
                if (priority > 0) a.Drawn.Heading = LandSchedule.Facing(person.x - here.x, person.y - here.y);
            }
            if (a.Mind.Phase == LandPhase.Walk || a.Mind.Phase == LandPhase.Flee)
            {
                if (a.Mind.Phase != before.Phase) Leave(a, here, person, flow);
            }
            if (a.Mind.Phase == LandPhase.Return)
            {
                // Rejoin out of view on the next decision. Nobody pops out beside a visitor.
                a.Mind.Arrived = selected.Distance >= k.look && pose.Present;
            }
        }

        static void Leave(Animal a, LandPoint here, LandPoint person, double flow)
        {
            a.Escape = a.Routes.CoverFor(here, person, a.Species.Habits.react.leave);
            a.LeavingAt = flow;
            a.Lag = 0;
        }

        static void Escape(Animal a, ref LandSample pose, double flow)
        {
            var habits = a.Species.Habits;
            var clip = habits.Clip(a.Mind.Phase == LandPhase.Flee ? "run" : habits.travel.far);
            var path = a.Escape;
            double elapsed = flow - a.LeavingAt, distance = elapsed * clip.v;
            var start = path.Start;
            for (int i = path.First; i < path.Points.Length; i++)
            {
                var end = path.Points[i];
                double length = start.Distance(end);
                if (distance < length)
                {
                    pose.Present = true;
                    pose.At = start.Towards(end, distance / length);
                    pose.Heading = LandSchedule.Facing(end.x - start.x, end.y - start.y);
                    pose.Motion = clip;
                    pose.Frame = clip.Frame(elapsed);
                    return;
                }
                distance -= length;
                start = end;
            }
            pose.Present = false;
            a.Mind.Arrived = true;
        }

        void Draw(Animal a, LandSample pose, double flow)
        {
            switch (a.Mind.Phase)
            {
                case LandPhase.Alert:
                    pose = a.Drawn;
                    pose.Motion = a.Species.Habits.Clip("alert");
                    pose.Frame = pose.Motion.Frame(a.Mind.Seconds + flow - _tick);
                    break;
                case LandPhase.Walk:
                case LandPhase.Flee:
                    Escape(a, ref pose, flow);
                    break;
                case LandPhase.Hidden:
                case LandPhase.Return:
                    pose.Present = false;
                    break;
            }
            a.Drawn = pose;
            var sr = a.Renderer;
            if (sr.enabled != pose.Present) sr.enabled = pose.Present;
            if (!pose.Present) return;
            int index = pose.Heading * a.Species.Habits.columns + pose.Motion.firstColumn + pose.Frame;
            var cells = pose.Coat == "winter" ? a.Species.WinterCells : a.Species.Cells;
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
