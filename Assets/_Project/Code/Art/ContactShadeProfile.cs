using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// The owner-tunable look of the CONTACT SHADE: the dark patch on the ground under a prop's footprint
    /// (<see cref="ContactShade"/>). One asset for every shaded prop in the game, loaded from
    /// <c>Resources/ContactShadeProfile</c> (the <see cref="SpriteShadowProfile"/> convention); a project
    /// without the asset uses <see cref="CreateDefault"/>, which carries the same numbers.
    ///
    /// <para><b>What it is not.</b> The sun's cast shadow (<see cref="SpriteShadow"/>) rakes with the hour
    /// and, at noon, lies mostly behind its caster, where the prop's own picture hides it: a crate on grass
    /// then has nothing dark where it touches the ground and reads as if it hovers. This is the
    /// ground-contact term only — what the sky cannot reach under and right beside a thing — so it does not
    /// swing with the sun beyond a pixel or two, and it never goes fully away under cloud.</para>
    ///
    /// <para><b>The look rules it is held to</b> (owner rulings): flat stepped tones (<see cref="Tones"/>
    /// flat bands, never a gradient, never dots or dither), every shaded cell one art pixel on the
    /// <see cref="PixelsPerUnit"/> grid (no mixels), and it lies on the GROUND: it is never drawn on the
    /// prop, so it cannot read as a keyline.</para>
    /// </summary>
    [CreateAssetMenu(menuName = "Hidden Harbours/Lighting/Contact Shade Profile", fileName = "ContactShadeProfile")]
    public sealed class ContactShadeProfile : ScriptableObject
    {
        /// <summary>Resources path the component loads.</summary>
        public const string ResourcePath = "ContactShadeProfile";

        [Tooltip("Stable id of this profile (append-only).")]
        [SerializeField] private string _id = "art.contact_shade";

        [Header("Darkness")]
        [Tooltip("Alpha of the CORE tone (under the footprint) at a clear noon. The outer tones step down " +
                 "from it. 0 = no contact shade at all.")]
        [Range(0f, 1f)] [SerializeField] private float _maxAlpha = 0.34f;

        [Tooltip("The shade colour (RGB): the sun shadow's cool near-black, so the two read as one light.")]
        [SerializeField] private Color _color = new Color(0.04f, 0.05f, 0.10f, 1f);

        [Tooltip("How much of the shade is left when the sun gives no shadow at all (night, or a full " +
                 "overcast): the shade is scaled by lerp(this, 1, shadow strength). Contact shade is sky " +
                 "occlusion, which a grey day does not remove, so this is not 0.")]
        [Range(0f, 1f)] [SerializeField] private float _ambientFloor = 0.45f;

        [Header("Shape (art pixels)")]
        [Tooltip("Number of flat tones from the core out to the rim (2 = core + one lighter rim band). " +
                 "Each tone is a flat alpha; there is no gradient between them.")]
        [Range(1, 4)] [SerializeField] private int _tones = 2;

        [Tooltip("How far the shade reaches OUTSIDE the footprint, in art pixels: the width of the rim " +
                 "band(s). This is the part a player sees round a prop's base.")]
        [Range(0, 8)] [SerializeField] private int _spreadPx = 2;

        [Tooltip("How many art pixels the patch moves away from a LOW sun (along the shadow direction), " +
                 "scaled by how low it is: 0 at noon, this at the horizon.")]
        [Range(0, 4)] [SerializeField] private int _sunOffsetPx = 1;

        [Tooltip("The art grid, pixels per world unit. Every shaded cell is one of these pixels.")]
        [Min(1f)] [SerializeField] private float _pixelsPerUnit = 32f;

        [Header("A prop with no footprint")]
        [Tooltip("For a prop that has neither an authored footprint nor a collider: its footprint depth (on " +
                 "screen) as a fraction of its drawn width, centred on its pivot.")]
        [Range(0.05f, 1f)] [SerializeField] private float _fallbackDepthRatio = 0.3f;

        public string Id => _id;
        public float MaxAlpha { get => _maxAlpha; set => _maxAlpha = Mathf.Clamp01(value); }
        public Color Color { get => _color; set => _color = value; }
        public float AmbientFloor { get => _ambientFloor; set => _ambientFloor = Mathf.Clamp01(value); }
        public int Tones { get => _tones; set => _tones = Mathf.Clamp(value, 1, 4); }
        public int SpreadPx { get => _spreadPx; set => _spreadPx = Mathf.Clamp(value, 0, 8); }
        public int SunOffsetPx { get => _sunOffsetPx; set => _sunOffsetPx = Mathf.Clamp(value, 0, 4); }
        public float PixelsPerUnit { get => _pixelsPerUnit; set => _pixelsPerUnit = Mathf.Max(1f, value); }
        public float FallbackDepthRatio { get => _fallbackDepthRatio; set => _fallbackDepthRatio = Mathf.Clamp(value, 0.05f, 1f); }

        /// <summary>Art pixels the quad reaches past the footprint on every side: the rim, the sun offset
        /// and one pixel of clear air so the outermost tone is never clipped by the quad's edge.</summary>
        public int MarginPx => _spreadPx + _sunOffsetPx + 1;

        /// <summary>The built-in profile: the same numbers as the shipped asset.</summary>
        public static ContactShadeProfile CreateDefault()
        {
            var p = CreateInstance<ContactShadeProfile>();
            p.name = "ContactShadeProfile (built-in default)";
            p.hideFlags = HideFlags.DontSave;
            return p;
        }

        private void OnValidate() => ContactShade.PublishLook(this);
    }
}
