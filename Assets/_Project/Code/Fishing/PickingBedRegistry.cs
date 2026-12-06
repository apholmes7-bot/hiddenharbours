using System;
using System.Collections.Generic;
using HiddenHarbours.Core;

namespace HiddenHarbours.Fishing
{
    /// <summary>
    /// The one <see cref="PickingBedSession"/> per bed for the whole world session, as the session's own
    /// contract asks ("keep one instance per bed shared by every picker ... including region exits").
    ///
    /// <para><b>Why static.</b> A bed's stock must outlive its host: St Peters unloads when he walks the bar
    /// to Nine Mile Creek, and a host rebuilt on the way back must find the beds as he left them. A host that
    /// owned its sessions would refill every bed on each return.</para>
    ///
    /// <para><b>What resets it.</b> Anything that means "a different world, or the same world from a
    /// different moment": a new environment service (a new game root), a different world seed, a changed day
    /// length, a clock that has gone backwards, or an explicit <see cref="Reset"/>. Reset beds are full.</para>
    ///
    /// <para><b>Saved (v30).</b> Pick history is a player choice, so it cannot be recomputed from (world seed,
    /// game time); it is kept in the save as one <see cref="PickingBedRow"/> per bed with outstanding picks
    /// (<see cref="SaveData.PickingBeds"/>). A load (<see cref="LoadFrom"/>) forgets the live beds and holds the
    /// saved rows; each bed takes its row back the first time it is asked for after the load, so a bed on a
    /// shore that is not loaded yet keeps its row until it is. The refill rules still win: if the first ask after
    /// the load is for a different world seed, every held row is dropped, and a row whose last pick is later than
    /// the game time of that first ask (a clock that has gone backwards) is dropped, so that bed is full. A bed
    /// with no row is full. A row naming a bed that no longer exists is dropped once a host for its shore has
    /// listed that shore's beds (<see cref="Declare"/>) without it. The write (<see cref="WriteTo"/>) is made on
    /// each pick and on the save's snapshot edge, so the blob is right even when the shore is not loaded at the
    /// moment of the save.</para>
    ///
    /// <para>Nothing here reads a frame clock or draws entropy; regrowth stays a pure function of the
    /// recorded pick times and the game time asked about (<see cref="PickingBedSession.RemainingAt"/>).</para>
    /// </summary>
    public static class PickingBedRegistry
    {
        private static readonly Dictionary<string, PickingBedSession> s_sessions = new(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> s_regionOf = new(StringComparer.Ordinal);
        private static IEnvironmentService s_environment;
        private static int s_worldSeed;
        private static double s_secondsPerDay;
        private static double s_latestSeconds = double.NegativeInfinity;

        // The save seam (v30): the rows held since the load, and the shores whose bed lists have been seen.
        private static readonly Dictionary<string, PickingBedRow> s_held = new(StringComparer.Ordinal);
        private static readonly Dictionary<string, HashSet<string>> s_declared = new(StringComparer.Ordinal);
        private static SaveData s_loadedFrom;
        private static int s_heldSeed;
        private static bool s_adopting;

        /// <summary>How many beds have a live session. For tests and diagnostics.</summary>
        public static int Count => s_sessions.Count;

        /// <summary>Goes up by one whenever the live beds are forgotten (a <see cref="Reset"/>, a load through
        /// <see cref="LoadFrom"/>, or a change of world), so a reader that cached what a bed looked like knows to
        /// ask again: the bed may now be full, or hold picks restored from a save.</summary>
        public static int Generation { get; private set; }

        /// <summary>How many saved rows are still waiting for their bed to be asked for. For tests.</summary>
        public static int HeldRows => s_held.Count;

        /// <summary>
        /// The session for <paramref name="bed"/>, created on first ask. Null when the bed is not valid
        /// content or there is no environment (no tide to gate on): callers treat that as "not pickable".
        /// <paramref name="nowSeconds"/> is the game time of the ask; a time earlier than any seen before
        /// means the world was reloaded, and every bed starts again full.
        /// </summary>
        public static PickingBedSession SessionFor(PickingBedDef bed, IEnvironmentService environment,
            double secondsPerDay, double nowSeconds)
        {
            if (bed == null || !bed.HasValidTuning || environment == null) return null;
            if (double.IsNaN(nowSeconds) || double.IsInfinity(nowSeconds)) return null;
            if (double.IsNaN(secondsPerDay) || double.IsInfinity(secondsPerDay) || secondsPerDay <= 0d) return null;

            if (!ReferenceEquals(environment, s_environment) || environment.WorldSeed != s_worldSeed
                || secondsPerDay != s_secondsPerDay || nowSeconds < s_latestSeconds)
            {
                // The first ask after a load takes the world as the save's: its rows stay held if the seed is
                // the one they were written under. Any other change of world refills everything.
                bool keepHeld = s_adopting && environment.WorldSeed == s_heldSeed;
                ForgetLiveBeds();
                if (!keepHeld) s_held.Clear();
                s_adopting = false;
                s_environment = environment;
                s_worldSeed = environment.WorldSeed;
                s_secondsPerDay = secondsPerDay;
            }
            if (nowSeconds > s_latestSeconds) s_latestSeconds = nowSeconds;

            if (!s_sessions.TryGetValue(bed.Id, out PickingBedSession session))
            {
                session = new PickingBedSession(bed, environment, secondsPerDay);
                if (s_held.TryGetValue(bed.Id, out PickingBedRow row))
                {
                    s_held.Remove(bed.Id);
                    // A row from later than now is a clock gone backwards: that bed is full.
                    if (nowSeconds >= row.LastPickSeconds) session.Restore(row.TakenAtSeconds, row.LastPickSeconds);
                }
                s_sessions.Add(bed.Id, session);
                s_regionOf[bed.Id] = bed.RegionId;
            }
            return session;
        }

        /// <summary>
        /// A host lists the beds of its shore. Once a shore has been listed, a saved row naming a bed on that
        /// shore that the list does not hold is a bed that no longer exists, and is dropped at the next load or
        /// write. Kept across loads (it says what content is present, not what the world holds).
        /// </summary>
        public static void Declare(IEnumerable<PickingBedDef> beds)
        {
            if (beds == null) return;
            foreach (PickingBedDef bed in beds)
            {
                if (bed == null || !bed.HasValidTuning) continue;
                if (!s_declared.TryGetValue(bed.RegionId, out HashSet<string> ids))
                    s_declared[bed.RegionId] = ids = new HashSet<string>(StringComparer.Ordinal);
                ids.Add(bed.Id);
            }
        }

        /// <summary>
        /// <b>The load.</b> Forget every live bed and hold <paramref name="save"/>'s rows for their beds to take
        /// back on their first ask. A null save is a plain <see cref="Reset"/> of the world (all beds full).
        /// </summary>
        public static void LoadFrom(SaveData save)
        {
            ForgetLiveBeds();
            s_held.Clear();
            s_adopting = false;
            s_loadedFrom = save;
            if (save == null) return;

            s_heldSeed = save.WorldSeed;
            s_adopting = true;
            if (save.PickingBeds != null)
                foreach (PickingBedRow row in save.PickingBeds)
                    if (row != null && !string.IsNullOrEmpty(row.BedId) && !s_held.ContainsKey(row.BedId))
                        s_held.Add(row.BedId, Copy(row));
            DropRowsForBedsThatAreGone();
        }

        /// <summary><see cref="LoadFrom"/>, unless the live beds already came from this very save blob (a host
        /// waking in a region loaded after the game was entered must not undo picks made since).</summary>
        public static void EnsureLoadedFrom(SaveData save)
        {
            if (save != null && !ReferenceEquals(save, s_loadedFrom)) LoadFrom(save);
        }

        /// <summary>
        /// <b>The write.</b> Replace <paramref name="save"/>'s rows with one per bed that has picks still
        /// regrowing at <paramref name="nowSeconds"/> (live beds), plus every held row whose bed has not been
        /// asked for since the load, unchanged. Rows are in bed id order, so the same world writes the same
        /// bytes. A save other than the one the live beds came from is loaded first (its own rows win).
        /// </summary>
        public static void WriteTo(SaveData save, double nowSeconds)
        {
            if (save == null) return;
            // With no load yet in this session the live beds are this save's, written into it as they are; a
            // save other than the one the live beds came from is loaded first (its own rows win).
            if (s_loadedFrom == null) s_loadedFrom = save;
            else EnsureLoadedFrom(save);
            DropRowsForBedsThatAreGone();

            var rows = new List<PickingBedRow>(s_sessions.Count + s_held.Count);
            foreach (KeyValuePair<string, PickingBedSession> pair in s_sessions)
            {
                PickingBedSession session = pair.Value;
                double at = double.IsNaN(nowSeconds) || double.IsInfinity(nowSeconds)
                    ? session.LastPickSeconds : Math.Max(nowSeconds, session.LastPickSeconds);
                PickingBedSnapshot snapshot = session.SnapshotAt(at);
                if (snapshot.TakenAtSeconds.Count == 0) continue;
                var taken = new List<double>(snapshot.TakenAtSeconds);
                s_regionOf.TryGetValue(pair.Key, out string region);
                rows.Add(new PickingBedRow
                {
                    BedId = pair.Key,
                    RegionId = region ?? "",
                    TakenAtSeconds = taken,
                    LastPickSeconds = snapshot.LastPickSeconds,
                });
            }
            foreach (PickingBedRow held in s_held.Values) rows.Add(Copy(held));
            rows.Sort((a, b) => string.CompareOrdinal(a.BedId, b.BedId));
            save.PickingBeds = rows;
        }

        /// <summary>Forget every bed (they are full again), every held row and every listed shore. Tests.</summary>
        public static void Reset()
        {
            ForgetLiveBeds();
            s_held.Clear();
            s_declared.Clear();
            s_loadedFrom = null;
            s_heldSeed = 0;
            s_adopting = false;
        }

        private static void ForgetLiveBeds()
        {
            s_sessions.Clear();
            Generation++;
            s_regionOf.Clear();
            s_environment = null;
            s_worldSeed = 0;
            s_secondsPerDay = 0d;
            s_latestSeconds = double.NegativeInfinity;
        }

        private static void DropRowsForBedsThatAreGone()
        {
            if (s_held.Count == 0 || s_declared.Count == 0) return;
            List<string> gone = null;
            foreach (PickingBedRow row in s_held.Values)
                if (!string.IsNullOrEmpty(row.RegionId) && s_declared.TryGetValue(row.RegionId, out HashSet<string> ids)
                    && !ids.Contains(row.BedId))
                    (gone ??= new List<string>()).Add(row.BedId);
            if (gone != null) foreach (string id in gone) s_held.Remove(id);
        }

        private static PickingBedRow Copy(PickingBedRow r) => new PickingBedRow
        {
            BedId = r.BedId,
            RegionId = r.RegionId ?? "",
            TakenAtSeconds = r.TakenAtSeconds != null ? new List<double>(r.TakenAtSeconds) : new List<double>(),
            LastPickSeconds = r.LastPickSeconds,
        };
    }
}
