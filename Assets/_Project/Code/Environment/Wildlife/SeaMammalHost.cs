using System;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Environment
{
    /// <summary>One persistent producer. It hands the tracker the clock, the sea and the hulls, and
    /// draws and reports what comes back.</summary>
    public sealed class SeaMammalHost : MonoBehaviour, IWildlifePresence, IWildlifePictures
    {
        static bool _installed;
        public int Count { get; private set; }
        public int Capacity => _seen?.Length ?? 0;
        public int WaveReads { get; private set; }

        struct Water
        {
            public bool Known;
            public WaveFetchSample Fetch;
        }

        SwimPlaceDef _place;
        SwimTracker _track;
        GameConfig _config;
        Water[] _water;
        WildlifeSighting[] _seen;
        SwimmerPicture[] _pictures;
        Material _material;
        SwimHull[] _boats = new SwimHull[8];
        IHullPresence[] _owners = new IHullPresence[8];
        int _boatCount;
        IEnvironmentService _sea;
        IGameClock _clock;
        int _seed;
        double _lastObservation, _lastFlow;
        bool _running;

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
            _seen = new WildlifeSighting[place.Species.Slots.Length * place.Groups.Length];
            _water = new Water[Capacity];
            var shader = Resources.Load<Shader>("SwimmerWaterline");
            if (shader != null)
            {
                _material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                _pictures = new SwimmerPicture[Capacity];
                for (int i = 0; i < Capacity; i++) _pictures[i] = new SwimmerPicture(transform, _material, i);
            }
        }

        double Level(double t) => _sea.WaterLevelAt(t);
        double SeaState(double t) => _sea.SeaState01At(t);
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
            _track.Reset();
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
                _track = new SwimTracker(_place, config, Level, SeaState, Bed, Closed);
            }
            if (_clock != clock || _sea != sea || _seed != sea.WorldSeed || !_track.Continues(flow, hour))
                Clear();
            _clock = clock;
            _sea = sea;
            _seed = sea.WorldSeed;
            _lastFlow = flow;
            if (_track.Due(flow))
            {
                ObserveBoats(_running ? flow - _lastObservation : 0);
                _lastObservation = flow;
                for (int key = 0; key < Capacity; key++) _water[key].Known = false;
            }
            _track.Advance(_seed, flow, hour, _boats, _boatCount);
            _running = true;

            float level = sea.WaterLevelAt(hour);
            for (int key = 0; key < _track.Count; key++)
            {
                if (!_track.TryGet(key, out SwimPose pose))
                {
                    _pictures?[key].Hide();
                    continue;
                }
                // Beside a hull nobody shows a back. The animal stays in view, swimming under the water.
                if (pose.Surface && HullPresences.WithinReachNow(pose.Position.World,
                        (float)(_place.Species.Clearance + _place.Species.Length / 2)))
                    _track.Dip(ref pose, pose.Depth, flow);
                Present(key, pose, camera, level);
            }
        }

        // How far up the screen the water stands at a place. The tide lifts it as it lifts every picture that
        // floats. The swell lifts it by the rule of the hulls and floating vehicles, as the water itself is
        // drawn, and not at all where the water is drawn flat.
        float Rise(Vector2 at, float level, in WaveFetchSample fetch)
        {
            float tide = TidalRide.ScreenRise(level, 0);
            if (!DisplacedSea.TryGet(out DisplacedSeaState sea) || !SharedWaveField.TryGet(out WaveTrains field))
                return tide;
            WaveReads++;
            float wave = WaveMath.Sample(at * sea.FreqScale, 0, field, fetch).Height;
            float bed = GameServices.TidalTerrain?.ElevationAt(at) ?? float.NegativeInfinity;
            return tide + ShoreFadeMath.DisplacedHeight(wave, level - bed, sea.ShoreFadeBandMeters, sea.Exaggeration);
        }

        void Present(int key, SwimPose pose, Camera camera, float level)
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
            ref Water water = ref _water[key];
            if (!water.Known)
            {
                water.Fetch = GameServices.FetchAt(pose.Position.World);
                water.Known = true;
            }
            Vector2 plan = pose.Position.World;
            pivot.y = plan.y + Rise(plan, level, water.Fetch);
            if (_pictures != null)
            {
                SwimmerPicture picture = _pictures[key];
                picture.DrawAnimal(_place.Species, pose, pivot, _lastFlow);
                if (picture.HasRing) picture.LiftRing(Rise(picture.RingPlan, level, water.Fetch));
            }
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

        public int CopyPictures(string subjectId, int key, Renderer[] into, int count)
        {
            if (_pictures == null || _place == null || key < 0 || key >= _pictures.Length ||
                !string.Equals(subjectId, _place.Species.Id, System.StringComparison.Ordinal)) return count;
            return _pictures[key].CopyTo(into, count);
        }

        public int CopySightings(WildlifeSighting[] into)
        {
            int n = Math.Min(Count, into?.Length ?? 0);
            if (n > 0) Array.Copy(_seen, into, n);
            return n;
        }
    }
}
