using System;
using System.Collections.Generic;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>One thing set down ashore, as saved</b> (save v35, ADR 0071): which one, in which region, where and
    /// which way it lies. One row per thing; no row means it stands where its scene placed it.
    ///
    /// <para>A container's catch is NOT here: it is kept once, by the container's own id
    /// (<see cref="StoredContainers"/>), wherever it stands. A can's litres have no other home, so they are.</para>
    /// </summary>
    [Serializable]
    public sealed class GroundItemDto
    {
        /// <summary>The region it was set down in.</summary>
        public string RegionId = "";

        /// <summary>The kind of thing (<see cref="ICarriable.DefId"/>).</summary>
        public string KindId = "";

        /// <summary>The placed thing's authored id.</summary>
        public string InstanceId = "";

        /// <summary>Where it lies, in that region's metres.</summary>
        public float X, Y;

        /// <summary>Which way it lies, compass degrees.</summary>
        public float Bearing;

        /// <summary>A fuel can's litres. 0 for anything that holds no fuel.</summary>
        public float Litres;
    }

    /// <summary>The rows for things set down ashore (v35, <see cref="SaveData.GroundItems"/>). Keeps no state of
    /// its own; null-safe. A thing is in one place: a hand or a deck wins over the ground.</summary>
    public static class GroundItemRows
    {
        /// <summary>The most rows a save keeps. A row names one thing a scene placed, and there are far fewer of
        /// those; past it a thing goes back to its scene spot on a load.</summary>
        public const int Capacity = 64;

        /// <summary>The row for <paramref name="instanceId"/>, or null.</summary>
        public static GroundItemDto Find(SaveData save, string instanceId)
        {
            int at = IndexOf(save, instanceId);
            return at < 0 ? null : save.GroundItems[at];
        }

        /// <summary>Write where a thing was set down, replacing its earlier row. False when it cannot be kept.</summary>
        public static bool Put(SaveData save, GroundItemDto row)
        {
            if (save == null || !Valid(row)) return false;
            save.GroundItems ??= new List<GroundItemDto>();
            int at = IndexOf(save, row.InstanceId);
            if (at >= 0) save.GroundItems[at] = row;
            else if (save.GroundItems.Count >= Capacity) return false;
            else save.GroundItems.Add(row);
            return true;
        }

        /// <summary>He has taken it up again.</summary>
        public static void Remove(SaveData save, string instanceId)
        {
            int at = IndexOf(save, instanceId);
            if (at >= 0) save.GroundItems.RemoveAt(at);
        }

        /// <summary>The load repair, asset-free and idempotent: a row that names nothing or no place, a second row
        /// for one thing, a thing that is in a hand or on a deck, and rows past the limit are dropped.</summary>
        public static void Heal(SaveData save)
        {
            if (save == null) return;
            save.GroundItems ??= new List<GroundItemDto>();
            var elsewhere = new HashSet<string>(StringComparer.Ordinal);
            if (save.HeldItems != null)
                foreach (HeldItemDto r in save.HeldItems)
                    if (!string.IsNullOrEmpty(r?.InstanceId)) elsewhere.Add(r.InstanceId);
            if (save.DeckItems != null)
                foreach (DeckItemDto r in save.DeckItems)
                    if (!string.IsNullOrEmpty(r?.InstanceId)) elsewhere.Add(r.InstanceId);
            save.GroundItems.RemoveAll(r => !Valid(r) || !elsewhere.Add(r.InstanceId));
            if (save.GroundItems.Count > Capacity)
                save.GroundItems.RemoveRange(Capacity, save.GroundItems.Count - Capacity);
        }

        private static int IndexOf(SaveData save, string instanceId)
        {
            if (save?.GroundItems == null || string.IsNullOrEmpty(instanceId)) return -1;
            for (int i = 0; i < save.GroundItems.Count; i++)
                if (string.Equals(save.GroundItems[i]?.InstanceId, instanceId, StringComparison.Ordinal)) return i;
            return -1;
        }

        private static bool Valid(GroundItemDto r) =>
            r != null && !string.IsNullOrEmpty(r.RegionId) && !string.IsNullOrEmpty(r.KindId) &&
            !string.IsNullOrEmpty(r.InstanceId) && Finite(r.X) && Finite(r.Y) && Finite(r.Bearing) && Finite(r.Litres);

        private static bool Finite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
    }
}
