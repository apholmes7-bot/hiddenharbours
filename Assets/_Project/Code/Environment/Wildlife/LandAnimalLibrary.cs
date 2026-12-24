using UnityEngine;

namespace HiddenHarbours.Environment
{
    [CreateAssetMenu(menuName = "Hidden Harbours/Wildlife/LandAnimalLibrary")]
    public sealed class LandAnimalLibrary : ScriptableObject
    {
        public string SceneName;
        [Min(0.01f)] public float ThinkSeconds;
        [Min(0.1f)] public float ResetAfterSeconds;
        [Min(0f)] public float MouthRadius;
        [Tooltip("Visibility at rain onset and full rain, then sea state at onset.")]
        public Vector3 Precipitation;
        public LandDenDef[] Places;
        public Sprite[] DenBySeason;
    }
}
