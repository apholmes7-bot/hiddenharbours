using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>The season driver for the pass-6 trees.</b> Once a day it asks the clock what day of the year it is and
    /// tells every <see cref="TreeStateRenderer"/> in the loaded scenes, each of which works out its own shape, ramp
    /// rows and turn from its species table and its own number (<see cref="TreeSeasonClock"/>). The sibling of
    /// <see cref="FoliageSnowBridge"/>, and built the same way:
    ///
    /// <list type="bullet">
    /// <item><b>Self-installing</b>: one hidden host before the first scene; nobody places anything.</item>
    /// <item><b>The slow tick, never per frame (rule 7)</b>: no Update. It applies on <see cref="DayStarted"/>,
    /// <see cref="SeasonChanged"/> and <see cref="GameLoaded"/> (a restore seeks the clock without replaying the
    /// day events), and to a single tree when it enables (a region scene loading in). Applying allocates
    /// nothing.</item>
    /// <item><b>Recomputed, never saved (rule 5)</b>: the inputs are the clock, the calendar length and the world
    /// seed, all through <see cref="GameServices"/> (rule 4). No clock (EditMode, an art scene) draws the middle of
    /// HighSummer, the look the trees are placed in.</item>
    /// <item><b>The plate hook</b>: <see cref="OverrideDay"/> pins a day of the year for a screenshot or a test
    /// without touching the clock or the save; <see cref="ClearOverride"/> hands the trees back to the calendar.</item>
    /// </list>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TreeSeasonBridge : MonoBehaviour
    {
        private static readonly List<TreeStateRenderer> s_trees = new List<TreeStateRenderer>();
        private static bool _installed;
        private static bool _listening;
        private static bool _overridden;
        private static double _overrideDay;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _listening = false;
            _overridden = false;
            _overrideDay = 0;
            s_trees.Clear();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            if (_installed) return;
            _installed = true;
            var host = new GameObject("TreeSeasonBridge") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
            host.AddComponent<TreeSeasonBridge>();
        }

        private void OnEnable()
        {
            Listen();
            ApplyAll();
        }

        private void OnDisable() => StopListening();

        internal static void Listen()
        {
            if (_listening) return;
            _listening = true;
            EventBus.Subscribe<DayStarted>(OnDayStarted);
            EventBus.Subscribe<SeasonChanged>(OnSeasonChanged);
            EventBus.Subscribe<GameLoaded>(OnGameLoaded);
        }

        internal static void StopListening()
        {
            if (!_listening) return;
            _listening = false;
            EventBus.Unsubscribe<DayStarted>(OnDayStarted);
            EventBus.Unsubscribe<SeasonChanged>(OnSeasonChanged);
            EventBus.Unsubscribe<GameLoaded>(OnGameLoaded);
        }

        private static void OnDayStarted(DayStarted _) => ApplyAll();
        private static void OnSeasonChanged(SeasonChanged _) => ApplyAll();
        private static void OnGameLoaded(GameLoaded _) => ApplyAll();

        /// <summary>A tree coming into a scene: drawn for today at once, then on every day after.</summary>
        public static void Register(TreeStateRenderer tree)
        {
            if (tree == null) return;
            if (!s_trees.Contains(tree)) s_trees.Add(tree);
            Apply(tree);
        }

        public static void Unregister(TreeStateRenderer tree) => s_trees.Remove(tree);

        /// <summary>How many trees are listening (for plates and tests).</summary>
        public static int Count => s_trees.Count;

        /// <summary>The calendar's days in a season, through Core.</summary>
        public static int DaysPerSeason => GameServices.DaysPerSeason;

        /// <summary>The world seed, through Core; 0 before the environment is up.</summary>
        public static int WorldSeed => GameServices.Environment != null ? GameServices.Environment.WorldSeed : 0;

        /// <summary>The day of the game's year the trees are drawn for right now.</summary>
        public static double CurrentDayOfYear()
        {
            int per = DaysPerSeason;
            if (_overridden) return _overrideDay;
            IGameClock clock = GameServices.Clock;
            if (clock != null) return TreeSeasonClock.DayOfYear(clock, per);
            return TreeSeasonClock.DayOfYear(Season.HighSummer, per / 2 + 1, 0.0, per);
        }

        public static void Apply(TreeStateRenderer tree)
        {
            if (tree == null) return;
            tree.Apply(WorldSeed, CurrentDayOfYear(), TreeSeasonClock.YearDays(DaysPerSeason));
        }

        /// <summary>Every listening tree, for the day the clock is on (or the pinned day).</summary>
        public static void ApplyAll()
        {
            PlantYear.Apply();
            double day = CurrentDayOfYear();
            int seed = WorldSeed, yearDays = TreeSeasonClock.YearDays(DaysPerSeason);
            for (int i = s_trees.Count - 1; i >= 0; i--)
            {
                TreeStateRenderer t = s_trees[i];
                if (t == null) { s_trees.RemoveAt(i); continue; }
                t.Apply(seed, day, yearDays);
            }
        }

        /// <summary>Pin a day of the game's year (0 = EarlySpring's first day) for a plate; applies now.</summary>
        public static void OverrideDay(double dayOfYear)
        {
            _overridden = true;
            _overrideDay = dayOfYear < 0 ? 0 : dayOfYear;
            ApplyAll();
        }

        public static void ClearOverride()
        {
            _overridden = false;
            ApplyAll();
        }

        public static bool IsOverridden => _overridden;
    }
}
