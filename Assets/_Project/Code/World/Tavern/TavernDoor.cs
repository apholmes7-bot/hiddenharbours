using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>The tavern's door, shut outside its hours.</b> A collider the size of the doorway gap
    /// (<see cref="InteriorFootprint.DoorwayPlugQuad"/>) is switched on while the tavern is closed, so nobody
    /// walks in at nine in the morning or one at night, and off again at opening. It is never switched on
    /// round someone already inside: whoever is in at closing can still walk out.
    ///
    /// <para>Lives on the tavern prefab beside its <see cref="BuildingInterior"/>, so it moves with the
    /// building. Looks at the clock every <see cref="TavernDef.CheckRealSeconds"/>; nothing is saved
    /// (rule 5).</para>
    /// </summary>
    [RequireComponent(typeof(BuildingInterior))]
    public sealed class TavernDoor : MonoBehaviour, IDoorHours
    {
        /// <summary>The name of the child that carries the doorway collider.</summary>
        public const string PlugChildName = "DoorClosed";

        [SerializeField] private TavernDef _def;

        private BuildingInterior _building;
        private PolygonCollider2D _plug;
        private float _sinceCheck;

        /// <summary>The tavern this door belongs to.</summary>
        public TavernDef Def => _def;

        /// <summary>True while the door is shut (the doorway collider is on).</summary>
        public bool IsShut => _plug != null && _plug.enabled;

        private bool _closedHours;

        /// <summary>The tavern's hours, for its door leaf (<see cref="DoorLeaf"/>): the player outside is let in
        /// only while it is open, as of the last look at the clock.</summary>
        public bool LetsInFromOutside => !_closedHours;

        /// <summary>Points this door at its tavern. For the prefab builder and tests.</summary>
        public void Configure(TavernDef def) => _def = def;

        private void Awake() => EnsurePlug();

        private void EnsurePlug()
        {
            if (_plug != null) return;
            _building = GetComponent<BuildingInterior>();
            Transform child = transform.Find(PlugChildName);
            if (child == null)
            {
                child = new GameObject(PlugChildName).transform;
                child.SetParent(transform, false);
            }
            _plug = child.GetComponent<PolygonCollider2D>();
            if (_plug == null) _plug = child.gameObject.AddComponent<PolygonCollider2D>();
            InteriorFootprint footprint = _building.Footprint;
            Vector2[] quad = footprint.DoorwayPlugQuad(_building.WallThicknessMetres, _building.DoorwayWidthMetres);
            Vector2 origin = transform.position;
            var local = new Vector2[quad.Length];
            for (int i = 0; i < quad.Length; i++) local[i] = quad[i] - origin;
            _plug.pathCount = 1;
            _plug.SetPath(0, local);
            _plug.enabled = false;
        }

        /// <summary>Shuts or opens the door for <paramref name="hourOfDay"/>, never shutting it on someone
        /// inside. Returns whether it is shut. Public so a test drives it without a clock.</summary>
        public bool ApplyHour(float hourOfDay)
        {
            EnsurePlug();
            bool closed = _def != null && !_def.IsOpenAt(hourOfDay);
            _closedHours = closed;
            bool shut = closed && !_building.IsInside;
            if (_plug.enabled != shut) _plug.enabled = shut;
            return shut;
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
            if (clock != null) ApplyHour(clock.HourOfDay);
        }
    }
}
