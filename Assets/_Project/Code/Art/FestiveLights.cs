using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.Art
{
    /// <summary>Seasonal attachments to the projected building and mooring rigs. No scene edits.
    /// One pair of sprites per mount, regardless of the number of points in a string.</summary>
    public sealed class FestiveLights : MonoBehaviour
    {
        [Serializable]
        public sealed class Layout
        {
            public string region;
            public int ppu;
            public float strength;
            public Piece[] pieces;
        }

        [Serializable]
        public sealed class Piece
        {
            public string host, slot;
            public int face, footX, footY, x0, y0, x, y, w, h;
            public bool lit;
            public float until, gain;
        }

        sealed class Mount
        {
            public GameObject Root;
            public SpriteRenderer Trim, Light, Surface;
            public float Until, Gain;
            public Transform Boat;
            public int Heading;
            public Sprite BaseSprite, GlowSprite;
            public FestiveMooring Mooring;
            public bool Showing;
        }

        readonly List<Mount> _mounts = new();
        static readonly int Tint = Shader.PropertyToID("_DayNightTint");
        static readonly int Colour = Shader.PropertyToID("_Color");
        MaterialPropertyBlock _block;
        Layout _layout;
        Color _lastTint;
        float _threshold, _softness;
        bool _built;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            SceneManager.sceneLoaded -= Loaded;
            SceneManager.sceneLoaded += Loaded;
        }

        static void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (!scene.isLoaded || scene.name != "StPeters") return;
            var host = new GameObject(nameof(FestiveLights));
            SceneManager.MoveGameObjectToScene(host, scene);
            host.AddComponent<FestiveLights>();
        }

        public static bool InEvening(float hour, float until) => hour >= 12f && hour < until;

#if UNITY_EDITOR
        /// <summary>Optional Hard Winter day for filming this scene's decorations only.</summary>
        public int? WinterDayForCapture { get; set; }
