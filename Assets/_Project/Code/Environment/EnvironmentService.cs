using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Environment
{
    /// <summary>
    /// Assembles tide + weather + tidal current into an <see cref="EnvironmentSample"/> for the
    /// active region. Deterministic from (WorldSeed, clock time), so nothing here is saved.
    /// Implements <see cref="IEnvironmentService"/>; registered into <see cref="GameServices"/>.
    /// </summary>
    public class EnvironmentService : MonoBehaviour, IEnvironmentService, IWaveWindSource, IRegionWindSource, IVisibilitySource
    {
        [SerializeField] private GameConfig _config;
        [Tooltip("The seed of a world with no saved game of its own (a scene played directly, a save that states " +
                 "none). A game's own seed is drawn at New Game and lives in its save.")]
        [SerializeField] private int _worldSeed = WorldSeeds.Authored;
        [SerializeField] private TideProfile _activeTideProfile = TideProfile.CoddleCove;
        [SerializeField] private WindProfile _activeWindProfile = WindProfile.CoddleCove;   // VS-05
        [Tooltip("This region's wind, as DATA (owner ruling 2026-09-09). When assigned it wins " +
                 "over the inline profile above. Leave empty on an un-rebanked scene and the " +
                 "inline one is used, so the widened wind law ships either way.")]
        [SerializeField] private WindProfileDef _windProfileAsset;

        [Header("Tidal current")]
        [Tooltip("Prevailing axis the flood tide runs along for the active region — the bearing the wander " +
                 "leans off. Ebb reverses it; magnitude follows the tide rate.")]
        [SerializeField] private Vector2 _channelAxis = Vector2.right;
        [Tooltip("Scales tide rate-of-change into a current speed (m/s).")]
        [SerializeField] private float _currentFactor = 25f;
        [Tooltip("Gentle bearing-wander of the current: its OWN slow timescale (DriftHours) + small amplitude " +
                 "(WanderDeg), so the set of the tide evolves at its own rate — distinct from the wind and the " +
                 "~12.42 h tide. Small by design: the current also drives boat drift, so this is a sailing-feel knob.")]
        [SerializeField] private CurrentProfile _activeCurrentProfile = CurrentProfile.CoddleCove;

        [Header("Dev sea-state override (ADR 0027 P0 — view the sea in a storm)")]
        [Tooltip("EDITOR / DEVELOPMENT BUILD ONLY (a release build ignores it entirely). Forces the " +
                 "sampled WIND STRENGTH to whatever produces the target sea-state below, so the owner " +
                 "can view the sea in a STORM — which the M1 calm-band wind clamp never produces " +
                 "naturally. The deterministic wind DIRECTION is kept; the sea-state enum, the " +
                 "continuous SeaState01 and everything derived from the wind stay mutually consistent. " +
                 "Nothing is saved; with the toggle OFF the sample is byte-identical to the pure sim.")]
        [SerializeField] private bool _devForceSeaState = false;
        [Tooltip("Target continuous sea-state while the override is ON (0 = glass .. 1 = storm).")]
        [Range(0f, 1f)] [SerializeField] private float _devSeaState01 = 1f;

        private IGameClock _clock;
        private string _regionHere;   // the region last reported; null until one is (then the home scene's)

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Dev-only runtime access to the storm override (mirrors the Inspector fields), so a
        /// debug key or a test can drive it. Compiled out of release builds with the override itself.</summary>
        public bool DevForceSeaState { get => _devForceSeaState; set => _devForceSeaState = value; }
        /// <summary>Dev-only target sea-state for <see cref="DevForceSeaState"/> (0 glass .. 1 storm).</summary>
        public float DevSeaState01 { get => _devSeaState01; set => _devSeaState01 = Mathf.Clamp01(value); }
#endif

        /// <summary>The seed of the game on the table, read from its save every time: the moment a New Game or a
        /// load puts another save there, every read is that game's, and nothing of the last one is kept.</summary>
        public int WorldSeed
        {
            get
            {
                SaveData game = GameServices.Save?.Current;
                return game != null && game.WorldSeed != 0 ? game.WorldSeed : _worldSeed;
            }
        }

        /// <summary>The seeds the weather is made from: the authored days first, then this game's own.</summary>
        public WeatherSeeds WeatherSeeds => WeatherOf(WorldSeed);

        private WeatherSeeds WeatherOf(int seed)
        {
            WorldSeedSettings s = _config != null ? _config.WorldSeed : WorldSeedSettings.Default;
            return new WeatherSeeds(seed, WorldSeeds.Authored, s.AuthoredWeatherDays * 24.0, s.SwellChangeOverHours,
                                    _config != null ? _config.WeatherYear : default);
        }

        /// <summary>The first seed, from <paramref name="drawn"/> on, whose weather will do for a new game
        /// (<see cref="SeedWeather"/>): judged on this scene's own wind, the one the game begins in. When none of
        /// <see cref="WorldSeedSettings.MostTries"/> will do, the authored seed, unjudged.</summary>
        public int FairSeed(int drawn)
        {
            if (_config == null) return drawn;
            WindProfile law = _windProfileAsset != null ? _windProfileAsset.Profile : _activeWindProfile;
            WorldSeedSettings s = _config.WorldSeed;
            for (int i = 0; i < s.MostTries; i++, drawn = WorldSeeds.After(drawn))
                if (SeedWeather.WillDo(WeatherOf(drawn), in law, in s, _config.DaysPerSeason)) return drawn;
            return WorldSeeds.Authored;
        }
        public TideProfile ActiveTideProfile { get => _activeTideProfile; set => _activeTideProfile = value; }
        /// <summary>
        /// The wind this region actually blows. Resolved LIVE at the query rather than cached in
        /// Awake: a serialized reference added after a scene was banked is null until the owner
        /// rebuilds, and a value cached from a null field is the shape that fails silently
        /// (memory: gameconfig-asset-is-behind-the-code). Asset wins when assigned; otherwise the
        /// inline profile, which itself defaults to WindProfile.CoddleCove.
        /// </summary>
        public WindProfile ActiveWindProfile
        {
            get => WindAssetBlowsHere
                 ? WindProfileDef.Resolve(_windProfileAsset, name)
                 : _activeWindProfile;
            set => _activeWindProfile = value;
        }
        /// <summary>The joined asset, unless it names another region than the one standing: this service is
        /// carried across regions, and a region's own wind must not follow it over the water.</summary>
        private bool WindAssetBlowsHere =>
            _windProfileAsset != null && _windProfileAsset.BlowsIn(_regionHere);

        /// <summary>The wind law every read at an ARBITRARY time samples, the same one <see cref="Sample"/>
        /// blows. Reading the asset directly avoids fetching the component name at every tap; an
        /// unauthored one is healed by <see cref="WeatherModel.SampleWind"/>.</summary>
        private WindProfile WindLaw => WindAssetBlowsHere ? _windProfileAsset.Profile : _activeWindProfile;

        public CurrentProfile ActiveCurrentProfile { get => _activeCurrentProfile; set => _activeCurrentProfile = value; }

        private void Awake()
        {
            if (_config == null)
                Debug.LogError("[EnvironmentService] No GameConfig assigned.", this);
        }

        private void OnEnable() => EventBus.Subscribe<RegionReported>(OnRegionReported);
        private void OnDisable() => EventBus.Unsubscribe<RegionReported>(OnRegionReported);
        private void OnRegionReported(RegionReported r) => StandIn(r.RegionId);

        /// <summary>Answer for this region from now on: its wind, not the last one's.</summary>
        public void StandIn(string regionId) => _regionHere = regionId;

        private IGameClock Clock => _clock ??= GameServices.Clock;

        public EnvironmentSample Sample()
        {
            double t = Clock?.TotalSeconds ?? 0.0;
            // The law itself, not ActiveWindProfile: that one names this component in case the asset is empty, and a
            // name is a new string at every read.
            WeatherModel.Sample(t, WeatherSeeds, _config, WindLaw, out Vector2 wind, out SeaState sea, out float vis);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // ---- DEV SEA-STATE OVERRIDE (ADR 0027 P0) — editor/dev builds only, default OFF ----------
            // Rescale the deterministic wind to the strength that produces the target sea-state
            // (WeatherModel.WindStrengthFor — the exact SeaState01 inverse), keeping the sim's wind
            // DIRECTION, then re-derive the enum from the SAME thresholds. Every consumer downstream
            // (sea01 below, _Chop/_Roughness pushes, WaveMath.TrainsFrom, the mood palette) reads the
            // one overridden wind, so the forced storm is internally consistent — no forked truth.
            // Deterministic given the toggle (no hidden randomness, rule 5); never saved; compiled out
            // of release builds. Tide, current and fog stay the pure sim.
            if (_devForceSeaState && DemoBuild.DevShortcutsAllowed)
            {
                float forcedStrength = WeatherModel.WindStrengthFor(Mathf.Clamp01(_devSeaState01));
                Vector2 dir = wind.sqrMagnitude > 1e-8f ? wind.normalized : Vector2.up;
                wind = dir * forcedStrength;
                sea = WeatherModel.SeaFromWind(forcedStrength);
            }
#endif

            // The continuous sea-state axis rides alongside the stepped enum: same wind, same thresholds,
            // just not quantized — presentation consumers ease across the bands instead of popping 1/7.
            float sea01 = WeatherModel.SeaState01(wind.magnitude);
            float tide = TideModel.Height(t, _activeTideProfile, _config);

            // Flood runs along +channelAxis (ebb reverses), strongest at mid-tide (max rate). The channel
            // BEARING gently wanders on its own slow timescale so the set of the tide evolves at its own
            // rate — deterministic from (seed, time), nothing saved (CLAUDE.md rule 5).
            float rate = TideModel.Rate(t, _activeTideProfile, _config);
            Vector2 current = CurrentModel.SampleCurrent(
                t, WeatherSeeds, _config.SecondsPerHour, _channelAxis, _currentFactor, rate, _activeCurrentProfile);

            return new EnvironmentSample(wind, current, tide, sea, vis, sea01, WeatherModel.AirClarity(t, WeatherSeeds, _config));
        }

        /// <summary>A named region's own wind, whichever region the player stands in: the joined asset where it
        /// blows, this service's own law everywhere else. A plan is made on it, so no dev weather.</summary>
        public Vector2 WindIn(string regionId, double gameTimeSeconds)
        {
            double secondsPerHour = _config != null
                ? _config.SecondsPerDay / 24.0 : GameConfig.DefaultSecondsPerDay / 24.0;
            WindProfile law = _windProfileAsset != null && _windProfileAsset.BlowsIn(regionId)
                ? _windProfileAsset.Profile : _activeWindProfile;
            return WeatherModel.SampleWind(gameTimeSeconds, WeatherSeeds, secondsPerHour, law);
        }

        /// <summary>Past wind for the shared sea. The active region law extends before time zero;
        /// dev weather applies to every tap so storm and glass previews stay coherent.</summary>
        public WaveWindSample WaveWindAt(double gameTimeSeconds)
        {
            double secondsPerHour = _config != null
                ? _config.SecondsPerDay / 24.0 : GameConfig.DefaultSecondsPerDay / 24.0;
            Vector2 wind = WeatherModel.SampleWind(gameTimeSeconds, WeatherSeeds, secondsPerHour, WindLaw);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_devForceSeaState && DemoBuild.DevShortcutsAllowed)
            {
                float strength = WeatherModel.WindStrengthFor(Mathf.Clamp01(_devSeaState01));
                wind = (wind.sqrMagnitude > 1e-8f ? wind.normalized : Vector2.up) * strength;
            }
#endif
            return new WaveWindSample(wind, WeatherModel.SeaState01(wind.magnitude));
        }

        /// <summary>The air the rain is made of at any time: a water type's silt reads the rains past by it.</summary>
        public float AirClarityAt(double gameTimeSeconds) =>
            _config == null ? 1f : WeatherModel.AirClarity(gameTimeSeconds, WeatherSeeds, _config);

        /// <summary>Past visibility for a water type's silt (ADR 0027 #7). The same <see cref="WeatherModel"/>
        /// fog law <see cref="Sample"/> reads, asked at any time; fog stays the pure sim (the dev storm
        /// override never touches it), so at now this is the sample's own visibility, bit for bit. With no
        /// config the air reads clear: no rain, and a type keeps its dry silt.</summary>
        public float VisibilityAt(double gameTimeSeconds)
        {
            if (_config == null) return 1f;
            WeatherModel.Sample(gameTimeSeconds, WeatherSeeds, _config, WindLaw, out _, out _, out float visibility);
            return visibility;
        }

        public float TideHeightAt(double totalSeconds) =>
            TideModel.Height(totalSeconds, _activeTideProfile, _config);

        public float TideHeightAt(double totalSeconds, TideProfile place) =>
            TideModel.Height(totalSeconds, place, _config);

        /// <summary>Which tide a moment belongs to (<see cref="IEnvironmentService.TideCycleIndexAt"/>):
        /// the pure <see cref="TideModel.CycleIndex"/> over the same profile and config
        /// <see cref="TideHeightAt"/> reads, so the count turns exactly where the drawn tide tops out.
        /// Recomputed, never saved (rule 5). No config reads as one endless tide.</summary>
        public long TideCycleIndexAt(double totalSeconds) =>
            TideModel.CycleIndex(totalSeconds, _activeTideProfile, _config);

        /// <summary>
        /// The continuous sea state at an ARBITRARY time (<see cref="IEnvironmentService.SeaState01At"/>) —
        /// the same pure <see cref="WeatherModel"/> evaluation <see cref="Sample"/> performs, just at the
        /// requested instant instead of now. Deterministic from <c>(worldSeed, t)</c> and allocation-free,
        /// so a consumer reasoning about a SPAN of time (the fish-school windows) can hold the weather
        /// still instead of re-deciding against a drifting wind every frame.
        ///
        /// <para><b>The dev storm override applies here too</b>, and must: it exists so the owner can VIEW
        /// the sea in a storm, and if this read stayed on the pure sim the fish would still be shoaling
        /// like a calm day while the sea around them raged. One overridden truth, every consumer — the
        /// discipline <see cref="Sample"/>'s own note sets out. Editor/dev builds only; a release build is
        /// the pure sim.</para>
        /// </summary>
        public float SeaState01At(double totalSeconds)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (_devForceSeaState && DemoBuild.DevShortcutsAllowed) return Mathf.Clamp01(_devSeaState01);
#endif
            float secondsPerHour = _config != null
                ? _config.SecondsPerHour
                : GameConfig.DefaultSecondsPerDay / 24f;
            Vector2 wind = WeatherModel.SampleWind(totalSeconds, WeatherSeeds, secondsPerHour, WindLaw);
            return WeatherModel.SeaState01(wind.magnitude);
        }
    }
}
