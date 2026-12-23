using HiddenHarbours.App;
using HiddenHarbours.Core;
using NUnit.Framework;
using UnityEngine;

namespace HiddenHarbours.Tests.EditMode
{
    /// <summary>
    /// The indoor zoom step (the evening light, item 5): a shown roofed room frames one whole stop closer than the
    /// outdoor default, the player's wheel always wins and is remembered apart for indoors and outdoors. The rule
    /// is <see cref="CameraZoomPolicy.IndoorStep"/>; the wiring is <see cref="CameraFollow"/> reading Core's
    /// <see cref="ShownRoofedRooms"/> (a fact about the view, never the player's storey).
    /// </summary>
    public class IndoorZoomStepTests
    {
        private sealed class FakeRoom : IRoofedRoom
        {
            public bool Covers(Vector2 world) => true;
            public SpriteRenderer ShownRoomSheet => null;
        }

        [SetUp]
        public void SetUp()
        {
            GameServices.Config = null;
            ShownRoofedRooms.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            GameServices.Config = null;
            ShownRoofedRooms.Clear();
        }

        // ---- the rule ---------------------------------------------------------------------------------------

        [Test]
        public void Untouched_IndoorsIsTheDefaultOneStopCloser()
        {
            Assert.AreEqual(4, CameraZoomPolicy.IndoorStep(3, 3, false, 0, false, 1, 6, 2));
            Assert.AreEqual(3, CameraZoomPolicy.IndoorStep(3, 3, false, 0, false, 0, 6, 2), "0 stops: indoors frames like outdoors");
            Assert.AreEqual(6, CameraZoomPolicy.IndoorStep(3, 3, false, 0, false, 9, 6, 2), "clamped to the closest stop");
        }

        [Test]
        public void TheHandWins_IndoorsRemembered_OutdoorsKeptThroughTheDoor()
        {
            Assert.AreEqual(2, CameraZoomPolicy.IndoorStep(3, 2, true, 0, false, 1, 6, 2),
                "zoomed out by hand outdoors and never indoors: her view walks in with her");
            Assert.AreEqual(5, CameraZoomPolicy.IndoorStep(3, 2, true, 5, true, 1, 6, 2),
                "zoomed by hand indoors: that rung every time she comes in");
            Assert.AreEqual(6, CameraZoomPolicy.IndoorStep(3, 3, false, 9, true, 1, 6, 2), "still clamped");
        }

        [Test]
        public void TheShippedConfig_StepsOneStopIndoors()
        {
            Assert.AreEqual(1, PlayerZoomSettings.Default.IndoorStopsCloser);
            var cfg = UnityEditor.AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset");
            Assert.IsNotNull(cfg);
            Assert.AreEqual(1, cfg.PlayerZoom.IndoorStopsCloser);
        }

        // ---- the wiring -----------------------------------------------------------------------------------------

        private static CameraFollow WalkingRig(GameObject go)
        {
            Camera cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            CameraFollow follow = go.AddComponent<CameraFollow>();
            follow.OnControlModeChanged(new ControlModeChanged(ControlMode.OnFoot));
            follow.TickZoom(10.0);
            return follow;
        }

        [Test]
        public void WalkingIn_FramesOneStopCloser_AndWalkingOutPutsItBack()
        {
            var go = new GameObject("Cam");
            var room = new FakeRoom();
            try
            {
                CameraFollow follow = WalkingRig(go);
                Camera cam = go.GetComponent<Camera>();
                Assert.AreEqual(3, follow.PlayerZoomStep);
                Assert.AreEqual(5.625f, cam.orthographicSize, 1e-4f, "11.25 m outdoors");

                ShownRoofedRooms.Set(room, true);
                follow.ReframeOnIndoorsChange();
                Assert.AreEqual(4, follow.PlayerZoomStep);
                Assert.AreEqual(4.21875f, cam.orthographicSize, 1e-4f, "8.4375 m indoors, a crisp stop");

                ShownRoofedRooms.Set(room, false);
                follow.ReframeOnIndoorsChange();
                Assert.AreEqual(3, follow.PlayerZoomStep);
                Assert.AreEqual(5.625f, cam.orthographicSize, 1e-4f, "outdoors unchanged");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void TheWheel_IsRememberedApartIndoorsAndOutdoors()
        {
            var go = new GameObject("Cam");
            var room = new FakeRoom();
            try
            {
                CameraFollow follow = WalkingRig(go);
                Camera cam = go.GetComponent<Camera>();

                ShownRoofedRooms.Set(room, true);
                follow.ReframeOnIndoorsChange();
                Assert.IsTrue(follow.NudgePlayerZoom(+1), "a notch indoors");
                Assert.AreEqual(5, follow.PlayerZoomStep);

                ShownRoofedRooms.Set(room, false);
                follow.ReframeOnIndoorsChange();
                Assert.AreEqual(3, follow.PlayerZoomStep, "outdoors keeps the outdoor default: the indoor notch stays indoors");
                Assert.IsTrue(follow.NudgePlayerZoom(-1), "a notch outdoors");
                Assert.AreEqual(2, follow.PlayerZoomStep);

                ShownRoofedRooms.Set(room, true);
                follow.ReframeOnIndoorsChange();
                Assert.AreEqual(5, follow.PlayerZoomStep, "back inside: her indoor rung");
                Assert.AreEqual(1080f / (5 * 32f) * 0.5f, cam.orthographicSize, 1e-4f);

                ShownRoofedRooms.Set(room, false);
                follow.ReframeOnIndoorsChange();
                Assert.AreEqual(2, follow.PlayerZoomStep, "back out: her outdoor rung");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void AHandZoomOutdoors_WalksInUnchanged_WhenNeverZoomedIndoors()
        {
            var go = new GameObject("Cam");
            var room = new FakeRoom();
            try
            {
                CameraFollow follow = WalkingRig(go);
                Assert.IsTrue(follow.NudgePlayerZoom(-1));
                float before = go.GetComponent<Camera>().orthographicSize;
                ShownRoofedRooms.Set(room, true);
                follow.ReframeOnIndoorsChange();
                Assert.AreEqual(2, follow.PlayerZoomStep);
                Assert.AreEqual(before, go.GetComponent<Camera>().orthographicSize, 1e-6f, "no auto step over her choice");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void AtTheHelm_ARoomShownMovesNothing()
        {
            var go = new GameObject("Cam");
            var room = new FakeRoom();
            try
            {
                CameraFollow follow = WalkingRig(go);
                follow.OnActiveBoatChanged(new ActiveBoatChanged("boat.punt", 9f));
                follow.OnControlModeChanged(new ControlModeChanged(ControlMode.Aboard));
                follow.TickZoom(100.0);
                float before = go.GetComponent<Camera>().orthographicSize;
                ShownRoofedRooms.Set(room, true);
                follow.ReframeOnIndoorsChange();
                Assert.AreEqual(before, go.GetComponent<Camera>().orthographicSize, 1e-6f);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
