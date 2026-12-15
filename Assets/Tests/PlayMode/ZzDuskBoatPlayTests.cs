using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// Stills of Monique Landry's afternoon trip coming home at dusk in the real St Peters scene: three moments of
    /// her passage at the game lens and the tight lens, each without and with her wake source (same frame, same
    /// clock second); the same arrival framed from the wharf; her landing at the berth; her mooring for the night.
    /// Her lamps are logged at each still. One explicit test, run by name only; writes only into the folder named
    /// by HH_MEDIA_DIR. The save is never written (a no-op save stands in) and the real save is asserted inactive
    /// before Play. The clock is stepped frame by frame through a run-in before each still, so the hull moves at
    /// her own speed and lays her own wake; a minute's cool-off on her mooring separates the runs.
    /// </summary>
    public class ZzDuskBoatPlayTests
    {
        private const string Scene = "StPeters";
        private const string PlateDir = "zz-dusk-boat";
        private const string DirEnv = "HH_MEDIA_DIR";
        private const string DefId = "potday.stp_landry_monique";
        private const int Fps = 60;
        private const int W = 1920, H = 1080;
        private const int Timeout = 3_600_000;
        private const float GameLens = 1080f / (3f * 32f), TightLens = 1080f / (6f * 32f);
        private const float RunInClockSeconds = 10f;
        private const int CoolOffFrames = 60 * Fps;
        private static readonly Vector2 Wharf = new Vector2(214f, 4.4f);

        private sealed class PlateSave : ISaveService
        {
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => key == ArrivalOpening.ArrivedFlagKey;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        private WharfNightStage _stage;
        private bool _loadedAny, _introOnEntry;
        private ISaveService _saveBefore;
        private bool _saveSwapped;
        private HiddenHarbours.Environment.EnvironmentService _env;
        private IGameClock _clock;
        private PlayerWalkController _player;
        private Rigidbody2D _playerBody;
        private CameraFollow _follow;
        private RenderTexture _rt;
        private Texture2D _read, _out;
        private Color32[] _pixels;
        private string _root, _dir;
        private readonly StringBuilder _log = new StringBuilder();
        private int _day;
        private double _spd;
        private GameObject _anchor;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            Time.captureFramerate = 0;
            if (_player != null) foreach (Renderer r in _player.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = false;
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

        [UnityTest, Timeout(Timeout), Explicit("media stills; run by name only")]
        public IEnumerator Zz_DuskBoat_Homecoming()
        {
            yield return Begin("dusk-boat");
            yield return Camera(new Vector2(240f, 0f), GameLens);
            PutThePlayerAt(new Vector2(60f, 30f));
            HideThePlayer();
            yield return EnsureBoats();
            NpcPotBoats pb = NpcPotBoats.Instance;
            Assert.IsNotNull(pb, "no pot boat presenter");
            Assert.That(pb.TryGetBoat(DefId, out NpcPotDayDef def, out MooredBoat hull, out _), Is.True, "Monique is not bound");
            NpcPotWakeSource source = hull.GetComponent<NpcPotWakeSource>();
            Note($"wake source on her hull: {(source != null)}; WakeSources {WakeSources.Count}");

            // Her days around the take, from the same pure function the presenter poses her with.
            GameConfig cfg = GameServices.Config;
            for (int d = _day - 2; d <= _day + 4; d++)
            {
                NpcPotDay x = NpcPotDay.Build(def, _env.WorldSeed, d, _spd, cfg.DaysPerSeason, cfg.StartDayOfYear);
                var sb = new StringBuilder($"day {d}: fishing {x.Fishing} setting {x.SettingDay}; trips");
                for (int k = 0; k < x.TripDepartSeconds.Length; k++)
                    sb.Append($" [out {Hm(HourOf(x, x.TripDepartSeconds[k]))} home {Hm(HourOf(x, x.TripReturnSeconds[k]))}]");
                sb.Append($"; leaves berth {Hm(HourOf(x, x.LeavesBerthSeconds))}; on mooring {Hm(HourOf(x, x.ActiveUntilSeconds))}");
                Note(sb.ToString());
            }
            NpcPotDay today = NpcPotDay.Build(def, _env.WorldSeed, _day, _spd, cfg.DaysPerSeason, cfg.StartDayOfYear);
            Assert.That(today.Fishing && !today.SettingDay && today.TripReturnSeconds.Length == 2,
                        $"day {_day} is not a split hauling day");

            // The afternoon's run home: from the last pot's set to fast alongside.
            double fast = today.TripReturnSeconds[1] - def.MakeFastSeconds;
            double from = today.SetEnd[def.PotCount - 1];
            double[] moments = { from + (fast - from) * 0.35, from + (fast - from) * 0.75, fast - 6.0 };
            string[] names = { "a-passage", "b-harbour-mouth", "c-coming-alongside" };
            for (int m = 0; m < moments.Length; m++)
            {
                // Without her wake source first, then with it, each after a cool-off so neither still carries
                // foam laid by the other's run-in. Game lens at the moment, tight lens 20 frames on.
                foreach (bool wake in new[] { false, true })
                {
                    if (source != null) source.enabled = wake;
                    yield return CoolOff();
                    NpcPotBoatPose at = today.PoseAt(moments[m]);
                    yield return Camera(at.Position, GameLens);
                    yield return RunTo(moments[m]);
                    Shoot($"{names[m]}_game_{(wake ? "wake" : "nowake")}.png", today, moments[m], hull, pb);
                    yield return Camera(at.Position, TightLens);
                    Shoot($"{names[m]}_tight_{(wake ? "wake" : "nowake")}.png", today, _clock.TotalSeconds, hull, pb);
                }
            }

            // From the wharf: her last few metres in, framed between the wharf's head and her berth.
            double wharfMoment = fast - 1.0;
            yield return CoolOff();
            yield return Camera(Wharf, GameLens);
            yield return RunTo(wharfMoment);
            Shoot("d-from-the-wharf_game.png", today, wharfMoment, hull, pb);

            // Landing at the berth: her first crate of the evening on its way, or alongside if she caught nothing.
            NpcPotLanding landing = pb.LandingOf(DefId);
            double land = today.ReturnSeconds + 60.0;
            if (landing != null)
                for (int v = 0; v < landing.VisitCount; v++)
                    if (landing.VisitStartSeconds(v) >= today.ReturnSeconds) land = landing.VisitStartSeconds(v) + 40.0;
            Vector2 berth = today.PoseAt(land).Position + new Vector2(-4f, 0f);
            yield return Camera(berth, GameLens);
            yield return RunTo(land);
            Shoot("e-landing-at-the-berth_game.png", today, land, hull, pb);
            yield return Camera(berth, TightLens);
            Shoot("e-landing-at-the-berth_tight.png", today, _clock.TotalSeconds, hull, pb);
            Note($"landings today {(landing != null ? landing.VisitCount : -1)}; kept {(landing != null ? landing.SoldCount : -1)}");

            // Under way to her mooring after the landing, in the dark: her running lights.
            double toMooring = today.LeavesBerthSeconds + 3.0;
            yield return Camera(today.PoseAt(toMooring).Position, GameLens);
            yield return RunTo(toMooring);
            Shoot("g-to-her-mooring-at-night_game.png", today, toMooring, hull, pb);
            yield return Camera(today.PoseAt(toMooring).Position, TightLens);
            Shoot("g-to-her-mooring-at-night_tight.png", today, _clock.TotalSeconds, hull, pb);

            // Back on her mooring for the night.
            double moored = today.ActiveUntilSeconds + 30.0;
            yield return Camera(today.PoseAt(moored).Position, GameLens);
            yield return RunTo(moored);
            Shoot("f-on-her-mooring_game.png", today, moored, hull, pb);
            Flush("dusk-boat.txt");
        }

        // ------------------------------------------------------------------------------------------ pieces

        private void Shoot(string png, NpcPotDay today, double t, MooredBoat hull, NpcPotBoats pb)
        {
            pb.TryGetBoat(DefId, out _, out _, out NpcPotBoatPose p);
            SaveFrame(Path.Combine(_dir, png));
            Note($"{png}: {Hm(HourOf(today, t))} day {_day}; {Pose(p)}; plan speed {today.VelocityAt(t).magnitude:0.00} m/s; " +
                 $"wake sources {WakeSources.Count}; {Emitter()}; tint {Shader.GetGlobalColor("_DayNightTint")}; {Lamps(hull)}");
        }

        /// <summary>How many of the wake emitter's sprites are drawn this frame (every rig's, player's and hers).</summary>
        private static string Emitter()
        {
            BoatWakeEmitter[] found = Resources.FindObjectsOfTypeAll<BoatWakeEmitter>();
            BoatWakeEmitter em = found.Length > 0 ? found[0] : null;
            if (em == null) return "emitter none";
            int on = 0, all = 0;
            foreach (SpriteRenderer sr in em.GetComponentsInChildren<SpriteRenderer>(true))
            {
                all++;
                if (sr.enabled && sr.gameObject.activeInHierarchy && sr.sprite != null && sr.color.a > 0.01f) on++;
            }
            return $"emitter sprites drawn {on} of {all}";
        }

        /// <summary>A minute of clock at 12:45, when she lies on her mooring between trips, so the foam of one
        /// run-in has gone before the next.</summary>
        private IEnumerator CoolOff()
        {
            double t = (_day + 12.75 / 24.0) * _spd;
            for (int n = 0; n < CoolOffFrames; n++)
            {
                _clock.SeekTo(t + n / (double)Fps);
                yield return null;
                HideThePlayer();
            }
        }

        /// <summary>Steps the clock frame by frame through the run-in up to <paramref name="t"/>, so the hull moves
        /// at her own speed and lays her own wake.</summary>
        private IEnumerator RunTo(double t)
        {
            int frames = Mathf.RoundToInt(RunInClockSeconds * Fps);
            double t0 = t - RunInClockSeconds;
            for (int n = 0; n <= frames; n++)
            {
                _clock.SeekTo(t0 + n / (double)Fps);
                yield return null;
                HideThePlayer();
            }
        }

        private IEnumerator EnsureBoats()
        {
            NpcPotBoats pb = NpcPotBoats.Instance;
            for (int i = 0; i < 30 && pb != null && pb.BoundCount == 0; i++) yield return null;
            if (pb == null) yield break;
            var lib = Resources.Load<NpcPotDayLibrary>(NpcPotDayLibrary.ResourcesPath);
            if (pb.BoundCount > 0 || lib == null) yield break;
            var moored = Object.FindObjectsByType<MooredBoat>(FindObjectsSortMode.None);
            foreach (NpcPotDayDef def in lib.Days)
            {
                if (def == null) continue;
                foreach (MooredBoat m in moored)
                    if (m.Owner != null && m.Owner.Id == def.OwnerId)
                        Note($"bind {def.Id} -> {pb.TryBind(def, m)}");
            }
            for (int i = 0; i < 10; i++) yield return null;
        }

        private static string Pose(in NpcPotBoatPose p)
            => string.Format(CultureInfo.InvariantCulture, "{0} at ({1:0.0}, {2:0.0}) heading {3:0}", p.Stage, p.Position.x, p.Position.y, p.HeadingDegrees);

        private static string Lamps(MooredBoat hull)
        {
            BoatLamps lamps = hull != null ? hull.GetComponentInChildren<BoatLamps>(true) : null;
            if (lamps == null) return "lamps: none on her hull";
            var sb = new StringBuilder($"lamps: way {lamps.Way};");
            HullLamp[] l = lamps.Lamps;
            SceneLight[] lights = lamps.Lights;
            for (int i = 0; i < l.Length; i++)
            {
                SceneLight s = lights != null && i < lights.Length ? lights[i] : null;
                sb.Append($" {l[i].Kind}={(s == null ? "none" : s.isActiveAndEnabled ? (s.BloomVisible ? "lit" : "on-unlit") : "off")}");
            }
            return sb.ToString();
        }

        private float HourOf(NpcPotDay d, double t) => (float)((t - d.DayStartSeconds) / _spd * 24.0);

        private void HideThePlayer()
        {
            if (_player == null) return;
            foreach (Renderer r in _player.GetComponentsInChildren<Renderer>(true)) r.forceRenderingOff = true;
        }

        private static string Hm(float h)
        {
            int s = Mathf.FloorToInt(Mathf.Repeat(h, 24f) * 3600f + 0.0001f);
            return $"{s / 3600:00}:{(s / 60) % 60:00}:{s % 60:00}";
        }

        private IEnumerator Begin(string what)
        {
            _root = System.Environment.GetEnvironmentVariable(DirEnv);
            if (string.IsNullOrEmpty(_root)) Assert.Ignore($"films only into a folder named by {DirEnv}");
            WharfNightStage.RequireAGraphicsDevice();
            string active = SaveStore.ActivePath;
            Assert.AreNotEqual(Path.GetFullPath(SaveStore.DefaultPath), Path.GetFullPath(active), "the real save must never be active");
            Assert.IsTrue(Path.GetFullPath(active).StartsWith(@"D:\hh-boxes\", System.StringComparison.OrdinalIgnoreCase), "save not box-local: " + active);
            _dir = Path.Combine(_root, what);
            Directory.CreateDirectory(_dir);
            Note($"{what}; active save {active}");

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
            _env.DevForceSeaState = true;      // calm, as the earlier clip takes
            _env.DevSeaState01 = 0f;
            _day = EnvI("HH_DUSK_DAY", 1108);
            Note($"seed {_env.WorldSeed}; SecondsPerDay {_spd}; day {_day}; sea forced calm");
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
            _clock.SeekTo((_day + 16f / 24.0) * _spd);
            for (int i = 0; i < 60; i++) yield return null;
        }

        private static int EnvI(string key, int fallback)
        {
            string v = System.Environment.GetEnvironmentVariable(key);
            return string.IsNullOrEmpty(v) ? fallback : int.Parse(v, CultureInfo.InvariantCulture);
        }

        private void PutThePlayerAt(Vector2 at)
        {
            if (_playerBody != null) { _playerBody.linearVelocity = Vector2.zero; _playerBody.position = at; }
            Vector3 was = _player.transform.position;
            _player.transform.position = new Vector3(at.x, at.y, was.z);
        }

        private IEnumerator Camera(Vector2 at, float worldHeight)
        {
            if (_rt == null)
            {
                yield return _stage.FrameOn(at);
                _rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGBHalf);
                _rt.Create();
                _stage.Camera.targetTexture = _rt;
            }
            if (_anchor == null) _anchor = _stage.Track(new GameObject("DuskAnchor"));
            _anchor.transform.position = new Vector3(at.x, at.y, 0f);
            _follow.Target = _anchor.transform;
            _follow.Smooth = 1000f;
            Time.timeScale = 1f;
            _follow.SetFraming(worldHeight, 0f);
            for (int f = 0; f < 20; f++) { yield return null; HideThePlayer(); }
        }

        private void Render()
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

        private void SaveFrame(string path)
        {
            Render();
            if (_out == null) _out = new Texture2D(_rt.width, _rt.height, TextureFormat.RGBA32, false);
            _out.SetPixels32(_pixels);
            _out.Apply(false);
            File.WriteAllBytes(path, _out.EncodeToPNG());
        }

        private void Note(string s)
        {
            _log.AppendLine(s);
            if (_root != null) File.WriteAllText(Path.Combine(_root, "log.txt"), _log.ToString(), new UTF8Encoding(false));
        }

        private void Flush(string name)
        {
            if (_dir != null) File.WriteAllText(Path.Combine(_dir, name), _log.ToString(), new UTF8Encoding(false));
        }
    }
}
