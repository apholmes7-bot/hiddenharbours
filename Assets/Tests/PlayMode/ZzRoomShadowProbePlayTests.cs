using System.Collections;
using System.Collections.Generic;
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
    /// Explicit measuring probe for the shadows inside lit rooms: films the tavern barroom (noon, 17:30, 21:00,
    /// 21:40), the general store and one house at night with the player inside, and for each still measures
    /// the lamp shadows (every pooled pair: lamp, caster, length, darkness) and the sun shade that lands on
    /// the room, by rendering the frame again with each switched off. Writes only into HH_MEDIA_DIR; the save
    /// is never written (a no-op save stands in) and the box-local redirect is asserted before Play.
    /// </summary>
    public class ZzRoomShadowProbePlayTests
    {
        private const string Scene = "StPeters";
        private const string PlateDir = "zz-room-shadow-probe";
        private const string DirEnv = "HH_MEDIA_DIR";
        private const int Fps = 60;
        private const int W = 1920, H = 1080;
        private const int Timeout = 3_600_000;
        private const int Day = 1180;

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
        private string _dir;
        private readonly StringBuilder _log = new StringBuilder();
        private double _spd;
        private GameObject _anchor;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            Time.timeScale = 1f;
            Time.captureFramerate = 0;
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

        [UnityTest, Timeout(Timeout), Explicit("measuring probe; run by name only")]
        public IEnumerator Zz_RoomShadows()
        {
            string tag = System.Environment.GetEnvironmentVariable("HH_PROBE_TAG");
            yield return Begin(string.IsNullOrEmpty(tag) ? "probe" : tag);
            LogInteriors();

            BuildingInterior tavern = NearestInterior(StPetersTavern.Site);
            Vector2 tavernIn = tavern.DoorWorld + (tavern.Footprint.Centre - tavern.DoorWorld).normalized * 0.9f + new Vector2(-1.2f, 0f);
            Vector2 tavernCam = StPetersTavern.Site;
            yield return Still("tavern-1200", 12f, tavernCam, tavernIn, tavern);
            yield return Still("tavern-1730", 17.5f, tavernCam, tavernIn, tavern);
            yield return Still("tavern-2100", 21f, tavernCam, tavernIn, tavern);
            yield return Still("tavern-2140-band", 21f + 40f / 60f, tavernCam, tavernIn, tavern);

            BuildingInterior store = NearestInterior(StPetersBuilder.GeneralStorePos);
            Vector2 storeIn = store.DoorWorld + (store.Footprint.Centre - store.DoorWorld).normalized * 1.2f;
            yield return Still("store-2100", 21f, store.Footprint.Centre + new Vector2(0f, 1f), storeIn, store);

            BuildingInterior house = PickHouse();
            if (house != null)
            {
                Vector2 houseIn = house.DoorWorld + (house.Footprint.Centre - house.DoorWorld).normalized * 1.2f;
                yield return Still("house-2100", 21f, house.Footprint.Centre + new Vector2(0f, 1f), houseIn, house);
            }
            else Note("no house interior found");
        }

        // ---------------------------------------------------------------------------------------- the still

        private IEnumerator Still(string name, float hour, Vector2 camAt, Vector2 playerAt, BuildingInterior building)
        {
            PutThePlayerAt(playerAt);
            Time.captureFramerate = Fps;
            yield return SeekHour(hour, 4);
            PutThePlayerAt(playerAt);
            yield return Camera(camAt, GameServices.Config.PlayerZoom.Sanitized().DefaultWorldHeightMeters);
            float realFrom = Time.realtimeSinceStartup;
            double start = At(hour) - 2.0;
            for (int f = 0; f < 2 * Fps || Time.realtimeSinceStartup - realFrom < 2f; f++)
            {
                _clock.SeekTo(start + System.Math.Min(f, 2 * Fps) / (double)Fps);
                PutThePlayerAt(playerAt);
                yield return null;
            }

            Note($"=== {name}: hour {Hm(_clock.HourOfDay)} building {building.name} inside {building.IsInside} storeyIndoors {PlayerStorey.Indoors} shownRooms {ShownRoofedRooms.Count} player {(Vector2)_player.transform.position}");
            Note(string.Format(CultureInfo.InvariantCulture, "  globals: tint {0} lum {1:0.000}; sunElev {2:0.000}; shadowStrength {3:0.000}; sunDir {4}",
                Shader.GetGlobalColor("_DayNightTint"), LightMath.Luminance(Shader.GetGlobalColor("_DayNightTint")),
                Shader.GetGlobalFloat("_SunElevation"), Shader.GetGlobalFloat("_ShadowStrength"), Shader.GetGlobalVector("_SunDir")));

            Rect room = RoomRect(building);
            Note($"  room rect (world) {room}");
            LogLamps(room);
            LogLampShadows(room);

            Color32[] a = Render();
            Save(a, name);
            LampShadowSystem sys = LampShadowSystem.Instance;
            if (sys != null) sys.enabled = false;
            Color32[] b = Render();
            var off = new List<Renderer>();
            foreach (Renderer r in SunShadeRenderers()) if (r.enabled) { r.enabled = false; off.Add(r); }
            Color32[] c = Render();
            foreach (Renderer r in off) r.enabled = true;
            if (sys != null) sys.enabled = true;

            RectInt px = ScreenRect(room);
            Measure("lamp shadows", a, b, px);
            Measure("sun/cloud shade", b, c, px);
            // The walls' own rectangle: the footprint's width, from its near edge to the sheet's top (no margin).
            Vector2[] fc = building.Footprint.Corners();
            Vector2 lo = fc[0], hi = fc[0];
            foreach (Vector2 v in fc) { lo = Vector2.Min(lo, v); hi = Vector2.Max(hi, v); }
            RectInt walls = ScreenRect(new Rect(lo.x, lo.y, hi.x - lo.x, Mathf.Max(room.yMax, hi.y) - lo.y));
            Measure("lamp shadows (inside the walls)", a, b, walls);
            Measure("sun/cloud shade (inside the walls)", b, c, walls);
            Note($"  sun-shade band renderers switched off for the measure: {off.Count}");
            yield return null;
        }

        private void Measure(string what, Color32[] with, Color32[] without, RectInt r)
        {
            int n = 0, strong = 0; double sum = 0; int total = 0;
            int minX = int.MaxValue, maxX = -1, minY = int.MaxValue, maxY = -1;
            for (int y = r.yMin; y < r.yMax; y++)
                for (int x = r.xMin; x < r.xMax; x++)
                {
                    int i = y * W + x;
                    total++;
                    double l0 = Luma(without[i]), l1 = Luma(with[i]);
                    if (l0 < 4) continue;
                    double k = l1 / l0;
                    if (k > 0.92) continue;
                    n++; sum += 1 - k;
                    if (k < 0.7) strong++;
                    if (x < minX) minX = x; if (x > maxX) maxX = x; if (y < minY) minY = y; if (y > maxY) maxY = y;
                }
            Note(string.Format(CultureInfo.InvariantCulture,
                "  {0}: {1} of {2} room px darkened >8% ({3:0.0}%), mean darkening {4:0.00}, >30% dark: {5}; extent x {6}-{7} y {8}-{9}",
                what, n, total, 100.0 * n / Mathf.Max(total, 1), n > 0 ? sum / n : 0, strong, minX, maxX, minY, maxY));
        }

        private static double Luma(Color32 c) => 0.2126 * c.r + 0.7152 * c.g + 0.0722 * c.b;

        private void LogLamps(Rect room)
        {
            Rect wide = new Rect(room.xMin - 3f, room.yMin - 3f, room.width + 6f, room.height + 6f);
            foreach (SceneLight l in LampShadowSystem.LiveLights)
            {
                if (l == null || !wide.Contains(l.WorldOrigin)) continue;
                Note(string.Format(CultureInfo.InvariantCulture,
                    "  lamp {0} at {1} h {2:0.00} indoor {3} casts {4} reach {5:0.00} I {6:0.00} shape {7} live {8}",
                    Path(l.transform), l.WorldOrigin, l.LampHeightMeters, l.Indoor, l.CastsShadows,
                    LampShadowSystem.ShadowReachOf(l), l.Intensity, l.Shape, l.isActiveAndEnabled));
            }
        }

        private void LogLampShadows(Rect room)
        {
            LampShadowSystem sys = LampShadowSystem.Instance;
            if (sys == null) { Note("  no lamp shadow system"); return; }
            LampShadowProfile p = sys.Profile;
            Color tint = Shader.GetGlobalColor("_DayNightTint");
            float luma = LightMath.Luminance(tint);
            int shown = 0;
            for (int i = 0; i < sys.ActiveShadowCount; i++)
            {
                SceneLight light = sys.SlotLight(i);
                ILampShadowCaster caster = sys.SlotCaster(i);
                if (light == null || caster == null) continue;
                if (!caster.TryGetLampShadowCaster(out LampShadowCasterState s) || !s.IsValid) continue;
                if (!room.Contains(s.Foot) && !room.Contains(light.WorldOrigin)) continue;
                Vector2 lamp = light.WorldOrigin;
                Vector2 foot = s.Foot;
                float shape = LampShadowSystem.ShapeAtFoot(light, lamp, foot);
                float gate = LightMath.NightGateWithFallback(luma, light.GateThreshold, light.GateSoftness, luma >= LampShadowSystem.CycleActiveLuminance, light.GateFallback);
                float alpha = LampShadowMath.ShadowAlpha(p.Strength, shape, gate, LampShadowMath.IntensityShare(light.Intensity))
                              * LampShadowMath.StrengthFor(light.Indoor, p.IndoorShadowStrength);
                Vector2 dir = LampShadowMath.ShadowDirection(lamp, foot, Vector2.down);
                float dist = (foot - lamp).magnitude;
                float elev = LampShadowMath.LampElevation(light.LampHeightMeters, dist, p.MinLampHeightMeters);
                float len = LampShadowMath.ShadowLengthMultiple(elev, p.LengthAtNoon, p.LengthAtHorizon,
                    LampShadowMath.MaxLengthFor(light.Indoor, p.MaxLength, p.IndoorMaxLength));
                float lay = LampShadowMath.LayDownFor(light.Indoor, p.IndoorLayDown, p.MinShearDenominator);
                len = LampShadowMath.ClampShearFold(dir, len, p.MinShearDenominator, lay);
                float h = s.RectMax.y - foot.y;
                Vector2 head = LampShadowMath.Shear(new Vector2(foot.x, foot.y + h), foot, dir, len, lay);
                LampShadowMath.ShearedBounds(s.RectMin, s.RectMax, foot, dir, len, lay, out Vector2 bmin, out Vector2 bmax);
                Note(string.Format(CultureInfo.InvariantCulture,
                    "  shadow[{0}] lamp {1} -> caster {2}: foot {3} dist {4:0.00} dir ({5:0.00},{6:0.00}) len x{7:0.00} lay {15:0.00} casterH {8:0.00} m, head lands {9:0.00} m from the feet at ({16:0.00},{17:0.00}) (along-dir throw {10:0.00} m), alpha {11:0.00}, quad {12:0.00}x{13:0.00} m, score {14:0.00}",
                    i, light.transform.parent != null ? light.transform.parent.name : light.name, CasterName(caster), foot, dist, dir.x, dir.y, len, h,
                    (head - foot).magnitude, len * h, alpha, bmax.x - bmin.x, bmax.y - bmin.y, sys.SlotScore(i), lay, head.x - foot.x, head.y - foot.y));
                shown++;
            }
            Note($"  lamp shadows active {sys.ActiveShadowCount} (pool {sys.PoolSize}); in this room {shown}");
        }

        private static string CasterName(ILampShadowCaster c) => c is Component k ? Path(k.transform) : c.ToString();

        private static IEnumerable<Renderer> SunShadeRenderers()
        {
            var seen = new HashSet<Renderer>();
            FieldInfo fs = typeof(SpriteShadow).GetField("_shadow", BindingFlags.NonPublic | BindingFlags.Instance);
            FieldInfo fp = typeof(SpriteShadow).GetField("_pool", BindingFlags.NonPublic | BindingFlags.Instance);
            foreach (SpriteShadow s in Object.FindObjectsByType<SpriteShadow>(FindObjectsSortMode.None))
            {
                if (fs?.GetValue(s) is Renderer a && a != null && seen.Add(a)) yield return a;
                if (fp?.GetValue(s) is Renderer b && b != null && seen.Add(b)) yield return b;
            }
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (r != null && r.sortingOrder == SortingBands.SunShade && seen.Add(r)) yield return r;
        }

        private Rect RoomRect(BuildingInterior b)
        {
            SpriteRenderer room = b.RoomRenderer;
            if (room != null && room.sprite != null)
            {
                Bounds bb = room.bounds;
                return new Rect(bb.min.x, bb.min.y, bb.size.x, bb.size.y);
            }
            Vector2[] c = b.Footprint.Corners();
            Vector2 lo = c[0], hi = c[0];
            foreach (Vector2 v in c) { lo = Vector2.Min(lo, v); hi = Vector2.Max(hi, v); }
            return new Rect(lo.x, lo.y, hi.x - lo.x, hi.y - lo.y + 3f);
        }

        private RectInt ScreenRect(Rect world)
        {
            UnityEngine.Camera cam = _stage.Camera;
            Vector3 a = cam.WorldToScreenPoint(new Vector3(world.xMin, world.yMin, 0f));
            Vector3 b = cam.WorldToScreenPoint(new Vector3(world.xMax, world.yMax, 0f));
            int x0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.x, b.x)), 0, W), x1 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.x, b.x)), 0, W);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.y, b.y)), 0, H), y1 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.y, b.y)), 0, H);
            Note($"  room rect (screen px, bottom-left origin) x {x0}-{x1} y {y0}-{y1}");
            return new RectInt(x0, y0, x1 - x0, y1 - y0);
        }

        private void LogInteriors()
        {
            foreach (BuildingInterior b in Object.FindObjectsByType<BuildingInterior>(FindObjectsSortMode.None))
                Note($"interior {Path(b.transform)} centre {b.Footprint.Centre} door {b.DoorWorld} room {(b.RoomRenderer != null ? b.RoomRenderer.name : "-")} mesh {(b.DwellingMesh != null ? b.DwellingMesh.name : "-")}");
        }

        private BuildingInterior PickHouse()
        {
            string want = System.Environment.GetEnvironmentVariable("HH_PROBE_HOUSE");
            string[] keys = string.IsNullOrEmpty(want) ? new[] { "ginny", "sage", "saltbox", "farmhouse", "cottage", "house" } : new[] { want.ToLowerInvariant() };
            var all = Object.FindObjectsByType<BuildingInterior>(FindObjectsSortMode.None);
            foreach (string k in keys)
                foreach (BuildingInterior b in all)
                    if (Path(b.transform).ToLowerInvariant().Contains(k)) return b;
            return null;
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
            yield return SeekHour(12f, 60);
        }

        private double At(float hour) => (Day + hour / 24.0) * _spd;

        private IEnumerator SeekHour(float hour, int frames)
        {
            _clock.SeekTo(At(hour));
            for (int i = 0; i < frames; i++) { _clock.SeekTo(At(hour)); yield return null; }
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
            if (_anchor == null) _anchor = _stage.Track(new GameObject("ProbeAnchor"));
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
