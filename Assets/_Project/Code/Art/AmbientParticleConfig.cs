using System;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// Every tunable of the SEA-MIST / shore-spray effect, in one serializable struct so the math stays free
    /// of magic numbers (CLAUDE.md rule 6). <see cref="SeaMistEmitter"/> serializes an owner-editable instance.
    /// Defaults are a subtle, drifting ambient haze that thickens with fog and sea-state.
    /// </summary>
    [System.Serializable]
    public struct SeaMistConfig
    {
        [Header("Pool & area")]
        [Tooltip("Max live mist wisps (the pool is fixed and recycled — zero per-frame allocation).")]
        [Min(1)] public int MaxWisps;
        [Tooltip("Half-size (m) of the area, centred on the camera, mist drifts within (x = across, y = depth).")]
        public Vector2 AreaHalfSize;

        [Header("Density & spawn")]
        [Tooltip("Baseline mist intensity (0..1) once the weather allows mist at all: at or above ClearVisibility there is none.")]
        [Range(0f, 1f)] public float BaselineIntensity;
        [Tooltip("How much LOW visibility (fog) thickens the mist (added to baseline).")]
        [Range(0f, 2f)] public float FogWeight;
        [Tooltip("How much HIGHER sea-state (spray kicking up) thickens the mist (added to baseline).")]
        [Range(0f, 2f)] public float SeaStateWeight;
        [Tooltip("Visibility at or above which there is NO sea mist: a clear day has none, whatever the baseline and the " +
                 "sea say (the open-sea audit: wisps over a clear sea read as pale lozenges, orange darts at golden hour).")]
        [Range(0f, 1f)] public float ClearVisibility;
        [Tooltip("Visibility at or below which the mist is all there (fog, heavy rain); it eases in between the two.")]
        [Range(0f, 1f)] public float FogVisibility;

        [Header("Drift & look")]
        [Tooltip("Metres of downwind drift per unit of the shared 0..1 scene wind — how strongly mist rides the breeze (cohesion with grass/water).")]
        public float WindResponse;
        [Tooltip("A slow own-drift (m/s) added so the mist creeps even in dead calm.")]
        public Vector2 BaseDrift;
        [Tooltip("Seconds a wisp lives before it has fully dissolved.")]
        [Min(0.1f)] public float Lifetime;
        [Tooltip("Fraction of life spent fading IN (0..1).")]
        [Range(0f, 1f)] public float FadeIn;
        [Tooltip("Fraction of life spent fading OUT (0..1).")]
        [Range(0f, 1f)] public float FadeOut;
        [Tooltip("Wisp size at birth (m).")]
        [Min(0.01f)] public float Size;
        [Tooltip("± deterministic variation in per-wisp size (0..1 fraction).")]
        [Range(0f, 1f)] public float SizeJitter;
        [Tooltip("How much longer a wisp is along the wind than across it (1 = a round puff). Round puffs read as soft " +
                 "pale discs on the glass (the open-sea audit's 'lens spots'); drawn out along the wind they read as haze " +
                 "blowing over the water. The wisp's length is Size; its width is Size / Stretch.")]
        [Min(1f)] public float Stretch;
        [Tooltip("Mist tint. A soft cool white reads as haze over the water; alpha is driven by life + intensity + day/night.")]
        public Color Color;
        [Tooltip("Peak opacity at full intensity (0..1) before the life envelope + day/night scale it. Keep low — mist is subtle.")]
        [Range(0f, 1f)] public float MaxAlpha;
        [Tooltip("Water depth (m) over which a wisp fades in from the waterline. Sea mist is drawn over the sea only: " +
                 "none where the ground stands at or above the water, the whole wisp from this depth out. 0 = a hard cut.")]
        [Min(0f)] public float ShoreFadeMetres;

        [Header("Day / night")]
        [Tooltip("How strongly night dims the mist (0 = ignore time of day, 1 = tracks the light exactly).")]
        [Range(0f, 1f)] public float NightFade;
        [Tooltip("How faintly the mist catches MOONLIGHT at night so it never blacks out entirely (0..1 floor).")]
        [Range(0f, 1f)] public float MoonlightCatch;

        public static SeaMistConfig Default => new SeaMistConfig
        {
            MaxWisps          = 18,
            AreaHalfSize      = new Vector2(16f, 10f),
            BaselineIntensity = 0.18f,
            FogWeight         = 0.9f,
            SeaStateWeight    = 0.1f,    // was 0.6: a clear moderate blow laid a dozen pale discs over the open sea
            ClearVisibility   = 0.7f,    // a clear day (St Peters 0.86..1) has no mist at all
            FogVisibility     = 0.45f,   // fog (0.38) and heavy rain (0.40) have all of it
            WindResponse      = 1.6f,
            BaseDrift         = new Vector2(0.05f, 0.02f),
            Lifetime          = 7f,
            FadeIn            = 0.35f,
            FadeOut           = 0.45f,
            Size              = 6f,      // was 3.2: in fog a wisp is a wide bank of haze, not a puff
            SizeJitter        = 0.4f,
            Stretch           = 2f,      // was 5: drawn out 5:1 a wisp read as a lozenge
            Color             = new Color(0.86f, 0.92f, 0.97f, 1f),
            MaxAlpha          = 0.16f,   // was 0.22: a wider wisp at the same alpha whitens the fog
            ShoreFadeMetres   = 0.5f,
            NightFade         = 0.55f,
            MoonlightCatch    = 0.12f,
        };
    }

    /// <summary>
    /// Every tunable of the CHIMNEY-SMOKE column (rule 6). <see cref="ChimneySmoke"/> serializes an
    /// owner-editable instance. Defaults are a thin, cosy hearth plume that bends downwind.
    /// </summary>
    [System.Serializable]
    public struct ChimneySmokeConfig
    {
        [Header("Pool & emission")]
        [Tooltip("Max live smoke puffs (fixed, recycled pool — zero per-frame allocation).")]
        [Min(1)] public int MaxPuffs;
        [Tooltip("Puffs emitted per second — a thin steady wisp wants only a few.")]
        [Min(0.1f)] public float EmitPerSecond;
        [Tooltip("Seconds a puff lives (how high/far the column reaches before dissolving).")]
        [Min(0.1f)] public float Lifetime;

        [Header("Rise & bend")]
        [Tooltip("How fast a puff rises (m/s up the screen).")]
        public float RiseSpeed;
        [Tooltip("Metres of downwind bend per unit of the shared 0..1 scene wind — how far the plume leans (cohesion with grass/water).")]
        public float WindResponse;
        [Tooltip("Gentle per-puff sideways sway amplitude (m) so the column breathes, not a rigid arc.")]
        public float SwayAmp;

        [Header("Look")]
        [Tooltip("Fraction of life spent growing to full (0..1): puffs build at the flue.")]
        [Range(0f, 1f)] public float FadeIn;
        [Tooltip("Fraction of life spent shrinking away (0..1): puffs get smaller and fewer aloft.")]
        [Range(0f, 1f)] public float FadeOut;
        [Tooltip("Puff size at birth (m).")]
        [Min(0.01f)] public float StartSize;
        [Tooltip("How much a puff grows over its life (1 = none, 2 = doubles) — smoke spreads as it cools.")]
        [Min(1f)] public float Spread;
        [Tooltip("± deterministic variation in per-puff size (0..1 fraction).")]
        [Range(0f, 1f)] public float SizeJitter;
        [Tooltip("Smoke tint. A warm-grey reads as a hearth plume. It is drawn solid, with a paler step at its edge.")]
        public Color Color;
        [Tooltip("How thick the plume stands (0..1): thinner smoke is drawn in smaller puffs, never fainter ones.")]
        [Range(0f, 1f)] public float MaxAlpha;

        [Header("Day / night")]
        [Tooltip("How strongly night dims the smoke (0 = ignore time of day). Smoke usually only dims a little — the hearth burns at night too.")]
        [Range(0f, 1f)] public float NightFade;

        public static ChimneySmokeConfig Default => new ChimneySmokeConfig
        {
            MaxPuffs      = 14,
            EmitPerSecond = 3.5f,
            Lifetime      = 3.5f,
            RiseSpeed     = 1.3f,
            WindResponse  = 1.1f,
            SwayAmp       = 0.12f,
            FadeIn        = 0.2f,
            FadeOut       = 0.5f,
            StartSize     = 0.55f,
            Spread        = 2.6f,
            SizeJitter    = 0.3f,
            Color         = new Color(0.72f, 0.71f, 0.69f, 1f),
            MaxAlpha      = 0.5f,
            NightFade     = 0.35f,
        };
    }

    /// <summary>
    /// Every tunable of the GULL flock (rule 6). <see cref="GullFlock"/> serializes an owner-editable
    /// instance. The birds themselves belong to places: each <see cref="BirdHauntDef"/> says how many
    /// use it, and the schedule (<see cref="BirdHauntLibrary.Tuning"/>) says when. This is how the flock
    /// DRAWS them: a pool bound to the birds nearest the view, how they fly between places, how many of
    /// a place's birds sit, and how they look.
    ///
    /// <para><b>There is no size knob, and that is deliberate.</b> A gull is 1.40 m across at every
    /// altitude — 45 px at the project's 32 px/m — and the sheet is baked at exactly that. Height is a
    /// SCREEN OFFSET (<c>altitude x cos 40</c>, <see cref="HiddenHarbours.Core.IsoGround.HeightScale"/>),
    /// never a sprite scale, so a bird high overhead is the same 45 px with its shadow far below it
    /// rather than a giant gull crossing the camera. The old <c>Size</c> and per-bird size jitter were
    /// deleted with the placeholder flock they belonged to.</para>
    /// </summary>
    [System.Serializable]
    public struct GullConfig
    {
        // How many gulls are drawn at once is not here: it is the bird haunt library's
        // Tuning.MaxBirdsDrawn, with the other bird numbers the owner tunes.
        [Header("Flock")]
        [Tooltip("Radius (m) of the wheel the flying birds turn. 0 = the rig's own FLOCK.radius_m (6 m), " +
                 "which is what the art director tuned the wheel against.")]
        [Min(0f)] public float WheelRadiusMetres;
        [Tooltip("Seed for the wheel and for where birds choose to put down. Same seed, same flock, every run.")]
        public int Seed;
        [Tooltip("The bird this flock draws, as a bird. id: it reads that bird's entry at every place.")]
        public string SpeciesId;

        [Header("Places")]
        [Tooltip("Metres beyond the view a place still counts as near, so its birds are drawn before " +
                 "they come into frame. Match the calls' hearing margin.")]
        [Min(0f)] public float ShowMarginMetres;
        [Tooltip("Metres farther still that a near place must be before it stops counting, so a place " +
                 "at the edge of the frame does not blink in and out.")]
        [Min(0f)] public float ShowHysteresisMetres;
        [Tooltip("How often (per second, real time) the schedule places the birds and the pool is rebound.")]
        [Min(0.5f)] public float ScheduleTicksPerSecond;
        [Tooltip("How fast a gull flies between its haunt and its roost, metres per game second.")]
        [Min(0.1f)] public float CommuteSpeedMetresPerSecond;
        [Tooltip("Of the birds that sit, the share that stands on a perch when one is free near its spot (0..1).")]
        [Range(0f, 1f)] public float PerchShare;
        [Tooltip("Half-size (m) of the box around a bird's own spot that it looks in for a free perch.")]
        public Vector2 PerchSearchHalfSize;

        [Header("Cadence")]
        [Tooltip("Share of a place's birds that is DOWN on ground or water at any moment on a fine day " +
                 "(0..1). 0 = they never settle, 1 = they never fly. Birds re-decide on the rig's own " +
                 "settle_after_s. Every bird at a roost sits.")]
        [Range(0f, 1f)] public float SettledFraction;
        [Tooltip("Share that sits in thick fog: the birds that stay mostly sit it out.")]
        [Range(0f, 1f)] public float FogSettledFraction;
        [Tooltip("Share that sits in a gale: the few that stay at a sheltered place stand on their feet.")]
        [Range(0f, 1f)] public float GaleSettledFraction;

        [Header("Look")]
        [Tooltip("Metres the whole wheel is skewed downwind on the shared breeze (the flock rides it).")]
        public float WindDrift;
        [Tooltip("Gull tint, multiplied over the sheet. White leaves the baked art alone.")]
        public Color Color;
        [Tooltip("Peak opacity (0..1) before day/night scales it.")]
        [Range(0f, 1f)] public float MaxAlpha;

        [Header("Day / night")]
        [Tooltip("How strongly night dims the gulls (0 = ignore). The schedule sends them to their " +
                 "roosts at night, so this should DIM, not erase.")]
        [Range(0f, 1f)] public float NightFade;

        public static GullConfig Default => new GullConfig
        {
            WheelRadiusMetres           = 0f,
            Seed                        = 7,
            SpeciesId                   = "bird.herring_gull",
            ShowMarginMetres            = 15f,
            ShowHysteresisMetres        = 5f,
            ScheduleTicksPerSecond      = 4f,
            CommuteSpeedMetresPerSecond = 9f,
            PerchShare                  = 0.5f,
            PerchSearchHalfSize         = new Vector2(4f, 3f),
            SettledFraction             = 0.35f,
            FogSettledFraction          = 0.8f,
            GaleSettledFraction         = 1f,
            WindDrift                   = 1.0f,
            Color                       = Color.white,
            MaxAlpha                    = 1f,
            NightFade                   = 0.6f,
        };
    }

    /// <summary>
    /// Every tunable of the DUST-MOTE / pollen effect (rule 6). <see cref="DustMotes"/> serializes an
    /// owner-editable instance. Defaults are tiny specks drifting by day that fade away after dark.
    /// </summary>
    [System.Serializable]
    public struct DustMoteConfig
    {
        [Header("Pool & area")]
        [Tooltip("Max live motes (fixed, recycled pool).")]
        [Min(1)] public int MaxMotes;
        [Tooltip("Half-size (m) of the area, centred on the camera, motes fill.")]
        public Vector2 AreaHalfSize;

        [Header("Drift & life")]
        [Tooltip("Metres of drift per unit of the shared 0..1 scene wind — motes carry on the breeze.")]
        public float WindResponse;
        [Tooltip("A slow own-drift (m/s).")]
        public Vector2 BaseDrift;
        [Tooltip("Bob (rise/fall) amplitude (m) so motes hang and shimmer rather than falling.")]
        public float BobAmp;
        [Tooltip("How fast a mote bobs (rad/s).")]
        public float BobSpeed;
        [Tooltip("Seconds a mote lives.")]
        [Min(0.1f)] public float Lifetime;
        [Tooltip("Fraction of life fading IN (0..1).")]
        [Range(0f, 1f)] public float FadeIn;
        [Tooltip("Fraction of life fading OUT (0..1).")]
        [Range(0f, 1f)] public float FadeOut;

        [Header("Look")]
        [Tooltip("Mote size (m) — keep tiny.")]
        [Min(0.005f)] public float Size;
        [Tooltip("± deterministic size variation (0..1 fraction).")]
        [Range(0f, 1f)] public float SizeJitter;
        [Tooltip("Mote tint. A warm pale fleck catches the sun.")]
        public Color Color;
        [Tooltip("Peak opacity (0..1) before life + day/night scale it. Keep low — motes are barely there.")]
        [Range(0f, 1f)] public float MaxAlpha;

        [Header("Day / night")]
        [Tooltip("How strongly night kills the motes (1 = gone in full dark — sunbeam motes only show by day).")]
        [Range(0f, 1f)] public float NightFade;

        public static DustMoteConfig Default => new DustMoteConfig
        {
            MaxMotes     = 24,
            AreaHalfSize = new Vector2(10f, 7f),
            WindResponse = 0.8f,
            BaseDrift    = new Vector2(0.03f, 0.0f),
            BobAmp       = 0.25f,
            BobSpeed     = 0.6f,
            Lifetime     = 9f,
            FadeIn       = 0.25f,
            FadeOut      = 0.3f,
            Size         = 0.09f,
            SizeJitter   = 0.5f,
            Color        = new Color(1f, 0.97f, 0.85f, 1f),
            MaxAlpha     = 0.35f,
            NightFade    = 1f,
        };
    }

    /// <summary>
    /// Every tunable of the FALLING-RAIN effect (rule 6) — short vertical streaks that fall over the sea when
    /// the deterministic weather drives up the chop AND drops the visibility (a squall). <see cref="RainEmitter"/>
    /// serializes an owner-editable instance. There is NO precipitation signal in the sim, so rain is DERIVED
    /// art-only from sea-state + visibility via <see cref="AmbientParticleMath.RainIntensity"/> (no sim/save
    /// change). Rain is an OCCASIONAL SQUALL: it needs BOTH genuine low visibility (real murk) AND real chop,
    /// so a clear or lightly-choppy night stays DRY.
    ///
    /// <para><b>Dialled ON (the 2026-07-31 activation pass).</b> The owner ratified the weather look-target
    /// (<c>docs/design/weather-rendering.md</c>), so the LOOK knobs (<see cref="MaxDrops"/>,
    /// <see cref="MaxAlpha"/>) now ship at values a squall actually READS at, instead of the placeholder
    /// dial-it-in-later ones. The INTENSITY MAPPING is untouched: <see cref="BaselineIntensity"/> stays 0 and
    /// all three onsets keep their shipped values, so the two-onset dryness (the 2026-07-05 owner-playtest fix
    /// — a rough-but-CLEAR night must NOT rain) is unchanged. Both look knobs scale WITH the derived intensity,
    /// so they only raise the ceiling at a real squall; they cannot make a clear or calm day wet.</para>
    ///
    /// <para>NOTE: these intensity onsets MUST stay in lockstep with <see cref="WaterSurface"/>'s serialized
    /// rain-shape floats so the surface RINGS and the falling DROPS share the one derivation.</para>
    /// </summary>
    [System.Serializable]
    public struct RainConfig
    {
        [Header("Pool & area")]
        [Tooltip("Max live rain drops (the pool is fixed and recycled — zero per-frame allocation). Rule 7 budget " +
                 "cap AND the density dial: spawn rate is MaxDrops/Lifetime × intensity, so the pool size IS the " +
                 "on-screen streak count at a full downpour (and intensity × that at a lesser squall).")]
        [Min(1)] public int MaxDrops;
        [Tooltip("Half-size (m) of the area, centred on the camera, rain falls within (x = across, y = up/down).")]
        public Vector2 AreaHalfSize;

        [Header("Intensity (derived — an occasional squall needs murk AND chop)")]
        [Tooltip("Baseline rain on a clear, glassy day (0..1). KEEP AT 0: any nonzero baseline rains on a clear, " +
                 "glassy day, which is the exact 2026-07-05 owner complaint. Dial the LOOK (MaxDrops / MaxAlpha), " +
                 "not this.")]
        [Range(0f, 1f)] public float BaselineIntensity;
        [Tooltip("How much HIGHER sea-state (above the onset) drives the rain — the main knob.")]
        [Range(0f, 2f)] public float SeaStateWeight;
        [Tooltip("Visibility (0..1) AT/ABOVE which there is NO rain — clear/lightly-hazy air stays dry. Rain " +
                 "only begins as visibility falls BELOW this. Higher = rain needs less murk to start.")]
        [Range(0f, 1f)] public float VisOnset;
        [Tooltip("Visibility (0..1) AT/BELOW which the murk gate is fully OPEN (real murk). Must be < VisOnset.")]
        [Range(0f, 1f)] public float VisFull;
        [Tooltip("Sea-state (0..1) AT/BELOW which the sea is too near-glassy to rain even in thick murk.")]
        [Range(0f, 1f)] public float SeaOnset;

        [Header("Fall & slant")]
        [Tooltip("How fast a drop falls (m/s DOWN the screen). Rain is fast — this is the streak's speed.")]
        [Min(0.1f)] public float FallSpeed;
        [Tooltip("Metres of sideways SLANT per m/s of the REAL sim wind — so a gale visibly slants the rain " +
                 "(reads the sim WindVector directly for m/s, not the normalised 0..1 shader wind).")]
        public float WindResponse;
        [Tooltip("Length (m) of a rain streak — the vertical extent of the drop sprite before slant stretches it.")]
        [Min(0.01f)] public float Length;

        [Header("Look")]
        [Tooltip("Rain streak width scale (m) — keep thin; the sprite is a short vertical line.")]
        [Min(0.01f)] public float Size;
        [Tooltip("Seconds a drop lives before it is recycled (roughly how long it takes to cross the field).")]
        [Min(0.1f)] public float Lifetime;
        [Tooltip("Fraction of life spent fading IN (0..1) — drops ease in near the top.")]
        [Range(0f, 1f)] public float FadeIn;
        [Tooltip("Fraction of life spent fading OUT (0..1) — drops fade near the bottom.")]
        [Range(0f, 1f)] public float FadeOut;
        [Tooltip("Rain tint. A cool pale streak reads as rain over the water; alpha is driven by life + intensity " +
                 "+ day/night. Deliberately DESATURATED (the restrained salt-stained North Atlantic identity, " +
                 "art bible §4.2) and matched to the water shader's _RainRingColor so streaks and rings agree.")]
        public Color Color;
        [Tooltip("Peak opacity at FULL intensity (0..1) before the life envelope + day/night scale it. A real " +
                 "squall runs at ~0.1-0.45 intensity, so the streaks you actually see sit well under this.")]
        [Range(0f, 1f)] public float MaxAlpha;

        [Header("Day / night")]
        [Tooltip("How strongly night dims the rain (0 = ignore time of day, 1 = tracks the light exactly). " +
                 "Rain keeps falling at night, so a low fade reads true.")]
        [Range(0f, 1f)] public float NightFade;
        [Tooltip("How faintly the rain catches MOONLIGHT at night so a downpour never blacks out entirely (0..1 floor).")]
        [Range(0f, 1f)] public float MoonlightCatch;

        public static RainConfig Default => new RainConfig
        {
            // LOOK (the 2026-07-31 activation): 160 drops = the on-screen streak count at a full downpour, so a
            // realistic squall (intensity ~0.27) shows ~43 streaks across the 32x20m field — a rain you can read,
            // not the ~17 the placeholder 64 gave. One shared sprite + material, fixed pool, no per-frame alloc:
            // 160 thin streaks are ~1% extra transparent fill over the field (rule 7, mobile-portable).
            MaxDrops          = 160,
            AreaHalfSize      = new Vector2(16f, 10f),
            // INTENSITY MAPPING — UNCHANGED by the activation, deliberately. Baseline 0 + the two onsets are the
            // 2026-07-05 owner-playtest fix (clear/light days stay DRY). Retune the LOOK, never these; and if
            // these ever DO move, move WaterSurface's twin rain-shape floats with them (rings <-> drops lockstep).
            BaselineIntensity = 0f,      // a clear, glassy day rains NOTHING — never dial this up
            SeaStateWeight    = 1.0f,
            VisOnset          = 0.65f,   // clear/lightly-hazy air (vis >= 0.65) → NO rain
            VisFull           = 0.40f,   // murk gate fully open once visibility falls to 0.40
            SeaOnset          = 0.30f,   // near-glass (sea <= 0.30) → no rain even in murk
            FallSpeed         = 14f,
            WindResponse      = 0.9f,    // was 0.35: a gale's streaks read as straight needles; now they lean with it
            Length            = 0.9f,
            Size              = 0.06f,
            Lifetime          = 1.6f,
            FadeIn            = 0.15f,
            FadeOut           = 0.25f,
            // Kept as shipped: already the restrained desaturated blue-grey the look-target's palette caveat asks
            // for (NOT the reference demo's saturated look), and it matches the shader's _RainRingColor.
            Color             = new Color(0.78f, 0.85f, 0.92f, 1f),
            MaxAlpha          = 0.7f,    // peak at a FULL downpour; a real squall lands ~0.07-0.32 after intensity
            NightFade         = 0.25f,
            MoonlightCatch    = 0.1f,
        };
    }

    /// <summary>
    /// The LIP SPRAY (ADR 0040 rev 3): torn puffs thrown shoreward off a PLUNGING breaker as its crest
    /// arrives — <see cref="SurfSprayEmitter"/>. Ships ON: a burst exists only live, so no plate can
    /// judge it; the three gates are the bore's own quantities and keep it off every spilling beach and
    /// off every ledge between bores.
    ///
    /// <para><b>The master intensity is NOT in this struct</b> — it is
    /// <c>GameConfig.SurfSprayIntensity</c>, so the owner has a dial. See the note at "The event".</para>
    /// </summary>
    [Serializable]
    public struct SurfSprayConfig
    {
        [Header("Pool & probes")]
        [Tooltip("Max live puffs (a fixed, recycled pool — zero per-frame allocation). Rule 7 budget cap.")]
        [Min(1)] public int MaxWisps;
        [Tooltip("The n×n probe lattice over the camera frame that reads the bore (SurfAt) a few times a second.")]
        [Range(4, 24)] public int ProbeCells;
        [Tooltip("How often (Hz) the lattice is re-read. The bore beats at a few seconds; 10 Hz follows it.")]
        [Min(0.5f)] public float ProbeHz;
        [Header("The event")]
        // ⚠️ THE MASTER IS NOT HERE. It lives on GameConfig (SurfSprayIntensityOffset → the resolved
        // GameConfig.SurfSprayIntensity), because this struct is only ever serialized on a host the
        // emitter creates at runtime — so a value here is a CODE default the owner can never reach, which
        // is the whole complaint rule 6 exists to answer. Asked for at #699's review.
        [Tooltip("The PLUNGING gate on Battjes' weight (0..1): below it the bed spills and throws no lip.")]
        [Range(0f, 1f)] public float PlungingGate;
        [Tooltip("The ARRIVAL gate on the bore's pulse (0..1): the lip throws AT the crest, not all through the beat.")]
        [Range(0f, 1f)] public float BoreGate;
        [Tooltip("The whitewater floor (0..1): a bore that has died throws nothing.")]
        [Range(0f, 1f)] public float WhitewaterGate;
        [Tooltip("Puffs per second per probe cell at full weight, before Intensity.")]
        public float WispsPerSecondPerCell;
        [Header("Launch")]
        [Tooltip("Launch speed as a multiple of the bore's own speed sqrt(g·d) — a deep ledge flings, the last centimetres barely lift.")]
        public float LaunchSpeedPerBoreSpeed;
        [Tooltip("Half-angle (degrees) of the shoreward fan a lip tears across.")]
        public float SpreadDegrees;
        [Header("Look")]
        [Min(0.1f)] public float Lifetime;
        [Range(0f, 1f)] public float FadeIn;
        [Range(0f, 1f)] public float FadeOut;
        [Min(0.01f)] public float Size;
        [Range(0f, 1f)] public float SizeJitter;
        public Color Color;
        [Range(0f, 1f)] public float MaxAlpha;
        [Header("Day / night")]
        [Range(0f, 1f)] public float NightFade;
        [Range(0f, 1f)] public float MoonlightCatch;

        public static SurfSprayConfig Default => new SurfSprayConfig
        {
            MaxWisps               = 48,
            ProbeCells             = 12,
            ProbeHz                = 10f,
            PlungingGate           = 0.25f,  // past the spilling regime
            BoreGate               = 0.7f,   // the crest's arrival, not the whole pulse
            WhitewaterGate         = 0.3f,
            WispsPerSecondPerCell  = 8f,
            LaunchSpeedPerBoreSpeed = 1.3f,
            SpreadDegrees          = 30f,
            Lifetime               = 0.7f,
            FadeIn                 = 0.15f,
            FadeOut                = 0.5f,
            Size                   = 0.55f,
            SizeJitter             = 0.4f,
            Color                  = new Color(0.95f, 0.97f, 1f, 1f),
            MaxAlpha               = 0.8f,
            NightFade              = 0.5f,
            MoonlightCatch         = 0.25f,
        };
    }

    /// <summary>
    /// Every tunable of the wind-blown SPRAY effect (rule 6) — small torn puffs FLUNG off the wave crests and
    /// streaking DOWNWIND once the sea starts to whitecap. <see cref="SprayEmitter"/> serializes an
    /// owner-editable instance. Spray is DERIVED art-only from the ONE sea-state axis via
    /// <see cref="AmbientParticleMath.SprayIntensity"/> — a threshold gate: a glassy or gently rippled sea
    /// throws nothing, then past the whitecap onset spray comes on sharply into a gale (no sim/save change).
    /// Unlike falling rain, spray reads the ONE mood axis (sea-state), and it launches at a SPEED proportional
    /// to the real wind magnitude in m/s (a gale flings it hard, a breeze barely lifts it). Defaults ship the
    /// feature OFF (<see cref="BaselineIntensity"/> 0, and spray only appears once the sea crosses the whitecap
    /// threshold) so a calm day stays spray-free until the owner dials it in.
    /// </summary>
    [System.Serializable]
    public struct SprayConfig
    {
        [Header("Pool & area")]
        [Tooltip("Max live spray wisps (the pool is fixed and recycled — zero per-frame allocation). Rule 7 budget cap.")]
        [Min(1)] public int MaxWisps;
        [Tooltip("Half-size (m) of the area, centred on the camera, spray launches within (x = across, y = up/down).")]
        public Vector2 AreaHalfSize;

        [Header("Intensity (derived — the whitecapping gate)")]
        [Tooltip("Baseline spray on a calm sea (0..1). DEFAULT 0 = feature OFF until you dial it in.")]
        [Range(0f, 1f)] public float BaselineIntensity;
        [Tooltip("How much a WHITECAPPING sea (past the onset) drives the spray — the main knob.")]
        [Range(0f, 2f)] public float SeaStateWeight;
        [Tooltip("The WHITECAP ONSET (0..1 sea-state): below this the sea is unbroken and throws NO spray; " +
                 "past it spray comes on steeply. The threshold at which the crests start to break.")]
        [Range(0f, 1f)] public float SeaStateThreshold;

        [Header("Launch & drift")]
        [Tooltip("Launch SPEED (m/s of initial burst) per m/s of the REAL sim wind — so a gale flings spray hard " +
                 "and a breeze barely lifts it (reads the sim WindVector for m/s, not the normalised 0..1 wind).")]
        public float LaunchSpeedPerWind;
        [Tooltip("Metres of extra sustained DOWNWIND drift per m/s of the sim wind — the tail that streaks the " +
                 "torn puff off downwind after the launch burst.")]
        public float DownwindDrift;

        [Header("Look")]
        [Tooltip("Seconds a spray wisp lives before it is recycled (short — a torn puff, not a lingering cloud).")]
        [Min(0.1f)] public float Lifetime;
        [Tooltip("Spray wisp size (m) — a small torn puff.")]
        [Min(0.01f)] public float Size;
        [Tooltip("Fraction of life spent fading IN (0..1) — spray bursts in fast off the crest.")]
        [Range(0f, 1f)] public float FadeIn;
        [Tooltip("Fraction of life spent fading OUT (0..1) — spray thins as it is carried downwind.")]
        [Range(0f, 1f)] public float FadeOut;
        [Tooltip("Spray tint. A cool near-white reads as torn foam over the water; alpha is driven by life + intensity + day/night.")]
        public Color Color;
        [Tooltip("Peak opacity at full intensity (0..1) before the life envelope + day/night scale it.")]
        [Range(0f, 1f)] public float MaxAlpha;

        [Header("Day / night")]
        [Tooltip("How strongly night dims the spray (0 = ignore time of day, 1 = tracks the light exactly). " +
                 "Spray keeps flying in a night gale, so a low fade reads true.")]
        [Range(0f, 1f)] public float NightFade;
        [Tooltip("How faintly the spray catches MOONLIGHT at night so a night gale's spray never blacks out entirely (0..1 floor).")]
        [Range(0f, 1f)] public float MoonlightCatch;

        public static SprayConfig Default => new SprayConfig
        {
            MaxWisps           = 48,
            AreaHalfSize       = new Vector2(16f, 10f),
            BaselineIntensity  = 0f,     // feature OFF by default — no spray until the sea whitecaps
            SeaStateWeight     = 1.0f,
            SeaStateThreshold  = 0.55f,  // the whitecap onset — calm/light chop stays spray-free
            LaunchSpeedPerWind = 0.4f,   // m/s of launch burst per m/s of sim wind (a gale flings hard)
            DownwindDrift      = 0.25f,
            Lifetime           = 1.1f,
            Size               = 0.5f,
            FadeIn             = 0.12f,
            FadeOut            = 0.4f,
            Color              = new Color(0.9f, 0.94f, 0.97f, 1f),
            MaxAlpha           = 0.45f,
            NightFade          = 0.25f,
            MoonlightCatch     = 0.1f,
        };
    }
}
