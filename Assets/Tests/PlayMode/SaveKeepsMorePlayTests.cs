#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HiddenHarbours.App;
using HiddenHarbours.Core;
using HiddenHarbours.Tests.Support;
using HiddenHarbours.UI;
using HiddenHarbours.Vehicles;
using HiddenHarbours.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// What the player did is still so after a load: the machine he moved stands where he left it, in every region he
    /// can drive in, whether he saved beside her or a region away; and the person he met knows him. Each case writes
    /// the real save service's file and reads it back into a region loaded anew. Machines are found by their object
    /// name, so the cases do not lean on the key they are checking.
    /// </summary>
    public sealed class SaveKeepsMorePlayTests
    {
        const string AwayScene = "SaveKeepsMoreAway";

        static readonly string[] StPeters = { "UtilityQuadAtTheStore", "Trike200AtTheStore", "Enduro250AtTheStore" };
        static readonly string[] Creek =
        {
            "OtterAtTheRamp", "WharfLoanFlatbed", "WharfLoanPickup", "WharfLoanTractor", "Modern3500AtThePark",
            "DuallyAtThePark", "vehicle.nmc_lot_a", "vehicle.nmc_lot_c", "vehicle.nmc_pickup_leo",
            "vehicle.nmc_pickup_ross", "vehicle.nmc_pickup_marie", "vehicle.nmc_ramp_pickup",
        };
        static readonly string[] Finnigans = { "vehicle.finnigans_pickup" };

        static string[] MachinesOf(string scene) =>
            scene == "StPeters" ? StPeters : scene == "NineMileCreek" ? Creek : Finnigans;

        struct Pose { public Vector2 At; public float Turn; }

        readonly List<Object> _spawned = new List<Object>();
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

        /// <summary>The region, loaded anew on the save as it is on disk (or on a new game).</summary>
        IEnumerator Enter(string scene, bool newGame)
        {
            ShellFlow.Reset();
            if (newGame) _save.BeginNewGame(); else _save.Open(_file);
            GameServices.Save = _save;
            _stage = new WharfNightStage(scene, "SaveKeepsMore", 180);
            yield return _stage.Load();
            GameServices.Save = _save;
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None)) opening.enabled = false;
            // The first region is entered through the shell, as Continue does; the others by walking in.
            if (scene == "StPeters" && !newGame) ShellFlow.ContinueGame();
            else if (ShellFlow.WorldInputBlocked) ShellFlow.Reset();
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.IsTrue(SaveService.WritesAllowed, "premise: the game is being played");
        }

        IEnumerator Leave()
        {
            if (_travel != null) Object.DestroyImmediate(_travel);
            if (_stage != null) yield return _stage.TearDown();
            _stage = null;
        }

        static ParkedVehicle Machine(string name) =>
            Object.FindObjectsByType<ParkedVehicle>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                  .Single(v => v.name == name);

        static Pose PoseOf(string name)
        {
            Transform t = Machine(name).transform;
            return new Pose { At = t.position, Turn = t.eulerAngles.z };
        }

        /// <summary>Leave every one of them a little way off and turned, and say where.</summary>
        static Dictionary<string, Pose> MoveAll(string scene)
        {
            var left = new Dictionary<string, Pose>();
            foreach (string name in MachinesOf(scene))
            {
                ParkedVehicle machine = Machine(name);
                Assert.IsTrue(machine.PlayerMayDrive, name + ": premise, the player may take her");
                Pose home = PoseOf(name);
                var put = new Pose { At = home.At + new Vector2(0.9f, 0.6f), Turn = Mathf.Repeat(home.Turn + 25f, 360f) };
                machine.transform.SetPositionAndRotation(new Vector3(put.At.x, put.At.y, machine.transform.position.z),
                                                         Quaternion.Euler(0f, 0f, put.Turn));
                var body = machine.GetComponent<Rigidbody2D>();
                body.position = put.At;
                body.rotation = put.Turn;
                left[name] = put;
            }
            Physics2D.SyncTransforms();
            return left;
        }

        static void AssertWhereLeft(Dictionary<string, Pose> left, string when)
        {
            var wrong = new List<string>();
            foreach (var pair in left)
            {
                Pose now = PoseOf(pair.Key);
                float off = Vector2.Distance(now.At, pair.Value.At), turn = Mathf.Abs(Mathf.DeltaAngle(now.Turn, pair.Value.Turn));
                TestContext.WriteLine($"{when}: {pair.Key} off by {off:0.000} m, {turn:0.0} degrees");
                if (off > 0.1f || turn > 2f) wrong.Add($"{pair.Key} is {off:0.00} m and {turn:0} degrees off");
            }
            Assert.IsEmpty(wrong, when + ": " + string.Join("; ", wrong));
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator AMachineMovedAndSaved_StandsWhereSheWasLeft(
            [Values("StPeters", "NineMileCreek", "FinnigansLanding")] string scene)
        {
            yield return Enter(scene, newGame: true);
            _save.Save();
            Assert.IsEmpty(SaveStore.Read(_file).RoadVehicles, "a machine nobody moved takes no row");
            var left = MoveAll(scene);
            _save.Save();
            yield return Leave();
            yield return Enter(scene, newGame: false);
            AssertWhereLeft(left, "loaded");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator AMachineLeftBehind_IsKept_WhenTheSaveIsMadeARegionAway(
            [Values("StPeters", "NineMileCreek", "FinnigansLanding")] string scene)
        {
            yield return Enter(scene, newGame: true);
            if (Object.FindFirstObjectByType<RegionTravelCoordinator>() == null)
            {
                _travel = new GameObject("Travel");
                Object.DontDestroyOnLoad(_travel);
                _travel.AddComponent<RegionTravelCoordinator>();
            }
            var left = MoveAll(scene);
            Scene here = SceneManager.GetActiveScene();
            Assert.AreEqual(scene, here.name);
            Scene away = SceneManager.CreateScene(AwayScene + scene);
            SceneManager.SetActiveScene(away);
            yield return null;
            Assert.IsFalse(Machine(MachinesOf(scene)[0]).gameObject.activeInHierarchy, "premise: the region is switched off");
            _save.Save();

            SceneManager.SetActiveScene(here);
            yield return null;
            Assert.IsTrue(Machine(MachinesOf(scene)[0]).gameObject.activeInHierarchy, "premise: he is back");
            AssertWhereLeft(left, "walked back");

            yield return SceneSettle.Unload(away);
            yield return Leave();
            yield return Enter(scene, newGame: false);
            AssertWhereLeft(left, "saved while away, then loaded");
        }

        /// <summary>The amphibian quit afloat: nobody is aboard after a load and nobody can walk to her, so she is home
        /// again, also where he could only get to her at a spring low. Walking out of the region and back leaves her
        /// where she lies, and so does a load when he can get to her at every low water.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator TheOtterLeftInDeepWater_IsHomeAfterALoad_AndStaysWhereHeCanReachHer()
        {
            const string Otter = "OtterAtTheRamp", Creek = "NineMileCreek";
            yield return Enter(Creek, newGame: true);
            Pose home = PoseOf(Otter);
            TideProfile tide = GameServices.Environment.ActiveTideProfile;
            float lowest = tide.MeanLevel - Mathf.Abs(tide.Amplitude), swim = GameServices.Config.SwimLimit;
            // How much higher low water stands at neaps than at springs.
            float neap = Mathf.Abs(tide.Amplitude) * (1f - GameServices.Config.NeapAmplitudeFraction);
            Assert.Greater(neap, 0.7f, "premise: the creek has its tide, and it goes to springs and neaps");
            // Shallowest and deepest water within four metres, at the lowest tide.
            (float, float) Water(Vector2 at)
            {
                float least = float.MaxValue, most = float.MinValue;
                for (float x = -4f; x <= 4f; x += 0.5f)
                    for (float y = -4f; y <= 4f; y += 0.5f)
                    {
                        Vector2 p = at + new Vector2(x, y);
                        float depth = lowest - StandableSurfaces.StandingElevationNow(GameServices.TidalTerrain.ElevationAt(p), p);
                        least = Mathf.Min(least, depth);
                        most = Mathf.Max(most, depth);
                    }
                return (least, most);
            }
            Vector2 Nearest(System.Func<float, float, bool> fits, string what)
            {
                for (float r = 10f; r < 400f; r += 4f)
                    for (int k = 0; k < 48; k++)
                    {
                        float a = k * Mathf.PI / 24f;
                        Vector2 p = home.At + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                        var (least, most) = Water(p);
                        if (!fits(least, most)) continue;
                        TestContext.WriteLine($"{what}: {p}, {r:0} m off, {least:0.0} to {most:0.0} m of water at the lowest tide");
                        return p;
                    }
                Assert.Fail("premise: there is no " + what + " near the landing");
                return default;
            }
            Vector2 deep = Nearest((least, most) => least > swim + 0.3f, "deep water");
            Vector2 springs = Nearest((least, most) => most < swim - 0.1f && least + neap > swim + 0.1f, "water he can swim at a spring low only");
            Vector2 near = Nearest((least, most) => least > -0.4f && most + neap < swim - 0.1f, "water he can swim at every low tide");

            void Put(Vector2 at)
            {
                ParkedVehicle otter = Machine(Otter);
                var body = otter.GetComponent<Rigidbody2D>();
                otter.transform.position = new Vector3(at.x, at.y, otter.transform.position.z);
                body.position = at;
                Physics2D.SyncTransforms();
            }
            IEnumerator Settle() { for (int i = 0; i < 5; i++) { yield return new WaitForFixedUpdate(); yield return null; } }

            if (Object.FindFirstObjectByType<RegionTravelCoordinator>() == null)
            {
                _travel = new GameObject("Travel");
                Object.DontDestroyOnLoad(_travel);
                _travel.AddComponent<RegionTravelCoordinator>();
            }
            Put(deep);
            Scene here = SceneManager.GetActiveScene();
            Scene away = SceneManager.CreateScene(AwayScene + "Otter");
            SceneManager.SetActiveScene(away);
            yield return null;
            Assert.IsFalse(Machine(Otter).gameObject.activeInHierarchy, "premise: the region is switched off");
            SceneManager.SetActiveScene(here);
            yield return Settle();
            Assert.Less(Vector2.Distance(PoseOf(Otter).At, deep), 1f, "walked back: she lies where she lay");
            yield return SceneSettle.Unload(away);

            _save.Save();
            yield return Leave();
            yield return Enter(Creek, newGame: false);
            yield return Settle();
            Pose now = PoseOf(Otter);
            TestContext.WriteLine($"loaded: {Vector2.Distance(now.At, home.At):0.000} m from home, {Vector2.Distance(now.At, deep):0.0} m from the deep");
            Assert.Less(Vector2.Distance(now.At, home.At), 0.1f, "she is where nobody can get to her");
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(now.Turn, home.Turn)), 2f);

            Put(springs);
            _save.Save();
            yield return Leave();
            yield return Enter(Creek, newGame: false);
            yield return Settle();
            Assert.Less(Vector2.Distance(PoseOf(Otter).At, home.At), 0.1f, "he could not get to her for days");

            Put(near);
            _save.Save();
            yield return Leave();
            yield return Enter(Creek, newGame: false);
            yield return Settle();
            Assert.Less(Vector2.Distance(PoseOf(Otter).At, near), 1f, "he can get to her there at every low water, so there she stays");
        }

        /// <summary>A region switched off after another game took the save's place writes nothing into that game.</summary>
        [UnityTest, Timeout(300000)]
        public IEnumerator AnotherGame_IsNotGivenThisOnesParking()
        {
            yield return Enter("FinnigansLanding", newGame: true);
            MoveAll("FinnigansLanding");
            _save.BeginNewGame();   // the save is another game's now; nothing has been entered on it yet
            Machine(Finnigans[0]).gameObject.SetActive(false);
            Assert.IsEmpty(_save.Current.RoadVehicles);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator EachPersonMet_KnowsHimAfterALoad(
            [Values("AlbanDoucet", "OdileMarchand", "ElsiBrindle", "IoneMerrow", "MaraFenwick", "NellaTarn", "OrrinVale",
                    "PellWickett", "TobinRell", "VeyCorren")] string who)
        {
            GameServices.Reset();
            InteractionGate.Reset();
            ShellFlow.Reset();
            _save.BeginNewGame();
            GameServices.Save = _save;
            var npc = AssetDatabase.LoadAssetAtPath<NpcDef>("Assets/_Project/Data/NPCs/" + who + ".asset");
            Assert.IsNotNull(npc);

            var camera = Spawn("TestCamera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.orthographic = true;
            var person = Spawn(npc.Id).AddComponent<Interactable>();
            person.Configure(npc);
            var player = Spawn("Player").transform;
            player.position = new Vector3(1f, 0f, 0f);
            var presenter = Spawn("DialoguePresenter").AddComponent<DialoguePresenter>();
            var interactor = Spawn("WorldInteractor").AddComponent<WorldInteractor>();
            interactor.Configure(player, presenter, new[] { person }, 2f);
            yield return null;
            yield return null;

            Assert.IsTrue(interactor.BeginInteract(), "nobody in reach");
            yield return null;
            yield return null;
            for (int i = 0; presenter.IsShowing && i < 300; i++) { presenter.Advance(); yield return null; }
            Assert.IsFalse(presenter.IsShowing, "the talk never ended");
            yield return null;
            _save.Save();

            _save.Open(_file);
            Assert.IsTrue(_save.LoadedExistingSave);
            Assert.IsNotEmpty(npc.CompletionFlag, "nothing to know him by");
            Assert.IsTrue(_save.GetFlag(npc.CompletionFlag), "met, and forgotten by the load");
            string[] again = npc.Dialogue.RepeatLines;
            if (again != null && again.Length > 0)
                CollectionAssert.AreEqual(again, person.DialogueLines(_save.GetFlag(person.CompletionFlag)));
        }

        GameObject Spawn(string name)
        {
            var go = new GameObject(name);
            _spawned.Add(go);
            return go;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (var o in _spawned) if (o != null) Object.Destroy(o);
            _spawned.Clear();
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
