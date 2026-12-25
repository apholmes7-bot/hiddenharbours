using System;
using UnityEngine;

namespace HiddenHarbours.Core
{
    /// <summary>
    /// How a wave breaks, decided by the <b>bathymetry</b> — the surf-similarity (Iribarren)
    /// classification, ADR 0040. The owner's words map onto these members one for one: a
    /// <see cref="Plunging"/> breaker is the one that throws a LIP and encloses a BARREL; a
    /// <see cref="Spilling"/> breaker just crumbles down its face into whitewater.
    ///
    /// <para><b>Ordered by steepness of the bed</b> (gentle → steep), so a simple <c>&gt;</c>/<c>&lt;</c>
    /// compares "how violently does it break here": <see cref="Spilling"/> &lt; <see cref="Plunging"/>
    /// &lt; <see cref="Collapsing"/> &lt; <see cref="Surging"/>. <see cref="None"/> sorts first and means
    /// "not breaking here at all" — deep water, dry ground, or a glass sea.</para>
    /// </summary>
    public enum BreakerClass
    {
        /// <summary>Not breaking: the water is too deep for this wave, the ground is dry, or the sea is
        /// glass. Glass calm is sacred (ADR 0018 §(1)) — a zero-amplitude field breaks nowhere.</summary>
        None = 0,

        /// <summary>Gentle bed (ξ₀ &lt; <see cref="BreakerSettings.SpillingLimit"/>): the crest crumbles
        /// forward down its own face over a long distance and turns steadily into whitewater. The
        /// common case on every sandy shoal — <b>whitewater</b> is what this one produces.</summary>
        Spilling = 1,

        /// <summary>Steep bed (<see cref="BreakerSettings.SpillingLimit"/> ≤ ξ₀ &lt;
        /// <see cref="BreakerSettings.PlungingLimit"/>): the crest outruns the base, the top edge is
        /// thrown forward as a <b>LIP</b>, and the curl encloses a hollow <b>BARREL</b> with the
        /// peeling <b>POCKET</b> beside it. The showpiece — and it appears only where the painted
        /// seabed earns it.</summary>
        Plunging = 2,

        /// <summary>Steeper still (<see cref="BreakerSettings.PlungingLimit"/> ≤ ξ₀ &lt;
        /// <see cref="BreakerSettings.CollapsingLimit"/>): the face collapses over the lower half with
        /// no proper curl — a short, violent, foam-poor break against a steep bank.</summary>
        Collapsing = 3,

        /// <summary>Near-vertical bed (ξ₀ ≥ <see cref="BreakerSettings.CollapsingLimit"/>): the wave
        /// surges up the face and back down almost without breaking. A quay wall or a rock ledge —
        /// almost no whitewater, which is why a harbour wall does not boil.</summary>
        Surging = 4,
    }

    /// <summary>
    /// Every constant of the BREAKING-WAVE model (ADR 0040), named and owner-tunable (rule 6):
    /// the breaker index γ, the width of the smooth break gate, the three Iribarren thresholds that
    /// separate spilling from plunging from surging, the bed-slope probe span, and the whitewater
    /// march + decay. Serialized on <c>GameConfig.Breakers</c> so the owner tunes the <b>asset</b>,
    /// not the code.
    ///
    /// <para><b>Why it lives in Core, beside <see cref="WaveFieldSettings"/> and
    /// <see cref="WaveFetchSettings"/>.</b> Three lanes consume it — Art draws the breakers, Boats
    /// takes the shove, World owns the seabed it reads — and a feature module may never reference
    /// another's concrete classes (rule 4). The tunables and the maths therefore land in Core, the
    /// same split <see cref="SeakeepingSettings"/> already uses.</para>
    ///
    /// <para><b>⚠️ These fields did not exist before 2026-08-27</b>, so any <c>GameConfig</c> asset
    /// serialized before then deserializes them as ZERO. A zeroed struct is <b>inert, not wrong</b>:
    /// <see cref="BreakerIndex"/> = 0 makes the depth-limited height 0 everywhere, so nothing breaks
    /// and nothing draws — the same "stale asset keeps today's sea" property
    /// <see cref="WaveFetchSettings"/> ships under. Every shape value is floored where zero would be
    /// degenerate, so dialling γ up on a stale asset cannot produce a nonsense surf.</para>
    /// </summary>
    [Serializable]
    public struct BreakerSettings
    {
        [Tooltip("The BREAKER INDEX γ. A wave breaks where its height H reaches γ × the water depth — " +
                 "the classic depth-limited criterion, and after breaking its height is held AT γ·d, " +
                 "which is why surf gets smaller as it runs up a beach.\n\n" +
                 "0.78 is the textbook solitary-wave value and the physical default. Lower = waves " +
                 "break further out in deeper water (a wider, tamer surf zone); higher = they carry " +
                 "further in and break harder in close.")]
        [Range(0f, 1.5f)] public float BreakerIndex;

        [Tooltip("Width of the smooth break gate, as a FRACTION of the criterion. A hard H ≥ γ·d test " +
                 "would make the whole surf line POP on and off as the tide crossed a bar — a " +
                 "discontinuity arriving on the tide's schedule. This is the band over which the gate " +
                 "opens instead. 0.15 = the last 15% before the criterion.")]
        [Range(0.01f, 0.9f)] public float BreakBandRatio;

        [Header("Breaker TYPE — the Iribarren (surf-similarity) thresholds, ξ₀ = tanβ / √(H₀/L₀)")]
        [Tooltip("Below this ξ₀ the break is SPILLING — it crumbles into whitewater over a long, " +
                 "gentle shoal. Battjes' standard value is 0.5.")]
        public float SpillingLimit;

        [Tooltip("Between SpillingLimit and this, the break is PLUNGING — the lip is thrown forward " +
                 "and the barrel curls. THIS IS THE SHOWPIECE BAND, and widening it puts barrels on " +
                 "shoals that have not earned them. Battjes' standard value is 3.3.")]
        public float PlungingLimit;

        [Tooltip("Between PlungingLimit and this, the break COLLAPSES against a steep bank; above it " +
                 "the wave SURGES up the face almost without breaking (a quay wall). Battjes' " +
                 "standard value is 5.0.")]
        public float CollapsingLimit;

        [Tooltip("Half-span (metres) of the central difference that measures the bed slope tanβ along " +
                 "the wave's travel. Wider = smoother, blind to a narrow ledge; narrower = it reads " +
                 "single painted texels and the breaker type flickers between neighbours. 2 m spans a " +
                 "few texels of the painted seabed.")]
        public float SlopeProbeMeters;

        [Header("Whitewater — the foam left after the break, advecting shoreward and decaying")]
        [Tooltip("Time constant τ (seconds) of the post-break energy decay, E = exp(−t/τ). This is a " +
                 "TIME, and the age it consumes is derived from DISTANCE past the break line ÷ the " +
                 "bore speed — never accumulated. Bigger = foam streaks further in before it dies.")]
        public float WhitewaterDecaySeconds;

        [Tooltip("Length of one step of the upwave march that measures how far past the break line a " +
                 "position is. Total reach is this × BreakerMath.MarchSteps (16), so 2 m reaches 32 m " +
                 "back — wider than any surf zone these shores carry. Longer steps see further for " +
                 "the same cost but stride over a narrow bar.")]
        public float WhitewaterStepMeters;

        [Header("The BORE — one crest at a time (ADR 0040 revision 3, the crashing washes)")]
        [Tooltip("How peaked the bore's pulse is along the wave period: 1 = a broad hump filling half the " +
                 "period, higher = a narrower front with a longer quiet between crests. Ships at the " +
                 "field's own crest sharpening (2.6) so a bore is as pinched as the crest that made it. " +
                 "⚠ 0 = NO PULSE — every phase reads 1 and the surf is the steady boil it was before the " +
                 "bore existed (a stale asset is inert, not wrong).")]
        [Range(0f, 8f)] public float BorePulseSharpness;

        [Tooltip("How much the SET decides a bore's size: 1 = a bore is born with the field's crest factor " +
                 "at the break line when its crest broke (the groups make sets of big and small bores), " +
                 "0 = every bore is born at full energy. Ships at 1.")]
        [Range(0f, 1f)] public float BoreSetStrength;

        [Tooltip("How far the bore's crest is turned to the shore before it runs in. A shoaling wave " +
                 "refracts until its crest lies along the depth contours, so in the swash every point of a " +
                 "beach is reached at the same moment and the wash runs up and drains back square to the " +
                 "shore. 1 = the bore's clock reads only the shore-normal travel (the march) and the time: " +
                 "nothing travels ALONG the shore. 0 = the offshore train's heading at the break line, which " +
                 "on a beach oblique to the swell sweeps the run-up along the shore at c / sin(angle).")]
        [Range(0f, 1f)] public float BoreRefraction;

        [Tooltip("A small STATIC phase offset (degrees) along the shore, so a refracted wash does not arrive " +
                 "on a ruler line. It does not move with time, so it can never travel. 0 = none.")]
        [Range(0f, 90f)] public float BorePhaseJitterDegrees;

        [Tooltip("The jitter's wavelength along the ground (metres). Long = the offset changes slowly, so " +
                 "neighbouring metres of beach are reached within a few hundredths of a second.")]
        public float BorePhaseJitterMeters;

        [Tooltip("Where the DRAWN wash reads the wind-fetch envelope: this many metres seaward of the pixel, " +
                 "along the shore normal (metres). A bore carries the energy it was born with; the beach it " +
                 "runs onto does not take it back. Read at the pixel, a near-alongshore wind put a thin lee " +
                 "strip on the sand wherever the fetch march clipped the beach, and the wash's edge notched " +
                 "along its ragged border. A real headland lee is wider than this and is kept. 0 = read at " +
                 "the pixel (the previous look).")]
        public float BoreFetchProbeMeters;

        [Tooltip("How wide the drawn wash's lee edge is (metres across the wind or swell). Land throws a " +
                 "hard shadow along the wind, so the envelope the wash reads jumped from open sea to dead lee " +
                 "on one straight line, and the wash stopped dead on it. The envelope is read at two points " +
                 "this far apart across the shadow and blended, so it ramps over this width. 0 = one read " +
                 "(the previous look).")]
        public float BoreLeeSoftenMeters;

        [Tooltip("Over what break depth the run-up takes the drawn edge (metres). The edge used to switch " +
                 "to the run-up as soon as the break depth passed 2 cm, which turned any lee ramp back into " +
                 "a step. The run-up's share now grows from 2 cm to this depth, so the wash fades out into " +
                 "a lee. At or below 0.02 = the previous switch.")]
        public float BoreEdgeFadeDepthMeters;

        [Tooltip("Where the bore keeps its own hard envelope read (largest step between the two lee reads, 0..1). " +
                 "The bore reads the probe's own envelope only where the two lee reads differ by more than this " +
                 "(a land shadow's line); in open water, where the fetch changes smoothly, it shares the wash's " +
                 "blended read and skips a third march. 0 = the hard read wherever the two differ at all.")]
        public float BoreHardReadStep;

        [Tooltip("The steady edge on flat beds (seabed slope, metres per metre). The beach swash puts each " +
                 "stretch of shore a little out of step with the next. On a near-flat bed a few centimetres " +
                 "of level are metres of ground, so places out of step drew the edge in nested rings " +
                 "(the marbling). The offset fades out below this slope, from a quarter " +
                 "of it to it, so on a flat the edge runs in and out as one line. 0 = off (the previous look).")]
        public float SwashSteadyEdgeSlope;

        [Tooltip("The wet film at the drawn edge (metres of level). The water thins from full to clear over " +
                 "this much depth just inside the drawn edge, so it ends on the sand as a thin film instead " +
                 "of a hard cut. Foam keeps its own cover. 0 = the hard cut (the previous look).")]
        public float EdgeWetFilmMeters;

        [Tooltip("Where the wash's white lip sits inside the wet film (share of the film, 0..1). The line " +
                 "used to be drawn at the drawn edge, where the film is already clear, so on a flat it sat on " +
                 "bare sand a metre or more past the water. At 0.5 it sits where the film is half water, at " +
                 "the visible edge. 0 = the drawn edge (the previous look).")]
        public float WashLipFilmShare;

        [Tooltip("The wash lip's resting age in the one foam sheet (0..1). Above 0 the line is drawn " +
                 "through the sea's one foam (its lace, age tear, threshold, bands and colour walk), so it " +
                 "breaks into gaps along its length like the rest of the foam. 0 with the backwash age " +
                 "also 0 = the solid line (the previous look).")]
        public float WashLipAgeFloor;

        [Tooltip("How much older the wash lip reads as the swash drains back (0..1, added to the resting " +
                 "age at the height of the backwash). The lip is fresh and whole as the wash runs up and " +
                 "tears and fades as it draws back. 0 = no swash fade.")]
        public float WashLipBackwashAge;

        [Tooltip("How much the wash lip's width varies along its length with the one foam's lace " +
                 "(share, 0..1: the width runs from 1 - this to 1 + this times the line width). " +
                 "0 = an even width (the previous look).")]
        public float WashLipWidthVary;

        [Tooltip("How much younger the wash lip reads over full water on a shore no bore runs up (0..1 of its " +
                 "age). Where the shore rises steeply the lip's width reaches past the wet film onto full water, " +
                 "and an aged lip takes that water's colour, so at the St Peters bar head it was all but gone. " +
                 "Scaled by how far past the film the lip lies and by the share of the edge no bore holds, so a " +
                 "flat beach and a bore's run-up keep their age. 0 = the lip's age as set above.")]
        public float WashLipStillFresh;

