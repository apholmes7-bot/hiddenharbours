using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The shore of St Peters through the play camera</b>, one set of pictures a run, into <c>HH_SHORE_PLATES</c>. The
    /// same file runs on a tree without the redrawn banks, so two runs give today beside new: same place, light and tide.
    /// Where the scene does not hold the banks yet, the fixture stands them in it for the run.
    /// </summary>
    [Explicit("Owner plates: run by name on a box with a GPU.")]
    public class ShoreBanksPlatePlayTests
    {
        const string StPeters = "StPeters";
        const string CleanupSceneName = "ShoreBanksCleanup";
        const string PlateDirName = "ShoreBanksPlates";
        const string PlateEnv = "HH_SHORE_PLATES";
        int PlateWidthPx = 1920;
        int PlateHeightPx = CameraFollow.DesignScreenHeightPx;
        const float WideFactor = 2f;

        static readonly int IdVariantOn = Shader.PropertyToID("_VariantOn");

        // name, place, framing (0 on foot, 1 twice that), hour, 0 low tide 1 high tide 2 winter 3 half tide
        static readonly (string shot, Vector2 at, int wide, float hour, int day)[] Frames =
        {
            ("beach-west", new Vector2(8f, -61f), 0, 12f, 0),
            ("beach-steps", new Vector2(13f, -62.5f), 0, 12f, 0),
            ("beach-steps-high", new Vector2(13f, -62.5f), 0, 12f, 1),
            ("beach-mid", new Vector2(32f, -63f), 0, 12f, 0),
            ("beach-east", new Vector2(60f, -68f), 0, 12f, 0),
            ("beach-east-high", new Vector2(60f, -68f), 0, 12f, 1),
            ("beach-wide", new Vector2(34f, -64f), 1, 12f, 0),
            ("west-gap", new Vector2(-12f, -56f), 0, 12f, 0),
            ("west-point", new Vector2(-44f, -22f), 0, 12f, 0),
            ("marsh", new Vector2(-43f, -13f), 0, 12f, 0),
            ("west-wide", new Vector2(-40f, -18f), 1, 12f, 0),
            ("north-west", new Vector2(-37f, 37f), 0, 12f, 0),
            ("north-knoll", new Vector2(24f, 67f), 0, 12f, 0),
            ("north-point", new Vector2(80f, 67f), 0, 12f, 0),
            ("walls-72", new Vector2(72.5f, -71f), 0, 12f, 0),
            ("walls-106", new Vector2(106f, -71f), 0, 12f, 0),
            ("walls-124", new Vector2(124f, -63f), 0, 12f, 0),
            ("walls-wide", new Vector2(90f, -70f), 1, 12f, 0),
            ("beach-west-night", new Vector2(8f, -61f), 0, 20.75f, 0),
            ("head-steps", new Vector2(213.7f, 64f), 0, 12f, 0),
            ("head-steps-high", new Vector2(213.7f, 64f), 0, 12f, 1),
            ("beach-steps-snow", new Vector2(13f, -62.5f), 0, 12f, 2),
            ("walls-72-snow", new Vector2(72.5f, -71f), 0, 12f, 2),
            ("brook-mouth", new Vector2(163f, -49f), 0, 12f, 0),
            ("brook-mouth-high", new Vector2(163f, -49f), 0, 12f, 1),
            ("brook-mouth-mid", new Vector2(163f, -49f), 0, 12f, 3),
            ("brook-mouth-eve", new Vector2(163f, -49f), 0, 19.5f, 0),
            ("brook-mouth-mid-eve", new Vector2(163f, -49f), 0, 19.5f, 3),
            ("brook-mouth-high-eve", new Vector2(163f, -49f), 0, 19.5f, 1),
            ("brook-mouth-night", new Vector2(163f, -49f), 0, 21.5f, 1),
            ("brook-mouth-late", new Vector2(163f, -49f), 0, 23f, 1),
            ("west-point-high", new Vector2(-44f, -22f), 0, 12f, 1),
            ("beach-end-high", new Vector2(62f, -71f), 0, 12f, 1),
            ("cove", new Vector2(188f, 0f), 0, 12f, 0),
            ("neck", new Vector2(170f, 45f), 0, 12f, 0),
            ("neck-east", new Vector2(182f, 37f), 0, 12f, 0),
            ("head-beach", new Vector2(190f, 33f), 0, 12f, 0),
            ("head-beach-high", new Vector2(190f, 33f), 0, 12f, 1),
            ("head-top", new Vector2(203f, 46f), 0, 12f, 0),
            ("head-east", new Vector2(214f, 56f), 0, 12f, 0),
            ("head-wide", new Vector2(196f, 46f), 1, 12f, 0),
            ("head-wide-night", new Vector2(196f, 46f), 1, 20.75f, 0),
            ("head-back", new Vector2(200f, 66f), 0, 12f, 0),
            ("north-brook", new Vector2(105f, 60f), 0, 12f, 0),
        };

        readonly HashSet<GameObject> _residentBefore = new HashSet<GameObject>();
        readonly List<Object> _spawned = new List<Object>();
        readonly List<MeshRenderer> _mixed = new List<MeshRenderer>();
        bool _loadedAny, _introOnEntry, _followCaptured;
        CameraFollow _follow;
        Camera _cam;
        Transform _followTargetOnEntry;
        float _followSmoothOnEntry;
        GameObject _anchor;
        RenderTexture _rt;
        string _region = StPeters;
        MaterialPropertyBlock _mpb;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _residentBefore.Clear();
            foreach (GameObject go in PersistentRoots()) _residentBefore.Add(go);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            Time.timeScale = 1f;
            if (_follow != null && _followCaptured) { _follow.Target = _followTargetOnEntry; _follow.Smooth = _followSmoothOnEntry; }
            if (_cam != null) _cam.targetTexture = null;
            if (_rt != null) { _rt.Release(); Object.DestroyImmediate(_rt); _rt = null; }
            foreach (Object o in _spawned) if (o != null) Object.Destroy(o);
            _spawned.Clear(); _mixed.Clear();
            _follow = null; _cam = null; _anchor = null; _followCaptured = false;
            if (!_loadedAny) yield break;

            ShellFlow.Reset();
            InteractionGate.Reset();
            if (GameServices.Clock != null) GameServices.Clock.TimeScale = 1f;
            GameServices.OpeningCinematicRunning = _introOnEntry;
            GameServices.PendingArrivalKey = null;
            Scene clean = SceneManager.GetSceneByName(CleanupSceneName);
            if (!clean.IsValid() || !clean.isLoaded) clean = SceneManager.CreateScene(CleanupSceneName);
            if (clean.IsValid()) SceneManager.SetActiveScene(clean);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s.IsValid() && s != clean && s.name == _region)
                    yield return HiddenHarbours.Tests.Support.SceneSettle.Unload(s);
            }
            foreach (GameObject go in PersistentRoots())
                if (go != null && !_residentBefore.Contains(go)) Object.DestroyImmediate(go);
            GameServices.Reset();
            ShellFlow.Reset();
            InteractionGate.Reset();
            _loadedAny = false;
            yield return null;
        }

        // The nine shore grounds are drawn once for every region: where else they lie, by the regions' own splat maps.
        static readonly (string region, string shot, Vector2 at, bool winter)[] Elsewhere =
        {
            ("NineMileCreek", "nmc-cliff", new Vector2(38f, -55f), false),
            ("NineMileCreek", "nmc-cliff-winter", new Vector2(38f, -55f), true),
            ("NineMileCreek", "nmc-shore", new Vector2(44.5f, 111f), false),
            ("RicePoint", "rice-rockweed", new Vector2(-25.5f, -29.5f), false),
            ("Cumberland", "cumberland-reef", new Vector2(338f, 133f), false),
            ("NineMileCreek", "nmc-ledge", new Vector2(40f, -23.2f), false),
            ("NineMileCreek", "nmc-rockweed", new Vector2(49.5f, -64.2f), false),
            ("NineMileCreek", "nmc-talus", new Vector2(-48f, 71.2f), false),
            ("FinnigansLanding", "finnigan-eelgrass", new Vector2(430f, 86.8f), false),
        };

        [UnityTest, Timeout(1800000)]
        public IEnumerator TheSharedGrounds([Values("NineMileCreek", "RicePoint", "Cumberland", "FinnigansLanding")] string region)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("SKIPPED, NOT VERIFIED: no graphics device, so nothing rendered.");
            PlateHeightPx = 1080;
            _introOnEntry = GameServices.OpeningCinematicRunning;
            LogAssert.ignoreFailingMessages = true;
            _loadedAny = true;
            _region = region;
            yield return HiddenHarbours.Tests.Support.SceneSettle.Load(region, LoadSceneMode.Single);
            for (int f = 0; f < 1800 && FindPersistentFollow() == null; f++) yield return null;
            Assert.IsNotNull(FindPersistentFollow(), "no play camera to shoot through in " + region + ", scenes " +
                string.Join(", ", Enumerable.Range(0, SceneManager.sceneCount).Select(k => SceneManager.GetSceneAt(k).name)) + ", cameras " +
                string.Join(", ", Object.FindObjectsByType<CameraFollow>().Select(k => k.name)));
            var env = GameServices.Environment;
            GameConfig cfg = GameServices.Config;
            int low = Enumerable.Range(1, GameServices.DaysPerSeason - 1).OrderBy(d => env.WaterLevelAt((d + .5) * cfg.SecondsPerDay)).First();
            foreach (var f in Elsewhere)
            {
                if (f.region != region) continue;
                yield return PinTheHour(12f, f.winter ? 3 * GameServices.DaysPerSeason + 13 - cfg.StartDayOfYear : low);
                FoliageSnowBridge.PublishFromClock();
                yield return FrameOn(f.at, false);
                for (int i = 0; i < 3; i++) yield return null;
                SavePlate(f.shot + ".png", Capture());
            }
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator TheShore()
        {
            PlateHeightPx = 1080;
            yield return LoadCoast();
            string stood = StandTheBanks();
            for (int i = 0; i < 6; i++) yield return null;
            var env = GameServices.Environment;
            GameConfig cfg = GameServices.Config;
            int[] days = Enumerable.Range(1, GameServices.DaysPerSeason - 1).OrderBy(d => env.WaterLevelAt((d + .5) * cfg.SecondsPerDay)).ToArray();
            var log = new StringBuilder(stood + "\n");
            string only = System.Environment.GetEnvironmentVariable("HH_SHORE_ONLY");
            // Further places to look at, by hand: name:x:y:tide (0 low, 1 high, 2 snow, 3 middle):hour, divided by a bar.
            string more = System.Environment.GetEnvironmentVariable("HH_SHORE_MORE") ?? "";
            float N(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
            var also = more.Split('|').Select(m => m.Split(':')).Where(m => m.Length == 5)
                .Select(m => (shot: m[0], at: new Vector2(N(m[1]), N(m[2])), wide: 0, hour: N(m[4]), day: (int)N(m[3]))).ToArray();
            foreach (var f in Frames.Concat(also))
            {
                if (!string.IsNullOrEmpty(only) && !only.Split(',').Contains(f.shot) && !also.Contains(f)) continue;
                double Off(int d) => env.WaterLevelAt((d + f.hour / 24.0) * cfg.SecondsPerDay);
                if (f.hour != 12f && f.day != 2) days = days.OrderBy(Off).ToArray(); else days = days.OrderBy(d => env.WaterLevelAt((d + .5) * cfg.SecondsPerDay)).ToArray();
                int day = f.day == 3 ? days.OrderBy(d => Mathf.Abs((float)Off(d))).First() : f.day == 0 ? days.First() : f.day == 1 ? days.Last() : 3 * GameServices.DaysPerSeason + 13 - cfg.StartDayOfYear;
                yield return PinTheHour(f.hour, day);
                FoliageSnowBridge.PublishFromClock();
                yield return FrameOn(f.at, f.wide > 0);
                for (int i = 0; i < 3; i++) yield return null;
                SavePlate(f.shot + ".png", Capture());
                log.AppendLine($"{f.shot} day {day} hour {f.hour} camera {_cam.transform.position} height {_cam.orthographicSize * 2} tide {env.WaterLevelAt(GameServices.Clock.TotalSeconds):0.00} snow {FoliageSnowBridge.Published}");
                File.WriteAllText(Path.Combine(PlateDir(), "plates.txt"), log.ToString());
            }
        }

        /// <summary>The banks by name, so this file also compiles on a tree that has none.</summary>
        string StandTheBanks()
        {
            Type type = typeof(CliffWallSurface).Assembly.GetType("HiddenHarbours.Art.ShoreBanksSurface");
            if (type == null) return "no banks in this tree";
            if (Object.FindObjectsByType(type).Length > 0) return "banks: the scene's own";
#if UNITY_EDITOR
            var def = UnityEditor.AssetDatabase.LoadMainAssetAtPath("Assets/_Project/Data/Terrain/StPetersRocks/ShoreBanks_StPeters.asset");
            var go = new GameObject("StPetersShoreBanks");
            SceneManager.MoveGameObjectToScene(go, SceneManager.GetSceneByName(StPeters));
            Component c = go.AddComponent(type);
            type.GetMethod("Configure").Invoke(c, new object[] { def });
            return $"banks: stood for this run, {type.GetProperty("PieceCount").GetValue(c)} pieces, {type.GetProperty("LipCount").GetValue(c)} lips, {type.GetProperty("BlockerCount").GetValue(c)} blockers";
#else
            return "banks: none";
#endif
        }

        IEnumerator LoadCoast()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("SKIPPED, NOT VERIFIED: no graphics device, so nothing rendered.");

            _introOnEntry = GameServices.OpeningCinematicRunning;
            GameConfig configBefore = GameServices.Config;
            IGameClock clockBefore = GameServices.Clock;
            IEnvironmentService envBefore = GameServices.Environment;
            LogAssert.ignoreFailingMessages = true;
            _loadedAny = true;
            yield return HiddenHarbours.Tests.Support.SceneSettle.Load(StPeters, LoadSceneMode.Single);
            for (int i = 0; i < 8; i++) yield return null;
            if (GameServices.Config == null && configBefore != null) GameServices.Config = configBefore;
            if (GameServices.Clock == null && clockBefore != null) GameServices.Clock = clockBefore;
            if (GameServices.Environment == null && envBefore != null) GameServices.Environment = envBefore;
            for (int f = 0; f < 240 && FindPersistentFollow() == null; f++) yield return null;
            Assert.IsNotNull(FindPersistentFollow(), "no play camera to shoot through");

            CliffWallSurface[] walls = Object.FindObjectsByType<CliffWallSurface>();
            Assert.IsNotEmpty(walls, "St Peters has no cliff walls");
            int withMix = walls.Count(w => w.FaceMix != null);
            Assert.Greater(withMix, 0, "no St Peters wall was built with the cliff mix");
            _mpb = new MaterialPropertyBlock();
            foreach (CliffWallSurface w in walls)
                foreach (MeshRenderer r in w.GetComponentsInChildren<MeshRenderer>(true))
                {
                    r.GetPropertyBlock(_mpb);
                    if (_mpb.GetFloat(IdVariantOn) > 0.5f) _mixed.Add(r);
                }
            Assert.IsNotEmpty(_mixed, "no cliff band carries the mix's palette");

        }

        IEnumerator PinTheHour(float hours, int date = 1)
        {
            IGameClock clock = GameServices.Clock;
            GameConfig config = GameServices.Config;
            Assert.IsNotNull(clock, "no clock"); Assert.IsNotNull(config, "no GameConfig");
            double t = (date + hours / 24.0) * config.SecondsPerDay;
            Time.timeScale = 1f;
            clock.SeekTo(t);
            clock.TimeScale = 0f;
            Color tint = Shader.GetGlobalColor("_DayNightTint");
            float waited = 0f; int still = 0, frames = 0;
            while (frames < 900)
            {
                yield return null; frames++; waited += Time.deltaTime;
                Color now = Shader.GetGlobalColor("_DayNightTint");
                float move = Mathf.Abs(now.r - tint.r) + Mathf.Abs(now.g - tint.g) + Mathf.Abs(now.b - tint.b);
                still = move < 1e-4f ? still + 1 : 0; tint = now;
                if (waited >= 1f && still >= 4) break;
            }
        }

        IEnumerator FrameOn(Vector2 at, bool wide, bool survey = false)
        {
            if (_follow == null)
            {
                _follow = FindPersistentFollow();
                _cam = _follow.GetComponent<Camera>();
                _followTargetOnEntry = _follow.Target; _followSmoothOnEntry = _follow.Smooth; _followCaptured = true;
            }
            Time.timeScale = 0f;
            if (_anchor == null) { _anchor = new GameObject("CliffFaceMixPlateAnchor"); _spawned.Add(_anchor); }
            _follow.Target = _anchor.transform;
            _follow.Smooth = 1000f;
            if (_rt == null) { _rt = new RenderTexture(PlateWidthPx, PlateHeightPx, 24, RenderTextureFormat.ARGBHalf); _rt.Create(); }
            _cam.targetTexture = _rt;
            float height = survey && wide ? _follow.WorldHeightFor(CameraFraming.Boat) :
                _follow.WorldHeightFor(CameraFraming.OnFoot) * (wide ? WideFactor : 1f);
            _follow.SetFraming(height, 0f);
            if (GameServices.PixelGridSnap) at = PixelGrid.Snap(at, _follow.WorldUnitsPerRenderedPixel);
            _anchor.transform.position = new Vector3(at.x, at.y, 0f);
            _cam.transform.position = new Vector3(at.x, at.y, _cam.transform.position.z);
            for (int i = 0; i < 3; i++) yield return null;
            Time.timeScale = 1f;
            float start = Time.time;
            while (Time.time - start < 1.5f || (Vector2.Distance(_cam.transform.position, at) > 0.01f && Time.time - start < 6f))
                yield return null;
            Time.timeScale = 0f;
            for (int i = 0; i < 3; i++) yield return null;
        }

        CameraFollow FindPersistentFollow()
        {
            foreach (CameraFollow f in Object.FindObjectsByType<CameraFollow>())
                if (f != null && MoodGradeDirector.IsPersistentCamera(f.GetComponent<Camera>())) return f;
            // A region opened by itself can stand on its own camera instead: the same follow, the same zoom.
            return _region == StPeters ? null : Object.FindAnyObjectByType<CameraFollow>();
        }

        byte[] Capture()
        {
            _cam.Render();
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = _rt;
            var tex = new Texture2D(PlateWidthPx, PlateHeightPx, TextureFormat.RGBAFloat, false, true);
            tex.ReadPixels(new Rect(0, 0, PlateWidthPx, PlateHeightPx), 0, 0);
            tex.Apply(false, false);
            RenderTexture.active = prev;
            Color[] px = tex.GetPixels();
            var bytes = new byte[px.Length * 4];
            for (int i = 0; i < px.Length; i++)
            {
                Color c = new Color(Mathf.Clamp01(px[i].r), Mathf.Clamp01(px[i].g), Mathf.Clamp01(px[i].b), 1f).gamma;
                bytes[i * 4] = (byte)Mathf.RoundToInt(c.r * 255f);
                bytes[i * 4 + 1] = (byte)Mathf.RoundToInt(c.g * 255f);
                bytes[i * 4 + 2] = (byte)Mathf.RoundToInt(c.b * 255f);
                bytes[i * 4 + 3] = 255;
            }
            Object.DestroyImmediate(tex);
            return bytes;
        }

        static string PlateDir()
        {
            string env = System.Environment.GetEnvironmentVariable(PlateEnv);
            string dir = string.IsNullOrEmpty(env) ? Path.Combine(Application.temporaryCachePath, PlateDirName) : env;
            Directory.CreateDirectory(dir);
            return dir;
        }

        void SavePlate(string name, byte[] rgbaBottomLeft)
        {
            var tex = new Texture2D(PlateWidthPx, PlateHeightPx, TextureFormat.RGBA32, false);
            tex.LoadRawTextureData(rgbaBottomLeft);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(PlateDir(), name), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        static List<GameObject> PersistentRoots()
        {
            var probe = new GameObject("__ddolProbe");
            Object.DontDestroyOnLoad(probe);
            Scene s = probe.scene;
            Object.DestroyImmediate(probe);
            return s.IsValid() ? s.GetRootGameObjects().ToList() : new List<GameObject>();
        }
    }
}
