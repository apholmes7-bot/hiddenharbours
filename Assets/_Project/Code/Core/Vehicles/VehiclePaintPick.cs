using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>Which paint a vehicle wears</b> — pure, deterministic, and never saved (rule 5).
    ///
    /// <para>The order of authority: a scheme NAMED on the placement wins; otherwise one of the model's
    /// <c>VehicleDef.PaintSchemes</c> is picked from <c>(worldSeed, stable key)</c>; with no schemes at all
    /// the vehicle wears her mesh def's own ramps (null). The key is the placement's own stable id when it
    /// has one, else <see cref="PlacementKey"/> (the model id and where she was placed), so two trucks of
    /// one model parked side by side usually differ, and the same truck is the same colour every load of
    /// the same world.</para>
    ///
    /// <para>No <see cref="Random"/>, no <c>GetHashCode</c> (which is not stable across runtimes): an
    /// explicit FNV-1a over the key's UTF-16 code units, mixed with the seed through the murmur3 finaliser.</para>
    /// </summary>
    public static class VehiclePaintPick
    {
        /// <summary>The scheme index for <paramref name="stableKey"/> in a list of <paramref name="count"/>,
        /// or -1 when there is nothing to pick from.</summary>
        public static int Index(int worldSeed, string stableKey, int count)
        {
            if (count <= 0) return -1;
            return (int)(Hash(worldSeed, stableKey) % (uint)count);
        }

        /// <summary>The scheme a vehicle wears: <paramref name="named"/> when set, else a deterministic pick
        /// from <paramref name="schemes"/>, else null (her own ramps).</summary>
        public static VehiclePaintSchemeDef Choose(VehiclePaintSchemeDef named,
                                                   IReadOnlyList<VehiclePaintSchemeDef> schemes,
                                                   int worldSeed, string stableKey)
        {
            if (named != null) return named;
            if (schemes == null) return null;
            int i = Index(worldSeed, stableKey, schemes.Count);
            return i < 0 ? null : schemes[i];
        }

        /// <summary>One vehicle of a model in <see cref="IndicesInRow"/>: her stable key, where she was placed,
        /// and her scheme index when it is already settled (named, or dressed earlier), else -1 (free).</summary>
        public struct RowPlacement
        {
            public string Key;
            public Vector2 At;
            public int FixedIndex;

            public RowPlacement(string key, Vector2 at, int fixedIndex = -1)
            {
                Key = key ?? "";
                At = at;
                FixedIndex = fixedIndex;
            }
        }

        /// <summary>
        /// <b>A row does not repeat its neighbour's colour</b> (owner 2026-12-05). The scheme index for every
        /// placement of ONE model in <paramref name="row"/>, pure and independent of the list's order.
        ///
        /// <para>Settled placements (<see cref="RowPlacement.FixedIndex"/> at least 0) keep their index. The
        /// free ones are settled one at a time in ordinal order of their key; each starts from its seeded
        /// pick (<see cref="Index"/>) and, while that equals the scheme of a placement within
        /// <paramref name="radius"/> that is already settled, steps to the next scheme in the list. It
        /// takes at most count - 1 steps, so with every scheme taken nearby it keeps its own pick. Two free
        /// placements with the same key (the same spot to the decimetre) are degenerate and keep list order.</para>
        /// </summary>
        public static int[] IndicesInRow(int worldSeed, IReadOnlyList<RowPlacement> row, int count, float radius)
        {
            int n = row == null ? 0 : row.Count;
            var result = new int[n];
            if (n == 0) return result;
            var settled = new bool[n];
            var free = new List<int>(n);
            for (int i = 0; i < n; i++)
            {
                if (row[i].FixedIndex >= 0) { result[i] = row[i].FixedIndex; settled[i] = true; }
                else { result[i] = Index(worldSeed, row[i].Key, count); free.Add(i); }
            }
            // Ordinal key order, list position only as the last tie-break (equal keys are one spot).
            free.Sort((a, b) =>
            {
                int c = string.CompareOrdinal(row[a].Key, row[b].Key);
                return c != 0 ? c : a.CompareTo(b);
            });

            float r2 = radius * radius;
            foreach (int i in free)
            {
                if (count > 1 && radius > 0f)
                {
                    int pick = result[i];
                    for (int step = 0; step < count - 1 && TakenNearby(pick); step++) pick = (pick + 1) % count;
                    if (!TakenNearby(pick)) result[i] = pick;
                }
                settled[i] = true;

                bool TakenNearby(int scheme)
                {
                    for (int j = 0; j < n; j++)
                        if (j != i && settled[j] && result[j] == scheme && (row[j].At - row[i].At).sqrMagnitude <= r2)
                            return true;
                    return false;
                }
            }
            return result;
        }

        /// <summary>
        /// The fallback stable key for a placement with no id of its own: the model id and the position she
        /// was placed at, to the decimetre. Placements are authored, so this is stable per scene; it is
        /// taken ONCE, when she is first dressed, so driving her somewhere does not repaint her.
        /// </summary>
        public static string PlacementKey(string vehicleId, Vector2 placedAt) =>
            (vehicleId ?? "") + "@" +
            Mathf.RoundToInt(placedAt.x * 10f).ToString(CultureInfo.InvariantCulture) + "," +
            Mathf.RoundToInt(placedAt.y * 10f).ToString(CultureInfo.InvariantCulture);

        /// <summary>FNV-1a (32-bit) over the key, then the seed folded in and finalised.</summary>
        public static uint Hash(int worldSeed, string stableKey)
        {
            unchecked
            {
                const uint offset = 2166136261u, prime = 16777619u;
                uint h = offset;
                string key = stableKey ?? "";
                for (int i = 0; i < key.Length; i++)
                {
                    h ^= key[i];
                    h *= prime;
                }
                h ^= (uint)worldSeed * 0x9E3779B9u;
                // murmur3 fmix32: every input bit reaches every output bit, so neighbouring keys spread.
                h ^= h >> 16; h *= 0x85EBCA6Bu;
                h ^= h >> 13; h *= 0xC2B2AE35u;
                h ^= h >> 16;
                return h;
            }
        }
    }
}
