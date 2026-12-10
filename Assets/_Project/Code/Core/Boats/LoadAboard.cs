namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>Something aboard a boat that weighs.</b> Any module may contribute to a hull's load through
    /// this contract without the boat knowing what it is: the hold's catch, a pot on the deck, the
    /// fuel in the tank, a stack of traps. A contributor reports its CURRENT mass; nothing here is
    /// saved, because the load is derived every tick from what is aboard (rule 5: recomputed, not
    /// stored).
    ///
    /// <para>Implementations must answer in O(1) and allocation-free: the boat sums every source once
    /// per physics tick. Keep a running total and update it when the contents change.</para>
    /// </summary>
    public interface ILoadAboardSource
    {
        /// <summary>What this source weighs right now, in kilograms. Never negative; 0 = nothing.</summary>
        float LoadAboardKg { get; }
    }

    /// <summary>
    /// <b>A boat's load ledger</b> — the seam a feature module finds on a boat root
    /// (<c>GetComponent&lt;ILoadAboard&gt;()</c>) to add or remove what it puts aboard. Boats owns the
    /// implementation; Fishing, Economy and the rest only ever see this interface (rule 4).
    /// </summary>
    public interface ILoadAboard
    {
        /// <summary>Everything aboard as of the last resolve, in kilograms (the hull's own mass excluded).</summary>
        float LoadKg { get; }

        /// <summary>Count <paramref name="source"/> in this boat's load. Adding twice counts once.</summary>
        void AddSource(ILoadAboardSource source);

        /// <summary>Stop counting <paramref name="source"/>. Removing an unknown source does nothing.</summary>
        void RemoveSource(ILoadAboardSource source);

        /// <summary>What one lobster pot weighs aboard, kg: the one trap mass in data (the pot stack's
        /// <c>PotMassKg</c>), so a module that puts a pot on the deck weighs it without a constant of its
        /// own. 0 when the pot stack data is not in the build.</summary>
        float PotMassKg { get; }
    }
}
