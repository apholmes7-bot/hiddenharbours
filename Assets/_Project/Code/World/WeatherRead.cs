using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.World
{
    /// <summary>
    /// <b>What the wind is doing today, sorted into a speaker's words.</b> One look at this day's wind
    /// at <see cref="WeatherReadDef.ReadHour"/> and one at <see cref="WeatherReadDef.OutlookHour"/>,
    /// both asked of Core's deterministic wind law (<see cref="IWaveWindSource"/>), give a
    /// <see cref="Reading"/>: where it comes from, how hard, and what the rest of the day does to it.
    ///
    /// <para><b>Always true, never saved.</b> The wind is a pure function of <c>(worldSeed, gameTime)</c>,
    /// so the reading is recomputed every time he is asked and comes out the same (rule 5). The line he
    /// picks from each pool is chosen by a hash of <c>(worldSeed, day)</c>: no new randomness. The day's wind
    /// always gets the same words in the same air; when the air thickens or clears (<see cref="AirNow"/>) the
    /// outlook half changes with it.</para>
    ///
    /// <para>The REAL sim wind, not the shaded look: a storm band at the island's edge is presentation
    /// (Core's <c>LocalWeather</c>), and a man reading the harbour reads the weather the HUD and the boats
    /// obey.</para>
    /// </summary>
    public static class WeatherRead
    {
        /// <summary>One day's read of the wind.</summary>
        public readonly struct Reading
        {
            /// <summary>Where the morning wind comes FROM: 0 = north, clockwise in eighths (1 = nor'east ... 7 = nor'west).</summary>
            public readonly int FromPoint;
            public readonly float NowStrength;
            public readonly float LaterStrength;
            public readonly WindBand NowBand;
            public readonly WindBand LaterBand;
            public readonly WeatherOutlook Outlook;

            public Reading(int fromPoint, float nowStrength, float laterStrength,
                           WindBand nowBand, WindBand laterBand, WeatherOutlook outlook)
            {
                FromPoint = fromPoint;
                NowStrength = nowStrength;
                LaterStrength = laterStrength;
                NowBand = nowBand;
                LaterBand = laterBand;
                Outlook = outlook;
            }
        }

        /// <summary>Salts that keep the now pick and the outlook pick independent of each other.</summary>
        private const uint NowSalt = 0x9E3779B9u;
        private const uint OutlookSalt = 0x85EBCA6Bu;
        private const uint NightSalt = 0xC2B2AE35u;
        private const uint AirSalt = 0x27D4EB2Du;

        /// <summary>
        /// Today's line for <paramref name="def"/>, from the live services: the environment's wind law,
        /// the world seed, the clock's day and the air at this moment. Null when any of them is missing (pre-boot, a test scene
        /// without an environment): a missing read is better than an untrue one.
        /// </summary>
        public static string TodayLine(WeatherReadDef def)
        {
            if (def == null) return null;
            IEnvironmentService env = GameServices.Environment;
            IGameClock clock = GameServices.Clock;
            if (!(env is IWaveWindSource wind) || clock == null) return null;
            return LineAt(def, wind, env.WorldSeed, clock.TotalSeconds, GameServices.SecondsPerDay, AirNow(def, env, clock));
        }

        /// <summary>
        /// What he says at an hour of the clock, true for that hour. The day in the morning, the coming night in the
        /// evening; and wherever a hard wind is about he says whether it is coming, here now, or gone by. Null when
        /// he has no words.
        /// </summary>
        public static string LineAt(WeatherReadDef def, IWaveWindSource wind, int worldSeed, double totalSeconds,
                                    float secondsPerDay, WeatherAir air = WeatherAir.Usual)
        {
            if (def == null || wind == null || !(secondsPerDay > 0f)) return null;
            int day = (int)System.Math.Floor(totalSeconds / secondsPerDay);
            double perHour = secondsPerDay / 24.0, today = day * (double)secondsPerDay;
            double hour = (totalSeconds - today) / perHour, step = def.NightLookStepHours * perHour;
            bool afterMidnight = hour < def.MorningFromHour;
            bool evening = afterMidnight || hour >= def.NightLookFromHour;
            bool nightTalk = evening || hour >= def.NightWarnFromHour;
            int about = afterMidnight ? day - 1 : day;   // the day, or the night after it, that he speaks of

            double dusk = today + def.NightLookFromHour * perHour;
            double end = !nightTalk ? dusk : today + ((afterMidnight ? 0.0 : 24.0) + def.NightEndHour) * perHour;
            double start = afterMidnight ? today - (24.0 - def.NightWarnFromHour) * perHour
                         : evening ? today + def.NightWarnFromHour * perHour : today;
            double half = NowHalfHours * perHour;
            WindBand now = Hardest(def, wind, totalSeconds - half, totalSeconds + half, half * 0.5, out Vector2 nowWind);
            WindBand ahead = Hardest(def, wind, totalSeconds, end, step, out Vector2 aheadWind);

            // A morning whose own words say it blows hard needs no others while it does, and must not say so once
            // it has stopped, or before it has begun.
            Reading morning = nightTalk ? default : Read(def, wind, day, secondsPerDay);
            bool morningSaysSo = !nightTalk && morning.NowBand >= WindBand.TooMuch;

            if (now >= WindBand.TooMuch)
            {
                if (nightTalk && ahead > now) return Say(def.NightLines(ahead), aheadWind, hard: true);
                return morningSaysSo ? DayLine() : Say(def.BlowingLines(now), nowWind, hard: true);
            }
            if (ahead >= WindBand.TooMuch)
            {
                // The day's own words name it already (row early, home by noon), so long as the morning itself is
                // fit to row in. Every other hard wind due before dark he names himself: a man told nothing goes out.
                double noon = today + 12.0 * perHour;
                if (!nightTalk && morning.Outlook == WeatherOutlook.HomeEarly
                    && Hardest(def, wind, totalSeconds, System.Math.Max(totalSeconds, noon), step, out _) < WindBand.TooMuch)
                    return DayLine();
                bool beforeDusk = !evening && (!nightTalk
                    || Hardest(def, wind, totalSeconds, dusk, step, out _) >= WindBand.TooMuch);
                return Say(beforeDusk ? def.LaterTodayLines : def.NightLines(ahead), aheadWind, hard: true);
            }
            if (nightTalk || morningSaysSo)
            {
                WindBand gone = Hardest(def, wind, start, totalSeconds, step, out Vector2 goneWind);
                if (gone >= WindBand.TooMuch) return Say(def.BlownByLines, goneWind);
            }
            if (!evening) return DayLine();
            return now == WindBand.Fresh ? Say(def.BlowingLines(now), nowWind) : Say(def.NightLines(ahead, air), aheadWind);

            string DayLine() => LineFor(def, wind, worldSeed, day, secondsPerDay, air);

            // Whatever he says of the wind he says whole; in thick air he adds that you can't see far.
            string Say(string[] pool, Vector2 from, bool hard = false)
            {
                if (pool.Length == 0) return DayLine();
                string line = pool[Pick(worldSeed, about, NightSalt, pool.Length)].Replace("{from}", CompassWord(def, FromPointOf(from)));
                string[] added = def.AddedInThickAir(air, hard);
                return added.Length == 0 ? line : line + " " + added[Pick(worldSeed, about, AirSalt, added.Length)];
            }
        }

        /// <summary>How near the hour he is asked at a puff counts as here, game hours either way.</summary>
        private const double NowHalfHours = 0.25;

        /// <summary>The hardest wind between two moments, single puffs counted: a boat at her mooring feels the
        /// puff, not the average.</summary>
        private static WindBand Hardest(WeatherReadDef def, IWaveWindSource wind, double from, double to, double step,
                                        out Vector2 hardest)
        {
            hardest = Vector2.zero;
            step = System.Math.Max(step, 0.01);
            for (double t = System.Math.Max(0.0, from); ; t += step)
            {
                bool last = t >= to;
                Vector2 w = wind.WaveWindAt(last ? System.Math.Max(0.0, to) : t).Wind;
                if (w.sqrMagnitude > hardest.sqrMagnitude) hardest = w;
                if (last) return def.BandOf(hardest.magnitude);
            }
        }

        /// <summary>The hardest wind between one evening and the next morning, single puffs counted: a boat at her
        /// mooring feels the puff, not the average.</summary>
        public static WindBand NightWorst(WeatherReadDef def, IWaveWindSource wind, int day, float secondsPerDay,
                                          out Vector2 hardest)
        {
            double perHour = secondsPerDay / 24.0;
            return Hardest(def, wind, day * (double)secondsPerDay + def.NightLookFromHour * perHour,
                           (day + 1) * (double)secondsPerDay + def.NightEndHour * perHour,
                           def.NightLookStepHours * perHour, out hardest);
        }

        /// <summary>What the air does to a fair wind at the moment he is asked: a short view comes before the
        /// winter's cold. Usual before <see cref="WeatherReadDef.AirFromDay"/>.</summary>
        public static WeatherAir AirNow(WeatherReadDef def, IEnvironmentService env, IGameClock clock)
        {
            if (clock.DayIndex + 1 < def.AirFromDay) return WeatherAir.Usual;
            if (env is IVisibilitySource sky && sky.VisibilityAt(clock.TotalSeconds) < def.ThickBelow) return WeatherAir.Thick;
            return clock.Season == Season.HardWinter ? WeatherAir.Winter : WeatherAir.Usual;
        }

        /// <summary>The line for a given day, from any wind source. Null when the asset has no words for
        /// the reading it got (the content tests forbid that).</summary>
        public static string LineFor(WeatherReadDef def, IWaveWindSource wind, int worldSeed, int day,
                                     float secondsPerDay, WeatherAir air = WeatherAir.Usual)
        {
            if (def == null || wind == null) return null;
            Reading reading = Read(def, wind, day, secondsPerDay);
            return Compose(def, in reading, worldSeed, day, air);
        }

        /// <summary>Read the day's wind: the morning look, the later look, and the outlook between them.</summary>
        public static Reading Read(WeatherReadDef def, IWaveWindSource wind, int day, float secondsPerDay)
        {
            double dayStart = (double)day * secondsPerDay;
            double secondsPerHour = secondsPerDay / 24.0;
            Vector2 now = Look(wind, dayStart + def.ReadHour * secondsPerHour, def, secondsPerHour);
            Vector2 later = Look(wind, dayStart + def.OutlookHour * secondsPerHour, def, secondsPerHour);

            float nowStrength = now.magnitude;
            float laterStrength = later.magnitude;
            WindBand nowBand = def.BandOf(nowStrength);
            WindBand laterBand = def.BandOf(laterStrength);
            WeatherOutlook outlook = OutlookOf(nowBand, laterBand, laterStrength - nowStrength, def.ChangeAtLeast);
            return new Reading(FromPointOf(now), nowStrength, laterStrength, nowBand, laterBand, outlook);
        }

        /// <summary>The wind averaged (as a vector) over the look window centred on <paramref name="centre"/>.</summary>
        public static Vector2 Look(IWaveWindSource wind, double centre, WeatherReadDef def, double secondsPerHour)
        {
            int n = Mathf.Max(1, def.LookSamples);
            double window = System.Math.Max(0.0, def.LookWindowHours) * secondsPerHour;
            if (n == 1 || window <= 0.0) return wind.WaveWindAt(centre).Wind;

            double step = window / (n - 1);
            double start = centre - window * 0.5;
            Vector2 sum = Vector2.zero;
            for (int i = 0; i < n; i++)
                sum += wind.WaveWindAt(start + step * i).Wind;
            return sum / n;
        }

        /// <summary>
        /// What the rest of the day means for a dory. Too much now is a day in harbour (easing or not);
        /// fair now but too much later is go early, home early; otherwise the trend decides.
        /// </summary>
        public static WeatherOutlook OutlookOf(WindBand now, WindBand later, float change, float changeAtLeast)
        {
            bool easing = change <= -changeAtLeast;
            bool building = change >= changeAtLeast;
            if (now >= WindBand.TooMuch) return easing ? WeatherOutlook.StayInEasing : WeatherOutlook.StayIn;
            if (later >= WindBand.TooMuch) return WeatherOutlook.HomeEarly;
            if (building) return WeatherOutlook.Building;
            if (easing) return WeatherOutlook.Easing;
            return WeatherOutlook.Holding;
        }

        /// <summary>
        /// The eighth of the compass the wind comes FROM. Core's wind vector points the way the wind
        /// BLOWS (toward), +y north and +x east, so the source is the opposite bearing. A dead calm (zero
        /// vector) reads as north; it only happens below the light-air edge, where the words do not lean
        /// on the direction.
        /// </summary>
        public static int FromPointOf(Vector2 windToward)
        {
            Vector2 from = -windToward;
            float bearing = Mathf.Atan2(from.x, from.y) * Mathf.Rad2Deg;   // clockwise from north
            if (bearing < 0f) bearing += 360f;
            return Mathf.FloorToInt((bearing + 22.5f) / 45f) % 8;
        }

        /// <summary>The words for a reading in this air: one now line and one outlook line, each picked by (seed, day).</summary>
        public static string Compose(WeatherReadDef def, in Reading reading, int worldSeed, int day,
                                     WeatherAir air = WeatherAir.Usual)
        {
            string[] nowPool = def.NowLines(reading.NowBand);
            string[] outlookPool = def.OutlookLines(reading.Outlook, air);
            if (nowPool.Length == 0 || outlookPool.Length == 0) return null;

            string now = nowPool[Pick(worldSeed, day, NowSalt, nowPool.Length)];
            string outlook = outlookPool[Pick(worldSeed, day, OutlookSalt, outlookPool.Length)];
            string from = CompassWord(def, reading.FromPoint);
            return now.Replace("{from}", from) + " " + outlook.Replace("{from}", from);
        }

        /// <summary>The asset's word for a compass point; empty when the asset has fewer than eight.</summary>
        public static string CompassWord(WeatherReadDef def, int point)
        {
            string[] words = def.CompassWords;
            return words != null && point >= 0 && point < words.Length && words[point] != null ? words[point] : "";
        }

        /// <summary>Which line of a pool of <paramref name="count"/> a day gets: a pure integer hash of
        /// (seed, day, salt), so it is the same on every machine and every time it is asked.</summary>
        public static int Pick(int worldSeed, int day, uint salt, int count)
        {
            if (count <= 1) return 0;
            unchecked
            {
                uint h = (uint)worldSeed * 0x27D4EB2Fu ^ (uint)day * 0x165667B1u ^ salt;
                h ^= h >> 15; h *= 0x85EBCA77u;
                h ^= h >> 13; h *= 0xC2B2AE3Du;
                h ^= h >> 16;
                return (int)(h % (uint)count);
            }
        }
    }
}
