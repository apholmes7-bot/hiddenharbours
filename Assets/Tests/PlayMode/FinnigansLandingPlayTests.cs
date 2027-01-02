#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.Vehicles;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// The city as it is walked, driven and rowed: in over Cumberland's edge, over the water on the scow, across both road
    /// bridges on foot and in a truck, along the quay, and under a bridge in the dory at the lowest tide.
    /// </summary>
    public sealed class FinnigansLandingPlayTests : RicePointSceneFixture
    {
        bool _fromCumberland;
        LandScenePlanDef _ownPlan;
        protected override LandScenePlanDef ScenePlan() => _fromCumberland ? CumberlandBuilder.LoadPlan() : FinnigansLandingBuilder.LoadPlan();

        IEnumerator LoadCity() { _fromCumberland = false; yield return LoadDirect(); GameServices.Clock.IsPaused = false; }

        /// <summary>The region he set out from stays loaded behind him, and a changed copy of the plan is this test's own.</summary>
        [UnityTearDown]
        public IEnumerator LeaveWhatTheTestAdded()
        {
            if (_ownPlan != null) Object.Destroy(_ownPlan);
            _ownPlan = null;
            var behind = SceneManager.GetSceneByName("Cumberland");
            if (behind.IsValid() && behind.isLoaded && behind != RegionScene) yield return HiddenHarbours.Tests.Support.SceneSettle.Unload(behind);
        }

        void Stand(Vector2 at)
        {
            Walk.transform.position = at;
            Walk.GetComponent<Rigidbody2D>().position = at;
            Physics2D.SyncTransforms();
        }

        IEnumerator WalkTo(Vector2 to, float limitSeconds)
        {
            float spent = 0f;
            while (Vector2.Distance(Walk.transform.position, to) > 0.4f && spent < limitSeconds)
            {
                WalkInput.Walk((to - (Vector2)Walk.transform.position).normalized);
                yield return new WaitForFixedUpdate();
                spent += Time.fixedDeltaTime;
                Assert.That(Walk.WaterState, Is.EqualTo(OnFootWaterState.Dry), "wet at " + Walk.transform.position);
            }
            WalkInput.Release();
            Assert.That(Vector2.Distance(Walk.transform.position, to), Is.LessThanOrEqualTo(0.4f),
                "walking to " + to + " stopped at " + Walk.transform.position);
        }

        RoadBridge Bridge(string id) => Object.FindObjectsByType<RoadBridge>(FindObjectsSortMode.None).Single(b => b.Id == id);

        [UnityTest, Timeout(300000)]
        public IEnumerator FromCumberland_TheEdgeIsWalkedOver_OntoThePointsRoad()
        {
            _fromCumberland = true;
            yield return LoadDirect();
            var city = FinnigansLandingBuilder.LoadPlan().Region;
            Vector2 shift = Plan.Region.WorldOrigin - city.WorldOrigin;
            Stand(new Vector2(Plan.Region.WorldSizeMeters.x / 2f - 4f, -279.8f - shift.y));
            float spent = 0f;
            WalkInput.Walk(Vector2.right);
            while (SceneManager.GetActiveScene().name != city.SceneName && spent < 90f)
            {
                yield return null;
                spent += Time.unscaledDeltaTime;
            }
            WalkInput.Release();
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(city.SceneName), "still at " + Walk.transform.position);
            RegionScene = SceneManager.GetActiveScene();
            for (int i = 0; i < 60; i++) yield return new WaitForFixedUpdate();
            Vector2 at = Walk.transform.position;
            Assert.That(at.x, Is.InRange(-640f, -625f));
            Assert.That(at.y, Is.EqualTo(-279.8f).Within(1.5f));
            Assert.That(Walk.WaterState, Is.EqualTo(OnFootWaterState.Dry));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TheScow_CarriesAWalker_FromThePointToTheCity()
        {
            yield return LoadCity();
            Time.timeScale = 4f;
            var scow = Object.FindFirstObjectByType<HarbourScow>();
            Stand(new Vector2(-392f, -213f));
            yield return WalkTo(new Vector2(-392f, -206f), 20f);
            float spent = 0f;
            yield return Aboard(scow);
            // His feet hear of it once a frame: on a slow one he takes a few physics steps more after he was told to stop.
            var body = Walk.GetComponent<Rigidbody2D>();
            yield return null;
            yield return new WaitForFixedUpdate();
            Assert.That(body.linearVelocity, Is.EqualTo(Vector2.zero), "premise: he stands still");
            Assert.That(Off(scow), Is.LessThan(0.01f), "premise: she has not left yet");
            Assert.That(scow.TryGetDeckElevation(body.position, out _), Is.True, "premise: he stands on her deck");
            Vector2 aboard = body.position - (Vector2)scow.transform.position;
            spent = 0f;
            while (((Vector2)scow.transform.position - scow.North).magnitude > 0.01f && spent < 200f)
            {
                spent += Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();
                Assert.That(Walk.WaterState, Is.EqualTo(OnFootWaterState.Dry), "wet at " + Walk.transform.position);
            }
            // She has swung end for end, and he with her.
            Assert.That(Vector2.Distance(body.position - (Vector2)scow.transform.position, -aboard), Is.LessThan(0.2f), "he slid on her deck");
            yield return WalkTo(new Vector2(-392f, -150f), 20f);
            yield return WalkTo(new Vector2(-385f, -124f), 40f);
        }

        IEnumerator Aboard(HarbourScow scow)
        {
            yield return JustIn(scow);
            yield return WalkTo((Vector2)scow.transform.position + Vector2.right * 0.6f, 20f);
        }

        // Out and back again, so her whole wait at the Point is still to come.
        IEnumerator JustIn(HarbourScow scow)
        {
            for (float t = 0f; Off(scow) < 1f && t < 200f; t += Time.fixedDeltaTime) yield return new WaitForFixedUpdate();
            for (float t = 0f; Off(scow) > 0.01f && t < 200f; t += Time.fixedDeltaTime) yield return new WaitForFixedUpdate();
        }

        static float Off(HarbourScow scow) => ((Vector2)scow.transform.position - scow.South).magnitude;

        // Fixed steps of pushing one way, dry at every one of them.
        IEnumerator Push(Vector2 way, float seconds, Func<bool> holds, string what)
        {
            WalkInput.Walk(way);
            for (float t = 0f; t < seconds; t += Time.fixedDeltaTime)
            {
                yield return new WaitForFixedUpdate();
                Assert.That(Walk.WaterState, Is.EqualTo(OnFootWaterState.Dry), what + ", pushing " + way + ": wet at " + Walk.transform.position);
                Assert.That(holds(), Is.True, what + ", pushing " + way + ": out at " + Walk.transform.position);
            }
            WalkInput.Release();
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator OnTheScow_NoPushTakesHimOverboard_AndALongFrameLeavesNobodyBehind()
        {
            yield return LoadCity();
            var scow = Object.FindFirstObjectByType<HarbourScow>();
            Stand(new Vector2(-392f, -207f));
            Time.timeScale = 4f;
            yield return Aboard(scow);
            Time.timeScale = 1f;
            bool OnDeck() => scow.TryGetDeckElevation(Walk.GetComponent<Rigidbody2D>().position, out _);
            // She lies at the Point still: her sides and her river end hold him, and only the landing is open.
            foreach (var way in new[] { Vector2.right, Vector2.up, Vector2.left }) yield return Push(way, 1f, OnDeck, "at the landing");
            for (float t = 0f; Off(scow) < 9f && t < 60f; t += Time.fixedDeltaTime) yield return new WaitForFixedUpdate();
            Assert.That(HullPresences.WithinReachNow(Walk.transform.position, 6f), Is.True, "premise: her own hull is by him, so the water rule steps aside");
            foreach (var way in new[] { Vector2.right, Vector2.up, Vector2.left, Vector2.down, new Vector2(1f, 1f).normalized })
                yield return Push(way, 1.2f, OnDeck, "in mid-river");
            Assert.That(Off(scow), Is.InRange(12f, Vector2.Distance(scow.South, scow.North) - 3f), "premise: she is still under way");
            // One long frame: the clock goes on by a second and a half, and she with it.
            Vector2 before = scow.transform.position;
            GameServices.Clock.SeekTo(GameServices.Clock.TotalSeconds + 1.5d);
            for (int i = 0; i < 3; i++) yield return new WaitForFixedUpdate();
            Assert.That(Vector2.Distance(before, scow.transform.position), Is.GreaterThan(1f), "premise: she went more than a metre in it");
            Assert.That(OnDeck(), Is.True, "left behind at " + Walk.transform.position);

            // The landing she left holds whoever waits at its end, and she comes back with one hand aboard.
            Stand(new Vector2(-392f, -207f));
            Time.timeScale = 4f;
            yield return JustIn(scow);
            for (float t = 0f; Off(scow) < 1.5f && t < 60f; t += Time.fixedDeltaTime) yield return new WaitForFixedUpdate();
            Time.timeScale = 1f;
            Assert.That(HullPresences.WithinReachNow(Walk.transform.position, 6f), Is.True, "premise: she has only just left");
            yield return Push(Vector2.up, 2f, () => Walk.transform.position.y < scow.South.y - 2f, "at the landing's end");
            scow.gameObject.SetActive(false);
            yield return null;
            scow.gameObject.SetActive(true);
            yield return null;
            Assert.That(scow.GetComponentsInChildren<Transform>(true).Count(t => t.name == HiddenHarbours.Boats.MooredBoat.SkipperChildName), Is.EqualTo(1), "hands on her deck");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator OnTheBridgesOpenSpan_ABoatBelow_LetsNobodyOffTheDeck()
        {
            yield return LoadCity();
            var bridge = Bridge("bridge.finnigans_river");
            Vector2 middle = bridge.transform.position;
            Vector2 deck = middle + new Vector2(0f, bridge.Def.RiseAt(0f));
            bool OnDeck() => bridge.Def.Covers((Vector2)Walk.transform.position - middle);
            foreach (int side in new[] { -1, 1 })
            {
                Vector2 below = deck + new Vector2(0f, side * 6f);
                Boat.GetComponent<Rigidbody2D>().position = below;
                Boat.transform.position = below;
                Stand(deck + new Vector2(-2f, side * 2f));
                yield return new WaitForFixedUpdate();
                Assert.That(HullPresences.WithinReachNow(Walk.transform.position, 6f), Is.True, "premise: a hull within the swimmer's reach");
                yield return Push(new Vector2(0f, side), 2f, OnDeck, "over the open span");
                yield return Push(new Vector2(0.7f, side * 0.7f), 1.5f, OnDeck, "along the open span");
            }
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator AtTheWestEdge_TheTruckIsKeptInside_OnBothStretches_AndItsDriverStepsOutInside()
        {
            yield return LoadCity();
            var truck = Object.FindObjectsByType<ParkedVehicle>(FindObjectsSortMode.None).Single(v => v.name == "vehicle.finnigans_pickup");
            // Route 91 north of the road works, then the Point's road where Cumberland lies beyond.
            yield return VehicleAtTheEdge.Drive(Switcher, Walk, truck, new Vector2(-622f, 299f), 90f, Plan.Region);
            yield return VehicleAtTheEdge.Drive(Switcher, Walk, truck, new Vector2(-622f, -279.8f), 90f, Plan.Region);
            yield return VehicleAtTheEdge.StepOutBeside(Switcher, Walk, truck, new Vector2(-637.4f, -279.8f), 0f, Plan.Region);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TheRiverBridge_IsWalkedFromFootToFoot() => WalkOver("bridge.finnigans_river");

        [UnityTest, Timeout(300000)]
        public IEnumerator TheEastRiverBridge_IsWalkedFromFootToFoot() => WalkOver("bridge.finnigans_east_river");

        IEnumerator WalkOver(string id)
        {
            yield return LoadCity();
            Time.timeScale = 4f;
            var bridge = Bridge(id);
            float half = bridge.Def.HalfLength, x = 0f;
            Vector2 middle = bridge.transform.position;
            Vector2 On(float along) => middle + new Vector2(along, bridge.Def.RiseAt(along) + 2f);
            Stand(middle + new Vector2(-half - 3f, 2f));
            for (x = -half; x <= half; x += 6f) yield return WalkTo(On(x), 20f);
            yield return WalkTo(middle + new Vector2(half + 3f, 2f), 20f);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TheRiverBridge_CarriesATruck_ToTheFarStreet()
        {
            yield return LoadCity();
            var bridge = Bridge("bridge.finnigans_river");
            var truck = Object.FindObjectsByType<ParkedVehicle>(FindObjectsSortMode.None).Single(v => v.name == "vehicle.finnigans_pickup");
            var input = new HeldDriveInput();
            Switcher.ConfigureDriveInput(input);
            Stand(truck.Door.DoorWorldPosition);
            Assert.That(Switcher.TryEnterDriving(truck.Door), Is.True, "he takes the wheel");
            var body = truck.GetComponent<Rigidbody2D>();
            Vector2 middle = bridge.transform.position;
            float half = bridge.Def.HalfLength, spent = 0f;
            Time.timeScale = 3f;
            while (body.position.x > middle.x - half - 8f && spent < 120f)
            {
                // The right-hand lane going west is the northern one. The wheel's own sense: +1 is full left.
                float ahead = body.position.x - 9f, along = ahead - middle.x;
                Vector2 aim = new(ahead, middle.y + (Mathf.Abs(along) < half ? bridge.Def.RiseAt(along) : 0f) + 1.6f);
                Vector2 to = aim - body.position;
                float error = Mathf.DeltaAngle(body.rotation, Mathf.Atan2(-to.x, to.y) * Mathf.Rad2Deg);
                input.Set(truck.Controller.SpeedMetersPerSecond < 7f ? 0.7f : 0f, Mathf.Clamp(error / 25f, -1f, 1f), false);
                yield return new WaitForFixedUpdate();
                spent += Time.fixedDeltaTime;
                Assert.That(truck.Controller.IsAfloat, Is.False, "afloat at " + body.position);
            }
            input.Release();
            Assert.That(body.position.x, Is.LessThan(middle.x - half), "the truck stopped at " + body.position);
            Switcher.LeaveDriving();
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator UnderTheRiverBridge_TheDoryIsRowed_AtTheLowestTide()
        {
            yield return LoadCity();
            double at = Enumerable.Range(0, 24 * 60).Select(m => GameServices.Config.SecondsPerDay * m / 1440d)
                .OrderBy(s => GameServices.Environment.WaterLevelAt(s)).First();
            GameServices.Clock.SeekTo(at);
            GameServices.Clock.IsPaused = true;
            Assert.That(GameServices.Environment.WaterLevelAt(at), Is.LessThan(-2f), "premise: the lowest tide");
            Vector2 middle = Bridge("bridge.finnigans_river").transform.position;
            Plan = _ownPlan = Object.Instantiate(Plan);
            Plan.BoatStart = middle + Vector2.down * 22f;
            yield return BoardAtStart();
            Boat.GetComponent<Rigidbody2D>().rotation = 0f;
            Time.timeScale = 3f;
            yield return RowTo(middle + Vector2.up * 18f);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator OnTheQuay_AWalkerStandsAtTheEdge_AndIsHeldThere()
        {
            yield return LoadCity();
            Stand(new Vector2(-180f, 40f));
            yield return WalkTo(new Vector2(-180f, 34f), 10f);
            yield return WalkFor(4f, Vector2.down);
            Assert.That(Walk.transform.position.y, Is.InRange(31f, 33.5f), "the edge holds him");
            Assert.That(Walk.WaterState, Is.EqualTo(OnFootWaterState.Dry));
        }
    }
}
#endif
