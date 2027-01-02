using UnityEngine;
using HiddenHarbours.Core;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// The owner-tunable art-direction for the whole-game 24-hour lighting cycle (ADR 0013, CLAUDE.md
    /// rule 6 — "no magic numbers", the day is data the owner edits, not constants in code). One asset
    /// describes how the global day/night tint, the sun's arc, and the weather→light coupling behave; the
    /// self-installing <see cref="DayNightController"/> reads exactly one of these (from
    /// <c>Resources/DayNightProfile</c> if present, otherwise a built-in default — see
    /// <see cref="CreateDefault"/>) and pushes the result to the shaders.
    ///
    /// <para><b>How to tune (owner).</b> The asset now SHIPS at
    /// <c>Assets/_Project/Resources/DayNightProfile.asset</c> — open it and edit the <see cref="SkyTint"/>
    /// gradient, the <see cref="Intensity"/> curve, or the moonlight below. Everything is live: scrub the
    /// clock and watch the look change. No code, no scene wiring.</para>
    ///
    /// <para>⚠️ <b>The asset is the authority, and it was ABSENT until 2026-09-02.</b> Before that the
    /// controller always fell through to <see cref="CreateDefault"/>, so the night was a code constant and
    /// the owner had no lever at all — the <c>GameConfig</c>-is-behind-the-code family, one layer over.
    /// The shipped asset and <see cref="ApplyDefaults"/> are pinned EQUAL by
    /// <c>DayNightProfileAssetTests</c>: the fallback must keep producing the shipped look for a scene
    /// that somehow loads without it, and a value that lives in only one of the two is a look that
    /// depends on which path ran.</para>
    ///
    /// <para><b>Determinism (rule 5).</b> This holds only authored constants/curves; the cycle is a pure
    /// function of <c>(clock hour, weather)</c> evaluated against it (see <see cref="DayNightMath"/>) and
    /// nothing here is saved or randomised.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Lighting/Day-Night Profile", fileName = "DayNightProfile")]
    public sealed class DayNightProfile : DaylightHours
    {
        // Preserve the old 17:00 solar position: a 16-hour day leaves 16 * (3/14) hours to sunset.
        public const float DefaultWarmKeyBeforeSunsetHours = 24f / 7f;

        [Tooltip("Hours before the published sunset when the warm tint key (solar phase 0.75) peaks. " +
                 "Moves colour timing without moving the sun's sunrise or sunset.")]
        [SerializeField, Min(0f)] private float _warmKeyBeforeSunsetHours = DefaultWarmKeyBeforeSunsetHours;

        // The warm key holds through the summer evening and only sinks toward the slate dusk key over the last
        // two hours before NightHour; a blend spanning the whole warm-to-night stretch made 19:00-21:00 a dark
        // red, and a one-hour blend left 21:00 a maroon over grass and road.
        public const float DefaultNightBlendHours = 2f;

        [Tooltip("Hours before NightHour over which the day tint sinks from the warm sunset key into the " +
                 "night blue. Before that the warm key holds. A value at or above the gap between the warm " +
                 "key and NightHour gives the old behaviour (one long blend from the warm key to night).")]
        [SerializeField, Min(0f)] private float _nightBlendHours = DefaultNightBlendHours;

        // The sunset glow (owner, 2026-11-21: a clear evening must read as a SUNSET). The golden hold above keeps
        // 18:00-20:00 a golden evening; the glow then warms the light toward red-rose as the sun meets the sea and
        // lets it go again by NightHour, so the last hour before dark is the sunset and not a khaki haze. A soft
        // rose (not the old full-strength red) so 21:00 keeps its green and does not turn the grass maroon.
        public static readonly Color DefaultSunsetGlowTint = new Color(1.00f, 0.62f, 0.52f, 1f);
        public const float DefaultSunsetGlowStrength = 0.6f;
        public const float DefaultSunsetGlowLeadHours = 2f;

        [Header("Sunset glow (the light reddens as the sun meets the sea)")]
        [Tooltip("The colour the day tint is pulled toward at the published sunset: the red-rose of a clear " +
                 "North-Atlantic sunset. Keep its luminance at or below the warm key so the evening only ever darkens.")]
        [SerializeField] private Color _sunsetGlowTint = DefaultSunsetGlowTint;
        [Tooltip("How far the tint reaches the glow colour at the sunset hour (0 = no glow, the golden hold alone).")]
        [Range(0f, 1f)] [SerializeField] private float _sunsetGlowStrength = DefaultSunsetGlowStrength;
        [Tooltip("Hours before sunset over which the glow rises (smoothly) from nothing to its strength. After " +
                 "sunset it falls away again by NightHour while the night blend takes the light to blue.")]
        [SerializeField, Min(0f)] private float _sunsetGlowLeadHours = DefaultSunsetGlowLeadHours;

        [Tooltip("Lift the held dawn on the arrival deck so the rod and pail read at game zoom.")]
        [Range(0f, 1f)] public float ArrivalFill;

        [Header("Day tint (the whole-screen multiply colour over 24h)")]
        [Tooltip("The global MULTIPLY colour across the solar phase (0 = midnight, 0.5 = solar noon, 1 = " +
                 "midnight). Warm + low at dawn, bright neutral/cool at noon, orange-red at dusk, dark " +
                 "BLUE + low at night. The whole scene (sprites, water, grass) is multiplied by this, so " +
                 "a dark night swatch genuinely darkens everything — boat lights will matter (P1).")]
        [SerializeField] private Gradient _skyTint = new Gradient();

        [Tooltip("Overall brightness across the solar phase (0..1), multiplied into the tint above. Lets " +
                 "you dim the night HARD (toward 0) without changing the tint hue. Leave flat at 1 to let " +
                 "the gradient carry all the brightness, or pull the night down here for a darker night.")]
        [SerializeField] private AnimationCurve _intensity = AnimationCurve.Linear(0f, 1f, 1f, 1f);

        [Header("Sun arc (drives specular now, shadows in PR 2)")]
        [Tooltip("How far north (up the screen) every shadow leans even at a low sun — the sun sits in " +
                 "the SOUTH, so shadows always have a slight northward tilt. 0 = shadows run dead E↔W at " +
                 "dawn/dusk.")]
        [Range(0f, 1f)] [SerializeField] private float _shadowSouthBias = 0.2f;
        [Tooltip("Extra northward push at noon, so the midday shadow points straight UP the screen and " +
                 "reads as 'short, sun overhead'. Added on top of the south-bias as the sun climbs.")]
        [Range(0f, 2f)] [SerializeField] private float _shadowNoonLift = 0.9f;

        [Header("Weather → light coupling (the hook future weather plugs into)")]
        [Tooltip("Visibility (1 = clear, 0 = thick fog; = EnvironmentSample.Visibility) at/below which fog " +
                 "dims the light to its full weather-dim. Higher = fog bites sooner.")]
        [Range(0f, 1f)] [SerializeField] private float _fogVisibilityForFullDim = 0.15f;
        [Tooltip("Sea-state fraction (Glass=0 .. Storm=1) at which storm gloom STARTS dimming the light; " +
                 "it ramps from here to a full storm. ~0.6 ≈ a Gale. Calm seas add no gloom.")]
        [Range(0f, 1f)] [SerializeField] private float _seaStateDimStart = 0.6f;
        [Tooltip("The MOST that weather alone may dim/cool the daylight (0..1). Caps it so even a full " +
                 "storm at noon never blacks the screen out — night is the dark, weather is the gloom on top.")]
        [Range(0f, 1f)] [SerializeField] private float _weatherDimMax = 0.6f;
        [Tooltip("The cool, desaturated overcast colour the light shifts TOWARD under cloud/storm (before " +
                 "the time-of-day brightness is applied). A flat North-Atlantic grey.")]
        [SerializeField] private Color _overcastTint = new Color(0.5f, 0.55f, 0.62f, 1f);
        [Tooltip("How much FULL overcast erases a cast shadow (0 = shadows survive any weather, 1 = heavy " +
                 "cloud removes the shadow entirely — no sun through the cloud, no shadow). PR-2 shadows.")]
        [Range(0f, 1f)] [SerializeField] private float _overcastFadesShadow = 0.85f;

        [Header("Moonlight (a lit moon softly lifts the night; a new moon stays pitch dark)")]
        [Tooltip("The cool silver-blue colour MOONLIGHT pulls the night tint TOWARD while the sun is down " +
                 "and the moon is up. Only the direction of the lift — how far it goes is the strength below " +
                 "times the moon's phase + height (from the same deterministic MoonMath the water's " +
                 "reflected moon uses).")]
        [SerializeField] private Color _moonlightTint = new Color(0.62f, 0.70f, 0.90f, 1f);

        [Tooltip("The MOST moonlight may lift the night tint toward the colour above (0 = feature OFF, " +
                 "nights are moon-blind). Reached only by a FULL moon at the PEAK of its arc under a CLEAR " +
                 "sky; a new moon, a set moon, or cloud adds exactly nothing — those nights stay as black " +
                 "as they have always been, and that is the half of the ruling that makes the radar and " +
                 "the lamp matter.\n\n" +
                 "OWNER RULING 2026-09-02: \"a clear calm night with moonlight should be brighter if not " +
                 "cloudy.\" The shipped 0.45 makes a full moon at peak a legible silver-blue sea you can " +
                 "steer by; the 0.05 it replaces was a lift you had to be told about.")]
        [Range(0f, 1f)] [SerializeField] private float _moonlightLiftMax = 0.45f;

        [Header("Lamps (the shared night gate every lamp, window and neon glow passes through)")]
        [Tooltip("Frame darkness (1 - the day tint's luminance) at or below which EVERY gated lamp is fully " +
                 "OFF, whatever its own threshold. Clear noon is ~0.20, an overcast noon ~0.35, so 0.40 keeps " +
                 "every lamp dark through any daylight.\n\nOWNER RULING 2026-11-14: \"Lamps should not glow at noon.\"")]
        [Range(0f, 1f)] [SerializeField] private float _lampsOffDarkness = DefaultLampsOffDarkness;
        [Tooltip("Frame darkness from which every gated lamp may reach full. Late dusk (21:25) is ~0.63 and a " +
                 "moonlit night ~0.62, so 0.60 has every lamp full by late dusk. A lamp whose own ramp is darker " +
                 "than this keeps it.")]
        [Range(0f, 1f)] [SerializeField] private float _lampsOnDarkness = DefaultLampsOnDarkness;

        [Tooltip("How much of the lamp band each fixed lamp and lit window spreads its own switch-on across. " +
                 "0 = every light comes on together on the one ramp (the old look); 1 = each light takes its own " +
                 "turn anywhere in the band, so the village lights up piece by piece at dusk and goes out piece " +
                 "by piece at dawn. Each light's turn is a fixed hash of where it is and the world seed: the same " +
                 "every evening, every run, every machine. Boat lamps, the headlamp and signs keep their own rules.")]
        [Range(0f, 1f)] [SerializeField] private float _lampStaggerShare = DefaultLampStaggerShare;
        [Tooltip("How long ONE staggered light takes to fade in, as frame darkness (the band above runs about " +
                 "0.04 darkness per 10 game minutes at dusk, so 0.05 is roughly a 12-minute fade). Wider = softer.")]
        [Range(0f, 1f)] [SerializeField] private float _lampStaggerFade = DefaultLampStaggerFade;

        public const float DefaultLampsOffDarkness = 0.40f;
        public const float DefaultLampsOnDarkness = 0.60f;
        public const float DefaultLampStaggerShare = 1f;
        public const float DefaultLampStaggerFade = 0.05f;

        // ---- read-only accessors (the controller + DayNightMath read these) ----
        public float WarmKeyBeforeSunsetHours => _warmKeyBeforeSunsetHours;
        public float NightBlendHours => _nightBlendHours;
        public Color SunsetGlowTint => _sunsetGlowTint;
        public float SunsetGlowStrength => _sunsetGlowStrength;
        public float SunsetGlowLeadHours => _sunsetGlowLeadHours;
        public Gradient SkyTint => _skyTint;
        public AnimationCurve Intensity => _intensity;
        public float ShadowSouthBias => _shadowSouthBias;
        public float ShadowNoonLift => _shadowNoonLift;
        public float FogVisibilityForFullDim => _fogVisibilityForFullDim;
        public float SeaStateDimStart => _seaStateDimStart;
        public float WeatherDimMax => _weatherDimMax;
        public Color OvercastTint => _overcastTint;
        public float OvercastFadesShadow => _overcastFadesShadow;
        public Color MoonlightTint => _moonlightTint;
        public float MoonlightLiftMax => _moonlightLiftMax;
        public float LampsOffDarkness => _lampsOffDarkness;
        public float LampsOnDarkness => _lampsOnDarkness;
        public float LampStaggerShare => _lampStaggerShare;
        public float LampStaggerFade => _lampStaggerFade;

        /// <summary>
        /// Author the shipped defaults onto a fresh asset (called from <see cref="Reset"/> in the editor and
        /// by <see cref="CreateDefault"/> at runtime): a North-Atlantic day — warm low dawn, bright slightly
        /// cool noon, orange-red dusk, and a GENUINELY dark blue night, with the brightness pulled hard down
        /// overnight so the later boat-lights have darkness to cut. Tunable afterwards.
        /// </summary>
        public void ApplyDefaults()
        {
            // Solar keys: .20 pre-dawn, .23 slate-blue first light (06:00), .32 full morning, .50 solar noon, .75 warm peak before sunset, .80 night.
            _skyTint = new Gradient
            {
                // NOTE: Unity Gradient allows a MAXIMUM of 8 colour keys. Keep this at <= 8.
                colorKeys = new[]
                {
                    new GradientColorKey(new Color(0.15f, 0.18f, 0.27f), 0.00f), // deep slate night
                    new GradientColorKey(new Color(0.18f, 0.22f, 0.40f), 0.20f), // pre-dawn
                    new GradientColorKey(new Color(0.94f, 0.95f, 1.00f), 0.23f), // slate-blue first light at 06:00 (owner pick A, 12-20)
                    new GradientColorKey(new Color(1.00f, 0.98f, 0.95f), 0.32f), // bright neutral morning
                    new GradientColorKey(new Color(0.98f, 1.00f, 1.00f), 0.70f), // cool bright noon
                    new GradientColorKey(new Color(1.00f, 0.75f, 0.56f), 0.75f), // golden-rose sunset
                    new GradientColorKey(new Color(0.36f, 0.40f, 0.52f), 0.80f), // slate-blue dusk
                    new GradientColorKey(new Color(0.15f, 0.18f, 0.27f), 1.00f), // back to slate night
                },
                alphaKeys = new[]
                {
                    new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f),
                },
            };

            // Brightness: ~0.18 through the dead of night (dark, navigable later by lights), ramping up
            // around dawn to 1 across the day and back down by dusk.
            _intensity = new AnimationCurve(
                new Keyframe(0.00f, 0.18f),
                new Keyframe(0.20f, 0.20f),
                new Keyframe(0.25f, 0.65f),
                new Keyframe(0.32f, 1.00f),
                new Keyframe(0.70f, 1.00f),
                new Keyframe(0.75f, 0.60f),
                new Keyframe(0.80f, 0.18f),
                new Keyframe(1.00f, 0.18f));

            ApplyHourDefaults();
            _warmKeyBeforeSunsetHours = DefaultWarmKeyBeforeSunsetHours;
            _nightBlendHours = DefaultNightBlendHours;
            _sunsetGlowTint = DefaultSunsetGlowTint;
            _sunsetGlowStrength = DefaultSunsetGlowStrength;
            _sunsetGlowLeadHours = DefaultSunsetGlowLeadHours;
            _shadowSouthBias = 0.2f;
            _shadowNoonLift = 0.9f;
            _fogVisibilityForFullDim = 0.15f;
            _seaStateDimStart = 0.6f;
            _weatherDimMax = 0.6f;
            _overcastTint = new Color(0.5f, 0.55f, 0.62f, 1f);
            _overcastFadesShadow = 0.85f;
            _moonlightTint = new Color(0.62f, 0.70f, 0.90f, 1f);
            // OWNER RULING 2026-09-02 (water-fidelity register row 12). A MOONLESS or overcast night is
            // unchanged — every one of those factors multiplies this to exactly 0, so the black night the
            // radar and the lamp exist for is byte-identical. What moves is the CLEAR full-moon night,
            // which used to lift the 02:00 tint by 5 % and now lifts it by 45 %: a silver-blue sea whose
            // crests and shore you can steer by.
            _moonlightLiftMax = 0.45f;
            _lampsOffDarkness = DefaultLampsOffDarkness;
            _lampsOnDarkness = DefaultLampsOnDarkness;
            _lampStaggerShare = DefaultLampStaggerShare;
            _lampStaggerFade = DefaultLampStaggerFade;
        }

        /// <summary>
        /// Build an in-memory default profile (no asset on disk) so the controller works in EVERY scene with
        /// ZERO wiring — the self-installing requirement. The owner overrides it by shipping a tuned
        /// <c>Resources/DayNightProfile.asset</c>.
        /// </summary>
        public static DayNightProfile CreateDefault()
        {
            var p = CreateInstance<DayNightProfile>();
            p.name = "DayNightProfile (built-in default)";
            p.ApplyDefaults();
            return p;
        }

#if UNITY_EDITOR
        // Give a freshly-created asset the shipped curves instead of an empty white gradient.
        private void Reset() => ApplyDefaults();
#endif
    }
}
