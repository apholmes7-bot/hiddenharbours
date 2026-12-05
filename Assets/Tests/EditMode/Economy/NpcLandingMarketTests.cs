using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;

namespace HiddenHarbours.Tests.Economy
{
    /// <summary>
    /// Plan slice S7: the NPC fleet's landings move the Nine Mile Creek market. The landings arrive through
    /// the Core seam (<see cref="INpcFleetLandings"/>), here a scripted fleet, so these tests never touch the
    /// Fishing module. The factor is a pure function of the landings and the day, capped by data, and only
    /// the Nine Mile Creek market ever feels it.
    /// </summary>
    public class NpcLandingMarketTests
    {
        private const string Port = "NineMileCreek";
        private const string Lobster = "fish.lobster";
        private const int LobsterBase = 60;
        private const float LobsterElasticity = 0.3f;
        private const int Day = 5;
        private const int BigLanding = 400;

        private readonly List<Object> _spawned = new();
        private IGameClock _previousClock;
        private INpcFleetLandings _previousLandings;

        /// <summary>A fleet that lands exactly what the test says, on the days it says.</summary>
        private sealed class ScriptedFleet : INpcFleetLandings
        {
            private readonly Dictionary<int, List<NpcFleetLanding>> _days = new();
            public int Calls;

            public ScriptedFleet Land(int day, FishCategory category, int count, string port = Port,
                                      string species = Lobster)
            {
                if (!_days.TryGetValue(day, out var rows)) _days[day] = rows = new List<NpcFleetLanding>();
                rows.Add(new NpcFleetLanding(port, species, category, count, count * 0.6f));
                return this;
            }

            public void LandingsOn(int dayIndex, List<NpcFleetLanding> into)
            {
                Calls++;
                if (_days.TryGetValue(dayIndex, out var rows)) into.AddRange(rows);
            }
        }

        private sealed class DayClock : IGameClock
        {
            public int Day;
            public double TotalSeconds => Day * (double)GameConfig.DefaultSecondsPerDay + 1d;
            public GameTime Now => new GameTime(TotalSeconds);
            public Season Season => Season.HighSummer;
            public int Year => 1;
            public int DayIndex => Day;
            public int DayOfSeason => Day + 1;
            public Weekday Weekday => Weekday.Monday;
            public bool IsMarketDay => false;
            public float HourOfDay => 8f;
            public float DayFraction => 8f / 24f;
            public bool IsPaused { get; set; }
            public float TimeScale { get; set; } = 1f;
        }

        private GameConfig MakeConfig()
        {
            var c = ScriptableObject.CreateInstance<GameConfig>();
            c.NpcLandingMarket = NpcLandingMarketSettings.Default;
            _spawned.Add(c);
            return c;
        }

        private Market MakeMarket(GameConfig config, MarketId id)
        {
            var go = new GameObject(id + "Market");
            _spawned.Add(go);
            var m = go.AddComponent<Market>();
            m.Configure(config, id);
            return m;
        }

        [SetUp]
        public void SetUp()
        {
            _previousClock = GameServices.Clock;
            _previousLandings = GameServices.NpcFleetLandings;
            EventBus.Clear<DayStarted>();
        }

        [TearDown]
        public void TearDown()
        {
            GameServices.Clock = _previousClock;
            GameServices.NpcFleetLandings = _previousLandings;
            EventBus.Clear<DayStarted>();
            foreach (var o in _spawned)
                if (o != null) Object.DestroyImmediate(o);
            _spawned.Clear();
        }

        // ---- the pure function ------------------------------------------------------------

        [Test]
        public void Factor_IsDeterministic_SameLandingsAndDayGiveTheSameFactor()
        {
            var settings = NpcLandingMarketSettings.Default;
            var fleet = new ScriptedFleet().Land(Day - 1, FishCategory.Shellfish, 120)
                                           .Land(Day - 2, FishCategory.Shellfish, 40);
            var scratch = new List<NpcFleetLanding>();
            float a = NpcLandingPressure.FactorOn(fleet, Port, FishCategory.Shellfish, Day, 1.4f, in settings, scratch);
            float b = NpcLandingPressure.FactorOn(fleet, Port, FishCategory.Shellfish, Day, 1.4f, in settings, scratch);
            Assert.AreEqual(a, b, "the same landings on the same day price the same, every time");
            Assert.Less(a, 1f, "and a real landing dips the price");
        }

