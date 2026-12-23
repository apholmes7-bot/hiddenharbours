using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// The St Peters dory, boarded the way a player boards her: the shipped region through the normal
    /// load, the player on the pier head, and the interact key's own entry point
    /// (<see cref="ControlSwitcher.BeginInteract"/>), at high and at low water.
    ///
    /// <para><b>What is pinned.</b> Standing on her deck the player is drawn inside her drawn hull, and
    /// nothing the interact highlight draws lies outside it. The highlight once lit the player's own
    /// hidden body sprite (he is parented under the boat, and the ice box on her root is the fixture on
    /// offer): a pale copy of the old sprite sheet stood on the water at his plan position.</para>
    ///
    /// <para>Bounds are read off renderers, so the assertions need no graphics device. Pictures are
    /// written only when <c>HH_MOORED_DORY_PLATES</c> names a folder and a device is present.</para>
    /// </summary>
    public class MooredDoryOnDeckPlayTests
    {
        private const string StPeters = "StPeters";
        private const string CleanupSceneName = "MooredDoryOnDeckCleanup";
        private const int PlateWidth = 1920, PlateHeight = 1080;

        /// <summary>The clock of the real-play report: 18:26 (18.44 h) on day 1008, about +2.07 m.</summary>
        private const int ReportDay = 1008;
        private const float ReportHour = 18.44f;

        /// <summary>How close a drawn renderer may come to the hull's drawn edge and still read as in
        /// it: one art pixel at 32 px/m.</summary>
        private const float OnePixel = 1f / 32f;

        private readonly List<GameObject> _resident = new List<GameObject>();
        private readonly StringBuilder _log = new StringBuilder();
        private RenderTexture _rt;
        private Camera _cam;
        private string _plates;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _resident.Clear();
            _resident.AddRange(PersistentRoots());
            _plates = System.Environment.GetEnvironmentVariable("HH_MOORED_DORY_PLATES");
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) _plates = null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            if (_cam != null) _cam.targetTexture = null;
            if (_rt != null) { _rt.Release(); Object.Destroy(_rt); _rt = null; }
            _cam = null;
            if (_log.Length > 0)
            {
                string dir = !string.IsNullOrEmpty(_plates) ? _plates : System.IO.Path.GetFullPath("Temp");
                Directory.CreateDirectory(dir);
                File.AppendAllText(System.IO.Path.Combine(dir, "moored-dory-log.txt"), _log.ToString());
                _log.Clear();
            }

            // One fixture serves both tides, so each case leaves nothing behind: the region is unloaded
            // and the persistent roots the load added (player, camera, services) are destroyed by
            // identity. Without this the second case started with the player still aboard.
            if (GameServices.Clock != null) GameServices.Clock.TimeScale = 1f;
            Scene clean = SceneManager.GetSceneByName(CleanupSceneName);
            if (!clean.IsValid() || !clean.isLoaded) clean = SceneManager.CreateScene(CleanupSceneName);
            if (clean.IsValid()) SceneManager.SetActiveScene(clean);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s.IsValid() && s != clean && s.name == StPeters)
                    yield return HiddenHarbours.Tests.Support.SceneSettle.Unload(s);
            }
            foreach (GameObject go in PersistentRoots())
                if (go != null && !_resident.Contains(go)) Object.DestroyImmediate(go);
            GameServices.Reset();
            yield return null;
        }

        private static List<GameObject> PersistentRoots()
        {
            var probe = new GameObject("__ddolProbe");
            Object.DontDestroyOnLoad(probe);
            Scene s = probe.scene;
            Object.DestroyImmediate(probe);
            return s.IsValid() ? new List<GameObject>(s.GetRootGameObjects()) : new List<GameObject>();
        }

        [UnityTest]
        public IEnumerator OnDeck_AtHighWater_TheFigureIsInTheHullAndNothingLitStandsOnTheWater()
        {
            yield return BoardAndMeasure("high", HighWaterTime);
        }

        [UnityTest]
        public IEnumerator OnDeck_AtLowWater_TheFigureIsInTheHullAndNothingLitStandsOnTheWater()
        {
            yield return BoardAndMeasure("low", LowWaterTime);
        }

        // ------------------------------------------------------------------------------------------

        private static double HighWaterTime(double secondsPerDay)
            => (ReportDay + ReportHour / 24.0) * secondsPerDay;

        /// <summary>The lowest water on the report's day, found off the deterministic tide.</summary>
        private static double LowWaterTime(double secondsPerDay)
        {
            IEnvironmentService env = GameServices.Environment;
            double day0 = ReportDay * secondsPerDay, best = day0;
            float lowest = float.PositiveInfinity;
            const int Samples = 24 * 12;
            for (int i = 0; i <= Samples; i++)
            {
                double t = day0 + secondsPerDay * i / Samples;
                float w = env.WaterLevelAt(t);
                if (w < lowest) { lowest = w; best = t; }
            }
            return best;
        }

        private IEnumerator BoardAndMeasure(string tide, Func<double, double> when)
        {
            LogAssert.ignoreFailingMessages = true;   // the region logs decor complaints of its own
            yield return HiddenHarbours.Tests.Support.SceneSettle.Load(StPeters, LoadSceneMode.Single);
            for (int i = 0; i < 30; i++) yield return null;
            if (!ShellFlow.AtTitle)
                Assert.Ignore($"SKIPPED: {StPeters} did not settle at the title (shell {ShellFlow.Phase}).");

            string save = System.Environment.GetEnvironmentVariable("HH_TEST_RUN_SAVE");
            if (string.IsNullOrEmpty(save))
                Assert.Ignore("SKIPPED: HH_TEST_RUN_SAVE is not set, and this case leaves the title, so the save would be written.");

            IGameClock clock = GameServices.Clock;
            GameConfig config = GameServices.Config;
            IEnvironmentService env = GameServices.Environment;
            Assert.IsNotNull(clock, "no clock");
            Assert.IsNotNull(config, "no config");
            Assert.IsNotNull(env, "no environment");

            double t = when(config.SecondsPerDay);
            clock.SeekTo(t);
            clock.TimeScale = 0f;
            ShellFlow.Reset();   // out of the title: world input live, as after Continue
            for (int i = 0; i < 10; i++) yield return null;
            float water = env.WaterLevelAt(clock.TotalSeconds);
            Say($"== {tide}: day {clock.DayIndex} hour {clock.HourOfDay:0.000} water {water:0.000} m");

            var switcher = Object.FindFirstObjectByType<ControlSwitcher>();
            Assert.IsNotNull(switcher, "no ControlSwitcher");
            GameObject doryGo = GameObject.Find("Dory");
            Assert.IsNotNull(doryGo, "no Dory");
            Transform dory = doryGo.transform;
            Transform player = GameServices.PlayerTransform;
            Assert.IsNotNull(player, "no player");

            // The pier head, where the dory's crossing is offered: the deck's east end, abreast of her.
            Rect deck = StPetersWharf.WholeFootprint();
            Vector2 head = new Vector2(deck.xMax - StPetersLandingLayout.StandingInset,
                                       deck.yMax - StPetersLandingLayout.StandingInset);
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null) body.position = head;
            player.position = new Vector3(head.x, head.y, player.position.z);
            for (int i = 0; i < 20; i++) yield return null;
            Say($"pier head {Fmt(player.position)}; dory root {Fmt(dory.position)}; mode {switcher.Mode}; " +
                $"boardable {switcher.BoardableNow()}");

            yield return Shoot($"{tide}-0-pier-head", player.position);

            Assert.AreEqual(ControlMode.OnFoot, switcher.Mode, $"{tide}: the case starts with him on the pier, on foot");
            Assert.IsTrue(switcher.BoardableNow(), $"{tide}: the dory must be boardable from the pier head");
            Assert.IsTrue(switcher.BeginInteract(), $"{tide}: the interact key's entry must start the boarding");
            float until = Time.realtimeSinceStartup + 20f;
            while (switcher.Mode != ControlMode.OnDeck && Time.realtimeSinceStartup < until) yield return null;
            Assert.AreEqual(ControlMode.OnDeck, switcher.Mode, $"{tide}: one press stands him on her deck");
            for (int i = 0; i < 60; i++) yield return null;
            Assert.IsTrue(player.IsChildOf(dory), $"{tide}: on deck he rides her root");

            InteractOfferChanged offer = InteractOffer.Current;
            var presenter = Object.FindFirstObjectByType<InteractAffordancePresenter>();
            Say($"on deck: player {Fmt(player.position)} parent {(player.parent != null ? player.parent.name : "none")}; " +
                $"offer '{offer.Id}' '{offer.Label}' src {offer.Source}; presenter target " +
                $"{(presenter != null && presenter.Target != null ? Path(presenter.Target.transform) : "none")}");

            Bounds hull = HullDrawnBounds(dory, player);
            Say($"hull drawn bounds {Fmt(hull.min)}..{Fmt(hull.max)}; root - hull centre {Fmt(dory.position - hull.center)}");

            var failures = new List<string>();
            int figures = 0;
            foreach (Renderer r in doryGo.GetComponentsInChildren<Renderer>())
            {
                if (!Drawn(r)) continue;
                bool isFigure = Path(r.transform).Contains("MeshCharacter") || r.transform.IsChildOf(player);
                if (!isFigure || r is LineRenderer || r is TrailRenderer || r is ParticleSystemRenderer) continue;
                if (r.name == "SpriteShadow" || r.name == "HHSilhouetteMask") continue;
                Vector2 feet = new Vector2(r.bounds.center.x, r.bounds.min.y);
                bool inside = Inside(hull, feet);
                figures++;
                Say($"figure renderer {Path(r.transform)} {r.GetType().Name} bounds {Fmt(r.bounds.min)}..{Fmt(r.bounds.max)} feet {Fmt(feet)} inside {inside}");
                if (!inside) failures.Add($"{tide}: the drawn figure '{Path(r.transform)}' stands at {Fmt(feet)}, outside the hull's drawn bounds {Fmt(hull.min)}..{Fmt(hull.max)}");
            }
            if (figures == 0) failures.Add($"{tide}: no drawn figure aboard at all");

            GameObject affordance = GameObject.Find("InteractAffordance");
            if (affordance != null)
                foreach (SpriteRenderer r in affordance.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (!Drawn(r)) continue;
                    bool inside = Inside(hull, r.bounds.min) && Inside(hull, r.bounds.max);
                    Say($"affordance {r.name} sprite '{(r.sprite != null ? r.sprite.name : "none")}' bounds {Fmt(r.bounds.min)}..{Fmt(r.bounds.max)} inside {inside}");
                    if (!inside) failures.Add($"{tide}: the highlight '{r.name}' draws '{(r.sprite != null ? r.sprite.name : "none")}' at {Fmt(r.bounds.min)}..{Fmt(r.bounds.max)}, outside the hull's drawn bounds");
                }

            yield return Shoot($"{tide}-1-on-deck-moored", hull.center);

            // On to the thwart and five metres west, for the pictures (the pier's sorting is described,
            // not asserted, here).
            yield return TakeTheThwartAndRow(tide, switcher, doryGo, player);

            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        private IEnumerator TakeTheThwartAndRow(string tide, ControlSwitcher switcher, GameObject doryGo, Transform player)
        {
            var walk = player.GetComponent<DeckWalkController>();
            if (walk != null)
            {
                Vector3 helm = switcher.HelmWorldPosition;
                walk.SnapTo((Vector2)(helm - doryGo.transform.position));
                for (int i = 0; i < 5; i++) yield return null;
            }
            Say($"at helm reach {switcher.TakesTheHelmOnThisPress()} player {Fmt(player.position)} helm {Fmt(switcher.HelmWorldPosition)}");
            if (!switcher.TakesTheHelmOnThisPress()) yield break;
            switcher.BeginInteract();
            for (int i = 0; i < 30; i++) yield return null;
            Say($"mode {switcher.Mode}; sorting order {doryGo.GetComponent<SortingGroup>()?.sortingOrder}");
            Bounds hull = HullDrawnBounds(doryGo.transform, player);
            yield return Shoot($"{tide}-2-at-thwart-moored", hull.center);

            var oars = doryGo.GetComponent<DevBoatInput>();
            if (oars == null || switcher.Mode != ControlMode.Aboard) yield break;
            Vector2 start = doryGo.transform.position;
            float sign = 1f;
            float until = Time.realtimeSinceStartup + 25f;
            Time.timeScale = 1f;
            while (Time.realtimeSinceStartup < until)
            {
                oars.DriveOars(sign, sign, false);
                yield return null;
                Vector2 moved = (Vector2)doryGo.transform.position - start;
                if (moved.x > 0.5f && sign > 0f) sign = -1f;   // she went east: the other way is ahead west
                if (start.x - doryGo.transform.position.x >= 5f) break;
            }
            for (int i = 0; i < 20; i++) { oars.DriveOars(0f, 0f, true); yield return null; }
            hull = HullDrawnBounds(doryGo.transform, player);
            Say($"rowed {start.x - doryGo.transform.position.x:0.00} m west: root {Fmt(doryGo.transform.position)} " +
                $"order {doryGo.GetComponent<SortingGroup>()?.sortingOrder}; hull {Fmt(hull.min)}..{Fmt(hull.max)}");
            yield return Shoot($"{tide}-3-rowed-5m", hull.center);
        }

        // ------------------------------------------------------------------------------------------

        /// <summary>The union of the hull's own drawn renderers: everything under her picture that is not
        /// the player, not his figure, and not a line or an effect.</summary>
        private static Bounds HullDrawnBounds(Transform dory, Transform player)
        {
            bool any = false;
            Bounds b = default;
            var driver = dory.GetComponentInChildren<MeshHullDriver>();
            Transform visual = driver != null && driver.Visual != null ? driver.Visual : dory;
            foreach (Renderer r in visual.GetComponentsInChildren<Renderer>())
            {
                if (!Drawn(r)) continue;
                if (!(r is MeshRenderer) && !(r is SpriteRenderer)) continue;
                if (r.transform.IsChildOf(player) || Path(r.transform).Contains("MeshCharacter")) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            Assert.IsTrue(any, "the dory draws no hull renderer");
            return b;
        }

        private static bool Inside(Bounds b, Vector2 p)
            => p.x >= b.min.x - OnePixel && p.x <= b.max.x + OnePixel &&
               p.y >= b.min.y - OnePixel && p.y <= b.max.y + OnePixel;

        private static bool Drawn(Renderer r)
            => r != null && r.enabled && !r.forceRenderingOff && r.gameObject.activeInHierarchy &&
               (!(r is SpriteRenderer s) || (s.sprite != null && s.color.a > 0f));

        private IEnumerator Shoot(string name, Vector3 centre)
        {
            if (string.IsNullOrEmpty(_plates)) yield break;
            if (_cam == null)
            {
                foreach (CameraFollow f in Object.FindObjectsByType<CameraFollow>(FindObjectsSortMode.None))
                {
                    if (f == null || !f.isActiveAndEnabled) continue;
                    if (_resident.Contains(f.transform.root.gameObject)) continue;
                    _cam = f.GetComponent<Camera>();
                    break;
                }
                if (_cam == null) yield break;
                _rt = new RenderTexture(PlateWidth, PlateHeight, 24, RenderTextureFormat.ARGBHalf);
                _rt.Create();
            }
            _cam.targetTexture = _rt;
            for (int i = 0; i < 90; i++) yield return null;   // the follow settles on the game's own framing
            _cam.Render();
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = _rt;
            var tex = new Texture2D(PlateWidth, PlateHeight, TextureFormat.RGBAFloat, false, true);
            tex.ReadPixels(new Rect(0, 0, PlateWidth, PlateHeight), 0, 0);
            tex.Apply(false, false);
            RenderTexture.active = prev;
            Color[] px = tex.GetPixels();
            var outTex = new Texture2D(PlateWidth, PlateHeight, TextureFormat.RGBA32, false);
            var bytes = new byte[px.Length * 4];
            for (int i = 0; i < px.Length; i++)
            {
                Color c = new Color(Mathf.Clamp01(px[i].r), Mathf.Clamp01(px[i].g), Mathf.Clamp01(px[i].b), 1f).gamma;
                bytes[i * 4] = (byte)Mathf.RoundToInt(c.r * 255f);
                bytes[i * 4 + 1] = (byte)Mathf.RoundToInt(c.g * 255f);
                bytes[i * 4 + 2] = (byte)Mathf.RoundToInt(c.b * 255f);
                bytes[i * 4 + 3] = 255;
            }
            outTex.LoadRawTextureData(bytes);
            outTex.Apply();
            Directory.CreateDirectory(_plates);
            File.WriteAllBytes(System.IO.Path.Combine(_plates, name + ".png"), outTex.EncodeToPNG());
            Object.Destroy(tex);
            Object.Destroy(outTex);
            Say($"[{name}] cam {Fmt(_cam.transform.position)} {_cam.orthographicSize * 2f:0.00} m tall");
        }

        private void Say(string line)
        {
            _log.AppendLine(line);
            Debug.Log("[MooredDory] " + line);
        }

        private static string Fmt(Vector3 v) => $"({v.x:0.00}, {v.y:0.00})";

        private static string Path(Transform t)
        {
            string p = t.name;
            for (Transform x = t.parent; x != null; x = x.parent) p = x.name + "/" + p;
            return p;
        }
    }
}
