using System;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Environment
{
    /// <summary>One persistent producer. Only the avoidance tick remembers the previous half second.
    /// The clock supplies every animation frame, including frames between avoidance samples.</summary>
    public sealed class SeaMammalHost : MonoBehaviour, IWildlifePresence
    {
        public const double Tick = .5;
        static bool _installed;
        public int Count { get; private set; }
        public int Capacity => _slots?.Length ?? 0;
        public int WaveReads { get; private set; }

        struct Slot
        {
            public SwimAvoidance Memory;
            public SwimPose Previous, LastShown;
            public bool Active, HasFetch;
            public WaveFetchSample Fetch;
        }

        SwimPlaceDef _place;
        SwimRoute _route;
        GameConfig _config;
        Slot[] _slots;
        SwimPose[] _wanted;
        WildlifeSighting[] _seen;
        SwimmerPicture[] _pictures;
        Material _material;
        SwimHull[] _boats = new SwimHull[8];
        IHullPresence[] _owners = new IHullPresence[8];
        int _boatCount;
        IEnvironmentService _sea;
        IGameClock _clock;
        int _seed;
        Func<double, double> _level;
        Func<SwimPoint, double> _bed;
        double _tick, _lastObservation, _lastFlow, _lastHour;
        bool _running;
        readonly WaveFieldAnimator _fallback = new WaveFieldAnimator();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            if (_installed) return;
            var place = Resources.Load<SwimPlaceDef>("SeaMammals/StPetersSwim");
            if (place == null || place.Species == null) return;
            var host = new GameObject("Swimmer groups") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
            host.AddComponent<SeaMammalHost>().Build(place);
            _installed = true;
        }

        void Build(SwimPlaceDef place)
        {
            _place = place;
            _wanted = new SwimPose[place.Species.Slots.Length];
            _slots = new Slot[_wanted.Length * place.Groups.Length];
            _seen = new WildlifeSighting[_slots.Length];
            var shader = Resources.Load<Shader>("SwimmerWaterline");
            if (shader != null)
            {
                _material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                _pictures = new SwimmerPicture[Capacity];
                for (int i = 0; i < Capacity; i++) _pictures[i] = new SwimmerPicture(transform, _material, i);
            }
            _level = Level;
            _bed = Bed;
        }

        double Level(double t) => _sea.WaterLevelAt(t);
        static double Bed(SwimPoint p) => GameServices.TidalTerrain?.ElevationAt(p.World) ?? double.NegativeInfinity;

        void OnDisable()
        {
            WildlifePresences.Unregister(this);
            Clear();
        }

        void OnDestroy()
        {
            if (_material != null)
            {
                if (Application.isPlaying) Destroy(_material);
                else DestroyImmediate(_material);
            }
            _installed = false;
        }

        void Clear()
        {
            Count = _boatCount = 0;
            if (!_running) return;
            if (_pictures != null) foreach (var picture in _pictures) picture.Hide();
            Array.Clear(_slots, 0, Capacity);
            Array.Clear(_owners, 0, _owners.Length);
            _running = false;
        }

        void ObserveBoats(double dt)
        {
            var hulls = HullPresences.Active;
            if (hulls.Count > _boats.Length)
            {
                int n = Mathf.NextPowerOfTwo(hulls.Count);
                Array.Resize(ref _boats, n);
                Array.Resize(ref _owners, n);
            }
            for (int i = 0; i < hulls.Count; i++)
            {
                HullFootprint h = hulls[i].Footprint;
                var centre = new SwimPoint(h.Center.x, h.Center.y);
                var velocity = i < _boatCount && ReferenceEquals(_owners[i], hulls[i])
                    ? SwimHull.Movement(centre - _boats[i].Centre, dt, _place.Species.JumpSpeed) : default;
                _boats[i] = new SwimHull { Centre = centre, Velocity = velocity,
                    Bow = new SwimPoint(h.BowDirection.x, h.BowDirection.y),
                    HalfBeam = h.HalfBeam, HalfLength = h.HalfLength };
                _owners[i] = hulls[i];
            }
            for (int i = hulls.Count; i < _boatCount; i++) _owners[i] = null;
            _boatCount = hulls.Count;
        }

        bool Closed(int mark)
        {
            if (mark < 0) return false;
            SwimMark m = _place.Marks[mark];
            if (string.IsNullOrEmpty(m.StandsWhileFlag)) return false;
            var save = GameServices.Save;
            return save != null && (DemoBuild.Enabled ||
                (save.GetFlag(m.StandsWhileFlag) && !save.GetFlag(m.LiftedByFlag)));
        }

        void LateUpdate() => Refresh(Camera.main);

        public void Refresh(Camera camera)
        {
            Count = WaveReads = 0;
            var clock = GameServices.Clock;
            var sea = GameServices.Environment;
            var config = GameServices.Config;
            if (_place == null || clock == null || sea == null || config == null ||
                !WildlifePresences.IsOpen(_place.RegionId) ||
                clock.Season < _place.Species.FirstSeason || clock.Season > _place.Species.LastSeason)
            {
                Clear();
                return;
            }

            WildlifePresences.Register(this);
            double flow = clock.FlowSeconds, hour = clock.TotalSeconds;
            if (_config != config)
            {
                Clear();
                _config = config;
                _route = new SwimRoute(_place, config);
            }
            if (_clock != clock || _sea != sea || _seed != sea.WorldSeed ||
                flow < _lastFlow || hour < _lastHour || flow - _lastFlow > Tick || hour - _lastHour > Tick)
                Clear();
            _clock = clock;
            _sea = sea;
            _seed = sea.WorldSeed;
            _lastFlow = flow;
            _lastHour = hour;
            bool step = !_running || flow - _tick >= Tick;
            if (step)
            {
                ObserveBoats(_running ? flow - _lastObservation : 0);
                _lastObservation = flow;
                _tick = _running ? _tick + Tick : flow;
                _running = true;
            }

            float level = sea.WaterLevelAt(hour);
            var sample = sea.Sample();
            for (int g = 0; g < _place.Groups.Length; g++)
            {
                int n = _route.Sample(_seed, _place.Groups[g], flow, hour, level, sample.SeaState01, _level, _wanted);
                for (int i = 0; i < _wanted.Length; i++)
                {
                    int key = g * _wanted.Length + i;
                    ref Slot slot = ref _slots[key];
                    SwimPose pose = _wanted[i];
                    if (i >= n || !pose.Present || Closed(pose.Mark))
                    {
                        if (slot.Active) _pictures?[key].Hide();
                        slot = default;
                        continue;
                    }
                    if (step || !slot.Active)
                    {
                        slot.Previous = slot.Active ? slot.LastShown : pose;
                        slot.Memory.Step(_place, i, pose, _boats, _boatCount, Tick, level, _bed);
                        slot.HasFetch = false;
                        slot.Active = true;
                    }
                    if (slot.Memory.Mode != SwimMode.Calm || slot.Memory.Hold)
                    {
                        pose = slot.Memory.Pose;
                        double u = Math.Clamp((flow - _tick) / Tick, 0, 1);
                        pose.Position = SwimPoint.Blend(slot.Previous.Position, pose.Position, u);
                        pose.Depth = slot.Previous.Depth + (pose.Depth - slot.Previous.Depth) * u;
                        double turn = SwimRoute.Mod(pose.Heading - slot.Previous.Heading + Math.PI, 2 * Math.PI) - Math.PI;
                        pose.Heading = SwimRoute.Mod(slot.Previous.Heading + turn * u, 2 * Math.PI);
                    }
                    slot.LastShown = pose;
                    if (pose.Surface && HullPresences.WithinReachNow(pose.Position.World,
                        (float)(_place.Species.Clearance + _place.Species.Length / 2)))
                    {
                        _pictures?[key].Hide();
                        continue;
                    }
                    Present(key, ref slot, pose, camera, level, sample);
                }
            }
        }

        void Present(int key, ref Slot slot, SwimPose pose, Camera camera, float level, EnvironmentSample sample)
        {
            Vector2 pivot = pose.Position.World;
            pivot.y += TidalRide.ScreenRise(level, 0);
            if (camera == null) { _pictures?[key].Hide(); return; }
            Vector2 offset = pivot - (Vector2)camera.transform.position;
            float margin = (float)_place.Species.Length;
            if (Mathf.Abs(offset.x) > camera.orthographicSize * camera.aspect + margin ||
                Mathf.Abs(offset.y) > camera.orthographicSize + margin)
            {
                _pictures?[key].Hide();
                return;
            }
            if (!slot.HasFetch)
            {
                slot.Fetch = GameServices.FetchAt(pose.Position.World);
                slot.HasFetch = true;
            }
            if (!SharedWaveField.TryGet(out WaveTrains field))
                field = _fallback.Tick(0, _lastHour, _lastFlow, sample.WindVector, sample.SeaState01,
                    GameServices.WaveField, WaveFieldAnimatorSettings.Default);
            float wave = WaveMath.Sample(pose.Position.World, 0, field, slot.Fetch).Height;
            WaveReads++;
            pivot.y += TidalRide.ScreenRise(wave, 0);
            SwimClip clip = _place.Species.Clip(pose.Stroke);
            _pictures?[key].Draw(clip.Picture(pose.Heading, pose.Frame), pose.Position.World, pivot, (float)pose.Depth);
            _seen[Count++] = Sighting(_place.Species, key, pose, pivot);
        }

        public static WildlifeSighting Sighting(SeaMammalDef species, int key, SwimPose pose, Vector2 pivot)
        {
            if (!pose.Moment) return new WildlifeSighting(species.Id, pivot, WildlifePose.Diving, key);
            SwimClip clip = species.Clip(pose.Stroke);
            Vector2 back = pivot + SwimPoint.Forward(pose.Heading).World * (float)clip.Ahead[pose.Frame];
            back.y += TidalRide.ScreenRise((float)clip.Up[pose.Frame], 0);
            return new WildlifeSighting(species.Id, back, WildlifePose.Swimming, key);
        }

        public int CopySightings(WildlifeSighting[] into)
        {
            int n = Math.Min(Count, into?.Length ?? 0);
            if (n > 0) Array.Copy(_seen, into, n);
            return n;
        }
    }
}
