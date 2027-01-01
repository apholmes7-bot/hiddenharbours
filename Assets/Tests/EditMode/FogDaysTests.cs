using System.Collections.Generic;
using System.Linq;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>The foggy days: one morning in the first week, about one day in seven after it, nights counted, and
    /// none of them moving the wind or the air that rain is made of.</summary>
    public class FogDaysTests
    {
        const float FogBelow = 0.65f;
        const int Length = GameConfig.DefaultDaysPerSeason, Year = 4 * Length, Looks = 12;
        static readonly int[] Seeds = { 1, 42, 2026, 12345, 99991, 339929, 900001, 3749156, 7654321, 24680135 };

        GameConfig _config;

        [SetUp]
        public void SetUp() => _config = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset"));

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        WeatherSeeds Of(int seed) => new WeatherSeeds(seed, WorldSeeds.Authored, _config.WorldSeed.AuthoredWeatherDays * 24.0,
                                                      _config.WorldSeed.SwellChangeOverHours, _config.WeatherYear);

        float View(in WeatherSeeds of, double hours)
        {
            double at = hours * _config.SecondsPerHour;
            return WeatherModel.View(at, in of, _config, WeatherModel.AirClarity(at, in of, _config));
        }

        List<float> FoggyHours(in WeatherSeeds of, int day)
        {
            var hours = new List<float>();
            for (int i = 0; i < 24 * Looks; i++)
                if (View(in of, day * 24.0 + i / (double)Looks) < FogBelow) hours.Add(i / (float)Looks);
            return hours;
        }

        [Test]
        public void TheFirstWeek_HasOneFoggyMorning_TheFifth_GoneByTwentyPastEight_InEveryGame()
        {
            foreach (int seed in Seeds)
            {
                WeatherSeeds of = Of(seed);
                for (int day = 0; day < 7; day++)
                {
                    List<float> fog = FoggyHours(in of, day);
                    if (seed == Seeds[0])
                        TestContext.WriteLine($"day {day + 1}: " + (fog.Count == 0 ? "no fog" : $"fog {fog[0]:0.00} to {fog[fog.Count - 1]:0.00}"));
                    if (day != 4) { Assert.IsEmpty(fog, $"seed {seed} day {day + 1}"); continue; }
                    Assert.That(fog[0], Is.InRange(1.5f, 3.5f), "it comes in the night");
                    Assert.That(fog[fog.Count - 1], Is.InRange(8f, 8.4f), "and is gone by about 08:20");
                    Assert.AreEqual(Looks * (fog[fog.Count - 1] - fog[0]) + 1, fog.Count, 0.01, "in one piece");
                }
            }
        }

        [Test]
        public void AfterIt_AboutOneDayInSevenIsFoggy_NightsAndAll_InEverySeasonOfEveryGame()
        {
            int startOfYear = _config.StartDayOfYear;
            var all = new List<int>();
            foreach (int seed in Seeds)
            {
                WeatherSeeds of = Of(seed);
                var counts = new List<string>();
                for (int part = 0; part < 8; part++)
                {
                    int meant = 0, foggy = 0;
                    for (int day = part * Length; day < (part + 1) * Length; day++)
                    {
                        if (day < 7) continue;
                        bool has = _config.FogDays.TrySpell(day, in of, _config.DaysPerSeason, startOfYear, out FogSpell spell);
                        List<float> seen = FoggyHours(in of, day);
                        Assert.AreEqual(has, seen.Count > 0, $"seed {seed} day {day + 1}: fog only on its own days, by day or by night");
                        if (!has) continue;
                        meant++;
                        if (seen.Count >= 3 * Looks) foggy++;
                        Assert.That(spell.FromHour, Is.InRange(0f, 24f));
                        Assert.That(spell.ToHour, Is.InRange(spell.FromHour, 24f), "it never runs past midnight");
                    }
                    Season season = GameCalendar.AtDay(part * Length, _config.DaysPerSeason, startOfYear).Season;
                    Assert.AreEqual(meant, foggy, "each lies three hours at least");
                    if (part > 0) { Assert.AreEqual(_config.FogDays.DaysIn(season), foggy, $"seed {seed} {season}"); all.Add(foggy); }
                    counts.Add($"{season} {foggy}");
                }
                TestContext.WriteLine($"seed {seed}: " + string.Join(", ", counts));
            }
            Assert.That(all.Average(), Is.InRange(3.5, 4.5), "one in seven");
        }

        [Test]
        public void TheSameGame_HasTheSameFog_AndAnotherGameOtherDays()
        {
            WeatherSeeds a = Of(42), again = Of(42), b = Of(43);
            string Days(WeatherSeeds of) => string.Join(" ", Enumerable.Range(7, Year).Where(d =>
                _config.FogDays.TrySpell(d, in of, _config.DaysPerSeason, _config.StartDayOfYear, out _)));
            Assert.AreEqual(Days(a), Days(again));
            Assert.AreNotEqual(Days(a), Days(b));
            for (double h = 0; h < Year * 24; h += 1.7) Assert.AreEqual(View(in a, h), View(in again, h));
        }

        [Test]
        public void TheFog_MovesNoWind_AndNoneOfTheAirRainIsMadeOf()
        {
            WeatherSeeds of = Of(2026);
            var law = AssetDatabase.LoadAssetAtPath<WindProfileDef>("Assets/_Project/Data/Wind/Wind_StPeters.asset").Profile;
            var was = new List<(Vector2, float)>();
            void Each(System.Action<Vector2, float, float> seen)
            {
                for (double h = 0; h < Year * 24; h += 0.5)
                {
                    double at = h * _config.SecondsPerHour;
                    WeatherModel.Sample(at, of, _config, law, out Vector2 wind, out _, out float view);
                    seen(wind, WeatherModel.AirClarity(at, in of, _config), view);
                }
            }
            Each((wind, air, _) => was.Add((wind, air)));
            FogDaySettings f = _config.FogDays;
            f.EarlySpring = f.HighSummer = f.TheTurn = f.HardWinter = Length;
            f.FirstWeek = Enumerable.Range(1, 7).Select(d => new FogSpell(d, 0f, 24f, 1f)).ToArray();
            int i = 0, fog = 0;
            Each((wind, air, view) => { Assert.AreEqual(was[i++], (wind, air)); if (view < FogBelow) fog++; });
            Assert.Greater(fog, Year, "though it is foggy every day now");
        }

        [Test]
        public void ThickAirAlone_IsAHaze_NeverFog_ButStillDimsTheSky()
        {
            FogDaySettings f = _config.FogDays;
            for (float air = 0f; air <= 1f; air += 0.05f)
            {
                Assert.GreaterOrEqual(f.View01(0f, air), FogBelow);
                var rain = new EnvironmentSample(Vector2.zero, Vector2.zero, 0f, default, f.View01(0f, air), 0f, air);
                Assert.AreEqual(Mathf.Min(air, f.View01(0f, air)), rain.SkyClarity, 1e-5f);
            }
            var fog = new EnvironmentSample(Vector2.zero, Vector2.zero, 0f, default, 0.4f, 0f, 0.9f);
            Assert.AreEqual(0.4f, fog.SkyClarity, 1e-5f, "fog hides the sun too");
            Assert.AreEqual(0.9f, fog.AirClarity, 1e-5f, "and it is no rain");
        }
    }
}
