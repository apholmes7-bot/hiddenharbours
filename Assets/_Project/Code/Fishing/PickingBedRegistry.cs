using System;
using System.Collections.Generic;
using HiddenHarbours.Core;

namespace HiddenHarbours.Fishing
{
    /// <summary>
    /// The one <see cref="PickingBedSession"/> per bed for the whole world session, as the session's own
    /// contract asks ("keep one instance per bed shared by every picker ... including region exits").
    ///
    /// <para><b>Why static.</b> A bed's stock must outlive its host: St Peters unloads when he walks the bar
    /// to Nine Mile Creek, and a host rebuilt on the way back must find the beds as he left them. A host that
    /// owned its sessions would refill every bed on each return.</para>
    ///
    /// <para><b>What resets it.</b> Anything that means "a different world, or the same world from a
    /// different moment": a new environment service (a new game root), a different world seed, a changed day
    /// length, a clock that has gone backwards (a load of an earlier save), or an explicit
    /// <see cref="Reset"/> (the host calls it on <see cref="GameLoaded"/>). Reset beds are full, which is
    /// exactly what a reload gives today: pick history is NOT in the save (see the host's remarks).</para>
    ///
    /// <para>Nothing here reads a frame clock or draws entropy; regrowth stays a pure function of the
    /// recorded pick times and the game time asked about (<see cref="PickingBedSession.RemainingAt"/>).</para>
    /// </summary>
    public static class PickingBedRegistry
    {
        private static readonly Dictionary<string, PickingBedSession> s_sessions = new(StringComparer.Ordinal);
        private static IEnvironmentService s_environment;
        private static int s_worldSeed;
        private static double s_secondsPerDay;
        private static double s_latestSeconds = double.NegativeInfinity;

        /// <summary>How many beds have a live session. For tests and diagnostics.</summary>
        public static int Count => s_sessions.Count;

        /// <summary>Goes up by one on every <see cref="Reset"/>, so a reader that cached what a bed looked
        /// like can tell the beds were refilled without asking each one.</summary>
        public static int Generation { get; private set; }

        /// <summary>
        /// The session for <paramref name="bed"/>, created on first ask. Null when the bed is not valid
        /// content or there is no environment (no tide to gate on): callers treat that as "not pickable".
        /// <paramref name="nowSeconds"/> is the game time of the ask; a time earlier than any seen before
        /// means the world was reloaded, and every bed starts again full.
        /// </summary>
        public static PickingBedSession SessionFor(PickingBedDef bed, IEnvironmentService environment,
            double secondsPerDay, double nowSeconds)
        {
            if (bed == null || !bed.HasValidTuning || environment == null) return null;
            if (double.IsNaN(nowSeconds) || double.IsInfinity(nowSeconds)) return null;
            if (double.IsNaN(secondsPerDay) || double.IsInfinity(secondsPerDay) || secondsPerDay <= 0d) return null;

            if (!ReferenceEquals(environment, s_environment) || environment.WorldSeed != s_worldSeed
                || secondsPerDay != s_secondsPerDay || nowSeconds < s_latestSeconds)
            {
                Reset();
                s_environment = environment;
                s_worldSeed = environment.WorldSeed;
                s_secondsPerDay = secondsPerDay;
            }
            if (nowSeconds > s_latestSeconds) s_latestSeconds = nowSeconds;

            if (!s_sessions.TryGetValue(bed.Id, out PickingBedSession session))
            {
                session = new PickingBedSession(bed, environment, secondsPerDay);
                s_sessions.Add(bed.Id, session);
            }
            return session;
        }

        /// <summary>Forget every bed (they are full again). Called on a load and by tests.</summary>
        public static void Reset()
        {
            s_sessions.Clear();
            Generation++;
            s_environment = null;
            s_worldSeed = 0;
            s_secondsPerDay = 0d;
            s_latestSeconds = double.NegativeInfinity;
        }
    }
}
