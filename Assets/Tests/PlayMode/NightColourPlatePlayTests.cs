#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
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
    /// <para><b>The night colour plates: before and after.</b> Loads the creek with NO lamp palette, seeks night,
    /// frames on the wharf's lamps and the campground with the game's own camera and takes a plate; then puts the
    /// shipped palette in force, re-stamps every lamp, hangs the demonstration lit sign in frame and takes the same
    /// plate. Each pair is written at 1x and as a 4x nearest-neighbour crop of the frame's centre.</para>
    /// <para>Runs only with <c>-nightColourPlates &lt;dir&gt;</c>; skipped otherwise. Needs a GPU (CI has none).</para>
    /// </summary>
    public class NightColourPlatePlayTests
    {
        const string SceneName = "NineMileCreek";
        const string Arg = "-nightColourPlates";
        const string DemoSignPath = "Assets/Tests/Support/Art/LitSign_test_neon_demo.asset";
        const int PlateHeightPx = 900, PlateWidthPx = 1600, CropPx = 200, CropScale = 4;
        const float PlateWorldHeightMetres = PlateHeightPx / (float)CameraFollow.AssetsPPU;
        const double NightHour = 23.0, DayHour = 13.0;
        const int MaxSettleFrames = 600, MaxFrameOnFrames = 400;
        static readonly string[] Targets = { "NmcWharfLamps", "NmcKeyScene_nmc_campground" };

        GameObject _core, _anchor, _sign, _kindsRow;
        Vector2? _campground, _wharf;
        Camera _cam;
        RenderTexture _rt;
        bool _loaded;
        float _engineTimeScale = 1f;
        string _dir;
        readonly Dictionary<SceneLight, Color> _authored = new Dictionary<SceneLight, Color>();

        static string ArgValue(string name)
        {
            string[] a = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return null;
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator TheCreekAtNight_BeforeAndAfterTheLampPalette()
        {
            WharfNightStage.RequireAGraphicsDevice();
            _dir = ArgValue(Arg);
            if (string.IsNullOrEmpty(_dir)) Assert.Ignore("run with " + Arg + " <dir>");
            Directory.CreateDirectory(_dir);

            LampPalette.Current = LampPalette.Empty();
            for (var e = LoadTheCreek(); e.MoveNext();) yield return e.Current;
            _rt = new RenderTexture(PlateWidthPx, PlateHeightPx, 24, RenderTextureFormat.ARGBHalf);
            _rt.Create();
            foreach (SceneLight l in Object.FindObjectsByType<SceneLight>(FindObjectsInactive.Include)) _authored[l] = l.Color;

            double day = GameServices.Config.SecondsPerDay;
            _cam.targetTexture = null;
            for (var e = SeekAndSettle(day + NightHour / 24.0 * day); e.MoveNext();) yield return e.Current;
            _cam.targetTexture = _rt;
            _cam.aspect = (float)PlateWidthPx / PlateHeightPx;

            var log = new System.Text.StringBuilder();
            var signDef = AssetDatabase.LoadAssetAtPath<LitSignDef>(DemoSignPath);
            foreach (string target in Targets)
            {
                if (!TryFrame(target, out Vector2 at)) { log.AppendLine(target + ": not found"); continue; }
                if (target == "NmcKeyScene_nmc_campground") _campground = at;
                if (target == "NmcWharfLamps") _wharf = at;
                for (var e = FrameOn(at); e.MoveNext();) yield return e.Current;
                string label = target.Replace("NmcKeyScene_nmc_", "");

                // BEFORE: no palette, the sign a plain board.
                SetPalette(LampPalette.Empty());
                PlaceSign(at, signDef, lit: false);
                LampPoolSystem.Instance?.PublishFrame(_cam, true);
                yield return null;
                Save(label + "-before");

                // AFTER: the shipped palette, every lamp re-stamped, the sign lit.
                LampPalette.Current = null;
                SetPalette(LampPalette.Current);
                PlaceSign(at, signDef, lit: true);
                // The sign's and the string's pools are new lamps: choose the pools again (the engine is paused, so
                // the system's own reselect would never run).
                LampPoolSystem.Instance?.PublishFrame(_cam, true);
                yield return null;
                Save(label + "-after");
                foreach (SceneLight l in _authored.Keys.Where(l => l != null && l.Color != _authored[l]))
                    log.AppendLine($"{target}: {(l.transform.parent != null ? l.transform.parent.name : "-")}/{l.name} " +
                                   $"{_authored[l]} -> {l.Color}");
            }
            // The five lamp kinds side by side: the same fitting, the same reach, on the same grass, only the kind
            // differs. South-east of the campground's framed lamp, on open ground.
            if (_campground.HasValue)
            {
                if (_sign != null) { Object.DestroyImmediate(_sign); _sign = null; }
                Vector2 row = _campground.Value + KindsRowOffset;
                for (var e = FrameOn(row); e.MoveNext();) yield return e.Current;
                LampPalette.Current = null;
                SetPalette(LampPalette.Current);
                if (PlaceKindsRow(row, log))
                {
                    LampPoolSystem.Instance?.PublishFrame(_cam, true);
                    for (int i = 0; i < 3; i++) yield return null;
                    Save("lamp-kinds-side-by-side");
                }
            }
            // The string of bulbs BY DAY, beside the wharf's framed lamp: its wire sorts with the world's decor, not
            // over it, and the bulbs and pools are off.
            if (_wharf.HasValue)
            {
                if (_kindsRow != null) { Object.DestroyImmediate(_kindsRow); _kindsRow = null; }
                _cam.targetTexture = null;
                for (var e = SeekAndSettle(2.0 * day + DayHour / 24.0 * day); e.MoveNext();) yield return e.Current;
                _cam.targetTexture = _rt;
                _cam.aspect = (float)PlateWidthPx / PlateHeightPx;
                for (var e = FrameOn(_wharf.Value); e.MoveNext();) yield return e.Current;
                PlaceSign(_wharf.Value, signDef, lit: true);
                for (int i = 0; i < 3; i++) yield return null;
                var strand = _sign.GetComponentInChildren<StringLights>();
                SpriteRenderer wire = strand != null ? strand.WireRenderer : null;
                log.AppendLine($"string by day: wire order {(wire != null ? wire.sortingOrder : 0)}, night order {strand?.WireInNightOrder}, bulbs lit {strand?.IsLit}");
                Save("string-lights-by-day");
            }
            File.WriteAllText(Path.Combine(_dir, "plates.txt"), log.ToString());
        }

        static readonly Vector2 KindsRowOffset = new Vector2(6.6f, -10f);
        const float KindsSpacingMetres = 2.5f, KindsReachMetres = 1.4f;
        static readonly LampType[] KindsInRow =
            { LampType.HighPressureSodium, LampType.Incandescent, LampType.Fluorescent, LampType.Led, LampType.MetalHalide };

        /// <summary>Five copies of the comfort station's own lamp in a row, one per kind (warm to cool, left to right).</summary>
        bool PlaceKindsRow(Vector2 centre, System.Text.StringBuilder log)
        {
            SceneLight source = _authored.Keys.FirstOrDefault(l => l != null && l.name == "lamp_0" && l.transform.parent != null
                && l.transform.parent.name == "structure.nmc_camp_comfort_a");
            if (source == null) { log.AppendLine("kinds row: no comfort station lamp to copy"); return false; }
            var sourcePre = source.GetComponent<PreconfiguredLight>();
            _kindsRow = new GameObject("night colour lamp kinds (test)");
            for (int i = 0; i < KindsInRow.Length; i++)
            {
                var go = new GameObject("kind_" + KindsInRow[i]);
                go.transform.SetParent(_kindsRow.transform, false);
                go.transform.position = new Vector3(centre.x + (i - 2) * KindsSpacingMetres, centre.y, 0f);
                var light = go.AddComponent<SceneLight>();
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(source), light);
                if (sourcePre != null)
                {
                    var pre = go.AddComponent<PreconfiguredLight>();
                    JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(sourcePre), pre);
                    pre.ReachOverrideMetres = KindsReachMetres;
                    pre.LampType = KindsInRow[i];
                }
                else { light.ReachMetres = KindsReachMetres; LampPalette.Current.ApplyTo(light, KindsInRow[i]); }
                log.AppendLine($"kinds row: {KindsInRow[i]} {light.Color} drawn {light.DrawnColour}");
            }
            return true;
        }

        /// <summary>Put <paramref name="palette"/> in force and re-stamp every lamp from its authored colour.</summary>
        void SetPalette(LampPalette palette)
        {
            LampPalette.Current = palette;
            foreach (var kv in _authored)
            {
                if (kv.Key == null) continue;
                kv.Key.Color = kv.Value;
                var pre = kv.Key.GetComponent<PreconfiguredLight>();
                if (pre != null) pre.LampType = pre.LampType;   // re-stamps the preset, then the palette
                else palette.ApplyTo(kv.Key, LampType.Unset);
                // The head (glass and bloom) shows the colour now: the engine is paused for the plate, so the
                // lamp's own throttled tick would never run.
                kv.Key.PushLookNow();
            }
            LampPoolSystem.Instance?.PublishFrame(_cam, true);
        }

        /// <summary>The demonstration sign, hung a little above the framed lamp, plain or lit.</summary>
        void PlaceSign(Vector2 at, LitSignDef def, bool lit)
        {
            if (_sign != null) Object.DestroyImmediate(_sign);
            _sign = new GameObject("night colour demo sign (test)");
            _sign.transform.position = new Vector3(at.x - 2.5f, at.y + 1.5f, 0f);
            var sr = _sign.AddComponent<SpriteRenderer>();
            sr.sprite = def.DaySprite;
            // The material the scene's own props draw with (a wharf lantern post's), so night treats the board as it
            // treats them.
            SpriteRenderer prop = Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude)
                .FirstOrDefault(r => r.name.StartsWith("lanternPost_") && r.sharedMaterial != null);
            if (prop != null) sr.sharedMaterial = prop.sharedMaterial;
            // In the world's own decor band, so the night darkens the board as it darkens everything round it.
            sr.sortingOrder = YSortSprite.OrderFor(_sign.transform.position.y, SortingBands.DecorBase, SortingBands.OrdersPerMetre,
                SortingBands.DecorFloor, SortingBands.DecorCeiling);
            if (!lit) return;
            _sign.AddComponent<LitSign>().Bind(def);
            // A string of coloured bulbs beside it, from the sidecar's own example shape.
            var strand = new GameObject("night colour demo string lights (test)");
            strand.transform.SetParent(_sign.transform, false);
            strand.transform.localPosition = new Vector3(2.5f, -2.5f, 0f);
            var lights = ScriptableObject.CreateInstance<StringLightsDef>();
            lights.Fill(new LitSignSidecar.StringOfLights
            {
                id = "lights.plate_demo", fromM = new[] { 0f, 0f, 2.4f }, toM = new[] { 6f, 0f, 2.4f }, sagM = 0.3f, bulbs = 12,
                colours = new[] { "#ff4040", "#40ff60", "#4080ff", "#ffd040" },
            });
            lights.BulbMaterial = def.GlowMaterial;
            strand.AddComponent<StringLights>().Bind(lights);
        }

        bool TryFrame(string target, out Vector2 at)
        {
            at = default;
            Scene scene = SceneManager.GetSceneByName(SceneName);
            GameObject root = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true))
                .Select(x => x.gameObject).FirstOrDefault(g => g.name == target);
            if (root == null) return false;
            List<SceneLight> lamps = root.GetComponentsInChildren<SceneLight>(true).Where(l => !l.name.StartsWith("windowGlow_")).ToList();
            if (lamps.Count == 0) return false;
            float half = PlateWorldHeightMetres * 0.5f;
            SceneLight best = lamps.OrderByDescending(l => lamps.Count(o =>
                Mathf.Abs(o.WorldOrigin.x - l.WorldOrigin.x) < half && Mathf.Abs(o.WorldOrigin.y - l.WorldOrigin.y) < half * 0.6f))
                .ThenBy(l => l.name, System.StringComparer.Ordinal).First();
            at = best.WorldOrigin;
            return true;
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
            var c32 = new Color32[px.Length];
            for (int i = 0; i < px.Length; i++)
            {
                Color c = px[i];
                c.r = Mathf.Clamp01(c.r); c.g = Mathf.Clamp01(c.g); c.b = Mathf.Clamp01(c.b); c.a = 1f;
                c32[i] = c.gamma;
            }
            var full = new Texture2D(PlateWidthPx, PlateHeightPx, TextureFormat.RGBA32, false);
            full.SetPixels32(c32);
            full.Apply();
            File.WriteAllBytes(Path.Combine(_dir, name + "-1x.png"), full.EncodeToPNG());
            // 4x nearest-neighbour crop of the centre, where the framed lamp and the sign stand.
            int x0 = PlateWidthPx / 2 - CropPx, y0 = PlateHeightPx / 2 - CropPx / 2;
            int w = CropPx * 2, h = CropPx;
            var crop = new Texture2D(w * CropScale, h * CropScale, TextureFormat.RGBA32, false);
            var cc = new Color32[w * CropScale * h * CropScale];
            for (int y = 0; y < h * CropScale; y++)
                for (int x = 0; x < w * CropScale; x++)
                    cc[y * w * CropScale + x] = c32[(y0 + y / CropScale) * PlateWidthPx + x0 + x / CropScale];
            crop.SetPixels32(cc);
            crop.Apply();
            File.WriteAllBytes(Path.Combine(_dir, name + "-4x.png"), crop.EncodeToPNG());
            Object.DestroyImmediate(full);
            Object.DestroyImmediate(crop);
        }

        [UnityTearDown]
        public IEnumerator TearDownTheCreek()
        {
            LampPalette.Current = null;
            if (!_loaded) yield break;
            _loaded = false;
            Time.timeScale = _engineTimeScale > 0f ? _engineTimeScale : 1f;
            if (_cam != null) { _cam.targetTexture = null; _cam.ResetAspect(); }
            if (_rt != null) { _rt.Release(); Object.DestroyImmediate(_rt); _rt = null; }
            if (_sign != null) Object.Destroy(_sign);
            if (_kindsRow != null) Object.Destroy(_kindsRow);
            if (_anchor != null) Object.Destroy(_anchor);
            if (_core != null) Object.Destroy(_core);
            yield return null;
            GameServices.Clock = null;
            GameServices.Environment = null;
            const string cleanupName = "NightColourPlatesCleanup";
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

        IEnumerator FrameOn(Vector2 at)
        {
            var follow = Object.FindAnyObjectByType<CameraFollow>();
            if (_anchor == null) _anchor = new GameObject("NightColourPlatesAnchor (test)");
            _anchor.transform.position = new Vector3(at.x, at.y, 0f);
            follow.Target = _anchor.transform;
            follow.Smooth = 1000f;
            _cam.transform.position = new Vector3(at.x, at.y, _cam.transform.position.z);
            follow.SetFraming(PlateWorldHeightMetres, 0f);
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
