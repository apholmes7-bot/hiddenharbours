using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The wind, the thick air, the rain and the thunder of whole years, a line a day, as they blew before fog was
    /// taken out of the thick air (<c>Fixtures/weather-before-fog-days.csv</c>): not a half hour of them has moved.</summary>
    public class LocalWeatherLedgerTests
    {
        const string LedgerPath = "Assets/Tests/EditMode/Fixtures/weather-before-fog-days.csv";
        const int Days = 4 * GameConfig.DefaultDaysPerSeason, Looks = 48;
        static readonly int[] Seeds = { 12345, 1, 42, 2026, 900001, 7654321 };

        static T Load<T>(string path) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>("Assets/_Project/" + path);

        static float ThickAir(double seconds, in WeatherSeeds seeds, GameConfig config, WindProfile law)
        {
            return WeatherModel.AirClarity(seconds, in seeds, config);
        }

        static IEnumerable<string> Ledger()
        {
            var config = Load<GameConfig>("Data/Config/GameConfig.asset");
            WindProfile law = Load<WindProfileDef>("Data/Wind/Wind_StPeters.asset").Profile;
            var thunder = Resources.Load<StormLightningDef>("Weather/StormLightning");
            WorldSeedSettings s = config.WorldSeed;
            foreach (int seed in Seeds)
            {
                var seeds = new WeatherSeeds(seed, WorldSeeds.Authored, s.AuthoredWeatherDays * 24.0, s.SwellChangeOverHours, config.WeatherYear);
                for (int day = 0; day < Days; day++)
                {
                    uint blows = 2166136261, thick = 2166136261;
                    int gale = 0, rain = 0, storm = 0;
                    double east = 0, north = 0, clear = 0;
                    for (int look = 0; look < Looks; look++)
                    {
                        double at = (day * 24.0 + look * 24.0 / Looks) * config.SecondsPerHour;
                        Vector2 wind = WeatherModel.SampleWind(at, seeds, config.SecondsPerDay / 24.0, law);
                        float air = ThickAir(at, in seeds, config, law), ms = wind.magnitude;
                        float falls = AmbientParticleMath.RainIntensity(air, WeatherModel.SeaState01(ms), 0f, 1f, 0.65f, 0.40f, 0.30f);
                        unchecked
                        {
                            blows = (((blows * 16777619) ^ (uint)BitConverter.SingleToInt32Bits(wind.x)) * 16777619) ^ (uint)BitConverter.SingleToInt32Bits(wind.y);
                            thick = (thick * 16777619) ^ (uint)BitConverter.SingleToInt32Bits(air);
                        }
                        east += wind.x / Looks; north += wind.y / Looks; clear += air / Looks;
                        if (ms >= s.GaleAt) gale++;
                        if (falls > 0.01f) rain++;
                        if (LightningMath.Storm01(falls, ms, thunder) > 0f) storm++;
                    }
                    yield return string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4},{5:0.0000},{6:0.0000},{7:0.0000},{8:x8},{9:x8}",
                                               seed, day + 1, gale, rain, storm, east, north, clear, blows, thick);
                }
            }
        }

        /// <summary>The hours and the day's means must agree; the last two columns are every bit of them, and how many days
        /// differ there is only written down, as another machine may round its sines another way.</summary>
        [Test]
        public void WindGaleRainAndThunder_AreAsTheyWere_HalfHourByHalfHour()
        {
            string dump = System.Environment.GetEnvironmentVariable("HH_WEATHER_LEDGER");
            if (!string.IsNullOrEmpty(dump))
            {
                File.WriteAllLines(dump, Ledger());
                Assert.Inconclusive("written, not compared");
            }
            string[] before = File.ReadAllLines(LedgerPath);
            int at = 0, bits = 0, rain = 0;
            foreach (string line in Ledger())
            {
                string[] was = before[at++].Split(','), now = line.Split(',');
                for (int c = 0; c < 5; c++) Assert.AreEqual(was[c], now[c], line);
                for (int c = 5; c < 8; c++)
                    Assert.AreEqual(double.Parse(was[c], CultureInfo.InvariantCulture), double.Parse(now[c], CultureInfo.InvariantCulture), 0.0011, line);
                if (was[8] != now[8] || was[9] != now[9]) bits++;
                rain += int.Parse(now[3], CultureInfo.InvariantCulture);
            }
            Assert.AreEqual(before.Length, at);
            Assert.Greater(rain, 0, "it must have rained");
            TestContext.WriteLine($"{at} days compared, {bits} of them not the same to the last bit");
        }
    }
}
