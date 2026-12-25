using System;
using System.Collections.Generic;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>The one place that says which regions the player has reached</b>, for the local map: the notebook shows a
    /// map for each and nothing at all for any other. The map always opens at the present one.
    /// </summary>
    public interface ILocalMapRegions
    {
        /// <summary>The ids of the regions reached, in the order their maps are leafed through.</summary>
        IReadOnlyList<string> Reached(string presentRegionId);
    }

    /// <summary>Which region is open on this machine. The scenes' side of the game says so, because the notebook lives in a
    /// module that does not know them, and a second player on another machine may be in another region.</summary>
    public static class LocalMapPresentRegion
    {
        /// <summary>Set once at the start of the game.</summary>
        public static Func<string> Source;
        public static string Id => Source?.Invoke();
    }

    /// <summary>Only the present region: for a book with no save behind it.</summary>
    public sealed class PresentRegionOnly : ILocalMapRegions
    {
        public IReadOnlyList<string> Reached(string presentRegionId) =>
            string.IsNullOrEmpty(presentRegionId) ? Array.Empty<string>() : new[] { presentRegionId };
    }

    /// <summary>
    /// The regions the save has a flag for, and the present one, always in the same order whichever she stands in.
    /// The flag is one of the save's named flags, <c>region_reached.</c> and the region's id.
    /// </summary>
    public sealed class ReachedRegions : ILocalMapRegions
    {
        public const string FlagPrefix = "region_reached.";
        private readonly IFlagStore _flags;
        private readonly IReadOnlyList<string> _mapped;

        /// <param name="mapped">The ids of the regions that have a map, in the order they are leafed through.</param>
        public ReachedRegions(IFlagStore flags, IReadOnlyList<string> mapped)
        {
            _flags = flags;
            _mapped = mapped;
        }

        public static string FlagFor(string regionId) => FlagPrefix + regionId;

        public IReadOnlyList<string> Reached(string presentRegionId)
        {
            var reached = new List<string>();
            foreach (string region in _mapped)
                if (region == presentRegionId || _flags.Get(FlagFor(region))) reached.Add(region);
            return reached;
        }
    }

    /// <summary>Writes down each region as she comes to it, once. Asked every frame, it looks only every other second
    /// and allocates only when the region changes.</summary>
    public sealed class RegionReachedNote
    {
        private const float LookSeconds = 2f;
        private string _region, _flag;
        private float _wait;

        public void Tick(float seconds, string region, IFlagStore flags)
        {
            if (string.IsNullOrEmpty(region)) return;
            if (region != _region)
            {
                _region = region;
                _flag = ReachedRegions.FlagFor(region);
                _wait = 0f;
            }
            _wait -= seconds;
            if (_wait > 0f) return;
            _wait = LookSeconds;
            // Looked at again and again, because another game may be loaded while she stands in the same region.
            if (!flags.Get(_flag)) flags.Set(_flag, true);
        }
    }
}