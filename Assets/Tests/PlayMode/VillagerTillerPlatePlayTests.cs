using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using HiddenHarbours.App;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;
using HiddenHarbours.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// Close plates of dressed villagers at the outboard dory's tiller, through the real St Peters
    /// picker, boarding press, helm press and facet pipeline; only the drawn skin is swapped. Opt-in
    /// (<c>HH_TILLER_DRESSED_PLATES=1</c>): it needs a graphics device and writes pictures, it asserts
    /// only that the seated tiller clip is the one drawn.
    /// </summary>
    public class VillagerTillerPlatePlayTests
    {
        // The boarding move's hang guard, in unscaled seconds rather than frames (a fast headless
        // runner turns hundreds of frames inside one move).
        const float BoardingGuardSeconds = 10f;

        /// <summary>The player's own body, the broadest dressed figures, and the three long skirts. HH_TILLER_PLATE_SKINS
        /// (comma-separated skin keys) draws another list.</summary>
        static string[] Skins => System.Environment.GetEnvironmentVariable("HH_TILLER_PLATE_SKINS") is string s && s.Length > 0
            ? s.Split(',')
            : new[] { "fisher", "angus_gillis", "rene_chiasson", "wendell_arsenault", "alban_doucet",
                      "marguerite_leblanc", "odile_marchand", "alma_boudreau" };

        /// <summary>The close crop around the boat, plate pixels, and its block scale.</summary>
        const int CropPx = 140, Scale = 4;

        WharfNightStage _stage;
        bool _intro;
        readonly HashSet<GameObject> _before = new();

        static string Output => System.Environment.GetEnvironmentVariable("HH_TILLER_PLATE_DIR") is string d && d.Length > 0
            ? d
            : Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Evidence~", "villager-outfits-bake", "tiller");

        static string Tag => System.Environment.GetEnvironmentVariable("HH_TILLER_PLATE_TAG") is string t && t.Length > 0 ? t : "now";

        static GameObject[] PersistentRoots()
        {
            var probe = new GameObject("VillagerTillerRootProbe");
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

        [UnityTest]
        public IEnumerator DressedVillagers_AtTheDorysTiller_Close()
        {
            if (System.Environment.GetEnvironmentVariable("HH_TILLER_DRESSED_PLATES") != "1")
            {
                Assert.Ignore("Opt-in: set HH_TILLER_DRESSED_PLATES=1 to draw the dressed tiller plates.");
                yield break;
            }
            WharfNightStage.RequireAGraphicsDevice();
#if UNITY_EDITOR
            Directory.CreateDirectory(Output);
            _intro = GameServices.OpeningCinematicRunning;
            _stage = new WharfNightStage("StPeters", "VillagerTillerPlates");
            yield return _stage.Load();
            ShellFlow.Reset(); InteractionGate.Reset(); GameServices.OpeningCinematicRunning = false;
            yield return _stage.SetNight(12f);
            var picker = Object.FindFirstObjectByType<DevBoatPicker>();
            var sw = Object.FindFirstObjectByType<ControlSwitcher>();
            var player = Object.FindFirstObjectByType<PlayerWalkController>();
            Assert.IsNotNull(picker); Assert.IsNotNull(sw); Assert.IsNotNull(player);
            var hull = AssetDatabase.LoadAssetAtPath<BoatHullDef>("Assets/_Project/Data/Boats/DoryOutboard.asset");
            Assert.IsNotNull(hull, "the committed outboard dory");
            var field = typeof(DevBoatPicker).GetField("_roster",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var roster = new List<BoatHullDef>((BoatHullDef[])field.GetValue(picker));
            if (!roster.Contains(hull)) roster.Add(hull);
            field.SetValue(picker, roster.ToArray());
            bool found = false;
            for (int i = 0; i < picker.RosterCount; i++)
            {
                if (picker.Current == hull) { found = true; break; }
                picker.Next();
            }
            Assert.IsTrue(found, "the picker holds the outboard dory");
            yield return null;
            var boat = picker.GetComponent<BoatController>();
            RepairLedger.MarkRepaired(GameServices.Save?.Current, hull.Id);
            sw.ConfigureInTheWater(() => false);
            player.transform.position = boat.transform.position + boat.transform.right;
            bool boarded = sw.BeginInteract();
            for (int side = -1; side <= 1 && !boarded; side += 2)
                for (float y = -3; y <= 3 && !boarded; y += .5f)
                {
                    player.transform.position = boat.transform.position + boat.transform.right * side + boat.transform.up * y;
                    if (sw.WithinBoardReach() && sw.BoardableNow()) boarded = sw.BeginInteract();
                }
            Assert.IsTrue(boarded, "the scene's boarding press succeeds");
            for (float t = 0f; t < BoardingGuardSeconds && sw.IsBoardingMove; t += Time.unscaledDeltaTime) yield return null;
            Assert.AreEqual(ControlMode.OnDeck, sw.Mode);
            player.transform.position = sw.HelmWorldPosition;
            Assert.IsTrue(sw.TakesTheHelmOnThisPress(), "the helm press is offered");
            Assert.IsTrue(sw.BeginInteract());
            Assert.AreEqual(ControlMode.Aboard, sw.Mode);
            yield return null;
            var presenter = player.GetComponent<DeckRiderMeshPresenter>();
            Assert.IsNotNull(presenter);
            var input = boat.GetComponent<DevBoatInput>(); if (input != null) input.enabled = false;
            boat.Stop(); boat.enabled = false;
            // Out from under the wharf deck, into open water, so nothing of the scene stands over her stern.
            boat.transform.position += new Vector3(5f, 0f, 0f);
            boat.transform.rotation = Quaternion.Euler(0f, 0f, -45f);
            yield return _stage.FrameOn(boat.transform.position);
            var follow = Object.FindFirstObjectByType<CameraFollow>(); if (follow != null) follow.enabled = false;

            var log = new StringBuilder($"tag {Tag}, hull {hull.Id}, seated state {hull.Visual.Tiller.SeatedState}, steer 0 (amidships)\n");
            string[] skins = Skins;
            foreach (string key in skins)
            {
                var skin = AssetDatabase.LoadAssetAtPath<CharacterSkinDef>($"Assets/_Project/Data/Characters/Skin/{key}.asset");
                Assert.IsNotNull(skin, key);
                presenter.Configure(skin);
                for (int i = 0; i < 8; i++) yield return null;
                // A figure kept off the tiller stands at the standing helm; every other one sits at it.
                if (skin.KeptOffTheTiller)
                    Assert.AreNotEqual(hull.Visual.Tiller.SeatedState, presenter.DrawnStateKey, $"{key} is kept off the tiller");
                else
                    Assert.AreEqual(hull.Visual.Tiller.SeatedState, presenter.DrawnStateKey, $"{key}: {presenter.NotDrawingReason}");
                Assert.IsTrue(presenter.DrawsInsteadOfSprite, $"{key}: {presenter.NotDrawingReason}");
                log.Append($"{key}: drawn as {presenter.DrawnStateKey}{(skin.KeptOffTheTiller ? " (kept off the tiller)" : "")}\n");
                for (int i = 0; i < 3; i++) yield return null;
                // The game's own framing at its own zoom; the close plate is a crop of it, each art pixel
                // drawn as a Scale x Scale block, so nothing is resampled.
                var bytes = _stage.Capture();
                if (key == skins[0])
                {
                    var wide = new Texture2D(_stage.Width, _stage.Height, TextureFormat.RGBA32, false);
                    wide.LoadRawTextureData(bytes); wide.Apply();
                    File.WriteAllBytes(Path.Combine(Output, $"tiller-{Tag}-wide.png"), wide.EncodeToPNG());
                    Object.DestroyImmediate(wide);
                }
                Vector3 figureAt = presenter.transform.position;
                log.Append($"boat {boat.transform.position} player {player.transform.position} presenter {figureAt} cam {_stage.Camera.transform.position} size {_stage.Camera.orthographicSize}\n");
                // The facet pass draws the hull and the figure where their mesh bounds say, not at the
                // boat's transform: crop on the drawn figure.
                Vector3 drawn = boat.transform.position;
                foreach (var rr in boat.GetComponentsInChildren<MeshRenderer>())
                    if (rr.name == "FacetFigure" && rr.enabled) { drawn = rr.bounds.center; break; }
                Vector3 sp = _stage.Camera.WorldToViewportPoint(new Vector3(drawn.x, drawn.y, 0f));
                int cx = Mathf.RoundToInt(sp.x * _stage.Width), cy = Mathf.RoundToInt(sp.y * _stage.Height);
                int x0 = Mathf.Clamp(cx - CropPx / 2, 0, _stage.Width - CropPx), y0 = Mathf.Clamp(cy - CropPx / 2, 0, _stage.Height - CropPx);
                var close = new Texture2D(CropPx * Scale, CropPx * Scale, TextureFormat.RGBA32, false);
                var px = new Color32[CropPx * Scale * CropPx * Scale];
                for (int y = 0; y < CropPx * Scale; y++)
                for (int x = 0; x < CropPx * Scale; x++)
                {
                    int s = ((y0 + y / Scale) * _stage.Width + (x0 + x / Scale)) * 4;
                    px[y * CropPx * Scale + x] = new Color32(bytes[s], bytes[s + 1], bytes[s + 2], 255);
                }
                close.SetPixels32(px); close.Apply();
                string file = $"tiller-{Tag}-{key}.png";
                File.WriteAllBytes(Path.Combine(Output, file), close.EncodeToPNG());
                Object.DestroyImmediate(close);
                log.Append(file).Append($" boat at screen ({cx},{cy}) crop ({x0},{y0}) {CropPx}px x{Scale}\n");
            }
            File.WriteAllText(Path.Combine(Output, $"tiller-{Tag}.txt"), log.ToString());
#else
            Assert.Ignore("Requires the editor-authored St Peters scene.");
            yield break;
#endif
        }
    }
}
