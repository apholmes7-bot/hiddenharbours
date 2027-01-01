using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// The hulls driven by their sails right now, no screw turning: they leave a narrow, thin trail where a hull
    /// under motor leaves a broad churn. The boats' side says so, the water's side asks (rule 4). Drawn only.
    /// </summary>
    public static class HullsUnderSail
    {
        private static readonly HashSet<GameObject> s_Live = new HashSet<GameObject>();

        public static void Set(GameObject hull, bool sailing)
        {
            if (hull == null) return;
            if (sailing) s_Live.Add(hull);
            else s_Live.Remove(hull);
        }

        public static bool Contains(GameObject hull) => hull != null && s_Live.Contains(hull);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear() => s_Live.Clear();
    }
}
