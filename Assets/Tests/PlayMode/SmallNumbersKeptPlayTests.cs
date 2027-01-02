#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.Art;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.Tests.Support;
using HiddenHarbours.Vehicles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>The trailer he hitched still hangs on the truck, and the lamp is still on his head, after a load and
    /// after a walk to another region. Nine Mile Creek's own scene, the real save service and its file.</summary>
    public sealed class SmallNumbersKeptPlayTests
    {
        const string Trailer = "Wharf_bunk_dory", Other = "Wharf_utility_short", Truck = "WharfLoanPickup";
        WharfNightStage _stage;
        ISaveService _saveBefore;
        SaveService _save;
        GameObject _made, _travel;
        string _file;

        [SetUp]
        public void SetUp()
        {
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must not touch the player's save");
            _saveBefore = GameServices.Save;
            _save = _saveBefore as SaveService;
            if (_save == null) _save = Object.FindAnyObjectByType<SaveService>();
            if (_save == null) _save = (_made = new GameObject("save")).AddComponent<SaveService>();
            _file = _save.SavePath;
            Assert.AreEqual(SaveStore.ActivePath, _file);
        }

        IEnumerator Enter(bool newGame)
        {
            ShellFlow.Reset();
            if (newGame) _save.BeginNewGame(); else _save.Open(_file);
            GameServices.Save = _save;
            _stage = new WharfNightStage("NineMileCreek", "SmallNumbersKept", 180);
            yield return _stage.Load();
            GameServices.Save = _save;
            if (ShellFlow.WorldInputBlocked) ShellFlow.Reset();
            InteractionGate.Reset();
            yield return new WaitForFixedUpdate();
            yield return null;
            yield return null;
        }

        IEnumerator Leave()
        {
            if (_travel != null) Object.DestroyImmediate(_travel);
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
        }

        static T Named<T>(string name) where T : Component =>
            Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(x => x.name == name);

        static BallHitch Ball => Named<ParkedVehicle>(Truck).GetComponent<BallHitch>();

        static void PutTruck(Vector2 at, float turn)
        {
            var body = Named<ParkedVehicle>(Truck).GetComponent<Rigidbody2D>();
            body.position = at;
            body.rotation = turn;
            body.transform.SetPositionAndRotation(new Vector3(at.x, at.y, body.transform.position.z), Quaternion.Euler(0f, 0f, turn));
            Physics2D.SyncTransforms();
        }

        static void WorkTheLatch()
        {
            BallHitch ball = Ball;
            Vector2 at = ball.WorldPosition - (Vector2)ball.transform.right;
            Assert.IsTrue(ball.IsAvailable, "premise: the latch can be worked: " + ball.VerbLabel);
            ball.Interact(InteractActor.For(at, ball.transform.right, ControlMode.OnFoot));
        }

        /// <summary>Back the truck onto the trailer's ball, hitch her, and draw both a little way off.</summary>
        static IEnumerator HitchAndDrawAway()
        {
            var t = Named<BallTrailer>(Trailer);
            var truck = Named<ParkedVehicle>(Truck);
            float turn = t.transform.eulerAngles.z;
            PutTruck(Vector2.zero, turn);
            Vector2 reach = Ball.WorldPosition;
            PutTruck(t.Socket - reach, turn);
            yield return null;
            WorkTheLatch();
            Assert.AreSame(t, Ball.Trailer, "premise: hitched");
            for (int i = 0; i < 20; i++)
            {
                PutTruck(truck.transform.position + truck.transform.up * 0.1f, truck.transform.eulerAngles.z + 0.5f);
                yield return null;
            }
            Assert.AreSame(t, Ball.Trailer, "premise: still hitched");
        }

        static void AssertHitchedAt(Vector2 at, float turn, string when)
        {
            var t = Named<BallTrailer>(Trailer);
            float off = Vector2.Distance(t.transform.position, at), turned = Mathf.Abs(Mathf.DeltaAngle(t.transform.eulerAngles.z, turn));
            TestContext.WriteLine($"{when}: trailer off by {off:0.000} m, {turned:0.0} degrees; coupled {Ball.Trailer != null}");
            Assert.Less(off, 0.1f, when + ": she stands elsewhere");
            Assert.Less(turned, 2f, when + ": she is turned");
            Assert.AreSame(t, Ball.Trailer, when + ": she hangs on the truck no more");
            Assert.IsTrue(t.JackRaised, when + ": the jack is up, ready to draw");
            Assert.IsTrue(Ball.GetComponent<VehicleController>().IsTowing, when);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator AHitchedTrailer_StaysHitched_OverARegionWalkAndALoad()
        {
            yield return Enter(newGame: true);
            BringTravel();
            yield return HitchAndDrawAway();
            Vector2 at = Named<BallTrailer>(Trailer).transform.position;
            float turn = Named<BallTrailer>(Trailer).transform.eulerAngles.z;

            Scene here = SceneManager.GetActiveScene();
            Scene away = SceneManager.CreateScene("SmallNumbersAway");
            SceneManager.SetActiveScene(away);
            yield return null;
            Assert.IsFalse(Named<BallTrailer>(Trailer).gameObject.activeInHierarchy, "premise: the region is switched off");
            _save.Save();
            SceneManager.SetActiveScene(here);
            for (int i = 0; i < 3; i++) yield return null;
            AssertHitchedAt(at, turn, "walked back");
            yield return SceneSettle.Unload(away);

            yield return Leave();
            yield return Enter(newGame: false);
            AssertHitchedAt(at, turn, "saved while away, then loaded");

            WorkTheLatch();
            Assert.IsNull(Ball.Trailer, "premise: let go");
            _save.Save();
            yield return Leave();
            yield return Enter(newGame: false);
            Assert.IsNull(Ball.Trailer, "let go is let go");
            Assert.Less(Vector2.Distance(at, Named<BallTrailer>(Trailer).transform.position), 0.1f, "and she stands where she was let go");
        }

        /// <summary>The coordinator he arrives with in the game; it makes the regions' edges known.</summary>
        void BringTravel()
        {
            _travel = new GameObject("Travel");
            Object.DontDestroyOnLoad(_travel);
            _travel.AddComponent<RegionTravelCoordinator>();
        }

        static IEnumerator Settle() { for (int i = 0; i < 5; i++) { yield return new WaitForFixedUpdate(); yield return null; } }

        /// <summary>Water over his head at the lowest tide, everywhere within six metres.</summary>
        static Vector2 DeepNear(Vector2 home)
        {
            TideProfile tide = GameServices.Environment.ActiveTideProfile;
            float lowest = tide.MeanLevel - Mathf.Abs(tide.Amplitude);
            bool Deep(Vector2 at)
            {
                for (float x = -6f; x <= 6f; x += 1f)
                    for (float y = -6f; y <= 6f; y += 1f)
                    {
                        Vector2 p = at + new Vector2(x, y);
                        float ground = StandableSurfaces.StandingElevationNow(GameServices.TidalTerrain.ElevationAt(p), p);
                        if (lowest - ground <= GameServices.Config.SwimLimit + 0.3f) return false;
                    }
                return true;
            }
            for (float r = 10f; r < 400f; r += 4f)
                for (int k = 0; k < 48; k++)
                {
                    float a = k * Mathf.PI / 24f;
                    Vector2 p = home + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    if (Deep(p)) return p;
                }
            Assert.Fail("premise: there is no deep water near the wharf");
            return default;
        }

        static float BetweenThem => Vector2.Distance(Ball.WorldPosition, Named<BallTrailer>(Trailer).Socket);

        /// <summary>A loose trailer where nobody can fetch her is at home after a load, one past the region's edge is
        /// inside it, and one he can fetch stays where he left her.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator ALooseTrailer_CanAlwaysBeFetchedAfterALoad()
        {
            yield return Enter(newGame: true);
            Vector2 home = Named<BallTrailer>(Trailer).transform.position, deep = DeepNear(home);
            void Put(Vector2 at)
            {
                Transform t = Named<BallTrailer>(Trailer).transform;
                t.position = new Vector3(at.x, at.y, t.position.z);
            }
            IEnumerator SaveAndLoad()
            {
                _save.Save();
                yield return Leave();
                BringTravel();
                yield return Enter(newGame: false);
                yield return Settle();
            }

            Put(home + new Vector2(0.5f, 0f));
            yield return SaveAndLoad();
            Assert.Less(Vector2.Distance(home + new Vector2(0.5f, 0f), Named<BallTrailer>(Trailer).transform.position), 0.05f, "he can fetch her there");

            Put(deep);
            yield return SaveAndLoad();
            Assert.Less(Vector2.Distance(home, Named<BallTrailer>(Trailer).transform.position), 0.05f, "nobody can fetch her from the deep");

            Assert.IsTrue(RegionDriveBounds.TryGet(GameServices.WorldFrame, "region.nine_mile_creek", out Rect bounds), "premise: the region has its edges");
            foreach (Vector2 past in new[] { new Vector2(bounds.xMax + 30f, home.y), new Vector2(bounds.xMin - 30f, home.y),
                                             new Vector2(home.x, bounds.yMax + 30f), new Vector2(home.x, bounds.yMin - 30f) })
            {
                Put(past);
                yield return SaveAndLoad();
                Vector2 at = Named<BallTrailer>(Trailer).transform.position;
                TestContext.WriteLine($"left at {past}, found at {at}, {Vector2.Distance(at, home):0.0} m from home");
                Assert.IsTrue(bounds.Contains(at), "she stands past the edge: " + at);
            }
        }

        /// <summary>A truck sent home out of deep water takes her trailer along, and a pair found apart in a save is
        /// still one pair.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator AHitchedPair_StaysOnePair_WhereverALoadPutsTheTruck()
        {
            yield return Enter(newGame: true);
            Vector2 truckHome = Named<ParkedVehicle>(Truck).transform.position, deep = DeepNear(truckHome);
            yield return HitchAndDrawAway();
            PutTruck(deep, 0f);
            yield return null;
            Assert.IsNotNull(Ball.Trailer, "premise: she went in behind the truck");
            _save.Save();
            yield return Leave();
            yield return Enter(newGame: false);
            yield return Settle();
            Assert.Less(Vector2.Distance(truckHome, Named<ParkedVehicle>(Truck).transform.position), 0.5f, "premise: the truck is home");
            Assert.AreSame(Named<BallTrailer>(Trailer), Ball.Trailer, "sent home: one pair");
            Assert.Less(BetweenThem, 0.05f);

            _save.Save();
            yield return Leave();
            SaveData kept = SaveStore.Read(_file);
            RoadVehicleRowDto row = kept.RoadVehicles.Single(r => r.VehicleInstanceId == "trailer.nmc_bunk_dory");
            row.X += 9f;
            SaveStore.Write(kept, _file);
            yield return Enter(newGame: false);
            yield return Settle();
            Assert.AreSame(Named<BallTrailer>(Trailer), Ball.Trailer, "apart in the save: one pair");
            Assert.Less(BetweenThem, 0.05f);
            Assert.Less(Vector2.Distance(truckHome, Named<ParkedVehicle>(Truck).transform.position), 0.5f, "where the truck is");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator ATrailerNobodyTouched_StandsAtHerSpot_AndTakesNoRow()
        {
            yield return Enter(newGame: true);
            Vector2 at = Named<BallTrailer>(Other).transform.position;
            _save.Save();
            Assert.IsEmpty(SaveStore.Read(_file).RoadVehicles);
            yield return Leave();
            yield return Enter(newGame: false);
            Assert.Less(Vector2.Distance(at, Named<BallTrailer>(Other).transform.position), 0.001f);
            Assert.IsNull(Ball.Trailer);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TheHeadlamp_IsAsHeLeftIt([Values(true, false)] bool lit)
        {
            _save.BeginNewGame();
            GameServices.Save = _save;
            ShellFlow.Reset();
            var him = new GameObject("Walker");
            var host = new GameObject("Lights");
            try
            {
                GameServices.PlayerTransform = him.transform;
                var lights = host.AddComponent<WalkerLights>();
                yield return null;
                yield return null;
                Assert.IsNotNull(lights.Beam);
                Assert.IsFalse(lights.Beam.IsWorn, "a new game: in his pocket");
                lights.Beam.PutOn();
                lights.Beam.SetOn(lit);
                yield return null;
                _save.Save();

                lights.Beam.TakeOff();      // what the next session starts with
                _save.Open(_file);
                yield return null;
                yield return null;
                Assert.IsTrue(lights.Beam.IsWorn, "on his head");
                Assert.AreEqual(lit, lights.Beam.IsOn);

                _save.BeginNewGame();
                yield return null;
                yield return null;
                Assert.IsFalse(lights.Beam.IsWorn, "another game has its own");
                Assert.IsFalse(lights.Beam.IsOn);
            }
            finally
            {
                Object.Destroy(host);
                Object.Destroy(him);
                GameServices.PlayerTransform = null;
            }
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return Leave();
            InteractionGate.Reset();
            ShellFlow.Reset();
            if (_save != null) _save.Open(SaveStore.ActivePath);
            GameServices.Save = _saveBefore;
            if (_made != null) Object.Destroy(_made);
        }
    }
}
#endif