        [Header("Run-up — how far the wash reaches up the beach (metres of LEVEL, Hunt 1959)")]
        [Tooltip("Hunt's law: run-up R = coefficient × ξ × H — the vertical reach of the wash above still " +
                 "water for a bore of standing height H on a bed of surf similarity ξ. 1.0 is Hunt's " +
                 "published slope. 0 = no run-up beyond the cosmetic swash (inert).")]
        [Range(0f, 3f)] public float RunUpCoefficient;

        [Tooltip("Ceiling on the run-up, metres of LEVEL. The drawn wet edge may never move the gameplay " +
                 "waterline; the shipped swash caps its own excursion at 0.35 m (_SwashMaxEdgeShift, the " +
                 "SEE≠FEEL ratification, hard ceiling 1 m) and the bore's reach shares that ceiling.")]
        [Range(0f, 1f)] public float RunUpCapMeters;

        /// <summary>
        /// The reference tuning: <b>the textbook physics</b>. γ = 0.78 (the solitary-wave breaker
        /// index), Battjes' 1974 surf-similarity thresholds unchanged at 0.5 / 3.3 / 5.0, a 2 m slope
        /// probe matched to the painted seabed's texel scale, and a whitewater decay of 3.5 s over a
        /// 32 m march — foam that streaks a boat-length or two in before it dies.
        ///
        /// <para>These are <b>measured constants of the sea</b>, not art direction. The owner's dials
        /// for how the surf reads are in the consumer PRs (what it draws, how hard it shoves); these
        /// decide only <em>where</em> and <em>what kind</em>, and the bathymetry does that.</para>
        /// </summary>
        public static BreakerSettings Default => new BreakerSettings
        {
            BreakerIndex = 0.78f,
            BreakBandRatio = 0.15f,
            SpillingLimit = 0.5f,
            PlungingLimit = 3.3f,
            CollapsingLimit = 5f,
            SlopeProbeMeters = 2f,
            WhitewaterDecaySeconds = 3.5f,
            WhitewaterStepMeters = 2f,
            BorePulseSharpness = 2.6f,
            BoreSetStrength = 1f,
            BoreRefraction = 1f,
            BorePhaseJitterDegrees = 12f,
            BorePhaseJitterMeters = 64f,
            BoreFetchProbeMeters = 3f,
            BoreLeeSoftenMeters = 6f,
            BoreEdgeFadeDepthMeters = 0.08f,
            BoreHardReadStep = 0.1f,
            SwashSteadyEdgeSlope = 0.12f,
            EdgeWetFilmMeters = 0.03f,
            WashLipFilmShare = 0.5f,
            WashLipAgeFloor = 0.4f,
            WashLipBackwashAge = 0.5f,
            WashLipWidthVary = 0.75f,
            WashLipStillFresh = 0.25f,
            RunUpCoefficient = 1f,
            RunUpCapMeters = 0.35f,
        };
    }

    /// <summary>
    /// What one wave train is doing at one position — the whole shoaling/breaking state, read in a
    /// single call. Everything here is a pure function of (train, position, water level, seabed,
    /// settings); nothing is stored and nothing is saved (rule 5).
    /// </summary>
    public readonly struct BreakerSample
    {
        /// <summary>Water depth (metres) — <c>waterLevel − seabed</c>, the same single number
        /// <see cref="TidalExposure.WaterDepth"/> gives walkability and boat-cross. <b>≤ 0 is dry.</b>
        /// This is the term the TIDE moves, and moving it is what walks the breaker line in and out
        /// over the day.</summary>
        public readonly float DepthMeters;

        /// <summary>The SHOALED wavelength (metres) — shorter than the train's deep-water λ, because a
        /// wave entering shallow water slows while its period is conserved.</summary>
        public readonly float LocalWavelength;

        /// <summary>The SHOALED phase speed (m/s) — <c>c = c₀·(L/L₀)</c>, tending to the shallow-water
        /// limit <c>√(g·d)</c>. Slower in the shallows: that is what makes a train bend toward the
        /// beach and pile up.</summary>
        public readonly float Celerity;

        /// <summary>Green's-law shoaling coefficient <c>Ks</c> — the factor the deep-water height is
        /// multiplied by here. 1 in deep water, growing as <c>d^(−1/4)</c> in the shallows because the
        /// energy flux has nowhere to go but up.</summary>
        public readonly float ShoalingCoefficient;

        /// <summary>The wave height (crest to trough, metres) actually standing here: the shoaled
        /// height, then <b>depth-limited to γ·d</b> once it breaks. Surf shrinks as it runs up the
        /// beach for this reason and no other.</summary>
        public readonly float WaveHeight;

        /// <summary>The unlimited shoaled height (metres) before the depth limit — what the wave
        /// <em>would</em> stand at if it did not break. The ratio of this to <c>γ·d</c> is the break
        /// criterion itself.</summary>
        public readonly float ShoaledHeight;

        /// <summary>0..1: <b>is it breaking here?</b> A smooth gate, not a cutoff — 0 well outside the
        /// surf zone, 1 at and past the criterion. Smooth on purpose: a hard test would pop the whole
        /// surf line on and off as the tide crossed a bar.</summary>
        public readonly float Breaking01;

        /// <summary>Bed slope <c>tanβ</c> along the direction of travel, clamped ≥ 0 (a wave running
        /// into deeper water is climbing nothing). Read from the painted seabed — this is the term
        /// that decides the breaker TYPE.</summary>
        public readonly float BedSlope;

        /// <summary>The Iribarren / surf-similarity number ξ₀ = <c>tanβ / √(H₀/L₀)</c>. Steep bed and
        /// long swell push it up (plunging); gentle bed and short chop pull it down (spilling).</summary>
        public readonly float Iribarren;

        /// <summary>Which kind of breaker the bathymetry has earned here. <see cref="BreakerClass.None"/>
        /// wherever <see cref="Breaking01"/> is 0.</summary>
        public readonly BreakerClass Class;

        public BreakerSample(float depthMeters, float localWavelength, float celerity,
                             float shoalingCoefficient, float waveHeight, float shoaledHeight,
                             float breaking01, float bedSlope, float iribarren, BreakerClass breakerClass)
        {
            DepthMeters = depthMeters;
            LocalWavelength = localWavelength;
            Celerity = celerity;
            ShoalingCoefficient = shoalingCoefficient;
            WaveHeight = waveHeight;
            ShoaledHeight = shoaledHeight;
            Breaking01 = breaking01;
            BedSlope = bedSlope;
            Iribarren = iribarren;
            Class = breakerClass;
        }

        /// <summary>Deep, dry or glass — nothing breaking. Equivalent to <c>default</c>.</summary>
        public static readonly BreakerSample NotBreaking = default;
    }

    /// <summary>
    /// <b>ADR 0040 — waves that BREAK, from the wave field × the painted depth × the tide.</b> The
    /// pure, deterministic, headless-testable model behind the owner's four words: the <b>LIP</b>
    /// thrown forward, the <b>BARREL</b> it encloses, the <b>POCKET</b> peeling beside it, and the
    /// <b>WHITEWATER</b> left behind. Owner, 2026-08-27: <i>"our waves are missing something. i want
    /// them to be even more physics based."</i>
    ///
    /// <para><b>Nothing here is invented.</b> Every input is already owned and already deterministic
    /// from <c>(worldSeed, gameTime)</c> — the wave field (<see cref="WaveMath"/>, ADR 0018), the
    /// painted seabed (<see cref="ITidalTerrain"/>, ADR 0014) and the tide
    /// (<c>IEnvironmentService.WaterLevelAt</c>, ADR 0009). Breaking is what those three <em>already
    /// imply</em>; this class only reads it out. There is no new authored data, no saved state and no
    /// RNG (rule 5).</para>
    ///
    /// <para><b>The four steps, and where each one's physics comes from.</b></para>
    /// <list type="number">
    /// <item><description><b>Shoaling</b> (<see cref="ShoaledWavelength"/>,
    /// <see cref="ShoalingCoefficient"/>): the train's PERIOD is conserved as it crosses onto a shoal,
    /// so as depth falls the wavelength shortens, the celerity drops toward <c>√(g·d)</c>, and the
    /// height GROWS because the energy flux has nowhere else to go — Green's law. The local wavelength
    /// comes from Fenton &amp; McKee's closed form so the twin never has to iterate a dispersion
    /// solve.</description></item>
    /// <item><description><b>Breaking</b> (<see cref="Breaking01"/>): a wave breaks where its height
    /// reaches <c>γ·d</c>, γ ≈ 0.78. <b>Depth is <c>waterLevel − seabed</c>, so the whole criterion
    /// MOVES WITH THE TIDE for free</b> — the bar that boils at half-ebb sleeps at high water, and
    /// nothing had to be wired to make that happen (P1 made visible, P5 made honest).</description></item>
    /// <item><description><b>Type</b> (<see cref="Iribarren"/>, <see cref="ClassFor"/>): the surf
    /// similarity parameter off the painted bed's SLOPE decides spilling vs plunging vs surging.
    /// <b>Barrels appear only where the bathymetry earns them.</b> Nobody paints a barrel in; the
    /// seabed either produces one or it does not.</description></item>
    /// <item><description><b>Whitewater</b> (<see cref="MetersSinceBreak"/>,
    /// <see cref="WhitewaterEnergy01"/>): post-break energy advecting shoreward and
    /// decaying.</description></item>
    /// </list>
    ///
    /// <para><b>⚠️⚠️ The whitewater age is DERIVED FROM GEOMETRY, never accumulated.</b> This is the
    /// one place ADR 0040 could have repeated the round-1/round-2 wake defect twice over. An age read
    /// out of a buffer that accumulates, saturates and is then posterized is not an age — the signal
    /// dies in the pipeline that consumes it, and the foam stays white forever. So the age here is
    /// <c>distance past the break line ÷ bore speed</c>: <see cref="MetersSinceBreak"/> marches the
    /// geometry and is <b>linear in position with no clamp before the exponential</b>, and the
    /// exponential itself has no plateau. Equally: <see cref="Breaking01"/> is a <b>GATE</b> (1 where
    /// the sea is breaking, 0 elsewhere) and is never used as a scale on the age — a clock scaled by
    /// intensity is the same error one level down, and it is what made a dory's brand-new churn born
    /// half-aged. <c>BreakerWhitewaterAgeMeasurementTests</c> holds this as a MEASUREMENT, not an
    /// argument.</para>
    ///
    /// <para><b>⚠️ Any phase used past the break is the field's PUBLISHED phase.</b> Nothing here
    /// reconstructs a phase from a sampled surface — <c>atan2(height, slope·d/k)</c> is exact for one
    /// pure sine and is not a phase at all when fed the real four-train sharpened field (it reverses
    /// on 1.7% of frames). Consumers that need a phase past the break read
    /// <see cref="WaveMath.TrainPhaseDegrees"/> forward off the train, and take the train from
    /// <see cref="SharedWaveField"/> — a stateful smoother can only be relied on to agree with
    /// itself.</para>
    ///
    /// <para><b>What this class does NOT touch.</b> <see cref="WaveMath"/> and
    /// <c>WaveFieldAnimator</c> are load-bearing and unchanged — the living wake reads their published
    /// phase and their contracts are frozen. Breaking is a <b>read</b> layered over the field, exactly
    /// as <see cref="WaveFetch"/> is: it consumes trains, it never rewrites them. The walkability
    /// waterline (<see cref="TidalExposure"/>) is likewise untouched; surf rides ON the tide level and
    /// never moves it.</para>
    ///
    /// <para><b>The HLSL twin contract (PR 2).</b> Where a quantity is evaluated per-pixel the shader
    /// carries a line-for-line transcription and <b>this side stays the pinned reference</b> — change
    /// one, change both in the same PR, the <see cref="WaveMath"/>/<see cref="WaveFetch"/> discipline.
    /// Parity is by visual epsilon and ULP, never bit equality: two transcriptions of one formula
    /// cannot be made bit-identical. <see cref="MarchSteps"/> is the fixed <c>[unroll]</c> bound its
    /// counterpart must match.</para>
    /// </summary>
    public static class BreakerMath
    {
        /// <summary>
        /// The whitewater march's <b>FIXED</b> iteration count — the shader's <c>[unroll]</c> bound,
        /// the same constraint <see cref="WaveFetch.MarchSteps"/> ships under (an <c>[unroll]</c> over
        /// a RUNTIME bound is one of the known magenta traps). The reach back upwave is tuned through
        /// <see cref="BreakerSettings.WhitewaterStepMeters"/>, never by marching a variable number of
        /// steps.
        /// </summary>
        public const int MarchSteps = 16;

        /// <summary>Guard floor on water depth (metres) used inside the shoaling maths so a position
        /// at the very waterline cannot divide by zero or send Green's law to infinity. It bounds the
        /// intermediate only — the visible height is still depth-limited to <c>γ·d</c>, which goes to
        /// zero at the water's edge as it should. A guard, not a tunable.</summary>
        public const float MinDepthMeters = 0.02f;

        /// <summary>Above this value of <c>2·k·d</c> the water is deep for this wave and the
        /// group-velocity ratio is exactly its deep-water limit ½. Guards the <c>sinh</c> overflow that
        /// would otherwise take out a long swell in deep water (<c>sinh(2kd)</c> passes float range
        /// near 89). A guard, not a tunable.</summary>
        public const float DeepWaterKd2 = 20f;

