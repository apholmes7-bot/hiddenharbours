using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>The parts of the tavern's band. The tin whistle (1) was dropped when the band became a four-piece and is
    /// back as its fifth player (2026-12-15); the upright bass (5) is heard in the music, never seen, and its number
    /// is not given to anything else.</summary>
    public enum BandInstrument
    {
        Fiddle = 0,
        TinWhistle = 1,
        Accordion = 2,
        Guitar = 3,
        Bodhran = 4,
    }

    /// <summary>
    /// <b>One part in the tavern band</b>, as data (ADR 0003): the instrument, the clip that plays it (a beat-locked
    /// loop of the tavern kit, with its own instrument pieces), and the player's spot. Who plays it is the routine
    /// block that names this asset; the band's whole line-up is <see cref="TavernBandDef.Players"/>.
    ///
    /// <para><b>A stand-in, said out loud.</b> Where the kit has no clip for the instrument the part names the
    /// nearest clip that exists (<see cref="StandIn"/>) and says what art it is waiting for
    /// (<see cref="MissingArt"/>). No art is made up here.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/World/NPC Band Part", fileName = "BandPart")]
    public sealed class NpcBandActivityDef : NpcBeatLoopActivityDef
    {
        [Tooltip("The instrument this part is. One part per instrument in a band.")]
        public BandInstrument Instrument;

        [Tooltip("True when StateKey is the nearest existing clip standing in for the instrument's own, which the " +
                 "kit does not have yet (its pieces are the stand-in's).")]
        public bool StandIn;

        [Tooltip("What art this part still waits for, in plain words. Empty when the clip and its pieces are the " +
                 "instrument's own.")]
        [TextArea] public string MissingArt = "";
    }
}
