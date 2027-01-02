using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>A cafe's building through the day and across its threshold.</b> From the clock alone it shows the open or the
    /// shut front, lets its stove smoke, lights its lamps and shuts its door (<see cref="CafeDef"/>); nothing is saved.
    /// Going in, <see cref="BuildingInterior"/> decides that someone is inside and swaps the shell for the room; this
    /// lays the roof and the street wall over the room for that moment and lifts them off, the roof first
    /// (<see cref="IInteriorReveal"/>). Nobody is ever shut in: the door closes behind the last one out.
    /// </summary>
    [RequireComponent(typeof(BuildingInterior))]
    public sealed class CafeHouse : MonoBehaviour, IInteriorReveal, IDoorHours, IKeepsOwnLampHours
    {
        public const string PlugChildName = "DoorClosed";
        /// <summary>The child the room's furniture stands under.</summary>
        public const string PropsChildName = "Furniture";

        [SerializeField] private CafeDef _def;

        [Header("The front")]
        [SerializeField] private SpriteRenderer _shell;
        [SerializeField] private Sprite _shellOpen, _shellShut;
        [Tooltip("The street wall alone, laid over the room while it lifts off.")]
        [SerializeField] private SpriteRenderer _street;
        [SerializeField] private Sprite _streetOpen, _streetShut;
        [SerializeField] private SpriteRenderer _roof;

        [Header("Switched by the hours")]
        [Tooltip("The stove's smoke.")]
        [SerializeField] private GameObject _smoke;
        [Tooltip("The lit window and door glass, shown over the front while it is open (it lights itself after dark).")]
        [SerializeField] private GameObject _windowGlow;
        [Tooltip("The bracket lamp's lit glass, shown over the front whenever the front is (it lights itself after dark).")]
        [SerializeField] private GameObject _lampGlow;
        [Tooltip("The room's lamps, lit: after dark while someone works or stands inside.")]
        [SerializeField] private GameObject[] _roomLit = new GameObject[0];

        private BuildingInterior _interior;
        private PolygonCollider2D _plug;
        private float _sinceCheck;
        private float _lift = -1f;   // seconds since the roof began to lift; under 0 nothing lifts
        private bool _inside;

        public CafeDef Def => _def;

        /// <summary>True while the front shows open and the door lets a guest in.</summary>
        public bool IsOpen { get; private set; }

        public bool LetsInFromOutside => IsOpen;

        /// <summary>True while the doorway is blocked.</summary>
        public bool IsShut => _plug != null && _plug.enabled;

        /// <summary>True while the roof or the street wall still shows over the room.</summary>
        public bool IsLifting => _lift >= 0f;

        public SpriteRenderer Shell => _shell;
        public SpriteRenderer Street => _street;
        public SpriteRenderer Roof => _roof;
        public GameObject Smoke => _smoke;
        public GameObject[] RoomLit => _roomLit;

        public void ConfigureFront(CafeDef def, SpriteRenderer shell, Sprite shellOpen, Sprite shellShut,
                                   SpriteRenderer street, Sprite streetOpen, Sprite streetShut, SpriteRenderer roof,
                                   GameObject smoke, GameObject windowGlow, GameObject lampGlow)
        {
            _def = def;
            _shell = shell; _shellOpen = shellOpen; _shellShut = shellShut;
            _street = street; _streetOpen = streetOpen; _streetShut = streetShut;
            _roof = roof;
            _smoke = smoke; _windowGlow = windowGlow; _lampGlow = lampGlow;
            EndLift();
        }

        public void ConfigureRoomLamps(GameObject[] lit)
        {
            _roomLit = lit ?? new GameObject[0];
            foreach (GameObject go in _roomLit) if (go != null) go.SetActive(false);
        }

        /// <summary>Where the floor square <paramref name="column"/>, <paramref name="row"/> (row 0 by the street) has its
        /// middle, in the world.</summary>
        public Vector2 SquareWorld(int column, int row) => FloorWorld(_def.SquareCentre(column, row));

        /// <summary>Where a seat is, in the world.</summary>
        public Vector2 SeatWorld(int table, int seat) =>
            FloorWorld(_def.Tables[table].Position + _def.Tables[table].Seats[seat].FromTable);

        [Tooltip("How far up the screen the drawn floor lies over the ground, world units.")]
        [SerializeField] private float _floorLift;

        public float FloorLift { get => _floorLift; set => _floorLift = value; }

        /// <summary>A point <paramref name="up"/> metres over the floor, in the world.</summary>
        public Vector2 FloorPoint(Vector2 metres, float up) => FloorWorld(metres) + new Vector2(0f, up * IsoGround.HeightScale);

        private Vector2 FloorWorld(Vector2 metres)
        {
            if (_interior == null) _interior = GetComponent<BuildingInterior>();
            return _interior.Footprint.ModelToWorld(metres) + new Vector2(0f, _floorLift);
        }

        /// <summary>Set the building to a day and an hour.</summary>
        public void ApplyTime(Weekday day, float hour, bool skyNight)
        {
            if (_def == null) return;
            EnsurePlug();
            bool inside = _interior.IsInside;
            IsOpen = _def.IsOpenAt(day, hour);
            Show(_shell, IsOpen ? _shellOpen : _shellShut);
            Show(_street, IsOpen ? _streetOpen : _streetShut);
            Switch(_smoke, _def.SmokesAt(day, hour));
            Switch(_windowGlow, IsOpen && !inside);
            Switch(_lampGlow, !inside);
            bool lit = skyNight && (inside || _def.IsWorkedAt(day, hour));
            for (int i = 0; i < _roomLit.Length; i++) Switch(_roomLit[i], lit);
            bool shut = !IsOpen && !inside;
            if (_plug.enabled != shut) _plug.enabled = shut;
        }

        /// <inheritdoc/>
        public void Reveal(bool inside, int storey)
        {
            bool entered = inside && !_inside;
            _inside = inside;
            if (!inside) EndLift();
            else if (entered && Application.isPlaying && isActiveAndEnabled) BeginLift();
            if (Application.isPlaying) Check();
        }

        private void BeginLift()
        {
            if (_roof == null || _street == null) return;
            _lift = 0f;
            _roof.enabled = _street.enabled = true;
            Fade(_roof, 1f);
            Fade(_street, 1f);
        }

        private void EndLift()
        {
            _lift = -1f;
            if (_roof != null) _roof.enabled = false;
            if (_street != null) _street.enabled = false;
        }

        /// <summary>Move the lift on by <paramref name="seconds"/>.</summary>
        public void Lift(float seconds)
        {
            if (_lift < 0f) return;
            _lift += seconds;
            float roof = _def.RoofLiftSeconds, street = _def.StreetLiftSeconds;
            if (_lift >= roof + street) { EndLift(); return; }
            Fade(_roof, roof > 0f ? 1f - Mathf.Clamp01(_lift / roof) : 0f);
            Fade(_street, street > 0f ? 1f - Mathf.Clamp01((_lift - roof) / street) : 0f);
        }

        private static void Fade(SpriteRenderer r, float alpha)
        {
            Color c = r.color;
            c.a = alpha;
            r.color = c;
        }

        private static void Show(SpriteRenderer r, Sprite sprite)
        {
            if (r != null && sprite != null && r.sprite != sprite) r.sprite = sprite;
        }

        private static void Switch(GameObject go, bool on)
        {
            if (go != null && go.activeSelf != on) go.SetActive(on);
        }

        private void Awake() => EnsurePlug();

        private void EnsurePlug()
        {
            if (_plug != null) return;
            _interior = GetComponent<BuildingInterior>();
            Transform child = transform.Find(PlugChildName);
            if (child == null)
            {
                child = new GameObject(PlugChildName).transform;
                child.SetParent(transform, false);
            }
            _plug = child.GetComponent<PolygonCollider2D>();
            if (_plug == null) _plug = child.gameObject.AddComponent<PolygonCollider2D>();
            Vector2[] quad = _interior.Footprint.DoorwayPlugQuad(_interior.WallThicknessMetres, _interior.DoorwayWidthMetres);
            Vector2 origin = transform.position;
            for (int i = 0; i < quad.Length; i++) quad[i] -= origin;
            _plug.pathCount = 1;
            _plug.SetPath(0, quad);
            _plug.enabled = false;
        }

        private void OnEnable()
        {
            _sinceCheck = 0f;
            Check();
            if (Application.isPlaying) CafeServing.For(this);
        }

        private void Update()
        {
            if (_def == null) return;
            if (_lift >= 0f) Lift(Time.deltaTime);
            _sinceCheck += Time.unscaledDeltaTime;
            if (_sinceCheck < _def.CheckRealSeconds) return;
            _sinceCheck = 0f;
            Check();
        }

        private void Check()
        {
            IGameClock clock = GameServices.Clock;
            if (clock != null) ApplyTime(clock.Weekday, clock.HourOfDay, WatchFaceState.NightAt(clock.HourOfDay));
        }
    }
}