        [Test]
        public void Pressure_CountsOnlyEarlierDays_AtThePort_ForTheCategory_WithTheCarry()
        {
            var settings = NpcLandingMarketSettings.Default;   // 3 days, half carried
            var fleet = new ScriptedFleet()
                .Land(Day, FishCategory.Shellfish, 1000)                     // today: not yet felt
                .Land(Day - 1, FishCategory.Shellfish, 100)                  // yesterday: full
                .Land(Day - 2, FishCategory.Shellfish, 100)                  // two days back: half
                .Land(Day - 3, FishCategory.Shellfish, 100)                  // three back: a quarter
                .Land(Day - 4, FishCategory.Shellfish, 100)                  // four back: gone
                .Land(Day - 1, FishCategory.Pelagic, 500)                    // another category
                .Land(Day - 1, FishCategory.Shellfish, 500, port: "StPeters"); // another port
            float p = NpcLandingPressure.Pressure(fleet, Port, FishCategory.Shellfish, Day, in settings,
                                                  new List<NpcFleetLanding>());
            Assert.AreEqual(100f + 50f + 25f, p, 1e-4f);
        }

        [Test]
        public void Factor_StaysWithinTheCaps_ForAnyLandingAndBaseline()
        {
            var settings = NpcLandingMarketSettings.Default;
            float min = 1f - settings.MaxPriceDip, max = 1f + settings.MaxPriceLift;
            foreach (float pressure in new[] { 0f, 1f, 10f, 100f, 1e4f, 1e7f })
            foreach (float baseline in new[] { 0f, 5f, 50f, 1e4f })
            foreach (float demand in new[] { 0f, 0.5f, 1f, 1.4f, 10f })
            {
                float f = NpcLandingPressure.PriceFactor(pressure, baseline, demand, in settings);
                Assert.That(f, Is.InRange(min, max), $"P={pressure} B={baseline} D={demand}");
            }
            Assert.AreEqual(min, NpcLandingPressure.PriceFactor(1e7f, 0f, 1f, in settings), 1e-6f,
                            "a flood of landings stops at the cap on the dip");
            Assert.AreEqual(1f, NpcLandingPressure.PriceFactor(0f, 0f, 1f, in settings),
                            "no landings and no baseline leave the price exactly as it was");
        }

        [Test]
        public void ThinLanding_BelowTheBaseline_LiftsThePrice_WithinTheLiftCap()
        {
            var settings = NpcLandingMarketSettings.Default;
            settings.Baselines = new[] { new NpcLandingBaseline(FishCategory.Shellfish, 80f) };
            var fleet = new ScriptedFleet().Land(Day - 1, FishCategory.Shellfish, 5);
            float f = NpcLandingPressure.FactorOn(fleet, Port, FishCategory.Shellfish, Day, 1f, in settings,
                                                  new List<NpcFleetLanding>());
            Assert.Greater(f, 1f, "a thin week against an ordinary one lifts the price");
            Assert.LessOrEqual(f, 1f + settings.MaxPriceLift);
        }

        [Test]
        public void Disabled_IsExactlyOne()
        {
            var settings = NpcLandingMarketSettings.Default;
            settings.Enabled = false;
            var fleet = new ScriptedFleet().Land(Day - 1, FishCategory.Shellfish, BigLanding);
            Assert.AreEqual(1f, NpcLandingPressure.FactorOn(fleet, Port, FishCategory.Shellfish, Day, 1f, in settings,
                                                            new List<NpcFleetLanding>()));
        }

        // ---- the market ---------------------------------------------------------------------

        [Test]
        public void BigLandingDay_LowersTheLobsterPriceAtNineMileCreek_NextDay_WithinTheCap()
        {
            var config = MakeConfig();
            var market = MakeMarket(config, MarketId.NineMileCreek);
            var clock = new DayClock { Day = Day };
            GameServices.Clock = clock;

            GameServices.NpcFleetLandings = new ScriptedFleet();
            market.InvalidateFleetPrices();
            int calm = market.NextUnitPrice(FishCategory.Shellfish, LobsterBase, LobsterElasticity);

            GameServices.NpcFleetLandings = new ScriptedFleet().Land(Day - 1, FishCategory.Shellfish, BigLanding);
            float factor = market.FleetPriceFactor(FishCategory.Shellfish);
            int glutted = market.NextUnitPrice(FishCategory.Shellfish, LobsterBase, LobsterElasticity);

            Assert.Less(glutted, calm, "the creek pays less for lobster the day after the fleet lands a big catch");
            float floor = 1f - config.NpcLandingMarket.MaxPriceDip;
            Assert.That(factor, Is.InRange(floor, 1f), "the fleet's dip never passes the cap");
            Assert.GreaterOrEqual(glutted, Mathf.FloorToInt(calm * floor) - 1, "the price falls no further than the cap");
            Assert.AreEqual(1f, market.FleetPriceFactor(FishCategory.Pelagic), "other categories are untouched");
        }

