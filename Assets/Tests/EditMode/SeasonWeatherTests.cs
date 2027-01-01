using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;
using HiddenHarbours.Environment;
using HiddenHarbours.Fishing;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>The weather has seasons.</b> After the first week, hard blows come mostly in late autumn and winter, fog
    /// mostly in spring and early summer, and summers are calmer. The figures the shipped numbers must give are
    /// the ones the chart of the year was agreed on.
    /// </summary>
    public class SeasonWeatherTests
    {
        const int Games = 500, Length = GameConfig.DefaultDaysPerSeason, Year = 4 * Length, Years = 2, Looks = 4;
        const float FogBelow = 0.65f;
        /// <summary>Drawn numbers spread evenly. A sample that walks by <see cref="WorldSeeds.After"/> meets the seeds
        /// that walk ends at a second time, and counts those games twice.</summary>
        const int BetweenDraws = 19_937;

        static readonly string[] Names = { "summer", "autumn", "winter", "spring" };
        // The agreed chart: gales begun in each week of the first year, a game's average; and foggy days a season,
        // nights counted (the first summer is a day short: its first week has its own fog).
        static readonly double[] ChartGales = { 1.00, 0.01, 0.07, 0.27, 0.52, 1.00, 0.95, 1.22, 1.19, 1.45, 1.35, 1.29, 0.83, 0.48, 0.32, 0.18 };
        static readonly double[] ChartFog = { 4.0, 4.0, 3.0, 5.0 }, ChartDory = { 27.9, 27.0, 26.3, 27.5 };
        // The winds the hulls' safe seas end at: canoe; kayak and scow; dory, punt; skiffs and inshore boats; the
        // bigger lobster boats. The ships are safe in any sea.
        static readonly float[] Limits = { 4f, 6f, 8f, 11f, 14f };

        readonly List<Object> _made = new List<Object>();

        static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>("Assets/_Project/Data/" + path);
        static GameConfig Config() => Load<GameConfig>("Config/GameConfig.asset");
        static WindProfile Law() => Load<WindProfileDef>("Wind/Wind_StPeters.asset").Profile;
        static double Hour => Config().SecondsPerHour;

        static WeatherSeeds WeatherOf(int seed, WeatherYear year)
        {
            WorldSeedSettings s = Config().WorldSeed;
            return new WeatherSeeds(seed, WorldSeeds.Authored, s.AuthoredWeatherDays * 24.0, s.SwellChangeOverHours, year);
        }

        static WeatherSeeds With(int seed) => WeatherOf(seed, Config().WeatherYear);
        static WeatherSeeds Without(int seed) => WeatherOf(seed, default);

        [SetUp]
        public void SetUp() => GameServices.Reset();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
            GameServices.Reset();
        }

        EnvironmentService World(NeighbourTalkFakes.Save save)
        {
            var go = new GameObject("season weather test");
            go.SetActive(false);
            _made.Add(go);
            var world = go.AddComponent<EnvironmentService>();
            var so = new SerializedObject(world);
            so.FindProperty("_config").objectReferenceValue = Config();
            so.FindProperty("_windProfileAsset").objectReferenceValue = Load<WindProfileDef>("Wind/Wind_StPeters.asset");
            so.ApplyModifiedPropertiesWithoutUndo();
            world.StandIn("region.st_peters");
            GameServices.Save = save;
            GameServices.Environment = world;
            return world;
        }

        static List<int> GameSeeds(EnvironmentService world, int count)
        {
            var seeds = new List<int>(count);
            for (int drawn = 1000; seeds.Count < count;) seeds.Add(world.FairSeed(drawn += BetweenDraws));
            return seeds;
        }

        /// <summary>Wind, sea and the thick air rain is made of, to the last bit. The fog has days of its own (FogDaysTests).</summary>
        static void AssertSameWeather(WeatherSeeds a, WeatherSeeds b, double fromHour, double toHour, string why)
        {
            WindProfile law = Law();
            GameConfig config = Config();
            for (double h = fromHour; h <= toHour; h += 0.5)
            {
                WeatherModel.Sample(h * Hour, a, config, law, out Vector2 wa, out SeaState sa, out _);
                WeatherModel.Sample(h * Hour, b, config, law, out Vector2 wb, out SeaState sb, out _);
                float va = WeatherModel.AirClarity(h * Hour, in a, config), vb = WeatherModel.AirClarity(h * Hour, in b, config);
                if (wa != wb || sa != sb || va != vb) Assert.Fail($"{why}: hour {h}, wind {wa} and {wb}, air {va} and {vb}");
            }
        }

        // ---- what does not change ----------------------------------------------------------------------

        [Test]
        public void TheFirstWeek_AndAGameWithTheAuthoredSeed_BlowAsTheyDid_AndSoDoesAYearThatChangesNothing()
        {
            var plain = new SeasonWeatherSettings
            {
                EarlySpring = SeasonWeather.None, HighSummer = SeasonWeather.None, TheTurn = SeasonWeather.None,
                HardWinter = SeasonWeather.None, FirstMonthStorm = 0f,
            };
            foreach (int seed in new[] { 1, 42, 2026, 900001, 7654321 })
            {
                AssertSameWeather(Without(seed), With(seed), 0, 7 * 24, $"seed {seed}, the first week");
                AssertSameWeather(Without(seed), WeatherOf(seed, new WeatherYear(plain, Length, Length)), 0, Year * 24, $"seed {seed}, 1, 1 and 0");
            }
            AssertSameWeather(WorldSeeds.Authored, With(WorldSeeds.Authored), 0, 2 * Year * 24, "a game older than the draw");
        }

        [Test]
        public void NoSeasonMovesTheSwell_NorThePotBoats_NorWhatTheyLand()
        {
            var climate = SwellClimateSettings.Default;
            float perDay = Config().SecondsPerDay;
            FishSpeciesRegistry.Reset();
            foreach (string guid in AssetDatabase.FindAssets("t:FishSpeciesDef", new[] { "Assets/_Project/Data" }))
                FishSpeciesRegistry.Register(AssetDatabase.LoadAssetAtPath<FishSpeciesDef>(AssetDatabase.GUIDToAssetPath(guid)));
            try
            {
                List<NpcPotDayDef> defs = AssetDatabase.FindAssets("t:NpcPotDayDef", new[] { "Assets/_Project/Data" })
                    .Select(g => AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(AssetDatabase.GUIDToAssetPath(g))).OrderBy(d => d.Id, StringComparer.Ordinal).ToList();
                GameConfig config = Config();
                NpcFleetLandingSource Boats(WeatherSeeds seeds) => new NpcFleetLandingSource(defs, () => seeds, _ => 0f, () => perDay,
                    (day, _) => GameCalendar.AtDay(day, config.DaysPerSeason, config.StartDayOfYear).Season);
                var landed = new double[4];
                foreach (int seed in new[] { 1, 42, 2026 })
                {
                    WeatherSeeds with = With(seed), without = Without(seed);
                    for (double t = 0; t < Year * (double)perDay; t += perDay / 8.0)
                    {
                        Assert.AreEqual(SwellMath.Direction(in climate, without, t, perDay), SwellMath.Direction(in climate, with, t, perDay));
                        Assert.AreEqual(SwellMath.Height(in climate, without, t, perDay), SwellMath.Height(in climate, with, t, perDay));
                    }
                    NpcFleetLandingSource a = Boats(without), b = Boats(with);
                    for (int day = 0; day < Year; day++)
                    {
                        var ra = new List<NpcFleetLanding>(); var rb = new List<NpcFleetLanding>();
                        a.LandingsOn(day, ra); b.LandingsOn(day, rb);
                        CollectionAssert.AreEqual(ra.Select(r => $"{r.Port} {r.SpeciesId} {r.Count} {r.Kg:0.000}"),
                                                  rb.Select(r => $"{r.Port} {r.SpeciesId} {r.Count} {r.Kg:0.000}"), $"seed {seed} day {day + 1}");
                        landed[day / Length] += rb.Sum(r => r.Kg) / 3.0;
                    }
                }
                TestContext.WriteLine("kg the pot boats land in a season, with seasons and without: " +
                                      string.Join(", ", landed.Select((kg, q) => $"{Names[q]} {kg:0}")));
            }
            finally { FishSpeciesRegistry.Reset(); }
        }

        // ---- how it changes ----------------------------------------------------------------------------

        [Test]
        public void TheNumbers_PassFromSeasonToSeason_AndNoDayIsTheDayTheyChange()
        {
            const double Step = 0.1;
            WeatherYear year = Config().WeatherYear;
            double written = Config().WorldSeed.AuthoredWeatherDays * 24.0;
            SeasonWeatherSettings s = Config().SeasonWeather;
            SeasonWeather was = year.At(0, written);
            float wind = 0f, storm = 0f, fog = 0f;
            for (double h = Step; h < 2 * Year * 24; h += Step)
            {
                SeasonWeather now = year.At(h, written);
                wind = Mathf.Max(wind, Mathf.Abs(now.Wind - was.Wind));
                storm = Mathf.Max(storm, Mathf.Abs(now.Storm - was.Storm));
                fog = Mathf.Max(fog, Mathf.Abs(now.Fog - was.Fog));
                was = now;
            }
            TestContext.WriteLine($"steepest in an hour: wind {wind / Step:0.0000}, storm {storm / Step:0.0000}, fog {fog / Step:0.0000}");
            Assert.Less(wind / Step, 0.02f);
            Assert.Less(storm / Step, 0.05f);
            Assert.Less(fog / Step, 0.01f);
            for (int q = 1; q < 9; q++)
            {
                Season season = GameCalendar.AtDay(q * Length + Length / 2, Length, Config().StartDayOfYear).Season;
                SeasonWeather middle = year.At((q * Length + Length / 2) * 24.0, written), meant = s.Of(season);
                Assert.AreEqual(meant.Wind, middle.Wind, 1e-4f, season.ToString());
                Assert.AreEqual(meant.Storm, middle.Storm, 1e-4f, season.ToString());
                Assert.AreEqual(meant.Fog, middle.Fog, 1e-4f, season.ToString());
            }
            Assert.AreEqual(1f, year.At(written, written).Storm);
            Assert.AreEqual(s.FirstMonthStorm, year.At(19 * 24, written).Storm - year.At((Year + 19) * 24, written).Storm, 1e-4f,
                "and only the first year has the first month's storms");
        }

        // ---- the year, over 500 games ------------------------------------------------------------------

        static string Row(IEnumerable<double> values, string format = "0.#")
        {
            double[] v = values.OrderBy(x => x).ToArray();
            return string.Join("/", new[] { v[0], v[v.Length / 20], v.Average(), v[v.Length * 19 / 20], v[v.Length - 1] }
                .Select(x => x.ToString(format, CultureInfo.InvariantCulture)));
        }

        static float Rain(float wind, float air) =>
            Mathf.Clamp01((WeatherModel.SeaState01(wind) - 0.3f) / 0.7f) * Mathf.Clamp01((0.65f - air) / 0.25f);

        sealed class Tally
        {
            public readonly double[] WeekGales = new double[16 * Years], WeekFog = new double[16 * Years];
            public readonly List<double>[] Gales = Lists(4 * Years), Fog = Lists(4 * Years), Rain = Lists(4 * Years), School = Lists(4 * Years), Income = Lists(4 * Years);
            public readonly List<double>[][] Work = Limits.Select(_ => Lists(4 * Years)).ToArray();
            public readonly List<double> MostIn = new List<double>(), MostInFirstMonth = new List<double>();
            public int InFirstMonth, TwoInFirstMonth, OnDayEightOrNine;
            public double Nearest = double.PositiveInfinity, Earliest = double.PositiveInfinity;
            static List<double>[] Lists(int n) => Enumerable.Range(0, n).Select(_ => new List<double>()).ToArray();
        }

        static Tally Count(IEnumerable<int> games, Func<int, WeatherSeeds> of)
        {
            var all = new Tally();
            GameConfig config = Config();
            WindProfile law = Law();
            WorldSeedSettings s = config.WorldSeed;
            FishSpeciesDef cod = Load<FishSpeciesDef>("Fish/AtlanticCod.asset");
            int hold = 3 * Load<HiddenHarbours.Boats.BoatHullDef>("Boats/Dory.asset").HoldUnits;
            foreach (int seed in games)
            {
                WeatherSeeds w = of(seed);
                double lastBlow = -99;
                int inRunning = 0, most = 0, mostEarly = 0, early = 0;
                float supply = 0f;
                for (int q = 0; q < 4 * Years; q++)
                {
                    double gales = 0, fog = 0, rain = 0, school = 0, income = 0;
                    var work = new double[Limits.Length];
                    for (int day = q * Length; day < (q + 1) * Length; day++)
                    {
                        Season season = GameCalendar.AtDay(day, config.DaysPerSeason, config.StartDayOfYear).Season;
                        int foggy = 0;
                        for (int look = 0; look < 24 * Looks; look++)
                        {
                            double h = day * 24 + look / (double)Looks;
                            WeatherModel.Sample(h * Hour, w, config, law, out Vector2 blows, out _, out float view);
                            float wind = blows.magnitude;
                            if (wind >= s.GaleAt)
                            {
                                if (h - lastBlow > 12)
                                {
                                    gales++;
                                    all.WeekGales[day / 7]++;
                                    if (day < Length)
                                    {
                                        if (day >= 7) { early++; all.Earliest = Math.Min(all.Earliest, h / 24 + 1); all.Nearest = Math.Min(all.Nearest, h - lastBlow); }
                                        if (day == 7 || day == 8) all.OnDayEightOrNine++;
                                    }
                                }
                                lastBlow = h;
                            }
                            if (Rain(wind, WeatherModel.AirClarity(h * Hour, w, config)) >= 0.15f) rain += 1.0 / Looks;
                            if (view < FogBelow) foggy++;
                            if (look < 6 * Looks || look >= 20 * Looks) continue;
                            school += FishSchoolMath.AppearanceChance01(WeatherModel.SeaState01(wind), season, config.FishSchools) / (14.0 * Looks * Length);
                        }
                        if (foggy >= 3 * Looks) { fog++; all.WeekFog[day / 7]++; }
                        for (int k = 0; k < Limits.Length; k++)
                        {
                            WorldSeedSettings hull = s;
                            hull.DoryStaysInAt = Limits[k];
                            bool can = SeedWeather.DoryWorks(day, in w, in law, in hull);
                            if (can) work[k]++;
                            if (Limits[k] != s.DoryStaysInAt) continue;
                            inRunning = can ? 0 : inRunning + 1;
                            most = Math.Max(most, inRunning);
                            if (day < Length) mostEarly = most;
                            // three loads of cod to the island's counter on every day she can go
                            if (can) income += SellPricing.RunningTotal(cod.BaseValue, cod.SupplyElasticity, supply, hold,
                                config.MarketDemandStPetersStore, config.MarketPriceLevelStPetersStore);
                            supply = MarketMath.SettleSupplyDaily(supply + (can ? hold : 0), config.MarketDailyRecovery);
                        }
                    }
                    all.Gales[q].Add(gales); all.Fog[q].Add(fog); all.Rain[q].Add(rain); all.School[q].Add(school); all.Income[q].Add(income);
                    for (int k = 0; k < Limits.Length; k++) all.Work[k][q].Add(work[k]);
                }
                all.MostIn.Add(most); all.MostInFirstMonth.Add(mostEarly);
                if (early > 0) all.InFirstMonth++;
                if (early > 1) all.TwoInFirstMonth++;
            }
            for (int i = 0; i < all.WeekGales.Length; i++) { all.WeekGales[i] /= all.MostIn.Count; all.WeekFog[i] /= all.MostIn.Count; }
            return all;
        }

        static string Table(string head, Tally t)
        {
            string Weeks(double[] v) => string.Join(" ", v.Select(x => x.ToString("0.00", CultureInfo.InvariantCulture)));
            var b = new StringBuilder(head + "; least/one in twenty below/mean/one in twenty above/most\n");
            for (int q = 0; q < 4 * Years; q++)
            {
                b.AppendLine($"  year {q / 4 + 1} {Names[q % 4]}: gales {Row(t.Gales[q], "0.0")}; foggy days {Row(t.Fog[q], "0.0")}; hours of rain {Row(t.Rain[q], "0.0")}; " +
                             $"chance of a school {Row(t.School[q], "0.000")}; cod money {Row(t.Income[q], "0")}");
                b.AppendLine("    days of 28 a hull can work, by the wind that keeps her in: " +
                             string.Join("; ", Limits.Select((l, k) => $"{l:0}: {Row(t.Work[k][q], "0.0")}")));
            }
            b.AppendLine("  gales by week " + Weeks(t.WeekGales));
            b.AppendLine("  fog by week " + Weeks(t.WeekFog));
            b.AppendLine($"  days 8 to 28: a gale in {t.InFirstMonth} games, two or more in {t.TwoInFirstMonth}, on day 8 or 9 in {t.OnDayEightOrNine}; earliest day {t.Earliest:0.0}; nearest to the last {t.Nearest / 24:0.0} days");
            b.AppendLine($"  most days running a dory stays in: {Row(t.MostIn)}; games by that: {string.Join(" ", Enumerable.Range(0, 6).Select(n => t.MostIn.Count(m => (int)m == n)))}; in the first month {Row(t.MostInFirstMonth)}");
            return b.ToString();
        }

        [Test]
        public void FiveHundredGames_TwoYearsOfEach_AreTheChartThatWasAgreed_AndFairToPlay()
        {
            EnvironmentService world = World(new NeighbourTalkFakes.Save());
            List<int> games = GameSeeds(world, Games);
            Tally now = Count(games, With);
            TestContext.WriteLine(Table("WITH SEASONS", now));
            TestContext.WriteLine("  seeds " + string.Join(" ", games));

            for (int week = 0; week < 16; week++)
                Assert.AreEqual(ChartGales[week], now.WeekGales[week], 0.15, "gales in week " + (week + 1));
            for (int q = 0; q < 4; q++)
            {
                Assert.AreEqual(now.Fog[q].Min(), now.Fog[q].Max(), "as many foggy days in every game, " + Names[q]);
                Assert.AreEqual(ChartFog[q], now.Fog[q + 4].Average(), 1e-6, "foggy days, " + Names[q]);
                Assert.AreEqual(ChartDory[q], now.Work[2][q].Average(), 0.3, "a dory's days, " + Names[q]);
            }
            Assert.That(now.InFirstMonth, Is.InRange(Games * 28 / 100, Games * 39 / 100), "about one game in three has a gale in weeks 2 to 4");
            Assert.AreEqual(Games, games.Distinct().Count(), "and every one of them is another game");
            Assert.AreEqual(0, now.OnDayEightOrNine);
            Assert.GreaterOrEqual(now.Nearest, 7 * 24.0, "not two gales within a week in the first month");
            Assert.LessOrEqual(now.MostIn.Max(), 3, "never kept in longer");
            Assert.GreaterOrEqual(now.Work[2].Min(q => q.Min()), 20, "every month leaves a dory three weeks of work");
            for (int y = 0; y < Years; y++)
            {
                Assert.Greater(now.Gales[y * 4 + 2].Average(), 2 * now.Gales[y * 4].Average(), "winter blows harder than summer");
                Assert.Greater(now.Fog[y * 4 + 3].Average(), 1.4 * now.Fog[y * 4 + 2].Average(), "spring is foggier than winter");
            }
        }

        [Test]
        public void TheSameTable_WithoutSeasons_ToCompare()
        {
            EnvironmentService world = World(new NeighbourTalkFakes.Save());
            WindProfile law = Law();
            WorldSeedSettings s = Config().WorldSeed;
            var games = new List<int>();
            for (int drawn = 1000; games.Count < Games;)
            {
                drawn += BetweenDraws;
                int seed = drawn;
                while (!SeedWeather.WillDo(Without(seed), in law, in s, Length)) seed = WorldSeeds.After(seed);
                games.Add(seed);
            }
            Tally was = Count(games, Without);
            TestContext.WriteLine(Table("WITHOUT SEASONS", was));
            Assert.Less(Math.Abs(was.Gales[1].Average() - was.Gales[3].Average()), 0.5, "without them spring blows as autumn does");
        }

        // ---- what is said of it ------------------------------------------------------------------------

        /// <summary>Asked at any hour of a day whose wind is fair, in fog he says he can't see far and to leave the dory,
        /// in winter he speaks of the cold, and of a wind that is coming he always warns. Of the night, of a wind that is here
        /// and of one that is past he says in fog what he always said, whole, and that he can't see far. On a clear day of the other
        /// seasons, and all the first week, he says what he always said. Asked every two minutes of a fog.</summary>
        [Test]
        public void Basil_CallsNoThickAirAndNoWinterDayFair_AndTheFirstWeekKeepsItsWords([Values(1, 42, 2026, 900001, 7654321, 3749156, 339929)] int drawn)
        {
            var save = new NeighbourTalkFakes.Save();
            EnvironmentService world = World(save);
            save.Data.WorldSeed = world.FairSeed(drawn);
            var clock = new NeighbourTalkFakes.Clock { Config = Config() };
            GameServices.Clock = clock;
            var basil = Load<WeatherReadDef>("NPCs/Dialogue/BasilWeatherRead.asset");
            int thick = 0, winter = 0, usual = 0, evening = 0;
            const int looks = 30;
            for (clock.Day = 0; clock.Day < Year; clock.Day++)
                for (int look = 5 * looks; look <= 23 * looks; look++)
                {
                    clock.Hour = look / (float)looks;
                    if (look % looks != 0 && world.VisibilityAt(clock.TotalSeconds) >= FogBelow) continue;
                    string said = WeatherRead.TodayLine(basil);
                    string always = WeatherRead.LineAt(basil, world, world.WorldSeed, clock.TotalSeconds, Config().SecondsPerDay);
                    bool ofTheDay = always == WeatherRead.LineFor(basil, world, world.WorldSeed, clock.Day, Config().SecondsPerDay);
                    string where = $"seed {world.WorldSeed} day {clock.Day + 1} hour {clock.Hour}: '{said}'";
                    bool fog = world.VisibilityAt(clock.TotalSeconds) < FogBelow, cold = clock.Season == Season.HardWinter;
                    if (clock.Day < 7 || (!fog && !cold)) { usual++; Assert.AreEqual(always, said, where); continue; }
                    if (!ofTheDay)
                    {
                        if (fog) { evening++; Assert.IsNull(WeatherReadTests.LeavesOutTonight(basil, said, always), where); }
                        else Assert.AreEqual(always, said, where);
                        continue;
                    }
                    if (fog) thick++; else winter++;
                    WeatherOutlook outlook = WeatherRead.Read(basil, world, clock.Day, Config().SecondsPerDay).Outlook;
                    Assert.IsNull(WeatherReadTests.LeavesOut(said, outlook, fog ? WeatherAir.Thick : WeatherAir.Winter), where);
                    foreach (string word in Fair) StringAssert.DoesNotContain(word, said, where);
                }
            TestContext.WriteLine($"seed {world.WorldSeed}: of the day in fog {thick}, of the night or a hard wind in fog {evening}, winter {winter}, as ever {usual}");
            Assert.Greater(thick, 500);
            Assert.Greater(evening, 100);
            Assert.Greater(winter, 100);
            Assert.Greater(usual, 200);
        }

        static readonly string[] Fair = { "Fair for", "good day to row", "enjoy it", "lovely row", "fit for rowing" };

        /// <summary>Two games once had him send a man out in fog under a rising wind. Every foggy day of sixty games'
        /// first year, each half hour of it: whatever the wind will do, or does by
        /// night, he sends nobody.</summary>
        [Test]
        public void Basil_SendsNobodyOutInFog_WhateverTheWindWillDo_InSixtyGames()
        {
            var save = new NeighbourTalkFakes.Save();
            EnvironmentService world = World(save);
            var clock = new NeighbourTalkFakes.Clock { Config = Config() };
            GameServices.Clock = clock;
            var basil = Load<WeatherReadDef>("NPCs/Dialogue/BasilWeatherRead.asset");
            float perDay = Config().SecondsPerDay;
            var inFog = new Dictionary<WeatherOutlook, int>();
            int nights = 0;
            int drawn = 1000;
            for (int game = 0; game < 60; game++)
            {
                save.Data.WorldSeed = world.FairSeed(drawn += 19_937);
                for (clock.Day = 7; clock.Day < Year; clock.Day++)
                {
                    if (!Config().FogDays.TrySpell(clock.Day, world.WeatherSeeds, Config().DaysPerSeason, Config().StartDayOfYear, out _)) continue;
                    for (clock.Hour = 5f; clock.Hour <= 23f; clock.Hour += 0.5f)
                    {
                        if (world.VisibilityAt(clock.TotalSeconds) >= FogBelow) continue;
                        string always = WeatherRead.LineAt(basil, world, world.WorldSeed, clock.TotalSeconds, perDay);
                        string said = WeatherRead.TodayLine(basil), where = $"seed {world.WorldSeed} day {clock.Day + 1} hour {clock.Hour}: '{said}'";
                        if (always != WeatherRead.LineFor(basil, world, world.WorldSeed, clock.Day, perDay))
                        {
                            nights++;
                            Assert.IsNull(WeatherReadTests.LeavesOutTonight(basil, said, always), where);
                            continue;
                        }
                        WeatherOutlook outlook = WeatherRead.Read(basil, world, clock.Day, perDay).Outlook;
                        inFog.TryGetValue(outlook, out int n);
                        inFog[outlook] = n + 1;
                        Assert.IsNull(WeatherReadTests.LeavesOut(said, outlook, WeatherAir.Thick), where);
                        foreach (string word in Fair) StringAssert.DoesNotContain(word, said, where);
                    }
                }
            }
            TestContext.WriteLine(string.Join(", ", inFog.Select(o => $"{o.Key} {o.Value}")) + $", of the night or a hard wind {nights}");
            Assert.Greater(nights, 300);
            CollectionAssert.IsSubsetOf(new[] { WeatherOutlook.Building, WeatherOutlook.HomeEarly }, inFog.Keys);
        }

        /// <summary>Basil names the wind of the hour he speaks for and how the day turns: every morning of two years,
        /// in other games than the authored, against the world as it stands at those hours.</summary>
        [Test]
        public void BasilsWords_AreTrue_AllTheYearRound([Values(1, 42, 2026, 900001, 7654321)] int drawn)
        {
            var save = new NeighbourTalkFakes.Save();
            EnvironmentService world = World(save);
            save.Data.WorldSeed = world.FairSeed(drawn);
            Assert.AreNotEqual(WorldSeeds.Authored, world.WorldSeed);
            var basil = Load<WeatherReadDef>("NPCs/Dialogue/BasilWeatherRead.asset");
            float perDay = Config().SecondsPerDay;
            var said = new Dictionary<string, int[]>();
            Vector2 Round(double hour)
            {
                Vector2 sum = Vector2.zero;
                for (int i = 0; i < basil.LookSamples; i++)
                    sum += world.WaveWindAt((hour - basil.LookWindowHours * 0.5 + basil.LookWindowHours * i / (basil.LookSamples - 1.0)) * Hour).Wind;
                return sum / basil.LookSamples;
            }
            for (int day = 0; day < Years * Year; day++)
            {
                Vector2 now = Round(day * 24 + basil.ReadHour), later = Round(day * 24 + basil.OutlookHour);
                WindBand band = basil.BandOf(now.magnitude);
                WeatherOutlook turns = WeatherRead.OutlookOf(band, basil.BandOf(later.magnitude), later.magnitude - now.magnitude, basil.ChangeAtLeast);
                string from = WeatherRead.CompassWord(basil, WeatherRead.FromPointOf(now));
                string line = WeatherRead.LineFor(basil, world, world.WorldSeed, day, perDay);
                Assert.IsTrue(basil.NowLines(band).Any(n => basil.OutlookLines(turns).Any(o => line == n.Replace("{from}", from) + " " + o)),
                    $"seed {world.WorldSeed} day {day + 1}: '{line}' is not {band}, {turns}, from the {from}");
                string kind = band + " " + turns;
                if (!said.TryGetValue(kind, out int[] bySeason)) said[kind] = bySeason = new int[4];
                bySeason[day / Length % 4]++;
            }
            TestContext.WriteLine($"seed {world.WorldSeed}: what he says, days in summer/autumn/winter/spring of two years\n" +
                                  string.Join("\n", said.OrderBy(p => p.Key).Select(p => $"  {p.Key}: {string.Join("/", p.Value)}")));
        }
    }
}