using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;
using Key = UnityEngine.InputSystem.Key;

namespace HiddenHarbours.Tests.PlayMode
{
    public partial class FishingAsANewPlayerPlayTests
    {
        private static CatchItem ACod(float kg) => new CatchItem("fish.atlantic_cod", "Atlantic cod",
            FishCategory.InshoreGroundfish, kg, 8, 0.3f, 1f, Freshness.Landed(GameServices.Clock.TotalSeconds));

        // The key held down until the list is up, then let go.
        private IEnumerator HoldForTheList()
        {
            Hold(Key.E);
            yield return Frames(Mathf.CeilToInt(GameServices.Config.InteractHoldSeconds * 30f) + 4);
            Hold();
            yield return Frames(3);
        }

        // The list, then down to the row he wants, then the same key again.
        private IEnumerator Pick(string words)
        {
            yield return HoldForTheList();
            Assert.IsTrue(InteractChooser.IsOpen, "the key asks which");
            string rows = string.Join(" | ", Enumerable.Range(0, InteractChooser.Rows.Count).Select(i => InteractChooser.Rows[i].Label));
            Say("the list: " + rows);
            for (int i = 0; i < 5 && !InteractChooser.Rows[InteractChooser.Rows.Selected].Label.Contains(words); i++)
            {
                yield return Tap(Key.DownArrow);
                yield return Frames(4);
            }
            StringAssert.Contains(words, InteractChooser.Rows[InteractChooser.Rows.Selected].Label, rows);
            yield return Frames(20);
            yield return Tap(Key.E);
            yield return Frames(30);
        }

        /// <summary>A bucket and a fish round Aunt Ginny's: carried, set down, put in, taken out, let go, all by the
        /// keys. Only the walking is skipped, and the fish are handed to him.</summary>
        [UnityTest, Timeout(600_000)]
        public IEnumerator TheBucketAndTheFish_CarriedSetDownStoredAndTakenBack()
        {
            yield return Begin(onTheSlip: true);
            var bucket = Thing<CarriableBucket>(BucketId);
            yield return PickUp(bucket.Id, bucket.WorldPosition);
            Assert.IsTrue(bucket.IsCarried);
            Film("storage");

            // Set down on the lawn, in front of him, and taken up again from where he stands.
            Vector2 lawn = new Vector2(StPetersBuilder.StartSpawnPos.x, StPetersBuilder.StartSpawnPos.y - 3.5f);
            // Clear of the rod and the shovel by the landing, which a free hand would take first.
            for (int i = 0; i < 12; i++)
            {
                yield return StandAt(lawn);
                if (InteractVerb.CurrentCandidateId == bucket.Id && GameServices.TidalTerrain.ElevationAt(lawn) > 1f) break;
                lawn += Vector2.left * 2f;
            }
            Say($"on the grass at {lawn}: offered {InteractVerb.CurrentCandidateId}");
            yield return Tap(Key.E);
            yield return Frames(30);
            Say($"set down {Vector2.Distance(_player.position, bucket.transform.position):0.00} m from his feet, heading {_hands.DrawnHeadingDegrees:0}");
            Assert.IsFalse(bucket.IsCarried);
            Assert.Greater(IsoGround.ToGround(bucket.transform.position - _player.position).magnitude, 0.3f, "not under his feet");
            yield return Shoot("s1-bucket-set-down-in-front", _player.position);

            // A fish in hand beside the bucket on the ground goes in it with one press.
            Assert.IsTrue(_hands.TryPutInHand(ACod(1.2f)));
            yield return Frames(20);
            yield return Shoot("s2-fish-in-hand-by-the-bucket", _player.position);
            Assert.AreEqual(bucket.Id, InteractVerb.CurrentCandidateId, "the bucket beside him, not the one on his belt");
            yield return Tap(Key.E);
            yield return Frames(30);
            Assert.AreEqual(1, bucket.UsedUnits);

            // Another, laid on the grass and taken up again.
            Assert.IsTrue(_hands.TryPutInHand(ACod(1.6f)));
            yield return StandAt(lawn + Vector2.left * 2.5f);
            yield return HoldForTheList();
            yield return Frames(6);
            yield return Shoot("s3-the-short-list", _player.position);
            InteractChooser.Cancel();
            yield return Frames(6);
            yield return Pick("down");
            Assert.IsFalse(_hands.TryPeekHand(out _));
            yield return Shoot("s4-fish-on-the-grass", _player.position);
            yield return Tap(Key.E);
            yield return Frames(30);
            Assert.IsTrue(_hands.TryPeekHand(out CatchItem again), "and up it comes again");
            Assert.AreEqual(1.6f, again.WeightKg, 1e-4f);

            // To Ginny's freezer with the bucket in one hand and the fish in the other.
            yield return PickUp(bucket.Id, bucket.WorldPosition + Vector2.right * 0.2f);
            if (!bucket.IsCarried) { yield return Tap(Key.E); yield return Frames(20); }
            Say($"on the way to the freezer: hands {Held()}, bucket {bucket.UsedUnits}");
            GinnyFreezer freezer = Object.FindFirstObjectByType<GinnyFreezer>();
            if (!bucket.IsCarried) Assert.AreEqual(CarryRefusal.None, _hands.TryPickUp(bucket));
            int had = Everything(bucket);
            yield return StandAt((Vector2)freezer.transform.position + Vector2.down * 1.0f);
            Say($"at the freezer: offered {InteractVerb.CurrentCandidateId}, {freezer.VerbLabel}");
            yield return Shoot("s5-at-ginnys-freezer", _player.position);
            Assert.AreEqual(freezer.Id, InteractVerb.CurrentCandidateId);
            yield return Tap(Key.E);
            yield return Frames(40);
            Assert.AreEqual(had, freezer.UsedUnits, "all of it went in");
            yield return Shoot("s6-frozen", _player.position);
            yield return Tap(Key.E);
            yield return Frames(40);
            Assert.AreEqual(had, bucket.UsedUnits, "and all of it came back, into the bucket in his hand");
            yield return Shoot("s7-taken-back", _player.position);

            // Off the pier it goes.
            yield return StandAt(lawn);
            yield return Tap(Key.E);
            yield return Frames(30);
            Assert.IsFalse(bucket.IsCarried);
            Rect deck = StPetersWharf.WholeFootprint();
            yield return StandAt(new Vector2(deck.xMax - StPetersLandingLayout.StandingInset, deck.yMax - StPetersLandingLayout.StandingInset));
            Assert.IsTrue(_hands.TryPutInHand(ACod(0.8f)));
            yield return Frames(20);
            yield return Pick("go");
            Assert.IsFalse(_hands.TryPeekHand(out _));
            Assert.AreEqual(had, bucket.UsedUnits + freezer.UsedUnits + (GameServices.PlayerHold?.UsedUnits ?? 0), "let go, not kept");
            yield return Shoot("s8-let-go-from-the-pier", _player.position);
            StopFilm();
        }

