using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// Scene geometry shared like HullPresences. Each on-foot controller owns its registration
    /// from enable to disable, including while standing still. Boarding removes only that walker.
    /// </summary>
    public static class OnFootPresences
    {
        private static readonly List<Transform> Walkers = new();

        public static IReadOnlyList<Transform> Active => Walkers;

        public static void Register(Transform walker)
        {
            if (walker != null && !Walkers.Contains(walker)) Walkers.Add(walker);
        }

        public static void Unregister(Transform walker) => Walkers.Remove(walker);
    }
}
