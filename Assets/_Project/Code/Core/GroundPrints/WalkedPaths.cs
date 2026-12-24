using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    public interface IWalkedRegion
    {
        string RegionId { get; }
    }

    public interface IWalkedPathSource
    {
        bool Contains(string regionId, Vector2 position);
    }

    /// <summary>Read-only footprints of visible paths. A path is not a navigation restriction.</summary>
    public static class WalkedPaths
    {
        static readonly List<IWalkedPathSource> Sources = new();

        // Follow enabled region anchors, including overlap while a region changes hands.
        // No walker or player is selected to answer a question about shared scenery.
        static readonly List<IWalkedRegion> Regions = new();

        public static void Enter(IWalkedRegion region)
        {
            if (region != null && !Regions.Contains(region)) Regions.Add(region);
        }

        public static void Leave(IWalkedRegion region) => Regions.Remove(region);

        public static bool IsLive(string regionId)
        {
            foreach (var region in Regions)
                if (region.RegionId == regionId) return true;
            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear() { Sources.Clear(); Regions.Clear(); }

        public static void Register(IWalkedPathSource source)
        {
            if (source != null && !Sources.Contains(source)) Sources.Add(source);
        }

        public static void Unregister(IWalkedPathSource source) => Sources.Remove(source);

        public static bool IsOnPath(Vector2 position)
        {
            foreach (var region in Regions)
                foreach (var source in Sources)
                    if (source.Contains(region.RegionId, position)) return true;
            return false;
        }
    }
}
