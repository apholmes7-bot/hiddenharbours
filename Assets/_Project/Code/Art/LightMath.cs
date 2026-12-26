using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// The PURE, deterministic maths of the additive 2D LIGHTS (ADR 0016): the NIGHT-GATE ramp (how much a
    /// light shows given the day/night darkness), the CONE/RADIAL falloff used to shape the glow, and the
    /// deterministic FLICKER. Everything here is a <b>pure function</b> of its arguments — no scene, no GPU,
    /// no time-of-call state, no <see cref="System.Random"/> — so it is unit-tested headless (the determinism
    /// guard, CLAUDE.md rule 5), and the runtime <see cref="SceneLight"/> / shader are thin shells that call
    /// these (or mirror them in HLSL).
    ///
    /// <para><b>Why a separate static class.</b> Mirrors the project's "extract the math, test it headless"
    /// discipline (<see cref="DayNightMath"/>, <see cref="GrassWindBridge.WindToShaderVector"/>). These
    /// functions only use <see cref="Mathf"/> / <see cref="Color"/> — all evaluable in EditMode with no editor
    /// or GPU — so the whole light model is verified without opening Unity.</para>
    ///
    /// <para><b>The night-gate (the heart of ADR 0016).</b> Sprites are Sprite-UNLIT and night is a
    /// full-screen MULTIPLY darkening overlay (ADR 0013), so an additive light only makes sense WHEN the frame
    /// is dark — otherwise it would wash daytime out. <see cref="NightGate"/> reads the published
    /// <c>_DayNightTint</c> luminance and scales the light from ~0 at a bright noon to full in a dark night.
    /// The shader mirrors this exact ramp so the gate is GPU-side (zero per-light C# coupling to the cycle);
    /// it is duplicated here ONLY so it can be unit-tested headless.</para>
    /// </summary>
    public static class LightMath
    {
        /// <summary>
        /// Perceptual luminance of a colour (Rec. 601 weights), <c>0</c> (black) .. ~<c>1</c> (white). The
        /// day/night tint's luminance is the single "how bright is the frame right now" scalar the night-gate
        /// keys off. Clamped non-negative; HDR tints above 1 are allowed to read as "very bright" (gate → 0).
        /// </summary>
        public static float Luminance(Color c)
            => Mathf.Max(0f, 0.299f * c.r + 0.587f * c.g + 0.114f * c.b);

        /// <summary>
        /// <b>The night tint as the FRAME holds it.</b> <c>_DayNightTint</c> is published as an sRGB colour, but in
        /// a linear project the overlay multiplies the frame by its LINEAR value, which at night is about a tenth
        /// of the sRGB number (sRGB 0.10 is linear 0.01). A pool that restores <c>albedo x (ambient + lamp)</c>
        /// must divide by the ambient the frame actually carries, so <paramref name="linearSpace"/> = true
        /// returns the Rec.709 luminance of the linearised tint; false returns <see cref="Luminance"/> unchanged.
        /// </summary>
        public static float FrameAmbientLuminance(Color tint, bool linearSpace)
        {
            if (!linearSpace) return Luminance(tint);
            float r = Mathf.GammaToLinearSpace(Mathf.Max(0f, tint.r));
            float g = Mathf.GammaToLinearSpace(Mathf.Max(0f, tint.g));
            float b = Mathf.GammaToLinearSpace(Mathf.Max(0f, tint.b));
            return Mathf.Max(0f, 0.2126f * r + 0.7152f * g + 0.0722f * b);
        }

        /// <summary>
        /// <b>A pool's hand-over weight, one step.</b> Moves <paramref name="weight"/> toward 1 while its lamp holds
        /// a slot (<paramref name="wanted"/>) and toward 0 once it has lost it, at a rate that crosses the whole range
        /// in <paramref name="handOverSeconds"/>. A hand-over of 0 (or a negative step, which a fixture uses to
        /// mean "snap") jumps straight to the target. Always in [0, 1].
        /// </summary>
        public static float PoolHandOverStep(float weight, bool wanted, float deltaSeconds, float handOverSeconds)
        {
            float target = wanted ? 1f : 0f;
            if (handOverSeconds <= 0f || deltaSeconds < 0f || float.IsInfinity(deltaSeconds)) return target;
            return Mathf.MoveTowards(Mathf.Clamp01(weight), target, Mathf.Max(0f, deltaSeconds) / handOverSeconds);
        }

        /// <summary>
        /// Does a pool of radius <paramref name="reach"/> round <paramref name="lamp"/> overlap the view rectangle
        /// centred on <paramref name="eye"/> with half-extents <paramref name="halfExtents"/>? The pool quad spans
        /// 2·reach, so it overlaps when the lamp is within half-extent + reach on both axes.
        /// </summary>
        public static bool PoolInView(Vector2 lamp, float reach, Vector2 eye, Vector2 halfExtents)
            => Mathf.Abs(lamp.x - eye.x) <= halfExtents.x + Mathf.Max(0f, reach)
            && Mathf.Abs(lamp.y - eye.y) <= halfExtents.y + Mathf.Max(0f, reach);

        /// <summary>
        /// The NIGHT-GATE: how much an additive light should show right now, <c>0</c> (full daylight — the
        /// light is invisible so it can't wash the scene out) .. <c>1</c> (deep dark — the light is at full
        /// strength and cuts through). It is a smooth ramp on the day/night frame DARKNESS
        /// <c>(1 − luminance(tint))</c>: below <paramref name="threshold"/> darkness the light is off; it
        /// fades in across a <paramref name="softness"/>-wide band above the threshold to full. Monotonic in
        /// darkness (darker ⇒ never less light). Mirrors the HLSL in the additive-light shader exactly.
        ///
        /// <para><b>Cycle-off / edit-mode fallback (mirrors the water shader's unset-tint handling).</b> When
        /// the cycle isn't running the tint global is unset/near-black (luminance ≈ 0), which a naive gate
        /// would read as "deep night → full light" — which is actually what we WANT for the demo + the
        /// edit-mode preview (so the beam shows). The separate
        /// <see cref="NightGateWithFallback"/> makes that explicit + tunable.</para>
        ///
        /// <param name="tintLuminance">Luminance of the published <c>_DayNightTint</c> (see <see cref="Luminance"/>).</param>
        /// <param name="threshold">Frame darkness (0..1) at/below which the light is fully off (won't show in daytime).</param>
        /// <param name="softness">Width of the fade-in band above the threshold (small ⇒ a hard switch at dusk).</param>
        /// </summary>
        public static float NightGate(float tintLuminance, float threshold, float softness)
            => NightGate(tintLuminance, threshold, softness, LampOffDarkness, LampOnDarkness);

        /// <summary>
        /// <see cref="NightGate(float, float, float)"/> under the SHARED lamp band (the owner's ruling of 11-14,
        /// "Lamps should not glow at noon"): whatever a light's own threshold, it is fully OFF while the frame's
        /// darkness is at or below <paramref name="offDarkness"/> and reaches full no earlier than
        /// <paramref name="onDarkness"/> — <c>lo = max(threshold, off)</c>, <c>hi = max(threshold + softness, on)</c>.
        /// A light whose own ramp already sits darker than the band is untouched; 0 and 0 is no band (the old
        /// gate exactly). The band is the day/night profile's (<see cref="DayNightProfile.LampsOffDarkness"/>,
        /// <see cref="DayNightProfile.LampsOnDarkness"/>), published by <see cref="DayNightController"/> to the
        /// shaders as <c>_HHLampGate</c> and here through <see cref="SetLampBand"/>; every HLSL copy of the gate
        /// applies the same two maxes.
        /// </summary>
        public static float NightGate(float tintLuminance, float threshold, float softness, float offDarkness, float onDarkness)
        {
            float darkness = Mathf.Clamp01(1f - Mathf.Max(0f, tintLuminance));
            float lo = Mathf.Max(Mathf.Clamp01(threshold), Mathf.Clamp01(offDarkness));
            float hi = Mathf.Max(Mathf.Clamp01(threshold + Mathf.Max(softness, 1e-4f)), Mathf.Clamp01(onDarkness));
            hi = Mathf.Max(hi, lo + 1e-4f);
            return SmoothStep01(lo, hi, darkness);
        }

        /// <summary>The shared lamp band's frame darkness at/below which every gated light is off (0 = no band:
        /// EditMode, a bare art scene, before the day/night controller's first tick).</summary>
        public static float LampOffDarkness { get; private set; }

        /// <summary>The shared lamp band's frame darkness from which every gated light may be full.</summary>
        public static float LampOnDarkness { get; private set; }

        /// <summary>Set the shared lamp band the C# gate applies (the controller's push; tests reset it to 0, 0).</summary>
        public static void SetLampBand(float offDarkness, float onDarkness)
        {
            LampOffDarkness = Mathf.Clamp01(offDarkness);
            LampOnDarkness = Mathf.Clamp01(onDarkness);
        }

        // ---- the dusk stagger: each fixed lamp and lit window takes its own turn inside the band ----------

        /// <summary>How much of a light's gate band its own onset is spread across (0 = every light shares the
        /// one ramp, the old gate exactly; 1 = onsets spread over the whole band). The day/night profile's
        /// <see cref="DayNightProfile.LampStaggerShare"/>, pushed by <see cref="DayNightController"/>.</summary>
        public static float StaggerShare { get; private set; }

        /// <summary>The frame-darkness width over which ONE staggered light fades in (its own short ramp).</summary>
        public static float StaggerFade { get; private set; }

        /// <summary>The world seed's turn of every staggered light's phase, 0..1 (a pure function of the seed).</summary>
        public static float StaggerSeedOffset { get; private set; }

        /// <summary>Set the dusk stagger the C# gate applies (the controller's push; tests reset it with zeros).</summary>
        public static void SetLampStagger(float share, float fade, float seedOffset)
        {
            StaggerShare = Mathf.Clamp01(share);
            StaggerFade = Mathf.Clamp01(fade);
            StaggerSeedOffset = Frac01(seedOffset);
        }

        /// <summary>
        /// <b>A light's own place in the dusk</b>, 0..1, from a stable integer key (a fitting's hierarchy
        /// names, a lit window's stand position and room). An integer finaliser (MurmurHash3's fmix32), so the
        /// same key gives the same phase on every run and every machine; no random generator, no
        /// saved state. The world seed is NOT folded in here: it turns every phase together
        /// (<see cref="StaggerPhase"/>), so a phase can be baked into a renderer before the world is known.
        /// </summary>
        public static float StaggerKeyPhase(int key)
        {
            unchecked
            {
                uint h = (uint)key;
                h ^= h >> 16; h *= 0x85EBCA6Bu;
                h ^= h >> 13; h *= 0xC2B2AE35u;
                h ^= h >> 16;
                return (h >> 8) * (1f / 16777216f);   // the top 24 bits: exact in a float, always < 1
            }
        }

        /// <summary>The world seed's turn of every phase, 0..1: <see cref="StaggerKeyPhase"/> of the seed.</summary>
        public static float StaggerSeedPhase(int worldSeed) => StaggerKeyPhase(worldSeed ^ unchecked((int)0x5BD1E995));

        /// <summary>A key phase turned by the world seed's offset: <c>frac(keyPhase + seedOffset)</c>. Every
        /// shader copy applies the same sum.</summary>
        public static float StaggerPhase(float keyPhase, float seedOffset) => Frac01(keyPhase + seedOffset);

        /// <summary>The key of one lit window: its building's stand position (to a sixteenth of a metre) and the
        /// emitter SOURCE (the room) the texel belongs to, so the rooms of one house take their own turns.</summary>
        public static int WindowStaggerKey(Vector2 root, int source)
        {
            unchecked
            {
                int x = Mathf.RoundToInt(root.x * 16f), y = Mathf.RoundToInt(root.y * 16f);
                uint h = 2166136261u;
                h = (h ^ (uint)x) * 16777619u;
                h = (h ^ (uint)y) * 16777619u;
                h = (h ^ (uint)source) * 16777619u;
                return (int)h;
            }
        }

        /// <summary>
        /// <b>Where a staggered light's band ends.</b> The dusk is ONE window, the shared band's
        /// <paramref name="onDarkness"/>: a light whose own ramp starts inside it but runs past it (a house glow's
        /// material ramp, 0.35 + 0.3) is brought in to end there as the stagger takes over, so every staggered light
        /// is full by the end of the window. A light whose own ramp starts at or past that point keeps it, and a share
        /// of 0 leaves <paramref name="hi"/> untouched (the old gate). Mirrored in both HLSL copies.
        /// </summary>
        public static float StaggeredBandEnd(float lo, float hi, float onDarkness, float share)
        {
            float on = Mathf.Clamp01(onDarkness);
            if (lo >= on) return hi;
            return Mathf.Lerp(hi, Mathf.Min(hi, on), Mathf.Clamp01(share));
        }

        /// <summary>
        /// <b>One light's own ramp inside its band.</b> Given the band <paramref name="lo"/>..<paramref name="hi"/>
        /// (frame darkness), the light fades in across a ramp of width
        /// <c>fw = lerp(hi - lo, min(fade, hi - lo), share)</c> that starts <paramref name="phase"/> of the way
        /// along the room left over: <c>start = lo + phase · (hi - lo - fw)</c>. So every light is off at or below
        /// <c>lo</c> and full by <c>hi</c> whatever its phase, and a share of 0 is the band itself (the old gate).
        /// Returns (start, end).
        /// </summary>
        public static Vector2 StaggeredRamp(float lo, float hi, float phase, float share, float fade)
        {
            float w = Mathf.Max(hi - lo, 0f);
            float fw = Mathf.Lerp(w, Mathf.Min(Mathf.Max(fade, 1e-4f), w), Mathf.Clamp01(share));
            float start = lo + Mathf.Clamp01(phase) * (w - fw);
            return new Vector2(start, start + Mathf.Max(fw, 1e-4f));
        }

        /// <summary>
        /// <see cref="NightGate(float, float, float)"/> for a light that takes its OWN turn in the dusk: the same
        /// banded ramp, narrowed to this light's place in it by <see cref="StaggeredRamp"/> under the published
        /// stagger. <paramref name="keyPhase"/> is the light's <see cref="StaggerKeyPhase"/>; the seed's turn is
        /// added here. With no stagger published (share 0) it is the plain gate exactly. Mirrors
        /// <c>SpriteLightStaggeredGate</c> and the additive shader's gate.
        /// </summary>
        public static float StaggeredNightGate(float tintLuminance, float threshold, float softness, float keyPhase)
            => StaggeredNightGate(tintLuminance, threshold, softness, LampOffDarkness, LampOnDarkness,
                                  StaggerPhase(keyPhase, StaggerSeedOffset), StaggerShare, StaggerFade);

        /// <summary>The staggered gate with every input explicit (the pure form the tests drive). <paramref name="phase"/>
        /// is the light's final phase (seed's turn already added).</summary>
        public static float StaggeredNightGate(float tintLuminance, float threshold, float softness,
                                               float offDarkness, float onDarkness,
                                               float phase, float share, float fade)
        {
            float darkness = Mathf.Clamp01(1f - Mathf.Max(0f, tintLuminance));
            float lo = Mathf.Max(Mathf.Clamp01(threshold), Mathf.Clamp01(offDarkness));
            float hi = Mathf.Max(Mathf.Clamp01(threshold + Mathf.Max(softness, 1e-4f)), Mathf.Clamp01(onDarkness));
            hi = Mathf.Max(hi, lo + 1e-4f);
            hi = StaggeredBandEnd(lo, hi, onDarkness, share);
            Vector2 ramp = StaggeredRamp(lo, hi, phase, share, fade);
            return SmoothStep01(ramp.x, ramp.y, darkness);
        }

        /// <summary>The staggered gate with the cycle-off fallback (as <see cref="NightGateWithFallback"/>).</summary>
        public static float StaggeredNightGateWithFallback(float tintLuminance, float threshold, float softness,
                                                           bool cycleActive, float fallbackWhenNoCycle, float keyPhase)
        {
            if (!cycleActive) return Mathf.Clamp01(fallbackWhenNoCycle);
            return StaggeredNightGate(tintLuminance, threshold, softness, keyPhase);
        }

        private static float Frac01(float x) => x - Mathf.Floor(x);

        /// <summary>
        /// A light's gate ramp with the published lamp band folded in, as the (threshold, softness) pair a shader
        /// that does NOT read <c>_HHLampGate</c> itself is handed: the water's cone gate (HiddenHarboursWater is
        /// hash-pinned by SurfSequenceTests, so its gate stays the plain ramp and the band arrives in the data).
        /// The shader's <c>smoothstep(t, t + max(s, 1e-4), darkness)</c> on the result is
        /// <see cref="NightGate(float, float, float)"/>. Idempotent (a shader that also applies the band gets the
        /// same ramp); no band published returns the inputs untouched.
        /// </summary>
        public static Vector2 BandedGateRamp(float threshold, float softness)
        {
            if (LampOffDarkness <= 0f && LampOnDarkness <= 0f)
                return new Vector2(threshold, softness);
            float lo = Mathf.Max(Mathf.Clamp01(threshold), LampOffDarkness);
            float hi = Mathf.Max(Mathf.Clamp01(threshold + Mathf.Max(softness, 1e-4f)), LampOnDarkness);
            hi = Mathf.Max(hi, lo + 1e-4f);
            return new Vector2(lo, hi - lo);
        }

        /// <summary>
        /// The night-gate WITH the cycle-off fallback baked in: when the tint is unset/near-black (no cycle —
        /// EditMode, a bare art scene, the demo before Play), the day/night system isn't darkening anything,
        /// so a literal gate would be ambiguous. We then return <paramref name="fallbackWhenNoCycle"/> (default
        /// 1 = SHOW the light) so the beam is visible for tuning + the demo. Otherwise it is the normal
        /// <see cref="NightGate"/>. <paramref name="cycleActive"/> is the caller's "is the day/night cycle
        /// pushing a tint right now" decision (e.g. the tint global being meaningfully non-black).
        /// </summary>
        public static float NightGateWithFallback(float tintLuminance, float threshold, float softness,
                                                  bool cycleActive, float fallbackWhenNoCycle)
        {
            if (!cycleActive) return Mathf.Clamp01(fallbackWhenNoCycle);
            return NightGate(tintLuminance, threshold, softness);
        }

        /// <summary>
        /// RADIAL (distance) falloff of the glow, <c>1</c> at the centre .. <c>0</c> at/beyond
        /// <paramref name="range"/>. <paramref name="normalizedDistance"/> is distance/range in 0..1 (the
        /// shader works in normalized light space). The fade is a smooth <c>(1 − d)</c> shaped by
        /// <paramref name="edgeSoftness"/>: 0 ⇒ a fairly hard disc, 1 ⇒ a very soft halo. Monotonically
        /// decreasing in distance. Pure / deterministic — this is the exact curve the shader applies, mirrored
        /// here for the tests.
        /// </summary>
        public static float RadialFalloff(float normalizedDistance, float edgeSoftness)
        {
            float d = Mathf.Clamp01(normalizedDistance);
            float linear = 1f - d;                                  // 1 at centre, 0 at the edge
            // Soften: raise toward a gentler curve as softness rises (a soft halo) vs a near-linear disc.
            float power = Mathf.Lerp(2f, 0.6f, Mathf.Clamp01(edgeSoftness));
            return Mathf.Pow(Mathf.Clamp01(linear), power);
        }

        /// <summary>
        /// ANGULAR (cone) falloff of the glow, <c>1</c> on the beam axis .. <c>0</c> outside the cone. The
        /// cone is defined by its HALF-ANGLE: a point at angle <paramref name="angleFromAxisDeg"/> off the
        /// axis is fully lit inside the inner cone and fades to nothing by the
        /// <paramref name="coneHalfAngleDeg"/> edge across an <paramref name="angularSoftness"/> band (as a
        /// fraction of the half-angle). A half-angle of 180° (or more) is a full RADIAL glow (always 1 — the
        /// round lantern). A small half-angle is a tight BEAM. Monotonically non-increasing as the point swings
        /// off-axis. Pure / deterministic; mirrors the shader.
        ///
        /// <param name="angleFromAxisDeg">Angle (deg, ≥0) between the beam axis and the point being lit.</param>
        /// <param name="coneHalfAngleDeg">The cone's half-angle (deg). ≥180 ⇒ full radial (no angular cut).</param>
        /// <param name="angularSoftness">Fraction (0..1) of the half-angle over which the edge feathers in.</param>
        /// </summary>
        public static float ConeFalloff(float angleFromAxisDeg, float coneHalfAngleDeg, float angularSoftness)
        {
            float half = Mathf.Max(coneHalfAngleDeg, 0f);
            if (half >= 180f) return 1f;                            // full radial: no angular gate
            float a = Mathf.Abs(angleFromAxisDeg);
            float soft = Mathf.Clamp01(angularSoftness);
            float inner = half * (1f - soft);                      // fully lit out to here
            // Fade from the inner edge (1) to the half-angle (0); outside the cone → 0.
            return 1f - SmoothStep01(inner, half, a);
        }

        /// <summary>
        /// The full glow shape at a point: <see cref="RadialFalloff"/> × <see cref="ConeFalloff"/>, in
        /// <c>0..1</c>. The combined intensity profile of the light before colour, master intensity, the
        /// night-gate and flicker are applied. Pure / deterministic; the convenience the tests pin the shape
        /// with.
        /// </summary>
        public static float ShapeIntensity(float normalizedDistance, float edgeSoftness,
                                           float angleFromAxisDeg, float coneHalfAngleDeg, float angularSoftness)
            => RadialFalloff(normalizedDistance, edgeSoftness)
               * ConeFalloff(angleFromAxisDeg, coneHalfAngleDeg, angularSoftness);

        // ---- the WATER spotlight term (lit FROM WITHIN the water shader; ADR 0016) -----------------------
        //
        // The boat spotlight's additive QUAD lights LAND, but the URP 2D renderer draws the custom-shader WATER
        // SpriteRenderer over the MeshRenderer quad regardless of sortingOrder/depth (two quad-sort fixes failed).
        // The robust fix: the water shader LIGHTS ITSELF — the boat spotlight publishes its world-space cone as
        // GLOBAL shader uniforms (like _SunDir / _DayNightTint already are), and the water FRAGMENT adds the cone
        // illumination to its own col.rgb. Computed inside the water's own rendering, there is NO sorting
        // dependency — it cannot fail the way the quad did, and it composes naturally with the water's own
        // reflection/foam/palette layers. These pure functions are the EXACT maths the HLSL term mirrors, lifted
        // here so the cone/range/gate behaviour is unit-tested headless (the determinism guard, CLAUDE.md rule 5).
        //
        // COSINE-BASED cone (what the shader does, cheaper than degrees in HLSL): the beam axis is a unit vector
        // and a pixel is "inside the cone" when cos(angle from the axis) >= cos(halfAngle). The angular falloff is
        // a smoothstep on that cosine from the OUTER edge (cosHalf, fully off) up toward the INNER edge (cosInner,
        // fully on, the inner cone the soft band feathers from). BoatSpotlight publishes BOTH cosines so the
        // softness semantics match the existing ConeFalloff (a fraction of the half-angle) without recomputing
        // trig per pixel.

        /// <summary>
        /// The cosine of a cone HALF-ANGLE (degrees). The boat spotlight publishes this so the water shader can
        /// test "inside the cone" as <c>dot(beamDir, toPixelDir) >= cosHalfAngle</c> — a single dot, no per-pixel
        /// trig. Clamped to a valid half-angle. Pure / deterministic.
        /// </summary>
        public static float CosFromHalfAngleDeg(float halfAngleDeg)
            => Mathf.Cos(Mathf.Clamp(halfAngleDeg, 0f, 180f) * Mathf.Deg2Rad);

        /// <summary>
        /// ANGULAR (cone) falloff from the COSINE of the angle off the beam axis, <c>1</c> inside the inner cone
        /// .. <c>0</c> outside the half-angle. Mirrors <see cref="ConeFalloff"/> but in cosine space (what the
        /// shader uses): a smoothstep from <paramref name="cosHalfAngle"/> (the outer edge, off) up to
        /// <paramref name="cosInnerAngle"/> (fully on). Because cosine DECREASES as the angle grows, a point on
        /// the axis (cos = 1) is fully lit and a point at the half-angle (cos = cosHalfAngle) is off — and beyond
        /// the half-angle the smoothstep saturates to 0. Caller guarantees <c>cosInnerAngle >= cosHalfAngle</c>
        /// (a smaller inner angle ⇒ a larger cosine). Pure / deterministic.
        /// </summary>
        public static float ConeFalloffCos(float cosAngle, float cosHalfAngle, float cosInnerAngle)
            => SmoothStep01(cosHalfAngle, Mathf.Max(cosInnerAngle, cosHalfAngle + 1e-4f), cosAngle);

        /// <summary>
        /// The full WATER spotlight term at a world-space water pixel, in <c>0..1</c> (before colour, intensity
        /// and the night-gate): the radial falloff over the range × the cosine cone falloff. This is the exact
        /// shape the water fragment adds to <c>col.rgb</c> (scaled by colour × intensity × night-gate). Returns 0
        /// when the pixel is beyond the range or outside the cone; at the lamp itself the direction is undefined
        /// so it reads as on-axis (the bright core). Pure / deterministic — mirrors the HLSL <c>BoatLightTerm</c>.
        ///
        /// <param name="lampX">Lamp world X (the bow anchor).</param>
        /// <param name="lampY">Lamp world Y.</param>
        /// <param name="dirX">Beam axis world X (the boat heading, transform.up — assumed ~unit length).</param>
        /// <param name="dirY">Beam axis world Y.</param>
        /// <param name="pixelX">Water pixel world X.</param>
        /// <param name="pixelY">Water pixel world Y.</param>
        /// <param name="range">Throw distance (m); beyond this the term is 0.</param>
        /// <param name="cosHalfAngle">Cosine of the cone half-angle (the outer edge).</param>
        /// <param name="cosInnerAngle">Cosine of the inner (fully-lit) cone angle (>= cosHalfAngle).</param>
        /// <param name="edgeSoftness">Radial edge softness (0 hard disc .. 1 soft halo).</param>
        /// </summary>
        public static float WaterConeTerm(float lampX, float lampY, float dirX, float dirY,
                                          float pixelX, float pixelY, float range,
                                          float cosHalfAngle, float cosInnerAngle, float edgeSoftness)
        {
            float r = Mathf.Max(range, 1e-4f);
            float toX = pixelX - lampX;
            float toY = pixelY - lampY;
            float dist = Mathf.Sqrt(toX * toX + toY * toY);
            if (dist >= r) return 0f;                              // beyond the throw -> dark

            float nd = dist / r;                                  // 0 at the lamp .. 1 at the range edge
            float radial = RadialFalloff(nd, edgeSoftness);

            // direction lamp->pixel; at the lamp itself the direction is undefined -> treat as on-axis (core).
            float invDist = dist > 1e-5f ? 1f / dist : 0f;
            float ndx = toX * invDist;
            float ndy = toY * invDist;
            // normalize the beam axis defensively (the publisher sends ~unit, but be NaN-safe).
            float dlen = Mathf.Sqrt(dirX * dirX + dirY * dirY);
            float bdx = dlen > 1e-5f ? dirX / dlen : 0f;
            float bdy = dlen > 1e-5f ? dirY / dlen : 1f;
            float cosAngle = dist > 1e-5f ? (ndx * bdx + ndy * bdy) : 1f;   // 1 = on the beam axis
            float cone = ConeFalloffCos(cosAngle, cosHalfAngle, cosInnerAngle);

            return Mathf.Clamp01(radial * cone);
        }

        // ---- WAVE RELIEF: the beam lights the SEA'S SHAPE, not a flat disc (owner, 2026-08-28) ------------
        //
        // The owner's sentence: *"the spotlight over the water is just one uniform shape with a gentle
        // gradient. The light needs to affect the environment... it should highlight the water at crests and
        // be shadowed at the valleys of waves unless the proper light angle exposes them."*
        //
        // <see cref="WaterConeTerm"/> is that uniform shape — radial x cone, blind to the sea under it. The
        // RELIEF factor below is what makes the beam land ON the water: the shared wave field's ANALYTIC
        // slope (the same quantity the swell FACE SHADING already rides — ADR 0018, one field, one slope)
        // tilts each facet toward or away from THIS lamp, and the cone weight is scaled by the result.
        //
        // Why a LAMP is not the sun. The sun is a direction at infinity, so its face shading uses ONE world
        // vector for the whole sea. A lamp is a POINT at a HEIGHT, so the incidence direction is different at
        // every pixel: steep directly under the lamp, grazing at the far end of the throw. The consequences
        // the owner asked for fall out of that single fact, with no special cases:
        //   * a crest face turned toward the lamp gains flux, a trough wall and a back slope lose it;
        //   * a LOW/grazing lamp separates crest from trough hard and reaches INTO troughs, while a HIGH one
        //     flattens the sea toward a disc  -- his "unless the proper light angle exposes them";
        //   * and because the elevation to a fixed-height lamp falls off with distance, the FAR end of one
        //     beam is automatically more raking than its near end. Nobody has to author that.
        //
        // EXACTLY NEUTRAL ON FLAT WATER, BY CONSTRUCTION -- this is the load-bearing property, not a tuning.
        // The N.L is divided by the SAME dot product a FLAT facet would have had at the SAME pixel (lz), so
        // zero slope cancels to exactly 1 for ANY lamp geometry, at every pixel, in every sea. Glass calm
        // therefore keeps its mirror with a searchlight playing across it (the sacred calm, §11), and the
        // property is asserted rather than eyeballed -- see WaveReliefTests.
        //
        // Pure / deterministic; mirrors the HLSL <c>BeamRelief</c> in HiddenHarboursWater.shader exactly (the
        // twin, guarded against drift by a source assertion on the shader text).

        /// <summary>
        /// The per-channel floor on the lamp's normalized ELEVATION (<c>L.z</c>) used by
        /// <see cref="WaveReliefFactor"/>. As a lamp sinks toward the water plane the true relief contrast
        /// runs away to infinity (a facet tilted a hair toward a light at zero elevation catches everything);
        /// this bounds the sharpening at a physically-lit-looking maximum instead. Mirrors the shader's
        /// <c>BEAM_RELIEF_MIN_ELEVATION</c> default; the material exposes it so the owner can tune the rake.
        /// </summary>
        public const float BeamReliefMinElevation = 0.15f;

        /// <summary>
        /// The RELIEF factor at one water pixel: how much more (or less) light a SLOPED facet receives from a
        /// point lamp than FLAT water would at the same pixel. <c>1</c> = lit exactly as flat water (no
        /// change), <c>&gt;1</c> = a face tilted into the beam, <c>0</c> = turned away / self-shadowed.
        ///
        /// <para><b>Exactly 1 when the slope is zero</b>, for every lamp position, height and range -- the
        /// glass-calm guarantee, and the reason a spotlight sweeping a dead-flat sea still draws the mirror
        /// it draws today.</para>
        ///
        /// <para>The maths: the surface normal of a height field is <c>N ∝ (-sx, -sy, 1)</c>. With <c>L</c> the
        /// unit direction from the pixel TO the lamp, the received flux goes as <c>N·L</c>; dividing by the
        /// flat-water reference <c>L.z</c> at the same pixel normalizes out the cone's own falloff (which
        /// <see cref="WaterConeTerm"/> already carries) and leaves pure relief.</para>
        /// </summary>
        /// <param name="slopeX">Wave-field slope dh/dx at this pixel (dimensionless), from the shared field.</param>
        /// <param name="slopeY">Wave-field slope dh/dy at this pixel.</param>
        /// <param name="toLampX">Lamp world X minus pixel world X (metres).</param>
        /// <param name="toLampY">Lamp world Y minus pixel world Y (metres).</param>
        /// <param name="toLampZ">Lamp height above THIS pixel's water surface (metres; lamp height - wave height).</param>
        /// <param name="minElevation">Floor on the normalized elevation (see <see cref="BeamReliefMinElevation"/>).</param>
        /// <param name="maxGain">Upper bound on the returned factor (bounds crest sparkle; >= 1).</param>
        public static float WaveReliefFactor(float slopeX, float slopeY,
                                             float toLampX, float toLampY, float toLampZ,
                                             float minElevation, float maxGain)
        {
            float lenSq = toLampX * toLampX + toLampY * toLampY + toLampZ * toLampZ;
            if (lenSq < 1e-10f) return 1f;                  // at the lamp itself the direction is undefined
            float inv = 1f / Mathf.Sqrt(lenSq);
            float lx = toLampX * inv, ly = toLampY * inv, lz = toLampZ * inv;

            // Floor the elevation ONCE and use the SAME lz in both the numerator and the flat-water divisor,
            // so the zero-slope cancellation stays EXACT even for a lamp below the floor (a grazing beam).
            lz = Mathf.Max(lz, Mathf.Max(minElevation, 1e-4f));

            float sDotL = slopeX * lx + slopeY * ly;
            float invN = 1f / Mathf.Sqrt(1f + slopeX * slopeX + slopeY * slopeY);   // 1/|N|
            float relief = (lz - sDotL) * invN / lz;

            return Mathf.Clamp(relief, 0f, Mathf.Max(maxGain, 1f));
        }

        /// <summary>
        /// Blend a <see cref="WaveReliefFactor"/> toward flat-water neutrality by <paramref name="strength"/>.
        /// <paramref name="strength"/> <c>= 0</c> returns <b>exactly</b> <c>1</c> -- a bit-exact passthrough,
        /// so the dial at zero is provably today's shipped beam (the #680 strength-dial precedent). Mirrors
        /// the shader's <c>1.0 + (relief - 1.0) * strength</c>.
        /// </summary>
        public static float ApplyReliefStrength(float relief, float strength)
            => 1f + (relief - 1f) * Mathf.Max(strength, 0f);


        // ---- DAY/NIGHT PRE-COMPENSATION (the complete-dark fix) ------------------------------------------
        //
        // The day/night overlay MULTIPLIES the whole frame by _DayNightTint after the water renders (ADR 0013).
        // Anything the water shader ADDS to itself — the boat-spotlight beam, the reflected moon/glitter/stars —
        // was therefore crushed by the same multiply: at the shipped deepest night the tint is
        // skyTint(0.12, 0.16, 0.34) × the intensity floor 0.18 ≈ (0.022, 0.029, 0.061), so an authored beam
        // survived on screen at ~3-6%, blue-shifted (the owner's "the spotlight/moon vanish in complete dark").
        // The fix divides the additive term by the tint BEFORE the overlay so the multiply cancels — the same
        // pre-compensation pattern the palette guard-rail's day/night value floor already uses (ADR 0015). The
        // shader performs this in frag() AFTER the palette grade (the grade's saturated deep-night floor would
        // otherwise flatten lit-vs-unlit contrast, and its value ceiling would clamp the >1 compensated values);
        // this is the exact headless twin of that divide, tested in LightMathTests.

        /// <summary>
        /// The per-channel FLOOR of the day/night pre-compensation divide — mirrors the shader's
        /// <c>DN_COMP_MIN_CHANNEL</c>. It bounds the boost at ≤ <c>1/0.02 = 50×</c> so a near-zero tint channel
        /// can't explode the divide toward infinity. The shipped deepest-night tint channels
        /// (≈ 0.022, 0.029, 0.061) all EXCEED this floor, so at deepest night the cancellation is EXACT — no
        /// hue shift. NOTE: the whole scheme depends on HDR being ON (UniversalRP.asset <c>m_SupportsHDR: 1</c>)
        /// so the compensated &gt;1 values survive the framebuffer to reach the overlay's multiply.
        /// </summary>
        public const float DayNightCompensationMinChannel = 0.02f;

        /// <summary>
        /// PRE-COMPENSATE an additive light term for the day/night multiply overlay: divide each channel by
        /// <c>max(tint, minChannel)</c> so the overlay's downstream multiply by <paramref name="tint"/> cancels
        /// and the term reads ON SCREEN at its authored brightness regardless of how dark the night is. Mirrors
        /// the water shader's post-grade add EXACTLY (the headless determinism twin):
        /// <c>col.rgb += (dnSum &gt; 1e-3) ? add / max(tint.rgb, DN_COMP_MIN_CHANNEL) : add</c>.
        ///
        /// <para>Behaviour pinned by the tests: a ~white tint (cycle at full day) is a NO-OP (divide by 1);
        /// a near-black/unset tint (sum ≤ 1e-3 ⇒ the cycle is OFF — edit mode, a bare art scene, the demo)
        /// returns the term UNTOUCHED (there is no overlay to compensate for); otherwise the on-screen product
        /// <c>compensated × tint</c> equals the authored term whenever every tint channel ≥
        /// <paramref name="minChannel"/>, and the boost never exceeds <c>1/minChannel</c> per channel.</para>
        /// </summary>
        /// <param name="additive">The authored additive RGB term (beam / moon / stars), before the overlay.</param>
        /// <param name="tint">The published day/night multiply tint (<c>_DayNightTint</c>).</param>
        /// <param name="minChannel">Per-channel divide floor (use <see cref="DayNightCompensationMinChannel"/>).</param>
        public static Color CompensateForDayNightTint(Color additive, Color tint, float minChannel)
        {
            float sum = tint.r + tint.g + tint.b;
            if (sum <= 1e-3f) return additive;                     // cycle off/unset -> nothing to compensate
            float floorCh = Mathf.Max(minChannel, 1e-4f);          // defensive: a zero floor must never divide by 0
            return new Color(
                additive.r / Mathf.Max(tint.r, floorCh),
                additive.g / Mathf.Max(tint.g, floorCh),
                additive.b / Mathf.Max(tint.b, floorCh),
                additive.a);
        }

        /// <summary>
        /// A DETERMINISTIC flicker multiplier in <c>[1 − amount, 1]</c> — a lantern/torch's living wobble with
        /// NO <see cref="System.Random"/> (rule 5). It is a pure function of <c>(seed, time)</c>: a couple of
        /// hashed sine waves at incommensurate rates give an organic, non-repeating-looking but fully
        /// reproducible flicker. <paramref name="amount"/> 0 ⇒ steady (always 1); 1 ⇒ flickers down to 0.
        /// <paramref name="speed"/> scales how fast it wobbles. Same <c>(seed, time)</c> ⇒ same value, every
        /// time, on every machine — so two runs of the demo flicker identically.
        ///
        /// <param name="seed">Per-light constant (e.g. its instance id hashed) so two lights flicker out of phase.</param>
        /// <param name="time">A monotonic time (seconds). The component feeds the deterministic game/real time.</param>
        /// </summary>
        public static float Flicker(int seed, float time, float amount, float speed)
        {
            float amt = Mathf.Clamp01(amount);
            if (amt <= 0f) return 1f;
            float phase = Hash01(seed) * Mathf.PI * 2f;             // per-light phase offset (no two in lockstep)
            float s = Mathf.Max(speed, 0f);
            // Two incommensurate sines → an organic, non-obviously-periodic wobble. Map to 0..1.
            float w = 0.6f * Mathf.Sin(time * (6.3f * s) + phase)
                    + 0.4f * Mathf.Sin(time * (11.1f * s) + phase * 1.7f);
            float n01 = (w + 1f) * 0.5f;                            // -1..1 → 0..1
            return 1f - amt * (1f - n01);                           // [1-amt .. 1]
        }

        /// <summary>
        /// The final additive RGB an additive light contributes at a point, before the GPU adds it to the
        /// frame: <c>color × intensity × shape × nightGate × flicker</c>. The single composition the shader
        /// performs, exposed here so the tests pin the whole pipeline (e.g. invisible at noon, full at night).
        /// Alpha carries the same scalar (for an SrcAlpha-One additive blend). Pure / deterministic.
        /// </summary>
        public static Color AdditiveContribution(Color color, float intensity, float shape, float nightGate,
                                                 float flicker)
        {
            float k = Mathf.Max(intensity, 0f) * Mathf.Clamp01(shape) * Mathf.Clamp01(nightGate)
                    * Mathf.Clamp01(flicker);
            return new Color(color.r * k, color.g * k, color.b * k, k);
        }

        /// <summary>
        /// The world-space DEPTH (Z) at which to place the additive-light quad so it composites ABOVE the world
        /// sprites: just in front of the camera, mirroring how the day/night overlay sits at the camera near
        /// plane. This is the world-depth half of the "the beam lit land but NOT the water" fix (ADR 0016): in
        /// the URP 2D renderer a MeshRenderer at the SAME world depth as a big water/ground SPRITE can be
        /// overdrawn by it regardless of sorting order, so we pull the light to the camera's (closest) depth —
        /// the trick the overlay already uses to reliably draw over the water. Pure function of the camera's
        /// Z + forward-Z, the near plane and the offset, so it is unit-tested headless. For a 2D ortho camera
        /// (forward ≈ +Z, camera behind the scene at a negative Z) this resolves to
        /// <c>cameraZ + (nearClip + offset)</c> — a small step from the camera toward the scene. Look-direction
        /// agnostic via <paramref name="cameraForwardZ"/>. Presentation only: the light is ZTest Always +
        /// additive, so changing the quad's depth never changes the LOOK under an orthographic camera (depth
        /// doesn't affect screen X/Y) — only the compositing order.
        /// </summary>
        public static float CameraDepthZ(float cameraZ, float cameraForwardZ, float nearClip, float offset)
            => cameraZ + cameraForwardZ * (Mathf.Max(nearClip, 0f) + Mathf.Max(offset, 0f));

        // ---- the BOAT-SPOTLIGHT BOUNCE (the lamp rocks with the hull; ADR 0018 B2 read) ------------------
        //
        // The boat spotlight lives on the STEADY physics ROOT (correct for AIMING — the cone follows the bow
        // and does NOT inherit the visual's counter-rotation), so it does not share the wave ROCK the hull's
        // visual gets (BoatWaveMotion bobs/rolls the FishingBoatVisual child, B2). A lamp mounted on a rolling
        // deck should BOB and SWAY with that rock — so BoatSpotlight reads the hull's current bob (a screen-Y
        // offset) + roll (a small tilt) off the visual and feeds them here to nudge the PUBLISHED beam:
        //   • the lamp POSITION offsets vertically by the bob (a mounted lamp rides up/down with the deck), and
        //   • the beam DIRECTION sways by a small angle proportional to the roll (the cone leans as the deck
        //     tilts) — subtle, a mounted light sways a little, not wildly.
        // PURE + deterministic (no scene/GPU/RNG): a headless twin of what the component publishes, so the
        // bob→offset + roll→sway mapping is unit-tested (rule 5). Zero rock (glass calm) => zero offset AND the
        // beam direction returned UNCHANGED (the cone sits exactly still) — the identity the tests pin.

        /// <summary>
        /// The vertical (world-Y) POSITION offset to add to the published lamp position from the hull's current
        /// BOB, in world units: simply <c>bob × scale</c>. A mounted lamp rides up and down with the deck. Zero
        /// bob (or zero scale) ⇒ zero offset (glass calm ⇒ the lamp sits still). Linear + monotonic in bob;
        /// pure / deterministic. Kept separate from the sway so each half is pinned independently by the tests.
        /// </summary>
        public static float BounceLampYOffset(float bob, float scale)
            => bob * scale;

        /// <summary>
        /// Sway the beam DIRECTION by the hull's current ROLL: rotate <paramref name="beamDir"/> about the
        /// screen normal by <c>roll × degreesPerRoll</c> degrees (a subtle lean — a mounted light sways a
        /// LITTLE with the deck, not wildly). Zero roll (or zero degreesPerRoll) ⇒ the direction is returned
        /// UNCHANGED (glass calm ⇒ the cone points exactly where it aimed). The input need not be unit length;
        /// the output preserves its magnitude (a pure rotation). Pure / deterministic — the headless twin of the
        /// sway the component applies before publishing. A degenerate (near-zero) beamDir is returned as-is.
        ///
        /// <param name="beamDir">The aimed beam axis (the boat heading, transform.up) — rotated, not normalized.</param>
        /// <param name="rollDegrees">The hull's current visual roll (degrees; sign carries the lean direction).</param>
        /// <param name="degreesPerRoll">Sway gain: swayed angle = rollDegrees × this. Small (e.g. 0.5) = subtle.</param>
        /// </summary>
        public static Vector2 BounceSwayDir(Vector2 beamDir, float rollDegrees, float degreesPerRoll)
        {
            if (beamDir.sqrMagnitude < 1e-12f) return beamDir;         // no aim to sway
            float swayDeg = rollDegrees * degreesPerRoll;
            if (Mathf.Abs(swayDeg) < 1e-6f) return beamDir;            // glass calm ⇒ exactly unchanged
            float rad = swayDeg * Mathf.Deg2Rad;
            float c = Mathf.Cos(rad), s = Mathf.Sin(rad);
            // Standard 2D rotation (CCW for +angle): preserves |beamDir| (pure rotation, no scale).
            return new Vector2(beamDir.x * c - beamDir.y * s,
                               beamDir.x * s + beamDir.y * c);
        }

        // ---- small pure helpers -------------------------------------------------------------------------

        /// <summary>Smoothstep returning 0 below <paramref name="a"/>, 1 above <paramref name="b"/>, smooth between. Order-safe.</summary>
        public static float SmoothStep01(float a, float b, float x)
        {
            if (b <= a) return x >= b ? 1f : 0f;                    // degenerate band → a hard step
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        // ---- the GROUND POOL: what a lamp does to the ground, not to the frame ---------------------------
        //
        // ⭐⭐ THE POOL AND THE BLOOM ARE DIFFERENT PICTURES OF THE SAME LAMP, and #733 separated them. The
        // BLOOM is the fitting glowing (an additive quad the size of the lantern); the POOL is the patch of
        // ground the lantern makes brighter, and it is what these three functions shape. They mirror
        // HiddenHarboursLampPool.shader line for line — the LightMath/shader contract every other light term
        // in this project keeps — so the look can be reasoned about and pinned headless.

        /// <summary>
        /// <b>How squarely a lamp at <paramref name="lampHeightMetres"/> strikes the ground
        /// <paramref name="groundDistanceMetres"/> away from its foot</b> — <c>h / sqrt(h² + d²)</c>, the
        /// cosine between the lamp's incident ray and the ground's own normal. 1 directly underneath, falling
        /// toward 0 out at the rim.
        ///
        /// <para><b>⭐ It is the whole difference between a lamp and the sun, and it is why a pool cannot be a
        /// disc.</b> The sun is a direction at infinity, so every pixel of ground receives it at the same
        /// angle and a flat sheet is the honest answer. A lamp is a POINT at a HEIGHT: the ground under it is
        /// lit square-on and the ground at the rim is grazed, so the pool has a shape before any falloff is
        /// applied. A 7.8 m flood mast pools broad and even; a 2.46 m lantern post pools tight and drops away
        /// fast. Neither is tuned — both fall out of this one line, which is the same
        /// <c>h/√(h²+d²)</c> the water's beam relief (#691) and the cast shadows' rake (#698) already take
        /// their lamp geometry from.</para>
        ///
        /// <para>A lamp with no published height (0) returns 0: a light that will not say how high it is
        /// cannot claim to shape the ground, and drawing it as a flat disc is exactly the bug this replaces.
        /// </para>
        /// </summary>
        public static float GroundIncidence(float lampHeightMetres, float groundDistanceMetres)
        {
            float h = Mathf.Max(lampHeightMetres, 0f);
            if (h <= 0f) return 0f;
            float d = Mathf.Max(groundDistanceMetres, 0f);
            return h / Mathf.Sqrt(h * h + d * d);
        }

        /// <summary>
        /// The pool's edge: 1 out to <c>reach × (1 − softness)</c>, smoothly to 0 at <paramref name="reachMetres"/>.
        /// A lamp's light does not stop at a line, and a hard rim is the tell of a decal.
        /// </summary>
        public static float PoolFalloff(float groundDistanceMetres, float reachMetres, float edgeSoftness)
        {
            float reach = Mathf.Max(reachMetres, 1e-4f);
            float inner = reach * (1f - Mathf.Clamp01(edgeSoftness));
            return 1f - SmoothStep01(inner, reach, Mathf.Max(groundDistanceMetres, 0f));
        }

        /// <summary>
        /// <b>The pool's angular gate</b> — the CPU twin of the cone line in <c>HiddenHarboursLampPool.shader</c>.
        /// An aimed lamp (the searchlight on a dock) pools a feathered wedge: a smoothstep from
        /// <paramref name="cosHalf"/> over <c>(1 − cosHalf) × softness</c>. A RADIAL lamp ships
        /// <c>cosHalf ≤ −1</c> and is open in every direction.
        ///
        /// <para><b>⚠ THE RADIAL CASE IS A BRANCH, NOT THE CONE WITH THE GATE WIDE OPEN.</b> At cosHalf −1 the
        /// feather runs from −1 to <c>−1 + 2 × softness</c>, so with the shipped softness 0.35 every direction
        /// within about 45° of straight AWAY from the axis was dimmed, down to nothing at −1. The axis is up the
        /// screen, so every radial lamp in the game left a dark wedge on the ground directly south of it: the
        /// missing slice of the St Peters dock.</para>
        /// </summary>
        public static float PoolCone(float cosAngle, float cosHalf, float edgeSoftness)
        {
            if (cosHalf <= RadialCosHalf) return 1f;
            float band = Mathf.Max(1f - cosHalf, 1e-3f) * Mathf.Clamp01(edgeSoftness);
            return SmoothStep01(cosHalf, cosHalf + band, cosAngle);
        }

        /// <summary>At or below this a pool's cone is a radial lamp: open in every direction.</summary>
        public const float RadialCosHalf = -0.9999f;

        /// <summary>
        /// A lamp ON A WALL lights only what is in front of the wall: 1 for a ground point well out from
        /// the wall line, 0 well behind it, a smoothstep over <paramref name="softMetres"/> either side.
        /// <paramref name="toFrag"/> is the ground point minus the lamp's foot, <paramref name="facing"/> the
        /// way the wall faces, <paramref name="wallBackMetres"/> how far behind the foot the wall line
        /// stands. A zero facing is a free-standing lamp: 1 everywhere. In this view what lies behind a
        /// south wall's line is the wall itself above the lamp, its eave, a canopy over a door and the
        /// roof, which is why a window's spill no longer climbs onto them. Twin of the pool shader's step 4.
        /// </summary>
        public static float PoolWallGate(Vector2 toFrag, Vector2 facing, float wallBackMetres, float softMetres)
        {
            if (facing.sqrMagnitude <= 1e-6f) return 1f;
            float ahead = Vector2.Dot(toFrag, facing.normalized) + wallBackMetres;
            float ws = Mathf.Max(softMetres, 1e-3f);
            return SmoothStep01(-ws, ws, ahead);
        }

        /// <summary>
        /// Where a lamp at <paramref name="heightMetres"/>, its beam tilted <paramref name="tiltDownDegrees"/>
        /// below the horizontal and spread <paramref name="halfAngleDegrees"/> either side, lights the flat
        /// ground: the beam's LOWER edge lands at <paramref name="startMetres"/> ahead of the lamp's foot, its
        /// axis at <paramref name="fullMetres"/>. A worn headlamp is the case: at 1.7 m, tilted 30 degrees,
        /// the ground lights from about 1.4 m ahead of his feet and is full at about 2.9 m, not at his toes.
        /// Angles are clamped inside (1, 89) degrees so neither distance is infinite or zero.
        /// </summary>
        public static void HeadlampThrow(float heightMetres, float tiltDownDegrees, float halfAngleDegrees,
                                         out float startMetres, out float fullMetres)
        {
            float h = Mathf.Max(0f, heightMetres);
            float axis = Mathf.Clamp(tiltDownDegrees, 1f, 89f);
            float lower = Mathf.Clamp(tiltDownDegrees + Mathf.Max(0f, halfAngleDegrees), 1f, 89f);
            startMetres = h / Mathf.Tan(lower * Mathf.Deg2Rad);
            fullMetres = Mathf.Max(startMetres, h / Mathf.Tan(axis * Mathf.Deg2Rad));
        }

        /// <summary>
        /// The throw gate of a tilted lamp at a ground point: 0 nearer than <paramref name="startMetres"/>
        /// along <paramref name="axis"/> (behind the lamp too), 1 from <paramref name="fullMetres"/>, a
        /// smoothstep between. No throw (full not past start) = 1 everywhere. Twin of the throw step in the
        /// pool shader and the hull overlay, and the shadow system multiplies a caster's shadow by it, so a
        /// shadow is never thrown across ground the lamp does not light.
        /// </summary>
        public static float ThrowGate(Vector2 toFrag, Vector2 axis, float startMetres, float fullMetres)
        {
            if (fullMetres <= startMetres + 1e-4f) return 1f;
            float along = Vector2.Dot(toFrag, axis.sqrMagnitude > 1e-8f ? axis.normalized : Vector2.up);
            return SmoothStep01(startMetres, fullMetres, along);
        }

        // ==== a lamp lights the FACES of a mesh it can see (ADR 0016, "lamps light what they can see") ====
        //
        // The pool's ground term h/√(h²+d²) is N·L for one normal, straight up, at one height, zero. A mesh
        // pixel (a hull, a vehicle, a camper) has its own normal and its own height, and the hull pass
        // already knows both: its depth (world z) per pixel, kept for the pools as _HHHullDepthTex. These are
        // the CPU twins of HiddenHarboursLampPool.shader's hull path, line for line.
        //
        // The frame both sides use is the POOL'S OWN: x and y are world x and the world y of the ground
        // point under the pixel (the units the pool measures its reach in), z is metres above the still sea.
        // A deck seen square under its lamp therefore reads exactly the ground pool's number.

        /// <summary>
        /// The plane that turns a hull pixel's world (y, z) into metres above the still sea: <c>h = P.y·y +
        /// P.z·z + P.w</c>. The hull's depth is UNsheared (the facet pass writes <c>wpos.z</c> before ADR
        /// 0033's shear), so the y coefficient carries the shear: <c>(g + cos)·sin</c>. The same plane
        /// <c>HullCausticLighting</c> measures her wet band with. Zero (no height) when no displaced sea
        /// publishes a frame, which turns the hull path off.
        /// </summary>
        public static Vector4 HullHeightPlane(float referenceY, float cosElev, float sinElev, float baseZ, float shear)
        {
            float y = (shear + cosElev) * sinElev;
            return new Vector4(0f, y, -sinElev, sinElev * baseZ - y * referenceY);
        }

        /// <summary>A hull pixel's point in the pool's frame: <c>(x, y − h·heightScale, h)</c>, where h is
        /// its height above the still sea (<see cref="HullHeightPlane"/>) and <paramref name="heightScale"/>
        /// is how far up the screen one metre of height draws (<c>IsoGround.HeightScale</c>).</summary>
        public static Vector3 HullPoint(float worldX, float worldY, float depthZ, Vector4 plane, float heightScale)
        {
            float h = plane.y * worldY + plane.z * depthZ + plane.w;
            return new Vector3(worldX, worldY - h * heightScale, h);
        }

        /// <summary>The way the camera looks, in the pool's frame: one metre of world z deeper is
        /// <c>P.z</c> metres of height and <c>−P.z·heightScale</c> of ground y. A face whose normal does not
        /// point against it is a far side, and <see cref="HullFaceNormal"/> turns it round.</summary>
        public static Vector3 HullViewDirection(Vector4 plane, float heightScale) =>
            new Vector3(0f, -plane.z * heightScale, plane.z);

        /// <summary>
        /// The face at a pixel, from the pixel's point and its neighbours one pixel across and one pixel
        /// down: the normalised cross product, turned to face the camera. The shader picks, on each axis, the
        /// neighbour on the same hull with the smaller depth step (so an edge between two faces, or a hull
        /// over the sea, does not bend the normal); this is the arithmetic once they are chosen. A degenerate
        /// triple answers straight up, the ground's own normal.
        /// </summary>
        public static Vector3 HullFaceNormal(Vector3 alongX, Vector3 alongY, Vector3 view)
        {
            Vector3 n = Vector3.Cross(alongX, alongY);
            float len = n.magnitude;
            if (len < 1e-8f) return Vector3.forward;   // (0,0,1): up, in the pool's frame
            n /= len;
            return Vector3.Dot(n, view) > 0f ? -n : n;
        }

        /// <summary>
        /// <b>How much a lamp lifts one face of a mesh</b>, as the pool's multiplier: the pool's base gain ×
        /// <c>N·L</c> (zero on a face turned away) × the pool's own edge and cone over the GROUND distance
        /// from the lamp's foot. <paramref name="lampFoot"/> is the lamp's ground point (the pool's
        /// <c>WorldOrigin</c>) and <paramref name="lampSeaHeight"/> its fitting's height above the still sea.
        /// </summary>
        public static float HullFaceGain(float baseGain, Vector3 normal, Vector3 point, Vector2 lampFoot,
                                         float lampSeaHeight, float reachMetres, float edgeSoftness,
                                         float cosHalf, Vector2 coneAxis)
        {
            Vector3 toLamp = new Vector3(lampFoot.x - point.x, lampFoot.y - point.y, lampSeaHeight - point.z);
            float dist = toLamp.magnitude;
            if (dist < 1e-5f) return Mathf.Max(baseGain, 0f) * PoolFalloff(0f, reachMetres, edgeSoftness);
            float facing = Mathf.Clamp01(Vector3.Dot(normal, toLamp) / dist);
            Vector2 ground = new Vector2(point.x - lampFoot.x, point.y - lampFoot.y);
            float d = ground.magnitude;
            float aligned = d > 1e-4f ? Vector2.Dot(ground / d, coneAxis) : 1f;
            return Mathf.Max(baseGain, 0f) * facing * PoolFalloff(d, reachMetres, edgeSoftness)
                 * PoolCone(aligned, cosHalf, edgeSoftness);
        }

        /// <summary>
        /// <b>The pool's gain BEFORE the ground's own geometry — the part that is per-lamp, per-frame, and
        /// therefore computed once on the CPU rather than a million times in the fragment.</b>
        ///
        /// <para><b>⚠⚠ THE DIVISION BY THE TINT IS THE WHOLE OF THIS FUNCTION, and leaving it out produced a
        /// pool that was working and invisible.</b> A multiply is bounded by what it multiplies. ADR 0013's
        /// whole-frame tint has already crushed the pier to a mean luminance of about 0.04 by the time this
        /// pass runs, so <c>dst × 1.6</c> lifts a plank by 0.02 — six values in a 0..255 read-back, under
        /// any threshold worth setting. Measured, on the real pier, before this line existed: <b>zero</b>
        /// pixels changed.</para>
        ///
        /// <para>Dividing by the night's own luminance is not a fudge to get a number up; it is what makes
        /// the picture physically right. The ground's radiance is <c>albedo × (ambient + lamp)</c>, and the
        /// frame is holding <c>albedo × ambient</c> — so the factor that reconstructs it is exactly
        /// <c>1 + lamp/ambient</c>. The darker the night, the larger the multiplier, and the result lands in
        /// the same place either way. It is the same compensation <c>SpriteLightCompensateForDayNight</c>
        /// makes for the lit-decor path and the water's moon glitter, for the same reason, and
        /// [[a-pre-multiply-lift-cannot-make-a-lit-window]] is the general law: <i>check what your pixel is
        /// multiplied by before designing a lift into it.</i></para>
        ///
        /// <para><paramref name="strength"/> reads as <i>how close to fully lit the ground under this lamp
        /// comes back</i>: 1 means the ground returns roughly what it would in open light, 0 means no pool.
        /// </para>
        /// </summary>
        public static float PoolBaseGain(float strength, float intensity, float nightGate,
                                         float tintLuminance, float maxGain = MaxPoolGain)
        {
            float ambient = Mathf.Max(tintLuminance, MinPoolAmbientLuminance);
            float gain = Mathf.Max(strength, 0f) * Mathf.Max(intensity, 0f) * Mathf.Clamp01(nightGate) / ambient;
            return Mathf.Clamp(gain, 0f, Mathf.Max(maxGain, 0f));
        }

        /// <summary>
        /// <b>What the ground returns, as a multiple of what it already returns.</b> The whole pool term at a
        /// point: <see cref="PoolBaseGain"/> shaped by the ground's own geometry — incidence × falloff.
        ///
        /// <para><b>⚠ IT IS A MULTIPLIER, NOT AN ADDITION, and that is the answer to the owner's complaint.</b>
        /// ADR 0016's additive quad ADDS a sheet of cream to the frame — so at any strength that reads, it
        /// saturates, and the planks, the bollards and the post inside it stop existing. The pool instead
        /// SCALES what is already on the screen (<c>dst × (1 + gain)</c>, the shader's <c>Blend DstColor
        /// One</c>): a plank stays a plank and a dark gap stays dark, because a uniform scale leaves relative
        /// contrast untouched — provably, since contrast is a ratio and both its terms scale together. That
        /// is what "modulating what the ground returns" means, and it is the one thing an additive quad can
        /// never do. It is also the exact mirror of the sun's shade arm (#727), which multiplies DOWN by
        /// <c>Blend Zero SrcColor</c>: shade darkens what is there, a lamp brightens it.</para>
        /// </summary>
        public static float PoolGain(float baseGain, float lampHeightMetres, float groundDistanceMetres,
                                     float reachMetres, float edgeSoftness)
        {
            return Mathf.Max(baseGain, 0f)
                 * GroundIncidence(lampHeightMetres, groundDistanceMetres)
                 * PoolFalloff(groundDistanceMetres, reachMetres, edgeSoftness);
        }

        /// <summary>
        /// The ceiling on a pool's gain — how many times over the crushed night frame a lamp may lift the
        /// ground. It exists because the tint division is a DIVISION: a moonless 02:00 (luminance 0.02) with
        /// a bright lamp would otherwise ask for a factor of fifty and clip the ground to white, which is the
        /// flattening the additive disc was refused for arriving through the other door.
        /// </summary>
        public const float MaxPoolGain = 8f;

        /// <summary>
        /// <b>The LAMP look's shape at one point</b> — the headless mirror of the additive shader's
        /// core-and-halo branch, so the picture can be pinned without a GPU.
        ///
        /// <para>Inside <paramref name="coreRadius01"/> (a fraction of the throw) the answer is 1: a
        /// flat hot core. From the core's edge out to the throw it is the halo: a linear fade cut into
        /// <paramref name="bandSteps"/> flat bands and scaled by <paramref name="haloStrength"/>. Past
        /// the throw it is 0. With no bands the halo is the plain linear fade.</para>
        /// </summary>
        public static float LampShape(float dist01, float coreRadius01, float haloStrength, int bandSteps)
        {
            float d = Mathf.Max(dist01, 0f);
            float core = Mathf.Clamp01(coreRadius01);
            if (d <= core) return 1f;
            float lin = Mathf.Clamp01(1f - (d - core) / Mathf.Max(1f - core, 1e-4f));
            float halo = bandSteps >= 1 ? Mathf.Ceil(lin * bandSteps) / bandSteps : lin;
            return halo * Mathf.Clamp01(haloStrength);
        }

        /// <summary>The most each channel of the night frame may be lifted before the ground passes
        /// <paramref name="holdAt"/> of full day: the frame holds albedo x tint, so that is holdAt / tint, and never
        /// under 1 (a pool never darkens).</summary>
        public static Vector4 PoolHold(Color tint, float holdAt, bool linearFrame)
        {
            Color t = linearFrame ? tint.linear : tint;
            return new Vector4(Mathf.Max(holdAt / Mathf.Max(t.r, MinIndoorTintChannel), 1f),
                               Mathf.Max(holdAt / Mathf.Max(t.g, MinIndoorTintChannel), 1f),
                               Mathf.Max(holdAt / Mathf.Max(t.b, MinIndoorTintChannel), 1f), 0f);
        }

        /// <summary>The floor under the night's ambient luminance in <see cref="PoolBaseGain"/>. A tint of
        /// zero is a frame with no cycle running, not an infinitely dark one.</summary>
        public const float MinPoolAmbientLuminance = 0.02f;

        /// <summary>The floor under one LINEAR tint channel in <see cref="IndoorPoolColor"/>, and the
        /// reference luminance below which there is no tint to take out (no cycle running).</summary>
        public const float MinIndoorTintChannel = 1e-4f;

        /// <summary>
        /// <b>A lamp in a room lights the room in the room's own colours.</b> The pool multiplies the frame,
        /// and the frame already holds <c>albedo × tint</c>: one gain for all three channels gives back
        /// <c>albedo × tint × (1 + gain × lamp)</c>, so the light the lamp ADDS carries the evening's hue too.
        /// At dusk that tint is deep orange, and a lit room went one flat orange however bright the lamps were.
        ///
        /// <para>This returns the colour a lamp marked as being in a room ships to the pool instead: each
        /// channel of the lamp's colour scaled by <c>reference / tint_c</c>, where <c>reference</c> is the
        /// tint's own Rec. 709 luminance. The added light is then <c>albedo × reference × gain × lamp</c> —
        /// the surface's own colour under the lamp's own colour, at the brightness the lamp had before
        /// (a neutral tint changes nothing, and a neutral lamp's added luminance is unchanged). The room's
        /// unlit part keeps the tint, so the room still reads as evening and still goes dim when no lamp is
        /// on. The sums are done in linear light when the project renders linear, which is where the blend
        /// happens.</para>
        ///
        /// <para><paramref name="ownColour"/> blends from the lamp's colour untouched (0, bit for bit) to the
        /// full correction (1); between them the lamp light keeps that share of the evening's hue. <paramref name="maxChannelLift"/> caps how many times over any one channel is
        /// lifted, so a tint with an almost-empty channel cannot ask the pool for a spike.</para>
        /// </summary>
        public static Color IndoorPoolColor(Color lamp, Color tint, float ownColour, float maxChannelLift,
                                            bool linearSpace)
        {
            float w = Mathf.Clamp01(ownColour);
            if (w <= 0f) return lamp;
            float tr = linearSpace ? Mathf.GammaToLinearSpace(tint.r) : tint.r;
            float tg = linearSpace ? Mathf.GammaToLinearSpace(tint.g) : tint.g;
            float tb = linearSpace ? Mathf.GammaToLinearSpace(tint.b) : tint.b;
            float reference = 0.2126f * tr + 0.7152f * tg + 0.0722f * tb;
            if (reference <= MinIndoorTintChannel) return lamp;
            float cap = Mathf.Max(maxChannelLift, 1f);
            return new Color(
                IndoorPoolChannel(lamp.r, tr, reference, w, cap, linearSpace),
                IndoorPoolChannel(lamp.g, tg, reference, w, cap, linearSpace),
                IndoorPoolChannel(lamp.b, tb, reference, w, cap, linearSpace),
                lamp.a);
        }

        /// <summary>
        /// <b>The even light of a lit room</b>: the per-channel factor a lit room's own pixels are multiplied
        /// by, over the frame the day/night tint has already darkened. The frame holds <c>albedo × tint</c>;
        /// this returns <c>F = A / tint</c>, so the room ends up holding <c>albedo × A</c>, where the room's
        /// ambient <c>A</c> is built from the tint in two steps, both dialled in data:
        /// <list type="number">
        /// <item><b>The evening's hue, partly taken out.</b> <c>A = lerp(tint, Y × w, share)</c>, where
        /// <c>Y</c> is the tint's Rec. 709 luminance and <c>w</c> is the room light's colour scaled to unit
        /// luminance. The brightness is the tint's; only its hue moves toward the room light's.</item>
        /// <item><b>A floor of brightness.</b> Where the tint is darker than <paramref name="floorLuminance"/>,
        /// room light of colour <c>w</c> makes up the difference, so a lit room at midnight is not as dark
        /// as the night outside.</item>
        /// </list>
        /// The factor is capped per channel at <paramref name="maxLift"/> and blended from 1 (nothing) by
        /// <paramref name="lit"/>, how lit the room's lamps are (their night gate), so the room follows the
        /// outdoor grade exactly when its lamps are out and eases in as they come on. Sums are in linear
        /// light when the project renders linear; the factor is a linear multiplier then.
        /// </summary>
        public static Vector3 RoomAmbientFactor(Color tint, Color roomLight, float share, float floorLuminance,
                                                float maxLift, float lit, bool linearSpace)
        {
            float k = Mathf.Clamp01(lit);
            if (k <= 0f) return Vector3.one;
            Vector3 t = linearSpace ? Linear(tint) : new Vector3(tint.r, tint.g, tint.b);
            float y = Rec709(t);
            if (y <= MinIndoorTintChannel) return Vector3.one;
            Vector3 w = linearSpace ? Linear(roomLight) : new Vector3(roomLight.r, roomLight.g, roomLight.b);
            float wy = Rec709(w);
            w = wy > MinIndoorTintChannel ? w / wy : Vector3.one;
            float s = Mathf.Clamp01(share);
            float deficit = Mathf.Max(0f, floorLuminance - y);
            float cap = Mathf.Max(maxLift, 1f);
            return new Vector3(
                RoomAmbientChannel(t.x, y, w.x, s, deficit, cap, k),
                RoomAmbientChannel(t.y, y, w.y, s, deficit, cap, k),
                RoomAmbientChannel(t.z, y, w.z, s, deficit, cap, k));
        }

        /// <summary>The room's ambient as the colour a tint is held in (sRGB in a linear project): the tint
        /// times <see cref="RoomAmbientFactor"/>. What a lamp in that room should treat as its night, since
        /// that is what the frame under it now holds.</summary>
        public static Color RoomAmbientTint(Color tint, Vector3 factor, bool linearSpace)
        {
            if (!linearSpace)
                return new Color(tint.r * factor.x, tint.g * factor.y, tint.b * factor.z, tint.a);
            return new Color(Mathf.LinearToGammaSpace(Mathf.GammaToLinearSpace(tint.r) * factor.x),
                             Mathf.LinearToGammaSpace(Mathf.GammaToLinearSpace(tint.g) * factor.y),
                             Mathf.LinearToGammaSpace(Mathf.GammaToLinearSpace(tint.b) * factor.z), tint.a);
        }

        /// <summary>
        /// How many times brighter a lit room's ambient is than the outdoor tint it replaced: the luminance of
        /// the room's ambient over the tint's, both taken in the project's colour space (1 when no tint).
        /// </summary>
        public static float RoomAmbientRatio(Color tint, Color roomTint, bool linearSpace)
        {
            Vector3 t = linearSpace ? Linear(tint) : new Vector3(tint.r, tint.g, tint.b);
            Vector3 r = linearSpace ? Linear(roomTint) : new Vector3(roomTint.r, roomTint.g, roomTint.b);
            float y = Rec709(t);
            return y > MinIndoorTintChannel ? Mathf.Max(0f, Rec709(r)) / y : 1f;
        }

        /// <summary>
        /// <b>A lamp's pool inside a lit room never burns hotter than it did before the room was lit.</b> The
        /// pool's gain against the room's ambient (<paramref name="roomGain"/>) would put its brightest patch at
        /// ambient x (1 + gain); the same patch outdoors-lit was tint x (1 + <paramref name="outdoorGain"/>),
        /// and the room's ambient is <paramref name="ambientRatio"/> times the tint. Anything over that peak is
        /// a highlight the grade's bloom spreads past the walls onto the ground outside, so the gain is held to
        /// the old peak; <paramref name="minGain"/> keeps the patches showing on top of the room's light when
        /// the old pool was dimmer than the room light itself (a midnight pool held by the gain cap).
        /// </summary>
        public static float RoomPoolGain(float roomGain, float outdoorGain, float ambientRatio, float minGain)
        {
            float g = Mathf.Max(0f, roomGain);
            if (ambientRatio <= 0f) return g;
            float samePeak = (1f + Mathf.Max(0f, outdoorGain)) / ambientRatio - 1f;
            return Mathf.Min(g, Mathf.Max(samePeak, Mathf.Max(0f, minGain)));
        }

        private static float RoomAmbientChannel(float tint, float y, float w, float share, float deficit,
                                                float cap, float lit)
        {
            float ambient = Mathf.Lerp(tint, y * w, share) + w * deficit;
            float factor = Mathf.Min(ambient / Mathf.Max(tint, MinIndoorTintChannel), cap);
            return Mathf.Lerp(1f, factor, lit);
        }

        private static Vector3 Linear(Color c) =>
            new Vector3(Mathf.GammaToLinearSpace(c.r), Mathf.GammaToLinearSpace(c.g), Mathf.GammaToLinearSpace(c.b));

        private static float Rec709(Vector3 c) => 0.2126f * c.x + 0.7152f * c.y + 0.0722f * c.z;

        private static float IndoorPoolChannel(float lamp, float tint, float reference, float weight, float cap,
                                               bool linearSpace)
        {
            float ratio = Mathf.Min(reference / Mathf.Max(tint, MinIndoorTintChannel), cap);
            float scale = Mathf.Lerp(1f, ratio, weight);
            if (!linearSpace) return lamp * scale;
            return Mathf.LinearToGammaSpace(Mathf.GammaToLinearSpace(lamp) * scale);
        }

        /// <summary>
        /// A stable, reproducible hash of an int to <c>[0,1)</c> (no <see cref="System.Random"/>). Used only
        /// to give each light a constant flicker phase offset. Pure / deterministic.
        /// </summary>
        public static float Hash01(int seed)
        {
            unchecked
            {
                uint h = (uint)seed;
                h ^= 2747636419u;
                h *= 2654435769u;
                h ^= h >> 16;
                h *= 2654435769u;
                h ^= h >> 16;
                h *= 2654435769u;
                return (h & 0xFFFFFF) / (float)0x1000000;           // top bits, mapped to [0,1)
            }
        }
    }
}
