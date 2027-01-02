#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using HiddenHarbours.App;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using HiddenHarbours.Tests.Support;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// The player's own boat at the St Peters wharf: she has all her lines after a load, whatever the save knew of
    /// them; one press of the rope button beside a cleat lets a line go or throws it, and the line changes hands
    /// when his hand is on it; and nobody is kept there by lines he has forgotten.
    /// </summary>
    public class PlayerDockLinesPlayTests
    {
        private const GamepadButton PadRopeButton = GamepadButton.West;
        private const string SceneName = "StPeters", Region = "region.st_peters", Dory = "boat.dory";
        // Under the landing's ladder, between two of its bollards: the player's own berth there.
        private static readonly Vector2 LadderTop = new Vector2(232.35f, 3.63f);
        private static Vector2 Mooring => AssetDatabase.LoadAssetAtPath<PlayerBerth>(
            "Assets/_Project/Data/Resources/PlayerBerths/StPetersLadder.asset").Centre(
            AssetDatabase.LoadAssetAtPath<BoatHullDef>("Assets/_Project/Data/Boats/Dory.asset"));

        private sealed class MemorySave : ISaveService
        {
            public MemorySave(SaveData data) { Current = data; }
            public SaveData Current { get; }
            public bool LoadedExistingSave => true;
            public bool GetFlag(string key) => Current.OnboardingFlags.Any(f => f.Key == key && f.Value);
            public void SetFlag(string key, bool value)
            {
                Current.OnboardingFlags.RemoveAll(f => f.Key == key);
                Current.OnboardingFlags.Add(new SaveFlag(key, value));
            }
            public void Save() => EventBus.Publish(new SaveSnapshotting());
            public void BeginNewGame() { }
        }

        private readonly HashSet<GameObject> _before = new HashSet<GameObject>();
        private InputSettings _was, _test;
        private Keyboard _keys;
        private Gamepad _pad;
        private readonly List<string> _said = new List<string>();

        private static List<GameObject> Persistent()
        {
            var probe = new GameObject("__probe");
            Object.DontDestroyOnLoad(probe);
            Scene s = probe.scene;
            Object.DestroyImmediate(probe);
            return s.IsValid() ? s.GetRootGameObjects().ToList() : new List<GameObject>();
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _before.Clear();
            foreach (GameObject go in Persistent()) _before.Add(go);
            _was = InputSystem.settings;
            _test = Object.Instantiate(_was);
            _test.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            _test.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = _test;
            _keys = InputSystem.AddDevice<Keyboard>();
            _keys.MakeCurrent();
            _said.Clear();
            EventBus.Subscribe<MooringLineChanged>(OnLine);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            EventBus.Unsubscribe<MooringLineChanged>(OnLine);
            LogAssert.ignoreFailingMessages = false;
            Time.captureDeltaTime = 0f;
            InputSystem.RemoveDevice(_keys);
            if (_pad != null) InputSystem.RemoveDevice(_pad);
            _pad = null;
            InputSystem.settings = _was;
            Object.Destroy(_test);
            ActiveControlDevice.Reset();
            GameServices.PendingArrivalKey = null;
            var clean = SceneManager.CreateScene("DockLinesCleanup" + Time.frameCount);
            SceneManager.SetActiveScene(clean);
            Scene island = SceneManager.GetSceneByName(SceneName);
            if (island.IsValid() && island.isLoaded) yield return SceneSettle.Unload(island);
            foreach (GameObject go in Persistent())
                if (go != null && !_before.Contains(go)) Object.DestroyImmediate(go);
            GameServices.Reset();
            yield return null;
        }

        private void OnLine(MooringLineChanged e)
        {
            if (e.Event != MooringLineEvent.ScopeChanged) _said.Add(e.Event.ToString());
        }

        private static OwnedFleet Fleet => Object.FindFirstObjectByType<OwnedFleet>(FindObjectsInactive.Include);
        private static BoatController Boat => Fleet.GetComponent<BoatController>();
        private static BoatMooring Line => Fleet.GetComponent<BoatMooring>();
        private static ControlSwitcher Switcher => Object.FindFirstObjectByType<ControlSwitcher>();
        private static Transform Player => GameServices.PlayerTransform;
        private static DockLineHands Hands => Player.GetComponent<DockLineHands>();
        private static DeckWalkController Deck => Player.GetComponent<DeckWalkController>();

        private static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

        private static IEnumerator Until(System.Func<bool> reached, float seconds, string what)
        {
            for (float t = 0f; t < seconds && !reached(); t += Time.deltaTime) yield return null;
            Assert.IsTrue(reached(), $"never {what}: {Switcher.Mode}, offer {Hands?.Offer.Press}, lines {Line.LineCount}, " +
                                     $"he is at {(Vector2)Player.position}, she at {(Vector2)Boat.transform.position}");
        }

        private static SaveData SaveOf(BoatPlaceDto place)
        {
            SaveData save = SaveMigration.NewGame();
            save.OnboardingFlags.Add(new SaveFlag(ArrivalOpening.ArrivedFlagKey, true));
            save.OwnedBoats = new List<string> { Dory };
            save.RepairedBoats = new List<string> { Dory };
            save.ActiveHullId = Dory;
            if (place != null) Assert.IsTrue(BoatPlaceRows.Put(save, place));
            return save;
        }

        private static BoatPlaceDto Lying(Vector2 at, BoatLie lie) => new BoatPlaceDto
        {
            BoatId = Dory, RegionId = Region, X = at.x, Y = at.y, Heading = 270f, Lies = (int)lie,
            HeldX = at.x, HeldY = at.y - 2f,
        };

        private IEnumerator Load(SaveData data)
        {
            var save = new MemorySave(data);
            LogAssert.ignoreFailingMessages = true;
            yield return SceneSettle.Load(SceneName, LoadSceneMode.Single);
            yield return Frames(4);
            GameServices.Save = save;
            Time.captureDeltaTime = 1f / 60f;
            if (ShellFlow.AtTitle) ShellFlow.ContinueGame();
            else EventBus.Publish(new GameLoaded());
            yield return Frames(3);
            LogAssert.ignoreFailingMessages = false;
        }

        private IEnumerator Key_(Key key)
        {
            InputSystem.QueueStateEvent(_keys, new KeyboardState(key));
            yield return Frames(2);
            InputSystem.QueueStateEvent(_keys, new KeyboardState());
            yield return Frames(2);
        }

        private IEnumerator PadRope()
        {
            _pad ??= InputSystem.AddDevice<Gamepad>();
            _pad.MakeCurrent();
            InputSystem.QueueStateEvent(_pad, new GamepadState().WithButton(PadRopeButton));
            yield return Frames(2);
            InputSystem.QueueStateEvent(_pad, new GamepadState());
            yield return Frames(2);
        }

        private IEnumerator GoAboard()
        {
            Player.position = new Vector3(LadderTop.x, LadderTop.y, Player.position.z);
            Physics2D.SyncTransforms();
            yield return Frames(2);
            yield return Key_(Key.E);
            yield return Until(() => Switcher.Mode == ControlMode.OnDeck, 15f, "came aboard");
            yield return Frames(5);
        }

        private static void StandBy(IMooringCleat hers)
        {
            DeckCleat fitting = Deck.Deck.Cleats.First(c => hers.Id.EndsWith("." + c.Id));
            Vector2 at = fitting.PositionMeters;
            Deck.SnapToDeckLocal(at - at.normalized * 0.5f);
        }

        // On his own feet along her, and the last step put right.
        private IEnumerator WalkTo(IMooringCleat hers)
        {
            float x = hers.WorldPosition.x;
            Key along = x < Player.position.x ? Key.A : Key.D;
            InputSystem.QueueStateEvent(_keys, new KeyboardState(along));
            for (float t = 0f; t < 4f && Mathf.Abs(Player.position.x - x) > 0.7f; t += Time.deltaTime) yield return null;
            InputSystem.QueueStateEvent(_keys, new KeyboardState());
            yield return null;
            StandBy(hers);
        }

        // ---- after a load -------------------------------------------------------------------------------------

        [UnityTest]
        public IEnumerator LoadedAtABerth_SheHasAllHerLines_WhateverTheSaveKnewOfThem(
            [Values(BoatLie.Loose, BoatLie.LineToTheGround)] BoatLie lie)
        {
            yield return Load(SaveOf(Lying(Mooring, lie)));
            yield return Frames(40);
            Assert.AreEqual(2, Line.LineCount, "bow and stern");
            Assert.AreNotEqual(Line.LineBoatCleat(0).Id, Line.LineBoatCleat(1).Id);
            CollectionAssert.IsEmpty(_said, "nobody tied her just now, so nothing is heard of it");
            Vector2 lay = Boat.transform.position;
            Assert.Less(Vector2.Distance(Mooring, lay), 0.3f, "she lies where she lay");
            yield return Frames(300);
            Assert.Less(Vector2.Distance(lay, Boat.transform.position), 0.3f, "and lies still");
            var row = new BoatPlaceDto { BoatId = Dory, RegionId = Region };
            Line.WriteLie(row);
            Assert.AreEqual(BoatLie.MadeFast, row.Lie, "the save holds one line, as it always could");
        }

        [UnityTest]
        public IEnumerator LoadedOutOnTheWater_SheHasNone()
        {
            var bar = new Vector2(214f, -30f);
            yield return Load(SaveOf(Lying(bar, BoatLie.Loose)));
            yield return Frames(40);
            Assert.AreEqual(0, Line.LineCount);
            Assert.IsFalse(Line.HasLineOut);
        }

        // ---- the press ----------------------------------------------------------------------------------------

        [UnityTest, Timeout(600000)]
        public IEnumerator OnePressAtEachCleat_LetsGo_AndThrowsAgain([Values(false, true)] bool withAPad)
        {
            yield return Load(SaveOf(Lying(Mooring, BoatLie.Loose)));
            yield return Frames(40);
            IMooringCleat[] hers = { Line.LineBoatCleat(0), Line.LineBoatCleat(1) };
            yield return GoAboard();
            Assert.AreEqual(2, Line.LineCount, "stepping aboard lets nothing go");
            var acts = Player.GetComponent<PlayerHandActs>();

            for (int i = 0; i < 2; i++)
            {
                StandBy(hers[i]);
                yield return Until(() => Hands.Offer.Press == DockLinePress.LetGo, 2f, "was offered her line");
                yield return withAPad ? PadRope() : Key_(Key.Q);
                Assert.AreEqual(2 - i, Line.LineCount, "the line went before his hand was on it");
                Assert.IsTrue(acts.IsReaching, "he is not seen doing it");
                yield return Until(() => Line.LineCount == 1 - i, 3f, "let it go");
                Assert.IsTrue(acts.IsReaching, "it went by itself, his hand no longer there");
                yield return Until(() => !acts.IsReaching, 3f, "straightened");
            }
            Assert.IsFalse(Line.HasLineOut);
            Assert.IsFalse(Boat.GetComponent<BoatAnchor>().IsDown, "the press dropped the anchor as well");

            for (int i = 0; i < 2; i++)
            {
                StandBy(hers[i]);
                yield return Until(() => Hands.Offer.Press == DockLinePress.Throw, 2f, "was offered a throw");
                yield return withAPad ? PadRope() : Key_(Key.Q);
                Assert.AreEqual(i, Line.LineCount, "it was fast before it was thrown");
                yield return Until(() => Line.LineCount == i + 1, 6f, "threw it");
            }
            CollectionAssert.AreEqual(new[] { "CastOff", "CastOff", "MadeFast", "MadeFast" }, _said);
            Vector2 lies = Boat.transform.position;
            yield return Frames(300);
            Assert.Less(Vector2.Distance(lies, Boat.transform.position), 0.5f, "on two lines she lies still");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator FromTheDock_HeLetsGo_AndThrowsToHer()
        {
            yield return Load(SaveOf(Lying(Mooring, BoatLie.Loose)));
            yield return Frames(40);
            IMooringCleat ashore = Line.LineShoreCleat(0);
            Player.position = new Vector3(ashore.WorldPosition.x, ashore.WorldPosition.y + 0.6f, Player.position.z);
            Physics2D.SyncTransforms();
            yield return Until(() => Hands.Offer.Press == DockLinePress.LetGo, 2f, "was offered the line on that cleat");
            int had = Line.LineCount;
            yield return Key_(Key.Q);
            yield return Until(() => Line.LineCount == had - 1, 3f, "let it go");
            yield return Until(() => Hands.Offer.Press == DockLinePress.Throw, 3f, "was offered a throw");
            yield return Key_(Key.Q);
            yield return Until(() => Line.LineCount == had, 6f, "threw it");
        }

        private sealed class Crate : MonoBehaviour, ICarriable, IHandsNeeded
        {
            public int HandsNeeded => 2;
            public string DefId => "test.crate";
            public bool IsCarriable => true;
            public Transform Transform => this != null ? transform : null;
            public int BakedFacings => 0;
            public void ShowFacing(int facingIndex) { }
            public void RideSortingBand(int layer, int order) { }
            public void OnLifted(ICarrier carrier) { }
            public void OnPlaced() { }
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator BesideABollard_ThePressTiesThePainter_AndWithFullArmsItIsNotLost()
        {
            yield return Load(SaveOf(Lying(Mooring, BoatLie.Loose)));
            yield return Frames(40);
            IMooringCleat ashore = Line.LineShoreCleat(0);
            Player.position = new Vector3(ashore.WorldPosition.x, ashore.WorldPosition.y + 0.6f, Player.position.z);
            Physics2D.SyncTransforms();
            yield return Until(() => Hands.Offer.Press == DockLinePress.LetGo, 2f, "was offered the line on that cleat");

            var crate = new GameObject("TestCrate").AddComponent<Crate>();
            crate.transform.position = Player.position;
            var hands = Player.GetComponent<CarryHands>();
            Assert.AreEqual(CarryRefusal.None, hands.TryPickUp(crate));
            string told = null;
            void Told(DevNotice n) => told = n.Text;
            EventBus.Subscribe<DevNotice>(Told);
            yield return PadRope();
            EventBus.Unsubscribe<DevNotice>(Told);
            Assert.AreEqual(2, Line.LineCount);
            Assert.AreEqual(CarryMath.Message(CarryRefusal.HandsFull), told, "nothing was seen to happen");

            while (Line.IsMadeFast) Line.LetGo(Line.LineBoatCleat(0));
            Line.Hold(Player);
            yield return Until(() => Hands.Offer.Press == DockLinePress.Throw, 2f, "was offered a throw");
            yield return PadRope();
            Assert.IsTrue(Line.IsRooted, "with full arms the painter is laid down where he stands");
            yield return PadRope();
            Assert.IsTrue(Line.IsHeld, "and taken up again");

            Assert.AreEqual(CarryRefusal.None, hands.TryPlace(crate));
            Object.Destroy(crate.gameObject);
            yield return Until(() => !hands.IsCarrying && Hands.Offer.Press == DockLinePress.Throw, 3f, "had his hands free");
            yield return PadRope();
            Assert.IsTrue(Hands.IsBusy || Line.IsMadeFast, "nothing was seen to happen");
            yield return Until(() => Line.IsMadeFast, 6f, "made the painter fast");
            Assert.AreEqual(1, Line.LineCount);
            Assert.IsFalse(Line.IsHeld);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator LinesForgotten_AtTheHelm_SheComesFree()
        {
            yield return Load(SaveOf(Lying(Mooring, BoatLie.Loose)));
            yield return Frames(40);
            Assert.AreEqual(2, Line.LineCount);
            BoatController boat = Boat;
            boat.enabled = true;
            for (float t = 0f; t < 2f; t += Time.deltaTime) { boat.SetControl(1f, 0f); yield return null; }
            Assert.AreEqual(2, Line.LineCount, "her lines hold her at first");
            for (float t = 0f; t < 4f; t += Time.deltaTime) { boat.SetControl(1f, 0f); yield return null; }
            Assert.AreEqual(0, Line.LineCount, "he is kept at the berth");
        }

        // ---- the film -----------------------------------------------------------------------------------------

        [UnityTest, Timeout(1800000)]
        public IEnumerator Film()
        {
            string folder = System.Environment.GetEnvironmentVariable("HH_DOCK_LINES_FILM");
            if (string.IsNullOrEmpty(folder)) Assert.Ignore("no HH_DOCK_LINES_FILM folder: nothing filmed");
            WharfNightStage.RequireAGraphicsDevice();
            Directory.CreateDirectory(folder);
            SaveData morning = SaveOf(Lying(Mooring, BoatLie.Loose));
            morning.GameTimeSeconds = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Data/Config/GameConfig.asset").SecondsPerDay * (10d / 24d);
            yield return Load(morning);
            yield return Frames(60);
            IMooringCleat[] hers = { Line.LineBoatCleat(0), Line.LineBoatCleat(1) };
            yield return GoAboard();
            var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            Camera lens = Camera.main;
            lens.targetTexture = target;
            Time.captureDeltaTime = 1f / 30f;
            yield return Frames(15);
            int frame = 0, taken = -1;
            void Rendered(ScriptableRenderContext context, Camera rendered)
            {
                if (rendered != lens || taken == Time.frameCount) return;
                taken = Time.frameCount;
                RenderTexture was = RenderTexture.active;
                RenderTexture.active = target;
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                RenderTexture.active = was;
                File.WriteAllBytes(Path.Combine(folder, $"p{frame++:0000}.jpg"), tex.EncodeToJPG(95));
            }
            RenderPipelineManager.endCameraRendering += Rendered;
            try
            {
                for (int pass = 0; pass < 2; pass++)
                    for (int i = 0; i < 2; i++)
                    {
                        int want = pass == 0 ? 1 - i : i + 1;
                        yield return WalkTo(hers[i]);
                        yield return Frames(12);
                        Debug.Log($"[dock lines film] frame {frame}: {Hands.Offer.Press} at {hers[i].Id}");
                        yield return Key_(Key.Q);
                        yield return Until(() => Line.LineCount == want, 6f, "did it");
                        yield return Frames(20);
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
        }
    }
}
#endif
