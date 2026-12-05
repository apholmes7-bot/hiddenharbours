using System.Collections.Generic;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>One species the NPC fleet put ashore at one port on one day</b> (the S7 seam: NPC landings move the
    /// market). A plain value: the port's region scene name, the species and its market category, how many
    /// animals and how much weight. Nothing here is saved; every landing is recomputed from
    /// <c>(worldSeed, dayIndex)</c>.
    /// </summary>
    public readonly struct NpcFleetLanding
    {
        /// <summary>The port the catch went ashore at, as a region scene name ("NineMileCreek").</summary>
        public readonly string Port;
        public readonly string SpeciesId;
        public readonly FishCategory Category;
        public readonly int Count;
        public readonly float Kg;

        public NpcFleetLanding(string port, string speciesId, FishCategory category, int count, float kg)
        {
            Port = port;
            SpeciesId = speciesId;
            Category = category;
            Count = count;
            Kg = kg;
        }
    }

    /// <summary>
    /// <b>What the NPC fleet lands, day by day</b>. Published by the Fishing module (it owns the NPC pot days);
    /// read by the Economy module's market, which turns it into a price pressure. Neither module references
    /// the other's classes: this interface is the whole contract (rule 4).
    ///
    /// <para><b>Pure:</b> the same world seed and day give the same rows, in the same order; no hidden
    /// randomness, no saved state (rule 5). A day the publisher cannot compute (no environment yet) adds
    /// nothing.</para>
    ///
    /// FLAG lead-architect: new Core contract (NPC landings into the market, plan slice S7).
    /// </summary>
    public interface INpcFleetLandings
    {
        /// <summary>Appends every landing of <paramref name="dayIndex"/> (0-based day since new game, the
        /// clock's <see cref="IGameClock.DayIndex"/>) to <paramref name="into"/>. Never clears the list.</summary>
        void LandingsOn(int dayIndex, List<NpcFleetLanding> into);
    }

    /// <summary>The answer with no publisher: no boat lands anything, so no market moves.</summary>
    public sealed class EmptyNpcFleetLandings : INpcFleetLandings
    {
        public static readonly EmptyNpcFleetLandings Instance = new EmptyNpcFleetLandings();
        private EmptyNpcFleetLandings() { }
        public void LandingsOn(int dayIndex, List<NpcFleetLanding> into) { }
    }
}
