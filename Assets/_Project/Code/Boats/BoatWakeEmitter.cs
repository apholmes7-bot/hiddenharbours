using System.Collections.Generic;
using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Boats
{
    /// <summary>
    /// The self-installing driver for the boat WAKE — a pooled foam-particle trail that realises the owner's
    /// brief in full: "the wake animation [should] follow the boat, it needs to travel with the current as the
    /// waves distort it, once it loses force a distance from the boat it dissipates." The actual feel-math lives
    /// in the pure, EditMode-tested <see cref="WakeParticleSystem"/>; this MonoBehaviour is the thin Unity shell
    /// that finds the boats, reads the deterministic sim through Core, ticks the particle systems, and draws the
    /// foam through a fixed pool of <see cref="SpriteRenderer"/>s.
    ///
    /// <para><b>Why pooled particles (not a TrailRenderer).</b> A boat-locked TrailRenderer is rigidly tied to
    /// the hull — it cannot <i>advect with the current</i> independently of the boat, nor <i>dissipate</i> on its
    /// own once shed. Foam puffs that are shed and then live their own life are the only architecture that
    /// satisfies all four brief points at once.</para>
    ///
    /// <para><b>Self-installing (mirrors <c>GrassWindBridge</c> / the audio director).</b> A
    /// <see cref="RuntimeInitializeOnLoadMethod"/> spawns ONE hidden <c>[DontDestroyOnLoad]</c> host before the
    /// first scene, so the owner needs NO builder change and NO builder re-run — sail any boat and it leaves a
    /// wake. The host discovers <see cref="BoatController"/>s on a throttled scan and gives each a per-boat rig
    /// (its own <see cref="WakeParticleSystem"/> + a slice of the shared sprite pool).</para>
    ///
    /// <para><b>Graded by hull (the owner's brief).</b> The wake scales with hull SIZE + WEIGHT + SPEED: each
    /// tick it blends <see cref="BoatHullDef.LengthMeters"/> (size), <see cref="BoatHullDef.MassKg"/> (weight) and
    /// the live speed into one magnitude (the pure, EditMode-tested <see cref="WakeGrading"/>), picks an authored
    /// graded plume TIER (Small/Medium/Large/Huge) from tunable thresholds, and grows the foam footprint to match —
    /// so a bigger/heavier hull, or the same hull pushed harder, throws a visibly bigger wake, and future heavier
    /// hulls scale automatically (driven off the hull stats, never a per-hull hard-code). The tier sprites are
    /// built once from the authored textures via the <see cref="WakeSpriteLibrary"/> (Resources); if a load fails
    /// the plume falls back to the procedural foam puff so a bad load never leaves an invisible wake. A graded
    /// <b>BOW SPRAY</b> rides the same machinery at the other end of the hull (<see cref="BowSprayGrading"/>) with
    /// its own SPEED-FORWARD config, so the slow dory shows only a gradual wisp and faster hulls earn the sheet.</para>
    ///
    /// <para><b>The DEPOSITED TRAIL + DYNAMIC BOW WAVE (owner ask 2026-07-23).</b> The wake is no longer a
    /// boat-locked stamp: foam churn and shoulder wavelets are DEPOSITED at the stern's swept track per metre
    /// of travel (<see cref="WakeTrailMath"/>), persist + decay WHERE THEY WERE LAID, and spread outward at
    /// <c>speed·tan(Kelvin angle)</c> so the V EMERGES in world space and curves through turns. The
    /// boat-attached plume/spray sprites are alive (a bounded deterministic churn pulse; the rigid plume
    /// fades with turn rate, handing hard turns to the trail), and the bow throws pooled DROPLETS off the
    /// cutwater that she drives past.
    /// <b>The rendered READ (owner playtest 2026-07-23, same day):</b> the trail reads as a wake in three
    /// zones — a dense BUBBLING CHURN BAND right behind the transom (big, overlapping, short-lived foam
    /// puffs that boil while young — "bubble close to the boat, be foamy close to the boat"), a fading
    /// centre lane, and the LONG PATTERN: shoulder streaks BAKED along the emergent arm's analytic
    /// direction (never their decaying velocity — that read as horizontal dashes) at a length that
    /// GUARANTEES neighbour overlap (<see cref="WakeTrailMath.ArmStreakLength"/>), so the arms fuse into
    /// long coherent lines. While the displaced sea is active (ADR 0023), every wake element rides
    /// <c>ShoreFadeMath.DisplacedHeight</c> of the shared swell under its OWN position, with the
    /// exaggeration + band read live from the Core <see cref="DisplacedSea"/> seam — never a config copy;
    /// displaced OFF, everything sits on the flat plane exactly as before (the A/B contract).</para>
    ///
    /// <para><b>Seam discipline (rule 4) &amp; determinism (rule 5).</b> Reads the boat through its public
    /// surface (<see cref="BoatController.Velocity"/>, <see cref="BoatController.IsAground"/>,
    /// <see cref="BoatController.Hull"/> for size/weight, bow = <c>transform.up</c>) and the sea ONLY through the
    /// Core <see cref="GameServices.Environment"/> accessor
    /// (the same <see cref="EnvironmentSample.CurrentVector"/> / <see cref="EnvironmentSample.SeaState"/> the
    /// water shader reads, so wake + water move together) — never the Environment concrete classes. It drives no
    /// simulation and saves nothing; the per-puff jitter is a deterministic hash, not <see cref="System.Random"/>.
    /// <b>Performance (rule 7):</b> fixed sprite pools (no per-frame allocation), a handful of shared sprites —
    /// the foam puff, the crest line, and the ≤4 graded tier plumes — all batched, sim sampled once per throttled
    /// tick. Mobile-portable.</para>
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(20)]
    public sealed class BoatWakeEmitter : MonoBehaviour
    {
        [Header("Wake feel (all tunable — no magic numbers, rule 6)")]
        [Tooltip("Every knob of the wake — shed-rate, V angle, lifetime, fade/spread, current-advect, decay, " +
                 "wave-distort, foam size. Tune to taste; defaults are a lively inshore greybox wake.")]
        [SerializeField] private WakeConfig _config = WakeConfig.Default;

        [Header("Wake CREST LINES (the little waves you see, not just foam)")]
        [Tooltip("The Kelvin wake's visible wave CRESTS — the thin, elongated feather-wave streaks that peel " +
                 "off the hull along the diverging V arms — as a SECOND pooled stream ALONGSIDE the foam " +
                 "bubbles. Same shed/advect/fade/lifetime infrastructure; a lighter, longer, oriented look. " +
                 "Every knob is tunable; defaults read a subtle feathered wake, not a busy one.")]
        [SerializeField] private WakeLineConfig _lineConfig = WakeLineConfig.Default;

        [Header("Wake GRADING (bigger/heavier/faster hull → a bigger wake — owner's brief)")]
        [Tooltip("How the wake tier (Small/Medium/Large/Huge authored plume) is chosen per boat, per tick from a " +
                 "blend of hull SIZE (LengthMeters) + WEIGHT (MassKg) + live SPEED. Every reference range, blend " +
                 "weight and tier threshold is tunable here — nothing is hard-coded to the current hulls, so future " +
                 "heavier hulls scale automatically. Also grows the foam footprint with the grade so the whole " +
                 "wake stays coherent.")]
        [SerializeField] private WakeGradeConfig _grade = WakeGradeConfig.Default;

        [Header("BOW SPRAY (speed-forward, gentle on the dory — owner's brief)")]
        [Tooltip("The graded spray at the cutwater: the same size+weight+speed blend as the wake but with its " +
                 "OWN speed-forward weights and a HIGHER speed onset, so the slow dory shows at most a subtle " +
                 "gradual wisp at a hard row and the full sheet is reserved for the faster hulls to come. Every " +
                 "number is tunable here.")]
        [SerializeField] private BowSprayGradeConfig _spray = BowSprayGradeConfig.Default;

        [Header("TRAIL DEPOSITION (owner ask 2026-07-23: the wake LEAVES A TRAIL, laid in world space)")]
        [Tooltip("The world-deposited trail: wavelet + churn deposits laid at the stern per metre of track, " +
                 "persisting and decaying WHERE THEY WERE LAID (the trail curves through turns), spreading " +
                 "outward at boatSpeed·tan(Kelvin angle) so the V emerges in world space instead of being " +
                 "stamped on the boat. Also the live-plume knobs (churn pulse + turn fade). Every number is " +
                 "tunable; deposits are hard-capped per tick so the pools can never flood.")]
        [SerializeField] private WakeTrailConfig _trail = WakeTrailConfig.Default;

        [Header("BOW WAVE (owner ask 2026-07-23: water visibly crashing against the bow)")]
        [Tooltip("The dynamic bow wave: a churn pulse on the authored spray sheet (it boils instead of " +
                 "sitting glued) plus pooled droplets thrown off the cutwater and left behind in world " +
                 "space as she drives past. Grading (tier, size, the dory-gentle onset) stays in the BOW " +
                 "SPRAY config above — this only animates it.")]
        [SerializeField] private BowWaveConfig _bowWave = BowWaveConfig.Default;

        [Header("THE WAKE WAVE (owner ask 2026-08-06: a real wave, not the old wake sprite)")]
        [Tooltip("The deposited WAKE WAVE that replaces the authored plume decal: crest segments laid " +
                 "in world space along the emergent V arms and across the transom, each carrying an " +
                 "AMPLITUDE in metres that lifts it up-screen (through the displaced sea's own shared " +
                 "exaggeration), sizes it, and collapses over its life. Every knob is tunable; " +
                 "Enabled = false falls back to the flat white crest LINES for an A/B.")]
        [SerializeField] private WakeWaveConfig _wave = WakeWaveConfig.Default;

        [Header("THE AGE RAMP (owner ask 2026-08-27: churn white, then through the sea's blues)")]
        [Tooltip("How churned water AGES in COLOUR: born at the sea's own foam anchor, then walking into " +
                 "the water it rides on — foam, the lifted water, then the water itself at its own depth " +
                 "(W4-1) — over each element's life, with a " +
                 "per-particle scatter so one churn holds many ages at once instead of reading as a " +
                 "single sheet. Foam and water are the LIVE ones the sea is drawing itself with (ADR 0015), " +
                 "read through the Core SeaPalette seam — never invented here. Strength = 0 restores the " +
                 "flat serialized tints below, bit-exact (the A/B).")]
        [SerializeField] private WakeAgeRamp _ageRamp = WakeAgeRamp.Default;

        [Header("BUBBLES (owner ask 2026-08-27: individually noticeable things, not a pattern)")]
        [Tooltip("The discrete bubble stream: bubbles form in bursts where the hull works the water " +
                 "(stern churn and the stem), each with its own size, life, shade and drift, and each " +
                 "POPS on its own clock rather than fading like foam. Enabled = false is the revert — " +
                 "no pool ticked, no renderers built, nothing drawn.")]
        [SerializeField] private WakeBubbleConfig _bubbles = WakeBubbleConfig.Default;

        [Header("BOW IMPACT (owner eyeball 2026-08-27: the bow must not read as the stern)")]
        [Tooltip("Drive the bow splash from IMPACT — speed x sea state through the displaced-sea seam — " +
                 "with bursty per-droplet throws that hold and then fall back. The stern's churn is " +
                 "continuous and long-lived; a bow splash is a collision, and giving the two the same " +
                 "arrival law and the same death is what made them read as one effect twice. " +
                 "Enabled = false restores the shipped metered stream, keyed to speed alone.")]
        [SerializeField] private BowImpactConfig _bowImpact = BowImpactConfig.Default;

        // Displaced sea (ADR 0023 — the wake rides the same sea the boat rides): the wave field comes
        // from GameConfig.WaveField via GameServices (ADR 0018 §(5)), so the foam rides the same swell
        // as the hull and the drawn surface BY CONSTRUCTION, not by a parity comment. The exaggeration
        // + shore band were never tuned here either — they arrive live from the Core DisplacedSea seam.

        [Header("Pool & render")]
        [Tooltip("Max live foam puffs PER BOAT. The pool is fixed and recycled — zero per-frame allocation.")]
        [Min(8)] [SerializeField] private int _poolPerBoat = 96;
        [Tooltip("Max live crest-LINE streaks PER BOAT (a separate fixed, recycled pool). Kept smaller than the " +
                 "foam pool — a few crisp crests read richer than a wall of lines.")]
        [Min(0)] [SerializeField] private int _linePoolPerBoat = 48;
        [Tooltip("Max live BOW-WAVE droplets PER BOAT (a third fixed, recycled pool). Spray is flecks with " +
                 "a sub-second life, not foam — but the impact stream throws in BURSTS, so the pool is " +
                 "sized against its own arithmetic: 34/s at a 0.45 s life is a steady-state population " +
                 "near 15, and 48 carries the burstiest cluster several times over without ever growing.")]
        [Min(0)] [SerializeField] private int _dropletPoolPerBoat = 48;
        [Tooltip("Max live BOW-SHOULDER foam dots PER BOAT: the bow's own small allowance (its own fixed, recycled " +
                 "pool, so it never takes a slot from the droplets or the sea's foam). A dot lives well under a " +
                 "second beside the stem (BowImpactConfig.Shoulder*), so it never reaches the stern. 0 = none.")]
        [Min(0)] [SerializeField] private int _shoulderPoolPerBoat = 64;
        [Tooltip("Max live STERN-ROLL crests PER BOAT (a fourth fixed, recycled pool — the wake wave's " +
                 "transom segment). Its own pool rather than a share of the crest pool so the arms' " +
                 "overlap law and the roll's much shorter life never compete for slots.")]
        [Min(0)] [SerializeField] private int _transomPoolPerBoat = 24;
        [Tooltip("Max live BUBBLES PER BOAT (a fifth fixed, recycled pool). Sized against the stream's own " +
                 "arithmetic: at the shipped 26/s and a 1.1 s life the steady-state population is ~29, so " +
                 "64 carries the burstiest cluster with room to spare and never grows.")]
        [Min(0)] [SerializeField] private int _bubblePoolPerBoat = 64;
        [Tooltip("How many boats to drive at once (each gets its own pool). One active player boat dominates; " +
                 "spare slots cover NPC traffic when it arrives.")]
        [Min(1)] [SerializeField] private int _maxBoats = 4;
        [Tooltip("How many boats that are not the player's (NPC hulls moved by their own day, registered through " +
                 "Core's WakeSources) get a wake at once. Their own slots: they never take a player boat's.")]
        [Min(0)] [SerializeField] private int _maxSources = 4;
        private int _sourceRigs;
        [Tooltip("Foam tint. White-ish reads as sea-foam over the blue water; the alpha is driven per-puff by the fade.")]
        [SerializeField] private Color _foamColor = new Color(0.92f, 0.96f, 1f, 1f);
        [Tooltip("Crest-LINE tint. A lighter, cooler-than-foam wave-crest colour so the lines read as the small " +
                 "waves peeling off the hull rather than white churn. Alpha is driven per-streak by the fade.")]
        [SerializeField] private Color _lineColor = new Color(0.78f, 0.90f, 0.98f, 1f);
        [Tooltip("WAKE-WAVE tint — a near-white multiplier, because the wave sprite already carries its own " +
                 "crest/trough shading in its RGB (a lit crest ABOVE the waterline, a darker hollow below). " +
                 "Tinting it hard would flatten the profile back into a painted line, which is the thing it " +
                 "replaced. Alpha is driven per-crest by the fade and the wave's own Opacity.")]
        [SerializeField] private Color _waveColor = new Color(1f, 1f, 1f, 1f);
        [Tooltip("Bow-spray tint. Bright white droplets off the cutwater; the alpha is driven by the spray's " +
                 "speed-onset ramp (the dory only ever sees a faint fraction of it).")]
        [SerializeField] private Color _sprayColor = new Color(0.95f, 0.98f, 1f, 1f);
        [Tooltip("Sorting layer name for the wake sprites (leave blank for the default layer).")]
        [SerializeField] private string _sortingLayer = "";
        [Tooltip("Order in the sorting layer. Foam should sit ABOVE the water plane but BELOW the boat hull.")]
        [SerializeField] private int _sortingOrder = -1;
        [Tooltip("Order for the crest LINES. One BELOW the foam by default so the bright foam bubbles read on " +
                 "top of the fainter wave-crest streaks (both still above the water plane, below the hull).")]
        [SerializeField] private int _lineSortingOrder = -2;
        [Tooltip("Order for the graded PLUME (the broad authored wake sprite). BELOW the foam + crest lines by " +
                 "default so it reads as the base wash they sit on top of — still above the water plane, below the hull.")]
        [SerializeField] private int _plumeSortingOrder = -3;
        [Tooltip("Order for the BOW SPRAY. Same band as the foam by default — above the water plane, below the " +
                 "hull, so the droplets read as kicked up at the cutwater without covering the boat.")]
        [SerializeField] private int _spraySortingOrder = -1;
        [Tooltip("Order for the BUBBLES. The same wake band as the foam and spray (-1): safely above the " +
                 "Sea plane (-5) and safely below the hull (0), which is the ordering that actually " +
                 "matters. Bubbles vs foam WITHIN that band is left to the renderer rather than claimed " +
                 "here — there is no integer between -1 and the hull, and both are wake elements at " +
                 "similar alpha, so a tie reads the same either way. Raise it only if the owner wants " +
                 "bubbles over the hull.")]
        [SerializeField] private int _bubbleSortingOrder = -1;

        [Header("Cadence")]
        [Tooltip("How often (Hz) the wake sim ticks (emit + advect + render). The sea is slow; the boat moves " +
                 "smoothly — a handful of Hz reads fine and stays cheap. Matches the water's refresh idiom.")]
        [Min(5f)] [SerializeField] private float _tickHz = 30f;
        [Tooltip("How often (Hz) to re-scan the scene for boats (cheap; boats don't appear often).")]
        [Min(0.25f)] [SerializeField] private float _rescanHz = 1f;

        // ---- runtime ----------------------------------------------------------------------------------------
        private readonly List<WakeRig> _rigs = new();
        // The AERATED BUBBLE RAFTS (owner 2026-08-06: "it should BUBBLE, not paint a solid line"). A small
        // fixed set built once at boot and shared by every particle of every boat; a pool slot keeps the
        // raft (and mirror) it was built with, so nothing is assigned per frame and the wake still batches.
        // [variant][age rung] — the rung is what lets an ageing puff open up (2026-08-07 dispersal).
        private Sprite[][] _foamSprites;
        private Sprite _lineSprite;
        // The WAKE WAVE's crest sprite — one shared sprite carrying the crest/trough profile in its RGB.
        private Sprite _waveSprite;
        // The four GRADED plume sprites [Small, Medium, Large, Huge], built once from the authored textures.
        // Any slot may be null if the library/texture failed to load — the rig falls back to the foam puff so a
        // bad load never leaves an invisible plume.
        private Sprite[] _tierSprites;
        // The four graded BOW SPRAY sprites [Small, Medium, Large, Huge] — same build, same per-tier fallback.
        private Sprite[] _spraySprites;
        // The single-bubble films (owner ask 2026-08-27). A tiny shared set, one per variant, assigned to a
        // pool slot ONCE at build so nothing is written per frame and the whole stream still batches.
        // Null while the stream is disabled — the revert costs no memory (rule 7).
        private Sprite[] _bubbleSprites;
        private float _tickTimer;
        private float _rescanTimer;
        // The wake's own eased wave-field animator (the BuoyWaveVisual pattern): ticked once per wake tick
        // with the live wind/sea-state so, while the displaced sea is active, every wake element can read
        // the height of the SAME swell under its own world position and ride it. Presentation-only state.
        private readonly WaveFieldAnimator _seaAnimator = new WaveFieldAnimator();

        // ==== self-install (one hidden persistent host, like GrassWindBridge) ==============================

        private static bool _installed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            if (_installed) return;
            _installed = true;
            var host = new GameObject("BoatWakeEmitter") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
            host.AddComponent<BoatWakeEmitter>();
        }

        // The live host, so a sibling Boats presenter (the oar splash) can draw with the SAME foam
        // rafts instead of building a second set. Null outside play and before the host installs.
        private static BoatWakeEmitter _shared;

        /// <summary>
        /// The wake's own foam raft sprites, <c>[variant][age rung]</c> — built once by the wake host
        /// and shared, so foam laid by an oar is the same pixel foam the hull trails. Null when no
        /// wake host is alive (EditMode, or before the first scene); a caller then draws nothing.
        /// </summary>
        internal static Sprite[][] SharedFoamRafts => _shared != null ? _shared._foamSprites : null;

        private void OnDestroy()
        {
            if (_shared == this) _shared = null;
        }

        private void Awake()
        {
            _shared = this;
            _foamSprites = BuildFoamSprites(_trail.FoamAeration, _trail.FoamAgeErosion);
            _lineSprite = BuildLineSprite();
            _waveSprite = BuildWaveSprite(_wave.CrestUndulation);
            // The single-bubble films. Built only when the stream is on, so the revert costs no memory
            // either (the same discipline the age-erosion ladder keeps).
            _bubbleSprites = _bubbles.Enabled ? BuildBubbleSprites() : null;

            // ONE library load feeds both graded sprite sets. The pivot must sit on the art's BOAT end
            // whichever way the art is authored: the serialized pivot when un-flipped, mirrored when the owner
            // toggles the flip (art re-authored upside-down) — WakeArtOrientationTests pixel-verifies the
            // defaults against the actual textures.
            var lib = Resources.Load<WakeSpriteLibrary>(WakeSpriteLibrary.ResourcesPath);
            if (lib == null)
            {
                Debug.LogWarning("[BoatWakeEmitter] No WakeSpriteLibrary in Resources — the graded plume and " +
                                 "bow spray fall back to the procedural foam puff. (Expected at " +
                                 "Resources/WakeSpriteLibrary.)");
            }
            _tierSprites = BuildTierSprites(lib != null ? lib.Ordered() : null,
                                            WakeGrading.FlipPivotY(_grade.PlumePivotY, _grade.PlumeFlip),
                                            "Plume");
            _spraySprites = BuildTierSprites(lib != null ? lib.OrderedSpray() : null,
                                             WakeGrading.FlipPivotY(_spray.SprayPivotY, _spray.SprayFlip),
                                             "BowSpray");
        }

        /// <summary>Project PPU (1 world unit = 1 m at 32 px). Matches the Wake PNGs' import (spritePixelsToUnits: 32),
        /// so a built full-image plume sprite comes out at its authored metres (Small ≈ 2×3.25 m … Huge ≈ 6.6×10.3 m).</summary>
        private const int WakePlumePpu = 32;

        /// <summary>
        /// Build ONE full-image <see cref="Sprite"/> per graded TEXTURE (Small/Medium/Large/Huge) from a
        /// <see cref="WakeSpriteLibrary"/> tier array — used for both the wake plume and the bow spray. We
        /// reference the TEXTURE (the always-present main asset) and build the sprite in code — the SAME
        /// technique the foam/crest sprites use — because these PNGs import as <c>spriteMode: Multiple</c> and
        /// Unity auto-slices each into many disconnected alpha islands, so there is no single full-image
        /// sub-sprite to reference and <c>Resources.Load&lt;Sprite&gt;</c> returns null (the documented trap).
        /// Building from the texture yields the whole authored image regardless of slicing.
        ///
        /// <para>The pivot is the art's BOAT end — the plume's narrow apex (image top) or the spray's impact
        /// churn (image bottom), pixel-verified by <c>WakeArtOrientationTests</c> and flip-mirrored by the
        /// caller. Any slot the library couldn't supply comes back null; the rig then falls back to the
        /// procedural foam puff so a bad load never leaves an invisible effect. Built once at boot, shared
        /// across every boat, so the ≤8 graded sprites batch (rule 7).</para>
        /// </summary>
        private static Sprite[] BuildTierSprites(Texture2D[] textures, float pivotY, string label)
        {
            var sprites = new Sprite[WakeGrading.TierCount];
            if (textures == null) return sprites;   // no library → all null → rig uses the foam fallback

            var pivot = new Vector2(0.5f, Mathf.Clamp01(pivotY));
            for (int i = 0; i < sprites.Length && i < textures.Length; i++)
            {
                Texture2D tex = textures[i];
                if (tex == null)
                {
                    Debug.LogWarning($"[BoatWakeEmitter] {label} tier {i} texture missing in the library — that " +
                                     "tier falls back to the procedural foam puff.");
                    continue;
                }
                var full = new Rect(0f, 0f, tex.width, tex.height);
                sprites[i] = Sprite.Create(tex, full, pivot, WakePlumePpu);
                sprites[i].name = $"BoatWake.{label}[{i}]";
            }
            return sprites;
        }

        private void OnEnable()
        {
            _tickTimer = 0f;
            _rescanTimer = 0f;
            Rescan();
        }

        private void OnDisable()
        {
            foreach (var rig in _rigs) rig.Dispose();
            _rigs.Clear();
            _sourceRigs = 0;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            _rescanTimer -= dt;
            if (_rescanTimer <= 0f)
            {
                _rescanTimer = _rescanHz > 0f ? 1f / _rescanHz : 1f;
                Rescan();
            }

            _tickTimer -= dt;
            if (_tickTimer > 0f) return;
            float step = _tickHz > 0f ? 1f / _tickHz : 0.033f;
            // Use the throttle interval as the integration dt so feel is independent of frame rate.
            _tickTimer = step;
            Tick(step);
        }

        /// <summary>
        /// One wake tick across every live rig: read the sim once (the current advects the foam, the sea-state
        /// roughness distorts it), then for each boat emit from the stern at its speed and advance + render its
        /// pool. The sim read is shared by all boats (one active region) — cheap.
        /// </summary>
        private void Tick(float dt)
        {
            Vector2 current = Vector2.zero;
            // The live sim WIND, read on the same tick as the current. Laid foam is dragged across the
            // water by it (owner 2026-08-07: "as the tide and wind gradually manipulate it") — a LIVE
            // source feeding a visual strength, never a tuned constant standing in for one.
            Vector2 wind = Vector2.zero;
            float roughness = 0f;
            var env = GameServices.Environment;
            EnvironmentSample s = default;
            if (env != null)
            {
                s = env.Sample();
                current = s.CurrentVector;
                wind = s.WindVector;
                roughness = SeaStateRoughness(s.SeaState01);
            }
            double totalSeconds = GameServices.Clock != null ? GameServices.Clock.TotalSeconds : Time.timeAsDouble;
            float time = (float)totalSeconds;

            // THE TIDE, read once per tick for every rig: the same level the hull's picture is lifted by
            // (HullTideRide.WaterLevelNow, the level its own ScreenRiseNow reads). Each rig turns it into its
            // hull's drawn rise; see WakeRig._tideRise.
            float waterLevel = HullTideRide.WaterLevelNow();

            // THE DISPLACED-SEA RIDE (ADR 0023): while the displaced surface is active, every wake element
            // lifts by ShoreFadeMath.DisplacedHeight of the shared swell under ITS OWN world position — the
            // exaggeration + shore band read LIVE from the Core DisplacedSea seam each tick, never a config
            // copy (the overlay-pose lesson: a cached scale once breathed a 1.6 m gap into this very wake).
            // Displaced OFF ⇒ an inactive context, every lift is exactly 0, and the wake sits on the flat
            // plane byte-identically to before (the A/B contract).
            SeaLift lift = default;
            bool displaced = DisplacedSea.TryGet(out DisplacedSeaState sea);
            if (env != null)
            {
                WaveFieldSettings waveField = GameServices.WaveField;
                WaveFieldAnimatorSettings waveSmoothing = GameServices.WaveFieldAnimator;
                _seaAnimator.Tick(dt, WaveFieldAnimator.HourTimeSeconds, WaveFieldAnimator.GameTimeSeconds,
                                  s.WindVector, s.SeaState01, in waveField, in waveSmoothing);
                // Not displaced: no animator, so every lift stays exactly 0 — but the context still answers
                // DEPTH, which the age ramp needs to end each element on the water under it (W4-1, 3A).
                lift = displaced
                    ? new SeaLift(_seaAnimator, GameServices.TidalTerrain, env, totalSeconds,
                                  sea.ShoreFadeBandMeters, sea.Exaggeration)
                    : new SeaLift(null, GameServices.TidalTerrain, env, totalSeconds, 0f, 0f);
            }

            // THE SEA'S OWN PALETTE (ADR 0015, owner ask 2026-08-27): the anchors the water is drawing
            // ITSELF with this tick, read LIVE from the Core SeaPalette seam — the water eases them as the
            // mood turns, so a copy taken once would leave the wake's blues behind the sea's. No published
            // palette (no water surface in the region, or the preset has none) ⇒ the ramp is skipped
            // entirely and every element draws its flat serialized tint, exactly as it did before this
            // lane: the same OFF contract the displaced ride keeps two blocks up.
            bool haveSea = SeaPalette.TryGet(out SeaPaletteState palette);
            WakeAgeRamp ramp = haveSea ? _ageRamp : WakeAgeRamp.Off;

            for (int r = 0; r < _rigs.Count; r++)
                _rigs[r].Tick(current, wind, roughness, time, dt, _config, _foamColor, _lineConfig, _lineColor,
                              _grade, _spray, _sprayColor, _trail, _bowWave, _wave, _waveColor, in lift,
                              in ramp, in palette, in _bubbles, in _bowImpact, waterLevel);
        }

        /// <summary>
        /// The per-tick context that answers "how high does the displaced sea lift a wake element AT THIS
        /// world position?" — the ONE shared rule (<see cref="ShoreFadeMath.DisplacedHeight"/>) on the wake's
        /// own eased sample of the shared field, with the surface's live-published exaggeration + shore-fade
        /// band (<see cref="DisplacedSea"/>). <c>default</c> is the inactive context: every lift is 0 (the
        /// displaced-sea-OFF flat plane). Depth comes from the game's one depth rule
        /// (<see cref="BoatCrossing.DepthAt"/>; open water ⇒ +∞ ⇒ fade 1), so foam laid in the shallows
        /// settles exactly as the water under it does. Read-only, allocation-free, presentation-only.
        /// </summary>
        internal readonly struct SeaLift
        {
            private readonly WaveFieldAnimator _animator;
            private readonly ITidalTerrain _terrain;
            private readonly IEnvironmentService _environment;
            private readonly double _totalSeconds;
            private readonly float _bandMeters;
            private readonly float _exaggeration;
            public readonly bool Active;

            /// <summary>
            /// The displaced sea's SHARED exaggeration, or <b>1</b> when there is no displaced sea (the
            /// flat plane). The wake WAVE lifts its crests through this, so hull wave and sea swell are
            /// the same size of thing and retuning the sea carries the wake with it — never a cached
            /// copy (the overlay-pose lesson: a stale copy of a shared scale once breathed a 1.6 m gap
            /// into this very wake).
            /// </summary>
            public float Exaggeration => Active ? Mathf.Max(0f, _exaggeration) : 1f;

            public SeaLift(WaveFieldAnimator animator, ITidalTerrain terrain, IEnvironmentService environment,
                           double totalSeconds, float bandMeters, float exaggeration)
            {
                _animator = animator;
                _terrain = terrain;
                _environment = environment;
                _totalSeconds = totalSeconds;
                _bandMeters = bandMeters;
                _exaggeration = exaggeration;
                Active = animator != null;
            }

            /// <summary>Metres of screen lift for an element at <paramref name="worldPos"/> — 0 when inactive.</summary>
            public float LiftAt(Vector2 worldPos)
                => Active ? LiftAt(worldPos, DepthAt(worldPos)) : 0f;

            /// <summary>The same lift, on a <paramref name="depth"/> the caller has already read at
            /// <paramref name="worldPos"/>: an aged element reads its depth once, for its ride and its body
            /// both (<see cref="DepthUnder"/>; W4-1 Q8).</summary>
            public float LiftAt(Vector2 worldPos, float depth)
            {
                if (!Active) return 0f;
                // Per-element fetch (ADR 0027 #1): a wake trail spreads over tens of metres — the fetch
                // scale — so unlike a hull or a weed bed this one genuinely varies along its own length.
                float height = _animator.Sample(worldPos, GameServices.FetchAt(worldPos)).Height;
                return ShoreFadeMath.DisplacedHeight(height, depth, _bandMeters, _exaggeration);
            }

            /// <summary>Water depth (m) at <paramref name="worldPos"/> by the game's one depth rule, displaced
            /// sea or not — +∞ off the terrain or with no context (open water: the deep end of the ramp).</summary>
            public float DepthAt(Vector2 worldPos)
                => BoatCrossing.DepthAt(_terrain, _environment, _totalSeconds, worldPos);
        }

        /// <summary>
        /// The depth under an aged element, read ONCE for both of its uses (W4-1 Q8): its ride
        /// (<see cref="SeaLift.LiftAt(Vector2, float)"/>) and its body (<see cref="BodyUnder"/>). Not read
        /// at all when neither wants it — no displaced sea and the ramp off — so the A/B still costs nothing.
        /// </summary>
        private static float DepthUnder(in SeaLift lift, in WakeAgeRamp ramp, Vector2 worldPos)
            => lift.Active || ramp.Strength > 0f ? lift.DepthAt(worldPos) : float.PositiveInfinity;

        /// <summary>
        /// The water an aged element rides on (W4-1, design 3A): the sea's own body colour at the element's
        /// <paramref name="depth"/> (<see cref="DepthUnder"/>), where the age ramp ends. Only while the ramp
        /// is on — at strength 0 the shade returns the legacy colour before it looks.
        /// </summary>
        private static Color BodyUnder(in WakeAgeRamp ramp, in SeaPaletteState palette, float depth)
            => ramp.Strength > 0f ? palette.BodyAt(depth) : palette.Mid;

        /// <summary>
        /// Re-scan for boats. Adds a rig for any new <see cref="BoatController"/> (up to <see cref="_maxBoats"/>)
        /// and disposes rigs whose boat was destroyed. Cheap and infrequent.
        /// </summary>
        private void Rescan()
        {
            // Drop rigs whose boat is gone.
            for (int i = _rigs.Count - 1; i >= 0; i--)
            {
                if (_rigs[i].Gone)
                {
#if UNITY_EDITOR
                    // A persistent wake can outlive its boat. At 0.9 the editor may still be
                    // reading prefabs, so queuing this sprite pool's destruction in LateUpdate
                    // can deadlock that very frame. Retry the scan as soon as the tracker drains.
                    if (SceneLoadHold.InFlight > 0)
                    {
                        _rescanTimer = 0f;
                        return;
                    }
#endif
                    if (_rigs[i].Source != null) _sourceRigs--;
                    _rigs[i].Dispose();
                    _rigs.RemoveAt(i);
                }
                else
                {
                    // A rider added after the rig was built (the skinner wires one on its hull apply).
                    _rigs[i].ResolveTideRide();
                }
            }

            RescanSources();
            if (_rigs.Count - _sourceRigs >= _maxBoats) return;

            var boats = FindObjectsByType<BoatController>();
            if (boats == null) return;
            foreach (var boat in boats)
            {
                if (boat == null) continue;
                if (_rigs.Count - _sourceRigs >= _maxBoats) break;
                if (HasRigFor(boat)) continue;
                _rigs.Add(NewRig(boat, null));
            }
        }

        /// <summary>
        /// Rigs for the boats that are not the player's: every <see cref="IWakeSource"/> registered with Core's
        /// <see cref="WakeSources"/>, up to <see cref="_maxSources"/>, in slots of their own.
        /// </summary>
        private void RescanSources()
        {
            for (int i = 0; i < WakeSources.Count && _sourceRigs < _maxSources; i++)
            {
                IWakeSource source = WakeSources.At(i);
                if (source == null || source.WakeRoot == null || HasRigFor(source)) continue;
                _rigs.Add(NewRig(null, source));
                _sourceRigs++;
            }
        }

        /// <summary>One boat's rig, a player's (<paramref name="boat"/>) or another's (<paramref name="source"/>).</summary>
        private WakeRig NewRig(BoatController boat, IWakeSource source)
        {
            // The crest stream draws the WAKE WAVE when it is enabled and the flat white crest LINES
            // when it is not — chosen ONCE here, so a rig never writes a sprite reference per frame.
            Sprite crest = _wave.Enabled && _waveSprite != null ? _waveSprite : _lineSprite;
            // While the water draws real hull waves (HullWaveSettings), the painted crests and the
            // painted stern roll are not built: they were drawn lines standing in for those waves.
            bool painted = !PaintedCrestsRetired(GameServices.HullWaves);
            return new WakeRig(boat, source, _poolPerBoat, painted ? _linePoolPerBoat : 0, _dropletPoolPerBoat,
                               _shoulderPoolPerBoat,
                               painted && _wave.TransomCrest ? _transomPoolPerBoat : 0,
                               BubblesDrawn(in _bubbles, GameServices.HullWaves) ? _bubblePoolPerBoat : 0,
                               _foamSprites,
                               crest, _bubbleSprites, _tierSprites, _spraySprites, transform,
                               _sortingLayer, _sortingOrder, _lineSortingOrder, _plumeSortingOrder,
                               _spraySortingOrder, _bubbleSortingOrder);
        }

        /// <summary>True when the water's real hull waves replace the painted crest and stern-roll
        /// sprites: hull waves on, and the owner's retire switch on.</summary>
        public static bool PaintedCrestsRetired(in HullWaveSettings hullWaves) =>
            hullWaves.Enabled && hullWaves.RetirePaintedCrests;

        /// <summary>True when the wake's drawn foam puffs give way to the water's own foam (its buffer
        /// and the hull waves' breaking crests): hull waves on, and the owner's retire switch on.</summary>
        public static bool DrawnFoamRetired(in HullWaveSettings hullWaves) =>
            HullWaveMath.DrawnFoamRetired(in hullWaves);

        /// <summary>True when the wake's bubble films are drawn. They are drawn foam blobs beside the sea's
        /// one foam sheet (the owner, 2026-11-19: "wake foam should be the same as any foam"), so they
        /// retire with the drawn puffs under the same switch.</summary>
        public static bool BubblesDrawn(in WakeBubbleConfig bubbles, in HullWaveSettings hullWaves) =>
            bubbles.Enabled && !DrawnFoamRetired(in hullWaves);

        private bool HasRigFor(BoatController boat)
        {
            for (int i = 0; i < _rigs.Count; i++)
                if (_rigs[i].Boat == boat) return true;
            return false;
        }

        /// <summary>
        /// A non-player source's speed through the water: her own velocity less the current, and exactly zero
        /// while she reports none, so a boat lying still in a tideway draws no wake. Pure.
        /// </summary>
        public static float SourceSpeedThroughWater(Vector2 velocity, Vector2 current)
            => velocity.sqrMagnitude > 1e-8f ? (velocity - current).magnitude : 0f;

        private bool HasRigFor(IWakeSource source)
        {
            for (int i = 0; i < _rigs.Count; i++)
                if (_rigs[i].Source == source) return true;
            return false;
        }

        // ==== sea-state → roughness (mirrors the water's Choppiness scale) =================================

        /// <summary>
        /// Map the CONTINUOUS sea-state axis (<see cref="EnvironmentSample.SeaState01"/>, 0 glass .. 1 storm)
        /// to a 0..1 roughness, the SAME scale the water surface uses for its choppiness — so the wake breaks
        /// up exactly when the water does (glassy → no distortion, storm → full wobble), easing with the wind
        /// instead of stepping at an enum band edge. Pure + static; unit-testable.
        /// </summary>
        public static float SeaStateRoughness(float seaState01)
        {
            return Mathf.Clamp01(seaState01);
        }

        // ==== CREST-LINE geometry (the wave-crest streaks — pure, EditMode-tested) ==========================

        /// <summary>
        /// The PURE geometry + shaping math for the wake CREST LINES (the "small waves you see" — the divergent
        /// feather-wave crests that peel off the hull along the Kelvin V). It is deliberately side-effect-free and
        /// static so the Kelvin-angle placement, the speed-onset ramp, the crest orientation and the length curve
        /// can be EditMode-tested headless (no scene, no Unity object). The particle SIMULATION (advect with the
        /// current, fade, spread, lifetime, recycle) is NOT re-implemented here — the crest streaks reuse the very
        /// same <see cref="WakeParticleSystem"/> the foam bubbles use; this class only supplies the streak-specific
        /// spawn geometry and per-streak render shaping on top of it.
        /// </summary>
        public static class WakeLineGeometry
        {
            /// <summary>
            /// Speed-onset ramp, 0..1: <b>0 at rest</b> (no crest lines when the boat isn't making way), rising to
            /// 1 once the boat is clearly underway. Below <paramref name="cfg"/>.SpeedOnset it is 0; it then ramps
            /// linearly to 1 over the next <paramref name="cfg"/>.SpeedOnsetRange (m/s). Monotonic non-decreasing in
            /// speed. Used to scale the streak shed-rate/length/brightness with speed (the brief: "a clear feathered
            /// wake underway, none at rest"). Pure + static.
            /// </summary>
            public static float SpeedOnset(float speed, in WakeLineConfig cfg)
            {
                float range = Mathf.Max(1e-3f, cfg.SpeedOnsetRange);
                return Mathf.Clamp01((speed - cfg.SpeedOnset) / range);
            }

            /// <summary>
            /// How many crest streaks to shed this tick: the foam's per-speed cadence
            /// (<see cref="WakeParticleSystem.EmissionCount"/> against the streak's own <see cref="WakeConfig"/>)
            /// further GATED by the <see cref="SpeedOnset"/> ramp so lines appear only once genuinely underway and
            /// the count grows smoothly with speed. Returns 0 at rest / aground / below onset. Pure + static (the
            /// stateful fractional carry is threaded in exactly like the foam's).
            /// </summary>
            public static int EmissionCount(float speed, bool aground, in WakeLineConfig cfg, float dt, ref float carry)
            {
                float onset = SpeedOnset(speed, in cfg);
                if (aground || onset <= 0f || dt <= 0f)
                {
                    carry = 0f;
                    return 0;
                }
                // Reuse the foam emission cadence against the streak arm-config, scaled by the onset ramp so the
                // line density eases in with speed rather than snapping on at the threshold.
                WakeConfig arm = cfg.ArmConfig;
                float over = Mathf.Max(0f, speed - arm.SpeedThreshold);
                carry += arm.ShedPerSpeed * over * dt * onset;
                int whole = Mathf.FloorToInt(carry);
                if (whole > 0) carry -= whole;
                return whole;
            }

            /// <summary>
            /// The render ROTATION (degrees) of a velocity direction (sprite long axis = +X, so
            /// <c>atan2(vel.y, vel.x)</c>); a degenerate velocity falls back to <paramref name="fallbackDeg"/>
            /// so the angle is never garbage. <b>History (owner playtest 2026-07-23):</b> the renderer used to
            /// call this per frame on the LIVE velocity — for a deposited shoulder (mostly-lateral spread +
            /// astern drift, decaying into the current) that painted the trail as rows of screen-horizontal
            /// dashes. Orientation is now BAKED at emit (<see cref="WakeParticleSystem.Particle.OrientDeg"/>;
            /// trail deposits bake the analytic arm direction via <see cref="WakeTrailMath.ArmOrientDeg"/>)
            /// and this stays as the pure emit-time fallback contract. Pure + static.
            /// </summary>
            public static float CrestAngleDeg(Vector2 vel, float fallbackDeg = 0f)
            {
                if (vel.sqrMagnitude <= 1e-8f) return fallbackDeg;
                return Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg;
            }

            /// <summary>
            /// The streak LENGTH (m) at a moment in its life: base length scaled UP with the speed onset (a faster
            /// boat throws longer feather crests) and DOWN as the streak ages (<paramref name="life01"/> 0→1), so a
            /// fresh crest is a long clean line and an old one has shortened toward its foam-like remnant before it
            /// fades out. Never negative. Pure + static — this is the per-streak length the rig writes into the
            /// sprite's long-axis scale.
            /// </summary>
            public static float StreakLength(float speedOnset01, float life01, in WakeLineConfig cfg)
            {
                float onset = Mathf.Clamp01(speedOnset01);
                float life = Mathf.Clamp01(life01);
                float speedGrow = Mathf.Lerp(cfg.LengthAtOnset, 1f, onset);     // shorter just after onset, full at speed
                float ageShrink = Mathf.Lerp(1f, Mathf.Clamp01(cfg.LengthAtDeath), life);
                return Mathf.Max(0f, cfg.LineLength * speedGrow * ageShrink);
            }
        }

        // ==== procedural foam sprite (avoids the spriteMode-Multiple BoatWake.png load gotcha) =============

        /// <summary>Alpha levels of the code-built wake sprites. The KTC style law: PIXEL foam — banded +
        /// dithered coverage, never a smooth airbrush gradient.</summary>
        private const int FoamAlphaBands = 4;

        // 2×2 ordered-dither (Bayer) thresholds, as band fractions, indexed (x&1) + (y&1)*2 — the classic
        // pixel-art dither that breaks each band edge into a checker instead of a smooth ramp.
        private static readonly float[] BayerThresholds = { 0.2f, 0.6f, 0.8f, 0.4f };

        /// <summary>
        /// Quantize a 0..1 coverage into <see cref="FoamAlphaBands"/> hard alpha bands with a 2×2 ordered
        /// dither at the band edges — the KTC pixel-foam look (banded/dithered, no airbrush blobs).
        /// </summary>
        private static byte BandDitherAlpha(float a, int x, int y)
        {
            float bayer = BayerThresholds[(x & 1) + (y & 1) * 2];
            int band = Mathf.Clamp(Mathf.FloorToInt(Mathf.Clamp01(a) * FoamAlphaBands + bayer), 0, FoamAlphaBands);
            return (byte)Mathf.RoundToInt(band * (255f / FoamAlphaBands));
        }

        /// <summary>
        /// Build the shared set of AERATED BUBBLE RAFTS — point-filtered, alpha BANDED + DITHERED (the KTC
        /// pixel-foam law) so each reads as crisp pixel foam over the water, not an airbrush blob.
        /// Generating them in code avoids depending on the multiple-sprite-mode BoatWake.png (which
        /// <c>LoadAssetAtPath&lt;Sprite&gt;</c> can't return) and keeps the whole effect self-contained.
        ///
        /// <para><b>Why a SET, and why bubbles (owner playtest 2026-08-06: "the wake foam should BUBBLE,
        /// not paint a solid line").</b> The trail's placement laws are deliberately dense — deposits every
        /// 0.55 m, churn puffs sized to overlap, arm streaks long enough to fuse by construction — because
        /// the previous playtest called the wake dotted. Dense placement of SOLID discs can only ever be a
        /// painted stripe, so the fix is the unit of foam, not the spacing: a raft of bubble films with real
        /// holes through it (<see cref="WakeFoamTexture"/>). Several rafts, mirrored per pool slot, stop a
        /// long trail from stamping one shape. <c>WakeTrailConfig.FoamAeration = 0</c> returns the shipped
        /// solid disc bit-for-bit, so the whole change reverts from one number.</para>
        ///
        /// <para>Built once at boot and shared by every particle of every boat — a handful of tiny textures,
        /// all batched (rule 7).</para>
        /// </summary>
        /// <para><b>The AGE LADDER (owner playtest 2026-08-07: "dispersing back to water over time").</b>
        /// Each variant's raft is baked at <see cref="WakeFoamTexture.AgeStages"/> increasing EROSIONS, so
        /// a puff's film dissolves as it ages — the thin web between bubbles going first, the holes eating
        /// outward, the bright rims last — instead of keeping one solid shape and only dimming. Rung 0 is
        /// the laid raft, bit-for-bit what shipped. <c>WakeTrailConfig.FoamAgeErosion = 0</c> builds ONE
        /// rung, so the off switch costs no memory either (rule 7).</para>
        /// </summary>
        private static Sprite[][] BuildFoamSprites(float aeration01, float ageErosion01)
        {
            const int ppu = 32;        // matches the project PPU (1 world unit = 1 m at 32px)
            int size = WakeFoamTexture.PuffPixels;
            int stages = ageErosion01 > 0f ? WakeFoamTexture.AgeStages : 1;
            var sprites = new Sprite[WakeFoamTexture.VariantCount][];
            for (int v = 0; v < sprites.Length; v++)
            {
                sprites[v] = new Sprite[stages];
                // The laid raft is generated ONCE per variant; each rung is that same raft eroded, so the
                // bubbles never move as a puff ages — it dissolves in place instead of popping to a new shape.
                float[] laid = WakeFoamTexture.BuildRaftCoverage(v, size, aeration01);
                for (int s = 0; s < stages; s++)
                {
                    float erosion = WakeTrailMath.StageErosion(s, stages, ageErosion01);
                    float[] coverage = WakeFoamTexture.ErodeCoverage(laid, erosion);
                    string label = $"BoatWake.FoamRaft[{v}.{s}]";
                    var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
                    {
                        name = label,
                        filterMode = FilterMode.Point,        // pixel-crisp
                        wrapMode = TextureWrapMode.Clamp,
                    };
                    var px = new Color32[size * size];
                    for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        int i = y * size + x;
                        px[i] = new Color32(255, 255, 255, BandDitherAlpha(coverage[i], x, y));
                    }
                    tex.SetPixels32(px);
                    tex.Apply(false, false);
                    sprites[v][s] = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu);
                    sprites[v][s].name = label;
                }
            }
            return sprites;
        }

        /// <summary>
        /// Build the SINGLE-BUBBLE films (owner ask 2026-08-27: "bubbles form and drift … not particle like").
        ///
        /// <para>Deliberately its own sprite rather than a smaller foam raft. The raft's bubbles are baked
        /// INTO a puff, which is why they read as a pattern: every puff wears the same bubbles in the same
        /// places. These are one bubble each, so the thing on screen and the thing in the pool are the same
        /// object, and it can have its own size, shade, drift and death.</para>
        ///
        /// <para>Alpha uses the SAME band-and-dither law as every other wake sprite (the KTC pixel-foam
        /// style), so a bubble is crisp pixel art beside the foam it sits in rather than a soft decal.
        /// Four films, built once at boot, shared by every bubble of every boat (rule 7).</para>
        /// </summary>
        private static Sprite[] BuildBubbleSprites()
        {
            const int ppu = 32;
            int size = WakeFoamTexture.BubblePixels;
            var sprites = new Sprite[WakeFoamTexture.BubbleVariantCount];
            for (int v = 0; v < sprites.Length; v++)
            {
                float[] coverage = WakeFoamTexture.BuildBubbleCoverage(v, size);
                string label = $"BoatWake.Bubble[{v}]";
                var tex = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
                {
                    name = label,
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                };
                var px = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int i = y * size + x;
                    px[i] = new Color32(255, 255, 255, BandDitherAlpha(coverage[i], x, y));
                }
                tex.SetPixels32(px);
                tex.Apply(false, false);
                sprites[v] = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu);
                sprites[v].name = label;
            }
            return sprites;
        }

        /// <summary>The bubble sprite's native diameter in metres — what a bubble's own size scales against.</summary>
        private const float BubbleNativeSize = WakeFoamTexture.BubblePixels / 32f;

        /// <summary>
        /// Build the WAKE WAVE's crest sprite — the thing that replaces the authored plume decal.
        ///
        /// <para><b>The profile lives in the sprite's RGB, not in its tint.</b> A SpriteRenderer carries one
        /// colour, and displaced water needs two: a LIT crest above the waterline and a DARKER hollow below
        /// it. So <see cref="WakeFoamTexture.WaveProfile"/>'s shade is baked per row into the texture —
        /// bright white at the crest, a cool dark at the trough — and the renderer's tint stays near-white.
        /// Alpha-blended, that lightens the sea where the crest stands and darkens it where the hollow is,
        /// which is a wave; a single white bar is foam.</para>
        ///
        /// <para>The pivot sits at the undisturbed waterline (<see cref="WakeFoamTexture.WaveWaterlineV"/>),
        /// so placing a crest at a deposit puts flat water at the deposit and lets the crest stand out of it.
        /// The crest height wanders a little along the length so long overlapping crests fuse into a wave
        /// rather than a ruled line. One shared sprite for every crest of every boat (rule 7).</para>
        /// </summary>
        private static Sprite BuildWaveSprite(float undulation)
        {
            int w = WakeFoamTexture.WavePixelsX;
            int h = WakeFoamTexture.WavePixelsY;
            const int ppu = 32;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, true)
            {
                name = "BoatWake.Crest",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            // The two ends of the shade axis. Deliberately not pure black/white: the trough is a COOL
            // shadow on water and the crest is spray-lit water, not paint.
            var trough = new Color(0.24f, 0.34f, 0.44f);
            var flat = new Color(0.62f, 0.76f, 0.86f);
            var crest = new Color(1f, 1f, 1f);

            var px = new Color32[w * h];
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float taper = WakeFoamTexture.LengthTaper(u);
                float wander = WakeFoamTexture.CrestUndulation(u, undulation);
                for (int y = 0; y < h; y++)
                {
                    float v = (y + 0.5f) / h;
                    // The undulation moves the WATERLINE crossing up and down the sprite, which is what
                    // makes the crest's height wander instead of its opacity flickering.
                    float vAdj = Mathf.Clamp01(WakeFoamTexture.WaveWaterlineV
                                               + (v - WakeFoamTexture.WaveWaterlineV) / Mathf.Max(wander, 0.2f));
                    WakeFoamTexture.WaveProfile(vAdj, out float opacity, out float shade);
                    float a = Mathf.Clamp01(opacity * taper);
                    Color rgb = shade >= 0f ? Color.Lerp(flat, crest, shade)
                                            : Color.Lerp(flat, trough, -shade);
                    px[y * w + x] = new Color32((byte)Mathf.RoundToInt(Mathf.Clamp01(rgb.r) * 255f),
                                                (byte)Mathf.RoundToInt(Mathf.Clamp01(rgb.g) * 255f),
                                                (byte)Mathf.RoundToInt(Mathf.Clamp01(rgb.b) * 255f),
                                                BandDitherAlpha(a, x, y));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            var sprite = Sprite.Create(tex, new Rect(0, 0, w, h),
                                       new Vector2(0.5f, WakeFoamTexture.WaveWaterlineV), ppu);
            sprite.name = "BoatWake.Crest";
            return sprite;
        }

        /// <summary>
        /// Build a small ELONGATED wave-crest streak sprite in code — a thin horizontal bar with a bright core
        /// and feathered ends (soft along its length, hard-ish across its thin axis), point-filtered so it stays
        /// crisp pixel-art over the water. This is the "small wave you see" peeling off the hull: at native scale
        /// it is roughly a 1×N crest line; the rig stretches it to the streak length and rotates it to the local
        /// crest (feather-wave) direction. Generated in code for the same reason as the foam puff — one shared
        /// sprite + one material for every streak (batched, rule 7), no BoatWake.png load gotcha.
        /// </summary>
        // Native pixel dims of the code-built crest-line sprite, shared by the builder and the render so the
        // world-space length/width scaling below is exact (no drift if the sprite is retuned).
        private const int LineSpritePx = 32;    // long axis (the crest line runs along X)
        private const int LineSpritePy = 5;     // thin cross axis
        private const int LineSpritePpu = 32;   // project PPU (1 world unit = 1 m at 32px)
        // World-space native size = pixels / PPU. Used to convert a desired world length/thickness into scale.
        private const float LineNativeLength = LineSpritePx / (float)LineSpritePpu;   // 1.0 m long
        private const float LineNativeWidth = LineSpritePy / (float)LineSpritePpu;    // 0.15625 m thin

        // The WAKE WAVE crest sprite's native world size (same PPU), used to turn a desired world
        // length / crest height into local scale. Kept here beside the line's for the same reason:
        // the conversion must not drift if either sprite is retuned.
        private const float WaveNativeLength = WakeFoamTexture.WavePixelsX / (float)LineSpritePpu;  // 1.0 m
        private const float WaveNativeHeight = WakeFoamTexture.WavePixelsY / (float)LineSpritePpu;  // 0.375 m

        private static Sprite BuildLineSprite()
        {
            const int w = LineSpritePx;   // long axis (the crest line runs along X)
            const int h = LineSpritePy;   // thin cross axis
            const int ppu = LineSpritePpu;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, true)
            {
                name = "BoatWake.CrestLine",
                filterMode = FilterMode.Point,        // pixel-crisp
                wrapMode = TextureWrapMode.Clamp,
            };
            float cx = (w - 1) * 0.5f;
            float cy = (h - 1) * 0.5f;
            float rx = w * 0.5f;
            float ry = h * 0.5f;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = (x - cx) / rx;             // -1..1 along the crest
                float dy = (y - cy) / ry;             // -1..1 across the thin axis
                // Feather the ENDS (soft along length) but keep the crest reasonably solid across its width.
                float along = Mathf.Clamp01(1f - dx * dx);        // 1 centre → 0 ends (parabolic taper)
                float across = Mathf.Clamp01(1f - Mathf.Abs(dy)); // 1 centre-line → 0 top/bottom edge
                float a = along * across;
                a *= a;                                            // tighten toward a crisp line
                // Banded + dithered ends (KTC pixel foam) — the streak stays a crisp line, its taper steps.
                px[y * w + x] = new Color32(255, 255, 255, BandDitherAlpha(a, x, y));
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu);
        }

        /// <summary>
        /// One boat's wake: a <see cref="WakeParticleSystem"/> plus a fixed pool of <see cref="SpriteRenderer"/>s
        /// (one per particle slot) parented under the host. Each tick it emits at the stern proportional to the
        /// boat's speed, advances every puff (own momentum + the current, with decay), and writes each live
        /// puff's render transform/colour from the pure life-curves. Dead puffs hide their renderer (kept, never
        /// destroyed) — zero allocation after construction.
        /// </summary>
        private sealed class WakeRig
        {
            public readonly BoatController Boat;
            /// <summary>The boat that is not a player's, or null on a player's rig.</summary>
            public readonly IWakeSource Source;
            /// <summary>What the rig reads components off: the player's boat, or the source's hull root.</summary>
            private readonly Component _host;

            /// <summary>True once the boat is gone: destroyed, or her source unregistered.</summary>
            public bool Gone => _host == null || (Source != null && !WakeSources.Contains(Source));
            private readonly WakeParticleSystem _sys;         // the foam BUBBLES (unchanged)
            private readonly SpriteRenderer[] _renderers;
            private readonly WakeParticleSystem _lineSys;     // the crest LINES (same infra, streak-tuned)
            private readonly SpriteRenderer[] _lineRenderers;
            private readonly Transform _root;
            // The graded PLUME: ONE stern-anchored renderer that swaps to the selected tier sprite each tick (the
            // primary size read). Shared across boats via the tier-sprite array; the foam puff is the fallback.
            private readonly Sprite[] _tierSprites;
            private readonly Sprite _fallbackSprite;
            private readonly SpriteRenderer _plume;
            // The graded BOW SPRAY: ONE bow-anchored sibling renderer, same tier-swap + fallback discipline.
            private readonly Sprite[] _spraySprites;
            private readonly SpriteRenderer _sprayRenderer;
            // The BOW-WAVE droplets: a third pooled stream (short-lived flecks thrown off the cutwater and
            // left behind in world space). Same infra as the foam; its own tiny pool.
            private readonly WakeParticleSystem _dropletSys;
            private readonly SpriteRenderer[] _dropletRenderers;
            private readonly Sprite[] _dropletDots;   // the oars' pixel droplets: one picture for all spray
            // The BOW SHOULDER: short-lived foam dots laid along both sides of the stem at the waterline,
            // carried with her and gone well before her stern (the 12-17 fourth review). Its own pool.
            private readonly WakeParticleSystem _shoulderSys;
            private readonly SpriteRenderer[] _shoulderRenderers;
            private float _shoulderCarry;       // fractional shoulder dots carried between ticks
            private uint _shoulderDraw;         // monotonic dot index -> the shoulder's deterministic dice
            // The STERN ROLL: the wake wave's transom segment — a fourth pooled stream. Its own pool
            // rather than a share of the crest pool because it lives a fraction as long and is drawn to a
            // different length rule; sharing would let a fast hull's rolls evict live arm crests and
            // re-open the very gaps the overlap law closes.
            private readonly WakeParticleSystem _transomSys;
            private readonly SpriteRenderer[] _transomRenderers;
            // The BUBBLES (owner ask 2026-08-27) — its own system, because a bubble is not a foam puff:
            // it arrives in bursts, it is sized from a heavy tail, and it POPS rather than fading.
            private readonly WakeBubbleSystem _bubbleSys;
            private readonly SpriteRenderer[] _bubbleRenderers;
            private uint _bubbleDraw;           // monotonic tick index -> the bursty arrival's deterministic dice
            private float _emitCarry;
            private float _lineEmitCarry;
            // --- TRAIL DEPOSITION state (metres-of-track carries + the previous frame anchors) -------------
            private float _depositCarry;        // metres of stern travel since the last laid deposit
            private float _dropletCarry;        // fractional bow droplets carried between ticks (legacy A/B)
            private uint _bowDraw;              // monotonic tick index -> the bow burst's deterministic dice
            // The bow's IMPACT history: the sea's height at the cutwater and at the hull's own centre last
            // tick. The DIFFERENCE between them is what says the stem is burying rather than the whole
            // boat rising, and its rate is the splash (BowImpactMath.EncounterRate).
            private float _prevStemLift;
            private float _prevHullLift;
            private bool _hasPrevLift;
            private Vector2 _prevStern;         // where the stern anchor was last tick (world)
            private Vector2 _prevPos;           // where the BOAT ORIGIN was last tick (world) — the course
            private bool _hasPrevStern;
            // The shared age ladder [variant][rung] and this rig's per-slot bookkeeping: which variant a
            // slot draws (fixed for the slot's life) and which rung it is currently showing, so RenderFoam
            // writes `sprite` only when a puff actually crosses a rung — never per frame (rule 7).
            private readonly Sprite[][] _foamRafts;
            private readonly int[] _foamVariant;
            private readonly int[] _foamStage;
            private Vector2 _prevBow;           // last tick's bow direction (the plume turn-fade reads it)
            private bool _hasPrevBow;
            private uint _depositCounter;       // deterministic dice for the centre-churn fraction
            private readonly float _pulseSeed;  // per-boat churn-pulse phase (decorrelates boats; visual only)
            // The boat's hull presenter — the source of its artwork's bake elevation, read through the
            // seam (ADR 0022 phase 4) so a mesh hull answers the same question a sprite compass does.
            // Resolved lazily (a boat can be skinned after its wake rig was built); the HOST is preferred
            // live each tick because a hull swap (the dev picker, the A/B toggle) replaces the presenter.
            private IBoatHullPresenter _hullFallback;
            // THE TIDE FRAME (owner ruling 09-18, "tide fix YES"). Her PICTURE rides the tide: BoatWaveMotion
            // lifts her visual child by her HullTideRide's screen rise, and on a mesh hull the FoamInjector
            // (the A sheet and the #837 lift) sits on that child and rides with it. Every stream here is laid
            // from Boat.transform, the DATUM frame, so before this term the whole wake drew the tide's rise
            // away from her picture (21-30 px screen-up at the intro's ebb). The rider is resolved when the
            // rig is built and on every rescan (rule 7: never a per-frame GetComponent). A hull with no rider
            // draws no tide under her picture, so her wake gets none either.
            private HullTideRide _tideRide;
            private float _tideRise;            // this tick's drawn rise of the water under her (m, screen-up)
            private IHullWakePoseSource _wakePoseSource;
            private Vector2 _posedStern;
            private bool _hasPosedStern;
            private BoatHullDef _lastHull;
            private float _driveStrength;

            /// <summary>The elevation that means "a plan view": no foreshortening, today's placement. What a
            /// boat with no directional skin reads.</summary>
            private const float PlanViewElevationDegrees = 90f;

            public WakeRig(BoatController boat, IWakeSource source, int pool, int linePool, int dropletPool,
                           int shoulderPool, int transomPool,
                           int bubblePool,
                           Sprite[][] foamRafts, Sprite crest, Sprite[] bubbleFilms,
                           Sprite[] tierSprites, Sprite[] spraySprites, Transform parent, string sortingLayer,
                           int sortingOrder, int lineSortingOrder, int plumeSortingOrder, int spraySortingOrder,
                           int bubbleSortingOrder)
            {
                Boat = boat;
                Source = boat != null ? null : source;
                _host = boat != null ? boat : (Component)source?.WakeRoot;
                _sys = new WakeParticleSystem(pool);
                _tierSprites = tierSprites;
                _spraySprites = spraySprites;
                _foamRafts = foamRafts;
                // Raft 0 at rung 0 is also the fallback for anything with no art of its own (a failed tier
                // load, a bow droplet) — a droplet IS a fleck, so a round unit is right for it.
                _fallbackSprite = foamRafts != null && foamRafts.Length > 0
                                  && foamRafts[0] != null && foamRafts[0].Length > 0
                    ? foamRafts[0][0] : null;
                // A stable per-boat phase for the churn pulses so two boats never boil in lockstep. Hashed
                // from the boat's name — presentation phase only, never a sim input.
                _pulseSeed = WakeParticleSystem.Hash01((uint)(_host != null && _host.name != null ? _host.name.GetHashCode() : 0));

                _root = new GameObject($"Wake[{(_host != null ? _host.name : "source")}]").transform;
                _root.SetParent(parent, worldPositionStays: false);

                // The graded PLUME renderer (one, created once). Sits UNDER the foam/crest by sort order so it reads
                // as the base wash. Starts hidden; the tick shows it and swaps its sprite to the selected tier.
                var plumeGo = new GameObject("plume");
                plumeGo.transform.SetParent(_root, worldPositionStays: false);
                _plume = plumeGo.AddComponent<SpriteRenderer>();
                if (!string.IsNullOrEmpty(sortingLayer)) _plume.sortingLayerName = sortingLayer;
                _plume.sortingOrder = plumeSortingOrder;
                plumeGo.SetActive(false);

                // The BOW SPRAY renderer (one, created once) — the plume's sibling at the other end of the hull.
                var sprayGo = new GameObject("bowSpray");
                sprayGo.transform.SetParent(_root, worldPositionStays: false);
                _sprayRenderer = sprayGo.AddComponent<SpriteRenderer>();
                if (!string.IsNullOrEmpty(sortingLayer)) _sprayRenderer.sortingLayerName = sortingLayer;
                _sprayRenderer.sortingOrder = spraySortingOrder;
                sprayGo.SetActive(false);

                // One renderer per pool slot (RenderFoam walks the pool and indexes these in lockstep), so
                // the ladder bookkeeping is sized off the SAME clamped count the particle system used.
                int foamSlots = _sys.Capacity;
                _foamVariant = new int[foamSlots];
                _foamStage = new int[foamSlots];
                _renderers = BuildFoamRenderers(foamSlots, foamRafts, sortingLayer, sortingOrder);

                // The CRESTS: a SECOND pooled system + renderer slice under the same root, sharing all the
                // emit/advect/fade/lifetime machinery of the foam — only the sprite, config, colour, sorting and
                // per-streak orientation differ. Its sprite is the WAKE WAVE's crest profile (or the legacy
                // flat line when the wave is switched off). Guarded so a 0 pool cleanly disables it.
                int lp = Mathf.Max(0, linePool);
                if (lp > 0 && crest != null)
                {
                    _lineSys = new WakeParticleSystem(lp);
                    _lineRenderers = BuildRenderers(lp, "crest", crest, sortingLayer, lineSortingOrder);
                }

                // The BOW-WAVE droplets: a third pooled slice (foam sprite, spray sorting band). Guarded so
                // a 0 pool cleanly disables the droplets.
                int dp = Mathf.Max(0, dropletPool);
                if (dp > 0 && _fallbackSprite != null)
                {
                    _dropletSys = new WakeParticleSystem(dp);
                    _dropletRenderers = BuildRenderers(dp, "bowDroplet", _fallbackSprite, sortingLayer,
                                                       spraySortingOrder);
                    // Drawn as whole art pixels on the sea's lattice, the same flecks the oars throw: the
                    // soft round raft drawn at screen resolution was a mixel beside the sea's cells.
                    _dropletDots = DoryOarSplashEmitter.BuildDotSprites();
                }

                // The BOW SHOULDER: its own small pool, drawn with the same pixel dots, in the spray band.
                int shp = Mathf.Max(0, shoulderPool);
                if (shp > 0 && _fallbackSprite != null)
                {
                    _shoulderSys = new WakeParticleSystem(shp);
                    _shoulderRenderers = BuildRenderers(shp, "bowShoulder", _fallbackSprite, sortingLayer,
                                                        spraySortingOrder);
                    if (_dropletDots == null) _dropletDots = DoryOarSplashEmitter.BuildDotSprites();
                }

                // The STERN ROLL: a fourth pooled slice, same crest sprite, same sorting band as the arms.
                int tp = Mathf.Max(0, transomPool);
                if (tp > 0 && crest != null)
                {
                    _transomSys = new WakeParticleSystem(tp);
                    _transomRenderers = BuildRenderers(tp, "sternRoll", crest, sortingLayer, lineSortingOrder);
                }

                // The BUBBLES: a fifth pooled slice. Like the foam, each slot is given ONE of the shared
                // films at build time (never per frame) so a cluster is a mix of shapes rather than one
                // stamp repeated. Null films (stream disabled) cleanly disables the whole stream.
                int bp = Mathf.Max(0, bubblePool);
                if (bp > 0 && bubbleFilms != null && bubbleFilms.Length > 0)
                {
                    _bubbleSys = new WakeBubbleSystem(bp);
                    _bubbleRenderers = BuildBubbleRenderers(_bubbleSys.Capacity, bubbleFilms, sortingLayer,
                                                            bubbleSortingOrder);
                }

                ResolveTideRide();
            }

            private static float SourceSpeed(IWakeSource source, Vector2 current)
                => SourceSpeedThroughWater(source != null ? source.WakeVelocity : Vector2.zero, current);

            /// <summary>
            /// Find this boat's <see cref="HullTideRide"/>, the component whose rise lifts her picture.
            /// Called when the rig is built and on every rescan, never per frame (rule 7).
            /// </summary>
            public void ResolveTideRide()
            {
                if (_tideRide == null && _host != null) _tideRide = _host.GetComponent<HullTideRide>();
            }

            /// <summary>
            /// The BUBBLE pool's renderers. One shared film per slot, plus the same per-slot mirroring the
            /// foam rafts use — so four films cover sixteen apparent shapes and a burst never repeats
            /// itself. Written once, here; nothing per frame (rule 7).
            /// </summary>
            private SpriteRenderer[] BuildBubbleRenderers(int count, Sprite[] films, string sortingLayer,
                                                          int sortingOrder)
            {
                var arr = new SpriteRenderer[count];
                for (int i = 0; i < count; i++)
                {
                    var go = new GameObject("bubble");
                    go.transform.SetParent(_root, worldPositionStays: false);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = films[i % films.Length];
                    WakeFoamTexture.MirrorForSlot(i, out bool flipX, out bool flipY);
                    sr.flipX = flipX;
                    sr.flipY = flipY;
                    if (!string.IsNullOrEmpty(sortingLayer)) sr.sortingLayerName = sortingLayer;
                    sr.sortingOrder = sortingOrder;
                    go.SetActive(false);
                    arr[i] = sr;
                }
                return arr;
            }

            /// <summary>
            /// The FOAM pool's renderers. Unlike every other stream these do not all share one sprite: each
            /// slot is given one of the shared bubble rafts and a mirror, both hashed from the slot index
            /// (<see cref="WakeFoamTexture.VariantForSlot"/>). Particles recycle round-robin through the
            /// slots, so consecutive deposits land on different rafts and a long trail never stamps one
            /// shape — for the cost of nothing per frame, because the sprite is written once, here.
            /// </summary>
            private SpriteRenderer[] BuildFoamRenderers(int count, Sprite[][] rafts, string sortingLayer,
                                                        int sortingOrder)
            {
                var arr = new SpriteRenderer[count];
                bool haveRafts = rafts != null && rafts.Length > 0;
                for (int i = 0; i < count; i++)
                {
                    var go = new GameObject("foam");
                    go.transform.SetParent(_root, worldPositionStays: false);
                    var sr = go.AddComponent<SpriteRenderer>();
                    if (haveRafts)
                    {
                        int variant = WakeFoamTexture.VariantForSlot(i) % rafts.Length;
                        _foamVariant[i] = variant;
                        _foamStage[i] = 0;
                        Sprite raft = RaftSprite(variant, 0);
                        sr.sprite = raft != null ? raft : _fallbackSprite;
                        WakeFoamTexture.MirrorForSlot(i, out bool flipX, out bool flipY);
                        sr.flipX = flipX;
                        sr.flipY = flipY;
                    }
                    if (!string.IsNullOrEmpty(sortingLayer)) sr.sortingLayerName = sortingLayer;
                    sr.sortingOrder = sortingOrder;
                    go.SetActive(false);
                    arr[i] = sr;
                }
                return arr;
            }

            /// <summary>One rung of one variant's age ladder, clamped on both axes so a rig built before a
            /// config change (or with the ladder switched off — one rung) can never index past the shared
            /// set. Null only if the whole set failed to build.</summary>
            private Sprite RaftSprite(int variant, int stage)
            {
                if (_foamRafts == null || _foamRafts.Length == 0) return null;
                var rungs = _foamRafts[Mathf.Clamp(variant, 0, _foamRafts.Length - 1)];
                if (rungs == null || rungs.Length == 0) return null;
                return rungs[Mathf.Clamp(stage, 0, rungs.Length - 1)];
            }

            /// <summary>How many rungs the shared ladder actually has (1 when the age-aeration is off).</summary>
            private int FoamStageCount()
                => _foamRafts != null && _foamRafts.Length > 0 && _foamRafts[0] != null
                    ? Mathf.Max(1, _foamRafts[0].Length) : 1;

            /// <summary>The tier sprite for an index from a graded set (plume or spray), or the foam-puff fallback
            /// if that tier failed to load (so a bad art load never leaves an invisible effect). Null only if even
            /// the fallback is missing.</summary>
            private Sprite TierSpriteOrFallback(Sprite[] set, int tier)
            {
                if (set != null && tier >= 0 && tier < set.Length && set[tier] != null)
                    return set[tier];
                return _fallbackSprite;
            }

            private SpriteRenderer[] BuildRenderers(int count, string name, Sprite sprite,
                                                    string sortingLayer, int sortingOrder)
            {
                var arr = new SpriteRenderer[count];
                for (int i = 0; i < count; i++)
                {
                    var go = new GameObject(name);
                    go.transform.SetParent(_root, worldPositionStays: false);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = sprite;
                    if (!string.IsNullOrEmpty(sortingLayer)) sr.sortingLayerName = sortingLayer;
                    sr.sortingOrder = sortingOrder;
                    go.SetActive(false);
                    arr[i] = sr;
                }
                return arr;
            }

            public void Tick(Vector2 current, Vector2 wind, float roughness, float time, float dt,
                             in WakeConfig cfg, Color foamColor, in WakeLineConfig lineCfg, Color lineColor,
                             in WakeGradeConfig grade, in BowSprayGradeConfig spray, Color sprayColor,
                             in WakeTrailConfig sharedTrail, in BowWaveConfig bowWave,
                             in WakeWaveConfig wave, Color waveColor, in SeaLift lift,
                             in WakeAgeRamp ramp, in SeaPaletteState palette, in WakeBubbleConfig bubbles,
                             in BowImpactConfig impact, float waterLevel)
            {
                // The trail this hull lays: a jet-driven hull throws a narrow hard stream, not a churn strip.
                WakeTrailConfig trail = WakeTrailMath.ForStyle(
                    in sharedTrail, Boat != null && Boat.Hull != null ? Boat.Hull.WakeStyle : WakeStyle.Propeller);
                if (_host == null) return;

                Vector2 pos = _host.transform.position;
                Vector2 bow = _host.transform.up;
                float speed = Boat != null ? (Boat.Velocity - current).magnitude : SourceSpeed(Source, current);
                bool aground = Boat != null && Boat.IsAground;
                // Sails drawing and no screw turning: the water lays her a thin trail (HullWaveSettings.SailTrailWidth).
                if (Boat != null)
                    HullsUnderSail.Set(Boat.gameObject, Boat.Hull != null && Boat.Hull.HasSailPlan &&
                                                        Boat.Hoist > 0.05f && Mathf.Abs(Boat.Throttle) < 0.05f);
                float bakeElev = BakeElevationDegrees();

                // The water's drawn rise under her picture this tick: the WATER's level, not her grounded
                // waterline, because the foam floats on the water (the two agree whenever she is afloat).
                // It is added where each stream is DRAWN, never where it is laid: every deposit is born,
                // advected, drifted and aged in the plan frame exactly as before; only the picture moves.
                _tideRise = _tideRide != null
                    ? TidalRide.ScreenRise(waterLevel, _tideRide.BakedWaterlineElevation)
                    : 0f;

                if (Boat != null && _lastHull != Boat.Hull)
                {
                    _lastHull = Boat.Hull;
                    _hasPrevStern = false;
                    _hasPrevBow = false;
                    _depositCarry = 0f;
                    _wakePoseSource = null;
                }
                if (_wakePoseSource == null) _wakePoseSource = _host.GetComponent<IHullWakePoseSource>();
                _hasPosedStern = _wakePoseSource != null && _wakePoseSource.TryGetWakePose(out _);
                if (_hasPosedStern && _wakePoseSource.TryGetWakePose(out HullWakePose pose))
                {
                    Vector2 datum = pose.DrawnStern - Vector2.up * _tideRise;
                    _posedStern = datum;
                    for (int i = 0; i < 3; i++) _posedStern = datum - Vector2.up * lift.LiftAt(_posedStern);
                }

                // --- GRADE the wake by hull SIZE + WEIGHT + SPEED (the owner's brief). Static hull stats come
                // through the boat's public seam (rule 4); speed is live. The magnitude drives BOTH the plume
                // tier/scale AND a coherent growth of the foam footprint so the whole wake scales with the boat. ---
                float length = Boat != null
                    ? (Boat.Hull != null ? Boat.Hull.LengthMeters : grade.LengthRefMin)
                    : (Source.WakeHullLengthMeters > 0f ? Source.WakeHullLengthMeters : grade.LengthRefMin);
                float mass = Boat != null
                    ? (Boat.Hull != null ? Boat.Hull.MassKg : grade.MassRefMin)
                    : (Source.WakeHullMassKg > 0f ? Source.WakeHullMassKg : grade.MassRefMin);
                float magnitude = WakeGrading.Magnitude01(length, mass, speed, grade);
                _driveStrength = WakeGrading.DriveStrength(speed, in grade);
                int tier = WakeGrading.TierIndex(magnitude, grade);
                float foamFactor = WakeGrading.FoamExtentFactor(magnitude, grade);

                // The plume's TURN RATE (deg/s) — the rigid straight-V sprite fades in a hard turn and hands
                // the read to the deposited trail, which actually curves with the track.
                float turnRate = _hasPrevBow ? WakeTrailMath.HeadingRateDegPerSec(_prevBow, bow, dt) : 0f;
                _prevBow = bow;
                _hasPrevBow = true;

                // Grow the foam bubbles + crisp Kelvin arms with the grade (a bigger hull's whole wake is bigger).
                // A per-tick copy of the tuned config — the pure functions take it by value, so this never mutates
                // the owner's serialized config and allocates nothing on the heap (struct copy).
                WakeConfig fcfg = ScaleFoamExtent(cfg, foamFactor);

                // --- GRADED PLUME (the boat-attached transom churn — now alive: pulse + turn fade) ---
                RenderPlume(pos, bow, speed, aground, magnitude, tier, length, bakeElev, foamColor, grade,
                            trail, turnRate, time, in lift, in ramp, in palette);

                // --- GRADED BOW SPRAY (speed-forward, its own grade — gentle on the dory by onset) ---
                RenderSpray(pos, bow, speed, aground, length, mass, bakeElev, sprayColor, spray, bowWave, time,
                            in lift, in ramp, in palette);

                // --- THE DEPOSITED TRAIL (owner ask 2026-07-23) --------------------------------------------
                // Deposits are laid at the STERN'S SWEPT TRACK — per metre travelled, not per second — and
                // then live their own life in world space (spread, advect, decay). The trail therefore
                // persists and CURVES where the boat actually went; nothing about it is glued to the hull.
                WakeConfig arm2 = ScaleFoamExtent(lineCfg.ArmConfig, foamFactor);
                if (trail.Enabled)
                {
                    DepositTrail(pos, bow, speed, aground, magnitude, length, bakeElev, fcfg, lineCfg, arm2,
                                 in trail, in wave);
                }
                else
                {
                    // The legacy boat-locked V stamp (the A/B escape hatch, owner-toggleable).
                    int count = WakeParticleSystem.EmissionCount(speed, aground, fcfg, dt, ref _emitCarry);
                    if (count > 0) _sys.Emit(count, pos, bow, speed, fcfg);
                    if (_lineSys != null)
                    {
                        int lineCount = WakeLineGeometry.EmissionCount(speed, aground, lineCfg, dt, ref _lineEmitCarry);
                        if (lineCount > 0) _lineSys.Emit(lineCount, pos, bow, speed, arm2);
                    }
                }

                // --- BOW-WAVE DROPLETS (thrown off the cutwater, left behind in world space) ---------------
                // IMPACT-DRIVEN by default (owner eyeball 2026-08-27): what the bow throws is set by how
                // hard the stem is meeting the water, not by the boat's speed alone, and it arrives in
                // bursts rather than at a metered rate. The legacy path is one bool away.
                if (_dropletSys != null && impact.Enabled)
                    ThrowBowImpact(pos, bow, speed, aground, length, bakeElev, spray, in impact,
                                   in lift, dt);
                else if (_dropletSys != null && bowWave.DropletsEnabled)
                    DepositBowDroplets(pos, bow, speed, aground, length, mass, bakeElev, spray, bowWave, dt);

                // --- BUBBLES (owner ask 2026-08-27) — formed where the hull WORKS the water --------------
                // Two interaction points, both anchored to the drawn hull ends rather than her origin: the
                // stern churn (the prop/keel wash) and the stem (the water working against the bow — the
                // bow half of the original 2026-07-23 ask, graded by the same WakeGrading magnitude the
                // plume uses). Arrival is bursty by construction; everything else about a bubble is its own.
                if (_bubbleSys != null && bubbles.Enabled)
                    FormBubbles(pos, bow, speed, aground, magnitude, length, bakeElev, in bubbles, dt);

                // --- STEP + RENDER every stream (advect with the current, dissipate, ride the displaced sea) ---
                // FOAM alone also takes a share of the WIND (owner 2026-08-07). Scoped deliberately: the
                // crests are WATER standing up and do not blow downwind, and the bow droplets already have
                // their own thrown ballistics — only the floating foam is dragged across the sea by air.
                Vector2 foamDrift = trail.Enabled
                    ? WakeTrailMath.DriftVelocity(current, wind, trail.FoamWindDriftFraction)
                    : current;
                _sys.Step(foamDrift, fcfg.VelocityDecay, dt);
                RenderFoam(roughness, time, fcfg, foamColor, in trail, in lift, in ramp, in palette);

                if (_lineSys != null)
                {
                    _lineSys.Step(current, arm2.VelocityDecay, dt);
                    RenderCrests(_lineSys, _lineRenderers, ArmLengthMeters(in trail), roughness, time,
                                 lineCfg, arm2, lineColor, in trail, in wave, waveColor, in lift,
                                 in ramp, in palette);
                }

                if (_transomSys != null)
                {
                    _transomSys.Step(current, arm2.VelocityDecay, dt);
                    // The stern roll spans the transom, not the trail: its drawn length is the churn
                    // band's full width scaled by the wave's own fraction, so it grows with the hull.
                    float rollLength = Mathf.Max(0.05f, WakeTrailMath.ChurnHalfWidth(length, in trail)
                                                        * Mathf.Max(0f, wave.TransomLengthFraction));
                    RenderCrests(_transomSys, _transomRenderers, rollLength, roughness, time,
                                 lineCfg, arm2, lineColor, in trail, in wave, waveColor, in lift,
                                 in ramp, in palette);
                }

                if (_dropletSys != null)
                {
                    float dropletDecay = impact.Enabled ? impact.VelocityDecay : bowWave.DropletVelocityDecay;
                    _dropletSys.Step(current, dropletDecay, dt);
                    RenderDroplets(time, bowWave, sprayColor, in lift, in ramp, in palette, in impact);
                }

                if (_shoulderSys != null)
                {
                    _shoulderSys.Step(current, Mathf.Clamp01(impact.ShoulderVelocityRetention), dt);
                    RenderShoulder(foamColor, impact.ShoulderAgeing, in lift, in ramp, in palette);
                }

                if (_bubbleSys != null && bubbles.Enabled)
                {
                    // Bubbles take a LARGER share of the wind than the foam does — they stand proud of the
                    // surface where the air reaches them. That difference is what makes a bubble visibly
                    // leave the trail it formed in instead of riding along in it.
                    Vector2 bubbleDrift = WakeBubbleSystem.DriftVelocity(current, wind, bubbles.WindDriftFraction);
                    _bubbleSys.Step(bubbleDrift, bubbles.VelocityDecay, dt);
                    RenderBubbles(time, in bubbles, foamColor, in lift, in ramp, in palette);
                }
            }

            /// <summary>
            /// Form this tick's bubbles at the two points where the hull works the water — the stern churn
            /// and the stem — splitting them by <see cref="WakeBubbleConfig.BowFraction"/>.
            ///
            /// <para>Arrival is <see cref="WakeBubbleSystem.BurstCount"/>: a deterministic Bernoulli over a
            /// handful of slots, so the long-run rate is the configured one while any given tick is uneven.
            /// A metered rate is a metronome, and a metronome is exactly the "organized" read this stream
            /// exists to break.</para>
            ///
            /// <para>Both anchors are the DRAWN hull ends (the projected stern/bow the plume and spray
            /// already pin to), never the boat's origin — a bubble that forms amidships is not a bubble the
            /// hull made. The birth push carries the boat's own motion outward from the churn, then decays
            /// into the water's drift like everything else in the wake.</para>
            /// </summary>
            private void FormBubbles(Vector2 pos, Vector2 bow, float speed, bool aground, float magnitude,
                                     float hullLength, float bakeElevationDegrees,
                                     in WakeBubbleConfig cfg, float dt)
            {
                float vigour = WakeBubbleSystem.Vigour01(speed, magnitude, in cfg);
                int n = WakeBubbleSystem.BurstCount(vigour, aground, in cfg, dt, _bubbleDraw);
                _bubbleDraw++;
                if (n <= 0) return;

                float hull = Mathf.Max(0.1f, hullLength);

                // Both scatters are FRACTIONS OF HULL LENGTH rather than absolute metres, which is what
                // makes them grade with the boat for free: a dragger's churn is a wider patch of water than
                // a dory's because a dragger is a bigger boat, not because a constant was tuned twice.
                float sternScatter = hull * Mathf.Max(0f, cfg.SternScatterFraction);
                float bowScatter = hull * Mathf.Max(0f, cfg.BowScatterFraction);

                // The stern cluster forms just ABAFT the transom — in the water the hull has already left,
                // not on the transom itself. The stem cluster forms right at the cutwater.
                Vector2 sternPoint = SternAnchor(pos, bow, sternScatter * 0.5f,
                                                             bakeElevationDegrees);
                Vector2 stemPoint = BowSprayGrading.BowAnchor(pos, bow, hull, 0f, bakeElevationDegrees);

                Vector2 abeam = new Vector2(bow.y, -bow.x);

                for (int i = 0; i < n; i++)
                {
                    // Which end this one formed at — a deterministic draw per bubble, not an alternation,
                    // so the split reads as chance rather than as a pattern.
                    bool atBow = WakeBubbleSystem.Hash01(_bubbleDraw * 74531u + (uint)i * 9176u)
                                 < Mathf.Clamp01(cfg.BowFraction);

                    // Stern bubbles are pushed ASTERN by the wash; stem bubbles are thrown OUT to one side
                    // or the other, which is what water working against a cutwater does.
                    Vector2 push = atBow
                        ? abeam * (speed * cfg.BirthSpeedScale
                                   * (WakeBubbleSystem.Hash01(_bubbleDraw * 31337u + (uint)i) < 0.5f ? -1f : 1f))
                        : -bow * (speed * cfg.BirthSpeedScale);

                    _bubbleSys.Form(atBow ? stemPoint : sternPoint,
                                    push,
                                    atBow ? bowScatter : sternScatter,
                                    vigour,
                                    in cfg);
                }
            }

            /// <summary>The arm crests' ONE rendered length — the OVERLAP LAW
            /// (<see cref="WakeTrailMath.ArmStreakLength"/>), or 0 under the legacy boat-locked stamp,
            /// where each streak sizes itself from its own age instead.</summary>
            private static float ArmLengthMeters(in WakeTrailConfig trail)
                => trail.Enabled
                    ? WakeTrailMath.ArmStreakLength(trail.DepositSpacingMeters, trail.KelvinHalfAngleDeg,
                                                    trail.ArmOverlapFactor)
                    : 0f;

            /// <summary>
            /// Lay this tick's TRAIL DEPOSITS along the stern's swept track: per metre of travel (the
            /// distance carry keeps the spacing exact across ticks), each deposit is two SHOULDER wavelets
            /// (into the crest-line pool) spreading outward at boatSpeed·tan(Kelvin angle) — the V that
            /// EMERGES in world space — plus, for a tunable fraction, one CENTRE churn puff (into the foam
            /// pool). Every particle is deposited at a WORLD point on the track with its birth strength
            /// baked, so the trail persists and curves after the boat has gone. Counts are hard-clamped per
            /// tick (pool safety, rule 7); a teleport-sized jump resets rather than draws a line across the
            /// map. All geometry is the pure, EditMode-tested <see cref="WakeTrailMath"/>.
            /// </summary>
            private void DepositTrail(Vector2 pos, Vector2 bow, float speed, bool aground, float magnitude,
                                      float hullLength, float bakeElevationDegrees, in WakeConfig fcfg,
                                      in WakeLineConfig lineCfg, in WakeConfig armCfg, in WakeTrailConfig trail,
                                      in WakeWaveConfig wave)
            {
                // The trail is laid at the drawn transom: the same projected stern anchor the plume pins to
                // (hull half-length + nudge, foreshortened per artwork) — never the boat's centre.
                Vector2 stern = SternAnchor(pos, bow, trail.DepositAsternOffset,
                                                        bakeElevationDegrees);

                if (!_hasPrevStern)
                {
                    _prevStern = stern;
                    _prevPos = pos;
                    _hasPrevStern = true;
                    return;
                }

                Vector2 prev = _prevStern;
                Vector2 sternSwept = stern - prev;
                Vector2 travel = pos - _prevPos;

                // A teleport (region travel, dev picker) must not stripe foam across the map. Watch BOTH
                // segments: the hull jumping is one way to get here, and a HULL SWAP is the other — the dev
                // key-cycle changes LengthMeters, which moves the stern anchor metres in one tick while the
                // boat itself has not moved at all.
                float resetLimit = Mathf.Max(1f, trail.TeleportResetMeters);
                if (travel.magnitude > resetLimit || sternSwept.magnitude > resetLimit)
                {
                    _prevStern = stern;
                    _prevPos = pos;
                    _depositCarry = 0f;
                    return;
                }

                _prevStern = stern;
                _prevPos = pos;

                // THE TRACK the trail is laid along (owner 2026-08-07: "the wake originates at the CENTRE of
                // the hull, obvious when turning"). Taking this from the stern anchor's own swept segment —
                // as it did — hands the geometry to the anchor's SWING ABOUT THE BOAT'S CENTRE in a turn,
                // which is what fanned the trail around amidships. It comes from the hull's travel now,
                // blended toward the swing by SternSwingFraction (1 restores the shipped behaviour). The
                // deposit POSITION below is untouched and still rides the stern segment, so the foam is
                // still born at the transom.
                Vector2 track = WakeTrailMath.TrackVector(travel, sternSwept, trail.SternSwingFraction);
                float dist = track.magnitude;

                // Gates: no trail below the foam's own speed threshold, none aground (and drop the carry so
                // a restart doesn't burp a clump — the EmissionCount discipline).
                if (aground || speed <= fcfg.SpeedThreshold)
                {
                    _depositCarry = 0f;
                    return;
                }

                int deposits = WakeTrailMath.DepositCount(dist, trail.DepositSpacingMeters, ref _depositCarry,
                                                          trail.MaxDepositsPerTick);
                if (deposits <= 0) return;

                Vector2 trackDir = WakeTrailMath.TrackDir(Vector2.zero, track, bow);
                float spread = WakeTrailMath.ShoulderSpreadSpeed(speed, in trail);
                // Row 29: ONE width, from the hull's own beam through the presenter seam.
                float wakeHalf = WakeHalfWidthMeters(hullLength, trail.ShoulderHalfWidthFraction);
                float halfWidth = WakeTrailMath.ShoulderHalfWidthFrom(wakeHalf, magnitude, in trail);
                halfWidth *= Mathf.Sqrt(_driveStrength);
                float lifeScale = WakeTrailMath.Graded(trail.LifetimeScaleAtMagnitude0,
                                                       trail.LifetimeScaleAtMagnitude1, magnitude);
                float sizeScale = WakeTrailMath.Graded(trail.SizeScaleAtMagnitude0,
                                                       trail.SizeScaleAtMagnitude1, magnitude);
                sizeScale *= Mathf.Sqrt(_driveStrength);
                // Birth strength: the crest lines' own speed-onset ramp, baked at emit — a trail laid at
                // speed keeps reading at the strength it was laid with after the boat slows (the persistence
                // the owner asked for), while a barely-moving boat lays a faint trail.
                float lineBirth = WakeLineGeometry.SpeedOnset(speed, in lineCfg);
                lineBirth *= _driveStrength;
                float foamBirth = Mathf.Clamp01(WakeGrading.Ramp01(speed, fcfg.SpeedThreshold,
                                                                   Mathf.Max(0.2f, fcfg.SpeedThreshold)));
                foamBirth *= _driveStrength;

                int churnPuffs = WakeTrailMath.ChurnPuffCount(in trail);
                float churnHalf = WakeTrailMath.ChurnHalfWidthFrom(wakeHalf, in trail);
                churnHalf *= Mathf.Sqrt(_driveStrength);

                // The WAKE WAVE's birth amplitude, in METRES of displaced water — baked into each crest at
                // emit for the same reason the birth strength is: a wave laid at speed must keep the height
                // it was laid with after she comes off the throttle, or the whole trail would flatten at
                // once. 0 when the wave is switched off, which is what makes the crest stream fall back to
                // the flat line rendering byte-for-byte (the A/B).
                float waveAmplitude = wave.Enabled
                    ? WakeWaveMath.BirthAmplitudeMeters(magnitude, speed, in wave)
                    : 0f;

                for (int i = 0; i < deposits; i++)
                {
                    float t = WakeTrailMath.DepositT(i, deposits);
                    Vector2 basePos = WakeTrailMath.PointOnTrack(prev, stern, t);

                    // Two shoulder wavelets — the emergent V arms (crest-line pool: thin oriented streaks).
                    // Orientation is BAKED along the analytic arm locus (ArmOrientDeg), never the decaying
                    // velocity — cause 1 of the "horizontal dashes" playtest read (2026-07-23).
                    if (_lineSys != null)
                    {
                        for (int side = -1; side <= 1; side += 2)
                        {
                            Vector2 p = WakeTrailMath.ShoulderPoint(basePos, trackDir, side, halfWidth);
                            Vector2 v = WakeTrailMath.ShoulderVelocity(trackDir, side, spread, speed, in trail);
                            // Both modes lay the ribbon down the arm's analytic locus. The WAVE additionally
                            // needs its cross axis pointing OUTWARD (that is the way this arm's water is
                            // travelling, and the side its lit crest belongs on); the flat crest LINE is
                            // symmetric and takes the locus as-is, unchanged from before.
                            float orient = wave.Enabled
                                ? WakeWaveMath.ArmCrestOrientDeg(trackDir, side, trail.KelvinHalfAngleDeg)
                                : WakeTrailMath.ArmOrientDeg(trackDir, side, trail.KelvinHalfAngleDeg);
                            _lineSys.EmitAt(p, v, in armCfg, lifeScale, sizeScale, lineBirth, orient,
                                            waveAmplitude);
                        }
                    }

                    // The STERN ROLL — the raised water the transom drags behind it, laid ACROSS the track.
                    // It is the piece the retired plume decal was really drawing, and the one thing the two
                    // diverging arms cannot express. Short-lived on purpose: it belongs to the transom and
                    // collapses just astern of it, handing the read to the arms.
                    if (_transomSys != null && wave.Enabled && wave.TransomCrest)
                    {
                        Vector2 v = -trackDir * (speed * Mathf.Clamp01(trail.AsternDriftFraction));
                        _transomSys.EmitAt(basePos, v, in armCfg,
                                           lifeScale * Mathf.Max(0.01f, wave.TransomLifetimeScale),
                                           sizeScale, lineBirth,
                                           WakeWaveMath.TransomOrientDeg(trackDir),
                                           waveAmplitude * Mathf.Max(0f, wave.TransomAmplitudeScale));
                    }

                    // While the water draws her real waves, her churn is the water's own foam buffer (the same
                    // foam path as every other foam on the sea): the drawn puffs below are not laid. Deterministic
                    // either way (rule 5): the switch only decides whether the hashed stream is laid.
                    bool drawnFoam = !DrawnFoamRetired(GameServices.HullWaves);
                    // The centre lane (foam pool) for a deterministic fraction of deposits — the long white
                    // wash down the middle of the trail, fading astern.
                    float dice = WakeParticleSystem.Hash01(_depositCounter * 0x9E3779B1u + 0x2Fu);
                    _depositCounter++;
                    if (drawnFoam && dice < Mathf.Clamp01(trail.CenterChurnFraction))
                    {
                        Vector2 v = -trackDir * (speed * Mathf.Clamp01(trail.AsternDriftFraction));
                        _sys.EmitAt(basePos, v, in fcfg, lifeScale, sizeScale, foamBirth);
                    }

                    // The NEAR-STERN CHURN BAND ("bubble close to the boat, be foamy close to the boat"):
                    // big overlapping puffs jittered across the churn strip. Deliberately SHORT-lived —
                    // they die before the boat gets far, so the dense bubbling white band exists only
                    // right behind the transom and hands the read to the long pattern. Count hard-clamped
                    // per deposit (rule 7); lateral dice deterministic (rule 5).
                    for (int cpuff = 0; drawnFoam && cpuff < churnPuffs; cpuff++)
                    {
                        float lat = WakeParticleSystem.Hash01(_depositCounter * 0x165667B1u + 0x51u) * 2f - 1f;
                        _depositCounter++;
                        Vector2 p = WakeTrailMath.ChurnPoint(basePos, trackDir, lat, churnHalf);
                        Vector2 v = -trackDir * (speed * Mathf.Clamp01(trail.AsternDriftFraction));
                        _sys.EmitAt(p, v, in fcfg, Mathf.Max(0.01f, trail.ChurnLifetimeScale),
                                    Mathf.Max(0.01f, trail.ChurnSizeScale) * sizeScale, foamBirth);
                    }
                }
            }

            /// <summary>
            /// THROW this tick's bow spray — the impact-driven replacement for the metered droplet stream
            /// and for the authored spray sheet it stood beside (owner eyeball 2026-08-27: <i>"the bow
            /// splash reads identical to the rear wake … not physics based or dynamic"</i>).
            ///
            /// <para><b>The signal is the COLLISION, not the speed.</b> The sea is sampled twice through
            /// the shared <see cref="SeaLift"/> — the Core displaced-sea seam, at the drawn cutwater and at
            /// the hull's own centre — and what drives the splash is the RATE at which the gap between them
            /// opens: the stem burying into a face. A hull merely rising on a swell lifts both points and
            /// cancels out, so a boat riding a big smooth roll throws nothing while the same boat punching
            /// into a short head sea throws hard. That difference is the whole of "dynamic", and no amount
            /// of speed-keyed tuning could produce it.</para>
            ///
            /// <para><b>Everything about the throw is per-droplet</b> (the bubble lane's doctrine): arrival
            /// is a Bernoulli burst rather than a metered rate, size is heavy-tailed so a few gouts are
            /// individually readable in a haze of fine spray, and each carries its own scatter, life and
            /// launch ray. Deterministic from the tick counter (rule 5), hard-capped per tick by the burst
            /// slots (rule 7), allocation-free.</para>
            ///
            /// <para>With no displaced sea the encounter rate is identically 0 and the splash falls back to
            /// the speed carrier alone — a real flat-plane limit, not an approximation of one.</para>
            /// </summary>
            private void ThrowBowImpact(Vector2 pos, Vector2 bow, float speed, bool aground,
                                        float hullLength, float bakeElevationDegrees,
                                        in BowSprayGradeConfig spray, in BowImpactConfig cfg,
                                        in SeaLift lift, float dt)
            {
                Vector2 cutwater = BowSprayGrading.BowAnchor(pos, bow, hullLength, spray.SprayBowOffset,
                                                             bakeElevationDegrees);

                // The two reads that make this an impact rather than a speed ramp. Both go through the ONE
                // shared rule (rule 4); inactive lift returns 0 for both, so the difference is 0 too.
                float stemLift = lift.LiftAt(cutwater);
                float hullLift = lift.LiftAt(pos);
                float encounter = _hasPrevLift
                    ? BowImpactMath.EncounterRate(stemLift, hullLift, _prevStemLift, _prevHullLift, dt)
                    : 0f;
                _prevStemLift = stemLift;
                _prevHullLift = hullLift;
                _hasPrevLift = true;

                float impact01 = BowImpactMath.Impact01(speed, encounter, in cfg);
                // THE BOW SHOULDER: the broken water she pushes aside, a short run of foam dots along both sides
                // of the stem at the waterline. Not laid into the sea's foam sheet: what is laid there stays for
                // seconds, and the hull drove over it and drew it out behind the transom as a white centre (the
                // 12-17 fourth review). These are carried with her and gone long before her stern.
                if (_shoulderSys != null) LayShoulder(cutwater, bow, speed, aground, in cfg, dt);

                int count = BowImpactMath.BurstCount(impact01, aground, in cfg, dt, _bowDraw);
                _bowDraw++;
                if (count <= 0) return;

                // A per-droplet config carrying only the lifetime jitter — size comes from the impact's own
                // heavy-tailed draw, not from EmitAt's symmetric one, because a symmetric jitter about a
                // mean is exactly the uniform field this stream exists to break. Struct copy, no allocation.
                WakeConfig dcfg = default;
                dcfg.Lifetime = Mathf.Max(0.05f, cfg.Lifetime);
                dcfg.FoamSize = 1f;                       // the size scale below carries the real diameter
                dcfg.LifetimeJitter = Mathf.Clamp01(cfg.LifetimeJitter);
                dcfg.SizeJitter = 0f;
                dcfg.StartAlpha = 1f;
                dcfg.FadePower = 1f;
                dcfg.SpreadFactor = 1f;

                for (int i = 0; i < count; i++)
                {
                    uint dice = _bowDraw * 0x27D4EB2Fu + (uint)i * 0x9E3779B1u;
                    float fan = WakeParticleSystem.Hash01(dice) * 2f - 1f;
                    float uSize = WakeParticleSystem.Hash01(dice * 40503u + 7u);
                    float uAngle = WakeParticleSystem.Hash01(dice * 22695477u + 29u);
                    float uRad = WakeParticleSystem.Hash01(dice * 1103515245u + 31u);

                    // sqrt keeps the scatter AREA-uniform; a raw uniform radius piles every burst at its
                    // own centre, which is the stacked look the scatter exists to avoid.
                    float ang = uAngle * Mathf.PI * 2f;
                    float rad = Mathf.Max(0f, cfg.ScatterMeters) * Mathf.Sqrt(uRad);
                    Vector2 at = cutwater + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * rad;

                    Vector2 v = BowImpactMath.LaunchVelocity(bow, speed, fan, impact01, in cfg);
                    // The birth strength is BAKED at the impact that threw it, like every other stream's:
                    // a droplet thrown hard keeps its brightness after the boat has driven past.
                    _dropletSys.EmitAt(at, v, in dcfg, 1f, BowImpactMath.SizeAt(uSize, in cfg),
                                       Mathf.Clamp01(impact01));
                }
            }

            /// <summary>
            /// Lay this tick's BOW-SHOULDER dots: along both sides of the stem, from the cutwater aft over
            /// <see cref="BowImpactConfig.ShoulderLengthMeters"/>, flaring out to the hull's shoulder, by her
            /// speed (<see cref="BowImpactMath.ShoulderOnset"/>, nothing at a rowing pace). Each is carried with her
            /// at most of her speed and pushed a little outboard, and lives a fraction of a second.
            /// Deterministic from its own dot counter (rule 5), capped by its own pool (rule 7).
            /// </summary>
            private void LayShoulder(Vector2 cutwater, Vector2 bow, float speed, bool aground,
                                     in BowImpactConfig cfg, float dt)
            {
                float onset = aground ? 0f : BowImpactMath.ShoulderOnset(speed, in cfg);
                int n = BowImpactMath.ShoulderCount(onset, dt, in cfg, ref _shoulderCarry);
                if (n <= 0) return;
                Vector2 fwd = bow.sqrMagnitude > 1e-8f ? bow.normalized : Vector2.up;
                Vector2 across = new Vector2(-fwd.y, fwd.x);
                float halfBeam = WakeHalfBeamMeters();

                WakeConfig dcfg = default;
                dcfg.Lifetime = Mathf.Max(0.05f, cfg.ShoulderLifetime);
                dcfg.FoamSize = Mathf.Max(0.01f, cfg.ShoulderDotMeters);
                dcfg.LifetimeJitter = Mathf.Clamp01(cfg.LifetimeJitter);
                dcfg.SizeJitter = 0f;
                dcfg.StartAlpha = 1f;
                dcfg.FadePower = 1f;
                dcfg.SpreadFactor = 1f;

                for (int i = 0; i < n; i++)
                {
                    uint dice = _shoulderDraw * 0x9E3779B1u + 0x5BD1E995u;
                    float side = (_shoulderDraw & 1u) == 0u ? 1f : -1f;
                    _shoulderDraw++;
                    // Piled toward the stem and spread outboard from her side, opening aft: a wedge that touches
                    // her stem at the waterline (the fifth review: "a faint detached dotted line").
                    float u = BowImpactMath.ShoulderAlong(WakeParticleSystem.Hash01(dice), in cfg);
                    float spread = WakeParticleSystem.Hash01(dice * 40503u + 11u);
                    Vector2 at = cutwater + fwd * (Mathf.Max(0f, cfg.ShoulderLeadMeters)
                                                   - u * Mathf.Max(0f, cfg.ShoulderLengthMeters))
                               + across * side * BowImpactMath.ShoulderOutboard(u, spread, halfBeam, in cfg);
                    Vector2 v = fwd * (speed * Mathf.Clamp01(cfg.ShoulderCarry))
                              + across * side * Mathf.Max(0f, cfg.ShoulderSpreadSpeed);
                    _shoulderSys.EmitAt(at, v, in dcfg, 1f, 1f, onset);
                }
            }

            /// <summary>Her watertight half-beam (m) through the hull presenter seam; 0 with no hull rig.</summary>
            private float WakeHalfBeamMeters()
            {
                if (_host == null) return 0f;
                var host = _host.GetComponent<BoatHullPresenterHost>();
                if (host != null && host.Presenter != null) return host.Presenter.WatertightHalfBeamMeters;
                return _hullFallback != null ? _hullFallback.WatertightHalfBeamMeters : 0f;
            }

            /// <summary>
            /// Draw the live BOW-SHOULDER dots: the foam's own colour down the sea's age ramp, fading over their
            /// short life, as whole art pixels riding the displaced sea like every other wake element.
            /// </summary>
            private void RenderShoulder(Color foamColor, float ageing, in SeaLift lift, in WakeAgeRamp ramp,
                                        in SeaPaletteState palette)
            {
                WakeConfig rcfg = default;
                rcfg.StartAlpha = 1f;
                rcfg.FadePower = 1f;
                rcfg.SpreadFactor = 1f;
                var pool = _shoulderSys.Pool;
                for (int i = 0; i < pool.Length; i++)
                {
                    var sr = _shoulderRenderers[i];
                    ref readonly var p = ref pool[i];
                    if (!p.Alive)
                    {
                        if (sr.gameObject.activeSelf) sr.gameObject.SetActive(false);
                        continue;
                    }
                    float life = WakeParticleSystem.Life01(p.Age, p.Lifetime);
                    float depth = DepthUnder(in lift, in ramp, p.Pos);
                    float ride = lift.LiftAt(p.Pos, depth);
                    // Fresh water beside the stem: it walks only part of the way down the age ramp.
                    var col = WakeFoamAgeing.Shade(foamColor, life * Mathf.Clamp01(ageing), p.Seed, in ramp, in palette,
                                                   BodyUnder(in ramp, in palette, depth));
                    col.a = WakeParticleSystem.LifeFade(life, rcfg) * p.BirthStrength;
                    DoryOarSplashEmitter.PlacePixelDot(sr, _dropletDots,
                        new Vector2(p.Pos.x, p.Pos.y + ride + _tideRise), p.BaseSize, col);
                }
            }

            /// <summary>
            /// Shed this tick's BOW-WAVE droplets: flecks thrown forward off the cutwater inside a fan, at a            /// <summary>
            /// Shed this tick's BOW-WAVE droplets: flecks thrown forward off the cutwater inside a fan, at a
            /// fraction of boat speed, which the boat then drives PAST — deposited in world space, they
            /// stream down the flanks and die in under a second: the "crashing against the bow" read. Rate
            /// rides the SAME dory-gentle speed-onset ramp as the spray sheet (a rowed dory sees a few
            /// flecks; the fast hulls the full spatter), count hard-clamped per tick (rule 7), fan ray +
            /// jitter deterministic from the droplet system's own emit counter (rule 5).
            /// </summary>
            private void DepositBowDroplets(Vector2 pos, Vector2 bow, float speed, bool aground,
                                            float hullLength, float massKg, float bakeElevationDegrees,
                                            in BowSprayGradeConfig spray, in BowWaveConfig bowWave, float dt)
            {
                float onset = BowSprayGrading.SpeedOnset(speed, in spray);
                if (aground) onset = 0f;
                int count = WakeTrailMath.DropletCount(onset, bowWave.DropletsPerSecond, dt, ref _dropletCarry,
                                                       bowWave.MaxDropletsPerTick);
                if (count <= 0) return;

                float magnitude = BowSprayGrading.Magnitude01(hullLength, massKg, speed, in spray);
                float sizeScale = 1f + Mathf.Max(0f, bowWave.DropletSizeMagnitudeBoost) * magnitude;
                Vector2 cutwater = BowSprayGrading.BowAnchor(pos, bow, hullLength, spray.SprayBowOffset,
                                                             bakeElevationDegrees);

                // A per-droplet config carrying the droplet lifetime/size so EmitAt's jitter machinery is
                // reused verbatim (struct copy — no allocation, the serialized configs untouched).
                WakeConfig dcfg = default;
                dcfg.Lifetime = Mathf.Max(0.05f, bowWave.DropletLifetime);
                dcfg.FoamSize = Mathf.Max(0.01f, bowWave.DropletSize);
                dcfg.LifetimeJitter = 0.3f;
                dcfg.SizeJitter = 0.35f;
                dcfg.StartAlpha = 1f;
                dcfg.FadePower = 1.2f;
                dcfg.SpreadFactor = 1.3f;

                for (int i = 0; i < count; i++)
                {
                    // The fan ray, deterministic per droplet (−1..1 across the fan).
                    float fan = WakeParticleSystem.Hash01(_depositCounter * 0x27D4EB2Fu + 0xB5u) * 2f - 1f;
                    _depositCounter++;
                    Vector2 v = WakeTrailMath.DropletVelocity(bow, speed, fan, in bowWave);
                    _dropletSys.EmitAt(cutwater, v, in dcfg, 1f, sizeScale, Mathf.Clamp01(onset));
                }
            }

            /// <summary>
            /// The bake elevation of THIS boat's current skin — what the plume and spray anchors must be
            /// projected through, because the hull is drawn by a ¾ camera while the anchors are computed in
            /// honest top-down world metres. Read off the boat's own
            /// <see cref="DirectionalBoatSprite.BakeElevationDegrees"/>, which the skinner sets from the
            /// artwork's <see cref="BoatVisualDef.ArtBakeElevationDegrees"/> — per-artwork, never a global
            /// sin(40°): the iso kits bake at 40, the hand-drawn compass the ambient fleet wears is not a bake
            /// at all and must not be foreshortened.
            ///
            /// <para>An unskinned boat (no compass component) has no baked camera to speak of, so it reads 90 —
            /// a plan view, i.e. exactly where its wake has always gone. The component is re-resolved while it
            /// is missing so a boat skinned AFTER its rig was built still finds it; once found it is cached,
            /// and a hull swap re-Configures the same component in place rather than replacing it.</para>
            /// </summary>
            /// <summary>
            /// 🔴 <b>ROW 29 — the ONE root distance, resolved through the same presenter the elevation
            /// comes from.</b> A mesh hull answers with her rig-lofted
            /// <c>HullMeshDef.WakeSternOffsetMeters</c>, which is the number the advected foam buffer has
            /// used since PR 11a; a hull with no rig answers 0 and
            /// <see cref="HiddenHarbours.Core.WakeRootMath.SternOffsetMeters"/> falls back to half her
            /// length — the rule the sprite wake has always used, so she is unchanged.
            /// </summary>
            private float SternOffsetMeters()
            {
                float rigged = 0f;
                if (_host != null)
                {
                    var host = _host.GetComponent<BoatHullPresenterHost>();
                    if (host != null && host.Presenter != null) rigged = host.Presenter.WakeSternOffsetMeters;
                    else if (_hullFallback != null) rigged = _hullFallback.WakeSternOffsetMeters;
                }
                float length = Boat != null ? (Boat.Hull != null ? Boat.Hull.LengthMeters : 0f)
                    : Source != null ? Source.WakeHullLengthMeters : 0f;
                return HiddenHarbours.Core.WakeRootMath.SternOffsetMeters(rigged, length);
            }

            private Vector2 SternAnchor(Vector2 pos, Vector2 bow, float asternOffset, float elevation)
                => _hasPosedStern
                    ? WakeRootMath.ProjectAlongHeading(_posedStern, bow, -asternOffset, elevation)
                    : WakeGrading.SternAnchorFromRoot(pos, bow, SternOffsetMeters(), asternOffset, elevation);

            /// <summary>Row 29 — the ONE width, from the same seam. A hull with no rig reports 0 and the
            /// legacy length fraction answers for her.</summary>
            private float WakeHalfWidthMeters(float hullLengthMeters, float lengthFraction)
            {
                float halfBeam = 0f;
                if (_host != null)
                {
                    var host = _host.GetComponent<BoatHullPresenterHost>();
                    if (host != null && host.Presenter != null) halfBeam = host.Presenter.WatertightHalfBeamMeters;
                    else if (_hullFallback != null) halfBeam = _hullFallback.WatertightHalfBeamMeters;
                }
                return HiddenHarbours.Core.WakeRootMath.WakeHalfWidthMeters(halfBeam, hullLengthMeters,
                                                                            lengthFraction);
            }

            private float BakeElevationDegrees()
            {
                if (_host == null) return PlanViewElevationDegrees;

                // The live presenter first (no allocation: the host component holds it) — the skinner
                // republishes it on every hull apply, so a swap to a mesh hull (whose compass component
                // is destroyed) keeps answering with the new artwork's elevation instead of decaying to
                // the plan view.
                var host = _host.GetComponent<BoatHullPresenterHost>();
                if (host != null && host.Presenter != null) return host.Presenter.BakeElevationDegrees;

                // Legacy fallback (a rig the skinner has not touched): wrap the compass once and keep it.
                if (_hullFallback == null)
                {
                    var directional = _host.GetComponent<DirectionalBoatSprite>();
                    if (directional != null) _hullFallback = new SpriteHullPresenter(directional);
                }
                return _hullFallback != null ? _hullFallback.BakeElevationDegrees : PlanViewElevationDegrees;
            }

            /// <summary>A per-tick copy of a foam <see cref="WakeConfig"/> with its FOOTPRINT (foam size + Kelvin
            /// arm length) grown by the grade factor, so the procedural wake scales coherently with the graded
            /// plume. Struct copy — no heap allocation, never mutates the serialized config.</summary>
            private static WakeConfig ScaleFoamExtent(WakeConfig c, float factor)
            {
                c.FoamSize *= factor;
                c.ArmLength *= factor;
                return c;
            }

            /// <summary>
            /// Draw the graded plume: the authored tier sprite pinned APEX-at-the-stern and oriented so it widens
            /// astern, scaled continuously by the magnitude and faded in with the speed onset (none at rest / when
            /// aground). Hidden when the plume is disabled, off-onset, or has no usable sprite. One renderer, one
            /// shared sprite per tier — no allocation.
            ///
            /// <para><b>The orientation fix.</b> The apex is anchored at the boat's actual STERN
            /// (<see cref="WakeGrading.SternAnchor"/> walks half the hull length back from the boat-origin, which
            /// sits at the hull centre) — the old code offset from the ORIGIN, which buried ~the whole plume under
            /// the hull so only its wide faint tail showed past the stern and the wake read as backwards. The art's
            /// narrow apex is at the image TOP (pixel-verified by <c>WakeArtOrientationTests</c>); the apex pivot
            /// pins there and the body trails + widens astern because local +Y is aligned with the bow
            /// (<see cref="WakeGrading.OrientAngleDeg"/>, which also carries the owner's PlumeFlip escape hatch).</para>
            /// </summary>
            private void RenderPlume(Vector2 pos, Vector2 bow, float speed, bool aground, float magnitude, int tier,
                                     float hullLength, float bakeElevationDegrees, Color tint,
                                     in WakeGradeConfig grade, in WakeTrailConfig trail, float turnRateDegPerSec,
                                     float time, in SeaLift lift, in WakeAgeRamp ramp, in SeaPaletteState palette)
            {
                if (_plume == null) return;

                float onset = WakeGrading.SpeedOnset(speed, in grade);
                // The rigid straight-V sprite cannot bend: fade it with turn rate so a hard turn hands the
                // wake read to the deposited trail (which curves). 1 on a straight run.
                float turnFade = WakeTrailMath.TurnFade01(turnRateDegPerSec, in trail);
                Sprite sprite = TierSpriteOrFallback(_tierSprites, tier);
                if ((Boat != null && Boat.Hull != null && Boat.Hull.WakeStyle == WakeStyle.Displacement) ||
                    !grade.PlumeEnabled || aground || onset <= 0f || turnFade <= 0f || sprite == null)
                {
                    if (_plume.gameObject.activeSelf) _plume.gameObject.SetActive(false);
                    return;
                }

                _plume.sprite = sprite;

                Vector2 apex = SternAnchor(pos, bow,
                                                               grade.PlumeAsternOffset, bakeElevationDegrees);
                // The churn pulse: the transom wash BOILS (bounded, deterministic) instead of sitting glued.
                float scalePulse = WakeTrailMath.ChurnPulse(time, _pulseSeed, trail.PlumePulseHz,
                                                            trail.PlumePulseScaleAmount);
                float alphaPulse = WakeTrailMath.ChurnPulse(time, _pulseSeed + 0.37f, trail.PlumePulseHz,
                                                            trail.PlumePulseAlphaAmount);
                float scale = WakeGrading.PlumeScale(magnitude, in grade) * scalePulse;
                scale *= Mathf.Sqrt(_driveStrength);
                float angleDeg = WakeGrading.OrientAngleDeg(bow, grade.PlumeFlip);
                // Ride the displaced sea at the transom (0 when the displaced sea is off — the flat plane).
                float ride = lift.LiftAt(apex);

                var t = _plume.transform;
                t.position = new Vector3(apex.x, apex.y + ride + _tideRise, 0f);
                t.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
                t.localScale = new Vector3(scale, scale, 1f);
                // The plume IS the moment of churn, continuously — so it draws at the ramp's fresh end:
                // the sea's own foam anchor rather than a component constant that happened to be white.
                var col = WakeFoamAgeing.ShadeFresh(tint, in ramp, in palette);
                col.a = Mathf.Clamp01(Mathf.Clamp01(grade.PlumeStartAlpha) * _driveStrength * turnFade * alphaPulse);
                _plume.color = col;
                if (!_plume.gameObject.activeSelf) _plume.gameObject.SetActive(true);
            }

            /// <summary>
            /// Draw the graded BOW SPRAY: the authored tier sprite pinned IMPACT-at-the-cutwater
            /// (<see cref="BowSprayGrading.BowAnchor"/> — half the hull ahead of the boat origin) with the
            /// droplet fan spreading ahead of the bow, tier-swapped + continuously scaled by the spray's own
            /// speed-forward magnitude and faded in by its speed-onset ramp. That ramp is what keeps the dory
            /// honest to the owner's brief: its rowed top speed only reaches the bottom of the ramp, so the
            /// slowest boat in the game shows at most a subtle gradual wisp while faster hulls earn the full
            /// sheet. Hidden at rest, when aground, when disabled, or with no usable sprite. One renderer, one
            /// shared sprite per tier — no allocation (rule 7); visual-only (rule 5).
            /// </summary>
            private void RenderSpray(Vector2 pos, Vector2 bow, float speed, bool aground,
                                     float hullLength, float massKg, float bakeElevationDegrees, Color tint,
                                     in BowSprayGradeConfig spray, in BowWaveConfig bowWave, float time,
                                     in SeaLift lift, in WakeAgeRamp ramp, in SeaPaletteState palette)
            {
                if (_sprayRenderer == null) return;

                float onset = BowSprayGrading.SpeedOnset(speed, in spray);
                float magnitude = BowSprayGrading.Magnitude01(hullLength, massKg, speed, in spray);
                int tier = BowSprayGrading.TierIndex(magnitude, in spray);
                Sprite sprite = TierSpriteOrFallback(_spraySprites, tier);
                if (!spray.SprayEnabled || aground || onset <= 0f || sprite == null)
                {
                    if (_sprayRenderer.gameObject.activeSelf) _sprayRenderer.gameObject.SetActive(false);
                    return;
                }

                _sprayRenderer.sprite = sprite;

                Vector2 impact = BowSprayGrading.BowAnchor(pos, bow, hullLength, spray.SprayBowOffset, bakeElevationDegrees);
                // The impact churn: the sheet CRASHES (a faster, deeper pulse than the plume's boil) instead
                // of sitting glued to the stem. Bounded + deterministic; 0 amounts restore the decal.
                float scalePulse = WakeTrailMath.ChurnPulse(time, _pulseSeed + 0.71f, bowWave.SprayPulseHz,
                                                            bowWave.SprayPulseScaleAmount);
                float alphaPulse = WakeTrailMath.ChurnPulse(time, _pulseSeed + 0.11f, bowWave.SprayPulseHz,
                                                            bowWave.SprayPulseAlphaAmount);
                float scale = BowSprayGrading.SprayScale(magnitude, in spray) * scalePulse;
                float angleDeg = WakeGrading.OrientAngleDeg(bow, spray.SprayFlip);
                // Ride the displaced sea at the cutwater — the bow wave climbs the swell with the bow.
                float ride = lift.LiftAt(impact);

                var t = _sprayRenderer.transform;
                t.position = new Vector3(impact.x, impact.y + ride + _tideRise, 0f);
                t.localRotation = Quaternion.Euler(0f, 0f, angleDeg);
                t.localScale = new Vector3(scale, scale, 1f);
                // Like the plume, the spray sheet is continuously fresh — the water working against the
                // stem right now. It draws at the sea's own foam anchor rather than a component constant.
                var col = WakeFoamAgeing.ShadeFresh(tint, in ramp, in palette);
                col.a = Mathf.Clamp01(Mathf.Clamp01(spray.SprayStartAlpha) * onset * alphaPulse);
                _sprayRenderer.color = col;
                if (!_sprayRenderer.gameObject.activeSelf) _sprayRenderer.gameObject.SetActive(true);
            }

            /// <summary>
            /// Draw the foam pool. Beyond the fade/spread/boil the shipped pass already had, this is where
            /// the owner's 2026-08-07 DISPERSAL reads land — the two that are render-only:
            ///
            /// <list type="bullet">
            /// <item><b>The raft OPENS UP with age.</b> Each puff climbs the shared aeration ladder
            /// (<see cref="WakeTrailMath.AgeStageIndex"/>), so the mat grows holes as it dies rather than
            /// keeping one solid silhouette and merely dimming — the difference between foam going back to
            /// water and a decal being turned down. The sprite is written ONLY on a rung crossing (three
            /// times in a whole lifetime), so the "nothing per frame" cost the raft pass paid for holds.</item>
            /// <item><b>The band SHEARS apart</b> (<see cref="WakeTrailMath.DispersalOffset"/>): each puff
            /// takes its own small drift, so a laid trail stops translating as one rigid sheet and the
            /// overlap that made it read solid breaks down. Deterministic from the particle's own seed and
            /// applied at RENDER only, exactly like the wave distortion beside it.</item>
            /// </list>
            ///
            /// <para>The third dispersal read — the WIND walking the whole trail off the track — is not
            /// here: it is real advection, and lives in the integration
            /// (<see cref="WakeTrailMath.DriftVelocity"/>).</para>
            /// </summary>
            private void RenderFoam(float roughness, float time, in WakeConfig cfg, Color foamColor,
                                    in WakeTrailConfig trail, in SeaLift lift,
                                    in WakeAgeRamp ramp, in SeaPaletteState palette)
            {
                var pool = _sys.Pool;
                int stages = FoamStageCount();
                for (int i = 0; i < pool.Length; i++)
                {
                    var sr = _renderers[i];
                    ref readonly var p = ref pool[i];
                    if (!p.Alive)
                    {
                        if (sr.gameObject.activeSelf) sr.gameObject.SetActive(false);
                        continue;
                    }

                    float life = WakeParticleSystem.Life01(p.Age, p.Lifetime);

                    // Climb the aeration ladder. One int compare per live puff per frame; the sprite write
                    // happens only on the (stages−1) crossings of a whole lifetime.
                    if (stages > 1)
                    {
                        int stage = WakeTrailMath.AgeStageIndex(life, stages);
                        if (stage != _foamStage[i])
                        {
                            _foamStage[i] = stage;
                            Sprite raft = RaftSprite(_foamVariant[i], stage);
                            if (raft != null) sr.sprite = raft;
                        }
                    }
                    // BirthStrength is baked at emit — a deposited trail keeps the brightness it was laid
                    // with even after the boat stops (template-emitted puffs carry 1, unchanged).
                    float alpha = WakeParticleSystem.LifeFade(life, cfg) * p.BirthStrength;
                    float sizeM = WakeParticleSystem.LifeSpread(p.BaseSize, life, cfg);
                    // The BUBBLING read ("bubble close to the boat"): fresh foam boils — size + alpha pulse
                    // at full amount at birth, easing to calm by end of life so only the near-stern churn
                    // band visibly bubbles. Render-only, bounded, deterministic (rule 5); gated on the
                    // trail so Enabled=false restores the legacy stamp byte-identically (the A/B contract).
                    if (trail.Enabled)
                    {
                        sizeM *= WakeTrailMath.AgedPulse(time, p.Seed, trail.FoamPulseHz,
                                                         trail.FoamPulseAmount, life);
                        alpha *= WakeTrailMath.AgedPulse(time, p.Seed + 0.53f, trail.FoamPulseHz,
                                                         trail.FoamPulseAmount * 0.6f, life);
                    }
                    Vector2 renderPos = WakeParticleSystem.RenderPosition(in p, time, roughness, cfg);
                    // The SHEAR: each puff wanders a little off its neighbours so the band tears instead of
                    // sliding as one sheet. Gated on the trail, like the boil above, so Enabled=false keeps
                    // the legacy stamp byte-identical.
                    if (trail.Enabled)
                        renderPos += WakeTrailMath.DispersalOffset(p.Seed, p.Age,
                                                                   trail.FoamDispersalMetersPerSecond);
                    // Ride the displaced sea at the FOAM'S OWN position — laid foam heaves with the swell
                    // passing under it (display-only; the integrated position is untouched).
                    float depth = DepthUnder(in lift, in ramp, p.Pos);
                    float ride = lift.LiftAt(p.Pos, depth);

                    var t = sr.transform;
                    t.position = new Vector3(renderPos.x, renderPos.y + ride + _tideRise, 0f);
                    t.localScale = new Vector3(sizeM, sizeM, 1f);
                    // THE AGE RAMP (owner ask 2026-08-27): white only at the churn, then down the sea's own
                    // palette. This is the line the old defect lived on — the tint used to be the same
                    // serialized white for the whole life, and only `alpha` ever moved.
                    var col = WakeFoamAgeing.Shade(foamColor, life, p.Seed, in ramp, in palette,
                                                   BodyUnder(in ramp, in palette, depth));
                    col.a = alpha;
                    sr.color = col;
                    if (!sr.gameObject.activeSelf) sr.gameObject.SetActive(true);
                }
            }

            /// <summary>
            /// Draw the live BOW-WAVE droplets: tiny flecks fading fast, riding the displaced sea like every
            /// other wake element. Same pooled discipline as the foam (hidden when dead, never destroyed).
            /// </summary>
            private void RenderDroplets(float time, in BowWaveConfig bowWave, Color sprayColor, in SeaLift lift,
                                        in WakeAgeRamp ramp, in SeaPaletteState palette,
                                        in BowImpactConfig impact)
            {
                // A minimal per-tick render config for the life curves (struct copy, no allocation).
                WakeConfig rcfg = default;
                rcfg.StartAlpha = 1f;
                rcfg.FadePower = 1.2f;
                rcfg.SpreadFactor = 1.3f;

                var pool = _dropletSys.Pool;
                for (int i = 0; i < pool.Length; i++)
                {
                    var sr = _dropletRenderers[i];
                    ref readonly var p = ref pool[i];
                    if (!p.Alive)
                    {
                        if (sr.gameObject.activeSelf) sr.gameObject.SetActive(false);
                        continue;
                    }

                    float life = WakeParticleSystem.Life01(p.Age, p.Lifetime);
                    // The impact stream dies by its OWN signature: it HOLDS, then falls back and SHRINKS.
                    // The foam beside it fades for its whole life and the bubbles swell as they pop —
                    // three streams that die alike read as one stream, and telling them apart is most of
                    // what "the bow must not look like the stern" means to an eye.
                    float alpha = impact.Enabled
                        ? BowImpactMath.AlphaAt(life, in impact) * p.BirthStrength
                        : WakeParticleSystem.LifeFade(life, rcfg) * p.BirthStrength;
                    float sizeM = impact.Enabled
                        ? BowImpactMath.SizeOverLife(p.BaseSize, life, in impact)
                        : WakeParticleSystem.LifeSpread(p.BaseSize, life, rcfg);
                    float depth = DepthUnder(in lift, in ramp, p.Pos);
                    float ride = lift.LiftAt(p.Pos, depth);

                    // A thrown droplet ages too: bright at the stem, then the sea's blues as it falls back.
                    var col = WakeFoamAgeing.Shade(sprayColor, life, p.Seed, in ramp, in palette,
                                                   BodyUnder(in ramp, in palette, depth));
                    col.a = alpha;
                    DoryOarSplashEmitter.PlacePixelDot(sr, _dropletDots,
                        new Vector2(p.Pos.x, p.Pos.y + ride + _tideRise), sizeM, col);
                }
            }

            /// <summary>
            /// Draw the BUBBLES (owner ask 2026-08-27). Same pooled discipline as every other stream —
            /// hidden when dead, never destroyed, nothing allocated.
            ///
            /// <para>What is deliberately DIFFERENT from the foam loop, because these differences are the
            /// whole feature: each bubble reads the age ramp at its OWN scattered point (so a cluster shows
            /// several shades of the sea at once rather than one), holds its opacity and then POPS
            /// (<see cref="WakeBubbleSystem.AlphaAt"/>) instead of fading the whole way, and SWELLS as it
            /// bursts (<see cref="WakeBubbleSystem.SizeOverLife"/>). Everything the eye uses to tell one
            /// thing from another is per-bubble.</para>
            ///
            /// <para>Like every other wake element it rides the displaced sea at its own position
            /// (ADR 0023) through the shared <see cref="SeaLift"/> — never its own scale.</para>
            /// </summary>
            private void RenderBubbles(float time, in WakeBubbleConfig cfg, Color foamColor, in SeaLift lift,
                                       in WakeAgeRamp ramp, in SeaPaletteState palette)
            {
                var pool = _bubbleSys.Pool;
                for (int i = 0; i < pool.Length; i++)
                {
                    var sr = _bubbleRenderers[i];
                    ref readonly var b = ref pool[i];
                    if (!b.Alive)
                    {
                        if (sr.gameObject.activeSelf) sr.gameObject.SetActive(false);
                        continue;
                    }

                    float life = WakeBubbleSystem.Life01(b.Age, b.Lifetime);
                    float alpha = WakeBubbleSystem.AlphaAt(life, in cfg)
                                  * Mathf.Clamp01(cfg.Opacity) * b.Strength;
                    float sizeM = WakeBubbleSystem.SizeOverLife(b.BaseSize, life, in cfg);
                    float depth = DepthUnder(in lift, in ramp, b.Pos);
                    float ride = lift.LiftAt(b.Pos, depth);

                    var t = sr.transform;
                    t.position = new Vector3(b.Pos.x, b.Pos.y + ride + _tideRise, 0f);
                    // The film's native diameter is the divisor, so a bubble is always drawn at its own
                    // metres and never magnified past its texels.
                    float s = sizeM / BubbleNativeSize;
                    t.localScale = new Vector3(s, s, 1f);
                    var col = WakeFoamAgeing.Shade(foamColor, life, b.Seed, in ramp, in palette,
                                                   BodyUnder(in ramp, in palette, depth));
                    col.a = Mathf.Clamp01(alpha);
                    sr.color = col;
                    if (!sr.gameObject.activeSelf) sr.gameObject.SetActive(true);
                }
            }

            /// <summary>
            /// Draw one CREST stream — the emergent V arms, or the stern roll (same machinery, its own pool
            /// and its own drawn length). Two modes share this loop:
            ///
            /// <list type="bullet">
            /// <item><b>THE WAKE WAVE</b> (<c>wave.Enabled</c>, the owner's 2026-08-06 ask): each crest
            /// carries the AMPLITUDE of displaced water it was laid with. That amplitude collapses over its
            /// life (<see cref="WakeWaveMath.AmplitudeAt"/>), SIZES the crest across its short axis, and
            /// LIFTS it up-screen through the displaced sea's own shared exaggeration — so the wave stands
            /// out of the water instead of lying on it, and dies as a ripple rather than as a fading decal.
            /// The sprite carries a lit crest above the waterline and a darker hollow below in its RGB, so
            /// what reads is water displaced, not paint applied.</item>
            /// <item><b>The legacy flat crest LINES</b> (wave off): unchanged — the streak keeps its
            /// thin cross-width from <c>BaseSize</c> and sits flat on the plane. The A/B.</item>
            /// </list>
            ///
            /// <para>Arm crests all share ONE rendered length — the OVERLAP LAW: at least
            /// <c>ArmOverlapFactor</c> × the along-arm deposit spacing, so consecutive crests fuse into a
            /// continuous arm by construction (cause 2 of the dotted 2026-07-23 read). Constant for life:
            /// the alpha fade dissolves the arm; shrinking the crests re-opened the gaps.</para>
            /// </summary>
            private void RenderCrests(WakeParticleSystem system, SpriteRenderer[] renderers, float lengthMeters,
                                      float roughness, float time,
                                      in WakeLineConfig lineCfg, in WakeConfig arm, Color lineColor,
                                      in WakeTrailConfig trail, in WakeWaveConfig wave, Color waveColor,
                                      in SeaLift lift, in WakeAgeRamp ramp, in SeaPaletteState palette)
            {
                bool asWave = wave.Enabled;
                Color tint = asWave ? waveColor : lineColor;
                float opacity = asWave ? Mathf.Clamp01(wave.Opacity) : Mathf.Clamp01(lineCfg.LineOpacity);
                float exaggeration = lift.Exaggeration;

                var pool = system.Pool;
                for (int i = 0; i < pool.Length; i++)
                {
                    var sr = renderers[i];
                    ref readonly var p = ref pool[i];
                    if (!p.Alive)
                    {
                        if (sr.gameObject.activeSelf) sr.gameObject.SetActive(false);
                        continue;
                    }

                    float life = WakeParticleSystem.Life01(p.Age, p.Lifetime);
                    // Crests fade + advect + distort exactly like the foam (shared arm config), scaled by the
                    // BIRTH-BAKED onset (p.BirthStrength) — a crest laid at speed keeps its strength where it
                    // was laid instead of dimming with the boat's LIVE speed (the trail must survive the boat).
                    float alpha = WakeParticleSystem.LifeFade(life, arm) * opacity * p.BirthStrength;
                    Vector2 renderPos = WakeParticleSystem.RenderPosition(in p, time, roughness, arm);
                    float depth = DepthUnder(in lift, in ramp, p.Pos);
                    float ride = lift.LiftAt(p.Pos, depth);

                    // Orient along the BAKED direction (p.OrientDeg — the emergent V's analytic locus for an
                    // arm, across the track for the stern roll). World-locked, so it never drifts as the
                    // velocity decays into the current; orienting by live velocity was cause 1 of the
                    // "horizontal dashes" playtest read. The sprite's long axis is +X.
                    float lengthM = trail.Enabled
                        ? lengthMeters
                        : WakeLineGeometry.StreakLength(p.BirthStrength, life, in lineCfg);
                    if (trail.Enabled)
                        lengthM *= Mathf.Sqrt(p.BirthStrength) * Mathf.Lerp(1f, arm.SpreadFactor, life);
                    // PER-CREST VARIANCE (owner eyeball 2026-08-27): the crests were the one wake stream
                    // with no per-thing variation at all — same sprite, same angle, same length, every
                    // deposit. Off each crest's own birth seed, so a run of them reads as water standing
                    // up rather than a stamp repeating. Both knobs at 0 restore the shipped look exactly.
                    float orientDeg = p.OrientDeg;
                    if (asWave)
                    {
                        lengthM = WakeWaveMath.CrestLengthMeters(lengthM, p.Seed, in wave);
                        orientDeg = WakeWaveMath.CrestOrientDeg(orientDeg, p.Seed, in wave);
                    }

                    float crossM;
                    float standM;
                    float nativeCross;
                    if (asWave)
                    {
                        float amplitude = WakeWaveMath.AmplitudeAt(p.BirthAmplitude, life, in wave);
                        crossM = WakeWaveMath.CrestHeightMeters(amplitude, in wave);
                        standM = WakeWaveMath.ScreenLiftMeters(amplitude, exaggeration);
                        nativeCross = WaveNativeHeight;
                    }
                    else
                    {
                        crossM = Mathf.Max(0.001f, p.BaseSize * lineCfg.LineWidthScale);
                        standM = 0f;
                        nativeCross = LineNativeWidth;
                    }

                    var t = sr.transform;
                    // ride = the swell passing under the crest; standM = the crest's OWN displaced water.
                    t.position = new Vector3(renderPos.x, renderPos.y + ride + _tideRise + standM, 0f);
                    t.localRotation = Quaternion.Euler(0f, 0f, orientDeg);
                    t.localScale = new Vector3(lengthM / (asWave ? WaveNativeLength : LineNativeLength),
                                               crossM / nativeCross, 1f);
                    // Crests age like the foam does — through a DIFFERENT operator, because the wave
                    // sprite carries its own lit-crest/dark-hollow profile in its RGB. Shade() lerps
                    // toward one flat colour, which is right for a foam puff and flattens a crest back
                    // into the painted line the wave replaced — which is why #665 excluded the crests
                    // from the ramp, and why the owner's next look found them "baked statically … never
                    // manipulated". ShadeMultiply SCALES the sprite's own light and dark together, so
                    // the profile survives intact while the crest walks down the sea's blues.
                    Color body = BodyUnder(in ramp, in palette, depth);
                    var col = asWave
                        ? WakeFoamAgeing.ShadeMultiply(tint, life, p.Seed, wave.AgeStrength, in ramp, in palette, body)
                        : WakeFoamAgeing.Shade(tint, life, p.Seed, in ramp, in palette, body);
                    col.a = Mathf.Clamp01(alpha);
                    sr.color = col;
                    if (!sr.gameObject.activeSelf) sr.gameObject.SetActive(true);
                }
            }

            public void Dispose()
            {
                if (_root != null) Destroy(_root.gameObject);
                DoryOarSplashEmitter.FreeDotSprites(_dropletDots);
            }
        }
    }

    /// <summary>
    /// Every tunable of the wake CREST LINES (the divergent feather-wave crests — the "small waves you see"),
    /// in one struct so the added stream stays free of magic numbers (CLAUDE.md rule 6). It wraps a full
    /// <see cref="WakeConfig"/> (<see cref="ArmConfig"/>) which the crest streaks reuse for the SAME
    /// emit-on-the-Kelvin-arm / advect-with-the-current / fade / lifetime machinery as the foam bubbles — so
    /// there is no duplicated simulation — plus the streak-only knobs (length, width, opacity, speed onset).
    /// <see cref="BoatWakeEmitter"/> serializes an owner-editable instance. Defaults read a subtle feathered
    /// wake alongside the foam, not a busy one.
    /// </summary>
    [System.Serializable]
    public struct WakeLineConfig
    {
        [Header("Where the crest lines live (reuses the foam's V-arm machinery)")]
        [Tooltip("The arm/emit/advect/fade config the crest streaks reuse — the SAME WakeConfig the foam bubbles " +
                 "use, tuned for lines: NO stern fill (clean arms only), a wider/longer V so the crests read as " +
                 "the feather waves peeling off the hull, a modest shed-rate and a shorter lifetime than the foam.")]
        public WakeConfig ArmConfig;

        [Header("Streak look")]
        [Tooltip("Base length (m) of a crest streak at full speed and birth. Scaled down near the onset speed and " +
                 "as the streak ages (see LengthAtOnset / LengthAtDeath). Longer = a more obvious feathered wake.")]
        public float LineLength;
        [Tooltip("Streak length as a fraction of LineLength right at the speed onset (0..1). <1 means the crests " +
                 "start short as the boat just gets underway and grow to full length at speed.")]
        public float LengthAtOnset;
        [Tooltip("Streak length as a fraction of full at the END of a streak's life (0..1). <1 shortens the crest " +
                 "as it ages so it dwindles toward a foam-like remnant before it fades out.")]
        public float LengthAtDeath;
        [Tooltip("Multiplies the streak's cross-width relative to the reused ArmConfig.FoamSize. <1 keeps the " +
                 "crest a THIN line (the whole point — a wave crest, not a blob).")]
        public float LineWidthScale;
        [Tooltip("Overall crest-line opacity multiplier (0..1) ON TOP of ArmConfig's own fade — a master dimmer " +
                 "so the lines stay subtler than the white foam. 0 = lines off.")]
        public float LineOpacity;

        [Header("Speed onset (none at rest, clear underway)")]
        [Tooltip("Boat speed (m/s) at which the crest lines BEGIN to appear. Below this: no lines at all. Usually " +
                 "a touch above the foam's own SpeedThreshold so faint dawdling leaves only foam, not crests.")]
        public float SpeedOnset;
        [Tooltip("Speed range (m/s) over which the crest lines ramp from just-appearing to full strength/length. " +
                 "Wider = a gentler fade-in of the feathered wake as the boat speeds up.")]
        public float SpeedOnsetRange;

        /// <summary>The greybox default — a subtle feathered crest wake alongside the foam. The owner tunes from here.</summary>
        public static WakeLineConfig Default => new WakeLineConfig
        {
            // Reuse the foam's default as the base, then tune it for CLEAN, LONGER, LINE-only arms.
            ArmConfig = MakeArmConfig(),
            LineLength      = 1.1f,   // m — a clear feather-wave streak
            LengthAtOnset   = 0.45f,  // short as the boat just gets underway
            LengthAtDeath   = 0.35f,  // dwindles toward a remnant before it fades
            LineWidthScale  = 0.35f,  // keep it a THIN crest line, not a blob
            LineOpacity     = 0.55f,  // subtler than the white foam
            SpeedOnset      = 0.8f,   // a touch above the foam's 0.4 threshold
            SpeedOnsetRange = 2.0f,   // ramp to full over the next 2 m/s
        };

        /// <summary>
        /// The streak arm config: the foam's <see cref="WakeConfig.Default"/> retuned for crest LINES — a wider,
        /// longer, clean-armed V (no stern fill), a lighter shed-rate, a shorter life and no size-spread (a crest
        /// keeps its shape then fades rather than blooming like foam). Pure builder so the defaults live in code,
        /// not scattered magic numbers.
        /// </summary>
        private static WakeConfig MakeArmConfig()
        {
            WakeConfig c = WakeConfig.Default;
            c.ShedPerSpeed      = 4f;     // fewer, cleaner crests than the dense foam
            c.VHalfAngleDeg     = 20f;    // the Kelvin feather angle, a hair wider than the foam V
            c.ArmLength         = 4.0f;   // the crests reach a little farther astern than the foam arms
            c.SternFillFraction = 0f;     // LINES only — no turbulent centre churn (that's the foam's job)
            c.SternFillWidth    = 0f;
            c.WashSpeedScale    = 0.25f;  // a touch more along-arm flow so the streak orients cleanly down the arm
            c.Lifetime          = 1.6f;   // shorter than the foam — a crest passes, then it's gone
            c.StartAlpha        = 0.9f;   // bright at birth; LineOpacity + onset dim the final result
            c.FadePower         = 1.2f;
            c.SpreadFactor      = 1f;     // a crest keeps its width (no bloom) — length/fade carry the dissolve
            c.FoamSize          = 0.5f;   // the cross-width seed; LineWidthScale thins it to a line
            c.SizeJitter        = 0.2f;
            return c;
        }
    }
}
