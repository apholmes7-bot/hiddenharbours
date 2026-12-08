using HiddenHarbours.Core;   // SortingBands — the one place the sorting axis is partitioned
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// A CONTACT SHADE for a prop that stands on the ground: a soft-edged, pixel-true dark patch under its
    /// footprint, so a crate, a tote, a bench or a keel-up dory sits ON the grass, the sand or the planks
    /// instead of hovering over them. A prop opts in by carrying this component; nothing else is needed.
    ///
    /// <para><b>Where the footprint comes from</b>, first that applies: the authored
    /// <see cref="FootprintSize"/> / <see cref="FootprintCentre"/> (drawn units, prop-local, relative to the
    /// pivot — what a bake writes from its sidecar, see <see cref="ContactShadeMath.FootprintFromGroundPolygon"/>);
    /// else the prop's own walk-blocking <see cref="Collider2D"/>, which is already the footprint in drawn
    /// units; else the prop's drawn width at <see cref="ContactShadeProfile.FallbackDepthRatio"/> depth,
    /// centred on its pivot (a baked prop's pivot is the middle of its footprint).</para>
    ///
    /// <para><b>How it draws.</b> One pooled child <see cref="SpriteRenderer"/> carrying a shared unit quad,
    /// scaled to the footprint plus the profile's margin and posed on the art grid, with the ONE shared
    /// <c>HiddenHarbours/ContactShade</c> material and NO property block: the per-prop dials (roundness,
    /// weight) ride the renderer's colour, the profile rides shader globals, and the light state is
    /// the <c>_ShadowStrength</c> / <c>_SunDir</c> / <c>_SunElevation</c> globals
    /// <see cref="DayNightController"/> already publishes. So every shade in the frame shares one material,
    /// one texture and one sorting order (<see cref="SortingBands.ContactShade"/>) and draws in one batch,
    /// and nothing here runs per frame: the fade with the hour and the weather is the GPU's.</para>
    ///
    /// <para><b>Sorting.</b> <see cref="SortingBands.ContactShade"/> is over the terrain, the wharf deck,
    /// interior floors and the flat floor pieces, and under every Y-sorted sprite, figure and hull, so the
    /// shade darkens only the GROUND: never the prop (no keyline), never a fisher walking past it.</para>
    ///
    /// <para><b>A prop that moves</b> (a pallet on the forks) calls <see cref="Repose"/> when it has moved, or
    /// sets <see cref="Grounded"/> false while it is off the ground. Static props pay nothing after Start.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ContactShade : MonoBehaviour
    {
        /// <summary>Resources/ContactShade.mat — the shared material (keeps the shader in the build).</summary>
        public const string MaterialPath = "ContactShade";
        public const string ShaderName = "HiddenHarbours/ContactShade";
        public const string ChildName = "ContactShade";

        private static readonly int IdLook = Shader.PropertyToID("_HHContactLook");
        private static readonly int IdShape = Shader.PropertyToID("_HHContactShape");
        private static readonly int IdColor = Shader.PropertyToID("_HHContactColor");

        [Tooltip("Footprint size in DRAWN units (a metre north on the ground is sin 40° up the screen), in " +
                 "the prop's local space. Zero = take it from the prop's Collider2D, else from its width.")]
        [SerializeField] private Vector2 _footprintSize;

        [Tooltip("Footprint centre relative to the pivot, drawn units, prop-local. Ignored when the size is " +
                 "zero (the collider or the fallback says where it is).")]
        [SerializeField] private Vector2 _footprintCentre;

        [Tooltip("0 = a square-cornered patch (a crate, a pallet); 1 = fully rounded ends (a hull, a barrel).")]
        [Range(0f, 1f)] [SerializeField] private float _roundness = 1f;

        [Tooltip("How much of the profile's darkness this prop throws: 1 for a solid thing sitting flat; " +
                 "lower for a thing on legs (a bench, sawhorses) whose underside the sky still reaches.")]
        [Range(0f, 1f)] [SerializeField] private float _weight = 1f;

        private SpriteRenderer _shade;
        private bool _grounded = true;
        private bool _started;

        public Vector2 FootprintSize { get => _footprintSize; set => _footprintSize = new Vector2(Mathf.Max(0f, value.x), Mathf.Max(0f, value.y)); }
        public Vector2 FootprintCentre { get => _footprintCentre; set => _footprintCentre = value; }
        public float Roundness { get => _roundness; set => _roundness = Mathf.Clamp01(value); }
        public float Weight { get => _weight; set => _weight = Mathf.Clamp01(value); }

        /// <summary>The pooled shade renderer (null before Awake), for tests and probes.</summary>
        public SpriteRenderer ShadeRenderer => _shade;

        /// <summary>False while the prop is off the ground (lifted, carried): the shade is hidden.</summary>
        public bool Grounded
        {
            get => _grounded;
            set { _grounded = value; if (_shade != null) _shade.enabled = isActiveAndEnabled && value && _shade.sharedMaterial != null; }
        }

        // ── shared, minted once for every shade in the game ────────────────────────────────────────────
        private static Sprite s_quad;
        private static Material s_material;
        private static ContactShadeProfile s_profile;
        private static bool s_published;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { s_profile = null; s_published = false; }

        /// <summary>The profile in force: Resources/ContactShadeProfile, else the built-in default. Settable
        /// for tests (set back to null in TearDown).</summary>
        public static ContactShadeProfile SharedProfile
        {
            get
            {
                if (s_profile == null) s_profile = Resources.Load<ContactShadeProfile>(ContactShadeProfile.ResourcePath);
                if (s_profile == null) s_profile = ContactShadeProfile.CreateDefault();
                return s_profile;
            }
            set { s_profile = value; s_published = false; PublishLook(SharedProfile); }
        }

        /// <summary>Push a profile's look into the shader globals. Only the profile in force is published,
        /// so editing some other asset in the inspector does not repaint the game.</summary>
        public static void PublishLook(ContactShadeProfile p)
        {
            if (p == null || (s_profile != null && p != s_profile)) return;
            Shader.SetGlobalVector(IdLook, new Vector4(p.MaxAlpha, p.AmbientFloor, p.Tones, p.PixelsPerUnit));
            Shader.SetGlobalVector(IdShape, new Vector4(p.SpreadPx, p.SunOffsetPx, p.MarginPx, 0f));
            Color c = p.Color;
            Shader.SetGlobalVector(IdColor, new Vector4(c.r, c.g, c.b, 1f));
            s_published = true;
        }

        /// <summary>The shared material (Resources asset, else one runtime material minted once).</summary>
        public static Material SharedMaterial
        {
            get
            {
                if (s_material == null) s_material = Resources.Load<Material>(MaterialPath);
                if (s_material == null)
                {
                    var shader = Shader.Find(ShaderName);
                    if (shader != null) s_material = new Material(shader) { name = "ContactShade (runtime shared)", hideFlags = HideFlags.DontSave };
                }
                return s_material;
            }
        }

        /// <summary>The shared unit quad: 4 px at 4 PPU is one world unit, pivoted at its centre, so the
        /// child's scale IS the quad's size. Its texels are never read.</summary>
        private static Sprite Quad()
        {
            if (s_quad != null) return s_quad;
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false)
            {
                name = "ContactShadeQuad", hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp,
            };
            var px = new Color32[16];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            tex.Apply();
            s_quad = Sprite.Create(tex, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f, 0, SpriteMeshType.FullRect);
            s_quad.name = "ContactShadeQuad";
            s_quad.hideFlags = HideFlags.DontSave;
            return s_quad;
        }

        private void Awake() => EnsureShade();

        private void OnEnable()
        {
            if (!s_published) PublishLook(SharedProfile);
            if (_started) Repose();   // re-enabled later: pose again (Start does the first pose)
        }

        private void Start()
        {
            _started = true;
            Repose();
        }

        private void OnDisable()
        {
            if (_shade != null) _shade.enabled = false;
        }

        private void OnDestroy()
        {
            if (_shade != null) Destroy(_shade.gameObject);
        }

        private void EnsureShade()
        {
            if (_shade != null) return;
            var go = new GameObject(ChildName) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(transform, false);
            _shade = go.AddComponent<SpriteRenderer>();
            _shade.sprite = Quad();
            _shade.sharedMaterial = SharedMaterial;
            _shade.sortingLayerID = 0;
            _shade.sortingOrder = SortingBands.ContactShade;
            _shade.enabled = false;   // Start poses it and switches it on
        }

        /// <summary>
        /// Recompute the footprint and pose the shade on the art grid. Called once at Start; a prop that
        /// moves or changes its collider calls it again. Allocation-free.
        /// </summary>
        public void Repose()
        {
            EnsureShade();
            ContactShadeProfile p = SharedProfile;
            ResolveFootprint(p, out Vector2 centre, out Vector2 size);

            float ppu = p.PixelsPerUnit;
            Vector3 pivot = transform.position;
            ContactShadeMath.SnapToGrid(new Vector2(pivot.x + centre.x, pivot.y + centre.y), size, ppu,
                                        out Vector2 snapped, out Vector2Int halfPx);
            Vector2 quad = ContactShadeMath.QuadSize(halfPx, p.MarginPx, ppu);

            Transform t = _shade.transform;
            t.position = new Vector3(snapped.x, snapped.y, pivot.z);
            t.rotation = Quaternion.identity;
            Vector3 parent = transform.lossyScale;
            float sx = Mathf.Abs(parent.x) > 1e-5f ? Mathf.Abs(parent.x) : 1f;
            float sy = Mathf.Abs(parent.y) > 1e-5f ? Mathf.Abs(parent.y) : 1f;
            t.localScale = new Vector3(quad.x / sx, quad.y / sy, 1f);

            // The per-prop dials, as the renderer's COLOUR (per-draw unity_SpriteColor) so no property block splits the batch: r = roundness,
            // a = weight. The shader reads them as numbers, never as a tint.
            _shade.color = new Color(_roundness, 1f, 1f, _weight);
            _shade.sortingLayerID = 0;
            _shade.sortingOrder = SortingBands.ContactShade;
            _shade.enabled = isActiveAndEnabled && _grounded && size.x > 0f && size.y > 0f
                             && _shade.sharedMaterial != null;
        }

        /// <summary>The footprint in WORLD drawn units, relative to the pivot (see the class remarks).</summary>
        public void ResolveFootprint(ContactShadeProfile p, out Vector2 centre, out Vector2 size)
        {
            Vector3 s = transform.lossyScale;
            var scale = new Vector2(Mathf.Abs(s.x), Mathf.Abs(s.y));
            if (_footprintSize.x > 0f && _footprintSize.y > 0f)
            {
                centre = Vector2.Scale(_footprintCentre, new Vector2(s.x, s.y));
                size = Vector2.Scale(_footprintSize, scale);
                return;
            }
            var col = GetComponent<Collider2D>();
            if (col != null && col.enabled)
            {
                Bounds b = col.bounds;
                if (b.size.x > 0f && b.size.y > 0f)
                {
                    ContactShadeMath.FootprintFromBounds(b, transform.position, out centre, out size);
                    return;
                }
            }
            var r = GetComponent<Renderer>();
            if (r == null) { centre = Vector2.zero; size = Vector2.zero; return; }
            // On the PIVOT: a baked prop's pivot is the middle of its footprint on the ground (the dory's
            // collider is centred on it, and the yard kit's pivots sit a third of the way up their cells,
            // where the ground under the picture is). Depth from the drawn width.
            size = ContactShadeMath.FallbackSize(r.bounds.size.x, p.FallbackDepthRatio);
            centre = Vector2.zero;
        }
    }
}
