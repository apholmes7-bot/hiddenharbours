using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using HiddenHarbours.Core;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// THE WORKING COAST — the ambient fisher fleet's runtime host (canon M2-33, P3 "Living Working
    /// Coast"): a handful of NPC punts that sail the deep water, lay alongside their own buoys, set
    /// them, soak them, and haul them — while keeping politely clear of each other, the player, the
    /// player's gear, and any ground that could bare under a falling tide.
    ///
    /// <para><b>Decor tier, deterministic, never saved (rule 5).</b> This drives NO gameplay: NPC
    /// buoys never touch <c>PlacedTrapService</c>, the save, or the player's catch/economy. WHAT the
    /// fleet is doing is a pure function of <c>(worldSeed, gameTime)</c> — spots re-plan per game day
    /// (<see cref="AmbientFleetPlan"/>) and the place→soak→haul beat is closed-form off the clock
    /// (<see cref="AmbientFleetSchedule"/>) — so a session joined at any moment shows the fleet exactly
    /// where the clock says. Only the frame-to-frame steering track is live (it must dodge the
    /// player), exactly the "reads a deterministic sample, isn't bit-deterministic itself" contract
    /// the player's own boat physics follows.</para>
    ///
    /// <para><b>Self-installing, removable (ADR 0011 — the <see cref="TrapBuoyPresenter"/>
    /// convention).</b> A <see cref="RuntimeInitializeOnLoadMethod"/> host subscribes at boot, owns its
    /// own plain root, and never touches authored/painted content or the builders. Content is data:
    /// fleets come from <see cref="AmbientFleetDef"/> assets via the Resources
    /// <see cref="AmbientFleetLibrary"/>; a fleet activates only while its Def's region scene is active
    /// and a tidal terrain is registered. Cross-lane reads go through Core only:
    /// <c>GameServices.Clock/Environment/TidalTerrain</c> and the <see cref="TrapPlaced"/>/<see
    /// cref="TrapRemoved"/> signals (for the polite berth around the player's buoys — the signals carry
    /// positions, so Fishing is never referenced).</para>
    ///
    /// <para><b>Perf (rule 7).</b> Everything is pooled at activation (boats, buoys, sprites) — zero
    /// per-frame allocation and no Instantiate/Destroy in the loop; no rigidbodies (kinematic
    /// transforms + own steering); shoal probes and target refresh run on a slow tick, per-frame work
    /// is a few vector ops per boat. Wave riding reuses <see cref="BoatWaveMotion"/> (hulls) and
    /// <see cref="BuoyWaveVisual"/> (buoys) unchanged, so the fleet rides the same shared field the
    /// player sees.</para>
    /// </summary>
    public sealed class AmbientFleetPresenter : MonoBehaviour
    {
        // Cadences (presentation plumbing, not owner feel — feel tunables live on AmbientFleetDef).
        private const float GateCheckSeconds = 0.5f;   // how often the scene/services gate is re-evaluated
        private const float SlowTickSeconds = 0.25f;   // shoal probes + target refresh (the "plan on the slow tick" rate)
        private const float DepthAvoidWeight = 2f;     // shoal correction outweighs the seek — never argue with the bar

        private static AmbientFleetPresenter _instance;

        private AmbientFleetLibrary _library;
        private readonly List<FleetRuntime> _fleets = new();

        // The player's placed buoys (positions off the Core signals) — the polite-berth obstacle set.
        private readonly Dictionary<string, Vector2> _playerBuoys = new();
        private Vector2[] _playerBuoyPositions = new Vector2[8];
        private int _playerBuoyCount;

        private Transform _playerBoat;          // found in-module (Boats lane); refreshed on the gate check
        private readonly Vector2[] _playerPosBuffer = new Vector2[1];

        private float _nextGateCheck;
        private float _nextSlowTick;
        private bool _hasLastTime;
        private double _lastTimeSeconds;

        // Cached depth sampler (tide-aware) for the shoal probes — allocated once, fed per slow tick.
        private System.Func<Vector2, float> _depthAt;
        private float _tickWaterLevel;
        private ITidalTerrain _tickTerrain;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (_instance != null) return;
            var lib = Resources.Load<AmbientFleetLibrary>(AmbientFleetLibrary.ResourcesPath);
            if (lib == null || lib.Fleets == null || lib.Fleets.Length == 0) return;   // no fleets authored — stay inert
            var go = new GameObject("[AmbientFleetPresenter]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<AmbientFleetPresenter>();
            _instance._library = lib;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;
            EventBus.Subscribe<TrapPlaced>(OnTrapPlaced);
            EventBus.Subscribe<TrapRemoved>(OnTrapRemoved);
            _depthAt = p => _tickWaterLevel - (_tickTerrain != null ? _tickTerrain.ElevationAt(p) : 100f);
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<TrapPlaced>(OnTrapPlaced);
            EventBus.Unsubscribe<TrapRemoved>(OnTrapRemoved);
            for (int i = 0; i < _fleets.Count; i++) UnpublishFleet(_fleets[i]);
            if (_instance == this) _instance = null;
        }

        /// <summary>The one live host, or null before it installs / after it is torn down. Exposed so the
        /// radar's contact source can read the fleet that is actually running rather than searching for
        /// one (<see cref="RadarContactSource"/>, ADR 0025 S5).</summary>
        public static AmbientFleetPresenter Instance => _instance;

        /// <summary>
        /// APPEND every fleet contact within <paramref name="rangeMetres"/> of <paramref name="centre"/>
        /// to <paramref name="into"/>, and report how many were added — the fleet's half of the
        /// <see cref="IRadarContacts"/> seam (ADR 0025 S5).
        ///
        /// <para><b>Appends, never clears.</b> The seam's clear-first contract belongs to the COMPOSER
        /// (<see cref="RadarContactSource"/>), which gathers from several sources into one list; a
        /// source that cleared would silently delete whatever was gathered before it.</para>
        ///
        /// <para><b>A read, not a second model.</b> Everything published here is state this presenter
        /// already holds and already draws — the same <c>fisher.Position</c> the hull sprite sits at and
        /// the same buoy transforms the player can see. The radar therefore cannot show a boat that is
        /// not there, or miss one that is, which is the honesty invariant the fish seam established.
        /// Determinism rides along for free: the fleet is closed-form from
        /// <c>(worldSeed, gameTime)</c>, so the same seed at the same instant yields the same contacts.</para>
        ///
        /// <para><b>Only what is on the surface.</b> A buoy mid-dip (rising or sinking) is under water
        /// and returns nothing — the same test the sprite's own visibility uses. A fleet whose region
        /// scene is not active is skipped entirely rather than echoing from another harbour.</para>
        ///
        /// <para>Allocation-free (rule 7): the caller owns the list and this only appends structs.</para>
        /// </summary>
        public int RadarContactsInto(Vector2 centre, float rangeMetres, List<RadarContact> into)
        {
            if (into == null || rangeMetres <= 0f) return 0;
            float rangeSqr = rangeMetres * rangeMetres;
            int added = 0;

            for (int i = 0; i < _fleets.Count; i++)
            {
                FleetRuntime fleet = _fleets[i];
                if (!fleet.Active) continue;

                for (int b = 0; b < fleet.Boats.Length; b++)
                {
                    Fisher fisher = fleet.Boats[b];
                    // A boat with no work today is deactivated, not moved — skip her rather than echo
                    // from wherever she was left standing.
                    if (fisher.Root == null || !fisher.Root.activeSelf) continue;

                    if ((fisher.Position - centre).sqrMagnitude <= rangeSqr)
                    {
                        float speed = fisher.CruiseSpeed * fisher.SpeedFraction;
                        // ⚠ The ONE bearing convention (0 = N, clockwise) — never the rig's canvas atan2.
                        float course = speed > 0f ? BoatKinematics.BearingDegrees(fisher.Heading) : float.NaN;
                        into.Add(new RadarContact(fisher.Position, RadarEchoKind.Vessel,
                                                  FisherEchoSize, course, speed));
                        added++;
                    }

                    for (int j = 0; j < fisher.Buoys.Length; j++)
                    {
                        Buoy buoy = fisher.Buoys[j];
                        if (buoy.Root == null || buoy.State != BuoyState.Shown) continue;
                        Vector3 p = buoy.Root.transform.position;
                        var pos = new Vector2(p.x, p.y);
                        if ((pos - centre).sqrMagnitude > rangeSqr) continue;
                        into.Add(RadarContact.Still(pos, RadarEchoKind.Buoy, BuoyEchoSize));
                        added++;
                    }
                }
            }
            return added;
        }

        /// <summary>What an open working punt is worth as a radar return — radarRig.js:141-142, whose own
        /// authored scene puts small craft at 1.05 and 1.25. The low end, because these are open boats.</summary>
        public const float FisherEchoSize = 1.05f;

        /// <summary>What a trap buoy is worth — radarRig.js:143's own authored buoy. Under the 0.8 band
        /// edge <c>strengthIdx</c> uses, so a buoy always paints as the weakest return there is.</summary>
        public const float BuoyEchoSize = 0.7f;

        private void OnTrapPlaced(TrapPlaced e)
        {
            if (string.IsNullOrEmpty(e.InstanceId)) return;
            _playerBuoys[e.InstanceId] = new Vector2(e.PosX, e.PosY);
            RebuildPlayerBuoyBuffer();
        }

        private void OnTrapRemoved(TrapRemoved e)
        {
            if (string.IsNullOrEmpty(e.InstanceId) || !_playerBuoys.Remove(e.InstanceId)) return;
            RebuildPlayerBuoyBuffer();
        }

        private void RebuildPlayerBuoyBuffer()
        {
            if (_playerBuoyPositions.Length < _playerBuoys.Count)
                _playerBuoyPositions = new Vector2[Mathf.NextPowerOfTwo(_playerBuoys.Count)];
            _playerBuoyCount = 0;
            foreach (var kv in _playerBuoys) _playerBuoyPositions[_playerBuoyCount++] = kv.Value;
        }

        private void Update()
        {
            if (_library == null) return;

            if (Time.unscaledTime >= _nextGateCheck)
            {
                _nextGateCheck = Time.unscaledTime + GateCheckSeconds;
                EvaluateGate();
            }

            // The gate above looks only twice a second, so the services may be gone while a fleet still counts as active.
            var clock = GameServices.Clock;
            var sea = GameServices.Environment;
            if (clock == null || sea == null) return;

            // Game-time delta (the BoatWaveMotion pattern): a paused clock freezes the whole fleet.
            double time = clock.TotalSeconds;
            float dt = _hasLastTime ? Mathf.Max(0f, (float)(time - _lastTimeSeconds)) : 0f;
            _lastTimeSeconds = time;
            _hasLastTime = true;

            bool slowTick = Time.unscaledTime >= _nextSlowTick;
            if (slowTick)
            {
                _nextSlowTick = Time.unscaledTime + SlowTickSeconds;
                _tickTerrain = GameServices.TidalTerrain;
                _tickWaterLevel = sea.WaterLevelAt(time);
            }

            var sea = GameServices.Environment;   // a scene on its way out can lose this before the clock
            for (int i = 0; i < _fleets.Count; i++)
            {
                var fleet = _fleets[i];
                if (!fleet.Active) continue;
                if (clock.DayIndex != fleet.PlannedDayIndex || (sea != null && sea.WorldSeed != fleet.PlannedSeed))
                    PlanFleetDay(fleet);   // fishers shift grounds daily, and a new game is another sea
                UpdateFleet(fleet, clock, dt, slowTick);
            }
        }

        // ---- activation gate --------------------------------------------------------------------

        private void EvaluateGate()
        {
            string scene = SceneManager.GetActiveScene().name;
            bool servicesUp = GameServices.Ready && GameServices.TidalTerrain != null;

            // The player's boat lives in this module — a direct find is in-lane (not a cross-module
            // reach); IActiveBoatService carries no position, so this is the polite-berth source.
            if (_playerBoat == null)
            {
                var pb = FindAnyObjectByType<BoatController>();
                _playerBoat = pb != null ? pb.transform : null;
            }

            for (int i = 0; i < _library.Fleets.Length; i++)
            {
                var def = _library.Fleets[i];
                if (def == null) continue;

                bool shouldRun = servicesUp &&
                                 (string.IsNullOrEmpty(def.RegionSceneName) ||
                                  string.Equals(scene, def.RegionSceneName, System.StringComparison.OrdinalIgnoreCase));

                FleetRuntime fleet = FindFleet(def);
                if (shouldRun && fleet == null)
                {
                    fleet = BuildFleet(def);
                    _fleets.Add(fleet);
                    PlanFleetDay(fleet);
                }
                else if (shouldRun && !fleet.Active)
                {
                    fleet.Root.SetActive(true);
                    fleet.Active = true;
                    PlanFleetDay(fleet);      // recompute — never resume stale state (rule 5)
                }
                else if (!shouldRun && fleet != null && fleet.Active)
                {
                    fleet.Root.SetActive(false);
                    fleet.Active = false;
                    UnpublishFleet(fleet);
                }
            }
        }

        private FleetRuntime FindFleet(AmbientFleetDef def)
        {
            for (int i = 0; i < _fleets.Count; i++)
                if (_fleets[i].Def == def) return _fleets[i];
            return null;
        }

        // ---- pools ------------------------------------------------------------------------------

        private FleetRuntime BuildFleet(AmbientFleetDef def)
        {
            var fleet = new FleetRuntime { Def = def, Active = true };
            fleet.Root = new GameObject("[AmbientFleet] " + def.Id);
            fleet.Root.transform.SetParent(transform, worldPositionStays: true);

            // The fleet's hull compass, ALL-OR-NOTHING (AmbientFleetDef.HasFullHullCompass — the
            // player-boat builder's guard): with the full set, each fisher gets the player's exact
            // snap-directional rig; anything less and the pre-compass rendering below stands untouched.
            bool wearsCompass = def.HasFullHullCompass();
            Sprite hull = wearsCompass ? null
                : (def.HullSprite != null ? def.HullSprite : GetGreyboxHullSprite());

            // ONE in-memory skin binding for the whole fleet — decor tier: no rock grid, no oars, no
            // outboard. Built once per fleet, not per boat; every fisher wears the same compass and only
            // the paintwork differs.
            //
            // TWO SOURCES, and the preferred one is the shipped hull. CreateRuntimeFrom copies the art
            // FACTS (handedness, bake elevation) along with the sprites, which is what a loose Sprite[]
            // cannot do: the bare-array path reads its facings as clockwise plan-view art, right for the
            // hand-drawn compass this fleet used to wear and wrong for every iso sheet that replaced it.
            // Getting it wrong is silent at north and south and 180° out at east and west.
            BoatVisualDef fleetSkin = !wearsCompass ? null
                : def.WearsSharedVisual()
                    ? BoatVisualDef.CreateRuntimeFrom(def.HullVisual, def.HullSortingOrder)
                    : BoatVisualDef.CreateRuntime(def.HullFacings, def.HullSortingOrder);
            int spotsPerBoat = Mathf.Max(1, def.SpotsPerBoat);

            fleet.Boats = new Fisher[Mathf.Max(1, def.BoatCount)];
            fleet.BoatPositions = new Vector2[fleet.Boats.Length];
            for (int b = 0; b < fleet.Boats.Length; b++)
            {
                var fisher = new Fisher();
                fisher.Id = $"fleet.{def.Id}.boat{b}";          // SnagTargets key while she lies-to
                fisher.Root = new GameObject("AmbientFisher_" + b);
                fisher.Root.transform.SetParent(fleet.Root.transform, worldPositionStays: true);

                // Seeded identity: stable across days (only the spots re-plan daily). The fisher's buoys
                // AND hull paintwork share this colour — colour = whose gear it is (ratified owner
                // direction), whose-boat-is-whose at a glance.
                Color tint = def.BuoyPalette != null && def.BuoyPalette.Length > 0
                    ? def.BuoyPalette[b % def.BuoyPalette.Length]
                    : Color.red;

                if (wearsCompass)
                {
                    // The player's rig — now literally the SAME code, not "verbatim" by hand-copy. The ROOT
                    // keeps rotating with the heading exactly as the steering left it (#190); the skinner's
                    // DirectionalBoatSprite swaps the CHILD to the nearest facing and counter-rotates it
                    // back to screen-identity every LateUpdate, so the picture never rotates, it only
                    // changes. BoatWaveMotion comes with it (the roll routes through VisualTiltDegrees —
                    // the child's rotation is stomped, so a direct write would be eaten). The child keeps
                    // the historic name "Visual": nothing looks it up, and converging must not rename it.
                    //
                    // Hull paintwork: ONE colour write, at build time (rule 7 — no per-frame colour churn).
                    // Multiply-tint shifts the whole sprite (teal cabin included), which is why the Def's
                    // default strength is subtle. Alpha stays 1 so the skinner reads it as a real tint.
                    var paint = Color.Lerp(Color.white, tint, Mathf.Clamp01(def.HullTintStrength));
                    paint.a = 1f;

                    BoatHullSkinner.Apply(fisher.Root, fleetSkin, boat: null,
                                          new BoatHullSkinner.Options { ChildName = "Visual", Tint = paint });
                }
                else
                {
                    // Pre-compass behaviour, exactly: one picture on a rotating root, riding the wave field.
                    var visualGo = new GameObject("Visual");
                    visualGo.transform.SetParent(fisher.Root.transform, worldPositionStays: false);
                    var sr = visualGo.AddComponent<SpriteRenderer>();
                    sr.sortingOrder = def.HullSortingOrder;
                    sr.sprite = hull;

                    var wave = fisher.Root.AddComponent<BoatWaveMotion>();
                    wave.Configure(visualGo.transform, (IBoatHullPresenter)null);
                    BoatHullSkinner.EnsureTideRide(fisher.Root);   // on the same sea as her buoys

                    // Still one boat among the scenery (ADR 0059 step 3), as the skinned branch is.
                    BoatSortingGroup.Install(fisher.Root);
                }

                fisher.Heading = Vector2.up;

                fisher.Buoys = new Buoy[spotsPerBoat];
                // The fleet's float art (data) painted in this fisher's colour by ramp swap; without art,
                // the code greybox in the same colour, exactly as before.
                bool realFloat = def.BuoySprite != null;
                Sprite buoySprite = realFloat ? def.BuoySprite : BuildBuoySprite(tint);
                Color band = GameServices.Config != null ? GameServices.Config.PotFloatBandColour
                                                         : (Color)PotFloatPaint.BakedBand;
                for (int j = 0; j < spotsPerBoat; j++)
                {
                    fisher.Buoys[j] = BuildBuoy(fleet.Root.transform, def.Id, b, j, buoySprite);
                    BuoyWaveVisual wave = fisher.Buoys[j].WaveVisual;
                    if (!realFloat) continue;
                    wave.ConfigureFloatFromSprite(buoySprite);
                    wave.ConfigureWaterlineArc(def.BuoyFloatRadiusMeters);
                    wave.ConfigurePaint(tint, band);
                    if (GameServices.Config != null)
                    {
                        wave.ConfigureRide(GameServices.Config.PotFloatSurfaceFollow,
                                           def.BuoyDraftMeters, def.BuoyFreeboardMeters,
                                           GameServices.Config.PotFloatFoamTexels);
                        wave.ConfigureDrawScale(GameServices.Config.PotFloatDrawScale);
                    }
                }

                fleet.Boats[b] = fisher;
            }
            return fleet;
        }

        private static Buoy BuildBuoy(Transform parent, string fleetId, int boatIndex, int spotIndex,
                                      Sprite sprite)
        {
            var buoy = new Buoy();
            buoy.Id = $"fleet.{fleetId}.boat{boatIndex}.buoy{spotIndex}";   // SnagTargets key while shown
            buoy.Root = new GameObject($"AmbientBuoy_{boatIndex}_{spotIndex}");
            buoy.Root.transform.SetParent(parent, worldPositionStays: true);

            var visualGo = new GameObject("Visual");
            visualGo.transform.SetParent(buoy.Root.transform, worldPositionStays: false);
            buoy.Visual = visualGo.transform;

            buoy.Renderer = visualGo.AddComponent<SpriteRenderer>();
            buoy.Renderer.sprite = sprite;
            // ADR 0059 step 2: sorted where it floats; re-sorted each time the day's plan places it.
            buoy.Renderer.sortingOrder = EffectSorting.OrderAt(SortedEffect.Buoy, buoy.Root.transform.position.y);

            // The proven wave-rider, reused unchanged (bob + waterline + vanish-under-a-crest).
            buoy.WaveVisual = buoy.Root.AddComponent<BuoyWaveVisual>();
            buoy.WaveVisual.Configure(buoy.Renderer, visualGo.transform);
            // The waterline wraps the float, at the half-width its greybox is drawn with.
            buoy.WaveVisual.ConfigureWaterlineArc(BuoyFloatRadiusPx / (float)BuoyPixelsPerUnit);

            buoy.State = BuoyState.Hidden;
            buoy.Root.SetActive(false);
            return buoy;
        }

        // ---- the daily plan (deterministic — see AmbientFleetPlan) -------------------------------

        private void PlanFleetDay(FleetRuntime fleet)
        {
            var clock = GameServices.Clock;
            var env = GameServices.Environment;
            var terrain = GameServices.TidalTerrain;
            if (clock == null || env == null || terrain == null) return;

            var def = fleet.Def;
            fleet.PlannedDayIndex = clock.DayIndex;
            fleet.PlannedSeed = env.WorldSeed;

            // The tide's all-time floor (spring low): the depth gate that makes routes safe at EVERY phase.
            TideProfile profile = env.ActiveTideProfile;
            float minWaterLevel = profile.MeanLevel - profile.Amplitude;

            // The fleet fishes all the water it can reach (#886), measured once per region load and tide
            // profile; a day's plan only reads it. The day's length caps a leg to what the slowest boat
            // sails between two work windows.
            Vector2[][] spots = AmbientFleetPlan.PlanFleetDay(
                def, WaterFor(fleet, terrain, minWaterLevel), env.WorldSeed, fleet.PlannedDayIndex,
                fleet.Boats.Length, GameServices.SecondsPerDay);

            float workEnd = Mathf.Max(def.WorkWindowEndFraction, def.WorkWindowStartFraction + 0.01f);
            float flip = AmbientFleetSchedule.WorkFlipFraction(def.WorkWindowStartFraction, workEnd);

            for (int b = 0; b < fleet.Boats.Length; b++)
            {
                var fisher = fleet.Boats[b];
                uint seed = AmbientFleetPlan.BoatSeed(env.WorldSeed, def.Id, b);
                fisher.PhaseSlots = AmbientFleetPlan.Hash01(seed, 1, 0) * def.SlotsPerDay;
                fisher.CruiseSpeed = Mathf.Lerp(def.MinSpeedMetersPerSecond, def.MaxSpeedMetersPerSecond,
                                                AmbientFleetPlan.Hash01(seed, 2, 0));
                fisher.Spots = spots[b];

                bool hasWork = fisher.Spots.Length > 0;
                fisher.Root.SetActive(hasWork);
                if (!hasWork) { HideBuoys(fisher); continue; }

                // Session join / day flip: put the boat ON STATION for the current schedule instant,
                // and snap buoys to their canonical state with no beat — recompute, don't replay.
                double s = AmbientFleetSchedule.SlotPosition(clock.DayFraction, def.SlotsPerDay, fisher.PhaseSlots);
                int targetIdx = AmbientFleetSchedule.TargetSpot(s, fisher.Spots.Length, workEnd);
                fisher.TargetSpotIndex = targetIdx;   // never leave a stale index pointing past a shorter plan
                fisher.Position = fisher.Spots[targetIdx];
                fisher.Root.transform.position = new Vector3(fisher.Position.x, fisher.Position.y, 0f);

                // She joins ON station, lying-to: way off, no stale corrections from a previous day.
                fisher.Holding = true;
                fisher.SpeedFraction = 0f;
                fisher.DepthCorrection = Vector2.zero;
                fisher.DepthHeading = fisher.Heading;

                for (int j = 0; j < fisher.Buoys.Length; j++)
                {
                    var buoy = fisher.Buoys[j];
                    bool present = j < fisher.Spots.Length &&
                                   AmbientFleetSchedule.BuoyPresent(s, j, fisher.Spots.Length, flip);
                    if (j < fisher.Spots.Length)
                    {
                        buoy.Root.transform.position = new Vector3(fisher.Spots[j].x, fisher.Spots[j].y, 0f);
                        buoy.Renderer.sortingOrder = EffectSorting.OrderAt(SortedEffect.Buoy, fisher.Spots[j].y);
                    }
                    SnapBuoy(buoy, present);
                }
            }
        }

        /// <summary>
        /// The fleet's accessible water on this terrain at this spring low: measured on first ask and kept
        /// until the terrain instance (a region load) or the tide's floor (a profile change) moves.
        /// </summary>
        private static AmbientFleetWater WaterFor(FleetRuntime fleet, ITidalTerrain terrain, float minWaterLevel)
        {
            if (fleet.Water != null && ReferenceEquals(fleet.WaterTerrain, terrain) &&
                fleet.Water.MinWaterLevel == minWaterLevel)
                return fleet.Water;

            fleet.Water = AmbientFleetWater.For(fleet.Def, terrain.ElevationAt, minWaterLevel);
            fleet.WaterTerrain = terrain;
            return fleet.Water;
        }

        private static void HideBuoys(Fisher fisher)
        {
            for (int j = 0; j < fisher.Buoys.Length; j++) SnapBuoy(fisher.Buoys[j], false);
        }

        // ---- per-frame drive ----------------------------------------------------------------------

        private void UpdateFleet(FleetRuntime fleet, IGameClock clock, float dt, bool slowTick)
        {
            var def = fleet.Def;
            float workStart = def.WorkWindowStartFraction;
            float workEnd = Mathf.Max(def.WorkWindowEndFraction, workStart + 0.01f);
            float flip = AmbientFleetSchedule.WorkFlipFraction(workStart, workEnd);

            // Shared obstacle snapshot for this frame.
            for (int b = 0; b < fleet.Boats.Length; b++) fleet.BoatPositions[b] = fleet.Boats[b].Position;
            int playerCount = 0;
            if (_playerBoat != null)
            {
                _playerPosBuffer[0] = _playerBoat.position;
                playerCount = 1;
            }

            for (int b = 0; b < fleet.Boats.Length; b++)
            {
                var fisher = fleet.Boats[b];
                if (fisher.Spots.Length == 0)
                {
                    if (slowTick) PublishHull(fisher, def);   // no work today → withdrawn from the water
                    continue;
                }

                double s = AmbientFleetSchedule.SlotPosition(clock.DayFraction, def.SlotsPerDay, fisher.PhaseSlots);

                if (slowTick)
                {
                    int nextSpot = AmbientFleetSchedule.TargetSpot(s, fisher.Spots.Length, workEnd);
                    if (nextSpot != fisher.TargetSpotIndex)
                    {
                        fisher.TargetSpotIndex = nextSpot;
                        fisher.Holding = false;   // work's done here — get under way for the next spot
                    }
                    PublishHull(fisher, def);     // lying-to → a hull in the water; under way → withdrawn
                    // Probe in the current bow frame and REMEMBER that frame: the correction is kept
                    // bow-relative (re-expressed every frame below), so a bow that swings between
                    // slow ticks can't leave the stored push pointing the wrong way.
                    fisher.DepthCorrection = AmbientFleetSteering.DepthAvoid(
                        fisher.Position, fisher.Heading, def.DepthLookAheadMeters, def.DepthProbeSideDegrees,
                        _depthAt, def.MinDepthMeters, out fisher.DepthSpeedScale);
                    fisher.DepthHeading = fisher.Heading;
                }

                // Social push (gates the settle) and the shoal correction (steers, never wakes her —
                // a planned spot is depth-safe at spring low by construction) stay separate.
                Vector2 social =
                    AmbientFleetSteering.Repulsion(fisher.Position, fleet.BoatPositions, fleet.BoatPositions.Length, def.BoatAvoidRadius) +
                    AmbientFleetSteering.Repulsion(fisher.Position, _playerPosBuffer, playerCount, def.PlayerAvoidRadius) +
                    AmbientFleetSteering.Repulsion(fisher.Position, _playerBuoyPositions, _playerBuoyCount, def.PlayerBuoyAvoidRadius);
                Vector2 depth = AmbientFleetSteering.RotateFromTo(
                    fisher.DepthCorrection, fisher.DepthHeading, fisher.Heading) * DepthAvoidWeight;

                // The whole drive is the shared, EditMode-proven integrator (see AmbientFleetSteering.Step).
                AmbientFleetSteering.Step(ref fisher.Position, ref fisher.Heading, ref fisher.SpeedFraction,
                                          ref fisher.Holding, fisher.Spots[fisher.TargetSpotIndex],
                                          social, depth, fisher.DepthSpeedScale, fisher.CruiseSpeed, def, dt);

                if (!fisher.Holding && dt > 0f)
                {
                    fisher.Root.transform.position = new Vector3(fisher.Position.x, fisher.Position.y, 0f);
                    fisher.Root.transform.up = fisher.Heading;   // bow-up art rides the rotating root
                }

                // Reconcile each buoy's DISPLAY with the canonical schedule; flips play the beat
                // (place = pop up; haul = dip under and vanish — pot up) while the boat lies alongside.
                for (int j = 0; j < fisher.Spots.Length; j++)
                {
                    bool present = AmbientFleetSchedule.BuoyPresent(s, j, fisher.Spots.Length, flip);
                    UpdateBuoy(fisher.Buoys[j], present, def, dt);
                }
            }
        }

        // ---- buoy beats -----------------------------------------------------------------------

        private static void SnapBuoy(Buoy buoy, bool present)
        {
            buoy.Transition = 0f;
            if (present)
            {
                buoy.State = BuoyState.Shown;
                buoy.Root.SetActive(true);
                buoy.WaveVisual.enabled = true;
                PublishBuoy(buoy);
            }
            else
            {
                buoy.State = BuoyState.Hidden;
                buoy.WaveVisual.enabled = false;
                buoy.Root.SetActive(false);
                SnagTargets.Remove(buoy.Id);
            }
        }

        // ---- what the drift can foul on (Core SnagTargets — rule 4: the reader never names this presenter) ----

        /// <summary>A SHOWN buoy is a line in the water: published at its float, radius 0. Withdrawn the
        /// moment the haul beat starts (the pot is coming up) — the same "only what is on the surface"
        /// test the radar seam applies.</summary>
        private static void PublishBuoy(Buoy buoy)
        {
            Vector3 p = buoy.Root.transform.position;
            SnagTargets.Set(buoy.Id, new Vector2(p.x, p.y), 0f);
        }

        /// <summary>A fisher lying-to at her spot is a hull in the water (her half-beam as the radius, so
        /// weed fouls on the planking); under way, or with no work today, she is withdrawn. Refreshed on
        /// the slow tick — she holds station, so her position moves only by the settle.</summary>
        private static void PublishHull(Fisher fisher, AmbientFleetDef def)
        {
            if (fisher.Holding && fisher.Root != null && fisher.Root.activeSelf)
            {
                SnagTargets.Set(fisher.Id, fisher.Position, def.HullSnagRadiusMeters);
                fisher.HullPublished = true;
            }
            else if (fisher.HullPublished)
            {
                SnagTargets.Remove(fisher.Id);
                fisher.HullPublished = false;
            }
        }

        /// <summary>Withdraw everything a fleet published — on region exit and on teardown, so a
        /// harbour's gear never lingers in the registry after its scene is gone.</summary>
        private static void UnpublishFleet(FleetRuntime fleet)
        {
            for (int b = 0; b < fleet.Boats.Length; b++)
            {
                Fisher fisher = fleet.Boats[b];
                if (fisher.HullPublished) { SnagTargets.Remove(fisher.Id); fisher.HullPublished = false; }
                for (int j = 0; j < fisher.Buoys.Length; j++) SnagTargets.Remove(fisher.Buoys[j].Id);
            }
        }

        private static void UpdateBuoy(Buoy buoy, bool present, AmbientFleetDef def, float dt)
        {
            // Kick a transition when the canonical state flips (retargets mid-beat keep the progress).
            if (present && (buoy.State == BuoyState.Hidden || buoy.State == BuoyState.Sinking))
            {
                buoy.Transition = buoy.State == BuoyState.Sinking ? 1f - buoy.Transition : 0f;
                buoy.State = BuoyState.Rising;
                buoy.Root.SetActive(true);
                buoy.WaveVisual.enabled = false;   // the presenter owns the sprite during the beat
            }
            else if (!present && (buoy.State == BuoyState.Shown || buoy.State == BuoyState.Rising))
            {
                buoy.Transition = buoy.State == BuoyState.Rising ? 1f - buoy.Transition : 0f;
                buoy.State = BuoyState.Sinking;
                buoy.WaveVisual.enabled = false;   // its OnDisable restores the base pose/colour
                SnagTargets.Remove(buoy.Id);       // the pot is coming up — nothing to foul on
            }

            if (buoy.State != BuoyState.Rising && buoy.State != BuoyState.Sinking) return;

            buoy.Transition += def.BuoyBeatSeconds > 0f ? dt / def.BuoyBeatSeconds : 1f;
            float t = Mathf.Clamp01(buoy.Transition);
            float shown01 = buoy.State == BuoyState.Rising ? t : 1f - t;   // 0 = under, 1 = riding

            var c = buoy.Renderer.color;
            c.a = shown01;
            buoy.Renderer.color = c;
            buoy.Visual.localPosition = new Vector3(0f, buoy.WaveVisual.TideRiseNow()
                                                        - def.BuoyDipMeters * (1f - shown01), 0f);

            if (t < 1f) return;
            // Beat done: restore the base sprite state and hand back to (or fully drop) the wave rider.
            c.a = 1f;
            buoy.Renderer.color = c;
            buoy.Visual.localPosition = Vector3.zero;
            SnapBuoy(buoy, buoy.State == BuoyState.Rising);
        }

        // ---- code-built greybox sprites (no asset dependency — replaced when art lands) -----------

        private Sprite _greyboxHull;

        private Sprite GetGreyboxHullSprite()
        {
            if (_greyboxHull == null) _greyboxHull = BuildGreyboxHullSprite();
            return _greyboxHull;
        }

        /// <summary>A tiny bow-up punt silhouette (12×28 px @ 32 PPU ≈ 0.4×0.9 m) so the fleet still
        /// reads if the Def's hull sprite is missing. Shared → the hulls batch (rule 7).</summary>
        private static Sprite BuildGreyboxHullSprite()
        {
            const int W = 12, H = 28, ppu = 32;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false, true)
            {
                name = "AmbientHullGreybox",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            var px = new Color32[W * H];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(0, 0, 0, 0);

            var plank = new Color32(150, 110, 70, 255);
            var wash = new Color32(95, 70, 45, 255);
            int cx = W / 2;
            for (int y = 2; y < H - 1; y++)
            {
                float t = (y - 2) / (float)(H - 4);                      // 0 stern → 1 bow
                float half = Mathf.Lerp(4.5f, 0.8f, t * t);              // taper to the bow
                int h = Mathf.Max(1, Mathf.RoundToInt(half));
                for (int x = cx - h; x < cx + h; x++)
                {
                    bool edge = x == cx - h || x == cx + h - 1 || y == 2;
                    px[y * W + x] = edge ? wash : plank;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), ppu);
        }

        /// <summary>
        /// The ambient buoy: the trap-arc's greybox silhouette (16×32 @ 32 PPU, bottom-centre pivot so
        /// the reused PlayerSubmerge waterline clips from the base up) with the FLOAT in the fisher's
        /// own colour — buoy colour = whose gear it is (ratified owner direction), so an NPC pot can
        /// never read as the player's yellow.
        /// </summary>
        /// <summary>The greybox float's widest half-width (px) and its pixels per unit: the shape it is
        /// drawn with, and so the radius its waterline arc wraps.</summary>
        private const int BuoyFloatRadiusPx = 5;
        private const int BuoyPixelsPerUnit = 32;

        private static Sprite BuildBuoySprite(Color floatTint)
        {
            const int W = 16, H = 32, ppu = BuoyPixelsPerUnit;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false, true)
            {
                name = "AmbientBuoyGreybox",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            var px = new Color32[W * H];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(0, 0, 0, 0);

            Color32 floatTop = floatTint;
            var floatBand = new Color32(30, 30, 40, 255);
            var spar = new Color32(120, 95, 70, 255);

            int cx = W / 2;
            for (int y = 14; y <= 30; y++)
            {
                float t = Mathf.InverseLerp(14f, 30f, y);
                int half = Mathf.RoundToInt(Mathf.Lerp(BuoyFloatRadiusPx, 2f, Mathf.Abs(t - 0.45f) * 1.8f));
                half = Mathf.Clamp(half, 1, BuoyFloatRadiusPx);
                Color32 c = (y >= 21 && y <= 23) ? floatBand : floatTop;
                for (int x = cx - half; x < cx + half; x++)
                    if (x >= 0 && x < W) px[y * W + x] = c;
            }
            for (int y = 0; y <= 16; y++)
            {
                px[y * W + cx - 1] = spar;
                px[y * W + cx] = spar;
            }

            tex.SetPixels32(px);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0f), ppu);
        }

        // ---- runtime shapes (allocated at activation only) ---------------------------------------

        private enum BuoyState { Hidden, Rising, Shown, Sinking }

        private sealed class Buoy
        {
            public string Id;                 // SnagTargets key — published while Shown
            public GameObject Root;
            public Transform Visual;
            public SpriteRenderer Renderer;
            public BuoyWaveVisual WaveVisual;
            public BuoyState State;
            public float Transition;
        }

        private sealed class Fisher
        {
            public string Id;                 // SnagTargets key — published while she lies-to
            public bool HullPublished;
            public GameObject Root;
            public Vector2 Position;
            public Vector2 Heading;
            public float CruiseSpeed;
            public float PhaseSlots;
            public Vector2[] Spots = System.Array.Empty<Vector2>();
            public int TargetSpotIndex;
            public Vector2 DepthCorrection;
            public Vector2 DepthHeading = Vector2.up;   // bow frame the correction was probed in
            public float DepthSpeedScale = 1f;
            public float SpeedFraction;                 // way she carries, 0..1 of cruise
            public bool Holding;                        // lying-to alongside the buoy
            public Buoy[] Buoys = System.Array.Empty<Buoy>();
        }

        private sealed class FleetRuntime
        {
            public AmbientFleetDef Def;
            public GameObject Root;
            public bool Active;
            public int PlannedDayIndex = int.MinValue;
            public int PlannedSeed;
            public Fisher[] Boats = System.Array.Empty<Fisher>();
            public Vector2[] BoatPositions = System.Array.Empty<Vector2>();
            public AmbientFleetWater Water;       // measured once per terrain and tide floor (WaterFor)
            public ITidalTerrain WaterTerrain;
        }
    }
}
