using System;
using System.Security.Cryptography;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// Where a game's world seed comes from. A New Game draws one, once (<see cref="Draw"/>), and it is kept in
    /// the save's <see cref="SaveData.WorldSeed"/>; the environment service reads it from the save in play, so
    /// the save on the table and the world outside always hold the same one and no other game's seed can
    /// linger. The draw is the only chance let into the simulation: everything after it is recomputed from
    /// (seed, time).
    /// </summary>
    public static class WorldSeeds
    {
        /// <summary>The seed the first week was written on, and the seed of every game older than the draw. A
        /// save that states none (0) holds this one. Never change it: it is those saves' weather.</summary>
        public const int Authored = 12345;

        /// <summary>One past the highest seed drawn. Below 2^24, so a seed stays exact where a reader or a
        /// shader takes it as a float; above zero, because 0 in a save means "none".</summary>
        public const int DrawnBelow = 10_000_000;

        /// <summary>Process environment variable that fixes the seed the next New Games draw. Read in the editor
        /// only: it outlives the domain reload into play mode, which no static does (as
        /// <see cref="SaveStore.TestRunSaveVariable"/>). The PlayMode run hook sets it; a film may.</summary>
        public const string FixedSeedVariable = "HH_WORLD_SEED";

        private static int s_fixed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => s_fixed = 0;

        /// <summary>The seed a save's stored value stands for.</summary>
        public static int OrAuthored(int stored) => stored != 0 ? stored : Authored;

        /// <summary>
        /// <b>For tests and films.</b> Every New Game begun before the answer is disposed gets this seed, as it
        /// is. A game already running keeps its own: to change that one, write its save's WorldSeed.
        /// </summary>
        public static IDisposable Fix(int seed)
        {
            if (seed == 0) throw new ArgumentOutOfRangeException(nameof(seed), "0 is a save's word for no seed.");
            var before = new Unfix(s_fixed);
            s_fixed = seed;
            return before;
        }

        /// <summary><b>For the tests of the draw itself.</b> Lifts what <see cref="Fix"/> holds until the answer is
        /// disposed. <see cref="FixedSeedVariable"/> still counts.</summary>
        internal static IDisposable Unfixed()
        {
            var before = new Unfix(s_fixed);
            s_fixed = 0;
            return before;
        }

        private sealed class Unfix : IDisposable
        {
            private readonly int _before;
            private bool _done;
            public Unfix(int before) { _before = before; }
            public void Dispose()
            {
                if (_done) return;
                _done = true;
                s_fixed = _before;
            }
        }

        /// <summary>The fixed seed now in force, or 0 when a New Game draws by chance.</summary>
        public static int FixedSeed
        {
            get
            {
                if (s_fixed != 0) return s_fixed;
#if UNITY_EDITOR
                string set = System.Environment.GetEnvironmentVariable(FixedSeedVariable);
                if (!string.IsNullOrEmpty(set) && int.TryParse(set, out int seed)) return seed;
#endif
                return 0;
            }
        }

        /// <summary>A new game's seed: the fixed one, or one by chance that <paramref name="world"/> finds fit
        /// (<see cref="IEnvironmentService.FairSeed"/>). Never 0.</summary>
        public static int Draw(IEnvironmentService world)
        {
            int seed = FixedSeed;
            if (seed != 0) return seed;
            seed = ByChance();
            return world != null ? OrAuthored(world.FairSeed(seed)) : seed;
        }

        /// <summary>The seed tried after one that will not do: a fixed walk, so a drawn number always ends at the
        /// same game.</summary>
        public static int After(int seed)
        {
            unchecked
            {
                uint h = (uint)seed + 0x9E3779B9u;
                h ^= h >> 16; h *= 0x85EBCA6Bu;
                h ^= h >> 13; h *= 0xC2B2AE35u;
                h ^= h >> 16;
                return InRange(h);
            }
        }

        private static int ByChance()
        {
            var bytes = new byte[sizeof(uint)];
            using (var chance = RandomNumberGenerator.Create()) chance.GetBytes(bytes);
            return InRange(BitConverter.ToUInt32(bytes, 0));
        }

        private static int InRange(uint n) => 1 + (int)(n % (uint)(DrawnBelow - 1));
    }

    /// <summary>
    /// The seeds the weather is made from: the authored one until the end of the authored days, the game's own
    /// after them. The change-over is made inside the noise (<see cref="At"/>): the last authored value stands
    /// and the next one is the game's own, so wind, fog and sea pass from one to the other as they pass from
    /// any hour to the next. A plain seed is a world with one weather throughout.
    /// </summary>
    public readonly struct WeatherSeeds
    {
        public readonly int Own;
        public readonly int Authored;
        /// <summary>In-game hours from the start of the game that blow the authored weather.</summary>
        public readonly double AuthoredHours;
        /// <summary>In-game hours after them over which the ocean swell turns to the game's own.</summary>
        public readonly double SwellHours;
        /// <summary>The seasons the game's own weather runs through.</summary>
        public readonly WeatherYear Year;

        public WeatherSeeds(int own, int authored, double authoredHours, double swellHours, WeatherYear year = default)
        {
            Year = year;
            Own = own;
            Authored = authored;
            AuthoredHours = authoredHours;
            SwellHours = swellHours;
        }

        public static implicit operator WeatherSeeds(int seed) => new WeatherSeeds(seed, seed, 0.0, 0.0);

        /// <summary>One weather from first to last: no change-over to make.</summary>
        public bool AllOwn => Own == Authored || AuthoredHours <= 0.0;

        /// <summary>What the season makes of the weather at an in-game hour. The authored weather has none, so a
        /// game older than the draw, which holds the authored seed, blows to its end as it always did.</summary>
        public SeasonWeather SeasonAt(double hours) =>
            Own == Authored ? SeasonWeather.None : Year.At(hours, AuthoredHours);

        /// <summary>
        /// The seed of noise point <paramref name="index"/> on a channel whose authored days end at
        /// <paramref name="authoredTo"/>. Every point an authored hour lies beside is authored, so those hours
        /// are exactly the authored ones.
        /// </summary>
        public int At(int index, float authoredTo) =>
            AllOwn || index > Mathf.CeilToInt(authoredTo) ? Own : Authored;

        /// <summary>The seed of a whole day (0 = the first): for what is planned day by day and must keep the first
        /// week as it was priced, the pot boats' days and their landings.</summary>
        public int OnDay(int dayIndex) => AllOwn || dayIndex * 24.0 >= AuthoredHours ? Own : Authored;

        /// <summary>How far the swell has turned from the authored one (0) to the game's own (1).</summary>
        public float SwellTurned(double hours)
        {
            if (AllOwn) return 1f;
            if (hours <= AuthoredHours) return 0f;
            if (hours >= AuthoredHours + SwellHours) return 1f;
            float t = (float)((hours - AuthoredHours) / SwellHours);
            return t * t * (3f - 2f * t);
        }
    }

    /// <summary>What a new game's weather must hold, and how long the first week's stays as written. On
    /// <see cref="GameConfig"/>, to be tuned there.</summary>
    [Serializable]
    public struct WorldSeedSettings
    {
        [Tooltip("Days at the start of every game that blow the weather the first week was written on. After " +
                 "them the game's own.")]
        [Min(0)] public int AuthoredWeatherDays;
        [Tooltip("Hours after those days over which the ocean swell turns to the game's own.")]
        [Min(0f)] public float SwellChangeOverHours;
        [Tooltip("Wind (m/s) at which a dory stays in: the top of Lively, the most her hull is safe in.")]
        [Min(0.1f)] public float DoryStaysInAt;
        [Tooltip("Wind (m/s) that counts as a gale: a season without one has had no weather.")]
        [Min(0.1f)] public float GaleAt;
        [Tooltip("The working day, from this hour ...")]
        [Range(0f, 24f)] public float WorkFromHour;
        [Tooltip("... to this one.")]
        [Range(0f, 24f)] public float WorkToHour;
        [Tooltip("Hours together below that wind that make a day a dory can work.")]
        [Min(0.5f)] public float WorkHoursTogether;
        [Tooltip("Most days running a game may keep a dory in.")]
        [Min(1)] public int MostDaysIn;
        [Tooltip("The same in the first days of a game, to the end of MostDaysInEarlyToDay.")]
        [Min(1)] public int MostDaysInEarly;
        [Min(0)] public int MostDaysInEarlyToDay;
        [Tooltip("Seasons looked at from the start of a game. The weather after them is not judged.")]
        [Min(1)] public int SeasonsJudged;
        [Tooltip("Most seeds tried before a new game takes the authored one.")]
        [Min(1)] public int MostTries;

        public static WorldSeedSettings Default => new WorldSeedSettings
        {
            AuthoredWeatherDays = 7,
            SwellChangeOverHours = 24f,
            DoryStaysInAt = 8f,
            GaleAt = 11f,
            WorkFromHour = 6f,
            WorkToHour = 20f,
            WorkHoursTogether = 3f,
            MostDaysIn = 3,
            MostDaysInEarly = 2,
            MostDaysInEarlyToDay = 28,
            SeasonsJudged = 20,
            MostTries = 32,
        };
    }
}
