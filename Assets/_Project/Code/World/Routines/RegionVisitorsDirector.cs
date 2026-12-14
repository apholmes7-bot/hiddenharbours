using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>Stands each visitor up in the region they visit</b> (owner ruling: villagers cross between regions). Self-
    /// installing like <see cref="StoreFrontsDirector"/>: after the first scene loads, and again whenever a region
    /// scene loads, it reads <see cref="RegionVisitorCatalog"/> and, for every listed routine and every region its
    /// days visit, finds the loaded station table that declares all the stations the person needs there and gives
    /// that scene ONE figure for them.
    ///
    /// <para><b>The same person, not a copy.</b> The figure is built from the routine's own <see cref="NpcDef"/>
    /// (its build, its dialogue, its met flag) on the components every placed villager carries: a sprite, the
    /// <see cref="IsoCharacterSprite"/> body (whose <see cref="Interactable"/> asks Core for her mesh figure), a
    /// dynamic Y-sort (Core <see cref="MoverSorting"/>), and a <see cref="VillagerRoutine"/> configured as a VISITOR
    /// of this region. No content asset is duplicated and no scene file changes.</para>
    ///
    /// <para><b>Never two copies.</b> The home figure and the visitor both ask the same pure resolver
    /// (<see cref="RoutineLegs"/>) where the person is and each is drawn only while the answer is its own region; in
    /// transit the answer is neither. So with both regions loaded additively at once, at most one is ever drawn.
    /// One figure per (scene, person): a scene that loads again is checked by name first (pooled for the scene's
    /// life; it goes when the scene unloads). It sits under one root of the visited scene, so the region's own
    /// on/off toggle switches it with everything else there.</para>
    ///
    /// <para>Cost: one sweep per scene load, never per frame (rule 7). Nothing is saved (rule 5).</para>
    /// </summary>
    public sealed class RegionVisitorsDirector : MonoBehaviour
    {
        /// <summary>The root, in each visited scene, that holds its visitors.</summary>
        public const string RootName = "[RegionVisitors]";

        /// <summary>A visitor's object name: this prefix and the person's NpcDef id.</summary>
        public const string VisitorPrefix = "Visitor ";

        private static RegionVisitorsDirector _instance;
        private RegionVisitorCatalog _catalog;
        private readonly List<string> _regions = new List<string>(2);
        private readonly List<string> _needed = new List<string>(8);
        private readonly List<RoutineStations> _tables = new List<RoutineStations>(4);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (_instance != null) return;
            var go = new GameObject("[RegionVisitorsDirector]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<RegionVisitorsDirector>();
        }

        private void OnEnable()
        {
            if (_instance == null) _instance = this;
            SceneManager.sceneLoaded += OnSceneLoaded;
            SeatAll();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (_instance == this) _instance = null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => SeatIn(scene);

        /// <summary>Stand up every visitor the loaded scenes can draw. Idempotent. Returns how many figures were
        /// made or found.</summary>
        public int SeatAll()
        {
            int seated = 0;
            for (int i = 0; i < SceneManager.sceneCount; i++) seated += SeatIn(SceneManager.GetSceneAt(i));
            return seated;
        }

        /// <summary>Stand up every visitor <paramref name="scene"/> can draw, over that scene's own station tables
        /// (the scene is the explicit input; nothing is looked up world-wide). Idempotent.</summary>
        public int SeatIn(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded) return 0;
            if (_catalog == null) _catalog = Resources.Load<RegionVisitorCatalog>(RegionVisitorCatalog.ResourcePath);
            if (_catalog == null || _catalog.Routines == null || _catalog.Routines.Length == 0) return 0;

            _tables.Clear();
            foreach (GameObject r in scene.GetRootGameObjects())
                _tables.AddRange(r.GetComponentsInChildren<RoutineStations>(true));
            if (_tables.Count == 0) return 0;
            int seated = 0;
            foreach (RoutineDef routine in _catalog.Routines)
            {
                if (routine == null || routine.Npc == null) continue;
                RoutineVisits.VisitedRegions(routine, _regions);
                foreach (string region in _regions)
                {
                    RoutineVisits.StationsIn(routine, region, _needed);
                    if (_needed.Count == 0) continue;
                    foreach (RoutineStations table in _tables)
                    {
                        if (table == null || !Declares(table, _needed)) continue;
                        if (Seat(routine, region, table) != null) seated++;
                        break;   // one table per region and scene is the region's own
                    }
                }
            }
            return seated;
        }

        static bool Declares(RoutineStations table, List<string> ids)
        {
            for (int i = 0; i < ids.Count; i++)
                if (!table.TryFind(ids[i], out _)) return false;
            return true;
        }

        /// <summary>
        /// The visitor for <paramref name="routine"/>'s person in <paramref name="regionId"/>, drawn over
        /// <paramref name="table"/> (and the lane network beside it) in the table's own scene: found if it is already
        /// there, made if not. Null when the scene has no lanes for the table.
        /// </summary>
        public static VillagerRoutine Seat(RoutineDef routine, string regionId, RoutineStations table)
        {
            if (routine == null || routine.Npc == null || table == null) return null;
            Scene scene = table.gameObject.scene;
            Transform root = RootIn(scene, table.transform.root.gameObject.activeSelf);
            string name = VisitorPrefix + routine.Npc.Id;
            Transform existing = root.Find(name);
            if (existing != null) return existing.GetComponent<VillagerRoutine>();

            RoutineLanes lanes = table.GetComponent<RoutineLanes>();
            if (lanes == null && table.transform.parent != null)
                lanes = table.transform.parent.GetComponentInChildren<RoutineLanes>(true);
            if (lanes == null)
            {
                Debug.LogWarning($"[RegionVisitorsDirector] {regionId}'s station table '{table.name}' has no lane " +
                                 $"network beside it; {routine.Npc.DisplayName} is not drawn there.", table);
                return null;
            }

            var go = new GameObject(name);
            go.SetActive(false);   // every component configured before any of them wakes
            go.transform.SetParent(root, false);

            var sprite = go.AddComponent<SpriteRenderer>();
            NpcDef npc = routine.Npc;
            float heading = 180f;
            if (npc.HasBakedBody)
            {
                var iso = go.AddComponent<IsoCharacterSprite>();
                iso.Configure(npc.Build.Visual);
                Sprite first = npc.Build.Visual.SpriteFor(CharacterGait.Idle, npc.Build.Visual.FacingRowFor(heading), 0);
                if (first != null) sprite.sprite = first;
            }
            var talk = go.AddComponent<Interactable>();
            talk.Configure(npc);
            MoverSorting.Service?.MakeMover(go);
            var villager = go.AddComponent<VillagerRoutine>();
            villager.ConfigureVisitor(routine, table, lanes, sprite, regionId);

            // Every interactor in the visited scene can talk to them (one per player there; none is singled out).
            foreach (GameObject r in scene.GetRootGameObjects())
                foreach (WorldInteractor interactor in r.GetComponentsInChildren<WorldInteractor>(true))
                    interactor.AddVisitor(talk);

            go.SetActive(true);
            return villager;
        }

        /// <summary>The scene's visitor root, made (and moved into the scene) on first use, switched on or off with
        /// the region it is made in.</summary>
        static Transform RootIn(Scene scene, bool active)
        {
            foreach (GameObject r in scene.GetRootGameObjects())
                if (r.name == RootName) return r.transform;
            var go = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(go, scene);
            go.SetActive(active);
            return go.transform;
        }
    }
}