        /// <summary>One whole landing with nothing handed to him and nobody moved: the rod cast from the pier with
        /// the mouse until a fish is in his hand, one tap into the bucket, his own two feet to Aunt Ginny's, and one
        /// press at the freezer.</summary>
        [UnityTest, Timeout(1_200_000)]
        public IEnumerator ACatchFromThePier_TappedIntoTheBucket_AndWalkedToGinnysFreezer()
        {
            yield return Begin(onTheSlip: true);
            CarriableTool rod = Thing<CarriableTool>(RodId);
            var bucket = Thing<CarriableBucket>(BucketId);
            yield return PickUp(rod.Id, rod.WorldPosition);
            yield return PickUp(bucket.Id, bucket.WorldPosition);
            Assert.IsTrue(_hands.Slots.Holds(HandLoad.Tool) && bucket.IsCarried, Held());
            ShoreSpotDef pier = Resources.Load<ShoreSpotLibrary>("ShoreSpotLibrary").Spots.First(s => s.RegionId == StPetersId);
            yield return Walk(pier.StandPosition, 0.6f);

            Film("landing");
            for (int cast = 0; cast < 16 && !_hands.TryPeekHand(out _); cast++)
            {
                yield return FishOnce(Vector2.up, false);
                yield return Frames(30);
                Say($"cast {cast + 1}: hands {Held()}, let back {_sentBack}");
            }
            Assert.IsTrue(_hands.TryPeekHand(out CatchItem fish), "a fish in his hand within sixteen casts");
            yield return Frames(45);
            Assert.AreEqual("Put it in the bucket", InteractOffer.Current.Label);
            yield return Shoot("t1-the-prompt", _player.position);
            yield return HoldForTheList();
            Assert.IsTrue(InteractChooser.IsOpen, "held, the key asks which");
            yield return Shoot("t2-held-the-list", _player.position);
            yield return Tap(Key.Escape);
            yield return Frames(10);
            Assert.IsFalse(InteractChooser.IsOpen);
            Assert.IsTrue(_hands.TryPeekHand(out _), "and he still has it");
            yield return TapAndSee();
            Assert.AreEqual(1, bucket.UsedUnits, "in with one tap");
            Assert.AreEqual((0, 1), (_freshIntoAHold, _shownInHand), "heard as caught once, when it came into his hand");
            Assert.IsFalse(InteractChooser.IsOpen);
            Assert.AreEqual(fish.SpeciesId, bucket.Items[0].SpeciesId);
            yield return Frames(30);
            yield return Shoot("t3-in-the-bucket", _player.position);
            StopFilm();

            GinnyFreezer freezer = Object.FindFirstObjectByType<GinnyFreezer>();
            yield return Walk((Vector2)freezer.transform.position + Vector2.down, 0.5f);
            yield return Frames(20);
            Assert.AreEqual(freezer.Id, InteractVerb.CurrentCandidateId, "at the freezer: " + InteractOffer.Current.Label);
            yield return Tap(Key.E);
            yield return Frames(30);
            Assert.AreEqual(1, freezer.UsedUnits);
            Assert.AreEqual(0, bucket.UsedUnits);
            Assert.AreEqual(fish.SpeciesId, freezer.Items[0].SpeciesId);
            yield return Shoot("t4-in-ginnys-freezer", _player.position);
        }

