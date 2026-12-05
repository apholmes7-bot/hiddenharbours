using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>Fishing under someone else's licence</b>: one limited licence's holder lets the player work a few of
    /// his pots in one water, keeps the catch as his own, and pays the player for it (owner ruling 2026-12-04:
    /// "Lobsters will be given to the old fisher on st peters who has a license but no longer fishes. You will
    /// return the catch to him and he pays you for the catch."). One asset per arrangement, a stable
    /// <c>arrangement.snake_case</c> id, under <c>Resources/Arrangements</c> (ADR 0003).
    ///
    /// <para><b>Nothing new is saved.</b> The arrangement stands when two facts the save already keeps are
    /// true: the boat named by <see cref="MendedBoatId"/> is in <c>SaveData.RepairedBoats</c>, and the
    /// one-time flag <see cref="PotsGivenFlag"/> is set in the save's flag list (the same list every one-time
    /// grant uses). Which catch is his is derived too: a catch of a species in <see cref="SpeciesIds"/>, held
    /// while the player does not hold <see cref="LicenceId"/>, can only have come from his pots
    /// (<see cref="UnderLicence"/>).</para>
    ///
    /// <para>Read by three modules through Core (rule 4): Fishing asks whether a haul in a region is kept,
    /// Economy refuses the holder's catch at every counter and pays the hand-over, World adds the holder's two
    /// conversation rows. The words are authored here as data in the holder's voice; no code writes them.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Economy/Under-Licence Arrangement",
                     fileName = "UnderLicenceArrangement")]
    public sealed class UnderLicenceArrangementDef : ScriptableObject
    {
        /// <summary>The Resources folder the shipped arrangements load from.</summary>
        public const string ResourcesFolder = "Arrangements";

        /// <summary>Filled in a hand-over row's paid lines: the coin he counted out.</summary>
        public const string PayoutToken = "{payout}";
        /// <summary>Filled in a hand-over row's paid lines: how many he took.</summary>
        public const string UnitsToken = "{units}";

        [Header("Identity")]
        [Tooltip("Stable, append-only id (arrangement.snake_case).")]
        public string Id;

        [Tooltip("The licence holder's NpcDef id (npc.snake_case). His conversation carries the rows.")]
        public string HolderNpcId;

        [Header("The licence and the water")]
        [Tooltip("The limited licence the catch is landed under (license.snake_case). The player does not hold " +
                 "it; while he does not, every catch of the species below is the holder's.")]
        public string LicenceId;

        [Tooltip("The species the arrangement covers (fish.snake_case). Each must be gated by the licence above.")]
        public string[] SpeciesIds = System.Array.Empty<string>();

        [Tooltip("The one water the arrangement covers (region.snake_case). Hauled anywhere else, the catch " +
                 "goes back with the player's no-licence line.")]
        public string RegionId;

        [Header("When it starts (facts the save already keeps)")]
        [Tooltip("The boat whose mending opens the offer (a BoatDef id in SaveData.RepairedBoats).")]
        public string MendedBoatId;

        [Tooltip("The one-time save flag set when the holder hands the pots over. Stable, append-only key.")]
        public string PotsGivenFlag;

        [Tooltip("The pots the holder hands over, once (TrapDef ids and counts). They join the owned pot stock.")]
        public PotStarterEntry[] Pots = System.Array.Empty<PotStarterEntry>();

        [Header("Pay (owner-tunable)")]
        [Range(0f, 1f)]
        [Tooltip("The player's share of the going price of each animal he hands over (the unglutted price of " +
                 "a fresh one, times its freshness). The holder keeps the rest. PLACEHOLDER 0.6: the design " +
                 "proposal has the holder take 40% (limited-licences-and-crewing.md 5.1).")]
        public float PlayerShareOfPrice = 0.6f;

        [Header("The pots row (shown once the boat is mended, until he takes them)")]
        [Tooltip("Stable option id (option.snake_case) the row reports.")]
        public string PotsOptionId;
        [Tooltip("What the player says.")]
        public string PotsRowLabel;
        [Tooltip("What the holder says as he hands the pots over.")]
        [TextArea] public string[] PotsGivenLines = System.Array.Empty<string>();

        [Header("The hand-over row (shown while the arrangement stands)")]
        [Tooltip("Stable option id (option.snake_case) the row reports.")]
        public string HandOverOptionId;
        [Tooltip("What the player says.")]
        public string HandOverRowLabel;
        [Tooltip("What the holder says when he takes the catch. {payout} and {units} are filled in.")]
        [TextArea] public string[] PaidLines = System.Array.Empty<string>();
        [Tooltip("What the holder says when the player carries none of his catch.")]
        [TextArea] public string[] NothingToHandLines = System.Array.Empty<string>();

        /// <summary>True when <paramref name="speciesId"/> is one of the arrangement's species.</summary>
        public bool CoversSpecies(string speciesId)
        {
            if (string.IsNullOrEmpty(speciesId) || SpeciesIds == null) return false;
            for (int i = 0; i < SpeciesIds.Length; i++)
                if (string.Equals(SpeciesIds[i], speciesId, System.StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>Null when the asset is usable, else the first thing wrong with it (content validation).</summary>
        public string ValidationError()
        {
            if (!HasPrefix(Id, "arrangement.")) return "Id must be arrangement.snake_case";
            if (!HasPrefix(HolderNpcId, "npc.")) return "HolderNpcId must be npc.snake_case";
            if (!HasPrefix(LicenceId, "license.")) return "LicenceId must be license.snake_case";
            if (!HasPrefix(RegionId, "region.")) return "RegionId must be region.snake_case";
            if (!HasPrefix(MendedBoatId, "boat.")) return "MendedBoatId must be boat.snake_case";
            if (string.IsNullOrWhiteSpace(PotsGivenFlag)) return "PotsGivenFlag is empty";
            if (SpeciesIds == null || SpeciesIds.Length == 0) return "no species";
            for (int i = 0; i < SpeciesIds.Length; i++)
                if (!HasPrefix(SpeciesIds[i], "fish.")) return "SpeciesIds[" + i + "] must be fish.snake_case";
            if (Pots == null || Pots.Length == 0) return "no pots to hand over";
            for (int i = 0; i < Pots.Length; i++)
                if (!HasPrefix(Pots[i].TrapDefId, "trap.") || Pots[i].Count <= 0) return "Pots[" + i + "] is not a trap and a count";
            if (PlayerShareOfPrice <= 0f || PlayerShareOfPrice > 1f) return "PlayerShareOfPrice must be in (0, 1]";
            if (!HasPrefix(PotsOptionId, "option.") || !HasPrefix(HandOverOptionId, "option.")) return "option ids must be option.snake_case";
            if (string.IsNullOrWhiteSpace(PotsRowLabel) || string.IsNullOrWhiteSpace(HandOverRowLabel)) return "a row has no label";
            if (Empty(PotsGivenLines) || Empty(PaidLines) || Empty(NothingToHandLines)) return "a row has no lines";
            return null;
        }

        private static bool HasPrefix(string id, string prefix)
            => !string.IsNullOrEmpty(id) && id.Length > prefix.Length && id.StartsWith(prefix, System.StringComparison.Ordinal);

        private static bool Empty(string[] lines)
        {
            if (lines == null || lines.Length == 0) return true;
            for (int i = 0; i < lines.Length; i++)
                if (!string.IsNullOrWhiteSpace(lines[i])) return false;
            return true;
        }
    }
}
