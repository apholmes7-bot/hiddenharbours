using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>Lightning: seen and heard only, the same every time, only in the worst of it, soft and seldom.</summary>
    public class StormLightningTests
    {
        const int Seed = 4242;

        sealed class HandClock : IGameClock
        {
            public double T;
            public double TotalSeconds => T;
            public GameTime Now => new GameTime(T);
            public bool IsPaused { get; set; }
            public float TimeScale { get; set; } = 1f;
            public int DayIndex => 0;
            public Season Season => Season.HighSummer;
            public int Year => 1;
            public int DayOfSeason => 1;
            public Weekday Weekday => Weekday.Monday;
            public bool IsMarketDay => false;
            public float DayFraction => 0.5f;
            public float HourOfDay => 12f;
        }

        sealed class HeldStorm : IEnvironmentService
        {
            public Vector2 Wind = new Vector2(18f, 0f);
            public int WorldSeed => Seed;
            public TideProfile ActiveTideProfile { get; set; }
            public EnvironmentSample Sample() => new EnvironmentSample(Wind, Vector2.zero, 0f, SeaState.Storm, 0.2f, 1f);
            public float TideHeightAt(double totalSeconds) => 0f;
            public float WaterLevelAt(double totalSeconds) => 0f;
        }

        readonly List<LightningSeen> _seen = new List<LightningSeen>();
        GameObject _host;
        StormLightning _sky;
        HandClock _clock;
        HeldStorm _env;
        StormFlashes _setting;

        static StormLightningDef Def() => Resources.Load<StormLightningDef>(StormLightningDef.ResourcePath);

        void OnSeen(LightningSeen e) => _seen.Add(e);

        [SetUp]
        public void SetUp()
        {
            GameServices.Reset();
            _setting = GameSettings.StormFlashes;
            GameSettings.StormFlashes = StormFlashes.Full;
            GameServices.Clock = _clock = new HandClock();
            GameServices.Environment = _env = new HeldStorm();
            VisibleRain.Report(1f);
            _host = new GameObject("StormLightningTests");
            _sky = _host.AddComponent<StormLightning>();
            typeof(StormLightning).GetMethod("Awake", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .Invoke(_sky, null);
            _seen.Clear();
            EventBus.Subscribe<LightningSeen>(OnSeen);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<LightningSeen>(OnSeen);
            Object.DestroyImmediate(_host);
            GameSettings.StormFlashes = _setting;
            VisibleRain.Clear();
            GameServices.Reset();
        }

        void Run(double seconds, double step = 0.05, double gameRate = 1.0)
        {
            for (double t = 0; t < seconds; t += step) { _clock.T += step * gameRate; _sky.Step((float)step); }
        }

        [Test]
        public void ItsDataAndDrawingAreThere()
        {
            Assert.IsNotNull(Def());
            foreach (string mat in new[] { "Weather/StormFlash", "Weather/StormGlow" })
            {
                var m = Resources.Load<Material>(mat);
                Assert.IsNotNull(m, mat);
                Assert.AreEqual("HiddenHarbours/StormFlash", m.shader.name);
            }
        }

        [Test]
        public void OnlyTheWorstOfAStorm_BringsIt()
        {
            var d = Def();
            Assert.AreEqual(0f, LightningMath.Storm01(1f, 4.5f, d), "heavy rain in a light wind");
            Assert.AreEqual(0f, LightningMath.Storm01(0f, 20f, d), "a dry gale");
            Assert.AreEqual(1f, LightningMath.Storm01(1f, 20f, d));

            VisibleRain.Report(0.3f);
            Run(1800);
            Assert.IsEmpty(_seen, "a wet gale short of the worst makes none");
        }

        [Test]
        public void InAStorm_ItIsSeldom_AndTheSameEveryTime()
        {
            Run(1800);
            var first = _seen.Select(s => s.Strike.AtSeconds).ToArray();
            Assert.That(first.Length, Is.InRange(25, 90), "strikes in half an hour of the worst weather");
            Assert.That(_seen.Count(s => s.Strike.Bolt), Is.InRange(1, first.Length / 2), "a bolt now and then");

            _seen.Clear();
            _clock.T = 0;
            Run(1800, 0.031);
            CollectionAssert.AreEqual(first, _seen.Select(s => s.Strike.AtSeconds).ToArray(), "another frame rate, the same storm");
            TestContext.WriteLine($"{first.Length} strikes, {_seen.Count(s => s.Strike.Bolt)} may show a bolt, in 1800 s");
        }

        [Test]
        public void NoTwoFlashesAreEverWithinASecond_WhateverTheDataOrTheClockSay()
        {
            var greedy = ScriptableObject.CreateInstance<StormLightningDef>();
            greedy.StormChance = 1f; greedy.SlotSeconds = 0.1f; greedy.LeastGapSeconds = 0f;
            _sky.Def = greedy;
            double real = 0, last = -100, least = 100; int seen = 0;
            for (int i = 0; i < 40000; i++)
            {
                _clock.T += 0.9; real += 0.02;          // the clock run forty-five times too fast
                int before = _seen.Count;
                _sky.Step(0.02f);
                if (_seen.Count == before) continue;
                least = System.Math.Min(least, real - last); last = real; seen++;
            }
            Assert.Greater(seen, 50);
            Assert.GreaterOrEqual(least, 0.999, "real seconds between two flashes");
            Object.DestroyImmediate(greedy);
        }

        [Test]
        public void OneFlashIsOneSwell_AndNeverAWhiteScreen()
        {
            var d = Def();
            float before = 0f; int turns = 0; bool rising = true;
            for (float age = 0f; age < 2f; age += 0.005f)
            {
                float now = LightningMath.Light01(age, d);
                if (rising && now < before) { rising = false; turns++; }
                else if (!rising && now > before) turns += 100;
                before = now;
            }
            Assert.AreEqual(1, turns, "up once and down once");
            Assert.LessOrEqual(d.DayLift, 0.5f, "by day it lifts what is there by half at most");
            Assert.LessOrEqual(d.CloudGlow, 0.3f, "the only light it adds of its own");
        }

        [Test]
        public void TheSettingSoftensOrStopsTheFlashes_AndTheThunderStillComes()
        {
            var strike = new LightningStrike(0, 900f, 0f, 0f, false, 1);
            Assert.IsTrue(_sky.Strike(in strike, Vector2.up));
            _sky.Step(Def().RiseSeconds);
            float full = _sky.Light;
            GameSettings.StormFlashes = StormFlashes.Soft;
            _sky.Step(10f);
            _sky.Strike(in strike, Vector2.up);
            _sky.Step(Def().RiseSeconds);
            Assert.AreEqual(full * Def().SoftShare, _sky.Light, 1e-3f);
            GameSettings.StormFlashes = StormFlashes.Off;
            _sky.Step(10f);
            _seen.Clear();
            Assert.IsTrue(_sky.Strike(in strike, Vector2.up));
            _sky.Step(Def().RiseSeconds);
            Assert.AreEqual(0f, _sky.Light);
            Assert.AreEqual(1, _seen.Count, "it is still heard");
            Assert.AreEqual(900f / Def().SoundMetresPerSecond, _seen[0].ThunderAfterSeconds, 1e-3f);
        }

        [Test]
        public void ASleepALoadOrAPauseBringsNoBurst()
        {
            Run(60);
            _seen.Clear();
            _clock.T += 30000; _sky.Step(0.02f);
            _clock.T = 5; _sky.Step(0.02f);
            _clock.IsPaused = true;
            for (int i = 0; i < 2000; i++) _sky.Step(0.02f);
            Assert.IsEmpty(_seen);
        }

        [Test]
        public void BehindAFront_ItFlickersFarOff_WithNoBolt()
        {
            VisibleRain.Report(0f);
            _env.Wind = new Vector2(2f, 0f);
            LocalWeather.SetSquall(new LocalSquall(0.4f, Vector2.left, 0.6f, 0.5f, Color.black, 0f, Vector2.one));
            Run(1800);
            Assert.IsNotEmpty(_seen);
            Assert.IsTrue(_seen.All(s => !s.Strike.Bolt && s.Strike.DistanceMetres >= Def().FrontNearestMetres));
            Assert.IsTrue(_seen.All(s => s.Toward.x < -0.7f), "it lies where the front lies");
        }

        [Test]
        public void ItNeverTouchesTheWorld()
        {
            EnvironmentSample before = _env.Sample();
            int sold = 0; EventBus.Subscribe<CatchSold>(OnSold);
            void OnSold(CatchSold _) => sold++;
            Run(900);
            EventBus.Unsubscribe<CatchSold>(OnSold);
            Assert.IsNotEmpty(_seen);
            Assert.AreEqual(before.WindVector, _env.Sample().WindVector);
            Assert.AreEqual(0, sold);
            Assert.IsFalse(LocalWeather.Active, "it lays no weather over the picture either");
            // The only two that read a strike are the picture and the thunder.
            var readers = new List<string>();
            foreach (string file in System.IO.Directory.GetFiles("Assets/_Project/Code", "*.cs", System.IO.SearchOption.AllDirectories))
            {
                string text = System.IO.File.ReadAllText(file);
                if (text.Contains("LightningSeen") || text.Contains("LightningStrike")) readers.Add(System.IO.Path.GetFileName(file));
            }
            CollectionAssert.AreEquivalent(new[] { "StormLightning.cs", "StormLightning.cs", "AudioDirector.cs", "ThunderAudio.cs" }, readers);
        }

        [Test]
        public void EveryBranchLeavesTheTrunk_AndTheTrunkReachesItsEnd([Values(0, 1, 2, 3, 4)] int which, [Values] bool crossing)
        {
            byte[] px = StormLightning.DrawBolt(which, crossing, out int wide, out int tall);
            int from = System.Array.FindLastIndex(px, v => v == 255), lit = px.Count(v => v > 0), found = 0;
            Assert.GreaterOrEqual(from / wide, tall - 1, "it comes in at the top");
            var seen = new bool[px.Length]; var next = new Stack<int>();
            next.Push(from); seen[from] = true;
            int lowest = tall, farthest = 0;
            while (next.Count > 0)
            {
                int at = next.Pop(), x = at % wide, y = at / wide; found++;
                if (px[at] == 255) lowest = Mathf.Min(lowest, y);
                farthest = Mathf.Max(farthest, x);
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= wide || ny >= tall) continue;
                        int to = ny * wide + nx;
                        if (seen[to] || px[to] == 0) continue;
                        seen[to] = true; next.Push(to);
                    }
            }
            Assert.AreEqual(lit, found, "nothing hangs loose");
            if (!crossing) Assert.AreEqual(0, lowest, "it stands on its foot");
            else Assert.Greater(farthest, 24 + 7 * 32, "it runs well out past the side of the view");
        }

        /// <summary>Not a rule, a reading: what the island's own first two weeks would show at the authored seed.</summary>
        [Test]
        public void HowOftenTheIslandsOwnWeatherIsBadEnough()
        {
            var config = UnityEditor.AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
            var law = UnityEditor.AssetDatabase.LoadAssetAtPath<WindProfileDef>("Assets/_Project/Data/Wind/Wind_StPeters.asset").Profile;
            var rain = RainConfig.Default;
            var d = Def();
            foreach (int seed in new[] { WorldSeeds.Authored, 7, 99, 1, 2, 3, 4, 5, 6, 8 })
            {
                var seeds = new WeatherSeeds(seed, WorldSeeds.Authored, config.WorldSeed.AuthoredWeatherDays * 24.0,
                                             config.WorldSeed.SwellChangeOverHours, config.WeatherYear);
                var table = new (float Rain, float RainFull, float Wind, float WindFull)[]
                {
                    (d.RainFrom, d.RainFull, d.WindFrom, d.WindFull), (0.55f, 0.85f, 8f, 12.5f), (0.45f, 0.65f, 5f, 8f),
                };
                foreach (var from in table)
                {
                    var tried = Object.Instantiate(d);
                    tried.RainFrom = from.Rain; tried.RainFull = from.RainFull; tried.WindFrom = from.Wind; tried.WindFull = from.WindFull;
                    var days = new SortedDictionary<int, int>();
                    long slots = LightningMath.SlotOf(28.0 * config.SecondsPerDay, tried);
                    for (long slot = 0; slot < slots; slot++)
                    {
                        LightningStrike strike = LightningMath.InSlot(slot, seed, tried);
                        WeatherModel.Sample(strike.AtSeconds, seeds, config, law, out Vector2 wind, out _, out float vis);
                        float wet = AmbientParticleMath.RainIntensity(vis, WeatherModel.SeaState01(wind.magnitude), rain.BaselineIntensity,
                                                                      rain.SeaStateWeight, rain.VisOnset, rain.VisFull, rain.SeaOnset);
                        if (!LightningMath.Seen(in strike, LightningMath.Storm01(wet, wind.magnitude, tried), 0f, tried, out _)) continue;
                        int day = (int)(strike.AtSeconds / config.SecondsPerDay) + 1;
                        days[day] = days.TryGetValue(day, out int n) ? n + 1 : 1;
                    }
                    TestContext.WriteLine($"THUNDER seed {seed} rain {from.Rain}-{from.RainFull} wind {from.Wind}-{from.WindFull}: first week {days.Keys.Count(k => k <= 7)} days, 28 days {days.Count}: "
                                          + string.Join(", ", days.Select(k => $"day {k.Key} x{k.Value}")));
                    Object.DestroyImmediate(tried);
                }
            }
        }
    }
}
