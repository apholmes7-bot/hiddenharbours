using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>The island goods table by id</b>: every <see cref="IslandGoodDef"/> under
    /// <c>Resources/IslandSupply/Goods/</c>, looked up by its stable id. How a load turns a saved good id back
    /// into the good (save v31, the goods on a pallet). Read lazily on the first ask and kept; a repeated id
    /// keeps the first asset found and is logged once.
    /// FLAG lead-architect: new Core helper (the goods table by id).
    /// </summary>
    public static class IslandGoodsCatalog
    {
        /// <summary>The Resources folder the goods live in (one asset per good).</summary>
        public const string ResourcesFolder = "IslandSupply/Goods";

        private static Dictionary<string, IslandGoodDef> _byId;

        /// <summary>The good with <paramref name="id"/>, or null when the table has none.</summary>
        public static IslandGoodDef Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (_byId == null) Build();
            return _byId.TryGetValue(id, out IslandGoodDef good) && good != null ? good : null;
        }

        /// <summary>Forget the table (tests; and on entering play mode with domain reload off).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset() => _byId = null;

        private static void Build()
        {
            _byId = new Dictionary<string, IslandGoodDef>(StringComparer.Ordinal);
            foreach (IslandGoodDef good in Resources.LoadAll<IslandGoodDef>(ResourcesFolder))
            {
                if (good == null || string.IsNullOrEmpty(good.Id)) continue;
                if (_byId.ContainsKey(good.Id))
                {
                    Debug.LogWarning($"[IslandGoodsCatalog] {good.Id} is in the goods table twice; the first is used.", good);
                    continue;
                }
                _byId.Add(good.Id, good);
            }
        }
    }
}
