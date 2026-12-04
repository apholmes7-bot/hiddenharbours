namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>Who may take a stair</b> (owner 2026-12-04: "tavern flat should be visitible once player has
    /// relationship with tavern keeper"). An optional check a stair asks before it carries the player to
    /// another storey. A stair with no gate is open, which is every stair in every house.
    ///
    /// <para>The stair stays offered while the gate is shut: pressing it is answered with
    /// <see cref="ClosedLine"/> on a <see cref="DevNotice"/>, the way a door that will not let you in says
    /// so. Villagers never take a stair (their routines carry them between storeys), so a gate never
    /// stands in a resident's way.</para>
    /// </summary>
    public interface IStairGate
    {
        /// <summary>True when the player may climb now.</summary>
        bool LetsThePlayerThrough();

        /// <summary>What the stair says when it will not take him. Empty for silence.</summary>
        string ClosedLine { get; }
    }
}
