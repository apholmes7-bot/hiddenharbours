using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
#if UNITY_EDITOR
using UnityEditor;
#endif
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// New hulls: the lease scow, the sea kayak (bake 1), the oyster skiff and the canoe (bake 2), each afloat on
    /// St Peters' sea beside the dory for scale, a skipper standing aboard each. Both boats are spawned by
    /// this test alone, as moored hulls from runtime owner records (no scene placement, no offer, no
    /// save). Three headings, noon and the half hour before sunset, at each hull's own game zoom, with a
    /// 2x close-up cut from the same frame; then one row at noon in a raised sea at her crest and her trough,
    /// so the waterline is seen while she rocks. HH_NEW_HULLS_BOATS (a comma list of boat asset names)
    /// narrows the sheet. A plate, not a gate: one review sheet, PNGs outside the repo.
    /// </summary>
    public class NewHullsPlatePlayTests
    {
        const string SheetVariable = "HH_NEW_HULLS_SHEET";
        const string BoatsVariable = "HH_NEW_HULLS_BOATS";
        static readonly string[] AllBoats = { "LeaseScow", "SeaKayak", "OysterSkiff", "Canoe" };
        /// <summary>The rocking row's sea: state 4 of 7, the oyster skiff's own limit (a moderate sea at
        /// 3 of 7 barely moved the hulls on the first plate).</summary>
        const float RockingSea01 = 4f / 7f;
        /// <summary>The rocking row's heading, the engine seconds the sea runs before sampling, and the
        /// sampling: <see cref="SeaSamples"/> instants <see cref="SeaSampleSeconds"/> apart, of which the
        /// two nearest the crest (90 degrees) and the trough (270 degrees) of the hull's own rock are kept.</summary>
        const float SeaHeading = 30f, SeaSettleSeconds = 3f, SeaSampleSeconds = 0.35f;
        const int SeaSamples = 16;                   // 16 x 0.35 s spans a whole rock cycle and more
        /// <summary>The largest single seek while the sea is moved on, game seconds.</summary>
        const float SeaSubStepSeconds = 0.05f;
        const float CrestPhase = 90f, TroughPhase = 270f;
        const string SeaRow = "sea";
        static readonly float[] Headings = { 30f, 135f, 250f };
        const int TileW = 640, TileH = 400, Gap = 8;
        /// <summary>Clear water between the two hulls' sides, metres.</summary>
        const float SideGapMeters = 1.5f;
        /// <summary>The owner records whose skippers stand aboard: a dory hand, and a second for the dory.</summary>
        const string SkipperOwner = "Assets/_Project/Data/Boats/Owners/BernardCeleste.asset";
        const string DoryOwnerSkipper = "Assets/_Project/Data/Boats/Owners/ArsenaultLeo.asset";

        WharfNightStage _stage;
        HiddenHarbours.Environment.EnvironmentService _env;
        readonly HashSet<GameObject> _before = new();
        readonly List<Object> _made = new();
        bool _loaded, _intro;

        static string Plates => Path.Combine(Directory.GetParent(Application.dataPath).FullName,
            "artifacts/new-hulls/plates");

        [UnitySetUp]
        public IEnumerator Snapshot()
        {
            foreach (var root in PersistentRoots()) _before.Add(root);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Restore()
        {
            Time.timeScale = 1f;
            if (_env != null) { _env.DevForceSeaState = false; _env = null; }
            if (GameServices.Clock != null) GameServices.Clock.TimeScale = 1f;
            foreach (var o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
            if (_stage != null) yield return _stage.TearDown();
            if (!_loaded) yield break;
            foreach (var root in PersistentRoots()) if (root != null && !_before.Contains(root)) Object.DestroyImmediate(root);
            GameServices.Reset();
            GameServices.OpeningCinematicRunning = _intro;
            ShellFlow.Reset(); InteractionGate.Reset();
            _before.Clear(); _stage = null; _loaded = false;
            yield return null;
        }

        static GameObject[] PersistentRoots()
        {
            var probe = new GameObject("NewHullsPlateRootProbe");
            Object.DontDestroyOnLoad(probe);
            var scene = probe.scene;
            Object.DestroyImmediate(probe);
            return scene.GetRootGameObjects();
        }

        [UnityTest]
        public IEnumerator NewHulls_BesideTheDory_DayAndSunset_AndRockingInARaisedSea()
        {
            WharfNightStage.RequireAGraphicsDevice();
#if UNITY_EDITOR
            var dory = Load<BoatHullDef>("Assets/_Project/Data/Boats/Dory.asset");
            var skipperA = Load<BoatOwnerDef>(SkipperOwner).Skipper;
            var skipperB = Load<BoatOwnerDef>(DoryOwnerSkipper).Skipper;
            Assert.IsNotNull(skipperA, "a skipper to stand aboard"); Assert.IsNotNull(skipperB, "a skipper for the dory");
            var hulls = new List<BoatHullDef>();
            string only = System.Environment.GetEnvironmentVariable(BoatsVariable);
            string[] boats = string.IsNullOrEmpty(only) ? AllBoats : only.Split(',');
            foreach (string b in boats) hulls.Add(Load<BoatHullDef>("Assets/_Project/Data/Boats/" + b + ".asset"));

            _intro = GameServices.OpeningCinematicRunning; _loaded = true;
            _stage = new WharfNightStage("StPeters", Plates);
            yield return _stage.Load();
            ShellFlow.Reset(); InteractionGate.Reset(); GameServices.OpeningCinematicRunning = false;
            yield return _stage.SetNight(12f);
            var picker = Object.FindFirstObjectByType<DevBoatPicker>();
            Assert.IsNotNull(picker, "the scene's own boat, to search for open sea from");
            Vector2 sea = FindSea(picker.transform.position, 1.5f, out float depth);
            yield return _stage.FrameOn(sea);

            float sunset = DaylightHours.Shared != null ? DaylightHours.Shared.SunsetHour : 20f;
            float dusk = Mathf.Min(sunset - 0.5f, 19.9f);
            var hours = new[] { ("noon", 12f), ("sunset", dusk) };
            var tiles = new Dictionary<string, Color32[]>();
            var caption = new StringBuilder();
            caption.AppendLine($"St Peters sea at {sea} ({depth:0.0} m); sunset {sunset:0.00} h, plate hour {dusk:0.00} h");

            for (int t = 0; t < hours.Length; t++)
            {
                if (t > 0) yield return _stage.SetNight(hours[t].Item2);
                foreach (BoatHullDef hull in hulls)
                {
                    // Game zoom: the framing the game gives this hull when she is the active boat.
                    EventBus.Publish(new ActiveBoatChanged(hull.Id, hull.CameraWorldHeightMeters, hull.LengthMeters));
                    foreach (float heading in Headings)
                    {
                        float newHalf = HalfBeam(hull), doryHalf = HalfBeam(dory);
                        Vector2 bow = new Vector2(Mathf.Sin(heading * Mathf.Deg2Rad), Mathf.Cos(heading * Mathf.Deg2Rad));
                        Vector2 starboard = new Vector2(bow.y, -bow.x);
                        Vector2 at = sea;
                        Vector2 doryAt = sea + starboard * (newHalf + doryHalf + SideGapMeters);
                        var boat = Spawn(hull, skipperA, at, heading);
                        var beside = Spawn(dory, skipperB, doryAt, heading);
                        yield return _stage.ReFrameOn((at + doryAt) * .5f);
                        for (int i = 0; i < 4; i++) yield return null;
                        byte[] frame = _stage.Capture();
                        Vector3 vpBoat = _stage.Camera.WorldToViewportPoint(at);
                        Vector3 vpMid = _stage.Camera.WorldToViewportPoint((at + doryAt) * .5f);
                        string key = hull.Id + "|" + heading.ToString("000") + "|" + hours[t].Item1;
                        tiles[key + "|1x"] = Crop(frame, _stage.Width, _stage.Height, vpMid, 1);
                        tiles[key + "|2x"] = Crop(frame, _stage.Width, _stage.Height, vpBoat, 2);
                        caption.AppendLine($"{key}: presented {boat.IsPresented}/{beside.IsPresented}; skipper stand " +
                                           $"{boat.OccupantStandRigMeters} m (dory {beside.OccupantStandRigMeters}); " +
                                           $"ortho {_stage.Camera.orthographicSize:0.00} (camera height {hull.CameraWorldHeightMeters} m); " +
                                           $"boat viewport {vpBoat}; hour {GameServices.Clock.HourOfDay:0.00}");
                        Assert.IsTrue(boat.IsPresented, hull.Id + " drew");
                        Assert.That(vpBoat.x, Is.InRange(.05f, .95f)); Assert.That(vpBoat.y, Is.InRange(.05f, .95f));
                        Object.DestroyImmediate(boat.gameObject); Object.DestroyImmediate(beside.gameObject);
                    }
                }
            }

            // The rocking row: noon, a raised sea, the hull and the dory at one heading, at her crest and trough.
            yield return _stage.SetNight(12f);
            _env = Object.FindFirstObjectByType<HiddenHarbours.Environment.EnvironmentService>();
            Assert.IsNotNull(_env, "the region's environment, to raise the sea");
            _env.DevSeaState01 = RockingSea01;
            _env.DevForceSeaState = true;
            foreach (BoatHullDef hull in hulls)
            {
                EventBus.Publish(new ActiveBoatChanged(hull.Id, hull.CameraWorldHeightMeters, hull.LengthMeters));
                Vector2 bow = new Vector2(Mathf.Sin(SeaHeading * Mathf.Deg2Rad), Mathf.Cos(SeaHeading * Mathf.Deg2Rad));
                Vector2 starboard = new Vector2(bow.y, -bow.x);
                Vector2 doryAt = sea + starboard * (HalfBeam(hull) + HalfBeam(dory) + SideGapMeters);
                var boat = Spawn(hull, skipperA, sea, SeaHeading);
                var beside = Spawn(dory, skipperB, doryAt, SeaHeading);
                yield return _stage.ReFrameOn((sea + doryAt) * .5f);
                yield return RunTheSea(SeaSettleSeconds);
                var motion = boat.GetComponentInChildren<BoatWaveMotion>();
                Assert.IsNotNull(motion, hull.Id + ": no wave motion, so she cannot rock");
                Vector3 vpBoat = _stage.Camera.WorldToViewportPoint(sea);
                Vector3 vpMid = _stage.Camera.WorldToViewportPoint((sea + doryAt) * .5f);
                float bestCrest = float.MaxValue, bestTrough = float.MaxValue, crestPhase = 0f, troughPhase = 0f;
                var phases = new StringBuilder();
                for (int s = 0; s < SeaSamples; s++)
                {
                    if (s > 0) yield return RunTheSea(SeaSampleSeconds);
                    float phase = motion.RockPhaseDegrees;
                    phases.Append(phase.ToString("0", CultureInfo.InvariantCulture)).Append(' ');
                    float toCrest = Mathf.Abs(Mathf.DeltaAngle(phase, CrestPhase));
                    float toTrough = Mathf.Abs(Mathf.DeltaAngle(phase, TroughPhase));
                    int k = toCrest <= toTrough ? 0 : 1;      // the nearer of the two targets
                    if (k == 0 ? toCrest >= bestCrest : toTrough >= bestTrough) continue;
                    byte[] frame = _stage.Capture();
                    if (k == 0) { bestCrest = toCrest; crestPhase = phase; } else { bestTrough = toTrough; troughPhase = phase; }
                    string key = hull.Id + "|" + SeaRow + "|" + k;
                    tiles[key + "|1x"] = Crop(frame, _stage.Width, _stage.Height, vpMid, 1);
                    tiles[key + "|2x"] = Crop(frame, _stage.Width, _stage.Height, vpBoat, 2);
                }
                caption.AppendLine($"{hull.Id}|{SeaRow}: sea state {GameServices.Environment.Sample().SeaState01:0.00} " +
                                   $"(forced {RockingSea01:0.00}); rocking {motion.IsRocking}; sampled phases {phases}; " +
                                   $"kept crest {crestPhase:0} deg and trough {troughPhase:0} deg; hour {GameServices.Clock.HourOfDay:0.00}");
                Assert.IsTrue(boat.IsPresented, hull.Id + " drew in the raised sea");
                Object.DestroyImmediate(boat.gameObject); Object.DestroyImmediate(beside.gameObject);
            }
            _env.DevForceSeaState = false;

            string sheetPath = System.Environment.GetEnvironmentVariable(SheetVariable);
            if (string.IsNullOrEmpty(sheetPath)) sheetPath = Path.Combine(Application.temporaryCachePath, Plates, "new-hulls.png");
            WriteSheet(sheetPath, hulls, hours, tiles);
            File.WriteAllText(Path.ChangeExtension(sheetPath, ".txt"), caption.ToString());
            Debug.Log("[new-hulls] sheet " + sheetPath + "\n" + caption);
#else
            Assert.Ignore("Editor-authored plate");
            yield break;
#endif
        }

        /// <summary>Move the sea on by <paramref name="seconds"/> of game time, in small seeks with a
        /// rendered frame after each, so the hulls' rock (which reads the clock's flow, moved by a seek
        /// as by the hour) follows it through its smoothing. Letting the clock run on wall time left the
        /// first plate's sea at one phase: this fixture holds the clock at scale 0 for the hour's sake.</summary>
        static IEnumerator RunTheSea(float seconds)
        {
            Time.timeScale = 1f;
            int steps = Mathf.Max(1, Mathf.CeilToInt(seconds / SeaSubStepSeconds));
            for (int i = 0; i < steps; i++)
            {
                GameServices.Clock.SeekTo(GameServices.Clock.TotalSeconds + seconds / steps);
                yield return null;
            }
            Time.timeScale = 0f;
            for (int i = 0; i < 2; i++) yield return null;
        }

        MooredBoat Spawn(BoatHullDef hull, CharacterVisualDef skipper, Vector2 at, float heading)
        {
            var owner = ScriptableObject.CreateInstance<BoatOwnerDef>();
            owner.Id = "owner.plate_" + hull.Id.Replace("boat.", "");
            owner.DisplayName = "Plate";
            owner.Boat = hull;
            owner.Skipper = skipper;
            _made.Add(owner);
            var go = new GameObject("Plate_" + hull.Id);
            go.SetActive(false);
            go.transform.position = new Vector3(at.x, at.y, 0f);
            var moored = go.AddComponent<MooredBoat>();
            moored.Configure(owner, heading);
            go.SetActive(true);
            _made.Add(go);
            return moored;
        }

        static float HalfBeam(BoatHullDef hull)
        {
            var mesh = hull.Visual != null ? hull.Visual.HullMesh : null;
            return mesh != null && mesh.WatertightHalfBeamMeters > 0f ? mesh.WatertightHalfBeamMeters : 1f;
        }

        /// <summary>A tile around a viewport point: 1x is a straight cut, 2x a half-size cut doubled with
        /// nearest sampling, so a pixel of the game is a 2x2 block on the sheet.</summary>
        static Color32[] Crop(byte[] rgba, int w, int h, Vector3 viewport, int scale)
        {
            int cw = TileW / scale, ch = TileH / scale;
            int cx = Mathf.Clamp(Mathf.RoundToInt(viewport.x * w) - cw / 2, 0, w - cw);
            int cy = Mathf.Clamp(Mathf.RoundToInt(viewport.y * h) - ch / 2, 0, h - ch);
            var tile = new Color32[TileW * TileH];
            for (int y = 0; y < TileH; y++)
                for (int x = 0; x < TileW; x++)
                {
                    int sx = cx + x / scale, sy = cy + y / scale, i = (sy * w + sx) * 4;
                    tile[y * TileW + x] = new Color32(rgba[i], rgba[i + 1], rgba[i + 2], 255);
                }
            return tile;
        }

        /// <summary>One block per hull (top to bottom in the order loaded); in each block one row per
        /// heading, with the columns noon 1x, noon 2x, sunset 1x, sunset 2x, and last the raised-sea row,
        /// with the columns crest 1x, 2x, trough 1x, 2x.</summary>
        static void WriteSheet(string path, List<BoatHullDef> hulls, (string, float)[] hours,
                               Dictionary<string, Color32[]> tiles)
        {
            int perHull = Headings.Length + 1;
            int cols = hours.Length * 2, rows = hulls.Count * perHull;
            int width = cols * TileW + (cols + 1) * Gap;
            int height = rows * TileH + (rows + 1) * Gap + (hulls.Count - 1) * Gap * 3;
            Assert.Less(height, 8000, "the sheet stays under 8000 px tall");
            var px = new Color32[width * height];
            var back = new Color32(24, 24, 28, 255);
            for (int i = 0; i < px.Length; i++) px[i] = back;
            int top = Gap;
            for (int b = 0; b < hulls.Count; b++)
            {
                for (int r = 0; r < perHull; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        string row = r < Headings.Length
                            ? Headings[r].ToString("000") + "|" + hours[c / 2].Item1
                            : SeaRow + "|" + (c / 2);
                        string key = hulls[b].Id + "|" + row + (c % 2 == 0 ? "|1x" : "|2x");
                        if (!tiles.TryGetValue(key, out Color32[] tile)) continue;
                        int left = Gap + c * (TileW + Gap);
                        int bottom = height - top - TileH;   // texture rows run bottom-up
                        for (int y = 0; y < TileH; y++)
                            System.Array.Copy(tile, y * TileW, px, (bottom + y) * width + left, TileW);
                    }
                    top += TileH + Gap;
                }
                top += Gap * 3;
            }
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

#if UNITY_EDITOR
        static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, path);
            return asset;
        }
#endif

        internal static Vector2 FindSea(Vector2 origin, float requiredDepth, out float depth)
        {
            double now = GameServices.Clock != null ? GameServices.Clock.TotalSeconds : 0;
            for (int radius = 60; radius <= 600; radius += 30)
                for (int step = 0; step < 16; step++)
                {
                    float angle = step * Mathf.PI / 8f;
                    Vector2 at = origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                    bool clear = true;
                    for (int dx = -15; dx <= 15 && clear; dx += 5)
                        for (int dy = -15; dy <= 15; dy += 5)
                            if (BoatCrossing.DepthAt(GameServices.TidalTerrain, GameServices.Environment, now,
                                    at + new Vector2(dx, dy)) <= requiredDepth) { clear = false; break; }
                    if (!clear) continue;
                    depth = BoatCrossing.DepthAt(GameServices.TidalTerrain, GameServices.Environment, now, at);
                    return at;
                }
            Assert.Fail("No open St Peters sea found near the scene's boat");
            depth = 0f;
            return origin;
        }
    }
}
