using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>A building's front door that opens</b> for the people who come to it: the player, and the villagers on
    /// their way in and out. It swings in as someone reaches the step, stays open while anyone is in the doorway or
    /// the leaf's sweep, and shuts a moment after the last one is clear (<see cref="DoorSwing"/>, by a
    /// <see cref="DoorLeafDef"/>'s numbers). It is the building's own door picture swung open, drawn over the shell
    /// one step above it from a strip of open pictures baked from the same rig (frame -1, the shut door, is the
    /// shell itself, so a shut door looks exactly as it did).
    ///
    /// <para><b>Who it opens for.</b> Villagers always (the keeper on her way home after closing too: their days
    /// are their own). The player from outside only while the building's hours let him in
    /// (<see cref="IDoorHours"/> beside it; none means always); from inside, always, so nobody is shut in. Anyone,
    /// let in or not, standing in the doorway or the sweep keeps it from shutting.</para>
    ///
    /// <para><b>The rest is the building's.</b> The leaf is drawn only while the shell is (the cutaway hides both
    /// the moment the player is in); what is lit through the open door (<see cref="_spill"/>) is switched on while
    /// the door is open enough, and its own hours (the tavern's lamps) decide whether that is ever seen. The edges
    /// are published as <see cref="DoorLeafSwung"/> for sound to hear later.</para>
    ///
    /// <para>Lives on the building root beside its <see cref="BuildingInterior"/>. Nothing is saved: where the door
    /// is follows from who is at it (rule 5). No allocation per frame once each villager has been seen (rule 7).</para>
    /// </summary>
    [RequireComponent(typeof(BuildingInterior))]
    public sealed class DoorLeaf : MonoBehaviour
    {
        /// <summary>How many sorting orders above the shell the leaf draws: just over the shell, under anyone
        /// standing in front of the building (they sort several orders above it by where they stand).</summary>
        public const int OrderAboveShell = 1;

        /// <summary>Below this approach speed, metres a second, someone is standing, not coming.</summary>
        private const float StandingSpeed = 0.05f;

        [SerializeField] private DoorLeafDef _def;
        [Tooltip("The building's stable content id, carried by the door's event (a tavern's tavern.snake_case).")]
        [SerializeField] private string _buildingId = "";
        [Tooltip("The renderer the open pictures are drawn on: a child at the building's own point.")]
        [SerializeField] private SpriteRenderer _leaf;
        [Tooltip("The building's shell. The leaf is drawn only while it is, one order above it.")]
        [SerializeField] private SpriteRenderer _shell;
        [Tooltip("The door swung open, least open first. The shut door is the shell's own picture.")]
        [SerializeField] private Sprite[] _frames = new Sprite[0];
        [Tooltip("What is lit through the open door: on while the door is open past the def's SpillFromOpen.")]
        [SerializeField] private GameObject _spill;

        private readonly DoorSwing _swing = new DoorSwing();
        private readonly Dictionary<VillagerRoutine, float> _lastDistance = new Dictionary<VillagerRoutine, float>(32);
        private float _occupantLastDistance = float.NaN;
        private BuildingInterior _building;
        private IDoorHours _hours;
        private MaterialPropertyBlock _block;

        /// <summary>The door's numbers.</summary>
        public DoorLeafDef Def => _def;

        /// <summary>The building's id the door's event carries.</summary>
        public string BuildingId => _buildingId;

        /// <summary>The swing, for tests and plates.</summary>
        public DoorSwing Swing => _swing;

        /// <summary>How open the door is, 0 shut to 1 open.</summary>
        public float Openness => _swing.Openness;

        /// <summary>The open picture drawn now, or -1 while the door shows shut.</summary>
        public int Frame { get; private set; } = -1;

        /// <summary>The renderer the open pictures are drawn on.</summary>
        public SpriteRenderer Leaf => _leaf;

        /// <summary>The open pictures, least open first.</summary>
        public IReadOnlyList<Sprite> Frames => _frames;

        /// <summary>What is lit through the open door.</summary>
        public GameObject Spill => _spill;

        /// <summary>For the building's prefab step and tests.</summary>
        public void Configure(DoorLeafDef def, string buildingId, SpriteRenderer leaf, SpriteRenderer shell,
                              Sprite[] frames, GameObject spill)
        {
            _def = def;
            _buildingId = buildingId ?? "";
            _leaf = leaf;
            _shell = shell;
            _frames = frames ?? new Sprite[0];
            _spill = spill;
        }

        private void Awake() => Bind();

        private void Bind()
        {
            if (_building == null) _building = GetComponent<BuildingInterior>();
            if (_hours == null) TryGetComponent(out _hours);
        }

        private void OnEnable()
        {
            _swing.Reset();
            _lastDistance.Clear();
            _occupantLastDistance = float.NaN;
            Show();
        }

        private void OnDisable()
        {
            _frontageBound = false;
            if (_canopy != null) _canopy.enabled = false;
            if (_fixture != null) _fixture.enabled = false;
            if (_swing.IsOpen) EventBus.Publish(new DoorLeafSwung(_buildingId, DoorPoint, false));
            _swing.Reset();
            Show();
        }

        // Late, so the leaf is drawn against this frame's reveal (the cutaway swaps the shell out in its Update).
        private void LateUpdate() => Tick(Time.deltaTime);

        /// <summary>The doorway's middle, in world space.</summary>
        public Vector2 DoorPoint => _building != null ? _building.DoorWorld : (Vector2)transform.position;

        /// <summary>
        /// Look at who is at the door, move it on by <paramref name="dt"/> seconds and draw it. Public so a test
        /// drives it without a frame loop. Returns the edge crossed.
        /// </summary>
        public DoorSwing.Edge Tick(float dt)
        {
            Bind();
            if (_def == null || _building == null) return DoorSwing.Edge.None;
            ShowFrontage();
            DoorCall call = Gather(dt);
            DoorSwing.Edge edge = _swing.Step(dt, call, _def);
            if (edge == DoorSwing.Edge.BeganOpening) EventBus.Publish(new DoorLeafSwung(_buildingId, DoorPoint, true));
            else if (edge == DoorSwing.Edge.Shut) EventBus.Publish(new DoorLeafSwung(_buildingId, DoorPoint, false));
            Show();
            return edge;
        }

        /// <summary>
        /// Who is at the door now: the building's occupant (the player) and every villager on the
        /// <see cref="WalkerRoster"/> who is here (not away in another region). <paramref name="dt"/> is the time
        /// since the last look, for the pace each is coming at.
        /// </summary>
        public DoorCall Gather(float dt)
        {
            Bind();
            DoorCall call = DoorCall.Nobody;
            if (_def == null || _building == null) return call;
            InteriorFootprint footprint = _building.Footprint;
            Vector2 door = footprint.WorldToModel(_building.DoorWorld);
            float outward = footprint.DoorSign >= 0f ? 1f : -1f;

            Transform occupant = _building.Occupant;
            if (occupant != null)
            {
                bool lets = _building.IsInside || _hours == null || _hours.LetsInFromOutside;
                Consider(footprint.WorldToModel(_building.FootingOf(occupant)), door, outward, lets, dt,
                         ref _occupantLastDistance, ref call);
            }
            else _occupantLastDistance = float.NaN;

            int n = WalkerRoster.Count;
            for (int i = 0; i < n; i++)
            {
                VillagerRoutine walker = WalkerRoster.Get(i);
                if (walker == null || walker.IsAway || !walker.gameObject.activeInHierarchy) continue;
                if (!_lastDistance.TryGetValue(walker, out float last)) last = float.NaN;
                Consider(footprint.WorldToModel(walker.transform.position), door, outward, true, dt, ref last, ref call);
                _lastDistance[walker] = last;
            }
            return call;
        }

        // One person, in the building's frame (metres): are they at the door, in its way, and how soon at the threshold?
        private void Consider(Vector2 model, Vector2 door, float outward, bool letIn, float dt, ref float lastDistance,
                              ref DoorCall call)
        {
            float along = (model.y - door.y) * outward;   // + out of the building, - into the room
            float across = Mathf.Abs(model.x - door.x);
            float distance = Mathf.Sqrt(along * along + across * across);
            float previous = lastDistance;
            lastDistance = distance;

            if (along <= _def.SweepOutMetres && along >= -_def.SweepInMetres && across <= _def.SweepAcrossMetres)
                call.InTheWay = true;

            if (!letIn || along > _def.ReachOutMetres || along < -_def.ReachInMetres || across > _def.ReachAcrossMetres)
                return;
            call.Wanted = true;
            if (float.IsNaN(previous) || !(dt > 0f)) return;
            float speed = (previous - distance) / dt;
            if (speed > StandingSpeed && distance > 0f)
                call.SoonestArrivalSeconds = Mathf.Min(call.SoonestArrivalSeconds, distance / speed);
        }

        private MeshRenderer _canopy, _fixture;
        private MaterialPropertyBlock _frontage;
        private Color _frontageTint;
        private bool _frontageBound;

        /// <summary>The overhang covers heads all the way out to the front of the doorway sweep.</summary>
        public static int CanopyOrder(float thresholdY, float sweepOut) =>
            Mathf.Min(SortingBands.DecorCeiling, EffectSorting.BandOrderAt(thresholdY - sweepOut) + 1);

        /// <summary>A standing detail is ranked at its own ground contact in the shell cell.</summary>
        public static int FixtureOrder(SpriteRenderer shell, RectInt area)
        {
            Sprite cell = shell.sprite;
            float foot = (area.yMin - cell.pivot.y) / cell.pixelsPerUnit;
            return EffectSorting.BandOrderAt(shell.transform.TransformPoint(0f, foot, 0f).y);
        }

        // Bind on the first tick after all OnEnable calls, so the shell has published its
        // light sheets regardless of component order. Reuse the same block for both crops.
        private void ShowFrontage()
        {
            if (!Application.isPlaying || _def == null || _shell == null || _shell.sprite == null) return;
            RectInt roof = _def.CanopyPixels, fixture = _def.FrontFixturePixels;
            if (_canopy == null && roof.width > 0 && roof.height > 0)
                _canopy = Detail("Door canopy", roof, CanopyOrder(DoorPoint.y, _def.SweepOutMetres));
            if (_fixture == null && fixture.width > 0 && fixture.height > 0)
                _fixture = Detail("Door fixture", fixture, FixtureOrder(_shell, fixture));
            if (_canopy == null && _fixture == null) return;

            bool outside = isActiveAndEnabled && _shell.enabled && !_shell.forceRenderingOff;
            if (_canopy != null) _canopy.enabled = outside;
            if (_fixture != null) _fixture.enabled = outside;
            if (!outside || (_frontageBound && _frontageTint == _shell.color)) return;

            _frontage ??= new MaterialPropertyBlock();
            _shell.GetPropertyBlock(_frontage);
            _frontage.SetTexture("_MainTex", _shell.sprite.texture);
            _frontageTint = _shell.color;
            _frontage.SetColor("_Color", _shell.sharedMaterial.GetColor("_Color") * _frontageTint);
            if (_canopy != null) _canopy.SetPropertyBlock(_frontage);
            if (_fixture != null) _fixture.SetPropertyBlock(_frontage);
            _frontageBound = true;
        }

        // One house sprite owns the lighting and casts the shadow. Redraw only the two
        // independently sorted quads, using the same cell coordinates on all four sheets.
        private MeshRenderer Detail(string label, RectInt area, int order)
        {
            var part = new GameObject(label) { layer = _shell.gameObject.layer };
            part.transform.SetParent(_shell.transform, false);
            Sprite cell = _shell.sprite;
            Vector2 origin = cell.rect.position;
            Vector2 scale = new Vector2(1f / cell.texture.width, 1f / cell.texture.height);
            var uv = new Vector2[4];
            var vertices = new Vector3[4];
            void Corner(int index, float x, float y)
            {
                var pixel = new Vector2(x, y);
                vertices[index] = (pixel - cell.pivot) / cell.pixelsPerUnit;
                uv[index] = Vector2.Scale(origin + pixel, scale);
            }
            Corner(0, area.xMin, area.yMin);
            Corner(1, area.xMin, area.yMax);
            Corner(2, area.xMax, area.yMax);
            Corner(3, area.xMax, area.yMin);
            part.AddComponent<MeshFilter>().sharedMesh = new Mesh
            {
                name = label, vertices = vertices, uv = uv, triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            var draw = part.AddComponent<MeshRenderer>();
            draw.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            draw.sharedMaterial = _shell.sharedMaterial;
            draw.sortingLayerID = _shell.sortingLayerID;
            draw.sortingOrder = order;
            return draw;
        }

        private void OnDestroy()
        {
            Release(_canopy);
            Release(_fixture);
        }

        private static void Release(MeshRenderer detail)
        {
            if (detail == null) return;
            Destroy(detail.GetComponent<MeshFilter>().sharedMesh);
            Destroy(detail.gameObject);
        }

        // Draw the state: the open picture over the shell, or nothing (the shell's own shut door); the light through it.
        private void Show()
        {
            int frame = _frames != null ? DoorSwing.FrameFor(_swing.Openness, _frames.Length) : -1;
            Frame = frame;
            if (_leaf != null)
            {
                bool drawn = frame >= 0 && _frames[frame] != null && _shell != null && _shell.enabled
                             && _shell.gameObject.activeInHierarchy;
                if (drawn && _leaf.sprite != _frames[frame]) _leaf.sprite = _frames[frame];
                if (_shell != null)
                {
                    if (_leaf.sortingLayerID != _shell.sortingLayerID) _leaf.sortingLayerID = _shell.sortingLayerID;
                    int order = _shell.sortingOrder + OrderAboveShell;
                    if (_leaf.sortingOrder != order) _leaf.sortingOrder = order;
                }
                if (_leaf.enabled != drawn)
                {
                    // The doorway's glow is flat bands, not a window pane's grain: this picture alone, by the def.
                    if (drawn && _def != null) GlowUnevenness.Apply(_leaf, _block ??= new MaterialPropertyBlock(), _def.GlowUnevenness);
                    _leaf.enabled = drawn;
                }
            }
            if (_spill != null)
            {
                bool lit = _def != null && _swing.Openness > 0f && _swing.Openness >= _def.SpillFromOpen;
                if (_spill.activeSelf != lit) _spill.SetActive(lit);
            }
        }
    }
}
