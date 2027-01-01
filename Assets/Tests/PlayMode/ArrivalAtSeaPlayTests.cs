#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Environment;
using HiddenHarbours.UI;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace HiddenHarbours.Tests.PlayMode
{
    public class ArrivalAtSeaPlayTests
    {
        readonly List<PlateRead> _firstFrames = new List<PlateRead>();
        bool _guardFirstFrames;

        [SetUp] public void PublishAFreshSave() => GameServices.Save = new FakeSave();

        private sealed class FakeSave : ISaveService
        {
            private readonly Dictionary<string, bool> _flags = new Dictionary<string, bool>();
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => _flags.TryGetValue(key, out bool v) && v;
            public void SetFlag(string key, bool value) => _flags[key] = value;
            public void Save() { }
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TheFirstFrameAtEachHop_FramesTheCape()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Ignore("First-frame camera proof requires a graphics device.");
            _firstFrames.Clear();
            _guardFirstFrames = true;
            try
            {
                yield return NewGameOpensAtSeaCrossesWithoutASeatSnapAndStepsAshore();
                Assert.AreEqual(2, _firstFrames.Count);
                foreach (var read in _firstFrames)
                {
                    Assert.That(read.BoatViewport.x, Is.InRange(0.25f, 0.75f), read.Name + " viewport X");
                    Assert.That(read.BoatViewport.y, Is.InRange(0.25f, 0.75f), read.Name + " viewport Y");
                    Assert.AreEqual(1, read.FollowCount, read.Name + " camera follow count");
                }
            }
            finally { _guardFirstFrames = false; }
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            ShellPause.Resume();
            ShellRestart.DestroyPersistentCore();
            // A GPU skip can reach teardown before replacing the fixture's existing empty scene.
            var empty = SceneManager.GetSceneByName("AfterSeaOpening");
            if (!empty.IsValid() || !empty.isLoaded) empty = SceneManager.CreateScene("AfterSeaOpening");
            SceneManager.SetActiveScene(empty);
            foreach (string name in new[] { EastWaterPlan.SceneName, "StPeters" })
            {
                var scene = SceneManager.GetSceneByName(name);
                if (scene.IsValid() && scene.isLoaded) yield return HiddenHarbours.Tests.Support.SceneSettle.Unload(scene);
            }
            GameServices.Reset();
            ShellFlow.Reset();
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator NewGameOpensAtSeaCrossesWithoutASeatSnapAndStepsAshore()
        {
            ShellRestart.DestroyPersistentCore();
            yield return null;
            yield return HiddenHarbours.Tests.Support.SceneSettle.Load("StPeters", LoadSceneMode.Single);
            yield return null;
            yield return null;
            Assert.IsTrue(ShellFlow.AtTitle);
            var clock = GameServices.Clock as GameClock;
            Assert.IsNotNull(clock);
            var def = AssetDatabase.LoadAssetAtPath<ArrivalSeaDef>(ArrivalSeaAuthoring.DefPath);
            Assert.IsNotNull(def);
            // Read the lie on activation, before even the first fixed step. She must now remain
            // there until the passenger has put a fish on ice and asked the captain to head in.
            // Subscribed after the travel coordinator (it lives on the persistent core loaded above), so its
            // handler has already run ReceiveSeaJourney when this one runs; OnCrossing below relies on the
            // same order.
            bool laid = false;
            Vector2 laidAt = default;
            float laidSpeed = float.NaN;
            void OnLaid(Scene previous, Scene next)
            {
                if (laid || next.name != def.SeaRegion.SceneName) return;
                var opening = ArrivalOpening.SeaJourney;
                if (opening == null || opening.Boat == null) return;
                laidAt = opening.Boat.transform.position;
                laidSpeed = opening.Boat.Velocity.magnitude;
                laid = true;
            }
            SceneManager.activeSceneChanged += OnLaid;
            double deadline = Time.realtimeSinceStartupAsDouble + 240d;
            try
            {
                ShellFlow.StartNewGame();
                while (ArrivalOpening.SeaJourney == null)
                {
                    Assert.Less(Time.realtimeSinceStartupAsDouble, deadline, "the boot hop did not seat the player");
                    yield return null;
                }
            }
            finally { SceneManager.activeSceneChanged -= OnLaid; }
            var sea = ArrivalOpening.SeaJourney;
            Assert.IsTrue(sea.IsAtSea);
            Assert.AreEqual(def.SeaRegion.SceneName, SceneManager.GetActiveScene().name);
            Assert.AreEqual(def.LessonHour, clock.HourOfDay);
            Assert.IsTrue(clock.IsHeld);
            Assert.IsFalse(sea.IsBelowDecks);
            Assert.IsTrue(laid, "the boot hop seated the player without the sea region's activation laying the cape");
            Assert.Less(Vector2.Distance(laidAt, def.LiePosition), 0.1f, "the cape is laid at the authored lie");
            Assert.Less(laidSpeed, 0.1f, "the cape starts lying, then gathers way");
            yield return null;
            AssertMesh(sea);
            var hud = Object.FindFirstObjectByType<HudController>();
            Assert.IsNotNull(hud);
            var watch = typeof(HudController).GetField("_watchImage", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(hud) as RawImage;
            Assert.IsNotNull(watch);
            Assert.IsFalse(watch.enabled, "the held hour hides the actual watch face");
            yield return Plate("opening-at-sea.png");
            AssertMapSaysAboard();

            double held = clock.TotalSeconds;
            double flow = clock.FlowSeconds;
            ShellPause.Pause();
            yield return null;
            Assert.AreEqual(flow, clock.FlowSeconds);
            ShellPause.Resume();
            Assert.IsTrue(clock.IsHeld);

            yield return FishBeforePassage();
            bool crossed = false;
            double seaFlow = flow;
            float sourceHeading = 0f, targetHeading = 0f, sourceSpeed = 0f, targetSpeed = 0f;
            float sourceFrameDt = 0f;
            Vector2 sourceSeat = default, targetSeat = default;
            void OnCrossing(Scene previous, Scene next)
            {
                if (next.name != def.HomeRegion.SceneName) return;
                var home = ArrivalOpening.SeaJourney;
                Assert.IsNotNull(home);
                sourceHeading = ArrivalPilot.HeadingOf(sea.Boat.transform);
                targetHeading = ArrivalPilot.HeadingOf(home.Boat.transform);
                targetSpeed = home.Boat.Velocity.magnitude;
                sourceSeat = sea.DeckLocalPosition;
                targetSeat = home.DeckLocalPosition;
                crossed = true;
            }
            SceneManager.activeSceneChanged += OnCrossing;
            try
            {
                while (!crossed)
                {
                    Assert.Less(Time.realtimeSinceStartupAsDouble, deadline, "the cape did not sail through the west door");
                    Assert.AreEqual(held, clock.TotalSeconds);
                    AssertMesh(sea);
                    seaFlow = clock.FlowSeconds;
                    sourceSpeed = sea.Boat.Velocity.magnitude;
                    sourceFrameDt = Time.unscaledDeltaTime;
                    yield return null;
                }
            }
            finally { SceneManager.activeSceneChanged -= OnCrossing; }
            Debug.Log($"[ArrivalAtSeaPlayTests] seam source {sourceSpeed:R} m/s, replacement {targetSpeed:R} m/s, "
                + $"last source frame dt {sourceFrameDt:R} s, crossing frame dt {Time.unscaledDeltaTime:R} s");
            Assert.Less(Mathf.Abs(ArrivalPilot.Wrap180(sourceHeading - targetHeading)), 0.1f);
            Assert.AreEqual(sourceSpeed, targetSpeed, 0.05f,
                $"the replacement copy carries her way through; last source frame dt {sourceFrameDt:R} s, "
                + $"crossing frame dt {Time.unscaledDeltaTime:R} s");
            Assert.Less(Vector2.Distance(sourceSeat, targetSeat), 1e-4f, "the passenger keeps her metres of deck");
            // Read before the crossing: coming home sets the clock, and its flow, to the start hour.
            Assert.Greater(seaFlow, flow, "the world flowed while the hour stood");
            held = clock.StartSeconds;
            Assert.AreEqual(held, clock.TotalSeconds);
            var arrival = ArrivalOpening.SeaJourney;
            Assert.IsFalse(arrival.IsAtSea);
            yield return null;
            AssertMesh(arrival);
            yield return Plate("opening-first-st-peters-frame.png");
            AssertMapSaysAboard();
            while (!arrival.CanStepAshore)
            {
                Assert.Less(Time.realtimeSinceStartupAsDouble, deadline, "the existing run-in did not reach the wharf");
                Assert.AreEqual(held, clock.TotalSeconds);
                AssertMesh(arrival);
                yield return null;
            }
            Assert.IsTrue(arrival.StepAshore(), "the same verb E calls starts the existing step");
            while (arrival.Current != ArrivalOpening.Phase.HandedOver) yield return null;
            Assert.IsFalse(clock.IsHeld);
            Assert.AreEqual(held, clock.TotalSeconds, 0.1d);
            yield return null;
            yield return null;
            Assert.Greater(clock.TotalSeconds, held);
            LocalMapSpot ashore = NotebookPresenter.Instance.Whereabouts.Now();
            Assert.AreEqual(LocalMapStanding.Ashore, ashore.Standing, "stepped off, the notebook's map knows her");
            Assert.AreEqual(def.HomeRegion.Id, ashore.Region);
            Assert.IsTrue(GameServices.Save.GetFlag(ArrivalOpening.ArrivedFlagKey));

            // The boot used this loader once already; coming home must leave its east door usable.
            RegionPassage outward = null;
            foreach (var passage in Object.FindObjectsByType<RegionPassage>(FindObjectsSortMode.None))
                if (passage.Target == def.SeaRegion) outward = passage;
            Assert.IsNotNull(outward);
            outward.Activate();
            while (SceneManager.GetActiveScene().name != def.SeaRegion.SceneName)
            {
                Assert.Less(Time.realtimeSinceStartupAsDouble, deadline, "the boot left the later sea door consumed");
                yield return null;
            }
            Assert.IsFalse(clock.IsHeld, "an ordinary later visit has no opening hold");
            yield return null;
            yield return null;
            Assert.IsTrue(watch.enabled, "the ordinary sea visit shows the watch again");
        }

        // Exercise the same input edges and gesture samples as the physical devices. Run the
        // line at a fixed step even on builders that render no frames during a bite window.
        internal static IEnumerator FishBeforePassage(bool practice = false)
        {
            var a = ArrivalOpening.SeaJourney;
            var def = AssetDatabase.LoadAssetAtPath<ArrivalSeaDef>(ArrivalSeaAuthoring.DefPath);
            Assert.IsNotNull(def.StowedRod);
            Assert.IsNotNull(def.ClosedTub);
            Assert.IsNotNull(def.EmptyBucket);
            Assert.IsNotNull(def.FishBucket);
            if (CharacterCreatorOpener.Model?.IsOpen == true) CharacterCreatorOpener.Model.Cancel();
            yield return null;
            Assert.AreEqual(ArrivalOpening.LessonStep.Tradition, a.Lesson);
            Assert.AreEqual(6f, GameServices.Clock.HourOfDay);
            Assert.IsTrue(GameServices.Clock.IsHeld);
            Assert.AreEqual(Vector2.zero, a.Boat.Velocity);
            const float dt = 1f / 60f;
            void Step(bool use = false, bool pull = false, float aim = 0, int axis = 0) =>
                a.TickLesson(dt, use, axis, pull, (Vector2)GameServices.PlayerTransform.position + Vector2.right * aim, true);

            void Read(string text)
            {
                Assert.IsTrue(a.Instructor.IsShowing);
                if (a.Instructor.IsFilling) Step(use: true);
                Assert.AreEqual(text, a.Instructor.VisibleText);
                Step(use: true);
            }

            // His hand goes there in the game's own time, not in the lesson's.
            IEnumerator ByHand(ArrivalOpening.LessonStep step)
            {
                var hands = GameServices.PlayerTransform.GetComponentInParent<HiddenHarbours.Player.PlayerHandActs>();
                // The cast before this took no real time here: the arm is still coming up from the thing before.
                for (float t = 0f; t < 5f && hands.IsReaching; t += Time.unscaledDeltaTime) yield return null;
                Assert.IsFalse(hands.IsReaching, $"{step}: the hands never came free");
                Step(use: true);
                Assert.IsTrue(hands.IsReaching, $"{step}: no hand goes to it");
                Assert.AreEqual(step, a.Lesson, "nothing moves before the hand is there");
                string went = "", was = "";
                int frame = 0;
                for (float t = 0f; t < 20f && a.Lesson == step; t += Time.unscaledDeltaTime)
                {
                    yield return null;
                    Step();
                    string now = $"{hands.Run.Now} {hands.Run.Reach.Move} {hands.Run.Reach.Place}, fish in hand {hands.GetComponent<HiddenHarbours.Player.CarryHands>().Slots.FirstOf(HandLoad.Catch) != null}, moved {GameServices.PlayerTransform.parent?.name}, blocked {InteractionGate.IsBlocked}";
                    if (now != was) went += $"{frame}: {was = now}; ";
                    frame++;
                }
                Assert.AreNotEqual(step, a.Lesson, went);
            }

            IEnumerator Cast(bool lose)
            {
                for (int i = 0; i < 300 && a.Line.IsActive; i++) Step();
                Assert.AreEqual(ArrivalOpening.LessonStep.Fishing, a.Lesson);
                Step(pull: true, aim: -5f);
                Step(pull: true, aim: 5f);
                Step();
                Assert.AreEqual(FishingPhase.Cast, a.Line.Phase);
                bool hooked = false, rested = false, easing = false;
                for (int i = 0; i < 3600 && a.Lesson == ArrivalOpening.LessonStep.Fishing; i++)
                {
                    var state = a.Line;
                    if (state.IsFightPhase)
                    {
                        hooked = true;
                        if (state.Tension01 >= def.RestAtTension) easing = true;
                        if (state.Tension01 <= 0.1f) easing = false;
                        if (easing && !lose) rested = true;
                    }
                    Step(pull: state.Phase == FishingPhase.Bite || (state.IsFightPhase && (lose || !easing)));
                }
                Assert.IsTrue(hooked);
                if (lose)
                {
                    Assert.AreEqual(ArrivalOpening.LessonStep.Retry, a.Lesson);
                    Assert.Zero(a.OnIce);
                    Read(def.Encouragement);
                    yield break;
                }
                Assert.IsTrue(rested);
                Assert.AreEqual(ArrivalOpening.LessonStep.Bucket, a.Lesson);
                Assert.AreEqual(def.LessonFish.Id, a.Line.FishId);
                int before = a.OnIce;
                yield return ByHand(ArrivalOpening.LessonStep.Bucket);
                Assert.AreEqual(before + 1, a.OnIce);
                Assert.IsTrue(a.LidClosed);
                for (int i = 0; i < 300 && a.Lesson == ArrivalOpening.LessonStep.Approach; i++) Step();
                Assert.AreEqual(ArrivalOpening.LessonStep.Question, a.Lesson);
                Read(def.Question);
                Assert.IsTrue(a.Instructor.IsChoosing);
                Assert.AreEqual(def.HeadIn.Id, a.Instructor.Options[0].Id);
                Assert.AreEqual(def.KeepFishing.Id, a.Instructor.Options[1].Id);
            }

            Read(def.Tradition);
            Assert.IsTrue(a.Instructor.TryReadKitArt(out var panel, out _, out _));
            Assert.AreEqual(def.BubblePanel, panel);
            Assert.AreEqual(ArrivalOpening.LessonStep.Rod, a.Lesson);
            var note = Object.FindFirstObjectByType<QuestPanelPresenter>();
            Assert.IsNotNull(note);
            Assert.AreEqual(def.TakeRod, note.Text);
            yield return ByHand(ArrivalOpening.LessonStep.Rod);
            if (practice)
            {
                yield return Cast(true);
                yield return Cast(false);
                Step(axis: -1);
                Step(use: true);
                for (int i = 0; i < 300 && a.Lesson == ArrivalOpening.LessonStep.Return; i++) Step();
            }
            yield return Cast(false);
            Step(use: true);
            Read(def.HeadIn.ReplyLines[0]);
            for (int i = 0; i < 600 && a.Teaching; i++) Step();
            Assert.IsFalse(a.Teaching);
            Assert.AreEqual(practice ? 2 : 1, a.OnIce);
            Assert.IsFalse(GameServices.Save.GetFlag(IslandWeekFactRecorder.FishFromDoryKey));
            Assert.IsFalse(GameServices.Save.Current.OwnedGear.Contains(def.LoanRod.GearId));
        }

        // The passage is somebody else's boat: her own controls still say on foot, and the map must not tell where she is.
        static void AssertMapSaysAboard()
        {
            LocalMapSpot spot = NotebookPresenter.Instance.Whereabouts.Now();
            Assert.AreEqual(LocalMapStanding.Aboard, spot.Standing);
            Assert.IsFalse(spot.Known, "no shore she has stood on, no mark");
        }

        IEnumerator Plate(string name)
        {
            if (!_guardFirstFrames) yield break;
            var args = System.Environment.GetCommandLineArgs();
            int index = System.Array.IndexOf(args, "-introSeaPlates");
            bool savePlate = index >= 0 && index + 1 < args.Length;
            string path = savePlate ? Path.Combine(args[index + 1], name) : null;
            // Let the game's late presentation fit its own lens before reading the normal render.
            var camera = Camera.main;
            Assert.IsNotNull(camera);
            var oldTarget = camera.targetTexture;
            int width = camera.pixelWidth, height = camera.pixelHeight;
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            bool captured = false;
            System.Exception failure = null;
            void CameraEnded(UnityEngine.Rendering.ScriptableRenderContext context, Camera rendered)
            {
                if (rendered != camera || captured) return;
                captured = true;
                var previous = RenderTexture.active;
                var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
                try
                {
                    RenderTexture.active = target;
                    texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    texture.Apply();
                    if (savePlate) File.WriteAllBytes(path, texture.EncodeToPNG());
                    var follow = camera.GetComponent<CameraFollow>();
                    var opening = ArrivalOpening.SeaJourney;
                    var read = new PlateRead
                    {
                        Name = name,
                        Frame = Time.frameCount,
                        FollowCount = Object.FindObjectsByType<CameraFollow>(FindObjectsSortMode.None).Length,
                        Realtime = Time.realtimeSinceStartupAsDouble,
                        CameraPosition = camera.transform.position,
                        TargetPosition = follow != null && follow.Target != null ? follow.Target.position : Vector3.zero,
                        BoatPosition = opening.Boat.transform.position,
                        BoatViewport = camera.WorldToViewportPoint(opening.Boat.transform.position),
                        OrthographicSize = camera.orthographicSize,
                        Aspect = camera.aspect,
                        Hour = GameServices.Clock.HourOfDay,
                        Held = GameServices.Clock.IsHeld,
                    };
                    _firstFrames.Add(read);
                    if (savePlate) File.WriteAllText(path + ".json", JsonUtility.ToJson(read, true));
                }
                catch (System.Exception ex) { failure = ex; }
                finally
                {
                    RenderTexture.active = previous;
                    Object.Destroy(texture);
                }
            }
            try
            {
                camera.targetTexture = target;
                UnityEngine.Rendering.RenderPipelineManager.endCameraRendering += CameraEnded;
                double deadline = Time.realtimeSinceStartupAsDouble + 10d;
                while (!captured)
                {
                    Assert.Less(Time.realtimeSinceStartupAsDouble, deadline, "the game camera did not render its plate frame");
                    yield return null;
                }
                Assert.IsNull(failure, failure?.ToString());
            }
            finally
            {
                UnityEngine.Rendering.RenderPipelineManager.endCameraRendering -= CameraEnded;
                if (camera != null) camera.targetTexture = oldTarget;
                RenderTexture.ReleaseTemporary(target);
            }
            if (savePlate) Assert.IsTrue(File.Exists(path), "the game camera did not write its plate");
        }

        [System.Serializable]
        sealed class PlateRead
        {
            public string Name;
            public int Frame;
            public int FollowCount;
            public double Realtime;
            public Vector3 CameraPosition, TargetPosition, BoatPosition, BoatViewport;
            public float OrthographicSize, Aspect, Hour;
            public bool Held;
        }

        static void AssertMesh(ArrivalOpening opening)
        {
            Assert.IsNotNull(opening.Boat.GetComponentInChildren<IsoFacetHullRenderer>(), "the cape must draw its hull mesh");
            var crew = opening.Boat.GetComponentsInChildren<CharacterFigurePresenter>();
            Assert.IsNotEmpty(crew, "the captain must have a mesh figure presenter");
            foreach (var figure in crew)
                Assert.IsTrue(figure.DrawsInsteadOfSprite, "the captain must remain a mesh figure: " + figure.WhyNot);
        }
    }
}
#endif
