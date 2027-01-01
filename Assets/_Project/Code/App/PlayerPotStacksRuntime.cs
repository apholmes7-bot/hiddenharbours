using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;

namespace HiddenHarbours.App
{
    /// <summary>
    /// <b>The player's own pot stacks, wired at run time</b>, from data alone (<see cref="PlayerPotStacksDef"/>):
    /// the session's stacks start from the authored starting state, every wharf spot listed for a loaded scene is
    /// made there (no scene object), every boat he can take the helm of whose deck has pot stowage gets its deck
    /// stack (<see cref="PlayerDeckPotStack"/>, weighed by her load ledger), and his hands learn to stack and take
    /// (<see cref="PotStackHands"/>). Each spot draws itself (<see cref="PlayerPotStackPresenter"/>).
    /// </summary>
    public static class PlayerPotStacksRuntime
    {
        /// <summary>False in fixtures that wire the stacks by hand.</summary>
        public static bool AutoBind { get; set; } = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            BoatHullSkinner.HullPresented -= Refit;
            BoatHullSkinner.HullPresented += Refit;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            if (!AutoBind) return;
            for (int i = 0; i < SceneManager.sceneCount; i++) OnSceneLoaded(SceneManager.GetSceneAt(i), LoadSceneMode.Additive);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!AutoBind) return;
            if (EnsureSession()) BindScene(scene, PlayerPotStacks.Def);
        }

        // A persistent fleet can restore its hull before the next sceneLoaded callback.
        // Both entry points need the same stack data, even without a rendered frame.
        private static bool EnsureSession()
        {
            if (NpcPotStacks.Pot == null) return false;
            if (PlayerPotStacks.Def != null) return true;
            var def = LoadDef();
            if (def == null) return false;
            Begin(def);
            return true;
        }

        public static PlayerPotStacksDef LoadDef() => Resources.Load<PlayerPotStacksDef>(PlayerPotStacksDef.ResourcePath);

        /// <summary>Start the session's stacks from <paramref name="def"/> and teach the hands the trap's picture.</summary>
        public static void Begin(PlayerPotStacksDef def)
        {
            if (NpcPotStacks.Pot != null) PlayerPotStacks.ShoreTiers = NpcPotStacks.Pot.ShoreTiers;   // from the pot data
            PlayerPotStacks.Begin(def);
            CarriedPotPictures.Dresser = DressCarried;
            CarriedPotPictures.Sprites = id =>
            {
                TrapDef trap = FindTrap(id);
                return trap != null ? (trap.TrapSprite != null ? trap.TrapSprite : trap.TrapSpriteWet) : null;
            };
        }

        /// <summary>Forget the session (fixtures): the next scene load or fleet refit begins again.</summary>
        public static void End()
        {
            CarriedPotPictures.Sprites = null;
            CarriedPotPictures.Dresser = null;
            PlayerPotStacks.End();
        }

        /// <summary>
        /// Dress a carried pot in the pot mesh the stacks draw (<see cref="PotStackDef.PotMesh"/>, the same build as
        /// every stacked pot): one picture with its length across his chest, one along his body. Only the stacks'
        /// own trap has that mesh; any other kind keeps its flat sprite.
        /// </summary>
        public static void DressCarried(CarriableTrap trap)
        {
            PotStackDef pot = NpcPotStacks.Pot;
            PlayerPotStacksDef def = PlayerPotStacks.Def;
            if (trap == null || def == null || pot == null || pot.PotMesh == null || trap.TrapDefId != pot.TrapDefId) return;
            var made = new List<Object>();
            GameObject across = OnePot(pot, alongBody: false, made, out IHullMeshRenderer acrossRenderer);
            GameObject along = OnePot(pot, alongBody: true, made, out IHullMeshRenderer alongRenderer);
            if (across == null || along == null)
            {
                foreach (Object o in made) if (o != null) Object.Destroy(o);
                return;
            }
            trap.AttachMesh(across, acrossRenderer, along, alongRenderer, made, def.CarryChestLiftMeters);
        }

        private static GameObject OnePot(PotStackDef pot, bool alongBody, List<Object> made, out IHullMeshRenderer renderer)
        {
            renderer = null;
            var cols = new List<PotColumn>();
            int[] tiers = NpcPotStacks.PlanBlock(pot, Vector2.right, Vector2.up, 1, 0f, 1, cols);
            if (cols.Count != 1) return null;
            PotColumn c = cols[0];
            c.BaseLocalMeters = Vector3.zero;   // the pot's foot on the carry pivot
            if (!alongBody)
            {
                c.AlongHull = false;
                c.HalfExtentsMeters = new Vector2(c.HalfExtentsMeters.y, c.HalfExtentsMeters.x);
            }
            cols[0] = c;
            GameObject go = NpcPotStacks.GroundBlock(pot, cols, tiers, Vector2.zero,
                                                     alongBody ? "CarriedPotAlong" : "CarriedPotAcross", made, out _);
            if (go != null) renderer = go.GetComponent<IHullMeshRenderer>();
            if (renderer != null) renderer.StandsOn = null;   // it is carried, it stands nowhere
            return go;
        }

        /// <summary>The trap with this id from the scene's trap registry, or null.</summary>
        public static TrapDef FindTrap(string id)
        {
            var service = Object.FindFirstObjectByType<PlacedTrapService>();
            return service != null ? service.TrapById(id) : null;
        }

        public static void BindScene(Scene scene, PlayerPotStacksDef def)
        {
            if (def == null || !scene.IsValid()) return;
            PotStackDef pot = NpcPotStacks.Pot;
            if (def.WharfSpots != null)
                foreach (WharfPotStackSpotEntry e in def.WharfSpots)
                    if (e.SceneName == scene.name && PotStackSpots.ById(e.SpotId) == null) SpawnWharf(e, pot, scene);
            TrapDef trap = FindTrap(def.TrapDefId);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (BoatController boat in root.GetComponentsInChildren<BoatController>(true))
                {
                    BindDeck(boat, pot, trap, def);
                }
                foreach (CarryHands hands in root.GetComponentsInChildren<CarryHands>(true)) EnsureHands(hands);
            }
            // Whoever carries outlives his first region, and is in none of the scene's roots by the time it has loaded.
            foreach (IHandFigure body in HandActs.Everyone) EnsureHands(body.Hands as CarryHands);
        }

        private static void Refit(BoatController boat)
        {
            // A purchase made on foot does not publish ActiveBoatChanged. A persistent boat
            // also outlives its first region, so a scene-load scan alone misses both cases.
            if (!AutoBind || boat.GetComponent<OwnedFleet>() == null || !EnsureSession()) return;
            var def = PlayerPotStacks.Def;
            BindDeck(boat, NpcPotStacks.Pot, FindTrap(def.TrapDefId), def);
        }

        private static void BindDeck(BoatController boat, PotStackDef pot, TrapDef trap, PlayerPotStacksDef def)
        {
            var hull = boat.Hull;
            var deck = hull != null && hull.Visual != null ? hull.Visual.Deck : null;
            var stack = boat.GetComponent<PlayerDeckPotStack>();
            if (deck == null || pot == null || pot.StowageFor(deck) == null)
            {
                if (stack == null) return;
                // Unregister and clear the live load, retaining the previous hull's saved row.
                stack.enabled = false;
                var view = boat.GetComponent<PlayerPotStackPresenter>();
                if (view != null) view.enabled = false;
                return;
            }
            MountDeck(boat.gameObject, deck, hull, pot, trap, def);
        }

        /// <summary>The deck spot id for a hull: one stack per boat.</summary>
        public static string DeckSpotId(PlayerPotStacksDef def, BoatHullDef hull)
            => PlayerPotStacks.DeckSpotOf(def != null ? def : PlayerPotStacks.Def, hull != null ? hull.Id : "");

        public static PlayerDeckPotStack MountDeck(GameObject root, BoatDeckDef deck, BoatHullDef hull, PotStackDef pot,
                                                   TrapDef trap, PlayerPotStacksDef def)
        {
            if (root == null) return null;
            var stack = root.GetComponent<PlayerDeckPotStack>();
            if (stack == null) stack = root.AddComponent<PlayerDeckPotStack>();
            if (trap == null) Debug.LogWarning($"[pot-stacks] {DeckSpotId(def, hull)}: no trap {def?.TrapDefId} registered; the stack weighs nothing");
            stack.Configure(DeckSpotId(def, hull), deck, hull, pot, trap != null ? trap.MassKg : 0f,
                            trap == null || trap.MassIsAssumption, def != null ? def.DeckReachMeters : 0f);
            stack.enabled = true;
            var view = root.GetComponent<PlayerPotStackPresenter>();
            if (view == null) view = root.AddComponent<PlayerPotStackPresenter>();
            view.enabled = true;
            view.ShowDeck(stack, pot);
            return stack;
        }

        public static WharfPotStackSpot SpawnWharf(WharfPotStackSpotEntry entry, PotStackDef pot, Scene scene)
        {
            var go = new GameObject("PlayerPotStackSpot_" + entry.SpotId);
            if (scene.IsValid() && scene.isLoaded) SceneManager.MoveGameObjectToScene(go, scene);
            var spot = go.AddComponent<WharfPotStackSpot>();
            spot.Configure(entry, pot);
            var view = go.AddComponent<PlayerPotStackPresenter>();
            view.ShowWharf(spot, pot);
            return spot;
        }

        public static PotStackHands EnsureHands(CarryHands hands)
        {
            if (hands == null) return null;
            var h = hands.GetComponent<PotStackHands>();
            return h != null ? h : hands.gameObject.AddComponent<PotStackHands>();
        }
    }

    /// <summary>
    /// Draws one of the player's stack spots from the ledger: his deck stack as one fitting on the boat's mesh
    /// visual (packed off her deck like another fisher's), or a wharf block on the ground. Rebuilt only when the
    /// spot's count (or the near/far switch) changes.
    /// </summary>
    public sealed class PlayerPotStackPresenter : MonoBehaviour
    {
        public const string DeckSlot = "PlayerPotStack";

        private PlayerDeckPotStack _deck;
        private WharfPotStackSpot _wharf;
        private PotStackDef _pot;
        private int _shown = -1;
        private bool _far;

        private GameObject _host;
        private IHullPropRenderer _deckRenderer;
        private Mesh _deckMesh;
        private HullPropMeshDef _deckDef;
        private readonly List<Object> _made = new List<Object>();

        public int Shown => Mathf.Max(0, _shown);
        public GameObject WharfBlock { get; private set; }

        public void ShowDeck(PlayerDeckPotStack deck, PotStackDef pot)
        {
            _deck = deck;
            _wharf = null;
            _pot = pot;
            Redraw(force: true);
        }

        public void ShowWharf(WharfPotStackSpot wharf, PotStackDef pot)
        {
            _wharf = wharf;
            _deck = null;
            _pot = pot;
            Redraw();
        }

        private void OnEnable() => PlayerPotStacks.Changed += Redraw;

        private void OnDisable()
        {
            PlayerPotStacks.Changed -= Redraw;
            Clear();
        }

        private void LateUpdate()
        {
            if (_pot == null) return;
            bool far = NpcPotStacks.IsFar(_pot);
            bool lost = _deck != null && (_host != NpcPotStacks.HostOf(_deck.gameObject)
                                          || (_deckRenderer is Object o && o == null && _shown > 0));
            if (far != _far || lost) Redraw(force: true);
        }

        public void Redraw() => Redraw(force: false);

        private void Redraw(bool force)
        {
            if (this == null || _pot == null) return;
            IPotStackSpot spot = (IPotStackSpot)_deck ?? _wharf;
            if (spot == null) return;
            int count = Mathf.Min(PlayerPotStacks.State.CountAt(spot.SpotId), spot.Capacity);
            bool far = NpcPotStacks.IsFar(_pot);
            if (!force && count == _shown && far == _far) return;
            _far = far;
            if (_deck != null) DrawDeck(count, far);
            else DrawWharf(count, far);
        }

        private void DrawDeck(int count, bool far)
        {
            GameObject host = NpcPotStacks.HostOf(_deck.gameObject);
            IHullMeshPresentationService service = HullMeshPresentation.Service;
            bool keep = host == _host && _deckRenderer != null && !(_deckRenderer is Object o && o == null) && count > 0;
            Mesh oldMesh = keep ? _deckMesh : null;
            HullPropMeshDef oldDef = keep ? _deckDef : null;
            if (!keep) DetachDeck();
            _shown = count;
            _host = host;
            if (host == null || service == null || count <= 0 || _deck.Columns.Count == 0) return;
            int[] tiers = DeckPotPacker.Fill(_deck.Columns, _deck.Stowage.HaulerLocalMeters, count);
            _deckMesh = far ? PotStackMeshBuilder.BuildFar(_pot, _deck.Columns, tiers, out _)
                            : PotStackMeshBuilder.BuildNear(_pot, _deck.Columns, tiers, wet: false, rigged: true, out _);
            _deckDef = PotStackMeshBuilder.CreateRuntimeDef(_pot.PotMesh, _deckMesh, "hullprop.player_pot_stack");
            _deckRenderer = service.AttachProp(host, _deckDef, DeckSlot);
            if (_deckRenderer != null) _deckRenderer.Visible = true;
            if (oldMesh != null) Destroy(oldMesh);
            if (oldDef != null) Destroy(oldDef);
        }

        private void DetachDeck()
        {
            if (_deckRenderer != null && _host != null) HullMeshPresentation.Service?.DetachProp(_host, DeckSlot);
            _deckRenderer = null;
            if (_deckMesh != null) Destroy(_deckMesh);
            if (_deckDef != null) Destroy(_deckDef);
            _deckMesh = null;
            _deckDef = null;
        }

        private void DrawWharf(int count, bool far)
        {
            ClearWharf();
            _shown = count;
            if (count <= 0) return;
            WharfPotStackSpotEntry e = _wharf.Entry;
            var cols = new List<PotColumn>();
            int[] tiers = NpcPotStacks.PlanBlock(_pot, e.RowRunsToward, e.RowsStepToward, e.StacksPerRow, 0f, count, cols);
            WharfBlock = NpcPotStacks.GroundBlock(_pot, cols, tiers, e.Corner, "PlayerPotWharfStack_" + e.SpotId, _made, out _, far);
        }

        private void ClearWharf()
        {
            foreach (Object o in _made) if (o != null) Destroy(o);
            _made.Clear();
            WharfBlock = null;
        }

        private void Clear()
        {
            DetachDeck();
            ClearWharf();
            _shown = -1;
        }
    }
}
