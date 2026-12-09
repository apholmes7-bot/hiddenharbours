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
    /// New hulls, bake 1: the lease scow and the sea kayak, each afloat on
    /// St Peters' sea beside the dory for scale, a skipper standing aboard each. Both boats are spawned by
    /// this test alone, as moored hulls from runtime owner records (no scene placement, no offer, no
    /// save). Three headings, noon and the half hour before sunset, at each hull's own game zoom, with a
    /// 2x close-up cut from the same frame. A plate, not a gate: one review sheet, PNGs outside the repo.
    /// </summary>
    public class NewHullsBake1PlatePlayTests
    {
        const string SheetVariable = "HH_NEW_HULLS_SHEET";
        static readonly string[] Boats = { "LeaseScow", "SeaKayak" };
        static readonly float[] Headings = { 30f, 135f, 250f };
        const int TileW = 640, TileH = 400, Gap = 8;
        /// <summary>Clear water between the two hulls' sides, metres.</summary>
        const float SideGapMeters = 1.5f;
        /// <summary>The owner records whose skippers stand aboard: a dory hand, and a second for the dory.</summary>
        const string SkipperOwner = "Assets/_Project/Data/Boats/Owners/BernardCeleste.asset";
        const string DoryOwnerSkipper = "Assets/_Project/Data/Boats/Owners/ArsenaultLeo.asset";

        WharfNightStage _stage;
        readonly HashSet<GameObject> _before = new();
        readonly List<Object> _made = new();
        bool _loaded, _intro;

        static string Plates => Path.Combine(Directory.GetParent(Application.dataPath).FullName,
            "artifacts/new-hulls-bake-1/plates");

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
        public IEnumerator FourNewHulls_BesideTheDory_DayAndSunset()
        {
            WharfNightStage.RequireAGraphicsDevice();
#if UNITY_EDITOR
            var dory = Load<BoatHullDef>("Assets/_Project/Data/Boats/Dory.asset");
            var skipperA = Load<BoatOwnerDef>(SkipperOwner).Skipper;
            var skipperB = Load<BoatOwnerDef>(DoryOwnerSkipper).Skipper;
            Assert.IsNotNull(skipperA, "a skipper to stand aboard"); Assert.IsNotNull(skipperB, "a skipper for the dory");
            var hulls = new List<BoatHullDef>();
            foreach (string b in Boats) hulls.Add(Load<BoatHullDef>("Assets/_Project/Data/Boats/" + b + ".asset"));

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

            string sheetPath = System.Environment.GetEnvironmentVariable(SheetVariable);
            if (string.IsNullOrEmpty(sheetPath)) sheetPath = Path.Combine(Application.temporaryCachePath, Plates, "new-hulls-bake-1.png");
            WriteSheet(sheetPath, hulls, hours, tiles);
            File.WriteAllText(Path.ChangeExtension(sheetPath, ".txt"), caption.ToString());
            Debug.Log("[new-hulls-bake-1] sheet " + sheetPath + "\n" + caption);
#else
            Assert.Ignore("Editor-authored plate");
            yield break;
#endif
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

        /// <summary>One block per hull (top to bottom in <see cref="Boats"/> order); in each block one
        /// row per heading, and the columns noon 1x, noon 2x, sunset 1x, sunset 2x.</summary>
        static void WriteSheet(string path, List<BoatHullDef> hulls, (string, float)[] hours,
                               Dictionary<string, Color32[]> tiles)
        {
            int cols = hours.Length * 2, rows = hulls.Count * Headings.Length;
            int width = cols * TileW + (cols + 1) * Gap;
            int height = rows * TileH + (rows + 1) * Gap + (hulls.Count - 1) * Gap * 3;
            Assert.Less(height, 8000, "the sheet stays under 8000 px tall");
            var px = new Color32[width * height];
            var back = new Color32(24, 24, 28, 255);
            for (int i = 0; i < px.Length; i++) px[i] = back;
            int top = Gap;
            for (int b = 0; b < hulls.Count; b++)
            {
                for (int r = 0; r < Headings.Length; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        string key = hulls[b].Id + "|" + Headings[r].ToString("000") + "|" + hours[c / 2].Item1 +
                                     (c % 2 == 0 ? "|1x" : "|2x");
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

        static Vector2 FindSea(Vector2 origin, float requiredDepth, out float depth)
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
