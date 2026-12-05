using HiddenHarbours.Core;
using UnityEngine;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// <b>Draws a string of coloured bulbs</b> from its <see cref="StringLightsDef"/>: a thin dark wire between the two
    /// ends with a slight sag, and on it bulbs of a few art pixels each, drawn over the night's darkness while the
    /// record's schedule says lit, with ONE soft warm-white pool under the middle of the string.
    ///
    /// <para>Everything is at native pixel size, on the art-pixel grid: the wire is one sprite whose texture holds
    /// exactly the wire's pixels (one wide, one flat tone, no dots), and each bulb is one shared white pixel sprite
    /// drawn <see cref="StringLightsDef.BulbPixels"/> by <see cref="StringLightsDef.BulbHeightPixels"/>, its top row
    /// just under the wire. One pool for the whole string, not one per bulb: the ground pools are a budget of a few
    /// lamps nearest the camera, and a dozen bulb pools would take every slot from the real lamps.</para>
    ///
    /// <para>Pooled: on wake it makes the wire, the bulbs and the pool once and keeps them for the life of the string;
    /// it never makes or destroys one after that. Time comes through Core (<see cref="GameServices.Clock"/>,
    /// <see cref="WatchFaceState.NightAt"/>); one bool a frame, the bulbs toggle only when it changes. No allocation
    /// after wake. Visual only; saves nothing.</para>
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StringLights : MonoBehaviour
    {
        [SerializeField] private StringLightsDef _def;

        private static Sprite s_Bulb;
        private GameObject _bulbRoot, _cast, _wire;
        private Texture2D _wireTexture;
        private Sprite _wireSprite;
        private SpriteRenderer[] _bulbs = System.Array.Empty<SpriteRenderer>();
        private int _lit = -1;
        private int _wireNight = -1;

        /// <summary>The record this string draws.</summary>
        public StringLightsDef Def => _def;
        /// <summary>The pooled bulbs (empty before wake). Tests and plates.</summary>
        public SpriteRenderer[] BulbRenderers => _bulbs;
        /// <summary>The wire's renderer (null before wake or with no wire). Tests and plates.</summary>
        public SpriteRenderer WireRenderer => _wire != null ? _wire.GetComponent<SpriteRenderer>() : null;
        /// <summary>The string's one pool (null before wake or with none). Tests and plates.</summary>
        public SceneLight CastLight => _cast != null ? _cast.GetComponent<SceneLight>() : null;
        /// <summary>Is the string lit now?</summary>
        public bool IsLit => _lit == 1;

        /// <summary>Give the string its record (a builder or a test), then build it.</summary>
        public void Bind(StringLightsDef def)
        {
            _def = def;
            Build();
            _lit = -1;
            _wireNight = -1;
            Refresh();
        }

        private void Awake() => Build();
        private void OnEnable() { _lit = -1; _wireNight = -1; Refresh(); }
        private void LateUpdate()
        {
            Refresh();
            Camera cam = Camera.main;
            if (_lit == 1) LitSignSchedule.PinGlowDepth(_bulbRoot.transform, cam);
            if (_wireNight == 1) PinWireDepth(cam);
        }

        /// <summary>
        /// The wire's draw order follows the night (Core's clock, <see cref="WatchFaceState.NightAt"/>): by day it
        /// sorts with the world's decor as a thin overhead prop (<see cref="StringLightsDef.DayWireSortingOrder"/>),
        /// at its own depth; at night it takes the top order and is pinned after the ground pools, which would lift
        /// its dark tone to tan. Switches only when the verdict changes; no allocation.
        /// </summary>
        private void RefreshWire()
        {
            if (_wire == null) return;
            IGameClock clock = GameServices.Clock;
            int want = clock == null || WatchFaceState.NightAt(clock.HourOfDay) ? 1 : 0;
            if (want == _wireNight) return;
            _wireNight = want;
            var sr = _wire.GetComponent<SpriteRenderer>();
            sr.sortingOrder = want == 1 ? _def.WireSortingOrder : _def.DayWireSortingOrder(transform.position.y);
            if (want == 0)
            {
                Vector3 lp = _wire.transform.localPosition;
                _wire.transform.localPosition = new Vector3(lp.x, lp.y, 0f);
            }
        }

        /// <summary>Is the wire in its night order now? Tests and plates.</summary>
        public bool WireInNightOrder => _wireNight == 1;

        /// <summary>
        /// How far in front of the camera the wire is pinned, metres: AFTER the ground pools (0.14), which multiply
        /// what is under them and would lift a dark wire to tan, and BEHIND the bulbs (0.12), which share its draw
        /// order and so hang in front of it. Not a look; it fixes the compositing order at the top sorting order.
        /// </summary>
        public const float WireDepthOffset = 0.13f;

        private void PinWireDepth(Camera cam)
        {
            if (_wire == null || cam == null) return;
            Transform ct = cam.transform;
            Vector3 p = _wire.transform.position;
            p.z = LightMath.CameraDepthZ(ct.position.z, ct.forward.z, cam.nearClipPlane, WireDepthOffset);
            _wire.transform.position = p;
        }

        private void OnDestroy()
        {
            if (_wireSprite != null) Destroy(_wireSprite);
            if (_wireTexture != null) Destroy(_wireTexture);
        }

        /// <summary>The one white pixel every bulb shares, at the game's 32 pixels a metre, pivot bottom-left.</summary>
        static Sprite Bulb()
        {
            if (s_Bulb != null) return s_Bulb;
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, name = "StringLights bulb" };
            tex.SetPixel(0, 0, Color.white);
            tex.Apply(false, true);
            s_Bulb = Sprite.Create(tex, new Rect(0, 0, 1, 1), Vector2.zero, RoadFloorMaps.PixelsPerMetre);
            s_Bulb.name = "StringLights bulb";
            return s_Bulb;
        }

        private void Build()
        {
            if (_def == null || _bulbRoot != null) return;
            const float ppm = RoadFloorMaps.PixelsPerMetre;
            // Onto the art-pixel grid: the pixel offsets below are whole pixels from a pivot that may not be.
            Vector3 w = transform.position;
            Vector2 snap = new Vector2(Mathf.Round(w.x * ppm) / ppm - w.x, Mathf.Round(w.y * ppm) / ppm - w.y);

            BuildWire(snap);

            _bulbRoot = new GameObject(name + ".bulbs");
            _bulbRoot.transform.SetParent(transform, false);
            Sprite bulb = Bulb();
            _bulbs = new SpriteRenderer[_def.Bulbs];
            for (int i = 0; i < _bulbs.Length; i++)
            {
                RectInt r = _def.BulbRect(i);
                var go = new GameObject("bulb_" + i);
                go.transform.SetParent(_bulbRoot.transform, false);
                go.transform.localPosition = new Vector3(r.x / ppm + snap.x, r.y / ppm + snap.y, 0f);
                go.transform.localScale = new Vector3(r.width, r.height, 1f);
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
                light.Color = _def.ResolvedCastColour();
                light.Intensity = _def.CastStrength;
                light.ReachMetres = reach;
                light.LampHeightMeters = Mathf.Max(0f, mid.z - _def.SagMetres);
                light.DrawsBloom = false;
                light.CastsShadows = false;
            }
        }

        /// <summary>The wire: one sprite whose texture holds exactly the wire's pixels, in its one flat tone.</summary>
        private void BuildWire(Vector2 snap)
        {
            if (_def.WireColour.a <= 0f) return;
            Vector2Int[] px = _def.WirePixels();
            if (px.Length == 0) return;
            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            foreach (Vector2Int p in px)
            {
                minX = Mathf.Min(minX, p.x); minY = Mathf.Min(minY, p.y);
                maxX = Mathf.Max(maxX, p.x); maxY = Mathf.Max(maxY, p.y);
            }
            int tw = maxX - minX + 1, th = maxY - minY + 1;
            _wireTexture = new Texture2D(tw, th, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = name + " wire" };
            var clear = new Color32[tw * th];
            Color32 tone = _def.WireColour;
            tone.a = 255;
            foreach (Vector2Int p in px) clear[(p.y - minY) * tw + (p.x - minX)] = tone;
            _wireTexture.SetPixels32(clear);
            _wireTexture.Apply(false, true);
            const float ppm = RoadFloorMaps.PixelsPerMetre;
            _wireSprite = Sprite.Create(_wireTexture, new Rect(0, 0, tw, th), Vector2.zero, ppm);
            _wireSprite.name = name + " wire";

            _wire = new GameObject(name + ".wire");
            _wire.transform.SetParent(transform, false);
            _wire.transform.localPosition = new Vector3(minX / ppm + snap.x, minY / ppm + snap.y, 0f);
            var sr = _wire.AddComponent<SpriteRenderer>();
            sr.sprite = _wireSprite;
            sr.sortingOrder = _def.WireSortingOrder;
            if (_def.BulbMaterial != null) sr.sharedMaterial = _def.BulbMaterial;
        }

        private void Refresh()
        {
            if (_def == null || _bulbRoot == null) return;
            RefreshWire();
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
