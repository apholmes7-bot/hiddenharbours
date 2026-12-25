using UnityEngine;

namespace HiddenHarbours.Environment
{
    [CreateAssetMenu(menuName = "Hidden Harbours/Wildlife/LandDenDef")]
    public sealed class LandDenDef : ScriptableObject
    {
        public string Id;
        public string RegionId;
        public LandSpeciesDef Species;
        public LandRange Range;
        public Vector2[] Mouths;
    }
}
