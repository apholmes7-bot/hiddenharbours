using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// Headless twin of the storm foam lanes' FORM in <c>HiddenHarboursWater.shader</c>
    /// (<c>StormFoamLaneRidge</c> and the blow in <c>StormFoamLaneAmount</c>, under <c>_StormFoamLaneForm</c>).
    /// Change one, change both; <c>StormFoamLaneFormTests</c> ties the constants to the shader's defines.
    ///
    /// <para>The open-sea audit's foam tracks were long even ridges joined into H, U and zigzag shapes: a
    /// ridge at <c>|g1 - g2| = 0</c> is a contour of a 2D field, and contours close and join. The form lays
    /// each lane on a whole-number line of a phase that only grows across the wind, so no two lanes can meet,
    /// and cuts each lane into tapered pieces. This class holds the arithmetic that makes those claims.</para>
    /// </summary>
    public static class StormFoamLaneMath
    {
        /// <summary>How far a lane bends across the wind, in lane spacings (<c>STORM_LANE_BEND</c>).</summary>
        public const float Bend = 0.6f;

        /// <summary>The bend's frequency in lane units (<c>STORM_LANE_BEND_FREQ</c>).</summary>
        public const float BendFrequency = 0.35f;

        /// <summary>The steepest slope of a smoothstep-weighted value noise per unit of its input: 1.5.</summary>
        public const float ValueNoiseMaxSlope = 1.5f;

        /// <summary>A full lane's half-width, in lane spacings (<c>STORM_LANE_HALF</c>).</summary>
        public const float HalfWidth = 0.12f;

        /// <summary>How far a lane sits off its cell's middle, times its hash − 0.5 (<c>STORM_LANE_JITTER</c>).</summary>
        public const float Jitter = 0.5f;

        /// <summary>The piece noise span over which a piece's end tapers in (<c>STORM_LANE_TAPER</c>).</summary>
        public const float Taper = 0.2f;

        /// <summary>How much the lanes' strengths differ (<c>STORM_LANE_VARY</c>).</summary>
        public const float Vary = 0.6f;

        /// <summary>
        /// The steepest the cross-wind phase's bend can get. Under 1, the phase
        /// <c>across + bend(across)</c> only ever grows across the wind, so its whole-number lines (the lanes)
        /// never cross, touch or join.
        /// </summary>
        public static float MaxBendSlope => Bend * BendFrequency * ValueNoiseMaxSlope;

        /// <summary>
        /// The blow the lanes come up with over <paramref name="roughness"/> (the sim's <c>_Roughness</c>):
        /// share 0 is the older ease-in <c>r²</c>, bit for bit; share 1 is <c>r^exponent</c>.
        /// </summary>
        public static float Blow01(float roughness, float share, float exponent)
        {
            float r = Mathf.Clamp01(roughness);
            if (share <= 0f) return r * r;
            return Mathf.Lerp(r * r, Mathf.Pow(r, Mathf.Max(exponent, 1f)), Mathf.Clamp01(share));
        }

        /// <summary>
        /// One lane's amount across its width: <paramref name="distance"/> from its centre line in lane
        /// spacings, inside a piece whose own amount is <paramref name="piece01"/>. Width AND amount both go
        /// to 0 as the piece does, so a piece's ends taper rather than stop square.
        /// </summary>
        public static float Lane01(float distance, float piece01, float laneHash01)
        {
            float p = Mathf.Clamp01(piece01);
            float half = Mathf.Max(HalfWidth * p, 1e-3f);
            float profile = Mathf.Clamp01(1f - Mathf.Abs(distance) / half);
            return profile * profile * p * Mathf.Lerp(1f - Vary, 1f, Mathf.Clamp01(laneHash01));
        }

        /// <summary>How often a trimmed piece swells and pinches, against its pieces (STORM_LANE_SWELL_FREQ).</summary>
        public const float SwellFrequency = 2f;

        /// <summary>
        /// A lane left by the caps (<c>_StormLaneVary</c> x share, y width swell, w dropped; <c>_StormLaneTrim</c>):
        /// <see cref="Lane01"/> with its half-width swelled by y × (2 swell01 - 1), and nothing at all when the
        /// lane's own hash falls under the dropped share. The trim's shorter, more broken pieces arrive as
        /// <paramref name="piece01"/>.
        /// </summary>
        public static float Trimmed(float distance, float piece01, float laneHash01, float swell01, float keepHash01, Vector4 vary)
        {
            if (keepHash01 < Mathf.Clamp01(vary.w)) return 0f;
            float p = Mathf.Clamp01(piece01);
            float half = Mathf.Max(HalfWidth * p * Mathf.Lerp(1f - vary.y, 1f + vary.y, Mathf.Clamp01(swell01)), 1e-3f);
            float profile = Mathf.Clamp01(1f - Mathf.Abs(distance) / half);
            return profile * profile * p * Mathf.Lerp(1f - Vary, 1f, Mathf.Clamp01(laneHash01));
        }

        /// <summary>A trimmed lane's age: the storm sheet's age plus z × (0.5 - its amount), so a thick heart is
        /// younger and a tapered end older (clamped to 0..1).</summary>
        public static float TrimmedAge(float stormAge, float amount01, float spread)
            => Mathf.Clamp01(stormAge + spread * (0.5f - Mathf.Clamp01(amount01)));

        /// <summary>A lane's age once it has travelled (the shader's storm-lane compose, under
        /// <c>_StormLaneAge</c>): its age plus <paramref name="age"/>.x times the slow field's value there
        /// (<paramref name="field01"/>, 0..1), clamped to 0..1, so the sheet's age tear opens a piece part by part
        /// and the walk fades it. x &lt;= 0 returns the age unchanged.</summary>
        public static float Aged(float stormAge, float field01, Vector4 age)
            => age.x <= 0f ? stormAge : Mathf.Clamp01(stormAge + age.x * field01);
    }
}
