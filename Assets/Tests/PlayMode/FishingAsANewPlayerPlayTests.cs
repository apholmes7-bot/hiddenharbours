using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using HiddenHarbours.App;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;
using HiddenHarbours.World;
using HiddenHarbours.Tests.Support;
using Key = UnityEngine.InputSystem.Key;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// <b>Every kind of fishing a new game offers at St Peters, worked with a test keyboard and mouse</b> in the
    /// shipped scene: the shovel and the clams, a mussel bed, the rod from the dory, a pot set, hauled and worked,
    /// and the things he puts down. Only the walking is skipped: he is stood where the work is. Everything after
    /// that is a key or the mouse through the game's own reads.
    ///
    /// <para>The save is in memory. Pictures and film frames are written only when <c>HH_FISH_AUDIT</c> names a
    /// folder and there is a graphics device; the checks run without either.</para>
    /// </summary>
    public partial class FishingAsANewPlayerPlayTests
    {
        private const string StPeters = "StPeters", NineMileCreek = "NineMileCreek";
        private const string NineMileCreekId = "region.nine_mile_creek", StPetersId = "region.st_peters";
        private const string RodId = "tool.st_peters.rod", ShovelId = "tool.st_peters.shovel", BucketId = "container.st_peters.bucket";
        private const int ShotW = 1280, ShotH = 720;

        private readonly HashSet<GameObject> _resident = new HashSet<GameObject>();
        private readonly StringBuilder _log = new StringBuilder();
        private readonly List<string> _said = new List<string>();
        private Keyboard _keys;
        private Mouse _mouse;
        private InputSettings _savedSettings, _testSettings;
        private MemorySave _save;
        private Transform _player;
        private ControlSwitcher _switcher;
        private CarryHands _hands;
        private Camera _cam;
        private RenderTexture _rt;
        private string _out;
        private string _film;
        private int _filmFrame, _filmTick;
        private FishingState _rod;
        private int _caught, _sentBack;
        private bool _autoBindWas, _bedAnsweredWas;
        private static string _ownSave;   // the file this class made for itself, when it was given none
        // The canvases that live on between cases, as they were before a picture was taken of them.
        private Camera _words;
        private RenderTexture _wordsRt;
        private readonly List<(Canvas Canvas, int Order, int Layer, float Distance)> _overlays =
            new List<(Canvas, int, int, float)>();

        private sealed class MemorySave : ISaveService
        {
            public MemorySave(SaveData data) { Current = data; }
            public SaveData Current { get; }
            public bool GetFlag(string key)
            {
                foreach (SaveFlag f in Current.OnboardingFlags) if (f.Key == key) return f.Value;
                return false;
            }
            public void SetFlag(string key, bool value)
            {
                Current.OnboardingFlags.RemoveAll(f => f.Key == key);
                Current.OnboardingFlags.Add(new SaveFlag(key, value));
            }
            public void Save() { }
        }

        private void OnNotice(DevNotice n) { _said.Add(n.Text); Say("  he is told: " + n.Text); }
        private void OnVoice(InnerVoiceCue v) => Say($"  he thinks: {v.CueId} {v.Name}");
        private void OnCaught(FishCaught e) { _caught++; if (e.Fresh) _freshIntoAHold++; Say($"  into a hold{(e.Fresh ? ", fresh" : "")}: {e.Item}"); }
        private void OnShown(CatchShownInHand e) { _shownInHand++; Say($"  heard and seen as caught: {e.Item}"); }
        private int _freshIntoAHold, _shownInHand;
        private void OnHand(CatchLanded e) { _caught++; Say($"  into his hand: {e.Item}"); }
        private void OnBack(UnlicensedCatchReleased e) { _sentBack++; Say($"  went back, no licence: {e.Item}"); }
        private void OnRod(FishingStateChanged e)
        {
            if (e.State.Phase != _rod.Phase) Say($"  rod {_rod.Phase} -> {e.State.Phase} t {Time.time:0.0} {e.State.DisplayName} {e.State.WeightKg:0.00} kg");
            _rod = e.State;
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            foreach (GameObject go in PersistentRoots()) _resident.Add(go);
            // An unfocused editor drops key state; a runtime copy of the settings that ignores focus is put in
            // for this test only and taken out again after.
            _savedSettings = InputSystem.settings;
            _testSettings = Object.Instantiate(_savedSettings);
            _testSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            _testSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = _testSettings;
            _keys = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            _keys.MakeCurrent();
            _mouse.MakeCurrent();
            _out = System.Environment.GetEnvironmentVariable("HH_FISH_AUDIT");
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) _out = null;
            if (!string.IsNullOrEmpty(_out)) Directory.CreateDirectory(_out);
            _autoBindWas = NpcPotBoats.AutoBind;
            _bedAnsweredWas = RestSaveResponder.Installed;
            // Never the player's own file: with no redirect given, this class makes its own.
            if (SaveStore.ActivePath == SaveStore.DefaultPath)
            {
                _ownSave = Path.Combine(Application.temporaryCachePath, "fishing-as-a-new-player", "savegame.json");
                System.Environment.SetEnvironmentVariable(SaveStore.TestRunSaveVariable, _ownSave);
                foreach (SaveService running in Object.FindObjectsByType<SaveService>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    running.Open(SaveStore.ActivePath);   // one already up would write where it was opened
            }
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "this class never touches the player's save");
            CastActionClaim.Reset();
            EventBus.Subscribe<DevNotice>(OnNotice);
            EventBus.Subscribe<InnerVoiceCue>(OnVoice);
            EventBus.Subscribe<FishCaught>(OnCaught);
            EventBus.Subscribe<CatchLanded>(OnHand);
            EventBus.Subscribe<CatchShownInHand>(OnShown);
            EventBus.Subscribe<UnlicensedCatchReleased>(OnBack);
            EventBus.Subscribe<FishingStateChanged>(OnRod);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = 0f;
            NpcPotBoats.AutoBind = _autoBindWas;
            if (!_bedAnsweredWas) RestSaveResponder.Uninstall();
            CastActionClaim.Reset();
            EventBus.Unsubscribe<DevNotice>(OnNotice);
            EventBus.Unsubscribe<InnerVoiceCue>(OnVoice);
            EventBus.Unsubscribe<FishCaught>(OnCaught);
            EventBus.Unsubscribe<CatchLanded>(OnHand);
            EventBus.Unsubscribe<CatchShownInHand>(OnShown);
            EventBus.Unsubscribe<UnlicensedCatchReleased>(OnBack);
            EventBus.Unsubscribe<FishingStateChanged>(OnRod);
            if (!string.IsNullOrEmpty(_out))
                File.WriteAllText(Path.Combine(_out, TestContext.CurrentContext.Test.Name.Replace("\"", "") + ".txt"), _log.ToString());
            _log.Clear(); _said.Clear(); _film = null; _rod = default; _caught = _sentBack = _freshIntoAHold = _shownInHand = 0;
            foreach ((Canvas canvas, int order, int layer, float distance) in _overlays)
            {
                if (canvas == null) continue;
                canvas.worldCamera = null;
                canvas.planeDistance = distance;
                canvas.sortingLayerID = layer;
                canvas.sortingOrder = order;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }
            _overlays.Clear();
            if (_cam != null) _cam.targetTexture = null;
            if (_words != null) Object.Destroy(_words.gameObject);
            if (_wordsRt != null) { _wordsRt.Release(); Object.Destroy(_wordsRt); _wordsRt = null; }
            if (_rt != null) { _rt.Release(); Object.Destroy(_rt); _rt = null; }
            _cam = null; _player = null; _switcher = null; _hands = null;
            PutThePadAway();
            InputSystem.RemoveDevice(_keys);
            InputSystem.RemoveDevice(_mouse);
            InputSystem.settings = _savedSettings;
            Object.Destroy(_testSettings);
            GameServices.PendingArrivalKey = null;
            Scene clean = SceneManager.CreateScene("FishingCleanup" + Time.frameCount);
            SceneManager.SetActiveScene(clean);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s.IsValid() && s != clean && !s.name.StartsWith("InitTestScene")) yield return SceneSettle.Unload(s);
            }
            foreach (GameObject go in PersistentRoots())
                if (go != null && !_resident.Contains(go)) Object.DestroyImmediate(go);
            _resident.Clear();
            ShoppingBagContents.Clear();
            TasksNoteFold.Reset();   // his keys and clicks may have folded the note
            QuestNoteFootprint.Reset();
            InteractVerb.Reset();   // a list left open would take the next case's first press
            InteractionGate.Reset();
            GameServices.Reset();
            // A redirect this class made stays for the rest of the run: the quit writes too.
            if (_ownSave != null && File.Exists(_ownSave)) File.Delete(_ownSave);
            LogAssert.ignoreFailingMessages = false;
            yield return null;
        }

        private static GameObject[] PersistentRoots()
        {
            var probe = new GameObject("__probe");
            Object.DontDestroyOnLoad(probe);
            Scene s = probe.scene;
            Object.DestroyImmediate(probe);
            return s.IsValid() ? s.GetRootGameObjects() : new GameObject[0];
        }

        // ---- the days ---------------------------------------------------------------------------------

        /// <summary>The first morning ashore, his boat still broken on the slip.</summary>
        [UnityTest, Timeout(300_000)]
        public IEnumerator TheFirstMorning_ClamsMusselsAndTheRodInHisHand()
        {
            yield return Begin(onTheSlip: true);
            Say($"new game: gear {string.Join(", ", _save.Current.OwnedGear)}; pots {string.Join(", ", _save.Current.PotStock.Select(p => p.TrapDefId + " x" + p.Count))}; " +
                $"bait {string.Join(", ", _save.Current.BaitStock.Select(b => b.BaitId + " x" + b.Count))}; money {GameServices.Wallet.Money}");

            // The rod and the bucket stand by the landing; one goes in each hand.
            CarriableTool rod = Thing<CarriableTool>(RodId), shovel = Thing<CarriableTool>(ShovelId);
            var bucket = Thing<CarriableBucket>(BucketId);
            yield return Shoot("01-the-things-by-the-landing", rod.WorldPosition);
            yield return PickUp(rod.Id, rod.WorldPosition);
            yield return PickUp(bucket.Id, bucket.WorldPosition);
            Say($"hands: {Held()}");
            Assert.IsTrue(_hands.Slots.Holds(HandLoad.Tool) && _hands.Slots.Holds(HandLoad.Container), "a rod in one hand and a bucket in the other");
            yield return Shoot("02-rod-and-bucket", _player.position);

            // From the pier with the rod.
            Rect deck = StPetersWharf.WholeFootprint();
            yield return StandAt(new Vector2(deck.xMax - StPetersLandingLayout.StandingInset, deck.yMax - StPetersLandingLayout.StandingInset));
            FishingController rig = Object.FindFirstObjectByType<FishingController>(FindObjectsInactive.Exclude);
            Say($"on the pier with the rod: something reads the cast {rig != null}");
            yield return Flick(Vector2.up);
            yield return Frames(30);
            Say($"after a flick from the pier: {_rod.Phase}");
            yield return Shoot("03-casting-from-the-pier", _player.position);

            // Both put down where he stands, then taken up again.
            Vector2 lawn = new Vector2(StPetersBuilder.StartSpawnPos.x, StPetersBuilder.StartSpawnPos.y - 1.2f);
            yield return StandAt(lawn);
            yield return Tap(Key.E);
            yield return Frames(40);
            Say($"one press with both hands full: hands {Held()}");
            yield return Tap(Key.E);
            yield return Frames(40);
            Say($"a second press: hands {Held()}");
            yield return Shoot("04-put-down", _player.position);
            while (_hands.Slots.FirstOf(HandLoad.Tool) != null || _hands.Slots.FirstOf(HandLoad.Container) != null)
                Assert.AreEqual(CarryRefusal.None, _hands.TryPlace(), "what he holds goes down on the grass");

            // Clams.
            yield return PickUp(shovel.Id, shovel.WorldPosition);
            yield return PickUp(bucket.Id, bucket.WorldPosition);
            ClamDig[] holes = Holes();
            yield return GoToWater(t => holes.Count(h => GameServices.TidalTerrain.ElevationAt(h.SpotPos) > GameServices.Environment.WaterLevelAt(t)) >= 3);
            holes = holes.Where(h => h.IsExposedNow() && !h.Consumed).ToArray();
            Say($"holes bare now: {holes.Length} of {Holes().Length}");
            yield return StandAt(holes[0].SpotPos);
            yield return Shoot("05-at-a-clam-hole", holes[0].SpotPos);
            yield return Tap(Key.E);
            yield return Frames(90);
            Say($"dug without a licence: back {_sentBack}, kept {_caught}, hole spent {holes[0].Consumed}, hands {Held()}");
            Assert.AreEqual(1, _sentBack, "no licence: the first clam goes back, in words");
            yield return Shoot("06-dug-no-licence", _player.position);

            GameServices.Licenses.Grant("license.clam");
            for (int i = 1; i < 3; i++)
            {
                yield return StandAt(holes[i].SpotPos);
                yield return Tap(Key.E);
                yield return Frames(20);
                if (i == 1) yield return Shoot("07-a-clam-in-hand", _player.position);
                Say($"dug {i}: hands {Held()}, slung {(_hands.Slung != null ? _hands.Slung.DefId : "nothing")}, candidate {InteractVerb.CurrentCandidateId}");
                yield return Frames(60);
                yield return Tap(Key.E);
                yield return Frames(40);
                Say($"  then E again: bucket {bucket.UsedUnits}, belt pail {GameServices.PlayerHold?.UsedUnits}, hands {Held()}");
            }
            Assert.AreEqual(2, bucket.UsedUnits + (GameServices.PlayerHold?.UsedUnits ?? 0) + (_hands.Slots.Holds(HandLoad.Catch) ? 1 : 0),
                            "two clams dug, two clams held somewhere");
            yield return Shoot("08-clams-in-the-bucket", _player.position);

            // Mussels.
            PickingBedSite bed = Object.FindObjectsByType<PickingBedSite>(FindObjectsSortMode.None).OrderBy(b => b.Id).First(b => b.Id.Contains("mussel"));
            yield return GoToWater(_ => bed.IsUncoveredNow(), step: true);
            int had = Everything(bucket);
            yield return StandAt((Vector2)bed.transform.position + Vector2.down * 0.5f);
            Say($"at the mussels, hands {Held()}, candidate {InteractVerb.CurrentCandidateId}");
            yield return Shoot("09-at-the-mussels", bed.transform.position);
            for (int i = 0; i < 6; i++) { yield return Tap(Key.E); yield return Frames(45); Say($"  E {i + 1}: hands {Held()}, bucket {bucket.UsedUnits}, candidate {InteractVerb.CurrentCandidateId}"); }
            yield return Shoot("10-mussels-picked", _player.position);
            Say($"held in all {had} -> {Everything(bucket)}");
            Assert.Greater(Everything(bucket), had, "the bed gives with a bucket and a shovel in his hands");
        }

        /// <summary>The dory mended and afloat: the rod from her deck, and what becomes of the fish.</summary>
        [UnityTest, Timeout(300_000)]
        public IEnumerator FromTheDory_ACastAStrikeAndAFish()
        {
            yield return Begin(onTheSlip: false);
            GameServices.Licenses.Grant("license.cod");
            CarriableTool rod = Thing<CarriableTool>(RodId);
            yield return PickUp(rod.Id, rod.WorldPosition);
            yield return BoardHer();
            Say($"aboard: mode {_switcher.Mode}, hands {Held()}, deck {GameObject.Find("Dory").transform.position}");
            yield return Shoot("20-aboard-with-the-rod", _player.position);
            var hold = GameObject.Find("Dory").GetComponent<ShipHold>();
            int landed = 0;
            for (int cast = 0; cast < 10 && landed < 2; cast++)
            {
                if (landed == 0 && cast == 0) Film("rod");
                int before = hold.UsedUnits;
                yield return FishOnce(cast % 2 == 0 ? new Vector2(1f, -0.6f) : new Vector2(1f, 0.6f), landed == 0);
                if (hold.UsedUnits > before) { landed++; yield return Shoot("21-landed-" + landed, _player.position); }
                Say($"cast {cast + 1}: hold {before} -> {hold.UsedUnits} of {hold.CapacityUnits}, hands {Held()}");
                if (landed == 1 || cast == 3) StopFilm();
            }
            Assert.AreEqual(2, landed, "a second fish after the first, within ten casts");

            // The rod goes down on her deck and he takes it up again.
            yield return Tap(Key.E);
            yield return Frames(60);
            Say($"E on her deck with the rod: mode {_switcher.Mode}, hands {Held()}, rod at {rod.WorldPosition}, candidate {InteractVerb.CurrentCandidateId}");
            yield return Shoot("22-rod-down-on-deck", _player.position);
        }

        /// <summary>The one pot a new game gives him, and then a lobster pot worked from set to set again.</summary>
        [UnityTest, Timeout(300_000)]
        public IEnumerator FromTheDory_APotSetHauledAndWorked()
        {
            yield return Begin(onTheSlip: false);
            yield return BoardHer();
            yield return PutHerInDeepWater();

            // As he starts: one crab pot with fish scrap for it, and herring.
            TasksNoteMode note = TasksNoteFold.Mode;
            yield return Tap(Key.T);
            yield return Frames(20);
            Say($"T with the new game's kit: pots down {_save.Current.PlacedTraps.Count}");
            Assert.AreEqual(1, _save.Current.PlacedTraps.Count, "the pot he was given can be set at once");
            Assert.AreEqual(note, TasksNoteFold.Mode, "and the same press leaves the tasks note alone");
            Assert.AreEqual("trap.crab", _save.Current.PlacedTraps[0].TrapDefId);
            yield return Shoot("30-crab-pot-set", _player.position);
            yield return WorkAPot("crab", 1f);

            // A lobster pot, with the paper to keep what is in it.
            GameServices.Licenses.Grant("license.lobster");
            PotLocker.AddOwned(_save.Current, "trap.lobster", 1);
            _fishingSpot += Vector2.right * 25f;   // clear of the crab pot, which the haul key would pick first
            yield return HoldHerStill();
            yield return Tap(Key.T);
            yield return Frames(20);
            Say($"T with a lobster pot: pots down {string.Join(", ", _save.Current.PlacedTraps.Select(p => p.TrapDefId))}");
            yield return WorkAPot("lobster", 2f);
        }

        /// <summary>The last of the bait is in the pot he hauls: she is worked, put away empty and never in his way.
        /// The one short case that also runs where nobody has set a save apart, if none is there to be hurt.</summary>
        [UnityTest, Timeout(300_000)]
        public IEnumerator FromTheDory_WithNoBaitLeft_ThePotIsPutAwayEmpty()
        {
            yield return Begin(onTheSlip: false);
            yield return BoardHer();
            yield return PutHerInDeepWater();
            _save.Current.BaitStock.RemoveAll(b => b.BaitId == "bait.fish_scrap");
            _save.Current.BaitStock.Add(new BaitStock("bait.fish_scrap", 1));
            yield return Tap(Key.T);
            yield return Frames(20);
            Assert.AreEqual(1, _save.Current.PlacedTraps.Count);
            yield return WorkAPot("crab-no-bait", 1f, baitAboard: false);
            Assert.AreEqual(0, _save.Current.PlacedTraps.Count);
            Assert.IsTrue(_said.Any(s => s.Contains("fish scrap")), "which bait is missing, by name");
            _save.Current.BaitStock.Add(new BaitStock("bait.fish_scrap", 1));
            yield return Tap(Key.T);
            yield return Frames(20);
            Assert.AreEqual(1, _save.Current.PlacedTraps.Count, "and with bait she can be set again");
        }

        /// <summary>A rod set down at one harbour stays at that harbour.</summary>
        [UnityTest, Timeout(300_000)]
        public IEnumerator ARodLeftAtTheCreek_IsNotAlsoAtStPeters()
        {
            yield return Begin(onTheSlip: false);
            CarriableTool rod = Thing<CarriableTool>(RodId);
            yield return PickUp(rod.Id, rod.WorldPosition);
            yield return TravelTo(NineMileCreekId, NineMileCreek);
            // On dry ground anywhere there: the set-down reads the ground under his feet.
            _hands.transform.position = GroundNear(_player.position);
            Physics2D.SyncTransforms();
            Assert.AreEqual(CarryRefusal.None, _hands.TryPlace(), "set down at the creek");
            Assert.AreEqual(NineMileCreek, rod.gameObject.scene.name, "it is the creek's now");
            Assert.IsTrue(rod.gameObject.activeInHierarchy);
            yield return TravelTo(StPetersId, StPeters);
            Say($"back at St Peters: the rod is showing {rod.gameObject.activeInHierarchy} in {rod.gameObject.scene.name}");
            Assert.IsFalse(rod.gameObject.activeInHierarchy, "and is not lying at the same spot on St Peters");
            yield return TravelTo(NineMileCreekId, NineMileCreek);
            Assert.IsTrue(rod.gameObject.activeInHierarchy, "he finds it where he left it");
        }

        /// <summary>Aboard the island's lobster boat with his rod he casts as from any deck, without a word about it,
        /// whether or not his own boat is in this harbour; and her wheel stays hers.</summary>
        [UnityTest, Timeout(300_000)]
        public IEnumerator AboardMoniquesBoat_HeCastsAsFromAnyDeck()
        {
            yield return Begin(onTheSlip: false);
            CarriableTool rod = Thing<CarriableTool>(RodId);
            yield return PickUp(rod.Id, rod.WorldPosition);
            float dayLength = GameServices.Config.SecondsPerDay;
            GameServices.Clock.SeekTo(dayLength * (1.0 + 5.6 / 24.0));
            yield return Frames(60);
            NpcPotDayDef def = AssetDatabase.LoadAssetAtPath<NpcPotDayDef>(StPetersLayerRefresh.MoniqueDayPath);
            NpcPotBoats boats = Object.FindFirstObjectByType<NpcPotBoats>();
            Assert.IsNotNull(boats, "her boat is worked by the island's pot boats");
            NpcPotBoats.AutoBind = true;   // held off for the other cases; the game always has it on
            yield return Frames(60);
            Assert.IsTrue(GameServices.CrewAboard.SignOnPlayer(def.OwnerId, SavePlayerKeys.Local).Allowed);
            yield return StandAt(def.LandingRoute[0]);
            NpcPotBoatPose pose = default;
            MooredBoat hull = null;
            NpcPotBoatStage seen = (NpcPotBoatStage)(-1);
            for (double hour = 3.0; hour < 7.0; hour += 0.05)
            {
                GameServices.Clock.SeekTo(dayLength * (1.0 + hour / 24.0));
                yield return Frames(2);
                boats.TryGetBoat(def.Id, out _, out hull, out pose);
                if (pose.Stage != seen) { seen = pose.Stage; Say($"  {hour:0.00} h: {seen}"); }
                if (pose.Stage == NpcPotBoatStage.AtBerth) break;
            }
            yield return Frames(10);
            Say($"at her berth: the key offers {InteractVerb.CurrentCandidateId}");
            yield return Shoot("40-at-her-berth", _player.position);
            yield return Tap(Key.E);
            Assert.IsTrue(InteractChooser.IsOpen, "with the rod in his hand the press asks: aboard, or set it down here");
            Assert.AreEqual(2, InteractChooser.Rows.Count);
            StringAssert.Contains("down", InteractChooser.Rows[1].Label, "and setting it down is one of the two");
            yield return Shoot("40b-aboard-or-down", _player.position);
            yield return Tap(Key.E);
            yield return Frames(200);
            boats.TryGetBoat(def.Id, out _, out hull, out pose);
            Say($"after E: stage {pose.Stage}, he is {Vector2.Distance(_player.position, hull.transform.position):0.0} m from her middle, hands {Held()}");
            Assert.IsTrue(CarriedItem.InHand(rod.DefId), "he took his rod with him");
            yield return Shoot("41-aboard-her", _player.position);

            DevFishingInput his = Object.FindObjectsByType<DevFishingInput>(FindObjectsSortMode.None).Single();
            Assert.IsNotNull(his.GetComponent<ShipHold>(), "the keys are on his own boat, here in this harbour");
            yield return CastsFromHer("with his own boat here", his.GetComponent<ShipHold>());
            his.gameObject.SetActive(false);   // what the travel code does to a boat lying in another harbour
            EventBus.Publish(new CarriedAboardChanged(true));
            yield return Frames(3);
            yield return CastsFromHer("with his own boat away", his.GetComponent<ShipHold>());
        }

        private IEnumerator CastsFromHer(string when, ShipHold hisHold)
        {
            _said.Clear();
            int stowed = hisHold.UsedUnits;
            bool wet = false;
            foreach (Vector2 way in new[] { Vector2.up, Vector2.down, Vector2.right, Vector2.left })
            {
                yield return Flick(way);
                yield return Frames(30);
                wet = _rod.Phase != FishingPhase.Idle;
                Say($"{when}: cast {way}: {_rod.Phase}");
                if (wet) break;
            }
            Assert.IsTrue(wet, $"{when}: the line goes out");
            Assert.AreEqual(1, Object.FindObjectsByType<FishingController>(FindObjectsSortMode.None).Count(f => f.Phase != FishingPhase.Idle),
                            $"{when}: one line, not two");
            yield return Shoot("42-casting-from-her " + when, _player.position);
            yield return PlayItOut();
            Say($"{when}: in the end {_rod.Phase}, hands {Held()}, said: {string.Join(" | ", _said)}");
            Assert.IsEmpty(_said.Where(s => s.Contains("asting")), $"{when}: nobody says he may not");
            Assert.AreEqual(stowed, hisHold.UsedUnits, $"{when}: nothing flies into his own boat's hold");
            Assert.IsNull(GameServices.Helm.PilotedHull, "and nobody gave him her wheel");
        }

        // ---- the work ---------------------------------------------------------------------------------

        private IEnumerator WorkAPot(string name, float days, bool baitAboard = true)
        {
            GameServices.Clock.SeekTo(GameServices.Clock.TotalSeconds + days * GameServices.Config.SecondsPerDay);
            yield return Frames(30);
            yield return HoldHerStill();
            Say($"-- {name}: {days} days on, hour {GameServices.Clock.HourOfDay:0.0}");
            Film("pot-" + name);
            yield return Tap(Key.H);
            var haul = Object.FindFirstObjectByType<TrapHaulController>();
            Say($"H: hauling {haul.IsHauling}");
            float began = Time.time;
            Hold(Key.Space);
            for (int i = 0; haul.IsHauling && Time.time < began + 90f; i++)
            {
                Hold(Key.Space);
                if (i == 40) yield return Shoot($"31-{name}-hauling", _player.position);
                yield return null;
            }
            Hold();
            yield return Frames(10);
            PotDeckWorkController deck = Object.FindFirstObjectByType<PotDeckWorkController>();
            DeckPot pot = deck != null ? deck.Pot : null;
            Say($"hauled in {Time.time - began:0.0} s of holding Space; pot aboard {pot != null}; in her: " +
                (pot == null ? "nothing" : string.Join(", ", pot.Animals.Select(a => $"{a.Item.DisplayName} {a.SizeMm:0} mm keeper {a.Keeper} berried {a.Berried} fate {a.Fate}"))));
            yield return Shoot($"32-{name}-aboard", _player.position);
            Assert.IsNotNull(pot, $"the {name} pot comes aboard");
            Assert.Greater(pot.Animals.Count, 0, "with something in her");
            began = Time.time;
            // Beside her: her place on his deck is data. He stands there and works; nothing calls him away from it.
            _player.GetComponent<DeckWalkController>().SnapTo(pot.Def.PotDeckOffset);
            yield return Frames(5);
            for (int n = 0; n < 40 && deck.HasPotAboard && !pot.ReadyToSet; n++)
            {
                PotDeckWorkController.DeckVerb verb = deck.ResolveVerb();
                Assert.AreNotEqual(PotDeckWorkController.DeckVerb.None, verb, "there is always work in reach from beside her");
                // A person's hand: down until the thing is done, or a second at most, then up a moment.
                int before = Done(pot);
                float pressed = Time.time;
                while (Time.time < pressed + 1f && deck.HasPotAboard && Done(pot) == before) { Hold(Key.Space); yield return null; }
                Hold();
                Say($"  held Space {Time.time - pressed:0.00} s ({verb}): in her {pot.InPotCount}, on deck {pot.OnDeckCount}, banded {pot.BandedCount}, back {pot.ReturnedCount}, baited {pot.Baited}");
                yield return Frames(6);
                if (n == 0) yield return Shoot($"33-{name}-picking", _player.position);
                if (pot.OnDeckCount == 2 && pot.InPotCount == 0) yield return Shoot($"33-{name}-keepers", _player.position);
            }
            Say($"worked in {Time.time - began:0.0} s; ready to set {pot.ReadyToSet}");
            yield return Shoot($"34-{name}-worked", _player.position);
            if (!baitAboard)
            {
                StopFilm();
                Assert.IsFalse(deck.HasPotAboard, "no bait for her: she is put away");
                yield break;
            }
            int down = _save.Current.PlacedTraps.Count;
            yield return Tap(Key.T);
            yield return Frames(30);
            Say($"T again: pots down {down} -> {_save.Current.PlacedTraps.Count}, aboard {deck.HasPotAboard}");
            StopFilm();
            Assert.IsFalse(deck.HasPotAboard, $"the {name} pot goes back over");
        }

        private static int Done(DeckPot pot) =>
            pot.InPotCount * 1000 + pot.OnDeckCount * 100 + pot.BandedCount * 10 + (pot.Baited ? 1 : 0);

        /// <summary>One cast played as a person plays it: wind back, flick, wait, strike on the take, hold while the
        /// line is easy and let go while it is hard, leaning away from her run.</summary>
        private IEnumerator FishOnce(Vector2 toward, bool pictures)
        {
            yield return Flick(toward);
            yield return PlayItOut(pictures);
        }

        private IEnumerator PlayItOut(bool pictures = false)
        {
            float until = Time.time + 90f;
            bool held = false, shotWait = false, shotFight = false;
            while (Time.time < until)
            {
                Vector2 at = _player.position;
                switch (_rod.Phase)
                {
                    case FishingPhase.Waiting:
                        held = false;
                        if (pictures && !shotWait) { shotWait = true; yield return Shoot("23-waiting", at); }
                        break;
                    case FishingPhase.Bite:
                        held = !held;
                        break;
                    case FishingPhase.FightDeep:
                    case FishingPhase.FightSurface:
                    case FishingPhase.Fighting:
                        held = _rod.Tension01 < (held ? 0.7f : 0.35f);
                        if (pictures && !shotFight && _rod.Landing01 > 0.4f) { shotFight = true; yield return Shoot("24-fighting", at); }
                        break;
                    case FishingPhase.Idle:
                        Point(at, false);
                        yield return Frames(20);
                        yield break;
                    default: held = false; break;
                }
                Point(at - new Vector2(_rod.FishRunDirX, _rod.FishRunDirY) * 3f, held);
                yield return null;
            }
            Say("  ninety seconds and still at it");
            Point(_player.position, false);
        }

        private IEnumerator Flick(Vector2 toward)
        {
            toward.Normalize();
            for (int i = 0; i <= 20; i++) { Point((Vector2)_player.position - toward * (3.5f * i / 20f), true); yield return null; }
            for (int i = 0; i <= 8; i++) { Point((Vector2)_player.position + toward * Mathf.Lerp(-3.5f, 3f, i / 8f), true); yield return null; }
            Point((Vector2)_player.position + toward * 3f, false);
            yield return Frames(3);
        }

        // ---- the hands on the keys --------------------------------------------------------------------

        private void Hold(params Key[] held)
        {
            if (_onPad) { PadKeys(held); return; }   // the same journey with a gamepad: see the Pad half
            InputSystem.QueueStateEvent(_keys, held.Length == 0 ? new KeyboardState() : new KeyboardState(held));
        }

        private void Point(Vector2 world, bool pressed)
        {
            if (_onPad) { PadRod(world, pressed); return; }
            Vector2 screen = Camera.main.WorldToScreenPoint(world);
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = screen }.WithButton(MouseButton.Left, pressed));
        }

        private IEnumerator Tap(Key key)
        {
            Hold(key);
            yield return Frames(2);
            Hold();
            yield return Frames(2);
        }

        private IEnumerator PickUp(string id, Vector2 at)
        {
            yield return StandAt(at + Vector2.down * 0.4f);
            string offered = InteractVerb.CurrentCandidateId;
            yield return TapAndSee();
            yield return Frames(30);
            Say($"E at {id}: the key offered {offered}; hands {Held()}");
        }

        // ---- the world --------------------------------------------------------------------------------

        private IEnumerator Begin(bool onTheSlip)
        {
            LogAssert.ignoreFailingMessages = true;   // the region logs decor complaints of its own

            yield return SceneSettle.Load(StPeters, LoadSceneMode.Single);
            yield return Frames(4);
            foreach (ArrivalOpening o in Object.FindObjectsByType<ArrivalOpening>(FindObjectsInactive.Include, FindObjectsSortMode.None)) o.enabled = false;
            GameServices.OpeningCinematicRunning = false;
            Resources.Load<FishSpeciesLibrary>("FishSpeciesLibrary").RegisterAll();   // an earlier class may have emptied it
            GameServices.CatchFactory ??= new SpeciesCatchItemFactory();   // and an earlier case's reset clears this: no freezer opens without it
            _save = new MemorySave(SaveMigration.NewGame());
            if (onTheSlip) SlipDoryStory.BeginForNewGame(_save);
            else
            {
                if (!_save.Current.OwnedBoats.Contains("boat.dory")) _save.Current.OwnedBoats.Add("boat.dory");
                _save.Current.RepairedBoats.Add("boat.dory");
            }
            GameServices.Save = _save;
            // An earlier case may have cleared the services: put his licence wallet back, or nothing is gated.
            LicenseService licences = Object.FindFirstObjectByType<LicenseService>();
            if (licences == null) licences = new GameObject("Licences").AddComponent<LicenseService>();
            licences.Register();
            licences.ReloadFromSave();   // a new player holds none, whatever an earlier case was granted
            RestSaveResponder.Install();   // the bed is answered, even if an earlier class took that away
            ShellFlow.Reset();
            InteractionGate.Reset();
            EventBus.Publish(new GameLoaded());
            yield return Frames(10);
            HiddenHarbours.UI.TitleScreen.CloseIfOpen();
            ShellFlow.Reset();
            GameServices.Clock.SeekTo(10.0 / 24.0 * GameServices.Config.SecondsPerDay);
            GameServices.Clock.IsPaused = false;
            _player = GameServices.PlayerTransform;
            _switcher = Object.FindFirstObjectByType<ControlSwitcher>();
            _hands = Object.FindFirstObjectByType<CarryHands>();
            Time.captureDeltaTime = 1f / 30f;
            yield return TakeTheCamera();
            yield return Frames(30);
            Hold(Key.F12);
            yield return null;
            bool lands = _keys.f12Key.isPressed;
            Hold();
            yield return null;
            if (!lands) Assert.Ignore("SKIPPED: this editor drops the test keyboard's state, so nothing here would be a key press.");
            if (_wantsPad) TakeThePad();
        }

        private IEnumerator TakeTheCamera()
        {
            if (string.IsNullOrEmpty(_out)) yield break;
            CameraFollow follow = Object.FindFirstObjectByType<CameraFollow>();
            _cam = follow.GetComponent<Camera>();
            _rt = new RenderTexture(ShotW, ShotH, 24, RenderTextureFormat.ARGB32);
            _rt.Create();
            _cam.targetTexture = _rt;
            // What lies over the screen gets a camera of its own, drawn after the world's: in the world's camera the
            // water would mirror it, as it never does in play.
            _words = new GameObject("WordsCamera").AddComponent<Camera>();
            _words.enabled = false;
            _words.orthographic = true;
            _words.transform.position = new Vector3(50000f, 50000f, -10f);
            _words.nearClipPlane = 0.1f;
            _words.farClipPlane = 5f;
            _words.clearFlags = CameraClearFlags.SolidColor;
            _words.backgroundColor = Color.clear;
            _wordsRt = new RenderTexture(ShotW, ShotH, 24, RenderTextureFormat.ARGB32);
            _wordsRt.Create();
            _words.targetTexture = _wordsRt;
            int top = SortingLayer.layers[SortingLayer.layers.Length - 1].id;
            foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                int order = c.sortingOrder;
                _overlays.Add((c, order, c.sortingLayerID, c.planeDistance));
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = _words;
                c.planeDistance = 1f;
                c.sortingLayerID = top;
                c.sortingOrder = Mathf.Min(32000, 30000 + order);
            }
        }

        private IEnumerator BoardHer()
        {
            Rect deck = StPetersWharf.WholeFootprint();
            GameObject dory = GameObject.Find("Dory");
            Assert.IsNotNull(dory, "his dory is afloat");
            Say($"the dory lies at {dory.transform.position}; water {GameServices.Environment.WaterLevelAt(GameServices.Clock.TotalSeconds):0.00}");
            yield return StandAt(new Vector2(deck.xMax - StPetersLandingLayout.StandingInset, deck.yMax - StPetersLandingLayout.StandingInset));
            yield return Tap(Key.E);
            float until = Time.time + 60f;
            while (_switcher.Mode != ControlMode.OnDeck && Time.time < until) yield return null;
            Assert.AreEqual(ControlMode.OnDeck, _switcher.Mode, "one press at the pier head and he is aboard");
            yield return Frames(40);
        }

        private IEnumerator PutHerInDeepWater()
        {
            Transform dory = GameObject.Find("Dory").transform;
            Vector2 from = dory.position;
            for (float r = 0f; r < 300f; r += 5f)
                for (int k = 0; k < 24; k++)
                {
                    float a = k * Mathf.PI / 12f;
                    Vector2 p = from + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    if (GameServices.TidalTerrain.ElevationAt(p) > -6f || GameServices.TidalTerrain.ElevationAt(p) < -15f) continue;
                    _fishingSpot = p;
                    yield return HoldHerStill();
                    Say($"she lies at {p}, ground {GameServices.TidalTerrain.ElevationAt(p):0.0}");
                    yield break;
                }
            Assert.Fail("no water of six metres near St Peters");
        }

        private Vector2 _fishingSpot;

        private IEnumerator HoldHerStill()
        {
            Transform dory = GameObject.Find("Dory").transform;
            dory.position = new Vector3(_fishingSpot.x, _fishingSpot.y, dory.position.z);
            var body = dory.GetComponent<Rigidbody2D>();
            body.position = _fishingSpot;
            body.linearVelocity = Vector2.zero;
            yield return Frames(20);
        }

        private IEnumerator TravelTo(string regionId, string sceneName)
        {
            RegionDef destination = AssetDatabase.FindAssets("t:RegionDef")
                .Select(g => AssetDatabase.LoadAssetAtPath<RegionDef>(AssetDatabase.GUIDToAssetPath(g))).First(r => r.Id == regionId);
            Assert.IsTrue(Object.FindFirstObjectByType<RegionSceneLoader>().Travel(destination), "he travels to " + regionId);
            float until = Time.realtimeSinceStartup + 240f;
            while (SceneManager.GetActiveScene().name != sceneName && Time.realtimeSinceStartup < until) yield return null;
            Assert.AreEqual(sceneName, SceneManager.GetActiveScene().name);
            yield return Frames(60);
        }

        private static Vector2 GroundNear(Vector2 from)
        {
            for (float r = 0f; r < 300f; r += 3f)
                for (int k = 0; k < 24; k++)
                {
                    Vector2 p = from + new Vector2(Mathf.Cos(k * Mathf.PI / 12f), Mathf.Sin(k * Mathf.PI / 12f)) * r;
                    if (TidalWalkability.IsWalkableNow(p) && GameServices.TidalTerrain.ElevationAt(p) > 3f) return p;
                }
            Assert.Fail("no dry ground");
            return from;
        }

        /// <summary>On to the next hour of daylight when the water suits.</summary>
        private IEnumerator GoToWater(System.Func<double, bool> suits, bool step = false)
        {
            double hour = GameServices.Config.SecondsPerDay / 24.0, now = GameServices.Clock.TotalSeconds;
            for (int i = 0; i < 24 * 4 * 6; i++)
            {
                double t = now + i * hour / 4.0, h = t / hour % 24.0;
                if (h < 7.0 || h > 18.0) continue;
                if (step) GameServices.Clock.SeekTo(t);
                if (!suits(t)) continue;
                GameServices.Clock.SeekTo(t);
                yield return Frames(20);
                Say($"-- day {GameServices.Clock.DayIndex + 1}, {GameServices.Clock.HourOfDay:0.0} h, water {GameServices.Environment.WaterLevelAt(t):0.00}");
                yield break;
            }
            Assert.Fail("no such water in six days");
        }

        private IEnumerator StandAt(Vector2 at)
        {
            _player.position = new Vector3(at.x, at.y, _player.position.z);
            var body = _player.GetComponent<Rigidbody2D>();
            if (body != null) { body.position = at; body.linearVelocity = Vector2.zero; }
            Physics2D.SyncTransforms();
            yield return Frames(25);
        }

        private static ClamDig[] Holes() => Object.FindObjectsByType<ClamDig>(FindObjectsSortMode.None).OrderBy(h => h.Id).ToArray();

        private static T Thing<T>(string id) where T : Component, IInteractable
        {
            T found = Object.FindObjectsByType<T>(FindObjectsSortMode.None).FirstOrDefault(t => t.Id == id);
            Assert.IsNotNull(found, $"a new game stands {id} on St Peters");
            return found;
        }

        private int Everything(CarriableBucket bucket) =>
            bucket.UsedUnits + (GameServices.PlayerHold?.UsedUnits ?? 0) + (_hands.Slots.Holds(HandLoad.Catch) ? 1 : 0);

        private string Held()
        {
            string One(ICarriable c) => c == null ? "-" : c.DefId;
            return $"[left {One(_hands.Slots.Left)}, right {One(_hands.Slots.Right)}]";
        }

        private static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

        // ---- pictures ---------------------------------------------------------------------------------

        private IEnumerator Shoot(string name, Vector2 _)
        {
            if (_rt == null) yield break;
            yield return null;
            File.WriteAllBytes(Path.Combine(_out, name + ".png"), Grab(false));
            Say($"[{name}] view {_cam.transform.position} {_cam.orthographicSize * 2f:0.0} m tall; he is at {(Vector2)_player.position}");
        }

        private byte[] Grab(bool jpg)
        {
            var tex = new Texture2D(ShotW, ShotH, TextureFormat.RGB24, false);
            tex.SetPixels32(Shot());
            tex.Apply();
            byte[] bytes = jpg ? tex.EncodeToJPG(88) : tex.EncodeToPNG();
            Object.Destroy(tex);
            return bytes;
        }

        // The picture as it stands now.
        private Color32[] Shot()
        {
            float tall = _cam.orthographicSize;
            Vector3 eye = _cam.transform.position;
            var snap = _close > 0f ? _cam.GetComponent("PixelPerfectCamera") as Behaviour : null;   // it sets its own size
            bool snaps = snap != null && snap.enabled;
            if (_close > 0f)
            {
                if (snaps) snap.enabled = false;
                Transform of = _filmOf != null ? _filmOf : _player;
                _cam.orthographicSize = _close * 0.5f;
                _cam.transform.position = new Vector3(of.position.x, of.position.y + _close * 0.2f, eye.z);
            }
            SortingGroup.UpdateAllSortingGroups();   // the engine does this after LateUpdate, just before the game draws
            _cam.Render();   // an unattended editor draws no frames of its own
            _words.Render();
            if (snaps) snap.enabled = true;
            _cam.orthographicSize = tall;
            _cam.transform.position = eye;
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = _rt;
            var tex = new Texture2D(ShotW, ShotH, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, ShotW, ShotH), 0, 0);
            RenderTexture.active = _wordsRt;
            var over = new Texture2D(ShotW, ShotH, TextureFormat.RGBA32, false);
            over.ReadPixels(new Rect(0, 0, ShotW, ShotH), 0, 0);
            Color32[] words = over.GetPixels32(), world = tex.GetPixels32();
            for (int i = 0; i < words.Length; i++)
            {
                Color32 w = words[i];
                if (w.a == 0) continue;
                float left = 1f - Mathf.Sqrt(w.a / 255f);   // drawn over nothing, its alpha is squared
                world[i] = new Color32((byte)Mathf.Min(255f, w.r + world[i].r * left), (byte)Mathf.Min(255f, w.g + world[i].g * left),
                                       (byte)Mathf.Min(255f, w.b + world[i].b * left), 255);
            }
            Object.Destroy(over);
            Object.Destroy(tex);
            RenderTexture.active = before;
            return world;
        }

        [DefaultExecutionOrder(32000)]
        private sealed class FilmRunner : MonoBehaviour
        {
            public System.Action EachFrame, Watch;
            private void LateUpdate() { Watch?.Invoke(); EachFrame?.Invoke(); }
        }

        private FilmRunner _runner;
        private int _filmEvery = 2;
        private float _close;   // metres of world from top to bottom of the picture; 0 = as the game frames it

        /// <summary>Every second frame of a thirty-frame second, for as long as the film runs.</summary>
        private void Film(string name)
        {
            if (_rt == null) return;
            _film = Path.Combine(_out, "film-" + name);
            Directory.CreateDirectory(_film);
            _filmFrame = _filmTick = 0;
            _filmEvery = 2;
            if (_runner == null) _runner = new GameObject("FilmRunner").AddComponent<FilmRunner>();
            _runner.EachFrame = () =>
            {
                if (_film == null || _filmTick++ % _filmEvery != 0 || _filmFrame > 900) return;
                File.WriteAllBytes(Path.Combine(_film, $"{_filmFrame++:0000}.jpg"), Grab(true));
            };
        }

        private void StopFilm() => _film = null;

        private void Say(string line)
        {
            _log.AppendLine(line);
            Debug.Log("[fishing] " + line);
        }
    }
}
