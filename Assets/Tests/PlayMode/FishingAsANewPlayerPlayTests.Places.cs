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
    }
}
