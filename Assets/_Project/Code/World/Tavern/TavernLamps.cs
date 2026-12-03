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
    /// <para>Lives on the tavern root (always active); the lamps themselves sit in the room's furniture, which
    /// the building shows only while someone is inside. Looks at the clock every
    /// <see cref="TavernDef.CheckRealSeconds"/>; nothing is saved (rule 5).</para>
    /// </summary>
    public sealed class TavernLamps : MonoBehaviour
    {
        [SerializeField] private TavernDef _def;
        [Tooltip("What is switched on while the lamps are lit: each lamp's lit picture and its glow.")]
        [SerializeField] private GameObject[] _lit = new GameObject[0];

        private float _sinceCheck;
        private int _shown = -1;   // -1 not yet decided, 0 out, 1 lit

        /// <summary>The tavern these lamps belong to.</summary>
        public TavernDef Def => _def;

        /// <summary>True while the lamps are lit.</summary>
        public bool Lit => _shown == 1;

        /// <summary>The objects switched with the lamps.</summary>
        public GameObject[] LitObjects => _lit;

        /// <summary>For the prefab builder and tests.</summary>
        public void Configure(TavernDef def, GameObject[] lit)
        {
            _def = def;
            _lit = lit ?? new GameObject[0];
            _shown = -1;
        }

        /// <summary>Lights or puts out the lamps for <paramref name="hourOfDay"/>, given whether the shared sky
        /// calls it night. Returns whether they are lit. Public so a test drives it without a clock.</summary>
        public bool ApplyHour(float hourOfDay, bool skyNight)
        {
            int want = _def != null && _def.LampsLitAt(hourOfDay, skyNight) ? 1 : 0;
            if (want != _shown)
            {
                _shown = want;
                for (int i = 0; i < _lit.Length; i++)
                    if (_lit[i] != null && _lit[i].activeSelf != (want == 1)) _lit[i].SetActive(want == 1);
            }
            return want == 1;
        }

        private void OnEnable()
        {
            _sinceCheck = 0f;
            Check();
        }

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
