#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Reflection;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.Tests.Support;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    public class PlaytestEdgePlates
    {
        const int W = 800, H = 450;
        WharfNightStage stage;
        ISaveService previous;
        Camera cam, overlay;
        RenderTexture target;
        DevBoatPicker picker;
        ControlSwitcher controls;
        CameraFollow follow;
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
            if (SceneManager.GetSceneByName("NineMileCreek").isLoaded)
                yield return SceneSettle.Unload(SceneManager.GetSceneByName("NineMileCreek"));
            yield return stage.TearDown();
            GameServices.Save = previous;
            ShellFlow.Reset();
            InteractionGate.Reset();
        }

        static BoatHullDef Hull(string name) =>
            AssetDatabase.LoadAssetAtPath<BoatHullDef>("Assets/_Project/Data/Boats/" + name + ".asset");

        void Act(string method) => typeof(ControlSwitcher).GetMethod(method,
            BindingFlags.NonPublic | BindingFlags.Instance).Invoke(controls, null);

        void Pose(Vector2 at, float heading)
        {
            picker.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 0, -heading));
            Physics2D.SyncTransforms();
        }

        [UnityTest, Explicit("Game camera at the playtest resolution. Set HH_EDGES to an output directory.")]
        [Timeout(1800000)]
        public IEnumerator InspectPlayerBerths()
        {
            WharfNightStage.RequireAGraphicsDevice();
            dir = System.Environment.GetEnvironmentVariable("HH_EDGES");
            Assert.IsNotEmpty(dir);
            previous = GameServices.Save;
            GameServices.Save = new Ready();
            stage = new WharfNightStage("StPeters", "edges");
            yield return stage.Load();
            ShellFlow.ContinueGame();
            ShellFlow.Reset();
            InteractionGate.Reset();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>()) opening.enabled = false;
            GameServices.CurrentRegionId = "region.st_peters";
            GameServices.Clock.IsPaused = GameServices.Clock.IsHeld = false;
            GameServices.Clock.TimeScale = 0;
            GameServices.Clock.SeekTo(GameServices.Config.SecondsPerDay * 13.0 / 24);
            Time.captureFramerate = 12;
            HudScreen.Override(new Vector2Int(W, H));
            picker = Object.FindAnyObjectByType<DevBoatPicker>(FindObjectsInactive.Include);
            controls = Object.FindAnyObjectByType<ControlSwitcher>();
            picker.gameObject.SetActive(true);
            picker.GetComponent<BoatController>().BerthRegionId = GameServices.CurrentRegionId;
            picker.GetComponent<Rigidbody2D>().simulated = false;
            follow = Object.FindAnyObjectByType<CameraFollow>();
            follow.ScreenPixelsOverride = new Vector2Int(W, H);
            follow.Smooth = 1000;
            cam = follow.GetComponent<Camera>();
            target = new RenderTexture(W, H, 24, RenderTextureFormat.ARGBHalf);
            target.Create();
            cam.targetTexture = target;
            // An overlay must never enter the water/reflection pass. Draw it after the world.
            overlay = new GameObject("EdgeOverlay").AddComponent<Camera>();
            overlay.enabled = false;
            overlay.transform.position = new Vector3(100000, 100000, -10);
            overlay.orthographic = true;
            overlay.clearFlags = CameraClearFlags.SolidColor;
            overlay.targetTexture = target;
            var player = GameServices.PlayerTransform;
            yield return null;
            var pier = StPetersWharf.ExtensionFootprint();
            player.position = new Vector2(StPetersBuilder.DoryMooredX, pier.yMax - StPetersLandingLayout.StandingInset);
            follow.Target = player;
            Pose(StPetersBuilder.DoryMooredPos, StPetersBuilder.DoryMooredHeadingDegrees);
            foreach (string name in new[] { "Dory", "Punt" })
            {
                var hull = Hull(name);
                Assert.IsTrue(picker.GetComponent<BoatController>().Berths.FitAtMark(picker.transform, hull, true, GameServices.CurrentRegionId));
                picker.GetComponent<BoatController>().SetHull(hull);
                BoatHullSkinner.ApplyHull(picker.gameObject, picker.GetComponent<SpriteRenderer>(), hull, picker.GetComponent<BoatController>());
                yield return Shot("StPeters-board-" + name);
                Assert.IsTrue(controls.WithinBoardReach(), name);
            }
            Act("BoardDeck");
            Act("TakeHelm");
            var start = (Vector2)StPetersBuilder.DoryMooredPos;
            Pose(start + Vector2.right * 10, StPetersBuilder.DoryMooredHeadingDegrees);
            picker.Show(Hull("Dory"));
            yield return Shot("helm-Dory", 14);
            picker.Show(Hull("DoryOutboard"));
            yield return Shot("helm-outboard");
            picker.Show(Hull("Punt"));
            yield return Shot("helm-Punt");
            var toast = Object.FindAnyObjectByType<DevToast>();
            Assert.NotNull(toast);
            var labels = toast.GetComponentsInChildren<Text>(true);
            bool NameVisible() => System.Array.Exists(labels, t => t.enabled && t.text.StartsWith("Now piloting:"));
            for (int i = 0; i < 360 && NameVisible(); i++) yield return null;
            Assert.IsFalse(NameVisible());
            yield return Shot("name-expired");
            Assert.IsFalse(HelmFootprint.Current.IsNone, "Punt tiller should be up");
            // The same game zoom, bow north.
            Pose(start + Vector2.right * 10, 0);
            yield return Shot("helm-Punt-north", 12);
            if (System.Environment.GetEnvironmentVariable("HH_EDGES_SMALL") == "1")
            {
                Pose(start, StPetersBuilder.DoryMooredHeadingDegrees);
                picker.Show(Hull("Dory"));
                picker.Show(Hull("Tanker"));
                yield return Shot("StPeters-head-Tanker", 12);
                yield break;
            }
            yield return Large("StPeters-working", StPetersWharf.LandingBerth().position, StPetersBuilder.DoryMooredHeadingDegrees);
            yield return Large("StPeters-head", start, StPetersBuilder.DoryMooredHeadingDegrees);
            yield return Large("StPeters-ladder", StPetersBuilder.DockZonePos, StPetersBuilder.DoryMooredHeadingDegrees);
            yield return SceneSettle.Load("NineMileCreek", LoadSceneMode.Additive);
            foreach (var root in SceneManager.GetSceneByName("StPeters").GetRootGameObjects())
                if (!cam.transform.IsChildOf(root.transform) && !picker.transform.IsChildOf(root.transform)
                    && !player.IsChildOf(root.transform) && root != overlay.gameObject && root.GetComponentInChildren<Canvas>() == null
                    && root.GetComponentInChildren<HiddenHarbours.Environment.GameClock>() == null)
                    root.SetActive(false);
            GameServices.CurrentRegionId = "region.nine_mile_creek";
            picker.GetComponent<BoatController>().BerthRegionId = GameServices.CurrentRegionId;
            var centres = NineMileCreekWharfWaterSide.WallCentres();
            for (int i = 0; i < centres.Length; i++)
                yield return Large("NineMileCreek-" + i, new Vector2(centres[i], NineMileCreekGroundPlan.ArrivalPos.y),
                    NineMileCreekGroundPlan.BerthHeadingDegrees);
        }

        IEnumerator Large(string region, Vector2 at, float heading)
        {
            foreach (var name in new[] { "SternTrawler", "SternTrawlerMk2", "CoastalPacket", "Tanker" })
            {
                var hull = Hull(name);
                // Also survey the earlier fixed-centre fit at occupied marks. Give the
                // camera the same hull framing as the original picker.
                Pose(at, heading);
                var boat = picker.GetComponent<BoatController>();
                boat.SetHull(hull);
                BoatHullSkinner.ApplyHull(picker.gameObject, picker.GetComponent<SpriteRenderer>(), hull, boat);
                EventBus.Publish(new ActiveBoatChanged(hull.Id, hull.CameraWorldHeightMeters, hull.LengthMeters));
                yield return Shot("fixed-" + region + "-" + name, 10);

                // Try the swap from a legal position, just off the working boats.
                bool working = region == "StPeters-working" || region.StartsWith("NineMileCreek-") && region != "NineMileCreek-0";
                Pose(working ? new Vector2(at.x, region == "StPeters-working" ? -5 : 78.5f) : at, heading);
                picker.Show(Hull("Dory"));
                picker.Show(hull);
                if (name == "Tanker") yield return Shot(region + "-" + name, 10);
                Assert.AreEqual("boat.dory", boat.Hull.Id, name + " at " + region);
            }
        }

        IEnumerator Shot(string name, int frames = 5)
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
            Debug.Log($"[edges] {name} {picker.transform.position} {cam.transform.position} {cam.orthographicSize}");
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
