using System;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>A sign that lights up at night</b> (owner, 2026-12-05: "i want the cool neon colours"). One sign per file,
    /// with a stable id (<c>sign.snake_case</c>, append-only). Lamps and light pools are never painted into art: the
    /// sign ships its day picture and a separate GLOW picture of the same size, rect and pivot, transparent except
    /// the tubes and letters that burn, in flat full-bright colours with no halo. The game draws the glow over the
    /// night's darkness while the sign is lit (<see cref="LitSign"/>) and casts one coloured light.
    ///
    /// <para>A kit's sidecar can fill one of these (<see cref="LitSignSidecar"/>); the shape is in
    /// <c>docs/art/lit-sign-sidecar.md</c>.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Lighting/Lit Sign", fileName = "LitSign")]
    public sealed class LitSignDef : ScriptableObject
    {
        [Tooltip("Stable id, sign.snake_case. Append-only.")]
        public string Id = "sign.example";
        public string DisplayName = "";

        [Tooltip("Neon tubes, a box lit from inside, or a board lit by lamps: the glow and the cast differ by style " +
                 "(Lamp Palette).")]
        public LitSignStyle Style = LitSignStyle.Neon;

        [Tooltip("The era of the building it hangs on. Rustic = a lamp-lit board only; Mid = no neon; Contemporary = " +
                 "any style. Checked by the content test (LitSignEraRules).")]
        public LitSignEra Era = LitSignEra.Contemporary;

        [Tooltip("The sign as drawn by day.")]
        public Sprite DaySprite;
        [Tooltip("The glow: same size, rect and pivot as the day sprite; transparent except what burns; flat colours.")]
        public Sprite GlowSprite;

        [Tooltip("The glow's main colours, for reports and the palette check (the sprite is what draws).")]
        public Color[] DominantColours = Array.Empty<Color>();

        [Tooltip("The colour of the light the sign casts on what is round it: a SATURATED colour (a pale one turns mint " +
                 "or grey over warm planks, because the ground light multiplies). Alpha 0 = a neon sign's first tube " +
                 "colour, else the style's lamp type colour.")]
        public Color CastColour = new Color(0f, 0f, 0f, 0f);
        [Tooltip("How far the cast light reaches on the ground, metres. A sign's wash stays small: about the board's " +
                 "own width. 0 = the palette's default for the cast type (a lamp's pool, far too big for a sign).")]
        [Min(0f)] public float RadiusMetres = DefaultRadiusMetres;
        [Tooltip("How strong the cast light is: low, so the eye goes to the letters and not the wash. 0 = the " +
                 "palette's default for the cast type (a lamp's strength, a spotlight on a sign).")]
        [Min(0f)] public float Strength = DefaultStrength;

        /// <summary>A new sign's cast reach, metres: a faint tint fading out within about 0.6 m.</summary>
        public const float DefaultRadiusMetres = 0.6f;
        /// <summary>A new sign's cast strength: a faint tint, not a spotlight.</summary>
        public const float DefaultStrength = 0.25f;
        [Tooltip("Where the cast light hangs, metres from the sign's pivot (local).")]
        public Vector2 CastOffset;
        [Tooltip("How high over the ground the cast light hangs, metres (sets its shadows).")]
        [Min(0f)] public float CastHeightMetres = 2.5f;

        public LitSignScheduleKind Schedule = LitSignScheduleKind.Night;
        [Tooltip("With Opening Hours: the hour it opens (0..24).")]
        [Range(0f, 24f)] public float OpenHour = 8f;
        [Tooltip("With Opening Hours: the hour it closes (0..24). At or before the opening hour = past midnight.")]
        [Range(0f, 24f)] public float CloseHour = 22f;

        [Tooltip("The material the glow is drawn with. An UNLIT sprite material keeps the tubes their own flat colour " +
                 "whatever light falls on them. Empty = the renderer's default.")]
        public Material GlowMaterial;

        [Tooltip("The wall the sign hangs on faces this way on the ground (0,-1 = toward the camera); its cast light " +
                 "falls in front of the wall and never back onto the sign or the wall above it. Zero = free-standing.")]
        public Vector2 WallFacing = new Vector2(0f, -1f);
        [Tooltip("How far behind the cast light's foot the wall line stands, metres.")]
        [Min(0f)] public float WallBackMetres = 0.1f;

        [Tooltip("Draw order of the glow: over the day/night darkness (32760) as a lit window pane is, under the " +
                 "lamps' own glow, at the top order (32767) and pinned between the ground pools and the lamps' glows in depth " +
                 "(LitSignSchedule.GlowDepthOffset), so a pool never washes its colour.")]
        public int GlowSortingOrder = SceneLight.MaxSortingOrder;

        [TextArea] public string Why = "";

        /// <summary>The cast light's colour: the record's own, else a neon sign's first tube colour, else the style's
        /// lamp type in the palette, else white.</summary>
        public Color ResolvedCastColour(LampPalette palette)
        {
            if (CastColour.a > 0f) return new Color(CastColour.r, CastColour.g, CastColour.b, 1f);
            if (Style == LitSignStyle.Neon && DominantColours != null && DominantColours.Length > 0)
            {
                Color tube = DominantColours[0];
                return new Color(tube.r, tube.g, tube.b, 1f);
            }
            if (palette != null && palette.TrySignStyle(Style, out LampPalette.SignStyle s) &&
                palette.TryKind(s.CastType, out LampPalette.Kind k)) return k.Colour;
            return Color.white;
        }

        /// <summary>The cast light's reach, metres: the record's, else the palette's default for the cast type.</summary>
        public float ResolvedRadius(LampPalette palette)
        {
            if (RadiusMetres > 0f) return RadiusMetres;
            return palette != null && palette.TrySignStyle(Style, out LampPalette.SignStyle s) &&
                   palette.TryKind(s.CastType, out LampPalette.Kind k) ? k.DefaultReachMetres : 0f;
        }

        /// <summary>The cast light's strength: the record's (or the cast type's default) times the style's share.</summary>
        public float ResolvedStrength(LampPalette palette)
        {
            LampPalette.SignStyle s = default;
            bool hasStyle = palette != null && palette.TrySignStyle(Style, out s);
            float baseStrength = Strength;
            if (baseStrength <= 0f && hasStyle && palette.TryKind(s.CastType, out LampPalette.Kind k)) baseStrength = k.DefaultStrength;
            return baseStrength * (hasStyle ? s.CastStrengthScale : 1f);
        }

        /// <summary>How bright the glow picture is drawn, 0..1: the style's, else full.</summary>
        public float ResolvedGlowBrightness(LampPalette palette) =>
            palette != null && palette.TrySignStyle(Style, out LampPalette.SignStyle s) ? s.GlowBrightness : 1f;

        /// <summary>Is it lit at this hour, given the sky's night verdict? Pure.</summary>
        public bool IsLit(float hour, bool isNight) => LitSignSchedule.IsLit(Schedule, hour, isNight, OpenHour, CloseHour);

        /// <summary>Does its style suit its building's era (a rustic place never gets neon or a backlit box)?</summary>
        public bool StyleSuitsEra => LitSignEraRules.Allows(Era, Style);
    }
}
