using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// A PRECONFIGURED, ATTACH-AND-FORGET light source (ADR 0016) — the reusable pattern behind the owner's
    /// ratified lighting principle (2026-07-05): <em>lighting is AUTOMATIC (the day/night multiply overlay
    /// darkens every unlit sprite for free); the EXCEPTION is a light SOURCE, and some objects come
    /// PRECONFIGURED with one</em> — a house glows from its windows, a lamp post pools light on the ground, a
    /// vehicle has headlights. Drop this on such an object's prefab, pick a <see cref="LightPresets.Kind"/>, and
    /// the object CARRIES ITS OWN night light: it self-installs a <see cref="SceneLight"/> glow on wake, and that
    /// glow NIGHT-GATES automatically (on at dusk, off by day, smooth fade) — with ZERO per-object owner wiring.
    ///
    /// <para><b>Composition, not duplication (mirrors <see cref="BoatSpotlight"/>).</b> All the drawing / pooling
    /// / night-gating already lives in <see cref="SceneLight"/> (the additive quad above the day/night overlay,
    /// the in-shader gate off the published <c>_DayNightTint</c> — no clock read, ADR 0016). This component just
    /// OWNS one <see cref="SceneLight"/> and stamps the chosen preset's feel onto it via
    /// <see cref="LightPresets.Apply"/>, so a window glow looks like a window glow on EVERY cottage. Because the
    /// gate is in the shader, this component never reads the day/night cycle — exactly the "self-installing +
    /// automatic" contract every ambient effect in the project follows.</para>
    ///
    /// <para><b>Determinism (rule 5) / performance (rule 7) / seam discipline (rule 4).</b> The only variation is
    /// the deterministic hash flicker <see cref="SceneLight"/> already applies (never <see cref="System.Random"/>);
    /// it drives no sim and saves nothing. It reuses <see cref="SceneLight"/>'s one shared mesh + shared material
    /// (MPB-batched, no per-frame alloc). It references only <see cref="SceneLight"/> in its own lane — no
    /// cross-module reference at all.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PreconfiguredLight : MonoBehaviour
    {
        [Tooltip("Which preconfigured light this object carries. Window Glow = a soft warm interior spill (a lit " +
                 "house window); Lightpost = a warm lamp pool on the ground beneath a post; Worklight = a " +
                 "brighter cool steady work lamp. Each is a fixed, tunable look from LightPresets (rule 6) — a " +
                 "window glow reads the same on every cottage. All are RADIAL and night-gated automatically.")]
        [SerializeField] private LightPresets.Kind _preset = LightPresets.Kind.WindowGlow;

        [Tooltip("Extra master-intensity multiplier on top of the preset (1 = exactly the preset). Lets the owner " +
                 "dim/brighten this one placement without editing the shared preset — e.g. a fainter glow on a " +
                 "small window, a stronger one on a big lamp. The night-gate + flicker still scale it.")]
        [Min(0f)] [SerializeField] private float _intensityScale = 1f;

        [Tooltip("How wide THIS placement's lit fitting is, metres — its lantern, its lens, its glazed head. " +
                 "The glow blooms to that size, so a wharf lantern and a road lamp on the same preset do not " +
                 "glow the same size. 0 = use the preset's own archetype. Read off the kit's rig, never guessed: " +
                 "LampPosts.FittingWidthMetres is where the measured widths live.")]
        [Min(0f)] [SerializeField] private float _fittingWidthMetres;

        [Tooltip("This placement's pool reach in metres. Zero keeps the preset's reach.")]
        [Min(0f)] [SerializeField] private float _reachOverrideMetres;

        [Tooltip("What kind of lamp this is (sodium, metal halide, LED, fluorescent, incandescent, neon, navigation): " +
                 "its colour comes from the Lamp Palette. Unset keeps the preset's colour, unless a palette placement " +
                 "rule names a type for this light's place.")]
        [SerializeField] private LampType _lampType = LampType.Unset;

        [Tooltip("Colour of the glass or flame. Clear keeps the preset. A typed lamp still takes its palette colour.")]
        [SerializeField] private Color _fittingColour = Color.clear;

        [Tooltip("Light the ground only: no glow is drawn at the light itself. For a light with no fitting in the art " +
                 "(the tavern's hearth, a window's spill on the ground outside), whose picture is the patch of ground it lights.")]
        [SerializeField] private bool _poolOnly;

        /// <summary>Does this placement light the ground only, drawing no glow at the light itself?</summary>
        public bool PoolOnly
        {
            get => _poolOnly;
            set { _poolOnly = value; if (_light == null) _light = GetComponent<SceneLight>(); ConfigureLight(); }
        }

        /// <summary>The lamp type this placement names (Unset = the palette's rules, else the preset's colour).</summary>
        public Color FittingColour
        {
            get => _fittingColour;
            set { _fittingColour = value; ConfigureLight(); }
        }

        public LampType LampType
        {
            get => _lampType;
            set { _lampType = value; ConfigureLight(); }
        }

        public float ReachOverrideMetres
        {
            get => _reachOverrideMetres;
            set
            {
                if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f)
                    throw new System.ArgumentOutOfRangeException(nameof(value));
                _reachOverrideMetres = value;
                ConfigureLight();
            }
        }

        public static float ResolvedReach(LightPresets.Kind preset, float metres) =>
            metres > 0f ? metres : LightPresets.ReachMetres(preset);

        // The carried glow (added on wake if absent, like BoatSpotlight adds its SceneLight). Exposed so the
        // editor menu / tests can read the configured light.
        private SceneLight _light;

        /// <summary>The configured <see cref="SceneLight"/> this object carries (null before wake).</summary>
        public SceneLight Light => _light;

        /// <summary>The preset this object carries (its light TYPE). Settable so a builder/menu can pick it.</summary>
        public LightPresets.Kind Preset
        {
            get => _preset;
            set { _preset = value; ConfigureLight(); }
        }

        /// <summary>
        /// This placement's own lit-fitting width, metres (0 = the preset's archetype) — the size the glow
        /// blooms to, per <see cref="LightPresets.ApplyFitting"/>.
        ///
        /// <para><b>⚠ It has to be CARRIED, not just stamped, and that is the whole reason this field
        /// exists.</b> <see cref="ConfigureLight"/> runs on every <c>Awake</c> and <c>OnEnable</c>, so a
        /// builder that stamped a measured bloom straight onto the <see cref="SceneLight"/> at build time
        /// would watch this component overwrite it with the preset's the first time the object woke: the
        /// scene would look right in the editor and wrong in play, which is the worst of the two. The
        /// placement's own width therefore rides HERE, beside the intensity scale it mirrors, and every
        /// re-stamp reapplies it.</para>
        /// </summary>
        public float FittingWidthMetres
        {
            get => _fittingWidthMetres;
            set { _fittingWidthMetres = Mathf.Max(0f, value); ConfigureLight(); }
        }

        public float IntensityScale
        {
            get => _intensityScale;
            set { _intensityScale = Mathf.Max(0f, value); ConfigureLight(); }
        }

        private void Awake()
        {
            _light = GetComponent<SceneLight>();
            if (_light == null) _light = gameObject.AddComponent<SceneLight>();
            ConfigureLight();
        }

        private void OnEnable()
        {
            if (_light == null) _light = GetComponent<SceneLight>();
            ConfigureLight();
        }

        /// <summary>Stamp the chosen preset (plus this placement's own fitting size and intensity scale) onto
        /// the carried light.</summary>
        private void ConfigureLight()
        {
            if (_light == null) return;
            // ApplyFitting is Apply plus this placement's own bloom radius; a zero width falls back to the
            // preset's archetype, so a light that never measured its fitting behaves exactly as before.
            LightPresets.ApplyFitting(_light, _preset, _fittingWidthMetres);
            if (_fittingColour.a > 0f) _light.Color = _fittingColour;
            _light.ReachMetres = ResolvedReach(_preset, _reachOverrideMetres);
            // Layer this placement's own intensity scale over the preset's base intensity (the preset set it just
            // above; multiply so the owner can trim ONE placement without editing the shared preset).
            _light.Intensity = LightPresets.For(_preset).Intensity * Mathf.Max(0f, _intensityScale);
            // Where it is fixed (ADR 0016, "lamps light what they can see"): a window or a doorstep lantern
            // is on a wall, so its light falls out and down and never onto the eave, a canopy or the roof.
            // Matched by this placement's id (its object's name), from data; nothing matched = free-standing.
            LampMounts.Current.ApplyTo(_light, gameObject.name, _preset);
            // The kind of lamp it is sets its colour (Lamp Palette): the type this placement names, else the type
            // a palette rule gives its place. Neither = the preset's colour, exactly as before.
            // The rules apply in play only (as SceneLight's own enable does): an edit-mode re-stamp (OnValidate on
            // load) must not write a rule's colour into the scene. A type this placement names applies always.
            LampPalette.Current.ApplyTo(_light, _lampType, Application.isPlaying);
            // A fixed fitting takes its own turn at dusk (the village lights up piece by piece), unless it belongs
            // to a building that keeps its own lamp hours (the tavern): those hours already say when it comes on.
            // Looked up on wake/enable only, never per frame.
            _light.Staggers = GetComponentInParent<HiddenHarbours.Core.IKeepsOwnLampHours>(true) == null;
            // A light with no fitting to glow (PoolOnly) shows only the ground it lights. After the stamp, which
            // turns every glow back on.
            if (_poolOnly) _light.DrawsBloom = false;
        }

#if UNITY_EDITOR
        // Live-tune in the editor: re-stamp when a field changes in the inspector so the owner sees the preset /
        // intensity edit immediately (edit-mode only; SceneLight shows the glow via its no-cycle fallback).
        private void OnValidate()
        {
            if (_light == null) _light = GetComponent<SceneLight>();
            ConfigureLight();
        }
#endif
    }
}