#endif

        public bool ShouldDecorate
        {
            get
            {
#if UNITY_EDITOR
                if (WinterDayForCapture.HasValue)
                    return GameServices.Config != null && GameServices.Clock != null &&
                        GameServices.Config.IsFestive(Season.HardWinter, WinterDayForCapture.Value);
#endif
                return GameServices.Festive;
            }
        }

        void LateUpdate()
        {
            bool active = ShouldDecorate;
            if (!active && !_built) return;
            if (!active) { Clear(); return; }
            if (!_built) Build(GameServices.Config);
            if (_mounts.Count == 0) return;

            var tint = Shader.GetGlobalColor(Tint);
            bool changed = tint != _lastTint;
            _lastTint = tint;
            float hour = GameServices.Clock.HourOfDay;
            var emission = SpriteLightMath.EmitResponse(SpriteLightMath.EmitLevelMax / 255f,
                tint, Color.white, _layout.strength, _threshold, _softness, 0);

            foreach (var m in _mounts)
            {
                if (!m.Root) continue;
                bool visible = m.Surface == null || (m.Surface.enabled && m.Surface.gameObject.activeInHierarchy);
                if (m.Mooring != null)
                {
                    visible = m.Mooring.MadeFast &&
                        Mathf.Abs(Mathf.DeltaAngle(m.Boat.eulerAngles.z, m.Heading)) < 1;
                    if (visible && !m.Root.activeSelf) m.Root.transform.rotation = Quaternion.identity;
                }
                if (visible != m.Root.activeSelf) m.Root.SetActive(visible);
                if (!m.Light) continue;
                bool lit = visible && InEvening(hour, m.Until) && emission.maxColorComponent > 0;
                if (m.Showing != lit) m.Light.enabled = lit;
                if (lit && (!m.Showing || changed))
                {
                    m.Light.GetPropertyBlock(_block);
                    var colour = emission * m.Gain;
                    colour.a = 1;
                    _block.SetVector(Colour, colour);
                    m.Light.SetPropertyBlock(_block);
                }
                m.Showing = lit;
            }
        }

        void Build(GameConfig config)
        {
            _built = true;
            if (!config.FestiveLayout || !config.FestiveAtlas || !config.FestiveMaterial) return;
            _layout = JsonUtility.FromJson<Layout>(config.FestiveLayout.text);
            if (_layout.region != gameObject.scene.name) return;
            _threshold = config.FestiveMaterial.GetFloat("_EmitGateThreshold");
            _softness = config.FestiveMaterial.GetFloat("_EmitGateSoftness");
            _block = new MaterialPropertyBlock();
            var sites = new Dictionary<(string, int), IFestiveSite>();
            var vessels = new Dictionary<string, Transform>();
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                foreach (var site in root.GetComponentsInChildren<IFestiveSite>(true))
                {
                    sites[(site.Ground.name, site.Facing)] = site;
                    // The green uses the building's origin independent of its facing.
                    sites[(site.Ground.name, -1)] = site;
                }
                foreach (var vessel in root.GetComponentsInChildren<IVesselWay>())
                    if (vessel is Component body) vessels[body.name] = body.transform;
            }
            foreach (var p in _layout.pieces)
            {
                Transform host;
                SpriteRenderer surface = null;
                IVesselWay way = null;
                if (p.slot == "boat")
                {
                    if (!vessels.TryGetValue(p.host, out host) || !host.TryGetComponent(out way)) continue;
                }
                else
                {
                    if (!sites.TryGetValue((p.host, p.face), out var site)) continue;
                    host = site.Ground;
                    if (p.slot != "green")
                    {
                        surface = p.slot == "shell" ? site.ShellRenderer : site.RoomRenderer;
                        if (!surface) continue;
                    }
                }
                var root = new GameObject("Midwinter " + p.slot);
                root.transform.position = host.position + new Vector3(p.footX, p.footY) / _layout.ppu;
                root.transform.SetParent(host, true);
                var group = root.AddComponent<SortingGroup>();
                group.sortingOrder = p.slot == "shell"
                    ? surface.sortingOrder + 1 : FootOrder(root.transform.position.y);
                if (surface) group.sortingLayerID = surface.sortingLayerID;
                var mount = new Mount { Root = root, Trim = Layer(false), Surface = surface,
                    Until = p.until, Gain = p.gain, Boat = host, Heading = p.face };
                if (way != null)
                {
                    mount.Mooring = root.AddComponent<FestiveMooring>();
                    mount.Mooring.OnVesselWayChanged(way.Way);
                }
                mount.BaseSprite = mount.Trim.sprite;
                if (p.lit)
                {
                    mount.Light = Layer(true);
                    mount.Light.enabled = false;
                    mount.GlowSprite = mount.Light.sprite;
                }
                _mounts.Add(mount);

                SpriteRenderer Layer(bool glow)
                {
                    // Surface decals and light masks have no independent sun or lamp shadow.
                    var layer = new GameObject(glow ? "Festive Emit Decal" : "Festive Trim Decal");
                    layer.transform.SetParent(root.transform, false);
                    layer.transform.localPosition = new Vector3(p.x0, p.y0) / _layout.ppu;
                    var sr = layer.AddComponent<SpriteRenderer>();
                    sr.sharedMaterial = config.FestiveMaterial;
                    sr.sortingOrder = glow ? 1 : 0;
                    sr.sprite = Sprite.Create(config.FestiveAtlas,
                        new Rect(p.x + (glow ? p.w + 2 : 0), p.y, p.w, p.h),
                        Vector2.zero, _layout.ppu, 0, SpriteMeshType.FullRect);
                    return sr;
                }
            }
        }

        public static int FootOrder(float y) => YSortSprite.OrderFor(y, SortingBands.DecorBase,
            SortingBands.OrdersPerMetre, SortingBands.DecorFloor, SortingBands.DecorCeiling);

        void OnDestroy() => Clear();

        void Clear()
        {
            foreach (var m in _mounts)
            {
                Destroy(m.BaseSprite);
                if (m.GlowSprite) Destroy(m.GlowSprite);
                if (m.Root) { m.Root.SetActive(false); Destroy(m.Root); }
            }
            _mounts.Clear();
            _built = false;
        }
    }
}
