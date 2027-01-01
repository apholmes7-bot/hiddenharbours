using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>Growth that holds back whoever pushes through it.</summary>
    public interface IPlantSlowing
    {
        /// <summary>The share of speed lost at this place, 0 (nothing, or a road, path or yard) to 1.</summary>
        float SlowingAt(Vector2 feet, bool machine);
        /// <summary>Seconds in which the thickest growth takes hold, and lets go.</summary>
        float SlowingEaseSeconds { get; }
    }

    /// <summary>
    /// How much the plants underfoot slow the player and what he drives. The plant field answers; the walker and the
    /// machines ask through here, each through its own <see cref="Pace"/>. Villagers and animals never ask, so they
    /// keep their times. The thickest plant counts and plants do not add up. Nothing here is saved.
    /// </summary>
    public static class PlantSlowing
    {
        /// <summary>No growth ever takes more than this.</summary>
        public const float Most = 0.5f;
        static readonly List<IPlantSlowing> s_fields = new List<IPlantSlowing>();

        public static void Register(IPlantSlowing field) { if (field != null && !s_fields.Contains(field)) s_fields.Add(field); }
        public static void Unregister(IPlantSlowing field) => s_fields.Remove(field);

        /// <summary>One walker's or machine's hold on itself: it eases in and out, so nobody is ever jerked.</summary>
        public struct Pace
        {
            /// <summary>The share of speed lost now.</summary>
            public float Share { get; private set; }

            public float Step(Vector2 feet, bool machine, float deltaTime)
            {
                float share = 0f, ease = 0.35f;
                for (int i = 0; i < s_fields.Count; i++)
                {
                    share = Mathf.Max(share, s_fields[i].SlowingAt(feet, machine));
                    ease = s_fields[i].SlowingEaseSeconds;
                }
                return Share = Mathf.MoveTowards(Share, Mathf.Min(share, Most), Most * deltaTime / Mathf.Max(ease, 0.02f));
            }

            public void Reset() => Share = 0f;
        }
    }
}
