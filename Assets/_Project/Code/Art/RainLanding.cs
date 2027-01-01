using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using HiddenHarbours.Core;

namespace HiddenHarbours.Art
{
    /// <summary>
    /// The rain where it lands ashore. It reads the rain that is DRAWN (<see cref="VisibleRain"/>), fills and dries the
    /// puddles the ground shader draws, and keeps two small pools of sprites: drops off the eaves and splashes on planks
    /// and bare ground. How full a puddle stands is not saved: a load begins from the rain then falling. The rings on
    /// open water are not its business.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RainLanding : MonoBehaviour
    {
        private static readonly int RainId = Shader.PropertyToID("_GroundRain"), PuddleId = Shader.PropertyToID("_GroundPuddle"),
            PuddleSizeId = Shader.PropertyToID("_GroundPuddleSize");
        private const float Gravity = 9f, SplashSeconds = 0.21f;

        private struct Edge { public SpriteRenderer House; public RainLandingDef.Eave Eave; public float Carry; }
        private struct Drip { public bool Alive; public Vector2 At; public float Fallen, Fall, Speed; }
        private struct Splash { public bool Alive; public float Age; }

        private static bool _installed;
        public static RainLanding Instance { get; private set; }

        private readonly List<Edge> _edges = new List<Edge>();
        private RainLandingDef _def;
        private Drip[] _drips;
        private Splash[] _splashes;
        private SpriteRenderer[] _dripOn, _splashOn;
        private Sprite _drop;
        private Sprite[] _splash;
        private double _last = double.NaN;
        private float _run, _roof, _carry;
        private int _born, _nextDrip, _nextSplash;

        /// <summary>How full the puddles stand, 0..1.</summary>
        public float Wet01 { get; private set; }
        public int Eaves => _edges.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            if (_installed) return;
            _installed = true;
            var host = new GameObject("RainLanding") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
            host.AddComponent<RainLanding>();
        }

