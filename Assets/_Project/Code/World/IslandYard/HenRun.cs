using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>The hens in one run.</b> Sits on the hen-yard prefab at the run's centre and draws its
    /// <see cref="HenFlockDef"/>'s hens from a fixed pool of sprite renderers made once, the first time it runs.
    /// Where each hen is and which cell she shows is <see cref="HenSchedule.PoseAt"/>, read from the clock every
    /// frame: nothing is saved and nothing is simulated step by step (rule 5).
    ///
    /// <para><b>Talks through Core only</b> (rule 4): the clock and config from <see cref="GameServices"/>, the
    /// world seed from <see cref="GameServices.Environment"/>. Sorting uses <see cref="SortingBands"/>, the same
    /// mapping the island's Y-sorted props use, so a hen layers with the wire, the henhouse and the player.</para>
    ///
    /// <para><b>No per-frame allocation</b> (rule 7): the pool and the seeds are made in <see cref="Build"/>;
    /// a frame writes a sprite, a position and an order only when they change.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HenRun : MonoBehaviour, IHenYard
    {
        [SerializeField] HenFlockDef _flock;

        int _hensOut;
        bool _built;
        int _builtSeed;
        HenTuning _k;
        uint[] _seeds;
        SpriteRenderer[] _renderers;
        int[] _cells;
        HenPose[] _poses;

        /// <summary>The flock this run draws.</summary>
        public HenFlockDef Flock
        {
            get => _flock;
            set { _flock = value; _built = false; }
        }

        /// <summary>How many hens the pool holds (0 before the first build).</summary>
        public int HenCount => _built ? _renderers.Length : 0;

        /// <summary>Hen <paramref name="i"/>'s pose at the last draw (tests and plates read it).</summary>
        public HenPose PoseOf(int i) => _built && i >= 0 && i < _poses.Length ? _poses[i] : default;

        /// <summary>Hen <paramref name="i"/>'s renderer, or null.</summary>
        public SpriteRenderer RendererOf(int i) => _built && i >= 0 && i < _renderers.Length ? _renderers[i] : null;

        static int WorldSeed => GameServices.Environment != null ? GameServices.Environment.WorldSeed : 0;

        /// <summary>The run's centre (Core's <see cref="IHenYard"/>: the audio hears the hens here).</summary>
        public Vector2 Position => transform.position;

        /// <summary>How many hens were out in the run at the last draw (the rest are roosting).</summary>
        public int HensOut => _built ? _hensOut : 0;

        // The run is heard while it is live: it registers with Core's HenYards and leaves when it goes.
        void OnEnable() => HenYards.Register(this);
        void OnDisable() => HenYards.Unregister(this);

        void Build()
        {
            _built = false;
            if (_flock == null || _flock.Problem() != null) return;
            int seed = WorldSeed;
            int count = _flock.Hens.Length;
            if (_renderers != null)
                for (int i = 0; i < _renderers.Length; i++)
                    if (_renderers[i] != null) Discard(_renderers[i].gameObject);
            _k = _flock.ToTuning();
            _seeds = new uint[count];
            _renderers = new SpriteRenderer[count];
            _cells = new int[count];
            _poses = new HenPose[count];
            for (int i = 0; i < count; i++)
            {
                HenEntry hen = _flock.Hens[i];
                _seeds[i] = HenSchedule.SeedFor(seed, _flock.Id, hen.Id);
                var go = new GameObject("hen " + hen.Id) { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.enabled = false;
                _renderers[i] = sr;
                _cells[i] = -1;
            }
            _builtSeed = seed;
            _built = true;
        }

        static void Discard(GameObject go)
        {
            if (Application.isPlaying) Destroy(go);
            else DestroyImmediate(go);
        }

        void Update()
        {
            if (!_built || _builtSeed != WorldSeed) Build();
            if (!_built) return;
            DrawNow();
        }

        /// <summary>Reads the clock and places every hen now (the plates and tests call it).</summary>
        public void DrawNow()
        {
            if (!_built || _builtSeed != WorldSeed) Build();
            if (!_built) return;
            IGameClock clock = GameServices.Clock;
            GameConfig config = GameServices.Config;
            double flow = clock != null ? clock.FlowSeconds : 0.0;
            float hour = clock != null ? clock.HourOfDay : 12f;
            double perHour = config != null ? config.SecondsPerHour : GameConfig.DefaultSecondsPerDay / 24.0;
            Vector3 origin = transform.position;
            int out_ = 0;
            for (int i = 0; i < _renderers.Length; i++)
            {
                SpriteRenderer sr = _renderers[i];
                if (sr == null) continue;
                HenPose pose = HenSchedule.PoseAt(_k, _seeds[i], flow, hour, perHour);
                _poses[i] = pose;
                if (sr.enabled != pose.Visible) sr.enabled = pose.Visible;
                if (!pose.Visible) continue;
                out_++;
                int cell = pose.Cell;
                if (cell != _cells[i])
                {
                    sr.sprite = _flock.Hens[i].Cells[cell];
                    _cells[i] = cell;
                }
                Vector3 at = new Vector3(origin.x + pose.Local.x, origin.y + pose.Local.y, origin.z);
                if (sr.transform.position != at) sr.transform.position = at;
                int order = OrderFor(at.y);
                if (sr.sortingOrder != order) sr.sortingOrder = order;
            }
            _hensOut = out_;
        }

        /// <summary>The island's Y-sort mapping (the one <c>YSortSprite</c> applies), from <see cref="SortingBands"/>.</summary>
        public static int OrderFor(float worldY) =>
            Mathf.Clamp(Mathf.RoundToInt(SortingBands.DecorBase - worldY * SortingBands.OrdersPerMetre),
                        SortingBands.DecorFloor, SortingBands.DecorCeiling);
    }
}
