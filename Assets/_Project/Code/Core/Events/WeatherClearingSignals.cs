namespace HiddenHarbours.Core
{
    /// <summary>
    /// The one signal that starts the weather clearing over the live region: the fog lifting, or the storm drawing
    /// off, whichever stands there. A scene raises it (the first ferry); the island's own gate starts the same thing
    /// without it. It is a picture and a sound: it opens nothing and sets no flag.
    /// </summary>
    public readonly struct WeatherClearingRequested
    {
        public readonly string RegionId;
        /// <summary>True: the weather lies over everything first, to clear from. False: it clears from what he sees now.</summary>
        public readonly bool FromFull;
        public WeatherClearingRequested(string regionId, bool fromFull) { RegionId = regionId; FromFull = fromFull; }
    }

    /// <summary>The last of it is gone.</summary>
    public readonly struct WeatherCleared
    {
        public readonly string RegionId;
        public WeatherCleared(string regionId) { RegionId = regionId; }
    }
}
