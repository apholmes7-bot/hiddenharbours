using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Boats;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;
using HiddenHarbours.UI;
using HiddenHarbours.World;
using Key = UnityEngine.InputSystem.Key;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// The same days with a gamepad and nothing else. The journeys of the other halves are played again as they
    /// are written, every press through the virtual pad (<see cref="PadKeys"/> is the layout, key for button);
    /// what only a pad does has cases of its own here. The keyboard and the mouse are never touched after the
    /// game begins, and a case that finds they were fails.
    /// </summary>
    public partial class FishingAsANewPlayerPlayTests
    {
        private Gamepad _pad;
        private bool _wantsPad, _onPad;
        private GamepadState _padNow;
        private int _saidBeforeThePad;

        private static readonly System.Text.RegularExpressions.Regex NamesAKey = new System.Text.RegularExpressions.Regex(
            @"\b(Space|Esc|Backspace|Tab|[Ll]eft mouse)\b|\b([Pp]ress|[Hh]old|with) [EQTHNLPJ]\b|— [EQTH] (to|sets)\b|\b[EQTHNLPJ]: ");

        private void TakeThePad()
        {
            _pad = InputSystem.AddDevice<Gamepad>();
            _pad.MakeCurrent();
            _padNow = default;
            _onPad = true;
            _saidBeforeThePad = _said.Count;
        }

        private void PutThePadAway()
        {
            _wantsPad = _onPad = false;
            if (_pad != null) InputSystem.RemoveDevice(_pad);
            _pad = null;
            ActiveControlDevice.Reset();
        }

        private void Send() => InputSystem.QueueStateEvent(_pad, _padNow);

        private void Button(GamepadButton button, bool down) => _padNow = _padNow.WithButton(button, down);

        /// <summary>The keys a journey asks for, on the buttons the layout gives them.</summary>
        private void PadKeys(Key[] held)
        {
            bool On(Key k) => held.Contains(k);
            Button(GamepadButton.South, On(Key.E));
            Button(GamepadButton.East, On(Key.Escape));
            Button(GamepadButton.West, On(Key.Q));
            Button(GamepadButton.North, On(Key.P));
            Button(GamepadButton.DpadUp, On(Key.T) || On(Key.UpArrow));
            Button(GamepadButton.DpadDown, On(Key.H) || On(Key.DownArrow));
            Button(GamepadButton.DpadLeft, On(Key.Tab));
            Button(GamepadButton.DpadRight, On(Key.L));
            Button(GamepadButton.Select, On(Key.N));
            _padNow.rightTrigger = On(Key.Space) ? 1f : 0f;
            _padNow.leftTrigger = On(Key.LeftShift) ? 1f : 0f;
            _padNow.leftStick = new Vector2((On(Key.D) ? 1f : 0f) - (On(Key.A) ? 1f : 0f),
                                            (On(Key.W) ? 1f : 0f) - (On(Key.S) ? 1f : 0f)).normalized;
            Send();
        }

        /// <summary>The mouse of a journey, as the right stick and the right trigger.</summary>
        private void PadRod(Vector2 world, bool pressed)
        {
            _padNow.rightStick = Vector2.ClampMagnitude((world - (Vector2)_player.position) / GameServices.Config.PadRodReachMetres, 1f);
            _padNow.rightTrigger = pressed ? 1f : 0f;
            Send();
        }

        private IEnumerator Stick(Vector2 left, int frames)
        {
            _padNow.leftStick = left;
            Send();
            yield return Frames(frames);
            _padNow.leftStick = Vector2.zero;
            Send();
            yield return Frames(2);
        }

        private IEnumerator Press(GamepadButton button, int frames = 2)
        {
            Button(button, true);
            Send();
            yield return Frames(frames);
            Button(button, false);
            Send();
            yield return Frames(3);
        }

        /// <summary>A hold is timed on the real clock, as a thumb is.</summary>
        private IEnumerator HoldFor(GamepadButton button, float seconds)
        {
            Button(button, true);
            Send();
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until) yield return null;
            Button(button, false);
            Send();
            yield return Frames(3);
        }

        private void OnlyThePadWasTouched()
        {
            Assert.IsTrue(_onPad, "this case plays on the pad");
            Assert.IsFalse(_keys.anyKey.isPressed || _mouse.leftButton.isPressed, "no key and no mouse");
            Assert.AreEqual(ControlDevice.Gamepad, ActiveControlDevice.Current, "and the game knows it");
            string[] keys = _said.Skip(_saidBeforeThePad).Where(s => NamesAKey.IsMatch(s)).ToArray();
            Assert.IsEmpty(keys, "a line named a key to a hand holding a pad: " + string.Join(" / ", keys));
        }

        private IEnumerator OnThePad(IEnumerator day)
        {
            _wantsPad = true;
            yield return day;
            OnlyThePadWasTouched();
        }

        // ---- the days already written, on the pad ---------------------------------------------------------

        [UnityTest, Timeout(300_000)]
        public IEnumerator OnAPad_TheFirstMorning() => OnThePad(TheFirstMorning_ClamsMusselsAndTheRodInHisHand());

        [UnityTest, Timeout(300_000)]
        public IEnumerator OnAPad_AFishFromTheDory() => OnThePad(FromTheDory_ACastAStrikeAndAFish());

        [UnityTest, Timeout(300_000)]
        public IEnumerator OnAPad_APotSetHauledAndWorked() => OnThePad(FromTheDory_APotSetHauledAndWorked());

        [UnityTest, Timeout(600_000)]
        public IEnumerator OnAPad_TheBucketAndTheFreezer()
        {
            yield return OnThePad(TheBucketAndTheFish_CarriedSetDownStoredAndTakenBack());
            Assert.IsTrue(_said.Any(s => s == "Hold A for other choices."), "with a fish in hand he is told which button offers more");
        }

        // ---- what only a pad does ---------------------------------------------------------------------------

        /// <summary>Walking and hurrying, and a cast made by simply letting go with the stick drawn back.</summary>
        [UnityTest, Timeout(300_000)]
        public IEnumerator OnAPad_WalkHurryAndLetGoToCast()
        {
            _wantsPad = true;
            yield return Begin(onTheSlip: true);
            Vector2 from = _player.position;
            yield return Stick(Vector2.right * 0.15f, 30);
            Assert.Less(Vector2.Distance(from, _player.position), 0.05f, "a thumb resting on the stick walks nowhere");
            yield return Stick(Vector2.left, 45);
            float walked = Vector2.Distance(from, _player.position);
            _padNow.leftTrigger = 1f;
            from = _player.position;
            yield return Stick(Vector2.right, 45);
            _padNow.leftTrigger = 0f;
            Say($"walked {walked:0.00} m, hurried {Vector2.Distance(from, _player.position):0.00} m");
            Assert.Greater(walked, 0.8f);
            Assert.Greater(Vector2.Distance(from, _player.position), walked * 1.1f, "the left trigger hurries");

            CarriableTool rod = Thing<CarriableTool>(RodId);
            yield return PickUp(rod.Id, rod.WorldPosition);
            ShoreSpotDef pier = Resources.Load<ShoreSpotLibrary>("ShoreSpotLibrary").Spots.First(s => s.RegionId == StPetersId);
            yield return StandAt(pier.StandPosition);
            _padNow.rightTrigger = 1f;
            Send();
            yield return Frames(3);
            _padNow.rightStick = Vector2.down;
            Send();
            yield return Frames(12);
            Assert.AreEqual(FishingPhase.WindBack, _rod.Phase);
            _padNow.rightTrigger = 0f;
            Send();
            yield return Frames(12);
            _padNow.rightStick = Vector2.zero;
            Send();
            Assert.IsFalse(_said.Any(s => s.Contains("Space")), "and every word named the pad: " + string.Join(" / ", _said));
            Say($"let go with the stick drawn back: {_rod.Phase}");
            Assert.That(_rod.Phase, Is.EqualTo(FishingPhase.Cast).Or.EqualTo(FishingPhase.Waiting), "the line is out");
            OnlyThePadWasTouched();
        }

        /// <summary>The notebook, the tide table, the tasks note, the camera, the headlamp and the pause, each
        /// opened and closed; a tap never does what a hold does, and closing never does something more.</summary>
        [UnityTest, Timeout(300_000)]
        public IEnumerator OnAPad_TheBooksTheNoteTheCameraAndTheLamp()
        {
            _wantsPad = true;
            yield return Begin(onTheSlip: true);
            var book = Object.FindFirstObjectByType<NotebookPresenter>();
            TasksNoteMode note = TasksNoteFold.Mode;

            yield return Press(GamepadButton.Select);
            Assert.IsTrue(book.IsOpen, "View opens the notebook");
            yield return Press(GamepadButton.DpadLeft);
            Assert.IsFalse(TidePanel.IsOpen, "in the book the d-pad turns pages");
            yield return HoldFor(GamepadButton.East, 0.9f);
            Assert.IsFalse(book.IsOpen, "B puts it away");
            Assert.IsFalse(_said.Any(s => s.Contains("spoiled") || s.Contains("gone off")), "and that B, held on, throws nothing out");

            yield return Press(GamepadButton.DpadLeft);
            Assert.IsTrue(TidePanel.IsOpen, "d-pad left opens the tide table");
            Assert.AreEqual(note, TasksNoteFold.Mode, "and leaves the note alone");
            yield return Press(GamepadButton.East);
            Assert.IsFalse(TidePanel.IsOpen);

            yield return HoldFor(GamepadButton.DpadLeft, 0.6f);
            Assert.AreNotEqual(note, TasksNoteFold.Mode, "held, it folds the note");
            Assert.IsFalse(TidePanel.IsOpen, "and opens nothing");

            bool hidden = BoatUiWindows.AllHidden;
            yield return HoldFor(GamepadButton.Select, 0.6f);
            Assert.AreNotEqual(hidden, BoatUiWindows.AllHidden, "View held hides the readouts");
            Assert.IsFalse(book.IsOpen);
            yield return HoldFor(GamepadButton.Select, 0.6f);
            Assert.AreEqual(hidden, BoatUiWindows.AllHidden);

            yield return Press(GamepadButton.North);
            Say($"Y: the camera is up {PhotoViewfinder.IsUp}");
            if (PhotoViewfinder.IsUp)
            {
                yield return Press(GamepadButton.North);
                Assert.IsFalse(PhotoViewfinder.IsUp, "Y lowers it again");
            }

            yield return HoldFor(GamepadButton.East, 0.9f);
            Assert.IsTrue(_said.Any(s => s.Contains("gone off") || s.Contains("spoiled")), "B held with nothing open sorts the catch");

            yield return Press(GamepadButton.Start);
            Assert.IsTrue(ShellPause.IsPaused, "Start pauses");
            Vector2 at = _player.position;
            yield return Press(GamepadButton.South);
            Assert.IsFalse(ShellPause.IsPaused, "A on the first line carries on");
            Assert.AreEqual(at, (Vector2)_player.position);
            OnlyThePadWasTouched();
        }

        /// <summary>Marguerite's counter: up to her, through her lines, clams sold, her book opened and shut.</summary>
        [UnityTest, Timeout(300_000)]
        public IEnumerator OnAPad_TalkSellAndBuyAtTheStore()
        {
            _wantsPad = true;
            yield return Begin(onTheSlip: true);
            yield return Frames(30);
            Interactable her = Object.FindObjectsByType<Interactable>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Single(i => i.gameObject.name == "MargueriteLeBlanc");
            var bubble = Object.FindFirstObjectByType<DialoguePresenter>();
            var interactor = Object.FindFirstObjectByType<WorldInteractor>();
            for (int k = 0; k < 16 && !ReferenceEquals(interactor.Nearest, her); k++)
            {
                float a = k * Mathf.PI / 8f;
                yield return StandAt((Vector2)her.transform.position + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1.2f);
                Vector2 toward = ((Vector2)her.transform.position - (Vector2)_player.position).normalized;
                yield return Stick(toward, 3);
            }
            Assert.AreSame(her, interactor.Nearest, "he stands before her");
            Assert.IsTrue(_hands.TryPutInHand(ACod(1.2f)));
            GameServices.Licenses.Grant("license.cod");
            GameServices.Wallet.Add(500);

            int sell = -1, browse = -1;
            yield return ToHerRows(bubble);
            for (int i = 0; i < bubble.Options.Count; i++)
            {
                if (bubble.Options[i].SellsAtCounter) sell = i;
                if (bubble.Options[i].OpensCatalog) browse = i;
            }
            Say("her rows: " + string.Join(" | ", bubble.Options.Select(o => o.Label)));
            Assert.GreaterOrEqual(browse, 0, "a row opens her book");
            int money = GameServices.Wallet.Money;
            if (sell >= 0)
            {
                yield return PickRow(bubble, sell);
                yield return Frames(10);
                Say($"sold: money {money} -> {GameServices.Wallet.Money}, hands {Held()}");
                Assert.Greater(GameServices.Wallet.Money, money, "she takes the fish");
                yield return ToHerRows(bubble);
                for (int i = 0; i < bubble.Options.Count; i++) if (bubble.Options[i].OpensCatalog) browse = i;
            }
            yield return PickRow(bubble, browse);
            yield return Frames(5);
            Assert.IsTrue(CatalogBookPresenter.IsOpen, "her book is open");
            CatalogBook wares = Object.FindFirstObjectByType<CatalogBookPresenter>().Book;
            string first = wares.Current.Id;
            yield return Stick(Vector2.down, 3);
            if (wares.Shelf.Count > 1) Assert.AreNotEqual(first, wares.Current.Id, "the stick moves down the page");
            CatalogSection section = wares.Section;
            yield return Press(GamepadButton.RightShoulder);
            Say($"RB: {section} -> {wares.Section}");
            money = GameServices.Wallet.Money;
            for (int i = 0; i < 12 && GameServices.Wallet.Money == money; i++)
            {
                yield return Press(GamepadButton.South);
                if (GameServices.Wallet.Money == money) yield return Stick(Vector2.down, 3);
            }
            Assert.Less(GameServices.Wallet.Money, money, "A buys");
            yield return Press(GamepadButton.East);
            Assert.IsFalse(CatalogBookPresenter.IsOpen, "B shuts it");
            OnlyThePadWasTouched();
        }

        private IEnumerator ToHerRows(DialoguePresenter bubble)
        {
            for (int i = 0; i < 30 && !bubble.IsChoosing; i++) { yield return Press(GamepadButton.South); yield return Frames(6); }
            Assert.IsTrue(bubble.IsChoosing, "A brings her lines to the rows");
        }

        private IEnumerator PickRow(DialoguePresenter bubble, int row)
        {
            for (int i = 0; i < 16 && bubble.SelectedOption != row; i++) yield return Press(GamepadButton.DpadDown);
            Assert.AreEqual(row, bubble.SelectedOption, "the d-pad reaches the row");
            yield return Press(GamepadButton.South);
        }

        /// <summary>Aboard, to the thwart, out on the oars with the stick, stopped, back in, ashore, and her line.</summary>
        [UnityTest, Timeout(300_000)]
        public IEnumerator OnAPad_RowOutComeBackAndTieUp()
        {
            _wantsPad = true;
            yield return Begin(onTheSlip: false);
            Transform dory = GameObject.Find("Dory").transform;
            Rect pier = StPetersWharf.WholeFootprint();
            var planks = new Vector2(pier.xMax - StPetersLandingLayout.StandingInset, pier.yMax - StPetersLandingLayout.StandingInset);
            // The top of a tide, so the way up is a step rather than a climb of the wharf's ladder.
            double now = GameServices.Clock.TotalSeconds, day = GameServices.Config.SecondsPerDay;
            float top = float.MinValue;
            for (int i = 0; i < 96 * 6; i++)
            {
                double at = now + i * day / 96.0, h = at / day % 1.0 * 24.0;
                if (h >= 7.0 && h <= 18.0) top = Mathf.Max(top, GameServices.Environment.WaterLevelAt(at));
            }
            yield return GoToWater(at => GameServices.Environment.WaterLevelAt(at) >= top - 0.05f);
            yield return BoardHer();
            yield return SitToHer("A sits him to the oars");

            Vector2 berth = dory.position;
            var body = dory.GetComponent<Rigidbody2D>();
            yield return RowToward(dory, berth + SeawardFrom(berth) * 30f, 12f, 60f);
            float off = Vector2.Distance(berth, dory.position);
            Say($"rowed out {off:0.0} m");
            Assert.Greater(off, 8f, "the stick rows her off");
            float way = body.linearVelocity.magnitude;
            _padNow.rightTrigger = 1f;
            Send();
            yield return Frames(90);
            _padNow.rightTrigger = 0f;
            Send();
            Say($"RT held: {way:0.00} -> {body.linearVelocity.magnitude:0.00} m/s");
            yield return Press(GamepadButton.West);
            yield return Frames(20);
            Say("X aboard: " + (_said.Count > 0 ? _said[_said.Count - 1] : "nothing said"));
            yield return Press(GamepadButton.West);

            yield return RowToward(dory, berth, 4f, 120f);
            // In against the planks until they are in reach, up, and ashore. The wind may carry her off while he gets
            // up, and then he sits down and brings her in again, as anybody would.
            for (int tries = 1; tries <= 4 && _switcher.Mode != ControlMode.OnFoot; tries++)
            {
                if (_switcher.Mode == ControlMode.OnDeck) yield return SitToHer("A sits him down again");
                float until = Time.time + 60f;
                while (Time.time < until && !_switcher.CanStepAshore()) yield return RowToward(dory, planks, 0.2f, 0.2f);
                Say($"try {tries}: she at {(Vector2)dory.position}, berth {berth}, planks {planks}; ashore {_switcher.CanStepAshore()}");
                yield return Press(GamepadButton.South);
                for (int k = 0; k < 60 && _switcher.Mode == ControlMode.Aboard; k++) yield return null;
                // He turns to the planks: the stick toward them until the press would be the step.
                int pushed = 0;
                for (; pushed < 90 && _switcher.CanStepAshore() && !_switcher.StepAshoreOnThisPress(); pushed++)
                {
                    _padNow.leftStick = (LandingBeside(planks) - (Vector2)_player.position).normalized;
                    Send();
                    yield return null;
                }
                yield return Stick(Vector2.zero, 2);
                Say($"  turned to the planks in {pushed} frames");
                Say($"  {_switcher.Mode}, he at {(Vector2)_player.position}, she at {(Vector2)dory.position}, landing {LandingBeside(planks)}; ashore {_switcher.StepAshoreOnThisPress()}");
                if (!_switcher.StepAshoreOnThisPress()) continue;
                yield return Press(GamepadButton.South);
                for (int k = 0; k < 900 && _switcher.IsBoardingMove; k++) yield return null;
                yield return Frames(10);
                Say($"  then {_switcher.Mode}, he at {(Vector2)_player.position}, she at {(Vector2)dory.position}");
            }
            Assert.AreEqual(ControlMode.OnFoot, _switcher.Mode, "A steps him ashore");
            yield return Frames(30);
            Assert.IsTrue(StandableSurfaces.TryGetDeckElevationNow(_player.position, out _), "onto the planks, and not into the water");
            BoatMooring mooring = Object.FindObjectsByType<BoatMooring>(FindObjectsSortMode.None).First(m => m.gameObject == dory.gameObject);
            Say($"ashore at {(Vector2)_player.position}, she lies at {(Vector2)dory.position}, line {mooring.State}");
            Assert.IsTrue(_switcher.CanToggleMooring(), "her line is in reach");
            // Beside a bollard his hands make her line fast, and that takes them a moment; anywhere else it is done at once.
            bool held = mooring.IsHeld;
            int lines = mooring.LineCount;
            var line = _player.GetComponent<DockLineHands>();
            DockLineOffer offer = line.Offer;
            yield return Press(GamepadButton.West);
            Say($"X with the line {(held ? "in his hand" : "not in his hand")}, {lines} on, offered {offer.Press}: {mooring.State}, his hands at it {line.IsBusy}");
            Assert.IsTrue(line.IsBusy || mooring.IsHeld != held || mooring.LineCount != lines, "X is seen to do something");
            for (float until = Time.time + 6f; Time.time < until && line.IsBusy;) yield return null;
            Say($"  then {mooring.State}, {mooring.LineCount} on");
            if (offer.Press == DockLinePress.Nothing) Assert.AreNotEqual(held, mooring.IsHeld, "X ties it, or takes it back");
            else Assert.AreEqual(lines + (offer.Press == DockLinePress.Throw ? 1 : -1), mooring.LineCount, "X puts her line on, or takes it off");
            if (held) Assert.IsFalse(mooring.IsHeld, "X ties her");
            OnlyThePadWasTouched();
        }

        /// <summary>To her helm on his own feet: push toward it until the press would sit him down, and press.</summary>
        private IEnumerator SitToHer(string why)
        {
            for (int i = 0; i < 240 && !_switcher.TakesTheHelmOnThisPress(); i++)
            {
                _padNow.leftStick = ((Vector2)_switcher.HelmWorldPosition - (Vector2)_player.position).normalized;
                Send();
                yield return null;
            }
            yield return Stick(Vector2.zero, 2);
            var deck = _player.GetComponent<DeckWalkController>();
            Say($"to her helm: he at {(Vector2)_player.position} (deck {deck.DeckLocalPosition}), helm {(Vector2)_switcher.HelmWorldPosition} (deck {_switcher.HelmDeckOffset()}), " +
                $"{Vector2.Distance(_player.position, _switcher.HelmWorldPosition):0.00} m; in reach {_switcher.WithinHelmReach()}, a ladder first {_switcher.LooksAtALadderAshore()}");
            Assert.IsTrue(_switcher.TakesTheHelmOnThisPress(), "he walked to her helm");
            yield return Press(GamepadButton.South);
            for (int i = 0; i < 90 && _switcher.Mode != ControlMode.Aboard; i++) yield return null;
            Assert.AreEqual(ControlMode.Aboard, _switcher.Mode, why);
        }

        /// <summary>The scene's own tide and weather, with the wind held.</summary>
        private sealed class HeldWind : IEnvironmentService
        {
            public IEnvironmentService Of;
            public Vector2 Wind;
            public int WorldSeed => Of.WorldSeed;
            public WeatherSeeds WeatherSeeds => Of.WeatherSeeds;
            public TideProfile ActiveTideProfile { get => Of.ActiveTideProfile; set => Of.ActiveTideProfile = value; }
            public EnvironmentSample Sample()
            {
                EnvironmentSample e = Of.Sample();
                return new EnvironmentSample(Wind, e.CurrentVector, e.TideHeight, e.SeaState, e.Visibility, e.SeaState01);
            }
            public float TideHeightAt(double t) => Of.TideHeightAt(t);
            public float WaterLevelAt(double t) => Of.WaterLevelAt(t);
            public float SeaState01At(double t) => Of.SeaState01At(t);
        }

        /// <summary>The sailing dinghy: aboard, to the tiller, away close-hauled, about, and up from the tiller. The
        /// stick is all of her: she trims her own sheet, on the keys as on a pad.</summary>
        [UnityTest, Timeout(300_000)]
        public IEnumerator OnAPad_TheSailingDinghy()
        {
            _wantsPad = true;
            yield return Begin(onTheSlip: false);
            GameObject hers = GameObject.Find("Dory");
            var hull = UnityEditor.AssetDatabase.LoadAssetAtPath<BoatHullDef>("Assets/_Project/Data/Boats/SailingDinghy.asset");
            Assert.IsNotNull(hull);
            RepairLedger.MarkRepaired(_save.Current, hull.Id);
            Vector2 seaward = SeawardFrom(hers.transform.position);
            float windFrom = BoatKinematics.BearingDegrees(seaward);
            IEnvironmentService was = GameServices.Environment;
            GameServices.Environment = new HeldWind { Of = was, Wind = -seaward * SailDrive.ToMetresPerSecond(10f) };
            try
            {
                hers.GetComponent<DevBoatPicker>().Show(hull);
                yield return Frames(5);
                yield return BoardHer();
                yield return SitToHer("A takes the tiller");
                SailMeshLayer sail = hers.GetComponentInChildren<SailMeshLayer>();
                Assert.IsNotNull(sail, "her sail is drawn");
                var body = hers.GetComponent<Rigidbody2D>();
                float Off() => Mathf.DeltaAngle(windFrom, BoatKinematics.BearingDegrees(hers.transform.up));

                float until = Time.time + 25f;
                while (Time.time < until && !(Mathf.Abs(Off() - 55f) < 8f && body.linearVelocity.magnitude > 1f))
                {
                    _padNow.leftStick = new Vector2(Mathf.Clamp(Mathf.DeltaAngle(Off(), 55f) / 20f, -1f, 1f), 0f);
                    Send();
                    yield return null;
                }
                float before = sail.HelmSide;
                Say($"close-hauled: {Off():0} off the wind, {body.linearVelocity.magnitude:0.0} m/s, helm side {before:0.0}");
                Assert.AreEqual(55f, Off(), 12f, "the stick lays her on the wind");
                Assert.Greater(body.linearVelocity.magnitude, 0.8f, "and she sails");

                _padNow.leftStick = Vector2.left;
                Send();
                until = Time.time + 12f;
                while (Time.time < until && Off() > -50f) yield return null;
                yield return Stick(Vector2.zero, 30);
                Say($"about: {Off():0} off the wind, helm side {sail.HelmSide:0.0}");
                Assert.Less(Off(), -40f, "stick left turns her left, through the wind");
                Assert.Less(sail.HelmSide * before, 0f, "and the helm crosses with her");

                yield return Press(GamepadButton.South);
                for (int i = 0; i < 90 && _switcher.Mode == ControlMode.Aboard; i++) yield return null;
                Assert.AreEqual(ControlMode.OnDeck, _switcher.Mode, "A lets the tiller go");
                OnlyThePadWasTouched();
            }
            finally { GameServices.Environment = was; }
        }

        /// <summary>Where the switcher would set him down, which is the edge a player sees beside her and looks at.</summary>
        private Vector2 LandingBeside(Vector2 otherwise)
        {
            var asked = new object[] { Vector3.zero };
            var find = typeof(ControlSwitcher).GetMethod("TryShoreLanding",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(find, "the switcher's own landing");
            return (bool)find.Invoke(_switcher, asked) ? (Vector2)(Vector3)asked[0] : otherwise;
        }

        private static Vector2 SeawardFrom(Vector2 at)
        {
            Vector2 best = Vector2.right;
            float deepest = float.MaxValue;
            for (int k = 0; k < 16; k++)
            {
                var way = new Vector2(Mathf.Cos(k * Mathf.PI / 8f), Mathf.Sin(k * Mathf.PI / 8f));
                float worst = float.MinValue;
                for (float r = 4f; r <= 30f; r += 2f) worst = Mathf.Max(worst, GameServices.TidalTerrain.ElevationAt(at + way * r));
                if (worst < deepest) { deepest = worst; best = way; }
            }
            return best;
        }

        private IEnumerator RowToward(Transform boat, Vector2 to, float near, float seconds)
        {
            float until = Time.time + seconds;
            while (Time.time < until && Vector2.Distance(boat.position, to) > near)
            {
                float off = Vector2.SignedAngle(boat.up, to - (Vector2)boat.position);   // positive: to her left, and she turns the way the stick is pushed
                _padNow.leftStick = Mathf.Abs(off) > 50f ? new Vector2(-Mathf.Sign(off), 0f)
                                  : Mathf.Abs(off) > 12f ? new Vector2(-Mathf.Sign(off), 1f).normalized : Vector2.up;
                Send();
                yield return null;
            }
            yield return Stick(Vector2.zero, 2);
        }

        /// <summary>The quad, the trike and the dirt bike by the store: on, away, braked, backed up, turned, off.</summary>
        [UnityTest, Timeout(300_000)]
        public IEnumerator OnAPad_TheThreeMachinesByTheStore()
        {
            _wantsPad = true;
            yield return Begin(onTheSlip: true);
            foreach (string name in new[] { StPetersMachines.QuadName, StPetersMachines.TrikeName, StPetersMachines.EnduroName })
            {
                GameObject machine = GameObject.Find(name);
                Assert.IsNotNull(machine, name);
                var seat = (IDriveSeat)machine.GetComponentInChildren<IDriveSeat>();
                var dials = (IDriveReadout)seat;
                yield return StandAt(seat.DoorWorldPosition);
                string offered = InteractVerb.CurrentCandidateId;
                yield return Press(GamepadButton.South);
                for (int i = 0; i < 90 && _switcher.Mode != ControlMode.Driving; i++) yield return null;
                Say($"{name}: offered {offered}; mode {_switcher.Mode}, {Vector2.Distance(_player.position, machine.transform.position):0.0} m from her middle");
                Assert.AreEqual(ControlMode.Driving, _switcher.Mode, name + ": A gets him on");
                Assert.Less(Vector2.Distance(_player.position, machine.transform.position), 0.8f, "on this one, and not her neighbour");

                // Out of the lot and back: half a pull, a full one with the wheel over, a firm brake, then astern.
                Vector2 stood = machine.transform.position;
                _padNow.rightTrigger = 0.5f;
                Send();
                yield return Frames(15);
                float half = dials.Reading.Throttle;
                _padNow.rightTrigger = 1f;
                _padNow.leftStick = Vector2.left;
                Send();
                yield return Frames(10);
                float full = dials.Reading.Throttle, steer = dials.Reading.Steer, speed = dials.Reading.SpeedMetersPerSecond;
                float went = Vector2.Distance(stood, machine.transform.position);
                Say($"{name}: throttle {half:0.00} then {full:0.00}, steer {steer:0.00}, {speed:0.0} m/s after {went:0.0} m");
                Assert.That(half, Is.InRange(0.3f, 0.7f), "half a pull is half the throttle");
                Assert.AreEqual(1f, full, 0.01f);
                Assert.Greater(steer, 0.1f, "left is left");
                Assert.Greater(speed, 1.5f, "she rides off");
                _padNow.leftStick = Vector2.zero;
                _padNow.rightTrigger = 0f;
                _padNow.leftTrigger = 1f;
                Send();
                yield return Frames(3);
                Assert.IsTrue(dials.Reading.Brake, "the left trigger brakes while she rolls");
                float astern = 0f;
                for (int i = 0; i < 60; i++)
                {
                    yield return null;
                    astern = Mathf.Min(astern, dials.Reading.SpeedMetersPerSecond);
                }
                Say($"  left trigger held: {astern:0.0} m/s");
                Assert.Less(astern, -0.5f, "and then backs her up");
                _padNow.leftTrigger = 0f;
                Send();
                yield return Frames(90);
                yield return Press(GamepadButton.South);
                for (int i = 0; i < 90 && _switcher.Mode == ControlMode.Driving; i++) yield return null;
                Assert.AreEqual(ControlMode.OnFoot, _switcher.Mode, name + ": A gets him off");
                yield return Frames(20);
            }
            OnlyThePadWasTouched();
        }

        /// <summary>The camper's door asks before it takes his money: no first, then away, then yes.</summary>
        [UnityTest, Timeout(300_000)]
        public IEnumerator TheCampersDoor_AsksBeforeItIsBought()
        {
            yield return Begin(onTheSlip: true);
            yield return TheDoorAsks(() => Tap(Key.F), () => Tap(Key.E), () => Tap(Key.Escape), () => Tap(Key.DownArrow));
        }

        /// <summary>The ferry's landing is not built, so the spot is put beside the camper: no first, away, then
        /// yes, the scene, the card and its button, every press a real one.</summary>
        [UnityTest, Timeout(300_000)]
        public IEnumerator TheFerry_AsksBeforeSheSails()
        {
            yield return Begin(onTheSlip: true);
            yield return SheAsks(() => Tap(Key.E), () => Tap(Key.Escape), () => Tap(Key.DownArrow), () => Tap(Key.Enter));
        }

        [UnityTest, Timeout(300_000)]
        public IEnumerator OnAPad_TheFerry_AsksBeforeSheSails()
        {
            _wantsPad = true;
            yield return Begin(onTheSlip: true);
            yield return SheAsks(() => Press(GamepadButton.South), () => Press(GamepadButton.East),
                                 () => Press(GamepadButton.DpadDown), () => Press(GamepadButton.South));
            OnlyThePadWasTouched();
        }

        private IEnumerator SheAsks(System.Func<IEnumerator> press, System.Func<IEnumerator> away,
                                    System.Func<IEnumerator> down, System.Func<IEnumerator> submit)
        {
            bool? was = DemoBuild.Override;
            DemoFerryDef ferry = Object.Instantiate(Resources.Load<DemoFerryDef>(DemoFerry.ResourceName));
            var host = new GameObject("Boarding");
            int toTitle = 0;
            try
            {
                HomeDoor door = Object.FindObjectsByType<HomeDoor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                    .Single(d => d.Home.Id == "home.ginny_lot_camper");
                ferry.Stands = true;
                ferry.BoardAt = (Vector2)door.transform.position + new Vector2(0f, -6f);
                DemoFerry.Load(ferry);
                DemoBuild.Override = true;
                DemoClosingCard.Listen();
                DemoClosingCard.Leave = () => toTitle++;
                host.AddComponent<FerryBoarding>().OnRegion(new RegionReported(ferry.RegionId));
                GameServices.Clock.SeekTo((19 + 8.0 / 24.0) * GameServices.Config.SecondsPerDay);
                yield return StandAt(ferry.BoardAt);
                Assert.Less(Vector2.Distance(_player.position, ferry.BoardAt), ferry.ReachMeters, "he stands at the spot");

                yield return press();
                Assert.IsTrue(InteractChooser.IsOpen, "the press asks, and does not answer itself");
                TheListAsks(ferry.QuestionText);
                Assert.AreEqual(0, InteractChooser.Rows.Selected, "no is chosen first");
                yield return press();
                Assert.IsFalse(InteractChooser.IsOpen, "no puts it away");
                TheQuestionIsGone(ferry.QuestionText);
                yield return press();
                Assert.IsTrue(InteractChooser.IsOpen);
                yield return away();
                Assert.IsFalse(InteractChooser.IsOpen, "and so does backing out");
                Assert.IsFalse(DemoWeek.Sailing);
                Assert.IsFalse(DemoWeek.Ended);

                yield return press();
                yield return down();
                yield return press();
                Assert.IsTrue(DemoWeek.Ended, "yes ends it");
                Assert.IsTrue(DemoClosingCard.SceneShowing, "the scene, not skipped by the press that said yes");
                yield return new WaitForSecondsRealtime(ferry.SkipAfterSeconds + 0.3f);
                yield return submit();
                Assert.IsTrue(DemoClosingCard.IsOpen && !DemoClosingCard.SceneShowing, "a press goes on to the card");
                yield return submit();
                for (int i = 0; i < 10 && toTitle == 0; i++) yield return null;
                Assert.AreEqual(1, toTitle, "and the next one leaves for the title");
            }
            finally
            {
                DemoClosingCard.CloseIfOpen();
                DemoClosingCard.Leave = null;
                DemoWeek.EndSailing();
                DemoFerry.Load(null);
                DemoBuild.Override = was;
                Object.Destroy(ferry);
                Object.Destroy(host);
            }
        }

        [UnityTest, Timeout(300_000)]
        public IEnumerator OnAPad_TheCampersDoor_AsksBeforeItIsBought()
        {
            _wantsPad = true;
            yield return Begin(onTheSlip: true);
            yield return TheDoorAsks(() => Press(GamepadButton.West), () => Press(GamepadButton.South),
                                     () => Press(GamepadButton.East), () => Press(GamepadButton.DpadDown));
            OnlyThePadWasTouched();
        }

        private IEnumerator TheDoorAsks(System.Func<IEnumerator> ask, System.Func<IEnumerator> confirm,
                                        System.Func<IEnumerator> away, System.Func<IEnumerator> down)
        {
            HomeDoor door = Object.FindObjectsByType<HomeDoor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Single(d => d.Home.Id == "home.ginny_lot_camper");
            for (int k = 0; k < 8 && !door.PlayerIsAtTheDoor; k++)
            {
                float a = k * Mathf.PI / 4f;
                yield return StandAt((Vector2)door.transform.position + new Vector2(Mathf.Cos(a), Mathf.Sin(a)));
            }
            Assert.IsTrue(door.PlayerIsAtTheDoor, "he stands at the camper's door");
            GameServices.Wallet.Add(door.Home.Price + 50);
            int money = GameServices.Wallet.Money;

            yield return ask();
            Assert.IsTrue(InteractChooser.IsOpen, "the press asks, and does not answer itself");
            string question = HomeDoor.QuestionFor(door.Home);
            StringAssert.Contains(MoneyFormat.Balance(door.Home.Price), question);
            TheListAsks(question);
            Assert.AreEqual(0, InteractChooser.Rows.Selected, "no is chosen first");
            yield return confirm();
            Assert.IsFalse(InteractChooser.IsOpen, "no puts it away");
            TheQuestionIsGone(question);
            yield return ask();
            Assert.IsTrue(InteractChooser.IsOpen);
            yield return away();
            Assert.IsFalse(InteractChooser.IsOpen, "and so does backing out");
            Assert.AreEqual(money, GameServices.Wallet.Money, "neither costs anything");
            Assert.IsFalse(door.IsOwned);

            yield return ask();
            yield return down();
            yield return confirm();
            Assert.IsTrue(door.IsOwned, "yes buys it");
            Assert.AreEqual(money - door.Home.Price, GameServices.Wallet.Money);
        }

        /// <summary>What is on the screen while the list is open: the question whole, inside the frame, and the frame
        /// inside the screen.</summary>
        private void TheListAsks(string question)
        {
            InteractChooserView view = InteractChooserView.Instance;
            UnityEngine.UI.Text drawn = view.ShownHeading;
            Say("the list asks: " + drawn.text.Replace("\n", " / ") + " [" + view.ShownRow(0) + "] [" + view.ShownRow(1) + "]");
            Assert.IsTrue(view.IsShowing && drawn.isActiveAndEnabled && drawn.canvas != null && drawn.canvas.isActiveAndEnabled,
                "the question is on the screen while he chooses");
            Assert.AreEqual(question, drawn.text.Replace("\n", " "));
            Assert.LessOrEqual(drawn.preferredWidth, drawn.rectTransform.rect.width, "no line runs out of its place");
            Inside(view.ShownPanel, drawn.rectTransform);
            Inside((RectTransform)drawn.canvas.rootCanvas.transform, view.ShownPanel);
        }

        private void TheQuestionIsGone(string question)
        {
            Assert.IsFalse(InteractChooserView.Instance.ShownHeading.gameObject.activeInHierarchy, "the question goes with its answer");
            Assert.IsFalse(_said.Contains(question), "and no note asks it again afterwards");
        }

        private static void Inside(RectTransform frame, RectTransform part)
        {
            var corners = new Vector3[4];
            part.GetWorldCorners(corners);
            Rect r = frame.rect;
            foreach (Vector3 corner in corners)
            {
                Vector2 p = frame.InverseTransformPoint(corner);
                Assert.IsTrue(p.x >= r.xMin - 0.5f && p.x <= r.xMax + 0.5f && p.y >= r.yMin - 0.5f && p.y <= r.yMax + 0.5f,
                    part.name + " stands inside " + frame.name + ": " + p + " in " + r);
            }
        }

        /// <summary>The night: the bed's question answered with the pad, in the pad's words.</summary>
        [UnityTest, Timeout(300_000)]
        public IEnumerator OnAPad_SleepTheNight()
        {
            _wantsPad = true;
            yield return Begin(onTheSlip: true);
            yield return Stick(Vector2.left, 10);   // the pad is the device in use
            GameServices.Clock.SeekTo(GameServices.Clock.TotalSeconds + GameServices.Config.SecondsPerDay * 11.0 / 24.0);
            yield return Frames(10);
            InteriorBed bed = Object.FindObjectsByType<InteriorBed>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(b => b.IsPlayerBed);
            yield return StandAt(bed.WorldPosition);
            // The room's own door is another test's: he is asked the bed's question where he stands.
            SleepFlow.ChooserPresent = true;   // the shell says so when a game begins; this class begins without it
            Assert.IsTrue(bed.Rest(_player.position), "the bed takes him");
            yield return Frames(5);
            Say($"the bed asks: {SleepFlow.Phase}; {(_said.Count > 0 ? _said[_said.Count - 1] : "nothing")}");
            Assert.AreEqual(SleepPhase.Choosing, SleepFlow.Phase);
            StringAssert.Contains("A: sleep", _said[_said.Count - 1]);
            string before = _said[_said.Count - 1];
            yield return Press(GamepadButton.DpadLeft);
            Assert.AreNotEqual(before, _said[_said.Count - 1], "d-pad left is an hour less");
            Assert.IsFalse(TidePanel.IsOpen, "and not the tide table");
            yield return Press(GamepadButton.South);
            Assert.AreNotEqual(SleepPhase.Choosing, SleepFlow.Phase, "A sleeps");
            int day = GameServices.Clock.DayIndex;
            for (int i = 0; i < 1200 && SleepFlow.Phase != SleepPhase.Awake; i++) yield return null;
            Assert.AreEqual(SleepPhase.Awake, SleepFlow.Phase, "and he wakes");
            Say($"day {day + 1} -> {GameServices.Clock.DayIndex + 1}, {GameServices.Clock.HourOfDay:0.0} h");
            OnlyThePadWasTouched();
        }
    }
}
