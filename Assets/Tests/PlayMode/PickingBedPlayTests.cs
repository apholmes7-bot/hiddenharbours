using System.Collections;
using System.Collections.Generic;
using HiddenHarbours.App;
using HiddenHarbours.Core;
using HiddenHarbours.Fishing;
using HiddenHarbours.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace HiddenHarbours.Tests.PlayMode
{
    /// <summary>
    /// Shellfish picking in the real island scene, through the one interact verb: the placed host has stood
    /// its beds, the player stands at the oyster bed at a low-water time of the real tide, and each press
    /// either picks one oyster into his hand (the bed wins the resolver) or puts the one in hand into his
    /// bucket (the bed steps aside, the bucket wins), until the bed is empty. Then near high water the bed is
    /// not offered and a press is refused as covered.
    ///
    /// <para>The save is an in-memory one owning a bucket, so nothing is read from or written to disk, and the
    /// licence wallet is the test's own (the shellfish licence question is UnlicensedCatchReleasePlayTests').</para>
    /// </summary>
    public class PickingBedPlayTests
    {
        private const string SceneName = "StPeters";
        private const string BedId = "pickingbed.st_peters_west_trail_oysters";
        private const double ScanStepSeconds = 30d;
        private const double ScanSpanDays = 3d;
        private const float TideMarginMetres = 0.05f;

        private ISaveService _previousSave;
        private ILicenseService _previousLicences;
        private bool _loaded;

        private sealed class MemorySave : ISaveService
        {
            public SaveData Current { get; } = new SaveData();
            public bool GetFlag(string key) => key == ArrivalOpening.ArrivedFlagKey;
            public void SetFlag(string key, bool value) { }
            public void Save() { }
        }

        private sealed class AllLicences : ILicenseService
        {
            public bool IsLicensed(string licenseId) => true;
            public void Grant(string licenseId) { }
            public int Count => 1;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator OysterBed_PicksIntoHandThenBucket_UntilEmpty_AndIsRefusedWhenCovered()
        {
            Assert.AreNotEqual(SaveStore.DefaultPath, SaveStore.ActivePath, "the run must redirect the save");
            _previousSave = GameServices.Save;
            _previousLicences = GameServices.Licenses;
            var save = new MemorySave();
            if (save.Current.OwnedGear == null) save.Current.OwnedGear = new List<string>();
            save.Current.OwnedGear.Add(PlayerGear.BucketId);
            GameServices.Save = save;

            _loaded = true;
            LogAssert.ignoreFailingMessages = true;
            yield return HiddenHarbours.Tests.Support.SceneSettle.Load(SceneName, LoadSceneMode.Single);
            for (int i = 0; i < 8; i++) yield return null;
            ShellFlow.ContinueGame();
            foreach (var opening in Object.FindObjectsByType<ArrivalOpening>(FindObjectsSortMode.None))
                opening.enabled = false;
            GameServices.Save = save;
            GameServices.Licenses = new AllLicences();
            yield return null;

            var clock = GameServices.Clock;
            var env = GameServices.Environment;
            Assert.IsNotNull(clock, "the island core wired no clock");
            Assert.IsNotNull(env, "the island core wired no environment");
            clock.IsPaused = true;

            // ---- the placed host stood the bed ----
            var host = Object.FindAnyObjectByType<PickingBedHost>();
            Assert.IsNotNull(host, "StPeters.unity carries the picking beds host");
            PickingBedSite site = null;
            foreach (PickingBedSite s in host.Sites) if (s.Bed != null && s.Bed.Id == BedId) site = s;
            Assert.IsNotNull(site, BedId + " was stood by the host");
            PickingBedDef bed = site.Bed;

            var walk = Object.FindAnyObjectByType<PlayerWalkController>();
            Assert.IsNotNull(walk, "the island core carries the player");
            var bucket = walk.GetComponentInChildren<ClamBucket>(true) ?? Object.FindAnyObjectByType<ClamBucket>();
            Assert.IsNotNull(bucket, "the player carries the belt bucket");
            Assert.IsNotNull(GameServices.CatchHands, "the player's hands are published");

            // ---- a low-water moment of the real tide ----
            double low = Scan(env, clock.TotalSeconds, t => env.WaterLevelAt(t) < bed.UncoveredBelowMetres - TideMarginMetres);
            clock.SeekTo(low);
            yield return null;

            Vector2 stand = (Vector2)site.transform.position + new Vector2(0f, -0.6f);
            var body = walk.GetComponent<Rigidbody2D>();
            if (body != null) { body.position = stand; body.linearVelocity = Vector2.zero; }
            walk.transform.position = new Vector3(stand.x, stand.y, walk.transform.position.z);
            yield return null;

            var actor = new InteractActor((Vector2)walk.transform.position, Vector2.zero, InteractContext.OnFoot);
            int stowedBefore = bucket.UsedUnits;
            Assert.IsTrue(site.IsUncoveredNow(), "the bed is bare at low water");
            for (int pick = 0; pick < bed.Capacity; pick++)
            {
                Assert.IsTrue(InteractResolver.TryResolveNow(actor, 360f, out IInteractable first), $"pick {pick}: nothing to press");
                Assert.AreSame(site, first, $"pick {pick}: the press goes to the bed, not {first?.Id}");
                first.Interact(actor);
                Assert.IsTrue(GameServices.CatchHands.TryPeekHand(out CatchItem inHand), $"pick {pick}: nothing in his hand");
                Assert.AreEqual(bed.Species.Id, inHand.SpeciesId);
                Assert.IsFalse(site.IsAvailable, "with the shellfish in hand the bed steps aside");

                Assert.IsTrue(InteractResolver.TryResolveNow(actor, 360f, out IInteractable second), $"pick {pick}: nowhere to stow");
                Assert.AreSame(bucket, second, $"pick {pick}: the press goes to the bucket, not {second?.Id}");
                second.Interact(actor);
                Assert.IsFalse(GameServices.CatchHands.TryPeekHand(out _), $"pick {pick}: the oyster stayed in his hand");
                Assert.AreEqual(stowedBefore + pick + 1, bucket.UsedUnits);
            }
            Assert.AreEqual(0, site.Session.RemainingAt(clock.TotalSeconds), "the bed is picked out");
            Assert.IsFalse(site.IsAvailable, "an empty bed is not offered");
            Assert.AreEqual(PickingBedStatus.Empty, site.TryPick(actor.Position).Status);

            // ---- near high water, before it has regrown ----
            double high = Scan(env, clock.TotalSeconds, t => env.WaterLevelAt(t) >= bed.UncoveredBelowMetres + TideMarginMetres);
            Assert.Less(high - clock.TotalSeconds, bed.RegrowDays * (double)GameServices.SecondsPerDay);
            clock.SeekTo(high);
            yield return null;
            Assert.IsFalse(site.IsUncoveredNow());
            Assert.IsFalse(site.IsAvailable, "a covered bed is not offered");
            int before = bucket.UsedUnits;
            Assert.AreEqual(PickingBedStatus.Covered, site.TryPick(actor.Position).Status);
            Assert.IsFalse(GameServices.CatchHands.TryPeekHand(out _));
            Assert.AreEqual(before, bucket.UsedUnits);
        }

        private static double Scan(IEnvironmentService env, double from, System.Func<double, bool> wanted)
        {
            double perDay = GameServices.SecondsPerDay;
            for (double t = from + ScanStepSeconds; t < from + ScanSpanDays * perDay; t += ScanStepSeconds)
                if (wanted(t)) return t;
            Assert.Fail("no such tide within the scan");
            return from;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (!_loaded) yield break;
            LogAssert.ignoreFailingMessages = false;
            PickingBedRegistry.Reset();
            ShellRestart.DestroyPersistentCore();
            ShellFlow.Reset();
            const string cleanupName = "PickingBedPlayTestsCleanup";
            Scene clean = SceneManager.GetSceneByName(cleanupName);
            if (!clean.IsValid() || !clean.isLoaded) clean = SceneManager.CreateScene(cleanupName);
            SceneManager.SetActiveScene(clean);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s.IsValid() && s != clean && s.name == SceneName)
                    yield return HiddenHarbours.Tests.Support.SceneSettle.Unload(s);
            }
            GameServices.Save = _previousSave;
            GameServices.Licenses = _previousLicences;
            _loaded = false;
            yield return null;
        }
    }
}
