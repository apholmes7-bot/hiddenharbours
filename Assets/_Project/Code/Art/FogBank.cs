using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using HiddenHarbours.Core;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// Draws the authored bank of fog (Core's <see cref="LocalWeather.Fog"/>): where it lies on the water, and how it
    /// closes round the one looking. One quad over the view, in the day's own light, so it is grey by day and dark by
    /// night and a lamp still glows in it. It draws only; with no bank set it costs one test a frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FogBank : MonoBehaviour
    {
        public const string MaterialPath = "Weather/FogBank";
        // Over the whole assembled world and the sun's shade on it (no tree throws its shadow on a fog), under the lamps.
        // So it is over the day's tint too, and takes that light for itself.
        private const int SortingOrder = SortingBands.SunShade + 1;
        private const float CameraZOffset = 0.4f, OverscanMetres = 1f;
        // The far lumps move with the bank, the near ones with the air: a share of the wind, held down in a gale so
        // the fog streams and does not flicker.
        private const float NearShare = 3f, FarShare = 1f, MostNear = 5f, OwnDrift = 0.35f;

        private static readonly int TintId = Shader.PropertyToID("_FogTint"), BankId = Shader.PropertyToID("_FogBank"),
            EyesId = Shader.PropertyToID("_FogEyes"), DriftId = Shader.PropertyToID("_FogDrift"),
            Edge0Id = Shader.PropertyToID("_FogEdge0"), Edge1Id = Shader.PropertyToID("_FogEdge1"),
            Edge2Id = Shader.PropertyToID("_FogEdge2"), Edge3Id = Shader.PropertyToID("_FogEdge3"),
            LampsId = Shader.PropertyToID("_FogLamps"), LampAtId = Shader.PropertyToID("_FogLampAt"),
            LampColourId = Shader.PropertyToID("_FogLampColour"), NightId = Shader.PropertyToID("_FogNight"),
            NightFromId = Shader.PropertyToID("_FogNightFrom"),
            LampWarmId = Shader.PropertyToID("_FogLampWarm"), ClearId = Shader.PropertyToID("_FogClear");

        private const int MostLamps = 4;   // the shader's own
        private readonly Vector4[] _lampAt = new Vector4[MostLamps], _lampColour = new Vector4[MostLamps];
        private readonly float[] _lampFar = new float[MostLamps];
        private Color _night, _lampWarm = Color.white;
        private Vector2 _nightFrom;

        private static bool _installed;
        public static FogBank Instance { get; private set; }

        private MeshRenderer _over;
        private Mesh _quad;
        private MaterialPropertyBlock _block;
        private Vector2 _near, _far;

        /// <summary>True while any of the bank is drawn.</summary>
        public bool Showing => _over != null && _over.enabled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            if (_installed) return;
            _installed = true;
            var host = new GameObject("FogBank") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
            host.AddComponent<FogBank>();
        }

        private void Awake()
        {
            if (Instance == null) Instance = this;
            _block = new MaterialPropertyBlock();
            _quad = new Mesh { name = "FogBank" };
            _quad.vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) };
            _quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            _quad.bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f);
            var go = new GameObject("fog");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = _quad;
            _over = go.AddComponent<MeshRenderer>();
            _over.sharedMaterial = Resources.Load<Material>(MaterialPath);
            _over.shadowCastingMode = ShadowCastingMode.Off;
            if (_over.sharedMaterial != null) { _night = _over.sharedMaterial.GetColor(NightId); _nightFrom = _over.sharedMaterial.GetVector(NightFromId); _lampWarm = _over.sharedMaterial.GetColor(LampWarmId).linear; }
            _over.receiveShadows = false;
            _over.sortingOrder = SortingOrder;
            _over.enabled = false;
        }

        private void OnEnable() => RenderPipelineManager.beginCameraRendering += OnCamera;

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnCamera;
            if (_over != null) _over.enabled = false;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_quad == null) return;
            if (Application.isPlaying) Destroy(_quad); else DestroyImmediate(_quad);
        }

        private void LateUpdate()
        {
            if (!LocalWeather.Fog.Showing) { if (_over.enabled) _over.enabled = false; return; }
            if (!AmbientGlobals.GameHeld)
            {
                Vector2 air = Vector2.ClampMagnitude(AmbientGlobals.Wind * NearShare, MostNear) + new Vector2(OwnDrift, OwnDrift * 0.4f);
                float dt = WallFrame.DeltaSeconds;
                _near -= air * dt;
                _far -= air * (FarShare / NearShare * dt);
            }
            Place(AmbientGlobals.ResolveCamera());
        }

        private void OnCamera(ScriptableRenderContext context, Camera cam)
        {
            if (cam != null && cam.cameraType == CameraType.Game) Place(cam);
        }

        private int LampsNear(Vector2 at)
        {
            float lum = AmbientGlobals.Brightness;
            IReadOnlyList<SceneLight> lights = LampShadowSystem.LiveLights;
            int n = 0;
            for (int i = 0; i < lights.Count; i++)
            {
                SceneLight light = lights[i];
                if (light == null || light.Indoor || !light.isActiveAndEnabled) continue;
                float lit = light.Intensity * light.NightGateNow(lum, lum > 0.001f);
                if (lit <= 0.01f) continue;
                Vector2 from = light.BloomWorldOrigin;
                float far = (from - at).sqrMagnitude;
                int k = n;
                while (k > 0 && _lampFar[k - 1] > far) k--;
                if (k >= MostLamps) continue;
                for (int j = Mathf.Min(n, MostLamps - 1); j > k; j--) { _lampFar[j] = _lampFar[j - 1]; _lampAt[j] = _lampAt[j - 1]; _lampColour[j] = _lampColour[j - 1]; }
                _lampFar[k] = far;
                _lampAt[k] = new Vector4(from.x, from.y, 0f, 0f);
                _lampColour[k] = light.Color.linear * _lampWarm * Mathf.Min(1f, lit);
                n = Mathf.Min(n + 1, MostLamps);
            }
            return n;
        }

        /// <summary>Lay the bank over what this camera sees.</summary>
        public void Place(Camera cam)
        {
            LocalFog fog = LocalWeather.Fog;
            bool on = fog.Showing && cam != null && cam.orthographic;
            if (_over.enabled != on) _over.enabled = on;
            if (!on) return;

            Vector3 at = cam.transform.position;
            float tall = 2f * (cam.orthographicSize + OverscanMetres);
            _over.transform.SetPositionAndRotation(new Vector3(at.x, at.y, -CameraZOffset), Quaternion.identity);
            _over.transform.localScale = new Vector3(tall * Mathf.Max(1f, cam.aspect) + OverscanMetres, tall, 1f);

            // By night the fog keeps a little light of its own, and the lamps nearest the middle of the view stand in it.
            float dark = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_nightFrom.x, _nightFrom.y, AmbientGlobals.Brightness));
            Color tint = fog.Tint * AmbientGlobals.DayNightTint + _night * dark;
            tint.a = 1f;
            int lamps = dark > 0f ? LampsNear(at) : 0;
            _block.SetVector(LampsId, new Vector4(lamps, dark, 0f, 0f));
            _block.SetVectorArray(LampAtId, _lampAt);
            _block.SetVectorArray(LampColourId, _lampColour);
            _block.SetColor(TintId, tint);
            _block.SetVector(Edge0Id, fog.E0);
            _block.SetVector(Edge1Id, fog.E1);
            _block.SetVector(Edge2Id, fog.E2);
            _block.SetVector(Edge3Id, fog.E3);
            _block.SetVector(BankId, new Vector4(fog.BankMetres, fog.FeatherMetres, fog.Edges, fog.Strength01));
            _block.SetVector(EyesId, new Vector4(fog.Eyes.x, fog.Eyes.y, fog.SeeMetres, fog.Blind01));
            _block.SetVector(ClearId, new Vector4(fog.Clear.xMin, fog.Clear.yMin, fog.Clear.xMax, fog.Clear.yMax));
            _block.SetVector(DriftId, new Vector4(_near.x, _near.y, _far.x, _far.y));
            _over.SetPropertyBlock(_block);
        }
    }
}
