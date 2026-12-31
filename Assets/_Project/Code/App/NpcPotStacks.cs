using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;

namespace HiddenHarbours.App
{
    /// <summary>
    /// <b>Her pots as stacks</b>: the stack on her deck and the stack on the wharf at her berth, drawn from her day
    /// (<see cref="NpcPotStackCounts"/>). On a closed day her pots stand on the wharf; on setting day she loads them
    /// as she casts off and the deck stack shrinks by one as each goes over the side. Each stack is one merged mesh,
    /// rebuilt only when its count changes. She also publishes what she carries (<see cref="IDeckLoad"/>) for the
    /// boat-load model to weigh. Nothing here is saved: every count is read off the clock.
    ///
    /// <para>The deck stack is bolted to a MESH hull as one fitting, packed by <see cref="DeckPotPacker"/> off her
    /// own deck and stowage and set from the stack nearest her hauler first. The wharf stack stands beside the top
    /// of her berth's ladder (the first point of her landing route), inland of it and along the wharf away from the
    /// way she walks ashore; a berth with no landing route has no wharf stack.</para>
    /// </summary>
    public sealed class NpcPotStacks
    {
        public const string DeckSlot = "NpcPotStack";

        private static PotStackDef _pot;
        private static bool _looked;

        private readonly NpcPotDayDef _def;
        private readonly MooredBoat _hull;
        private readonly PotStackDef _stack;
        private readonly DeckPotStowageDef _stowage;
        private readonly List<PotColumn> _columns;
        private readonly NpcDeckLoad _load;

        private GameObject _host;
        private IHullPropRenderer _deckRenderer;
        private int _deckShown = -1;
        private bool _deckFar;
        private Mesh _deckMesh;
        private HullPropMeshDef _deckDef;

        private GameObject _shore;
        private int _shoreShown = -1;
        private bool _shoreFar;
        private readonly List<Object> _shoreMade = new List<Object>();

        /// <summary>The pot stack def the runtime reads (Resources), or null when it is not baked.</summary>
        public static PotStackDef Pot
        {
            get
            {
                if (!_looked)
                {
                    _looked = true;
                    _pot = Resources.Load<PotStackDef>(PotStackDef.ResourcePath);
                    if (_pot != null && !_pot.HasMeshes()) _pot = null;
                }
                return _pot;
            }
        }

        /// <summary>When above zero, the screen scale the far switch reads instead of the camera's (plates, tests).</summary>
        public static float PixelsPerMetreOverride;

        public int AboardShown => Mathf.Max(0, _deckShown);
        /// <summary>True while the stacks are drawn as the far block.</summary>
        public bool ShowingFar => _deckFar;
        public int AshoreShown => Mathf.Max(0, _shoreShown);
        public int DeckCapacity => DeckPotPacker.Capacity(_columns);
        public GameObject ShoreStack => _shore;
        public IReadOnlyList<PotColumn> Columns => _columns;

        public NpcPotStacks(NpcPotDayDef def, MooredBoat hull)
        {
            _def = def;
            _hull = hull;
            _stack = Pot;
            BoatDeckDef deck = hull != null && hull.Visual != null ? hull.Visual.Deck : null;
            _stowage = _stack != null ? _stack.StowageFor(deck) : null;
            _columns = _stowage != null ? DeckPotPacker.Pack(deck, _stowage, _stack) : new List<PotColumn>();
            if (hull != null)
            {
                _load = hull.gameObject.AddComponent<NpcDeckLoad>();
                // One pot weighs what its trap does: the day's own TrapDef (the trap she sets) owns the mass.
                TrapDef trap = def != null ? def.Trap : null;
                _load.MassPerPotKg = trap != null ? trap.MassKg : 0f;
                _load.MassIsAssumption = trap == null || trap.MassIsAssumption;
                // Her load ledger weighs what she publishes, for the drawn sink: a stacked deck sits lower.
                DeckLoadAboardSource.Mount(hull.gameObject, hull.Owner != null ? hull.Owner.Boat : null);
            }
        }

        /// <summary>Draws both stacks at <paramref name="now"/>; <paramref name="potInHand"/> is the one she is working.</summary>
        public void Tick(NpcPotDay today, double now, bool potInHand)
        {
            int aboard = NpcPotStackCounts.Aboard(today, now);
            int ashore = NpcPotStackCounts.Ashore(today, now);
            if (_load != null) _load.PotsAboard = aboard + (potInHand ? 1 : 0);
            if (_stack == null) return;
            bool far = IsFar(_stack);
            ShowDeck(aboard, far);
            ShowShore(ashore, far);
        }

