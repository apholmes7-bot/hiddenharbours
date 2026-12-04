#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <para><b>Why the creek's lamps light nothing on a plate: the measurement.</b> Loads the creek, seeks dusk and
    /// night, frames on the campground, Shore Lane and the wharf with the game's own camera, and writes for each frame:
    /// the tint, every registered lamp sorted by why it does or does not pool, which lamps hold the pool slots and how
    /// far they are from the camera, and a plate taken the way <see cref="NmcKeyScenePlatesPlayTests"/> takes it. Then
    /// it lets the lamp systems choose again for the camera where it now stands and takes the same plate.</para>
    /// <para>Runs only with <c>-nmcNightProbe &lt;dir&gt;</c>; skipped otherwise. Needs a GPU.</para>
    /// </summary>
    public class NmcNightLightsProbePlayTests
    {
        static string SceneName = "NineMileCreek";
        const string Arg = "-nmcNightProbe";
        const int PlateHeightPx = 900, PlateWidthPx = 1600;
        const float PlateWorldHeightMetres = PlateHeightPx / (float)CameraFollow.AssetsPPU;
        const double NightHour = 23.0;
        const int MaxSettleFrames = 600, MaxFrameOnFrames = 400;

        static string[] Targets = { "NmcKeyScene_nmc_campground", "NmcKeyScene_nmc_shore_lane", "wharf" };

        GameObject _core, _anchor;
        Camera _cam;
        RenderTexture _rt;
        bool _loaded;
        float _engineTimeScale = 1f;
        string _dir;
        readonly StringBuilder _log = new StringBuilder();

        static string ArgValue(string name)
        {
            string[] a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return null;
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator TheCreekAtDuskAndNight_WhyTheLampsLightNothing()
        {
            WharfNightStage.RequireAGraphicsDevice();
            _dir = ArgValue(Arg);
            if (string.IsNullOrEmpty(_dir)) Assert.Ignore("run with " + Arg + " <dir>");
            Directory.CreateDirectory(_dir);
            SceneName = ArgValue(Arg + "Scene") ?? "NineMileCreek";
            string targets = ArgValue(Arg + "Targets");
            if (!string.IsNullOrEmpty(targets)) Targets = targets.Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries);

            for (var e = LoadTheCreek(); e.MoveNext();) yield return e.Current;
            _rt = new RenderTexture(PlateWidthPx, PlateHeightPx, 24, RenderTextureFormat.ARGBHalf);
            _rt.Create();

            DaylightHours sky = DaylightHours.Shared;
            double dusk = sky != null ? (sky.SunsetHour + sky.NightHour) / 2.0
                : (DaylightHours.DefaultSunsetHour + DaylightHours.DefaultNightHour) / 2.0;
            double day = GameServices.Config.SecondsPerDay;

            var times = new List<(string, double)> { ("dusk", dusk), ("night", NightHour) };
            // Optional: other hours to shoot instead, as label=hour pairs (e.g. "day=12" for a daylight plate).
            string hours = ArgValue(Arg + "Hours");
            if (!string.IsNullOrEmpty(hours))
            {
                times.Clear();
                foreach (string pair in hours.Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries))
                {
                    string[] kv = pair.Split('=');
                    times.Add((kv[0], double.Parse(kv[1], System.Globalization.CultureInfo.InvariantCulture)));
                }
            }
            foreach (var (when, hour) in times)
            {
                _cam.targetTexture = null;
                for (var e = SeekAndSettle(day + hour / 24.0 * day); e.MoveNext();) yield return e.Current;
                _cam.targetTexture = _rt;
                _cam.aspect = (float)PlateWidthPx / PlateHeightPx;
                Color tint = Shader.GetGlobalColor("_DayNightTint");
                Line($"== {when} {hour:0.00} h  tint ({tint.r:0.000}, {tint.g:0.000}, {tint.b:0.000}) luma {LightMath.Luminance(tint):0.0000}");

                foreach (string target in Targets)
                {
                    if (!TryFrame(target, out Vector2 at, out string label)) { Line($"-- {target}: not found"); continue; }
                    for (var e = FrameOn(at, PlateWorldHeightMetres); e.MoveNext();) yield return e.Current;
                    string name = $"{label}-{when}";
                    Line($"-- {name}: camera ({_cam.transform.position.x:0.0}, {_cam.transform.position.y:0.0}) ortho {_cam.orthographicSize:0.00}");
                    Report("as the plate test leaves it", at);
                    Save(name + "-stale.png");

                    LampPoolSystem.Instance?.PublishFrame(_cam, true);
                    LampShadowSystem.Instance?.PublishFrame(_cam, true);
                    _cam.Render();
                    Report("after a reselect for this camera", at);
                    Save(name + "-fresh.png");

                    // The same frame with no pools at all: what the lamps add.
                    LampShadowProfile prof = LampPoolSystem.Instance != null ? LampPoolSystem.Instance.Profile : null;
                    if (prof != null)
                    {
                        bool was = prof.PoolsEnabled;
                        prof.PoolsEnabled = false;
                        LampPoolSystem.Instance.PublishFrame(_cam, true);
                        Save(name + "-nopool.png");
                        prof.PoolsEnabled = was;
                        LampPoolSystem.Instance.PublishFrame(_cam, true);
                    }

                    // The same frame with pools but no cast shadows: tells a pool edge from a shadow.
                    LampShadowProfile shadowProf = LampShadowSystem.Instance != null ? LampShadowSystem.Instance.Profile : null;
                    if (shadowProf != null)
                    {
                        float was = shadowProf.Strength;
                        shadowProf.Strength = 0f;
                        LampShadowSystem.Instance.PublishFrame(_cam, true);
                        LampPoolSystem.Instance?.PublishFrame(_cam, true);
                        Save(name + "-noshadow.png");
                        shadowProf.Strength = was;
                        LampShadowSystem.Instance.PublishFrame(_cam, true);
                    }
                }
            }
            File.WriteAllText(Path.Combine(_dir, "probe.txt"), _log.ToString());
        }

        void Line(string s) { _log.AppendLine(s); Debug.Log("[nmc-night-probe] " + s); }

        bool TryFrame(string target, out Vector2 at, out string label)
        {
            at = default; label = target;
            Scene scene = SceneManager.GetSceneByName(SceneName);
            GameObject root = scene.GetRootGameObjects().FirstOrDefault(g =>
                target == "wharf" ? g.name.IndexOf("Wharf", System.StringComparison.OrdinalIgnoreCase) >= 0
                                  : g.name == target);
            if (root == null)
                root = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true))
                    .Select(x => x.gameObject).FirstOrDefault(g => g.name == target);
            if (root == null)
            {
                if (target == "wharf") Line("roots: " + string.Join(", ", scene.GetRootGameObjects().Select(g => g.name)));
                return false;
            }
            label = target == "wharf" ? "wharf" : (SceneName == "NineMileCreek" ? "" : SceneName + "-") + target.Replace("NmcKeyScene_nmc_", "");
            // Frame on the densest lamp: the lamp (not a window spill) with the most lamps within half a frame.
            List<SceneLight> lamps = root.GetComponentsInChildren<SceneLight>(true)
                .Where(l => !l.name.StartsWith("windowGlow_")).ToList();
            if (lamps.Count == 0) lamps = root.GetComponentsInChildren<SceneLight>(true).ToList();
            if (lamps.Count == 0)
            {
                Renderer[] r = root.GetComponentsInChildren<SpriteRenderer>(false);
                if (r.Length == 0) return false;
                at = r[0].bounds.center;
                return true;
            }
            float half = PlateWorldHeightMetres * 0.5f;
            SceneLight best = lamps.OrderByDescending(l => lamps.Count(o =>
                Mathf.Abs(o.WorldOrigin.x - l.WorldOrigin.x) < half && Mathf.Abs(o.WorldOrigin.y - l.WorldOrigin.y) < half * 0.6f))
                .ThenBy(l => l.name, System.StringComparer.Ordinal).First();
            at = best.WorldOrigin;
            label += $"({lamps.Count} lamps in root)";
            label = label.Split('(')[0];
            return true;
        }

        void Report(string stage, Vector2 at)
        {
            var sys = LampPoolSystem.Instance;
            Color tint = Shader.GetGlobalColor("_DayNightTint");
            float luma = LightMath.Luminance(tint);
            bool cycle = luma >= 0.001f;
            IReadOnlyList<SceneLight> live = LampShadowSystem.LiveLights;
            int noReach = 0, noHeight = 0, noIntensity = 0, gatedOff = 0, pools = 0, glows = 0, glowPools = 0;
            float halfH = _cam.orthographicSize, halfW = halfH * _cam.aspect;
            Vector2 eye = _cam.transform.position;
            int onScreen = 0, onScreenPools = 0;
            foreach (SceneLight l in live)
            {
                bool glow = l.name.StartsWith("windowGlow_");
                if (glow) glows++;
                bool vis = Mathf.Abs(l.WorldOrigin.x - eye.x) < halfW && Mathf.Abs(l.WorldOrigin.y - eye.y) < halfH;
                if (vis) onScreen++;
                if (l.Intensity <= 0f) { noIntensity++; continue; }
                if (l.ReachMetres <= 0f) { noReach++; continue; }
                if (l.LampHeightMeters <= 0f) { noHeight++; continue; }
                if (!LampPoolSystem.PoolsLight(l, luma, cycle, out _)) { gatedOff++; continue; }
                pools++;
                if (glow) glowPools++;
                if (vis) onScreenPools++;
            }
            Line($"   [{stage}] registered {live.Count} (window spills {glows}); can pool {pools} (spills {glowPools}); " +
                 $"no intensity {noIntensity}, no reach {noReach}, no height {noHeight}, gated off {gatedOff}; " +
                 $"on screen {onScreen}, of them can pool {onScreenPools}");
            if (sys == null) { Line("   LampPoolSystem: NONE"); return; }
            LampShadowProfile p = sys.Profile;
            Line($"   pools: size {sys.PoolSize} active {sys.ActivePoolCount} (profile MaxPools {p.MaxPools}, strength {p.PoolStrength}, refreshHz {p.RefreshHz}); " +
                 $"timeScale {Time.timeScale} deltaTime {Time.deltaTime:0.0000}");
            for (int i = 0; i < sys.ActivePoolCount; i++)
            {
                SceneLight l = sys.SlotLight(i);
                if (l == null) continue;
                LampPoolSystem.PoolsLight(l, luma, cycle, out float gate);
                float gain = LightMath.PoolBaseGain(p.PoolStrength, l.Intensity, gate, luma);
                MeshRenderer r = sys.SlotRenderer(i);
                Line(string.Format(CultureInfo.InvariantCulture,
                    "     slot {0}: {1}/{2} at {3:0.0} m from camera, on screen {4}; I {5:0.00} reach {6:0.00} h {7:0.00} gate {8:0.00} gain {9:0.00} colour ({10:0.00},{11:0.00},{12:0.00}) shadows {13} | {14} layer {15} order {16} shader {17}",
                    i, l.transform.parent != null ? l.transform.parent.name : "-", l.name, ((Vector2)l.WorldOrigin - eye).magnitude,
                    Mathf.Abs(l.WorldOrigin.x - eye.x) < halfW && Mathf.Abs(l.WorldOrigin.y - eye.y) < halfH,
                    l.Intensity, l.ReachMetres, l.LampHeightMeters, gate, gain, l.Color.r, l.Color.g, l.Color.b, l.CastsShadows,
                    r != null && r.enabled ? "drawn" : "idle", r != null ? r.sortingLayerName : "-", r != null ? r.sortingOrder : 0,
                    r != null && r.sharedMaterial != null ? r.sharedMaterial.shader.name : "-"));
            }
            // The lamps in frame that did NOT win a slot.
            var chosen = new HashSet<SceneLight>();
            for (int i = 0; i < sys.ActivePoolCount; i++) if (sys.SlotLight(i) != null) chosen.Add(sys.SlotLight(i));
            int shown = 0;
            foreach (SceneLight l in live.OrderBy(l => ((Vector2)l.WorldOrigin - eye).sqrMagnitude))
            {
                if (chosen.Contains(l)) continue;
                if (!(Mathf.Abs(l.WorldOrigin.x - eye.x) < halfW && Mathf.Abs(l.WorldOrigin.y - eye.y) < halfH)) continue;
                if (shown++ >= 12) break;
                LampPoolSystem.PoolsLight(l, luma, cycle, out float gate);
                Line(string.Format(CultureInfo.InvariantCulture,
                    "     no slot: {0}/{1} at {2:0.0} m; I {3:0.00} reach {4:0.00} h {5:0.00} gate {6:0.00} bloom {7} shadows {8} colour ({9:0.00},{10:0.00},{11:0.00})",
                    l.transform.parent != null ? l.transform.parent.name : "-", l.name, ((Vector2)l.WorldOrigin - eye).magnitude,
                    l.Intensity, l.ReachMetres, l.LampHeightMeters, gate, l.DrawsBloom, l.CastsShadows, l.Color.r, l.Color.g, l.Color.b));
            }
        }

        void Save(string name)
        {
            _cam.Render();
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = _rt;
            var tex = new Texture2D(PlateWidthPx, PlateHeightPx, TextureFormat.RGBAFloat, false, true);
            tex.ReadPixels(new Rect(0, 0, PlateWidthPx, PlateHeightPx), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            Color[] px = tex.GetPixels();
            Object.DestroyImmediate(tex);
            var outTex = new Texture2D(PlateWidthPx, PlateHeightPx, TextureFormat.RGBA32, false);
            var c32 = new Color32[px.Length];
            for (int i = 0; i < px.Length; i++)
            {
                Color c = px[i];
                c.r = Mathf.Clamp01(c.r); c.g = Mathf.Clamp01(c.g); c.b = Mathf.Clamp01(c.b); c.a = 1f;
                c32[i] = c.gamma;
            }
            outTex.SetPixels32(c32);
            outTex.Apply();
            File.WriteAllBytes(Path.Combine(_dir, name), outTex.EncodeToPNG());
            Object.DestroyImmediate(outTex);
        }

        [UnityTearDown]
        public IEnumerator TearDownTheCreek()
        {
            if (!_loaded) yield break;
            _loaded = false;
            Time.timeScale = _engineTimeScale > 0f ? _engineTimeScale : 1f;
            if (_cam != null) { _cam.targetTexture = null; _cam.ResetAspect(); }
            if (_rt != null) { _rt.Release(); Object.DestroyImmediate(_rt); _rt = null; }
            if (_anchor != null) Object.Destroy(_anchor);
            if (_core != null) Object.Destroy(_core);
            yield return null;
            GameServices.Clock = null;
            GameServices.Environment = null;
            const string cleanupName = "NmcNightProbeCleanup";
            Scene clean = SceneManager.GetSceneByName(cleanupName);
            if (!clean.IsValid() || !clean.isLoaded) clean = SceneManager.CreateScene(cleanupName);
            if (clean.IsValid()) SceneManager.SetActiveScene(clean);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s.IsValid() && s != clean && s.name == SceneName)
                    yield return HiddenHarbours.Tests.Support.SceneSettle.Unload(s);
            }
            LogAssert.ignoreFailingMessages = false;
        }

        IEnumerator LoadTheCreek()
        {
            _loaded = true;
            LogAssert.ignoreFailingMessages = true;
            _engineTimeScale = Time.timeScale;
            Time.timeScale = 1f;
            foreach (GameRoot old in Object.FindObjectsByType<GameRoot>()) Object.Destroy(old.transform.root.gameObject);
            yield return null;
            GameServices.Clock = null;
            GameServices.Environment = null;
            yield return HiddenHarbours.Tests.Support.SceneSettle.Load(SceneName, LoadSceneMode.Single);
            for (int i = 0; i < 8; i++) yield return null;
            GameRoot[] roots = Object.FindObjectsByType<GameRoot>();
            Assert.That(roots.Length, Is.EqualTo(1));
            _core = roots[0].transform.root.gameObject;
            ShellFlow.ContinueGame();
            yield return null;
            _cam = Camera.main;
            Assert.That(_cam, Is.Not.Null);
        }

        static IEnumerator SeekAndSettle(double at)
        {
            IGameClock clock = GameServices.Clock;
            Time.timeScale = 1f;
            clock.TimeScale = 1f;
            clock.SeekTo(at);
            Color tint = Shader.GetGlobalColor("_DayNightTint");
            int still = 0, frames = 0;
            while (still < 4 && frames < MaxSettleFrames)
            {
                yield return null;
                frames++;
                Color now = Shader.GetGlobalColor("_DayNightTint");
                float move = Mathf.Abs(now.r - tint.r) + Mathf.Abs(now.g - tint.g) + Mathf.Abs(now.b - tint.b);
                still = move < 1e-4f ? still + 1 : 0;
                tint = now;
            }
            clock.TimeScale = 0f;
            for (int i = 0; i < 2; i++) yield return null;
        }

        IEnumerator FrameOn(Vector2 at, float worldHeightMetres)
        {
            var follow = Object.FindAnyObjectByType<CameraFollow>();
            if (_anchor == null) _anchor = new GameObject("NmcNightProbeAnchor (test)");
            _anchor.transform.position = new Vector3(at.x, at.y, 0f);
            follow.Target = _anchor.transform;
            follow.Smooth = 1000f;
            _cam.transform.position = new Vector3(at.x, at.y, _cam.transform.position.z);
            follow.SetFraming(worldHeightMetres, 0f);
            Time.timeScale = 0f;
            Vector3 lastPos = _cam.transform.position;
            float lastSize = _cam.orthographicSize;
            int still = 0, frames = 0;
            while (still < 5 && frames < MaxFrameOnFrames)
            {
                yield return null;
                frames++;
                bool moved = (_cam.transform.position - lastPos).sqrMagnitude > 1e-8f
                             || Mathf.Abs(_cam.orthographicSize - lastSize) > 1e-5f;
                still = moved ? 0 : still + 1;
                lastPos = _cam.transform.position;
                lastSize = _cam.orthographicSize;
            }
            for (int i = 0; i < 6; i++) yield return null;
        }
    }
}
#endif
