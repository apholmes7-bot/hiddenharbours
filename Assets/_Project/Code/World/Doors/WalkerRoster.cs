using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>The villagers walking in the loaded regions</b>, for anything that has to know who is near it without
    /// searching the scene: a door that opens as someone comes up to it (<see cref="DoorLeaf"/>). Each
    /// <see cref="VillagerRoutine"/> joins while it is enabled and leaves when it is disabled or destroyed.
    /// Presentation bookkeeping only: nothing saved, nothing decided here (rule 5); allocation-free once filled
    /// (rule 7).
    /// </summary>
    public static class WalkerRoster
    {
        private static readonly List<VillagerRoutine> s_walkers = new List<VillagerRoutine>(32);

        /// <summary>How many villagers are on the roster now (destroyed ones pruned first).</summary>
        public static int Count
        {
            get
            {
                for (int i = s_walkers.Count - 1; i >= 0; i--)
                    if (s_walkers[i] == null) s_walkers.RemoveAt(i);
                return s_walkers.Count;
            }
        }

        /// <summary>The i-th villager (0 &lt;= i &lt; <see cref="Count"/>).</summary>
        public static VillagerRoutine Get(int i) => s_walkers[i];

        /// <summary>A villager came into the world.</summary>
        public static void Join(VillagerRoutine walker)
        {
            if (walker != null && !s_walkers.Contains(walker)) s_walkers.Add(walker);
        }

        /// <summary>A villager went out of it.</summary>
        public static void Leave(VillagerRoutine walker) => s_walkers.Remove(walker);
    }
}
