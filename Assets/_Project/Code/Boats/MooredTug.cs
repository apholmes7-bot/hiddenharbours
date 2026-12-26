using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// <b>A boat lying at her line in a hard wind</b>: she is thrown back, the line checks her, her head falls off
    /// to one side. Small, heavy and never on a beat (<see cref="GaleBeat.Jerk01"/>), growing with the live wind
    /// from <see cref="GaleLookSettings.StartsAtWind"/>.
    ///
    /// <para><b>The picture only.</b> Her body, her berth, her line's length and where she counts as lying are
    /// untouched, so boarding and the tide work exactly as before; under the start wind this writes nothing. It is
    /// an addition to whatever place she is drawn at.</para>
    ///
    /// <para><b>Never into the pier or the next boat</b>, with neither end of her (<see cref="MooringRoom"/>). A
    /// boat with a line out is thrown away from what she is tied to, or along it; one with no line drawn lies bow
    /// in, and is thrown astern; a neighbour's boat on her two lines goes along her keel and a little off. The
    /// longer she is, the smaller her swing: her ends go no further than her middle does. On the bottom she lies
    /// still, and so does the boat the player stands on, whoever's she is.</para>
    ///
    /// <para>Runs after <see cref="BoatWaveMotion"/> has put the picture on her line and before
    /// <see cref="MeshHullDriver"/> hands it to the renderer. Holds with the game's clock.</para>
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-115)]
    public sealed class MooredTug : MonoBehaviour
    {
        private const float AbeamShare = 0.5f;          // on two lines she goes along more than off
        private const float LookAgainSeconds = 1f;
        private const float ReachMarginMetres = 0.15f;

        private Transform _visual;
        private MooredBoat _neighbour;
        private BoatMooring _mooring;
        private BoatController _boat;
        private MeshHullDriver _mesh;
        private HullPresence _hull;
        private HullTideRide _ride;
        private BerthChart _berths;
        private readonly MooringRoom _room = new MooringRoom();
        private double _seconds, _lookAt;   // her own running time: it stops when the game does
        private float _weight;
        private Vector2 _way;
        private Vector3 _written, _rest, _offset;
        private int _seed;
        private static bool s_aboard;       // he is on deck or at the wheel; for a neighbour's boat, she says it herself

        /// <summary>How far her picture stands off where she lies, world metres.</summary>
        public Vector2 Offset => _offset;
        /// <summary>How far her drawn head is off her true heading, degrees.</summary>
        public float YawDegrees { get; private set; }

        public static MooredTug Ensure(GameObject root, Transform visual)
        {
            var tug = root.GetComponent<MooredTug>();
            if (tug == null) tug = root.AddComponent<MooredTug>();
            tug.Clear();
            tug._visual = visual;
            return tug;
        }

        private void Awake()
        {
            Vector2 at = transform.position;
            _seed = Mathf.RoundToInt(at.x * 7f) * 31 + Mathf.RoundToInt(at.y * 7f);
        }

        private void OnDisable() => Clear();

        /// <summary>Heard from the start of play, not by each boat: one made after the word has gone out must know it
        /// too.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void HearWhereHeStands()
        {
            s_aboard = false;
            EventBus.Unsubscribe<ControlModeChanged>(OnControlMode);
            EventBus.Subscribe<ControlModeChanged>(OnControlMode);
        }

        private static void OnControlMode(ControlModeChanged e) => s_aboard = e.Mode == ControlMode.Aboard || e.Mode == ControlMode.OnDeck;

        private void LateUpdate() => Tick(Time.deltaTime);

        /// <summary>One step. Public so a test can walk a gale without waiting on frames.</summary>
        public void Tick(float dt)
        {
            var env = GameServices.Environment;
            IGameClock clock = GameServices.Clock;
            if (clock != null && clock.IsPaused)
            {
                // The sea stands still under her, so she does too: as she was drawn, on whatever place she has now.
                if (_visual != null && (_offset != Vector3.zero || YawDegrees != 0f)) Place(_offset, YawDegrees);
                return;
            }

            _seconds += dt;
            GaleLookSettings look = GameServices.GaleLook;
            Vector2 wind = env != null && clock != null ? LocalWeather.Shade(env.Sample()).WindVector : Vector2.zero;
            float gale = look.Strength01(wind.magnitude);
            if (gale <= 0f && _weight <= 0f && _offset == Vector3.zero) return;   // an ordinary day costs one read

            Vector2 way = Vector2.zero;
            bool lying = _visual != null && Lies(wind, out way);
            if (lying) _way = way;
            _weight = Mathf.MoveTowards(_weight, lying ? gale : 0f, (lying ? look.BoatEasePerSecond : look.BoatSettlePerSecond) * dt);
            if (_weight <= 0f || _visual == null) { Clear(); return; }

            float yawMost = look.BoatYawDegrees;
            if (_hull != null || TryGetComponent(out _hull))
            {
                HullFootprint lies = _hull.Footprint;
                // Her ends swing no further than her middle is thrown.
                if (lies.HalfLength > look.BoatSurgeMetres)
                    yawMost = Mathf.Min(yawMost, Mathf.Asin(look.BoatSurgeMetres / lies.HalfLength) * Mathf.Rad2Deg);
                if (_seconds >= _lookAt)
                {
                    _lookAt = _seconds + LookAgainSeconds;
                    float near = 2f * look.BoatSurgeMetres + ReachMarginMetres;
                    _room.Look(lies, near, _hull,
                               env != null ? env.WaterLevelAt(clock.TotalSeconds) : 0f);
                    KeepOffHerBerth(lies, near);
                }
            }

            float back = GaleBeat.Jerk01(_seconds, _seed, look.BoatBeatSeconds, out float side);
            // She lies a little back on a taut line all the while the wind holds, and is thrown the rest.
            Vector2 shift = _way * (look.BoatSurgeMetres * _weight * (0.15f + 0.85f * back));
            float yaw = yawMost * _weight * side;
            _room.Fit(ref shift, ref yaw);
            Place(shift, yaw);
        }

        /// <summary>At a berth, his or a neighbour's beside it, the wall is known from the berth itself, wherever it
        /// is drawn.</summary>
        private void KeepOffHerBerth(in HullFootprint lies, float near)
        {
            string region = _boat != null ? _boat.BerthRegionId : _neighbour != null ? _neighbour.RegionId : null;
            _berths ??= _boat != null && _boat.Berths != null ? _boat.Berths : new BerthChart();
            PlayerBerth berth = _berths.WallBeside(region, lies, near);
            if (berth != null) _room.KeepOff(berth.AwayFromWall, berth.WallDepthScale);
        }

        /// <summary>Is she lying at a line with nobody aboard, and which way may the wind throw her?</summary>
        private bool Lies(Vector2 wind, out Vector2 way)
        {
            way = Vector2.zero;
            if ((_ride != null || TryGetComponent(out _ride)) && _ride.IsAgroundNow()) return false;

            // TryGetComponent: asking plainly for a part she has not got makes garbage at every step.
            if ((_neighbour != null || TryGetComponent(out _neighbour)) && _neighbour.isActiveAndEnabled)
            {
                if (_neighbour.Way != VesselWay.Moored || _neighbour.PlayerAboard) return false;
                Vector2 keel = transform.up, d = wind.normalized;
                float along = Vector2.Dot(d, keel);
                way = keel * along + (d - keel * along) * AbeamShare;
                return true;
            }

            if (s_aboard) return false;
            if (_mooring == null) TryGetComponent(out _mooring);
            if (_boat == null) TryGetComponent(out _boat);
            if (_mooring == null || (_boat != null && _boat.enabled)) return false;
            if (!_mooring.HasLineOut || _mooring.IsHeld)
            {
                // Left lying with no line drawn, bow in to what she lies at: she can only be thrown astern.
                Vector2 bow = transform.up;
                way = -bow * Mathf.Clamp01(-Vector2.Dot(wind.normalized, bow));
                return true;
            }
            way = AwayFrom(_mooring.TiePoint, transform.position, wind);
            return true;
        }

        /// <summary>Down the wind, less whatever of it points at the tie: beside a pier she is thrown along it or
        /// off it, never into it.</summary>
        public static Vector2 AwayFrom(Vector2 tie, Vector2 boat, Vector2 wind)
        {
            if (wind.sqrMagnitude < 1e-6f) return Vector2.zero;
            Vector2 d = wind.normalized;
            Vector2 off = boat - tie;
            if (off.sqrMagnitude < 1e-6f) return Vector2.zero;
            off.Normalize();
            float into = Vector2.Dot(d, off);
            return into >= 0f ? d : d - off * into;
        }

        private void Place(Vector2 offset, float yaw)
        {
            // The wave motion puts her back on her line on most paths; on the ones where it writes nothing the last
            // step is still in the transform and comes off first. Known by her place in her own hull, never in the
            // world: she may have moved on her line since.
            if (_offset != Vector3.zero && (_visual.localPosition - _written).sqrMagnitude < 1e-10f) _visual.localPosition = _rest;
            _rest = _visual.localPosition;
            _offset = new Vector3(offset.x, offset.y, 0f);
            _visual.position += _offset;
            _written = _visual.localPosition;
            YawDegrees = yaw;
            if (_mesh != null || TryGetComponent(out _mesh)) _mesh.DrawnYawDegrees = yaw;
        }

        private void Clear()
        {
            if (_visual != null && _offset != Vector3.zero) Place(Vector2.zero, 0f);
            else if (_mesh != null) _mesh.DrawnYawDegrees = 0f;
            _offset = Vector3.zero;
            YawDegrees = 0f;
            _weight = 0f;
            _lookAt = 0;
        }
    }
}