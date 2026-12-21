#if UNITY_EDITOR
using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Tests.PlayMode
{
    public sealed class PlantYearPlateGround : MonoBehaviour, IPlantFieldGround
    {
        public PlantGroundSample Sample(float x, float y) => new PlantGroundSample(-1,0,0,true);
        public float WaterLevelAt(float x, float y) => -1;
        public int PlantSeason => (int)Season.HighSummer;
    }
}
#endif
