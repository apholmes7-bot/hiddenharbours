using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using HiddenHarbours.Core;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// DRIFTING SEAWEED — the runtime host of the region weed beds (owner ask 2026-07-08: "seaweed
    /// clumps that can get stuck on things and group together from the waves"; P1 the sea moves
    /// things, P3 a working coast wears its wrack). Clumps of weed ride the REAL sea — the sim's tidal
    /// current, the shared scene wind, and the ONE shared wave field — visibly converge into bigger
    /// clumps where the water gathers them, foul on the player's trap-buoy lines, and strand on ground
    /// a falling tide bares until the flood refloats them.
    ///
    /// <para><b>Decor tier, presentation-only, never saved (rule 5).</b> The weed drives NO gameplay
    /// and nothing about it persists: pieces are re-seeded per session (stable
    /// <see cref="AmbientParticleMath.Hash01(int,int)"/>, never <c>System.Random</c>) and every motion
    /// input is a deterministic shared signal. The frame-to-frame drift track is live/stateful exactly
    /// like the ambient fleet's steering — "reads deterministic samples, isn't bit-deterministic
    /// itself" — and feeds nothing deterministic-consumed.</para>
    ///
    /// <para><b>Self-installing, removable (ADR 0011 — the <c>TrapBuoyPresenter</c> /
    /// <c>AmbientFleetPresenter</c> convention).</b> A <see cref="RuntimeInitializeOnLoadMethod"/> host
    /// boots from the Resources <see cref="SeaweedLibrary"/>, owns its own plain root, and never
    /// touches authored/painted content or the builders. Content is data (ADR 0003): beds come from
    /// <see cref="SeaweedDef"/> assets; a bed activates only while its Def's region scene is active and
    /// the Core services (clock, environment, tidal terrain) are up. Cross-lane reads go through Core
    /// ONLY: <c>GameServices.Clock/Environment/TidalTerrain</c>, the shared <c>_WindWorld</c> /
    /// <c>_DayNightTint</c> globals, and the <see cref="TrapPlaced"/>/<see cref="TrapRemoved"/> signals
    /// for the player's buoy positions (the signals carry positions, so Fishing is never referenced).</para>
    ///
    /// <para><b>One sea, three reads.</b> Drift, bob and wobble all come off the SAME eased wave field
    /// every other floater rides: a per-presenter <see cref="WaveFieldAnimator"/> is ticked with the
    /// game-time delta and live weather (the <c>BoatWaveMotion</c>/<c>BuoyWaveVisual</c> pattern), then
    /// sampled under each piece — height lifts it, the surface SLOPE slides it toward the troughs (the
    /// cheap honest "the waves grouped them"), and the envelope scales the rocking. ⚠ Settings parity
    /// (ADR 0018 §(4)): the field/animator settings are the shared <c>Default</c>s every consumer
    /// starts from — keep them identical until GameConfig unifies them.</para>
    ///
    /// <para><b>Perf (rule 7).</b> Everything is pooled at activation (piece count bounded by the Def,
    /// one shared code-built blob sprite so the bed batches); zero per-frame allocation, no physics.
    /// Per-frame work is one field sample + a few vector ops per live piece; the merge/snag/strand/
    /// respawn logic runs on the slow tick (the ambient fleet's <c>SlowTickSeconds</c> pattern), pure
    /// and EditMode-tested in <see cref="SeaweedMath"/>.</para>
    ///
    /// <para><b>Sorting (the mesh-vs-sprite quirk).</b> Weed floats ON the water plane (a
    /// MeshRenderer, order −5) but under hulls/buoys, so each bed root carries a
    /// <see cref="SortingGroup"/> ("sort as 2D") and every piece takes a small camera-ward z nudge —
    /// the <see cref="SprayEmitter"/> recipe. Defaults slot it at −3: above the sea, under the mist
    /// haze (−2), hulls (0) and buoys (3). Verify in-editor against the water mesh — headless tests
    /// can't see mesh-vs-sprite depth.</para>
    /// </summary>
    public sealed class SeaweedPresenter : MonoBehaviour
    {
        // Cadences (presentation plumbing, not owner feel — feel tunables live on SeaweedDef).
        private const float GateCheckSeconds = 0.5f;   // how often the scene/services gate is re-evaluated
        private const float SlowTickSeconds = 0.5f;    // merge + snag + strand + respawn cadence

        private static SeaweedPresenter _instance;

        private SeaweedLibrary _library;
        private readonly List<BedRuntime> _beds = new();

        // The snag-target set: the player's placed buoys (positions off the Core signals — the exact
        // AmbientFleetPresenter read) merged with whatever else is in the water with a line (the Core
        // SnagTargets registry: the NPC fleet's buoys and lying-to hulls, radius = a hull's half-beam).
        // Dictionary for the player's identity, packed parallel buffers for the math, ids for the
        // "is it still there?" check. Rebuilt when the player's set changes and, on the slow tick, when
        // the registry's version moved — never per frame.
        private readonly Dictionary<string, Vector2> _playerBuoys = new();
        private Vector2[] _targetPositions = new Vector2[8];
        private float[] _targetRadii = new float[8];
        private string[] _targetIds = new string[8];
        private int _targetCount;
        private bool _anyTargetRadius;
        private int _targetsSeenVersion = -1;

        private float _nextGateCheck;
        private float _nextSlowTick;
        private bool _hasLastTime;
        private double _lastTimeSeconds;

        // Slow-tick cached terrain read (tide-aware), refreshed like the fleet's depth sampler.
        private ITidalTerrain _tickTerrain;
        private float _tickWaterLevel;

        // The shared eased field. Its settings come from GameConfig.WaveField via GameServices
        // (ADR 0018 §(5)) — the weed drifts on the same sea the water is drawn from, by construction
        // rather than by a comment asking two copies to be kept in step.
        private readonly WaveFieldAnimator _animator = new WaveFieldAnimator();

        private Sprite _greyboxBlob;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (_instance != null) return;
            var lib = Resources.Load<SeaweedLibrary>(SeaweedLibrary.ResourcesPath);
            if (lib == null || lib.Beds == null || lib.Beds.Length == 0) return;   // no beds authored — stay inert
            var go = new GameObject("[SeaweedPresenter]");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<SeaweedPresenter>();
            _instance._library = lib;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this) { Destroy(gameObject); return; }
            _instance = this;
            EventBus.Subscribe<TrapPlaced>(OnTrapPlaced);
            EventBus.Subscribe<TrapRemoved>(OnTrapRemoved);
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<TrapPlaced>(OnTrapPlaced);
            EventBus.Unsubscribe<TrapRemoved>(OnTrapRemoved);
            if (_instance == this) _instance = null;
        }

        // ---- buoy tracking (the Core-signal read — positions only, Fishing never referenced) ------

        private void OnTrapPlaced(TrapPlaced e)
        {
            if (string.IsNullOrEmpty(e.InstanceId)) return;
            _playerBuoys[e.InstanceId] = new Vector2(e.PosX, e.PosY);
            RebuildTargetBuffer();
        }

        private void OnTrapRemoved(TrapRemoved e)
        {
            if (string.IsNullOrEmpty(e.InstanceId) || !_playerBuoys.Remove(e.InstanceId)) return;
            RebuildTargetBuffer();
            ReleaseSnaggedOn(e.InstanceId);
        }

        /// <summary>The haul frees the wrack: anything fouled on that line goes back adrift where it lay
        /// (a hooked clump from the pivot it hangs at).</summary>
        private void ReleaseSnaggedOn(string id)
        {
            for (int b = 0; b < _beds.Count; b++)
            {
                var bed = _beds[b];
                for (int i = 0; i < bed.SnagId.Length; i++)
                {
                    if (bed.SnagId[i] != id) continue;
                    bed.SnagId[i] = null;
                    bed.Hooked[i] = false;
                    if (bed.State[i] == SeaweedMath.StateSnagged) bed.State[i] = SeaweedMath.StateDrifting;
                }
            }
        }

        /// <summary>Is the thing a piece is fouled on still in the water — the player's buoy, or an
        /// entry the fleet still publishes?</summary>
        private bool TargetExists(string id)
            => id != null && (_playerBuoys.ContainsKey(id) || SnagTargets.TryGet(id, out _));

        /// <summary>Repack the target buffers: the player's buoys first (radius 0 — a line), then the
        /// Core registry's entries. Called on a player change and on a slow tick that saw the registry's
        /// version move; never per frame.</summary>
        private void RebuildTargetBuffer()
        {
            IReadOnlyList<SnagTarget> live = SnagTargets.Active;
            int need = _playerBuoys.Count + live.Count;
            if (_targetPositions.Length < need)
            {
                int n = Mathf.NextPowerOfTwo(need);
                _targetPositions = new Vector2[n];
                _targetRadii = new float[n];
                _targetIds = new string[n];
            }
            _targetCount = 0;
            _anyTargetRadius = false;
            foreach (var kv in _playerBuoys)
            {
                _targetIds[_targetCount] = kv.Key;
                _targetRadii[_targetCount] = 0f;
                _targetPositions[_targetCount++] = kv.Value;
            }
            for (int i = 0; i < live.Count; i++)
            {
                SnagTarget t = live[i];
                if (_playerBuoys.ContainsKey(t.Id)) continue;      // the player's own id wins
                _targetIds[_targetCount] = t.Id;
                _targetRadii[_targetCount] = t.RadiusMeters;
                _targetPositions[_targetCount++] = t.Position;
                _anyTargetRadius |= t.RadiusMeters > 0f;
            }
            _targetsSeenVersion = SnagTargets.Version;
        }

        /// <summary>Nearest snag target within <paramref name="reach"/> of <paramref name="pos"/>, or −1:
        /// the round-1 squared-distance test while every target is a bare line (the byte-identical path),
        /// the rim-aware one once a hull is in the set.</summary>
        private int NearestTarget(Vector2 pos, float reach)
            => _anyTargetRadius
                ? SeaweedMath.NearestWithin(pos, _targetPositions, _targetRadii, _targetCount, reach)
                : SeaweedMath.NearestWithin(pos, _targetPositions, _targetCount, reach);

        // ---- drive ---------------------------------------------------------------------------------

        private void Update()
        {
            if (_library == null) return;

            if (Time.unscaledTime >= _nextGateCheck)
            {
                _nextGateCheck = Time.unscaledTime + GateCheckSeconds;
                EvaluateGate();
            }

            var clock = GameServices.Clock;
            var env = GameServices.Environment;
            if (clock == null || env == null) return;
            if (!AnyBedActive()) { _hasLastTime = false; return; }

            // Game-time delta (the BoatWaveMotion pattern): a paused clock freezes the sea and the weed.
            double now = clock.FlowSeconds;
            float dt = _hasLastTime ? Mathf.Max(0f, (float)(now - _lastTimeSeconds)) : 0f;
            _lastTimeSeconds = now;
            _hasLastTime = true;

            bool slowTick = Time.unscaledTime >= _nextSlowTick;
            if (slowTick) _nextSlowTick = Time.unscaledTime + SlowTickSeconds;

            Drive(env, now, dt, slowTick);
        }

        private bool AnyBedActive()
        {
            for (int i = 0; i < _beds.Count; i++)
                if (_beds[i].Active) return true;
            return false;
        }

        /// <summary>
        /// One drive step over every active bed: the slow-tick terrain refresh, ONE animator tick on the
        /// shared field, then the per-bed slow tick and per-frame ride. Split from <see cref="Update"/>
        /// so the two clocks the presenter reads — game time for the sea, wall time for the cadences —
        /// arrive as arguments, which is what lets a fixture step it deterministically
        /// (<see cref="StepForTests"/>) while play keeps the exact ordering it always had.
        /// </summary>
        private void Drive(IEnvironmentService env, double now, float dt, bool slowTick)
        {
            if (slowTick)
            {
                _tickTerrain = GameServices.TidalTerrain;
                _tickWaterLevel = env.WaterLevelAt(WaveFieldAnimator.HourTimeSeconds);
                if (SnagTargets.Version != _targetsSeenVersion) RebuildTargetBuffer();   // the fleet moved its gear
            }

            EnvironmentSample sample = env.Sample();
            WaveFieldSettings field = GameServices.WaveField;
            WaveFieldAnimatorSettings smoothing = GameServices.WaveFieldAnimator;
            WaveTrains trains = _animator.Tick(dt, WaveFieldAnimator.HourTimeSeconds, WaveFieldAnimator.GameTimeSeconds,
                                               sample.WindVector, sample.SeaState01,
                                               in field, in smoothing);

            Vector2 flow = sample.CurrentVector;
            Vector2 wind = AmbientGlobals.Wind;
            Color tint = AmbientGlobals.DayNightTint;

            for (int i = 0; i < _beds.Count; i++)
            {
                var bed = _beds[i];
                if (!bed.Active) continue;
                if (slowTick && bed.Seed != SeaweedMath.BedSeed(env.WorldSeed, bed.Def.Id)) ActivateBed(bed);   // a new game
                else if (slowTick) SlowTickBed(bed, now);
                UpdateBed(bed, dt, now, flow, wind, tint, trains.TotalAmplitude);
            }
        }

        // ---- activation gate (scene + services, the AmbientFleetPresenter shape) --------------------

        private void EvaluateGate()
        {
            string scene = SceneManager.GetActiveScene().name;
            bool servicesUp = GameServices.Ready && GameServices.TidalTerrain != null;

            for (int i = 0; i < _library.Beds.Length; i++)
            {
                var def = _library.Beds[i];
                if (def == null) continue;

                bool shouldRun = servicesUp &&
                                 (string.IsNullOrEmpty(def.RegionSceneName) ||
                                  string.Equals(scene, def.RegionSceneName, System.StringComparison.OrdinalIgnoreCase));

                BedRuntime bed = FindBed(def);
                if (shouldRun && bed == null)
                {
                    bed = BuildBed(def);
                    _beds.Add(bed);
                    ActivateBed(bed);
                }
                else if (shouldRun && !bed.Active)
                {
                    bed.Root.SetActive(true);
                    bed.Active = true;
                    ActivateBed(bed);      // fresh seeded population — never resume stale state (rule 5)
                }
                else if (!shouldRun && bed != null && bed.Active)
                {
                    bed.Root.SetActive(false);
                    bed.Active = false;
                }
            }
        }

        private BedRuntime FindBed(SeaweedDef def)
        {
            for (int i = 0; i < _beds.Count; i++)
                if (_beds[i].Def == def) return _beds[i];
            return null;
        }

        // ---- pool (allocated at activation only) -----------------------------------------------------

        private BedRuntime BuildBed(SeaweedDef def)
        {
            if (_greyboxBlob == null) _greyboxBlob = BuildWeedBlobSprite();

            int n = Mathf.Max(1, def.PieceCount);
            var bed = new BedRuntime
            {
                Def = def,
                Active = true,
                BedRect = new Rect(def.BedCenter - def.BedSize * 0.5f, def.BedSize),
                Pos = new Vector2[n],
                Bed = new float[n],
                State = new byte[n],
                Tier = new int[n],
                RespawnAt = new double[n],
                BornAt = new double[n],
                SnagUntil = new double[n],
                SnagId = new string[n],
                BaseRotDeg = new float[n],
                Tint = new Color[n],
                Renderers = new SpriteRenderer[n],
                AbsorbedBy = new int[n],
                ArtKey = new int[n],
                ArtIndex = new int[n],
                Drift = new Vector2[n],
                Hooked = new bool[n],
                HangRotDeg = new float[n],
                SnagPoint = new Vector2[n],
                SnagAnchorIndex = new int[n],
                NoSnagUntil = new double[n],
            };
            bed.SpeciesMask = def.WeedArt != null ? def.WeedArt.ResolveSpeciesMask(def.SpeciesFilter) : null;

            bed.Root = new GameObject("[SeaweedBed] " + def.Id);
            bed.Root.transform.SetParent(transform, worldPositionStays: true);
            // "Sort as 2D" so the sprite pool sorts by order against the water MeshRenderer (the #134
            // mesh-vs-sprite quirk — the SprayEmitter recipe, paired with the per-piece z nudge).
            var group = bed.Root.AddComponent<SortingGroup>();
            group.sortingOrder = def.SortingOrder;

            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("weed_" + i);
                go.transform.SetParent(bed.Root.transform, worldPositionStays: true);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = def.SortingOrder;
                go.SetActive(false);
                bed.Renderers[i] = sr;
                bed.State[i] = SeaweedMath.StateDormant;
            }
            return bed;
        }

        /// <summary>Seed the whole bed fresh (activation / region re-entry): every piece tries for a
        /// deep-enough, buoy-clear seeded spot; failures go dormant and retry on the slow tick.</summary>
        private void ActivateBed(BedRuntime bed)
        {
            var env = GameServices.Environment;
            var clock = GameServices.Clock;
            var terrain = GameServices.TidalTerrain;
            if (env == null || clock == null) return;

            _animator.Reset();          // snap to the live weather on wake — never ease across a gap
            _hasLastTime = false;

            bed.Seed = SeaweedMath.BedSeed(env.WorldSeed, bed.Def.Id);
            double now = clock.FlowSeconds;
            float waterLevel = env.WaterLevelAt(clock.TotalSeconds);

            for (int i = 0; i < bed.Pos.Length; i++)
            {
                bed.SnagId[i] = null;
                bed.Renderers[i].gameObject.SetActive(false);
                if (TrySpawn(bed, i, now, terrain, waterLevel))
                    bed.BornAt[i] = now - bed.Def.FadeInSeconds;   // the standing bed is already visible on arrival
            }
        }

        /// <summary>One respawn attempt run: up to MaxSpawnTries seeded candidates gated on current
        /// depth and buoy clearance. Success wires the piece as a fresh small drifting clump.</summary>
        private bool TrySpawn(BedRuntime bed, int i, double now, ITidalTerrain terrain, float waterLevel)
        {
            var def = bed.Def;
            for (int attempt = 0; attempt < Mathf.Max(1, def.MaxSpawnTries); attempt++)
            {
                Vector2 p = SeaweedMath.SpawnPoint(bed.Seed, i, bed.SpawnCounter++, bed.BedRect);

                float seabed = terrain != null ? terrain.ElevationAt(p) : float.NegativeInfinity;
                float depth = waterLevel - seabed;
                if (terrain != null && depth < def.MinSpawnDepthMeters) continue;
                if (NearestTarget(p, def.BuoySnagRadiusMeters) >= 0) continue;   // snagging is for drifters

                int key = (int)bed.Seed + i * 8191 + bed.SpawnCounter;
                var palette = def.Palette != null && def.Palette.Length > 0 ? def.Palette : null;
                bed.Pos[i] = p;
                bed.Bed[i] = seabed;
                bed.State[i] = SeaweedMath.StateDrifting;
                bed.Tier[i] = 0;
                bed.BornAt[i] = now;
                bed.SnagId[i] = null;
                bed.SnagUntil[i] = 0.0;
                bed.BaseRotDeg[i] = AmbientParticleMath.Hash01(key, 11) * 360f;
                bed.ArtKey[i] = key;
                bed.ArtIndex[i] = -1;
                bed.Drift[i] = Vector2.zero;
                bed.Hooked[i] = false;
                bed.HangRotDeg[i] = 0f;
                bed.SnagAnchorIndex[i] = 0;
                bed.NoSnagUntil[i] = 0.0;

                // Painted art rides WHITE — the palette is for the greybox blob and would mud the
                // art director's own ramps. See SeaweedMath.PieceTint for why, and its tests.
                bed.Tint[i] = SeaweedMath.PieceTint(UsesPaintedArt(def), palette, key);
                ApplyLook(bed, i);
                return true;
            }
            bed.State[i] = SeaweedMath.StateDormant;
            bed.RespawnAt[i] = now + bed.Def.RespawnSeconds;
            return false;
        }

        // ---- the slow tick (merge + snag + strand + respawn — the pure SeaweedMath transitions) -------

        private void SlowTickBed(BedRuntime bed, double now)
        {
            var def = bed.Def;
            int n = bed.Pos.Length;

            for (int i = 0; i < n; i++)
            {
                switch (bed.State[i])
                {
                    case SeaweedMath.StateDormant:
                        if (now >= bed.RespawnAt[i])
                            TrySpawn(bed, i, now, _tickTerrain, _tickWaterLevel);
                        break;

                    case SeaweedMath.StateSnagged:
                        // The line vanished (the buoy hauled, the fisher under way, the bed was inactive)
                        // → back adrift; the hold timed out → the clump breaks up and washes away
                        // (recycled), per the Def's release rule.
                        if (!TargetExists(bed.SnagId[i]))
                        {
                            bed.SnagId[i] = null;
                            bed.Hooked[i] = false;
                            bed.State[i] = SeaweedMath.StateDrifting;
                        }
                        else if (def.SnagReleaseSeconds > 0f && now >= bed.SnagUntil[i])
                        {
                            Recycle(bed, i, now);
                        }
                        break;

                    case SeaweedMath.StateStranded:
                        if (_tickTerrain != null &&
                            !SeaweedMath.NextStranded(true, _tickWaterLevel - _tickTerrain.ElevationAt(bed.Pos[i]),
                                                      def.StrandDepthMeters, def.RefloatDepthMeters))
                            bed.State[i] = SeaweedMath.StateDrifting;   // the flood took it back
                        break;

                    case SeaweedMath.StateDrifting:
                        if (SeaweedMath.OutsideBounds(bed.Pos[i], bed.BedRect, def.DriftBoundsPaddingMeters))
                        {
                            Recycle(bed, i, now);
                            break;
                        }
                        if (_tickTerrain != null) bed.Bed[i] = _tickTerrain.ElevationAt(bed.Pos[i]);
                        if (_tickTerrain != null &&
                            SeaweedMath.NextStranded(false, _tickWaterLevel - bed.Bed[i],
                                                     def.StrandDepthMeters, def.RefloatDepthMeters))
                        {
                            bed.State[i] = SeaweedMath.StateStranded;   // beached until a higher tide
                            break;
                        }
                        int hit = NearestTarget(bed.Pos[i], def.BuoySnagRadiusMeters);
                        if (hit >= 0 && now >= bed.NoSnagUntil[i]) Snag(bed, i, hit, now);
                        break;
                }
            }

            // The waves grouped them: converged pieces merge into bigger clumps (pure, in place).
            if (SeaweedMath.MergePass(bed.Pos, bed.State, bed.Tier, n,
                                      def.MergeRadiusMeters, def.MaxTier, bed.AbsorbedBy) > 0)
            {
                for (int i = 0; i < n; i++)
                    if (bed.AbsorbedBy[i] >= 0)
                    {
                        bed.SnagId[i] = null;
                        bed.Hooked[i] = false;
                        bed.RespawnAt[i] = now + def.RespawnSeconds;
                        bed.Renderers[i].gameObject.SetActive(false);
                    }
            }

            // Sync tier looks (scale/sprite) once per slow tick — merges may have grown clumps.
            for (int i = 0; i < n; i++)
                if (bed.State[i] != SeaweedMath.StateDormant) ApplyLook(bed, i);
        }

        /// <summary>
        /// A drifter met a line. <b>Round 2 (the frond hooks the line):</b> with the Def's
        /// <c>SnagByFrondTip</c> on and painted art that carries anchors, the frond tip leading the
        /// approach is nailed to the contact and the body is swung to lie down-transport of it — the sea
        /// pushed the clump past the line and it hangs off the tip that caught. <b>Round 1 (the knob-0
        /// path, and every clump without anchors):</b> the clump rests on <c>BuoyRestRadiusMeters</c>
        /// around the contact, on the side it drifted in from. All the geometry is the pure
        /// <see cref="SeaweedMath"/>; this only wires it.
        /// </summary>
        private void Snag(BedRuntime bed, int i, int hit, double now)
        {
            var def = bed.Def;
            Vector2 contact = SeaweedMath.ContactPoint(bed.Pos[i], _targetPositions[hit], _targetRadii[hit]);
            Vector2[] snags = def.SnagByFrondTip ? HookAnchors(bed, i) : null;

            if (snags != null && snags.Length > 0)
            {
                Vector2 approach = contact - bed.Pos[i];
                if (approach.sqrMagnitude < 1e-10f) approach = bed.Drift[i];
                int k = SeaweedMath.PickSnagAnchor(snags, snags.Length, bed.BaseRotDeg[i], approach);
                // The body streams the way the sea was carrying the clump; a clump that arrived on a
                // dead-slack sea hangs the way it approached.
                Vector2 down = bed.Drift[i].sqrMagnitude >= SeaweedMath.TransportDeadBandMetersPerSecond *
                                                             SeaweedMath.TransportDeadBandMetersPerSecond
                    ? bed.Drift[i] : approach;
                bed.HangRotDeg[i] = SeaweedMath.HangRotation(snags[k], down);
                bed.SnagPoint[i] = contact;
                bed.SnagAnchorIndex[i] = k;
                bed.Hooked[i] = true;
                bed.Pos[i] = SeaweedMath.PivotForAnchor(contact, snags[k], bed.HangRotDeg[i]);
            }
            else
            {
                bed.Hooked[i] = false;
                bed.Pos[i] = SeaweedMath.SnagAnchor(bed.Pos[i], contact, def.BuoyRestRadiusMeters);
            }

            bed.State[i] = SeaweedMath.StateSnagged;
            if (_tickTerrain != null) bed.Bed[i] = _tickTerrain.ElevationAt(contact);   // it rides where the buoy rides
            bed.SnagId[i] = _targetIds[hit];
            bed.SnagUntil[i] = now + def.SnagReleaseSeconds;
        }

        // ---- the art's own anchors (round 2) — read off the kit entry the piece wears -------------------

        /// <summary>The snag tips of the clump piece <paramref name="i"/> wears, in its sprite frame, or
        /// null for a greybox/legacy sprite (which then rests on the radius as round 1 did).</summary>
        private static Vector2[] HookAnchors(BedRuntime bed, int i)
        {
            var kit = bed.Def.WeedArt;
            int a = bed.ArtIndex[i];
            if (kit == null || a < 0 || a >= kit.Count) return null;
            return kit.Entries[a].Snags;
        }

        /// <summary>The tip a hooked piece hangs by (clamped — a merge may have swapped it onto a clump
        /// with fewer tips), or the pivot itself when the art carries none.</summary>
        private static Vector2 HookAnchor(BedRuntime bed, int i)
        {
            Vector2[] snags = HookAnchors(bed, i);
            if (snags == null || snags.Length == 0) return Vector2.zero;
            return snags[Mathf.Clamp(bed.SnagAnchorIndex[i], 0, snags.Length - 1)];
        }

        /// <summary>The drag tail of the clump piece <paramref name="i"/> wears, or zero (no alignment)
        /// for a sprite without one.</summary>
        private static Vector2 DragTail(BedRuntime bed, int i)
        {
            var kit = bed.Def.WeedArt;
            int a = bed.ArtIndex[i];
            if (kit == null || a < 0 || a >= kit.Count) return Vector2.zero;
            return kit.Entries[a].DragTail;
        }

        private void Recycle(BedRuntime bed, int i, double now)
        {
            bed.State[i] = SeaweedMath.StateDormant;
            bed.SnagId[i] = null;
            bed.Hooked[i] = false;
            bed.RespawnAt[i] = now + bed.Def.RespawnSeconds;
            bed.Renderers[i].gameObject.SetActive(false);
        }

        // ---- per-frame (drift + ride the field + look) ------------------------------------------------

        private void UpdateBed(BedRuntime bed, float dt, double now,
                               Vector2 flow, Vector2 wind, Color tint, float totalAmplitude)
        {
            var def = bed.Def;
            // ONE wind-fetch envelope for the whole bed (ADR 0027 #1): a bed is metres across and the
            // envelope turns over the fetch scale (tens of metres), so a march per frond would pay 24
            // height-map samples each for a number that does not change across it.
            float fetch = bed.Pos.Length > 0 ? GameServices.FetchEnvelopeAt(bed.Pos[0]) : 1f;
            for (int i = 0; i < bed.Pos.Length; i++)
            {
                var sr = bed.Renderers[i];
                if (bed.State[i] == SeaweedMath.StateDormant)
                {
                    if (sr.gameObject.activeSelf) sr.gameObject.SetActive(false);
                    continue;
                }

                var t = sr.transform;
                float bob, rotation;

                if (bed.State[i] == SeaweedMath.StateSnagged && bed.Hooked[i])
                {
                    // HUNG BY A FROND TIP (round 2): the sea is read AT THE ANCHOR — the tip is nailed
                    // to the line and the body swings about it. The hang eases to lie down-transport
                    // (the tide turns, the clump swings round), the sway is the wave under the tip, and
                    // a big enough swell tears it free.
                    Vector2 anchor = HookAnchor(bed, i);
                    WaveSample wave = _animator.Sample(bed.SnagPoint[i], fetch);
                    if (dt > 0f)
                    {
                        Vector2 transport = SeaweedMath.DriftVelocity(flow, def.FlowResponse, wind, def.WindResponse,
                                                                      wave.Slope, def.TroughSeek,
                                                                      def.MaxDriftSpeedMetersPerSecond);
                        bed.Drift[i] = transport;
                        bed.HangRotDeg[i] = SeaweedMath.HangAlignedRotation(transport, bed.HangRotDeg[i], anchor,
                                                                            def.DragAlignDegreesPerSecond, dt);
                    }
                    rotation = bed.HangRotDeg[i] + SeaweedMath.Wobble(wave.Height, totalAmplitude, def.SnagSwayDegrees);
                    bed.Pos[i] = SeaweedMath.PivotForAnchor(bed.SnagPoint[i], anchor, rotation);
                    bob = SeaweedMath.BobOffset(wave.Height, def.BobPerMeter, def.MaxBobMeters);

                    if (SeaweedMath.BreaksFree(wave.Height, def.SnagBreakWaveMeters))
                    {
                        // The swell tore it off the line: back adrift from where it hangs, immune for a
                        // spell so it clears the line instead of re-hooking on the next slow tick.
                        bed.State[i] = SeaweedMath.StateDrifting;
                        bed.SnagId[i] = null;
                        bed.Hooked[i] = false;
                        bed.NoSnagUntil[i] = now + def.SnagBreakFreeSeconds;
                    }
                }
                else
                {
                    WaveSample wave = _animator.Sample(bed.Pos[i], fetch);

                    if (bed.State[i] == SeaweedMath.StateDrifting && dt > 0f)
                    {
                        Vector2 v = SeaweedMath.DriftVelocity(flow, def.FlowResponse, wind, def.WindResponse,
                                                              wave.Slope, def.TroughSeek,
                                                              def.MaxDriftSpeedMetersPerSecond);
                        bed.Pos[i] += v * dt;
                        bed.Drift[i] = v;
                        // THE TAIL TRAILS THE SEA (round 2): ease toward the rotation at which the art's
                        // drag tail streams out behind the transport. Knob 0 → the hashed rotation stands.
                        bed.BaseRotDeg[i] = SeaweedMath.TailAlignedRotation(v, bed.BaseRotDeg[i], DragTail(bed, i),
                                                                            def.DragAlignDegreesPerSecond, dt);
                    }

                    // A STRANDED clump sits on the hard — bared ground doesn't heave, so no bob/wobble;
                    // drifting and (radius-rested) snagged pieces are IN the water and ride the field.
                    bool afloat = bed.State[i] != SeaweedMath.StateStranded;
                    bob = afloat ? SeaweedMath.BobOffset(wave.Height, def.BobPerMeter, def.MaxBobMeters) : 0f;
                    float wobble = afloat ? SeaweedMath.Wobble(wave.Height, totalAmplitude, def.WobbleMaxDegrees) : 0f;
                    rotation = bed.BaseRotDeg[i] + wobble;
                }

                // The tide draws weed where it draws a buoy: up-screen on the flood, on the ground where it lies dry.
                float rise = TidalRide.SurfaceRiseNow(bed.Bed[i]);
                t.position = new Vector3(bed.Pos[i].x, bed.Pos[i].y + rise + bob, -def.CameraZOffset);
                t.localRotation = Quaternion.Euler(0f, 0f, rotation);

                float fade = def.FadeInSeconds > 0f
                    ? Mathf.Clamp01((float)(now - bed.BornAt[i]) / def.FadeInSeconds) : 1f;
                Color col = bed.Tint[i] * tint;      // dim/warm with the shared day/night look
                col.a = def.MaxAlpha * fade;
                sr.color = col;

                if (!sr.gameObject.activeSelf) sr.gameObject.SetActive(true);
            }
        }

        /// <summary>True when this bed has painted art to draw (and so must not be palette-tinted).</summary>
        private static bool UsesPaintedArt(SeaweedDef def) => def.WeedArt != null && def.WeedArt.Count > 0;

        /// <summary>
        /// Set a piece's sprite for its size tier.
        ///
        /// <para><b>Painted kit (the normal path):</b> pick the clump the art director drew NEAREST this
        /// tier's footprint and draw it at <b>scale 1</b> — native pixels, no resampling. The kit spans
        /// 0.45–2.0 m, so the tier ladder is a target to match against rather than a size to force art
        /// into. Forcing it is what the legacy path below does, and on pixel art it comes apart on the
        /// grid.</para>
        ///
        /// <para><b>Legacy / greybox fallback:</b> the old behaviour exactly — one sprite per tier (or
        /// the code-built blob), rescaled so its width IS the tier footprint whatever its PPU.</para>
        /// </summary>
        private void ApplyLook(BedRuntime bed, int i)
        {
            var def = bed.Def;
            int tier = Mathf.Clamp(bed.Tier[i], 0, def.MaxTier);
            float footprint = def.TierSizesMeters != null && def.TierSizesMeters.Length > 0
                ? def.TierSizesMeters[Mathf.Clamp(tier, 0, def.TierSizesMeters.Length - 1)] : 1f;
            var sr = bed.Renderers[i];

            if (UsesPaintedArt(def))
            {
                var kit = def.WeedArt;
                int key = bed.ArtKey[i];
                int ramp = SeaweedMath.PickRamp(def.RampWeights,
                                                kit.Ramps != null ? kit.Ramps.Length : 0, key);
                int pick = SeaweedMath.PickWeedArt(footprint, kit.Sizes, kit.SpeciesIndices,
                                                   kit.RampIndices, kit.Count,
                                                   bed.SpeciesMask, ramp, key);
                if (pick >= 0)
                {
                    Sprite painted = kit.Entries[pick].Sprite;
                    if (painted != null)
                    {
                        if (sr.sprite != painted) sr.sprite = painted;
                        // Native size: the art IS the footprint. Reset in case this piece was
                        // previously drawn on the fallback path.
                        if (sr.transform.localScale != Vector3.one) sr.transform.localScale = Vector3.one;
                        bed.ArtIndex[i] = pick;        // the anchors the piece hangs and trails by
                        return;
                    }
                }
                // Fall through: a kit with a hole in it still draws a blob rather than nothing.
            }

            bed.ArtIndex[i] = -1;                      // no anchors: rests on the radius, never aligns
            Sprite sprite = def.TierSprites != null && tier < def.TierSprites.Length && def.TierSprites[tier] != null
                ? def.TierSprites[tier] : _greyboxBlob;
            if (sr.sprite != sprite) sr.sprite = sprite;

            float width = sprite != null ? Mathf.Max(0.01f, sprite.bounds.size.x) : 1f;
            float scale = footprint / width;
            sr.transform.localScale = new Vector3(scale, scale, 1f);
        }

        // ---- the code-built greybox blob (no asset dependency — replaced by the Def's painted weed) ----

        /// <summary>
        /// A lobed organic blob (32×24 @ 32 PPU ≈ 1×0.75 m at scale 1), white-with-alpha so the Def's
        /// palette tints it — with a few interior gaps and tone speckles so it reads as matted weed,
        /// not a disc. ONE shared sprite → every piece in every bed batches (rule 7). Deterministic
        /// (hash, no RNG), point-filtered pixel-art like the project's other generated sprites.
        /// </summary>
        private static Sprite BuildWeedBlobSprite()
        {
            const int W = 32, H = 24, ppu = 32;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false, true)
            {
                name = "SeaweedBlobGreybox",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            var px = new Color32[W * H];
            float cx = (W - 1) * 0.5f, cy = (H - 1) * 0.5f;
            float rx = W * 0.5f, ry = H * 0.5f;

            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float dx = (x - cx) / rx, dy = (y - cy) / ry;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx);
                // A lobed rim: two harmonics wobble the radius so the outline reads organic.
                float rim = 0.78f + 0.14f * Mathf.Sin(3f * ang + 1.3f) + 0.08f * Mathf.Sin(7f * ang + 4.2f);

                byte a = 0;
                if (d <= rim)
                {
                    a = 255;
                    int key = y * W + x;
                    if (d < rim * 0.75f && AmbientParticleMath.Hash01(key, 5) < 0.07f) a = 0;      // frond gaps
                    else if (AmbientParticleMath.Hash01(key, 9) < 0.18f) a = 200;                  // tone speckle
                }
                px[y * W + x] = new Color32(255, 255, 255, a);
            }

            tex.SetPixels32(px);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), ppu);
        }

        // ---- test seams (internal — the PlayMode fixture drives one deterministic step at a time) -------

        /// <summary>
        /// Install a presenter over <paramref name="library"/> that never runs its own
        /// <see cref="Update"/> — the fixture calls <see cref="StepForTests"/> with an explicit game-time
        /// delta and slow-tick flag, so a 60 s scripted run is the same 60 s on every machine (wall-clock
        /// cadences are what make the live presenter non-reproducible frame for frame). Replaces any
        /// self-installed host for the rest of the play session; tests only.
        /// </summary>
        internal static SeaweedPresenter InstallForTests(SeaweedLibrary library)
        {
            if (_instance != null)
            {
                var stale = _instance;
                _instance = null;
                Destroy(stale.gameObject);
            }
            var go = new GameObject("[SeaweedPresenter:test]");
            var presenter = go.AddComponent<SeaweedPresenter>();
            presenter._library = library;
            presenter.enabled = false;          // the fixture steps it; Update never runs
            return presenter;
        }

        /// <summary>One <see cref="Update"/> worth of work at an explicit <paramref name="dt"/> (game
        /// seconds) with the slow tick forced on or off: the gate first, exactly as play does, then the
        /// drive. The clock's <c>FlowSeconds</c> is read for "now" — advance the test clock by the
        /// same dt before each call.</summary>
        internal void StepForTests(float dt, bool slowTick)
        {
            EvaluateGate();
            var clock = GameServices.Clock;
            var env = GameServices.Environment;
            if (clock == null || env == null || !AnyBedActive()) return;
            Drive(env, clock.FlowSeconds, dt, slowTick);
        }

        /// <summary>The live beds, read-only, for a fixture asserting on positions and states.</summary>
        internal IReadOnlyList<BedRuntime> BedsForTests => _beds;

        // ---- runtime shape (allocated at activation only) ----------------------------------------------

        internal sealed class BedRuntime
        {
            public SeaweedDef Def;
            public GameObject Root;
            public bool Active;
            public uint Seed;
            public Rect BedRect;
            public int SpawnCounter;          // session-local attempt salt (decor — recreated per session)

            public Vector2[] Pos;
            public float[] Bed;               // seabed elevation under each piece, read when it moves
            public byte[] State;              // SeaweedMath.State*
            public int[] Tier;
            public double[] RespawnAt;
            public double[] BornAt;
            public double[] SnagUntil;
            public string[] SnagId;
            public float[] BaseRotDeg;
            public Color[] Tint;
            public SpriteRenderer[] Renderers;
            public int[] AbsorbedBy;          // merge scratch, pre-allocated

            /// <summary>The piece's seeded art key, kept from its spawn so the painted clump it wears
            /// (and above all its ramp row) stays stable for the piece's life instead of re-rolling
            /// every time a merge re-runs ApplyLook.</summary>
            public int[] ArtKey;

            /// <summary>Index into the kit's entries of the clump the piece currently wears (−1 = the
            /// greybox blob / a legacy sprite) — where its snag tips and drag tail are read from.</summary>
            public int[] ArtIndex;

            // ---- round 2: the art's own anchors ----
            /// <summary>Last frame's transport (m/s) — the drift a drifter moved by, or the set past a
            /// hung clump; the direction the body hangs from a fresh hook.</summary>
            public Vector2[] Drift;
            /// <summary>True while a snagged piece hangs by a frond tip (round 2); false for the round-1
            /// radius rest. Only meaningful in <see cref="SeaweedMath.StateSnagged"/>.</summary>
            public bool[] Hooked;
            /// <summary>A hung piece's hang rotation (degrees) before the sway — eased toward
            /// down-transport of its anchor.</summary>
            public float[] HangRotDeg;
            /// <summary>The world point a hung piece's anchor is nailed to (the buoy's line, a hull's rim).</summary>
            public Vector2[] SnagPoint;
            /// <summary>Which of the worn clump's snag tips holds it (clamped on read — a merge may swap the art).</summary>
            public int[] SnagAnchorIndex;
            /// <summary>Clock time before which a piece that broke free will not foul again.</summary>
            public double[] NoSnagUntil;

            /// <summary>The bed's species filter resolved against the kit ONCE at activation — null
            /// means every species. Resolving per piece would allocate on the spawn path.</summary>
            public bool[] SpeciesMask;
        }
    }
}
