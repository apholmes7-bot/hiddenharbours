using UnityEngine;

namespace HiddenHarbours.Art
{
    public sealed class CoastalBirdLibrary : ScriptableObject
    {
        public BirdSpeciesDef[] Species;
        public BirdPlaceDef[] Places;
        [Min(1)] public int CombinedLimit;
        public bool QuietPaths;
        public float MaxWalkingSpeed;
        [Min(1)] public float ResetGapSeconds;
        public float FullWindSpeed;
        public float ShellGravity;
        public float BillReach;
        public float BillHeight;
        public BirdSpeciesDef Eagle;
        public EaglePass Pass;
    }
}
