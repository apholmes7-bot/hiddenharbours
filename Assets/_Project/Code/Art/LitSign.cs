using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>Lights a sign at night</b> from its <see cref="LitSignDef"/>: the glow picture over the night's darkness
    /// and one coloured light cast round it, both on while the record's schedule says lit.
    ///
    /// <para>Put it on the object that draws the sign's day picture. On wake it adds two children once (pooled for
    /// the life of the sign, never re-made): <c>.glow</c>, a sprite renderer with the glow picture at the record's
    /// draw order, the way the store front draws its lit pictures over the darkness; and <c>.cast</c>, a
    /// <see cref="SceneLight"/> with no bloom of its own (the glow picture is the lit thing; no halo) whose pool
    /// on the ground takes the cast colour. Time comes through Core (<see cref="GameServices.Clock"/> and
    /// <see cref="WatchFaceState.NightAt"/>), never a timer of its own, so it is deterministic from game time;
    /// with no clock the sign shows lit (the edit-mode and demo case, as the lamps do).</para>
    ///
    /// <para>Cost: one hour read and one bool a frame; children toggle only when the answer changes. No allocation
    /// after wake. Visual only: drives no simulation and saves nothing.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LitSign : MonoBehaviour
    {
        [SerializeField] private LitSignDef _def;

        private GameObject _glow, _cast;
        private SpriteRenderer _glowRenderer;
        private SceneLight _light;
        private int _lit = -1;   // -1 undecided, 0 dark, 1 lit

        /// <summary>The record this sign draws.</summary>
        public LitSignDef Def => _def;
        /// <summary>The glow picture's renderer (null before wake). Tests and plates.</summary>
        public SpriteRenderer GlowRenderer => _glowRenderer;
        /// <summary>The cast light (null before wake or with no cast). Tests and plates.</summary>
        public SceneLight CastLight => _light;
        /// <summary>Is the sign lit now?</summary>
        public bool IsLit => _lit == 1;

        /// <summary>Give the sign its record (a builder or a test), then build its pieces.</summary>
        public void Bind(LitSignDef def)
        {
            _def = def;
            Build();
            _lit = -1;
            Refresh();
        }

        private void Awake() => Build();

        private void OnEnable()
        {
            _lit = -1;
            Refresh();
        }

        private void LateUpdate()
        {
            Refresh();
            if (_lit == 1) LitSignSchedule.PinGlowDepth(_glow.transform, Camera.main);
        }

        private void Build()
        {
            if (_def == null || _glow != null) return;
            LampPalette palette = LampPalette.Current;

            _glow = new GameObject(name + ".glow");
            _glow.transform.SetParent(transform, false);
            _glowRenderer = _glow.AddComponent<SpriteRenderer>();
            _glowRenderer.sprite = _def.GlowSprite;
            _glowRenderer.sortingOrder = _def.GlowSortingOrder;
            if (_def.GlowMaterial != null) _glowRenderer.sharedMaterial = _def.GlowMaterial;
            var own = GetComponent<SpriteRenderer>();
            if (own != null) { _glowRenderer.flipX = own.flipX; _glowRenderer.flipY = own.flipY; }
            float b = Mathf.Clamp01(_def.ResolvedGlowBrightness(palette));
            _glowRenderer.color = new Color(b, b, b, 1f);

            float strength = _def.ResolvedStrength(palette), reach = _def.ResolvedRadius(palette);
            if (strength > 0f && reach > 0f)
            {
                _cast = new GameObject(name + ".cast");
                _cast.transform.SetParent(transform, false);
                _cast.transform.localPosition = _def.CastOffset;
                _light = _cast.AddComponent<SceneLight>();
                _light.Shape = SceneLight.LightShape.Radial;
                _light.Color = _def.ResolvedCastColour(palette);
                _light.Intensity = strength;
                _light.ReachMetres = reach;
                _light.LampHeightMeters = _def.CastHeightMetres;
                _light.DrawsBloom = false;
                _light.CastsShadows = false;
                // On a wall, its light falls out in front and not back onto the board (LampMounts' wall rule).
                bool wall = _def.WallFacing.sqrMagnitude > 1e-6f;
                _light.SetWallMount(wall ? _def.WallFacing.normalized : Vector2.zero, _def.WallBackMetres,
                    LampMounts.Current.WallSoftMetres);
            }
        }

        private void Refresh()
        {
            if (_def == null || _glow == null) return;
            IGameClock clock = GameServices.Clock;
            bool lit = clock == null || _def.IsLit(clock.HourOfDay, WatchFaceState.NightAt(clock.HourOfDay));
            int want = lit ? 1 : 0;
            if (want == _lit) return;
            _lit = want;
            _glow.SetActive(lit);
            if (_cast != null) _cast.SetActive(lit);
        }
    }
}
