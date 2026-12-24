using System.Collections;
using System.Collections.Generic;
using System.IO;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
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
        readonly string _pauseOutput = System.Environment.GetEnvironmentVariable("HH_DASH_PAUSE_OUTPUT");

        Keyboard _keyboard;
        InputSettings _original, _temporary;
        VehicleDashHost _host;
        readonly List<VehicleDashHost> _previous = new List<VehicleDashHost>();
        bool CaptureEnabled => !string.IsNullOrEmpty(_output) &&
            SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureFramerate = 0;
            PauseMenu.CloseIfOpen();
            if (_keyboard != null) InputSystem.RemoveDevice(_keyboard);
            if (_original != null) InputSystem.settings = _original;
            if (_temporary != null) Object.Destroy(_temporary);
            if (_host != null) Object.Destroy(_host.gameObject);
            foreach (var previous in _previous) if (previous) previous.enabled = true;
            _previous.Clear();
            HudScreen.Reset();
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
        }

        static IEnumerator Frames(int count)
        {
            while (count-- > 0) yield return null;
        }

        IEnumerator Keys(int frames, params Key[] held)
        {
            _keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(held));
            yield return Frames(frames);
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator RideStoreRow()
        {
            _stage = new WharfNightStage("StPeters", "VehicleDash");
            yield return _stage.Load();
            Time.timeScale = 1f;
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None))
                opening.enabled = false;
            GameServices.OpeningCinematicRunning = false;
            ShellFlow.Reset();
            TitleScreen.CloseIfOpen();
            InteractionGate.Reset();
            GameServices.Clock.IsPaused = GameServices.Clock.IsHeld = false;
            GameServices.Clock.TimeScale = 0;
            _original = InputSystem.settings;
            _temporary = Object.Instantiate(_original);
            _temporary.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            _temporary.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = _temporary;
            _keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.EnableDevice(_keyboard);
            var hosts = Object.FindObjectsByType<VehicleDashHost>(FindObjectsSortMode.None);
            Assert.AreEqual(1, hosts.Length, "Exactly one vehicle dash must bootstrap itself");
            Assert.IsTrue(hosts[0].isActiveAndEnabled);
            // Earlier tests can clear the vehicle signal. Always subscribe afresh.
            _previous.Add(hosts[0]);
            hosts[0].enabled = false;
            _host = new GameObject("Store instruments").AddComponent<VehicleDashHost>();
            var driver = Object.FindFirstObjectByType<ControlSwitcher>();
            Assert.IsNotNull(driver);
            Time.captureFramerate = 50;
            HudScreen.Override(new Vector2Int(1280, 720));
            foreach (var machine in StPetersMachines.Row)
            {
                yield return At(12 * 60);
                var door = GameObject.Find(machine.Name).GetComponent<VehicleDoor>();
                var player = GameServices.PlayerTransform;
                player.position = door.DoorWorldPosition;
                var body = player.GetComponent<Rigidbody2D>();
                if (body != null) { body.position = door.DoorWorldPosition; body.linearVelocity = Vector2.zero; }
                Physics2D.SyncTransforms();
                yield return Keys(3);
                yield return Keys(3, Key.E);
                yield return Keys(10);
                Assert.AreEqual(ControlMode.Driving, driver.Mode, machine.Name);
                Assert.IsNotNull(door.Reading.Dash, machine.Name);
                Assert.AreEqual(door.Reading.Dash.Size.x * HelmBandLayout.K(HudScreen.Height),
                    HelmFootprint.Current.Rect.width, machine.Name);
                Assert.IsNotNull(_host.GetComponentInChildren<RawImage>());
                if (CaptureEnabled) yield return Pictures(door, machine.Name);
                yield return At(12 * 60);
                yield return Keys(25, Key.W);
                if (CaptureEnabled && machine.Name == StPetersMachines.QuadName)
                    yield return Capture("quad-moving", 1280, 720);
                Assert.Greater(door.Reading.SpeedMetersPerSecond, 0, machine.Name);
                yield return Keys(22, Key.A);
                Assert.AreEqual(1, door.Reading.Steer, machine.Name);
                yield return Keys(38, Key.D);
                Assert.AreEqual(-1, door.Reading.Steer, machine.Name);
                if (machine.Name == StPetersMachines.QuadName)
                {
                    yield return Keys(35, Key.Space);
                    yield return At(22 * 60);
                    Assert.IsTrue(door.Reading.Brake && door.Reading.HeadlampsLit);
                    yield return PausePicture("quad-night-before-pause");
                    yield return Keys(3, Key.Escape);
                    Assert.IsTrue(PauseMenu.IsOpen);
                    Assert.IsFalse(door.RunningLights);
                    yield return Keys(3);
                    yield return Keys(3, Key.Escape);
                    Assert.IsFalse(PauseMenu.IsOpen);
                    Assert.AreSame(door, driver.DrivenSeat);
                    Assert.IsFalse(door.Reading.Brake);
                }
                yield return Keys(35, Key.Space);
                Assert.IsTrue(door.Reading.Brake);
                if (machine.Name == StPetersMachines.QuadName)
                {
                    Assert.IsTrue(door.Reading.HeadlampsLit);
                    yield return PausePicture("quad-night-after-pause");
                    yield return At(12 * 60);
                }
                yield return Keys(15, Key.S);
                Assert.Less(door.Reading.SpeedMetersPerSecond, 0, machine.Name);
                yield return Keys(35, Key.Space);
                yield return Keys(3, Key.E);
                yield return Keys(3);
                Assert.AreEqual(ControlMode.OnFoot, driver.Mode, machine.Name);
                driver.DriveInput(1, 0, false);
                Assert.IsTrue(door.GetComponent<VehicleController>().Brake);
                Assert.IsFalse(door.RunningLights);
                Assert.IsFalse(door.Reading.Brake || door.Reading.HeadlampsLit);
                Assert.IsTrue(HelmFootprint.Current.IsNone);
                Assert.IsNull(_host.GetComponentInChildren<RawImage>());
                if (CaptureEnabled && machine.Name == StPetersMachines.QuadName)
                    yield return Capture("quad-off", 1280, 720);
            }
        }

        IEnumerator PausePicture(string name)
        {
            if (!string.IsNullOrEmpty(_pauseOutput) && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                yield return Capture(name, 1280, 720, output: _pauseOutput);
        }

        static IEnumerator At(int minute)
        {
            GameServices.Clock.SeekTo((1d + minute / 1440d) * GameServices.Config.SecondsPerDay);
            // Allow two slow tint refreshes plus three settled frames at 50 Hz.
            yield return Frames(16);
        }

        IEnumerator Pictures(VehicleDoor door, string name)
        {
            var parked = door.GetComponent<ParkedVehicle>();
            if (name == StPetersMachines.QuadName)
            {
                yield return Benchmark(parked, false);
                yield return Benchmark(parked, true);
            }
            int day = 12 * 60, dark = 22 * 60;
            while (dark > day + 1)
            {
                int mid = (day + dark) / 2;
                yield return At(mid);
                if (door.Reading.HeadlampsLit) dark = mid;
                else day = mid;
            }
            yield return At(day);
            Assert.IsFalse(door.Reading.HeadlampsLit);
            yield return At(dark);
            Assert.IsTrue(door.Reading.HeadlampsLit);
            long bytes = 0;
            var sheets = new HashSet<Texture2D>();
            foreach (var layer in door.Reading.Dash.Stack)
            {
                if (layer.Piece.Body) sheets.Add(layer.Piece.Body);
                foreach (var part in layer.Piece.Parts) sheets.Add(part.Strip.Sheet);
            }
            foreach (var sheet in sheets) bytes += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(sheet);
            Debug.Log($"DashMemory {name} {sheets.Count} sheets {bytes} bytes");
            int i = 0;
            foreach (int minute in new[] { 720, 1140, dark, 1320 })
            {
                var paint = parked.Vehicle.PaintSchemes[i++];
                parked.ConfigurePaint(paint);
                yield return At(minute);
                Assert.AreEqual(paint.Id, door.Reading.PaintId);
                string label = $"{name}-{minute / 60:00}{minute % 60:00}-{paint.Id}";
                Debug.Log($"DashCheck {label} panel={HelmPanelLight.IsNight()} head={door.Reading.HeadlampsLit}");
                if (i == 2) yield return Keys(18, Key.A, Key.Space);
                if (i == 3) yield return Keys(18, Key.D);
                if (i == 4 && name != StPetersMachines.EnduroName) yield return Keys(10, Key.S);
                int width = i % 2 == 1 ? 1280 : 1920;
                yield return Capture(label, width, width * 9 / 16);
                yield return Keys(18, Key.Space);
                yield return Keys(18);
                if (i == 1 && name == StPetersMachines.QuadName)
                {
                    yield return Capture("phone-quad-helm-scale", 2532, 1170);
                    yield return Capture("phone-quad-three-pixels", 2532, 1170, true);
                }
                if (i == 3 && name == StPetersMachines.QuadName)
                {
                    int sunset = Mathf.RoundToInt(DaylightHours.Shared.SunsetHour * 60);
                    yield return At(sunset - 1);
                    Assert.IsFalse(HelmPanelLight.IsNight());
                    yield return At(sunset);
                    Assert.IsTrue(HelmPanelLight.IsNight());
                    yield return Capture("quad-panel-" + sunset, 1280, 720);
                }
            }
        }

        IEnumerator Benchmark(ParkedVehicle parked, bool shown)
        {
            var origin = parked.transform.position;
            var rotation = parked.transform.rotation;
            var dash = parked.Vehicle.Dash;
            try
            {
                if (!shown) parked.Vehicle.Dash = null;
                yield return Keys(12, Key.W);
                var samples = new double[100];
                double last = Time.realtimeSinceStartupAsDouble;
                for (int i = 0; i < samples.Length; i++)
                {
                    yield return null;
                    double now = Time.realtimeSinceStartupAsDouble;
                    samples[i] = (now - last) * 1000d;
                    last = now;
                }
                System.Array.Sort(samples);
                Debug.Log($"DashBench shown={shown} median={(samples[49] + samples[50]) / 2:F3} " +
                          $"p95={samples[94]:F3} ms textureBytes={Texture.currentTextureMemory}");
                yield return Keys(100, Key.Space);
                yield return Keys(10);
            }
            finally
            {
                parked.Vehicle.Dash = dash;
                parked.transform.SetPositionAndRotation(origin, rotation);
                Physics2D.SyncTransforms();
            }
            yield return Frames(25);
        }

        // Route the overlay through the game camera only for the exposure.
        IEnumerator Capture(string name, int width, int height, bool enlarged = false, string output = null)
        {
            output ??= _output;
            Directory.CreateDirectory(output);
            var camera = Camera.main;
            var old = camera.targetTexture;
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var overlays = new List<(Canvas canvas, Camera camera, float distance, int layer)>();
            HudScreen.Override(new Vector2Int(width, height));
            camera.targetTexture = target;
            try
            {
                yield return null;
                foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                {
                    if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                    overlays.Add((canvas, canvas.worldCamera, canvas.planeDistance, canvas.sortingLayerID));
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                    canvas.planeDistance = 1f;
                    // A real overlay sits above the scene grade and all scenery.
                    canvas.sortingLayerName = "Reading";
                }
                // Preview the proposed crop in this exposure only.
                if (enlarged)
                {
                    var card = (RectTransform)_host.GetComponentInChildren<RawImage>().transform.parent;
                    card.localScale = new Vector3(3, 3, 1);
                    card.anchoredPosition = new Vector2((width - 1800) / 2, -120);
                    HelmFootprint.Publish(HelmFootprintArea.OfCard(new Rect((width - 1800) / 2, 0, 1800, 312)));
                }
                Canvas.ForceUpdateCanvases();
                for (int i = 0; i < 5; i++) yield return null;
                var active = RenderTexture.active;
                var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                try
                {
                    RenderTexture.active = target;
                    image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    File.WriteAllBytes(Path.Combine(output, name + ".png"), image.EncodeToPNG());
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
                    entry.canvas.sortingLayerID = entry.layer;
                    entry.canvas.worldCamera = entry.camera;
                    entry.canvas.planeDistance = entry.distance;
                    entry.canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                }
                camera.targetTexture = old;
                RenderTexture.ReleaseTemporary(target);
                HudScreen.Override(new Vector2Int(1280, 720));
            }
        }
    }
}
