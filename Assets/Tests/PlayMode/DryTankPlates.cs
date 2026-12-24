#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Reflection;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// Opt-in pictures of a tank running dry, from the game's own camera with its own screen over it: the
    /// outboard dory off St Peters at full throttle, with fuel, at the low mark, as she goes dry, once she
    /// has settled, and filled again. Set <c>HH_DRY_TANK_PICS</c> to a folder. The readback is
    /// <see cref="PlaytestEdgePlates"/>'.
    /// </summary>
    public class DryTankPlates
    {
        const int W = 1280, H = 720;
        const float RunMetres = 160f, RunDepth = 3f;
        WharfNightStage stage;
        ISaveService previous;
        Camera cam, overlay;
        RenderTexture target;
        BoatController boat;
        string dir;

        sealed class Ready : ISaveService
        {
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => key == ArrivalOpening.ArrivedFlagKey;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (stage == null) yield break;
            Time.captureFramerate = 0;
            HudScreen.Reset();
            if (overlay != null) Object.Destroy(overlay.gameObject);
            if (cam != null) cam.targetTexture = null;
            if (target != null) { target.Release(); Object.Destroy(target); }
            yield return stage.TearDown();
            GameServices.Save = previous;
            ShellFlow.Reset();
            InteractionGate.Reset();
        }

        string Toast()
        {
            foreach (var t in Object.FindAnyObjectByType<DevToast>().GetComponentsInChildren<Text>(true))
                if (t.enabled) return t.text;
            return "";
        }

        /// <summary>The nearest straight run north, to the mooring, with water under all of it.</summary>
        static Vector2 OpenRun(Vector2 near)
        {
            Vector2 best = default;
            float bestDistance = float.MaxValue;
            double now = GameServices.Clock.TotalSeconds;
            for (float x = -330f; x <= 330f; x += 10f)
                for (float y = -220f; y <= 220f - RunMetres; y += 10f)
                {
                    float d = Vector2.Distance(near, new Vector2(x, y));
                    if (d >= bestDistance) continue;
                    bool open = true;
                    for (float along = -10f; open && along <= RunMetres; along += 5f)
                        for (float side = -10f; open && side <= 10f; side += 10f)
                            open = BoatCrossing.DepthAt(GameServices.TidalTerrain, GameServices.Environment, now,
                                new Vector2(x + side, y + along)) >= RunDepth;
                    if (open) { best = new Vector2(x, y); bestDistance = d; }
                }
            Assert.Less(bestDistance, float.MaxValue, "no open run found off St Peters");
            return best;
        }

        IEnumerator Under(float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until) { boat.SetControl(1f, 0f); yield return null; }
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator TheOutboardDory_RunsDryOffStPeters()
        {
            dir = System.Environment.GetEnvironmentVariable("HH_DRY_TANK_PICS");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("Set HH_DRY_TANK_PICS to a folder.");
            WharfNightStage.RequireAGraphicsDevice();
            Directory.CreateDirectory(dir);
            previous = GameServices.Save;
            GameServices.Save = new Ready();
            stage = new WharfNightStage("StPeters", "dry-tank");
            yield return stage.Load();
            ShellFlow.ContinueGame();
            ShellFlow.Reset();
            InteractionGate.Reset();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>()) opening.enabled = false;
            GameServices.CurrentRegionId = "region.st_peters";
            GameServices.Clock.IsPaused = GameServices.Clock.IsHeld = false;
            GameServices.Clock.TimeScale = 1;
            GameServices.Clock.SeekTo(GameServices.Config.SecondsPerDay * 13.0 / 24);
            Time.captureFramerate = 30;
            HudScreen.Override(new Vector2Int(W, H));
            var picker = Object.FindAnyObjectByType<DevBoatPicker>(FindObjectsInactive.Include);
            var controls = Object.FindAnyObjectByType<ControlSwitcher>();
            picker.gameObject.SetActive(true);
            boat = picker.GetComponent<BoatController>();
            boat.BerthRegionId = GameServices.CurrentRegionId;
            var follow = Object.FindAnyObjectByType<CameraFollow>();
            follow.ScreenPixelsOverride = new Vector2Int(W, H);
            cam = follow.GetComponent<Camera>();
            target = new RenderTexture(W, H, 24, RenderTextureFormat.ARGBHalf);
            target.Create();
            cam.targetTexture = target;
            overlay = new GameObject("DryTankOverlay").AddComponent<Camera>();
            overlay.enabled = false;
            overlay.transform.position = new Vector3(100000, 100000, -10);
            overlay.orthographic = true;
            overlay.clearFlags = CameraClearFlags.SolidColor;
            overlay.targetTexture = target;
            var pier = StPetersWharf.ExtensionFootprint();
            GameServices.PlayerTransform.position =
                new Vector2(StPetersBuilder.DoryMooredX, pier.yMax - StPetersLandingLayout.StandingInset);
            boat.transform.SetPositionAndRotation(StPetersBuilder.DoryMooredPos,
                Quaternion.Euler(0, 0, -StPetersBuilder.DoryMooredHeadingDegrees));
            Physics2D.SyncTransforms();
            yield return null;
            foreach (string step in new[] { "BoardDeck", "TakeHelm" })
                typeof(ControlSwitcher).GetMethod(step, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(controls, null);
            boat.transform.SetPositionAndRotation(OpenRun(StPetersBuilder.DoryMooredPos), Quaternion.identity);
            Physics2D.SyncTransforms();
            picker.Show(AssetDatabase.LoadAssetAtPath<BoatHullDef>("Assets/_Project/Data/Boats/DoryOutboard.asset"));
            var input = boat.GetComponent<DevBoatInput>();
            if (input != null) input.enabled = false;      // the throttle is held by this test
            Assert.IsTrue(boat.enabled, "at the helm");
            var tank = boat.GetComponent<BoatFuelTank>();
            tank.SetLitres(tank.CapacityLitres);

            yield return Under(14f);
            yield return Shot("1-full-ahead-with-fuel");
            tank.SetLitres(tank.CapacityLitres * GameServices.Fuel.LowFuelFraction + 0.001f);
            yield return Under(1.2f);
            yield return Shot("2-low-tank-warning");
            yield return Under(4f);                         // the low word has its time on screen
            tank.SetLitres(0.006f);
            yield return Under(2.2f);
            yield return Shot("3-just-gone-dry");
            yield return Under(10f);
            yield return Shot("4-dry-ten-seconds-on");
            tank.Deliver(5f);
            yield return Under(12f);
            yield return Shot("5-five-litres-in");
        }
        IEnumerator Shot(string name, int frames = 3)
        {
            for (int i = 0; i < frames; i++) yield return null;
            foreach (var c in Object.FindObjectsByType<Canvas>())
            {
                if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = overlay;
                c.planeDistance = 1;
                var scaler = c.GetComponent<CanvasScaler>();
                if (scaler != null && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
                {
                    var reference = scaler.referenceResolution;
                    float scale = Mathf.Pow(W / reference.x, 1 - scaler.matchWidthOrHeight)
                                * Mathf.Pow(H / reference.y, scaler.matchWidthOrHeight);
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
                    scaler.scaleFactor = scale;
                }
            }
            for (int i = 0; i < 3; i++) yield return null;
            Canvas.ForceUpdateCanvases();
            var pixels = Read(cam);
            overlay.backgroundColor = Color.black;
            var black = Read(overlay);
            overlay.backgroundColor = Color.white;
            var white = Read(overlay);
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            for (int i = 0; i < pixels.Length; i++)
            {
                Color mixed = black[i] + pixels[i] * (white[i] - black[i]);
                pixels[i] = linear ? mixed.gamma : mixed;
            }
            Debug.Log($"[dry-tank] plate {name}: {boat.Velocity.magnitude:0.00} m/s, tank {boat.GetComponent<BoatFuelTank>().Litres:0.00} L, toast \"{Toast()}\"");
            var rgb = new Texture2D(W, H, TextureFormat.RGB24, false);
            rgb.SetPixels(pixels);
            rgb.Apply();
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), rgb.EncodeToPNG());
            Object.Destroy(rgb);
        }

        Color[] Read(Camera source)
        {
            source.Render();
            var old = RenderTexture.active;
            RenderTexture.active = target;
            var read = new Texture2D(W, H, TextureFormat.RGBAFloat, false, true);
            read.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            read.Apply();
            RenderTexture.active = old;
            var pixels = read.GetPixels();
            Object.Destroy(read);
            return pixels;
        }
    }
}
#endif