        // ---- his own two feet -------------------------------------------------------------------------

        private const float PathCell = 0.5f;
        private readonly Collider2D[] _inTheWay = new Collider2D[16];

        private readonly List<Vector2> _wouldNotGo = new List<Vector2>();

        private bool Clear(Vector2 at, float radius)
        {
            if (!TidalWalkability.IsWalkableNow(at)) return false;
            foreach (Vector2 no in _wouldNotGo) if ((no - at).sqrMagnitude < 1f) return false;
            int n = Physics2D.OverlapCircle(at, radius, new ContactFilter2D { useTriggers = false }, _inTheWay);
            for (int i = 0; i < n; i++)
                if (_inTheWay[i].transform.root != _player.root && !_inTheWay[i].transform.IsChildOf(_player)) return false;
            return true;
        }

        /// <summary>Works out a way round what stands in it, then holds the walking keys along it. He is never moved.</summary>
        private IEnumerator Walk(Vector2 to, float near)
        {
            Vector2 from = _player.position;
            float started = Time.time;
            _wouldNotGo.Clear();
            for (int tries = 0; tries < 30 && Vector2.Distance(_player.position, to) > near; tries++)
            {
                List<Vector2> way = Way(_player.position, to, near, 0.45f - 0.01f * tries);
                Assert.IsNotNull(way, $"a way from {(Vector2)_player.position} to {to}");
                Vector2 last = _player.position;
                float moved = Time.time;
                for (int i = 0; i < way.Count;)
                {
                    Vector2 left = way[i] - (Vector2)_player.position;
                    if (left.magnitude < 0.3f) { i++; continue; }
                    Hold(KeysToward(left));
                    yield return null;
                    if (Vector2.Distance(last, _player.position) > 0.2f) { last = _player.position; moved = Time.time; }
                    if (Time.time - moved > 1f)
                    {
                        Vector2 ahead = (Vector2)_player.position + left.normalized;
                        _wouldNotGo.Add(ahead);
                        int n = Physics2D.OverlapCircle(ahead, 0.7f, new ContactFilter2D { useTriggers = false }, _inTheWay);
                        Say($"  will not go to {ahead} from {(Vector2)_player.position}: depth {TidalWalkability.DepthNow(ahead):0.0}, " +
                            string.Join(", ", _inTheWay.Take(n).Select(c => c.name)));
                        break;
                    }
                }
                Hold();
                yield return Frames(5);
            }
            Say($"walked {from} -> {(Vector2)_player.position} in {Time.time - started:0} s");
            Assert.LessOrEqual(Vector2.Distance(_player.position, to), near + 0.3f, "he walked there");
        }

        private static Key[] KeysToward(Vector2 way)
        {
            var keys = new List<Key>();
            float most = Mathf.Max(Mathf.Abs(way.x), Mathf.Abs(way.y));
            if (Mathf.Abs(way.x) > most * 0.4f) keys.Add(way.x > 0f ? Key.D : Key.A);
            if (Mathf.Abs(way.y) > most * 0.4f) keys.Add(way.y > 0f ? Key.W : Key.S);
            return keys.ToArray();
        }

        private List<Vector2> Way(Vector2 from, Vector2 to, float near, float girth)
        {
            var start = Vector2Int.RoundToInt(from / PathCell);
            var came = new Dictionary<Vector2Int, Vector2Int> { [start] = start };
            var cost = new Dictionary<Vector2Int, float> { [start] = 0f };
            var open = new SortedSet<(float F, int X, int Y)> { (0f, start.x, start.y) };
            while (open.Count > 0 && came.Count < 200_000)
            {
                (float F, int X, int Y) top = open.Min;
                open.Remove(top);
                var c = new Vector2Int(top.X, top.Y);
                if (Vector2.Distance((Vector2)c * PathCell, to) <= near * 0.7f)
                {
                    var way = new List<Vector2>();
                    for (; c != start; c = came[c]) way.Add((Vector2)c * PathCell);
                    way.Reverse();
                    return way;
                }
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        var n = new Vector2Int(c.x + dx, c.y + dy);
                        float g = cost[c] + (dx != 0 && dy != 0 ? 1.414f : 1f);
                        if (cost.TryGetValue(n, out float was) && was <= g) continue;
                        if (was == 0f && !cost.ContainsKey(n) && !Clear((Vector2)n * PathCell, girth)) continue;
                        cost[n] = g;
                        came[n] = c;
                        open.Add((g + Vector2.Distance((Vector2)n * PathCell, to) / PathCell, n.x, n.y));
                    }
            }
            return null;
        }
    }
}