        public void Dispose()
        {
            DetachDeck();
            ClearShore();
            if (_load != null) Object.Destroy(_load);
        }

        // ---- the deck stack -----------------------------------------------------------------------------

        /// <summary>
        /// The far switch: true when the screen shows fewer pixels to the metre than
        /// <see cref="PotStackDef.FarBelowPixelsPerMetre"/>, read off the game camera (or
        /// <see cref="PixelsPerMetreOverride"/>). Far, a stack is the few-facet block; near, every lath.
        /// </summary>
        public static bool IsFar(PotStackDef pot)
        {
            if (pot == null || pot.FarTierMesh == null) return false;
            float ppm = PixelsPerMetreOverride;
            if (ppm <= 0f)
            {
                Camera cam = Camera.main;
                if (cam == null || !cam.orthographic || cam.orthographicSize <= 0f) return false;
                ppm = cam.pixelHeight / (2f * cam.orthographicSize);
            }
            return ppm < pot.FarBelowPixelsPerMetre;
        }

        private void ShowDeck(int aboard, bool far)
        {
            GameObject host = HostOf(_hull);
            bool lost = _deckRenderer != null && _deckRenderer is Object o && o == null;
            if (host == _host && !lost && aboard == _deckShown && far == _deckFar) return;
            IHullMeshPresentationService service = HullMeshPresentation.Service;
            bool keep = host == _host && !lost && _deckRenderer != null && aboard > 0;
            // A re-attach to the same slot reconfigures the one fitting. A detach first would leave the slot
            // object alive (Destroy waits for the frame's end) and the attach would configure the dying one.
            Mesh oldMesh = keep ? _deckMesh : null;
            HullPropMeshDef oldDef = keep ? _deckDef : null;
            if (!keep) DetachDeck();
            _deckShown = aboard;
            _deckFar = far;
            _host = host;
            if (host == null || service == null || aboard <= 0 || _columns.Count == 0) return;
            int[] tiers = DeckPotPacker.Fill(_columns, _stowage.HaulerLocalMeters, aboard);
            _deckMesh = far ? PotStackMeshBuilder.BuildFar(_stack, _columns, tiers, out _)
                            : PotStackMeshBuilder.BuildNear(_stack, _columns, tiers, wet: false, rigged: true, out _);
            _deckDef = PotStackMeshBuilder.CreateRuntimeDef(_stack.PotMesh, _deckMesh, "hullprop.npc_pot_stack");
            _deckRenderer = service.AttachProp(host, _deckDef, DeckSlot);
            if (_deckRenderer != null) _deckRenderer.Visible = true;
            if (oldMesh != null) Object.Destroy(oldMesh);
            if (oldDef != null) Object.Destroy(oldDef);
        }

        private void DetachDeck()
        {
            if (_deckRenderer != null && _host != null) HullMeshPresentation.Service?.DetachProp(_host, DeckSlot);
            _deckRenderer = null;
            if (_deckMesh != null) Object.Destroy(_deckMesh);
            if (_deckDef != null) Object.Destroy(_deckDef);
            _deckMesh = null;
            _deckDef = null;
            _deckShown = -1;
        }

        /// <summary>Her hull's mesh visual when she has one that can carry fittings, else null.</summary>
        public static GameObject HostOf(MooredBoat hull) => HostOf(hull != null ? hull.gameObject : null);

        /// <summary>The mesh visual of the boat at <paramref name="root"/> when it can carry fittings, else null.</summary>
        public static GameObject HostOf(GameObject root)
        {
            if (root == null) return null;
            IBoatHullPresenter p = BoatHullPresenterHost.Resolve(root);
            if (p == null || p.Visual == null || p.DeckOccupants == null || p.DeckOccupants.Capacity <= 0) return null;
            return p.Visual.gameObject;
        }

        // ---- the wharf stack ----------------------------------------------------------------------------

        private void ShowShore(int ashore, bool far)
        {
            if (ashore == _shoreShown && far == _shoreFar && (ashore <= 0 || _shore != null)) return;
            ClearShore();
            _shoreShown = ashore;
            _shoreFar = far;
            if (ashore <= 0 || !TryShorePlan(_def, _stack, ashore, out List<PotColumn> cols, out int[] tiers, out Vector2 at)) return;
            _shore = GroundBlock(_stack, cols, tiers, at, "NpcPotShoreStack_" + _def.Id, _shoreMade, out _, far);
        }

