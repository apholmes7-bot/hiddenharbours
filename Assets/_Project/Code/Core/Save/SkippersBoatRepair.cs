using System;
using System.Collections.Generic;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>Takes a skipper's boat off the player's list in a save that wrote her down as his.</b> Before the
    /// <see cref="ActiveBoatChanged.Passenger"/> mark, riding on one of these two boats recorded her like a boat he
    /// had taken the helm of. Done when a save is read, before anything uses it; no change of the save's version.
    ///
    /// <para><b>How she is told from a bought one.</b> Every sale in usable condition writes the hull into
    /// <see cref="SaveData.RepairedBoats"/>, and riding on her never did. A save from before version 2 had every
    /// boat on its list marked repaired, so it is left alone.</para>
    ///
    /// <para><b>Nothing of his is lost.</b> The catch in <see cref="SaveData.BoatHoldCatch"/> is his own hold
    /// whichever hull he uses. What is kept under her id goes over to his own boat; with no boat of his own, or
    /// where his boat has a row of her own already, it stays as it is until there is a place for it. The fuel in her
    /// tank always stays under her id: his boat may have no tank, and would pour it away. A second run finds nothing
    /// to do.</para>
    /// </summary>
    public static class SkippersBoatRepair
    {
        /// <summary>The only boats a passenger was carried on: the one that first brings him over, and the one he
        /// works a day on.</summary>
        private static readonly string[] Skippers =
            { "boat.cape_islander", "boat.lobster_inshore_hardtop_northumberland" };

        private const string Dory = "boat.dory";

        /// <summary>Mend <paramref name="save"/> in place. True if anything changed.</summary>
        public static bool Apply(SaveData save)
        {
            if (save == null) return false;
            bool changed = false;
            foreach (string hers in Skippers)
            {
                if (Contains(save.RepairedBoats, hers)) continue;       // bought
                if (save.OwnedBoats != null && save.OwnedBoats.RemoveAll(b => b == hers) > 0) changed = true;
            }
            foreach (string hers in Skippers)
            {
                if (Contains(save.RepairedBoats, hers)) continue;
                string his = HisOwn(save);
                if (save.ActiveHullId == hers)
                {
                    save.ActiveHullId = his;
                    changed = true;
                }
                if (his.Length > 0 && MoveRows(save, hers, his)) changed = true;
            }
            return changed;
        }

        /// <summary>The boat he uses if she is his, else the dory if he has her, else any he has, else none.</summary>
        private static string HisOwn(SaveData save)
        {
            if (!string.IsNullOrEmpty(save.ActiveHullId) && Contains(save.OwnedBoats, save.ActiveHullId)) return save.ActiveHullId;
            if (Contains(save.OwnedBoats, Dory)) return Dory;
            if (save.OwnedBoats != null)
                foreach (string b in save.OwnedBoats)
                    if (!string.IsNullOrEmpty(b)) return b;
            return "";
        }

        private static bool MoveRows(SaveData save, string hers, string his)
        {
            bool changed = false;
            // Things set down on her deck. Where they stand is fitted to his deck when they are stood there.
            if (save.DeckItems != null)
                foreach (DeckItemDto r in save.DeckItems)
                    if (r != null && r.DeckKey == hers) { r.DeckKey = his; changed = true; }

            // A pot that stands nowhere is in the locker, which is where a stack on her deck goes back to.
            if (save.PotStacks != null && save.PotStacks.RemoveAll(
                    r => r != null && r.SpotId == PlayerPotStacks.DeckSpotOf(hers)) > 0) changed = true;

            if (save.HullInstruments != null)
                for (int i = save.HullInstruments.Count - 1; i >= 0; i--)
                {
                    HullInstrument r = save.HullInstruments[i];
                    if (r.HullId != hers || InstrumentLocker.Owns(save, his, r.InstrumentId)) continue;
                    save.HullInstruments[i] = new HullInstrument(his, r.InstrumentId);
                    changed = true;
                }
            changed |= Rename(save.HullSounderPrefs, hers, his, r => r.HullId, (r, id) => { r.HullId = id; return r; });
            changed |= Rename(save.HullChartplotterPrefs, hers, his, r => r.HullId, (r, id) => { r.HullId = id; return r; });
            changed |= Rename(save.HullRadarPrefs, hers, his, r => r.HullId, (r, id) => { r.HullId = id; return r; });
            changed |= Rename(save.HullLoranWaypoints, hers, his, r => r?.HullId, (r, id) => { r.HullId = id; return r; });
            return changed;
        }

        /// <summary>Put her rows under his boat's id, unless his boat has rows of her own there: then hers stay.</summary>
        private static bool Rename<T>(List<T> rows, string hers, string his, Func<T, string> idOf, Func<T, string, T> with)
        {
            if (rows == null || !rows.Exists(r => idOf(r) == hers) || rows.Exists(r => idOf(r) == his)) return false;
            for (int i = 0; i < rows.Count; i++)
                if (idOf(rows[i]) == hers) rows[i] = with(rows[i], his);
            return true;
        }

        private static bool Contains(List<string> ids, string id) => ids != null && ids.Contains(id);
    }
}
