using System;
using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>The rules of fishing under someone else's licence</b>, pure over facts the save already keeps
    /// (<see cref="UnderLicenceArrangementDef"/>). No field is added to the save: an arrangement stands when its
    /// boat is mended and its one-time pots flag is set, and a catch is the holder's when its species is the
    /// arrangement's and the shared licence wallet does not hold the arrangement's licence.
    ///
    /// <para>Every caller passes the acting player's facts in (the save, the wallet, the region the catch came
    /// from); nothing here selects a player. Licences and the session save are shared in co-op
    /// (<c>docs/design/one-player-assumptions.md</c>), so one arrangement serves the household.</para>
    /// </summary>
    public static class UnderLicence
    {
        /// <summary>Where the arrangements come from. Null (the default) loads the shipped ones from Resources
        /// once; a test hands in its own.</summary>
        public static Func<IReadOnlyList<UnderLicenceArrangementDef>> Source { get; set; }

        private static UnderLicenceArrangementDef[] _shipped;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Source = null;
            _shipped = null;
        }

        /// <summary>Every arrangement: the test source when set, else the shipped assets.</summary>
        public static IReadOnlyList<UnderLicenceArrangementDef> All()
        {
            if (Source != null) return Source() ?? Array.Empty<UnderLicenceArrangementDef>();
            return _shipped ??= Resources.LoadAll<UnderLicenceArrangementDef>(UnderLicenceArrangementDef.ResourcesFolder);
        }

        // ---- when it stands -----------------------------------------------------------------------

        /// <summary>True once the arrangement's boat is mended (the offer is open).</summary>
        public static bool BoatMended(UnderLicenceArrangementDef def, SaveData save)
            => def != null && save?.RepairedBoats != null && !string.IsNullOrEmpty(def.MendedBoatId)
               && save.RepairedBoats.Contains(def.MendedBoatId);

        /// <summary>True once the holder has handed the pots over (the one-time flag).</summary>
        public static bool PotsGiven(UnderLicenceArrangementDef def, SaveData save)
            => def != null && HasFlag(save, def.PotsGivenFlag);

        /// <summary>True when the holder would hand the pots over now: the boat mended, the pots not yet given.</summary>
        public static bool PotsDue(UnderLicenceArrangementDef def, SaveData save)
            => BoatMended(def, save) && !PotsGiven(def, save);

        /// <summary>The arrangement stands: the boat mended and the pots received.</summary>
        public static bool Stands(UnderLicenceArrangementDef def, SaveData save)
            => BoatMended(def, save) && PotsGiven(def, save);

        // ---- the haul -------------------------------------------------------------------------------

        /// <summary>
        /// True when a catch of <paramref name="speciesId"/>, gated by <paramref name="licenceId"/> and hauled
        /// in <paramref name="regionId"/>, is kept as the holder's catch rather than let go: some standing
        /// arrangement lands that species under that licence in that water.
        /// </summary>
        public static bool KeepsCatch(string speciesId, string licenceId, string regionId, SaveData save)
            => KeepsCatch(speciesId, licenceId, regionId, save, All());

        /// <summary><see cref="KeepsCatch(string,string,string,SaveData)"/> over explicit arrangements.</summary>
        public static bool KeepsCatch(string speciesId, string licenceId, string regionId, SaveData save,
                                      IReadOnlyList<UnderLicenceArrangementDef> arrangements)
        {
            if (string.IsNullOrEmpty(speciesId) || string.IsNullOrEmpty(licenceId) || string.IsNullOrEmpty(regionId)
                || arrangements == null) return false;
            for (int i = 0; i < arrangements.Count; i++)
            {
                UnderLicenceArrangementDef def = arrangements[i];
                if (def == null || def.LicenceId != licenceId || def.RegionId != regionId) continue;
                if (def.CoversSpecies(speciesId) && Stands(def, save)) return true;
            }
            return false;
        }

        // ---- whose catch it is ----------------------------------------------------------------------

        /// <summary>
        /// The arrangement whose holder owns a catch of <paramref name="speciesId"/>, or null when the catch
        /// is the player's own. It is the holder's when the species is the arrangement's and
        /// <paramref name="licences"/> does not hold the arrangement's licence (the player could not have
        /// kept it any other way). A null wallet means no live game (an EditMode rig, a bare scene): nothing
        /// is anyone else's, exactly as the catch gate asks the shipped catalog only in a live game.
        /// </summary>
        public static UnderLicenceArrangementDef HolderOf(string speciesId, ILicenseService licences)
            => HolderOf(speciesId, licences, All());

        /// <summary><see cref="HolderOf(string,ILicenseService)"/> over explicit arrangements.</summary>
        public static UnderLicenceArrangementDef HolderOf(string speciesId, ILicenseService licences,
                                                          IReadOnlyList<UnderLicenceArrangementDef> arrangements)
        {
            if (licences == null || string.IsNullOrEmpty(speciesId) || arrangements == null) return null;
            for (int i = 0; i < arrangements.Count; i++)
            {
                UnderLicenceArrangementDef def = arrangements[i];
                if (def == null || !def.CoversSpecies(speciesId)) continue;
                if (!licences.IsLicensed(def.LicenceId)) return def;
            }
            return null;
        }

        /// <summary>True when a catch of <paramref name="speciesId"/> is a holder's, not the player's: it may
        /// not be sold, eaten or given, only handed back to him.</summary>
        public static bool IsHoldersCatch(string speciesId, ILicenseService licences)
            => HolderOf(speciesId, licences) != null;

        // ---- the pots -------------------------------------------------------------------------------

        /// <summary>
        /// The holder hands the pots over, once: each entry joins the owned pot stock and the one-time flag is
        /// set (which persists the save). Returns how many entries were granted; 0 changes nothing (not due
        /// yet, already given, not the host, or no save). The host resolves it once for the household.
        /// </summary>
        public static int GivePots(UnderLicenceArrangementDef def, ISaveService save, bool host)
        {
            SaveData data = save?.Current;
            if (!host || data == null || !PotsDue(def, data) || def.Pots == null) return 0;
            int granted = 0;
            for (int i = 0; i < def.Pots.Length; i++)
                if (PotLocker.AddOwned(data, def.Pots[i].TrapDefId, def.Pots[i].Count) > 0) granted++;
            if (granted > 0) save.SetFlag(def.PotsGivenFlag, true);
            return granted;
        }

        private static bool HasFlag(SaveData save, string key)
        {
            if (save?.OnboardingFlags == null || string.IsNullOrEmpty(key)) return false;
            for (int i = 0; i < save.OnboardingFlags.Count; i++)
                if (save.OnboardingFlags[i].Key == key) return save.OnboardingFlags[i].Value;
            return false;
        }
    }
}
