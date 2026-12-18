using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// Pure, headless-testable twin of ADR 0027 <b>#10 — the capillary RIPPLE band</b> (mirrored in
    /// <c>HiddenHarboursWater.shader</c>'s <c>RippleWindGate</c> / <c>RippleWindwardGate</c> /
    /// <c>RippleFramingFade</c> / <c>RippleBandValue</c> / <c>RippleAmplitude</c> — change one, change
    /// BOTH in the same PR).
    ///
    /// <para><b>What the band is.</b> The finest thing the shader drew was <c>_WindChopScale</c> at 0.7 —
    /// a 1.4 m band, which is CHOP, not ripples. #10 adds a ~0.08–0.15 m octave riding <i>on</i> the
    /// larger waves: the thing that makes water read as water close up. It is <b>Tier A permanently</b> —
    /// <c>col.rgb</c> only, never <c>depth</c>/<c>clip()</c>/<c>_WaterLevel</c>/the height read/
    /// <c>_WaveFieldParams</c>/anything the hulls ride. A ripple is surface texture, not a force.</para>
    ///
    /// <para><b>The three gates, and why each exists.</b></para>
    /// <list type="number">
    /// <item><b>Wind</b> (<see cref="WindGate01"/>) — no wind, no ripples; glass stays glass. Reads the
    /// sim-pushed <c>_Roughness</c>, so it is never authored in a material (§12.1).</item>
    /// <item><b>Windward face</b> (<see cref="WindwardGate01"/>) — real wind ripples sit on the faces
    /// looking INTO the wind and are absent in the lee of a crest. The term is the slope of the shared
    /// wave field projected on the wind, so it needs no new uniform: going downwind you climb the
    /// windward (upwind) face, so <c>dot(slope, wind) &gt; 0</c> IS that face.</item>
    /// <item><b>Framing</b> (<see cref="FramingFade01"/>) — <b>the finding that replaced the ADR's kill
    /// condition.</b> See below.</item>
    /// </list>
    ///
    /// <para><b>⚠️ Why the fade is keyed to the FRAMING and not to the zoom tier.</b> ADR 0027 wrote #10's
    /// kill condition as a sub-pixel problem — *"at a wider zoom tier a ripple falls below one pixel …
    /// its amplitude scales down per discrete zoom tier"* — and told the build to drop the item if that
    /// per-tier fade could not be made stable. Measured rather than assumed (the spike, pinned by
    /// <c>RipplePixelFootprintTests</c>): <c>PixelPerfectCamera.assetsPPU</c> is LOCKED at 32 and the
    /// camera frames a tier by changing its REFERENCE RESOLUTION, so world-metres-per-pixel is 1/32
    /// everywhere and the shipped 0.17 m ripple is <b>5.4 px at every framing the game has</b>. It never
    /// goes sub-pixel. <b>There is no per-tier amplitude fade to build, and none must be.</b>
    /// What DOES vary is the CYCLE COUNT: the widest framing shows 33.75 m of sea against the tightest's
    /// 5.625 m, so ~6× more ripple cycles at the same pixel size — texture on the swell up close, a dense
    /// competing field wide open. Hence a fade over <i>how much sea is on screen</i>.</para>
    ///
    /// <para><b>⚠️ TWO DIFFERENT PIXEL GRIDS, and confusing them cost the owner a visible defect.</b>
    /// <c>assetsPPU</c> (32) is the CAMERA's screen grid — how many screen pixels a world metre occupies,
    /// which is what the paragraph above and <c>RipplePixelFootprintTests</c> are about.
    /// <c>_PixelsPerUnit</c> (shipped <b>24</b>) is the SHADER's own quantization grid — the cells
    /// <c>Pixelize()</c> snaps world coordinates to before sampling any band, which is what decides whether
    /// a band is adequately SAMPLED. They are not the same number and they never have been. The ripple
    /// wavelength note in the shader used to reason at 32, concluding 0.12 m bought 3.84 cells per cycle
    /// and was safely past the ~4-cells floor; at the real 24 it bought <b>2.88</b>, under the shader's own
    /// stated floor, and an under-sampled sine beating against a regular grid is moiré — extra striping
    /// that reads as precisely the "too regular, like a pattern" the owner reported. 0.17 m restores 4.08
    /// cells per cycle at PPU 24. If either grid is ever retuned, re-derive the wavelength against
    /// <c>_PixelsPerUnit</c>, never against <c>assetsPPU</c>.</para>
    ///
    /// <para><b>The framing input is a PUSH, not a mood float.</b> <c>_SeaFramingHeight</c> is derived
    /// from the camera (published by <see cref="WaterSurface"/>, the <c>WaveFieldBridge</c> pattern), so
    /// it must never enter <c>WaterSurface.MoodFloatNames</c> — anything in that list is eased from the
    /// eight preset materials and would double-drive this. Same discipline as <c>_Chop</c>/
    /// <c>_Roughness</c>/<c>_Flow</c>.</para>
    ///
    /// <para><b>⚠️ The C#-twin trap this class was written around.</b> <c>Mathf.SmoothStep(a, b, t)</c> is a
    /// smooth LERP between two VALUES — it is NOT HLSL's <c>smoothstep(e0, e1, x)</c>, which is an EDGE
    /// GATE returning 0..1. Every gate here spells the edge form out explicitly in
    /// <see cref="SmoothstepEdge"/>; using the Mathf overload would silently return the wrong number
    /// everywhere and the twin tests would pin the wrong law.</para>
    ///
    /// <para><b>Passthrough contract.</b> <see cref="Amplitude01"/> at <c>strength = 0</c> is exactly 0
    /// and the shader's whole block is skipped, so the shipped <c>Water.mat</c> look is byte-identical
    /// until the owner dials it in (rule 6, the discipline every ADR-0010 addendum has kept).</para>
    /// </summary>
    public static class WaterRipple
    {
        /// <summary>Narrowest band a gate's two edges may collapse to (mirrors the shader's
        /// <c>max(hi, lo + 1e-3)</c> guards). An <c>smoothstep</c> with <c>e0 == e1</c> is undefined on
        /// some GPUs, so neither side is ever allowed to degenerate.</summary>
        public const float MinGateBand = 1e-3f;

        /// <summary>
        /// Normalizer from the wave field's physical along-wind slope to a legible 0..1 face signal.
        /// <b>2.0, matching the swell FACE SHADING</b> (<c>clamp(-dot(waveSlope, light) * 2, -1, 1)</c>)
        /// — the two read the same slope off the same field, so they must scale it the same way or the
        /// ripples would sit on a differently-shaped "face" than the shading that draws it. Not a
        /// tunable: the windward gate's dial is <c>_RippleWindwardGate</c> (rule 6).
        /// </summary>
        public const float SlopeNormalize = 2f;

        /// <summary>Fewest posterize steps that mean anything (mirrors <c>BandValue01</c>'s
        /// <c>max(bandCount, 2)</c>). Below this the band is left SMOOTH — the <c>_DepthBands</c> /
        /// <c>_SpecBands</c> / <c>_AbsorptionBands</c> "0 = off" idiom.</summary>
        public const float MinBands = 2f;

        /// <summary>
        /// Ceiling on the band's brightness swing, so a ripple reads as TEXTURE and never as a lit wave.
        /// Sits below the swell-read band's 0.25 and the face shading's 0.15 by design: this is the
        /// finest layer on the sea and the one most able to turn into glare. At the recommended 0.45
        /// strength the swing is ±0.045 — visible corrugation, not a second specular.
        /// </summary>
        public const float AddCeiling = 0.10f;

        /// <summary>
        /// HLSL's <c>smoothstep(e0, e1, x)</c>, spelled out. <b>NOT <c>Mathf.SmoothStep</c></b> — see the
        /// class note. Returns 0 at/below <paramref name="edge0"/>, 1 at/above <paramref name="edge1"/>,
        /// Hermite between. Callers guarantee <c>edge1 &gt; edge0</c>; the max() is belt-and-braces.
        /// </summary>
        public static float SmoothstepEdge(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / Mathf.Max(edge1 - edge0, MinGateBand));
            return t * t * (3f - 2f * t);
        }

        /// <summary>
        /// (1) THE WIND GATE — 0 at/below <paramref name="onset"/>, rising to 1 at/above
        /// <paramref name="full"/>. Monotone and saturating: a gale does not get more ripple than a
        /// blow, because by then the whitecaps own the surface. <paramref name="roughness"/> is the
        /// sim-pushed <c>_Roughness</c> (0..1); at 0 the result is EXACTLY 0 — glass stays glass.
        /// </summary>
        public static float WindGate01(float roughness, float onset, float full)
        {
            float lo = Mathf.Clamp01(onset);
            float hi = Mathf.Max(full, lo + MinGateBand);
            return SmoothstepEdge(lo, hi, Mathf.Clamp01(roughness));
        }

        /// <summary>
        /// (2) THE WINDWARD-FACE GATE. <paramref name="slopeAlongWind"/> is
        /// <c>dot(waveSlope, windDir)</c> off the shared wave field: POSITIVE where the surface climbs
        /// as you travel downwind — the windward (upwind) face of the wave ahead — and NEGATIVE in the
        /// lee behind a crest.
        ///
        /// <para><paramref name="gate"/> 0 puts ripples EVERYWHERE (returns exactly 1, the "off" end);
        /// 1 confines them to the windward faces, with <paramref name="leeFloor"/> deciding how much
        /// survives in the lee — never a hard zero, because a real lee is sheltered, not glass.</para>
        ///
        /// <para>⚠️ A dead field (no live trains, or a glassy sea) publishes zero slope, which reads as
        /// "not a windward face" and would erase the band. The shader therefore skips this gate entirely
        /// when the trains are not live; this function is only ever asked about a live field.</para>
        /// </summary>
        public static float WindwardGate01(float slopeAlongWind, float gate, float leeFloor)
        {
            float steep = Mathf.Clamp01(slopeAlongWind * SlopeNormalize);
            return Mathf.Lerp(1f, Mathf.Max(steep, Mathf.Clamp01(leeFloor)), Mathf.Clamp01(gate));
        }

        /// <summary>
        /// (3) THE FRAMING FADE — the anti-DENSITY guard that replaced the ADR's per-zoom-tier amplitude
        /// fade (see the class note; there is nothing sub-pixel to fade). Full strength at/below
        /// <paramref name="near"/> metres of sea on screen, easing to <paramref name="floor"/> at/above
        /// <paramref name="far"/>.
        ///
        /// <para><b><paramref name="framingMetres"/> ≤ 0 means the global was never published</b> — a bare
        /// material, an art scene with no <c>WaterSurface</c>, an inspector preview — and returns
        /// <b>1</b>, i.e. NO fade. The alternative (treating unset as "infinitely wide") would silently
        /// render the band blank exactly where someone is trying to look at it.</para>
        /// </summary>
        public static float FramingFade01(float framingMetres, float near, float far, float floor)
        {
            if (framingMetres <= 0f) return 1f;
            float lo = Mathf.Max(near, 0f);
            float hi = Mathf.Max(far, lo + MinGateBand);
            return Mathf.Lerp(1f, Mathf.Clamp01(floor), SmoothstepEdge(lo, hi, framingMetres));
        }

        /// <summary>
        /// The band's own QUANTIZATION — ADR 0027's "every layer carries its own quantization control,
        /// defaulting ON", which matters most here because <c>_DepthBands</c> is 0, so the base ramp
        /// contributes no pixel character of its own and an un-posterized ripple would read as a smooth
        /// airbrushed shimmer.
        ///
        /// <para>Posterizes 0..1 into <paramref name="bands"/> SOLID steps, Bayer-dithering ONLY inside
        /// <paramref name="ditherWin"/> (a fraction of a step) around each boundary — the shader's
        /// <c>BandValue01</c>, line for line, and the same style law the envelope bands hold:
        /// <b>dither at the EDGE only</b>, because full-range dither dissolves the steps back into the
        /// smooth gradient this game is not. Fewer than <see cref="MinBands"/> steps leaves the value
        /// smooth (the "0 = off" idiom).</para>
        ///
        /// <para><paramref name="bayer"/> is the world-locked 4×4 ordered-dither threshold at this pixel
        /// (<c>BayerWorld</c>), indexed by the PPU-quantized WORLD cell — so the dither cannot crawl
        /// under camera translation. That is the crawl law, and it is why this takes the threshold as an
        /// argument rather than deriving one.</para>
        /// </summary>
        public static float Band01(float v01, float bands, float ditherWin, float bayer)
        {
            if (bands < MinBands) return Mathf.Clamp01(v01);
            float x = Mathf.Clamp01(v01) * (bands - 1f);
            float fb = Mathf.Floor(x);
            float win = Mathf.Clamp(ditherWin, 1e-3f, 1f);
            float e = Mathf.Clamp01(((x - fb) - (0.5f - 0.5f * win)) / win);
            return (fb + (e > bayer ? 1f : 0f)) / (bands - 1f);
        }

        /// <summary>
        /// Twin of the envelope bands' EASED TROUGH EDGES (<c>_EnvelopeTroughEase</c>): the banded value
        /// <paramref name="q"/> (from <see cref="Band01"/> of <paramref name="vN"/> in
        /// <paramref name="bands"/> steps) of a dark band, under the mean level, is lifted x of a step toward the
        /// next on its rim, the last y of a band before the next boundary (and the dithered-down cells past it),
        /// so a dark trough eases out in half steps and no longer ends in one hard stepped edge. A band's heart
        /// and every band from the mean up are unchanged; x 0 is <paramref name="q"/>.
        /// </summary>
        public static float TroughEased(float q, float vN, float bands, Vector4 ease)
        {
            if (ease.x <= 0f || q >= 0.5f) return q;
            float span = Mathf.Max(bands, 2f) - 1f;
            return q + (Mathf.Clamp01(vN) * span >= q * span + 0.5f - ease.y ? 1f : 0f) * Mathf.Clamp01(ease.x) / span;
        }

        /// <summary>
        /// Twin of the envelope bands' RIM AND FOOT (<c>_EnvelopeTroughRim</c>): with x or y set it takes the place
        /// of <see cref="TroughEased"/>. Across a band (inBand = vN × span - q × span, -0.5 at its foot, 0.5 at its
        /// top) a dark band (q under the mean) rises one tone of z steps over its top x, and the next band up from
        /// it (q above 0 and no further than half a step past the mean) falls one tone over its foot y, so the dark
        /// face meets the water above it across two part tones a few art cells wide, its heart unchanged. x and y
        /// both 0 are <see cref="TroughEased"/> under <paramref name="ease"/>.
        /// </summary>
        public static float TroughRimmed(float q, float vN, float bands, Vector4 rim, Vector4 ease)
        {
            if (rim.x <= 0f && rim.y <= 0f) return TroughEased(q, vN, bands, ease);
            float span = Mathf.Max(bands, 2f) - 1f;
            float inBand = Mathf.Clamp01(vN) * span - q * span;
            float rimUp = q < 0.5f && inBand >= 0.5f - rim.x ? 1f : 0f;
            float footDown = q > 0f && q < 0.5f + 0.5f / span && rim.y - 0.5f >= inBand ? 1f : 0f;
            return q + (rimUp - footDown) / (Mathf.Max(rim.z, 1f) * span);
        }

        /// <summary>Open-sea swell face colour adjustment after the grade. The face chooses a flat
        /// share of the capped colour at the floor. Only its difference from the old near-black
        /// switch is added, leaving the brightness of the small ripples intact.</summary>
        public static Vector3 FaceEdgeDelta(Vector3 albedo, float ripple, float floor, float satCap,
                                            float grade, float pull, Vector4 edge, float lowSun = 0f)
        {
            if (edge.x <= 0f || lowSun >= 1f) return Vector3.zero;
            float luma = WaterPaletteGrade.Luminance(albedo);
            float steps = Mathf.Max(1f, Mathf.Floor(edge.z + 0.5f));
            float broad = luma - 1e-4f - ripple * Mathf.Clamp01(edge.w);
            float share = Mathf.Clamp01(0.5f + 0.5f * broad / Mathf.Max(edge.y, 1e-5f));
            float change = Mathf.Floor(share * steps + 0.5f) / steps - (luma > 1e-4f ? 1f : 0f);
            if (change == 0f || luma >= floor) return Vector3.zero;
            Vector3 hue = albedo - Vector3.one * luma;
            float hi = Mathf.Max(hue.x, Mathf.Max(hue.y, hue.z));
            float lo = Mathf.Min(hue.x, Mathf.Min(hue.y, hue.z));
            float cap = Mathf.Clamp01(satCap);
            float gain = Mathf.Min(1f / Mathf.Max(luma, 1e-4f), cap / Mathf.Max((1f - cap) * hi - lo, 1e-6f));
            return hue * (gain * floor * change * Mathf.Clamp01(edge.x) * (1f - lowSun) * Mathf.Clamp01(grade)
                          * (1f - Mathf.Clamp01(pull)));
        }

        /// <summary>
        /// The finished amplitude the band is drawn at: the master strength through all three gates.
        /// Pins the composition — a PRODUCT, so <b>any single gate at zero kills the layer</b> (no wind,
        /// or the deep lee with a zero floor, or a framing past the far edge with a zero floor), and
        /// <c>strength = 0</c> is the EXACT passthrough the shipped material sits at.
        /// </summary>
        public static float Amplitude01(float strength, float windGate, float windwardGate, float framingFade)
            => Mathf.Clamp01(strength) * Mathf.Clamp01(windGate)
             * Mathf.Clamp01(windwardGate) * Mathf.Clamp01(framingFade);

        /// <summary>
        /// The signed brightness the shader adds to <c>col.rgb</c>: the posterized 0..1 band remapped to
        /// −1..1 (so troughs darken as well as crests lightening), scaled by
        /// <see cref="Amplitude01"/> and the <see cref="AddCeiling"/>. Bounded to ±<c>AddCeiling</c> by
        /// construction; the ADR 0015 palette guard-rail still owns the final colour downstream.
        /// </summary>
        public static float SignedAdd(float band01, float amplitude01)
            => (Mathf.Clamp01(band01) * 2f - 1f) * Mathf.Clamp01(amplitude01) * AddCeiling;

        /// <summary>The broad octave's weight in the patch noise (the shader's <c>RIPPLE_PATCH_MAIN</c>).</summary>
        public const float PatchMainWeight = 0.65f;

        /// <summary>The fine octave's frequency over the broad one's (the shader's <c>RIPPLE_PATCH_OCTAVE</c>).</summary>
        public const float PatchOctave = 2.3f;

        /// <summary>
        /// (4) THE PATCHES — the open-sea audit's ribs (an even grating of fine stripes over the whole sea).
        /// Ripples come in cat's-paw patches with quiet water between. <paramref name="broad01"/> and
        /// <paramref name="fine01"/> are the two octaves of foam-lattice noise at this point; the mix is
        /// the patch noise the shader thresholds.
        /// </summary>
        public static float PatchNoise01(float broad01, float fine01)
            => PatchMainWeight * broad01 + (1f - PatchMainWeight) * fine01;

        /// <summary>
        /// The share of the band kept at a point whose patch noise is <paramref name="noise01"/>:
        /// quiet (0) below <paramref name="quietLevel"/> − <paramref name="edge"/>, full (1) above
        /// <paramref name="quietLevel"/> + <paramref name="edge"/>, Hermite between, then blended in by
        /// <paramref name="share"/>. <paramref name="share"/> 0 returns EXACTLY 1 — the even band, the
        /// older look (the shader skips the read there). The shader's <c>RipplePatchMask</c>.
        /// </summary>
        public static float PatchMask01(float noise01, float share, float quietLevel, float edge)
        {
            float w = Mathf.Max(edge, MinGateBand);
            return Mathf.Lerp(1f, SmoothstepEdge(quietLevel - w, quietLevel + w, noise01), Mathf.Clamp01(share));
        }

        /// <summary>The broken ripples' side-train start phases (the shader's <c>RIPPLE_BREAK_PHASE_A</c>/<c>_B</c>):
        /// they keep the three trains from starting in step at the origin.</summary>
        public const float BreakPhaseA = 2.1f, BreakPhaseB = 4.4f;

        /// <summary>The noise levels a broken-ripple weight eases in between (<c>RIPPLE_BREAK_LO</c>/<c>_HI</c>).</summary>
        public const float BreakLo = 0.35f, BreakHi = 0.65f;

        /// <summary>The wind's own train never falls below this weight (<c>RIPPLE_BREAK_FLOOR</c>), so the ripples
        /// still say where the wind blows.</summary>
        public const float BreakFloor = 0.25f;

        /// <summary>The crest cut's noise cell, in radians of the ripple (<c>RIPPLE_BREAK_DASH</c>).</summary>
        public const float BreakDash = 12f;

        /// <summary>The noise levels over which the crests' half-wave stagger turns (<c>RIPPLE_BREAK_FLIP_LO</c>/
        /// <c>_HI</c>): narrow, so the seam between the offset dashes is a few pixels.</summary>
        public const float BreakFlipLo = 0.47f, BreakFlipHi = 0.53f;

        /// <summary>
        /// The two side trains' wave numbers for a wind train of wave number <paramref name="k"/> under spread
        /// <paramref name="spread"/> (<c>_RippleBreak.w</c>): one longer, one shorter, so the spacing changes from
        /// place to place instead of holding one period across the sea.
        /// </summary>
        public static void BreakWaveNumbers(float k, float spread, out float kA, out float kB)
        {
            kA = k / (1f + spread);
            kB = k / Mathf.Max(1f - spread, 0.2f);
        }

        /// <summary>
        /// The broken ripple (−1..1) the band reads, out of the wind train <paramref name="s0"/> and the side
        /// trains <paramref name="sA"/>, <paramref name="sB"/>, their slow noises <paramref name="nA01"/>,
        /// <paramref name="nB01"/> and the stagger noise <paramref name="nCut01"/>. The trains mix at constant
        /// power (an average of trains that cancel sat on the band's mid tone over whole patches, which the
        /// posterized band drew as flat blocks), and the crests are staggered by half a wave where the third noise
        /// crosses its middle. <paramref name="share"/> (<c>_RippleBreak.x</c>) 0 returns <paramref name="s0"/>
        /// exactly: the single train.
        /// </summary>
        public static float BrokenSine(float s0, float sA, float sB, float nA01, float nB01, float nCut01, float share)
        {
            float wA = SmoothstepEdge(BreakLo, BreakHi, nA01);
            float wB = SmoothstepEdge(BreakLo, BreakHi, nB01);
            float w0 = Mathf.Max(1f - Mathf.Max(wA, wB), BreakFloor);
            float mix = Mathf.Clamp((w0 * s0 + wA * sA + wB * sB) / Mathf.Sqrt(w0 * w0 + wA * wA + wB * wB), -1f, 1f);
            float flip = 1f - 2f * SmoothstepEdge(BreakFlipLo, BreakFlipHi, nCut01);
            return Mathf.Lerp(s0, mix * flip, Mathf.Clamp01(share));
        }
    }
}
