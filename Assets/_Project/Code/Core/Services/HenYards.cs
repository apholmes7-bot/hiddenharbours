using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// One placed run of hens, as far as a listener is concerned: where the run stands and how many of its
    /// hens are out in it now (the rest are roosting in the henhouse). The world's hen run answers it from the
    /// poses it draws, so what is heard is the hens that are seen.
    /// </summary>
    public interface IHenYard
    {
        /// <summary>The run's centre, world metres.</summary>
        Vector2 Position { get; }

        /// <summary>How many hens are out in the run now (drawn, not roosting).</summary>
        int HensOut { get; }

        /// <summary>How many hens the run keeps.</summary>
        int HenCount { get; }
    }

    /// <summary>
    /// <b>The hen runs that are placed and live</b>, scene-scoped like <see cref="GroundZoneSources"/>: a run
    /// registers while it is enabled and leaves when it goes. The World draws the hens, the Audio module hears
    /// them, and neither names the other (rule 4). Reads only: the hens are a function of
    /// <c>(worldSeed, the clock)</c> and nothing here is saved (rule 5). No allocation on the read path.
    /// </summary>
    public static class HenYards
    {
        private static readonly List<IHenYard> Yards = new List<IHenYard>(2);

        /// <summary>How many runs are registered.</summary>
        public static int Count => Yards.Count;

        public static void Register(IHenYard yard)
        {
            if (yard != null && !Yards.Contains(yard)) Yards.Add(yard);
        }

        public static void Unregister(IHenYard yard) => Yards.Remove(yard);

        /// <summary>Forget every run (tests).</summary>
        public static void Clear() => Yards.Clear();

        /// <summary>
        /// The nearest run to <paramref name="at"/> that has hens out: its distance and the share of its hens
        /// that are out (0..1). False when no run has a hen out (night, or no run placed).
        /// </summary>
        public static bool TryNearestWithHensOut(Vector2 at, out float distance, out float shareOut)
        {
            distance = float.PositiveInfinity;
            shareOut = 0f;
            bool found = false;
            for (int i = 0; i < Yards.Count; i++)
            {
                IHenYard y = Yards[i];
                if (y == null || y.HensOut <= 0) continue;
                float d = Vector2.Distance(at, y.Position);
                if (d >= distance) continue;
                distance = d;
                shareOut = y.HenCount > 0 ? Mathf.Clamp01((float)y.HensOut / y.HenCount) : 1f;
                found = true;
            }
            return found;
        }
    }
}
