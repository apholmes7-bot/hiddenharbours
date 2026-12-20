using UnityEngine;

namespace HiddenHarbours.World
{
    public sealed class ChatterSettings : ScriptableObject
    {
        [Min(0.1f)] public float RangeMetres = 5;
        [Min(1)] public float LineSeconds = 2.1f;
        [Min(0)] public float BeatSeconds = 0.5f;
        [Min(5)] public float RestSeconds = 10;
        public float Duration => 2 * LineSeconds + BeatSeconds;
        public float Period => Duration + RestSeconds;
    }
}