        /// <summary>Floor on the deep-water steepness <c>H₀/L₀</c> under the Iribarren square root, so
        /// a silent (zero-amplitude) train gives a defined ξ rather than a division by zero. A glass
        /// sea is reported as <see cref="BreakerClass.None"/> by the gate above it, not by this floor.
        /// A guard, not a tunable.</summary>
        public const float MinSteepness = 1e-6f;

        /// <summary>Floor on the whitewater march step (metres) so a zeroed/stale settings struct
        /// cannot collapse the march onto a single point. A guard, not a tunable.</summary>
        public const float MinStepMeters = 0.05f;

        /// <summary>Floor on the whitewater decay time constant (seconds). A guard, not a tunable.</summary>
        public const float MinDecaySeconds = 1e-3f;

        /// <summary>Hunt's run-up law <c>R = ξ·H</c> was measured up to ξ ≈ 2.3; past it the run-up
        /// saturates rather than growing without bound, so the surf-similarity number is clamped here
        /// before it multiplies the height. A guard on the law's own range, not a tunable.</summary>
        public const float HuntIribarrenLimit = 2.3f;

        /// <summary>Standard gravity, used ONLY where the march's seconds are discarded
        /// (<see cref="MetersSinceBreakAlong"/>) or a caller has no field to take it from. Every live
        /// consumer passes the field's own <c>GameServices.WaveField.Gravity</c>; this is not a second
        /// source of the number, it is the inert default the steady-state paths were written against.</summary>
        public const float StandardGravity = 9.81f;

        // ---- shoaling: the wave feels the bottom -------------------------------------------------

        /// <summary>
        /// The SHOALED wavelength (metres) in depth <paramref name="depthMeters"/> for a train whose
        /// deep-water wavelength is <paramref name="deepWavelength"/> — <b>Fenton &amp; McKee (1990)</b>:
        /// <c>L = L₀ · tanh((k₀·d)^(3/4))^(2/3)</c>, with <c>k₀ = 2π/L₀</c>.
        ///
        /// <para><b>Why this form.</b> The exact relation <c>ω² = g·k·tanh(k·d)</c> at conserved period
        /// has no closed-form solution for k, and a Newton iteration is exactly the thing an HLSL twin
        /// must not carry. Fenton &amp; McKee is the standard explicit approximation, within ~1.7%
        /// everywhere, monotone, and it is <b>exact in both limits that matter</b>: <c>L → L₀</c> in
        /// deep water, and <c>L → √(2π·L₀·d)</c> — i.e. <c>c → √(g·d)</c> — in the shallows.</para>
        /// </summary>
        public static float ShoaledWavelength(float deepWavelength, float depthMeters)
        {
            float l0 = Mathf.Max(WaveTrain.MinWavelengthMeters, deepWavelength);
            float d = Mathf.Max(MinDepthMeters, depthMeters);
            float k0d = (2f * Mathf.PI / l0) * d;
            float t = (float)Math.Tanh(Math.Pow(k0d, 0.75));
            return l0 * Mathf.Pow(t, 2f / 3f);
        }

        /// <summary>
        /// The ratio of group speed to phase speed, <c>n = ½·(1 + 2kd/sinh(2kd))</c> — ½ in deep water,
        /// 1 in the shallows where the whole wave travels at the celerity. The term that turns energy
        /// conservation into Green's law.
        /// </summary>
        public static float GroupSpeedRatio(float localWavelength, float depthMeters)
        {
            float l = Mathf.Max(WaveTrain.MinWavelengthMeters, localWavelength);
            float d = Mathf.Max(MinDepthMeters, depthMeters);
            float kd2 = 2f * (2f * Mathf.PI / l) * d;
            if (kd2 >= DeepWaterKd2) return 0.5f;              // sinh guard — deep water for this wave
            float sinh = (float)Math.Sinh(kd2);
            if (sinh <= 1e-12f) return 1f;                     // kd → 0: the shallow-water limit
            return 0.5f * (1f + kd2 / sinh);
        }

        /// <summary>
        /// <b>GREEN'S LAW</b> — the factor the deep-water height is multiplied by at this depth:
        /// <c>Ks = √(cg₀ / cg)</c>, energy flux conserved. Exactly 1 in deep water (so the open sea is
        /// untouched, the property that keeps the shipped field's tuning valid); growing as
        /// <c>d^(−1/4)</c> in the shallows, which is why a swell that is knee-high offshore stands
        /// head-high on the bar.
        /// </summary>
        /// <param name="deepCelerity">The train's deep-water phase speed c₀ —
        /// <see cref="WaveTrain.PhaseSpeed"/>, already the dispersion relation. Never re-derived here:
        /// that formula lives in exactly one place (<see cref="WaveTrain"/>'s constructor).</param>
        /// <param name="localWavelength">The shoaled wavelength from <see cref="ShoaledWavelength"/>.</param>
        /// <param name="deepWavelength">The train's deep-water wavelength L₀.</param>
        /// <param name="depthMeters">Water depth here (metres).</param>
        public static float ShoalingCoefficient(float deepCelerity, float deepWavelength,
                                                float localWavelength, float depthMeters)
        {
            float l0 = Mathf.Max(WaveTrain.MinWavelengthMeters, deepWavelength);
            float l = Mathf.Max(WaveTrain.MinWavelengthMeters, localWavelength);
            float c0 = Mathf.Max(1e-6f, deepCelerity);

            float c = c0 * (l / l0);                            // period conserved ⇒ c scales with L
            float cg = GroupSpeedRatio(l, depthMeters) * c;
            if (cg <= 1e-9f) return 1f;
            return Mathf.Sqrt((c0 * 0.5f) / cg);                // cg₀ = c₀/2 in deep water
        }

        /// <summary>The SHOALED phase speed (m/s): <c>c = c₀·(L/L₀)</c>. Tends to <c>√(g·d)</c> in the
        /// shallows by construction of <see cref="ShoaledWavelength"/> — the celerity the bore travels
        /// at once the wave has broken.</summary>
        public static float ShoaledCelerity(float deepCelerity, float deepWavelength, float localWavelength)
        {
            float l0 = Mathf.Max(WaveTrain.MinWavelengthMeters, deepWavelength);
            float l = Mathf.Max(WaveTrain.MinWavelengthMeters, localWavelength);
            return Mathf.Max(0f, deepCelerity) * (l / l0);
        }

        // ---- the break criterion: where the sea gives out -----------------------------------------

        /// <summary>
        /// <b>THE CRITERION.</b> How far a wave of height <paramref name="shoaledHeight"/> has got
        /// toward breaking in depth <paramref name="depthMeters"/>: the ratio <c>H / (γ·d)</c>. 1 is
        /// the break itself; below 1 the wave is still standing; above 1 it has broken and is running
        /// as a bore.
        ///
        /// <para><b>Depth is the tide's term</b> (<c>waterLevel − seabed</c>), which is the whole
        /// reason the surf line walks in and out over the day without anything animating it.</para>
        /// </summary>
        public static float BreakRatio(float shoaledHeight, float depthMeters, float breakerIndex)
        {
            if (depthMeters <= 0f) return 0f;                   // dry ground breaks nothing
            float limit = Mathf.Max(0f, breakerIndex) * depthMeters;
            if (limit <= 1e-9f) return 0f;                      // γ = 0 (a stale asset) is inert
            return Mathf.Max(0f, shoaledHeight) / limit;
        }

        /// <summary>
        /// The smooth break GATE, 0..1 — 0 well outside the surf zone, 1 at and past the criterion.
        ///
        /// <para><b>Smooth, not a cutoff, and that is a physics decision not a polish one.</b> A hard
        /// <c>H ≥ γ·d</c> test would make the entire surf line appear and vanish as the tide crossed a
        /// bar: a discontinuity in the water the hull rides, arriving on the tide's schedule. The gate
        /// opens over <see cref="BreakerSettings.BreakBandRatio"/> of the criterion instead — the same
        /// reasoning that made <see cref="WaveFetch"/>'s shore gate a smoothstep.</para>
        ///
        /// <para><b>⚠️ This is a GATE, never a scale on an age.</b> It saturates at 1, which is correct
        /// for "is it breaking" and fatal for "how long ago did it break". See the class note.</para>
        /// </summary>
        public static float Breaking01(float shoaledHeight, float depthMeters, in BreakerSettings settings)
        {
            if (depthMeters <= 0f) return 0f;
            float ratio = BreakRatio(shoaledHeight, depthMeters, settings.BreakerIndex);
            float band = Mathf.Clamp(settings.BreakBandRatio, 0.01f, 0.9f);
            return WaveFetch.SmoothstepEdge(1f - band, 1f, ratio);
        }

        /// <summary>
        /// The height that actually stands here: the shoaled height <b>depth-limited to γ·d</b>. A
        /// broken wave cannot be taller than the water it is running over — which is exactly why surf
        /// gets smaller as it runs up a beach, and why a big day and a small day look alike in the last
        /// few metres.
        /// </summary>
        public static float DepthLimitedHeight(float shoaledHeight, float depthMeters, float breakerIndex)
        {
            if (depthMeters <= 0f) return 0f;
            float limit = Mathf.Max(0f, breakerIndex) * depthMeters;
            return Mathf.Min(Mathf.Max(0f, shoaledHeight), limit);
        }

        // ---- breaker TYPE: the bathymetry decides -------------------------------------------------

        /// <summary>
        /// The bed slope <c>tanβ</c> along the wave's direction of travel, by central difference over
        /// ±<paramref name="probeMeters"/> on the painted seabed. Positive when the bed rises ahead of
        /// the wave (shoaling); <b>clamped to ≥ 0</b>, because a wave running out into deeper water is
        /// climbing nothing and has no surf-similarity to speak of.
        ///
        /// <para>Sampled on the world PPU grid (<see cref="WaveFetch.Pixelize"/>) for the same reason
        /// the fetch march is: a slope read on unquantized coordinates would crawl under camera
        /// translation, and the drawn breaker line would part company with the felt one. A null
        /// terrain means open water — no bed, no slope, slope 0.</para>
        /// </summary>
        public static float BedSlopeAlong(Vector2 worldPos, Vector2 travelDirection, float probeMeters,
                                          ITidalTerrain terrain)
        {
            if (terrain == null) return 0f;

            float span = Mathf.Max(0.01f, probeMeters);
            Vector2 d = travelDirection;
            float sqrMagnitude = d.x * d.x + d.y * d.y;
            if (sqrMagnitude < 1e-12f) return 0f;
            float inv = 1f / Mathf.Sqrt(sqrMagnitude);
            d = new Vector2(d.x * inv, d.y * inv);

            Vector2 ahead = WaveFetch.Pixelize(new Vector2(worldPos.x + d.x * span, worldPos.y + d.y * span));
            Vector2 astern = WaveFetch.Pixelize(new Vector2(worldPos.x - d.x * span, worldPos.y - d.y * span));

            float rise = terrain.ElevationAt(ahead) - terrain.ElevationAt(astern);
            return Mathf.Max(0f, rise / (2f * span));
        }

        /// <summary>
        /// The <b>Iribarren number</b> (surf-similarity parameter) ξ₀ = <c>tanβ / √(H₀/L₀)</c> — the
        /// single dimensionless number that decides what KIND of breaker a place makes. Steep bed and
        /// long swell push it up toward a plunging barrel; a gentle shoal under short chop pulls it
        /// down to a spilling crumble.
        /// </summary>
        /// <param name="bedSlope">tanβ from <see cref="BedSlopeAlong"/>.</param>
        /// <param name="deepHeight">Deep-water wave height H₀ (metres) — <b>twice</b> the train's
        /// amplitude, through the fetch envelope if one is in play.</param>
        /// <param name="deepWavelength">Deep-water wavelength L₀ (metres).</param>
        public static float Iribarren(float bedSlope, float deepHeight, float deepWavelength)
        {
            float l0 = Mathf.Max(WaveTrain.MinWavelengthMeters, deepWavelength);
            float steepness = Mathf.Max(MinSteepness, Mathf.Max(0f, deepHeight) / l0);
            return Mathf.Max(0f, bedSlope) / Mathf.Sqrt(steepness);
        }

        /// <summary>
        /// Battjes' classification of ξ₀ into the four breaker types — the table that turns a number
        /// into the owner's vocabulary. <see cref="BreakerClass.None"/> is <b>not</b> produced here;
        /// "is it breaking at all" is <see cref="Breaking01"/>'s question, and
        /// <see cref="SampleAt"/> composes the two.
        /// </summary>
        public static BreakerClass ClassFor(float iribarren, in BreakerSettings settings)
        {
            float spilling = Mathf.Max(0f, settings.SpillingLimit);
            float plunging = Mathf.Max(spilling, settings.PlungingLimit);
            float collapsing = Mathf.Max(plunging, settings.CollapsingLimit);

            if (iribarren < spilling) return BreakerClass.Spilling;
            if (iribarren < plunging) return BreakerClass.Plunging;
            if (iribarren < collapsing) return BreakerClass.Collapsing;
            return BreakerClass.Surging;
        }

        // ---- whitewater: what the break leaves behind ---------------------------------------------

