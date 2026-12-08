using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>The placed villagers' person colours paint, on a plain scene load</b>: each region loaded as the game
    /// loads it, no plate fixture, no camera moved. No <see cref="CastFigureColours"/> may log a refusal for any of
    /// the ten villagers the villager-outfits step dressed, and every one whose ashore figure is built must carry the
    /// build's colours. Runs on any device: on a Null graphics device (CI) the ashore figure is still built, which is
    /// exactly where the refusal was seen.
    /// </summary>
    public class VillagerCastColoursPlayTests
    {
        private const int SettleFrames = 30;
        private const float NoonHour = 12f;
        private const string Tag = "[CastFigureColours]";

        private static readonly string[] StPeters =
            { "MargueriteLeBlanc", "EileenDoiron", "JuniorPoirier", "RoseMacIsaac", "AuntGinny", "AlbanDoucet" };
        private static readonly string[] NineMileCreek =
            { "WendellArsenault", "HectorBernard", "LionelCormier", "BernadettePitre" };

        private readonly HashSet<GameObject> _residentBefore = new HashSet<GameObject>();
        private readonly List<string> _refusals = new List<string>();
        private string _loaded;

        private static List<GameObject> PersistentRoots()
        {
            var probe = new GameObject("__ddolProbe");
            Object.DontDestroyOnLoad(probe);
            Scene s = probe.scene;
            Object.DestroyImmediate(probe);
            return s.IsValid() ? s.GetRootGameObjects().ToList() : new List<GameObject>();
        }

        private void OnLog(string message, string stack, LogType type)
        {
            if ((type == LogType.Error || type == LogType.Exception) && message.Contains(Tag)) _refusals.Add(message);
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _residentBefore.Clear();
            foreach (GameObject go in PersistentRoots()) _residentBefore.Add(go);
            _refusals.Clear();
            _loaded = null;
            Application.logMessageReceived += OnLog;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Application.logMessageReceived -= OnLog;
            LogAssert.ignoreFailingMessages = false;
            var clean = SceneManager.CreateScene("VillagerCastColoursCleanup");
            SceneManager.SetActiveScene(clean);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s.IsValid() && s != clean && s.name == _loaded)
                    yield return HiddenHarbours.Tests.Support.SceneSettle.Unload(s);
            }
            foreach (GameObject go in PersistentRoots())
                if (go != null && !_residentBefore.Contains(go)) Object.DestroyImmediate(go);
            GameServices.Reset();
            ShellFlow.Reset();
            InteractionGate.Reset();
            yield return null;
        }

        [UnityTest]
        public IEnumerator StPeters_TheDressedVillagers_PaintTheirPersonColours_WithoutARefusal()
        {
            yield return Check("StPeters", StPeters);
        }

        [UnityTest]
        public IEnumerator NineMileCreek_TheDressedVillagers_PaintTheirPersonColours_WithoutARefusal()
        {
            yield return Check("NineMileCreek", NineMileCreek);
        }

        private IEnumerator Check(string scene, string[] names)
        {
            // Other complaints a region logs are not this test's claim; the refusals are caught by the hook above.
            LogAssert.ignoreFailingMessages = true;
            _loaded = scene;
            yield return HiddenHarbours.Tests.Support.SceneSettle.Load(scene, LoadSceneMode.Single);
            for (int i = 0; i < SettleFrames; i++) yield return null;

            var report = new StringBuilder($"{scene} on {SystemInfo.graphicsDeviceType}\n");
            var problems = new StringBuilder();
            int painted = 0, components = 0;
            var all = Object.FindObjectsByType<IsoCharacterSprite>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (string name in names)
            {
                IsoCharacterSprite iso = all.FirstOrDefault(s => s != null && s.gameObject.name == name);
                if (iso == null) { problems.AppendLine($"{name}: not in the scene"); continue; }
                var colours = iso.GetComponent<CastFigureColours>();
                var presenter = iso.GetComponent<CharacterFigurePresenter>();
                IsoCharacterFigureRenderer fig = presenter != null ? presenter.AshoreFigure : null;
                bool built = fig != null && fig.IsConfigured;
                report.AppendLine($"{name}: figure {(built ? fig.SkinDef.Id : "not built")}, " +
                                  (colours == null ? "no person colours" : $"person colours painted {colours.Painted}, refused {colours.Refused}"));
                if (colours == null) continue;
                components++;
                if (colours.Refused) problems.AppendLine($"{name}: refused to paint");
                else if (built && !colours.Painted) problems.AppendLine($"{name}: figure built but not painted");
                if (colours.Painted) painted++;
            }
            // A villager indoors builds his figure only when the player comes near: stand the player beside each one
            // whose figure is not built yet, and his colours must paint then too.
            var walk = Object.FindFirstObjectByType<HiddenHarbours.Player.PlayerWalkController>();
            // At noon, when the shops are open and their keepers behind the counter.
            if (GameServices.Clock != null && GameServices.Config != null)
            {
                GameServices.Clock.SeekTo((1.0 + NoonHour / 24.0) * GameServices.Config.SecondsPerDay);
                for (int i = 0; i < SettleFrames; i++) yield return null;
            }
            foreach (string name in names)
            {
                IsoCharacterSprite iso = all.FirstOrDefault(s => s != null && s.gameObject.name == name);
                var colours = iso != null ? iso.GetComponent<CastFigureColours>() : null;
                if (colours == null || colours.Painted || colours.Refused || walk == null) continue;
                Vector3 at = iso.transform.position;
                walk.transform.position = new Vector3(at.x + 1.1f, at.y - 0.5f, walk.transform.position.z);
                // The camera follows the player; let it arrive (a long jump) before asking whether he is drawn.
                var follow = Object.FindFirstObjectByType<HiddenHarbours.App.CameraFollow>();
                float smooth = follow != null ? follow.Smooth : 0f;
                if (follow != null) follow.Smooth = 1000f;
                for (int i = 0; i < SettleFrames * 4; i++) yield return null;
                if (follow != null) follow.Smooth = smooth;
                var presenter = iso.GetComponent<CharacterFigurePresenter>();
                IsoCharacterFigureRenderer fig = presenter != null ? presenter.AshoreFigure : null;
                bool built = fig != null && fig.IsConfigured;
                report.AppendLine($"{name}, player beside: figure {(built ? fig.SkinDef.Id : "not built")}, painted {colours.Painted}, refused {colours.Refused}");
                if (colours.Refused) problems.AppendLine($"{name}: refused to paint with the player beside");
                else if (built && !colours.Painted) problems.AppendLine($"{name}: figure built beside the player but not painted");
                if (colours.Painted) painted++;
            }
            foreach (string r in _refusals) problems.AppendLine("logged: " + r);
            report.AppendLine($"{painted} of {components} painted");
            Debug.Log(report.ToString());
            TestContext.WriteLine(report.ToString());
            Assert.That(problems.Length, Is.EqualTo(0), problems + "\n" + report);
            Assert.That(components, Is.GreaterThan(0), "harness: no villager here carries person colours\n" + report);
            Assert.That(painted, Is.EqualTo(components), "a villager's person colours never painted\n" + report);
        }
    }
}
