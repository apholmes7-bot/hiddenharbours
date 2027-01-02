using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// Pure, headless-testable twins of the WATER REFLECTION layer's sea-state response curve
    /// (HiddenHarboursWater.shader). The reflection itself — the in-shader faked mirror sheen that reflects
    /// the day/night sky colour and a sun streak down the surface — is GPU value-noise + texture-free maths
    /// and can't be evaluated headless. But the two scalars that decide HOW the reflection reads as the sea
    /// changes mood are pure functions of the already-pushed sea-state uniforms, mirrored here so the
    /// calm→stormy behaviour is locked without opening Unity:
    ///
    ///   • <see cref="ReflectionStrength"/> — the master OPACITY of the reflection: full on glassy/CALM water,
    ///     falling to ~0 by a tunable sea-state (<c>_Chop</c>) where the sea stops mirroring (a storm doesn't
    ///     reflect), and additionally dimmed by wind whitecaps (<c>_Roughness</c>). Scaled by the master dial.
    ///   • <see cref="ReflectionSharpness"/> — how SHARP the reflection reads: a clean mirror at CALM (≈1),
    ///     smearing/scattering toward 0 as chop + wind rise (the reflection breaks up across the chop).
    ///
    /// Both are derived in-shader from <c>_Chop</c> (0 = glass .. 1 = storm; WaterSurface sets it from the
    /// sea-state) and <c>_Roughness</c> (the wind whitecap scalar) — there is NO new C# uniform push and
    /// WaterSurface.cs is untouched; these are local mirrors for the determinism/feel guard only.
    ///
    /// Everything the reflection drives in the shader is VISUAL-ONLY: it adds to <c>col.rgb</c> like every
    /// other water layer and NEVER touches depth/clip/the deep-tint/the caustic gate/<c>_WaterLevel</c>, so it
    /// saves nothing and feeds no sim (P1 integrity, CLAUDE.md rule 5). Reuses <see cref="WaterSurface.Smoothstep"/>
    /// so the twins share the exact smoothstep the shader uses.
    /// </summary>
    public static class WaterReflection
    {
        /// <summary>
        /// Twin of the shader's reflection STRENGTH curve. Returns a 0..1 master opacity for the reflection
        /// layer: <c>1</c> on glassy/CALM water, fading to <c>0</c> by <paramref name="fadeChop"/> sea-state
        /// (a storm doesn't mirror), and further dimmed by wind whitecaps. The result is scaled by
        /// <paramref name="master"/> (<c>_ReflectionStrength</c>; 0 = reflections fully off = today's look).
        /// </summary>
        /// <param name="chop">The sea-state choppiness (<c>_Chop</c>; 0 = glass .. 1 = storm).</param>
        /// <param name="roughness">The wind whitecap scalar (<c>_Roughness</c>; 0..1).</param>
        /// <param name="fadeChop">The <c>_Chop</c> value at which the reflection has fully faded to 0
        /// (<c>_ReflectionFadeChop</c>). Clamped to a small floor so a zero never divides.</param>
        /// <param name="windFade">How much wind/roughness additionally dims the reflection
        /// (<c>_ReflectionWindFade</c>; 0 = wind doesn't dim, 1 = full wind dims it out).</param>
        /// <param name="master">The master strength dial (<c>_ReflectionStrength</c>; 0 = off).</param>
        public static float ReflectionStrength(
            float chop, float roughness, float fadeChop, float windFade, float master)
        {
            // calm→stormy chop falloff: 1 at glass, 0 by fadeChop (smooth, so the mirror dissolves not snaps).
            float fade = Mathf.Max(fadeChop, 1e-3f);
            float chopFalloff = 1f - WaterSurface.Smoothstep(0f, fade, Mathf.Max(chop, 0f));
            // wind whitecaps scatter the mirror: a calm but breezy sea dims a touch, a gale kills what chop left.
            float windDim = 1f - Mathf.Clamp01(roughness) * Mathf.Clamp01(windFade);
            return Mathf.Clamp01(master) * chopFalloff * windDim;
        }

        /// <summary>
        /// Twin of the shader's reflection SHARPNESS curve. Returns a 0..1 sharpness: <c>1</c> = a clean,
        /// mirror-like reflection (CALM/glassy); falling toward <c>0</c> = a smeared/scattered reflection
        /// (lively→stormy), as chop + wind break the surface up. The shader uses this to widen the vertical
        /// smear of the reflected sky/sun streak (sharp = a tight streak, soft = a broad scattered band).
        /// </summary>
        /// <param name="chop">The sea-state choppiness (<c>_Chop</c>; 0 = glass .. 1 = storm).</param>
        /// <param name="roughness">The wind whitecap scalar (<c>_Roughness</c>; 0..1).</param>
        /// <param name="chopWeight">How much chop reduces sharpness (<c>_ReflectionChopScatter</c>).</param>
        /// <param name="windWeight">How much wind reduces sharpness (<c>_ReflectionWindScatter</c>).</param>
        public static float ReflectionSharpness(
            float chop, float roughness, float chopWeight, float windWeight)
        {
            // a combined "agitation" the sharpness falls off against; both terms positive and clamped.
            float agitation = Mathf.Max(chop, 0f) * Mathf.Max(chopWeight, 0f)
                            + Mathf.Clamp01(roughness) * Mathf.Max(windWeight, 0f);
            return Mathf.Clamp01(1f - agitation);
        }

        /// <summary>
        /// Twin of the shader's OBJECT reflection strength (a boat, the figure aboard, the wharf): the sky
        /// mirror's curve (<see cref="ReflectionStrength"/>) with two object-only dials, both 0 = inherit.
        /// <paramref name="objectFadeChop"/> (<c>_ObjectReflectFadeChop</c>) is used only when it is LONGER
        /// than the sky mirror's fade: a boat's reflection breaks up on a gentle sea, it does not vanish.
        /// <paramref name="lowLightLift"/> (<c>_ObjectReflectLowLight</c>) lifts the weight by
        /// <c>1 + lift * darkness</c>, darkness = 1 - the day/night tint's Rec.601 luma (0 when the cycle
        /// is off/unset), because the frame is multiplied by that tint after the water draws. Before the
        /// depth sink; the shader clamps the final weight to 1.
        /// </summary>
        public static float ObjectReflectionWeight(
            float chop, float roughness, float fadeChop, float windFade, float master,
            float objectStrength, float objectFadeChop, float lowLightLift, Color dayNightTint)
        {
            float lift = 1f + Mathf.Max(lowLightLift, 0f) * TintDarkness(dayNightTint);
            return ReflectionStrength(chop, roughness, Mathf.Max(fadeChop, objectFadeChop), windFade, master)
                 * Mathf.Clamp01(objectStrength) * lift;
        }

        /// <summary>1 - the tint's Rec.601 luma, clamped; 0 when the day/night cycle is off (tint sum ~ 0).</summary>
        public static float TintDarkness(Color tint)
        {
            if (tint.r + tint.g + tint.b <= 1e-3f) return 0f;
            return Mathf.Clamp01(1f - (0.299f * tint.r + 0.587f * tint.g + 0.114f * tint.b));
        }

        // ===== SKY-CONTENT REFLECTIONS (clouds + moon glitter path + stars + the sun glitter path) =======
        // The sea is the ONLY place the sky appears in this ¾ top-down game, so the reflection also mirrors
        // SKY CONTENT, not just the flat sky colour: drifting clouds (day + night), the moon with a vertical
        // glitter path (night), faint star sparkle (night), and the moon column's golden-hour twin — a warm
        // SUN glitter path toward the LOW sun at dawn/dusk (gated by SunGlitterGate over _SunElevation,
        // sharing the moon column's geometry knobs). The in-shader fields are GPU value-noise and
        // can't run headless, but the DIRECTION + the day/night GATES that decide WHEN/WHERE each reads are
        // pure functions, mirrored here for the determinism/feel guard. WaterSurface.cs is NOT touched — the
        // shader reads the already-published globals (_DayNightTint / _SunDir / _SunElevation / _WindWorld).
        //
        // PLACEMENT + complete-dark composition (mirrors the shader, for the record):
        //  • The reflected moon disc is ANCHORED at the CAMERA's ground position (_WorldSpaceCameraPos.xy) and
        //    offset along MoonDirection — it travels WITH the viewer like a real reflection of a body at
        //    infinity, so it always lands on water near the play area. (It was anchored at the height-map world
        //    centre, which on St Peters is the middle of the bared SANDBAR — the owner could never see it.)
        //  • The NIGHT-gated content (moon/glitter/stars + the clouds' night share) is composited AFTER the
        //    palette guard-rail (ADR 0015) and PRE-COMPENSATED for the day/night multiply overlay via
        //    LightMath.CompensateForDayNightTint (divide by max(_DayNightTint.rgb, 0.02)) so complete dark
        //    doesn't crush it to ~3%; the day share stays in the pre-grade composite so daylight is unchanged.
        //    The compensation maths + its bounds are pinned in LightMathTests.

        /// <summary>
        /// Twin of the shader's <c>MoonDir</c>. The moon sits roughly OPPOSITE the sun in the sky, so its
        /// reflected ground direction is the negated sun direction. Normalized (NaN-safe; falls back to a
        /// fixed night arc <c>(0, 1)</c> on a near-zero sun direction, e.g. the cycle not running, matching
        /// the shader). It need not be astronomically exact — just a believable, stable moon position.
        /// </summary>
        /// <param name="sunDirX">The ground-plane sun direction X (the <c>_SunDir.x</c> global).</param>
        /// <param name="sunDirY">The ground-plane sun direction Y (the <c>_SunDir.y</c> global).</param>
        public static Vector2 MoonDirection(float sunDirX, float sunDirY)
        {
            Vector2 opp = new Vector2(-sunDirX, -sunDirY);
            if (opp.sqrMagnitude < 1e-6f)
                return new Vector2(0f, 1f);   // no sun dir (cycle off) -> a fixed believable night arc (+Y)
            return opp.normalized;
        }

        /// <summary>
        /// Twin of the shader's <c>NightFactor</c>: a 0..1 darkness gate from the day/night multiply tint's
        /// luminance. <c>0</c> in full daylight (bright tint), rising to <c>1</c> at deep night (dark tint),
        /// with a smooth dusk ramp so the moon/stars fade in as the sky darkens. Mirrors the boat-light night
        /// gate convention (Rec.601 luma of the tint, then <c>smoothstep(threshold, threshold+soft, darkness)</c>).
        /// When the cycle is not running the tint is near-black/unset and the caller passes a fallback instead.
        /// </summary>
        /// <param name="tintLuma">Rec.601 luminance of the day/night tint (<c>1</c> day .. <c>~0</c> night).</param>
        /// <param name="threshold">Darkness at which the night content STARTS to read (<c>_NightStart</c>).</param>
        /// <param name="softness">The dusk ramp width above the threshold (<c>_NightSoftness</c>).</param>
        public static float NightFactor(float tintLuma, float threshold, float softness)
        {
            float darkness = Mathf.Clamp01(1f - Mathf.Max(tintLuma, 0f));
            float lo = Mathf.Clamp01(threshold);
            float hi = Mathf.Clamp01(threshold + Mathf.Max(softness, 1e-4f));
            return WaterSurface.Smoothstep(lo, hi, darkness);
        }

        /// <summary>The shader's <c>_NightSunCutoff</c> default: the sun elevation above which no moon or
        /// stars draw on the water, however dim the dusk tint is (0 = off, the darkness-only gate).</summary>
        public const float DefaultNightSunCutoff = 0.1f;

        /// <summary>
        /// Twin of the shader's <c>NightFactor</c> with its sun gate: the darkness gate above, faded to
        /// <c>0</c> as the sun's elevation climbs from the horizon to <paramref name="sunCutoff"/>. A sun
        /// at or below the horizon (or unset, 0) leaves the darkness gate unchanged; a cutoff of 0 turns the
        /// sun gate off.
        /// </summary>
        /// <param name="sunElevation">The sun's height (<c>_SunElevation</c>; 1 noon, 0 horizon, ≤0 night).</param>
        /// <param name="sunCutoff">The elevation at which night content is fully gone (<c>_NightSunCutoff</c>).</param>
        public static float NightFactor(float tintLuma, float threshold, float softness,
                                        float sunElevation, float sunCutoff)
        {
            float night = NightFactor(tintLuma, threshold, softness);
            if (sunCutoff > 1e-4f)
                night *= 1f - WaterSurface.Smoothstep(0f, sunCutoff, sunElevation);
            return night;
        }

        /// <summary>The shader's <c>_CloudMoonlitVis</c> default: how strongly the clouds' NIGHT share reads
        /// under a FULL, high moon (see <see cref="MoonlitCloudVisibility"/>). 0.35 = faint moonlit bands;
        /// 1 = the pre-fix full-strength night clouds exactly (the legacy passthrough).</summary>
        public const float DefaultCloudMoonlitVisibility = 0.35f;

        /// <summary>
        /// Twin of the shader's moonlit night-cloud gate (owner playtest 2026-07-23, the "whole sea becomes
        /// white" defect): the clouds' NIGHT share rides the COMPENSATED post-grade bucket, which cancels
        /// the day/night multiply EXACTLY — so a full-strength night share painted daylight-strength cloud
        /// bands over a sea the overlay had dimmed to a few percent, a milky veil that smothered every
        /// water detail from dusk on. Clouds are a REFLECTION of the sky, not a light source: at night they
        /// read only by MOONLIGHT. The night share's weight is therefore
        /// <c>nightFactor × saturate(moonPresence × moonBrightness) × visibility</c> — full-moon-up nights
        /// keep faint moonlit bands, a moonless/new-moon night shows none, and the no-MoonCycle fallback
        /// (presence = brightness = 1) keeps a bare-scene preview sane. The moon disc/glitter/stars/boat
        /// beam are genuine LIGHT content and keep the compensated bucket ungated. <paramref name="visibility"/>
        /// = 1 restores the pre-fix behaviour exactly (the legacy passthrough contract).
        /// </summary>
        /// <param name="nightFactor">The <see cref="NightFactor"/> darkness gate (0 day .. 1 night).</param>
        /// <param name="moonPresence">The moon's above-horizon presence (<c>_MoonPhaseState.w</c>; fallback 1).</param>
        /// <param name="moonBrightness">The moon's live brightness (<c>_MoonPhaseState.z</c>; fallback 1).</param>
        /// <param name="visibility">The owner dial (<c>_CloudMoonlitVis</c>,
        /// default <see cref="DefaultCloudMoonlitVisibility"/>).</param>
        public static float MoonlitCloudVisibility(float nightFactor, float moonPresence,
                                                   float moonBrightness, float visibility)
        {
            return Mathf.Clamp01(nightFactor)
                 * Mathf.Clamp01(moonPresence * moonBrightness)
                 * Mathf.Clamp01(visibility);
        }

        /// <summary>
        /// Twin of the shader's cloud ANCHOR: the ground point the cloud reflection's pattern is measured from.
        /// <paramref name="share"/> (<c>_CloudCameraShare</c>) 1 is the camera's own position (the clouds fixed
        /// to the screen, the older look, bit-exact); 0 is the world origin (fixed to the water). Between, the
        /// pattern slides across the screen at (1 − share) of the camera's speed — a distant sky's parallax.
        /// </summary>
        public static Vector2 CloudAnchor(Vector2 cameraGround, float share)
            => share >= 1f ? cameraGround : cameraGround * Mathf.Clamp01(share);

        /// <summary>
        /// How fast the cloud reflection moves across the SCREEN (m/s) when the camera moves at
        /// <paramref name="cameraSpeed"/> over still air: (1 − share) × the camera's speed, in the opposite
        /// direction, as the sea itself does at share 0.
        /// </summary>
        public static float CloudScreenSlide(float cameraSpeed, float share)
            => cameraSpeed * (1f - Mathf.Clamp01(share));

        /// <summary>
        /// Twin of the shader's SHORTER CLOUD BANDS (<c>_CloudForm</c>): the cross-wind squeeze of the cloud
        /// field. x 0 is the older 2.5, which drew one long soft diagonal sweep across calm water; a lower x
        /// draws shorter, rounder clouds. Change one, change BOTH in the same PR.
        /// </summary>
        public static float CloudSqueeze(Vector4 form) => form.x > 0f ? form.x : 2.5f;

        /// <summary>
        /// Twin of the shader's mirror share: how much sky a facet of slope length <paramref name="slope"/>
        /// returns, 1 on dead-flat water. <paramref name="scale"/> is <c>_MirrorTiltScale</c>;
        /// <paramref name="soft"/> (<c>_MirrorTiltSoft</c>) 0 reads <c>1/(1 + k|s|)</c>, whose cusp at zero
        /// slope drew a thin bright line along every crest and trough of the fine trains (the open-sea
        /// audit's calm-water scratches); 1 reads <c>1/(1 + (k|s|)²)</c>, a round peak. The glitter takes the
        /// complement, so the two still sum to 1.
        /// </summary>
        public static float MirrorShare(float slope, float scale, float soft)
        {
            float tilt = Mathf.Abs(slope) * Mathf.Max(scale, 0f);
            if (soft > 0f) tilt = Mathf.Lerp(tilt, tilt * tilt, Mathf.Clamp01(soft));
            return 1f / (1f + tilt);
        }

        /// <summary>
        /// Twin of the shader's GLINTS THAT RIDE (<c>_SpecRide</c>): the point the specular sparkles' tilt noise
        /// is read at. Its field had no time in it, so the sparkles stood still while the swell passed under
        /// them; under x they run downwind with the waves at x metres a second. x 0 is the point itself.
        /// Change one, change BOTH in the same PR.
        /// </summary>
        public static Vector2 SpecRidePoint(Vector2 world, Vector2 windDir, float t, Vector4 ride)
            => ride.x > 0f ? world - (windDir + new Vector2(1e-4f, 0f)).normalized * (ride.x * t) : world;

        /// <summary>
        /// Twin of the shader's SHORT CRISP GLINTS (<c>_SunStreakBreak</c>): the sun streak's ridge
        /// <paramref name="streak"/> (a contour of two noises, which drew long looping hairlines over a breeze)
        /// cut by a piece field <paramref name="piece01"/> laid <paramref name="brk"/>.y metres to the piece:
        /// a z share of the pieces dropped, the rest drawn flat, lit where the ridge passes w. x blends the
        /// pieces in; x 0 is the ridge unchanged. Change one, change BOTH in the same PR.
        /// </summary>
        public static float StreakPiece(float streak, float piece01, Vector4 brk)
        {
            float lit = (streak >= Mathf.Clamp01(brk.w) ? 1f : 0f) * (piece01 >= Mathf.Clamp01(brk.z) ? 1f : 0f);
            return Mathf.Lerp(streak, lit, Mathf.Clamp01(brk.x));
        }

        /// <summary>The sun elevation by which a crisp glint is wholly the sky's colour again (the shader's
        /// <c>SUN_GLINT_WARM_END</c>); below it a glint takes the sun glitter's warm colour.</summary>
        public const float SunGlintWarmEnd = 0.25f;

        /// <summary>
        /// Twin of the shader's CRISP GLINTS (<c>_SunGlintCrisp</c>): how much of the glint colour a kept streak
        /// piece <paramref name="crispLit"/> (0 or 1) adds. Only where its facet faces the sun (the cosine
        /// <paramref name="glintCos"/> of its downhill against the sun at least <paramref name="crisp"/>.y) it
        /// shines x, flat, and keeps at least z of the sun when the sun is low, so golden hour is not empty.
        /// x 0 adds nothing. Change one, change BOTH in the same PR.
        /// </summary>
        public static float CrispGlint(float crispLit, float glintCos, float sunUp, Vector4 crisp)
        {
            if (crisp.x <= 0f) return 0f;
            return crispLit * (glintCos >= crisp.y ? 1f : 0f) * crisp.x * Mathf.Max(sunUp, Mathf.Clamp01(crisp.z));
        }

        /// <summary>
        /// Twin of TAMED GLINTS' cut (<c>_SunGlintTame</c>.y/z): the sun streak is cut into cells y art pixels
        /// across, each kept only where its hash <paramref name="hash01"/> is at most z, so a breeze's glints are
        /// short broken pieces, not hooks and loops of one stroke. z 1 or more keeps every cell (the pass-6 look).
        /// </summary>
        public static float GlintCutKept(float hash01, Vector4 tame)
        {
            if (tame.z >= 1f) return 1f;
            return hash01 <= Mathf.Clamp01(tame.z) ? 1f : 0f;
        }

        /// <summary>
        /// Twin of TAMED GLINTS' add (<c>_SunGlintTame</c>.x/w): the crisp glint's facing test
        /// <paramref name="facingStep"/> (0 or 1, the swell slope against the sun) is eased toward 1 by x, so the
        /// glints no longer come and go together with the swell (the whole-frame swing that made a light breeze
        /// look busier than a moderate sea); each colour channel <paramref name="add"/> is then capped at w, so no
        /// glint reads as a solid white chip. x 0 and w 0 are <c>facingStep * add</c> (the pass-6 look).
        /// </summary>
        public static float GlintTamed(float facingStep, float add, Vector4 tame)
        {
            float lit = add * Mathf.Lerp(facingStep, 1f, Mathf.Clamp01(tame.x));
            return tame.w > 0f ? Mathf.Min(lit, tame.w) : lit;
        }

        /// <summary>The share of the sky's colour in a crisp glint (the rest is the sun glitter's warm colour):
        /// 0 at the horizon, 1 from <see cref="SunGlintWarmEnd"/> up.</summary>
        public static float GlintSkyShare(float sunUp) => Mathf.Clamp01(sunUp / SunGlintWarmEnd);

        /// <summary>
        /// Twin of the shader's FACES THAT CATCH THE LIGHT (<c>_SunGlintCrisp</c>.w): the factor on the sky a
        /// small face returns, from the surface noise <paramref name="surf"/> (0..1) by w, on the tilted share
        /// <paramref name="tiltShare"/> only, so a dead calm's mirror (tilt 0) is untouched. w 0 is 1.
        /// Change one, change BOTH in the same PR.
        /// </summary>
        public static float FaceLight(float surf, float tiltShare, Vector4 crisp)
            => crisp.w > 0f ? 1f + Mathf.Clamp((surf - 0.5f) * 2f * crisp.w, -0.5f, 0.5f) * tiltShare : 1f;

        /// <summary>
        /// Twin of the shader's <c>glintSea</c> (<c>_SunGlintSea</c>): the share of the crisp glints and of the
        /// face light kept at sea state <paramref name="chop"/> (0 glass .. 1 storm), a smoothstep from x to y,
        /// so a calm keeps its mirror and a fog its grey. y 0 is no gate (1). The shader multiplies
        /// <see cref="CrispGlint"/> by it, and the tilted share inside <see cref="FaceLight"/>.
        /// Change one, change BOTH in the same PR.
        /// </summary>
        public static float GlintSeaGate(float chop, Vector4 sea)
        {
            if (sea.y <= 0f) return 1f;
            float s = Mathf.Clamp01((chop - sea.x) / Mathf.Max(sea.y - sea.x, 1e-5f));
            return s * s * (3f - 2f * s);
        }

        /// <summary>
        /// Twin of the shader's <c>CloudToneFlat</c>: the cloud cover (0..1) rounded to one of
        /// <paramref name="tones"/> flat tones above clear by hard thresholds, no dither. Fewer than one tone
        /// (after rounding) returns the cover unchanged. Change one, change BOTH in the same PR.
        /// </summary>
        public static float CloudToneFlat(float cover01, float tones)
        {
            float n = Mathf.Floor(tones + 0.5f);
            if (n < 1f) return cover01;
            return Mathf.Floor(Mathf.Clamp01(cover01) * n + 0.5f) / n;
        }

        /// <summary>
        /// Twin of the shader's SOFTER RAIN SPECKS (<c>_RainSpeckSoft</c>): the share of the rain rings'
        /// brightness kept. Up close a ring is a few art cells across, so a storm's rings drew as pale crosses
        /// and specks that read as snow; x takes that share away. x 0 keeps them whole. Change one, change BOTH
        /// in the same PR.
        /// </summary>
        public static float RainSpeckKept(Vector4 soft) => soft.x > 0f ? 1f - Mathf.Clamp01(soft.x) : 1f;

        /// <summary>The sun elevation by which the golden-hour gate has fully risen (the shader's
        /// <c>SUN_GLITTER_RISE_END</c>): the glitter fades in just above the horizon.</summary>
        public const float SunGlitterRiseEnd = 0.02f;

        /// <summary>The sun elevation at which the golden-hour gate starts to fall (the shader's
        /// <c>SUN_GLITTER_FALL_START</c>): above this the sun is getting high and the column shortens away.</summary>
        public const float SunGlitterFallStart = 0.35f;

        /// <summary>The sun elevation by which the golden-hour gate has fully faded (the shader's
        /// <c>SUN_GLITTER_FALL_END</c>): a high sun casts no glitter column (the specular carries it).</summary>
        public const float SunGlitterFallEnd = 0.5f;

        /// <summary>
        /// Twin of the shader's <c>SunGlitterGate</c>: the GOLDEN-HOUR window over the sun's elevation that
        /// gates the warm SUN glitter path (the moon glitter column's daytime/dusk twin). A smooth 0..1
        /// window over <c>_SunElevation</c> (−1..1; positive = sun up) that PEAKS while the sun is LOW but UP
        /// (the long glitter path across the water at dawn/dusk): it rises 0 → 1 across elevation
        /// 0..<see cref="SunGlitterRiseEnd"/>, holds 1 through the golden-hour band, and falls 1 → 0 across
        /// <see cref="SunGlitterFallStart"/>..<see cref="SunGlitterFallEnd"/>. Exactly 0 at and below the
        /// horizon (the moon's glitter takes over at night) and 0 by high sun. When the day/night cycle is
        /// not running <c>_SunElevation</c> is 0 (unset) → the gate is 0 → no phantom glitter in a bare art
        /// scene, the same "unset" convention the night content uses. In the shader the gated column is
        /// composited into the COMPENSATED post-grade share (with the moon/stars/boat beam) so the dusk
        /// tint's downstream multiply can't mute its authored warm gold; at midday the tint is ~1 so the
        /// compensation is a natural no-op — and this gate is ~0 there anyway (daylight unchanged).
        /// </summary>
        /// <param name="sunElevation">The sun's height (<c>_SunElevation</c>; 1 noon, 0 horizon, ≤0 night).</param>
        public static float SunGlitterGate(float sunElevation)
        {
            float rise = WaterSurface.Smoothstep(0f, SunGlitterRiseEnd, sunElevation);
            float fall = 1f - WaterSurface.Smoothstep(SunGlitterFallStart, SunGlitterFallEnd, sunElevation);
            return Mathf.Clamp01(rise * fall);
        }

        /// <summary>
        /// Twin of the shader's per-element sky-content strength: the master <see cref="ReflectionStrength"/>
        /// (sea-state fade — clouds/moon/stars all die in a storm, like the rest of the reflection) × the
        /// element's own tunable strength × a day/night gate. <paramref name="nightGated"/> selects whether
        /// the element is NIGHT-only (moon, stars — multiply by the night factor) or all-day (clouds —
        /// multiply by 1). Reuses <see cref="ReflectionStrength"/> so clouds/moon/stars inherit the SAME
        /// calm→stormy fade as the sky-colour mirror (strongest on glass, gone in chop), and the moon/stars
        /// additionally peak at night.
        /// </summary>
        /// <param name="seaStateStrength">The result of <see cref="ReflectionStrength"/> (the master sea-state fade).</param>
        /// <param name="elementStrength">The element's own tunable strength (cloud/moon/star).</param>
        /// <param name="nightFactor">The <see cref="NightFactor"/> darkness gate (0 day .. 1 night).</param>
        /// <param name="nightGated">True = night-only (moon/stars); false = all-day (clouds).</param>
        public static float SkyElementStrength(
            float seaStateStrength, float elementStrength, float nightFactor, bool nightGated)
        {
            float gate = nightGated ? Mathf.Clamp01(nightFactor) : 1f;
            return Mathf.Max(seaStateStrength, 0f) * Mathf.Max(elementStrength, 0f) * gate;
        }

        /// <summary>Shared gate for grouped glints and warm ripple tips. Pass the existing GlintSeaGate result.</summary>
        public static float GlintGroupShare(float glintSea, float sunElevation, float nightCutoff, Vector4 groups)
        {
            float twilight = Mathf.Max(nightCutoff, 1e-4f);
            return Mathf.Clamp01(groups.x) * glintSea * WaterSurface.Smoothstep(twilight, 2f * twilight, sunElevation);
        }

        static float GlintSpan(Vector4 groups) => Mathf.Max(Mathf.Floor(groups.y + 0.5f), 1f);

        /// <summary>Whole art cell within a drifting patch. The shader hashes the patch ID for jitter.</summary>
        public static Vector2 GlintGroupCell(Vector2 snappedWorld, float time, float pixelsPerUnit,
            Vector4 groups, Vector4 brk, out Vector2 id)
        {
            float span = GlintSpan(groups);
            Vector2 drift = new Vector2(time * 0.5f, -time * 0.3f);
            Vector2 p = (snappedWorld + drift * Mathf.Max(brk.y, 1e-3f)) * Mathf.Max(pixelsPerUnit, 1f);
            Vector2 cell = new Vector2(Mathf.Floor(p.x), Mathf.Floor(p.y));
            id = new Vector2(Mathf.Floor(cell.x / span), Mathf.Floor(cell.y / span));
            return cell - id * span;
        }

        /// <summary>Twin of GlintGroup. Supply the two patch hashes as jitter and the drifting noise sample
        /// as flash. Both strokes share these samples. Warm light is the raw WarmLightWeight.</summary>
        public static float GlintGroup(Vector2 local, Vector2 slope, Vector2 jitter, float flash,
            float lowSun, float warmLight, Vector4 groups, Vector4 brk, Vector4 tame)
        {
            float cut = Mathf.Clamp01(brk.z);
            if (flash < cut) return 0f;
            float span = GlintSpan(groups);
            float x = local.x - Mathf.Floor(jitter.x * span);
            float y = local.y - Mathf.Floor(jitter.y * span);
            float energy = Mathf.Clamp01((flash - cut) / Mathf.Max(1f - cut, 1e-5f));
            float rise = -slope.x * slope.y / Mathf.Max(Vector2.Dot(slope, slope), 1e-5f);
            float row = y - Mathf.Floor(x * rise + jitter.y);
            float reach = Mathf.Max(Mathf.Floor(tame.y), 1f);
            float side = jitter.y < 0.5f ? 1f : -1f;
            float stagger = Mathf.Floor((Mathf.Repeat(jitter.x * 8f + 0.5f, 1f) - 0.5f) * span * 0.5f);
            float gap = 2f + Mathf.Floor(Mathf.Abs(jitter.y - 0.5f) * reach * 2f);
            bool core = row == 0f && Mathf.Abs(x) <= 1f + Mathf.Floor(energy * reach + jitter.x);
            bool echo = row == side * gap && Mathf.Abs(x - stagger) <= Mathf.Floor(energy * reach + jitter.y)
                && Mathf.Repeat(jitter.y * 8f + 0.5f, 1f) >= 0.35f;
            if (core && x == 0f && energy >= cut) return 1f;
            float warmth = lowSun + warmLight * (1f - lowSun);
            return core || echo ? Mathf.Lerp(Mathf.Clamp01(tame.z), 0.5f, warmth) : 0f;
        }

        /// <summary>Blend the streak mask and return the multiplier on the capped unit light from GlintTamed.
        /// The original cut is binary, so it can be applied after the cap when blending.</summary>
        public static float GlintGroupLight(float oldCut, float tone, float share, float sunUp, Vector4 groups,
            out float streakMask)
        {
            if (groups.x <= 0f || share <= 0f)
            {
                streakMask = oldCut;
                return oldCut;
            }
            streakMask = Mathf.Lerp(oldCut, tone, share);
            float gain = Mathf.Max(groups.z, 0f);
            return Mathf.Lerp(oldCut, tone * gain * Mathf.Lerp(gain, 1f, sunUp), share);
        }

        /// <summary>Extra signed contrast at warm ripple tips before quantization. Reserve the full base band.</summary>
        public static float GlintRippleTip(float band, float amplitude, float share, float lowSun, float warmLight,
            float strength, Vector4 groups, Vector4 brk)
        {
            if (groups.x <= 0f || amplitude <= 0.001f || share <= 0f) return 0f;
            float tip = (band >= brk.z ? 1f : 0f) - (1f - band >= brk.z ? 1f : 0f);
            float lift = amplitude * share * Mathf.Max(groups.w, 0f) * Mathf.Max(lowSun, warmLight) * strength;
            return tip * Mathf.Min(lift, 1f - amplitude) * WaterRipple.AddCeiling;
        }
    }
}