        /// <summary>
        /// <b>How far past the break line this position is</b>, in metres of contiguous breaking water
        /// upwave — the geometric quantity the whitewater age is derived FROM.
        ///
        /// <para>March back against the train's travel in <see cref="MarchSteps"/> FIXED steps and
        /// accumulate a RUNNING PRODUCT of the break gate, exactly the shape
        /// <see cref="WaveFetch.Fetch01"/>'s land shadow uses: the moment the march steps out of
        /// breaking water the product collapses and nothing beyond it counts. So this measures the age
        /// of <em>this</em> bore, not the total surf crossed — foam from an outer bar that has already
        /// died in a lagoon does not make the shorebreak look older than it is. Branch-free, which is
        /// what lets the twin keep a fixed <c>[unroll]</c> with no early exit.</para>
        ///
        /// <para><b>⚠️⚠️ Linear in position, with no clamp, no threshold and no posterize before the
        /// decay consumes it.</b> That is the whole design: an age derived through a saturating,
        /// thresholded, quantized chain is not an age at all — measured, not argued, in
        /// <c>BreakerWhitewaterAgeMeasurementTests</c>.</para>
        ///
        /// <para><b>The cap is real and stated.</b> The march reaches
        /// <see cref="MarchSteps"/> × <see cref="BreakerSettings.WhitewaterStepMeters"/> (32 m at the
        /// default tuning) and saturates there. At the default 3.5 s decay a bore has lost over 99% of
        /// its energy long before 32 m, so the cap is not reachable in a visible quantity — but it is a
        /// cap, and a surf zone wider than the reach would read as uniformly old at its inshore end.</para>
        /// </summary>
        public static float MetersSinceBreak(Vector2 worldPos, in WaveTrain train, float waterLevelMeters,
                                             ITidalTerrain terrain, float fetchEnvelope01,
                                             in BreakerSettings settings)
        {
            if (terrain == null) return 0f;                     // no seabed ⇒ nothing shoals, nothing breaks
            if (train.Amplitude <= 0f) return 0f;               // glass is sacred

            float step = Mathf.Max(MinStepMeters, settings.WhitewaterStepMeters);
            Vector2 back = new Vector2(-train.Direction.x, -train.Direction.y);

            float contiguous = 1f;
            float age = 0f;
            for (int i = 1; i <= MarchSteps; i++)                // FIXED bound — the HLSL [unroll] contract
            {
                Vector2 p = WaveFetch.Pixelize(new Vector2(worldPos.x + back.x * (step * i),
                                                           worldPos.y + back.y * (step * i)));
                float depth = waterLevelMeters - terrain.ElevationAt(p);
                float shoaled = ShoaledHeightAt(in train, depth, fetchEnvelope01);
                contiguous *= Breaking01(shoaled, depth, in settings);
                age += contiguous;                              // still inside the same bore
            }

            return step * age;
        }

        /// <summary>
        /// The whitewater's remaining energy, 0..1 — <c>exp(−t/τ)</c>, where the age
        /// <c>t = metersSinceBreak / boreSpeed</c> and the bore travels at the shallow-water celerity
        /// <c>√(g·d)</c>. 1 in the boil right at the break, decaying smoothly shoreward with no
        /// plateau anywhere in the range.
        ///
        /// <para>The <b>distance</b> is geometry and the <b>speed</b> is physics, so the age is a
        /// genuine time and a retune of the decay moves the whole streak instead of choosing which flat
        /// shade it draws in.</para>
        /// </summary>
        public static float WhitewaterEnergy01(float metersSinceBreak, float depthMeters, float gravity,
                                               in BreakerSettings settings)
        {
            float d = Mathf.Max(MinDepthMeters, depthMeters);
            float boreSpeed = Mathf.Sqrt(Mathf.Max(0f, gravity) * d);
            if (boreSpeed <= 1e-6f) return 0f;

            float tau = Mathf.Max(MinDecaySeconds, settings.WhitewaterDecaySeconds);
            float age = Mathf.Max(0f, metersSinceBreak) / boreSpeed;
            return Mathf.Exp(-age / tau);
        }

        // ---- the whole model at a position ---------------------------------------------------------

        /// <summary>
        /// The shoaled deep-water height of one train at a depth: <c>H = 2·A·envelope·Ks</c>. Split out
        /// because the whitewater march needs it at every step without paying for a slope probe.
        /// </summary>
        public static float ShoaledHeightAt(in WaveTrain train, float depthMeters, float fetchEnvelope01)
        {
            if (depthMeters <= 0f) return 0f;
            float deepHeight = 2f * train.Amplitude * Mathf.Clamp01(fetchEnvelope01);
            if (deepHeight <= 0f) return 0f;

            float local = ShoaledWavelength(train.Wavelength, depthMeters);
            float ks = ShoalingCoefficient(train.PhaseSpeed, train.Wavelength, local, depthMeters);
            return deepHeight * ks;
        }

        /// <summary>
        /// <b>THE MODEL AT A POSITION</b> — shoal, break, classify, in one call. This is the entry
        /// point the consumers use; the pieces are split out above so each half can be pinned on its
        /// own (the <see cref="WaveFetch"/> discipline).
        ///
        /// <para>Costs <b>three</b> terrain samples: one for the depth here, two for the slope probe.
        /// The whitewater march (<see cref="MetersSinceBreak"/>) is a separate call so a consumer that
        /// only wants "is it breaking" never pays the 16 extra samples.</para>
        ///
        /// <para><b>Dry ground and glass both return <see cref="BreakerSample.NotBreaking"/></b> — a
        /// zero-amplitude field breaks nowhere, which is glass calm staying sacred (ADR 0018 §(1)).
        /// A null <paramref name="terrain"/> means open water everywhere: no bed, nothing to shoal on,
        /// nothing breaks — the same "everywhere deep" fallback <see cref="WaveFetch"/> takes.</para>
        /// </summary>
        /// <param name="worldPos">Where to ask (world XY).</param>
        /// <param name="train">The train that is breaking — normally the field's
        /// <see cref="WaveTrains.Dominant"/>, taken from <see cref="SharedWaveField"/> so the surf and
        /// the drawn sea are the same sea.</param>
        /// <param name="waterLevelMeters">The active region's water level (metres above chart datum) —
        /// <c>IEnvironmentService.WaterLevelAt</c>. <b>This is the term that moves the surf line over
        /// the day.</b></param>
        /// <param name="terrain">The authored seabed (<c>GameServices.TidalTerrain</c>); null = open
        /// water everywhere.</param>
        /// <param name="fetchEnvelope01">The wind-fetch amplitude multiplier at this position
        /// (<see cref="WaveFetch.EnvelopeAt"/>); 1 = no fetch limiting, which is the exact passthrough.</param>
        /// <param name="settings">The model's tunables.</param>
        public static BreakerSample SampleAt(Vector2 worldPos, in WaveTrain train, float waterLevelMeters,
                                             ITidalTerrain terrain, float fetchEnvelope01,
                                             in BreakerSettings settings)
        {
            if (terrain == null) return BreakerSample.NotBreaking;
            if (train.Amplitude <= 0f) return BreakerSample.NotBreaking;   // glass is sacred

            float depth = waterLevelMeters - terrain.ElevationAt(WaveFetch.Pixelize(worldPos));
            if (depth <= 0f) return BreakerSample.NotBreaking;             // dry ground

            float deepHeight = 2f * train.Amplitude * Mathf.Clamp01(fetchEnvelope01);
            float local = ShoaledWavelength(train.Wavelength, depth);
            float celerity = ShoaledCelerity(train.PhaseSpeed, train.Wavelength, local);
            float ks = ShoalingCoefficient(train.PhaseSpeed, train.Wavelength, local, depth);
            float shoaled = deepHeight * ks;

            float breaking = Breaking01(shoaled, depth, in settings);
            float height = DepthLimitedHeight(shoaled, depth, settings.BreakerIndex);

            float slope = BedSlopeAlong(worldPos, train.Direction, settings.SlopeProbeMeters, terrain);
            float xi = Iribarren(slope, deepHeight, train.Wavelength);
            BreakerClass cls = breaking > 0f ? ClassFor(xi, in settings) : BreakerClass.None;

            return new BreakerSample(depth, local, celerity, ks, height, shoaled, breaking, slope, xi, cls);
        }

        // ==== THE CONTOUR: invert the criterion once per tick, not once per pixel (PR 2) ============
        //
        // Everything above runs FORWARD — given a depth, shoal the wave and ask whether H >= gamma*d.
        // That is the physical definition and it stays the definition. But it costs a tanh, two pows, a
        // sinh and a sqrt, and MetersSinceBreak needs the answer at MarchSteps points per pixel. The
        // renderer therefore INVERTS it once on the sim tick (see BreakerContour for the full why) and
        // asks the cheap question per pixel instead: is the water shallower than the break depth?
        //
        // ⚠️ The C# and the HLSL run the SAME interpolation, so the twin is exact to float epsilon.
        // The approximation these carry is the piecewise-in-envelope fit, and it is MEASURED and pinned
        // in BreakerContourTests (2.77% of the break depth at the shipped lee floor) rather than
        // asserted — a twin divergence would be a bug, a stated approximation is a cost.

        /// <summary>The break criterion evaluated forward at one depth — the definition
        /// <see cref="SolveBreakDepth"/> inverts. Strictly decreasing in depth, which is what makes the
        /// inversion single-valued.</summary>
        public static float BreakRatioAtDepth(in WaveTrain train, float depthMeters, float fetchEnvelope01,
                                              float breakerIndex)
            => BreakRatio(ShoaledHeightAt(in train, depthMeters, fetchEnvelope01), depthMeters, breakerIndex);

        /// <summary>
        /// The depth (metres) at which this train reaches <paramref name="ratioTarget"/> of the break
        /// criterion — bisected over a fixed bracket in a fixed
        /// <see cref="BreakerContour.SolveIterations"/> steps, so the solve is bounded and deterministic
        /// (rule 5) rather than iterating to a tolerance.
        ///
        /// <para>Returns <b>0</b> when the wave never reaches the target even at the shallowest depth
        /// the model admits — a train too small to break on this shore, which is a real answer and not
        /// a failure.</para>
        /// </summary>
        public static float SolveBreakDepth(in WaveTrain train, float fetchEnvelope01, float breakerIndex,
                                            float ratioTarget)
        {
            float lo = MinDepthMeters;
            float hi = BreakerContour.MaxSolveDepthMeters;

            // ratio is strictly DECREASING in depth, so lo is the "breaking" end of the bracket.
            if (BreakRatioAtDepth(in train, lo, fetchEnvelope01, breakerIndex) < ratioTarget) return 0f;
            if (BreakRatioAtDepth(in train, hi, fetchEnvelope01, breakerIndex) >= ratioTarget) return hi;

            for (int i = 0; i < BreakerContour.SolveIterations; i++)
            {
                float mid = 0.5f * (lo + hi);
                if (BreakRatioAtDepth(in train, mid, fetchEnvelope01, breakerIndex) >= ratioTarget) lo = mid;
                else hi = mid;
            }
            return 0.5f * (lo + hi);
        }

        /// <summary>
        /// Solve the whole contour for one train: the break depth and the gate's outer depth at
        /// envelope 1, at the midpoint, and at the fetch lee floor. Call it on the sim tick and hand the
        /// result to the renderer.
        /// </summary>
        /// <param name="train">The breaking train — normally the field's
        /// <see cref="WaveTrains.Dominant"/>, taken from <see cref="SharedWaveField"/> so the surf and
        /// the drawn sea are the same sea.</param>
        /// <param name="leeEnvelope01">The fetch model's lee floor (<see cref="WaveFetchSettings"/>'s
        /// effective floor, or 1 when fetch is off) — the lower anchor of the interpolation.</param>
        public static BreakerContour ContourFor(in WaveTrain train, float leeEnvelope01,
                                                in BreakerSettings settings)
        {
            if (train.Amplitude <= 0f) return BreakerContour.None;      // glass is sacred

            float gamma = Mathf.Max(0f, settings.BreakerIndex);
            if (gamma <= 0f) return BreakerContour.None;                // a stale settings struct is inert

            float band = Mathf.Clamp(settings.BreakBandRatio, 0.01f, 0.9f);
            float lee = Mathf.Clamp(leeEnvelope01, 0.01f, 1f);
            float mid = MidEnvelopeFor(lee);

            var breaks = new Vector3(SolveBreakDepth(in train, 1f, gamma, 1f),
                                     SolveBreakDepth(in train, mid, gamma, 1f),
                                     SolveBreakDepth(in train, lee, gamma, 1f));
            var outer = new Vector3(SolveBreakDepth(in train, 1f, gamma, 1f - band),
                                    SolveBreakDepth(in train, mid, gamma, 1f - band),
                                    SolveBreakDepth(in train, lee, gamma, 1f - band));

            return new BreakerContour(breaks, outer, lee, breaks.x > 0f);
        }

        /// <summary>The middle envelope a contour is solved at — the midpoint between the lee floor and
        /// 1, so only the lee floor has to travel to the shader. Deriving it rather than publishing it
        /// is what keeps the packing to two vectors.</summary>
        public static float MidEnvelopeFor(float leeEnvelope01) => (1f + Mathf.Clamp01(leeEnvelope01)) * 0.5f;

