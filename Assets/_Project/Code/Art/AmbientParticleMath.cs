using UnityEngine;

namespace HiddenHarbours.Art
{
    public enum SnowKind { None, Flurries, Steady, Blowing, Blizzard }

    /// <summary>
    /// The PURE, deterministic maths behind every LIVING-COAST AMBIENT particle (sea mist, chimney smoke,
    /// gulls, dust motes). Like <see cref="WaterSurface"/> / <see cref="DayNightMath"/> /
    /// <see cref="GrassWindBridge.WindToShaderVector"/> the feel-math lives here as <b>pure, side-effect-free,
    /// EditMode-testable</b> functions of their inputs so the spawn/drift/lifecycle/day-night curves can be
    /// verified headless (CLAUDE.md rule 5) and the MonoBehaviour shells stay thin.
    ///
    /// <para><b>Determinism (rule 5).</b> All "random-ish" variation comes from a stable integer hash
    /// (<see cref="Hash01"/>), never <see cref="System.Random"/>, so identical inputs reproduce identical
    /// motion — and crucially these drive NO simulation and save NOTHING; they are visual only. Cosmetic
    /// motion may read <c>Time</c>/the clock and the hash for variety, which is allowed for VFX.</para>
    ///
    /// <para><b>Shared-wind cohesion.</b> The ambient particles read the SAME wind the grass and water read
    /// — published as the global <c>_WindWorld</c> by <see cref="GrassWindBridge"/> (direction · 0..1
    /// strength) and/or sampled from <see cref="HiddenHarbours.Core.GameServices.Environment"/> — so a gust
    /// drifts the mist, bends the smoke, and pushes the gulls the SAME way it leans the grass and ruffles the
    /// sea. The day/night look reads the global <c>_DayNightTint</c> so everything dims/warms together at
    /// dusk (mist faintly catches moonlight, motes fade after dark).</para>
    /// </summary>
    public static class AmbientParticleMath
    {
        public static SnowKind SnowMode(Core.DailySnow snow, float rain, float wind, in Core.SnowfallSettings look)
        {
            if (snow.Cover <= 0 || snow.Thaw) return SnowKind.None;
            if (rain > 0 && rain >= look.BlizzardRain && wind >= look.BlizzardWind) return SnowKind.Blizzard;
            if (wind >= look.BlowingWind && snow.Cover >= look.LooseCover) return SnowKind.Blowing;
            if (rain <= 0) return SnowKind.None;
            return rain < look.SteadyRain ? SnowKind.Flurries : SnowKind.Steady;
        }

        // ==== deterministic hash (no System.Random — rule 5) ==============================================

        /// <summary>A stable 0..1 hash of a uint (the per-particle jitter source). Same avalanche as the
        /// wake's so the two systems share a proven, allocation-free integer hash. Deterministic, no RNG.</summary>
        public static float Hash01(uint x)
        {
            x ^= x >> 16; x *= 0x7feb352du;
            x ^= x >> 15; x *= 0x846ca68bu;
            x ^= x >> 16;
            return (x & 0xFFFFFF) / (float)0x1000000;   // 24-bit mantissa → [0,1)
        }

        /// <summary>A stable 0..1 hash of two ints (e.g. a particle index + a salt) → folded into
        /// <see cref="Hash01"/>. Lets each particle pull several decorrelated values without RNG.</summary>
        public static float Hash01(int index, int salt)
        {
            unchecked
            {
                uint h = (uint)(index * 374761393 + salt * 668265263 + 0x9E3779B1);
                return Hash01(h);
            }
        }

        // ==== life curve (fade in, hold, fade out) ========================================================

        /// <summary>Normalised life 0..1 (0 = just born, 1 = at end of lifetime). Pure + static.</summary>
        public static float Life01(float age, float lifetime)
            => lifetime <= 0f ? 1f : Mathf.Clamp01(age / lifetime);

