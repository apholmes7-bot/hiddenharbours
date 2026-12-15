using System.Collections;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// Explicit picture probe for the tavern's evening light: the front at 21:00 (window pools, chimney smoke), the
    /// barroom at 21:00 (the hearth) at the indoor and the outdoor step, the room from inside with the village behind
    /// it at three recede strengths, and the general store's room the same way. Every shot is the same frame and the
    /// same game time on any tree, so a run on the untouched tree gives the "before" of each pair. The recede strength
    /// is set by name through reflection, so the file also compiles and runs where the dial does not exist (it then
    /// films only strength 0). Writes only into HH_MEDIA_DIR; a no-op save stands in and the box-local save
    /// redirect is asserted before Play.
    /// </summary>
    public class ZzTavernLightLooksPlayTests
    {
        private const string Scene = "StPeters";
        private const string PlateDir = "zz-tavern-light-looks";
        private const string DirEnv = "HH_MEDIA_DIR";
        private const int Fps = 60;
        private const int W = 1920, H = 1080;
        private const int Timeout = 3_600_000;
        private const int Day = 1180;
        private const float Wide = 16.875f, Outdoor = 11.25f, Indoor = 8.4375f;
        private const string StrengthProperty = "RoomRecedeStrength";
        private const float StrongStrength = 1f;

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
        private PlayerWalkController _walker;
        private Rigidbody2D _walkerBody;
        private CameraFollow _follow;
        private RenderTexture _rt;
        private Texture2D _read, _out;
        private string _dir;
        private readonly StringBuilder _log = new StringBuilder();
        private double _spd;
        private GameObject _anchor;
        private object _profile;
        private PropertyInfo _strength;
        private float _strengthWas;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            Time.timeScale = 1f;
            Time.captureFramerate = 0;
            if (_strength != null && _profile != null) _strength.SetValue(_profile, _strengthWas);
            _strength = null; _profile = null;
            if (_env != null) { _env.DevForceSeaState = false; _env = null; }
            if (_saveSwapped) { GameServices.Save = _saveBefore; _saveSwapped = false; }
            if (_read != null) Object.DestroyImmediate(_read);
            if (_out != null) Object.DestroyImmediate(_out);
            _read = null; _out = null;
            if (_rt != null)
            {
                if (_stage?.Camera != null && _stage.Camera.targetTexture == _rt) _stage.Camera.targetTexture = null;
                _rt.Release();
                Object.DestroyImmediate(_rt);
                _rt = null;
            }
            _walker = null; _walkerBody = null; _clock = null; _follow = null; _anchor = null;
            if (_stage != null) { yield return _stage.TearDown(); _stage = null; }
            if (!_loadedAny) yield break;
            GameServices.Reset();
            GameServices.OpeningCinematicRunning = _introOnEntry;
            ShellFlow.Reset();
            InteractionGate.Reset();
            _loadedAny = false;
            yield return null;
        }

        [UnityTest, Timeout(Timeout), Explicit("picture probe; run by name only")]
        public IEnumerator Zz_TavernLightLooks()
        {
            string tag = System.Environment.GetEnvironmentVariable("HH_PROBE_TAG");
            yield return Begin(string.IsNullOrEmpty(tag) ? "looks" : tag);
            FindTheDial();

            BuildingInterior tavern = NearestInterior(StPetersTavern.Site);
            Vector2 site = StPetersTavern.Site;
            Vector2 away = site + new Vector2(24f, -4f);
            Vector2 tavernIn = tavern.DoorWorld + (tavern.Footprint.Centre - tavern.DoorWorld).normalized * 0.9f + new Vector2(-1.2f, 0f);
            Vector2 roomCam = tavern.Footprint.Centre + new Vector2(-1.5f, 0.5f);
            Note($"tavern {Path(tavern.transform)} centre {tavern.Footprint.Centre} door {tavern.DoorWorld} in {tavernIn}");

            // The zoom as the game picks it: out, in, a hand notch in, out, in again.
            yield return ZoomWalk(tavern, away, tavernIn);

            yield return Still("front-2100-wide", 21f, site + new Vector2(0f, 2.5f), Wide, away, tavern);
            yield return Still("front-2100", 21f, site + new Vector2(0f, -3f), Outdoor, away, tavern);
            yield return Still("front-1630-wide", 16.5f, site + new Vector2(0f, 2.5f), Wide, away, tavern);
            yield return Still("barroom-2100-indoor-step", 21f, roomCam, Indoor, tavernIn, tavern);
            yield return Still("barroom-2100-outdoor-step", 21f, roomCam, Outdoor, tavernIn, tavern);

            float def = _strength != null ? _strengthWas : 0f;
            foreach (float hour in new[] { 12f, 21f })
            {
                string h = hour < 13f ? "1200" : "2100";
                yield return Recede("inside-" + h, hour, roomCam, Outdoor, tavernIn, tavern, def);
            }

            BuildingInterior store = NearestInterior(StPetersBuilder.GeneralStorePos);
            Vector2 storeIn = store.DoorWorld + (store.Footprint.Centre - store.DoorWorld).normalized * 1.2f;
            Note($"store {Path(store.transform)} centre {store.Footprint.Centre} door {store.DoorWorld} in {storeIn}");
            yield return Recede("store-1200", 12f, store.Footprint.Centre + new Vector2(0f, 1f), Outdoor, storeIn, store, def);
        }

        // ------------------------------------------------------------------------------------------- the dial

        private void FindTheDial()
        {
            _profile = Resources.Load<LampShadowProfile>("LampShadowProfile");
            _strength = _profile?.GetType().GetProperty(StrengthProperty, BindingFlags.Public | BindingFlags.Instance);
            if (_strength != null && _strength.CanWrite) _strengthWas = (float)_strength.GetValue(_profile);
            else _strength = null;
            Note(_strength != null ? $"recede dial found: default strength {_strengthWas}" : "recede dial absent on this tree: strength 0 only");
        }

        private IEnumerator Recede(string name, float hour, Vector2 camAt, float height, Vector2 at, BuildingInterior b, float def)
        {
            if (_strength == null)
            {
                yield return Still(name + "-s0", hour, camAt, height, at, b);
                yield break;
            }
            foreach (float s in new[] { 0f, def, StrongStrength })
            {
                _strength.SetValue(_profile, s);
                yield return Still(name + "-s" + s.ToString("0.##", CultureInfo.InvariantCulture), hour, camAt, height, at, b);
            }
            _strength.SetValue(_profile, _strengthWas);
        }

        // ------------------------------------------------------------------------------------------- the zoom

        private IEnumerator ZoomWalk(BuildingInterior b, Vector2 outside, Vector2 inside)
        {
            if (_follow == null) { Note("zoom walk: no CameraFollow"); yield break; }
            _follow.Target = _walker.transform;
            yield return Settle(outside, b, "out (start)");
            yield return Settle(inside, b, "in");
            bool moved = _follow.NudgePlayerZoom(1);
            for (int f = 0; f < 40; f++) yield return null;
            Note($"  zoom: hand notch in while inside moved {moved}; {Heights()}");
            yield return Settle(outside, b, "out");
            yield return Settle(inside, b, "in again");
            moved = _follow.NudgePlayerZoom(-1);
            for (int f = 0; f < 40; f++) yield return null;
            Note($"  zoom: hand notch out while inside moved {moved}; {Heights()}");
            yield return Settle(outside, b, "out last");
        }

        private IEnumerator Settle(Vector2 at, BuildingInterior b, string what)
        {
            for (int f = 0; f < 50; f++) { PutTheWalkerAt(at); yield return null; }
            Note($"  zoom: {what}: inside {b.IsInside} shownRooms {ShownRoofedRooms.Count}; {Heights()}");
        }

        private string Heights()
        {
            UnityEngine.Camera cam = _stage.Camera != null ? _stage.Camera : _follow.GetComponent<UnityEngine.Camera>();
            if (cam == null) cam = UnityEngine.Camera.main;
            return string.Format(CultureInfo.InvariantCulture, "walker rung {0:0.####} m, lens {1:0.####} m",
                _follow.PlayerZoomWorldHeightMeters, cam != null ? cam.orthographicSize * 2f : -1f);
        }

        // ---------------------------------------------------------------------------------------- the still

        private IEnumerator Still(string name, float hour, Vector2 camAt, float height, Vector2 walkerAt, BuildingInterior building)
        {
            PutTheWalkerAt(walkerAt);
            Time.captureFramerate = Fps;
            yield return SeekHour(hour, 4);
            PutTheWalkerAt(walkerAt);
            yield return Lens(camAt, height);
            float realFrom = Time.realtimeSinceStartup;
            double start = At(hour) - 2.0;
            for (int f = 0; f < 2 * Fps || Time.realtimeSinceStartup - realFrom < 2f; f++)
            {
                _clock.SeekTo(start + System.Math.Min(f, 2 * Fps) / (double)Fps);
                PutTheWalkerAt(walkerAt);
                yield return null;
            }
            _follow.SetFraming(height, 0f);
            for (int f = 0; f < 4; f++) { _clock.SeekTo(At(hour)); PutTheWalkerAt(walkerAt); yield return null; }
            Note(string.Format(CultureInfo.InvariantCulture,
                "=== {0}: hour {1} building {2} inside {3} shownRooms {4} lens {5:0.####} m tint lum {6:0.000}",
                name, Hm(_clock.HourOfDay), building.name, building.IsInside, ShownRoofedRooms.Count,
                _stage.Camera.orthographicSize * 2f, LightMath.Luminance(Shader.GetGlobalColor("_DayNightTint"))));
            Save(Render(), name);
        }

        private static BuildingInterior NearestInterior(Vector2 at)
        {
            BuildingInterior best = null; float bd = float.MaxValue;
            foreach (BuildingInterior b in Object.FindObjectsByType<BuildingInterior>(FindObjectsSortMode.None))
            {
                float d = Vector2.Distance(b.Footprint.Centre, at);
                if (d < bd) { bd = d; best = b; }
            }
            return best;
        }

        private static string Hm(float h)
        {
            h = Mathf.Repeat(h, 24f);
            int m = Mathf.FloorToInt(h * 60f + 0.0001f);
            return $"{m / 60:00}:{m % 60:00}";
        }

        // ------------------------------------------------------------------------------------------ shared

        private IEnumerator Begin(string shot)
        {
            string root = System.Environment.GetEnvironmentVariable(DirEnv);
            if (string.IsNullOrEmpty(root)) Assert.Ignore($"films only into a folder named by {DirEnv}");
            WharfNightStage.RequireAGraphicsDevice();
            string active = SaveStore.ActivePath;
            Assert.AreNotEqual(System.IO.Path.GetFullPath(SaveStore.DefaultPath), System.IO.Path.GetFullPath(active), "the real save must never be active");
            Assert.IsTrue(System.IO.Path.GetFullPath(active).StartsWith(@"D:\hh-boxes\", System.StringComparison.OrdinalIgnoreCase), "save not box-local: " + active);
            _dir = System.IO.Path.Combine(root, shot);
            Directory.CreateDirectory(_dir);
            Note($"shot {shot}; active save {active}");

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
            Note($"seed {_env.WorldSeed}; SecondsPerDay {_spd}; day {Day}");
            for (int f = 0; f < 240 && _walker == null; f++)
            {
                Transform published = GameServices.PlayerTransform;
                _walker = published != null ? published.GetComponent<PlayerWalkController>() : null;
                if (_walker == null) yield return null;
            }
            Assert.IsNotNull(_walker, "harness: no on-foot walker");
            _walkerBody = _walker.GetComponent<Rigidbody2D>();
            foreach (CameraFollow f in Object.FindObjectsByType<CameraFollow>(FindObjectsSortMode.None))
                if (f != null) _follow = f;
            Time.captureFramerate = Fps;
            yield return SeekHour(12f, 60);
        }

        private double At(float hour) => (Day + hour / 24.0) * _spd;

        private IEnumerator SeekHour(float hour, int frames)
        {
            _clock.SeekTo(At(hour));
            for (int i = 0; i < frames; i++) { _clock.SeekTo(At(hour)); yield return null; }
        }

        private void PutTheWalkerAt(Vector2 at)
        {
            if (_walkerBody != null) { _walkerBody.linearVelocity = Vector2.zero; _walkerBody.position = at; }
            Vector3 was = _walker.transform.position;
            _walker.transform.position = new Vector3(at.x, at.y, was.z);
        }

        private IEnumerator Lens(Vector2 at, float worldHeight)
        {
            if (_rt == null)
            {
                yield return _stage.FrameOn(at);
                _rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGBHalf);
                _rt.Create();
                _stage.Camera.targetTexture = _rt;
            }
            if (_anchor == null) _anchor = _stage.Track(new GameObject("LooksAnchor"));
            _anchor.transform.position = new Vector3(at.x, at.y, 0f);
            _follow.Target = _anchor.transform;
            _follow.Smooth = 1000f;
            Time.timeScale = 1f;
            _follow.SetFraming(worldHeight, 0f);
            for (int f = 0; f < 20; f++) yield return null;
        }

        private Color32[] Render()
        {
            UnityEngine.Camera cam = _stage.Camera;
            cam.Render();
            if (_read == null) _read = new Texture2D(W, H, TextureFormat.RGBAFloat, false, true);
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = _rt;
            _read.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            _read.Apply(false);
            RenderTexture.active = prev;
            Color[] px = _read.GetPixels();
            var o = new Color32[px.Length];
            for (int i = 0; i < px.Length; i++)
            {
                Color c = px[i];
                c.r = Mathf.Clamp01(c.r); c.g = Mathf.Clamp01(c.g); c.b = Mathf.Clamp01(c.b);
                c = c.gamma;
                o[i] = new Color32((byte)Mathf.RoundToInt(c.r * 255f), (byte)Mathf.RoundToInt(c.g * 255f), (byte)Mathf.RoundToInt(c.b * 255f), 255);
            }
            return o;
        }

        private void Save(Color32[] px, string name)
        {
            if (_out == null) _out = new Texture2D(W, H, TextureFormat.RGBA32, false);
            _out.SetPixels32(px);
            _out.Apply(false);
            File.WriteAllBytes(System.IO.Path.Combine(_dir, name + ".png"), _out.EncodeToPNG());
        }

        private void Note(string s)
        {
            _log.AppendLine(s);
            if (_dir != null) File.WriteAllText(System.IO.Path.Combine(_dir, "log.txt"), _log.ToString(), new UTF8Encoding(false));
        }

        private static string Path(Transform t) => t.parent == null ? t.name : Path(t.parent) + "/" + t.name;
    }
}
