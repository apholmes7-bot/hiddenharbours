using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// <b>A boat that makes a wake but is not a player's boat</b>: a hull moved by its own plan (an NPC pot boat
    /// on her day), which has no physics body for the wake to read. Whoever moves the hull says how fast she is
    /// going; the wake emitter reads only this, so neither module names the other (rule 4).
    ///
    /// <para><b>Off when still.</b> A source reports zero velocity while she lies at her berth or on her mooring,
    /// and the wake draws nothing for her then. Nothing here is saved; the velocity is a read of her plan at the
    /// clock's second (rule 5).</para>
    /// </summary>
    public interface IWakeSource
    {
        /// <summary>The hull's root, the frame the wake follows: its position is her pivot on the water and its
        /// up is her bow, as for a player's boat. Null once she is gone.</summary>
        Transform WakeRoot { get; }

        /// <summary>Her velocity over the ground this frame, world metres per second, from her own plan.
        /// Zero while she is still.</summary>
        Vector2 WakeVelocity { get; }

        /// <summary>Her hull's length, metres (the wake is graded by size).</summary>
        float WakeHullLengthMeters { get; }

        /// <summary>Her hull's mass, kilograms (the wake is graded by weight).</summary>
        float WakeHullMassKg { get; }
    }

    /// <summary>
    /// The live <see cref="IWakeSource"/>s, registered by whoever moves them and read by the wake emitter on its
    /// rescan. A plain list: registering twice is a no-op, and nothing is allocated when nothing changes (rule 7).
    /// </summary>
    public static class WakeSources
    {
        private static readonly List<IWakeSource> s_Live = new List<IWakeSource>();

        /// <summary>Live sources.</summary>
        public static int Count => s_Live.Count;

        /// <summary>The source at <paramref name="index"/> (0 to <see cref="Count"/> - 1).</summary>
        public static IWakeSource At(int index) => s_Live[index];

        /// <summary>True while <paramref name="source"/> is registered.</summary>
        public static bool Contains(IWakeSource source) => source != null && s_Live.Contains(source);

        /// <summary>Adds <paramref name="source"/>; a second call for the same source does nothing.</summary>
        public static void Register(IWakeSource source)
        {
            if (source != null && !s_Live.Contains(source)) s_Live.Add(source);
        }

        /// <summary>Removes <paramref name="source"/>; the emitter drops its wake on the next rescan.</summary>
        public static void Unregister(IWakeSource source)
        {
            if (source != null) s_Live.Remove(source);
        }

        /// <summary>Forgets every source (domain reload with fast enter-play, and tests).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear() => s_Live.Clear();
    }
}
