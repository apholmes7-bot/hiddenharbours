using UnityEngine;

namespace HiddenHarbours.World
{
    public sealed class ChatterSettings : ScriptableObject
    {
        [Tooltip("Chance per eligible window. Zero disables spontaneous exchanges.")]
        [Range(0f, 1f)] public float Density = 0.45f;
        [Min(0)] public float SeatedHeight = 1.2f;
        [Min(0)] public float StandingHeight = 1.45f;
        [Min(0.1f)] public float RangeMetres = 5;
        [Min(1)] public float LineSeconds = 2.1f;
        [Min(0)] public float BeatSeconds = 0.5f;
        [Min(5)] public float RestSeconds = 10;
        public float Duration => 2 * LineSeconds + BeatSeconds;
        public float Period => Duration + RestSeconds;

        public bool Allows(uint key) => Density > 0 && (Density >= 1 || RoutineSchedule.Hash01(key, 2, 0) < Density);
    }
}
