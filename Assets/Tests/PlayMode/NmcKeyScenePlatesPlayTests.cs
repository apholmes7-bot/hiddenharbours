#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <para><b>The creek's key scenes, as the game shows them.</b> Every root the key-scene pieces step wrote
    /// (<c>NmcKeyScene_*</c>), framed on what it draws, through the game's own camera at midday and at night on day 1.
    /// The plates go to <c>temporaryCachePath/nmc-key-scenes/</c>.</para>
    ///
    /// <para>Documents, not goldens: a case asserts only that each placed root draws and that each plate is not one flat
    /// colour. Every case needs a GPU: with no graphics device (CI's Null device) it reads Skipped before it loads
    /// anything.</para>
    /// </summary>
    public class NmcKeyScenePlatesPlayTests
    {
        const string SceneName = "NineMileCreek";
        const string PlateDir = "nmc-key-scenes";
        const int PlateHeightPx = 900, PlateWidthPx = 1600;
        // One asset pixel per plate pixel; a key scene wider than that is framed whole, a little smaller.
        const float PlateWorldHeightMetres = PlateHeightPx / (float)CameraFollow.AssetsPPU;
        const float FrameMarginMetres = 4f;
        const double MiddayHour = 12.0, NightHour = 23.0;
        const int MaxSettleFrames = 600, MaxFrameOnFrames = 400;
        const double FlatPlateSpread = 1.0;

        GameObject _core, _anchor;
        Camera _cam;
        RenderTexture _rt;
        bool _loaded;
        float _engineTimeScale = 1f;

        [UnityTest, Timeout(1200000)]
        public IEnumerator TheKeyScenes_AtMidday_ThePlates()
        {
            // FIRST statement, before any yield (see WharfNightStage.RequireAGraphicsDevice).
            WharfNightStage.RequireAGraphicsDevice();
            for (var e = Shoot("midday", MiddayHour); e.MoveNext();) yield return e.Current;
        }

        /// <summary>Dusk: halfway from the shared sunset to full night, when the lamps have come on and the sky still holds
        /// light.</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator TheKeyScenes_AtDusk_ThePlates()
        {
            // FIRST statement, before any yield (see WharfNightStage.RequireAGraphicsDevice).
            WharfNightStage.RequireAGraphicsDevice();
            DaylightHours sky = DaylightHours.Shared;
            double dusk = sky != null ? (sky.SunsetHour + sky.NightHour) / 2.0
                : (DaylightHours.DefaultSunsetHour + DaylightHours.DefaultNightHour) / 2.0;
            for (var e = Shoot("dusk", dusk); e.MoveNext();) yield return e.Current;
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator TheKeyScenes_AtNight_ThePlates()
        {
            // FIRST statement, before any yield (see WharfNightStage.RequireAGraphicsDevice).
            WharfNightStage.RequireAGraphicsDevice();
            for (var e = Shoot("night", NightHour); e.MoveNext();) yield return e.Current;
        }

        IEnumerator Shoot(string when, double hour)
        {
            for (var e = LoadTheCreek(); e.MoveNext();) yield return e.Current;
            double day = GameServices.Config.SecondsPerDay;
            for (var e = SeekAndSettle(day + hour / 24.0 * day); e.MoveNext();) yield return e.Current;

            _rt = new RenderTexture(PlateWidthPx, PlateHeightPx, 24, RenderTextureFormat.ARGBHalf);
            _rt.Create();
            _cam.targetTexture = _rt;
            _cam.aspect = (float)PlateWidthPx / PlateHeightPx;

            Scene scene = SceneManager.GetSceneByName(SceneName);
            List<GameObject> roots = scene.GetRootGameObjects()
                .Where(g => g.name.StartsWith(NineMileCreekKeyScenePieces.RootPrefix, System.StringComparison.Ordinal))
                .OrderBy(g => g.name, System.StringComparer.Ordinal).ToList();
            Assert.That(roots, Is.Not.Empty, "the creek holds no key-scene root (is any record turned on?).");

            var flat = new List<string>();
            var undrawn = new List<string>();
            foreach (GameObject root in roots)
            {
                Renderer[] drawing = root.GetComponentsInChildren<SpriteRenderer>(false)
                    .Where(r => r.enabled && r.sprite != null).Cast<Renderer>().ToArray();
                if (drawing.Length == 0) { undrawn.Add(root.name); continue; }
                Bounds b = drawing[0].bounds;
                foreach (Renderer r in drawing) b.Encapsulate(r.bounds);
                float height = Mathf.Max(PlateWorldHeightMetres,
                    b.size.y + 2f * FrameMarginMetres, (b.size.x + 2f * FrameMarginMetres) * PlateHeightPx / PlateWidthPx);
                for (var e = FrameOn(b.center, height); e.MoveNext();) yield return e.Current;
                byte[] px = Capture();
                string name = $"{root.name}-{when}.png";
                string path = SavePlate(name, px);
                double spread = Spread(px);
                if (spread < FlatPlateSpread) flat.Add($"{name} ({spread:0.##})");
                Debug.Log($"[{PlateDir}] {name}: {drawing.Length} sprites, drawn {b.size.x:0.##} x {b.size.y:0.##} m at " +
                          $"({b.center.x:0.##}, {b.center.y:0.##}), framed {height:0.#} m high, {hour:0.#} h; luma spread {spread:0.#}; {path}");

                // Then at one asset pixel per plate pixel, a plate per cluster: each piece not yet in a close plate
                // centres the next one, so every piece is seen at the size the game draws it.
                float halfH = PlateWorldHeightMetres / 2f - FrameMarginMetres, halfW = halfH * PlateWidthPx / PlateHeightPx;
                var unseen = drawing.OrderBy(r => r.bounds.center.x).ThenBy(r => r.bounds.center.y).ToList();
                int close = 0;
                while (unseen.Count > 0)
                {
                    Vector2 at = unseen[0].bounds.center;
                    var inFrame = unseen.Where(r => Mathf.Abs(r.bounds.center.x - at.x) <= halfW && Mathf.Abs(r.bounds.center.y - at.y) <= halfH).ToList();
                    Bounds c = inFrame[0].bounds;
                    foreach (Renderer r in inFrame) c.Encapsulate(r.bounds);
                    unseen.RemoveAll(inFrame.Contains);
                    close++;
                    for (var e = FrameOn(c.center, PlateWorldHeightMetres); e.MoveNext();) yield return e.Current;
                    byte[] cpx = Capture();
                    string cname = $"{root.name}-{when}-close-{close:00}.png";
                    string cpath = SavePlate(cname, cpx);
                    // The same frame with the root hidden: the scene as it stood before the step placed it.
                    root.SetActive(false);
                    for (int i = 0; i < 2; i++) yield return null;
                    SavePlate($"{root.name}-{when}-close-{close:00}-before.png", Capture());
                    root.SetActive(true);
                    for (int i = 0; i < 2; i++) yield return null;
                    Debug.Log($"[{PlateDir}] {cname}: {string.Join(", ", inFrame.Select(r => r.gameObject.name))} at " +
                              $"({c.center.x:0.##}, {c.center.y:0.##}); {cpath}");
                }
            }
            Assert.That(undrawn, Is.Empty, $"key-scene roots that draw nothing: {string.Join(", ", undrawn)}");
            Assert.That(flat, Is.Empty, $"plates of one flat colour (nothing rendered): {string.Join(", ", flat)}");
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

            const string cleanupName = "NmcKeyScenePlatesCleanup";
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
            LogAssert.ignoreFailingMessages = true;   // the region's known decor-import errors
            _engineTimeScale = Time.timeScale;
            Time.timeScale = 1f;
            foreach (GameRoot old in Object.FindObjectsByType<GameRoot>()) Object.Destroy(old.transform.root.gameObject);
            yield return null;
            GameServices.Clock = null;
            GameServices.Environment = null;

            yield return HiddenHarbours.Tests.Support.SceneSettle.Load(SceneName, LoadSceneMode.Single);
            for (int i = 0; i < 8; i++) yield return null;

            GameRoot[] roots = Object.FindObjectsByType<GameRoot>();
            Assert.That(roots.Length, Is.EqualTo(1), $"{roots.Length} cores in play; the creek's own dev core must be the only one.");
            _core = roots[0].transform.root.gameObject;
            Assert.That(GameServices.Clock, Is.Not.Null, "the creek's core wired no clock.");
            Assert.That(GameServices.Config, Is.Not.Null, "the creek's core published no GameConfig.");
            ShellFlow.ContinueGame();   // into the world; Continue writes nothing
            yield return null;

            _cam = Camera.main;
            Assert.That(_cam, Is.Not.Null, "no main camera in the creek's dev core.");
            Assert.That(Object.FindAnyObjectByType<CameraFollow>(), Is.Not.Null, "the creek's dev core has no CameraFollow.");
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
            if (_anchor == null) _anchor = new GameObject("NmcKeyScenePlateAnchor (test)");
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
            Assert.That(frames, Is.LessThan(MaxFrameOnFrames), $"the camera never settled over ({at.x}, {at.y}).");
            for (int i = 0; i < 6; i++) yield return null;
        }

        byte[] Capture()
        {
            _cam.Render();
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = _rt;
            var tex = new Texture2D(PlateWidthPx, PlateHeightPx, TextureFormat.RGBAFloat, false, true);
            tex.ReadPixels(new Rect(0, 0, PlateWidthPx, PlateHeightPx), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            Color[] px = tex.GetPixels();
            var bytes = new byte[px.Length * 4];
            for (int i = 0; i < px.Length; i++)
            {
                Color c = px[i];
                c.r = Mathf.Clamp01(c.r); c.g = Mathf.Clamp01(c.g); c.b = Mathf.Clamp01(c.b); c.a = 1f;
                c = c.gamma;
                bytes[i * 4 + 0] = (byte)Mathf.RoundToInt(c.r * 255f);
                bytes[i * 4 + 1] = (byte)Mathf.RoundToInt(c.g * 255f);
                bytes[i * 4 + 2] = (byte)Mathf.RoundToInt(c.b * 255f);
                bytes[i * 4 + 3] = 255;
            }
            Object.DestroyImmediate(tex);
            return bytes;
        }

        static string SavePlate(string name, byte[] rgba)
        {
            var tex = new Texture2D(PlateWidthPx, PlateHeightPx, TextureFormat.RGBA32, false);
            tex.LoadRawTextureData(rgba);
            tex.Apply();
            string dir = Path.Combine(Application.temporaryCachePath, PlateDir);
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, name);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return path;
        }

        static double Spread(byte[] rgba)
        {
            double sum = 0, sq = 0;
            int n = 0;
            for (int i = 0; i < rgba.Length; i += 4 * 37)
            {
                double y = 0.2126 * rgba[i] + 0.7152 * rgba[i + 1] + 0.0722 * rgba[i + 2];
                sum += y;
                sq += y * y;
                n++;
            }
            double mean = sum / n;
            return System.Math.Sqrt(System.Math.Max(0.0, sq / n - mean * mean));
        }
    }
}
#endif
