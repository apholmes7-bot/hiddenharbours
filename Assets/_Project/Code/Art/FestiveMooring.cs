using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>Receive departure and return even while the rigging is hidden.</summary>
    public sealed class FestiveMooring : MonoBehaviour, IVesselWayListener
    {
        public bool MadeFast { get; private set; }
        public void OnVesselWayChanged(VesselWay way) => MadeFast = way == VesselWay.Moored;
    }
}