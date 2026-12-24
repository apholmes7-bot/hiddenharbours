using System;
using UnityEngine;

namespace HiddenHarbours.World
{
    /// <summary>Days of the week a line may be said on. None ticked = any day.</summary>
    [Flags]
    public enum TalkDays
    {
        Any = 0,
        Monday = 1 << 0, Tuesday = 1 << 1, Wednesday = 1 << 2, Thursday = 1 << 3,
        Friday = 1 << 4, Saturday = 1 << 5, Sunday = 1 << 6,
    }

    /// <summary>Seasons a line may be said in. None ticked = any season.</summary>
    [Flags]
    public enum TalkSeasons
    {
        Any = 0,
        EarlySpring = 1 << 0, HighSummer = 1 << 1, TheTurn = 1 << 2, HardWinter = 1 << 3,
    }

    /// <summary>What the tide must be doing. EVERY ticked word must be true.</summary>
    [Flags]
    public enum TalkTide
    {
        Any = 0,
        /// <summary>The water is coming up.</summary>
        Rising = 1 << 0,
        /// <summary>The water is going down.</summary>
        Falling = 1 << 1,
        /// <summary>Within NearTurnHours of low water.</summary>
        NearLow = 1 << 2,
        /// <summary>Within NearTurnHours of high water.</summary>
        NearHigh = 1 << 3,
        /// <summary>The flats are out of the water.</summary>
        Bare = 1 << 4,
        /// <summary>The flats are under water.</summary>
        Covered = 1 << 5,
        /// <summary>Today's lowest water is higher than yesterday's: the tides are shrinking.</summary>
        Shrinking = 1 << 6,
        /// <summary>Today's lowest water is lower than yesterday's: the tides are growing.</summary>
        Growing = 1 << 7,
    }

    /// <summary>What the sky must be. EVERY ticked word must be true.</summary>
    [Flags]
    public enum TalkSky
    {
        Any = 0,
        Fog = 1 << 0,
        NoFog = 1 << 1,
        /// <summary>Clear a long way: neither fog nor haze.</summary>
        Clear = 1 << 2,
        Rain = 1 << 3,
        /// <summary>No rain since midnight, and none now.</summary>
        DryToday = 1 << 4,
    }

    /// <summary>What the wind must be. EVERY ticked word must be true.</summary>
    [Flags]
    public enum TalkWind
    {
        Any = 0,
        /// <summary>Hardly any wind.</summary>
        Easy = 1 << 0,
        /// <summary>Too much for a dory, now.</summary>
        Blowing = 1 << 1,
        /// <summary>Not too much yet, but it will be within BlowComingHours.</summary>
        BlowComing = 1 << 2,
        /// <summary>A gale in the night just past, and it has gone down since.</summary>
        BlewLastNight = 1 << 3,
    }

    /// <summary>
    /// What a line needs of the moment before it may be said. Everything left alone is not asked. Used by
    /// a neighbour's own lines (<see cref="NeighbourTalkDef"/>) and by the talks between two neighbours
    /// (<see cref="ConversationDef.When"/>), so both read the day by the same rules. What the words mean in
    /// numbers is on <see cref="NeighbourTalkSettings"/>.
    /// </summary>
    [Serializable]
    public struct TalkAsk
    {
        [Tooltip("Days of the week. Nothing ticked = any day.")]
        public TalkDays Days;

        [Tooltip("Seasons. Nothing ticked = any season.")]
        public TalkSeasons Seasons;

        [Tooltip("The first day of the game this may be said on, counting the day he lands as 1. 0 = not asked.")]
        [Min(0)] public int FirstDay;

        [Tooltip("The last day of the game this may be said on, counting the day he lands as 1. 0 = not asked.")]
        [Min(0)] public int LastDay;

        [Tooltip("From this hour (0 to 24). Leave both hours at 0 for any hour.")]
        [Range(0f, 24f)] public float FromHour;

        [Tooltip("Up to this hour (0 to 24). Smaller than FromHour = past midnight.")]
        [Range(0f, 24f)] public float ToHour;

        [Tooltip("Every ticked word must be true.")]
        public TalkTide Tide;

        [Tooltip("Every ticked word must be true.")]
        public TalkSky Sky;

        [Tooltip("Every ticked word must be true.")]
        public TalkWind Wind;

        [Tooltip("There was fog today after this hour and before the next one, and that while is over. Both 0 = not asked.")]
        [Range(0f, 24f)] public float FogEarlierFrom;
        [Range(0f, 24f)] public float FogEarlierTo;

        [Tooltip("The fog will be gone by this hour today. 0 = not asked.")]
        [Range(0f, 24f)] public float FogGoneBy;

        public bool AsksHours => FromHour != 0f || ToHour != 0f;
        public bool AsksFogEarlier => FogEarlierTo > FogEarlierFrom;

        /// <summary>Does it speak of a strong wind, now, coming or just past?</summary>
        public bool AsksStrongWind => (Wind & (TalkWind.Blowing | TalkWind.BlowComing | TalkWind.BlewLastNight)) != 0;

        /// <summary>How many things it asks for: the more it asks and gets, the better it fits.</summary>
        public int Count => (Days != 0 ? 1 : 0) + (Seasons != 0 ? 1 : 0) + (FirstDay > 0 || LastDay > 0 ? 1 : 0)
                          + (AsksHours ? 1 : 0) + Bits((int)Tide) + Bits((int)Sky) + Bits((int)Wind)
                          + (AsksFogEarlier ? 1 : 0) + (FogGoneBy > 0f ? 1 : 0);

        static int Bits(int v)
        {
            int n = 0;
            for (; v != 0; v &= v - 1) n++;
            return n;
        }
    }
}
