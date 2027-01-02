using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// CAPTURE HARNESS, run by name only: boats of every size on open water in a light breeze, straight, turning and
    /// slowing to a stop, through the game's own camera at 32 pixels a metre and 24 frames a second; and what their wakes
    /// cost with twelve of them in view. <c>HH_WAKE_FILM</c> names the folder, <c>HH_WAKE_FILM_RUNS</c> the boats.
    /// </summary>
    public partial class WakeCentrePhotographPlayTests
    {
        sealed class HeldBreeze : IEnvironmentService, IWaveWindSource
        {
            readonly IEnvironmentService _real;
            readonly Vector2 _wind;
            readonly float _sight;   // 1 = clear, 0 = thick fog; rain comes with a middling one and a running sea
            public HeldBreeze(IEnvironmentService real, Vector2 wind, float sight = 1f) { _real = real; _wind = wind; _sight = sight; }
            public WaveWindSample WaveWindAt(double t) => new WaveWindSample(_wind, WeatherModel.SeaState01(_wind.magnitude));
            public int WorldSeed => _real.WorldSeed;
            public WeatherSeeds WeatherSeeds => _real.WeatherSeeds;
            public TideProfile ActiveTideProfile { get => _real.ActiveTideProfile; set => _real.ActiveTideProfile = value; }
            public EnvironmentSample Sample()
            {
                float sea = WeatherModel.SeaState01(_wind.magnitude);
                return new EnvironmentSample(_wind, Vector2.zero, 0f, (SeaState)Mathf.FloorToInt(sea * (int)SeaState.Storm + 0.001f), _sight, sea);
            }
            public float TideHeightAt(double totalSeconds) => 0f;
            public float WaterLevelAt(double totalSeconds) => 0f;
        }

        const int FilmFps = 24, FilmHigh = 480, FilmWide = 864;
        const float FilmBreeze = 3f, FilmHour = 13f, FilmWarmUp = 9f;

        sealed class FilmRun
        {
            public string Name, Boat;
            public float Speed, Turn;                       // metres and degrees a second
            public float Straight, Turning, Slowing, Still;   // seconds
            public float Seconds => Straight + Turning + Slowing + Still;
            public float SpeedAt(float t) => t < Straight + Turning ? Speed : Slowing <= 0f ? Speed : Speed * Mathf.Clamp01(1f - (t - Straight - Turning) / Slowing);
            public float TurnAt(float t) => t > Straight && t < Straight + Turning ? Turn : 0f;
        }

        static readonly FilmRun[] FilmRuns =
        {
            new FilmRun { Name = "ferry", Boat = "CoastGuardLifeboat", Speed = 3.6f, Turn = 13f, Straight = 3f, Turning = 5f, Slowing = 4f, Still = 2f },
            new FilmRun { Name = "cape", Boat = "CapeIslander", Speed = 4.5f, Turn = 16f, Straight = 3f, Turning = 4f },
            new FilmRun { Name = "outboard", Boat = "ConsoleSkiff", Speed = 7f, Turn = 24f, Straight = 3f, Turning = 4f },
            new FilmRun { Name = "punt", Boat = "Punt", Speed = 4f, Turn = 24f, Straight = 3f, Turning = 4f },
            new FilmRun { Name = "outdory", Boat = "DoryOutboard", Speed = 3.5f, Turn = 24f, Straight = 3f, Turning = 4f },
            new FilmRun { Name = "sloop", Boat = "Sloop30", Speed = 3f, Turn = 14f, Straight = 3f, Turning = 4f },
            new FilmRun { Name = "dory", Boat = "Dory", Speed = 1.1f, Turn = 14f, Straight = 3f, Turning = 4f },
        };

        /// <summary>The picture the game's own camera drew last frame. A render asked for here would come before the
        /// boats lay their foam, and the frame's own render would then lay none.</summary>
        void Shown(Texture2D into)
        {
            var read = new Texture2D(_w, _h, TextureFormat.RGBAFloat, false, true);
            RenderTexture was = RenderTexture.active;
            RenderTexture.active = _rt;
            read.ReadPixels(new Rect(0, 0, _w, _h), 0, 0);
            RenderTexture.active = was;
            Color[] px = read.GetPixels();
            for (int i = 0; i < px.Length; i++)
            {
                Color c = new Color(Mathf.Clamp01(px[i].r), Mathf.Clamp01(px[i].g), Mathf.Clamp01(px[i].b)).gamma;
                c.a = 1f;
                px[i] = c;
            }
            into.SetPixels(px);
            into.Apply();
            Object.DestroyImmediate(read);
        }

        /// <summary>The wake as it was: the four newer dials at 0 are the older arithmetic.</summary>
        void OldWake() => EditHullWaves((ref HullWaveSettings w) =>
        {
            w.MotorVTrailCover = 0f; w.MotorVTrailFan = 0f; w.MotorVWavelengthPerMetreLength = 0f; w.FoamFlecks = 0f; w.MotorVCrestFoam = 0f;
        });

        static Vector2 WayOf(float headingDeg) => new Vector2(Mathf.Sin(headingDeg * Mathf.Deg2Rad), Mathf.Cos(headingDeg * Mathf.Deg2Rad));

        /// <summary>A start from which the whole way lies in water deeper than three metres, well inside the region.</summary>
        static Vector2 OpenWater(FilmRun run, float heading, float clear)
        {
            Rect region = GameServices.CurrentRegionBounds;
            ITidalTerrain ground = GameServices.TidalTerrain;
            float best = float.MaxValue;
            Vector2 at = region.center;
            for (float x = region.xMin + 25f; x < region.xMax - 25f; x += 8f)
                for (float y = region.yMin + 20f; y < region.yMax - 20f; y += 8f)
                {
                    float highest = float.MinValue, way = heading;
                    var p = new Vector2(x, y);
                    for (float t = -FilmWarmUp; t < run.Seconds && highest < best; t += 0.5f)
                    {
                        way += run.TurnAt(t) * 0.5f;
                        p += WayOf(way) * run.SpeedAt(t) * 0.5f;
                        if (!region.Contains(p) || p.x < region.xMin + 20f || p.x > region.xMax - 20f || p.y < region.yMin + 12f || p.y > region.yMax - 12f) { highest = float.MaxValue; break; }
                        for (int a = 0; a < 4; a++) highest = Mathf.Max(highest, ground.ElevationAt(p + WayOf(a * 90f) * clear));
                    }
                    if (highest < best) { best = highest; at = new Vector2(x, y); }
                }
            Debug.Log($"[wake-film] {run.Name}: from {at:F0}, the shallowest on her way {best:0.0} m");
            Assert.Less(best, -1.5f, "no open water for her");
            return at;
        }

        Spawned Launch(string name, string boat, Vector2 at, float heading)
        {
            BoatHullDef hull = LoadAsset<BoatHullDef>($"Assets/_Project/Data/Boats/{boat}.asset");
            Spawned she = Spawn(name, hull, hull.Visual, false, new Leg("way", heading, 0f), at, hull.Propulsion);
            bool rowed = hull.Propulsion == PropulsionType.Oars;
            she.Boat.enabled = rowed;
            she.Rb.simulated = false;
            if (rowed) she.Boat.SetOarInput(1f, 1f, false);
            HullsUnderSail.Set(she.Go, hull.Propulsion == PropulsionType.Sail);   // her rig is not worked here
            return she;
        }

        static void Carry(Spawned she, ref float heading, float speed, float turn, float dt)
        {
            heading += turn * dt;
            Vector2 way = WayOf(heading);
            she.Go.transform.rotation = Quaternion.Euler(0f, 0f, -heading);
            she.Go.transform.position += (Vector3)(way * speed * dt);
            she.Rb.linearVelocity = way * speed;
        }

        [UnityTest, Timeout(7200000), Explicit("capture harness: the wakes of boats of every size; run by name only")]
        public IEnumerator ZzWakeFilm()
        {
            RequireAGraphicsDevice();
            string root = System.Environment.GetEnvironmentVariable("HH_WAKE_FILM");
            if (string.IsNullOrEmpty(root)) Assert.Ignore("SKIPPED: set HH_WAKE_FILM to a folder.");
            float Asked(string name, float otherwise) => float.TryParse(System.Environment.GetEnvironmentVariable(name), NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : otherwise;
            float breeze = Asked("HH_WAKE_WIND", FilmBreeze), hour = Asked("HH_WAKE_HOUR", FilmHour), sight = Asked("HH_WAKE_SIGHT", 1f);
            string only = System.Environment.GetEnvironmentVariable("HH_WAKE_FILM_RUNS") ?? "";
            IGameClock clock = null;
            IEnvironmentService own = null;
            float captureWas = Time.captureDeltaTime;
            yield return AtSea();
            clock = GameServices.Clock;
            own = GameServices.Environment;
            try
            {
                string looks = System.Environment.GetEnvironmentVariable("HH_WAKE_LOOKS") ?? "new";
                foreach (string dressed in looks.Split(';'))
                foreach (FilmRun run in FilmRuns)
                {
                    RestoreHullWaves();
                    if (dressed == "old") OldWake();
                    if (only.Length > 0 && !(";" + only + ";").Contains(";" + run.Name + ";")) continue;
                    GameServices.Environment = new HeldBreeze(own, WayOf(200f) * breeze, sight);
                    Time.captureDeltaTime = 1f / FilmFps;
                    yield return SetHour(hour);
                    clock.IsPaused = false; clock.IsHeld = true; clock.TimeScale = 1f; Time.timeScale = 1f;
                    float heading = 58f;
                    string dir = Path.Combine(root + "-" + dressed, run.Name);
                    Directory.CreateDirectory(dir);
                    Spawned she = Launch("film-" + run.Name, run.Boat, OpenWater(run, heading, 12f), heading);
                    float astern = Mathf.Lerp(1.5f, 5f, Mathf.InverseLerp(4f, 14f, 2f * she.SternOffset));
                    Vector2 look = (Vector2)she.Go.transform.position - WayOf(heading) * astern;
                    yield return FrameOn(she.Go.transform, new Bounds(look, new Vector3(FilmWide / 32f, FilmHigh / 32f, 0f)), FilmHigh, FilmWide);
                    int shot = 0;
                    for (int f = -(int)(FilmWarmUp * FilmFps); f < run.Seconds * FilmFps; f++)
                    {
                        float t = f / (float)FilmFps;
                        Carry(she, ref heading, run.SpeedAt(t), run.TurnAt(t), 1f / FilmFps);
                        Vector2 wants = (Vector2)she.Go.transform.position - WayOf(heading) * (astern * run.SpeedAt(t) / run.Speed);
                        look = f < 0 ? wants : Vector2.Lerp(look, wants, 0.08f) + WayOf(heading) * (run.SpeedAt(t) / FilmFps * 0.92f);
                        _cam.orthographicSize = FilmHigh / 64f;
                        _cam.transform.position = new Vector3(Mathf.Round(look.x * 32f) / 32f, Mathf.Round(look.y * 32f) / 32f, _cam.transform.position.z);
                        yield return null;
                        if (f < 0) continue;
                        var tex = new Texture2D(_w, _h, TextureFormat.RGBA32, false);
                        Shown(tex);
                        File.WriteAllBytes(Path.Combine(dir, $"{shot++:0000}.png"), tex.EncodeToPNG());
                        Object.DestroyImmediate(tex);
                    }
                    HullWaveField field = HullWaves.Field;
                    Debug.Log($"[wake-film] {run.Name}: {run.Boat}, {shot} pictures, {2f * she.SternOffset:0.0} m long, half her band {she.BandHalfWidth:0.00} m, stern at {(she.Injector != null ? she.Injector.EmissionStern : default):F1}, {field?.Count ?? -1} waves");
                    _spawned.Remove(she.Go);
                    Object.Destroy(she.Go);
                    Time.captureDeltaTime = 0.5f;
                    for (int i = 0; i < 80; i++) yield return null;
                }
            }
            finally
            {
                GameServices.Environment = own;
                RestoreHullWaves();
                Time.captureDeltaTime = captureWas;
                clock.IsHeld = false;
            }
        }

        IEnumerator AtSea()
        {
            _v24LoadedIntro = true;   // the cleanup unloads St Peters only when this says a case loaded it
            yield return LoadRegion("StPeters");
            GameServices.OpeningCinematicRunning = false;
        }

        /// <summary>Twelve boats going round in view: a frame, and a frame drawn and read back, with their wakes and without.</summary>
        [UnityTest, Timeout(3600000), Explicit("measurement: what twelve wakes cost; run by name only")]
        public IEnumerator ZzWakeCostOfTwelve()
        {
            RequireAGraphicsDevice();
            yield return AtSea();
            IGameClock clock = GameServices.Clock;
            IEnvironmentService own = GameServices.Environment;
            var round = new FilmRun { Name = "twelve", Speed = 4f, Turn = 24f, Straight = 0f, Turning = 15f };
            Vector2 middle = OpenWater(round, 58f, 14f);
            try
            {
                GameServices.Environment = new HeldBreeze(own, WayOf(200f) * FilmBreeze);
                yield return SetHour(FilmHour);
                clock.IsPaused = false; clock.IsHeld = true; clock.TimeScale = 1f; Time.timeScale = 1f;
                string[] kinds = { "CoastGuardLifeboat", "CapeIslander", "ConsoleSkiff", "Punt", "Sloop30", "Dory" };
                var fleet = new List<Spawned>();
                var ways = new float[12];
                for (int i = 0; i < 12; i++)
                {
                    ways[i] = i * 30f;
                    fleet.Add(Launch("twelve-" + i, kinds[i % kinds.Length], middle + new Vector2(-10.5f + 7f * (i % 4), -7f + 7f * (i / 4)), ways[i]));
                }
                yield return FrameOn(fleet[0].Go.transform, new Bounds(middle, new Vector3(30f, 16.875f, 0f)), 1080, 1920);
                var frames = new List<float>();
                var drawn = new List<float>();
                var watch = new System.Diagnostics.Stopwatch();
                IEnumerator Go(int count, bool counted)
                {
                    for (int f = 0; f < count; f++)
                    {
                        float dt = Mathf.Min(Time.deltaTime, 0.05f);
                        for (int i = 0; i < 12; i++) Carry(fleet[i], ref ways[i], i % 6 == 5 ? 1f : 2.5f, 45f, dt);
                        _cam.orthographicSize = 8.4375f;
                        _cam.transform.position = new Vector3(middle.x, middle.y, _cam.transform.position.z);
                        yield return null;
                        if (!counted) continue;
                        frames.Add(Time.unscaledDeltaTime * 1000f);
                        if (f % 10 != 0) continue;
                        watch.Restart();
                        _cam.Render();
                        var one = new Texture2D(1, 1, TextureFormat.RGBAFloat, false, true);
                        RenderTexture was = RenderTexture.active;
                        RenderTexture.active = _rt;
                        one.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);   // waits until it is drawn
                        RenderTexture.active = was;
                        drawn.Add((float)watch.Elapsed.TotalMilliseconds);
                        Object.DestroyImmediate(one);
                        yield return null;   // the frame that paid for it is not counted
                    }
                }
                static string Say(List<float> all)
                {
                    all.Sort();
                    return string.Format(CultureInfo.InvariantCulture, "middle {0:0.00}, slowest twentieth {1:0.00} ms", all[all.Count / 2], all[(int)(all.Count * 0.95f)]);
                }
                yield return Go(700, false);
                string[] arms = (System.Environment.GetEnvironmentVariable("HH_WAKE_ARMS") ?? "new;old;none").Split(';');
                for (int round12 = 0; round12 < 5; round12++)
                    foreach (string arm in arms)
                    {
                        RestoreHullWaves();
                        if (arm == "old") OldWake();
                        if (arm == "nofan") EditHullWaves((ref HullWaveSettings w) => w.MotorVTrailFan = 0f);
                        if (arm == "shortwaves") EditHullWaves((ref HullWaveSettings w) => w.MotorVWavelengthPerMetreLength = 0f);
                        if (arm == "noflecks") EditHullWaves((ref HullWaveSettings w) => w.FoamFlecks = 0f);
                        foreach (Spawned she in fleet) if (she.Injector != null) she.Injector.enabled = arm != "none";
                        yield return Go(300, false);
                        frames.Clear(); drawn.Clear();
                        yield return Go(400, true);
                        Debug.Log($"[wake-cost] {arm}: a frame {Say(frames)}; drawn and waited for {Say(drawn)}; {HullWaves.Field?.Count ?? -1} waves");
                    }
            }
            finally
            {
                RestoreHullWaves();
                GameServices.Environment = own;
                clock.IsHeld = false;
            }
        }
    }
}
