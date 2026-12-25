using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;
using HiddenHarbours.Environment;
using HiddenHarbours.Fishing;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools.Constraints;
using Is = NUnit.Framework.Is;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// <b>Every game its own seed.</b> A New Game draws one and its save keeps it; a load brings it back; no game
    /// leaves its seed to the next. The first week blows the weather it was written on in all of them, the game's
    /// own from the eighth day without a jump, and no game is given weather that keeps a dory in for long or an
    /// autumn or winter without a gale. The seasons themselves: <see cref="SeasonWeatherTests"/>.
    /// </summary>
    public class WorldSeedTests
    {
        const int Games = 500, Year = 4 * GameConfig.DefaultDaysPerSeason;
        /// <summary>Drawn numbers spread evenly. A sample that walks by <see cref="WorldSeeds.After"/> meets the seeds
        /// that walk ends at a second time, and counts those games twice.</summary>
        const int BetweenDraws = 19_937;
        const string Island = "region.st_peters", Creek = "region.nine_mile_creek";

        readonly List<Object> _made = new List<Object>();
        string _dir, _file, _fixedBefore;
        IDisposable _drawing;

        static GameConfig Config() => AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
        static WindProfileDef IslandWind() => AssetDatabase.LoadAssetAtPath<WindProfileDef>("Assets/_Project/Data/Wind/Wind_StPeters.asset");

        sealed class Clock : IGameClock
        {
            public double At;
            public double TotalSeconds => At;
            public GameTime Now => new GameTime(At);
            public Season Season => Season.HighSummer;
            public int Year => 1;
            public int DayIndex => (int)(At / Config().SecondsPerDay);
            public int DayOfSeason => DayIndex + 1;
            public Weekday Weekday => (Weekday)(DayIndex % 7);
            public bool IsMarketDay => false;
            public float HourOfDay => (float)(At / Config().SecondsPerDay % 1.0 * 24.0);
            public float DayFraction => HourOfDay / 24f;
            public bool IsPaused { get; set; }
            public float TimeScale { get; set; } = 1f;
        }

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "hh_world_seed_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_dir);
            _file = Path.Combine(_dir, SaveStore.DefaultFileName);
            _fixedBefore = System.Environment.GetEnvironmentVariable(WorldSeeds.FixedSeedVariable);
            System.Environment.SetEnvironmentVariable(WorldSeeds.FixedSeedVariable, null);
            _drawing = WorldSeeds.Unfixed();
            GameServices.Reset();
            ShellFlow.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
            GameServices.Reset();
            ShellFlow.Reset();
            _drawing.Dispose();
            System.Environment.SetEnvironmentVariable(WorldSeeds.FixedSeedVariable, _fixedBefore);
            Directory.Delete(_dir, recursive: true);
        }

        T Make<T>() where T : Component
        {
            var go = new GameObject("world seed test");
            go.SetActive(false);
            _made.Add(go);
            return go.AddComponent<T>();
        }

        EnvironmentService World()
        {
            var world = Make<EnvironmentService>();
            var so = new SerializedObject(world);
            so.FindProperty("_config").objectReferenceValue = Config();
            so.FindProperty("_windProfileAsset").objectReferenceValue = IslandWind();
            so.ApplyModifiedPropertiesWithoutUndo();
            world.StandIn(Island);
            GameServices.Environment = world;
            return world;
        }

        SaveService Open(string path)
        {
            var save = Make<SaveService>();
            save.Open(path);
            GameServices.Save = save;
            return save;
        }

        static WeatherSeeds WeatherOf(int seed)
        {
            WorldSeedSettings s = Config().WorldSeed;
            return new WeatherSeeds(seed, WorldSeeds.Authored, s.AuthoredWeatherDays * 24.0, s.SwellChangeOverHours, Config().WeatherYear);
        }

        /// <summary>The seeds of so many new games: drawn numbers, each taken through the game's own judgement.</summary>
        static List<int> GameSeeds(EnvironmentService world, int count)
        {
            var seeds = new List<int>(count);
            for (int drawn = 1000; seeds.Count < count;) seeds.Add(world.FairSeed(drawn += BetweenDraws));
            return seeds;
        }

        static double Hour => Config().SecondsPerHour;

        // ---- one game, one seed ------------------------------------------------------------------------

        [Test]
        public void ANewGame_DrawsItsSeed_BeforeAnythingIsRead_AndItsSaveHoldsIt()
        {
            EnvironmentService world = World();
            SaveService save = Open(_file);
            Assert.AreEqual(WorldSeeds.Authored, world.WorldSeed, "no game yet: the authored world");
            var seen = new HashSet<int>();
            for (int i = 0; i < 6; i++)
            {
                ShellFlow.EnterTitle();
                int atLoad = 0;
                void Loaded(GameLoaded _) => atLoad = world.WorldSeed;
                EventBus.Subscribe<GameLoaded>(Loaded);
                try { ShellFlow.StartNewGame(); }
                finally { EventBus.Unsubscribe<GameLoaded>(Loaded); }
                int seed = save.Current.WorldSeed;
                Assert.That(seed, Is.InRange(1, WorldSeeds.DrawnBelow - 1));
                Assert.AreEqual(seed, atLoad, "the world is on the new seed when the game says it is loaded");
                Assert.AreEqual(seed, world.WorldSeed);
                Assert.AreEqual(seed, world.FairSeed(seed), "and it is one the game finds fit");
                Assert.AreEqual(seed, SaveStore.Read(_file).WorldSeed, "on disk at once");
                seen.Add(seed);
            }
            Assert.Greater(seen.Count, 4, "six games, six seeds");
        }

        [Test]
        public void ALoad_BringsTheSeedBack_AndNoGameLeavesItsOwnToAnother()
        {
            EnvironmentService world = World();
            SaveService save = Open(_file);
            using (WorldSeeds.Fix(777)) ShellFlow.StartNewGame();
            double later = 20 * 24 * Hour;
            Vector2 blew = world.WaveWindAt(later).Wind;
            save.Save();
            ShellFlow.EnterTitle();
            Assert.AreEqual(777, world.WorldSeed, "back at the title behind the same game");
            using (WorldSeeds.Fix(888)) ShellFlow.StartNewGame();
            Assert.AreEqual(888, world.WorldSeed);
            Assert.AreNotEqual(blew, world.WaveWindAt(later).Wind);
            string other = Path.Combine(_dir, "other.json");
            SaveStore.Write(new SaveData { SchemaVersion = SaveMigration.CurrentVersion, WorldSeed = 777 }, other);
            save.Open(other);
            Assert.AreEqual(777, world.WorldSeed, "loaded, and read before anyone enters the world");
            Assert.AreEqual(blew, world.WaveWindAt(later).Wind, "the same sky it was");
            ShellFlow.ContinueGame();
            save.Save();
            Assert.AreEqual(777, SaveStore.Read(other).WorldSeed);
        }

        [Test]
        public void AnOldSave_PlaysOnAsBefore_AndOneWithoutASeedCountsAsTheAuthored([Values(0, WorldSeeds.Authored)] int stored)
        {
            EnvironmentService world = World();
            SaveStore.Write(new SaveData { SchemaVersion = SaveMigration.CurrentVersion, WorldSeed = stored }, _file);
            SaveService save = Open(_file);
            Assert.AreEqual(WorldSeeds.Authored, save.Current.WorldSeed);
            Assert.AreEqual(WorldSeeds.Authored, world.WorldSeed);
            WindProfile law = IslandWind().Profile;
            for (int hour = 0; hour < Year * 24; hour += 3)
            {
                double t = hour * Hour;
                Assert.AreEqual(WeatherModel.SampleWind(t, WorldSeeds.Authored, Hour, law), world.WaveWindAt(t).Wind, "hour " + hour);
                WeatherModel.Sample(t, WorldSeeds.Authored, Config(), law, out _, out _, out float view);
                Assert.AreEqual(view, world.VisibilityAt(t));
            }
        }

        [Test]
        public void TheSeedCanBeFixed_ByAWordOrByTheRun_AndIsFreeAgainAfter()
        {
            Assert.AreEqual(0, WorldSeeds.FixedSeed);
            System.Environment.SetEnvironmentVariable(WorldSeeds.FixedSeedVariable, "4242");
            Assert.AreEqual(4242, WorldSeeds.Draw(null));
            using (WorldSeeds.Fix(5))
            {
                Assert.AreEqual(5, WorldSeeds.Draw(null));
                using (WorldSeeds.Fix(6)) Assert.AreEqual(6, WorldSeeds.Draw(null));
                Assert.AreEqual(5, WorldSeeds.Draw(null));
            }
            Assert.AreEqual(4242, WorldSeeds.Draw(null));
            System.Environment.SetEnvironmentVariable(WorldSeeds.FixedSeedVariable, null);
            Assert.AreNotEqual(WorldSeeds.Draw(null), WorldSeeds.Draw(null), "and by chance again");
            Assert.Throws<ArgumentOutOfRangeException>(() => WorldSeeds.Fix(0));
        }

        [Test]
        public void TheScenes_StateTheAuthoredSeed_ForAWorldWithoutASave()
        {
            int scenes = 0;
            foreach (string path in Directory.GetFiles("Assets/_Project/Scenes", "*.unity", SearchOption.AllDirectories))
                foreach (string line in File.ReadLines(path))
                    if (line.StartsWith("  _worldSeed:"))
                    {
                        scenes++;
                        Assert.AreEqual("  _worldSeed: " + WorldSeeds.Authored, line, path);
                    }
            Assert.Greater(scenes, 0);
        }

        // ---- the first week ----------------------------------------------------------------------------

        [Test]
        public void TheFirstWeek_IsTheSameWeather_InEveryGameAndEveryRegion_AndTheEighthDayOnIsNot()
        {
            EnvironmentService world = World();
            var clock = new Clock();
            GameServices.Clock = clock;
            var save = new NeighbourTalkFakes.Save();
            GameServices.Save = save;
            var climate = SwellClimateSettings.Default;
            foreach (string region in new[] { Island, Creek })
            {
                world.StandIn(region);
                foreach (int seed in GameSeeds(world, 25))
                {
                    int differs = 0;
                    for (int half = 0; half <= 2 * 24 * 20; half++)
                    {
                        double t = clock.At = half * 0.5 * Hour;
                        save.Data.WorldSeed = WorldSeeds.Authored;
                        EnvironmentSample was = world.Sample();
                        Vector2 swellWas = SwellMath.Direction(in climate, world.WeatherSeeds, t, Config().SecondsPerDay);
                        save.Data.WorldSeed = seed;
                        EnvironmentSample now = world.Sample();
                        Vector2 swellNow = SwellMath.Direction(in climate, world.WeatherSeeds, t, Config().SecondsPerDay);
                        Assert.AreEqual(was.TideHeight, now.TideHeight, "no seed moves the tide");
                        if (half <= 2 * 24 * 7)
                        {
                            Assert.AreEqual(was.WindVector, now.WindVector, $"{region} seed {seed}, half hour {half}: wind");
                            Assert.AreEqual(was.Visibility, now.Visibility, "fog");
                            Assert.AreEqual(was.SeaState01, now.SeaState01, "sea");
                            Assert.AreEqual(was.CurrentVector, now.CurrentVector, "current");
                            Assert.AreEqual(swellWas, swellNow, "swell");
                        }
                        else if (half > 2 * 24 * 8 && Mathf.Abs(was.WindVector.magnitude - now.WindVector.magnitude) > 0.5f) differs++;
                    }
                    Assert.Greater(differs, 100, $"{region} seed {seed}: the weather after the first week is this game's own");
                }
            }
        }

        [Test]
        public void TheChangeOver_IsNoSteeperThanAnyOtherHour()
        {
            WindProfile law = IslandWind().Profile;
            var climate = SwellClimateSettings.Default;
            GameConfig config = Config();
            var steepest = new Dictionary<string, (float over, float elsewhere)>();
            void Note(string what, double hour, float step)
            {
                steepest.TryGetValue(what, out var s);
                if (hour >= 167 && hour < 193) s.over = Mathf.Max(s.over, step); else s.elsewhere = Mathf.Max(s.elsewhere, step);
                steepest[what] = s;
            }
            foreach (int seed in GameSeeds(World(), 60))
            {
                WeatherSeeds s = WeatherOf(seed);
                Vector2 wind = default, swell = default;
                float view = 0f, height = 0f;
                for (int i = 0; i <= 60 * 50; i++)
                {
                    double hour = 160 + i * 0.02, t = hour * Hour;
                    WeatherModel.Sample(t, s, config, law, out Vector2 w, out _, out float v);
                    Vector2 d = SwellMath.Direction(in climate, s, t, config.SecondsPerDay);
                    float h = SwellMath.Height(in climate, s, t, config.SecondsPerDay);
                    if (i > 0)
                    {
                        Note("wind", hour, (w - wind).magnitude);
                        Note("view", hour, Mathf.Abs(v - view));
                        Note("swell's bearing (degrees)", hour, Vector2.Angle(d, swell));
                        Note("swell's height", hour, Mathf.Abs(h - height));
                    }
                    (wind, swell, view, height) = (w, d, v, h);
                }
            }
            foreach (var pair in steepest)
                TestContext.WriteLine($"  {pair.Key}: steepest step of 0.02 h over the change {pair.Value.over:0.0000}, elsewhere {pair.Value.elsewhere:0.0000}");
            Assert.LessOrEqual(steepest["wind"].over, steepest["wind"].elsewhere * 1.05f);
            Assert.LessOrEqual(steepest["view"].over, steepest["view"].elsewhere * 1.05f);
            Assert.Less(steepest["swell's bearing (degrees)"].over, 0.2f, "it turns, over a day, and does not swing");
            Assert.Less(steepest["swell's height"].over, 0.002f);
        }

        [Test]
        public void WhatIsReadAheadOverTheChange_IsWhatComes()
        {
            EnvironmentService world = World();
            var save = new NeighbourTalkFakes.Save();
            var clock = new Clock();
            GameServices.Save = save;
            GameServices.Clock = clock;
            var basil = AssetDatabase.LoadAssetAtPath<WeatherReadDef>("Assets/_Project/Data/NPCs/Dialogue/BasilWeatherRead.asset");
            foreach (int seed in GameSeeds(world, 40))
            {
                save.Data.WorldSeed = seed;
                var ahead = new List<(double t, Vector2 wind, float view, float sea)>();
                clock.At = 6 * 24 * Hour;
                for (double h = 6 * 24; h < 10 * 24; h += 0.5)
                    ahead.Add((h * Hour, world.WaveWindAt(h * Hour).Wind, world.VisibilityAt(h * Hour), world.SeaState01At(h * Hour)));
                foreach (var told in ahead)
                {
                    clock.At = told.t;
                    EnvironmentSample came = world.Sample();
                    Assert.AreEqual(came.WindVector, told.wind, $"seed {seed}, {told.t / Hour:0.0} h");
                    Assert.AreEqual(came.Visibility, told.view);
                    Assert.AreEqual(came.SeaState01, told.sea);
                }
                for (int day = 6; day < 9; day++)
                {
                    clock.At = day * 24 * Hour;
                    WeatherRead.Reading told = WeatherRead.Read(basil, world, day, Config().SecondsPerDay);
                    clock.At = (day * 24 + basil.ReadHour) * Hour;
                    Assert.AreEqual(told.NowStrength,
                        WeatherRead.Look(world, clock.At, basil, Config().SecondsPerHour).magnitude, 1e-4f, $"seed {seed}: Basil on day {day + 1}");
                }
            }
        }

        [Test]
        public void ThePriceAtTheCreek_IsTheFirstWeeksOwn_WhateverTheSeed()
        {
            var defs = AssetDatabase.FindAssets("t:NpcPotDayDef", new[] { "Assets/_Project/Data" })
                .Select(g => AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(AssetDatabase.GUIDToAssetPath(g))).OrderBy(d => d.Id, StringComparer.Ordinal).ToList();
            FishSpeciesRegistry.Reset();
            foreach (string guid in AssetDatabase.FindAssets("t:FishSpeciesDef", new[] { "Assets/_Project/Data" }))
                FishSpeciesRegistry.Register(AssetDatabase.LoadAssetAtPath<FishSpeciesDef>(AssetDatabase.GUIDToAssetPath(guid)));
            try
            {
                NpcFleetLandingSource Boats(int seed) => new NpcFleetLandingSource(defs, () => WeatherOf(seed), _ => 0f,
                    () => Config().SecondsPerDay, (_, _) => Season.EarlySpring);
                string[] Landed(NpcFleetLandingSource boats, int day)
                {
                    var rows = new List<NpcFleetLanding>();
                    boats.LandingsOn(day, rows);
                    return rows.Select(r => $"{r.Port} {r.SpeciesId} {r.Count} {r.Kg:0.000}").ToArray();
                }
                NpcFleetLandingSource authored = Boats(WorldSeeds.Authored);
                Assert.IsNotEmpty(Landed(authored, 3), "the boats land something to compare");
                int changed = 0;
                foreach (int seed in GameSeeds(World(), 30))
                {
                    NpcFleetLandingSource boats = Boats(seed);
                    for (int day = 0; day < 7; day++) CollectionAssert.AreEqual(Landed(authored, day), Landed(boats, day), $"seed {seed} day {day + 1}");
                    for (int day = 7; day < 12; day++) if (!Landed(authored, day).SequenceEqual(Landed(boats, day))) changed++;
                }
                Assert.Greater(changed, 100, "and after it the boats have this game's luck");
            }
            finally { FishSpeciesRegistry.Reset(); }
        }

        /// <summary>What the first week's tasks lean on, in 500 games: the holes on the flats show within a normal
        /// wait, a bed gives its full number of legal shellfish, and the rod's fish is never longer in coming than
        /// with no school under it.</summary>
        [Test]
        public void TheFirstWeeksGathering_CanBeDone_InEveryGame()
        {
            var beds = AssetDatabase.FindAssets("t:PickingBedDef", new[] { "Assets/_Project/Data" })
                .Select(g => AssetDatabase.LoadAssetAtPath<PickingBedDef>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(b => b.HasValidTuning).ToArray();
            Assert.IsNotEmpty(beds);
            ClamShowSettings show = ClamShowSettings.Current;
            float lightest = float.PositiveInfinity, longest = 0f;
            foreach (int seed in GameSeeds(World(), Games))
            {
                for (int hole = 0; hole < 40; hole++)
                {
                    ClamSpurtMath.TimingFor(seed, hole * 1.7f, -hole * 0.9f, show.MinIntervalMilliseconds, show.MaxIntervalMilliseconds,
                                            show.PhaseSpanMilliseconds, out _, out float period);
                    longest = Mathf.Max(longest, period);
                    Assert.That(period, Is.InRange(show.MinIntervalMilliseconds, show.MaxIntervalMilliseconds), $"seed {seed} hole {hole}");
                }
                foreach (PickingBedDef bed in beds)
                    for (int n = 0; n < bed.Capacity; n++)
                    {
                        uint roll = unchecked((uint)StableHash.CatchSeed(seed, bed.Id, (3 * 24 + 10) * Hour));
                        roll = StableHash.Finalize(StableHash.Fold(roll, n));
                        float kg = CatchResolver.RollWeight(bed.Species, new System.Random(unchecked((int)roll)));
                        lightest = Mathf.Min(lightest, kg / bed.Species.MinWeightKg);
                        Assert.That(kg, Is.InRange(bed.Species.MinWeightKg, bed.Species.MaxWeightKg), $"seed {seed} {bed.Id}");
                    }
            }
            TestContext.WriteLine($"  {beds.Length} beds; longest wait between a clam's spurts {longest / 1000f:0.0} s; lightest shellfish {lightest:0.00} of its least weight");
            Assert.AreEqual(1f, SchoolInfluence.None.BiteDelayScale, "no school: the rod's plain wait");
        }

        // ---- fair weather after it ---------------------------------------------------------------------

        static string Row(IEnumerable<double> values, string format = "0.#")
        {
            double[] v = values.OrderBy(x => x).ToArray();
            return string.Join(" / ", new[] { v[0], v[v.Length / 20], v.Average(), v[v.Length * 19 / 20], v[v.Length - 1] }
                .Select(x => x.ToString(format, System.Globalization.CultureInfo.InvariantCulture)));
        }

        /// <summary>The judgement turns away about one drawn number in six: an autumn or winter with no gale, a dory kept
        /// in too long, or gales too close together in the first month. With it none has these, and the table below is
        /// what a year holds.</summary>
        [Test]
        public void FiveHundredGames_AYearOfEach_IsFairToPlay()
        {
            EnvironmentService world = World();
            WorldSeedSettings s = Config().WorldSeed;
            WindProfile law = IslandWind().Profile;
            int unfit = 0;
            for (int i = 0, drawn = 1000; i < Games; i++)
            {
                drawn += BetweenDraws;
                if (!SeedWeather.WillDo(WeatherOf(drawn), in law, in s, GameConfig.DefaultDaysPerSeason)) unfit++;
            }
            string[] seasons = { "high summer", "the turn (autumn)", "hard winter", "early spring" };
            var gales = new List<double>[4]; var work = new List<double>[4]; var fog = new List<double>[4]; var mean = new List<double>[4];
            for (int q = 0; q < 4; q++) { gales[q] = new List<double>(); work[q] = new List<double>(); fog[q] = new List<double>(); mean[q] = new List<double>(); }
            var blow = new List<double>(); var calm = new List<double>(); var shut = new List<double>(); var ofYear = new List<double>();
            const int Looks = 4;
            foreach (int seed in GameSeeds(world, Games))
            {
                WeatherSeeds w = WeatherOf(seed);
                double longestBlow = 0, longestCalm = 0, blowFrom = 0, blowTo = -99, calmFrom = 0;
                int running = 0, most = 0, all = 0;
                for (int q = 0; q < 4; q++)
                {
                    int galesNow = 0, workNow = 0, fogNow = 0;
                    double lastGale = -99, sum = 0;
                    for (int day = q * 28; day < q * 28 + 28; day++)
                    {
                        bool can = SeedWeather.DoryWorks(day, in w, in law, in s);
                        if (can) workNow++;
                        running = can ? 0 : running + 1;
                        most = Mathf.Max(most, running);
                        int foggy = 0;
                        for (int look = 0; look < 24 * Looks; look++)
                        {
                            double hour = day * 24 + look / (double)Looks;
                            float v = WeatherModel.WindStrength(hour, in w, in law);
                            sum += v;
                            if (v >= s.GaleAt) { if (hour - lastGale > 12) galesNow++; lastGale = hour; }
                            if (v >= s.DoryStaysInAt) { if (hour - blowTo > 2) blowFrom = hour; blowTo = hour; longestBlow = Math.Max(longestBlow, hour - blowFrom); }
                            if (v >= 6f) { longestCalm = Math.Max(longestCalm, hour - calmFrom); calmFrom = hour; }
                            if (look < 6 * Looks || look >= 20 * Looks) continue;
                            WeatherModel.Sample(hour * Hour, w, Config(), law, out _, out _, out float view);
                            if (view < 0.65f) foggy++;
                        }
                        if (foggy >= 3 * Looks) fogNow++;
                    }
                    if (q == 1 || q == 2) Assert.GreaterOrEqual(galesNow, 1, $"seed {seed}: {seasons[q]} has no weather");
                    gales[q].Add(galesNow); work[q].Add(workNow); fog[q].Add(fogNow); mean[q].Add(sum / (28 * 24 * Looks));
                    all += galesNow;
                }
                Assert.LessOrEqual(most, 3, $"seed {seed} keeps the dory in {most} days running");
                blow.Add(longestBlow); calm.Add(Math.Max(longestCalm, Year * 24 - calmFrom) / 24); shut.Add(most); ofYear.Add(all);
            }
            var table = new StringBuilder("least / one in twenty below / mean / one in twenty above / most, of 500 games\n");
            for (int q = 0; q < 4; q++)
                table.AppendLine($"  {seasons[q]}: gales {Row(gales[q])}; days a dory can work, of 28: {Row(work[q])}; days with 3 h of fog: {Row(fog[q])}; mean wind {Row(mean[q], "0.0")}");
            table.AppendLine($"  gales a year: {Row(ofYear)}\n  longest blow over 8 m/s, hours: {Row(blow)}\n  longest spell under 6 m/s, days: {Row(calm)}\n  most days running a dory stays in: {Row(shut)}");
            table.AppendLine($"  unfit among the first {Games} drawn: {unfit}");
            TestContext.WriteLine(table);
            Assert.Greater(unfit, 0, "the judgement turns some away");
            Assert.That(Row(work[0]), Is.Not.Empty);
            Assert.Greater(work.Min(q => q.Min()), 20, "every month leaves a dory three weeks of work");
            Assert.Greater(gales[1].Average(), gales[3].Average() + 1.0, "autumn blows harder than spring");
        }

        /// <summary>The judgement looks five years ahead: in none of them is a dory kept in longer than in the first.</summary>
        [Test]
        public void FiveYearsOfAGame_AreJudged()
        {
            WorldSeedSettings s = Config().WorldSeed;
            WindProfile law = IslandWind().Profile;
            Assert.AreEqual(5 * 4, s.SeasonsJudged);
            var games = new int[s.MostDaysIn + 1];
            foreach (int seed in GameSeeds(World(), Games))
            {
                WeatherSeeds w = WeatherOf(seed);
                int running = 0, most = 0;
                for (int day = 0; day < 5 * Year; day++)
                {
                    running = SeedWeather.DoryWorks(day, in w, in law, in s) ? 0 : running + 1;
                    most = Mathf.Max(most, running);
                }
                Assert.LessOrEqual(most, s.MostDaysIn, $"seed {seed}");
                games[most]++;
            }
            TestContext.WriteLine("  games by the most days running a dory stays in over five years, 0 to 3: " + string.Join(", ", games));
        }

        /// <summary>One drawn number in twenty thousand kept a dory in three days running in the first month. Those
        /// games are turned away now; a game already begun on such a seed keeps it, and its weather.</summary>
        [Test]
        public void TheFirstMonth_KeepsADoryInTwoDaysRunning_AtTheMost([Values(9374807, 7626568, 8074260)] int seed)
        {
            EnvironmentService world = World();
            WindProfile law = IslandWind().Profile;
            WorldSeedSettings now = Config().WorldSeed, without = now;
            now.SeasonsJudged = without.SeasonsJudged = 8;
            without.MostDaysInEarly = without.MostDaysIn;
            Assert.IsTrue(SeedWeather.WillDo(WeatherOf(seed), in law, in without, GameConfig.DefaultDaysPerSeason), "nothing else is wrong with it");
            Assert.IsFalse(SeedWeather.WillDo(WeatherOf(seed), in law, in now, GameConfig.DefaultDaysPerSeason));
            Assert.AreNotEqual(seed, world.FairSeed(seed));

            var save = new NeighbourTalkFakes.Save();
            save.Data.WorldSeed = seed;
            GameServices.Save = save;
            Assert.AreEqual(seed, world.WorldSeed, "a game begun on it keeps it");
        }

        [Test]
        public void TheJudgement_IsAFixedWalk_ThatCostsTheTitleNoHitch()
        {
            EnvironmentService world = World();
            WorldSeedSettings s = Config().WorldSeed;
            var watch = new Stopwatch();
            double worst = 0, sum = 0;
            int drawn = 77, turned = 0, longest = 0;
            for (int i = 0; i < Games; i++)
            {
                drawn = WorldSeeds.After(drawn);
                watch.Restart();
                int fair = world.FairSeed(drawn);
                watch.Stop();
                worst = Math.Max(worst, watch.Elapsed.TotalMilliseconds);
                sum += watch.Elapsed.TotalMilliseconds;
                if (fair != drawn) turned++;
                int tries = 1;
                for (int n = drawn; n != fair && tries <= s.MostTries; n = WorldSeeds.After(n)) tries++;
                longest = Math.Max(longest, tries);
                Assert.AreEqual(fair, world.FairSeed(drawn), "the same number, the same game");
            }
            TestContext.WriteLine($"  judging a draw: {sum / Games:0.00} ms on average, {worst:0.0} ms at worst; {turned} of {Games} drawn again; {longest} tries at most, of {s.MostTries}");
            Assert.Less(sum / Games, 16.0, "under a frame");
            Assert.Less(longest, s.MostTries / 2, "no draw comes near the end of the walk, where the authored seed waits");
        }

        /// <summary>The seed a draw would end on if every try failed is the authored one. It is NOT one the judgement finds
        /// fit: its first month's gales come closer together than a new game's may. It is the weather of the games older
        /// than the draw, so it stays as it is. A dory is still never kept in longer than a new game allows.</summary>
        [Test]
        public void TheAuthoredSeed_IsTheLastResort_AndNotOneTheGameWouldChoose()
        {
            EnvironmentService world = World();
            WorldSeedSettings s = Config().WorldSeed;
            WindProfile law = IslandWind().Profile;
            WeatherSeeds authored = WeatherOf(WorldSeeds.Authored);
            Assert.IsFalse(SeedWeather.GalesComeApart(s.GaleAt, in authored, in law));
            Assert.AreNotEqual(WorldSeeds.Authored, world.FairSeed(WorldSeeds.Authored));
            int running = 0, most = 0;
            for (int day = 0; day < 5 * Year; day++)
            {
                running = SeedWeather.DoryWorks(day, in authored, in law, in s) ? 0 : running + 1;
                most = Mathf.Max(most, running);
            }
            TestContext.WriteLine($"  most days running a dory stays in, five years: {most}");
            Assert.LessOrEqual(most, s.MostDaysIn);
        }

        [Test]
        public void ReadingTheWeather_AllocatesNothing()
        {
            EnvironmentService world = World();
            GameServices.Save = new NeighbourTalkFakes.Save();
            GameServices.Clock = new Clock { At = 8 * 24 * Hour };
            double t = 8 * 24 * Hour;
            int seen = 0;
            void Read()
            {
                seen += world.WeatherSeeds.Own;
                seen += (int)world.WaveWindAt(t).Wind.x + (int)world.VisibilityAt(t) + (int)world.SeaState01At(t);
            }
            Read();
            TestDelegate read = Read;
            Assert.That(read, Is.Not.AllocatingGCMemory());
        }
    }
}