        /// <summary>
        /// Read one of a contour's depth triples at a position's own fetch envelope — the piecewise
        /// interpolation the HLSL twin spells identically.
        ///
        /// <para>A lee floor of 1 (fetch off) collapses to the single anchor, so the model is a
        /// byte-exact no-op when the owner has the fetch dial down.</para>
        /// </summary>
        public static float DepthAtEnvelope(Vector3 depths, float leeEnvelope01, float envelope01)
        {
            float lee = Mathf.Clamp01(leeEnvelope01);
            if (lee >= 1f - 1e-4f) return depths.x;          // fetch off: one anchor, no interpolation

            float e = Mathf.Clamp01(envelope01);
            float mid = MidEnvelopeFor(lee);
            if (e >= mid)
                return Mathf.Lerp(depths.y, depths.x, Mathf.Clamp01((e - mid) / Mathf.Max(1f - mid, 1e-4f)));
            return Mathf.Lerp(depths.z, depths.y, Mathf.Clamp01((e - lee) / Mathf.Max(mid - lee, 1e-4f)));
        }

        /// <summary>
        /// <b>The cheap break gate</b> — the same smooth 0..1 <see cref="Breaking01"/> answers, read off
        /// the pre-solved contour instead of shoaling the wave again. 1 where the water is shallower
        /// than the break depth, 0 out past the gate's outer edge, Hermite between.
        ///
        /// <para><b>⚠️ The gate's in-band SHAPE differs from <see cref="Breaking01"/>'s.</b> That one is
        /// a Hermite in ratio-space; this is a Hermite in depth-space, and <c>ratio(depth)</c> is not
        /// linear, so the two agree exactly at both edges and differ inside the band. Both are the same
        /// physical criterion with the same break line — the band is a smoothing choice, not a claim —
        /// and the divergence is measured and pinned rather than left for someone to trip over.</para>
        ///
        /// <para>⚠️ Still a GATE, never a scale on an age (the class note).</para>
        /// </summary>
        public static float Breaking01FromContour(float depthMeters, in BreakerContour contour,
                                                  float fetchEnvelope01)
        {
            if (!contour.Breaks) return 0f;
            if (depthMeters <= 0f) return 0f;                // dry ground breaks nothing

            float breakDepth = DepthAtEnvelope(contour.BreakDepths, contour.LeeEnvelope, fetchEnvelope01);
            if (breakDepth <= 0f) return 0f;
            float outerDepth = Mathf.Max(DepthAtEnvelope(contour.OuterDepths, contour.LeeEnvelope, fetchEnvelope01),
                                         breakDepth + WaveFetch.MinGateBand);

            // Shallower = more broken, so the gate runs the other way round from a depth smoothstep.
            return 1f - WaveFetch.SmoothstepEdge(breakDepth, outerDepth, depthMeters);
        }

        /// <summary>
        /// <b>The drawn edge's lee fade</b>: the run-up's share of the drawn wet edge, from 0 where the
        /// break depth first reaches the edge's reference depth (<see cref="MinDepthMeters"/>) to 1 at
        /// <paramref name="fadeDepthMeters"/>. The edge's break gate is asked at that fixed 2 cm, so it
        /// opens fully within a few thousandths of the envelope: any lee ramp became a step there, and the
        /// wash ended on a hard line. This factor spreads the hand-over over the envelope range in which the
        /// break depth grows to <paramref name="fadeDepthMeters"/>. At or below <see cref="MinDepthMeters"/>
        /// it returns 1 (the previous switch). Twin of the water shader's <c>BoreEdgeLeeFade01</c>
        /// (<see cref="BreakerSettings.BoreEdgeFadeDepthMeters"/>).
        /// </summary>
        public static float BoreEdgeLeeFade01(float breakDepthMeters, float fadeDepthMeters)
        {
            if (fadeDepthMeters <= MinDepthMeters) return 1f;
            return WaveFetch.SmoothstepEdge(MinDepthMeters, fadeDepthMeters, breakDepthMeters);
        }

        /// <summary>
        /// <b>The bore's hard read</b>: whether the bore reads the probe's own envelope rather than the lee
        /// lattice's blend. True where the largest step between the two lattice reads is above
        /// <paramref name="step"/> (a land shadow's line); false in open water, where the blend is the bore's too.
        /// <paramref name="step"/> at or below 0 = true wherever the two differ at all. Twin of the water shader's
        /// <c>leeStep</c> test (<see cref="BreakerSettings.BoreHardReadStep"/>).
        /// </summary>
        public static bool BoreTakesHardRead(float largestStep, float step)
        {
            return largestStep > Mathf.Max(step, 0f);
        }

        /// <summary>
        /// <b>Where the drawn wash reads its envelope when the lee is softened</b>: two points
        /// <paramref name="softenMeters"/> apart across <paramref name="shadowDir"/> (the march's direction),
        /// on a world-fixed lattice, and the weight of the second. The envelope is the lerp of the two reads,
        /// so a land shadow's hard line ramps over <paramref name="softenMeters"/> and nothing crawls as the
        /// camera moves. Returns false (one read at <paramref name="probe"/>) when the width is 0 or there
        /// is no direction. Twin of the water shader's lee lattice (<see cref="BreakerSettings.BoreLeeSoftenMeters"/>).
        /// Only the wash reads the ramp (its reach, its edge and its lee fade): the bore's break gate, march, clock
        /// and births keep the probe's own read, or each hard slab is cut across the ramp at its own place.
        /// </summary>
        public static bool BoreLeeLattice(Vector2 probe, Vector2 shadowDir, float softenMeters,
                                          out Vector2 a, out Vector2 b, out float weightB)
        {
            a = probe; b = probe; weightB = 0f;
            if (softenMeters <= 0f || shadowDir.sqrMagnitude <= 1e-8f) return false;
            Vector2 d = shadowDir.normalized;
            var across = new Vector2(-d.y, d.x);
            float c = Vector2.Dot(probe, across) / softenMeters;
            float c0 = Mathf.Floor(c);
            weightB = c - c0;
            a = probe + across * ((c0 - c) * softenMeters);
            b = a + across * softenMeters;
            return true;
        }

        /// <summary>
        /// <b>The steady edge</b>: how much of the beach swash's along-shore offset a bed of this slope keeps.
        /// 1 at or above <paramref name="steadySlope"/>, 0 at or below a quarter of it, smooth between. On a
        /// near-flat bed a little level is metres of ground, so places out of step would cut the edge into rings;
        /// there the offset is faded out and the edge moves as one line. <paramref name="steadySlope"/> at or below 0 returns 1 (the
        /// previous look). Twin of the water shader's <c>SwashDesyncKeep</c>
        /// (<see cref="BreakerSettings.SwashSteadyEdgeSlope"/>).
        /// </summary>
        public static float SwashDesyncKeep01(float slope, float steadySlope)
        {
            if (steadySlope <= 0f) return 1f;
            return WaveFetch.SmoothstepEdge(0.25f * steadySlope, steadySlope, slope);
        }

        /// <summary>
        /// <b>The wet film</b>: the water's cover at a pixel <paramref name="insideEdgeMeters"/> of level
        /// inside the drawn edge, 0 at the edge rising to 1 at <paramref name="filmMeters"/>. At or below 0
        /// metres of film it returns 1 (the hard cut). Twin of the water shader's film line
        /// (<see cref="BreakerSettings.EdgeWetFilmMeters"/>).
        /// </summary>
        public static float EdgeWetFilm01(float insideEdgeMeters, float filmMeters)
        {
            if (filmMeters <= 0f) return 1f;
            return WaveFetch.SmoothstepEdge(0f, filmMeters, insideEdgeMeters);
        }

        /// <summary>
        /// <b>Where the wash's lip sits</b>: metres of level inside the drawn edge, the share
        /// <paramref name="filmShare"/> (0..1) of the wet film. With the film the water is clear at the
        /// drawn edge, so a line drawn there sat on sand; this moves it in to where the film shows. 0 when
        /// either is 0 (the line at the drawn edge, the previous look). Twin of the water shader's
        /// <c>washLipInset</c> (<see cref="BreakerSettings.WashLipFilmShare"/>).
        /// </summary>
        public static float WashLipInsetMeters(float filmMeters, float filmShare)
            => Mathf.Max(filmMeters, 0f) * Mathf.Clamp01(filmShare);

        /// <summary>
        /// <b>The wash lip's test, measured on the ground</b>: a pixel at least <paramref name="insetMeters"/>
        /// of level inside the drawn edge (<paramref name="depthHere"/> + <paramref name="drawnShift"/>, with
        /// the clip's epsilon) whose ground one line-width shoreward
        /// (<paramref name="depthWidthShoreward"/>) is not. At an inset of 0 it is exactly the previous line
        /// test (<c>WaterSurface.WashLineDrawn</c>). Twin of the water shader's <c>washLine</c> test.
        /// </summary>
        public static bool WashLipDrawn(float depthHere, float depthWidthShoreward, float drawnShift, float insetMeters)
            => depthHere + drawnShift >= insetMeters - 1e-4f && depthWidthShoreward + drawnShift < insetMeters;

        /// <summary>
        /// <b>The wash lip's width</b> at a pixel: the line width scaled by 1 + <paramref name="vary"/> ×
        /// (2 × <paramref name="lace01"/> − 1), floored at 0, where <paramref name="lace01"/> is the one foam
        /// sheet's lace there (it centres near 0.5). <paramref name="vary"/> at or below 0 = the even width.
        /// Twin of the water shader's <c>washLipWidth</c> (<see cref="BreakerSettings.WashLipWidthVary"/>).
        /// </summary>
        public static float WashLipWidthMeters(float widthMeters, float lace01, float vary)
        {
            float w = Mathf.Max(widthMeters, 0f);
            if (vary <= 0f) return w;
            return w * Mathf.Max(1f + vary * (2f * lace01 - 1f), 0f);
        }

        /// <summary>
        /// <b>The wash lip's age</b> in the one foam sheet: <paramref name="ageFloor"/> plus
        /// <paramref name="backwashAge"/> × the swash's backwash share (0 running up, 1 at the height of the
        /// backwash), clamped 0..1. The sheet's age tear keeps only the lace's hearts as the age grows, so
        /// the lip is whole on the run-up and breaks and fades on the backwash. Twin of the water shader's
        /// <c>washLipAge01</c> (<see cref="BreakerSettings.WashLipAgeFloor"/>,
        /// <see cref="BreakerSettings.WashLipBackwashAge"/>).
        /// </summary>
        public static float WashLipAge01(float ageFloor, float backwashAge, float backwash01)
            => Mathf.Clamp01(ageFloor + backwashAge * Mathf.Clamp01(backwash01));

        /// <summary>
        /// <b>How far past the wet film the lip lies</b>: 0 at the lip's inset (<paramref name="insetMeters"/>
        /// of level inside the drawn edge) rising to 1 at the film's depth (<paramref name="filmMeters"/>), smooth
        /// between, for a pixel <paramref name="edgeQ"/> of level inside the drawn edge. On a flat the lip's
        /// width spans almost no level, so it stays near 0; on a steep shore the width reaches full water.
        /// Twin of the water shader's smoothstep in the lip's still-water age (<see cref="BreakerSettings.WashLipStillFresh"/>).
        /// </summary>
        public static float WashLipOverWater01(float edgeQ, float insetMeters, float filmMeters)
            => WaveFetch.SmoothstepEdge(insetMeters, Mathf.Max(Mathf.Max(filmMeters, 0f), insetMeters + 1e-4f), edgeQ);

        /// <summary>
        /// <b>The lip over still water</b>: its age <paramref name="age01"/> made younger by
        /// <paramref name="stillFresh"/> of itself where it lies over full water
        /// (<paramref name="overWater01"/>, <see cref="WashLipOverWater01"/>) on the share of the edge no bore
        /// holds (1 - <paramref name="boreBlend"/>). <paramref name="stillFresh"/> 0 returns the age unchanged.
        /// Twin of the water shader's <c>washLipAge01 *= ...</c> (<see cref="BreakerSettings.WashLipStillFresh"/>).
        /// </summary>
        public static float WashLipStillAge01(float age01, float stillFresh, float overWater01, float boreBlend)
            => age01 * (1f - Mathf.Clamp01(stillFresh) * overWater01 * (1f - Mathf.Clamp01(boreBlend)));

        // ==== THE SURF AS A FORCE: everything a hull in the broken water needs (PR 3) ==============

        /// <summary>
        /// The <b>shoreward</b> unit direction from the painted bed's gradient — the way a shoaling wave
        /// actually runs, and the direction a bore shoves anything floating in it.
        ///
        /// <para>Identical in shape to the shader's <c>ShoreDir</c>: the elevation gradient points toward
        /// shallower water, which is toward the shore. Zero on a flat bed (no shore preference, so no
        /// shove has a defined direction and the caller does nothing).</para>
        /// </summary>
        public static Vector2 ShorewardDirection(Vector2 worldPos, float probeMeters, ITidalTerrain terrain)
        {
            if (terrain == null) return Vector2.zero;

            float h = Mathf.Max(0.01f, probeMeters);
            float ex = terrain.ElevationAt(WaveFetch.Pixelize(worldPos + new Vector2(h, 0f)))
                     - terrain.ElevationAt(WaveFetch.Pixelize(worldPos - new Vector2(h, 0f)));
            float ey = terrain.ElevationAt(WaveFetch.Pixelize(worldPos + new Vector2(0f, h)))
                     - terrain.ElevationAt(WaveFetch.Pixelize(worldPos - new Vector2(0f, h)));

            var gradient = new Vector2(ex, ey);
            float magnitude = gradient.magnitude;
            return magnitude > 1e-5f ? gradient / magnitude : Vector2.zero;
        }

