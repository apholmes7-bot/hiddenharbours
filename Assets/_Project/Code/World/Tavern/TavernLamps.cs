using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>The barroom's lamps, lit while the tavern is open and the light is going.</b> Each wall lamp is drawn
    /// unlit, with its lit picture and its glow as children that this switches together: on while the tavern
    /// is open and it is dusk or dark (<see cref="TavernDef.LampsLitAt"/>), off otherwise. The lit picture
    /// draws over the night's darkness the way a lit window pane does, and the glow is a village lamp's own
    /// (built by the prefab builder), so the room reads warm and lit at night with no new lighting system.
    ///
    /// <para><b>The windows outside.</b> The shell's own emitter sheet lights its windows, as every village
    /// house's does, but the tavern's hours decide which: the ground floor's rooms (the kitchen, parlour, hall
    /// and porch sources) glow while the lamps are lit, the upper storey's (the flat) while
    /// <see cref="TavernDef.FlatLitAt"/>. The gains reach the shader through Core
    /// (<see cref="EmitterSourceGains"/>); the dark still decides how strongly, as on every other house.</para>
    ///
    /// <para>Lives on the tavern root (always active); the lamps themselves sit in the room's furniture, which
    /// the building shows only while someone is inside. Looks at the clock every
    /// <see cref="TavernDef.CheckRealSeconds"/>; nothing is saved (rule 5).</para>
    /// </summary>
    public sealed class TavernLamps : MonoBehaviour, IMusicVenue, IKeepsOwnLampHours
    {
        [SerializeField] private TavernDef _def;
        [Tooltip("What is switched on while the lamps are lit: each lamp's lit picture and its glow.")]
        [SerializeField] private GameObject[] _lit = new GameObject[0];
        [Tooltip("What is switched on while the keeper's flat over the barroom is lit (TavernDef.FlatLitAt): its lamps' lit pictures and glows.")]
        [SerializeField] private GameObject[] _flatLit = new GameObject[0];
        [Tooltip("The tavern's shell, whose emitter sheet lights the windows outside: the ground floor's with the lamps, the flat's with the flat.")]
        [SerializeField] private SpriteRenderer _shell;
        [Tooltip("Pictures drawn over the shell that carry its emitter sheet's sources too (the front door swung open, " +
                 "its doorway the hall's light): their glass and doorways glow with the same storeys as the shell's.")]
        [SerializeField] private SpriteRenderer[] _glowsWithShell = new SpriteRenderer[0];
        private MaterialPropertyBlock _block;

        private float _sinceCheck;
        private int _shown = -1;   // -1 not yet decided, 0 out, 1 lit
        private int _flatShown = -1;

        /// <summary>The tavern these lamps belong to.</summary>
        [SerializeField] private TavernBandDef _band;
        [SerializeField] private GameObject _musicBoard;

        public TavernDef Def => _def;

        /// <summary>True while the lamps are lit.</summary>
        public bool Lit => _shown == 1;

        /// <summary>The objects switched with the lamps.</summary>
        public GameObject[] LitObjects => _lit;

        /// <summary>The objects switched with the flat's lamps.</summary>
        public GameObject[] FlatLitObjects => _flatLit;

        /// <summary>True while the flat's lamps are lit.</summary>
        public bool FlatLit => _flatShown == 1;

        /// <summary>The shell whose windows these lamps light.</summary>
        public SpriteRenderer Shell => _shell;

        /// <summary>The pictures over the shell whose glow follows the shell's (the open front door).</summary>
        public SpriteRenderer[] GlowsWithShell => _glowsWithShell;

        // ---- IMusicVenue: the barroom's evening music is on while the lamps are lit ----------------
        // The Audio module plays it (a music Def names this tavern's id) and never names this class.

        private BuildingInterior _interior;

        /// <inheritdoc/>
        public string VenueId => _def != null ? _def.Id : "";

        /// <inheritdoc/>
        public bool MusicWanted => Lit;

        /// <inheritdoc/>
        public bool ListenerInside => _interior != null && _interior.IsInside && _interior.Level == 0;

        /// <inheritdoc/>
        public Vector2 Position => transform.position;

        /// <summary>For the prefab builder and tests.</summary>
        public void Configure(TavernDef def, GameObject[] lit, GameObject[] flatLit = null, SpriteRenderer shell = null)
        {
            _def = def;
            _shell = shell;
            _lit = lit ?? new GameObject[0];
            _flatLit = flatLit ?? new GameObject[0];
            _shown = -1;
            _flatShown = -1;
        }

        /// <summary>Lights or puts out the lamps for <paramref name="hourOfDay"/>, given whether the shared sky
        /// calls it night. Returns whether they are lit. Public so a test drives it without a clock.</summary>
        public bool ApplyHour(float hourOfDay, bool skyNight)
        {
            if (_band && _musicBoard && _musicBoard.activeSelf != _band.PlaysAt(hourOfDay))
                _musicBoard.SetActive(!_musicBoard.activeSelf);
            int want = _def != null && _def.LampsLitAt(hourOfDay, skyNight) ? 1 : 0;
            if (want != _shown)
            {
                _shown = want;
                Switch(_lit, want == 1);
            }
            int flat = _def != null && _def.FlatLitAt(hourOfDay, skyNight) ? 1 : 0;
            if (flat != _flatShown)
            {
                _flatShown = flat;
                Switch(_flatLit, flat == 1);
            }
            LightTheWindows();
            return want == 1;
        }

        /// <summary>Writes the shell's window gains for the state just decided: on every check, because the
        /// write is cheap, comes only with the clock check, and a re-enabled renderer may have lost its block.</summary>
        private void LightTheWindows()
        {
            if (_shell == null) return;
            _block ??= new MaterialPropertyBlock();
            EmitterSourceGains.ForStoreys(_shown == 1 ? 1f : 0f, _flatShown == 1 ? 1f : 0f,
                                          out Vector4 low, out Vector4 high);
            EmitterSourceGains.Apply(_shell, _block, low, high);
            if (_glowsWithShell == null) return;
            for (int i = 0; i < _glowsWithShell.Length; i++)
                if (_glowsWithShell[i] != null) EmitterSourceGains.Apply(_glowsWithShell[i], _block, low, high);
        }

        private static void Switch(GameObject[] objects, bool on)
        {
            for (int i = 0; i < objects.Length; i++)
                if (objects[i] != null && objects[i].activeSelf != on) objects[i].SetActive(on);
        }

        private void OnEnable()
        {
            _sinceCheck = 0f;
            Check();
            if (_interior == null) TryGetComponent(out _interior);
            MusicVenues.Register(this);
        }

        private void OnDisable() => MusicVenues.Unregister(this);

        private void Update()
        {
            if (_def == null) return;
            _sinceCheck += Time.unscaledDeltaTime;
            if (_sinceCheck < _def.CheckRealSeconds) return;
            _sinceCheck = 0f;
            Check();
        }

        private void Check()
        {
            IGameClock clock = GameServices.Clock;
            if (clock != null) ApplyHour(clock.HourOfDay, WatchFaceState.NightAt(clock.HourOfDay));
        }
    }
}
