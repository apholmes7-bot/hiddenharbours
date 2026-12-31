using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;
using HiddenHarbours.App.Editor;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>The rod and the shovel on his back: put there by the hand when he takes up more, and brought down when he
    /// uses them. Real presses, watched every frame.</summary>
    public sealed partial class FishingAsANewPlayerPlayTests
    {
        private static readonly Key[][] EightWays =
        {
            new[] { Key.S }, new[] { Key.S, Key.D }, new[] { Key.D }, new[] { Key.W, Key.D },
            new[] { Key.W }, new[] { Key.W, Key.A }, new[] { Key.A }, new[] { Key.S, Key.A },
        };

        private static Vector2 WayOf(Key[] keys) => new Vector2(
            (keys.Contains(Key.D) ? 1f : 0f) - (keys.Contains(Key.A) ? 1f : 0f),
            (keys.Contains(Key.W) ? 1f : 0f) - (keys.Contains(Key.S) ? 1f : 0f)).normalized;

        private CarriableTool _long;

        private bool DrawnOnce()
        {
            bool mesh = _long.DefId == RodToolId
                ? Object.FindFirstObjectByType<RodFightPresenter>().MeshRod is { Drawing: true }
                : _hands.ToolMesh is { Drawing: true };
            bool sprite = _long.gameObject.activeInHierarchy && _long.GetComponent<SpriteRenderer>() is { enabled: true, forceRenderingOff: false };
            return mesh != sprite;
        }

        private string HowDrawn()
        {
            var sprite = _long.GetComponent<SpriteRenderer>();
            return $"mesh {_hands.ToolMesh is { Drawing: true }}, rod's {Object.FindFirstObjectByType<RodFightPresenter>().MeshRod is { Drawing: true }}, "
                   + $"sprite {sprite.enabled}/{!sprite.forceRenderingOff}, there {_long.gameObject.activeInHierarchy}, slung {ReferenceEquals(_hands.Slung, _long)}";
        }

        // Every frame until his hands have finished and a little more: the tool is drawn exactly once.
        private IEnumerator SeeItThrough(string what, int atLeast)
        {
            var acts = _hands.GetComponent<PlayerHandActs>();
            for (int i = 0; i < 120 && (i < atLeast || acts.IsReaching); i++)
            {
                yield return null;   // what the frame before drew
                Assert.IsTrue(DrawnOnce(), $"{what}: frame {i} {acts.Run.Now}, it is drawn once; {HowDrawn()}");
            }
        }

        /// <summary>A clam tote for both arms, from each of the eight ways, with the rod or the shovel in his hand.</summary>
        [UnityTest, Timeout(1_500_000)]
        public IEnumerator Seen_TheToolGoesOnHisBackAndComesDown([Values(0, 1)] int which)
        {
            yield return Begin(onTheSlip: true);
            _close = CloseMeters;
            _long = Thing<CarriableTool>(which == 0 ? RodId : ShovelId);
            Vector2 lawn = OpenLawn + Vector2.left * 6f;
            var tote = CarriedContainerBuilder.Place(Asset<HiddenHarbours.Boats.DeckContainerDef>("Assets/_Project/Data/Boats/Containers/ClamTote.asset"),
                                                     null, lawn, "tote.back");
            yield return PickUp(_long.Id, _long.WorldPosition);
            Assert.IsTrue(CarriedItem.IsHeld(_hands, _long));
            FilmClose("back-" + _long.DefId);
            for (int way = 0; way < EightWays.Length; way++)
            {
                Vector2 to = WayOf(EightWays[way]);
                yield return StandAt((Vector2)tote.transform.position - to * 1.1f);
                Hold(EightWays[way]);
                yield return Frames(4);
                Hold();
                yield return Frames(6);
                string what = $"{_long.DefId} way {way}, facing {_hands.DrawnHeadingDegrees:0}";
                Say($"{what}: the key offers {InteractVerb.CurrentCandidateId}, {InteractOffer.Current.Label}, hands {Held()}");
                Watch(_long);
                yield return Tap(Key.E);
                yield return SeeItThrough(what, 12);
                NoJump(what + ", to his back", 0.8f);
                Assert.AreSame(_long, _hands.Slung, what + ": on his back");
                Assert.IsTrue(CarriedItem.IsHeld(_hands, tote), what + ": the tote in his arms");
                yield return Frames(20);

                Watch(_long);
                yield return Tap(Key.E);
                yield return SeeItThrough(what, 75);
                NoJump(what + ", down again", 0.8f);
                Assert.IsNull(_hands.Slung, what + ": both hands empty, it came back");
                Assert.IsTrue(CarriedItem.IsHeld(_hands, _long), what);
            }
            StopFilm();
        }

        /// <summary>On his back with one hand free: the cast press brings it to his hand and casts.</summary>
        [UnityTest, Timeout(600_000)]
        public IEnumerator Seen_TheCastPressBringsTheRodDown()
        {
            yield return Begin(onTheSlip: true);
            _close = CloseMeters;
            _long = Thing<CarriableTool>(RodId);
            var bucket = Thing<CarriableBucket>(BucketId);
            yield return PickUp(_long.Id, _long.WorldPosition);
            yield return PickUp(bucket.Id, bucket.WorldPosition);
            Rect deck = StPetersWharf.WholeFootprint();
            yield return StandAt(new Vector2(deck.xMax - StPetersLandingLayout.StandingInset, deck.yMax - StPetersLandingLayout.StandingInset));

            // Both hands taken: nothing is thrown and nothing moves.
            Assert.IsTrue(_hands.PutLongToolOnBack(atOnce: true));
            Assert.IsTrue(_hands.TryPutInHand(ACod(1.6f)));
            var said = new System.Collections.Generic.List<string>();
            void Hear(DevNotice n) => said.Add(n.Text);
            EventBus.Subscribe<DevNotice>(Hear);
            yield return Flick(Vector2.up);
            yield return Frames(20);
            EventBus.Unsubscribe<DevNotice>(Hear);
            Assert.AreEqual(FishingPhase.Idle, _rod.Phase, "both hands are full");
            Assert.AreEqual(1, said.Count(t => t == DevFishingInput.NoticeCastHandsFull), string.Join(" / ", said));
            Assert.AreSame(_long, _hands.Slung);

            Assert.IsTrue(_hands.TryTakeFromHand(out _));
            yield return Frames(60);
            Assert.AreSame(_long, _hands.Slung, "a bucket in one hand: it stays until he uses it");
            FilmClose("back-cast");
            Watch(_long);
            bool threw = false;
            IEnumerator flick = Flick(Vector2.up);
            while (flick.MoveNext()) { threw |= _rod.Phase != FishingPhase.Idle; yield return flick.Current; }
            for (int i = 0; i < 45; i++) { threw |= _rod.Phase != FishingPhase.Idle; yield return null; }
            StopFilm();
            _runner.Watch = null;
            Say($"after one press: {_rod.Phase}, hands {Held()}");
            Assert.IsTrue(CarriedItem.IsHeld(_hands, _long), "it is in his hand");
            Assert.IsTrue(CarriedItem.IsHeld(_hands, bucket), "and the bucket in the other");
            Assert.IsTrue(threw, "the same press went on to the cast");
        }

        /// <summary>The shovel on his back at a clam hole: one press brings it down and digs.</summary>
        [UnityTest, Timeout(600_000)]
        public IEnumerator Seen_TheDigPressBringsTheShovelDown()
        {
            yield return Begin(onTheSlip: true);
            GameServices.Licenses.Grant("license.clam");
            _long = Thing<CarriableTool>(ShovelId);
            var bucket = Thing<CarriableBucket>(BucketId);
            yield return PickUp(_long.Id, _long.WorldPosition);
            yield return PickUp(bucket.Id, bucket.WorldPosition);
            ClamDig[] holes = Holes();
            yield return GoToWater(t => holes.Count(h => GameServices.TidalTerrain.ElevationAt(h.SpotPos) > GameServices.Environment.WaterLevelAt(t)) >= 3);
            ClamDig hole = Holes().First(h => h.IsExposedNow() && !h.Consumed);
            yield return StandAt(hole.SpotPos);
            Assert.IsTrue(_hands.PutLongToolOnBack(atOnce: true));
            Assert.IsTrue(_hands.TryPutInHand(ACod(1.6f)));
            yield return Frames(5);
            Assert.IsFalse(hole.IsAvailable, "both hands full: the key stays with what he holds");
            Assert.IsTrue(_hands.TryTakeFromHand(out _));
            yield return Frames(5);
            _close = CloseMeters;
            FilmClose("back-dig");
            Say($"the key offers {InteractVerb.CurrentCandidateId}, {InteractOffer.Current.Label}");
            yield return Tap(Key.E);
            for (int i = 0; i < 200 && !hole.Consumed; i++) yield return null;
            yield return Frames(40);
            StopFilm();
            Say($"after one press: spent {hole.Consumed}, hands {Held()}, slung {_hands.Slung?.DefId}");
            Assert.IsTrue(hole.Consumed, "the same press dug");
        }
    }
}
