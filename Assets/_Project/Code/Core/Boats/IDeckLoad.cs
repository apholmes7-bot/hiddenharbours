namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>What a boat is carrying on deck</b>, published for whoever weighs her (a boat-load model reads it to set
    /// how low she sits). Put on the boat's root GameObject; read with <c>GetComponent&lt;IDeckLoad&gt;()</c>.
    /// Pure data: whoever publishes it does not move the boat.
    /// </summary>
    public interface IDeckLoad
    {
        /// <summary>Pots standing on her deck and washboards right now.</summary>
        int PotsAboard { get; }

        /// <summary>The deck load in kilograms: <see cref="PotsAboard"/> times the pot's mass.</summary>
        float DeckLoadKg { get; }

        /// <summary>True while the mass per pot is an assumption that has not been ruled (the load is then an estimate).</summary>
        bool MassIsAssumption { get; }
    }
}
