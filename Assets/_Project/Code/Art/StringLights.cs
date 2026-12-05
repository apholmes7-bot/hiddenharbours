using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>Draws a string of coloured bulbs</b> from its <see cref="StringLightsDef"/>, over the night's darkness while
    /// the record's schedule says lit, and casts one soft light under its middle.
    ///
    /// <para>Pooled: on wake it makes the bulbs once (one small sprite renderer each, sharing one white pixel sprite
    /// tinted per bulb) and keeps them for the life of the string; it never makes or destroys one after that. Time
    /// comes through Core (<see cref="GameServices.Clock"/>, <see cref="WatchFaceState.NightAt"/>); one bool a frame,
    /// the bulbs toggle only when it changes. No allocation after wake. Visual only; saves nothing.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StringLights : MonoBehaviour
    {
        [SerializeField] private StringLightsDef _def;

        private static Sprite s_Bulb;
        private GameObject _bulbRoot, _cast;
        private SpriteRenderer[] _bulbs = System.Array.Empty<SpriteRenderer>();
        private int _lit = -1;

        /// <summary>The record this string draws.</summary>
        public StringLightsDef Def => _def;
        /// <summary>The pooled bulbs (empty before wake). Tests and plates.</summary>
        public SpriteRenderer[] BulbRenderers => _bulbs;
        /// <summary>Is the string lit now?</summary>
        public bool IsLit => _lit == 1;

        /// <summary>Give the string its record (a builder or a test), then build it.</summary>
        public void Bind(StringLightsDef def)
        {
            _def = def;
            Build();
            _lit = -1;
            Refresh();
        }

        private void Awake() => Build();
        private void OnEnable() { _lit = -1; Refresh(); }
        private void LateUpdate()
        {
            Refresh();
            if (_lit == 1) LitSignSchedule.PinGlowDepth(_bulbRoot.transform, Camera.main);
        }

        /// <summary>The one white pixel every bulb shares, at the game's 32 pixels a metre.</summary>
        static Sprite Bulb()
        {
            if (s_Bulb != null) return s_Bulb;
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "StringLights bulb" };
            tex.SetPixel(0, 0, Color.white);
            tex.Apply(false, true);
            s_Bulb = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), RoadFloorMaps.PixelsPerMetre);
            s_Bulb.name = "StringLights bulb";
            return s_Bulb;
        }

        private void Build()
        {
            if (_def == null || _bulbRoot != null) return;
            _bulbRoot = new GameObject(name + ".bulbs");
            _bulbRoot.transform.SetParent(transform, false);
            Sprite bulb = Bulb();
            _bulbs = new SpriteRenderer[_def.Bulbs];
            for (int i = 0; i < _bulbs.Length; i++)
            {
                var go = new GameObject("bulb_" + i);
                go.transform.SetParent(_bulbRoot.transform, false);
                go.transform.localPosition = _def.BulbOnScreen(i);
                go.transform.localScale = new Vector3(_def.BulbPixels, _def.BulbPixels, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = bulb;
                sr.color = _def.BulbColour(i);
                sr.sortingOrder = _def.GlowSortingOrder;
                if (_def.BulbMaterial != null) sr.sharedMaterial = _def.BulbMaterial;
                _bulbs[i] = sr;
            }

            LampPalette palette = LampPalette.Current;
            palette.TryKind(LampType.Incandescent, out LampPalette.Kind warm);
            float reach = _def.CastReachMetres > 0f ? _def.CastReachMetres : warm.DefaultReachMetres;
            if (_def.CastStrength > 0f && reach > 0f)
            {
                Vector3 mid = (_def.From + _def.To) * 0.5f;
                _cast = new GameObject(name + ".cast");
                _cast.transform.SetParent(transform, false);
                _cast.transform.localPosition = new Vector2(mid.x, mid.y);
                var light = _cast.AddComponent<SceneLight>();
                light.Shape = SceneLight.LightShape.Radial;
                light.Color = _def.AverageColour();
                light.Intensity = _def.CastStrength;
                light.ReachMetres = reach;
                light.LampHeightMeters = Mathf.Max(0f, mid.z);
                light.DrawsBloom = false;
                light.CastsShadows = false;
            }
        }

        private void Refresh()
        {
            if (_def == null || _bulbRoot == null) return;
            IGameClock clock = GameServices.Clock;
            bool lit = clock == null || _def.IsLit(clock.HourOfDay, WatchFaceState.NightAt(clock.HourOfDay));
            int want = lit ? 1 : 0;
            if (want == _lit) return;
            _lit = want;
            _bulbRoot.SetActive(lit);
            if (_cast != null) _cast.SetActive(lit);
        }
    }
}
