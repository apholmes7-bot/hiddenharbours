#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.World;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// The opening as a new game runs it, from the title over the sea to the wharf. She comes to rest short of her
    /// berth and crooked on that run, so her lines have to bring her the rest of the way. With HH_DOCK_LINES_FILM
    /// set to a folder the film test writes what the game's own camera shows of it.
    /// </summary>
    public class ArrivalCrossingLinesPlayTests
    {
        private const int Fps = 30, Width = 1280, Height = 720;

        private sealed class FreshSave : ISaveService
        {
            private readonly Dictionary<string, bool> _flags = new Dictionary<string, bool>();
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => _flags.TryGetValue(key, out bool v) && v;
            public void SetFlag(string key, bool value) => _flags[key] = value;
            public void Save() { }
        }

        private float _capture;

        [SetUp]
        public void SetUp()
        {
            _capture = Time.captureDeltaTime;
            GameServices.Save = new FreshSave();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = _capture;
            ShellPause.Resume();
            ShellRestart.DestroyPersistentCore();
            var empty = SceneManager.GetSceneByName("AfterCrossingLines");
            if (!empty.IsValid() || !empty.isLoaded) empty = SceneManager.CreateScene("AfterCrossingLines");
            SceneManager.SetActiveScene(empty);
            foreach (string name in new[] { EastWaterPlan.SceneName, "StPeters" })
            {
                var scene = SceneManager.GetSceneByName(name);
                if (scene.IsValid() && scene.isLoaded) yield return HiddenHarbours.Tests.Support.SceneSettle.Unload(scene);
            }
            GameServices.Reset();
            ShellFlow.Reset();
        }

        private static IEnumerator Until(System.Func<bool> reached, double seconds, string what)
        {
            double until = Time.realtimeSinceStartupAsDouble + seconds;
            while (!reached())
            {
                Assert.Less(Time.realtimeSinceStartupAsDouble, until, "never " + what);
                yield return null;
            }
        }

        /// <summary>From the title to the moment the cape comes in to dock.</summary>
        private static IEnumerator Cross()
        {
            ShellRestart.DestroyPersistentCore();
            yield return null;
            yield return HiddenHarbours.Tests.Support.SceneSettle.Load("StPeters", LoadSceneMode.Single);
            yield return null;
            yield return null;
            ShellFlow.StartNewGame();
            yield return Until(() => ArrivalOpening.SeaJourney != null, 120, "put the player aboard");
            yield return null;
            yield return ArrivalAtSeaPlayTests.FishBeforePassage();
            yield return Until(() => ArrivalOpening.SeaJourney != null && !ArrivalOpening.SeaJourney.IsAtSea, 240, "came home");
            yield return Until(() => ArrivalOpening.SeaJourney.Current == ArrivalOpening.Phase.Docking, 240, "came in to dock");
        }

        private static Vector2 Off(ArrivalOpening opening, out float degrees)
        {
            var berth = opening.BerthPose;
            degrees = Mathf.Abs(Mathf.DeltaAngle(ArrivalPilot.HeadingOf(opening.Boat.transform), berth.HeadingDegrees));
            return (Vector2)opening.Boat.transform.position - berth.Position;
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator AfterTheCrossing_HerLinesBringHerInAndStraight_WithoutTheTimeLimit()
        {
            yield return Cross();
            ArrivalOpening opening = ArrivalOpening.SeaJourney;
            double docking = Time.timeAsDouble;
            yield return Until(() => opening.RopeWork != null, 120, "left the wheel");
            double waited = Time.timeAsDouble - docking;
            Vector2 began = Off(opening, out float crooked);
            yield return Until(() => opening.Current == ArrivalOpening.Phase.Moored, 120, "had his lines on");
            double until = Time.timeAsDouble + 15;
            yield return Until(() => Time.timeAsDouble > until, 120, "hauled her in");
            Vector2 ended = Off(opening, out float still);
            Debug.Log($"[dock lines] after the crossing: {waited:F1} s at the wheel, {began.magnitude:F2} m and " +
                      $"{crooked:F1} deg off when he left it, {ended.magnitude:F2} m and {still:F1} deg off at the end");
            Assert.IsTrue(opening.TiedUpHonestly, "the time limit tied her up");
            Assert.Less(ended.magnitude, 0.5f, "she lies off her berth");
            Assert.Less(still, 2f, "she lies crooked");
            Assert.AreEqual(2, opening.Mooring.LineCount);
            yield return Until(() => opening.CanStepAshore, 60, "had the ladder to herself once he was up it");
        }

        [UnityTest, Timeout(1800000)]
        public IEnumerator Film()
        {
            string folder = System.Environment.GetEnvironmentVariable("HH_DOCK_LINES_FILM");
            if (string.IsNullOrEmpty(folder)) Assert.Ignore("no HH_DOCK_LINES_FILM folder: nothing filmed");
            WharfNightStage.RequireAGraphicsDevice();
            Directory.CreateDirectory(folder);
            yield return Cross();
            ArrivalOpening opening = ArrivalOpening.SeaJourney;
            var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            Camera lens = Camera.main;
            lens.targetTexture = target;
            Time.captureDeltaTime = 1f / Fps;
            for (int i = 0; i < 10; i++) yield return null;      // her lens fits itself to the picture

            int frame = 0, taken = -1;
            void Rendered(ScriptableRenderContext context, Camera rendered)
            {
                if (rendered != lens || taken == Time.frameCount) return;
                taken = Time.frameCount;
                RenderTexture was = RenderTexture.active;
                RenderTexture.active = target;
                tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                RenderTexture.active = was;
                File.WriteAllBytes(Path.Combine(folder, $"f{frame++:0000}.jpg"), tex.EncodeToJPG(95));
            }
            RenderPipelineManager.endCameraRendering += Rendered;
            try
            {
                string said = null;
                double moored = double.NaN, over = double.NaN;
                for (float t = 0f; t < 120f; t += Time.deltaTime)
                {
                    Vector2 off = Off(opening, out float crooked);
                    string now = $"{opening.Current} {opening.RopeWork?.Now} line {opening.RopeWork?.Line} " +
                                 $"ashore {opening.SkipperIsAshore}";
                    if (now != said) { Debug.Log($"[dock lines film] frame {frame}: {now}, {off.magnitude:F2} m {crooked:F0} deg off"); said = now; }
                    if (double.IsNaN(moored) && opening.CanStepAshore) moored = Time.timeAsDouble;
                    if (opening.Current == ArrivalOpening.Phase.Moored && Time.timeAsDouble > moored + 2.5) opening.StepAshore();
                    if (opening.Current == ArrivalOpening.Phase.HandedOver && opening.SkipperIsAshore)
                    {
                        if (double.IsNaN(over)) over = Time.timeAsDouble;
                        if (Time.timeAsDouble > over + 2) break;
                    }
                    yield return null;
                }
            }
            finally
            {
                RenderPipelineManager.endCameraRendering -= Rendered;
                if (lens != null) lens.targetTexture = null;
                target.Release();
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(tex);
            }
            Debug.Log($"[dock lines film] {frame} frames");
            Assert.Greater(frame, 60);
        }
    }
}
#endif
