using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;
using HiddenHarbours.Economy.OwnLot;
using HiddenHarbours.Tests.Support;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>The camper's test lot worked in its own scene, straight and on a slant.</summary>
    public sealed class OwnLotGreyPlayTests : LotStage
    {
        protected override string ScenePath => "Assets/Tests/Scenes/OwnLotGrey.unity";

        [UnityTest]
        public IEnumerator ThreeDaysArePlayedStraightAndOnASlant([Values(0, 1)] int heading)
        {
            _place.Begin(_place.Def, heading);
            LotRoutine hand = Hand();
            Play(hand, hand.ThreeDays());
            Lot lot = _place.Lot;
            Assert.That(lot.Day, Is.EqualTo(3));
            Assert.That(lot.Built, Is.EqualTo(4));
            Assert.That(lot.CoinsTaken, Is.GreaterThan(0));
            Assert.That(hand.Seconds, Is.LessThan(12 * 60));
            string said = string.Format(CultureInfo.InvariantCulture, "[lot] heading {0}: three days in {1:0} s of play, {2} heaps, {3} coins", heading, hand.Seconds, lot.Cleared, lot.CoinsTaken);
            TestContext.WriteLine(said);
            Debug.Log(said);
            _place.Buttons = () => default;
            for (int i = 0; i < 6 * 60; i++) _place.Advance(Frame);
            Assert.That(_place.Pictures.AlbumShown, Is.True, "the first morning beside this one");
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheRealKeysWorkIt()
        {
            InputSettings before = InputSystem.settings, mine = Object.Instantiate(before);
            mine.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            mine.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = mine;
            var keys = InputSystem.AddDevice<Keyboard>();
            try
            {
                _place.Buttons = null;
                _place.enabled = true;
                yield return Press(keys, () => _place.Pictures.CardShown, Key.F1);
                yield return Press(keys, () => !_place.Pictures.CardShown, Key.E);
                Assert.That(_place.Hands.Asleep, Is.False, "putting the card away does nothing else");
                yield return Press(keys, () => _place.Pictures.Frame.Heading == 1, Key.Digit2);
                yield return Press(keys, () => _place.Pictures.Frame.Heading == 0, Key.Digit1);
                yield return Press(keys, () => _place.Walker.Across > 8.4f, Key.D);
                yield return Press(keys, () => _place.Walker.AtNail, Key.W);
                yield return Press(keys, () => _place.Lot.Floor.ClipboardHolder == LotGrey.Me, Key.E);
                yield return Press(keys, () => _place.Hands.Chosen != null, Key.Q);
                Facing was = _place.Hands.ChosenFacing;
                yield return Press(keys, () => _place.Hands.ChosenFacing != was, Key.R);
                yield return Press(keys, () => _place.Hands.Chosen == null, Key.Backspace);
                yield return Press(keys, () => _place.Lot.Floor.ClipboardHolder == null, Key.E);
                yield return Press(keys, () => _place.Walker.Across < 6.6f, Key.A);
                yield return Press(keys, () => _place.Lot.Find(_place.Walker.Target)?.Kind == LotKind.Camper, Key.W);
                yield return Press(keys, () => _place.Lot.Day == 1, Key.E);
            }
            finally
            {
                _place.enabled = false;
                InputSystem.RemoveDevice(keys);
                InputSystem.settings = before;
                Object.Destroy(mine);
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
        public IEnumerator ALotStandingStillMakesNoGarbage([Values(0, 1)] int heading)
        {
            _place.Begin(_place.Def, heading);
            Play(Hand(), Hand().FirstDay());
            yield return null;
            long least = LeastGarbage();
            Assert.That(least, Is.Zero, "bytes in a second");
        }

        /// <summary>The same things on the same squares, a running belt among them, on a straight lot and on a slanted one.</summary>
        [UnityTest]
        public IEnumerator TheSameLayoutStraightAndOnASlant()
        {
            try
            {
                OpenPictures("layout", 1920, 1080);
                var ends = new List<string>();
                for (int heading = 0; heading < FloorFrame.Headings; heading++)
                {
                    _place.Begin(_place.Def, heading);
                    _place.Pictures.ShowCard(false);
                    Lot lot = _place.Lot;
                    LotRoutine hand = Hand();
                    Play(hand, hand.FirstDay());
                    string factory = "Assets/_Project/Data/Factory/";
                    FactoryPieceSpec belt = AssetDatabase.LoadAssetAtPath<FactoryPieceDef>(factory + "Belt.asset").BuildSpec();
                    for (int col = 1; col < 9; col++)
                    {
                        FactoryPiece it = lot.Floor.Place(belt, new FloorCell(col, 4), Facing.Right);
                        if (col > 3) break;
                        if (col % 2 == 1) lot.Floor.StartWith(it, FactoryGoods.RinsedTray);
                    }
                    _place.Buttons = () => default;
                    for (int i = 0; i < 40; i++) _place.Advance(Frame);
                    Shoot("heading-" + heading);
                    string all = "";
                    for (int i = 0; i < lot.Floor.PieceCount; i++)
                    {
                        FactoryPiece it = lot.Floor.PieceAt(i);
                        all += it.Spec.Id + " " + it.At.Col + "," + it.At.Row + " " + it.Facing + "; ";
                    }
                    ends.Add(all);
                    yield return null;
                }
                Assert.That(ends, Is.All.EqualTo(ends[0]));
            }
            finally { ClosePictures(); }
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator Film()
        {
            const float Step = 1f / 30f;
            try
            {
                OpenPictures("film", 1280, 720);
                _place.Begin(_place.Def, 0);
                _place.Sounds.Started = (clip, loud) => _said.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0:0.000}\t{1}\t{2:0.00}\t{3}", _seconds, AssetDatabase.GetAssetPath(clip), loud, _every));
                LotRoutine hand = Hand(true);
                void Part(string name, IEnumerable<FactoryButtons> round, int every)
                {
                    _every = every;
                    Note(name + " x" + every);
                    Play(hand, round, Step, Roll);
                }
                IEnumerable<FactoryButtons> Until(float hour)
                {
                    while (_place.Lot.HourOfDay < hour) yield return default;
                }
                IEnumerable<FactoryButtons> Rest(float seconds) => hand.Wait(seconds);
                Part("day one", Rest(0.6f), 1);
                Part("clearing", hand.Clear(4, 5), 3);
                Part("clipboard", hand.Clipboard(), 1);
                Part("salting table", hand.SetDown(LotKind.SaltTable, 4, 5), 1);
                Part("rack", hand.SetDown(LotKind.DryRack, 7, 4), 2);
                Part("clipboard back", hand.Clipboard(), 3);
                Part("fish", hand.SaltAndHang(), 2);
                Part("boards", hand.Clear(7, 6), 6);
                Part("garden", Chain(() => hand.Clipboard(), () => hand.SetDown(LotKind.GardenBed, 7, 6), () => hand.Clipboard(),
                    () => hand.Use(_place.Lot.First(LotKind.GardenBed)), () => hand.Use(_place.Lot.First(LotKind.GardenBed))), 5);
                Part("bed", hand.Sleep(), 2);
                Part("second morning", Rest(3.2f), 1);
                Part("second day", hand.SecondDay(), 9);
                Part("waiting for the first neighbour", Until(8.6f), 12);
                Part("a neighbour", Until(9.55f), 5);
                Part("bed again", hand.Sleep(), 2);
                Part("third morning", Rest(3.4f), 1);
                Part("third day", hand.ThirdDay(), 4);
                Note("end");
                yield return null;
            }
            finally { ClosePictures(); }
        }

    }
}
