using System;
using System.Collections.Generic;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>One shore picking bed's outstanding picks, as saved</b> (save v30). One row per bed id, once per world
    /// (a bed is shared by every picker, so it is not keyed by player). A bed with no row is full.
    ///
    /// <para><b>Why it is saved.</b> Which shellfish he took, and when, is a player choice, so it cannot be
    /// recomputed from (world seed, game time) the way the tide is (rule 5). What IS recomputed is the regrowth:
    /// the bed's stock at any later time is a pure function of these pick times and that time, so nothing about
    /// stock, the tide or the weather is kept here.</para>
    ///
    /// <para><see cref="TakenAtSeconds"/> holds only the picks still regrowing when the row was written (never
    /// more than the bed holds). <see cref="LastPickSeconds"/> is the latest pick ever made, which the bed uses to
    /// refuse a clock that has gone backwards. <see cref="RegionId"/> is the shore the bed is on: beds are
    /// rebuilt lazily as their region loads, and the region is how a load tells a bed whose shore is simply not
    /// loaded yet (its row is kept) from a bed that no longer exists (its row is dropped once that shore has
    /// been loaded and does not list it).</para>
    /// </summary>
    [Serializable]
    public sealed class PickingBedRow
    {
        /// <summary>The bed's stable id (<c>pickingbed.*</c>).</summary>
        public string BedId = "";

        /// <summary>The region the bed is on (<c>region.*</c>).</summary>
        public string RegionId = "";

        /// <summary>The game times of the picks still regrowing, oldest first.</summary>
        public List<double> TakenAtSeconds = new List<double>();

        /// <summary>The game time of the latest pick ever made from this bed.</summary>
        public double LastPickSeconds;
    }

    /// <summary>
    /// <b>The picking-bed rows in the save</b> (v30, <see cref="SaveData.PickingBeds"/>). Static, stateless and
    /// null-safe; the load repair lives here so the writer and the load agree.
    /// </summary>
    public static class PickingBedRows
    {
        /// <summary>
        /// <b>The load repair</b>, asset-free and idempotent (called by <see cref="SaveMigration"/> at every
        /// load). A null row, a row with no bed id, a repeat of a bed id already seen (the first wins), or a
        /// non-finite last pick is dropped. A pick time that is not finite is dropped; a row left with no picks is
        /// dropped (that bed is full). Ids are never rewritten, finite values are never changed, and the remaining
        /// rows keep their order. The bed's capacity is content, so trimming to it, and ignoring a pick time later
        /// than the last pick, are the bed's own job when it takes the row back
        /// (<c>PickingBedSession.Restore</c>).
        /// </summary>
        public static void Heal(SaveData save)
        {
            if (save == null) return;
            save.PickingBeds ??= new List<PickingBedRow>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < save.PickingBeds.Count; i++)
            {
                PickingBedRow r = save.PickingBeds[i];
                if (r == null || string.IsNullOrEmpty(r.BedId) || !Finite(r.LastPickSeconds) || !seen.Add(r.BedId))
                {
                    save.PickingBeds.RemoveAt(i--);
                    continue;
                }
                r.RegionId ??= "";
                r.TakenAtSeconds = HealTakes(r.TakenAtSeconds);
                if (r.TakenAtSeconds.Count == 0) save.PickingBeds.RemoveAt(i--);
            }
        }

        /// <summary>The row for <paramref name="bedId"/>, or null.</summary>
        public static PickingBedRow Find(SaveData save, string bedId)
        {
            if (save?.PickingBeds == null || string.IsNullOrEmpty(bedId)) return null;
            for (int i = 0; i < save.PickingBeds.Count; i++)
                if (save.PickingBeds[i] != null && string.Equals(save.PickingBeds[i].BedId, bedId, StringComparison.Ordinal))
                    return save.PickingBeds[i];
            return null;
        }

        private static List<double> HealTakes(List<double> takes)
        {
            takes ??= new List<double>();
            takes.RemoveAll(t => !Finite(t));
            return takes;
        }

        private static bool Finite(double v) => !double.IsNaN(v) && !double.IsInfinity(v);
    }
}
