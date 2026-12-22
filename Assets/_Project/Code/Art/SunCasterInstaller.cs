using System.Collections.Generic;
using HiddenHarbours.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HiddenHarbours.Art
{
    /// <summary>Installs existing sprite shadows in loaded regions and on later arrivals.</summary>
    [DisallowMultipleComponent]
    public sealed class SunCasterInstaller : MonoBehaviour
    {
        struct Candidate
        {
            public SpriteRenderer Renderer;
            public Sprite Sprite;
            public int Order;
            public bool Enabled;
            public bool Active;
            public SpriteShadow Shadow;
        }

        static SunCasterInstaller _instance;
        readonly List<GameObject> _roots = new();
        readonly List<SpriteRenderer> _renderers = new();
        readonly Dictionary<SpriteRenderer, Candidate> _known = new();
        readonly List<SpriteShadow> _installed = new();
        readonly List<SpriteRenderer> _departed = new();
        readonly Dictionary<SceneHandle, bool> _sceneOptOuts = new();
        SunCasterRules _rules;
        float _timer;
        bool _castingEnabled = true;

        public IReadOnlyList<SpriteShadow> Installed => _installed;
        public static SunCasterInstaller Instance => _instance;
        public event System.Action ScanCompleted;

        public void RequestScan() => _timer = 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetHost() => _instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void InstallHost()
        {
            if (_instance != null) return;
            var rules = Resources.Load<SunCasterRules>(nameof(SunCasterRules));
            if (rules == null || !rules.IsValid(out _)) return;
            var host = new GameObject(nameof(SunCasterInstaller)) { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
            _instance = host.AddComponent<SunCasterInstaller>();
            _instance.Configure(rules);
        }

        public void Configure(SunCasterRules rules)
        {
            _rules = rules;
            _known.Clear();
            _sceneOptOuts.Clear();
            ScanLoadedScenes();
        }

        void OnEnable()
        {
            SceneManager.sceneLoaded += SceneLoaded;
            SceneManager.sceneUnloaded += SceneUnloaded;
        }
        void OnDisable()
        {
            SceneManager.sceneLoaded -= SceneLoaded;
            SceneManager.sceneUnloaded -= SceneUnloaded;
        }
        void OnDestroy() { if (_instance == this) _instance = null; }
        void SceneLoaded(Scene scene, LoadSceneMode mode) => ScanScene(scene);
        void SceneUnloaded(Scene scene) => _sceneOptOuts.Remove(scene.handle);

        void Update()
        {
            if (_rules == null) return;
            _timer -= Time.unscaledDeltaTime;
            if (_timer > 0f) return;
            _timer = _rules.ArrivalScanSeconds;
            ScanLoadedScenes();
        }

        public void ScanLoadedScenes()
        {
            if (_rules == null) return;
            var hostScene = gameObject.scene;
            bool hostSceneScanned = false;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                ScanScene(scene);
                if (scene == hostScene) hostSceneScanned = true;
            }
            // The host shares the persistent scene with promoted player bodies and runtime art.
            if (!hostSceneScanned) ScanScene(hostScene);
            _departed.Clear();
            foreach (var pair in _known)
                if (pair.Value.Renderer == null) _departed.Add(pair.Key);
            foreach (var renderer in _departed) _known.Remove(renderer);
            for (int i = _installed.Count - 1; i >= 0; i--)
                if (_installed[i] == null) _installed.RemoveAt(i);
            RefreshVisibility();
            ScanCompleted?.Invoke();
        }

        public void SetCasting(bool enabled)
        {
            _castingEnabled = enabled;
            RefreshVisibility();
        }

        void RefreshVisibility()
        {
            Camera camera = _rules != null && _rules.CameraDistanceMetres > 0f ? Camera.main : null;
            float rangeSquared = _rules != null ? _rules.CameraDistanceMetres * _rules.CameraDistanceMetres : 0f;
            foreach (var shadow in _installed)
            {
                if (shadow == null) continue;
                ApplyVisibility(shadow, camera, rangeSquared);
            }
        }

        void ApplyVisibility(SpriteShadow shadow, Camera camera, float rangeSquared)
        {
            bool on = _castingEnabled && (camera == null ||
                ((Vector2)(shadow.transform.position - camera.transform.position)).sqrMagnitude <= rangeSquared);
            if (shadow.enabled != on) shadow.enabled = on;
        }

        public void ScanScene(Scene scene)
        {
            if (_rules == null || !scene.IsValid() || !scene.isLoaded) return;
            if (!_sceneOptOuts.TryGetValue(scene.handle, out bool optOut))
            {
                optOut = _rules.ExcludesScene(scene.name);
                _sceneOptOuts.Add(scene.handle, optOut);
            }
            if (optOut) return;
            _roots.Clear();
            if (_roots.Capacity <= scene.rootCount) _roots.Capacity = scene.rootCount + 1;
            scene.GetRootGameObjects(_roots);
            foreach (var root in _roots)
            {
                _renderers.Clear();
                root.GetComponentsInChildren(true, _renderers);
                foreach (var renderer in _renderers) Consider(renderer);
            }
        }

        /// <summary>
        /// The figure's silhouette-mask child copies his sprite for the leaves' see-through, so any shadow
        /// from it is his shadow twice: a second lamp shadow, and a second sun shadow over his own whose
        /// edges show where the copy's pose differs. It casts none: the installer never gives it a caster,
        /// and switches off one it finds there.
        /// </summary>
        private static bool IsSilhouetteMask(SpriteRenderer renderer) =>
            renderer.gameObject.name == SilhouetteMaskSource.MaskChildName;

        /// <summary>
        /// A face cut at the live waterline (<see cref="TidalFaceWaterline"/>: a quay course, a ladder down to
        /// low water) draws only what stands above the tide, but a sun caster throws its WHOLE sprite from its
        /// foot, which is under water most of the day: the St Peters ladder laid a slanting ladder across open
        /// water, uncut, at every tide. Only a HUNG face loses its caster: one whose lip is set at a deck above
        /// the water (lip elevation above zero) and whose picture is measured down from that lip (the ladders,
        /// the tyres and fender strings), so most of its sprite hangs below the tide. A face standing up from
        /// the bed keeps its caster: a Whelps rock (lip at zero), a quay or breakwater crib (no hanging heights),
        /// because its shadow on dry rock and on the water beside it is true. One already on a face is left alone.
        /// </summary>
        public static bool HangsInTheTide(SpriteRenderer renderer) =>
            renderer.TryGetComponent<TidalFaceWaterline>(out var face) && face.IsConfigured && face.LipElevation > 0f &&
            face.HangsFromItsLip;

        /// <summary>A caster that names a <see cref="SunCastFloor"/> casts nothing below it (a building's low entry
        /// steps under its front wall's foot); every other caster keeps no floor.</summary>
        static void ApplyCastFloor(SpriteRenderer renderer, SpriteShadow shadow)
        {
            if (shadow == null) return;
            shadow.CastFloorBelowPivot = renderer.TryGetComponent<SunCastFloor>(out var floor)
                ? floor.MetresBelowPivot
                : float.PositiveInfinity;
        }

        /// <summary>Only new or changed candidates evaluate data; a settled pass allocates nothing.</summary>
        public SpriteShadow Consider(SpriteRenderer renderer)
        {
            if (_rules == null || renderer == null) return null;
            if (renderer.sortingOrder >= SortingBands.SunShadePool) return null;
            _known.TryGetValue(renderer, out var previous);
            bool active = renderer.gameObject.activeInHierarchy;
            if (previous.Renderer == renderer && previous.Shadow != null) return previous.Shadow;
            if (renderer.TryGetComponent<SpriteShadow>(out var existing))
            {
                var rule = _rules.ClassFor(renderer);
                if (rule != null && rule.CastOnWalkingDeck) SpriteShadow.Attach(renderer, true);
                // A caster baked into a scene before its class had a rule carries the component's own
                // default ground-contact flag (on). A class that names it is data and wins: the trees'
                // round pool at the trunk was exactly that default, never a rule. A caster no class
                // names keeps whatever it was baked with.
                if (rule != null)
                {
                    existing.CastsGroundContact = rule.CastsGroundContact;
                    existing.CastsTrunkFoot = rule.CastsTrunkFoot;
                }
                ApplyCastFloor(renderer, existing);
                if (IsSilhouetteMask(renderer))
                {
                    existing.CastsLampShadow = false;
                    existing.enabled = false;
                }
                _known[renderer] = new Candidate { Renderer = renderer, Shadow = existing };
                return existing;
            }
            if (previous.Renderer == renderer && previous.Sprite == renderer.sprite && previous.Order == renderer.sortingOrder &&
                previous.Enabled == renderer.enabled && previous.Active == active) return null;
            var next = new Candidate { Renderer = renderer, Sprite = renderer.sprite, Order = renderer.sortingOrder,
                Enabled = renderer.enabled, Active = active };
            if (!IsSilhouetteMask(renderer) && !HangsInTheTide(renderer) && _rules.Qualifies(renderer, out var settings))
            {
                next.Shadow = SpriteShadow.Attach(renderer, settings != null && settings.CastOnWalkingDeck);
                next.Shadow.CastsGroundContact = settings != null ? settings.CastsGroundContact : _rules.DefaultGroundContact;
                next.Shadow.CastsTrunkFoot = settings != null && settings.CastsTrunkFoot;
                next.Shadow.FootOffset = settings != null ? settings.FootOffset : _rules.DefaultFootOffset;
                next.Shadow.CastsLampShadow = settings == null || !settings.Floats;
                ApplyCastFloor(renderer, next.Shadow);
                _installed.Add(next.Shadow);
                // A scene load must not wake every distant caster until the next arrival scan.
                ApplyVisibility(next.Shadow, _rules.CameraDistanceMetres > 0f ? Camera.main : null,
                    _rules.CameraDistanceMetres * _rules.CameraDistanceMetres);
            }
            _known[renderer] = next;
            return next.Shadow;
        }
    }
}