        /// <summary>
        /// <b>The whole surf state at a position</b> — the one read a hull in broken water needs, so the
        /// force side composes exactly what the renderer draws rather than assembling a lookalike of its
        /// own. Pure and deterministic like everything else here (rule 5).
        ///
        /// <para>Costs the depth sample, two probes for the shoreward direction, two more for the bed
        /// slope, and the whitewater march. A hull samples it once per tick at her own position — not per
        /// pixel — so this is a cheap read on the sim cadence.</para>
        /// </summary>
        /// <param name="deepHeightMeters">The train's deep-water wave height H0 (2 x amplitude), for the
        /// Iribarren steepness. Pass it through the fetch envelope if one is in play.</param>
        public static SurfState SurfAt(Vector2 worldPos, float waterLevelMeters, ITidalTerrain terrain,
                                       in BreakerContour contour, float fetchEnvelope01,
                                       float deepHeightMeters, float deepWavelengthMeters,
                                       in BreakerSettings settings)
        {
            if (terrain == null || !contour.Breaks) return SurfState.Calm;

            float depth = waterLevelMeters - terrain.ElevationAt(WaveFetch.Pixelize(worldPos));
            if (depth <= 0f) return SurfState.Calm;                      // aground, not afloat in surf

            float breaking = Breaking01FromContour(depth, in contour, fetchEnvelope01);
            if (breaking <= 0f) return SurfState.Calm;                   // deeper than the break line

            Vector2 shoreward = ShorewardDirection(worldPos, settings.SlopeProbeMeters, terrain);
            if (shoreward == Vector2.zero) return SurfState.Calm;        // flat bed: no defined shove

            float age = MetersSinceBreakAlong(worldPos, shoreward, waterLevelMeters, terrain,
                                              in contour, fetchEnvelope01, in settings);
            float alive = WhitewaterEnergy01(age, depth, 9.81f, in settings);

            float slope = BedSlopeAlong(worldPos, shoreward, settings.SlopeProbeMeters, terrain);
            float plunging = PlungingWeight01(Iribarren(slope, deepHeightMeters, deepWavelengthMeters),
                                              in settings);

            // A broken wave stands at gamma*d — only as tall as the water it is running over. That is the
            // height that does the shoving, not the deep-water one.
            float standing = Mathf.Max(0f, settings.BreakerIndex) * depth;

            return new SurfState(depth, shoreward, breaking, alive, standing, plunging);
        }

        // ==== THE PLUNGING BAND: where the bathymetry earns a lip and a barrel (PR 2 drop 2) =======

        /// <summary>
        /// <b>How plunging is this break, 0..1</b> — <see cref="ClassFor"/>'s hard table, softened into a
        /// weight so the anatomy can fade in and out instead of snapping between breaker types as the
        /// tide moves the slope under a wave.
        ///
        /// <para>1 in the middle of the plunging band, falling to 0 at the spilling boundary below and
        /// the collapsing boundary above. The edges are smoothed over a fraction of the band, which is
        /// the same reasoning that made the break gate a smoothstep: a hard classification would pop the
        /// lip and the barrel on and off along a contour as the seabed gradient crossed a threshold, and
        /// the seabed gradient is a sampled quantity with texture quantization in it.</para>
        ///
        /// <para><b>⚠️ This widens NOTHING.</b> It is a smoothing of the same Battjes thresholds
        /// <see cref="ClassFor"/> uses, and at the band's centre the two agree exactly. Barrels still
        /// appear only where the bathymetry earns them — which is the claim ADR 0040 is making, and the
        /// one this weight must not quietly relax. <c>BreakerPlungingTests</c> pins that the weight is 0
        /// wherever <see cref="ClassFor"/> says <see cref="BreakerClass.Spilling"/> at the shipped
        /// thresholds' midpoints.</para>
        /// </summary>
        public static float PlungingWeight01(float iribarren, in BreakerSettings settings)
        {
            float spilling = Mathf.Max(0f, settings.SpillingLimit);
            float plunging = Mathf.Max(spilling + 1e-3f, settings.PlungingLimit);

            // Feather each edge by a tenth of the band, STRADDLING the threshold rather than starting at
            // it — so the half-weight crossing lands exactly on Battjes' number.
            //
            // ⚠️ The first version feathered UPWARD from each limit, and its own test caught it: the
            // half-weight point came out at ξ 0.641 against a published threshold of 0.5. That is not a
            // softening, it is a 28 % shift of the spilling/plunging boundary — barrels suppressed on
            // slopes that had earned them, silently, by an implementation detail. The docstring above
            // already said "allowed to blur the boundary, NOT to move it"; only the measurement noticed
            // that the code did not.
            float half = (plunging - spilling) * 0.05f;
            float risingIn = WaveFetch.SmoothstepEdge(spilling - half, spilling + half, iribarren);
            float fallingOut = WaveFetch.SmoothstepEdge(plunging - half, plunging + half, iribarren);
            return Mathf.Clamp01(risingIn * (1f - fallingOut));
        }

        /// <summary>
        /// <b>How far forward the lip is thrown</b> (metres), for a wave of
        /// <paramref name="waveHeightMeters"/> breaking at this plunging weight.
        ///
        /// <para>A plunging breaker's crest outruns its own base and lands ahead of it; the throw scales
        /// with the height of the wave doing the throwing, which is the depth-limited <c>γ·d</c> here
        /// rather than the deep-water height — a wave that has broken is only as tall as the water it is
        /// running over. A spilling breaker throws nothing, so the weight multiplies the whole
        /// thing.</para>
        /// </summary>
        public static float LipThrowMeters(float waveHeightMeters, float plungingWeight01, float throwPerHeight)
            => Mathf.Max(0f, waveHeightMeters) * Mathf.Clamp01(plungingWeight01) * Mathf.Max(0f, throwPerHeight);

        /// <summary>
        /// <see cref="MetersSinceBreak"/> off the pre-solved contour, and along an <b>explicit</b>
        /// travel direction.
        ///
        /// <para><b>Why the direction is a parameter here.</b> PR 1 marches along the train's
        /// deep-water heading, which is right for a hull sampling the sea it is in. A drawn breaker line
        /// is not that: a shoaling wave <b>refracts</b> toward shore-normal, which is why surf runs in
        /// parallel to the depth contours however the swell was heading offshore. The renderer therefore
        /// marches back along the seabed gradient — the shoreward direction it already derives per pixel
        /// — and this overload is how both sides can be handed the same direction and stay exact twins.
        /// Refraction is not otherwise modelled; the direction is where it enters, and that is stated
        /// rather than quietly assumed.</para>
        ///
        /// <para>The contiguity product, the fixed bound and the no-clamp-before-the-decay discipline
        /// are all exactly <see cref="MetersSinceBreak"/>'s — this is the same march with a cheaper gate
        /// and a supplied heading.</para>
        /// </summary>
        public static float MetersSinceBreakAlong(Vector2 worldPos, Vector2 travelDirection,
                                                  float waterLevelMeters, ITidalTerrain terrain,
                                                  in BreakerContour contour, float fetchEnvelope01,
                                                  in BreakerSettings settings)
        {
            // ONE march. The metres sum below is the same running-product sum this method has always
            // returned, tap for tap; the seconds ride in the same loop and are simply not read here.
            MarchSinceBreakAlong(worldPos, travelDirection, waterLevelMeters, terrain, in contour,
                                 fetchEnvelope01, StandardGravity, in settings, out float meters, out _);
            return meters;
        }

        // ==== THE BORE: one crest at a time (revision 3 — the crashing washes) ========================
        //
        // Everything above is STEADY-STATE: the surf zone is a place, its whitewater an age in metres,
        // and nothing in it knows that crests arrive one at a time. A bore is the broken crest running
        // shoreward, T seconds behind the last one, at √(g·d). The three things below give a position
        // its bore's CLOCK without accumulating anything:
        //
        //   1. the SAME 16 taps that already measure metres past the break line also integrate the
        //      travel time Σ Δs/√(g·dᵢ) — a second march is refused, and the partial gate at the
        //      surf-zone boundary supplies the sub-step fraction exactly as it does for the metres;
        //   2. the break line this bore was born on is the marched distance back along the travel
        //      direction, and the field's PUBLISHED phase there, read FORWARD at minus the travel time,
        //      is the bore's phase here (WaveMath.TrainPhaseDegrees — never atan2 of a surface);
        //   3. a SMOOTH periodic pulse of that phase is the bore — no cutoff, because a hard front
        //      would sit on the march grid (the sabotage arm of the age measurement proves what the
        //      smooth gate buys, and the same law applies here).
        //
        // Sampling the published trains at a NEGATIVE time is legal, pure and deterministic: the
        // animator bakes accumulated travel into each train's PhaseOffset and the trains are sampled
        // at t = 0, so t = −τ is the same field τ seconds ago. It is what makes the field's groups
        // produce sets of big and small bores for free (BoreBirthEnergy01).
        //
        // Twin contract (PR 2): every function here is [unroll]-shaped — fixed bounds, no Newton, no
        // loops on a variable — and the C# side stays the pinned reference.

        /// <summary>
        /// <b>The march, both integrals at once.</b> Step back against <paramref name="travelDirection"/>
        /// in <see cref="MarchSteps"/> FIXED steps accumulating a running product of the break gate
        /// (<see cref="MetersSinceBreakAlong"/>'s law exactly) and return, in the same taps, both
        /// <paramref name="metersSinceBreak"/> (Σ contiguous · Δs) and <paramref name="secondsSinceBreak"/>
        /// (Σ contiguous · Δs / √(g·dᵢ)) — how long this bore has been running since it broke, with the
        /// bore speed evaluated at each tap's own depth.
        ///
        /// <para>Linear in position with no clamp before its consumers, both of them; the partial gate at
        /// the surf-zone boundary supplies the sub-step fraction (measured: <c>BreakerBoreTests</c> holds
        /// the distinct-value count against the sabotage arm, as the age measurement does).</para>
        /// </summary>
        public static void MarchSinceBreakAlong(Vector2 worldPos, Vector2 travelDirection,
                                                float waterLevelMeters, ITidalTerrain terrain,
                                                in BreakerContour contour, float fetchEnvelope01,
                                                float gravity, in BreakerSettings settings,
                                                out float metersSinceBreak, out float secondsSinceBreak)
        {
            metersSinceBreak = 0f;
            secondsSinceBreak = 0f;
            if (terrain == null || !contour.Breaks) return;

            float sqrMagnitude = travelDirection.x * travelDirection.x + travelDirection.y * travelDirection.y;
            if (sqrMagnitude < 1e-12f) return;               // no heading, no bore
            float inv = 1f / Mathf.Sqrt(sqrMagnitude);
            Vector2 back = new Vector2(-travelDirection.x * inv, -travelDirection.y * inv);

            float step = Mathf.Max(MinStepMeters, settings.WhitewaterStepMeters);
            float g = Mathf.Max(0f, gravity);

            float contiguous = 1f;
            float age = 0f;
            float seconds = 0f;
            for (int i = 1; i <= MarchSteps; i++)            // FIXED bound — the HLSL [unroll] contract
            {
                Vector2 p = WaveFetch.Pixelize(new Vector2(worldPos.x + back.x * (step * i),
                                                           worldPos.y + back.y * (step * i)));
                float depth = waterLevelMeters - terrain.ElevationAt(p);
                contiguous *= Breaking01FromContour(depth, in contour, fetchEnvelope01);
                age += contiguous;
                // The bore speed at THIS tap's depth: √(g·d), floored where the tap is dry so a
                // shoreline tap cannot divide by zero (its gate is 0 there anyway).
                float bore = Mathf.Sqrt(g * Mathf.Max(MinDepthMeters, depth));
                seconds += bore > 1e-6f ? contiguous / bore : 0f;
            }

            metersSinceBreak = step * age;
            secondsSinceBreak = step * seconds;
        }

        /// <summary>The break line this bore was born on: the marched distance back along the travel
        /// direction from <paramref name="worldPos"/>. Where the march reads 0 (the break line itself,
        /// or no surf), it is the position itself.</summary>
        public static Vector2 BreakLinePoint(Vector2 worldPos, Vector2 travelDirection, float metersSinceBreak)
        {
            float sqrMagnitude = travelDirection.x * travelDirection.x + travelDirection.y * travelDirection.y;
            if (sqrMagnitude < 1e-12f || metersSinceBreak <= 0f) return worldPos;
            float inv = 1f / Mathf.Sqrt(sqrMagnitude);
            return new Vector2(worldPos.x - travelDirection.x * inv * metersSinceBreak,
                               worldPos.y - travelDirection.y * inv * metersSinceBreak);
        }

