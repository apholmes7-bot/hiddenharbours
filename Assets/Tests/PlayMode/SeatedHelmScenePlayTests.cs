using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HiddenHarbours.App;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;
using HiddenHarbours.Player;
using HiddenHarbours.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>The actual St Peters picker, board/helm presses, camera and facet pipeline.</summary>
    public class SeatedHelmScenePlayTests
    {
        // The boarding move's hang guard, in unscaled seconds rather than frames (a fast headless
        // runner turns hundreds of frames inside one move).
        const float BoardingGuardSeconds = 10f;

        WharfNightStage _stage;
        bool _intro;
        readonly HashSet<GameObject> _before = new();
        static string Output => Path.Combine(Directory.GetParent(Application.dataPath).FullName,
            "Evidence~", "rig-facts", "production", "native");

        static GameObject[] PersistentRoots()
        {
            var probe = new GameObject("SeatedHelmRootProbe");
            Object.DontDestroyOnLoad(probe);
            var scene = probe.scene;
            Object.DestroyImmediate(probe);
            return scene.GetRootGameObjects();
        }

        [UnitySetUp] public IEnumerator Snapshot()
        {
            foreach (var root in PersistentRoots()) _before.Add(root);
            yield return null;
        }

        [UnityTearDown] public IEnumerator Restore()
        {
            Time.timeScale = 1f;
            if (_stage != null) yield return _stage.TearDown();
            foreach (var root in PersistentRoots())
                if (root != null && !_before.Contains(root)) Object.DestroyImmediate(root);
            GameServices.Reset(); ShellFlow.Reset(); InteractionGate.Reset();
            GameServices.OpeningCinematicRunning = _intro;
            _stage = null;
            _before.Clear();
        }

        [UnityTest] public IEnumerator GoFast_RealHelm_EightHeadings() => Plate("GoFast");
        [UnityTest] public IEnumerator Bowrider_RealHelm_EightHeadings() => Plate("Bowrider");
        [UnityTest] public IEnumerator ExpressCruiser_RealHelm_EightHeadings() => Plate("ExpressCruiser");
        /// <summary>The jetski is not in the St Peters roster yet, so this case hands her to the scene's own
        /// picker first. Everything after that is the scene's: the boarding press, the helm press, the camera.</summary>
        [UnityTest] public IEnumerator JetSki_RealHelm_EightHeadings_HandedToThePicker() => Plate("JetSki", handToPicker: true);

        [UnityTest] public IEnumerator Dory_RowsFromTheThwart() => Plate("Dory", handToPicker: true);

        /// <summary>The outboard dory's own tiller card off the pier in the real scene, at her tiller, by
        /// the game's own framing.</summary>
        [UnityTest] public IEnumerator DoryOutboard_HerOwnTillerCard_OverTheHarbour()
            => Plate("DoryOutboard", handToPicker: true, helmCard: true);

        IEnumerator Plate(string file, bool handToPicker = false, bool helmCard = false)
        {
            WharfNightStage.RequireAGraphicsDevice();
#if UNITY_EDITOR
            Directory.CreateDirectory(Output);
            _intro = GameServices.OpeningCinematicRunning;
            _stage = new WharfNightStage("StPeters", "SeatedHelmScene");
            yield return _stage.Load();
            ShellFlow.Reset(); InteractionGate.Reset(); GameServices.OpeningCinematicRunning = false;
            yield return _stage.SetNight(12f);
            var picker = Object.FindFirstObjectByType<DevBoatPicker>();
            var sw = Object.FindFirstObjectByType<ControlSwitcher>();
            var player = Object.FindFirstObjectByType<PlayerWalkController>();
            Assert.IsNotNull(picker); Assert.IsNotNull(sw); Assert.IsNotNull(player);
            var hull = AssetDatabase.LoadAssetAtPath<BoatHullDef>("Assets/_Project/Data/Boats/" + file + ".asset");
            if (handToPicker)
            {
                var field = typeof(DevBoatPicker).GetField("_roster",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var roster = new List<BoatHullDef>((BoatHullDef[])field.GetValue(picker));
                if (!roster.Contains(hull)) roster.Add(hull);
                field.SetValue(picker, roster.ToArray());
            }
            // The head only accepts small boats. Start the real picker in open
            // water so an eight-heading sweep can turn clear of the pier.
            var boat = picker.GetComponent<BoatController>();
            var head = boat.Berths.At("region.st_peters", HiddenHarbours.App.Editor.StPetersBuilder.DoryMooredPos);
            Assert.IsNotNull(head);
            boat.transform.position = head.Roads;
            Physics2D.SyncTransforms();
            Assert.IsFalse(boat.Berths.IntersectsDeck(head.RegionId, boat.transform, hull));
            bool found = false;
            for (int i = 0; i < picker.RosterCount; i++)
            {
                if (picker.Current == hull) { found = true; break; }
                picker.Next();
            }
            Assert.IsTrue(found, "Actual scene roster contains " + file);
            yield return null;
            Assert.AreSame(hull, boat.Hull);
            RepairLedger.MarkRepaired(GameServices.Save?.Current, hull.Id);
            // Setup emulates a dry-shod boarding. Since 2026-11-13 a hull this tall is
            // climbed from the WATER only at her ladder (BoardingRuleMath); this test is about the helm,
            // not that rule (BoardingRuleTests owns it), so the teleport is pinned as the dockside
            // boarding it stands for instead of inheriting whatever water band the last tick read.
            sw.ConfigureInTheWater(() => false);
            player.transform.position = boat.transform.position + boat.transform.right;
            bool boarded = sw.BeginInteract();
            if (!boarded)
            {
                // Only setup positions the on-foot player; the real dispatcher still decides boarding.
                for (int side = -1; side <= 1 && !boarded; side += 2)
                    for (float y = -3; y <= 3 && !boarded; y += .5f)
                    {
                        player.transform.position = boat.transform.position + boat.transform.right * side + boat.transform.up * y;
                        if (sw.WithinBoardReach() && sw.BoardableNow()) boarded = sw.BeginInteract();
                    }
            }
            Assert.IsTrue(boarded, "The scene's boarding press must succeed");
            for (float t = 0f; t < BoardingGuardSeconds && sw.IsBoardingMove; t += Time.unscaledDeltaTime) yield return null;
            Assert.AreEqual(ControlMode.OnDeck, sw.Mode);
            player.transform.position = sw.HelmWorldPosition;
            Assert.IsTrue(sw.TakesTheHelmOnThisPress(), "The real helm press is offered");
            Assert.IsTrue(sw.BeginInteract());
            Assert.AreEqual(ControlMode.Aboard, sw.Mode);
            yield return null;
            if (helmCard) { yield return ShootTheCard(boat, file); yield break; }
            var rider = player.GetComponent<DeckRiderVisual>();
            var presenter = player.GetComponent<DeckRiderMeshPresenter>();
            Assert.IsNotNull(rider); Assert.IsNotNull(presenter);
            var input = boat.GetComponent<DevBoatInput>(); if (input != null) input.enabled = false;
            boat.Stop();
            // The dory rows through the sweep, so her controller stays on. She is
            // already in open water, clear of the pier, where the picker put her.
            bool rowing = file == "Dory";
            if (!rowing) boat.enabled = false;
            for (int i = 0; i < 4; i++) yield return null;
            yield return _stage.FrameOn(player.transform.position);
            var follow = _stage.Camera.GetComponent<CameraFollow>();
            if (follow != null) follow.enabled = false;
            var presence = boat.GetComponent<IHullPresence>();
            Assert.IsNotNull(presence);
            if (rowing) Time.timeScale = 1f;
            var csv = new StringBuilder("hull,heading,state,origin_x,origin_y,origin_z,mesh_drawn\n");
            for (int heading = 0; heading < 8; heading++)
            {
                boat.transform.rotation = Quaternion.Euler(0,0,-heading*45f);
                for (int i = 0; i < 6; i++)
                {
                    if (rowing) boat.SetOarInput(1f, 1f, false);
                    yield return null;
                }
                if (rowing)
                {
                    Assert.IsTrue(presenter.Rowing, presenter.NotDrawingReason);
                    Assert.AreEqual("row_oars", presenter.DrawnStateKey);
                }
                else
                {
                    Assert.AreEqual(hull.Visual.SeatedHelmState, presenter.DrawnStateKey, presenter.NotDrawingReason);
                    Assert.Less(Vector3.Distance(hull.Visual.SeatedHelmFloorOrigin, rider.DeckStandRigLocal), .0001f);
                }
                Assert.IsTrue(presenter.DrawsInsteadOfSprite, presenter.NotDrawingReason);
                var p = rider.DeckStandRigLocal;
                csv.Append(hull.Id).Append(',').Append(heading*45).Append(',').Append(presenter.DrawnStateKey)
                    .Append(',').Append(p.x.ToString("R",System.Globalization.CultureInfo.InvariantCulture))
                    .Append(',').Append(p.y.ToString("R",System.Globalization.CultureInfo.InvariantCulture))
                    .Append(',').Append(p.z.ToString("R",System.Globalization.CultureInfo.InvariantCulture)).Append(",true\n");
                // The seated sprite moves relative to the root with heading and
                // waterline. Centre each view on the hull that actually draws it.
                var cam = _stage.Camera;
                Rect picture = HelmHullView.Outline(presence);
                cam.orthographicSize = Mathf.Max(2.8f, Mathf.Max(picture.height, picture.width / cam.aspect) * .65f);
                cam.transform.position = new Vector3(picture.center.x, picture.center.y, cam.transform.position.z);
                for (int i = 0; i < 3; i++) yield return null;
                if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-helmProfile") >= 0 && heading != 2)
                    continue;
                var bytes = _stage.Capture();
                var texture = new Texture2D(_stage.Width,_stage.Height,TextureFormat.RGBA32,false);
                texture.LoadRawTextureData(bytes); texture.Apply();
                File.WriteAllBytes(Path.Combine(Output,file+"-"+heading+".png"),texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
            }
            File.WriteAllText(Path.Combine(Output,file+"-headings.csv"),csv.ToString());
            // Leaving the helm selects the ordinary deck route again.
            Assert.IsTrue(sw.BeginInteract());
            Assert.AreEqual(ControlMode.OnDeck,sw.Mode);
            Assert.IsNull(rider.SeatedHelmStateKey);
#else
            Assert.Ignore("Requires the actual editor-authored St Peters scene.");
            yield break;
#endif
        }

#if UNITY_EDITOR
        // What the card's images hold, laid on the scene's frame where they stand: an overlay canvas is in no
        // camera's picture, and one drawn through a camera is mirrored by the water.
        IEnumerator ShootTheCard(BoatController boat, string file)
        {
            const int height = 720;
            var input = boat.GetComponent<DevBoatInput>(); if (input != null) input.enabled = false;
            var helm = boat.GetComponent<HelmControlRelay>();
            Camera.main.aspect = 16f / 9f;
            boat.transform.SetPositionAndRotation(HiddenHarbours.App.Editor.StPetersBuilder.DoryMooredPos + new Vector3(6f, 2f, 0f),
                                                  Quaternion.Euler(0f, 0f, -55f));
            Physics2D.SyncTransforms();
            helm.DragDrive(.5f); helm.EndDrag();
            helm.DragSteer(.25f);
            for (int i = 0; i < 20; i++) yield return null;
            Rect her = HelmHullView.Outline(boat.GetComponent<IHullPresence>());
            yield return _stage.FrameOn(her.center, height);
            int w = _stage.Width, h = _stage.Height;
            HudScreen.Override(new Vector2Int(w, h));
            for (int i = 0; i < 4; i++) yield return null;
            HelmTillerCard card = HelmOverlayHost.Instance.TillerCard;
            for (int i = 0; i < 600 && !card.Up; i++) yield return null;       // her dash is loaded behind the scenes
            Rect stands = card.Rect;
            bool up = card.Up, lamps = card.RunLampsLit;
            int steps = card.StepsLit;
            byte[] world = _stage.Capture();
            HudScreen.Reset();
            Assert.IsTrue(up, "her own card is up");
            Assert.IsTrue(lamps, "her motor runs");
            Assert.AreEqual(4, steps, "half ahead");

            var frame = new Texture2D(w, h, TextureFormat.RGBA32, false);
            frame.LoadRawTextureData(world); frame.Apply();
            var rt = _stage.Track(new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB));
            RenderTexture was = RenderTexture.active;
            RenderTexture.active = rt;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0f, w, h, 0f);
            Graphics.DrawTexture(new Rect(0f, 0f, w, h), frame);
            Transform root = null;
            foreach (Transform t in HelmOverlayHost.Instance.GetComponentsInChildren<Transform>(true)) if (t.name == "TillerCard") root = t;
            foreach (RawImage image in root.GetComponentsInChildren<RawImage>())
            {
                if (!image.enabled) continue;
                Vector2 at = image.rectTransform.anchoredPosition, size = image.rectTransform.sizeDelta;
                float k = root.localScale.x;
                Graphics.DrawTexture(new Rect(stands.x + at.x * k, h - stands.yMax - at.y * k, size.x * k, size.y * k),
                                     image.texture, image.uvRect, 0, 0, 0, 0);
            }
            GL.PopMatrix();
            frame.ReadPixels(new Rect(0, 0, w, h), 0, 0); frame.Apply();
            RenderTexture.active = was;
            File.WriteAllBytes(Path.Combine(Output, file + "-own-card.png"), frame.EncodeToPNG());
            Object.DestroyImmediate(frame);
        }
#endif
    }
}
