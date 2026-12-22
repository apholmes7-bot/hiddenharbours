using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.Core;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>A wharf, at an hour, held still, photographed through the game's own camera</b> — the scaffolding
    /// every lighting plate in this project needs, and the four ordering laws that each cost a convincing
    /// WRONG plate before they were found.
    ///
    /// <para><b>Why a real region and the game's own camera.</b> What a lighting change does is a claim about
    /// what a player sees: the day/night multiply, the additive glows above it and the lamp shadows above
    /// those, composited in that order over actual planks and bollards. None of that exists in a synthetic
    /// stage — and the overlay and every light quad are pinned to <c>Camera.main</c>'s own frustum and depth,
    /// so a second camera photographs a frame with the night missing.</para>
    ///
    /// <para><b>⚠️⚠️ THE FOUR LAWS, in the order they bite:</b>
    /// <list type="number">
    ///   <item><b>The game clock holds the sun; it does not hold the SEA.</b> The water animates on ENGINE
    ///     time, and 639,757 pixels of a 1,080,000-pixel plate changed between two IDENTICAL frames — a noise
    ///     floor that swallows anything a lamp does. Engine time has to stop too.</item>
    ///   <item><b><c>DayNightController</c> publishes on init and thereafter follows a MOVING clock.</b> Seek
    ///     and stop the clock in one breath and the frame keeps the hour the SCENE LOADED at: a 02:00 plate
    ///     came back over a bright noon sea, and a night-gated lamp over a daylit sea emits nothing at all,
    ///     which reads as a broken feature. Let the clock RUN until the tint settles, and confirm it arrived
    ///     by asking <see cref="LightMath"/> whether the lamps are gated the way the hour wants.</item>
    ///   <item><b>Freeze AFTER the camera has arrived.</b> The overlay is fitted to the camera every
    ///     LateUpdate, so a camera that moves or zooms while time is frozen leaves the night behind as a
    ///     RECTANGLE INSET in the plate with daylight round it.</item>
    ///   <item><b>Attaching a RenderTexture CHANGES a camera's aspect</b> — and the overlay is fitted to
    ///     <c>orthographicSize × aspect</c>. Hand the camera its plate target BEFORE the world stops and
    ///     leave it there; swapping it inside the capture gives the same inset-rectangle picture from the
    ///     other direction.</item>
    /// </list></para>
    ///
    /// <para>⚠️ <c>LightsAreSourcesPlatePlayTests</c> (#733) predates this file and still carries its own copy
    /// of the scaffolding; it was in flight when this was extracted and moving it would have meant rewriting
    /// a fixture under review. Moving it across is a follow-up, and the laws above are the reason the copy
    /// must not be allowed to drift.</para>
    /// </summary>
    public sealed class WharfNightStage
    {
        /// <summary>Plate height in pixels; the WIDTH is derived from the camera's own aspect and never
        /// chosen — see law 4.</summary>
        public const int PlateHeightPx = 900;

        /// <summary>Below this tint luminance the day/night cycle is treated as not running — the threshold
        /// <c>LampShadowSystem</c> uses, so the fixture and the systems agree about what night is.</summary>
        private const float CycleActiveLuminance = 0.001f;

        private readonly string _sceneName;
        private readonly string _plateDir;
        private readonly List<Object> _spawned = new List<Object>();

        public Camera Camera { get; private set; }
        public int Width { get; private set; }
        public int Height { get; private set; }

        private RenderTexture _rt;

        public WharfNightStage(string sceneName, string plateDir, int height = PlateHeightPx)
        {
            Height = height;
            _sceneName = sceneName;
            _plateDir = plateDir;
        }

        /// <summary>Track an object the stage should destroy on teardown.</summary>
        public T Track<T>(T o) where T : Object { _spawned.Add(o); return o; }

        /// <summary>
        /// ⚠️ Call as the FIRST statement of a test, before any <c>yield</c>. An <c>Assert.Ignore</c> raised
        /// from inside a coroutine that has already yielded unwinds through the runner, the teardown still
        /// runs, and anything that throws there records the case as FAILED with the skip text attached —
        /// which is exactly how a fixture that should cost CI nothing turned a PR red.
        /// </summary>
        public static void RequireAGraphicsDevice()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                Assert.Ignore("SKIPPED, NOT VERIFIED — no graphics device (Null Device), so nothing rendered " +
                              "and nothing was proved. Expected on CI; a plate of a lamp needs a GPU.");
        }

        /// <summary>Load the region. The regions log decor-import complaints that have nothing to do with
        /// lights, so the log guard goes up — and comes down again in <see cref="TearDown"/>, because it is
        /// a STATIC and leaving it on hands every following test a suite in which no error can fail
        /// anything.</summary>
        public IEnumerator Load()
        {
            // The persistent roots that were there BEFORE this region came in, by identity: teardown
            // destroys every other one (see TearDown).
            _residentBefore.Clear();
            foreach (GameObject go in PersistentRoots()) _residentBefore.Add(go);
            _loaded = true;
            LogAssert.ignoreFailingMessages = true;
            yield return HiddenHarbours.Tests.Support.SceneSettle.Load(_sceneName, LoadSceneMode.Single);
            for (int i = 0; i < 6; i++) yield return null;
        }

        /// <summary>Seek to an hour and wait for the frame to actually WEAR it — laws 1 and 2. Engine time
        /// keeps running until <see cref="FrameOn"/>, which is law 3.</summary>
        public IEnumerator SetNight(float hour)
        {
            // ⚠️⚠️ THE SECOND REGION A RUN LOADS ARRIVES WITH NO CLOCK, and it is not that region's fault.
            // `GameRoot` publishes `GameServices.Clock` from `Awake` and is `DontDestroyOnLoad`, so the
            // FIRST scene's root survives every later `LoadSceneMode.Single` — and a later region's root,
            // finding one already there, never publishes its own. Meanwhile the first root's clock COMPONENT
            // lived in the scene that was just unloaded, so the published reference is a destroyed object:
            // fake-null, and `GameServices.Clock == null` is true. The clock the new region wired is sitting
            // right there in the loaded scene, unpublished. Republish it rather than skipping, or a fixture
            // can only ever photograph the first region a run happens to touch.
            if (GameServices.Clock == null)
            {
                var live = Object.FindFirstObjectByType<HiddenHarbours.Environment.GameClock>();
                if (live != null)
                {
                    GameServices.Clock = live;
                    if (GameServices.Config == null) GameServices.Config = live.Config;
                    Debug.Log($"[{_plateDir}] republished this region's own GameClock — the previous " +
                              "region's DontDestroyOnLoad GameRoot had left a destroyed one in its place");
                }
            }

            if (GameServices.Clock == null || GameServices.Config == null)
            {
                Assert.Ignore("SKIPPED — the region registered no clock, so the night cannot be pinned and a " +
                              "plate of it would be a plate of whatever hour the run happened to be in.");
                yield break;
            }
            Time.timeScale = 1f;
            GameServices.Clock.SeekTo((1.0 + hour / 24.0) * GameServices.Config.SecondsPerDay);

            bool wantLamps = hour < 5f || hour > 20f;
            Color tint = Shader.GetGlobalColor("_DayNightTint");
            int still = 0, frames = 0;
            while (frames < 900)
            {
                yield return null;
                frames++;
                Color now = Shader.GetGlobalColor("_DayNightTint");
                float move = Mathf.Abs(now.r - tint.r) + Mathf.Abs(now.g - tint.g) + Mathf.Abs(now.b - tint.b);
                still = move < 1e-4f ? still + 1 : 0;
                tint = now;
                if (still >= 4 && LampsAreGatedOn(tint) == wantLamps) break;
            }
            GameServices.Clock.TimeScale = 0f;
            for (int i = 0; i < 2; i++) yield return null;

            Debug.Log($"[{_plateDir}] asked for {hour:0.00} h; clock reads {GameServices.Clock.HourOfDay:0.00} h; " +
                      $"tint settled after {frames} frames at ({tint.r:0.000}, {tint.g:0.000}, {tint.b:0.000})");
            Assert.Less(frames, 900,
                $"the day/night tint never reached {hour:0.00} h — the lamps are gated " +
                $"{(LampsAreGatedOn(tint) ? "ON" : "OFF")} where this hour wants them " +
                $"{(wantLamps ? "ON" : "OFF")}, so every plate below would be of some other time of day.");
        }

        /// <summary>Park the game's own camera on a place, take the game's own framing, and only then stop
        /// the world — laws 3 and 4.</summary>
        public IEnumerator FrameOn(Vector2 at) => FrameOn(at, Height);

        public IEnumerator FrameOn(Vector2 at, int height)
        {
            // ⚠ The follow and the camera are taken from the SAME core, the one this load brought. A core an
            // earlier class left behind (#764) also has a CameraFollow and a Main Camera: picking the follow
            // and Camera.main separately framed the anchor through one camera and read the plate back
            // through the other, which sat 60 m away.
            CameraFollow follow = null;
            foreach (CameraFollow f in Object.FindObjectsByType<CameraFollow>(FindObjectsSortMode.None))
            {
                if (f == null) continue;
                bool brought = !_residentBefore.Contains(f.transform.root.gameObject);
                if (follow == null || brought) follow = f;
                if (brought) break;
            }
            if (follow == null)
            {
                Assert.Ignore("SKIPPED — the region has no CameraFollow, so the plate would be framed by the " +
                              "fixture rather than by the game.");
                yield break;
            }

            var anchor = Track(new GameObject("PlateAnchor"));
            anchor.transform.position = new Vector3(at.x, at.y, 0f);
            follow.Target = anchor.transform;
            // ⚠ Smooth = 0 means NEVER MOVE, not move instantly: the follow lerps by 1-exp(-Smooth·dt).
            follow.Smooth = 1000f;

            Camera cam = follow.GetComponent<Camera>();
            if (cam == null) cam = Camera.main;
            Assert.IsNotNull(cam, "no main camera — the overlay and every light quad are pinned to it");
            if (Camera.main != null && Camera.main != cam)
                Debug.LogWarning($"[{_plateDir}] Camera.main is '{Camera.main.name}' in " +
                                 $"'{Camera.main.gameObject.scene.name}', not the camera of the region now loaded: a " +
                                 "core an earlier class left behind. The plate is taken through this load's camera.");

            Vector3 lastPos = cam.transform.position;
            float lastSize = cam.orthographicSize;
            int still = 0, frames = 0;
            while (still < 5 && frames < 400)
            {
                yield return null;
                frames++;
                bool moved = (cam.transform.position - lastPos).sqrMagnitude > 1e-8f
                             || Mathf.Abs(cam.orthographicSize - lastSize) > 1e-5f;
                still = moved ? 0 : still + 1;
                lastPos = cam.transform.position;
                lastSize = cam.orthographicSize;
            }
            Assert.Less(frames, 400, "the camera never stopped moving, so the overlay it is fitted to would " +
                                     "be a frame behind every plate below");

            Camera = cam;
            Height = height;
            Width = Mathf.RoundToInt(Height * cam.aspect);
            _rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGBHalf);
            _rt.Create();
            Camera.targetTexture = _rt;             // law 4: before the freeze, and it stays
            for (int i = 0; i < 6; i++) yield return null;

            Time.timeScale = 0f;                    // law 1: and only now
            for (int i = 0; i < 2; i++) yield return null;
        }

        /// <summary>Move an already-framed camera to another place, keeping its plate target (law 4): engine
        /// time runs while the camera travels and stops again once it has arrived (laws 1 and 3). The game
        /// clock is not touched, so the hour holds.</summary>
        public IEnumerator ReFrameOn(Vector2 at)
        {
            Assert.IsNotNull(Camera, "ReFrameOn before FrameOn: there is no plate to keep");
            var follow = Object.FindFirstObjectByType<CameraFollow>();
            Assert.IsNotNull(follow, "the region lost its CameraFollow");
            var anchor = Track(new GameObject("PlateAnchor"));
            anchor.transform.position = new Vector3(at.x, at.y, 0f);
            follow.Target = anchor.transform;
            follow.Smooth = 1000f;
            Time.timeScale = 1f;
            Vector3 lastPos = Camera.transform.position;
            int still = 0, frames = 0;
            while (still < 5 && frames < 400)
            {
                yield return null;
                frames++;
                still = (Camera.transform.position - lastPos).sqrMagnitude > 1e-8f ? 0 : still + 1;
                lastPos = Camera.transform.position;
            }
            Assert.Less(frames, 400, "the camera never stopped moving");
            for (int i = 0; i < 6; i++) yield return null;
            Time.timeScale = 0f;
            for (int i = 0; i < 2; i++) yield return null;
        }

        // The camera target is ARGBHalf. Each possible channel value has one exact
        // answer under the same clamped Color.gamma conversion, even over hundreds
        // of paired full-frame captures. Build this once on the test thread.
        static byte[] s_GammaBytes;

        static byte[] GammaBytes()
        {
            var table = new byte[ushort.MaxValue + 1];
            for (int i = 0; i < table.Length; i++)
            {
                float linear = Mathf.Clamp01(Mathf.HalfToFloat((ushort)i));
                table[i] = (byte)Mathf.RoundToInt(new Color(linear, linear, linear).gamma.r * 255f);
            }
            return table;
        }

        /// <summary>Render the game's camera as the player sees it and read it back, gamma-corrected — the
        /// project is LINEAR, so a raw float read-back saves far too dark.</summary>
        public byte[] Capture()
        {
            AssertTheLensKeepsTheFigureGrid(Camera);
            Camera.Render();

            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = _rt;
            var tex = new Texture2D(Width, Height, TextureFormat.RGBAHalf, false, true);
            ushort[] channels;
            try
            {
                tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                // ReadPixels already filled the CPU buffer. No upload back to the GPU.
                channels = tex.GetRawTextureData<ushort>().ToArray();
            }
            finally
            {
                RenderTexture.active = prev;
                Object.DestroyImmediate(tex);
            }

            byte[] gamma = s_GammaBytes ??= GammaBytes();
            var bytes = new byte[channels.Length];
            for (int i = 0; i < channels.Length; i += 4)
            {
                bytes[i] = gamma[channels[i]];
                bytes[i + 1] = gamma[channels[i + 1]];
                bytes[i + 2] = gamma[channels[i + 2]];
                bytes[i + 3] = 255;
            }
            return bytes;
        }

        /// <summary>
        /// The figure pixel look draws figures on the art-pixel grid only through a camera whose pixel perfect
        /// lens neither crops nor upscales through a texture (<c>IsoFacetFigureTarget</c>'s gate); the game ships
        /// that lens with no crop. A plate taken through a cropping lens shows the figures at full screen
        /// resolution, smooth next to blocky furniture, which is not how the game looks. Only checked where a
        /// frame is actually drawn and a figure is live.
        /// </summary>
        public static void AssertTheLensKeepsTheFigureGrid(Camera camera)
        {
            if (camera == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;
            if (!GameServices.FigurePixelTarget || !HiddenHarbours.Art.IsoFacetFigureTarget.FiguresLive) return;
            foreach (Behaviour lens in camera.GetComponents<Behaviour>())
            {
                if (lens == null || !lens.enabled || lens.GetType().Name != "PixelPerfectCamera") continue;
                string crop = lens.GetType().GetProperty("cropFrame")?.GetValue(lens)?.ToString();
                bool upscales = lens.GetType().GetProperty("upscaleRT")?.GetValue(lens) is bool on && on;
                Assert.IsTrue((crop == null || crop == "None") && !upscales,
                    $"the plate camera's pixel perfect lens has crop '{crop}' and upscales through a texture: {upscales}. The " +
                    "figure pixel look refuses that lens, so the figures in this plate would not be on the pixel " +
                    "grid the game draws them on. Leave the crop at None and do not upscale through a texture.");
            }
        }

        public void SavePlate(string name, byte[] rgbaBottomLeft)
        {
            var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            tex.LoadRawTextureData(rgbaBottomLeft);
            tex.Apply();
            string dir = Path.Combine(Application.temporaryCachePath, _plateDir);
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, name);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Debug.Log($"[{_plateDir}] plate written: {path}");
        }

        /// <summary>Put the world back: the log guard, engine time, the spawned objects and the region — all
        /// four are STATE that outlives a test, and a PlayMode run shares one player loop.</summary>
        public IEnumerator TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            Time.timeScale = 1f;

            if (Camera != null) Camera.targetTexture = null;
            if (_rt != null) { _rt.Release(); Object.DestroyImmediate(_rt); _rt = null; }
            yield return HiddenHarbours.Tests.Support.SceneSettle.DestroyAndSettle(_spawned.ToArray());
            _spawned.Clear();

            // ⚠️ LOOK THE CLEANUP SCENE UP BEFORE CREATING IT. CreateScene THROWS on a name that already
            // exists, and a case that SKIPPED before loading the region leaves it resident because no
            // LoadSceneMode.Single ever came along to sweep it. On CI that is every case, and the throw
            // turned the skips into FAILURES carrying their own skip text.
            string cleanupName = _plateDir + "Cleanup";
            Scene clean = SceneManager.GetSceneByName(cleanupName);
            if (!clean.IsValid() || !clean.isLoaded) clean = SceneManager.CreateScene(cleanupName);
            if (clean.IsValid()) SceneManager.SetActiveScene(clean);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s.IsValid() && s != clean && s.name == _sceneName)
                    yield return HiddenHarbours.Tests.Support.SceneSettle.Unload(s);
            }

            // ⚠ #764: a Single load of a region promotes the persistent core's roots (the player, his
            // dory, the main camera and its listener) into DontDestroyOnLoad, and unloading the region
            // leaves them there. Every class that came after a stage inherited a live player with a
            // collider, a live boat and a second listener; a raycast in the next class hit that player.
            // Destroy exactly the roots this stage's load added, by identity, then clear the service
            // slots that pointed into them. WharfBuildingPass2PlatePlayTests does the same.
            if (_loaded)
            {
                foreach (GameObject go in PersistentRoots())
                    if (go != null && !_residentBefore.Contains(go)) Object.DestroyImmediate(go);
                _residentBefore.Clear();
                GameServices.Reset();
                _loaded = false;
                yield return null;
            }
        }

        private readonly HashSet<GameObject> _residentBefore = new HashSet<GameObject>();
        private bool _loaded;

        private static List<GameObject> PersistentRoots()
        {
            var probe = new GameObject("__ddolProbe");
            Object.DontDestroyOnLoad(probe);
            Scene s = probe.scene;
            Object.DestroyImmediate(probe);
            var roots = new List<GameObject>();
            if (s.IsValid()) s.GetRootGameObjects(roots);
            return roots;
        }

        // ---- the measurements ------------------------------------------------------------------------

        /// <summary>How many pixels got brighter than <paramref name="threshold"/> (summed over three
        /// channels of a 0..255 read-back). It counts AREA, because "a round glow" is a claim about area.</summary>
        public static int Footprint(byte[] before, byte[] after, int threshold = 30)
        {
            int n = 0;
            for (int i = 0; i + 3 < before.Length; i += 4)
            {
                int d = (after[i] - before[i]) + (after[i + 1] - before[i + 1]) + (after[i + 2] - before[i + 2]);
                if (d > threshold) n++;
            }
            return n;
        }

        /// <summary>The same, as a mask, so a second arm can be judged on the FIRST arm's pixels.</summary>
        public static bool[] LitMask(byte[] before, byte[] after, out int count, int threshold = 30)
        {
            var mask = new bool[before.Length / 4];
            count = 0;
            for (int i = 0, p = 0; i + 3 < before.Length; i += 4, p++)
            {
                int d = (after[i] - before[i]) + (after[i + 1] - before[i + 1]) + (after[i + 2] - before[i + 2]);
                if (d > threshold) { mask[p] = true; count++; }
            }
            return mask;
        }

        /// <summary>
        /// <b>Relative local contrast over a mask</b> — mean neighbour-to-neighbour luminance step divided by
        /// mean luminance. What "washed out" means as a number.
        ///
        /// <para>⚠ It has to be LOCAL and it has to be RELATIVE. Plain variance says a big smooth cream DISC
        /// is the more detailed picture, because a smooth gradient has enormous variance and no structure —
        /// it measures the very blob under review. Neighbour steps ignore the gradient and count the planks;
        /// dividing by the mean is what makes ADDING a flat sheet of light register as the LOSS it is, and
        /// what makes MULTIPLYING register as the no-op it is.</para>
        /// </summary>
        public float RelativeLocalContrast(byte[] frame, bool[] mask)
        {
            double stepSum = 0, lumaSum = 0; int n = 0;
            for (int y = 0; y < Height - 1; y++)
            {
                for (int x = 0; x < Width - 1; x++)
                {
                    int p = y * Width + x;
                    if (!mask[p]) continue;
                    double c = Luma(frame, p);
                    stepSum += System.Math.Abs(Luma(frame, p + 1) - c)
                             + System.Math.Abs(Luma(frame, p + Width) - c);
                    lumaSum += c;
                    n++;
                }
            }
            return (n == 0 || lumaSum <= 0) ? 0f : (float)(stepSum / lumaSum);
        }

        /// <summary>
        /// <see cref="RelativeLocalContrast"/> measured in LINEAR light: each read-back byte is taken back
        /// through the sRGB curve before the luminance. A multiply scales linear light, so this is the
        /// measure under which a multiply is exactly a no-op. The gamma measure is not: the sRGB curve
        /// is steep near black, so lighting very dark ground (a few of 255) lifts its mean by more than
        /// its 8-bit steps, and the gamma ratio falls although no detail is lost and nothing clips.
        /// </summary>
        public float RelativeLocalContrastLinear(byte[] frame, bool[] mask)
        {
            double stepSum = 0, lumaSum = 0; int n = 0;
            for (int y = 0; y < Height - 1; y++)
            {
                for (int x = 0; x < Width - 1; x++)
                {
                    int p = y * Width + x;
                    if (!mask[p]) continue;
                    double c = LumaLinear(frame, p);
                    stepSum += System.Math.Abs(LumaLinear(frame, p + 1) - c)
                             + System.Math.Abs(LumaLinear(frame, p + Width) - c);
                    lumaSum += c;
                    n++;
                }
            }
            return (n == 0 || lumaSum <= 0) ? 0f : (float)(stepSum / lumaSum);
        }

        /// <summary>Luminance of a read-back pixel in linear light (the bytes are gamma).</summary>
        public static double LumaLinear(byte[] frame, int pixel)
        {
            int i = pixel * 4;
            return 0.299 * Mathf.GammaToLinearSpace(frame[i] / 255f)
                 + 0.587 * Mathf.GammaToLinearSpace(frame[i + 1] / 255f)
                 + 0.114 * Mathf.GammaToLinearSpace(frame[i + 2] / 255f);
        }

        /// <summary>Mean luminance over a mask, 0..1 — "how lit is this patch".</summary>
        public static float MeanLuma(byte[] frame, bool[] mask)
        {
            double sum = 0; int n = 0;
            for (int i = 0, p = 0; i + 3 < frame.Length; i += 4, p++)
            {
                if (mask != null && !mask[p]) continue;
                sum += Luma(frame, p); n++;
            }
            return n == 0 ? 0f : (float)(sum / n);
        }

        public static double Luma(byte[] frame, int pixel)
        {
            int i = pixel * 4;
            return (0.299 * frame[i] + 0.587 * frame[i + 1] + 0.114 * frame[i + 2]) / 255.0;
        }

        /// <summary>Is the additive lights' night gate open at this tint? Asked of <see cref="LightMath"/> at
        /// <c>SceneLight</c>'s own shipped threshold and softness — the function the shader mirrors — so the
        /// fixture never decides for itself what counts as night.</summary>
        public static bool LampsAreGatedOn(Color tint)
        {
            float luminance = 0.299f * tint.r + 0.587f * tint.g + 0.114f * tint.b;
            return HiddenHarbours.Art.LightMath.NightGate(luminance, 0.12f, 0.35f) > 0.5f;
        }
    }
}
