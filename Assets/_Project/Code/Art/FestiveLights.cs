using System;
using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.Art
{
    /// <summary>Seasonal attachments to the projected building and hull rigs. No scene edits.
    /// One pair of sprites per mount, regardless of the number of points in a string.</summary>
    public sealed class FestiveLights : MonoBehaviour
    {
        [Serializable]
        public class Layout
        {
            public string region;
            public int ppu;
            public float strength;
            public Piece[] pieces;
        }

        [Serializable]
        public sealed class Catalog : Layout
        {
            // Keep the original island layout at the root for older readers.
            public Layout[] regions;
            public Layout ForScene(string name)
            {
                if (region == name) return this;
                if (regions != null)
                    foreach (var entry in regions)
                        if (entry.region == name) return entry;
                return null;
            }
        }

        [Serializable]
        public struct Bulb
        {
            public float x, y;
            public int rgb;
            public Color Tint => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        }

        [Serializable]
        public sealed class Piece
        {
            public string host, slot;
            public int face, footX, footY, x0, y0, x, y, w, h;
            public bool lit;
            // Local sockets on the posed mesh, and matching atlas points in art pixels.
            public Vector3 mast, rail;
            public Bulb[] bulbs;
            public Vector2 from, to;
            public float until, gain;
        }

        sealed class Mount : HullMeshReflection.ILightSource
        {
            public GameObject Root;
            public SpriteRenderer Trim, Light, Surface;
            public float Until, Gain;
            public IsoFacetHullRenderer Hull;
            public Piece Line;
            public SortingGroup Group;
            public Sprite BaseSprite, GlowSprite;
            public bool Showing;
            public float Ppu;
            public float Emission;

            public void CollectLights(HullMeshReflection.Emission batch, IsoFacetHullRenderer hull,
                                      Matrix4x4 pose, Matrix4x4 project, float luma)
            {
                if (!Light || !Light.enabled || !Light.gameObject.activeInHierarchy || Line.bulbs == null || Emission <= 0) return;
                // The sprite follows the projected sockets, including sag. Its depth
                // runs from mast to rail, independently of the decal's rotation.
                var rig = Line;
                foreach (var bulb in rig.bulbs)
                {
                    var pixel = new Vector2(bulb.x, bulb.y);
                    var source = Root.transform.TransformPoint(pixel / Ppu);
                    float t = Mathf.InverseLerp(rig.from.x, rig.to.x, pixel.x);
                    var socket = Vector3.Lerp(rig.mast, rig.rail, t);
                    float foot = (pose.MultiplyPoint3x4(socket).y + project.MultiplyPoint3x4(socket).y) * .5f;
                    batch.Streak(source, Mathf.Min(foot, hull.PosedMesh.position.y),
                        GlassLook.Current.NavStreak.WidthMetres, bulb.Tint.linear * (Emission * GlassLook.Current.NavStreak.Strength));
                }
            }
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
            if (!scene.isLoaded || (scene.name != "StPeters" && scene.name != "NineMileCreek")) return;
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
                if (m.Line != null)
                {
                    // Use the same world projection as the lamp lenses. Parenting
                    // a sprite to the mesh would inherit its mirror and tilt.
                    Transform pose = m.Hull && m.Hull.isActiveAndEnabled ? m.Hull.PosedMesh : null;
                    visible = pose && pose.gameObject.activeInHierarchy;
                    if (visible)
                    {
                        Vector3 a = pose.TransformPoint(m.Line.mast);
                        Vector3 b = pose.TransformPoint(m.Line.rail);
                        a.z = b.z = m.Hull.transform.position.z;
                        AttachLine(m.Root.transform, a, b, m.Line.from / _layout.ppu, m.Line.to / _layout.ppu);
                        m.Group.sortingOrder = FootOrder(m.Hull.transform.position.y);
                    }
                }
                if (visible != m.Root.activeSelf) m.Root.SetActive(visible);
                if (!m.Light) continue;
                bool lit = visible && (m.Line != null || InEvening(hour, m.Until)) && emission.maxColorComponent > 0;
                if (m.Showing != lit) m.Light.enabled = lit;
                if (lit && (!m.Showing || changed))
                {
                    m.Light.GetPropertyBlock(_block);
                    var colour = emission * m.Gain;
                    // The mirror pass compensates for the tint itself.
                    if (m.Line != null)
                    {
                        m.Emission = _layout.strength * m.Gain * LightMath.NightGateWithFallback(
                            LightMath.Luminance(tint), _threshold, _softness, true, 0);
                        colour = LightMath.CompensateForDayNightTint(Color.white * m.Emission,
                            tint.linear, LightMath.DayNightCompensationMinChannel);
                    }
                    colour.a = 1;
                    _block.SetVector(Colour, colour);
                    m.Light.SetPropertyBlock(_block);
                }
                m.Showing = lit;
            }
        }

        // A similarity transform keeps the bulbs round, including on the turn.
        public static void AttachLine(Transform line, Vector3 mast, Vector3 rail, Vector2 from, Vector2 to)
        {
            Vector3 run = to - from;
            float scale = (rail - mast).magnitude / run.magnitude;
            Quaternion rotation = Quaternion.FromToRotation(run, rail - mast);
            line.localScale = Vector3.one * scale;
            line.SetPositionAndRotation(mast - rotation * ((Vector3)from * scale), rotation);
        }

        void Build(GameConfig config)
        {
            _built = true;
            if (!config.FestiveLayout || !config.FestiveAtlas || !config.FestiveMaterial) return;
            _layout = JsonUtility.FromJson<Catalog>(config.FestiveLayout.text).ForScene(gameObject.scene.name);
            if (_layout == null) return;
            _threshold = config.FestiveMaterial.GetFloat("_EmitGateThreshold");
            _softness = config.FestiveMaterial.GetFloat("_EmitGateSoftness");
            _block = new MaterialPropertyBlock();
            var sites = new Dictionary<(string, int), IFestiveSite>();
            var vessels = new Dictionary<string, Transform>();
            var street = new Dictionary<string, SpriteRenderer>();
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                if (_layout.region == "NineMileCreek")
                    foreach (var renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
                        if (renderer.sprite) street[renderer.name] = renderer;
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
                // The new street has its own projected garlands, tree and shop glass.
                // Retain the existing post, boat and restaurant mounts.
                if (_layout.region == "NineMileCreek" &&
                    (p.host == "structure.nmc_square_fountain" ||
                     p.host.StartsWith("structure.nmc_main_street_", StringComparison.Ordinal) ||
                     p.host == "structure.nmc_shed_hughie")) continue;
                Transform host;
                SpriteRenderer surface = null;
                IsoFacetHullRenderer hull = null;
                if (p.slot == "boat")
                {
                    if (!vessels.TryGetValue(p.host, out host) || p.from == p.to) continue;
                    hull = host.GetComponentInChildren<IsoFacetHullRenderer>(true);
                    if (!hull) continue;
                }
                else if ((p.slot == "facade" || p.slot == "green") && street.TryGetValue(p.host, out var sprite))
                {
                    host = sprite.transform;
                    if (p.slot == "facade") surface = sprite;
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
                group.sortingOrder = p.slot == "shell" || p.slot == "facade"
                    ? surface.sortingOrder + 1 : FootOrder(root.transform.position.y);
                if (surface) group.sortingLayerID = surface.sortingLayerID;
                var mount = new Mount { Root = root, Trim = Layer(false), Surface = surface,
                    Until = p.until, Gain = p.gain, Hull = hull, Group = group, Line = hull ? p : null };
                mount.BaseSprite = mount.Trim.sprite;
                if (p.lit)
                {
                    mount.Light = Layer(true);
                    mount.Light.enabled = false;
                    if (hull)
                    {
                        mount.Ppu = _layout.ppu;
                        hull.DecorativeLights = mount;
                    }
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
                if (m.Hull && ReferenceEquals(m.Hull.DecorativeLights, m)) m.Hull.DecorativeLights = null;
                Destroy(m.BaseSprite);
                if (m.GlowSprite) Destroy(m.GlowSprite);
                if (m.Root) { m.Root.SetActive(false); Destroy(m.Root); }
            }
            _mounts.Clear();
            _built = false;
        }
    }
}
