namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>Who may take a stair</b> (owner 2026-12-04: "tavern flat should be visitible once player has
    /// relationship with tavern keeper"). An optional check a stair asks before it carries the player to
    /// another storey. A stair with no gate is open, which is every stair in every house.
    ///
    /// <para><b>It is asked about the player who pressed.</b> Co-op is in the demo, so the stair hands the gate
    /// the pressing player's own key (<see cref="InteractActor.PlayerKey"/>) and the gate answers for him,
    /// never for "the" player.</para>
    ///
    /// <para>The stair stays offered while the gate is shut: pressing it is answered with
    /// <see cref="ClosedLine"/> on a <see cref="DevNotice"/>, the way a door that will not let you in says
    /// so. Villagers never take a stair (their routines carry them between storeys), so a gate never
    /// stands in a resident's way.</para>
    /// </summary>
    public interface IStairGate
    {
        /// <summary>True when the player named by <paramref name="playerKey"/> may climb now.</summary>
        bool LetsThrough(string playerKey);

        /// <summary>What the stair says when it will not take him. Empty for silence.</summary>
        string ClosedLine { get; }
    }
}
