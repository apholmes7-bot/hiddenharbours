using UnityEngine;

namespace HiddenHarbours.Art
{
    [CreateAssetMenu(menuName = "Hidden Harbours/Birds/BirdSpeciesDef")]
    public sealed class BirdSpeciesDef : ScriptableObject
    {
        public string Id;
        public BirdProfile Profile;
        public float Waterline;
    }
}
