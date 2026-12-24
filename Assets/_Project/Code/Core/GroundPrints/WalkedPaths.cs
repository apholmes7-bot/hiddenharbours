using System.Collections.Generic;
using UnityEngine;

namespace HiddenHarbours.Core
{
    public interface IWalkedPathSource
    {
        bool Contains(string regionId, Vector2 position);
    }

    /// <summary>Read-only footprints of visible paths. A path is not a navigation restriction.</summary>
    public static class WalkedPaths
    {
        static readonly List<IWalkedPathSource> Sources = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear() => Sources.Clear();

        public static void Register(IWalkedPathSource source)
        {
            if (source != null && !Sources.Contains(source)) Sources.Add(source);
        }

        public static void Unregister(IWalkedPathSource source) => Sources.Remove(source);

        public static bool IsOnPath(Vector2 position)
        {
            foreach (var source in Sources)
                if (source.Contains(GameServices.CurrentRegionId, position)) return true;
            return false;
        }
    }
}
