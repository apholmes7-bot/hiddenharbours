using System;
using System.Collections.Generic;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>One pair's standing, as saved</b> (save v29, relationships slice 2; owner 2026-12-04: "yes build
    /// relationships properly, save change is fine"). One row per pair the web holds: the two ids, in ordinal
    /// order, and the hidden strength. The stage is worked out from the strength and the config's edges at
    /// every read, never saved, so a retune of the edges moves every save with it.
    ///
    /// <para><b>Shared, not per player.</b> The player stands in the web under
    /// <see cref="RelationshipGraph.PlayerId"/> (one shared village and business in co-op), so these rows carry
    /// no player key. Nothing about the tide, the wind or the weather is kept (rule 5).</para>
    ///
    /// <para>Read and written through <see cref="RelationshipSaveRows"/>. Flat and JsonUtility-friendly.</para>
    /// </summary>
    [Serializable]
    public sealed class RelationshipPairDto
    {
        /// <summary>The first person's id (<c>npc.*</c> or <see cref="RelationshipGraph.PlayerId"/>), the one
        /// that sorts first by ordinal comparison.</summary>
        public string A = "";

        /// <summary>The second person's id, sorting after <see cref="A"/>.</summary>
        public string B = "";

        /// <summary>The pair's hidden strength. Never shown (owner ruling 2026-11-14). The graph clamps it to
        /// the config's bounds on restore; the load repair does not, so the save stays asset-free.</summary>
        public int Strength;
    }

    /// <summary>
    /// <b>The relationship rows in the save</b> (v29, <see cref="SaveData.RelationshipPairs"/>). Keeps no state of
    /// its own; static and null-safe (a null save reads as no rows and a write to it does nothing).
    /// </summary>
    public static class RelationshipSaveRows
    {
        /// <summary>The save's rows as pair states, in saved order. Rows with a missing or repeated id are
        /// skipped (the load repair drops them anyway).</summary>
        public static List<RelationshipPairState> Read(SaveData save)
        {
            var list = new List<RelationshipPairState>();
            if (save?.RelationshipPairs == null) return list;
            for (int i = 0; i < save.RelationshipPairs.Count; i++)
            {
                RelationshipPairDto r = save.RelationshipPairs[i];
                if (r == null || string.IsNullOrEmpty(r.A) || string.IsNullOrEmpty(r.B)
                    || string.Equals(r.A, r.B, StringComparison.Ordinal)) continue;
                list.Add(new RelationshipPairState(r.A, r.B, r.Strength));
            }
            return list;
        }

        /// <summary>Replace the save's rows with <paramref name="pairs"/> (the graph's snapshot, already in
        /// ordinal pair order). Once a day, on the slow tick; allocates.</summary>
        public static void Write(SaveData save, IReadOnlyList<RelationshipPairState> pairs)
        {
            if (save == null) return;
            save.RelationshipPairs ??= new List<RelationshipPairDto>();
            save.RelationshipPairs.Clear();
            if (pairs == null) return;
            for (int i = 0; i < pairs.Count; i++)
            {
                RelationshipPairState p = pairs[i];
                if (string.IsNullOrEmpty(p.A) || string.IsNullOrEmpty(p.B)) continue;
                save.RelationshipPairs.Add(new RelationshipPairDto { A = p.A, B = p.B, Strength = p.Strength });
            }
        }
    }
}
