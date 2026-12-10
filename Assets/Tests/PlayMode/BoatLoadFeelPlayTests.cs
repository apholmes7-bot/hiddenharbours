#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>A laden boat, measured and pictured.</b> A standard lobster boat at 0, 25 and 125 traps of
    /// <see cref="DeckLoadWeight"/> (each one lobster pot at its trap's <c>TrapDef.MassKg</c>, 32 kg as shipped), the rowed dory empty and at her heaviest realistic load
    /// (8 traps and a full hold), and the 2.5 t inshore boat at 0, 75 and 125 traps (the small decked hull
    /// the draft curve must never drown; pictured on a second sheet, <c>HH_BOAT_LOAD_SMALL_PNG</c>), each driven
    /// through her real <see cref="BoatController"/> force pass on a glass sea with no wind and no tide,
    /// on the hull collider the player's boat is built with (<c>PersistentCoreBuilder</c>: a vertical
    /// capsule 1.7 x 4 m, which every hull the player owns shares): the top speed she reaches, the seconds
    /// to 90 % of it, the seconds she takes to coast down to <see cref="StoppedMps"/>, and the seconds a
    /// full helm takes to swing her 90 degrees from her top speed.
    ///
    /// <para>Then each is skinned on the committed South Water and shot beam-on, once on the flat face and
    /// once on the displaced sea, at a whole multiple of the art's 32 px per metre so plate rows convert
    /// to art pixels exactly. The waterline is read from the shot down one column through her cockpit
    /// (amidships for the dory): from the first row under her deck paint (her near gunwale) to the first
    /// row of open sea, so her freeboard is measured, not guessed. The flat row is shot in the South
    /// Water, whose shipping water is the flat face; the displaced row in a region that ships the
    /// displaced sea, at its most open water.</para>
    ///
    /// <para>Opt-in evidence, GPU only. The picture lands at <c>HH_BOAT_LOAD_FEEL_PNG</c> (else the temp
    /// cache), the numbers at <c>HH_BOAT_LOAD_FEEL_NUMBERS</c>. The assertions are the direction of each
    /// effect: a heavier boat is never faster, never stops sooner, never turns quicker, and never shows
    /// more hull above the water.</para>
    /// </summary>
    public class BoatLoadFeelPlayTests
    {
        const string LobsterPath = "Assets/_Project/Data/Boats/LobsterBoat.asset";
        const string DoryPath = "Assets/_Project/Data/Boats/Dory.asset";
        const string LobsterTrapPath = "Assets/_Project/Data/Traps/LobsterTrap.asset";
        // The inshore boat (2.5 t, 8.6 m): the small decked hull the draft curve must never drown.
        const string InshorePath = "Assets/_Project/Data/Boats/LobsterInshoreOpenNorthumberland.asset";
        // The fixed sea time every shot is taken at (the drawn sink is given ShotSettleSeconds to arrive),
        // so the displaced sea stands the same under every hull and the rows compare like for like.
        const double ShotSeaSeconds = 900, ShotSettleSeconds = 60;
        const float CatchUnitKg = 5f, StoppedMps = 0.1f;
        const float MaxDriveSeconds = 240f, MaxCoastSeconds = 400f, MaxTurnSeconds = 120f;
        // The player's hull collider, as PersistentCoreBuilder builds it (every owned hull shares it).
        static readonly Vector2 PlayerHullCapsule = new Vector2(1.7f, 4.0f);
        const int ArtPxPerMetre = 32;
        // A bound on waiting out the flat sea's settle, past the settle itself (a stalled frame is not a hang).
        const float MaxSettleWaitSeconds = 10f;
        const float ChangedThreshold = 0.07f;
        const int SeaRunRows = 6;   // the sea starts where the boat changes nothing for this many rows
        const int TileW = 1400, TileH = 640, LabelH = 120, Glyph = 4;
        const int Seed = 4242;
        static readonly Vector2 Station = new Vector2(500f, -300f);   // the South Water's deep mud
        // Regions that ship the displaced sea, tried in turn for open water (the lightest scene first).
        static readonly string[] DisplacedSceneNames = { "RicePoint", "Cumberland", "NineMileCreek" };
        const float OpenWaterClearMetres = 1.5f, OpenWaterRadiusMetres = 12f, OpenWaterInsetMetres = 20f;

        static readonly MethodInfo PushUniforms = typeof(WaterSurface).GetMethod("PushUniforms",
            BindingFlags.Instance | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
        static readonly MethodInfo SyncDisplaced = typeof(DisplacedWaterSurface).GetMethod("SyncUniforms",
            BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(bool) }, null);

        sealed class Case
        {
            public string Label, Path;
            public int Traps;
            public bool FullHold, Decked;
            public int Sheet;                 // 0 = the main plate, 1 = the small-hull check
            public int Column, Zoom;          // Zoom: plate px per art px
            public float ColumnMetres;        // the measured column, metres aft (-) of the hull origin
            public float LoadKg, Top, SecondsTo90, Coast, Turn90;
            public float SpeedFactor, InertiaFactor, TurnFactor;
            public readonly Shot[] Shots = { new Shot(), new Shot() };   // [0] flat, [1] displaced
        }

        sealed class Shot
        {
            public float Sink, Trim;
            public int TopRow = -1, WaterRow = -1, GunwaleRow = -1;   // plate rows from the tile top
            // The displaced sea's watertight clamp, probed on the same frame: the topside with the clamp as
            // shipped (above), with it off, and with its deck line raised by her load sink.
            public float ClampOffTopside = -1f, ClampFollowTopside = -1f;
            public int Zoom;
            public float HullArt => TopRow < 0 ? -1f : (WaterRow - TopRow) / (float)Zoom;
            public float TopsideArt => GunwaleRow < 0 || WaterRow < 0 ? -1f : (WaterRow - GunwaleRow) / (float)Zoom;
            public float TopArt => TopRow / (float)Zoom;
        }

        sealed class PlateClock : IGameClock
        {
            public double TotalSeconds { get; set; } = 900;
            public GameTime Now => new GameTime(TotalSeconds);
            public Season Season => Season.EarlySpring;
            public int Year => 1;
            public int DayIndex => 0;
            public int DayOfSeason => 1;
            public Weekday Weekday => Weekday.Monday;
            public bool IsMarketDay => false;
            public float HourOfDay => 12;
            public float DayFraction => .5f;
            public bool IsPaused { get; set; }
            public float TimeScale { get; set; } = 1;
        }

        sealed class Glass : IEnvironmentService, IWaveWindSource
        {
            public int WorldSeed => Seed;
            public TideProfile ActiveTideProfile { get; set; }
            public float TideHeightAt(double t) => 0f;
            public float WaterLevelAt(double t) => 0f;
            public WaveWindSample WaveWindAt(double t) => new WaveWindSample(Vector2.zero, 0f);
            public EnvironmentSample Sample() => new EnvironmentSample(Vector2.zero, Vector2.zero, 0f,
                WeatherModel.SeaFromWind(0f), 1, 0f);
        }

        readonly List<Object> _made = new List<Object>();
        readonly List<Camera> _cameras = new List<Camera>();
        IHullMeshPresentationService _hulls;
        SimulationMode2D _simulationMode;
        DisplacedWaterSurface _turnedOn;
        Scene _scene;
        bool _started, _asyncShaders;

        T Keep<T>(T item) where T : Object { _made.Add(item); return item; }

        [SetUp]
        public void SetUp()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("SKIPPED: the load plate needs a GPU.");
            _started = true;
            _asyncShaders = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;
            _hulls = HullMeshPresentation.Service;
            _simulationMode = Physics2D.simulationMode;
            foreach (var c in Object.FindObjectsByType<Camera>())
                if (c.enabled) { _cameras.Add(c); c.enabled = false; }
            GameServices.Reset();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (!_started) yield break;
            Physics2D.simulationMode = _simulationMode;
            if (_turnedOn != null) _turnedOn.SetDisplaced(false);
            _turnedOn = null;
            for (int i = _made.Count - 1; i >= 0; i--)
                if (_made[i] != null) Object.DestroyImmediate(_made[i]);
            _made.Clear();
            if (_scene.IsValid() && _scene.isLoaded) yield return HiddenHarbours.Tests.Support.SceneSettle.Unload(_scene);
            foreach (var c in _cameras) if (c != null) c.enabled = true;
            _cameras.Clear();
            HullMeshPresentation.Service = _hulls;
            GameServices.Reset();
            ShaderUtil.allowAsyncCompilation = _asyncShaders;
            _started = false;
        }

        [UnityTest, Order(10000), Timeout(180000)]
        public IEnumerator ALadenBoat_IsSlowerSteadierAndSitsLower()
        {
            var clock = new PlateClock();
            var config = Keep(Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameConfig>(
                WaterSceneTemplate.GameConfigAsset)));
            var glass = new Glass();
            GameServices.Config = config;
            GameServices.Clock = clock;
            GameServices.Environment = glass;
            HullMeshPresentation.Service = new IsoFacetHullPresentationService();

            // The dory's and the inshore boat's heaviest realistic loads: 8 traps and a full hold on the
            // 400 kg dory (286 kg, 72 % of her own mass); 75 traps on the 2.5 t inshore boat (2.4 t, about
            // her own mass); and 125 traps on her too, the standard boat's full deck, past what she should
            // carry, to show the curve holds her.
            var cases = new List<Case>
            {
                new Case { Label = "LOBSTER BOAT 0 TRAPS", Path = LobsterPath, Traps = 0, Decked = true, Column = 0, Zoom = 3, ColumnMetres = -2.5f },
                new Case { Label = "LOBSTER BOAT 25 TRAPS", Path = LobsterPath, Traps = 25, Decked = true, Column = 1, Zoom = 3, ColumnMetres = -2.5f },
                new Case { Label = "LOBSTER BOAT 125 TRAPS", Path = LobsterPath, Traps = 125, Decked = true, Column = 2, Zoom = 3, ColumnMetres = -2.5f },
                new Case { Label = "DORY EMPTY", Path = DoryPath, Column = 3, Zoom = 6, ColumnMetres = 0f },
                new Case { Label = "DORY 8 TRAPS + FULL HOLD", Path = DoryPath, Traps = 8, FullHold = true, Column = 4, Zoom = 6, ColumnMetres = 0f },
                new Case { Label = "INSHORE BOAT 0 TRAPS", Path = InshorePath, Traps = 0, Decked = true, Sheet = 1, Column = 0, Zoom = 3, ColumnMetres = -1.5f },
                new Case { Label = "INSHORE BOAT 75 TRAPS", Path = InshorePath, Traps = 75, Decked = true, Sheet = 1, Column = 1, Zoom = 3, ColumnMetres = -1.5f },
                new Case { Label = "INSHORE BOAT 125 TRAPS", Path = InshorePath, Traps = 125, Decked = true, Sheet = 1, Column = 2, Zoom = 3, ColumnMetres = -1.5f },
            };

            // ---- the numbers: her real force pass, stepped by hand on a glass sea ----
            Physics2D.simulationMode = SimulationMode2D.Script;
            foreach (Case c in cases) Measure(c);
            Physics2D.simulationMode = _simulationMode;

            // ---- the pictures: each hull skinned on committed open water, beam-on ----
            // The flat row in the South Water, a passage whose shipping water IS the flat face (it carries
            // no displaced surface); the displaced row in Rice Point, a region that ships the displaced sea.
            var bridge = Keep(new GameObject("PlateWaveBridge")).AddComponent<WaveFieldBridge>();
            var camGo = Keep(new GameObject("LoadPlateCamera"));
            var camera = camGo.AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.nearClipPlane = 1;
            camera.farClipPlane = 600;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            var target = Keep(new RenderTexture(TileW, TileH, 24, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear));
            camera.targetTexture = target;
            var read = Keep(new Texture2D(TileW, TileH, TextureFormat.RGBAFloat, false, true));

            const int rows = 2;
            var sheets = new Color32[2][];
            var sheetWs = new int[2];
            for (int s = 0; s < 2; s++)
            {
                int columns = 0;
                foreach (Case c in cases) if (c.Sheet == s) columns = Mathf.Max(columns, c.Column + 1);
                sheetWs[s] = columns * TileW;
                sheets[s] = new Color32[sheetWs[s] * rows * (TileH + LabelH)];   // top-down rows
                for (int i = 0; i < sheets[s].Length; i++) sheets[s][i] = new Color32(24, 26, 30, 255);
            }
            var notes = new StringBuilder();
            string[][] scenesFor = { new[] { SouthWaterPlan.SceneName }, DisplacedSceneNames };

            for (int mode = 0; mode < 2; mode++)
            {
                bool wantDisplaced = mode == 1;
                string sceneName = null;
                WaterSurface surface = null;
                DisplacedWaterSurface displaced = null;
                Vector2 station = Station;
                for (int k = 0; k < scenesFor[mode].Length; k++)
                {
                    sceneName = scenesFor[mode][k];
                    string path = WaterSceneTemplate.ScenePathFor(sceneName);
                    yield return HiddenHarbours.Tests.Support.SceneSettle.LoadInPlayMode(path,
                        new LoadSceneParameters(LoadSceneMode.Additive));
                    _scene = SceneManager.GetSceneByPath(path);
                    Assert.IsTrue(_scene.IsValid() && _scene.isLoaded, path);
                    yield return null;
                    GameServices.Config = config;
                    GameServices.Clock = clock;
                    GameServices.Environment = glass;

                    surface = null;
                    displaced = null;
                    ITidalTerrain terrain = null;
                    foreach (var root in _scene.GetRootGameObjects())
                    {
                        surface = surface != null ? surface : root.GetComponentInChildren<WaterSurface>(true);
                        displaced = displaced != null ? displaced : root.GetComponentInChildren<DisplacedWaterSurface>(true);
                        terrain ??= root.GetComponentInChildren<ITidalTerrain>(true);
                        foreach (var cam in root.GetComponentsInChildren<Camera>())
                            if (cam.enabled) { _cameras.Add(cam); cam.enabled = false; }
                    }
                    Assert.IsNotNull(surface, $"{sceneName} has a sea");
                    if (wantDisplaced)
                    {
                        Assert.IsNotNull(displaced, $"{sceneName} carries a displaced sea");
                        if (!displaced.Displaced) { displaced.SetDisplaced(true); _turnedOn = displaced; }
                        for (int f = 0; f < 4; f++) yield return null;
                        ITidalTerrain ground = terrain ?? GameServices.TidalTerrain;
                        if (ground is Object deadGround && deadGround == null) ground = null;   // a region already unloaded
                        bool open = OpenWater(ground, displaced, out station, out float depth);
                        Debug.Log($"[boat-load-feel] {sceneName}: terrain {(ground != null ? ground.GetType().Name : "none")}, " +
                                  $"sea rect {displaced.MeshWorldCenter} x {displaced.MeshWorldSize}, best {station} at {depth:0.0} m");
                        if (!open && k < scenesFor[mode].Length - 1)
                        {
                            notes.AppendLine($"no open water in {sceneName} (best {depth:0.0} m): next region");
                            if (_turnedOn != null) { _turnedOn.SetDisplaced(false); _turnedOn = null; }
                            yield return HiddenHarbours.Tests.Support.SceneSettle.Unload(_scene);
                            _scene = default;
                            continue;
                        }
                        Assert.IsTrue(open, $"no open water inside {sceneName}'s displaced sea");
                        notes.AppendLine($"displaced station {station} in {sceneName}, {depth:0.0} m clear all round");
                    }
                    else if (displaced != null && displaced.Displaced)
                    {
                        displaced.SetDisplaced(false);   // the flat row is shot flat
                        for (int f = 0; f < 4; f++) yield return null;
                    }
                    break;
                }
                notes.AppendLine($"sea {(wantDisplaced ? "displaced" : "flat")} in {sceneName}: " +
                                 $"DisplacedSea.IsActive={DisplacedSea.IsActive} registry={DisplacedWaterRegistry.Count}");
                if (wantDisplaced) Assert.IsTrue(DisplacedSea.IsActive, "the displaced sea did not come on for the plate");
                else Assert.IsFalse(DisplacedSea.IsActive, "the flat row must be shot with the displaced sea off");
                foreach (Case c in cases)
                {
                    Shot shot = c.Shots[mode];
                    shot.Zoom = c.Zoom;
                    var hull = AssetDatabase.LoadAssetAtPath<BoatHullDef>(c.Path);
                    clock.TotalSeconds = ShotSeaSeconds - ShotSettleSeconds;
                    GameObject boatGo = Build(c, hull, station, out BoatController boat);
                    boat.TickUnmannedDrift();   // her ledger reads her hull and resolves the load
                    BoatHullSkinner.Apply(boatGo, hull.Visual, boat, new BoatHullSkinner.Options { SkipOars = true });
                    var driver = boatGo.GetComponent<MeshHullDriver>();
                    Assert.IsNotNull(driver, $"{c.Label}: no mesh hull");

                    float pxPerMetre = ArtPxPerMetre * c.Zoom;
                    camera.orthographicSize = TileH / (2f * pxPerMetre);
                    camera.transform.position = new Vector3(station.x, station.y, -100);
                    for (int f = 0; f < 3; f++) yield return null;
                    clock.TotalSeconds = ShotSeaSeconds;   // the drawn sink eases on the game clock: let it arrive
                    for (int f = 0; f < 3; f++) yield return null;
                    // The flat sea draws her load only once she has read afloat for the settle frames. Real
                    // frames, not Drive() calls: the drawer's pose (heave, cut plane) reaches the GPU in the
                    // hull renderer's own LateUpdate, so a Drive() called here would set values nothing posts
                    // before the render below (the first shoot of this gate showed exactly that: trim only).
                    // The settle is unscaled seconds: wait them out (bounded), then two more frames so the
                    // settled pose is the one posted.
                    float settleUntil = Time.unscaledTime + GameServices.BoatLoad.FlatSeaSettleSeconds + MaxSettleWaitSeconds;
                    while (driver.FlatAfloatSeconds < GameServices.BoatLoad.FlatSeaSettleSeconds && !wantDisplaced &&
                           Time.unscaledTime < settleUntil)
                        yield return null;
                    yield return null;
                    yield return null;
                    bridge.SendMessage("Update");
                    PushUniforms.Invoke(surface, null);
                    if (displaced != null && displaced.Displaced) SyncDisplaced.Invoke(displaced, new object[] { false });
                    Shader.SetGlobalVector("_DayNightTint", Color.white);
                    Shader.SetGlobalFloat("_SunElevation", 1);
                    Shader.SetGlobalVector("_SunDir", new Vector4(.4f, .8f, 0, 0));
                    if (!wantDisplaced)
                    {
                        string gate = string.Format(CultureInfo.InvariantCulture,
                            "flat gate {0}: afloat={1} for {2:0.00} s settle={3:0.00} s loadSink={4:0.000} deck={5:0.000} cut={6:0.000}",
                            c.Label, driver.ReadsAfloat(), driver.FlatAfloatSeconds, GameServices.BoatLoad.FlatSeaSettleSeconds,
                            driver.LoadSinkMeters, driver.DeckHeightMeters, driver.FlatSeaCutDrawnMeters);
                        notes.AppendLine(gate);
                        Debug.Log("[boat-load-feel] " + gate);
                        Assert.IsTrue(driver.ReadsAfloat(), $"{c.Label}: she must read afloat in open water");
                        if (c.LoadKg > 0f)
                            Assert.Greater(driver.FlatSeaCutDrawnMeters, 0f, $"{c.Label}: laden and afloat, the flat sea cuts her");
                    }
                    shot.Sink = driver.LoadSinkMeters;
                    shot.Trim = driver.LoadTrimDegrees;

                    camera.backgroundColor = new Color(.08f, .12f, .16f, 1);
                    Color[] withSea = Render(camera, target, read);
                    var hers = boatGo.GetComponentsInChildren<Renderer>();
                    var wasOn = new bool[hers.Length];
                    for (int i = 0; i < hers.Length; i++) { wasOn[i] = hers[i].enabled; hers[i].enabled = false; }
                    Color[] seaAlone = Render(camera, target, read);
                    for (int i = 0; i < hers.Length; i++) hers[i].enabled = wasOn[i];
                    MeasureColumn(c, shot, withSea, seaAlone, pxPerMetre, notes,
                                  c.Decked && c.Traps != 25 && c.Traps != 75 ? $"{c.Label} {(wantDisplaced ? "displaced" : "flat")}" : null);
                    if (wantDisplaced && c.Decked)
                        ProbeClamp(c, shot, hull, boatGo, camera, target, read, seaAlone, pxPerMetre, notes);
                    Paint(sheets[c.Sheet], sheetWs[c.Sheet], c, mode, withSea, shot);
                    Debug.Log($"[boat-load-feel] {c.Label} {(wantDisplaced ? "displaced" : "flat")}: sink {shot.Sink * 100f:0.0} cm, " +
                              $"trim {shot.Trim:0.00} deg, hull top {shot.TopRow} water {shot.WaterRow} gunwale {shot.GunwaleRow} " +
                              $"(plate rows, zoom {c.Zoom})");
                    boatGo.SetActive(false);
                }
                if (_turnedOn != null) { _turnedOn.SetDisplaced(false); _turnedOn = null; }
                yield return HiddenHarbours.Tests.Support.SceneSettle.Unload(_scene);
                _scene = default;
            }

            string file = System.Environment.GetEnvironmentVariable("HH_BOAT_LOAD_FEEL_PNG");
            if (string.IsNullOrEmpty(file)) file = Path.Combine(Application.temporaryCachePath, "boat-load-feel", "boat-load-feel.png");
            WriteSheet(sheets[0], sheetWs[0], file);
            string smallFile = System.Environment.GetEnvironmentVariable("HH_BOAT_LOAD_SMALL_PNG");
            if (!string.IsNullOrEmpty(smallFile)) WriteSheet(sheets[1], sheetWs[1], smallFile);

            var numbers = new StringBuilder();
            numbers.AppendLine("case\tload_kg\tspeed_f\tinertia_f\tturn_f\ttop_mps\tto90pct_s\tcoast_s\tturn90_s\t" +
                               "flat_sink_cm\tflat_hull_top_art\tflat_hull_art\tflat_topside_art\t" +
                               "disp_sink_cm\tdisp_trim_deg\tdisp_hull_top_art\tdisp_hull_art\tdisp_topside_art\t" +
                               "disp_topside_clamp_off_art\tdisp_topside_clamp_follows_art");
            foreach (Case c in cases)
            {
                Shot f = c.Shots[0], d = c.Shots[1];
                numbers.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "{0}\t{1:0.0}\t{2:0.000}\t{3:0.000}\t{4:0.000}\t{5:0.000}\t{6:0.0}\t{7:0.0}\t{8:0.00}\t" +
                    "{9:0.0}\t{10:0.0}\t{11:0.0}\t{12:0.0}\t{13:0.0}\t{14:0.00}\t{15:0.0}\t{16:0.0}\t{17:0.0}\t{18:0.0}\t{19:0.0}",
                    c.Label, c.LoadKg, c.SpeedFactor, c.InertiaFactor, c.TurnFactor, c.Top, c.SecondsTo90, c.Coast, c.Turn90,
                    f.Sink * 100f, f.TopArt, f.HullArt, f.TopsideArt, d.Sink * 100f, d.Trim, d.TopArt, d.HullArt, d.TopsideArt,
                    d.ClampOffTopside, d.ClampFollowTopside));
            }
            numbers.AppendLine();
            numbers.Append(notes);
            string numbersFile = System.Environment.GetEnvironmentVariable("HH_BOAT_LOAD_FEEL_NUMBERS");
            if (!string.IsNullOrEmpty(numbersFile))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(numbersFile));
                File.WriteAllText(numbersFile, numbers.ToString());
            }
            Debug.Log("[boat-load-feel] PLATE " + file + "\n" + numbers);

            // THE UNLADEN BASELINE: the first case of each hull carries nothing at all (a full tank weighs
            // nothing as shipped), so she is the empty boat exactly, and every laden case on that hull must
            // beat her STRICTLY on every effect: slower, longer to coast, slower to turn, and less hull above
            // both seas (decked hulls by at least a whole art pixel of topside).
            Case baseline = null;
            for (int i = 0; i < cases.Count; i++)
            {
                Case b = cases[i];
                if (baseline == null || baseline.Path != b.Path)
                {
                    baseline = b;
                    Assert.AreEqual(0f, b.LoadKg, $"{b.Label} is the unladen baseline");
                    Assert.AreEqual(1f, b.SpeedFactor, $"{b.Label}: unladen speed");
                    Assert.AreEqual(1f, b.InertiaFactor, $"{b.Label}: unladen inertia");
                    Assert.AreEqual(0f, b.Shots[0].Sink, $"{b.Label}: unladen, flat");
                    Assert.AreEqual(0f, b.Shots[1].Sink, $"{b.Label}: unladen, displaced");
                    continue;
                }
                Assert.Less(b.Top, baseline.Top * 0.99f, $"{b.Label} is slower than {baseline.Label}");
                Assert.Greater(b.Coast, baseline.Coast + 0.2f, $"{b.Label} coasts longer than {baseline.Label}");
                Assert.Greater(b.Turn90, baseline.Turn90 + 0.05f, $"{b.Label} turns slower than {baseline.Label}");
                for (int m = 0; m < 2; m++)
                {
                    Shot sa = baseline.Shots[m], sb = b.Shots[m];
                    Assert.Greater(sb.Sink, 0f, $"{b.Label} sits lower on the {(m == 0 ? "flat" : "displaced")} sea");
                    bool decked = sa.TopsideArt > 0f && sb.TopsideArt > 0f;
                    float fa = decked ? sa.TopsideArt : sa.HullArt, fb = decked ? sb.TopsideArt : sb.HullArt;
                    Assert.Greater(fa, 0f, $"{baseline.Label} was measured");
                    Assert.Greater(fb, 0f, $"{b.Label} was measured");
                    Assert.Less(fb, fa - (decked ? 1f : 0f),
                                $"{b.Label} shows less hull above the {(m == 0 ? "flat" : "displaced")} sea than {baseline.Label}");
                }
            }

            // The direction of every effect, case against the lighter case before it on the same hull.
            for (int i = 1; i < cases.Count; i++)
            {
                Case a = cases[i - 1], b = cases[i];
                if (a.Path != b.Path) continue;
                Assert.LessOrEqual(b.Top, a.Top + 1e-3f, $"{b.Label} is no faster than {a.Label}");
                Assert.GreaterOrEqual(b.Coast, a.Coast - 0.05f, $"{b.Label} coasts no shorter than {a.Label}");
                Assert.GreaterOrEqual(b.Turn90, a.Turn90 - 0.05f, $"{b.Label} turns no quicker than {a.Label}");
                for (int m = 0; m < 2; m++)
                {
                    Shot sa = a.Shots[m], sb = b.Shots[m];
                    float fa = sa.TopsideArt > 0f ? sa.TopsideArt : sa.HullArt, fb = sb.TopsideArt > 0f ? sb.TopsideArt : sb.HullArt;
                    if (fa > 0f && fb > 0f)
                        Assert.LessOrEqual(fb, fa + 0.34f, $"{b.Label} shows no more hull above the {(m == 0 ? "flat" : "displaced")} sea than {a.Label}");
                }
            }
        }

        /// <summary>The point inside the displaced sea's own rect with the most water under it all the way
        /// round a 30 m disc (the deepest of the shallowest), so no shore, pier or shoal is in the frame.</summary>
        static bool OpenWater(ITidalTerrain terrain, DisplacedWaterSurface sea, out Vector2 best, out float clearance)
        {
            best = default; clearance = 0f;
            if (terrain == null || sea == null) return false;
            Vector2 c = sea.MeshWorldCenter, half = sea.MeshWorldSize * 0.5f;
            float minX = c.x - half.x + OpenWaterInsetMetres, maxX = c.x + half.x - OpenWaterInsetMetres;
            float minY = c.y - half.y + OpenWaterInsetMetres, maxY = c.y + half.y - OpenWaterInsetMetres;
            for (float x = minX; x <= maxX; x += 10f)
                for (float y = minY; y <= maxY; y += 10f)
                {
                    var p = new Vector2(x, y);
                    float shallowest = float.MinValue;
                    for (int a = 0; a < 8; a++)
                    {
                        float th = a * Mathf.PI * 0.25f;
                        var dir = new Vector2(Mathf.Cos(th), Mathf.Sin(th));
                        for (float d = 0f; d <= OpenWaterRadiusMetres; d += 5f)
                            shallowest = Mathf.Max(shallowest, terrain.ElevationAt(p + dir * d));
                    }
                    if (-shallowest > clearance) { clearance = -shallowest; best = p; }
                }
            return clearance > OpenWaterClearMetres;
        }

        static Color[] Render(Camera camera, RenderTexture target, Texture2D read)
        {
            camera.Render();
            var prior = RenderTexture.active;
            RenderTexture.active = target;
            read.ReadPixels(new Rect(0, 0, TileW, TileH), 0, 0);
            read.Apply();
            RenderTexture.active = prior;
            return read.GetPixels();   // bottom-up rows
        }

        static Color At(Color[] px, int x, int rowFromTop) => px[(TileH - 1 - rowFromTop) * TileW + x];

        // A working deck's paint (olive grey): green and red close, blue below both, mid luminance.
        static bool IsDeck(Color c)
        {
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) c = c.gamma;
            float lum = 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;
            return Mathf.Abs(c.r - c.g) < 0.07f && c.b < c.g - 0.03f && lum > 0.3f && lum < 0.6f;
        }

        // A pixel the boat changed: the shot with her against the same frame with her renderers off. Her
        // paint stands well clear of the sea; her reflection and shadow on the water fall under this threshold.
        static bool Changed(Color a, Color b)
        {
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) { a = a.gamma; b = b.gamma; }
            return Mathf.Max(Mathf.Abs(a.r - b.r), Mathf.Max(Mathf.Abs(a.g - b.g), Mathf.Abs(a.b - b.b))) > ChangedThreshold;
        }

        /// <summary>The hull in one column. Her top: the first row from the tile top she changed. Her near
        /// gunwale (a decked hull): the first row below her cockpit's deck paint. Her waterline: the first
        /// row below that (below her top, for the dory) she no longer changes. Median of three columns.</summary>
        static void MeasureColumn(Case c, Shot shot, Color[] with, Color[] without, float pxPerMetre,
                                  StringBuilder notes, string dumpTag)
        {
            bool decked = c.Decked;
            int cx = TileW / 2 + Mathf.RoundToInt(c.ColumnMetres * pxPerMetre);
            var tops = new List<int>(); var waters = new List<int>(); var gunwales = new List<int>();
            for (int dx = -2; dx <= 2; dx += 2)
            {
                int x = Mathf.Clamp(cx + dx, 0, TileW - 1);
                int top = -1;
                for (int y = 0; y < TileH; y++) if (Changed(At(with, x, y), At(without, x, y))) { top = y; break; }
                if (top < 0) continue;
                // A decked hull: down through her cockpit to the end of the deck paint; that is her near
                // gunwale. The dory: from her top.
                int from = top, gunwale = -1;
                if (decked)
                {
                    // The LAST deck-paint row in the column is the cockpit sole's near edge (a far-side
                    // deck strip above it is not).
                    int lastDeck = -1;
                    for (int y = TileH - 1; y >= top; y--) if (IsDeck(At(with, x, y))) { lastDeck = y; break; }
                    if (lastDeck < 0 || lastDeck + 1 >= TileH) continue;
                    gunwale = lastDeck + 1;
                    from = gunwale;
                }
                // Then down her outside until the first row she no longer changes: the sea.
                int water = -1;
                for (int y = from; y + SeaRunRows < TileH && water < 0; y++)
                {
                    int run = 0;
                    while (run < SeaRunRows && !Changed(At(with, x, y + run), At(without, x, y + run))) run++;
                    if (run == SeaRunRows) water = y;
                }
                if (water < 0) continue;
                tops.Add(top); waters.Add(water); if (gunwale >= 0) gunwales.Add(gunwale);
            }
            shot.TopRow = Median(tops);
            shot.WaterRow = Median(waters);
            shot.GunwaleRow = decked ? Median(gunwales) : -1;
            if (dumpTag != null && shot.WaterRow > 0)
            {
                notes.Append($"column dump {dumpTag} x={cx} (row: with | without, gamma):");
                int from = shot.GunwaleRow > 0 ? shot.GunwaleRow - 8 : shot.WaterRow - 30;
                for (int y = Mathf.Max(0, from); y < Mathf.Min(TileH, shot.WaterRow + 16); y += 2)
                {
                    Color a = At(with, cx, y), b = At(without, cx, y);
                    if (QualitySettings.activeColorSpace == ColorSpace.Linear) { a = a.gamma; b = b.gamma; }
                    notes.Append(string.Format(CultureInfo.InvariantCulture, " {0}:{1:0.00},{2:0.00},{3:0.00}|{4:0.00},{5:0.00},{6:0.00}",
                        y, a.r, a.g, a.b, b.r, b.g, b.b));
                }
                notes.AppendLine();
            }
        }
        static readonly FieldInfo HasInteriorFaces = typeof(IsoFacetHullRenderer).GetField("_hasInteriorFaces",
            BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly PropertyInfo DepthHeave = typeof(IsoFacetHullRenderer).GetProperty("ReflectionDepthHeave",
            BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>
        /// <b>Is the displaced sea's watertight clamp what holds her waterline down?</b> On the same frame
        /// (the sea-alone shot is reused, nothing has moved): her clamp state and the heave the clamp hands
        /// her depth, then the topside again with the clamp off, and with its deck line raised by her own
        /// load sink. The clamp as shipped is restored before the next hull.
        /// </summary>
        void ProbeClamp(Case c, Shot shot, BoatHullDef hull, GameObject boatGo, Camera camera, RenderTexture target,
                        Texture2D read, Color[] seaAlone, float pxPerMetre, StringBuilder notes)
        {
            var renderer = boatGo.GetComponentInChildren<IsoFacetHullRenderer>();
            HullMeshDef mesh = hull.Visual != null ? hull.Visual.HullMesh : null;
            if (renderer == null || mesh == null) { notes.AppendLine($"clamp probe {c.Label}: no mesh renderer"); return; }
            float deck = mesh.WatertightDeckHeightMeters, halfBeam = mesh.WatertightHalfBeamMeters;
            float heave = renderer.HeavePixels / Mathf.Max(1, mesh.PxPerMetre);
            float zShipped = (float)DepthHeave.GetValue(renderer);

            renderer.SetWatertightClamp(0f, halfBeam);
            renderer.ApplyPose();
            float zOff = (float)DepthHeave.GetValue(renderer);
            var off = new Shot { Zoom = c.Zoom };
            MeasureColumn(c, off, Render(camera, target, read), seaAlone, pxPerMetre, notes, null);
            shot.ClampOffTopside = off.TopsideArt;

            renderer.SetWatertightClamp(deck + shot.Sink, halfBeam);
            renderer.ApplyPose();
            float zFollow = (float)DepthHeave.GetValue(renderer);
            var follow = new Shot { Zoom = c.Zoom };
            MeasureColumn(c, follow, Render(camera, target, read), seaAlone, pxPerMetre, notes, null);
            shot.ClampFollowTopside = follow.TopsideArt;

            renderer.SetWatertightClamp(deck, halfBeam);
            renderer.ApplyPose();
            notes.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "clamp probe {0}: mask {1} interior faces {2} (mask supersedes the clamp: {3}); deck {4:0.00} m, sink {5:0.000} m; " +
                "heave {6:0.000} m, depth heave shipped {7:0.000} / clamp off {8:0.000} / deck line + sink {9:0.000} m; " +
                "topside art px shipped {10:0.0} / clamp off {11:0.0} / deck line + sink {12:0.0}; water row {13} / {14} / {15}",
                c.Label, IsoFacetHullFeature.InteriorMaskEnabled, HasInteriorFaces.GetValue(renderer),
                IsoFacetHullFeature.InteriorMaskEnabled && (bool)HasInteriorFaces.GetValue(renderer),
                deck, shot.Sink, heave, zShipped, zOff, zFollow, shot.TopsideArt, off.TopsideArt, follow.TopsideArt,
                shot.WaterRow, off.WaterRow, follow.WaterRow));
        }

        static void WriteSheet(Color32[] sheet, int sheetW, string file)
        {
            int sheetH = sheet.Length / sheetW;
            var png = new Texture2D(sheetW, sheetH, TextureFormat.RGBA32, false);
            var flipped = new Color32[sheet.Length];
            for (int y = 0; y < sheetH; y++) Array.Copy(sheet, y * sheetW, flipped, (sheetH - 1 - y) * sheetW, sheetW);
            png.SetPixels32(flipped);
            png.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllBytes(file, png.EncodeToPNG());
            Object.DestroyImmediate(png);
        }

        static int Median(List<int> v)
        {
            if (v.Count == 0) return -1;
            v.Sort();
            return v[v.Count / 2];
        }

        static void Paint(Color32[] sheet, int sheetW, Case c, int mode, Color[] px, Shot shot)
        {
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            int ox = c.Column * TileW, oy = mode * (TileH + LabelH) + LabelH;
            for (int y = 0; y < TileH; y++)
                for (int x = 0; x < TileW; x++)
                {
                    Color p = At(px, x, y);
                    if (linear) p = p.gamma;
                    sheet[(oy + y) * sheetW + ox + x] = (Color32)new Color(Mathf.Clamp01(p.r), Mathf.Clamp01(p.g), Mathf.Clamp01(p.b), 1f);
                }
            // Edge ticks: red at the hull origin's row, cyan at the measured waterline, yellow at the gunwale.
            Tick(sheet, sheetW, ox, oy, TileH / 2, new Color32(255, 80, 80, 255));
            if (shot.WaterRow >= 0) Tick(sheet, sheetW, ox, oy, shot.WaterRow, new Color32(80, 230, 255, 255));
            if (shot.GunwaleRow >= 0) Tick(sheet, sheetW, ox, oy, shot.GunwaleRow, new Color32(255, 230, 80, 255));
            // The measured column, a short white stub at the top and bottom edges.
            int cx = ox + TileW / 2 + Mathf.RoundToInt(c.ColumnMetres * ArtPxPerMetre * c.Zoom);
            for (int t = 0; t < 16; t++)
            {
                sheet[(oy + t) * sheetW + cx] = new Color32(255, 255, 255, 255);
                sheet[(oy + TileH - 1 - t) * sheetW + cx] = new Color32(255, 255, 255, 255);
            }
            int ly = mode * (TileH + LabelH) + 8;
            DrawText(sheet, sheetW, ox + 10, ly, (mode == 0 ? "FLAT SEA  " : "DISPLACED SEA  ") + c.Label, new Color32(255, 255, 255, 255));
            DrawText(sheet, sheetW, ox + 10, ly + 28, string.Format(CultureInfo.InvariantCulture,
                "LOAD {0:0} KG  SINK {1:0.0} CM  TRIM {2:0.0}  X{3} ZOOM", c.LoadKg, shot.Sink * 100f, shot.Trim, c.Zoom),
                new Color32(220, 220, 160, 255));
            DrawText(sheet, sheetW, ox + 10, ly + 56, string.Format(CultureInfo.InvariantCulture,
                "ART PX: HULL ABOVE SEA {0:0.0}  TOPSIDE {1:0.0}  TOP ROW {2:0.0}", shot.HullArt, shot.TopsideArt, shot.TopArt),
                new Color32(160, 255, 200, 255));
            DrawText(sheet, sheetW, ox + 10, ly + 84, string.Format(CultureInfo.InvariantCulture,
                "TOP {0:0.00} M/S  COAST {1:0.0} S  TURN 90 {2:0.0} S", c.Top, c.Coast, c.Turn90), new Color32(160, 220, 255, 255));
        }

        static void Tick(Color32[] sheet, int sheetW, int ox, int oy, int row, Color32 colour)
        {
            if (row < 0 || row >= TileH) return;
            for (int t = 0; t < 36; t++)
            {
                sheet[(oy + row) * sheetW + ox + t] = colour;
                sheet[(oy + row) * sheetW + ox + TileW - 1 - t] = colour;
            }
        }

        GameObject Build(Case c, BoatHullDef hull, Vector2 at, out BoatController boat)
        {
            var go = Keep(new GameObject("Load_" + c.Label.Replace(' ', '_')));
            go.transform.position = new Vector3(at.x, at.y, 0f);
            boat = go.AddComponent<BoatController>();
            boat.enabled = false;                      // stepped by hand: TickUnmannedDrift + Simulate
            var capsule = go.GetComponent<CapsuleCollider2D>();
            capsule.direction = CapsuleDirection2D.Vertical;
            capsule.size = PlayerHullCapsule;
            capsule.offset = Vector2.zero;
            boat.SetLocalSeabedDepth(50f);
            boat.SetHull(hull);
            var rb = go.GetComponent<Rigidbody2D>();
            rb.rotation = -90f;                        // bow to the east: beam-on to the camera
            go.transform.rotation = Quaternion.Euler(0f, 0f, -90f);
            var tank = go.GetComponent<BoatFuelTank>();
            if (tank != null && hull.FuelCapacityLitres > 0f)
            {
                tank.Configure(hull);
                tank.Deliver(hull.FuelCapacityLitres);   // brim-full, as she starts (fuel weighs nothing as shipped)
            }
            if (c.Traps > 0) go.AddComponent<DeckLoadWeight>().Set(c.Traps,
                    AssetDatabase.LoadAssetAtPath<HiddenHarbours.Fishing.TrapDef>(LobsterTrapPath).MassKg);   // the trap's own mass
            if (c.FullHold)
            {
                var hold = go.AddComponent<ShipHold>();
                hold.SetHull(hull);
                var items = new List<CatchItem>();
                for (int i = 0; i < hull.HoldUnits; i++)
                    items.Add(new CatchItem("fish.atlantic_cod", "Atlantic cod", FishCategory.InshoreGroundfish,
                                            CatchUnitKg, 10, 0.5f));
                hold.ReplaceAll(items);
            }
            return go;
        }

        void Measure(Case c)
        {
            var hull = AssetDatabase.LoadAssetAtPath<BoatHullDef>(c.Path);
            Assert.IsNotNull(hull, c.Path);
            GameObject go = Build(c, hull, new Vector2(-5000f - _made.Count * 200f, -5000f), out BoatController boat);
            var rb = go.GetComponent<Rigidbody2D>();
            bool engine = BoatController.UsesEngineHelm(hull.Propulsion);
            float dt = Time.fixedDeltaTime;

            void Drive(float ahead, float helm)
            {
                if (engine) boat.SetControl(ahead, helm);
                else boat.SetOarInput(ahead > 0f && helm >= 0f ? ahead : 0f, ahead > 0f && helm <= 0f ? ahead : 0f, false);
            }
            float Speed() => Vector2.Dot(rb.linearVelocity, (Vector2)go.transform.up);
            void Step() { boat.TickUnmannedDrift(); Physics2D.Simulate(dt); }

            // Top speed: full ahead until she stops gathering way.
            Drive(1f, 0f);
            float t = 0f, top = 0f, lastCheck = 0f, lastSpeed = 0f;
            while (t < MaxDriveSeconds)
            {
                Step(); t += dt;
                top = Mathf.Max(top, Speed());
                if (t - lastCheck >= 2f)
                {
                    float v = Speed();
                    if (t > 4f && Mathf.Abs(v - lastSpeed) < 1e-3f * Mathf.Max(0.1f, v)) break;
                    lastSpeed = v; lastCheck = t;
                }
            }
            c.Top = top;
            BoatLoadEffect e = boat.LoadEffect;
            c.LoadKg = e.LoadKg; c.SpeedFactor = e.SpeedFactor; c.InertiaFactor = e.InertiaFactor; c.TurnFactor = e.TurnFactor;

            // Time to 90 % of that top from rest.
            rb.linearVelocity = Vector2.zero; rb.angularVelocity = 0f;
            t = 0f;
            while (t < MaxDriveSeconds && Speed() < 0.9f * top) { Step(); t += dt; }
            c.SecondsTo90 = t;

            // Coast: from her top speed, everything off.
            rb.linearVelocity = (Vector2)go.transform.up * top; rb.angularVelocity = 0f;
            Drive(0f, 0f);
            t = 0f;
            while (t < MaxCoastSeconds && rb.linearVelocity.magnitude > StoppedMps) { Step(); t += dt; }
            c.Coast = t;

            // Turn: from her top speed, full helm (the engine's rudder at full throttle; one oar for the dory).
            rb.linearVelocity = (Vector2)go.transform.up * top; rb.angularVelocity = 0f;
            float start = rb.rotation;
            Drive(1f, 1f);
            t = 0f;
            float peakRate = 0f;
            while (t < MaxTurnSeconds && Mathf.Abs(rb.rotation - start) < 90f)
            {
                Step(); t += dt;
                peakRate = Mathf.Max(peakRate, Mathf.Abs(rb.angularVelocity));
            }
            c.Turn90 = t;
            Drive(0f, 0f);
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[boat-load-feel] {0}: load {1:0.0} kg, body mass {2:0.00}, inertia {3:0.000}, top {4:0.000} m/s, 90% in {5:0.0} s, " +
                "coast {6:0.0} s, turn 90 {7:0.00} s (peak {8:0.0} deg/s)",
                c.Label, c.LoadKg, rb.mass, rb.inertia, c.Top, c.SecondsTo90, c.Coast, c.Turn90, peakRate));
            go.SetActive(false);
        }

        // ---- a 3x5 bitmap font, scaled, for the labels ----
        static readonly Dictionary<char, string> Font = new Dictionary<char, string>
        {
            ['0'] = "111101101101111", ['1'] = "010110010010111", ['2'] = "111001111100111", ['3'] = "111001111001111",
            ['4'] = "101101111001001", ['5'] = "111100111001111", ['6'] = "111100111101111", ['7'] = "111001001001001",
            ['8'] = "111101111101111", ['9'] = "111101111001111", ['A'] = "010101111101101", ['B'] = "110101110101110",
            ['C'] = "011100100100011", ['D'] = "110101101101110", ['E'] = "111100110100111", ['F'] = "111100110100100",
            ['G'] = "011100101101011", ['H'] = "101101111101101", ['I'] = "111010010010111", ['J'] = "001001001101010",
            ['K'] = "101101110101101", ['L'] = "100100100100111", ['M'] = "101111111101101", ['N'] = "110101101101101",
            ['O'] = "010101101101010", ['P'] = "110101110100100", ['Q'] = "010101101110011", ['R'] = "110101110101101",
            ['S'] = "011100010001110", ['T'] = "111010010010010", ['U'] = "101101101101111", ['V'] = "101101101101010",
            ['W'] = "101101111111101", ['X'] = "101101010101101", ['Y'] = "101101010010010", ['Z'] = "111001010100111",
            ['.'] = "000000000000010", ['-'] = "000000111000000", [':'] = "000010000010000", ['/'] = "001001010100100",
            ['+'] = "000010111010000", [' '] = "000000000000000",
        };

        static void DrawText(Color32[] sheet, int sheetW, int x, int y, string text, Color32 colour)
        {
            int sheetH = sheet.Length / sheetW;
            foreach (char ch in text.ToUpperInvariant())
            {
                if (Font.TryGetValue(ch, out string bits))
                    for (int r = 0; r < 5; r++)
                        for (int col = 0; col < 3; col++)
                            if (bits[r * 3 + col] == '1')
                                for (int dy = 0; dy < Glyph; dy++)
                                    for (int dx = 0; dx < Glyph; dx++)
                                    {
                                        int px = x + col * Glyph + dx, py = y + r * Glyph + dy;
                                        if (px >= 0 && px < sheetW && py >= 0 && py < sheetH) sheet[py * sheetW + px] = colour;
                                    }
                x += 4 * Glyph;
            }
        }
    }
}
#endif
