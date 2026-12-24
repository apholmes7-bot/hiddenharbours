using System.Collections;
using System.Collections.Generic;
using HiddenHarbours.App;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The kept picture is the frame he aimed at.</b> The main camera's pixel snapping fixes its view the first
    /// time it draws, and a camera copied from it looks where it looks, wherever the copy is then moved. So the
    /// picture is checked before the main camera has drawn, after, and as the view changes size, against a camera
    /// that never touched the main one. Ignored with no graphics device.
    /// </summary>
    public class PhotoAimedFramePlayTests
    {
        /// <summary>From the main camera's middle to the frame's: past the frame's own size, so the two views
        /// share no ground.</summary>
        static readonly Vector2 Aim = new Vector2(12f, -8f);

        /// <summary>A game past the arrival, so he is ashore on foot, where the camera snaps to the pixel grid.</summary>
        sealed class AshoreSave : ISaveService
        {
            readonly HashSet<string> _flags = new HashSet<string> { ArrivalOpening.ArrivedFlagKey };
            public SaveData Current { get; } = SaveMigration.NewGame();
            public bool LoadedExistingSave => false;
            public bool GetFlag(string key) => _flags.Contains(key);
            public void SetFlag(string key, bool value) { if (value) _flags.Add(key); else _flags.Remove(key); }
            public void Save() { }
        }

        readonly List<Object> _made = new List<Object>();
        RenderTexture _screen;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (Camera.main != null) Camera.main.targetTexture = null;
            if (_screen != null) Object.Destroy(_screen);
            foreach (Object o in _made) if (o != null) Object.Destroy(o);
            _made.Clear();
            ShellRestart.DestroyPersistentCore();
            GameServices.Reset();
            ShellFlow.Reset();
            InteractionGate.Reset();
            yield return null;
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator TheKeptPictureIsTheAimedFrame_FreshWarmed_AtEverySize_AtTheHelm_AtTheWheel_ZoomedAndShaking()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Ignore("The capture needs a graphics device.");

            ShellRestart.DestroyPersistentCore();
            GameServices.Reset();
            ShellFlow.Reset();
            GameServices.Save = new AshoreSave();
            yield return HiddenHarbours.Tests.Support.SceneSettle.Load("StPeters", LoadSceneMode.Single);
            yield return null;
            ShellFlow.ContinueGame();
            Camera main = Camera.main;
            Assert.IsNotNull(main);
            var follow = main.GetComponent<CameraFollow>();
            Assert.IsNotNull(follow);
            follow.OnControlModeChanged(new ControlModeChanged(ControlMode.OnFoot));
            follow.TickZoom(100d);
            yield return new WaitForSecondsRealtime(1f);
            var snapping = main.GetComponent<PixelPerfectCamera>();
            Assert.IsNotNull(snapping);
            int snapped = 0;
            PhotoCameraDef def = PhotoCameraDef.Load();
            var wrong = new List<string>();
            Check(main, def, "before the main camera has drawn", wrong);

            foreach (Vector2Int size in new[] { new Vector2Int(1920, 1080), new Vector2Int(1280, 720), new Vector2Int(3440, 1440), new Vector2Int(844, 390) })
            {
                Show(main, size);
                int drawn = 0;
                void Drawn(UnityEngine.Rendering.ScriptableRenderContext context, Camera camera) { if (camera == main) drawn++; }
                UnityEngine.Rendering.RenderPipelineManager.endCameraRendering += Drawn;
                try
                {
                    double until = Time.realtimeSinceStartupAsDouble + 10d;
                    while (drawn < 1 && Time.realtimeSinceStartupAsDouble < until) yield return null;
                    Assert.GreaterOrEqual(drawn, 1, "the main camera drew");
                    Check(main, def, $"{size.x} x {size.y}, first frame", wrong);
                    while (drawn < 4 && Time.realtimeSinceStartupAsDouble < until) yield return null;
                    if (snapping.enabled) snapped++;
                    Check(main, def, $"{size.x} x {size.y}, settled, snapping {snapping.enabled}", wrong);
                }
                finally { UnityEngine.Rendering.RenderPipelineManager.endCameraRendering -= Drawn; }
            }
            Assert.Greater(snapped, 0, "the main camera snaps on foot in at least one of these views");

            // The other ways the main camera can stand while he has the camera up.
            Show(main, new Vector2Int(1280, 720));
            float onFoot = main.orthographicSize;
            follow.OnActiveBoatChanged(new ActiveBoatChanged("boat.test_photo", 22.5f, 6f));
            follow.OnControlModeChanged(new ControlModeChanged(ControlMode.Aboard));
            follow.TickZoom(200d);
            yield return null;
            yield return null;
            Check(main, def, $"at the helm, still going out, half height {main.orthographicSize:0.00}", wrong);
            yield return new WaitForSecondsRealtime(3f);
            Assert.AreEqual(CameraFraming.Boat, follow.Framing);
            Assert.Greater(main.orthographicSize, onFoot, "the helm's view is wider");
            Check(main, def, $"at the helm, half height {main.orthographicSize:0.00}, snapping {snapping.enabled}", wrong);

            Vector3 still = main.transform.position;
            follow.OnBoatGrounded(new BoatGrounded(null, 1f));
            for (int i = 0; i < 60 && (!follow.FeelApplied || main.transform.position == still); i++) yield return null;
            Assert.IsTrue(follow.FeelApplied, "she struck, and the view shakes");
            for (int i = 0; i < 4; i++)
            {
                Check(main, def, $"shaking, {(Vector2)(main.transform.position - still)} off", wrong);
                yield return null;
            }
            yield return new WaitForSecondsRealtime(2f);

            follow.OnActiveVehicleChanged(new ActiveVehicleChanged("vehicle.test_photo", 16.875f));
            follow.OnControlModeChanged(new ControlModeChanged(ControlMode.Driving));
            follow.TickZoom(300d);
            yield return new WaitForSecondsRealtime(3f);
            Assert.AreEqual(CameraFraming.Vehicle, follow.Framing);
            Check(main, def, $"at the wheel, half height {main.orthographicSize:0.00}, snapping {snapping.enabled}", wrong);

            follow.OnControlModeChanged(new ControlModeChanged(ControlMode.OnFoot));
            follow.TickZoom(400d);
            yield return new WaitForSecondsRealtime(3f);
            foreach (int notches in new[] { 1, -1 })
            {
                float before = main.orthographicSize;
                Assert.IsTrue(follow.NudgePlayerZoom(notches), "the wheel is his on foot");
                yield return new WaitForSecondsRealtime(2f);
                Assert.AreNotEqual(before, main.orthographicSize);
                Check(main, def, $"the wheel turned {notches}, half height {main.orthographicSize:0.00}, snapping {snapping.enabled}", wrong);
            }
            Assert.IsEmpty(wrong, string.Join("; ", wrong));
        }

        void Show(Camera main, Vector2Int size)
        {
            RenderTexture before = _screen;
            _screen = new RenderTexture(size.x, size.y, 24, RenderTextureFormat.ARGB32);
            main.targetTexture = _screen;
            if (before != null) Object.Destroy(before);
            var follow = main.GetComponent<CameraFollow>();
            if (follow != null) follow.ScreenPixelsOverride = size;
        }

        void Check(Camera main, PhotoCameraDef def, string when, List<string> wrong)
        {
            Vector2 middle = (Vector2)main.transform.position + Aim;
            var size = new Vector2(def.FrameWidthMetres, def.FrameHeightMetres);
            var frame = new Rect(middle - size * 0.5f, size);

            float aimed = Alike(PhotoThumbnailCapture.Take(def, frame), OwnView(main, def, frame));
            var feet = new Rect((Vector2)main.transform.position - size * 0.5f, size);
            float elsewhere = Alike(OwnView(main, def, feet), OwnView(main, def, frame));
            Debug.Log($"[aimed frame] {when}: {aimed:P1} of the picture is the aimed frame; the main camera's own middle would be {elsewhere:P1}");
            Assert.Less(elsewhere, 0.85f, "the two places look different, or this proves nothing");
            if (aimed < 0.97f) wrong.Add($"{when}: only {aimed:P1} of the picture is the frame he aimed at");
        }

        /// <summary>The frame by a camera set up by hand, kept the way a picture is.</summary>
        string OwnView(Camera main, PhotoCameraDef def, Rect frame)
        {
            var go = new GameObject("OwnView");
            _made.Add(go);
            var cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.orthographic = true;
            cam.orthographicSize = frame.height * 0.5f;
            cam.aspect = frame.width / frame.height;
            cam.nearClipPlane = main.nearClipPlane;
            cam.farClipPlane = main.farClipPlane;
            cam.cullingMask = main.cullingMask;
            cam.clearFlags = main.clearFlags;
            cam.backgroundColor = main.backgroundColor;
            cam.allowHDR = main.allowHDR;
            cam.allowMSAA = main.allowMSAA;
            cam.transform.position = new Vector3(frame.center.x, frame.center.y, main.transform.position.z);

            int w = Mathf.RoundToInt(frame.width * FigurePixelGrid.ArtPixelsPerMetre);
            int h = Mathf.RoundToInt(frame.height * FigurePixelGrid.ArtPixelsPerMetre);
            RenderTexture target = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32), previous = RenderTexture.active;
            cam.targetTexture = target;
            cam.Render();
            RenderTexture.active = target;
            var read = new Texture2D(w, h, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            read.Apply();
            var small = new Color32[def.ThumbnailWidthPx * def.ThumbnailHeightPx];
            PhotoThumbnail.PointSample(read.GetPixels32(), w, h, small, def.ThumbnailWidthPx, def.ThumbnailHeightPx);
            RenderTexture.active = previous;
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(read);
            Object.Destroy(go);
            return PhotoThumbnail.Encode(small, def.ThumbnailWidthPx, def.ThumbnailHeightPx);
        }

        static float Alike(string one, string other)
        {
            Color32[] a = PhotoThumbnail.Decode(one, out _, out _), b = PhotoThumbnail.Decode(other, out _, out _);
            Assert.IsNotNull(a);
            Assert.AreEqual(a.Length, b.Length);
            int same = 0;
            for (int i = 0; i < a.Length; i++)
                if (Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b) <= 24) same++;
            return same / (float)a.Length;
        }
    }
}