using UnityEngine;

namespace HiddenHarbours.Environment
{
    [CreateAssetMenu(menuName = "Hidden Harbours/Wildlife/LandSpeciesDef")]
    public sealed class LandSpeciesDef : ScriptableObject
    {
        public string Id;
        public string DisplayName;
        public LandHabits Habits;
        [Tooltip("Leave after a sustained approach even on a walked path. Close approaches and running always count.")]
        public bool LeaveAfterPathAlert = true;
        public Sprite[] Cells;
        public Sprite[] WinterCells;
    }
}
