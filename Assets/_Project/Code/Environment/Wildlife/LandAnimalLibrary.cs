using UnityEngine;

namespace HiddenHarbours.Environment
{
    [CreateAssetMenu(menuName = "Hidden Harbours/Wildlife/LandAnimalLibrary")]
    public sealed class LandAnimalLibrary : ScriptableObject
    {
        public string SceneName;
        [Min(0.01f)] public float ThinkSeconds;
        public LandDenDef[] Places;
        public Sprite[] DenBySeason;
    }
}
