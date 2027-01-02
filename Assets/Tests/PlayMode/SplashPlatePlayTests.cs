#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    // The sea breaking on each kind of thing, at a wind and a water chosen for the picture and held: everything else is
    // the game as it is played. Local evidence only.
    public partial class WharfBuildingPass2PlatePlayTests
    {
        /// <summary>The region's own weather, with the wind and the water held.</summary>
        sealed class HeldWeather : IEnvironmentService, IWaveWindSource
        {
            readonly IEnvironmentService _real;
            public Vector2 Wind;
            public Vector2? Waves;   // the wind that raised the sea, where it is another than the one of now
            public float Level;
            public WaveWindSample WaveWindAt(double t) { Vector2 by = Waves ?? Wind; return new WaveWindSample(by, WeatherModel.SeaState01(by.magnitude)); }
            public HeldWeather(IEnvironmentService real) { _real = real; }
            public int WorldSeed => _real.WorldSeed;
            public WeatherSeeds WeatherSeeds => _real.WeatherSeeds;
            public TideProfile ActiveTideProfile { get => _real.ActiveTideProfile; set => _real.ActiveTideProfile = value; }
            public EnvironmentSample Sample()
            {
                float sea = WeatherModel.SeaState01(Wind.magnitude);
                return new EnvironmentSample(Wind, Vector2.zero, Level, (SeaState)Mathf.FloorToInt(sea * (int)SeaState.Storm + 0.001f), 1f, sea);
            }
            public float TideHeightAt(double totalSeconds) => Level;
            public float WaterLevelAt(double totalSeconds) => Level;
        }

        const string SeaBoat = "CapeIslander";
        static readonly Vector2 Whelps = new Vector2(190f, -44f);
        static readonly Vector2 Stack = new Vector2(190f, -40f);
        const float Awash = -0.8f;   // most of the whelps stand between a metre and a half under and half a metre over the middle water
        const float Low = -2.2f, Middle = 0f, High = 2.2f;
        const float Day = 13f, Dusk = 20.6f;
        HeldWeather _weather;
        IEnvironmentService _ownWeather;

        static Vector2 From(float bearing, float ms) => -new Vector2(Mathf.Sin(bearing * Mathf.Deg2Rad), Mathf.Cos(bearing * Mathf.Deg2Rad)) * ms;

        IEnumerator Hold(Vector2 wind, float level, float hour)
        {
            if (_weather == null) { _ownWeather = GameServices.Environment; _weather = new HeldWeather(_ownWeather); }
            _weather.Wind = wind; _weather.Waves = null; _weather.Level = level;
            GameServices.Environment = _weather;
            yield return PinTheHour(3 * 24 + hour, 3f);
        }

        void LetGo()
        {
            if (_weather != null && ReferenceEquals(GameServices.Environment, _weather)) GameServices.Environment = _ownWeather;
            _weather = null;
        }

        float _open;   // the bearing a place lies most open to

        /// <summary>From which side does the sea run at a place? Tried all round.</summary>
        IEnumerator OpenSide(Vector2 at, float level, float hour, float offIt = 0f)
        {
            float best = -1f;
            string said = "";
            for (float bearing = 0f; bearing < 360f; bearing += 45f)
            {
                yield return Hold(From(bearing, 15f), level, hour);
                yield return FrameOn(OnTheHalfMetre(at), 17f);
                yield return RunFor(0.3f);
                float open = GameServices.FetchEnvelopeAt(at - From(bearing, 1f).normalized * offIt);
                said += $" {bearing:0}:{open:0.00}";
                if (open > best) { best = open; _open = bearing; }
            }
            Debug.Log($"[Splash] at {at} the sea from{said}");
        }

        /// <summary>How high the sea is thrown at a wharf and how high its edge stands, with the shelter and the waves that
        /// are there: three waters, three winds.</summary>
        IEnumerator Table(string place, Vector2 sea, float bearing)
        {
            foreach (float level in new[] { Low, Middle, High })
                foreach (float ms in new[] { 6f, 10f, 16f })
                {
                    yield return Hold(From(bearing, ms), level, Day);
                    yield return RunFor(1f);
                    Vector2 edge = sea;
                    IStruckDeck deck = null;
                    float high = 0f;
                    while (edge.y < sea.y + 20f && !(StandableSurfaces.TryGetStruckDeckNow(edge, out deck, out high) && deck != null)) edge.y += 0.1f;
                    if (deck == null) { Debug.Log($"[SplashTable] {place}: no deck above {sea}"); yield break; }
                    float crest = SharedWaveField.TryGet(out WaveTrains trains) ? trains.TotalAmplitude * 1.5f * 0.95f : 0f, open = GameServices.FetchEnvelopeAt(edge + new Vector2(0f, -0.7f));
                    float thrown = SplashMath.Throw(GameServices.Splash, crest * open, 2.35f * crest * open, 1.1f), stands = SplashMath.Freeboard(high, level, deck.DrawnEdgeY(edge), deck.DrawnWaterY(edge, level));
                    Debug.Log($"[SplashTable] {place} | water {level:0.0} | {ms:0} m/s | open {open:0.00} | crest {crest:0.00} | thrown {thrown:0.0} | deck above water {high - level:0.0} | as drawn {stands:0.0} | over {thrown - stands:0.0}");
                }
        }

        /// <summary>The frame with it and without it, turn about, and what its own step takes and allocates.</summary>
        IEnumerator Measure(GaleSpray spray, Vector2 at, float tall)
        {
            yield return FrameOn(OnTheHalfMetre(at), tall);
            int vsync = QualitySettings.vSyncCount, rate = Application.targetFrameRate;
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            var watch = new System.Diagnostics.Stopwatch();
            try
            {
                yield return RunFor(4f);
                for (int block = 0; block < 6; block++)
                {
                    bool on = block % 2 == 0;
                    spray.enabled = on;
                    yield return RunFor(on ? 14f : 3f);   // switched on it learns the region afresh: that is measured by itself
                    var all = new List<double>(300);
                    int most = 0;
                    for (int f = 0; f < 300; f++)
                    {
                        watch.Restart();
                        yield return null;
                        all.Add(watch.Elapsed.TotalMilliseconds);
                        most = Mathf.Max(most, spray.Alive);
                    }
                    all.Sort();
                    Debug.Log($"[SplashFrame] {(on ? "with" : "without")}: middle {all[150]:0.00} ms, slowest twentieth {all[285]:0.00} ms, most in the air {most}");
                }
                spray.enabled = false;
                spray.Tick(0.016f);
                var own = new List<double>(600);
                long bytes = 0;
                int peak = 0, struck = spray.StrikeCount;
                for (int f = 0; f < 600; f++)
                {
                    yield return null;
                    long before = System.GC.GetAllocatedBytesForCurrentThread();
                    int swept = System.GC.CollectionCount(0), born = spray.StrikeCount;
                    watch.Restart();
                    spray.Tick(Time.deltaTime);
                    own.Add(watch.Elapsed.TotalMilliseconds);
                    if (own[f] > 4.0) Debug.Log($"[SplashFrame] long step {own[f]:0.0} ms at frame {f}: {System.GC.CollectionCount(0) - swept} memory sweeps in it, {spray.StrikeCount - born} strikes, {spray.Alive} in the air, {Time.deltaTime * 1000f:0} ms since the last");
                    if (f > 60) bytes += System.GC.GetAllocatedBytesForCurrentThread() - before;
                    peak = Mathf.Max(peak, spray.Alive);
                }
                own.Sort();
                Debug.Log($"[SplashFrame] its own step: middle {own[300]:0.000} ms, slowest twentieth {own[570]:0.000} ms, longest {own[599]:0.000}, {own[598]:0.000}, {own[597]:0.000} ms; {bytes} bytes in 540 frames; most in the air {peak} of {GameServices.GaleLook.StreakCount}; {spray.StrikeCount - struck} strikes");
            }
            finally { spray.enabled = true; QualitySettings.vSyncCount = vsync; Application.targetFrameRate = rate; }
        }

        /// <summary>From the moment something is well struck there; after ten seconds, as it is.</summary>
        IEnumerator Struck(GaleSpray spray, int atLeast)
        {
            for (float t = Time.time; Time.time < t + 10f && spray.Alive < atLeast;) yield return null;
            yield return RunFor(0.12f);
        }

        IEnumerator Shoot(string dir, string name, Vector2 at, float tall, GaleSpray spray, int frames = 2, int atLeast = 45)
        {
            yield return FrameOn(OnTheHalfMetre(at), tall);
            yield return ShadersReady();
            yield return RunFor(3f);
            yield return Struck(spray, atLeast);
            for (int k = 0; k < frames; k++)
            {
                WriteWindFrame(Path.Combine(dir, $"{name}_{k}.png"));
                yield return RunFor(0.35f);
            }
            Debug.Log($"[Splash] {name}: {_weather.Wind.magnitude:0.0} m/s, water {_weather.Level:0.0}, alive {spray.Alive}, places {spray.PlaceCount}, rocks {spray.RockCount}, hulls {spray.HullCount}, " +
                      $"buoys {StruckFloats.Count}; struck at {spray.StruckAt}, thrown {spray.StruckThrow:0.00}, edge {spray.StruckFreeboard:0.00}, shelter {GameServices.FetchEnvelopeAt(spray.StruckAt):0.00}");
            GameServices.Clock.TimeScale = 0f;
        }

        /// <summary>Over to another region as play goes there: they have no play camera of their own.</summary>
        IEnumerator Cross(string scene)
        {
            var loader = Object.FindAnyObjectByType<HiddenHarbours.World.RegionSceneLoader>();
            Assert.IsNotNull(loader, "St Peters has no region loader");
            GameConfig config = GameServices.Config; IGameClock clock = GameServices.Clock;
            IEnvironmentService sea = GameServices.Environment; IWallet wallet = GameServices.Wallet;
            Time.timeScale = 1f;
            // A region's loader knows only its neighbours, so it is handed the region itself.
            Assert.IsTrue(loader.Travel(UnityEditor.AssetDatabase.LoadAssetAtPath<HiddenHarbours.World.RegionDef>("Assets/_Project/Data/Regions/" + scene + ".asset")), "the game declined the crossing");
            for (int k = 0; k < 3600 && SceneManager.GetActiveScene().name != scene; k++) yield return null;
            Assert.AreEqual(scene, SceneManager.GetActiveScene().name, "the crossing never came to an end");
            for (int k = 0; k < 30; k++) yield return null;
            GameServices.Config = config; GameServices.Clock = clock; GameServices.Environment = sea; GameServices.Wallet = wallet;
        }
        static string SplashDir()
        {
            string dir = System.Environment.GetEnvironmentVariable(WindPlatesVariable);
            if (string.IsNullOrEmpty(dir)) Assert.Ignore($"SKIPPED: set {WindPlatesVariable} to a folder to shoot the sea on what stands in it.");
            Directory.CreateDirectory(dir);
            return dir;
        }

        /// <summary>The player's own boat out on open water, the wheel held to a heading, the camera with her.</summary>
        IEnumerator UnderWay(BoatController boat, float heading, float throttle, float seconds, System.Action each = null)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float now = Mathf.Repeat(-boat.transform.eulerAngles.z, 360f);
                boat.SetControl(throttle, Mathf.Clamp(Mathf.DeltaAngle(now, heading) / 12f, -1f, 1f));
                if (_anchor != null) _anchor.transform.position = boat.transform.position;
                yield return null;
                each?.Invoke();
            }
        }

        /// <summary>The boat the picture asks for, and the camera on her: the wheel has its own idea of both.</summary>
        IEnumerator WithHer(BoatController boat, float tall)
        {
            Time.timeScale = 1f;
            GameServices.Clock.TimeScale = 1f;
            var want = UnityEditor.AssetDatabase.LoadAssetAtPath<BoatHullDef>("Assets/_Project/Data/Boats/" + SeaBoat + ".asset");
            for (int k = 0; k < 240; k++)
            {
                if (k % 60 == 10 && boat.Hull != want) boat.GetComponent<DevBoatPicker>().Show(want);
                _anchor.transform.position = boat.transform.position;
                _follow.Target = _anchor.transform;
                _follow.SetFraming(tall, 0f);
                yield return null;
            }
            var tank = boat.GetComponent<BoatFuelTank>();
            if (tank != null) tank.SetLitres(tank.CapacityLitres);   // hers, not the last boat's
            Debug.Log($"[Splash] at the wheel of {boat.Hull?.name}, on: {boat.enabled}, camera {_cam.orthographicSize * 2f:0.0} m tall");
        }

        static BoatController PutToSea(Vector2 at, float heading)
        {
            var boat = Object.FindAnyObjectByType<DevBoatPicker>(FindObjectsInactive.Include).GetComponent<BoatController>();
            boat.gameObject.SetActive(true);
            var controls = Object.FindAnyObjectByType<HiddenHarbours.Player.ControlSwitcher>();
            foreach (string step in boat.enabled ? new string[0] : new[] { "BoardDeck", "TakeHelm" })
                typeof(HiddenHarbours.Player.ControlSwitcher).GetMethod(step, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(controls, null);
            var input = boat.GetComponent<DevBoatInput>();
            if (input != null) input.enabled = false;   // the wheel is held here
            var tank = boat.GetComponent<BoatFuelTank>();
            if (tank != null) tank.SetLitres(tank.CapacityLitres);
            boat.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, -heading));
            Physics2D.SyncTransforms();
            return boat;
        }

        [UnityTest, Timeout(3600000)]
        public IEnumerator Splash_Boats()
        {
            RequireAGraphicsDevice();
            string dir = SplashDir();
            yield return LoadRegion(StPeters);
            EnsureTheFollow();
            _look = "splash";
            float tall = CameraFollow.WorldHeightAtZoom(PlateHeightPx, 2, 32);
            var spray = Resources.FindObjectsOfTypeAll<GaleSpray>()[0];
            try
            {
                foreach (var moored in Object.FindObjectsByType<MooredBoat>(FindObjectsInactive.Exclude))
                {
                    Vector2 at = moored.transform.position;
                    yield return Hold(From(135f, 15f), Middle, Day);
                    yield return FrameOn(OnTheHalfMetre(at), tall);
                    yield return RunFor(2f);
                    for (int k = 0; k < 24; k++)
                    {
                        yield return RunFor(0.3f);
                        if (k % 4 != 0) continue;
                        string hulls = "";
                        for (int i = 0; i < spray.HullCount; i++) hulls += $" {spray.HullAt(i)} way {spray.HullWay(i).magnitude:0.00}";
                        Debug.Log($"[Splash] {moored.name} at {at}: alive {spray.Alive}, hull throw {spray.HullThrow:0.00}, hulls{hulls}; injectors {Object.FindObjectsByType<FoamInjector>(FindObjectsSortMode.None).Length}");
                        WriteWindFrame(Path.Combine(dir, $"hull_{moored.name}_{k:00}.png"));
                    }
                }
                foreach (float ms in new[] { 7f, 14f })
                {
                    yield return Hold(From(135f, ms), Middle, Day);
                    var boat = PutToSea(new Vector2(300f, -118f), 135f);
                    yield return WithHer(boat, tall);
                    Time.timeScale = 1f;
                    yield return UnderWay(boat, 135f, 1f, 25f);
                    for (int k = 0; k < 4; k++)
                    {
                        yield return UnderWay(boat, 135f, 1f, 0.6f);
                        Debug.Log($"[Splash] under way {ms}: {boat.Hull?.name} at {(Vector2)boat.transform.position}, {boat.Velocity.magnitude:0.0} m/s, alive {spray.Alive}, throw {spray.HullThrow:0.00}, hulls {spray.HullCount}");
                        WriteWindFrame(Path.Combine(dir, $"way_{ms:0}_{k}.png"));
                    }
                    boat.SetControl(0f, 0f);
                }
            }
            finally { LetGo(); Time.timeScale = 1f; }
        }
        /// <summary>The film, at the speed it is played: the pier at two waters, a dusk, rocks, a boat lying, a boat under
        /// way in a moderate sea and in a blow, and a mark.</summary>
        [UnityTest, Timeout(3600000)]
        public IEnumerator Splash_Film() => Film("film", whole: true);

        /// <summary>The lamp on the pier that stands nearest to its weather side.</summary>
        static Vector2 PierLamp(Vector2 pier)
        {
            SceneLight best = null;
            foreach (var lamp in Object.FindObjectsByType<SceneLight>(FindObjectsInactive.Exclude))
                if (!lamp.Indoor && lamp.Shape == SceneLight.LightShape.Radial && lamp.LampHeightMeters > 0f
                    && (best == null || (lamp.WorldOrigin - pier).sqrMagnitude < (best.WorldOrigin - pier).sqrMagnitude)) best = lamp;
            Assert.IsNotNull(best, "no lamp on the pier");
            Debug.Log($"[Splash] the pier's lamp: {best.name} at {best.WorldOrigin}, {best.LampHeightMeters:0.0} m up, reach {best.ReachMetres:0.0}");
            return best.WorldOrigin;
        }

        /// <summary>By the pier's lamp at nine and at eleven, and what it all costs: coming in, in a light wind, in the gale.</summary>
        [UnityTest, Timeout(3600000)]
        public IEnumerator Splash_LampAndCost()
        {
            RequireAGraphicsDevice();
            string dir = SplashDir();
            yield return LoadRegion(StPeters);
            EnsureTheFollow();
            _look = "splash";
            float tall = CameraFollow.WorldHeightAtZoom(PlateHeightPx, 2, 32);
            var spray = Resources.FindObjectsOfTypeAll<GaleSpray>()[0];
            var pier = new Vector2(208f, -1f);
            Vector2 lamp = PierLamp(pier);
            try
            {
                foreach (float hour in new[] { 21f, 23f })
                    foreach (var water in new[] { ("low", Low), ("high", High) })
                    {
                        yield return Hold(From(160f, 15f), water.Item2, hour);
                        yield return Shoot(dir, $"lamp_{hour:0}_{water.Item1}", lamp + new Vector2(0f, -2f), tall, spray, 3, 30);
                    }
                yield return Hold(From(160f, 15f), Middle, Day);
                yield return FrameOn(OnTheHalfMetre(pier), tall);
                GameServices.Clock.TimeScale = 1f; Time.timeScale = 1f;
                // As if the region had this moment come in.
                spray.enabled = false;
                spray.enabled = true;
                spray.enabled = false;
                var watch = new System.Diagnostics.Stopwatch();
                var took = new List<double>();
                int knows = -1;
                for (int f = 0; f < 1200; f++)
                {
                    yield return null;
                    watch.Restart();
                    spray.Tick(Time.deltaTime);
                    took.Add(watch.Elapsed.TotalMilliseconds);
                    if (knows < 0 && spray.KnowsTheThings) knows = f;
                }
                int at = 0;
                for (int f = 1; f < took.Count; f++) if (took[f] > took[at]) at = f;
                took.Sort();
                Debug.Log($"[SplashFrame] coming in: longest step {took[1199]:0.00} ms (frame {at}), next {took[1198]:0.00}, {took[1197]:0.00}, middle {took[600]:0.00}; all known after {knows} frames, {spray.RockCount} rocks");
                spray.enabled = true;
                foreach (float ms in new[] { 4f, 15f })
                {
                    yield return Hold(From(160f, ms), Middle, Day);
                    GameServices.Clock.TimeScale = 1f;
                    Debug.Log($"[SplashFrame] at {ms:0} m/s");
                    yield return Measure(spray, pier, tall);
                }
                yield return Hold(From(160f, 4f), Middle, Day);
                GameServices.Clock.TimeScale = 1f;
                Debug.Log("[SplashFrame] at 4 m/s, inland");
                yield return Measure(spray, new Vector2(150f, 60f), tall);
            }
            finally { LetGo(); Time.timeScale = 1f; }
        }

        /// <summary>A quarter of a minute of it: the crest along the posts at low water, the rocks, by the lamp at night, and a boat
        /// under way in a moderate sea.</summary>
        [UnityTest, Timeout(3600000)]
        public IEnumerator Splash_ShortFilm() => Film("short", whole: false);

        IEnumerator Film(string folder, bool whole)
        {
            RequireAGraphicsDevice();
            string dir = Path.Combine(SplashDir(), folder);
            Directory.CreateDirectory(dir);
            yield return LoadRegion(StPeters);
            EnsureTheFollow();
            _look = "splash";
            float tall = CameraFollow.WorldHeightAtZoom(PlateHeightPx, 2, 32);
            var pier = new Vector2(208f, -1f);
            Vector2 whelps = Whelps;
            Vector2 lying = default, mark = default;
            foreach (var b in Object.FindObjectsByType<MooredBoat>(FindObjectsInactive.Exclude)) { lying = b.transform.position; break; }
            foreach (var b in Object.FindObjectsByType<BuoyWaveVisual>(FindObjectsInactive.Exclude)) if (b.name.EndsWith("bar_gut.s0")) mark = b.transform.position;
            int frame = 0;
            try
            {
                foreach (var cut in !whole ? new (Vector2 At, float Bearing, float Ms, float Level, float Hour, float Seconds)[]
                {
                    (pier, 160f, 15f, Low, Day, 6f), (whelps, 160f, 15f, Awash, Day, 3f), (PierLamp(pier) + new Vector2(0f, -2f), 160f, 15f, Middle, 23f, 3f), (default, 135f, 7f, Middle, Day, 4f),
                } : new (Vector2 At, float Bearing, float Ms, float Level, float Hour, float Seconds)[]
                {
                    (pier, 160f, 7f, Low, Day, 4f), (pier, 160f, 15f, Low, Day, 5f), (pier, 160f, 15f, High, Day, 6f), (pier, 160f, 15f, Middle, Dusk, 4f),
                    (whelps, 160f, 15f, Awash, Day, 4f), (lying, 160f, 15f, Middle, Day, 5f), (mark, 160f, 14f, Middle, Dusk, 3f),
                    (default, 135f, 7f, Middle, Day, 4f), (default, 135f, 14f, Middle, Day, 4f),
                })
                {
                    Time.captureFramerate = 0;
                    yield return Hold(From(cut.Bearing, cut.Ms), cut.Level, cut.Hour);
                    BoatController boat = cut.At == default ? PutToSea(new Vector2(300f, -118f), 150f) : null;
                    if (boat != null) yield return WithHer(boat, tall); else yield return FrameOn(OnTheHalfMetre(cut.At), tall);
                    yield return ShadersReady();
                    if (boat != null) { Time.timeScale = 1f; yield return UnderWay(boat, 150f, 1f, 25f); /* six tonnes take their time */ }
                    else yield return RunFor(4f);
                    Time.captureFramerate = 24;
                    Debug.Log($"[Splash] film: frame {frame} at {cut.At}, {cut.Ms} m/s, water {cut.Level}, hour {cut.Hour}, way {(boat != null ? boat.Velocity.magnitude : 0f):0.0}");
                    for (int f = 0; f < 24 * cut.Seconds; f++)
                    {
                        if (boat != null) yield return UnderWay(boat, 150f, 1f, 0.001f); else yield return null;
                        WriteWindFrame(Path.Combine(dir, $"{frame++:00000}.png"));
                    }
                    if (boat != null) boat.SetControl(0f, 0f);
                }
            }
            finally { LetGo(); Time.captureFramerate = 0; Time.timeScale = 1f; }
        }
        /// <summary>One wall, one rock, one hull, each in a low, a middle and a high sea under the SAME light wind, so that the
        /// waves alone make the difference; then the gale with its own wind. What stands under each cut is told in the log,
        /// and each strike with the wave it came from.</summary>
        [UnityTest, Timeout(3600000)]
        public IEnumerator Splash_ThreeSeas() => Seas("seas", hull: false);

        /// <summary>One wave after another on one ledge, three quarters of a minute long: is any of them the one before?</summary>
        [UnityTest, Timeout(3600000)]
        public IEnumerator Splash_WaveAfterWave()
        {
            RequireAGraphicsDevice();
            string dir = Path.Combine(SplashDir(), "waves");
            Directory.CreateDirectory(dir);
            yield return LoadRegion(StPeters);
            EnsureTheFollow();
            _look = "splash";
            int frame = 0;
            try
            {
                yield return OpenSide(Whelps, Awash, Day, 7f);
                yield return Hold(From(_open, 5f), Awash, Day);
                _weather.Waves = From(_open, 14f);
                yield return FrameOn(OnTheHalfMetre(new Vector2(195f, -39f)), CameraFollow.WorldHeightAtZoom(PlateHeightPx, 2, 32));
                yield return ShadersReady();
                yield return RunFor(3f);
                Time.captureFramerate = 24;
                for (int f = 0; f < 24 * 45; f++) { yield return null; WriteWindFrame(Path.Combine(dir, $"{frame++:00000}.png")); }
            }
            finally { LetGo(); Time.captureFramerate = 0; Time.timeScale = 1f; }
        }

        /// <summary>One stretch of posts close to, four times slower than it is: the crest that is drawn and what it throws up.</summary>
        [UnityTest, Timeout(3600000)]
        public IEnumerator Splash_CrestAndPostSlowed()
        {
            RequireAGraphicsDevice();
            string dir = Path.Combine(SplashDir(), "slow");
            Directory.CreateDirectory(dir);
            yield return LoadRegion(StPeters);
            EnsureTheFollow();
            _look = "splash";
            int frame = 0;
            try
            {
                yield return Hold(From(160f, 5f), Middle, Day);
                _weather.Waves = From(160f, 12f);
                yield return FrameOn(OnTheHalfMetre(new Vector2(208f, -2.5f)), CameraFollow.WorldHeightAtZoom(PlateHeightPx, 4, 32));
                yield return ShadersReady();
                yield return RunFor(5f);
                Time.captureFramerate = 96;
                for (int f = 0; f < 96 * 5; f++) { yield return null; WriteWindFrame(Path.Combine(dir, $"{frame++:00000}.png")); }
            }
            finally { LetGo(); Time.captureFramerate = 0; Time.timeScale = 1f; }
        }

        /// <summary>The same for a boat driving into it. Where she meets which wave is never the same twice: a longer look.</summary>
        [UnityTest, Timeout(3600000)]
        public IEnumerator Splash_HullInThreeSeas() => Seas("hull", hull: true);

        IEnumerator Seas(string folder, bool hull)
        {
            RequireAGraphicsDevice();
            string dir = Path.Combine(SplashDir(), folder);
            Directory.CreateDirectory(dir);
            yield return LoadRegion(StPeters);
            EnsureTheFollow();
            _look = "splash";
            float tall = CameraFollow.WorldHeightAtZoom(PlateHeightPx, 2, 32);
            var spray = Resources.FindObjectsOfTypeAll<GaleSpray>()[0];
            var pier = new Vector2(208f, -1f);
            int frame = 0;
            try
            {
                if (hull)
                {
                    // She is not ready to be boarded the moment the region is in.
                    yield return Hold(From(135f, 5f), Middle, Day);
                    yield return FrameOn(OnTheHalfMetre(pier), tall);
                    yield return RunFor(5f);
                }
                foreach (var at in new (string Name, Vector2 At, float Bearing, float Level)[] { ("wall", pier, 160f, Middle), ("rock", new Vector2(195f, -39f), 160f, Awash), ("stack", Stack, 160f, High), ("hull", default, 135f, Middle) })
                {
                    if (hull != (at.At == default)) continue;
                    float bearing = at.Bearing;
                    if (at.Name == "rock" || at.Name == "stack") { yield return OpenSide(at.Name == "rock" ? Whelps : Stack, at.Level, Day, 7f); bearing = _open; }   // from the side it lies open to
                    foreach (var sea in new (string Name, float Waves, float Wind)[] { ("low", 5f, 5f), ("middle", 9f, 5f), ("high", 12.5f, 5f), ("gale", 16f, 16f) })
                    {
                        Time.captureFramerate = 0;
                        yield return Hold(From(bearing, sea.Wind), at.Level, Day);
                        _weather.Waves = From(bearing, sea.Waves);
                        BoatController boat = at.At == default ? PutToSea(new Vector2(300f, -118f), 150f) : null;
                        if (boat != null) yield return WithHer(boat, tall); else yield return FrameOn(OnTheHalfMetre(at.At), tall);
                        yield return ShadersReady();
                        if (boat != null) { Time.timeScale = 1f; yield return UnderWay(boat, 150f, 0.6f, 14f); } else yield return RunFor(5f);   // the same waves in all four, each as high as its wind raises it
                        Time.captureFramerate = 24;
                        int from = spray.StrikeCount;
                        double began = GameServices.Clock.FlowSeconds;
                        Debug.Log($"[Seas] {at.Name} {sea.Name}: frames from {frame}, waves of {sea.Waves:0.0} m/s, wind {GameServices.Environment.Sample().WindVector.magnitude:0.0}, crests to {(SharedWaveField.TryGet(out WaveTrains trains) ? trains.TotalAmplitude * 1.5f : 0f):0.00} m drawn");
                        for (int f = 0; f < 24 * (boat != null ? 36 : at.Name == "stack" ? 27 : 9); f++)
                        {
                            if (boat != null) yield return UnderWay(boat, 150f, 0.6f, 0.001f); else yield return null;
                            WriteWindFrame(Path.Combine(dir, $"{frame++:00000}.png"));
                        }
                        string said = "";
                        float most = 0f;
                        for (int n = Mathf.Max(from, spray.StrikeCount - 64); n < spray.StrikeCount; n++)
                        {
                            GaleSpray.Strike s = spray.StrikeNumber(n);
                            most = Mathf.Max(most, s.Throw);
                            said += $" {"ehrb"[s.Kind]}{s.When - began:0.0}s:{s.Crest:0.00}>{s.Throw:0.0}";
                        }
                        Debug.Log($"[Seas] {at.Name} {sea.Name}: {spray.StrikeCount - from} strikes, {most:0.0} m at most; when, crest > throw:{said}");
                        if (boat != null) boat.SetControl(0f, 0f);
                    }
                }
            }
            finally { LetGo(); Time.captureFramerate = 0; Time.timeScale = 1f; }
        }

        /// <summary>The rocks alone: the stack at high water, the whelps while they stand in the surface, each with the sea coming at it.</summary>
        [UnityTest, Timeout(3600000)]
        public IEnumerator Splash_Rocks()
        {
            RequireAGraphicsDevice();
            string dir = SplashDir();
            yield return LoadRegion(StPeters);
            EnsureTheFollow();
            _look = "splash";
            float tall = CameraFollow.WorldHeightAtZoom(PlateHeightPx, 2, 32);
            var spray = Resources.FindObjectsOfTypeAll<GaleSpray>()[0];
            try
            {
                foreach (var at in new (string Name, Vector2 At, float Level, float Ms)[]
                         { ("stack_high", Stack, High, 15f), ("stack_middle", Stack, Middle, 15f), ("stack_high_fresh", Stack, High, 7f), ("whelps_awash", Whelps, Awash, 15f) })
                {
                    yield return OpenSide(at.At, at.Level, Day, 7f);
                    yield return Hold(From(_open, at.Ms), at.Level, Day);
                    yield return Shoot(dir, "rocks_" + at.Name, at.At, tall, spray, 3, 8);
                    Debug.Log($"[Splash] {at.Name}: sea from {_open:0}");
                    TellTheRocks(spray, at.At);
                }
            }
            finally { LetGo(); Time.captureFramerate = 0; Time.timeScale = 1f; }
        }

        static void TellTheRocks(GaleSpray spray, Vector2 near)
        {
            const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
            var rocks = (System.Array)typeof(GaleSpray).GetField("_rocks", any).GetValue(spray);
            for (int i = 0; i < spray.RockCount; i++)
            {
                object r = rocks.GetValue(i);
                object Of(string what) => r.GetType().GetField(what, any).GetValue(r);
                var where = (Transform)Of("At");
                var picture = (SpriteRenderer)Of("Picture");
                if (where == null || ((Vector2)picture.bounds.center - near).magnitude > 22f) continue;
                Debug.Log($"[Splash]   rock {where.name} at {(Vector2)where.position}, drawn {picture.bounds.min.x:0.0}..{picture.bounds.max.x:0.0} by {picture.bounds.min.y:0.0}..{picture.bounds.max.y:0.0}, shown {picture.enabled && where.gameObject.activeInHierarchy}, awash {Of("Awash")}, middle {Of("Middle")}, half {Of("Half")}, heights {Of("Heights") as Texture2D}");
            }
        }
        [UnityTest, Timeout(3600000)]
        public IEnumerator Splash_StPeters()
        {
            RequireAGraphicsDevice();
            string dir = SplashDir();
            yield return LoadRegion(StPeters);
            EnsureTheFollow();
            _look = "splash";
            float tall = CameraFollow.WorldHeightAtZoom(PlateHeightPx, 2, 32);
            var spray = Resources.FindObjectsOfTypeAll<GaleSpray>()[0];
            var pier = new Vector2(206f, 1.5f);
            Vector2 gale = From(160f, 15f), fresh = From(160f, 6.5f);
            try
            {
                foreach (var water in new[] { ("low", Low), ("middle", Middle), ("high", High) })
                {
                    yield return Hold(gale, water.Item2, Day);
                    yield return Shoot(dir, $"pier_{water.Item1}_gale", pier, tall, spray, 3);
                    yield return Hold(fresh, water.Item2, Day);
                    yield return Shoot(dir, $"pier_{water.Item1}_fresh", pier, tall, spray, 1, 12);
                }
                yield return Table("St Peters pier", new Vector2(207f, -10f), 160f);
                yield return Hold(gale, Middle, Dusk);
                yield return Shoot(dir, "pier_middle_dusk", pier, tall, spray);
                foreach (var water in new[] { ("dry", Low), ("awash", Awash), ("covered", High) })
                {
                    yield return Hold(gale, water.Item2, Day);
                    yield return Shoot(dir, $"whelps_{water.Item1}_gale", Whelps, tall, spray, 3, 60);
                }
                yield return Hold(fresh, Awash, Day);
                yield return Shoot(dir, "whelps_awash_fresh", Whelps, tall, spray, 1, 12);
                foreach (var boat in Object.FindObjectsByType<MooredBoat>(FindObjectsInactive.Exclude))
                {
                    yield return OpenSide(boat.transform.position + new Vector3(0f, -3f), Middle, Day);
                    yield return Hold(From(_open, 15f), Middle, Day);
                    yield return Shoot(dir, "moored_" + boat.name, boat.transform.position, tall, spray, 3, 8);
                    break;
                }
                int n = 0;
                foreach (var buoy in Object.FindObjectsByType<BuoyWaveVisual>(FindObjectsInactive.Exclude))
                {
                    if (n++ >= 3) break;
                    yield return OpenSide(buoy.transform.position, Middle, Day);
                    yield return Hold(From(_open, 15f), Middle, Day);
                    yield return Shoot(dir, "buoy_" + n + "_" + buoy.name, buoy.transform.position, tall, spray, 2, 4);
                }
                Debug.Log($"[Splash] St Peters holds {Object.FindObjectsByType<BuoyWaveVisual>(FindObjectsInactive.Include).Length} buoys");
            }
            finally { LetGo(); Time.captureFramerate = 0; Time.timeScale = 1f; }
        }

        // Each on a run of its own: a second crossing in one session does not start.
        [UnityTest, Timeout(3600000)] public IEnumerator Splash_AtTheCreek() => Elsewhere("NineMileCreek");
        [UnityTest, Timeout(3600000)] public IEnumerator Splash_AtRicePoint() => Elsewhere("RicePoint");
        [UnityTest, Timeout(3600000)] public IEnumerator Splash_AtCumberland() => Elsewhere("Cumberland");

        IEnumerator Elsewhere(string region)
        {
            RequireAGraphicsDevice();
            string dir = SplashDir();
            yield return LoadRegion(StPeters);
            EnsureTheFollow();
            yield return Cross(region);
            _look = "splash";
            float tall = CameraFollow.WorldHeightAtZoom(PlateHeightPx, 2, 32);
            var spray = Resources.FindObjectsOfTypeAll<GaleSpray>()[0];
            var looks = new Dictionary<string, (string Name, Vector2 At)[]>
            {
                ["NineMileCreek"] = new[] { ("creek_quay", new Vector2(130f, 85f)), ("creek_mound", new Vector2(77f, -2f)), ("creek_pier", new Vector2(196f, 68f)), ("creek_boats", new Vector2(100f, 83f)) },
                ["RicePoint"] = new[] { ("rice_face", new Vector2(-55f, -108f)), ("rice_end", new Vector2(-70f, -122f)) },
                ["Cumberland"] = new[] { ("cumberland_pier", new Vector2(225f, -140f)), ("cumberland_floats", new Vector2(212f, -157f)) },
            }[region];
            try
            {
                foreach (var look in looks)
                    foreach (var water in new[] { ("low", Low), ("high", High) })
                    {
                        yield return Hold(From(160f, 15f), water.Item2, Day);
                        yield return Shoot(dir, $"{look.Name}_{water.Item1}_gale", look.At, tall, spray);
                    }
                if (region == "NineMileCreek")
                {
                    yield return Table("Nine Mile Creek, quay", new Vector2(125f, 78f), 160f);
                    yield return Table("Nine Mile Creek, outer arm", new Vector2(75f, -9f), 160f);
                    yield return Hold(From(160f, 15f), High, Day);
                    yield return Measure(spray, new Vector2(125f, 82f), tall);
                }
                if (region == "RicePoint") yield return Table("Rice Point", new Vector2(-55f, -116f), 160f);
            }
            finally { LetGo(); Time.timeScale = 1f; }
        }
    }
}
#endif