        /// <summary>
        /// A soft "fade in then fade out" opacity envelope over a particle's life: ramps 0→1 across the first
        /// <paramref name="fadeIn01"/> of life, holds at 1, then ramps 1→0 across the last
        /// <paramref name="fadeOut01"/> of life. So a wisp/puff appears gently, lives, and dissolves rather
        /// than popping in or snapping off. Smoothstepped on each ramp for a soft shoulder. Clamped, NaN-safe,
        /// and 0 at both endpoints (life 0 and 1) so a particle is invisible exactly at birth and death. Pure.
        /// </summary>
        public static float LifeEnvelope(float life01, float fadeIn01, float fadeOut01)
        {
            float t = Mathf.Clamp01(life01);
            float fin = Mathf.Clamp(fadeIn01, 0f, 1f);
            float fout = Mathf.Clamp(fadeOut01, 0f, 1f);

            float rampIn = fin <= 1e-4f ? 1f : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / fin));
            float rampOut = fout <= 1e-4f ? 1f : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - t) / fout));
            return Mathf.Clamp01(rampIn * rampOut);
        }

        // ==== drift integration (shared wind + own velocity) ==============================================

        /// <summary>
        /// Advance a drifting particle's position one tick: <c>pos += (ownVel + wind · windResponse) · dt</c>.
        /// The wind term is the SAME shared wind the grass/water read, scaled by <paramref name="windResponse"/>
        /// (m/s of drift per unit of the 0..1 shader wind) so a wisp/mote carries downwind in step with the
        /// scene. Pure + static (the drift the tests pin).
        /// </summary>
        public static Vector2 Drift(Vector2 pos, Vector2 ownVel, Vector2 wind, float windResponse, float dt)
            => pos + (ownVel + wind * windResponse) * Mathf.Max(0f, dt);

        // ==== sea-mist density response (visibility / sea-state up the mist) ===============================

        /// <summary>
        /// A 0..1 "mist intensity" the sea mist scales its spawn-rate + opacity by, folding the live sea mood:
        /// <list type="bullet">
        /// <item><description>LOW visibility (fog) → MORE mist: <c>(1 - visibility)</c> weighted by
        /// <paramref name="fogWeight"/>.</description></item>
        /// <item><description>HIGHER sea-state (spray/whitecaps kicking up) → MORE mist: the CONTINUOUS
        /// <c>EnvironmentSample.SeaState01</c> axis weighted by <paramref name="seaStateWeight"/> — smooth
        /// in the wind, so the mist thickens gradually instead of stepping at an enum band
        /// edge.</description></item>
        /// </list>
        /// Always at least <paramref name="baseline"/> so there is a faint ambient shimmer even on a clear,
        /// glassy day (subtle by default, as briefed). Clamped 0..1. Pure + static. Mirrors the wake's
        /// <c>SeaStateRoughness</c> linear scale so mist thickens exactly when the sea does.
        /// </summary>
        public static float MistIntensity(float visibility, float seaState01,
                                          float baseline, float fogWeight, float seaStateWeight)
        {
            float fog = Mathf.Clamp01(1f - Mathf.Clamp01(visibility));
            float sea = Mathf.Clamp01(seaState01);
            float extra = fog * Mathf.Max(0f, fogWeight) + sea * Mathf.Max(0f, seaStateWeight);
            return Mathf.Clamp01(Mathf.Clamp01(baseline) + extra);
        }

        /// <summary>
        /// The share of a sea-mist wisp's opacity it keeps where the water is <paramref name="depthMetres"/>
        /// deep (water level minus the ground there, <c>TidalExposure.WaterDepth</c>): none at or above the
        /// waterline, rising linearly to all of it at <paramref name="shoreFadeMetres"/> deep. Sea mist is drawn
        /// over the sea, never over grass, sand or roofs. A NaN depth reads as dry; +infinity (no ground known)
        /// keeps the whole wisp. Pure + static.
        /// </summary>
        public static float MistOverWater01(float depthMetres, float shoreFadeMetres)
        {
            if (float.IsNaN(depthMetres) || depthMetres <= 0f) return 0f;
            if (shoreFadeMetres <= 0f) return 1f;
            return Mathf.Clamp01(depthMetres / shoreFadeMetres);
        }

        /// <summary>
        /// How much sea mist the air allows: 1 at or below <paramref name="fogVisibility"/>, 0 at or above
        /// <paramref name="clearVisibility"/>, a smoothstep between. A clear day has no mist at all, so the
        /// baseline and the sea-state share only shape a mist the weather has already called for.
        /// Degenerate bounds (clear at or below fog) read as a hard cut at <paramref name="clearVisibility"/>.
        /// </summary>
        public static float MistFogGate(float visibility, float fogVisibility, float clearVisibility)
        {
            if (clearVisibility <= fogVisibility) return visibility < clearVisibility ? 1f : 0f;
            float t = Mathf.Clamp01((clearVisibility - visibility) / (clearVisibility - fogVisibility));
            return t * t * (3f - 2f * t);
        }

        /// <summary>
        /// The angle (degrees, counter-clockwise from +x) a sea-mist wisp is drawn along: the wind it rides,
        /// or its own slow creep <paramref name="baseDrift"/> when the air is dead, or +x when both are zero.
        /// The wisp's length lies on this line, so drawn-out wisps read as haze blowing over the water.
        /// </summary>
        public static float MistAlongWindDegrees(Vector2 wind, Vector2 baseDrift)
        {
            const float Dead = 1e-6f;
            Vector2 d = wind.sqrMagnitude > Dead ? wind : baseDrift;
            return d.sqrMagnitude > Dead ? Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg : 0f;
        }

        // Match the water shader's floor(worldXY * ppu) cells. Snap the lower corner, then put the
        // centre pivot back. Even and odd sprite dimensions need different centre phases.
        public const int RainPpu = 32;

        public static Vector2 RainSpriteCentre(Vector2 position, int columns, int rows)
        {
            Vector2 half = new Vector2(columns, rows) * 0.5f;
            Vector2 corner = position * RainPpu - half;
            return (new Vector2(Mathf.Floor(corner.x + 0.5f), Mathf.Floor(corner.y + 0.5f)) + half) / RainPpu;
        }

        // Restore a share of the opacity lost when a streak is drawn one cell wide.
        // Wide squall streaks already have more opacity, so they get less of a lift.
        public static float RainStreakInk(float widthPx, float contrast)
        {
            if (widthPx <= 0f) return 0f;
            float ink = widthPx / (1f + widthPx);
            return Mathf.Lerp(ink, 1f, contrast);
        }

        // Signed travel from tail to head, at most one column per row so the stroke stays connected.
        public static int RainRun(Vector2 velocity, int rows)
        {
            if (rows <= 1 || velocity.y >= 0f) return 0;
            return Mathf.RoundToInt(Mathf.Clamp(velocity.x / -velocity.y, -1f, 1f) * (rows - 1));
        }

        // ==== rain intensity (a squall = chop kicked up AND the light gone murky) ==========================

        /// <summary>
        /// A 0..1 "rain intensity" the FALLING rain scales its spawn-rate + opacity by — and the SHARED source
        /// of truth the water-shader pass reads for surface rain-rings, so the drops and the rings always agree.
        /// Rain is DERIVED, art-only: there is NO precipitation signal in the sim, so we read an OCCASIONAL
        /// SQUALL off the two mood axes the environment already publishes (both pure functions of
        /// <c>(worldSeed, gameTime)</c> — no save, no determinism concern). A squall needs BOTH a genuinely
        /// murky sky AND real chop — TWO onsets, not a leaky linear gate — so the ordinary Moderate sea on a
        /// clear night stays DRY (the owner-playtest fix: rain was constant because a rough-ish sea alone
        /// leaked ~40% of the drive through the old gate even in perfectly clear air):
        /// <list type="bullet">
        /// <item><description>MURK GATE (the hard requirement) — driven by visibility: <c>murk</c> is 0 while
        /// the air is clear (visibility ≥ <paramref name="visOnset"/>) so a clear or lightly-hazy night rains
        /// NOTHING, then ramps smoothly to 1 as visibility FALLS to <paramref name="visFull"/> (real murk).
        /// A rough-but-clear sea is a blustery BRIGHT day, not a downpour.</description></item>
        /// <item><description>SEA-STATE ONSET (the gentle driver) — <c>seaband</c> is 0 on near-glassy water
        /// (sea-state ≤ <paramref name="seaOnset"/>) and ramps to 1 at a full gale, so even in thick murk a
        /// calm sea rains nothing.</description></item>
        /// </list>
        /// So <c>intensity = clamp01(baseline + seaStateWeight · seaband · murk)</c> — rain only emerges where
        /// the two onsets OVERLAP (real chop AND real murk), i.e. a genuine squall. Monotonic non-decreasing in
        /// sea-state (above the onset), non-decreasing as visibility FALLS (into the gate), ~<paramref name="baseline"/>
        /// on a glassy clear day (default baseline 0 = the feature is OFF until the owner dials it in). Clamped
        /// 0..1. Pure + static — the intensity the tests pin and the shader shares. No RNG (rule 5).
        /// </summary>
        /// <param name="visibility">0..1 air clarity (1 = crystal clear, 0 = thick murk). LOW visibility opens the murk gate.</param>
        /// <param name="seaState01">0..1 continuous sea-state (the chop). The gentle driver, above its onset.</param>
        /// <param name="baseline">0..1 rain floor on a clear glassy day (default 0 = feature OFF).</param>
        /// <param name="seaStateWeight">How much the sea-state (above its onset) drives the rain — the main knob.</param>
        /// <param name="visOnset">Visibility at/above which there is NO rain (the gate is shut). Rain begins only as visibility falls BELOW this.</param>
        /// <param name="visFull">Visibility at/below which the murk gate is fully OPEN (must be &lt; <paramref name="visOnset"/>).</param>
        /// <param name="seaOnset">Sea-state at/below which the sea is too glassy to rain even in murk.</param>
        public static float RainIntensity(float visibility, float seaState01,
                                          float baseline, float seaStateWeight,
                                          float visOnset, float visFull, float seaOnset)
        {
            float vis = Mathf.Clamp01(visibility);
            float sea = Mathf.Clamp01(seaState01);
            // CAUTION: Unity's Mathf.SmoothStep(a, b, t) is a smooth LERP from a to b by t — it is NOT the
            // HLSL smoothstep(edge0, edge1, x) EDGE GATE this maths needs (that was the leak: a lerp left a
            // ~0.30 floor at glass and ~0.40 in clear air). Use the explicit SmoothGate helper below.
            // MURK GATE: 0 while the air is clear (vis >= visOnset), ramping to 1 as visibility FALLS to visFull.
            float murk = 1f - SmoothGate(Mathf.Clamp01(visFull), Mathf.Clamp01(visOnset), vis);
            // SEA-STATE ONSET: 0 on near-glass (sea <= seaOnset), ramping to 1 at a full gale.
            float seaband = SmoothGate(Mathf.Clamp01(seaOnset), 1f, sea);
            float driven = Mathf.Max(0f, seaStateWeight) * seaband * murk;
            return Mathf.Clamp01(Mathf.Clamp01(baseline) + driven);
        }

        /// <summary>HLSL-style smoothstep EDGE GATE (Unity's <c>Mathf.SmoothStep</c> is a lerp, NOT this):
        /// 0 at/below <paramref name="edge0"/>, 1 at/above <paramref name="edge1"/>, a smooth 3t²−2t³ ramp
        /// between. Requires edge0 &lt; edge1 (guards a zero/negative span). Pure + deterministic.</summary>
        private static float SmoothGate(float edge0, float edge1, float x)
        {
            float span = edge1 - edge0;
            if (span <= 1e-6f) return x >= edge1 ? 1f : 0f;
            float t = Mathf.Clamp01((x - edge0) / span);
            return t * t * (3f - 2f * t);
        }

        // ==== spray intensity (a whitecapping sea flings torn spray off the crests) =========================

        /// <summary>
        /// A 0..1 "spray intensity" the wind-blown SPRAY emitter scales its spawn-rate + opacity by — a
        /// scene-level "is the sea whitecapping?" gate. Spray is DERIVED, art-only and, unlike the falling rain,
        /// keys off ONE axis: the sea-state. Whitecaps (and the torn spray they throw) are a THRESHOLD
        /// phenomenon — a glassy or gently rippled sea throws no spray at all, then past a wind/sea-state onset
        /// the crests start to break and spray is flung hard and rising fast into a gale. Since the real
        /// per-pixel wave crest-factor lives GPU-side (the shader whitecaps of ADR 0018 B1), the particle lane
        /// uses the scene-level <c>EnvironmentSample.SeaState01</c> axis as its whitecapping proxy so the
        /// scene-wide spray and the on-crest shader foam agree on WHEN the sea is breaking.
        /// <list type="bullet">
        /// <item><description>BELOW <paramref name="threshold"/> (calm → light chop) the gate is ~0: no spray,
        /// so a glassy or breezy-but-unbroken sea stays clean.</description></item>
        /// <item><description>PAST <paramref name="threshold"/> it ramps up STEEPLY (smootherstep across the
        /// remaining <c>[threshold, 1]</c> band) so spray comes on sharply as the sea starts to break and keeps
        /// building to a gale, weighted by <paramref name="seaStateWeight"/>.</description></item>
        /// </list>
        /// So spray = <c>baseline + seaStateWeight · onset(seaState01, threshold)</c> where <c>onset</c> is 0
        /// below the threshold and a steep smootherstep 0→1 above it. Monotonic non-decreasing in sea-state,
        /// ~<paramref name="baseline"/> on a calm sea (default baseline 0 = OFF until the owner dials it in),
        /// clamped 0..1. Pure + static — no RNG (rule 5), the intensity the tests pin.
        /// </summary>
        public static float SprayIntensity(float seaState01, float baseline, float seaStateWeight, float threshold)
        {
            float sea = Mathf.Clamp01(seaState01);
            float th = Mathf.Clamp01(threshold);
            // Onset: 0 at/below the whitecap threshold, a steep smootherstep to 1 across the band above it. If
            // the threshold is pinned at 1 there is no band left, so the onset is simply 0 (never whitecaps).
            float band = 1f - th;
            float onset;
            if (band <= 1e-4f)
            {
                onset = 0f;
            }
            else
            {
                float t = Mathf.Clamp01((sea - th) / band);           // 0 at the threshold, 1 at a full gale
                onset = t * t * t * (t * (t * 6f - 15f) + 10f);       // smootherstep — flat foot, steep rise
            }
            float driven = Mathf.Max(0f, seaStateWeight) * onset;
            return Mathf.Clamp01(Mathf.Clamp01(baseline) + driven);
        }

        // ==== day/night response (read the global _DayNightTint, never write it) ===========================

        /// <summary>
        /// The perceived BRIGHTNESS (0..1) of the global day/night MULTIPLY tint — the luminance of
        /// <paramref name="dayNightTint"/> (Rec.709 weights). 1 at high noon (white tint), low at night
        /// (dark-blue tint). The ambient particles use this to know "how dark is it right now" without
        /// re-reading the clock — they only READ the tint the <see cref="DayNightController"/> publishes
        /// (rule 4). Clamped, NaN-safe. Pure + static.
        /// </summary>
        public static float DayNightBrightness(Color dayNightTint)
        {
            float l = 0.2126f * dayNightTint.r + 0.7152f * dayNightTint.g + 0.0722f * dayNightTint.b;
            return Mathf.Clamp01(l);
        }

        /// <summary>
        /// Map the day/night brightness to a particle's opacity multiplier, so an effect can fade with the
        /// light. <paramref name="nightFade"/> in 0..1 is how strongly night kills the effect: 0 = ignore the
        /// time of day (always full); 1 = the effect tracks brightness exactly (gone in full dark). Returns a
        /// 0..1 factor: <c>lerp(1, brightness, nightFade)</c>. So dust motes (high nightFade) vanish after
        /// dark, while mist (low nightFade, with a moonlight floor — see <see cref="MoonlightCatch"/>) only
        /// dims. Pure + static.
        /// </summary>
        public static float DayNightOpacity(float brightness, float nightFade)
            => Mathf.Clamp01(Mathf.Lerp(1f, Mathf.Clamp01(brightness), Mathf.Clamp01(nightFade)));

        /// <summary>
        /// A small additive opacity floor so mist FAINTLY catches moonlight at night instead of disappearing:
        /// strongest in the dark (low brightness), zero by day. <paramref name="moonCatch"/> in 0..1 is the
        /// max floor. Returns <c>moonCatch · (1 - brightness)</c>. The mist combines this with
        /// <see cref="DayNightOpacity"/> so it dims by day-darkness yet never blacks out entirely under a
        /// moon. Pure + static.
        /// </summary>
        public static float MoonlightCatch(float brightness, float moonCatch)
            => Mathf.Clamp01(Mathf.Max(0f, moonCatch) * (1f - Mathf.Clamp01(brightness)));

        // ==== chimney smoke column (rise + downwind bend) =================================================

        /// <summary>
        /// The world position of one smoke puff <paramref name="age"/> seconds after leaving the chimney at
        /// <paramref name="origin"/>. It RISES at <paramref name="riseSpeed"/> (m/s up the screen) and BENDS
        /// DOWNWIND: the lateral drift accelerates with height/age — a puff just out of the flue barely leans,
        /// one higher up has been pushed far downwind — giving the column its characteristic bent-over plume.
        /// The downwind push is <c>wind · windResponse · age</c> integrated as <c>0.5·a·t²</c>-style growth so
        /// it curves, not shears. <paramref name="wind"/> is the shared scene wind. Pure + static (the plume
        /// shape the tests pin).
        /// </summary>
        public static Vector2 SmokePosition(Vector2 origin, float age, float riseSpeed,
                                            Vector2 wind, float windResponse, float swayAmp, float swaySeed)
        {
            float t = Mathf.Max(0f, age);
            // Rise straight up (screen +y); buoyant plumes also slow slightly as they cool — a gentle sqrt-ish
            // ease keeps the base dense and the top lazy without needing per-puff state.
            float height = riseSpeed * t;
            // Downwind bend grows with the SQUARE of age (constant wind "acceleration" of the lateral drift),
            // so the higher/older the puff the further downwind it has been carried — the column bends over.
            Vector2 bend = wind * (windResponse * 0.5f * t * t);
            // A faint per-puff sinusoidal sway so the column breathes rather than reading as a rigid arc.
            float sway = Mathf.Sin(t * 1.7f + swaySeed * 6.2831853f) * swayAmp * Mathf.Min(1f, t * 0.5f);
            return new Vector2(origin.x + bend.x + sway, origin.y + height + bend.y);
        }

        // ==== motes (slow buoyant drift) ==================================================================

        /// <summary>
        /// A dust mote / pollen speck's vertical bob: a slow sinusoidal rise-and-fall layered on the wind
        /// drift so the motes hang and shimmer in the air rather than falling like rain. Returns the y-offset
        /// (m) to add to the drifted position. <paramref name="bobAmp"/> is the bob height, <paramref name="t"/>
        /// time, <paramref name="seed"/> the per-mote phase. Pure + static.
        /// </summary>
        public static float MoteBob(float t, float bobAmp, float seed, float bobSpeed)
            => Mathf.Sin(t * Mathf.Max(0f, bobSpeed) + seed * 6.2831853f) * bobAmp;
    }
}
