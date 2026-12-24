using System.Collections;
using System.Collections.Generic;
using System.IO;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    public class VehicleDashPlayTests
    {
        WharfNightStage _stage;
        readonly string _output = System.Environment.GetEnvironmentVariable("HH_DASH_OUTPUT");

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            HudScreen.Reset();
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
        }

        [UnityTest]
        public IEnumerator RideStoreRow()
        {
            _stage = new WharfNightStage("StPeters", "VehicleDash");
            yield return _stage.Load();
            Time.timeScale = 1f;
            if (ShellFlow.WorldInputBlocked) ShellFlow.Reset();
            HiddenHarbours.UI.TitleScreen.CloseIfOpen();
            InteractionGate.Reset();
            yield return null;
            var driver = Object.FindFirstObjectByType<ControlSwitcher>();
            Assert.IsNotNull(driver);
            foreach (var machine in StPetersMachines.Row)
            {
                var door = GameObject.Find(machine.Name).GetComponent<VehicleDoor>();
                Assert.IsTrue(driver.TryEnterDriving(door));
                for (int i = 0; i < 25; i++) yield return null;
                Assert.AreEqual(ControlMode.Driving, driver.Mode);
                if (!string.IsNullOrEmpty(_output) && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                {
                    foreach (int hour in new[] { 12, 22 })
                    {
                        yield return _stage.SetNight(hour);
                        yield return Capture(machine.Name + "-" + hour, 1280, 720);
                    }
                }
                Assert.IsTrue(driver.LeaveDriving());
                yield return null;
            }
        }

        // Route the overlay through the game camera only for the exposure.
        IEnumerator Capture(string name, int width, int height)
        {
            Directory.CreateDirectory(_output);
            var camera = Camera.main;
            var old = camera.targetTexture;
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var overlays = new List<(Canvas canvas, Camera camera, float distance)>();
            HudScreen.Override(new Vector2Int(width, height));
            camera.targetTexture = target;
            try
            {
                yield return null;
                foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                {
                    if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                    overlays.Add((canvas, canvas.worldCamera, canvas.planeDistance));
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                    canvas.planeDistance = 1f;
                }
                Canvas.ForceUpdateCanvases();
                for (int i = 0; i < 5; i++) yield return null;
                var active = RenderTexture.active;
                var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                try
                {
                    RenderTexture.active = target;
                    image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    File.WriteAllBytes(Path.Combine(_output, name + ".png"), image.EncodeToPNG());
                }
                finally
                {
                    RenderTexture.active = active;
                    Object.Destroy(image);
                }
            }
            finally
            {
                foreach (var entry in overlays)
                {
                    if (!entry.canvas) continue;
                    entry.canvas.worldCamera = entry.camera;
                    entry.canvas.planeDistance = entry.distance;
                    entry.canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                }
                camera.targetTexture = old;
                RenderTexture.ReleaseTemporary(target);
                HudScreen.Reset();
            }
        }
    }
}
