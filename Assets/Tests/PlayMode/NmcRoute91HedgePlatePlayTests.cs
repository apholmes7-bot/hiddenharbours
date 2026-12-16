#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Vehicles;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <para><b>Route 91 past the south shore's second estate, as the game shows it.</b> The estate's west hedge
    /// (<c>prop.nmc_south_shore_2_hedge_w</c>) stands on the road's south verge where Route 91 bends south-west to the
    /// shore. One parked machine is posed in the eastbound lane beside the hedge's west end (no scheduled trip drives
    /// this stretch), and the spot is shot at midday: a wide frame at one texel a pixel and a close one at two. A third
    /// frame, farther down the bend, holds the first and fourth estates' gate piers and mailboxes either side of the road.
    /// The road floor draws only where its baked chunks are on disk (they are not committed), so the asphalt shows only
    /// in a checkout that baked them.</para>
    ///
    /// <para>Plates go to <c>HH_ROUTE91_PLATES</c> when set, else <c>temporaryCachePath/nmc-route-91/</c>, named with
    /// <c>HH_ROUTE91_TAG</c> (default <c>plate</c>). Documents, not goldens. Needs a GPU: with no graphics device (CI)
    /// the case reads Skipped before it loads anything.</para>
    /// </summary>
    public class NmcRoute91HedgePlatePlayTests
    {
        const string SceneName = "NineMileCreek";
        const string PlateDir = "nmc-route-91";
        const string PlateDirVariable = "HH_ROUTE91_PLATES", TagVariable = "HH_ROUTE91_TAG";
        const string HedgeId = "prop.nmc_south_shore_2_hedge_w";
        const int PlateHeightPx = 900, PlateWidthPx = 1600;
        const float WideHeightMetres = PlateHeightPx / (float)CameraFollow.AssetsPPU;
        const float CloseHeightMetres = WideHeightMetres * 0.5f;
        const double MiddayHour = 12.0;
        const int MaxSettleFrames = 600, MaxFrameOnFrames = 400;

        /// <summary>The machine's place: a station on Route 91 beside the hedge's west end, eastbound, its lane's
        /// middle a quarter of the carriageway south of the centre line.</summary>
        const float CarStationX = -324f;

        /// <summary>The middle of the first and fourth estates' gates, either side of the bend.</summary>
        static readonly Vector2 GatesAt = new Vector2(-352f, -129.5f);

        GameObject _core, _anchor;
        Camera _cam;
        RenderTexture _rt;
        bool _loaded;
        float _engineTimeScale = 1f;

        [UnityTest, Timeout(1200000)]
        public IEnumerator Route91BesideTheEstateHedge_AtMidday()
        {
            WharfNightStage.RequireAGraphicsDevice();
            for (var e = LoadTheCreek(); e.MoveNext();) yield return e.Current;
            double day = GameServices.Config.SecondsPerDay;
            for (var e = SeekAndSettle(day + MiddayHour / 24.0 * day); e.MoveNext();) yield return e.Current;

            GameObject hedge = SceneManager.GetSceneByName(SceneName).GetRootGameObjects()
                .SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject)
                .SingleOrDefault(g => g.name == HedgeId);
            Assert.That(hedge, Is.Not.Null, "the creek holds no " + HedgeId);

            // the road's centre and heading at the car's station
            Vector2[] road = NineMileCreekGroundPlan.Route91;
            int leg = Enumerable.Range(1, road.Length - 1).First(i => (road[i - 1].x - CarStationX) * (road[i].x - CarStationX) <= 0f);
            Vector2 a = road[leg - 1], b = road[leg];
            Vector2 centre = Vector2.Lerp(a, b, (CarStationX - a.x) / (b.x - a.x));
            Vector2 east = (a - b).normalized;   // the line runs west; eastbound faces back up it
            Vector2 south = new Vector2(east.y, -east.x);
            float half = NineMileCreekRoads.CarriagewayHalfWidthMetres;
            ScheduledTrip[] trips = Object.FindObjectsByType<ScheduledTrip>();
            ParkedVehicle car = Object.FindObjectsByType<ParkedVehicle>()
                .Where(v => v.gameObject.activeInHierarchy && trips.All(t => !t.transform.IsChildOf(v.transform) && !v.transform.IsChildOf(t.transform)))
                .OrderBy(v => v.name, System.StringComparer.Ordinal).FirstOrDefault();
            Assert.That(car, Is.Not.Null, "the creek parks no machine to pose");
            Vector2 lane = centre + south * (half * 0.5f);
            car.transform.position = new Vector3(lane.x, lane.y, car.transform.position.z);
            car.transform.up = east;
            Debug.Log($"[{PlateDir}] posed {car.name} at ({lane.x:0.##}, {lane.y:0.##}) facing ({east.x:0.###}, {east.y:0.###}); " +
                      $"hedge at ({hedge.transform.position.x:0.##}, {hedge.transform.position.y:0.##})");
            for (int i = 0; i < 4; i++) yield return null;

            _rt = new RenderTexture(PlateWidthPx, PlateHeightPx, 24, RenderTextureFormat.ARGBHalf);
            _rt.Create();
            _cam.targetTexture = _rt;
            _cam.aspect = (float)PlateWidthPx / PlateHeightPx;

            string tag = System.Environment.GetEnvironmentVariable(TagVariable);
            if (string.IsNullOrEmpty(tag)) tag = "plate";
            Vector2 west = new Vector2(-322f, -123f);
            for (var e = FrameOn(new Vector2(-318f, -123f), WideHeightMetres); e.MoveNext();) yield return e.Current;
            Debug.Log($"[{PlateDir}] {SavePlate($"route91-hedge-{tag}-wide.png", Capture())}");
            for (var e = FrameOn(west, CloseHeightMetres); e.MoveNext();) yield return e.Current;
            Debug.Log($"[{PlateDir}] {SavePlate($"route91-hedge-{tag}-close.png", Capture())}");
            // farther down the bend: the first and fourth estates' gates and mailboxes either side of the road
            for (var e = FrameOn(GatesAt, WideHeightMetres); e.MoveNext();) yield return e.Current;
            Debug.Log($"[{PlateDir}] {SavePlate($"route91-gates-{tag}-wide.png", Capture())}");
        }

        [UnityTearDown]
        public IEnumerator TearDownTheCreek()
        {
            if (!_loaded) yield break;
            _loaded = false;
            Time.timeScale = _engineTimeScale > 0f ? _engineTimeScale : 1f;
            if (_cam != null) { _cam.targetTexture = null; _cam.ResetAspect(); }
            if (_rt != null) { _rt.Release(); Object.DestroyImmediate(_rt); _rt = null; }
            if (_anchor != null) Object.Destroy(_anchor);
            if (_core != null) Object.Destroy(_core);
            yield return null;
            GameServices.Clock = null;
            GameServices.Environment = null;

            const string cleanupName = "NmcRoute91HedgePlatesCleanup";
            Scene clean = SceneManager.GetSceneByName(cleanupName);
            if (!clean.IsValid() || !clean.isLoaded) clean = SceneManager.CreateScene(cleanupName);
            if (clean.IsValid()) SceneManager.SetActiveScene(clean);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s.IsValid() && s != clean && s.name == SceneName)
                    yield return HiddenHarbours.Tests.Support.SceneSettle.Unload(s);
            }
            LogAssert.ignoreFailingMessages = false;
        }

        IEnumerator LoadTheCreek()
        {
            _loaded = true;
            LogAssert.ignoreFailingMessages = true;   // the region's known decor-import errors
            _engineTimeScale = Time.timeScale;
            Time.timeScale = 1f;
            foreach (GameRoot old in Object.FindObjectsByType<GameRoot>()) Object.Destroy(old.transform.root.gameObject);
            yield return null;
            GameServices.Clock = null;
            GameServices.Environment = null;

            yield return HiddenHarbours.Tests.Support.SceneSettle.Load(SceneName, LoadSceneMode.Single);
            for (int i = 0; i < 8; i++) yield return null;

            GameRoot[] roots = Object.FindObjectsByType<GameRoot>();
            Assert.That(roots.Length, Is.EqualTo(1), $"{roots.Length} cores in play; the creek's own dev core must be the only one.");
            _core = roots[0].transform.root.gameObject;
            Assert.That(GameServices.Clock, Is.Not.Null, "the creek's core wired no clock.");
            Assert.That(GameServices.Config, Is.Not.Null, "the creek's core published no GameConfig.");
            ShellFlow.ContinueGame();   // into the world; Continue writes nothing
            yield return null;

            _cam = Camera.main;
            Assert.That(_cam, Is.Not.Null, "no main camera in the creek's dev core.");
            Assert.That(Object.FindAnyObjectByType<CameraFollow>(), Is.Not.Null, "the creek's dev core has no CameraFollow.");
        }

        static IEnumerator SeekAndSettle(double at)
        {
            IGameClock clock = GameServices.Clock;
            Time.timeScale = 1f;
            clock.TimeScale = 1f;
            clock.SeekTo(at);
            Color tint = Shader.GetGlobalColor("_DayNightTint");
            int still = 0, frames = 0;
            while (still < 4 && frames < MaxSettleFrames)
            {
                yield return null;
                frames++;
                Color now = Shader.GetGlobalColor("_DayNightTint");
                float move = Mathf.Abs(now.r - tint.r) + Mathf.Abs(now.g - tint.g) + Mathf.Abs(now.b - tint.b);
                still = move < 1e-4f ? still + 1 : 0;
                tint = now;
            }
            clock.TimeScale = 0f;
            for (int i = 0; i < 2; i++) yield return null;
        }

        IEnumerator FrameOn(Vector2 at, float worldHeightMetres)
        {
            var follow = Object.FindAnyObjectByType<CameraFollow>();
            if (_anchor == null) _anchor = new GameObject("NmcRoute91PlateAnchor (test)");
            _anchor.transform.position = new Vector3(at.x, at.y, 0f);
            follow.Target = _anchor.transform;
            follow.Smooth = 1000f;
            _cam.transform.position = new Vector3(at.x, at.y, _cam.transform.position.z);
            follow.SetFraming(worldHeightMetres, 0f);
            Time.timeScale = 0f;

            Vector3 lastPos = _cam.transform.position;
            float lastSize = _cam.orthographicSize;
            int still = 0, frames = 0;
            while (still < 5 && frames < MaxFrameOnFrames)
            {
                yield return null;
                frames++;
                bool moved = (_cam.transform.position - lastPos).sqrMagnitude > 1e-8f
                             || Mathf.Abs(_cam.orthographicSize - lastSize) > 1e-5f;
                still = moved ? 0 : still + 1;
                lastPos = _cam.transform.position;
                lastSize = _cam.orthographicSize;
            }
            Assert.That(frames, Is.LessThan(MaxFrameOnFrames), $"the camera never settled over ({at.x}, {at.y}).");
            for (int i = 0; i < 6; i++) yield return null;
        }

        byte[] Capture()
        {
            _cam.Render();
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = _rt;
            var tex = new Texture2D(PlateWidthPx, PlateHeightPx, TextureFormat.RGBAFloat, false, true);
            tex.ReadPixels(new Rect(0, 0, PlateWidthPx, PlateHeightPx), 0, 0);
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

        static string SavePlate(string name, byte[] rgba)
        {
            var tex = new Texture2D(PlateWidthPx, PlateHeightPx, TextureFormat.RGBA32, false);
            tex.LoadRawTextureData(rgba);
            tex.Apply();
            string dir = System.Environment.GetEnvironmentVariable(PlateDirVariable);
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.temporaryCachePath, PlateDir);
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, name);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return path;
        }
    }
}
#endif