        [Test]
        public void SameDayLanding_IsNotFeltUntilTomorrow()
        {
            var market = MakeMarket(MakeConfig(), MarketId.NineMileCreek);
            GameServices.NpcFleetLandings = new ScriptedFleet().Land(Day, FishCategory.Shellfish, BigLanding);
            Assert.AreEqual(1f, market.FleetPriceFactorOn(FishCategory.Shellfish, Day), "today's boats sell this afternoon");
            Assert.Less(market.FleetPriceFactorOn(FishCategory.Shellfish, Day + 1), 1f, "the market answers next morning");
        }

        [Test]
        public void StPetersAndTheCove_NeverFeelTheFleet()
        {
            var config = MakeConfig();
            var stPeters = MakeMarket(config, MarketId.StPetersStore);
            var cove = MakeMarket(config, MarketId.Cove);
            GameServices.Clock = new DayClock { Day = Day };

            GameServices.NpcFleetLandings = new ScriptedFleet();
            int stPetersCalm = stPeters.NextUnitPrice(FishCategory.Shellfish, LobsterBase, LobsterElasticity);
            int coveCalm = cove.NextUnitPrice(FishCategory.Shellfish, LobsterBase, LobsterElasticity);

            // Even a landing booked to St Peters' own port: only the creek market reads the fleet.
            GameServices.NpcFleetLandings = new ScriptedFleet()
                .Land(Day - 1, FishCategory.Shellfish, BigLanding)
                .Land(Day - 1, FishCategory.Shellfish, BigLanding, port: "StPeters");
            Assert.AreEqual(1f, stPeters.FleetPriceFactor(FishCategory.Shellfish));
            Assert.AreEqual(1f, cove.FleetPriceFactor(FishCategory.Shellfish));
            Assert.AreEqual(stPetersCalm, stPeters.NextUnitPrice(FishCategory.Shellfish, LobsterBase, LobsterElasticity),
                            "the St Peters store price is unchanged");
            Assert.AreEqual(coveCalm, cove.NextUnitPrice(FishCategory.Shellfish, LobsterBase, LobsterElasticity));
        }

        [Test]
        public void NoLandings_LeaveTheCreekPrice_BitForBitTheOldOne()
        {
            var enabled = MakeConfig();
            var disabled = MakeConfig();
            var off = disabled.NpcLandingMarket;
            off.Enabled = false;
            disabled.NpcLandingMarket = off;
            GameServices.Clock = new DayClock { Day = Day };
            GameServices.NpcFleetLandings = null;   // no publisher: the empty fleet

            var a = MakeMarket(enabled, MarketId.NineMileCreek);
            var b = MakeMarket(disabled, MarketId.NineMileCreek);
            a.RegisterSale(FishCategory.Shellfish, 7);
            b.RegisterSale(FishCategory.Shellfish, 7);
            Assert.AreEqual(b.NextUnitPrice(FishCategory.Shellfish, LobsterBase, LobsterElasticity),
                            a.NextUnitPrice(FishCategory.Shellfish, LobsterBase, LobsterElasticity));
            Assert.AreEqual(1f, a.FleetPriceFactor(FishCategory.Shellfish));
        }

        [Test]
        public void TheFactor_IsComputedOncePerDay_AndRecomputedOnTheDayTick()
        {
            var market = MakeMarket(MakeConfig(), MarketId.NineMileCreek);
            var clock = new DayClock { Day = Day };
            GameServices.Clock = clock;
            var fleet = new ScriptedFleet().Land(Day - 1, FishCategory.Shellfish, BigLanding);
            GameServices.NpcFleetLandings = fleet;

            float first = market.FleetPriceFactor(FishCategory.Shellfish);
            int calls = fleet.Calls;
            for (int i = 0; i < 50; i++) market.FleetPriceFactor(FishCategory.Shellfish);
            Assert.AreEqual(calls, fleet.Calls, "a sale screen's reads do not rebuild the day");

            clock.Day = Day + 5;   // the landing is now past the carry
            market.OnDayStarted(new DayStarted(1, Season.HighSummer, 1));
            Assert.Less(first, 1f);
            Assert.AreEqual(1f, market.FleetPriceFactor(FishCategory.Shellfish), "old landings wash out of the price");
        }
    }
}
