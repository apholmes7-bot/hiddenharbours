using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using HiddenHarbours.Core.Placing;
using HiddenHarbours.Economy.Factory;
using HiddenHarbours.Economy.OwnLot;
using HiddenHarbours.Tests.Support;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>The rough lot with its real pictures, straight and on a slant.</summary>
    public sealed class OwnLotDrawnPlayTests : LotStage
    {
        protected override string ScenePath => "Assets/Tests/Scenes/OwnLotDrawn.unity";

        [UnityTest]
        public IEnumerator TwoRoughDaysArePlayed([Values(0, 1)] int heading)
        {
            _place.Begin(_place.Def, heading);
            _place.Pictures.ShowCard(false);
            LotRoutine hand = Hand();
            Play(hand, hand.TwoRoughDays());
            Assert.That(_place.Lot.Day, Is.EqualTo(2));
            Assert.That(_place.Lot.Built, Is.EqualTo(5));
            Assert.That(_place.Lot.First(LotKind.Camper).Tended, Is.EqualTo(2));
            Debug.Log(string.Format(CultureInfo.InvariantCulture, "[lot] drawn, heading {0}: two days in {1:0} s of play", heading, hand.Seconds));
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheDrawnLotStandingStillMakesNoGarbage()
        {
            _place.Begin(_place.Def, 1);
            LotRoutine hand = Hand();
            Play(hand, hand.RoughDay());
            yield return null;
            Assert.That(LeastGarbage(), Is.Zero, "bytes in a second");
        }

        [UnityTest]
        public IEnumerator TheSleeperIsSeenInTheCamperFromEverySide([NUnit.Framework.Range(0, 7)] int heading)
        {
            _place.Begin(_place.Def, heading);
            _place.Pictures.ShowCard(false);
            LotRoutine hand = Hand();
            int seen = 0;
            Play(hand, hand.Sleep(), Frame, () =>
            {
                SpriteRenderer sleeper = null, room = null;
                foreach (SpriteRenderer it in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
                {
                    if (!it.enabled || it.sprite == null) continue;
                    if (it.sprite.name.StartsWith("Me_sleep")) sleeper = it;
                    else if (it.sprite.name.StartsWith("CamperRoom_")) room = it;
                }
                if (sleeper == null || room == null) return;
                seen++;
                Assert.That(sleeper.sortingOrder, Is.GreaterThan(room.sortingOrder));
            });
            Assert.That(seen, Is.GreaterThan(10));
            yield return null;
        }

        private IEnumerable<FactoryButtons> Until(float hour)
        {
            while (_place.Lot.HourOfDay < hour) yield return default;
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator EveryHeadingFromMorningToNight()
        {
            try
            {
                OpenPictures("drawn", 1280, 720);
                for (int heading = 0; heading < FloorFrame.Headings; heading++)
                {
                    _place.Begin(_place.Def, heading);
                    _place.Pictures.ShowCard(false);
                    LotRoutine hand = Hand();
                    Play(hand, hand.Wait(0.5f));
                    Shoot("heading-" + heading + "-first-morning");
                    Play(hand, hand.RoughDay());
                    Shoot("heading-" + heading + "-worked");
                    Play(hand, Until(19.7f));
                    Shoot("heading-" + heading + "-evening");
                    Play(hand, hand.Sleep());
                    Play(hand, hand.Wait(3f));
                    Play(hand, hand.NextRoughDay());
                    Shoot("heading-" + heading + "-second-day");
                    yield return null;
                }
            }
            finally { ClosePictures(); }
        }

        private IEnumerable<FactoryButtons> PushIt(LotThing thing, int squares)
        {
            FloorCell from = thing.Piece.At;
            Vector2 way = new Vector2(thing.Piece.At.Col + 0.5f * thing.Def.Length, thing.Piece.At.Row + 0.5f * thing.Def.Depth) - new Vector2(_place.Walker.Across, _place.Walker.Down);
            bool along = Mathf.Abs(way.x) / thing.Def.Length > Mathf.Abs(way.y) / thing.Def.Depth;
            for (float t = 0f; Mathf.Abs(thing.Piece.At.Col - from.Col) + Mathf.Abs(thing.Piece.At.Row - from.Row) < squares; t += Frame)
            {
                Assert.That(t, Is.LessThan(10f), "it does not move");
                yield return new FactoryButtons { Act = true, Across = along ? Mathf.Sign(way.x) : 0f, Down = along ? 0f : Mathf.Sign(way.y) };
            }
            for (int i = 0; i < 30; i++) yield return default;
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator RollingPushingAndSleeping()
        {
            try
            {
                OpenPictures("drawn-work", 1280, 720);
                for (int heading = 0; heading < FloorFrame.Headings; heading++)
                {
                    _place.Begin(_place.Def, heading);
                    _place.Pictures.ShowCard(false);
                    LotRoutine hand = Hand();
                    _every = 12;
                    Note("roll " + heading);
                    Play(hand, hand.CarryOff(1, 4), Frame, Roll);
                    Play(hand, hand.CarryOff(6, 5));
                    Play(hand, hand.Mow(5, 4, 4, 2));
                    Play(hand, hand.Clipboard());
                    Play(hand, hand.SetDown(LotKind.SaltTable, 6, 4));
                    Note("push " + heading);
                    _every = 6;
                    LotThing table = _place.Lot.First(LotKind.SaltTable);
                    Play(hand, Chain(() => hand.GoTo(table), () => PushIt(table, 1)), Frame, Roll);
                    Play(hand, hand.Clipboard());
                    Note("sleep " + heading);
                    _every = 12;
                    Play(hand, Chain(() => hand.Sleep(), () => hand.Wait(1f)), Frame, Roll);
                    yield return null;
                }
            }
            finally { ClosePictures(); }
        }

        /// <summary>Every load as it is first held, and the axe at the block, straight and on a slant.</summary>
        [UnityTest, Timeout(1200000)]
        public IEnumerator LoadsAndTheAxe()
        {
            try
            {
                OpenPictures("drawn-loads", 1280, 720);
                foreach (int heading in new[] { 0, 3, 5 })
                {
                    _place.Begin(_place.Def, heading);
                    _place.Pictures.ShowCard(false);
                    LotRoutine hand = Hand();
                    var seen = new HashSet<LotGoods>();
                    LotGoods held = LotGoods.None;
                    int frames = 0, chops = 0;
                    void Look()
                    {
                        frames = _place.Lot.Carrying == held ? frames + 1 : 0;
                        held = _place.Lot.Carrying;
                        if (frames == 40 && held != LotGoods.None && seen.Add(held)) Shoot(string.Format(CultureInfo.InvariantCulture, "h{0}-holds-{1}", heading, held));
                        if (_place.Hands.Act == LotAct.Chop && chops < 96 && chops++ % 8 == 0) Shoot(string.Format(CultureInfo.InvariantCulture, "h{0}-axe-{1:00}", heading, chops / 8));
                    }
                    Play(hand, Chain(() => hand.TwoRoughDays(), () => hand.Use(_place.Lot.First(LotKind.ChopBlock)), () => hand.Wait(1f)), Frame, Look);
                    yield return null;
                }
            }
            finally { ClosePictures(); }
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator Film()
        {
            const float Step = 1f / 30f;
            try
            {
                OpenPictures("drawn-film", 1280, 720);
                _place.Sounds.Started = (clip, loud) => _said.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0:0.000}\t{1}\t{2:0.00}\t{3}", _seconds, AssetDatabase.GetAssetPath(clip), loud, _every));
                LotRoutine hand = null;
                void Open(int heading)
                {
                    _place.Begin(_place.Def, heading);
                    _place.Pictures.ShowCard(false);
                    hand = Hand();
                }
                void Part(string name, IEnumerable<FactoryButtons> round, int every)
                {
                    _every = every;
                    Note(name + " x" + every);
                    Play(hand, round, Step, Roll);
                }
                Open(0);
                Part("morning", hand.Wait(2f), 1);
                Part("stump", hand.CarryOff(6, 5), 3);
                Part("grass", hand.Mow(5, 4, 4, 2), 5);
                Part("camper", hand.Tend(1), 3);
                Part("clean", hand.Wait(1.2f), 1);
                // The same work again on the slanted lot, unseen, up to the clipboard.
                Open(1);
                Play(hand, hand.CarryOff(6, 5), Step);
                Play(hand, hand.Mow(5, 4, 4, 2), Step);
                Play(hand, hand.Tend(1), Step);
                Play(hand, hand.Clipboard(), Step);
                Part("a rack at 45 degrees", hand.SetDown(LotKind.DryRack, 5, 4), 1);
                Part("it stands", hand.Wait(1f), 1);
                Play(hand, hand.Clipboard(), Step);
                Play(hand, Until(18.6f), Step);
                Part("evening", Until(20.2f), Mathf.Max(1, Mathf.RoundToInt(1.6f * _place.Def.SecondsAnHour / 3.5f)));
                Part("lamp", hand.Wait(1.5f), 1);
                Note("end");
                yield return null;
            }
            finally { ClosePictures(); }
        }
    }
}
