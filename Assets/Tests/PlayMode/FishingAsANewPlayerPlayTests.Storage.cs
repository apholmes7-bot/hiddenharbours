using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using HiddenHarbours.App.Editor;
using HiddenHarbours.Core;
using HiddenHarbours.Player;
using Key = UnityEngine.InputSystem.Key;

namespace HiddenHarbours.Tests.PlayMode
{
    public partial class FishingAsANewPlayerPlayTests
    {
        private static CatchItem ACod(float kg) => new CatchItem("fish.atlantic_cod", "Atlantic cod",
            FishCategory.InshoreGroundfish, kg, 8, 0.3f, 1f, Freshness.Landed(GameServices.Clock.TotalSeconds));

        // The key on the row he wants: down to it, then the same key again.
        private IEnumerator Pick(string words)
        {
            yield return Tap(Key.E);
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
            Assert.Greater(Vector2.Distance(_player.position, bucket.transform.position), 0.3f, "not under his feet");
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
            yield return Tap(Key.E);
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
    }
}
