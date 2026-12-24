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
    /// untouched, so boarding and the tide work exactly as before; under the start wind this writes nothing.</para>
    ///
    /// <para><b>Never through the pier.</b> A boat with a line out is only ever thrown away from what she is tied
    /// to, or along it; one with no line drawn lies bow in, and is only ever thrown astern. A neighbour's boat moves along her own keel, which is how she lies to her berth. The
    /// player's boats lie still in this while he is aboard one: the deck under his feet does not slide.</para>
    ///
    /// <para>Runs after <see cref="BoatWaveMotion"/> has put the picture on her line and before
    /// <see cref="MeshHullDriver"/> hands it to the renderer.</para>
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-115)]
    public sealed class MooredTug : MonoBehaviour
    {
        private const float EasePerSecond = 0.5f;

        private Transform _visual;
        private MooredBoat _neighbour;
        private BoatMooring _mooring;
        private BoatController _boat;
        private MeshHullDriver _mesh;
        private double _seconds;   // its own running time: it stops when the game does
        private float _weight;
        private Vector3 _written, _offset;
        private int _seed;
        private bool _playerAboard;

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

        private void OnEnable() => EventBus.Subscribe<ControlModeChanged>(OnControlMode);

        private void OnDisable()
        {
            EventBus.Unsubscribe<ControlModeChanged>(OnControlMode);
            Clear();
        }

        private void OnControlMode(ControlModeChanged e) => _playerAboard = e.Mode == ControlMode.Aboard || e.Mode == ControlMode.OnDeck;

        private void LateUpdate() => Tick(Time.deltaTime);

        /// <summary>One step. Public so a test can walk a gale without waiting on frames.</summary>
        public void Tick(float dt)
        {
            _seconds += dt;
            var env = GameServices.Environment;
            GaleLookSettings look = GameServices.GaleLook;
            Vector2 wind = env != null && GameServices.Clock != null ? env.Sample().WindVector : Vector2.zero;
            float gale = look.Strength01(wind.magnitude);
            if (gale <= 0f && _weight <= 0f && _offset == Vector3.zero) return;   // an ordinary day costs one read

            Vector2 way = Vector2.zero;
            bool lying = _visual != null && Lies(wind, out way);
            _weight = Mathf.MoveTowards(_weight, lying ? gale : 0f, EasePerSecond * dt);
            if (_weight <= 0f || _visual == null) { Clear(); return; }

            float back = GaleBeat.Jerk01(_seconds, _seed, out float side);
            // She lies a little back on a taut line all the while the wind holds, and is thrown the rest.
            Place(way * (look.BoatSurgeMetres * _weight * (0.15f + 0.85f * back)), look.BoatYawDegrees * _weight * side);
        }

        /// <summary>Is she lying at a line with nobody aboard, and which way may the wind throw her?</summary>
        private bool Lies(Vector2 wind, out Vector2 way)
        {
            way = Vector2.zero;
            if (_neighbour == null) _neighbour = GetComponent<MooredBoat>();
            if (_neighbour != null && _neighbour.isActiveAndEnabled)
            {
                if (_neighbour.Way != VesselWay.Moored) return false;
                Vector2 keel = transform.up;
                way = keel * Mathf.Clamp(Vector2.Dot(wind.normalized, keel), -1f, 1f);
                return true;
            }

            if (_mooring == null) _mooring = GetComponent<BoatMooring>();
            if (_boat == null) _boat = GetComponent<BoatController>();
            if (_mooring == null || _playerAboard || (_boat != null && _boat.enabled)) return false;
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
            Vector3 p = _visual.position;
            // The wave motion puts her back on her line on most paths; on the ones where it writes nothing the last
            // step is still in the transform and comes off first.
            if (_offset != Vector3.zero && (p - _written).sqrMagnitude < 1e-10f) p -= _offset;
            _offset = new Vector3(offset.x, offset.y, 0f);
            _written = p + _offset;
            _visual.position = _written;
            YawDegrees = yaw;
            if (_mesh == null) _mesh = GetComponentInChildren<MeshHullDriver>();
            if (_mesh != null) _mesh.DrawnYawDegrees = yaw;
        }

        private void Clear()
        {
            if (_visual != null && _offset != Vector3.zero) Place(Vector2.zero, 0f);
            else if (_mesh != null) _mesh.DrawnYawDegrees = 0f;
            _offset = Vector3.zero;
            YawDegrees = 0f;
            _weight = 0f;
        }
    }
}