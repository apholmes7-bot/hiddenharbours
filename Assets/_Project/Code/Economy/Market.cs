using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Economy
{
    /// <summary>
    /// Tracks per-category supply at a buyer's market and turns it into live prices. Selling raises a
    /// category's supply (depressing its price); a daily settle on day-rollover clears a fraction of it
    /// (the price recovers). <b>Demand D is per-FishCategory</b> (a buyer can want cod more than
    /// mackerel), so supply AND demand are isolated per category — glutting cod never moves mackerel's
    /// price. A category with no override falls back to the market's baseline demand (from
    /// <see cref="GameConfig"/> by <see cref="MarketId"/>: the cove vs Nine Mile Creek — a reason to
    /// choose where to sell, VS-16). The NPC fleet's landings move the Nine Mile Creek market through
    /// <see cref="FleetPriceFactor"/> (plan slice S7, recomputed per day, never saved); contracts are
    /// later — see design/economy-and-business.md §1.2–§1.4.
    /// </summary>
    public class Market : MonoBehaviour
    {
        /// <summary>Daily recovery used when no <see cref="GameConfig"/> is assigned (half the glut clears).</summary>
        public const float DefaultDailyRecovery = 0.5f;

        /// <summary>A per-category demand override: this market wants this category at demand D.</summary>
        [System.Serializable]
        public struct CategoryDemand
        {
            public FishCategory Category;
            [Min(0.01f)] public float Demand;
            public CategoryDemand(FishCategory category, float demand) { Category = category; Demand = demand; }
        }

        [SerializeField] private GameConfig _config;
        [Tooltip("Which market this is — sets its BASELINE demand D (read from GameConfig). Default Cove needs no wiring.")]
        [SerializeField] private MarketId _marketId = MarketId.Cove;
        [Tooltip("How much one fish sold adds to its category's supply (the glut per sale).")]
        [Min(0f)] [SerializeField] private float _supplyPerSale = 1f;
        [Tooltip("Per-category demand overrides D in 1/(1+e·S/D). A category not listed uses the baseline " +
                 "demand below. Lets a buyer value cod over mackerel; gluts stay per-category (market depth 2).")]
        [SerializeField] private CategoryDemand[] _categoryDemand;

        private readonly Dictionary<FishCategory, float> _supply = new();

        // The game _supply was read from, and the day it is worked down to. The save holds both (SaveNumberKeys),
        // so a load goes on at the price he left, and a market he was away from has recovered by the clock.
        private SaveData _game;
        private int _settledDay = NoDay;
        private const int NoDay = int.MinValue;
        private const float SupplyForgotten = 0.0001f;   // less than this moves no price: its row goes
        private bool _subscribed;

        // The NPC fleet's price factor per category, recomputed once per day (plan slice S7). A cache of a
        // pure function, never saved: dropping it only costs one recompute.
        private readonly Dictionary<FishCategory, float> _fleetFactor = new();
        private readonly List<NpcFleetLanding> _landingScratch = new();
        private static readonly FishCategory[] AllCategories =
            (FishCategory[])System.Enum.GetValues(typeof(FishCategory));
        private int _fleetFactorDay = int.MinValue;
        private INpcFleetLandings _fleetFactorSource;

        /// <summary>The market's BASELINE demand D (from GameConfig by <see cref="MarketId"/>; 1 if
        /// unconfigured). The default for any category without a per-category override.</summary>
        public float DemandFactor
        {
            get
            {
                if (_config == null) return 1f;
                return _marketId switch
                {
                    MarketId.NineMileCreek => _config.MarketDemandNineMileCreek,
                    MarketId.StPetersStore => _config.MarketDemandStPetersStore,
                    _                      => _config.MarketDemandCove,   // Cove is the neutral baseline
                };
            }
        }

        /// <summary>
        /// What this outlet pays per unit BEFORE any glut, as a multiplier on the species' base value —
        /// the price LEVEL, read from <see cref="GameConfig"/> by <see cref="MarketId"/> (1 if unconfigured).
        ///
        /// <para><b>Why this is separate from <see cref="DemandFactor"/>.</b> Demand only enters pricing as
        /// <c>S/D</c>, so at zero supply it cannot move the price at all: an un-glutted low-demand counter
        /// and an un-glutted high-demand wharf quote the same coin. Demand decides how well an outlet
        /// ABSORBS a glut; this decides what it pays in the first place. The island general store is
        /// deliberately worse on BOTH (plan-to-m1 §7.5), and it is this one that the player feels on their
        /// first sale. Corresponds to the <c>demandMood</c>/<c>P0</c> level term in the canon price formula
        /// (economy-and-business §1.2); the M2 random walk will multiply onto it, not replace it.</para>
        /// </summary>
        public float PriceLevel
        {
            get
            {
                if (_config == null) return 1f;
                return _marketId switch
                {
                    MarketId.NineMileCreek => _config.MarketPriceLevelNineMileCreek,
                    MarketId.StPetersStore => _config.MarketPriceLevelStPetersStore,
                    _                      => _config.MarketPriceLevelCove,
                };
            }
        }

        /// <summary>Demand D for a specific category: its per-category override if listed, else the
        /// market baseline (<see cref="DemandFactor"/>). The single demand source all pricing reads.</summary>
        public float DemandFor(FishCategory category)
        {
            if (_categoryDemand != null)
                for (int i = 0; i < _categoryDemand.Length; i++)
                    if (_categoryDemand[i].Category == category)
                        return Mathf.Max(MarketMath.MinDemand, _categoryDemand[i].Demand);
            return DemandFactor;
        }

        /// <summary>How much one sale adds to supply (the sell screen projects marginal prices with this).</summary>
        public float SupplyPerSale => _supplyPerSale;

        public MarketId Id => _marketId;

        public float SupplyOf(FishCategory category)
        {
            CatchUp();
            return Lying(category);
        }

        private float Lying(FishCategory category) => _supply.TryGetValue(category, out float s) ? s : 0f;

        /// <summary>Live price multiplier for a category at this market's current supply AND per-category demand.</summary>
        public float PriceMultiplier(FishCategory category, float elasticity)
            => MarketMath.PriceMultiplier(SupplyOf(category), elasticity, DemandFor(category));

        /// <summary>
        /// The ₲ price the NEXT unit of this category would fetch right now (current supply + per-category
        /// demand + this outlet's <see cref="PriceLevel"/>). The sell screen calls this per slider step,
        /// projecting supply up by <see cref="SupplyPerSale"/>. Routed through <see cref="SellPricing"/> —
        /// the same helper the till uses — so a quote can never disagree with the coin paid. At a neutral
        /// price level this is bit-identical to the old <see cref="MarketMath.MarginalPrice"/> call.
        /// </summary>
        public int NextUnitPrice(FishCategory category, int baseValue, float elasticity)
            => SellPricing.UnitPrice(baseValue, elasticity, SupplyOf(category), DemandFor(category),
                                     valueMultiplier01: 1f, priceLevel: SellService.SellerPriceLevel(this, category));

        // ---- the NPC fleet's landings (plan slice S7) ------------------------------------------

        private NpcLandingMarketSettings LandingSettings
            => _config != null ? _config.NpcLandingMarket : GameServices.NpcLandingMarket;

        /// <summary>
        /// What the NPC fleet's recent landings do to <paramref name="category"/>'s price here today: a
        /// multiplier on the price level, below 1 after a big landing day (never under
        /// <c>1 - MaxPriceDip</c>). Only the Nine Mile Creek market feels the fleet; every other market, an
        /// unconfigured clock or no publisher reads exactly 1, the old price.
        /// </summary>
        public float FleetPriceFactor(FishCategory category)
        {
            IGameClock clock = GameServices.Clock;
            return clock != null ? FleetPriceFactorOn(category, clock.DayIndex) : 1f;
        }

        /// <summary><see cref="FleetPriceFactor"/> on an explicit day (0-based, the clock's DayIndex).
        /// Recomputed from <see cref="GameServices.NpcFleetLandings"/> and cached for that day only.</summary>
        public float FleetPriceFactorOn(FishCategory category, int dayIndex)
        {
            if (_marketId != MarketId.NineMileCreek) return 1f;
            NpcLandingMarketSettings settings = LandingSettings;
            if (!settings.Enabled) return 1f;

            INpcFleetLandings source = GameServices.NpcFleetLandings;
            if (dayIndex != _fleetFactorDay || !ReferenceEquals(source, _fleetFactorSource))
            {
                _fleetFactor.Clear();
                _fleetFactorDay = dayIndex;
                _fleetFactorSource = source;
            }
            if (_fleetFactor.TryGetValue(category, out float factor)) return factor;

            factor = NpcLandingPressure.FactorOn(source, settings.NineMileCreekPort, category, dayIndex,
                                                 DemandFor(category), in settings, _landingScratch);
            _fleetFactor[category] = factor;
            return factor;
        }

        /// <summary>Drop the cached fleet factors (a tuning change, a new publisher). The next read recomputes.</summary>
        public void InvalidateFleetPrices()
        {
            _fleetFactor.Clear();
            _fleetFactorDay = int.MinValue;
            _fleetFactorSource = null;
        }

        /// <summary>The day tick: recompute today's fleet factors once, so no sale pays for the work.</summary>
        private void RefreshFleetPrices()
        {
            InvalidateFleetPrices();
            if (_marketId != MarketId.NineMileCreek || !LandingSettings.Enabled) return;
            IGameClock clock = GameServices.Clock;
            if (clock == null) return;
            for (int i = 0; i < AllCategories.Length; i++)
                FleetPriceFactorOn(AllCategories[i], clock.DayIndex);
        }

        public void RegisterSale(FishCategory category, int count = 1)
        {
            CatchUp();
            _supply[category] = Lying(category) + _supplyPerSale * count;
            WriteToSave();
        }

        // ---- kept in the save -----------------------------------------------------------------

        /// <summary>Take up the game being played, and settle every day that has passed since this market last did,
        /// whether or not anybody was here to see them.</summary>
        private void CatchUp()
        {
            SaveData game = GameServices.Save?.Current;
            if (game != null && !ReferenceEquals(game, _game)) ReadFromSave(game);

            // Behind the title the clock is not the game's yet.
            IGameClock clock = GameServices.Clock;
            if (clock == null || ShellFlow.AtTitle) return;
            int today = clock.DayIndex;
            if (_settledDay == NoDay) { _settledDay = today; return; }
            if (today <= _settledDay) return;
            for (int day = _settledDay; day < today && _supply.Count > 0; day++) SettleOnce();
            _settledDay = today;
            WriteToSave();
        }

        private void ReadFromSave(SaveData game)
        {
            _game = game;
            _supply.Clear();
            _settledDay = NoDay;
            string market = KeyOf(_marketId);
            if (market == null) return;
            foreach (FishCategory kind in AllCategories)
                if (KeyOf(kind) is string name && SaveNumbers.TryGet(game, SaveNumberKeys.MarketSupply(market, name), out double lying)
                    && lying > 0d)
                    _supply[kind] = (float)lying;
            if (SaveNumbers.TryGet(game, SaveNumberKeys.MarketSettledDay(market), out double day)) _settledDay = (int)day;
        }

        private void WriteToSave()
        {
            string market = KeyOf(_marketId);
            if (_game == null || market == null || !ReferenceEquals(_game, GameServices.Save?.Current)) return;
            foreach (KeyValuePair<FishCategory, float> row in _supply)
            {
                if (!(KeyOf(row.Key) is string name)) continue;
                string key = SaveNumberKeys.MarketSupply(market, name);
                if (row.Value < SupplyForgotten) SaveNumbers.Remove(_game, key);
                else SaveNumbers.Set(_game, key, row.Value);
            }
            if (_settledDay != NoDay && _supply.Count > 0)
                SaveNumbers.Set(_game, SaveNumberKeys.MarketSettledDay(market), _settledDay);
        }

        // The names in the save's keys: written out, so renaming an enum value cannot rename a key.
        public static string KeyOf(MarketId market) => market switch
        {
            MarketId.Cove => "cove",
            MarketId.NineMileCreek => "nine_mile_creek",
            MarketId.StPetersStore => "st_peters_store",
            _ => null,
        };

        public static string KeyOf(FishCategory kind) => kind switch
        {
            FishCategory.InshoreGroundfish => "inshore_groundfish",
            FishCategory.Shellfish => "shellfish",
            FishCategory.Pelagic => "pelagic",
            FishCategory.Tidepool => "tidepool",
            FishCategory.Deepwater => "deepwater",
            FishCategory.Storm => "storm",
            FishCategory.Estuary => "estuary",
            FishCategory.Legendary => "legendary",
            _ => null,
        };

        // ---- daily settle (deterministic price recovery on day rollover) --------------------

        private void OnEnable()
        {
            if (_subscribed) return;
            EventBus.Subscribe<DayStarted>(OnDayStarted);
            _subscribed = true;
        }

        private void OnDisable()
        {
            if (!_subscribed) return;
            EventBus.Unsubscribe<DayStarted>(OnDayStarted);
            _subscribed = false;
        }

        /// <summary>Day-rollover handler — public so EditMode tests can drive the settle without the
        /// play-mode lifecycle (mirrors OwnedFleet.OnBoatPurchased).</summary>
        public void OnDayStarted(DayStarted e)
        {
            // With a clock the days are counted, so a morning is never settled twice nor missed.
            if (GameServices.Clock == null || _settledDay == NoDay) SettleDaily();
            CatchUp();
            RefreshFleetPrices();
        }

        /// <summary>
        /// Clear a fraction of every category's glut once (the daily settle). Deterministic — driven by
        /// the day rollover, not per-frame time, so the same sell history + day count gives the same
        /// price (rule 5). The fraction comes from GameConfig (owner-tunable), no magic number.
        /// </summary>
        public void SettleDaily()
        {
            SettleOnce();
            WriteToSave();
        }

        private void SettleOnce()
        {
            if (_supply.Count == 0) return;
            float fraction = _config != null ? _config.MarketDailyRecovery : DefaultDailyRecovery;

            // Copy keys so we can mutate the dictionary while iterating.
            var keys = new List<FishCategory>(_supply.Keys);
            for (int i = 0; i < keys.Count; i++)
                _supply[keys[i]] = MarketMath.SettleSupplyDaily(_supply[keys[i]], fraction);
        }

        /// <summary>Wire the market in one call (tests / editor). Mirrors the Configure pattern used
        /// across the codebase so a Nine Mile Creek market is a data choice, not a code branch.</summary>
        public void Configure(GameConfig config, MarketId marketId, float supplyPerSale = 1f)
        {
            _config = config;
            _marketId = marketId;
            _game = null;   // her keys are another market's now: read the save again
            _supplyPerSale = Mathf.Max(0f, supplyPerSale);
            InvalidateFleetPrices();
        }

        /// <summary>Set (or override) one category's demand D — for tests / authoring a buyer that values
        /// some catch over others. A demand ≤ 0 is clamped up to <see cref="MarketMath.MinDemand"/>.</summary>
        public void SetCategoryDemand(FishCategory category, float demand)
        {
            InvalidateFleetPrices();   // the fleet factor weighs landings against demand
            var list = _categoryDemand != null
                ? new List<CategoryDemand>(_categoryDemand)
                : new List<CategoryDemand>();
            for (int i = 0; i < list.Count; i++)
                if (list[i].Category == category)
                {
                    list[i] = new CategoryDemand(category, demand);
                    _categoryDemand = list.ToArray();
                    return;
                }
            list.Add(new CategoryDemand(category, demand));
            _categoryDemand = list.ToArray();
        }
    }
}