        private void ClearShore()
        {
            foreach (Object o in _shoreMade) if (o != null) Object.Destroy(o);
            _shoreMade.Clear();
            _shore = null;
            _shoreShown = -1;
        }

        /// <summary>
        /// Where <paramref name="count"/> pots stand on the wharf at her berth, read off her berth data alone: the
        /// top of the ladder (<see cref="NpcPotDayDef.LandingRoute"/>[0]), her berth (which beam the wharf is on) and
        /// her landing route's next point (which way she walks). Stacks of <see cref="PotStackDef.ShoreTiers"/> run
        /// along the wharf away from her walk, rows step inland, every pot's round ends to the camera. Columns are in
        /// metres from <paramref name="origin"/>. False when her berth has no landing route.
        /// </summary>
        public static bool TryShorePlan(NpcPotDayDef def, PotStackDef pot, int count, out List<PotColumn> columns,
                                        out int[] tiers, out Vector2 origin)
        {
            columns = new List<PotColumn>();
            tiers = System.Array.Empty<int>();
            origin = Vector2.zero;
            if (def == null || pot == null || count <= 0 || def.LandingRoute == null || def.LandingRoute.Length == 0
                || def.ShoreStack.NoStack) return false;

            // She lies alongside, so the wharf is on one beam: inland is the beam her first step off the ladder goes
            // toward. The stacks run fore and aft along the wharf the way she walks (her second leg when her first is
            // straight inland), stepped in from the edge. Square to the world, so the pots' round ends face the camera.
            Vector2 ladder = def.LandingRoute[0];
            Vector2 bow = NpcPotDay.Along(def.BerthHeadingDegrees);
            Vector2 starboard = NpcPotDay.Starboard(def.BerthHeadingDegrees);
            Vector2 step = def.LandingRoute.Length > 1 ? def.LandingRoute[1] - ladder : ladder - def.BerthPosition;
            float beam = Vector2.Dot(step, starboard);
            if (Mathf.Abs(beam) < 1e-3f) beam = Vector2.Dot(ladder - def.BerthPosition, starboard);
            Vector2 ay = Snap(beam >= 0f ? starboard : -starboard);
            Vector2 walk = step;
            if (Mathf.Abs(Vector2.Dot(walk, bow)) < 0.1f && def.LandingRoute.Length > 2)
                walk = def.LandingRoute[2] - def.LandingRoute[1];
            Vector2 ax = Snap(Vector2.Dot(walk, bow) >= 0f ? bow : -bow);
            Vector2 start = ladder + ax * pot.ShoreAlongMeters + ay * pot.ShoreInlandMeters;
            int perRow = Mathf.Max(1, pot.ShoreStacksPerRow);
            float rowGap = 0f;
            ShoreStackPlacement placed = def.ShoreStack;
            if (placed.Override && placed.RowRunsToward.sqrMagnitude > 0f && placed.RowsStepToward.sqrMagnitude > 0f)
            {
                // Placed by hand where the rule would stand them in the way (where the player comes ashore, say).
                ax = Snap(placed.RowRunsToward);
                ay = Snap(placed.RowsStepToward);
                start = ladder + placed.OffsetFromLadder;
                if (placed.StacksPerRow > 0) perRow = placed.StacksPerRow;
                rowGap = Mathf.Max(0f, placed.RowGapMeters);
            }

            origin = start;
            tiers = PlanBlock(pot, ax, ay, perRow, rowGap, count, columns);
            return true;
        }

