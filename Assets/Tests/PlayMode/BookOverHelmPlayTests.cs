using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.UI;
using HiddenHarbours.World;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// The open book lies over the helm, and both read the one mouse. A press on the page is the page's: it
    /// moves no lever, lowers no raised card, and a pull begun before the book opened ends there. The presses
    /// here are a real mouse's, through the input system, at the place on the band where the lever stands.
    /// </summary>
    public class BookOverHelmPlayTests
    {
        private sealed class NewSave : ISaveService
        {
            public SaveData Current { get; } = SaveMigration.NewGame();
            public bool GetFlag(string key) => false;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        private static readonly Vector2 Nowhere = new Vector2(3f, 700f);

        private readonly List<Object> _made = new List<Object>();
        private InputSettings _original;
        private Mouse _mouse;
        private Keyboard _keys;
        private NotebookPresenter _book;
        private NewSave _save;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameServices.Reset();
            ShellFlow.Reset();
            InteractionGate.Reset();
            MoveActionClaim.Reset();
            CancelKeyClaim.Reset();
            BoatUiWindows.Reset();
            HelmInstrumentExpansion.Collapse();
            HelmKeyCapture.Reset();
            HelmFootprint.Reset();
            HudScreen.Override(new Vector2Int(1280, 720));
            _save = new NewSave();
            GameServices.Save = _save;

            _original = InputSystem.settings;
            InputSettings mine = Object.Instantiate(_original);
            _made.Add(mine);
            mine.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            mine.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = mine;
            _mouse = InputSystem.AddDevice<Mouse>();
            _keys = InputSystem.AddDevice<Keyboard>();
            InputSystem.EnableDevice(_mouse);
            InputSystem.EnableDevice(_keys);

            _book = NotebookPresenter.Instance;
            Assert.IsNotNull(_book, "the book installs itself");
            yield return Hold(Nowhere, false);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_book != null) _book.Close();
            if (_mouse != null) InputSystem.RemoveDevice(_mouse);
            if (_keys != null) InputSystem.RemoveDevice(_keys);
            if (_original != null) InputSystem.settings = _original;
            foreach (Object o in _made) if (o != null) Object.Destroy(o);
            _made.Clear();
            HudScreen.Reset();
            BoatUiWindows.Reset();
            HelmInstrumentExpansion.Collapse();
            HelmKeyCapture.Reset();
            GameServices.Reset();
            ShellFlow.Reset();
            InteractionGate.Reset();
            MoveActionClaim.Reset();
            CancelKeyClaim.Reset();
            yield return null;
            HelmFootprint.Reset();
        }

        [UnityTest]
        public IEnumerator APressOnTheBook_MovesNoLever_OnTheBand()
        {
            HelmOverlayHost host = Host();
            yield return Aboard(Console(false));
            Assert.That(host.CardKind, Is.EqualTo(HelmOverlayHost.HelmCardKind.Band), "premise: the band");
            IHelmControl helm = GameServices.HelmControl;
            Vector2 ahead = OnTheLever(host.BandController, helm, onGrip: false);

            _book.Open();
            yield return Press(ahead);
            Assert.AreEqual(0f, helm.Drive, "a press on the page is not a push on the throttle");

            _book.Close();
            yield return Hold(Nowhere, false);
            yield return Press(ahead);
            Assert.Greater(helm.Drive, 0.2f, "with the book put away the same press is the throttle's again");
        }

        [UnityTest]
        public IEnumerator APullBegunBeforeTheBookOpened_EndsThere()
        {
            HelmOverlayHost host = Host();
            yield return Aboard(Console(false));
            IHelmControl helm = GameServices.HelmControl;
            HelmBandController band = host.BandController;
            Vector2 ahead = OnTheLever(band, helm, onGrip: false);
            Vector2 grip = OnTheLever(band, helm, onGrip: true);

            yield return Hold(grip, true);
            Assert.IsTrue(band.Interacting, "premise: the hand is on the lever");
            _book.Open();
            yield return Hold(grip, true);
            Assert.IsFalse(band.Interacting, "opening the book lets go of the lever");
            yield return Hold(ahead, true);
            Assert.AreEqual(0f, helm.Drive, 0.001f, "and the mouse, still down, no longer moves it");

            _book.Close();
            yield return Hold(ahead, true);
            Assert.AreEqual(0f, helm.Drive, 0.001f, "nor when the book is put away with the button still down");
            Assert.IsFalse(band.Interacting);
        }

        [UnityTest]
        public IEnumerator APressOnTheBook_LowersNoRaisedCard_AndNorDoesTheEscThatShutsIt()
        {
            HelmOverlayHost host = Host();
            yield return Aboard(Console(true), BoatEquipment.RadarId);
            RadarOverlayHost radar = RadarOverlayHost.Instance;
            Assert.IsNotNull(radar, "premise: the scope stands up");
            Assert.IsTrue(radar.Showing, "premise: the scope is fitted");
            HelmInstrumentExpansion.Click(HelmInstrumentSlot.Radar);
            yield return null;
            yield return null;
            Assert.IsTrue(HelmInstrumentExpansion.TryRaisedCard(out Rect card), "premise: its card is up");
            Vector2 lever = OnTheLever(host.BandController, GameServices.HelmControl, onGrip: false);
            Assert.IsFalse(card.Contains(lever), "premise: the lever stands clear of the card");

            _book.Open();
            yield return Press(lever);
            Assert.IsTrue(HelmInstrumentExpansion.IsExpanded(HelmInstrumentSlot.Radar),
                          "a press on the page leaves the raised card up");

            yield return Hold(Nowhere, false);
            yield return Key(UnityEngine.InputSystem.Key.Escape);
            Assert.IsFalse(_book.IsOpen, "premise: Esc shuts the book");
            Assert.IsTrue(HelmInstrumentExpansion.IsExpanded(HelmInstrumentSlot.Radar),
                          "the Esc that shut the book is spent: the card stays");

            yield return Key(UnityEngine.InputSystem.Key.Escape);
            Assert.IsFalse(HelmInstrumentExpansion.AnyExpanded, "the next one is the card's");
        }

        [UnityTest]
        public IEnumerator APressOnTheBook_MovesNoTiller()
        {
            HelmOverlayHost host = Host();
            yield return Aboard(null);
            Assert.That(host.CardKind, Is.EqualTo(HelmOverlayHost.HelmCardKind.Tiller), "premise: the tiller's card");
            IHelmControl helm = GameServices.HelmControl;
            Rect card = HelmOverlayLayout.CardRect(TillerRigRender.W, TillerRigRender.H,
                                                   GameServices.HelmOverlay, HudScreen.Width, HudScreen.Height);
            Vector2 low = card.center, high = card.center + Vector2.up * card.height;

            _book.Open();
            yield return Hold(low, true);
            yield return Hold(high, true);
            Assert.AreEqual(0f, helm.Drive, "a pull across the page is not a pull on the tiller");
            _book.Close();
            yield return Hold(low, false);

            yield return Hold(low, true);
            yield return Hold(low + Vector2.up * 4f, true);
            float pulled = helm.Drive;
            Assert.Greater(pulled, 0f, "premise: the tiller answers a pull with the book away");
            _book.Open();
            yield return Hold(high, true);
            float left = helm.Drive;
            Assert.LessOrEqual(left, pulled + 0.001f, "a pull begun before the book opened ends there");
            _book.Close();
            yield return Hold(high + Vector2.up * 40f, true);
            Assert.AreEqual(left, helm.Drive, 0.001f, "and does not go on when it shuts");
        }

        // ---- the mouse and the boat ---------------------------------------------------------------------

        /// <summary>The mouse at a place, its button up or down, for long enough that every reader has seen it.</summary>
        private IEnumerator Hold(Vector2 at, bool down)
        {
            _mouse.MakeCurrent();
            InputSystem.QueueStateEvent(_mouse, new MouseState { position = at }.WithButton(MouseButton.Left, down));
            yield return null;
            yield return null;
            Assert.AreEqual(down, _mouse.leftButton.isPressed, "premise: the press reached the mouse");
        }

        private IEnumerator Press(Vector2 at)
        {
            yield return Hold(at, false);
            yield return Hold(at, true);
            yield return Hold(at, false);
        }

        private IEnumerator Key(Key key)
        {
            _keys.MakeCurrent();
            InputSystem.QueueStateEvent(_keys, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_keys, new KeyboardState());
            yield return null;
            yield return null;
        }

        /// <summary>A place in the band's lever window: on the grip where it rests, or well ahead of it.</summary>
        private static Vector2 OnTheLever(HelmBandController band, IHelmControl helm, bool onGrip)
        {
            int at = HelmBandGeometry.IndexOf(band.Rig, HelmBandPieceKind.Drive);
            Rect window = band.PieceRect(at);
            for (float y = window.yMin; y < window.yMax; y += 2f)
                for (float x = window.xMin; x < window.xMax; x += 2f)
                {
                    var here = new Vector2(x, y);
                    if (!HelmBandLayout.ToPieceLocal(here, window, band.K, out Vector2 piece)
                        || !HelmBandGeometry.IsInDriveWindow(piece)) continue;
                    Vector2 cell = HelmBandGeometry.DriveToLeverCell(piece);
                    bool grip = HelmOverlayLayout.IsOnGrip(cell, helm.Drive, GameServices.HelmOverlay.GrabRadiusPx);
                    float sig = HelmOverlayLayout.LeverSigAt(cell);
                    if (onGrip ? grip && Mathf.Abs(sig) < 0.05f : !grip && sig > 0.5f) return here;
                }
            Assert.Fail("premise: the lever's window has such a place");
            return default;
        }

        private HelmOverlayHost Host()
        {
            if (HelmOverlayHost.Instance != null) return HelmOverlayHost.Instance;
            return Make("Helm").AddComponent<HelmOverlayHost>();
        }

        private GameObject Make(string name)
        {
            var go = new GameObject(name);
            _made.Add(go);
            return go;
        }

        private IEnumerator Aboard(HelmConsoleDef console, params string[] bought)
        {
            GameObject go = Make("Boat");
            var boat = go.AddComponent<BoatController>();
            var shape = go.GetComponent<CapsuleCollider2D>();
            shape.direction = CapsuleDirection2D.Vertical;
            shape.size = new Vector2(1.7f, 4f);
            GameServices.Helm.SetPilotedHull(boat);
            GameServices.Helm.SetPlayersBoat(boat);
            yield return null;
            go.GetComponent<HelmControlRelay>().DevIgnoreEquipmentGating = false;

            var hull = ScriptableObject.CreateInstance<BoatHullDef>();
            _made.Add(hull);
            hull.Id = "boat.test_book_over_helm";
            hull.DisplayName = "Test Hull";
            hull.Propulsion = PropulsionType.Engine;
            hull.MassKg = 700f;
            hull.EnginePower = 650f;
            hull.RudderAuthority = 600f;
            hull.ForwardDrag = 140f;
            hull.LateralDrag = 360f;
            hull.DraughtMeters = 0.5f;
            hull.Helm = console;
            boat.SetHull(hull);
            foreach (string id in bought) InstrumentLocker.Add(_save.Current, hull.Id, id);
            yield return null;
            yield return null;
            yield return null;
        }

        private HelmConsoleDef Console(bool radar)
        {
            var console = ScriptableObject.CreateInstance<HelmConsoleDef>();
            _made.Add(console);
            console.Id = "helm.test_book_over_helm";
            console.Rig = ConsoleRigKind.Cape;
            console.Lever = HelmLeverFinish.Graphite;
            console.Wheel = HelmWheelRim.Rubber;
            console.DefaultCompass = CompassMount.Dome;
            console.SupportsRadar = radar;
            console.DefaultRadar = false;
            return console;
        }
    }
}