        private void Awake()
        {
            if (Instance == null) Instance = this;
            _def = Resources.Load<RainLandingDef>(RainLandingDef.ResourcePath);
            if (_def == null) { enabled = false; return; }
            _drop = Pixels("#", "#", "#");
            _splash = new[] { Pixels(".#.", "###"), Pixels("#.#", "...", ".#."), Pixels("#...#", ".....", ".....") };
            _drips = new Drip[_def.MostDrips];
            _splashes = new Splash[_def.MostSplashes];
            _dripOn = Pool(_drips.Length, "drip");
            _splashOn = Pool(_splashes.Length, "splash");
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded -= OnScene;
            SceneManager.sceneLoaded += OnScene;
        }


        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnScene;
            Shader.SetGlobalVector(RainId, Vector4.zero);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Discard(_drop);
            if (_splash != null) foreach (Sprite s in _splash) Discard(s);
        }

        private static void Discard(Sprite s)
        {
            if (s == null) return;
            Texture2D t = s.texture;
            Destroy(s);
            Destroy(t);
        }

        private SpriteRenderer[] Pool(int n, string part)
        {
            var pool = new SpriteRenderer[n];
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject(part);
                go.transform.SetParent(transform, false);
                pool[i] = go.AddComponent<SpriteRenderer>();
                pool[i].color = _def.Drop;
                pool[i].enabled = false;
            }
            return pool;
        }

        private static Sprite Pixels(params string[] rows)
        {
            int w = rows[0].Length, h = rows.Length;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, true) { name = "RainLanding", filterMode = FilterMode.Point };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) tex.SetPixel(x, h - 1 - y, rows[y][x] == '#' ? Color.white : Color.clear);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), 32, 0, SpriteMeshType.FullRect);
        }

        private void OnScene(Scene scene, LoadSceneMode mode)
        {
            _edges.RemoveAll(e => e.House == null || e.House.gameObject.scene == scene);
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (SpriteRenderer sr in root.GetComponentsInChildren<SpriteRenderer>(true))
                    foreach (RainLandingDef.Eave eave in _def.Eaves)
                        if (sr.sprite != null && eave.House == sr.sprite && !VillageWind.MadeInPlay(sr)) _edges.Add(new Edge { House = sr, Eave = eave });
        }

        /// <summary>How full the puddles stand after this many seconds of this much rain: a sleep is one long step.</summary>
        public static float WetAfter(float wet, float rain, float seconds, RainLandingDef def) => rain > 0.02f
            ? Mathf.MoveTowards(wet, Mathf.Max(wet, Mathf.Sqrt(rain)), seconds * rain / def.FillSeconds)
            : Mathf.MoveTowards(wet, 0f, seconds / def.DrySeconds);

        private void Update()
        {
            IGameClock clock = GameServices.Clock;
            float rain = VisibleRain.Intensity01;
            if (clock == null) { _last = double.NaN; Wet01 = 0f; Shader.SetGlobalVector(RainId, Vector4.zero); return; }
            double now = clock.TotalSeconds;
            if (double.IsNaN(_last) || now < _last) Wet01 = Mathf.Sqrt(rain);
            else Wet01 = WetAfter(Wet01, rain, (float)(now - _last), _def);
            _last = now;
            if (AmbientGlobals.GameHeld) return;

            float dt = WallFrame.DeltaSeconds;
            _run += dt;
            Shader.SetGlobalVector(RainId, new Vector4(Wet01, rain, _run, _def.PuddleMetres));
            Shader.SetGlobalVector(PuddleId, _def.PuddleSky.linear);
            Shader.SetGlobalVector(PuddleSizeId, new Vector4(_def.PuddleHalfLength.x, _def.PuddleHalfLength.y, _def.PuddleShare, 0f));

            Camera cam = AmbientGlobals.ResolveCamera();
            bool seen = cam != null && !PlayerStorey.Indoors;
            _roof = rain > 0.02f ? Mathf.MoveTowards(_roof, rain, dt * 0.3f) : Mathf.MoveTowards(_roof, 0f, dt / Mathf.Max(1f, _def.DripOnSeconds));
            if (seen && _roof > 0f) FeedEaves(cam, dt);
            if (seen && rain > 0.02f) FeedSplashes(cam, rain, dt);
            Fall(dt);
        }

        private void FeedEaves(Camera cam, float dt)
        {
            float half = cam.orthographicSize + 4f, wide = half * cam.aspect;
            Vector2 mid = cam.transform.position;
            for (int i = _edges.Count - 1; i >= 0; i--)
            {
                Edge e = _edges[i];
                if (e.House == null) { _edges.RemoveAt(i); continue; }
                if (!e.House.enabled || !e.House.gameObject.activeInHierarchy || e.House.sprite != e.Eave.House) continue;
                Vector2 foot = (Vector2)e.House.transform.position - e.House.sprite.pivot / 32f;
                Vector2 a = foot + e.Eave.From / 32f, b = foot + e.Eave.To / 32f;
                Vector2 off = (a + b) * 0.5f - mid;
                if (Mathf.Abs(off.x) > wide + 6f || Mathf.Abs(off.y) > half + 6f) continue;
                e.Carry += Vector2.Distance(a, b) * _def.DripsPerMetre * _roof * dt;
                while (e.Carry >= 1f)
                {
                    e.Carry -= 1f;
                    // Eaves drip from the same few places, not evenly along.
                    int n = _born++;
                    float along = Mathf.Floor(AmbientParticleMath.Hash01(n, 5) * 40f);
                    along = (along + AmbientParticleMath.Hash01((int)along, 13)) / 40f;
                    _drips[_nextDrip] = new Drip { Alive = true, At = Vector2.Lerp(a, b, along), Fall = e.Eave.Fall / 32f };
                    _dripOn[_nextDrip].sprite = _drop;
                    _dripOn[_nextDrip].sortingLayerID = e.House.sortingLayerID;
                    _dripOn[_nextDrip].sortingOrder = e.House.sortingOrder + 1;
                    _nextDrip = (_nextDrip + 1) % _drips.Length;
                }
                _edges[i] = e;
            }
        }

        private void FeedSplashes(Camera cam, float rain, float dt)
        {
            _carry += _def.SplashesPerSecond * rain * dt;
            float half = cam.orthographicSize, wide = half * cam.aspect;
            Vector2 mid = cam.transform.position;
            for (; _carry >= 1f; _carry -= 1f)
            {
                int n = _born++;
                var at = new Vector2(mid.x + (AmbientParticleMath.Hash01(n, 17) * 2f - 1f) * wide, mid.y + (AmbientParticleMath.Hash01(n, 23) * 2f - 1f) * half);
                if (Hard(at)) Burst(at, SortingBands.DecorFloor);
            }
        }

        private bool Hard(Vector2 at)
        {
            if (StandableSurfaces.TryGetDeckElevationNow(at, out _)) return true;
            if (!GroundZoneSources.TryGetZoneNow(at, out string zone)) return false;
            for (int i = 0; i < _def.HardZones.Length; i++) if (_def.HardZones[i] == zone) return true;
            return false;
        }

        private void Burst(Vector2 at, int order)
        {
            _splashes[_nextSplash] = new Splash { Alive = true };
            SpriteRenderer sr = _splashOn[_nextSplash];
            sr.transform.position = Snap(at);
            sr.sortingOrder = order;
            sr.sprite = _splash[0];
            sr.enabled = true;
            _nextSplash = (_nextSplash + 1) % _splashes.Length;
        }

        private static Vector3 Snap(Vector2 at) => new Vector3(Mathf.Round(at.x * 32f) / 32f, Mathf.Round(at.y * 32f) / 32f, -0.1f);

        private void Fall(float dt)
        {
            for (int i = 0; i < _drips.Length; i++)
            {
                ref Drip d = ref _drips[i];
                SpriteRenderer sr = _dripOn[i];
                if (!d.Alive) { if (sr.enabled) sr.enabled = false; continue; }
                d.Speed += Gravity * dt;
                d.Fallen += d.Speed * dt;
                if (d.Fallen >= d.Fall)
                {
                    d.Alive = false;
                    sr.enabled = false;
                    Burst(d.At + Vector2.down * d.Fall, sr.sortingOrder);
                    continue;
                }
                sr.transform.position = Snap(d.At + Vector2.down * d.Fallen);
                if (!sr.enabled) sr.enabled = true;
            }
            for (int i = 0; i < _splashes.Length; i++)
            {
                ref Splash s = ref _splashes[i];
                if (!s.Alive) continue;
                s.Age += dt;
                int frame = (int)(s.Age / SplashSeconds * _splash.Length);
                if (frame >= _splash.Length) { s.Alive = false; _splashOn[i].enabled = false; continue; }
                _splashOn[i].sprite = _splash[frame];
            }
        }
    }
}
