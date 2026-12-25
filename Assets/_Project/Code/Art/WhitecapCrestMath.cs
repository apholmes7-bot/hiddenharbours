using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// Headless twin of the caps on each wave's own crest in <c>HiddenHarboursWater.shader</c>
    /// (<c>CapOnCrest</c>, under <c>_CapCrest</c>, <c>_CapTear</c> and <c>_CapCrestSpan</c>). Change one, change
    /// both; <c>WhitecapCrestTests</c> ties the constant to the shader's define.
    ///
    /// <para>The open-sea audit saw no whitecap at Moderate or in a storm. The envelope lifecycle placed its caps
    /// only where the summed trains came near their envelope, which a 40 m swell under shorter trains seldom
    /// does, measured against the unfetched amplitude a fetch-limited coast never reaches, and drew them mostly
    /// as old residual that the one-foam walk ends on the water's own colour. These caps stand where the steep
    /// waves' crests meet (<see cref="SteepCrest"/>), torn by the evolving cap field: the wind decides how many
    /// tear through, never how faint they are, because a faint cap is eaten whole by the one foam sheet's tear.</para>
    /// </summary>
    public static class WhitecapCrestMath
    {
        /// <summary>The share of the z..w roughness ramp over which caps come in at full strength
        /// (<c>CAP_ON_SPAN</c>).</summary>
        public const float OnSpan = 0.1f;

        /// <summary>The local sea, as a share of <c>_WhitecapOnsetAmp</c>, at which caps first break
        /// (<c>CAP_LOCAL_LO</c>) and break fully (<c>CAP_LOCAL_HI</c>).</summary>
        public const float LocalLo = 0.1f, LocalHi = 0.2f;

        /// <summary>
        /// Twin of <c>WaveCapCrest</c>: where a cap breaks. Each live train's unsharpened phase sin θ (−1 trough ..
        /// 1 crest) scaled by its steepness (fetched amplitude × k) against the steepest train's; the highest is
        /// <paramref name="crest"/> and that train's face cos θ is <paramref name="faceCos"/> (&gt; 0 behind the
        /// crest); the sea's own fetched amplitude is <paramref name="localAmplitude"/>. The summed height against
        /// the summed amplitude is ruled by the long swell and nears 1 only where every train lines up, and an
        /// average of a few close trains nears 1 only inside one beat group: both drew the caps as one band.
        /// Where the trains turn to the shore (<paramref name="turned"/>, the shore turn) each phase is blended
        /// with its turned copy <paramref name="thetaTurned"/> as the wave field blends it, so a cap stays on the
        /// crest the eye sees.
        /// </summary>
        public static void SteepCrest(float[] amplitudes, float[] fetchFactors, float[] k, float[] theta,
                                      float[] thetaTurned, float turned, int count,
                                      out float crest, out float faceCos, out float localAmplitude)
        {
            int n = Mathf.Min(count, amplitudes.Length);
            float steepest = 0f;
            localAmplitude = 0f;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Max(amplitudes[i], 0f) * fetchFactors[i];
                if (a <= 0f) continue;
                steepest = Mathf.Max(steepest, a * k[i]);
                localAmplitude += a;
            }
            crest = -1f;
            faceCos = 0f;
            for (int i = 0; i < n && steepest > 1e-6f; i++)
            {
                float a = Mathf.Max(amplitudes[i], 0f) * fetchFactors[i];
                if (a <= 0f) continue;
                float c = Mathf.Lerp(Mathf.Sin(theta[i]), Mathf.Sin(thetaTurned[i]), turned) * (a * k[i] / steepest);
                if (c > crest)
                {
                    crest = c;
                    faceCos = Mathf.Lerp(Mathf.Cos(theta[i]), Mathf.Cos(thetaTurned[i]), turned);
                }
            }
        }

        /// <summary>Twin of the shader's <c>hold</c>: <c>_CapLife</c>.y in the first breeze, none in a full storm.</summary>
        public static float CrestHold(float roughness, Vector4 crest, Vector4 life)
            => Mathf.Clamp01(life.y) * (1f - Smoothstep(crest.z, Mathf.Max(crest.w, crest.z + 1e-3f), Mathf.Clamp01(roughness)));

        /// <summary>
        /// Twin of THE FOAM STAYS BEHIND THE CREST (<c>_CapLife</c>.y): one train's crest value with its fall slowed
        /// by <paramref name="hold"/>. "Since" runs 0 at the crest, 2 in the trough and 4 at the next crest; at hold
        /// 0 the value is <paramref name="sin"/> itself. It never steps, and it meets the next crest's rise.
        /// <paramref name="face"/> stays the crest's back for as long as the foam is held.
        /// </summary>
        public static float HeldCrest(float sin, float cos, float hold, out float face)
        {
            face = cos;
            if (hold <= 0f) return sin;
            float since = cos >= 0f ? 1f - sin : 3f + sin;
            float held = 1f - (1f - hold) * since;
            if (held <= sin) return sin;
            face = Mathf.Max(cos, Mathf.Clamp01(since));
            return held;
        }

        /// <summary>Twin of GROWN AND BROKEN UP (<c>_CapLife</c>.z/.w): the lip's tearing field, lowered as the lip
        /// loses its height <paramref name="up"/>, so its edges close in instead of the whole lip switching.</summary>
        public static float LifeField(float field, float up, float sea, Vector4 life)
            => field + (life.w - life.z * (1f - up)) * (1f - sea);

        /// <summary>The crest breaks' noise levels (<c>CAP_BREAK_LO</c>/<c>_HI</c>): about half the sea broken.</summary>
        public const float BreakLo = 0.3f, BreakHi = 0.7f;

        /// <summary>
        /// Twin of the broken crests (<c>_CapCrestBreak</c>): the crest after a slow noise <paramref name="noise01"/>
        /// lowers it by up to <paramref name="depth"/> where the noise is high. One train's crest is a long line and
        /// caps torn along it still read as one; this breaks it into uneven runs. Depth 0 is the crest exactly.
        /// </summary>
        public static float BreakCrest(float crest, float noise01, float depth)
            => crest - depth * Smoothstep(BreakLo, BreakHi, noise01);

        /// <summary>Whether the local sea <paramref name="localAmplitude"/> is big enough to break, against
        /// <paramref name="onsetAmplitude"/> (<c>_WhitecapOnsetAmp</c>): a short threshold, not a fade.</summary>
        public static float LocalGate(float localAmplitude, float onsetAmplitude)
            => Smoothstep(onsetAmplitude * LocalLo, Mathf.Max(onsetAmplitude * LocalHi, 1e-3f), localAmplitude);

        static float Smoothstep(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        /// <summary>
        /// The cap at one point. <paramref name="hn"/>: the steep waves' crest (<see cref="SteepCrest"/>, 0..1);
        /// <paramref name="primCos"/>: their face (&gt; 0 behind the crest);
        /// <paramref name="field"/>: the evolving cap field (0..1); <paramref name="soft"/>: its threshold
        /// half-width; <paramref name="roughness"/>: the sim's <c>_Roughness</c>. <paramref name="crest"/> and
        /// <paramref name="tear"/> are <c>_CapCrest</c> and <c>_CapTear</c>; <paramref name="stormOnset"/> is <c>_CapCrestStorm</c>, the onset in a full storm (a sea
        /// just breaking breaks only at its crests' tops, a storm far down their fronts); <paramref name="span"/> is
        /// <c>_CapCrestSpan</c>. Returns the cap's cover and its age on the one-foam walk.
        /// </summary>
        public static void Cap(float hn, float primCos, float field, float soft, float roughness,
                               Vector4 crest, float stormOnset, Vector4 tear, float span,
                               out float cover, out float age01)
        {
            float rampSpan = Mathf.Max(crest.w - crest.z, 1e-3f);
            float sea = Smoothstep(crest.z, crest.z + rampSpan, roughness);
            float on = Smoothstep(crest.z, crest.z + rampSpan * OnSpan, roughness);
            float onset = Mathf.Clamp01(Mathf.Lerp(crest.y, stormOnset, sea));
            float up = Mathf.Clamp01((hn - onset) / Mathf.Max(span, 1e-3f));
            float behind = Mathf.Clamp01(primCos);
            float thr = Mathf.Lerp(tear.x, tear.y, sea);
            float torn = Smoothstep(thr - soft, thr + soft, field);
            float fresh = torn * up * (1f - behind * up) * on;
            float tornOld = Smoothstep(thr + soft, thr + soft * 3f, field);
            float residual = tornOld * behind * Smoothstep(onset * 0.5f, Mathf.Max(onset, onset * 0.5f + 1e-3f), hn)
                           * Mathf.Clamp01(tear.z) * on;
            cover = Mathf.Max(fresh, residual);
            age01 = fresh >= residual ? Mathf.Clamp01(behind * 0.5f * tear.w) : Mathf.Clamp01(tear.w);
        }

        /// <summary>The share of a lip's band over which its foot rounds in (the shader's CAP_LIP_FOOT).</summary>
        public const float LipFoot = 0.15f;

        /// <summary>
        /// A crest LIP at one point (the shader's CapLip, under <c>_CapLip</c> / <c>_CapLipShape</c>): the whole of
        /// a band <paramref name="shape"/>.x times the cap's span, torn by <paramref name="lipField"/> (a field laid
        /// along the crest) roughened by a <paramref name="shape"/>.y share of the wind field
        /// <paramref name="fine"/>, so neighbouring flakes join into connected lips. Its core is fresh and its
        /// foot <paramref name="shape"/>.z old, it ages <paramref name="shape"/>.w more once the crest has passed,
        /// and its residual walks on to twice the caps' reach (<paramref name="tear"/>.w) for the sheet to hole.
        /// <paramref name="lip"/>.w drops the tear's threshold in a building sea, not at all in a full storm.
        /// The other arguments are <see cref="Cap"/>'s.
        /// </summary>
        public static void Lip(float hn, float primCos, float lipField, float fine, float soft, float roughness,
                               Vector4 crest, float stormOnset, Vector4 tear, float span, Vector4 lip, Vector4 shape,
                               out float cover, out float age01)
        {
            float rampSpan = Mathf.Max(crest.w - crest.z, 1e-3f);
            float sea = Smoothstep(crest.z, crest.z + rampSpan, roughness);
            float on = Smoothstep(crest.z, crest.z + rampSpan * OnSpan, roughness);
            float onset = Mathf.Clamp01(Mathf.Lerp(crest.y, stormOnset, sea));
            float up = Mathf.Clamp01((hn - onset) / Mathf.Max(span * shape.x, 1e-3f));
            float behind = Mathf.Clamp01(primCos);
            float thr = Mathf.Lerp(tear.x, tear.y, sea) - lip.w * (1f - sea);
            float f = Mathf.Lerp(lipField, fine, Mathf.Clamp01(shape.y));
            float torn = Smoothstep(thr - soft, thr + soft, f);
            float body = torn * Smoothstep(0f, LipFoot, up) * on;
            float tornOld = Smoothstep(thr + soft, thr + soft * 3f, f);
            float down = Smoothstep(onset * 0.5f, Mathf.Max(onset, onset * 0.5f + 1e-3f), hn);
            float residual = tornOld * behind * down * Mathf.Clamp01(tear.z) * on;
            cover = Mathf.Max(body, residual);
            float lipAge = (1f - up) * shape.z + behind * shape.w;
            float oldAge = Mathf.Lerp(Mathf.Clamp01(tear.w * 2f), shape.z + shape.w, down);
            age01 = Mathf.Clamp01(body >= residual ? lipAge : oldAge);
        }

        /// <summary>
        /// <see cref="Lip"/> under <c>_CapLipAge</c> (the shader's CapLip in full): inside a lip the age rises by
        /// <paramref name="age"/>.x where the wind field <paramref name="fine"/> is low and never falls under y,
        /// so a lip walks into the mid tones and the sheet's age tear breaks it; z lays old torn REMNANTS between
        /// the caps, from w of the onset, in a storm only (the sea's share), aged to twice the caps' reach.
        /// (0, 0, 0, any) is <see cref="Lip"/>.
        /// </summary>
        public static void LipAged(float hn, float primCos, float lipField, float fine, float soft, float roughness,
                                   Vector4 crest, float stormOnset, Vector4 tear, float span, Vector4 lip, Vector4 shape,
                                   Vector4 age, out float cover, out float age01)
            => LipShaped(hn, primCos, lipField, fine, soft, roughness, crest, stormOnset, tear, span, lip, shape, age,
                         new Vector4(0f, 0.15f, 0f, 0f), new Vector4(0f, 0.5f, 0.15f, 0f), out cover, out age01);

        /// <summary>
        /// <see cref="LipAged"/> under <c>_CapLipTaper</c> and <c>_CapTrail</c> (the shader's CapLip in full).
        /// TAPER: where the tearing field stands within <paramref name="taper"/>.y of the tear (a flake's end) the
        /// lip's height up the band is cut by up to x, so its ends thin to a point instead of standing as a blunt
        /// tooth. TRAIL: behind a storm's crests only, torn foam lies from the onset down to
        /// <paramref name="trail"/>.y of it where the wind field stands z under the tear, x its share, fresh at the
        /// crest and as old as the residual's walk by the trough. Both x 0 is <see cref="LipAged"/>.
        /// </summary>
        public static void LipShaped(float hn, float primCos, float lipField, float fine, float soft, float roughness,
                                     Vector4 crest, float stormOnset, Vector4 tear, float span, Vector4 lip, Vector4 shape,
                                     Vector4 age, Vector4 taper, Vector4 trail, out float cover, out float age01)
        {
            float rampSpan = Mathf.Max(crest.w - crest.z, 1e-3f);
            float sea = Smoothstep(crest.z, crest.z + rampSpan, roughness);
            float on = Smoothstep(crest.z, crest.z + rampSpan * OnSpan, roughness);
            float onset = Mathf.Clamp01(Mathf.Lerp(crest.y, stormOnset, sea));
            float behind = Mathf.Clamp01(primCos);
            float thr = Mathf.Lerp(tear.x, tear.y, sea) - lip.w * (1f - sea);
            float f = Mathf.Lerp(lipField, fine, Mathf.Clamp01(shape.y));
            float up = Mathf.Clamp01((hn - onset) / Mathf.Max(span * shape.x, 1e-3f))
                     * (1f - Mathf.Clamp01(taper.x) * (1f - Mathf.Clamp01((f - thr) / Mathf.Max(taper.y, 1e-3f))));
            float torn = Smoothstep(thr - soft, thr + soft, f);
            float body = torn * Smoothstep(0f, LipFoot, up) * on;
            float tornOld = Smoothstep(thr + soft, thr + soft * 3f, f);
            float down = Smoothstep(onset * 0.5f, Mathf.Max(onset, onset * 0.5f + 1e-3f), hn);
            float residual = tornOld * behind * down * Mathf.Clamp01(tear.z) * on;
            cover = Mathf.Max(body, residual);
            float lipAge = (1f - up) * shape.z + behind * shape.w;
            float oldAge = Mathf.Lerp(Mathf.Clamp01(tear.w * 2f), shape.z + shape.w, down);
            lipAge = Mathf.Max(lipAge + age.x * (1f - fine), age.y);
            age01 = Mathf.Clamp01(body >= residual ? lipAge : oldAge);
            if (age.z > 0f)
            {
                float rem = Smoothstep(thr - soft, thr + soft, fine)
                          * Smoothstep(onset * age.w * 0.5f, Mathf.Max(onset * age.w, 1e-3f), hn)
                          * (1f - body) * sea * Mathf.Clamp01(age.z) * on;
                if (rem > cover) { cover = rem; age01 = Mathf.Clamp01(tear.w * 2f); }
            }
            if (trail.x > 0f)
            {
                float trailThr = thr - trail.z;
                float t = Smoothstep(trailThr - soft, trailThr + soft, fine)
                        * Smoothstep(onset * trail.y * 0.5f, Mathf.Max(onset * trail.y, 1e-3f), hn)
                        * behind * (1f - body) * sea * Mathf.Clamp01(trail.x) * on;
                if (t > cover)
                {
                    cover = t;
                    age01 = Mathf.Clamp01(Mathf.Lerp(tear.w * 2f, shape.z + shape.w, Mathf.Clamp01(hn / Mathf.Max(onset, 1e-3f))));
                }
            }
        }

        /// <summary>The <c>_CapLipEnds</c> that changes nothing: <see cref="LipEnded"/> under it is
        /// <see cref="LipShaped"/>.</summary>
        public static readonly Vector4 EndsOff = new Vector4(0f, 0.15f, 0f, 0f);

        /// <summary>
        /// <see cref="LipShaped"/> under <c>_CapLipEnds</c> (the shader's CapLip in full; twin of ENDS THAT THIN
        /// AND BREAK). With x or w set, the tearing field first grows by <paramref name="ends"/>.z, so what the
        /// ends lose the middle gains back; within y of the field over the tear the lip's height is cut by up to
        /// x on the square of the distance (steep at the very end, hardly in the middle); and within w of the
        /// tear a cell is kept only where its hash <paramref name="hash01"/> is under its share of that reach, so
        /// the very end frays into flecks. x and w both 0 is <see cref="LipShaped"/>.
        /// </summary>
        public static void LipEnded(float hn, float primCos, float lipField, float fine, float soft, float roughness,
                                    Vector4 crest, float stormOnset, Vector4 tear, float span, Vector4 lip, Vector4 shape,
                                    Vector4 age, Vector4 taper, Vector4 trail, Vector4 ends, float hash01,
                                    out float cover, out float age01)
        {
            float rampSpan = Mathf.Max(crest.w - crest.z, 1e-3f);
            float sea = Smoothstep(crest.z, crest.z + rampSpan, roughness);
            float on = Smoothstep(crest.z, crest.z + rampSpan * OnSpan, roughness);
            float onset = Mathf.Clamp01(Mathf.Lerp(crest.y, stormOnset, sea));
            float behind = Mathf.Clamp01(primCos);
            float thr = Mathf.Lerp(tear.x, tear.y, sea) - lip.w * (1f - sea);
            float f = Mathf.Lerp(lipField, fine, Mathf.Clamp01(shape.y));
            float up = Mathf.Clamp01((hn - onset) / Mathf.Max(span * shape.x, 1e-3f))
                     * (1f - Mathf.Clamp01(taper.x) * (1f - Mathf.Clamp01((f - thr) / Mathf.Max(taper.y, 1e-3f))));
            if (ends.x > 0f || ends.w > 0f)
            {
                f += ends.z;
                float endNear = 1f - Mathf.Clamp01((f - thr) / Mathf.Max(ends.y, 1e-3f));
                up *= 1f - Mathf.Clamp01(ends.x) * endNear * endNear;
            }
            float torn = Smoothstep(thr - soft, thr + soft, f);
            float body = torn * Smoothstep(0f, LipFoot, up) * on;
            if (ends.w > 0f && Mathf.Clamp01((f - thr) / Mathf.Max(ends.w, 1e-3f)) < hash01)
                body = 0f;
            float tornOld = Smoothstep(thr + soft, thr + soft * 3f, f);
            float down = Smoothstep(onset * 0.5f, Mathf.Max(onset, onset * 0.5f + 1e-3f), hn);
            float residual = tornOld * behind * down * Mathf.Clamp01(tear.z) * on;
            cover = Mathf.Max(body, residual);
            float lipAge = (1f - up) * shape.z + behind * shape.w;
            float oldAge = Mathf.Lerp(Mathf.Clamp01(tear.w * 2f), shape.z + shape.w, down);
            lipAge = Mathf.Max(lipAge + age.x * (1f - fine), age.y);
            age01 = Mathf.Clamp01(body >= residual ? lipAge : oldAge);
            if (age.z > 0f)
            {
                float rem = Smoothstep(thr - soft, thr + soft, fine)
                          * Smoothstep(onset * age.w * 0.5f, Mathf.Max(onset * age.w, 1e-3f), hn)
                          * (1f - body) * sea * Mathf.Clamp01(age.z) * on;
                if (rem > cover) { cover = rem; age01 = Mathf.Clamp01(tear.w * 2f); }
            }
            if (trail.x > 0f)
            {
                float trailThr = thr - trail.z;
                float t = Smoothstep(trailThr - soft, trailThr + soft, fine)
                        * Smoothstep(onset * trail.y * 0.5f, Mathf.Max(onset * trail.y, 1e-3f), hn)
                        * behind * (1f - body) * sea * Mathf.Clamp01(trail.x) * on;
                if (t > cover)
                {
                    cover = t;
                    age01 = Mathf.Clamp01(Mathf.Lerp(tear.w * 2f, shape.z + shape.w, Mathf.Clamp01(hn / Mathf.Max(onset, 1e-3f))));
                }
            }
        }

        /// <summary>Coordinates for the foam noise in crest-aligned art cells, bent by the wind field.
        /// The shader supplies the drifting point and the same unit axes as the lip.</summary>
        public static Vector2 TipStrandUV(Vector2 wp, Vector2 along, Vector2 across, float pixelsPerUnit,
                                          float capField, Vector4 strands)
        {
            float ppu = Mathf.Max(pixelsPerUnit, 1f);
            return new Vector2(Vector2.Dot(wp, along) * ppu / Mathf.Max(strands.y, 1f),
                               Vector2.Dot(wp, across) * ppu / Mathf.Max(strands.z, 1f) + capField);
        }

        /// <summary>Input to <see cref="LipFrayed"/> under <c>_CapTipStrands</c>. The strand sample is
        /// FoamValueNoise at <see cref="TipStrandUV"/>. At zero strength the pass 7 field passes through.</summary>
        public static float StrandField(float lipField, float capField, float strand, Vector4 strands)
        {
            if (strands.x <= 0f) return lipField;
            return lipField + strands.x * (strand - capField + strands.w);
        }

        /// <summary>The <c>_CapEndsFray</c> that changes nothing: <see cref="LipFrayed"/> under it is
        /// <see cref="LipEnded"/>.</summary>
        public static readonly Vector4 FrayOff = new Vector4(0f, 2f, 0f, 0f);

        /// <summary>
        /// <see cref="LipEnded"/> under <c>_CapEndsFray</c> (the shader's CapLip in full; twin of FRAYED ENDS). With
        /// x set, the tearing field first grows by <paramref name="fray"/>.w; within x of the field over the tear
        /// (the share s = (f - thr) / x) the lip's height loses z × (1 - s), and a cell is kept only where its hash
        /// <paramref name="frayHash01"/> is at most s to the power y, so a run's last cells narrow and break into
        /// ever fewer fragments toward its tip. x 0 is <see cref="LipEnded"/>.
        /// </summary>
        public static void LipFrayed(float hn, float primCos, float lipField, float fine, float soft, float roughness,
                                     Vector4 crest, float stormOnset, Vector4 tear, float span, Vector4 lip, Vector4 shape,
                                     Vector4 age, Vector4 taper, Vector4 trail, Vector4 ends, float hash01,
                                     Vector4 fray, float frayHash01, out float cover, out float age01)
        {
            float rampSpan = Mathf.Max(crest.w - crest.z, 1e-3f);
            float sea = Smoothstep(crest.z, crest.z + rampSpan, roughness);
            float on = Smoothstep(crest.z, crest.z + rampSpan * OnSpan, roughness);
            float onset = Mathf.Clamp01(Mathf.Lerp(crest.y, stormOnset, sea));
            float behind = Mathf.Clamp01(primCos);
            float thr = Mathf.Lerp(tear.x, tear.y, sea) - lip.w * (1f - sea);
            float f = Mathf.Lerp(lipField, fine, Mathf.Clamp01(shape.y));
            float up = Mathf.Clamp01((hn - onset) / Mathf.Max(span * shape.x, 1e-3f))
                     * (1f - Mathf.Clamp01(taper.x) * (1f - Mathf.Clamp01((f - thr) / Mathf.Max(taper.y, 1e-3f))));
            if (ends.x > 0f || ends.w > 0f)
            {
                f += ends.z;
                float endNear = 1f - Mathf.Clamp01((f - thr) / Mathf.Max(ends.y, 1e-3f));
                up *= 1f - Mathf.Clamp01(ends.x) * endNear * endNear;
            }
            float frayShare = 1f;
            if (fray.x > 0f)
            {
                f += fray.w;
                frayShare = Mathf.Clamp01((f - thr) / fray.x);
                up *= 1f - Mathf.Clamp01(fray.z) * (1f - frayShare);
            }
            float torn = Smoothstep(thr - soft, thr + soft, f);
            float body = torn * Smoothstep(0f, LipFoot, up) * on;
            if (ends.w > 0f && Mathf.Clamp01((f - thr) / Mathf.Max(ends.w, 1e-3f)) < hash01)
                body = 0f;
            if (fray.x > 0f && frayHash01 > Mathf.Pow(frayShare, Mathf.Max(fray.y, 1e-3f)))
                body = 0f;
            float tornOld = Smoothstep(thr + soft, thr + soft * 3f, f);
            float down = Smoothstep(onset * 0.5f, Mathf.Max(onset, onset * 0.5f + 1e-3f), hn);
            float residual = tornOld * behind * down * Mathf.Clamp01(tear.z) * on;
            cover = Mathf.Max(body, residual);
            float lipAge = (1f - up) * shape.z + behind * shape.w;
            float oldAge = Mathf.Lerp(Mathf.Clamp01(tear.w * 2f), shape.z + shape.w, down);
            lipAge = Mathf.Max(lipAge + age.x * (1f - fine), age.y);
            age01 = Mathf.Clamp01(body >= residual ? lipAge : oldAge);
            if (age.z > 0f)
            {
                float rem = Smoothstep(thr - soft, thr + soft, fine)
                          * Smoothstep(onset * age.w * 0.5f, Mathf.Max(onset * age.w, 1e-3f), hn)
                          * (1f - body) * sea * Mathf.Clamp01(age.z) * on;
                if (rem > cover) { cover = rem; age01 = Mathf.Clamp01(tear.w * 2f); }
            }
            if (trail.x > 0f)
            {
                float trailThr = thr - trail.z;
                float t = Smoothstep(trailThr - soft, trailThr + soft, fine)
                        * Smoothstep(onset * trail.y * 0.5f, Mathf.Max(onset * trail.y, 1e-3f), hn)
                        * behind * (1f - body) * sea * Mathf.Clamp01(trail.x) * on;
                if (t > cover)
                {
                    cover = t;
                    age01 = Mathf.Clamp01(Mathf.Lerp(tear.w * 2f, shape.z + shape.w, Mathf.Clamp01(hn / Mathf.Max(onset, 1e-3f))));
                }
            }
        }

        /// <summary>
        /// Twin of SHORT SECTIONS BETWEEN (<c>_CapCrestLift</c>): in a patch of the slow noise
        /// <paramref name="noise01"/> past z (patch = (1 - the ramp to a storm) × smoothstep(z, 1, noise)), the
        /// crest <paramref name="crest"/> is raised by x × patch and the local height
        /// <paramref name="localAmp"/> by w × the onset height <paramref name="onsetAmp"/> × patch, so a moderate
        /// sea's lull between wave groups still breaks in short separate sections. x 0 changes neither.
        /// </summary>
        public static void CrestLifted(float crest, float localAmp, float roughness, Vector4 capCrest, Vector4 lift,
                                       float noise01, float onsetAmp, out float crestOut, out float localAmpOut)
        {
            crestOut = crest;
            localAmpOut = localAmp;
            if (lift.x <= 0f) return;
            float patch = (1f - Smoothstep(capCrest.z, Mathf.Max(capCrest.w, capCrest.z + 1e-3f), roughness))
                        * Smoothstep(Mathf.Clamp01(lift.z), 1f, noise01);
            crestOut = crest + lift.x * patch;
            localAmpOut = localAmp + lift.w * onsetAmp * patch;
        }
    }
}
