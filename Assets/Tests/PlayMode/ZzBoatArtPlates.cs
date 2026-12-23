using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>Boats as the player sees them, for a before/after look at their art.</b> An evidence run only,
    /// asked for with <c>-boatArtPlates &lt;dir&gt; -boatArtPlan &lt;file&gt;</c> and skipped everywhere else.
    ///
    /// <para>The player's own boat at St Peters is re-skinned through the game's one skin path
    /// (<see cref="BoatHullSkinner.ApplyHull"/>), laid still on open water off the wharf at a plan line's
    /// heading, and drawn through the game camera at 1920x1080 with the HUD hidden. Day and night are found in
    /// the region's own weather (a calm day at 13:00, a calm night at 02:00 after it), so two runs on two trees
    /// draw the same sea at the same clock. Nothing on disk changes but the pictures and a log.</para>
    ///
    /// <para>Plan line: <c>file|hullAsset|day or night|heading|boat, closest or metres|dx,dy</c>, where dx,dy
    /// moves the camera in the boat's own metres (+x starboard, +y toward the bow).</para>
    /// </summary>
    public class ZzBoatArtPlates
    {
        const int W = 1920, H = 1080;
        const float Step = 0.02f;
        const string HullFolder = "Assets/_Project/Data/Boats/";

        sealed class PlateSave : ISaveService
        {
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => key == ArrivalOpening.ArrivedFlagKey;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        static string Arg(string name)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, name);
            return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
        }

        static float F(string s) => float.Parse(s.Trim(), CultureInfo.InvariantCulture);

        WharfNightStage _stage;
        ISaveService _previousSave;
        bool _capturing;
        GameClock _clock;
        EnvironmentService _env;
        CameraFollow _follow;
        Camera _cam;
        RenderTexture _rt;
        Transform _anchor;
        string _out;
        readonly StringBuilder _log = new StringBuilder();

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (!_capturing) yield break;
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
            if (_follow != null) _follow.ScreenPixelsOverride = Vector2Int.zero;
            if (_cam != null) _cam.targetTexture = null;
            if (_rt != null) { _rt.Release(); Object.DestroyImmediate(_rt); _rt = null; }
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
            LogAssert.ignoreFailingMessages = false;
            ShellRestart.DestroyPersistentCore();
            ShellFlow.Reset();
            GameServices.Save = _previousSave;
            _capturing = false;
            yield return null;
        }

        [UnityTest, Timeout(7_200_000)]
        public IEnumerator StPetersBoats()
        {
            WharfNightStage.RequireAGraphicsDevice();
            string output = Arg("-boatArtPlates");
            string planPath = Arg("-boatArtPlan");
            if (output == null || planPath == null) Assert.Ignore("Boat art plates are an explicitly requested GPU evidence run.");
#if !UNITY_EDITOR
            Assert.Ignore("needs the AssetDatabase");
            yield break;
#else
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must not touch the player's save");
            var day = new List<string[]>();
            var night = new List<string[]>();
            foreach (string raw in File.ReadAllLines(planPath))
            {
                string l = raw.Trim();
                if (l.Length == 0 || l.StartsWith("#")) continue;
                string[] p = l.Split('|');
                Assert.GreaterOrEqual(p.Length, 5, "plan line needs file|hull|when|heading|zoom: " + l);
                (p[2].Trim() == "night" ? night : day).Add(p);
            }
            _out = output;
            Directory.CreateDirectory(_out);
            _capturing = true;
            LogAssert.ignoreFailingMessages = true;
            _previousSave = GameServices.Save;
            GameServices.Save = new PlateSave();

            _stage = new WharfNightStage("StPeters", "BoatArtStPeters");
            yield return _stage.Load();
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None)) opening.enabled = false;
            _clock = Object.FindFirstObjectByType<GameClock>();
            Assert.IsNotNull(_clock, "no game clock");
            GameServices.Clock = _clock;
            GameServices.Config = _clock.Config;
            _env = Object.FindFirstObjectByType<EnvironmentService>();
            Assert.IsNotNull(_env, "no environment service");
            for (int i = 0; i < 10; i++) yield return null;

            foreach (CameraFollow f in Object.FindObjectsByType<CameraFollow>(FindObjectsSortMode.None))
                if (f != null && (_follow == null || f.gameObject.scene.name == "StPeters")) _follow = f;
            Assert.IsNotNull(_follow, "no CameraFollow");
            _cam = _follow.GetComponent<Camera>();
            _rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGBHalf);
            _rt.Create();
            _cam.targetTexture = _rt;
            _follow.ScreenPixelsOverride = new Vector2Int(W, H);
            _anchor = _stage.Track(new GameObject("BoatArtAnchor")).transform;
            _follow.Target = _anchor;
            _follow.Smooth = 1000f;
            Time.captureDeltaTime = Step;

            BoatController boat = FindPlayerBoat();
            Assert.IsNotNull(boat, "the player's boat at St Peters");
            Assert.IsTrue(TryOpenWater(out Vector2 water), "open water off the wharf");
            _log.AppendLine($"seed {_env.WorldSeed}; water at {water.x:0.00},{water.y:0.00}; closest {GameServices.Config.PlayerZoom.Sanitized().ClosestWorldHeightMeters}");

            double spd = GameServices.Config.SecondsPerDay;
            double tDay = FindCalm(13f, 1, out int dayD);
            double tNight = FindCalm(2f, dayD + 1, out _);
            _log.AppendLine($"day at {tDay / spd:0.000} d, night at {tNight / spd:0.000} d");

            foreach (var (lines, t) in new[] { (day, tDay), (night, tNight) })
            {
                if (lines.Count == 0) continue;
                yield return Settle(t);
                foreach (string[] p in lines)
                {
                    string err = null;
                    IEnumerator job = null;
                    try { job = Shot(boat, water, p); } catch (Exception e) { err = e.Message; }
                    if (job != null)
                        while (true)
                        {
                            object cur;
                            try { if (!job.MoveNext()) break; cur = job.Current; }
                            catch (Exception e) { err = e.GetType().Name + ": " + e.Message; break; }
                            yield return cur;
                        }
                    if (err != null) _log.AppendLine("ERROR " + string.Join("|", p) + " -> " + err);
                    File.WriteAllText(Path.Combine(_out, "log.txt"), _log.ToString());
                }
            }
            File.WriteAllText(Path.Combine(_out, "log.txt"), _log.ToString());
