using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// THE SEA SHADED ONCE IS THE SEA THE MESH SHADES. Where art cells cannot be shared (a view of 33.75 m and
    /// wider, or a zoom between two steps) the displaced mesh only tells each screen pixel its place, and the sea is
    /// shaded once over the screen. That is a saving and nothing else: the same frozen moment drawn both ways must
    /// be the same picture, at a shore, in open water, and between two zoom steps. In the walking views, which
    /// share art cells, neither the path nor the picture changes. One view holds a boat afloat, whose waterline is
    /// the sea's own depth. No GPU on CI: skipped there.
    /// </summary>
    public class SeaShadedOncePlayTests
    {
        const string StPetersScene = "StPeters";
        const int Day = 59;
        const float Hour = 13f;
        const int PlateHeight = 1080;
        static readonly Vector2 Beach = new Vector2(25f, -65f), Sea = new Vector2(120f, -150f);
        const float Walking = 11.25f, Between = 21.3f, Aboard = 33.75f, Widest = 67.5f;
        /// <summary>A step of one in 255 is rounding, not another sea.</summary>
        const int SameStep = 1;

        WharfNightStage _stage;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            DisplacedWaterRegistry.ShadeOnce = true;
            Time.timeScale = 1f;
            if (_stage != null)
            {
                if (_stage.Camera != null) _stage.Camera.ResetAspect();
                yield return _stage.TearDown();
                _stage = null;
            }
        }

        [UnityTest, Timeout(1_200_000)]
        public IEnumerator TheSameMoment_DrawnBothWays_IsTheSamePicture()
        {
            WharfNightStage.RequireAGraphicsDevice();
            _stage = new WharfNightStage(StPetersScene, "sea-shaded-once", PlateHeight);
            yield return _stage.Load();
            Assert.IsNotNull(GameServices.Clock, "harness: no clock");
            GameServices.Clock.TimeScale = 0f;
            GameServices.Clock.SeekTo((Day + Hour / 24.0) * GameServices.Config.SecondsPerDay);
            for (int f = 0; f < 120; f++) yield return null;
            // 1920 x 1080 whatever the Game view's shape, so the walking view shares its art cells three by three.
            foreach (CameraFollow f in Object.FindObjectsByType<CameraFollow>(FindObjectsSortMode.None))
                if (f.TryGetComponent(out Camera lens)) lens.aspect = 16f / 9f;
            yield return _stage.FrameOn(Beach);
            Assert.AreEqual(1920, _stage.Width, "harness: the plate is 16:9");
            var follow = _stage.Camera.GetComponent<CameraFollow>();
            Transform anchor = follow.Target;

            Vector2 shore = WaterlineBelow(Beach);
            IsoFacetHullRenderer boat = BoatAfloat();
            Assert.IsNotNull(boat, "harness: no boat afloat at this hour");
            var wrong = new List<string>();
            foreach (var (at, height, once, hull) in new[]
                     {
                         (shore, Walking, false, false), (shore, Between, true, false), (shore, Aboard, true, false),
                         (Sea, Aboard, true, false), (Sea, Widest, true, false), (Vector2.zero, Aboard, true, true),
                     })
            {
                Vector2 centre = hull ? (Vector2)boat.transform.position : at;
                string where = $"{height} m at {centre}{(hull ? " (a boat)" : "")}";
                yield return Frame(follow, anchor, centre, height);
                yield return ShadersReady();

                byte[] mesh = Shot(false);
                Assert.IsFalse(DisplacedWaterRegistry.ShadedOnce, "switched off, the mesh shades the sea itself");
                byte[] screen = Shot(true);
                bool did = DisplacedWaterRegistry.ShadedOnce;
                Assert.AreEqual(0, Apart(mesh, Shot(false), out _), $"{where}: the mesh drawn twice differs, so nothing can be compared");
                if (did != once) wrong.Add($"{where}: shaded once is {did}, expected {once}");
                int apart = Apart(mesh, screen, out int most);
                Debug.Log($"[sea-once] {where}: {apart} channels more than {SameStep} step apart, most {most}");
                if (apart > 0) wrong.Add($"{where}: {apart} channels differ, by up to {most} of 255");

                // The subject is in the picture: without the sea, and without the boat, it is another one.
                int seen = Apart(screen, Without(SeaRenderers()), out _);
                Assert.Greater(seen, _stage.Width * _stage.Height / 10, $"{where}: too little sea in view");
                if (hull) Assert.Greater(Apart(screen, Without(boat.GetComponentsInChildren<Renderer>()), out _), 500, $"{where}: no boat in view");
            }
            Assert.IsEmpty(wrong, string.Join("\n", wrong));
        }

        // Where the sea starts at this hour, straight down the sand from here.
        static Vector2 WaterlineBelow(Vector2 sand)
        {
            for (float down = 0f; down < 80f; down += 0.5f)
            {
                Vector2 p = sand + Vector2.down * down;
                if (HiddenHarbours.Player.TidalWalkability.DepthNow(p) > 0.1f) return p;
            }
            Assert.Fail($"harness: no sea below {sand}");
            return sand;
        }

        static IsoFacetHullRenderer BoatAfloat()
        {
            foreach (IsoFacetHullRenderer h in Object.FindObjectsByType<IsoFacetHullRenderer>(FindObjectsSortMode.InstanceID))
                if (h.isActiveAndEnabled && HiddenHarbours.Player.TidalWalkability.DepthNow(h.transform.position) > 0.8f) return h;
            return null;
        }

        static IEnumerable<Renderer> SeaRenderers()
        {
            foreach (Renderer r in Resources.FindObjectsOfTypeAll<Renderer>())
                if (r.gameObject.scene.IsValid() && r.renderingLayerMask == DisplacedWaterRegistry.RenderingLayer) yield return r;
        }

        byte[] Without(IEnumerable<Renderer> some)
        {
            var off = new List<Renderer>();
            foreach (Renderer r in some)
                if (r.enabled) { r.enabled = false; off.Add(r); }
            byte[] shot = Shot(true);
            foreach (Renderer r in off) r.enabled = true;
            return shot;
        }

        // The editor compiles a pass the first time it is drawn and shows a stand-in meanwhile.
        IEnumerator ShadersReady()
        {
#if UNITY_EDITOR
            DisplacedWaterRegistry.ShadeOnce = true;
            _stage.Camera.Render();
            for (int i = 0; i < 6000 && UnityEditor.ShaderUtil.anythingCompiling; i++) { yield return null; _stage.Camera.Render(); }
            Assert.IsFalse(UnityEditor.ShaderUtil.anythingCompiling, "harness: the sea's passes never finished compiling");
#endif
            yield return null;
        }

        byte[] Shot(bool once)
        {
            DisplacedWaterRegistry.ShadeOnce = once;
            _stage.Camera.Render();   // the first render after a switch only fills what the next one reads
            return _stage.Capture();
        }

        static int Apart(byte[] a, byte[] b, out int most)
        {
            int n = 0; most = 0;
            for (int i = 0; i < a.Length; i++)
            {
                int d = Mathf.Abs(a[i] - b[i]);
                if (d > SameStep) n++;
                if (d > most) most = d;
            }
            return n;
        }

        static IEnumerator Frame(CameraFollow follow, Transform anchor, Vector2 at, float worldHeight)
        {
            Time.timeScale = 1f;
            anchor.position = new Vector3(at.x, at.y, 0f);
            follow.enabled = true;
            follow.SetFraming(worldHeight, 0f);
            Camera cam = follow.GetComponent<Camera>();
            Vector3 lastPos = cam.transform.position;
            float lastSize = cam.orthographicSize;
            int still = 0;
            for (int f = 0; f < 400 && still < 5; f++)
            {
                yield return null;
                bool moved = (cam.transform.position - lastPos).sqrMagnitude > 1e-8f || Mathf.Abs(cam.orthographicSize - lastSize) > 1e-5f;
                still = moved ? 0 : still + 1;
                lastPos = cam.transform.position;
                lastSize = cam.orthographicSize;
            }
            // The follow only rests on whole steps; a view between two is what a turn of the wheel passes through.
            if (Mathf.Abs(cam.orthographicSize * 2f - worldHeight) > 0.01f)
            {
                follow.enabled = false;
                foreach (Behaviour b in cam.GetComponents<Behaviour>())
                    if (b != null && b.GetType().Name == "PixelPerfectCamera") b.enabled = false;
                cam.orthographicSize = worldHeight * 0.5f;
            }
            for (int f = 0; f < 6; f++) yield return null;
            Assert.AreEqual(worldHeight, cam.orthographicSize * 2f, 0.01f, "harness: the view asked for is the view drawn");
            Time.timeScale = 0f;
            yield return null;
        }
    }
}