        /// <summary>
        /// The layout of a ground block of <paramref name="count"/> pots: stacks of <see cref="PotStackDef.ShoreTiers"/>,
        /// <paramref name="perRow"/> to a row running toward <paramref name="ax"/>, rows stepping toward
        /// <paramref name="ay"/> with <paramref name="rowGap"/> metres between them, every pot's round ends to the camera.
        /// Columns are added to <paramref name="columns"/> in metres from the block's corner; returns each stack's tiers.
        /// </summary>
        public static int[] PlanBlock(PotStackDef pot, Vector2 ax, Vector2 ay, int perRow, float rowGap, int count,
                                      List<PotColumn> columns)
        {
            ax = Snap(ax);
            ay = Snap(ay);
            perRow = Mathf.Max(1, perRow);
            const float gap = PotStackDef.BlockCellGapMeters;
            Vector2 plan = new Vector2(pot.FootprintMeters.y, pot.FootprintMeters.x);   // length north-south: ends to camera
            float cellAlong = Mathf.Abs(ax.x) * plan.x + Mathf.Abs(ax.y) * plan.y + gap;
            float cellInland = Mathf.Abs(ay.x) * plan.x + Mathf.Abs(ay.y) * plan.y + gap;
            int perStack = Mathf.Max(1, pot.ShoreTiers);
            int stacks = count > 0 ? (count + perStack - 1) / perStack : 0;
            var tiers = new int[stacks];
            for (int s = 0; s < stacks; s++)
            {
                int row = s / perRow, col = s % perRow;
                Vector2 c = ax * ((col + 0.5f) * cellAlong) + ay * ((row + 0.5f) * cellInland + row * rowGap);
                columns.Add(new PotColumn
                {
                    BaseLocalMeters = new Vector3(c.x, c.y, 0f),
                    AlongHull = true,
                    MaxTiers = perStack,
                    Surface = DeckStackSurface.Deck,
                    HalfExtentsMeters = 0.5f * plan,
                });
                tiers[s] = Mathf.Min(perStack, count - s * perStack);
            }
            return tiers;
        }

        private static Vector2 Snap(Vector2 v) =>
            Mathf.Abs(v.x) >= Mathf.Abs(v.y) ? new Vector2(Mathf.Sign(v.x), 0f) : new Vector2(0f, Mathf.Sign(v.y));

        /// <summary>
        /// Stacks standing on the ground at <paramref name="at"/> (world metres), drawn by the facet renderer the
        /// wharf's vehicles use and sorted by the front of the block. Everything made goes into <paramref name="made"/>.
        /// </summary>
        public static GameObject GroundBlock(PotStackDef pot, List<PotColumn> cols, int[] tiers, Vector2 at, string name,
                                             List<Object> made, out PotStackMeshStats stats, bool far = false)
        {
            stats = default;
            IHullMeshPresentationService service = HullMeshPresentation.Service;
            if (service == null || pot == null) return null;
            Mesh mesh = far ? PotStackMeshBuilder.BuildFar(pot, cols, tiers, out stats)
                            : PotStackMeshBuilder.BuildNear(pot, cols, tiers, wet: false, rigged: true, out stats);
            HullPropMeshDef prop = PotStackMeshBuilder.CreateRuntimeDef(pot.PotMesh, mesh, "hullprop.pot_stack_ground");
            var def = ScriptableObject.CreateInstance<HullMeshDef>();
            def.hideFlags = HideFlags.DontSave;
            def.Id = "hullmesh.pot_stack_ground";
            def.Mesh = mesh;
            def.Ramps = prop.Ramps;
            def.LightN = prop.LightN;
            def.Gain = prop.Gain;
            def.Bias = prop.Bias;
            def.Bayer16 = prop.Bayer16;
            def.FlatTones = prop.FlatTones;
            def.Keyline = prop.Keyline;
            def.PxPerMetre = prop.PxPerMetre;
            def.ElevationDeg = prop.ElevationDeg;
            def.CellW = prop.CellW;
            def.CellH = prop.CellH;
            def.PivotPx = prop.PivotPx;
            var go = new GameObject(name);
            go.transform.position = new Vector3(at.x, at.y, 0f);
            made.Add(mesh);
            made.Add(prop);
            made.Add(def);
            made.Add(go);
            IHullMeshRenderer r = service.Install(go, def);
            if (r == null) return go;
            float front = float.MaxValue;
            foreach (PotColumn c in cols) front = Mathf.Min(front, at.y + c.BaseLocalMeters.y - c.HalfExtentsMeters.y);
            r.SetSorting(SortingLayer.NameToID("Default"), OrderAt(front));
            Vector2 middle = Vector2.zero;
            foreach (PotColumn c in cols) middle += (Vector2)c.BaseLocalMeters / cols.Count;
            r.StandsOn = at + middle;
            return go;
        }

        /// <summary>The decor band's order for something whose front stands at <paramref name="groundY"/>.</summary>
        public static int OrderAt(float groundY)
        {
            int order = Mathf.RoundToInt(SortingBands.DecorBase - groundY * SortingBands.OrdersPerMetre) - 1;
            return Mathf.Clamp(order, SortingBands.DecorFloor, SortingBands.DecorCeiling);
        }
    }
}