#endif
        }

#if UNITY_EDITOR
        BoatHullDef _skinned;

        IEnumerator Shot(BoatController boat, Vector2 water, string[] p)
        {
            string file = p[0].Trim();
            string hullName = p[1].Trim();
            float heading = F(p[3]);
            string zoom = p[4].Trim();
            Vector2 local = Vector2.zero;
            bool atHelm = p.Length > 5 && p[5].Trim() == "helm";
            // Three numbers name a deck point (x, y, z hull metres) to centre on, projected the way
            // the helm station is: for a fitting on a hull whose deck names no station.
            Vector3? deckPoint = null;
            if (!atHelm && p.Length > 5 && p[5].Split(',').Length == 3)
            {
                string[] q3 = p[5].Split(',');
                deckPoint = new Vector3(F(q3[0]), F(q3[1]), F(q3[2]));
                atHelm = true;
            }
            bool openHelmRoom = p.Length > 6 && p[6].Trim() == "open";
            if (!atHelm && p.Length > 5 && p[5].Trim().Length > 0)
            {
                string[] q = p[5].Split(',');
                local = new Vector2(F(q[0]), F(q[1]));
            }

            var hull = AssetDatabase.LoadAssetAtPath<BoatHullDef>(HullFolder + hullName + ".asset");
            Assert.IsNotNull(hull, "no hull " + hullName);
            Place(boat, water, heading);
            if (_skinned != hull)
            {
                boat.SetHull(hull);
                BoatHullSkinner.ApplyHull(boat.gameObject, BaseRenderer(boat), hull, boat);
                _skinned = hull;
                for (int i = 0; i < 20; i++) yield return null;
            }
            Place(boat, water, heading);
            for (int i = 0; i < 30; i++) yield return null;

            float worldH = zoom == "boat" ? hull.CameraWorldHeightMeters
                         : zoom == "closest" ? GameServices.Config.PlayerZoom.Sanitized().ClosestWorldHeightMeters
                         : F(zoom);
            // Framed on where her hull is DRAWN (the bounds of her renderers), which is not always her
            // transform: the shot is of the picture, not of the physics body.
            Vector2 drawn = (Vector2)boat.transform.position;
            Bounds? hb = null;
            foreach (Renderer r in boat.GetComponentsInChildren<Renderer>())
            {
                if (r == null || !r.enabled || r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                if (Arg("-boatArtDump") != null)
                    _log.AppendLine(string.Format(CultureInfo.InvariantCulture, "    r {0} {1} centre {2:0.00},{3:0.00} size {4:0.00},{5:0.00}",
                        r.GetType().Name, r.gameObject.name, r.bounds.center.x, r.bounds.center.y, r.bounds.size.x, r.bounds.size.y));
                if (r.gameObject.name != "FacetMesh") continue;   // the hull body; lamps' light quads are huge
                if (hb == null) hb = r.bounds; else { var e = hb.Value; e.Encapsulate(r.bounds); hb = e; }
            }
            if (hb != null) drawn = hb.Value.center;
            _log.AppendLine(string.Format(CultureInfo.InvariantCulture, "  {0}: transform {1:0.00},{2:0.00}; drawn centre {3:0.00},{4:0.00}",
                file, boat.transform.position.x, boat.transform.position.y, drawn.x, drawn.y));
            Vector2 at = drawn
                       + (Vector2)boat.transform.right * local.x + (Vector2)boat.transform.up * local.y;
            BoatDeckDef deck = hull.Visual != null ? hull.Visual.Deck : null;
            if (atHelm)
            {
                // Centred on her measured helm station as the game projects it (the deck-walk's own
                // transform), so the crop is of the place the skipper stands.
                if (deckPoint.HasValue || (deck != null && deck.HasHelmStation))
                {
                    Vector3 st = deckPoint ?? deck.HelmStationLocalMeters;
                    // From where her picture is drawn (the presenter's visual root), not her body: the
                    // plate lays the body on the water and the picture rides at its own place.
                    IBoatHullPresenter presenter = BoatHullPresenterHost.Resolve(boat.gameObject);
                    Vector2 origin = presenter != null && presenter.Visual != null
                        ? (Vector2)presenter.Visual.position : (Vector2)boat.transform.position;
                    at = origin + DeckAreaMath.DeckToWorld(new Vector2(st.x, st.y), st.z,
                        heading, hull.Visual.ArtBakeElevationDegrees);
                    _log.AppendLine(string.Format(CultureInfo.InvariantCulture, "    visual root {0:0.00},{1:0.00}",
                        origin.x, origin.y));
                    _log.AppendLine(string.Format(CultureInfo.InvariantCulture, "    {4} {0:0.00},{1:0.00},{2:0.00} from {3}",
                        st.x, st.y, st.z, deckPoint.HasValue ? "the plan" : deck.HelmStationSource,
                        deckPoint.HasValue ? "deck point" : "helm station"));
                }
                else _log.AppendLine("    no measured helm station; framed on her drawn centre");
            }
            HullMeshDef.Cut opened = HullMeshDef.Cut.None;
            var cutRenderers = new List<IHullCutaway>();
            if (openHelmRoom)
            {
                BoatCutaway cutaway = boat.GetComponentInChildren<BoatCutaway>(true);
                foreach (MonoBehaviour mb in boat.GetComponentsInChildren<MonoBehaviour>(true))
                    if (mb is IHullCutaway hc) cutRenderers.Add(hc);
                if (cutaway != null && cutRenderers.Count > 0 && cutaway.HelmRoomCut.Opens)
                {
                    opened = cutaway.HelmRoomCut;
                    foreach (IHullCutaway r in cutRenderers) r.ShowCutaway(opened);
                    _log.AppendLine($"    helm room opened (level {opened.Level}) on {cutRenderers.Count} renderer(s)");
                    for (int i = 0; i < 10; i++) yield return null;
                }
                else _log.AppendLine($"    helm room not opened (cutaway {cutaway != null}, renderers {cutRenderers.Count})");
            }
            _anchor.position = new Vector3(at.x, at.y, 0f);
            _follow.SetFraming(worldH, 0f);
            yield return Arrive();
            // Anything the follow adds on top of its target (a band, a lead) is taken back out, so the
            // point asked for lands in the middle of the picture.
            for (int pass = 0; pass < 2; pass++)
            {
                Vector3 vp = _cam.WorldToViewportPoint(new Vector3(at.x, at.y, 0f));
                float hh = _cam.orthographicSize, hw = hh * _cam.aspect;
                Vector2 miss = new Vector2((vp.x - 0.5f) * 2f * hw, (vp.y - 0.5f) * 2f * hh);
                if (miss.sqrMagnitude < 0.0025f) break;
                _anchor.position += new Vector3(miss.x, miss.y, 0f);
                yield return Arrive();
            }
            Vector3 got = _cam.WorldToViewportPoint(new Vector3(at.x, at.y, 0f));

            string path = Path.Combine(_out, hullName, file + ".png");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            byte[] px = Capture();
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.LoadRawTextureData(px);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            if (opened.Opens) foreach (IHullCutaway r in cutRenderers) r.ShowCutaway(HullMeshDef.Cut.None);
            _log.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "{0}/{1}: hull {2} heading {3:0} world height {4:0.00} m at {5:0.00},{6:0.00} (on screen {8:0.000},{9:0.000}); clock {7:0.0000} d",
                hullName, file, hull.Id, heading, worldH, at.x, at.y, _clock.TotalSeconds / GameServices.Config.SecondsPerDay, got.x, got.y));
        }

        static SpriteRenderer BaseRenderer(BoatController boat)
        {
            var picker = boat.GetComponent<DevBoatPicker>();
            if (picker != null)
            {
                var f = typeof(DevBoatPicker).GetField("_hullRenderer",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (f != null && f.GetValue(picker) is SpriteRenderer sr && sr != null) return sr;
            }
            return boat.GetComponent<SpriteRenderer>();
        }

        void Place(BoatController boat, Vector2 at, float heading)
        {
            var mooring = boat.GetComponent<BoatMooring>();
            if (mooring != null && mooring.HasLineOut)
            {
                var stow = typeof(BoatMooring).GetMethod("Stow",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (stow != null && stow.GetParameters().Length == 0) stow.Invoke(mooring, null);
            }
            foreach (var input in Object.FindObjectsByType<DevBoatInput>(FindObjectsSortMode.None)) input.enabled = false;
            var rb = boat.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.bodyType = RigidbodyType2D.Kinematic;
                rb.position = at; rb.rotation = -heading; rb.linearVelocity = Vector2.zero; rb.angularVelocity = 0f;
            }
            boat.transform.SetPositionAndRotation(new Vector3(at.x, at.y, boat.transform.position.z), Quaternion.Euler(0f, 0f, -heading));
            boat.SetControl(0f, 0f);
        }

        static BoatController FindPlayerBoat()
        {
            BoatController pick = null;
            foreach (BoatController b in Object.FindObjectsByType<BoatController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (b == null || b.Hull == null) continue;
                if (b.GetComponent<DevBoatPicker>() != null) return b;
                if (b.Hull.Id == "boat.dory") pick = b;
            }
            return pick;
        }

        static bool TryOpenWater(out Vector2 water)
        {
            water = default;
            ITidalTerrain terrain = GameServices.TidalTerrain;
            if (terrain == null) return false;
            // Deep water nearest the wharf whose widest frame stays inside the region, so the camera's
            // bounds clamp never pulls the boat off the middle of the picture.
            Rect deck = StPetersWharf.DeckFootprint();
            Rect region = GameServices.CurrentRegionBounds;
            const float halfH = 14f, halfW = 25f, clear = 8f, deep = -2f, wharfClear = 22f;
            float bestD = float.MaxValue;
            for (float x = region.xMin + halfW; x <= region.xMax - halfW; x += 2f)
                for (float y = region.yMin + halfH; y <= region.yMax - halfH; y += 2f)
                {
                    var p = new Vector2(x, y);
                    float d = (p - deck.center).sqrMagnitude;
                    if (d >= bestD || terrain.ElevationAt(p) >= deep) continue;
                    // well off the wharf, so nothing there (a mooring, a ladder) reaches the boat or the frame
                    Vector2 gap = Vector2.Max(Vector2.zero, Vector2.Max(deck.min - p, p - deck.max));
                    if (gap.magnitude < wharfClear) continue;
                    bool open = true;
                    for (int k = 0; k < 8 && open; k++)
                    {
                        float a = k * Mathf.PI / 4f;
                        open = terrain.ElevationAt(p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * clear) < deep;
                    }
                    if (open) { bestD = d; water = p; }
                }
            return bestD < float.MaxValue;
        }

        double FindCalm(float hour, int fromDay, out int day)
        {
            double spd = GameServices.Config.SecondsPerDay;
            for (int d = fromDay; d <= fromDay + 200; d++)
            {
                double t = (d + hour / 24.0) * spd;
                WeatherModel.Sample(t, _env.WorldSeed, GameServices.Config, _env.ActiveWindProfile, out Vector2 wind, out _, out float vis);
                float sea01 = WeatherModel.SeaState01(wind.magnitude);
                if (sea01 < 0.2f && vis > 0.85f) { day = d; return t; }
            }
            day = fromDay;
            return (fromDay + hour / 24.0) * spd;
        }

        IEnumerator Settle(double t)
        {
            _clock.IsPaused = false; _clock.IsHeld = false;
            Time.timeScale = 1f;
            _clock.SeekTo(t);
            _clock.TimeScale = 0f;
            Color tint = Shader.GetGlobalColor("_DayNightTint");
            int still = 0;
            for (int f = 0; f < 600 && still < 6; f++)
            {
                yield return null;
                Color now = Shader.GetGlobalColor("_DayNightTint");
                float move = Mathf.Abs(now.r - tint.r) + Mathf.Abs(now.g - tint.g) + Mathf.Abs(now.b - tint.b);
                still = move < 1e-4f && f > 20 ? still + 1 : 0;
                tint = now;
            }
            for (int f = 0; f < 200; f++) yield return null;
            HideHud();
        }

        IEnumerator Arrive()
        {
            Vector3 lastPos = _cam.transform.position;
            float lastSize = _cam.orthographicSize;
            int still = 0;
            for (int f = 0; f < 400 && still < 5; f++)
            {
                yield return null;
                bool moved = (_cam.transform.position - lastPos).sqrMagnitude > 1e-6f || Mathf.Abs(_cam.orthographicSize - lastSize) > 1e-5f;
                still = moved ? 0 : still + 1;
                lastPos = _cam.transform.position;
                lastSize = _cam.orthographicSize;
            }
            for (int f = 0; f < 4; f++) yield return null;
            HideHud();
        }

        void HideHud()
        {
            foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c != null && c.enabled && c.isRootCanvas) c.enabled = false;
        }

        byte[] Capture()
        {
            _cam.Render();
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = _rt;
            var tex = new Texture2D(W, H, TextureFormat.RGBAFloat, false, true);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            Color[] px = tex.GetPixels();
            var bytes = new byte[px.Length * 4];
            for (int i = 0; i < px.Length; i++)
            {
                Color c = px[i];
                c.r = Mathf.Clamp01(c.r); c.g = Mathf.Clamp01(c.g); c.b = Mathf.Clamp01(c.b); c.a = 1f;
                c = c.gamma;
                bytes[i * 4 + 0] = (byte)Mathf.RoundToInt(c.r * 255f);
                bytes[i * 4 + 1] = (byte)Mathf.RoundToInt(c.g * 255f);
                bytes[i * 4 + 2] = (byte)Mathf.RoundToInt(c.b * 255f);
                bytes[i * 4 + 3] = 255;
            }
            Object.DestroyImmediate(tex);
            return bytes;
        }
#endif
    }
}