        /// <summary>
        /// <b>The bore's phase here, degrees in [0, 360)</b>: the train's PUBLISHED phase at the break
        /// line, read forward at minus the travel time — the phase the crest that is now here had when it
        /// broke. 90° is the crest (the field's profile peaks at <c>sin θ = 1</c>), so 90° is the bore
        /// FRONT. A crest that passed the break line τ seconds ago reappears here as the same
        /// characteristic; nothing is reconstructed and nothing is accumulated.
        /// </summary>
        /// <param name="train">The breaking train — the field's dominant.</param>
        /// <param name="timeSeconds">
        /// <b>The clock the train is read on, and it is not optional for every caller.</b> A train from
        /// <see cref="SharedWaveField"/> / the shader bridge carries the accumulated travel inside its
        /// own <c>PhaseOffset</c>, so 0 already means "now" — that is the default, and it is what the
        /// renderer and the spray emitter pass. A train from <see cref="WaveMath.TrainsFrom"/> — the
        /// PURE SIM path a hull's forces run on — carries no time at all: its phase offset is a hash of
        /// (index, seed) and nothing else. Passing 0 there would freeze the bore in place, a pulse that
        /// varies across the beach and never ARRIVES, which is precisely the steady-state defect this
        /// revision exists to end. Such a caller passes game time.
        ///
        /// <para>The two agree by construction: with a published train the read is
        /// <c>k·d·B + k·c·τ + φ_now</c>, and <c>φ_now = φ₀ − k·c·now</c>, which is the same
        /// <c>k·(d·B − c·(now − τ)) + φ₀</c> a static train gives at <c>timeSeconds = now</c>.</para>
        /// </param>
        /// <param name="freqScale">The scale the consumer's sea runs its wavelengths at — 1 for the sim
        /// field a hull rides, <c>DisplacedSeaState.FreqScale</c> (the material's <c>_OceanSwellScale</c>
        /// over 0.025) for the sea the shader DRAWS, so the bore leaves the break line with the crest the
        /// eye sees arrive there. Scaling the POSITION is the sanctioned way to sample the field at a
        /// scale without touching <see cref="WaveMath"/>: <c>θ = k·(d·(pos·s)) + φ ≡ k·s·(d·pos) + φ</c>,
        /// and the phase speed is untouched.</param>
        public static float BorePhaseDegrees(in WaveTrain train, Vector2 breakLinePoint, float travelSeconds,
                                             float freqScale = 1f, double timeSeconds = 0.0)
        {
            float s = Mathf.Max(1e-3f, freqScale);
            return WaveMath.TrainPhaseDegrees(in train, new Vector2(breakLinePoint.x * s, breakLinePoint.y * s),
                                              timeSeconds - (double)Mathf.Max(0f, travelSeconds));
        }

        /// <summary>
        /// <b>Where the bore's clock reads the field</b>: the break-line point pulled toward the field's
        /// origin by <see cref="BreakerSettings.BoreRefraction"/>. At 1 the position term of the phase is
        /// gone, so the bore's phase is the field's phase plus the shore-normal travel time: every point of a
        /// beach is reached together and nothing runs along it (a refracted crest lies on the contours). At 0
        /// it is the break-line point itself, the offshore heading. The set's birth is read here too, so the
        /// sets arrive with the same refracted crest. Twin: the water shader's <c>SurfBoreClockPoint</c>.
        /// </summary>
        public static Vector2 BoreClockPoint(Vector2 breakLinePoint, in BreakerSettings settings)
        {
            float keep = 1f - Mathf.Clamp01(settings.BoreRefraction);
            return new Vector2(breakLinePoint.x * keep, breakLinePoint.y * keep);
        }

        /// <summary>The refracted bore's small STATIC alongshore offset (degrees): a smooth product of a sine
        /// and a cosine of the break-line point over <see cref="BreakerSettings.BorePhaseJitterMeters"/>. It
        /// is a function of position only, so it can never travel. Twin: <c>SurfBoreJitterDeg</c>.</summary>
        public static float BorePhaseJitterDegrees(Vector2 breakLinePoint, in BreakerSettings settings)
        {
            float amplitude = Mathf.Max(0f, settings.BorePhaseJitterDegrees);
            float wavelength = settings.BorePhaseJitterMeters;
            if (amplitude <= 0f || wavelength <= 1e-3f) return 0f;
            float w = 2f * Mathf.PI / wavelength;
            return amplitude * Mathf.Sin(breakLinePoint.x * w) * Mathf.Cos(breakLinePoint.y * w);
        }

        /// <summary>
        /// <b>The bore's phase on the refracted clock</b>, degrees in [0, 360):
        /// <see cref="BorePhaseDegrees"/> read at <see cref="BoreClockPoint"/>, plus
        /// <see cref="BorePhaseJitterDegrees"/>. This is the phase the surf, the run-up and the hull's shove
        /// all ride. Twin: the water shader's <c>SurfBoreClockPhaseDeg</c>.
        /// </summary>
        public static float BoreClockPhaseDegrees(in WaveTrain train, Vector2 breakLinePoint, float travelSeconds,
                                                  in BreakerSettings settings, float freqScale = 1f,
                                                  double timeSeconds = 0.0)
        {
            float phase = BorePhaseDegrees(in train, BoreClockPoint(breakLinePoint, in settings), travelSeconds,
                                           freqScale, timeSeconds)
                        + BorePhaseJitterDegrees(breakLinePoint, in settings);
            return Mathf.Repeat(phase, 360f);
        }

        /// <summary>The train's period (seconds) — conserved through shoaling, so it is the bore's beat
        /// on every depth: <c>T = L₀ / c₀</c>.</summary>
        public static float PeriodSeconds(in WaveTrain train)
            => train.PhaseSpeed > 1e-6f ? train.Wavelength / train.PhaseSpeed : 0f;

        /// <summary>
        /// <b>The pulse</b>, 0..1, of a bore at <paramref name="phaseDegrees"/>: a SMOOTH periodic hump
        /// peaking at the front (90°) and falling to a quiet between crests —
        /// <c>((1 + sin θ)/2)^sharpness</c>, the field's own crest pinch applied to the clock.
        ///
        /// <para>Smooth on purpose, and that is the whole point: a hard front would be a step in the
        /// travel time, which sits on the march grid; the sub-step fraction the partial boundary gate
        /// supplies is what lets this pulse advance continuously inshore. <c>sharpness ≤ 0</c> returns
        /// exactly 1 at every phase — the steady state, and what a stale settings struct reads.</para>
        /// </summary>
        public static float BorePulse01(float phaseDegrees, float sharpness)
        {
            if (sharpness <= 0f) return 1f;
            float s = (Mathf.Sin(phaseDegrees * Mathf.Deg2Rad) + 1f) * 0.5f;   // 1 at the crest / front
            return Mathf.Pow(Mathf.Clamp01(s), sharpness);
        }

        /// <summary>
        /// Seconds since the crest that owns this bore passed the break line, counted back from the
        /// bore's own moment of birth: the phase falls with time, so from <paramref name="phaseDegrees"/>
        /// the last crest (90°) lies <c>Repeat(90 − phase, 360)/360 · T</c> seconds earlier. 0 exactly at
        /// the front.
        /// </summary>
        public static float SecondsSinceTheCrest(float phaseDegrees, float periodSeconds)
            => Mathf.Repeat(90f - phaseDegrees, 360f) / 360f * Mathf.Max(0f, periodSeconds);

        /// <summary>The bore's SHEET (ADR 0040 rev 3, the look): whitewater is made at the front and ages
        /// behind it, so the sheet is 1 where the crest is passing and decays with the seconds since it
        /// passed, on the whitewater's own time constant - one decay law for "how far" (metres, in
        /// <see cref="WhitewaterEnergy01"/>) and for "how long ago" (this). Ahead of the front the water
        /// belongs to the previous crest, nearly a period old. Twin: <c>SurfBoreSheet01</c>.</summary>
        /// <summary>Seconds from the crest's passage, SIGNED: positive behind the front (the crest has
        /// passed), negative ahead of it (the crest is coming), in (-T/2, T/2]. The travelling anatomy
        /// (ADR 0040 rev 3, the look) measures the lip, barrel and pocket from the FRONT with this, so
        /// they move with the bore instead of standing a fixed distance past the break line.
        /// Twin: <c>SurfSignedSecondsFromCrest</c>.</summary>
        public static float SignedSecondsFromCrest(float phaseDegrees, float periodSeconds)
            => (Mathf.Repeat(90f - phaseDegrees + 180f, 360f) - 180f) / 360f * Mathf.Max(0f, periodSeconds);

        public static float BoreSheet01(float phaseDegrees, float periodSeconds, float decaySeconds)
        {
            float tau = Mathf.Max(decaySeconds, 1e-3f);
            return Mathf.Exp(-SecondsSinceTheCrest(phaseDegrees, periodSeconds) / tau);
        }

        /// <summary>The bore's sheet as DRAWN with a build time (owner, 2026-11-28: the outer band "just appears
        /// quickly"): <see cref="BoreSheet01"/> times a smoothstep over the first <paramref name="buildSeconds"/>
        /// since the front passed, so the sheet builds over a moment instead of popping on. 0 = the sheet as born.
        /// Twin: the shader's <c>_SurfSheetBuildSeconds</c>.</summary>
        public static float BoreSheetBuilt01(float phaseDegrees, float periodSeconds, float decaySeconds, float buildSeconds)
        {
            float sheet = BoreSheet01(phaseDegrees, periodSeconds, decaySeconds);
            if (buildSeconds <= 0.001f) return sheet;
            float u = Mathf.Clamp01(SecondsSinceTheCrest(phaseDegrees, periodSeconds) / buildSeconds);
            return sheet * (u * u * (3f - 2f * u));
        }

        /// <summary>How long after its crest the sheet's front reaches a point <paramref name="shoreX"/> metres
        /// seaward of the still waterline (negative up the sand), owner 2026-11-29 ("then just appears quickly"):
        /// in from <paramref name="fromMetres"/> to the line at <paramref name="sweepMps"/>, then up the sand at
        /// <paramref name="upMps"/> (0 = the band's speed). <paramref name="sweepMps"/> 0 = no sweep, 0 everywhere.
        /// Twin: the shader's <c>SurfSheetSweepDelay</c>.</summary>
        public static float SheetSweepDelaySeconds(float shoreX, float sweepMps, float fromMetres, float upMps)
        {
            if (sweepMps <= 0.001f) return 0f;
            if (shoreX >= 0f) return Mathf.Max(fromMetres - shoreX, 0f) / sweepMps;
            float up = upMps > 0.001f ? upMps : sweepMps;
            return -shoreX / up;
        }

        /// <summary>The bore's sheet as drawn with the sweep: born where the front has got to, aged and built from
        /// its own arrival (<paramref name="delaySeconds"/> after the crest), 0 before it. Delay 0 =
        /// <see cref="BoreSheetBuilt01"/> exactly. Twin: the shader's sheet block (sheetSince, sheetDelay).</summary>
        public static float BoreSheetSwept01(float phaseDegrees, float periodSeconds, float decaySeconds, float buildSeconds,
                                             float delaySeconds)
        {
            if (delaySeconds <= 0f) return BoreSheetBuilt01(phaseDegrees, periodSeconds, decaySeconds, buildSeconds);
            float age = SecondsSinceTheCrest(phaseDegrees, periodSeconds) - delaySeconds;
            if (age < 0f) return 0f;
            float sheet = Mathf.Exp(-age / Mathf.Max(decaySeconds, 1e-3f));
            if (buildSeconds <= 0.001f) return sheet;
            float u = Mathf.Clamp01(age / buildSeconds);
            return sheet * (u * u * (3f - 2f * u));
        }

        /// <summary>The whitewater's energy by the seconds the bore has actually RUN (the march's own
        /// travel integral, ADR 0040 rev 3) rather than by its metres over the LOCAL bore speed
        /// (<see cref="WhitewaterEnergy01"/>, the shipped sheet's law). The two agree at the break line
        /// and part in the shallows: the local law divides the whole run by the speed at the point being
        /// asked, which at the wet edge is near zero, so it pronounces every wash dead before it can
        /// reach the sand. The RUN-UP rides this one — a wash that could never reach the beach is not a
        /// run-up — and the drawn sheet blends toward it only as the owner's run-up dial comes up, so
        /// today's sheet is untouched at 0. Twin: <c>SurfWhitewaterByTravel01</c>.</summary>
        public static float WhitewaterByTravel01(float travelSeconds, float decaySeconds)
        {
            float tau = Mathf.Max(MinDecaySeconds, decaySeconds);
            return Mathf.Exp(-Mathf.Max(0f, travelSeconds) / tau);
        }

        /// <summary>
        /// <b>How big a crest this bore was born from</b>, 0..1: the field's crest factor at the break
        /// line at the moment <em>that crest</em> passed it — <see cref="WaveMath.Sample"/> at minus the
        /// travel time, minus the time since the crest (<see cref="SecondsSinceTheCrest"/>), so every
        /// position on one bore's back reads the SAME birth, and the read is of the crest rather than of
        /// whatever the surface was doing between crests. The spectrum's groups (ADR 0027 #5) make it
        /// swing over a set: the set's big one breaks near 1, the small ones between sets lower. A
        /// single-train sea reads exactly 1 at every crest. <paramref name="setStrength"/> blends it
        /// toward 1 (0 = every bore born at full energy; a stale asset).
        /// </summary>
        /// <param name="timeSeconds">The clock the field is read on — 0 for a published field whose
        /// phases already carry it, game time for the pure sim field. See
        /// <see cref="BorePhaseDegrees"/>, which must be given the SAME clock or the birth would be
        /// read off a different crest from the one the phase names.</param>
        public static float BoreBirthEnergy01(in WaveTrains field, Vector2 breakLinePoint, float travelSeconds,
                                              float phaseDegrees, float periodSeconds,
                                              float fetchEnvelope01, float setStrength, float freqScale = 1f,
                                              double timeSeconds = 0.0)
            => BoreBirthEnergy01(in field, breakLinePoint, travelSeconds, phaseDegrees, periodSeconds,
                (WaveFetchSample)fetchEnvelope01, setStrength, freqScale, timeSeconds);

