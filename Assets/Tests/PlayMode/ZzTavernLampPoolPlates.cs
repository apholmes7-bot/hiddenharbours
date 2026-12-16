using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The tavern's post lantern by the step, in play.</b> An evidence run only, by name, into the folder named by
    /// <c>HH_MEDIA_DIR</c> (<c>HH_TL_TAG</c> names the files, before or after); ignored everywhere else (CI has no
    /// graphics device). The tavern front at the game lens at 20:00, 21:00, 22:30 and after closing, each taken after
    /// the tavern lamps' own real-second clock check has run (240 frames); the player standing on the step and
    /// stepping past under the lantern at 22:30; and the cost at 22:30: the lights and pools live, and the frame and
    /// render times. The save is never written (a no-op save stands in) and the real save's redirect is asserted first.
    /// </summary>
    public class ZzTavernLampPoolPlates
    {
        const string Scene = "StPeters";
        const string PlateDir = "zz-tavern-lamp-pool";
        const string DirEnv = "HH_MEDIA_DIR";
        const string TagEnv = "HH_TL_TAG";
        const int Fps = 60;
        const int W = 1920, H = 1080;
        const int Timeout = 3_600_000;
        const int StudyDay = 1101;
        /// <summary>The game lens: 1080 px at 3 px per art pixel and 32 art pixels a metre.</summary>
        const float GameLens = 1080f / (3f * 32f);
        static readonly Vector2 FrontCam = new Vector2(-7.25f, 7f);
        static readonly float[] Hours = { 20f, 21f, 22.5f, 24.5f };

        sealed class PlateSave : ISaveService
        {
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => key == ArrivalOpening.ArrivedFlagKey;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        WharfNightStage _stage;
        bool _loadedAny, _introOnEntry;
        ISaveService _saveBefore;
        bool _saveSwapped;
        HiddenHarbours.Environment.EnvironmentService _env;
        IGameClock _clock;
        PlayerWalkController _player;
        Rigidbody2D _playerBody;
        CameraFollow _follow;
        RenderTexture _rt;
        Texture2D _read, _out;
        Color32[] _pixels;
        string _dir, _tag;
        readonly StringBuilder _log = new StringBuilder();
        double _spd;
        GameObject _anchor;
        bool _hidePlayer;
        readonly List<Behaviour> _playerShadows = new List<Behaviour>();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            Time.timeScale = 1f;
            Time.captureFramerate = 0;
            ShowThePlayer();
            if (_env != null) { _env.DevForceSeaState = false; _env = null; }
            if (_saveSwapped) { GameServices.Save = _saveBefore; _saveSwapped = false; }
            if (_read != null) Object.DestroyImmediate(_read);
            if (_out != null) Object.DestroyImmediate(_out);
            _read = null; _out = null; _pixels = null;
            if (_rt != null)
            {
                if (_stage?.Camera != null && _stage.Camera.targetTexture == _rt) _stage.Camera.targetTexture = null;
                _rt.Release();
                Object.DestroyImmediate(_rt);
                _rt = null;
            }
            _player = null; _playerBody = null; _clock = null; _follow = null; _anchor = null;
            if (_stage != null) { yield return _stage.TearDown(); _stage = null; }
            if (!_loadedAny) yield break;
            GameServices.Reset();
            GameServices.OpeningCinematicRunning = _introOnEntry;
            ShellFlow.Reset();
            InteractionGate.Reset();
            _loadedAny = false;
            yield return null;
        }

        [UnityTest, Timeout(Timeout), Explicit("evidence run; by name only")]
        public IEnumerator Zz_TavernLampPool_FrontStepsAndCost()
        {
            yield return Begin();
            Vector2 site = StPetersTavern.Site;
            Vector2 lantern = site + StPetersTavern.PostLanternOffset;
            Vector2 step = site + StPetersTavern.DooryardOffset + new Vector2(0f, 0.35f);
            Note($"lantern foot {Pt(lantern)}; step {Pt(step)}");

            foreach (float h in Hours)
            {
                yield return Frame(FrontCam, h, new Vector2(60f, 30f), true);
                yield return Settle();
                SaveFrame(Path.Combine(_dir, $"front_{Tag(h)}_{_tag}.png"));
                Note($"front {Tag(h)}: {LampState(lantern)}");
            }

            // The player on the step, then stepping past under the lantern, at 22:30.
            yield return Frame(FrontCam, 22.5f, step, false);
            yield return Settle(step);
            SaveFrame(Path.Combine(_dir, $"step-player_2230_{_tag}.png"));
            Note($"player on the step at {Pt(_player.transform.position)}: {LampState(lantern)}");
            Vector2[] past =
            {
                lantern + new Vector2(-2.4f, -0.55f), lantern + new Vector2(-0.9f, -0.55f),
                lantern + new Vector2(0.4f, -0.55f), lantern + new Vector2(1.9f, -0.55f),
            };
            for (int i = 0; i < past.Length; i++)
            {
                PutThePlayerAt(past[i]);
                for (int f = 0; f < 12; f++) { PutThePlayerAt(past[i]); yield return null; }
                SaveFrame(Path.Combine(_dir, $"walk-under-{i}_2230_{_tag}.png"));
                Note($"walk {i} player at {Pt(_player.transform.position)}");
            }

            // The cost at 22:30 on the front: lights and pools live, frame and render times.
            yield return Frame(FrontCam, 22.5f, new Vector2(60f, 30f), true);
            yield return Settle();
            Note($"cost frame: {LampState(lantern)}");
            yield return Cost();
            Flush();
        }

        /// <summary>For choosing the reach: the front at 22:30 with the post lantern's reach tried at a few lengths (set on
        /// the live light only; the data is not touched), and two of the island's working lamps at the same hour and lens
        /// (a lantern post on the green and a doorstep lantern), to set the tavern's lantern beside them.</summary>
        [UnityTest, Timeout(Timeout), Explicit("evidence run; by name only")]
        public IEnumerator Zz_TavernLampPool_ReachTrialsAndIslandLamps()
        {
            yield return Begin();
            const string LanternName = "light.st_peters.tavern_post_lantern";
            GameObject lantern = null;
            foreach (PreconfiguredLight p in Object.FindObjectsByType<PreconfiguredLight>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (p.name == LanternName) lantern = p.gameObject;
            Note($"tavern post lantern {(lantern != null ? "found" : "absent")}");
            if (lantern != null)
            {
                var preset = lantern.GetComponent<PreconfiguredLight>();
                float was = preset.ReachOverrideMetres;
                foreach (float reach in new[] { was, 4.2f, 4.8f })
                {
                    yield return Frame(FrontCam, 22.5f, new Vector2(60f, 30f), true);
                    yield return Settle();
                    preset.ReachOverrideMetres = reach;
                    for (int i = 0; i < 30; i++) { yield return null; ForceHidden(); }
                    string r = reach.ToString("0.0", CultureInfo.InvariantCulture).Replace('.', 'p');
                    SaveFrame(Path.Combine(_dir, $"reach-{r}_2230_{_tag}.png"));
                    Note($"reach {reach}: light reach {preset.Light.ReachMetres}");
                }
                preset.ReachOverrideMetres = was;
            }
            foreach (string id in new[] { "light.st_peters.lantern_post_green", "light.st_peters.doorstep_lantern_general_store" })
            {
                GameObject go = GameObject.Find(id);
                Note($"{id}: {(go != null ? Pt(go.transform.position) : "absent")}");
                if (go == null) continue;
                Vector2 at = (Vector2)go.transform.position + new Vector2(0f, 1.5f);
                yield return Frame(at, 22.5f, new Vector2(60f, 30f), true);
                yield return Settle();
                SaveFrame(Path.Combine(_dir, $"island-{id.Substring("light.st_peters.".Length)}_2230_{_tag}.png"));
            }
            Flush();
        }

        IEnumerator Cost()
        {
            // Free-running frames (no capture rate), the clock held at 22:30 by seeking each frame.
            Time.captureFramerate = 0;
            for (int i = 0; i < 60; i++) { _clock.SeekTo(At(22.5f)); yield return null; ForceHidden(); }
            var frames = new List<float>(600);
            for (int i = 0; i < 600; i++) { _clock.SeekTo(At(22.5f)); yield return null; ForceHidden(); frames.Add(Time.unscaledDeltaTime * 1000f); }
            var renders = new List<double>(200);
            UnityEngine.Camera cam = _stage.Camera;
            var sw = new Stopwatch();
            for (int i = 0; i < 200; i++)
            {
                sw.Restart();
                cam.Render();
                GL.Flush();
                sw.Stop();
                renders.Add(sw.Elapsed.TotalMilliseconds);
                if (i % 20 == 0) yield return null;
            }
            Time.captureFramerate = Fps;
            frames.Sort(); renders.Sort();
            Note(string.Format(CultureInfo.InvariantCulture,
                "COST frame ms mean {0:0.00} median {1:0.00} p95 {2:0.00} (n {3}); camera render ms mean {4:0.000} median {5:0.000} p95 {6:0.000} (n {7})",
                frames.Average(), frames[frames.Count / 2], frames[(int)(frames.Count * 0.95f)], frames.Count,
                renders.Average(), renders[renders.Count / 2], renders[(int)(renders.Count * 0.95f)], renders.Count));
        }

        IEnumerator Settle(Vector2? playerAt = null)
        {
            for (int i = 0; i < 240; i++)
            {
                if (playerAt.HasValue) PutThePlayerAt(playerAt.Value);
                yield return null;
                ForceHidden();
            }
        }

        string LampState(Vector2 lantern)
        {
            var sb = new StringBuilder();
            foreach (TavernLamps t in Object.FindObjectsByType<TavernLamps>(FindObjectsSortMode.None))
                sb.Append($"tavern lamps lit {t.Lit}, flat lit {t.FlatLit}; ");
            IReadOnlyList<SceneLight> live = LampShadowSystem.LiveLights;
            int liveCount = live.Count, near = 0, nearPooling = 0;
            string nearest = "-";
            float best = float.MaxValue;
            Color tint = Shader.GetGlobalColor("_DayNightTint");
            float luma = LightMath.Luminance(tint);
            for (int i = 0; i < live.Count; i++)
            {
                SceneLight l = live[i];
                if (l == null || !l.isActiveAndEnabled) continue;
                float d = Vector2.Distance(l.WorldOrigin, lantern);
                if (d < 1.0f) { near++; if (LampPoolSystem.PoolsLight(l, luma, luma >= 0.001f, out _)) nearPooling++; }
                if (d < best) { best = d; nearest = l.name; }
            }
            int sceneLights = Object.FindObjectsByType<SceneLight>(FindObjectsSortMode.None).Count(l => l.isActiveAndEnabled);
            var pools = LampPoolSystem.Instance;
            var shadows = LampShadowSystem.Instance;
            UnityEngine.Camera cam = _stage.Camera;
            float hh = cam.orthographicSize, hw = hh * cam.aspect;
            Vector2 c = cam.transform.position;
            int inView = 0;
            for (int i = 0; i < live.Count; i++)
            {
                SceneLight l = live[i];
                if (l == null || !l.isActiveAndEnabled) continue;
                Vector2 o = l.WorldOrigin;
                if (Mathf.Abs(o.x - c.x) <= hw && Mathf.Abs(o.y - c.y) <= hh) inView++;
            }
            sb.Append(string.Format(CultureInfo.InvariantCulture,
                "hour {0}; live lights {1}, enabled SceneLights {2}, in view {3}; within 1 m of the lantern {4} ({5} pooling), nearest '{6}' at {7:0.00} m; pools drawn {8}; lamp shadows {9}; tint lum {10:0.000}",
                Hm(_clock.HourOfDay), liveCount, sceneLights, inView, near, nearPooling, nearest, best,
                pools != null ? pools.ActivePoolCount : -1, shadows != null ? shadows.ActiveShadowCount : -1, luma));
            return sb.ToString();
        }

        // ------------------------------------------------------------------------------------------ harness

        IEnumerator Begin()
        {
            string root = System.Environment.GetEnvironmentVariable(DirEnv);
            if (string.IsNullOrEmpty(root)) Assert.Ignore($"films only into a folder named by {DirEnv}");
            WharfNightStage.RequireAGraphicsDevice();
            _tag = System.Environment.GetEnvironmentVariable(TagEnv) ?? "plate";
            LogAssert.ignoreFailingMessages = true;
            string active = SaveStore.ActivePath;
            Assert.AreNotEqual(Path.GetFullPath(SaveStore.DefaultPath), Path.GetFullPath(active), "the real save must never be active");
            Assert.IsTrue(Path.GetFullPath(active).StartsWith(@"D:\hh-boxes\", System.StringComparison.OrdinalIgnoreCase), "save not box-local: " + active);
            _dir = root;
            Directory.CreateDirectory(_dir);
            Note($"tag {_tag}; active save {active}");

            if (!_loadedAny) _introOnEntry = GameServices.OpeningCinematicRunning;
            _loadedAny = true;
            _saveBefore = GameServices.Save;
            GameServices.Save = new PlateSave();
            _saveSwapped = true;
            _stage = new WharfNightStage(Scene, PlateDir);
            yield return _stage.Load();
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None)) opening.enabled = false;
            if (ShellFlow.WorldInputBlocked) ShellFlow.Reset();
            InteractionGate.Reset();
            if (GameServices.Clock == null)
            {
                var live = Object.FindFirstObjectByType<HiddenHarbours.Environment.GameClock>();
                if (live != null) { GameServices.Clock = live; if (GameServices.Config == null) GameServices.Config = live.Config; }
            }
            _clock = GameServices.Clock;
            Assert.IsNotNull(_clock, "harness: no clock");
            Assert.IsNotNull(GameServices.Config, "harness: no config");
            _clock.IsHeld = false;
            _clock.IsPaused = false;
            _clock.TimeScale = 1f;
            _spd = GameServices.Config.SecondsPerDay;
            _env = GameServices.Environment as HiddenHarbours.Environment.EnvironmentService;
            Assert.IsNotNull(_env, "harness: no environment service");
            _env.DevForceSeaState = true;
            _env.DevSeaState01 = 0f;
            Note($"seed {_env.WorldSeed}; SecondsPerDay {_spd}; day {StudyDay}");
            for (int f = 0; f < 240 && _player == null; f++)
            {
                Transform published = GameServices.PlayerTransform;
                _player = published != null ? published.GetComponent<PlayerWalkController>() : null;
                if (_player == null) yield return null;
            }
            Assert.IsNotNull(_player, "harness: no on-foot player");
            _playerBody = _player.GetComponent<Rigidbody2D>();
            foreach (CameraFollow f in Object.FindObjectsByType<CameraFollow>(FindObjectsSortMode.None))
                if (f != null) _follow = f;
            Time.captureFramerate = Fps;
            yield return SeekHour(16f, 60);
        }

        double At(float hour) => (StudyDay + hour / 24.0) * _spd;

        IEnumerator SeekHour(float hour, int frames)
        {
            _clock.SeekTo(At(hour));
            for (int i = 0; i < frames; i++) { _clock.SeekTo(At(hour)); yield return null; ForceHidden(); }
        }

        void PutThePlayerAt(Vector2 at)
        {
            if (_playerBody != null) { _playerBody.linearVelocity = Vector2.zero; _playerBody.position = at; }
            Vector3 was = _player.transform.position;
            _player.transform.position = new Vector3(at.x, at.y, was.z);
        }

        IEnumerator Frame(Vector2 c, float h, Vector2 playerAt, bool hidePlayer)
        {
            HideThePlayer(hidePlayer);
            PutThePlayerAt(playerAt);
            yield return SeekHour(h - 0.05f, 20);
            PutThePlayerAt(playerAt);
            yield return Camera(c, GameLens);
            yield return SeekHour(h, 20);
        }

        IEnumerator Camera(Vector2 at, float worldHeight)
        {
            if (_rt == null)
            {
                yield return _stage.FrameOn(at);
                _rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGBHalf);
                _rt.Create();
                _stage.Camera.targetTexture = _rt;
            }
            if (_anchor == null) _anchor = _stage.Track(new GameObject("ClipAnchor"));
            _anchor.transform.position = new Vector3(at.x, at.y, 0f);
            _follow.Target = _anchor.transform;
            _follow.Smooth = 1000f;
            Time.timeScale = 1f;
            _follow.SetFraming(worldHeight, 0f);
            for (int f = 0; f < 20; f++) { yield return null; ForceHidden(); }
        }

        void Render()
        {
            UnityEngine.Camera cam = _stage.Camera;
            cam.Render();
            int w = _rt.width, h = _rt.height;
            if (_read == null) _read = new Texture2D(w, h, TextureFormat.RGBAFloat, false, true);
            if (_pixels == null) _pixels = new Color32[w * h];
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = _rt;
            _read.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            _read.Apply(false);
            RenderTexture.active = prev;
            Color[] px = _read.GetPixels();
            for (int i = 0; i < px.Length; i++)
            {
                Color c = px[i];
                c.r = Mathf.Clamp01(c.r); c.g = Mathf.Clamp01(c.g); c.b = Mathf.Clamp01(c.b);
                c = c.gamma;
                _pixels[i] = new Color32((byte)Mathf.RoundToInt(c.r * 255f), (byte)Mathf.RoundToInt(c.g * 255f),
                                         (byte)Mathf.RoundToInt(c.b * 255f), 255);
            }
        }

        void SaveFrame(string path)
        {
            Render();
            if (_out == null) _out = new Texture2D(_rt.width, _rt.height, TextureFormat.RGBA32, false);
            _out.SetPixels32(_pixels);
            _out.Apply(false);
            File.WriteAllBytes(path, _out.EncodeToPNG());
        }

        void HideThePlayer(bool hide)
        {
            _hidePlayer = hide;
            if (!hide) { ShowThePlayer(); return; }
            if (_playerShadows.Count == 0)
                foreach (SpriteShadow s in _player.GetComponentsInChildren<SpriteShadow>(true))
                    if (s.enabled) { s.enabled = false; _playerShadows.Add(s); }
            ForceHidden();
        }

        void ForceHidden()
        {
            if (_player == null || !_hidePlayer) return;
            foreach (Renderer r in _player.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true;
        }

        void ShowThePlayer()
        {
            _hidePlayer = false;
            if (_player != null) foreach (Renderer r in _player.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = false;
            foreach (Behaviour s in _playerShadows) if (s != null) s.enabled = true;
            _playerShadows.Clear();
        }

        static string Tag(float h)
        {
            int m = Mathf.RoundToInt(Mathf.Repeat(h, 24f) * 60f);
            return h >= 24f ? $"next{m / 60:00}{m % 60:00}" : $"{m / 60:00}{m % 60:00}";
        }

        static string Hm(float h)
        {
            int m = Mathf.FloorToInt(Mathf.Repeat(h, 24f) * 60f + 0.0001f);
            return $"{m / 60:00}:{m % 60:00}";
        }

        static string Pt(Vector2 p) => string.Format(CultureInfo.InvariantCulture, "({0:0.00}, {1:0.00})", p.x, p.y);

        void Note(string s) => _log.AppendLine(s);

        void Flush()
        {
            if (_dir != null) File.WriteAllText(Path.Combine(_dir, $"log-{TestContext.CurrentContext.Test.Name}-{_tag}.txt"), _log.ToString(), new UTF8Encoding(false));
        }
    }
}
