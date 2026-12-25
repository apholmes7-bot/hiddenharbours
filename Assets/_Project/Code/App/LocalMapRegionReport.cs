using System.Collections.Generic;
using HiddenHarbours.World;
using UnityEngine;

namespace HiddenHarbours.App
{
    /// <summary>Tells the notebook's map which region is open here: the newest live region anchor, because an arriving
    /// region's anchor comes alive before the one left behind goes.</summary>
    static class LocalMapRegionReport
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Bind() => LocalMapPresentRegion.Source = Present;

        static string Present()
        {
            IReadOnlyList<RegionAnchor> live = RegionAnchor.Live;
            return live.Count == 0 ? null : live[live.Count - 1].RegionId;
        }
    }
}