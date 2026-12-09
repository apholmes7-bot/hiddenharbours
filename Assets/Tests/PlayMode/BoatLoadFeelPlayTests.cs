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
    /// <see cref="DeckLoadWeight"/> (32 kg each) and the rowed dory empty and with a full hold, each driven
    /// through her real <see cref="BoatController"/> force pass on a glass sea with no wind and no tide:
    /// the top speed she reaches, the seconds she takes to coast down to <see cref="StoppedMps"/>, and the
    /// seconds a full helm takes to swing her 90 degrees from her top speed. Then each is skinned on the
    /// committed South Water and shot beam-on, so the waterline she settles at can be compared across
    /// loads (the tick marks at each tile's edges sit at the hull's origin, the same screen row in every
    /// tile of a row).
    ///
    /// <para>Opt-in evidence, GPU only. The picture lands at <c>HH_BOAT_LOAD_FEEL_PNG</c> (else the temp
    /// cache), the numbers at <c>HH_BOAT_LOAD_FEEL_NUMBERS</c>. The assertions are the direction of each
    /// effect: a heavier boat is never faster, never stops sooner and never turns quicker.</para>
    /// </summary>
    public class BoatLoadFeelPlayTests
    {
        const string LobsterPath = "Assets/_Project/Data/Boats/LobsterBoat.asset";
        const string DoryPath = "Assets/_Project/Data/Boats/Dory.asset";
        const float TrapKg = 32f, CatchUnitKg = 5f, StoppedMps = 0.1f;
        const float MaxDriveSeconds = 240f, MaxCoastSeconds = 400f, MaxTurnSeconds = 120f;
        const int TileW = 960, TileH = 480, LabelH = 96, Glyph = 4;
        const int Seed = 4242;
        static readonly Vector2 Station = new Vector2(500f, -300f);   // the South Water's deep mud

        static readonly MethodInfo PushUniforms = typeof(WaterSurface).GetMethod("PushUniforms",
            BindingFlags.Instance | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
        static readonly MethodInfo SyncDisplaced = typeof(DisplacedWaterSurface).GetMethod("SyncUniforms",
            BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(bool) }, null);

        sealed class Case
        {
            public string Label, Path;
            public int Traps;
            public bool FullHold;
            public int Row, Column;
            public float LoadKg, Top, SecondsTo90, Coast, Turn90, Sink, Trim;
            public float SpeedFactor, InertiaFactor, TurnFactor;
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

        [UnityTest, Order(10000), Timeout(900000)]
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

            var cases = new List<Case>
            {
                new Case { Label = "LOBSTER BOAT 0 TRAPS", Path = LobsterPath, Traps = 0, Row = 0, Column = 0 },
                new Case { Label = "LOBSTER BOAT 25 TRAPS", Path = LobsterPath, Traps = 25, Row = 0, Column = 1 },
                new Case { Label = "LOBSTER BOAT 125 TRAPS", Path = LobsterPath, Traps = 125, Row = 0, Column = 2 },
                new Case { Label = "DORY EMPTY", Path = DoryPath, Row = 1, Column = 0 },
                new Case { Label = "DORY FULL HOLD", Path = DoryPath, FullHold = true, Row = 1, Column = 1 },
            };

            // ---- the numbers: her real force pass, stepped by hand on a glass sea ----
            Physics2D.simulationMode = SimulationMode2D.Script;
            foreach (Case c in cases) Measure(c);
            Physics2D.simulationMode = _simulationMode;

            // ---- the picture: each hull skinned on the committed open water, beam-on ----
            string path = WaterSceneTemplate.ScenePathFor(SouthWaterPlan.SceneName);
            yield return HiddenHarbours.Tests.Support.SceneSettle.LoadInPlayMode(path,
                new LoadSceneParameters(LoadSceneMode.Additive));
            _scene = SceneManager.GetSceneByPath(path);
            Assert.IsTrue(_scene.IsValid() && _scene.isLoaded, path);
            yield return null;
            GameServices.Config = config;
            GameServices.Clock = clock;
            GameServices.Environment = glass;

            WaterSurface surface = null;
            foreach (var root in _scene.GetRootGameObjects())
            {
                surface = surface != null ? surface : root.GetComponentInChildren<WaterSurface>();
                foreach (var cam in root.GetComponentsInChildren<Camera>())
                    if (cam.enabled) { _cameras.Add(cam); cam.enabled = false; }
            }
            Assert.IsNotNull(surface, "the scene has a sea");
            var bridge = Keep(new GameObject("PlateWaveBridge")).AddComponent<WaveFieldBridge>();

            var camGo = Keep(new GameObject("LoadPlateCamera"));
            var camera = camGo.AddComponent<Camera>();
            camera.enabled = false;
            camera.orthographic = true;
            camera.nearClipPlane = 1;
            camera.farClipPlane = 600;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.08f, .12f, .16f, 1);
            camera.allowHDR = false;
            camera.allowMSAA = false;
            var target = Keep(new RenderTexture(TileW, TileH, 24, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear));
            camera.targetTexture = target;
            var read = Keep(new Texture2D(TileW, TileH, TextureFormat.RGBAFloat, false, true));

            int columns = 3, rows = 2;
            int sheetW = columns * TileW, sheetH = rows * (TileH + LabelH);
            var sheet = new Color32[sheetW * sheetH];   // top-down rows
            for (int i = 0; i < sheet.Length; i++) sheet[i] = new Color32(24, 26, 30, 255);

            foreach (Case c in cases)
            {
                var hull = AssetDatabase.LoadAssetAtPath<BoatHullDef>(c.Path);
                Vector2 at = Station + new Vector2(c.Column * 60f, c.Row * 60f);
                GameObject boatGo = Build(c, hull, at, out BoatController boat);
                boat.TickUnmannedDrift();   // her ledger reads her hull and resolves the load
                BoatHullSkinner.Apply(boatGo, hull.Visual, boat, new BoatHullSkinner.Options { SkipOars = true });
                var ledger = boatGo.GetComponent<BoatLoadAboard>();
                var driver = boatGo.GetComponent<MeshHullDriver>();

                float halfHeight = hull.LengthMeters * 0.4f;
                camera.orthographicSize = halfHeight;
                camera.transform.position = new Vector3(at.x, at.y, -100);
                for (int f = 0; f < 3; f++) yield return null;
                clock.TotalSeconds += 60;   // the drawn sink eases on the game clock: let it arrive
                for (int f = 0; f < 3; f++) yield return null;
                bridge.SendMessage("Update");
                PushUniforms.Invoke(surface, null);
                var displaced = surface.GetComponent<DisplacedWaterSurface>();
                if (displaced != null && displaced.Displaced) SyncDisplaced.Invoke(displaced, new object[] { false });
                Shader.SetGlobalVector("_DayNightTint", Color.white);
                Shader.SetGlobalFloat("_SunElevation", 1);
                Shader.SetGlobalVector("_SunDir", new Vector4(.4f, .8f, 0, 0));
                if (driver != null) driver.Drive();

                c.Sink = driver != null ? driver.LoadSinkMeters : -1f;
                c.Trim = driver != null ? driver.LoadTrimDegrees : -1f;
                Debug.Log($"[boat-load-feel] {c.Label}: ledger {(ledger != null ? ledger.LoadKg : -1f):0.0} kg, " +
                          $"drawn sink {c.Sink * 100f:0.0} cm, trim {c.Trim:0.00} deg, displaced sea " +
                          $"{DisplacedSea.IsActive}, mesh driver {(driver != null)}");

                camera.Render();
                var prior = RenderTexture.active;
                RenderTexture.active = target;
                read.ReadPixels(new Rect(0, 0, TileW, TileH), 0, 0);
                read.Apply();
                RenderTexture.active = prior;
                Color[] px = read.GetPixels();
                bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
                int ox = c.Column * TileW, oy = c.Row * (TileH + LabelH) + LabelH;
                for (int y = 0; y < TileH; y++)
                    for (int x = 0; x < TileW; x++)
                    {
                        Color p = px[(TileH - 1 - y) * TileW + x];
                        if (linear) p = p.gamma;
                        sheet[(oy + y) * sheetW + ox + x] = (Color32)new Color(Mathf.Clamp01(p.r), Mathf.Clamp01(p.g), Mathf.Clamp01(p.b), 1f);
                    }
                // Origin ticks: the hull's origin row, the same row in every tile.
                for (int t = 0; t < 24; t++)
                {
                    sheet[(oy + TileH / 2) * sheetW + ox + t] = new Color32(255, 80, 80, 255);
                    sheet[(oy + TileH / 2) * sheetW + ox + TileW - 1 - t] = new Color32(255, 80, 80, 255);
                }
                int ly = c.Row * (TileH + LabelH) + 8;
                DrawText(sheet, sheetW, ox + 10, ly, c.Label, new Color32(255, 255, 255, 255));
                DrawText(sheet, sheetW, ox + 10, ly + 30, string.Format(CultureInfo.InvariantCulture,
                    "LOAD {0:0} KG  SINK {1:0.0} CM  TRIM {2:0.0}", c.LoadKg, c.Sink * 100f, c.Trim), new Color32(220, 220, 160, 255));
                DrawText(sheet, sheetW, ox + 10, ly + 60, string.Format(CultureInfo.InvariantCulture,
                    "TOP {0:0.00} M/S  COAST {1:0.0} S  TURN 90 {2:0.0} S", c.Top, c.Coast, c.Turn90), new Color32(160, 220, 255, 255));
                boatGo.SetActive(false);
            }

            var png = new Texture2D(sheetW, sheetH, TextureFormat.RGBA32, false);
            var flipped = new Color32[sheet.Length];
            for (int y = 0; y < sheetH; y++) Array.Copy(sheet, y * sheetW, flipped, (sheetH - 1 - y) * sheetW, sheetW);
            png.SetPixels32(flipped);
            png.Apply();
            string file = System.Environment.GetEnvironmentVariable("HH_BOAT_LOAD_FEEL_PNG");
            if (string.IsNullOrEmpty(file)) file = Path.Combine(Application.temporaryCachePath, "boat-load-feel", "boat-load-feel.png");
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllBytes(file, png.EncodeToPNG());
            Object.DestroyImmediate(png);

            var numbers = new StringBuilder();
            numbers.AppendLine("case\tload_kg\tspeed_f\tinertia_f\tturn_f\ttop_mps\tto90pct_s\tcoast_to_" +
                               StoppedMps.ToString(CultureInfo.InvariantCulture) + "_s\tturn90_s\tsink_cm\ttrim_deg");
            foreach (Case c in cases)
                numbers.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "{0}\t{1:0.0}\t{2:0.000}\t{3:0.000}\t{4:0.000}\t{5:0.000}\t{6:0.0}\t{7:0.0}\t{8:0.00}\t{9:0.00}\t{10:0.00}",
                    c.Label, c.LoadKg, c.SpeedFactor, c.InertiaFactor, c.TurnFactor, c.Top, c.SecondsTo90, c.Coast,
                    c.Turn90, c.Sink * 100f, c.Trim));
            string numbersFile = System.Environment.GetEnvironmentVariable("HH_BOAT_LOAD_FEEL_NUMBERS");
            if (!string.IsNullOrEmpty(numbersFile))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(numbersFile));
                File.WriteAllText(numbersFile, numbers.ToString());
            }
            Debug.Log("[boat-load-feel] PLATE " + file + "\n" + numbers);

            // The direction of every effect, case against the lighter case before it on the same hull.
            for (int i = 1; i < cases.Count; i++)
            {
                Case a = cases[i - 1], b = cases[i];
                if (a.Path != b.Path) continue;
                Assert.LessOrEqual(b.Top, a.Top + 1e-3f, $"{b.Label} is no faster than {a.Label}");
                Assert.GreaterOrEqual(b.Coast, a.Coast - 0.05f, $"{b.Label} coasts no shorter than {a.Label}");
                Assert.GreaterOrEqual(b.Turn90, a.Turn90 - 0.05f, $"{b.Label} turns no quicker than {a.Label}");
            }
        }

        GameObject Build(Case c, BoatHullDef hull, Vector2 at, out BoatController boat)
        {
            var go = Keep(new GameObject("Load_" + c.Label.Replace(' ', '_')));
            go.transform.position = new Vector3(at.x, at.y, 0f);
            boat = go.AddComponent<BoatController>();
            boat.enabled = false;                      // stepped by hand: TickUnmannedDrift + Simulate
            boat.SetLocalSeabedDepth(50f);
            boat.SetHull(hull);
            var rb = go.GetComponent<Rigidbody2D>();
            rb.rotation = -90f;                        // bow to the east: beam-on to the camera
            go.transform.rotation = Quaternion.Euler(0f, 0f, -90f);
            var tank = go.GetComponent<BoatFuelTank>();
            if (tank != null && hull.FuelCapacityLitres > 0f)
            {
                tank.Configure(hull);
                tank.Deliver(hull.FuelCapacityLitres);   // brim-full: fuel weighs
            }
            if (c.Traps > 0) go.AddComponent<DeckLoadWeight>().Set(c.Traps, TrapKg);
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
            while (t < MaxTurnSeconds && Mathf.Abs(rb.rotation - start) < 90f) { Step(); t += dt; }
            c.Turn90 = t;
            Drive(0f, 0f);
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "[boat-load-feel] {0}: load {1:0.0} kg, top {2:0.000} m/s, 90% in {3:0.0} s, coast {4:0.0} s, turn 90 {5:0.00} s",
                c.Label, c.LoadKg, c.Top, c.SecondsTo90, c.Coast, c.Turn90));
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
            [' '] = "000000000000000",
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