        /// <summary>The same birth read with independent wind and swell shelter.</summary>
        public static float BoreBirthEnergy01(in WaveTrains field, Vector2 breakLinePoint, float travelSeconds,
                                              float phaseDegrees, float periodSeconds,
                                              WaveFetchSample fetchEnvelope01, float setStrength, float freqScale = 1f,
                                              double timeSeconds = 0.0)
        {
            float strength = Mathf.Clamp01(setStrength);
            if (strength <= 0f || field.Count <= 0) return 1f;
            double birth = timeSeconds
                         - ((double)Mathf.Max(0f, travelSeconds) + SecondsSinceTheCrest(phaseDegrees, periodSeconds));
            float s = Mathf.Max(1e-3f, freqScale);     // the drawn scale, by the position recipe (see BorePhaseDegrees)
            WaveSample born = WaveMath.Sample(new Vector2(breakLinePoint.x * s, breakLinePoint.y * s), birth,
                                              in field, fetchEnvelope01);
            // Normalized by the DOMINANT train's own amplitude, not the field's total: a lone crest in
            // an eight-train sea reaches only its share of the total, so a total-normalized read could
            // never birth a full bore (measured on the shot sea: ~0.1, a beat too faint to draw).
            // Against its own amplitude the average bore is born full, a set's constructive crest
            // saturates and a destructive one is born weak - the swing that IS the set.
            float dominantAmplitude = Mathf.Max(field.Dominant.Amplitude, 1e-6f);
            return Mathf.Lerp(1f, Mathf.Clamp01(born.Height / dominantAmplitude), strength);
        }

        /// <summary>
        /// <b>The birth of the NEAREST crest's bore</b>, 0..1: <see cref="BoreBirthEnergy01"/> read on the
        /// SIGNED clock (<see cref="SignedSecondsFromCrest"/>) instead of the seconds since the last crest.
        /// Behind the front the two name the same crest. Ahead of it, where the coming crest is nearer than
        /// the last one, this reads the coming crest's birth, while the shipped read still reads the bore
        /// before it. An event that straddles its crest (the curl, ADR 0040 B2, from steepening to gone)
        /// therefore reads ONE bore from start to end: its birth time, <c>t − travel − q·T</c>, holds still
        /// while the event runs, so nothing steps at the crest. It is added beside the shipped read, which
        /// every other consumer keeps. It has no shader twin: the curl's sheet is drawn from the CPU pose.
        /// </summary>
        public static float NearestBoreBirthEnergy01(in WaveTrains field, Vector2 breakLinePoint, float travelSeconds,
                                                     float phaseDegrees, float periodSeconds,
                                                     WaveFetchSample fetchEnvelope01, float setStrength,
                                                     float freqScale = 1f, double timeSeconds = 0.0)
        {
            float strength = Mathf.Clamp01(setStrength);
            if (strength <= 0f || field.Count <= 0) return 1f;
            double birth = timeSeconds
                         - ((double)Mathf.Max(0f, travelSeconds) + SignedSecondsFromCrest(phaseDegrees, periodSeconds));
            float s = Mathf.Max(1e-3f, freqScale);     // the drawn scale, as the shipped read
            WaveSample born = WaveMath.Sample(new Vector2(breakLinePoint.x * s, breakLinePoint.y * s), birth,
                                              in field, fetchEnvelope01);
            float dominantAmplitude = Mathf.Max(field.Dominant.Amplitude, 1e-6f);
            return Mathf.Lerp(1f, Mathf.Clamp01(born.Height / dominantAmplitude), strength);
        }

        /// <summary>
        /// <b>The bore front's slope</b> (metres of rise per metre along the travel direction) — the
        /// derivative of the bore's own height profile <c>H·pulse(ψ)</c>, so the relief light and the sun's
        /// face shade can catch a breaking face the way they catch a swell face. Along the path the phase
        /// advances at <c>dψ/ds = ω/√(g·d)</c> (the clock's own rate), and
        /// <c>d pulse/dψ = p·s^(p−1)·cos ψ / 2</c> with <c>s = (1+sin ψ)/2</c>. Positive = rising along the
        /// travel direction; the front (90°) is the peak, so the face ahead of it rises and the back behind
        /// it falls. 0 wherever the pulse is flat (<c>sharpness ≤ 0</c>) — the steady state has no face.
        /// </summary>
        /// <param name="frontHeightMeters">The bore's height — the standing height at the break line times
        /// its birth energy.</param>
        /// <param name="boreSpeed">√(g·d) at the position.</param>
        /// <param name="omega">The train's angular frequency, <c>2π / period</c>.</param>
        public static float BoreFrontSlope(float phaseDegrees, float sharpness, float frontHeightMeters,
                                           float boreSpeed, float omega)
        {
            if (sharpness <= 0f || frontHeightMeters <= 0f || boreSpeed <= 1e-6f) return 0f;
            float rad = phaseDegrees * Mathf.Deg2Rad;
            float s = (Mathf.Sin(rad) + 1f) * 0.5f;
            if (s <= 1e-6f) return 0f;
            float dPulse = sharpness * Mathf.Pow(s, sharpness - 1f) * Mathf.Cos(rad) * 0.5f;   // per radian
            float dPhaseDs = omega / boreSpeed;                                                // radians per metre
            return frontHeightMeters * dPulse * dPhaseDs;
        }

        /// <summary>
        /// <b>Hunt's run-up</b> (1959): the vertical reach of the wash above still water,
        /// <c>R = coefficient · ξ · H</c>, for a bore of standing height <paramref name="standingHeightMeters"/>
        /// on a bed of surf similarity <paramref name="iribarren"/> (clamped at <see cref="HuntIribarrenLimit"/>,
        /// the law's measured range), scaled by what is left of the bore (<paramref name="whitewater01"/>)
        /// and pulsing with it (<paramref name="bore01"/>), and CAPPED at
        /// <see cref="BreakerSettings.RunUpCapMeters"/> — the drawn-edge ceiling the swash already
        /// honours. Metres of LEVEL: the renderer divides by the local slope for a contour excursion.
        /// </summary>
        public static float RunUpMeters(float standingHeightMeters, float whitewater01, float iribarren,
                                        float bore01, in BreakerSettings settings)
        {
            float coefficient = Mathf.Max(0f, settings.RunUpCoefficient);
            float cap = Mathf.Max(0f, settings.RunUpCapMeters);
            if (coefficient <= 0f || cap <= 0f) return 0f;
            float xi = Mathf.Clamp(iribarren, 0f, HuntIribarrenLimit);
            float reach = coefficient * xi * Mathf.Max(0f, standingHeightMeters);
            return Mathf.Min(cap, reach) * Mathf.Clamp01(whitewater01) * Mathf.Clamp01(bore01);
        }

        /// <summary>
        /// <b>The whole surf state at a position, with its bore</b> — <see cref="SurfAt(Vector2, float,
        /// ITidalTerrain, in BreakerContour, float, float, float, in BreakerSettings)"/> plus the clock:
        /// the travel time from the same march, the break line it implies, the field's published phase
        /// there read forward at minus that time, the pulse, the birth energy and the run-up. The
        /// steady terms are bit-identical to the overload without a field.
        /// </summary>
        /// <param name="field">The PUBLISHED trains (<see cref="SharedWaveField"/> in Play, sampled at
        /// time 0 plus the travel). Its dominant train is the breaking one.</param>
        /// <param name="gravity">The field's gravity (<c>GameServices.WaveField.Gravity</c>).</param>
        /// <param name="freqScale">The scale the consumer's sea runs its wavelengths at — see
        /// <see cref="BorePhaseDegrees"/>. The shader passes its own drawn scale; a hull passes the
        /// <c>DisplacedSea</c> seam's value (1 while the displaced sea is off), so that the bore that
        /// shoves her is the bore the water DRAWS arriving — the standing see==feel ruling, and the same
        /// choice the RIDE already makes. The steady terms below are scale-free: the bore's phase and
        /// its birth energy are the only positional reads of the field in this whole function.</param>
        /// <param name="timeSeconds">The clock the field is read on — <b>0 for a PUBLISHED field</b>
        /// (its phases already carry the travel: the renderer, the spray emitter), <b>game time for the
        /// pure sim field</b> (<see cref="WaveMath.TrainsFrom"/>, which a hull's forces run on and which
        /// carries no time whatever). See <see cref="BorePhaseDegrees"/> — passing 0 with a static field
        /// leaves the bore standing still, which is the defect, not the feature.</param>
        public static SurfState SurfAt(Vector2 worldPos, float waterLevelMeters, ITidalTerrain terrain,
                                       in BreakerContour contour, float fetchEnvelope01,
                                       in WaveTrains field, float gravity, in BreakerSettings settings,
                                       float freqScale = 1f, double timeSeconds = 0.0)
            => SurfAtCore(worldPos, waterLevelMeters, terrain, in contour, fetchEnvelope01, fetchEnvelope01,
                in field, gravity, in settings, freqScale, timeSeconds);

        /// <summary>Contours follow the global dominant train. The bore's set reads each system's
        /// shelter, so wind lee cannot suppress an arriving swell's contribution to that set.</summary>
        public static SurfState SurfAt(Vector2 worldPos, float waterLevelMeters, ITidalTerrain terrain,
                                       in BreakerContour contour, WaveFetchSample fetch,
                                       in WaveTrains field, float gravity, in BreakerSettings settings,
                                       float freqScale = 1f, double timeSeconds = 0.0)
        {
            float factor = fetch.ForTrain(field.DominantIndex, field.Dominant.Wavelength);
            WaveFetchSample birth = fetch.HasSwell ? fetch : (WaveFetchSample)factor;
            return SurfAtCore(worldPos, waterLevelMeters, terrain, in contour, factor, birth,
                in field, gravity, in settings, freqScale, timeSeconds);
        }

        private static SurfState SurfAtCore(Vector2 worldPos, float waterLevelMeters, ITidalTerrain terrain,
                                       in BreakerContour contour, float fetchEnvelope01, WaveFetchSample birthFetch,
                                       in WaveTrains field, float gravity, in BreakerSettings settings,
                                       float freqScale, double timeSeconds)
        {
            if (terrain == null || !contour.Breaks) return SurfState.Calm;
            if (field.Count <= 0) return SurfState.Calm;
            WaveTrain dominant = field.Dominant;
            if (dominant.Amplitude <= 0f) return SurfState.Calm;             // glass is sacred

            float depth = waterLevelMeters - terrain.ElevationAt(WaveFetch.Pixelize(worldPos));
            if (depth <= 0f) return SurfState.Calm;                          // aground, not afloat in surf

            float breaking = Breaking01FromContour(depth, in contour, fetchEnvelope01);
            if (breaking <= 0f) return SurfState.Calm;                       // deeper than the break line

            Vector2 shoreward = ShorewardDirection(worldPos, settings.SlopeProbeMeters, terrain);
            if (shoreward == Vector2.zero) return SurfState.Calm;            // flat bed: no defined shove

            MarchSinceBreakAlong(worldPos, shoreward, waterLevelMeters, terrain, in contour, fetchEnvelope01,
                                 gravity, in settings, out float age, out float travel);
            float alive = WhitewaterEnergy01(age, depth, gravity, in settings);

            float slope = BedSlopeAlong(worldPos, shoreward, settings.SlopeProbeMeters, terrain);
            float xi = Iribarren(slope, 2f * dominant.Amplitude, dominant.Wavelength);
            float plunging = PlungingWeight01(xi, in settings);
            float standing = Mathf.Max(0f, settings.BreakerIndex) * depth;

            Vector2 breakLine = BreakLinePoint(worldPos, shoreward, age);
            float phase = BoreClockPhaseDegrees(in dominant, breakLine, travel, in settings, freqScale, timeSeconds);
            float birth = BoreBirthEnergy01(in field, BoreClockPoint(breakLine, in settings), travel, phase,
                                            PeriodSeconds(in dominant),
                                            birthFetch, settings.BoreSetStrength, freqScale, timeSeconds);
            float bore = BorePulse01(phase, settings.BorePulseSharpness) * birth;

            // The run-up is Hunt's law on the height the bore was BORN with — the depth-limited height at
            // the break line — not the height it stands at here: at the wet edge the local γ·d is 0 by
            // definition, and a law evaluated there would say the wash never reaches the beach it is
            // running up. (Revision 3's first cut used the local height; the shader twin, which needs the
            // reach AT the edge, is where that showed.)
            float breakDepth = DepthAtEnvelope(contour.BreakDepths, contour.LeeEnvelope, fetchEnvelope01);
            float standingAtBreak = Mathf.Max(0f, settings.BreakerIndex) * Mathf.Max(0f, breakDepth);
            // …carried by the whitewater's TRAVEL-time energy (see WhitewaterByTravel01): the local law
            // (Whitewater01, the shove's read) is near zero at the edge by construction.
            float aliveByTravel = WhitewaterByTravel01(travel, settings.WhitewaterDecaySeconds);
            float runUp = RunUpMeters(standingAtBreak, aliveByTravel, xi, bore, in settings);

            return new SurfState(depth, shoreward, breaking, alive, standing, plunging,
                                 bore, phase, travel, birth, runUp);
        }
    }
}
