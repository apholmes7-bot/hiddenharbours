using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;
using HiddenHarbours.Tests.Support;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>The grey test floor, worked through its own buttons: it can be put right, it runs, and it is quick.</summary>
    public sealed class FactoryGreyFloorPlayTests
    {
        private const string ScenePath = "Assets/Tests/Scenes/FactoryGreyFloor.unity";
        private const string FilmVariable = "HH_FACTORY_FILM";
        private const float Frame = 1f / 60f;

        private FactoryGreyFloor _place;

        [UnitySetUp]
        public IEnumerator Open()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            _place = Object.FindAnyObjectByType<FactoryGreyFloor>();
            Assert.That(_place, Is.Not.Null);
            _place.enabled = false;   // the tests hand it every frame themselves
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            Scene opened = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("After the grey floor " + Guid.NewGuid().ToString("N")));
            yield return SceneManager.UnloadSceneAsync(opened);
        }

        private FactoryRoutine Hand(bool runs = false) => new FactoryRoutine(_place.Floor, _place.Walker) { Runs = runs };

        private void Play(FactoryRoutine hand, IEnumerable<FactoryButtons> round, float step = Frame, Action after = null)
        {
            using IEnumerator<FactoryButtons> steps = round.GetEnumerator();
            bool more = true;
            FactoryButtons next = default;
            _place.Buttons = () => next;
            while (more)
            {
                next = hand.Next(steps, step, out more);
                _place.Advance(step);
                after?.Invoke();
            }
        }

        private long Packed() => new FactoryRoutine(_place.Floor, _place.Walker).Packed;

        [UnityTest]
        public IEnumerator TheLineCanBePutRightAndThenItRuns()
        {
            _place.Begin(_place.Apart);
            FactoryFloor floor = _place.Floor;
            Play(Hand(), Hand().PutTheLineRight());
            FactoryPiece at = floor.On(new FloorCell(1, 1));
            var line = new List<FactoryPieceKind>();
            for (; at != null; at = at.Next) line.Add(at.Kind);
            Assert.That(line.Count, Is.EqualTo(8), string.Join(" ", line));
            Assert.That(floor.ClipboardHolder, Is.Null);
            FactoryRoutine hand = Hand();
            Play(hand, hand.WithTheBelt(6));
            Assert.That(Packed(), Is.GreaterThanOrEqualTo(6));
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheThreeWaysOfWorkingAreMeasured()
        {
            const int Trays = 24;
            var seconds = new float[3];
            foreach (float pause in new[] { 0.6f, 0.15f })   // a first try, then hands that know the round
            {
                for (int way = 0; way < 3; way++)
                {
                    _place.Begin(_place.Whole, way == 2);
                    FactoryRoutine hand = Hand();
                    hand.HandSeconds = pause;
                    Play(hand, way == 0 ? hand.ByHand(Trays) : way == 1 ? hand.WithTheBelt(Trays) : hand.WithASecondWorker(Trays));
                    Assert.That(Packed(), Is.GreaterThanOrEqualTo(Trays));
                    seconds[way] = hand.Seconds / Trays;
                }
                if (pause > 0.5f) UnityEngine.Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "[factory] slow hands, seconds a tray: by hand {0:0.0}, with the belt {1:0.0}, with a second worker {2:0.0}", seconds[0], seconds[1], seconds[2]));
            }
            string said = string.Format(CultureInfo.InvariantCulture,
                "[factory] seconds a tray: by hand {0:0.0}, with the belt {1:0.0}, with a second worker {2:0.0}", seconds[0], seconds[1], seconds[2]);
            TestContext.WriteLine(said);
            UnityEngine.Debug.Log(said);
            Assert.That(seconds[1], Is.LessThan(seconds[0] * 0.8f));
            Assert.That(seconds[2], Is.LessThan(seconds[1] * 0.7f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheRealKeysAndTheRealPadWorkIt()
        {
            InputSettings before = InputSystem.settings, mine = Object.Instantiate(before);
            mine.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            mine.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = mine;
            var keys = InputSystem.AddDevice<Keyboard>();
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                _place.Buttons = null;
                _place.enabled = true;
                yield return Press(keys, () => _place.Pictures.CardShown, Key.F1);
                int orders = _place.Walker.Orders;
                yield return Press(keys, () => !_place.Pictures.CardShown, Key.E);
                Assert.That(_place.Walker.Orders, Is.EqualTo(orders), "putting the card away does nothing else");
                yield return Press(keys, () => _place.Floor.On(new FloorCell(7, 1)) != null, Key.Digit2);
                yield return Press(keys, () => _place.Walker.Across < 0.6f, Key.A);
                yield return Press(keys, () => _place.Walker.Down < 1.6f, Key.W);
                yield return Press(keys, () => _place.Floor.ClipboardHolder == FactoryGreyFloor.Me, Key.E);
                yield return Press(keys, () => _place.Walker.Down > 2.4f, Key.S);
                yield return Press(keys, () => _place.Walker.Across > 5.4f, Key.D);
                yield return Press(keys, () => _place.Walker.LookDown < -0.5f, Key.W);
                FactoryPiece belt = _place.Floor.On(new FloorCell(5, 1));
                Assert.That(_place.Walker.Target, Is.EqualTo(belt.Id));

                pad.MakeCurrent();
                InputSystem.QueueStateEvent(pad, new GamepadState(GamepadButton.South));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(pad, new GamepadState());
                yield return null;
                yield return null;
                Assert.That(belt.Facing, Is.EqualTo(Facing.Down), "a tap of A turns it");
                yield return Press(keys, () => belt.At.Row == 3, Key.E, Key.S);
                yield return Press(keys, () => belt.At.Row == 1, Key.Backspace);
            }
            finally
            {
                _place.enabled = false;
                InputSystem.RemoveDevice(keys);
                InputSystem.RemoveDevice(pad);
                InputSystem.settings = before;
                Object.Destroy(mine);
            }
        }

        /// <summary>
        /// The floor where things wear: a good line, the packing table shut off when it needs care, heads shaken,
        /// the ways, and mended once the plain table is moved. With a folder named it is filmed as well.
        /// </summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator OneTableInTheWayStopsTheLineAndMovingItMendsIt()
        {
            const float Step = 1f / 30f;
            bool films = !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable(FilmVariable));
            Action see = films ? Shoot : (Action)null;
            try
            {
                if (films) OpenFilm("d-placing");
                _place.Begin(_place.Wears, true);
                if (films) Listen();
                FactoryFloor floor = _place.Floor;
                FactoryRoutine hand = Hand();
                FactoryPiece table = floor.On(new FloorCell(8, 1)), plain = floor.On(new FloorCell(7, 3));
                FactoryFloor.Person packer = floor.FindPerson(FactoryGreyFloor.Helper), mender = floor.FindPerson(FactoryGreyFloor.Mender);
                Play(hand, hand.ToTheAisle(0.5f, 3.5f), Step);
                Until(hand, () => floor.On(new FloorCell(3, 1)).Uses == floor.On(new FloorCell(3, 1)).Spec.CareAfter - 1, Step);
                if (films) Note("a good line");
                Until(hand, () => floor.On(new FloorCell(3, 1)).Worn, Step, see);
                Until(hand, () => !floor.On(new FloorCell(3, 1)).Worn, Step, see);
                Play(hand, hand.Wait(0.7f), Step, see);

                Until(hand, () => table.Worn, Step);
                Play(hand, hand.ToTheNail(), Step);
                Play(hand, hand.ToTheAisle(8f, 4.5f), Step);
                Assert.That(table.Worn, Is.True, "still on the way there");
                if (films) Note("shut in");
                Play(hand, hand.Shove(Facing.Right, 1), Step, see);
                Play(hand, hand.Shove(Facing.Up, 1), Step, see);
                Assert.That(plain.At, Is.EqualTo(new FloorCell(8, 2)));
                Assert.That(floor.PeopleCanCome(table), Is.False);
                Play(hand, hand.Wait(0.4f), Step, see);
                Play(hand, hand.ToTheNail(), Step);
                Assert.That(floor.ClipboardHolder, Is.Null);
                if (films) Note("heads shaken");
                Assert.That(mender.Errand, Is.EqualTo(FloorErrand.SeeWhy));
                Play(hand, hand.Wait(5f), Step, see);
                Assert.That(packer.Post, Is.Null);
                _place.Pictures.WaysShown = true;
                if (films) Note("the ways");
                Play(hand, hand.Wait(2.6f), Step, see);

                Play(hand, hand.ToTheNail(), Step);
                Play(hand, hand.ToTheAisle(8.5f, 3.5f), Step);
                if (films) Note("one table moved");
                Play(hand, hand.Shove(Facing.Down, 1), Step, see);
                Play(hand, hand.Wait(0.8f), Step, see);
                _place.Pictures.WaysShown = false;
                Play(hand, hand.ToTheNail(), Step);
                if (films) Note("mended");
                Until(hand, () => !table.Worn, Step, see);
                Until(hand, () => packer.Working && table.ProgressMs > 1000, Step, see);
                Play(hand, hand.Wait(1.5f), Step, see);
                if (films) Note("end");
            }
            finally
            {
                if (_place.Pictures.Camera != null) _place.Pictures.Camera.targetTexture = null;
                CloseFilm();
            }
            yield return null;
        }

        private void Until(FactoryRoutine hand, Func<bool> done, float step, Action after = null)
        {
            for (float waited = 0f; !done(); waited += 0.1f)
            {
                Assert.That(waited, Is.LessThan(300f), "it never came");
                Play(hand, hand.Wait(0.1f), step, after);
            }
        }

        private static IEnumerator Press(Keyboard keys, Func<bool> until, params Key[] down)
        {
            keys.MakeCurrent();
            InputSystem.QueueStateEvent(keys, new KeyboardState(down));
            double began = Time.realtimeSinceStartupAsDouble;
            while (!until())
            {
                Assert.That(Time.realtimeSinceStartupAsDouble - began, Is.LessThan(15.0), "nothing came of " + string.Join("+", down));
                yield return null;
            }
            InputSystem.QueueStateEvent(keys, new KeyboardState());
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator EightyMachinesWithTraysMovingMakeNoGarbage()
        {
            const int Settle = 120, Frames = 600;
            // Without a graphics device the picture is left out; what the moving itself costs is counted all the same.
            bool draws = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
            var target = draws ? new RenderTexture(1280, 720, 24) : null;
            var dot = new Texture2D(1, 1, TextureFormat.RGB24, false);
            int sync = QualitySettings.vSyncCount, rate = Application.targetFrameRate;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            try
            {
                var frame = new double[2];
                var own = new double[2];
                var drawn = new double[2];
                for (int full = 0; full < 2; full++)
                {
                    FactoryFloor floor = FactoryBusyFloor.Build(_place.Whole, full == 1);
                    _place.Begin(floor, new FloorCell(0, 0), new FloorCell(0, floor.Spec.Rows), 0.2f, 15f);
                    _place.Buttons = () => default;
                    _place.Pictures.Camera.targetTexture = target;
                    _place.Pictures.Camera.enabled = false;   // drawn once a frame, by the call below
                    if (full == 1) Assert.That(floor.PieceCount, Is.GreaterThanOrEqualTo(80));
                    for (int i = 0; i < Settle; i++) { _place.Advance(Frame); yield return null; }
                    using var probe = new ManagedAllocationProbe();
                    long garbage = 0;
                    var watch = new Stopwatch();
                    var draw = new Stopwatch();
                    double began = Time.realtimeSinceStartupAsDouble;
                    for (int i = 0; i < Frames; i++)
                    {
                        probe.Begin();
                        watch.Start();
                        _place.Advance(Frame);
                        watch.Stop();
                        garbage += probe.End();
                        // Without a window nothing draws by itself, so the picture is asked for and waited for.
                        if (draws)
                        {
                            draw.Start();
                            _place.Pictures.Camera.Render();
                            RenderTexture.active = target;
                            dot.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
                            RenderTexture.active = null;
                            draw.Stop();
                        }
                        yield return null;
                    }
                    frame[full] = (Time.realtimeSinceStartupAsDouble - began) * 1000.0 / Frames;
                    drawn[full] = draw.Elapsed.TotalMilliseconds / Frames;
                    own[full] = watch.Elapsed.TotalMilliseconds / Frames;
                    Assert.That(garbage, Is.Zero, "allocations in " + Frames + " frames");
                    if (full == 1) Assert.That(Trays(floor), Is.GreaterThan(30), "the trays are really moving");
                }
                string said = string.Format(CultureInfo.InvariantCulture,
                    "[factory] a frame: empty floor {0:0.00} ms, with 80 machines {1:0.00} ms; the floor's own part {2:0.000} and {3:0.000} ms; the picture {4:0.00} and {5:0.00} ms; garbage 0 bytes",
                    frame[0], frame[1], own[0], own[1], drawn[0], drawn[1]);
                TestContext.WriteLine(said);
                UnityEngine.Debug.Log(said);
                Assert.That(own[1], Is.LessThan(4.0), "a quarter of a frame");
            }
            finally
            {
                _place.Pictures.Camera.targetTexture = null;
                _place.Pictures.Camera.enabled = true;
                if (draws) { target.Release(); Object.Destroy(target); }
                Object.Destroy(dot);
                QualitySettings.vSyncCount = sync;
                Application.targetFrameRate = rate;
            }
        }

        private static int Trays(FactoryFloor floor)
        {
            int total = 0;
            for (int i = 0; i < floor.PieceCount; i++) if (floor.PieceAt(i).Goods != FactoryGoods.None) total++;
            return total;
        }

        // ---- the film, only when asked for ----

        private string _film;
        private int _shot;
        private double _filmSeconds;
        private Texture2D _page;
        private RenderTexture _screen;
        private StreamWriter _said;

        private void OpenFilm(string name)
        {
            CloseFilm();
            _film = Path.Combine(System.Environment.GetEnvironmentVariable(FilmVariable), name);
            Directory.CreateDirectory(_film);
            _shot = 0; _filmSeconds = 0;
            _screen = new RenderTexture(1280, 720, 24);
            _page = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            _said = new StreamWriter(Path.Combine(_film, "sounds.txt"));
        }

        private void CloseFilm()
        {
            _said?.Dispose();
            _said = null;
            if (_screen != null) { _screen.Release(); Object.Destroy(_screen); Object.Destroy(_page); }
        }

        private void Listen() => _place.Sounds.Started = (clip, loud) => _said.WriteLine(string.Format(CultureInfo.InvariantCulture,
            "{0:0.000}\t{1}\t{2:0.00}", _filmSeconds, UnityEditor.AssetDatabase.GetAssetPath(clip), loud));

        private void Note(string what) => _said.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0:0.000}\tNOTE\t{1}", _filmSeconds, what));

        private void Shoot()
        {
            Camera eye = _place.Pictures.Camera;
            eye.targetTexture = _screen;
            UnityEngine.Rendering.SortingGroup.UpdateAllSortingGroups();
            eye.Render();
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = _screen;
            _page.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            RenderTexture.active = before;
            File.WriteAllBytes(Path.Combine(_film, _shot.ToString("00000") + ".jpg"), _page.EncodeToJPG(92));
            _shot++;
            _filmSeconds += 1.0 / 30.0;
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator Film()
        {
            string folder = System.Environment.GetEnvironmentVariable(FilmVariable);
            if (string.IsNullOrEmpty(folder)) Assert.Ignore("Films only when " + FilmVariable + " names a folder.");
            const float Step = 1f / 30f;
            try
            {
                OpenFilm("a-first-look");
                _place.Begin(_place.Apart);
                Listen();
                FactoryRoutine hand = Hand();
                Note("by hand");
                Play(hand, hand.ByHand(1), Step, Shoot);
                Note("put right");
                hand.Runs = true;
                Play(hand, hand.PutTheLineRight(), Step, Shoot);
                Note("runs");
                FactoryFloor floor = _place.Floor;
                for (int i = 0; i < floor.PieceCount; i++)
                    if (floor.PieceAt(i).Kind == FactoryPieceKind.PackingTable)
                        floor.AddWorker(FactoryGreyFloor.Helper, floor.PieceAt(i).StandingSquare, floor.PieceAt(i).Id);
                Play(hand, hand.WithASecondWorker(4), Step, Shoot);
                Note("end");
                yield return null;

                const int Same = 6;
                for (int way = 0; way < 3; way++)
                {
                    OpenFilm(new[] { "b-by-hand", "b-with-belt", "b-second-worker" }[way]);
                    _place.Begin(_place.Whole, way == 2);
                    Listen();
                    hand = Hand();
                    Play(hand, way == 0 ? hand.ByHand(Same) : way == 1 ? hand.WithTheBelt(Same) : hand.WithASecondWorker(Same), Step, Shoot);
                    Note("end");
                    yield return null;
                }
            }
            finally
            {
                _place.Pictures.Camera.targetTexture = null;
                CloseFilm();
            }
        }
    }
}
