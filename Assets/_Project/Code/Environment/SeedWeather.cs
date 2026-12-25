using HiddenHarbours.Core;

namespace HiddenHarbours.Environment
{
    /// <summary>
    /// What a seed's weather holds over the seasons ahead, read off the same law that blows it: how many days
    /// running a dory is kept in, and whether every season has its gale. Pure in (seeds, law, settings).
    /// </summary>
    public static class SeedWeather
    {
        /// <summary>Looks per in-game hour. The gusts turn over in 0.4 h.</summary>
        public const int LooksPerHour = 2;

        /// <summary>Will this weather do for a new game? Stops at the first fault.</summary>
        public static bool WillDo(in WeatherSeeds seeds, in WindProfile law, in WorldSeedSettings s, int daysPerSeason)
        {
            int inRunning = 0, days = daysPerSeason * s.SeasonsJudged;
            bool gale = false;
            for (int day = 0; day < days; day++)
            {
                inRunning = DoryWorks(day, in seeds, in law, in s) ? 0 : inRunning + 1;
                if (inRunning > s.MostDaysIn) return false;
                gale = gale || Blows(day, s.GaleAt, in seeds, in law);
                if ((day + 1) % daysPerSeason != 0) continue;
                if (!gale) return false;
                gale = false;
            }
            return true;
        }

        /// <summary>Does the working day hold enough hours together, puffs and all, below the wind that keeps a
        /// dory in?</summary>
        public static bool DoryWorks(int day, in WeatherSeeds seeds, in WindProfile law, in WorldSeedSettings s)
        {
            double start = day * 24.0;
            int from = Round(s.WorkFromHour), to = Round(s.WorkToHour);
            int need = Round(s.WorkHoursTogether), fair = 0;
            for (int look = from; look <= to; look++)
            {
                if (WeatherModel.WindStrength(start + look / (double)LooksPerHour, in seeds, in law) >= s.DoryStaysInAt)
                {
                    fair = 0;
                    if (to - look <= need) return false;
                }
                else if (++fair > need) return true;
            }
            return false;
        }

        /// <summary>Does the wind reach a strength on this day?</summary>
        public static bool Blows(int day, float strength, in WeatherSeeds seeds, in WindProfile law)
        {
            double start = day * 24.0;
            for (int look = 0; look < 24 * LooksPerHour; look++)
                if (WeatherModel.WindStrength(start + look / (double)LooksPerHour, in seeds, in law) >= strength)
                    return true;
            return false;
        }

        private static int Round(float hours) => (int)(hours * LooksPerHour + 0.5f);
    }
}
