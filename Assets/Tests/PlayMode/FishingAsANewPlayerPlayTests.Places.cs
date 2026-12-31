using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.Core;
using HiddenHarbours.Economy;
using HiddenHarbours.Player;
using Key = UnityEngine.InputSystem.Key;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>What he works at with his hands besides picking up and putting down: the seawater, his pot stack, the ice box, the stove, his dory.</summary>
    public partial class FishingAsANewPlayerPlayTests
    {
        private const string Lobster = "trap.lobster";

        private static CatchItem AClam() =>
            new CatchItem("fish.soft_shell_clam", "Soft-shell clam", FishCategory.Shellfish, 0.05f, 1, 0.3f, 1f, default);

        /// <summary>Clams kept in seawater, and the water tipped out: nothing changes before his hand is at the barrel.</summary>
        [UnityTest, Timeout(900_000)]
        public IEnumerator Seen_AtTheSeawater()
        {
            yield return Begin(onTheSlip: true);
            _close = CloseMeters;
            WetBucketPoint water = Object.FindFirstObjectByType<WetBucketPoint>();
            Assert.IsNotNull(water);
            var belt = (ClamBucket)GameServices.PlayerHold;
            belt.Clear();
            Assert.IsTrue(belt.TryAdd(AClam()));
            var acts = _hands.GetComponent<PlayerHandActs>();
            yield return StandAt(water.WorldPosition + new Vector2(0.9f, -0.9f));
            FilmClose("seawater");
            for (int i = 0; i < 2; i++)
            {
                StorageMode was = belt.Items[0].Freshness.Mode;
                Assert.AreEqual(water.Id, InteractVerb.CurrentCandidateId);
                yield return Tap(Key.E);
                Assert.IsTrue(acts.IsReaching, "his hand goes to it");
                float nearest = float.MaxValue;
                for (int f = 0; f < 90 && acts.IsReaching; f++)
                {
                    bool met = acts.Run.Now == HandActRun.Stage.Rising;
                    Assert.AreEqual(met, belt.Items[0].Freshness.Mode != was, "at contact, not before");
                    nearest = Mathf.Min(nearest, Vector2.Distance(_player.position, water.WorldPosition));
                    yield return null;
                }
                Say($"at the seawater: he stood {nearest:0.00} m from the middle of it");
                Assert.AreNotEqual(was, belt.Items[0].Freshness.Mode);
                yield return Frames(15);
            }
            StopFilm();
        }

        /// <summary>His pots on the wharf: off the stack into both arms, and back onto it, low and at his chest.</summary>
        [UnityTest, Timeout(900_000)]
        public IEnumerator Seen_AtThePotStack()
        {
            yield return Begin(onTheSlip: true);
            _close = CloseMeters;
            IPotStackSpot spot = PotStackSpots.ById("spot.stp_wharf_player");
            Assert.IsNotNull(spot);
            var stacks = _hands.GetComponent<PotStackHands>();
            Assert.IsNotNull(stacks, "the game gives him the hands that stack and take, though he outlives every scene");
            foreach (int count in new[] { 1, 3 })
            {
                PlayerPotStacks.State.Seed(new[] { new PotStackRecord(spot.SpotId, Lobster, count) });
                PlayerPotStacks.NotifyChanged();
                Assert.IsTrue(spot.TryPlace(count - 1, out Vector2 column, out Vector2 place, out _));
                // The key reaches from the middle of the spot; to the pot itself he steps.
                yield return StandAt(column + (spot.WorldPosition - column).normalized * 0.9f);
                Say($"the stack's middle {spot.WorldPosition}, reach {spot.ReachMeters}, the pot's column {column}, he stands at {(Vector2)_player.position}; offered {InteractVerb.CurrentCandidateId}");
                FilmClose("pots-" + count);
                yield return Frames(6);
                Assert.AreEqual(PotStackHands.TakeLabel, InteractOffer.Current.Label);
                yield return MovesThere(() => stacks.Carried, place, taking: true, $"the pot off a stack of {count}");
                Assert.AreEqual(count - 1, PlayerPotStacks.State.CountAt(spot.SpotId));
                Assert.IsNotNull(stacks.Carried);
                yield return Frames(15);
                Assert.AreEqual(PotStackHands.StackLabel, InteractOffer.Current.Label);
                yield return MovesThere(() => stacks.Carried, place, taking: false, $"the pot back onto {count - 1}");
                Assert.AreEqual(count, PlayerPotStacks.State.CountAt(spot.SpotId));
                Assert.IsNull(stacks.Carried);
                yield return Frames(15);
                StopFilm();
            }
        }

        // The key, and the thing followed from its place into his arms, or from them to its place.
        private IEnumerator MovesThere(System.Func<ICarriable> held, Vector2 place, bool taking, string what)
        {
            var acts = _hands.GetComponent<PlayerHandActs>();
            Vector2 was = default, last = default;
            bool had = false;
            float longest = 0f, atHandOver = float.NaN;
            int frames = 0;
            if (_runner == null) _runner = new GameObject("FilmRunner").AddComponent<FilmRunner>();
            _runner.Watch = () =>
            {
                ICarriable thing = held();
                bool has = thing != null && !(thing is Object o && o == null);
                if (has)
                {
                    Vector2 now = thing.Transform.position;
                    // Where it is drawn: its picture may be lifted off its own point.
                    foreach (Transform picture in thing.Transform) if (picture.gameObject.activeSelf) now = picture.position;
                    if (had && Vector2.Distance(now, was) > 0.15f) Say($"  frame {frames}: {was} to {now}, he is {acts.Run.Now}");
                    if (had) longest = Mathf.Max(longest, Vector2.Distance(now, was));
                    else if (taking && float.IsNaN(atHandOver)) atHandOver = Vector2.Distance(now, place);
                    was = last = now;
                    frames++;
                }
                else if (had && !taking) atHandOver = Vector2.Distance(last, place);
                had = has;
            };
            yield return Tap(Key.E);
            Assert.IsTrue(acts.IsReaching, what + ": he bends to it");
            for (int i = 0; i < 90 && acts.IsReaching; i++) yield return null;
            yield return Frames(12);
            _runner.Watch = null;
            Say($"  {what}: {atHandOver:0.00} m from its place when it changed hands, longest step {longest:0.00} m, {frames} frames in his arms; he is {Vector2.Distance(_player.position, place):0.00} m off");
            Assert.LessOrEqual(atHandOver, 0.12f, what + ": it left its place for another in one frame");
            Assert.LessOrEqual(longest, 0.25f, what + ": it jumped");   // his hands go down .22 m from one picture of the clip to the next
        }
    }
}
